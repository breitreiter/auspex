using System.Security.Cryptography;

namespace Auspex;

// Whether the setup held (slice 1a of project/plans/whole-configurations-build.md). A try's start is the workspace it
// began from: bare, the git tree of the commit after the values' files were laid and the setup hook ran; through Harbor,
// the content of the compiled environment/ its image is built from (what the build is handed, not the image). The files
// of each start are kept once, beside the bank's tries, so two starts can be told apart path by path. Nothing here
// decides whether a try counts: a configuration whose tries began from several workspaces is said, wherever they are read.

/// <summary>`bank/&lt;exam&gt;/starts/&lt;start&gt;.json`: the files of one start, each by its sha256.</summary>
record StartFile(string Schema, string Start, SortedDictionary<string, string> Files)
{
    public const string SchemaName = "start/1";
}

/// <summary>One start of a configuration's current tries, with those tries' numbers.</summary>
record StartOfTries(string Start, List<int> Tries);

/// <summary>
/// A configuration whose current tries began from more than one workspace: the starts with their tries, the paths on
/// which they differ (null when a start's files were not kept), and the line that says so.
/// </summary>
record StartedDifferently(string Configuration, List<StartOfTries> Starts, List<string>? Paths, string Sentence);

/// <summary>The paths added, changed and removed from one start to another, each list cut at fifty with the count of the rest.</summary>
record StartDiffers(List<string> Added, List<string> Changed, List<string> Removed, int LeftOut = 0);

/// <summary>The starts of the current tries read once, for a report or a comparison: each configuration's starts, and those that began from several.</summary>
record StartsRead(string Root, string ExamId, Dictionary<string, List<string>> ByConfiguration, List<StartedDifferently> Spread)
{
    /// <summary>What differs between two configurations' starts, or why it cannot be said.</summary>
    public (StartDiffers? Differs, string? Why) Between(string key, string against)
    {
        var (a, b) = (ByConfiguration.GetValueOrDefault(key) ?? [], ByConfiguration.GetValueOrDefault(against) ?? []);
        if (a.Count > 1 || b.Count > 1) return (null, "a side's tries started from more than one workspace");
        return Starts.Between(Root, ExamId, b.FirstOrDefault(), a.FirstOrDefault());
    }
}

static class Starts
{
    /// <summary>The starts of these tries, read once.</summary>
    public static StartsRead Read(string root, Exam exam, IReadOnlyCollection<BankAttempt> current) => new(root, exam.Id,
        current.GroupBy(a => a.Configuration).ToDictionary(g => g.Key, g => g.Select(Of).OfType<string>().Distinct().ToList()), Spread(root, exam, current));

    const int MostPaths = 50;

    /// <summary>The files a checkout holds as committed (git ls-files), each with its size and sha256.</summary>
    public static Dictionary<string, (long Size, string Hash)> OfCheckout(string workDir)
    {
        var listed = Subprocess.Run("git", ["ls-files", "-z"], workDir);
        if (listed is not { Started: true, ExitCode: 0 }) throw new InvalidOperationException($"git ls-files: {listed.FirstStderrLine}");
        var files = new Dictionary<string, (long, string)>(StringComparer.Ordinal);
        foreach (var path in listed.Stdout.Split('\0', StringSplitOptions.RemoveEmptyEntries))
            if (new FileInfo(Path.Combine(workDir, path)) is { Exists: true } file)
                files[path] = (file.Length, Sha256(file.FullName));
        return files;
    }

    /// <summary>
    /// A task's compiled environment/ as its start: every file with its size and sha256, and the start as one hash of
    /// them. The relay's host directory, written into the compose file, is this machine's and not what the image is
    /// handed in any sense that differs between runs, so it is read as a fixed word.
    /// </summary>
    public static (string Start, Dictionary<string, (long Size, string Hash)> Files) OfContext(string environmentDir, string? relayDir)
    {
        var files = new Dictionary<string, (long, string)>(StringComparer.Ordinal);
        using var all = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (var (relative, full) in Tree.Files(environmentDir, new HashSet<string>()))
        {
            var bytes = File.ReadAllBytes(full);
            if (relayDir is not null && Path.GetFileName(relative).StartsWith("docker-compose", StringComparison.Ordinal))
                bytes = System.Text.Encoding.UTF8.GetBytes(File.ReadAllText(full).Replace(relayDir, "<relay>"));
            files[relative] = (bytes.LongLength, Convert.ToHexStringLower(SHA256.HashData(bytes)));
            all.AppendData(System.Text.Encoding.UTF8.GetBytes(relative + "\0"));
            all.AppendData(bytes);
            all.AppendData("\0"u8);
        }
        return ("sha256:" + Convert.ToHexStringLower(all.GetHashAndReset()), files);
    }

    /// <summary>Keep a start's files beside the bank, once: a configuration's tries share the file.</summary>
    public static void Keep(string root, string examId, string start, Dictionary<string, (long Size, string Hash)> files)
    {
        var file = Layout.Start(root, examId, start);
        if (File.Exists(file)) return;
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        Runner.WriteJson(file, new StartFile(StartFile.SchemaName, start, new SortedDictionary<string, string>(files.ToDictionary(f => f.Key, f => f.Value.Hash), StringComparer.Ordinal)));
    }

    public static StartFile? Read(string root, string examId, string start) =>
        Layout.Start(root, examId, start) is var file && File.Exists(file) ? Runner.ReadJson<StartFile>(file) : null;

    /// <summary>The start a try's manifests recorded, or null for a try from before starts were recorded through Harbor, or one lost before its start.</summary>
    public static string? Of(BankAttempt a) => a.Start;

    /// <summary>Each configuration whose current tries began from more than one workspace, in the exam's order.</summary>
    public static List<StartedDifferently> Spread(string root, Exam exam, IEnumerable<BankAttempt> current) =>
        current.GroupBy(a => a.Configuration).OrderBy(g => exam.Assistants.FindIndex(v => v.Id == g.Key)).Select(g =>
        {
            var starts = g.GroupBy(a => a.TryNumber).Select(t => (Try: t.Key, Start: t.Select(Of).FirstOrDefault(s => s is not null)))
                .Where(t => t.Start is not null).GroupBy(t => t.Start!).Select(s => new StartOfTries(s.Key, s.Select(t => t.Try).Order().ToList()))
                .OrderBy(s => s.Tries[0]).ToList();
            if (starts.Count < 2) return null;
            var kept = starts.Select(s => Read(root, exam.Id, s.Start)).ToList();
            List<string>? paths = kept.Any(k => k is null) ? null
                : kept.SelectMany(k => k!.Files.Keys).Distinct().Where(p => kept.Select(k => k!.Files.GetValueOrDefault(p)).Distinct().Count() > 1).Order(StringComparer.Ordinal).ToList();
            var name = exam.Axes.Of(g.Key) is { } c ? c.Name ?? c.Label : g.Key;
            var tries = starts.Sum(s => s.Tries.Count);
            var said = paths is null ? "the files of some were not kept"
                : paths.Count == 0 ? "the same files, kept differently"
                : $"{(paths.Count == 1 ? "1 path differs" : $"{paths.Count} paths differ")}: {string.Join(", ", Listed(paths, 3))}";
            return new StartedDifferently(g.Key, starts, paths, $"{name}: its {tries} tries started from {starts.Count} workspaces ({said})");
        }).OfType<StartedDifferently>().ToList();

    /// <summary>
    /// What differs from one start to the other, path by path, or why it cannot be said: a start not recorded or not
    /// kept, or a bare start against one through Harbor, which are different kinds of tree.
    /// </summary>
    public static (StartDiffers? Differs, string? Why) Between(string root, string examId, string? from, string? to)
    {
        if (from is null || to is null) return (null, "not recorded");
        if (from == to) return (new StartDiffers([], [], []), null);
        if (from.Split(':')[0] != to.Split(':')[0]) return (null, "one side ran bare and the other through Harbor, so their workspaces are not compared");
        if (Read(root, examId, from) is not { } a || Read(root, examId, to) is not { } b) return (null, "the files of a start were not kept");
        var added = b.Files.Keys.Where(p => !a.Files.ContainsKey(p)).ToList();
        var removed = a.Files.Keys.Where(p => !b.Files.ContainsKey(p)).ToList();
        var changed = a.Files.Keys.Where(p => b.Files.TryGetValue(p, out var h) && h != a.Files[p]).ToList();
        var leftOut = Math.Max(0, added.Count - MostPaths) + Math.Max(0, changed.Count - MostPaths) + Math.Max(0, removed.Count - MostPaths);
        return (new StartDiffers([.. added.Take(MostPaths)], [.. changed.Take(MostPaths)], [.. removed.Take(MostPaths)], leftOut), null);
    }

    static IEnumerable<string> Listed(List<string> paths, int most) =>
        paths.Count <= most ? paths : paths.Take(most).Append($"and {paths.Count - most} more");

    static string Sha256(string file) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(file)));
}
