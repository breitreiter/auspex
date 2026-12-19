using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Auspex.View;

/// <summary>What a bank holds, listed and not counted: the attempts made before an exam was stages and configurations, or
/// everything in the bank of an exam auspex cannot read as it stands. Plain links, by the name each is filed under;
/// each opens the stage page (TryStagePage.cs). The helpers every page shares are here too.</summary>
public static class Pages
{
    /// <summary>A configuration as a page names it: by the exam's name for it, or its key, and in an exam with scenarios the one it is run in.</summary>
    internal static string Named(string? name, string key) => Auspex.Scenarios.Split(key) is var (configuration, scenario) ? Auspex.Scenarios.Said(name ?? configuration, scenario) : name ?? key;

    const int ShownChars = 200_000;

    /// <summary>
    /// The bank's contents for one exam. With <paramref name="earlier"/>, only what was made before it was stages and
    /// configurations; with <paramref name="practice"/>, only the practice tries (`auspex run --practice`); each reached from the exam's own page.
    /// </summary>
    public static string Held(Exam e, bool earlier, IReadOnlyList<Attempt>? practice = null)
    {
        var held = practice ?? (earlier ? e.Earlier : e.Attempts);
        var kind = practice is not null ? "practice tries" : earlier ? "earlier attempts" : "bank";
        var page = Open(e.Id, earlier || practice is not null ? [("exams", "/"), (e.Id, $"/{e.Id}"), (kind, null)] : [("exams", "/"), (e.Id, null)], style: "one", share: (earlier || practice is not null) && e.Readable ? ExamJson(e.Id) : null);
        var tries = held.Select(a => (a.Configuration, a.Staged ? "" : a.Stage, a.N)).Distinct().Count();
        page.Append($"<header style=\"display:flex;flex-direction:column;gap:10px\"><span class=\"kind\">{kind}</span>")
            .Append($"<h1 class=\"title\">{E(e.Id)}</h1>").Append(e.Description is { } d ? $"<p class=\"desc\">{E(d)}</p>" : "")
            .Append("<dl class=\"facts\">").Append(ExamPage.Fact("Filed under", e.Filed(held).Count.ToString())).Append(ExamPage.Fact("Tries", tries.ToString())).Append("</dl></header>");
        if (held.Count == 0) return Close(page.Append("<div class=\"said soft\">Nothing here.</div>"));

        ExamPage.Section(page, practice is not null ? "Practice tries" : earlier ? "Earlier attempts" : "In the bank", practice is not null
            ? "Made by `auspex run --practice`, to be read: graded like any try, and not counted in the exam's results, its comparisons or its predictions. Each is listed under the configuration it ran as."
            : earlier
            ? "Made by an earlier version, whose files this one does not read. They are still in the bank, are no configuration's tries and are not counted in the exam's results. Each is listed as the bank holds it."
            : "Auspex cannot read this exam as it stands, so nothing is counted. Each try is listed as the bank holds it, under the name it is filed by.");
        string Unfinished(Attempt a) => a.Status is var status && status == "completed" ? "" : $" <wa-badge class=\"tag tag-none\" appearance=\"outlined\">{E(status)}</wa-badge>";
        var first = true;
        foreach (var key in e.Filed(held))
        {
            page.Append($"<div class=\"row{(first ? " first" : "")}\" style=\"grid-template-columns:minmax(180px,260px) minmax(0,1fr);padding:14px 0\">")
                .Append($"<span style=\"display:flex;gap:10px;align-items:center;flex-wrap:wrap\"><span class=\"name\">{E(key)}</span></span><span class=\"stack\" style=\"gap:8px\">");
            first = false;
            // Each try, then its stages in order. A stage that did not complete says its status.
            var staged = held.Where(a => a.Configuration == key && a.Staged).ToList();
            foreach (var n in staged.Select(a => a.N).Distinct())
                page.Append($"<span style=\"display:flex;gap:6px 14px;flex-wrap:wrap;align-items:baseline\"><a href=\"{U(staged.First(a => a.N == n).ById ? $"/{e.Id}/try/{n}" : $"/{e.Id}/{key}/{n}")}\">try {E(n)}</a>")
                    .Append(string.Concat(staged.Where(a => a.N == n).Select(a => $"<span class=\"small\"><a href=\"{U(a.Path)}\">{E(a.Stage)}</a>{Unfinished(a)}</span>"))).Append("</span>");
            foreach (var task in held.Where(a => a.Configuration == key && !a.Staged).Select(a => a.Stage).Distinct())
                page.Append($"<span style=\"display:flex;gap:6px 14px;flex-wrap:wrap;align-items:baseline\"><span>{E(task)}</span>")
                    .Append(string.Concat(held.Where(a => a.Configuration == key && a.Stage == task).Select(a => $"<span class=\"small\"><a href=\"{U(a.Path)}\">try {E(a.N)}</a>{Unfinished(a)}</span>"))).Append("</span>");
            page.Append("</span></div>");
        }
        return Close(page.Append("</div></section>"));
    }

    /// <summary>The exam's lost tries, under the configuration each ran as: the stage it was lost at and the run's reason, and its stages, which open as far as they left a record.</summary>
    internal static string Lost(Exam e, IReadOnlyList<Auspex.LostLine> lost)
    {
        const int WhyChars = 400;
        var page = Open(e.Id, [("exams", "/"), (e.Id, $"/{e.Id}"), ("lost tries", null)], style: "one", share: ExamJson(e.Id));
        page.Append("<header style=\"display:flex;flex-direction:column;gap:10px\"><span class=\"kind\">lost tries</span>")
            .Append($"<h1 class=\"title\">{E(e.Id)}</h1>").Append(e.Description is { } d ? $"<p class=\"desc\">{E(d)}</p>" : "")
            .Append("<dl class=\"facts\">").Append(ExamPage.Fact("Tries", lost.Count.ToString())).Append("</dl></header>");
        ExamPage.Section(page, "Lost tries", "A try that broke before the agent could finish, for a reason outside its work: the model did not answer, or the sandbox failed. It says nothing about the agent, so it is never counted.");
        var first = true;
        foreach (var of in lost.GroupBy(l => l.Configuration))
        {
            page.Append($"<div class=\"row{(first ? " first" : "")}\" style=\"grid-template-columns:minmax(180px,260px) minmax(0,1fr);padding:14px 0\">")
                .Append($"<span class=\"name\">{E(Auspex.Scenarios.Said(of.Key))}</span><span class=\"stack\" style=\"gap:12px\">");
            first = false;
            foreach (var l in of)
            {
                var stages = e.Attempts.Where(a => a.ById && a.N == l.Id).ToList();
                var why = l.Why.Length <= WhyChars ? l.Why : $"{l.Why[..WhyChars]}… (+{l.Why.Length - WhyChars:N0} characters)";
                page.Append($"<span class=\"stack\" style=\"gap:4px\"><span style=\"display:flex;gap:6px 14px;flex-wrap:wrap;align-items:baseline\"><a href=\"{U($"/{e.Id}/try/{l.Id}")}\">try {E(l.Id)}</a>")
                    .Append(l.Practice ? "<span class=\"small dim\">practice</span>" : "")
                    .Append(string.Concat(stages.Select(a => $"<span class=\"small\"><a href=\"{U(a.Path)}\">{E(a.Stage)}</a>{(a.Status == "completed" ? "" : $" <wa-badge class=\"tag tag-none\" appearance=\"outlined\">{E(a.Status)}</wa-badge>")}</span>")))
                    .Append($"</span><span class=\"small soft\" style=\"word-break:break-word\">{E(why)}</span></span>");
            }
            page.Append("</span></div>");
        }
        return Close(page.Append("</div></section>"));
    }

    /// <summary>The text with each cited quote wrapped in a mark, found by the judge rule. A quote not found leaves the text alone.</summary>
    internal static string Marked(string text, List<string>? quotes)
    {
        var spans = (quotes ?? []).Distinct().Select(q => Quote.Find(text, q)).OfType<(int Start, int Length)>().OrderBy(s => s.Start).ToList();
        var html = new StringBuilder();
        var at = 0;
        foreach (var (start, length) in spans)
        {
            if (start < at) continue;
            html.Append(E(text[at..start])).Append("<mark>").Append(E(text.Substring(start, length))).Append("</mark>");
            at = start + length;
        }
        return html.Append(E(text[at..])).ToString();
    }

    internal static string Command(JsonObject call) =>
        call["arguments"] is JsonObject args && args["command"] is JsonValue command && args.Count == 1 ? command.ToString()
        : call["arguments"]?.ToJsonString(new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }) ?? "";

    internal static string Content(JsonNode? content) => content is JsonValue v ? v.ToString() : content?.ToJsonString() ?? "";

    internal static string Shown(string text) => text.Length <= ShownChars ? text : text[..ShownChars] + $"\n[{text.Length - ShownChars:N0} more characters not shown]";

    internal static string FirstLine(string text)
    {
        var line = text.AsSpan().Trim();
        var end = line.IndexOfAny('\r', '\n');
        if (end >= 0) line = line[..end];
        return line.Length > 140 ? line[..140].ToString() + "…" : line.ToString();
    }

    /// <summary>How many lines FirstLine leaves out.</summary>
    internal static int MoreLines(string text) => text.AsSpan().Trim().Count('\n');

    internal static double? Number(JsonNode? node) => node is JsonValue v && v.TryGetValue<double>(out var d) ? d : null;

    internal static string Usd(double? value) => value is { } v ? "$" + v.ToString(v < 0.1 ? "0.000" : "0.00", CultureInfo.InvariantCulture) : "";

    /// <summary>A page's head and crumbs, in the one style designed on the canvas (assets/one.css), over Web Awesome's theme and components. The page stays readable with no script; components add the interactions.</summary>
    /// <param name="share">A page of an exam: what its Share button copies a link to (project/plans/share-link.md). The
    /// exam's JSON (<see cref="ExamJson"/>), or <see cref="ThisPage"/> for a page whose own address has a JSON form.</param>
    internal static StringBuilder Open(string title, (string Text, string? Href)[] crumbs, string? style = "one", (string Url, string What)? share = null) =>
        new StringBuilder("<!doctype html><html lang=\"en\" class=\"wa-dark\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">")
            // Web Awesome's base and theme first, then ours, unlayered, which sets the theme's tokens and wins wherever both speak.
            .Append($"<title>{E(title)}</title><link rel=\"stylesheet\" href=\"/assets/webawesome/styles/webawesome.css\"><link rel=\"stylesheet\" href=\"/assets/one.css\"><link rel=\"icon\" type=\"image/svg+xml\" href=\"/assets/favicon.svg\">")
            .Append("<script type=\"module\" src=\"/assets/components.js\"></script><script type=\"module\" src=\"/assets/page.js\"></script></head><body data-style=\"one\"><div class=\"page\"><nav class=\"crumbs\" aria-label=\"Where this is\">")
            .Append(string.Join("<span>/</span>", crumbs.Select(c => c.Href is null ? $"<span>{E(c.Text)}</span>" : $"<a href=\"{U(c.Href)}\">{E(c.Text)}</a>")))
            .Append(share is var (url, what)
                ? $"{ShareStart}<wa-button {ShareButton} size=\"small\" appearance=\"outlined\" data-url=\"{E(url)}\" data-what=\"{E(what)}\">Share</wa-button><wa-toast id=\"toast\" placement=\"bottom-end\"></wa-toast>{ShareEnd}"
                : "")
            .Append("</nav>");

    /// <summary>What an exam's pages share: the exam's report as JSON.</summary>
    internal static (string Url, string What) ExamJson(string exam) => ($"/{exam}", "this exam's results");

    /// <summary>A page whose own address answers JSON (a comparison, coverage): the button copies this page's address.</summary>
    internal static (string Url, string What) ThisPage(string what) => ("", what);

    const string ShareStart = "<span class=\"share\">", ShareEnd = "</span>", ShareButton = "id=\"share\"";

    /// <summary>The page with no Share button, for an exam whose link would need a key.</summary>
    internal static string Unshared(string html) =>
        html.IndexOf(ShareStart, StringComparison.Ordinal) is var at and >= 0 && html.IndexOf(ShareEnd + "</nav>", at, StringComparison.Ordinal) is var end and >= 0
            ? html.Remove(at, end + ShareEnd.Length - at) : html;

    /// <summary>The page whose Share link carries the start's token, run locally: the agent that reads it holds no cookie.</summary>
    internal static string SharedWith(string html, string token) =>
        html.Replace($"<wa-button {ShareButton}", $"<wa-button {ShareButton} data-t=\"{E(token)}\"");

    internal static string Close(StringBuilder page) =>
        page.Append("<footer class=\"note\"><a href=\"https://github.com/breitreiter/auspex/tree/master/docs\">Docs</a>. Components: Web Awesome, <a href=\"/assets/webawesome/LICENSE.md\">MIT licence</a>. Fonts: Geist, Geist Mono and Space Grotesk, <a href=\"/assets/fonts/README.md\">SIL Open Font Licence</a>.</footer></div></body></html>").ToString();

    static int tips;

    /// <summary>A tag whose meaning is one hover or one tab away: the tag, and Web Awesome's tooltip pointed at it. With no explanation it is the tag alone.</summary>
    internal static string Tagged(string classes, string label, string? says)
    {
        if (says is null) return $"<wa-badge class=\"{classes}\" appearance=\"outlined\">{E(label)}</wa-badge>";
        var id = $"tip{Interlocked.Increment(ref tips)}";
        return $"<wa-badge class=\"{classes}\" appearance=\"outlined\" id=\"{id}\" tabindex=\"0\">{E(label)}</wa-badge><wa-tooltip for=\"{id}\">{E(says)}</wa-tooltip>";
    }

    internal static string E(string text) => WebUtility.HtmlEncode(text);

    // A path as an href: each segment escaped, the slashes and a fragment kept.
    /// <summary>
    /// A check's reason as a table cell can hold it: its first line, cut at a word near <paramref name="most"/>
    /// characters, linking to the verdict on its try's stage page, where it is in full. The whole reason is the title.
    /// </summary>
    internal static string Reason(string exam, string stage, string check, string? reason, string? tryId, int most = 120)
    {
        if (string.IsNullOrEmpty(reason)) return "";
        var line = reason.Split('\n')[0].TrimEnd();
        var cut = line.Length > most ? line[..(line.LastIndexOf(' ', most) is > 40 and var at ? at : most)].TrimEnd(' ', ',', ';', ':') + "…" : line;
        var clipped = cut.Length < reason.TrimEnd().Length;
        var text = $"<span class=\"small dim\"{(clipped ? $" title=\"{E(reason)}\"" : "")}>{E(cut)}</span>";
        return tryId is null ? text
            : $"<span class=\"small\">{text} <a href=\"{U($"/{exam}/try/{tryId}/{stage}")}?check={Uri.EscapeDataString(check)}\">{(clipped ? "full reason" : "see the try")}</a></span>";
    }

    /// <summary>The address of a configuration's page by its unit's key: the name in the path and, in an exam with scenarios, the scenario beside it.</summary>
    /// <summary>
    /// A day Auspex gave (2026-12-17, or a time on it), in the one form every page uses: 17 Dec 2026. What does not read
    /// as a time is shown as it is. The walk of 2026-12-17, finding 13: three forms on the pages before.
    /// </summary>
    internal static string Day(string? iso) => At(iso) is { } at ? at.ToString("d MMM yyyy", CultureInfo.InvariantCulture) : iso ?? "";

    /// <summary>A time Auspex gave (2026-12-17T22:14Z), in the one form every page uses: 17 Dec 2026, 22:14 UTC.</summary>
    internal static string When(string? iso) => At(iso) is { } at ? When(at) : iso ?? "";

    internal static string When(DateTime utc) => utc.ToString("d MMM yyyy, HH:mm 'UTC'", CultureInfo.InvariantCulture);

    static DateTime? At(string? iso) =>
        iso is not null && DateTime.TryParse(iso, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var at) ? at : null;

    /// <summary>Words with what they rest on one hover or one tab away: Web Awesome's tooltip pointed at them. For an assessment, never for a link.</summary>
    internal static string Tipped(string html, string says, string? classes = null)
    {
        var id = $"tip{Interlocked.Increment(ref tips)}";
        return $"<span class=\"tip{(classes is null ? "" : " " + classes)}\" id=\"{id}\" tabindex=\"0\">{html}</span><wa-tooltip for=\"{id}\">{E(says)}</wa-tooltip>";
    }

    /// <summary>
    /// The tries a configuration has, and, when that is fewer than the exam asks for, what it plans (the walk of 2026-12-17,
    /// finding 8: "4 of 8 tries" read as half of them not counted). Linked is the count's own markup, a link or plain text.
    /// </summary>
    internal static string TriesMade(int made, int wanted, Func<string, string>? linked = null)
    {
        if (made == 0) return "not run yet";
        var count = (linked ?? (t => t))($"{made} {(made == 1 ? "try" : "tries")}");
        return made >= wanted ? count
            : $"{count} · {Tipped($"{wanted} planned", $"The exam plans {wanted} tries of each configuration. What is shown here rests on the {made} made so far.")}";
    }

    internal static string ConfigurationAt(string exam, string key) =>
        Auspex.Scenarios.Split(key) is var (name, scenario) ? AnswerPages.Q($"/{exam}/configuration/{name}", ("scenario", scenario)) : U($"/{exam}/configuration/{key}");

    internal static string U(string path) => E(string.Join('/', path.Split('/').Select(Uri.EscapeDataString)));
}
