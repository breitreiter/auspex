using System.Text.RegularExpressions;
using System.Text.Json.Nodes;
using Auspex;

namespace Auspex.Tests;

/// <summary>What the report counts: tries as the unit, a configuration against the one it was made from by Mann–Whitney.</summary>
public class TriesTests
{
    [Theory]
    // Tokens, where fewer is better; each side four tries, so sixteen pairings.
    [InlineData(new double[] { 5, 6, 7, 8 }, new double[] { 1, 2, 3, 4 }, false, "worse")]              // 16 higher: confirmed
    [InlineData(new double[] { 1, 2, 3, 4 }, new double[] { 5, 6, 7, 8 }, false, "better")]
    [InlineData(new double[] { 3, 6, 7, 8 }, new double[] { 1, 2, 4, 5 }, false, "leans_worse")]        // 14 higher, 2 lower: not confirmed, ahead by 12
    [InlineData(new double[] { 2, 5, 7, 8 }, new double[] { 1, 3, 4, 6 }, false, "leans_worse")]        // 12 higher, 4 lower: ahead by exactly half
    [InlineData(new double[] { 2, 4, 7, 8 }, new double[] { 1, 3, 5, 6 }, false, "unclear")]            // 11 higher, 5 lower
    [InlineData(new double[] { 0, 0, 5, 24 }, new double[] { 0, 0, 0, 0 }, false, "leans_worse")]       // 8 higher, 0 lower, 8 tied
    [InlineData(new double[] { 1, 1, 1, 0 }, new double[] { 1, 1, 1, 1 }, true, "too_few")]             // 0 higher, 4 lower, 12 tied: tries this much alike could confirm nothing
    [InlineData(new double[] { 1, 1, 1, 1 }, new double[] { 1, 1, 1, 1 }, true, "too_few")]             // no difference seen, and none could have been
    // Checks held, where more is better.
    [InlineData(new double[] { 3, 4, 4, 4 }, new double[] { 1, 2, 2, 3 }, true, "leans_better")]
    public void AMeasure_CarriesOneWord_ReadFromItsPairings(double[] mine, double[] theirs, bool higherIsBetter, string word)
    {
        var measure = Tries.Compare([.. mine], [.. theirs], higherIsBetter);
        Assert.Equal(word, measure.Assessment);
        Assert.Equal(mine.Length * theirs.Length, measure.Higher + measure.Lower + measure.Tied);
        // The word is written with the measure, so the viewer and an agent read it and never work it out.
        Assert.Equal(word, System.Text.Json.Nodes.JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(measure, Exam.JsonOptions))!["assessment"]!.GetValue<string>());
    }

    [Fact]
    public void ConfirmedDifferences_CountTheMeasuresCompared_AndThoseConfirmed()
    {
        var confirmed = Tries.Compare([5, 6, 7, 8], [1, 2, 3, 4], higherIsBetter: false);
        var not = Tries.Compare([2, 4, 7, 8], [1, 3, 5, 6], higherIsBetter: false);
        // A measure a try lacked the number for is null, and is not counted as compared.
        Assert.Equal(new Differences(1, 3), Differences.Count([confirmed, not, null, not]));
        Assert.Equal(new Differences(0, 0), Differences.Count([null]));
    }

    [Fact]
    public void MannWhitney_IsExact_AndSaysWhichCountsOfTriesCanConfirm()
    {
        // Every try of one above every try of the other: the smallest p the sizes allow, 2 over the ways to choose.
        Assert.Equal(2 / 70.0, Tries.MannWhitneyP([5, 6, 7, 8], [1, 2, 3, 4]), 6);
        Assert.Equal(2 / 70.0, Tries.MannWhitneyP([1, 2, 3, 4], [5, 6, 7, 8]), 6);
        Assert.Equal(2 / 20.0, Tries.MannWhitneyP([4, 5, 6], [1, 2, 3]), 6);
        Assert.Equal(1, Tries.MannWhitneyP([3, 3, 3, 3], [3, 3, 3, 3]));
        // Ties take the mean of their ranks, and one overlap is no longer the extreme.
        Assert.True(Tries.MannWhitneyP([4, 6, 7, 8], [1, 2, 3, 5]) > 0.05);
        Assert.Equal(1, Tries.MannWhitneyP([], [1, 2]));

        // 4 a side can confirm, or 3 against 5; 3 against 3 and 2 against 5 never can.
        Assert.True(Tries.MinP(4, 4) < 0.05);
        Assert.True(Tries.MinP(3, 5) < 0.05);
        Assert.True(Tries.MinP(3, 3) >= 0.05);
        Assert.True(Tries.MinP(2, 5) >= 0.05);
    }

    [Fact]
    public void TheSmallestPTriesCanGive_IsOfTheirValuesAsTheyAre_TiesIncluded()
    {
        // No two alike: what the counts allow.
        Assert.Equal(Tries.MinP(4, 4), Tries.MinP([5, 6, 7, 8], [1, 2, 3, 4]), 6);
        Assert.Equal(Tries.MinP(4, 4), Tries.MinP([1, 8, 3, 6], [5, 4, 7, 2]), 6);
        // Near the ceiling: six tries held 10 checks and two held 9. The most one-sided deal puts both 9s on one side.
        Assert.Equal(Tries.MannWhitneyP([9, 9, 10, 10], [10, 10, 10, 10]), Tries.MinP([10, 9, 10, 10], [10, 10, 9, 10]), 6);
        Assert.Equal(0.4286, Tries.MinP([10, 9, 10, 10], [10, 10, 9, 10]), 4);
        // All alike can show nothing; neither can an empty side.
        Assert.Equal(1, Tries.MinP([3, 3, 3, 3], [3, 3, 3, 3]));
        Assert.Equal(1, Tries.MinP([], [1, 2]));
        // A comparison carries it, and a pooled one multiplies its settings' halves.
        Assert.Equal(0.4286, Tries.Compare([10, 9, 10, 10], [10, 10, 9, 10], higherIsBetter: true).Floor, 4);
        Assert.Equal(Configurations.MinP([(3, 3), (3, 3)]), Configurations.Stratified([([4, 5, 6], [1, 2, 3]), ([1, 2, 3], [4, 5, 6])], higherIsBetter: true).Floor, 9);
        Assert.Equal(Tries.MinP(3, 3), Configurations.Stratified([([3, 3, 3], [3, 3, 3]), ([1, 2, 3], [4, 5, 6])], higherIsBetter: true).Floor, 9);
        Assert.Equal(1, Configurations.Stratified([([3, 3, 3], [3, 3, 3]), ([2, 2], [2, 2])], higherIsBetter: true).Floor);
    }

    const string A = "a", B = "b";

    /// <summary>The smoke exam as two stages and two configurations that are the same Mock, b made from a: four tries each, run and graded.</summary>
    static Exam Made(TestRepo repo, int attempts = 4)
    {
        repo.CopyExam("smoke");
        repo.Write("smoke/program.nb", "provider {{provider}}\nharness {{harness}}\nloop 2\nbudget tool_calls 3\napproval bash *\nrun {{prompt}}\n");
        repo.EditJson("smoke/exam.json", e =>
        {
            e.Remove("hooks");
            e["tries"] = attempts;
            e["stages"] = new JsonArray(
                JsonNode.Parse("""{"id": "ask-help", "about": "Ask a tool for its help", "prompt": "MOCK:tool=bash git --help"}"""),
                JsonNode.Parse("""{"id": "say-hello", "about": "Answer in one turn", "prompt": "MOCK:response=hello world", "expect": {"answer_contains": "hello"}}"""));
            e["configurations"] = JsonNode.Parse("""
                { "a": { "provider": "Mock", "model": "mock" },
                  "b": { "from": "a", "harness": "nb", "note": "the same as a in all it does, with nb's harness said outright" } }
                """);
            e["baseline"] = "a";
        });
        repo.Run("smoke");
        var exam = repo.LoadExam("smoke");
        var current = Bank.Select(repo.Root, exam).Current;
        Grade.Attempts(repo.Root, exam, current, TextWriter.Null);
        return exam;
    }

    static ConfigurationsFile Report(TestRepo repo, Exam exam)
    {
        var selection = Bank.Select(repo.Root, exam);
        return Configurations.Compute(repo.Root, exam, selection.Current, Bank.Of(repo.Root, exam), Results.Collect(repo.Root, exam, selection.Current), null);
    }

    /// <summary>A configuration's tries in the bank, oldest first: each try's directory.</summary>
    static List<string> TriesOf(TestRepo repo, Exam exam, string key) =>
        Bank.Of(repo.Root, exam).Where(a => a.Configuration == key).OrderBy(a => a.TryNumber).Select(a => Path.GetDirectoryName(Path.GetDirectoryName(a.Dir(repo.Root)))!).Distinct().ToList();

    /// <summary>A verdict planted in the stage's grades, which is what the report reads.</summary>
    static void EditChecks(string tryDir, string stage, Action<JsonObject> edit)
    {
        // Every grade kept: the report reads the one under the standard as it is now, and a test that moved the standard has an earlier one beside it.
        foreach (var file in Directory.GetFiles(Path.Combine(tryDir, "stages", stage, Layout.GradesDir)))
        {
            var grade = JsonNode.Parse(File.ReadAllText(file))!.AsObject();
            edit(grade["checks"]!.AsObject());
            File.WriteAllText(file, grade.ToJsonString());
        }
    }

    [Fact]
    public void AValueIsComparedWithLive_TryAgainstTry_AndEachStageAndCheckIsTallied()
    {
        using var repo = new TestRepo();
        var exam = Made(repo);

        // As run, the two are the same: every try holds every correctness check.
        var same = Report(repo, exam);
        Assert.Equal(("configurations/7", 4, "a"), (same.Schema, same.Configurations[0].CorrectnessChecks, same.Configurations[1].From));
        Assert.Equal(["exit_ok", "says-expected"], same.Stages[0].CorrectnessChecks);
        Assert.All(same.Configurations, c => Assert.Equal((4, 4, 0, new Spread(4, 4, 4)), (c.Tries!.Tries, c.Tries.Passed, c.Tries.Lost, c.Tries.Held)));
        var cell = Assert.Single(Assert.Single(same.Comparisons).Cells);
        Assert.Equal(("compared", "no_difference", 16), (cell.State, cell.Held!.Direction, cell.Held.Pairings));

        // Now b's second stage answers wrong in every try: fewer correctness checks held, in all 16 pairings.
        foreach (var dir in TriesOf(repo, exam, B))
            EditChecks(dir, "2-say-hello", c => c["says-expected"]!["result"] = "fail");
        var worse = Report(repo, exam);
        var b = worse.Configurations[1].Tries!;
        Assert.Equal((0, new Spread(3, 3, 3)), (b.Passed, b.Held));
        var held = worse.Comparisons[0].Cells[0].Held!;
        Assert.Equal(("worse", 0, 16, true), (held.Direction, held.Higher, held.Lower, held.Confirmed));
        Assert.Equal(["right", "wrong"], b.Rows[0].Stages.Select(s => s.Result));
        // A stage across the tries: right in none, and each try held one of its two correctness checks, so the share is a half however many checks a stage has.
        var stage = b.Stages[1];
        Assert.Equal(("say-hello", 0, 4, 2, 4, new Spread(0.5, 0.5, 0.5), 0.5), (stage.Id, stage.Right, stage.Of, stage.Checks, stage.Graded, stage.Share, stage.Average));
        Assert.Equal(("says-expected", 4), (Assert.Single(stage.DidNotHold!).Check, stage.DidNotHold![0].Tries));
        Assert.Null(b.Stages[0].DidNotHold);
        Assert.Equal((1, 2), (b.Rows[0].Stages[1].Held, b.Rows[0].Stages[1].Of));
        // Each check's rate is over the times it was asked, whatever the stage.
        var said = b.Checks!.Single(k => k.Check == "says-expected");
        Assert.Equal((Roles.Correctness, said.Asked - 4, said.Asked), (said.Role, said.Held, said.Asked));
    }

    [Fact]
    public void QualityChecksHeld_IsTheSecondMeasure_ComparedBesideCorrectness_AndInNoVerdict()
    {
        using var repo = new TestRepo();
        Made(repo);
        // Two checks the exam already asks are said to be preferred, not required.
        repo.EditJson("smoke/exam.json", e => e["grading"]!["quality"] = new JsonArray("no_denials", "not_nudged"));
        var exam = repo.LoadExam("smoke");
        Grade.Attempts(repo.Root, exam, Bank.Select(repo.Root, exam).Current, TextWriter.Null);

        // As run, every try holds both in both stages: four of four, and nothing to tell the two apart.
        var same = Report(repo, exam);
        Assert.All(same.Configurations, c => Assert.Equal((4, new Spread(4, 4, 4)), (c.Tries!.QualityChecks, c.Tries.Quality)));
        Assert.Equal((4, 4), (same.Configurations[0].Tries!.Rows[0].QualityHeld, same.Configurations[0].Tries!.Rows[0].QualityAsked));
        var cell = same.Comparisons[0].Cells[0];
        Assert.Equal((Measure.NoDifference, 16), (cell.Quality!.Direction, cell.Quality.Pairings));
        // A clean gate says how many tries saw no failure, and what so few would still allow (project/plans/correctness-as-a-gate.md).
        Assert.StartsWith("b against a: every try on both sides held every correctness check, so correctness does not tell them apart. "
            + "No try failed, in 4 a side, and that many would still allow either to fail as often as about 1 time in 2. No difference seen on quality checks held", same.Comparisons[0].Sentence);
        // A cost that leans and is not confirmed is named there, since nothing else tells the two apart; one that does not lean is not.
        foreach (var (name, cost) in new[] { ("tool calls", cell.ToolCalls), ("tokens", cell.Tokens) })
            Assert.Equal(cost?.Assessment is "leans_worse" or "leans_better", Regex.IsMatch(same.Comparisons[0].Sentence, $@"Leaning (worse|better), not confirmed: [a-z, ]*\b{name}\b"));

        // b is nudged in its first stage in every try, and in one try the other quality check errors there: fewer held, one fewer asked, no try taken out.
        var tries = TriesOf(repo, exam, B);
        foreach (var dir in tries) EditChecks(dir, "1-ask-help", c => c["not_nudged"]!["result"] = "fail");
        EditChecks(tries[0], "1-ask-help", c => c["no_denials"]!["result"] = "error");
        var worse = Report(repo, exam);
        var b = worse.Configurations[1].Tries!;
        Assert.Equal((4, 4, new Spread(4, 4, 4), new Spread(2, 3, 3)), (b.Tries, b.Passed, b.Held, b.Quality));
        Assert.Equal((2, 3), (b.Rows[0].QualityHeld, b.Rows[0].QualityAsked));   // of four: one failed, one errored and was not asked
        Assert.Equal((3, 4), (b.Rows[1].QualityHeld, b.Rows[1].QualityAsked));
        var compared = worse.Comparisons[0];
        var quality = compared.Cells[0].Quality!;
        Assert.Equal(("worse", 0, 16, true), (quality.Direction, quality.Higher, quality.Lower, quality.Confirmed));
        // Correctness alone makes the verdict; quality is said, counted among the confirmed differences and a finding.
        Assert.Equal(Measure.NoDifference, compared.Verdict);
        Assert.Matches(@"so correctness does not tell them apart\. No try failed, in [^.]*\. Worse on quality checks held, confirmed \(p = 0\.029\)\.", compared.Sentence);
        Assert.Contains(compared.Findings!, f => f is { Measure: "quality checks held", Assessment: "worse" });
        Assert.Contains("| Quality checks held |", Configurations.Markdown(worse));

        // A prediction may name it, and reads like any other measure.
        repo.Write("smoke/predictions/b.json", """{"configuration": "b", "written": "2026-01-01", "changes": [{"metric": "quality_held", "direction": "less"}]}""");
        var problems = new List<Problem>();
        var predictions = Predictions.Load(repo.Root, exam, problems);
        Assert.Empty(problems);
        var current = Bank.Select(repo.Root, exam).Current;
        var rows = Results.Collect(repo.Root, exam, current);
        var outcome = PredictionOutcomes.Compute(repo.Root, exam, predictions, worse.Configurations.ToDictionary(c => c.Key, c => c.Tries!), rows, current).Single().Changes.Single();
        Assert.Equal(PredictionOutcomes.Supported, outcome.Outcome);
    }

    // project/plans/reading-tries.md, cut 2: the table a reader starts from, with the tries no report reads.
    [Fact]
    public void TheTryList_HasEveryTryOfTheBank_WithWhatBecameOfIt()
    {
        using var repo = new TestRepo();
        var exam = Made(repo, attempts: 2);
        var tries = TriesOf(repo, exam, B);
        EditChecks(tries[0], "2-say-hello", c => c["says-expected"]!["result"] = "fail");
        var lostStage = Path.Combine(tries[1], "stages", "2-say-hello");
        File.WriteAllText(Path.Combine(lostStage, "status"), "failed\n");
        var manifest = JsonNode.Parse(File.ReadAllText(Path.Combine(lostStage, "manifest.json")))!.AsObject();
        manifest["status"] = "failed"; manifest["status_reason"] = "did not run: provider_error";
        File.WriteAllText(Path.Combine(lostStage, "manifest.json"), manifest.ToJsonString());
        Runner.Run(repo.Root, exam, Exam.LoadConfig(repo.Root, []), null, null, "test", TextWriter.Null, Verbs.ForRun(exam, [A]), null, practice: true);

        var answer = TryList.Of(repo.Root, exam);
        Assert.Equal(TriesAnswer.SchemaName, answer.Schema);
        Assert.Equal(["counted", "counted", "practice", "counted", "lost"], answer.Tries.Select(t => t.State));
        Assert.Equal([A, A, A, B, B], answer.Tries.Select(t => t.Configuration));

        // A counted try has the report's numbers, and the checks it did not pass.
        var missed = answer.Tries[3];
        var row = Report(repo, exam).Configurations[1].Tries!.Rows.Single();
        Assert.Equal((row.Held, row.Of, row.ToolCalls, row.TokensIn), (missed.Held!.Value, missed.Of!.Value, missed.ToolCalls, missed.TokensIn));
        Assert.Equal(1, missed.Kinds!["shell"]);
        Assert.Contains(missed.Checks!, c => (c.Stage, c.Check, c.Result) == ("say-hello", "says-expected", "fail"));
        Assert.Equal($"/smoke/try/{missed.Id}", missed.Address);

        // A lost try says where and why, has no page, and still counts the stage that completed.
        var lost = answer.Tries[4];
        Assert.Equal(("say-hello: did not run: provider_error", null, null), (lost.Why, lost.Address, lost.Held));
        Assert.Equal(1, lost.ToolCalls);

        // A practice try is listed, marked, and holds nothing of the report's.
        var practice = answer.Tries[2];
        Assert.True(practice.Practice);
        Assert.Null(practice.Held);

        var said = TryList.Said(answer).ToList();
        Assert.Equal("smoke: 5 tries: 3 counted, 1 lost, 1 practice", said[0]);
        Assert.Matches($@"^{missed.Id}  b  counted   held {missed.Held} of {missed.Of}; .*calls? \(.*shell 1.*\); .*not passed: say-hello/says-expected$", said[4]);
        Assert.EndsWith("say-hello: did not run: provider_error", said[5]);

        // Narrowed to one configuration, as the other verbs are.
        Assert.All(TryList.Of(repo.Root, exam, [A]).Tries, t => Assert.Equal(A, t.Configuration));
    }

    [Fact]
    public void TooFewTries_CannotConfirm_AndALostTryIsInNoNumber()
    {
        using var repo = new TestRepo();
        var exam = Made(repo, attempts: 2);
        var tries = TriesOf(repo, exam, B);
        EditChecks(tries[0], "2-say-hello", c => c["says-expected"]!["result"] = "fail");
        // One of b's tries turns out to have been lost: its second stage did not run.
        var lostStage = Path.Combine(tries[1], "stages", "2-say-hello");
        File.WriteAllText(Path.Combine(lostStage, "status"), "failed\n");
        var manifest = JsonNode.Parse(File.ReadAllText(Path.Combine(lostStage, "manifest.json")))!.AsObject();
        manifest["status"] = "failed"; manifest["status_reason"] = "did not run: provider_error";
        File.WriteAllText(Path.Combine(lostStage, "manifest.json"), manifest.ToJsonString());

        var stats = Report(repo, exam);
        var b = stats.Configurations[1];
        Assert.Equal((1, 1, "partial"), (b.Made, b.Lost, b.State));
        var lost = Assert.Single(stats.Lost);
        Assert.Equal((B, "say-hello", "did not run: provider_error"), (lost.Configuration, lost.At, lost.Why));
        var cell = stats.Comparisons[0].Cells[0];
        Assert.Equal((1, 2), (cell.Tries, cell.OtherTries));
        Assert.False(cell.Held!.Confirmed);

        var md = Configurations.Markdown(stats);
        Assert.Contains("| b | 1 of 2 |", md);
        Assert.Contains("did not run: provider_error", md);
    }

    [Fact]
    public void AgentErrors_InSeveralConfigurations_SayWhyOnce()
    {
        using var repo = new TestRepo();
        repo.CopyExam("smoke");
        var exam = repo.LoadExam("smoke");
        var merged = Assert.Single(Cautions.Merged(exam, [Cautions.Of(exam, new AgentErrorTries("a", 1, ["t1"])), Cautions.Of(exam, new AgentErrorTries("b", 2, ["t2", "t3"]))]));
        Assert.Equal("3 tries · 2 configurations", merged.Fact);
        Assert.Equal($"In 3 tries the agent exited on an error of its own: a (t1); b (t2, t3). {AgentErrorTries.Why}", merged.Sentence);
    }

    [Fact]
    public void AWithdrawnTry_IsNeitherCountedNorLost_AndRunNumbersAfterIt()
    {
        using var repo = new TestRepo();
        var exam = Made(repo, attempts: 2);
        // b's second try is moved out of the bank by hand, and its log entry still names it; the mark is all that is left.
        var gone = TriesOf(repo, exam, B)[1];
        Directory.Delete(gone, recursive: true);
        Directory.CreateDirectory(gone);
        File.WriteAllText(Path.Combine(gone, "withdrawn.json"), """{"schema":"withdrawn/1","reason":"its agent printed a secret","since":"2026-12-17"}""");

        var stats = Report(repo, exam);
        var b = stats.Configurations[1];
        Assert.Equal((1, 0), (b.Made, b.Lost));
        Assert.Empty(stats.Lost);
        var withdrawn = Assert.Single(Bank.Withdrawn(repo.Root, exam));
        Assert.Equal((B, 2, "its agent printed a secret"), (withdrawn.Of.Configuration, withdrawn.Of.TryNumber, withdrawn.Mark!.Reason));
        // One try of b is wanted again, and it is numbered after the withdrawn one, so a number still names one try.
        var missing = Bank.Missing(exam, Bank.All(repo.Root, exam), withdrawn: Bank.Withdrawn(repo.Root, exam));
        Assert.All(missing, m => Assert.Equal((B, 3), (m.Assistant.Id, m.TryNumber)));
        Assert.NotEmpty(missing);
    }

    [Fact]
    public void TheReportVerb_WritesTheNumbers_AndNoFrictionFile()
    {
        using var repo = new TestRepo();
        Made(repo, attempts: 1);
        Assert.Equal(0, Verbs.Report(repo.Root, "smoke"));
        var dir = Path.Combine(repo.Root, "reports", "smoke", "explore");
        Assert.Equal(["results.jsonl", "stats.json", "summary.md"], Directory.GetFiles(dir).Select(Path.GetFileName).Order(StringComparer.Ordinal));
        var stats = JsonNode.Parse(File.ReadAllText(Path.Combine(dir, "stats.json")))!;
        Assert.Equal("configurations/7", stats["schema"]!.GetValue<string>());
        Assert.Equal(2, stats["configurations"]![0]!["tries"]!["rows"]![0]!["stages"]!.AsArray().Count);
        Assert.Equal(4, File.ReadAllLines(Path.Combine(dir, "results.jsonl")).Length);
        // A heading has a blank line before it, whichever section came last; a model named as its provider is said once.
        var summary = File.ReadAllText(Path.Combine(dir, "summary.md"));
        Assert.Contains("\n\n## How this was counted", summary);
        Assert.DoesNotContain("Mock mock", summary);
    }

    [Fact]
    public void ACleanGate_SaysNoFailureInSoMany_AndWhatSoFewStillAllow()
    {
        Assert.Equal("No try failed, in 4 a side, and that many would still allow either to fail as often as about 1 time in 2.", Configurations.NoFailureSeen(4, 4));
        // The side with fewer bounds it.
        Assert.Equal("No try failed, in 8 and 4, and that many would still allow either to fail as often as about 1 time in 2.", Configurations.NoFailureSeen(8, 4));
        Assert.EndsWith("about 1 time in 3.", Configurations.NoFailureSeen(8, 8));
        Assert.EndsWith("about 1 time in 11.", Configurations.NoFailureSeen(30, 30));
        Assert.EndsWith("fail nearly every time.", Configurations.NoFailureSeen(1, 5));
    }
}
