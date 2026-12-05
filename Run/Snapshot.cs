namespace Auspex;

/// <summary>What a run's snapshot is: the ref it is kept under, the commit, and that commit's tree.</summary>
record SnapshotRef(string Ref, string Commit, string Tree);

/// <summary>
/// The snapshot (slice 1b of project/plans/whole-configurations-build.md): before a run makes anything, in a root that
/// is a git repository, the files of the exam's directory, of each fixture it names and of the runner it names, as they
/// are on disk, written as a commit whose parent is HEAD under refs/auspex/&lt;exam&gt;/&lt;log id&gt;. It is done
/// with an index file of its own, so the branch, the user's index and the working tree are not touched. An ignored file
/// is taken, since a hook can read it; `Tree.Litter` and a fixture's `source.exclude` are not, as `Uncommitted.Files`
/// leaves them. So a try made from uncommitted files can be made again as it was.
/// </summary>
static class Snapshot
{
    /// <summary>
    /// The snapshot, or null with no reason when the root is in no repository; null with a reason when git could not
    /// make one, which the run says and goes on from.
    /// </summary>
    public static (SnapshotRef? Snapshot, string? Why) Take(string root, Exam exam, string logId, string? runner)
    {
        var top = Subprocess.Run("git", ["rev-parse", "--show-toplevel"], root);
        if (top is not { Started: true, ExitCode: 0 }) return (null, null);
        var repo = top.Stdout.Trim();
        string Rel(string path) => Path.GetRelativePath(repo, Path.GetFullPath(path)).Replace('\\', '/');
        bool Inside(string path) => !Rel(path).StartsWith("..", StringComparison.Ordinal) && !Path.IsPathRooted(Rel(path));

        var dirs = new List<(string Dir, IReadOnlySet<string> Excluded)> { (exam.Dir, new HashSet<string> { ".git" }) };
        dirs.AddRange(exam.Fixtures.OrderBy(f => f.Key, StringComparer.Ordinal).Select(f => (f.Value.Dir, (IReadOnlySet<string>)f.Value.Excluded)));
        dirs = dirs.Where(d => Inside(d.Dir)).ToList();
        var files = dirs.SelectMany(d => Tree.Files(d.Dir, d.Excluded).Select(f => Rel(f.Full))).ToList();
        if (runner is not null && File.Exists(runner) && Inside(runner)) files.Add(Rel(runner));

        var index = Path.Combine(Path.GetTempPath(), $"auspex-snapshot-{Guid.NewGuid():N}.index");
        var list = index + ".paths";
        var env = new Dictionary<string, string>
        {
            ["GIT_INDEX_FILE"] = index, ["GIT_LITERAL_PATHSPECS"] = "1",
            ["GIT_AUTHOR_NAME"] = "auspex", ["GIT_AUTHOR_EMAIL"] = "auspex@localhost", ["GIT_COMMITTER_NAME"] = "auspex", ["GIT_COMMITTER_EMAIL"] = "auspex@localhost",
        };
        try
        {
            string? Git(out string stdout, params string[] args)
            {
                var r = Subprocess.Run("git", args, repo, env);
                stdout = r.Stdout.Trim();
                return r is { Started: true, ExitCode: 0 } ? null : $"git {args[0]}: {r.FirstStderrLine}";
            }
            var head = Subprocess.Run("git", ["rev-parse", "--verify", "-q", "HEAD"], repo) is { Started: true, ExitCode: 0 } h ? h.Stdout.Trim() : null;
            File.WriteAllText(list, string.Concat(files.Select(f => f + "\0")));
            var failed = Git(out _, head is null ? ["read-tree", "--empty"] : ["read-tree", head]);
            // What the index holds of these directories goes, so a file deleted on disk is not in the snapshot.
            foreach (var dir in dirs)
                failed ??= Git(out _, "rm", "-r", "--cached", "-q", "--ignore-unmatch", "--", Rel(dir.Dir));
            if (files.Count > 0) failed ??= Git(out _, "add", "-f", $"--pathspec-from-file={list}", "--pathspec-file-nul");
            if (failed is not null) return (null, failed);
            if (Git(out var tree, "write-tree") is { } treeFailed) return (null, treeFailed);
            var reference = $"refs/auspex/{exam.Id}/{logId}";
            if (Git(out var commit, [.. new[] { "commit-tree", tree }, .. head is null ? Array.Empty<string>() : ["-p", head], "-m", $"auspex run {logId}: {exam.Id} as it was on disk"]) is { } commitFailed) return (null, commitFailed);
            if (Git(out _, "update-ref", reference, commit) is { } refFailed) return (null, refFailed);
            return (new SnapshotRef(reference, commit, tree), null);
        }
        finally
        {
            File.Delete(index);
            File.Delete(list);
        }
    }
}
