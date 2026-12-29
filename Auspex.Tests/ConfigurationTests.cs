using System.Text.Json.Nodes;
using Auspex;

namespace Auspex.Tests;

/// <summary>Configurations, whole, as declared (plans/whole-configurations-build-6.md): what loads, how a chain of `from` resolves, and what is refused and where.</summary>
public class ConfigurationTests
{
    /// <summary>smoke as three stages and four configurations: two Mock providers, each as shipped and with a README rewritten, the rewritten ones made from the shipped.</summary>
    static TestRepo Smoke(Action<JsonObject>? edit = null)
    {
        var repo = new TestRepo();
        repo.CopyExam("smoke");
        repo.Write("smoke/values/docs/as-shipped/README.md", "as shipped\n");
        repo.Write("smoke/values/docs/rewritten/README.md", "rewritten\n");
        repo.Write("smoke/program.nb", "provider {{provider}}\nharness {{harness}}\nrun {{prompt}}\n");
        repo.EditJson("smoke/exam.json", e =>
        {
            e.Remove("hooks");
            e["stages"] = JsonNode.Parse(TestRepo.ThreeStages);
            e["configurations"] = JsonNode.Parse("""
                {
                  "shipped":     { "provider": "Mock", "model": "mock", "files": { "path": "values/docs/as-shipped" }, "labels": { "docs": "as-shipped", "who": "a" } },
                  "shipped-b":   { "from": "shipped", "provider": "MockB", "note": "nb on the second Mock", "labels": { "who": "b" } },
                  "rewritten":   { "from": "shipped", "files": { "path": "values/docs/rewritten" }, "note": "the README rewritten", "labels": { "docs": "rewritten" } },
                  "rewritten-b": { "from": "rewritten", "provider": "MockB", "note": "nb on the second Mock", "labels": { "who": "b" } }
                }
                """);
            edit?.Invoke(e);
        });
        return repo;
    }

    static JsonObject Configuration(JsonObject exam, string name) => exam["configurations"]![name]!.AsObject();

    [Fact]
    public void AnExamCarriesTheConfigurationsItWrites_InTheOrderWritten_EachWithWhoDoesTheWork()
    {
        using var repo = Smoke();
        var exam = repo.LoadExam("smoke");
        var set = exam.Configurations;
        Assert.Equal(["shipped", "shipped-b", "rewritten", "rewritten-b"], set.Names);
        Assert.Equal(set.Names, set.Units.Select(c => c.Key));
        Assert.Equal("shipped", set.Of("shipped")!.Said);
        // A configuration is never made out of a key: what the exam does not write, it does not carry.
        Assert.Null(set.Of("docs=rewritten,assistant=b"));
        Assert.Null(set.Of("gone"));

        // Who does the work: nb, bare, on the provider it says or the one it was made from says.
        Assert.Equal(set.Names, exam.Assistants.Select(v => v.Id));
        Assert.All(exam.Assistants, v => Assert.True(v is { Runner: "nb", Harness: "nb", IsAgent: false, Model: "mock" }));
        Assert.Equal(["Mock", "MockB", "Mock", "MockB"], exam.Assistants.Select(v => v.Provider));
        Assert.Equal(set.Units.Select(c => c.Hash), exam.Assistants.Select(v => v.Hash));
    }

    [Fact]
    public void AChainOfFrom_Resolves_WhoFieldByField_SetNameByName_FilesInItsOrder_LabelsKeyByKey()
    {
        using var repo = Smoke(e =>
        {
            e["params"] = JsonNode.Parse("""{ "TONE": { "default": "plain" }, "EXAMPLES": { "default": "none" } }""");
            Configuration(e, "shipped")["set"] = JsonNode.Parse("""{ "TONE": "terse", "EXAMPLES": "two" }""");
            // null takes back what the one it was made from sets; another name is set over it.
            Configuration(e, "rewritten")["set"] = JsonNode.Parse("""{ "TONE": null, "EXAMPLES": "four" }""");
        });
        var set = repo.LoadExam("smoke").Configurations;
        var last = set.Wholes["rewritten-b"];
        Assert.Equal(["shipped", "rewritten", "rewritten-b"], last.Chain);
        Assert.Equal(("rewritten", "MockB", "mock"), (last.From, last.Who["provider"], last.Who["model"]));
        Assert.Equal(["EXAMPLES"], last.Set.Keys);
        Assert.Equal("four", last.Set["EXAMPLES"]!.ToString());
        Assert.Equal(["TONE", "EXAMPLES"], set.Wholes["shipped"].Set.Keys.OrderDescending());
        // The files of the chain, each laid by the configuration that says it, the later over the earlier.
        Assert.Equal([("shipped", "values/docs/as-shipped"), ("rewritten", "values/docs/rewritten")], last.Files.Select(f => (f.Of, f.Files.Path!)));
        Assert.Equal(2, set.Overlays(set.Of("rewritten-b")!, Path.Combine(repo.Root, "exams", "smoke")).Count);
        // A label is inherited until a later link says the key again.
        Assert.Equal("rewritten b", $"{Assert.Single(last.Labels["docs"])} {Assert.Single(last.Labels["who"])}");
        Assert.Equal(["a"], set.Wholes["rewritten"].Labels["who"]);
        // A note is its own, never inherited.
        Assert.Null(set.Wholes["shipped"].Note);

        // What each says, in words derived from what it resolves to, never from what it was made from.
        Assert.Equal("nb on Mock; sets EXAMPLES, TONE; lays files over the checkout", set.Says("shipped"));
        Assert.Equal("nb on Mock; sets EXAMPLES; lays files over the checkout", set.Says("rewritten"));
        Assert.Equal("nb on MockB mock; sets EXAMPLES; lays files over the checkout", set.Says("rewritten-b"));
        // And what two say differently, each side by what it has.
        Assert.Equal(["provider: MockB against Mock", "EXAMPLES: four against two", "TONE: not set against terse", "lays 2 trees of files against 1 tree of files"], set.Differs("rewritten-b", "shipped"));
    }

    [Fact]
    public void AConfigurationsIdentity_IsWhatItResolvesTo_NeverWhatWasTypedForAReader()
    {
        using var repo = Smoke();
        var before = repo.LoadExam("smoke").Configurations.Wholes;

        // Its note, its reason, its labels and what it was, said another way: the same thing.
        repo.EditJson("smoke/exam.json", e =>
        {
            var c = Configuration(e, "rewritten-b");
            c["note"] = "said another way";
            c["why"] = "a reason";
            c["labels"] = JsonNode.Parse("""{ "who": "the second", "new": ["x", "y"] }""");
            c["was"] = new JsonArray("docs=rewritten,assistant=b");
            // Who does the work said again in full, as the chain already has it.
            c["model"] = "mock";
        });
        var again = repo.LoadExam("smoke").Configurations.Wholes;
        Assert.Equal(before.Values.Select(w => w.Hash), again.Values.Select(w => w.Hash));

        // Its content changed: it and what was made from it are other things, and nothing else is.
        repo.Write("smoke/values/docs/rewritten/README.md", "rewritten again\n");
        var edited = repo.LoadExam("smoke").Configurations.Wholes;
        Assert.Equal([true, true, false, false], edited.Values.Select(w => w.Hash == before[w.Name].Hash));
    }

    /// <summary>Smoke with its stages in two scenarios, each naming its fixture: the first stage in `note`, the rest in `empty`.</summary>
    static void TwoScenarios(JsonObject e)
    {
        var stages = e["stages"]!.AsArray().Select(s => s!.DeepClone()).ToList();
        e.Remove("fixture");
        e.Remove("stages");
        foreach (var name in new[] { "rewritten", "rewritten-b" }) e["configurations"]!.AsObject().Remove(name);
        e["scenarios"] = new JsonObject
        {
            ["note"] = new JsonObject { ["fixture"] = "note", ["about"] = "a repository with a note", ["stages"] = new JsonArray(stages[0]) },
            ["empty"] = new JsonObject { ["fixture"] = "empty", ["stages"] = new JsonArray([.. stages.Skip(1)]) },
        };
    }

    [Fact]
    public void AScenario_NamesItsFixtureAndItsStages_AndEveryConfigurationRunsInEveryOne()
    {
        using var repo = Smoke(TwoScenarios);
        repo.CopyFixture("empty");
        var exam = repo.LoadExam("smoke");

        Assert.Equal(["note", "empty"], exam.Scenarios.Select(s => s.Id));
        Assert.Equal("a repository with a note", exam.Scenarios[0].About);
        Assert.Equal(["empty", "note"], exam.Fixtures.Keys.Order());
        Assert.Equal(exam.Stages.Count - 1, exam.Scenarios[1].Stages.Count);
        Assert.All(exam.Stages.Skip(1), s => Assert.Equal("empty", s.Fixture));

        // A try is a configuration in a scenario: each configuration, once in each, and only that scenario's stages.
        Assert.Equal(4, exam.Assistants.Count);
        Assert.All(exam.Assistants, a =>
        {
            var (configuration, scenario) = Scenarios.Split(a.Id!);
            Assert.DoesNotContain("scenario", configuration);
            Assert.Equal(exam.Scenarios.Single(s => s.Id == scenario).Stages, exam.StagesOf(a.Id!).Select(s => s.Id!));
            Assert.Equal(a.Id, Scenarios.Unit(configuration, scenario));
        });
        // The name is the configuration's, the same in both.
        Assert.All(exam.Assistants.GroupBy(a => Scenarios.Split(a.Id!).Configuration), g => Assert.Equal([g.Key], g.Select(a => exam.Configurations.Of(a.Id!)!.Name).Distinct()));
        Assert.Equal(["shipped in note", "shipped-b in note", "shipped in empty", "shipped-b in empty"], exam.Configurations.Units.Select(c => c.Said));

        // An exam with `fixture` and `stages` at the top has one scenario, which has no name.
        using var one = Smoke();
        var plain = one.LoadExam("smoke");
        Assert.Empty(plain.Scenarios);
        Assert.All(plain.Assistants, a => Assert.Null(Scenarios.Split(a.Id!).Scenario));
    }

    [Fact]
    public void AScenario_IsHeldToItsOwnForm()
    {
        void Refused(Action<JsonObject> edit, string field, string says)
        {
            using var repo = Smoke(e => { TwoScenarios(e); edit(e); });
            repo.CopyFixture("empty");
            Assert.Contains(repo.Problems("smoke"), p => p.Field == field && p.Message.Contains(says));
        }
        Refused(e => e["fixture"] = "note", "fixture", "not both");
        Refused(e => e["stages"] = JsonNode.Parse("""[ { "id": "more", "prompt": "MOCK:response=x" } ]"""), "stages", "not both");
        Refused(e => e["scenarios"]!["note"]!["stages"]![0]!["when"] = "scenario = note", "scenarios.note.stages[0].when", "the scenario it is listed in");
        Refused(e => e["scenarios"]!["empty"]!.AsObject().Remove("fixture"), "scenarios.empty.fixture", "every scenario names its fixture");
        Refused(e => e["scenarios"]!["empty"]!["stages"] = new JsonArray(), "scenarios.empty.stages", "at least one stage");
        Refused(e => e["scenarios"]!["empty"]!["stages"]!.AsArray().Add(e["scenarios"]!["note"]!["stages"]![0]!.DeepClone()), "scenarios.empty.stages[2].id", "already a stage of this exam");
    }

    [Fact]
    public void TheFormsWholeConfigurationsReplaced_AreRefused_WithWhatEachBecomes()
    {
        // Axes, as an exam was written before: refused once, with what its parts become.
        using var repo = Smoke(e =>
        {
            e["axes"] = JsonNode.Parse("""{ "docs": { "about": "the README", "live": "as-shipped", "values": { "as-shipped": { "note": "as it ships" } } } }""");
            e["configurations"] = JsonNode.Parse("""{ "shipped": { "docs": "as-shipped" } }""");
            e["exclude"] = JsonNode.Parse("""[ { "docs": "as-shipped" } ]""");
            e["stages"]![0]!["when"] = "docs = as-shipped";
        });
        var problems = repo.Problems("smoke");
        var axes = Assert.Single(problems, p => p.Field == "axes");
        Assert.Contains("there are no axes any more: a configuration is whole", axes.Message);
        Assert.Contains("\"from\"", axes.Message);
        Assert.Contains("\"was\": [\"docs=restructure,assistant=sonnet\"]", axes.Message);
        Assert.Contains(problems, p => p.Field == "exclude" && p.Message.Contains("nothing to exclude any more"));
        Assert.Contains(problems, p => p.Field == "stages[0].when" && p.Message.Contains("grouped under `scenarios`"));

        // An exam with neither is told what an exam is now.
        using var none = Smoke(e => e.Remove("configurations"));
        Assert.Contains(none.Problems("smoke"), p => p.Field == "configurations" && p.Message.Contains("required: what is under test is the configurations the exam names, each whole"));
    }

    public static TheoryData<string, string, string> Refusals => new()
    {
        // the edit as JSON-path = value, where the problem is reported, a word of what it says
        { "configurations.rewritten.live=yes", "configurations.rewritten.live", "nothing is live any more" },
        { "configurations.rewritten.note=", "configurations.rewritten.note", "required: a sentence saying what this configuration changes from 'shipped'" },
        { "configurations.rewritten.from=gone", "configurations.rewritten.from", "'gone' is not a configuration of this exam; declared: shipped, shipped-b, rewritten, rewritten-b" },
        { "configurations.shipped.from=rewritten-b", "configurations.shipped.from", "comes back to itself" },
        { "configurations.rewritten.files.path=values/docs/missing", "configurations.rewritten.files.path", "no such directory" },
        { "configurations.rewritten.files.to=../out", "configurations.rewritten.files.to", "inside the checkout" },
        { "configurations.shipped.route=sideways", "configurations.shipped.route", "not a route" },
        { "configurations.rewritten.set.UNDECLARED=1", "configurations.rewritten.set.UNDECLARED", "not a parameter that is declared" },
        { "configurations.shipped.agent=claude-code", "configurations.shipped", "agent_version" },
        { "configurations.shipped-b.provider=Mock", "configurations.shipped-b", "resolves to the same thing as 'shipped'" },
        { "configurations.rewritten.was.0=shipped", "configurations.rewritten.was", "'shipped' is a configuration of this exam now" },
        { "configurations.Bad Name.provider=Mock", "configurations.Bad Name", "named in lowercase letters" },
        { "configurations.rewritten.labels.Bad=x", "configurations.rewritten.labels.Bad", "label keys are lowercase" },
    };

    [Theory]
    [MemberData(nameof(Refusals))]
    public void ARefusal_NamesItsFieldInExamJson_AndSaysWhatToChange(string edit, string field, string says)
    {
        var (path, value) = (edit[..edit.IndexOf('=')].Split('.'), edit[(edit.IndexOf('=') + 1)..]);
        using var repo = Smoke(e =>
        {
            JsonNode at = e;
            foreach (var step in path[..^1])
                at = at[step] ?? (at[step] = path[^1] == "0" && step == path[^2] ? new JsonArray() : new JsonObject());
            if (at is JsonArray list) list.Add(value); else at[path[^1]] = value;
        });
        var problems = repo.Problems("smoke");
        Assert.Contains(problems, p => p.File == "exams/smoke/exam.json" && p.Field == field && p.Message.Contains(says));
    }

    [Fact]
    public void WhatAConfigurationWas_IsOneConfigurations_AndNothingSaysWhoDoesTheWork_IsSaid()
    {
        using var repo = Smoke(e =>
        {
            Configuration(e, "shipped")["was"] = new JsonArray("docs=as-shipped,assistant=a");
            Configuration(e, "rewritten")["was"] = new JsonArray("docs=as-shipped,assistant=a");
        });
        Assert.Contains(repo.Problems("smoke"), p => p.Field == "configurations.rewritten.was" && p.Message.Contains("is also what 'shipped' was"));

        repo.EditJson("smoke/exam.json", e => e["configurations"] = JsonNode.Parse("""{ "nobody": { "note": "nothing here" } }"""));
        Assert.Contains(repo.Problems("smoke"), p => p.Field == "configurations.nobody" && p.Message.Contains("nothing says who does the work"));
        repo.EditJson("smoke/exam.json", e => e["configurations"] = new JsonObject());
        Assert.Contains(repo.Problems("smoke"), p => p.Field == "configurations" && p.Message.Contains("at least one configuration is required"));
    }

    [Fact]
    public void AParameter_IsSetOnlyWhenItIsDeclared_InTheShapeDeclared_AndTakenBackOnlyFromAChain()
    {
        using var repo = Smoke(e => Configuration(e, "rewritten")["set"] = JsonNode.Parse("""{ "TONE": "terse", "SITE": { "path": "values/docs/rewritten" } }"""));
        Assert.Equal(2, repo.Problems("smoke").Count(p => p.Message.Contains("not a parameter that is declared")));

        // Text declared by the exam (the program template reads it), a tree by the fixture.
        repo.EditJson("smoke/exam.json", e => e["params"] = JsonNode.Parse("""{ "TONE": { "default": "plain" } }"""));
        repo.EditJson("../fixtures/note/fixture.json", f => f["params"] = JsonNode.Parse("""{ "SITE": { "tree": true } }"""));
        repo.Write("smoke/program.nb", "provider {{provider}}\nharness {{harness}}\nsystem Be {{param.TONE}} as {{configuration}}.\nrun {{prompt}}\n");
        Assert.Empty(repo.Problems("smoke"));

        repo.EditJson("smoke/exam.json", e => Configuration(e, "rewritten")["set"]!["SITE"] = "not a tree");
        Assert.Contains(repo.Problems("smoke"), p => p.Field == "configurations.rewritten.set.SITE" && p.Message.Contains("declared as a tree"));

        // null takes back what an earlier link set; one made from nothing has nothing to take back.
        repo.EditJson("smoke/exam.json", e => { Configuration(e, "rewritten")["set"]!.AsObject().Remove("SITE"); Configuration(e, "shipped")["set"] = JsonNode.Parse("""{ "TONE": null }"""); });
        Assert.Contains(repo.Problems("smoke"), p => p.Field == "configurations.shipped.set.TONE" && p.Message.Contains("this one was made from nothing"));
    }

    [Fact]
    public void TheEarlierPlaceholders_AreNamedAnew_AndAnAxisIsAParameterNow()
    {
        using var repo = Smoke();
        repo.Write("smoke/program.nb", "# {{arm}} {{sample}} {{task}}\nprovider {{provider}}\nharness {{harness}}\nrun {{prompt}}\n");
        Assert.Contains(repo.Problems("smoke"), p => p.Field == "{{arm}}" && p.Message.Contains("{{configuration}}"));
        Assert.Contains(repo.Problems("smoke"), p => p.Field == "{{sample}}" && p.Message.Contains("{{try_number}}"));
        Assert.Contains(repo.Problems("smoke"), p => p.Field == "{{task}}" && p.Message.Contains("{{stage}}"));

        repo.Write("smoke/program.nb", "# {{bundle}} {{axis.docs}}\nprovider {{provider}}\nharness {{harness}}\nrun {{prompt}}\n");
        Assert.Contains(repo.Problems("smoke"), p => p.Field == "{{bundle}}" && p.Message.Contains("{{work}}"));
        Assert.Contains(repo.Problems("smoke"), p => p.Field == "{{axis.docs}}" && p.Message.Contains("there are no axes any more") && p.Message.Contains("{{param.NAME}}"));
    }

    [Fact]
    public void AnExamOfVendorAgentsOnly_NeedsNoProgramTemplate_AndAnyOtherDoes()
    {
        using var repo = new TestRepo();
        repo.CopyExam("tern-docs");
        File.Delete(Path.Combine(repo.Root, "exams", "tern-docs", "program.nb"));
        Assert.DoesNotContain(repo.Problems("tern-docs"), p => p.Message.Contains("program template"));
        Assert.NotNull(repo.LoadExam("tern-docs").Hash);

        repo.CopyExam("smoke");
        File.Delete(Path.Combine(repo.Root, "exams", "smoke", "program.nb"));
        Assert.Contains(repo.Problems("smoke"), p => p.File.EndsWith("program.nb") && p.Message.StartsWith("missing program template"));
    }

    /// <summary>A new machine serves none of a fixture's models, which leaves the configurations unresolved: that is the one thing said, never that a vendor's exam lacks nb's program.</summary>
    [Fact]
    public void AnExamOfVendorAgents_WhoseFixturesModelsNobodyServes_IsNotAskedForAProgramTemplate()
    {
        using var repo = new TestRepo();
        repo.CopyExam("ask-model-cc");
        var problems = new List<Problem>();
        Exam.Load(repo.Root, "ask-model-cc", problems, judges: []);
        Assert.Contains(problems, p => p.Message.Contains("in exams/auspex.json judges: add one with"));
        Assert.DoesNotContain(problems, p => p.Message.Contains("program template"));
    }
}
