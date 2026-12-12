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
    /// <summary>Reads one value for a variable from the person, or null when they skip it. A secret is read unseen.</summary>
    public delegate string? Ask(NamedVariable variable);

    /// <param name="again">Variables to ask for though they are set: a key to replace.</param>
    public static async Task<int> RunAsync(string root, List<string> again, TextWriter output, Ask? ask, string? envPath = null, HttpClient? http = null)
    {
        var examsDir = Path.Combine(root, Layout.ExamsDir);
        envPath ??= EnvFile.DefaultPath();
        foreach (var (path, what) in SetupFiles.Ensure(examsDir)) output.WriteLine($"wrote {SetupCheck.Shown(path)}: {what}");

        var variables = Named.Variables(examsDir);
        foreach (var name in again.Where(n => variables.All(v => v.Name != n)))
        {
            if (!EnvFile.IsName(name)) throw new AuspexException($"{name} is not a variable's name");
            variables.Add(new(name, Secret: true, ["named on the command line; no config names it yet"]));
        }
        if (variables.Count == 0)
        {
            output.WriteLine($"The config here names no variable, so there is no key to ask for. `auspex run playground` needs none.");
            output.WriteLine("When an exam needs a provider, your coding agent adds it to exams/nb.json or exams/auspex.json with its key as ${NAME}; run `auspex setup` again then.");
            return 0;
        }

        var wanted = variables.Where(v => !Named.IsSet(v.Name) || again.Contains(v.Name)).ToList();
        foreach (var v in variables.Except(wanted)) output.WriteLine($"{v.Name}: {SetupCheck.KeySource(v.Name, EnvFile.Names(envPath))}");
        if (ask is null)
        {
            foreach (var v in wanted) output.WriteLine($"{v.Name}: not set; named in {string.Join("; ", v.Where)}");
            if (wanted.Count > 0) output.WriteLine($"No terminal here, so nothing was asked. Ask the user to run `auspex setup` at a terminal: it asks for {(wanted.Count == 1 ? "this one" : "these")} and tries {(wanted.Count == 1 ? "it" : "them")}.");
            return 0;
        }

        var entered = new HashSet<string>();
        foreach (var v in wanted)
        {
            output.WriteLine();
            output.WriteLine($"{v.Name}, named in {string.Join("; ", v.Where)}");
            output.WriteLine(v.Secret ? "  Paste it and press Enter. Nothing is shown as you type. Enter alone skips it." : "  Type it and press Enter. Enter alone skips it.");
            var value = ask(v)?.Trim();
            if (string.IsNullOrEmpty(value)) { output.WriteLine("  skipped"); continue; }
            EnvFile.Set(envPath, v.Name, value);
            Environment.SetEnvironmentVariable(v.Name, value);
            entered.Add(v.Name);
            output.WriteLine($"  kept in {envPath}");
        }

        var tried = Named.Places(examsDir).Where(p => p.Variables.Any(entered.Contains)).ToList();
        if (tried.Count > 0) output.WriteLine();
        var refused = false;
        foreach (var place in tried)
        {
            var result = await Named.Try(place, http);
            refused |= result.Status == KeyCheckStatus.Failed;
            output.WriteLine($"tried {Named.Said(place, result)}");
        }
        if (refused) output.WriteLine("To enter one again: `auspex setup <NAME>`.");
        var left = variables.Where(v => !Named.IsSet(v.Name)).Select(v => v.Name).ToList();
        if (left.Count > 0) output.WriteLine($"Still not set: {string.Join(", ", left)}.");
        output.WriteLine("`auspex setup --check` says all of this again, for you or your coding agent; `--probe` tries every key and lists the models each reaches.");
        return 0;
    }

    /// <summary>The person at the terminal, or null when there is none.</summary>
    public static Ask? Terminal() => Console.IsInputRedirected || Console.IsOutputRedirected ? null : v =>
    {
        Console.Write("  > ");
        if (!v.Secret) return Console.ReadLine();
        var typed = new StringBuilder();
        while (Console.ReadKey(intercept: true) is var key && key.Key != ConsoleKey.Enter)
        {
            if (key.Key == ConsoleKey.Backspace) { if (typed.Length > 0) typed.Length--; }
            else if (!char.IsControl(key.KeyChar)) typed.Append(key.KeyChar);
        }
        Console.WriteLine();
        return typed.ToString();
    };
}
