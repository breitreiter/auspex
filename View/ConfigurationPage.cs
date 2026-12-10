using System.Globalization;
using System.Text;
using P = Auspex;
using static Auspex.View.Pages;
using static Auspex.View.ExamPage;

namespace Auspex.View;

/// <summary>
/// The page of one configuration in one scenario, as designed on the canvas (2026-11-26 and 27): against the one it was
/// made from on five measures, what was predicted of it, each stage as outcomes and plain statistics, each check's rate, what recurs as
/// friction, and every try with the shape of its stages. Every number is auspex's (Measured.cs). A try's squares open
/// that stage of that try, which is how a person gets from here to what happened.
/// </summary>
static class ConfigurationPage
{
    /// <summary>An exam's scenarios as tabs, each a link to the same thing there; nothing in an exam with one.</summary>
    internal static string ScenarioTabs(P.Exam exam, Func<string, string> at, string? on) =>
        exam.Scenarios.Count == 0 ? "" : "<nav class=\"tabs sub\" aria-label=\"Scenario\"><span class=\"tab-kind small dim\">Scenario</span>"
            + string.Concat(exam.Scenarios.Select(s => $"<a class=\"tab{(s.Id == on ? " tab-on" : "")}\" href=\"{at(s.Id)}\"{(s.Id == on ? " aria-current=\"page\"" : "")} title=\"{E(s.About ?? "")}\">{E(s.Id)}</a>")) + "</nav>";

    public static string Render(string root, Exam e, string key, string? scenario = null)
    {
        var (exam, problem) = Measured.Load(root, e.Id);
        // By its name and the scenario asked for; by the name alone, in the first scenario; or by a key nothing declared now answers to.
        var c = (scenario is { Length: > 0 } ? exam?.Configurations.Of(P.Scenarios.Unit(key, scenario)) : null) ?? exam?.Configurations.Of(key) ?? (scenario is { Length: > 0 } ? null : exam?.Configurations.Named(key).FirstOrDefault());
        var (report, reportProblem) = exam is null ? (null, problem) : Measured.Report(root, exam);
        var row = c is null ? null : report?.Stats.Configurations.FirstOrDefault(r => r.Key == c.Key);
        var page = Open($"{Named(c?.Name, key)} · {e.Id}", [("exams", "/"), (e.Id, e.Path), (c?.Said ?? "configuration", null)], style: "one", share: ExamJson(e.Id));
        if (exam is null || c is null || report is null || row is null)
        {
            page.Append($"<header><span class=\"kind\">configuration</span><h1 class=\"title\">{E(key)}</h1></header><div class=\"said\"><b>")
                .Append(exam is null || report is null ? "Auspex cannot read this exam as it stands." : "Not a configuration of this exam now.")
                .Append($"</b></div><pre class=\"mono small soft\">{E(problem ?? reportProblem ?? "")}</pre>");
            return Close(page);
        }
        var stats = report.Stats;
        var named = stats.Configurations;
        var from = ExamPage.FromOf(stats, row);
        var whole = ExamPage.AgainstOf(stats, row) is null;
        var tries = row.Tries;
        var counted = tries?.Rows.Where(t => t.Invalid is null).ToList() ?? [];
        var name = Named(c.Name, c.Key);
        var (answer, refused) = whole || from is null || counted.Count == 0 ? (null, null) : Measured.Compare(root, exam, q => q == "configuration" ? c.Name : null, now: true);
        var cell = ExamPage.Own(answer, c.Key);
        var against = ExamPage.AgainstOf(stats, row) ?? c.Name;

        var mark = refused is not null ? $"<wa-badge class=\"tag tag-none\" appearance=\"outlined\" title=\"{E(refused)}\">not compared{(row.NotGraded > 0 ? $" · {row.NotGraded} not yet graded" : "")}</wa-badge>" : "";
        var made = (tries?.Rows ?? []).Select(t => t.Made).Where(m => m is not null).Select(m => m![..Math.Min(10, m!.Length)]).Distinct().Order().ToList();
        page.Append("<header style=\"display:flex;flex-direction:column;gap:10px\"><span class=\"kind\">configuration</span>")
            .Append($"<div style=\"display:flex;flex-wrap:wrap;gap:10px 16px;align-items:center\"><h1 class=\"title\">{E(c.Name)}</h1>{mark}{(row.Retired is null ? "" : "<wa-badge class=\"tag tag-none\" appearance=\"outlined\">retired</wa-badge>")}</div>")
            .Append($"<p class=\"desc\">{E(row.Says)} {ExamPage.Labels(row)}</p><dl class=\"facts\">")
            .Append(Fact("Tries", $"{row.Made} of {row.Wanted}{(row.Lost > 0 ? $" <span class=\"dim regular\">· {row.Lost} lost</span>" : "")}{(row.NotGraded > 0 ? $" <span class=\"dim regular\">· {row.NotGraded} not yet graded</span>" : "")}"))
            .Append(tries is null ? "" : Fact("Tries passed", $"{tries.Passed} of {tries.Tries}"))
            .Append(made.Count == 0 ? "" : Fact("Made", E(made.Count == 1 ? made[0] : $"{made[0]} to {made[^1]}")))
            .Append("</dl>").Append(ScenarioTabs(exam, s => ConfigurationAt(e.Id, P.Scenarios.Unit(c.Name, s)), c.Scenario)).Append("</header>");
        if (row.Retired is { } retired)
            page.Append($"<div class=\"said\"><b>Retired {E(retired.Since)}.</b> <span class=\"soft\">{E(retired.Reason)} Its tries, predictions and comparisons are kept, and auspex makes no new tries of it until it is brought back.</span></div>");
        foreach (var move in (stats.StandardMoved ?? []).Where(m => m.Configurations.Contains(c.Key)))
            page.Append($"<div class=\"said\"><b>The standard moved.</b> <span class=\"soft\">{E(move.Sentence)}</span></div>");

        if (counted.Count == 0)
        {
            page.Append($"<div class=\"said soft\">{(row.NotGraded > 0 ? "Its tries are not yet graded under the checks as they are now, so nothing is counted. Grading the exam brings them in; nothing has to be run again." : "No tries yet.")}</div>");
            Values(page, exam, c);
            return Close(page);
        }

        // Against the one it was made from, or alone when it was made from nothing or that one has no tries.
        var compare = AnswerPages.Q($"/{e.Id}/compare", ("configuration", c.Name), ("scenario", c.Scenario));
        page.Append($"<section class=\"sec\" aria-label=\"Measures\"><div class=\"sec-head\"><h2>{(whole || from is null ? "Measures" : $"vs {E(against)}")}</h2><span class=\"note\">")
            .Append(whole ? "" : from is null ? $"{E(against)}, which it was made from, has no tries here, so nothing is compared."
                : $"Made from <a href=\"{ConfigurationAt(e.Id, from.Key)}\">{E(against)}</a>. <a href=\"{compare}\">Open {E(c.Name)} vs {E(against)}</a>")
            .Append("</span></div><div class=\"sec-body\"><div class=\"five\" style=\"min-width:820px\">")
            .Append(string.Concat(Columns.Select(column => Cell(column, counted, from, whole, cell, against, labelled: true))))
            .Append("</div></div></section>");

        Predictions(page, e, (stats.Predictions ?? []).Where(p => p.Configuration == c.Key).ToList(), named, "What was predicted for this configuration, and how that turned out.", "No predictions for this configuration.");
        Stages(page, e, stats, tries!);
        Checks(page, exam, tries!, whole ? null : from, name);
        Friction(page, e, report, c.Key, tries!);
        Tries(page, e, report, c.Key, tries!, stats);
        Values(page, exam, c);
        return Close(page);
    }

    /// <summary>Each stage across the tries: the share of its correctness checks a try held, as average, lowest and highest, in how many tries it went right, and what did not hold.</summary>
    static void Stages(StringBuilder page, Exam e, P.ConfigurationsFile stats, P.ConfigurationTries tries)
    {
        Section(page, "Stages", "Stages are defined by the exam. A try is one attempt at the exam by this configuration. Right means that all the stage's correctness checks passed. Each percentage is the share of the stage's correctness checks that held in a try: the average across tries, then the lowest and the highest try.");
        page.Append("<div style=\"min-width:860px\"><div class=\"row row-head grid\"><span>Stage</span><span class=\"r\">Checks</span><span class=\"r\">Average</span><span class=\"r\">Lowest</span><span class=\"r\">Highest</span><span class=\"r\">Right in</span><span>Did not hold</span></div>");
        foreach (var s in tries.Stages)
        {
            var info = stats.Stages.FirstOrDefault(i => i.Id == s.Id);
            var notHeld = s.DidNotHold is { Count: > 0 } failed
                ? string.Concat(failed.Select(f => $"<span class=\"stack\"><span><span class=\"mono\">{E(f.Check)}</span> <span class=\"soft\">in {f.Tries} of {s.Graded} tries</span></span>{Reason(e.Id, s.Id, f.Check, f.Reason, f.Try)}</span>"))
                : "<span class=\"soft\">all held</span>";
            page.Append($"<div class=\"row grid\" style=\"padding:10px 0\"><span class=\"stack\"><span class=\"mono\">{info?.Place}. {E(s.Id)}</span><span class=\"small dim\">{E(info?.About ?? "")}</span></span>")
                .Append($"<span class=\"r num soft\">{s.Checks}</span>")
                .Append($"<span class=\"r num{(s.Right == 0 && s.Of > 0 ? " wrong" : "")} strong\">{Share(s.Average)}</span><span class=\"r num soft\">{Share(s.Share?.Min)}</span><span class=\"r num soft\">{Share(s.Share?.Max)}</span>")
                .Append($"<span class=\"r num soft\">{s.Right} of {s.Of} tries</span><span class=\"stack\" style=\"gap:6px\">{notHeld}</span></div>");
        }
        page.Append("</div></div></section>");
    }

    /// <summary>Each check's rate here and, beside it, in the one it was made from: how often it held of the times it was asked.</summary>
    static void Checks(StringBuilder page, P.Exam exam, P.ConfigurationTries tries, P.ConfigurationRow? live, string name)
    {
        Section(page, "Checks", "Checks are small tests that verify the agent's work. Correctness checks fail the stage, integrity invalidates the run. Each number is how often the check held, of the times it was asked.");
        page.Append($"<div style=\"min-width:760px\"><div class=\"row row-head rates\"><span>Check</span><span></span><span class=\"r\">{E(name)}</span><span class=\"r\">{E(live?.Name ?? "")}</span><span></span></div>");
        foreach (var k in (tries.Checks ?? []).OrderBy(k => Array.IndexOf(RoleOrder, k.Role)))
        {
            var (tag, says) = RoleTag[k.Role];
            var other = live?.Tries?.Checks?.FirstOrDefault(o => o.Check == k.Check);
            var spec = exam.Stages.Select(s => exam.ChecksFor(s).GetValueOrDefault(k.Check)).FirstOrDefault(s => s is not null);
            // Only a correctness check that fell short is coloured: an observation has no preferred answer.
            var fell = k.Role == P.Roles.Correctness && k.Held < k.Asked;
            page.Append($"<div class=\"row rates\"><span class=\"mono\">{E(k.Check)}</span><span>{Tagged(tag, k.Role, says)}</span>")
                .Append($"<span class=\"r num{(fell ? " wrong" : "")} strong\" title=\"{k.Held} of {k.Asked}\">{Share((double)k.Held / k.Asked)}</span>")
                .Append(other is null ? "<span></span>" : $"<span class=\"r num soft\" title=\"{other.Held} of {other.Asked}\">{Share((double)other.Held / other.Asked)}</span>")
                .Append($"<span class=\"small dim\">{E(spec is null ? "" : P.Checks.Describe(spec.Spec) ?? "")}</span></div>");
        }
        page.Append("</div></div></section>");
    }

    /// <summary>What recurs as friction across the tries, by kind, most flagged steps a try first; each opens a stage where it happened.</summary>
    static void Friction(StringBuilder page, Exam e, Measured.Reported report, string key, P.ConfigurationTries tries)
    {
        Section(page, "Friction", "Instances where the agent performed fruitless work, back-tracked, or otherwise appeared to be struggling with the environment or available tools.");
        var friction = report.Friction.Configurations.FirstOrDefault(v => v.Id == key);
        if (friction is null || tries.Flagged is null)
        {
            page.Append("<div class=\"said soft\">Friction has not been read on every stage of these tries.</div></div></section>");
            return;
        }
        if (friction.Kinds.Count == 0) { page.Append("<div class=\"said soft\">None flagged.</div></div></section>"); return; }
        page.Append($"<div style=\"min-width:780px\"><div class=\"row row-head kinds\"><span>What happened</span><span class=\"r\">in tries</span><span class=\"r\">min</span><span class=\"r\">median</span><span class=\"r\">max</span><span class=\"r\">Per try, over all {friction.Tries}</span></div>");
        // The kinds worth a row each are those that cost a flagged step a try or more; the rest fold under one line.
        var ordered = friction.Kinds.OrderByDescending(k => k.PerTry).ToList();
        var minor = ordered.Count(k => k.PerTry < 1);
        foreach (var (k, i) in ordered.Select((k, i) => (k, i)))
        {
            if (minor > 1 && i == ordered.Count - minor) page.Append($"<div class=\"row\" style=\"display:block\"><wa-details class=\"quiet\" appearance=\"plain\" summary=\"{minor} more, each under 1 flagged step a try\">");
            // Example is try/stage: the try's number, which the bank knows by its id.
            var parts = k.Example.Split('/', 2);
            var href = parts.Length == 2 && int.TryParse(parts[0], out var n) && report.TryIds.TryGetValue((key, n), out var id) ? U($"/{e.Id}/try/{id}/{parts[1]}") : "";
            var where = k.Stages.Count == report.Stats.Stages.Count ? $"all {k.Stages.Count} stages" : string.Join(", ", k.Stages);
            page.Append($"<a class=\"row kinds\"{(href.Length > 0 ? $" href=\"{href}\"" : "")}><span class=\"stack\"><span><wa-badge class=\"tag tag-fr\" appearance=\"outlined\">{E(k.Label)}</wa-badge> <span class=\"mono\">{E(k.Detail ?? "")}</span></span><span class=\"small dim\">{E(where)}</span></span>")
                .Append($"<span class=\"r num\">{k.In} of {k.Of}</span><span class=\"r num\">{Count(k.When.Min)}</span><span class=\"r num\">{Count(k.When.Median)}</span><span class=\"r num\">{Count(k.When.Max)}</span><span class=\"r fr\">{Number(k.PerTry)}</span></a>");
        }
        if (minor > 1) page.Append("</wa-details></div>");
        page.Append("<div class=\"row kinds row-sum\"><span class=\"stack\"><span>Flagged steps per try</span><span class=\"small dim\">each step once, however many labels it carries</span></span><span></span>")
            .Append($"<span class=\"r num\">{Count(tries.Flagged.Min)}</span><span class=\"r num\">{Count(tries.Flagged.Median)}</span><span class=\"r num\">{Count(tries.Flagged.Max)}</span><span class=\"r fr\">{Number(friction.PerTry)}</span></div>")
            .Append("</div></div></section>");
    }

    /// <summary>Every try, with its stages in order as squares: filled is right, hollow is wrong, dashed did not run. Each square opens that stage of that try.</summary>
    static void Tries(StringBuilder page, Exam e, Measured.Reported report, string key, P.ConfigurationTries tries, P.ConfigurationsFile stats)
    {
        Section(page, "Tries", "Each recorded attempt at this exam, for this configuration. A filled square is a stage that went right, a hollow one went wrong. Each opens that stage.");
        page.Append("<div style=\"min-width:880px\"><div class=\"row row-head everytry\"><span>Try</span><span>Made</span><span>Stages, in order</span><span class=\"r\">Checks held</span><span class=\"r\">Friction</span><span class=\"r\">Tool calls</span><span class=\"r\">Tokens read</span><span class=\"r\">Time</span></div>");
        foreach (var t in tries.Rows)
        {
            var id = report.TryIds.GetValueOrDefault((key, t.N));
            string Href(string? stage) => id is null ? "" : $" href=\"{U(stage is null ? $"/{e.Id}/try/{id}" : $"/{e.Id}/try/{id}/{stage}")}\"";
            var squares = string.Concat(t.Stages.Select((s, i) =>
            {
                var (kind, word) = s.Result switch { "right" => ("sq-right", "right"), "wrong" => ("sq-wrong", "wrong"), "invalid" => ("sq-wrong", "not counted"), "not_reached" => ("sq-lost", "not reached"), _ => ("sq-lost", "undecided") };
                var label = $"Try {t.N}, stage {i + 1}, {s.Id}: {word}";
                return $"<a class=\"sq {kind}\"{Href(s.Id)} title=\"{E(label)}\" aria-label=\"{E(label)}\"></a>";
            }));
            var right = t.Stages.Count(s => s.Result == "right");
            page.Append($"<div class=\"row everytry\"><a{Href(null)} class=\"mono strong\">{E(id ?? $"try {t.N}")}</a>")
                .Append($"<span class=\"soft\">{E(When(t.Made))}</span>")
                .Append($"<span style=\"display:flex;gap:10px;align-items:center\"><span class=\"sqs\">{squares}</span><span class=\"small soft num\">{right} of {t.Stages.Count} right{(t.Invalid is { } why ? $" · not counted: {E(why)}" : "")}</span></span>")
                .Append($"<span class=\"r num\">{t.Held} of {t.Of}</span><span class=\"r fr\">{(t.Flagged is { } f ? f.ToString() : "–")}</span>")
                .Append($"<span class=\"r num\">{(t.ToolCalls is { } calls ? calls.ToString() : "–")}</span><span class=\"r num\">{(t.TokensIn is { } tokens ? E(Tokens(tokens)) : "–")}</span><span class=\"r num\">{(t.DurationMs is { } ms ? E(Time(ms)) : "–")}</span></div>");
        }
        foreach (var l in stats.Lost.Where(l => l.Configuration == key))
            page.Append($"<div class=\"row small dim\" style=\"display:block\">Try {l.N} is lost and counted nowhere, at {E(l.At)}: {E(l.Why)}</div>");
        page.Append("</div></div></section>");
    }

    /// <summary>What the configuration is made of, link by link along what it was made from: what its author says each changes, and what each says itself.</summary>
    static void Values(StringBuilder page, P.Exam exam, P.Configuration c)
    {
        var set = exam.Configurations;
        Section(page, "Made of", "This configuration as exam.json writes it, from the one it starts as to itself. What one changes is its author's account, not auspex's finding.");
        page.Append("<div style=\"min-width:760px\"><div class=\"row row-head values\"><span>Configuration</span><span>Made from</span><span>What its author says it changes</span><span>What it says</span></div>");
        foreach (var link in c.Whole.Chain)
        {
            var def = set.Def[link];
            var carries = new List<string>();
            foreach (var (field, given) in def.Who()) if (given is not null) carries.Add($"{field} {given}");
            foreach (var (param, given) in def.Set ?? []) carries.Add(given is null ? $"takes back {param}" : $"sets {param} = {(given is System.Text.Json.Nodes.JsonValue ? given.ToString() : given.ToJsonString())}");
            if (def.Files?.Path is { } path) carries.Add($"files from {path}");
            if (def.Files?.Git is { } git) carries.Add($"files from {git} at {def.Files.Rev}");
            page.Append($"<div class=\"row values\"><span class=\"mono\">{E(link)}</span><span class=\"mono\">{E(def.From ?? "")}</span>")
                .Append($"<span class=\"soft\">{E(def.Note ?? "")}</span><span class=\"small dim mono\">{E(string.Join("; ", carries))}</span></div>");
        }
        page.Append("</div></div></section>");
    }

    static string Share(double? fraction) => fraction is { } f ? f.ToString("0%", CultureInfo.InvariantCulture) : "–";

    static string When(string? made) =>
        made is not null && DateTime.TryParse(made, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var at) ? at.ToString("d MMM, HH:mm 'UTC'", CultureInfo.InvariantCulture) : made ?? "";
}
