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
    static TestRepo Two() => AxesRunTests.Smoke(e =>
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
        e["hooks"] = JsonNode.Parse("""{ "try": { "setup": "hooks/said.sh" } }""");
    });

    static (TestRepo Repo, JsonObject Entry, List<JsonObject> Manifests) Made()
    {
        var repo = Two();
        repo.Write("smoke/hooks/said.sh", "#!/bin/sh\necho \"$AUSPEX_CONFIGURATION in $AUSPEX_SCENARIO; axis ${AUSPEX_AXIS_SCENARIO:-none}\" > \"$AUSPEX_WORK/said.txt\"\n");
        File.SetUnixFileMode(Path.Combine(repo.Root, "exams", "smoke", "hooks", "said.sh"), (UnixFileMode)493);
        AxesRunTests.Run(repo);
        var entry = JsonNode.Parse(File.ReadAllText(Directory.GetFiles(Path.Combine(repo.Root, "log"), "entry.json", SearchOption.AllDirectories).Single()))!.AsObject();
        var manifests = Directory.GetFiles(Path.Combine(repo.Root, "bank"), "manifest.json", SearchOption.AllDirectories).Select(f => JsonNode.Parse(File.ReadAllText(f))!.AsObject()).ToList();
        return (repo, entry, manifests);
    }

    [Fact]
    public void ARun_WritesEachTrysConfigurationAndItsScenarioApart_AndReadsThemBack()
    {
        var (repo, entry, manifests) = Made();
        using var _ = repo;

        // The files: a configuration by its own key, the scenario beside it, and no scenario among the values.
        Assert.Equal(4, entry["attempts"]!.AsArray().Count);
        Assert.All(entry["attempts"]!.AsArray(), a =>
        {
            Assert.Matches("^docs=(shipped|rewritten),tone=plain,assistant=mock$", a!["configuration"]!.GetValue<string>());
            Assert.Contains(a["scenario"]!.GetValue<string>(), new[] { "here", "there" });
            Assert.Equal(1, a["try_number"]!.GetValue<int>());
        });
        Assert.All(entry["configurations"]!.AsArray(), c => { Assert.DoesNotContain("scenario", c!["id"]!.GetValue<string>()); Assert.NotNull(c["scenario"]); Assert.False(c["def"]!.AsObject().ContainsKey("scenario")); });
        Assert.Equal(4, manifests.Count);
        Assert.All(manifests, m =>
        {
            Assert.DoesNotContain("scenario", m["configuration"]!["id"]!.GetValue<string>());
            Assert.Equal(m["stage"]!["id"]!.GetValue<string>() == "read" ? "here" : "there", m["scenario"]!.GetValue<string>());
            Assert.False(m["values"]!.AsObject().ContainsKey("scenario"));
        });

        // Read back: each try is its configuration in its scenario, current, and nothing is left to make.
        var exam = repo.LoadExam("smoke");
        var selection = Bank.Select(repo.Root, exam);
        Assert.Empty(selection.Stale);
        Assert.Equal(exam.Assistants.Select(a => a.Id).Order(), selection.Current.Select(a => a.Configuration).Order());
        Assert.Contains("nothing to make", AxesRunTests.Run(repo));

        // A hook is told the two apart, and the scenario is no axis to it.
        var said = Directory.GetFiles(repo.Root, "said.txt", SearchOption.AllDirectories).Select(f => File.ReadAllText(f).Trim()).Distinct().Order().ToList();
        Assert.Equal(["docs=rewritten,tone=plain,assistant=mock in here; axis none", "docs=rewritten,tone=plain,assistant=mock in there; axis none",
            "docs=shipped,tone=plain,assistant=mock in here; axis none", "docs=shipped,tone=plain,assistant=mock in there; axis none"], said);
    }

    [Fact]
    public void TriesMadeBeforeScenarios_UnderAnAxisOfTheAuthorsName_AreReadAsTheirConfigurationInThatScenario()
    {
        var (repo, _, _) = Made();
        using var __ = repo;
        // The files as the version before wrote them: the scenario a value of an axis, `place`, first in the key.
        foreach (var file in Directory.GetFiles(repo.Root, "*.json", SearchOption.AllDirectories).Where(f => Path.GetFileName(f) is "entry.json" or "manifest.json"))
        {
            var node = JsonNode.Parse(File.ReadAllText(file))!.AsObject();
            void Then(JsonObject holder, string key)
            {
                var scenario = holder["scenario"]!.GetValue<string>();
                holder.Remove("scenario");
                if (holder[key] is JsonObject r) r["id"] = $"place={scenario},{r["id"]!.GetValue<string>()}";
                else holder[key] = $"place={scenario},{holder[key]!.GetValue<string>()}";
            }
            if (Path.GetFileName(file) == "manifest.json") Then(node, "configuration");
            else
            {
                foreach (var a in node["attempts"]!.AsArray()) Then(a!.AsObject(), "configuration");
                foreach (var c in node["configurations"]!.AsArray()) { c!["def"]!["place"] = new JsonObject { ["id"] = c["scenario"]!.GetValue<string>(), ["hash"] = "sha256:then" }; Then(c.AsObject(), "id"); }
            }
            File.WriteAllText(file, node.ToJsonString());
        }

        var exam = repo.LoadExam("smoke");
        var selection = Bank.Select(repo.Root, exam);
        Assert.Empty(selection.Stale);
        Assert.Equal(exam.Assistants.Select(a => a.Id).Order(), selection.Current.Select(a => a.Configuration).Order());
        Assert.Contains("nothing to make", AxesRunTests.Run(repo));

        // What does not line up by name is left as it was, and no configuration declared now answers to it.
        repo.EditJson("smoke/exam.json", e => { var s = e["scenarios"]!.AsObject(); var there = s["there"]!.DeepClone(); s.Remove("there"); s["elsewhere"] = there; });
        exam = repo.LoadExam("smoke");
        var stale = Bank.Select(repo.Root, exam).Stale;
        Assert.Equal(2, stale.Count);
        Assert.All(stale, s => Assert.Contains("place=there,", s.Why));
        Assert.All(stale, s => Assert.Contains("is not declared now", s.Why));
    }

    [Fact]
    public void Run_MakesAConfigurationInEveryScenario_UnlessOneIsNamed()
    {
        using var repo = Two();
        repo.EditJson("smoke/exam.json", e => e.Remove("hooks"));
        List<string> Made() => Bank.Select(repo.Root, repo.LoadExam("smoke")).Current.Select(a => a.Label).Order().ToList();

        // One scenario, one configuration: one try.
        var log = AxesRunTests.Run(repo, configuration: "shipped", scenario: "there");
        Assert.Equal(["docs=shipped,tone=plain,assistant=mock@there/1/write"], Made());
        Assert.Contains("docs=shipped,tone=plain,assistant=mock@there/1  whole", log);

        // The configuration by name is run wherever it has not been; a value alone, in every scenario too.
        AxesRunTests.Run(repo, configuration: "shipped");
        Assert.Equal(["docs=shipped,tone=plain,assistant=mock@here/1/read", "docs=shipped,tone=plain,assistant=mock@there/1/write"], Made());
        AxesRunTests.Run(repo, values: ["docs=rewritten"]);
        Assert.Equal(4, Made().Count);
        Assert.Contains("nothing to make", AxesRunTests.Run(repo));

        // A scenario is no axis, and one that is not the exam's is said.
        Assert.Contains("a scenario is no axis; say --scenario here", Assert.Throws<AuspexException>(() => AxesRunTests.Run(repo, values: ["scenario=here"])).Message);
        Assert.Contains("has no such scenario (here, there)", Assert.Throws<AuspexException>(() => AxesRunTests.Run(repo, scenario: "nowhere")).Message);

        // As a person reads it: the configuration, then where.
        var exam = repo.LoadExam("smoke");
        Assert.Equal("docs=shipped × tone=plain × assistant=mock in here", exam.Axes!.Of("scenario=here,docs=shipped,tone=plain,assistant=mock")!.Label);
        Assert.Equal("shipped in here", exam.Axes.Of("scenario=here,docs=shipped,tone=plain,assistant=mock")!.Said);
    }

    [Fact]
    public void TheReport_NamesAConfigurationAndItsScenarioApart_AndComparesInEachScenario()
    {
        using var repo = Two();
        repo.EditJson("smoke/exam.json", e => e.Remove("hooks"));
        AxesRunTests.Run(repo);
        var exam = repo.LoadExam("smoke");
        var current = Bank.Select(repo.Root, exam).Current;
        Grade.Attempts(repo.Root, exam, current, TextWriter.Null);
        var rows = Results.Collect(repo.Root, exam, current);
        var (stats, _) = Configurations.Compute(repo.Root, exam, current, Bank.Of(repo.Root, exam), rows, null);

        // As computed, a row is a configuration in a scenario; the one comparison is along docs, in each scenario, read across them.
        Assert.Equal(4, stats.Configurations.Count);
        Assert.Equal(["docs", "tone", "assistant"], stats.Axes.Select(a => a.Name));
        var docs = Assert.Single(stats.Comparisons);
        Assert.Equal(("docs", "rewritten", "shipped"), (docs.Axis, docs.Value, docs.Live));
        Assert.Equal(2, docs.Cells.Count);
        Assert.Contains("in here", docs.Sentence + string.Join(" ", docs.Cells.Select(c => exam.Axes!.Of(c.Key)!.Label)));

        // As written: the configuration's own key, the scenario beside it, and no scenario among values or what is held.
        var file = JsonNode.Parse(Scenarios.Json(stats, Exam.JsonOptions))!;
        Assert.DoesNotContain("scenario=", file.ToJsonString());
        Assert.All(file["configurations"]!.AsArray(), c =>
        {
            Assert.Matches("^docs=(shipped|rewritten),tone=plain,assistant=mock$", c!["key"]!.GetValue<string>());
            Assert.Contains(c["scenario"]!.GetValue<string>(), new[] { "here", "there" });
            Assert.False(c["values"]!.AsObject().ContainsKey("scenario"));
        });
        Assert.Equal(["here", "there"], file["comparisons"]![0]!["cells"]!.AsArray().Select(c => c!["scenario"]!.GetValue<string>()));
        Assert.All(file["comparisons"]![0]!["cells"]!.AsArray(), c => Assert.False(c!["holding"]!.AsObject().ContainsKey("scenario")));

        // results.jsonl the same, and read back as it was.
        var results = Path.Combine(repo.Root, "results.jsonl");
        Results.Write(results, rows);
        Assert.All(File.ReadAllLines(results), l => { Assert.DoesNotContain("scenario=", l); Assert.NotNull(JsonNode.Parse(l)!["scenario"]); });
        Assert.Equal(rows.Select(r => r.Configuration), Results.Read(results).Select(r => r.Configuration));

        // An answer: one configuration against another is asked in every scenario, or in the one named.
        var answer = JsonNode.Parse(Scenarios.Json(Answers.Compare(repo.Root, exam, exam.Axes!.Named.First(c => c.Name == "rewritten"), null, null, null), Verbs.AnswerJson))!;
        Assert.Equal(["here", "there"], answer["cells"]!.AsArray().Select(c => c!["scenario"]!.GetValue<string>()));
        Assert.DoesNotContain("scenario=", answer.ToJsonString());
    }

    [Fact]
    public void AKey_IsSplitIntoItsConfigurationAndItsScenario_AndJoinedAgain()
    {
        Assert.Equal(("assistant=qwen", "fetchcli"), Scenarios.Split("scenario=fetchcli,assistant=qwen"));
        Assert.Equal(("docs=a,assistant=qwen", (string?)null), Scenarios.Split("docs=a,assistant=qwen"));
        Assert.Equal("scenario=fetchcli,assistant=qwen", Scenarios.Unit("assistant=qwen", "fetchcli"));
        Assert.Equal("assistant=qwen", Scenarios.Unit("assistant=qwen", null));
        Assert.Equal("assistant=qwen@fetchcli", Scenarios.FileName("scenario=fetchcli,assistant=qwen"));
    }
}
