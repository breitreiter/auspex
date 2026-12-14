using System.Globalization;
using System.Text;
using P = Auspex;
using static Auspex.View.Pages;
using static Auspex.View.ExamPage;

namespace Auspex.View;

/// <summary>
/// One configuration against another, as agreed on the canvas "Auspex: reading across Scenarios" (2026-12-13; rule 5 of
/// plans/reading-across-scenarios.md): three sections, Results, Scenarios and Checks, each a table of the same five columns
/// at the same widths, so they line up down the page: the thing, the left side's value, how it compares, the right side's
/// value, the rest. The left is the configuration, the right what it is measured against (the exam's baseline, when that
/// is one of the two), so a row reads as a sentence. Results is the one reading there is, across the scenarios compared or
/// in the one: only a word there may be confirmed, and a confirmed word carries the marker. A scenario's row only
/// describes (rule 2); a check is counts (rule 3). Every number and every word is auspex's answer to `auspex compare`
/// (Measured.cs); this page places them.
/// </summary>
static class ComparePage
{
    /// <summary>A measure of the whole try as a row of Results: its name, the reading's measure of it, how its numbers are written, what they are out of, and whether it is a cost (more and fewer, not better and worse).</summary>
    sealed record Row(string Name, Func<P.Pooled, P.Measure?> Across, Func<P.CellAnswer, P.Measure?> In, Func<double, string> Said, Func<P.TryAddress, double?> Of, Func<P.TryAddress, int?>? OutOf = null, bool Cost = false);

    static readonly Row[] Rows =
    [
        new("Checks held", p => p.Held, c => c.Held, Count, t => t.Held, t => t.Of),
        new("Quality checks held", p => p.Quality, c => c.Quality, Count, t => t.QualityHeld, t => t.QualityAsked),
        new("Tool calls", p => p.ToolCalls, c => c.ToolCalls, Count, t => t.ToolCalls, Cost: true),
        new("Tokens read", p => p.Tokens, c => c.Tokens, Tokens, t => t.Tokens, Cost: true),
    ];

    const string Grid = "c5";

    public static string Render(string root, Exam e, P.Exam exam, P.ComparisonAnswer answer, Func<string, string?> query)
    {
        var (left, right) = (answer.Configuration, answer.Against);
        var page = Open($"{left} vs {right} · {e.Id}", [("exams", "/"), (e.Id, e.Path), ($"{left} vs {right}", null)], style: "one", share: ThisPage("this comparison"));
        var compared = answer.Cells.Where(c => c.State == "compared").ToList();
        int Counted(Func<P.CellAnswer, P.SideAnswer> side) => answer.Cells.Sum(c => side(c).Tries.Count(t => t.Invalid is null));
        var (leftTries, rightTries) = (Counted(c => c.Configuration), Counted(c => c.Against));
        var made = new[] { answer.Timing.First, answer.Timing.Last, answer.Timing.AgainstFirst, answer.Timing.AgainstLast }.OfType<string>().Select(Day).Distinct().Order(StringComparer.Ordinal).ToList();
        var isBaseline = exam.Baseline == right;
        var several = answer.ReadAsOne is not null;

        page.Append("<header style=\"display:flex;flex-direction:column;gap:10px\"><span class=\"kind\">comparison</span>")
            .Append($"<h1 class=\"title\">{E(left)} vs {E(right)}</h1><dl class=\"facts\">")
            .Append(exam.Baseline is { } baseline && (baseline == left || baseline == right) ? Fact("Baseline", E(baseline)) : "")
            .Append(answer.Cells.Count > 1 || answer.Scenario is not null ? Fact("Scenarios compared", answer.Scenario is { } only ? E(only) : $"{compared.Count} of {answer.Cells.Count}") : "")
            .Append(Fact("Tries", $"{leftTries} vs {rightTries}"))
            .Append(answer.ConfirmedDifferences is { Of: > 0 } differences ? Fact("Confirmed differences", $"{differences.Confirmed} of {differences.Of}") : "")
            // What the two differ in by name; the values, which can be long (a revision, a path), are the name's title.
            .Append(answer.Differs.Count == 0 ? "" : Fact("Differs in", string.Join("; ", answer.Differs.Select(d => $"<span title=\"{E(d)}\">{E(d.Split(": ", 2)[0])}</span>"))))
            .Append(made.Count == 0 ? "" : Fact("Tries made", E(made.Count == 1 ? made[0] : $"{made[0]} to {made[^1]}")))
            .Append(query("as_of") is { Length: > 0 } ? Fact("As it stood at", E(answer.AsOf)) : "").Append("</dl>");
        // Where neither is the exam's baseline there is no given order: the same page, read from the other side.
        if (exam.Baseline != left && exam.Baseline != right)
            page.Append($"<a class=\"small\" href=\"{AnswerPages.Q($"/{e.Id}/compare", ("configuration", right), ("against", left), ("scenario", answer.Scenario))}\">Read it the other way: {E(right)} vs {E(left)}</a>");
        page.Append("</header>");
        // Auspex's cautions on this answer, each a reason to read a number with care, as the Exam's page says its own.
        foreach (var caution in answer.Cautions)
            page.Append($"<div class=\"said\"><span class=\"soft\">{E(caution)}</span></div>");
        // The address says as of when. A claim quoted last week opens on the numbers it quoted; what has been made since is one link away.
        if (answer.TriesSince > 0)
            page.Append($"<div class=\"said soft\">{answer.TriesSince} {(answer.TriesSince == 1 ? "try has" : "tries have")} been made in these configurations since. <a href=\"{AnswerPages.Q($"/{e.Id}/compare", ("configuration", left), ("against", right), ("scenario", answer.Scenario))}\">As it is now</a></div>");

        var against = isBaseline ? "the baseline" : E(right);
        string Head(string thing, string rest) =>
            $"<div class=\"row row-head {Grid}\"><span>{thing}</span><span><a class=\"name\" href=\"{U($"/{e.Id}/configuration/{left}")}\" title=\"{E(answer.Cells.FirstOrDefault()?.Configuration.Says ?? "")}\">{E(left)}</a></span>"
            + $"<span>{E(left)}, against {against}</span><span><a class=\"name\" href=\"{U($"/{e.Id}/configuration/{right}")}\" title=\"{E(answer.Cells.FirstOrDefault()?.Against.Says ?? "")}\">{E(right)}</a>{(isBaseline ? " <span class=\"dim regular\">baseline</span>" : "")}</span><span>{rest}</span></div>";

        Section(page, "Results", "What differs between the two, over every try of both.", id: "results");
        page.Append("<div style=\"min-width:900px\">").Append(Head("", several ? "By scenario" : ""));
        if (compared.Count == 0)
            page.Append($"<div class=\"row {Grid}\"><span class=\"soft\">Nothing to compare yet</span><span></span><span></span><span></span><span></span></div>");
        else
            Results(page, answer, compared, left, right);
        page.Append("</div></div></section>");

        if (answer.Cells.Count > 1)
        {
            Section(page, "Scenarios", "Typically includes environment setup and tasks. Add scenarios to see how a configuration behaves in different situations.", id: "scenarios");
            page.Append($"<div style=\"min-width:900px\"><div class=\"row row-head {Grid}\"><span>Scenario</span><span>Tries passed</span><span>Checks held</span><span>Tries passed</span><span>Tool calls and tokens</span></div>");
            foreach (var cell in answer.Cells)
                ScenarioRow(page, e, answer, cell, left, right);
            page.Append("</div></div></section>");
        }

        Checks(page, e, answer, compared, left, right, query("checks"));
        return Close(page);
    }

    /// <summary>The reading there is, a row a measure: tries that passed, then the fixed four with each side's typical try and the word between.</summary>
    static void Results(StringBuilder page, P.ComparisonAnswer answer, List<P.CellAnswer> compared, string left, string right)
    {
        var pooled = answer.ReadAsOne;
        var one = pooled is null ? compared[0] : null;
        var passed = pooled?.Passed ?? one!.Passed;
        if (passed is not null)
            page.Append($"<div class=\"row {Grid}\"><span>Tries that passed</span>{Linked($"{passed.Passed} of {passed.Tries}", one?.Configuration)}<span class=\"dim\">–</span>")
                .Append($"{Linked($"{passed.OtherPassed} of {passed.OtherTries}", one?.Against)}<span class=\"small dim\">{(passed.Scenarios is { } s ? Pointed(s, "more", "fewer", "the same") : "")}</span></div>");

        // Quality is a row only where it was read: a quality check asked of both sides.
        foreach (var row in Rows)
        {
            var m = pooled is not null ? row.Across(pooled) : row.In(one!);
            if (m is null && row.Name == "Quality checks held") continue;
            var tries = compared.SelectMany(c => c.Configuration.Tries.Concat(c.Against.Tries)).Where(t => t.Invalid is null).ToList();
            var outOf = row.OutOf is null || tries.Count == 0 || tries.Any(t => row.OutOf(t) is null) ? "" : $"<span class=\"dim regular\"> /{tries.Max(t => row.OutOf(t)!.Value)}</span>";
            // Each side's typical try: across scenarios, each scenario's as lowest to highest; in one, the median, then that side's lowest to highest.
            string Side(P.Spread? medians, double? median, Func<P.CellAnswer, P.SideAnswer> side)
            {
                if (medians is { } s) return $"<span class=\"num strong\">{E(s.Min == s.Max ? row.Said(s.Min) : $"{row.Said(s.Min)} to {row.Said(s.Max)}")}{outOf}</span>";
                if (median is not { } typical) return "<span class=\"dim\">–</span>";
                var values = side(one!).Tries.Where(t => t.Invalid is null).Select(row.Of).OfType<double>().ToList();
                var range = values.Count == 0 || values.Min() == values.Max() ? "" : $" <span class=\"small dim\">&nbsp;{E(row.Said(values.Min()))} to {E(row.Said(values.Max()))}</span>";
                return $"<span class=\"num\"><span class=\"strong\">{E(row.Said(typical))}</span>{outOf}{range}</span>";
            }
            var word = m is null ? "<span class=\"dim\">–</span>" : Said(m, row.Cost, left, right, pooled is not null);
            var points = m?.Pointing is { } p ? row.Cost ? Pointed(p, "fewer", "more") : Pointed(p, "higher", "lower") : "";
            page.Append($"<div class=\"row {Grid}\"><span>{E(row.Name)}</span>{Side(m?.Medians, m?.Median, c => c.Configuration)}<span>{word}</span>{Side(m?.OtherMedians, m?.OtherMedian, c => c.Against)}<span class=\"small dim\">{points}</span></div>");
        }
    }

    /// <summary>A count of tries, as a link to them where they are one scenario's.</summary>
    static string Linked(string count, P.SideAnswer? side) => side is null ? $"<span class=\"num strong\">{count}</span>" : $"<a class=\"num strong\" href=\"{E(side.Address)}#tries\">{count}</a>";

    /// <summary>One scenario among several: tries passed on each side, one plain word for which way checks held pointed, then tool calls and tokens. No colour and no confirmed (rule 2).</summary>
    static void ScenarioRow(StringBuilder page, Exam e, P.ComparisonAnswer answer, P.CellAnswer cell, string left, string right)
    {
        var place = cell.Scenario is { } id ? $"<a href=\"{AnswerPages.Q($"/{e.Id}/compare", ("configuration", left), ("against", right), ("scenario", answer.Scenario), ("as_of", null), ("checks", id))}#checks\">{E(id)}</a>" : "<span>Tries</span>";
        if (cell.State != "compared")
        {
            var why = cell.State switch { "not_run" => $"{left} not run yet", "other_not_run" => $"{right} not run yet", _ => "not run yet on either side" };
            page.Append($"<div class=\"row {Grid}\"><span>{place}</span><span></span><span class=\"soft\">{E(why)}</span><span></span><span></span></div>");
            return;
        }
        var costs = string.Join(" · ", new[] { ("tool calls", cell.ToolCalls), ("tokens", cell.Tokens) }.Where(c => c.Item2 is not null).Select(c => $"{c.Item1} {Plain(c.Item2!, cost: true, left, right)}"));
        // Each side's count of tries that passed opens its tries in that scenario.
        page.Append($"<div class=\"row {Grid}\"><span>{place}</span><a class=\"num\" href=\"{E(cell.Configuration.Address)}#tries\">{cell.Passed!.Passed} of {cell.Passed.Tries}</a>")
            .Append($"<span>{(cell.Held is { } held ? Plain(held, cost: false, left, right) : "<span class=\"dim\">–</span>")}</span>")
            .Append($"<a class=\"num\" href=\"{E(cell.Against.Address)}#tries\">{cell.Passed.OtherPassed} of {cell.Passed.OtherTries}</a><span class=\"small dim\">{costs}</span></div>");
    }

    /// <summary>Each check by its role, as counts: times passed on each side with a word between that says only which is larger. Over every scenario, with in how many it went each way; or the one picked.</summary>
    static void Checks(StringBuilder page, Exam e, P.ComparisonAnswer answer, List<P.CellAnswer> compared, string left, string right, string? picked)
    {
        Section(page, "Checks", "Where the two differ, check by check.", id: "checks");
        page.Append("<div style=\"min-width:900px\">");
        var several = answer.ReadAsOne is not null;
        var cell = several ? compared.FirstOrDefault(c => c.Scenario == picked) : compared.FirstOrDefault();
        if (several)
        {
            // The Exam's scenario picker again: its items are addresses, so a static export has a page for each.
            string Item(string? id, string label) => $"<wa-dropdown-item value=\"{E(id ?? "all")}\" href=\"{AnswerPages.Q($"/{e.Id}/compare", ("configuration", left), ("against", right), ("as_of", null), ("checks", id))}#checks\">{E(label)}</wa-dropdown-item>";
            var all = $"All {compared.Count} scenarios";
            page.Append("<div class=\"bar\" role=\"toolbar\" aria-label=\"Pick a scenario\">")
                .Append($"<wa-dropdown id=\"checks-scenario\"><wa-button slot=\"trigger\" size=\"small\" appearance=\"outlined\" with-caret><span class=\"dim regular\">Scenario</span> {E(cell?.Scenario ?? all)}</wa-button>")
                .Append(Item(null, all)).Append(string.Concat(compared.Select(c => Item(c.Scenario, c.Scenario ?? "")))).Append("</wa-dropdown></div>");
        }
        var checks = cell is not null ? cell.ByCheck : answer.ByCheck;
        if (checks is not { Count: > 0 })
            page.Append($"<div class=\"row {Grid}\"><span class=\"soft\">{(compared.Count == 0 ? "Nothing to compare yet" : "No check was asked of both")}</span><span></span><span></span><span></span><span></span></div>");
        var acrossScenarios = cell is null && several;
        foreach (var role in RoleOrder.Where(r => (checks ?? []).Any(k => k.Role == r)))
        {
            page.Append($"<div class=\"row row-head {Grid} c5-role\"><span class=\"strong\" title=\"{E(Decided(role))}\">{char.ToUpperInvariant(role[0])}{role[1..]} checks</span><span>Times passed</span><span></span><span>Times passed</span><span>{(acrossScenarios ? "By scenario" : "")}</span></div>");
            foreach (var k in checks!.Where(k => k.Role == role))
                page.Append($"<div class=\"row {Grid} c5-chk\"><span><span title=\"{E(k.About ?? "")}\">{E(k.Check)}</span></span><span class=\"num\">{k.Held}/{k.Asked}</span>")
                    .Append($"<span class=\"soft\">{Often(k.Direction)}</span><span class=\"num\">{k.OtherHeld}/{k.OtherAsked}</span>")
                    .Append($"<span class=\"small dim\">{(acrossScenarios && k.Scenarios is { } s ? Pointed(s, "more often", "less often", "as often") : "")}</span></div>");
        }
        page.Append("</div></div></section>");
    }

    /// <summary>
    /// The word of the reading, as Results says it: "better than" and "worse than" for checks held, "fewer than" and "more than"
    /// for a cost, with the marker and the outcome's colour only when confirmed; otherwise a plain word ("leans more", "unclear",
    /// "too few tries", "too alike to tell"). What it rests on is its tooltip.
    /// </summary>
    static string Said(P.Measure m, bool cost, string left, string right, bool across)
    {
        string Way(string direction) => cost ? direction == "better" ? "fewer" : "more" : direction;
        var word = m.Confirmed ? $"{Way(m.Direction)} than"
            : m.Assessment is { } a && a.StartsWith("leans_") ? $"leans {Way(a["leans_".Length..])}"
            : m.Assessment == P.Measure.TooFew ? m.TooFewBecause == P.Measure.Alike ? "too alike to tell" : "too few tries"
            : "unclear";
        var why = m.Confirmed ? "Unlikely to be chance." : m.TooFewBecause == P.Measure.Alike ? "Too alike for a difference to show." : m.TooFewBecause == P.Measure.FewTries ? "Too few tries for any difference to be confirmed." : "Could still be chance.";
        var tip = $"{m.Pairings} {(m.Pairings == 1 ? "pair" : "pairs")} of tries{(across ? ", each within one scenario" : "")}. The {left} try was higher in {m.Higher}, lower in {m.Lower}{(m.Tied > 0 ? $" and the same in {m.Tied}" : "")}. {why}";
        var html = m.Confirmed ? $"{Marker}{E(word)}" : E(word);
        return Tipped(html, tip, m.Confirmed ? $"confirmed d-{m.Direction}" : null);
    }

    /// <summary>One scenario's word among several: the bare direction, higher or lower (more or fewer for a cost), plain, with the pairings as its tooltip.</summary>
    static string Plain(P.Measure m, bool cost, string left, string right) =>
        Tipped(E(m.Direction == P.Measure.NoDifference ? "no difference" : cost ? m.Direction == "better" ? "fewer" : "more" : m.Direction == "better" ? "higher" : "lower"),
            $"{m.Pairings} {(m.Pairings == 1 ? "pair" : "pairs")} of tries in this scenario. The {left} try was higher in {m.Higher}, lower in {m.Lower}{(m.Tied > 0 ? $" and the same in {m.Tied}" : "")}.");

    /// <summary>A ringed check beside a confirmed word, in its colour, read aloud as "confirmed" (the user, 2026-12-13).</summary>
    internal const string Marker = "<svg class=\"mark\" role=\"img\" aria-label=\"confirmed\" width=\"15\" height=\"15\" viewBox=\"0 0 16 16\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.75\" stroke-linecap=\"round\" stroke-linejoin=\"round\"><circle cx=\"8\" cy=\"8\" r=\"6.75\"></circle><path d=\"M5 8.2 7.1 10.3 11 6\"></path></svg>";

    static string Often(string direction) => direction.Replace('_', ' ');

    /// <summary>How the scenarios point, the most first: "higher in 3 of 3", or "lower in 2, higher in 1".</summary>
    internal static string Pointed(P.Pointing p, string better, string worse) => Pointed([(better, p.Better), (worse, p.Worse), ("no difference", p.NoDifference)]);
    internal static string Pointed(P.CountPointing p, string more, string less, string same) => Pointed([(more, p.More), (less, p.Less), (same, p.Same)]);
    static string Pointed((string Word, int N)[] ways)
    {
        var of = ways.Sum(w => w.N);
        // The directions first, the most first; no difference (or as often) last.
        var given = ways.Take(2).Where(w => w.N > 0).OrderByDescending(w => w.N).Concat(ways.Skip(2).Where(w => w.N > 0)).ToList();
        return given.Count == 1 ? $"{given[0].Word} in {of} of {of}" : string.Join(", ", given.Select(w => $"{w.Word} in {w.N}"));
    }

    /// <summary>A time auspex gave (2026-12-08T04:15Z) as its day, in words.</summary>
    static string Day(string iso) =>
        DateTime.TryParse(iso, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out var at) ? at.ToString("d MMM yyyy", CultureInfo.InvariantCulture) : iso;
}
