using System.Text.Json.Nodes;
using Auspex;

namespace Auspex.Tests;

/// <summary>Axes, values and configurations as declared (plans/axes-build.md, slice 1): what loads, and what is refused and where.</summary>
public class AxesTests
{
    /// <summary>smoke as stages with two axes: docs (two overlays, as-shipped live) and assistant (two Mock providers).</summary>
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
            e.Remove("configurations");
            e["stages"] = JsonNode.Parse(TestRepo.ThreeStages);
            e["axes"] = JsonNode.Parse("""
                {
                  "docs": { "about": "the README", "live": "as-shipped", "values": {
                    "as-shipped": { "note": "as it ships", "files": { "path": "values/docs/as-shipped" } },
                    "rewritten":  { "note": "rewritten", "files": { "path": "values/docs/rewritten" } } } },
                  "assistant": { "about": "who does the work", "values": {
                    "a": { "note": "nb on Mock", "provider": "Mock", "model": "mock" },
                    "b": { "note": "nb on the second Mock", "provider": "MockB", "model": "mock" } } }
                }
                """);
            edit?.Invoke(e);
        });
        return repo;
    }

    static JsonObject Axis(JsonObject exam, string axis) => exam["axes"]![axis]!.AsObject();
    static JsonObject Value(JsonObject exam, string axis, string value) => Axis(exam, axis)["values"]![value]!.AsObject();

    /// <summary>All four configurations of the two axes, named, and not in the axes' order.</summary>
    const string EveryOne = """
                { "shipped": { "docs": "as-shipped", "assistant": "a" }, "shipped-b": { "docs": "as-shipped", "assistant": "b" },
                  "rewritten-b": { "docs": "rewritten", "assistant": "b" }, "rewritten": { "docs": "rewritten", "assistant": "a" } }
                """;

    [Fact]
    public void AnExamCarriesTheConfigurationsItNames_InTheOrderOfTheAxes_EachWithWhoDoesTheWork()
    {
        // Nobody spans the cross product: an exam that names none carries none, and any one is made when asked for.
        using var none = Smoke();
        Assert.Empty(none.LoadExam("smoke").Axes!.Configurations);
        Assert.Empty(none.LoadExam("smoke").Assistants);
        Assert.Equal("docs=rewritten × assistant=b", none.LoadExam("smoke").Axes!.Of("docs=rewritten,assistant=b")!.Label);
        Assert.Null(none.LoadExam("smoke").Axes!.Of("docs=gone,assistant=b"));

        using var repo = Smoke(e => e["configurations"] = JsonNode.Parse(EveryOne));
        var exam = repo.LoadExam("smoke");
        var axes = exam.Axes!;
        Assert.Equal(["shipped", "shipped-b", "rewritten", "rewritten-b"], axes.Configurations.Select(c => c.Name));

        Assert.Equal(["docs=as-shipped,assistant=a", "docs=as-shipped,assistant=b", "docs=rewritten,assistant=a", "docs=rewritten,assistant=b"], axes.Configurations.Select(c => c.Key));
        Assert.Equal("docs=as-shipped × assistant=a", axes.Configurations[0].Label);
        Assert.Equal("as-shipped", axes.Def["docs"].Live);
        Assert.Null(axes.Def["assistant"].Live);
        // Who does the work: nb, bare, on the value's provider.
        Assert.Equal(axes.Configurations.Select(c => c.Key), exam.Assistants.Select(v => v.Id));
        Assert.All(exam.Assistants, v => Assert.True(v is { Runner: "nb", Harness: "nb", IsAgent: false }));
        Assert.Equal(["Mock", "MockB", "Mock", "MockB"], exam.Assistants.Select(v => v.Provider));
        Assert.Equal(axes.Configurations.Select(c => c.Hash), exam.Assistants.Select(v => v.Hash));
    }

    [Fact]
    public void AValuesIdentity_IsWhatItSetsAndCarries_NeverItsNote()
    {
        using var repo = Smoke();
        var before = repo.LoadExam("smoke").Axes!;

        repo.EditJson("smoke/exam.json", e => Value(e, "docs", "as-shipped")["note"] = "said another way");
        var renoted = repo.LoadExam("smoke").Axes!;
        Assert.Equal(before.ValueHashes, renoted.ValueHashes);

        repo.Write("smoke/values/docs/rewritten/README.md", "rewritten again\n");
        var edited = repo.LoadExam("smoke").Axes!;
        Assert.NotEqual(before.ValueHashes[("docs", "rewritten")], edited.ValueHashes[("docs", "rewritten")]);
        Assert.Equal(before.ValueHashes[("docs", "as-shipped")], edited.ValueHashes[("docs", "as-shipped")]);
        // A configuration's identity is its values': only those holding the changed value move.
        Assert.Equal(before.Of("docs=as-shipped,assistant=a")!.Hash, edited.Of("docs=as-shipped,assistant=a")!.Hash);
        Assert.NotEqual(before.Of("docs=rewritten,assistant=a")!.Hash, edited.Of("docs=rewritten,assistant=a")!.Hash);
    }

    [Fact]
    public void AnExclusionRemovesAConfiguration_AndOnlyWhatIsNamedIsCarried()
    {
        using var repo = Smoke(e =>
        {
            e["exclude"] = JsonNode.Parse("""[ { "docs": "rewritten", "assistant": "b" } ]""");
            e["configurations"] = JsonNode.Parse("""{ "shipped": { "docs": "as-shipped", "assistant": "a" } }""");
        });
        var exam = repo.LoadExam("smoke");
        var axes = exam.Axes!;

        string[] every = ["docs=as-shipped,assistant=a", "docs=as-shipped,assistant=b", "docs=rewritten,assistant=a", "docs=rewritten,assistant=b"];
        Assert.Equal([false, false, false, true], every.Select(key => axes.Of(key)!.Excluded));
        Assert.Equal("shipped", axes.Of(every[0])!.Name);
        // Only what is named is carried.
        Assert.Equal(["docs=as-shipped,assistant=a"], exam.Assistants.Select(v => v.Id));

        // Naming the excluded one is refused, where it is named.
        repo.EditJson("smoke/exam.json", e => e["configurations"]!["never"] = JsonNode.Parse("""{ "docs": "rewritten", "assistant": "b" }"""));
        Assert.Contains(repo.Problems("smoke"), p => p.Field == "configurations.never" && p.Message.Contains("is excluded"));
    }

    /// <summary>Smoke with its stages in two scenarios, each naming its fixture: the first stage in `note`, the rest in `empty`.</summary>
    static void TwoScenarios(JsonObject e)
    {
        var stages = e["stages"]!.AsArray().Select(s => s!.DeepClone()).ToList();
        e.Remove("fixture");
        e.Remove("stages");
        e["configurations"] = JsonNode.Parse("""{ "shipped": { "docs": "as-shipped", "assistant": "a" }, "other": { "docs": "rewritten", "assistant": "b" } }""");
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

        // A try is a configuration in a scenario: each named configuration, once in each, and only that scenario's stages.
        Assert.Equal(4, exam.Assistants.Count);
        Assert.All(exam.Assistants, a =>
        {
            var (configuration, scenario) = Scenarios.Split(a.Id!);
            Assert.DoesNotContain("scenario", configuration);
            Assert.Equal(exam.Scenarios.Single(s => s.Id == scenario).Stages, exam.StagesOf(a.Id!).Select(s => s.Id!));
            Assert.Equal(a.Id, Scenarios.Unit(configuration, scenario));
        });
        // The name is the configuration's, the same in both.
        Assert.All(exam.Assistants.GroupBy(a => Scenarios.Split(a.Id!).Configuration), g => Assert.Single(g.Select(a => exam.Axes!.Of(a.Id!)!.Name).Distinct()));

        // An exam with `fixture` and `stages` at the top has one scenario, which has no name.
        using var one = Smoke();
        var plain = one.LoadExam("smoke");
        Assert.Empty(plain.Scenarios);
        Assert.All(plain.Assistants, a => Assert.Null(Scenarios.Split(a.Id!).Scenario));
    }

    [Fact]
    public void AScenario_IsNoAxisToAnAuthor()
    {
        void Refused(Action<JsonObject> edit, string field, string says)
        {
            using var repo = Smoke(e => { TwoScenarios(e); edit(e); });
            repo.CopyFixture("empty");
            Assert.Contains(repo.Problems("smoke"), p => p.Field == field && p.Message.Contains(says));
        }
        Refused(e => e["axes"]!["scenario"] = JsonNode.Parse("""{ "about": "mine", "values": { "x": { "note": "x" } } }"""), "axes.scenario", "auspex's own word");
        Refused(e => e["configurations"]!["shipped"]!["scenario"] = "note", "configurations.shipped.scenario", "names no scenario");
        Refused(e => e["exclude"] = JsonNode.Parse("""[ { "scenario": "note", "assistant": "b" } ]"""), "exclude[0].scenario", "every configuration runs in every scenario");
        Refused(e => e["fixture"] = "note", "fixture", "not both");
        Refused(e => e["stages"] = JsonNode.Parse("""[ { "id": "more", "prompt": "MOCK:response=x" } ]"""), "stages", "not both");
        Refused(e => e["scenarios"]!["note"]!["stages"]![0]!["when"] = "scenario = note", "scenarios.note.stages[0].when", "the scenario it is listed in");
        Refused(e => e["scenarios"]!["empty"]!.AsObject().Remove("fixture"), "scenarios.empty.fixture", "every scenario names its fixture");
        Refused(e => e["scenarios"]!["empty"]!["stages"] = new JsonArray(), "scenarios.empty.stages", "at least one stage");
        Refused(e => e["scenarios"]!["empty"]!["stages"]!.AsArray().Add(e["scenarios"]!["note"]!["stages"]![0]!.DeepClone()), "scenarios.empty.stages[2].id", "already a stage of this exam");
    }

    [Fact]
    public void TheFormsScenariosReplaced_AreRefused_WithWhatEachBecomes()
    {
        using var repo = Smoke(e =>
        {
            e.Remove("fixture");
            e["axes"]!["repository"] = JsonNode.Parse("""{ "about": "the repository", "values": { "note": { "note": "a repository with a note", "fixture": "note" }, "empty": { "note": "nothing", "fixture": "empty" } } }""");
            e["stages"]![0]!["when"] = "repository = note";
        });
        var problems = repo.Problems("smoke");
        Assert.Contains(problems, p => p.Field == "axes.repository.values.note.fixture" && p.Message.Contains("write `scenarios`") && p.Message.Contains("\"note\": {\"fixture\": \"note\""));
        Assert.Contains(problems, p => p.Field == "stages[0].when" && p.Message.Contains("grouped under `scenarios`"));
    }

    public static TheoryData<string, string, string> Refusals => new()
    {
        // what is wrong, the edit as JSON-path = value pairs, where the problem is reported, a word of what it says
        { "axes.docs.live=gone", "axes.docs.live", "not a value of this axis" },
        { "axes.docs.about=", "axes.docs.about", "required: a sentence saying what the axis is" },
        { "axes.docs.values.rewritten.note=", "axes.docs.values.rewritten.note", "required: a sentence saying what this value changes" },
        { "axes.assistant.reference=b", "axes.assistant.reference", "list 'b' first and remove this field" },
        { "axes.docs.values.rewritten.files.path=values/docs/missing", "axes.docs.values.rewritten.files.path", "no such directory" },
        { "axes.docs.values.rewritten.files.to=../out", "axes.docs.values.rewritten.files.to", "inside the checkout" },
        { "axes.assistant.values.a.route=sideways", "axes.assistant.values.a.route", "not a route" },
        { "axes.docs.values.rewritten.model=mock", "axes.assistant", "which axis 'docs' also sets" },
        { "axes.docs.values.rewritten.set.UNDECLARED=1", "axes.docs.values.rewritten.set.UNDECLARED", "not a parameter the base declares" },
        { "axes.assistant.values.a.agent=claude-code", "axes", "agent_version" },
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
                at = int.TryParse(step, out var i) ? at[i]! : at[step] ?? (at[step] = new JsonObject());
            at[path[^1]] = value;
        });
        var problems = repo.Problems("smoke");
        Assert.Contains(problems, p => p.File == "exams/smoke/exam.json" && p.Field == field && p.Message.Contains(says));
    }

    [Fact]
    public void TwoAxes_CannotWriteOnePath_NorSetOneParameter()
    {
        using var repo = Smoke(e => e["axes"]!["extra"] = JsonNode.Parse("""{ "about": "another axis", "values": { "on": { "note": "its README", "files": { "path": "values/extra/on" } }, "off": { "note": "nothing" } } }"""));
        repo.Write("smoke/values/extra/on/README.md", "another axis's README\n");
        Assert.Contains(repo.Problems("smoke"), p => p.Field == "axes.extra" && p.Message.Contains("writes README.md") && p.Message.Contains("axis 'docs' also writes"));

        // Moved aside with `to`, the two overlays no longer meet.
        repo.EditJson("smoke/exam.json", e => Value(e, "extra", "on")["files"]!["to"] = "extra");
        Assert.Empty(repo.Problems("smoke"));
    }

    [Fact]
    public void AParameter_IsSetOnlyWhenTheBaseDeclaresIt_InTheShapeDeclared()
    {
        using var repo = Smoke(e =>
        {
            Value(e, "docs", "rewritten")["set"] = JsonNode.Parse("""{ "TONE": "terse", "SITE": { "path": "values/docs/rewritten" } }""");
        });
        Assert.Equal(2, repo.Problems("smoke").Count(p => p.Message.Contains("not a parameter the base declares")));

        // Text declared by the exam (the program template reads it), a tree by the fixture.
        repo.EditJson("smoke/exam.json", e => e["params"] = JsonNode.Parse("""{ "TONE": { "default": "plain" } }"""));
        repo.EditJson("../fixtures/note/fixture.json", f => f["params"] = JsonNode.Parse("""{ "SITE": { "tree": true } }"""));
        repo.Write("smoke/program.nb", "provider {{provider}}\nharness {{harness}}\nsystem Be {{param.TONE}} about {{axis.docs}}.\nrun {{prompt}}\n");
        Assert.Empty(repo.Problems("smoke"));

        repo.EditJson("smoke/exam.json", e => Value(e, "docs", "rewritten")["set"]!["SITE"] = "not a tree");
        Assert.Contains(repo.Problems("smoke"), p => p.Field == "axes.docs.values.rewritten.set.SITE" && p.Message.Contains("declared as a tree"));
    }

    [Fact]
    public void AnExamWithAxes_HasNoBundle_AndTheEarlierPlaceholdersAreNamedAnew()
    {
        using var repo = Smoke();
        repo.Write("smoke/program.nb", "# {{arm}} {{sample}} {{task}}\nprovider {{provider}}\nharness {{harness}}\nrun {{prompt}}\n");
        Assert.Contains(repo.Problems("smoke"), p => p.Field == "{{arm}}" && p.Message.Contains("{{configuration}}"));
        Assert.Contains(repo.Problems("smoke"), p => p.Field == "{{sample}}" && p.Message.Contains("{{try_number}}"));
        Assert.Contains(repo.Problems("smoke"), p => p.Field == "{{task}}" && p.Message.Contains("{{stage}}"));

        repo.Write("smoke/program.nb", "# {{bundle}}\nprovider {{provider}}\nharness {{harness}}\nrun {{prompt}}\n");
        Assert.Contains(repo.Problems("smoke"), p => p.Field == "{{bundle}}" && p.Message.Contains("{{work}}"));
    }

    [Fact]
    public void AValueAlone_IsThatValueWithEveryOtherAxisAtItsLiveValue_OrItsFirst()
    {
        using var repo = Smoke();
        var axes = repo.LoadExam("smoke").Axes!;
        // An axis is held at its live value; an axis with none, at its first value.
        Assert.Equal("as-shipped", axes.HeldAt("docs"));
        Assert.Equal("a", axes.HeldAt("assistant"));
        Assert.Equal("docs=rewritten,assistant=a", axes.Alone(new Dictionary<string, string> { ["docs"] = "rewritten" })!.Key);
        Assert.Equal("docs=as-shipped,assistant=b", axes.Alone(new Dictionary<string, string> { ["assistant"] = "b" })!.Key);

        // The first value is the first listed, whatever its name.
        repo.EditJson("smoke/exam.json", e => Axis(e, "assistant")["values"] = JsonNode.Parse("""
            { "b": { "note": "nb on the second Mock", "provider": "MockB", "model": "mock" }, "a": { "note": "nb on Mock", "provider": "Mock", "model": "mock" } }
            """));
        axes = repo.LoadExam("smoke").Axes!;
        Assert.Equal("docs=rewritten,assistant=b", axes.Alone(new Dictionary<string, string> { ["docs"] = "rewritten" })!.Key);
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
}
