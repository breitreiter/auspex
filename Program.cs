namespace Auspex;

static class Program
{
    const string Usage = """
        usage: auspex <verb> [args] [--root <dir>]

          list [exam]            validate; the exam's scenarios, its configurations with what each says and the labels
                                 they carry, and per configuration in each scenario its current tries against those wanted
          run <exam>             make the tries the exam lacks: of every configuration not retired, in every scenario, or of
                                 those --configuration, --label and --scenario narrow it to. A try that was lost or never finished is made again, whole.
                                 Stops (exit 3) when a configuration's every try no longer matches what the exam is now, and
                                 asks which it is: a new thing, the same thing (keep), or a reason to start over (--start-over)
          keep <exam> --part <part> --reason "..."  say that a part that moved is the same thing: the tries stale by it
                                 count again, on your word, and every report and comparison that reads them says so. Kept
                                 in exams/<exam>/kept.json; commit it. Exit 1 when no try is stale by that part
          build <exam>           nothing run and no model: build the starting workspace of each configuration in each
                                 scenario and say what it changes against the one it was made from; one made from nothing
                                 is built twice. Kept in exams/<exam>/built.json; --configuration for one with its text
          grade <exam>           run the checks over every stage of every current try; a model check's verdict is kept beside it
          tries <exam>           every try in the exam's bank, one line each: counted, not counted, not graded, stale, lost
                                 or practice, and why; what it held, its turns, calls by kind, tokens and cost, and the
                                 checks it did not pass. Where a reader starts. --json: as tries/1, observations included
          read <exam> <try>[/<stage>]  a try's stages as pages to read: each step with what the agent said, its calls and
                                 their results, then what it wrote, the checks that did not pass and the answer whole.
                                 Long text is cut, and every cut says how much it leaves out; --step N prints one step
                                 whole. A try is named by its id or the end of it. With no try and --only <part>, that
                                 part of every try. --json: as read/1, the record whole and nothing cut
          grep <exam> <regex>    hold a regular expression to every line of the record of the tries, whole: current,
                                 practice and lost tries, or those --try names. One line a hit, with its try, stage and
                                 step; then in how many tries of each configuration, and the tries with none. Nothing
                                 is graded and exam.json is not edited. --in and --kind narrow it; --json: as grep/1
          check <exam> <check>   ask one check, as exam.json has it now, of the tries already made, and grade nothing: for
                                 trying a new or edited check before `grade`. A script that needs the workspace is not
                                 run for a try through Harbor; one that says "reads": "record" is. --json: as check/1
          report <exam>          write reports/<exam>/explore/: results.jsonl, stats.json and summary.md, stamped with what they were built from
          compare <exam> <configuration> [<other>]  as JSON (answer/6): one configuration against another, the other
                                 defaulting to the exam's "baseline"; scenario by scenario and read as one,
                                 what the two say differently, what was not run, when the tries were made and what
                                 so few could have shown. With --label <key=value> in place of a name: each
                                 configuration so labelled against the baseline, as a list of answers
          coverage <exam>        as JSON: every configuration in every scenario with the tries it has
          predict <exam> [name]  pin a prediction (exams/<exam>/predictions/<name>.json), recording the checks it was made
                                 under (when it was made is its own "written", required); run does this for a prediction
                                 whose configuration it is about to make tries of. The report says how each change it expects came out
          retire <exam> [configuration]  retire a named configuration with --reason "..." (kept in
                                 exams/<exam>/retired.json; commit it), or bring one back with --bring-back; with no
                                 configuration, list the retired. Nothing is deleted: `run` makes no new tries of it.
                                 The exam's baseline is refused: name another first
          analysis <exam>        check the exam's Analysis (exams/<exam>/analysis.md, an agent's account of it in Markdown):
                                 every address it cites names something the exam and its bank hold, every quote is in
                                 the step it cites, the lead is short. Writes nothing; exit 1 with something to fix.
                                 With --stamp --by "<harness>, <model>" [--with "<name>"], and nothing to fix, writes
                                 analysis.json: the byline, and what each cited comparison read, so a page can say what moved
          publish <exam> --dir <directory>  the exam as a viewer reads it, as a root of its own: its definition, fixtures,
                                 current tries' evidence and grades, this machine taken out of the records. A key's
                                 shape, or text auspex.json's publish.refuse names, refuses it (exit 1). Stops (exit 3)
                                 as run does, when a named configuration's every try no longer matches
          setup [NAME...]        ask for each variable this machine's config names and nothing sets (a key unseen), keep it
                                 in your env file and try it; a NAME is asked for again. Writes a first config where there is none

        A try is current while every part of what it met is as it is today; one made before a part moved is stale, listed
        and never counted. A configuration is whole and named in exam.json; each is compared with the one the exam names as its "baseline". run commits the exam,
        its fixtures and its runner as they are on disk under refs/auspex/<exam>/<log id> when the root is a git
        repository; tries made while some of those files are not committed are marked, and left out by publish.

        --root <dir>          the repository root holding exams/ (default: current directory)
        --config <file>       list, run, grade: this machine's config in place of exams/auspex.json
        --label <k[=glob]>    list: only exams carrying the label, or the label with a matching value (repeatable).
                              run, build, grade, report, keep, compare: only the configurations carrying it
        --nb <path>           the nb binary (default: exams/auspex.json nb.path, else PATH)
        --runner <script>     the script that runs nb (default: the exam's nb.runner); none runs nb bare
        --configuration <name>  only the configuration of this name (repeatable: each one named); without it or --label, run makes every
                              configuration not retired, in every scenario
        --scenario <id>       only this scenario, in an exam that has several; a configuration is otherwise run,
                              graded and read in every one
        --against <name>      compare: the configuration to compare with, as a second name does
        --as-of <time>        compare, coverage: the answer as it stood then (a date, or a UTC time as an answer gives it)
        --judge <a=b>         grade: compare judge b against judge a on the checks that name a; writes b's verdicts beside, never into checks.json (repeatable)
        --rejudge             grade, check: call the judges again instead of reusing the verdict files
        --try <id>            check: only this try, by its id (repeatable); grep: the same, by its id or the end of it
        --linked              check: only the tries the check's why links to
        --reason <text>       retire: why, kept with the mark; keep: why it is the same thing, kept with the entry
        --part <part>         keep: the part that moved, as the stop names it (hook.try.setup, fixture.source, lays, ...)
        --start-over          run: make the tries though every earlier one no longer matches; those stay, left out
        --jobs <n>            run: make n tries of a configuration at once, for nb run bare (default 1); its hooks stay
                              around all of them, and tries through Harbor are made one at a time
        --bring-back          retire: undo it
        --uncommitted         run: accepted and does nothing; run no longer stops for uncommitted files (goes in the next version)
        --practice            run: a practice try of each configuration asked for, to be read: nothing stops it, and it is never counted
                              (graded, listed by list, in no report, comparison or prediction)
                              publish: take the practice tries too, marked as such by their log entries
        --anyway              retire: does nothing now; the refusal it passed went when comparisons moved to the baseline
        --stamp               analysis: write analysis.json when nothing is to fix; needs --by
        --by <text>           analysis --stamp: the harness and model that wrote this edition ("Claude Code, claude-fable-5-2")
        --with <name>         analysis --stamp: a person who changed what it says (repeatable); kept from the last stamp
                              when not given, and --with "" takes the names off
        --in <places>         grep: where to look, with commas between: command (a call's arguments), result, said (what
                              the agent said, its answer included), answer, wrote (the lines its diff added).
                              Default: command, result, said, wrote
        --kind <kind>         grep: only calls of this kind (shell, read, edit, mcp, ...); alone, their commands and results
        --step <n>            read: only this step of the stage, by its id, whole
        --only <part>         read: only this part of the page: steps, wrote, checks or answer
        --json                tries: as tries/1; read: as read/1; grep: as grep/1; analysis: as analysis-check/1; list: as list/2, each exam's scenarios, configurations and labels; retire: as retire/1, what was done
                              and what is retired now; publish: as publish/1; keep: as keep/1
        --dir <directory>     publish: where the published root is written; it may hold other published exams
        --version             print auspex's version (see CHANGELOG.md for what changed between versions)
        --check               setup: what the config names, what is set and where each key is used, plain lines for an agent; asks nothing; exit 1 on a problem
        --probe               setup --check: try every key by listing the models it reaches (no tokens)
        """;

    /// <summary>Flags and a verb of the earlier shape, each refused with what stands in its place.</summary>
    const string NoArms = "--arm went with arms: what is under test is the configurations an exam names. Narrow with --configuration <name> or --label <key=value>",
        NoValue = "--value went with axes: a configuration is whole and has a name. Narrow with --configuration <name>, or with --label <key=value> for every configuration carrying a label",
        NoWithin = "--within went with axes: a comparison is two configurations, made in each scenario. Hold it to one with --scenario <id>",
        NoResume = "there is no resume: `auspex run <exam>` makes the tries each configuration lacks, and a try a run lost is made again whole",
        NoTasks = "--tasks went with tasks: an exam is one job of stages, and a stage is never run alone",
        NoFriction = "friction went in 0.9.0, with `auspex friction` and --reader: where an agent struggled is asked by Checks. Read the tries, then write a Check for what you saw (docs/configuration.md, \"Suggested Checks: where an agent struggled\"), and try it over the tries already made with `auspex check <exam> <check>`",
        NoLive = "`baseline` and --live went with arms, and nothing is live now: a configuration is compared with the one exam.json names as \"baseline\", or with the one named (`auspex compare <exam> <one> <other>`)";

    const string NoTo = "publish --to <viewer> is not built yet: `auspex publish <exam> --dir <directory>` writes the published root as files";

    /// <summary>
    /// `auspex &lt;verb&gt; --help`: the verb's own entry of the usage and the flags that name it, cut from <see cref="Usage"/>
    /// so the two never disagree. Null for a word that is not a verb there.
    /// </summary>
    /// <summary>A line of a flag's entry without the flag itself: its first line starts with the flag, then two spaces or more.</summary>
    static string Described(string line, bool first) =>
        (first && line.TrimStart().IndexOf("  ", StringComparison.Ordinal) is var gap and >= 0 ? line.TrimStart()[gap..] : line).TrimStart();

    /// <summary>The verbs a flag's description opens with: `run:`, `setup --check:`, `list, run, grade:`.</summary>
    const string VerbsSaid = @"^((?:[a-z]+(?: --[\w-]+)?)(?:, [a-z]+(?: --[\w-]+)?)*):";

    internal static string? HelpFor(string verb)
    {
        var lines = Usage.Split('\n');
        // An entry is its first line and the lines indented under it.
        static List<string> Entry(string[] lines, int at) =>
            [lines[at], .. lines.Skip(at + 1).TakeWhile(l => l.Length > 2 && l.StartsWith("                      ", StringComparison.Ordinal))];
        var start = Array.FindIndex(lines, l => System.Text.RegularExpressions.Regex.IsMatch(l, $@"^  {System.Text.RegularExpressions.Regex.Escape(verb)}(\s|$)"));
        if (start < 0) return null;
        var flags = lines.Select((l, i) => (l, i)).Where(x => x.l.StartsWith("--", StringComparison.Ordinal) || x.l.TrimStart().StartsWith("--", StringComparison.Ordinal) && x.l.Length - x.l.TrimStart().Length < 4)
            .Select(x => Entry(lines, x.i)).ToList();
        // A flag that names no verb before a colon is for the verbs its own words name (--configuration: "run makes every").
        var general = flags.Where(e => !e.Any(l => l.Split("; ").Any(d => System.Text.RegularExpressions.Regex.IsMatch(Described(d, l == e[0]), VerbsSaid)))
            && System.Text.RegularExpressions.Regex.IsMatch(string.Join(" ", e)[e[0].TrimStart().IndexOf(' ')..], $@"\b{System.Text.RegularExpressions.Regex.Escape(verb)}\b")).ToList();
        flags = flags.Where(e => Says(e, verb)).ToList();
        var help = new System.Text.StringBuilder($"usage: auspex {verb} [args] [--root <dir>]\n\n").AppendJoin('\n', Entry(lines, start)).Append('\n');
        if (flags.Count > 0) help.Append("\nflags:\n").AppendJoin('\n', flags.SelectMany(e => e)).Append('\n');
        if (general.Count > 0) help.Append("\nalso:\n").AppendJoin('\n', general.SelectMany(e => e)).Append('\n');
        return help.Append("\nauspex --help lists every verb and flag.").ToString();

        // A flag's entry is about a verb where one of its descriptions opens with the verb: after the flag, after "; ", or on a line of its own.
        static bool Says(List<string> entry, string verb) =>
            entry.Select((l, i) => Described(l, i == 0))
                .SelectMany(l => l.Split("; ")).Any(d => System.Text.RegularExpressions.Regex.Match(d.TrimStart(), VerbsSaid) is { Success: true } m
                    && m.Groups[1].Value.Split(", ").Any(v => v.Split(' ')[0] == verb));
    }

    static int Main(string[] args)
    {
        var root = Directory.GetCurrentDirectory();
        string? nbPath = null, runner = null, configFile = null, against = null, asOf = null, reason = null, dir = null, part = null, by = null;
        List<string>? with = null, tries = null;
        var linked = false;
        var stamp = false;
        var (bringBack, anyway, uncommitted, practice, startOver) = (false, false, false, false, false);
        var json = false;
        string? step = null, only = null, kind = null;
        List<string>? places = null;
        var jobs = 1;
        List<string>? labels = null, judges = null;
        var rejudge = false;
        var check = false;
        var probe = false;
        var positional = new List<string>();
        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--root" when i + 1 < args.Length: root = Path.GetFullPath(args[++i]); break;
                case "--nb" when i + 1 < args.Length: nbPath = args[++i]; break;
                case "--config" when i + 1 < args.Length: configFile = args[++i]; break;
                case "--runner" when i + 1 < args.Length: runner = args[++i]; break;
                case "--arm": return Fail(NoArms);
                case "--live": return Fail(NoLive);
                case "--tasks": return Fail(NoTasks);
                case "--value": return Fail(NoValue);
                case "--configuration" when i + 1 < args.Length: (Verbs.ConfigurationNames ??= []).Add(args[++i]); break;
                case "--scenario" when i + 1 < args.Length: Verbs.ScenarioName = args[++i]; break;
                case "--against" when i + 1 < args.Length: against = args[++i]; break;
                case "--within": return Fail(NoWithin);
                case "--as-of" when i + 1 < args.Length: asOf = args[++i]; break;
                case "--label" when i + 1 < args.Length: (labels ??= []).Add(args[++i]); break;
                case "--judge" when i + 1 < args.Length: (judges ??= []).Add(args[++i]); break;
                case "--dir" when i + 1 < args.Length: dir = args[++i]; break;
                case "--to": return Fail(NoTo);
                case "--reason" when i + 1 < args.Length: reason = args[++i]; break;
                case "--bring-back": bringBack = true; break;
                case "--anyway": anyway = true; break;
                case "--uncommitted": uncommitted = true; break;
                case "--practice": practice = true; break;
                case "--start-over": startOver = true; break;
                case "--jobs" when i + 1 < args.Length:
                    if (!int.TryParse(args[++i], out jobs) || jobs < 1) return Fail($"--jobs takes a whole number of 1 or more, not '{args[i]}'");
                    break;
                case "--part" when i + 1 < args.Length: part = args[++i]; break;
                case "--try" when i + 1 < args.Length: (tries ??= []).Add(args[++i]); break;
                case "--linked": linked = true; break;
                case "--json": json = true; break;
                case "--step" when i + 1 < args.Length: step = args[++i]; break;
                case "--in" when i + 1 < args.Length: (places ??= []).AddRange(args[++i].Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)); break;
                case "--kind" when i + 1 < args.Length: kind = args[++i]; break;
                case "--only" when i + 1 < args.Length: only = args[++i]; break;
                case "--stamp": stamp = true; break;
                case "--by" when i + 1 < args.Length: by = args[++i]; break;
                case "--with" when i + 1 < args.Length: (with ??= []).Add(args[++i]); break;
                case "--rejudge": rejudge = true; break;
                case "--reader": return Fail(NoFriction);
                case "--check": check = true; break;
                case "--probe": probe = true; break;
                case "-h" or "--help": Console.WriteLine(positional.Count > 0 && HelpFor(positional[0]) is { } own ? own : Usage); return 0;
                case "--version": Console.WriteLine($"auspex {Runner.AuspexVersion}"); return 0;
                case var flag when flag.StartsWith("--"): Console.Error.WriteLine($"unknown flag {flag}"); Console.Error.WriteLine(Usage); return 1;
                default: positional.Add(args[i]); break;
            }
        }
        if (positional.Count == 0) { Console.Error.WriteLine(Usage); return 1; }
        // On list a label finds exams; on every other verb, the configurations that carry it.
        if (positional[0] != "list") Verbs.LabelFilters = labels;

        try
        {
            if (EnvFile.LeftBehind() is { } left) throw new AuspexException($"{left} is {EnvFile.DefaultPath()} now: move it");
            EnvFile.Load(EnvFile.DefaultPath());
            // Every variable took the new prefix at once and no old name is read, so one still set would be silently ignored.
            if (Environment.GetEnvironmentVariables().Keys.Cast<string>().Where(k => k.StartsWith("PROCTOR_", StringComparison.Ordinal)).Order().FirstOrDefault() is { } old)
                throw new AuspexException($"{old} is set: every PROCTOR_ variable is AUSPEX_ now, so set AUSPEX_{old["PROCTOR_".Length..]} and unset this one");
            return (positional[0], positional.Skip(1).ToList()) switch
            {
                ("list", var rest) => Verbs.List(root, rest.FirstOrDefault(), labels, configFile, json),
                ("run", [var exam]) => Verbs.Run(root, exam, nbPath, runner, configFile, uncommitted, practice, startOver, jobs),
                ("build", [var exam]) => Verbs.Build(root, exam, nbPath, runner, configFile),
                ("compare", [var exam, var one, var other]) => Verbs.Compare(root, exam, one, other, asOf),
                ("compare", [var exam, var one]) => Verbs.Compare(root, exam, one, against, asOf),
                ("compare", [var exam]) => Verbs.Compare(root, exam, null, against, asOf),
                ("coverage", [var exam]) => Verbs.Coverage(root, exam, asOf),
                ("predict", [var exam]) => Verbs.Predict(root, exam, null),
                ("predict", [var exam, var prediction]) => Verbs.Predict(root, exam, prediction),
                ("grade", [var exam]) => Verbs.Grade(root, exam, judges, rejudge, configFile),
                ("tries", [var exam]) => Verbs.Tries(root, exam, json),
                ("read", [var exam]) => Verbs.Read(root, exam, null, step, only, json),
                ("read", [var exam, var which]) => Verbs.Read(root, exam, which, step, only, json),
                ("grep", [var exam, var pattern]) => Verbs.Grep(root, exam, pattern, places, kind, tries, json),
                ("check", [var exam, var name]) => Verbs.Check(root, exam, name, tries, linked, rejudge, json, configFile),
                ("friction", _) => Fail(NoFriction),
                ("report", [var exam]) => Verbs.Report(root, exam),
                ("baseline", _) => Fail(NoLive),
                ("resume", _) => Fail(NoResume),
                ("retire", [var exam]) => Verbs.Retire(root, exam, null, reason, bringBack, json, anyway),
                ("retire", [var exam, var configuration]) => Verbs.Retire(root, exam, configuration, reason, bringBack, json, anyway),
                ("keep", [var exam]) => Verbs.Keep(root, exam, part, reason, json),
                ("analysis", [var exam]) => Verbs.Analysis(root, exam, stamp, by, with, json),
                ("publish", [var exam]) => Verbs.Publish(root, exam, dir, json, configFile, practice),
                ("setup", var names) => Verbs.Setup(root, check, probe, names),
                _ => Fail(Usage),
            };
        }
        catch (AuspexException e)
        {
            return Fail(e.Message);
        }
        catch (AuspexInterrupted e)
        {
            Console.Error.WriteLine(e.Message);
            return 130;
        }
        catch (AuspexStop e)
        {
            // Stopped, and the author is asked: not a failure, and nothing was made or written.
            Console.Error.WriteLine(e.Message);
            return 3;
        }
    }

    static int Fail(string message)
    {
        Console.Error.WriteLine(message);
        return 1;
    }
}

/// <summary>A user-facing failure: the message is the whole story, no stack trace.</summary>
sealed class AuspexException(string message) : Exception(message);
