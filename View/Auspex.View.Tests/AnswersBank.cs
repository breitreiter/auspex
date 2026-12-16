using System.Diagnostics;
using System.Text.Json.Nodes;

namespace Auspex.View.View.Tests;

/// <summary>
/// An auspex root with an exam and a real bank, made once for the tests that share it: auspex's own scripted
/// exam with known answers (Auspex.Tests/exams/axes-answers), one try of three of its configurations in each of its two scenarios, run and graded by
/// the auspex built beside these tests. No model: nb's Mock provider, as auspex's own tests use it.
/// </summary>
public sealed class AnswersBank : IDisposable
{
    public const string Exam = "axes-answers";
    readonly string _temp = Directory.CreateTempSubdirectory("auspex-answers-").FullName;

    public string Root { get; }
    public static readonly string[] Scenarios = ["billing", "returns"];

    /// <summary>The id of each configuration's one try in each scenario, by name@scenario.</summary>
    public Dictionary<string, string> Tries { get; } = [];

    public AnswersBank()
    {
        Root = Path.Combine(_temp, "auspex");
        var repo = RepoRoot();
        Copy(Path.Combine(repo, "Auspex.Tests", "exams", Exam), Path.Combine(Root, "exams", Exam));
        Copy(Path.Combine(repo, "fixtures", "note"), Path.Combine(Root, "fixtures", "note"));
        File.Copy(Path.Combine(repo, "exams", "nb.example.json"), Path.Combine(Root, "exams", "nb.json"));
        var nb = Environment.GetEnvironmentVariable("NB_PATH") ?? Path.GetFullPath(Path.Combine(repo, "..", "nb", "bin", "Debug", "net10.0", "nb"));
        File.WriteAllText(Path.Combine(Root, "exams", "auspex.json"), new JsonObject { ["nb"] = new JsonObject { ["path"] = nb, ["config"] = "nb.json" } }.ToJsonString());
        var examFile = Path.Combine(Root, "exams", Exam, "exam.json");
        var exam = JsonNode.Parse(File.ReadAllText(examFile))!;
        exam["tries"] = 1;
        File.WriteAllText(examFile, exam.ToJsonString());
        // Committed, since `auspex run` asks that an exam and its fixtures be.
        Git("init", "-q");
        Git("add", "-A");
        Git("-c", "user.name=test", "-c", "user.email=test@example.invalid", "commit", "-q", "-m", "test");

        // shipped, rewritten (made from it) and long, each in both scenarios; terse-two and rewritten-long are never run.
        foreach (var name in new[] { "shipped", "rewritten", "long" })
            foreach (var scenario in Scenarios)
            {
                var before = Made();
                Cli("run", Exam, "--configuration", name, "--scenario", scenario);
                Tries[$"{name}@{scenario}"] = Made().Except(before).Single();
            }
        // A practice try of one of them: made to be read, in no number.
        var made = Made();
        Cli("run", Exam, "--configuration", "shipped", "--scenario", "billing", "--practice");
        Practice = Made().Except(made).Single();
        Cli("grade", Exam);
        // A second practice try, lost: its stage did not run, as a provider's limit leaves one.
        made = Made();
        Cli("run", Exam, "--configuration", "shipped", "--scenario", "billing", "--practice");
        Lost = Made().Except(made).Single();
        foreach (var stage in Directory.GetDirectories(Path.Combine(Root, "bank", Exam, "tries", Lost, "stages")))
        {
            File.WriteAllText(Path.Combine(stage, "status"), "failed\n");
            var manifest = JsonNode.Parse(File.ReadAllText(Path.Combine(stage, "manifest.json")))!.AsObject();
            manifest["status"] = "failed"; manifest["status_reason"] = "did not run: rate_limited";
            File.WriteAllText(Path.Combine(stage, "manifest.json"), manifest.ToJsonString());
        }
    }

    /// <summary>The id of the one lost try, a practice try of shipped whose stage did not run.</summary>
    public string Lost { get; private set; } = "";

    /// <summary>The id of the one practice try (`auspex run --practice`), of shipped.</summary>
    public string Practice { get; private set; } = "";

    HashSet<string> Made() => Directory.Exists(Path.Combine(Root, "bank", Exam, "tries")) ? [.. Directory.GetDirectories(Path.Combine(Root, "bank", Exam, "tries")).Select(d => Path.GetFileName(d)!)] : [];

    /// <summary>Run the auspex built in this repository over the root, and give what it printed.</summary>
    public string Cli(params string[] args)
    {
        var start = new ProcessStartInfo("dotnet", [Path.Combine(RepoRoot(), "bin", "Debug", "net10.0", "auspex.dll"), "--root", Root, .. args]) { RedirectStandardOutput = true, RedirectStandardError = true };
        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        process.WaitForExit();
        Assert.True(process.ExitCode == 0, $"auspex {string.Join(' ', args)} exited {process.ExitCode}: {error.Result}");
        return output.Result;
    }

    void Git(params string[] args)
    {
        using var process = Process.Start(new ProcessStartInfo("git", args) { WorkingDirectory = Root, RedirectStandardError = true })!;
        process.WaitForExit();
        Assert.True(process.ExitCode == 0, $"git {string.Join(' ', args)}: {process.StandardError.ReadToEnd()}");
    }

    public void Dispose() => Directory.Delete(_temp, recursive: true);

    static void Copy(string from, string to)
    {
        foreach (var file in Directory.GetFiles(from, "*", SearchOption.AllDirectories))
        {
            var target = Path.Combine(to, Path.GetRelativePath(from, file));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target);
            if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(target, File.GetUnixFileMode(file));
        }
    }

    /// <summary>The repository's root: the directory holding Auspex.csproj, above the viewer's.</summary>
    static string RepoRoot()
    {
        var dir = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(dir, "Auspex.csproj"))) dir = Path.GetDirectoryName(dir) ?? throw new InvalidOperationException("Auspex.csproj not found above the tests");
        return dir;
    }
}
