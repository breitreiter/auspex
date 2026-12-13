using System.Globalization;
using System.Text;
using P = Auspex;
using static Auspex.View.Pages;
using static Auspex.View.ExamPage;

namespace Auspex.View;

/// <summary>
/// One configuration against another, as agreed on the canvas (2026-12-09): two columns top to bottom, the one it is
/// measured against on the left (the exam's baseline, when that is one of the two) and the other on the right, named
/// once at the top. Between them, auspex's one word for the right side against the left, with what it rests on one
/// hover away. Under each scenario: each side's tries, the measures (quality checks held among them where one is asked), then each check by its role. Every number
/// and every word is auspex's answer to `auspex compare` (Measured.cs); this page places them.
/// </summary>
static class ComparePage
{
    /// <summary>A measure of a try as a row: its name, the try's number, how it is written, and the cell's measure of it.</summary>
    sealed record Row(string Name, Func<P.TryAddress, double?> Of, Func<double, string> Said, Func<P.CellAnswer, P.Measure?> In, Func<P.TryAddress, int?>? OutOf = null);

    static readonly Row[] Rows =
    [
        new("Checks held", t => t.Held, Count, c => c.Held, OutOf: t => t.Of),
        new("Quality checks held", t => t.QualityHeld, Count, c => c.Quality, OutOf: t => t.QualityAsked),
        new("Friction · flagged steps", t => t.Flagged, Count, c => c.Flagged),
        new("Tool calls", t => t.ToolCalls, Count, c => c.ToolCalls),
        new("Tokens read", t => t.Tokens, Tokens, c => c.Tokens),
        new("Time", t => t.DurationMs, Time, c => c.Duration),
    ];

    public static string Render(string root, Exam e, P.Exam exam, P.ComparisonAnswer answer, Func<string, string?> query)
    {
        // The left is what the right is measured against: every word in the middle describes the right.
        var (left, right) = (answer.Against, answer.Configuration);
        var page = Open($"{left} vs {right} · {e.Id}", [("exams", "/"), (e.Id, e.Path), ($"{left} vs {right}", null)], style: "one", share: ThisPage("this comparison"));
        var compared = answer.Cells.Where(c => c.State == "compared").ToList();
        int Counted(Func<P.CellAnswer, P.SideAnswer> side) => answer.Cells.Sum(c => side(c).Tries.Count(t => t.Invalid is null));
        var (leftTries, rightTries) = (Counted(c => c.Against), Counted(c => c.Configuration));
        var made = new[] { answer.Timing.First, answer.Timing.Last, answer.Timing.AgainstFirst, answer.Timing.AgainstLast }.OfType<string>().Select(Day).Distinct().Order(StringComparer.Ordinal).ToList();
        string Has(string name, int tries) => $"{E(name)} {(tries == 0 ? "not run yet" : $"{tries} {(tries == 1 ? "try" : "tries")}")}";

        page.Append("<header style=\"display:flex;flex-direction:column;gap:10px\"><span class=\"kind\">comparison</span>")
            .Append($"<h1 class=\"title\">{E(left)} vs {E(right)}</h1>")
            // Auspex's own sentence for the comparison, as `compare` and the report say it.
            .Append($"<p class=\"desc\">{E(char.ToUpperInvariant(answer.Sentence[0]) + answer.Sentence[1..])}</p><dl class=\"facts\">")
            .Append(exam.Baseline is { } baseline && (baseline == left || baseline == right) ? Fact("Baseline", E(baseline)) : "")
            .Append(answer.Cells.Count > 1 || answer.Scenario is not null ? Fact("Scenarios compared", answer.Scenario is { } only ? E(only) : $"{compared.Count} of {answer.Cells.Count}") : "")
            .Append(Fact("Tries", $"{leftTries} vs {rightTries}"))
            .Append(answer.ConfirmedDifferences is { Of: > 0 } differences ? Fact("Confirmed differences", $"{differences.Confirmed} of {differences.Of}") : "")
            // What the two differ in by name; the values, which can be long (a revision, a path), are the name's title.
            .Append(answer.Differs.Count == 0 ? "" : Fact("Differs in", string.Join("; ", answer.Differs.Select(d => $"<span title=\"{E(d)}\">{E(d.Split(": ", 2)[0])}</span>"))))
            .Append(made.Count == 0 ? "" : Fact("Tries made", E(made.Count == 1 ? made[0] : $"{made[0]} to {made[^1]}")))
            .Append(query("as_of") is { Length: > 0 } ? Fact("As it stood at", E(answer.AsOf)) : "").Append("</dl>")
            // Each measure confirmed, and where: the one reading across scenarios the page has. Nothing is compared along them.
            .Append(compared.Count > 1 && answer.Findings is { Count: > 0 } findings ? "<div class=\"found\"><span class=\"small dim\">Confirmed differences, by where</span>" + string.Concat(findings.Select(f =>
                $"<div><b>{E(f.Measure)}</b> <span class=\"{(f.Assessment is "better" or "worse" ? $"d-{f.Assessment}" : "")}\">{E(f.Assessment)}</span> <span class=\"soft\">in {E(string.Join(", ", f.In))}{(f.NotIn.Count > 0 ? $" · not confirmed in {E(string.Join(", ", f.NotIn))}" : "")}</span></div>")) + "</div>" : "")
            .Append($"<div class=\"small dim\">{Has(left, leftTries)} · {Has(right, rightTries)}{(answer.Power is { CouldConfirm: false } && leftTries > 0 && rightTries > 0 ? ": too few tries to confirm a difference in checks held" : "")}</div>");
        // Where neither is the exam's baseline there is no given order: the same page, read from the other side.
        if (exam.Baseline != left && exam.Baseline != right)
            page.Append($"<a class=\"small\" href=\"{AnswerPages.Q($"/{e.Id}/compare", ("configuration", left), ("against", right), ("scenario", answer.Scenario))}\">Read it the other way: {E(right)} vs {E(left)}</a>");
        page.Append("</header>");
        // The address says as of when. A claim quoted last week opens on the numbers it quoted; what has been made since is one link away.
        if (answer.TriesSince > 0)
            page.Append($"<div class=\"said soft\">{answer.TriesSince} {(answer.TriesSince == 1 ? "try has" : "tries have")} been made in these configurations since. <a href=\"{AnswerPages.Q($"/{e.Id}/compare", ("configuration", right), ("against", left), ("scenario", answer.Scenario))}\">As it is now</a></div>");

        var isBaseline = exam.Baseline == left;
        Section(page, "Scenarios", $"{(isBaseline ? "The baseline" : left)} is on the left, {right} on the right. Each side shows its typical try, then its lowest and highest. The word between them is how {right} did against {(isBaseline ? "the baseline" : left)}; hover it for what it rests on.");
        page.Append("<div style=\"min-width:780px\"><div class=\"row row-head c2\"><span></span>")
            .Append($"<span><a class=\"name\" href=\"{U($"/{e.Id}/configuration/{left}")}\" title=\"{E(answer.Cells.FirstOrDefault()?.Against.Says ?? "")}\">{E(left)}</a><br>{(isBaseline ? "baseline" : "&nbsp;")}</span>")
            .Append($"<span>{E(right)}, against {(isBaseline ? "the baseline" : E(left))}</span>")
            .Append($"<span><a class=\"name\" href=\"{U($"/{e.Id}/configuration/{right}")}\" title=\"{E(answer.Cells.FirstOrDefault()?.Configuration.Says ?? "")}\">{E(right)}</a><br>&nbsp;</span></div>");
        foreach (var cell in answer.Cells)
            Scenario(page, exam, cell, left, right);
        page.Append("</div></div></section>");

        // How it is counted is the docs'; what goes with this answer in particular is said here, in auspex's words.
        page.Append("<section class=\"sec sec-plain\" aria-label=\"How this is counted\"><div class=\"sec-head\"><span class=\"label\">How this is counted</span></div>")
            .Append("<div class=\"sec-body note\" style=\"display:flex;flex-direction:column;gap:6px;max-width:900px\">")
            .Append("<div><a href=\"https://github.com/breitreiter/auspex/blob/master/docs/cli.md#what-is-compared\">How a comparison is worked out</a>, in the docs.</div>")
            .Append(string.Concat(answer.Cautions.Select(c => $"<div>{E(c)}</div>")))
            .Append("<div>Every number here is auspex's. Nothing on this page recommends anything.</div></div></section>");
        return Close(page);
    }

    /// <summary>One scenario of the comparison: each side's tries, the five measures, then each check under its role.</summary>
    static void Scenario(StringBuilder page, P.Exam exam, P.CellAnswer cell, string left, string right)
    {
        var (a, b) = (cell.Against.Tries.Where(t => t.Invalid is null).ToList(), cell.Configuration.Tries.Where(t => t.Invalid is null).ToList());
        string Tries(P.SideAnswer side, int counted) => counted == 0 ? "<span class=\"small dim\">not run yet</span>" : $"<span class=\"small\"><a href=\"{E(side.Address)}#tries\">{counted} {(counted == 1 ? "try" : "tries")}</a></span>";
        page.Append($"<div class=\"row c2 c2-scn\"><span>{(cell.Scenario is { } place ? $"<span class=\"strong\">{E(place)}</span> <span class=\"soft\">scenario</span>" : "<span class=\"strong\">Tries</span>")}</span>")
            .Append($"{Tries(cell.Against, a.Count)}<span></span>{Tries(cell.Configuration, b.Count)}</div>");

        // Quality is a row only where a side was asked a quality check.
        foreach (var row in Rows.Where(r => r.Name != "Quality checks held" || a.Concat(b).Any(t => t.QualityHeld is not null)))
        {
            // Each side's typical try in bold, then its lowest to highest; a side that lacks the number says so with a dash.
            string Side(List<P.TryAddress> tries)
            {
                var values = tries.Select(row.Of).ToList();
                if (values.Count == 0 || values.Any(v => v is null)) return "<span class=\"dim\">–</span>";
                var sorted = values.Select(v => v!.Value).Order().ToList();
                var outOf = row.OutOf is null ? "" : $"/{tries.Max(row.OutOf)}";
                var median = sorted.Count % 2 == 1 ? sorted[sorted.Count / 2] : (sorted[sorted.Count / 2 - 1] + sorted[sorted.Count / 2]) / 2;
                var range = sorted[0] == sorted[^1] ? $"{row.Said(sorted[0])}{outOf}" : $"{row.Said(sorted[0])}{outOf} to {row.Said(sorted[^1])}{outOf}";
                return $"<span class=\"num\"><span class=\"strong\">{E(row.Said(median))}{outOf}</span> <span class=\"small dim\">&nbsp;{E(range)}</span></span>";
            }
            var word = row.In(cell) is { } m ? $"<span class=\"num dim\">{Assessed(m, right, left)}</span>" : "<span class=\"dim\">–</span>";
            page.Append($"<div class=\"row c2\"><span>{E(row.Name)}</span>{Side(a)}{word}{Side(b)}</div>");
        }

        // A check's role is a category: a plain heading over its checks, no badge and no colour.
        var several = cell.Stages.Count > 1;
        foreach (var role in RoleOrder.Where(r => (cell.ByCheck ?? []).Any(k => k.Role == r)))
        {
            page.Append($"<div class=\"row c2 c2-role\"><span class=\"small dim\">{RoleHeading[role].Heading} · {(several ? "times it passed, of the times asked" : "tries that passed")}</span><span></span><span></span><span></span></div>");
            foreach (var k in cell.ByCheck!.Where(k => k.Role == role))
                page.Append($"<div class=\"row c2 c2-chk\"><span><span title=\"{E(k.About ?? "")}\">{E(k.Check)}</span></span><span class=\"num\">{k.OtherHeld}/{k.OtherAsked}</span>")
                    // An observation has no preferred answer, so it is never better or worse: it differs, or it is unclear.
                    .Append(k.Measure.Higher == k.Measure.Lower ? "<span class=\"dim\">–</span>"
                        : role == P.Roles.Observation ? $"<span class=\"num dim\">{Tipped(k.Measure.Confirmed ? "differs" : "unclear", $"{Pairs(k.Measure, right, left)} The {right} try passed this check more often in {k.Measure.Higher} of them, less often in {k.Measure.Lower} and as often in {k.Measure.Tied}.")}</span>"
                        : $"<span class=\"num dim\">{Assessed(k.Measure, right, left)}</span>")
                    .Append($"<span class=\"num\">{k.Held}/{k.Asked}</span></div>");
        }
    }

    /// <summary>A time auspex gave (2026-12-08T04:15Z) as its day, in words.</summary>
    static string Day(string iso) =>
        DateTime.TryParse(iso, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out var at) ? at.ToString("d MMM yyyy", CultureInfo.InvariantCulture) : iso;
}
