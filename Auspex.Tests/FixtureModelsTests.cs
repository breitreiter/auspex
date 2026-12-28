namespace Auspex.Tests;

/// <summary>A model a fixture's service asks (image.models): named by family and class, found in the machine's judges, and handed to the service by variable.</summary>
public class FixtureModelsTests
{
    static readonly Dictionary<string, JudgeDef> Judges = new()
    {
        ["jev"] = new("systemone", "http://gw.example/decisions", "jev", "${AUSPEX_TEST_KEY}", "claude", null),
        ["haiku"] = new("chat", "http://gw.example/anthropic/v1/", "claude-haiku-5-5", "${AUSPEX_TEST_KEY}", "claude", null, "haiku"),
        ["sonnet"] = new("chat", "http://gw.example/anthropic/v1", "claude-sonnet-5-5", "${AUSPEX_TEST_KEY}", "claude", null, "sonnet"),
        ["local"] = new("chat", "http://localhost:8080/v1", "qwen", null, "qwen", null, "coder"),
    };

    [Fact]
    public void ForService_TakesTheOneChatEntryOfTheFamilyAndClass()
    {
        var model = Auspex.Judges.ForService(Judges, "writer", new FixtureModel("Claude", "haiku"), out var problem);
        Assert.Null(problem);
        Assert.Equal(("writer", "haiku"), (model!.Role, model.Judge));
    }

    [Fact]
    public void ForService_SaysWhy_WhenNoneSeveralOrOnThisMachine()
    {
        Assert.Null(Auspex.Judges.ForService(Judges, "writer", new FixtureModel("glm"), out var none));
        Assert.Contains("no chat entry of family glm", none);
        Assert.Null(Auspex.Judges.ForService(Judges, "writer", new FixtureModel("claude"), out var several));
        Assert.Contains("several chat entries of family claude", several);
        Assert.Contains("haiku, sonnet", several);
        Assert.Null(Auspex.Judges.ForService(Judges, "picker", new FixtureModel("qwen", "coder"), out var loopback));
        Assert.Contains("loopback", loopback);
    }

    [Fact]
    public void AFixturesModels_OpenTheirHost_AndReachItsServicesByVariable()
    {
        Environment.SetEnvironmentVariable("AUSPEX_TEST_KEY", "k-123");
        var fixture = new Fixture
        {
            Id = "f", Dir = "/nowhere", Hash = "h",
            Def = new FixtureDef("f", null, null, null, null, Image: new FixtureImage("img", null, null, Models: new() { ["writer"] = new("claude", "haiku") })),
            Models = [Auspex.Judges.ForService(Judges, "writer", new FixtureModel("claude", "haiku"), out _)!],
        };

        Assert.Equal(["api.example", "gw.example"], HarborCompile.Hosts(new AgentRoute("https://api.example/v1", "key"), fixture));
        var env = fixture.ModelEnv();
        Assert.Equal("http://gw.example/anthropic/v1", env["AUSPEX_MODEL_WRITER_URL"]);
        Assert.Equal("claude-haiku-5-5", env["AUSPEX_MODEL_WRITER_MODEL"]);
        Assert.Equal("k-123", env["AUSPEX_MODEL_WRITER_KEY"]);
        Assert.Equal(("claude", "haiku"), (env["AUSPEX_MODEL_WRITER_FAMILY"], env["AUSPEX_MODEL_WRITER_CLASS"]));
    }

    [Fact]
    public void AFixtureLoadedWithNoJudges_RefusesToHandItsModelsOver()
    {
        var fixture = new Fixture { Id = "f", Dir = "/nowhere", Hash = "h", Def = new FixtureDef("f", null, null, null, null, Image: new FixtureImage("img", null, null, Models: new() { ["writer"] = new("claude") })) };
        Assert.Contains("image.models", Assert.Throws<AuspexException>(() => fixture.ModelEnv()).Message);
    }
}
