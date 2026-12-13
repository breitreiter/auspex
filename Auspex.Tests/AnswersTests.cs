using Auspex;

namespace Auspex.Tests;

/// <summary>
/// What auspex answers when asked, on the scripted exam with known answers (Auspex.Tests/exams/axes-answers): the
/// rewritten guide is better in one scenario and worse in the other, and two configurations were never run.
/// </summary>
public class AnswersTests
{
    static readonly Lazy<TestRepo> Made = new(() =>
    {
        var repo = new TestRepo();
        repo.CopyExam("axes-answers");
        foreach (var name in new[] { "shipped", "rewritten", "terse-two" })
        {
            var exam = repo.LoadExam("axes-answers");
            Runner.Run(repo.Root, exam, Exam.LoadConfig(repo.Root, []), null, null, "test", TextWriter.Null, Verbs.ForRun(exam, name));
        }
        return repo;
    });

    static (TestRepo Repo, Exam Exam) Graded()
    {
        var repo = Made.Value;
        var exam = repo.LoadExam("axes-answers");
        Grade.Attempts(repo.Root, exam, Bank.Select(repo.Root, exam).Current, TextWriter.Null);
        return (repo, exam);
    }

    [Fact]
    public void AComparison_ThatPointsDifferentWays_IsReadAsOne_WithHowItsScenariosPoint()
    {
        var (repo, exam) = Graded();
        // The other defaults to what the first was made from.
        var answer = Answers.Compare(repo.Root, exam, "rewritten", null, null, null);

        // Better in billing and worse in returns, neither confirmed against the other: it does not reverse, and the verdict is the one reading across both.
        Assert.Equal(("answer/5", "rewritten", "shipped"), (answer.Schema, answer.Configuration, answer.Against));
        Assert.False(answer.Cells.Any(c => c.Held!.Confirmed) && answer.Cells.All(c => c.Held!.Confirmed));
        Assert.Equal((answer.ReadAsOne!.Held.Direction, answer.ReadAsOne.Held.Confirmed), (answer.Verdict, answer.Confirmed!.Value));
        Assert.Equal(new Pointing(1, 1, 0), answer.ReadAsOne.Held.Pointing);
        // Every measure confirmed apart from checks held is named with where, in the answer and in its sentence; each is one a cell confirmed.
        Assert.Equal(answer.Findings is { Count: > 0 }, answer.Sentence.Contains("Confirmed apart from that:"));
        foreach (var f in answer.Findings ?? [])
        {
            Assert.NotEmpty(f.In);
            Assert.All(f.In, place => Assert.True(Assert.Single(answer.Cells, c => c.Scenario == place) is var cell
                && (f.Role is null ? new[] { cell.ToolCalls, cell.Tokens, cell.Duration }.Any(m => m is { Confirmed: true }) : cell.ByCheck!.Single(k => k.Check == f.Measure).Measure.Confirmed)));
            Assert.Contains($"{f.Measure} {f.Assessment}", answer.Sentence);
        }
        Assert.Equal(answer.Cells.Where(c => c.State == "compared").Sum(c => c.ByCheck!.Count(k => k.Measure.Confirmed) + new[] { c.Held, c.ToolCalls, c.Tokens, c.Duration }.Count(m => m is { Confirmed: true })), answer.ConfirmedDifferences!.Confirmed);
        Assert.Null(answer.Scenario);
        Assert.Contains("over 2 of 2 scenarios (better in 1, worse in 1): read as one, ", answer.Sentence);
        Assert.Equal(["billing", "returns"], answer.Cells.Select(c => c.Scenario));
        Assert.Equal(["better", "worse"], answer.Cells.Select(c => c.Held!.Direction));
        Assert.Equal([["billing-question"], ["returns-question"]], answer.Cells.Select(c => c.Stages));
        // What the two say differently, from their definitions.
        Assert.Equal(["lays 2 trees of files against 1 tree of files"], answer.Differs);

        // Every number has its tries behind it, each with an address and its directory in the bank.
        var cell = answer.Cells[0];
        // Which check: counts per correctness check, each side, with the check's own sentence.
        Assert.Equal(["answers-question", "cites-note", "one-sentence", "says-when-unsure"], cell.Checks!.Select(k => k.Check));
        Assert.Equal(cell.Configuration.Tries.Sum(t => t.Held), cell.Checks!.Sum(k => k.Held));
        Assert.Equal("the answer is one sentence", cell.Checks![2].About);
        Assert.Equal((4, 4), (cell.Configuration.Tries.Count, cell.Against.Tries.Count));
        Assert.All(cell.Configuration.Tries, t => Assert.True(Directory.Exists(Path.Combine(repo.Root, t.Path))));
        Assert.All(cell.Configuration.Tries, t => Assert.Equal($"/axes-answers/try/{t.Id}", t.Address));
        // And its checks' answers by name where one is worth a look: every check that did not pass, with its stage, role and reason. Here none is an observation, so none that passed.
        Assert.All(answer.Cells.SelectMany(c => c.Configuration.Tries.Concat(c.Against.Tries)), t =>
        {
            Assert.Equal(t.Of - t.Held, t.Checks!.Count(k => k is { Role: Roles.Correctness, Result: Verdict.Fail }));
            Assert.All(t.Checks!, k => Assert.True(k.Result != Verdict.Pass && k.Stage.EndsWith("-question") && k.Reason is { Length: > 0 }));
        });
        Assert.Contains(answer.Cells.SelectMany(c => c.Configuration.Tries), t => t.Checks!.Count > 0);
        // A configuration is addressed by its name with the scenario beside it, never by the unit's key.
        Assert.Equal($"/axes-answers/configuration/{cell.Configuration.Name}?scenario={cell.Scenario}", cell.Configuration.Address);
        Assert.Equal(("rewritten", "from shipped; lays files over the checkout"), (cell.Configuration.Name, cell.Configuration.Says));
        Assert.Equal("nb on Mock mock; lays files over the checkout", cell.Against.Says);
        // Every scripted try makes one tool call: compared as the other measures are, and no different.
        Assert.Equal(("no_difference", 16), (cell.ToolCalls!.Direction, cell.ToolCalls.Pairings));
        Assert.All(cell.Configuration.Tries, t => Assert.Equal(1, t.ToolCalls));
        Assert.StartsWith("/axes-answers/compare?configuration=rewritten&against=shipped&as_of=", answer.Address);

        // Held to one scenario it is one cell, read alone, and says what its tries could have shown.
        var billing = Answers.Compare(repo.Root, exam, "rewritten", null, "billing", null);
        Assert.Equal(("better", "billing"), (billing.Verdict, billing.Scenario));
        Assert.Equal("billing", Assert.Single(billing.Cells).Scenario);
        Assert.NotNull(billing.Power);
        Assert.Contains("&scenario=billing&as_of=", billing.Address);
        Assert.Contains("rewritten against shipped, in billing:", billing.Sentence);
    }

    [Fact]
    public void AComparison_IsOfTwoConfigurationsByName_AndSaysInHowManyThingsTheyDiffer()
    {
        var (repo, exam) = Graded();
        // Asked against another outright: the two differ in the guide and in two parameters, and the answer does not say which made the difference.
        var two = Answers.Compare(repo.Root, exam, "terse-two", "rewritten", null, null);
        Assert.Equal(("terse-two", "rewritten"), (two.Configuration, two.Against));
        Assert.Equal(["EXAMPLES: two against not set", "TONE: terse against not set", "lays 1 tree of files against 2 trees of files"], two.Differs);
        Assert.Contains(two.Cautions, c => c.StartsWith("The two differ in 3 things"));
        Assert.All(two.Cells, c => Assert.Equal(("compared", "terse-two", "rewritten"), (c.State, c.Configuration.Name, c.Against.Name)));
        // The report holds its own comparisons beside this one, and the answer says how many.
        Assert.Equal(["rewritten against shipped", "terse-two against shipped"], two.OtherComparisons);

        // A scenario not run is not run: long has no tries, so there is nothing to compare, in either scenario.
        var none = Answers.Compare(repo.Root, exam, "long", null, null, null);
        Assert.Equal("nothing_to_compare", none.Verdict);
        Assert.Equal(["billing", "returns"], none.NotRun);
        Assert.Null(none.Power);
        Assert.Equal(["no long there"], Answers.Compare(repo.Root, exam, "shipped", "long", null, null).NotRun.Select(n => n[(n.IndexOf('(') + 1)..^1]).Distinct());

        // Refused where the question has no meaning.
        Assert.Contains("shipped is the baseline of exam 'axes-answers'", Assert.Throws<AuspexException>(() => Answers.Compare(repo.Root, exam, "shipped", null, null, null)).Message);
        Assert.Contains("against itself", Assert.Throws<AuspexException>(() => Answers.Compare(repo.Root, exam, "rewritten", "rewritten", null, null)).Message);
        Assert.Contains("not a configuration of exam 'axes-answers' (shipped, rewritten, terse-two, long, rewritten-long)", Assert.Throws<AuspexException>(() => Answers.Compare(repo.Root, exam, "prompt=rewritten", null, null, null)).Message);
    }

    [Fact]
    public void ALabel_SelectsConfigurations_EachComparedWithTheBaseline_AndNoNumberIsTakenAcross()
    {
        var (repo, exam) = Graded();
        // length=long is carried by long and by rewritten-long (its own); guide=shipped is inherited by terse-two and long.
        var labelled = Answers.CompareLabelled(repo.Root, exam, ["length=long"], null, null);
        Assert.Equal([("long", "shipped"), ("rewritten-long", "shipped")], labelled.Comparisons.Select(c => (c.Configuration, c.Against)));
        Assert.Empty(labelled.NotCompared);
        var shipped = Answers.CompareLabelled(repo.Root, exam, ["guide=shipped"], "returns", null);
        Assert.Equal(["terse-two", "long"], shipped.Comparisons.Select(c => c.Configuration));
        Assert.All(shipped.Comparisons, c => Assert.Equal("returns", c.Scenario));
        Assert.StartsWith("shipped: the exam's baseline", Assert.Single(shipped.NotCompared));
        Assert.Contains("no configuration of exam 'axes-answers' carries guide=none", Assert.Throws<AuspexException>(() => Answers.CompareLabelled(repo.Root, exam, ["guide=none"], null, null)).Message);

        // As it is written out: each answer whole, and nothing beside them but which label and what was not compared.
        var json = System.Text.Json.Nodes.JsonNode.Parse(Scenarios.Json(labelled, Verbs.AnswerJson))!.AsObject();
        Assert.Equal(["schema", "exam", "label", "comparisons", "not_compared"], json.Select(p => p.Key));
        Assert.DoesNotMatch("scenario%3D|scenario=[^\"&]*,", json.ToJsonString());
    }

    [Fact]
    public void AnAnswer_IsAsOfATime_AndSaysHowManyTriesCameAfter()
    {
        var (repo, exam) = Graded();
        var before = Answers.Compare(repo.Root, exam, "rewritten", null, null, Answers.ParseAsOf("2020-01-01"));
        Assert.Equal(("2020-01-01T23:59Z", "nothing_to_compare", 16), (before.AsOf, before.Verdict, before.TriesSince));
        Assert.All(before.Cells, c => Assert.Empty(c.Configuration.Tries));
        Assert.EndsWith("&as_of=2020-01-01T23%3A59Z", before.Address);
        Assert.Contains("expects a date", Assert.Throws<AuspexException>(() => Answers.ParseAsOf("yesterday")).Message);
    }

    [Fact]
    public void Coverage_ListsEveryConfigurationInEveryScenario_WithItsTries_AndCountsTheLabels()
    {
        var (repo, exam) = Graded();
        var coverage = Answers.Coverage(repo.Root, exam, null);

        // Written and never run is a row with no tries, in each scenario.
        Assert.Equal(10, coverage.Configurations.Count);
        Assert.Equal(["long", "rewritten-long"], coverage.Configurations.Where(c => c.Tries == 0).Select(c => Scenarios.Split(c.Configuration).Configuration).Distinct().Order());
        var terse = coverage.Configurations.Single(c => c.Configuration == Scenarios.Unit("terse-two", "returns"));
        Assert.Equal((4, 4, "shipped", "returns"), (terse.Tries, terse.Wanted, terse.From, terse.Scenario));
        Assert.Equal("from shipped; sets TONE, EXAMPLES", terse.Says);
        Assert.Equal(0, terse.DaysSinceLast);
        // A label is counted by the configurations carrying it, inherited ones too: a mistyped one would show as a value of one.
        Assert.Equal(new Dictionary<string, int> { ["rewritten"] = 2, ["shipped"] = 3 }, coverage.Labels["guide"]);
        Assert.Equal(new Dictionary<string, int> { ["long"] = 2, ["short"] = 3 }, coverage.Labels["length"]);
        Assert.Equal(new Dictionary<string, int> { ["terse"] = 1 }, coverage.Labels["tone"]);

        // As written: the configuration's name with its scenario beside it.
        var json = System.Text.Json.Nodes.JsonNode.Parse(Scenarios.Json(coverage, Verbs.AnswerJson))!;
        Assert.Equal(("answer/5", "terse-two", "returns"), (json["schema"]!.GetValue<string>(), json["configurations"]![7]!["configuration"]!.GetValue<string>(), json["configurations"]![7]!["scenario"]!.GetValue<string>()));
        Assert.DoesNotMatch("scenario%3D|scenario=[^\"&]*,", json.ToJsonString());
    }

    [Fact]
    public void AComparison_IsRefused_WhileATryInItIsNotGraded()
    {
        using var repo = new TestRepo();
        repo.CopyExam("axes-answers");
        repo.EditJson("axes-answers/exam.json", e => e["tries"] = 1);
        foreach (var name in new[] { "shipped", "rewritten" })
        {
            var exam = repo.LoadExam("axes-answers");
            Runner.Run(repo.Root, exam, Exam.LoadConfig(repo.Root, []), null, null, "test", TextWriter.Null, Verbs.ForRun(exam, name, scenario: "billing"));
        }
        var refused = Assert.Throws<AuspexException>(() => Answers.Compare(repo.Root, repo.LoadExam("axes-answers"), "rewritten", null, null, null));
        Assert.Contains("2 stages of the tries in this comparison are not yet graded under the checks as they are now", refused.Message);
        // Coverage reads no grade, so it answers.
        Assert.Equal(2, Answers.Coverage(repo.Root, repo.LoadExam("axes-answers"), null).Configurations.Count(c => c.Tries == 1));
    }
}
