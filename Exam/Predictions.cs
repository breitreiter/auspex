using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Auspex;

// Predictions (plans/axes-build.md, slice 6; the word is the user's, 2026-11-25). A prediction is one statement, written
// before the tries are made: "if this configuration is run, this is what will change." It names one full configuration,
// what it is compared with, and the changes expected: each a check or a metric, and a direction. After the tries,
// auspex says how each change came out, a miss as plainly as a hit. Nothing is refused for having no prediction, and
// a prediction gates nothing. exams/<exam>/predictions/<name>.json, committed with the exam and in no hash.

/// <summary>One change a prediction expects: a check (it will hold in more or fewer stages of a try) or a metric (there will be more or less of it), and optionally why.</summary>
record ChangeDef(string? Check = null, string? Metric = null, string? Direction = null, string? Because = null);

/// <summary>
/// A prediction as its file holds it. Configuration and Against name configurations of the exam; without Against it
/// is the exam's baseline.
/// Changes are what it expects. Written is its author's and required: when the prediction was made, a date or a time in UTC.
/// Standard is auspex's pin, set once: each stage's standard when auspex first saw the prediction. Scenario is the one
/// scenario it is about, in an exam that has several; without one it is read across every scenario, by the same test as
/// a comparison read across them (the user, 2026-12-13; plans/reading-across-scenarios.md, To settle 1). A list of
/// scenarios is refused, and so is no scenario with a check some scenario does not ask.
/// </summary>
record PredictionDef(string? Configuration = null, string? Against = null, List<ChangeDef>? Changes = null, string? Note = null,
    string? Written = null, Dictionary<string, string>? Standard = null, string? Scenario = null);

/// <summary>
/// A prediction as loaded. Configuration and Against are its two configurations in the scenario it names, or in the first
/// when it names none; Pairs is each scenario it is read in, the one or every one.
/// </summary>
sealed record Prediction(string Name, PredictionDef Def, Configuration Configuration, Configuration Against, string File)
{
    public List<(Configuration Mine, Configuration Against)> Pairs { get; init; } = [(Configuration, Against)];

    /// <summary>Read across several scenarios: it names none, in an exam that has several.</summary>
    public bool Across => Pairs.Count > 1;

    /// <summary>What it is about, as the report names it: the unit's key in one scenario, the configuration's name across them.</summary>
    public string Key => Across ? Configuration.Name : Configuration.Key;
    public string AgainstKey => Across ? Against.Name : Against.Key;
    public string AgainstSaid => Across ? Against.Name : Against.Said;
}

static class Predictions
{
    public const string More = "more", Less = "less", Same = "same";
    /// <summary>The numbers a try gives that a prediction may be about, beside a check: each with what "more" of it means in words.</summary>
    public static readonly Dictionary<string, string> Metrics = new()
    {
        ["held"] = "correctness checks held", ["quality_held"] = "quality checks held", ["tool_calls"] = "tool calls", ["tokens"] = "tokens read",
    };

    public static string DirOf(Exam exam) => Path.Combine(exam.Dir, Layout.PredictionsDir);

    /// <summary>Every prediction of an exam, validated: each problem names its file and field and says what to change.</summary>
    public static List<Prediction> Load(string root, Exam exam, List<Problem> problems)
    {
        var dir = DirOf(exam);
        var predictions = new List<Prediction>();
        if (!Directory.Exists(dir)) return predictions;
        foreach (var file in Directory.GetFiles(dir, "*.json").Order(StringComparer.Ordinal))
        {
            var rel = Path.GetRelativePath(root, file);
            void Add(string field, string message) => problems.Add(new Problem(rel, field, message));
            var before = problems.Count;
            var name = Path.GetFileNameWithoutExtension(file);
            var set = exam.Configurations;
            if (!Regex.IsMatch(name, "^[a-z0-9][a-z0-9._-]*$")) Add("", "a prediction is named in lowercase letters, digits, dots, hyphens and underscores");
            PredictionDef? def;
            var json = File.ReadAllText(file);
            try { def = JsonSerializer.Deserialize<PredictionDef>(json, Exam.JsonOptions); }
            catch (JsonException e) { Add(JsonShape.Field(e), JsonShape.Said<PredictionDef>(e, json)); continue; }
            if (def is null) { Add("", "a prediction is an object: {configuration, changes}"); continue; }

            // One configuration, by its name, in one scenario or across every one.
            var scenarios = exam.Scenarios.Count > 0 ? exam.Scenarios.Select(x => x.Id).ToList() : null;
            if (scenarios is null && def.Scenario is not null) Add("scenario", "this exam has one scenario, which has no name");
            else if (scenarios is not null && def.Scenario is not null && !scenarios.Contains(def.Scenario)) Add("scenario", $"'{def.Scenario}' is not a scenario of this exam; declared: {string.Join(", ", scenarios)}");
            Configuration? Named(string field, string? given)
            {
                var found = given is null ? null : set.Of(Scenarios.Unit(given, scenarios is null ? null : def.Scenario ?? scenarios[0]));
                if (given is not null && found is null && !set.Wholes.ContainsKey(given))
                    Add(field, $"'{given}' is not a configuration of this exam ({string.Join(", ", set.Names)}); a prediction is about one configuration, named under \"configurations\" in exam.json");
                return found;
            }
            if (def.Configuration is null) Add("configuration", "required: the configuration this prediction is about, by its name");
            var configuration = Named("configuration", def.Configuration);
            // Compared with what it names, or with the exam's baseline.
            var against = Named("against", def.Against ?? exam.Baseline);
            if (configuration is not null && def.Against is null && exam.Baseline is null)
                Add("against", $"required: this exam names no baseline, so say the configuration {configuration.Name} is compared with");
            else if (configuration is not null && def.Against is null && exam.Baseline == configuration.Name)
                Add("against", $"required: {configuration.Name} is the exam's baseline, so say the configuration it is compared with");
            if (configuration is not null && against is not null && def.Against is not null && configuration.Key == against.Key) Add("against", "the same configuration the prediction is about");
            // When it was made is the author's to say, and required: it is what "before the tries" is measured against.
            if (def.Written is null) Add("written", "required: when this prediction was made, as a date (2026-11-24) or a time in UTC (2026-11-24T21:05Z)");
            else if (WrittenAt(def.Written) is null) Add("written", $"'{def.Written}' is not a date (2026-11-24) or a time in UTC (2026-11-24T21:05Z)");

            if (def.Changes is null or { Count: 0 }) Add("changes", "at least one is required: {\"check\": …, \"direction\": \"more\"|\"less\"} or {\"metric\": …, \"direction\": …}");
            foreach (var (p, i) in (def.Changes ?? []).Select((p, i) => (p, i)))
            {
                var at = $"changes[{i}]";
                if (p is null) { Add(at, "a change is an object: a check or a metric, and a direction"); continue; }
                if ((p.Check is null) == (p.Metric is null)) Add(at, "names one thing: a check, or a metric");
                if (p.Direction is not (More or Less or Same)) Add($"{at}.direction", $"\"{More}\" or \"{Less}\": which way it will move against {(def.Against ?? "the baseline")}, or \"{Same}\" for no change; a size is not asked for");
                if (p.Metric == "flagged_steps") Add($"{at}.metric", "flagged_steps went with friction in 0.9.0: name quality_held, or the check that asks what you meant (\"check\": \"<name>\")");
                else if (p.Metric == "duration") Add($"{at}.metric", "time is not compared (0.10.0): clock time depends on the machine and its load, which auspex does not hold equal; name tool_calls or tokens");
                else if (p.Metric is not null && !Metrics.ContainsKey(p.Metric)) Add($"{at}.metric", $"'{p.Metric}' is not a number a try gives; known: {string.Join(", ", Metrics.Keys)}");
                if (p.Metric == "quality_held" && exam.Grading.Quality is not { Count: > 0 }) Add($"{at}.metric", "the exam lists no check under grading.quality, so there is no quality check to hold");
                bool Asks(string key) => exam.StagesOf(key).Any(s => exam.ChecksFor(s).TryGetValue(p.Check!, out var check) && Standard.Applies(exam, check, key));
                if (p.Check is not null && configuration is not null && scenarios is not null && def.Scenario is null
                    && scenarios.Where(x => !Asks(Scenarios.Unit(configuration.Name, x))).ToList() is { Count: > 0 } missing)
                    Add($"{at}.check", $"'{p.Check}' is not asked in every scenario ({(missing.Count == scenarios.Count ? "in none" : $"not in {string.Join(", ", missing)}")}): name the scenario this prediction is about (\"scenario\"); one read over only the scenarios that ask it would be a list of scenarios, which a prediction is not");
                else if (p.Check is not null && configuration is not null && !Asks(configuration.Key))
                    Add($"{at}.check", $"'{p.Check}' is not a check any stage carries in {configuration.Name}");
                // A comparison counts only the checks both sides are asked (the user, 2026-12-13).
                else if (p.Check is not null && configuration is not null && against is not null
                    && (scenarios is not null && def.Scenario is null ? scenarios.Any(x => !Asks(Scenarios.Unit(against.Name, x))) : !Asks(against.Key)))
                    Add($"{at}.check", $"'{p.Check}' is not asked of {against.Name}, so the two cannot be compared on it: a comparison counts only the checks both sides are asked");
                if (p.Because is not null && string.IsNullOrWhiteSpace(p.Because)) Add($"{at}.because", "a sentence, not an empty string");
            }
            if (problems.Count == before)
                predictions.Add(new Prediction(name, def, configuration!, against!, file)
                {
                    Pairs = scenarios is null || def.Scenario is not null ? [(configuration!, against!)]
                        : scenarios.Select(x => (set.Of(Scenarios.Unit(configuration!.Name, x))!, set.Of(Scenarios.Unit(against!.Name, x))!)).ToList(),
                });
        }
        return predictions;
    }

    /// <summary>
    /// Pin a prediction: the standard it was made under, each stage's. Done once; a prediction already pinned is left
    /// as it is, since the pin is what a moved standard is measured against. When it was made is its author's (written),
    /// never set here. The file is rewritten with the field added and everything else as its author wrote it. False when it was pinned already.
    /// </summary>
    public static bool Stamp(Exam exam, Prediction prediction)
    {
        if (prediction.Def.Standard is not null) return false;
        var node = JsonNode.Parse(File.ReadAllText(prediction.File), documentOptions: new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true })!.AsObject();
        node["standard"] = new JsonObject(prediction.Pairs.SelectMany(p => exam.StagesOf(p.Mine.Key)).DistinctBy(s => s.Id).Select(s => KeyValuePair.Create(s.Id!, (JsonNode?)Standard.Hash(exam, s))));
        File.WriteAllText(prediction.File, node.ToJsonString(new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }) + "\n");
        return true;
    }

    /// <summary>When a prediction says it was made, or null when that is not a date or a time: a date alone is the end of that day, so a try made the same day counts as before it.</summary>
    public static DateTime? WrittenAt(string written)
    {
        try { return Answers.ParseAsOf(written); }
        catch (AuspexException) { return null; }
    }

    /// <summary>One change as a person would say it: what, which way, against what.</summary>
    public static string Said(ChangeDef p, Prediction c) =>
        (p.Direction == Same ? $"no change in {(p.Check is not null ? $"the stages {p.Check} holds in" : Metrics[p.Metric!])} against {c.AgainstSaid}" :
        (p.Check is not null ? $"{p.Check} to hold in {(p.Direction == More ? "more" : "fewer")} stages"
            : $"{(p.Direction == More ? "more" : "fewer")} {Metrics[p.Metric!]}")
        + $" than {c.AgainstSaid}") + (c.Across ? $", across {c.Pairs.Count} scenarios" : "");
}
