using Auspex.View;

// auspex-view <root> [--port N] [--public | --sign-in]: serve the exams in the bank of an auspex root.
// auspex-view <root> --export <dir> <exam>: write one exam's pages as a folder of files, and serve nothing.
var port = 0;
var open = false;
var signingIn = false;
string? root = null, export = null, exam = null;
for (var i = 0; i < args.Length; i++)
{
    if (args[i] == "--port" && i + 1 < args.Length && int.TryParse(args[i + 1], out var p)) { port = p; i++; }
    else if (args[i] == "--public") open = true;
    else if (args[i] == "--sign-in") signingIn = true;
    else if (args[i] == "--export" && i + 1 < args.Length) export = args[++i];
    else if (!args[i].StartsWith("--", StringComparison.Ordinal) && root is null) root = args[i];
    else if (!args[i].StartsWith("--", StringComparison.Ordinal) && export is not null && exam is null) exam = args[i];
    else return Usage($"unexpected argument: {args[i]}");
}
if (root is null) return Usage("no auspex root given");
root = Path.GetFullPath(root);
if (!Directory.Exists(root)) return Usage($"not a directory: {root}");
if (open && signingIn) return Usage("--public and --sign-in are two modes; give one");

if (export is not null)
{
    if (exam is null) return Usage("--export writes one exam: auspex-view <root> --export <dir> <exam>");
    if (open || signingIn) return Usage("--export serves nothing, so it takes no mode");
    try
    {
        var made = await Export.Run(root, exam, export);
        Console.WriteLine($"{exam}: {made.Pages} pages, {made.Json} JSON answers and {made.Assets} assets in {made.Dir}");
        if (made.Absent.Count > 0) Console.WriteLine($"{exam}: its text links to {(made.Absent.Count == 1 ? "a try" : $"{made.Absent.Count} tries")} this root does not hold ({string.Join(", ", made.Absent)}); the words are there, without the link");
        Console.WriteLine("Put the folder on any server of static files, under any path. To look at it here: python3 -m http.server -d <the folder>");
        return 0;
    }
    catch (InvalidOperationException e) { Console.Error.WriteLine($"auspex-view: {e.Message}"); return 1; }
}

SignIn? signIn = null;
IReadOnlySet<string>? publicExams = null;
if (signingIn)
{
    (signIn, var problem) = SignIn.FromEnvironment(Environment.GetEnvironmentVariable);
    if (signIn is null) return Usage(problem!);
    (publicExams, problem) = PublicExams.Read(root);
    if (publicExams is null) return Usage(problem!);
}

var (app, url) = await Server.Start(root, port, open, signIn, publicExams);
Console.WriteLine(url);
await app.WaitForShutdownAsync();
return 0;

static int Usage(string problem)
{
    Console.Error.WriteLine($"auspex-view: {problem}");
    Console.Error.WriteLine("usage: auspex-view <auspex root> [--port N] [--public | --sign-in]");
    Console.Error.WriteLine("       auspex-view <auspex root> --export <dir> <exam>");
    Console.Error.WriteLine("  <auspex root> is the directory holding auspex's bank/ and exams/.");
    Console.Error.WriteLine("  --public listens on every address and asks for no token: only for a root made to be published.");
    Console.Error.WriteLine("  --sign-in listens on every address; the exams the root's public.json names are open, the rest need a Google");
    Console.Error.WriteLine($"    account of one domain. It reads {SignIn.ClientIdVariable}, {SignIn.ClientSecretVariable} and {SignIn.DomainVariable}.");
    Console.Error.WriteLine("  --export writes one exam's pages into <dir> as files, for a server of static files; give it a root made by `auspex publish`.");
    return 2;
}
