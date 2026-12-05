using System.Text.Json.Nodes;
using Auspex;
using static Auspex.Tests.TestRepo;

namespace Auspex.Tests;

/// <summary>
/// Whether the setup held (slice 1a of project/plans/whole-configurations-build.md): each try records the workspace it
/// began from, the files of each start are kept once, and a configuration whose tries began from several is said.
/// </summary>
public class StartsTests
{
    static TestRepo Smoke(string? hookLine = null)
    {
        var repo = new TestRepo();
        repo.CopyExam("smoke");
        if (hookLine is not null) File.AppendAllText(Path.Combine(repo.Root, "exams", "smoke", "hooks", "try-setup.sh"), "\n" + hookLine + "\n");
        return repo;
    }

    /// <summary>Configuration a alone, two tries of it.</summary>
    static void TwoTriesOfA(TestRepo repo)
    {
        repo.OneConfiguration();
        repo.EditJson("smoke/exam.json", e => e["tries"] = 2);
    }

    static List<BankAttempt> Current(TestRepo repo) => Bank.Select(repo.Root, repo.LoadExam("smoke")).Current;

    [Fact]
    public void AHookThatWritesARandomNumber_GivesAStartATry_AndThePathIsNamed()
    {
        using var repo = Smoke("echo \"$RANDOM$RANDOM$RANDOM\" > \"$AUSPEX_WORK/noise.txt\"");
        TwoTriesOfA(repo);
        repo.Run("smoke");
        var exam = repo.LoadExam("smoke");
        var current = Current(repo);

        var spread = Assert.Single(Starts.Spread(repo.Root, exam, current));
        Assert.Equal(A, spread.Configuration);
        Assert.Equal(2, spread.Starts.Count);
        Assert.Equal(["noise.txt"], spread.Paths);
        Assert.Equal("a: its 2 tries started from 2 workspaces (1 path differs: noise.txt)", spread.Sentence);

        // Each try's record carries its start, and each start's files are kept beside the bank.
        foreach (var n in new[] { 1, 2 })
        {
            var met = Runner.ReadJson<Met>(Path.Combine(repo.TryDir("smoke", A, n), Layout.MetFile))!;
            Assert.StartsWith("git:", met.Start);
            var kept = Starts.Read(repo.Root, "smoke", met.Start!)!;
            Assert.Equal(StartFile.SchemaName, kept.Schema);
            Assert.Contains("noise.txt", kept.Files.Keys);
        }
        // The start is measured, not met: it moves nothing in the record.
        Assert.All(current, a => Assert.Null(Bank.Stale(exam, a)));
    }

    [Fact]
    public void AHookThatWritesAConstant_GivesOneStart()
    {
        using var repo = Smoke("echo steady > \"$AUSPEX_WORK/steady.txt\"");
        TwoTriesOfA(repo);
        repo.Run("smoke");
        var current = Current(repo);
        Assert.Empty(Starts.Spread(repo.Root, repo.LoadExam("smoke"), current));
        Assert.Single(current.Select(a => a.Start).Distinct());
        Assert.Single(Directory.GetFiles(Path.Combine(Layout.Bank(repo.Root, "smoke"), Layout.StartsDir)));
    }

    [Fact]
    public void TwoConfigurationsWhoseValuesLayDifferentFiles_DifferByExactlyThosePaths()
    {
        using var repo = Smoke();
        repo.EditJson("smoke/exam.json", e => e["tries"] = 1);
        repo.Run("smoke");
        var exam = repo.LoadExam("smoke");
        var (differs, why) = Starts.Read(repo.Root, exam, Current(repo)).Between(B, A);
        Assert.Null(why);
        var laid = Directory.GetFiles(Path.Combine(repo.Root, "exams", "smoke", "values", "extra", "smoke"), "*", SearchOption.AllDirectories)
            .Select(f => "extra/" + Path.GetRelativePath(Path.Combine(repo.Root, "exams", "smoke", "values", "extra", "smoke"), f).Replace('\\', '/')).Order(StringComparer.Ordinal).ToList();
        Assert.Equal(laid, differs!.Added);
        Assert.Empty(differs.Changed);
        Assert.Empty(differs.Removed);
    }

    [Fact]
    public void ATryWithNoStart_ReadsNotRecorded_AndRaisesNothing()
    {
        using var repo = Smoke("echo \"$RANDOM$RANDOM$RANDOM\" > \"$AUSPEX_WORK/noise.txt\"");
        TwoTriesOfA(repo);
        repo.Run("smoke");
        // As a try through Harbor made before starts were recorded: no start in its manifests.
        foreach (var stage in Directory.GetDirectories(Path.Combine(repo.TryDir("smoke", A, 2), Layout.StagesDir)))
        {
            var file = Path.Combine(stage, Layout.ManifestFile);
            var manifest = JsonNode.Parse(File.ReadAllText(file))!.AsObject();
            manifest.Remove("start_tree");
            File.WriteAllText(file, manifest.ToJsonString());
        }
        var exam = repo.LoadExam("smoke");
        Assert.Empty(Starts.Spread(repo.Root, exam, Current(repo)));
        Assert.Equal("not recorded", Starts.Between(repo.Root, "smoke", null, "git:abc").Why);
    }

    [Fact]
    public void AStartThroughHarbor_IsTheCompiledEnvironment_AndTheSameFromAnotherRoot()
    {
        string StartIn(TestRepo repo, string relay)
        {
            repo.CopyExam("axes-harbor");
            var exam = repo.LoadExam("axes-harbor");
            var key = "toolchain=1.20,docs=rewritten,assistant=nb-mock";
            var dir = Path.Combine(repo.Root, "compiled");
            HarborCompile.Job(dir, exam, exam.Assistants.Single(v => v.Id == key), new AgentRoute("http://127.0.0.1:9911/v1", null), nbImage: "auspex-nb:test", relayDir: relay);
            // The relay's host directory is this machine's, and is written into the compose file.
            Assert.Contains(relay, File.ReadAllText(Directory.GetFiles(Path.Combine(dir, "environment"), "docker-compose*")[0]));
            return Starts.OfContext(Path.Combine(dir, "environment"), relay).Start;
        }
        using var one = new TestRepo();
        using var two = new TestRepo();
        var (a, b) = (StartIn(one, Path.Combine(one.Root, "relay")), StartIn(two, Path.Combine(two.Root, "relay")));
        Assert.StartsWith("sha256:", a);
        Assert.Equal(a, b);
    }

    [Fact]
    public void APublishedRoot_CarriesTheStarts()
    {
        using var repo = Smoke();
        TwoTriesOfA(repo);
        repo.Run("smoke");
        var exam = repo.LoadExam("smoke");
        Grade.Attempts(repo.Root, exam, Current(repo), TextWriter.Null);
        var dest = Path.Combine(repo.Root, "published");
        Auspex.Publish.Make(repo.Root, exam, dest, null, PublishMachine.This(repo.Root));
        var start = Current(repo)[0].Start!;
        Assert.True(File.Exists(Layout.Start(dest, "smoke", start)));
    }
}
