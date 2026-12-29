using System.Text.Json.Nodes;
using Atif.Net;

namespace Auspex;

/// <summary>
/// What a trajectory holds beside ATIF's own fields, wherever its file put it. A v1 file keeps it in an `extra`, which
/// Atif.Net's upgrade carries (V1Extra, V1CallExtra, V1ResultExtra); nb writing v2 keeps what v2 has no field for
/// under its own namespace, and its approval in v2's own field.
/// </summary>
static class CarriedBeside
{
    /// <summary>nb's extension namespace in ATIF v2 (the user, 2026-12-26).</summary>
    public const string Nb = "org.dreamlands.nb";

    /// <summary>What was kept beside a trajectory: nb's trailer, as `result`.</summary>
    public static JsonObject? Carried(this Trajectory trajectory) => trajectory.Extensions?[Nb] as JsonObject ?? trajectory.V1Extra();

    /// <summary>What was kept beside a step: who wrote a user turn the program did not, the parsed answer.</summary>
    public static JsonObject? Carried(this Step step) => step.Extensions?[Nb] as JsonObject ?? step.V1Extra();

    /// <summary>
    /// How a call was decided, in nb's words ("allow", "deny"), and why. v2's approval when the file has one: a call
    /// that was rejected, or that nobody answered in time, was denied.
    /// </summary>
    public static (string? Approved, string? Reason) Decided(this AtifAction action)
    {
        if (action.Approval is { Decision: { } decision } approval) return (decision == "approved" ? "allow" : "deny", approval.Reason);
        var kept = action.V1CallExtra();
        return (Str(kept, "approved"), Str(kept, "approval_reason"));
    }

    /// <summary>
    /// Whether the agent recorded the call as one to an MCP server's tool: v2's canonical action, or what nb keeps
    /// beside a v1 call (issue 30). nb names such a tool server_tool, which says nothing of where it came from.
    /// </summary>
    public static bool ToMcp(this AtifAction action) => action.Canonical?.Mcp is not null || action.V1CallExtra()?["mcp"] is JsonObject;

    /// <summary>A result's structured form, which nb keeps beside the text the model saw.</summary>
    public static JsonObject? Structured(this AtifAction action) =>
        (action.Extensions?[Nb]?["result"] ?? action.V1ResultExtra()?["result"]) as JsonObject;

    static string? Str(JsonObject? o, string key) => o?[key] is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;
}
