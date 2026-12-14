using System.Text.Json.Nodes;
using Auspex;

namespace Auspex.Tests;

/// <summary>
/// A try's address is a configuration, a scenario and a number (plans/whole-configurations-build-5.md): what a run of
/// an exam with scenarios writes, how it is read back, and how tries made before scenarios are read.
/// </summary>
public class ScenariosTests
{
    /// <summary>The run tests' smoke with two configurations (shipped, rewritten) and its two stages in two scenarios: read in `here`, write in `there`.</summary>
    static TestRepo Two() => ConfigurationRunTests.Smoke(e =>
    {
        var stages = e["stages"]!.AsArray().Select(s => s!.DeepClone()).ToList();
        e.Remove("stages");
        e.Remove("fixture");
        e["scenarios"] = new JsonObject
        {
            ["here"] = new JsonObject { ["fixture"] = "note", ["about"] = "where the README is read", ["stages"] = new JsonArray(stages[0]) },
            ["there"] = new JsonObject { ["fixture"] = "note", ["stages"] = new JsonArray(stages[1]) },
        };
        foreach (var name in new[] { "shipped-terse", "rewritten-terse" }) e["configurations"]!.AsObject().Remove(name);
        // What each was under axes, so a try filed under that key is read as its own.
        e["configurations"]!["shipped"]!["was"] = new JsonArray("docs=shipped,tone=plain,assistant=mock");
        e["configurations"]!["rewritten"]!["was"] = new JsonArray("docs=rewritten,tone=plain,assistant=mock");
        e["hooks"] = JsonNode.Parse("""{ "try": { "setup": "hooks/said.sh" } }""");
    });

    static (TestRepo Repo, JsonObject Entry, List<JsonObject> Manifests) Made()
    {
        var repo = Two();
        repo.Write("smoke/hooks/said.sh", "#!/bin/sh\necho \"$AUSPEX_CONFIGURATION in $AUSPEX_SCENARIO; axis ${AUSPEX_AXIS_SCENARIO:-${AUSPEX_AXIS_DOCS:-none}}\" > \"$AUSPEX_WORK/said.txt\"\n");
        File.SetUnixFileMode(Path.Combine(repo.Root, "exams", "smoke", "hooks", "said.sh"), (UnixFileMode)493);
        ConfigurationRunTests.Run(repo);
        var entry = JsonNode.Parse(File.ReadAllText(Directory.GetFiles(Path.Combine(repo.Root, "log"), "entry.json", SearchOption.AllDirectories).Single()))!.AsObject();
        var manifests = Directory.GetFiles(Path.Combine(repo.Root, "bank"), "manifest.json", SearchOption.AllDirectories).Select(f => JsonNode.Parse(File.ReadAllText(f))!.AsObject()).ToList();
        return (repo, entry, manifests);
    }

    [Fact]
    public void ARun_WritesEachTrysConfigurationAndItsScenarioApart_AndReadsThemBack()
    {
        var (repo, entry, manifests) = Made();
        using var _ = repo;

        // The files: a configuration by its name, the scenario beside it.
        Assert.Equal(4, entry["attempts"]!.AsArray().Count);
        Assert.All(entry["attempts"]!.AsArray(), a =>
        {
            Assert.Matches("^(shipped|rewritten)$", a!["configuration"]!.GetValue<string>());
            Assert.Contains(a["scenario"]!.GetValue<string>(), new[] { "here", "there" });
            Assert.Equal(1, a["try_number"]!.GetValue<int>());
        });
        Assert.All(entry["configurations"]!.AsArray(), c => { Assert.DoesNotContain("scenario", c!["id"]!.GetValue<string>()); Assert.NotNull(c["scenario"]); Assert.False(c["def"]!.AsObject().ContainsKey("scenario")); });
        Assert.Equal(4, manifests.Count);
        Assert.All(manifests, m =>
        {
            Assert.DoesNotContain("scenario", m["configuration"]!["id"]!.GetValue<string>());
            Assert.Equal(m["stage"]!["id"]!.GetValue<string>() == "read" ? "here" : "there", m["scenario"]!.GetValue<string>());
            Assert.Null(m["values"]);
        });

        // Read back: each try is its configuration in its scenario, current, and nothing is left to make.
        var exam = repo.LoadExam("smoke");
        var selection = Bank.Select(repo.Root, exam);
        Assert.Empty(selection.Stale);
        Assert.Equal(exam.Assistants.Select(a => a.Id).Order(), selection.Current.Select(a => a.Configuration).Order());
        Assert.Contains("nothing to make", ConfigurationRunTests.Run(repo));

        // A hook is told the two apart, and nothing as an axis.
        var said = Directory.GetFiles(repo.Root, "said.txt", SearchOption.AllDirectories).Select(f => File.ReadAllText(f).Trim()).Distinct().Order().ToList();
        Assert.Equal(["rewritten in here; axis none", "rewritten in there; axis none", "shipped in here; axis none", "shipped in there; axis none"], said);
    }

    /// <summary>Rewrite every log entry and manifest of the bank as an earlier version wrote them: each configuration under the key `was` lists, the scenario beside it or, before scenarios, a value of an axis named `place`.</summary>
    static void AsWrittenThen(TestRepo repo, bool beforeScenarios)
    {
        string Key(string name) => $"docs={name},tone=plain,assistant=mock";
        foreach (var file in Directory.GetFiles(repo.Root, "*.json", SearchOption.AllDirectories).Where(f => Path.GetFileName(f) is "entry.json" or "manifest.json"))
        {
            var node = JsonNode.Parse(File.ReadAllText(file))!.AsObject();
            void Then(JsonObject holder, string key)
            {
                var scenario = holder["scenario"]!.GetValue<string>();
                var name = holder[key] is JsonObject r ? r["id"]!.GetValue<string>() : holder[key]!.GetValue<string>();
                var then = beforeScenarios ? $"place={scenario},{Key(name)}" : Key(name);
                if (beforeScenarios) holder.Remove("scenario");
                if (holder[key] is JsonObject o) o["id"] = then; else holder[key] = then;
            }
            if (Path.GetFileName(file) == "manifest.json") Then(node, "configuration");
            else
            {
                foreach (var a in node["attempts"]!.AsArray()) Then(a!.AsObject(), "configuration");
                foreach (var c in node["configurations"]!.AsArray()) Then(c!.AsObject(), "id");
            }
            File.WriteAllText(file, node.ToJsonString());
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TriesMadeUnderAxes_AreReadAsTheConfigurationThatListsTheirKey_InTheirScenario(bool beforeScenarios)
    {
        var (repo, _, _) = Made();
        using var __ = repo;
        AsWrittenThen(repo, beforeScenarios);

        var exam = repo.LoadExam("smoke");
        var selection = Bank.Select(repo.Root, exam);
        Assert.Empty(selection.Stale);
        Assert.Equal(exam.Assistants.Select(a => a.Id).Order(), selection.Current.Select(a => a.Configuration).Order());
        Assert.Contains("nothing to make", ConfigurationRunTests.Run(repo));

        // A key no configuration lists is left as it was, and nothing declared now answers to it.
        repo.EditJson("smoke/exam.json", e => e["configurations"]!["rewritten"]!.AsObject().Remove("was"));
        var stale = Bank.Select(repo.Root, repo.LoadExam("smoke")).Stale;
        Assert.Equal(2, stale.Count);
        Assert.All(stale, s => Assert.Contains("docs=rewritten,tone=plain,assistant=mock", s.Why));
        Assert.All(stale, s => Assert.Contains("is not declared now", s.Why));
    }

    [Fact]
    public void Run_MakesAConfigurationInEveryScenario_UnlessOneIsNamed()
    {
        using var repo = Two();
        repo.EditJson("smoke/exam.json", e => e.Remove("hooks"));
        List<string> Made() => Bank.Select(repo.Root, repo.LoadExam("smoke")).Current.Select(a => a.Label).Order().ToList();

        // One scenario, one configuration: one try.
        var log = ConfigurationRunTests.Run(repo, configuration: "shipped", scenario: "there");
        Assert.Equal(["shipped@there/1/write"], Made());
        Assert.Contains("shipped@there/1  whole", log);

        // The configuration by name is run wherever it has not been; one found by a label, in every scenario too.
        ConfigurationRunTests.Run(repo, configuration: "shipped");
        Assert.Equal(["shipped@here/1/read", "shipped@there/1/write"], Made());
        ConfigurationRunTests.Run(repo, ["docs=rewritten"]);
        Assert.Equal(4, Made().Count);
        Assert.Contains("nothing to make", ConfigurationRunTests.Run(repo));

        // A scenario that is not the exam's is said.
        Assert.Contains("has no such scenario (here, there)", Assert.Throws<AuspexException>(() => ConfigurationRunTests.Run(repo, scenario: "nowhere")).Message);

        // As a person reads it: the configuration, then where.
        var exam = repo.LoadExam("smoke");
        Assert.Equal("shipped in here", exam.Configurations.Of(Scenarios.Unit("shipped", "here"))!.Said);
        Assert.Equal(("shipped", "here"), (exam.Configurations.Of("scenario=here,shipped")!.Name, exam.Configurations.Of("scenario=here,shipped")!.Scenario));
    }

    [Fact]
    public void TheReport_NamesAConfigurationAndItsScenarioApart_AndComparesInEachScenario()
    {
        using var repo = Two();
        repo.EditJson("smoke/exam.json", e => e.Remove("hooks"));
        ConfigurationRunTests.Run(repo);
        var exam = repo.LoadExam("smoke");
        var current = Bank.Select(repo.Root, exam).Current;
        Grade.Attempts(repo.Root, exam, current, TextWriter.Null);
        var rows = Results.Collect(repo.Root, exam, current);
        var stats = Configurations.Compute(repo.Root, exam, current, Bank.Of(repo.Root, exam), rows, null);

        // As computed, a row is a configuration in a scenario; the one comparison is rewritten against what it was made from, in each scenario, read across them.
        Assert.Equal(4, stats.Configurations.Count);
        Assert.Equal(["here", "there"], stats.Scenarios.Select(x => x.Id));
        var docs = Assert.Single(stats.Comparisons);
        Assert.Equal(("rewritten", "shipped"), (docs.Configuration, docs.Against));
        Assert.Equal(["here", "there"], docs.Cells.Select(c => c.Scenario));
        Assert.Contains("over 2 of 2 scenarios", docs.Sentence);
        // A configuration by name is its rows in every scenario, summed.
        Assert.Equal(["shipped", "rewritten"], stats.Totals!.Select(t => t.Name));
        Assert.All(stats.Totals!, t => Assert.Equal(2 * exam.Tries, t.Tries));
        // The tests are the fixed four, read across the scenarios: checks held, tool calls and tokens here, where no quality check is asked. A check is counts.
        Assert.Equal(new[] { docs.Pooled!.Held, docs.Pooled.Quality, docs.Pooled.ToolCalls, docs.Pooled.Tokens }.Count(m => m is not null), docs.ConfirmedDifferences!.Of);
        Assert.All(docs.Cells, c => Assert.NotEmpty(c.ByCheck!));

        // As written: the configuration's name, the scenario beside it, and the unit's one string nowhere.
        var file = JsonNode.Parse(Scenarios.Json(stats, Exam.JsonOptions))!;
        Assert.DoesNotContain("scenario=", file.ToJsonString());
        Assert.All(file["configurations"]!.AsArray(), c =>
        {
            Assert.Matches("^(shipped|rewritten)$", c!["key"]!.GetValue<string>());
            Assert.Equal(c["key"]!.GetValue<string>(), c["name"]!.GetValue<string>());
            Assert.Contains(c["scenario"]!.GetValue<string>(), new[] { "here", "there" });
        });
        Assert.Equal(["here", "there"], file["comparisons"]![0]!["cells"]!.AsArray().Select(c => c!["scenario"]!.GetValue<string>()));
        Assert.All(file["comparisons"]![0]!["cells"]!.AsArray(), c => Assert.Equal(("rewritten", "shipped"), (c!["key"]!.GetValue<string>(), c["other_key"]!.GetValue<string>())));

        // results.jsonl the same, and read back as it was.
        var results = Path.Combine(repo.Root, "results.jsonl");
        Results.Write(results, rows);
        Assert.All(File.ReadAllLines(results), l => { Assert.DoesNotContain("scenario=", l); Assert.NotNull(JsonNode.Parse(l)!["scenario"]); });
        Assert.Equal(rows.Select(r => r.Configuration), Results.Read(results).Select(r => r.Configuration));

        // An answer: one configuration against another is asked in every scenario, or in the one named.
        var answer = JsonNode.Parse(Scenarios.Json(Answers.Compare(repo.Root, exam, "rewritten", null, null, null), Verbs.AnswerJson))!;
        Assert.Equal(("answer/6", "rewritten", "shipped"), (answer["schema"]!.GetValue<string>(), answer["configuration"]!.GetValue<string>(), answer["against"]!.GetValue<string>()));
        Assert.Equal(["here", "there"], answer["cells"]!.AsArray().Select(c => c!["scenario"]!.GetValue<string>()));
        Assert.Equal([["read"], ["write"]], answer["cells"]!.AsArray().Select(c => c!["stages"]!.AsArray().Select(x => x!.GetValue<string>()).ToList()));
        Assert.DoesNotMatch("scenario%3D|scenario=[^\"&]*,", answer.ToJsonString());
        var one = Answers.Compare(repo.Root, exam, "rewritten", "shipped", "there", null);
        Assert.Equal("there", Assert.Single(one.Cells).Scenario);
        Assert.Equal("there", one.Scenario);
    }

    [Fact]
    public void AKey_IsSplitIntoItsConfigurationAndItsScenario_AndJoinedAgain()
    {
        Assert.Equal(("qwen", "fetchcli"), Scenarios.Split("scenario=fetchcli,qwen"));
        Assert.Equal(("qwen", (string?)null), Scenarios.Split("qwen"));
        Assert.Equal("scenario=fetchcli,qwen", Scenarios.Unit("qwen", "fetchcli"));
        Assert.Equal("qwen", Scenarios.Unit("qwen", null));
        Assert.Equal("qwen@fetchcli", Scenarios.FileName("scenario=fetchcli,qwen"));
    }
}
