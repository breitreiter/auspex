using Auspex;
using static Auspex.Tests.TestRepo;

namespace Auspex.Tests;

/// <summary>
/// `run --look` (slice 2 of project/plans/whole-configurations-build.md): one try of each configuration asked for, made
/// to be read. Nothing stops it; it is graded and read for friction, listed, and in no number, gap or comparison.
/// </summary>
public class LookTests
{
    static TestRepo Smoke(int tries = 2)
    {
        var repo = new TestRepo();
        repo.CopyExam("smoke");
        repo.EditJson("smoke/exam.json", e => e["tries"] = tries);
        return repo;
    }

    /// <summary>`auspex run --look`, as the verb does it, of one named configuration or of every one the exam names.</summary>
    static string? Look(TestRepo repo, string? name = null, List<string>? uncommitted = null)
    {
        var (exam, keys) = Verbs.ForRun(repo.Root, repo.LoadExam("smoke"), null, null, name);
        return Runner.Run(repo.Root, exam, Exam.LoadConfig(repo.Root, []), null, null, "test", TextWriter.Null, keys, uncommitted, look: true);
    }

    [Fact]
    public void ALook_MakesOneTryOfEachConfiguration_WhateverTheExamWants_AndFillsNoGap()
    {
        using var repo = Smoke(tries: 2);
        var id = Look(repo, uncommitted: ["exams/smoke/exam.json"]);
        var entry = Runner.LoadEntry(repo.Root, id!);
        Assert.True(entry.Look);
        Assert.Equal(new HashSet<(string, int)> { (A, 1), (B, 1) }, entry.Attempts.Select(a => (a.Configuration, a.TryNumber)).ToHashSet());

        var exam = repo.LoadExam("smoke");
        var selection = Bank.Select(repo.Root, exam);
        Assert.Empty(selection.Current);
        Assert.Empty(selection.Stale);
        Assert.Equal(8, selection.Looks.Count);
        Assert.Empty(Bank.Of(repo.Root, exam));

        // A run after it still makes every try the exam wants, numbered after the look.
        repo.Run("smoke");
        var made = Bank.Select(repo.Root, repo.LoadExam("smoke")).Current;
        Assert.Equal([2, 3], made.Where(a => a.Configuration == A).Select(a => a.TryNumber).Distinct().Order());
    }

    [Fact]
    public void ALook_IsGraded_AndTheReportsNumbersAreTheSameWithAndWithoutIt()
    {
        using var repo = Smoke(tries: 1);
        repo.Run("smoke");
        var exam = repo.LoadExam("smoke");
        Assert.Equal(0, Verbs.Grade(repo.Root, "smoke"));
        string Numbers()
        {
            var current = Bank.Select(repo.Root, exam).Current;
            var (stats, _) = Configurations.Compute(repo.Root, exam, current, Bank.Of(repo.Root, exam), Results.Collect(repo.Root, exam, current), null);
            return System.Text.Json.JsonSerializer.Serialize(stats with { Looks = null }, Exam.JsonOptions);
        }
        var before = Numbers();

        Look(repo, "a");
        Assert.Equal(0, Verbs.Grade(repo.Root, "smoke"));
        var look = Bank.Select(repo.Root, exam).Looks;
        Assert.Equal(4, look.Count);
        Assert.All(look, a => Assert.True(Standard.Current(exam, exam.StageOf(a.Stage), a.Dir(repo.Root))));
        Assert.Equal(before, Numbers());

        var current = Bank.Select(repo.Root, exam).Current;
        var (stats, _) = Configurations.Compute(repo.Root, exam, current, Bank.Of(repo.Root, exam), Results.Collect(repo.Root, exam, current), null);
        Assert.Equal(1, stats.Looks!.Tries);
        Assert.Equal([A], stats.Looks.Configurations);
        Assert.Contains("1 look (`auspex run --look`) of", Configurations.Markdown(stats, new FrictionRollup("", "smoke", [], null)));
    }

    [Fact]
    public void AValueChangedAfterALook_DoesNotRefuseTheRun()
    {
        using var repo = Smoke(tries: 1);
        Look(repo, "b");
        File.AppendAllText(Path.Combine(repo.Root, "exams", "smoke", "values", "extra", "smoke", "README.md"), "\nchanged after the look\n");
        repo.Run("smoke");
        Assert.Equal(8, Bank.Select(repo.Root, repo.LoadExam("smoke")).Current.Count);
    }

    [Fact]
    public void Publish_LeavesALookOut_AndLooksTakesIt_Marked()
    {
        using var repo = Smoke(tries: 1);
        repo.OneConfiguration();
        repo.Run("smoke");
        Look(repo);
        var exam = repo.LoadExam("smoke");
        Verbs.Grade(repo.Root, "smoke");
        var machine = new PublishMachine("testbox", "/home/tester", repo.Root);

        var (without, _) = Publish.Make(repo.Root, exam, Path.Combine(repo.Root, "without"), null, machine);
        Assert.Equal((1, 0), (without.Tries, without.Looks));
        Assert.Empty(Bank.Select(Path.Combine(repo.Root, "without"), Exam.Load(Path.Combine(repo.Root, "without"), "smoke", [])!).Looks);

        var (with, lines) = Publish.Make(repo.Root, exam, Path.Combine(repo.Root, "with"), null, machine, withLooks: true);
        Assert.Equal((1, 1), (with.Tries, with.Looks));
        Assert.Contains(lines, l => l.StartsWith("and 1 look, marked as such"));
        var there = Bank.Select(Path.Combine(repo.Root, "with"), Exam.Load(Path.Combine(repo.Root, "with"), "smoke", [])!);
        Assert.Equal(4, there.Looks.Count);
        Assert.Equal(4, there.Current.Count);
    }
}
