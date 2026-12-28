namespace Auspex.Tests;

/// <summary>The tool an agent asks a fixture's simulated user by (image.ask): told by what the fixture declares, under each agent's name for it, and never by a name auspex holds.</summary>
public class FixtureAskTests
{
    static readonly HashSet<string> Ask = new FixtureAsk("ask", "user").Names();

    [Theory]
    [InlineData("ask_user")]            // nb
    [InlineData("mcp__ask__user")]      // Claude Code, Qwen Code, Codex
    [InlineData("user")]                // Codex before issue 31, whose trajectory kept the tool's name alone
    public void TheDeclaredTool_IsAnAsk_UnderEachAgentsNameForIt(string name) => Assert.Equal("ask", Ingest.KindOf(name, Ask));

    [Fact]
    public void WithNothingDeclared_NoNameIsTheUsersTool()
    {
        Assert.Null(Ingest.KindOf("ask_user"));
        Assert.Null(Ingest.KindOf("user"));
        Assert.Equal("mcp", Ingest.KindOf("mcp__ask__user"));
    }

    [Fact]
    public void AnotherServersTool_StaysWhatItWas()
    {
        Assert.Equal("mcp", Ingest.KindOf("mcp__github__get_issue", Ask));
        Assert.Equal("shell", Ingest.KindOf("Bash", Ask));
    }

    [Fact]
    public void TheDeclaration_IsNoPartOfWhatAFixtureIs()
    {
        static string Built(FixtureAsk? ask) => System.Text.Json.JsonSerializer.Serialize(
            new { Image = new FixtureImage("img", null, null, Ask: ask) with { Ask = null } }, Exam.JsonOptions);
        Assert.Equal(Built(null), Built(new FixtureAsk("ask", "user")));
    }
}
