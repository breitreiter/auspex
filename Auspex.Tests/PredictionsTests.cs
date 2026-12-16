using System.Text.Json.Nodes;
using Auspex;

namespace Auspex.Tests;

/// <summary>
/// Predictions and predictions (plans/axes-build.md, slice 6), on the scripted exam with known answers: a prediction names
/// one full configuration, its predictions say when they were written, are pinned before its tries or said to be post hoc, and each is held against the
/// tries, a miss as plainly as a hit.
/// </summary>
public class PredictionsTests
{
    static TestRepo Repo(string prediction, string body, int attempts = 4)
    {
        var repo = new TestRepo();
        repo.CopyExam("axes-answers");
        repo.EditJson("axes-answers/exam.json", e => e["tries"] = attempts);
        repo.Write($"axes-answers/predictions/{prediction}.json", body);
        return repo;
    }

    static void Make(TestRepo repo, params string[] names)
    {
        foreach (var name in names)
        {
            var exam = repo.LoadExam("axes-answers");
            var keys = Verbs.ForRun(exam, [name], scenario: "billing");
            Runner.Run(repo.Root, exam, Exam.LoadConfig(repo.Root, []), null, null, "test", TextWriter.Null, keys);
        }
        var graded = repo.LoadExam("axes-answers");
        Grade.Attempts(repo.Root, graded, Bank.Select(repo.Root, graded).Current, TextWriter.Null);
    }

    static (List<Prediction> Predictions, List<Problem> Problems) Load(TestRepo repo)
    {
        var problems = new List<Problem>();
        return (Predictions.Load(repo.Root, repo.LoadExam("axes-answers"), problems), problems);
    }

    static List<PredictionReport> Outcomes(TestRepo repo)
    {
        var exam = repo.LoadExam("axes-answers");
        var current = Bank.Select(repo.Root, exam).Current;
        return Configurations.Compute(repo.Root, exam, current, Bank.Of(repo.Root, exam), Results.Collect(repo.Root, exam, current), null, Load(repo).Predictions).Predictions ?? [];
    }

    [Fact]
    public void APrediction_PinnedBeforeItsTries_IsHeldAgainstThem_AMissAsPlainlyAsAHit()
    {
        // The scripted exam makes the rewritten guide better in billing: one prediction is right, and one is wrong on purpose.
        using var repo = Repo("rewritten", """
            { "configuration": "rewritten", "scenario": "billing", "note": "the guide rewritten", "written": "2020-01-01",
              "changes": [ { "metric": "held", "direction": "more", "because": "it says to read the note first" },
                               { "check": "cites-note", "direction": "less" },
                               { "metric": "tool_calls", "direction": "more" },
                               { "metric": "tool_calls", "direction": "same" },
                               { "metric": "held", "direction": "same" } ] }
            """);
        var prediction = Assert.Single(Load(repo).Predictions);
        Assert.Equal(("rewritten", "shipped"), (prediction.Configuration.Name, prediction.Against.Name));
        Assert.Null(prediction.Def.Standard);

        // Pinned once, with the standard of each stage it will be graded under; pinning again changes nothing.
        Assert.True(Predictions.Stamp(repo.LoadExam("axes-answers"), prediction));
        prediction = Load(repo).Predictions[0];
        Assert.Equal("2020-01-01", prediction.Def.Written);
        Assert.Equal(["billing-question"], prediction.Def.Standard!.Keys);
        Assert.False(Predictions.Stamp(repo.LoadExam("axes-answers"), prediction));
        Assert.Contains("\"note\": \"the guide rewritten\"", File.ReadAllText(prediction.File));

        // Before any try: not run, never a miss.
        Assert.All(Assert.Single(Outcomes(repo)).Changes, p => Assert.Equal("not_run", p.Outcome));

        Make(repo, "shipped", "rewritten");
        var report = Assert.Single(Outcomes(repo));
        Assert.False(report.PostHoc);
        Assert.Empty(report.Labels);
        var (held, cites, calls) = (report.Changes[0], report.Changes[1], report.Changes[2]);
        Assert.Contains(held.Outcome, new[] { "supported", "inconclusive" });
        Assert.StartsWith("Predicted more correctness checks held than shipped in billing: it went that way", held.Sentence);
        Assert.Equal("it says to read the note first", held.Because);
        // Predicted the wrong way round: said so, in the same words a hit gets.
        Assert.Contains(cites.Outcome, new[] { "contradicted", "inconclusive" });
        Assert.StartsWith("Predicted cites-note to hold in fewer stages than shipped in billing: it went the other way", cites.Sentence);
        // Every scripted try makes one tool call: a prediction of more did not happen.
        Assert.Equal("no_difference", calls.Outcome);
        Assert.Contains("it did not happen", calls.Sentence);
        // A prediction of no change is never supported: none seen is said as that, and a difference as which way it went.
        var (noCalls, noHeld) = (report.Changes[3], report.Changes[4]);
        Assert.Equal("no_difference", noCalls.Outcome);
        Assert.StartsWith("Predicted no change in tool calls against shipped in billing: no difference seen in", noCalls.Sentence);
        Assert.EndsWith("That does not show the two are the same.", noCalls.Sentence);
        Assert.Contains(noHeld.Outcome, new[] { "contradicted", "inconclusive" });
        Assert.StartsWith("Predicted no change in correctness checks held against shipped in billing: it went up", noHeld.Sentence);

        var exam = repo.LoadExam("axes-answers");
        var stats = Configurations.Compute(repo.Root, exam, Bank.Select(repo.Root, exam).Current, Bank.Of(repo.Root, exam), Results.Collect(repo.Root, exam, Bank.Select(repo.Root, exam).Current), null, Load(repo).Predictions);
        Assert.Contains("## Predictions", Configurations.Markdown(stats));
        // A comparison that reads the prediction's configuration carries its predictions.
        Assert.Equal("rewritten", Assert.Single(Answers.Compare(repo.Root, exam, "rewritten", null, "billing", null).Predictions!).Name);
    }

    [Fact]
    public void APredictionWrittenAfterItsTries_IsPostHoc_AndOneWhoseChecksChanged_SaysTheStandardMoved()
    {
        using var repo = Repo("rewritten", """{ "configuration": "rewritten", "scenario": "billing", "written": "2020-01-01", "changes": [ { "metric": "held", "direction": "more" } ] }""", attempts: 1);
        Make(repo, "shipped", "rewritten");
        // Written before any try was made: nothing to say.
        Assert.Empty(Assert.Single(Outcomes(repo)).Labels);

        // Written at a time before which a try had been made: post hoc, and said.
        repo.EditJson("axes-answers/predictions/rewritten.json", c => { c["written"] = "2099-01-01T00:00Z"; c["standard"] = new JsonObject { ["billing-question"] = Standard.Hash(repo.LoadExam("axes-answers"), repo.LoadExam("axes-answers").Stages[0]) }; });
        var late = Assert.Single(Outcomes(repo));
        Assert.True(late.PostHoc);
        Assert.StartsWith("Post hoc: 1 try of rewritten had been made before this prediction was written", Assert.Single(late.Labels));

        // The checks change after the pin: the prediction is held against a standard it was not written under.
        repo.EditJson("axes-answers/exam.json", e => e["grading"]!["checks"]!["cites-note"]!["when"] = "configuration != rewritten");
        var graded = repo.LoadExam("axes-answers");
        Grade.Attempts(repo.Root, graded, Bank.Select(repo.Root, graded).Current, TextWriter.Null);
        var moved = Assert.Single(Outcomes(repo));
        Assert.True(moved.StandardChanged);
        Assert.Contains(moved.Labels, l => l.StartsWith("The standard changed after this prediction was pinned"));
    }

    public static TheoryData<string, string, string> Refusals => new()
    {
        { """{ "scenario": "billing", "changes": [ { "metric": "held", "direction": "more" } ] }""", "configuration", "required" },
        // A list of scenarios is refused: one, or none for every one.
        { """{ "configuration": "rewritten", "scenario": ["billing", "returns"], "written": "2026-11-24", "changes": [ { "metric": "held", "direction": "more" } ] }""", "scenario", "" },
        { """{ "configuration": "rewritten", "against": "rewritten", "scenario": "billing", "written": "2026-11-24", "changes": [ { "metric": "held", "direction": "more" } ] }""", "against", "the same configuration" },
        // A configuration by its name, never by what it was under axes.
        { """{ "configuration": "prompt=rewritten", "scenario": "billing", "written": "2026-11-24", "changes": [ { "metric": "held", "direction": "more" } ] }""", "configuration", "is not a configuration of this exam" },
        { """{ "configuration": "shipped", "scenario": "billing", "changes": [ { "metric": "held", "direction": "more" } ] }""", "against", "is the exam's baseline" },
        { """{ "configuration": "rewritten", "scenario": "billing" }""", "changes", "at least one is required" },
        { """{ "configuration": "rewritten", "scenario": "billing", "changes": [ { "metric": "held", "direction": "more" } ] }""", "written", "required: when this prediction was made" },
        { """{ "configuration": "rewritten", "scenario": "billing", "written": "last Tuesday", "changes": [ { "metric": "held", "direction": "more" } ] }""", "written", "is not a date" },
        { """{ "configuration": "rewritten", "scenario": "billing", "written": "2026-11-24", "changes": [ { "metric": "held", "check": "cites-note", "direction": "more" } ] }""", "changes[0]", "names one thing" },
        { """{ "configuration": "rewritten", "scenario": "billing", "written": "2026-11-24", "changes": [ { "metric": "held", "direction": "better" } ] }""", "changes[0].direction", "\"more\" or \"less\"" },
        { """{ "configuration": "rewritten", "scenario": "billing", "written": "2026-11-24", "changes": [ { "metric": "happiness", "direction": "more" } ] }""", "changes[0].metric", "not a number a try gives" },
        { """{ "configuration": "rewritten", "scenario": "billing", "written": "2026-11-24", "changes": [ { "metric": "flagged_steps", "direction": "more" } ] }""", "changes[0].metric", "went with friction in 0.9.0" },
        { """{ "configuration": "rewritten", "scenario": "billing", "written": "2026-11-24", "changes": [ { "metric": "duration", "direction": "less" } ] }""", "changes[0].metric", "time is not compared" },
        { """{ "configuration": "rewritten", "scenario": "billing", "written": "2026-11-24", "changes": [ { "check": "gone", "direction": "more" } ] }""", "changes[0].check", "not a check any stage carries" },
    };

    [Theory]
    [MemberData(nameof(Refusals))]
    public void APredictionsFile_IsRefusedWhereItIsWrong(string body, string field, string says)
    {
        using var repo = Repo("rewritten", body);
        var (predictions, problems) = Load(repo);
        Assert.Empty(predictions);
        Assert.Contains(problems, p => p.File == "exams/axes-answers/predictions/rewritten.json" && p.Field == field && p.Message.Contains(says));
    }

    [Fact]
    public void APredictionThatNamesNoScenario_IsReadAcrossEveryOne_AndACheckSomeScenarioDoesNotAsk_IsRefused()
    {
        using var repo = Repo("rewritten", """{ "configuration": "rewritten", "written": "2020-01-01", "changes": [ { "metric": "held", "direction": "more" }, { "metric": "tool_calls", "direction": "same" } ] }""", attempts: 1);
        var prediction = Assert.Single(Load(repo).Predictions);
        Assert.True(prediction.Across);
        Assert.Equal(["billing", "returns"], prediction.Pairs.Select(p => p.Mine.Scenario));
        Assert.Equal(("rewritten", "shipped"), (prediction.Key, prediction.AgainstKey));

        // Made in both scenarios: each change is read across them, a try ranked only against tries of its own scenario.
        foreach (var name in new[] { "shipped", "rewritten" })
        {
            var exam = repo.LoadExam("axes-answers");
            Runner.Run(repo.Root, exam, Exam.LoadConfig(repo.Root, []), null, null, "test", TextWriter.Null, Verbs.ForRun(exam, [name]));
        }
        var graded = repo.LoadExam("axes-answers");
        Grade.Attempts(repo.Root, graded, Bank.Select(repo.Root, graded).Current, TextWriter.Null);
        var report = Assert.Single(Outcomes(repo));
        Assert.True(report.Across);
        Assert.Equal(("rewritten", "shipped"), (report.Configuration, report.Against));
        var held = report.Changes[0];
        Assert.Equal((2, 2), (held.Tries, held.AgainstTries));
        Assert.Contains("across 2 scenarios", held.Sentence);
        Assert.Contains("in 2 of 2 scenarios", held.Sentence);

        // A check asked in one scenario only: read across every one, it would be a list of scenarios by another way, so it is refused; named for its scenario, it stands.
        repo.EditJson("axes-answers/exam.json", e => e["scenarios"]!["billing"]!["stages"]![0]!["checks"] = new JsonObject { ["billing-only"] = new JsonObject { ["exit_reason"] = "ok" } });
        repo.Write("axes-answers/predictions/rewritten.json", """{ "configuration": "rewritten", "written": "2020-01-01", "changes": [ { "check": "billing-only", "direction": "more" } ] }""");
        var (none, problems) = Load(repo);
        Assert.Empty(none);
        Assert.Contains(problems, p => p.Field == "changes[0].check" && p.Message.Contains("is not asked in every scenario (not in returns)"));
        repo.EditJson("axes-answers/predictions/rewritten.json", c => c["scenario"] = "billing");
        Assert.False(Assert.Single(Load(repo).Predictions).Across);
    }

    [Fact]
    public void APredictionOfACheckWrittenAfterItsTries_IsPostHoc_NeverRefused()
    {
        using var repo = Repo("rewritten", """{ "configuration": "rewritten", "scenario": "billing", "written": "2020-01-01", "changes": [ { "metric": "held", "direction": "more" } ] }""", attempts: 1);
        Make(repo, "shipped", "rewritten");
        Assert.False(Assert.Single(Outcomes(repo)).PostHoc);

        // A check added after the tries were first graded, and a prediction of it: chosen, perhaps, for what those tries showed (rule 4).
        repo.EditJson("axes-answers/exam.json", e => e["grading"]!["checks"]!["late"] = new JsonObject { ["exit_reason"] = "ok" });
        var exam = repo.LoadExam("axes-answers");
        Grade.Attempts(repo.Root, exam, Bank.Select(repo.Root, exam).Current, TextWriter.Null);
        repo.Write("axes-answers/predictions/rewritten.json", """{ "configuration": "rewritten", "scenario": "billing", "written": "2020-01-01", "changes": [ { "check": "late", "direction": "more" }, { "metric": "held", "direction": "more" } ] }""");
        var report = Assert.Single(Outcomes(repo));
        Assert.True(report.PostHoc);
        Assert.Equal([true, false], report.Changes.Select(c => c.PostHoc));
        Assert.StartsWith("Post hoc: late was first graded after 2 of the tries it is read on had been made", Assert.Single(report.Labels));
        Assert.NotEqual(PredictionOutcomes.NotRun, report.Changes[0].Outcome);
    }

    [Fact]
    public void AComparison_CountsOnlyTheChecksBothSidesAreAsked_AndListsTheRest()
    {
        // cites-note is a correctness check asked of every configuration but rewritten: checks held would otherwise set 3 of 3 against 4 of 4.
        using var repo = Repo("rewritten", """{ "configuration": "rewritten", "scenario": "billing", "written": "2020-01-01", "changes": [ { "metric": "held", "direction": "more" } ] }""", attempts: 2);
        repo.EditJson("axes-answers/exam.json", e => e["grading"]!["checks"]!["cites-note"]!["when"] = "configuration != rewritten");
        Make(repo, "shipped", "rewritten");
        var exam = repo.LoadExam("axes-answers");
        var common = Configurations.Common(exam, Scenarios.Unit("rewritten", "billing"), Scenarios.Unit("shipped", "billing"));
        Assert.False(common.Same);
        Assert.Equal(3, common.Correctness.Count);
        Assert.Equal([("cites-note", "shipped")], common.OneSide);

        var answer = Answers.Compare(repo.Root, exam, "rewritten", null, "billing", null);
        var cell = Assert.Single(answer.Cells, c => c.State == "compared");
        Assert.True(cell.Held!.Median <= 3 && cell.Held.OtherMedian <= 3);
        var oneSide = Assert.Single(answer.Cautions, c => c.Kind == Caution.OneSide);
        Assert.Equal("cites-note", oneSide.Fact);
        Assert.Contains("cites-note (only shipped)", oneSide.Sentence);
        // A prediction's checks held reads the same common checks as the comparison.
        var change = Assert.Single(Assert.Single(Outcomes(repo)).Changes);
        Assert.Equal(cell.Held.Higher, change.Measure!.Higher);
        Assert.Equal(cell.Held.Lower, change.Measure.Lower);

        // And a prediction of a check the other side is not asked is refused: there is nothing to compare it with.
        repo.Write("axes-answers/predictions/rewritten.json", """{ "configuration": "long", "against": "rewritten", "scenario": "billing", "written": "2020-01-01", "changes": [ { "check": "cites-note", "direction": "more" } ] }""");
        var (none, problems) = Load(repo);
        Assert.Empty(none);
        Assert.Contains(problems, p => p.Field == "changes[0].check" && p.Message.Contains("is not asked of rewritten"));
    }
}
