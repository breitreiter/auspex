using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Auspex;

// `auspex publish <exam> --dir <dest>` (project/plans/team-viewer.md, part 3): the published root, a directory in
// auspex's own layout that holds one exam as a viewer reads it and nothing else of this machine. One artifact, however
// it travels afterwards: baked into an image, exported as pages, or sent to a viewer.

/// <summary>auspex.json's `publish` block, the machine's: text to replace in what is published, and text whose presence refuses it.</summary>
/// <param name="Scrub">Each key replaced by its value in every manifest.json and entry.json published (a gateway's host, a path outside the home directory).</param>
/// <param name="Refuse">Text that must not be in anything published: a hit refuses, naming the files.</param>
record PublishConfig(Dictionary<string, string>? Scrub = null, List<string>? Refuse = null);

/// <summary>What of this machine is replaced with no configuration: its name, the user's home directory, and auspex's root.</summary>
record PublishMachine(string Name, string Home, string Root)
{
    public static PublishMachine This(string root) =>
        new(Environment.MachineName, Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), Path.GetFullPath(root));
}

/// <summary>A file that refused the publish, relative to the published root, and why.</summary>
record PublishRefusal(string File, string Why);

/// <summary>
/// What `publish` answers (`publish/1`). Did is `published` or `refused`. Tries counts the tries published, NotGraded
/// those among them with no grade under the checks as they are now. Names are the published files that still name this
/// machine, said and never refused; Refused the files that stopped it, when it was. LeftOut counts the current tries
/// made from uncommitted files, which are never published. Practice counts the practice tries (`run --practice`) published with
/// `--practice`, which their log entries mark (`practice: true`) and nothing counts.
/// </summary>
record PublishAnswer(string Schema, string Exam, string Did, string Dir, int Tries, int NotGraded, int LogEntries, List<string> Fixtures, int Files,
    List<string> Names, List<PublishRefusal> Refused, int LeftOut = 0, int Practice = 0)
{
    public const string SchemaName = "publish/1";
}

static partial class Publish
{
    /// <summary>The files of a stage of a try that are published: the evidence, and what is derived from it. checks.json, verdicts/ and Harbor's own files are this machine's and stay.</summary>
    static readonly string[] StageFiles = [Layout.ManifestFile, Layout.StatusFile, Layout.CoreFile, Layout.TrajectoryFile, Layout.TrajectoryV2File, Layout.TranscriptFile, Layout.DiffFile];

    /// <summary>Directories never published from a definition: what a build or a tool left, and an exam's plan, which is its author's working paper.</summary>
    static readonly HashSet<string> Left = ["bin", "obj", "node_modules", ".git"];
    const string PlanFile = "PLAN.md";

    [GeneratedRegex(@"sk-ant-[A-Za-z0-9_-]{8,}|sk-[A-Za-z0-9_-]{32,}|AIza[0-9A-Za-z_-]{30,}")]
    private static partial Regex KeyShape();
    /// <summary>KeyShape in words, for a refusal.</summary>
    const string KeyShapes = "sk-ant- and 8 or more of A-Z a-z 0-9 _ -, sk- and 32 or more, or AIza and 30 or more";

    /// <summary>
    /// Publish an exam into dest: its definition and fixtures, the log entries of its current tries, and of each stage the
    /// files a viewer reads. Every current, whole try goes, graded or not, since a try an entry lists and the root lacks
    /// would read there as lost. Built in a directory of its own inside dest, searched, read back as a bank, and only
    /// then moved into place, so a refusal leaves dest as it was. Dest may already hold other exams.
    /// </summary>
    public static (PublishAnswer Answer, List<string> Said) Make(string root, Exam exam, string dest, PublishConfig? config, PublishMachine machine, bool withPractice = false)
    {
        dest = Path.GetFullPath(dest);
        if (Directory.Exists(Layout.Bank(dest, exam.Id))) throw new AuspexException($"{Layout.Bank(dest, exam.Id)} exists: {dest} already holds {exam.Id}. Remove it, or publish to another directory");

        var current = Bank.Select(root, exam).Current;
        // A try made from files git does not hold cannot be made again by whoever reads the published root, so it does not go.
        var loose = Uncommitted.Of(exam, current);
        var left = current.Where(a => a.Entry.Uncommitted is { Count: > 0 }).Select(a => a.Try).Distinct().Count();
        current = current.Where(a => a.Entry.Uncommitted is not { Count: > 0 }).ToList();
        var tries = current.GroupBy(a => a.Try).OrderBy(g => g.Key, StringComparer.Ordinal).ToList();
        if (tries.Count == 0) throw new AuspexException(left == 0 ? $"{exam.Id} has no current tries to publish: `auspex run {exam.Id}` makes them"
            : $"{exam.Id} has no tries to publish: its {left} current {(left == 1 ? "try was" : "tries were")} made from uncommitted files, which `publish` leaves out. Commit the exam and its fixtures, and `auspex run {exam.Id}` makes tries that can be published");
        var notGraded = tries.Count(t => t.Any(a => a.Status == AttemptStatus.Completed && !Standard.Current(exam, exam.StageOf(a.Stage), a.Dir(root))));
        // A practice try goes only when asked for, marked by its log entry, and like any try not when made from uncommitted files.
        var practice = withPractice ? Bank.Practice(root, exam).Where(a => a.Entry.Uncommitted is not { Count: > 0 }).ToList() : [];
        var practiceTries = practice.Select(a => a.Try).Distinct().Order(StringComparer.Ordinal).ToList();
        current = [.. current, .. practice];

        var staging = Path.Combine(dest, $".publishing-{exam.Id}");
        if (Directory.Exists(staging)) Directory.Delete(staging, true);
        try
        {
            CopyTree(exam.Dir, Layout.Exam(staging, exam.Id));
            // A hook or a script the exam borrows from another exam (../<exam>/hooks/x.sh) is part of what it is.
            foreach (Match m in Regex.Matches(File.ReadAllText(Layout.ExamFileIn(exam.Dir)), "\"(\\.\\./[^\"]+)\""))
            {
                var from = Path.GetFullPath(Path.Combine(exam.Dir, m.Groups[1].Value));
                if (File.Exists(from) && from.StartsWith(Layout.Exams(Path.GetFullPath(root)) + Path.DirectorySeparatorChar, StringComparison.Ordinal))
                    Copy(from, Path.Combine(staging, Path.GetRelativePath(root, from)));
            }
            var fixtures = exam.Fixtures.Keys.Order(StringComparer.Ordinal).ToList();
            foreach (var fixture in fixtures) CopyTree(Layout.Fixture(root, fixture), Layout.Fixture(staging, fixture));

            // A try's record goes with it; one given in memory to a try made before parts were recorded is written there.
            foreach (var a in current.DistinctBy(a => a.Try).Where(a => a.Met is not null))
            {
                Directory.CreateDirectory(Layout.Try(staging, exam.Id, a.Try));
                Runner.WriteJson(Path.Combine(Layout.Try(staging, exam.Id, a.Try), Layout.MetFile), a.Met!);
            }
            // The workspaces the published tries started from, so a reader can tell two starts apart.
            foreach (var start in current.Select(a => a.Start).OfType<string>().Distinct())
                if (File.Exists(Layout.Start(root, exam.Id, start))) Copy(Layout.Start(root, exam.Id, start), Layout.Start(staging, exam.Id, start));
            foreach (var a in current)
            {
                var (from, to) = (a.Dir(root), a.Dir(staging));
                foreach (var name in StageFiles)
                    if (File.Exists(Path.Combine(from, name))) Copy(Path.Combine(from, name), Path.Combine(to, name));
                if (Directory.Exists(Path.Combine(from, Layout.GradesDir))) CopyTree(Path.Combine(from, Layout.GradesDir), Path.Combine(to, Layout.GradesDir));
            }
            var entries = current.Select(a => a.Entry.Id).Distinct().Order(StringComparer.Ordinal).ToList();
            foreach (var entry in entries)
                foreach (var name in new[] { Layout.LogEntryFile, Layout.StatusCountsFile })
                    if (File.Exists(Path.Combine(Layout.LogEntry(root, entry), name)))
                        Copy(Path.Combine(Layout.LogEntry(root, entry), name), Path.Combine(Layout.LogEntry(staging, entry), name));
            // A log entry names every try of its run: one taken out of the bank goes as its mark, or the copy would read it as lost.
            foreach (var w in Bank.Withdrawn(root, exam).Where(w => entries.Contains(w.Of.Entry.Id)))
                Copy(Path.Combine(Layout.Try(root, exam.Id, w.Of.Try), Layout.WithdrawnFile), Path.Combine(Layout.Try(staging, exam.Id, w.Of.Try), Layout.WithdrawnFile));

            Scrub(staging, config, machine);
            var files = Tree.Files(staging, new HashSet<string>()).ToList();
            var (refused, names) = Search(root, files, config, machine);
            if (refused.Count > 0)
            {
                var said = new List<string> { $"{exam.Id}: not published. {refused.Count} file{(refused.Count == 1 ? "" : "s")} would carry what must not leave this machine:" };
                said.AddRange(refused.Select(r => $"  {r.File}: {r.Why}"));
                said.Add("Nothing was written. A key-shaped string that a file of the exam or a fixture carries, committed and unchanged, is let through wherever it is quoted; any other key in a try's evidence cannot be edited out: move the try out of the bank, or leave the exam unpublished.");
                return (new(PublishAnswer.SchemaName, exam.Id, "refused", dest, 0, 0, 0, [], 0, [], refused), said);
            }
            ReadBack(staging, exam.Id, tries.Select(t => t.Key).ToList(), practiceTries);

            // File by file: dest may hold this exam's directory already, made for a file another published exam borrows from
            // it, and a fixture another exam brought is the same one.
            var own = $"{Layout.ExamsDir}/{exam.Id}/";
            foreach (var (relative, full) in files)
            {
                var to = Path.Combine(dest, relative);
                if (File.Exists(to) && !relative.StartsWith(own, StringComparison.Ordinal)) continue;
                Directory.CreateDirectory(Path.GetDirectoryName(to)!);
                File.Move(full, to, overwrite: true);
            }

            var lines = new List<string>();
            if (left > 0)
            {
                lines.Add($"LEFT OUT: {left} {(left == 1 ? "try" : "tries")} made from uncommitted files {(left == 1 ? "is" : "are")} not in this folder, so its numbers are not this machine's:");
                lines.AddRange(loose.Select(u => $"  {u.Sentence}"));
            }
            if (names.Count > 0)
            {
                lines.Add($"this folder names this machine in {names.Count} file{(names.Count == 1 ? "" : "s")} (its name, the home directory or auspex's root, in what an agent did or saw); read them before it goes anywhere:");
                lines.AddRange(names.Take(20).Select(n => $"  {n}"));
                if (names.Count > 20) lines.Add($"  and {names.Count - 20} more (--json lists them all)");
            }
            lines.Add($"{exam.Id}: published {tries.Count} {(tries.Count == 1 ? "try" : "tries")} from {entries.Count} log {(entries.Count == 1 ? "entry" : "entries")}, with {(fixtures.Count == 0 ? "no fixture" : "fixtures " + string.Join(", ", fixtures))}, to {dest}");
            if (notGraded > 0) lines.Add($"{notGraded} of them {(notGraded == 1 ? "is" : "are")} not yet graded under the checks as they are now, and will read so there: `auspex grade {exam.Id}` first brings them in");
            // The Analysis goes with the exam's directory, unedited like any evidence (the search above read it). Its byline is said, since it may name a person.
            if (Analysis.Read(exam.Dir) is { } analysis)
            {
                var published = tries.Select(t => t.Key).Concat(practiceTries).ToHashSet();
                var missing = Analysis.Addresses(exam.Id, analysis).Select(a => a.Try).OfType<string>().Distinct().Count(id => !published.Contains(id));
                lines.Add($"its Analysis goes with it, and its page there will say: {(Analysis.ReadStamp(exam.Dir) is { } stamp ? $"written by {Analysis.Byline(stamp)}" : "not stamped")}"
                    + (missing > 0 ? $". It cites {missing} {(missing == 1 ? "try that is" : "tries that are")} not in this folder, and those links lead nowhere there" : ""));
            }
            if (practiceTries.Count > 0) lines.Add($"and {practiceTries.Count} {(practiceTries.Count == 1 ? "practice try" : "practice tries")}, marked as such by {(practiceTries.Count == 1 ? "its" : "their")} log {(practiceTries.Count == 1 ? "entry" : "entries")}: in no number there either");
            return (new(PublishAnswer.SchemaName, exam.Id, "published", dest, tries.Count, notGraded, entries.Count, fixtures, files.Count, names, [], left, practiceTries.Count), lines);
        }
        finally
        {
            if (Directory.Exists(staging)) Directory.Delete(staging, true);
        }
    }

    static void Copy(string from, string to)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(to)!);
        File.Copy(from, to, overwrite: true);
    }

    static void CopyTree(string from, string to)
    {
        foreach (var (relative, full) in Tree.Files(from, Left))
            if (Path.GetFileName(relative) != PlanFile) Copy(full, Path.Combine(to, relative));
    }

    /// <summary>
    /// Replace this machine in the records of what ran: every manifest.json and entry.json, where its name, its paths and
    /// its gateway are written down. The declared replacements first, then auspex's root, the home directory and the
    /// machine's name. Evidence (a trajectory, a diff) is never edited.
    /// </summary>
    static void Scrub(string staging, PublishConfig? config, PublishMachine machine)
    {
        foreach (var (_, file) in Tree.Files(staging, new HashSet<string>()).Where(f => Path.GetFileName(f.Relative) is Layout.ManifestFile or Layout.LogEntryFile))
        {
            var was = File.ReadAllText(file);
            var text = was;
            foreach (var (old, with) in config?.Scrub ?? []) text = Replace(text, old, with);
            text = Replace(text, machine.Root, "<root>");
            text = Replace(text, machine.Home, "~");
            text = Named(machine.Name) is { } name ? name.Replace(text, "machine") : text;
            if (text != was) File.WriteAllText(file, text);
        }
    }

    /// <summary>Replace in JSON text, where a backslash of a Windows path is written twice.</summary>
    static string Replace(string text, string old, string with) =>
        old.Length == 0 ? text : text.Replace(old.Replace("\\", "\\\\"), with).Replace(old, with);

    /// <summary>The machine's name as a word of its own, so that a machine called `box` is not found in `sandbox`.</summary>
    static Regex? Named(string name) =>
        name.Length == 0 ? null : new Regex($"(?<![A-Za-z0-9]){Regex.Escape(name)}(?![A-Za-z0-9])", RegexOptions.IgnoreCase);

    /// <summary>
    /// Search everything about to be published. A key's shape, or text the machine's file says to refuse, refuses. What is
    /// left of this machine (its name, the home directory, auspex's root) is listed and let through: it is in what an
    /// agent did, and a first publish must not be refused for it. A key-shaped string that a file of the definition git
    /// holds unchanged carries is let through wherever it is, in that file or quoted in evidence: it is already as public
    /// as the repository (a shakedown's planted fake, a fixture's placeholder an agent read).
    /// </summary>
    static (List<PublishRefusal> Refused, List<string> Names) Search(string root, List<(string Relative, string Full)> files, PublishConfig? config, PublishMachine machine)
    {
        var (refused, names) = (new List<PublishRefusal>(), new List<string>());
        var named = Named(machine.Name);
        var texts = files.Select(f => (f.Relative, Text: Text(f.Full))).Where(t => t.Text is not null).ToList();

        // Every key-shaped string the definition carries, each with a file that holds it, and whether git holds it unchanged.
        var defined = new Dictionary<string, (string File, bool Committed)>(StringComparer.Ordinal);
        foreach (var (relative, text) in texts.Where(t => Definition(t.Relative) && KeyShape().IsMatch(t.Text!)))
        {
            var committed = Committed(root, relative);
            foreach (Match m in KeyShape().Matches(text!))
                if (!defined.TryGetValue(m.Value, out var was) || (committed && !was.Committed)) defined[m.Value] = (relative, committed);
        }

        foreach (var (relative, text) in texts)
        {
            var keys = KeyShape().Matches(text!).Where(m => !(defined.TryGetValue(m.Value, out var d) && d.Committed)).ToList();
            if (keys.Count > 0) refused.Add(new(relative, KeysFound(text!, keys, defined)));
            else if (config?.Refuse?.FirstOrDefault(r => r.Length > 0 && text!.Contains(r, StringComparison.Ordinal)) is { } hit) refused.Add(new(relative, $"holds \"{hit}\", which {Layout.AuspexConfigFile}'s publish.refuse names"));
            else if (text!.Contains(machine.Root, StringComparison.Ordinal) || (machine.Home.Length > 0 && text.Contains(machine.Home, StringComparison.Ordinal)) || named?.IsMatch(text) == true) names.Add(relative);
        }
        return (refused, names);
    }

    /// <summary>A file's text, or null for a binary file (a zero byte in its first 8000).</summary>
    static string? Text(string full)
    {
        var bytes = File.ReadAllBytes(full);
        return bytes.AsSpan(0, Math.Min(bytes.Length, 8000)).Contains((byte)0) ? null : Encoding.UTF8.GetString(bytes);
    }

    /// <summary>
    /// Why a file's keys refuse: the shapes searched for, and each string found, redacted to its first ten characters and
    /// its length, with the lines it is on, so the file can be searched without the key being printed.
    /// </summary>
    static string KeysFound(string text, List<Match> keys, Dictionary<string, (string File, bool Committed)> defined)
    {
        var lineStarts = new List<int> { 0 };
        for (var i = 0; i < text.Length; i++) if (text[i] == '\n') lineStarts.Add(i + 1);
        int LineOf(int index) { var at = lineStarts.BinarySearch(index); return (at >= 0 ? at : ~at - 1) + 1; }

        var distinct = keys.GroupBy(m => m.Value, StringComparer.Ordinal).ToList();
        var each = distinct.Take(3).Select(g =>
        {
            var lines = g.Select(m => LineOf(m.Index)).Distinct().ToList();
            var at = $"line{(lines.Count == 1 ? "" : "s")} {string.Join(", ", lines.Take(5))}{(lines.Count > 5 ? $" and {lines.Count - 5} more" : "")}";
            var also = defined.TryGetValue(g.Key, out var d) ? $"; also in {d.File}, which git does not hold as it is, so it is not let through" : "";
            return $"\"{g.Key[..10]}…\" ({g.Key.Length} chars) at {at}{also}";
        }).ToList();
        var more = distinct.Count > 3 ? $"; and {distinct.Count - 3} more different" : "";
        return $"holds {keys.Count} string{(keys.Count == 1 ? "" : "s")} shaped like an API key ({KeyShapes}): {string.Join("; ", each)}{more}";
    }

    static bool Definition(string relative) => relative.StartsWith(Layout.ExamsDir + "/", StringComparison.Ordinal) || relative.StartsWith(Layout.FixturesDir + "/", StringComparison.Ordinal);

    /// <summary>Whether git holds the file at this path of the root, as it is now.</summary>
    static bool Committed(string root, string relative)
    {
        try
        {
            return Subprocess.Run("git", ["ls-files", "--error-unmatch", "--", relative], root).ExitCode == 0
                && Subprocess.Run("git", ["diff", "--quiet", "HEAD", "--", relative], root).ExitCode == 0;
        }
        catch (System.ComponentModel.Win32Exception) { return false; }
    }

    /// <summary>
    /// Read what was written as a viewer will: the exam loads from it, and every try published is current there. One that
    /// reads stale or lost means the published definition is not the one the tries were made under on this machine, and a
    /// root like that would show an empty report.
    /// </summary>
    static void ReadBack(string staging, string examId, List<string> tries, List<string> practice)
    {
        var problems = new List<Problem>();
        var exam = Exam.Load(staging, examId, problems) ?? throw new AuspexException($"{examId}: the published copy does not load, so nothing was written:\n" + string.Join("\n", problems));
        var selection = Bank.Select(staging, exam);
        if (practice.Except(selection.Practice.Select(a => a.Try)).Any()) throw new AuspexException($"{examId}: a practice try would not read as one from the published copy, so nothing was written");
        var there = selection.Current.Select(a => a.Try).ToHashSet();
        if (tries.All(there.Contains)) return;
        var why = selection.Stale.Select(s => s.Why).Distinct().Take(3).ToList();
        throw new AuspexException($"{examId}: {tries.Count(t => !there.Contains(t))} of {tries.Count} tries would not read as current from the published copy, so nothing was written"
            + (why.Count > 0 ? ": " + string.Join("; ", why) : "") + ". The definition as published differs from the one on this machine: a file its hash covers was not carried.");
    }
}
