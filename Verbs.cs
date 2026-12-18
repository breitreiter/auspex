namespace Auspex;

/// <summary>One method per verb. Each loads what it needs, prints, and returns the exit code.</summary>
/// <summary>`auspex list --json` (list/2): the exams, each with its scenarios, its configurations and the labels they carry.</summary>
record ListAnswer(string Schema, List<ListedExam> Exams)
{
    public const string SchemaName = "list/2";
}

/// <summary>Stages is set in an exam with one scenario, which has no name; otherwise each scenario lists its own.</summary>
record ListedExam(string Id, string? Description, int Tries, bool Chained, List<Scenario> Scenarios, List<string>? Stages, List<ListedConfiguration> Configurations, Dictionary<string, Dictionary<string, int>> Labels, string? Baseline = null);

/// <summary>Says is derived from the definition; Note, Why and Labels are what the author typed.</summary>
record ListedConfiguration(string Name, string? From, Dictionary<string, List<string>> Labels, string Says, string? Note, string? Why, RetiredMark? Retired, List<ListedTries> Tries);

/// <summary>A configuration's counted tries in one scenario, how many are wanted, how many no longer match, and what `build` measured there (absent when not built since it last changed).</summary>
record ListedTries(string? Scenario, int Made, int Wanted, int Stale, BuiltEntry? Built);

static class Verbs
{
    /// <summary>
    /// Validate and print, per exam: its stages, checks and the tries it wants; its axes, and each configuration it names
    /// or has tries of with its current tries against that; the stale ones. A label filter keeps the exams whose labels,
    /// or whose fixtures', match every filter.
    /// </summary>
    public static int List(string root, string? examId, List<string>? labelFilters = null, string? configFile = null, bool json = false)
    {
        var problems = new List<Problem>();
        var config = Exam.LoadConfig(root, problems, configFile);
        var examIds = examId is not null ? [examId] : Directory.Exists(Layout.Exams(root))
            ? Directory.GetDirectories(Layout.Exams(root)).Where(d => File.Exists(Layout.ExamFileIn(d))).Select(d => Path.GetFileName(d)!).Order(StringComparer.Ordinal).ToArray()
            : [];
        if (examIds.Length == 0) throw new AuspexException($"no exams under {Layout.Exams(root)}" + (Directory.Exists(Path.Combine(root, "suites")) ? "; this root has suites/, the layout of proctor 0.3, which docs/porting-from-suites.md maps to exams of stages and configurations" : ""));

        var exit = 0;
        var listed = new List<ListedExam>();
        foreach (var id in examIds)
        {
            var exam = Exam.Load(root, id, problems, config.Judges ?? []);
            if (exam is null) { exit = 1; continue; }
            var labels = exam.AllLabels();
            if (labelFilters?.All(f => Labels.Matches(labels, f)) == false) continue;
            if (json) { listed.Add(Listed(root, exam)); continue; }
            Console.WriteLine(exam.Def.Description is { } about ? $"{exam.Id}: {about}" : exam.Id);
            var levels = exam.Stages.SelectMany(c => exam.ChecksFor(c).Select(k => (k.Key, k.Value.Level))).Distinct().GroupBy(k => k.Level).ToList();
            var fixtures = exam.Stages.Select(c => c.Fixture).OfType<string>().Distinct().Count();
            var byLevel = levels.Count < 2 ? "" : " (" + string.Join(", ", levels.Select(g => $"{g.Count()} of {g.Key switch { "exam" => "the exam's", "fixture" => fixtures == 1 ? "the fixture's" : "the fixtures'", _ => "the stages' own" }}")) + ")";
            var size = Count(exam.Stages.Count, "stage");
            Console.WriteLine($"  {size}, {Count(levels.Sum(g => g.Count()), "check")}{byLevel}, {TryCount(exam.Tries)} wanted{(exam.Judged ? "; judged" : "")}");
            Console.WriteLine($"  stages: {string.Join(", ", exam.Stages.Select(c => c.Id))}");
            // A stage's id is its label on screen; these will not read as one (plans/bank.md, B9). Said, never refused.
            if (exam.UnreadableStageIds() is { Count: > 0 } unreadable) Console.WriteLine($"  stage ids that will not read as a label (over 20 characters, or a number): {string.Join(", ", unreadable)}");
            if (labels.Count > 0) Console.WriteLine($"  labels: {Labels.Format(labels)}");
            // A check with no reason, neither its author's nor a guardrail's default (check-evidence.md, C1). Listed, not refused, until the exams have theirs.
            var unexplained = exam.Stages.SelectMany(c => exam.ChecksFor(c).Where(k => Checks.WhyOf(k.Value.Spec) is null).Select(k => k.Key)).Distinct().ToList();
            if (unexplained.Count > 0) Console.WriteLine($"  {Count(unexplained.Count, "check")} with no why: {string.Join(", ", unexplained)}");
            ListConfigurations(root, exam);
            // An Analysis whose citations read differently now, or whose text is not the one that was checked.
            if (Auspex.Analysis.Read(exam.Dir) is { } analysis)
                Console.WriteLine(Auspex.Analysis.ReadStamp(exam.Dir) is not { } stamped ? $"  its Analysis is not stamped: `auspex analysis {exam.Id}` checks it"
                    : Auspex.Analysis.Moved(root, exam, stamped, analysis).Lines is { Count: > 0 } moved ? $"  its Analysis ({Auspex.Analysis.Byline(stamped)}) has moved: {string.Join(" ", moved)}"
                    : $"  its Analysis: {Auspex.Analysis.Byline(stamped)}, stamped {stamped.Stamped}");
            if (Bank.Earlier(root, exam.Id) is > 0 and var earlier)
                Console.WriteLine($"  {Count(earlier, "attempt")} made by an earlier version {(earlier == 1 ? "is" : "are")} still in {Layout.BankDir}/{exam.Id}/, and read by nothing: its files name what was under test another way");
        }
        if (json) Console.WriteLine(Scenarios.Json(new ListAnswer(ListAnswer.SchemaName, listed), AnswerJson));
        foreach (var p in problems) Console.Error.WriteLine(p);
        return exit;
    }

    /// <summary>An exam as `list --json` gives it: its scenarios, and each configuration with what it was made from, its labels, what it says, what `build` measured, and its tries by scenario.</summary>
    internal static ListedExam Listed(string root, Exam exam)
    {
        var set = exam.Configurations;
        var bank = Bank.Of(root, exam);
        var (standing, retired) = (Built.Stand(exam), Retired.Load(exam));
        return new ListedExam(exam.Id, exam.Def.Description, exam.Tries, exam.Chained, exam.Scenarios, exam.Scenarios.Count > 0 ? null : exam.StageIds, set.Wholes.Values.Select(w => new ListedConfiguration(w.Name, w.From, w.Labels, set.Says(w.Name), w.Note, w.Why,
            retired.GetValueOrDefault(w.Name), set.Named(w.Name).Select(c => new ListedTries(c.Scenario,
                bank.Where(a => a.Configuration == c.Key && a.Counts && Bank.Stale(exam, a) is null).Select(a => a.Try).Distinct().Count(), exam.Tries,
                bank.Where(a => a.Configuration == c.Key && Bank.Stale(exam, a) is not null).Select(a => a.Try).Distinct().Count(), standing.GetValueOrDefault(c.Key))).ToList())).ToList(),
            Configurations.LabelCounts(exam), exam.Baseline);
    }

    /// <summary>The practice tries among some stages, as a phrase: "2 practice tries (a/3, b/3)", each with its try's id when asked; null when there are none.</summary>
    internal static string? PracticeSaid(Exam exam, IEnumerable<BankAttempt> practice, bool ids = false)
    {
        var tries = practice.DistinctBy(a => a.Try).Select(a => $"{Scenarios.Said(a.Configuration)}/{a.TryNumber}{(ids ? $" {a.Try}" : "")}").ToList();
        return tries.Count == 0 ? null : $"{tries.Count} {(tries.Count == 1 ? "practice try" : "practice tries")} ({string.Join(", ", tries)})";
    }

    /// <summary>Make what the exam lacks: every configuration not retired in every scenario, or those --configuration, --label and --scenario narrow it to.</summary>
    public static int Run(string root, string examId, string? nbPath, string? runner, string? configFile = null, bool uncommitted = false, bool practice = false, bool startOver = false, int jobs = 1)
    {
        var problems = new List<Problem>();
        var config = Exam.LoadConfig(root, problems, configFile);
        var exam = Exam.Load(root, examId, problems, config.Judges ?? []);
        if (exam is null || problems.Count > 0)
        {
            foreach (var p in problems) Console.Error.WriteLine(p);
            return 1;
        }
        var keys = ForRun(exam, ConfigurationNames, LabelFilters, ScenarioName);
        // The stop comes before anything is written, a prediction's pin included (Runner.Run holds the same rule for its other callers).
        if (!practice && !startOver && Stop.Of(root, exam, keys) is { } stop) throw new AuspexStop(stop);
        // A prediction whose configuration is about to be run is pinned first: the standard it was made under is on record before the tries.
        foreach (var prediction in PredictionsOf(root, exam).Where(c => c.Pairs.Any(p => keys.Contains(p.Mine.Key))))
            if (Predictions.Stamp(exam, prediction)) Console.WriteLine($"prediction {prediction.Name}: its standard pinned now, before its tries are made");
        // What a try meets is committed, or the run says it is not. The run's snapshot holds it either way (slice 1b), so
        // nothing is refused: --uncommitted is accepted and does nothing, for one version.
        var files = Uncommitted.Files(root, exam);
        if (files.Count > 0) Console.WriteLine(Uncommitted.Said(files));
        // A correctness check that errored in the tries already made is likely to error in the next ones too: said before any is made.
        foreach (var broke in Errored.Of(root, exam, Bank.All(root, exam).Where(a => !a.Orphaned && Bank.Stale(exam, a) is null))) Console.WriteLine($"a check errored: {broke.Sentence}");
        var made = Runner.Run(root, exam, config, nbPath, runner, Environment.CommandLine, Console.Out, keys, files, practice, startOver, jobs);
        if (practice && made is not null) ReadFirst(root, exam, made);
        return 0;
    }

    /// <summary>
    /// After a practice run, what each stage of each practice try ended with and where it is, and the habit it is for: read one
    /// try before making the counted ones (the field report of 2026-12-10, item 12: three faults of an exam were in the first
    /// transcript, and every check came back with a clean verdict). Auspex prints the agent's words and says nothing of them.
    /// </summary>
    internal static void ReadFirst(string root, Exam exam, string log, TextWriter? to = null)
    {
        const int lines = 12;
        to ??= Console.Out;
        var attempts = Bank.Practice(root, exam).Where(a => a.Entry.Id == log && a.Status == AttemptStatus.Completed).ToList();
        if (attempts.Count == 0) return;
        to.WriteLine();
        foreach (var a in attempts)
        {
            var dir = a.Dir(root);
            if (!Transcript.Exists(dir)) continue;
            var t = Transcript.Read(dir);
            var said = (t.Answer ?? "").Trim().Split('\n');
            to.WriteLine($"{Scenarios.Said(a.Configuration)}/{a.TryNumber} {a.Stage}: {t.ToolCalls.Count} tool {(t.ToolCalls.Count == 1 ? "call" : "calls")}, ended {t.Trailer?.ExitReason ?? "with no trailer"}. {(said is [""] ? "It said nothing at the end." : "Its last message:")}");
            if (said is not [""]) foreach (var line in said.Take(lines)) to.WriteLine($"    {line}");
            if (said.Length > lines) to.WriteLine($"    … ({said.Length - lines} more lines)");
            to.WriteLine($"  the whole stage: {Path.GetRelativePath(root, dir)}");
        }
        to.WriteLine();
        to.WriteLine("Read a practice try before making the counted ones: the agent's first moves, what it was told back, and its last message.");
        to.WriteLine($"`auspex grade {exam.Id}` grades these; then ask of each check that failed whether it failed for the reason the check means.");
    }

    /// <summary>
    /// Build an exam's configurations without running anything: each in each scenario, against the one it was made from.
    /// With --configuration, --label or --scenario, those, each with the text of what it changes. What each changes is for
    /// whoever asked to read against its note; that they did is recorded nowhere. What was measured is kept in built.json.
    /// </summary>
    public static int Build(string root, string examId, string? nbPath, string? runner, string? configFile)
    {
        var problems = new List<Problem>();
        var config = Exam.LoadConfig(root, problems, configFile);
        var exam = Exam.Load(root, examId, problems, config.Judges ?? []);
        if (exam is null || problems.Count > 0) throw new AuspexException(string.Join("\n", problems));
        var only = Narrowed(exam);
        var result = Auspex.Build.Run(root, exam, config, nbPath, runner, only, Console.Out);
        foreach (var change in result.Changes)
        {
            foreach (var line in Auspex.Build.Describe(change, withDiff: only is not null)) Console.WriteLine(line);
            Console.WriteLine();
        }
        if (result.Changes.Any(c => c.NotBuilt is null))
        {
            Built.Save(exam, result.Changes);
            Console.WriteLine($"{Path.GetRelativePath(root, Built.FileOf(exam)).Replace('\\', '/')}: what was measured, kept with the exam. Commit the file");
        }
        if (only is null) Console.WriteLine($"`auspex build {exam.Id} --configuration <name>` shows one configuration's change with its text, to read against what it says");
        if (only is null) foreach (var line in Measuring(root, exam, config, nbPath, runner)) Console.WriteLine(line);
        return 0;
    }

    /// <summary>
    /// One configuration against another, as JSON on standard output (answer/6): what an agent quotes when it answers for
    /// a person. The other defaults to the exam's baseline. With --label in place of a name, each configuration
    /// so labelled against the baseline, as a list of answers.
    /// </summary>
    public static int Compare(string root, string examId, string? one, string? other, string? asOf)
    {
        var exam = LoadExam(root, examId);
        if (ConfigurationNames is { Count: > 1 })
            throw new AuspexException($"compare asks of one configuration at a time, and --configuration names {string.Join(" and ", ConfigurationNames)}: `auspex compare {exam.Id} <configuration> [<other>]`");
        one ??= ConfigurationNames?[0];
        var (scenario, at) = (ScenarioGiven(exam, ScenarioName), asOf is null ? (DateTime?)null : Answers.ParseAsOf(asOf));
        if ((one is null) == (LabelFilters is null))
            throw new AuspexException($"compare takes one thing to ask about: `auspex compare {exam.Id} <configuration> [<other>]`, the other defaulting to the exam's baseline; "
                + $"or `auspex compare {exam.Id} --label <key=value>` for each configuration so labelled against the baseline ({string.Join(", ", exam.Configurations.Names)})");
        if (one is null && other is not null) throw new AuspexException("--label compares each configuration with the exam's baseline; a second name goes with a first");
        Console.WriteLine(one is not null ? Scenarios.Json(Answers.Compare(root, exam, one, other, scenario, at), AnswerJson) : Scenarios.Json(Answers.CompareLabelled(root, exam, LabelFilters!, scenario, at), AnswerJson));
        return 0;
    }

    /// <summary>An answer is read as text by an agent: an address keeps its &amp; and a label its ×, where the files' JSON escapes both.</summary>
    internal static readonly System.Text.Json.JsonSerializerOptions AnswerJson = new(Exam.JsonOptions) { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>Where an exam has tries and where it has none, as JSON on standard output (plans/axes-build.md, 3c).</summary>
    public static int Coverage(string root, string examId, string? asOf)
    {
        var exam = LoadExam(root, examId);
        Console.WriteLine(Scenarios.Json(Answers.Coverage(root, exam, asOf is null ? null : Answers.ParseAsOf(asOf)), AnswerJson));
        return 0;
    }

    /// <summary>
    /// Check an exam's Analysis, and with --stamp write what it was checked against (plans/analysis.md). Exit 0 with
    /// nothing to fix, 1 with a problem, 2 for a stamp asked for with no byline.
    /// </summary>
    public static int Analysis(string root, string examId, bool stamp, string? by, List<string>? with, bool json)
    {
        if (stamp && string.IsNullOrWhiteSpace(by))
        {
            Console.Error.WriteLine("analysis --stamp needs --by \"<harness>, <model>\": who wrote this edition (\"Claude Code, claude-fable-5-2\"). --with \"<name>\" adds a person who changed what it says");
            return 2;
        }
        if (!stamp && (by is not null || with is not null))
        {
            Console.Error.WriteLine("--by and --with go with --stamp: without it the Analysis is checked and nothing is written");
            return 2;
        }
        var exam = LoadExam(root, examId);
        var (check, written) = stamp ? Auspex.Analysis.Stamp(root, exam, by!, with) : (Auspex.Analysis.Check(root, exam).Check, null);
        if (json) Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(check, AnswerJson));
        else
        {
            static string At(AnalysisNote n) => (n.Line is { } line ? $"line {line}: " : "") + n.Message + (n.Link is { } link ? $" ({link})" : "");
            Console.WriteLine($"{check.File}: {check.Words} words, {check.LeadWords} in the lead; {Count(check.Citations.Count, "citation")}");
            foreach (var c in check.Citations) Console.WriteLine($"  line {c.Line}: {c.Cites}{(c.Quote is null ? "" : ", quoted")}");
            foreach (var p in check.Problems) Console.WriteLine($"problem: {At(p)}");
            foreach (var w in check.Warnings) Console.WriteLine($"warning: {At(w)}");
            if (written is not null) Console.WriteLine($"stamped {written.Stamped}: {Auspex.Analysis.Byline(written)}. Commit {Layout.AnalysisFile} and {Layout.AnalysisStampFile} together");
            else if (stamp) Console.WriteLine("not stamped: fix the problems above first");
            else if (check.Stamped is null) Console.WriteLine($"not stamped yet: `auspex analysis {exam.Id} --stamp --by \"<harness>, <model>\"` when nothing is left to fix");
            else
            {
                Console.WriteLine($"stamped {check.Stamped}: {check.WrittenBy}{(check.With is { Count: > 0 } names ? $", with {string.Join(" and ", names)}" : "")}");
                foreach (var m in check.Moved) Console.WriteLine($"moved: {m}");
            }
        }
        return check.Problems.Count > 0 ? 1 : 0;
    }

    /// <summary>The exam's predictions, or a refusal naming what is wrong with their files.</summary>
    static List<Prediction> PredictionsOf(string root, Exam exam)
    {
        var problems = new List<Problem>();
        var predictions = Predictions.Load(root, exam, problems);
        return problems.Count == 0 ? predictions : throw new AuspexException(string.Join("\n", problems));
    }

    /// <summary>
    /// Pin a prediction (plans/axes-build.md, slice 6): record the standard it was made under, once, in its file. When
    /// it was made is its author's to write, and required. With no name, every prediction not yet pinned. `run` does this for a prediction whose
    /// configuration it is about to make tries of; this is for pinning one ahead of that, or saying how each stands.
    /// </summary>
    public static int Predict(string root, string examId, string? name)
    {
        var exam = LoadExam(root, examId);
        var predictions = PredictionsOf(root, exam);
        if (name is not null && predictions.All(c => c.Name != name))
            throw new AuspexException($"exam '{exam.Id}' has no prediction '{name}' ({string.Join(", ", predictions.Select(c => c.Name).DefaultIfEmpty("none"))}); a prediction is a file, exams/{exam.Id}/{Layout.PredictionsDir}/<name>.json");
        if (predictions.Count == 0) Console.WriteLine($"{exam.Id}: no predictions. One is a file, exams/{exam.Id}/{Layout.PredictionsDir}/<name>.json: {{\"configuration\": \"<a configuration>\", \"changes\": [{{\"check\": \"<check>\", \"direction\": \"more\"|\"less\"}}]}}");
        var bank = Bank.Select(root, exam).Current;
        foreach (var c in predictions.Where(c => name is null || c.Name == name))
        {
            var written = Predictions.WrittenAt(c.Def.Written!);
            var made = bank.Where(a => c.Pairs.Any(p => p.Mine.Key == a.Configuration)).Select(a => (a.TryNumber, Made: Answers.MadeAt(a.Entry.IdOf(a.Configuration, a.TryNumber)))).Distinct().Count(a => a.Made < written);
            var pinned = Predictions.Stamp(exam, c);
            Console.WriteLine($"{c.Name}: {c.Configuration.Name} against {c.AgainstSaid}{(c.Across ? $", across {c.Pairs.Count} scenarios" : "")}; written {c.Def.Written}"
                + (pinned ? ", its standard pinned now" : "")
                + (made > 0 ? $". {made} {(made == 1 ? "try" : "tries")} of its configuration had been made before then, so this prediction is post hoc, and the report says so" : ""));
            foreach (var p in c.Def.Changes!) Console.WriteLine($"  predicts {Predictions.Said(p, c)}{(p.Because is null ? "" : $": {p.Because}")}");
        }
        return 0;
    }

    /// <summary>
    /// Retire a named configuration, with a reason, or bring one back; with no configuration, say
    /// which are retired. Nothing is deleted: `run` makes no new tries of a retired configuration and the main lists leave it out.
    /// With `--json` the answer is what was done and what is retired now (`retire/1`), in place of the sentence.
    /// </summary>
    public static int Retire(string root, string examId, string? name, string? reason, bool bringBack, bool json = false, bool anyway = false)
    {
        var (answer, said) = Retiring(root, examId, name, reason, bringBack, anyway);
        if (json) Console.WriteLine(Scenarios.Json(answer, AnswerJson));
        else foreach (var line in said) Console.WriteLine(line);
        return 0;
    }

    /// <summary>
    /// `auspex publish <exam> --dir <dest>`: the exam as a viewer reads it, written as a root of its own with this machine
    /// taken out of the records (Publish.Make). Exit 0 when published, 1 when refused or when there is nothing to publish.
    /// With `--json` the answer is `publish/1` in place of the lines.
    /// </summary>
    public static int Publish(string root, string examId, string? dir, bool json, string? configFile, bool practice = false)
    {
        if (dir is null) throw new AuspexException($"say where: auspex publish {examId} --dir <directory>");
        var problems = new List<Problem>();
        var config = Exam.LoadConfig(root, problems, configFile);
        var exam = LoadExam(root, examId);
        // The stop, as `run` has it: over the configurations the exam names that are not retired.
        var retired = Retired.Load(exam);
        if (Stop.Of(root, exam, exam.Configurations.Units.Where(c => !retired.ContainsKey(c.Name)).Select(c => c.Key).ToList()) is { } stop) throw new AuspexStop(stop);
        var (answer, said) = Auspex.Publish.Make(root, exam, dir, config.Publish, PublishMachine.This(root), practice);
        if (json) Console.WriteLine(Scenarios.Json(answer, AnswerJson));
        else foreach (var line in said) Console.WriteLine(line);
        return answer.Did == "published" ? 0 : 1;
    }

    /// <summary>
    /// `auspex keep <exam> --part <part> --reason "..."`: an answer to the stop. For each value that part has in a try
    /// that no longer matches, an entry in kept.json saying it is the same thing as what the exam holds now, on the
    /// author's word. Exit 0 when it wrote; 1 (a refusal) with no reason, or when no try is stale by that part.
    /// </summary>
    public static int Keep(string root, string examId, string? part, string? reason, bool json = false)
    {
        var (answer, said) = Keeping(root, examId, part, reason);
        if (json) Console.WriteLine(Scenarios.Json(answer, AnswerJson));
        else foreach (var line in said) Console.WriteLine(line);
        return 0;
    }

    /// <summary>
    /// The same thing, by measurement: `build` holds the starting workspace of each configuration whose tries no longer
    /// match against the start those tries recorded, writes kept.json where it is the same, and says why where it is not.
    /// </summary>
    internal static List<string> Measuring(string root, Exam exam, AuspexConfig config, string? nbPath = null, string? runner = null)
    {
        var measured = Auspex.Build.Measure(root, exam, config, nbPath, runner);
        if (measured.Count == 0) return [];
        var said = new List<string> { "", "Tries that no longer match what the exam is now, held against the starting workspace as it builds now:" };
        var wrote = measured.SelectMany(m => m.Wrote).Distinct().Where(k => !exam.Kept.Contains(k)).ToList();
        foreach (var m in measured)
            said.Add(m.Why is null
                ? $"  {Scenarios.Said(m.Configuration)}: {TryCount(m.Tries)}, the same thing by measurement: {string.Join(", ", m.Wrote.Select(k => k.Part).Distinct())} kept"
                : $"  {Scenarios.Said(m.Configuration)}: {TryCount(m.Tries)}, nothing kept: {m.Why}");
        if (wrote.Count > 0)
        {
            Kept.Save(exam, [.. exam.Kept, .. wrote]);
            var after = LoadExam(root, exam.Id);
            var still = Bank.Of(root, after).Where(a => !a.Lost && measured.Any(m => m.Why is null && m.Configuration == a.Configuration)).DistinctBy(a => a.Try).Count(a => Bank.Stale(after, a) is not null);
            said.Add($"{Path.GetRelativePath(root, Kept.FileOf(exam)).Replace('\\', '/')}: {Count(wrote.Count, "entry").Replace("entrys", "entries")} written, by measurement. Every report and comparison that reads those tries says so. Commit the file");
            if (still > 0) said.Add($"  {TryCount(still)} of them {(still == 1 ? "is" : "are")} still stale: `auspex list {exam.Id}`");
        }
        if (measured.Any(m => m.Why is not null)) said.Add($"Where nothing was kept, the answer is yours: `auspex run {exam.Id}` says what each is");
        return said;
    }

    internal static (KeepAnswer Answer, List<string> Said) Keeping(string root, string examId, string? part, string? reason)
    {
        var exam = LoadExam(root, examId);
        var keys = Narrowed(exam);
        var stale = Bank.Of(root, exam).Where(a => !a.Lost && a.Met is not null && (keys is null || keys.Contains(a.Configuration)) && exam.Assistants.Any(v => v.Id == a.Configuration))
            .DistinctBy(a => a.Try).Select(a => (Attempt: a, Now: exam.MetOf(a.Configuration))).Select(x => (x.Attempt, x.Now, Moved: Parts.Moved(x.Attempt.Met!, x.Now, exam.KeptFor(x.Attempt.Configuration))))
            .Where(x => x.Moved.Count > 0).ToList();
        var parts = stale.SelectMany(x => x.Moved.Select(m => m.Part)).Distinct().Order(StringComparer.Ordinal).ToList();
        var moved = parts.Count == 0 ? "no try is stale by any part" : $"the parts its tries are stale by: {string.Join(", ", parts)}";
        if (part is null) throw new AuspexException($"say which part: auspex keep {exam.Id} --part <part> --reason \"...\" ({moved})");
        if (!parts.Contains(part)) throw new AuspexException($"no try of {exam.Id} is stale by {part}, so there is nothing to keep ({moved})");
        if (string.IsNullOrWhiteSpace(reason)) throw new AuspexException($"keeping {part} needs the reason it is the same thing, which travels with the tries: --reason \"...\"");

        var date = DateTime.UtcNow.ToString("yyyy-MM-dd");
        var (wrote, absent) = (new List<KeptEntry>(), new List<string>());
        // Narrowed by --configuration, --label or --scenario, the word is about those configurations' tries and no other's.
        string? only(BankAttempt a) => keys is null ? null : a.Configuration;
        foreach (var (a, now, parts_) in stale)
            foreach (var m in parts_.Where(m => m.Part == part))
            {
                // A try with no attempt of a stage asked now cannot be said to be the same thing: there is nothing of that stage to count.
                var missing = part == Parts.Stages ? now.Stages.Where(s => !a.Met!.Stages.Any(t => t.Id == s.Id)).Select(s => s.Id).ToList() : [];
                if (missing.Count > 0) absent.AddRange(missing);
                else if (part == Parts.Stages && Parts.Apart(a.Met!, now))
                    wrote.AddRange(Parts.Lacking(a.Met!, now, exam.KeptFor(a.Configuration)).Select(s => new KeptEntry(part, a.Met!.Stages.First(t => t.Id == s.Id).Hash, s.Hash, Kept.Word, reason.Trim(), date, s.Id, only(a))));
                else wrote.Add(new KeptEntry(part, m.Then, m.Now, Kept.Word, reason.Trim(), date, Configuration: only(a)));
            }
        if (absent.Count > 0)
            throw new AuspexException($"{(absent.Distinct().Count() == 1 ? "stage" : "stages")} {string.Join(", ", absent.Distinct())}: the tries have no attempt of {(absent.Distinct().Count() == 1 ? "it" : "them")}, so they cannot be kept as the same thing. "
                + $"Take the stage out, or put it back as it was (id, prompt, answer sheet), and the tries count as they are; or `auspex run {exam.Id} --start-over`");
        wrote = wrote.Distinct().ToList();
        Kept.Save(exam, [.. exam.Kept, .. wrote]);

        var after = LoadExam(root, examId);
        var again = stale.Count(x => x.Moved.Any(m => m.Part == part) && Parts.Moved(x.Attempt.Met!, after.MetOf(x.Attempt.Configuration), after.KeptFor(x.Attempt.Configuration)).Count == 0);
        var still = stale.Count(x => x.Moved.Any(m => m.Part == part)) - again;
        var file = Path.GetRelativePath(root, Kept.FileOf(exam)).Replace('\\', '/');
        var said = new List<string> { $"{file}: {part} kept as the same thing, on your word ({Count(wrote.Count, "entry").Replace("entrys", "entries")}). {TryCount(again)} {(again == 1 ? "counts" : "count")} again; every report and comparison that reads {(again == 1 ? "it" : "them")} says so. Commit the file" };
        if (still > 0) said.Add($"  {TryCount(still)} {(still == 1 ? "is" : "are")} still stale by another part: `auspex list {exam.Id}`");
        return (new KeepAnswer(KeepAnswer.SchemaName, exam.Id, file, part, wrote, again, still), said);
    }

    /// <summary>What `retire` did, and what it says of it to a person.</summary>
    internal static (RetireAnswer Answer, List<string> Said) Retiring(string root, string examId, string? name, string? reason, bool bringBack, bool anyway = false)
    {
        var exam = LoadExam(root, examId);
        var set = exam.Configurations;
        var file = Path.GetRelativePath(root, Retired.FileOf(exam));
        var marks = Retired.Load(exam);
        bool Named(string n) => set.Wholes.ContainsKey(n);
        RetireAnswer Answer(string did, RetiredMark? was = null) => new(RetireAnswer.SchemaName, exam.Id, file.Replace('\\', '/'), did, name, was,
            marks.OrderBy(m => m.Key, StringComparer.Ordinal).ToDictionary(m => m.Key, m => new RetiredNow(m.Value.Reason, m.Value.Since, Named(m.Key))));
        if (name is null)
        {
            if (reason is not null || bringBack || anyway) throw new AuspexException("say which configuration: auspex retire <exam> <configuration> --reason \"...\", or --bring-back");
            var lines = marks.Select(m => $"{m.Key}: retired {m.Value.Since}: {m.Value.Reason}{(Named(m.Key) ? "" : "  (exam.json names no such configuration now)")}").ToList();
            if (marks.Count == 0) lines.Add($"{exam.Id}: nothing is retired; `auspex retire {exam.Id} <configuration> --reason \"...\"` retires one");
            return (Answer("listed"), lines);
        }
        if (bringBack)
        {
            if (reason is not null || anyway) throw new AuspexException("--bring-back takes no --reason or --anyway: the reason it was retired for goes with the mark");
            if (!marks.Remove(name, out var was))
                throw new AuspexException($"{name} is not retired ({string.Join(", ", marks.Keys.DefaultIfEmpty("nothing is"))})");
            Retired.Save(exam, marks);
            return (Answer("brought_back", was), [$"{file}: {name} is back (it was retired {was.Since}: {was.Reason}); `auspex run {exam.Id}` makes what it lacks again"]);
        }
        if (!Named(name)) throw new AuspexException($"exam '{exam.Id}' has no configuration '{name}' ({string.Join(", ", set.Names)})");
        if (string.IsNullOrWhiteSpace(reason)) throw new AuspexException($"retiring {name} needs its reason, which is kept with it: --reason \"...\"");
        // The baseline is what every other configuration is compared with, so it goes on getting tries: it is never retired.
        if (exam.Baseline == name)
            throw new AuspexException($"{name} is the baseline of exam '{exam.Id}': every other configuration is compared with it, and retired it would get no new tries while they go on getting theirs. "
                + "Name another configuration as \"baseline\" in exam.json first, or take the line out");
        var before = marks.GetValueOrDefault(name);
        marks[name] = new RetiredMark(reason.Trim(), before?.Since ?? DateTime.UtcNow.ToString("yyyy-MM-dd"));
        Retired.Save(exam, marks);
        return before is null
            ? (Answer("retired"), [$"{file}: {name} is retired. Its tries, predictions and comparisons stay; `run` makes no new tries of it. `auspex retire {exam.Id} {name} --bring-back` undoes this"])
            : (Answer("reason_replaced", before), [$"{file}: {name} was already retired, since {before.Since}; its reason is replaced"]);
    }

    public static int Grade(string root, string examId, List<string>? judgeRemaps = null, bool rejudge = false, string? configFile = null)
    {
        var exam = LoadExam(root, examId);
        var keys = Narrowed(exam);
        var problems = new List<Problem>();
        var config = Exam.LoadConfig(root, problems, configFile);
        if (problems.Count > 0) throw new AuspexException(string.Join("\n", problems));
        var selection = Bank.Select(root, exam, keys);
        var judges = exam.Judged || judgeRemaps is { Count: > 0 } ? JudgeClient.From(config, judgeRemaps, rejudge, Console.WriteLine) : null;
        var before = Auspex.Grade.Before(root, selection.Read);
        // What the judges will be asked, said before any is: a regrade's cost is the verdicts not already on file.
        if (judges is { Comparing: false } && Auspex.Grade.Cost(root, exam, selection.Read, judges) is { Count: > 0 } cost)
        {
            Console.WriteLine("judged checks, before any is asked:");
            foreach (var line in cost) Console.WriteLine(line);
        }
        if (judges is not { Comparing: true }) GradeAgain(root, exam, config, selection.Read);
        var grades = Auspex.Grade.Attempts(root, exam, selection.Read, Console.Out, judges);
        var graded = grades.Count(g => g.Checks is not null);
        var invalid = grades.Count(g => g.Invalid is not null);
        var undecided = grades.Where(g => g.Checks is not null && g.Invalid is null && g.Pass is null).ToList();
        var outdated = undecided.Count(g => Auspex.Grade.Outdated(g.Checks!, exam.CorrectnessFor(exam.StageOf(g.Stage))) is not null);
        var untouched = keys is null ? 0 : Bank.Select(root, exam).Read.Count - grades.Count;
        Console.WriteLine($"graded {graded} of {grades.Count} stages{(grades.Count(g => g.Status == AttemptStatus.Skipped) is > 0 and var skipped ? $" ({skipped} not reached)" : "")}; {grades.Count(g => g.Pass == true && g.Invalid is null)} pass{(invalid > 0 ? $", {invalid} invalid" : "")}{(undecided.Count > outdated ? $", {undecided.Count - outdated} undecided" : "")}{(outdated > 0 ? $", {outdated} outdated" : "")}{(untouched > 0 ? $"; {untouched} outside --configuration/--label left as they were" : "")}");
        foreach (var line in Auspex.Grade.ByCheck(grades, before)) Console.WriteLine(line);
        if (Auspex.Grade.OutdatedSummary(exam.Id, grades) is { } summary) Console.WriteLine(summary);
        foreach (var broke in Errored.Of(root, exam, selection.Read)) Console.WriteLine($"a check errored: {broke.Sentence}");
        foreach (var line in Auspex.Analysis.WhyLinks(root, exam)) Console.WriteLine($"a link leads nowhere: {line}");
        foreach (var move in Standard.Moves(root, exam, selection.Current)) Console.WriteLine($"  the standard moved: {move.Sentence}");
        foreach (var spread in Starts.Spread(root, exam, selection.Current.Where(a => a.Counts))) Console.WriteLine($"  {spread.Sentence}");
        if (PracticeSaid(exam, selection.Practice) is { } practised) Console.WriteLine($"  {practised}, graded with the rest and not counted in the results");
        if (untouched == 0 && Configurations.NotGraded(root, exam, Bank.Select(root, exam).Current) is { Count: > 0 } left)
            Console.WriteLine($"  {left.Count} {(left.Count == 1 ? "try" : "tries")} not yet graded under the checks as they are now");
        else if (untouched > 0 && Configurations.NotGraded(root, exam, Bank.Select(root, exam).Current) is { Count: > 0 } rest)
            Console.WriteLine($"  {rest.Count} {(rest.Count == 1 ? "try" : "tries")} elsewhere not yet graded under the checks as they are now: not counted until graded");
        foreach (var line in Bank.Describe(selection.Stale, "not graded")) Console.WriteLine(line);
        if (Bank.DescribeOrphaned(selection.Orphaned) is { } orphaned) Console.WriteLine(orphaned);
        foreach (var (judge, reasons) in judges?.Errors ?? [])
        {
            var top = reasons.GroupBy(r => r).OrderByDescending(g => g.Count()).First();
            Console.WriteLine($"  {judge}: {reasons.Count} check{(reasons.Count == 1 ? "" : "s")} errored; most often ({top.Count()}): {top.Key}");
        }
        return 0;
    }

    /// <summary>
    /// One check, as the exam on disk has it, asked of tries already made, with nothing graded (Grade/CheckTrial.cs).
    /// What a model check would ask its judge is said before any is asked. Exit 0 with an answer, 1 when there is none to give.
    /// </summary>
    /// <summary>Every try in the exam's bank, one line each: counted, not counted, stale, lost and practice, with what each cost and the checks it did not pass.</summary>
    public static int Tries(string root, string examId, bool json)
    {
        var exam = LoadExam(root, examId);
        var answer = TryList.Of(root, exam, Narrowed(exam));
        if (answer.Tries.Count == 0) throw new AuspexException($"exam '{exam.Id}' has no tries{(Narrowed(exam) is null ? "" : " among those selected")}; `auspex run {exam.Id}` makes them");
        if (json) Console.WriteLine(Scenarios.Json(answer, AnswerJson));
        else foreach (var line in TryList.Said(answer)) Console.WriteLine(line);
        return 0;
    }

    /// <summary>
    /// A try's stages as pages a reader can take in (Report/Reading.cs): `<try>` or `<try>/<stage>`, a try by its id or by
    /// the end of it when that names one. With no try, one part of every try, which --only names.
    /// </summary>
    public static int Read(string root, string examId, string? tryRef, string? step, string? only, bool json)
    {
        var exam = LoadExam(root, examId);
        if (only is not null && !Reading.Parts.Contains(only)) throw new AuspexException($"--only {only}: one of {string.Join(", ", Reading.Parts)}");
        if (step is not null && (only is not null || tryRef is null)) throw new AuspexException("--step prints one step of one stage whole: name the try, and leave --only out");
        var keys = Narrowed(exam);
        var bank = Bank.All(root, exam).Where(a => keys is null || keys.Contains(a.Configuration)).ToList();
        List<BankAttempt> asked;
        if (tryRef is null)
        {
            if (only is null && !json) throw new AuspexException($"name a try (`auspex tries {exam.Id}` lists them), or one part of every try: --only {string.Join("|", Reading.Parts)}");
            asked = bank.Where(a => !a.Orphaned).ToList();
        }
        else
        {
            var (id, stage) = tryRef.Split('/', 2) is [var t, var s] ? (t, s) : (tryRef, null);
            var ids = bank.Select(a => a.Try).Distinct().ToList();
            var named = ids.Contains(id) ? [id] : ids.Where(i => i.EndsWith(id, StringComparison.Ordinal)).ToList();
            if (named.Count != 1) throw new AuspexException(named.Count == 0 ? $"exam '{exam.Id}' has no try {id}{(keys is null ? "" : " among those selected")}; `auspex tries {exam.Id}` lists them" : $"{id} is the end of {named.Count} tries' ids: {string.Join(", ", named)}");
            asked = bank.Where(a => a.Try == named[0]).ToList();
            if (stage is not null && !asked.Any(a => a.Stage == stage)) throw new AuspexException($"try {named[0]} has no stage {stage}: its stages are {string.Join(", ", asked.Select(a => a.Stage))}");
            if (stage is not null) asked = asked.Where(a => a.Stage == stage).ToList();
            if (step is not null && asked.Count > 1) throw new AuspexException($"--step {step}: try {named[0]} has {asked.Count} stages, so say which: {string.Join(", ", asked.Select(a => $"{named[0]}/{a.Stage}"))}");
        }
        if (asked.Count == 0) throw new AuspexException($"exam '{exam.Id}' has no tries{(keys is null ? "" : " among those selected")}; `auspex run {exam.Id}` makes them");
        var readings = asked.OrderBy(a => exam.Assistants.FindIndex(v => v.Id == a.Configuration)).ThenBy(a => a.TryNumber).ThenBy(a => a.Try, StringComparer.Ordinal).ThenBy(a => a.Entry.Stages!.IndexOf(a.Stage))
            .Select(a => Reading.Of(root, exam, a)).ToList();
        if (json) { Console.WriteLine(Scenarios.Json(new ReadAnswer(ReadAnswer.SchemaName, exam.Id, readings), AnswerJson)); return 0; }
        var lines = TryList.Of(root, exam, asked.Select(a => a.Configuration).Distinct().ToList()).Tries.ToDictionary(t => t.Id);
        foreach (var r in readings) Console.WriteLine(Reading.Markdown(exam, r, lines.GetValueOrDefault(r.Try), step, only));
        return 0;
    }

    /// <summary>One regular expression held to every line of the record of the tries: current, practice and lost, or the ones --try names.</summary>
    public static int Grep(string root, string examId, string pattern, List<string>? places, string? kind, List<string>? tries, bool json)
    {
        var exam = LoadExam(root, examId);
        var keys = Narrowed(exam);
        var bank = Bank.All(root, exam).Where(a => keys is null || keys.Contains(a.Configuration)).ToList();
        var asked = tries is null ? Auspex.Grep.Default(exam, bank) : bank.Where(a => tries.Any(t => a.Try == t || a.Try.EndsWith(t, StringComparison.Ordinal))).ToList();
        if (tries?.FirstOrDefault(t => !asked.Any(a => a.Try == t || a.Try.EndsWith(t, StringComparison.Ordinal))) is { } missing)
            throw new AuspexException($"exam '{exam.Id}' has no try {missing}{(keys is null ? "" : " among those selected")}; `auspex tries {exam.Id}` lists them");
        if (asked.Count == 0) throw new AuspexException($"exam '{exam.Id}' has no tries{(keys is null ? "" : " among those selected")} to search; `auspex run {exam.Id}` makes them");
        var answer = Auspex.Grep.Of(root, exam, asked, pattern, places, kind);
        if (json) Console.WriteLine(Scenarios.Json(answer, AnswerJson));
        else foreach (var line in Auspex.Grep.Lines(answer)) Console.WriteLine(line);
        return 0;
    }

    public static int Check(string root, string examId, string check, List<string>? tries, bool linked, bool rejudge, bool json, string? configFile)
    {
        var exam = LoadExam(root, examId);
        var asked = CheckTrial.Asked(root, exam, check, Bank.Select(root, exam, Narrowed(exam)).Read, tries, linked);
        if (asked.Count == 0) throw new AuspexException($"no completed stage of a current or practice try carries check '{check}'{(tries is not null || linked || Narrowed(exam) is not null ? " among those asked for" : "")}, so there is nothing to ask it of");
        JudgeClient? judges = null;
        var log = json ? Console.Error : Console.Out;
        if (asked.Any(a => Checks.AsksAModel(exam.ChecksFor(exam.StageOf(a.Stage))[check].Spec)))
        {
            var problems = new List<Problem>();
            var config = Exam.LoadConfig(root, problems, configFile);
            if (problems.Count > 0) throw new AuspexException(string.Join("\n", problems));
            judges = JudgeClient.From(config, null, rejudge, log.WriteLine);
            judges.Trial = true;
            if (Auspex.Grade.Cost(root, exam, asked, judges, check) is { Count: > 0 } cost)
            {
                log.WriteLine($"check '{check}' asks a model; before any is asked:");
                foreach (var line in cost) log.WriteLine(line);
            }
        }
        var answer = CheckTrial.Try(root, exam, check, asked, judges, log, narrowed: tries is not null || linked || Narrowed(exam) is not null);
        if (json) Console.WriteLine(Scenarios.Json(answer, AnswerJson));
        else foreach (var line in CheckTrial.Said(answer)) Console.WriteLine(line);
        return 0;
    }

    /// <summary>
    /// Before grading: each try through Harbor whose script checks changed since it was made is graded again in Harbor's
    /// verifier (Run/Regrade.cs), said first since it takes the engine and about a minute a try. One that cannot be
    /// says why, and its verdicts are outdated as before.
    /// </summary>
    static void GradeAgain(string root, Exam exam, AuspexConfig config, List<BankAttempt> attempts)
    {
        var asked = Regrade.Needed(root, exam, attempts);
        if (asked.Count == 0) return;
        var checks = asked.SelectMany(a => a.Checks).Distinct().Order(StringComparer.Ordinal).ToList();
        Console.WriteLine($"{(checks.Count == 1 ? "script check" : "script checks")} {string.Join(", ", checks)} {(checks.Count == 1 ? "is" : "are")} not as {(asked.Count == 1 ? "1 try" : $"{asked.Count} tries")} through Harbor met {(checks.Count == 1 ? "it" : "them")}: grading {(asked.Count == 1 ? "it" : "each")} again in Harbor's verifier, from what the try kept, with no agent started");
        foreach (var a in asked)
        {
            var label = $"{Scenarios.FileName(a.Attempts[0].Configuration)}/{a.Attempts[0].TryNumber}";
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var result = Regrade.Try(root, exam, config, a);
            Console.WriteLine(result.Done ? $"  {label}  graded again  {clock.Elapsed.TotalSeconds:0}s" : $"  {label}  not graded again: {result.Why}");
            foreach (var differs in result.Differs) Console.WriteLine($"    {differs}");
        }
    }

    static Exam LoadExam(string root, string examId)
    {
        var problems = new List<Problem>();
        var exam = Exam.Load(root, examId, problems)
            ?? throw new AuspexException($"exam '{examId}' does not load:\n" + string.Join("\n", problems));
        return exam;
    }

    /// <summary>--configuration name (repeatable): the configurations a verb reads, each one named.</summary>
    public static List<string>? ConfigurationNames;
    /// <summary>--label key[=glob] (repeatable): the configurations carrying every one, on a verb that reads or makes tries.</summary>
    public static List<string>? LabelFilters;
    /// <summary>--scenario: the one scenario a verb is narrowed to.</summary>
    public static string? ScenarioName;

    /// <summary>The scenario --scenario names, checked against the exam's; null when none was given.</summary>
    static string? ScenarioGiven(Exam exam, string? name)
    {
        if (name is null) return null;
        if (exam.Scenarios.Count == 0) throw new AuspexException($"--scenario {name}: exam '{exam.Id}' has one scenario, which has no name");
        return exam.Scenarios.Any(s => s.Id == name) ? name
            : throw new AuspexException($"--scenario {name}: exam '{exam.Id}' has no such scenario ({string.Join(", ", exam.Scenarios.Select(s => s.Id))})");
    }

    /// <summary>
    /// The configurations `run` makes, by unit: every one in every scenario; with --configuration, each one named;
    /// with --label, those carrying it; with --scenario, in that scenario only. A retired one is left out of a plain run,
    /// and refused when asked for by name.
    /// </summary>
    internal static List<string> ForRun(Exam exam, List<string>? names, List<string>? labels = null, string? scenario = null)
    {
        var asked = Selected(exam, names, labels, scenario);
        var retired = Retired.Load(exam);
        foreach (var name in names ?? [])
            if (retired.TryGetValue(name, out var mark))
                throw new AuspexException($"{name} is retired ({mark.Since}: {mark.Reason}), so no new tries are made of it; `auspex retire {exam.Id} {name} --bring-back` first");
        asked = asked.Where(c => !retired.ContainsKey(c.Name)).ToList();
        if (asked.Count == 0) throw new AuspexException($"every configuration {(labels is null ? $"of exam '{exam.Id}'" : "so labelled")} is retired, so there is nothing to run; `auspex retire {exam.Id}` lists them");
        return asked.Select(c => c.Key).ToList();
    }

    /// <summary>The units names, labels and a scenario select: all of them when none is given; with names, each one named.</summary>
    static List<Configuration> Selected(Exam exam, List<string>? names, List<string>? labels, string? scenario)
    {
        var set = exam.Configurations;
        if (names is not null && labels is not null) throw new AuspexException("--configuration and --label: one or the other. --configuration names each one; --label is every one carrying the label");
        foreach (var name in names ?? [])
            if (!set.Wholes.ContainsKey(name))
                throw new AuspexException($"--configuration {name}: exam '{exam.Id}' has no such configuration ({string.Join(", ", set.Names)})");
        var place = ScenarioGiven(exam, scenario);
        var units = set.Units.Where(c => (names is null || names.Contains(c.Name)) && (place is null || c.Scenario == place) && (labels is null || labels.All(f => Labels.Matches(c.Whole.Labels, f)))).ToList();
        if (units.Count == 0)
            throw new AuspexException($"no configuration of exam '{exam.Id}' carries {string.Join(" and ", labels ?? [])}; `auspex list {exam.Id}` prints each label with its values");
        return units;
    }

    /// <summary>What --configuration, --label and --scenario narrow a verb to, as units' keys. Null when nothing narrows.</summary>
    static List<string>? Narrowed(Exam exam) =>
        ConfigurationNames is null && LabelFilters is null && ScenarioGiven(exam, ScenarioName) is null ? null : Selected(exam, ConfigurationNames, LabelFilters, ScenarioName).Select(c => c.Key).ToList();

    /// <summary>An exam's scenarios, its configurations with what each says and its tries, and its labels with how many configurations carry each.</summary>
    static void ListConfigurations(string root, Exam exam)
    {
        var set = exam.Configurations;
        var bank = Bank.Of(root, exam);
        // Tries made: a configuration's current stages that count, over the stages a try of it has.
        int Made(Configuration c) => bank.Count(a => a.Configuration == c.Key && a.Counts && Bank.Stale(exam, a) is null) / Math.Max(1, exam.StagesOf(c.Key).Count);
        if (exam.Scenarios.Count > 0)
        {
            Console.WriteLine("  scenarios:");
            var id = exam.Scenarios.Max(s => s.Id.Length);
            foreach (var s in exam.Scenarios)
                Console.WriteLine($"    {s.Id.PadRight(id)}  {(s.Fixture is null ? "" : $"in {s.Fixture}; ")}{string.Join(", ", s.Stages)}{(s.About is null ? "" : $"  {s.About}")}");
        }
        var retired = Retired.Load(exam);
        Console.WriteLine($"  {Count(set.Wholes.Count, "configuration")}; {TryCount(exam.Tries)} wanted of each{(exam.Scenarios.Count > 0 ? $" in each of {exam.Scenarios.Count} scenarios" : "")}");
        if (exam.Baseline is { } baseline) Console.WriteLine($"  baseline: {baseline}; every other configuration is compared with it by default");
        else if (set.Wholes.Count > 1) Console.WriteLine("  no baseline: nothing is compared by default (name one configuration as \"baseline\" in exam.json)");
        var wide = set.Names.Max(n => n.Length);
        foreach (var w in set.Wholes.Values)
            Console.WriteLine($"    {w.Name.PadRight(wide)}  {set.Says(w.Name)}{(w.Labels.Count > 0 ? $"  [{Labels.Format(w.Labels)}]" : "")}{(retired.ContainsKey(w.Name) ? "  retired" : "")}{(w.Note is null ? "" : $"  {w.Note}")}");
        var counts = Configurations.LabelCounts(exam);
        if (counts.Count > 0)
        {
            Console.WriteLine("  labels on configurations:");
            foreach (var (key, values) in counts) Console.WriteLine($"    {key}: {string.Join(", ", values.Select(v => $"{v.Key} ({v.Value})"))}");
        }
        var width = Math.Max("configuration".Length, set.Units.Max(c => c.Said.Length));
        Console.WriteLine($"  {"configuration".PadRight(width)}  stages  tries  wanted");
        foreach (var c in set.Units)
            Console.WriteLine($"  {c.Said.PadRight(width)}  {exam.StagesOf(c.Key).Count,-6}  {Made(c),-5}  {exam.Tries,-6}".TrimEnd());
        var predictionProblems = new List<Problem>();
        foreach (var c in Predictions.Load(root, exam, predictionProblems))
            Console.WriteLine($"  prediction {c.Name}: {c.Configuration.Name} against {c.AgainstSaid}{(c.Across ? " across every scenario" : "")}, {Count(c.Def.Changes!.Count, "change")} expected, written {c.Def.Written}");
        foreach (var problem in predictionProblems) Console.WriteLine($"  {problem}");
        // What each configuration does to the starting workspace against the one it was made from: measured by `build`.
        var standing = Built.Stand(exam);
        var unbuilt = set.Units.Where(c => c.Whole.From is not null && !standing.ContainsKey(c.Key)).Select(c => c.Said).ToList();
        if (unbuilt.Count > 0) Console.WriteLine($"  not built against what it was made from: {string.Join("; ", unbuilt)}  (`auspex build {exam.Id}`)");
        foreach (var e in standing.Values.Where(e => e.From is null && e.Changed.Count > 0))
            Console.WriteLine($"  {Scenarios.Said(e.Configuration, e.Scenario)}: {Built.Said(e)}, so its setup does not give the same workspace each time");
        foreach (var u in Uncommitted.Of(exam, bank.Where(a => a.Counts && Bank.Stale(exam, a) is null))) Console.WriteLine($"  {u.Sentence}");
        foreach (var o in OtherRunner.Of(exam, bank.Where(a => a.Counts && Bank.Stale(exam, a) is null))) Console.WriteLine($"  {o.Sentence}");
        foreach (var broke in Errored.Of(root, exam, bank.Where(a => Bank.Stale(exam, a) is null))) Console.WriteLine($"  a check errored: {broke.Sentence}");
        foreach (var u in Starts.Spread(root, exam, bank.Where(a => a.Counts && Bank.Stale(exam, a) is null))) Console.WriteLine($"  {u.Sentence}");
        if (PracticeSaid(exam, Bank.Practice(root, exam), ids: true) is { } practised) Console.WriteLine($"  {practised}: made to be read, graded, and never counted");
        // Counted in tries, one line for each thing that moved, since a try is matched whole.
        foreach (var why in bank.Select(a => (a.Try, Why: Bank.Stale(exam, a), Lacks: Bank.Lacks(exam, a) is not null)).Where(x => x.Why is not null).Distinct().GroupBy(x => (x.Why, x.Lacks)))
            Console.WriteLine($"  {TryCount(why.Count())} no longer {(why.Count() == 1 ? "matches" : "match")}, not counted: {why.Key.Why}{(why.Key.Lacks ? $"  (nothing else moved; `auspex run {exam.Id} --start-over` makes whole tries in their place)" : "")}");
        if (Stop.Of(root, exam, set.Units.Where(c => !retired.ContainsKey(c.Name)).Select(c => c.Key).ToList()) is not null)
            Console.WriteLine($"  `auspex run {exam.Id}` will stop and ask which it is: a configuration has tries, and none that matches what the exam is now");
        foreach (var k in Kept.Of(exam, bank.Where(a => a.Counts && Bank.Stale(exam, a) is null))) Console.WriteLine($"  {k.Sentence}");
        foreach (var k in Kept.Idle(exam)) Console.WriteLine($"  {Layout.KeptFile}: an entry no longer applies, since the exam has moved on: {Kept.Said(k)}");
        if (Bank.DescribeOrphaned(Bank.Select(root, exam).Orphaned) is { } orphaned) Console.WriteLine(orphaned);
        foreach (var w in Bank.Withdrawn(root, exam))
            Console.WriteLine($"  {Scenarios.Said(w.Of.Configuration)}, try {w.Of.TryNumber} ({w.Of.Try}): taken out of the bank{(w.Mark is { } m ? $" on {m.Since}: {m.Reason}" : "")}; not counted");
    }

    static string Count(int n, string one) => $"{n} {one}{(n == 1 ? "" : "s")}";
    static string TryCount(int n) => $"{n} {(n == 1 ? "try" : "tries")}";

    /// <summary>Ask for each variable the config names and nothing sets, and try it; with <c>--check</c>, what is set up, asking nothing.</summary>
    public static int Setup(string root, bool check, bool probe, List<string> names) =>
        check ? (names.Count > 0 ? throw new AuspexException("--check asks for nothing, so it takes no variable's name") : SetupCheck.RunAsync(root, probe, Console.Out).GetAwaiter().GetResult())
        : probe ? throw new AuspexException("--probe goes with --check")
        : Auspex.Setup.RunAsync(root, names, Console.Out, Auspex.Setup.Terminal()).GetAwaiter().GetResult();

    /// <summary>
    /// The exploration report over the exam's current tries, among those selected: stats.json (the
    /// configurations and each value against its axis's live one, configurations/1, stamped with what it was built from),
    /// results.jsonl a row per stage, and summary.md, under
    /// reports/&lt;exam&gt;/explore/. An earlier report there is moved aside, not overwritten.
    /// </summary>
    public static int Report(string root, string examId)
    {
        var exam = LoadExam(root, examId);
        var keys = Narrowed(exam);
        var selection = Bank.Select(root, exam, keys);
        if (selection.Current.Count == 0)
            throw new AuspexException($"exam '{exam.Id}' has no current tries{(keys is null ? "" : " among those selected")} to report; `auspex run {exam.Id}` makes them"
                + (PracticeSaid(exam, selection.Practice) is { } practised ? $". It has {practised}, which a report never reads" : ""));
        var rows = Results.Collect(root, exam, selection.Current);
        var narrowed = string.Join(" ", (LabelFilters ?? []).Select(v => $"--label {v}").Concat((ConfigurationNames ?? []).Select(n => $"--configuration {n}")).OfType<string>());
        var built = Stamp.Of(exam, selection, narrowed.Length > 0 ? narrowed : null, DateTime.UtcNow);

        var stats = Configurations.Compute(root, exam, selection.Current, Bank.Of(root, exam), rows, built, PredictionsOf(root, exam));
        var outDir = Layout.ReportExplore(root, exam.Id);
        KeepEarlier(outDir);
        Directory.CreateDirectory(outDir);
        Results.Write(Path.Combine(outDir, Layout.ResultsFile), rows);
        File.WriteAllText(Path.Combine(outDir, Layout.StatsFile), Scenarios.Json(stats, Exam.JsonOptions) + "\n");
        File.WriteAllText(Path.Combine(outDir, Layout.SummaryFile), Configurations.Markdown(stats));
        Console.WriteLine($"{Path.GetRelativePath(root, Path.Combine(outDir, Layout.SummaryFile))}");
        var notRun = stats.Configurations.Where(c => c.State == "not_run").ToList();
        var notGraded = stats.Configurations.Sum(c => c.NotGraded);
        Console.WriteLine($"  {stats.Configurations.Count(c => c.State is "made" or "partial")} of {stats.Configurations.Count} configurations have graded tries{(notRun.Count > 0 ? $"; not run: {string.Join(", ", notRun.Select(c => Scenarios.Said(c.Key)))}" : "")}"
            + (notGraded > 0 ? $"; {notGraded} {(notGraded == 1 ? "try is" : "tries are")} not yet graded under the checks as they are now and not counted: `auspex grade {exam.Id}`" : ""));
        foreach (var c in stats.Comparisons) Console.WriteLine($"  {c.Sentence}");
        foreach (var c in stats.Predictions ?? [])
        {
            Console.WriteLine($"  prediction {c.Name}:");
            foreach (var p in c.Changes) Console.WriteLine($"    {p.Sentence}");
            foreach (var label in c.Labels) Console.WriteLine($"    {label}");
        }
        foreach (var u in stats.Uncommitted ?? []) Console.WriteLine($"  {u.Sentence}");
        foreach (var k in stats.Kept ?? []) Console.WriteLine($"  {k.Sentence}");
        foreach (var o in stats.OtherRunner ?? []) Console.WriteLine($"  {o.Sentence}");
        foreach (var (key, mixed) in built.Mixed ?? []) Console.WriteLine($"warning: the tries of {Scenarios.Said(key)} were made under mixed conditions: {string.Join("; ", mixed)}");
        foreach (var line in Bank.Describe(selection.Stale, "left out")) Console.WriteLine(line);
        if (Bank.DescribeOrphaned(selection.Orphaned) is { } orphaned) Console.WriteLine(orphaned);
        return 0;
    }

    /// <summary>An earlier report in the directory is moved into one of its own beside the new one, named by when it was built, so a report is never overwritten.</summary>
    static void KeepEarlier(string outDir)
    {
        var stats = Path.Combine(outDir, Layout.StatsFile);
        if (!File.Exists(stats)) return;
        var at = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(stats))?["built_from"]?["at"]?.GetValue<string>() is { } stamp && DateTime.TryParse(stamp, null, System.Globalization.DateTimeStyles.AdjustToUniversal, out var when)
            ? when : File.GetLastWriteTimeUtc(stats);
        var earlier = Path.Combine(outDir, at.ToString("yyyyMMdd-HHmmss"));
        Directory.CreateDirectory(earlier);
        foreach (var file in Directory.GetFiles(outDir)) File.Move(file, Path.Combine(earlier, Path.GetFileName(file)), overwrite: true);
    }
}
