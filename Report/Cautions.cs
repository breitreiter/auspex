namespace Auspex;

/// <summary>
/// A reason to read a number with care, in two forms (rule 5 of plans/reading-across-scenarios.md): Fact, short enough
/// for a page's header ("1 try · qwen-revised in toolshed"), and Sentence, the whole of it for an agent or the summary.
/// Kind says which it is; Address is the viewer's page of what it is about, where there is one. A page shows the fact and
/// never the sentence.
/// </summary>
record Caution(string Kind, string Fact, string Sentence)
{
    public string? Address { get; init; }

    /// <summary>How many tries it is about, which units, and the check it names (for a move of the standard, how it moved): what merging the cautions of one kind reads. In no file.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public int? Tries { get; init; }
    [System.Text.Json.Serialization.JsonIgnore] public List<string> Units { get; init; } = [];
    [System.Text.Json.Serialization.JsonIgnore] public string? Check { get; init; }
    /// <summary>
    /// For merging, where a kind has a reason the same for each unit: what this one is about, short (Each), and that reason (Why).
    /// Cautions of a kind that all share one Why are merged into one sentence that says it once (the walk of 2026-12-17, finding 9).
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore] public string? Each { get; init; }
    [System.Text.Json.Serialization.JsonIgnore] public string? Why { get; init; }

    public const string CheckErrored = "check_errored", AgentError = "agent_error", FailedIntegrity = "failed_integrity", StandardMoved = "standard_moved",
        Uncommitted = "uncommitted", Kept = "kept", OtherRunner = "other_runner", StartSpread = "start_spread",
        Apart = "apart", OneSide = "one_side", TooFew = "too_few", OtherComparisons = "other_comparisons", DiffersInSeveral = "differs_in_several";
}

/// <summary>Each kind of caution as a <see cref="Caution"/>: one place for the fact a page shows of it.</summary>
static class Cautions
{
    static string Tries(int n) => $"{n} {(n == 1 ? "try" : "tries")}";
    static string TryAt(Exam exam, string id) => $"/{exam.Id}/try/{id}";

    /// <summary>A unit's tries on its configuration's page.</summary>
    static string TriesOf(Exam exam, string key) => Scenarios.Split(key) is var (name, scenario)
        ? $"/{exam.Id}/configuration/{Uri.EscapeDataString(name)}" + (scenario is null ? "" : $"?scenario={Uri.EscapeDataString(scenario)}") + "#tries" : "";

    public static Caution Of(Exam exam, ErroredCheck e) =>
        new(Caution.CheckErrored, $"{e.Check} · {Tries(e.Tries)} out", "A check errored: " + e.Sentence) { Address = TryAt(exam, e.Try), Tries = e.Tries, Units = e.Configurations, Check = e.Check };

    public static Caution Of(Exam exam, AgentErrorTries a) =>
        new(Caution.AgentError, $"{Tries(a.Tries)} · {Scenarios.Said(a.Configuration)}", a.Sentence)
        {
            Address = a.Ids.Count == 1 ? TryAt(exam, a.Ids[0]) : TriesOf(exam, a.Configuration), Tries = a.Tries, Units = [a.Configuration],
            Each = $"{Scenarios.Said(a.Configuration)} ({string.Join(", ", a.Ids)})", Why = AgentErrorTries.Why,
        };

    public static Caution Of(StandardMove m) =>
        new(Caution.StandardMoved, $"{m.Check} {Moved(m.Kind)}", "The standard moved: " + m.Sentence) { Check = m.Kind };

    static string Moved(string kind) => kind == "narrowed" ? "no longer applies" : kind;

    public static Caution Of(Exam exam, UncommittedTries u) =>
        new(Caution.Uncommitted, $"{Tries(u.Tries.Count)} · {Scenarios.Said(u.Configuration)}", u.Sentence) { Address = TriesOf(exam, u.Configuration), Tries = u.Tries.Count, Units = [u.Configuration] };

    public static Caution Of(Exam exam, KeptTries k) =>
        new(Caution.Kept, $"{Tries(k.Tries.Count)} · {Scenarios.Said(k.Configuration)}", k.Sentence)
        {
            Address = TriesOf(exam, k.Configuration), Tries = k.Tries.Count, Units = [k.Configuration],
            Each = $"{(k.Tries.Count == 1 ? "try" : "tries")} {string.Join(", ", k.Tries)} of {Scenarios.Said(k.Configuration)}",
            Why = string.Join("; ", k.Entries.Select(e => Auspex.Kept.Said(e, ofConfiguration: false)).Distinct()),
        };

    public static Caution Of(Exam exam, OtherRunnerTries o) =>
        new(Caution.OtherRunner, $"{Tries(o.Tries.Count)} · {Scenarios.Said(o.Configuration)}", o.Sentence) { Address = TriesOf(exam, o.Configuration), Tries = o.Tries.Count, Units = [o.Configuration] };

    public static Caution Of(Exam exam, StartedDifferently s) =>
        new(Caution.StartSpread, Scenarios.Said(s.Configuration), $"Not all from one start: {s.Sentence}.") { Address = TriesOf(exam, s.Configuration), Units = [s.Configuration] };

    /// <summary>
    /// One caution a kind: several of a kind as one fact that holds at any count ("2 tries · qwen-revised in 2 scenarios",
    /// "5 checks added"), their sentences joined, and an address only where all share one. One alone is as it was.
    /// </summary>
    public static List<Caution> Merged(Exam exam, IEnumerable<Caution> cautions) => cautions.GroupBy(c => c.Kind).Select(g => g.Skip(1).Any() ? Merge(exam, g.ToList()) : g.First()).ToList();

    static Caution Merge(Exam exam, List<Caution> all)
    {
        var kind = all[0].Kind;
        var units = all.SelectMany(c => c.Units).Distinct().ToList();
        var names = units.Select(u => Scenarios.Split(u).Configuration).Distinct().ToList();
        var places = units.Select(u => Scenarios.Split(u).Scenario).OfType<string>().Distinct().ToList();
        var who = (names.Count == 1 ? names[0] : $"{names.Count} configurations") + (places.Count switch { 0 => "", 1 => $" in {places[0]}", var n => $" in {n} scenarios" });
        var tries = all.Sum(c => c.Tries ?? 0);
        // A reason the same for every unit is said once, after what each is about; otherwise each sentence whole, one after another.
        var each = string.Join("; ", all.Select(c => c.Each));
        var sentence = all.All(c => c.Each is not null) && all.Select(c => c.Why).Distinct().ToList() is [{ } why] ? kind switch
        {
            Caution.AgentError => $"In {Tries(tries)} the agent exited on an error of its own: {each}. {why}",
            Caution.Kept => $"These were made before a part of what they met changed, and are counted as the same thing: {each}. The part: {why}{(why.EndsWith('.') || why.EndsWith(".\"") ? "" : ".")}",
            _ => null,
        } : null;
        sentence ??= string.Join(" ", all.Select(c => c.Sentence.TrimEnd() is var t && (t.EndsWith('.') || t.EndsWith(')')) ? t : t + "."));
        var fact = kind switch
        {
            Caution.StandardMoved => all.Select(c => c.Check).Distinct().ToList() is [var one] ? $"{all.Count} checks {Moved(one!)}" : $"{all.Count} checks",
            Caution.CheckErrored => $"{all.Select(c => c.Check).Distinct().Count()} checks · {Tries(tries)} out",
            Caution.StartSpread => who,
            _ => $"{Tries(tries)} · {who}",
        };
        // One configuration's: its tries on its page, every scenario.
        var address = all.Select(c => c.Address).Distinct().ToList() is [{ } shared] ? shared : names.Count == 1 && units.Count > 0 ? $"/{exam.Id}/configuration/{Uri.EscapeDataString(names[0])}#tries" : null;
        return new Caution(kind, fact, sentence) { Address = address, Tries = tries, Units = units };
    }

    /// <summary>What an exam's report holds wherever its tries are read: every caution that is about tries, not about one comparison.</summary>
    public static List<Caution> Of(Exam exam, IEnumerable<ErroredCheck> errored, IEnumerable<AgentErrorTries> agentErrors, IEnumerable<UncommittedTries> uncommitted,
        IEnumerable<KeptTries> kept, IEnumerable<StartedDifferently> spread, IEnumerable<OtherRunnerTries> otherRunner, IEnumerable<StandardMove> moves) => Merged(exam,
        [.. moves.Select(Of), .. errored.Select(e => Of(exam, e)), .. agentErrors.Select(a => Of(exam, a)), .. uncommitted.Select(u => Of(exam, u)),
            .. kept.Select(k => Of(exam, k)), .. spread.Select(s => Of(exam, s)), .. otherRunner.Select(o => Of(exam, o))]);
}
