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
        foreach (var (path, what) in SetupFiles.Ensure(examsDir)) output.WriteLine($"wrote {SetupCheck.Shown(path)}: {what}");

        var variables = Named.Variables(examsDir);
        foreach (var name in again.Where(n => variables.All(v => v.Name != n)))
        {
            if (!EnvFile.IsName(name)) throw new AuspexException($"{name} is not a variable's name");
            variables.Add(new(name, ["named on the command line; no config names it yet"]));
        }
        if (variables.Count == 0)
        {
            output.WriteLine($"The config here names no variable, so there is no key to ask for. `auspex run playground` needs none.");
            output.WriteLine("When an exam needs a provider, your coding agent adds it to exams/nb.json or exams/auspex.json with its key as ${NAME}; run `auspex setup` again then.");
            return 0;
        }

        var wanted = variables.Where(v => !Named.IsSet(v.Name) || again.Contains(v.Name)).ToList();
        foreach (var v in variables.Except(wanted)) output.WriteLine($"{v.Name}: {SetupCheck.KeySource(v.Name, envPath)}");
        if (ask is null)
        {
            foreach (var v in wanted) output.WriteLine($"{v.Name}: {SetupCheck.KeySource(v.Name, envPath) ?? "not set"}; {(Named.IsSet(v.Name) ? "to be asked for again" : $"named in {string.Join("; ", v.Where)}")}");
            if (wanted.Count > 0) output.WriteLine($"No terminal here, so nothing was asked. Ask the user to run `auspex setup{(again.Count > 0 ? " " + string.Join(" ", again) : "")}` at a terminal: it asks for {(wanted.Count == 1 ? "this one" : "these")} and tries {(wanted.Count == 1 ? "it" : "them")}.");
            return 0;
        }
        // A value exported in the shell wins over the env file, so one kept there would be ignored by the next run: said, since setup cannot unset it.
        var exported = wanted.Where(v => SetupCheck.KeySource(v.Name, envPath) is { } source && source.Contains("environment")).Select(v => v.Name).ToList();

        var entered = new HashSet<string>();
        foreach (var v in wanted)
        {
            output.WriteLine();
            output.WriteLine($"{v.Name}, named in {string.Join("; ", v.Where)}");
            output.WriteLine("  Paste or type it and press Enter. Nothing is shown. Enter alone skips it.");
            var value = ask(v)?.Trim();
            if (string.IsNullOrEmpty(value)) { output.WriteLine("  skipped"); continue; }
            EnvFile.Set(envPath, v.Name, value);
            Environment.SetEnvironmentVariable(v.Name, value);
            entered.Add(v.Name);
            output.WriteLine($"  kept in {envPath}");
            if (exported.Contains(v.Name)) output.WriteLine($"  {v.Name} is also exported in your shell, and that value wins over the env file in every later run: unset it there, or change it there too.");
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

    /// <summary>
    /// The person at the terminal, or null when there is none. Every value is read unseen. What was typed before the
    /// prompt is thrown away, and so is what a paste leaves after its Enter (the line feed of a CRLF), which the next
    /// prompt would otherwise take for an answer.
    /// </summary>
    public static Ask? Terminal() => Console.IsInputRedirected || Console.IsOutputRedirected ? null : _ =>
    {
        static void Drain() { while (Console.KeyAvailable) Console.ReadKey(intercept: true); }
        Drain();
        Console.Write("  > ");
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
