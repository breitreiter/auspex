using System.Text.Json.Nodes;

namespace Auspex;

/// <summary>
/// One stage of one try in an exam's bank: the configuration by its key, the stage, the try's number among the
/// configuration's, its status, the configuration and stage hashes it was made under, and the log entry of the run that
/// made it, which says how nb and Harbor were resolved for it. Met is the try's record of parts, which it is matched by:
/// its met.json, else its log entry's for the configuration (a try the run never began), else one given to a try made
/// before parts were recorded has none, and is stale.
/// </summary>
record BankAttempt(LogEntry Entry, string Configuration, string Stage, int TryNumber, string Status, string ConfigurationHash, string StageHash, Met? Met = null, string? Start = null, string? Endpoint = null)
{
    public string Label => $"{Scenarios.FileName(Configuration)}/{TryNumber}/{Stage}";
    /// <summary>The id the try is kept under.</summary>
    public string Try => Entry.IdOf(Configuration, TryNumber)!;
    public string Dir(string root) => Layout.Attempt(root, Entry.Exam, Stage, Entry.Stages!, Try);
    /// <summary>Never finished: pending, running when the run stopped, or failed for a reason of the machine's. A completed stage is a result, whatever its exit reason.</summary>
    public bool Unfinished => Status is AttemptStatus.Pending or AttemptStatus.Running or AttemptStatus.Failed;
    /// <summary>
    /// A stage of a lost try: some stage of it did not run (plans/bank.md, "How a stage ends"), so none of it counts, the
    /// stages that did finish included. It stays on disk; nothing reads it as a result and nothing takes it up again.
    /// </summary>
    public bool Lost { get; init; }
    /// <summary>
    /// Whether it fills what the exam wants: its try is whole, every stage completed, or skipped because a chained try
    /// broke before it, which is a result too.
    /// </summary>
    public bool Counts => !Lost;
    /// <summary>A try made by `run --practice`: made to be read, never counted, never stale, filling no gap (slice 2).</summary>
    public bool Practice => Entry.Practice == true || Entry.Look == true;   // `look` is what the mark was called until 2026-12-06
    /// <summary>
    /// An attempt of a stage the exam no longer asks in this configuration (taken out, or its `when` narrowed away), in a
    /// try that is otherwise current: on disk, read by nothing, and current again if the stage comes back as it was (slice 3).
    /// </summary>
    public bool Orphaned { get; init; }
}

/// <summary>withdrawn.json (withdrawn/1): why a try was taken out of the bank, in its author's words, and since when.</summary>
record WithdrawnMark(string Schema, string Reason, string Since)
{
    public const string SchemaName = "withdrawn/1";
}

/// <summary>A try taken out of the bank: one of its stages, which names it, and the mark left in its place.</summary>
record WithdrawnTry(BankAttempt Of, WithdrawnMark? Mark);

/// <summary>An attempt left out because a part of what its try met has moved: which, and how. Try is the try's id, by which lines count tries.</summary>
/// <summary>
/// Lacks is the stages its try has no attempt of as they are now, when that is all that moved: what a later back-fill
/// would find its tries by. Null when anything else moved too.
/// </summary>
record StaleAttempt(string Attempt, string Why, string? Try = null, List<string>? Lacks = null);

/// <summary>
/// What a verb reads: the current stages of the tries within the configurations asked for, and the stale ones it leaves
/// out. Practice is the stages of tries made by `run --practice` that were not lost: in neither, and read only by the verbs
/// that grade.
/// </summary>
record BankSelection(List<BankAttempt> Current, List<StaleAttempt> Stale, List<BankAttempt> Practice, List<BankAttempt>? Orphans = null)
{
    /// <summary>The orphaned attempts of current tries: handed to nothing that grades or counts.</summary>
    public List<BankAttempt> Orphaned => Orphans ?? [];
    /// <summary>What `grade` reads: the current stages and the practice tries.</summary>
    public List<BankAttempt> Read => [.. Current, .. Practice];
}

/// <summary>
/// An exam's bank is every try of it under bank/&lt;exam&gt;/, whenever it was made. A try is current when every part of
/// its record (met.json, <see cref="Parts"/>) is today's, and stale otherwise; only current tries count, and
/// only whole ones fill what the exam wants. A stale try stays where it is and is left out.
/// </summary>
static class Bank
{
    /// <summary>The log entries of an exam's runs, oldest first (an entry's id starts with its time). Not those of the earlier shape, whose attempts nothing reads (<see cref="Earlier"/>).</summary>
    public static List<LogEntry> Entries(string root, string examId) => AllEntries(root, examId).Where(e => !e.Earlier).ToList();

    /// <summary>
    /// How many attempts the exam's runs made that this auspex does not read: under tasks and variants, or before a log
    /// entry named its configurations and stages (2026-11-28). They stay in the
    /// bank where they were made (bank/&lt;exam&gt;/&lt;variant&gt;/…) and are read by nothing: what was under test and
    /// what it met are named and hashed another way now, so they are no configuration's tries.
    /// </summary>
    public static int Earlier(string root, string examId) => AllEntries(root, examId).Where(e => e.Earlier).Sum(e => e.Attempts.Count);

    static List<LogEntry> AllEntries(string root, string examId)
    {
        var logDir = Path.Combine(root, Layout.LogDir);
        if (!Directory.Exists(logDir)) return [];
        var entries = new List<LogEntry>();
        foreach (var dir in Directory.GetDirectories(logDir).Order(StringComparer.Ordinal))
        {
            var file = Path.Combine(dir, Layout.LogEntryFile);
            if (!File.Exists(file) || JsonNode.Parse(File.ReadAllText(file))?["exam"]?.GetValue<string>() != examId) continue;
            entries.Add(Runner.LoadEntry(root, Path.GetFileName(dir)));
        }
        return entries;
    }

    /// <summary>The keys of the configurations every run of the exam made tries of. Read from the log entries as written, since the exam is not loaded yet; a name that is no key (an entry of the earlier shape) is left out by whoever reads these.</summary>
    public static List<string> Keys(string root, string examId)
    {
        var logDir = Path.Combine(root, Layout.LogDir);
        if (!Directory.Exists(logDir)) return [];
        var keys = new List<string>();
        Func<string, string?, string>? read = null;
        foreach (var dir in Directory.GetDirectories(logDir).Order(StringComparer.Ordinal))
        {
            var file = Path.Combine(dir, Layout.LogEntryFile);
            if (!File.Exists(file)) continue;
            JsonNode? entry;
            try { entry = JsonNode.Parse(File.ReadAllText(file)); }
            catch (System.Text.Json.JsonException) { continue; }
            if (entry?["exam"]?.GetValue<string>() != examId) continue;
            read ??= Scenarios.Reader(root, examId);
            foreach (var assistant in entry["configurations"] as JsonArray ?? [])
                if (assistant?["id"]?.GetValue<string>() is { } id && read(id, assistant["scenario"]?.GetValue<string>()) is var key && !keys.Contains(key)) keys.Add(key);
        }
        return keys;
    }

    /// <summary>Every stage of every try each run of the exam set out to make. One never started has no manifest, and was to be made under the hashes its log entry recorded.</summary>
    public static List<BankAttempt> Of(string root, Exam exam) => All(root, exam).Where(a => !a.Practice && !a.Orphaned).ToList();

    /// <summary>Every stage of every try the exam's runs set out to make, practice tries and orphaned attempts included, each marked lost when its try was.</summary>
    public static List<BankAttempt> All(string root, Exam exam)
    {
        var all = Read(root, exam).Where(a => !IsWithdrawn(root, a)).ToList();
        var lost = all.Where(a => a.Unfinished).Select(a => (a.Configuration, a.TryNumber)).ToHashSet();
        return all.Select(a => (lost.Contains((a.Configuration, a.TryNumber)) ? a with { Lost = true } : a) with { Orphaned = IsOrphaned(exam, a) }).ToList();
    }

    /// <summary>
    /// The tries taken out of the bank: each one's directory holds only withdrawn.json, the rest of it moved elsewhere by
    /// hand (an agent printed a secret, say). Its log entry still names it, so without the mark the bank would read it as lost.
    /// Read by nothing that counts; `run` numbers after them, so a number names one try even if one is brought back.
    /// </summary>
    public static List<WithdrawnTry> Withdrawn(string root, Exam exam) =>
        Read(root, exam).Where(a => IsWithdrawn(root, a)).GroupBy(a => a.Try).Select(g => new WithdrawnTry(g.First(),
            Runner.ReadJson<WithdrawnMark>(Path.Combine(Layout.Try(root, exam.Id, g.Key), Layout.WithdrawnFile)))).ToList();

    static bool IsWithdrawn(string root, BankAttempt a) => File.Exists(Path.Combine(Layout.Try(root, a.Entry.Exam, a.Try), Layout.WithdrawnFile));

    /// <summary>Its try's record matches today's, and today's has no such stage as the one this attempt is of.</summary>
    static bool IsOrphaned(Exam exam, BankAttempt a)
    {
        // A practice try is never stale, so it is held to less: its attempt is orphaned when no stage of that id applies now,
        // which is every stage once its configuration is no longer declared (issue 24: `grade` looked that configuration up and crashed).
        if (a.Practice) return !exam.Assistants.Any(v => v.Id == a.Configuration) || !exam.StagesOf(a.Configuration).Any(s => s.Id == a.Stage);
        if (a.Met is null || Stale(exam, a) is not null) return false;
        // A current try has every stage as it is now, or as it was kept: what is left over is of a stage no longer asked.
        return !exam.MetOf(a.Configuration).Stages.Any(s => s.Id == a.Stage);
    }

    /// <summary>The stages a stale try lacks, when that is all that moved; null otherwise.</summary>
    public static List<string>? Lacks(Exam exam, BankAttempt a) =>
        a.Met is not null && exam.Assistants.Any(v => v.Id == a.Configuration) && exam.MetOf(a.Configuration) is var now && Parts.Apart(a.Met, now)
            && Parts.Moved(a.Met, now, exam.KeptFor(a.Configuration)) is [{ Part: Parts.Stages }] ? Parts.Lacking(a.Met, now, exam.KeptFor(a.Configuration)).Select(s => s.Id).ToList() : null;

    static List<BankAttempt> Read(string root, Exam exam)
    {
        var records = new Dictionary<string, Met?>();
        return Entries(root, exam.Id).SelectMany(entry => entry.Attempts.Select(a =>
        {
            var dir = Layout.Attempt(root, exam.Id, a.Stage, entry.Stages!, a.Id!);
            var manifestFile = Path.Combine(dir, Layout.ManifestFile);
            var manifest = File.Exists(manifestFile) ? Runner.ReadManifest(manifestFile) : null;
            var seen = entry.Configurations.First(v => v.Id == a.Configuration);
            var (configurationHash, stageHash) = (manifest?.Configuration.Hash ?? seen.Hash, manifest?.Stage.Hash ?? entry.StageHashes.First(t => t.Id == a.Stage).Hash);
            if (!records.TryGetValue(a.Id!, out var met))
            {
                var file = Path.Combine(Layout.Try(root, exam.Id, a.Id!), Layout.MetFile);
                met = File.Exists(file) ? Runner.ReadJson<Met>(file) : seen.Met;
                // A try never begun has no manifest, so a record given from one of its stages that has one is the try's.
                if (manifest is not null || met is not null) records[a.Id!] = met;
            }
            return new BankAttempt(entry, a.Configuration, a.Stage, a.TryNumber, Runner.ReadStatus(dir), configurationHash, stageHash, met, manifest?.StartTree, manifest?.Endpoint);
        })).ToList()
            // A try's stages share one record: the one given from its first stage with a manifest.
            .Select(a => records.TryGetValue(a.Try, out var met) ? a with { Met = met } : a).ToList();
    }

    /// <summary>
    /// Null when the stage's try is current; otherwise what moved since it was made, part by part, each by its name. A try
    /// made before parts were recorded that did not pass is stale as it was then, and says so.
    /// </summary>
    public static string? Stale(Exam exam, BankAttempt a)
    {
        if (exam.Assistants.FirstOrDefault(v => v.Id == a.Configuration) is not { } assistant) return $"configuration {Scenarios.Said(a.Configuration)} is not declared now";
        if (a.Met is null)
            return "made before parts were recorded, so what it met cannot be held against what the exam is now";
        var moved = Parts.Moved(a.Met, exam.MetOf(a.Configuration), exam.KeptFor(a.Configuration));
        if (moved.Count == 0) return null;
        var stages = exam.StagesOf(a.Configuration);
        var fixture = stages.Count > 0 ? exam.FixtureOf(stages[0])?.Id : null;
        return string.Join("; ", moved.Select(m => m.Part == Parts.Stages ? Parts.DescribeStages(a.Met, exam.MetOf(a.Configuration), exam.KeptFor(a.Configuration)) : Parts.Describe(m, fixture)));
    }

    /// <summary>What a verb reads, narrowed to the configurations given, by key, split into current and stale.</summary>
    /// <summary>The stages of the practice tries that were not lost, within the configurations given, in the order they were made.</summary>
    public static List<BankAttempt> Practice(string root, Exam exam, IReadOnlyCollection<string>? keys = null) =>
        All(root, exam).Where(a => a.Practice && !a.Lost && !a.Orphaned && (keys is null || keys.Contains(a.Configuration))).ToList();

    public static BankSelection Select(string root, Exam exam, IReadOnlyCollection<string>? keys = null)
    {
        var all = All(root, exam).Where(a => keys is null || keys.Contains(a.Configuration)).ToList();
        var within = all.Where(a => !a.Practice && !a.Orphaned).ToList();
        // A lost try's stages are neither current nor stale: they are not results, and nothing moved.
        return new BankSelection(within.Where(a => Stale(exam, a) is null && !a.Lost).ToList(),
            within.Select(a => (a, Why: Stale(exam, a))).Where(x => x.Why is not null).Select(x => new StaleAttempt(x.a.Label, x.Why!, x.a.Try, Lacks(exam, x.a))).ToList(),
            all.Where(a => a.Practice && !a.Lost && !a.Orphaned).ToList(),
            all.Where(a => a.Orphaned && !a.Lost).ToList());
    }

    /// <summary>For each configuration and stage: the tries the exam wants less its current, whole tries in the bank.</summary>
    public static Dictionary<(string Configuration, string Stage), int> Gaps(Exam exam, List<BankAttempt> bank) =>
        (from assistant in exam.Assistants from task in exam.StagesOf(assistant.Id!) select (assistant.Id!, task.Id!)).ToDictionary(k => k, k =>
            Math.Max(0, exam.Tries - bank.Count(a => a.Configuration == k.Item1 && a.Stage == k.Item2 && a.Counts && Stale(exam, a) is null)));

    /// <summary>
    /// What a new run has to make: every gap, within the configurations given. Each new try is numbered after every try
    /// of its configuration already in the bank, stale and lost ones included, so a configuration's nth try names one
    /// try for good. In the order they are made: each configuration's tries in order, each try's stages in theirs.
    /// </summary>
    public static List<(Assistant Assistant, StageDef Stage, int TryNumber)> Missing(Exam exam, List<BankAttempt> bank, IReadOnlyCollection<string>? keys = null, bool practice = false, IEnumerable<WithdrawnTry>? withdrawn = null)
    {
        // A practice try fills no gap, and is numbered among the tries like any other, so a number names one try.
        var gaps = Gaps(exam, bank.Where(a => !a.Practice && !a.Orphaned).ToList());
        var missing = new List<(Assistant, StageDef, int)>();
        foreach (var assistant in exam.Assistants.Where(v => keys is null || keys.Contains(v.Id!)))
        {
            // Whole tries: as many as the stage with the widest gap lacks, each with every stage, numbered after every try of the configuration.
            var stages = exam.StagesOf(assistant.Id!);
            var next = bank.Select(a => (a.Configuration, a.TryNumber)).Concat((withdrawn ?? []).Select(w => (w.Of.Configuration, w.Of.TryNumber)))
                .Where(a => a.Configuration == assistant.Id).Select(a => a.TryNumber).DefaultIfEmpty(0).Max() + 1;
            var lacking = practice ? 1 : stages.Select(s => gaps[(assistant.Id!, s.Id!)]).DefaultIfEmpty(0).Max();
            for (var i = 0; i < lacking; i++)
                foreach (var stage in stages) missing.Add((assistant, stage, next + i));
        }
        return missing;
    }

    /// <summary>The stale tries as lines, grouped by what moved, each counting its tries and listing their stages.</summary>
    public static IEnumerable<string> Describe(List<StaleAttempt> stale, string leftOut)
    {
        foreach (var why in stale.GroupBy(s => s.Why))
        {
            var tries = why.Select(s => s.Try ?? s.Attempt).Distinct().Count();
            yield return $"  {tries} {(tries == 1 ? "try" : "tries")} no longer {(tries == 1 ? "matches" : "match")}, {leftOut}: {why.Key}";
            yield return $"    {string.Join(" ", why.Select(s => s.Attempt))}";
            if (why.All(s => s.Lacks is not null)) yield return "    nothing else of them moved; `auspex run --start-over` makes whole tries in their place";
        }
    }

    /// <summary>The orphaned attempts as one line, by stage, or none: what they are and what brings them back.</summary>
    public static string? DescribeOrphaned(IEnumerable<BankAttempt> orphaned)
    {
        var by = orphaned.GroupBy(a => a.Stage).Select(g => $"{g.Key} ({g.Count()})").ToList();
        var n = orphaned.Count();
        return n == 0 ? null : $"  {n} {(n == 1 ? "attempt is" : "attempts are")} orphaned, of {(by.Count == 1 ? "a stage" : "stages")} no longer asked there: {string.Join(", ", by)}. Kept, read by nothing, and current again if the stage comes back as it was";
    }

    public static string Short(string hash) => hash.StartsWith("sha256:") ? hash[7..15] : hash;
}
