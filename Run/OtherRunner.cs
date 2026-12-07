namespace Auspex;

/// <summary>A configuration's current tries that nb was run for in another way than the exam names: which, how, and the sentence that travels with every number read from them.</summary>
record OtherRunnerTries(string Configuration, List<int> Tries, string Sentence);

/// <summary>
/// `--runner` is a condition of a run and no part of what a try met (the user, 2026-12-06): a try made with
/// `--runner none`, a host shakedown, matches like one made in the container the exam's runner makes. So that the two
/// are never counted together without a word, such a try is counted and said to be so wherever it is read, as a try
/// made from uncommitted files is.
/// </summary>
static class OtherRunner
{
    /// <summary>
    /// The current tries whose run had another runner in effect than the exam named when they were made, by
    /// configuration, in the exam's order. What the exam named is the try's own record (the `nb.runner` part, the
    /// script by content); what was in effect is the log entry's. Only where the configuration runs nb bare: through
    /// Harbor no runner is in effect.
    /// </summary>
    public static List<OtherRunnerTries> Of(Exam exam, IEnumerable<BankAttempt> current) =>
        current.Select(a => (Attempt: a, How: How(exam, a))).Where(x => x.How is not null).GroupBy(x => x.Attempt.Configuration)
            .OrderBy(g => exam.Assistants.FindIndex(v => v.Id == g.Key)).Select(g =>
            {
                var tries = g.Select(x => x.Attempt.TryNumber).Distinct().Order().ToList();
                var name = exam.Axes.Of(g.Key) is { } c ? c.Name ?? c.Label : g.Key;
                var (one, how) = (tries.Count == 1, string.Join(" or ", g.Select(x => x.How!).Distinct().Order(StringComparer.Ordinal)));
                return new OtherRunnerTries(g.Key, tries,
                    $"{(one ? "Try" : "Tries")} {string.Join(", ", tries)} of {name} {(one ? "was" : "were")} made {how} (`--runner`): {(one ? "it is" : "they are")} counted with the rest.");
            }).ToList();

    /// <summary>How nb was run for this attempt when not as the exam named, or null.</summary>
    static string? How(Exam exam, BankAttempt a)
    {
        if (exam.Assistants.Find(v => v.Id == a.Configuration) is not { IsAgent: false } || a.Met is null) return null;
        var (named, inEffect) = (a.Met.Parts.GetValueOrDefault(Parts.NbRunner), a.Entry.Nb.Runner);
        return (named, inEffect) switch
        {
            (null, null) => null,
            (not null, null) => "with no runner, not in the one the exam names",
            (null, not null) => $"with the runner {inEffect.Script}, where the exam names none",
            // The same script by content, or failing that (the two hashes read the file differently) by where it is.
            _ => inEffect.Hash == named || exam.Def.Nb?.Runner is { } declared && Path.GetFullPath(Path.Combine(Path.GetDirectoryName(exam.Dir)!, inEffect.Script)) == Path.GetFullPath(Path.Combine(exam.Dir, declared))
                ? null : $"with the runner {inEffect.Script}, not the one the exam names",
        };
    }
}
