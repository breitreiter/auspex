namespace Auspex;

/// <summary>
/// A correctness check that errored in current tries and decided nothing there: a script that crashed or exited with
/// something other than 0, 1 or 2, a built-in that could not read what it needs, through Harbor a verifier that died and
/// left no verdict. That is the check's or the environment's failure, never the agent's (the user, 2026-12-10), so the
/// stage is undecided and its try is left out of every number, and it is said wherever the tries are read, so that
/// nobody makes more tries that will meet the same thing.
/// </summary>
record ErroredCheck(string Check, int Tries, List<string> Configurations, string? Reason, string Try, bool ThroughHarbor)
{
    public string Sentence =>
        $"`{Check}` errored in {Tries} {(Tries == 1 ? "try" : "tries")} of {string.Join(", ", Configurations.Select(Scenarios.Said))} and decided nothing there, so {(Tries == 1 ? "that try is" : "those tries are")} in no number"
        + (string.IsNullOrWhiteSpace(Reason) ? "" : $": \"{Reason!.Trim()}\"")
        + $" (first in {Try}). A check that errors is the check's or the environment's failure, not the agent's, and a new try is likely to meet the same: fix it before making more, then "
        + (ThroughHarbor ? "make those tries again, since through Harbor a script check runs when the try is made." : "run `grade` again.");
}

static class Errored
{
    /// <summary>The correctness checks that errored and left a stage undecided, over the attempts given, each with the tries it took out.</summary>
    public static List<ErroredCheck> Of(string root, Exam exam, IEnumerable<BankAttempt> attempts)
    {
        var found = new List<(string Check, BankAttempt Attempt, string? Reason)>();
        foreach (var a in attempts.Where(a => a.Status == AttemptStatus.Completed))
        {
            if (exam.Stages.FirstOrDefault(s => s.Id == a.Stage) is not { } stage || Standard.Read(exam, stage, a.Dir(root)) is not { } checks) continue;
            var correctness = Standard.PassIn(exam, stage, a.Configuration);
            if (Grade.Pass(checks, correctness) is not null) continue;
            found.AddRange(Grade.Errored(checks, correctness).Select(e => (e.Check, a, e.Reason)));
        }
        return found.GroupBy(f => f.Check).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g =>
        {
            var first = g.OrderBy(f => f.Attempt.Try, StringComparer.Ordinal).First();
            return new ErroredCheck(g.Key, g.Select(f => f.Attempt.Try).Distinct().Count(), g.Select(f => f.Attempt.Configuration).Distinct().ToList(), first.Reason, first.Attempt.Try,
                g.Any(f => exam.Assistants.FirstOrDefault(v => v.Id == f.Attempt.Configuration) is { IsAgent: true } && exam.ChecksFor(exam.StageOf(f.Attempt.Stage)).GetValueOrDefault(g.Key) is { } check && Checks.NeedsWorld(check.Spec)));
        }).ToList();
    }
}
