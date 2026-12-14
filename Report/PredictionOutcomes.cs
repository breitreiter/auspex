using System.Globalization;

namespace Auspex;

// How each change a prediction expects came out (plans/axes-build.md, slice 6). A prediction is held to account by the
// same measure every comparison uses, try against try: the prediction's tries against those of what it is compared with.
// A miss is said as plainly as a hit, and so is a prediction that so few tries cannot settle.

/// <summary>
/// One expected change's outcome, in the words the viewer shows (the user, 2026-11-27): supported (as predicted,
/// confirmed), contradicted (the other way, confirmed), no_difference (the pairings balance: none was seen), inconclusive (a difference
/// either way that is not confirmed; Measure says which way), or not_run (a side has no graded try). Read across the
/// scenarios where the prediction names none (Measure is then read across them, with its pointing). PostHoc: the check
/// it names was first graded after some of the tries it is read on were made, so it may have been chosen for what they
/// showed, and its p flatters (rule 4 of plans/reading-across-scenarios.md): a label, never a refusal.
/// </summary>
record ChangeOutcome(string? Check, string? Metric, string Direction, string? Because, string Outcome, int Tries, int AgainstTries, Measure? Measure, bool CouldConfirm, string Sentence)
{
    public bool PostHoc { get; init; }
}

/// <summary>
/// A prediction with each change it expects held against the tries. Configuration and Against are the unit in the scenario
/// it names, or the configuration's name when it is read across every scenario (Across). PostHoc: some of its
/// configuration's tries were made before it was written, or a check it names was first graded after tries it is read on.
/// StandardChanged: the checks of one of its stages are not those it was pinned under.
/// </summary>
record PredictionReport(string Name, string Configuration, string Against, string? Note, string Written, bool PostHoc, bool StandardChanged, List<string> Labels, List<ChangeOutcome> Changes)
{
    public bool Across { get; init; }
}

static class PredictionOutcomes
{
    const double Alpha = 0.05;
    public const string Supported = "supported", Contradicted = "contradicted", NoDifference = "no_difference", Inconclusive = "inconclusive", NotRun = "not_run";

    public static List<PredictionReport> Compute(string root, Exam exam, List<Prediction> predictions, IReadOnlyDictionary<string, ConfigurationTries> byKey, List<ResultRow> rows, IEnumerable<BankAttempt> current)
    {
        var attempts = current.ToList();
        var made = attempts.Select(a => (a.Configuration, Made: Answers.MadeAt(a.Entry.IdOf(a.Configuration, a.TryNumber)), a.TryNumber)).Where(x => x.Made is not null).Distinct().ToList();
        return predictions.Select(c =>
        {
            var (name, other) = (c.Configuration.Name, c.Against.Name);
            var mineKeys = c.Pairs.Select(p => p.Mine.Key).ToHashSet();
            var labels = new List<string>();
            var written = Predictions.WrittenAt(c.Def.Written!);
            var before = made.Count(m => mineKeys.Contains(m.Configuration) && m.Made < written);
            if (before > 0) labels.Add($"Post hoc: {before} {(before == 1 ? "try" : "tries")} of {name} had been made before this prediction was written ({c.Def.Written}).");
            var moved = c.Def.Standard is { } pinned && c.Pairs.SelectMany(p => exam.StagesOf(p.Mine.Key)).Any(s => !Standard.Is(exam, s, pinned.GetValueOrDefault(s.Id!)));
            if (moved) labels.Add("The standard changed after this prediction was pinned: the checks it is held against are not the checks it was written under.");

            var outcomes = (c.Def.Changes ?? []).Select(p =>
            {
                var said = Predictions.Said(p, c);
                // Of the checks both sides are asked, as a comparison counts them.
                List<double>? Numbers(ConfigurationTries? v, string key, Configurations.CommonChecks common) => v?.Rows.Where(r => r.Invalid is null).Select(r => Number(p, r, key, rows, common)).ToList() is { } all && all.All(n => n is not null) && all.Count > 0 ? all.Select(n => n!.Value).ToList() : null;
                // Each scenario it is read in where both sides have graded tries with the number; across several, a try is ranked only against tries of its own scenario.
                var strata = c.Pairs.Select(x => (x, Common: Configurations.Common(exam, x.Mine.Key, x.Against.Key)))
                    .Select(x => (Mine: Numbers(byKey.GetValueOrDefault(x.x.Mine.Key), x.x.Mine.Key, x.Common), Theirs: Numbers(byKey.GetValueOrDefault(x.x.Against.Key), x.x.Against.Key, x.Common)))
                    .Where(x => x.Mine is not null && x.Theirs is not null).Select(x => (x.Mine!, x.Theirs!)).ToList();
                // A check written after tries it is read on: chosen, perhaps, for what they showed.
                var after = p.Check is { } named ? ChosenAfter(root, exam, named, c.Pairs.SelectMany(x => new[] { x.Mine.Key, x.Against.Key }).ToHashSet(), attempts) : 0;
                if (after > 0) labels.Add($"Post hoc: {p.Check} was first graded after {after} of the {(after == 1 ? "try" : "tries")} it is read on had been made, so it may have been chosen for what they showed.");
                if (strata.Count == 0)
                    return new ChangeOutcome(p.Check, p.Metric, p.Direction!, p.Because, NotRun, 0, 0, null, false,
                        $"Predicted {said}: not run yet (a side has no graded try{(p.Metric == "quality_held" ? ", or no quality check applies there" : "")}).") { PostHoc = after > 0 };
                var (a, b) = (strata.Sum(x => x.Item1.Count), strata.Sum(x => x.Item2.Count));
                // The measure reads as the comparison's own does: more of a check or of checks held is better, more calls or tokens worse.
                var better = p.Check is not null || p.Metric is "held" or "quality_held";
                var measure = c.Across ? Configurations.Stratified(strata, better) : Tries.Compare(strata[0].Item1, strata[0].Item2, better);
                var could = measure.Floor < Alpha;
                var enough = measure.CountsFloor < Alpha;   // the counts could; when the values cannot, it is because they are alike
                var went = measure.Direction == Measure.NoDifference ? null : (measure.Direction == "better") == better ? Predictions.More : Predictions.Less;
                // A prediction of no change can be contradicted and never supported: no difference seen is not a finding that the two are the same.
                var outcome = went is null ? NoDifference : !measure.Confirmed ? Inconclusive : went == p.Direction ? Supported : Contradicted;
                var tries = $"{a} against {b} {(a + b == 2 ? "try" : "tries")}" + (c.Across ? $" in {strata.Count} of {c.Pairs.Count} scenarios" : "");
                var strength = measure.Confirmed ? $"confirmed (p = {P(measure.P)})" : could ? $"not confirmed (p = {P(measure.P)})" : $"which {tries} {(enough ? "this much alike " : "")}cannot confirm (p = {P(measure.P)})";
                var sentence = outcome switch
                {
                    NoDifference when p.Direction == Predictions.Same => $"Predicted {said}: no difference seen in {tries}{(could || enough ? "" : ", which are too few to show one")}. That does not show the two are the same.",
                    NoDifference => $"Predicted {said}: it did not happen. No difference seen in {tries}{(could || enough ? "" : ", which are too few to show one")}.",
                    _ when p.Direction == Predictions.Same => $"Predicted {said}: it went {(went == Predictions.More ? "up" : "down")}, {strength}.",
                    _ when went == p.Direction => $"Predicted {said}: it went that way, {strength}.",
                    _ => $"Predicted {said}: it went the other way, {strength}.",
                };
                return new ChangeOutcome(p.Check, p.Metric, p.Direction!, p.Because, outcome, a, b, measure, could, sentence) { PostHoc = after > 0 };
            }).ToList();
            return new PredictionReport(c.Name, c.Key, c.AgainstKey, c.Def.Note, c.Def.Written!, before > 0 || outcomes.Any(o => o.PostHoc), moved, labels, outcomes) { Across = c.Across };
        }).ToList();
    }

    /// <summary>Of the tries of these units, how many hold a verdict of the check now and did not in their first grade: tries made before the check was written.</summary>
    static int ChosenAfter(string root, Exam exam, string check, HashSet<string> keys, List<BankAttempt> attempts) =>
        attempts.Where(x => keys.Contains(x.Configuration) && x.Status == AttemptStatus.Completed).Where(x =>
        {
            var history = Standard.History(x.Dir(root));
            return history.Count > 0 && !history[0].Checks.ContainsKey(check) && history[^1].Checks.GetValueOrDefault(check)?.Result is Verdict.Pass or Verdict.Fail;
        }).Select(x => (x.Configuration, x.TryNumber)).Distinct().Count();

    /// <summary>The number a change is about, for one try: the stages in which its check held, or the try's own count. Null when it cannot be read.</summary>
    static double? Number(ChangeDef p, TryRow row, string key, List<ResultRow> rows, Configurations.CommonChecks common) => p.Check is { } check
        ? rows.Count(r => r.Configuration == key && r.TryNumber == row.N && r.Checks?.GetValueOrDefault(check) == Verdict.Pass)
        : p.Metric switch
        {
            "held" => Configurations.HeldOn(row, common), "quality_held" => Configurations.QualityOn(row, common), "tool_calls" => row.ToolCalls, "tokens" => row.TokensIn, _ => null,
        };

    static string P(double p) => p < 0.001 ? "<0.001" : p.ToString("0.###", CultureInfo.InvariantCulture);
}
