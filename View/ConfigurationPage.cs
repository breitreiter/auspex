using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using P = Auspex;
using static Auspex.View.Pages;
using static Auspex.View.ExamPage;

namespace Auspex.View;

/// <summary>
/// The page of one configuration, as agreed on the canvas (2026-12-09): a report on how this one did, in every scenario,
/// and no comparison (the comparison's page compares). What it is at the top; then its results a scenario a row, where
/// its tries went wrong and why, the predictions that name it, each check's count by scenario, what recurs as friction,
/// and every try. Every number is auspex's (Measured.cs).
/// </summary>
static class ConfigurationPage
{
    public static string Render(string root, Exam e, string key, string? scenario = null)
    {
        var (exam, problem) = Measured.Load(root, e.Id);
        // By its name; a unit's key (a name in one scenario) is read as the name.
        var name = exam is null ? key : exam.Configurations.Wholes.ContainsKey(key) ? key : exam.Configurations.Of(key)?.Name ?? key;
        var units = exam?.Configurations.Wholes.ContainsKey(name) == true ? exam.Configurations.Named(name) : [];
        var (report, reportProblem) = exam is null ? (null, problem) : Measured.Report(root, exam);
        var page = Open($"{name} · {e.Id}", [("exams", "/"), (e.Id, e.Path), (name, null)], style: "one", share: ExamJson(e.Id));
        if (exam is null || units.Count == 0 || report is null)
        {
            page.Append($"<header><span class=\"kind\">configuration</span><h1 class=\"title\">{E(key)}</h1></header>")
                .Append($"<div class=\"said\"><b>{(exam is not null && units.Count == 0 && problem is null ? "Not a configuration of this exam now." : "Auspex cannot read this exam as it stands, so nothing is counted here.")}</b></div><pre class=\"mono small soft\">{E(problem ?? reportProblem ?? "")}</pre>");
            return Close(page);
        }
        var stats = report.Stats;
        var whole = exam.Configurations.Wholes[name];
        // The configuration in each scenario, in the exam's order: a row of the report each.
        var rows = units.Select(u => (Unit: u, Row: stats.Configurations.First(r => r.Key == u.Key))).ToList();
        var total = stats.Totals?.FirstOrDefault(t => t.Name == name);
        var made = rows.SelectMany(r => r.Row.Tries?.Rows ?? []).Select(t => Day(t.Made)).Where(d => d.Length > 0).Distinct().ToList();
        var labels = string.Join(" · ", whole.Labels.OrderBy(l => l.Key, StringComparer.Ordinal).SelectMany(l => l.Value.Select(v => $"{E(l.Key)} {E(v)}")));

        page.Append("<header style=\"display:flex;flex-direction:column;gap:10px\"><span class=\"kind\">configuration</span>")
            .Append($"<h1 class=\"title\">{E(name)}</h1>")
            .Append(whole.Note is { } note ? $"<p class=\"desc\">{E(note)}</p>" : "")
            .Append("<dl class=\"facts\">")
            .Append(Fact("Who does the work", E(exam.Configurations.Who(name))))
            .Append(whole.Set.Count == 0 ? "" : Fact("Sets", string.Join(" · ", whole.Set.Select(s => $"<span title=\"{E($"{s.Key} = {Whole(s.Value)}")}\">{E(s.Key)} {E(Short(s.Value))}</span>"))))
            .Append(whole.Files.Count == 0 ? "" : Fact("Lays files", string.Join(" · ", whole.Files.Select(f => E(f.Files.Path ?? $"{f.Files.Git} at {f.Files.Rev?[..Math.Min(7, f.Files.Rev.Length)]}")))))
            .Append(labels.Length == 0 ? "" : Fact("Labels", labels))
            .Append(Fact("Tries", (total?.Tries ?? 0).ToString()))
            .Append(total is { Tries: > 0 } ? Fact("Tries that got it right", $"{total.Passed} of {total.Tries}") : "")
            .Append(made.Count == 0 ? "" : Fact("Made", E(made.Count == 1 ? made[0] : $"{made[0]} to {made[^1]}")))
            .Append("</dl></header>");
        if (rows[0].Row.Retired is { } retired)
            page.Append($"<div class=\"said\"><b>Retired {E(retired.Since)}.</b> <span class=\"soft\">{E(retired.Reason)} Its tries, predictions and comparisons are kept, and auspex makes no new tries of it until it is brought back.</span></div>");
        foreach (var move in (stats.StandardMoved ?? []).Where(m => rows.Any(r => m.Configurations.Contains(r.Unit.Key))))
            page.Append($"<div class=\"said\"><b>The standard moved.</b> <span class=\"soft\">{E(move.Sentence)}</span></div>");
        if (rows.Any(r => r.Row.NotGraded > 0))
            page.Append("<div class=\"said soft\">Some of its tries are not yet graded under the checks as they are now, and are in no number here. Grading the exam brings them in; nothing has to be run again.</div>");

        var ran = rows.Where(r => r.Row.Tries is { Tries: > 0 }).ToList();
        Results(page, e, name, rows);
        if (ran.Count > 0) Stages(page, e, ran);
        Predictions(page, e, (stats.Predictions ?? []).Where(p => P.Scenarios.Split(p.Configuration).Configuration == name || P.Scenarios.Split(p.Against).Configuration == name).ToList(),
            stats.Configurations, $"Every prediction that names {name}, on either side.", $"No prediction names {name}.");
        if (ran.Count > 0)
        {
            Checks(page, exam, ran);
            Friction(page, e, report, ran);
            Tries(page, e, report, stats, ran);
        }
        return Close(page);
    }

    /// <summary>A scenario's name for a heading or a column; the one scenario of an exam with no names is said plainly.</summary>
    static string Place(P.Configuration unit, string unnamed) => unit.Scenario is { } s ? E(s) : unnamed;

    /// <summary>How it did in each scenario, a row each: its typical try, then its lowest and highest. Nothing is compared here.</summary>
    static void Results(StringBuilder page, Exam e, string name, List<(P.Configuration Unit, P.ConfigurationRow Row)> rows)
    {
        Section(page, "Results", $"How {name} did in each scenario: its typical try, then its lowest and highest.");
        var columns = ColumnsFor(rows.Select(r => r.Row));
        page.Append(Wide(columns)).Append("<div class=\"row row-head ra\"><span>Scenario</span>").Append(string.Concat(columns.Select(c => $"<span>{E(c.Name)}</span>"))).Append("</div>");
        foreach (var ((unit, row), i) in rows.Select((r, i) => (r, i)))
        {
            var counted = row.Tries?.Rows.Where(t => t.Invalid is null).ToList() ?? [];
            string Typical(Column column) => Sorted(counted, column) is { } sorted ? $"<span class=\"met\"><span class=\"typical\">{E(column.Said(Middle(sorted)))}{OutOf(column, counted)}</span></span>" : "<span class=\"met\"><span>–</span></span>";
            string Spread(Column column) => Sorted(counted, column) is { } sorted
                ? $"<span class=\"met\"><span>{(sorted[0] == sorted[^1] ? $"{E(column.Said(sorted[0]))}{OutOf(column, counted)}" : $"{E(column.Said(sorted[0]))}{OutOf(column, counted)} to {E(column.Said(sorted[^1]))}{OutOf(column, counted)}")}</span></span>" : "<span class=\"met\"><span></span></span>";
            var tries = row.Made == 0 ? "not run yet" : $"<a href=\"#tries-{E(unit.Scenario ?? "")}\">{(row.Made < row.Wanted ? $"{row.Made} of {row.Wanted} tries" : $"{row.Made} {(row.Made == 1 ? "try" : "tries")}")}</a>";
            var stale = row.Stale > 0 ? $" · <a href=\"{AnswerPages.Q($"/{e.Id}/stale", ("configuration", name), ("scenario", unit.Scenario))}\">{row.Stale} stale</a>" : "";
            page.Append($"<div class=\"row cfg{(i == 0 ? " first" : "")}\"><div class=\"sub ra\"><span class=\"strong\">{Place(unit, "Every try")}</span>{string.Concat(columns.Select(Typical))}</div>")
                .Append($"<div class=\"sub ra\"><span class=\"small dim\">{tries}{stale}</span>{string.Concat(columns.Select(Spread))}</div></div>");
        }
        page.Append("</div></div></section>");
    }

    static string OutOf(Column column, List<P.TryRow> counted) => column.OutOf is null ? "" : $"/{counted.Max(column.OutOf)}";

    /// <summary>Where its tries went wrong, a stage a row: in how many tries the stage went right, and each reason once with the checks that gave it.</summary>
    static void Stages(StringBuilder page, Exam e, List<(P.Configuration Unit, P.ConfigurationRow Row)> ran)
    {
        const string columns = "grid-template-columns:238px 130px minmax(0,1fr);align-items:baseline;padding:8px 0";
        Section(page, "Stages", "Where tries went wrong, and why.");
        page.Append($"<div style=\"min-width:760px\"><div class=\"row row-head\" style=\"{columns}\"><span>Stage</span><span>Right in</span><span>What went wrong</span></div>");
        foreach (var ((unit, row), i) in ran.Select((r, i) => (r, i)))
        {
            if (unit.Scenario is not null) page.Append($"<div class=\"row stage-in{(i == 0 ? " first" : "")}\"><span><span class=\"strong\">{E(unit.Scenario)}</span> <span class=\"soft\">scenario</span></span></div>");
            foreach (var s in row.Tries!.Stages)
            {
                // One line a reason: the checks that failed for it, in how many tries, and a try to open. Each count is auspex's, by check.
                var wrong = (s.DidNotHold ?? []).GroupBy(f => (f.Reason ?? "").Split('\n')[0].Trim()).Select(g =>
                {
                    var counts = g.Select(f => f.Tries).Distinct().ToList();
                    var failed = counts.Count == 1 ? $"in {counts[0]} of {s.Graded} tries · failed {E(string.Join(", ", g.Select(f => f.Check)))}" : $"failed {E(string.Join(", ", g.Select(f => $"{f.Check} in {f.Tries}")))} of {s.Graded} tries";
                    var first = g.First();
                    var see = first.Try is { } id ? $" · <a href=\"{U($"/{e.Id}/try/{id}/{s.Id}")}?check={Uri.EscapeDataString(first.Check)}\">see a try</a>" : "";
                    return $"<span class=\"stack\"><span>{E(g.Key.Length > 0 ? g.Key : "no reason given")}</span><span class=\"small dim\">{failed}{see}</span></span>";
                }).ToList();
                page.Append($"<div class=\"row\" style=\"{columns}\"><span>{E(s.Id)}</span><span class=\"num{(s.Right < s.Of ? " wrong" : "")}\">{s.Right} of {s.Of} tries</span>")
                    .Append($"<span class=\"stack\" style=\"gap:6px\">{(wrong.Count > 0 ? string.Concat(wrong) : "<span class=\"soft\">nothing: every check held</span>")}</span></div>");
            }
        }
        page.Append("</div></div></section>");
    }

    /// <summary>Each check under its role, a column a scenario: the times it passed of the times it was asked. A failed correctness or integrity check is in the bad outcome's colour; an observation never is.</summary>
    static void Checks(StringBuilder page, P.Exam exam, List<(P.Configuration Unit, P.ConfigurationRow Row)> ran)
    {
        var columns = $"grid-template-columns:238px repeat({ran.Count},96px) minmax(0,1fr);align-items:baseline;padding:8px 0";
        Section(page, "Checks", ran.Count > 1 ? "Tries that passed each check, in each scenario." : "Tries that passed each check.");
        page.Append($"<div style=\"min-width:760px\"><div class=\"row row-head\" style=\"{columns}\"><span>Check</span>{string.Concat(ran.Select(r => $"<span>{Place(r.Unit, "Passed")}</span>"))}<span>What it asks</span></div>");
        var checks = ran.SelectMany(r => r.Row.Tries!.Checks ?? []).GroupBy(k => k.Check).Select(g => (Check: g.Key, g.First().Role)).ToList();
        var first = true;
        foreach (var role in RoleOrder.Where(r => checks.Any(k => k.Role == r)))
        {
            var (heading, decides) = RoleHeading[role];
            page.Append($"<div class=\"row stage-in{(first ? " first" : "")}\"><span style=\"grid-column:1/-1\"><span class=\"strong\" title=\"{Decided(role)}\">{heading}</span></span></div>");
            first = false;
            foreach (var k in checks.Where(k => k.Role == role))
            {
                var spec = exam.Stages.Select(s => exam.ChecksFor(s).GetValueOrDefault(k.Check)).FirstOrDefault(s => s is not null);
                page.Append($"<div class=\"row\" style=\"{columns}\"><span>{E(k.Check)}</span>")
                    .Append(string.Concat(ran.Select(r => r.Row.Tries!.Checks?.FirstOrDefault(o => o.Check == k.Check) is { } rate
                        ? $"<span class=\"num{(role is P.Roles.Correctness or P.Roles.Integrity && rate.Held < rate.Asked ? " wrong" : "")}\">{rate.Held}/{rate.Asked}</span>" : "<span class=\"dim\">–</span>")))
                    .Append($"<span class=\"small dim\">{E(spec is null ? "" : P.Checks.Describe(spec.Spec) ?? "")}</span></div>");
            }
        }
        page.Append("</div></div></section>");
    }

    /// <summary>What recurs as friction across the tries, unrolled and uncoloured: what happened, where, and in how many tries; under each, a link to every stage of every try where it happened, at the step.</summary>
    static void Friction(StringBuilder page, Exam e, Measured.Reported report, List<(P.Configuration Unit, P.ConfigurationRow Row)> ran)
    {
        const string columns = "grid-template-columns:minmax(0,1fr) 200px 110px;align-items:baseline;padding:8px 0";
        Section(page, "Friction", "Instances where the agent performed fruitless work, back-tracked, or otherwise appeared to be struggling with the environment or available tools.");
        var read = ran.Select(r => (r.Unit, r.Row, Friction: report.Friction.Configurations.FirstOrDefault(v => v.Id == r.Unit.Key))).Where(r => r.Friction is not null && r.Row.Tries!.Flagged is not null).ToList();
        if (read.Count == 0)
        {
            page.Append("<div class=\"said soft\">Friction has not been read on every stage of these tries.</div></div></section>");
            return;
        }
        // How much, before what: flagged steps a try in each scenario, as a line over the table and not a row of it.
        page.Append($"<div class=\"small dim\" style=\"padding-bottom:8px\">Flagged steps per try: {string.Join(" · ", read.Select(r => $"{Place(r.Unit, "every try")} {Number(r.Friction!.PerTry)}"))}</div>");
        if (read.All(r => r.Friction!.Kinds.Count == 0))
        {
            page.Append("<div class=\"said soft\">None flagged.</div></div></section>");
            return;
        }
        page.Append($"<div style=\"min-width:780px\"><div class=\"row row-head\" style=\"{columns}\"><span>What happened</span><span>Where</span><span class=\"r\">In tries</span></div>");
        foreach (var (unit, _, friction) in read)
            foreach (var k in friction!.Kinds.OrderByDescending(k => k.PerTry))
            {
                // Under each line, every stage of every try where it happened, each opening the step it was first flagged at.
                var links = (k.Places ?? []).Select(w => report.TryIds.TryGetValue((unit.Key, w.Try), out var id)
                    ? $"<a class=\"mono\" href=\"{U($"/{e.Id}/try/{id}/{w.Stage}")}#s{E(w.Step)}\">{E(id)}{(k.Stages.Count > 1 ? $" {E(w.Stage)}" : "")}</a>" : "").Where(l => l.Length > 0).ToList();
                var where = string.Join(" · ", new[] { unit.Scenario, string.Join(", ", k.Stages) }.Where(x => x is { Length: > 0 }));
                page.Append($"<div class=\"row fr-kind\"><div style=\"display:grid;{columns};padding:0;gap:8px 20px\"><span>{E(Happened(k.Label))}{(k.Detail is { Length: > 0 } detail ? $": <span class=\"mono\">{E(detail)}</span>" : "")}</span>")
                    .Append($"<span class=\"soft\">{E(where)}</span><span class=\"r num\">{k.In} of {k.Of}</span></div>")
                    .Append(links.Count > 0 ? $"<div class=\"fr-where small\">{string.Join(" ", links)}</div>" : "").Append("</div>");
            }
        page.Append("</div></div></section>");
    }

    /// <summary>Every try, under the scenario it ran in; each opens the try. Where a scenario has several stages, each is a square that opens that stage: filled is right, hollow is wrong, dashed did not run.</summary>
    static void Tries(StringBuilder page, Exam e, Measured.Reported report, P.ConfigurationsFile stats, List<(P.Configuration Unit, P.ConfigurationRow Row)> ran)
    {
        var staged = ran.Any(r => r.Row.Stages.Count > 1);
        var columns = $"grid-template-columns:238px 130px {(staged ? "minmax(120px,1fr) " : "")}repeat(5,minmax(80px,1fr));align-items:baseline;padding:8px 0";
        Section(page, "Tries", "Every try of this configuration. Each opens the try.", id: "tries");
        page.Append($"<div style=\"min-width:880px\"><div class=\"row row-head\" style=\"{columns}\"><span>Try</span><span>Made</span>{(staged ? "<span>Stages, in order</span>" : "")}<span class=\"r\">Checks held</span><span class=\"r\">Flagged steps</span><span class=\"r\">Tool calls</span><span class=\"r\">Tokens read</span><span class=\"r\">Time</span></div>");
        foreach (var ((unit, row), i) in ran.Select((r, i) => (r, i)))
        {
            page.Append($"<div class=\"row stage-in{(i == 0 ? " first" : "")}\" id=\"tries-{E(unit.Scenario ?? "")}\"><span>{(unit.Scenario is { } place ? $"<span class=\"strong\">{E(place)}</span> <span class=\"soft\">scenario</span>" : "")}</span></div>");
            foreach (var t in row.Tries!.Rows)
            {
                var id = report.TryIds.GetValueOrDefault((unit.Key, t.N));
                string Href(string? stage) => id is null ? "" : $" href=\"{U(stage is null ? $"/{e.Id}/try/{id}" : $"/{e.Id}/try/{id}/{stage}")}\"";
                var squares = !staged ? "" : "<span class=\"sqs\">" + string.Concat(t.Stages.Select((s, at) =>
                {
                    var (kind, word) = s.Result switch { "right" => ("sq-right", "right"), "wrong" => ("sq-wrong", "wrong"), "invalid" => ("sq-wrong", "not counted"), "not_reached" => ("sq-lost", "not reached"), _ => ("sq-lost", "undecided") };
                    var label = $"Try {t.N}, stage {at + 1}, {s.Id}: {word}";
                    return $"<a class=\"sq {kind}\"{Href(s.Id)} title=\"{E(label)}\" aria-label=\"{E(label)}\"></a>";
                })) + "</span>";
                page.Append($"<div class=\"row\" style=\"{columns}\"><a{Href(null)} class=\"mono\">{E(id ?? $"try {t.N}")}</a>")
                    .Append($"<span class=\"soft\">{E(Day(t.Made))}{(t.Invalid is { } why ? $" <span class=\"small dim\" title=\"{E(why)}\">· not counted</span>" : "")}</span>{squares}")
                    .Append($"<span class=\"r num\">{t.Held}/{t.Of}</span><span class=\"r num\">{(t.Flagged is { } f ? f.ToString() : "–")}</span>")
                    .Append($"<span class=\"r num\">{(t.ToolCalls is { } calls ? calls.ToString() : "–")}</span><span class=\"r num\">{(t.TokensIn is { } tokens ? E(Tokens(tokens)) : "–")}</span><span class=\"r num\">{(t.DurationMs is { } ms ? E(Time(ms)) : "–")}</span></div>");
            }
            foreach (var l in stats.Lost.Where(l => l.Configuration == unit.Key))
                page.Append($"<div class=\"row small dim\" style=\"display:block\">Try {l.N} is lost and counted nowhere, at {E(l.At)}: {E(l.Why)}</div>");
        }
        page.Append("</div></div></section>");
    }

    /// <summary>A friction label in words, from the sentence auspex defines it by ("a step where the agent ran --help" as "ran --help"); a label with no definition is itself.</summary>
    static string Happened(string label) =>
        (P.Friction.LabelDefs.FirstOrDefault(l => l.Name == label).Describes ?? P.FrictionReader.LabelDefs.FirstOrDefault(l => l.Name == label).Describes) is { } says ? says.Replace("a step where the agent ", "").Replace("a step where ", "") : label;

    /// <summary>A parameter's value in full, as its author wrote it.</summary>
    static string Whole(JsonNode? value) => value is JsonValue ? value.ToString() : value?.ToJsonString() ?? "";

    /// <summary>The same for a fact: a tree by its path, a revision or other long word by its first seven characters.</summary>
    static string Short(JsonNode? value) =>
        value is JsonObject tree && (tree["path"] ?? tree["git"]) is { } source ? source.ToString()
        : Whole(value) is var text && text.Length > 24 && !text.Contains(' ') ? text[..7] : Whole(value);

    static string Day(string? made) =>
        made is not null && DateTime.TryParse(made, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var at) ? at.ToString("d MMM yyyy", CultureInfo.InvariantCulture) : made ?? "";
}
