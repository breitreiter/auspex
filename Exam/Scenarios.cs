using System.Text.RegularExpressions;

namespace Auspex;

/// <summary>A scenario as exam.json writes it: the fixture the work is done in, a sentence, and its stages in order.</summary>
record ScenarioDef(string? Fixture = null, string? About = null, List<StageDef?>? Stages = null);

/// <summary>A scenario, loaded: where a try runs and the stages asked there. An exam with one has none by name.</summary>
record Scenario(string Id, string? About, string? Fixture, List<string> Stages);

/// <summary>
/// An exam's scenarios (plans/whole-configurations.md, "A scenario"; built per plans/whole-configurations-build-5.md):
/// its stages grouped by where a try runs. A try is one configuration in one scenario, once through that scenario's
/// stages; every configuration runs in every scenario, and nothing is compared along them. Inside the code a unit (one
/// configuration in one scenario) is carried as one string, `scenario=&lt;id&gt;,&lt;the configuration's name&gt;`, which no
/// file and no answer carries: <see cref="Split"/> and <see cref="Unit"/> are the two that know, and every edge that
/// writes or says a unit goes through them.
/// </summary>
static class Scenarios
{
    /// <summary>The word a unit's string and a file's field name a scenario by.</summary>
    public const string Axis = "scenario";

    /// <summary>A unit's key as its configuration's key and its scenario; the key itself, and no scenario, in an exam with one.</summary>
    public static (string Configuration, string? Scenario) Split(string key)
    {
        var terms = key.Split(',');
        var own = terms.FirstOrDefault(t => t.StartsWith(Axis + "=", StringComparison.Ordinal));
        return own is null ? (key, null) : (string.Join(",", terms.Where(t => t != own)), own[(Axis.Length + 1)..]);
    }

    /// <summary>The unit of a configuration in a scenario, by its key.</summary>
    public static string Unit(string configuration, string? scenario) => scenario is null ? configuration : $"{Axis}={scenario},{configuration}";

    /// <summary>A unit's key as a sentence says it when nothing declared answers to it: the configuration's key, and the scenario.</summary>
    public static string Said(string key) => Split(key) is var (configuration, scenario) ? Said(configuration, scenario) : key;

    /// <summary>A unit's key as a name in a path: the configuration's key, then `@` and the scenario.</summary>
    public static string FileName(string key) => Split(key) is (var configuration, { } scenario) ? $"{configuration}@{scenario}" : key;

    /// <summary>
    /// How a configuration in a file of this exam is read into a unit: its name with the scenario the file names beside
    /// it. A key from before configurations were whole (`docs=as-shipped,assistant=sonnet`) is read as the configuration
    /// that lists it under `was`, and so is a name a configuration had before it was renamed; one from before scenarios too (`repository=fetchcli,assistant=qwen`) by the one term
    /// whose value is a scenario's id, the rest being what some configuration was. Anything else is left as it is,
    /// which nothing declared now answers to. Read from exam.json as written, since this is asked before the exam is loaded.
    /// </summary>
    public static Func<string, string?, string> Reader(Exam exam) => Reader(Path.GetDirectoryName(Path.GetDirectoryName(exam.Dir))!, exam.Id);

    static readonly System.Collections.Concurrent.ConcurrentDictionary<(string File, DateTime Written), Func<string, string?, string>> Readers = new();

    public static Func<string, string?, string> Reader(string root, string examId)
    {
        var file = Layout.ExamFileIn(Layout.Exam(root, examId));
        return Readers.GetOrAdd((file, File.Exists(file) ? File.GetLastWriteTimeUtc(file) : default), _ => ReaderOf(file));
    }

    static Func<string, string?, string> ReaderOf(string file)
    {
        HashSet<string> scenarios = [], declared = [];
        Dictionary<string, string> was = [];
        try
        {
            var def = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(file), documentOptions: new() { CommentHandling = System.Text.Json.JsonCommentHandling.Skip });
            scenarios = [.. (def?["scenarios"] as System.Text.Json.Nodes.JsonObject ?? []).Select(s => s.Key)];
            foreach (var (name, c) in def?["configurations"] as System.Text.Json.Nodes.JsonObject ?? [])
            {
                declared.Add(name);
                foreach (var key in (c as System.Text.Json.Nodes.JsonObject)?["was"] as System.Text.Json.Nodes.JsonArray ?? [])
                    if (key is System.Text.Json.Nodes.JsonValue v && v.TryGetValue<string>(out var text)) was[Sorted(text)] = name;
            }
        }
        catch (Exception e) when (e is IOException or System.Text.Json.JsonException) { }
        return (key, scenario) =>
        {
            if (key is null) return key!;
            // A name a configuration had before it was renamed, unless something is declared under it now.
            if (!key.Contains('=')) return Unit(!declared.Contains(key) && was.TryGetValue(key, out var renamed) ? renamed : key, scenario);
            if (was.TryGetValue(Sorted(key), out var name)) return Unit(name, scenario);
            if (scenario is not null || scenarios.Count == 0) return Unit(key, scenario);
            var terms = key.Split(',').Select(t => t.Split('=', 2)).ToList();
            foreach (var place in terms.Where(t => t.Length == 2 && scenarios.Contains(t[1])))
                if (was.TryGetValue(Sorted(string.Join(",", terms.Where(t => t != place).Select(t => string.Join("=", t)))), out var named)) return Unit(named, place[1]);
            return key;
        };
        // A key's terms in one order, so `was` matches however the axes were ordered when the try was made.
        static string Sorted(string key) => string.Join(",", key.Split(',').Select(t => t.Trim()).Order(StringComparer.Ordinal));
    }

    /// <summary>A unit as a person reads it: the configuration (its name, or its key spelled out), then the scenario.</summary>
    public static string Said(string configuration, string? scenario) => scenario is null ? configuration : $"{configuration} in {scenario}";

    /// <summary>
    /// A report or an answer as its file or its reader holds it. The records auspex computes with carry a unit's key as
    /// one string; here every object that names a unit names the configuration's own key and, beside it, `scenario`.
    /// A unit's key that is a property's name, or one of a list of names, becomes `&lt;configuration&gt;@&lt;scenario&gt;`; a
    /// dictionary of values that holds a scenario loses it to the object that holds it. Nothing is changed
    /// in an exam with one scenario, since no key there has one.
    /// </summary>
    public static string Json(object value, System.Text.Json.JsonSerializerOptions options)
    {
        var node = System.Text.Json.JsonSerializer.SerializeToNode(value, value.GetType(), options);
        return (node is null ? null : InFile(node))?.ToJsonString(options) ?? "null";
    }

    static bool IsUnit(string text) => text.StartsWith(Axis + "=", StringComparison.Ordinal) && text.Contains(',');

    static System.Text.Json.Nodes.JsonNode InFile(System.Text.Json.Nodes.JsonNode node)
    {
        if (node is System.Text.Json.Nodes.JsonArray array)
        {
            for (var i = 0; i < array.Count; i++)
                if (array[i] is System.Text.Json.Nodes.JsonValue v && v.TryGetValue<string>(out var text) && IsUnit(text)) array[i] = FileName(text);
                else if (array[i] is { } child) InFile(child);
            return node;
        }
        if (node is not System.Text.Json.Nodes.JsonObject o) return node;
        string? scenario = null;
        foreach (var (name, child) in o.ToList())
        {
            if (child is System.Text.Json.Nodes.JsonValue v && v.TryGetValue<string>(out var text) && IsUnit(text))
            {
                var (configuration, its) = Split(text);
                o[name] = configuration;
                scenario ??= its;
            }
            else if (child is System.Text.Json.Nodes.JsonObject values && values[Axis] is System.Text.Json.Nodes.JsonValue place && place.TryGetValue<string>(out var held) && values.All(p => p.Value is System.Text.Json.Nodes.JsonValue))
            {
                values.Remove(Axis);
                scenario ??= held;
            }
            else if (child is not null) InFile(child);
        }
        foreach (var (name, child) in o.Where(p => IsUnit(p.Key)).ToList())
        {
            o.Remove(name);
            o[FileName(name)] = child;
        }
        if (scenario is not null && !o.ContainsKey(Axis)) o[Axis] = scenario;
        return node;
    }

    /// <summary>
    /// What a hook, a script check or a compiled verifier is told of a unit: its configuration's name and its scenario
    /// (empty in an exam with one). Nothing else of a configuration: what it sets reaches a script as AUSPEX_PARAM_*.
    /// </summary>
    public static void Tell(IDictionary<string, string> env, string key)
    {
        var (configuration, scenario) = Split(key);
        env["AUSPEX_CONFIGURATION"] = configuration;
        env["AUSPEX_SCENARIO"] = scenario ?? "";
    }

    /// <summary>
    /// exam.json's `scenarios` as the stages the rest of the loader reads, each knowing its scenario, with the scenarios
    /// themselves. An exam that has `fixture` and `stages` at the top is returned as it is, with no scenario.
    /// </summary>
    public static ExamDef Expand(ExamDef def, Action<string, string> add, out List<Scenario> scenarios)
    {
        scenarios = [];
        foreach (var (stage, i) in (def.Stages ?? []).Select((s, i) => (s, i)))
            if (stage?.When is not null)
                add($"stages[{i}].when", "a stage has no `when` any more: a try goes through every stage of its scenario. Stages that are asked in different places are grouped under `scenarios`, "
                    + "each with its own `stages` (and `fixture`), in place of `stages` at the top; a stage for some configurations only is an exam of its own (docs/configuration.md)");
        if (def.Scenarios is null) return def;

        if (def.Fixture is not null) add("fixture", "an exam has `fixture` and `stages` at the top, or `scenarios`, each naming its own fixture; not both");
        if (def.Stages is not null) add("stages", "an exam has `fixture` and `stages` at the top, or `scenarios`, each holding its own stages; not both");
        if (def.Scenarios.Count == 0) add("scenarios", "at least one scenario is required; an exam with one may write `fixture` and `stages` at the top instead");
        var stages = new List<StageDef>();
        foreach (var (id, scenario) in def.Scenarios)
        {
            var at = $"scenarios.{id}";
            if (!Regex.IsMatch(id, "^[a-z0-9][a-z0-9._-]*$")) add(at, "a scenario is named in lowercase letters, digits, dots, hyphens and underscores");
            if (scenario is null) { add(at, "a scenario is an object: {fixture, about, stages}"); continue; }
            if (scenario.About is not null && string.IsNullOrWhiteSpace(scenario.About)) add($"{at}.about", "a sentence saying where this scenario's work is done, not an empty string");
            if (scenario.Fixture is null && def.Scenarios.Values.Any(s => s?.Fixture is not null)) add($"{at}.fixture", "required: every scenario names its fixture, since some do");
            if (scenario.Fixture is not null && !Regex.IsMatch(scenario.Fixture, "^[a-z0-9][a-z0-9-]*$")) add($"{at}.fixture", "a fixture is named by its directory under fixtures/: lowercase letters, digits and hyphens");
            if (scenario.Stages is null or { Count: 0 }) add($"{at}.stages", "at least one stage is required: a try in this scenario goes through them in order");
            foreach (var (stage, i) in (scenario.Stages ?? []).Select((s, i) => (s, i)))
            {
                if (stage is null) { add($"{at}.stages[{i}]", "a stage is an object, not null"); continue; }
                if (stage.When is not null) add($"{at}.stages[{i}].when", "a stage has no `when`: where it applies is the scenario it is listed in");
                stages.Add(stage with { Scenario = id, In = scenario.Fixture, At = $"{at}.stages[{i}]." });
            }
            scenarios.Add(new Scenario(id, scenario.About, scenario.Fixture, (scenario.Stages ?? []).Select(s => s?.Id).OfType<string>().ToList()));
        }
        return def with { Stages = stages };
    }
}
