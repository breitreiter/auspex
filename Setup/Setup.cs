using System.Text;

namespace Auspex;

/// <summary>
/// <c>auspex setup</c>: ask a person for each variable this machine's config names and nothing sets, keep it in the
/// env file, try each key where it is used, and exit (the user, 2026-12-12; until then a wizard of providers and
/// jobs, project/archive/setup/). The config is written by the user's coding agent, which names a secret as
/// <c>${VAR}</c> and never sees its value: this verb is the one place a key is typed. Plain lines, so an agent can
/// read what it said. With no terminal nothing is asked: the same lines, and what is still not set.
/// </summary>
static class Setup
{
    /// <summary>Reads one value for a variable from the person, unseen, or null when they skip it.</summary>
    public delegate string? Ask(NamedVariable variable);

    /// <param name="again">Variables to ask for though they are set: a key to replace.</param>
    public static async Task<int> RunAsync(string root, List<string> again, TextWriter output, Ask? ask, string? envPath = null, HttpClient? http = null)
    {
        var examsDir = Path.Combine(root, Layout.ExamsDir);
        envPath ??= EnvFile.DefaultPath();
        // Setup starts a root wherever it is run, so it says where, in full: run from the wrong directory, that is how a person notices.
        var fresh = !Directory.Exists(examsDir);
        if (SetupFiles.Ensure(examsDir) is { Count: > 0 } wrote)
        {
            output.WriteLine($"{(fresh ? "There was no exams/ directory here, so setup made one" : "Setup wrote into")}: {Path.GetFullPath(examsDir)}");
            foreach (var (path, what) in wrote) output.WriteLine($"  {Path.GetFileName(path)}: {what}");
            if (fresh) output.WriteLine("If your exams live somewhere else, delete that directory and run setup there.");
            output.WriteLine();
        }

        var variables = Named.Variables(examsDir);
        var unnamed = again.Where(n => variables.All(v => v.Name != n)).ToList();
        foreach (var name in unnamed)
        {
            if (!EnvFile.IsName(name)) throw new AuspexException($"{name} is not a variable's name");
            variables.Add(new(name, []));
        }
        if (variables.Count == 0)
        {
            output.WriteLine("No key is needed yet: the config here names no variable.");
            output.WriteLine("When an exam needs a provider, your coding agent adds it to exams/nb.json or exams/auspex.json with its key written as ${NAME}. Run `auspex setup` again then, and it asks you for the key.");
            return 0;
        }

        // Where a variable is used, short: the first place and how many more. `setup --check` lists them all.
        string Used(NamedVariable v) => v.Where.Count == 0 ? "No config here names it yet, so nothing uses it until an entry says ${" + v.Name + "}."
            : $"Used by {v.Where[0]}{(v.Where.Count > 1 ? $" and {v.Where.Count - 1} more {(v.Where.Count == 2 ? "place" : "places")}" : "")}.";
        var wanted = variables.Where(v => !Named.IsSet(v.Name) || again.Contains(v.Name)).ToList();
        foreach (var v in variables.Except(wanted)) output.WriteLine($"{v.Name} is {SetupCheck.KeySource(v.Name, envPath)}.");
        if (ask is null)
        {
            foreach (var v in wanted) output.WriteLine($"{v.Name} is {SetupCheck.KeySource(v.Name, envPath) ?? "not set"}. {Used(v)}");
            if (wanted.Count > 0)
            {
                output.WriteLine("Nothing was asked, because there is no terminal here. Ask the user to run this in their own terminal:");
                output.WriteLine($"  {ForTheUser(root, again)}");
            }
            return 0;
        }
        // A value exported in the shell wins over the env file, so one kept there would be ignored by the next run: said, since setup cannot unset it.
        var exported = wanted.Where(v => SetupCheck.KeySource(v.Name, envPath) is { } source && source.Contains("environment")).Select(v => v.Name).ToList();

        var entered = new HashSet<string>();
        foreach (var v in wanted)
        {
            output.WriteLine();
            var now = SetupCheck.KeySource(v.Name, envPath) is { } held ? $"{held}. A new value replaces it" : "not set";
            output.WriteLine($"{v.Name} is {now}. {Used(v)}");
            output.WriteLine("Paste or type its value and press Enter. Nothing is shown as you type. Enter alone skips it.");
            var value = ask(v)?.Trim();
            if (string.IsNullOrEmpty(value)) { output.WriteLine("Skipped. Nothing was changed."); continue; }
            EnvFile.Set(envPath, v.Name, value);
            Environment.SetEnvironmentVariable(v.Name, value);
            entered.Add(v.Name);
            output.WriteLine($"Kept in {envPath}.");
            if (exported.Contains(v.Name)) output.WriteLine($"{v.Name} is also exported in your shell, and that value wins over the env file in every later run: unset it there, or change it there too.");
        }

        var tried = Named.Places(examsDir).Where(p => p.Variables.Any(entered.Contains)).ToList();
        if (tried.Count > 0) output.WriteLine();
        var refused = false;
        foreach (var place in tried)
        {
            var result = await Named.Try(place, http);
            refused |= result.Status == KeyCheckStatus.Failed;
            output.WriteLine($"Tried {Named.Said(place, result)}");
        }
        if (refused) output.WriteLine("To enter one again: `auspex setup <NAME>`.");
        if (variables.Where(v => !Named.IsSet(v.Name)).Select(v => v.Name).ToList() is { Count: > 0 } left)
            output.WriteLine($"\nStill not set: {string.Join(", ", left)}.");
        if (entered.Count > 0) output.WriteLine("`auspex setup --check` shows what is set; with `--probe` it tries every key and lists the models each reaches.");
        return 0;
    }

    /// <summary>
    /// `auspex setup` as a line a person can paste into any terminal: the directory first, since setup works on the
    /// root it is run in, and this program by its full path, since `auspex` may be a command only in the agent's shell
    /// (a function, a source build) and not in the person's.
    /// </summary>
    public static string ForTheUser(string root, IEnumerable<string> names)
    {
        static string Quoted(string path) => path.All(c => char.IsLetterOrDigit(c) || c is '/' or '.' or '_' or '-' or ':' or '\\') ? path : $"'{path.Replace("'", "'\\''")}'";
        var program = Environment.ProcessPath is { } process && Path.GetFileNameWithoutExtension(process) == "dotnet" && Environment.GetCommandLineArgs() is [var dll, ..]
            ? $"dotnet {Quoted(Path.GetFullPath(dll))}" : Quoted(Environment.ProcessPath ?? "auspex");
        return $"cd {Quoted(Path.GetFullPath(root))} && {program} setup{string.Concat(names.Select(n => " " + n))}";
    }

    /// <summary>
    /// The person at the terminal, or null when there is none. Every value is read unseen. What was typed before the
    /// prompt is thrown away, and so is what a paste leaves after its Enter (the line feed of a CRLF), which the next
    /// prompt would otherwise take for an answer.
    /// </summary>
    public static Ask? Terminal() => Console.IsInputRedirected || Console.IsOutputRedirected ? null : _ =>
    {
        static void Drain() { while (Console.KeyAvailable) Console.ReadKey(intercept: true); }
        Drain();
        Console.Write("> ");
        var typed = new StringBuilder();
        while (Console.ReadKey(intercept: true) is var key && key.Key != ConsoleKey.Enter && key.KeyChar is not ('\r' or '\n'))
        {
            if (key.Key == ConsoleKey.Backspace) { if (typed.Length > 0) typed.Length--; }
            else if (!char.IsControl(key.KeyChar)) typed.Append(key.KeyChar);
        }
        Thread.Sleep(50);
        Drain();
        Console.WriteLine();
        return typed.ToString();
    };
}
