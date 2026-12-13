using System.Text;
using Markdig;
using Markdig.Renderers.Html;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using P = Auspex;
using static Auspex.View.Pages;

namespace Auspex.View;

/// <summary>
/// An exam's Analysis (auspex's plans/analysis.md): its writer's account of the exam, shown in a section of the exam's
/// page as someone's analysis and none of auspex's. Who wrote it and when beside the heading, then the prose, with each citation
/// marked as one. What has moved under it since it was stamped is for its writer (`auspex analysis`), never shown to a reader.
/// </summary>
static class AnalysisPage
{
    /// <summary>What a citation leads to, by its kind, as a link's title.</summary>
    static readonly Dictionary<string, string> Cites = new()
    {
        ["comparison"] = "Cites a comparison of two configurations", ["configuration"] = "Cites a configuration", ["try"] = "Cites a try",
        ["attempt"] = "Cites a stage of a try", ["step"] = "Cites a step of a try's transcript", ["prediction"] = "Cites a prediction", ["exam"] = "The exam's page", ["page"] = "A page of this exam",
    };

    /// <summary>The Analysis as a section of the exam's page. Nothing when the exam has no Analysis.</summary>
    public static void Section(StringBuilder page, Exam e, P.Exam exam)
    {
        if (P.Analysis.Read(exam.Dir) is not { } markdown) return;
        var stamp = P.Analysis.ReadStamp(exam.Dir);

        ExamPage.Section(page, "Analysis", "A summary of the findings, in its writer's words. " + (stamp is null ? "Not stamped: nothing here has been checked against the exam." : WrittenBy(stamp) + "."),
            "display:flex;flex-direction:column;gap:14px", id: "analysis");

        var document = Markdown.Parse(markdown, P.Analysis.Pipeline);
        foreach (var link in document.Descendants<LinkInline>().Where(l => !l.IsImage).ToList())
        {
            if (P.Analysis.AddressOf(e.Id, link.Url) is not { Kind: { } kind } address) continue;
            var attributes = link.GetAttributes();
            attributes.AddClass(kind == "step" && P.Analysis.QuoteOf(link, markdown) is not null ? "cite quote" : "cite");
            attributes.AddProperty("title", Cites[kind]);
        }
        page.Append("<article class=\"prose\">").Append(document.ToHtml(P.Analysis.Pipeline)).Append("</article></div></section>");
    }

    static string WrittenBy(P.AnalysisStamp stamp) =>
        (stamp.With is { Count: > 0 } with ? $"Co-written by {string.Join(" and ", [stamp.WrittenBy, .. with])}" : $"Written by {stamp.WrittenBy}")
        + $" on {stamp.Stamped.Split('T')[0]}";
}
