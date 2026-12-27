using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Atif.Net;
using Markdig;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace Auspex;

/// <summary>What one cited comparison read when the Analysis was stamped: the verdict, and each measure's assessment, read as one and in each scenario.</summary>
record AnalysisPin(string Address, string Configuration, string Against, string? Scenario, string Verdict, Dictionary<string, string>? Measures, List<AnalysisCellPin> Cells);

record AnalysisCellPin(string? Scenario, string State, Dictionary<string, string> Measures);

/// <summary>A cited try, and what it was when the Analysis was stamped: current, stale, practice or lost.</summary>
record AnalysisTryPin(string Id, string State);

/// <summary>What a cited prediction's changes had come to when the Analysis was stamped (analysis/2): each change by what it names and its direction, with its outcome.</summary>
record AnalysisPredictionPin(string Name, Dictionary<string, string> Changes);

/// <summary>
/// exams/&lt;exam&gt;/analysis.json (analysis/2; analysis/1, which pinned no prediction, is still read), written by `auspex analysis --stamp` and nothing else: who wrote the
/// Analysis, when it was checked, the hash of the Markdown that was checked, and what each citation read then.
/// </summary>
record AnalysisStamp(string Schema, string WrittenBy, List<string>? With, string Stamped, string Markdown, List<AnalysisPin> Comparisons, List<AnalysisTryPin> Tries, List<string> Configurations, List<AnalysisPredictionPin>? Predictions = null);

/// <summary>Something to fix, or something said: the sentence, the line of the Markdown it is about, and the link's target.</summary>
record AnalysisNote(string Message, int? Line = null, string? Link = null);

/// <summary>One citation as the check read it: what kind of thing it cites, in words, and the quote it was held to.</summary>
record CitationAnswer(string Kind, string Target, int Line, string? Cites, string? Quote = null);

/// <summary>`auspex analysis --json` (analysis-check/1).</summary>
record AnalysisCheck(string Schema, string Exam, string File, int Words, int LeadWords, string? WrittenBy, List<string>? With, string? Stamped, bool? EditedSinceStamp,
    List<AnalysisNote> Problems, List<AnalysisNote> Warnings, List<CitationAnswer> Citations, List<string> Moved);

/// <summary>What has moved under a stamped Analysis: by citation (the link's address as pinned) and as lines for the top of the page.</summary>
record AnalysisMoved(Dictionary<string, string> ByAddress, List<string> Lines);

/// <summary>A link's target read as a viewer address of this exam. Kind is null when it is no address the viewer serves.</summary>
record AnalysisAddress(string? Kind, string Target, string? Configuration = null, string? Against = null, string? Scenario = null, string? Try = null, string? Stage = null,
    string? Step = null, string? Prediction = null, bool AsOf = false)
{
    /// <summary>The address a pin is kept under: the comparison with nothing but what it compares.</summary>
    public string Canonical(string exam) => Kind != "comparison" ? Target
        : $"/{exam}/compare?configuration={Uri.EscapeDataString(Configuration!)}" + (Against is null ? "" : $"&against={Uri.EscapeDataString(Against)}") + (Scenario is null ? "" : $"&scenario={Uri.EscapeDataString(Scenario)}");
}

/// <summary>
/// The Analysis (plans/analysis.md): an agent's account of one exam, kept beside it as Markdown. Auspex writes none of it
/// and calls no model for it. It checks what can be checked (every address names something the exam and its bank hold,
/// every quote is in the step it cites), pins what each cited comparison read, and says afterwards what has moved.
/// </summary>
static class Analysis
{
    public const string Schema = "analysis/2", Earlier = "analysis/1", CheckSchema = "analysis-check/1";
    /// <summary>The lead is everything before the first heading, and a page may show it alone; over this it is refused. The whole is a warning over the second.</summary>
    public const int LeadWords = 60, BodyWords = 500;

    /// <summary>CommonMark with tables, raw HTML off: what the verb reads and the page renders, so the two agree on what a link is.</summary>
    public static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder().UsePipeTables().DisableHtml().UsePreciseSourceLocation().Build();

    public static string FileOf(Exam exam) => Path.Combine(exam.Dir, Layout.AnalysisFile);
    public static string StampFileOf(Exam exam) => Path.Combine(exam.Dir, Layout.AnalysisStampFile);
    public static string? Read(string examDir) => Path.Combine(examDir, Layout.AnalysisFile) is var file && File.Exists(file) ? File.ReadAllText(file) : null;

    public static AnalysisStamp? ReadStamp(string examDir)
    {
        var file = Path.Combine(examDir, Layout.AnalysisStampFile);
        if (!File.Exists(file)) return null;
        try { return JsonSerializer.Deserialize<AnalysisStamp>(File.ReadAllText(file), Exam.JsonOptions) is { Schema: Schema or Earlier, WrittenBy: not null, Markdown: not null } stamp ? stamp : null; }
        catch (JsonException) { return null; }
    }

    public static string HashOf(string markdown) => "sha256:" + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(markdown)));

    /// <summary>"Claude Code, claude-fable-5-2, with a name": the byline, as every place that shows one says it.</summary>
    public static string Byline(AnalysisStamp stamp) => stamp.WrittenBy + (stamp.With is { Count: > 0 } with ? $", with {string.Join(" and ", with)}" : "");

    // ---- reading the Markdown -------------------------------------------------------------------------------------

    /// <summary>The words a reader sees: link targets and Markdown's marks are not words.</summary>
    public static int Words(IEnumerable<Block> blocks) => blocks.Sum(b => b switch
    {
        // Joined before counting: a word may be written across marks ("**Ex**am", a full stop after a link).
        LeafBlock { Inline: { } inline } => Count(string.Concat(inline.Descendants().Select(i => i switch { LiteralInline l => l.Content.ToString(), CodeInline c => c.Content, LineBreakInline => " ", _ => "" }))),
        LeafBlock { Lines.Count: > 0 } code => Count(code.Lines.ToString()),
        ContainerBlock container => Words(container),
        _ => 0,
    });

    static int Count(string text) => text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;

    /// <summary>The blocks before the first heading.</summary>
    public static List<Block> Lead(MarkdownDocument document) => document.TakeWhile(b => b is not HeadingBlock).ToList();

    /// <summary>A link's text as it was written, marks included, so a quoted backtick is still there to be matched.</summary>
    static string Written(LinkInline link, string markdown) =>
        link.FirstChild is { } first && link.LastChild is { } last && first.Span.Start >= 0 && last.Span.End < markdown.Length && last.Span.End >= first.Span.Start
            ? markdown[first.Span.Start..(last.Span.End + 1)] : "";

    static readonly char[] Opening = ['"', '“'], Closing = ['"', '”'];

    /// <summary>The quote a link's text is, when the whole of it is inside quotation marks, straight or curly; null otherwise.</summary>
    public static string? QuoteOf(LinkInline link, string markdown)
    {
        var text = Written(link, markdown).Trim();
        return text.Length > 2 && Opening.Contains(text[0]) && Closing.Contains(text[^1]) ? text[1..^1] : null;
    }

    /// <summary>
    /// A link's target as an address of this exam's pages. A target that starts with no slash (a URL, a file, a fragment)
    /// is somewhere else and null: allowed, and not checked.
    /// </summary>
    public static AnalysisAddress? AddressOf(string examId, string? target)
    {
        if (target is null || !target.StartsWith('/')) return null;
        var (rest, fragment) = target.Split('#', 2) is [var r, var f] ? (r, f) : (target, null);
        var (path, queryText) = rest.Split('?', 2) is [var p, var q] ? (p, q) : (rest, "");
        var query = queryText.Split('&', StringSplitOptions.RemoveEmptyEntries).Select(pair => pair.Split('=', 2))
            .GroupBy(kv => Uri.UnescapeDataString(kv[0])).ToDictionary(g => g.Key, g => Uri.UnescapeDataString(g.First().ElementAtOrDefault(1)?.Replace('+', ' ') ?? ""));
        var segments = path.Trim('/').Split('/').Select(Uri.UnescapeDataString).ToList();
        string? Asked(string key) => query.GetValueOrDefault(key) is { Length: > 0 } value ? value : null;
        if (segments[0] != examId) return new AnalysisAddress(null, target);
        return segments.Skip(1).ToList() switch
        {
            [] when fragment?.StartsWith("prediction-", StringComparison.Ordinal) == true => new AnalysisAddress("prediction", target, Prediction: fragment["prediction-".Length..]),
            [] => new AnalysisAddress("exam", target),
            ["compare"] when Asked("configuration") is { } one => new AnalysisAddress("comparison", target, one, Asked("against"), Asked("scenario"), AsOf: query.ContainsKey("as_of")),
            ["configuration", var name] => new AnalysisAddress("configuration", target, name, Scenario: Asked("scenario")),
            ["try", var id] => new AnalysisAddress("try", target, Try: id),
            ["try", var id, var stage] when fragment is ['s', .. var step] && step.Length > 0 => new AnalysisAddress("step", target, Try: id, Stage: stage, Step: step),
            ["try", var id, var stage] => new AnalysisAddress("attempt", target, Try: id, Stage: stage),
            ["coverage" or "stale" or "practice" or "earlier"] => new AnalysisAddress("page", target),
            _ => new AnalysisAddress(null, target),
        };
    }

    /// <summary>
    /// One line an author wrote (a check's `why`) as the Analysis's Markdown with no paragraph around it, so it sits
    /// inside a line of a page; a link to an address of this exam is marked as a citation, as the Analysis's are.
    /// </summary>
    public static string Inline(string examId, string text)
    {
        var document = Markdown.Parse(text, Pipeline);
        foreach (var link in document.Descendants<LinkInline>().Where(l => !l.IsImage))
            if (AddressOf(examId, link.Url) is { Kind: not null }) Markdig.Renderers.Html.HtmlAttributesExtensions.GetAttributes(link).AddClass("cite");
        var written = new StringWriter();
        var renderer = new Markdig.Renderers.HtmlRenderer(written) { ImplicitParagraph = true };
        Pipeline.Setup(renderer);
        renderer.Render(document);
        return written.ToString().Trim();
    }

    /// <summary>
    /// What is wrong with the links in the checks' `why`s, each a sentence: a check says why it was added by linking
    /// to the step where the behaviour was seen (the user, 2026-12-12), in the Analysis's form, and a link that leads
    /// nowhere on this machine is said by <c>grade</c>. A try another machine's bank holds is said too, never refused.
    /// </summary>
    public static List<string> WhyLinks(string root, Exam exam)
    {
        var said = new List<string>();
        var attempts = new Lazy<List<BankAttempt>>(() => Bank.All(root, exam));
        foreach (var (name, why) in exam.Whys)
            foreach (var link in Markdown.Parse(why, Pipeline).Descendants<LinkInline>().Where(l => !l.IsImage))
            {
                if (AddressOf(exam.Id, link.Url) is not { } address) continue;
                void Say(string what) => said.Add($"check '{name}': its why links to {address.Target}, {what}");
                if (address.Kind is null) { Say($"which is not an address the viewer serves (a step is /{exam.Id}/try/<id>/<stage>#s<step>)"); continue; }
                if (address.Try is null) continue;
                var ofTry = attempts.Value.Where(a => a.Try == address.Try).ToList();
                if (ofTry.Count == 0) { Say($"and the bank here holds no try {address.Try}"); continue; }
                if (address.Stage is null) continue;
                if (ofTry.FirstOrDefault(a => a.Stage == address.Stage) is not { } attempt) { Say($"and try {address.Try} has no stage {address.Stage} ({string.Join(", ", ofTry.Select(a => a.Stage))})"); continue; }
                if (address.Step is null) continue;
                var file = Path.Combine(attempt.Dir(root), Layout.TrajectoryFile);
                var step = StepOf(file, address.Step);
                if (step is null) Say($"and the stage's transcript has no step {address.Step}");
                else if (QuoteOf(link, why) is { } quote && !Quoted(StepTexts(step), quote)) Say($"and the quote is not in step {address.Step}");
            }
        return said;
    }

    /// <summary>
    /// What a text quotes of one stage of one try, by step: each quote split at its "..." into the parts that stand
    /// apart in the step, as written and with Markdown's marks taken out. The viewer marks them on the stage's page,
    /// so a reader who follows a quote sees where it sits.
    /// </summary>
    public static Dictionary<string, List<string>> QuotesOf(string examId, string markdown, string tryId, string stage)
    {
        var quotes = new Dictionary<string, List<string>>();
        foreach (var link in Markdown.Parse(markdown, Pipeline).Descendants<LinkInline>().Where(l => !l.IsImage))
        {
            if (AddressOf(examId, link.Url) is not { Step: { } step } address || address.Try != tryId || address.Stage != stage || QuoteOf(link, markdown) is not { } quote) continue;
            if (!quotes.TryGetValue(step, out var parts)) quotes[step] = parts = [];
            foreach (var part in quote.Replace("…", "...").Split("...", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                parts.AddRange(new[] { part, part.Replace("`", "").Replace("*", "").Replace("\\", "") }.Distinct());
        }
        return quotes;
    }

    /// <summary>Every address of this exam a text cites, in the order written.</summary>
    public static List<AnalysisAddress> Addresses(string examId, string markdown) =>
        Markdown.Parse(markdown, Pipeline).Descendants<LinkInline>().Where(l => !l.IsImage).Select(l => AddressOf(examId, l.Url)).OfType<AnalysisAddress>().ToList();

    /// <summary>
    /// The step an address names in an attempt's trajectory, whichever version of ATIF the file is in (Atif.Net upgrades
    /// v1 as it reads): a step of the main agent's conversation, by its step id. Null when there is no file, the file is
    /// not ATIF, or it has no such step.
    /// </summary>
    internal static Step? StepOf(string file, string stepId)
    {
        if (!File.Exists(file)) return null;
        try
        {
            return AtifTrajectoriesDocument.Load(file).Trajectories.FirstOrDefault()?.Steps
                .FirstOrDefault(s => s.StepId?.ToString(System.Globalization.CultureInfo.InvariantCulture) == stepId);
        }
        catch (AtifFormatException) { return null; }
    }

    /// <summary>
    /// Every string a step holds that a reader of the transcript sees: its message and its reasoning, and of each action
    /// its name, the strings in its arguments, and its result.
    /// </summary>
    internal static List<string> StepTexts(Step step)
    {
        var texts = new List<string>();
        void Leaves(JsonNode? node)
        {
            switch (node)
            {
                case JsonValue value when value.TryGetValue<string>(out var text): texts.Add(text); break;
                case JsonObject o: foreach (var (_, child) in o) Leaves(child); break;
                case JsonArray a: foreach (var child in a) Leaves(child); break;
            }
        }
        void Parts(List<ContentPart>? parts)
        {
            foreach (var part in parts ?? [])
            {
                if (part.Text is { } text) texts.Add(text);
                if (part.Reasoning?.Text is { } reasoning) texts.Add(reasoning);
                Leaves(part.Data);
            }
        }
        Parts(step.Content);
        foreach (var action in step.Actions ?? [])
        {
            if (action.Name is { } name) texts.Add(name);
            Leaves(action.Arguments);
            Parts(action.Output);
            // What a v1 file kept beside a call and beside its result: nb's approval and its reason, a vendor's raw result.
            if (action.Approval?.Reason is { } reason) texts.Add(reason);
            Leaves(action.Extensions?[CarriedBeside.Nb]);
            Leaves(action.V1CallExtra());
            Leaves(action.V1ResultExtra());
        }
        return texts;
    }

    /// <summary>
    /// Whether a quote is in a step, by the judge's rule (Quote.Find: a substring with all whitespace removed). "..." splits
    /// it into parts, which must all be in one of the step's texts, in order. A quote written with Markdown's marks
    /// (a backtick, an asterisk) is also tried with those taken out of both, since the page shows it without them.
    /// </summary>
    public static bool Quoted(IEnumerable<string> texts, string quote)
    {
        var parts = quote.Replace("…", "...").Split("...", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0) return false;
        static string Plain(string s) => s.Replace("`", "").Replace("*", "").Replace("\\", "");
        bool In(string text, string[] wanted)
        {
            var from = 0;
            foreach (var part in wanted)
            {
                if (Quote.Find(text[from..], part) is not var (start, length)) return false;
                from += start + length;
            }
            return true;
        }
        return texts.Any(t => In(t, parts) || In(Plain(t), parts.Select(Plain).Where(p => p.Length > 0).ToArray()));
    }

    // ---- the check ------------------------------------------------------------------------------------------------

    /// <summary>The measures of a comparison a pin keeps, each by its name in the files and its assessment; one scenario's among several, which has none, by its direction. A pin written before time was dropped also has duration, which nothing reads now.</summary>
    static Dictionary<string, string> Assessments(Measure? held, Measure? quality, Measure? toolCalls, Measure? tokens) =>
        new (string Name, Measure? Measure)[] { ("held", held), ("quality_held", quality), ("tool_calls", toolCalls), ("tokens", tokens) }
            .Where(m => m.Measure is not null).ToDictionary(m => m.Name, m => m.Measure!.Assessment ?? m.Measure.Direction);

    static AnalysisPin PinOf(string address, ComparisonAnswer answer) => new(address, answer.Configuration, answer.Against, answer.Scenario, answer.Verdict,
        answer.ReadAsOne is { } pooled ? Assessments(pooled.Held, pooled.Quality, pooled.ToolCalls, pooled.Tokens) : null,
        answer.Cells.Select(c => new AnalysisCellPin(c.Scenario, c.State, Assessments(c.Held, c.Quality, c.ToolCalls, c.Tokens))).ToList());

    /// <summary>What a try is now, by its id: current, stale, practice, lost; null when the bank reads no such try.</summary>
    static Dictionary<string, string> TryStates(string root, Exam exam)
    {
        var all = Bank.All(root, exam);
        var selection = Bank.Select(root, exam);
        var stale = selection.Stale.Select(s => s.Try).OfType<string>().ToHashSet();
        var current = selection.Current.Select(a => a.Try).ToHashSet();
        return all.GroupBy(a => a.Try).ToDictionary(g => g.Key, g => g.Any(a => a.Practice) ? "practice" : stale.Contains(g.Key) ? "stale" : current.Contains(g.Key) ? "current" : g.Any(a => a.Lost) ? "lost" : "orphaned");
    }

    /// <summary>
    /// The Analysis held to what the exam and its bank hold. Problems stop a stamp; warnings are said. Pins is what a
    /// stamp would record, whether or not one is written.
    /// </summary>
    public static (AnalysisCheck Check, List<AnalysisPin> Comparisons, List<AnalysisTryPin> Tries, List<string> Configurations, List<AnalysisPredictionPin> Predictions) Check(string root, Exam exam)
    {
        var markdown = Read(exam.Dir) ?? throw new AuspexException($"exam '{exam.Id}' has no Analysis: it is a file, {Layout.ExamsDir}/{exam.Id}/{Layout.AnalysisFile}, plain Markdown, written by the person's agent");
        var document = Markdown.Parse(markdown, Pipeline);
        var (problems, warnings, citations) = (new List<AnalysisNote>(), new List<AnalysisNote>(), new List<CitationAnswer>());
        var (pins, tryPins, cited) = (new List<AnalysisPin>(), new List<AnalysisTryPin>(), new List<string>());
        var predictionPins = new List<AnalysisPredictionPin>();
        var outcomes = new Lazy<List<AnalysisPredictionPin>>(() => PredictionPins(root, exam));

        var (lead, words) = (Words(Lead(document)), Words(document));
        if (lead == 0) problems.Add(new($"there is no lead: the text before the first heading says what the exam asks and what it shows now, in at most {LeadWords} words, and a page may show it alone"));
        else if (lead > LeadWords) problems.Add(new($"the lead (everything before the first heading) is {lead} words, and at most {LeadWords} are taken, since a page may show it alone"));
        if (words > BodyWords) warnings.Add(new($"the whole is {words} words, over {BodyWords}: cut what no longer changes how the exam is read"));

        var set = exam.Configurations;
        var states = new Lazy<Dictionary<string, string>>(() => TryStates(root, exam));
        var attempts = new Lazy<List<BankAttempt>>(() => Bank.All(root, exam));
        var loaded = new List<Problem>();
        var predictions = new Lazy<List<string>>(() => Predictions.Load(root, exam, loaded).Select(p => p.Name).ToList());

        foreach (var link in document.Descendants<LinkInline>().Where(l => !l.IsImage))
        {
            var line = link.Line + 1;
            if (AddressOf(exam.Id, link.Url) is not { } address) continue;
            void Problem(string message) => problems.Add(new(message, line, address.Target));
            void Warning(string message) => warnings.Add(new(message, line, address.Target));
            string? cites = null;
            var quote = QuoteOf(link, markdown);

            bool Scenario()
            {
                if (address.Scenario is not { } scenario || exam.Scenarios.Any(s => s.Id == scenario)) return true;
                Problem(exam.Scenarios.Count == 0 ? $"scenario={scenario}: exam '{exam.Id}' has one scenario, which has no name" : $"scenario={scenario}: no such scenario ({string.Join(", ", exam.Scenarios.Select(s => s.Id))})");
                return false;
            }
            // A try by its id, said when it is not one that counts; false when the bank reads no such try.
            bool Try()
            {
                if (!states.Value.TryGetValue(address.Try!, out var state))
                {
                    Problem($"{address.Try}: not a try the bank of '{exam.Id}' holds. A try's address is as `auspex compare` gives it");
                    return false;
                }
                if (state != "current") Warning($"try {address.Try} is {state}: it is in no number, and the page says so beside the link");
                if (tryPins.All(t => t.Id != address.Try)) tryPins.Add(new(address.Try!, state));
                return true;
            }

            switch (address.Kind)
            {
                case null:
                    Problem(address.Target.Split('/', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()?.Split('?', '#')[0] == exam.Id
                        ? $"not an address the viewer serves. An Analysis cites a comparison (/{exam.Id}/compare?configuration=<a>&against=<b>), a configuration (/{exam.Id}/configuration/<name>), "
                            + $"a try (/{exam.Id}/try/<id>), a stage of one (/{exam.Id}/try/<id>/<stage>, a step of it with #s<step>) or a prediction (/{exam.Id}#prediction-<name>)"
                        : $"an Analysis cites its own exam, and this is not an address of '{exam.Id}'. A link to somewhere else is written as a URL");
                    break;
                case "exam" or "page":
                    cites = "a page of the exam";
                    break;
                case "prediction":
                    if (predictions.Value.Contains(address.Prediction!))
                    {
                        cites = $"the prediction {address.Prediction}";
                        if (predictionPins.All(p => p.Name != address.Prediction) && outcomes.Value.FirstOrDefault(p => p.Name == address.Prediction) is { } outcome) predictionPins.Add(outcome);
                    }
                    else Problem($"{address.Prediction}: not a prediction of '{exam.Id}' ({string.Join(", ", predictions.Value.DefaultIfEmpty("it has none"))})");
                    break;
                case "configuration":
                    if (!set.Wholes.ContainsKey(address.Configuration!)) Problem($"{address.Configuration}: not a configuration of '{exam.Id}' ({string.Join(", ", set.Names)})");
                    else if (Scenario())
                    {
                        cites = $"the configuration {address.Configuration}";
                        if (!cited.Contains(address.Configuration!)) cited.Add(address.Configuration!);
                    }
                    break;
                case "comparison":
                    if (address.AsOf) Problem("as_of is left off a cited comparison: the stamp records what it read, and the page says when that has moved");
                    else if (Scenario())
                        try
                        {
                            var answer = Answers.Compare(root, exam, address.Configuration!, address.Against, address.Scenario, null);
                            var canonical = (address with { Against = answer.Against }).Canonical(exam.Id);
                            if (pins.All(p => p.Address != canonical)) pins.Add(PinOf(canonical, answer));
                            foreach (var name in new[] { answer.Configuration, answer.Against }.Where(n => !cited.Contains(n))) cited.Add(name);
                            cites = $"{answer.Configuration} against {answer.Against}{(answer.Scenario is null ? "" : $" in {answer.Scenario}")}: {Verdict(answer.Verdict)}";
                        }
                        catch (AuspexException e) { Problem(e.Message); }
                    break;
                case "try":
                    if (Try()) cites = $"try {address.Try}";
                    break;
                case "attempt" or "step":
                    if (!Try()) break;
                    if (attempts.Value.FirstOrDefault(a => a.Try == address.Try && a.Stage == address.Stage) is not { } attempt)
                    {
                        Problem($"{address.Stage}: try {address.Try} has no such stage ({string.Join(", ", attempts.Value.Where(a => a.Try == address.Try).Select(a => a.Stage))})");
                        break;
                    }
                    cites = $"{address.Stage} of try {address.Try}";
                    if (address.Kind == "attempt") break;
                    var file = Path.Combine(attempt.Dir(root), Layout.TrajectoryFile);
                    var step = StepOf(file, address.Step);
                    if (step is null) { Problem($"step {address.Step}: {(File.Exists(file) ? "the stage's transcript has no such step" : "the stage kept no trajectory to hold a step to")}"); cites = null; }
                    else
                    {
                        cites = $"step {address.Step} of {cites}";
                        if (quote is not null && !Quoted(StepTexts(step), quote) && (cites = null) is null)
                            Problem($"the quote is not in step {address.Step}: a quote is the step's own words (whitespace aside), \"...\" where something is left out; or take the quotation marks off, and the link says only where to look");
                    }
                    break;
            }
            if (quote is not null && address.Kind is not (null or "step"))
                Warning("the link's text is in quotation marks and it cites no step, so nothing holds the quote to a transcript: cite the step it is from (#s<step>)");
            if (cites is not null) citations.Add(new(address.Kind!, address.Target, line, cites, address.Kind == "step" ? quote : null));
        }

        var stamp = ReadStamp(exam.Dir);
        var moved = stamp is null ? [] : Moved(root, exam, stamp, markdown).Lines;
        return (new AnalysisCheck(CheckSchema, exam.Id, $"{Layout.ExamsDir}/{exam.Id}/{Layout.AnalysisFile}", words, lead, stamp?.WrittenBy, stamp?.With, stamp?.Stamped,
            stamp is null ? null : stamp.Markdown != HashOf(markdown), problems, warnings, citations, moved), pins, tryPins, cited, predictionPins);
    }

    /// <summary>Check, and when nothing is a problem write the stamp. With is carried over from the last stamp when not given; an empty one takes the names off.</summary>
    public static (AnalysisCheck Check, AnalysisStamp? Stamp) Stamp(string root, Exam exam, string by, List<string>? with)
    {
        var (check, comparisons, tries, configurations, predictions) = Check(root, exam);
        if (check.Problems.Count > 0) return (check, null);
        var names = (with ?? ReadStamp(exam.Dir)?.With)?.Select(n => n.Trim()).Where(n => n.Length > 0).ToList();
        var stamp = new AnalysisStamp(Schema, by.Trim(), names is { Count: > 0 } ? names : null, Answers.Iso(DateTime.UtcNow), HashOf(Read(exam.Dir)!), comparisons, tries, configurations, predictions.Count > 0 ? predictions : null);
        File.WriteAllText(StampFileOf(exam), JsonSerializer.Serialize(stamp, Verbs.AnswerJson) + "\n");
        return (check with { WrittenBy = stamp.WrittenBy, With = stamp.With, Stamped = stamp.Stamped, EditedSinceStamp = false, Moved = [] }, stamp);
    }

    /// <summary>Each prediction of the exam with how its changes come out against the tries now, as the report says them.</summary>
    static List<AnalysisPredictionPin> PredictionPins(string root, Exam exam)
    {
        var problems = new List<Problem>();
        var predictions = Predictions.Load(root, exam, problems);
        if (problems.Count > 0 || predictions.Count == 0) return [];
        var current = Bank.Select(root, exam).Current;
        var stats = Configurations.Compute(root, exam, current, Bank.Of(root, exam), Results.Collect(root, exam, current), null, predictions);
        return (stats.Predictions ?? []).Select(p => new AnalysisPredictionPin(p.Name,
            p.Changes.GroupBy(c => $"{c.Check ?? c.Metric} {c.Direction}").ToDictionary(g => g.Key, g => g.First().Outcome))).ToList();
    }

    // ---- what moved -----------------------------------------------------------------------------------------------

    /// <summary>A comparison's verdict in words.</summary>
    public static string Verdict(string verdict) => verdict switch
    {
        "better" => "better on checks held", "worse" => "worse on checks held", "no_difference" or "same" => "no difference seen on checks held",
        // A pin written before answer/6 says the old word.
        "better_here_worse_there" => "better here, worse there", Configurations.Reverses => "reverses between scenarios", "nothing_to_compare" => "nothing to compare", _ => verdict.Replace('_', ' '),
    };

    /// <summary>A measure's assessment in words: what it was when written, and what it is now.</summary>
    static string Was(string assessment) => assessment switch { "better" => "confirmed better", "worse" => "confirmed worse", "leans_better" => "leaned better", "leans_worse" => "leaned worse", "too_few" => "had too few tries to say", _ => "was unclear" };
    static string Is(string assessment) => assessment switch { "better" => "confirmed better", "worse" => "confirmed worse", "leans_better" => "leans better", "leans_worse" => "leans worse", "too_few" => "has too few tries to say", _ => "unclear" };
    static string Measured(string name) => name switch { "held" => "checks held", "quality_held" => "quality checks held", "flagged_steps" => "flagged steps", "tool_calls" => "tool calls", "duration" => "time", _ => name };

    /// <summary>`unclear` and `too_few` both say there is no evidence either way; `too_few` was split from `unclear` on 2026-12-11, so a pin of one and a reading of the other is no move.</summary>
    static bool Unchanged(string was, string isNow) => was == isNow || (was is "unclear" or "too_few" && isNow is "unclear" or "too_few");

    static IEnumerable<string> Differences(Dictionary<string, string>? then, Dictionary<string, string>? now, string where)
    {
        foreach (var (name, was) in then ?? [])
            if ((now ?? []).GetValueOrDefault(name) is not { } isNow) yield return $"{Measured(name)}{where}: {Was(was)} when written, not compared now";
            else if (!Unchanged(was, isNow)) yield return $"{Measured(name)}{where}: {Was(was)} when written, {Is(isNow)} now";
    }

    /// <summary>
    /// What has moved since the stamp, read from the pins and never declared by the writer: a cited comparison that reads
    /// differently, a cited try that no longer counts, tries made since of a cited configuration, and the Markdown itself
    /// when it is not the text that was checked.
    /// </summary>
    public static AnalysisMoved Moved(string root, Exam exam, AnalysisStamp stamp, string markdown)
    {
        var (byAddress, lines) = (new Dictionary<string, string>(), new List<string>());
        if (stamp.Markdown != HashOf(markdown)) lines.Add("Edited since it was checked: what it cites has not been held to the exam since.");
        foreach (var pin in stamp.Comparisons ?? [])
        {
            var name = $"{pin.Configuration} against {pin.Against}{(pin.Scenario is null ? "" : $" in {pin.Scenario}")}";
            string said;
            try
            {
                var now = PinOf(pin.Address, Answers.Compare(root, exam, pin.Configuration, pin.Against, pin.Scenario, null));
                var differences = (now.Verdict != (pin.Verdict == "same" ? Measure.NoDifference : pin.Verdict) ? new[] { $"{Verdict(pin.Verdict)} when written, {Verdict(now.Verdict)} now" } : [])
                    .Concat(Differences(pin.Measures, now.Measures, ""))
                    .Concat(pin.Cells.SelectMany(c => Differences(c.Measures, now.Cells.FirstOrDefault(n => n.Scenario == c.Scenario)?.Measures, c.Scenario is null || pin.Scenario is not null ? "" : $" in {c.Scenario}"))).Distinct().ToList();
                if (differences.Count == 0) continue;
                said = string.Join("; ", differences);
            }
            catch (AuspexException e) { said = $"cannot be read now ({e.Message.Split(": ")[0].TrimEnd('.')})"; }
            byAddress[pin.Address] = said;
            lines.Add($"{name}: {said}.");
        }
        if (stamp.Predictions is { Count: > 0 } pinned)
        {
            var now = PredictionPins(root, exam);
            static string Came(string outcome) => outcome.Replace('_', ' ');
            foreach (var pin in pinned)
            {
                var changes = now.FirstOrDefault(p => p.Name == pin.Name)?.Changes;
                var differences = changes is null ? ["cannot be read now"]
                    : pin.Changes.Where(c => changes.GetValueOrDefault(c.Key) != c.Value)
                        .Select(c => $"{c.Key}: {Came(c.Value)} when written, {(changes.GetValueOrDefault(c.Key) is { } o ? Came(o) : "not a change it names")} now").ToList();
                if (differences.Count == 0) continue;
                byAddress[$"/{exam.Id}#prediction-{pin.Name}"] = string.Join("; ", differences);
                lines.Add($"The prediction {pin.Name}: {string.Join("; ", differences)}.");
            }
        }
        var states = TryStates(root, exam);
        foreach (var pin in (stamp.Tries ?? []).Where(t => t.State == "current"))
            if (states.GetValueOrDefault(pin.Id, "gone") is var state and not "current")
            {
                byAddress[$"/{exam.Id}/try/{pin.Id}"] = $"{state} now";
                lines.Add($"Try {pin.Id} was current when written and is {state} now.");
            }
        if (DateTime.TryParse(stamp.Stamped, null, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out var stamped))
        {
            var names = (stamp.Configurations ?? []).ToHashSet();
            var since = Bank.Select(root, exam).Current.Where(a => names.Contains(Scenarios.Split(a.Configuration).Configuration)).Select(a => a.Try).Distinct().Count(id => Answers.MadeAt(id) > stamped);
            if (since > 0) lines.Add($"{since} {(since == 1 ? "try has" : "tries have")} been made of the configurations it cites since it was stamped.");
        }
        return new AnalysisMoved(byAddress, lines);
    }
}
