using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Auspex.View.View.Tests;

/// <summary>The sign-in mode (project/plans/viewer-sign-in.md): its settings, public.json, and the gate on the real
/// server. No test calls Google: a signed-in visitor carries a cookie the server's own cookie handler would have written.</summary>
public class SignInTests
{
    static readonly SignIn Settings = new("client-id", "client-secret", "example.org");

    static Func<string, string?> Env(params (string Name, string Value)[] set) =>
        name => set.FirstOrDefault(s => s.Name == name).Value;

    [Fact]
    public void Settings_AreRefused_WhenOneIsMissing_AndSayWhich()
    {
        var (signIn, problem) = SignIn.FromEnvironment(Env((SignIn.ClientIdVariable, "id"), (SignIn.DomainVariable, "example.org")));
        Assert.Null(signIn);
        Assert.Contains(SignIn.ClientSecretVariable, problem);
        Assert.DoesNotContain(SignIn.ClientIdVariable, problem);
    }

    [Theory]
    [InlineData("*@example.org")]
    [InlineData("someone@example.org")]
    [InlineData("example.org,other.org")]
    [InlineData("https://example.org")]
    [InlineData("example.org/")]
    [InlineData("localhost")]
    public void Settings_AreRefused_WhenTheDomainIsNotOneBareDomain(string domain)
    {
        var (signIn, problem) = SignIn.FromEnvironment(Env((SignIn.ClientIdVariable, "id"), (SignIn.ClientSecretVariable, "s"), (SignIn.DomainVariable, domain)));
        Assert.Null(signIn);
        Assert.Contains(SignIn.DomainVariable, problem);
    }

    [Fact]
    public void Settings_AreRead_WithTheDomainLowercased()
    {
        var (signIn, problem) = SignIn.FromEnvironment(Env((SignIn.ClientIdVariable, " id "), (SignIn.ClientSecretVariable, "s"), (SignIn.DomainVariable, "Example.ORG")));
        Assert.Null(problem);
        Assert.Equal(new SignIn("id", "s", "example.org"), signIn);
    }

    [Theory]
    [InlineData("example.org", true, true)]
    [InlineData("EXAMPLE.org", true, true)]
    [InlineData("example.org", false, false)]
    [InlineData(null, true, false)]
    [InlineData("other.org", true, false)]
    [InlineData("sub.example.org", true, false)]
    public void AnAccount_IsAdmittedByItsHdClaim_AndAVerifiedEmail(string? hd, bool verified, bool admitted) =>
        Assert.Equal(admitted, Settings.Admits(hd, verified));

    /// <summary>An account as the Google handler's claim actions make it from userinfo, with a claim the cookie must not keep.</summary>
    static ClaimsPrincipal FromGoogle(string userinfo)
    {
        using var json = System.Text.Json.JsonDocument.Parse(userinfo);
        var identity = new ClaimsIdentity("google");
        foreach (var (claim, key) in new[] { (ClaimTypes.Email, "email"), (SignIn.HdClaim, "hd") })
            if (json.RootElement.TryGetProperty(key, out var v)) identity.AddClaim(new Claim(claim, v.GetString()!));
        identity.AddClaim(new Claim(SignIn.VerifiedClaim, SignIn.Verified(json.RootElement)));
        identity.AddClaim(new Claim(ClaimTypes.Name, "A Person"));
        return new ClaimsPrincipal(identity);
    }

    [Fact]
    public void GooglesAnswer_IsKeptAsTheEmailAlone_ForAnAccountOfTheDomain()
    {
        var (kept, refused) = Settings.Keep(FromGoogle("""{"email": "someone@example.org", "email_verified": true, "hd": "example.org"}"""));
        Assert.Null(refused);
        Assert.Equal([(ClaimTypes.Email, "someone@example.org")], kept!.Claims.Select(c => (c.Type, c.Value)));
    }

    [Theory]
    [InlineData("""{"email": "someone@gmail.com", "email_verified": true}""")]
    [InlineData("""{"email": "someone@example.org", "email_verified": true}""")]
    [InlineData("""{"email": "someone@example.org", "email_verified": false, "hd": "example.org"}""")]
    [InlineData("""{"email": "someone@example.org", "hd": "example.org"}""")]
    [InlineData("""{"email": "someone@other.org", "email_verified": true, "hd": "other.org"}""")]
    public void GooglesAnswer_IsRefused_ForAnyOtherAccount_AndNamesIt(string userinfo)
    {
        var (kept, refused) = Settings.Keep(FromGoogle(userinfo));
        Assert.Null(kept);
        Assert.StartsWith("someone@", refused);
    }

    [Fact]
    public void PublicJson_Absent_MeansNoExamIsPublic()
    {
        using var bank = new SampleBank();
        var (exams, problem) = PublicExams.Read(bank.Root);
        Assert.Null(problem);
        Assert.Empty(exams!);
    }

    [Fact]
    public void PublicJson_NamesThePublicExams_AndIsRefusedWhenItNamesOneTheRootLacks()
    {
        using var bank = new SampleBank();
        File.WriteAllText(Path.Combine(bank.Root, PublicExams.File), """{"schema": "public/1", "exams": ["sample"]}""");
        Assert.Equal(["sample"], PublicExams.Read(bank.Root).Exams!);

        File.WriteAllText(Path.Combine(bank.Root, PublicExams.File), """{"schema": "public/1", "exams": ["sample", "elsewhere"]}""");
        var (exams, problem) = PublicExams.Read(bank.Root);
        Assert.Null(exams);
        Assert.Contains("'elsewhere'", problem);

        File.WriteAllText(Path.Combine(bank.Root, PublicExams.File), """{"exams": ["sample"]}""");
        Assert.Contains("public/1", PublicExams.Read(bank.Root).Problem);
    }

    [Fact]
    public void AReturnAddress_IsKeptOnlyWhenItIsAPathOnThisSite()
    {
        Assert.Equal("/staged?x=1", Server.Local("/staged?x=1"));
        Assert.Equal("/", Server.Local("/"));
        Assert.Null(Server.Local("//evil.example/"));
        Assert.Null(Server.Local("/\\evil.example/"));
        Assert.Null(Server.Local("https://evil.example/"));
        Assert.Null(Server.Local(""));
        Assert.Null(Server.Local(null));
    }

    [Fact]
    public async Task Anonymous_ReadsAPublicExam_AndIsSentToSignInForAnyOther_RealOrNot()
    {
        using var bank = new SampleBank();
        var (app, at) = await Server.Start(bank.Root, 0, signIn: Settings, publicExams: new HashSet<string> { SampleBank.Exam });
        var url = Here(at);
        try
        {
            using var client = Client();
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(url + "/sample")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(url + SampleBank.Try)).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(url + "/assets/one.css")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(url + "/healthz")).StatusCode);

            // A private exam and one that does not exist answer alike, so the redirect says nothing of what the root holds.
            foreach (var path in new[] { "/staged", SampleBank.Stage, "/no-such-exam" })
            {
                var response = await client.GetAsync(url + path);
                Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
                Assert.Equal("/sign-in?returnUrl=" + Uri.EscapeDataString(path), response.Headers.Location!.OriginalString);
            }

            var index = await client.GetStringAsync(url + "/");
            Assert.Contains("href=\"/sample\"", index);
            Assert.DoesNotContain("staged", index);
            Assert.DoesNotContain("Signed in as", index);
        }
        finally { await app.StopAsync(); }
    }

    [Fact]
    public async Task SignedIn_ReadsEveryExam_AndTheIndexSaysWho()
    {
        using var bank = new SampleBank();
        var (app, at) = await Server.Start(bank.Root, 0, signIn: Settings, publicExams: new HashSet<string> { SampleBank.Exam });
        var url = Here(at);
        try
        {
            using var client = Client(Cookie(app, "someone@example.org"));
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(url + "/staged")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(url + SampleBank.Stage)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(url + "/no-such-exam")).StatusCode);

            var index = await client.GetStringAsync(url + "/");
            Assert.Contains("href=\"/sample\"", index);
            Assert.Contains("href=\"/staged\"", index);
            Assert.Contains("Signed in as <span class=\"mono\">someone@example.org</span>", index);

            var signIn = await client.GetStringAsync(url + "/sign-in");
            Assert.Contains("Signed in as", signIn);
            Assert.DoesNotContain("Sign in with Google", signIn);

            var signOut = await client.GetAsync(url + "/sign-out");
            Assert.Equal(HttpStatusCode.Redirect, signOut.StatusCode);
            Assert.Contains(signOut.Headers.GetValues("Set-Cookie"), c => c.StartsWith(Server.SignInCookie + "=;", StringComparison.Ordinal));
        }
        finally { await app.StopAsync(); }
    }

    [Fact]
    public async Task AnAnonymousIndex_IsNotKept_ForTheNextVisitor()
    {
        using var bank = new SampleBank();
        var (app, at) = await Server.Start(bank.Root, 0, signIn: Settings, publicExams: new HashSet<string> { SampleBank.Exam });
        var url = Here(at);
        try
        {
            using var signedIn = Client(Cookie(app, "someone@example.org"));
            Assert.Contains("href=\"/staged\"", await signedIn.GetStringAsync(url + "/"));
            using var anonymous = Client();
            Assert.DoesNotContain("staged", await anonymous.GetStringAsync(url + "/"));
            // A private page read signed in is not kept for an anonymous visitor either.
            Assert.Equal(HttpStatusCode.OK, (await signedIn.GetAsync(url + "/staged")).StatusCode);
            Assert.Equal(HttpStatusCode.Redirect, (await anonymous.GetAsync(url + "/staged")).StatusCode);
        }
        finally { await app.StopAsync(); }
    }

    [Fact]
    public async Task TheSignInPage_SaysWhyASignInFailed_AndCarriesTheReturnAddress()
    {
        using var bank = new SampleBank();
        var (app, at) = await Server.Start(bank.Root, 0, signIn: Settings, publicExams: new HashSet<string>());
        var url = Here(at);
        try
        {
            using var client = Client();
            var plain = await client.GetStringAsync(url + "/sign-in?returnUrl=%2Fstaged");
            Assert.Contains("Sign in with Google", plain);
            Assert.Contains("href=\"/sign-in/google?returnUrl=%2Fstaged\"", plain);
            Assert.DoesNotContain("role=\"alert\"", plain);

            var away = await client.GetStringAsync(url + "/sign-in?returnUrl=https%3A%2F%2Fevil.example%2F");
            Assert.Contains("href=\"/sign-in/google\"", away);

            Assert.Contains("Google sign-in did not complete", await client.GetStringAsync(url + "/sign-in?error=google"));
            var unlisted = await client.GetStringAsync(url + "/sign-in?error=not-listed&email=me%40gmail.com");
            Assert.Contains("<span class=\"mono\">me@gmail.com</span> is not an account of the organisation this viewer admits", unlisted);
            var injected = await client.GetStringAsync(url + "/sign-in?error=not-listed&email=%3Cscript%3E");
            Assert.DoesNotContain("<script>", injected);

            Assert.Contains("No exam here is open without signing in", await client.GetStringAsync(url + "/"));
        }
        finally { await app.StopAsync(); }
    }

    [Fact]
    public async Task SigningIn_GoesToGoogle_ForTheDomain_WithTheHostTheProxyNames()
    {
        using var bank = new SampleBank();
        var (app, at) = await Server.Start(bank.Root, 0, signIn: Settings, publicExams: new HashSet<string>());
        var url = Here(at);
        try
        {
            using var client = Client();
            var request = new HttpRequestMessage(HttpMethod.Get, url + "/sign-in/google?returnUrl=%2Fstaged");
            request.Headers.Add("X-Forwarded-Proto", "https");
            request.Headers.Add("X-Forwarded-Host", "app.example.org");
            var response = await client.SendAsync(request);
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            var to = response.Headers.Location!.ToString();
            Assert.StartsWith("https://accounts.google.com/", to);
            Assert.Contains("client_id=client-id", to);
            Assert.Contains("redirect_uri=" + Uri.EscapeDataString("https://app.example.org/signin-google"), to);
            Assert.Contains("&hd=example.org", to);
            Assert.Contains("&prompt=select_account", to);
        }
        finally { await app.StopAsync(); }
    }

    [Fact]
    public async Task UnderPublic_SignInIsAPlaceToLeave()
    {
        using var bank = new SampleBank();
        var (app, at) = await Server.Start(bank.Root, 0, open: true);
        var url = Here(at);
        try
        {
            using var client = Client();
            var response = await client.GetAsync(url + "/sign-in");
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Equal("/", response.Headers.Location!.OriginalString);
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(url + "/staged")).StatusCode);
        }
        finally { await app.StopAsync(); }
    }

    /// <summary>The cookie the server's own cookie handler writes for a signed-in account.</summary>
    internal static string Cookie(WebApplication app, string email)
    {
        var options = app.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(CookieAuthenticationDefaults.AuthenticationScheme);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Email, email)], "google")),
            new AuthenticationProperties { ExpiresUtc = DateTimeOffset.UtcNow.AddHours(1) }, CookieAuthenticationDefaults.AuthenticationScheme);
        return $"{Server.SignInCookie}={options.TicketDataFormat.Protect(ticket)}";
    }

    /// <summary>The server listens on every address and says so; a client connects to this machine's.</summary>
    internal static string Here(string address) => address.Replace("0.0.0.0", "127.0.0.1").Replace("[::]", "127.0.0.1");

    internal static HttpClient Client(string? cookie = null)
    {
        var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false });
        if (cookie is not null) client.DefaultRequestHeaders.Add("Cookie", cookie);
        return client;
    }
}
