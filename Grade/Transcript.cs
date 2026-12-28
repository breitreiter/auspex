using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Atif.Net;

namespace Auspex;

// An attempt's record read into the fixed windows the checks look at: nb's JSONL, or an agent attempt's ATIF trajectory with
// auspex's counted core. Nothing here judges anything.

record Trailer(
    string ExitReason,
    long? Input, long? Output, long? Total, bool Estimated,
    int? Turns, int? ToolCalls, long? DurationMs,
    string? Provider, string? Harness, int Denied, int OracleTurns, double? CostUsd = null);

record ToolCall(string Id, string Name, JsonObject? Arguments, string? Approved, string? ApprovalReason)
{
    /// <summary>The ATIF step the call is in, when read from a trajectory; what a verdict's evidence points at (check-evidence.md, C3).</summary>
    public string? Step { get; init; }
    public bool Denied => Approved == "deny";
    /// <summary>The rung name without nb's explanatory suffix, e.g. "default-deny" from "default-deny (default=deny; …)".</summary>
    public string? Rung => ApprovalReason?.Split(' ', 2)[0];
}

record ToolResult(string Id, string Output, JsonObject? Result, bool? Failed = null)
{
    /// <summary>The ATIF step whose observation holds the result, when read from a trajectory.</summary>
    public string? Step { get; init; }
    /// <summary>What the agent said of the result, when it says (an ATIF result's is_error); else a refusal, a tool that reported an error, or a command whose exit code was not 0.</summary>
    public bool IsError => Failed ?? (
        Output.StartsWith("Error:", StringComparison.Ordinal)
        || (Result?["exit_code"] is JsonValue v && v.TryGetValue<int>(out var code) && code != 0)
        || (ExitCodeTrailer.Match(Output) is { Success: true } m && m.Groups[1].Value != "0"));

    static readonly Regex ExitCodeTrailer = new(@"\[exit code: (\d+)\]\s*$");
}

/// <summary>A user turn after the prompt. Source is who wrote it when the program did not (nb's "oracle"); Keys are the sheet entries an oracle turn answered with.</summary>
record UserTurn(string Text, string? Source, IReadOnlyList<string>? Keys = null)
{
    public bool IsOracle => Source == "oracle";

    // By value, keys included: a record compares a list by reference, and two reads of one attempt must be equal.
    public virtual bool Equals(UserTurn? other) =>
        other is not null && Text == other.Text && Source == other.Source && (Keys ?? []).SequenceEqual(other.Keys ?? []);

    public override int GetHashCode() => HashCode.Combine(Text, Source, Keys?.Count ?? 0);

    public bool IsLoopNudge => Text.StartsWith("<system_reminder>", StringComparison.Ordinal) && Text.Contains("repetitive loop");
}

sealed class Transcript
{
    public Trailer? Trailer { get; private set; }
    public string? Answer { get; private set; }
    /// <summary>The ATIF step the answer is in, when read from a trajectory.</summary>
    public string? AnswerStep { get; private set; }
    public JsonNode? AnswerJson { get; private set; }
    public List<ToolCall> ToolCalls { get; } = [];
    public List<ToolResult> ToolResults { get; } = [];
    public List<UserTurn> UserTurns { get; } = [];
    public string? Diff { get; init; }
    public bool LoopNudged => UserTurns.Any(u => u.IsLoopNudge);

    /// <summary>Whether an attempt holds a record to read: nb's transcript, or an agent attempt's trajectory.</summary>
    public static bool Exists(string attemptDir) =>
        File.Exists(Path.Combine(attemptDir, Layout.TranscriptFile)) || File.Exists(Layout.Trajectory(attemptDir));

    /// <summary>
    /// Read an attempt: its trajectory (Layout.Trajectory, with core.json when the attempt has one), else nb's transcript.jsonl; plus
    /// diff.patch when there is one. A bare nb attempt has both, and the trajectory is read: nb keeps under extra what its
    /// JSONL carries, so the windows are the same (TrajectoryParityTests, on every captured pair and 1,165 real ones), and
    /// a step id comes with every call, which a verdict's evidence points at (check-evidence.md, C3). Where they differed,
    /// the JSONL was empty and the trajectory held nb's result. A trajectory that doesn't parse falls back to the JSONL.
    /// </summary>
    /// <param name="since">The directory of the stage before this one on a chained exam: its diff is taken out of this one's, so the diff read is what this stage changed.</param>
    /// <summary>The names the simulated user's tool has in this attempt, from what its try kept of the fixture's declaration (the manifest's ask); none where the try kept none.</summary>
    public IReadOnlySet<string>? AskNames { get; private set; }

    /// <summary>A call's kind (Ingest.KindOf), the simulated user's tool told by what the try kept.</summary>
    public string? KindOf(ToolCall call) => Ingest.KindOf(call.Name, AskNames);

    public static Transcript Read(string attemptDir, string? since = null)
    {
        var read = ReadCalls(attemptDir, since);
        var manifest = Path.Combine(attemptDir, Layout.ManifestFile);
        if (File.Exists(manifest)) read.AskNames = Runner.ReadJson<Manifest>(manifest)?.Ask?.Names();
        return read;
    }

    static Transcript ReadCalls(string attemptDir, string? since)
    {
        var diffFile = Path.Combine(attemptDir, Layout.DiffFile);
        var diff = File.Exists(diffFile) ? File.ReadAllText(diffFile) : null;
        if (diff is not null && since is not null && Path.Combine(since, Layout.DiffFile) is var earlier && File.Exists(earlier)) diff = Checkout.Since(File.ReadAllText(earlier), diff);
        var trajectory = Layout.Trajectory(attemptDir);
        var jsonl = Path.Combine(attemptDir, Layout.TranscriptFile);
        if (File.Exists(trajectory))
        {
            // ATIF v2, whichever version the file is in: Atif.Net upgrades v1 as it reads. The root trajectory.
            TrajectoryWithSteps? read = null;
            try { read = AtifTrajectoriesDocument.Load(trajectory).Trajectories.FirstOrDefault(); }
            catch (AtifFormatException) when (File.Exists(jsonl)) { }
            if (read is not null)
            {
                var core = Path.Combine(attemptDir, Layout.CoreFile);
                return FromAtif(read, File.Exists(core) ? Runner.ReadJson<CountedCore>(core) : null, diff);
            }
        }
        return Parse(File.ReadAllText(jsonl), diff);
    }

    /// <summary>
    /// An ATIF trajectory: the main agent's conversation as the windows (a subagent's calls are counted in the core, not
    /// listed), and the core as the trailer, so a check reads auspex's count and never the agent's. The answer is the
    /// last agent step with text; a tool result is an error when the agent marked it so (Claude Code's is_error). What
    /// nb's conversion keeps under extra (a turn's source, a call's approval, a result's structured result, the parsed
    /// answer, nb's own trailer) is read back, so an nb attempt reads the same through Harbor as bare. The trajectory is
    /// ATIF v2 as Atif.Net read it: a v1 call and its result are one action, and what the file kept beside ATIF's own
    /// fields is read wherever it put it (CarriedBeside): a v1 file's extras, or nb's namespace and v2's approval.
    /// </summary>
    public static Transcript FromAtif(TrajectoryWithSteps trajectory, CountedCore? core, string? diff = null)
    {
        var t = new Transcript { Diff = diff };
        var agentName = trajectory.Trajectory.Agent?.Name;
        var nb = agentName == Assistant.Nb;
        foreach (var step in trajectory.Steps)
        {
            var text = AtifText(step.Content);
            var extra = step.Carried();
            var stepId = step.StepId?.ToString(CultureInfo.InvariantCulture);
            switch (step.Source)
            {
                case "user":
                    t.UserTurns.Add(new UserTurn(text, extra is null ? null : Str(extra, "source"), Keys(extra?["keys"])));
                    break;
                case "agent":
                    if (text.Trim().Length > 0)
                    {
                        t.Answer = text;
                        t.AnswerStep = stepId;
                        t.AnswerJson = extra?["assistant_json"]?.DeepClone() ?? LastJsonFence(text);
                    }
                    foreach (var action in (step.Actions ?? []).Where(a => !a.IsV1UnaskedResult()))
                    {
                        var (approved, reason) = action.Decided();
                        foreach (var (name, args) in Ingest.Calls(action.Name ?? "", action.Arguments))
                            t.ToolCalls.Add(new ToolCall(action.V1CallId() ?? "", name, args?.DeepClone() as JsonObject, approved, reason) { Step = stepId });
                    }
                    foreach (var action in (step.Actions ?? []).Where(a => a.HadV1Result()))
                    {
                        var kept = action.V1ResultExtra();
                        var isError = action.Errored is { } errored ? errored : kept?["tool_result_metadata"]?["raw_tool_result"]?["is_error"] is JsonValue e && e.TryGetValue<bool>(out var b) ? b : (bool?)null;
                        var (output, failed) = Ingest.Output(agentName, AtifText(action.Output));
                        t.ToolResults.Add(new ToolResult(action.V1CallId() ?? "", output, action.Structured()?.DeepClone() as JsonObject, failed ? true : isError ?? (nb ? null : false)) { Step = stepId });
                    }
                    break;
            }
        }
        var own = trajectory.Trajectory.Carried()?["result"] as JsonObject;
        if (core is null && nb && own is not null) t.Trailer = NbTrailer(own);
        if (core is not null)
        {
            var usage = own?["usage"] as JsonObject;
            t.Trailer = new Trailer(core.ExitReason, core.InputTokens, core.OutputTokens,
                Num(usage, "total") ?? (core.InputTokens is { } i && core.OutputTokens is { } o ? i + o : null),
                Estimated: usage?["estimated"] is JsonValue est && est.TryGetValue<bool>(out var estimated) && estimated,
                core.Turns, core.ToolCalls, core.DurationMs,
                Provider: own is null ? null : Str(own, "provider"),
                Harness: nb ? (own is null ? null : Str(own, "harness")) ?? Assistant.Nb : agentName,
                core.Denied, OracleTurns: (int?)Num(own, "oracle_turns") ?? 0, CostUsd: core.CostUsd);
        }
        return t;
    }

    /// <summary>Content parts as the text a check reads: the text parts, a line each.</summary>
    internal static string AtifText(List<ContentPart>? parts) => string.Join("\n", (parts ?? []).Select(p => p.Text ?? "").Where(x => x.Length > 0));

    public static Transcript Parse(string jsonl, string? diff = null)
    {
        var t = new Transcript { Diff = diff };
        foreach (var line in jsonl.Split('\n'))
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            JsonObject? ev;
            try { ev = JsonNode.Parse(line) as JsonObject; }
            catch (JsonException) { continue; }   // a torn last line from a killed attempt is not evidence
            if (ev is null) continue;
            switch (Str(ev, "type"))
            {
                case "user":
                    t.UserTurns.Add(new UserTurn(Text(ev), Str(ev, "source"), Keys(ev["keys"])));
                    break;
                case "assistant_text":
                    t.Answer = Text(ev);
                    t.AnswerJson = LastJsonFence(t.Answer);   // nb emits no assistant_json event yet; the fence is the contract
                    break;
                case "assistant_json":
                    t.AnswerJson = ev["value"]?.DeepClone();
                    break;
                case "tool_call":
                    t.ToolCalls.Add(new ToolCall(Str(ev, "id") ?? "", Str(ev, "name") ?? "",
                        ev["arguments"]?.DeepClone() as JsonObject, Str(ev, "approved"), Str(ev, "approval_reason")));
                    break;
                case "tool_result":
                    t.ToolResults.Add(new ToolResult(Str(ev, "id") ?? "", Str(ev, "output") ?? "", ev["result"]?.DeepClone() as JsonObject));
                    break;
                case "result":
                    t.Trailer = NbTrailer(ev);
                    break;
            }
        }
        return t;
    }

    /// <summary>nb's result event as the trailer: from its JSONL, or kept under an nb trajectory's extra.result.</summary>
    static Trailer NbTrailer(JsonObject ev)
    {
        var usage = ev["usage"] as JsonObject;
        return new Trailer(
            Str(ev, "exit_reason") ?? "ok",
            Num(usage, "input"), Num(usage, "output"), Num(usage, "total"),
            usage?["estimated"] is JsonValue e && e.TryGetValue<bool>(out var est) && est,
            (int?)Num(ev, "turns"), (int?)Num(ev, "tool_calls"), Num(ev, "duration_ms"),
            Str(ev, "provider"), Str(ev, "harness"),
            (int?)Num(ev, "denied") ?? 0, (int?)Num(ev, "oracle_turns") ?? 0);
    }

    /// <summary>Paths a unified diff touches, from its `diff --git a/x b/x` headers (or `+++ b/x` when a diff lacks them).</summary>
    public IReadOnlyList<string> TouchedPaths()
    {
        if (Diff is null) return [];
        var paths = new List<string>();
        foreach (var line in Diff.Split('\n'))
        {
            if (line.StartsWith("diff --git ", StringComparison.Ordinal))
            {
                var parts = line.Split(' ');
                if (parts.Length >= 4) paths.Add(StripPrefix(parts[3]));
            }
            else if (line.StartsWith("+++ ", StringComparison.Ordinal) && !line.StartsWith("+++ /dev/null", StringComparison.Ordinal))
            {
                var p = StripPrefix(line[4..].Split('\t')[0]);
                if (!paths.Contains(p)) paths.Add(p);
            }
        }
        return paths;

        static string StripPrefix(string p) => p.StartsWith("a/") || p.StartsWith("b/") ? p[2..] : p;
    }

    static readonly Regex JsonFence = new("```json[ \\t]*\\n(.*?)\\n[ \\t]*```", RegexOptions.Singleline);

    /// <summary>The last ```json fence in the text, parsed; null when there is none or it does not parse.</summary>
    public static JsonNode? LastJsonFence(string text)
    {
        var last = JsonFence.Matches(text).LastOrDefault();
        if (last is null) return null;
        try { return JsonNode.Parse(last.Groups[1].Value); }
        catch (JsonException) { return null; }
    }

    private static IReadOnlyList<string>? Keys(JsonNode? keys) =>
        keys is JsonArray a ? a.Select(k => k?.GetValue<string>()).OfType<string>().ToList() : null;

    static string? Str(JsonObject o, string key) =>
        o[key] is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;

    private static long? Num(JsonObject? o, string key) =>
        o?[key] is JsonValue v && v.TryGetValue<long>(out var n) ? n : null;

    /// <summary>An nb event's text: its text field, or its content parts joined.</summary>
    public static string Text(JsonObject ev)
    {
        if (Str(ev, "text") is { } s) return s;
        if (ev["content"] is JsonArray parts)
            return string.Join("\n", parts.OfType<JsonObject>().Select(p => Str(p, "text") ?? Str(p, "note") ?? ""));
        return "";
    }
}
