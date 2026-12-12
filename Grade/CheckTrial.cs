using System.Text.Json.Nodes;

namespace Auspex;

/// <summary>One stage of one try as a check answered it when tried: the verdict now, the one the last grade holds, and where to look. Verdict is null where the check was not run.</summary>
record CheckTrialRow(string Try, string Configuration, string Stage, int TryNumber, bool Practice, bool Linked, string? Verdict, string? Reason, string? OnFile, string Address);

/// <summary>
/// `auspex check` as JSON (check/1): one check, as the exam on disk has it, asked of tries already made. Kind is how it is
/// asked (`built_in`, `model`, `script_record`, `script_world`); NotRun counts the stages through Harbor a script that
/// needs the workspace was not run for, and Regrade the tries `grade` would grade again in Harbor's verifier for it.
/// </summary>
record CheckTrialAnswer(string Schema, string Exam, string Check, string Role, string Kind, Dictionary<string, int> Verdicts, int Differ, int NotRun, int Regrade, List<CheckTrialRow> Attempts, List<string> Notes);

/// <summary>
/// One check tried over tries already made, with nothing written (the user, 2026-12-12): no checks.json, no grade and
/// so no standard, which is what tuning a check with `grade` left behind for every wording tried. The check is the
/// exam's as it is on disk, new or edited, committed or not. A built-in, a model check and a script that reads the
/// record are asked on this machine; a judge's answers go to the attempt's verdicts/ as ever, so the `grade` that
/// follows pays for none of them twice. A script that needs the workspace is run for a bare try and never for one
/// through Harbor, where only Harbor's verifier can answer and `grade` has it do so (Run/Regrade.cs).
/// </summary>
static class CheckTrial
{
    public const string Schema = "check/1";

    public static string KindOf(JsonObject spec) => Checks.OfRecord(spec) ? "script_record" : Checks.NeedsWorld(spec) ? "script_world" : Checks.AsksAModel(spec) ? "model" : "built_in";

    /// <summary>The attempts a check would be asked of: completed, of a stage that carries it, in a configuration it applies in; with tries given, only theirs.</summary>
    public static List<BankAttempt> Asked(string root, Exam exam, string check, List<BankAttempt> attempts, List<string>? tries, bool linked)
    {
        if (!exam.CheckNames.Contains(check))
            throw new AuspexException($"exam '{exam.Id}' has no check '{check}' ({string.Join(", ", exam.CheckNames)})");
        if (tries?.FirstOrDefault(t => attempts.All(a => a.Try != t)) is { } unknown)
            throw new AuspexException($"--try {unknown}: not a current or practice try of exam '{exam.Id}' among those asked for. A stale try is not read, and --configuration, --label and --scenario narrow what is; `auspex list {exam.Id}` and the viewer name the tries");
        var points = linked ? Linked(exam, check) : null;
        if (points is { Count: 0 }) throw new AuspexException($"--linked: the why of check '{check}' links to no try (a step is /{exam.Id}/try/<id>/<stage>#s<step>)");
        return attempts.Where(a => (tries is null || tries.Contains(a.Try)) && (points is null || IsLinked(points, a))
            && Runner.ReadStatus(a.Dir(root)) == AttemptStatus.Completed
            && exam.ChecksFor(exam.StageOf(a.Stage)).TryGetValue(check, out var def) && Standard.Applies(exam, def, a.Configuration)
            // As `grade` has it: a check of nb's own behaviour is not asked of a vendor's agent.
            && !(Checks.NbOnly(def.Spec) && exam.Assistants.First(v => v.Id == a.Configuration).IsVendor)).ToList();
    }

    /// <summary>The tries, and stages of them, the check's `why` links to: where its author saw what it asks about.</summary>
    static List<AnalysisAddress> Linked(Exam exam, string check) =>
        exam.Whys.Where(w => w.Name == check).SelectMany(w => Analysis.Addresses(exam.Id, w.Why)).Where(a => a.Try is not null).ToList();

    static bool IsLinked(List<AnalysisAddress> points, BankAttempt a) => points.Any(p => p.Try == a.Try && (p.Stage is null || p.Stage == a.Stage));

    /// <param name="narrowed">Whether the attempts were narrowed on purpose (--try, --linked, a configuration): a linked try left out is then no news.</param>
    public static CheckTrialAnswer Try(string root, Exam exam, string check, List<BankAttempt> asked, JudgeClient? judges, TextWriter log, bool narrowed = false)
    {
        var points = Linked(exam, check);
        var rows = new List<CheckTrialRow>();
        string? kind = null;
        foreach (var a in asked)
        {
            var (stage, assistant) = (exam.StageOf(a.Stage), exam.Assistants.First(v => v.Id == a.Configuration));
            var def = exam.ChecksFor(stage)[check];
            kind ??= KindOf(def.Spec);
            var onFile = Standard.History(a.Dir(root)).LastOrDefault(g => g.Checks.ContainsKey(check))?.Checks[check];
            var address = $"/{exam.Id}/try/{a.Try}/{a.Stage}";
            Verdict? verdict = null;
            if (!(Checks.NeedsWorld(def.Spec) && assistant.IsAgent))
            {
                var (attempt, transcript) = Grade.Prepared(root, exam, a, judges, log, Checks.NeedsWorld(def.Spec));
                verdict = Checks.Evaluate(def, attempt, transcript, check);
            }
            if ((verdict ?? onFile)?.Evidence?.FirstOrDefault(e => e.Step is not null) is { } seen) address += $"#s{seen.Step}";
            rows.Add(new(a.Try, a.Configuration, a.Stage, a.TryNumber, a.Practice, IsLinked(points, a), verdict?.Result, (verdict ?? onFile)?.Reason, onFile?.Result, address));
        }
        rows = rows.OrderByDescending(r => r.Linked).ThenBy(r => r.Configuration, StringComparer.Ordinal).ThenBy(r => r.TryNumber).ToList();
        var notRun = rows.Where(r => r.Verdict is null).ToList();
        var regrade = notRun.Count == 0 ? 0 : Regrade.Needed(root, exam, asked.Where(a => notRun.Any(r => r.Try == a.Try)).ToList()).Count(r => r.Checks.Contains(check));
        var notes = new List<string>();
        if (notRun.Count > 0)
            notes.Add($"{check} is a script that needs the workspace, so through Harbor only Harbor's verifier can answer it: not run here for {Count(notRun.Count, "stage")} of {Count(notRun.Select(r => r.Try).Distinct().Count(), "try", "tries")}. "
                + (regrade > 0 ? $"`auspex grade {exam.Id}` grades {Count(regrade, "try", "tries")} again there, from what each kept, at about 30 seconds a stage. " : $"It is as those tries met it, so their verdicts on file stand ({OnFile(notRun)}). ")
                + $"A check that only reads what the try kept (the trajectory, the diff, a service's evidence) says `\"reads\": \"{Checks.Record}\"` and is asked here in seconds");
        if (!narrowed && points.Select(p => p.Try!).Distinct().Where(t => asked.All(a => a.Try != t)).ToList() is { Count: > 0 } elsewhere)
            notes.Add($"its why links to {(elsewhere.Count == 1 ? "a try" : "tries")} the check was not asked of ({string.Join(", ", elsewhere)}): stale, not in this bank, or of a stage that does not carry it");
        var verdicts = rows.Where(r => r.Verdict is not null).GroupBy(r => r.Verdict!).ToDictionary(g => g.Key, g => g.Count());
        return new(Schema, exam.Id, check, exam.RoleOf(check), kind ?? "built_in", verdicts, rows.Count(r => r.Verdict is not null && r.OnFile is not null && r.OnFile != r.Verdict), notRun.Count, regrade, rows, notes);
    }

    /// <summary>The answer as lines: the attempts its why links to first, then every one that did not pass or that differs from the grade on file, then the counts.</summary>
    public static List<string> Said(CheckTrialAnswer answer)
    {
        var said = new List<string> { $"check '{answer.Check}' ({answer.Role}; {Kind(answer.Kind)}) asked of {Count(answer.Attempts.Count, "stage")} in {Count(answer.Attempts.Select(r => r.Try).Distinct().Count(), "try", "tries")}; nothing is graded and no standard is made" };
        string Line(CheckTrialRow r) => $"    {Scenarios.FileName(r.Configuration)}/{r.TryNumber}/{r.Stage}{(r.Practice ? " (practice)" : "")}  {r.Verdict ?? "not run"}"
            + $"{(r.OnFile is null ? "" : r.Verdict is null ? $" (on file: {r.OnFile})" : r.OnFile != r.Verdict ? $" (was {r.OnFile})" : "")}{(r.Reason is null ? "" : $"  {r.Reason}")}  {r.Address}";
        if (answer.Attempts.Where(r => r.Linked).ToList() is { Count: > 0 } linked)
        {
            said.Add("  where its why points:");
            said.AddRange(linked.Select(Line));
        }
        var rest = answer.Attempts.Where(r => !r.Linked && r.Verdict is not null && (r.Verdict != Verdict.Pass || (r.OnFile is not null && r.OnFile != r.Verdict))).ToList();
        if (rest.Count > 0)
        {
            said.Add(answer.Attempts.Any(r => r.Linked) ? "  elsewhere, not a pass or not as on file:" : "  not a pass, or not as on file:");
            said.AddRange(rest.Select(Line));
        }
        if (answer.Verdicts.Count > 0)
            said.Add($"  {string.Join(", ", answer.Verdicts.OrderBy(k => k.Key, StringComparer.Ordinal).Select(k => $"{k.Value} {k.Key}"))}"
                + $"{(answer.Differ > 0 ? $"; {answer.Differ} not as the last grade has {(answer.Differ == 1 ? "it" : "them")}" : "")}");
        said.AddRange(answer.Notes.Select(n => "  " + n));
        return said;
    }

    static string OnFile(List<CheckTrialRow> rows) => rows.Any(r => r.OnFile is not null)
        ? string.Join(", ", rows.GroupBy(r => r.OnFile ?? "not graded").OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => $"{g.Count()} {g.Key}")) : "none graded yet";

    static string Kind(string kind) => kind switch { "script_record" => "a script over what the try kept", "script_world" => "a script that needs the workspace", "model" => "asks a model", _ => "built in" };
    static string Count(int n, string one, string? many = null) => $"{n} {(n == 1 ? one : many ?? one + "s")}";
}
