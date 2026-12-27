using System.Text.Json.Nodes;
using Auspex;

namespace Auspex.Tests;

/// <summary>
/// `auspex publish --dir` (plans/team-viewer.md, part 3): the published root holds what a viewer reads and reads back as
/// the same bank; this machine is taken out of the records with no configuration; a key's shape or declared text refuses
/// and writes nothing; what is left of the machine in the evidence is said.
/// </summary>
public class PublishTests
{
    static readonly PublishMachine Machine = new("testbox", "/home/tester", "/nowhere");

    static TestRepo Made()
    {
        var repo = new TestRepo();
        repo.CopyExam("smoke");
        repo.OneConfiguration();
        repo.Run("smoke");
        var exam = repo.LoadExam("smoke");
        Grade.Attempts(repo.Root, exam, Bank.Select(repo.Root, exam).Current, TextWriter.Null);
        return repo;
    }

    static (PublishAnswer Answer, List<string> Said, string Dest) Publish(TestRepo repo, PublishConfig? config = null, PublishMachine? machine = null)
    {
        var dest = Path.Combine(repo.Root, "published");
        var (answer, said) = Auspex.Publish.Make(repo.Root, repo.LoadExam("smoke"), dest, config, machine ?? Machine with { Root = repo.Root });
        return (answer, said, dest);
    }

    static IEnumerable<string> Files(string dir) => Directory.Exists(dir) ? Directory.GetFiles(dir, "*", SearchOption.AllDirectories) : [];

    [Fact]
    public void ThePublishedRoot_HoldsWhatAViewerReads_AndReadsBackAsTheSameResults()
    {
        using var repo = Made();
        var exam = repo.LoadExam("smoke");
        var home = Results.Collect(repo.Root, exam, Bank.Select(repo.Root, exam).Current);

        var (answer, _, dest) = Publish(repo);
        Assert.Equal(("published", PublishAnswer.SchemaName, 0), (answer.Did, answer.Schema, answer.NotGraded));
        Assert.True(answer.Tries > 0);

        // Only the evidence and what is derived from it: nothing of the grading machine, and no staging left behind.
        var names = Files(Path.Combine(dest, "bank")).Select(Path.GetFileName).ToHashSet();
        Assert.Contains(Layout.ManifestFile, names);
        Assert.Contains(Layout.TrajectoryV2File, names);
        Assert.DoesNotContain(Layout.ChecksFile, names);
        Assert.DoesNotContain(Layout.ProgramFile, names);
        Assert.Empty(Files(dest).Where(f => f.Contains(Path.DirectorySeparatorChar + Layout.VerdictsDir + Path.DirectorySeparatorChar) || f.Contains(".publishing-")));
        Assert.False(File.Exists(Path.Combine(dest, "exams", Layout.AuspexConfigFile)));

        // Read from the published root alone, every row is the row read at home.
        var problems = new List<Problem>();
        var there = Exam.Load(dest, "smoke", problems)!;
        var published = Results.Collect(dest, there, Bank.Select(dest, there).Current);
        Assert.Equal(home.Select(r => (r.Id, r.Stage, r.Pass, r.Checks?.Count)), published.Select(r => (r.Id, r.Stage, r.Pass, r.Checks?.Count)));

        // A second publish of the same exam into the same directory is refused, not merged.
        Assert.Contains("already holds smoke", Assert.Throws<AuspexException>(() => Publish(repo)).Message);
    }

    [Fact]
    public void ThisMachine_IsTakenOutOfTheRecords_AndWhatIsLeftInTheEvidenceIsSaid()
    {
        using var repo = Made();
        var exam = repo.LoadExam("smoke");
        var stage = Bank.Select(repo.Root, exam).Current[0];
        // The record names the machine and a path under home; so does the evidence, which is never edited.
        var entryFile = Layout.LogEntryFileIn(repo.Root, stage.Entry.Id);
        var entry = JsonNode.Parse(File.ReadAllText(entryFile))!.AsObject();
        entry["host"] = "testbox";
        entry["command_line"] = "/home/tester/bin/auspex run smoke on http://gateway.internal:1 in a sandbox";
        File.WriteAllText(entryFile, entry.ToJsonString());
        File.WriteAllText(Path.Combine(stage.Dir(repo.Root), Layout.DiffFile), "+ see /home/tester/notes\n");

        var (answer, said, dest) = Publish(repo, new PublishConfig(Scrub: new() { ["gateway.internal:1"] = "gateway" }));
        var written = File.ReadAllText(Layout.LogEntryFileIn(dest, stage.Entry.Id));
        Assert.DoesNotContain("testbox", written);
        Assert.DoesNotContain("/home/tester", written);
        Assert.DoesNotContain("gateway.internal", written);
        Assert.Contains("~/bin/auspex run smoke on http://gateway in a sandbox", written);
        Assert.DoesNotContain(repo.Root, string.Concat(Files(dest).Where(f => Path.GetFileName(f) is Layout.ManifestFile or Layout.LogEntryFile).Select(File.ReadAllText)));

        // A bare run's own transcript holds the root's path too: every file named is evidence, never a record.
        var diff = Assert.Single(answer.Names, n => n == Path.GetRelativePath(repo.Root, Path.Combine(stage.Dir(repo.Root), Layout.DiffFile)).Replace('\\', '/'));
        Assert.DoesNotContain(answer.Names, n => Path.GetFileName(n) is Layout.ManifestFile or Layout.LogEntryFile);
        Assert.StartsWith($"this folder names this machine in {answer.Names.Count} file", said[0]);
        Assert.Contains("/home/tester", File.ReadAllText(Path.Combine(dest, diff)));
    }

    [Fact]
    public void AKeysShape_OrDeclaredText_Refuses_AndWritesNothing()
    {
        using var repo = Made();
        var exam = repo.LoadExam("smoke");
        var stage = Bank.Select(repo.Root, exam).Current[0];

        var (declared, _, dest) = Publish(repo, new PublishConfig(Refuse: ["scripted"]), Machine with { Name = "" });
        Assert.Equal("refused", declared.Did);
        Assert.All(declared.Refused, r => Assert.Contains("publish.refuse", r.Why));
        Assert.Empty(Files(dest));

        File.AppendAllText(Path.Combine(stage.Dir(repo.Root), Layout.DiffFile), "+KEY=sk-ant-" + new string('a', 24) + "\n");
        var (keyed, said, _) = Publish(repo);
        Assert.Equal("refused", keyed.Did);
        var refusal = Assert.Single(keyed.Refused);
        Assert.EndsWith(Layout.DiffFile, refusal.File);
        Assert.Contains("sk-ant- and 8 or more", refusal.Why);
        Assert.Contains("\"sk-ant-aaa…\" (31 chars) at line", refusal.Why);
        Assert.DoesNotContain("sk-ant-" + new string('a', 24), refusal.Why);
        Assert.Contains("not published", said[0]);
        Assert.Empty(Files(dest));
    }

    [Fact]
    public void AKeyShapedPlaceholder_AFixtureCommits_IsLetThrough_WhereverEvidenceQuotesIt()
    {
        using var repo = new TestRepo();
        repo.CopyExam("smoke");
        repo.OneConfiguration();
        const string placeholder = "sk-ant-your-key";
        repo.Write("../fixtures/note/repo/env.example", $"ANTHROPIC_API_KEY={placeholder}\n");
        foreach (var args in new[] { "init -q", "add exams fixtures", "-c user.email=t@t -c user.name=t commit -q -m one" })
            Assert.Equal(0, Subprocess.Run("git", args.Split(' '), repo.Root).ExitCode);
        repo.Run("smoke");
        var exam = repo.LoadExam("smoke");
        var stage = Bank.Select(repo.Root, exam).Current[0];
        File.AppendAllText(Path.Combine(stage.Dir(repo.Root), Layout.DiffFile), $"+cat env.example: {placeholder}\n");

        var (quoted, _, _) = Publish(repo);
        Assert.Equal("published", quoted.Did);

        File.AppendAllText(Path.Combine(stage.Dir(repo.Root), Layout.DiffFile), "+KEY=sk-ant-" + new string('b', 24) + "\n");
        var (minted, _) = Auspex.Publish.Make(repo.Root, exam, Path.Combine(repo.Root, "again"), null, Machine with { Root = repo.Root });
        Assert.Equal("refused", minted.Did);
        var why = Assert.Single(minted.Refused).Why;
        Assert.Contains("holds 1 string", why);
        Assert.DoesNotContain("sk-ant-you", why);
    }

    [Fact]
    public void ATryTakenOutOfTheBank_GoesAsItsMark_SoThePublishedRootLosesNothing()
    {
        using var repo = new TestRepo();
        repo.CopyExam("smoke");
        repo.OneConfiguration();
        repo.EditJson("smoke/exam.json", e => e["tries"] = 2);
        repo.Run("smoke");
        var exam = repo.LoadExam("smoke");
        Grade.Attempts(repo.Root, exam, Bank.Select(repo.Root, exam).Current, TextWriter.Null);
        // The second try leaves the bank by hand; the one log entry of the run still names both.
        var gone = Layout.Try(repo.Root, "smoke", Bank.Of(repo.Root, exam).First(a => a.TryNumber == 2).Try);
        Directory.Delete(gone, recursive: true);
        Directory.CreateDirectory(gone);
        File.WriteAllText(Path.Combine(gone, Layout.WithdrawnFile), """{"schema":"withdrawn/1","reason":"printed a secret","since":"2026-12-17"}""");

        var (answer, _, dest) = Publish(repo);
        Assert.Equal(("published", 1), (answer.Did, answer.Tries));
        var there = Exam.Load(dest, "smoke", [])!;
        Assert.DoesNotContain(Bank.Of(dest, there), a => a.Lost);
        Assert.Equal(2, Assert.Single(Bank.Withdrawn(dest, there)).Of.TryNumber);
    }

    [Fact]
    public void ATryNotYetGraded_IsPublished_AndCounted()
    {
        using var repo = Made();
        repo.EditJson("smoke/exam.json", e => e["grading"]!["checks"]!["brief"] = JsonNode.Parse("""{ "max_tool_calls": 50 }"""));
        var (answer, said, _) = Publish(repo);
        Assert.Equal(answer.Tries, answer.NotGraded);
        Assert.Contains(said, line => line.Contains("not yet graded"));
    }
}
