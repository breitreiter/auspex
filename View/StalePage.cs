using System.Text;
using P = Auspex;
using static Auspex.View.Pages;

namespace Auspex.View;

/// <summary>
/// An exam's stale tries: made before the exam changed, still in the bank and in no number. Each is listed under the
/// configuration it ran as, with what moved since, in auspex's words. Where the exam's page and a configuration's row
/// say "stale", this is what opens; the address narrows it to one configuration, in one scenario.
/// </summary>
static class StalePage
{
    public static string Render(string root, Exam e, P.Exam exam, string? configuration, string? scenario)
    {
        var page = Open($"stale tries · {e.Id}", [("exams", "/"), (e.Id, $"/{e.Id}"), ("stale tries", null)], style: "one", share: ExamJson(e.Id));
        var (stale, problem) = Measured.Stale(root, exam);
        var tries = (stale ?? []).Where(t => P.Scenarios.Split(t.Configuration) is var (name, place) && (configuration is not { Length: > 0 } || name == configuration) && (scenario is not { Length: > 0 } || place == scenario)).ToList();
        var narrowed = configuration is { Length: > 0 } || scenario is { Length: > 0 };
        page.Append("<header style=\"display:flex;flex-direction:column;gap:10px\"><span class=\"kind\">stale tries</span>")
            .Append($"<h1 class=\"title\">{E(e.Id)}</h1><dl class=\"facts\">")
            .Append(ExamPage.Fact("Stale tries", tries.Count.ToString()))
            .Append(configuration is { Length: > 0 } ? ExamPage.Fact("Configuration", $"<a href=\"{U($"/{e.Id}/configuration/{configuration}")}\">{E(configuration)}</a>") : "")
            .Append(scenario is { Length: > 0 } ? ExamPage.Fact("Scenario", E(scenario)) : "")
            .Append("</dl>")
            .Append("<p class=\"small dim\" style=\"margin:0\">Stale tries were made before the exam changed. The tries are still there, but do not count toward scoring.</p>")
            .Append(narrowed ? $"<a class=\"small\" href=\"{U($"/{e.Id}/stale")}\">Every stale try of this exam</a>" : "").Append("</header>");
        if (stale is null) return Close(page.Append($"<div class=\"said\"><b>Auspex cannot read this exam's bank as it stands.</b></div><pre class=\"mono small soft\">{E(problem ?? "")}</pre>"));
        if (tries.Count == 0) return Close(page.Append("<div class=\"said soft\">No stale tries here.</div>"));

        ExamPage.Section(page, "Stale tries", "Each try under the configuration it ran as, with what changed since it was made. A configuration the exam no longer names is listed by the name its tries are filed under.");
        page.Append("<div style=\"min-width:760px\">");
        var first = true;
        foreach (var group in tries.GroupBy(t => t.Configuration))
        {
            page.Append($"<div class=\"row{(first ? " first" : "")}\" style=\"grid-template-columns:minmax(180px,260px) minmax(0,1fr);padding:14px 0\">")
                .Append($"<span class=\"name\">{E(Named(null, group.Key))}</span><span class=\"stack\" style=\"gap:8px\">");
            first = false;
            foreach (var t in group)
                page.Append($"<span style=\"display:flex;gap:6px 14px;flex-wrap:wrap;align-items:baseline\"><a class=\"mono\" href=\"{U($"/{e.Id}/try/{t.Try}")}\">{E(t.Try)}</a><span class=\"small soft\">{E(t.Why)}</span></span>");
            page.Append("</span></div>");
        }
        return Close(page.Append("</div></div></section>"));
    }
}
