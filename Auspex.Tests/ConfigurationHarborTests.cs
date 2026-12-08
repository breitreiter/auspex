using System.Text.Json.Nodes;
using Auspex;

namespace Auspex.Tests;

/// <summary>
/// A configuration through Harbor, as it is compiled: its files in the image's
/// repository, its text parameters as build arguments, a tree parameter beside the fixture's services, the stages that
/// apply as the job's steps, and the verifier told which configuration it is. Nothing here starts a container; the
/// scripted control (Auspex.Tests/exams/axes-harbor) was run in Docker by hand when this was built.
/// </summary>
public class ConfigurationHarborTests
{
    static (TestRepo Repo, Exam Exam) Control()
    {
        var repo = new TestRepo();
        repo.CopyExam("axes-harbor");
        return (repo, repo.LoadExam("axes-harbor"));
    }

    static string Compile(TestRepo repo, Exam exam, string key)
    {
        var dir = Path.Combine(repo.Root, "compiled", key);
        HarborCompile.Job(dir, exam, exam.Assistants.Single(v => v.Id == key), new AgentRoute(null, null), nbImage: "auspex-nb:test");
        return dir;
    }

    [Fact]
    public void AConfiguration_IsCompiledIntoItsImage_ItsParametersAsBuildArguments_ItsFilesInTheRepository()
    {
        var (repo, exam) = Control();
        using var _ = repo;
        // Who does the work is the configuration's: nb, through Harbor because it says so, or what it was made from does.
        Assert.All(exam.Assistants, v => Assert.True(v is { IsAgent: true, IsVendor: false, Agent: "nb", Provider: "Mock" }));

        var old = Compile(repo, exam, "rewritten-old");
        var dockerfile = File.ReadAllText(Path.Combine(old, "environment", "Dockerfile"));
        // A build argument, set before the image's own step reads it, and never the agent's environment: a parameter can say what is planted.
        Assert.Contains("ARG TOOLCHAIN=\"1.20\"\n", dockerfile);
        Assert.True(dockerfile.IndexOf("ARG TOOLCHAIN", StringComparison.Ordinal) < dockerfile.IndexOf("RUN echo \"toolchain $TOOLCHAIN\"", StringComparison.Ordinal));
        Assert.DoesNotContain("AUSPEX_PARAM", dockerfile);
        Assert.DoesNotContain("ENV TOOLCHAIN", dockerfile);
        Assert.Contains("audit --json", File.ReadAllText(Path.Combine(old, "environment", "repo", "README.md")));

        // The steps are the exam's stages, in every configuration.
        Assert.Equal(["again", "read"], Directory.GetDirectories(Path.Combine(old, "steps")).Select(Path.GetFileName).Order());
        var current = Compile(repo, exam, "shipped");
        Assert.Equal(["again", "read"], Directory.GetDirectories(Path.Combine(current, "steps")).Select(Path.GetFileName).Order());
        Assert.Contains("ARG TOOLCHAIN=\"1.23\"\n", File.ReadAllText(Path.Combine(current, "environment", "Dockerfile")));
        Assert.DoesNotContain("audit --json", File.ReadAllText(Path.Combine(current, "environment", "repo", "README.md")));

        // The verifier's checks are told the configuration, as a check on the bare path is.
        var env = File.ReadAllText(Path.Combine(old, "steps", "read", "tests", "env.sh"));
        Assert.Contains("export AUSPEX_CONFIGURATION='rewritten-old'", env);
        Assert.DoesNotContain("AUSPEX_AXIS", env);
        Assert.Contains("export AUSPEX_PARAM_TOOLCHAIN='1.20'", env);
    }

    [Fact]
    public void ATreeParameter_SitsBesideTheServices_UnderItsName_AndIsEmptyWhenNothingSetsIt()
    {
        using var repo = new TestRepo();
        repo.CopyExam("tern-docs");
        var exam = repo.LoadExam("tern-docs");
        Assert.Equal(["as-shipped", "restructure", "no-docs"], exam.Assistants.Select(v => v.Id));
        // no-docs was made from as-shipped and takes back the tree it sets.
        Assert.Empty(exam.Configurations.Wholes["no-docs"].Set);

        var shipped = Compile(repo, exam, "as-shipped");
        Assert.True(File.Exists(Path.Combine(shipped, "environment", "params", "DOCS", "quickstart.html")));
        Assert.Contains("./params/DOCS:/srv/docs:ro", File.ReadAllText(Path.Combine(shipped, "environment", "docker-compose.yaml")));
        // A tree is files for a service, never a build argument; and the old bundle directory is not made for a configuration.
        Assert.DoesNotContain("ARG DOCS", File.ReadAllText(Path.Combine(shipped, "environment", "Dockerfile")));
        Assert.False(Directory.Exists(Path.Combine(shipped, "environment", "bundle")));

        var none = Compile(repo, exam, "no-docs");
        Assert.True(Directory.Exists(Path.Combine(none, "environment", "params", "DOCS")));
        Assert.Empty(Directory.EnumerateFileSystemEntries(Path.Combine(none, "environment", "params", "DOCS")));
    }

    [Fact]
    public void Build_ReadsWhatAHarborConfigurationsImageBuildIsHanded()
    {
        var (repo, exam) = Control();
        using var _ = repo;
        var result = Build.Run(repo.Root, exam, Exam.LoadConfig(repo.Root, []), null, null, null, TextWriter.Null);
        Assert.Equal(["shipped", "old-toolchain", "rewritten-old"], result.Changes.Select(c => c.Configuration));
        // Made from nothing, it is built twice, and the two agree.
        Assert.Empty(result.Changes[0].Paths);
        Assert.Contains("built twice: the two agree", result.Changes[0].Compared);

        var toolchain = result.Changes[1];
        Assert.Equal(("shipped", "1.20"), (toolchain.From, toolchain.Sets["TOOLCHAIN"]));
        Assert.Equal(["Dockerfile"], toolchain.Paths.Select(p => p.Path));
        Assert.Contains("+ARG TOOLCHAIN=\"1.20\"", toolchain.Diff);
        // It says what it compared, and that the image was not built.
        Assert.Contains("the image is not built", toolchain.Compared);
        // Each is held against the one it was made from, so the README is the last one's change alone.
        Assert.Equal("old-toolchain", result.Changes[2].From);
        Assert.Equal(["repo/README.md"], result.Changes[2].Paths.Select(p => p.Path));
        Assert.Empty(result.Changes[2].Sets);
    }

    [Fact]
    public void ATryOfOneStageWithAnAnswerSheet_IsCompiledAsAPlainTask_AndOneOfSeveralIsRefused()
    {
        using var repo = new TestRepo();
        repo.CopyExam("gate-oracle");
        var exam = repo.LoadExam("gate-oracle");
        var harbor = exam.Assistants.Where(v => v.IsAgent).ToList();
        Assert.Equal(3, harbor.Count);
        Assert.All(harbor, v => Assert.True(HarborCompile.Plain(exam, v.Id!)));
        Assert.All(exam.Assistants.Where(v => !v.IsAgent), v => Assert.Single(exam.StagesOf(v.Id!)));

        // The simulated user answers a task, never a step: the try is a task, with its instruction and its verifier at the top.
        var entry = Path.Combine(repo.Root, "entry");
        HarborCompile.Tasks(entry, exam, _ => new AgentRoute(null, null), nbImage: "auspex-nb:test", pairs: harbor.Select(v => (v, exam.StagesOf(v.Id!)[0])).ToList());
        var task = Layout.HarborJobTask(entry, "scenario=ok,harbor", exam.Id);
        Assert.Contains("MOCK:oracle=deploy-target", File.ReadAllText(Path.Combine(task, "instruction.md")));
        Assert.True(File.Exists(Path.Combine(task, "tests", "test.sh")));
        Assert.False(Directory.Exists(Path.Combine(task, "steps")));
        Assert.True(File.Exists(Path.Combine(HarborCompile.AgentsDir(entry), "oracle_user.py")));

        // A second stage in a scenario makes its try two stages with an answer sheet among them: that is refused, and says what to do.
        repo.EditJson("gate-oracle/exam.json", e => e["scenarios"]!["ok"]!["stages"]!.AsArray().Add(JsonNode.Parse("""{ "id": "after", "prompt": "MOCK:response=done" }""")));
        Assert.Contains(repo.Problems("gate-oracle"), p => p.Field == "configurations" && p.Message.Contains("runs through Harbor a try of 2 stages") && p.Message.Contains("a scenario of one stage"));
    }

    [Fact]
    public void AnExamWithAConfigurationThroughHarbor_NeedsHarborPinned()
    {
        var (repo, _) = Control();
        using var __ = repo;
        Assert.Empty(repo.Problems("axes-harbor"));
        repo.EditJson("axes-harbor/exam.json", e => e.Remove("harbor"));
        Assert.Contains(repo.Problems("axes-harbor"), p => p.Field == "harbor.version" && p.Message.Contains("required where a configuration runs through Harbor"));
    }
}
