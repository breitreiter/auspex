using Auspex;

namespace Auspex.Tests;

/// <summary>
/// What a try meets is committed to git, or the try says it is not (`Uncommitted`): which files of an exam and its
/// fixtures git does not hold as they are; what `run` says when it stops; a try made anyway counted, said wherever it
/// is read, and left out by `publish`.
/// </summary>
public class UncommittedTests
{
    static TestRepo Smoke()
    {
        var repo = new TestRepo();
        repo.CopyExam("smoke");
        repo.OneConfiguration();
        return repo;
    }

    static List<string> Files(TestRepo repo) => Uncommitted.Files(repo.Root, repo.LoadExam("smoke"));

    [Fact]
    public void OutsideARepository_TheDirectoriesThemselvesAreUncommitted_AndRunSaysSo()
    {
        using var repo = Smoke();
        Assert.Equal(["exams/smoke/", "fixtures/note/"], Files(repo));
        var refusal = Uncommitted.Refusal(repo.LoadExam("smoke"), Files(repo));
        Assert.Contains("in no git repository", refusal);
        Assert.Contains("--uncommitted", refusal);
    }

    [Fact]
    public void Committed_NothingIsAskedFor_AndAChangedAnAddedOrAnIgnoredFileIs()
    {
        using var repo = Smoke();
        repo.Commit();
        Assert.Empty(Files(repo));
        Assert.Null(Uncommitted.Refusal(repo.LoadExam("smoke"), Files(repo)));

        File.AppendAllText(Path.Combine(repo.Root, "fixtures", "note", "repo", "note.txt"), "changed\n");
        repo.Write("smoke/added.txt", "new\n");
        File.WriteAllText(Path.Combine(repo.Root, ".gitignore"), "ignored.txt\n");
        repo.Write("smoke/hooks/ignored.txt", "git never lists this, and a hook could read it\n");
        Assert.Equal(["exams/smoke/added.txt", "exams/smoke/hooks/ignored.txt", "fixtures/note/repo/note.txt"], Files(repo));
        Assert.StartsWith("smoke: 3 files of the exam or its fixtures are not committed to git", Uncommitted.Refusal(repo.LoadExam("smoke"), Files(repo)));
    }

    [Fact]
    public void TheFilesAuspexWritesBesideAnExam_AreNotAskedFor()
    {
        using var repo = Smoke();
        repo.Commit();
        repo.Write($"smoke/{Layout.CombinationsFile}", "{}\n");
        repo.Write($"smoke/{Layout.RetiredFile}", "{}\n");
        repo.Write($"smoke/{Layout.PredictionsDir}/faster.json", "{}\n");
        Assert.Empty(Files(repo));
    }

    [Fact]
    public void ATryMadeFromUncommittedFiles_IsCounted_SaidWhereItIsRead_AndLeftOutByPublish()
    {
        using var repo = Smoke();
        repo.Run("smoke", uncommitted: ["exams/smoke/exam.json"]);
        var exam = repo.LoadExam("smoke");
        var current = Bank.Select(repo.Root, exam).Current;
        Grade.Attempts(repo.Root, exam, current, TextWriter.Null);

        var said = Assert.Single(Uncommitted.Of(exam, current));
        Assert.Equal(TestRepo.A, said.Configuration);
        Assert.Equal([1], said.Tries);
        Assert.Equal("Try 1 of a was made from uncommitted files (exams/smoke/exam.json): it is counted, and cannot be made again as it was.", said.Sentence);

        var (stats, _) = Configurations.Compute(repo.Root, exam, current, Bank.Of(repo.Root, exam), Results.Collect(repo.Root, exam, current), null);
        Assert.Equal(1, stats.Configurations.Single(c => c.Key == TestRepo.A).Tries!.Tries);
        Assert.Equal(said.Sentence, Assert.Single(stats.Uncommitted!).Sentence);
        Assert.Contains("## Made from uncommitted files", Configurations.Markdown(stats, new FrictionRollup("", "smoke", [], null)));

        var machine = new PublishMachine("testbox", "/home/tester", repo.Root);
        var nothing = Assert.Throws<AuspexException>(() => Publish.Make(repo.Root, exam, Path.Combine(repo.Root, "published"), null, machine));
        Assert.Contains("made from uncommitted files", nothing.Message);

        // A second try, made with everything committed, is published, and the first is said to be left out.
        repo.EditJson("smoke/exam.json", e => e["tries"] = 2);
        repo.Run("smoke");
        exam = repo.LoadExam("smoke");
        Grade.Attempts(repo.Root, exam, Bank.Select(repo.Root, exam).Current, TextWriter.Null);
        var (answer, lines) = Publish.Make(repo.Root, exam, Path.Combine(repo.Root, "published"), null, machine);
        Assert.Equal(("published", 1, 1), (answer.Did, answer.Tries, answer.LeftOut));
        Assert.StartsWith("LEFT OUT: 1 try made from uncommitted files", lines[0]);
    }
}
