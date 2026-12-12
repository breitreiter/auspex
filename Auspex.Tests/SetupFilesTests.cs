using System.Net;
using System.Text.Json.Nodes;
using Auspex;

namespace Auspex.Tests;

/// <summary>`auspex setup` and `setup --check`: the variables a machine's config names, asked for where nothing sets them, tried where they are used.</summary>
public class SetupFilesTests : IDisposable
{
    readonly string root = Directory.CreateTempSubdirectory("auspex-setup-").FullName;
    readonly string env;
    readonly string exams;
    // Process-wide: names of this test's own, so parallel tests cannot collide.
    readonly string tag = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
    string KeyVar => $"AUSPEX_TEST_{tag}_KEY";
    string GatewayVar => $"AUSPEX_TEST_{tag}_GATEWAY";

    public SetupFilesTests()
    {
        exams = Path.Combine(root, "exams");
        env = Path.Combine(root, "profile", "env");
    }

    public void Dispose()
    {
        Environment.SetEnvironmentVariable(KeyVar, null);
        Environment.SetEnvironmentVariable(GatewayVar, null);
        Directory.Delete(root, recursive: true);
    }

    string Shown(string file) => SetupCheck.Shown(Path.Combine(exams, file));

    /// <summary>A machine as an agent leaves it: nb on a gateway, Claude Code on the same gateway, a chat judge and a decider, one key for all.</summary>
    void WriteConfig()
    {
        Directory.CreateDirectory(exams);
        File.WriteAllText(Path.Combine(exams, "auspex.json"), new JsonObject
        {
            ["//"] = "a comment naming ${NOT_A_VARIABLE} is not read",
            ["nb"] = new JsonObject { ["path"] = TestRepo.NbPath, ["config"] = "nb.json" },
            ["agents"] = new JsonObject { ["claude-code"] = new JsonObject { ["base_url"] = $"${{{GatewayVar}}}/anthropic", ["api_key"] = $"${{{KeyVar}}}" } },
            ["judges"] = new JsonObject
            {
                ["glm"] = new JsonObject { ["kind"] = "chat", ["endpoint"] = $"${{{GatewayVar}}}/openrouter/v1", ["model"] = "z-ai/glm", ["api_key"] = $"${{{KeyVar}}}" },
                ["jev"] = new JsonObject { ["kind"] = "systemone", ["endpoint"] = $"${{{GatewayVar}}}/decisions", ["api_key"] = $"${{{KeyVar}}}" },
            },
        }.ToJsonString());
        File.WriteAllText(Path.Combine(exams, "nb.json"), new JsonObject
        {
            ["ChatProviders"] = new JsonArray(
                new JsonObject { ["Name"] = "Mock", ["Response"] = "OK" },
                new JsonObject { ["Name"] = "local", ["Provider"] = "LocalLlm", ["Endpoint"] = $"${{{GatewayVar}}}/qcoder/v1", ["ApiKey"] = $"${{{KeyVar}}}" }),
        }.ToJsonString());
    }

    static SetupTests.RoutedHttp Gateway(HttpStatusCode status = HttpStatusCode.OK) =>
        new(("/models", status, status == HttpStatusCode.OK ? """{"data":[{"id":"m2"},{"id":"m1"}]}""" : """{"error":{"message":"bad key"}}"""));

    async Task<(int Exit, string Output)> Check(bool probe = false, HttpMessageHandler? http = null)
    {
        var output = new StringWriter();
        var exit = await SetupCheck.RunAsync(root, probe, output, http is null ? null : new HttpClient(http), env);
        return (exit, output.ToString());
    }

    async Task<string> Run(Setup.Ask? ask, HttpMessageHandler? http = null, params string[] again)
    {
        var output = new StringWriter();
        Assert.Equal(0, await Setup.RunAsync(root, [.. again], output, ask, env, http is null ? null : new HttpClient(http)));
        return output.ToString();
    }

    [Fact]
    public void TheVariablesAConfigNames_AreFoundWithEveryPlace()
    {
        WriteConfig();
        var variables = Named.Variables(exams);
        Assert.Equal([GatewayVar, KeyVar], variables.Select(v => v.Name));
        Assert.Equal(
        [
            $"{Shown("auspex.json")} agents.claude-code.api_key", $"{Shown("auspex.json")} judges.glm.api_key", $"{Shown("auspex.json")} judges.jev.api_key",
            $"{Shown("nb.json")} ChatProviders \"local\".ApiKey",
        ], variables[1].Where);
    }

    [Fact]
    public void AKeyIsTriedWhereItIsUsed_InThatPlacesDialect()
    {
        WriteConfig();
        Assert.Equal(
        [
            ($"{Shown("nb.json")} provider \"local\"", KeyCheck.Compatible),
            ($"{Shown("auspex.json")} agents.claude-code", KeyCheck.Anthropic),
            ($"{Shown("auspex.json")} judges.glm", KeyCheck.Compatible),
            ($"{Shown("auspex.json")} judges.jev", null),
        ], Named.Places(exams).Select(p => (p.Label, p.Dialect)));
    }

    [Fact]
    public async Task Setup_OnAFreshRoot_WritesWhatThePlaygroundNeeds_AndAsksForNothing()
    {
        var said = await Run(_ => throw new InvalidOperationException("nothing should be asked"));

        Assert.True(File.Exists(Path.Combine(exams, "auspex.json")) && File.Exists(Path.Combine(exams, "nb.json")) && File.Exists(Path.Combine(exams, ".gitignore")));
        Assert.False(File.Exists(Path.Combine(exams, "setup.json")));
        Assert.Contains("names no variable, so there is no key to ask for", said);
        Assert.False(File.Exists(env));
        // Run again, nothing is written again and nothing a person wrote is touched.
        File.WriteAllText(Path.Combine(exams, "nb.json"), "{ \"mine\": true }");
        Assert.DoesNotContain("wrote", await Run(null));
        Assert.Equal("{ \"mine\": true }", File.ReadAllText(Path.Combine(exams, "nb.json")));
    }

    [Fact]
    public async Task Setup_AsksForWhatNothingSets_KeepsItInTheEnvFile_AndTriesItWhereItIsUsed()
    {
        WriteConfig();
        Environment.SetEnvironmentVariable(GatewayVar, "http://gateway.test");
        var asked = new List<string>();
        var http = Gateway();

        var said = await Run(v => { asked.Add(v.Name); return "sk-secret-value-123"; }, http);

        Assert.Equal([KeyVar], asked);   // the gateway's address is set already
        Assert.Contains((KeyVar, "sk-secret-value-123"), EnvFile.Parse(env));
        Assert.DoesNotContain("sk-secret-value-123", said);
        Assert.Contains($"{GatewayVar}: set (environment)", said);
        Assert.Contains($"tried {Shown("nb.json")} provider \"local\": answered, 2 models", said);
        Assert.Contains($"tried {Shown("auspex.json")} agents.claude-code: ok, 2 models", said);
        Assert.Contains($"tried {Shown("auspex.json")} judges.jev: not tried, a decisions endpoint lists no models", said);
        Assert.Equal("sk-secret-value-123", http.Header(1, "x-api-key"));
        Assert.Equal("http://gateway.test/anthropic/v1/models?limit=1000", http.Requests[1].RequestUri!.ToString());

        // Set now, so a second run asks nothing; named on the command line, it is asked again and replaced.
        asked.Clear();
        await Run(v => { asked.Add(v.Name); return "x"; }, Gateway());
        Assert.Empty(asked);
        await Run(_ => "sk-another-value-456", Gateway(), KeyVar);
        Assert.Contains((KeyVar, "sk-another-value-456"), EnvFile.Parse(env));
    }

    [Fact]
    public async Task Setup_ARefusedKey_IsSaidInTheProvidersWords_AndASkippedOneStaysUnset()
    {
        WriteConfig();
        Environment.SetEnvironmentVariable(GatewayVar, "http://gateway.test");
        var said = await Run(_ => "sk-bad-value-0000", Gateway(HttpStatusCode.Unauthorized));
        Assert.Contains($"tried {Shown("nb.json")} provider \"local\": the key was refused (401 bad key)", said);
        Assert.Contains($"To enter one again: `auspex setup <NAME>`.", said);

        Environment.SetEnvironmentVariable(KeyVar, null);
        File.Delete(env);
        said = await Run(_ => "");
        Assert.Contains("  skipped", said);
        Assert.Contains($"Still not set: {KeyVar}.", said);
        Assert.False(File.Exists(env));
    }

    [Fact]
    public async Task Setup_WithNoTerminal_AsksNothing_AndSaysWhatIsNotSet()
    {
        WriteConfig();
        var said = await Run(null);
        Assert.Contains($"{KeyVar}: not set; named in ", said);
        Assert.Contains("No terminal here, so nothing was asked. Ask the user to run `auspex setup` at a terminal", said);
        Assert.False(File.Exists(env));
    }

    [Fact]
    public async Task Check_BeforeAnything_SaysToRunSetup()
    {
        var (exit, output) = await Check();
        Assert.Equal(1, exit);
        Assert.Contains($"problem: {Shown("auspex.json")} does not exist; run `auspex setup`", output);
    }

    [Fact]
    public async Task Check_ReadsTheConfigAlone_NamesWhatIsNotSet_AndNeverAValue()
    {
        WriteConfig();
        Environment.SetEnvironmentVariable(GatewayVar, "http://gateway.test");
        var (exit, output) = await Check();
        Assert.Equal(1, exit);
        Assert.Contains($"variable {GatewayVar}: set (environment); named in ", output);
        Assert.Contains($"variable {KeyVar}: not set; named in ", output);
        Assert.Contains($"problem: {KeyVar} is not set", output);
        Assert.Contains($"uses a key: {Shown("auspex.json")} judges.jev (cannot be tried: a decisions endpoint lists no models)", output);

        EnvFile.Set(env, KeyVar, "sk-secret-value-123");
        Environment.SetEnvironmentVariable(KeyVar, "sk-secret-value-123");
        (exit, output) = await Check();
        Assert.Equal(0, exit);
        Assert.Contains($"variable {KeyVar}: set (env file)", output);
        Assert.Contains("missing: nothing the config here names", output);
        Assert.DoesNotContain("sk-secret-value-123", output);
        Assert.DoesNotContain("gateway.test", output);
    }

    [Fact]
    public async Task Check_Probe_TriesEveryPlace_ListsTheModels_AndARefusalIsAProblem()
    {
        WriteConfig();
        Environment.SetEnvironmentVariable(GatewayVar, "http://gateway.test");
        Environment.SetEnvironmentVariable(KeyVar, "sk-secret-value-123");
        var (exit, output) = await Check(probe: true, Gateway());
        Assert.Equal(0, exit);
        Assert.Contains($"tried {Shown("auspex.json")} judges.glm: answered, 2 models: m1, m2", output);

        (exit, output) = await Check(probe: true, Gateway(HttpStatusCode.Unauthorized));
        Assert.Equal(1, exit);
        Assert.Contains($"problem: {Shown("auspex.json")} agents.claude-code: the key was refused; ask the user to run `auspex setup {KeyVar}`", output);
        Assert.DoesNotContain("sk-secret-value-123", output);
    }

    // The review of 2026-12-12: each of these showed a value, or crashed, or said the wrong thing.

    [Fact]
    public async Task ATokenInAHeader_IsAVariableLikeAnyOther_AndIsSentWhenThePlaceIsTried()
    {
        Directory.CreateDirectory(exams);
        File.WriteAllText(Path.Combine(exams, "auspex.json"), new JsonObject { ["nb"] = new JsonObject { ["path"] = TestRepo.NbPath } }.ToJsonString());
        File.WriteAllText(Path.Combine(exams, "nb.json"), new JsonObject
        {
            ["ChatProviders"] = new JsonArray(new JsonObject
            {
                ["Name"] = "gw", ["Provider"] = "localllm", ["Endpoint"] = "http://gateway.test/v1", ["MaxContextTokens"] = 1000,
                ["Headers"] = new JsonObject { ["cf-aig-authorization"] = $"Bearer ${{{KeyVar}}}" },
            }),
        }.ToJsonString());
        Assert.Equal([KeyVar], Named.Variables(exams).Select(v => v.Name));
        var http = Gateway();
        var said = await Run(_ => "tok-secret-value-789", http);
        Assert.Contains($"tried {Shown("nb.json")} provider \"gw\": answered, 2 models", said);
        Assert.Equal("Bearer tok-secret-value-789", http.Header(0, "cf-aig-authorization"));
        Assert.DoesNotContain("tok-secret-value-789", said);
    }

    [Fact]
    public async Task NoSecretComesBack_WhateverTheProviderEchoes_AndAnAddressThatCannotBeAskedIsSaid()
    {
        WriteConfig();
        Environment.SetEnvironmentVariable(KeyVar, "sk-secret-value-123");
        // The provider quotes the key far into a long body, across where the excerpt is cut, and the address too.
        Environment.SetEnvironmentVariable(GatewayVar, "http://gateway.test");
        var echo = new SetupTests.RoutedHttp(("/models", HttpStatusCode.Unauthorized, new string('x', 190) + " sk-secret-value-123 at http://gateway.test/openrouter/v1/models"));
        var (_, output) = await Check(probe: true, echo);
        Assert.DoesNotContain("sk-secret", output);
        Assert.DoesNotContain("gateway.test", output);

        // An address with no scheme is an answer, not a stack trace.
        Environment.SetEnvironmentVariable(GatewayVar, "gateway.test:9");
        (var exit, output) = await Check(probe: true, Gateway());
        Assert.Contains("is not an address that can be asked", output);
        Assert.DoesNotContain("gateway.test", output);
        Assert.Equal(0, exit);   // not a refused key, so not a problem line
    }

    [Fact]
    public async Task Check_SaysWhichValueIsUsed_WhenTheShellAndTheEnvFileDisagree_AndAnEmptyExportIsNotSet()
    {
        WriteConfig();
        Environment.SetEnvironmentVariable(GatewayVar, "http://gateway.test");
        EnvFile.Set(env, KeyVar, "sk-in-the-file-0001");
        Environment.SetEnvironmentVariable(KeyVar, "sk-in-the-shell-0002");
        Assert.Contains($"variable {KeyVar}: set (environment, which overrides another value in the env file)", (await Check()).Output);
        Assert.Contains($"{KeyVar} is also exported in your shell", await Run(_ => "sk-typed-again-0003", Gateway(), KeyVar));

        Environment.SetEnvironmentVariable(KeyVar, "");
        var (exit, output) = await Check();
        Assert.Contains($"variable {KeyVar}: not set", output);
        Assert.Equal(1, exit);
    }

    [Fact]
    public async Task Check_AKeyWrittenIntoTheConfig_IsAProblem()
    {
        WriteConfig();
        Environment.SetEnvironmentVariable(GatewayVar, "http://gateway.test");
        Environment.SetEnvironmentVariable(KeyVar, "sk-secret-value-123");
        var file = Path.Combine(exams, "nb.json");
        File.WriteAllText(file, File.ReadAllText(file).Replace($"${{{KeyVar}}}", "sk-written-in-the-file"));
        var (exit, output) = await Check();
        Assert.Equal(1, exit);
        Assert.Contains($"problem: {Shown("nb.json")} provider \"local\" holds its key as written", output);
        Assert.DoesNotContain("sk-written-in-the-file", output);
    }

    [Fact]
    public async Task Setup_NamedWithNoTerminal_SaysItIsSetAndToBeAskedAgain()
    {
        WriteConfig();
        Environment.SetEnvironmentVariable(KeyVar, "sk-secret-value-123");
        Assert.Contains($"{KeyVar}: set (environment); to be asked for again", await Run(null, null, KeyVar));
    }

    [Fact]
    public void GitIgnore_NamesTheMachinesFiles_Once()
    {
        Assert.True(SetupFiles.EnsureGitIgnore(exams));
        Assert.False(SetupFiles.EnsureGitIgnore(exams));
        var lines = File.ReadAllLines(Path.Combine(exams, ".gitignore"));
        Assert.Contains("auspex.json", lines);
        Assert.Contains("nb.json", lines);
    }
}
