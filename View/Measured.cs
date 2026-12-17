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

    /// <summary>The same with each try's id by its number, which is its address here.</summary>
    public static (Reported? Report, string? Problem) Report(string root, P.Exam exam) => Asked(() =>
    {
        var current = P.Bank.Select(root, exam).Current;
        var problems = new List<P.Problem>();
        var predictions = P.Predictions.Load(root, exam, problems);
        if (problems.Count > 0) throw new P.AuspexException(string.Join("\n", problems));
        var stats = P.Configurations.Compute(root, exam, current, P.Bank.Of(root, exam), P.Results.Collect(root, exam, current), null, predictions);
        var ids = current.Select(a => (a.Configuration, a.TryNumber, Id: a.Entry.IdOf(a.Configuration, a.TryNumber))).Where(a => a.Id is not null).Distinct().ToDictionary(a => (a.Configuration, a.TryNumber), a => a.Id!);
        return new Reported(stats, ids);
    });

    /// <summary>The ids of the exam's practice tries (`auspex run --practice`): tries made to be read, which no configuration counts.</summary>
    public static (HashSet<string>? Ids, string? Problem) Practice(string root, P.Exam exam) =>
        Asked(() => P.Bank.Practice(root, exam).Select(a => a.Try).ToHashSet());

    /// <summary>
    /// What a try is that no number counts, for its Stage page to say: practice (`auspex run --practice`), and Stale with
    /// what moved since it was made (`Bank.Stale`, as `auspex list` says it). Both are null for a counted try.
    /// </summary>
    public static Uncounted? Standing(string root, P.Exam exam, string tryId, string stage) =>
        Asked(() => P.Bank.All(root, exam).FirstOrDefault(a => a.Try == tryId && a.Stage == stage) is { } a
            ? new Uncounted(a.Practice, a.Practice || a.Orphaned ? null : P.Bank.Stale(exam, a)) : null).Answer;

    public sealed record Uncounted(bool Practice, string? Stale);

    /// <summary>The exam's lost tries with why each was lost (`auspex tries` says the same): in no number, and readable as far as each left a record.</summary>
    public static (List<P.LostLine>? Lost, string? Problem) Lost(string root, P.Exam exam) => Asked(() => P.TryList.LostOf(root, exam));

    public sealed record Reported(P.ConfigurationsFile Stats, Dictionary<(string Configuration, int Try), string> TryIds);

    static (T? Answer, string? Problem) Asked<T>(Func<T> ask) where T : class
    {
        try { return (ask(), null); }
        catch (Exception e) when (e is P.AuspexException or IOException or JsonException or UnauthorizedAccessException) { return (null, e.Message); }
    }

    public static string PValue(double p) => p < 0.001 ? "<0.001" : p.ToString("0.###", CultureInfo.InvariantCulture);
}
