using System.Globalization;
using System.Text.Json;
using P = Auspex;

namespace Auspex.View;

/// <summary>
/// What only auspex may work out, asked of auspex's own code: an exam's configurations, where
/// it has tries (coverage), and one configuration against another (a comparison). The viewer renders these and computes none
/// of them, so a number on a page is the number `auspex compare` gives (auspex's plans/whole-configurations.md). Nothing here calls a model: a hosted viewer has no key, and needs none.
/// </summary>
static class Measured
{
    /// <summary>The exam as auspex loads it; otherwise why not, in auspex's words.</summary>
    public static (P.Exam? Exam, string? Problem) Load(string root, string id)
    {
        var problems = new List<P.Problem>();
        try
        {
            var exam = P.Exam.Load(root, id, problems);
            return exam is not null ? (exam, null) : (null, problems.Count > 0 ? string.Join("\n", problems) : "this exam does not load");
        }
        catch (Exception e) when (e is P.AuspexException or IOException or JsonException or UnauthorizedAccessException) { return (null, e.Message); }
    }

    public static (P.CoverageAnswer? Answer, string? Problem) Coverage(string root, P.Exam exam, string? asOf) =>
        Asked(() => P.Answers.Coverage(root, exam, asOf is null ? null : P.Answers.ParseAsOf(asOf)));

    /// <summary>A comparison by its address, as `auspex compare` writes it: `configuration` and `against` by name (against absent, what the first was made from), `scenario`, `as_of`.</summary>
    public static (P.ComparisonAnswer? Answer, string? Problem) Compare(string root, P.Exam exam, Func<string, string?> query, bool now = false) => Asked(() =>
    {
        DateTime? asOf = now || query("as_of") is not { Length: > 0 } text ? null : P.Answers.ParseAsOf(text);
        if (query("configuration") is not { Length: > 0 } asked) throw new P.AuspexException("a comparison names two configurations: ?configuration=<name>&against=<name>");
        var scenario = query("scenario") is { Length: > 0 } place ? place : null;
        if (scenario is not null && exam.Scenarios.All(s => s.Id != scenario)) throw new P.AuspexException($"'{scenario}' is not a scenario of this exam");
        return P.Answers.Compare(root, exam, asked, query("against") is { Length: > 0 } other ? other : null, scenario, asOf);
    });

    /// <summary>
    /// An exam's report as `auspex report` computes it, from the bank as it is now: its configurations with their
    /// tries, its stages and each check's role, its predictions and how each change came out, what is lost.
    /// </summary>
    public static (P.ConfigurationsFile? Stats, string? Problem) Stats(string root, P.Exam exam) => Report(root, exam) is var (report, problem) ? (report?.Stats, problem) : default;

    /// <summary>The same with what recurs as friction in each configuration's tries, and each try's id by its number, which is its address here.</summary>
    public static (Reported? Report, string? Problem) Report(string root, P.Exam exam) => Asked(() =>
    {
        var current = P.Bank.Select(root, exam).Current;
        var problems = new List<P.Problem>();
        var predictions = P.Predictions.Load(root, exam, problems);
        if (problems.Count > 0) throw new P.AuspexException(string.Join("\n", problems));
        var (stats, friction) = P.Configurations.Compute(root, exam, current, P.Bank.Of(root, exam), P.Results.Collect(root, exam, current), null, predictions);
        var ids = current.Select(a => (a.Configuration, a.TryNumber, Id: a.Entry.IdOf(a.Configuration, a.TryNumber))).Where(a => a.Id is not null).Distinct().ToDictionary(a => (a.Configuration, a.TryNumber), a => a.Id!);
        return new Reported(stats, friction, ids);
    });

    /// <summary>The ids of the exam's practice tries (`auspex run --practice`): tries made to be read, which no configuration counts.</summary>
    public static (HashSet<string>? Ids, string? Problem) Practice(string root, P.Exam exam) =>
        Asked(() => P.Bank.Practice(root, exam).Select(a => a.Try).ToHashSet());

    /// <summary>One stale try: its id, the configuration it ran as (the unit's key), and what moved since it was made, in auspex's words.</summary>
    public sealed record StaleTry(string Try, string Configuration, string Why);

    /// <summary>The exam's stale tries, as auspex's bank says them: every try with an attempt that no longer matches what the exam is now.</summary>
    public static (List<StaleTry>? Tries, string? Problem) Stale(string root, P.Exam exam) =>
        Asked(() => P.Bank.Of(root, exam).Select(a => (a, Why: P.Bank.Stale(exam, a))).Where(x => x.Why is not null)
            .GroupBy(x => x.a.Try).Select(g => new StaleTry(g.Key, g.First().a.Configuration, g.First().Why!)).ToList());

    /// <summary>What has moved under an exam's Analysis since it was stamped, read by auspex from the stamp's pins.</summary>
    public static (P.AnalysisMoved? Moved, string? Problem) AnalysisMoved(string root, P.Exam exam, P.AnalysisStamp stamp, string markdown) =>
        Asked(() => P.Analysis.Moved(root, exam, stamp, markdown));

    public sealed record Reported(P.ConfigurationsFile Stats, P.FrictionRollup Friction, Dictionary<(string Configuration, int Try), string> TryIds);

    static (T? Answer, string? Problem) Asked<T>(Func<T> ask) where T : class
    {
        try { return (ask(), null); }
        catch (Exception e) when (e is P.AuspexException or IOException or JsonException or UnauthorizedAccessException) { return (null, e.Message); }
    }

    public static string PValue(double p) => p < 0.001 ? "<0.001" : p.ToString("0.###", CultureInfo.InvariantCulture);
}
