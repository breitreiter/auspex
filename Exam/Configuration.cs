using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Auspex;

// Configurations, whole (project/plans/whole-configurations.md; built per project/plans/whole-configurations-build-6.md).
// An exam names each configuration it runs: who does the work, what it sets and the files it lays, under one name, with
// labels to find it by. A try is one configuration in one scenario. There are no axes and no values, nothing is live,
// and a configuration is never made out of a key.

/// <summary>
/// A parameter the base declares, in fixture.json or (for the program template) exam.json: the only names a configuration may
/// set. Text unless Tree, which is a directory of files. Secret is passed by name and kept out of the bank.
/// </summary>
record ParamDef(JsonNode? Default = null, bool? Tree = null, bool? Secret = null, string? About = null);

/// <summary>A tree of files a configuration lays: a directory under the exam, or a git revision and optionally paths in it. To is where an overlay lands in the checkout.</summary>
record FilesSource(string? Path = null, string? Git = null, string? Rev = null, List<string>? Paths = null, string? To = null)
{
    /// <summary>A git source's identity, which its revision and paths fix: git:&lt;rev&gt;, then :&lt;paths, sorted, comma-separated&gt; for a subset. A directory's is its content hash.</summary>
    /// <summary>
    /// A full commit id, the only revision that is a pin: under a branch, a tag or an abbreviation the content can move
    /// while the identity (git:&lt;rev&gt;) stays, and nothing goes stale.
    /// </summary>
    public static bool IsCommitId(string rev) => rev.Length is 40 or 64 && rev.All(c => c is >= '0' and <= '9' or >= 'a' and <= 'f');

    public static string NotACommitId(string rev) => $"a full commit id (40 hexadecimal characters), not {rev}: a branch, a tag or a short id can come to mean other content under the same name. `git rev-parse {rev}^{{commit}}` in the repository gives it";

    public string GitIdentity() => $"git:{Rev}{(Paths is null ? "" : ":" + string.Join(",", Paths.Order(StringComparer.Ordinal)))}";
}

/// <summary>
/// A configuration as exam.json writes it. From names another, whose everything this one starts with. Agent to Harness
/// say who does the work; Set names parameters the exam or its fixtures declare; Files is laid over the checkout. Note
/// says what it changes, Why what it is there for, Labels are for finding it, and Was lists the names it had before (a rename, 2026-12-10) and the keys it had under axes:
/// all four are for a reader and no part of its identity. Live is read only to be refused.
/// </summary>
record ConfigurationDef(string? From = null, string? Note = null, string? Why = null, Dictionary<string, JsonNode?>? Labels = null, Dictionary<string, JsonNode?>? Set = null, FilesSource? Files = null,
    string? Agent = null, string? AgentVersion = null, string? Route = null, string? Model = null, string? Provider = null, string? Harness = null, List<string>? Was = null, JsonNode? Live = null)
{
    public const string Bare = "bare", Harbor = "harbor";

    /// <summary>The fields that say who does the work, with what this configuration gives each.</summary>
    public IEnumerable<(string Key, string? Value)> Who() =>
        [("agent", Agent), ("agent_version", AgentVersion), ("route", Route), ("model", Model), ("provider", Provider), ("harness", Harness)];
}

/// <summary>
/// A configuration resolved along its chain of `from`: who does the work field by field, what it sets name by name, the
/// files laid in the order of the chain (each with the configuration that lays it), its labels key by key. Hash is its
/// identity: what it resolves to, by content, and nothing a reader typed for another reader.
/// </summary>
sealed record Whole(string Name, string? From, IReadOnlyList<string> Chain, IReadOnlyDictionary<string, string> Who, IReadOnlyDictionary<string, JsonNode?> Set,
    IReadOnlyList<(string Of, FilesSource Files)> Files, Dictionary<string, List<string>> Labels, string? Note, string? Why, string Hash)
{
    public string? Agent => Who.GetValueOrDefault("agent");
    public string? Route => Who.GetValueOrDefault("route");
}

/// <summary>One configuration in one scenario: what a try ran as, and where. Scenario is null in an exam with one.</summary>
sealed record Configuration(string Name, string? Scenario, Whole Whole)
{
    /// <summary>The unit's one string inside the code (<see cref="Scenarios.Unit"/>); a file names the two apart.</summary>
    public string Key => Scenarios.Unit(Name, Scenario);
    /// <summary>As a sentence names it: its name, and the scenario it is run in.</summary>
    public string Said => Scenarios.Said(Name, Scenario);
    public string Hash => Whole.Hash;
}

/// <summary>A check's condition: every term must hold. A term is `configuration = name` or `scenario = id`, or either with !=.</summary>
sealed record When(IReadOnlyList<(string What, bool Not, string Value)> Terms)
{
    public const string Configuration = "configuration", Scenario = "scenario";

    public bool Holds(Configuration c) => Terms.All(t => ((t.What == Scenario ? c.Scenario : c.Name) == t.Value) != t.Not);

    /// <summary>Parse `configuration = name [and scenario != id …]`, or say what is wrong with it.</summary>
    public static When? Parse(string text, out string? problem)
    {
        problem = null;
        var terms = new List<(string, bool, string)>();
        foreach (var part in Regex.Split(text.Trim(), @"\s+and\s+"))
        {
            var m = Regex.Match(part, @"^([a-z][a-z0-9_-]*)\s*(!=|=)\s*([A-Za-z0-9][A-Za-z0-9._-]*)$");
            if (!m.Success)
            {
                problem = Regex.IsMatch(part, "[<>]")
                    ? $"'{part}': only = and != are understood; a configuration or a scenario is a name, not a number to compare"
                    : $"'{part}' is not a condition; write `configuration = <name>` or `scenario = <id>` (or either with !=), joined by `and`";
                return null;
            }
            terms.Add((m.Groups[1].Value, m.Groups[2].Value == "!=", m.Groups[3].Value));
        }
        return new When(terms);
    }
}

/// <summary>An exam's configurations, loaded: each as written and resolved, and the units, each configuration in each scenario.</summary>
sealed class ConfigurationSet
{
    /// <summary>Each configuration as exam.json writes it, in the order it is written.</summary>
    public required Dictionary<string, ConfigurationDef> Def { get; init; }
    /// <summary>Each configuration resolved along its chain, by name.</summary>
    public required Dictionary<string, Whole> Wholes { get; init; }
    /// <summary>Every configuration in every scenario, scenario by scenario in the order each is declared.</summary>
    public required List<Configuration> Units { get; init; }

    public IEnumerable<string> Names => Def.Keys;

    /// <summary>The unit a key spells, or null when the exam declares no such configuration, or no such scenario.</summary>
    public Configuration? Of(string key) => Units.FirstOrDefault(c => c.Key == key);

    /// <summary>A configuration in each scenario, by its name.</summary>
    public List<Configuration> Named(string name) => Units.Where(c => c.Name == name).ToList();

    /// <summary>The files a configuration lays over the checkout, in the order of its chain.</summary>
    public List<(string Dir, string? To)> Overlays(Configuration c, string examDir) =>
        c.Whole.Files.Select(f => (DirOf(f.Files, examDir, $"configuration {f.Of}"), f.Files.To)).ToList();

    /// <summary>
    /// Where a tree of files is on this machine: a directory beside the exam (or, for a fixture's default, the fixture),
    /// or a git revision fetched under the repository root (<see cref="GitFiles"/>), which is two levels above either.
    /// </summary>
    static string DirOf(FilesSource files, string dir, string what) => files.Git is not null
        ? GitFiles.Fetch(Path.GetDirectoryName(Path.GetDirectoryName(Path.GetFullPath(dir)))!, files, what)
        : Path.GetFullPath(Path.Combine(dir, files.Path!));

    /// <summary>
    /// Every parameter declared, as a configuration has it: the declared default, or what it sets. Text as it is; a
    /// tree as the directory's path on the host; a secret as the value of the variable it names.
    /// </summary>
    public Dictionary<string, string> Params(Configuration c, ExamDef def, Fixture? fixture, string examDir)
    {
        var result = new Dictionary<string, string>();
        void Give(string name, ParamDef declared, JsonNode? given, string dir) => result[name] =
            given is null ? ""
            : declared.Tree == true ? given.Deserialize<FilesSource>(Exam.JsonOptions) is { } tree && (tree.Path ?? tree.Git) is not null ? DirOf(tree, dir, $"parameter {name}") : ""
            : declared.Secret == true ? Environment.GetEnvironmentVariable(given.ToString()) ?? ""
            : given.ToString();
        foreach (var (name, declared) in fixture?.Def.Params ?? []) Give(name, declared, declared.Default, fixture!.Dir);
        foreach (var (name, declared) in def.Params ?? []) Give(name, declared, declared.Default, examDir);
        foreach (var (name, given) in c.Whole.Set)
            Give(name, def.Params?.GetValueOrDefault(name) ?? fixture!.Def.Params![name], given, examDir);
        return result;
    }

    /// <summary>Who does the work in a configuration, in words derived from what it resolves to: the agent at its version on its model, or nb on its provider.</summary>
    public string Who(string name)
    {
        var a = AssistantOf(Wholes[name], name);
        // A model named as its provider is ("Mock", "mock") is said once.
        var model = a.Model is null || string.Equals(a.Model, a.Provider, StringComparison.OrdinalIgnoreCase) ? "" : $" {a.Model}";
        return a.IsVendor ? $"{a.Agent} {a.AgentVersion} on {a.Model}" : $"nb on {a.Provider}{model}{(a.IsAgent ? " through Harbor" : "")}";
    }

    /// <summary>
    /// What a configuration says, in words derived from its definition and never typed: who does the work, what it sets
    /// and where it lays files, and what it was made from. For wherever a configuration is named, so it is never opaque.
    /// </summary>
    public string Says(string name)
    {
        var w = Wholes[name];
        var who = Who(name);
        var own = Def[name];
        var parts = new List<string>();
        if (w.From is null) parts.Add(who);
        else
        {
            var changed = own.Who().Where(f => f.Value is not null).Select(f => f.Key).ToList();
            parts.Add($"from {w.From}" + (changed.Count > 0 ? $", with {who}" : ""));
        }
        var (set, files) = w.From is null ? (w.Set.Keys.ToList(), w.Files.Select(f => f.Files).ToList()) : ((own.Set ?? []).Where(k => k.Value is not null).Select(k => k.Key).ToList(), own.Files is null ? [] : [own.Files]);
        if (set.Count > 0) parts.Add($"sets {string.Join(", ", set)}");
        if ((own.Set ?? []).Where(k => k.Value is null).Select(k => k.Key).ToList() is { Count: > 0 } back) parts.Add($"takes back {string.Join(", ", back)}");
        foreach (var f in files) parts.Add($"lays files {(f.To is null ? "over the checkout" : $"under {f.To.Trim('/')}/")}");
        return string.Join("; ", parts);
    }

    /// <summary>What two configurations say differently, from their definitions resolved: who does the work field by field, each parameter set, the files laid.</summary>
    public List<string> Differs(string one, string other)
    {
        var (a, b) = (Wholes[one], Wholes[other]);
        var said = new List<string>();
        foreach (var field in a.Who.Keys.Union(b.Who.Keys).Order(StringComparer.Ordinal))
            if (a.Who.GetValueOrDefault(field) != b.Who.GetValueOrDefault(field)) said.Add($"{field}: {a.Who.GetValueOrDefault(field) ?? "none"} against {b.Who.GetValueOrDefault(field) ?? "none"}");
        foreach (var name in a.Set.Keys.Union(b.Set.Keys).Order(StringComparer.Ordinal))
            if (a.Set.GetValueOrDefault(name)?.ToJsonString() != b.Set.GetValueOrDefault(name)?.ToJsonString()) said.Add($"{name}: {Given(a.Set.GetValueOrDefault(name))} against {Given(b.Set.GetValueOrDefault(name))}");
        // A parameter as one side has it: text as it is, a tree by where it comes from, and "not set" where it is at its default.
        static string Given(JsonNode? v) => v is null ? "not set" : v is JsonValue ? v.ToString() : v.Deserialize<FilesSource>(Exam.JsonOptions) is { } f ? f.Git is not null ? f.GitIdentity() : f.Path ?? "a tree" : "a tree";
        string Laid(Whole w) => string.Join("\n", w.Files.Select(f => f.Files.ToString()));
        if (Laid(a) != Laid(b)) said.Add($"lays {(a.Files.Count == 0 ? "no files" : Count(a.Files.Count))} against {(b.Files.Count == 0 ? "no files" : Count(b.Files.Count))}");
        return said;
        static string Count(int n) => n == 1 ? "1 tree of files" : $"{n} trees of files";
    }

    const string ConfigurationName = "^[a-z0-9][a-z0-9._-]*$", ParamName = "^[A-Za-z_][A-Za-z0-9_]*$";

    /// <summary>
    /// Validate the configurations and resolve each along its chain. Every refusal names its field in exam.json and says
    /// what to change. Returns null when anything is wrong.
    /// </summary>
    public static ConfigurationSet? Load(ExamDef def, string root, string dir, List<StageDef> stages, List<Scenario> scenarios, Dictionary<string, Fixture> fixtures, Action<string, string> add)
    {
        var problems = 0;
        void Add(string field, string message) { problems++; add(field, message); }
        var written = new Dictionary<string, ConfigurationDef>();
        if (def.Configurations is null or { Count: 0 }) Add("configurations", "at least one configuration is required: who does the work, under a name");

        foreach (var (name, node) in def.Configurations ?? [])
        {
            var at = $"configurations.{name}";
            if (!Regex.IsMatch(name, ConfigurationName)) Add(at, "a configuration is named in lowercase letters, digits, dots, hyphens and underscores");
            if (node is not { } c) { Add(at, "a configuration is an object: who does the work ({agent, agent_version, model}, or for nb {provider, model}), or {from, …} with what it changes"); continue; }
            written[name] = c;
            if (c.Live is not null) Add($"{at}.live", "nothing is live any more: auspex cannot know what ships today. A label, if you want one (\"labels\": {\"live\": \"yes\"}); what a configuration is compared with is what it was made `from`");
            if (c.Note is not null && string.IsNullOrWhiteSpace(c.Note)) Add($"{at}.note", "a sentence saying what this configuration changes, not an empty string");
            if (c.Why is not null && string.IsNullOrWhiteSpace(c.Why)) Add($"{at}.why", "a sentence saying what this configuration is there for, not an empty string");
            if (c.From is not null && string.IsNullOrWhiteSpace(c.Note)) Add($"{at}.note", $"required: a sentence saying what this configuration changes from '{c.From}'. It is what `auspex build` holds the measured change against");
            if (c.Route is not null and not ConfigurationDef.Bare and not ConfigurationDef.Harbor) Add($"{at}.route", $"'{c.Route}' is not a route; known: {ConfigurationDef.Bare}, {ConfigurationDef.Harbor}");
            Labels.Validate(c.Labels, (field, message) => Add($"{at}.{field}", message));
            foreach (var was in c.Was ?? [])
            {
                if (string.IsNullOrWhiteSpace(was)) Add($"{at}.was", "a name or a key this configuration had before, so that tries made then are read as its own; not an empty string");
            }
            ValidateFiles(c.Files, dir, $"{at}.files", Add);
        }
        foreach (var group in written.SelectMany(c => (c.Value.Was ?? []).Select(w => (Was: w, c.Key))).GroupBy(w => w.Was).Where(g => g.Count() > 1))
            Add($"configurations.{group.Last().Key}.was", $"'{group.Key}' is also what '{group.First().Key}' was; a try made then is one configuration's");

        foreach (var (name, c) in written)
            foreach (var was in (c.Was ?? []).Where(written.ContainsKey))
                Add($"configurations.{name}.was", $"'{was}' is a configuration of this exam now, so its tries are its own; `was` lists a name nothing is declared under any more");

        // The chain of `from`: each names a configuration, and none comes back to itself.
        var chains = new Dictionary<string, List<string>>();
        foreach (var (name, c) in written)
        {
            var chain = new List<string> { name };
            for (var at = c; at.From is { } from; at = written[from])
            {
                if (!written.ContainsKey(from)) { Add($"configurations.{chain[^1]}.from", $"'{from}' is not a configuration of this exam; declared: {string.Join(", ", written.Keys)}"); chain.Clear(); break; }
                if (chain.Contains(from)) { Add($"configurations.{name}.from", $"comes back to itself: {string.Join(" from ", chain)} from {from}"); chain.Clear(); break; }
                chain.Add(from);
            }
            if (chain.Count > 0) { chain.Reverse(); chains[name] = chain; }
        }
        if (problems > 0) return null;

        // A configuration sets only parameters the exam or its fixtures declare, in the shape declared, in every scenario it runs in.
        var bases = scenarios.Count > 0 ? scenarios.Select(s => s.Fixture).Distinct().ToList() : [def.Fixture];
        foreach (var (name, c) in written)
            foreach (var (param, given) in c.Set ?? [])
            {
                var at = $"configurations.{name}.set.{param}";
                if (!Regex.IsMatch(param, ParamName)) { Add(at, "a parameter is named like an environment variable"); continue; }
                foreach (var fixtureId in bases)
                {
                    var declared = def.Params?.GetValueOrDefault(param) ?? (fixtureId is null ? null : fixtures.GetValueOrDefault(fixtureId)?.Def.Params?.GetValueOrDefault(param));
                    if (declared is null)
                    {
                        Add(at, $"not a parameter that is declared; declare it under params in {(fixtureId is null ? "exam.json" : $"fixtures/{fixtureId}/fixture.json, or in exam.json if the program template reads it")}");
                        break;
                    }
                    if (given is null) { if (c.From is null) Add(at, "null takes back what the configuration this one was made `from` sets; this one was made from nothing, so leave the parameter out"); break; }
                    if (ShapeProblem(declared, given, dir) is { } shape) { Add(at, shape); break; }
                }
            }
        if (bases.All(f => f is null) && written.Values.Any(c => c.Files is not null))
            Add("fixture", "required: a configuration's files are laid over a checkout, and this exam has none");
        if (problems > 0) return null;

        var wholes = new Dictionary<string, Whole>();
        foreach (var (name, chain) in chains)
        {
            var who = new Dictionary<string, string>();
            var set = new SortedDictionary<string, JsonNode?>(StringComparer.Ordinal);
            var files = new List<(string, FilesSource)>();
            foreach (var link in chain)
            {
                foreach (var (field, value) in written[link].Who()) if (value is not null) who[field] = value;
                // null takes back what an earlier link of the chain set: the parameter is at its declared default again.
                foreach (var (param, given) in written[link].Set ?? []) { if (given is null) set.Remove(param); else set[param] = given; }
                if (written[link].Files is { } laid) files.Add((link, laid));
            }
            var own = written[name];
            wholes[name] = new Whole(name, own.From, chain, who, set, files, Labels.Merge(chain.Select(l => written[l].Labels).ToArray()), own.Note, own.Why, HashOf(dir, who, set, files));
        }
        foreach (var group in wholes.Values.GroupBy(w => w.Hash).Where(g => g.Count() > 1))
            Add($"configurations.{group.Last().Name}", $"resolves to the same thing as '{group.First().Name}': the same who, parameters and files. A configuration has one name; a label tells two readings of it apart");

        var places = scenarios.Count > 0 ? scenarios.Select(s => (string?)s.Id).ToList() : [null];
        var units = places.SelectMany(s => wholes.Values.Select(w => new Configuration(w.Name, s, w))).ToList();
        return problems > 0 ? null : new ConfigurationSet { Def = written, Wholes = wholes, Units = units };
    }

    static void ValidateFiles(FilesSource? files, string dir, string at, Action<string, string> add)
    {
        switch (files)
        {
            case null: return;
            case { Path: not null, Git: not null }: add(at, "path or git, not both"); break;
            case { Path: { } p } when Path.IsPathRooted(p) || p.Replace('\\', '/').Split('/').Contains(".."): add($"{at}.path", "a directory inside the exam, relative to it"); break;
            case { Path: { } p } when !Directory.Exists(Path.Combine(dir, p)): add($"{at}.path", $"no such directory in the exam: {p}"); break;
            case { Path: not null, Paths: not null }: add($"{at}.paths", "goes with git: a directory names the directory it means"); break;
            case { Git: not null, Rev: null or "" }: add($"{at}.rev", "required with git: a value's files are pinned to a revision"); break;
            case { Git: not null, Rev: { } rev } when !FilesSource.IsCommitId(rev): add($"{at}.rev", FilesSource.NotACommitId(rev)); break;
            case { Path: null, Git: null }: add(at, "expects {path} or {git, rev}"); break;
            case { Paths: { } paths }:
                if (paths.Count == 0) add($"{at}.paths", "a non-empty list, or absent for the whole revision");
                foreach (var path in paths)
                    if (string.IsNullOrWhiteSpace(path) || Path.IsPathRooted(path) || path.Replace('\\', '/').Split('/').Contains(".."))
                        add($"{at}.paths", $"'{path}' is not a path inside the repository: relative, without ..");
                break;
        }
        // Refusal 1: an overlay stays inside the checkout. The answer key (checks, answer sheets) lives outside it.
        if (files.To is { } to && (string.IsNullOrWhiteSpace(to) || Path.IsPathRooted(to) || to.Replace('\\', '/').Split('/').Any(s => s is ".." or ".git")))
            add($"{at}.to", "a directory inside the checkout, relative to it, without .. or .git");
    }

    /// <summary>Whether what a value gives a parameter is what the base declared it to be: text, or for a tree a directory or a git revision.</summary>
    static string? ShapeProblem(ParamDef declared, JsonNode? given, string dir)
    {
        if (declared.Tree == true)
        {
            FilesSource? files;
            try { files = given.Deserialize<FilesSource>(Exam.JsonOptions); }
            catch (JsonException) { files = null; }
            if (given is not JsonObject || files is null) return "declared as a tree: expects {path} or {git, rev}";
            string? problem = null;
            ValidateFiles(files with { To = null }, dir, "", (field, message) => problem ??= (field.TrimStart('.') is { Length: > 0 } f ? f + ": " : "") + message);
            return problem ?? (files.To is null ? null : "to goes with files: where a tree parameter lands is the base's business");
        }
        return given is JsonValue ? null : "declared as text: expects a string, a number or true/false";
    }


    /// <summary>A configuration's identity: who does the work, what it sets, and its files by content in the order laid. Nothing typed for a reader.</summary>
    static string HashOf(string dir, IReadOnlyDictionary<string, string> who, IReadOnlyDictionary<string, JsonNode?> set, IReadOnlyList<(string Of, FilesSource Files)> files)
    {
        string Identity(FilesSource f) => (f.Git is not null ? f.GitIdentity() : Tree.Hash(Path.GetFullPath(Path.Combine(dir, f.Path!)), new HashSet<string> { ".git" })) + (f.To is null ? "" : "@" + f.To.Trim('/'));
        var parts = new List<string>();
        foreach (var (name, given) in set)
            parts.Add($"set {name}=" + (given is JsonObject ? Identity(given.Deserialize<FilesSource>(Exam.JsonOptions)!) : given?.ToJsonString() ?? "null"));
        foreach (var (key, given) in who.OrderBy(k => k.Key, StringComparer.Ordinal)) parts.Add($"{key}={given}");
        foreach (var (_, laid) in files) parts.Add("files=" + Identity(laid));
        return "sha256:" + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("\n", parts))));
    }

    /// <summary>
    /// Who does the work in a configuration, as the runner knows it. The route says bare or through Harbor; without one,
    /// a vendor agent goes through Harbor and nb runs bare. Id is the unit's key.
    /// </summary>
    public Assistant AssistantOf(Configuration c) => AssistantOf(c.Whole, c.Key);

    static Assistant AssistantOf(Whole w, string id)
    {
        string? Pick(string field) => w.Who.GetValueOrDefault(field);
        var (agent, route) = (w.Agent, w.Route);
        var vendor = agent is not null && agent != Assistant.Nb;
        var bare = !vendor && route != ConfigurationDef.Harbor;
        return new Assistant(id, bare ? Assistant.Nb : null, vendor ? null : Pick("harness") ?? Assistant.Nb, Pick("provider"), Pick("model"),
            Agent: bare ? null : agent ?? Assistant.Nb, AgentVersion: Pick("agent_version")) { Hash = w.Hash };
    }

    /// <summary>What is wrong with who does the work in a configuration, in the words of the fields that say it.</summary>
    public static IEnumerable<string> AssistantProblems(Whole w)
    {
        var (agent, route) = (w.Agent, w.Route);
        if (agent is not null && agent != Assistant.Nb && route == ConfigurationDef.Bare)
            yield return $"agent {agent} with route {ConfigurationDef.Bare}: a vendor's agent runs through Harbor only";
        if (agent is null && w.Who.GetValueOrDefault("model") is null && w.Who.GetValueOrDefault("provider") is null)
            yield return "nothing says who does the work: agent and model (or, for nb, provider and model), here or in what it was made from";
    }
}
