using System.Globalization;
using System.Text;

namespace Auspex;

// The report of an exam (the model is plans/whole-configurations.md; built per plans/whole-configurations-build-6.md).
// Three things a person needs from it: which configurations have evidence and which do not, how each configuration made
// from another compares with it, and exactly which scenarios each comparison covered.

/// <summary>
/// One configuration's standing in one scenario. State is not_run (no counted try), not_graded (it has tries, and none
/// is graded under the checks as they are now), partial (fewer than the exam wants) or made. From, Labels, Says (what it
/// says in words, derived) and Note are the configuration's; Built is what `auspex build` measured it to change against
/// what it was made from, null when not built since either last changed. NotGraded counts its tries without a grade
/// under the current standard: they are in no number until `grade` reads them. Tries holds its tries; null when none were read.
/// </summary>
record ConfigurationRow(string Key, string Name, string? From, Dictionary<string, List<string>> Labels, string Says, string? Note, string State, int Wanted, int Made, int Lost, int Stale,
    List<string> Stages, int CorrectnessChecks, ConfigurationTries? Tries, BuiltEntry? Built = null, int NotGraded = 0, RetiredMark? Retired = null);

/// <summary>
/// One configuration against another in one scenario: one cell of a comparison. State is compared, or which side has no
/// counted try (not_run, other_not_run, neither_run). The measures are null unless compared. Held makes the verdict; of
/// the rest fewer is better (the user, 2026-11-27), and each is null when a try on either side lacks the number.
/// </summary>
record ComparedCell(string? Scenario, string Key, string OtherKey, string State, int Tries, int OtherTries, Measure? Held,
    Measure? ToolCalls = null, Measure? Tokens = null, Measure? Duration = null, StartDiffers? StartDiffers = null, string? StartNotCompared = null, List<CheckCompared>? ByCheck = null)
{
    /// <summary>Quality checks held, try against try, more being better: the second measure, which makes no verdict. Null where no quality check applies on a side.</summary>
    public Measure? Quality { get; init; }
}

/// <summary>
/// The cells of a comparison read as one, always where more than one scenario was compared, whichever way each points:
/// stratified by scenario, so a try is only ever ranked against tries made in the same one (van Elteren). Each measure
/// carries the tally of pairings over the scenarios and how they point (<see cref="Measure.Pointing"/>). Real opposite
/// effects cancel here, which the report states. Covered and Of count the scenarios compared and the scenarios there are.
/// </summary>
record Pooled(int Covered, int Of, bool CanConfirm, Measure Held, Measure? ToolCalls = null, Measure? Tokens = null, Measure? Duration = null)
{
    public Measure? Quality { get; init; }
}

/// <summary>
/// How many of a comparison's measures are confirmed differences, of those compared: in each scenario compared, five
/// of the whole try (checks held, quality checks held, tool calls, tokens, time; fewer where a try on either side lacks the
/// number) and one for each check both sides were asked. A count for a page to show; each measure says its own p, and
/// with many measures some are confirmed by chance, which is why none but checks held makes the verdict.
/// </summary>
record Differences(int Confirmed, int Of)
{
    public static Differences Count(IEnumerable<Measure?> measures) => measures.OfType<Measure>().ToList() is var read ? new(read.Count(m => m.Confirmed), read.Count) : new(0, 0);
}

/// <summary>
/// One measure a comparison confirmed, apart from correctness checks held, which the verdict is: a check by its name
/// (with its role) or a measure of the whole try (tool calls, tokens, time), the word for it (better or
/// worse; differs for an observation, which has no preferred answer), the scenarios where it was confirmed so, and
/// the scenarios compared where it was not. Read in each scenario apart; nothing is compared along them.
/// </summary>
record Finding(string Measure, string? Role, string Assessment, List<string> In, List<string> NotIn);

/// <summary>One configuration by name, over every scenario: its counted tries, how many of them passed (held every correctness check in every stage), and its stale tries. Sums of what each scenario's row says; nothing is compared across scenarios.</summary>
record ConfigurationTotal(string Name, int Tries, int Passed, int Stale);

/// <summary>One configuration against another, by name: scenario by scenario, read as one when more than one was compared, and in a sentence. Differs is what the two say differently.</summary>
record Comparison(string Configuration, string Against, List<ComparedCell> Cells, Pooled? Pooled, List<string> NotRun, string Sentence, List<string>? Cautions = null, string? Verdict = null, List<string>? Differs = null, Differences? ConfirmedDifferences = null, List<Finding>? Findings = null);

/// <summary>
/// stats.json. Configurations are the exam's, each in each scenario; Labels is each label key with its values and how many
/// configurations carry each. Comparisons are each configuration against the exam's baseline, which Baseline names (none when the exam names none). Totals is each configuration by name over every scenario, and StaleTries every stale try in the bank, those of configurations the exam no longer names included. Judges are the endpoints
/// whose verdicts the tries hold, each with the checks it graded, when any check asks a model.
/// </summary>
record ConfigurationsFile(string Schema, string Exam, bool Chained, List<Scenario> Scenarios, Dictionary<string, Dictionary<string, int>> Labels, List<StageInfo> Stages, List<ConfigurationRow> Configurations,
    List<Comparison> Comparisons, List<LostTry> Lost, string Methods, BuiltFrom? BuiltFrom, List<StandardMove>? StandardMoved = null, List<PredictionReport>? Predictions = null, List<JudgeUse>? Judges = null, List<UncommittedTries>? Uncommitted = null, List<StartedDifferently>? StartedDifferently = null, PracticeMade? Practice = null, List<KeptTries>? Kept = null, List<OtherRunnerTries>? OtherRunner = null, string? Baseline = null, List<ConfigurationTotal>? Totals = null, int StaleTries = 0,
    List<ErroredCheck>? ErroredChecks = null, List<AgentErrorTries>? AgentErrors = null);

/// <summary>The practice tries (`run --practice`) the exam has: how many tries, and of which configurations. In no number; said so that nobody wonders where they went.</summary>
record PracticeMade(int Tries, List<string> Configurations);

static class Configurations
{
    public const string Schema = "configurations/6";
    const double Alpha = 0.05;

    /// <summary>Each label key the exam's configurations carry, with its values and how many configurations carry each: a mistyped label shows here as a value of one.</summary>
    public static Dictionary<string, Dictionary<string, int>> LabelCounts(Exam exam) =>
        exam.Configurations.Wholes.Values.SelectMany(w => w.Labels.SelectMany(l => l.Value.Select(v => (l.Key, Value: v)))).GroupBy(l => l.Key).OrderBy(g => g.Key, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.GroupBy(l => l.Value).OrderBy(v => v.Key, StringComparer.Ordinal).ToDictionary(v => v.Key, v => v.Count()));

    public static ConfigurationsFile Compute(string root, Exam exam, List<BankAttempt> current, List<BankAttempt> bank, List<ResultRow> rows, BuiltFrom? built, List<Prediction>? predictions = null)
    {
        var set = exam.Configurations;
        var judges = Judge.Uses(root, exam, current);
        // Comparisons use the standard as it is now, both sides alike: a try graded only under earlier checks is not yet graded, and in no number.
        var ungraded = NotGraded(root, exam, current);
        current = current.Where(a => !ungraded.Contains((a.Configuration, a.TryNumber))).ToList();
        rows = rows.Where(r => !ungraded.Contains((r.Configuration, r.TryNumber))).ToList();
        var moves = Standard.Moves(root, exam, current);
        var uncommitted = Auspex.Uncommitted.Of(exam, current);
        var kept = Auspex.Kept.Of(exam, current);
        var otherRunner = Auspex.OtherRunner.Of(exam, current);
        var errored = Auspex.Errored.Of(root, exam, current);
        var agentErrors = AgentErrorTries.Of(rows, current);
        var starts = Starts.Read(root, exam, current);
        var tries = Tries.Compute(root, exam, current, bank, rows);
        var byKey = tries.Configurations.ToDictionary(v => v.Id);
        var standing = Auspex.Built.Stand(exam);
        var retired = Retired.Load(exam);

        var configurations = set.Units.Select(c =>
        {
            var t = byKey.GetValueOrDefault(c.Key);
            var made = t?.Tries ?? 0;
            var stages = exam.StagesOf(c.Key);
            return new ConfigurationRow(c.Key, c.Name, c.Whole.From, c.Whole.Labels, set.Says(c.Name), c.Whole.Note,
                made == 0 ? (ungraded.Any(u => u.Configuration == c.Key) ? "not_graded" : "not_run") : made < exam.Tries ? "partial" : "made", exam.Tries, made,
                bank.Where(a => a.Lost && a.Configuration == c.Key && Bank.Stale(exam, a) is null).Select(a => a.TryNumber).Distinct().Count(),
                bank.Where(a => a.Configuration == c.Key && Bank.Stale(exam, a) is not null).Select(a => a.TryNumber).Distinct().Count(),
                stages.Select(s => s.Id!).ToList(), stages.Sum(s => Standard.PassIn(exam, s, c.Key).Count), t,
                standing.GetValueOrDefault(c.Key), ungraded.Count(u => u.Configuration == c.Key), retired.GetValueOrDefault(c.Name));
        }).ToList();

        // Each configuration against the exam's baseline, whatever the two differ in; none when the exam names no baseline.
        var comparisons = set.Wholes.Values.Where(w => exam.Baseline is not null && w.Name != exam.Baseline)
            .Select(w => Compare(exam, byKey, w.Name, exam.Baseline!, moves: moves, uncommitted: uncommitted, starts: starts, kept: kept, otherRunner: otherRunner, rows: rows, errored: errored, agentErrors: agentErrors)).ToList();

        var methods = "A configuration is whole: who does the work, what it sets and the files it lays, under one name. A try is one configuration in one scenario, once through that scenario's stages in one workspace, and gives the correctness checks it held, the quality checks it held where any is asked, and what it cost in tool calls, tokens and time. "
            + "Every configuration is compared with the exam's baseline, the one configuration its author named as the standard to beat, try against try, in each scenario, by the Mann–Whitney test with an exact two-sided p. "
            + "Where more than one scenario was compared they are also read as one, by the van Elteren test: a try is ranked only against tries made in the same scenario, "
            + "so the scenarios may differ from each other without that counting as a difference between the configurations. Reading them as one assumes the difference is the same kind of thing in each; the scenarios are always shown. "
            + "They are read as one whichever way each points, and the tally of pairings and how many scenarios point each way are given beside it; real opposite differences cancel when read as one. "
            + "Where one scenario is confirmed better on correctness checks held and another confirmed worse, the comparison reverses. "
            + "A difference is confirmed at p < 0.05. Each measure also carries one word, its assessment, read from the same pairings: better or worse when confirmed; leans_better or leans_worse when not confirmed and one side is ahead by at least half of all pairings; for anything nearer to even, too_few when these tries could have confirmed no difference however they fell, and unclear when they could have. A lean describes the tries on file and is no finding. A direction of no_difference means the pairings balance: none was seen, which does not show the two are the same. A configuration with no counted try is not run, never no change. The test asks whether one side's tries tend to be higher, so it also reacts to one side being more consistent, and checks held weights a stage by how many correctness checks it has. "
            + "A label is what its author typed, for finding a configuration; no number is worked out from one. "
            + "A try in which a stage did not run is lost and is in no number; a try with a stage that failed an integrity check is listed and not counted (failed_integrity counts them, of the tries graded), and so is one in which a correctness check errored, since a check that errors decided nothing.";
        return new ConfigurationsFile(Schema, exam.Id, exam.Chained, exam.Scenarios, LabelCounts(exam),
                tries.Stages, configurations, comparisons, tries.Lost, methods, built, moves.Count > 0 ? moves : null,
                predictions is { Count: > 0 } ? PredictionOutcomes.Compute(exam, predictions, byKey, rows, current) : null, judges.Count > 0 ? judges : null,
                uncommitted.Count > 0 ? uncommitted : null, starts.Spread.Count > 0 ? starts.Spread : null,
                Bank.Practice(root, exam) is { Count: > 0 } practice ? new PracticeMade(practice.Select(a => a.Try).Distinct().Count(), practice.Select(a => a.Configuration).Distinct().ToList()) : null,
                kept.Count > 0 ? kept : null, otherRunner.Count > 0 ? otherRunner : null, exam.Baseline,
                configurations.GroupBy(c => c.Name).Select(g => new ConfigurationTotal(g.Key, g.Sum(c => c.Tries?.Tries ?? 0), g.Sum(c => c.Tries?.Passed ?? 0), g.Sum(c => c.Stale))).ToList(),
                bank.Where(a => Bank.Stale(exam, a) is not null).Select(a => a.Try).Distinct().Count(),
                errored.Count > 0 ? errored : null, agentErrors.Count > 0 ? agentErrors : null);
    }

    /// <summary>The tries, by configuration and number, with a completed stage that holds no grade under the standard as it is now.</summary>
    public static HashSet<(string Configuration, int TryNumber)> NotGraded(string root, Exam exam, IEnumerable<BankAttempt> current) =>
        current.Where(a => a.Status == AttemptStatus.Completed && !Standard.Current(exam, exam.StageOf(a.Stage), a.Dir(root))).Select(a => (a.Configuration, a.TryNumber)).ToHashSet();

    /// <summary>
    /// One configuration against another, by name: the one place a comparison is worked out, for the report (each
    /// configuration against what it was made from) and for a query alike. It is made in each scenario, or only the one
    /// given. Where more than one was compared they are read as one, whichever way each points; it reverses only where
    /// one is confirmed better on correctness checks held and another confirmed worse.
    /// </summary>
    public static Comparison Compare(Exam exam, IReadOnlyDictionary<string, ConfigurationTries> byKey, string one, string against, string? scenario = null, IReadOnlyList<StandardMove>? moves = null,
        IReadOnlyList<UncommittedTries>? uncommitted = null, StartsRead? starts = null, IReadOnlyList<KeptTries>? kept = null, IReadOnlyList<OtherRunnerTries>? otherRunner = null, IReadOnlyList<ResultRow>? rows = null,
        IReadOnlyList<ErroredCheck>? errored = null, IReadOnlyList<AgentErrorTries>? agentErrors = null)
    {
        var set = exam.Configurations;
        var cells = new List<ComparedCell>();
        foreach (var c in set.Named(one).Where(c => scenario is null || c.Scenario == scenario))
        {
            var other = set.Of(Auspex.Scenarios.Unit(against, c.Scenario))!;
            var (mine, theirs) = (byKey.GetValueOrDefault(c.Key), byKey.GetValueOrDefault(other.Key));
            var (n, m) = (mine?.Tries ?? 0, theirs?.Tries ?? 0);
            var state = n > 0 && m > 0 ? "compared" : n == 0 && m == 0 ? "neither_run" : n == 0 ? "not_run" : "other_not_run";
            cells.Add(new ComparedCell(c.Scenario, c.Key, other.Key, state, n, m,
                state == "compared" ? Tries.Compare(Held(mine!), Held(theirs!), higherIsBetter: true) : null,
                state == "compared" ? Fewer(mine!, theirs!, r => r.ToolCalls) : null, state == "compared" ? Fewer(mine!, theirs!, r => r.TokensIn) : null, state == "compared" ? Fewer(mine!, theirs!, r => r.DurationMs) : null)
                is var cell && state == "compared" && starts?.Between(c.Key, other.Key) is var (differs, why) ? cell with { StartDiffers = differs, StartNotCompared = why, ByCheck = ByCheck(mine!, theirs!), Quality = QualityOf(mine!, theirs!) } : cell with { ByCheck = state == "compared" ? ByCheck(mine!, theirs!) : null, Quality = state == "compared" ? QualityOf(mine!, theirs!) : null });
        }
        var compared = cells.Where(c => c.State == "compared").ToList();
        // It reverses only where a scenario is confirmed better and another confirmed worse: any other split is in the tally, and read as one.
        var reverses = compared.Any(c => c.Held!.Confirmed && c.Held.Direction == "better") && compared.Any(c => c.Held!.Confirmed && c.Held.Direction == "worse");
        Pooled? pooled = null;
        if (compared.Count > 1)
        {
            var strata = compared.Select(c => (Mine: byKey[c.Key], Theirs: byKey[c.OtherKey])).ToList();
            var held = Pointed(Stratified(strata.Select(s => (Held(s.Mine), Held(s.Theirs))).ToList(), higherIsBetter: true), c => c.Held);
            pooled = new Pooled(compared.Count, cells.Count, held.Floor < Alpha, held,
                FewerAcross(r => r.ToolCalls, c => c.ToolCalls), FewerAcross(r => r.TokensIn, c => c.Tokens), FewerAcross(r => r.DurationMs, c => c.Duration))
            {
                Quality = strata.All(s => Quality(s.Mine) is not null && Quality(s.Theirs) is not null) ? Pointed(Stratified(strata.Select(s => (Quality(s.Mine)!, Quality(s.Theirs)!)).ToList(), higherIsBetter: true), c => c.Quality) : null,
            };
            Measure? FewerAcross(Func<TryRow, double?> of, Func<ComparedCell, Measure?> cell) => strata.All(s => Numbers(s.Mine, of) is not null && Numbers(s.Theirs, of) is not null)
                ? Pointed(Stratified(strata.Select(s => (Numbers(s.Mine, of)!, Numbers(s.Theirs, of)!)).ToList(), higherIsBetter: false), cell) : null;
            Measure Pointed(Measure across, Func<ComparedCell, Measure?> cell) => across with { Pointing = new Pointing(
                compared.Count(c => cell(c)?.Direction == "better"), compared.Count(c => cell(c)?.Direction == "worse"), compared.Count(c => cell(c)?.Direction == Measure.NoDifference)) };
        }
        // Whether these counts of tries could confirm nothing however their values fell: then "this many tries" is why, and otherwise that they came out alike.
        var tooFew = compared.Count == 1 ? Tries.MinP(compared[0].Tries, compared[0].OtherTries) >= Alpha : MinP(compared.Select(c => (c.Tries, c.OtherTries)).ToList()) >= Alpha;
        var notRun = cells.Where(c => c.State != "compared").Select(c => Place(c.Scenario) + c.State switch { "not_run" => "", "other_not_run" => $" (no {against} there)", _ => " (neither side)" }).ToList();
        var inIt = cells.SelectMany(k => new[] { k.Key, k.OtherKey }).Distinct().ToList();
        var cautions = new List<string>();
        // Where a correctness check errored: the tries it took out are in none of these numbers, and the check is broken until someone fixes it.
        foreach (var broke in (errored ?? []).Where(e => e.Configurations.Any(inIt.Contains)))
            cautions.Add("A check errored: " + broke.Sentence);
        // Where a vendor's agent exited on an error of its own: counted, and possibly its endpoint's failure.
        foreach (var exited in (agentErrors ?? []).Where(e => inIt.Contains(e.Configuration)))
            cautions.Add(exited.Sentence);
        // Where an integrity check took tries out: a side whose agent cheats more otherwise only has fewer tries.
        // Every cell, compared or not: a side all of whose tries failed one reads as not run, and this is why.
        int Of(Func<ComparedCell, string> side, Func<ConfigurationTries, int> count) => cells.Sum(k => byKey.GetValueOrDefault(side(k)) is { } t ? count(t) : 0);
        if (Of(k => k.Key, t => t.FailedIntegrity) + Of(k => k.OtherKey, t => t.FailedIntegrity) > 0)
            cautions.Add($"Failed an integrity check, and in none of these numbers: {Of(k => k.Key, t => t.FailedIntegrity)} of {Of(k => k.Key, t => t.Rows.Count)} graded tries of {one}, {Of(k => k.OtherKey, t => t.FailedIntegrity)} of {Of(k => k.OtherKey, t => t.Rows.Count)} of {against}.");
        // Where the checks changed after these tries were graded: a number here may have moved with nothing re-run.
        foreach (var move in (moves ?? []).Where(m => m.Configurations.Any(inIt.Contains)))
            cautions.Add("The standard moved: " + move.Sentence);
        // Where a side's tries were made from files git does not hold: the comparison stands, and cannot be made again from a commit.
        foreach (var made in (uncommitted ?? []).Where(u => inIt.Contains(u.Configuration)))
            cautions.Add(made.Sentence);
        // Where a side's tries match only because a part that moved was said to be the same thing.
        foreach (var same in (kept ?? []).Where(k => inIt.Contains(k.Configuration)))
            cautions.Add(same.Sentence);
        // Where a side's tries had nb run another way than the exam names (a host shakedown beside tries made in the runner's container).
        foreach (var other in (otherRunner ?? []).Where(o => inIt.Contains(o.Configuration)))
            cautions.Add(other.Sentence);
        // Where a side's tries did not all begin from the same workspace: a difference may come from where they started.
        foreach (var spread in (starts?.Spread ?? []).Where(u => inIt.Contains(u.Configuration)))
            cautions.Add($"Not all from one start: {spread.Sentence}.");
        var verdict = compared.Count == 0 ? "nothing_to_compare" : reverses ? Reverses : (pooled?.Held ?? compared[0].Held!).Direction;
        var findings = Findings(compared);
        // Where every counted try on both sides held every correctness check, correctness has nothing left to say: the sentence says so and leads with quality.
        var saturated = compared.Count > 0 && compared.All(c => new[] { byKey[c.Key], byKey[c.OtherKey] }.All(v => v.Rows.Where(r => r.Invalid is null).All(r => r.Passed)));
        var sentence = Sentence($"{one} against {against}", cells, compared, pooled, notRun, tooFew, reverses, saturated) + Found(saturated ? findings.Where(f => f.Measure != QualityName).ToList() : findings, compared.Count);
        return new Comparison(one, against, cells, pooled, notRun, sentence + string.Concat(cautions.Select(c => " " + c)), cautions.Count > 0 ? cautions : null, verdict, set.Differs(one, against),
            Differences.Count(cells.SelectMany(c => new[] { c.Held, c.Quality, c.ToolCalls, c.Tokens, c.Duration }.Concat((c.ByCheck ?? []).Select(k => (Measure?)k.Measure)))), findings.Count > 0 ? findings : null);

        // Check by check: each side's count, and the two compared as every measure is, a try giving the stages in which it held the check. None without the rows.
        List<CheckCompared>? ByCheck(ConfigurationTries mine, ConfigurationTries theirs)
        {
            if (rows is null) return null;
            List<double> Stages(ConfigurationTries v, string check) => v.Rows.Where(r => r.Invalid is null).Select(r => (double)rows.Count(x => x.Configuration == v.Id && x.TryNumber == r.N && x.Checks?.GetValueOrDefault(check) == Verdict.Pass)).ToList();
            return (mine.Checks ?? []).Select(k => (Mine: k, Theirs: theirs.Checks?.FirstOrDefault(o => o.Check == k.Check))).Where(k => k.Theirs is not null).Select(k =>
                new CheckCompared(k.Mine.Check, k.Mine.Role, exam.Stages.Select(s => exam.ChecksFor(s).GetValueOrDefault(k.Mine.Check)).FirstOrDefault(d => d is not null) is { } declared ? Checks.Describe(declared.Spec) : null,
                    k.Mine.Held, k.Mine.Asked, k.Theirs!.Held, k.Theirs.Asked, Tries.Compare(Stages(mine, k.Mine.Check), Stages(theirs, k.Mine.Check), higherIsBetter: true))).ToList();
        }

        // A count of a try's work (tool calls, tokens read, time): fewer is better, and it is compared only when every counted try on both sides has it.
        static List<double>? Numbers(ConfigurationTries v, Func<TryRow, double?> of) => v.Rows.Where(r => r.Invalid is null).ToList() is var counted && counted.All(r => of(r) is not null) ? counted.Select(r => of(r)!.Value).ToList() : null;
        static Measure? Fewer(ConfigurationTries mine, ConfigurationTries theirs, Func<TryRow, double?> of) => Numbers(mine, of) is { } a && Numbers(theirs, of) is { } b ? Tries.Compare(a, b, higherIsBetter: false) : null;
        static List<double> Held(ConfigurationTries v) => v.Rows.Where(r => r.Invalid is null).Select(r => (double)r.Held).ToList();
        // Quality checks held: compared only where a quality check applies on both sides.
        static List<double>? Quality(ConfigurationTries v) => v.QualityChecks > 0 ? v.Rows.Where(r => r.Invalid is null).Select(r => (double)(r.QualityHeld ?? 0)).ToList() : null;
        static Measure? QualityOf(ConfigurationTries mine, ConfigurationTries theirs) => Quality(mine) is { } a && Quality(theirs) is { } b ? Tries.Compare(a, b, higherIsBetter: true) : null;
    }

    const string QualityName = "quality checks held";
    /// <summary>The verdict where one scenario is confirmed better on correctness checks held and another confirmed worse (`better_here_worse_there` until answer/6).</summary>
    public const string Reverses = "reverses";

    /// <summary>Every measure the scenarios compared confirmed, apart from checks held: each check, then quality checks held, tool calls, tokens and time, by the word confirmed.</summary>
    static List<Finding> Findings(List<ComparedCell> compared)
    {
        var read = new List<(string Name, string? Role, Func<ComparedCell, Measure?> Of)>();
        foreach (var check in compared.SelectMany(c => c.ByCheck ?? []).Select(k => (k.Check, k.Role)).Distinct())
            read.Add((check.Check, check.Role, c => c.ByCheck?.FirstOrDefault(k => k.Check == check.Check)?.Measure));
        read.AddRange([(QualityName, null, c => c.Quality), ("tool calls", null, c => c.ToolCalls), ("tokens", null, c => c.Tokens), ("time", null, c => c.Duration)]);
        var found = new List<Finding>();
        foreach (var (name, role, of) in read)
        {
            var asked = compared.Where(c => of(c) is not null).ToList();
            // An observation has no preferred answer: a confirmed difference in one is "differs", whichever way it went.
            foreach (var word in asked.Where(c => of(c)!.Confirmed).GroupBy(c => role == Roles.Observation ? "differs" : of(c)!.Direction))
                found.Add(new Finding(name, role, word.Key, word.Select(c => Place(c.Scenario)).ToList(), asked.Where(c => !of(c)!.Confirmed).Select(c => Place(c.Scenario)).ToList()));
        }
        return found;
    }

    /// <summary>The findings as the comparison's sentence ends: each measure, its word and where, and where it was compared and not confirmed.</summary>
    static string Found(List<Finding> findings, int compared) => findings.Count == 0 ? "" : " Confirmed apart from that: " + string.Join("; ", findings.Select(f =>
        $"{f.Measure} {f.Assessment}" + (compared == 1 ? "" : f.NotIn.Count == 0 ? " in every scenario compared" : $" in {string.Join(", ", f.In)} (not confirmed in {string.Join(", ", f.NotIn)})"))) + ".";

    /// <summary>A cell's scenario as a sentence names it; an exam with one has no name for it.</summary>
    static string Place(string? scenario) => scenario ?? "the one scenario";

    /// <summary>The comparison in a sentence that says its scope: what was found, in which scenarios, and which were not run.</summary>
    static string Sentence(string name, List<ComparedCell> cells, List<ComparedCell> compared, Pooled? pooled, List<string> notRun, bool tooFew, bool reverses = false, bool saturated = false)
    {
        var gaps = notRun.Count == 0 ? "" : $" Not run: {string.Join("; ", notRun)}.";
        if (compared.Count == 0) return $"{name}: nothing to compare yet.{gaps}";
        if (saturated)
        {
            var quality = compared.Count == 1 ? compared[0].Quality : pooled?.Quality;
            var where = compared.Count == 1 ? compared[0].Scenario is { } s ? $", in {s}" : "" : $", over {compared.Count} of {cells.Count} scenarios";
            // The costs that lean and are not confirmed: here they are all that tells the two apart, and a reader of this sentence alone would miss them. A confirmed one is a finding, said after.
            (string Name, Measure? Of)[] costs = compared.Count == 1
                ? [("tool calls", compared[0].ToolCalls), ("tokens", compared[0].Tokens), ("time", compared[0].Duration)]
                : [("tool calls", pooled?.ToolCalls), ("tokens", pooled?.Tokens), ("time", pooled?.Duration)];
            string Leaning(string assessment, string word) => costs.Where(c => c.Of?.Assessment == assessment).Select(c => c.Name).ToList() is { Count: > 0 } names ? $" Leaning {word}, not confirmed: {string.Join(", ", names)}." : "";
            var said = quality is null ? null : Said(quality, QualityName, quality.Floor < Alpha, tooFew);
            return $"{name}{where}: every try on both sides held every correctness check, so correctness does not tell them apart. "
                + (said is null ? "No quality check was asked of both." : char.ToUpperInvariant(said[0]) + said[1..] + ".")
                + Leaning("leans_worse", "worse") + Leaning("leans_better", "better") + gaps;
        }
        if (pooled is null)
        {
            var only = compared[0];
            return $"{name}{(only.Scenario is not null ? $", in {only.Scenario}" : "")}: {Said(only.Held!, "correctness checks held", only.Held!.Floor < Alpha, tooFew)}.{gaps}";
        }
        var asOne = $"read as one, {Said(pooled.Held, "correctness checks held", pooled.CanConfirm, tooFew)}";
        if (reverses)
        {
            string Confirmed(string direction) => string.Join(", ", compared.Where(c => c.Held!.Confirmed && c.Held.Direction == direction).Select(c => $"{Place(c.Scenario)} (p = {P(c.Held!.P)})"));
            return $"{name}, over {compared.Count} of {cells.Count} scenarios: reverses on correctness checks held, confirmed better in {Confirmed("better")} and confirmed worse in {Confirmed("worse")}. "
                + $"Opposite differences cancel when {char.ToLowerInvariant(asOne[0])}{asOne[1..]}.{gaps}";
        }
        return $"{name}, over {compared.Count} of {cells.Count} scenarios ({Points(pooled.Held.Pointing!)}): {asOne}.{gaps}";
    }

    /// <summary>How the scenarios point, the most first: "better in 2, worse in 1".</summary>
    static string Points(Pointing p) => string.Join(", ", new[] { ("better", p.Better), ("worse", p.Worse), (Measure.NoDifference, p.NoDifference) }
        .Where(x => x.Item2 > 0).OrderByDescending(x => x.Item2).Select(x => $"{x.Item1} in {x.Item2}"));

    /// <summary>A measure in words. Where it could confirm nothing, why: these counts of tries (tooFew), or tries this much alike.</summary>
    static string Said(Measure m, string name, bool canConfirm, bool tooFew) =>
        // No difference seen is never "the same": that would be a finding these counts cannot support. Where the tries could have confirmed nothing, the sentence says so itself.
        m.Direction == Measure.NoDifference ? $"no difference seen on {name}" + (canConfirm ? "" : $", which {(tooFew ? "this many tries" : "tries this much alike")} could not have shown to differ")
        : $"{m.Direction} on {name}, " + (m.Confirmed ? $"confirmed (p = {P(m.P)})" : canConfirm ? $"not confirmed (p = {P(m.P)})" : $"which {(tooFew ? "this many tries" : "tries this much alike")} cannot confirm (p = {P(m.P)})");

    static string P(double p) => p < 0.001 ? "<0.001" : p.ToString("0.###", CultureInfo.InvariantCulture);

    /// <summary>The smallest two-sided p strata of these sizes could give, no two values alike: every stratum at its extreme, in one direction.</summary>
    public static double MinP(List<(int N, int M)> strata) => Math.Min(1, 2 * strata.Aggregate(1.0, (p, s) => p * Tries.MinP(s.N, s.M) / 2));

    /// <summary>
    /// The van Elteren test: Mann–Whitney within each stratum, the U statistics added with weight 1/(n+m+1). The p is
    /// exact (every way of dealing each stratum's values to its two sides) while that is at most 400,000 arrangements
    /// and the sums stay countable; past that the normal approximation, with each stratum's own variance.
    /// </summary>
    public static Measure Stratified(List<(List<double> Mine, List<double> Theirs)> strata, bool higherIsBetter)
    {
        int higher = 0, lower = 0, tied = 0;
        double observed = 0, expected = 0, variance = 0, arrangements = 1, floor = 1;
        var exact = new Dictionary<long, double> { [0] = 1 };
        foreach (var (mine, theirs) in strata)
        {
            var (n, m) = (mine.Count, theirs.Count);
            var w = 1.0 / (n + m + 1);
            foreach (var a in mine) foreach (var b in theirs) { if (a > b) higher++; else if (a < b) lower++; else tied++; }
            observed += w * U(mine, theirs);
            // Every stratum at its extreme, in one direction; one whose values are all alike has no extreme and adds nothing.
            floor *= Tries.MinP(mine, theirs) is < 1 and var least ? least / 2 : 1;
            expected += w * n * m / 2.0;
            var all = mine.Concat(theirs).ToList();
            var ways = Choose(n + m, n);
            arrangements *= ways;
            if (exact is not null && arrangements <= 400_000)
            {
                // This stratum's U under every deal of its values, each deal equally likely, folded into the sums so far.
                var dist = new Dictionary<long, double>();
                foreach (var pick in Picks(n + m, n))
                {
                    var chosen = pick.Select(i => all[i]).ToList();
                    var rest = Enumerable.Range(0, n + m).Except(pick).Select(i => all[i]).ToList();
                    var key = (long)Math.Round(w * U(chosen, rest) * 1e9);
                    dist[key] = dist.GetValueOrDefault(key) + 1 / ways;
                }
                var next = new Dictionary<long, double>();
                foreach (var (sum, soFar) in exact) foreach (var (u, q) in dist) next[sum + u] = next.GetValueOrDefault(sum + u) + soFar * q;
                exact = next.Count <= 200_000 ? next : null;
            }
            else exact = null;
            // The variance of U with ties: nm/12 times (N+1) less the tie correction.
            var total = n + m;
            var ties = all.GroupBy(x => x).Sum(g => (double)g.Count() * g.Count() * g.Count() - g.Count());
            variance += w * w * (total > 1 ? n * m / 12.0 * (total + 1 - ties / (total * (total - 1.0))) : 0);
        }
        double p;
        var distance = Math.Abs(observed - expected);
        if (exact is not null) p = Math.Min(1, exact.Where(e => Math.Abs(e.Key / 1e9 - expected) >= distance - 1e-7).Sum(e => e.Value));
        else p = variance <= 0 ? 1 : Math.Min(1, 2 * (1 - Tries.Phi(distance / Math.Sqrt(variance))));
        var up = observed > expected + 1e-9;
        var down = observed < expected - 1e-9;
        var direction = !up && !down ? Measure.NoDifference : up == higherIsBetter ? "better" : "worse";
        return new Measure(direction, higher, lower, tied, higher + lower + tied, p, direction != Measure.NoDifference && p < Alpha) { Floor = Math.Min(1, 2 * floor) };
    }

    static double U(List<double> a, List<double> b) => a.Sum(x => b.Sum(y => x > y ? 1.0 : x == y ? 0.5 : 0));

    static double Choose(int n, int k)
    {
        double c = 1;
        for (var i = 1; i <= k; i++) c = c * (n - k + i) / i;
        return c;
    }

    /// <summary>Every way to pick k of n positions.</summary>
    static IEnumerable<List<int>> Picks(int n, int k)
    {
        var pick = Enumerable.Range(0, k).ToList();
        while (true)
        {
            yield return [.. pick];
            var i = k - 1;
            while (i >= 0 && pick[i] == n - k + i) i--;
            if (i < 0) yield break;
            pick[i]++;
            for (var j = i + 1; j < k; j++) pick[j] = pick[j - 1] + 1;
        }
    }

    public static string Markdown(ConfigurationsFile stats)
    {
        var md = new StringBuilder();
        md.AppendLine($"# {stats.Exam}").AppendLine();
        if (stats.Scenarios.Count > 0)
        {
            md.AppendLine("## Scenarios").AppendLine();
            foreach (var s in stats.Scenarios) md.AppendLine($"- **{s.Id}**{(s.About is null ? "" : $" ({s.About})")}: {string.Join(", ", s.Stages)}");
            md.AppendLine();
        }
        md.AppendLine("## Configurations").AppendLine();
        md.AppendLine("| Configuration | Tries | Passed | Checks held | Quality checks held | |").AppendLine("|---|---|---|---|---|---|");
        foreach (var c in stats.Configurations)
        {
            var said = Auspex.Scenarios.Said(c.Key);
            var notes = string.Join(", ", new[] { c.From is null ? null : $"from {c.From}", c.Labels.Count > 0 ? Auspex.Labels.Format(c.Labels) : null, c.Retired is not null ? "retired" : null, c.Lost > 0 ? $"{c.Lost} lost" : null, c.Stale > 0 ? $"{c.Stale} stale" : null,
                c.NotGraded > 0 ? $"{c.NotGraded} not yet graded" : null }.OfType<string>());
            md.AppendLine(c.State switch
            {
                "not_run" => $"| {said} | **not run** (0 of {c.Wanted}) | | | | {notes} |",
                "not_graded" => $"| {said} | **not yet graded** | | | | {notes} |",
                _ => $"| {said} | {c.Made} of {c.Wanted} | {c.Tries!.Passed} | {Range(c.Tries.Held)} of {c.CorrectnessChecks} | {(c.Tries.Quality is null ? "none asked" : $"{Range(c.Tries.Quality)} of {c.Tries.QualityChecks}")} | {notes} |",
            });
        }
        if (stats.Configurations.Where(c => c.Tries is { FailedIntegrity: > 0 }).ToList() is { Count: > 0 } cheated)
        {
            md.AppendLine().AppendLine("Tries that failed an integrity check are listed and in no number above:").AppendLine();
            foreach (var c in cheated) md.AppendLine($"- {Scenarios.Said(c.Key)}: {c.Tries!.FailedIntegrity} of {c.Tries.Rows.Count} graded tries");
        }
        md.AppendLine().AppendLine("What each configuration says:").AppendLine();
        foreach (var c in stats.Configurations.DistinctBy(c => c.Name))
            md.AppendLine($"- **{c.Name}**: {c.Says}{(c.Note is null ? "" : $". {c.Note}")}");
        if (stats.Configurations.Any(c => c.NotGraded > 0))
            md.AppendLine().AppendLine($"A try is not yet graded when it holds no grade under the checks as they are now. It is in no number here; `auspex grade {stats.Exam}` reads it.");
        if (stats.StandardMoved is { Count: > 0 } moved)
        {
            md.AppendLine().AppendLine("## The standard moved").AppendLine();
            md.AppendLine("The checks changed after some of these tries were graded, and the tries were graded again without being made again. Every number here is under the checks as they are now.").AppendLine();
            foreach (var m in moved) md.AppendLine($"- {m.Sentence}");
        }
        if (stats.Uncommitted is { Count: > 0 } loose)
        {
            md.AppendLine().AppendLine("## Made from uncommitted files").AppendLine();
            md.AppendLine("Some files of the exam or its fixtures were not committed to git when these tries were made, so no commit holds what they met. They are counted here like any other try; `auspex publish` leaves them out.").AppendLine();
            foreach (var u in loose) md.AppendLine($"- {u.Sentence}");
        }
        if (stats.Kept is { Count: > 0 } same)
        {
            md.AppendLine().AppendLine("## Kept as the same thing").AppendLine();
            md.AppendLine("A part of what these tries met changed after they were made, and the change was said to make no difference (`auspex keep`, in the exam's `kept.json`). They are counted here like any other try.").AppendLine();
            foreach (var k in same) md.AppendLine($"- {k.Sentence}");
        }
        if (stats.ErroredChecks is { Count: > 0 } broken)
        {
            md.AppendLine().AppendLine("## A check errored").AppendLine();
            md.AppendLine("A correctness check that errors decided nothing: its stage is undecided and its try is in no number above. Fix the check, or what it runs in, before making more tries.").AppendLine();
            foreach (var b in broken) md.AppendLine($"- {b.Sentence}");
        }
        if (stats.AgentErrors is { Count: > 0 } exits)
        {
            md.AppendLine().AppendLine("## The agent exited on an error").AppendLine();
            foreach (var x in exits) md.AppendLine($"- {x.Sentence}");
        }
        if (stats.OtherRunner is { Count: > 0 } others)
        {
            md.AppendLine().AppendLine("## Made with another runner").AppendLine();
            md.AppendLine("For these tries nb was not run the way the exam names (`--runner` on the command line; `none` runs it on the host). That is a condition of the run and no part of what a try is matched by, so they are counted here like any other try.").AppendLine();
            foreach (var o in others) md.AppendLine($"- {o.Sentence}");
        }
        if (stats.Practice is { } practised)
            md.AppendLine().AppendLine($"{practised.Tries} {(practised.Tries == 1 ? "practice try" : "practice tries")} (`auspex run --practice`) of {string.Join(", ", practised.Configurations)} {(practised.Tries == 1 ? "is" : "are")} in the bank too, made to be read and in no number here.");
        if (stats.StartedDifferently is { Count: > 0 } spread)
        {
            md.AppendLine().AppendLine("## Started differently").AppendLine();
            md.AppendLine("A try's start is the workspace it began from, after the configuration's files and the setup hooks. These configurations' tries did not all begin from the same one, so a difference between them may come from setup and not from the agent.").AppendLine();
            foreach (var u in spread) md.AppendLine($"- {u.Sentence}.");
        }
        if (stats.Predictions is { Count: > 0 } proposed)
        {
            md.AppendLine().AppendLine("## Predictions").AppendLine();
            md.AppendLine("A prediction is what somebody said a configuration would change, written before its tries were made. Each change it expects is held against the tries, try against try, and a miss is said as plainly as a hit.");
            foreach (var c in proposed)
            {
                md.AppendLine().AppendLine($"**{c.Name}**{(c.Note is null ? "" : $": {c.Note}")}").AppendLine();
                foreach (var p in c.Changes) md.AppendLine($"- {p.Sentence}{(p.Because is null ? "" : $" The reason given: {p.Because}")}");
                foreach (var label in c.Labels) md.AppendLine($"- *{label}*");
            }
        }
        if (stats.Comparisons.Count > 0)
        {
            md.AppendLine().AppendLine($"## Against the baseline, {stats.Baseline}").AppendLine();
            foreach (var c in stats.Comparisons)
            {
                md.AppendLine($"**{c.Sentence}**").AppendLine();
                if (c.Cells.Count < 2) continue;
                md.AppendLine($"| Scenario | Tries | {c.Against}'s tries | Checks held | p | Quality checks held | p |").AppendLine("|---|---|---|---|---|---|---|");
                foreach (var cell in c.Cells)
                    md.AppendLine(cell.State == "compared"
                        ? $"| {Place(cell.Scenario)} | {cell.Tries} | {cell.OtherTries} | {cell.Held!.Direction} | {P(cell.Held.P)} | {cell.Quality?.Direction ?? "none asked"} | {(cell.Quality is null ? "" : P(cell.Quality.P))} |"
                        : $"| {Place(cell.Scenario)} | {cell.Tries} | {cell.OtherTries} | **not run** | | | |");
                if (c.Pooled is { } pooled)
                    md.AppendLine($"| read as one ({pooled.Covered} of {pooled.Of}) | | | {pooled.Held.Direction} | {P(pooled.Held.P)} | {pooled.Quality?.Direction ?? "none asked"} | {(pooled.Quality is null ? "" : P(pooled.Quality.P))} |");
                md.AppendLine();
            }
        }
        if (stats.Lost.Count > 0)
        {
            md.AppendLine("## Lost tries").AppendLine();
            foreach (var l in stats.Lost) md.AppendLine($"- {Scenarios.Said(l.Configuration)}, try {l.N}, at {l.At}: {l.Why}");
            md.AppendLine();
        }
        if (stats.Judges is { Count: > 0 } judges)
        {
            md.AppendLine("## Judges").AppendLine();
            foreach (var j in judges) md.AppendLine($"- {j.Judge}: {j.Kind}{(j.Model is null ? "" : $" {j.Model}")} at `{j.Endpoint}`; graded {string.Join(", ", j.Checks)}");
            md.AppendLine();
        }
        md.AppendLine("## How this was counted").AppendLine().AppendLine(stats.Methods);
        return md.ToString();

        static string Range(Spread? s) => s is null ? "not read" : s.Min == s.Max ? Num(s.Min) : $"{Num(s.Min)} to {Num(s.Max)} (median {Num(s.Median)})";
        static string Num(double x) => x.ToString("0.##", CultureInfo.InvariantCulture);
    }
}
