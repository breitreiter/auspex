using System.Text.Json.Nodes;
using Atif.Net;

namespace Auspex;

/// <summary>An agent attempt as Harbor reported it, in the manifest: the agent as it ran, the Harbor that ran it, and what it used.</summary>
record AgentTrial(string Name, string? Version, string Model, Dictionary<string, string> Kwargs, Dictionary<string, string> Env, string Harbor, string? Trial,
    long? InputTokens = null, long? CachedTokens = null, long? OutputTokens = null, double? CostUsd = null);

/// <summary>
/// An oracle attempt's simulated user on the Harbor path, in the manifest: its ending (oracle-user.json's, null when the
/// trial was killed mid-loop), the answers it sent, and the judge's tokens. The judge is a separate process, so they are
/// not in the counted core; on the bare path nb charges them to the attempt.
/// </summary>
record OracleOutcome(string? Ending, int Answers, long? JudgeInputTokens, long? JudgeOutputTokens);

/// <summary>
/// core.json: auspex's own count of an attempt, by its own definitions, from the ATIF steps, never the agent's own count.
/// A turn is one agent step (one model response); a tool call is one entry of a step's tool_calls, subagents' included,
/// or each tool a code-mode script in one calls (Calls);
/// kinds tally the calls by auspex's normalised tool kind; the duration is the agent's phase alone.
/// </summary>
record CountedCore(string ExitReason, int Turns, int ToolCalls, int Denied, Dictionary<string, int> Kinds, long? InputTokens, long? CachedTokens, long? OutputTokens, double? CostUsd, long? DurationMs = null);

/// <summary>
/// A Harbor trial into an attempt: the trajectory, the agent's native logs, the diff, the verifier's rewards and outputs,
/// and the counted core. Strict: a step or tool the agent's mapping does not know fails the attempt as adapter_unmapped
/// rather than being dropped, so a vendor or Harbor format change shows on the first attempt after the bump. The one
/// exception is a tool name the model made up and the agent refused with an error result, counted as kind "none".
/// A tool an MCP server brought (mcp__server__tool) is kind "mcp" for every agent.
/// </summary>
static class Ingest
{
    /// <summary>Each agent's tools by auspex's kind, as the trajectory names them. A tool missing here is adapter_unmapped.</summary>
    internal static readonly Dictionary<string, Dictionary<string, string>> Kinds = new()
    {
        [Assistant.ClaudeCode] = new()
        {
            ["Bash"] = "shell", ["BashOutput"] = "shell", ["KillShell"] = "shell", ["KillBash"] = "shell", ["TaskStop"] = "shell",
            ["EnterWorktree"] = "shell", ["ExitWorktree"] = "shell",
            ["Read"] = "read", ["LS"] = "read", ["NotebookRead"] = "read",
            ["Write"] = "write",
            ["Edit"] = "edit", ["MultiEdit"] = "edit", ["NotebookEdit"] = "edit",
            ["Glob"] = "search", ["Grep"] = "search",
            ["Task"] = "agent", ["Agent"] = "agent", ["ListAgents"] = "agent", ["SendMessage"] = "agent", ["Workflow"] = "agent",
            ["TodoWrite"] = "plan", ["ExitPlanMode"] = "plan",
            ["WebFetch"] = "web", ["WebSearch"] = "web",
            ["Skill"] = "skill", ["SlashCommand"] = "skill",
            ["CronCreate"] = "schedule", ["CronDelete"] = "schedule", ["CronList"] = "schedule", ["ScheduleWakeup"] = "schedule",
            ["ReportFindings"] = "ask",
            // Claude Code defers an MCP server's tools and loads them with ToolSearch before the first use (issue 29).
            ["ToolSearch"] = "meta",
        },
        // Codex's names are its rollout's (Harbor keeps them): unified exec's two calls, the older shells, apply_patch for every file change.
        [Assistant.Codex] = new()
        {
            ["exec_command"] = "shell", ["write_stdin"] = "shell", ["shell"] = "shell", ["local_shell"] = "shell", ["shell_command"] = "shell",
            ["view_image"] = "read",
            ["apply_patch"] = "edit",
            ["update_plan"] = "plan", ["get_goal"] = "plan", ["create_goal"] = "plan", ["update_goal"] = "plan",
            ["request_user_input"] = "ask",
            // The simulated user's tool (AskUser, below). Harbor's Codex trajectory names an MCP server's tool by the tool's own
            // name and drops the server's (the rollout has both: server "ask", tool "user"), so it is listed here by that name,
            // and any other MCP tool on Codex is unmapped until the server's name is kept.
            ["user"] = "ask",
            ["web_search_call"] = "web", ["web_search"] = "web",
            ["multi_agent_v1"] = "agent",
            // Code mode's one tool, when its script calls no tool (Calls): what it did is then in the script alone.
            ["exec"] = "meta",
        },
        [Assistant.QwenCode] = new()
        {
            ["run_shell_command"] = "shell", ["task_stop"] = "shell",
            ["read_file"] = "read", ["read_many_files"] = "read", ["list_directory"] = "read",
            ["write_file"] = "write",
            ["edit"] = "edit", ["replace"] = "edit", ["notebook_edit"] = "edit",
            ["glob"] = "search", ["grep_search"] = "search", ["search_file_content"] = "search",
            ["task"] = "agent",
            ["todo_write"] = "plan", ["exit_plan_mode"] = "plan",
            ["web_fetch"] = "web", ["web_search"] = "web",
            ["skill"] = "skill",
            ["save_memory"] = "memory",
            ["tool_search"] = "meta", ["tool_call"] = "meta",
        },
        // Mirrored by nb's nb.Tests/AuspexContractTests.cs, which fails when nb advertises a tool not listed here.
        [Assistant.Nb] = new()
        {
            ["bash"] = "shell",
            ["read_file"] = "read", ["list_dir"] = "read",
            ["write_file"] = "write",
            ["edit_file"] = "edit", ["apply_patch"] = "edit",
            ["find_files"] = "search", ["grep"] = "search",
            ["fetch_url"] = "web", ["search_web"] = "web",
            // `todo` is nb's directive; on the wire it is two tools.
            ["todo_write"] = "plan", ["todo_read"] = "plan",
        },
    };

    /// <summary>
    /// A tool's kind whichever agent called it, for a check that names a kind. No name means two things across the agents
    /// (KindsTests holds that), so the grader needs no agent to ask.
    /// </summary>
    public static string? KindOf(string tool) => KindIn(ByName, tool);
    static string? KindIn(Dictionary<string, string> kinds, string tool) => kinds.GetValueOrDefault(tool) ?? (AskUser.Contains(tool) ? "ask" : tool.StartsWith(McpPrefix) ? Mcp : null);
    static readonly Dictionary<string, string> ByName = Kinds.Values.SelectMany(k => k).GroupBy(k => k.Key).ToDictionary(g => g.Key, g => g.First().Value);
    public static readonly List<string> KindNames = Kinds.Values.SelectMany(k => k.Values).Append(Mcp).Distinct().Order().ToList();

    /// <summary>
    /// The kind of a tool an MCP server brought, which no table can list: the configuration decides which servers there
    /// are. Claude Code and Qwen Code both name such a tool mcp__&lt;server&gt;__&lt;tool&gt;.
    /// </summary>
    public const string Mcp = "mcp";

    /// <summary>
    /// The simulated user's tool (project/plans/ask-tool.md): the tool `user` of an MCP server named `ask`, as nb names it
    /// and as Claude Code and Qwen Code do; on Codex it is `user` alone (its table). Kind "ask", like an agent's own tool for asking. The trajectory cannot say it is
    /// one, so the name is the convention; provisional, until the surface says how such a tool is told.
    /// </summary>
    static readonly HashSet<string> AskUser = ["ask_user", "mcp__ask__user"];
    const string McpPrefix = "mcp__";

    /// <summary>
    /// A multi-step trial's steps, each made to read as a trial of its own: Harbor keeps a step's agent logs, verifier
    /// output and artifacts under steps/&lt;name&gt;/ in a trial's own shape, and its result inside the trial's
    /// result.json, which is written out beside them here. Returns each step's directory by name, for the steps Harbor
    /// ran; and why the trial as a whole failed, when it did (the environment never built, say).
    /// </summary>
    public static (Dictionary<string, string> Steps, string? Failure) Steps(string trialDir)
    {
        var result = JsonNode.Parse(File.ReadAllText(Path.Combine(trialDir, "result.json")))!.AsObject();
        var steps = new Dictionary<string, string>();
        foreach (var step in (result["step_results"] as JsonArray ?? []).OfType<JsonObject>())
        {
            var name = step["step_name"]!.GetValue<string>();
            var dir = Path.Combine(trialDir, "steps", name);
            Directory.CreateDirectory(dir);
            Runner.WriteJson(Path.Combine(dir, "result.json"), new JsonObject
            {
                ["agent_info"] = result["agent_info"]?.DeepClone(), ["agent_result"] = step["agent_result"]?.DeepClone(),
                ["exception_info"] = step["exception_info"]?.DeepClone(), ["agent_execution"] = step["agent_execution"]?.DeepClone(),
            });
            steps[name] = dir;
        }
        var exception = result["exception_info"];
        return (steps, exception is null ? null : $"harbor: {exception["exception_type"]?.GetValue<string>()}: {Said(exception["exception_message"]?.GetValue<string>())}");
    }

    /// <summary>Where Harbor leaves what a service handed over, under a trial: the path it had in the service, less its leading slash.</summary>
    static string Collected(string trialDir, FixtureCollect collect) => Path.Combine(trialDir, "artifacts", collect.Path!.TrimStart('/'));

    /// <summary>What the fixture's services handed the checks, copied into the attempt, so a check that reads the record finds it beside the trajectory and the diff. A hook that failed left no file, and none is written.</summary>
    static void Evidence(string trialDir, string attemptDir, Fixture? fixture)
    {
        foreach (var collect in fixture?.Def.Image?.Collect ?? [])
        {
            var from = Collected(trialDir, collect);
            var to = Path.Combine(attemptDir, Layout.EvidenceDir, collect.Service!, Path.GetFileName(collect.Path!.TrimEnd('/')));
            if (File.Exists(from))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(to)!);
                File.Copy(from, to, overwrite: true);
            }
            // A path may be a directory (docs/service-fixtures.md): every file under it, as the service left them.
            else if (Directory.Exists(from))
                foreach (var file in Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories))
                {
                    var copy = Path.Combine(to, Path.GetRelativePath(from, file));
                    Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
                    File.Copy(file, copy, overwrite: true);
                }
        }
    }

    /// <summary>
    /// A service's evidence among an attempt's files, or null when the try kept none. An attempt ingested before
    /// 2026-12-12 has no evidence/ of its own, and is read where Harbor left it, under the trial its manifest names.
    /// </summary>
    public static string? EvidenceFile(string attemptDir, FixtureCollect collect)
    {
        var own = Path.Combine(attemptDir, Layout.EvidenceDir, collect.Service!, Path.GetFileName(collect.Path!.TrimEnd('/')));
        if (Path.Exists(own)) return own;
        var manifest = Path.Combine(attemptDir, Layout.ManifestFile);
        var trial = File.Exists(manifest) ? JsonNode.Parse(File.ReadAllText(manifest))?["agent"]?["trial"]?.GetValue<string>() : null;
        return trial is not null && Collected(Path.GetFullPath(Path.Combine(attemptDir, trial)), collect) is var kept && Path.Exists(kept) ? kept : null;
    }

    /// <summary>
    /// Lift the trial into the attempt and fill the manifest. Null when the attempt completed; otherwise why it failed
    /// (infrastructure only). The version is the value's pin for a vendor agent, the host nb's for nb. A bridged trial is an
    /// oracle attempt's: nb served over ACP, driven by the simulated user (<see cref="Oracle"/>).
    /// </summary>
    public static string? Trial(string trialDir, string attemptDir, Assistant assistant, Manifest manifest, string expectedVersion, bool bridged = false, Fixture? fixture = null)
    {
        Evidence(trialDir, attemptDir, fixture);
        var result = JsonNode.Parse(File.ReadAllText(Path.Combine(trialDir, "result.json")))!.AsObject();
        CopyTree(Path.Combine(trialDir, "agent"), Path.Combine(attemptDir, Layout.AgentLogsDir));
        CopyTree(Path.Combine(trialDir, Layout.UserAgentLogsDir), Path.Combine(attemptDir, Layout.UserAgentLogsDir));
        CopyTree(Path.Combine(trialDir, "verifier"), Path.Combine(attemptDir, Layout.VerifierDir));
        // Harbor mirrors a collected container path under artifacts/: the verifier's collect step wrote /logs/artifacts/diff.patch.
        var diff = Path.Combine(trialDir, "artifacts", "logs", "artifacts", Layout.DiffFile);
        if (File.Exists(diff)) File.Copy(diff, Path.Combine(attemptDir, Layout.DiffFile), overwrite: true);
        var reward = Path.Combine(trialDir, "verifier", Layout.RewardFile);
        if (File.Exists(reward)) File.Copy(reward, Path.Combine(attemptDir, Layout.RewardFile), overwrite: true);

        var agentInfo = result["agent_info"];
        var agentResult = result["agent_result"];
        manifest.Agent = manifest.Agent! with
        {
            Version = agentInfo?["version"]?.GetValue<string>(),
            Trial = Path.GetRelativePath(attemptDir, trialDir),
            InputTokens = Long(agentResult?["n_input_tokens"]),
            CachedTokens = Long(agentResult?["n_cache_tokens"]),
            OutputTokens = Long(agentResult?["n_output_tokens"]),
            CostUsd = agentResult?["cost_usd"]?.GetValue<double>(),
        };

        var exception = result["exception_info"];
        var exceptionType = exception?["exception_type"]?.GetValue<string>();
        var exceptionLine = $"{exceptionType}: {Said(exception?["exception_message"]?.GetValue<string>())}";
        var trialTrajectory = Path.Combine(trialDir, "agent", Layout.TrajectoryFile);
        var trajectoryFile = Path.Combine(attemptDir, Layout.TrajectoryFile);
        var hasTrajectory = File.Exists(trialTrajectory);

        if (exception is not null && exceptionType is not ("AgentTimeoutError" or "NonZeroAgentExitCodeError"))
            return $"harbor: {exceptionLine}";
        if (exceptionType == "NonZeroAgentExitCodeError" && !hasTrajectory)
            return $"agent exited without a trajectory: {exceptionLine}";
        if (manifest.Agent.Version != expectedVersion)
            return assistant.IsVendor
                ? $"agent_version_mismatch: the trial ran {assistant.Agent} {manifest.Agent.Version ?? "unknown"}, the configuration pins {assistant.AgentVersion}"
                : $"agent_version_mismatch: the image ran nb {manifest.Agent.Version ?? "unknown"}, the host nb that compiled the program is {expectedVersion}";
        if (!assistant.IsVendor)
        {
            if (Nb(trialDir, attemptDir, exceptionType, manifest, bridged) is { } nbFailure) return nbFailure;
            hasTrajectory = true;
        }
        if (!hasTrajectory)
            return "adapter_unmapped: the trial has no agent/trajectory.json";
        if (!File.Exists(diff))
            return $"the trial collected no diff (artifacts/logs/artifacts/{Layout.DiffFile}); the verifier's collect step did not run";

        if (assistant.IsVendor) File.Copy(trialTrajectory, trajectoryFile, overwrite: true);
        string? ending = null;
        if (bridged && Oracle(trialDir, trajectoryFile, manifest, out ending) is { } oracleFailure) return oracleFailure;
        // ATIF v2, whichever version the agent wrote: Atif.Net upgrades v1 as it reads. The attempt's copy, which is what
        // grading reads, so the count and the checks are of one document.
        AtifTrajectoriesDocument trajectory;
        try { trajectory = AtifTrajectoriesDocument.Load(trajectoryFile); }
        catch (AtifFormatException e) { return $"adapter_unmapped: agent/{Layout.TrajectoryFile} is not ATIF: {e.Message}"; }
        var exitReason = exceptionType switch
        {
            "AgentTimeoutError" => "time_budget",
            "NonZeroAgentExitCodeError" => "agent_error",
            // The simulated user's ending, which nb's prompt never saw, as nb names it on the bare path.
            _ when ending is "oracle_miss" or "oracle_budget" => ending,
            // nb names its own ending, as on the bare path.
            _ => trajectory.Trajectories.FirstOrDefault()?.Trajectory.Carried()?["result"]?["exit_reason"]?.GetValue<string>() ?? "ok",
        };
        var (core, unmapped) = Count(trajectory, assistant.Agent!, exitReason);
        if (unmapped is not null) return $"adapter_unmapped: {unmapped}";
        // A vendor agent that never took a turn never heard from its model (Codex retries an unreachable endpoint until
        // the timeout): an outage, not an attempt. nb names its own ending, as on the bare path.
        if (assistant.IsVendor && core!.Turns == 0)
            return $"the agent took no turn ({exitReason}): its model never answered; see agent/ for why";
        // Tokens are the trajectory's when it carries them, else Harbor's account of the agent's run.
        Runner.WriteJson(Path.Combine(attemptDir, Layout.CoreFile), core! with
        {
            InputTokens = core.InputTokens ?? manifest.Agent.InputTokens,
            CachedTokens = core.CachedTokens ?? manifest.Agent.CachedTokens,
            OutputTokens = core.OutputTokens ?? manifest.Agent.OutputTokens,
            CostUsd = core.CostUsd ?? manifest.Agent.CostUsd,
            DurationMs = Elapsed(result["agent_execution"]),
        });
        return null;
    }

    /// <summary>
    /// nb's own trajectory (agent/trajectory.json, which nb wrote with --trajectory beside its JSONL, stderr and exit
    /// code) as the attempt's. Failed as on the bare path: nb that ends without one before its time is up did not run.
    /// Out of time is a completed attempt with nothing written: nb writes both files when its run ends. Bridged, nb is the
    /// ACP server Harbor started, with no JSONL, stderr or exit code of its own, and rewrites the trajectory after each
    /// prompt.
    /// </summary>
    static string? Nb(string trialDir, string attemptDir, string? exceptionType, Manifest manifest, bool bridged)
    {
        var logs = Path.Combine(trialDir, "agent");
        if (int.TryParse(ReadOr(Path.Combine(logs, "nb.exit")).Trim(), out var exit)) manifest.NbExitCode = exit;
        var stderr = Runner.NbError(ReadOr(Path.Combine(logs, "nb.stderr.log")));
        if (!bridged && !File.Exists(Path.Combine(logs, Layout.NbLogFile))) return $"nb did not run in the trial (no agent/{Layout.NbLogFile}){(exceptionType is null ? "" : $": {exceptionType}")}";
        var trajectory = ReadOr(Path.Combine(logs, Layout.TrajectoryFile));
        if (trajectory.Length == 0 && exceptionType != "AgentTimeoutError")
            return bridged
                ? $"nb answered no prompt over the bridge (no agent/{Layout.TrajectoryFile}){(exceptionType is null ? "" : $": {exceptionType}")}"
                : $"nb exited {manifest.NbExitCode?.ToString() ?? "?"} without a trajectory: {stderr}";
        var file = Path.Combine(attemptDir, Layout.TrajectoryFile);
        // As nb wrote it. Out of time it wrote nothing: a trajectory with no steps stands for it, in the version nb writes.
        if (trajectory.Length > 0) File.WriteAllText(file, trajectory);
        else new V1Trajectory { SchemaVersion = "ATIF-v1.7", Agent = new() { Name = Assistant.Nb, Version = manifest.Agent!.Version }, Steps = [] }.Save(file);
        return null;
    }

    /// <summary>
    /// An oracle attempt's simulated user (user-agent/oracle-user.json, from Harbor/oracle_user.py) against nb's trajectory.
    /// The trajectory's last user steps must be the prompts it sent, in order, compared with trailing whitespace trimmed
    /// (acpx trims a prompt's); the answers among them are marked as the bare path's are, extra {source: oracle, keys}.
    /// Strict: any other shape is adapter_unmapped. A judge that failed fails the attempt, since the attempt then measures the
    /// judge, not the agent. Null when it lines up, with the ending out and the manifest's <see cref="OracleOutcome"/> filled.
    /// The marks are a v1 step's extra, so the trajectory is read and written back as ATIF v1 (Atif.Net's v1 model), which
    /// is what nb writes; where they go in a v2 file waits on nb writing one.
    /// </summary>
    static string? Oracle(string trialDir, string trajectoryFile, Manifest manifest, out string? ending)
    {
        ending = null;
        var file = Path.Combine(trialDir, Layout.UserAgentLogsDir, Layout.OracleUserFile);
        if (!File.Exists(file)) return $"the simulated user left no {Layout.UserAgentLogsDir}/{Layout.OracleUserFile}";
        var record = JsonNode.Parse(File.ReadAllText(file))!.AsObject();
        ending = record["ending"]?.GetValue<string>();
        var prompts = (record["prompts"]?.AsArray() ?? []).OfType<JsonObject>().ToList();
        var usage = (record["judgements"]?.AsArray() ?? []).Select(j => j?["usage"]).OfType<JsonObject>().ToList();
        long? Judge(string field) => usage.Count == 0 ? null : usage.Sum(u => Long(u[field]) ?? 0);
        manifest.Oracle = new OracleOutcome(ending, prompts.Count(p => p["keys"] is not null), Judge("input"), Judge("output"));
        if (ending == "judge_error") return $"judge_error: {record["error"]?.GetValue<string>()}";

        V1Trajectory trajectory;
        try { trajectory = V1Trajectory.Load(trajectoryFile); }
        catch (AtifFormatException e) { return $"adapter_unmapped: an oracle attempt's answers are marked in ATIF v1, and agent/{Layout.TrajectoryFile} is not that: {e.Message}"; }
        var users = (trajectory.Steps ?? []).Where(s => s.Source == "user").ToList();
        bool Sent(int n) => users.Count >= n && Enumerable.Range(0, n).All(i => (users[users.Count - n + i].Message?.ToString() ?? "").TrimEnd() == Trimmed(prompts[i]["text"]));
        var sent = prompts.Count;
        if (!Sent(sent))
        {
            // A prompt still in flight when the trial was killed has no stop_reason, and may not have reached the trajectory.
            if (ending is null && sent > 0 && !prompts[^1].ContainsKey("stop_reason") && Sent(sent - 1)) sent--;
            else return $"adapter_unmapped: the trajectory's last user steps are not the {sent} prompts the simulated user sent ({Layout.UserAgentLogsDir}/{Layout.OracleUserFile})";
        }
        for (var i = 1; i < sent; i++)
            users[users.Count - sent + i].Extra = new JsonObject { ["source"] = "oracle", ["keys"] = prompts[i]["keys"]?.DeepClone() };
        trajectory.Save(trajectoryFile);
        return null;
    }

    /// <summary>The kind of a call to a tool the agent does not have, which the agent refused with an error result.</summary>
    public const string NoSuchTool = "none";

    /// <summary>
    /// The tools a code-mode script calls, in the order it writes them, each with the arguments it gives: an object written
    /// out, or a string held in a variable (as apply_patch's patch is); null arguments when they cannot be read off the
    /// script. Null when it calls none.
    /// </summary>
    static List<(string Name, JsonObject? Arguments)>? Scripted(string js)
    {
        var calls = System.Text.RegularExpressions.Regex.Matches(js, @"\btools\.(\w+)\s*\(");
        return calls.Count == 0 ? null : [.. calls.Select(call => (call.Groups[1].Value, Given(js, js[(call.Index + call.Length)..].TrimStart())))];

        static JsonObject? Given(string js, string given)
        {
            if (given.StartsWith('{'))
            {
                // One JSON value, whatever the script goes on to do after it.
                var reader = new System.Text.Json.Utf8JsonReader(System.Text.Encoding.UTF8.GetBytes(given));
                try { return System.Text.Json.JsonDocument.TryParseValue(ref reader, out var value) ? JsonObject.Create(value.RootElement) : null; }
                catch (System.Text.Json.JsonException) { return null; }
            }
            if (System.Text.RegularExpressions.Regex.Match(given, @"^(\w+)\s*\)") is not { Success: true } named) return null;
            var held = System.Text.RegularExpressions.Regex.Match(js, $@"\b(?:const|let|var)\s+{named.Groups[1].Value}\s*=\s*(""(?:[^""\\]|\\.)*"")\s*;");
            if (!held.Success) return null;
            try { return new JsonObject { ["input"] = JsonNode.Parse(held.Groups[1].Value)!.GetValue<string>() }; }
            catch (System.Text.Json.JsonException) { return null; }
        }
    }

    static string Trimmed(JsonNode? text) => (text?.GetValue<string>() ?? "").TrimEnd();

    static string ReadOr(string file) => File.Exists(file) ? File.ReadAllText(file) : "";

    /// <summary>
    /// The counted core of a trajectories document, as Atif.Net read it (ATIF v2, a v1 file upgraded on the way in): every
    /// trajectory in it, so a subagent's turns and calls count with the main agent's. A call is an action, less one the
    /// upgrade made to hold a v1 result nobody asked for. The totals are the root trajectory's own. Denied is the calls
    /// the agent refused: nb marks them; the vendor agents run with approvals bypassed (Claude Code's bypassPermissions,
    /// Codex's and Qwen Code's only mode in Harbor), so refuse none, and their denial mapping comes with approval.
    /// </summary>
    public static (CountedCore? Core, string? Unmapped) Count(AtifTrajectoriesDocument document, string agent, string exitReason)
    {
        var kinds = Kinds[agent];
        int turns = 0, calls = 0, denied = 0;
        var tally = new Dictionary<string, int>();
        string? unmapped = null;

        foreach (var step in document.Trajectories.SelectMany(t => t.Steps))
        {
            if (step.Source is not ("system" or "user" or "agent")) { unmapped ??= $"step {step.StepId} has source '{step.Source}'"; continue; }
            if (step.Source != "agent") continue;
            turns++;
            foreach (var action in (step.Actions ?? []).Where(a => !a.IsV1UnaskedResult()))
            foreach (var (name, _) in Calls(action.Name ?? "", action.Arguments))
            {
                calls++;
                if (action.Decided().Approved == "deny") denied++;
                if (KindIn(kinds, name) is { } kind) tally[kind] = tally.GetValueOrDefault(kind) + 1;
                // A name the model made up, which the agent answered with an error: the model's slip, not a format change.
                else if (Refused(action)) tally[NoSuchTool] = tally.GetValueOrDefault(NoSuchTool) + 1;
                else unmapped ??= $"tool '{name}' has no kind for {agent}";
            }
        }
        if (unmapped is not null) return (null, unmapped);

        var metrics = document.Trajectories.FirstOrDefault()?.Trajectory.FinalMetrics;
        return (new CountedCore(exitReason, turns, calls, denied, tally,
            metrics?.TotalInputTokens, metrics?.TotalCacheReadTokens, metrics?.TotalOutputTokens, metrics?.TotalCostUsd), null);
    }

    /// <summary>Whether the agent marked this call's result as an error (v2's errored; in a v1 file, Claude Code's is_error).</summary>
    static bool Refused(AtifAction action) =>
        action.Errored ?? action.V1ResultExtra()?["tool_result_metadata"]?["is_error"] is JsonValue v && v.TryGetValue<bool>(out var e) && e;

    /// <summary>
    /// The tools an ATIF call ran and their arguments: one, except for a code-mode script. Qwen Code calls a tool it loads
    /// on demand (web_fetch among them) through its `tool_call` wrapper, `{name, arguments}`, so the wrapper is unwrapped to
    /// the tool inside; the trajectory keeps it. A wrapper without that shape is itself, a meta call. Codex in code mode
    /// (0.163) calls one tool, `exec`, whose input is a script that calls the others as `tools.&lt;name&gt;(...)`: the call is
    /// each tool the script calls, in its order, with the arguments the script gives it (issue 28). They share the call's
    /// id, so the script's one result is each one's. A script that calls no tool is itself.
    /// </summary>
    internal static List<(string Name, JsonObject? Arguments)> Calls(string name, JsonObject? args)
    {
        if (name == "tool_call" && args?["name"] is JsonValue inner && inner.TryGetValue<string>(out var innerName) && innerName.Length > 0)
            return [(innerName, args["arguments"] switch
            {
                JsonObject o => o,
                JsonValue s when s.TryGetValue<string>(out var text) && TryObject(text) is { } parsed => parsed,
                _ => null,
            })];
        if (name == "exec" && args?["input"] is JsonValue script && script.TryGetValue<string>(out var js) && Scripted(js) is { } scripted) return scripted;
        return [(name, args)];

        static JsonObject? TryObject(string text) { try { return JsonNode.Parse(text) as JsonObject; } catch (System.Text.Json.JsonException) { return null; } }
    }

    static readonly System.Text.RegularExpressions.Regex ScriptHeader = new(@"\AScript (completed|failed)\nWall time [0-9.]+ seconds\nOutput:\n\n?");

    /// <summary>
    /// A result as an agent's tool gave it, its own header taken off: Codex in code mode opens each `exec` result with
    /// `Script completed` or `Script failed`, the wall time and `Output:` (issue 28), so a `result` pattern anchored at the
    /// start would miss and a reader would read three lines of noise. A failed script is an error, which Codex marks
    /// nowhere else; what failed is in the output (`Script error: …`).
    /// </summary>
    internal static (string Text, bool Failed) Output(string? agent, string text) =>
        agent == Assistant.Codex && ScriptHeader.Match(text) is { Success: true } header
            ? (text[header.Length..], header.Groups[1].Value == "failed") : (text, false);

    static long? Long(JsonNode? node) => node?.GetValue<long>();

    /// <summary>A Harbor phase's wall time: the agent's run alone, without the image build, the setup or the verifier.</summary>
    static long? Elapsed(JsonNode? timing) =>
        DateTimeOffset.TryParse(timing?["started_at"]?.GetValue<string>(), out var start) && DateTimeOffset.TryParse(timing?["finished_at"]?.GetValue<string>(), out var end)
            ? (long)(end - start).TotalMilliseconds : null;

    /// <summary>
    /// What Harbor's exception says, in a line. When an image could not be built its first line is the compose command and
    /// the build's own error is far below it, so that error is the line: a configuration whose image cannot be built
    /// should say why (plans/axes-build.md, slice 4).
    /// </summary>
    static string Said(string? message)
    {
        var lines = (message ?? "").Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
        var build = lines.LastOrDefault(l => l.StartsWith("failed to solve:", StringComparison.Ordinal) || l.StartsWith("Error: building at STEP", StringComparison.Ordinal));
        // Harbor's words for a health check that never passed, which is the fixture's image.ready: its services did not answer.
        if (lines.FirstOrDefault(l => l.StartsWith("Healthcheck failed after", StringComparison.Ordinal)) is { } unready)
            return "the fixture's services were not ready (image.ready): " + (unready.IndexOf(": ", StringComparison.Ordinal) is var at and >= 0 ? unready[(at + 2)..] + " did not succeed" : unready);
        return build is null ? lines.FirstOrDefault() ?? "" : "the image could not be built: " + (build.Length > 400 ? build[..400] + "…" : build);
    }

    internal static void CopyTree(string from, string to)
    {
        if (!Directory.Exists(from)) return;
        Directory.CreateDirectory(to);
        foreach (var file in Directory.GetFiles(from)) File.Copy(file, Path.Combine(to, Path.GetFileName(file)), overwrite: true);
        foreach (var dir in Directory.GetDirectories(from)) CopyTree(dir, Path.Combine(to, Path.GetFileName(dir)));
    }
}
