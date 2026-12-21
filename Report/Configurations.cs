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
/// Endpoints is where its current tries' model calls went, as written, with how many tries each (issue 9): a try that
/// recorded none (Mock, or made before 2026-12-21) is in no entry; none when no try recorded one.
/// </summary>
record ConfigurationRow(string Key, string Name, string? From, Dictionary<string, List<string>> Labels, string Says, string? Note, string State, int Wanted, int Made, int Lost, int Stale,
    List<string> Stages, int CorrectnessChecks, ConfigurationTries? Tries, BuiltEntry? Built = null, int NotGraded = 0, RetiredMark? Retired = null, List<EndpointTries>? Endpoints = null);

/// <summary>An endpoint a configuration's model calls went to, as written, and how many of its current tries reached it.</summary>
record EndpointTries(string Endpoint, int Tries);

/// <summary>
/// One configuration against another in one scenario: one cell of a comparison. State is compared, or which side has no
/// counted try (not_run, other_not_run, neither_run). The measures are null unless compared. Held makes the verdict; of
/// the rest fewer is better (the user, 2026-11-27), and each is null when a try on either side lacks the number. Time is
/// not compared (the user, 2026-12-13). In a comparison of several scenarios a cell's measures only describe
/// (<see cref="Measure.Among"/>): the reading across them is the test. ByCheck is each check as counts, never a test.
/// </summary>
record ComparedCell(string? Scenario, string Key, string OtherKey, string State, int Tries, int OtherTries, Measure? Held,
    Measure? ToolCalls = null, Measure? Tokens = null, StartDiffers? StartDiffers = null, string? StartNotCompared = null, List<CheckCompared>? ByCheck = null)
{
    /// <summary>How many counted tries on each side passed (held every correctness check in every stage). Counts; null unless compared.</summary>
    public PassedTries? Passed { get; init; }
    /// <summary>Quality checks held, try against try, more being better: the second measure, which makes no verdict. Null where no quality check applies on a side.</summary>
    public Measure? Quality { get; init; }
}

/// <summary>
/// The cells of a comparison read as one, always where more than one scenario was compared, whichever way each points:
/// stratified by scenario, so a try is only ever ranked against tries made in the same one (van Elteren). Each measure
/// carries the tally of pairings over the scenarios and how they point (<see cref="Measure.Pointing"/>). Real opposite
/// effects cancel here, which the report states. Covered and Of count the scenarios compared and the scenarios there are.
/// </summary>
record Pooled(int Covered, int Of, bool CanConfirm, Measure Held, Measure? ToolCalls = null, Measure? Tokens = null)
{
    /// <summary>The tries that passed on each side, summed over the scenarios compared, and in how many scenarios more, fewer or as many passed. Counts, never a test.</summary>
    public PassedTries? Passed { get; init; }
    public Measure? Quality { get; init; }
}

/// <summary>Tries that passed of the tries counted, on each side; Scenarios, over several, is in how many the first had more, fewer or as many passed, as a share of its tries.</summary>
record PassedTries(int Passed, int Tries, int OtherPassed, int OtherTries)
{
    public CountPointing? Scenarios { get; init; }
    /// <summary>more_often, less_often or as_often: which share is larger.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public string Direction => ((long)Passed * OtherTries).CompareTo((long)OtherPassed * Tries) switch { > 0 => CheckCompared.MoreOften, < 0 => CheckCompared.LessOften, _ => CheckCompared.AsOften };
}

/// <summary>Of the scenarios where both counts were taken, in how many the first was larger (more), smaller (less) or the same, each as a share of what it was out of.</summary>
record CountPointing(int More, int Less, int Same)
{
    public static CountPointing Of(IEnumerable<string> directions) => directions.ToList() is var d ? new(d.Count(x => x == CheckCompared.MoreOften), d.Count(x => x == CheckCompared.LessOften), d.Count(x => x == CheckCompared.AsOften)) : new(0, 0, 0);
}

/// <summary>
/// How many of a comparison's tests are confirmed differences, of those made: the fixed four of the whole try (correctness
/// checks held, quality checks held, tool calls, tokens; fewer where no quality check is asked or a try lacks the number),
/// read across the scenarios compared, or in the one. An author cannot grow the family: a check is counts, never a test
/// (rule 3 of plans/reading-across-scenarios.md). Each is at 0.05, and only checks held makes the verdict.
/// </summary>
record Differences(int Confirmed, int Of)
{
    public static Differences Count(IEnumerable<Measure?> measures) => measures.OfType<Measure>().ToList() is var read ? new(read.Count(m => m.Confirmed), read.Count) : new(0, 0);
}

/// <summary>
/// One of the fixed four a comparison confirmed, apart from correctness checks held, which the verdict is: quality checks
/// held, tool calls or tokens, and the word for it (better or worse), read across the scenarios compared or in the one.
/// </summary>
record Finding(string Measure, string Assessment);

/// <summary>One configuration by name, over every scenario: its counted tries, how many of them passed (held every correctness check in every stage), and its stale tries. Sums of what each scenario's row says; nothing is compared across scenarios.</summary>
record ConfigurationTotal(string Name, int Tries, int Passed, int Stale);

/// <summary>One configuration against another, by name: scenario by scenario, read as one when more than one was compared, and in a sentence. Differs is what the two say differently. ByCheck is each check as counts over the scenarios compared.</summary>
record Comparison(string Configuration, string Against, List<ComparedCell> Cells, Pooled? Pooled, List<string> NotRun, string Sentence, List<Caution>? Cautions = null, string? Verdict = null, List<string>? Differs = null, Differences? ConfirmedDifferences = null, List<Finding>? Findings = null,
    List<CheckCompared>? ByCheck = null);

/// <summary>
/// stats.json. Configurations are the exam's, each in each scenario; Labels is each label key with its values and how many
/// configurations carry each. Comparisons are each configuration against the exam's baseline, which Baseline names (none when the exam names none). Totals is each configuration by name over every scenario, and StaleTries every stale try in the bank, those of configurations the exam no longer names included. Judges are the endpoints
/// whose verdicts the tries hold, each with the checks it graded, when any check asks a model.
/// </summary>
record ConfigurationsFile(string Schema, string Exam, bool Chained, List<Scenario> Scenarios, Dictionary<string, Dictionary<string, int>> Labels, List<StageInfo> Stages, List<ConfigurationRow> Configurations,
    List<Comparison> Comparisons, List<LostTry> Lost, string Methods, BuiltFrom? BuiltFrom, List<StandardMove>? StandardMoved = null, List<PredictionReport>? Predictions = null, List<JudgeUse>? Judges = null, List<UncommittedTries>? Uncommitted = null, List<StartedDifferently>? StartedDifferently = null, PracticeMade? Practice = null, List<KeptTries>? Kept = null, List<OtherRunnerTries>? OtherRunner = null, string? Baseline = null, List<ConfigurationTotal>? Totals = null, int StaleTries = 0,
    List<ErroredCheck>? ErroredChecks = null, List<AgentErrorTries>? AgentErrors = null)
{
    /// <summary>Every caution about the exam's tries, each as a fact for a page and a sentence (<see cref="Caution"/>): the lists above, said once.</summary>
    public List<Caution>? Cautions { get; init; }
}

/// <summary>The practice tries (`run --practice`) the exam has: how many tries, and of which configurations. In no number; said so that nobody wonders where they went.</summary>
record PracticeMade(int Tries, List<string> Configurations);

static class Configurations
{
    public const string Schema = "configurations/7";
    const double Alpha = 0.05;

    /// <summary>Each label key the exam's configurations carry, with its values and how many configurations carry each: a mistyped label shows here as a value of one.</summary>
    public static Dictionary<string, Dictionary<string, int>> LabelCounts(Exam exam) =>
        exam.Configurations.Wholes.Values.SelectMany(w => w.Labels.SelectMany(l => l.Value.Select(v => (l.Key, Value: v)))).GroupBy(l => l.Key).OrderBy(g => g.Key, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.GroupBy(l => l.Value).OrderBy(v => v.Key, StringComparer.Ordinal).ToDictionary(v => v.Key, v => v.Count()));

    static List<EndpointTries>? EndpointsOf(List<BankAttempt> current, string key) =>
        current.Where(a => a.Configuration == key && a.Endpoint is not null).Select(a => (a.TryNumber, a.Endpoint!)).Distinct()
            .GroupBy(t => t.Item2).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal)
            .Select(g => new EndpointTries(g.Key, g.Count())).ToList() is { Count: > 0 } said ? said : null;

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
                standing.GetValueOrDefault(c.Key), ungraded.Count(u => u.Configuration == c.Key), retired.GetValueOrDefault(c.Name),
                EndpointsOf(current, c.Key));
        }).ToList();

        // Each configuration against the exam's baseline, whatever the two differ in; none when the exam names no baseline.
        var comparisons = set.Wholes.Values.Where(w => exam.Baseline is not null && w.Name != exam.Baseline)
            .Select(w => Compare(exam, byKey, w.Name, exam.Baseline!, moves: moves, uncommitted: uncommitted, starts: starts, kept: kept, otherRunner: otherRunner, rows: rows, errored: errored, agentErrors: agentErrors)).ToList();

        var methods = "A configuration is whole: who does the work, what it sets and the files it lays, under one name. A try is one configuration in one scenario, once through that scenario's stages in one workspace, and gives the correctness checks it held, the quality checks it held where any is asked, and what it cost in tool calls and tokens; how long it took is on the try and is not compared, since clock time depends on the machine and its load. "
            + "Every configuration is compared with the exam's baseline, the one configuration its author named as the standard to beat, try against try, in each scenario, by the Mann–Whitney test with an exact two-sided p. "
            + "A comparison makes a fixed four tests: correctness checks held, quality checks held (where any is asked), tool calls and tokens. A check is not tested: it is counts on each side, how often it passed of the times asked, with more_often, less_often or as_often between them, which says only which count is larger; so adding or removing a check takes no finding from another. A claim about one check is a prediction. "
            + "Where more than one scenario was compared they are also read as one, by the van Elteren test: a try is ranked only against tries made in the same scenario, "
            + "so the scenarios may differ from each other without that counting as a difference between the configurations. Reading them as one assumes the difference is the same kind of thing in each; the scenarios are always shown. "
            + "They are read as one whichever way each points, and the tally of pairings and how many scenarios point each way are given beside it; real opposite differences cancel when read as one. "
            + "Where one scenario is confirmed better on correctness checks held and another confirmed worse, the comparison reverses. "
            + "Among several scenarios, a scenario's own measure only describes: which side was ahead and in how many pairings, with no p, no confirmed and no assessment; the reading across them is the test. A comparison held to one scenario is that scenario's test. "
            + "A difference is confirmed at p < 0.05. Each measure also carries one word, its assessment, read from the same pairings: better or worse when confirmed; leans_better or leans_worse when not confirmed and one side is ahead by at least half of all pairings; for anything nearer to even, too_few when these tries could have confirmed no difference however they fell (too_few_because says why: tries, so few that no outcome could be confirmed; alike, enough tries that tied too often), and unclear when they could have. A lean describes the tries on file and is no finding. A direction of no_difference means the pairings balance: none was seen, which does not show the two are the same. A configuration with no counted try is not run, never no change. The test asks whether one side's tries tend to be higher, so it also reacts to one side being more consistent, and checks held weights a stage by how many correctness checks it has. "
            + "A label is what its author typed, for finding a configuration; no number is worked out from one. "
            + "A try in which a stage did not run is lost and is in no number; a try with a stage that failed an integrity check is listed and not counted (failed_integrity counts them, of the tries graded), and so is one in which a correctness check errored, since a check that errors decided nothing.";
        return new ConfigurationsFile(Schema, exam.Id, exam.Chained, exam.Scenarios, LabelCounts(exam),
                tries.Stages, configurations, comparisons, tries.Lost, methods, built, moves.Count > 0 ? moves : null,
                predictions is { Count: > 0 } ? PredictionOutcomes.Compute(root, exam, predictions, byKey, rows, current) : null, judges.Count > 0 ? judges : null,
                uncommitted.Count > 0 ? uncommitted : null, starts.Spread.Count > 0 ? starts.Spread : null,
                Bank.Practice(root, exam) is { Count: > 0 } practice ? new PracticeMade(practice.Select(a => a.Try).Distinct().Count(), practice.Select(a => a.Configuration).Distinct().ToList()) : null,
                kept.Count > 0 ? kept : null, otherRunner.Count > 0 ? otherRunner : null, exam.Baseline,
                configurations.GroupBy(c => c.Name).Select(g => new ConfigurationTotal(g.Key, g.Sum(c => c.Tries?.Tries ?? 0), g.Sum(c => c.Tries?.Passed ?? 0), g.Sum(c => c.Stale))).ToList(),
                bank.Where(a => Bank.Stale(exam, a) is not null).Select(a => a.Try).Distinct().Count(),
                errored.Count > 0 ? errored : null, agentErrors.Count > 0 ? agentErrors : null)
            { Cautions = Cautions.Of(exam, errored, agentErrors, uncommitted, kept, starts.Spread, otherRunner, moves) is { Count: > 0 } said ? said : null };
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
    /// <summary>
    /// The checks two units are both asked (the user, 2026-12-13): a check's `when` can name a configuration, and a
    /// comparison counts only what both sides are held to. Each is "stage/check"; OneSide is every check asked of one
    /// side alone, with the configuration that is, which a comparison lists and never counts. Same: nothing to recount.
    /// </summary>
    public sealed record CommonChecks(HashSet<string> Correctness, HashSet<string> Quality, bool Same, List<(string Check, string Only)> OneSide);

    public static string Held(StageDef stage, string check) => $"{stage.Id}/{check}";

    public static CommonChecks Common(Exam exam, string key, string otherKey)
    {
        var stages = exam.StagesOf(key);
        HashSet<string> Asked(string k, Func<Exam, StageDef, string, List<string>> of) => stages.SelectMany(s => of(exam, s, k).Select(c => Held(s, c))).ToHashSet();
        var (a, b) = (Asked(key, Standard.PassIn), Asked(otherKey, Standard.PassIn));
        var (qa, qb) = (Asked(key, Standard.QualityIn), Asked(otherKey, Standard.QualityIn));
        string Name(string held) => held[(held.IndexOf('/') + 1)..];
        var (mine, theirs) = (Scenarios.Split(key).Configuration, Scenarios.Split(otherKey).Configuration);
        var oneSide = a.Union(qa).Except(b.Union(qb)).Select(h => (Name(h), mine)).Concat(b.Union(qb).Except(a.Union(qa)).Select(h => (Name(h), theirs))).Distinct().ToList();
        return new CommonChecks(a.Intersect(b).ToHashSet(), qa.Intersect(qb).ToHashSet(), a.SetEquals(b) && qa.SetEquals(qb), oneSide);
    }

    /// <summary>A try's correctness checks held, of those both sides are asked.</summary>
    public static int HeldOn(TryRow r, CommonChecks? common) => common is null or { Same: true } ? r.Held : r.Holds.Count(common.Correctness.Contains);

    /// <summary>Whether a try held every correctness check both sides are asked.</summary>
    public static bool PassedOn(TryRow r, CommonChecks? common) => common is null or { Same: true } ? r.Passed : HeldOn(r, common) == common.Correctness.Count;

    /// <summary>A try's quality checks held, of those both sides are asked; null where none is asked of both.</summary>
    public static int? QualityOn(TryRow r, CommonChecks? common) => common is null or { Same: true } ? r.QualityHeld : common.Quality.Count == 0 ? null : r.QualityHolds.Count(common.Quality.Contains);

    public static Comparison Compare(Exam exam, IReadOnlyDictionary<string, ConfigurationTries> byKey, string one, string against, string? scenario = null, IReadOnlyList<StandardMove>? moves = null,
        IReadOnlyList<UncommittedTries>? uncommitted = null, StartsRead? starts = null, IReadOnlyList<KeptTries>? kept = null, IReadOnlyList<OtherRunnerTries>? otherRunner = null, IReadOnlyList<ResultRow>? rows = null,
        IReadOnlyList<ErroredCheck>? errored = null, IReadOnlyList<AgentErrorTries>? agentErrors = null)
    {
        var set = exam.Configurations;
        var cells = new List<ComparedCell>();
        // What each scenario's two units are both asked: the only checks counted (the user, 2026-12-13).
        var commons = new Dictionary<string, CommonChecks>();
        foreach (var c in set.Named(one).Where(c => scenario is null || c.Scenario == scenario))
        {
            var other = set.Of(Auspex.Scenarios.Unit(against, c.Scenario))!;
            var (mine, theirs) = (byKey.GetValueOrDefault(c.Key), byKey.GetValueOrDefault(other.Key));
            var (n, m) = (mine?.Tries ?? 0, theirs?.Tries ?? 0);
            var state = n > 0 && m > 0 ? "compared" : n == 0 && m == 0 ? "neither_run" : n == 0 ? "not_run" : "other_not_run";
            var common = commons[c.Key] = Common(exam, c.Key, other.Key);
            cells.Add(new ComparedCell(c.Scenario, c.Key, other.Key, state, n, m,
                state == "compared" ? Tries.Compare(Held(mine!, common), Held(theirs!, common), higherIsBetter: true) : null,
                state == "compared" ? Fewer(mine!, theirs!, r => r.ToolCalls) : null, state == "compared" ? Fewer(mine!, theirs!, r => r.TokensIn) : null)
                is var made && (made with { Passed = state == "compared" ? new PassedTries(Passed(mine!, common), n, Passed(theirs!, common), m) : null }) is var cell && state == "compared" && starts?.Between(c.Key, other.Key) is var (differs, why) ? cell with { StartDiffers = differs, StartNotCompared = why, ByCheck = ByCheck(mine!, theirs!), Quality = QualityOf(mine!, theirs!, common) } : cell with { ByCheck = state == "compared" ? ByCheck(mine!, theirs!) : null, Quality = state == "compared" ? QualityOf(mine!, theirs!, common) : null });
        }
        var compared = cells.Where(c => c.State == "compared").ToList();
        // It reverses only where a scenario is confirmed better and another confirmed worse: any other split is in the tally, and read as one.
        var reverses = compared.Any(c => c.Held!.Confirmed && c.Held.Direction == "better") && compared.Any(c => c.Held!.Confirmed && c.Held.Direction == "worse");
        Pooled? pooled = null;
        if (compared.Count > 1)
        {
            var strata = compared.Select(c => (Mine: byKey[c.Key], Theirs: byKey[c.OtherKey], Common: commons[c.Key])).ToList();
            var held = Pointed(Stratified(strata.Select(s => (Held(s.Mine, s.Common), Held(s.Theirs, s.Common))).ToList(), higherIsBetter: true), c => c.Held);
            pooled = new Pooled(compared.Count, cells.Count, held.Floor < Alpha, held,
                FewerAcross(r => r.ToolCalls, c => c.ToolCalls), FewerAcross(r => r.TokensIn, c => c.Tokens))
            {
                Quality = strata.All(s => Quality(s.Mine, s.Common) is not null && Quality(s.Theirs, s.Common) is not null) ? Pointed(Stratified(strata.Select(s => (Quality(s.Mine, s.Common)!, Quality(s.Theirs, s.Common)!)).ToList(), higherIsBetter: true), c => c.Quality) : null,
                Passed = new PassedTries(compared.Sum(c => c.Passed!.Passed), compared.Sum(c => c.Tries), compared.Sum(c => c.Passed!.OtherPassed), compared.Sum(c => c.OtherTries)) { Scenarios = CountPointing.Of(compared.Select(c => c.Passed!.Direction)) },
            };
            Measure? FewerAcross(Func<TryRow, double?> of, Func<ComparedCell, Measure?> cell) => strata.All(s => Numbers(s.Mine, of) is not null && Numbers(s.Theirs, of) is not null)
                ? Pointed(Stratified(strata.Select(s => (Numbers(s.Mine, of)!, Numbers(s.Theirs, of)!)).ToList(), higherIsBetter: false), cell) : null;
            Measure Pointed(Measure across, Func<ComparedCell, Measure?> cell) => across with { Pointing = new Pointing(
                compared.Count(c => cell(c)?.Direction == "better"), compared.Count(c => cell(c)?.Direction == "worse"), compared.Count(c => cell(c)?.Direction == Measure.NoDifference)),
                Medians = Typical(compared.Select(c => cell(c)?.Median)), OtherMedians = Typical(compared.Select(c => cell(c)?.OtherMedian)) };
            // The typical try of each scenario, as lowest to highest: how far apart the two sides sit, read across.
            static Spread? Typical(IEnumerable<double?> medians) => medians.ToList() is var all && all.All(x => x is not null) && all.Count > 0 ? Tries.SpreadOf(all.Select(x => x!.Value).ToList()) : null;
        }
        // Whether these counts of tries could confirm nothing however their values fell: then "this many tries" is why, and otherwise that they came out alike.
        var tooFew = compared.Count == 1 ? Tries.MinP(compared[0].Tries, compared[0].OtherTries) >= Alpha : MinP(compared.Select(c => (c.Tries, c.OtherTries)).ToList()) >= Alpha;
        var notRun = cells.Where(c => c.State != "compared").Select(c => Place(c.Scenario) + c.State switch { "not_run" => "", "other_not_run" => $" (no {against} there)", _ => " (neither side)" }).ToList();
        var inIt = cells.SelectMany(k => new[] { k.Key, k.OtherKey }).Distinct().ToList();
        var cautions = new List<Caution>();
        // Where a correctness check errored: the tries it took out are in none of these numbers, and the check is broken until someone fixes it.
        foreach (var broke in (errored ?? []).Where(e => e.Configurations.Any(inIt.Contains)))
            cautions.Add(Cautions.Of(exam, broke));
        // Where a vendor's agent exited on an error of its own: counted, and possibly its endpoint's failure.
        foreach (var exited in (agentErrors ?? []).Where(e => inIt.Contains(e.Configuration)))
            cautions.Add(Cautions.Of(exam, exited));
        // Where an integrity check took tries out: a side whose agent cheats more otherwise only has fewer tries.
        // Every cell, compared or not: a side all of whose tries failed one reads as not run, and this is why.
        int Of(Func<ComparedCell, string> side, Func<ConfigurationTries, int> count) => cells.Sum(k => byKey.GetValueOrDefault(side(k)) is { } t ? count(t) : 0);
        if (Of(k => k.Key, t => t.FailedIntegrity) + Of(k => k.OtherKey, t => t.FailedIntegrity) > 0)
            cautions.Add(new Caution(Caution.FailedIntegrity, $"{Of(k => k.Key, t => t.FailedIntegrity)} of {Of(k => k.Key, t => t.Rows.Count)} {one} · {Of(k => k.OtherKey, t => t.FailedIntegrity)} of {Of(k => k.OtherKey, t => t.Rows.Count)} {against}",
                $"Failed an integrity check, and in none of these numbers: {Of(k => k.Key, t => t.FailedIntegrity)} of {Of(k => k.Key, t => t.Rows.Count)} graded tries of {one}, {Of(k => k.OtherKey, t => t.FailedIntegrity)} of {Of(k => k.OtherKey, t => t.Rows.Count)} of {against}."));
        // Where a check is asked of one side alone: listed, never counted, so checks held compares one standard.
        if (cells.Where(c => c.State == "compared").SelectMany(c => commons[c.Key].OneSide).Distinct().ToList() is { Count: > 0 } oneSide)
            cautions.Add(new Caution(Caution.OneSide, oneSide.Select(o => o.Check).Distinct().ToList() is [var only] ? only : $"{oneSide.Select(o => o.Check).Distinct().Count()} checks",
                $"Asked of one side only, so in no number here: {string.Join(", ", oneSide.Select(o => $"{o.Check} (only {o.Only})"))}."));
        // Where the checks changed after these tries were graded: a number here may have moved with nothing re-run.
        foreach (var move in (moves ?? []).Where(m => m.Configurations.Any(inIt.Contains)))
            cautions.Add(Cautions.Of(move));
        // Where a side's tries were made from files git does not hold: the comparison stands, and cannot be made again from a commit.
        foreach (var made in (uncommitted ?? []).Where(u => inIt.Contains(u.Configuration)))
            cautions.Add(Cautions.Of(exam, made));
        // Where a side's tries match only because a part that moved was said to be the same thing.
        foreach (var same in (kept ?? []).Where(k => inIt.Contains(k.Configuration)))
            cautions.Add(Cautions.Of(exam, same));
        // Where a side's tries had nb run another way than the exam names (a host shakedown beside tries made in the runner's container).
        foreach (var other in (otherRunner ?? []).Where(o => inIt.Contains(o.Configuration)))
            cautions.Add(Cautions.Of(exam, other));
        // Where a side's tries did not all begin from the same workspace: a difference may come from where they started.
        foreach (var spread in (starts?.Spread ?? []).Where(u => inIt.Contains(u.Configuration)))
            cautions.Add(Cautions.Of(exam, spread));
        var verdict = compared.Count == 0 ? "nothing_to_compare" : reverses ? Reverses : (pooled?.Held ?? compared[0].Held!).Direction;
        // The fixed four, as the one reading there is: across the scenarios, or in the one compared.
        Measure?[] four = pooled is not null ? [pooled.Held, pooled.Quality, pooled.ToolCalls, pooled.Tokens] : compared.Count == 1 ? [compared[0].Held, compared[0].Quality, compared[0].ToolCalls, compared[0].Tokens] : [];
        var findings = Findings(four);
        // Where every counted try on both sides held every correctness check, correctness has nothing left to say: the sentence says so and leads with quality.
        var saturated = compared.Count > 0 && compared.All(c => new[] { byKey[c.Key], byKey[c.OtherKey] }.All(v => v.Rows.Where(r => r.Invalid is null).All(r => PassedOn(r, commons[c.Key]))));
        var sentence = Sentence($"{one} against {against}", cells, compared, pooled, notRun, tooFew, reverses, saturated) + Found(saturated ? findings.Where(f => f.Measure != QualityName).ToList() : findings);
        // Among several scenarios a cell only describes: its word is no test (rule 2). Marked after the reading and the verdict, which read each cell's own test to say it reverses.
        if (pooled is not null)
            cells = cells.Select(c => c with { Held = c.Held?.Describing(), ToolCalls = c.ToolCalls?.Describing(), Tokens = c.Tokens?.Describing(), Quality = c.Quality?.Describing() }).ToList();
        return new Comparison(one, against, cells, pooled, notRun, sentence + string.Concat(cautions.Select(c => " " + c.Sentence)), cautions.Count > 0 ? Cautions.Merged(exam, cautions) : null, verdict, set.Differs(one, against),
            Differences.Count(four), findings.Count > 0 ? findings : null, compared.Count > 0 ? Across(compared) : null);

        // Check by check: how often each side passed it, of the times it was asked, and which count is larger. Counts, never a test (rule 3). None without the rows.
        List<CheckCompared>? ByCheck(ConfigurationTries mine, ConfigurationTries theirs)
        {
            if (rows is null) return null;
            return Sorted((mine.Checks ?? []).Select(k => (Mine: k, Theirs: theirs.Checks?.FirstOrDefault(o => o.Check == k.Check))).Where(k => k.Theirs is not null).Select(k =>
                CheckCompared.Of(k.Mine.Check, k.Mine.Role, About(k.Mine.Check), k.Mine.Held, k.Mine.Asked, k.Theirs!.Held, k.Theirs.Asked)));
        }
        string? About(string check) => exam.Stages.Select(s => exam.ChecksFor(s).GetValueOrDefault(check)).FirstOrDefault(d => d is not null) is { } declared ? Checks.Describe(declared.Spec) : null;

        // Each check over the scenarios compared where both sides were asked it: the counts summed, and in how many scenarios it passed more often, less often or as often.
        List<CheckCompared>? Across(List<ComparedCell> compared)
        {
            if (compared.Any(c => c.ByCheck is null)) return null;
            var asked = compared.SelectMany(c => c.ByCheck!).Where(k => k.Asked > 0 && k.OtherAsked > 0).ToList();
            return Sorted(asked.Select(k => (k.Check, k.Role)).Distinct().Select(check =>
            {
                var each = asked.Where(k => k.Check == check.Check).ToList();
                return CheckCompared.Of(check.Check, check.Role, each[0].About, each.Sum(k => k.Held), each.Sum(k => k.Asked), each.Sum(k => k.OtherHeld), each.Sum(k => k.OtherAsked))
                    with { Scenarios = CountPointing.Of(each.Select(k => k.Direction)) };
            }));
        }
        // By the gap between the two sides' rates, the widest first; checks with the same gap keep the order they were declared in.
        static List<CheckCompared> Sorted(IEnumerable<CheckCompared> checks) => checks.OrderByDescending(k => k.Gap).ToList();

        // A count of a try's work (tool calls, tokens read, time): fewer is better, and it is compared only when every counted try on both sides has it.
        static List<double>? Numbers(ConfigurationTries v, Func<TryRow, double?> of) => v.Rows.Where(r => r.Invalid is null).ToList() is var counted && counted.All(r => of(r) is not null) ? counted.Select(r => of(r)!.Value).ToList() : null;
        static Measure? Fewer(ConfigurationTries mine, ConfigurationTries theirs, Func<TryRow, double?> of) => Numbers(mine, of) is { } a && Numbers(theirs, of) is { } b ? Tries.Compare(a, b, higherIsBetter: false) : null;
        static List<double> Held(ConfigurationTries v, CommonChecks common) => v.Rows.Where(r => r.Invalid is null).Select(r => (double)HeldOn(r, common)).ToList();
        static int Passed(ConfigurationTries v, CommonChecks common) => v.Rows.Count(r => r.Invalid is null && PassedOn(r, common));
        // Quality checks held: compared only where a quality check is asked of both sides.
        static List<double>? Quality(ConfigurationTries v, CommonChecks common) => (common.Same ? v.QualityChecks > 0 : common.Quality.Count > 0) ? v.Rows.Where(r => r.Invalid is null).Select(r => (double)(QualityOn(r, common) ?? 0)).ToList() : null;
        static Measure? QualityOf(ConfigurationTries mine, ConfigurationTries theirs, CommonChecks common) => Quality(mine, common) is { } a && Quality(theirs, common) is { } b ? Tries.Compare(a, b, higherIsBetter: true) : null;
    }

    const string QualityName = "quality checks held";
    /// <summary>The verdict where one scenario is confirmed better on correctness checks held and another confirmed worse (`better_here_worse_there` until answer/6).</summary>
    public const string Reverses = "reverses";

    /// <summary>Of the fixed four (checks held, quality checks held, tool calls, tokens), each confirmed apart from checks held, which the verdict is.</summary>
    static List<Finding> Findings(Measure?[] four) => four.Length == 0 ? [] : new[] { (QualityName, four[1]), ("tool calls", four[2]), ("tokens", four[3]) }
        .Where(m => m.Item2 is { Confirmed: true }).Select(m => new Finding(m.Item1, m.Item2!.Direction)).ToList();

    /// <summary>The findings as the comparison's sentence ends: each measure and its word.</summary>
    static string Found(List<Finding> findings) => findings.Count == 0 ? "" : " Confirmed apart from that: " + string.Join("; ", findings.Select(f => $"{f.Measure} {f.Assessment}")) + ".";

    /// <summary>A cell's scenario as a sentence names it; an exam with one has no name for it.</summary>
    static string Place(string? scenario) => scenario ?? "the one scenario";

    /// <summary>The comparison in a sentence that says its scope: what was found, in which scenarios, and which were not run.</summary>
    /// <summary>
    /// What a clean gate says (project/plans/correctness-as-a-gate.md): none failed in so many tries, which is not never. The
    /// side with fewer tries bounds it: the failure rate that would still give no failure in n tries one time in twenty, 1 − 0.05^(1/n)
    /// (about 3/n), said as one time in so many. Four tries allow a side that fails about half the time; about thirty, one in ten.
    /// </summary>
    internal static string NoFailureSeen(int tries, int otherTries)
    {
        var n = Math.Min(tries, otherTries);
        var times = (int)Math.Round(1 / (1 - Math.Pow(Alpha, 1.0 / n)));
        return $"No try failed, in {(tries == otherTries ? $"{tries} a side" : $"{tries} and {otherTries}")}, and that many would still allow either to fail "
            + (times <= 1 ? "nearly every time." : $"as often as about 1 time in {times}.");
    }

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
                ? [("tool calls", compared[0].ToolCalls), ("tokens", compared[0].Tokens)]
                : [("tool calls", pooled?.ToolCalls), ("tokens", pooled?.Tokens)];
            string Leaning(string assessment, string word) => costs.Where(c => c.Of?.Assessment == assessment).Select(c => c.Name).ToList() is { Count: > 0 } names ? $" Leaning {word}, not confirmed: {string.Join(", ", names)}." : "";
            var said = quality is null ? null : Said(quality, QualityName, quality.Floor < Alpha, tooFew);
            return $"{name}{where}: every try on both sides held every correctness check, so correctness does not tell them apart. "
                + NoFailureSeen(compared.Sum(c => c.Tries), compared.Sum(c => c.OtherTries)) + " "
                + (said is null ? "No quality check was asked of both." : char.ToUpperInvariant(said[0]) + said[1..] + ".")
                + Leaning("leans_worse", "worse") + Leaning("leans_better", "better") + gaps;
        }
        if (pooled is null)
        {
            var only = compared[0];
            return $"{name}{(only.Scenario is not null ? $", in {only.Scenario}" : "")}: {Passing(only.Passed)}{Said(only.Held!, "correctness checks held", only.Held!.Floor < Alpha, tooFew)}.{gaps}";
        }
        var asOne = $"read as one, {Said(pooled.Held, "correctness checks held", pooled.CanConfirm, tooFew)}";
        if (reverses)
        {
            string Confirmed(string direction) => string.Join(", ", compared.Where(c => c.Held!.Confirmed && c.Held.Direction == direction).Select(c => $"{Place(c.Scenario)} (p = {P(c.Held!.P)})"));
            return $"{name}, over {compared.Count} of {cells.Count} scenarios: {Passing(pooled.Passed)}reverses on correctness checks held, confirmed better in {Confirmed("better")} and confirmed worse in {Confirmed("worse")}. "
                + $"Opposite differences cancel when {char.ToLowerInvariant(asOne[0])}{asOne[1..]}.{gaps}";
        }
        return $"{name}, over {compared.Count} of {cells.Count} scenarios: {Passing(pooled.Passed)}{asOne}; by scenario, {Points(pooled.Held.Pointing!)}.{gaps}";
    }

    /// <summary>Tries that passed on each side, which a sentence leads with (project/plans/correctness-as-a-gate.md, the user, 2026-12-19): a yes or no a try at a time, before the sum the test reads.</summary>
    static string Passing(PassedTries? p) => p is null ? "" : $"{p.Passed} of {p.Tries} tries passed, against {p.OtherPassed} of {p.OtherTries}; ";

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
        return new Measure(direction, higher, lower, tied, higher + lower + tied, p, direction != Measure.NoDifference && p < Alpha) { Floor = Math.Min(1, 2 * floor), CountsFloor = MinP(strata.Select(s => (s.Mine.Count, s.Theirs.Count)).ToList()) };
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
        {
            // A configuration's endpoints over every scenario, as written: where its model calls went, beside the model it names.
            var reached = stats.Configurations.Where(o => o.Name == c.Name).SelectMany(o => o.Endpoints ?? []).GroupBy(e => e.Endpoint)
                .Select(g => (Endpoint: g.Key, Tries: g.Sum(e => e.Tries))).OrderByDescending(e => e.Tries).ThenBy(e => e.Endpoint, StringComparer.Ordinal).ToList();
            var went = reached.Count == 0 ? "" : $"; its model calls went to {string.Join(", ", reached.Select(e => $"`{e.Endpoint}` ({e.Tries} {(e.Tries == 1 ? "try" : "tries")})"))}";
            md.AppendLine($"- **{c.Name}**: {c.Says}{went}{(c.Note is null ? "" : $". {c.Note}")}");
        }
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
                // A scenario's row describes: which way, and the pairings (rule 2). The test is the reading across them, the last row.
                md.AppendLine($"| Scenario | Tries | {c.Against}'s tries | Checks held | Quality checks held | Tool calls | Tokens |").AppendLine("|---|---|---|---|---|---|---|");
                foreach (var cell in c.Cells)
                    md.AppendLine(cell.State == "compared"
                        ? $"| {Place(cell.Scenario)} | {cell.Tries} | {cell.OtherTries} | {Ahead(cell.Held)} | {(cell.Quality is null ? "none asked" : Ahead(cell.Quality))} | {Ahead(cell.ToolCalls)} | {Ahead(cell.Tokens)} |"
                        : $"| {Place(cell.Scenario)} | {cell.Tries} | {cell.OtherTries} | **not run** | | | |");
                if (c.Pooled is { } pooled)
                    md.AppendLine($"| read as one ({pooled.Covered} of {pooled.Of}) | | | {Tested(pooled.Held)} | {(pooled.Quality is null ? "none asked" : Tested(pooled.Quality))} | {Tested(pooled.ToolCalls)} | {Tested(pooled.Tokens)} |");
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
        // The sections above open with a blank line rather than close with one, so the last may end on its list.
        if (!md.ToString().EndsWith("\n\n", StringComparison.Ordinal)) md.AppendLine();
        md.AppendLine("## How this was counted").AppendLine().AppendLine(stats.Methods);
        return md.ToString();

        static string Ahead(Measure? m) => m is null ? "not read" : $"{m.Direction.Replace('_', ' ')} ({m.Higher} higher, {m.Lower} lower, {m.Tied} tied)";
        static string Tested(Measure? m) => m is null ? "not read" : $"{m.Assessment!.Replace('_', ' ')}, p = {P(m.P)}";
        static string Range(Spread? s) => s is null ? "not read" : s.Min == s.Max ? Num(s.Min) : $"{Num(s.Min)} to {Num(s.Max)} (median {Num(s.Median)})";
        static string Num(double x) => x.ToString("0.##", CultureInfo.InvariantCulture);
    }
}
