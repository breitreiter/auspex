using Auspex;

namespace Auspex.Tests;

/// <summary>
/// The snapshot (slice 1b of project/plans/whole-configurations-build.md): before a run makes anything, the exam, its
/// fixtures and its runner as they are on disk, committed under refs/auspex/&lt;exam&gt;/&lt;log id&gt; with an index of
/// its own, so the branch, the user's index and the working tree are as they were.
/// </summary>
public class SnapshotTests
{
    static TestRepo Committed()
    {
        var repo = new TestRepo();
        repo.CopyExam("smoke");
        repo.OneConfiguration();
        repo.Commit();
        return repo;
    }

    static string Git(TestRepo repo, params string[] args)
    {
        var r = Subprocess.Run("git", args, repo.Root);
        return r.ExitCode == 0 ? r.Stdout.Trim() : throw new InvalidOperationException(r.Stderr);
    }

    static bool InSnapshot(TestRepo repo, string reference, string path) =>
        Subprocess.Run("git", ["cat-file", "-e", $"{reference}:{path}"], repo.Root).ExitCode == 0;

    [Fact]
    public void ARun_CommitsWhatIsOnDisk_UnderItsOwnRef_AndTouchesNothingOfTheUsers()
    {
        using var repo = Committed();
        var note = Path.Combine(repo.Root, "fixtures", "note", "repo", "note.txt");
        File.AppendAllText(note, "edited, not staged\n");
        var staged = repo.Write("smoke/staged.txt", "staged by the user\n");
        Git(repo, "add", "exams/smoke/staged.txt");
        File.WriteAllText(Path.Combine(repo.Root, ".gitignore"), "ignored.txt\n__pycache__/\nbank/\nlog/\nexams-seen/\n.auspex/\n");
        repo.Write("smoke/hooks/ignored.txt", "a hook could read this\n");
        repo.Write("smoke/hooks/__pycache__/x.pyc", "litter\n");
        File.Delete(Path.Combine(repo.Root, "exams", "smoke", "README.md"));
        var (head, index, unstaged) = (Git(repo, "rev-parse", "HEAD"), Git(repo, "diff", "--cached", "--name-only"), Git(repo, "diff", "--name-only"));

        var (id, log) = repo.Run("smoke", uncommitted: Uncommitted.Files(repo.Root, repo.LoadExam("smoke")));
        var entry = Runner.LoadEntry(repo.Root, id!);
        var snapshot = entry.Snapshot!;
        Assert.Equal($"refs/auspex/smoke/{id}", snapshot.Ref);
        Assert.Equal(snapshot.Commit, Git(repo, "rev-parse", snapshot.Ref));
        Assert.Equal(head, Git(repo, "rev-parse", $"{snapshot.Ref}^"));
        Assert.Contains(snapshot.Ref, log);

        Assert.Equal(File.ReadAllText(note), Git(repo, "show", $"{snapshot.Ref}:fixtures/note/repo/note.txt") + "\n");
        Assert.True(InSnapshot(repo, snapshot.Ref, "exams/smoke/staged.txt"));
        Assert.True(InSnapshot(repo, snapshot.Ref, "exams/smoke/hooks/ignored.txt"));
        Assert.False(InSnapshot(repo, snapshot.Ref, "exams/smoke/hooks/__pycache__/x.pyc"));
        Assert.False(InSnapshot(repo, snapshot.Ref, "exams/smoke/README.md"));

        // The branch, the user's index and the working tree are as they were.
        Assert.Equal(head, Git(repo, "rev-parse", "HEAD"));
        Assert.Equal(index, Git(repo, "diff", "--cached", "--name-only"));
        Assert.Equal(unstaged, Git(repo, "diff", "--name-only"));
        Assert.True(File.Exists(staged));

        // A try from such a run says where what it met is kept.
        var exam = repo.LoadExam("smoke");
        var said = Assert.Single(Uncommitted.Of(exam, Bank.Select(repo.Root, exam).Current));
        Assert.EndsWith($"it is counted, and what it met is kept at {snapshot.Ref}.", said.Sentence);
    }

    [Fact]
    public void TwoRuns_MakeTwoRefs()
    {
        using var repo = Committed();
        var (first, _) = repo.Run("smoke");
        repo.EditJson("smoke/exam.json", e => e["tries"] = 2);
        var (second, _) = repo.Run("smoke");
        Assert.Equal(new[] { $"refs/auspex/smoke/{first}", $"refs/auspex/smoke/{second}" }.Order(StringComparer.Ordinal),
            Git(repo, "for-each-ref", "--format=%(refname)", "refs/auspex/smoke").Split('\n').Order(StringComparer.Ordinal));
    }

    [Fact]
    public void ARootThatIsNoRepository_GetsNoSnapshot_AndNoComplaint()
    {
        using var repo = new TestRepo();
        repo.CopyExam("smoke");
        repo.OneConfiguration();
        var (id, log) = repo.Run("smoke");
        Assert.Null(Runner.LoadEntry(repo.Root, id!).Snapshot);
        Assert.DoesNotContain("snapshot", log);
    }

    /// <summary>A file where git needs a directory, so the snapshot's ref cannot be written.</summary>
    static void BreakTheRef(TestRepo repo) => File.WriteAllText(Path.Combine(repo.Root, ".git", "refs", "auspex"), "in the way\n");

    [Fact]
    public void ASnapshotGitCannotMake_WithFilesNotCommitted_StopsTheRun_BeforeAnythingIsMade()
    {
        // The user, 2026-12-06: nothing can make that copy afterwards, so the run does not go on without it.
        using var repo = Committed();
        File.AppendAllText(Path.Combine(repo.Root, "fixtures", "note", "repo", "note.txt"), "edited, not committed\n");
        BreakTheRef(repo);
        var said = Assert.Throws<AuspexException>(() => repo.Run("smoke", uncommitted: Uncommitted.Files(repo.Root, repo.LoadExam("smoke")))).Message;
        Assert.StartsWith("smoke: git could not keep a copy of the exam as it is on disk (", said);
        Assert.Contains("1 file of it is not committed", said);
        Assert.Contains("Nothing was made", said);
        Assert.Empty(Bank.Entries(repo.Root, "smoke"));
        Assert.Empty(repo.TryDirs("smoke"));
    }

    [Fact]
    public void ASnapshotGitCannotMake_WithEverythingCommitted_IsAWarning_AndTheTriesAreMade()
    {
        using var repo = Committed();
        BreakTheRef(repo);
        var (id, log) = repo.Run("smoke", uncommitted: Uncommitted.Files(repo.Root, repo.LoadExam("smoke")));
        Assert.Contains("warning: no snapshot of smoke was made (", log);
        Assert.Contains("the files are committed", log);
        Assert.Null(Runner.LoadEntry(repo.Root, id!).Snapshot);
        Assert.NotEmpty(repo.TryDirs("smoke"));
    }
}
