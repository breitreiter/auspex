using System.Text.Json;

namespace Auspex;

/// <summary>
/// What `auspex build` measured of one configuration in one scenario: the paths its starting workspace adds, changes and
/// removes against the one it was made from, under the hashes the two had and the base the build stood on. For one made
/// from nothing, From is null and Changed lists the paths two builds of it disagreed on.
/// </summary>
record BuiltEntry(string Configuration, string? Scenario, string Hash, string? From, string? FromHash, string Base, List<string> Added, List<string> Changed, List<string> Removed, string At);

/// <summary>The file: its schema name and number, and an entry for each configuration in each scenario last built.</summary>
record BuiltFile(string Schema, List<BuiltEntry> Built);

/// <summary>
/// exams/&lt;exam&gt;/built.json (`built/1`), written by `auspex build` and nothing else: the measured difference between
/// each configuration and the one it was made from, so that wherever a configuration is named it can be said what it did
/// to the starting workspace (plans/whole-configurations.md, "It is never opaque"). Committed with the exam and in no
/// hash. An entry holds while the two configurations and the base are what they were (<see cref="Stand"/>). Whether
/// anyone read a change against the configuration's note is recorded nowhere, on purpose.
/// </summary>
static class Built
{
    public const string Schema = "built/1";

    public static string FileOf(Exam exam) => Path.Combine(exam.Dir, Layout.BuiltFile);

    public static List<BuiltEntry> Load(Exam exam)
    {
        var file = FileOf(exam);
        if (!File.Exists(file)) return [];
        try
        {
            return JsonSerializer.Deserialize<BuiltFile>(File.ReadAllText(file), Exam.JsonOptions) is { Schema: Schema, Built: { } built } ? built
                : throw new AuspexException($"{file}: not the file `auspex build` writes ({Schema}); delete it and build again");
        }
        catch (JsonException e)
        {
            throw new AuspexException($"{file}: not JSON ({e.Message.Split(" Path:")[0]})");
        }
    }

    /// <summary>A build's changes laid over what the file held: an entry for each unit built, the others as they were.</summary>
    public static void Save(Exam exam, IEnumerable<ConfigurationChange> changes)
    {
        var entries = Load(exam).ToDictionary(e => Scenarios.Unit(e.Configuration, e.Scenario));
        var at = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'");
        foreach (var c in changes.Where(c => c.NotBuilt is null))
        {
            var (name, scenario) = Scenarios.Split(c.Configuration);
            List<string> Paths(string change) => c.Paths.Where(p => p.Change == change).Select(p => p.Path).ToList();
            var entry = new BuiltEntry(name, scenario, c.Hash, c.From is null ? null : Scenarios.Split(c.From).Configuration, c.FromHash, c.Base, Paths("added"), Paths("changed"), Paths("removed"), at);
            // Measured again and found the same, an entry keeps its date: no date moves in a committed file with nothing changed.
            if (!(entries.TryGetValue(c.Configuration, out var held) && Same(held, entry))) entries[c.Configuration] = entry;
        }
        var order = exam.Configurations.Units.Select(u => u.Key).ToList();
        var kept = entries.Where(e => order.Contains(e.Key)).OrderBy(e => order.IndexOf(e.Key)).Select(e => e.Value).ToList();
        if (kept.Count == 0) File.Delete(FileOf(exam));
        else Runner.WriteJson(FileOf(exam), new BuiltFile(Schema, kept));
    }

    static bool Same(BuiltEntry a, BuiltEntry b) => (a.Hash, a.From, a.FromHash, a.Base) == (b.Hash, b.From, b.FromHash, b.Base)
        && a.Added.SequenceEqual(b.Added) && a.Changed.SequenceEqual(b.Changed) && a.Removed.SequenceEqual(b.Removed);

    /// <summary>The entries that hold today, by unit: the configuration, the one it was made from and the base are what they were when it was built.</summary>
    public static Dictionary<string, BuiltEntry> Stand(Exam exam)
    {
        var standing = new Dictionary<string, BuiltEntry>();
        foreach (var e in Load(exam))
            if (exam.Configurations.Of(Scenarios.Unit(e.Configuration, e.Scenario)) is { } c && c.Hash == e.Hash && c.Whole.From == e.From
                && (e.From is null || exam.Configurations.Wholes[e.From].Hash == e.FromHash) && Build.BaseHash(exam, c) == e.Base)
                standing[c.Key] = e;
        return standing;
    }

    /// <summary>A measured change in a few words: "adds 2 paths, changes 1", or that nothing differs.</summary>
    public static string Said(BuiltEntry e)
    {
        if (e.From is null) return e.Changed.Count == 0 ? "two builds of it agree" : $"{Count(e.Changed.Count)} not the same in two builds of it";
        var parts = new[] { (e.Added, "adds"), (e.Changed, "changes"), (e.Removed, "removes") }.Where(p => p.Item1.Count > 0).Select(p => $"{p.Item2} {Count(p.Item1.Count)}").ToList();
        return parts.Count == 0 ? $"the same starting workspace as {e.From}" : $"{string.Join(", ", parts)} against {e.From}";
        static string Count(int n) => n == 1 ? "1 path" : $"{n} paths";
    }
}
