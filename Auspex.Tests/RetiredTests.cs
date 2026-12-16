using System.Text.Json.Nodes;
using Auspex;

namespace Auspex.Tests;

/// <summary>
/// A named configuration retired (the user, 2026-11-27): recorded with its reason in exams/&lt;exam&gt;/retired.json,
/// given no new tries by `run`, and brought back with nothing lost.
/// </summary>
public class RetiredTests
{
    const string Id = "axes-answers";

    static TestRepo Repo()
    {
        var repo = new TestRepo();
        repo.CopyExam(Id);
        return repo;
    }

    static string File(TestRepo repo) => Path.Combine(repo.Root, "exams", Id, "retired.json");

    static List<string?> Asked(TestRepo repo, string? name = null)
    {
        var exam = repo.LoadExam(Id);
        var keys = Verbs.ForRun(exam, name is null ? null : [name]);
        return keys.Select(k => (string?)Scenarios.Split(k).Configuration).Distinct().ToList();
    }

    [Fact]
    public void RetiringRecordsTheReasonAndRunLeavesItOut()
    {
        using var repo = Repo();
        Assert.Contains("terse-two", Asked(repo));

        Assert.Equal(0, Verbs.Retire(repo.Root, Id, "terse-two", "the rewrite was dropped", false));

        var mark = JsonNode.Parse(System.IO.File.ReadAllText(File(repo)))!["configurations"]!["terse-two"]!;
        Assert.Equal("retired/1", (string)JsonNode.Parse(System.IO.File.ReadAllText(File(repo)))!["schema"]!);
        Assert.Equal("the rewrite was dropped", (string)mark["reason"]!);
        Assert.Matches(@"^\d{4}-\d{2}-\d{2}$", (string)mark["since"]!);
        Assert.DoesNotContain("terse-two", Asked(repo));
        Assert.Contains("long", Asked(repo));
        var refused = Assert.Throws<AuspexException>(() => Asked(repo, "terse-two"));
        Assert.Contains("is retired", refused.Message);
        Assert.Contains("--bring-back", refused.Message);
    }

    [Fact]
    public void ARetiredConfigurationIsStillNamedAndItsHashesAreUnmoved()
    {
        using var repo = Repo();
        var before = repo.LoadExam(Id);
        Verbs.Retire(repo.Root, Id, "terse-two", "dropped", false);
        var after = repo.LoadExam(Id);

        Assert.Equal(before.Hash, after.Hash);
        Assert.Equal(before.Configurations.Wholes["terse-two"].Hash, after.Configurations.Wholes["terse-two"].Hash);
    }

    [Fact]
    public void CoverageSaysWhichConfigurationsAreRetired_AndStillCountsThem()
    {
        using var repo = Repo();
        Verbs.Retire(repo.Root, Id, "terse-two", "the rewrite was dropped", false);

        var coverage = Answers.Coverage(repo.Root, repo.LoadExam(Id), DateTime.UtcNow);

        Assert.Equal(new RetiredMark("the rewrite was dropped", DateTime.UtcNow.ToString("yyyy-MM-dd")), coverage.Configurations.First(c => c.Configuration.EndsWith(",terse-two")).Retired);
        Assert.Null(coverage.Configurations.First(c => c.Configuration.EndsWith(",long")).Retired);
        Assert.Contains("retired on a configuration", coverage.Methods);
    }

    [Fact]
    public void BroughtBackItRunsAgainAndAnExamWithNothingRetiredHasNoFile()
    {
        using var repo = Repo();
        Verbs.Retire(repo.Root, Id, "terse-two", "dropped", false);

        Assert.Equal(0, Verbs.Retire(repo.Root, Id, "terse-two", null, true));

        Assert.Contains("terse-two", Asked(repo));
        Assert.False(System.IO.File.Exists(File(repo)));
        Assert.Contains("is not retired", Assert.Throws<AuspexException>(() => Verbs.Retire(repo.Root, Id, "terse-two", null, true)).Message);
    }

    [Fact]
    public void TheJsonAnswerSaysWhatWasDoneAndWhatIsRetiredNow()
    {
        using var repo = Repo();
        repo.Write($"{Id}/retired.json", """{ "schema": "retired/1", "configurations": { "gone": { "reason": "renamed away", "since": "2026-01-02" } } }""");

        var retired = Verbs.Retiring(repo.Root, Id, "terse-two", "dropped", false).Answer;
        Assert.Equal(("retire/1", Id, $"exams/{Id}/retired.json", "retired", "terse-two"), (retired.Schema, retired.Exam, retired.File, retired.Did, retired.Configuration));
        Assert.Null(retired.Was);
        Assert.Equal(["gone", "terse-two"], retired.Retired.Keys);
        Assert.False(retired.Retired["gone"].Named);
        Assert.True(retired.Retired["terse-two"].Named);

        var again = Verbs.Retiring(repo.Root, Id, "terse-two", "dropped for good", false).Answer;
        Assert.Equal(("reason_replaced", "dropped"), (again.Did, again.Was!.Reason));

        var back = Verbs.Retiring(repo.Root, Id, "terse-two", null, true).Answer;
        Assert.Equal(("brought_back", "dropped for good"), (back.Did, back.Was!.Reason));
        Assert.Equal(["gone"], back.Retired.Keys);

        var listed = Verbs.Retiring(repo.Root, Id, null, null, false).Answer;
        Assert.Equal(("listed", null), (listed.Did, listed.Configuration));

        var json = System.Text.Json.JsonSerializer.SerializeToNode(listed, Exam.JsonOptions)!;
        Assert.Equal("retire/1", (string)json["schema"]!);
        Assert.Equal("renamed away", (string)json["retired"]!["gone"]!["reason"]!);
        Assert.False((bool)json["retired"]!["gone"]!["named"]!);
    }

    [Fact]
    public void RetiredAgainTheReasonIsReplacedAndTheDateKept()
    {
        using var repo = Repo();
        repo.Write($"{Id}/retired.json", """{ "schema": "retired/1", "configurations": { "terse-two": { "reason": "first", "since": "2026-01-02" } } }""");

        Verbs.Retire(repo.Root, Id, "terse-two", "second", false);

        var mark = Retired.Load(repo.LoadExam(Id))["terse-two"];
        Assert.Equal(("second", "2026-01-02"), (mark.Reason, mark.Since));
    }

    [Fact]
    public void WhatCannotBeRetiredIsRefusedWithWhatToDo()
    {
        using var repo = Repo();
        Assert.Contains("--reason", Assert.Throws<AuspexException>(() => Verbs.Retire(repo.Root, Id, "terse-two", null, false)).Message);
        Assert.Contains("has no configuration 'nope'", Assert.Throws<AuspexException>(() => Verbs.Retire(repo.Root, Id, "nope", "no", false)).Message);
        Assert.False(System.IO.File.Exists(File(repo)));
    }

    [Fact]
    public void TheBaseline_IsNeverRetired_AndWhatOthersWereMadeFromGoesFreely()
    {
        using var repo = Repo();
        // Every other configuration is compared with shipped, the exam's baseline, so it goes on getting tries. --anyway passes nothing.
        var refused = Assert.Throws<AuspexException>(() => Verbs.Retire(repo.Root, Id, "shipped", "dropped", false)).Message;
        Assert.Contains("shipped is the baseline", refused);
        Assert.Contains("\"baseline\" in exam.json", refused);
        Assert.Throws<AuspexException>(() => Verbs.Retire(repo.Root, Id, "shipped", "dropped", false, anyway: true));
        Assert.False(System.IO.File.Exists(File(repo)));

        // rewritten-long was made from rewritten, which is only how it is written: rewritten goes with no flag.
        Assert.Equal(0, Verbs.Retire(repo.Root, Id, "rewritten", "dropped", false));

        // With another named as the baseline, shipped goes too.
        repo.EditJson($"{Id}/exam.json", exam => exam["baseline"] = "long");
        Assert.Equal(0, Verbs.Retire(repo.Root, Id, "shipped", "dropped", false));
        Assert.Contains("shipped", Retired.Load(repo.LoadExam(Id)).Keys);
    }

    [Fact]
    public void ARetiredConfiguration_CannotBeTheBaseline()
    {
        using var repo = Repo();
        Verbs.Retire(repo.Root, Id, "long", "dropped", false);
        repo.EditJson($"{Id}/exam.json", exam => exam["baseline"] = "long");
        Assert.Contains(repo.Problems(Id), p => p.Field == "baseline" && p.Message.Contains("is retired") && p.Message.Contains("--bring-back"));

        repo.EditJson($"{Id}/exam.json", exam => exam["baseline"] = "nobody");
        Assert.Contains(repo.Problems(Id), p => p.Field == "baseline" && p.Message.Contains("'nobody' is not a configuration of this exam"));
    }

    [Fact]
    public void WithEveryNamedConfigurationRetiredRunSaysSo()
    {
        using var repo = Repo();
        // An exam with no baseline: the baseline is never retired.
        repo.EditJson($"{Id}/exam.json", e => e.Remove("baseline"));
        var exam = repo.LoadExam(Id);
        repo.Write($"{Id}/retired.json", "{\"schema\": \"retired/1\", \"configurations\": {" + string.Join(",", exam.Configurations.Names.Select(n => $"\"{n}\": {{ \"reason\": \"x\", \"since\": \"2026-01-02\" }}")) + "}}");

        Assert.Contains("is retired, so there is nothing to run", Assert.Throws<AuspexException>(() => Asked(repo)).Message);
    }
}
