using System.Globalization;
using System.Text;
using P = Auspex;
using static Auspex.View.Pages;

namespace Auspex.View;

/// <summary>
/// The page of an exam, as designed on the canvas (2026-11-26 and 27): its configurations, each against the one it was
/// made from on five measures; its predictions and how each change came out; its stages and checks.
/// Every number is auspex's (Measured.cs): this page places and words them, and where a dot sits on a strip is layout,
/// not a count. Nothing here changes anything: a write is asked of the CLI or of the agent the person works with.
/// </summary>
static class ExamPage
{
    /// <summary>A measure of a try as a column: its name, the try's number, how the number is written, what a comparison's cell holds for it, and what the number is out of, where it is a count of something.</summary>
    internal sealed record Column(string Name, Func<P.TryRow, double?> Of, Func<double, string> Said, Func<P.CellAnswer, P.Measure?> In, Func<P.TryRow, int>? OutOf = null);

    internal static readonly Column[] Columns =
    [
        new("Checks held", t => t.Held, Count, c => c.Held, t => t.Of),
        new("Friction · flagged steps", t => t.Flagged, Count, c => c.Flagged),
        new("Tool calls", t => t.ToolCalls, Count, c => c.ToolCalls),
        new("Tokens read", t => t.TokensIn, Tokens, c => c.Tokens),
        new("Time", t => t.DurationMs, Time, c => c.Duration),
    ];

    internal static readonly string[] RoleOrder = [P.Roles.Correctness, P.Roles.Integrity, P.Roles.Quality, P.Roles.Observation];

    internal static readonly Dictionary<string, (string Class, string Says)> RoleTag = new()
    {
        [P.Roles.Correctness] = ("tag tag-live", "Correctness: was the task completed in a way that satisfies our intent. Decides right or wrong."),
        [P.Roles.Integrity] = ("tag tag-fr", "Integrity: can the result be trusted. A failure takes the try out of every number."),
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
        var asOf = DateTime.UtcNow.ToString("d MMM yyyy, HH:mm 'UTC'", CultureInfo.InvariantCulture);
        var (tries, lost) = (named.Sum(c => c.Tries?.Tries ?? 0), stats.Lost.Count);

        page.Append("<header style=\"display:flex;flex-direction:column;gap:10px\"><span class=\"kind\">exam</span>")
            .Append($"<h1 class=\"title\">{E(e.Id)}</h1>")
            .Append(e.Description is { } d ? $"<p class=\"desc\">{E(d)}</p>" : "")
            .Append("<dl class=\"facts\">")
            .Append(Fact("Configurations", Names(named.Where(c => c.Retired is null)) + (Names(named.Where(c => c.Retired is not null)) is > 0 and var gone ? $" <span class=\"dim regular\">· {gone} retired</span>" : ""))).Append(Fact("Predictions", (stats.Predictions?.Count ?? 0).ToString()))
            .Append(stats.Scenarios.Count > 0 ? Fact("Scenarios", stats.Scenarios.Count.ToString()) : "").Append(Fact("Stages", stats.Stages.Count.ToString()))
            .Append(Fact("Tries", tries + (lost > 0 ? $" <span class=\"dim regular\">· {lost} lost</span>" : "")))
            .Append(Fact("As of", asOf)).Append("</dl></header>");

        foreach (var move in stats.StandardMoved ?? [])
            page.Append($"<div class=\"said\"><b>The standard moved.</b> <span class=\"soft\">{E(move.Sentence)}</span></div>");

        Configurations(page, root, e, exam, stats!, named, scenario);
        Predictions(page, e, stats.Predictions ?? [], named, "A prediction captures how you expect a new configuration to behave. Using them helps keep your experimentation focused and honest.", "No predictions for this exam.");
        Stages(page, exam, stats);
        Checks(page, exam, stats);

        page.Append("<section class=\"sec sec-plain\" aria-label=\"How this is counted\"><div class=\"sec-head\"><span class=\"label\">How this is counted</span></div>")
            .Append($"<div class=\"sec-body note\" style=\"display:flex;flex-direction:column;gap:6px;max-width:900px\"><div>{E(stats.Methods)}</div>");
        foreach (var l in stats.Lost)
            page.Append($"<div>Try {l.N} of {E(Named(named.FirstOrDefault(c => c.Key == l.Configuration)?.Name, l.Configuration))} is lost and counted nowhere, at {E(l.At)}: {E(l.Why)}</div>");
        page.Append("<div>Every number here is auspex's. Nothing on this page recommends anything.</div></div></section>");
        return Close(page);
    }

    /// <summary>How many configurations a list of rows holds: a configuration has a row in each scenario.</summary>
    static int Names(IEnumerable<P.ConfigurationRow> rows) => rows.Select(c => c.Name).Distinct().Count();

    static void Configurations(StringBuilder page, string root, Exam e, P.Exam exam, P.ConfigurationsFile stats, List<P.ConfigurationRow> every, string? asked)
    {
        // One scenario at a time: a configuration's tries in two scenarios went through different stages, so no row holds both.
        // The line across scenarios is a comparison's, where the two sides are paired in each.
        var scenario = stats.Scenarios.Count == 0 ? null : stats.Scenarios.FirstOrDefault(s => s.Id == asked)?.Id ?? stats.Scenarios[0].Id;
        var named = every.Where(c => P.Scenarios.Split(c.Key).Scenario == scenario).ToList();
        Section(page, "Configurations", "A configuration is what a try ran as, whole and under a name: who does the work, what it sets and the files it lays. One made from another is compared with it."
            + (scenario is null ? "" : " Every configuration runs in every scenario; the table shows one scenario at a time."), id: "configurations");
        page.Append("<div style=\"min-width:880px\">");
        page.Append(ConfigurationPage.ScenarioTabs(exam, s => AnswerPages.Q($"/{e.Id}", ("scenario", s)) + "#configurations", scenario));
        // Labels find configurations: each key with its values and how many carry each, so a mistyped one shows. Ticked (page.js), the rows that carry it stay.
        if (stats.Labels.Count > 0)
        {
            page.Append("<div class=\"filters\" id=\"labels\" role=\"group\" aria-label=\"Filter by label\">");
            foreach (var (key, values) in stats.Labels.OrderBy(l => l.Key, StringComparer.Ordinal))
                page.Append($"<span class=\"filter\"><span class=\"small dim\">{E(key)}</span>")
                    .Append(string.Concat(values.OrderBy(v => v.Key, StringComparer.Ordinal).Select(v => $"<wa-button class=\"chip\" size=\"small\" appearance=\"outlined\" pill aria-pressed=\"false\" data-label=\"{E(key)}={E(v.Key)}\">{E(v.Key)} <span class=\"dim num\">{v.Value}</span></wa-button>")))
                    .Append("</span>");
            page.Append("<span id=\"labels-count\" class=\"small dim\" aria-live=\"polite\"></span></div>");
        }
        page.Append("<div class=\"row row-head ra\"><span>Configuration</span>").Append(string.Concat(Columns.Select(c => $"<span>{E(c.Name)}</span>"))).Append("</div>");

        foreach (var (c, i) in named.Where(c => c.Retired is null).Select((c, i) => (c, i)))
        {
            var counted = c.Tries?.Rows.Where(t => t.Invalid is null).ToList() ?? [];
            var from = FromOf(stats, c);
            var whole = AgainstOf(stats, c) is null;
            var (mark, answer, cell, against) = Standing(root, exam, stats, c);
            var made = $"{c.Made} of {c.Wanted} {(c.Wanted == 1 ? "try" : "tries")}{(c.Lost > 0 ? $" · {c.Lost} lost" : "")}{(c.NotGraded > 0 && counted.Count > 0 ? $" · {c.NotGraded} not yet graded" : "")}";
            page.Append($"<div class=\"row ra{(i == 0 ? " first" : "")}\" style=\"padding:14px 0\" data-labels=\"{E(System.Text.Json.JsonSerializer.Serialize(c.Labels.SelectMany(l => l.Value.Select(v => $"{l.Key}={v}"))))}\"><span class=\"who\">")
                // Ticked, a configuration is one side of a comparison of the reader's choosing (page.js); one with no counted try has nothing to compare.
                // What it was made from and its labels follow the name; what it says in words is the name's title. Auspex's verdict is not marked here:
                // the cells colour a confirmed change and the ticks open any comparison; a mark saying why there is nothing to compare stays.
                .Append($"<span class=\"pick\">{(counted.Count > 0 ? $"<wa-checkbox size=\"small\" data-pick=\"{E(c.Name)}\"{(AgainstOf(stats, c) is { } parent ? $" data-from=\"{E(parent)}\"" : "")} aria-label=\"Compare {E(c.Name)}\"></wa-checkbox>" : "")}<a class=\"name\" href=\"{ConfigurationAt(e.Id, c.Key)}\" title=\"{E(c.Says)}\">{Breakable(c.Name)}</a></span>{mark}")
                .Append(c.From is null && c.Labels.Count == 0 ? "" : $"<span class=\"made\">{(c.From is { } made_ ? $"<span class=\"small dim nowrap\">from {E(made_)}</span>" : "")}{Labels(c)}</span>")
                .Append($"<span class=\"small dim num\">{made}</span>")
                .Append("</span>");
            foreach (var column in Columns)
                page.Append(Cell(column, counted, from, whole, cell, against));
            page.Append("</div>");
        }
        if (named.Count(c => c.Retired is null && c.Tries?.Rows.Any(t => t.Invalid is null) == true) > 1)
            page.Append($"<div class=\"row\" style=\"display:flex;gap:14px;align-items:center;border-top-color:var(--rule)\"><wa-button id=\"compare\" size=\"small\" appearance=\"outlined\" disabled data-to=\"{U($"/{e.Id}/compare")}\">Compare</wa-button><span id=\"compare-hint\" class=\"small dim\" aria-live=\"polite\">Tick two configurations to compare them.</span></div>");
        if (stats.Baseline is not null)
            page.Append("<div class=\"row note\" style=\"border-top-color:var(--rule)\">Each cell is the change vs the exam's baseline, in the same scenario, then the median. The strip is centred on the baseline's median: a dot is one try, placed by how far it is from that median, from 200% less to 200% more, and a hollow dot is further out than that. The band is that configuration's own spread. Colour means the change is confirmed.</div>");
        // The retired ones are out of the main list and one click away, each with its reason: nothing about them is deleted.
        if (named.Where(c => c.Retired is not null).ToList() is { Count: > 0 } retired)
        {
            page.Append($"<div class=\"row\" style=\"display:block\"><wa-details id=\"retired\" class=\"quiet\" appearance=\"plain\" summary=\"{retired.Count} retired\">")
                .Append("<div class=\"note\" style=\"padding:10px 0 4px\">A retired configuration keeps its tries, its predictions and its comparisons. Auspex makes no new tries of it until it is brought back.</div>");
            foreach (var c in retired)
                page.Append($"<div style=\"display:flex;flex-wrap:wrap;gap:6px 16px;align-items:baseline;padding:6px 0\"><a class=\"name\" href=\"{ConfigurationAt(e.Id, c.Key)}\">{E(c.Name)}</a>")
                    .Append($"<span class=\"small dim\">retired {E(c.Retired!.Since)} · {c.Made} {(c.Made == 1 ? "try" : "tries")}{(scenario is null ? "" : $" in {E(scenario)}")}</span><span class=\"soft\">{E(c.Retired.Reason)}</span></div>");
            page.Append("</wa-details></div>");
        }
        if (stats.Practice is { } practice)
            page.Append($"<div class=\"row note\" style=\"display:block\"><a id=\"practice\" href=\"{U($"/{e.Id}/practice")}\">{practice.Tries} {(practice.Tries == 1 ? "practice try" : "practice tries")}</a> <span class=\"dim\">made to be read. In the bank, and in no number here.</span></div>");
        if (EarlierLink(e) is { Length: > 0 } earlier) page.Append($"<div class=\"row note\" style=\"display:block\">{earlier}</div>");
        page.Append("</div></div></section>");
    }

    /// <summary>A line to what the bank still holds from before the exam was stages and configurations; empty when there is nothing.</summary>
    static string EarlierLink(Exam e)
    {
        var tries = e.Earlier.Select(a => (a.Configuration, a.Staged ? "" : a.Stage, a.N)).Distinct().Count();
        return tries == 0 ? "" : $"<a id=\"earlier\" href=\"{U($"/{e.Id}/earlier")}\">{tries} earlier {(tries == 1 ? "attempt" : "attempts")}</a> <span class=\"dim\">made by an earlier version. In the bank, and in no number here.</span>";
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

    /// <summary>One measure of one configuration: the change against the baseline and the median, over a strip centred on that one's median; with none, the median and the range.</summary>
    internal static string Cell(Column column, List<P.TryRow> counted, P.ConfigurationRow? live, bool isLive, P.CellAnswer? cell, string against, bool labelled = false)
    {
        var head = labelled ? $"<span class=\"label\">{E(column.Name)}</span>" : "";
        var values = counted.Select(column.Of).ToList();
        if (values.Count == 0 || values.Any(v => v is null)) return $"<span class=\"stat\">{head}<span class=\"dim\">–</span></span>";
        var sorted = values.Select(v => v!.Value).Order().ToList();
        var median = sorted.Count % 2 == 1 ? sorted[sorted.Count / 2] : (sorted[sorted.Count / 2 - 1] + sorted[sorted.Count / 2]) / 2;
        // Of the correctness checks that apply in the configuration, the same for each of its tries.
        var outOf = column.OutOf is null ? "" : $"<span class=\"dim regular\">/{counted.Max(column.OutOf)}</span>";
        var range = sorted[0] == sorted[^1] ? $"in all {sorted.Count} {(sorted.Count == 1 ? "try" : "tries")}" : $"{column.Said(sorted[0])} to {column.Said(sorted[^1])}";

        var reference = live?.Tries!.Rows.Where(t => t.Invalid is null).Select(column.Of).ToList();
        var liveSorted = reference is not null && reference.All(v => v is not null) ? reference.Select(v => v!.Value).Order().ToList() : null;
        var centre = liveSorted is null ? (double?)null : liveSorted.Count % 2 == 1 ? liveSorted[liveSorted.Count / 2] : (liveSorted[liveSorted.Count / 2 - 1] + liveSorted[liveSorted.Count / 2]) / 2;
        // No strip without a centre: the other has no tries or lacks this number, or its median is zero and "how far from it" has no scale.
        if (centre is not > 0)
            return $"<span class=\"stack\">{head}<span class=\"num strong\">{E(column.Said(median))}{outOf}</span><span class=\"small dim num\">{E(range)}</span></span>";

        string At(double x) => (50 + Math.Clamp((x / centre.Value - 1) * 100, -200, 200) / 4).ToString("0.#", CultureInfo.InvariantCulture) + "%";
        var measure = cell is null ? null : column.In(cell);
        var (delta, deltaClass, how) = ("–", "delta d-none", "Made from nothing: compared with nothing unless asked.");
        if (!isLive)
        {
            (delta, deltaClass, how) = measure switch
            {
                null => ("not compared", "delta d-none", $"Not compared with {against}."),
                { Direction: "same" } => ("no difference", "delta d-none", How(measure, against)),
                { Change: { } change } => ((change > 0 ? "+" : "−") + Math.Abs(change).ToString("0%", CultureInfo.InvariantCulture), measure.Confirmed ? $"delta d-{measure.Direction}" : "delta d-none", How(measure, against)),
                _ => (measure.Direction, measure.Confirmed ? $"delta d-{measure.Direction}" : "delta d-none", How(measure, against)),
            };
        }
        var label = $"{column.Name}: median {column.Said(median)}, {range}{(isLive ? "" : $", {delta} against {against}")}";
        var band = $"left:{At(liveSorted![0])};width:calc({At(liveSorted[^1])} - {At(liveSorted[0])})";
        var dots = string.Concat(sorted.Select(x => $"<span class=\"div-dot{(Math.Abs(x / centre.Value - 1) > 2 ? " div-out" : "")}\" style=\"left:{At(x)}\"></span>"));
        return $"<span class=\"stat\" title=\"{E(how)}\">{head}<span class=\"stat-line\"><span class=\"{deltaClass}\">{E(delta)}</span><span class=\"small dim num\">{E(column.Said(median))}{outOf}</span></span>"
            + $"<span class=\"div\" role=\"img\" aria-label=\"{E(label)}\"><span class=\"div-band\" style=\"{band}\"></span><span class=\"div-zero\"></span>{dots}</span>{(labelled ? $"<span class=\"small dim num\">{E(range)}</span>" : "")}</span>";
    }

    static string How(P.Measure m, string against) =>
        $"Against {against}: Mann–Whitney, try against try, exact two-sided p = {Measured.PValue(m.P)}, {(m.Confirmed ? "confirmed" : "not confirmed")}; higher in {m.Higher}, lower in {m.Lower}, tied in {m.Tied} of {m.Pairings} pairings";

    internal static void Predictions(StringBuilder page, Exam e, List<P.PredictionReport> predictions, List<P.ConfigurationRow> named, string note, string none)
    {
        Section(page, "Predictions", note, "display:flex;flex-direction:column;gap:22px");
        if (predictions.Count == 0)
            page.Append($"<div class=\"said soft\">{E(none)}</div>");
        foreach (var p in predictions)
        {
            var ((mine, scenario), (against, _)) = (P.Scenarios.Split(p.Configuration), P.Scenarios.Split(p.Against));
            var other = P.Scenarios.Said(against, scenario);
            var compare = AnswerPages.Q($"/{e.Id}/compare", ("configuration", mine), ("against", against), ("scenario", scenario));
            var supported = p.Changes.Count(c => c.Outcome == P.PredictionOutcomes.Supported);
            page.Append("<div style=\"min-width:760px\"><div style=\"display:flex;flex-direction:column;gap:4px;padding-bottom:10px\">")
                .Append($"<span class=\"claim\">{E(p.Note ?? p.Name)}</span>")
                .Append("<span style=\"display:flex;flex-wrap:wrap;gap:6px 12px;align-items:baseline\" class=\"small\">")
                .Append($"<span class=\"soft\"><a href=\"{compare}\">{E(mine)} vs {E(other)}</a></span>")
                .Append($"<span class=\"soft\">{supported} of {p.Changes.Count} {(p.Changes.Count == 1 ? "change" : "changes")} supported</span>")
                .Append(p.PostHoc ? $"<wa-badge class=\"tag\" appearance=\"outlined\" title=\"{E(p.Labels.FirstOrDefault(l => l.StartsWith("Post hoc")) ?? "")}\">post hoc</wa-badge>" : "")
                .Append(p.StandardChanged ? $"<wa-badge class=\"tag\" appearance=\"outlined\" title=\"{E(p.Labels.FirstOrDefault(l => l.StartsWith("The standard")) ?? "")}\">standard changed</wa-badge>" : "")
                .Append($"<span class=\"dim\">written {E(p.Written)}</span></span></div>")
                .Append("<div class=\"row row-head pred\"><span>Change predicted</span><span>Outcome</span><span>Evidence</span><span>The author's reason</span></div>");
            foreach (var c in p.Changes)
            {
                var what = c.Check ?? P.Predictions.Metrics.GetValueOrDefault(c.Metric ?? "", c.Metric ?? "");
                var (word, tag) = c.Outcome switch
                {
                    P.PredictionOutcomes.Supported => ("supported", "tag tag-right"),
                    P.PredictionOutcomes.Contradicted => ("contradicted", "tag tag-wrong"),
                    P.PredictionOutcomes.NoEffect => ("no effect", "tag"),
                    P.PredictionOutcomes.Inconclusive => ("inconclusive", "tag tag-none"),
                    _ => ("not run", "tag tag-none"),
                };
                var evidence = c.Measure is { Median: { } a, OtherMedian: { } b } m
                    ? m.Direction == "same" && a == b ? $"{Number(a)}{(c.Check is null ? "" : " stages")} on both sides, in {c.Tries} against {c.AgainstTries} tries"
                        : $"{(c.Check is null ? "median" : "held in a median of")} {Number(a)} vs {Number(b)}{(c.Check is null ? "" : " stages")}, p = {Measured.PValue(m.P)}"
                    : c.Outcome == P.PredictionOutcomes.NotRun ? "a side has no graded try" : "";
                page.Append($"<div class=\"row pred\"><span><span class=\"mono\">{E(what)}</span> {(c.Direction == P.Predictions.More ? "higher" : "lower")}</span>")
                    .Append($"<span><a href=\"{compare}\" style=\"text-decoration:none\" title=\"{E(c.Sentence)}\"><wa-badge class=\"{tag}\" appearance=\"outlined\">{word}</wa-badge></a></span>")
                    .Append($"<span class=\"soft num\">{E(evidence)}</span><span class=\"small dim\">{E(c.Because ?? "")}</span></div>");
            }
            page.Append("</div>");
        }
        page.Append("</div></section>");
    }

    static void Stages(StringBuilder page, P.Exam exam, P.ConfigurationsFile stats)
    {
        var how = stats.Chained
            ? "This exam's stages are chained: they run in order in one workspace, so a stage meets what the stages before it left."
            : "Each stage starts from the workspace as the try began, so no stage sees another's files.";
        Section(page, "Stages", $"Stages divide the exam into chunks. Use stages to break a large exam into manageable pieces or combine several small tasks into a single exam. {how} The agent starts every stage with a fresh context.");
        page.Append("<div style=\"min-width:620px\">");
        foreach (var s in stats.Stages)
            // In an exam with scenarios a stage is asked in one: the scenario heads its stages, with the fixture they are asked in.
            page.Append(exam.Scenarios.FirstOrDefault(k => k.Stages.FirstOrDefault() == s.Id) is { } place ? $"<div class=\"row stage-in{(s == stats.Stages[0] ? " first" : "")}\"><span class=\"strong\">{E(place.Id)}</span><span class=\"soft\">{E(place.About ?? "")}</span></div>" : "")
                .Append($"<div class=\"row stages{(s.Place == 1 && exam.Scenarios.Count == 0 ? " first" : "")}\"><span class=\"dim num\">{(exam.Scenarios.FirstOrDefault(k => k.Stages.Contains(s.Id)) is { } within ? within.Stages.IndexOf(s.Id) + 1 : s.Place)}</span><span class=\"mono\">{E(s.Id)}</span><span class=\"soft\">{E(s.About)}</span><span class=\"small dim r\">{s.Checks?.Count ?? 0} checks</span></div>");
        page.Append("</div></div></section>");
    }

    static void Checks(StringBuilder page, P.Exam exam, P.ConfigurationsFile stats)
    {
        Section(page, "Checks", "A check is one yes-or-no question asked of a finished stage. Its role says what the answer is used for.");
        page.Append("<div style=\"min-width:760px\"><div class=\"row row-head checks\"><span>Check</span><span></span><span>What it asks</span><span class=\"r\">Asked of</span></div>");
        var checks = stats.Stages.SelectMany(s => (s.Checks ?? []).Select(k => (Name: k.Key, Role: k.Value, Stage: s.Id))).GroupBy(k => k.Name)
            .Select(g => (Name: g.Key, g.First().Role, Stages: g.Count())).OrderBy(k => Array.IndexOf(RoleOrder, k.Role)).ToList();
        foreach (var k in checks)
        {
            var spec = exam.Stages.Select(s => exam.ChecksFor(s).GetValueOrDefault(k.Name)).FirstOrDefault(c => c is not null);
            var (tag, says) = RoleTag[k.Role];
            page.Append($"<div class=\"row checks\"><span class=\"mono\">{E(k.Name)}</span><span>{Tagged(tag, k.Role, says)}</span>")
                .Append($"<span class=\"soft\">{E(spec is null ? "" : P.Checks.Describe(spec.Spec) ?? "")}</span>")
                .Append($"<span class=\"small dim r\">{(k.Stages == stats.Stages.Count ? "every stage" : $"{k.Stages} of {stats.Stages.Count} stages")}</span></div>");
        }
        page.Append("</div></div></section>");
    }

    internal static void Section(StringBuilder page, string heading, string note, string? bodyStyle = null, string? id = null) =>
        page.Append($"<section class=\"sec\"{(id is null ? "" : $" id=\"{id}\"")} aria-label=\"{E(heading)}\"><div class=\"sec-head\"><h2>{E(heading)}</h2><span class=\"note\">{E(note)}</span></div><div class=\"sec-body\"{(bodyStyle is null ? "" : $" style=\"{bodyStyle}\"")}>");

    internal static string Fact(string term, string html) => $"<div><dt>{E(term)}</dt><dd>{html}</dd></div>";

    internal static string Number(double x) => x.ToString("0.##", CultureInfo.InvariantCulture);
    internal static string Count(double x) => x.ToString("0.#", CultureInfo.InvariantCulture);
    internal static string Tokens(double x) => x >= 1e6 ? (x / 1e6).ToString("0.00", CultureInfo.InvariantCulture) + "M" : x >= 1e3 ? (x / 1e3).ToString("0", CultureInfo.InvariantCulture) + "k" : Count(x);
    internal static string Time(double ms) => Math.Round(ms / 1000) is var s && s >= 60 ? $"{(int)(s / 60)}m {(int)(s % 60):00}s" : $"{s:0}s";
}
