using System.Globalization;

namespace Auspex;

// What auspex answers when asked (plans/axes-build.md, slice 3c; plans/axes.md, decision 17). Auspex does no decision
// support: an agent makes the recommendation, and these two queries are what it is given. So an answer is only what
// was measured, worked out by the report's own code (Configurations.Compare) and nowhere else, and it carries what a
// reader needs to not say more than that: its scope, what was not run, when the tries were made, what so few tries
// could have shown, what moved together, and an address for every number. JSON on standard output.

/// <summary>One try behind a number: its id, when it was made, what it held, and where it is (the viewer's address, and the bank's directory for whoever has the files).</summary>
record TryAddress(string Id, string Made, int Held, int Of, string? Invalid, string Address, string Path, int? ToolCalls = null, long? Tokens = null, long? DurationMs = null, int? QualityHeld = null, int? QualityAsked = null)
{
    /// <summary>
    /// What its checks answered, by name, wherever the answer is worth a look: every check that did not pass (failed, or
    /// decided nothing), whatever its role, and every observation with its answer, since an observation has no preferred
    /// one. A check that passed and has a role, or did not apply, is left out. So a reader gets from a check to its tries,
    /// and to the try that failed differently from the rest, without opening a file. Null when no stage of the try is graded.
    /// </summary>
    public List<TryCheck>? Checks { get; init; }
}

/// <summary>One check's answer in one stage of a try: its role, the verdict, and the reason the verdict gave.</summary>
record TryCheck(string Stage, string Check, string Role, string Result, string? Reason);

/// <summary>One side of a cell: the configuration by name, what it says in words (derived, never typed), its page, and its counted tries.</summary>
record SideAnswer(string Name, string Says, string Address, List<TryAddress> Tries);

/// <summary>
/// One scenario of a comparison (null in an exam with one), with the stages a try goes through there, which both sides
/// were asked alike. State is compared, or which side has no counted try. CouldConfirm and SmallestP say what these
/// counts of tries could have shown at best.
/// </summary>
record CellAnswer(string? Scenario, List<string> Stages, string State, SideAnswer Configuration, SideAnswer Against, Measure? Held, bool CouldConfirm, double SmallestP, List<CheckHeld>? Checks = null,
    Measure? ToolCalls = null, Measure? Tokens = null,
    List<CheckCompared>? ByCheck = null, List<StageCompared>? ByStage = null, StartDiffers? StartDiffers = null, string? StartNotCompared = null)
{
    public Measure? Quality { get; init; }
    /// <summary>How many counted tries on each side passed; null unless compared.</summary>
    public PassedTries? Passed { get; init; }
}

/// <summary>
/// One check, both sides: how often it held of the times it was asked, in one scenario or summed over the scenarios
/// compared where both were asked it, and which count is larger as a share of its asked: more_often, less_often or
/// as_often. It says where a difference in a sum sits and is never a test (rule 3 of plans/reading-across-scenarios.md):
/// no p, no confirmed, no better or worse. Scenarios, over several, is in how many each way.
/// </summary>
record CheckCompared(string Check, string Role, string? About, int Held, int Asked, int OtherHeld, int OtherAsked, string Direction)
{
    public const string MoreOften = "more_often", LessOften = "less_often", AsOften = "as_often";

    public CountPointing? Scenarios { get; init; }

    /// <summary>How far apart the two sides' shares are, for sorting; in no file.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public double Gap => Math.Abs((Asked == 0 ? 0 : (double)Held / Asked) - (OtherAsked == 0 ? 0 : (double)OtherHeld / OtherAsked));

    public static CheckCompared Of(string check, string role, string? about, int held, int asked, int otherHeld, int otherAsked) =>
        new(check, role, about, held, asked, otherHeld, otherAsked, ((long)held * otherAsked).CompareTo((long)otherHeld * asked) switch { > 0 => MoreOften, < 0 => LessOften, _ => AsOften });
}


/// <summary>
/// One stage in one scenario, each side as the configuration's page has it. Tallies only: a stage is not tested, since an
/// author would grow the family of tests by adding one (rule 3 of plans/reading-across-scenarios.md). A side is null
/// where the stage does not apply in it.
/// </summary>
record StageCompared(string Stage, StageTally? Configuration, StageTally? Against);

/// <summary>One correctness check in one setting: in how many of each side's counted tries it held. Counts only; no test is made of one check.</summary>
record CheckHeld(string Stage, string Check, string? About, int Held, int Tries, int Against, int AgainstTries);

/// <summary>When each side's tries were made, and how far apart the two sides are (between the middle try of each).</summary>
record Timing(string? First, string? Last, string? AgainstFirst, string? AgainstLast, double? DaysApart, string? Note);

/// <summary>What so few tries could have shown, read as one or in the single setting compared.</summary>
record Power(bool CouldConfirm, double SmallestP, string Note);

/// <summary>
/// `auspex compare` (answer/3): one configuration against another, by name. Differs is what the two say differently,
/// from their definitions; a cell says where their starting workspaces differed. Scenario is set when the comparison was
/// held to one. Verdict is the one reading there is; Confirmed is absent when there is none.
/// </summary>
record ComparisonAnswer(string Schema, string Exam, string AsOf, string Address, string Configuration, string Against, string? Scenario, List<string> Differs,
    string Verdict, bool? Confirmed, string Sentence, List<CellAnswer> Cells, Pooled? ReadAsOne, List<string> NotRun, Power? Power, Timing Timing,
    List<Caution> Cautions, List<string> OtherComparisons, int TriesSince, string Methods, List<PredictionReport>? Predictions = null, Differences? ConfirmedDifferences = null, List<Finding>? Findings = null,
    List<CheckCompared>? ByCheck = null);

/// <summary>`auspex compare --label` (answer/3): each configuration carrying the label against the exam's baseline. The label only selects; no number is taken across the answers.</summary>
record ComparisonsAnswer(string Schema, string Exam, List<string> Label, List<ComparisonAnswer> Comparisons, List<string> NotCompared);

/// <summary>One configuration in one scenario as `coverage` lists it: what it was made from, its labels, what it says, and its tries.</summary>
record CoverageRow(string Configuration, string? Scenario, string? From, Dictionary<string, List<string>> Labels, string Says, int Tries, int Wanted, int Lost, int Stale,
    string? First, string? Last, double? DaysSinceLast, BuiltEntry? Built, string Address, int NotGraded = 0, RetiredMark? Retired = null);

/// <summary>`auspex coverage` (answer/3): the exam's configurations by scenario with the tries each has, and each label key with its values and how many configurations carry each.</summary>
record CoverageAnswer(string Schema, string Exam, string AsOf, string Address, List<CoverageRow> Configurations, Dictionary<string, Dictionary<string, int>> Labels, int Stale, string Methods, string? Baseline = null);

static class Answers
{
    public const string Schema = "answer/6";
    const double Alpha = 0.05;

    /// <summary>When a try was made, from its id (yyyyMMdd-HHmm-xxxx, UTC): the one time every try carries without opening it.</summary>
    public static DateTime? MadeAt(string? tryId) =>
        tryId is { Length: >= 13 } && DateTime.TryParseExact(tryId[..13], "yyyyMMdd-HHmm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var t) ? t : null;

    public static string Iso(DateTime t) => t.ToString("yyyy-MM-dd'T'HH:mm'Z'", CultureInfo.InvariantCulture);

    /// <summary>--as-of as given: a date or a date and time, read as UTC. A date alone is the end of that day.</summary>
    public static DateTime ParseAsOf(string text)
    {
        var styles = DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal;
        if (DateTime.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, styles, out var day)) return day.AddDays(1).AddMinutes(-1);
        if (DateTime.TryParseExact(text, ["yyyy-MM-dd'T'HH:mm'Z'", "yyyy-MM-dd'T'HH:mm", "yyyy-MM-dd'T'HH:mm:ss'Z'"], CultureInfo.InvariantCulture, styles, out var time)) return time;
        throw new AuspexException($"--as-of {text}: expects a date (2026-11-24) or a time in UTC (2026-11-24T21:05Z), as an answer's as_of gives it");
    }

    static string Encoded(string s) => Uri.EscapeDataString(s);
    /// <summary>A configuration's page by its name, the scenario beside it: a unit's key is never in an address.</summary>
    static string ConfigurationAddress(Exam exam, string key) => Scenarios.Split(key) is var (name, scenario)
        ? $"/{exam.Id}/configuration/{Encoded(name)}" + (scenario is null ? "" : $"?scenario={Encoded(scenario)}") : "";
    /// <summary>What a try's checks answered wherever it is worth a look (<see cref="TryAddress.Checks"/>), from the rows of its stages; null when none is graded.</summary>
    internal static List<TryCheck>? TryChecksOf(Exam exam, string key, IEnumerable<ResultRow> ofTry)
    {
        var graded = ofTry.Where(r => r.Checks is not null).ToList();
        if (graded.Count == 0) return null;
        return exam.StagesOf(key).SelectMany(s => graded.Where(r => r.Stage == s.Id).SelectMany(r => r.Checks!
            .Select(c => (Name: c.Key, Result: c.Value, Role: exam.RoleOf(c.Key)))
            .Where(c => c.Result != Verdict.NotApplicable && (c.Result != Verdict.Pass || c.Role == Roles.Observation))
            .OrderBy(c => c.Name, StringComparer.Ordinal)
            .Select(c => new TryCheck(s.Id!, c.Name, c.Role, c.Result, r.Reasons?.GetValueOrDefault(c.Name))))).ToList();
    }

    static string TryPath(string root, Exam exam, string id) => Path.GetRelativePath(root, Layout.Try(root, exam.Id, id)).Replace('\\', '/');

    /// <summary>The current tries as of a time, each stage with the id of its try.</summary>
    static List<(BankAttempt Attempt, string Id, DateTime Made)> Timed(List<BankAttempt> current) =>
        current.Select(a => (a, Id: a.Entry.IdOf(a.Configuration, a.TryNumber))).Where(x => MadeAt(x.Id) is not null).Select(x => (x.a, x.Id!, MadeAt(x.Id)!.Value)).ToList();

    /// <summary>
    /// One configuration against another, by name; against defaults to the exam's baseline. In each scenario,
    /// or only the one given.
    /// </summary>
    public static ComparisonAnswer Compare(string root, Exam exam, string one, string? against, string? scenario, DateTime? asOf)
    {
        var set = exam.Configurations;
        string Known(string name) => set.Wholes.ContainsKey(name) ? name
            : throw new AuspexException($"{name}: not a configuration of exam '{exam.Id}' ({string.Join(", ", set.Names)})");
        one = Known(one);
        against = against is not null ? Known(against)
            : exam.Baseline is null ? throw new AuspexException($"exam '{exam.Id}' names no baseline, so there is nothing {one} is compared with by default: say which, `auspex compare {exam.Id} {one} <other>` ({string.Join(", ", set.Names.Where(n => n != one))}), or name one as \"baseline\" in exam.json")
            : exam.Baseline == one ? throw new AuspexException($"{one} is the baseline of exam '{exam.Id}', which the others are compared with: say which, `auspex compare {exam.Id} {one} <other>` ({string.Join(", ", set.Names.Where(n => n != one))})")
            : exam.Baseline;
        if (against == one) throw new AuspexException($"{one} against itself: there is nothing to compare");
        var now = DateTime.UtcNow;
        var at = asOf ?? now;

        var all = Timed(Bank.Select(root, exam).Current);
        var then = all.Where(x => x.Made <= at).ToList();
        var current = then.Select(x => x.Attempt).ToList();
        var rows = Results.Collect(root, exam, current);
        var tries = Tries.Compute(root, exam, current, Bank.Of(root, exam), rows);
        var byKey = tries.Configurations.ToDictionary(v => v.Id);
        var moves = Standard.Moves(root, exam, current);
        var comparison = Configurations.Compare(exam, byKey, one, against, scenario, moves, Uncommitted.Of(exam, current), Starts.Read(root, exam, current), Kept.Of(exam, current), OtherRunner.Of(exam, current), rows, Errored.Of(root, exam, current), AgentErrorTries.Of(rows, current));

        // Both sides under the checks as they are now. A try with no grade, or one graded only under earlier checks, is not yet graded;
        // the rest of the exam may stay that way, and this comparison may not.
        var keys = comparison.Cells.SelectMany(c => new[] { c.Key, c.OtherKey }).ToHashSet();
        var ungraded = current.Count(a => keys.Contains(a.Configuration) && a.Status == AttemptStatus.Completed && !Standard.Current(exam, exam.StageOf(a.Stage), a.Dir(root)));
        if (ungraded > 0) throw new AuspexException($"{ungraded} stage{(ungraded == 1 ? "" : "s")} of the tries in this comparison {(ungraded == 1 ? "is" : "are")} not yet graded under the checks as they are now, and an ungraded try would read as one that held nothing: run `auspex grade {exam.Id}` first");

        var ids = then.GroupBy(x => (x.Attempt.Configuration, x.Attempt.TryNumber)).ToDictionary(g => g.Key, g => g.First().Id);
        List<TryCheck>? ChecksOfTry(string key, int n) => TryChecksOf(exam, key, rows.Where(r => r.Configuration == key && r.TryNumber == n));
        SideAnswer Side(string key)
        {
            var name = Scenarios.Split(key).Configuration;
            var made = byKey.GetValueOrDefault(key)?.Rows.Where(r => ids.ContainsKey((key, r.N))).Select(r => (Row: r, Id: ids[(key, r.N)])).ToList() ?? [];
            return new SideAnswer(name, set.Says(name), ConfigurationAddress(exam, key),
                made.Select(m => new TryAddress(m.Id, Iso(MadeAt(m.Id)!.Value), m.Row.Held, m.Row.Of, m.Row.Invalid, $"/{exam.Id}/try/{m.Id}", TryPath(root, exam, m.Id), m.Row.ToolCalls, m.Row.TokensIn, m.Row.DurationMs, m.Row.QualityHeld, m.Row.QualityAsked) { Checks = ChecksOfTry(key, m.Row.N) }).ToList());
        }
        // Which check: in how many of each side's counted tries each correctness check held. Counts, so a reader can see where a difference sits.
        List<CheckHeld>? ChecksOf(ComparedCell c)
        {
            if (c.State != "compared") return null;
            List<int> Counted(string key) => byKey[key].Rows.Where(r => r.Invalid is null).Select(r => r.N).ToList();
            int Held(string key, List<int> ns, string stage, string check) => rows.Count(r => r.Configuration == key && ns.Contains(r.TryNumber) && r.Stage == stage && r.Checks?.GetValueOrDefault(check) == Verdict.Pass);
            var (mineNs, theirNs) = (Counted(c.Key), Counted(c.OtherKey));
            return exam.StagesOf(c.Key).SelectMany(s => Standard.PassIn(exam, s, c.Key).Select(check =>
                new CheckHeld(s.Id!, check, exam.ChecksFor(s).GetValueOrDefault(check) is { } declared ? Checks.Describe(declared.Spec) : null, Held(c.Key, mineNs, s.Id!, check), mineNs.Count, Held(c.OtherKey, theirNs, s.Id!, check), theirNs.Count))).ToList();
        }
        // Check by check as the comparison has it; stage by stage, each side as its configuration's page has it.
        List<CheckCompared>? ByCheck(ComparedCell c) => c.ByCheck;
        List<StageCompared>? ByStage(ComparedCell c)
        {
            if (c.State != "compared") return null;
            var (mine, theirs) = (byKey[c.Key], byKey[c.OtherKey]);
            return mine.Stages.Select(s => s.Id).Union(theirs.Stages.Select(s => s.Id)).Select(id => new StageCompared(id, mine.Stages.FirstOrDefault(s => s.Id == id), theirs.Stages.FirstOrDefault(s => s.Id == id))).ToList();
        }
        var cells = comparison.Cells.Select(c => new CellAnswer(c.Scenario, exam.StagesOf(c.Key).Select(s => s.Id!).ToList(), c.State, Side(c.Key), Side(c.OtherKey), c.Held,
            (c.Held?.Floor ?? Tries.MinP(c.Tries, c.OtherTries)) < Alpha, c.Held?.Floor ?? Tries.MinP(c.Tries, c.OtherTries), ChecksOf(c), c.ToolCalls, c.Tokens,
            ByCheck(c), ByStage(c), c.StartDiffers, c.StartNotCompared) { Quality = c.Quality, Passed = c.Passed }).ToList();

        // What these counts of tries could have shown at best. A difference not confirmed is not a difference shown to be absent.
        var compared = cells.Where(c => c.State == "compared").ToList();
        Power? power = null;
        if (compared.Count > 0)
        {
            var counts = compared.Select(c => (c.Configuration.Tries.Count(t => t.Invalid is null), c.Against.Tries.Count(t => t.Invalid is null))).ToList();
            var smallest = comparison.Pooled is not null ? comparison.Pooled.Held.Floor : compared.Min(c => c.SmallestP);
            // Enough tries, and still no difference could be confirmed: then it is because they came out alike.
            var alike = smallest >= Alpha && (comparison.Pooled is not null ? Configurations.MinP(counts) : counts.Min(c => Tries.MinP(c.Item1, c.Item2))) < Alpha;
            power = new Power(smallest < Alpha, smallest, smallest < Alpha
                ? $"{(comparison.Pooled is not null ? "Read as one, these" : "These")} counts of tries could confirm a difference only if nearly every try on one side beat nearly every try on the other (the smallest p their correctness checks held can give is {P(smallest)}). A smaller difference would not be confirmed, and is not shown to be absent."
                : alike ? $"These tries cannot confirm any difference: too many of them held the same number of correctness checks, so the smallest p they can give, however they fell between the two sides, is {P(smallest)}. \"No difference seen\" or \"not confirmed\" here says nothing about whether there is a difference"
                : $"These counts of tries cannot confirm any difference, however large: the smallest p they can give is {P(smallest)}. \"No difference seen\" or \"not confirmed\" here says nothing about whether there is a difference.");
        }
        var verdict = comparison.Verdict ?? "nothing_to_compare";
        var decided = comparison.Pooled?.Held ?? (compared.Count == 1 ? compared[0].Held : null);

        // When: a comparison's two sides are often made at different times, and a hosted model or the machine may have changed between.
        var (mine, theirs) = (compared.SelectMany(c => c.Configuration.Tries).Select(t => MadeAt(t.Id)!.Value).Order().ToList(), compared.SelectMany(c => c.Against.Tries).Select(t => MadeAt(t.Id)!.Value).Order().ToList());
        double? apart = mine.Count > 0 && theirs.Count > 0 ? Math.Round(Math.Abs((mine[mine.Count / 2] - theirs[theirs.Count / 2]).TotalDays), 1) : null;
        var timing = new Timing(mine.Count > 0 ? Iso(mine[0]) : null, mine.Count > 0 ? Iso(mine[^1]) : null, theirs.Count > 0 ? Iso(theirs[0]) : null, theirs.Count > 0 ? Iso(theirs[^1]) : null, apart,
            apart >= 1 ? $"The two sides were made about {apart.Value.ToString("0.#", CultureInfo.InvariantCulture)} days apart. A hosted model, the agent or the machine may have changed between them, and that would read as a difference between the configurations." : null);

        var cautions = new List<Caution>(comparison.Cautions ?? []);
        if (timing.Note is not null) cautions.Add(new Caution(Caution.Apart, $"about {timing.DaysApart!.Value.ToString("0.#", CultureInfo.InvariantCulture)} days apart", timing.Note));
        if (power is { CouldConfirm: false }) cautions.Add(new Caution(Caution.TooFew, "too few tries", power.Note));

        // How many comparisons the exam's report holds beside this one: asked for one at a time, some will look confirmed by chance.
        var others = set.Wholes.Values.Where(w => exam.Baseline is { } b && w.Name != b && !(w.Name == one && against == b))
            .Where(w => Configurations.Compare(exam, byKey, w.Name, exam.Baseline!).Cells.Any(c => c.State == "compared")).Select(w => $"{w.Name} against {exam.Baseline}").ToList();
        if (others.Count > 0) cautions.Add(new Caution(Caution.OtherComparisons, $"{others.Count} other comparison{(others.Count == 1 ? "" : "s")}", $"The exam's report holds {others.Count} other comparison{(others.Count == 1 ? "" : "s")} with tries on both sides ({string.Join("; ", others)}). At p < 0.05 about one in twenty comparisons of things that do not differ is confirmed by chance."));

        var since = asOf is null ? 0 : all.Where(x => x.Made > at && keys.Contains(x.Attempt.Configuration)).Select(x => x.Id).Distinct().Count();
        // Two configurations may differ in several things at once: the answer says in which, and not which of them made a difference.
        if (comparison.Differs is { Count: > 1 } several)
            cautions.Add(new Caution(Caution.DiffersInSeveral, $"{several.Count} things", $"The two differ in {several.Count} things ({string.Join("; ", several)}). This does not say which of them made a difference: that takes a configuration that changes one and not the others."));
        var address = $"/{exam.Id}/compare?configuration={Encoded(one)}&against={Encoded(against)}" + (scenario is null ? "" : $"&scenario={Encoded(scenario)}") + $"&as_of={Encoded(Iso(at))}";
        // What was predicted of a configuration in this comparison, and how it came out: the predictions whose configuration is one of the value's sides.
        var problems = new List<Problem>();
        var predicted = PredictionOutcomes.Compute(root, exam, Predictions.Load(root, exam, problems).Where(c => comparison.Cells.Any(k => c.Pairs.Any(p => p.Mine.Key == k.Key))).ToList(), byKey, rows, current);
        return new ComparisonAnswer(Schema, exam.Id, Iso(at), address, one, against, scenario, comparison.Differs ?? [],
            verdict, decided?.Confirmed, comparison.Sentence, cells, comparison.Pooled, comparison.NotRun, power, timing, cautions, others, since,
            "Every number here is auspex's, worked out as its report works it out. A configuration is whole: who does the work, what it sets and the files it lays, under one name. "
            + "A try is one configuration in one scenario, run once through that scenario's stages; held is the correctness checks it held, of how many. "
            + "configuration is compared with against in each scenario, try against try (Mann-Whitney, exact two-sided p), "
            + "and the scenarios compared are read as one whichever way each points (van Elteren), each measure read as one with how many scenarios point each way (pointing) and each scenario's typical try on each side (medians, other_medians); passed counts the tries that passed on each side, in a cell and read as one, with in how many scenarios more, fewer or as many passed; it tests nothing. confirmed means p < 0.05; at the top it is of the one reading there is, "
            + "and among several scenarios a cell's measures only describe (direction and pairings; no p, confirmed or assessment), since the reading across them is the test; a comparison held to one scenario is that scenario's test. "
            + "The tests are a fixed four: correctness checks held, quality checks held, tool calls and tokens; time is not compared. "
            + "and absent when there is none (nothing compared). The verdict is reverses where one scenario is confirmed better on correctness checks held and another confirmed worse; read as one, opposite differences cancel. "
            + "differs is what the two configurations say differently, read from their definitions; start_differs in a cell is where the workspaces their tries started from differed, which was measured. "
            + "says on a side is derived from the definition, never typed. A label is what its author typed, for finding a configuration: nothing here is worked out from one. "
            + "quality on a measure's place and quality_held on a try are the quality checks it held, of quality_asked that were asked and answered: what its author prefers and does not require, compared like held and never joined with it; absent where no quality check applies. checks on a try is each check there that did not pass, whatever its role, and each observation with its answer, by stage, with the verdict's reason; a check that passed and has a role is left out. checks in a cell counts, per correctness check, the tries of each side that held it; it tests nothing. "
            + "Each caution has a kind, a fact (short, for a page's header), its sentence and, where there is one, the address of what it is about; the sentence is the whole of it. "
            + "A scenario not run is not run, never no difference. tries_since counts tries made after as_of in these configurations: the numbers are as they stood at as_of. "
            + "findings is each of the four confirmed apart from correctness checks held, which alone makes the verdict, in the one reading there is; confirmed_differences counts the four that are confirmed, of those made. "
            + "by_check, in a cell and at the top over the scenarios compared where both sides were asked it, is each check as counts: held of asked on each side, and direction more_often, less_often or as_often, which says only which share is larger and is never a test; scenarios at the top is in how many it passed more often, less often and as often; sorted by the gap, the widest first. A claim about one check is a prediction. "
            + "by_stage gives each stage's tallies on both sides, untested; both sides go through the same stages of a scenario; "
            + "In a measure, median and other_median are each side's median over its tries and change is the first less the second, as a share of the second (0.29 is 29% more); "
            + "direction is better or worse by the measure's own sense (more checks held is better; more tool calls or tokens is worse), and for a check with no preferred answer better only means more often. "
            + "assessment is the one word for a measure, read from its pairings (higher, lower, tied): better or worse when confirmed; leans_better or leans_worse when not confirmed and one side is ahead by at least half of all pairings; for anything nearer to even, too_few when these tries could have confirmed no difference however they fell (too_few_because: tries, so few that no outcome could be confirmed; alike, enough tries tied too often), and unclear when they could have. A lean describes the tries on file and is no finding. A direction of no_difference means the pairings balance: none was seen, which does not show the two are the same. "
            + "confirmed_differences counts the measures in these cells that are confirmed, of those compared; with many measures some are confirmed by chance. "
            + "A prediction's direction is what its author expected (more or less) and its measure reads like any other. "
            + "start_not_compared in a cell is why the two sides' starts could not be held against each other (a try made before starts were recorded, or a side with several), which is not a finding that they were the same. "
            + "An address opens the same thing in the viewer; path is its directory under the repository root. Nothing here recommends anything.",
            predicted.Count > 0 ? predicted : null,
            comparison.ConfirmedDifferences, comparison.Findings, comparison.ByCheck);
    }

    /// <summary>Each configuration carrying every label given, against the exam's baseline: the label only selects, and each answer stands alone.</summary>
    public static ComparisonsAnswer CompareLabelled(string root, Exam exam, List<string> labels, string? scenario, DateTime? asOf)
    {
        var chosen = exam.Configurations.Wholes.Values.Where(w => labels.All(f => Labels.Matches(w.Labels, f))).ToList();
        if (chosen.Count == 0) throw new AuspexException($"no configuration of exam '{exam.Id}' carries {string.Join(" and ", labels)}; `auspex list {exam.Id}` prints each label with its values");
        return new ComparisonsAnswer(Schema, exam.Id, labels, chosen.Where(w => exam.Baseline is { } b && w.Name != b).Select(w => Compare(root, exam, w.Name, null, scenario, asOf)).ToList(),
            chosen.Where(w => exam.Baseline is null || w.Name == exam.Baseline).Select(w => exam.Baseline is null ? $"{w.Name}: the exam names no baseline, so compared with nothing by default" : $"{w.Name}: the exam's baseline, which the others are compared with").ToList());
    }

    /// <summary>The exam's configurations by scenario, with the tries each has: where there is evidence and where there is none.</summary>
    public static CoverageAnswer Coverage(string root, Exam exam, DateTime? asOf)
    {
        var set = exam.Configurations;
        var at = asOf ?? DateTime.UtcNow;
        var bank = Bank.Of(root, exam);
        var counted = bank.Where(a => a.Counts && Bank.Stale(exam, a) is null).Select(a => (a, Id: a.Entry.IdOf(a.Configuration, a.TryNumber))).Where(x => MadeAt(x.Id) <= at)
            .GroupBy(x => x.a.Configuration).ToDictionary(g => g.Key, g => g.Select(x => x.Id!).Distinct().Order(StringComparer.Ordinal).ToList());
        var standing = Built.Stand(exam);
        var retired = Retired.Load(exam);
        var ungraded = Configurations.NotGraded(root, exam, bank.Where(a => a.Counts && Bank.Stale(exam, a) is null));
        var rows = set.Units.Select(c =>
        {
            var ids = counted.GetValueOrDefault(c.Key) ?? [];
            var times = ids.Select(id => MadeAt(id)!.Value).ToList();
            return new CoverageRow(c.Key, c.Scenario, c.Whole.From, c.Whole.Labels, set.Says(c.Name), ids.Count, exam.Tries,
                bank.Where(a => a.Lost && a.Configuration == c.Key && Bank.Stale(exam, a) is null).Select(a => a.TryNumber).Distinct().Count(),
                bank.Where(a => a.Configuration == c.Key && Bank.Stale(exam, a) is not null).Select(a => a.TryNumber).Distinct().Count(),
                times.Count > 0 ? Iso(times.Min()) : null, times.Count > 0 ? Iso(times.Max()) : null, times.Count > 0 ? Math.Round((at - times.Max()).TotalDays, 1) : null,
                standing.GetValueOrDefault(c.Key), ConfigurationAddress(exam, c.Key), ungraded.Count(u => u.Configuration == c.Key), retired.GetValueOrDefault(c.Name));
        }).ToList();
        var stale = bank.Where(a => Bank.Stale(exam, a) is not null).Select(a => a.Try).Distinct().Count();
        return new CoverageAnswer(Schema, exam.Id, Iso(at), $"/{exam.Id}", rows, Configurations.LabelCounts(exam), stale,
            "Every configuration the exam names, in every scenario, with its counted tries as they stood at as_of: tries made, wanted, lost and stale, and when the first and the last were made. "
            + "A configuration with 0 tries is not run, never no difference. The list knows only what exists: a configuration nobody wrote is not a gap it can show. "
            + "from is what a configuration was made from, which is how it is written and not what it is compared with (that is the exam's baseline); says is derived from its definition; labels are what its author typed, for finding it, "
            + "and labels at the top counts the configurations carrying each value, where a mistyped label shows as a value of one. "
            + "built is what `auspex build` measured it to add, change and remove in the starting workspace against what it was made from, absent when not built since either last changed. "
            + "retired on a configuration says it gets no new tries; the ones it has are still counted. "
            + "stale counts tries that no longer match what the exam is now; they are in no number. An address opens the same thing in the viewer. Nothing here recommends anything.", exam.Baseline);
    }

    static string P(double p) => p < 0.001 ? "<0.001" : p.ToString("0.###", CultureInfo.InvariantCulture);
}
