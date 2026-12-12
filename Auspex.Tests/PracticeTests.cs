using Auspex;
using static Auspex.Tests.TestRepo;

namespace Auspex.Tests;

/// <summary>
/// `run --practice` (slice 2 of project/plans/whole-configurations-build.md): one try of each configuration asked for, made
/// to be read. Nothing stops it; it is graded and read for friction, listed, and in no number, gap or comparison.
/// </summary>
public class PracticeTests
{
    static TestRepo Smoke(int tries = 2)
    {
        var repo = new TestRepo();
        repo.CopyExam("smoke");
        repo.EditJson("smoke/exam.json", e => e["tries"] = tries);
        return repo;
    }

    /// <summary>`auspex run --practice`, as the verb does it, of one named configuration or of every one the exam names.</summary>
    static string? Practise(TestRepo repo, string? name = null, List<string>? uncommitted = null)
    {
        var exam = repo.LoadExam("smoke");
        var keys = Verbs.ForRun(exam, name);
        return Runner.Run(repo.Root, exam, Exam.LoadConfig(repo.Root, []), null, null, "test", TextWriter.Null, keys, uncommitted, practice: true);
    }

    // The field report of 2026-12-10, item 12: the first transcript showed what no check did, and nothing said to read it.
    [Fact]
    public void APracticeRun_PrintsWhatEachStageEndedWith_AndSaysToReadItFirst()
    {
        using var repo = Smoke(tries: 2);
        var id = Practise(repo, A);
        var said = new StringWriter();
        Verbs.ReadFirst(repo.Root, repo.LoadExam("smoke"), id!, said);
        var text = said.ToString();
        Assert.Contains($"{A}/1 plain: 0 tool calls, ended ok. Its last message:", text);
        Assert.Matches(@"Its last message:\r?\n    \S", text);
        Assert.Contains("  the whole stage: bank", text);
        Assert.Contains("Read a practice try before making the counted ones", text);
        Assert.DoesNotContain($"{B}/1", text);
    }

    [Fact]
    public void APracticeTry_MakesOneTryOfEachConfiguration_WhateverTheExamWants_AndFillsNoGap()
    {
        using var repo = Smoke(tries: 2);
        var id = Practise(repo, uncommitted: ["exams/smoke/exam.json"]);
        var entry = Runner.LoadEntry(repo.Root, id!);
        Assert.True(entry.Practice);
        Assert.Equal(new HashSet<(string, int)> { (A, 1), (B, 1) }, entry.Attempts.Select(a => (a.Configuration, a.TryNumber)).ToHashSet());

        var exam = repo.LoadExam("smoke");
        var selection = Bank.Select(repo.Root, exam);
        Assert.Empty(selection.Current);
        Assert.Empty(selection.Stale);
        Assert.Equal(8, selection.Practice.Count);
        Assert.Empty(Bank.Of(repo.Root, exam));

        // A run after it still makes every try the exam wants, numbered after the practice try.
        repo.Run("smoke");
        var made = Bank.Select(repo.Root, repo.LoadExam("smoke")).Current;
        Assert.Equal([2, 3], made.Where(a => a.Configuration == A).Select(a => a.TryNumber).Distinct().Order());
    }

    // Issue 24: `grade` looked the configuration up and ended on an unhandled exception.
    [Fact]
    public void APracticeTryOfAConfigurationTakenOut_IsOrphaned_AndGradeGoesOn()
    {
        using var repo = Smoke(tries: 1);
        Practise(repo, B);
        repo.EditJson("smoke/exam.json", e => e["configurations"]!.AsObject().Remove(B));
        var selection = Bank.Select(repo.Root, repo.LoadExam("smoke"));
        Assert.Empty(selection.Practice);
        Assert.Equal(4, selection.Orphaned.Count);
        Assert.Equal(0, Verbs.Grade(repo.Root, "smoke"));
    }

    [Fact]
    public void APracticeTry_IsGraded_AndTheReportsNumbersAreTheSameWithAndWithoutIt()
    {
        using var repo = Smoke(tries: 1);
        repo.Run("smoke");
        var exam = repo.LoadExam("smoke");
        Assert.Equal(0, Verbs.Grade(repo.Root, "smoke"));
        string Numbers()
        {
            var current = Bank.Select(repo.Root, exam).Current;
            var (stats, _) = Configurations.Compute(repo.Root, exam, current, Bank.Of(repo.Root, exam), Results.Collect(repo.Root, exam, current), null);
            return System.Text.Json.JsonSerializer.Serialize(stats with { Practice = null }, Exam.JsonOptions);
        }
        var before = Numbers();

        Practise(repo, "a");
        Assert.Equal(0, Verbs.Grade(repo.Root, "smoke"));
        var practice = Bank.Select(repo.Root, exam).Practice;
        Assert.Equal(4, practice.Count);
        Assert.All(practice, a => Assert.True(Standard.Current(exam, exam.StageOf(a.Stage), a.Dir(repo.Root))));
        Assert.Equal(before, Numbers());

        var current = Bank.Select(repo.Root, exam).Current;
        var (stats, _) = Configurations.Compute(repo.Root, exam, current, Bank.Of(repo.Root, exam), Results.Collect(repo.Root, exam, current), null);
        Assert.Equal(1, stats.Practice!.Tries);
        Assert.Equal([A], stats.Practice.Configurations);
        Assert.Contains("1 practice try (`auspex run --practice`) of", Configurations.Markdown(stats, new FrictionRollup("", "smoke", [], null)));
    }

    [Fact]
    public void AValueChangedAfterAPracticeTry_DoesNotRefuseTheRun()
    {
        using var repo = Smoke(tries: 1);
        Practise(repo, "b");
        File.AppendAllText(Path.Combine(repo.Root, "exams", "smoke", "values", "extra", "smoke", "README.md"), "\nchanged after the practice try\n");
        repo.Run("smoke");
        Assert.Equal(8, Bank.Select(repo.Root, repo.LoadExam("smoke")).Current.Count);
    }

    [Fact]
    public void Publish_LeavesAPracticeTryOut_AndPracticeTakesIt_Marked()
    {
        using var repo = Smoke(tries: 1);
        repo.OneConfiguration();
        repo.Run("smoke");
        Practise(repo);
        var exam = repo.LoadExam("smoke");
        Verbs.Grade(repo.Root, "smoke");
        var machine = new PublishMachine("testbox", "/home/tester", repo.Root);

        var (without, _) = Publish.Make(repo.Root, exam, Path.Combine(repo.Root, "without"), null, machine);
        Assert.Equal((1, 0), (without.Tries, without.Practice));
        Assert.Empty(Bank.Select(Path.Combine(repo.Root, "without"), Exam.Load(Path.Combine(repo.Root, "without"), "smoke", [])!).Practice);

        var (with, lines) = Publish.Make(repo.Root, exam, Path.Combine(repo.Root, "with"), null, machine, withPractice: true);
        Assert.Equal((1, 1), (with.Tries, with.Practice));
        Assert.Contains(lines, l => l.StartsWith("and 1 practice try, marked as such"));
        var there = Bank.Select(Path.Combine(repo.Root, "with"), Exam.Load(Path.Combine(repo.Root, "with"), "smoke", [])!);
        Assert.Equal(4, there.Practice.Count);
        Assert.Equal(4, there.Current.Count);
    }
}
