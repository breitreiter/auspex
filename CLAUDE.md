# Auspex — developer notes

Runner, grader and reporter of evals around nb (`../nb`). The intent is in
`project/brief.md`; the data model is `project/plans/whole-configurations.md`,
built slice by slice per `project/plans/whole-configurations-build.md`
(slices 0 to 4), `-build-5.md` (Scenarios), `-build-6.md` (Configurations
whole) and `-build-7.md` (how it lands, in rounds; each says what was built); where the project goes next is
`project/plans/remix.md`. Built and dropped plans are in `project/archive/`,
written in the earlier words, and so are `project/plans/axes.md` and
`axes-build.md` (the model before whole Configurations, which the files and
the statistics still descend from), `project/plans/on-disk-layout.md` and
`project/plans/exam-variant-attempt.md`.

## Build and test

```bash
dotnet build
dotnet test --no-build                 # both suites, auspex's and the viewer's (View/Auspex.View.Tests); the runner tests spawn nb per stage
dotnet bin/Debug/net10.0/auspex.dll list             # or: dotnet run -- list
```

Tests need nb built: `$NB_PATH`, else `../nb/bin/Debug/net10.0/nb` (build nb
with `dotnet build` in its repo; its Mock provider drives every test here).

## Bugs

File a bug as a GitHub issue (`gh issue create`), never as a file. The
notes on bugs filed before 2026-10-10, all fixed, are in `project/archive/`.
When planning a bug bash, start from the open issues (`gh issue list`).

## Topics

These notes hold what applies everywhere. Each topic below is its own file; read it before working there,
as `View/CLAUDE.md` is read before working in the viewer and `project/view/style-guide.md` before writing
text on one of its pages.

| before working on | read |
|---|---|
| a Try through Harbor: `Harbor/`, `Run/Harbor.cs`, `Ingest`, `Relay`, `Regrade`, `Interrupt`, a Fixture's `image`, a vendor's agent, podman, the gate, conformance | `project/dev/harbor.md` |
| grading: `Grade/`, `Exam/Judges.cs`, a Check spec, a role, a judge, a window, a verdict file | `project/dev/grading.md` |
| which Tries count: `Run/Bank.cs`, `Stop`, `Kept`, `Parts`, `Starts`, `Build`, `Snapshot`, `Uncommitted`, Practice, a Configuration's hash | `project/dev/bank.md` |
| a number or sentence of the report, `compare` or `coverage`: `Report/`, `stats.json`, `answer/6`, the Analysis | `project/dev/report.md` |
| nb run bare: `Run/Runner.cs`, `Run/Checkout.cs`, `GitFiles`, program templates, hooks, script Checks' environment, a runner, the oracle | `project/dev/running.md` |
| a refusal, a porting note, anything that reads what an earlier version made | `project/dev/history.md` |
| what a file holds in full, or an Exam or Fixture of this repository | `project/dev/structure.md` |

When a convention is added, it goes in the topic it belongs to; only what holds in every part of the code
goes here.

## Vocabulary

Fixed in `project/plans/whole-configurations.md` and `docs/configuration.md`. Use these
words in code, files, prose and the report, and no others for these things:

| word | one sentence |
|---|---|
| **exam** | One question, the stages that ask it and the checks that grade them, with what is under test declared as configurations. |
| **stage** | One prompt and one desired outcome, with its own answer key for the checks that apply to it, and any checks of its own. A Try's Stages run in order in one workspace. |
| **check** | One yes-or-no grading question asked of a finished stage, declared on the exam, a fixture or a stage (a stage carries the union). Where it is listed sets its role: `correctness`, `integrity`, `quality`, or in no list an observation. |
| **fixture** | The repository the work is done in and what "done" looks like in it; reused across exams. |
| **scenario** | Where a Try runs: a Fixture and the Stages asked there. An Exam's Stages are grouped into its Scenarios, every Configuration runs in every one, and nothing is compared along them. An Exam with `fixture` and `stages` at the top has one, which has no name. |
| **configuration** | What a try ran as, whole and under a name its author gives: who does the work, the parameters it sets, the files it lays. One made `from` another says only what it changes. Each is compared with the one the exam names as its `baseline`. Its identity is what it resolves to, by content. The exam runs the ones it names, each in every Scenario. |
| **label** | A key and a value on a Configuration, for finding it: stored, printed, filtered on, never interpreted. In no hash, no hook, no template and no Check. |
| **try** | One Configuration in one Scenario, run once through every Stage of that Scenario, with the evidence. Several per configuration, because the agent is stochastic. |
| **attempt** | One stage of one try (`bank/<exam>/tries/<try id>/stages/<i>-<stage>/`). |
| **bank** | Every try of an exam, whenever it was made. What one `auspex run` did, when, on what machine and at what versions, is a **log entry** (`log/<id>/`): a record, never a grouping a person reads results by. |
| **prediction** | One statement written before the tries are made: run this configuration, and this will change. Its lines are **changes**, each a check or a metric and a direction. It replaced "claim" (the user, 2026-11-25); "candidate" and "treatment" are not words here. |

**A term of art is capitalized** (the user, 2026-12-06). Where a word in
running text means the Auspex concept, write it with a capital: an Exam, a
Stage, a Check, a Fixture, an Axis, a Value, a Configuration, a Try, an
Attempt, the Bank, a Log Entry, a Label, a Prediction, a Scenario, and the terms defined
since the table (Practice, the Stop, a Start, a Snapshot, Orphaned, Stale,
Kept, an Analysis). The same word in its general English sense stays lowercase: "one
more try at the build", "a look at the file", "the value of a variable". So
a capital tells the reader which is meant, and a term nobody has defined
for them stands out as one to look up. It holds for docs, plans, the report,
messages to the user and what Claude writes in a conversation. A literal is
never changed: a command, a flag, a path, a file or field name, an
identifier, a quoted line of output (`run --practice`, `tries` in `exam.json`,
`bank/<exam>/`). Text written before this is lowercase and is brought over
when it is next edited, not in one sweep, so a file may be mixed for a
while; the rest of this file is.

**Earlier words are refused, not used.** Axis, Value and Live (until 2026-12-07), and variant, suite, arm and
batch before them, are old words; so is proctor, this project's name until 2026-11-28. What each became, what
is refused for it and which files still say it is `project/dev/history.md`. **Auspex's casing** (the user,
2026-11-29): in running text it is Auspex, a proper noun; it is lowercase "auspex" only in the logo lockup
beside the mark, and wherever it is literal (a command, a path, a URL, a file name, an identifier). The CLI's
own messages still say auspex in lowercase.

**Paid Tries on this machine.** `tern-docs` has 72 paid tries in the bank of this machine: a change under
`exams/tern-docs/` or `fixtures/tern-shop/` beyond a definition file or a README outdates or stales them.

## Structure

One project, one executable, no library split. The root holds the entry point
and the project files; the source sits in one directory per pipeline stage,
in the order the verbs run them. Every file is one concern. This is the index;
what each file holds in full, and each Exam and Fixture, is
`project/dev/structure.md`.

| file | holds |
|---|---|
| `Program.cs` | flag parsing, verb dispatch, `AuspexException`; proctor 0.3's flags refused |
| `Verbs.cs` | one method per verb; which configurations `--configuration`, `--label`, `--scenario` select |
| `Exam/Layout.cs` | paths and file names, nothing else |
| `Exam/Exam.cs` | `auspex.json` and `exam.json`: records, loading, validation (`Problem`), hashes, the earlier shape refused |
| `Exam/Scenarios.cs` | Scenarios, and the one place a unit's key is split and joined |
| `Exam/Parts.cs` | a Try's record of parts (`met.json`), what moved between two |
| `Exam/Fixture.cs` | `fixture.json`: source, checks, expect, the image and its services |
| `Exam/EnvFile.cs` | the user's env file, loaded before any verb |
| `Exam/JsonShape.cs` | a wrong-shaped file said in the author's words |
| `Exam/Judges.cs` | `auspex.json`'s `judges` block |
| `Exam/Tree.cs` | a directory's files and their content hash; `Tree.Litter` |
| `Exam/Configuration.cs` | `configurations`: as written, resolved (`Whole`), as a unit per Scenario; `Says`, `Differs`, `When` |
| `Exam/Built.cs` | `built.json`, written by `build` |
| `Exam/Predictions.cs` | `predictions/<name>.json` and their pins |
| `Exam/Kept.cs` | `kept.json`, written by `keep` and `build` |
| `Exam/Retired.cs` | `retired.json`, written by `retire` |
| `Run/Stop.cs` | the Stop (exit 3) |
| `Run/Making.cs` | the lock a run holds on each Configuration it makes |
| `Run/Runner.cs` | `run`: standing, Tries made whole, the Log Entry, nb as a subprocess, a Try through Harbor |
| `Run/Starts.cs` | where a Try started (`start/1`) |
| `Run/Snapshot.cs` | the run's Snapshot under `refs/auspex/` |
| `Run/Uncommitted.cs` | what a Try meets that git does not hold |
| `Run/OtherRunner.cs` | Tries made under another `--runner` |
| `Run/GitFiles.cs` | files and tree parameters from a git revision |
| `Run/Build.cs` | `build`, and keeping by measurement |
| `Run/Bank.cs` | the Bank: entries, Attempts, current and Stale, missing, selection |
| `Run/Harbor.cs` | one Try's Harbor job |
| `Run/Relay.cs` | the relay's host end |
| `Run/Ingest.cs` | a Harbor trial into Attempts, and `core.json` |
| `Run/Checkout.cs` | the work directory: checkout, diff, restore |
| `Run/Interrupt.cs` | Ctrl-C around a Harbor trial |
| `Run/Regrade.cs` | Harbor's regrade |
| `Run/Subprocess.cs` | the one process helper |
| `Harbor/Compile.cs` | a Try as a Harbor task; `Outdated` |
| `Harbor/*.py` | nb, the oracle, Qwen Code and the relay on Harbor's side, embedded |
| `Grade/Transcript.cs` | a transcript or trajectory into the windows Checks read |
| `Grade/Checks.cs` | the built-in vocabulary and the script contract |
| `Grade/Window.cs` | what a model Check sees |
| `Grade/Judge.cs` | `JudgeClient`, `decide`, `judge`, verdict files |
| `Grade/Standard.cs` | grades over time, `when`, not yet graded, `Moves` |
| `Grade/Grade.cs` | Checks over an Attempt into `checks.json` |
| `Grade/CheckTrial.cs` | `auspex check` |
| `Grade/Quote.cs` | where a quote sits in a text |
| `Publish/Publish.cs` | `publish` |
| `Setup/*.cs` | `auspex setup` and `--check` |
| `Report/Results.cs`, `Stamp.cs` | `results.jsonl`, the report's stamp |
| `Report/Tries.cs` | a Configuration's Tries as the unit; Mann–Whitney, `MinP` |
| `Report/Configurations.cs` | the report (`configurations/7`) and `Compare` |
| `Report/PredictionOutcomes.cs` | how a Prediction came out |
| `Report/Errored.cs`, `AgentErrors.cs` | errored correctness Checks; vendor agent errors |
| `Report/Cautions.cs` | a caution as a fact for a page's header and a sentence, one a kind |
| `Report/Analysis.cs` | the Analysis: read, checked, stamped |
| `Report/Answers.cs` | `compare` and `coverage` (`answer/6`) |
| `Report/TryList.cs` | `tries` (`tries/1`): every Try of the Bank in a line |
| `Report/Reading.cs` | `read` (`read/1`): a Try's Stage as a page, and whole as JSON |
| `Report/Grep.cs` | `grep` (`grep/1`): one regular expression held to every Try's record, whole |
| `Report/Fold.cs` | how a long text is cut, each cut saying what it leaves out |
| `exams/` | Auspex's own Exams, `runners/` among them |
| `fixtures/` | the repositories Stages run in |
| `Auspex.Tests/` | xunit, flat; `TestRepo` has the helpers |
| `docs/` | user-facing guides beyond the README |
| `skills/` | `auspex-exam`, `auspex-answers`, `auspex-analysis`, `auspex-reading` |
| `View/` | the viewer, its own project; its notes are `View/CLAUDE.md` |
| `project/` | the brief, plans, learnings, `todo.md`, `archive/`; these notes' topics in `dev/` |

The directories are for reading, not for namespaces: everything is
`namespace Auspex` (the viewer is `Auspex.View`). The data directories `exams/`, `fixtures/`,
`bank/`, `log/`, `exams-seen/` and `reports/` are lowercase and excluded from compilation in
`Auspex.csproj`.

## Conventions and gotchas

- **A unit is one string inside the code and two names everywhere else** (slices 5 and 6, 2026-12-07). One
  Configuration in one Scenario is a `Configuration` record (`Name`, `Scenario`, `Whole`), and its `Key`, which is
  `Assistant.Id` and what the Bank and the report group by, is `scenario=<id>,<name>` (the name alone in an Exam
  with one Scenario). Anything new that writes a key to a file, prints one, or takes one from a person goes through
  `Scenarios` (`Split`, `Unit`, `Said`, `FileName`, `Json`, `Reader`): a string that starts `scenario=` in a file or a
  message is a bug. A manifest, a Log Entry and `kept.json` are split on writing and joined on reading
  (`Runner.InFile`, `LoadEntry`, `ReadManifest`); reports and answers are split by `Scenarios.Json` as they are
  serialized, so the records in memory, which the viewer reads, still hold the one key. A Configuration's hash is
  its own and covers no Scenario. Not done: `--scenario` on `list` and `publish`; a Prediction across Scenarios; the
  viewer's table by Scenario (slice 7).
- **A label can change nothing a Try meets** (slice 6). Nothing new may read `Whole.Labels` to compute, to branch
  or to hand to a script: `Labels.Matches` for selecting and the report's `LabelCounts` are the only readers. What
  two Configurations differ in is read from their definitions (`ConfigurationSet.Differs`) and from their starts,
  never from labels. `Says` is the derived description, shown wherever a Configuration is named.
- **`from` is how a Configuration is written, never what it is** (slice 6). The chain is resolved once at load
  (`ConfigurationSet.Load` into `Whole`: who field by field, `set` name by name with `null` taking one back, `files`
  in chain order, labels key by key), and the hash, the record of parts, the hooks and the compiled task read the
  `Whole`. `from` is read again only by `build`, for its base. It never says what to compare with: that is the Exam's
  baseline.
- **An Exam has exactly one baseline** (the user, 2026-12-09; `project/plans/whole-configurations-build-7.md`).
  `baseline` in `exam.json` names one Configuration: the current standard, however the author defines it, the one to
  beat (`Exam.Baseline`). Every other Configuration is compared with it by default, whatever the two differ in: the
  report's comparisons (`stats.json` names it), `compare`'s default and `compare --label`, a
  Prediction's `against`, the viewer's rows (`ExamPage.AgainstOf`). An Exam that names none compares nothing by
  default; there is no fallback to `from`. It is one field on the Exam and never a flag on a Configuration, so two
  cannot be written. It is in no part of a Try's record, so changing it stales nothing. A retired Configuration
  cannot be the baseline (`Exam.Load`), and `retire` refuses the baseline; `--anyway` does nothing now.
- **`failed` is infrastructure; a bad transcript is `completed`.** A hook that
  exits non-zero or an nb startup error (exit 1, no `result` trailer) marks the
  stage's attempt failed with a reason, and a failed stage loses its try: nothing
  more of it runs, none of it counts, and the next `run` makes another, whole.
  A transcript whose exit reason is `max_tool_calls` is completed; grading
  decides what it means. On a chained exam a stopped stage ends the try and
  the stages after it are `skipped`; the try still counts.
- **Every number is computed once, in `Report/Configurations.cs` and `Report/Tries.cs`.**
  `summary.md` and the viewer format; they never compute. If a number looks
  wrong, fix it in `stats.json` first. The unit is the try: each gives the
  correctness checks it held, of all that apply in its configuration, the
  quality checks it held where any is asked, and what it cost (tool calls,
  tokens, time). There is no HTML page: the viewer (`View/`) is.
- **Version and changelog.** `<Version>` in `Auspex.csproj` is what
  `--version` prints and `versions.auspex` records. Before 1.0 a minor bump
  is a breaking change to the layout, a file format or the vocabulary, and
  `CHANGELOG.md` says what broke and what still reads the old form; bump
  both in the same change.
- **The machine's config is never committed.** `exams/auspex.json` and
  `exams/nb.json` are gitignored; `*.example.json` beside them are the
  committed, host-neutral forms (`${LLM_GATEWAY}`, `${LLM_GATEWAY_KEY}`), and
  `run` says to copy them when the machine's own file is missing. The tests read
  `nb.example.json` for its Mock providers, so keep those in it.
- **Labels are the consumer's; Auspex has no tags.** `labels` on an exam
  or a fixture is a key with one or more string values that Auspex
  stores, prints, filters on (`list --label k[=glob]`) and records on every
  `results.jsonl` row, never interprets; the fixture's sit under the exam's,
  key by key. A stage has none (refused: "the exam's, not a stage's"), so a
  per-stage kind is lost with tasks; `exams/nb-changes/README.md` keeps its
  in a table. A `tags` field is reported as removed.
  Whether an exam is judged is `Exam.Judged`, derived from a check naming
  `judge` or `decide` (`Checks.AsksAModel`), not declared.
- **Setup takes keys and nothing else** (the user, 2026-12-12: it exists so that a coding agent never handles a
  key, and nobody builds agent evals without one). The agent writes `exams/auspex.json` and `exams/nb.json` and
  names a secret as `${VAR}`; `auspex setup` asks a person for each variable set nowhere, keeps it in the env file
  and tries it. Until then it was a Spectre wizard of providers and jobs with a catalogue (`providers.json`), a
  record of choices (`exams/setup.json`) and a sandbox brief (`exams/sandbox-plan.md`): all deleted, the plan and
  mockups in `project/archive/setup/`; nothing reads the two files it left on a machine. A gateway needs no kind of
  its own: it is an address and a variable. Nothing new in setup may write a config entry or choose a model.
  **Every variable is a secret** (the review of 2026-12-12): asked for unseen, never printed, and taken out of
  whatever a provider or the network says back, once, in `KeyCheck.RunAsync`, before anything is cut; nothing new
  may print a resolved value or a host a variable made up, or redact after excerpting.
- **Built to be built on** (`project/plans/remix.md`, 2026-11-27). Other people's code stands beside Auspex: it reads
  the files and calls the commands. Four rules keep what is built ready for that, before anything is promised: a new
  file a person or a program may read carries a schema name and number (`answer/6`, `configurations/7`); a new verb can give
  its answer as JSON and says what its exit codes mean; nothing new under `exams/` or `fixtures/` means something on
  this machine only (that belongs in `auspex.json`); and no new branch on `harbor.engine` outside `Run/Harbor.cs`,
  `Harbor/Compile.cs` and `Exam/Exam.cs`'s `HarborConfig`. The one engine is rootless podman on Arch and Ubuntu.
  Docker was taken out on 2026-12-01 (the git tag `docker-in-core`, its guide `project/archive/docker.md`), and macOS
  is not run. A log entry that names no engine was made on Docker, which was the default then (`ResolvedHarbor`).
- **The runner tests are slow** (nb takes ~2 s to start per stage); filter them
  out while iterating on anything else: `--filter 'FullyQualifiedName!~RunnerTests'`.
