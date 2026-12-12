using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Auspex;

/// <summary>
/// What setup writes into <c>exams/</c>, and only where it is missing: an auspex.json and an nb.json the playground
/// runs on, and <c>exams/.gitignore</c>. Setup never edits a config file that exists: what a machine's config says
/// is its author's, a person or their agent.
/// </summary>
static class SetupFiles
{
    public const string NbFile = "nb.json", GitIgnore = ".gitignore";

    /// <summary>What in exams/ names this machine, and so is never committed.</summary>
    public static readonly string[] Ignored = [Layout.AuspexConfigFile, NbFile];

    static readonly JsonSerializerOptions Write = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>A fresh nb.json: nb's Mock provider, which the playground exam runs on with no key.</summary>
    static JsonObject FreshNb() => new()
    {
        ["Harness"] = "nb",
        ["ActiveProvider"] = "Mock",
        ["Trust"] = false,
        ["ChatProviders"] = new JsonArray(new JsonObject { ["Name"] = "Mock", ["Response"] = "OK" }),
    };

    /// <summary>A fresh auspex.json: nb on PATH and its config beside this file. The examples are not copied, since they route through a gateway a new user does not have.</summary>
    static JsonObject FreshAuspex() => new() { ["nb"] = new JsonObject { ["config"] = NbFile } };

    /// <summary>The machine's files, each written where it is missing. Returns what was written, each with what it is.</summary>
    public static List<(string Path, string What)> Ensure(string examsDir)
    {
        var wrote = new List<(string, string)>();
        if (Path.Combine(examsDir, Layout.AuspexConfigFile) is var auspex && !File.Exists(auspex)) { Save(auspex, FreshAuspex()); wrote.Add((auspex, "where nb is (on your PATH) and where its config is")); }
        if (Path.Combine(examsDir, NbFile) is var nb && !File.Exists(nb)) { Save(nb, FreshNb()); wrote.Add((nb, "nb's config, with the scripted provider the playground runs on")); }
        if (EnsureGitIgnore(examsDir)) wrote.Add((Path.Combine(examsDir, GitIgnore), "keeps those two files out of git"));
        return wrote;
    }

    /// <summary>
    /// Adds to <c>exams/.gitignore</c> each of the machine's files that git does not already ignore here (a repository
    /// whose own .gitignore names them, as Auspex's does, gets no second file). Returns whether it changed.
    /// </summary>
    public static bool EnsureGitIgnore(string examsDir)
    {
        var path = Path.Combine(examsDir, GitIgnore);
        var lines = File.Exists(path) ? File.ReadAllLines(path).ToList() : [];
        Directory.CreateDirectory(examsDir);
        bool Ignores(string file) => Subprocess.Run("git", ["check-ignore", "-q", file], examsDir) is { Started: true, ExitCode: 0 };
        var missing = Ignored.Where(f => !lines.Any(l => l.Trim() == f || l.Trim() == "/" + f) && !Ignores(f)).ToList();
        if (missing.Count == 0) return false;
        if (lines.Count == 0) lines.Add("# Written by auspex setup: this machine's config; keys live in your profile, never here.");
        lines.AddRange(missing);
        Directory.CreateDirectory(examsDir);
        File.WriteAllText(path, string.Join('\n', lines) + "\n");
        return true;
    }

    static void Save(string path, JsonObject root)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, root.ToJsonString(Write) + "\n");
    }
}
