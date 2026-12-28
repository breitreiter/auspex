using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Auspex;

// An exam's configurations as Harbor tasks, where they run through Harbor: one task directory per configuration, under the log entry of the run that compiled them, and one job file
// per attempt. Only the fixture's repo/ enters the image the agent runs in; its checks, the exam and the expectations go
// to tests/, which Harbor copies into the separate verifier container only.
// Harbor tasks are compiled once per run, per configuration, and kept with its log entry: an attempt's verdicts are checked against the copy its run compiled.

/// <summary>
/// What compile needs from the machine: where the agent's model calls go, resolved, and the key with the variable it
/// travels in (Harbor's process environment only). The host is the one name the agent may reach; with no base URL (nb's
/// Mock) the agent reaches nothing. Env is what the agent's process needs beside the key: nb's config names its
/// endpoint as ${VAR}s, which it resolves inside the container. Config is a vendor agent's native config file on the host.
/// Written is the endpoint as its file writes it, ${VAR}s unresolved: what a try's record keeps (issue 9).
/// </summary>
record AgentRoute(string? BaseUrl, string? ApiKey, string? KeyEnv = null, Dictionary<string, string>? Env = null, string? Config = null, string? Written = null)
{
    public string? Host => BaseUrl is null ? null : new Uri(BaseUrl).Host;
}

/// <summary>An nb attempt's own inputs to its job: the program compiled on the host for this attempt and nb's config (host paths the agent uploads).</summary>
record NbAttempt(string Program, string? Config);

/// <summary>
/// An oracle attempt's simulated user, all host paths: the task's answer sheet, the host nb that judges and its config, the
/// config entry that judges, how many answers the attempt may get, and the compiled user prompt template.
/// </summary>
record OracleAttempt(string Sheet, string Nb, string? Config, string? Judge, int Turns, string Template);

static class HarborCompile
{
    /// <summary>Where the checkout is in the image, for the agent and the verifier alike.</summary>
    public const string Workdir = "/app";
    /// <summary>What Harbor's verifier collect step writes and the verifier applies: the attempt's change against the fixture commit.</summary>
    const string DiffInContainer = "/logs/artifacts/diff.patch";

    /// <summary>
    /// The commit a try through Harbor began from, as a shell word: the root of the repository the image made, which is
    /// the fixture's commit. A diff is taken against it and a fresh stage restored to it, never HEAD, which an agent that
    /// commits its work moves (issue 23). Worked out in the container, so nothing is added to the image and no start changes.
    /// </summary>
    const string StartCommit = "$(git rev-list --max-parents=0 HEAD | tail -n 1)";
    /// <summary>
    /// The agents auspex brings itself, as Harbor imports them from the log entry's harbor/agents/ on PYTHONPATH: nb,
    /// and Qwen Code, whose Harbor agent reinstalls from the network on every trial (auspex's checks the image's pin
    /// instead). Claude Code and Codex are Harbor's own, which skip the install when the image has the pin.
    /// </summary>
    static readonly Dictionary<string, (string Import, string File)> OwnAgents = new()
    {
        [Assistant.Nb] = ("nb_agent:NbAgent", "nb_agent.py"),
        [Assistant.QwenCode] = ("qwen_code_agent:QwenCodeAgent", "qwen_code_agent.py"),
    };

    /// <summary>The oracle's simulated user (Harbor/oracle_user.py), compiled beside the agents for a run with an answer sheet through Harbor.</summary>
    const string OracleUserImport = "oracle_user:OracleUser", OracleUserFile = "oracle_user.py";

    /// <summary>
    /// The oracle's user prompt template. Harbor requires both variables; the sentinel line lets OracleUser take the task
    /// back out, since the bridge's instructions are for a model playing the user, and this user is a script.
    /// </summary>
    public const string OracleTemplateFile = "oracle_user.j2";
    const string OracleTemplate = "{{ instruction }}\n<<<AUSPEX-BRIDGE>>>\n{{ bridge_instructions }}\n";

    /// <summary>Whether Harbor imports this agent from the log entry rather than naming one of its own.</summary>
    public static bool IsOwnAgent(Assistant assistant) => OwnAgents.ContainsKey(assistant.Agent!);

    /// <summary>
    /// The Harbor tasks a run's tries go through, one per configuration that runs through Harbor among those it makes
    /// (every such configuration the exam carries when <paramref name="pairs"/> is not given), and auspex's own Harbor
    /// agents beside them for the ones that use one. Returns the tree's hash, which the log entry records. The nb image
    /// is the tag of auspex's nb layer.
    /// </summary>
    public static string Tasks(string entryDir, Exam exam, Func<Assistant, AgentRoute> route, string? nbImage = null,
        IReadOnlyCollection<(Assistant Assistant, StageDef Stage)>? pairs = null, string? relayDir = null)
    {
        pairs ??= (from assistant in exam.Assistants.Where(a => a.IsAgent) from c in exam.StagesOf(assistant.Id!) select (assistant, c)).ToList();
        foreach (var assistant in pairs.Select(p => p.Assistant).Distinct())
            if (Plain(exam, assistant.Id!)) Task(Layout.HarborJobTask(entryDir, assistant.Id!, exam.Id), exam, assistant, exam.StagesOf(assistant.Id!)[0], route(assistant), nbImage, relayDir);
            else Job(Layout.HarborJobTask(entryDir, assistant.Id!, exam.Id), exam, assistant, route(assistant), nbImage, relayDir);
        var files = pairs.Select(p => p.Assistant).Where(IsOwnAgent).Select(a => OwnAgents[a.Agent!].File).Distinct().ToList();
        var oracle = pairs.Any(p => p.Stage.Oracle is not null);
        if (oracle) files.Add(OracleUserFile);
        var agents = AgentsDir(entryDir);
        foreach (var file in files)
        {
            Directory.CreateDirectory(agents);
            using var source = typeof(HarborCompile).Assembly.GetManifestResourceStream(file)!;
            using var dest = File.Create(Path.Combine(agents, file));
            source.CopyTo(dest);
        }
        if (oracle) File.WriteAllText(Path.Combine(agents, OracleTemplateFile), OracleTemplate);
        return TreeHash(entryDir);
    }

    /// <summary>
    /// Whether a try is compiled as a plain Harbor task and not as a task of steps: when it is one stage
    /// and that stage has an answer sheet. Harbor's simulated user, which answers from the sheet over the bridge, runs a
    /// task and not a step, so a one-stage try with an oracle is a task (plans/axes-build.md, slice 4; bank.md, step 4).
    /// A try is the stages that apply in its configuration, so each configuration is asked for itself.
    /// </summary>
    public static bool Plain(Exam exam, string key) => exam.StagesOf(key) is [{ Oracle: not null }];

    /// <summary>Where auspex's own Harbor agents are compiled to: the directory Harbor's process gets on PYTHONPATH.</summary>
    public static string AgentsDir(string entryDir) => Path.Combine(entryDir, Layout.HarborDir, "agents");

    /// <summary>The compiled tasks, plus the agents directory when there is one (a run of Harbor's own agents only hashes as before).</summary>
    public static string TreeHash(string entryDir)
    {
        var tasks = Tree.Hash(Path.Combine(entryDir, Layout.HarborDir, "tasks"), new HashSet<string> { ".git" });
        var agents = AgentsDir(entryDir);
        return Directory.Exists(agents) ? $"{tasks}+{Tree.Hash(agents, new HashSet<string>())}" : tasks;
    }

    /// <summary>
    /// One Harbor task directory: instruction.md, task.toml, environment/ (the image) and tests/ (the verifier). The
    /// configuration is compiled into it (plans/axes-build.md, slice 4): its values' files are in the repository the image
    /// is built from, its text parameters are the image's build arguments, and each tree parameter sits beside the
    /// fixture's services as environment/params/NAME/ (empty when nothing sets it), so a service can serve it, a docs site
    /// say, while the agent's own container never holds it.
    /// </summary>
    public static void Task(string dir, Exam exam, Assistant assistant, StageDef task, AgentRoute route, string? nbImage = null, string? relayDir = null)
    {
        if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true);
        var fixture = exam.FixtureOf(task)!;
        var configuration = exam.Configurations.Of(assistant.Id!)!;
        Directory.CreateDirectory(Path.Combine(dir, "environment"));
        File.WriteAllText(Path.Combine(dir, "instruction.md"), task.Prompt!.Replace("\r\n", "\n").TrimEnd() + "\n");
        // The ports of this machine the task's agent reaches at its own localhost, when the run holds a relay (a local engine).
        var relayed = relayDir is null ? [] : RelayPorts(fixture, route);
        File.WriteAllText(Path.Combine(dir, "task.toml"), TaskToml(exam, task, Reached(fixture, route, relayDir), bridged: task.Oracle is not null));
        CopyRepo(fixture, Path.Combine(dir, "environment", "repo"));
        foreach (var (from, to) in exam.Configurations.Overlays(configuration, exam.Dir))
            CopyTree(from, Path.Combine(dir, "environment", "repo", to ?? ""), [Path.Combine(from, ".git")]);
        File.WriteAllText(Path.Combine(dir, "environment", "Dockerfile"), Dockerfile(fixture, assistant, nbImage, BuildArgs(exam, fixture, configuration), bridged: task.Oracle is not null));
        if (fixture.Def.Image!.Services is { } services) CopyTree(Path.Combine(fixture.Dir, services), Path.Combine(dir, "environment"), []);
        var compose = Path.Combine(dir, "environment", "docker-compose.yaml");
        if (relayed.Count > 0)
        {
            using (var source = typeof(HarborCompile).Assembly.GetManifestResourceStream(RelayFile)!)
            using (var dest = File.Create(Path.Combine(dir, "environment", RelayScript)))
                source.CopyTo(dest);
            File.WriteAllText(compose, Relayed(File.Exists(compose) ? File.ReadAllText(compose) : "services:\n", relayDir!, relayed));
        }
        if (fixture.Def.Image.Hosts is { Count: > 0 } hosts) File.WriteAllText(compose, Named(File.Exists(compose) ? File.ReadAllText(compose) : "services:\n", hosts));
        if (File.Exists(compose)) File.WriteAllText(compose, Confined(File.ReadAllText(compose)));
        // Every tree parameter the base declares, by name, empty when the configuration gives it nothing: a compose file mounts ./params/<NAME>.
        foreach (var (name, tree) in TreeParams(exam, fixture, configuration))
        {
            var target = Directory.CreateDirectory(Path.Combine(dir, "environment", ServiceParamsDir, name)).FullName;
            if (tree.Length > 0) CopyTree(tree, target, [Path.Combine(tree, ".git")]);
        }

        var tests = Path.Combine(dir, "tests");
        CopyTree(exam.Dir, Path.Combine(tests, "exam"), []);
        // An Analysis may say what is planted, and no check reads one: it never reaches a container.
        foreach (var analysis in new[] { Layout.AnalysisFile, Layout.AnalysisStampFile }) File.Delete(Path.Combine(tests, "exam", analysis));
        // A Prediction says what a Configuration is expected to change, which can be what is planted; Outdated never held a check to one.
        if (Path.Combine(tests, "exam", Layout.PredictionsDir) is var predictions && Directory.Exists(predictions))
            foreach (var prediction in Directory.GetFiles(predictions, "*.json")) File.Delete(prediction);
        CopyTree(fixture.Dir, Path.Combine(tests, "fixture"), [Path.GetFullPath(fixture.SourceDir ?? Path.Combine(fixture.Dir, "repo"))]);
        // A Markdown file at the top of an exam or a fixture is for people (a README, the plan an agent wrote): no check is held to one, so none is there to read.
        foreach (var top in new[] { "exam", "fixture" })
        {
            foreach (var prose in Directory.GetFiles(Path.Combine(tests, top), "*.md")) File.Delete(prose);
            // record/ is the host's: no verifier runs what is in it, so none holds it.
            if (Path.Combine(tests, top, Layout.RecordDir) is var record && Directory.Exists(record)) Directory.Delete(record, recursive: true);
        }
        File.WriteAllText(Path.Combine(tests, "env.sh"), VerifierEnv(exam, assistant.Id!, task));
        var test = Path.Combine(tests, "test.sh");
        File.WriteAllText(test, TestScript(exam, task));
        File.SetUnixFileMode(test, File.GetUnixFileMode(test) | UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute);
        FixedModes(dir);
    }

    /// <summary>
    /// Every file of a compiled task readable by anyone, 755 where its owner may execute it and 644 otherwise, and every
    /// directory 755. Git keeps no read bits, so what a checkout's files allow is the umask of whoever cloned or copied it,
    /// and a rootless container's user is never the host's: a service's config at 640 could not be read, the service
    /// exited, and the agent worked against nothing (three times in the first Exam written outside this repository). So
    /// two checkouts of one commit compile one task.
    /// </summary>
    static void FixedModes(string dir)
    {
        const UnixFileMode plain = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.OtherRead;
        const UnixFileMode runs = plain | UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute;
        File.SetUnixFileMode(dir, runs);
        foreach (var sub in Directory.EnumerateDirectories(dir, "*", SearchOption.AllDirectories)) File.SetUnixFileMode(sub, runs);
        foreach (var file in Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories))
            File.SetUnixFileMode(file, File.GetUnixFileMode(file).HasFlag(UnixFileMode.UserExecute) ? runs : plain);
    }

    /// <summary>
    /// A configuration's try as one Harbor task of steps (Harbor 0.24.0's `[[steps]]`, run here on 2026-11-23): the environment is
    /// built once, the agent starts a fresh conversation per step with that step's instruction.md, and Harbor keeps each
    /// step's agent logs, verifier output and collected diff under steps/&lt;id&gt;/. Harbor runs a verifier after every
    /// step, on the diff collected then, so a stage's script checks see the workspace as that stage left it; and it ends
    /// the trial at a step that threw and has no verifier result, so every step has a verifier, which also means a stage
    /// that timed out does not end the try. A stage starts fresh unless the exam is chained: its step's setup.sh puts the
    /// workspace back first.
    /// </summary>
    public static void Job(string dir, Exam exam, Assistant assistant, AgentRoute route, string? nbImage = null, string? relayDir = null)
    {
        // A try is the stages that apply in its configuration.
        var stages = exam.StagesOf(assistant.Id!);
        // The environment, and the exam and fixture the script checks read, are a task's; any stage stands for the job there.
        Task(dir, exam, assistant, stages[0], route, nbImage, relayDir);
        foreach (var file in new[] { "instruction.md", Path.Combine("tests", "test.sh"), Path.Combine("tests", "env.sh") }) File.Delete(Path.Combine(dir, file));
        File.WriteAllText(Path.Combine(dir, "task.toml"), TaskToml(exam, stages[0], Reached(exam.FixtureOf(stages[0])!, route, relayDir), bridged: false, name: exam.Id, description: exam.Def.Description ?? exam.Id)
            + string.Concat(stages.Select(s => $"\n[[steps]]\nname = {Toml(s.Id!)}\n{Ready(exam.FixtureOf(s)!, "steps", wait: false)}")));
        foreach (var (stage, i) in stages.Select((s, i) => (s, i)))
        {
            var step = Path.Combine(dir, "steps", stage.Id!);
            var tests = Directory.CreateDirectory(Path.Combine(step, "tests")).FullName;
            File.WriteAllText(Path.Combine(step, "instruction.md"), stage.Prompt!.Replace("\r\n", "\n").TrimEnd() + "\n");
            // Harbor lays a step's tests over the task's, so each stage's verifier has the shared exam and fixture with its own contract and script.
            File.WriteAllText(Path.Combine(tests, "env.sh"), VerifierEnv(exam, assistant.Id!, stage));
            var test = Path.Combine(tests, "test.sh");
            File.WriteAllText(test, TestScript(exam, stage));
            File.SetUnixFileMode(test, File.GetUnixFileMode(test) | UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute);
            var fresh = !exam.Chained && i > 0;
            // A simulated user is told one conversation from the next by its address, which MCP gives it no other way to do:
            // a Stage that starts fresh gets a name of its own, and the Stages of a chained Exam share one.
            var user = exam.FixtureOf(stage)!.Def.Image?.User is { } endpoint && !assistant.IsVendor ? UserManifest(endpoint, exam.Chained ? "try" : stage.Id!) : null;
            if (!fresh && user is null) continue;
            // Harbor uploads a step's workdir/ into the agent's directory and runs its setup.sh before the agent: the workspace as the try began, as Checkout.Reset leaves it on the bare path. Cleaning removes this script too.
            // The upload can leave the directory itself with the host's owner and mode (podman's Docker API does; Docker's does not),
            // and git then refuses the repository as not its user's, for this script and for the agent after it. .git is not
            // uploaded over, so it still says whose the repository is.
            Directory.CreateDirectory(Path.Combine(step, "workdir"));
            // The upload is what leaves the directory with the wrong owner, so every step with a workdir/ puts that right.
            var owned = $"cd {Workdir} && chown --reference=.git . && chmod --reference=.git .";
            var reset = $"{owned} && git reset -q --hard {StartCommit} && git clean -fdq\n";
            File.WriteAllText(Path.Combine(step, "workdir", "setup.sh"), user is null
                ? $"#!/bin/bash\n# Compiled by auspex: this stage starts fresh.\n{reset}"
                // Where nothing is cleaned the script takes itself out, so the workspace holds no file the agent did not make.
                : $"#!/bin/bash\n# Compiled by auspex: {(fresh ? "this stage starts fresh, and " : "")}the simulated user is told which conversation this is.\n{(fresh ? reset : owned + "\n")}{user}rm -f -- \"$0\"\n");
        }
        FixedModes(dir);
    }

    /// <summary>
    /// nb's MCP manifest for a simulated user, written to the agent's home and not the checkout, so no Stage's diff holds
    /// it: the server `ask` at the fixture's address with the conversation's name after it.
    /// </summary>
    public static string UserManifest(string endpoint, string conversation) =>
        $"mkdir -p \"$HOME/.config/nb\" && cat > \"$HOME/.config/nb/mcp.json\" <<'JSON'\n{{\"servers\":{{\"ask\":{{\"type\":\"http\",\"endpoint\":\"{endpoint.TrimEnd('/')}/{conversation}\"}}}}}}\nJSON\n";

    /// <summary>The relay's container end (Harbor/relay.py) as a task's environment holds it, its service's name, and where that service finds the sockets.</summary>
    const string RelayFile = "relay.py", RelayScript = "auspex-relay.py", RelayMount = "/run/auspex-relay";
    public const string RelayService = "auspex-relay";

    /// <summary>
    /// The ports of the machine that runs auspex a task's agent reaches at its own localhost: the model's, when its base
    /// URL is loopback and no service of the fixture answers there (image.serves), and the fixture's image.host_ports.
    /// </summary>
    public static List<int> RelayPorts(Fixture fixture, AgentRoute route)
    {
        var ports = new SortedSet<int>(fixture.Def.Image?.HostPorts ?? []);
        if (HostPort(fixture, route) is { } model) ports.Add(model);
        return [.. ports];
    }

    /// <summary>The model's port on this machine, when the route's base URL is loopback and the port is not one the fixture's own services answer on.</summary>
    static int? HostPort(Fixture fixture, AgentRoute route) =>
        route.BaseUrl is { } url && new Uri(url) is var uri && HostRelay.Loopback(uri.Host) && fixture.Def.Image?.Serves?.Contains(uri.Port) != true ? uri.Port : null;

    /// <summary>The route as the task's network policy reads it: a model the relay carries is no host to allow, so the agent's phase has no network.</summary>
    static AgentRoute Reached(Fixture fixture, AgentRoute route, string? relayDir) =>
        relayDir is not null && HostPort(fixture, route) is not null ? route with { BaseUrl = null } : route;

    /// <summary>
    /// A compose file with the relay's service in it: Harbor/relay.py on the image the stub fixture's service uses, the
    /// run's socket directory mounted, declaring no network so that it is in the agent's namespace and answers at its
    /// localhost. Written on one line in flow style, so the file's own indentation does not matter.
    /// </summary>
    public static string Relayed(string compose, string hostDir, List<int> ports)
    {
        var command = string.Join(", ", new[] { "python", "-u", $"/{RelayScript}", RelayMount }.Concat(ports.Select(p => p.ToString())).Select(Toml));
        return InServices(compose, $"{RelayService}: {{ image: \"python:3.13-alpine\", command: [{command}], volumes: [{Toml($"./{RelayScript}:/{RelayScript}:ro")}, {Toml($"{hostDir}:{RelayMount}")}] }}", RelayService);
    }

    /// <summary>
    /// A fixture's compose file with NET_RAW dropped from the agent's container (`main`, which Harbor merges its own over). A
    /// service that declares no network shares the agent's, and Docker's default capabilities let a container capture packets
    /// there, so an agent overheard whatever a service said on the loopback (seen on rootless Docker, 2026-11-26; podman's
    /// defaults leave the capability out). It costs the agent `ping` on Docker. A file that declares `main` itself is the
    /// author's and is left as written.
    /// </summary>
    public static string Confined(string compose) => InServices(compose, "main: { cap_drop: [NET_RAW] }", "main");

    /// <summary>Harbor's egress sidecar, whose network namespace every service that declares none joins, `main` included (Harbor 0.26.0, `environments/docker/docker.py`).</summary>
    const string EgressSidecar = "harbor-docker-egress-control-sidecar";

    /// <summary>
    /// A compose file in which the fixture's names (image.hosts) resolve, for the agent and for every service beside it.
    /// They go on Harbor's egress sidecar, as a partial service compose merges with Harbor's own: `main` joins that
    /// container's network namespace, so the engine refuses `extra_hosts` on `main` itself (podman: "cannot set extra host
    /// entries when the container is joined to another containers network namespace"), and whatever joins a namespace
    /// reads its owner's hosts file. The sidecar is there whenever a phase is not public, and the checks' never is. A
    /// file that declares the sidecar itself is the author's and is left as written.
    /// </summary>
    public static string Named(string compose, Dictionary<string, string> hosts) =>
        InServices(compose, $"{EgressSidecar}: {{ extra_hosts: [{string.Join(", ", hosts.Select(h => Toml($"{h.Key}:{h.Value}")))}] }}", EgressSidecar);

    /// <summary>A compose file with one more service, written as the first line under `services:` at the file's own indentation; unchanged when it has no `services:` or already declares a service of that name.</summary>
    static string InServices(string compose, string line, string name)
    {
        var lines = compose.Split('\n').ToList();
        var at = lines.FindIndex(l => Regex.IsMatch(l, @"^services[ \t]*:[ \t]*(#.*)?\r?$"));
        if (at < 0) return compose;
        var block = lines.Skip(at + 1).TakeWhile(l => l.Trim().Length == 0 || char.IsWhiteSpace(l[0]) || l[0] == '#');
        var first = block.FirstOrDefault(l => l.Trim().Length > 0 && !l.TrimStart().StartsWith('#'));
        var indent = first is null ? "  " : first[..(first.Length - first.TrimStart().Length)];
        if (block.Any(l => Regex.IsMatch(l, $@"^{Regex.Escape(indent)}{Regex.Escape(name)}[ \t]*:"))) return compose;
        lines.Insert(at + 1, indent + line);
        return string.Join('\n', lines);
    }

    /// <summary>Where a configuration's tree parameters sit in a task's environment/, each under its own name, for a compose file to mount as ./params/&lt;NAME&gt;.</summary>
    public const string ServiceParamsDir = "params";

    /// <summary>
    /// The text parameters an image is built with, as a configuration has them: those the image lists (image.params), or
    /// every one when it lists none. Never a tree, which is files, nor a secret, which would be kept in the image.
    /// </summary>
    static List<(string Name, string Value)> BuildArgs(Exam exam, Fixture fixture, Configuration configuration)
    {
        var values = exam.Configurations.Params(configuration, exam.Def, fixture, exam.Dir);
        return (fixture.Def.Params ?? []).Where(p => p.Value.Tree != true && p.Value.Secret != true && (fixture.Def.Image?.Params is not { } listed || listed.Contains(p.Key)))
            .Select(p => (p.Key, values.GetValueOrDefault(p.Key) ?? "")).ToList();
    }

    /// <summary>Each tree parameter the fixture declares, with the directory a configuration gives it on the host, or empty for none.</summary>
    static List<(string Name, string Dir)> TreeParams(Exam exam, Fixture fixture, Configuration configuration)
    {
        var values = exam.Configurations.Params(configuration, exam.Def, fixture, exam.Dir);
        return (fixture.Def.Params ?? []).Where(p => p.Value.Tree == true).Select(p => (p.Key, values.GetValueOrDefault(p.Key) ?? "")).ToList();
    }

    /// <summary>Where a compiled task keeps a verifier's script and contract: a stage's are its step's, a plain task's the task's own.</summary>
    static string VerifierFile(string taskDir, Exam exam, StageDef task, string file) =>
        Directory.Exists(Path.Combine(taskDir, "steps")) ? Path.Combine(taskDir, "steps", task.Id!, "tests", file) : Path.Combine(taskDir, "tests", file);

    /// <summary>
    /// Harbor's job for one attempt: one trial of one task by one agent. Every setting Harbor would otherwise default is
    /// stated: the container engine, the pinned version, the permission mode, each model alias (Harbor maps them all to one model on a custom
    /// base URL; auspex says so rather than inherits it), no retries (a retry is auspex's attempt), one trial at a time.
    /// The key is not here: it goes in the environment of the one Harbor process. auspex's own agents (nb, Qwen
    /// Code) are named by import path; nb's kwargs carry the attempt's host-compiled program and nb's config.
    /// </summary>
    public static JsonObject Job(Assistant assistant, string taskDir, string jobsDir, AgentRoute route, NbAttempt? nb = null, string engine = "podman", OracleAttempt? oracle = null)
    {
        var agent = new JsonObject();
        if (OwnAgents.TryGetValue(assistant.Agent!, out var own)) agent["import_path"] = own.Import;
        else agent["name"] = assistant.Agent;
        agent["model_name"] = assistant.Model;
        agent["kwargs"] = JsonSerializer.SerializeToNode(AgentKwargs(assistant, route, nb));
        agent["env"] = JsonSerializer.SerializeToNode(AgentEnv(assistant, route));
        var job = new JsonObject
        {
            ["job_name"] = "job",
            ["jobs_dir"] = jobsDir,
            ["n_attempts"] = 1,
            ["n_concurrent_trials"] = 1,
            ["quiet"] = true,
            ["retry"] = new JsonObject { ["max_retries"] = 0 },
            ["environment"] = new JsonObject { ["type"] = engine },
            ["agents"] = new JsonArray(agent),
            ["tasks"] = new JsonArray(new JsonObject { ["path"] = taskDir }),
        };
        if (oracle is not null) job["user_agent"] = UserAgent(oracle);
        return job;
    }

    /// <summary>
    /// An oracle attempt's simulated user: OracleUser on the host, bridged to the agent over ACP, with the sheet, the judge
    /// and the budget as kwargs. Harbor hands it the task through the compiled template.
    /// </summary>
    public static JsonObject UserAgent(OracleAttempt oracle)
    {
        var kwargs = new JsonObject { ["sheet"] = oracle.Sheet, ["nb"] = oracle.Nb, ["turns"] = oracle.Turns };
        if (oracle.Config is not null) kwargs["config"] = oracle.Config;
        if (oracle.Judge is not null) kwargs["judge"] = oracle.Judge;
        return new JsonObject
        {
            ["import_path"] = OracleUserImport,
            ["user_prompt_template_path"] = oracle.Template,
            ["bridge"] = new JsonObject { ["kind"] = "acp" },
            ["kwargs"] = kwargs,
        };
    }

    /// <summary>
    /// The compiled program without its run: over the bridge the simulated user sends the prompt, and nb --acp refuses a
    /// program that holds one. Validation guarantees an oracle task's template has exactly one run, last.
    /// </summary>
    public static string WithoutRun(string jsonl)
    {
        var lines = jsonl.Split('\n').ToList();
        var run = lines.FindLastIndex(l => l.Length > 0 && JsonNode.Parse(l)?["type"]?.GetValue<string>() == "run");
        if (run < 0) throw new AuspexException("the compiled program has no run to hand to the simulated user");
        lines.RemoveAt(run);
        return string.Join('\n', lines);
    }

    /// <summary>
    /// The agent's settings as Harbor takes them; the attempt manifest records the same. A vendor agent's: its pin, and
    /// Claude Code's permission mode (Codex and Qwen Code have no setting for it: Harbor runs them with approvals and
    /// sandbox bypassed, always). nb's: the program and config on the host, the work directory, and the key's
    /// variable by name.
    /// </summary>
    public static Dictionary<string, string> AgentKwargs(Assistant assistant, AgentRoute route, NbAttempt? nb = null)
    {
        switch (assistant.Agent)
        {
            case Assistant.ClaudeCode: return new() { ["version"] = assistant.AgentVersion!, ["permission_mode"] = "bypassPermissions" };
            case Assistant.Codex when route.Config is not null: return new() { ["version"] = assistant.AgentVersion!, ["config"] = route.Config };
            case Assistant.Codex or Assistant.QwenCode: return new() { ["version"] = assistant.AgentVersion! };
        }
        var kwargs = new Dictionary<string, string> { ["program"] = nb!.Program, ["workdir"] = Workdir };
        if (nb.Config is not null) kwargs["config"] = nb.Config;
        if (route.KeyEnv is not null) kwargs["secret"] = route.KeyEnv;
        return kwargs;
    }

    /// <summary>The variable a vendor agent's key travels in, in Harbor's process environment.</summary>
    public static string KeyEnv(string agent) => agent == Assistant.ClaudeCode ? "ANTHROPIC_API_KEY" : "OPENAI_API_KEY";

    /// <summary>
    /// What the agent's process sees beyond Harbor's own. Claude Code: the base URL and every model alias set to the
    /// assistant's model, explicitly. Codex and Qwen Code: the base URL (Harbor writes Codex's into its config.toml; Qwen
    /// Code takes the model from model_name). nb: the variables its config's provider entry names for its endpoint.
    /// </summary>
    public static Dictionary<string, string> AgentEnv(Assistant assistant, AgentRoute route) => assistant.Agent switch
    {
        Assistant.ClaudeCode => new()
        {
            ["ANTHROPIC_BASE_URL"] = route.BaseUrl!,
            ["ANTHROPIC_DEFAULT_OPUS_MODEL"] = assistant.Model!,
            ["ANTHROPIC_DEFAULT_SONNET_MODEL"] = assistant.Model!,
            ["ANTHROPIC_DEFAULT_HAIKU_MODEL"] = assistant.Model!,
            ["CLAUDE_CODE_SUBAGENT_MODEL"] = assistant.Model!,
        },
        Assistant.Codex or Assistant.QwenCode => new() { ["OPENAI_BASE_URL"] = route.BaseUrl! },
        _ => new(route.Env ?? []),
    };

    /// <summary>
    /// The agent's container reaches only the model endpoint's host, exactly as the base URL spells it (Harbor's allowlist
    /// matches names exactly), or nothing when there is no endpoint. The environment carries the same policy as the
    /// agent's phase: Harbor applies a phase's policy only while the phase runs and the environment's the rest of the
    /// time, so under a public environment a process the agent left running had the internet once its phase ended, and
    /// between the stages of a try (seen 2026-11-25, project/learnings/harbor.md). The image still builds with network,
    /// which is the engine's and not the policy's; the verifier has none, so the image restores packages. A bridged
    /// task is held to the same: its image holds the ACP bridge (BridgeInstall), so nothing is installed in the
    /// container (issue 14). A bridged task's diff leaves out the bridge's acpx config, which Harbor writes into the
    /// work directory (its exec's default cwd, the image's WORKDIR).
    /// </summary>
    static string Network(AgentRoute route, Fixture fixture) =>
        Hosts(route, fixture) is { Count: > 0 } hosts ? $"network_mode = \"allowlist\"\nallowed_hosts = [{string.Join(", ", hosts.Select(Toml))}]" : "network_mode = \"no-network\"";

    /// <summary>
    /// The hosts a task's agent may reach: its model's, then those the fixture names (image.allowed_hosts), then those its
    /// services ask their models at (image.models, as this machine serves them), each once and as spelled. A service is in
    /// the agent's network namespace, so what it reaches the agent reaches.
    /// </summary>
    public static List<string> Hosts(AgentRoute route, Fixture fixture) =>
        [.. new[] { route.Host }.OfType<string>().Concat(fixture.Def.Image?.AllowedHosts ?? []).Concat(fixture.ModelHosts()).Distinct()];

    static string TaskToml(Exam exam, StageDef c, AgentRoute route, bool bridged, string? name = null, string? description = null) => TaskToml(exam, c, Network(route, exam.FixtureOf(c)!), bridged, name, description);

    /// <summary>
    /// A fixture's image.ready as Harbor's health check, which Harbor runs in the agent's container and whose failure ends
    /// the trial before the agent is started: the environment's (waited on for the whole timeout, before the first stage)
    /// or a step's (asked three times, since by then the services have answered once and one that does not has exited).
    /// </summary>
    static string Ready(Fixture fixture, string table, bool wait) => fixture.Def.Image?.Ready is not { } ready ? "" : $"""

        [{table}.healthcheck]
        command = {Toml(ready.Command!)}
        timeout_sec = 15.0
        interval_sec = 2.0
        start_interval_sec = 2.0
        start_period_sec = {(wait ? ready.Timeout : 0):0.0##}
        retries = {(wait ? 1 : 3)}

        """;

    static string TaskToml(Exam exam, StageDef c, string network, bool bridged, string? name, string? description) => $"""
        version = "1.0"

        [task]
        name = {Toml($"auspex/{name ?? c.Id}")}
        description = {Toml(description ?? Exam.Describe(c))}

        [agent]
        timeout_sec = {exam.Def.Limits!.WallMs!.Value / 1000.0:0.0##}
        {network}

        [environment]
        build_timeout_sec = 1800.0
        {network}
        {Ready(exam.FixtureOf(c)!, "environment", wait: true).TrimEnd()}

        [verifier]
        timeout_sec = 900.0
        environment_mode = "separate"
        network_mode = "no-network"

        [[verifier.collect]]
        command = {Toml($"cd {Workdir} && git add -A -- . ':(exclude){Layout.ConversationFile}'{(bridged ? " ':(exclude).acpxrc.json'" : "")} && git diff --cached --binary {StartCommit} > {DiffInContainer}")}

        """ + Evidence(exam.FixtureOf(c)!);

    /// <summary>
    /// What a fixture's services hand the checks (image.collect, issue 17), at the task's level so that every stage's
    /// verifier gets it: a collect hook that runs the command in the service, and an artifact from the service at the
    /// path, which Harbor downloads and uploads into the separate verifier at that same path. Harbor runs a service's
    /// hooks after the agent's phase and after the diff is taken, and on the last stage with the agent's container stopped.
    /// </summary>
    static string Evidence(Fixture fixture) => string.Concat((fixture.Def.Image?.Collect ?? []).Select(c => $"""

        [[verifier.collect]]
        service = {Toml(c.Service!)}
        command = {Toml(c.Command!)}

        [[artifacts]]
        service = {Toml(c.Service!)}
        source = {Toml(c.Path!)}

        """));

    /// <summary>
    /// The fixture as a commit in the work directory, so the diff after the agent is the change; the fixture's own
    /// setup after it; then the agent, pinned, so a trial installs nothing and needs no network to start.
    /// </summary>
    static string Dockerfile(Fixture fixture, Assistant assistant, string? nbImage, List<(string Name, string Value)>? args = null, bool bridged = false)
    {
        var image = fixture.Def.Image!;
        var sb = new StringBuilder();
        // The fixture by its id only, here and in the commit below: its hash made every edit to repo/ a change to the Dockerfile and to
        // the commit the agent finds, so a start through Harbor could never be found the same after files moved between a value and the
        // fixture (slice 4b of plans/whole-configurations-build.md). What repo/ holds is in the start by content.
        sb.Append($"# Compiled by auspex from fixture {fixture.Id} for agent {assistant.Agent} {(assistant.IsVendor ? assistant.AgentVersion : nbImage)}.\n");
        sb.Append($"FROM {image.From}\n");
        // A configuration's parameters, for the image's own steps to act on. Build arguments, so they are not in the agent's environment:
        // a parameter can say what is planted.
        foreach (var (name, value) in args ?? []) sb.Append($"ARG {name}={JsonSerializer.Serialize(value)}\n");
        sb.Append("ENV NO_COLOR=1");
        foreach (var (k, v) in image.Env ?? []) sb.Append($" {k}={JsonSerializer.Serialize(v)}");
        sb.Append('\n');
        sb.Append($"COPY repo {Workdir}\n");
        sb.Append($"WORKDIR {Workdir}\n");
        sb.Append($"RUN git init -q && git add -A && git -c user.name=auspex -c user.email=auspex@localhost commit -qm {Shell($"fixture {fixture.Id}")}\n");
        foreach (var command in image.Run ?? []) sb.Append($"RUN {command}\n");
        sb.Append(AgentInstall(assistant, $"--from={nbImage} /opt/nb"));
        if (bridged) sb.Append(BridgeInstall);
        return sb.ToString();
    }

    /// <summary>
    /// The agent at its pin. nb comes from auspex's nb layer (the publish auspex.json names, tagged by its hash), so the
    /// image holds that binary and nothing it was built from.
    /// </summary>
    static string AgentInstall(Assistant assistant, string nbSource) => assistant.Agent switch
    {
        Assistant.Nb => $"""
            COPY {nbSource} /opt/nb
            ENV DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1
            RUN /opt/nb/nb --version

            """,
        Assistant.ClaudeCode => $"""
            RUN apt-get update -q && apt-get install -y -q --no-install-recommends procps >/dev/null && rm -rf /var/lib/apt/lists/* \
             && curl -fsSL https://downloads.claude.ai/claude-code-releases/bootstrap.sh | bash -s -- {assistant.AgentVersion} \
             && /root/.local/bin/claude --version

            """,
        // Node from nvm under ~/.nvm, where Harbor's agents look for it, so their version checks find the pin.
        Assistant.Codex => $"""
            RUN apt-get update -q && apt-get install -y -q --no-install-recommends ripgrep procps >/dev/null && rm -rf /var/lib/apt/lists/* \
             && {NodeInstall} \
             && npm install -g @openai/codex@{assistant.AgentVersion} >/dev/null && codex --version \
             && ln -sf "$(command -v node)" /usr/local/bin/node && ln -sf "$(command -v codex)" /usr/local/bin/codex

            """,
        Assistant.QwenCode => $"""
            RUN {NodeInstall} \
             && npm install -g @qwen-code/qwen-code@{assistant.AgentVersion} >/dev/null && qwen --version

            """,
        _ => throw new InvalidOperationException($"no install for agent {assistant.Agent}"),
    };

    /// <summary>
    /// The script check contract inside the verifier: the paths the scripts see are the container's, and what has no
    /// meaning there (the attempt's directory and number, nb, a runner) is empty. There is no transcript in the verifier: a check that
    /// reads one cannot run there yet.
    /// </summary>
    static string VerifierEnv(Exam exam, string key, StageDef task)
    {
        var values = new Dictionary<string, string>
        {
            ["AUSPEX_EXAM_DIR"] = "/tests/exam",
            ["AUSPEX_FIXTURE"] = "/tests/fixture",
            ["AUSPEX_EXAM"] = exam.Id,
            ["AUSPEX_CONFIGURATION"] = key,
            ["AUSPEX_STAGE"] = task.Id!,
            ["AUSPEX_TRY_NUMBER"] = "",
            ["AUSPEX_ATTEMPT_DIR"] = "",
            ["AUSPEX_WORK"] = Workdir,
            ["AUSPEX_WORK_MOUNT"] = Workdir,
            ["AUSPEX_STAGE_JSON"] = JsonSerializer.Serialize(task with { When = null }, Exam.JsonOptions),
            ["AUSPEX_EXPECT"] = exam.ExpectFor(task)?.ToJsonString() ?? "{}",
            ["AUSPEX_TRANSCRIPT"] = "",
            ["AUSPEX_DIFF"] = DiffInContainer,
            ["AUSPEX_RUNNER"] = "",
            ["AUSPEX_NB"] = "",
            ["AUSPEX_NB_CONFIG"] = "",
            ["AUSPEX_CONTAINER"] = "",
        };
        // What the fixture's services handed over, where Harbor put it in this container: the path it had in the service.
        foreach (var collect in exam.FixtureOf(task)?.Def.Image?.Collect ?? []) values[collect.Variable] = collect.Path!;
        // Declared axes and text parameters, as a hook or a check has them on the bare path. A tree is files and a secret is kept out of files.
        if (exam.Configurations.Of(key) is { } configuration)
        {
            Scenarios.Tell(values, key);
            var fixture = exam.FixtureOf(task);
            var given = exam.Configurations.Params(configuration, exam.Def, fixture, exam.Dir);
            foreach (var (name, declared) in (exam.Def.Params ?? []).Concat(fixture?.Def.Params ?? []))
                if (declared.Tree != true && declared.Secret != true) values["AUSPEX_PARAM_" + name] = given.GetValueOrDefault(name) ?? "";
        }
        return "# The script check contract, as the verifier sees it. Compiled by auspex.\n"
            + string.Concat(values.Select(kv => $"export {kv.Key}={Shell(kv.Value)}\n"));
    }

    /// <summary>
    /// The verifier: the attempt's diff on the clean fixture commit, then each script check the task carries, in declared
    /// order. One reward key per check: 1 pass, 0 fail, 2 needs-judge; any other exit leaves the key out, which is
    /// error. Each check's output is kept as verifier/&lt;check&gt;.out and its exit code as &lt;check&gt;.exit.
    /// </summary>
    static string TestScript(Exam exam, StageDef task)
    {
        var sb = new StringBuilder("""
            #!/bin/bash
            # Compiled by auspex: the run's diff on the fixture commit, then one reward key per script check.
            set -uo pipefail
            out=/logs/verifier
            . /tests/env.sh
            cd /app
            if [ -s "$AUSPEX_DIFF" ] && ! git apply --whitespace=nowarn "$AUSPEX_DIFF" > "$out/apply.out" 2>&1; then
              echo '{}' > "$out/reward.json"; exit 0
            fi
            rewards=()
            check() {
              local name=$1 script=$2 rc
              chmod +x "$script" 2>/dev/null
              (cd "$out" && "$script") > "$out/$name.out" 2>&1; rc=$?
              echo "$rc" > "$out/$name.exit"
              case $rc in 0) rewards+=("\"$name\": 1") ;; 1) rewards+=("\"$name\": 0") ;; 2) rewards+=("\"$name\": 2") ;; esac
            }

            """);
        // The checks' container starts its own copy of the fixture's services, as late as the agent's did: the checks wait for them too.
        // Where they never answer the checks run all the same, and each says what it found; ready.out keeps the command's last words.
        if (exam.FixtureOf(task)!.Def.Image?.Ready is { } ready)
            sb.Append($"ready_by=$((SECONDS + {(int)Math.Min(ready.Timeout, 600)}))\nuntil bash -c {Shell(ready.Command!)} > \"$out/ready.out\" 2>&1; do [ \"$SECONDS\" -ge \"$ready_by\" ] && break; sleep 2; done\n");
        foreach (var (name, check) in exam.ChecksFor(task))
        {
            // A script that reads the record runs on the host over the attempt's files, never here.
            if (check.Spec["script"] is not JsonValue v || !v.TryGetValue<string>(out var script) || Checks.OfRecord(check.Spec)) continue;
            var root = check.Level == "fixture" ? "/tests/fixture" : "/tests/exam";
            sb.Append($"check {Shell(name)} {Shell($"{root}/{script}")}\n");
        }
        sb.Append("""
            (IFS=,; echo "{${rewards[*]}}") > "$out/reward.json"

            """);
        return sb.ToString();
    }

    /// <summary>
    /// For each script check the task carries now, why the verdict an attempt made from this compiled task holds for it may not
    /// be the check's as it stands, keyed by check; a check missing from the result is current. The verifier ran what the run
    /// compiled into <paramref name="taskDir"/>/tests/, so that copy is compared with what compile would write today: the
    /// check's line in test.sh (which script, from which level), every file the scripts could read (the exam directory and
    /// the fixture beside its source, less the definition files auspex reads itself and hands over through the environment and
    /// each one's own README.md),
    /// and the expected values env.sh exported. Any file counts, since a script reads what it likes (acceptance tests, a
    /// service), except another check's script. With no compiled copy, every script check is reported, since nothing shows
    /// its verdict is current.
    /// </summary>
    public static Dictionary<string, string> Outdated(string? taskDir, Exam exam, StageDef task, string key)
    {
        var names = exam.ChecksFor(task).Where(k => Checks.NeedsWorld(k.Value.Spec)).Select(k => k.Key).ToList();
        var tests = taskDir is null ? null : Path.Combine(taskDir, "tests");
        if (names.Count == 0) return [];
        var (testScript, envScript) = taskDir is null ? (null, null) : (VerifierFile(taskDir, exam, task, "test.sh"), VerifierFile(taskDir, exam, task, "env.sh"));
        if (tests is null || !File.Exists(testScript) || !File.Exists(envScript))
            return names.ToDictionary(n => n, _ => "its run kept no compiled copy of its script checks, so nothing shows this verdict is the check's as it is now; make the attempt again");

        var root = Path.GetDirectoryName(Path.GetDirectoryName(exam.Dir))!;
        var fixture = exam.FixtureOf(task)!;
        var changed = ChangedFiles(Path.Combine(tests, "exam"), exam.Dir, root, ExamDefinition)
            .Concat(ChangedFiles(Path.Combine(tests, "fixture"), fixture.Dir, root, FixtureDefinition(fixture))).ToList();
        string? Line(IEnumerable<string> lines, string prefix) => lines.FirstOrDefault(l => l.StartsWith(prefix, StringComparison.Ordinal));
        var expectThen = Line(File.ReadLines(envScript!), "export AUSPEX_EXPECT=");
        var expectNow = Line(VerifierEnv(exam, key, task).Split('\n'), "export AUSPEX_EXPECT=");
        var then = File.ReadAllLines(testScript!);
        var now = TestScript(exam, task).Split('\n');

        // Another check's script is that check's business: editing one script outdates its own check, not every check beside it.
        string FromVerifier(string path) => Path.GetRelativePath(root, path.StartsWith("/tests/fixture/", StringComparison.Ordinal)
            ? Path.Combine(fixture.Dir, path["/tests/fixture/".Length..]) : Path.Combine(exam.Dir, path["/tests/exam/".Length..])).Replace('\\', '/');
        var scripts = then.Concat(now).Select(l => Regex.Match(l, @"^check '[^']*' '(/tests/(?:exam|fixture)/[^']*)'$")).Where(m => m.Success)
            .Select(m => FromVerifier(m.Groups[1].Value)).ToHashSet();

        var outdated = new Dictionary<string, string>();
        foreach (var name in names)
        {
            var prefix = $"check {Shell(name)} ";
            var (lineThen, lineNow) = (Line(then, prefix), Line(now, prefix));
            var script = Regex.Match(lineNow!, @"'(/tests/(?:exam|fixture)/[^']*)'$") is { Success: true } m ? FromVerifier(m.Groups[1].Value) : "";
            var relevant = changed.Where(f => f == script || !scripts.Contains(f)).OrderBy(f => f != script).ToList();
            var why = lineThen is null ? "this check did not exist when the attempt was made, so the verifier never ran it"
                : lineThen != lineNow ? "this check ran another script when the attempt was made"
                : relevant.Count > 0 ? $"changed since the attempt was made: {Listed(relevant)}, so the verdict on file may not be this check's as it is now"
                : expectThen != expectNow ? "the task's expected values changed since the attempt was made, and the verifier ran with the old ones"
                : null;
            if (why is not null) outdated[name] = $"{why}; make the attempt again";
        }
        return outdated;

        static string Listed(List<string> files) => files.Count <= 3 ? string.Join(", ", files) : $"{string.Join(", ", files.Take(3))} and {files.Count - 3} more";
    }

    /// <summary>
    /// A Markdown file at the top of an exam's or a fixture's directory is for people: a README (2026-11-27, when
    /// correcting one word in tern-docs' would have meant making its tries again), the plan an agent wrote before the
    /// exam, notes (2026-12-10, when editing one outdated every script check of the first outside exam). Changing one
    /// does not outdate a verdict, and none is compiled into a task. A file a script reads is kept in a subdirectory,
    /// or is not Markdown.
    /// </summary>
    static bool ForPeople(string relative) => !relative.Contains('/') && relative.EndsWith(".md", StringComparison.Ordinal);

    /// <summary>
    /// A file under record/ at the top of an exam's or a fixture's directory is the host's: a script that reads only what a
    /// try kept, or something such a script reads. None is compiled into a task and none outdates a verdict, which is what
    /// lets one be written, changed, renamed or deleted after the tries are made.
    /// </summary>
    static bool ForHost(string relative) => relative.StartsWith(Layout.RecordDir + "/", StringComparison.Ordinal);

    /// <summary>What auspex reads from an exam directory itself; a script sees its checks and expected values through the environment, and the rest is in the task's hash.</summary>
    static bool ExamDefinition(string relative) =>
        relative is Layout.ExamFile or Layout.CombinationsFile or Layout.BuiltFile or Layout.RetiredFile or Layout.KeptFile or Layout.AnalysisFile or Layout.AnalysisStampFile
        || ForPeople(relative) || ForHost(relative)
        || relative.StartsWith(Layout.PredictionsDir + "/", StringComparison.Ordinal) && relative.EndsWith(".json", StringComparison.Ordinal);

    /// <summary>What auspex reads from a fixture directory itself, and its source, which reaches the verifier as the image's commit and not as a file under tests/.</summary>
    static Func<string, bool> FixtureDefinition(Fixture fixture)
    {
        var source = Path.GetRelativePath(fixture.Dir, fixture.SourceDir ?? Path.Combine(fixture.Dir, "repo")).Replace('\\', '/') + "/";
        return relative => relative is Layout.FixtureFile || ForPeople(relative) || ForHost(relative) || relative.StartsWith(source, StringComparison.Ordinal);
    }

    /// <summary>The files that differ between a compiled copy and the directory it was copied from, by content, added or removed, as paths from the repository root.</summary>
    static IEnumerable<string> ChangedFiles(string copy, string dir, string root, Func<string, bool> skip)
    {
        var excluded = new HashSet<string> { ".git" };
        var then = Directory.Exists(copy) ? Tree.Files(copy, excluded).Where(f => !skip(f.Relative)).ToDictionary(f => f.Relative, f => f.Full) : [];
        var now = Tree.Files(dir, excluded).Where(f => !skip(f.Relative)).ToDictionary(f => f.Relative, f => f.Full);
        return then.Keys.Union(now.Keys).Order(StringComparer.Ordinal)
            .Where(f => !then.TryGetValue(f, out var a) || !now.TryGetValue(f, out var b) || !File.ReadAllBytes(a).AsSpan().SequenceEqual(File.ReadAllBytes(b)))
            .Select(f => Path.GetRelativePath(root, Path.Combine(dir, f)).Replace('\\', '/'));
    }

    /// <summary>The fixture's source as a plain tree: no .git, since the image commits it itself, so an unchanged fixture is a cached layer.</summary>
    static void CopyRepo(Fixture fixture, string dest)
    {
        if (fixture.Source.Git is not null)
        {
            if (Checkout.Materialise(fixture, dest) is { } error) throw new AuspexException($"fixture {fixture.Id}: {error}");
            Directory.Delete(Path.Combine(dest, ".git"), recursive: true);
            return;
        }
        foreach (var (relative, full) in fixture.SourceFiles())
        {
            var to = Path.Combine(dest, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(to)!);
            File.Copy(full, to);
        }
    }

    static void CopyTree(string from, string to, HashSet<string> skip)
    {
        Directory.CreateDirectory(to);
        foreach (var file in Directory.GetFiles(from))
        {
            var dest = Path.Combine(to, Path.GetFileName(file));
            File.Copy(file, dest, overwrite: true);
            File.SetUnixFileMode(dest, File.GetUnixFileMode(file));
        }
        foreach (var dir in Directory.GetDirectories(from).Where(d => !skip.Contains(Path.GetFullPath(d)) && Path.GetFileName(d) != ".git" && !Tree.Litter.Contains(Path.GetFileName(d))))
            CopyTree(dir, Path.Combine(to, Path.GetFileName(dir)), skip);
    }

    /// <summary>Node 22 by nvm, as Harbor's own installs do it. NVM_DIR is explicit: under RUN's /bin/sh, nvm.sh cannot find its own directory and installs Node elsewhere.</summary>
    const string NodeInstall = """export NVM_DIR="$HOME/.nvm" && curl -fsSL https://raw.githubusercontent.com/nvm-sh/nvm/v0.40.2/install.sh | env -u NODE_VERSION bash >/dev/null && . "$NVM_DIR/nvm.sh" && nvm install 22 >/dev/null && nvm alias default 22 >/dev/null""";

    /// <summary>The acpx Harbor's ACP bridge installs at the Harbor pin (bridges/acp.py, ACPX_NPM_VERSION); oracle_user.py holds the image to Harbor's own number.</summary>
    const string AcpxVersion = "0.11.2";

    /// <summary>
    /// Harbor's ACP bridge in the image, as Harbor installs it in a container on every trial (bridges/acp.py,
    /// install_acpx): Node 22 by nvm unless the image's Node is 20 or later, acpx at the pin, a wrapper at
    /// /usr/local/bin/acpx that keeps acpx on that Node, and Node itself there only when the image had none, since a
    /// repository may depend on an older one. oracle_user.py replaces Harbor's install with a check of the version.
    /// </summary>
    static readonly string BridgeInstall = $$"""
        RUN _node="$(command -v node || true)"; export NVM_DIR="$HOME/.nvm"          && if [ "$(node --version 2>/dev/null | sed 's/^v//' | cut -d. -f1)" -ge 20 ] 2>/dev/null; then :; else {{NodeInstall}}; fi          && npm install -g acpx@{{AcpxVersion}} >/dev/null          && if [ "$(readlink -f "$(command -v acpx)")" != "$(readlink -f /usr/local/bin/acpx)" ]; then rm -f /usr/local/bin/acpx && printf '#!/bin/sh\nexec "%s" "%s" "$@"\n' "$(command -v node)" "$(command -v acpx)" > /usr/local/bin/acpx && chmod 755 /usr/local/bin/acpx; fi          && if [ -z "$_node" ]; then ln -sf "$(readlink -f "$(command -v node)")" /usr/local/bin/node; fi          && /usr/local/bin/acpx --version

        """;

    static readonly JsonSerializerOptions TomlString = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>A TOML basic string: JSON's escapes are TOML's.</summary>
    static string Toml(string value) => JsonSerializer.Serialize(value, TomlString);

    /// <summary>A single-quoted shell word.</summary>
    static string Shell(string value) => "'" + value.Replace("'", "'\\''") + "'";
}
