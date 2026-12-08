using System.Globalization;
using System.Text;
using P = Auspex;
using static Auspex.View.Pages;
using static Auspex.View.ExamPage;

namespace Auspex.View;

/// <summary>
/// One configuration against another, as designed on the canvas (2026-11-26 and 27): "X vs Y", where the name before vs
/// is the subject and every number and direction describes it. What was predicted of the pair, the five measures of a
/// try on both sides, each check's rate, each stage as plain statistics, and friction by label. Every number is
/// auspex's answer to `auspex compare` (Measured.cs). Drawn for a comparison in one scenario; one made in several
/// is the page of every scenario (AnswerPages.Compare).
/// </summary>
static class ComparePage
{
    /// <summary>
    /// The designed page for a comparison in one scenario: the only one there is, or the one the address names. Null
    /// when the answer spans several: the caller draws every scenario, each a link back here.
    /// </summary>
    public static string? Render(string root, Exam e, P.Exam exam, P.ComparisonAnswer answer, Func<string, string?> query)
    {
        var compared = answer.Cells.Where(c => c.State == "compared").ToList();
        var cell = compared.Count == 1 ? compared[0] : null;
        if (cell?.Held is not { } held) return null;
        var (mineKey, otherKey) = (P.Scenarios.Unit(answer.Configuration, cell.Scenario), P.Scenarios.Unit(answer.Against, cell.Scenario));
        var (mine, other) = (answer.Configuration, answer.Against);
        var page = Open($"{mine} vs {other} · {e.Id}", [("exams", "/"), (e.Id, e.Path), ($"{mine} vs {other}", null)], style: "one", share: ThisPage("this comparison"));

        // The reading is this scenario's own, on checks held.
        var light = held.Direction switch
        {
            "better" or "worse" => $"<wa-badge class=\"light {(held.Confirmed ? $"light-{held.Direction}" : "light-same")}\" appearance=\"accent\">{E(mine)} is {held.Direction} · {(held.Confirmed ? "confirmed" : cell.CouldConfirm ? "not confirmed" : "cannot confirm")}</wa-badge>",
            _ => "<wa-badge class=\"light light-same\" appearance=\"accent\">no difference</wa-badge>",
        };
        page.Append("<header style=\"display:flex;flex-direction:column;gap:10px\"><span class=\"kind\">comparison</span>")
            .Append($"<div style=\"display:flex;flex-wrap:wrap;gap:10px 16px;align-items:center\"><h1 class=\"title\"><a href=\"{E(cell.Configuration.Address)}\" style=\"color:inherit;text-decoration:none\">{E(mine)}</a> <span class=\"dim regular\">vs</span> <a href=\"{E(cell.Against.Address)}\" style=\"color:inherit;text-decoration:none\">{E(other)}</a></h1>{light}</div>");
        // Where neither was made from the other there is no given order: the same page, read from the other side.
        var wholes = exam.Configurations.Wholes;
        if (wholes[mine].From != other && wholes[other].From != mine)
            page.Append($"<a class=\"small\" href=\"{AnswerPages.Q($"/{e.Id}/compare", ("configuration", other), ("against", mine), ("scenario", cell.Scenario))}\">Read it the other way: {E(other)} vs {E(mine)}</a>");
        page.Append("<dl class=\"facts\">")
            .Append(answer.Differs.Count == 0 ? "" : Fact("Differs in", $"<span class=\"mono\">{E(string.Join("; ", answer.Differs))}</span>"))
            .Append(cell.Scenario is { } place ? Fact("Scenario", $"<span class=\"mono\">{E(place)}</span>") : "")
            .Append(Fact("Tries", $"{cell.Configuration.Tries.Count(t => t.Invalid is null)} vs {cell.Against.Tries.Count(t => t.Invalid is null)}"))
            .Append(Fact(query("as_of") is { Length: > 0 } ? "As it stood at" : "As of", E(answer.AsOf))).Append("</dl></header>");
        if (answer.TriesSince > 0)
            page.Append($"<div class=\"said soft\">{answer.TriesSince} {(answer.TriesSince == 1 ? "try has" : "tries have")} been made in these configurations since. <a href=\"{AnswerPages.Q($"/{e.Id}/compare", ("configuration", mine), ("against", other), ("scenario", cell.Scenario))}\">As it is now</a></div>");
        // Held to one scenario of several: the others are one link away.
        if (exam.Scenarios.Count > 1)
            page.Append($"<a class=\"small\" href=\"{AnswerPages.Q($"/{e.Id}/compare", ("configuration", mine), ("against", other), ("as_of", query("as_of")), ("scenarios", "all"))}\">Every scenario side by side</a>");
        foreach (var caution in answer.Cautions.Where(c => c.StartsWith("The standard moved", StringComparison.Ordinal)))
            page.Append($"<div class=\"said\"><span class=\"soft\">{E(caution)}</span></div>");

        var predictions = (answer.Predictions ?? []).Where(p => p.Configuration == mineKey && p.Against == otherKey).ToList();
        Prediction(page, root, e, exam, predictions, mine, other);

        // What was predicted of a measure or a check in this pair, to mark it where it is shown.
        string Predicted(string? metric, string? check)
        {
            var change = predictions.SelectMany(p => p.Changes).FirstOrDefault(c => (metric is not null && c.Metric == metric) || (check is not null && c.Check == check));
            if (change is null) return "";
            var tag = change.Outcome switch { P.PredictionOutcomes.Supported => "tag tag-right", P.PredictionOutcomes.Contradicted => "tag tag-wrong", _ => "tag" };
            return $"<wa-badge class=\"{tag}\" appearance=\"outlined\" title=\"{E(change.Sentence)}\">predicted {(change.Direction == P.Predictions.More ? "higher" : "lower")}</wa-badge>";
        }

        var sides = new Sides(mine, other);
        Measures(page, cell, sides, Predicted);
        Checks(page, cell, sides, Predicted);
        Stages(page, e, exam, cell, sides);
        Friction(page, cell, sides);

        page.Append("<section class=\"sec sec-plain\" aria-label=\"How this is counted\"><div class=\"sec-head\"><span class=\"label\">How this is counted</span></div>")
            .Append("<div class=\"sec-body note\" style=\"display:flex;flex-direction:column;gap:6px;max-width:900px\">")
            .Append($"<div>Every number and direction describes {E(mine)}, the name before vs. The reading at the top is on checks held.</div>")
            .Append(answer.Power is { } power ? $"<div>{E(power.Note)}</div>" : "")
            .Append($"<div>{E(answer.Methods)}</div><div>Every number here is auspex's. Nothing on this page recommends anything.</div></div></section>");
        return Close(page);
    }

    static void Prediction(StringBuilder page, string root, Exam e, P.Exam exam, List<P.PredictionReport> predictions, string mine, string other)
    {
        if (predictions.Count == 0)
        {
            Section(page, "Prediction", "What we predicted for this match-up and how that turned out.");
            page.Append($"<div class=\"said soft\">No prediction names <span class=\"mono\">{E(mine)}</span> against <span class=\"mono\">{E(other)}</span>.</div></div></section>");
            return;
        }
        // The same block the exam's page draws, for the predictions about this pair.
        var named = Measured.Stats(root, exam).Stats?.Configurations ?? [];
        Predictions(page, e, predictions, named, "What we predicted for this match-up and how that turned out.", "No predictions for this comparison.");
    }

    /// <summary>The two sides of the page, each by its configuration's name.</summary>
    record Sides(string Mine, string Other)
    {
        public string MineSide => $"<span class=\"side strong\">{E(Mine)}</span>";
        public string OtherSide => $"<span class=\"side soft\">{E(Other)}</span>";
    }

    /// <summary>The five measures of a try, a line a side: its lane on the scale both share (a dot a try, the tall mark the median), its median and range; the subject first.</summary>
    static void Measures(StringBuilder page, P.CellAnswer cell, Sides sides, Func<string?, string?, string> predicted)
    {
        var (mine, other) = (sides.Mine, sides.Other);
        var (a, b) = (cell.Configuration.Tries.Where(t => t.Invalid is null).ToList(), cell.Against.Tries.Where(t => t.Invalid is null).ToList());
        Section(page, "Tries", $"Everything we measured across the {a.Count} {(a.Count == 1 ? "try" : "tries")} of {mine} and the {b.Count} of {other}. A dot is one try and the tall mark is the median.");
        page.Append("<div style=\"min-width:1040px\"><div class=\"row row-head meas\"><span>Measure</span><span></span><span>Each try</span><span class=\"r\">Median</span><span class=\"r\">Range</span><span class=\"r\">Change</span><span>Outcome</span></div>");
        (string Name, string Metric, Func<P.TryAddress, double?> Of, Func<double, string> Said, P.Measure? Measure, bool HigherIsBetter)[] rows =
        [
            ("Checks held", "held", t => t.Held, Count, cell.Held, true),
            ("Friction · flagged steps", "flagged_steps", t => t.Flagged, Count, cell.Flagged, false),
            ("Tool calls", "tool_calls", t => t.ToolCalls, Count, cell.ToolCalls, false),
            ("Tokens read", "tokens", t => t.Tokens, Tokens, cell.Tokens, false),
            ("Time", "duration", t => t.DurationMs, Time, cell.Duration, false),
        ];
        foreach (var r in rows)
        {
            var (mineValues, otherValues) = (a.Select(r.Of).OfType<double>().Order().ToList(), b.Select(r.Of).OfType<double>().Order().ToList());
            if (r.Measure is null || mineValues.Count == 0 || otherValues.Count == 0) continue;
            // One scale for both lanes, ending at the most a try can hold (checks) or the highest try on either side.
            var top = r.Metric == "held" ? a.Concat(b).Max(t => t.Of) : Math.Max(mineValues[^1], otherValues[^1]);
            string At(double x) => (top == 0 ? 0 : x / top * 100).ToString("0.#", CultureInfo.InvariantCulture) + "%";
            string Lane(string name, List<double> values, double median) =>
                $"<span class=\"dist-wrap dist-bare\"><span class=\"dist\" role=\"img\" aria-label=\"{E($"{name}: median {r.Said(median)}, {Range(values, r.Said)}")}\">"
                + (values.Count > 1 ? $"<span class=\"dist-range\" style=\"left:{At(values[0])};width:calc({At(values[^1])} - {At(values[0])})\"></span>" : "")
                + string.Concat(values.Select(v => $"<span class=\"dist-dot\" style=\"left:{At(v)}\"></span>")) + (values.Count > 1 ? $"<span class=\"dist-med\" style=\"left:{At(median)}\"></span>" : "")
                + $"</span><span class=\"dist-cap\">{E(r.Said(top))}</span></span>";
            var m = r.Measure;
            var change = m.Direction == "same" ? "0%" : m.Change is { } c ? (Math.Abs(c) < 0.005 ? "" : c > 0 ? "+" : "−") + Math.Abs(c).ToString("0%", CultureInfo.InvariantCulture) : "–";
            // Measure, Change and Outcome span both lines; the subject's line fills the rest of the first, the other's the second.
            page.Append($"<div class=\"row meas\"><span class=\"stack both\"><span>{E(r.Name)}</span><span>{predicted(r.Metric, null)}</span></span>")
                .Append($"{sides.MineSide}{Lane(mine, mineValues, m.Median ?? 0)}<span class=\"r num strong\">{E(r.Said(m.Median ?? 0))}</span><span class=\"r small dim num\">{E(Range(mineValues, r.Said))}</span>")
                .Append($"<span class=\"r both {(m.Confirmed ? $"d-{m.Direction}" : "d-none")}\">{change}</span><span class=\"both\">{Outcome(m, r.HigherIsBetter, cell.CouldConfirm, cell.SmallestP)}</span>")
                .Append($"{sides.OtherSide}{Lane(other, otherValues, m.OtherMedian ?? 0)}<span class=\"r num\">{E(r.Said(m.OtherMedian ?? 0))}</span><span class=\"r small dim num\">{E(Range(otherValues, r.Said))}</span></div>");
        }
        page.Append("</div></div></section>");
    }

    static string Range(List<double> values, Func<double, string> said) =>
        values.Count == 1 ? "1 try" : values[0] == values[^1] ? $"in all {values.Count} tries" : $"{said(values[0])} to {said(values[^1])}";

    /// <summary>A measure's outcome in words about the subject: higher or lower, and whether confirmed; or that these counts of tries cannot confirm anything.</summary>
    static string Outcome(P.Measure? m, bool higherIsBetter, bool couldConfirm, double smallestP, bool valence = true)
    {
        if (m is null) return "<span class=\"dim\">not compared</span>";
        if (m.Direction == "same") return "<span class=\"stack\"><span class=\"dim\">No difference</span></span>";
        var word = (m.Direction == "better") == higherIsBetter ? "Higher" : "Lower";
        var strength = m.Confirmed ? "confirmed" : couldConfirm ? "not confirmed" : "cannot confirm";
        var note = couldConfirm ? $"p = {Measured.PValue(m.P)}" : $"p cannot go below {Measured.PValue(smallestP)} with these tries";
        return $"<span class=\"stack\"><span class=\"{(m.Confirmed && valence ? $"d-{m.Direction}" : "dim")}\">{word}, {strength}</span><span class=\"small dim num\">{note}</span></span>";
    }

    /// <summary>Each check's rate on both sides, the subject first: how often it held of the times it was asked, and the outcome.</summary>
    static void Checks(StringBuilder page, P.CellAnswer cell, Sides sides, Func<string?, string?, string> predicted)
    {
        Section(page, "Checks", $"How often each check held, across all stages, over the {sides.Mine} tries and the {sides.Other} tries.");
        page.Append($"<div style=\"min-width:900px\"><div class=\"row row-head cchecks\"><span>Check</span><span></span><span class=\"r\">{sides.MineSide}</span><span class=\"r\">{sides.OtherSide}</span><span></span><span>Outcome</span></div>");
        foreach (var k in (cell.ByCheck ?? []).OrderBy(k => Array.IndexOf(RoleOrder, k.Role)))
        {
            var (tag, says) = RoleTag[k.Role];
            page.Append($"<div class=\"row cchecks\"><span class=\"stack\"><span class=\"mono\">{E(k.Check)}</span><span>{predicted(null, k.Check)}</span></span><span>{Tagged(tag, k.Role, says)}</span>")
                .Append($"<span class=\"r num strong\" title=\"{k.Held} of {k.Asked}\">{Share(k.Held, k.Asked)}</span><span class=\"r num soft\" title=\"{k.OtherHeld} of {k.OtherAsked}\">{Share(k.OtherHeld, k.OtherAsked)}</span>")
                .Append($"<span class=\"small dim\">{E(k.About ?? "")}</span>{Outcome(k.Measure, true, cell.CouldConfirm, cell.SmallestP, valence: k.Role != P.Roles.Observation)}</div>");
        }
        page.Append("</div></div></section>");
    }

    /// <summary>Each stage as plain statistics, the subject over the other: the share of its correctness checks a try held, and in how many tries it went right.</summary>
    static void Stages(StringBuilder page, Exam e, P.Exam exam, P.CellAnswer cell, Sides sides)
    {
        Section(page, "Stages", "The share of each stage's correctness checks that held in a try: the average across tries, then the lowest and the highest try. A share, so stages with different numbers of checks read alike. Single tries are on each configuration's page.");
        page.Append("<div style=\"min-width:900px\"><div class=\"row row-head cstages\"><span>Stage</span><span></span><span class=\"r\">Average</span><span class=\"r\">Lowest</span><span class=\"r\">Highest</span><span class=\"r\">Right in</span><span>Outcome</span><span>Did not hold</span></div>");
        var stages = cell.ByStage ?? [];
        foreach (var (s, i) in stages.Select((s, i) => (s, i)))
        {
            var about = exam.Stages.FirstOrDefault(t => t.Id == s.Stage) is { } stage ? P.Exam.Describe(stage) : "";
            var tally = (s.Configuration ?? s.Against)!;
            string Two(Func<P.StageTally, string> of, bool strong = false) => $"<span class=\"two r num{(strong ? "" : " soft")}\"><span{(strong ? " class=\"strong\"" : "")}>{(s.Configuration is { } v ? of(v) : "–")}</span><span class=\"soft\">{(s.Against is { } a ? of(a) : "–")}</span></span>";
            var outcome = s.Configuration is null || s.Against is null
                ? $"<span class=\"dim\">only in {(s.Configuration is null ? sides.OtherSide : sides.MineSide)}</span>"
                : Outcome(s.Measure, true, cell.CouldConfirm, cell.SmallestP);
            var (side, name) = s.Configuration is { } own ? (own, sides.MineSide) : (s.Against!, sides.OtherSide);
            var notHeld = side.DidNotHold is { Count: > 0 } failed
                ? string.Concat(failed.Select(f => $"<span class=\"stack\"><span><span class=\"mono\">{E(f.Check)}</span> <span class=\"soft\">in {f.Tries} of {side.Graded} tries of {name}</span></span>{Reason(e.Id, s.Stage, f.Check, f.Reason, f.Try)}</span>"))
                : "<span class=\"soft\">all held</span>";
            page.Append($"<div class=\"row cstages\" style=\"padding:10px 0\"><span class=\"stack\"><span class=\"mono\">{i + 1}. {E(s.Stage)}</span><span class=\"small dim\">{E(about)} · {tally.Checks} correctness checks</span></span>")
                .Append($"<span class=\"two small\">{sides.MineSide}{sides.OtherSide}</span>")
                .Append(Two(t => Share(t.Average), strong: true)).Append(Two(t => Share(t.Share?.Min))).Append(Two(t => Share(t.Share?.Max))).Append(Two(t => $"{t.Right} of {t.Of}"))
                .Append(outcome).Append($"<span class=\"stack\" style=\"gap:6px\">{notHeld}</span></div>");
        }
        page.Append("</div>");
        if (stages.Count > 0 && stages.All(s => s.Configuration is null || s.Against is null))
            page.Append($"<div class=\"said soft\">No stage runs in both: each stage here applies in one of the two, so no stage is compared, only listed.</div>");
        page.Append("</div></section>");
    }

    static void Friction(StringBuilder page, P.CellAnswer cell, Sides sides)
    {
        Section(page, "Friction", "Flagged steps per try, by label. A step can carry more than one label, so the labels add up to more than the total.");
        if (cell.Friction is null || cell.FlaggedPerTry is null || cell.OtherFlaggedPerTry is null)
        {
            page.Append("<div class=\"said soft\">Friction has not been read on every stage of these tries.</div></div></section>");
            return;
        }
        string Change(double a, double b) => a == b ? "0" : (a > b ? "+" : "−") + Number(Math.Abs(a - b));
        page.Append($"<div style=\"min-width:760px\"><div class=\"row row-head fric\"><span>Label</span><span class=\"r\">{sides.MineSide}</span><span class=\"r\">{sides.OtherSide}</span><span class=\"r\">Change</span><span></span></div>");
        foreach (var l in cell.Friction)
            page.Append($"<div class=\"row fric\"><span><wa-badge class=\"tag tag-fr\" appearance=\"outlined\">{E(l.Label)}</wa-badge></span><span class=\"r fr\">{Number(l.PerTry)}</span><span class=\"r num soft\">{Number(l.OtherPerTry)}</span><span class=\"r num dim\">{Change(l.PerTry, l.OtherPerTry)}</span><span></span></div>");
        var total = cell.Flagged;
        page.Append($"<div class=\"row fric row-sum\"><span>Flagged steps per try</span><span class=\"r fr\">{Number(cell.FlaggedPerTry.Value)}</span><span class=\"r num soft\">{Number(cell.OtherFlaggedPerTry.Value)}</span>")
            .Append($"<span class=\"r num {(total is { Confirmed: true } ? $"d-{total.Direction}" : "dim")}\">{Change(cell.FlaggedPerTry.Value, cell.OtherFlaggedPerTry.Value)}</span><span class=\"small dim\">each step once</span></div></div></div></section>");
    }

    static string Share(int held, int asked) => asked == 0 ? "–" : ((double)held / asked).ToString("0%", CultureInfo.InvariantCulture);
    static string Share(double? fraction) => fraction is { } f ? f.ToString("0%", CultureInfo.InvariantCulture) : "–";
}
