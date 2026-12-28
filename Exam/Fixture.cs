using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Auspex;

// A fixture: the repository a stage is run against and what "done" looks like in it. Repo-level,
// under fixtures/<id>/, reused across exams. Its checker lives beside the checkout source, never
// inside it: only source.path (or the clone) is ever copied into a work directory.

record FixtureSource(string? Path, string? Git, string? Rev, List<string>? Exclude);

/// <summary>
/// The image the fixture is run in through Harbor: a base image, the environment, and the commands that make the checkout
/// ready (a package restore), run in the work directory after the fixture is committed, at build time and with network,
/// so neither the agent nor the checks need any. Services is a directory beside repo/ holding a docker-compose.yaml of
/// extra services (and whatever it mounts), copied into the task's environment/: Harbor runs them beside the agent, in
/// its network namespace. Serves is the ports those services answer on at the agent's localhost, which is how a model
/// endpoint there (the stub's) is told from one on the machine that runs auspex. HostPorts is ports of that machine the
/// agent is to reach at its own localhost (a dev server started by hand beside the run): each is relayed, and the try
/// then depends on something the exam does not hold. AllowedHosts is hosts the agent may reach beside its model's, for a
/// service that cannot sensibly be simulated: by name, as Harbor's allowlist matches them, never a port or a path.
/// Collect is what the services hand the checks, one entry a service (<see cref="FixtureCollect"/>). Hosts is names
/// the agent's container resolves to an address, each name to an IPv4 address: a service at the agent's localhost under
/// the name the docs or a client's certificate spell (<see cref="HarborCompile.Named"/>). Ready is the command that
/// says the services answer (<see cref="FixtureReady"/>). User is where a simulated user among the services answers as an
/// MCP server, at the agent's localhost (project/plans/ask-tool-seam-2.md; a trial, nb only): each conversation gets an
/// address of its own under it, <see cref="HarborCompile.UserManifest"/>.
/// </summary>
record FixtureImage(string? From, List<string>? Run, Dictionary<string, string>? Env, string? Services = null, List<string>? Params = null, List<int>? Serves = null, List<int>? HostPorts = null, List<string>? AllowedHosts = null, List<FixtureCollect>? Collect = null, Dictionary<string, string>? Hosts = null, FixtureReady? Ready = null, string? User = null, Dictionary<string, FixtureModel>? Models = null, FixtureAsk? Ask = null);

/// <summary>
/// The tool by which the agent asks the fixture's simulated user (image.ask): an MCP server's name, as the checkout's
/// config names it, and the tool on it. A call to it is kind "ask" (ATIF's elicitation), whatever the agent's own
/// name for it. It says how a call is read and changes nothing the agent meets, so it is no part of the fixture's
/// identity; each try keeps the one it was made under (<see cref="Manifest.Ask"/>).
/// </summary>
record FixtureAsk(string? Server, string? Tool)
{
    /// <summary>
    /// The names the agents give this tool in a trajectory: nb's (server_tool), Claude Code's and Qwen Code's
    /// (mcp__server__tool), and the tool's own name, which is all Harbor's Codex trajectory keeps of an MCP call.
    /// </summary>
    public HashSet<string> Names() => [$"{Server}_{Tool}", $"mcp__{Server}__{Tool}", Tool!];
}

/// <summary>
/// A model one of the fixture's services asks, under the role the service knows it by (image.models): what the model
/// is, never where it runs. The machine's exams/auspex.json judges says which endpoint serves that family and class,
/// and the service is handed it as AUSPEX_MODEL_&lt;ROLE&gt;_URL, _MODEL and _KEY. So the same tries can be added to from
/// another machine or another provider of the same model, and a change of family or class is a change to the fixture.
/// </summary>
record FixtureModel(string? Family, string? Class = null);

/// <summary>A fixture's model as this machine serves it: the role, the judges entry's name and the entry.</summary>
record ResolvedModel(string Role, string Judge, JudgeDef Def);

/// <summary>
/// When the fixture's services are ready for the agent: a command run in the agent's container, where every service is
/// at localhost, that succeeds once they answer. Harbor starts the agent as soon as the containers are up and gates on
/// no health check under podman, so without it an agent's first look can find nothing listening. It is waited on for up
/// to TimeoutS before the first stage and asked again before each later one; a service that never answers, or that has
/// exited since, loses the try with that reason, where it would otherwise be a whole try of an agent working against nothing.
/// </summary>
record FixtureReady(string? Command, double? TimeoutS = null)
{
    public const double DefaultTimeoutS = 120;
    public double Timeout => TimeoutS ?? DefaultTimeoutS;
}

/// <summary>
/// Evidence a service hands the checks (issue 17): as each stage ends, Harbor runs the command in the service's own
/// container and carries the path, a file or a directory, into that stage's verifier at the same path, where a check
/// finds it as AUSPEX_EVIDENCE_&lt;SERVICE&gt;. It travels from the service's filesystem, which the agent cannot write.
/// </summary>
record FixtureCollect(string? Service, string? Command, string? Path)
{
    /// <summary>The variable a check reads the path from: the service's name in capitals, anything else an underscore.</summary>
    public string Variable => "AUSPEX_EVIDENCE_" + Regex.Replace(Service!.ToUpperInvariant(), "[^A-Z0-9]", "_");
}

record FixtureDef(string? Id, FixtureSource? Source, string? Stack, JsonObject? Expect, Dictionary<string, JsonObject>? Checks, Dictionary<string, JsonNode?>? Labels = null, string? Description = null, FixtureImage? Image = null, Dictionary<string, ParamDef>? Params = null);

/// <summary>One fixture directory, loaded. Construct through <see cref="Load"/>.</summary>
sealed record Fixture
{
    public required string Id { get; init; }
    public required string Dir { get; init; }
    public required FixtureDef Def { get; init; }
    /// <summary>The identity of what an attempt is run against: a content hash of the source tree, or the git revision.</summary>
    public required string Hash { get; init; }
    /// <summary>The models its services ask, as this machine serves them; null when the fixture names none or was loaded with no machine config.</summary>
    public List<ResolvedModel>? Models { get; init; }

    /// <summary>The hosts its services reach to ask their models, beside whatever the agent reaches.</summary>
    public IEnumerable<string> ModelHosts() => Served().Select(m => new Uri(m.Def.ResolvedEndpoint(m.Judge)).Host).Distinct();

    /// <summary>
    /// What a service is handed for each model it asks, resolved: AUSPEX_MODEL_&lt;ROLE&gt;_URL, _MODEL and _KEY, with the
    /// family and class the fixture named. For the process that starts the services only (Harbor's, or a bare try's
    /// hook): the key is in no file.
    /// </summary>
    public Dictionary<string, string> ModelEnv()
    {
        var env = new Dictionary<string, string>();
        foreach (var m in Served())
        {
            var name = $"AUSPEX_MODEL_{m.Role.ToUpperInvariant()}";
            env[$"{name}_URL"] = m.Def.ResolvedEndpoint(m.Judge).TrimEnd('/');
            env[$"{name}_MODEL"] = m.Def.Model ?? "";
            env[$"{name}_KEY"] = m.Def.ResolvedKey(m.Judge) ?? "";
            env[$"{name}_FAMILY"] = m.Def.Family ?? "";
            env[$"{name}_CLASS"] = m.Def.Class ?? "";
        }
        return env;
    }

    List<ResolvedModel> Served() => Def.Image?.Models is not { Count: > 0 } ? []
        : Models ?? throw new AuspexException($"fixture {Id} names models for its services (image.models) and was loaded without exams/auspex.json's judges");

    public FixtureSource Source => Def.Source!;
    public Dictionary<string, JsonObject> Checks => Def.Checks ?? [];
    public string? SourceDir => Source.Path is null ? null : System.IO.Path.GetFullPath(System.IO.Path.Combine(Dir, Source.Path));

    /// <summary>Directory names never copied into a work directory or hashed: .git always, plus the source's exclude list.</summary>
    public HashSet<string> Excluded => [".git", .. Source.Exclude ?? []];

    /// <summary>The definition files the exam hash covers: fixture.json and every check script.</summary>
    public IEnumerable<string> DefinitionFiles()
    {
        yield return System.IO.Path.Combine(Dir, Layout.FixtureFile);
        foreach (var spec in Checks.Values)
            if (spec["script"] is JsonValue v && v.TryGetValue<string>(out var script)) yield return System.IO.Path.Combine(Dir, script);
    }

    public static Fixture? Load(string root, string id, List<Problem> problems)
    {
        var dir = Layout.Fixture(root, id);
        var file = System.IO.Path.Combine(dir, Layout.FixtureFile);
        var rel = System.IO.Path.GetRelativePath(root, file);
        if (!File.Exists(file))
        {
            problems.Add(new Problem(System.IO.Path.GetRelativePath(root, dir), "", "no such fixture (fixtures/<id>/fixture.json)"));
            return null;
        }
        FixtureDef? def;
        var json = File.ReadAllText(file);
        try { def = JsonSerializer.Deserialize<FixtureDef>(json, Exam.JsonOptions); }
        catch (JsonException e) { problems.Add(new Problem(rel, JsonShape.Field(e), JsonShape.Said<FixtureDef>(e, json))); return null; }
        if (def is null) return null;

        var before = problems.Count;
        void Add(string field, string message) => problems.Add(new Problem(rel, field, message));
        if (string.IsNullOrWhiteSpace(def.Id)) Add("id", "required");
        else if (def.Id != id) Add("id", $"'{def.Id}' does not match the directory name '{id}'");
        switch (def.Source)
        {
            case null: Add("source", "required: {path} or {git, rev}"); break;
            case { Path: not null, Git: not null }: Add("source", "path or git, not both"); break;
            case { Path: { } p } when !Directory.Exists(System.IO.Path.Combine(dir, p)): Add("source.path", $"no such directory: {p}"); break;
            case { Git: not null, Rev: null or "" }: Add("source.rev", "required with git: a fixture is pinned to a revision"); break;
            case { Git: not null, Rev: { } rev } when !FilesSource.IsCommitId(rev): Add("source.rev", FilesSource.NotACommitId(rev)); break;
            case { Path: null, Git: null }: Add("source", "required: {path} or {git, rev}"); break;
        }
        Labels.Validate(def.Labels, Add);
        if (def.Image is { } image)
        {
            if (string.IsNullOrWhiteSpace(image.From)) Add("image.from", "required: the base image (mcr.microsoft.com/dotnet/sdk:10.0)");
            foreach (var key in (image.Env ?? []).Keys.Where(k => !Regex.IsMatch(k, "^[A-Za-z_][A-Za-z0-9_]*$"))) Add($"image.env.{key}", "not an environment variable name");
            if (image.Run?.Any(string.IsNullOrWhiteSpace) == true) Add("image.run", "a command, not an empty string");
            foreach (var (field, ports) in new[] { ("image.serves", image.Serves), ("image.host_ports", image.HostPorts) })
                if (ports?.Any(p => p is < 1 or > 65535) == true) Add(field, "ports, each 1 to 65535");
            if (image.Ask is { } ask)
                foreach (var (field, value) in new[] { ("server", ask.Server), ("tool", ask.Tool) })
                    if (value is null || !Regex.IsMatch(value, "^[A-Za-z][A-Za-z0-9_-]*$")) Add($"image.ask.{field}", "required: a name of letters, digits, hyphens and underscores, as the checkout's MCP config has it");
            foreach (var (role, model) in image.Models ?? [])
            {
                if (!Regex.IsMatch(role, "^[a-z][a-z0-9_]*$")) Add($"image.models.{role}", "a role is lower-case letters, digits and underscores: it names the variables the service is handed (AUSPEX_MODEL_<ROLE>_URL)");
                if (string.IsNullOrWhiteSpace(model?.Family)) Add($"image.models.{role}.family", "required: the family of model this role is, as exams/auspex.json judges names it");
            }
            foreach (var host in image.AllowedHosts ?? [])
                if (!Regex.IsMatch(host, @"^(\*\.)?[A-Za-z0-9]([A-Za-z0-9.-]*[A-Za-z0-9])?$"))
                    Add("image.allowed_hosts", $"'{host}' is not a host: a name or an address, with no scheme, port or path (the allowlist is by host, and every web port of it is open)");
            foreach (var (name, address) in image.Hosts ?? [])
            {
                if (!Regex.IsMatch(name, @"^[A-Za-z0-9]([A-Za-z0-9.-]*[A-Za-z0-9])?$")) Add($"image.hosts.{name}", "not a host name: letters, digits, dots and hyphens, with no scheme, port or path");
                if (address is null || !Regex.IsMatch(address, @"^\d{1,3}(\.\d{1,3}){3}$") || !System.Net.IPAddress.TryParse(address, out _))
                    Add($"image.hosts.{name}", $"the address the name resolves to in the agent's container, as IPv4 (127.0.0.1 for a service of the fixture){(address is null ? "" : $"; '{address}' is not one")}");
            }
            if (image.Serves is { Count: > 0 } && image.Services is null) Add("image.serves", "the ports image.services' services answer on, and there is no image.services");
            if (image.HostPorts?.Intersect(image.Serves ?? []).Order().ToList() is { Count: > 0 } both)
                Add("image.host_ports", $"{string.Join(", ", both)} {(both.Count == 1 ? "is" : "are")} in image.serves too: a port is the fixture's service or this machine's, not both");
            if (image.Services is { } services)
            {
                var servicesDir = System.IO.Path.Combine(dir, services);
                if (!File.Exists(System.IO.Path.Combine(servicesDir, "docker-compose.yaml"))) Add("image.services", $"no docker-compose.yaml in {services}");
                else if (File.Exists(System.IO.Path.Combine(servicesDir, "Dockerfile")) || new[] { "repo", HarborCompile.ServiceParamsDir }.Any(d => System.IO.Path.Exists(System.IO.Path.Combine(servicesDir, d))))
                    Add("image.services", $"Dockerfile, repo and {HarborCompile.ServiceParamsDir} are the task's own names in environment/");
            }
        }
        if (def.Image?.Ready is { } ready)
        {
            if (def.Image.Services is null) Add("image.ready", "says when image.services' services answer, and there is no image.services");
            if (string.IsNullOrWhiteSpace(ready.Command)) Add("image.ready.command", "required: a command that succeeds once the services answer, run in the agent's container, where each is at localhost");
            if (ready.TimeoutS is <= 0 or > 1800) Add("image.ready.timeout_s", "how long to wait for the services before the first stage, in seconds: over 0, at most 1800");
        }
        foreach (var (collect, i) in (def.Image?.Collect ?? []).Select((c, i) => (c, i)))
        {
            var f = $"image.collect[{i}]";
            if (def.Image!.Services is null) { Add("image.collect", "evidence from image.services' services, and there is no image.services"); break; }
            if (collect is null) { Add(f, "an object: {service, command, path}"); continue; }
            if (string.IsNullOrWhiteSpace(collect.Command)) Add($"{f}.command", "required: the command that writes the evidence, run in the service's container as each stage ends");
            if (collect.Service is null || !Regex.IsMatch(collect.Service, "^[A-Za-z0-9][A-Za-z0-9_.-]*$")) Add($"{f}.service", "required: a service of image.services' docker-compose.yaml, by name");
            else if (collect.Service is "main" or HarborCompile.RelayService) Add($"{f}.service", collect.Service == "main"
                ? "main is the agent's container, and what it holds the agent wrote: evidence comes from a service"
                : $"{HarborCompile.RelayService} is auspex's own service");
            else if (def.Image.Collect!.Take(i).FirstOrDefault(c => c?.Service is { } s && Regex.IsMatch(s, "^[A-Za-z0-9][A-Za-z0-9_.-]*$") && c.Variable == collect.Variable) is { } earlier)
                Add($"{f}.service", $"'{earlier.Service}' is collected from already, and a check reads one path a service ({collect.Variable}): make the path a directory for more");
            if (collect.Path is null || !collect.Path.StartsWith('/') || collect.Path.Split('/').Contains("..") || collect.Path.Trim('/').Length == 0)
                Add($"{f}.path", "required: an absolute path in the service's container, a file or a directory (/evidence/record.json)");
            else if (new[] { HarborCompile.Workdir, "/tests", "/logs" }.FirstOrDefault(taken => (collect.Path.TrimEnd('/') + "/").StartsWith(taken + "/", StringComparison.Ordinal)) is { } taken)
                Add($"{f}.path", $"the checks find the evidence at this same path, and {taken} is taken there (the checkout, the checks and Harbor's logs are /app, /tests and /logs)");
        }
        // The parameters a value may set (plans/axes-ports.md): the only names an exam's axes can reach in this base.
        foreach (var (name, param) in def.Params ?? [])
        {
            if (!Regex.IsMatch(name, "^[A-Za-z_][A-Za-z0-9_]*$")) Add($"params.{name}", "a parameter is named like an environment variable");
            if (param is null) { Add($"params.{name}", "a parameter is an object: {default, tree, secret, about}"); continue; }
            if (param.Tree == true && param.Default is not null and not JsonObject) Add($"params.{name}.default", "a tree's default is {path} or {git, rev}, or absent for none");
            if (param.Tree != true && param.Default is not null and not JsonValue) Add($"params.{name}.default", "text: a string, a number or true/false");
            if (param.Secret == true && param.Default is not null) Add($"params.{name}.default", "a secret has no default in a file; it is passed by name");
        }
        foreach (var name in def.Image?.Params ?? [])
            if (def.Params?.ContainsKey(name) != true) Add("image.params", $"'{name}' is not a declared parameter; declare it under params");
        foreach (var (name, spec) in def.Checks ?? [])
        {
            var f = $"checks.{name}";
            if (!Regex.IsMatch(name, "^[a-z0-9][a-z0-9_-]*$")) Add(f, "check names are lowercase letters, digits, hyphens and underscores");
            foreach (var (field, problem) in Auspex.Checks.ValidateCheck(spec, dir)) Add(field.Length == 0 ? f : $"{f}.{field}", problem);
        }
        if (problems.Count > before) return null;

        var unhashed = new Fixture { Id = id, Dir = dir, Def = def, Hash = "" };
        return unhashed with { Hash = unhashed.ComputeHash() };
    }

    /// <summary>Every file under the source tree, as (relative path, full path), sorted, minus the excluded directories.</summary>
    public IEnumerable<(string Relative, string Full)> SourceFiles() => Tree.Files(SourceDir!, Excluded);

    string ComputeHash() => Source.Git is not null ? $"git:{Source.Rev}" : Tree.Hash(SourceDir!, Excluded);
}
