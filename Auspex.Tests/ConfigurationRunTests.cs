using System.Text.Json.Nodes;
using Auspex;

namespace Auspex.Tests;

/// <summary>
/// A configuration run bare against nb's Mock provider: its files laid over the checkout along its chain, the declared
/// parameters handed to the program, a try kept under an id of its own, and a configuration whose content changed stopped.
/// </summary>
public class ConfigurationRunTests
{
    /// <summary>
    /// smoke as two stages and four configurations: shipped (a README laid over the checkout), rewritten made from it
    /// (another README laid after), and each with a terse one made from it (a parameter the program reads).
    /// </summary>
    internal static TestRepo Smoke(Action<JsonObject>? edit = null)
    {
        var repo = new TestRepo();
        repo.CopyExam("smoke");
        repo.Write("smoke/values/docs/shipped/README.md", "shipped\n");
        repo.Write("smoke/values/docs/rewritten/README.md", "rewritten\n");
        repo.Write("smoke/program.nb", "provider {{provider}}\nharness {{harness}}\nloop 2\nbudget tool_calls 3\napproval bash *\n# tone {{param.TONE}}, configuration {{configuration}}\nrun {{prompt}}\n");
        repo.EditJson("smoke/exam.json", e =>
        {
            e.Remove("hooks");
            e["tries"] = 1;
            e["params"] = JsonNode.Parse("""{ "TONE": { "default": "plain" } }""");
            e["stages"] = JsonNode.Parse("""
                [ { "id": "read", "prompt": "MOCK:tool=bash cat README.md" },
                  { "id": "write", "prompt": "MOCK:tool=bash echo mine > made.txt" } ]
                """);
            e["configurations"] = JsonNode.Parse("""
                {
                  "shipped":         { "provider": "Mock", "model": "mock", "files": { "path": "values/docs/shipped" }, "labels": { "docs": "shipped", "tone": "plain" } },
                  "shipped-terse":   { "from": "shipped", "set": { "TONE": "terse" }, "note": "tersely", "labels": { "tone": "terse" } },
                  "rewritten":       { "from": "shipped", "files": { "path": "values/docs/rewritten" }, "note": "the README rewritten", "labels": { "docs": "rewritten" } },
                  "rewritten-terse": { "from": "rewritten", "set": { "TONE": "terse" }, "note": "tersely", "labels": { "tone": "terse" } }
                }
                """);
            e["baseline"] = "shipped";
            e["grading"] = JsonNode.Parse("""
                { "checks": { "exit_ok": { "exit_reason": "ok" }, "wrote": { "files_touched": { "paths": ["made.txt"], "mode": "exactly" } } }, "correctness": ["exit_ok"] }
                """);
            edit?.Invoke(e);
        });
        return repo;
    }

    /// <summary>`auspex run smoke`, with --label, --configuration and --scenario as given: what the verb would make, made.</summary>
    internal static string Run(TestRepo repo, List<string>? labels = null, string? configuration = null, string? scenario = null)
    {
        var log = new StringWriter();
        var exam = repo.LoadExam("smoke");
        Runner.Run(repo.Root, exam, Exam.LoadConfig(repo.Root, []), null, null, "test", log, Verbs.ForRun(exam, configuration is null ? null : [configuration], labels, scenario));
        return log.ToString();
    }

    /// <summary>The tries in the bank, by the configuration each manifest names.</summary>
    static Dictionary<string, string> Tries(TestRepo repo) =>
        repo.TryDirs("smoke").ToDictionary(
            dir => JsonNode.Parse(File.ReadAllText(Path.Combine(dir, "stages", "1-read", "manifest.json")))!["configuration"]!["id"]!.GetValue<string>(), dir => dir);

    [Fact]
    public void EveryConfiguration_IsRunInItsOwnTry_NamedByAnId_WithItsNameInTheManifest()
    {
        using var repo = Smoke();
        var log = Run(repo);
        Assert.Contains("4 tries made: 4 whole", log);

        var tries = Tries(repo);
        Assert.Equal(4, tries.Count);
        Assert.All(tries.Values, dir => Assert.Matches(@"^\d{8}-\d{4}-[a-z0-9]{4}$", Path.GetFileName(dir)));

        var dir = tries["rewritten-terse"];
        var manifest = JsonNode.Parse(File.ReadAllText(Path.Combine(dir, "stages", "2-write", "manifest.json")))!;
        Assert.Equal(Path.GetFileName(dir), manifest["try"]!.GetValue<string>());
        Assert.StartsWith("sha256:", manifest["configuration"]!["hash"]!.GetValue<string>());
        Assert.Null(manifest["values"]);
        Assert.StartsWith("sha256:", manifest["workspace_hash"]!.GetValue<string>());

        // The files of its chain were in the checkout the agent met, the later laid over the earlier, and a declared parameter reached the program.
        Assert.Contains("rewritten", File.ReadAllText(Path.Combine(dir, "stages", "1-read", "transcript.jsonl")));
        Assert.Contains("# tone terse, configuration rewritten-terse", File.ReadAllText(Path.Combine(dir, "stages", "1-read", "program.nb")));
        Assert.Contains("# tone plain, configuration shipped", File.ReadAllText(Path.Combine(tries["shipped"], "stages", "1-read", "program.nb")));

        // The overlay is part of what a stage starts from: the diff holds only what the agent changed.
        var diff = File.ReadAllText(Path.Combine(dir, "stages", "2-write", "diff.patch"));
        Assert.Contains("made.txt", diff);
        Assert.DoesNotContain("README.md", diff);
        Assert.Equal("", File.ReadAllText(Path.Combine(dir, "stages", "1-read", "diff.patch")));

        // Nothing is left to make, and grading reads the tries where they are.
        Assert.Contains("nothing to make", Run(repo));
        var grades = Grade.Attempts(repo.Root, repo.LoadExam("smoke"), Bank.Select(repo.Root, repo.LoadExam("smoke")).Current, TextWriter.Null);
        Assert.Equal(8, grades.Count);
        Assert.All(grades, g => Assert.True(g.Pass));
        Assert.All(grades, g => Assert.Equal(g.Stage == "write" ? Verdict.Pass : Verdict.Fail, g.Checks!["wrote"].Result));
    }

    [Fact]
    public void TheReport_HasEveryConfigurationARow_AndEachOneAgainstTheBaseline()
    {
        using var repo = Smoke();
        Run(repo);
        Assert.Contains("nothing to make", Run(repo));

        var exam = repo.LoadExam("smoke");
        var current = Bank.Select(repo.Root, exam).Current;
        Grade.Attempts(repo.Root, exam, current, TextWriter.Null);
        var stats = Configurations.Compute(repo.Root, exam, current, Bank.Of(repo.Root, exam), Results.Collect(repo.Root, exam, current), null);
        Assert.Equal(Configurations.Schema, stats.Schema);
        Assert.All(stats.Configurations, c => Assert.Equal("made", c.State));
        Assert.Equal([2, 2, 2, 2], stats.Configurations.Select(c => c.CorrectnessChecks));
        Assert.Equal([null, "shipped", "shipped", "rewritten"], stats.Configurations.Select(c => c.From));
        Assert.Equal("nb on Mock; sets TONE; lays files over the checkout", stats.Configurations[3].Says);
        // Labels are inherited key by key along the chain, and counted by value.
        Assert.Equal(["rewritten"], stats.Configurations[3].Labels["docs"]);
        Assert.Equal(2, stats.Labels["tone"]["terse"]);
        Assert.Equal([("shipped-terse", "shipped"), ("rewritten", "shipped"), ("rewritten-terse", "shipped")], stats.Comparisons.Select(c => (c.Configuration, c.Against)));
        // By name over every scenario, and how many of a comparison's measures are confirmed, of those compared: counts for a page, which works out none.
        Assert.Equal(["shipped", "shipped-terse", "rewritten", "rewritten-terse"], stats.Totals!.Select(t => t.Name));
        Assert.All(stats.Totals!, t => Assert.Equal((exam.Tries, 0), (t.Tries, t.Stale)));
        Assert.Equal(0, stats.StaleTries);
        Assert.All(stats.Comparisons, c => Assert.True(c.ConfirmedDifferences is { Of: >= 2 } d && d.Confirmed <= d.Of));
        var docs = stats.Comparisons[1];
        Assert.Null(Assert.Single(docs.Cells).Scenario);
        Assert.Null(docs.Pooled);
        Assert.Equal(["lays 2 trees of files against 1 tree of files"], docs.Differs);
        Assert.Equal(["TONE: terse against not set"], stats.Comparisons[0].Differs);

        // A configuration written and not run is not run, in the row and in the comparison's own words.
        repo.EditJson("smoke/exam.json", e => e["configurations"]!["rewritten-warm"] = JsonNode.Parse("""{ "from": "rewritten", "set": { "TONE": "warm" }, "note": "warmly" }"""));
        exam = repo.LoadExam("smoke");
        current = Bank.Select(repo.Root, exam).Current;
        stats = Configurations.Compute(repo.Root, exam, current, Bank.Of(repo.Root, exam), Results.Collect(repo.Root, exam, current), null);
        Assert.Equal(["rewritten-warm"], stats.Configurations.Where(c => c.State == "not_run").Select(c => c.Key));
        Assert.Equal(5, stats.Configurations.Count);
        Assert.Contains("rewritten-warm against shipped: nothing to compare yet. Not run: the one scenario.", stats.Comparisons[3].Sentence);
    }

    [Fact]
    public void AConfigurationWhoseContentChanged_UnderTheNameItMadeTriesBy_Stops()
    {
        using var repo = Smoke();
        Run(repo);
        repo.Write("smoke/values/docs/rewritten/README.md", "rewritten again\n");
        // The stop, by the part that moved: in the configuration and in the one made from it, and in no other.
        var stopped = Assert.Throws<AuspexStop>(() => Run(repo));
        Assert.Contains("lays changed (", stopped.Message);
        Assert.Contains("rewritten", stopped.Message);
        Assert.DoesNotContain("shipped-terse", stopped.Message);
        Assert.Contains("give it a new name", stopped.Message);

        // Under a new name it is a new configuration: asked for alone it is made, and the others stand.
        repo.Write("smoke/values/docs/rewritten/README.md", "rewritten\n");
        repo.Write("smoke/values/docs/rewritten-2/README.md", "rewritten again\n");
        repo.EditJson("smoke/exam.json", e => e["configurations"]!["rewritten-2"] = JsonNode.Parse("""{ "from": "shipped", "note": "rewritten again", "files": { "path": "values/docs/rewritten-2" }, "labels": { "docs": "rewritten-2" } }"""));
        Assert.Contains("1 try made: 1 whole", Run(repo));
        Assert.Contains("nothing to make", Run(repo, configuration: "rewritten-2"));
        Assert.Equal(5, Tries(repo).Count);
    }

    [Fact]
    public void Run_MakesEveryConfiguration_OrTheOneNamed_OrThoseCarryingALabel()
    {
        using var repo = Smoke();
        Assert.Contains("1 try made: 1 whole", Run(repo, configuration: "shipped"));
        Assert.Equal(["shipped"], Tries(repo).Keys);

        // A label finds configurations, inherited ones included: the two terse ones, and of those the one whose docs are rewritten.
        Assert.Contains("1 try made: 1 whole", Run(repo, ["tone=terse", "docs=rewritten"]));
        Assert.Contains("1 try made: 1 whole", Run(repo, ["tone=terse"]));
        Assert.Equal(["rewritten-terse", "shipped", "shipped-terse"], Tries(repo).Keys.Order());

        // A plain run makes what every configuration lacks.
        repo.EditJson("smoke/exam.json", e => e["tries"] = 2);
        Assert.Contains("5 tries made: 5 whole", Run(repo));
        Assert.Contains("nothing to make", Run(repo, configuration: "shipped"));

        // The list, as an agent reads it (list/2): each configuration with what it was made from, its labels, what it says, and its tries.
        var listed = Verbs.Listed(repo.Root, repo.LoadExam("smoke"));
        Assert.Equal(["shipped", "shipped-terse", "rewritten", "rewritten-terse"], listed.Configurations.Select(c => c.Name));
        var terse = listed.Configurations[3];
        Assert.Equal(("rewritten", "nb on Mock; sets TONE; lays files over the checkout", "tersely"), (terse.From, terse.Says, terse.Note));
        Assert.Equal("docs=rewritten tone=terse", Labels.Format(terse.Labels));
        var tries = Assert.Single(terse.Tries);
        Assert.Equal((null, 2, 2, 0), (tries.Scenario, tries.Made, tries.Wanted, tries.Stale));
        Assert.Null(tries.Built);
        Assert.Equal(new Dictionary<string, int> { ["rewritten"] = 2, ["shipped"] = 2 }, listed.Labels["docs"]);
        Assert.Equal(["read", "write"], listed.Stages);
        var json = JsonNode.Parse(Scenarios.Json(new ListAnswer(ListAnswer.SchemaName, [listed]), Verbs.AnswerJson))!;
        Assert.Equal(("list/2", "shipped"), (json["schema"]!.GetValue<string>(), json["exams"]![0]!["configurations"]![1]!["from"]!.GetValue<string>()));

        Assert.Contains("one or the other", Assert.Throws<AuspexException>(() => Run(repo, ["docs=rewritten"], "shipped")).Message);
        Assert.Contains("has no such configuration (shipped, shipped-terse, rewritten, rewritten-terse)", Assert.Throws<AuspexException>(() => Run(repo, configuration: "docs=shipped")).Message);
        Assert.Contains("no configuration of exam 'smoke' carries tone=warm", Assert.Throws<AuspexException>(() => Run(repo, ["tone=warm"])).Message);
    }

    /// <summary>--configuration given twice makes both, never only the last (issue 25); a name the exam lacks is refused whichever place it has.</summary>
    [Fact]
    public void ConfigurationRepeatedSelectsEachOneNamed()
    {
        using var repo = Smoke();
        var exam = repo.LoadExam("smoke");

        Assert.Equal(["shipped", "rewritten"], Verbs.ForRun(exam, ["shipped", "rewritten"]));
        Assert.Equal(["shipped"], Verbs.ForRun(exam, ["shipped", "shipped"]));
        Assert.Contains("--configuration nope: exam 'smoke' has no such configuration", Assert.Throws<AuspexException>(() => Verbs.ForRun(exam, ["shipped", "nope"])).Message);
        Assert.Contains("one or the other", Assert.Throws<AuspexException>(() => Verbs.ForRun(exam, ["shipped", "rewritten"], ["tone=plain"])).Message);
    }

    [Fact]
    public void ARenamedConfiguration_KeepsItsTries_WhenItListsTheNameItHad()
    {
        using var repo = new TestRepo();
        repo.CopyExam("smoke");
        repo.OneConfiguration();
        repo.Run("smoke");

        // Renamed and nothing more, the tries answer to nothing declared.
        void Rename(Action<JsonObject> more) => repo.EditJson("smoke/exam.json", e =>
        {
            var configurations = e["configurations"]!.AsObject();
            var a = configurations["a"]!.DeepClone().AsObject();
            configurations.Remove("a");
            more(a);
            configurations["first"] = a;
            if (e["baseline"] is not null) e["baseline"] = "first";
        });
        Rename(_ => { });
        Assert.All(Bank.Select(repo.Root, repo.LoadExam("smoke")).Stale, s => Assert.Equal("configuration a is not declared now", s.Why));

        repo.EditJson("smoke/exam.json", e => e["configurations"]!["first"]!["was"] = new JsonArray("a"));
        var selection = Bank.Select(repo.Root, repo.LoadExam("smoke"));
        Assert.Empty(selection.Stale);
        Assert.Equal(["first"], selection.Current.Select(a => a.Configuration).Distinct());
        Assert.Contains("nothing to make", repo.Run("smoke").Log);
    }

    [Fact]
    public void ATryFiledUnderTheKeyAConfigurationHadUnderAxes_IsReadAsThatConfigurations_AndCounts()
    {
        // smoke itself: a lists `assistant=mock,extra=none` under `was`. The bank is rewritten as the version before wrote it.
        using var repo = new TestRepo();
        repo.CopyExam("smoke");
        repo.OneConfiguration();
        repo.Run("smoke");
        foreach (var file in Directory.GetFiles(repo.Root, "*.json", SearchOption.AllDirectories).Where(f => Path.GetFileName(f) is "entry.json" or "manifest.json"))
            File.WriteAllText(file, File.ReadAllText(file).Replace("\"id\": \"a\"", "\"id\": \"assistant=mock,extra=none\"").Replace("\"configuration\": \"a\"", "\"configuration\": \"assistant=mock,extra=none\""));
        Assert.Contains("assistant=mock,extra=none", File.ReadAllText(Directory.GetFiles(Path.Combine(repo.Root, "log"), "entry.json", SearchOption.AllDirectories).Single()));

        var exam = repo.LoadExam("smoke");
        var selection = Bank.Select(repo.Root, exam);
        Assert.Empty(selection.Stale);
        Assert.Equal(["a"], selection.Current.Select(a => a.Configuration).Distinct());
        Assert.Contains("nothing to make", repo.Run("smoke").Log);

        // With the key listed by no configuration, nothing declared answers to it.
        repo.EditJson("smoke/exam.json", e => e["configurations"]!["a"]!.AsObject().Remove("was"));
        Assert.All(Bank.Select(repo.Root, repo.LoadExam("smoke")).Stale, s => Assert.Equal("configuration assistant=mock,extra=none is not declared now", s.Why));
    }

    [Fact]
    public void AConfigurationsFiles_MayComeFromAGitRevision_OnlyThePathsItNames_AndThoseArePartOfItsIdentity()
    {
        using var repo = Smoke();
        var source = Directory.CreateDirectory(Path.Combine(repo.Root, "upstream")).FullName;
        Directory.CreateDirectory(Path.Combine(source, "docs", "deep"));
        File.WriteAllText(Path.Combine(source, "README.md"), "from the revision\n");
        File.WriteAllText(Path.Combine(source, "docs", "deep", "page.md"), "page\n");
        File.WriteAllText(Path.Combine(source, "secret.md"), "not among the paths\n");
        foreach (var args in new[] { "init -q", "add -A", "-c user.email=t@t -c user.name=t commit -q -m one" })
            Assert.Equal(0, Subprocess.Run("git", args.Split(' '), source).ExitCode);
        var rev = Subprocess.Run("git", ["rev-parse", "HEAD"], source).Stdout.Trim();
        void Paths(string paths) => repo.EditJson("smoke/exam.json", e =>
            e["configurations"]!["rewritten"]!["files"] = new JsonObject { ["git"] = source, ["rev"] = rev, ["paths"] = JsonNode.Parse(paths) });

        Paths("""["docs/", "README.md"]""");
        var whole = repo.LoadExam("smoke").Configurations.Wholes["rewritten"].Hash;
        Run(repo, configuration: "rewritten");
        var read = Path.Combine(Tries(repo)["rewritten"], "stages", "1-read");
        // The stage read the README the revision holds, laid over the checkout before it began.
        Assert.Contains("from the revision", File.ReadAllText(Path.Combine(read, "transcript.jsonl")));
        var entry = Bank.Entries(repo.Root, "smoke").Single();
        var work = Layout.Work(repo.Root, "smoke", entry.Attempts[0].Id!);
        Assert.True(File.Exists(Path.Combine(work, "docs", "deep", "page.md")));
        Assert.False(File.Exists(Path.Combine(work, "secret.md")));

        // Another subset of the same revision is another thing, which the name that made tries may not become.
        Paths("""["README.md"]""");
        Assert.NotEqual(whole, repo.LoadExam("smoke").Configurations.Wholes["rewritten"].Hash);
        Assert.Contains("lays changed (", Assert.Throws<AuspexStop>(() => Run(repo, configuration: "rewritten")).Message);

        Paths("""["docs/", "README.md"]""");

        // A path the revision does not have stops the run, and is not an empty tree.
        repo.EditJson("smoke/exam.json", e => e["configurations"]!["later"] = new JsonObject
        {
            ["from"] = "shipped", ["note"] = "a later draft",
            ["files"] = new JsonObject { ["git"] = source, ["rev"] = rev, ["paths"] = new JsonArray("missing.md") },
        });
        Assert.Contains("configuration later: missing.md is not in", Assert.Throws<AuspexException>(() => Run(repo, configuration: "later")).Message);
    }
}
