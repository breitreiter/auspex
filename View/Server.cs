using System.Net;
using System.Reflection;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.HttpOverrides;

namespace Auspex.View;

// Auspex.Results, the core's results.jsonl rows, would otherwise be found first.
using Results = Microsoft.AspNetCore.Http.Results;

/// <summary>The one server: loopback only, every page behind a per-start token, every asset out of the assembly
/// through one handler. There is no development mode and nothing is read relative to the working directory.
/// Started open (<c>--public</c>), it listens on every address and asks for no token: that is for a root made to be
/// published, holding only exams anyone may read. Started with sign-in (<c>--sign-in</c>), it listens on every address
/// too: the exams public.json names are open to anyone, and the rest need a Google account of the one domain the
/// deployment admits (project/plans/viewer-sign-in.md).</summary>
public static class Server
{
    public const string AssetPrefix = "assets/";
    public const string SignInCookie = "auspex-signin";
    static readonly Microsoft.Net.Http.Headers.EntityTagHeaderValue AssetTag = new($"\"{typeof(Server).Assembly.ManifestModule.ModuleVersionId:N}\"");

    /// <summary>The first segments of an address that are never an exam's and are open in the sign-in mode.</summary>
    static readonly HashSet<string> Unguarded = ["", "assets", "healthz", "sign-in", "sign-out", "signin-google"];

    public static IReadOnlyList<string> Assets { get; } =
        [.. typeof(Server).Assembly.GetManifestResourceNames().Where(n => n.StartsWith(AssetPrefix, StringComparison.Ordinal)).Order(StringComparer.Ordinal)];

    /// <summary>Starts on the port (0 picks a free one) and returns the app with the URL to open, token included.
    /// With <paramref name="signIn"/> it is the sign-in mode, and <paramref name="publicExams"/> are open to anyone.
    /// <paramref name="local"/> keeps an open start on loopback: the export reads its pages from it, and nobody else.</summary>
    public static async Task<(WebApplication App, string Url)> Start(string root, int port, bool open = false, SignIn? signIn = null, IReadOnlySet<string>? publicExams = null, bool local = false)
    {
        var listening = open || signIn is not null;
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(k => k.Listen(listening && !local ? IPAddress.Any : IPAddress.Loopback, port));
        if (signIn is not null) AddSignIn(builder.Services, signIn);
        var app = builder.Build();
        var opened = publicExams ?? new HashSet<string>();

        var token = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(16));
        const string cookie = "auspex";

        // An attempt can hold keys in its config snapshots, so nothing is served without the token the start printed.
        if (!listening) app.Use(async (context, next) =>
        {
            if (context.Request.Query["t"] == token)
            {
                // A shared link to JSON is read by an agent on this machine, which keeps no cookie: answered in place.
                if (AsJson(context.Request)) { await next(); return; }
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

        // Behind the host's ingress, which ends TLS: the redirect Google is sent back to must say https and the public host.
        // Every proxy is trusted, since the container is reachable only through that ingress.
        if (signIn is not null)
        {
            app.UseForwardedHeaders();
            app.UseAuthentication();
            // One decision per exam, handed the exam and who is asking, so a later key to one report is one more case.
            app.Use(async (context, next) =>
            {
                var first = FirstSegment(context.Request.Path);
                if (Unguarded.Contains(first) || May(first, context.User)) { await next(); return; }
                context.Response.Redirect("/sign-in" + QueryString.Create("returnUrl", context.Request.Path + context.Request.QueryString));
            });
        }
        bool May(string exam, ClaimsPrincipal who) => opened.Contains(exam) || who.Identity?.IsAuthenticated == true;

        // A published root does not change under the server, so a page rendered once is kept: every page recomputes
        // its exam's report, which is more than a small host should do per visitor. Under sign-in only a public exam's
        // pages are the same for everyone; the index and the sign-in page differ by who is looking.
        if (listening)
        {
            var kept = new System.Collections.Concurrent.ConcurrentDictionary<string, (string Type, byte[] Bytes)>();
            app.Use(async (context, next) =>
            {
                var key = context.Request.Path + context.Request.QueryString;
                if (context.Request.Method != "GET" || context.Request.Path.StartsWithSegments("/assets")) { await next(); return; }
                if (signIn is not null && !opened.Contains(FirstSegment(context.Request.Path))) { await next(); return; }
                if (kept.TryGetValue(key, out var page))
                {
                    context.Response.ContentType = page.Type;
                    await context.Response.Body.WriteAsync(page.Bytes);
                    return;
                }
                var body = context.Response.Body;
                using var buffer = new MemoryStream();
                context.Response.Body = buffer;
                try { await next(); }
                finally { context.Response.Body = body; }
                var bytes = buffer.ToArray();
                if (context.Response.StatusCode == 200 && context.Response.ContentType is { } type && (type.StartsWith("text/html", StringComparison.Ordinal) || type.StartsWith(JsonType, StringComparison.Ordinal)) && kept.Count < 2000)
                    kept[key] = (type, bytes);
                await body.WriteAsync(bytes);
            });
            app.MapGet("/healthz", () => Results.Text("ok"));
        }
        if (signIn is not null)
        {
            app.MapGet("/sign-in", (HttpContext context) => Html(SignInPage.Render(Email(context.User), context.Request.Query["error"], context.Request.Query["email"], Local(context.Request.Query["returnUrl"]))));
            app.MapGet("/sign-in/google", (HttpContext context) =>
                Results.Challenge(new AuthenticationProperties { RedirectUri = Local(context.Request.Query["returnUrl"]) ?? "/" }, [GoogleDefaults.AuthenticationScheme]));
            app.MapGet("/sign-out", async (HttpContext context) =>
            {
                await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return Results.Redirect("/");
            });
        }
        // Under --public there is nothing to sign in to; the site once linked here, and the exams are where it should land.
        else if (open) app.MapGet("/sign-in", () => Results.Redirect("/"));
        app.MapGet("/", (HttpContext context) => Html(signIn is null
            ? IndexPage.Render(root)
            : IndexPage.Render(root, exam => May(exam, context.User), Email(context.User))));
        // An asset changes only with the build, so the build is its tag: a page after the first asks and is told "not modified",
        // where it would fetch every Web Awesome module again before a component could upgrade.
        app.MapGet("/assets/{**name}", (string name, HttpContext context) =>
        {
            if (typeof(Server).Assembly.GetManifestResourceStream(AssetPrefix + name) is not { } stream) return Results.NotFound();
            context.Response.Headers.CacheControl = "no-cache";
            return Results.Stream(stream, ContentType(name), entityTag: AssetTag);
        });
        // An exam's page, and what it shares (project/plans/share-link.md). A private exam's link would need a key, which
        // is not built yet (step 3), so under sign-in its pages carry no Share button. Run locally, the link carries the
        // start's token, since the agent that reads it holds no cookie.
        IResult Page(string exam, string html) => Html(
            signIn is not null && !opened.Contains(exam) ? Pages.Unshared(html)
            : !listening ? Pages.SharedWith(html, token)
            : html);

        // An exam, then a configuration or a try of it. One auspex cannot read is listed by what its bank holds.
        // With ?format=json, the exam's report as `auspex report` writes stats.json (configurations/2).
        app.MapGet("/{exam}", (string exam, HttpRequest request) =>
            Bank.FindExam(root, exam) is not { } e ? Results.NotFound()
            : AsJson(request) ? (e.Readable ? Json(Asked(root, e.Id, x => Measured.Stats(root, x)))
                : Unanswerable(StatusCodes.Status404NotFound, "This exam has no JSON form: Auspex cannot read it as stages and configurations."))
            : Page(exam, e.Readable ? ExamPage.Render(root, e, request.Query["scenario"]) : Pages.Held(e, earlier: false)));
        // What was made before the exam was stages and configurations: still in the bank, read by nothing but this page and the stage page.
        app.MapGet("/{exam}/earlier", (string exam, HttpRequest request) =>
            Bank.FindExam(root, exam) is { Earlier.Count: > 0 } e ? AsJson(request) ? NoJson(exam) : Page(exam, Pages.Held(e, earlier: true)) : Results.NotFound());
        // The practice tries (`auspex run --practice`): tries made to be read, in no number, each opening its stages like any try.
        app.MapGet("/{exam}/practice", (string exam, HttpRequest request) =>
            Bank.FindExam(root, exam) is { Readable: true } e && Measured.Load(root, e.Id).Exam is { } x && Measured.Practice(root, x).Ids is { Count: > 0 } ids
                ? AsJson(request) ? NoJson(exam) : Page(exam, Pages.Held(e, earlier: false, practice: [.. e.Attempts.Where(a => a.ById && ids.Contains(a.N))]))
                : Results.NotFound());
        // The exam's Analysis: its writer's account of it, with a byline and what has moved since it was stamped.
        app.MapGet("/{exam}/analysis", (string exam, HttpRequest request) =>
            Bank.FindExam(root, exam) is { Readable: true } e && Measured.Load(root, e.Id).Exam is { } x && Auspex.Analysis.Read(x.Dir) is { } markdown
                ? AsJson(request) ? NoJson(exam) : Page(exam, AnalysisPage.Render(root, e, x, markdown))
                : Results.NotFound());
        // The stale tries: made before the exam changed, in no number; narrowed to one configuration in one scenario by the row that links here.
        app.MapGet("/{exam}/stale", (string exam, HttpRequest request) =>
            Bank.FindExam(root, exam) is { Readable: true } e && Measured.Load(root, e.Id).Exam is { } x
                ? AsJson(request) ? NoJson(exam) : Page(exam, StalePage.Render(root, e, x, request.Query["configuration"], request.Query["scenario"]))
                : Results.NotFound());
        // The addresses `auspex compare` and `auspex coverage` give in their answers .
        // A try sits under its own id; a comparison and coverage carry the time they were answered (as_of).
        // With ?format=json, each is the answer the CLI gives (answer/3).
        app.MapGet("/{exam}/coverage", (string exam, HttpRequest request) =>
            Bank.FindExam(root, exam) is not { Readable: true } e ? Results.NotFound()
            : AsJson(request) ? Json(Asked(root, e.Id, x => Measured.Coverage(root, x, request.Query["as_of"])))
            // Coverage has no page of its own since 2026-12-09: the exam's page says which configurations have tries, and which are stale.
            : Results.Redirect($"/{Uri.EscapeDataString(exam)}"));
        app.MapGet("/{exam}/compare", (string exam, HttpRequest request) =>
            Bank.FindExam(root, exam) is not { Readable: true } e ? Results.NotFound()
            : AsJson(request) ? Json(Asked(root, e.Id, x => Measured.Compare(root, x, key => request.Query[key])))
            : Page(exam, AnswerPages.Compare(root, e, key => request.Query[key])));
        app.MapGet("/{exam}/configuration/{key}", (string exam, string key, HttpRequest request) =>
            Bank.FindExam(root, exam) is not { Readable: true } e ? Results.NotFound()
            : AsJson(request) ? NoJson(exam)
            // One address a page: the name in the path and the scenario beside it. `name@scenario`, as a file names a unit, is sent there.
            : key.Split('@', 2) is [var name, var place] && !request.Query.ContainsKey("scenario") ? Results.Redirect(AnswerPages.Q($"/{exam}/configuration/{name}", ("scenario", place)).Replace("&amp;", "&"))
            : Page(exam, ConfigurationPage.Render(root, e, key, request.Query["scenario"])));
        app.MapGet("/{exam}/try/{id}", (string exam, string id, HttpRequest request) =>
            Bank.FindTryById(root, exam, id) is { Count: > 0 } stages ? AsJson(request) ? NoJson(exam) : Results.Redirect(Pages.U(stages[0].Path)) : Results.NotFound());
        app.MapGet("/{exam}/try/{id}/{stage}", (string exam, string id, string stage, HttpRequest request) =>
            Bank.FindTryById(root, exam, id) is { Count: > 0 } stages && stages.FirstOrDefault(s => s.Stage == stage) is { } a
                ? AsJson(request) ? NoJson(exam) : Page(exam, TryStagePage.Render(root, a, stages, request.Query["show"])) : Results.NotFound());
        // An attempt of the earlier shape, by the path the bank keeps it at.
        app.MapGet("/{exam}/{filed}/{n}", (string exam, string filed, string n) =>
            Bank.FindTry(root, exam, filed, n) is { Count: > 0 } stages ? Results.Redirect(Pages.U(stages[0].Path)) : Results.NotFound());
        app.MapGet("/{exam}/{filed}/{first}/{second}", (string exam, string filed, string first, string second, HttpRequest request) =>
            Bank.FindAttempt(root, exam, filed, first, second) is { } a ? Page(exam, TryStagePage.Render(root, a, Bank.FindTry(root, exam, filed, a.N), request.Query["show"])) : Results.NotFound());

        await app.StartAsync();
        var address = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
        return (app, listening ? address : $"{address}/?t={token}");
    }

    /// <summary>The cookie that holds who signed in, and Google, whose answer is kept only for an account of the domain.</summary>
    static void AddSignIn(IServiceCollection services, SignIn signIn)
    {
        services.Configure<ForwardedHeadersOptions>(o =>
        {
            o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
            o.KnownIPNetworks.Clear();
            o.KnownProxies.Clear();
        });
        services.AddAuthentication(o =>
            {
                o.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
                o.DefaultChallengeScheme = GoogleDefaults.AuthenticationScheme;
            })
            .AddCookie(o =>
            {
                o.Cookie.Name = SignInCookie;
                o.Cookie.HttpOnly = true;
                o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                // Lax, not Strict: Strict would drop the cookie on the redirect back from Google.
                o.Cookie.SameSite = SameSiteMode.Lax;
                o.ExpireTimeSpan = TimeSpan.FromDays(14);
                o.SlidingExpiration = true;
                o.LoginPath = "/sign-in";
            })
            .AddGoogle(o =>
            {
                o.ClientId = signIn.ClientId;
                o.ClientSecret = signIn.ClientSecret;
                // Only what the check reads: no profile, so Google sends no name or picture to keep or drop.
                o.Scope.Clear();
                o.Scope.Add("openid");
                o.Scope.Add("email");
                o.ClaimActions.Clear();
                o.ClaimActions.MapJsonKey(ClaimTypes.Email, "email");
                o.ClaimActions.MapJsonKey(SignIn.HdClaim, "hd");
                o.ClaimActions.MapCustomJson(SignIn.VerifiedClaim, SignIn.Verified);
                // hd narrows Google's account chooser to the domain: a hint for the person, not the check.
                o.Events.OnRedirectToAuthorizationEndpoint = context =>
                {
                    context.Response.Redirect(context.RedirectUri + "&hd=" + Uri.EscapeDataString(signIn.Domain) + "&prompt=select_account");
                    return Task.CompletedTask;
                };
                o.Events.OnTicketReceived = context =>
                {
                    var (kept, refused) = signIn.Keep(context.Principal!);
                    if (kept is null)
                    {
                        context.Response.Redirect("/sign-in" + QueryString.Create([new KeyValuePair<string, string?>("error", "not-listed"), new("email", refused ?? "")]));
                        context.HandleResponse();
                        return Task.CompletedTask;
                    }
                    context.Principal = kept;
                    return Task.CompletedTask;
                };
                o.Events.OnRemoteFailure = context =>
                {
                    context.Response.Redirect("/sign-in?error=google");
                    context.HandleResponse();
                    return Task.CompletedTask;
                };
            });
    }

    static string? Email(ClaimsPrincipal who) => who.Identity?.IsAuthenticated == true ? who.FindFirstValue(ClaimTypes.Email) : null;

    /// <summary>A return address kept only when it is a path on this site, so sign-in is never an open redirect.</summary>
    internal static string? Local(string? url) =>
        url is { Length: > 0 } && url[0] == '/' && (url.Length == 1 || url[1] is not ('/' or '\\')) ? url : null;

    static string FirstSegment(PathString path) =>
        path.Value is { Length: > 1 } v ? v[1..].Split('/')[0] : "";

    static IResult Html(string page) => Results.Content(page, "text/html; charset=utf-8");

    const string JsonType = "application/json";

    internal static bool AsJson(HttpRequest request) => request.Query["format"] == "json";

    /// <summary>Auspex's answer as the CLI prints it, or, when Auspex could not answer, its words as plain text.</summary>
    static IResult Json<T>((T? Answer, string? Problem) asked) where T : class => asked.Answer is { } answer
        ? Results.Content(Auspex.Scenarios.Json(answer, Verbs.AnswerJson), JsonType + "; charset=utf-8")
        : Unanswerable(StatusCodes.Status422UnprocessableEntity, asked.Problem ?? "Auspex did not answer this.");

    /// <summary>The exam as Auspex loads it, then the question; or why it could not be loaded.</summary>
    static (T? Answer, string? Problem) Asked<T>(string root, string id, Func<global::Auspex.Exam, (T? Answer, string? Problem)> ask) where T : class
    {
        var (exam, problem) = Measured.Load(root, id);
        return exam is null ? (null, problem) : ask(exam);
    }

    static IResult Unanswerable(int status, string said) => Results.Content(said, "text/plain; charset=utf-8", statusCode: status);

    // A configuration, a try and a stage have no schema yet; the exam's JSON says what their pages show (share-link.md, open 1).
    static IResult NoJson(string exam) => Unanswerable(StatusCodes.Status404NotFound, $"This page has no JSON form yet. The exam's is /{exam}?format=json, and its comparisons' and coverage's are their own addresses with ?format=json.");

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
