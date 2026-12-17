using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;

namespace Auspex;

/// <summary>One call of a step with its own result: the tool as the agent names it, its kind, and whether the result is an error as the checks read it.</summary>
record ReadCall(string Name, string? Kind, JsonObject? Arguments, string? Result, bool Error);

/// <summary>One step of a trajectory, by its ATIF id: who wrote it (user, agent, or what a user turn says wrote it, as the oracle), what it said, and the prompt tokens the agent's turn took.</summary>
record ReadStep(string Id, string Source, string Said, long? PromptTokens, List<ReadCall> Calls);

/// <summary>A file of the stage's diff: lines added and taken out, and whether the stage made it.</summary>
record WroteFile(string Path, int Added, int Removed, bool New)
{
    /// <summary>The added lines, kept to print a small new file whole; in no file.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public List<string> Lines { get; init; } = [];
}

/// <summary>A check of the stage that did not pass, or an observation answered no: with its reason and the steps and files its evidence points at.</summary>
record ReadCheck(string Check, string Role, string Result, string? Reason, List<string>? Steps = null, List<string>? Files = null);

/// <summary>
/// One stage of one try as a reader takes it in, nothing cut: the record normalised (an agent's wrapper around a tool
/// unwrapped, a result an agent repeats said once), what was written, the checks that did not pass and the answer.
/// NoRecord says why there are no steps, when the stage left no trajectory. Checks is null when the stage is not graded
/// under the checks as they are now.
/// </summary>
record StageReading(string Try, string Configuration, string Stage, string Status, string? Agent, string? Model, string? ExitReason,
    int? Turns, int? ToolCalls, long? TokensIn, long? TokensOut, double? CostUsd, long? DurationMs,
    List<ReadStep> Steps, List<WroteFile>? Wrote, List<ReadCheck>? Checks, string? Answer, string? AnswerStep, string Path)
{
    public string? NoRecord { get; init; }
}

/// <summary>`auspex read --json`: the stages asked for, whole.</summary>
record ReadAnswer(string Schema, string Exam, List<StageReading> Stages)
{
    public const string SchemaName = "read/1";
}

/// <summary>
/// A try's stage read for a reader (project/plans/reading-tries.md, cut 3). <see cref="Of"/> is the record whole and
/// normalised, which `--json` gives; <see cref="Markdown"/> is the page, which cuts, and says of every cut how much it
/// left out and the command that prints it whole. Errors and the answer are the checks' own (<see cref="Transcript"/>).
/// </summary>
static class Reading
{
    public const string Steps = "steps", Wrote = "wrote", ChecksPart = "checks", AnswerPart = "answer";
    public static readonly string[] Parts = [Steps, Wrote, ChecksPart, AnswerPart];

    const int SaidChars = 600, ArgChars = 500, Head = 8, Tail = 4, ErrorHead = 28, ErrorTail = 12, ReadLines = 2, SmallFile = 25, SmallBytes = 2000, ManyFiles = 40, ManyInOne = 10;

    public static StageReading Of(string root, Exam exam, BankAttempt a)
    {
        var dir = a.Dir(root);
        var path = System.IO.Path.GetRelativePath(root, dir).Replace('\\', '/');
        var manifestFile = System.IO.Path.Combine(dir, Layout.ManifestFile);
        var manifest = File.Exists(manifestFile) ? Runner.ReadManifest(manifestFile) : null;
        var file = System.IO.Path.Combine(dir, Layout.TrajectoryFile);
        if (!File.Exists(file))
        {
            var agentLogs = System.IO.Path.Combine(dir, Layout.AgentLogsDir);
            var left = Directory.Exists(agentLogs) ? Directory.GetFiles(agentLogs).Select(f => $"{path}/{Layout.AgentLogsDir}/{System.IO.Path.GetFileName(f)}").Order(StringComparer.Ordinal).ToList() : [];
            return new StageReading(a.Try, a.Configuration, a.Stage, a.Status, null, null, null, null, null, null, null, null, manifest?.DurationMs, [], null, null, null, null, path)
            {
                NoRecord = $"no {Layout.TrajectoryFile}: the stage is {a.Status}{(manifest?.StatusReason is { } why ? $" ({why})" : "")}"
                    + (left.Count > 0 ? $". The agent's own log: {string.Join(", ", left)}" : ""),
            };
        }

        var trajectory = JsonNode.Parse(File.ReadAllText(file))!.AsObject();
        var transcript = Transcript.Read(dir);
        var agent = trajectory["agent"] as JsonObject;
        var steps = StepsOf(trajectory, transcript);

        var stage = exam.Stages.FirstOrDefault(s => s.Id == a.Stage);
        var verdicts = stage is not null && a.Status == AttemptStatus.Completed ? Standard.Read(exam, stage, dir) : null;
        var trailer = transcript.Trailer;
        return new StageReading(a.Try, a.Configuration, a.Stage, a.Status, agent is null ? null : $"{agent["name"]} {agent["version"]}".Trim(), agent?["model_name"]?.ToString(), trailer?.ExitReason,
            trailer?.Turns, trailer?.ToolCalls, trailer?.Input, trailer?.Output, trailer?.CostUsd, manifest?.DurationMs ?? trailer?.DurationMs,
            steps, WroteOf(System.IO.Path.Combine(dir, Layout.DiffFile)),
            verdicts?.Where(v => v.Value.Result is not (Verdict.Pass or Verdict.NotApplicable)).OrderBy(v => exam.RoleOf(v.Key) == Roles.Observation).ThenBy(v => v.Key, StringComparer.Ordinal)
                .Select(v => new ReadCheck(v.Key, exam.RoleOf(v.Key), v.Value.Result, v.Value.Reason,
                    v.Value.Evidence?.Select(e => e.Step).OfType<string>().ToList() is { Count: > 0 } at ? at : null,
                    v.Value.Evidence?.Select(e => e.File).OfType<string>().ToList() is { Count: > 0 } files ? files : null)).ToList(),
            transcript.Answer, transcript.AnswerStep, path);
    }

    /// <summary>
    /// A trajectory's steps, normalised: each call the tool the agent ran (a wrapper or a code-mode script unwrapped,
    /// Ingest.Calls), with its kind and its own result, the agent's header taken off a result (Ingest.Output) and a
    /// result Claude Code repeats said once. What `read --json` gives, and what a record script is handed (AUSPEX_STEPS).
    /// </summary>
    internal static List<ReadStep> StepsOf(JsonObject trajectory, Transcript transcript)
    {
        var agentName = (trajectory["agent"] as JsonObject)?["name"]?.ToString();
        var claude = agentName == Assistant.ClaudeCode;
        var errors = transcript.ToolResults.Where(r => r.IsError).Select(r => (r.Step, r.Id)).ToHashSet();
        return (trajectory["steps"] as JsonArray ?? []).OfType<JsonObject>().Select(step =>
        {
            var id = step["step_id"]?.ToString() ?? "";
            var results = (step["observation"]?["results"] as JsonArray ?? []).OfType<JsonObject>().ToList();
            var calls = (step["tool_calls"] as JsonArray ?? []).OfType<JsonObject>().SelectMany(call =>
            {
                var callId = call["tool_call_id"]?.ToString() ?? "";
                var result = results.FirstOrDefault(r => r["source_call_id"]?.ToString() == callId);
                var text = result is null ? null : Ingest.Output(agentName, Transcript.AtifText(result["content"])).Text;
                // A code-mode script's tools share its one result: it is said once, under the last of them.
                var inner = Ingest.Calls(call);
                return inner.Select((c, i) => new ReadCall(c.Name, Ingest.KindOf(c.Name), c.Arguments?.DeepClone() as JsonObject,
                    i < inner.Count - 1 || text is null ? null : claude ? SaidOnce(text) : text, errors.Contains((id, callId))));
            }).ToList();
            var source = (step["extra"] as JsonObject)?["source"]?.ToString() is { Length: > 0 } other ? other : step["source"]?.ToString() ?? "";
            return new ReadStep(id, source, Transcript.AtifText(step["message"]), step["metrics"]?["prompt_tokens"] is JsonValue v && v.TryGetValue<long>(out var tokens) ? tokens : null, calls);
        }).ToList();
    }

    /// <summary>
    /// Claude Code's result as text says the output, then says it again under [stdout], then a [metadata] line. The
    /// repeat is dropped where it is one: the text under [stdout] and [stderr] is the text above them. Anything else is left as it is.
    /// </summary>
    internal static string SaidOnce(string text)
    {
        var meta = text.LastIndexOf("\n[metadata] {", StringComparison.Ordinal);
        if (meta >= 0 && text.IndexOf('\n', meta + 1) < 0) text = text[..meta];
        var repeat = text.LastIndexOf("\n[stdout]\n", StringComparison.Ordinal);
        if (repeat < 0) return text;
        // Under [stdout] the output, then under [stderr] what the text above put after it: the same text in the same order, the markers aside.
        static string Squashed(string t) => string.Concat(t.Where(c => !char.IsWhiteSpace(c)));
        var again = string.Join("\n", text[(repeat + 10)..].Split('\n').Where(l => l.Trim() != "[stderr]"));
        return Squashed(text[..repeat]) == Squashed(again) ? text[..repeat] : text;
    }

    /// <summary>The files of a diff with the lines each gained and lost; null when the stage kept no diff.</summary>
    static List<WroteFile>? WroteOf(string diffFile)
    {
        if (!File.Exists(diffFile)) return null;
        var files = new List<WroteFile>();
        (string Path, int Added, int Removed, bool New, List<string> Lines)? open = null;
        void Close() { if (open is { } f) files.Add(new WroteFile(f.Path, f.Added, f.Removed, f.New) { Lines = f.Lines }); }
        var isNew = false;
        foreach (var line in File.ReadLines(diffFile))
        {
            if (line.StartsWith("diff --git ", StringComparison.Ordinal))
            {
                Close();
                isNew = false;
                var b = line.LastIndexOf(" b/", StringComparison.Ordinal);
                open = (b >= 0 ? line[(b + 3)..] : line[11..], 0, 0, false, []);
            }
            else if (open is not { } f) continue;
            else if (line.StartsWith("new file mode", StringComparison.Ordinal)) open = f with { New = isNew = true };
            else if (line.StartsWith("+++", StringComparison.Ordinal) || line.StartsWith("---", StringComparison.Ordinal)) continue;
            else if (line.StartsWith('+')) { f.Lines.Add(line[1..]); open = f with { Added = f.Added + 1 }; }
            else if (line.StartsWith('-')) open = f with { Removed = f.Removed + 1 };
        }
        Close();
        return files;
    }

    /// <summary>The stage as a page. `step` prints that step alone and whole; `only` prints that part alone.</summary>
    public static string Markdown(Exam exam, StageReading r, TryLine? line, string? step = null, string? only = null)
    {
        var page = new StringBuilder();
        var address = $"auspex read {exam.Id} {r.Try}/{r.Stage}";
        if (step is not null)
        {
            var one = r.Steps.FirstOrDefault(s => s.Id == step) ?? throw new AuspexException(r.NoRecord is { } none ? $"{r.Try}/{r.Stage}: {none}"
                : $"{r.Try}/{r.Stage} has no step {step}: its steps are {r.Steps.FirstOrDefault()?.Id} to {r.Steps.LastOrDefault()?.Id}");
            page.AppendLine($"# {exam.Id} {r.Try}/{r.Stage} step {one.Id}, whole").AppendLine();
            AppendStep(page, one, address, whole: true);
            return page.ToString();
        }

        page.AppendLine($"# {exam.Id} {r.Try}/{r.Stage}");
        if (line is not null) page.AppendLine($"{Scenarios.Said(r.Configuration)}; {TryList.StateSaid(line)}{(line.Why is { } why ? $": {why}" : "")}");
        if (only is null)
        {
            var facts = new[]
            {
                r.Agent, r.Model, r.ExitReason is { } exit ? $"ended {exit}" : $"stage {r.Status}",
                r.Turns is { } turns ? Fold.Count(turns, "turn") : null, r.ToolCalls is { } calls ? Fold.Count(calls, "call") : null,
                r.TokensIn is { } tokens ? $"{TryList.Compact(tokens)} in, {TryList.Compact(r.TokensOut ?? 0)} out" : null,
                r.CostUsd is { } cost ? "$" + cost.ToString("0.00", CultureInfo.InvariantCulture) : null, r.DurationMs is { } ms ? $"{ms / 1000}s" : null,
            };
            page.AppendLine(string.Join("; ", facts.OfType<string>())).AppendLine(r.Path);
        }
        if (r.NoRecord is { } nothing) { page.AppendLine().AppendLine(nothing); return page.ToString(); }

        bool Asked(string part) => only is null || only == part;
        if (Asked(Steps))
        {
            page.AppendLine().AppendLine("## Steps").AppendLine();
            // The answer is printed whole below, so its step says only where it is.
            foreach (var s in r.Steps)
                if (only is null && s.Id == r.AnswerStep && s.Calls.Count == 0) page.AppendLine($"[{s.Id}] {s.Source}: the answer, below").AppendLine();
                else AppendStep(page, s, address, whole: false);
        }
        if (Asked(Wrote))
        {
            page.AppendLine("## Wrote").AppendLine();
            if (r.Wrote is null) page.AppendLine("no diff was kept for this stage");
            else if (r.Wrote.Count == 0) page.AppendLine("nothing: the diff is empty");
            void One(WroteFile f)
            {
                page.AppendLine($"- {f.Path} ({(f.New ? "new, " : "")}+{f.Added:N0}{(f.Removed > 0 ? $" -{f.Removed:N0}" : "")} lines)");
                if (f.New && f.Added <= SmallFile && f.Lines.Sum(l => l.Length) <= SmallBytes) foreach (var l in f.Lines) page.AppendLine($"      {l}");
            }
            // A directory of many files (dependencies an install laid) is one line with its count, so the files the agent wrote are not lost
            // among them. A directory that is nearly all of its parent is opened in turn, since the work may sit beside the crowd inside it.
            void Within(string dir, List<WroteFile> files)
            {
                foreach (var f in files.Where(f => !f.Path[dir.Length..].Contains('/'))) One(f);
                foreach (var child in files.Where(f => f.Path[dir.Length..].Contains('/')).GroupBy(f => f.Path[..(f.Path.IndexOf('/', dir.Length) + 1)]))
                    if (child.Count() <= ManyInOne) foreach (var f in child) One(f);
                    else if (child.Count() * 5 >= files.Count * 4) Within(child.Key, [.. child]);
                    else page.AppendLine($"- {child.Key} ({child.Count():N0} files, +{child.Sum(f => f.Added):N0} lines: not listed)");
            }
            if (r.Wrote is { Count: > ManyFiles } many) Within("", many);
            else foreach (var f in r.Wrote ?? []) One(f);
            if (r.Wrote is { Count: > 0 }) page.AppendLine($"  the diff: {r.Path}/{Layout.DiffFile}");
            page.AppendLine();
        }
        if (Asked(ChecksPart))
        {
            page.AppendLine("## Checks not passed").AppendLine();
            if (r.Checks is null) page.AppendLine(r.Status == AttemptStatus.Completed ? $"not graded under the checks as they are now: `auspex grade {exam.Id}`" : $"not graded: the stage is {r.Status}");
            else if (r.Checks.Count == 0) page.AppendLine("none: every check passed, and no observation was answered no");
            foreach (var c in r.Checks ?? [])
                page.AppendLine($"- {c.Check} ({c.Role}) {c.Result}: {c.Reason}{(c.Steps is { } at ? $" [step{(at.Count == 1 ? "" : "s")} {string.Join(", ", at)}]" : "")}{(c.Files is { } files ? $" [{string.Join(", ", files)}]" : "")}");
            page.AppendLine();
        }
        if (Asked(AnswerPart))
        {
            page.AppendLine(r.AnswerStep is { } at ? $"## Answer (step {at}), whole" : "## Answer").AppendLine();
            page.AppendLine(r.Answer ?? "the agent's last turn said nothing").AppendLine();
        }
        if (Asked(Steps))
            page.AppendLine("---").AppendLine($"Cut for reading, each cut marked with what it leaves out: a message at {SaidChars} characters; a result to its first {Head} and last {Tail} lines "
                + $"({ErrorHead} and {ErrorTail} of one the agent marked an error, {ReadLines} of a longer file or skill read); a heredoc to its line and byte count; a written file to its size. "
                + $"`{address} --step N` prints a step whole. A claim that something is absent needs the whole: `auspex read --json`, or the files under {r.Path}.");
        return page.ToString();
    }

    static void AppendStep(StringBuilder page, ReadStep s, string address, bool whole)
    {
        var open = $"--step {s.Id}";
        page.AppendLine($"[{s.Id}] {s.Source}{(s.PromptTokens is { } tokens ? $", {TryList.Compact(tokens)} prompt tokens" : "")}");
        if (s.Said.Trim() is { Length: > 0 } said) page.AppendLine(Indent(whole ? said : Fold.Chars(said, SaidChars, open), 4));
        foreach (var c in s.Calls)
        {
            page.AppendLine($"    {c.Name}{(c.Kind is { } kind && !string.Equals(kind, c.Name, StringComparison.OrdinalIgnoreCase) ? $" ({kind})" : "")}:");
            page.AppendLine(Indent(whole ? Whole(c) : Gist(c), 8));
            if (c.Result is null) { page.AppendLine("    -> no result in the record"); continue; }
            var (head, tail) = c.Error ? (ErrorHead, ErrorTail) : c.Kind is "read" or "skill" && c.Result.TrimEnd().Split('\n').Length > Head + Tail ? (ReadLines, 0) : (Head, Tail);
            page.AppendLine($"    -> {(c.Error ? "error" : "result")}{(c.Result.Trim().Length == 0 ? ": empty" : ":")}");
            if (c.Result.Trim().Length > 0) page.AppendLine(Indent(whole ? c.Result.TrimEnd() : Fold.HeadTail(c.Result, head, tail, open), 8));
        }
        page.AppendLine();
    }

    /// <summary>A call's arguments in a few lines: a shell command with its heredocs folded, a written file as its path and size, anything else as JSON cut short.</summary>
    static string Gist(ReadCall c)
    {
        var args = c.Arguments ?? [];
        if (c.Kind == "shell" && Text(args["command"]) is { } command) return Fold.Command(command);
        if (c.Kind == "write" && Text(args["content"]) is { } content && (Text(args["file_path"]) ?? Text(args["path"])) is { } path)
            return $"{path} <<{Fold.Count(content.Split('\n').Length, "line")}, {content.Length:N0} bytes>>";
        var json = args.ToJsonString(OneLine);
        return json.Length <= ArgChars ? json : $"{json[..ArgChars]}…[+{json.Length - ArgChars:N0} characters]";
    }

    static readonly System.Text.Json.JsonSerializerOptions OneLine = new(Verbs.AnswerJson) { WriteIndented = false };

    static string Whole(ReadCall c) => c.Kind == "shell" && Text((c.Arguments ?? [])["command"]) is { } command && c.Arguments!.Count == 1 ? command
        : (c.Arguments ?? []).ToJsonString(Verbs.AnswerJson);

    static string? Text(JsonNode? node) => node is JsonValue v && v.TryGetValue<string>(out var text) ? text : null;

    static string Indent(string text, int by) => string.Join("\n", text.Split('\n').Select(l => l.Length == 0 ? l : new string(' ', by) + l.TrimEnd('\r')));
}
