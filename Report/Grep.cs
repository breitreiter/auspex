using System.Text.RegularExpressions;

namespace Auspex;

/// <summary>One line that matched: where in which try, by the step's id (null for a written file's line, which has its path), and the line.</summary>
record GrepHit(string Try, string Configuration, string Stage, string? Step, string In, string? Tool, string? Kind, string? File, string Line);

/// <summary>A try that was searched, with how many of its lines matched. NoRecord says a stage of it left no trajectory, so no hit there says nothing.</summary>
record GrepTry(string Try, string Configuration, string State, bool Practice, int Hits, string? NoRecord = null);

/// <summary>`auspex grep --json`: what was asked, every try searched, and every hit.</summary>
record GrepAnswer(string Schema, string Exam, string Pattern, List<string> In, string? Kind, List<GrepTry> Searched, List<GrepHit> Hits)
{
    public const string SchemaName = "grep/1";
}

/// <summary>
/// One question asked of every try (project/plans/reading-tries.md, cut 4): a regular expression held to each line of
/// the record whole, never a page of it, so that "no try did" can be said. It answers with each hit's address and with
/// the tries that had none, since those are half of the answer. Nothing is graded and the exam is not edited: a question
/// worth keeping becomes a check.
/// </summary>
static class Grep
{
    public const string Command = "command", Result = "result", Said = "said", Answer = "answer", Wrote = "wrote";
    public static readonly string[] Places = [Command, Result, Said, Answer, Wrote];
    const int LineChars = 240;

    /// <summary>The tries a search reads when none is named: current, practice and lost. A stale try is searched when it is named.</summary>
    public static List<BankAttempt> Default(Exam exam, List<BankAttempt> bank) => bank.Where(a => !a.Orphaned && (a.Practice || a.Lost || Bank.Stale(exam, a) is null)).ToList();

    public static GrepAnswer Of(string root, Exam exam, List<BankAttempt> attempts, string pattern, List<string>? places, string? kind)
    {
        Regex regex;
        try { regex = new Regex(pattern, RegexOptions.CultureInvariant); }
        catch (ArgumentException e) { throw new AuspexException($"'{pattern}' is not a regular expression: {e.Message}"); }
        if (places?.FirstOrDefault(p => !Places.Contains(p)) is { } unknown) throw new AuspexException($"--in {unknown}: one or more of {string.Join(", ", Places)}, with commas between");
        if (kind is not null && !Ingest.KindNames.Contains(kind)) throw new AuspexException($"--kind {kind}: one of {string.Join(", ", Ingest.KindNames)}");
        // A kind is a kind of call, so with one and no place named, the calls are what is searched. The answer is among what was said.
        var within = places ?? (kind is not null ? [Command, Result] : [Command, Result, Said, Wrote]);

        var states = TryList.Of(root, exam, attempts.Select(a => a.Configuration).Distinct().ToList()).Tries.ToDictionary(t => t.Id);
        var hits = new List<GrepHit>();
        var searched = new List<GrepTry>();
        foreach (var ofTry in attempts.GroupBy(a => a.Try).OrderBy(g => exam.Assistants.FindIndex(v => v.Id == g.First().Configuration)).ThenBy(g => g.First().TryNumber).ThenBy(g => g.Key, StringComparer.Ordinal))
        {
            var before = hits.Count;
            string? noRecord = null;
            foreach (var a in ofTry.OrderBy(a => a.Entry.Stages!.IndexOf(a.Stage)))
            {
                var r = Reading.Of(root, exam, a);
                if (r.NoRecord is not null) { noRecord ??= $"{a.Stage}: {r.NoRecord}"; continue; }
                void Hold(string place, string? step, string? tool, string? toolKind, string? file, string text)
                {
                    foreach (var line in text.Split('\n'))
                        if (regex.Match(line) is { Success: true } m) hits.Add(new GrepHit(a.Try, a.Configuration, a.Stage, step, place, tool, toolKind, file, Around(line.TrimEnd('\r'), m)));
                }
                foreach (var s in r.Steps)
                {
                    if (s.Source == "agent" && (within.Contains(Said) || within.Contains(Answer) && s.Id == r.AnswerStep))
                        Hold(s.Id == r.AnswerStep ? Answer : Said, s.Id, null, null, null, s.Said);
                    foreach (var c in s.Calls.Where(c => kind is null || c.Kind == kind))
                    {
                        if (within.Contains(Command)) foreach (var text in Checks.Strings(c.Arguments)) Hold(Command, s.Id, c.Name, c.Kind, null, text);
                        if (within.Contains(Result) && c.Result is { } result) Hold(Result, s.Id, c.Name, c.Kind, null, result);
                    }
                }
                if (within.Contains(Wrote)) foreach (var f in r.Wrote ?? []) Hold(Wrote, null, null, null, f.Path, string.Join("\n", f.Lines));
            }
            var state = states.GetValueOrDefault(ofTry.Key);
            searched.Add(new GrepTry(ofTry.Key, ofTry.First().Configuration, state?.State ?? TryList.Stale, ofTry.First().Practice, hits.Count - before, noRecord));
        }
        return new GrepAnswer(GrepAnswer.SchemaName, exam.Id, pattern, within, kind, searched, hits);
    }

    /// <summary>The line, or the part of a long one around what matched, with how much of it is left out.</summary>
    static string Around(string line, Match m)
    {
        if (line.Length <= LineChars) return line;
        var from = Math.Max(0, Math.Min(m.Index - LineChars / 4, line.Length - LineChars));
        return $"{(from > 0 ? $"[+{from:N0} characters]…" : "")}{line.Substring(from, LineChars)}{(from + LineChars < line.Length ? $"…[+{line.Length - from - LineChars:N0} characters]" : "")}";
    }

    /// <summary>The answer as lines: one a hit, then in how many tries of each configuration, then the tries with none.</summary>
    public static IEnumerable<string> Lines(GrepAnswer answer)
    {
        foreach (var h in answer.Hits)
            yield return $"{h.Try}  {Scenarios.Said(h.Configuration)}  {h.Stage}{(h.Step is { } step ? $" step {step}" : "")}  {h.In}{(h.Tool is { } tool ? $" {tool}" : "")}{(h.File is { } file ? $" {file}" : "")}: {h.Line.Trim()}";
        var read = answer.Searched.Where(t => t.NoRecord is null).ToList();
        var with = read.Count(t => t.Hits > 0);
        yield return $"{Fold.Count(answer.Hits.Count, "line")} matched /{answer.Pattern}/ in {with} of {Fold.Tries(read.Count)} searched ({string.Join(", ", answer.In)}{(answer.Kind is { } kind ? $" of {kind} calls" : "")})";
        foreach (var c in read.GroupBy(t => t.Configuration))
        {
            var none = c.Where(t => t.Hits == 0).ToList();
            // Counted tries and the rest are different evidence, so a configuration searched in more than one state says each.
            var byState = c.GroupBy(t => t.State).ToList();
            var split = byState.Count > 1 ? $" ({string.Join(", ", byState.Select(g => $"{g.Key.Replace('_', ' ')} {g.Count(t => t.Hits > 0)} of {g.Count()}"))})" : "";
            yield return $"  {Scenarios.Said(c.Key)}: {c.Count(t => t.Hits > 0)} of {c.Count()}{split}{(none.Count > 0 ? $"; none in {string.Join(", ", none.Select(Named))}" : "")}";
        }
        foreach (var t in answer.Searched.Where(t => t.NoRecord is not null))
            yield return $"  not searched, so nothing is known of it: {Named(t)}, {Fold.Chars(t.NoRecord!, 160, $"auspex read {answer.Exam} {t.Try}")}";

        static string Named(GrepTry t) => t.State is TryList.Counted ? t.Try : $"{t.Try} ({(t.Practice && t.State == TryList.Lost ? "lost, practice" : t.State.Replace('_', ' '))})";
    }
}
