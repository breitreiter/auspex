using Auspex;

namespace Auspex.Tests;

/// <summary>
/// An exam's baseline (plans/whole-configurations-build-7.md): the one configuration every other is compared with by
/// default, named once on the exam. With none named nothing is compared by default, and `from` never stands in for it.
/// </summary>
public class BaselineTests
{
    const string Id = "axes-answers";
    const string Rewritten = """{ "configuration": "rewritten-long", "scenario": "billing", "written": "2026-11-24", "changes": [ { "metric": "held", "direction": "more" } ] }""";

    static TestRepo Repo(string? baseline)
    {
        var repo = new TestRepo();
        repo.CopyExam(Id);
        repo.EditJson($"{Id}/exam.json", e => { if (baseline is null) e.Remove("baseline"); else e["baseline"] = baseline; });
        return repo;
    }

    static (List<Prediction> Predictions, List<Problem> Problems) Predicted(TestRepo repo)
    {
        var problems = new List<Problem>();
        return (Predictions.Load(repo.Root, repo.LoadExam(Id), problems), problems);
    }

    [Fact]
    public void APrediction_IsAgainstTheBaseline_UnlessItNamesAnother()
    {
        // rewritten-long was made from rewritten, which is how it is written and not what it is compared with.
        using var repo = Repo("shipped");
        repo.Write($"{Id}/predictions/long.json", Rewritten);
        Assert.Equal("shipped", Assert.Single(Predicted(repo).Predictions).Against.Name);

        repo.Write($"{Id}/predictions/long.json", Rewritten.Replace("\"scenario\"", "\"against\": \"rewritten\", \"scenario\""));
        Assert.Equal("rewritten", Assert.Single(Predicted(repo).Predictions).Against.Name);
    }

    [Fact]
    public void WithNoBaseline_NothingIsComparedByDefault_AndFromDoesNotStandIn()
    {
        using var repo = Repo(null);
        var exam = repo.LoadExam(Id);
        Assert.Null(exam.Baseline);

        var refused = Assert.Throws<AuspexException>(() => Answers.Compare(repo.Root, exam, "rewritten", null, null, null)).Message;
        Assert.Contains("names no baseline", refused);
        Assert.Contains("\"baseline\" in exam.json", refused);

        var labelled = Answers.CompareLabelled(repo.Root, exam, ["length=long"], null, null);
        Assert.Empty(labelled.Comparisons);
        Assert.All(labelled.NotCompared, line => Assert.Contains("the exam names no baseline", line));

        repo.Write($"{Id}/predictions/long.json", Rewritten);
        Assert.Contains(Predicted(repo).Problems, p => p.Field == "against" && p.Message.Contains("names no baseline"));

        var (stats, _) = Configurations.Compute(repo.Root, exam, [], Bank.Of(repo.Root, exam), [], null);
        Assert.Null(stats.Baseline);
        Assert.Empty(stats.Comparisons);
    }

    [Fact]
    public void TheReport_NamesTheBaseline_AndComparesEveryOtherWithIt()
    {
        using var repo = Repo("rewritten");
        var exam = repo.LoadExam(Id);
        var (stats, _) = Configurations.Compute(repo.Root, exam, [], Bank.Of(repo.Root, exam), [], null);
        Assert.Equal("rewritten", stats.Baseline);
        Assert.Equal(["shipped", "terse-two", "long", "rewritten-long"], stats.Comparisons.Select(c => c.Configuration));
        Assert.All(stats.Comparisons, c => Assert.Equal("rewritten", c.Against));
    }
}
