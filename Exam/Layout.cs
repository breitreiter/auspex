using System.Security.Cryptography;

namespace Auspex;

/// <summary>Where things live. Paths and file names only; see project/plans/on-disk-layout.md.</summary>
static class Layout
{
    public const string ExamsDir = "exams";
    public const string FixturesDir = "fixtures";
    public const string BankDir = "bank";
    public const string LogDir = "log";
    public const string ExamsSeenDir = "exams-seen";
    public const string ReportsDir = "reports";
    public const string WorkDir = ".auspex/work";
    /// <summary>Where a value's files from a git revision are cloned, and the paths it names copied out.</summary>
    public const string GitFilesDir = ".auspex/files";
    /// <summary>Where a run holds a lock on each Configuration it is making Tries of (Run/Making.cs).</summary>
    public const string RunningDir = ".auspex/running";
    /// <summary>What `auspex build` leaves: each value's change from the reference build, and its scratch checkouts while it runs.</summary>
    public const string BuildsDir = ".auspex/builds";
    /// <summary>In a try: what its setup hook did to the checkout, as a patch.</summary>
    public const string SetupPatchFile = "setup.patch";
    /// <summary>Beside exam.json: what `auspex build` measured each configuration to change (built.json). combinations.json was what it wrote under axes, and is still left out wherever built.json is.</summary>
    public const string CombinationsFile = "combinations.json", BuiltFile = "built.json";

    public const string AuspexConfigFile = "auspex.json";
    public const string ExamFile = "exam.json";
    public const string ProgramTemplateFile = "program.nb";
    /// <summary>Beside the definition in the earlier shape, and read only to say so: a task per file.</summary>
    public const string TasksDir = "tasks";
    /// <summary>In a try: a directory per stage, by its place and id.</summary>
    public const string StagesDir = "stages";
    /// <summary>Beside exam.json: one file per prediction: a named configuration and the changes expected of it (plans/axes-build.md, slice 6).</summary>
    public const string PredictionsDir = "predictions";
    /// <summary>Beside exam.json: the named configurations retired, each with its reason and date (`auspex retire`).</summary>
    public const string RetiredFile = "retired.json";
    /// <summary>What was said to be the same thing after a part moved (`auspex keep`), beside the exam.</summary>
    public const string KeptFile = "kept.json";
    /// <summary>
    /// Beside exam.json: the Analysis, an agent's account of the exam (plans/analysis.md). The prose is the agent's;
    /// the stamp (analysis/2) is written by `auspex analysis --stamp` and nothing else. In no hash, never compiled into a task.
    /// </summary>
    public const string AnalysisFile = "analysis.md", AnalysisStampFile = "analysis.json";
    public const string FixtureFile = "fixture.json";

    public const string LogEntryFile = "entry.json";
    public const string StatusCountsFile = "status.json";
    public const string HooksDir = "hooks";

    public const string ManifestFile = "manifest.json";
    /// <summary>A try's record of parts (met/1), in the try's directory beside its stages.</summary>
    public const string MetFile = "met.json";
    /// <summary>Left in a try's directory when the try is taken out of the bank (withdrawn/1): the bank reads it as gone, never lost.</summary>
    public const string WithdrawnFile = "withdrawn.json";
    /// <summary>Beside an exam's tries: the files of each workspace a try started from, kept once (start/1).</summary>
    public const string StartsDir = "starts";
    /// <summary>bank/&lt;exam&gt;/tries/: the tries, each under its id, beside starts/ (the user, 2026-12-06).</summary>
    public const string TriesDir = "tries";
    public const string StatusFile = "status";
    public const string ProgramFile = "program.nb";
    public const string CompiledProgramFile = "program.jsonl";
    public const string TranscriptFile = "transcript.jsonl";
    public const string StderrFile = "stderr.txt";
    public const string DiffFile = "diff.patch";
    public const string ChecksFile = "checks.json";
    public const string VerdictsDir = "verdicts";
    /// <summary>In an attempt: every grade it has been given, one file per standard it was graded under (plans/axes-build.md, slice 5).</summary>
    public const string GradesDir = "grades";

    /// <summary>Through Harbor: the compiled tasks per log entry, Harbor's own job per try, and what ingest lifts out of the trial.</summary>
    public const string HarborDir = "harbor";
    public const string HarborJobFile = "job.json";
    public const string HarborLogFile = "harbor.log";
    public const string NbLogFile = "nb.jsonl";
    public const string TrajectoryFile = "trajectory.json";
    /// <summary>What a bare nb attempt is asked for since 2026-12-26: ATIF v2, which nb writes to a .jsonl name. Harbor's agents and every attempt before then have TrajectoryFile.</summary>
    public const string TrajectoryV2File = "trajectory.atif.jsonl";

    /// <summary>
    /// In a workspace, the id of the conversation an agent is having with a simulated user (project/plans/ask-tool-seam-2.md):
    /// made by what carries the agent's questions, kept while the workspace is kept and gone when a Stage starts fresh. It
    /// is not the agent's work, so no Stage's diff holds it.
    /// </summary>
    public const string ConversationFile = ".ask-conversation";
    /// <summary>The trajectory an attempt holds: its v2 file when it has one, else trajectory.json, which is also the path when it has neither. Atif.Net tells the version by content.</summary>
    public static string Trajectory(string attemptDir) =>
        Path.Combine(attemptDir, TrajectoryV2File) is var v2 && File.Exists(v2) ? v2 : Path.Combine(attemptDir, TrajectoryFile);
    public const string CoreFile = "core.json";
    public const string RewardFile = "reward.json";
    public const string AgentLogsDir = "agent";
    public const string UserAgentLogsDir = "user-agent";
    public const string OracleUserFile = "oracle-user.json";
    public const string VerifierDir = "verifier";
    /// <summary>In an attempt through Harbor: what each of the fixture's services handed the checks as the stage ended (image.collect), one directory a service.</summary>
    public const string EvidenceDir = "evidence";
    /// <summary>In an exam's or a fixture's directory: the scripts that read only the record, and whatever they read beside them. Run on the host and never compiled into a verifier, so nothing in it outdates a verdict.</summary>
    public const string RecordDir = "record";
    /// <summary>In a try made through Harbor: what its script checks were last graded again with (Run/Regrade.cs), the task as compiled then (`task/`, without its environment) and `regrade.json`.</summary>
    public const string RegradeDir = "regrade";
    public const string RegradeFile = "regrade.json";
    /// <summary>In an attempt: the verifier's output from the try's last regrade, laid out as the attempt's own (`reward.json`, `verifier/`).</summary>
    public const string RegradedDir = "regraded";
    /// <summary>The task a try's script checks were last graded again with, or where it would be.</summary>
    public static string RegradeTask(string tryDir) => Path.Combine(tryDir, RegradeDir, "task");

    public const string ResultsFile = "results.jsonl";
    public const string StatsFile = "stats.json";
    public const string SummaryFile = "summary.md";

    public static string Exams(string root) => Path.Combine(root, ExamsDir);
    public static string Exam(string root, string examId) => Path.Combine(Exams(root), examId);
    public static string ExamFileIn(string examDir) => Path.Combine(examDir, ExamFile);
    public static string TasksDirIn(string examDir) => Path.Combine(examDir, TasksDir);
    public static string Fixture(string root, string fixtureId) => Path.Combine(root, FixturesDir, fixtureId);
    /// <summary>The bank: every try of an exam, each under an id of its own. Its manifests say which configuration it ran as.</summary>
    public static string Bank(string root, string examId) => Path.Combine(root, BankDir, examId);
    /// <summary>One try: every stage that applies in its configuration, once, in one workspace. Holds the stages, the try's hooks' output and what setup left.</summary>
    /// <remarks>
    /// Under tries/ since 2026-12-06. A try made before sits directly under the exam's bank and is read where it is: nothing
    /// on disk or published is moved, and a new id is never found there, so it goes under tries/.
    /// </remarks>
    public static string Try(string root, string examId, string id) =>
        Path.Combine(Bank(root, examId), id) is var before && Directory.Exists(before) ? before : Path.Combine(Bank(root, examId), TriesDir, id);
    /// <summary>One stage of a try: under the try by its place among the exam's stages and its id, so the directory lists in the order the stages ran.</summary>
    public static string Attempt(string root, string examId, string stage, IReadOnlyList<string> stages, string id) =>
        Path.Combine(Try(root, examId, id), StagesDir, $"{stages.ToList().IndexOf(stage) + 1}-{stage}");
    /// <summary>The files of one start, by the start's hash with its colon made a dash so it is a file name everywhere.</summary>
    public static string Start(string root, string examId, string start) => Path.Combine(Bank(root, examId), StartsDir, start.Replace(':', '-') + ".json");
    /// <summary>The lock a run holds while it makes Tries of one Configuration (a unit's key) of an exam.</summary>
    public static string Running(string root, string examId, string key) => Path.Combine(root, RunningDir, examId, Scenarios.FileName(key) + ".lock");
    /// <summary>The checkout a try runs in, which its stages share.</summary>
    public static string Work(string root, string examId, string id) => Path.Combine(root, WorkDir, examId, id);
    /// <summary>A stage's workspace rebuilt for grading: the fixture with the stage's diff on it, since the try's own checkout only holds what the last stage left.</summary>
    public static string WorkAsStageLeftIt(string root, string examId, string stageDir, string id) => Path.Combine(root, WorkDir, examId, $"{id}.stages", stageDir);
    /// <summary>What one `auspex run` did: entry.json, its status counts, its configuration hooks' output, and the Harbor tasks it compiled.</summary>
    public static string LogEntry(string root, string entryId) => Path.Combine(root, LogDir, entryId);
    public static string LogEntryFileIn(string root, string entryId) => Path.Combine(LogEntry(root, entryId), LogEntryFile);
    /// <summary>The exam's own definition as it stood at a hash, kept once per hash.</summary>
    public static string ExamSeen(string root, string examHash) =>
        Path.Combine(root, ExamsSeenDir, $"sha256-{(examHash.StartsWith("sha256:") ? examHash[7..] : examHash)[..12]}.json");
    /// <summary>The one Harbor task a configuration's tries run as, compiled once per log entry: every stage that applies a step of it. Named for the exam, which no stage of it can be.</summary>
    public static string HarborJobTask(string entryDir, string key, string examId)
    {
        var tasks = Path.Combine(entryDir, HarborDir, "tasks");
        var now = Path.Combine(tasks, Scenarios.FileName(key), examId);
        // A run made before the configuration was renamed, or under a key from before configurations were whole, compiled the task under what it was called then.
        if (!Directory.Exists(now) && Directory.Exists(tasks))
        {
            var read = Scenarios.Reader(Path.GetDirectoryName(Path.GetDirectoryName(entryDir))!, examId);
            foreach (var then in Directory.GetDirectories(tasks).Select(d => Path.GetFileName(d)!))
                if ((then.LastIndexOf('@') is > 0 and var at ? read(then[..at], then[(at + 1)..]) : read(then, null)) == key) return Path.Combine(tasks, then, examId);
        }
        // A run from before scenarios compiled the task under its key then, the scenario a term of it under another axis's name.
        if (Scenarios.Split(key) is (var configuration, { } scenario) && !Directory.Exists(now) && Directory.Exists(tasks))
            foreach (var then in Directory.GetDirectories(tasks).Select(Path.GetFileName))
                if (then!.Split(',') is var terms && terms.Count(t => t.EndsWith("=" + scenario, StringComparison.Ordinal)) == 1
                    && string.Join(",", terms.Where(t => !t.EndsWith("=" + scenario, StringComparison.Ordinal))) == configuration)
                    return Path.Combine(tasks, then, examId);
        return now;
    }
    /// <summary>nb's programs for one try through Harbor, one per stage by its place, which nb's Harbor agent uploads and runs in order.</summary>
    public const string StageProgramsDir = "programs";
    /// <summary>The exploration report of an exam: the latest here, each earlier one moved into a directory of its own beside it, named by when it was built.</summary>
    public static string ReportExplore(string root, string examId) => Path.Combine(root, ReportsDir, examId, "explore");

    /// <summary>Date prefix so ls sorts, the exam id so a human can tell them apart, four random characters so it is an id.</summary>
    public static string NewLogEntryId(string examId, DateTime utcNow) =>
        $"{utcNow:yyyyMMdd-HHmm}-{examId}-{RandomSuffix(4)}";

    public static string NewAttemptId() => RandomSuffix(16);

    /// <summary>A try's id: when it was made and four random characters, so it sorts by time, is made offline and never changes.</summary>
    public static string NewTryId(DateTime utcNow) => $"{utcNow:yyyyMMdd-HHmm}-{RandomSuffix(4)}";

    private const string Alphabet = "abcdefghijklmnopqrstuvwxyz0123456789";
    private const string Hex = "0123456789abcdef";

    private static string RandomSuffix(int length)
    {
        var alphabet = length > 4 ? Hex : Alphabet;
        return string.Create(length, alphabet, (span, a) =>
        {
            for (var i = 0; i < span.Length; i++) span[i] = a[RandomNumberGenerator.GetInt32(a.Length)];
        });
    }
}
