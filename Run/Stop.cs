namespace Auspex;

/// <summary>`run` or `publish` stopped and asks the author which it is (exit 3). Not a failure: nothing was made or written.</summary>
sealed class AuspexStop(string message) : Exception(message);

/// <summary>
/// The stop (slice 4 of plans/whole-configurations-build.md): `run` and `publish` go no further when a configuration
/// they were asked for has tries that no longer match what the exam is now and none that does. Until then the author
/// has not said what the change was: a new thing, the same thing (`auspex keep`), or a reason to start over
/// (`run --start-over`). Once a try of the thing as it is exists, the earlier ones are history and nothing stops.
/// </summary>
static class Stop
{
    /// <summary>What to say, or null when nothing stops. Keys are the configurations asked for; none means every one the exam carries.</summary>
    public static string? Of(string root, Exam exam, IReadOnlyCollection<string>? keys)
    {
        var bank = Bank.Of(root, exam).Where(a => !a.Lost && (keys is null || keys.Contains(a.Configuration)) && exam.Assistants.Any(v => v.Id == a.Configuration)).ToList();
        var stopped = bank.GroupBy(a => a.Configuration).Where(g => g.All(a => Bank.Stale(exam, a) is not null))
            .SelectMany(g => g.DistinctBy(a => a.Try)).OrderBy(a => exam.Assistants.FindIndex(v => v.Id == a.Configuration)).ToList();
        if (stopped.Count == 0) return null;

        var lines = new List<string> { $"exams/{exam.Id}: {Tries(stopped.Count)} no longer {(stopped.Count == 1 ? "matches" : "match")} what the exam is now.", "" };
        var width = stopped.Max(a => a.Configuration.Length);
        foreach (var why in stopped.GroupBy(a => Bank.Stale(exam, a)!))
        {
            lines.Add($"  {why.Key}");
            foreach (var c in why.GroupBy(a => a.Configuration)) lines.Add($"    {c.Key.PadRight(width)}  {Tries(c.Count())}");
        }
        // What can be kept: a part that moved, for a try that has an attempt of every stage asked now.
        var keepable = new List<string>();
        var short_ = false;
        foreach (var a in stopped.Where(a => a.Met is not null))
        {
            var now = exam.MetOf(a.Configuration);
            foreach (var m in Parts.Moved(a.Met!, now, exam.KeptFor(a.Configuration)))
                if (m.Part == Parts.Stages && now.Stages.Any(s => !a.Met!.Stages.Any(t => t.Id == s.Id))) short_ = true;
                else if (!keepable.Contains(m.Part)) keepable.Add(m.Part);
        }
        lines.AddRange(["", "Which is it?", "  a new thing      give it a new name and leave the old one as it was"]);
        var first = true;
        // A part a starting workspace holds entirely can be found the same by building it (`Build.Measure`).
        if (keepable.Any(p => p is Parts.FixtureSource or Parts.Lays or Parts.FixtureServices))
        {
            lines.Add($"  the same thing   auspex build {exam.Id}     finds out by measurement, where the starting workspace is the same");
            first = false;
        }
        foreach (var part in keepable)
        {
            lines.Add($"  {(first ? "the same thing" : "").PadRight(15)}  auspex keep {exam.Id} --part {part} --reason \"…\"");
            first = false;
        }
        if (short_) lines.Add($"  {(first ? "the same thing" : "").PadRight(15)}  {(keepable.Count > 0 ? "and " : "")}a try with no attempt of a stage cannot be kept: take the stage out, or put it back as it was (id, prompt, answer sheet), and the tries count as they are");
        lines.Add($"  start over       auspex run {exam.Id} --start-over");
        return string.Join("\n", lines);
    }

    static string Tries(int n) => n == 1 ? "1 try" : $"{n} tries";
}
