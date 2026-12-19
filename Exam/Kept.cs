using System.Text.Json;

namespace Auspex;

/// <summary>
/// One answer to the stop (slice 4 of plans/whole-configurations-build.md): for this part, a record that holds Then
/// matches an exam that holds Now. By is `word` (the author's, with the reason) or `measurement` (`auspex build`). A
/// part that was not there has no Then, one that is gone no Now. Stage is set for the `stages` part of an exam whose
/// stages are not chained: the entry is about that one stage, and Then and Now are its hashes. Configuration is set when
/// the entry is about one configuration's tries only (its key): a measurement always is, since the start built was that
/// configuration's, and so is a word given with --configuration or --value. With none, it is about every configuration.
/// </summary>
record KeptEntry(string Part, string? Then, string? Now, string By, string Reason, string Date, string? Stage = null, string? Configuration = null, string? Scenario = null);

/// <summary>The file: its schema name and number, and the entries in the order they were written.</summary>
record KeptFile(string Schema, List<KeptEntry> Kept);

/// <summary>
/// What `auspex keep --json` answers (`keep/1`): the entries it wrote, how many tries count again for them, and how many
/// of the tries it was about are still stale by another part.
/// </summary>
record KeepAnswer(string Schema, string Exam, string File, string Part, List<KeptEntry> Wrote, int Tries, int StillStale)
{
    public const string SchemaName = "keep/1";
}

/// <summary>The current tries of a configuration that match only through kept entries, with those entries and the sentence that travels with them.</summary>
record KeptTries(string Configuration, List<int> Tries, List<KeptEntry> Entries, string Sentence);

/// <summary>
/// exams/&lt;exam&gt;/kept.json (`kept/1`): what the author, or a measurement, said is the same thing after a part moved.
/// Written by `auspex keep`, committed with the exam and in no hash, beside retired.json. An entry changes one thing: a
/// try whose record holds its Then is matched against an exam that holds its Now. Entries chain. Nothing is deleted, and
/// every report and comparison that reads a try matched this way says so (<see cref="Of"/>).
/// </summary>
static class Kept
{
    public const string Schema = "kept/1";
    public const string Word = "word", Measurement = "measurement";

    public static string FileOf(Exam exam) => Path.Combine(exam.Dir, Layout.KeptFile);

    /// <summary>The entries; none when there is no file.</summary>
    public static List<KeptEntry> Load(Exam exam)
    {
        var file = FileOf(exam);
        if (!File.Exists(file)) return [];
        try
        {
            var read = JsonSerializer.Deserialize<KeptFile>(File.ReadAllText(file), Exam.JsonOptions);
            return read is { Schema: Schema, Kept: { } kept } && kept.All(k => k is { Part: not null, By: Word or Measurement, Reason: not null, Date: not null }) ? Read(exam, kept)
                : throw new AuspexException($"{file}: not the file `auspex keep` writes; it holds {{\"schema\": \"{Schema}\", \"kept\": [{{\"part\", \"then\", \"now\", \"by\", \"reason\", \"date\"}}]}}");
        }
        catch (JsonException e)
        {
            throw new AuspexException($"{file}: not JSON ({e.Message.Split(" Path:")[0]})");
        }
    }

    /// <summary>Written whole; with nothing kept the file goes.</summary>
    public static void Save(Exam exam, List<KeptEntry> kept)
    {
        if (kept.Count == 0) File.Delete(FileOf(exam));
        else Runner.WriteJson(FileOf(exam), new KeptFile(Schema, kept.Select(k => k.Configuration is { } key && Scenarios.Split(key) is (var configuration, { } scenario)
            ? k with { Configuration = configuration, Scenario = scenario } : k).ToList()));
    }

    /// <summary>An entry about one configuration names its scenario beside it in the file, and holds the two as one key here (<see cref="Scenarios"/>).</summary>
    static List<KeptEntry> Read(Exam exam, List<KeptEntry> kept)
    {
        if (kept.All(k => k.Configuration is null)) return kept;
        var read = Scenarios.Reader(exam);
        return kept.Select(k => k.Configuration is null ? k : k with { Configuration = read(k.Configuration, k.Scenario), Scenario = null }).ToList();
    }

    /// <summary>
    /// The entries that carry a part from one value to another, in order: none when the two are one, null when nothing
    /// kept joins them. Entries chain, so a record two edits back is matched when each edit was kept.
    /// </summary>
    public static List<KeptEntry>? Through(IReadOnlyList<KeptEntry>? kept, string part, string? stage, string? then, string? now)
    {
        if (then == now) return [];
        if (kept is null || kept.Count == 0) return null;
        var of = kept.Where(k => k.Part == part && k.Stage == stage).ToList();
        var reached = new Dictionary<string, List<KeptEntry>> { [then ?? None] = [] };
        var queue = new Queue<string?>([then]);
        while (queue.Count > 0)
        {
            var at = queue.Dequeue();
            foreach (var k in of.Where(k => k.Then == at && !reached.ContainsKey(k.Now ?? None)))
            {
                reached[k.Now ?? None] = [.. reached[at ?? None], k];
                if (k.Now == now) return reached[k.Now ?? None];
                queue.Enqueue(k.Now);
            }
        }
        return null;
    }
    const string None = "\0none";

    /// <summary>The entries that do nothing now: no configuration of the exam holds, for the entry's part, a value its Now leads to.</summary>
    public static List<KeptEntry> Idle(Exam exam) =>
        exam.Kept.Where(k => !exam.Assistants.Where(a => k.Configuration is null || k.Configuration == a.Id).Select(a => (Kept: exam.KeptFor(a.Id!), Now: exam.MetOf(a.Id!))).Any(x =>
            k.Stage is not null ? x.Now.Stages.FirstOrDefault(s => s.Id == k.Stage) is { } s && Through(x.Kept, k.Part, k.Stage, k.Now, s.Hash) is not null
                : Through(x.Kept, k.Part, null, k.Now, x.Now.Parts.GetValueOrDefault(k.Part)) is not null)).ToList();

    /// <summary>An entry as a line says it: the part (and the stage), who said so, when and why.</summary>
    /// <summary>An entry as a clause; without the configuration it is about where the sentence has named it already.</summary>
    public static string Said(KeptEntry k, bool ofConfiguration = true) =>
        $"{k.Part}{(k.Stage is null ? "" : $" ({k.Stage})")}{(k.Configuration is null || !ofConfiguration ? "" : $" of {Scenarios.Said(k.Configuration)}")}, {(k.By == Word ? $"on the author's word, {k.Date}: \"{k.Reason}\"" : $"by measurement, {k.Date}: {k.Reason}")}";

    /// <summary>The current tries that match only through kept entries, by configuration, in the exam's order.</summary>
    public static List<KeptTries> Of(Exam exam, IEnumerable<BankAttempt> current) =>
        current.Where(a => a.Met is not null && exam.Assistants.Any(v => v.Id == a.Configuration)).DistinctBy(a => a.Try)
            .Select(a => (a, Entries: Parts.Through(a.Met!, exam.MetOf(a.Configuration), exam.KeptFor(a.Configuration)))).Where(x => x.Entries.Count > 0)
            .GroupBy(x => x.a.Configuration).OrderBy(g => exam.Assistants.FindIndex(v => v.Id == g.Key)).Select(g =>
            {
                var tries = g.Select(x => x.a.TryNumber).Distinct().Order().ToList();
                var entries = g.SelectMany(x => x.Entries).Distinct().ToList();
                var name = exam.Configurations.Of(g.Key) is { } c ? c.Said : g.Key;
                return new KeptTries(g.Key, tries, entries,
                    $"{(tries.Count == 1 ? "Try" : "Tries")} {string.Join(", ", tries)} of {name} {(tries.Count == 1 ? "was" : "were")} made before a part of what {(tries.Count == 1 ? "it" : "they")} met changed, "
                    + $"and {(tries.Count == 1 ? "is" : "are")} counted as the same thing: {string.Join("; ", entries.Select(e => Said(e)))}.");
            }).ToList();
}
