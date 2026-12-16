using System.Text.Json.Nodes;
using Auspex;

namespace Auspex.Tests;

/// <summary>
/// Grades over time (plans/axes-build.md, slice 5), on the scripted exam with known answers: a grade names the standard
/// it was made under and an earlier one is kept beside it; a check may apply in some configurations only; a try with no
/// grade under the checks as they are now is not yet graded; and what moved with nothing re-run is said.
/// </summary>
public class StandardTests
{
    /// <summary>One try each of the shipped and rewritten guides in both scenarios, graded.</summary>
    static TestRepo Made()
    {
        var repo = new TestRepo();
        repo.CopyExam("axes-answers");
        repo.EditJson("axes-answers/exam.json", e => e["tries"] = 1);
        foreach (var name in new[] { "shipped", "rewritten" })
        {
            var exam = repo.LoadExam("axes-answers");
        var keys = Verbs.ForRun(exam, [name]);
            Runner.Run(repo.Root, exam, Exam.LoadConfig(repo.Root, []), null, null, "test", TextWriter.Null, keys);
        }
        Grade_(repo);
        return repo;
    }

    static List<Grade.AttemptGrade> Grade_(TestRepo repo, string? only = null)
    {
        var exam = repo.LoadExam("axes-answers");
        var current = Bank.Select(repo.Root, exam).Current.Where(a => only is null || Scenarios.Split(a.Configuration).Configuration == only).ToList();
        return Grade.Attempts(repo.Root, exam, current, TextWriter.Null);
    }

    static (ConfigurationsFile Stats, Exam Exam) Report(TestRepo repo)
    {
        var exam = repo.LoadExam("axes-answers");
        var current = Bank.Select(repo.Root, exam).Current;
        return (Configurations.Compute(repo.Root, exam, current, Bank.Of(repo.Root, exam), Results.Collect(repo.Root, exam, current), null), exam);
    }

    /// <summary>The one stage of a configuration's try in billing.</summary>
    static string StageOf(TestRepo repo, Exam exam, string name) =>
        Bank.Select(repo.Root, exam).Current.Single(a => a.Configuration == Scenarios.Unit(name, "billing")).Dir(repo.Root);

    [Fact]
    public void AGrade_NamesTheStandardItWasMadeUnder_AndARegradeUnderAnotherIsKeptBesideIt()
    {
        using var repo = Made();
        var exam = repo.LoadExam("axes-answers");
        var stage = StageOf(repo, exam, "shipped");
        var first = Assert.Single(Standard.History(stage));
        Assert.Equal(Standard.Hash(exam, exam.Stages[0]), first.Standard);
        Assert.Equal(exam.Hash, first.ExamHash);
        Assert.True(Standard.Current(exam, exam.Stages[0], stage));

        // Graded again under the same checks, the record is replaced: one standard, one file.
        Grade_(repo);
        Assert.Single(Standard.History(stage));

        // A prompt is not the standard; a check's fields, its script or the expected values are.
        repo.EditJson("axes-answers/exam.json", e => e["description"] = "said another way");
        Assert.Equal(first.Standard, Standard.Hash(repo.LoadExam("axes-answers"), exam.Stages[0]));
        repo.EditJson("axes-answers/exam.json", e => e["grading"]!["checks"]!["tidy"] = JsonNode.Parse("""{ "max_tool_calls": 3 }"""));
        exam = repo.LoadExam("axes-answers");
        Assert.NotEqual(first.Standard, Standard.Hash(exam, exam.Stages[0]));

        // Until graded again the try is not yet graded: it is in no number, and a comparison of it is refused.
        Assert.False(Standard.Current(exam, exam.Stages[0], stage));
        var (stats, _) = Report(repo);
        Assert.All(stats.Configurations.Where(c => c.Name is "shipped" or "rewritten"), c => Assert.Equal(("not_graded", 1), (c.State, c.NotGraded)));
        Assert.Contains("not yet graded under the checks as they are now", Assert.Throws<AuspexException>(() => Answers.Compare(repo.Root, exam, "rewritten", null, null, null)).Message);
        Assert.Equal([1, 1], Answers.Coverage(repo.Root, exam, null).Configurations.Where(c => Scenarios.Split(c.Configuration).Configuration == "shipped").Select(c => c.NotGraded));

        // Graded lazily: one configuration is read, the rest stay not yet graded.
        Grade_(repo, only: "shipped");
        (stats, _) = Report(repo);
        Assert.All(stats.Configurations.Where(c => c.Name == "shipped"), c => Assert.Equal(("made", 0), (c.State, c.NotGraded)));
        Assert.All(stats.Configurations.Where(c => c.Name == "rewritten"), c => Assert.Equal("not_graded", c.State));
        // Both grades are on file, the old one under the old standard; and the new check is one found later.
        Assert.Equal(2, Standard.History(stage).Count);
        Assert.DoesNotContain("tidy", Standard.History(stage)[0].Checks.Keys);
        var added = Assert.Single(stats.StandardMoved!);
        Assert.Equal(("tidy", "added", 2), (added.Check, added.Kind, added.Stages));
    }

    [Fact]
    public void RewordingACheck_LeavesItsTriesGraded_AndAGradeMadeUnderTheEarlierHashIsStillRead()
    {
        using var repo = Made();
        var exam = repo.LoadExam("axes-answers");
        var stage = StageOf(repo, exam, "shipped");
        var name = exam.ChecksFor(exam.Stages[0]).Keys.First();
        var before = Standard.Hash(exam, exam.Stages[0]);

        // A grade made before 2026-12-10 is filed under the hash of then, which had each check's prose in it.
        var earlier = Standard.Earlier(exam, exam.Stages[0]);
        Assert.NotEqual(before, earlier);
        var file = Standard.FileOf(exam, exam.Stages[0], stage);
        File.WriteAllText(Path.Combine(Path.GetDirectoryName(file)!, earlier[7..23] + ".json"), File.ReadAllText(file).Replace(before, earlier));
        File.Delete(file);
        Assert.True(Standard.Current(exam, exam.Stages[0], stage));
        Assert.NotNull(Standard.Read(exam, exam.Stages[0], stage));
        Assert.Empty(Standard.Moves(repo.Root, exam, Bank.Select(repo.Root, exam).Current));

        // Graded again it is filed under the hash as it is now, and a description or a why reworded after that moves nothing.
        Grade_(repo);
        repo.EditJson("axes-answers/exam.json", e =>
        {
            var spec = (e["grading"]!["checks"]![name] ?? e["scenarios"]!.AsObject().First().Value!["stages"]![0]!["checks"]![name])!.AsObject();
            spec["description"] = "said another way";
            spec["why"] = "and for another reason";
        });
        exam = repo.LoadExam("axes-answers");
        Assert.Equal(before, Standard.Hash(exam, exam.Stages[0]));
        Assert.True(Standard.Current(exam, exam.Stages[0], stage));
        Assert.Empty(Standard.Moves(repo.Root, exam, Bank.Select(repo.Root, exam).Current));
    }

    [Fact]
    public void ACheckNarrowedToSomeScenarios_DoesNotApplyElsewhere_AndItsVerdictsThereAreWithdrawn()
    {
        using var repo = Made();
        var (before, _) = Report(repo);
        Assert.All(before.Configurations.Where(c => c.Made > 0), c => Assert.Equal(4, c.CorrectnessChecks));
        Assert.Null(before.StandardMoved);

        repo.EditJson("axes-answers/exam.json", e => e["grading"]!["checks"]!["cites-note"]!["when"] = "scenario != returns");
        var grades = Grade_(repo);
        // Neither pass, fail nor undecided, in the scenario it no longer applies in; and still decided in the other.
        Assert.All(grades.Where(g => Scenarios.Split(g.Configuration).Scenario == "returns"), g => Assert.Equal(Verdict.NotApplicable, g.Checks!["cites-note"].Result));
        Assert.All(grades.Where(g => Scenarios.Split(g.Configuration).Scenario == "billing"), g => Assert.Contains(g.Checks!["cites-note"].Result, new[] { Verdict.Pass, Verdict.Fail }));
        Assert.Equal("applies only when scenario != returns", grades.First(g => Scenarios.Split(g.Configuration).Scenario == "returns").Checks!["cites-note"].Reason);

        var (after, exam) = Report(repo);
        // A try there holds of three checks now, not four: the check is no part of what it can hold.
        Assert.Equal([4, 4, 3, 3], after.Configurations.Where(c => c.Made > 0).Select(c => c.CorrectnessChecks));
        Assert.All(after.Configurations.Where(c => c.Made > 0 && Scenarios.Split(c.Key).Scenario == "returns"), c => Assert.Equal(3, c.Tries!.Rows[0].Of));
        // The report says the standard moved, with what was withdrawn, and so does a comparison that reads those tries.
        var moved = Assert.Single(after.StandardMoved!);
        Assert.Equal(("cites-note", "narrowed", 2), (moved.Check, moved.Kind, moved.Stages));
        Assert.Equal(2, moved.Passed + moved.Failed);
        Assert.Contains("Nothing was re-run; these numbers moved because the standard did.", moved.Sentence);
        Assert.Contains("## The standard moved", Configurations.Markdown(after));
        var onB = Answers.Compare(repo.Root, exam, "rewritten", null, "returns", null);
        Assert.Contains(onB.Cautions, c => c is { Kind: Caution.StandardMoved, Fact: "cites-note no longer applies" } && c.Sentence.StartsWith("The standard moved: cites-note no longer applies"));
        // The report says it once for the exam, in the same form, for its page's header.
        Assert.Contains(after.Cautions!, c => c is { Kind: Caution.StandardMoved, Fact: "cites-note no longer applies" });
        Assert.DoesNotContain("cites-note", onB.Cells.Single(c => c.State == "compared").Checks!.Select(k => k.Check));
        // A comparison that reads none of them carries no such caution.
        Assert.DoesNotContain(Answers.Compare(repo.Root, exam, "rewritten", null, "billing", null).Cautions, c => c.Sentence.StartsWith("The standard moved"));
    }

    [Fact]
    public void GradedAgainUnderTheSameChecks_NoVerdictOfAStagedExamIsNew()
    {
        // Issue #13: a stage's earlier verdicts were looked up under the wrong key, so a second grade called every one of them new.
        using var repo = Made();
        var exam = repo.LoadExam("axes-answers");
        var current = Bank.Select(repo.Root, exam).Current;
        var before = Grade.Before(repo.Root, current);
        var lines = Grade.ByCheck(Grade.Attempts(repo.Root, exam, current, TextWriter.Null), before).ToList();
        Assert.NotEmpty(lines);
        Assert.All(lines, line => Assert.DoesNotContain("new", line));
        Assert.Contains(lines, line => line.Contains("graded 4 of 4"));

        // A check added since is new where it now decides, and only that one.
        repo.EditJson("axes-answers/exam.json", e => e["grading"]!["checks"]!["tidy"] = JsonNode.Parse("""{ "max_tool_calls": 3 }"""));
        exam = repo.LoadExam("axes-answers");
        current = Bank.Select(repo.Root, exam).Current;
        before = Grade.Before(repo.Root, current);
        lines = Grade.ByCheck(Grade.Attempts(repo.Root, exam, current, TextWriter.Null), before).ToList();
        Assert.Contains("4 new", Assert.Single(lines, line => line.TrimStart().StartsWith("tidy ")));
        Assert.All(lines.Where(line => !line.TrimStart().StartsWith("tidy ")), line => Assert.DoesNotContain("new", line));
    }

    [Fact]
    public void ACondition_NamesOnlyWhatTheExamDeclares()
    {
        using var repo = new TestRepo();
        repo.CopyExam("axes-answers");
        void When(string text) => repo.EditJson("axes-answers/exam.json", e => e["grading"]!["checks"]!["cites-note"]!["when"] = text);
        When("configuration != gone");
        Assert.Contains(repo.Problems("axes-answers"), p => p.Field == "grading.checks.cites-note.when" && p.Message.Contains("'gone' is not a configuration of this exam"));
        When("scenario = nowhere");
        Assert.Contains(repo.Problems("axes-answers"), p => p.Field == "grading.checks.cites-note.when" && p.Message.Contains("'nowhere' is not a scenario of this exam; declared: billing, returns"));
        // What was a condition on an axis's value is refused with what it becomes.
        When("colour = red");
        Assert.Contains(repo.Problems("axes-answers"), p => p.Field == "grading.checks.cites-note.when" && p.Message.Contains("'colour' is not something a check's when can name"));
        When("configuration >= 2");
        Assert.Contains(repo.Problems("axes-answers"), p => p.Message.Contains("only = and !="));
        When("configuration = rewritten and scenario != returns");
        Assert.Empty(repo.Problems("axes-answers"));
    }

    /// <summary>The report reads the grade under the standard as it is now, never checks.json (plans/team-viewer.md, part 2): a root may hold no checks.json at all, and one left by a grade under other checks says nothing.</summary>
    [Fact]
    public void TheReport_ReadsTheGradeUnderTheCurrentStandard_NotChecksJson()
    {
        using var repo = Made();
        var exam = repo.LoadExam("axes-answers");
        var before = Results.Collect(repo.Root, exam, Bank.Select(repo.Root, exam).Current);
        Assert.All(before, r => Assert.NotNull(r.Checks));

        foreach (var a in Bank.Select(repo.Root, exam).Current) File.Delete(Path.Combine(a.Dir(repo.Root), Layout.ChecksFile));
        var after = Results.Collect(repo.Root, exam, Bank.Select(repo.Root, exam).Current);
        Assert.Equal(before.Select(r => (r.Id, r.Pass, string.Join(",", r.Checks!.OrderBy(k => k.Key).Select(k => $"{k.Key}={k.Value}")))),
            after.Select(r => (r.Id, r.Pass, string.Join(",", r.Checks!.OrderBy(k => k.Key).Select(k => $"{k.Key}={k.Value}")))));

        // Under changed checks checks.json still holds the earlier verdicts; the rows read none of them.
        Grade_(repo);
        repo.EditJson("axes-answers/exam.json", e => e["grading"]!["checks"]!["tidy"] = JsonNode.Parse("""{ "max_tool_calls": 3 }"""));
        exam = repo.LoadExam("axes-answers");
        Assert.All(Results.Collect(repo.Root, exam, Bank.Select(repo.Root, exam).Current), r => Assert.Null(r.Checks));
    }
}
