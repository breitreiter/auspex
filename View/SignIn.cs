using System.Security.Claims;
using System.Text.Json;

namespace Auspex.View;

/// <summary>The sign-in mode's settings (project/plans/viewer-sign-in.md): the Google OAuth client and the one Google
/// Workspace domain whose accounts may sign in. They come from the environment, since every host can set it and keep
/// secrets in it. A domain is admitted by the ID token's <c>hd</c> claim, never by how an email is spelled.</summary>
public sealed record SignIn(string ClientId, string ClientSecret, string Domain)
{
    public const string ClientIdVariable = "AUSPEX_VIEW_GOOGLE_CLIENT_ID";
    public const string ClientSecretVariable = "AUSPEX_VIEW_GOOGLE_CLIENT_SECRET";
    public const string DomainVariable = "AUSPEX_VIEW_DOMAIN";

    /// <summary>The settings, or what is wrong with them, in words for whoever deploys.</summary>
    public static (SignIn? SignIn, string? Problem) FromEnvironment(Func<string, string?> read)
    {
        var missing = new[] { ClientIdVariable, ClientSecretVariable, DomainVariable }.Where(v => string.IsNullOrWhiteSpace(read(v))).ToList();
        if (missing.Count > 0) return (null, $"--sign-in needs {string.Join(", ", missing)} set");
        var domain = read(DomainVariable)!.Trim();
        if (!IsBareDomain(domain))
            return (null, $"{DomainVariable} is '{domain}': give one Google Workspace domain, as example.org, with no @, *, comma, slash or scheme");
        return (new SignIn(read(ClientIdVariable)!.Trim(), read(ClientSecretVariable)!.Trim(), domain.ToLowerInvariant()), null);
    }

    /// <summary>Whether an account Google vouched for may sign in: its email verified and its hd claim this domain.
    /// A consumer account has no hd and is refused, whatever its address says.</summary>
    public bool Admits(string? hd, bool emailVerified) =>
        emailVerified && hd is not null && string.Equals(hd.Trim(), Domain, StringComparison.OrdinalIgnoreCase);

    public const string HdClaim = "hd";
    public const string VerifiedClaim = "email_verified";

    /// <summary>The email verified claim as Google's userinfo writes it (a JSON boolean), as the claim the check reads.</summary>
    internal static string Verified(JsonElement user) =>
        user.TryGetProperty("email_verified", out var v) && (v.ValueKind == JsonValueKind.True || v.ValueKind == JsonValueKind.String && v.GetString() == "true") ? "true" : "false";

    /// <summary>What the cookie keeps of the account Google answered with: its email alone, or nothing when the account
    /// is not one this deployment admits (and then the email, if Google gave one, for the page that says so).</summary>
    internal (ClaimsPrincipal? Kept, string? Refused) Keep(ClaimsPrincipal fromGoogle)
    {
        var email = fromGoogle.FindFirstValue(ClaimTypes.Email);
        if (email is null || !Admits(fromGoogle.FindFirstValue(HdClaim), fromGoogle.FindFirstValue(VerifiedClaim) == "true")) return (null, email);
        return (new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Email, email)], "google")), null);
    }

    static bool IsBareDomain(string d) =>
        d.Length is > 2 and < 254 && d.Contains('.') && !d.StartsWith('.') && !d.EndsWith('.')
        && d.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '.');
}
