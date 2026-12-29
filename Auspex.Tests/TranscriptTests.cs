using System.Text.Json.Nodes;
using Atif.Net;
using Auspex;

namespace Auspex.Tests;

/// <summary>Step 4: fixtures captured from Mock runs (Auspex.Tests/fixtures), one per window shape.</summary>
public class TranscriptTests
{
    static Transcript Fixture(string name, string? diff = null) =>
        Transcript.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", name + ".jsonl")), diff);

    [Fact]
    public void Plain_AnswerAndTrailer()
    {
        var t = Fixture("plain");
        Assert.Equal("The answer is forty-two.", t.Answer);
        Assert.Null(t.AnswerJson);
        Assert.Empty(t.ToolCalls);
        var trailer = t.Trailer!;
        Assert.Equal("ok", trailer.ExitReason);
        Assert.Equal(15, trailer.Total);
        Assert.False(trailer.Estimated);
        Assert.Equal(0, trailer.ToolCalls);
        Assert.Equal(0, trailer.Denied);
        Assert.Equal("Mock", trailer.Provider);
    }

    [Fact]
    public void ToolAllowed_CallAndResultWindows()
    {
        var t = Fixture("tool-allowed");
        var call = Assert.Single(t.ToolCalls);
        Assert.Equal("bash", call.Name);
        Assert.Equal("echo hi", call.Arguments!["command"]!.GetValue<string>());
        Assert.Equal("allow", call.Approved);
        Assert.Equal("safe", call.Rung);
        Assert.False(call.Denied);
        var result = Assert.Single(t.ToolResults);
        Assert.Equal(call.Id, result.Id);
        Assert.False(result.IsError);
        Assert.Equal(1, t.Trailer!.ToolCalls);
    }

    [Fact]
    public void ToolDenied_ApprovalFieldsAndTrailerCount()
    {
        var t = Fixture("tool-denied");
        var call = Assert.Single(t.ToolCalls);
        Assert.True(call.Denied);
        Assert.Equal("default-deny", call.Rung);
        Assert.True(Assert.Single(t.ToolResults).IsError);
        Assert.Equal(1, t.Trailer!.Denied);
        Assert.Equal("ok", t.Trailer.ExitReason);
    }

    [Fact]
    public void ToolError_NonZeroExitCodeInOutputIsAnError()
    {
        var t = Fixture("tool-error");
        Assert.False(Assert.Single(t.ToolCalls).Denied);
        Assert.True(Assert.Single(t.ToolResults).IsError);
    }

    [Fact]
    public void LoopNudged_UserTurnAndBudgetExit()
    {
        var t = Fixture("loop-nudged");
        Assert.True(t.LoopNudged);
        Assert.Contains(t.UserTurns, u => u.IsLoopNudge);
        Assert.Null(t.UserTurns.First().Source);
        Assert.Equal(3, t.ToolCalls.Count);
        Assert.Equal("max_tool_calls", t.Trailer!.ExitReason);
        Assert.StartsWith("I've reached the maximum", t.Answer);
    }

    [Fact]
    public void ProviderError_TrailerWithoutAnswer()
    {
        var t = Fixture("provider-error");
        Assert.Null(t.Answer);
        Assert.Equal("provider_error", t.Trailer!.ExitReason);
        Assert.Null(t.Trailer.Total);
    }

    [Fact]
    public void Estimated_UsageIsFlagged()
    {
        var t = Fixture("estimated");
        Assert.True(t.Trailer!.Estimated);
        Assert.Equal(2262, t.Trailer.Total);
    }

    [Fact]
    public void AnswerJson_IsTheLastFenceInTheAnswer()
    {
        var t = Fixture("answer-json");
        Assert.NotNull(t.AnswerJson);
        Assert.Equal("done", t.AnswerJson!["status"]!.GetValue<string>());
        Assert.Equal(2, t.AnswerJson["files"]!.GetValue<int>());
        Assert.Null(Transcript.LastJsonFence("```json\n{not json\n```"));
        Assert.Equal(2, Transcript.LastJsonFence("```json\n{\"a\":1}\n```\ntext\n```json\n{\"a\":2}\n```")!["a"]!.GetValue<int>());
    }

    [Fact]
    public void NoTrailer_WhenTheRunWasKilled()
    {
        var lines = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "fixtures", "tool-allowed.jsonl"));
        var t = Transcript.Parse(string.Join("\n", lines[..^1]) + "\n{\"type\":\"result\",\"tu");
        Assert.Null(t.Trailer);
        Assert.Single(t.ToolCalls);
    }

    [Fact]
    public void Diff_TouchedPaths()
    {
        const string diff = "diff --git a/src/fetch.cs b/src/fetch.cs\n--- a/src/fetch.cs\n+++ b/src/fetch.cs\n@@ -1 +1 @@\n-a\n+b\ndiff --git a/new.txt b/new.txt\nnew file mode 100644\n--- /dev/null\n+++ b/new.txt\n@@ -0,0 +1 @@\n+x\n";
        Assert.Equal(["src/fetch.cs", "new.txt"], Fixture("plain", diff).TouchedPaths());
        Assert.Empty(Fixture("plain").TouchedPaths());
    }
}

/// <summary>An agent attempt's ATIF trajectory, captured from Claude Code 2.1.301 on Haiku through Harbor 0.24.0 (fix-null-deref, 2026-10-16).</summary>
public class AtifTranscriptTests
{
    static readonly System.Text.Json.Nodes.JsonObject Captured =
        System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", "atif-claude-code.json")))!.AsObject();

    [Fact]
    public void Windows_AreTheMainConversation()
    {
        var t = AtifJson.Transcript(Captured, null);
        Assert.StartsWith("Fixed. `Parse_LineWithoutMemo_HasNullMemo` now passes", t.Answer);
        Assert.Equal(["Bash", "Bash", "Read", "Edit", "Bash"], t.ToolCalls.Select(c => c.Name));
        Assert.Equal("/app/Ledger/Statement.cs", t.ToolCalls[2].Arguments!["file_path"]!.GetValue<string>());
        Assert.Equal(t.ToolCalls.Select(c => c.Id), t.ToolResults.Select(r => r.Id));
        Assert.All(t.ToolResults, r => Assert.False(r.IsError));
        Assert.Contains("Passed!", t.ToolResults[^1].Output);
        var user = Assert.Single(t.UserTurns);
        Assert.StartsWith("`dotnet test Ledger.Tests` has one failing test", user.Text);
        Assert.False(t.LoopNudged);
        Assert.Null(t.Trailer);
    }

    [Fact]
    public void Trailer_IsTheCountedCore_NeverTheAgentsOwnCount()
    {
        var (core, unmapped) = AtifJson.Count(Captured, "claude-code", "ok");
        Assert.Null(unmapped);
        var t = AtifJson.Transcript(Captured, core! with { DurationMs = 41_000 });
        var trailer = t.Trailer!;
        Assert.Equal("ok", trailer.ExitReason);
        Assert.Equal(4, trailer.Turns);
        Assert.Equal(5, trailer.ToolCalls);
        Assert.Equal(100_250 + 1_268, trailer.Total);
        Assert.Equal(41_000, trailer.DurationMs);
        Assert.Equal("claude-code", trailer.Harness);
        Assert.Equal(new Dictionary<string, int> { ["shell"] = 3, ["read"] = 1, ["edit"] = 1 }, core.Kinds);
    }

    [Fact]
    public void AToolResult_TheAgentMarkedAnError_IsAToolError()
    {
        var copy = Captured.DeepClone().AsObject();
        copy["steps"]![1]!["observation"]!["results"]![0]!["extra"]!["tool_result_metadata"]!["raw_tool_result"]!["is_error"] = true;
        var t = AtifJson.Transcript(copy, null);
        Assert.True(t.ToolResults[0].IsError);
        Assert.Equal(1, t.ToolResults.Count(r => r.IsError));
    }

    /// <summary>Qwen Code 0.25's wrapper for a tool it loads on demand, as issue #10 quoted it, beside a tool search and a direct call.</summary>
    static JsonObject QwenWrapped(JsonNode innerArguments) => new()
    {
        ["schema_version"] = "ATIF-v1.7",
            ["agent"] = new JsonObject { ["name"] = "qwen-code", ["version"] = "0" },
        ["steps"] = new JsonArray(new JsonObject
        {
            ["step_id"] = 1, ["source"] = "agent", ["message"] = "",
            ["tool_calls"] = new JsonArray(
                new JsonObject { ["tool_call_id"] = "a", ["function_name"] = "tool_search", ["arguments"] = new JsonObject { ["query"] = "fetch" } },
                new JsonObject { ["tool_call_id"] = "b", ["function_name"] = "tool_call", ["arguments"] = new JsonObject { ["name"] = "web_fetch", ["arguments"] = innerArguments } },
                new JsonObject { ["tool_call_id"] = "c", ["function_name"] = "read_file", ["arguments"] = new JsonObject { ["absolute_path"] = "/app/a" } }),
        }),
    };

    // Codex 0.163 in code mode: every call is `exec`, and the tools are in the script. A practice try was lost to it as adapter_unmapped (#28).
    // A result that answers no call is a result, though it holds nothing or names a call that is not there.
    [Theory]
    [InlineData("{}", "")]
    [InlineData("{\"source_call_id\":\"gone\"}", "gone")]
    [InlineData("{\"content\":\"\"}", "")]
    public void AResultNobodyAskedFor_IsOneResult_AndNoCall(string result, string id)
    {
        var trajectory = JsonNode.Parse("""
            {"schema_version":"ATIF-v1.7","session_id":"s","agent":{"name":"a","version":"1"},"steps":[
            {"step_id":1,"source":"user","message":"go"},
            {"step_id":2,"source":"agent","message":"","observation":{"results":[]}}]}
            """)!.AsObject();
        trajectory["steps"]![1]!["observation"]!["results"]!.AsArray().Add(JsonNode.Parse(result));

        var t = AtifJson.Transcript(trajectory, null);
        Assert.Empty(t.ToolCalls);
        Assert.Equal(id, Assert.Single(t.ToolResults).Id);
    }

    [Fact]
    public void CodexsExecScript_IsEachToolItCalls_AndAScriptOfNoneIsItself()
    {
        static JsonObject Exec(string id, string script) => new() { ["tool_call_id"] = id, ["function_name"] = "exec", ["arguments"] = new JsonObject { ["input"] = script } };
        var trajectory = new JsonObject
        {
            ["schema_version"] = "ATIF-v1.7",
            ["agent"] = new JsonObject { ["name"] = "codex", ["version"] = "0" },
            ["steps"] = new JsonArray(new JsonObject
            {
                ["step_id"] = 1, ["source"] = "agent", ["message"] = "",
                ["tool_calls"] = new JsonArray(
                    Exec("a", "const r = await tools.exec_command({\"cmd\":\"sleep 5 && ls\",\"workdir\":\"/app\",\"yield_time_ms\":10000});\ntext(r.output);\n"),
                    Exec("b", "const patch = \"*** Begin Patch\\n*** Add File: a.txt\\n+say \\\"hi\\\"\\n*** End Patch\\n\";\nconst r = await tools.apply_patch(patch);\ntext(r);\n"),
                    Exec("c", "const a = await tools.exec_command({\"cmd\":\"grep -n \\\"x\\\" a.txt\"});\nconst patch = \"*** Begin Patch\\n*** End Patch\\n\";\nawait tools.apply_patch(patch);\nconst b = await tools.exec_command({\"cmd\":\"pwd\"});\ntext(a.output + b.output);\n"),
                    Exec("d", "text(String(1 + 1));\n")),
                ["observation"] = new JsonObject { ["results"] = new JsonArray(
                    new JsonObject { ["source_call_id"] = "c", ["content"] = "Script completed\nWall time 0.1 seconds\nOutput:\n\n1:x\n/app" },
                    new JsonObject { ["source_call_id"] = "b", ["content"] = "Script failed\nWall time 0.0 seconds\nOutput:\n\nScript error:\napply_patch verification failed" }) },
            }),
        };
        var (core, unmapped) = AtifJson.Count(trajectory, "codex", "ok");
        Assert.Null(unmapped);
        Assert.Equal(6, core!.ToolCalls);
        Assert.Equal(new Dictionary<string, int> { ["shell"] = 3, ["edit"] = 2, ["meta"] = 1 }, core.Kinds);

        var calls = AtifJson.Transcript(trajectory, null).ToolCalls;
        Assert.Equal(["exec_command", "apply_patch", "exec_command", "apply_patch", "exec_command", "exec"], calls.Select(c => c.Name));
        Assert.Equal("sleep 5 && ls", calls[0].Arguments!["cmd"]!.GetValue<string>());
        Assert.Equal("*** Begin Patch\n*** Add File: a.txt\n+say \"hi\"\n*** End Patch\n", calls[1].Arguments!["input"]!.GetValue<string>());
        // The inner arguments are read back as typed, so a pattern written for the shell matches them.
        Assert.Equal("grep -n \"x\" a.txt", calls[2].Arguments!["cmd"]!.GetValue<string>());
        Assert.Equal("*** Begin Patch\n*** End Patch\n", calls[3].Arguments!["input"]!.GetValue<string>());
        Assert.Equal("pwd", calls[4].Arguments!["cmd"]!.GetValue<string>());
        // One script, one id: its result is each of its tools'.
        Assert.Equal(["c", "c", "c"], calls.Skip(2).Take(3).Select(c => c.Id));
        // Code mode's header is taken off a result; a failed script is an error, which Codex marks nowhere else.
        var results = AtifJson.Transcript(trajectory, null).ToolResults;
        // Results come in the order of their calls, not the order the observation listed them: in ATIF v2 a result is part of its call's action.
        Assert.Equal(["b", "c"], results.Select(r => r.Id));
        Assert.Equal(("Script error:\napply_patch verification failed", true), (results[0].Output, results[0].IsError));
        Assert.Equal(("1:x\n/app", false), (results[1].Output, results[1].IsError));
        // `read` and a record script say the script's one result once, under the last tool it called.
        var read = AtifJson.Steps(trajectory, AtifJson.Transcript(trajectory, null)).Single().Calls;
        Assert.Equal([null, "Script error:\napply_patch verification failed", null, null, "1:x\n/app", null], read.Select(c => c.Result));
        // The trajectory keeps what the agent wrote.
        Assert.Equal("exec", trajectory["steps"]![0]!["tool_calls"]![0]!["function_name"]!.GetValue<string>());
    }

    // A tool an MCP server brought is in no agent's table: the Configuration decides which servers there are.
    [Theory]
    [InlineData("claude-code")]
    [InlineData("qwen-code")]
    public void AToolAnMcpServerBrought_IsKindMcp_WhicheverAgentCalledIt(string agent)
    {
        var trajectory = new JsonObject
        {
            ["schema_version"] = "ATIF-v1.7",
            ["agent"] = new JsonObject { ["name"] = "an-agent", ["version"] = "0" },
            ["steps"] = new JsonArray(new JsonObject
            {
                ["step_id"] = 1, ["source"] = "agent", ["message"] = "",
                ["tool_calls"] = new JsonArray(
                    new JsonObject { ["tool_call_id"] = "a", ["function_name"] = "mcp__camunda__getClusterStatus", ["arguments"] = new JsonObject() },
                    new JsonObject { ["tool_call_id"] = "b", ["function_name"] = "mcp__camunda-docs__search", ["arguments"] = new JsonObject { ["query"] = "user task" } }),
            }),
        };
        var (core, unmapped) = AtifJson.Count(trajectory, agent, "ok");
        Assert.Null(unmapped);
        Assert.Equal(new Dictionary<string, int> { ["mcp"] = 2 }, core!.Kinds);
    }

    // nb names an MCP server's tool server_tool, which says nothing of where it came from, and records the server beside
    // the call (issue 30): in its v1 trajectory (through Harbor), its v2 one (bare) and its JSONL. The lines are nb's.
    [Fact]
    public void NbsMcpCall_IsKindMcp_ByWhatNbRecorded_InEachFormItWrites()
    {
        const string v1 = """
            {"schema_version":"ATIF-v1.7","session_id":"s","agent":{"name":"nb","version":"0.10.0","model_name":"m"},"steps":[{"step_id":1,"source":"agent","message":"","tool_calls":[
              {"tool_call_id":"a","function_name":"my_notes_find_all","arguments":{},"extra":{"approved":"allow","approval_reason":"pre-approved","mcp":{"server":"my_notes","tool":"find_all"}}},
              {"tool_call_id":"b","function_name":"read_file","arguments":{},"extra":{"mcp":{"server":"read","tool":"file"}}},
              {"tool_call_id":"c","function_name":"ask_user","arguments":{},"extra":{"mcp":{"server":"ask","tool":"user"}}},
              {"tool_call_id":"d","function_name":"nb_list_resources","arguments":{}},
              {"tool_call_id":"e","function_name":"bash","arguments":{}}]}]}
            """;
        const string v2 = """
            {"type":"meta","meta":{"schema_version":"ATIF-v2.0","document_type":"trajectories"}}
            {"type":"session","session_id":"s","session":{}}
            {"type":"trajectory","session_id":"s","trajectory_id":"s","trajectory":{"status":"completed","agent":{"name":"nb","version":"0.10.0"}}}
            {"type":"step","trajectory_id":"s","step":{"step_id":1,"source":"agent","content":[{"type":"action","action_id":"a"}],"actions":[{"action_id":"a","type":"tool","name":"my_notes_find_all","arguments":{},"canonical":{"type":"mcp_tool","mcp":{"server_name":"my_notes","tool_name":"find_all"}}}]}}
            """;
        var ask = new FixtureAsk("ask", "user").Names();

        var document = AtifJson.Document(JsonNode.Parse(v1)!.AsObject());
        var (core, unmapped) = Ingest.Count(document, Assistant.Nb, "ok", ask);
        Assert.Null(unmapped);
        Assert.Equal(new Dictionary<string, int> { ["mcp"] = 3, ["ask"] = 1, ["shell"] = 1 }, core!.Kinds);
        var read = Transcript.FromAtif(document.Trajectories[0], core);
        Assert.Equal(["mcp", "mcp", "mcp", "mcp", "shell"], read.ToolCalls.Select(read.KindOf));   // no manifest here, so no declared ask
        Assert.Equal(["mcp", "mcp", "mcp", "mcp", "shell"], Reading.StepsOf(document.Trajectories[0], read).Single().Calls.Select(c => c.Kind));

        var bare = AtifTrajectoriesDocument.Load(new MemoryStream(System.Text.Encoding.UTF8.GetBytes(v2)));
        Assert.Equal(new Dictionary<string, int> { ["mcp"] = 1 }, Ingest.Count(bare, Assistant.Nb, "ok").Core!.Kinds);

        var jsonl = Transcript.Parse("""{"type":"tool_call","turn":1,"id":"a","name":"my_notes_find_all","arguments":{},"mcp":{"server":"my_notes","tool":"find_all"}}""");
        Assert.Equal("mcp", jsonl.KindOf(jsonl.ToolCalls.Single()));
    }

    /// <summary>A name nothing vouches for is still a format change to look at, as nb before issue 30 leaves an MCP call.</summary>
    [Fact]
    public void NbsUnknownTool_WithNoRecordOfAServer_StillHasNoKind()
    {
        var (_, unmapped) = AtifJson.Count(JsonNode.Parse("""{"schema_version":"ATIF-v1.7","agent":{"name":"nb","version":"0"},"steps":[{"step_id":1,"source":"agent","message":"","tool_calls":[{"tool_call_id":"a","function_name":"my_notes_find_all","arguments":{}}]}]}""")!.AsObject(), Assistant.Nb, "ok");
        Assert.Equal("tool 'my_notes_find_all' has no kind for nb", unmapped);
    }

    [Fact]
    public void QwenCodesMcpCall_ThroughItsWrapper_IsKindMcp_AndItsTaskStopIsShell()
    {
        var trajectory = new JsonObject
        {
            ["schema_version"] = "ATIF-v1.7",
            ["agent"] = new JsonObject { ["name"] = "an-agent", ["version"] = "0" },
            ["steps"] = new JsonArray(new JsonObject
            {
                ["step_id"] = 1, ["source"] = "agent", ["message"] = "",
                ["tool_calls"] = new JsonArray(
                    new JsonObject { ["tool_call_id"] = "a", ["function_name"] = "tool_call", ["arguments"] = new JsonObject { ["name"] = "mcp__camunda__getClusterStatus", ["arguments"] = new JsonObject() } },
                    new JsonObject { ["tool_call_id"] = "b", ["function_name"] = "task_stop", ["arguments"] = new JsonObject { ["task_id"] = "t1" } }),
            }),
        };
        var (core, unmapped) = AtifJson.Count(trajectory, "qwen-code", "ok");
        Assert.Null(unmapped);
        Assert.Equal(new Dictionary<string, int> { ["mcp"] = 1, ["shell"] = 1 }, core!.Kinds);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void QwenCodesToolCallWrapper_IsTheToolInside(bool argumentsAsString)
    {
        var inner = new JsonObject { ["url"] = "http://host.containers.internal:4194/data.json", ["prompt"] = "version" };
        var trajectory = QwenWrapped(argumentsAsString ? JsonValue.Create(inner.ToJsonString()) : inner);
        var (core, unmapped) = AtifJson.Count(trajectory, "qwen-code", "ok");
        Assert.Null(unmapped);
        Assert.Equal(new Dictionary<string, int> { ["meta"] = 1, ["web"] = 1, ["read"] = 1 }, core!.Kinds);
        var t = AtifJson.Transcript(trajectory, core);
        Assert.Equal(["tool_search", "web_fetch", "read_file"], t.ToolCalls.Select(c => c.Name));
        Assert.Equal("http://host.containers.internal:4194/data.json", t.ToolCalls[1].Arguments!["url"]!.GetValue<string>());
        Assert.Equal("tool_call", trajectory["steps"]![0]!["tool_calls"]![1]!["function_name"]!.GetValue<string>());
    }

    [Fact]
    public void QwenCodesToolCallWrapper_AroundAnUnknownTool_IsUnmapped()
    {
        var trajectory = QwenWrapped(new JsonObject());
        trajectory["steps"]![0]!["tool_calls"]![1]!["arguments"]!["name"] = "figma_get";
        Assert.Equal("tool 'figma_get' has no kind for qwen-code", AtifJson.Count(trajectory, "qwen-code", "ok").Unmapped);
    }
}
