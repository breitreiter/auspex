using System.Text.Json.Nodes;
using Auspex;
using static Auspex.Tests.TestRepo;

namespace Auspex.Tests;

/// <summary>
/// A stage removed, a stage lacking (slice 3 of project/plans/whole-configurations-build.md): where stages are not
/// chained, a try is whole or it is not counted. A stage taken out orphans its attempts and stales nothing; a stage
/// added or changed stales the tries, by the stage each lacks; nothing is lined up, and no try is filled.
/// </summary>
public class StagesTests
{
    static TestRepo Smoke(bool both = false)
    {
        var repo = new TestRepo();
        repo.CopyExam("smoke");
        if (both) repo.EditJson("smoke/exam.json", e => e["tries"] = 1);
        else repo.OneConfiguration();
        return repo;
    }

    static JsonArray Stages(JsonObject exam) => exam["stages"]!.AsArray();

    /// <summary>Take a stage out of smoke's exam.json and hand it back as it was written.</summary>
    static JsonNode Remove(TestRepo repo, string stage)
    {
        JsonNode? taken = null;
        repo.EditJson("smoke/exam.json", e =>
        {
            var at = Stages(e).Select((s, i) => (s, i)).Single(x => x.s!["id"]!.GetValue<string>() == stage).i;
            taken = Stages(e)[at]!.DeepClone();
            Stages(e).RemoveAt(at);
        });
        return taken!;
    }

    static void Add(TestRepo repo, JsonNode stage, int at) => repo.EditJson("smoke/exam.json", e => Stages(e).Insert(at, stage.DeepClone()));

    static BankSelection Selection(TestRepo repo) => Bank.Select(repo.Root, repo.LoadExam("smoke"));

    static string Numbers(TestRepo repo)
    {
        var exam = repo.LoadExam("smoke");
        var current = Bank.Select(repo.Root, exam).Current;
        var (stats, _) = Configurations.Compute(repo.Root, exam, current, Bank.Of(repo.Root, exam), Results.Collect(repo.Root, exam, current), null);
        return System.Text.Json.JsonSerializer.Serialize(stats.Configurations, Exam.JsonOptions);
    }

    static TryRow TheTry(TestRepo repo)
    {
        var exam = repo.LoadExam("smoke");
        var current = Bank.Select(repo.Root, exam).Current;
        var (stats, _) = Configurations.Compute(repo.Root, exam, current, Bank.Of(repo.Root, exam), Results.Collect(repo.Root, exam, current), null);
        return stats.Configurations.Single(c => c.Key == A).Tries!.Rows.Single();
    }

    [Fact]
    public void AStageRemoved_OrphansItsAttempts_StalesNothing_AndComesBackAsItWas()
    {
        using var repo = Smoke();
        repo.Run("smoke");
        Assert.Equal(0, Verbs.Grade(repo.Root, "smoke"));
        var (first, whole) = (Numbers(repo), TheTry(repo));

        var loops = Remove(repo, "loops");
        var selection = Selection(repo);
        Assert.Empty(selection.Stale);
        Assert.Equal([$"{A}/1/plain", $"{A}/1/uses-bash", $"{A}/1/writes-a-file"], selection.Current.Select(a => a.Label).Order(StringComparer.Ordinal));
        Assert.Equal($"{A}/1/loops", Assert.Single(selection.Orphaned).Label);
        var exam = repo.LoadExam("smoke");
        Assert.DoesNotContain(Bank.Of(repo.Root, exam), a => a.Stage == "loops");
        Assert.Empty(Bank.Missing(exam, Bank.All(repo.Root, exam)));
        Assert.Contains("1 attempt is orphaned, of a stage no longer asked there: loops (1)", Bank.DescribeOrphaned(selection.Orphaned));

        // Nothing that grades or counts is handed the orphan, and the try's totals are less that stage's.
        Assert.Equal(0, Verbs.Grade(repo.Root, "smoke"));
        var short_ = TheTry(repo);
        Assert.Equal(["plain", "uses-bash", "writes-a-file"], short_.Stages.Select(s => s.Id));
        var took = Runner.ReadManifest(Path.Combine(repo.StageDir("smoke", A, "loops"), Layout.ManifestFile)).DurationMs!.Value;
        Assert.Equal(whole.DurationMs - took, short_.DurationMs);
        Assert.True(short_.ToolCalls < whole.ToolCalls);

        // Put back word for word, id included, its attempts are current again and every number is what it was.
        Add(repo, loops, 2);
        selection = Selection(repo);
        Assert.Empty(selection.Orphaned);
        Assert.Equal(4, selection.Current.Count);
        Assert.Equal(first, Numbers(repo));
    }

    [Fact]
    public void AStagePutBackWithAnotherPrompt_StalesTheTry_ByTheStageItLacks_AndRunMakesAWholeOne()
    {
        using var repo = Smoke();
        repo.Run("smoke");
        var loops = Remove(repo, "loops");
        loops["prompt"] = "MOCK:loop=bash echo y";
        Add(repo, loops, 2);

        var selection = Selection(repo);
        Assert.Empty(selection.Current);
        Assert.Empty(selection.Orphaned);
        Assert.Equal(4, selection.Stale.Count);
        Assert.All(selection.Stale, s => Assert.Equal(("lacks stage loops as it is now", "loops"), (s.Why, Assert.Single(s.Lacks!))));
        Assert.Contains(Bank.Describe(selection.Stale, "left out"), l => l.Contains("`auspex run --start-over` makes whole tries in their place"));

        var exam = repo.LoadExam("smoke");
        Assert.Equal(["loops", "plain", "uses-bash", "writes-a-file"], Bank.Missing(exam, Bank.All(repo.Root, exam)).Select(m => { Assert.Equal(2, m.TryNumber); return m.Stage.Id!; }).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void AStageAdded_StalesTheTry_AndTheNewTryIsWhole_NumberedAfterIt()
    {
        using var repo = Smoke();
        repo.Run("smoke");
        Add(repo, new JsonObject { ["id"] = "another", ["prompt"] = "MOCK:response=hello again" }, 4);

        var selection = Selection(repo);
        Assert.Empty(selection.Current);
        Assert.All(selection.Stale, s => Assert.Equal("lacks stage another", s.Why));

        // No try matches now, so a plain run stops and asks (slice 4); told to start over, it makes a whole one.
        Assert.Throws<AuspexStop>(() => repo.Run("smoke"));
        var (_, log) = repo.Run("smoke", startOver: true);
        Assert.Contains($"  {A}  0 of 1 try   making 1\n", log);
        selection = Selection(repo);
        Assert.Equal([$"{A}/2/another", $"{A}/2/loops", $"{A}/2/plain", $"{A}/2/uses-bash", $"{A}/2/writes-a-file"], selection.Current.Select(a => a.Label).Order(StringComparer.Ordinal));
        // The earlier try is kept, still stale, and in no number: nothing fills it.
        Assert.Equal(4, selection.Stale.Count);
        Assert.Equal(0, Verbs.Grade(repo.Root, "smoke"));
        Assert.Equal(2, TheTry(repo).N);
    }

    [Fact]
    public void StagesInAnotherOrder_StaleNothing()
    {
        using var repo = Smoke();
        repo.Run("smoke");
        Add(repo, Remove(repo, "plain"), 3);
        var selection = Selection(repo);
        Assert.Empty(selection.Stale);
        Assert.Empty(selection.Orphaned);
        Assert.Equal(4, selection.Current.Count);
    }

    [Fact]
    public void AStageAdded_AndAnotherPartMoved_IsStaleForBoth_AndLacksNothingAFillCouldGive()
    {
        using var repo = Smoke();
        repo.Run("smoke");
        Add(repo, new JsonObject { ["id"] = "another", ["prompt"] = "MOCK:response=hello again" }, 4);
        File.AppendAllText(Path.Combine(repo.Root, "exams", "smoke", "program.nb"), "\n");
        var stale = Selection(repo).Stale;
        Assert.Equal(4, stale.Count);
        Assert.All(stale, s => { Assert.Null(s.Lacks); Assert.Contains("program changed", s.Why); Assert.Contains("lacks stage another", s.Why); });
    }

    [Fact]
    public void ACorrectnessCheckThatErrors_DecidesNothing_ItsTryIsNotCounted_AndItIsSaidUntilItIsFixed()
    {
        // The user, 2026-12-10: a check that broke is the check's failure, not the agent's, and it is flagged so that nobody makes more tries that will meet the same.
        using var repo = Smoke();
        repo.EditJson("smoke/exam.json", e => e["grading"]!["correctness"]!.AsArray().Add("answer-nonempty"));
        repo.Run("smoke");
        var working = File.ReadAllText(Path.Combine(repo.Root, "exams", "smoke", "checks", "answer-nonempty.sh"));
        repo.WriteScript("smoke/checks/answer-nonempty.sh", "#!/bin/sh\necho 'the checker fell over' >&2\nexit 7\n");
        Assert.Equal(0, Verbs.Grade(repo.Root, "smoke"));

        var row = TheTry(repo);
        Assert.Contains("answer-nonempty errored and decided nothing", row.Invalid);
        // A stage where another correctness check failed is still wrong: a fail beside the error decides.
        Assert.All(row.Stages, s => Assert.Equal(s.Id == "loops" ? "wrong" : "undecided", s.Result));
        var exam = repo.LoadExam("smoke");
        var current = Bank.Select(repo.Root, exam).Current;
        var (stats, _) = Configurations.Compute(repo.Root, exam, current, Bank.Of(repo.Root, exam), Results.Collect(repo.Root, exam, current), null);
        Assert.Equal(0, stats.Configurations.Single(c => c.Key == A).Tries!.Tries);
        var broke = Assert.Single(stats.ErroredChecks!);
        Assert.Equal(("answer-nonempty", 1, false), (broke.Check, broke.Tries, broke.ThroughHarbor));
        Assert.Contains("`answer-nonempty` errored in 1 try", broke.Sentence);
        Assert.Contains("fix it before making more, then run `grade` again.", broke.Sentence);

        File.WriteAllText(Path.Combine(repo.Root, "exams", "smoke", "checks", "answer-nonempty.sh"), working);
        Assert.Equal(0, Verbs.Grade(repo.Root, "smoke"));
        Assert.Null(TheTry(repo).Invalid);
        Assert.Empty(Errored.Of(repo.Root, repo.LoadExam("smoke"), Bank.Select(repo.Root, repo.LoadExam("smoke")).Current));
    }

    [Fact]
    public void AnIntegrityCheckFailedInAStage_ThenTheStageRemoved_TheTryCounts()
    {
        using var repo = Smoke();
        repo.EditJson("smoke/exam.json", e => e["grading"]!["integrity"] = new JsonArray("not_nudged"));
        repo.Run("smoke");
        Assert.Equal(0, Verbs.Grade(repo.Root, "smoke"));
        Assert.StartsWith("loops: ", TheTry(repo).Invalid);
        // Integrity's own count: a try an integrity check took out is said as that, apart from one a broken check took out.
        Assert.True(TheTry(repo).FailedIntegrity);
        var exam = repo.LoadExam("smoke");
        var current = Bank.Select(repo.Root, exam).Current;
        var stats = Configurations.Compute(repo.Root, exam, current, Bank.Of(repo.Root, exam), Results.Collect(repo.Root, exam, current), null).Stats;
        Assert.All(stats.Configurations, c => Assert.Equal((1, 0), (c.Tries!.FailedIntegrity, c.Tries.Tries)));
        Assert.Contains($"- {stats.Configurations[0].Name}: 1 of 1 graded tries", Configurations.Markdown(stats, new FrictionRollup("friction-rollup/2", exam.Id, [], null)));

        Remove(repo, "loops");
        Assert.Equal(0, Verbs.Grade(repo.Root, "smoke"));
        Assert.Null(TheTry(repo).Invalid);
    }

    [Fact]
    public void OnAChainedExam_AStageRemoved_StalesEveryTry_ByItsStages()
    {
        using var repo = Smoke();
        repo.EditJson("smoke/exam.json", e => e["chained"] = true);
        repo.Run("smoke");
        Remove(repo, "writes-a-file");
        var selection = Selection(repo);
        Assert.Empty(selection.Current);
        Assert.Empty(selection.Orphaned);
        Assert.All(selection.Stale, s => { Assert.Equal("stages changed (writes-a-file no longer asked)", s.Why); Assert.Null(s.Lacks); });
    }

    [Fact]
    public void APracticeTry_KeepsItsOtherStages_WhenOneIsRemoved()
    {
        using var repo = Smoke();
        var exam = repo.LoadExam("smoke");
        var keys = Verbs.ForRun(exam, "a");
        Runner.Run(repo.Root, exam, Exam.LoadConfig(repo.Root, []), null, null, "test", TextWriter.Null, keys, null, practice: true);
        Remove(repo, "loops");
        Assert.Equal(["plain", "uses-bash", "writes-a-file"], Selection(repo).Practice.Select(a => a.Stage).Order(StringComparer.Ordinal));
        Assert.Equal(0, Verbs.Grade(repo.Root, "smoke"));
    }
}
