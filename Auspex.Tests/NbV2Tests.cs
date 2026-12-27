using System.Text.Json.Nodes;
using Atif.Net;
using Auspex;

namespace Auspex.Tests;

/// <summary>
/// nb's trajectory written as ATIF v2 reads as its v1.7 file does. fixtures/nb-v2 holds one mock run both ways: what
/// nb 0.9.0 wrote, and the same run with nb's approval in v2's own field and what v2 has no field for under nb's
/// namespace (keaton, project/learnings/nb-v2-mapping.md).
/// </summary>
public class NbV2Tests
{
    static readonly string Dir = Path.Combine(AppContext.BaseDirectory, "fixtures", "nb-v2");

    static AtifTrajectoriesDocument Load(string name) => AtifTrajectoriesDocument.Load(Path.Combine(Dir, name));

    [Fact]
    public void TheRun_IsCountedTheSame_FromEitherFile()
    {
        var (v1, v1Unmapped) = Ingest.Count(Load("mock.trajectory.json"), Assistant.Nb, "ok");
        var (v2, v2Unmapped) = Ingest.Count(Load("mock.atif.jsonl"), Assistant.Nb, "ok");

        Assert.Null(v1Unmapped);
        Assert.Null(v2Unmapped);
        Assert.Equal((5, 2, 1), (v2!.Turns, v2.ToolCalls, v2.Denied));
        Assert.Equal((v1!.Turns, v1.ToolCalls, v1.Denied, v1.InputTokens, v1.OutputTokens, v1.CostUsd), (v2.Turns, v2.ToolCalls, v2.Denied, v2.InputTokens, v2.OutputTokens, v2.CostUsd));
        Assert.Equal(v1.Kinds, v2.Kinds);
    }

    [Fact]
    public void TheRun_ReadsTheSame_FromEitherFile()
    {
        var v1 = Transcript.FromAtif(Load("mock.trajectory.json").Trajectories[0], null);
        var v2 = Transcript.FromAtif(Load("mock.atif.jsonl").Trajectories[0], null);

        Assert.Equal(["allow", "deny"], v2.ToolCalls.Select(c => c.Approved));
        Assert.Equal(["pre-approved", "no-match"], v2.ToolCalls.Select(c => c.Rung));
        Assert.Equal(v1.ToolCalls.Select(c => (c.Name, c.Approved, c.ApprovalReason, c.Step, c.Arguments?.ToJsonString())),
            v2.ToolCalls.Select(c => (c.Name, c.Approved, c.ApprovalReason, c.Step, c.Arguments?.ToJsonString())));
        Assert.Equal(v1.ToolResults.Select(r => (r.Output, r.IsError, r.Step)), v2.ToolResults.Select(r => (r.Output, r.IsError, r.Step)));
        // A call and its result share an id in each file, though v2 scopes an id the provider repeated to its step.
        Assert.Equal(v2.ToolCalls.Select(c => c.Id), v2.ToolResults.Select(r => r.Id));
        Assert.Equal(v2.ToolCalls.Count, v2.ToolCalls.Select(c => c.Id).Distinct().Count());
        Assert.Equal(v1.UserTurns, v2.UserTurns);
        Assert.Equal((v1.Answer, v1.AnswerStep, v1.AnswerJson?.ToJsonString()), (v2.Answer, v2.AnswerStep, v2.AnswerJson?.ToJsonString()));
        Assert.NotNull(v2.Trailer);
        Assert.Equal(v1.Trailer, v2.Trailer);
        Assert.Equal(1, v2.Trailer!.Denied);
    }

    [Fact]
    public void WhatNbKeepsUnderItsNamespace_IsRead_AsAV1FilesExtraIs()
    {
        var step = new Step
        {
            StepId = 2, Source = "user", Content = [ContentPart.OfText("Use the staging key.")],
            Extensions = new() { [CarriedBeside.Nb] = new JsonObject { ["source"] = "oracle", ["keys"] = new JsonArray("staging") } },
        };
        var action = new AtifAction
        {
            ActionId = "c1", Type = "tool", Name = "bash", Arguments = new() { ["command"] = "ls" }, Errored = true,
            Approval = new() { Decision = "timeout", Authority = "user" },
            Output = [ContentPart.OfText("x")],
            Extensions = new() { [CarriedBeside.Nb] = new JsonObject { ["result"] = new JsonObject { ["exit_code"] = 2 } } },
        };
        var trajectory = new TrajectoryWithSteps
        {
            TrajectoryId = "t", Trajectory = new() { Agent = new() { Name = "claude-code" } },
            Steps = [new() { StepId = 1, Source = "user", Content = [ContentPart.OfText("go")] }, step, new() { StepId = 3, Source = "agent", Actions = [action] }],
        };

        var read = Transcript.FromAtif(trajectory, null);

        Assert.Equal(new UserTurn("Use the staging key.", "oracle", ["staging"]), read.UserTurns[1]);
        Assert.True(read.ToolCalls.Single().Denied);
        Assert.Equal(2, read.ToolResults.Single().Result!["exit_code"]!.GetValue<int>());
        Assert.True(read.ToolResults.Single().IsError);
        Assert.Contains("no-match", string.Join(" ", Analysis.StepTexts(Load("mock.atif.jsonl").Trajectories[0].Steps[4])));
    }
}
