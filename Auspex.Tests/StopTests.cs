using System.Text.Json.Nodes;
using Auspex;
using static Auspex.Tests.TestRepo;

namespace Auspex.Tests;

/// <summary>
/// The stop (slice 4 of project/plans/whole-configurations-build.md): `run` and `publish` go no further when a
/// configuration they were asked for has tries that no longer match and none that does, and ask which it is. `keep`
/// answers "the same thing" on the author's word; `run --start-over` answers "start over".
/// </summary>
public class StopTests
{
    static TestRepo Smoke(bool both = false)
    {
        var repo = new TestRepo();
        repo.CopyExam("smoke");
        if (both) repo.EditJson("smoke/exam.json", e => e["tries"] = 1);
        else repo.OneConfiguration();
        return repo;
    }

    static void EditHook(TestRepo repo, string line = "# one more line") =>
        File.AppendAllText(Path.Combine(repo.Root, "exams", "smoke", "hooks", "try-setup.sh"), $"\n{line}\n");

    static BankSelection Selection(TestRepo repo) => Bank.Select(repo.Root, repo.LoadExam("smoke"));

    static KeepAnswer Keep(TestRepo repo, string? part, string? reason = "a comment, nothing run") => Verbs.Keeping(repo.Root, "smoke", part, reason).Answer;

    [Fact]
    public void APartMoved_AndNoTryMatches_RunStops_NamesThePart_AndMakesNothing_UntilToldToStartOver()
    {
        using var repo = Smoke();
        repo.Run("smoke");
        EditHook(repo);
        var stop = Assert.Throws<AuspexStop>(() => repo.Run("smoke")).Message;
        Assert.StartsWith("exams/smoke: 1 try no longer matches what the exam is now.", stop);
        Assert.Contains("  hook.try.setup changed (", stop);
        Assert.Contains($"    {A}  1 try", stop);
        Assert.Contains("auspex keep smoke --part hook.try.setup --reason", stop);
        Assert.Contains("auspex run smoke --start-over", stop);
        Assert.Single(Bank.Entries(repo.Root, "smoke"));
        Assert.Single(repo.TryDirs("smoke"));

        // A practice try never stops.
        var exam = repo.LoadExam("smoke");
        var keys = Verbs.ForRun(exam, ["a"]);
        Assert.NotNull(Runner.Run(repo.Root, exam, Exam.LoadConfig(repo.Root, []), null, null, "test", TextWriter.Null, keys, null, practice: true));
        Assert.Throws<AuspexStop>(() => repo.Run("smoke"));

        var (_, log) = repo.Run("smoke", startOver: true);
        Assert.Contains("making 1", log);
        // Once a try of the thing as it is exists, the earlier ones are history: nothing stops, and nothing is made.
        Assert.Contains("nothing to make", repo.Run("smoke").Log);
        Assert.Equal(4, Selection(repo).Stale.Count);
    }

    [Fact]
    public void AConfigurationWhoseTriesMatch_RunsWhenAskedForAlone_WhileAnotherStops()
    {
        using var repo = Smoke(both: true);
        repo.Run("smoke");
        // What b lays over the checkout changed under its name: once a refusal of its own, now the stop, by `lays`.
        File.AppendAllText(Path.Combine(repo.Root, "exams", "smoke", "values", "extra", "smoke", "README.md"), "\nmore\n");
        var stop = Assert.Throws<AuspexStop>(() => repo.Run("smoke")).Message;
        Assert.Contains("lays changed (", stop);
        Assert.Contains($"    {B}  1 try", stop);
        Assert.DoesNotContain($"    {A}  1 try", stop);
        Assert.Contains("nothing to make", repo.Run("smoke", configuration: "a").Log);
        Assert.Throws<AuspexStop>(() => repo.Run("smoke", configuration: "b"));
    }

    [Fact]
    public void Keep_OnTheAuthorsWord_MakesTheTriesCurrent_AndTheReasonTravelsWithThem()
    {
        using var repo = Smoke(both: true);
        repo.Run("smoke");
        Assert.Equal(0, Verbs.Grade(repo.Root, "smoke"));
        EditHook(repo);
        Assert.Empty(Selection(repo).Current);

        var answer = Keep(repo, "hook.try.setup");
        Assert.Equal(("keep/1", 2, 0), (answer.Schema, answer.Tries, answer.StillStale));
        var entry = Assert.Single(answer.Wrote);
        Assert.Equal(("hook.try.setup", Kept.Word, "a comment, nothing run"), (entry.Part, entry.By, entry.Reason));
        var exam = repo.LoadExam("smoke");
        Assert.Equal(exam.MetOf(A).Parts["hook.try.setup"], entry.Now);
        Assert.Equal(entry, Assert.Single(Kept.Load(exam)));
        Assert.Equal("kept/1", JsonNode.Parse(File.ReadAllText(Kept.FileOf(exam)))!["schema"]!.GetValue<string>());

        var selection = Selection(repo);
        Assert.Empty(selection.Stale);
        Assert.Equal(8, selection.Current.Count);
        Assert.Null(Stop.Of(repo.Root, exam, null));
        Assert.Contains("nothing to make", repo.Run("smoke").Log);

        // The report and a comparison that read them say so, with the reason and the date.
        var stats = Configurations.Compute(repo.Root, exam, selection.Current, Bank.Of(repo.Root, exam), Results.Collect(repo.Root, exam, selection.Current), null);
        Assert.Equal([A, B], stats.Kept!.Select(k => k.Configuration));
        Assert.Contains($"hook.try.setup, on the author's word, {entry.Date}: \"a comment, nothing run\"", stats.Kept![0].Sentence);
        Assert.Contains("## Kept as the same thing", Configurations.Markdown(stats));
        var compared = Answers.Compare(repo.Root, exam, "b", "a", null, null);
        // One caution a kind: both sides' kept tries in one fact, and the reason they share said once, after both.
        var kept = Assert.Single(compared.Cautions, c => c.Kind == Caution.Kept);
        Assert.Equal(1, System.Text.RegularExpressions.Regex.Matches(kept.Sentence, "on the author's word").Count);
        Assert.Matches(@"thing: tr(y|ies) [\d, ]+ of [ab]; tr(y|ies) [\d, ]+ of [ab]\. The part", kept.Sentence);
        Assert.EndsWith($"The part: hook.try.setup, on the author's word, {entry.Date}: \"a comment, nothing run\".", kept.Sentence);
        Assert.Matches(@"^\d+ tries · 2 configurations$", kept.Fact);

        // kept.json is the exam's own file: in no hash, and not asked to be committed before a run.
        Assert.Empty(Kept.Idle(exam));
        // The hook edited again: stale again, and the entry no longer applies.
        EditHook(repo, "# and another");
        Assert.Empty(Selection(repo).Current);
        Assert.Equal(entry, Assert.Single(Kept.Idle(repo.LoadExam("smoke"))));
        // Kept again, the tries match through the new entry alone.
        Assert.Equal(2, Keep(repo, "hook.try.setup").Tries);
        Assert.Equal(8, Selection(repo).Current.Count);
    }

    [Fact]
    public void Keep_WithNoReason_OrAPartNothingIsStaleBy_IsRefused_AndWritesNothing()
    {
        using var repo = Smoke();
        repo.Run("smoke");
        Assert.Contains("no try is stale by any part", Assert.Throws<AuspexException>(() => Keep(repo, "hook.try.setup")).Message);
        EditHook(repo);
        Assert.Contains("needs the reason", Assert.Throws<AuspexException>(() => Keep(repo, "hook.try.setup", " ")).Message);
        Assert.Contains("no try of smoke is stale by program, so there is nothing to keep (the parts its tries are stale by: hook.try.setup)", Assert.Throws<AuspexException>(() => Keep(repo, "program")).Message);
        Assert.Contains("say which part", Assert.Throws<AuspexException>(() => Keep(repo, null)).Message);
        Assert.False(File.Exists(Kept.FileOf(repo.LoadExam("smoke"))));
    }

    [Fact]
    public void TwoPartsMoved_KeepingOne_LeavesTheTriesStaleByTheOther()
    {
        using var repo = Smoke();
        repo.Run("smoke");
        EditHook(repo);
        File.AppendAllText(Path.Combine(repo.Root, "exams", "smoke", "program.nb"), "\n");
        var answer = Keep(repo, "hook.try.setup");
        Assert.Equal((0, 1), (answer.Tries, answer.StillStale));
        Assert.All(Selection(repo).Stale, s => { Assert.Contains("program changed", s.Why); Assert.DoesNotContain("hook.try.setup", s.Why); });
        Assert.Equal(1, Keep(repo, "program").Tries);
        Assert.Empty(Selection(repo).Stale);
    }

    [Fact]
    public void EntriesChain()
    {
        List<KeptEntry> kept = [new("lays", "a", "b", Kept.Word, "one", "2026-12-06"), new("lays", "b", "c", Kept.Word, "two", "2026-12-07"), new("program", "c", "d", Kept.Word, "other", "2026-12-07")];
        Assert.Equal(["one", "two"], Kept.Through(kept, "lays", null, "a", "c")!.Select(k => k.Reason));
        Assert.Empty(Kept.Through(kept, "lays", null, "c", "c")!);
        Assert.Null(Kept.Through(kept, "lays", null, "a", "d"));
        Assert.Null(Kept.Through(kept, "lays", null, "c", "a"));
        Assert.Null(Kept.Through(kept, "lays", "loops", "a", "b"));
    }

    [Fact]
    public void AStageAdded_Stops_AndCannotBeKept_AStageReworded_Can()
    {
        using var repo = Smoke();
        repo.Run("smoke");
        Assert.Equal(0, Verbs.Grade(repo.Root, "smoke"));
        repo.EditJson("smoke/exam.json", e => e["stages"]!.AsArray().Add(new JsonObject { ["id"] = "another", ["prompt"] = "MOCK:response=hello again" }));
        var stop = Assert.Throws<AuspexStop>(() => repo.Run("smoke")).Message;
        Assert.Contains("  lacks stage another", stop);
        Assert.DoesNotContain("auspex keep", stop);
        Assert.Contains("a try with no attempt of a stage cannot be kept", stop);
        Assert.Contains("stage another: the tries have no attempt of it", Assert.Throws<AuspexException>(() => Keep(repo, "stages")).Message);

        // Taken out again, the tries count as they are. A prompt reworded is the same stage on the author's word.
        repo.EditJson("smoke/exam.json", e => e["stages"]!.AsArray().RemoveAt(4));
        Assert.Empty(Selection(repo).Stale);
        repo.EditStage("smoke", "plain", s => s["about"] = "said another way, the prompt as it was");
        Assert.Empty(Selection(repo).Stale);
        var prompt = "";
        repo.EditStage("smoke", "plain", s => { prompt = s["prompt"]!.GetValue<string>(); s["prompt"] = prompt + " "; });
        Assert.Contains("auspex keep smoke --part stages", Assert.Throws<AuspexStop>(() => repo.Run("smoke")).Message);
        var entry = Assert.Single(Keep(repo, "stages", "a trailing space").Wrote);
        Assert.Equal(("stages", "plain"), (entry.Part, entry.Stage));
        var selection = Selection(repo);
        Assert.Empty(selection.Stale);
        Assert.Empty(selection.Orphaned);
        Assert.Equal(4, selection.Current.Count);
        // Another stage taken out later stales nothing, and the kept one still holds.
        repo.EditJson("smoke/exam.json", e => e["stages"]!.AsArray().RemoveAt(3));
        selection = Selection(repo);
        Assert.Empty(selection.Stale);
        Assert.Equal(3, selection.Current.Count);
        Assert.Empty(Kept.Idle(repo.LoadExam("smoke")));
    }

    [Fact]
    public void OnAChainedExam_AStageRemoved_Stops_AndCanBeKeptWhole()
    {
        using var repo = Smoke();
        repo.EditJson("smoke/exam.json", e => e["chained"] = true);
        repo.Run("smoke");
        repo.EditJson("smoke/exam.json", e => e["stages"]!.AsArray().RemoveAt(3));
        Assert.Contains("auspex keep smoke --part stages", Assert.Throws<AuspexStop>(() => repo.Run("smoke")).Message);
        var entry = Assert.Single(Keep(repo, "stages", "the last stage, which nothing after it read").Wrote);
        Assert.Null(entry.Stage);
        var selection = Selection(repo);
        Assert.Empty(selection.Stale);
        Assert.Equal(3, selection.Current.Count);
        Assert.Single(selection.Orphaned);
    }

    [Fact]
    public void Publish_Stops_WhenANamedConfigurationHasTriesAndNoneMatches()
    {
        using var repo = Smoke();
        repo.Run("smoke");
        Assert.Equal(0, Verbs.Grade(repo.Root, "smoke"));
        EditHook(repo);
        var dest = Path.Combine(repo.Root, "published");
        Assert.Contains("hook.try.setup changed", Assert.Throws<AuspexStop>(() => Verbs.Publish(repo.Root, "smoke", dest, json: true, configFile: null)).Message);
        Assert.False(Directory.Exists(dest));
        // Kept, it publishes, and kept.json goes with the exam so the published tries read as current there too.
        Keep(repo, "hook.try.setup");
        var (answer, _) = Publish.Make(repo.Root, repo.LoadExam("smoke"), dest, null, PublishMachine.This(repo.Root));
        Assert.Equal(("published", 1), (answer.Did, answer.Tries));
        Assert.True(File.Exists(Path.Combine(dest, "exams", "smoke", Layout.KeptFile)));
    }

    /// <summary>The README b lays moved into the fixture, at the place b laid it: what a try of b starts from is the same.</summary>
    static void MoveTheValuesFilesIntoTheFixture(TestRepo repo)
    {
        var into = Path.Combine(repo.Root, "fixtures", "note", "repo", "extra");
        Directory.CreateDirectory(into);
        File.Move(Path.Combine(repo.Root, "exams", "smoke", "values", "extra", "smoke", "README.md"), Path.Combine(into, "README.md"));
        repo.EditJson("smoke/exam.json", e => ((JsonObject)e["configurations"]!["b"]!).Remove("files"));
    }

    static List<string> Build(TestRepo repo) => Verbs.Measuring(repo.Root, repo.LoadExam("smoke"), Exam.LoadConfig(repo.Root, []));

    [Fact]
    public void FilesMovedFromAValueIntoTheFixture_TheStartTheSame_BuildKeepsBothPartsByMeasurement()
    {
        using var repo = Smoke(both: true);
        repo.Run("smoke");
        Assert.Empty(Build(repo));
        MoveTheValuesFilesIntoTheFixture(repo);
        Assert.Throws<AuspexStop>(() => repo.Run("smoke"));

        var said = string.Join("\n", Build(repo));
        // b began from the fixture with the README laid over it, and that is what it would begin from now.
        Assert.Contains($"  {B}: 1 try, the same thing by measurement: fixture.source, lays kept", said);
        // a began without the README and would now begin with it: nothing is kept, and the path is named.
        Assert.Contains($"  {A}: 1 try, nothing kept: the starting workspace built now is not the one its tries began from (1 path differs: extra/README.md)", said);
        Assert.Contains("exams/smoke/kept.json: 2 entries written, by measurement", said);

        var exam = repo.LoadExam("smoke");
        Assert.Equal(["fixture.source", "lays"], exam.Kept.Select(k => k.Part).Order());
        Assert.All(exam.Kept, k => Assert.Equal(Kept.Measurement, k.By));
        // A measurement is about the configuration whose start was built: a holds the same fixture, and its tries are not kept by b's entry.
        Assert.All(exam.Kept, k => Assert.Equal(B, k.Configuration));
        Assert.Null(exam.Kept.Single(k => k.Part == "lays").Now);
        var selection = Selection(repo);
        Assert.All(selection.Current, a => Assert.Equal(B, a.Configuration));
        Assert.Equal(4, selection.Stale.Count);   // a's one try, each of its four stages
        var kept = Assert.Single(Kept.Of(exam, selection.Current));
        Assert.Contains("by measurement", kept.Sentence);
        Assert.Contains("the starting workspace built now is the one the tries began from (git:", kept.Sentence);
        // Built again, nothing more is written: b matches now, and a is still not the same.
        Assert.DoesNotContain("written", string.Join("\n", Build(repo)));
        Assert.Equal(2, repo.LoadExam("smoke").Kept.Count);
        // b runs; a still stops.
        Assert.Contains("nothing to make", repo.Run("smoke", configuration: "b").Log);
        Assert.Throws<AuspexStop>(() => repo.Run("smoke"));
    }

    [Fact]
    public void TheSameMove_WithAHookEditedToo_BuildWritesNothing_AndNamesTheHook()
    {
        using var repo = Smoke(both: true);
        repo.OneConfiguration(keep: "b");
        repo.Run("smoke");
        MoveTheValuesFilesIntoTheFixture(repo);
        EditHook(repo);
        var said = string.Join("\n", Build(repo));
        Assert.Contains($"  {B}: 1 try, nothing kept: hook.try.setup changed, and a starting workspace does not say whether that is the same thing", said);
        Assert.DoesNotContain("written", said);
        Assert.Empty(repo.LoadExam("smoke").Kept);
        Assert.False(File.Exists(Path.Combine(repo.Root, "exams", "smoke", "kept.json")));
    }

    [Fact]
    public void TheSameMove_WithTriesThatStartedFromTwoWorkspaces_BuildWritesNothing_AndSaysSo()
    {
        using var repo = Smoke(both: true);
        repo.OneConfiguration(keep: "b");
        repo.EditJson("smoke/exam.json", e => e["tries"] = 2);
        // A setup hook that leaves each try's number in its checkout: no two tries start from the same workspace.
        File.AppendAllText(Path.Combine(repo.Root, "exams", "smoke", "hooks", "try-setup.sh"), "\necho \"$AUSPEX_TRY_NUMBER\" > \"$AUSPEX_WORK/number.txt\"\n");
        repo.Run("smoke");
        MoveTheValuesFilesIntoTheFixture(repo);
        var said = string.Join("\n", Build(repo));
        Assert.Contains($"  {B}: 2 tries, nothing kept: its tries started from 2 workspaces, so there is no one start to hold the build against", said);
        Assert.Empty(repo.LoadExam("smoke").Kept);
    }
}
