using Auspex.View;

// auspex-view <root> [--port N] [--public]: serve the exams in the bank of an auspex root.
var port = 0;
var open = false;
string? root = null;
for (var i = 0; i < args.Length; i++)
{
    if (args[i] == "--port" && i + 1 < args.Length && int.TryParse(args[i + 1], out var p)) { port = p; i++; }
    else if (args[i] == "--public") open = true;
    else if (!args[i].StartsWith("--", StringComparison.Ordinal) && root is null) root = args[i];
    else return Usage($"unexpected argument: {args[i]}");
}
if (root is null) return Usage("no auspex root given");
root = Path.GetFullPath(root);
if (!Directory.Exists(root)) return Usage($"not a directory: {root}");

var (app, url) = await Server.Start(root, port, open);
Console.WriteLine(url);
await app.WaitForShutdownAsync();
return 0;

static int Usage(string problem)
{
    Console.Error.WriteLine($"auspex-view: {problem}");
    Console.Error.WriteLine("usage: auspex-view <auspex root> [--port N] [--public]");
    Console.Error.WriteLine("  <auspex root> is the directory holding auspex's bank/ and exams/.");
    Console.Error.WriteLine("  --public listens on every address and asks for no token: only for a root made to be published.");
    return 2;
}
