namespace Auspex.Tests;

/// <summary>The site (docs/, served at auspex.bot) holds a copy it cannot do without, held to its source, and a pointer to its one guide.</summary>
public class SiteTests
{
    static string Docs(params string[] path) => Path.Combine([TestRepo.SourceRoot, "docs", .. path]);

    // The guide is docs/agent.md, which an agent is told to read at auspex.bot/agent.md; getting-started.md, where old links land, only points at it.
    [Fact]
    public void GettingStarted_PointsAtTheGuide() =>
        Assert.Contains("(agent.md)", File.ReadAllText(Docs("getting-started.md")));

    // The site's look is the viewer's: after a change to View/assets/one.css, copy it to docs/assets/.
    [Fact]
    public void TheSitesStyle_IsTheViewers() =>
        Assert.Equal(File.ReadAllText(Path.Combine(TestRepo.SourceRoot, "View", "assets", "one.css")), File.ReadAllText(Docs("assets", "one.css")));
}
