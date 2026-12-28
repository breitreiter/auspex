using System.Text.Json;
using System.Text.Json.Nodes;
using Auspex;

namespace Auspex.Tests;

/// <summary>Runs only when AUSPEX_GATE names nb's self-contained linux-x64 publish; it needs rootless podman, uv and Harbor too.</summary>
sealed class GateFactAttribute : FactAttribute
{
    public GateFactAttribute()
    {
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("AUSPEX_GATE")))
            Skip = "set AUSPEX_GATE to nb's linux-x64 publish directory (Docker or podman, uv and Harbor needed) to run the deterministic gate";
    }
}

/// <summary>
/// The deterministic gate (agent-neutral-runs decision 12): exams/gate's nb on Mock run bare and the same nb run
/// through Harbor give the same nb transcript, the same counted core and the same checks.json, apart from timings and
/// the checkout's path.
/// </summary>
public class GateTests
{
    [GateFact]
    public void BareAndHarbor_AreIdentical_ApartFromTimingsAndTheCheckoutPath()
    {
        using var repo = new TestRepo();
        var (exam, id) = RunGraded(repo, "gate");
        var differences = Differences(repo.Root, id, exam);
        Assert.True(differences.Count == 0, string.Join("\n", differences));
    }

    /// <summary>
    /// Harbor's regrade behind Run/Regrade.cs, held to what a fresh try gives: the gate's try through Harbor, graded
    /// again under the same checks, gives every script check the verdict its own verifier gave when it was made.
    /// </summary>
    [GateFact]
    public void ATryGradedAgainInHarborsVerifier_GivesTheVerdictsItHad()
    {
        using var repo = new TestRepo();
        var (exam, _) = RunGraded(repo, "gate");
        var config = Exam.LoadConfig(repo.Root, []);
        var harbor = exam.Assistants.Single(a => a.IsAgent);
        var tries = Bank.Of(repo.Root, exam).Where(a => a.Configuration == harbor.Id).GroupBy(a => a.Try).ToList();
        Assert.NotEmpty(tries);
        foreach (var t in tries)
        {
            var scripts = exam.Stages.SelectMany(s => exam.ChecksFor(s).Where(k => k.Value.Spec.ContainsKey("script")).Select(k => k.Key)).Distinct().ToList();
            Assert.NotEmpty(scripts);
            var result = Regrade.Try(repo.Root, exam, config, new RegradeAsked(t.Key, Layout.Try(repo.Root, exam.Id, t.Key), harbor, t.ToList(), scripts));
            Assert.True(result.Done, result.Why);
            foreach (var a in t)
            {
                static string Rewards(string file) => JsonNode.Parse(File.ReadAllText(file))!.ToJsonString();
                Assert.Equal(Rewards(Path.Combine(a.Dir(repo.Root), Layout.RewardFile)), Rewards(Path.Combine(a.Dir(repo.Root), Layout.RegradedDir, Layout.RewardFile)));
            }
        }
    }

    /// <summary>A gate exam run, both routes, and graded, with the publish and the engine the environment names.</summary>
    internal static (Exam Exam, string Id) RunGraded(TestRepo repo, string examId)
    {
        repo.CopyExam(examId);
        File.WriteAllText(Path.Combine(repo.Root, "exams", "auspex.json"), JsonSerializer.Serialize(new
        {
            nb = new { path = TestRepo.NbPath, config = TestRepo.NbMockConfig },
            harbor = new
            {
                nb = Path.GetFullPath(Environment.GetEnvironmentVariable("AUSPEX_GATE")!),
                engine = "podman",
            },
        }));
        var problems = new List<Problem>();
        var config = Exam.LoadConfig(repo.Root, problems);
        Assert.Empty(problems);
        // The configurations the exam names, as `auspex run` makes them.
        var exam = repo.LoadExam(examId);
        var keys = Verbs.ForRun(exam, null);
        var id = Runner.Run(repo.Root, exam, config, null, null, "gate", TextWriter.Null, keys)!;
        Grade.Attempts(repo.Root, exam, Bank.Select(repo.Root, exam).Current, TextWriter.Null);
        return (exam, id);
    }

    /// <summary>Every way a stage through Harbor differs from its bare twin, as "stage/try: what"; empty when the gate is green.</summary>
    internal static List<string> Differences(string root, string entryId, Exam exam)
    {
        var differences = new List<string>();
        var harbor = exam.Assistants.Single(a => a.IsAgent);
        var bare = exam.Assistants.Single(a => !a.IsAgent);
        var bank = Bank.Of(root, exam);
        foreach (var c in exam.Stages)
            foreach (var n in Enumerable.Range(1, exam.Tries))
            {
                var at = $"{c.Id}/{n}";
                BankAttempt Of(Assistant v) => bank.Single(a => a.Configuration == v.Id && a.Stage == c.Id && a.TryNumber == n);
                var (b, h) = (Of(bare).Dir(root), Of(harbor).Dir(root));
                var (bs, hs) = (Runner.ReadStatus(b), Runner.ReadStatus(h));
                if (bs != AttemptStatus.Completed || hs != AttemptStatus.Completed)
                {
                    differences.Add($"{at}: bare {bs}, harbor {hs} ({Runner.ReadManifest(Path.Combine(h, Layout.ManifestFile)).StatusReason})");
                    continue;
                }

                // The checkout is at a host path bare and at /app in the image; a tool's output naming it is the one other expected difference.
                var entry = Of(bare).Entry;
                var work = Layout.Work(root, exam.Id, entry.IdOf(bare.Id!, n)!);
                var bareJsonl = Untimed(File.ReadAllText(Path.Combine(b, Layout.TranscriptFile)).Replace(work, HarborCompile.Workdir));
                var harborJsonl = Untimed(File.ReadAllText(Path.Combine(h, Layout.AgentLogsDir, Layout.NbLogFile)));
                if (bareJsonl != harborJsonl) differences.Add($"{at}: nb's transcript differs\n--- bare\n{bareJsonl}\n--- harbor\n{harborJsonl}");

                var trajectory = Atif.Net.AtifTrajectoriesDocument.Load(Layout.Trajectory(b));
                var exit = trajectory.Trajectories[0].Trajectory.Carried()?["result"]?["exit_reason"]?.GetValue<string>() ?? "ok";
                var bareCore = Ingest.Count(trajectory, Assistant.Nb, exit).Core! with { DurationMs = null };
                var harborCore = Runner.ReadJson<CountedCore>(Path.Combine(h, Layout.CoreFile))! with { DurationMs = null };
                var (bc, hc) = (JsonSerializer.Serialize(bareCore, Exam.JsonOptions), JsonSerializer.Serialize(harborCore, Exam.JsonOptions));
                if (bc != hc) differences.Add($"{at}: counted core differs\n--- bare\n{bc}\n--- harbor\n{hc}");

                var (bk, hk) = (File.ReadAllText(Path.Combine(b, Layout.ChecksFile)), File.ReadAllText(Path.Combine(h, Layout.ChecksFile)));
                if (bk != hk) differences.Add($"{at}: checks.json differs\n--- bare\n{bk}\n--- harbor\n{hk}");
            }
        return differences;
    }

    /// <summary>nb's JSONL without the trailer's timings, which are the only fields two identical runs may differ in.</summary>
    static string Untimed(string jsonl) => string.Join("\n", jsonl.Split('\n').Where(l => l.Trim().Length > 0).Select(line =>
    {
        var ev = JsonNode.Parse(line)!.AsObject();
        if (ev["type"]?.GetValue<string>() == "result") { ev.Remove("duration_ms"); ev.Remove("provider_ms"); }
        return ev.ToJsonString();
    }));
}
