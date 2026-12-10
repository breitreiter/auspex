using System.Text.Json.Nodes;
using Auspex;

namespace Auspex.Tests;

/// <summary>
/// Evidence a fixture's services hand the checks (image.collect, issue 17), as it is compiled: a collect hook and an
/// artifact per service at the task's level, and the path in every stage's verifier. Nothing here starts a container;
/// the scripted control (Auspex.Tests/exams/evidence-harbor on fixtures/tally) was run on rootless podman by hand on
/// 2026-11-30, under no network and under an allowlist, and again that day with a name for the tally (image.hosts).
/// </summary>
public class EvidenceHarborTests
{
    const string Key = "control";

    static (TestRepo Repo, string Task) Compiled()
    {
        var repo = new TestRepo();
        repo.CopyExam("evidence-harbor");
        var exam = repo.LoadExam("evidence-harbor");
        var dir = Path.Combine(repo.Root, "compiled");
        HarborCompile.Job(dir, exam, exam.Assistants.Single(v => v.Id == Key), new AgentRoute(null, null), nbImage: "auspex-nb:test");
        return (repo, dir);
    }

    [Fact]
    public void AServicesEvidence_IsAHookAndAnArtifactOfTheTask_AfterTheDiff_AndBeforeTheSteps()
    {
        var (repo, task) = Compiled();
        using var _ = repo;
        var toml = File.ReadAllText(Path.Combine(task, "task.toml"));

        var expected = """

            [[verifier.collect]]
            service = "tally"
            command = "mkdir -p /evidence && wget -qO /evidence/requests.txt http://127.0.0.1:8090/requests"

            [[artifacts]]
            service = "tally"
            source = "/evidence/requests.txt"

            [[steps]]
            name = "alpha"

            """.ReplaceLineEndings("\n");
        Assert.Contains(expected, toml);
        Assert.True(toml.IndexOf("git diff --cached", StringComparison.Ordinal) < toml.IndexOf("service = \"tally\"", StringComparison.Ordinal));
    }

    [Fact]
    public void EveryStagesVerifier_IsToldWhereTheEvidenceIs()
    {
        var (repo, task) = Compiled();
        using var _ = repo;
        foreach (var stage in new[] { "alpha", "beta", "missed" })
            Assert.Contains("export AUSPEX_EVIDENCE_TALLY='/evidence/requests.txt'\n", File.ReadAllText(Path.Combine(task, "steps", stage, "tests", "env.sh")));
    }

    [Fact]
    public void AFixturesNames_GoOnHarborsSidecar_WhoseNamespaceTheAgentJoins()
    {
        var (repo, task) = Compiled();
        using var _ = repo;
        var compose = File.ReadAllText(Path.Combine(task, "environment", "docker-compose.yaml"));
        Assert.Contains("\n  harbor-docker-egress-control-sidecar: { extra_hosts: [\"tally.test:127.0.0.1\"] }\n", compose);
        Assert.Contains("\n  main: { cap_drop: [NET_RAW] }\n", compose);
    }

    [Theory]
    [InlineData("http://tally.test", "127.0.0.1", "not a host name")]
    [InlineData("tally.test:8090", "127.0.0.1", "not a host name")]
    [InlineData("tally.test", "tally", "'tally' is not one")]
    [InlineData("tally.test", "::1", "as IPv4")]
    [InlineData("tally.test", "127.0.0.999", "'127.0.0.999' is not one")]
    public void AName_IsValidated(string name, string address, string message)
    {
        using var repo = new TestRepo();
        repo.CopyExam("evidence-harbor");
        repo.EditJson("../fixtures/tally/fixture.json", f => f["image"]!["hosts"] = new JsonObject { [name] = address });
        Assert.Contains(repo.Problems("evidence-harbor"), p => p.Field == $"image.hosts.{name}" && p.Message.Contains(message));
    }

    [Fact]
    public void AFixtureThatCollectsNothing_CompilesAsBefore()
    {
        using var repo = new TestRepo();
        repo.CopyExam("evidence-harbor");
        repo.EditJson("../fixtures/tally/fixture.json", f => f["image"]!.AsObject().Remove("collect"));
        var exam = repo.LoadExam("evidence-harbor");
        var dir = Path.Combine(repo.Root, "compiled");
        HarborCompile.Job(dir, exam, exam.Assistants.Single(v => v.Id == Key), new AgentRoute(null, null), nbImage: "auspex-nb:test");

        Assert.DoesNotContain("[[artifacts]]", File.ReadAllText(Path.Combine(dir, "task.toml")));
        Assert.DoesNotContain("AUSPEX_EVIDENCE", File.ReadAllText(Path.Combine(dir, "steps", "alpha", "tests", "env.sh")));
    }

    /// <summary>What a check can see is part of what a try was made under: the image block is in the record's fixture.built.</summary>
    [Fact]
    public void ChangingWhatIsCollected_IsAnotherJob()
    {
        using var repo = new TestRepo();
        repo.CopyExam("evidence-harbor");
        var exam = repo.LoadExam("evidence-harbor");
        var key = exam.Assistants[0].Id!;
        var before = exam.MetOf(key);
        repo.EditJson("../fixtures/tally/fixture.json", f => f["image"]!["collect"]![0]!["path"] = "/evidence/other.txt");
        Assert.Equal([Parts.FixtureBuilt], Parts.Moved(before, repo.LoadExam("evidence-harbor").MetOf(key)).Select(m => m.Part));
    }

    const string ReadyCommand = "wget -qO /dev/null http://127.0.0.1:8090/requests";

    [Fact]
    public void WhenTheServicesAreReady_IsWaitedForBeforeTheFirstStage_AskedBeforeEachOne_AndWaitedForByTheChecks()
    {
        // Harbor starts the agent as soon as the containers are up, and a service that never started gave a whole try of an
        // agent working against nothing. image.ready is Harbor's health check: its failure ends the trial before the agent.
        using var repo = new TestRepo();
        repo.CopyExam("evidence-harbor");
        repo.EditJson("../fixtures/tally/fixture.json", f => f["image"]!["ready"] = JsonNode.Parse($$"""{ "command": "{{ReadyCommand}}", "timeout_s": 90 }"""));
        var exam = repo.LoadExam("evidence-harbor");
        var task = Path.Combine(repo.Root, "compiled");
        HarborCompile.Job(task, exam, exam.Assistants.Single(v => v.Id == Key), new AgentRoute(null, null), nbImage: "auspex-nb:test");
        var toml = File.ReadAllText(Path.Combine(task, "task.toml"));

        Assert.Contains($"""

            [environment.healthcheck]
            command = "{ReadyCommand}"
            timeout_sec = 15.0
            interval_sec = 2.0
            start_interval_sec = 2.0
            start_period_sec = 90.0
            retries = 1

            [verifier]
            """.ReplaceLineEndings("\n"), toml);
        Assert.Contains($"""
            [[steps]]
            name = "beta"

            [steps.healthcheck]
            command = "{ReadyCommand}"
            timeout_sec = 15.0
            interval_sec = 2.0
            start_interval_sec = 2.0
            start_period_sec = 0.0
            retries = 3

            """.ReplaceLineEndings("\n"), toml);
        Assert.Equal(3, System.Text.RegularExpressions.Regex.Matches(toml, @"\[steps\.healthcheck\]").Count);
        Assert.Contains($"ready_by=$((SECONDS + 90))\nuntil bash -c '{ReadyCommand}' > \"$out/ready.out\" 2>&1; do", File.ReadAllText(Path.Combine(task, "steps", "alpha", "tests", "test.sh")));
    }

    [Fact]
    public void AFixtureThatSaysNothingOfReady_CompilesNoHealthCheck()
    {
        var (repo, task) = Compiled();
        using var _ = repo;
        Assert.DoesNotContain("healthcheck", File.ReadAllText(Path.Combine(task, "task.toml")));
        Assert.DoesNotContain("ready_by", File.ReadAllText(Path.Combine(task, "steps", "alpha", "tests", "test.sh")));
    }

    [Fact]
    public void WhatReadyAsks_IsPartOfWhatATryMet()
    {
        using var repo = new TestRepo();
        repo.CopyExam("evidence-harbor");
        var exam = repo.LoadExam("evidence-harbor");
        var key = exam.Assistants[0].Id!;
        var before = exam.MetOf(key);
        repo.EditJson("../fixtures/tally/fixture.json", f => f["image"]!["ready"] = JsonNode.Parse($$"""{ "command": "{{ReadyCommand}}" }"""));
        Assert.Equal([Parts.FixtureBuilt], Parts.Moved(before, repo.LoadExam("evidence-harbor").MetOf(key)).Select(m => m.Part));
    }

    [Theory]
    [InlineData("""{ "timeout_s": 30 }""", "image.ready.command", "required")]
    [InlineData("""{ "command": "true", "timeout_s": 0 }""", "image.ready.timeout_s", "over 0")]
    [InlineData("""{ "command": "true", "timeout_s": 4000 }""", "image.ready.timeout_s", "at most 1800")]
    public void Ready_IsValidated(string ready, string field, string message)
    {
        using var repo = new TestRepo();
        repo.CopyExam("evidence-harbor");
        repo.EditJson("../fixtures/tally/fixture.json", f => f["image"]!["ready"] = JsonNode.Parse(ready));
        Assert.Contains(repo.Problems("evidence-harbor"), p => p.Field == field && p.Message.Contains(message));
    }

    [Theory]
    [InlineData("""{ "service": "main", "command": "true", "path": "/evidence" }""", "image.collect[0].service", "main is the agent's container")]
    [InlineData("""{ "service": "auspex-relay", "command": "true", "path": "/evidence" }""", "image.collect[0].service", "auspex's own service")]
    [InlineData("""{ "command": "true", "path": "/evidence" }""", "image.collect[0].service", "required")]
    [InlineData("""{ "service": "tally", "path": "/evidence" }""", "image.collect[0].command", "required")]
    [InlineData("""{ "service": "tally", "command": "true", "path": "evidence/record.json" }""", "image.collect[0].path", "an absolute path")]
    [InlineData("""{ "service": "tally", "command": "true", "path": "/evidence/../app" }""", "image.collect[0].path", "an absolute path")]
    [InlineData("""{ "service": "tally", "command": "true", "path": "/app/evidence" }""", "image.collect[0].path", "/app is taken there")]
    [InlineData("""{ "service": "tally", "command": "true", "path": "/logs" }""", "image.collect[0].path", "/logs is taken there")]
    public void AnEntry_IsValidated(string entry, string field, string message)
    {
        using var repo = new TestRepo();
        repo.CopyExam("evidence-harbor");
        repo.EditJson("../fixtures/tally/fixture.json", f => f["image"]!["collect"] = new JsonArray(JsonNode.Parse(entry)));
        Assert.Contains(repo.Problems("evidence-harbor"), p => p.Field == field && p.Message.Contains(message));
    }

    [Fact]
    public void AServiceIsCollectedFromOnce_SinceACheckReadsOnePathAService()
    {
        using var repo = new TestRepo();
        repo.CopyExam("evidence-harbor");
        repo.EditJson("../fixtures/tally/fixture.json", f => f["image"]!["collect"] = JsonNode.Parse("""
            [ { "service": "the-api", "command": "true", "path": "/evidence/a" }, { "service": "the_api", "command": "true", "path": "/evidence/b" } ]
            """));
        Assert.Contains(repo.Problems("evidence-harbor"), p => p.Field == "image.collect[1].service" && p.Message.Contains("AUSPEX_EVIDENCE_THE_API"));
    }

    [Fact]
    public void Evidence_NeedsServices()
    {
        using var repo = new TestRepo();
        repo.CopyExam("evidence-harbor");
        repo.EditJson("../fixtures/tally/fixture.json", f => f["image"]!.AsObject().Remove("services"));
        Assert.Contains(repo.Problems("evidence-harbor"), p => p.Field == "image.collect" && p.Message.Contains("there is no image.services"));
    }
}
