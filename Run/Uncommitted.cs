namespace Auspex;

/// <summary>A configuration's current tries that were made from uncommitted files: which, the files, and the sentence that travels with every number read from them.</summary>
record UncommittedTries(string Configuration, List<int> Tries, List<string> Files, string Sentence);

/// <summary>
/// Whether what a try meets can be had again: the files of the exam and of its fixtures are committed to git, so the
/// commit the log entry records holds them as they were. `run` refuses when some are not, unless told to go on
/// (`--uncommitted`); the tries are then made, counted, and said to be so wherever they are read, and `publish`
/// leaves them out. The files auspex writes beside an exam itself are in no hash and are not asked for.
/// </summary>
static class Uncommitted
{
    /// <summary>
    /// The files of the exam's directory and of its fixtures' that the repository's HEAD does not hold as they are, by
    /// their path from the root: changed, staged, never added, or ignored. Outside a repository, or in one with no
    /// commit, those directories themselves.
    /// </summary>
    public static List<string> Files(string root, Exam exam)
    {
        root = Path.GetFullPath(root);
        string Rel(string path) => Path.GetRelativePath(root, Path.GetFullPath(path)).Replace('\\', '/');
        var dirs = new List<(string Dir, IReadOnlySet<string> Excluded)> { (exam.Dir, new HashSet<string> { ".git", Layout.PredictionsDir }) };
        dirs.AddRange(exam.Fixtures.OrderBy(f => f.Key, StringComparer.Ordinal).Select(f => (f.Value.Dir, (IReadOnlySet<string>)f.Value.Excluded)));
        var paths = dirs.Select(d => Rel(d.Dir)).ToArray();

        var tracked = Subprocess.Run("git", ["ls-files", "-z", "--", .. paths], root);
        var changed = Subprocess.Run("git", ["diff", "--name-only", "-z", "HEAD", "--", .. paths], root);
        if (!tracked.Started || tracked.ExitCode != 0 || !changed.Started || changed.ExitCode != 0) return [.. paths.Select(p => p + "/")];

        static IEnumerable<string> Names(string output) => output.Split('\0', StringSplitOptions.RemoveEmptyEntries);
        var held = Names(tracked.Stdout).ToHashSet(StringComparer.Ordinal);
        var own = new[] { Layout.CombinationsFile, Layout.RetiredFile }.Select(name => Rel(Path.Combine(exam.Dir, name))).ToHashSet();
        return dirs.SelectMany(d => Tree.Files(d.Dir, d.Excluded).Select(f => Rel(f.Full))).Where(f => !held.Contains(f))
            .Concat(Names(changed.Stdout).Where(f => !f.StartsWith(Rel(Path.Combine(exam.Dir, Layout.PredictionsDir)) + "/", StringComparison.Ordinal)))
            .Where(f => !own.Contains(f)).Distinct().Order(StringComparer.Ordinal).ToList();
    }

    /// <summary>What `run` says when it stops, or null when everything is committed.</summary>
    public static string? Refusal(Exam exam, List<string> files) => files.Count == 0 ? null
        : (files.All(f => f.EndsWith('/'))
            ? $"{exam.Id}: the exam and its fixtures are in no git repository, or in one with no commit yet, so a try made now could not be made again as it was:\n"
            : $"{exam.Id}: {Count(files.Count)} of the exam or its fixtures {(files.Count == 1 ? "is" : "are")} not committed to git, so a try made now could not be made again as it was:\n")
            + string.Concat(Listed(files, 10).Select(f => $"  {f}\n"))
            + "Commit them, or pass --uncommitted: the tries are made and counted, said to be from uncommitted files wherever they are read, and left out by `publish`.";

    /// <summary>The current tries made by a run that went on with uncommitted files, by configuration, in the exam's order.</summary>
    public static List<UncommittedTries> Of(Exam exam, IEnumerable<BankAttempt> current) =>
        current.Where(a => a.Entry.Uncommitted is { Count: > 0 }).GroupBy(a => a.Configuration)
            .OrderBy(g => exam.Assistants.FindIndex(v => v.Id == g.Key)).Select(g =>
            {
                var tries = g.Select(a => a.TryNumber).Distinct().Order().ToList();
                var files = g.SelectMany(a => a.Entry.Uncommitted!).Distinct().Order(StringComparer.Ordinal).ToList();
                var name = exam.Axes.Of(g.Key) is { } c ? c.Name ?? c.Label : g.Key;
                return new UncommittedTries(g.Key, tries, files,
                    $"{(tries.Count == 1 ? "Try" : "Tries")} {string.Join(", ", tries)} of {name} {(tries.Count == 1 ? "was" : "were")} made from uncommitted files ({string.Join(", ", Listed(files, 3))}): "
                    + $"{(tries.Count == 1 ? "it is" : "they are")} counted, and cannot be made again as {(tries.Count == 1 ? "it was" : "they were")}.");
            }).ToList();

    static string Count(int n) => n == 1 ? "1 file" : $"{n} files";

    static IEnumerable<string> Listed(List<string> files, int most) =>
        files.Count <= most ? files : files.Take(most).Append($"and {files.Count - most} more");
}
