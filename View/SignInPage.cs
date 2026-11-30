using static Auspex.View.Pages;

namespace Auspex.View;

/// <summary>The interstitial, <c>/sign-in</c>, in the sign-in mode (project/plans/viewer-sign-in.md): sharing reports here
/// is a closed beta for one organisation's Google accounts, the public exams need none, and the tool is free. A failed
/// sign-in comes back here with its reason above the button; the address it was asked from rides along.</summary>
static class SignInPage
{
    // Google's "G", as its sign-in branding gives it, inline so the page fetches nothing from Google until the button is pressed.
    const string G = "<svg slot=\"start\" width=\"18\" height=\"18\" viewBox=\"0 0 48 48\" aria-hidden=\"true\">"
        + "<path fill=\"#EA4335\" d=\"M24 9.5c3.54 0 6.71 1.22 9.21 3.6l6.85-6.85C35.9 2.38 30.47 0 24 0 14.62 0 6.51 5.38 2.56 13.22l7.98 6.19C12.43 13.72 17.74 9.5 24 9.5z\"/>"
        + "<path fill=\"#4285F4\" d=\"M46.98 24.55c0-1.57-.15-3.09-.38-4.55H24v9.02h12.94c-.58 2.96-2.26 5.48-4.78 7.18l7.73 6c4.51-4.18 7.09-10.36 7.09-17.65z\"/>"
        + "<path fill=\"#FBBC05\" d=\"M10.53 28.59c-.48-1.45-.76-2.99-.76-4.59s.27-3.14.76-4.59l-7.98-6.19C.92 16.46 0 20.12 0 24c0 3.88.92 7.54 2.56 10.78l7.97-6.19z\"/>"
        + "<path fill=\"#34A853\" d=\"M24 48c6.48 0 11.93-2.13 15.89-5.81l-7.73-6c-2.15 1.45-4.92 2.3-8.16 2.3-6.26 0-11.57-4.22-13.47-9.91l-7.98 6.19C6.51 42.62 14.62 48 24 48z\"/></svg>";

    public static string Render(string? signedIn, string? error, string? email, string? returnUrl)
    {
        var page = Open("Sign in", [("exams", "/"), ("sign in", null)])
            .Append("<header style=\"display:flex;flex-direction:column;gap:10px\"><span class=\"kind\">closed beta</span><h1 class=\"title\">Sign in</h1>");
        if (signedIn is not null)
            return Close(page.Append($"<p class=\"desc\">Signed in as <span class=\"mono\">{E(signedIn)}</span>. <a href=\"/\">The exams</a> · <a href=\"/sign-out\">Sign out</a></p>").Append(Free).Append("</header>"));

        if (Said(error, email) is { } said) page.Append($"<p class=\"said\" role=\"alert\">{said}</p>");
        page.Append("<p class=\"desc\">Sharing reports here is a closed beta: this viewer admits the Google accounts of one organisation. The <a href=\"/\">public exams</a> need no account.</p>")
            .Append($"<p><wa-button appearance=\"outlined\" href=\"{E("/sign-in/google" + (returnUrl is null ? "" : QueryString.Create("returnUrl", returnUrl).Value))}\">{G}Sign in with Google</wa-button></p>")
            .Append(Free).Append("</header>");
        return Close(page);
    }

    const string Free = "<p class=\"desc\">Auspex itself is free and runs on your own machine. It is in <a href=\"https://github.com/breitreiter/auspex\">the repository</a>, and <a href=\"https://auspex.bot\">auspex.bot</a> says what you need to start.</p>";

    static string? Said(string? error, string? email) => error switch
    {
        "google" => "Google sign-in did not complete. Try again, and pick the account you mean.",
        "not-listed" when !string.IsNullOrWhiteSpace(email) => $"<span class=\"mono\">{E(email)}</span> is not an account of the organisation this viewer admits. If you have one there, sign in with that.",
        "not-listed" => "That Google account is not one of the organisation this viewer admits. If you have one there, sign in with that.",
        _ => null,
    };
}
