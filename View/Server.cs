using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;

namespace Auspex.View;

// Auspex.Results, the core's results.jsonl rows, would otherwise be found first.
using Results = Microsoft.AspNetCore.Http.Results;

/// <summary>The one server: loopback only, every page behind a per-start token, every asset out of the assembly
/// through one handler. There is no development mode and nothing is read relative to the working directory.
/// Started open (<c>--public</c>), it listens on every address and asks for no token: that is for a root made to be
/// published, holding only exams anyone may read, and it is how app.auspex.bot serves its public exams.</summary>
public static class Server
{
    public const string AssetPrefix = "assets/";

    public static IReadOnlyList<string> Assets { get; } =
        [.. typeof(Server).Assembly.GetManifestResourceNames().Where(n => n.StartsWith(AssetPrefix, StringComparison.Ordinal)).Order(StringComparer.Ordinal)];

    /// <summary>Starts on the port (0 picks a free one) and returns the app with the URL to open, token included.</summary>
    public static async Task<(WebApplication App, string Url)> Start(string root, int port, bool open = false)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(k => k.Listen(open ? IPAddress.Any : IPAddress.Loopback, port));
        var app = builder.Build();

        var token = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(16));
        const string cookie = "auspex";

        // An attempt can hold keys in its config snapshots, so nothing is served without the token the start printed.
        if (!open) app.Use(async (context, next) =>
        {
            if (context.Request.Query["t"] == token)
            {
                context.Response.Cookies.Append(cookie, token, new CookieOptions { HttpOnly = true, SameSite = SameSiteMode.Strict, Path = "/" });
                // On to the same address without the token: the rest of the query is the page's own (a comparison's sides, a time).
                var rest = QueryString.Create(context.Request.Query.Where(q => q.Key != "t"));
                context.Response.Redirect(context.Request.Path + rest);
                return;
            }
            if (context.Request.Cookies[cookie] != token)
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsync("Open the URL the viewer printed when it started; it carries this start's token.");
                return;
            }
            await next();
        });

        // A published root does not change under the server, so a page rendered once is kept: every page recomputes
        // its exam's report, which is more than a small host should do per visitor.
        if (open)
        {
            var kept = new System.Collections.Concurrent.ConcurrentDictionary<string, byte[]>();
            app.Use(async (context, next) =>
            {
                var key = context.Request.Path + context.Request.QueryString;
                if (context.Request.Method != "GET" || context.Request.Path.StartsWithSegments("/assets")) { await next(); return; }
                if (kept.TryGetValue(key, out var page))
                {
                    context.Response.ContentType = "text/html; charset=utf-8";
                    await context.Response.Body.WriteAsync(page);
                    return;
                }
                var body = context.Response.Body;
                using var buffer = new MemoryStream();
                context.Response.Body = buffer;
                try { await next(); }
                finally { context.Response.Body = body; }
                var bytes = buffer.ToArray();
                if (context.Response.StatusCode == 200 && context.Response.ContentType?.StartsWith("text/html", StringComparison.Ordinal) == true && kept.Count < 2000) kept[key] = bytes;
                await body.WriteAsync(bytes);
            });
            app.MapGet("/healthz", () => Results.Text("ok"));
            app.MapGet("/sign-in", () => Html(SignIn()));
        }
        app.MapGet("/", () => Html(IndexPage.Render(root)));
        app.MapGet("/assets/{**name}", (string name) =>
            typeof(Server).Assembly.GetManifestResourceStream(AssetPrefix + name) is { } stream ? Results.Stream(stream, ContentType(name)) : Results.NotFound());
        // An exam, then a configuration or a try of it. One auspex cannot read is listed by what its bank holds.
        app.MapGet("/{exam}", (string exam) =>
            Bank.FindExam(root, exam) is { } e ? Html(e.Axes ? ExamPage.Render(root, e) : Pages.Held(e, earlier: false)) : Results.NotFound());
        // What was made before the exam was stages and axes: still in the bank, read by nothing but this page and the stage page.
        app.MapGet("/{exam}/earlier", (string exam) =>
            Bank.FindExam(root, exam) is { Earlier.Count: > 0 } e ? Html(Pages.Held(e, earlier: true)) : Results.NotFound());
        // The addresses `auspex compare` and `auspex coverage` give in their answers (auspex's plans/axes-build.md, 3d).
        // A try sits under its own id; a comparison and coverage carry the time they were answered (as_of).
        app.MapGet("/{exam}/coverage", (string exam, HttpRequest request) =>
            Bank.FindExam(root, exam) is { Axes: true } e ? Html(AxesPages.Exam(root, e, request.Query["as_of"])) : Results.NotFound());
        app.MapGet("/{exam}/compare", (string exam, HttpRequest request) =>
            Bank.FindExam(root, exam) is { Axes: true } e ? Html(AxesPages.Compare(root, e, key => request.Query[key])) : Results.NotFound());
        app.MapGet("/{exam}/configuration/{key}", (string exam, string key) =>
            Bank.FindExam(root, exam) is { Axes: true } e ? Html(ConfigurationPage.Render(root, e, key)) : Results.NotFound());
        app.MapGet("/{exam}/try/{id}", (string exam, string id) =>
            Bank.FindTryById(root, exam, id) is { Count: > 0 } stages ? Results.Redirect(Pages.U(stages[0].Path)) : Results.NotFound());
        app.MapGet("/{exam}/try/{id}/{stage}", (string exam, string id, string stage, HttpRequest request) =>
            Bank.FindTryById(root, exam, id) is { Count: > 0 } stages && stages.FirstOrDefault(s => s.Stage == stage) is { } a
                ? Html(TryStagePage.Render(root, a, stages, request.Query["show"])) : Results.NotFound());
        // An attempt of the earlier shape, by the path the bank keeps it at.
        app.MapGet("/{exam}/{filed}/{n}", (string exam, string filed, string n) =>
            Bank.FindTry(root, exam, filed, n) is { Count: > 0 } stages ? Results.Redirect(Pages.U(stages[0].Path)) : Results.NotFound());
        app.MapGet("/{exam}/{filed}/{first}/{second}", (string exam, string filed, string first, string second, HttpRequest request) =>
            Bank.FindAttempt(root, exam, filed, first, second) is { } a ? Html(TryStagePage.Render(root, a, Bank.FindTry(root, exam, filed, a.N), request.Query["show"])) : Results.NotFound());

        await app.StartAsync();
        var address = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
        return (app, open ? address : $"{address}/?t={token}");
    }

    /// <summary>Where the site's "Sign in" lands while there is nothing to sign in to: the exams here are public, and sharing one's own is by invitation, not yet open.</summary>
    static string SignIn() =>
        Pages.Close(Pages.Open("Sign in", [("exams", "/"), ("sign in", null)])
            .Append("<header style=\"display:flex;flex-direction:column;gap:10px\"><span class=\"kind\">closed beta</span><h1 class=\"title\">Sign in</h1>")
            .Append("<p class=\"desc\">Sharing your own reports here is a closed beta, by invitation, and invitations are not open yet. Nothing here needs an account: the <a href=\"/\">exams on this site</a> are public.</p>")
            .Append("<p class=\"desc\">Auspex itself is free and runs on your own machine. It is in <a href=\"https://github.com/breitreiter/auspex\">the repository</a>, and <a href=\"https://auspex.bot\">auspex.bot</a> says what you need to start.</p></header>"));

    static IResult Html(string page) => Results.Content(page, "text/html; charset=utf-8");

    static string ContentType(string name) => Path.GetExtension(name) switch
    {
        ".css" => "text/css; charset=utf-8",
        ".js" => "text/javascript; charset=utf-8",
        ".svg" => "image/svg+xml",
        ".woff2" => "font/woff2",
        ".md" => "text/plain; charset=utf-8",
        _ => "application/octet-stream",
    };
}
