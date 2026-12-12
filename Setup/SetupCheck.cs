namespace Auspex;

/// <summary>
/// <c>auspex setup --check</c>: what this machine is set up for, read from its config and nothing else, as plain
/// lines for a coding agent. One line per variable the config names and per place a key is used; anything to fix is
/// a line starting <c>problem:</c> and makes the exit 1. It never prints a value, and calls no provider unless
/// <c>--probe</c>, which tries every key and lists the models each reaches.
/// </summary>
static class SetupCheck
{
    public static async Task<int> RunAsync(string root, bool probe, TextWriter output, HttpClient? http = null, string? envPath = null)
    {
        var examsDir = Path.Combine(root, Layout.ExamsDir);
        envPath ??= EnvFile.DefaultPath();
        var problems = new List<string>();
        var files = new[] { Layout.AuspexConfigFile, SetupFiles.NbFile }.Select(f => Path.Combine(examsDir, f)).ToList();
        output.WriteLine($"config: {string.Join(", ", files.Select(f => File.Exists(f) ? Shown(f) : $"{Shown(f)} missing"))}");
        foreach (var missing in files.Where(f => !File.Exists(f)))
            problems.Add($"{Shown(missing)} does not exist; run `auspex setup`, which writes one the playground runs on and asks for nothing when no key is needed");
        output.WriteLine($"env: {envPath}{EnvMode(envPath)}");
        output.WriteLine(NbLine(examsDir, problems));
        output.WriteLine(SandboxLine(examsDir));

        foreach (var v in Named.Variables(examsDir))
        {
            output.WriteLine($"variable {v.Name}: {KeySource(v.Name, envPath) ?? "not set"}; named in {string.Join("; ", v.Where)}");
            if (!Named.IsSet(v.Name)) problems.Add($"{v.Name} is not set (not in the environment or {envPath}); ask the user to run `auspex setup` at a terminal, which asks for it unseen");
        }
        foreach (var place in Named.LiteralKeys(examsDir))
            problems.Add($"{place} holds its key as written, where a coding agent can read it: write it as ${{SOME_NAME}} and ask the user to run `auspex setup`");
        foreach (var place in Named.Places(examsDir))
        {
            if (!probe) { output.WriteLine($"uses a key: {place.Label}{(place.Dialect is null ? $" (cannot be tried: {place.WhyNot})" : "")}"); continue; }
            var result = await Named.Try(place, http);
            output.WriteLine($"tried {Named.Said(place, result, show: 60)}");
            // A refused key is to fix. Anything else (a model not loaded, a server that lists no models this way) is said on the line above and is not setup's to judge.
            if (result is { Status: KeyCheckStatus.Failed, Reading: KeyCheck.Refused }) problems.Add($"{place.Label}: {result.Reading}; {(Named.In(place.Key).ToList() is { Count: > 0 } names ? $"ask the user to run `auspex setup {string.Join(" ", names)}`" : "it names no variable for its key (api_key, as ${NAME})")}");
        }

        foreach (var problem in problems) output.WriteLine($"problem: {problem}");
        // `auspex` may be a command in this shell only (a function, a source build): the line the user can paste anywhere.
        if (problems.Any(p => p.Contains("ask the user to run"))) output.WriteLine($"for the user's terminal: {Setup.ForTheUser(root, [])}");
        if (problems.Count == 0) output.WriteLine("nothing to fix: every variable the config here names is set");
        return problems.Count == 0 ? 0 : 1;
    }

    /// <summary>Where a variable is set: the env file or the environment (which wins). Never its value.</summary>
    public static string? KeySource(string name, string envPath)
    {
        // The environment wins when both hold a value; one exported empty holds none.
        if (Environment.GetEnvironmentVariable(name) is not { Length: > 0 } value) return null;
        var inFile = File.Exists(envPath) ? EnvFile.Parse(envPath).Where(v => v.Name == name).Select(v => v.Value).LastOrDefault() : null;
        return inFile is null ? "set in the environment" : inFile == value ? "set in the env file" : "set in the environment, which overrides another value in the env file";
    }

    /// <summary>A repository path as the user would type it here: relative to the current directory, the platform's separators.</summary>
    public static string Shown(string path)
    {
        var relative = Path.GetRelativePath(Directory.GetCurrentDirectory(), path);
        return relative.StartsWith("..") ? path : relative;
    }

    static string NbLine(string examsDir, List<string> problems)
    {
        var path = (string?)Named.Read(Path.Combine(examsDir, Layout.AuspexConfigFile))?["nb"]?["path"] ?? "nb";
        var found = path.Contains('/') || path.Contains('\\')
            ? (File.Exists(Path.GetFullPath(Path.Combine(examsDir, path))) ? Path.GetFullPath(Path.Combine(examsDir, path)) : null)
            : Runner.FindOnPath(path);
        if (found is null) problems.Add($"nb not found ('{path}', exams/auspex.json nb.path, else PATH); every exam needs it");
        return $"nb: {found ?? "not found"}";
    }

    /// <summary>What a try through Harbor needs of this machine, as found on PATH: said, and never a problem, since an exam on the built-in harness needs none of it. docs/podman.md is how to get there.</summary>
    static string SandboxLine(string examsDir)
    {
        var harbor = Named.Read(Path.Combine(examsDir, Layout.AuspexConfigFile))?["harbor"];
        var (engine, uv) = ((string?)harbor?["engine"] ?? "podman", (string?)harbor?["uv"] ?? "uv");
        string Found(string tool) => Runner.FindOnPath(tool) is null ? $"{tool} not found" : $"{tool} found";
        var ready = Runner.FindOnPath(engine) is not null && Runner.FindOnPath(uv) is not null;
        return $"sandbox: {Found(engine)}, {Found(uv)}; {(ready ? "a run through Harbor checks the rest before it starts" : "needed only for a coding agent in a container")} (docs/podman.md)";
    }

    static string EnvMode(string path)
    {
        if (!File.Exists(path)) return " (not written yet)";
        if (OperatingSystem.IsWindows()) return "";
        var mode = File.GetUnixFileMode(path);
        return (mode & (UnixFileMode.GroupRead | UnixFileMode.OtherRead)) != 0 ? " (others can read it: chmod 600)" : " (mode 600)";
    }
}
