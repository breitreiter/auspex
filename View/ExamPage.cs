using System.Globalization;
using System.Text;
using P = Auspex;
using static Auspex.View.Pages;

namespace Auspex.View;

/// <summary>
/// The page of an exam, as designed on the canvas (2026-11-26 and 27): its configurations, each against the one it was
/// made from on five measures, six where a quality check is asked; its predictions and how each change came out; its stages and checks.
/// Every number is auspex's (Measured.cs): this page places and words them, and where a dot sits on a strip is layout,
/// not a count. Nothing here changes anything: a write is asked of the CLI or of the agent the person works with.
/// </summary>
static class ExamPage
{
    /// <summary>A measure of a try as a column: its name, the try's number, how the number is written, what a comparison's cell holds for it, and what the number is out of, where it is a count of something.</summary>
    internal sealed record Column(string Name, Func<P.TryRow, double?> Of, Func<double, string> Said, Func<P.CellAnswer, P.Measure?> In, Func<P.TryRow, int>? OutOf = null, bool Cost = false);

    internal static readonly Column[] Columns =
    [
        new("Checks held", t => t.Held, Count, c => c.Held, t => t.Of),
        new("Tool calls", t => t.ToolCalls, Count, c => c.ToolCalls, Cost: true),
        new("Tokens read", t => t.TokensIn, Tokens, c => c.Tokens, Cost: true),
    ];

    /// <summary>Quality checks held: what the author prefers and does not require, beside correctness and never joined with it. A column only where some configuration is asked a quality check.</summary>
    internal static readonly Column Quality = new("Quality checks held", t => t.QualityHeld, Count, c => c.Quality, t => t.QualityAsked ?? 0);

    /// <summary>The measures a table of these configurations shows: checks held, tool calls and tokens, with quality after checks held where any of them is asked a quality check. Time is not compared (the user, 2026-12-13).</summary>
    internal static Column[] ColumnsFor(IEnumerable<P.ConfigurationRow> rows) =>
        rows.Any(r => r.Tries is { QualityChecks: > 0 }) ? [Columns[0], Quality, .. Columns[1..]] : Columns;

    /// <summary>The wrapper of a table of measures: as wide as its columns need, and telling the grid how many there are.</summary>
    internal static string Wide(Column[] columns, int more = 0) => $"<div style=\"min-width:{(columns.Length + more > 3 ? 900 : 760)}px;--measures:{columns.Length + more};--measure-gap:{(columns.Length + more > 3 ? 8 : 22)}px\">";

    internal static readonly string[] RoleOrder = [P.Roles.Correctness, P.Roles.Integrity, P.Roles.Quality, P.Roles.Observation];

    internal static readonly Dictionary<string, (string Class, string Says)> RoleTag = new()
    {
        [P.Roles.Correctness] = ("tag tag-live", "Correctness: was the task completed in a way that satisfies our intent. Decides right or wrong."),
        [P.Roles.Integrity] = ("tag tag-integrity", "Integrity: can the result be trusted. A failure takes the try out of every number."),
        [P.Roles.Quality] = ("tag", "Quality: something we prefer and do not require. Reported as better or worse, and decides nothing."),
        [P.Roles.Observation] = ("tag tag-none", "Observation: something we are interested in, with no preferred answer. Counted, never judged."),
    };

    public static string Render(string root, Exam e, string? scenario = null)
    {
        var page = Open(e.Id, [("exams", "/"), (e.Id, null)], style: "one", share: ExamJson(e.Id));
        var (exam, problem) = Measured.Load(root, e.Id);
        var (stats, statsProblem) = exam is null ? (null, problem) : Measured.Stats(root, exam);
        if (exam is null || stats is null)
        {
            // Auspex could not read the exam as it is now: say so in its words.
            page.Append($"<header><span class=\"kind\">exam</span><h1 class=\"title\">{E(e.Id)}</h1></header>")
                .Append($"<div class=\"said\"><b>Auspex cannot read this exam as it stands</b>, so nothing is counted here.</div><pre class=\"mono small soft\">{E(problem ?? statsProblem ?? "")}</pre>")
                .Append(EarlierLink(e));
            return Close(page);
        }
        var named = stats.Configurations;
        var asOf = When(DateTime.UtcNow);
        var (tries, lost) = (named.Sum(c => c.Tries?.Tries ?? 0), stats.Lost.Count);

        page.Append("<header style=\"display:flex;flex-direction:column;gap:10px\"><span class=\"kind\">exam</span>")
            .Append($"<h1 class=\"title\">{E(e.Id)}</h1>")
            .Append(e.Description is { } d ? $"<p class=\"desc\">{E(d)}</p>" : "")
            .Append("<dl class=\"facts\">")
            .Append(Fact("Configurations", Names(named.Where(c => c.Retired is null)) + (Names(named.Where(c => c.Retired is not null)) is > 0 and var gone ? $" <span class=\"dim regular\">· {gone} retired</span>" : ""))).Append(Fact("Predictions", (stats.Predictions?.Count ?? 0).ToString()))
            .Append(stats.Scenarios.Count > 0 ? Fact("Scenarios", stats.Scenarios.Count.ToString()) : "").Append(Fact("Stages", stats.Stages.Count.ToString()))
            .Append(Fact("Tries", tries + (lost > 0 ? $" <span class=\"dim regular\">· {lost} lost</span>" : "")))
            .Append(stats.Baseline is { } baseline ? Fact("Baseline", $"<a href=\"{U($"/{e.Id}/configuration/{baseline}")}\">{E(baseline)}</a>") : "")
            .Append(Fact("As of", asOf))
            // What Auspex says wherever these tries are read, each a reason to read a number with care: a fact here, its sentence a hover away.
            .Append(CautionFacts(stats.Cautions)).Append("</dl>")
            .Append("</header>");

        AnalysisPage.Section(page, e, exam);
        Scenarios(page, stats);
        Configurations(page, root, e, exam, stats!, named, scenario);
        Predictions(page, e, stats.Predictions ?? [], named, "Running experiments can be expensive. Predictions can help manage cost by estimating the number of runs you'll need to see a given effect. They also help keep your work focused and honest.", "No predictions for this exam.");
        Stages(page, exam, stats);
        Checks(page, exam, stats);

        return Close(page);
    }

    /// <summary>How many configurations a list of rows holds: a configuration has a row in each scenario.</summary>
    static int Names(IEnumerable<P.ConfigurationRow> rows) => rows.Select(c => c.Name).Distinct().Count();

    /// <summary>What scenarios are for, then each with its one line. Left out of an exam with one scenario, which has no name.</summary>
    static void Scenarios(StringBuilder page, P.ConfigurationsFile stats)
    {
        if (stats.Scenarios.Count == 0) return;
        Section(page, "Scenarios", "Typically includes environment setup and tasks. Add scenarios to see how a configuration behaves in different situations.", id: "scenarios");
        page.Append("<div style=\"min-width:620px\">");
        foreach (var (s, i) in stats.Scenarios.Select((s, i) => (s, i)))
            page.Append($"<div class=\"row scenarios{(i == 0 ? " first" : "")}\"><span class=\"strong\">{E(s.Id)}</span><span class=\"soft\">{E(s.About ?? "")}</span></div>");
        page.Append("</div></div></section>");
    }

    static void Configurations(StringBuilder page, string root, Exam e, P.Exam exam, P.ConfigurationsFile stats, List<P.ConfigurationRow> every, string? asked)
    {
        // Every scenario read as one, the first choice where there are several (rule 5 of plans/reading-across-scenarios.md); or one scenario at a time, the detail.
        var scenario = stats.Scenarios.Count == 0 ? null : stats.Scenarios.FirstOrDefault(s => s.Id == asked)?.Id ?? (stats.Scenarios.Count == 1 ? stats.Scenarios[0].Id : null);
        var everyScenario = stats.Scenarios.Count > 1 && scenario is null;
        // The baseline first, since every other row is measured against it; then the rows with tries, then the ones not run yet.
        var named = every.Where(c => everyScenario ? P.Scenarios.Split(c.Key).Scenario == stats.Scenarios[0].Id : P.Scenarios.Split(c.Key).Scenario == scenario).OrderBy(c => c.Name == stats.Baseline ? 0 : c.Tries?.Rows.Any(t => t.Invalid is null) == true ? 1 : 2).ToList();
        var shown = named.Where(c => c.Retired is null).ToList();
        Section(page, "Configurations", "The variations you're trying to test. This can include things you control (docs, tools) and things you don't (model, harness).", id: "configurations");
        var columns = ColumnsFor(stats.Configurations);
        page.Append(Wide(columns, 1));

        // One bar: find by name, pick the scenario, narrow by label, and compare the two ticked (page.js). Compare is never disabled: pressed with fewer than two ticked, it says to tick two.
        page.Append("<div class=\"bar\" id=\"bar\" role=\"toolbar\" aria-label=\"Find and compare configurations\">")
            .Append("<wa-input id=\"find\" class=\"bar-input\" size=\"small\" type=\"search\" placeholder=\"Search configurations\" aria-label=\"Search configurations\" with-clear></wa-input>");
        if (stats.Scenarios.Count > 1)
            page.Append($"<wa-dropdown id=\"scenario\"><wa-button slot=\"trigger\" size=\"small\" appearance=\"outlined\" with-caret><span class=\"dim regular\">Scenario</span> {E(scenario ?? $"All {stats.Scenarios.Count} scenarios")}</wa-button>")
                .Append($"<wa-dropdown-item value=\"all\" href=\"{U($"/{e.Id}")}#configurations\">All {stats.Scenarios.Count} scenarios</wa-dropdown-item>")
                .Append(string.Concat(stats.Scenarios.Select(s => $"<wa-dropdown-item value=\"{E(s.Id)}\" href=\"{AnswerPages.Q($"/{e.Id}", ("scenario", s.Id))}#configurations\">{E(s.Id)}</wa-dropdown-item>")))
                .Append("</wa-dropdown>");
        // Labels find configurations: each key with its values and how many carry each, so a mistyped one shows.
        foreach (var (key, values) in stats.Labels.OrderBy(l => l.Key, StringComparer.Ordinal))
            page.Append($"<wa-dropdown class=\"by-label\" data-key=\"{E(key)}\"><wa-button slot=\"trigger\" size=\"small\" appearance=\"outlined\" with-caret><span class=\"dim regular\">{E(key)}</span> <span class=\"regular\" data-says>any</span></wa-button>")
                .Append(string.Concat(values.OrderBy(v => v.Key, StringComparer.Ordinal).Select(v => $"<wa-dropdown-item type=\"checkbox\" value=\"{E(key)}={E(v.Key)}\">{E(v.Key)} <span class=\"dim num\">{v.Value}</span></wa-dropdown-item>")))
                .Append("</wa-dropdown>");
        page.Append($"<span class=\"bar-end\"><span id=\"compare-hint\" class=\"small dim\" aria-live=\"polite\" data-count=\"{shown.Count}\">{shown.Count} {(shown.Count == 1 ? "configuration" : "configurations")}, none selected</span>")
            .Append($"<wa-button id=\"compare\" size=\"small\" appearance=\"outlined\" data-to=\"{U($"/{e.Id}/compare")}\">Compare</wa-button></span></div>");

        // Tries that passed leads, in one scenario as across them (project/plans/correctness-as-a-gate.md, the user, 2026-12-19; the walk of 2026-12-17, finding 2).
        page.Append("<div class=\"row row-head ra\"><span>Configuration</span><span>Tries that passed</span>").Append(string.Concat(columns.Select(c => $"<span>{E(c.Name)}</span>"))).Append("</div>");
        foreach (var (c, i) in shown.Select((c, i) => (c, i)))
        {
            if (everyScenario)
            {
                AcrossRow(page, root, e, exam, stats, c, columns, i == 0);
                continue;
            }
            var counted = c.Tries?.Rows.Where(t => t.Invalid is null).ToList() ?? [];
            var from = FromOf(stats, c);
            var isBaseline = c.Name == stats.Baseline;
            var (_, _, cell, against) = Standing(root, exam, stats, c);
            // Tries made, and planned when short, then what else the row's tries are: lost, not yet graded, the baseline. Stale Tries are not counted and are on no page: `auspex list` says them.
            var runs = string.Join(" · ", new[]
            {
                TriesMade(c.Made, c.Wanted),
                c.Lost > 0 ? $"{c.Lost} lost" : null, c.NotGraded > 0 ? $"{c.NotGraded} not yet graded" : null,
                isBaseline ? "baseline" : null,
            }.Where(x => x is not null));
            page.Append($"<div class=\"row cfg{(i == 0 ? " first" : "")}\" data-name=\"{E(c.Name)}\" data-labels=\"{E(System.Text.Json.JsonSerializer.Serialize(c.Labels.SelectMany(l => l.Value.Select(v => $"{l.Key}={v}"))))}\">")
                // Ticked, a configuration is one side of a comparison of the reader's choosing (page.js); one with no counted try has nothing to compare, and its box says so.
                .Append($"<div class=\"sub ra\"><span class=\"pick\"><wa-checkbox size=\"small\" {(counted.Count > 0 ? $"data-pick=\"{E(c.Name)}\"{(AgainstOf(stats, c) is { } parent ? $" data-from=\"{E(parent)}\"" : "")} aria-label=\"Compare {E(c.Name)}\"" : $"disabled aria-label=\"{E(c.Name)} has no tries to compare\"")}></wa-checkbox>")
                .Append($"<a class=\"name\" href=\"{ConfigurationAt(e.Id, c.Key)}\" title=\"{E(c.Says)}\">{Breakable(c.Name)}</a></span>")
                .Append($"<span class=\"num strong\">{(c.Tries is { Tries: > 0 } t ? $"{t.Passed} of {t.Tries}" : "<span class=\"dim regular\">–</span>")}</span>")
                .Append(string.Concat(columns.Select(column => Strip(column, counted, from)))).Append("</div>")
                .Append($"<div class=\"sub ra\"><span class=\"runs small dim num\">{runs}</span><span></span>")
                .Append(string.Concat(columns.Select(column => Met(column, counted, isBaseline ? "baseline" : cell is not null && column.In(cell) is { } m ? Assessed(m, c.Name, against, column.Cost) : ""))))
                .Append("</div></div>");
        }
        // The retired ones are out of the main list and one click away, each with its reason: nothing about them is deleted.
        if (named.Where(c => c.Retired is not null).ToList() is { Count: > 0 } retired)
        {
            page.Append($"<div class=\"row\" style=\"display:block\"><wa-details id=\"retired\" class=\"quiet\" appearance=\"plain\" summary=\"{retired.Count} retired\">")
                .Append("<div class=\"note\" style=\"padding:10px 0 4px\">A retired configuration keeps its tries, its predictions and its comparisons. Auspex makes no new tries of it until it is brought back.</div>");
            foreach (var c in retired)
                page.Append($"<div style=\"display:flex;flex-wrap:wrap;gap:6px 16px;align-items:baseline;padding:6px 0\"><a class=\"name\" href=\"{ConfigurationAt(e.Id, c.Key)}\">{E(c.Name)}</a>")
                    .Append($"<span class=\"small dim\">retired {E(Day(c.Retired!.Since))}{(everyScenario ? "" : $" · {c.Made} {(c.Made == 1 ? "try" : "tries")}{(scenario is null ? "" : $" in {E(scenario)}")}")}</span><span class=\"soft\">{E(c.Retired.Reason)}</span></div>");
            page.Append("</wa-details></div>");
        }
        if (stats.Practice is { } practice)
            page.Append($"<div class=\"row note\" style=\"display:block\"><a id=\"practice\" href=\"{U($"/{e.Id}/practice")}\">{practice.Tries} {(practice.Tries == 1 ? "practice try" : "practice tries")}</a> <span class=\"dim\">{(practice.Tries == 1 ? "It is" : "These are")} not counted as part of the exam's tries.</span></div>");
        if (Measured.Lost(root, exam).Lost is { Count: > 0 } lostTries)
            page.Append($"<div class=\"row note\" style=\"display:block\"><a id=\"lost\" href=\"{U($"/{e.Id}/lost")}\">{lostTries.Count} {(lostTries.Count == 1 ? "lost try" : "lost tries")}</a> <span class=\"dim\">{(lostTries.Count == 1 ? "It is" : "These are")} not counted as part of the exam's tries.</span></div>");
        if (EarlierLink(e) is { Length: > 0 } earlier) page.Append($"<div class=\"row note\" style=\"display:block\">{earlier}</div>");
        page.Append("</div></div></section>");
    }

    /// <summary>
    /// One configuration over every scenario, against the baseline: its tries that passed of its tries, then for each measure
    /// the one reading there is, across the scenarios compared, with how they point. No strip: a strip is one scenario's tries.
    /// </summary>
    static void AcrossRow(StringBuilder page, string root, Exam e, P.Exam exam, P.ConfigurationsFile stats, P.ConfigurationRow c, Column[] columns, bool first)
    {
        var total = stats.Totals?.FirstOrDefault(t => t.Name == c.Name);
        var isBaseline = c.Name == stats.Baseline;
        var (answer, refused) = AgainstOf(stats, c) is null || total is not { Tries: > 0 } ? (null, null) : Measured.Compare(root, exam, key => key == "configuration" ? c.Name : null, now: true);
        var one = answer?.ReadAsOne is null ? answer?.Cells.FirstOrDefault(k => k.State == "compared") : null;
        var runs = string.Join(" · ", new[] { total is not { Tries: > 0 } ? "not run yet" : $"{total.Tries} {(total.Tries == 1 ? "try" : "tries")}", isBaseline ? "baseline" : null, refused is null ? null : $"<span title=\"{E(refused)}\">not compared</span>" }.Where(x => x is not null));
        string Cell(Column column)
        {
            if (isBaseline) return "<span class=\"dim\">baseline</span>";
            var m = answer?.ReadAsOne is { } pooled ? column.Name switch { "Checks held" => pooled.Held, "Tool calls" => pooled.ToolCalls, "Tokens read" => pooled.Tokens, _ => pooled.Quality } : one is null ? null : column.In(one);
            if (m is null) return "<span class=\"dim\">–</span>";
            var points = m.Pointing is { } p ? Across(m, p, column.Cost) : "";
            return $"<span style=\"display:flex;flex-direction:column;gap:2px\"><span>{Assessed(m, c.Name, stats.Baseline!, column.Cost)}</span><span class=\"small dim\">{points}</span></span>";
        }
        page.Append($"<div class=\"row cfg{(first ? " first" : "")}\" data-name=\"{E(c.Name)}\" data-labels=\"{E(System.Text.Json.JsonSerializer.Serialize(c.Labels.SelectMany(l => l.Value.Select(v => $"{l.Key}={v}"))))}\">")
            .Append($"<div class=\"sub ra\" style=\"align-items:start\"><span class=\"pick\" style=\"flex-direction:column;align-items:flex-start\"><span><wa-checkbox size=\"small\" {(total is { Tries: > 0 } ? $"data-pick=\"{E(c.Name)}\"{(AgainstOf(stats, c) is { } parent ? $" data-from=\"{E(parent)}\"" : "")} aria-label=\"Compare {E(c.Name)}\"" : $"disabled aria-label=\"{E(c.Name)} has no tries to compare\"")}></wa-checkbox>")
            .Append($"<a class=\"name\" href=\"{U($"/{e.Id}/configuration/{c.Name}")}\" title=\"{E(c.Says)}\">{Breakable(c.Name)}</a></span><span class=\"runs small dim num\">{runs}</span></span>")
            .Append($"<span class=\"num strong\">{(total is { Tries: > 0 } ? $"{total.Passed} of {total.Tries}" : "<span class=\"dim regular\">–</span>")}</span>")
            .Append(string.Concat(columns.Select(Cell))).Append("</div></div>");
    }

    /// <summary>How the scenarios point under a word: "in 3 of 3 scenarios" when they all point the way the word says, else "lower in 2, higher in 1".</summary>
    static string Across(P.Measure m, P.Pointing p, bool cost)
    {
        var of = p.Better + p.Worse + p.NoDifference;
        var says = m.Confirmed || m.Assessment?.StartsWith("leans_") == true;
        if (says && (m.Direction == "better" ? p.Better : m.Direction == "worse" ? p.Worse : -1) == of) return $"in {of} of {of} scenarios";
        return ComparePage.Pointed(p, cost ? "fewer" : "higher", cost ? "more" : "lower");
    }

    /// <summary>A line to what the bank still holds from before the exam was stages and configurations; empty when there is nothing.</summary>
    static string EarlierLink(Exam e)
    {
        var tries = e.Earlier.Select(a => (a.Configuration, a.Staged ? "" : a.Stage, a.N)).Distinct().Count();
        return tries == 0 ? "" : $"<a id=\"earlier\" href=\"{U($"/{e.Id}/earlier")}\">{tries} earlier {(tries == 1 ? "attempt" : "attempts")}</a> <span class=\"dim\">made by an earlier version. In the bank, and not counted in the exam's results.</span>";
    }

    /// <summary>
    /// Of auspex's answer about a configuration, the one scenario that is this row's. Auspex compares the two in every
    /// scenario and reads them as one; a mark beside a row is about its own tries and nothing else (the user, 2026-11-27).
    /// </summary>
    internal static P.CellAnswer? Own(P.ComparisonAnswer? answer, string key) => answer?.Cells.FirstOrDefault(k => k.State == "compared" && k.Scenario == P.Scenarios.Split(key).Scenario);

    /// <summary>A configuration's labels as tags, as its author typed them.</summary>
    internal static string Labels(P.ConfigurationRow c) =>
        string.Concat(c.Labels.OrderBy(l => l.Key, StringComparer.Ordinal).SelectMany(l => l.Value.Select(v => $"<wa-badge class=\"tag tag-none\" appearance=\"outlined\">{E(l.Key)}={E(v)}</wa-badge>")));

    /// <summary>A configuration's name that wraps after a dot and never at a hyphen: <c>sonnet-revised.</c> over <c>bikekitchen</c>.</summary>
    internal static string Breakable(string name) =>
        name.Contains('.') ? string.Join(".<wbr>", name.Split('.').Select(part => $"<span class=\"nowrap\">{E(part)}</span>")) : E(name);

    /// <summary>
    /// A configuration's standing against the exam's baseline, as auspex compares them: the mark (no tries yet, or
    /// why it is not compared; never the verdict), auspex's answer, this row's scenario of it, and the other's name.
    /// </summary>
    /// <summary>What a configuration is compared with by default: the exam's baseline. Null for the baseline itself and when the exam names none.</summary>
    internal static string? AgainstOf(P.ConfigurationsFile stats, P.ConfigurationRow c) => stats.Baseline is { } baseline && baseline != c.Name ? baseline : null;

    internal static (string Mark, P.ComparisonAnswer? Answer, P.CellAnswer? Cell, string Against) Standing(string root, P.Exam exam, P.ConfigurationsFile stats, P.ConfigurationRow c)
    {
        var from = FromOf(stats, c);
        var counted = c.Tries?.Rows.Where(t => t.Invalid is null).ToList() ?? [];
        // Auspex's own comparison of this configuration with the baseline: the verdict, and each measure.
        var (answer, refused) = AgainstOf(stats, c) is null || from is null || counted.Count == 0 ? (null, null) : Measured.Compare(root, exam, key => key == "configuration" ? c.Name : null, now: true);
        var cell = Own(answer, c.Key);
        var against = AgainstOf(stats, c) ?? c.Name;

        var mark = counted.Count == 0 ? $"<wa-badge class=\"tag tag-none\" appearance=\"outlined\">{(c.NotGraded > 0 ? "not yet graded" : "no tries yet")}</wa-badge>"
        : refused is not null ? $"<wa-badge class=\"tag tag-none\" appearance=\"outlined\" title=\"{E(refused)}\">not compared{(c.NotGraded > 0 ? $" · {c.NotGraded} not yet graded" : "")}</wa-badge>"
        // Auspex's verdict is no badge beside a name (the user, 2026-11-30): the comparison page says it.
        : "";
        return (mark, answer, cell, against);
    }

    /// <summary>
    /// The row a configuration's strips are centred on: the exam's baseline, in the same scenario, or itself when
    /// it is the baseline or the exam names none. Null when that one has no tries.
    /// </summary>
    internal static P.ConfigurationRow? FromOf(P.ConfigurationsFile stats, P.ConfigurationRow c) =>
        stats.Configurations.FirstOrDefault(k => k.Name == (AgainstOf(stats, c) ?? c.Name) && P.Scenarios.Split(k.Key).Scenario == P.Scenarios.Split(c.Key).Scenario && k.Tries is { Tries: > 0 });

    /// <summary>A sorted list's middle.</summary>
    internal static double Middle(List<double> sorted) => sorted.Count % 2 == 1 ? sorted[sorted.Count / 2] : (sorted[sorted.Count / 2 - 1] + sorted[sorted.Count / 2]) / 2;

    internal static List<double>? Sorted(IEnumerable<P.TryRow>? rows, Column column) =>
        rows?.Select(column.Of).ToList() is { Count: > 0 } values && values.All(v => v is not null) ? values.Select(v => v!.Value).Order().ToList() : null;

    /// <summary>
    /// One measure of a row's tries as a strip centred on the baseline's median: a dot is one try, placed by how far it is
    /// from that median, and the band is the baseline's own lowest to highest. Layout, not a count. Empty when either side
    /// lacks the number, or the baseline's median is zero and "how far from it" has no scale.
    /// </summary>
    internal static string Strip(Column column, List<P.TryRow> counted, P.ConfigurationRow? reference)
    {
        var (sorted, centred) = (Sorted(counted, column), Sorted(reference?.Tries?.Rows.Where(t => t.Invalid is null), column));
        if (sorted is null || centred is null || Middle(centred) is not > 0) return "<span></span>";
        var centre = Middle(centred);
        string At(double x) => (50 + Math.Clamp((x / centre - 1) * 100, -200, 200) / 4).ToString("0.#", CultureInfo.InvariantCulture) + "%";
        var dots = string.Concat(sorted.Select(x => $"<span class=\"div-dot{(Math.Abs(x / centre - 1) > 2 ? " div-out" : "")}\" style=\"left:{At(x)}\"></span>"));
        return $"<span class=\"div\" role=\"img\" aria-label=\"{E(column.Name)}: {E(column.Said(sorted[0]))} to {E(column.Said(sorted[^1]))}\"><span class=\"div-band\" style=\"left:{At(centred[0])};width:calc({At(centred[^1])} - {At(centred[0])})\"></span><span class=\"div-zero\"></span>{dots}</span>";
    }

    /// <summary>Under a strip: the word for this measure against the baseline at the left, and the row's own median at the right.</summary>
    internal static string Met(Column column, List<P.TryRow> counted, string word)
    {
        if (Sorted(counted, column) is not { } sorted) return "<span class=\"met\"><span></span><span>–</span></span>";
        // Of the correctness checks that apply in the configuration, the same for each of its tries.
        var outOf = column.OutOf is null ? "" : $"<span class=\"dim regular\">/{counted.Max(column.OutOf)}</span>";
        return $"<span class=\"met\"><span>{word}</span><span><b>{E(column.Said(Middle(sorted)))}{outOf}</b></span></span>";
    }

    /// <summary>
    /// Auspex's one word for a measure (better, leans better, unclear, leans worse, worse), in the outcome's colour and with
    /// the marker only when confirmed, with what it rests on one hover away: the pairings, as auspex counted them. The Exam's
    /// page says the short word (the user, 2026-12-13): "better", "fewer", with no "than", since its row has no pair of values
    /// on either side; a cost is more or fewer. One scenario's measure among several only describes (rule 2 of
    /// plans/reading-across-scenarios.md): the bare direction, plain.
    /// </summary>
    internal static string Assessed(P.Measure m, string mine, string against, bool cost = false)
    {
        string Way(string direction) => cost ? direction == "better" ? "fewer" : "more" : direction;
        var counted = $"{Pairs(m, mine, against)} The {mine} try was higher in {m.Higher} of them, lower in {m.Lower}{(m.Tied > 0 ? $" and the same in {m.Tied}" : "")}.";
        if (m.Assessment is not { } assessment)
            return Tipped(E(m.Direction == P.Measure.NoDifference ? "no difference" : cost ? Way(m.Direction) : m.Direction == "better" ? "higher" : "lower"), counted);
        var why = m.Confirmed ? "A split this uneven is unlikely to be chance." : assessment == P.Measure.Unclear ? "That is too even to call either way." : m.TooFewBecause == P.Measure.Alike ? "Too alike for a difference to show." : m.TooFewBecause == P.Measure.FewTries ? "Too few tries for any difference to be confirmed." : "Most pairs go one way, but with this few tries that could still be chance.";
        var word = m.Confirmed ? Way(m.Direction) : assessment.StartsWith("leans_") ? $"leans {Way(assessment["leans_".Length..])}" : assessment == P.Measure.TooFew && m.TooFewBecause == P.Measure.Alike ? "too alike to tell" : Word(assessment);
        return Tipped(m.Confirmed ? ComparePage.Marker + E(word) : E(word), $"{counted} {why}", m.Confirmed ? $"confirmed d-{m.Direction}" : null);
    }

    internal static void Predictions(StringBuilder page, Exam e, List<P.PredictionReport> predictions, List<P.ConfigurationRow> named, string note, string none)
    {
        Section(page, "Predictions", note, "display:flex;flex-direction:column;gap:22px");
        if (predictions.Count == 0)
            page.Append($"<div class=\"said soft\">{E(none)}</div>");
        foreach (var p in predictions)
        {
            var ((mine, scenario), (against, _)) = (P.Scenarios.Split(p.Configuration), P.Scenarios.Split(p.Against));
            var compare = AnswerPages.Q($"/{e.Id}/compare", ("configuration", mine), ("against", against), ("scenario", scenario));
            var supported = p.Changes.Count(c => c.Outcome == P.PredictionOutcomes.Supported);
            // The pair first, since a prediction is about two configurations; then its name, as an agent says it; then the statement.
            page.Append($"<div style=\"min-width:760px\" id=\"prediction-{E(p.Name)}\"><div style=\"display:flex;flex-direction:column;gap:6px;padding-bottom:10px\">")
                .Append("<span style=\"display:flex;flex-wrap:wrap;gap:6px 12px;align-items:baseline\">")
                .Append($"<a class=\"claim\" href=\"{compare}\">{E(mine)} against {E(against)}</a>{(scenario is not null ? $"<span class=\"soft\">in {E(scenario)}</span>" : p.Across ? "<span class=\"soft\">across every scenario</span>" : "")}")
                .Append($"<span class=\"small dim\" title=\"This prediction's name\">{E(p.Name)}</span></span>")
                .Append(p.Note is { Length: > 0 } ? $"<span style=\"max-width:760px\">{E(p.Note)}</span>" : "")
                .Append("<span style=\"display:flex;flex-wrap:wrap;gap:6px 12px;align-items:baseline\" class=\"small\">")
                .Append($"<span class=\"soft\">{supported} of {p.Changes.Count} predicted {(p.Changes.Count == 1 ? "change" : "changes")} confirmed</span>")
                .Append(p.PostHoc ? $"<wa-badge class=\"tag\" appearance=\"outlined\" title=\"{E(string.Join(" ", p.Labels.Where(l => l.StartsWith("Post hoc"))))}\">post hoc</wa-badge>" : "")
                .Append(p.StandardChanged ? $"<wa-badge class=\"tag\" appearance=\"outlined\" title=\"{E(p.Labels.FirstOrDefault(l => l.StartsWith("The standard")) ?? "")}\">standard changed</wa-badge>" : "")
                .Append($"<span class=\"dim\">written {E(When(p.Written))}</span></span></div>")
                .Append("<div class=\"row row-head pred\"><span>Change predicted</span><span>Outcome</span><span>The author's reason</span></div>");
            foreach (var c in p.Changes)
            {
                var what = c.Check ?? P.Predictions.Metrics.GetValueOrDefault(c.Metric ?? "", c.Metric ?? "");
                var (word, tag) = c.Outcome switch
                {
                    P.PredictionOutcomes.Supported => ("supported", "tag tag-right"),
                    P.PredictionOutcomes.Contradicted => ("contradicted", "tag tag-wrong"),
                    P.PredictionOutcomes.NoDifference => ("no difference seen", "tag"),
                    P.PredictionOutcomes.Inconclusive => ("inconclusive", "tag tag-none"),
                    _ => ("not run", "tag tag-none"),
                };
                var evidence = c.Measure is { Median: { } a, OtherMedian: { } b } m
                    ? m.Direction == P.Measure.NoDifference && a == b ? $"{Number(a)}{(c.Check is null ? "" : " stages")} on both sides, in {c.Tries} against {c.AgainstTries} tries"
                        : $"{(c.Check is null ? "median" : "held in a median of")} {Number(a)} vs {Number(b)}{(c.Check is null ? "" : " stages")}, p = {Measured.PValue(m.P)}"
                    : c.Outcome == P.PredictionOutcomes.NotRun ? "a side has no graded try" : "";
                // What each side has, and whether that is enough to confirm anything.
                string Has(string name, int tries) => $"{E(name)} {(tries == 0 ? "not run yet" : $"{tries} {(tries == 1 ? "try" : "tries")}")}";
                var has = $"{Has(mine, c.Tries)} · {Has(against, c.AgainstTries)}{(c.Tries > 0 && c.AgainstTries > 0 && !c.CouldConfirm ? ": too few tries to confirm" : "")}";
                page.Append($"<div class=\"row pred\"><span><span class=\"soft\">{(c.Check is null ? "metric" : "check")}:</span> <b>{E(what)}</b>{(c.Check is null ? "" : " stages held")} {(c.Direction == P.Predictions.More ? "higher" : c.Direction == P.Predictions.Same ? "unchanged" : "lower")}</span>")
                    .Append($"<span class=\"outcome\"><span class=\"outcome-line\"><a href=\"{compare}\" style=\"text-decoration:none\" title=\"{E(c.Sentence)}\"><wa-badge class=\"{tag}\" appearance=\"outlined\">{word}</wa-badge></a>{(c.PostHoc ? $"<wa-badge class=\"tag\" appearance=\"outlined\" title=\"{E(p.Labels.FirstOrDefault(l => l.StartsWith($"Post hoc: {c.Check} ")) ?? "")}\">post hoc</wa-badge>" : "")}<span class=\"soft num\">{E(evidence)}</span></span>")
                    .Append($"<span class=\"small dim\">{has}</span></span><span class=\"small dim\">{E(c.Because ?? "")}</span></div>");
            }
            page.Append("</div>");
        }
        page.Append("</div></section>");
    }

    static void Stages(StringBuilder page, P.Exam exam, P.ConfigurationsFile stats)
    {
        var how = stats.Chained
            ? " This exam's stages are chained: they run in order in one workspace, so a stage meets what the stages before it left."
            : "";
        Section(page, "Stages", $"Stages divide the exam into chunks. Use stages to break a large exam into manageable pieces or combine several small tasks into a single exam.{how}");
        page.Append("<div style=\"min-width:620px\">");
        foreach (var s in stats.Stages)
            // In an exam with scenarios a stage is asked in one: the scenario heads its stages. What the scenario is, the Scenarios section says.
            page.Append(exam.Scenarios.FirstOrDefault(k => k.Stages.FirstOrDefault() == s.Id) is { } place ? $"<div class=\"row stage-in{(s == stats.Stages[0] ? " first" : "")}\"><span><span class=\"strong\">{E(place.Id)}</span> <span class=\"soft\">scenario</span></span></div>" : "")
                .Append($"<div class=\"row stages{(s.Place == 1 && exam.Scenarios.Count == 0 ? " first" : "")}\"><span class=\"dim num\">{(exam.Scenarios.FirstOrDefault(k => k.Stages.Contains(s.Id)) is { } within ? within.Stages.IndexOf(s.Id) + 1 : s.Place)}</span><span>{E(s.Id)}</span><span class=\"soft\">{E(s.About)}</span><span class=\"small dim r\">{s.Checks?.Count ?? 0} checks</span></div>");
        page.Append("</div></div></section>");
    }

    /// <summary>What each role decides, as the plain heading its checks are grouped under: a role is a category, so it gets no badge and no colour.</summary>
    internal static readonly Dictionary<string, (string Heading, string Decides)> RoleHeading = new()
    {
        [P.Roles.Correctness] = ("Correctness", RoleTag[P.Roles.Correctness].Says),
        [P.Roles.Integrity] = ("Integrity", RoleTag[P.Roles.Integrity].Says),
        [P.Roles.Quality] = ("Quality", RoleTag[P.Roles.Quality].Says),
        [P.Roles.Observation] = ("Observations", RoleTag[P.Roles.Observation].Says),
    };

    /// <summary>What a role decides, as a sentence: the heading's title, since the heading is the role alone.</summary>
    internal static string Decided(string role) => RoleHeading[role].Decides;

    /// <summary>An assessment as a page says it. The files' word is `too_few`; alone beside a count ("6/6, too few") it could be read as about the count.</summary>
    internal static string Word(string assessment) => assessment == P.Measure.TooFew ? "too few tries" : assessment.Replace('_', ' ');

    /// <summary>How a measure was compared, said plainly: every try of one side with every try of the other.</summary>
    internal static string Pairs(P.Measure m, string mine, string against) => $"Every {mine} try was compared with every {against} try, {m.Pairings} {(m.Pairings == 1 ? "pair" : "pairs")} in all.";

    static void Checks(StringBuilder page, P.Exam exam, P.ConfigurationsFile stats)
    {
        Section(page, "Checks", "Checks grade the agent's work during a run; they're the cornerstone of Auspex. We recommend you start with a few, then add more after reviewing transcripts.");
        var checks = stats.Stages.SelectMany(s => (s.Checks ?? []).Select(k => (Name: k.Key, Role: k.Value, Stage: s.Id))).GroupBy(k => k.Name)
            .Select(g => (Name: g.Key, g.First().Role, Stages: g.Count())).ToList();
        // Where every Check is asked of every Stage, a column saying so on each row says nothing.
        var asked = checks.Any(k => k.Stages != stats.Stages.Count);
        var columns = $"grid-template-columns:{KindColumns} minmax(0,1fr){(asked ? " 110px" : "")}";
        page.Append($"<div class=\"kinds\" style=\"min-width:760px\"><div class=\"row row-head\" style=\"{columns}\"><span>Kind</span><span>Check</span><span>What it asks</span>{(asked ? "<span class=\"r\">Asked of</span>" : "")}</div>");
        foreach (var role in RoleOrder.Where(r => checks.Any(k => k.Role == r)))
        {
            var lead = true;
            foreach (var k in checks.Where(k => k.Role == role))
            {
                var spec = exam.Stages.Select(s => exam.ChecksFor(s).GetValueOrDefault(k.Name)).FirstOrDefault(c => c is not null);
                page.Append($"<div class=\"row{(lead ? " lead" : "")}\" style=\"{columns}\">{Kind(role, lead)}{CheckNamed(role, k.Name)}")
                    .Append($"<span class=\"soft\">{E(spec is null ? "" : P.Checks.Describe(spec.Spec) ?? "")}</span>")
                    .Append(asked ? $"<span class=\"small dim r\">{(k.Stages == stats.Stages.Count ? "every stage" : $"{k.Stages} of {stats.Stages.Count} stages")}</span>" : "")
                    .Append("</div>");
                lead = false;
            }
        }
        page.Append("</div></div></section>");
    }

    /// <summary>The kind and check columns of a table of checks grouped by role (the canvas's "A2", 2026-12-17).</summary>
    internal const string KindColumns = "120px 180px";

    /// <summary>A role's name, on the first row of its checks only, so the kind hangs beside them; correctness and integrity carry the weight, quality and observations step down.</summary>
    internal static string Kind(string role, bool lead) =>
        lead ? $"<span class=\"role {Weight(role)}\" title=\"{Decided(role)}\">{RoleHeading[role].Heading}</span>" : "<span></span>";

    /// <summary>A check's name, as loud as its role.</summary>
    internal static string CheckNamed(string role, string check) => $"<span class=\"{(role is P.Roles.Correctness or P.Roles.Integrity ? "" : "soft")}\">{E(check)}</span>";

    static string Weight(string role) => role switch
    {
        P.Roles.Correctness or P.Roles.Integrity => "strong",
        P.Roles.Quality => "soft",
        _ => "dim",
    };

    internal static void Section(StringBuilder page, string heading, string note, string? bodyStyle = null, string? id = null) =>
        page.Append($"<section class=\"sec\"{(id is null ? "" : $" id=\"{id}\"")} aria-label=\"{E(heading)}\"><div class=\"sec-head\"><h2>{E(heading)}</h2><span class=\"note\">{E(note)}</span></div><div class=\"sec-body\"{(bodyStyle is null ? "" : $" style=\"{bodyStyle}\"")}>");

    internal static string Fact(string term, string html) => $"<div><dt>{E(term)}</dt><dd>{html}</dd></div>";

    /// <summary>
    /// What a page calls each kind of caution in its header. A caution is a fact there, never a paragraph (rule 5 of
    /// plans/reading-across-scenarios.md): the term, then each fact Auspex gave, a link to what it is about, with the whole
    /// sentence one hover away. A kind with no term here is said elsewhere on the page (too few tries in Results, the
    /// things the two differ in), is not about these tries (other comparisons), or is history that leaves no number mixed (the
    /// standard moved: every number reads the Checks as they are now), and stays in the JSON.
    /// </summary>
    static readonly Dictionary<string, string> CautionTerm = new()
    {
        [P.Caution.CheckErrored] = "A check errored",
        [P.Caution.AgentError] = "Agent exited on an error",
        [P.Caution.FailedIntegrity] = "Failed an integrity check",
        [P.Caution.Uncommitted] = "Made from uncommitted files",
        [P.Caution.Kept] = "Kept as the same thing",
        [P.Caution.OtherRunner] = "Made with another runner",
        [P.Caution.StartSpread] = "Not all from one start",
        [P.Caution.Apart] = "Sides made",
        [P.Caution.OneSide] = "Asked of one side only",
    };

    /// <summary>A header's facts for its cautions, one a kind, in the order Auspex gave them.</summary>
    internal static string CautionFacts(IEnumerable<P.Caution>? cautions) => string.Concat((cautions ?? []).Where(c => CautionTerm.ContainsKey(c.Kind)).GroupBy(c => c.Kind)
        .Select(g => Fact(CautionTerm[g.Key], string.Join("; ", g.Select(c => c.Address is { } to
            ? $"<a href=\"{E(to)}\" title=\"{E(c.Sentence)}\">{E(c.Fact)}</a>"
            : $"<span title=\"{E(c.Sentence)}\">{E(c.Fact)}</span>")))));

    internal static string Number(double x) => x.ToString("0.##", CultureInfo.InvariantCulture);
    internal static string Count(double x) => x.ToString("0.#", CultureInfo.InvariantCulture);
    internal static string Tokens(double x) => x >= 1e6 ? (x / 1e6).ToString("0.00", CultureInfo.InvariantCulture) + "M" : x >= 1e3 ? (x / 1e3).ToString("0", CultureInfo.InvariantCulture) + "k" : Count(x);
    internal static string Time(double ms) => Math.Round(ms / 1000) is var s && s >= 60 ? $"{(int)(s / 60)}m {(int)(s % 60):00}s" : $"{s:0}s";
}
