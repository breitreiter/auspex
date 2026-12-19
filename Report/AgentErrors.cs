namespace Auspex;

/// <summary>
/// A configuration's current tries in which a vendor's agent exited on an error of its own (exit reason agent_error),
/// which can be its model's endpoint failing in the middle of the work. Such a try is graded and counted like any
/// other; it is said where the tries are read, so a reader opens them before reading a difference (the user, 2026-12-10).
/// </summary>
record AgentErrorTries(string Configuration, int Tries, List<string> Ids)
{
    public const string ExitReason = "agent_error";

    /// <summary>Why it is said, the same for every configuration: what merging several says once.</summary>
    public const string Why = "That can be its model's endpoint failing in the middle of the work, which is not the agent's doing; the tries are graded and counted like any other, so open them before reading a difference.";

    public string Sentence =>
        $"{Scenarios.Said(Configuration)}: in {Tries} {(Tries == 1 ? "try" : "tries")} the agent exited on an error of its own ({string.Join(", ", Ids)}). " + Why;

    public static List<AgentErrorTries> Of(IEnumerable<ResultRow> rows, IEnumerable<BankAttempt> current)
    {
        var ids = current.GroupBy(a => (a.Configuration, a.TryNumber)).ToDictionary(g => g.Key, g => g.First().Try);
        return rows.Where(r => r.ExitReason == ExitReason && ids.ContainsKey((r.Configuration, r.TryNumber))).GroupBy(r => r.Configuration)
            .Select(g => g.Select(r => ids[(r.Configuration, r.TryNumber)]).Distinct().Order(StringComparer.Ordinal).ToList() is var tries
                ? new AgentErrorTries(g.Key, tries.Count, tries) : null!).ToList();
    }
}
