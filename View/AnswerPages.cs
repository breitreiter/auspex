using System.Text;
using P = Auspex;
using static Auspex.View.Pages;
using static Auspex.View.ExamPage;

namespace Auspex.View;

/// <summary>
/// The pages at the addresses `auspex compare` and `auspex coverage` put in their answers, so a claim an agent makes can
/// be opened and checked: coverage (the exam's configurations by scenario, with the tries each has) and a comparison
/// made in every scenario. Every number is auspex's (Measured.cs). The pages hold no prose from an agent and recommend
/// nothing: a judgement is asked of the agent the person works with, and each page says how.
/// </summary>
static class AnswerPages
{
    /// <summary>A path with a query, as an href: the path's segments and each value escaped.</summary>
    internal static string Q(string path, params (string Key, string? Value)[] query) =>
        U(path) + (query.Where(q => q.Value is { Length: > 0 }).ToList() is { Count: > 0 } given ? "?" + E(string.Join("&", given.Select(q => $"{q.Key}={Uri.EscapeDataString(q.Value!)}"))) : "");

    const string Mono = "class=\"mono\"";

    /// <summary>Coverage: every configuration of the exam in every scenario, with the tries it has.</summary>
    public static string Exam(string root, Exam e, string? asOf)
    {
        var page = Open($"coverage · {e.Id}", [("exams", "/"), (e.Id, e.Path), ("coverage", null)], share: ThisPage("where this exam has tries"));
        var (exam, problem) = Measured.Load(root, e.Id);
        var (coverage, coverageProblem) = exam is null ? (null, problem) : Measured.Coverage(root, exam, asOf);
        page.Append($"<header style=\"display:flex;flex-direction:column;gap:10px\"><span class=\"kind\">coverage</span><h1 class=\"title\">{E(e.Id)}</h1>");
        if (exam is null || coverage is null)
        {
            // Auspex could not read the exam as it is now: say so in its words, and still list what the bank holds.
            page.Append($"</header><div class=\"said\"><b>Auspex cannot read this exam as it stands</b>, so nothing is counted here.</div><pre class=\"mono small soft\">{E(problem ?? coverageProblem ?? "")}</pre>");
            Tries(page, e, e.Attempts.Select(a => a.Configuration).Distinct().ToList());
            return Close(page);
        }
        page.Append("<p class=\"desc\">Which configurations of this exam have tries, and which have none.</p><dl class=\"facts\">")
            .Append(Fact("Counted as of", E(coverage.AsOf))).Append(Fact("Configurations", exam.Configurations.Wholes.Count.ToString()))
            .Append(exam.Scenarios.Count > 0 ? Fact("Scenarios", exam.Scenarios.Count.ToString()) : "")
            .Append(coverage.Stale > 0 ? Fact("Stale", $"{coverage.Stale} {(coverage.Stale == 1 ? "try" : "tries")}") : "").Append("</dl></header>");
        if (asOf is not null) page.Append($"<div class=\"said soft\">This is the bank as it stood then. <a href=\"{U($"/{e.Id}/coverage")}\">As it is now</a></div>");
        if (coverage.Stale > 0) page.Append("<div class=\"said soft\">Stale tries are left out: they were made before a part of what a try meets changed.</div>");

        Section(page, "Configurations", "Every configuration the exam names, in every scenario. The list knows only what exists.");
        if (exam.Scenarios.Count > 0) Matrix(page, e.Id, exam, coverage.Configurations, coverage.AsOf);
        else Rows(page, e.Id, coverage.Configurations, coverage.AsOf, exam.Baseline);
        page.Append("</div></section>");

        page.Append("<section class=\"sec sec-plain\" aria-label=\"How this is counted\"><div class=\"sec-head\"><span class=\"label\">How this is counted</span></div>")
            .Append($"<div class=\"sec-body note\" style=\"display:flex;flex-direction:column;gap:6px;max-width:900px\"><div>{E(coverage.Methods)}</div>");
        Ask(page, e.Id, exam.Configurations.Wholes.Values.FirstOrDefault(w => exam.Baseline is { } b && w.Name != b)?.Name);
        return Close(page.Append("</div></section>"));
    }

    const string RowColumns = "grid-template-columns:minmax(260px,1.6fr) 110px minmax(150px,.8fr) minmax(200px,1.2fr)";

    static void Rows(StringBuilder page, string exam, List<P.CoverageRow> rows, string asOf, string? baseline)
    {
        page.Append($"<div style=\"min-width:860px\"><div class=\"row row-head\" style=\"{RowColumns}\"><span>Configuration</span><span>Tries</span><span>Newest</span><span></span></div>");
        foreach (var (r, i) in rows.Select((r, i) => (r, i)))
        {
            var name = P.Scenarios.Split(r.Configuration).Configuration;
            var labels = string.Concat(r.Labels.OrderBy(l => l.Key, StringComparer.Ordinal).SelectMany(l => l.Value.Select(v => $"<wa-badge class=\"tag tag-none\" appearance=\"outlined\">{E(l.Key)}={E(v)}</wa-badge>")));
            var notes = string.Join(" · ", new[]
            {
                r.Lost > 0 ? $"{r.Lost} lost" : null, r.Stale > 0 ? $"{r.Stale} stale" : null,
                r.Built is { } built ? E(P.Built.Said(built)) : null,
                baseline is { } from && from != name ? $"<a href=\"{Q($"/{exam}/compare", ("configuration", name), ("against", from), ("scenario", r.Scenario), ("as_of", asOf))}\">vs {E(from)}</a>" : null,
            }.OfType<string>());
            page.Append($"<div class=\"row{(i == 0 ? " first" : "")}\" style=\"{RowColumns}\"><span class=\"stack\"><span style=\"display:flex;gap:10px;align-items:center;flex-wrap:wrap\"><a class=\"name\" href=\"{ConfigurationAt(exam, r.Configuration)}\">{E(Named(name, r.Configuration))}</a>{(r.From is { } made ? $"<span class=\"small dim\">from {E(made)}</span>" : "")}{labels}{(r.Retired is { } gone ? Tagged("tag tag-none", "retired", $"Retired {gone.Since}: {gone.Reason}") : "")}</span>")
                .Append($"<span class=\"small dim mono\">{E(r.Says)}</span></span>")
                .Append(r.Tries == 0 ? $"<span><b>not run</b> <span class=\"small dim\">0 of {r.Wanted}</span></span><span></span>" : $"<span class=\"num\">{r.Tries} of {r.Wanted}</span><span class=\"stack\"><span class=\"small\">{E(r.Last ?? "")}</span><span class=\"small dim\">{Ago(r.DaysSinceLast)}</span></span>")
                .Append($"<span class=\"small soft\">{notes}</span></div>");
        }
        page.Append("</div>");
    }

    /// <summary>
    /// In an exam with scenarios, a row a configuration and a column a scenario: the tries it has there of those wanted,
    /// each cell opening the configuration in that scenario. Always full, since every configuration runs in every scenario.
    /// </summary>
    static void Matrix(StringBuilder page, string exam, P.Exam loaded, List<P.CoverageRow> rows, string asOf)
    {
        var columns = $"grid-template-columns:minmax(260px,1.6fr) repeat({loaded.Scenarios.Count},minmax(130px,1fr))";
        page.Append($"<div style=\"min-width:{260 + 150 * loaded.Scenarios.Count}px\"><div class=\"row row-head\" style=\"{columns}\"><span>Configuration</span>")
            .Append(string.Concat(loaded.Scenarios.Select(s => $"<span title=\"{E(s.About ?? "")}\">{E(s.Id)}</span>"))).Append("</div>");
        foreach (var (of, i) in rows.GroupBy(r => P.Scenarios.Split(r.Configuration).Configuration).Select((g, i) => (g, i)))
        {
            var r = of.First();
            var labels = string.Concat(r.Labels.OrderBy(l => l.Key, StringComparer.Ordinal).SelectMany(l => l.Value.Select(v => $"<wa-badge class=\"tag tag-none\" appearance=\"outlined\">{E(l.Key)}={E(v)}</wa-badge>")));
            page.Append($"<div class=\"row{(i == 0 ? " first" : "")}\" style=\"{columns};align-items:start\"><span class=\"stack\"><span style=\"display:flex;gap:6px 10px;align-items:center;flex-wrap:wrap\"><span class=\"name\">{E(of.Key)}</span>")
                .Append(loaded.Baseline is { } from && from != of.Key ? $"<a class=\"small\" href=\"{Q($"/{exam}/compare", ("configuration", of.Key), ("against", from), ("as_of", asOf))}\">vs {E(from)}</a>" : "")
                .Append($"{labels}{(r.Retired is { } gone ? Tagged("tag tag-none", "retired", $"Retired {gone.Since}: {gone.Reason}") : "")}</span><span class=\"small dim mono\">{E(r.Says)}</span></span>");
            foreach (var s in loaded.Scenarios)
            {
                if (of.FirstOrDefault(k => k.Scenario == s.Id) is not { } cell) { page.Append("<span class=\"dim\">–</span>"); continue; }
                var notes = string.Join(" · ", new[]
                {
                    cell.Lost > 0 ? $"{cell.Lost} lost" : null, cell.Stale > 0 ? $"{cell.Stale} stale" : null, cell.NotGraded > 0 ? $"{cell.NotGraded} not yet graded" : null,
                    cell.Built is { } built ? P.Built.Said(built) : null, cell.Tries > 0 ? Ago(cell.DaysSinceLast) : null,
                }.Where(n => n is { Length: > 0 }));
                page.Append($"<span class=\"stack\"><a class=\"num\" href=\"{ConfigurationAt(exam, cell.Configuration)}\">{(cell.Tries == 0 ? "<b>not run</b>" : $"{cell.Tries} of {cell.Wanted}")}</a>")
                    .Append($"<span class=\"small dim\">{(cell.Tries == 0 ? $"0 of {cell.Wanted}{(notes.Length > 0 ? " · " : "")}" : "")}{E(notes)}</span></span>");
            }
            page.Append("</div>");
        }
        page.Append("</div>");
    }

    static string Ago(double? days) => days is not { } d ? "" : d < 1 ? "today" : $"{d:0} day{(d < 1.5 ? "" : "s")} before";

    /// <summary>The tries the bank holds of these configurations, newest first, each with its stages; nothing counted.</summary>
    static void Tries(StringBuilder page, Exam e, IReadOnlyCollection<string> configurations)
    {
        var tries = e.Attempts.Where(a => a.ById && configurations.Contains(a.Configuration)).GroupBy(a => a.N).OrderByDescending(g => g.Key, StringComparer.Ordinal).ToList();
        if (tries.Count == 0) { page.Append("<div class=\"said soft\">No try of it in the bank.</div>"); return; }
        foreach (var t in tries)
            page.Append($"<div class=\"row\" style=\"display:flex;gap:6px 14px;flex-wrap:wrap;align-items:baseline\"><a {Mono} href=\"{U($"/{e.Id}/try/{t.Key}")}\">{E(t.Key)}</a>")
                .Append(string.Concat(t.Select(a => $"<span class=\"small\"><a href=\"{U(a.Path)}\">{E(a.Stage)}</a>{(a.Status == "completed" ? "" : $" <wa-badge class=\"tag tag-none\" appearance=\"outlined\">{E(a.Status)}</wa-badge>")}</span>")))
                .Append(configurations.Count > 1 ? $"<span class=\"small dim\">{E(t.First().Configuration)}</span>" : "").Append("</div>");
    }

    /// <summary>One comparison, at the address auspex's answer gave: the numbers as they stood then, and as they are now when tries have been added since.</summary>
    public static string Compare(string root, Exam e, Func<string, string?> query)
    {
        var (exam, problem) = Measured.Load(root, e.Id);
        var (answer, why) = exam is null ? (null, problem) : Measured.Compare(root, exam, query);
        if (answer is null)
            return Close(Open($"comparison · {e.Id}", [("exams", "/"), (e.Id, e.Path), ("comparison", null)])
                .Append($"<header><span class=\"kind\">comparison</span><h1 class=\"title\">{E(e.Id)}</h1></header><div class=\"said\"><b>Auspex did not answer this.</b></div><pre class=\"mono small soft\">{E(why ?? "")}</pre>"));

        // One scenario compared is the page designed on the canvas; every scenario of a comparison is drawn here.
        if (query("scenarios") != "all" && ComparePage.Render(root, e, exam!, answer, query) is { } designed) return designed;

        var (mine, against) = (answer.Configuration, answer.Against);
        var page = Open($"{mine} vs {against} · {e.Id}", [("exams", "/"), (e.Id, e.Path), ($"{mine} vs {against}", null)], share: ThisPage("this comparison"));
        page.Append($"<header style=\"display:flex;flex-direction:column;gap:10px\"><span class=\"kind\">comparison · every scenario</span><h1 class=\"title\">{E(mine)} vs {E(against)}</h1>");
        // The address says as of when. A claim quoted last week opens on the number it quoted; what has been made since is said beside it.
        var pinned = query("as_of") is { Length: > 0 };
        page.Append("<dl class=\"facts\">").Append(Fact(pinned ? "As it stood at" : "As of", E(answer.AsOf)))
            .Append(Fact("Scenarios", $"{answer.Cells.Count(c => c.State == "compared")} compared of {answer.Cells.Count}"))
            .Append(answer.Differs.Count > 0 ? Fact("Differs in", $"<span {Mono}>{E(string.Join("; ", answer.Differs))}</span>") : "").Append("</dl></header>");
        if (answer.TriesSince > 0 && Measured.Compare(root, exam!, query, now: true).Answer is { } now)
            page.Append($"<div class=\"said soft\">{answer.TriesSince} {(answer.TriesSince == 1 ? "try has" : "tries have")} been made in these configurations since. <a href=\"{E(now.Address)}\">As it is now</a>: {E(now.Sentence)}</div>");
        page.Append($"<div class=\"said\">{E(answer.Sentence)}</div>");
        // Auspex's sentence already ends with the cautions about its configurations; the rest are listed under it.
        foreach (var caution in answer.Cautions.Where(c => !answer.Sentence.Contains(c)))
            page.Append($"<div class=\"said soft\">{E(caution)}</div>");

        const string columns = "grid-template-columns:minmax(200px,1fr) minmax(200px,1.2fr) minmax(200px,1.2fr) minmax(220px,1.2fr)";
        Section(page, "Scenarios", "One row for each scenario. The two sides are compared try against try within a scenario, never across them.");
        page.Append($"<div style=\"min-width:940px\"><div class=\"row row-head\" style=\"{columns}\"><span>Scenario</span><span>{E(mine)}<br>checks held, each try</span><span>{E(against)}<br>checks held, each try</span><span>Found</span></div>");
        foreach (var (cell, i) in answer.Cells.Select((c, i) => (c, i)))
        {
            string Side(P.SideAnswer side) =>
                $"<span class=\"stack\" style=\"gap:6px\"><a href=\"{E(side.Address)}\">{E(side.Name)}</a><span class=\"num\" style=\"display:flex;gap:4px 10px;flex-wrap:wrap\">" + (side.Tries.Count == 0 ? "<b>not run</b>"
                    : string.Concat(side.Tries.Select(t => $"<a class=\"{(t.Invalid is null ? "" : "dim")}\" href=\"{E(t.Address)}\" title=\"{E(t.Id)}, made {E(t.Made)}{(t.Invalid is { } invalid ? $"; not counted: {E(invalid)}" : "")}\">{t.Held}/{t.Of}</a>"))) + "</span></span>";
            var found = cell.Held is { } m
                ? $"<span class=\"strong{(m.Confirmed ? $" d-{m.Direction}" : "")}\">{E(m.Direction is "better" or "worse" ? m.Direction : "no difference")}</span><span class=\"small soft num\">p = {Measured.PValue(m.P)} · {(m.Confirmed ? "confirmed" : cell.CouldConfirm ? "not confirmed" : "these tries cannot confirm anything")}</span>"
                : $"<b>not run</b><span class=\"small soft\">{cell.State switch { "not_run" => $"no try of {E(mine)} here", "other_not_run" => $"no try of {E(against)} here", _ => "neither side" }}</span>";
            // A scenario compared opens as the designed page of that one.
            var place = cell.Scenario is null ? "the one scenario" : cell.State == "compared"
                ? $"<a href=\"{Q($"/{e.Id}/compare", ("configuration", mine), ("against", against), ("scenario", cell.Scenario), ("as_of", query("as_of")))}\">{E(cell.Scenario)}</a>" : E(cell.Scenario);
            page.Append($"<div class=\"row{(i == 0 ? " first" : "")}\" style=\"{columns}\"><span {Mono}>{place}</span>{Side(cell.Configuration)}{Side(cell.Against)}<span class=\"stack\" style=\"gap:4px\">{found}");
            if (cell.Checks is { Count: > 0 } checks)
                page.Append("<wa-details class=\"quiet\" appearance=\"plain\" summary=\"By check\"><div class=\"small\">")
                    .Append(string.Concat(checks.Select(k => $"<div style=\"display:grid;grid-template-columns:minmax(0,1fr) 70px 70px;gap:8px;padding:3px 0\"><span class=\"mono\"{(k.About is { } about ? $" title=\"{E(about)}\"" : "")}>{E(k.Check)}</span><span class=\"num\">{k.Held} of {k.Tries}</span><span class=\"num soft\">{k.Against} of {k.AgainstTries}</span></div>")))
                    .Append("<div class=\"dim\">Tries that held it, each side. Counts only: nothing is tested per check here.</div></div></wa-details>");
            page.Append("</span></div>");
        }
        page.Append("</div>");
        if (answer.ReadAsOne is { } one)
            page.Append($"<div class=\"row said\" style=\"display:block;max-width:none\"><b>Read as one</b>, over {one.Covered} of {one.Of} scenarios: {E(one.Held.Direction)} · <span class=\"num\">p = {Measured.PValue(one.Held.P)}</span> · {(one.Held.Confirmed ? "confirmed" : one.CanConfirm ? "not confirmed" : "these tries cannot confirm anything")}.</div>");
        page.Append("</div></section>");

        page.Append("<section class=\"sec sec-plain\" aria-label=\"How this is counted\"><div class=\"sec-head\"><span class=\"label\">How this is counted</span></div>")
            .Append($"<div class=\"sec-body note\" style=\"display:flex;flex-direction:column;gap:6px;max-width:900px\"><div>{E(answer.Methods)}</div>")
            .Append(answer.Power is { } power ? $"<div>{E(power.Note)}</div>" : "")
            .Append(answer.Timing is { First: not null } timing ? $"<div>Tries made: {E(mine)} {E(timing.First!)} to {E(timing.Last!)}; {E(against)} {E(timing.AgainstFirst ?? "none")} to {E(timing.AgainstLast ?? "none")}.</div>" : "");
        Ask(page, e.Id, mine);
        return Close(page.Append("</div></section>"));
    }

    /// <summary>
    /// What to ask the agent you work with. The page measures and stops there: a judgement (is it better, is there
    /// enough evidence, what to ship) is the agent's to make from auspex's answers, with links back here.
    /// </summary>
    static void Ask(StringBuilder page, string exam, string? configuration)
    {
        var about = configuration is not null ? $"the {configuration} configuration" : "a configuration";
        var command = $"auspex compare {exam} {configuration ?? "<configuration>"}";
        page.Append("<div>This page shows what was measured, and no more. For a judgement, ask the agent you work with, for example: ")
            .Append($"<q>What does {E(about)} change, and how much evidence is there for it?</q> or <q>Where has nothing been tried?</q> ")
            .Append($"It answers from <span class=\"mono\">{E(command)}</span> and <span class=\"mono\">auspex coverage {E(exam)}</span>, and can link each claim to a page here. The skill for it is <span class=\"mono\">skills/auspex-answers</span>.</div>");
    }
}
