using System.Text;
using Markdig;
using Markdig.Renderers.Html;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using P = Auspex;
using static Auspex.View.Pages;

namespace Auspex.View;

/// <summary>
/// An exam's Analysis (auspex's plans/analysis.md): its writer's account of the exam, shown as someone's analysis and
/// none of auspex's. The byline first, then what has moved since it was stamped, then the prose, with each citation
/// marked as one and, where what it cites reads differently now, both readings beside it.
/// </summary>
static class AnalysisPage
{
    /// <summary>What a citation leads to, by its kind, as a link's title.</summary>
    static readonly Dictionary<string, string> Cites = new()
    {
        ["comparison"] = "Cites a comparison of two configurations", ["configuration"] = "Cites a configuration", ["try"] = "Cites a try",
        ["attempt"] = "Cites a stage of a try", ["step"] = "Cites a step of a try's transcript", ["prediction"] = "Cites a prediction", ["exam"] = "The exam's page", ["page"] = "A page of this exam",
    };

    public static string Render(string root, Exam e, P.Exam exam, string markdown)
    {
        var page = Open($"analysis · {e.Id}", [("exams", "/"), (e.Id, $"/{e.Id}"), ("analysis", null)], style: "one", share: ExamJson(e.Id));
        var stamp = P.Analysis.ReadStamp(exam.Dir);
        var (moved, problem) = stamp is null ? (null, null) : Measured.AnalysisMoved(root, exam, stamp, markdown);

        page.Append("<header style=\"display:flex;flex-direction:column;gap:10px\"><span class=\"kind\">analysis</span>")
            .Append($"<h1 class=\"title\">{E(e.Id)}</h1>")
            .Append(stamp is null
                ? "<p class=\"desc\">Not stamped: nothing here has been checked against the exam.</p>"
                : $"<p class=\"desc\">Written by {E(P.Analysis.Byline(stamp))}. Stamped {E(stamp.Stamped.Split('T')[0])}.</p>")
            .Append("<p class=\"small dim\" style=\"margin:0;max-width:760px\">This is its writer's account of the exam, and none of it is Auspex's. When it was stamped, Auspex checked that every link leads to something this exam holds ")
            .Append("and that every quote is in the step it cites. A count with no link to a comparison is the writer's own.</p></header>");

        if (problem is not null) page.Append($"<div class=\"said\"><b>Auspex cannot say what has moved.</b> <span class=\"soft\">{E(problem)}</span></div>");
        if (moved is { Lines.Count: > 0 })
        {
            page.Append("<div class=\"said\"><b>Moved since it was stamped.</b><ul class=\"soft\" style=\"margin:6px 0 0;padding-left:20px\">");
            foreach (var line in moved.Lines) page.Append($"<li>{E(line)}</li>");
            page.Append("</ul></div>");
        }

        var document = Markdown.Parse(markdown, P.Analysis.Pipeline);
        foreach (var link in document.Descendants<LinkInline>().Where(l => !l.IsImage).ToList())
        {
            if (P.Analysis.AddressOf(e.Id, link.Url) is not { Kind: { } kind } address) continue;
            var attributes = link.GetAttributes();
            attributes.AddClass(kind == "step" && P.Analysis.QuoteOf(link, markdown) is not null ? "cite quote" : "cite");
            attributes.AddProperty("title", Cites[kind]);
            var pinned = kind == "comparison" ? address.Canonical(e.Id) : kind == "prediction" ? $"/{e.Id}#prediction-{address.Prediction}" : address.Try is { } id ? $"/{e.Id}/try/{id}" : null;
            // A comparison cited with no `against` was pinned under the baseline's name.
            var said = pinned is null || moved is null ? null
                : moved.ByAddress.GetValueOrDefault(pinned) ?? (kind == "comparison" && address.Against is null && exam.Baseline is { } baseline ? moved.ByAddress.GetValueOrDefault((address with { Against = baseline }).Canonical(e.Id)) : null);
            if (said is not null) link.InsertAfter(new HtmlInline($" <span class=\"moved\">({E(said)})</span>"));
        }
        page.Append("<article class=\"prose\">").Append(document.ToHtml(P.Analysis.Pipeline)).Append("</article>");
        return Close(page);
    }

    /// <summary>The line on the exam's page that leads here: the byline, and how much has moved. Nothing when the exam has no Analysis.</summary>
    public static void Line(StringBuilder page, string root, Exam e, P.Exam exam)
    {
        if (P.Analysis.Read(exam.Dir) is not { } markdown) return;
        var stamp = P.Analysis.ReadStamp(exam.Dir);
        var moved = stamp is null ? null : Measured.AnalysisMoved(root, exam, stamp, markdown).Moved;
        page.Append($"<div class=\"said\"><a href=\"{U($"/{e.Id}/analysis")}\">Analysis</a> <span class=\"soft\">")
            .Append(stamp is null ? "not stamped" : $"by {E(P.Analysis.Byline(stamp))}, stamped {E(stamp.Stamped.Split('T')[0])}")
            .Append(moved is { Lines.Count: > 0 and var n } ? $" · {n} {(n == 1 ? "thing has" : "things have")} moved since" : "").Append("</span></div>");
    }
}
