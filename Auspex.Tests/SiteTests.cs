namespace Auspex.Tests;

/// <summary>The site (docs/, served at auspex.bot) holds two copies it cannot do without; each is held to its source.</summary>
public class SiteTests
{
    static string Docs(params string[] path) => Path.Combine([TestRepo.SourceRoot, "docs", .. path]);

    // An agent is told to read auspex.bot/agent.md, and the guide is docs/getting-started.md: one document, served at both.
    [Fact]
    public void AgentMd_IsTheGettingStartedGuide() =>
        Assert.Equal(File.ReadAllText(Docs("getting-started.md")), File.ReadAllText(Docs("agent.md")));

    // The site's look is the viewer's: after a change to View/assets/one.css, copy it to docs/assets/.
    [Fact]
    public void TheSitesStyle_IsTheViewers() =>
        Assert.Equal(File.ReadAllText(Path.Combine(TestRepo.SourceRoot, "View", "assets", "one.css")), File.ReadAllText(Docs("assets", "one.css")));
}
