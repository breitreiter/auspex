using System.Text.RegularExpressions;

namespace Auspex;

/// <summary>A scenario as exam.json writes it: the fixture the work is done in, a sentence, and its stages in order.</summary>
record ScenarioDef(string? Fixture = null, string? About = null, List<StageDef?>? Stages = null);

/// <summary>A scenario, loaded: where a try runs and the stages asked there. An exam with one has none by name.</summary>
record Scenario(string Id, string? About, string? Fixture, List<string> Stages);

/// <summary>
/// An exam's scenarios (plans/whole-configurations.md, "A scenario"; built per plans/whole-configurations-build-5.md):
/// its stages grouped by where a try runs. A try is one configuration in one scenario, once through that scenario's
/// stages; every configuration runs in every scenario, and nothing is compared along them. Until axes go (slice 6) the
/// rest of the code is handed what it already understands: an axis named <see cref="Axis"/>, first, whose values are the
/// scenarios, and each stage applying where it holds its own. So a unit's key (Assistant.Id) is
/// `scenario=&lt;id&gt;,&lt;the configuration's key&gt;`, which no file and no answer carries: <see cref="Split"/> and
/// <see cref="Unit"/> are the two that know, and every edge that writes or says a key goes through them.
/// </summary>
static class Scenarios
{
    /// <summary>The reserved axis the scenarios are carried as inside the code. No author may name an axis so.</summary>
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
    /// How a key in a file of this exam is read into a unit: with the scenario the file names beside it; or, for a file
    /// from before scenarios in an exam that has them now, by the one term whose axis is not declared today and whose
    /// value is a scenario's id (`repository=fetchcli,assistant=qwen` is `assistant=qwen` in fetchcli). Anything else is
    /// left as it is, which nothing declared now answers to. Read from exam.json as written, since this is asked
    /// before the exam is loaded.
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
        HashSet<string> scenarios = [], axes = [];
        try
        {
            var def = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(file));
            scenarios = [.. (def?["scenarios"] as System.Text.Json.Nodes.JsonObject ?? []).Select(s => s.Key)];
            axes = [.. (def?["axes"] as System.Text.Json.Nodes.JsonObject ?? []).Select(a => a.Key)];
        }
        catch (Exception e) when (e is IOException or System.Text.Json.JsonException) { }
        return (key, scenario) =>
        {
            if (key is null) return key!;
            if (scenario is not null) return Unit(key, scenario);
            if (scenarios.Count == 0 || key.StartsWith(Axis + "=", StringComparison.Ordinal)) return key;
            var terms = key.Split(',').Select(t => t.Split('=', 2)).ToList();
            var places = terms.Where(t => t.Length == 2 && !axes.Contains(t[0]) && scenarios.Contains(t[1])).ToList();
            return places.Count == 1 && terms.Count > 1 ? Unit(string.Join(",", terms.Where(t => t != places[0]).Select(t => string.Join("=", t))), places[0][1]) : key;
        };
    }

    /// <summary>A unit as a person reads it: the configuration (its name, or its key spelled out), then the scenario.</summary>
    public static string Said(string configuration, string? scenario) => scenario is null ? configuration : $"{configuration} in {scenario}";

    /// <summary>
    /// A report or an answer as its file or its reader holds it. The records auspex computes with carry a unit's key as
    /// one string; here every object that names a unit names the configuration's own key and, beside it, `scenario`.
    /// A unit's key that is a property's name, or one of a list of names, becomes `&lt;configuration&gt;@&lt;scenario&gt;`; a
    /// dictionary of values (`values`, `holding`) loses its scenario to the object that holds it. Nothing is changed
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
    /// What a hook, a script check or a compiled verifier is told of a unit: its configuration's key, its scenario (empty
    /// in an exam with one), and the value on each axis. The scenario is never said as an axis.
    /// </summary>
    public static void Tell(IDictionary<string, string> env, string key, IEnumerable<KeyValuePair<string, string>> values)
    {
        var (configuration, scenario) = Split(key);
        env["AUSPEX_CONFIGURATION"] = configuration;
        env["AUSPEX_SCENARIO"] = scenario ?? "";
        foreach (var (axis, value) in values.Where(v => v.Key != Axis)) env["AUSPEX_AXIS_" + axis.ToUpperInvariant().Replace('-', '_')] = value;
    }

    /// <summary>
    /// exam.json's `scenarios` as the stages and axes the rest of the loader reads, with the scenarios themselves. An exam
    /// that has `fixture` and `stages` at the top is returned as it is, with no scenario.
    /// </summary>
    public static ExamDef Expand(ExamDef def, Action<string, string> add, out List<Scenario> scenarios)
    {
        scenarios = [];
        if (def.Axes?.ContainsKey(Axis) == true)
            add($"axes.{Axis}", "'scenario' is auspex's own word, for where a try runs (exam.json's `scenarios`); an axis needs another name");
        // The two forms scenarios replaced, each said with what it becomes.
        foreach (var (axis, axisDef) in def.Axes ?? [])
            foreach (var (value, valueDef) in axisDef?.Values ?? [])
                if (valueDef?.Fixture is not null)
                    add($"axes.{axis}.values.{value}.fixture", $"a value names no fixture any more: where a try runs is a scenario. Remove axis '{axis}' and write `scenarios`, one for each of its values: "
                        + $"\"{value}\": {{\"fixture\": \"{valueDef.Fixture}\", \"stages\": [the stages that had `when: {axis} = {value}`]}}. Every configuration then runs in every scenario (docs/configuration.md)");
        foreach (var (stage, i) in (def.Stages ?? []).Select((s, i) => (s, i)))
            if (stage?.When is not null)
                add($"stages[{i}].when", "a stage has no `when` any more: a try goes through every stage of its scenario. Stages that are asked in different places are grouped under `scenarios`, "
                    + "each with its own `stages` (and `fixture`), in place of `stages` at the top; a stage for some configurations only is an exam of its own (docs/configuration.md)");
        if (def.Scenarios is null) return def;

        if (def.Fixture is not null) add("fixture", "an exam has `fixture` and `stages` at the top, or `scenarios`, each naming its own fixture; not both");
        if (def.Stages is not null) add("stages", "an exam has `fixture` and `stages` at the top, or `scenarios`, each holding its own stages; not both");
        if (def.Scenarios.Count == 0) add("scenarios", "at least one scenario is required; an exam with one may write `fixture` and `stages` at the top instead");
        var stages = new List<StageDef>();
        var values = new Dictionary<string, ValueDef?>();
        foreach (var (id, scenario) in def.Scenarios)
        {
            var at = $"scenarios.{id}";
            if (!Regex.IsMatch(id, "^[a-z0-9][a-z0-9._-]*$")) add(at, "a scenario is named in lowercase letters, digits, dots, hyphens and underscores");
            if (scenario is null) { add(at, "a scenario is an object: {fixture, about, stages}"); continue; }
            if (scenario.About is not null && string.IsNullOrWhiteSpace(scenario.About)) add($"{at}.about", "a sentence saying where this scenario's work is done, not an empty string");
            if (scenario.Fixture is null && def.Scenarios.Values.Any(s => s?.Fixture is not null)) add($"{at}.fixture", "required: every scenario names its fixture, since some do");
            if (scenario.Stages is null or { Count: 0 }) add($"{at}.stages", "at least one stage is required: a try in this scenario goes through them in order");
            foreach (var (stage, i) in (scenario.Stages ?? []).Select((s, i) => (s, i)))
            {
                if (stage is null) { add($"{at}.stages[{i}]", "a stage is an object, not null"); continue; }
                if (stage.When is not null) add($"{at}.stages[{i}].when", "a stage has no `when`: where it applies is the scenario it is listed in");
                stages.Add(stage with { When = $"{Axis} = {id}", At = $"{at}.stages[{i}]." });
            }
            values[id] = new ValueDef(Note: scenario.About ?? $"the scenario {id}", Fixture: scenario.Fixture);
            scenarios.Add(new Scenario(id, scenario.About, scenario.Fixture, (scenario.Stages ?? []).Select(s => s?.Id).OfType<string>().ToList()));
        }
        var axes = def.Axes is null ? null
            : new[] { KeyValuePair.Create(Axis, (AxisDef?)new AxisDef("where a try runs: the fixture and the stages asked there", Values: values)) }
                .Concat(def.Axes.Where(a => a.Key != Axis).Select(a => KeyValuePair.Create(a.Key, (AxisDef?)a.Value))).ToDictionary(a => a.Key, a => a.Value!);
        return def with { Stages = stages, Axes = axes };
    }
}
