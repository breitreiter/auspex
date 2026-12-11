using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Auspex;

/// <summary>A try through Harbor with script checks that are not the checks as they were when it was made, or when it was last graded again.</summary>
record RegradeAsked(string Try, string Dir, Assistant Assistant, List<BankAttempt> Attempts, List<string> Checks);

/// <summary>What grading a try again came to: done or not, the reason when not, and what an unchanged check said differently this time.</summary>
record RegradeResult(bool Done, string? Why, List<string> Differs);

/// <summary>
/// Harbor's regrade, and the one place that knows it (the user, 2026-12-06): `harbor jobs regrade` runs a task's
/// verifier again over a recorded trial, with no agent started. For each stage Harbor builds the verifier's container
/// from the task as it is compiled now, starts the fixture's services fresh beside it, hands it the artifacts the try
/// collected (the diff, a service's evidence) and runs today's test.sh. So a script check changed, or added, after a
/// try was made is answered from what the try kept, in a later build of the image.
///
/// `grade` asks which tries need it (<see cref="Needed"/>) and has each graded again (<see cref="Try"/>); what comes
/// back is filed where `grade` reads a verifier's verdicts from: each stage's output in the attempt's regraded/, and in
/// the try's regrade/ the task it ran with (less its environment) and regrade.json. Harbor's command and flags, the
/// layout it writes, where a try keeps its job and what Harbor matches a trial by are here and nowhere else. Measured
/// on rootless podman at 0.24.0 and 0.26.0 (project/learnings/harbor.md, "Harbor's regrade").
/// </summary>
static class Regrade
{
    /// <summary>The name Harbor is asked to give the new job, and so the directory its trial is written under.</summary>
    const string JobName = "job";

    /// <summary>
    /// The tries among these attempts that have a script check to grade again: made through Harbor, completed, and
    /// holding a check that is neither the one the try's verifier ran nor the one its last regrade ran.
    /// </summary>
    public static List<RegradeAsked> Needed(string root, Exam exam, List<BankAttempt> attempts)
    {
        var asked = new List<RegradeAsked>();
        foreach (var g in attempts.GroupBy(a => a.Try))
        {
            var assistant = exam.Assistants.First(v => v.Id == g.First().Configuration);
            if (!assistant.IsAgent) continue;
            var checks = new HashSet<string>(StringComparer.Ordinal);
            foreach (var a in g.Where(a => Runner.ReadStatus(a.Dir(root)) == AttemptStatus.Completed))
            {
                var stage = exam.Stages.First(t => t.Id == a.Stage);
                var context = Runner.Context(root, a.Entry, exam, assistant, stage, a.TryNumber);
                var changed = HarborCompile.Outdated(context.VerifierTask, exam, stage, a.Configuration);
                if (changed.Count == 0) continue;
                var still = context.RegradeTask is { } again ? HarborCompile.Outdated(again, exam, stage, a.Configuration) : changed;
                checks.UnionWith(changed.Keys.Where(still.ContainsKey).Where(k => Standard.Applies(exam, exam.ChecksFor(stage)[k], a.Configuration)));
            }
            if (checks.Count > 0) asked.Add(new(g.Key, Layout.Try(root, exam.Id, g.Key), assistant, g.ToList(), checks.Order(StringComparer.Ordinal).ToList()));
        }
        return asked;
    }

    /// <summary>When a try was last graded again, as its regrade.json says; null when it never was.</summary>
    public static string? When(string tryDir) =>
        Path.Combine(tryDir, Layout.RegradeDir, Layout.RegradeFile) is var file && File.Exists(file) ? JsonNode.Parse(File.ReadAllText(file))?["at"]?.GetValue<string>() : null;

    /// <summary>
    /// Grade one try again in Harbor's verifier, under the checks as they are now. Nothing of the try is changed but
    /// its regrade/ and each attempt's regraded/, and those only when Harbor answered for every stage; otherwise the
    /// reason is returned and the verdicts stay outdated.
    /// </summary>
    public static RegradeResult Try(string root, Exam exam, AuspexConfig config, RegradeAsked asked)
    {
        static RegradeResult No(string why) => new(false, why, []);
        var plain = HarborCompile.Plain(exam, asked.Assistant.Id!);
        var completed = asked.Attempts.Where(a => Runner.ReadStatus(a.Dir(root)) == AttemptStatus.Completed).ToList();
        // A try of steps keeps one job; a plain task's is in its one stage's attempt.
        var job = Path.Combine(plain ? completed[0].Dir(root) : asked.Dir, Layout.HarborDir, "jobs", "job");
        var source = Directory.Exists(job) ? Directory.GetDirectories(job).FirstOrDefault(d => File.Exists(Path.Combine(d, "result.json"))) : null;
        if (source is null) return No("the try kept no Harbor job to grade again from");
        // Harbor matches a trial to a task by the task's name and refuses any other, so today's task goes under the name the trial recorded (a try from before the rename was proctor/<exam>).
        if (JsonNode.Parse(File.ReadAllText(Path.Combine(source, "result.json")))?["task_name"]?.GetValue<string>() is not { } name)
            return No("the try's Harbor job does not say which task it ran");

        var scratch = Path.Combine(asked.Dir, Layout.RegradeDir + ".tmp");
        if (Directory.Exists(scratch)) Directory.Delete(scratch, recursive: true);
        var (task, jobs) = (Path.Combine(scratch, "task"), Path.Combine(scratch, "jobs"));
        try
        {
            var nb = Runner.ResolveNb(root, exam, config, null, null);
            if (Runner.CompileAsRun(root, exam, config, nb, asked.Assistant, task, "regrade", layer: true) is { } relay) Directory.CreateDirectory(relay);   // the compose file mounts it; nothing is relayed to a verifier
            var toml = Path.Combine(task, "task.toml");
            File.WriteAllText(toml, new Regex(@"^name = .*$", RegexOptions.Multiline).Replace(File.ReadAllText(toml), $"name = {JsonValue.Create(name).ToJsonString()}", 1));

            var harbor = config.HarborOrDefault;
            var version = exam.Def.Harbor!.Version!;
            var stages = exam.StagesOf(asked.Assistant.Id!).Count;
            var timeout = TimeSpan.FromMinutes(30 + 17 * stages);   // the image's build, then each stage's verifier at its own limit
            using var interrupt = new Interrupt();
            var result = Subprocess.Run(harbor.Uv, [.. HarborRun.Pinned(version), "jobs", "regrade", job, "-p", task, "--env", harbor.Engine, "-o", jobs, "--job-name", JobName, "-n", "1"],
                scratch, new Dictionary<string, string> { ["HARBOR_TELEMETRY"] = "off", ["NO_COLOR"] = "1" },
                stdoutFile: Path.Combine(scratch, Layout.HarborLogFile), stderrFile: Path.Combine(scratch, "harbor.stderr.log"), timeout: timeout, stop: interrupt.Token);
            if (!result.Started) return No($"could not start Harbor: {result.Stderr} ({config.Source} harbor.uv)");
            if (interrupt.Token.IsCancellationRequested)
                throw new AuspexInterrupted($"interrupted: Harbor was ended. {HarborRun.TearDown(harbor.Engine, jobs)} Nothing of the try was changed; the next `auspex grade` grades it again.");
            if (result.TimedOut) return No($"Harbor did not finish within {timeout.TotalMinutes:0} minutes; killed. {HarborRun.TearDown(harbor.Engine, jobs)}");

            var made = Path.Combine(jobs, JobName);
            var trial = Directory.Exists(made) ? Directory.GetDirectories(made).FirstOrDefault(d => File.Exists(Path.Combine(d, "result.json"))) : null;
            if (trial is null) return No($"Harbor {version} graded nothing again: {Said(scratch)}");
            // A try of steps has each stage's verifier under steps/<stage>; a plain task's is the trial's own.
            string Verifier(BankAttempt a) => plain ? Path.Combine(trial, "verifier") : Path.Combine(trial, "steps", a.Stage, "verifier");
            if (completed.FirstOrDefault(a => !File.Exists(Path.Combine(Verifier(a), Layout.RewardFile))) is { } silent)
                return No($"Harbor's verifier wrote no verdicts for stage {silent.Stage}: {Said(scratch)}");

            var differs = new List<string>();
            foreach (var a in completed)
            {
                var regraded = Path.Combine(a.Dir(root), Layout.RegradedDir);
                if (Directory.Exists(regraded)) Directory.Delete(regraded, recursive: true);
                Ingest.CopyTree(Verifier(a), Path.Combine(regraded, Layout.VerifierDir));
                File.Copy(Path.Combine(Verifier(a), Layout.RewardFile), Path.Combine(regraded, Layout.RewardFile), overwrite: true);
                differs.AddRange(Differing(a.Dir(root), regraded, asked.Checks).Select(d => $"{a.Label}  {d}"));
            }
            // The task is kept as what the verdicts were made with, which the next grade holds the checks to; its environment is the image's context, which nothing reads again.
            if (Directory.Exists(Path.Combine(task, "environment"))) Directory.Delete(Path.Combine(task, "environment"), recursive: true);
            var kept = Path.Combine(asked.Dir, Layout.RegradeDir);
            if (Directory.Exists(kept)) Directory.Delete(kept, recursive: true);
            Directory.CreateDirectory(kept);
            Directory.Move(task, Path.Combine(kept, "task"));
            foreach (var log in new[] { Layout.HarborLogFile, "harbor.stderr.log" }) File.Move(Path.Combine(scratch, log), Path.Combine(kept, log));
            Runner.WriteJson(Path.Combine(kept, Layout.RegradeFile), new JsonObject
            {
                ["schema"] = "regrade/1",
                ["at"] = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"),
                ["checks"] = new JsonArray([.. asked.Checks.Select(c => (JsonNode)c)]),
                ["versions"] = new JsonObject { ["auspex"] = Runner.AuspexVersion, ["harbor"] = version },
                ["engine"] = harbor.Engine,
            });
            return new(true, null, differs);
        }
        catch (AuspexException e) { return No(e.Message); }
        finally { if (Directory.Exists(scratch)) Directory.Delete(scratch, recursive: true); }
    }

    /// <summary>
    /// The checks nobody changed that answered differently when run again, each as a sentence. Their verdict stays the one
    /// from when the try was made; a check that gives two answers to one piece of work is worth knowing about.
    /// </summary>
    static IEnumerable<string> Differing(string attemptDir, string regradedDir, List<string> changed)
    {
        static JsonObject Rewards(string dir) => Path.Combine(dir, Layout.RewardFile) is var file && File.Exists(file) ? JsonNode.Parse(File.ReadAllText(file)) as JsonObject ?? [] : [];
        static string Word(JsonNode? reward) => reward?.ToJsonString() switch { "1" => "pass", "0" => "fail", "2" => "needs-judge", null => "no verdict", var other => other };
        var (then, now) = (Rewards(attemptDir), Rewards(regradedDir));
        foreach (var check in then.Select(k => k.Key).Where(k => !changed.Contains(k)).Order(StringComparer.Ordinal))
            if (Word(then[check]) != Word(now[check]))
                yield return $"{check} was not changed and answered differently when run again ({Word(then[check])} when the try was made, {Word(now[check])} now): its verdict stays as it was";
    }

    /// <summary>Harbor's own last words, from what it printed: its error line when it gave one.</summary>
    static string Said(string scratch)
    {
        var lines = new[] { "harbor.stderr.log", Layout.HarborLogFile }.Select(f => Path.Combine(scratch, f)).Where(File.Exists)
            .SelectMany(File.ReadAllLines).Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
        var error = lines.FindIndex(l => l.StartsWith("Error:", StringComparison.Ordinal));
        return error >= 0 ? string.Join(" ", lines.Skip(error).Take(3)) : lines.LastOrDefault() ?? "it printed nothing";
    }
}
