using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Auspex;

/// <summary>
/// bank/&lt;exam&gt;/&lt;try id&gt;/met.json (met/1): each part of what a try met, by name, and the stages it was asked with their
/// own hashes (project/plans/whole-configurations-build.md, slice 0). A try is matched by this record, part by part, so
/// what moved can be said by name. Adopted is set on a try made before parts were recorded: when its record was given and
/// which parts could not be checked and were taken as they were that day. Start is the workspace the try started from,
/// recorded from slice 1 on.
/// </summary>
record Met(string Schema, SortedDictionary<string, string> Parts, List<Ref> Stages, string? Start = null, Adopted? Adopted = null)
{
    public const string SchemaName = "met/1";
}

/// <summary>How a try made before parts were recorded was given its record: the day, and the parts taken as they stood then rather than checked.</summary>
record Adopted(string On, List<string> Taken);

/// <summary>A part whose value is not what it was: its name, and its value then and now (null where it had none).</summary>
record MovedPart(string Part, string? Then, string? Now);

/// <summary>
/// The parts of what a try meets, and nothing else: who does the work, what it sets and lays, the fixture, the program,
/// the hooks, how its stages run and the stages themselves. Never the standard (checks, scripts, expected values,
/// roles), a reader's words (about, note, why, labels) or the conditions of a run, which the log entry keeps.
/// </summary>
static class Parts
{
    public const string Who = "who", Sets = "sets", Lays = "lays", FixtureSource = "fixture.source", FixtureBuilt = "fixture.built", FixtureServices = "fixture.services",
        Program = "program", Chained = "chained", Limits = "limits", Oracle = "oracle", NbRunner = "nb.runner", NbMounts = "nb.mounts", Stages = "stages";
    public static readonly string[] Hooks = ["hook.configuration.setup", "hook.configuration.teardown", "hook.try.setup", "hook.try.teardown"];

    /// <summary>The parts of a fixture, which a line names with the fixture's id.</summary>
    static bool OfFixture(string part) => part.StartsWith("fixture.");

    /// <summary>
    /// A stage's own hash: its id, its prompt and the bytes of its answer sheet, which is all of a stage the agent meets
    /// today. Whatever a stage gains later that the agent meets joins this, and nothing else (the user, 2026-12-05). The
    /// id is in it: the template can hand it to the model, and a stage that only looks like one taken out is another.
    /// </summary>
    public static string StageHash(string examDir, StageDef stage)
    {
        using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        sha.AppendData(Encoding.UTF8.GetBytes(stage.Id + "\0" + stage.Prompt + "\0"));
        if (stage.Oracle is not null && Path.Combine(examDir, stage.Oracle) is var sheet && File.Exists(sheet)) sha.AppendData(File.ReadAllBytes(sheet));
        return "sha256:" + Convert.ToHexStringLower(sha.GetHashAndReset());
    }

    /// <summary>Today's record for a configuration, by its key.</summary>
    public static Met Of(Exam exam, string key)
    {
        var c = exam.Configurations.Of(key)!;
        var a = exam.Assistants.First(v => v.Id == key);
        var stages = exam.StagesOf(key);
        var fixture = stages.Count > 0 ? exam.FixtureOf(stages[0]) : null;
        var parts = new SortedDictionary<string, string>(StringComparer.Ordinal) { [Who] = WhoOf(a) };
        if (SetsOf(exam, c, fixture) is { } sets) parts[Sets] = sets;
        if (LaysOf(exam, c, fixture) is { } lays) parts[Lays] = lays;
        if (fixture is not null)
        {
            parts[FixtureSource] = fixture.Hash;
            parts[FixtureBuilt] = Hash(JsonSerializer.Serialize(new { fixture.Id, fixture.Def.Source, fixture.Def.Stack, Image = fixture.Def.Image is { } image ? image with { Ask = null } : null }, Exam.JsonOptions));
            if (fixture.Def.Image?.Services is { } services && Path.Combine(fixture.Dir, services) is var dir && Directory.Exists(dir)) parts[FixtureServices] = Tree.Hash(dir, new HashSet<string>());
        }
        if (!a.IsVendor && Path.Combine(exam.Dir, Layout.ProgramTemplateFile) is var template && File.Exists(template)) parts[Program] = FileHash(template);
        var hooks = exam.Def.Hooks;
        foreach (var (part, script) in Hooks.Zip(new[] { hooks?.Configuration?.Setup, hooks?.Configuration?.Teardown, hooks?.Try?.Setup, hooks?.Try?.Teardown }))
            if (script is not null) parts[part] = FileHash(Path.Combine(exam.Dir, script));
        if (exam.Def.Nb?.Runner is { } runner && !a.IsAgent) parts[NbRunner] = FileHash(Path.Combine(exam.Dir, runner));
        foreach (var (part, value) in HowItRuns(exam.Def, a, stages.Any(s => s.Oracle is not null))) parts[part] = value;
        var refs = stages.Select(s => new Ref(s.Id!, exam.StageHashes[s.Id!])).ToList();
        parts[Stages] = StagesHash(refs);
        return new Met(Met.SchemaName, parts, refs);
    }

    /// <summary>Who does the work, as resolved: the agent and its version, nb's harness, the provider and model, and whether it runs bare or through Harbor.</summary>
    static string WhoOf(Assistant a)
    {
        var who = new JsonObject();
        foreach (var (field, value) in new[] { ("agent", a.Agent ?? Assistant.Nb), ("agent_version", a.AgentVersion), ("harness", a.Harness), ("provider", a.Provider), ("model", a.Model),
            ("route", a.IsAgent ? ConfigurationDef.Harbor : ConfigurationDef.Bare) })
            if (value is not null) who[field] = value;
        return Json(who);
    }

    /// <summary>
    /// Every text parameter declared, with what it resolves to in the configuration (a default counts). A secret is
    /// recorded by the variable that holds it, never its value. None when nothing is declared.
    /// </summary>
    static string? SetsOf(Exam exam, Configuration c, Fixture? fixture)
    {
        var declared = new SortedDictionary<string, ParamDef>(StringComparer.Ordinal);
        foreach (var (name, p) in fixture?.Def.Params ?? []) declared[name] = p;
        foreach (var (name, p) in exam.Def.Params ?? []) declared[name] = p;
        var given = declared.ToDictionary(d => d.Key, d => d.Value.Default);
        foreach (var (name, set) in c.Whole.Set) given[name] = set;
        var text = new JsonObject();
        foreach (var (name, p) in declared.Where(d => d.Value.Tree != true))
            text[name] = given[name] is not { } v ? null : p.Secret == true ? "$" + v : v.ToString();
        return text.Count == 0 ? null : Json(text);
    }

    /// <summary>
    /// What is laid over the checkout or handed over as a tree, in the order it is laid: the configuration's files along its chain (their
    /// identity, and where they land), then each tree parameter by name with its identity. An identity is a tree's content
    /// hash or git:&lt;rev&gt;[:&lt;paths&gt;], as a value's hash takes it, so nothing of the machine is in it. None when nothing is laid.
    /// </summary>
    static string? LaysOf(Exam exam, Configuration c, Fixture? fixture)
    {
        static string Identity(FilesSource f, string dir) =>
            (f.Git is not null ? f.GitIdentity() : Path.GetFullPath(Path.Combine(dir, f.Path!)) is var d && Directory.Exists(d) ? Tree.Hash(d, new HashSet<string> { ".git" }) : "missing:" + f.Path)
            + (f.To is null ? "" : "@" + f.To.Trim('/'));
        var lines = new List<string>();
        foreach (var (_, files) in c.Whole.Files) lines.Add($"files {Identity(files, exam.Dir)}");
        var trees = new SortedDictionary<string, (JsonNode? Given, string Dir)>(StringComparer.Ordinal);
        foreach (var (name, p) in fixture?.Def.Params ?? []) if (p.Tree == true) trees[name] = (p.Default, fixture!.Dir);
        foreach (var (name, p) in exam.Def.Params ?? []) if (p.Tree == true) trees[name] = (p.Default, exam.Dir);
        foreach (var (name, set) in c.Whole.Set)
            if (trees.ContainsKey(name)) trees[name] = (set, exam.Dir);
        foreach (var (name, (given, dir)) in trees)
            lines.Add($"tree {name} " + (given?.Deserialize<FilesSource>(Exam.JsonOptions) is { } t && (t.Path ?? t.Git) is not null ? Identity(t, dir) : "none"));
        return lines.Count == 0 ? null : Hash(string.Join("\n", lines));
    }

    /// <summary>
    /// The parts that are how the exam runs its stages, from a definition: whether they are chained, the limits through
    /// Harbor, the oracle where a stage has an answer sheet, and where a bare runner shows nb the checkout. The same for
    /// the exam as it stands and as it stood under exams-seen/, so a try made before parts were recorded reads these off its run.
    /// </summary>
    static IEnumerable<(string Part, string Value)> HowItRuns(ExamDef def, Assistant a, bool oracle)
    {
        yield return (Chained, def.Chained == true ? "true" : "false");
        if (a.IsAgent && def.Limits is { } limits) yield return (Limits, Json(limits));
        if (oracle && def.Oracle is { } o) yield return (Oracle, Json(o));
        if (!a.IsAgent && def.Nb?.Mounts is { } mounts) yield return (NbMounts, Json(mounts));
    }

    static string StagesHash(IEnumerable<Ref> stages) => Hash(string.Join("\n", stages.Select(s => $"{s.Id} {s.Hash}")));

    /// <summary>
    /// The parts that differ between a try's record and today's, each with both values. A record of an earlier met version
    /// is held only to the parts it has. Where the stages are not chained, then or now, the stages part has moved only when
    /// the try lacks a stage (<see cref="Lacking"/>): one taken out, or their order, moves nothing (slice 3).
    /// </summary>
    public static List<MovedPart> Moved(Met then, Met now, IReadOnlyList<KeptEntry>? kept = null) =>
        then.Parts.Keys.Union(now.Parts.Keys).Order(StringComparer.Ordinal)
            .Select(k => new MovedPart(k, then.Parts.GetValueOrDefault(k), now.Parts.GetValueOrDefault(k)))
            .Where(m => m.Then != m.Now && (m.Part == Stages && Apart(then, now) ? Lacking(then, now, kept).Count > 0 : Kept.Through(kept, m.Part, null, m.Then, m.Now) is null)).ToList();

    /// <summary>Whether each stage stands by itself in both records: neither is of a chained exam.</summary>
    public static bool Apart(Met then, Met now) => then.Parts.GetValueOrDefault(Chained) == "false" && now.Parts.GetValueOrDefault(Chained) == "false";

    /// <summary>
    /// The stages of today's record that the try's has not as they are now, by id and hash: added since, or changed. A
    /// stage whose change was kept (kept.json) is not lacking.
    /// </summary>
    public static List<Ref> Lacking(Met then, Met now, IReadOnlyList<KeptEntry>? kept = null) =>
        now.Stages.Where(s => !then.Stages.Any(t => t.Id == s.Id && Kept.Through(kept, Stages, s.Id, t.Hash, s.Hash) is not null)).ToList();

    /// <summary>The kept entries a record is matched through, when it matches only so: none when it matches by itself, or does not match.</summary>
    public static List<KeptEntry> Through(Met then, Met now, IReadOnlyList<KeptEntry>? kept)
    {
        if (kept is null || kept.Count == 0 || Moved(then, now, kept).Count > 0) return [];
        var through = new List<KeptEntry>();
        foreach (var m in Moved(then, now))
            if (m.Part == Stages && Apart(then, now))
                foreach (var s in Lacking(then, now))
                    through.AddRange(Kept.Through(kept, Stages, s.Id, then.Stages.First(t => t.Id == s.Id).Hash, s.Hash)!);
            else through.AddRange(Kept.Through(kept, m.Part, null, m.Then, m.Now)!);
        return through.Distinct().ToList();
    }

    /// <summary>
    /// A moved part as a line says it, by its name: a JSON part by the fields that differ, never the whole, and any
    /// other part by its two values shortened. A fixture's part names the fixture.
    /// </summary>
    public static string Describe(MovedPart m, string? fixture = null)
    {
        var name = OfFixture(m.Part) && fixture is not null ? $"{m.Part} of {fixture}" : m.Part;
        if (Parse(m.Then) is JsonObject then && Parse(m.Now) is JsonObject now)
        {
            var fields = then.Select(f => f.Key).Union(now.Select(f => f.Key)).Order(StringComparer.Ordinal)
                .Where(k => then[k]?.ToJsonString() != now[k]?.ToJsonString())
                .Select(k => $"{k}: {Said(then[k])} then, {Said(now[k])} now");
            return $"{name} changed ({string.Join("; ", fields)})";
        }
        return $"{name} changed ({Shown(m.Then)} then, {Shown(m.Now)} now)";
        static string Said(JsonNode? v) => v is null ? "none" : v is JsonValue s && s.TryGetValue<string>(out var text) ? text : v.ToJsonString();
        static string Shown(string? v) => v is null ? "none" : v.StartsWith("git:") && v.Length > 12 ? v[..12] : Bank.Short(v);
    }

    /// <summary>
    /// The stages part said by the stages. Chained: each no longer asked, each asked now that was not, each whose prompt or
    /// sheet changed, or only their order. Not chained: each stage the try lacks, added since or changed. Two hashes
    /// would tell a person nothing to act on.
    /// </summary>
    public static string DescribeStages(Met then, Met now, IReadOnlyList<KeptEntry>? kept = null)
    {
        var (was, isNow) = (then.Stages.ToDictionary(s => s.Id, s => s.Hash), now.Stages.ToDictionary(s => s.Id, s => s.Hash));
        // Not chained, a try is short of stages and nothing else of them matters: a whole try replaces it.
        if (Apart(then, now))
            return string.Join("; ", Lacking(then, now, kept).Select(s => was.ContainsKey(s.Id) ? $"lacks stage {s.Id} as it is now" : $"lacks stage {s.Id}"));
        var said = then.Stages.Where(s => !isNow.ContainsKey(s.Id)).Select(s => $"{s.Id} no longer asked")
            .Concat(now.Stages.Where(s => !was.ContainsKey(s.Id)).Select(s => $"{s.Id} asked now"))
            .Concat(now.Stages.Where(s => was.TryGetValue(s.Id, out var h) && h != s.Hash).Select(s => $"{s.Id} changed")).ToList();
        if (said.Count == 0) said.Add("their order changed");
        return $"{Stages} changed ({string.Join("; ", said)})";
    }

    static JsonNode? Parse(string? v)
    {
        if (v is null || !v.StartsWith('{')) return null;
        try { return JsonNode.Parse(v); } catch (JsonException) { return null; }
    }

    static string Json(object value) => JsonSerializer.Serialize(value, CompactOptions);
    static readonly JsonSerializerOptions CompactOptions = new(Exam.JsonOptions) { WriteIndented = false };
    static string Hash(string text) => "sha256:" + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
    static string FileHash(string file) => File.Exists(file) ? "sha256:" + Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(file))) : "missing";
}
