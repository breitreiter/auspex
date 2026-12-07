namespace Auspex;

/// <summary>One method per verb. Each loads what it needs, prints, and returns the exit code.</summary>
static class Verbs
{
    /// <summary>
    /// Validate and print, per exam: its stages, checks and the tries it wants; its axes, and each configuration it names
    /// or has tries of with its current tries against that; the stale ones. A label filter keeps the exams whose labels,
    /// or whose fixtures', match every filter.
    /// </summary>
    public static int List(string root, string? examId, List<string>? labelFilters = null, string? configFile = null)
    {
        var problems = new List<Problem>();
        var config = Exam.LoadConfig(root, problems, configFile);
        var examIds = examId is not null ? [examId] : Directory.Exists(Layout.Exams(root))
            ? Directory.GetDirectories(Layout.Exams(root)).Where(d => File.Exists(Layout.ExamFileIn(d))).Select(d => Path.GetFileName(d)!).Order(StringComparer.Ordinal).ToArray()
            : [];
        if (examIds.Length == 0) throw new AuspexException($"no exams under {Layout.Exams(root)}" + (Directory.Exists(Path.Combine(root, "suites")) ? "; this root has suites/, the layout of proctor 0.3, which docs/porting-from-suites.md maps to exams of stages and axes" : ""));

        var exit = 0;
        foreach (var id in examIds)
        {
            var exam = Exam.Load(root, id, problems, config.Judges ?? []);
            if (exam is null) { exit = 1; continue; }
            var labels = exam.AllLabels();
            if (labelFilters?.All(f => Labels.Matches(labels, f)) == false) continue;
            Console.WriteLine(exam.Def.Description is { } about ? $"{exam.Id}: {about}" : exam.Id);
            var levels = exam.Stages.SelectMany(c => exam.ChecksFor(c).Select(k => (k.Key, k.Value.Level))).Distinct().GroupBy(k => k.Level).ToList();
            var fixtures = exam.Stages.Select(c => c.Fixture).OfType<string>().Distinct().Count();
            var byLevel = levels.Count < 2 ? "" : " (" + string.Join(", ", levels.Select(g => $"{g.Count()} of {g.Key switch { "exam" => "the exam's", "fixture" => fixtures == 1 ? "the fixture's" : "the fixtures'", _ => "the stages' own" }}")) + ")";
            var size = exam.Axes.Conditions.Count > 0 ? Count(exam.Stages.Count, "stage") : $"one job of {Count(exam.Stages.Count, "stage")}";
            Console.WriteLine($"  {size}, {Count(levels.Sum(g => g.Count()), "check")}{byLevel}, {TryCount(exam.Tries)} wanted{(exam.Judged ? "; judged" : "")}");
            Console.WriteLine($"  stages: {string.Join(", ", exam.Stages.Select(c => c.Id))}");
            // A stage's id is its label on screen; these will not read as one (plans/bank.md, B9). Said, never refused.
            if (exam.UnreadableStageIds() is { Count: > 0 } unreadable) Console.WriteLine($"  stage ids that will not read as a label (over 20 characters, or a number): {string.Join(", ", unreadable)}");
            if (labels.Count > 0) Console.WriteLine($"  labels: {Labels.Format(labels)}");
            // A check with no reason, neither its author's nor a guardrail's default (check-evidence.md, C1). Listed, not refused, until the exams have theirs.
            var unexplained = exam.Stages.SelectMany(c => exam.ChecksFor(c).Where(k => Checks.WhyOf(k.Value.Spec) is null).Select(k => k.Key)).Distinct().ToList();
            if (unexplained.Count > 0) Console.WriteLine($"  {Count(unexplained.Count, "check")} with no why: {string.Join(", ", unexplained)}");
            ListAxes(root, exam);
            if (Bank.Earlier(root, exam.Id) is > 0 and var earlier)
                Console.WriteLine($"  {Count(earlier, "attempt")} made by an earlier version {(earlier == 1 ? "is" : "are")} still in {Layout.BankDir}/{exam.Id}/, and read by nothing: its files name what was under test another way");
        }
        foreach (var p in problems) Console.Error.WriteLine(p);
        return exit;
    }

    /// <summary>The practice tries among some stages, as a phrase: "2 practice tries (a/3, b/3)", each with its try's id when asked; null when there are none.</summary>
    internal static string? PracticeSaid(Exam exam, IEnumerable<BankAttempt> practice, bool ids = false)
    {
        var tries = practice.DistinctBy(a => a.Try).Select(a => $"{(exam.Axes.Of(a.Configuration) is { } c ? c.Said : a.Configuration)}/{a.TryNumber}{(ids ? $" {a.Try}" : "")}").ToList();
        return tries.Count == 0 ? null : $"{tries.Count} {(tries.Count == 1 ? "practice try" : "practice tries")} ({string.Join(", ", tries)})";
    }

    /// <summary>Make what the exam lacks: the configurations it names, or with --configuration or --value the one asked for.</summary>
    public static int Run(string root, string examId, string? nbPath, string? runner, string? configFile = null, bool uncommitted = false, bool practice = false, bool startOver = false)
    {
        var problems = new List<Problem>();
        var config = Exam.LoadConfig(root, problems, configFile);
        var exam = Exam.Load(root, examId, problems, config.Judges ?? []);
        if (exam is null || problems.Count > 0)
        {
            foreach (var p in problems) Console.Error.WriteLine(p);
            return 1;
        }
        (exam, var keys) = ForRun(root, exam, config.Judges ?? [], ValueFilters, ConfigurationName, ScenarioName);
        // The stop comes before anything is written, a prediction's pin included (Runner.Run holds the same rule for its other callers).
        if (!practice && !startOver && Stop.Of(root, exam, keys) is { } stop) throw new AuspexStop(stop);
        // A prediction whose configuration is about to be run is pinned first: the standard it was made under is on record before the tries.
        foreach (var prediction in PredictionsOf(root, exam).Where(c => keys.Contains(c.Configuration.Key)))
            if (Predictions.Stamp(exam, prediction)) Console.WriteLine($"prediction {prediction.Name}: its standard pinned now, before its tries are made");
        // What a try meets is committed, or the run says it is not. The run's snapshot holds it either way (slice 1b), so
        // nothing is refused: --uncommitted is accepted and does nothing, for one version.
        var files = Uncommitted.Files(root, exam);
        if (files.Count > 0) Console.WriteLine(Uncommitted.Said(files));
        Runner.Run(root, exam, config, nbPath, runner, Environment.CommandLine, Console.Out, keys, files, practice, startOver);
        return 0;
    }

    /// <summary>
    /// Build an exam's values without running anything (plans/axes-build.md, 3b): the reference, each value alone against
    /// it, and each carried configuration of several values against its values alone. With --value, that one value, with
    /// its text. What each value changes is for whoever asked to read against its note; that they did is recorded nowhere.
    /// </summary>
    public static int Build(string root, string examId, string? nbPath, string? runner, string? configFile)
    {
        var problems = new List<Problem>();
        var config = Exam.LoadConfig(root, problems, configFile);
        var exam = Exam.Load(root, examId, problems, config.Judges ?? []);
        if (exam is null || problems.Count > 0) throw new AuspexException(string.Join("\n", problems));
        var axes = exam.Axes;
        if (ConfigurationName is not null) throw new AuspexException("--configuration does not go with build: every configuration the exam carries is checked when no --value is given");
        if (ValueFilters is { Count: > 1 }) throw new AuspexException("build looks at one value at a time: one --value. Several values together are a configuration: name it under \"configurations\" and build with no --value");

        (string Axis, string Value)? only = null;
        if (ValueFilters?[0] is { } named)
        {
            var given = ValuesGiven(exam, [named]).Single();
            if (axes.HeldAt(given.Key) == given.Value)
                throw new AuspexException($"{named} is where its axis is held ({(axes.Def[given.Key].Live == given.Value ? "its live value" : "its first value, with none live")}): the other values are built against it, so there is nothing of its own to look at");
            only = (given.Key, given.Value);
        }

        var result = Auspex.Build.Run(root, exam, config, nbPath, runner, only, Console.Out);
        foreach (var change in result.Values)
        {
            foreach (var line in Auspex.Build.Describe(change, withDiff: only is not null)) Console.WriteLine(line);
            Console.WriteLine();
        }
        var combinations = Combinations.Load(exam);
        var changed = false;
        foreach (var c in result.Combinations)
        {
            Console.WriteLine(c.NotBuilt is not null ? $"{c.Name ?? c.Label}: not checked: {c.NotBuilt}"
                : c.Differs.Count == 0 && c.Unclear.Count > 0 ? $"{c.Name ?? c.Label}: cannot be told from its values alone, since several of them change the same lines. What each value does alone does not say what this does; put what each value writes on lines apart, or look at this configuration itself."
                : c.Differs.Count == 0 ? $"{c.Name ?? c.Label}: its values put together, and nothing more"
                : $"{c.Name ?? c.Label}: MORE THAN ITS VALUES PUT TOGETHER, so some script reads more than one axis. What each value does alone does not say what this does.");
            foreach (var path in c.Differs.Concat(c.Unclear)) Console.WriteLine($"  {path}");
            if (c.NotBuilt is null) changed |= combinations.Add(new CombinationCheck(c.Configuration, c.Hash, result.Base, c.Differs, DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'"), c.Unclear.Count > 0 ? c.Unclear : null));
        }
        if (changed) combinations.Save(exam);
        if (only is null) Console.WriteLine($"`auspex build {exam.Id} --value <axis=value>` shows one value's change with its text, to read against what the value says");
        if (only is null) foreach (var line in Measuring(root, exam, config, nbPath, runner)) Console.WriteLine(line);
        return 0;
    }

    /// <summary>
    /// One value of an axis against another, every other axis held, as JSON on standard output (plans/axes-build.md, 3c):
    /// what an agent quotes when it answers for a person. Against defaults to the axis's live value.
    /// </summary>
    public static int Compare(string root, string examId, string? what, string? against, List<string>? within, string? asOf)
    {
        var exam = LoadExam(root, examId);
        var axes = exam.Axes;
        if ((what is null) == (ConfigurationName is null))
            throw new AuspexException($"compare takes one thing to ask about: `auspex compare {exam.Id} <axis>=<value>` for a value, or `auspex compare {exam.Id} --configuration <name>` for a configuration");
        var (holding, at) = (within is null ? null : ValuesGiven(exam, within), asOf is null ? (DateTime?)null : Answers.ParseAsOf(asOf));
        // --scenario holds the comparison to one scenario; without it, it is made in each and read across them.
        if (ScenarioGiven(exam, ScenarioName) is { } place) (holding ??= [])[Scenarios.Axis] = place;
        ComparisonAnswer answer;
        if (what is not null)
        {
            var (axis, value) = ValuesGiven(exam, [what]).Single();
            if (against is not null && !axes.Def[axis].Values!.ContainsKey(against))
                throw new AuspexException($"--against {against}: not a value of axis '{axis}' ({string.Join(", ", axes.Def[axis].Values!.Keys)})");
            answer = Answers.Compare(root, exam, axis, value, against, holding, at);
        }
        else
        {
            // A configuration by the name the exam gives it, or spelled out as axis=value,…
            Configuration Named(string flag, string given) => axes.Named.FirstOrDefault(c => c.Name == given) ?? axes.Of(given)
                ?? throw new AuspexException($"{flag} {given}: not a configuration exam '{exam.Id}' names ({string.Join(", ", axes.Named.Select(c => c.Name!).Distinct().DefaultIfEmpty("none"))}), nor one spelled as axis=value for every axis");
            answer = Answers.Compare(root, exam, Named("--configuration", ConfigurationName!), against is null ? null : Named("--against", against), holding, at);
        }
        Console.WriteLine(Scenarios.Json(answer, AnswerJson));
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
        if (predictions.Count == 0) Console.WriteLine($"{exam.Id}: no predictions. One is a file, exams/{exam.Id}/{Layout.PredictionsDir}/<name>.json: {{\"configuration\": \"<a named configuration>\", \"changes\": [{{\"check\": \"<check>\", \"direction\": \"more\"|\"less\"}}]}}");
        var bank = Bank.Select(root, exam).Current;
        foreach (var c in predictions.Where(c => name is null || c.Name == name))
        {
            var written = Predictions.WrittenAt(c.Def.Written!);
            var made = bank.Where(a => a.Configuration == c.Configuration.Key).Select(a => (a.TryNumber, Made: Answers.MadeAt(a.Entry.IdOf(a.Configuration, a.TryNumber)))).Distinct().Count(a => a.Made < written);
            var pinned = Predictions.Stamp(exam, c);
            Console.WriteLine($"{c.Name}: {c.Configuration.Name} against {c.Against.Said}; written {c.Def.Written}"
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
        if (Stop.Of(root, exam, exam.Axes.Named.Where(c => !retired.ContainsKey(c.Name!)).Select(c => c.Key).ToList()) is { } stop) throw new AuspexStop(stop);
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
        // Narrowed by --configuration or --value, the word is about those configurations' tries and no other's.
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
        var axes = exam.Axes;
        var file = Path.GetRelativePath(root, Retired.FileOf(exam));
        var marks = Retired.Load(exam);
        bool Named(string n) => axes.Named.Any(c => c.Name == n);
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
        var configuration = axes.Named.FirstOrDefault(c => c.Name == name)
            ?? throw new AuspexException($"exam '{exam.Id}' names no configuration '{name}' ({string.Join(", ", axes.Named.Select(c => c.Name!).DefaultIfEmpty("none"))})");
        if (string.IsNullOrWhiteSpace(reason)) throw new AuspexException($"retiring {name} needs its reason, which is kept with it: --reason \"...\"");
        var leaning = Leaning(axes, configuration, marks);
        if (leaning.Count > 0 && !anyway && !marks.ContainsKey(name))
            throw new AuspexException($"{name} is entangled: the report compares {string.Join(" and ", leaning.Select(l => $"{l.Name} (on {l.Axis})"))} with it and with nothing else still running, "
                + "since it has the live value of that axis and every other axis is the same. Retired, it gets no new tries while they go on getting theirs, "
                + $"so their new tries are compared with its old ones. Retire {(leaning.Count == 1 ? "that one" : "those")} too, or say --anyway to retire {name} regardless");
        var before = marks.GetValueOrDefault(name);
        marks[name] = new RetiredMark(reason.Trim(), before?.Since ?? DateTime.UtcNow.ToString("yyyy-MM-dd"));
        Retired.Save(exam, marks);
        return before is null
            ? (Answer("retired"), [$"{file}: {name} is retired. Its tries, predictions and comparisons stay; `run` makes no new tries of it. `auspex retire {exam.Id} {name} --bring-back` undoes this"])
            : (Answer("reason_replaced", before), [$"{file}: {name} was already retired, since {before.Since}; its reason is replaced"]);
    }

    /// <summary>
    /// The named configurations, not retired, that the report compares with this one and with no other (`Configurations.Of`):
    /// each is compared, along every axis where it holds a value other than the live one, with the configuration that is
    /// the same but for the live value there, and of those still running this is the only one. Each with the axis it is
    /// compared along. Predictions are not among them: a prediction reads the tries its configurations have, retired or not.
    /// </summary>
    static List<(string Name, string Axis)> Leaning(Axes axes, Configuration configuration, Dictionary<string, RetiredMark> marks)
    {
        var running = axes.Named.Where(c => c.Key != configuration.Key && !marks.ContainsKey(c.Name!)).ToList();
        var leaning = new List<(string, string)>();
        foreach (var c in running)
        {
            var partners = axes.Def.Where(a => a.Value.Live is { } live && c[a.Key] != live)
                .Select(a => (Axis: a.Key, With: axes.Named.FirstOrDefault(o => o.Key != c.Key && axes.Def.Keys.All(k => o[k] == (k == a.Key ? a.Value.Live : c[k])))))
                .Where(p => p.With is not null && (p.With.Key == configuration.Key || !marks.ContainsKey(p.With.Name!))).ToList();
            if (partners.Count > 0 && partners.All(p => p.With!.Key == configuration.Key)) leaning.Add((c.Name!, partners[0].Axis));
        }
        return leaning.OrderBy(l => l.Item1, StringComparer.Ordinal).ToList();
    }

    public static int Grade(string root, string examId, List<string>? judgeRemaps = null, bool rejudge = false, string? configFile = null)
    {
        var exam = LoadExam(root, examId);
        var keys = Narrowed(exam);
        var problems = new List<Problem>();
        var config = Exam.LoadConfig(root, problems, configFile);
        if (problems.Count > 0) throw new AuspexException(string.Join("\n", problems));
        if (Parts.Adopt(root, exam) is { } adopted) Console.WriteLine(adopted);
        var selection = Bank.Select(root, exam, keys);
        var judges = exam.Judged || judgeRemaps is { Count: > 0 } ? JudgeClient.From(config, judgeRemaps, rejudge, Console.WriteLine) : null;
        var before = Auspex.Grade.Before(root, selection.Read);
        // What the judges will be asked, said before any is: a regrade's cost is the verdicts not already on file.
        if (judges is { Comparing: false } && Auspex.Grade.Cost(root, exam, selection.Read, judges) is { Count: > 0 } cost)
        {
            Console.WriteLine("judged checks, before any is asked:");
            foreach (var line in cost) Console.WriteLine(line);
        }
        var grades = Auspex.Grade.Attempts(root, exam, selection.Read, Console.Out, judges);
        var graded = grades.Count(g => g.Checks is not null);
        var invalid = grades.Count(g => g.Invalid is not null);
        var undecided = grades.Where(g => g.Checks is not null && g.Invalid is null && g.Pass is null).ToList();
        var outdated = undecided.Count(g => Auspex.Grade.Outdated(g.Checks!, exam.CorrectnessFor(exam.StageOf(g.Stage))) is not null);
        var untouched = keys is null ? 0 : Bank.Select(root, exam).Read.Count - grades.Count;
        Console.WriteLine($"graded {graded} of {grades.Count} stages{(grades.Count(g => g.Status == AttemptStatus.Skipped) is > 0 and var skipped ? $" ({skipped} not reached)" : "")}; {grades.Count(g => g.Pass == true && g.Invalid is null)} pass{(invalid > 0 ? $", {invalid} invalid" : "")}{(undecided.Count > outdated ? $", {undecided.Count - outdated} undecided" : "")}{(outdated > 0 ? $", {outdated} outdated" : "")}{(untouched > 0 ? $"; {untouched} outside --value/--configuration left as they were" : "")}");
        foreach (var line in Auspex.Grade.ByCheck(grades, before)) Console.WriteLine(line);
        if (Auspex.Grade.OutdatedSummary(exam.Id, grades) is { } summary) Console.WriteLine(summary);
        foreach (var move in Standard.Moves(root, exam, selection.Current)) Console.WriteLine($"  the standard moved: {move.Sentence}");
        foreach (var spread in Starts.Spread(root, exam, selection.Current.Where(a => a.Counts))) Console.WriteLine($"  {spread.Sentence}");
        if (PracticeSaid(exam, selection.Practice) is { } practised) Console.WriteLine($"  {practised}, graded with the rest and in no number");
        if (untouched == 0 && Configurations.NotGraded(root, exam, Bank.Select(root, exam).Current) is { Count: > 0 } left)
            Console.WriteLine($"  {left.Count} {(left.Count == 1 ? "try" : "tries")} not yet graded under the checks as they are now");
        else if (untouched > 0 && Configurations.NotGraded(root, exam, Bank.Select(root, exam).Current) is { Count: > 0 } rest)
            Console.WriteLine($"  {rest.Count} {(rest.Count == 1 ? "try" : "tries")} elsewhere not yet graded under the checks as they are now: in no number until graded");
        foreach (var line in Bank.Describe(selection.Stale, "not graded")) Console.WriteLine(line);
        if (Bank.DescribeOrphaned(selection.Orphaned) is { } orphaned) Console.WriteLine(orphaned);
        var (frictionRead, behind) = Auspex.Friction.Rules(root, exam, selection.Read);
        if (frictionRead > 0) Console.WriteLine($"  friction: the rules read {frictionRead} stage{(frictionRead == 1 ? "" : "s")} (no model)");
        if (behind.Count > 0)
            Console.WriteLine($"  friction: {behind.Count} stage{(behind.Count == 1 ? "" : "s")} read by a reader under earlier rules or another surface, left as {(behind.Count == 1 ? "it was" : "they were")}; `auspex friction {exam.Id} --reader <judge>` reads {(behind.Count == 1 ? "it" : "them")} again");
        foreach (var (judge, reasons) in judges?.Errors ?? [])
        {
            var top = reasons.GroupBy(r => r).OrderByDescending(g => g.Count()).First();
            Console.WriteLine($"  {judge}: {reasons.Count} check{(reasons.Count == 1 ? "" : "s")} errored; most often ({top.Count()}): {top.Key}");
        }
        return 0;
    }

    /// <summary>The friction rules over every current, completed stage that has a trajectory, into friction.json beside it. No model and no key.</summary>
    /// <param name="reader">A chat judge of the machine's config to read each stage as well; a hosted model, so it costs what the model costs.</param>
    public static int Friction(string root, string examId, string? reader = null, bool again = false, string? configFile = null)
    {
        var exam = LoadExam(root, examId);
        var keys = Narrowed(exam);
        JudgeClient? judges = null;
        if (reader is not null)
        {
            var problems = new List<Problem>();
            var config = Exam.LoadConfig(root, problems, configFile);
            if (problems.Count > 0) throw new AuspexException(string.Join("\n", problems));
            if (config.Judges?.GetValueOrDefault(reader) is not { } def) throw new AuspexException($"--reader {reader}: no judge '{reader}' in {config.Source} ({string.Join(", ", (config.Judges ?? []).Keys)})");
            if (def.Kind != JudgeDef.Chat) throw new AuspexException($"--reader {reader}: '{reader}' is {def.Kind}; a reader is a chat judge");
            judges = new JudgeClient { Defs = config.Judges, Rejudge = again, Note = Console.WriteLine };
        }
        else if (again) throw new AuspexException("--rejudge goes with --reader");
        var selection = Bank.Select(root, exam, keys);
        if (exam.Def.Surface is null) Console.WriteLine($"  note: exam '{exam.Id}' declares no surface; only help, environment and tool-error points can be found");
        var attempts = Auspex.Friction.Attempts(root, exam, selection.Read, Console.Out, judges, reader);
        var read = attempts.Where(c => c.Points is not null).ToList();
        var skipped = attempts.Where(c => c.Skipped is not null).GroupBy(c => c.Skipped!).Select(g => $"{g.Count()} {g.Key}").ToList();
        Console.WriteLine($"friction: {read.Count} of {attempts.Count} stages read, {read.Sum(c => c.Points)} points{(skipped.Count > 0 ? $"; skipped {string.Join(", ", skipped)}" : "")}");
        foreach (var line in Bank.Describe(selection.Stale, "not read")) Console.WriteLine(line);
        if (Bank.DescribeOrphaned(selection.Orphaned) is { } orphaned) Console.WriteLine(orphaned);
        if (reader is not null)
        {
            var readings = read.Select(c => c.Reading!).ToList();
            var asked = readings.Where(r => r.Asked).ToList();
            Console.WriteLine($"reader {reader}: {asked.Count(r => r.Problem is null)} asked, {readings.Count(r => !r.Asked)} reused, {readings.Count(r => r.Problem is not null)} without an answer; "
                + $"{readings.Sum(r => r.Kept)} of {readings.Sum(r => r.Labelled)} labelled calls kept; {asked.Sum(r => r.InputTokens ?? 0):N0} tokens in, {asked.Sum(r => r.OutputTokens ?? 0):N0} out");
            foreach (var c in read.Where(c => c.Reading!.Dropped.Count > 0))
                foreach (var drop in c.Reading!.Dropped) Console.WriteLine($"  dropped {Scenarios.FileName(c.Configuration)}/{c.TryNumber}/{c.Stage} {drop}");
        }
        return 0;
    }

    static Exam LoadExam(string root, string examId)
    {
        var problems = new List<Problem>();
        var exam = Exam.Load(root, examId, problems)
            ?? throw new AuspexException($"exam '{examId}' does not load:\n" + string.Join("\n", problems));
        return exam;
    }

    /// <summary>--value axis=value (repeatable) and --configuration name, set by the command line: which configurations a verb reads.</summary>
    public static List<string>? ValueFilters;
    public static string? ConfigurationName;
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

    /// <summary>Whether a configuration is one --scenario leaves in.</summary>
    static bool InScenario(Exam exam, Configuration c, string? name) => ScenarioGiven(exam, name) is not { } scenario || c[Scenarios.Axis] == scenario;

    /// <summary>
    /// The configurations `run` makes, by key (plans/axes-build.md, 3a): the ones the exam names;
    /// with --configuration, the one of that name; with --value, those values with every other axis held (`Axes.HeldAt`),
    /// which is a value alone. Never the cross product.
    /// </summary>
    internal static (Exam Exam, List<string> Keys) ForRun(string root, Exam exam, Dictionary<string, JudgeDef>? judges, List<string>? values, string? name, string? scenario = null)
    {
        var asked = Asked(exam, values, name, scenario);
        // A retired configuration gets no new tries: left out of a plain run, and refused when asked for by name or by its values.
        var retired = Retired.Load(exam);
        string? RetiredName(string key) => exam.Axes!.Of(key)?.Name is { } n && retired.ContainsKey(n) ? n : null;
        if (values is not null || name is not null)
        {
            if (asked.Select(RetiredName).FirstOrDefault(r => r is not null) is { } n)
                throw new AuspexException($"{n} is retired ({retired[n].Since}: {retired[n].Reason}), so no new tries are made of it; `auspex retire {exam.Id} {n} --bring-back` first");
        }
        else
        {
            asked = asked.Where(k => RetiredName(k) is null).ToList();
            if (asked.Count == 0) throw new AuspexException($"every configuration exam '{exam.Id}' names is retired, so there is nothing to run; `auspex retire {exam.Id}` lists them");
        }
        // One asked for by its values may be one the exam does not carry yet: load again, carrying it, so it is validated as the others were.
        if (asked.Any(k => exam.Axes!.Configurations.All(c => c.Key != k)))
        {
            var problems = new List<Problem>();
            exam = Exam.Load(root, exam.Id, problems, judges, asked) ?? throw new AuspexException(string.Join("\n", problems));
            if (asked.FirstOrDefault(k => exam.Axes!.Configurations.All(c => c.Key != k)) is { } none)
                throw new AuspexException($"{exam.Axes!.Of(none)!.Label}: no stage applies in it, so there is nothing to run");
        }
        return (exam, asked);
    }

    static List<string> Asked(Exam exam, List<string>? values, string? name, string? scenario)
    {
        var axes = exam.Axes!;
        if (values is not null && name is not null)
            throw new AuspexException("--value and --configuration: one or the other. --configuration is one the exam names; --value is those values with every other axis at its live value, or its first when none is live");
        // A configuration is run in every scenario, unless --scenario names one.
        if (name is not null) return NamedConfigurations(exam, name).Where(c => InScenario(exam, c, scenario)).Select(c => c.Key).ToList();
        if (values is not null)
        {
            var given = ValuesGiven(exam, values);
            var places = exam.Scenarios.Count == 0 ? [null] : exam.Scenarios.Select(s => (string?)s.Id).Where(s => ScenarioGiven(exam, scenario) is not { } only || s == only).ToList();
            var alone = places.Select(s => axes.Alone(s is null ? given : new Dictionary<string, string>(given) { [Scenarios.Axis] = s })!).ToList();
            if (alone.FirstOrDefault(c => c.Excluded) is { } excluded) throw new AuspexException($"{excluded.Label} is excluded by exclude in exam.json: it cannot be made");
            return alone.Select(c => c.Key).ToList();
        }
        var named = axes.Named.Where(c => InScenario(exam, c, scenario)).Select(c => c.Key).ToList();
        if (named.Count == 0)
            throw new AuspexException($"exam '{exam.Id}' names no configuration, and `run` makes only what is named: name one under \"configurations\" in exam.json (one value per axis), "
                + "or say --value axis=value for that value with every other axis at its live value, or its first when none is live");
        return named;
    }

    /// <summary>--value axis=value, each checked against the exam's axes.</summary>
    static Dictionary<string, string> ValuesGiven(Exam exam, List<string>? values)
    {
        var axes = exam.Axes!;
        var given = new Dictionary<string, string>();
        foreach (var filter in values ?? [])
        {
            var (axis, value) = filter.Split('=', 2) is [var a, var v] ? (a, v) : throw new AuspexException($"--value {filter}: expects axis=value");
            if (axis == Scenarios.Axis) throw new AuspexException($"--value {filter}: a scenario is no axis; say --scenario {value}");
            if (!axes.Def.TryGetValue(axis, out var def)) throw new AuspexException($"--value {filter}: '{axis}' is not an axis of exam '{exam.Id}' ({string.Join(", ", axes.Def.Keys.Where(k => k != Scenarios.Axis))})");
            if (!def.Values!.ContainsKey(value)) throw new AuspexException($"--value {filter}: '{value}' is not a value of axis '{axis}' ({string.Join(", ", def.Values.Keys)})");
            given[axis] = value;
        }
        return given;
    }

    /// <summary>The configuration of that name, as it is in each scenario.</summary>
    static List<Configuration> NamedConfigurations(Exam exam, string name) => exam.Axes!.Named.Where(c => c.Name == name).ToList() is { Count: > 0 } found ? found
        : throw new AuspexException($"--configuration {name}: exam '{exam.Id}' names no such configuration ({string.Join(", ", exam.Axes.Named.Select(c => c.Name!).Distinct().DefaultIfEmpty("none"))})");



    /// <summary>
    /// What --value and --configuration narrow a verb that reads the bank to, as the keys of the configurations the
    /// exam carries, the named and the made. Null when nothing narrows.
    /// </summary>
    static List<string>? Narrowed(Exam exam)
    {
        if (ValueFilters is null && ConfigurationName is null && ScenarioGiven(exam, ScenarioName) is null) return null;
        var wanted = ValuesGiven(exam, ValueFilters);
        var named = ConfigurationName is null ? null : NamedConfigurations(exam, ConfigurationName).Select(c => c.Key).ToHashSet();
        var keys = exam.Axes.Configurations.Where(c => c.Has(wanted) && InScenario(exam, c, ScenarioName) && (named is null || named.Contains(c.Key))).Select(c => c.Key).ToList();
        if (keys.Count == 0) throw new AuspexException("no configuration the exam names or has tries of holds those values");
        return keys;
    }

    /// <summary>
    /// An exam's axes and the configurations it carries: each axis with its values, the live one marked, then a row per configuration the exam names or has tries of. Never the cross product (plans/axes-build.md, 3a).
    /// </summary>
    static void ListAxes(string root, Exam exam)
    {
        var axes = exam.Axes!;
        var bank = Bank.Of(root, exam);
        // Tries made: a configuration's current stages that count, over the stages a try of it has.
        int Made(Configuration c) => bank.Count(a => a.Configuration == c.Key && a.Counts && Bank.Stale(exam, a) is null) / Math.Max(1, exam.StagesOf(c.Key).Count);
        var own = axes.Def.Where(a => a.Key != Scenarios.Axis).ToList();
        if (exam.Scenarios.Count > 0)
        {
            Console.WriteLine("  scenarios:");
            var id = exam.Scenarios.Max(s => s.Id.Length);
            foreach (var s in exam.Scenarios)
                Console.WriteLine($"    {s.Id.PadRight(id)}  {(s.Fixture is null ? "" : $"in {s.Fixture}; ")}{string.Join(", ", s.Stages)}{(s.About is null ? "" : $"  {s.About}")}");
        }
        var name = own.Max(k => k.Key.Length);
        var values = own.ToDictionary(a => a.Key, a => string.Join(", ", a.Value.Values!.Keys.Select(v =>
            v == a.Value.Live ? v + " (live)" : v)));
        var wide = values.Values.Max(v => v.Length);
        Console.WriteLine("  axes:");
        foreach (var (axis, def) in own)
            Console.WriteLine($"    {axis.PadRight(name)}  {values[axis].PadRight(wide)}  {def.About}".TrimEnd());
        var named = axes.Named.Select(c => Scenarios.Split(c.Key).Configuration).Distinct().Count();
        var others = axes.Configurations.Select(c => Scenarios.Split(c.Key).Configuration).Distinct().Count() - named;
        Console.WriteLine($"  {Count(named, "configuration")} named{(others > 0 ? $", {others} more with tries" : "")}; {TryCount(exam.Tries)} wanted of each{(exam.Scenarios.Count > 0 ? $" in each of {exam.Scenarios.Count} scenarios" : "")}"
            + (own.All(a => a.Value.Live is null) ? "; no axis has a live value, so no configuration is live and nothing is compared" : ""));
        bool Live(Configuration c) => axes.IsLive(c);
        var retired = Retired.Load(exam);
        if (axes.Configurations.Count == 0)
            Console.WriteLine($"  `auspex run {exam.Id}` makes what is named: name one under \"configurations\" in exam.json, or say --value axis=value for that value with the rest at their live or first value");
        else
        {
            var width = Math.Max("configuration".Length, axes.Configurations.Max(c => c.Label.Length));
            Console.WriteLine($"  {"configuration".PadRight(width)}  stages  attempts  wanted");
            foreach (var c in axes.Configurations)
            {
                var notes = string.Join(", ", new[] { c.Name ?? "not named", Live(c) ? "live" : null, c.Name is not null && retired.ContainsKey(c.Name) ? "retired" : null }.OfType<string>());
                Console.WriteLine($"  {c.Label.PadRight(width)}  {exam.Stages.Count(s => axes.Applies(s, c)),-6}  {Made(c),-8}  {exam.Tries,-6}  {notes}".TrimEnd());
            }
        }
        foreach (var excluded in axes.Excludes)
            Console.WriteLine($"  excluded: {string.Join(" × ", excluded.Select(v => $"{v.Key}={v.Value}"))}");
        var predictionProblems = new List<Problem>();
        foreach (var c in Predictions.Load(root, exam, predictionProblems))
            Console.WriteLine($"  prediction {c.Name}: {c.Configuration.Name} against {c.Against.Said}, {Count(c.Def.Changes!.Count, "change")} expected, written {c.Def.Written}");
        foreach (var problem in predictionProblems) Console.WriteLine($"  {problem}");
        // Where what each value does alone does not say what a configuration does (plans/axes-build.md, 3b): measured by `build`.
        var standing = Combinations.Load(exam).Stand(exam);
        foreach (var c in axes.Configurations.Where(c => standing.GetValueOrDefault(c.Key).State == Combinations.More))
            Console.WriteLine($"  more than its values put together: {c.Said} ({Count(standing[c.Key].Paths.Count, "path")}); some script reads more than one axis");
        foreach (var c in axes.Configurations.Where(c => standing.GetValueOrDefault(c.Key).State == Combinations.Unclear))
            Console.WriteLine($"  cannot be told from its values alone: {c.Said}; several of them change the same lines");
        var unchecked_ = axes.Configurations.Where(c => standing.GetValueOrDefault(c.Key).State == Combinations.NotChecked).Select(c => c.Said).ToList();
        if (unchecked_.Count > 0) Console.WriteLine($"  not checked against its values alone: {string.Join("; ", unchecked_)}  (`auspex build {exam.Id}`)");
        foreach (var u in Uncommitted.Of(exam, bank.Where(a => a.Counts && Bank.Stale(exam, a) is null))) Console.WriteLine($"  {u.Sentence}");
        foreach (var o in OtherRunner.Of(exam, bank.Where(a => a.Counts && Bank.Stale(exam, a) is null))) Console.WriteLine($"  {o.Sentence}");
        foreach (var u in Starts.Spread(root, exam, bank.Where(a => a.Counts && Bank.Stale(exam, a) is null))) Console.WriteLine($"  {u.Sentence}");
        if (PracticeSaid(exam, Bank.Practice(root, exam), ids: true) is { } practised) Console.WriteLine($"  {practised}: made to be read, graded, and never counted");
        // Counted in tries, one line for each thing that moved, since a try is matched whole.
        foreach (var why in bank.Select(a => (a.Try, Why: Bank.Stale(exam, a), Lacks: Bank.Lacks(exam, a) is not null)).Where(x => x.Why is not null).Distinct().GroupBy(x => (x.Why, x.Lacks)))
            Console.WriteLine($"  {TryCount(why.Count())} no longer {(why.Count() == 1 ? "matches" : "match")}, not counted: {why.Key.Why}{(why.Key.Lacks ? $"  (nothing else moved; `auspex run {exam.Id} --start-over` makes whole tries in their place)" : "")}");
        if (Stop.Of(root, exam, axes.Named.Where(c => !retired.ContainsKey(c.Name!)).Select(c => c.Key).ToList()) is not null)
            Console.WriteLine($"  `auspex run {exam.Id}` will stop and ask which it is: a configuration it names has tries, and none that matches what the exam is now");
        foreach (var k in Kept.Of(exam, bank.Where(a => a.Counts && Bank.Stale(exam, a) is null))) Console.WriteLine($"  {k.Sentence}");
        foreach (var k in Kept.Idle(exam)) Console.WriteLine($"  {Layout.KeptFile}: an entry no longer applies, since the exam has moved on: {Kept.Said(k)}");
        if (Bank.DescribeOrphaned(Bank.Select(root, exam).Orphaned) is { } orphaned) Console.WriteLine(orphaned);
        // A try from before parts were recorded is given its record by the next run or grade; list writes nothing.
        if (Parts.Waiting(bank.Where(a => a.Met?.Adopted is not null && !File.Exists(Path.Combine(Layout.Try(root, exam.Id, a.Try), Layout.MetFile))).DistinctBy(a => a.Try).Select(a => a.Met!).ToList(),
            $"is waiting for a record, which the next `auspex run {exam.Id}` or `auspex grade {exam.Id}` gives", $"are waiting for a record, which the next `auspex run {exam.Id}` or `auspex grade {exam.Id}` gives") is { } waiting)
            Console.WriteLine($"  {waiting}");
    }

    static string Count(int n, string one) => $"{n} {one}{(n == 1 ? "" : "s")}";
    static string TryCount(int n) => $"{n} {(n == 1 ? "try" : "tries")}";

    /// <summary>The setup wizard at a terminal; with <c>--check</c>, what is set up, as plain lines an agent reads.</summary>
    public static int Setup(string root, bool check, bool probe) =>
        check ? SetupCheck.RunAsync(root, probe, Console.Out).GetAwaiter().GetResult()
        : probe ? throw new AuspexException("--probe goes with --check")
        : SetupWizard.RunAsync(root).GetAwaiter().GetResult();

    /// <summary>
    /// The exploration report over the exam's current tries, within --value and --configuration: stats.json (the
    /// configurations and each value against its axis's live one, configurations/1, stamped with what it was built from),
    /// results.jsonl a row per stage, friction.json what recurs across a configuration's tries, and summary.md, under
    /// reports/&lt;exam&gt;/explore/. An earlier report there is moved aside, not overwritten.
    /// </summary>
    public static int Report(string root, string examId)
    {
        var exam = LoadExam(root, examId);
        var keys = Narrowed(exam);
        var selection = Bank.Select(root, exam, keys);
        if (selection.Current.Count == 0)
            throw new AuspexException($"exam '{exam.Id}' has no current tries{(keys is null ? "" : " within --value and --configuration")} to report; `auspex run {exam.Id}` makes them"
                + (PracticeSaid(exam, selection.Practice) is { } practised ? $". It has {practised}, which a report never reads" : ""));
        var rows = Results.Collect(root, exam, selection.Current);
        var narrowed = string.Join(" ", (ValueFilters ?? []).Select(v => $"--value {v}").Append(ConfigurationName is null ? null : $"--configuration {ConfigurationName}").OfType<string>());
        var built = Stamp.Of(exam, selection, narrowed.Length > 0 ? narrowed : null, DateTime.UtcNow);

        var (stats, friction) = Configurations.Compute(root, exam, selection.Current, Bank.Of(root, exam), rows, built, PredictionsOf(root, exam));
        var outDir = Layout.ReportExplore(root, exam.Id);
        KeepEarlier(outDir);
        Directory.CreateDirectory(outDir);
        Results.Write(Path.Combine(outDir, Layout.ResultsFile), rows);
        File.WriteAllText(Path.Combine(outDir, Layout.StatsFile), Scenarios.Json(stats, Exam.JsonOptions) + "\n");
        File.WriteAllText(Path.Combine(outDir, Layout.FrictionFile), Scenarios.Json(friction, Exam.JsonOptions) + "\n");
        File.WriteAllText(Path.Combine(outDir, Layout.SummaryFile), Configurations.Markdown(stats, friction));
        Console.WriteLine($"{Path.GetRelativePath(root, Path.Combine(outDir, Layout.SummaryFile))}");
        var notRun = stats.Configurations.Where(c => c.State == "not_run").ToList();
        var notGraded = stats.Configurations.Sum(c => c.NotGraded);
        Console.WriteLine($"  {stats.Configurations.Count(c => c.State is "made" or "partial")} of {stats.Configurations.Count} configurations have graded tries{(notRun.Count > 0 ? $"; not run: {string.Join(", ", notRun.Select(c => c.Label))}" : "")}"
            + (notGraded > 0 ? $"; {notGraded} {(notGraded == 1 ? "try is" : "tries are")} not yet graded under the checks as they are now and in no number: `auspex grade {exam.Id}`" : ""));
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
