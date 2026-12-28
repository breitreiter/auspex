using System.Globalization;

namespace Auspex;

/// <summary>
/// One try of an exam's bank in a line, whatever became of it. State is counted, not_counted (an integrity check failed
/// or a correctness check errored: Why says which), not_graded, stale, lost or practice; a practice try that was lost is
/// lost, with Practice set. Why is the reason it is in no number, in the words the run, the stop or the report gave.
/// Held and Of are the report's, so only a current, graded try has them. The counts are over the stages that completed.
/// Checks is what `compare` gives on a try: every check that did not pass and every observation with its answer; the
/// printed line names those with a role that did not pass, since an observation has no answer to miss.
/// Address is the try's page, for a try a viewer shows; a lost or stale try has none.
/// </summary>
record TryLine(string Id, string Configuration, int N, string? Made, string State, bool Practice, string? Why,
    int? Held, int? Of, int? Turns, int? ToolCalls, Dictionary<string, int>? Kinds, long? TokensIn, long? TokensOut, double? CostUsd, long? DurationMs,
    List<TryCheck>? Checks, string? Address, string Path);

/// <summary>A lost try for a page: its id, its configuration, whether it was practice, and the stage it was lost at with the run's reason.</summary>
record LostLine(string Id, string Configuration, bool Practice, string Why);

/// <summary>`auspex tries` as JSON: every try of the exam, or of the configurations asked for, in the exam's order of configurations and then by number, which is the order they were made in.</summary>
record TriesAnswer(string Schema, string Exam, List<TryLine> Tries)
{
    public const string SchemaName = "tries/1";
}

/// <summary>
/// Every try in an exam's bank, one line each (project/plans/reading-tries.md, cut 2): the table a reader starts from,
/// practice, lost and stale tries included, since those are in no report. Nothing is computed here that the report
/// computes: whether a try counts and what it held are <see cref="Tries.Compute"/>'s, and the rest is counts off each
/// stage's trailer, summed as the report sums them.
/// </summary>
static class TryList
{
    const int WhyChars = 160;
    public const string Counted = "counted", NotCounted = "not_counted", NotGraded = "not_graded", Stale = "stale", Lost = "lost", Practice = "practice";

    public static TriesAnswer Of(string root, Exam exam, IReadOnlyCollection<string>? keys = null)
    {
        var groups = Bank.All(root, exam).Where(a => !a.Orphaned && (keys is null || keys.Contains(a.Configuration)))
            .GroupBy(a => a.Try).Select(g => g.ToList()).ToList();
        // A try is read under the exam as it is now where that means something: its configuration is declared and it is current, or practice.
        bool Declared(BankAttempt a) => exam.Assistants.Any(v => v.Id == a.Configuration);
        var stale = groups.ToDictionary(g => g[0].Try, g => g[0].Practice ? null : Bank.Stale(exam, g[0]));
        var rows = groups.ToDictionary(g => g[0].Try, g => Declared(g[0]) && stale[g[0].Try] is null
            ? Results.Collect(root, exam, g.Where(a => exam.Stages.Any(s => s.Id == a.Stage))) : []);
        var current = groups.Where(g => !g[0].Practice && !g[0].Lost && stale[g[0].Try] is null).SelectMany(g => g).ToList();
        var counted = Tries.Compute(root, exam, current, [], current.Select(a => a.Try).Distinct().SelectMany(id => rows[id]).ToList())
            .Configurations.ToDictionary(c => c.Id, c => c.Rows.ToDictionary(r => r.N));

        var lines = groups.OrderBy(g => exam.Assistants.FindIndex(v => v.Id == g[0].Configuration) is var at && at < 0 ? int.MaxValue : at).ThenBy(g => g[0].TryNumber).ThenBy(g => g[0].Try, StringComparer.Ordinal).Select(g =>
        {
            var (first, mine) = (g[0], rows[g[0].Try]);
            var row = counted.GetValueOrDefault(first.Configuration)?.GetValueOrDefault(first.TryNumber);
            var manifests = g.Select(a => System.IO.Path.Combine(a.Dir(root), Layout.ManifestFile)).Where(File.Exists).Select(Runner.ReadManifest).ToList();
            var transcripts = g.Where(a => a.Status == AttemptStatus.Completed && Transcript.Exists(a.Dir(root))).Select(a => Transcript.Read(a.Dir(root))).ToList();
            // Off each completed stage's trailer, as the report's rows are: a stale or a lost try is counted the same way.
            var trailers = transcripts.Select(t => t.Trailer).OfType<Trailer>().ToList();
            int? Sum(Func<Trailer, int?> of) => trailers.Count > 0 ? trailers.Sum(t => of(t) ?? 0) : null;
            var (state, why) = first.Lost ? (Lost, LostWhy(root, g))
                : first.Practice ? (Practice, null)
                : stale[first.Try] is { } moved ? (Stale, moved)
                : row is null || mine.Any(r => r.Status == AttemptStatus.Completed && r.Checks is null) ? (NotGraded, null)
                : row.Invalid is { } invalid ? (NotCounted, invalid)
                : (Counted, (string?)null);
            var shown = state is Counted or NotCounted or NotGraded or Practice;
            return new TryLine(first.Try, first.Configuration, first.TryNumber, Answers.MadeAt(first.Try) is { } made ? Answers.Iso(made) : null, state, first.Practice, why,
                state is Counted or NotCounted ? row!.Held : null, state is Counted or NotCounted ? row!.Of : null,
                Sum(t => t.Turns), Sum(t => t.ToolCalls),
                transcripts.Count > 0 ? transcripts.SelectMany(t => t.ToolCalls.Select(t.KindOf)).GroupBy(kind => kind ?? "unmapped").OrderBy(k => k.Key, StringComparer.Ordinal).ToDictionary(k => k.Key, k => k.Count()) : null,
                trailers.Count > 0 ? trailers.Sum(t => t.Input ?? 0) : null, trailers.Count > 0 ? trailers.Sum(t => t.Output ?? 0) : null,
                trailers.Any(t => t.CostUsd is not null) ? Math.Round(trailers.Sum(t => t.CostUsd ?? 0), 4) : null,
                manifests.Any(m => m.DurationMs is not null) ? manifests.Sum(m => m.DurationMs ?? 0) : null,
                Declared(first) ? Answers.TryChecksOf(exam, first.Configuration, mine) : null,
                shown ? $"/{exam.Id}/try/{first.Try}" : null,
                System.IO.Path.GetRelativePath(root, Layout.Try(root, exam.Id, first.Try)).Replace('\\', '/'));
        }).ToList();
        return new TriesAnswer(TriesAnswer.SchemaName, exam.Id, lines);
    }

    /// <summary>
    /// The lost tries a reader can be shown: those of a configuration as it is now, and the practice ones. Read off the
    /// manifests alone, with no transcript opened, since a page asks it on every visit.
    /// </summary>
    public static List<LostLine> LostOf(string root, Exam exam) =>
        Bank.All(root, exam).Where(a => a.Lost && !a.Orphaned && (a.Practice || Bank.Stale(exam, a) is null)).GroupBy(a => a.Try).Select(g => g.ToList())
            .OrderBy(g => exam.Assistants.FindIndex(v => v.Id == g[0].Configuration)).ThenBy(g => g[0].TryNumber)
            .Select(g => new LostLine(g[0].Try, g[0].Configuration, g[0].Practice, LostWhy(root, g))).ToList();

    /// <summary>The stage a lost try was lost at and the reason the run recorded, as the report's list of lost tries says it.</summary>
    static string LostWhy(string root, List<BankAttempt> stages)
    {
        var at = stages.FirstOrDefault(a => a.Status == AttemptStatus.Failed) ?? stages.First(a => a.Unfinished);
        var manifest = System.IO.Path.Combine(at.Dir(root), Layout.ManifestFile);
        return $"{at.Stage}: {(File.Exists(manifest) ? Runner.ReadManifest(manifest).StatusReason : null) ?? at.Status}";
    }

    /// <summary>The answer as lines: how many tries of each state, then one line a try.</summary>
    public static IEnumerable<string> Said(TriesAnswer answer)
    {
        var states = new[] { Counted, NotCounted, NotGraded, Stale, Lost, Practice };
        var tries = answer.Tries;
        yield return $"{answer.Exam}: {tries.Count} {(tries.Count == 1 ? "try" : "tries")}: "
            + string.Join(", ", states.Select(s => (State: s, N: tries.Count(t => t.State == s))).Where(x => x.N > 0).Select(x => $"{x.N} {Word(x.State)}"));
        int Width(Func<TryLine, string> of) => tries.Max(t => of(t).Length);
        var (ids, names, words) = (Width(t => t.Id), Width(t => Scenarios.Said(t.Configuration)), Width(StateSaid));
        foreach (var t in tries)
        {
            var parts = new List<string?>
            {
                t.Held is { } held ? $"held {held} of {t.Of}" : null,
                t.Turns is { } turns ? $"{turns} {(turns == 1 ? "turn" : "turns")}" : null,
                t.ToolCalls is { } calls ? $"{calls} {(calls == 1 ? "call" : "calls")}{(t.Kinds is { Count: > 0 } kinds ? $" ({string.Join(", ", kinds.Select(k => $"{k.Key} {k.Value}"))})" : "")}" : null,
                t.TokensIn is { } tokens ? $"{Compact(tokens)} in, {Compact(t.TokensOut ?? 0)} out" : null,
                t.CostUsd is { } cost ? "$" + cost.ToString("0.00", CultureInfo.InvariantCulture) : null,
                t.DurationMs is { } ms ? $"{ms / 1000}s" : null,
                t.Why is { Length: > WhyChars } why ? $"{why[..WhyChars]}…[+{why.Length - WhyChars} characters]" : t.Why,
                t.Checks?.Where(c => c.Result != Verdict.Pass && c.Role != Roles.Observation).ToList() is { Count: > 0 } missed
                    ? "not passed: " + string.Join(", ", missed.Select(c => $"{c.Stage}/{c.Check}{(c.Result == Verdict.Fail ? "" : $" ({c.Result})")}")) : null,
            };
            yield return $"{t.Id.PadRight(ids)}  {Scenarios.Said(t.Configuration).PadRight(names)}  {StateSaid(t).PadRight(words)}  {string.Join("; ", parts.OfType<string>())}".TrimEnd();
        }
    }

    static string Word(string state) => state.Replace('_', ' ');
    internal static string StateSaid(TryLine t) => t.Practice && t.State == Lost ? "lost (practice)" : Word(t.State);

    internal static string Compact(long n) => n < 1000 ? n.ToString(CultureInfo.InvariantCulture)
        : n < 1_000_000 ? (n / 1000.0).ToString(n < 10_000 ? "0.#" : "0", CultureInfo.InvariantCulture) + "k"
        : (n / 1_000_000.0).ToString("0.##", CultureInfo.InvariantCulture) + "M";
}
