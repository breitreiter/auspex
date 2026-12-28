using System.Text.Json.Nodes;

namespace Auspex;

/// <summary>
/// A run's Harbor, as its log entry keeps it: the pinned release and the hash of the tasks compiled for it; with nb, the nb layer its images copy (auspex.json harbor.nb, tagged by content); the container
/// engine every attempt runs on (auspex.json harbor.engine), which holds that layer. Engine defaults to docker because an entry
/// that names none was written when docker was the default, and its tries were made on it.
/// </summary>
record ResolvedHarbor(string Version, string TasksHash, string? NbImage = null, string Engine = "docker", ResolvedRelay? Relay = null);

/// <summary>
/// One attempt's trial: Harbor's job file in the attempt, then `uv tool run harbor@&lt;pin&gt; run` on it with telemetry off and
/// the model key in that one process's environment, never on disk. Harbor's job directory stays in the attempt as the full
/// record; ingest lifts what auspex reads out of it.
/// </summary>
static class HarborRun
{
    /// <summary>What the image build, the verifier and Harbor's own start may add to the agent's wall limit before auspex stops waiting.</summary>
    static readonly TimeSpan Overhead = TimeSpan.FromSeconds(1800 + 900 + 600);

    /// <summary>
    /// The pin covers Harbor, not what it depends on (litellm is `&gt;=1.92.0`), so uv resolves the rest fresh each time
    /// and a poisoned release reaches the next run: litellm 1.107.0 (2026-10-21) was on PyPI for two hours. Hijacked
    /// releases are pulled within hours, so nothing younger than a week is a candidate. It applies to Harbor too: a pin
    /// bumped to a release under a week old fails to resolve until it ages.
    /// </summary>
    const string Cooldown = "7 days";

    // uv takes a pre-release of a dependency on its own (0.13.6 chose supabase 3.0.0a3 for Harbor 0.26.0's
    // `supabase>=2.28.2`, whose postgrest 3 alpha has no APIError, and every trial failed to start on 2026-12-17):
    // nothing Harbor runs on is an alpha.
    static readonly string[] Releases = ["--prerelease", "disallow"];

    /// <summary>uv's arguments for `harbor run` on the job file in the working directory.</summary>
    public static string[] UvArgs(string version) => [.. Pinned(version), "run", "--config", Layout.HarborJobFile];

    /// <summary>uv's arguments up to Harbor itself, at its pin and under the cooldown; Harbor's own follow.</summary>
    public static string[] Pinned(string version) => ["tool", "run", "--exclude-newer", Cooldown, .. Releases, $"harbor@{version}"];

    /// <summary>
    /// nb's layer: the self-contained publish auspex.json harbor.nb names, as a local image holding only /opt/nb,
    /// tagged by the publish's content hash and built once in the engine's store. An nb image copies it, so the
    /// binary that runs is the one hashed, and its version is asked of it here. Podman keeps a local image under
    /// localhost/, so the tag says so rather than leave a build to resolve a short name.
    /// </summary>
    public static (string Tag, string Version) NbImage(string publishDir, HarborConfig harbor)
    {
        var engine = harbor.Engine;
        var binary = Path.Combine(publishDir, "nb");
        if (!File.Exists(binary)) throw new AuspexException($"no nb binary in {publishDir} (exams/auspex.json harbor.nb): name the nb directory of an auspex release (install.sh prints it), or publish one with `dotnet publish nb.csproj -c Release -r linux-x64 --self-contained -o <dir>` in nb's repository");
        var asked = Subprocess.Run(binary, ["--version"], publishDir, new Dictionary<string, string> { ["NO_COLOR"] = "1" });
        if (!asked.Started || asked.ExitCode != 0) throw new AuspexException($"{binary} --version failed: {(asked.Started ? asked.FirstStderrLine : asked.Stderr)}");
        var tag = NbTag(publishDir, harbor);
        if (Subprocess.Run(engine, ["image", "inspect", tag], publishDir) is not { Started: true, ExitCode: 0 })
        {
            var built = Subprocess.Run(engine, ["build", "-q", "-t", tag, "-f", "-", "."], publishDir, stdin: "FROM scratch\nCOPY . /opt/nb\n");
            if (!built.Started || built.ExitCode != 0) throw new AuspexException($"could not build nb's layer {tag} from {publishDir}: {(built.Started ? built.FirstStderrLine : built.Stderr)}");
        }
        return (tag, asked.Stdout.Trim().Split('+')[0]);
    }

    /// <summary>The tag of nb's layer, from the publish's content alone: what a compiled Dockerfile names, with nothing built.</summary>
    public static string NbTag(string publishDir, HarborConfig harbor) =>
        (harbor.Engine == "podman" ? "localhost/" : "") + "auspex-nb:" + Tree.Hash(publishDir, new HashSet<string>()).Split(':')[1][..16];

    /// <summary>What the engine needs of the machine, checked before the first attempt.</summary>
    public static void Preflight(HarborConfig harbor)
    {
        if (harbor.Engine == "podman") CheckPodman();
    }

    /// <summary>
    /// Whether a host an agent is to reach has an address inside the range a local engine gives its container networks by
    /// default, and the sentence that says so, or null. A container then takes the address for a neighbour on its own
    /// network and never leaves it, and the attempt times out with nothing to say why (seen on golem, 2026-11-25, under
    /// Docker: the Wi-Fi was 172.17.1.0/24 and Docker's bridge 172.17.0.0/16). A warning and never a refusal: the ranges are the
    /// engines' defaults, which a machine may have moved, and only a network in use at the address collides.
    /// </summary>
    public static string? SubnetWarning(string engine, string host, Func<string, System.Net.IPAddress[]> resolve)
    {
        System.Net.IPAddress[] addresses;
        try { addresses = System.Net.IPAddress.TryParse(host.Trim('[', ']'), out var literal) ? [literal] : resolve(host); }
        catch (Exception e) when (e is System.Net.Sockets.SocketException or ArgumentException) { return null; }
        foreach (var b in addresses.Where(a => a.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork).Select(a => a.GetAddressBytes()))
        {
            var range = engine switch
            {
                "podman" when b[0] == 10 && b[1] is 88 or 89 => "10.88.0.0 to 10.89.255.255",
                _ => null,
            };
            if (range is not null)
                return $"{host} is at {string.Join('.', b)}, inside the range {engine} gives its container networks by default ({range}). If a trial's network takes that address, the agent's container looks for {host} among its neighbours and the attempt times out. If attempts time out, move the engine's address pools off that range, or reach {host} at another address";
        }
        return null;
    }

    /// <summary>
    /// A host an agent is to reach by a name with no dot in it (`library`), and the sentence that says so, or null. Inside
    /// a task's container such a name resolves only through the search list, which a statically linked agent does not
    /// try: Codex, a musl binary, asked for the bare name and failed every lookup until its timeout, while Claude Code
    /// and Qwen Code on glibc resolved it (seen under Docker, 2026-11; not measured again on podman). A warning and never
    /// a refusal: on some machines it resolves.
    /// </summary>
    public static string? DotlessWarning(string host) =>
        host.Contains('.') || host.Contains(':') || HostRelay.Loopback(host) ? null
        : $"{host} is a name with no dot in it. Inside a container it resolves only through the search list, which a statically linked agent (Codex) does not try, so its every call can fail to look the name up until the attempt times out. Spell it in full where the route is given ({host}.lan, or whatever this network's domain is)";

    /// <summary>
    /// Under podman, what would fail a trial partway that is cheap to see first: the compose frontend `podman compose`
    /// delegates to, the banner it prints before delegating, and whether short names resolve. Harbor's egress sidecar builds `FROM gogost/gost`, which podman
    /// refuses with no search registry; podman-compose has no `compose ls` (Harbor's preflight) and rejects
    /// `exec --no-TTY` (the allowlist phase). Seen with Harbor 0.24.0 (project/learnings/harbor.md).
    /// </summary>
    public static void CheckPodman()
    {
        var compose = Subprocess.Run("podman", ["compose", "version"], Directory.GetCurrentDirectory());
        var registries = Subprocess.Run("podman", ["info", "--format", "{{json .Registries}}"], Directory.GetCurrentDirectory());
        var problems = PodmanProblems(compose is { Started: true, ExitCode: 0 } ? compose.Stdout : null, registries is { Started: true, ExitCode: 0 } ? registries.Stdout : null, compose.Stderr);
        if (problems.Count > 0) throw new AuspexException(string.Join("\n", problems));
    }

    /// <summary>The problems in `podman compose version` (its output and its stderr) and `podman info`'s registries, either output null when the command failed.</summary>
    public static List<string> PodmanProblems(string? composeVersion, string? registries, string? composeStderr = null)
    {
        var problems = new List<string>();
        // Harbor reads `compose exec` output with stderr in it, so this banner becomes part of every version an agent's
        // setup asks the image for: Codex reinstalls (and fails), auspex's Qwen Code agent refuses the image.
        if (composeStderr?.Contains("Executing external compose provider") == true)
            problems.Add("harbor.engine is podman, but `podman compose` announces its provider on every call, which Harbor reads as agent output: add compose_warning_logs = false under [engine] in ~/.config/containers/containers.conf");
        if (composeVersion is null)
            problems.Add("harbor.engine is podman, but `podman compose version` failed: install docker-compose v2 (Ubuntu: docker-compose-v2) and start the API socket with `systemctl --user enable --now podman.socket`");
        else if (!composeVersion.Contains("Docker Compose", StringComparison.OrdinalIgnoreCase))
            problems.Add($"harbor.engine is podman, but `podman compose` runs {composeVersion.Split('\n')[0].Trim()}; Harbor drives docker-compose v2 only (podman-compose has no `compose ls` and rejects `exec --no-TTY`). Install docker-compose v2, and with both installed set PODMAN_COMPOSE_PROVIDER to its path");
        var search = registries is null ? null : (JsonNode.Parse(registries) as JsonObject)?["search"] as JsonArray;
        if (search is not { Count: > 0 })
            problems.Add("harbor.engine is podman, but short image names do not resolve, and Harbor's egress sidecar is built from one (gogost/gost): add unqualified-search-registries = [\"docker.io\"] to ~/.config/containers/registries.conf");
        return problems;
    }

    /// <summary>Run the trial. Returns the trial directory, or why there is none (infrastructure: the attempt fails).</summary>
    public static (string? TrialDir, string? Failure) Trial(string uv, string version, string engine, string attemptDir, Assistant assistant, string taskDir, AgentRoute route, long wallMs, string agentsDir, NbAttempt? nb = null, OracleAttempt? oracle = null, IReadOnlyDictionary<string, string>? services = null)
    {
        var harborDir = Path.Combine(attemptDir, Layout.HarborDir);
        if (Directory.Exists(harborDir)) Directory.Delete(harborDir, recursive: true);   // an attempt made again starts clean
        Directory.CreateDirectory(harborDir);
        var jobsDir = Path.Combine(harborDir, "jobs");
        var timeout = TimeSpan.FromMilliseconds(wallMs) + Overhead;
        Runner.WriteJson(Path.Combine(harborDir, Layout.HarborJobFile), HarborCompile.Job(assistant, taskDir, jobsDir, route, nb, engine, oracle));

        var env = new Dictionary<string, string> { ["HARBOR_TELEMETRY"] = "off", ["NO_COLOR"] = "1" };
        if (route is { KeyEnv: { } name, ApiKey: { } key }) env[name] = key;
        // What the fixture's services are handed (their models' endpoints and keys): the compose file names the variables, and compose fills them in from here.
        foreach (var (variable, value) in services ?? new Dictionary<string, string>()) env[variable] = value;
        // nb's and Qwen Code's agents, and the oracle's simulated user, are auspex's own, imported from the log entry's harbor/agents/.
        if (HarborCompile.IsOwnAgent(assistant) || oracle is not null) env["PYTHONPATH"] = agentsDir;
        // Auspex outlives an interrupt for as long as it takes to end Harbor and remove what the trial left.
        using var interrupt = new Interrupt();
        var result = Subprocess.Run(uv, UvArgs(version), harborDir, env,
            stdoutFile: Path.Combine(harborDir, Layout.HarborLogFile), stderrFile: Path.Combine(harborDir, "harbor.stderr.log"), timeout: timeout, stop: interrupt.Token);
        if (!result.Started) return (null, $"could not start Harbor: {result.Stderr} (exams/auspex.json harbor.uv)");
        if (interrupt.Token.IsCancellationRequested)
            throw new AuspexInterrupted($"interrupted: Harbor was ended. {TearDown(engine, jobsDir)} The try is not counted; the next `auspex run` makes it again.");
        if (result.TimedOut) return (null, $"Harbor did not finish within {timeout.TotalMinutes:0} minutes; killed. {TearDown(engine, jobsDir)}");

        var trial = Directory.Exists(Path.Combine(jobsDir, "job"))
            ? Directory.GetDirectories(Path.Combine(jobsDir, "job")).FirstOrDefault(d => File.Exists(Path.Combine(d, "result.json")))
            : null;
        if (trial is null)
        {
            var stderr = File.ReadAllLines(Path.Combine(harborDir, "harbor.stderr.log")).Select(l => l.Trim()).LastOrDefault(l => l.Length > 0);
            return (null, $"Harbor exited {result.ExitCode} without a trial: {stderr}");
        }
        return (trial, null);
    }

    /// <summary>
    /// Whether something in the engine is a trial's, by its name. A trial runs several compose projects, its environment
    /// (`&lt;trial&gt;__env`) and a verifier for the task or for each step (`&lt;trial&gt;__verifier__&lt;step&gt;`), each named from
    /// the trial's directory the way docker-compose names a project (lower case). A project names its containers
    /// `&lt;project&gt;-&lt;service&gt;-1`, its network `&lt;project&gt;_default` and the image it builds `&lt;project&gt;-main`, the last
    /// possibly behind a registry's path. These names are Harbor's and compose's, known here only.
    /// </summary>
    public static bool IsOfTrial(string name, string trialDirName) =>
        name[(name.LastIndexOf('/') + 1)..].StartsWith(trialDirName.ToLowerInvariant() + "__", StringComparison.Ordinal);

    /// <summary>
    /// Remove what a trial that did not end by itself left in the engine. Harbor ends a trial with `compose down --rmi
    /// local --volumes`; a kill skips it, and an interrupt ends Harbor partway through it (measured 2026-12-10: the
    /// sidecar left running, the others exited, the network), so the containers stay with the network and the images the
    /// trial built. Everything is found by the trial's name, so another try's resources are untouched. Returns one line
    /// saying what was removed.
    /// </summary>
    public static string TearDown(string engine, string jobsDir)
    {
        var jobDir = Path.Combine(jobsDir, "job");
        var trials = Directory.Exists(jobDir) ? Directory.GetDirectories(jobDir).Select(d => Path.GetFileName(d)!).Where(n => n.Contains("__")).ToList() : [];
        if (trials.Count == 0) return "No trial had started, so nothing was left in the engine.";
        bool Theirs(string name) => trials.Any(t => IsOfTrial(name, t));
        // --depend: the sidecar holds the network namespace the others joined, and is refused while they exist.
        var containers = RemoveAll(engine, ["ps", "-a", "--format", "{{.Names}}"], ["rm", "-f", "--depend", "--ignore", "-t", "2"], Theirs);
        var networks = RemoveAll(engine, ["network", "ls", "--format", "{{.Name}}"], ["network", "rm", "-f"], Theirs);
        // By name, not id: trials of one fixture build identical images, so an id can carry another trial's tag too.
        var images = RemoveAll(engine, ["images", "--format", "{{.Repository}}"], ["image", "rm"], name => Theirs(name) && name.EndsWith("-main", StringComparison.Ordinal));
        return $"Removed what trial {string.Join(", ", trials)} left in {engine}: {containers} containers, {networks} networks, {images} images.";
    }

    /// <summary>List with one engine command, keep the lines wanted, remove them with another; how many were removed.</summary>
    static int RemoveAll(string engine, string[] list, string[] remove, Func<string, bool> keep)
    {
        var listed = Subprocess.Run(engine, list, Directory.GetCurrentDirectory());
        if (!listed.Started || listed.ExitCode != 0) return 0;
        var ids = listed.Stdout.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct().Where(keep).ToArray();
        if (ids.Length == 0) return 0;
        var removed = Subprocess.Run(engine, [.. remove, .. ids], Directory.GetCurrentDirectory());
        return removed.Started && removed.ExitCode == 0 ? ids.Length : 0;
    }
}
