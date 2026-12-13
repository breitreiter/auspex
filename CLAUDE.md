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

**Axis, Value and Live are old words** (slice 6 of whole configurations,
2026-12-07), like variant, suite, arm and batch before them. An Exam is
Stages (grouped into Scenarios) and Configurations, each whole. `axes`,
`exclude`, `live`, `{{axis.<name>}}`, `--value` and `--within` are refused
with what each becomes, since 0.4 to 0.6 were public; `AUSPEX_AXIS_*` is
not set. A Try filed under a key of that time (`docs=none,assistant=sonnet`)
is read as the Configuration that lists the key under `was`
(`Scenarios.Reader`). Nothing is Live: what a Configuration is compared
with is the Exam's baseline (below), or the second name given.

**There is one shape** (slice 7 of `axes-build.md`, 2026-11-27). Tasks as files, variants, bundles, `live.json`, `--variant`,
`--tasks`, `auspex live`, the continuation of an interrupted run, and the
report of variants side by side went then; `Exam.Load` refuses the earlier
shape and says what each part becomes, and `docs/porting-from-suites.md` is
the map. "Variant" is an old word now, like suite, arm and batch before it.

**A refusal is written for someone coming from `master`** (proctor 0.3:
suites, arms, tasks as files, `hooks.arm` and `hooks.sample`, `grading.pass`,
`{{arm}}`, `{{sample}}`, `{{task}}`, `--arm`, `baseline`, `resume`), who is
everyone outside this branch. A form that only ever existed on this branch
(`variants/`, `hooks.variant`, `--variant`, `auspex live`) gets none.

**The names kept for the rename are gone** (2026-11-28, layer 1 of stage 2 in
`project/plans/rename-to-auspex.md`). In `manifest.json`, `entry.json`,
`results.jsonl`, `stats.json` and `friction.json` (`friction/4`) a
configuration's name is `configuration` and a stage is `stage`; a manifest's
`place` is the stage's place in its try;
a log entry's `stage_hashes` is each stage it ran with its own hash (the job's hash in an entry from before 2026-12-05).
`AUSPEX_STAGE`, `AUSPEX_STAGE_JSON` and `{{stage}}` hold a stage. In code a
stage is a `StageDef` (`Exam.Stages`) and one stage of one try a
`BankAttempt`. Nothing reads the earlier field names: no compatibility layer
is kept for tries made on this branch (the user, 2026-11-28), since everyone
else is on `master`. A try's number among its configuration's is `try_number` in those files,
`AUSPEX_TRY_NUMBER` and `{{try_number}}` (`try` in a manifest was already
the try's id), and how many tries an exam wants of each named configuration
is `tries` in `exam.json`; `stats.json` still calls a try's number `n`. Who does the work in a
configuration is an `Assistant` (`ConfigurationSet.AssistantOf`), whose `Id`
is the unit's key: the Configuration in one Scenario.

**The project was proctor until 2026-11-28** (stage 2 of the same plan, whose
"Done" section says what each layer did). The code is `namespace Auspex` and
builds `auspex.dll` (the viewer, which alone held the name before, is
`Auspex.View` and `auspex-view.dll`); every variable is `AUSPEX_*`; the
machine's files are `exams/auspex.json`, `.auspex/` and `~/.config/auspex/env`;
containers and images are `auspex-…`; the skills are `skills/auspex-exam` and
`skills/auspex-answers`; messages and docs use the new name. **Its casing**
(the user, 2026-11-29): in running text it is Auspex, a proper noun; it is
lowercase "auspex" only in the logo lockup beside the mark, and wherever it
is literal (a command, a path, a URL, a file name, an identifier). The CLI's
own messages still say auspex in lowercase. No old name is read:
a `PROCTOR_` variable, `exams/proctor.json` or `~/.config/proctor/env` left
in place is refused with its new name. The repository on GitHub and this
directory took the name the same day; GitHub redirects the old URL. `exam-authoring`,
the last Exam that still said proctor, was retired on 2026-12-11 (below).
`agent-onboarding` was pinned again on
2026-11-28, at a revision after the rename, and says Auspex. Records keep the
old name: `project/archive/`, `project/learnings/`, `project/view/`, most of
`project/plans/`, past CHANGELOG entries, captured fixtures and the
published reports. "proctor 0.3" is what `master` was before the merge.

**Attempts made by an earlier version** (log entries with no stages, no try
ids, or the earlier field names, `LogEntry.Earlier`) stay on disk and are read by nothing: `Bank.Entries`
skips them, `list` counts them (`Bank.Earlier`), and the viewer lists them
at `/{exam}/earlier` so their transcripts can still be opened. `tern-docs`
has 72 paid tries in the bank of this machine: a change under
`exams/tern-docs/` or `fixtures/tern-shop/` beyond a definition file or a
README outdates or stales them.

**The freeze** of `project/plans/bank.md` was closed on 2026-12-11 as met by the Stop
(`project/todo.md`). Its back-fill, a new or
changed script Check graded over Tries already made through Harbor, is
`Run/Regrade.cs` (2026-12-11).

## Structure

One project, one executable, no library split. The root holds the entry point
and the project files; the source sits in one directory per pipeline stage,
in the order the verbs run them. Every file is one concern:

| file | holds |
|---|---|
| `Program.cs` | flag parsing and verb dispatch; `AuspexException` is a user-facing failure; what proctor 0.3 had and this has not (`--arm`, `--tasks`, `--live`, `baseline`, `resume`) refused with what replaces each |
| `Verbs.cs` | one method per verb: `list`, `run`, `build`, `grade`, `check`, `friction`, `report`, `compare`, `coverage`, `predict`, `analysis`, `retire`, `keep`, `publish`; which configurations `--configuration`, `--label` and `--scenario` select (`Verbs.Selected`, `ForRun`); `list --json` (`list/2`); the earlier report moved aside |
| `Exam/Layout.cs` | paths and file names, nothing else |
| `Exam/Exam.cs` | `auspex.json` (the host binary and its config, `HarborConfig`), `exam.json` (attempts, stages, the `nb` block with the runner and mounts, hooks, grading), the program template: records, loading, validation (`Problem` = file, field, message); the earlier shape refused with what each part becomes; the merged check set and expect block per stage; the stages of a unit's scenario (`StagesOf`); the exam's hash and each stage's own hash; `axes` and `exclude` refused with what each becomes |
| `Exam/Scenarios.cs` | an Exam's `scenarios` (`project/plans/whole-configurations-build-5.md`): each a Fixture and its Stages, expanded at load into what the rest of the code reads until slice 6, a reserved Axis named `scenario`, first, with each Stage applying where it holds its own. So a unit's key inside is `scenario=<id>,<the Configuration's key>` and no file or answer carries it: `Split` and `Unit` are the two that know, `Reader` reads a key from a file (with its `scenario`, or a key from before Scenarios by the one term whose Axis is gone and whose Value is a Scenario's id), `Json` writes a report or an answer with the two apart, `Tell` gives a script `AUSPEX_CONFIGURATION` and `AUSPEX_SCENARIO`; the refusals of a Value's `fixture` and a Stage's `when` |
| `Exam/Parts.cs` | a try's record of parts (`met.json`, `met/1`): each part of what it met by name (`who`, `sets`, `lays`, `fixture.*`, `program`, the hooks, `chained`, `limits`, `oracle`, `nb.*`, `stages`), today's for a configuration (`Parts.Of`, cached as `Exam.MetOf`), what moved between two (`Parts.Moved`) said by name (`Parts.Describe`) |
| `Exam/Fixture.cs` | `fixtures/<id>/fixture.json`: source, checks, default expect, the image with its services, the names that resolve beside them (`image.hosts`) and what they hand the checks (`FixtureCollect`); the source-tree hash |
| `Exam/EnvFile.cs` | the user's env file (`~/.config/auspex/env`, `%LOCALAPPDATA%\auspex\env` on Windows, or `AUSPEX_ENV_FILE`): `NAME=value` lines `Program.Main` loads into the process environment before any verb, the real environment winning, so every `${VAR}` resolver and child process sees them |
| `Exam/JsonShape.cs` | a hand-written file of the wrong shape said in the author's words (`JsonShape.Said`): what is expected at the field and what is there, never a .NET type; malformed JSON with its line and column |
| `Exam/Judges.cs` | `auspex.json`'s `judges` block: an endpoint per name by wire shape (`systemone`, `chat`), key resolution, which judge a check gets |
| `Exam/Tree.cs` | a directory's files minus excluded names, and their content hash (fixtures and a value's files); `Tree.Litter`, the tool caches (`__pycache__`, `.pytest_cache`, …) no walk, hash or compile copy ever takes, since git ignores them and they differ by machine |
| `Exam/Configuration.cs` | an exam's `configurations` in `exam.json` (`project/plans/whole-configurations.md`): each as written (`ConfigurationDef`: who does the work, `set`, `files`, `from`, `note`, `why`, `labels`, `was`), resolved along its chain of `from` (`Whole`, with the hash that is its identity), and as a unit in each Scenario (`Configuration`: `Name`, `Scenario`, `Key`); the refusals; parameters (`ConfigurationSet.Params`) and the files a configuration lays over the checkout (`Overlays`); who does the work (`AssistantOf`); what one says in words (`Says`) and what two say differently (`Differs`); a check's `when` (`When`: `configuration` or `scenario`) |
| `Exam/Built.cs` | `exams/<exam>/built.json` (`built/1`), written by `build` and nothing else: for each configuration in each scenario, the paths its starting workspace adds, changes and removes against the one it was made `from` (for one made from nothing, the paths two builds of it disagree on); what holds today (`Built.Stand`). Committed with the exam and in no hash. Whether anyone read a change against the configuration's note is recorded nowhere, on purpose |
| `Exam/Predictions.cs` | `exams/<exam>/predictions/<name>.json`: one configuration of the exam, what it is compared with (`against`, or the exam's baseline), and the changes expected, each a check or a metric (`held`, `flagged_steps`, `tool_calls`, `tokens`, `duration`) with `more` or `less`; validation; when it was made (`written`, its author's, required: a date or a time in UTC); the pin (`Predictions.Stamp`: each stage's standard when Auspex first saw it, set once). Committed with the exam and in no hash |
| `Exam/Kept.cs` | `exams/<exam>/kept.json` (`kept/1`), written by `auspex keep` (the author's word, with a reason) and by `auspex build` (measurement): for a part of what a try met, a record that holds `then` matches an exam that holds `now`, for every configuration or for the one it names; entries chain (`Kept.Through`); the current tries matched only so, with the sentence that travels with them (`Kept.Of`); entries that no longer apply (`Kept.Idle`). Committed with the exam and in no hash |
| `Run/Stop.cs` | the stop: what `run` and `publish` say, and exit 3 (`AuspexStop`), when a configuration asked for has tries and none matches what the exam is now (`Stop.Of`): the parts that moved with the tries by configuration, and the three answers |
| `Exam/Retired.cs` | `exams/<exam>/retired.json`: the configurations retired, each with its reason and date (`auspex retire`, `--bring-back`). Committed with the exam and in no hash. Nothing is deleted: `run` makes no new tries of one (`Verbs.ForRun`) and the main lists leave it out; the exam's baseline is refused; `retire --json` answers as `retire/1` (`RetireAnswer`) |
| `Run/Runner.cs` | `run`: where each configuration stands (`Standing`), then the tries it lacks made, each whole: every applicable stage in one workspace, restored between stages unless chained; a lost try made again under the next number, never continued; the log entry (`log/<id>/entry.json`), `exams-seen/` and each stage's manifest, hooks, nb as a subprocess, a try through Harbor |
| `Run/Starts.cs` | where a try started (`start/1`): a checkout's committed files (`Starts.OfCheckout`) or a task's compiled `environment/` as one hash (`Starts.OfContext`, the relay's host directory read as a fixed word), each start's files kept once in `bank/<exam>/starts/`, the configurations whose current tries began from several (`Starts.Spread`), what differs between two (`Starts.Between`); `build` lists files through it too |
| `Run/Snapshot.cs` | the run's snapshot: the exam's directory, its fixtures and its runner as they are on disk, committed under `refs/auspex/<exam>/<log id>` with an index of its own (`GIT_INDEX_FILE`), ignored files taken, `Tree.Litter` and `source.exclude` not; none outside a repository |
| `Run/Uncommitted.cs` | whether what a try meets is committed to git: the files of an exam's directory and its fixtures' that HEAD does not hold as they are (`Uncommitted.Files`: changed, staged, never added or ignored; outside a repository, the directories), what `run` says when it stops, and a configuration's tries made anyway with the sentence that travels with them (`Uncommitted.Of`) |
| `Run/OtherRunner.cs` | a configuration's current tries whose run had another runner in effect than the exam named (`--runner`, `none` included), with the sentence that travels with them (`OtherRunner.Of`): `--runner` is a condition of a run and no part of the record (the user, 2026-12-06), so it is said in `list`, the report (`stats.json` `other_runner`) and every comparison's cautions |
| `Run/GitFiles.cs` | a value's files or a tree parameter from a git revision: cloned once under `.auspex/files/<rev>`, a `paths` subset copied to `<rev>-<hash>` (`GitFiles.Fetch`); a path the revision lacks stops the run |
| `Run/Build.cs` | `build`: the starting workspace of each configuration in each scenario, with the setup hooks and nothing run, held against the one it was made `from` (`ConfigurationChange`); one made from nothing built twice, and the paths the two disagree on left out of every change made from it; the same thing by measurement (`Build.Measure`): a configuration's stale tries held against the workspace built now, and the `kept.json` entries when it is the one they began from |
| `Run/Bank.cs` | an exam's bank: the log entries of this shape (`Bank.Entries`; the earlier ones only counted, `Bank.Earlier`), each stage of each try (`Bank.Of`) with its try's record of parts, current or stale by what moved, part by part (`Bank.Stale`), the tries a configuration lacks (`Bank.Missing`), the selection `--value` and `--configuration` narrow (`Bank.Select`) |
| `Harbor/Compile.cs` | a configuration's try as a Harbor task whose steps are its stages (`instruction.md`, `task.toml`, the image, the verifier per step), or as a plain task when it is one stage with an answer sheet (`Plain`), and its job file; whether a compiled script check is still the check as it is now (`Outdated`) |
| `Harbor/nb_agent.py` | nb as a Harbor agent: uploads the stage's program and nb's config, runs nb on stdin; embedded, compiled into `log/<id>/harbor/agents/` (Python, not compiled into Auspex) |
| `Harbor/oracle_user.py` | the oracle as Harbor's simulated user, on the host: sends the task over the ACP bridge (`acpx`), judges each finished turn with the host's `nb --judge`, answers from the sheet, writes `oracle-user.json`; embedded and compiled like `nb_agent.py` with its template (`oracle_user.j2`) when nb through Harbor meets a stage with an answer sheet |
| `Harbor/qwen_code_agent.py` | Harbor's Qwen Code agent with its per-trial network install replaced by a check that the image holds the pin; embedded and compiled like `nb_agent.py` |
| `Run/Harbor.cs` | one try's Harbor job: `uv tool run harbor@<pin>` with a seven-day `--exclude-newer` cooldown on everything it resolves, telemetry off, the key in its environment only; nb's layer image from its publish |
| `Run/Relay.cs` | the relay's host end (`HostRelay`): for each port of this machine a run's agents reach, a unix socket in the user's runtime directory passed to `127.0.0.1:<port>`; what the log entry records of it (`ResolvedRelay`) |
| `Harbor/relay.py` | the relay's container end, compiled into a task as the service `auspex-relay`: serves each port at the agent's `localhost` and passes every connection to the mounted socket; embedded like `nb_agent.py` |
| `Run/Ingest.cs` | a Harbor trial into a stage's attempt, and the counted core (`core.json`) from the ATIF trajectory |
| `Run/Checkout.cs` | the work directory: materialise the fixture, collect the diff, restore both for a regrade |
| `Run/Interrupt.cs` | Ctrl-C or SIGTERM while a Harbor trial runs (`Interrupt`, held by `HarborRun.Trial` and nowhere else): a token that ends Harbor, then `HarborRun.TearDown`, then `AuspexInterrupted` and exit 130; a second signal exits at once |
| `Run/Regrade.cs` | Harbor's regrade, and the one place that knows it: which Tries through Harbor hold a script Check that is neither the one their verifier ran nor the one their last regrade ran (`Regrade.Needed`), and one Try graded again in Harbor's verifier with no agent started (`Regrade.Try`): today's task compiled under the name the trial recorded, `harbor jobs regrade` over the Try's kept job, each Stage's output filed in the Attempt's `regraded/`, the task and `regrade.json` (`regrade/1`) in the Try's `regrade/` |
| `Run/Subprocess.cs` | the one process helper: hooks, nb, Harbor, script checks, git; an optional timeout |
| `Grade/Transcript.cs` | nb JSONL, or a Harbor attempt's ATIF trajectory with its `core.json`, into the windows checks read (trailer, answer, answer JSON, tool calls, tool results, user turns, diff) |
| `Grade/Checks.cs` | the built-in vocabulary and the script contract; `Glob` |
| `Grade/Window.cs` | what a model check sees: named extractions from the transcript, joined with `+`, compiled into labelled fences |
| `Grade/Judge.cs` | `JudgeClient` (the transports), the `decide` check over systemone, the `judge` check over chat, the verdict file as cache, the report's judge provenance |
| `Grade/Standard.cs` | grades over time: the standard a stage is graded under (its checks, their conditions and scripts, the correctness and integrity lists, the expected values), each grade kept under it in the attempt's `grades/`, whether a check applies in a configuration (`when`), which tries are not yet graded, and what moved between an earlier grade and this one (`Standard.Moves`: narrowed, added, removed) |
| `Grade/Grade.cs` | checks over a stage's attempt into `checks.json`; whether it passed |
| `Grade/CheckTrial.cs` | `auspex check <exam> <check>` (`check/1`): one Check, as the Exam on disk has it, asked of Tries already made with nothing graded and no standard made; which Attempts (`Asked`: `--try`, `--linked`, the Attempts its `why` links to first), the verdict beside the last grade's, the step's address; a script that needs the workspace never run for a Try through Harbor |
| `Friction/Shell.cs` | a shell command as the friction rules read it: words, then actions (one per pipeline, named by its first command, heredoc bodies dropped); POSIX path and glob helpers, since the paths are the container's |
| `Friction/Friction.cs` | `Surface` (the exam's `surface` block, compiled) and the friction rules: an attempt's trajectory into `friction.json` (schema `friction/4`: the `attempt` it is about, points, each with a checked quote, and the summary by surface part) |
| `Friction/Reader.cs` | the reader stage of `friction --reader`: an attempt's trajectory rendered as text with a call id per call, the fixed instructions, the reply checked into points with a model source, the reading file kept in the attempt |
| `Publish/Publish.cs` | `publish <exam> --dir`: the published root (`project/plans/team-viewer.md`, part 3), an exam as a viewer reads it: definition, fixtures, the log entries of its current whole tries, per stage the evidence and `grades/`, never `checks.json` or `verdicts/`; the machine's name, home and root replaced in `manifest.json` and `entry.json`, then `auspex.json`'s `publish.scrub`; a key's shape or `publish.refuse` text refuses, what is left of the machine in evidence is listed; built in a staging directory, read back as a bank (`ReadBack`) and only then moved in; `publish/1` |
| `Setup/Named.cs` | what `auspex setup` goes by: every `${VAR}` that `exams/auspex.json` and `exams/nb.json` name, with each place that names it, every one treated as a secret (`Named.Variables`); a key written into the config itself (`LiteralKeys`); every place a key can be tried, with the dialect its entry implies (`Named.Places`: an nb provider, `agents.<agent>`, a chat judge); a try and how it is said |
| `Setup/KeyCheck.cs` | the key check: list a place's models in its dialect (no tokens), the ids sorted, or the provider's words with the key redacted and a reading that is the same for every dialect. `Auspex.Tests/fixtures/models/` are answers captured from each vendor, trimmed |
| `Setup/Setup.cs` | `auspex setup`: ask a person for each variable the config names and nothing sets (a key unseen), keep it in the env file, try it where it is used, exit; `auspex setup <NAME>` asks again. With no terminal it asks nothing and says what is not set. Plain lines, no Spectre |
| `Setup/SetupFiles.cs` | the machine's first files, written only where missing (`Ensure`): an `auspex.json` and an `nb.json` the playground runs on, `exams/.gitignore`. Setup never edits a config that exists |
| `Setup/SetupCheck.cs` | `auspex setup --check`: plain lines for an agent, read from the config alone; `problem:` lines and exit 1 for a missing file, nb not found, a variable set nowhere, a refused key; never a value; `--probe` tries every key and lists the models |
| `Report/Results.cs` | `results.jsonl` rows, one per stage of every current try read |
| `Report/Stamp.cs` | the report's stamp (`built_from`: the runs' log entries, hashes, current and stale counts, mixed conditions) |
| `Report/Tries.cs` | a configuration's tries as the unit: per try the correctness checks held and the flagged steps, per stage and per check the tallies, what recurs in friction (`friction-rollup/2`); Mann–Whitney exact (`MannWhitneyP`) and the smallest p two counts of tries allow (`MinP`) |
| `Report/Configurations.cs` | the report (`stats.json` as `configurations/5`, `summary.md`): each configuration in each scenario, the labels they carry (`LabelCounts`), the judges whose verdicts the tries hold, and `Compare`, the one place a configuration is compared with another (Mann–Whitney in each scenario, van Elteren across them, "better here, worse there" when they disagree) |
| `Report/PredictionOutcomes.cs` | how each change a prediction expects came out against the tries, as a sentence, a miss as plainly as a hit; `post hoc` when tries were made before it was written, and whether the standard moved since |
| `Report/Errored.cs` | the correctness checks that errored in current tries and left a stage undecided, each with the tries it took out and its first reason (`Errored.Of`), and the sentence that flags it wherever the tries are read |
| `Report/AgentErrors.cs` | a configuration's current tries in which a vendor's agent exited on an error of its own (`agent_error`), counted and said |
| `Report/Analysis.cs` | the Analysis (`project/plans/analysis.md`): `exams/<exam>/analysis.md`, an agent's account of the exam in Markdown, read with Markdig (CommonMark, tables, raw HTML off; `Analysis.Pipeline`, which the viewer renders with too); a link's target as a viewer address (`AddressOf`), a quote held to its step (`Quoted`), the check (`Check`, `analysis-check/1`), the stamp `auspex analysis --stamp` writes (`analysis.json`, `analysis/2`: the byline, the Markdown's hash, a pin per cited comparison, Prediction and Try; `analysis/1` still read) and what has moved since (`Moved`). Auspex writes none of the prose and calls no model for it |
| `Grade/Quote.cs` | where a quote sits in a text under the judge's rule (a substring with all whitespace removed); the viewer marks a span with it and the Analysis holds a quote to a step with it |
| `Report/Answers.cs` | `compare` and `coverage`: what Auspex answers an agent, as JSON (`answer/4`), from `Configurations.Compare` and the bank; `CompareLabelled`, each configuration carrying a label against the exam's baseline; an answer's cautions, its tries' addresses and its `as_of`. Auspex does no decision support (`project/plans/axes.md`, decision 17): these recommend nothing |
| `exams/smoke/` | Auspex's own exam: every stage scripts nb's Mock provider; two configurations (`a`, and `b`, which lays files over the checkout), configuration and try hooks |
| `exams/code-change/` | the first real exam: three changes in three repositories (three Scenarios, each a Fixture and its one Stage), acceptance tests, reference solutions; five assistants through Harbor (nb, Qwen Code, Claude Code on Haiku and on Sonnet, Codex), each named in each repository |
| `exams/gate/` | the deterministic gate: nb on Mock bare and through Harbor (two configurations, `nb-bare` and `nb-harbor`), five stages; `GateTests` (with `AUSPEX_GATE`) asserts they agree |
| `exams/gate-oracle/` | the oracle's gate: three Stages, one per ending (`ok`, `oracle_miss`, `oracle_budget`), each a Scenario of its own, so a Try is one Stage with an answer sheet; the `route` axis runs it bare (nb's in-process oracle) and through Harbor (the simulated user, as a plain task). `OracleGateTests` (with `AUSPEX_GATE`) asserts the two routes agree, apart from the judge's tokens: the same counted core, the same checks, and the same user turns by text, source and sheet keys |
| `exams/oracle-change/` | the oracle on a real model: `add-retry-flag` with its semantics only in the answer sheet, chosen to be unconventional so a guess fails acceptance; nb on Anthropic Haiku bare and through Harbor (the `route` axis), judged by Haiku. Real API calls (about $1 for a full set of tries) |
| `exams/conformance/` | Harbor conformance at $0: every vendor agent at its pin against `fixtures/stub`'s scripted model; three Scenarios (`ok`, `fail`, `hang`) of one Stage each, since a stage that fails on purpose loses its try; `ConformanceTests` (with `AUSPEX_CONFORMANCE`, `1` or an `auspex.json` whose `harbor` block to run on) asserts each try came back as scripted. The plan and its benchmark are `project/archive/harbor-conformance.md` |
| `exams/tern-docs/` | the docs showcase, and the first exam with something under test declared as data (2026-11-25): Claude Code on Sonnet implements six shipping functions in `fixtures/tern-shop` against Tern, an invented carrier. Its `docs` axis sets the fixture's `DOCS` tree parameter (as shipped, restructured, or none), which the fixture's docs service serves; `assistant` is the agent and model. Hidden acceptance runs against Tern's sandbox API started in the verifier; `reference/shakedown.sh` proves the checks for free (`--unsolved`, `--v1`, `--kilograms`). The plan is `project/archive/bundle-showcase.md` |
| `exams/playground/` | the first exam a new user runs: two scripted Mock stages on `fixtures/jotcli`, no model and no key; the fixture's `builds` and `tests-pass` run for real on the checkout, so the first report is about a repository |
| `exams/cli-for-agents/` | the first exam with a real model: one stage on `jotcli` (`clear-for-scripts`: add `--yes`, refuse without a terminal, exit non-zero when nothing was cleared), nb bare on the local model; `acceptance/<stage>.sh` runs the built CLI with no TTY under a ten-second limit; `reference/shakedown.sh` proves the checks solved and `--unsolved` without a model |
| `exams/agent-onboarding/` | a shipped coding agent, given Auspex's skill, docs and CLI at a pinned revision (in the fixtures' image), writes a chat-only exam for a small bot project; the three projects are three Scenarios, each a Fixture and its Stage. Each written exam is graded by a trial against planted replies (`trial/<stage>/plants.json`, the written exam given one more axis, `planted`); `reference/shakedown.sh` proves the checks for free in four modes |
| `exams/nb-changes/` | defect stages and a feature stage on nb itself, at pinned revisions: five Scenarios, each a Fixture (`fixtures/nb-*`) and its Stages; `tests-green` runs nb's own tests; `reference/shakedown.sh` proves the checks on the host |
| `exams/runners/` | the container runner (`container.sh`) and its image (`Containerfile`) that an exam's `nb.runner` names; no shipped exam names it since `exam-authoring` was retired (2026-12-11), and `docs/configuration.md` describes it |
| `exams/readme-answers/` | the first exam on a hosted model, after `playground`: six questions about jot answered from a README alone (`system @{{param.README}}/README.md`, `tools none`), two values of the `docs` axis that differ only in the README tree they set, Gemini Flash-Lite on the free tier, every check a regex (`correct` per stage in `expect`); `reference/shakedown.sh` proves the checks on Mock (`--wrong` for none) |
| `fixtures/` | the repositories stages run in, each with its own checks beside (never inside) its `repo/`. `jotcli` is a tiny TypeScript CLI whose `clear` reads its confirmation from `/dev/tty` with no `--yes` and exits 0 when it gives up, planted on purpose (its README says why); one of two non-.NET fixtures, with `tern-shop` (Python, beside two compose services: Tern's sandbox API and a docs site serving the `DOCS` tree parameter). `empty` holds nothing, for stages whose whole context is in the prompt. `toolchain` is a scripted control whose image takes a declared parameter as a build argument and writes it to `/etc/toolchain`, standing in for a real toolchain axis. `tally` is the scripted control for evidence from a service: an empty checkout beside a service that keeps every request it is sent and hands the checks that record (`image.collect`), reached under a name too (`image.hosts`), with a check (`another-tally`) that holds the checks' container to having a fresh tally of its own |
| `Auspex.Tests/` | xunit, flat; `fixtures/` are captured Mock transcripts, and `fixtures/nb-run/` pairs of nb's JSONL and its own trajectory from one nb run (`capture.sh` regenerates them); `exams/` is test data `TestRepo.CopyExam` finds after `exams/` (`harbor-unit`, which `HarborTests` build on with a fake uv), never an exam to run; `TestRepo` has the helpers (`A` and `B`, two configurations' keys; `Run`, `TryDir`, `StageDir`, `EditStage`); `exams/axes-harbor` (named before Axes went) is the scripted control for what a Configuration sets and lays through Harbor (nb on Mock in `fixtures/toolchain`'s image, a toolchain as a build argument, a README laid into the repository; `shipped`, `old-toolchain` made from it, `rewritten-old` from that), compiled by `ConfigurationHarborTests` and run through Harbor by hand; `exams/evidence-harbor` is the scripted control for evidence from a service (nb on Mock asks `fixtures/tally` for something in each of three stages, the last on purpose the wrong thing), compiled by `EvidenceHarborTests` and run on podman by hand; `exams/axes-answers` (named likewise) is a scripted exam with known answers for `compare` and `coverage`: five Configurations in two Scenarios, the rewritten guide scripted better in `billing` and worse in `returns` (its checks pass at a chance set by the configuration and the scenario; `make.sh <dir>` makes its bank in a scratch root, no model), which `AnswersTests` runs part of; `python/` is `oracle_user.py`'s unittests, on stub `harbor` modules and captured `acpx` output, which `OracleHarborTests` runs with `python3` |
| `docs/` | user-facing guides beyond the README: `agent.md`, the one guide for a person and their agent together (served at auspex.bot/agent.md; `getting-started.md` only points at it), install to a first report in three steps (setup, which asks for nothing yet, then `playground`; setup's Gemini, then `readme-answers`; your own exam with your agent); `cli.md`, every verb and flag, what a try is and how one ends, what is live, the report files; `configuration.md`, the reference for exam, stage, axis, value, fixture, check and `auspex.json`; `porting-from-suites.md`, the map from tasks and variants (and from suites) to stages and axes; `porting-to-agent-neutral.md`, what an exam, its fixture and the machine need for a try through Harbor; `team-viewer.md`, a private viewer for a team (Google sign-in for one Workspace domain, public exams, the image, a host); `network.md`, what an agent's container can reach, what an allowlist is and is not, and how to see it (the page the engine guide points at); `service-fixtures.md`, how to write a fixture with services and what the agent can and cannot see of one; `podman.md`, what a machine needs for `harbor.engine: podman`, why, and a sandbox for Harbor |
| `skills/auspex-answers/` | the skill for an agent answering a person from `compare` and `coverage`: quote Auspex's numbers, keep each inside its scope, link the evidence, and say which part is the agent's own recommendation |
| `skills/auspex-analysis/` | the skill for an agent writing an exam's Analysis: write for a cold reader, rewrite whole and never append, read transcripts and do not narrate the tables, link every measured claim and quote, say which counts are its own, ask the person for intent, then check and stamp |
| `skills/auspex-exam/` | the onboarding skill a user copies into their agent's skills directory: plan an exam with the user (inventory, stages, checks, axes and the configurations to run, cost; a `PLAN.md` approved), then build it and prove its checks for free; only what a frontier model would not guess and Auspex's gotchas, pointing at `docs/configuration.md` and the example exams for the rest |
| `View/` | the viewer (`auspex-view`; it alone was called Auspex until the rename), moved in on 2026-11-24 (stage 1 of `project/plans/rename-to-auspex.md`): its own project (`View/Auspex.View.csproj`, ASP.NET, pages rendered on the server) and tests (`View/Auspex.View.Tests/`) in the same solution, not compiled into Auspex. It reads the bank's files itself and calls Auspex's code for what only Auspex may work out (`View/Measured.cs`: an exam's configurations, `Answers.Compare`, `Answers.Coverage`), so Auspex's internals are visible to it. It makes no model call. Hosted, it runs `--public` or `--sign-in` (Google, one Workspace domain, the root's `public.json` open to anyone; `project/plans/viewer-sign-in.md`), built and checked by `View/hosting/deploy.sh`. Its own notes are `View/CLAUDE.md`; its design notes are `project/view/` |
| `project/` | the brief, the plans, the learnings and the loose ends (`todo.md`); `archive/` holds built and dropped plans and the old bug notes, in the earlier words |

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
- **Grading writes beside the evidence.** `checks.json`, a model check's
  `verdicts/`, and `grades/` are the only files the grader adds to a stage's
  attempt. `report` and the viewer read the grade under the standard as
  it is now (`Standard.Read`, `grades/<standard>.json`), never `checks.json`,
  which is the last grade's output on the machine that graded.
- **A grade names its standard, and an earlier grade is kept.** Every `grade` writes `checks.json` (the verdicts as they
  are now) and `grades/<standard>.json` in the attempt: the same verdicts with the standard's hash (`Standard.Hash`),
  the exam's hash and the time. Graded again under the same checks, that file is replaced; under changed checks,
  another is added beside it. A try with no grade under the checks as they are now is **not yet
  graded**: it is left out of the report's numbers (`ConfigurationRow.NotGraded`, state `not_graded`), counted in
  `coverage`, and a `compare` that would read it is refused, so both sides of a comparison are always under one
  standard. `grade --label` or `--configuration` grades part of an exam and leaves the rest so. A check may carry
  `"when": "configuration = <name>"` or `"scenario = <id>"` (with `!=` and `and`): where it does not hold, the verdict is
  `not-applicable`, no script runs and no judge is asked, the check decides nothing there
  (`Standard.PassIn`), and it counts toward nothing. `Standard.Moves` compares the current grade with the earlier ones
  kept: a check narrowed away from where it had been decided, one added after the first grade, one removed. Each is
  a sentence in `grade`'s output, in the report ("The standard moved") and in every comparison that reads the tries
  concerned, because a number can move with nothing re-run. Before a judged grade asks anything, `Grade.Cost` counts
  what it would ask of each judge and what is already on file (`JudgeClient.Counting`).
- **Friction is beside grading, not in it, and `grade` runs its rules.** The rules write
  `friction.json` in an attempt and read only `trajectory.json` and the
  exam's `surface`; no check or verdict reads either, but the report does: flagged steps are half of every
  comparison, so `grade` runs the rules wherever the file is missing or was written under another `RulesVersion` or
  surface (`Friction.Rules`; it was a verb of its own until 2026-12-01, and an agent that skipped it as optional got
  a report with every flagged-steps column "not read"). A file a reader added points to is never rewritten by
  `grade`; it says to run `auspex friction --reader` again. `auspex friction` reads every stage again. The rules
  have their own version (`Friction.RulesVersion`, in every file and
  every point), bumped whenever a rule changes what it flags. They were
  ported from a Python trial in the viewer's old repository (`project/trials/friction.py` there;
  the contract is `project/view/friction-contract.md` here) and held to
  identical output on 702 trajectories when ported; a rule change is made in one
  place now, here. The rules call no model. `--reader <judge>` adds the
  reader stage (`FrictionReader`): one chat call per attempt through
  `JudgeClient`, so throttling and the test fakes are the judges'. It
  picks from five labels and must quote the call; a point is written
  only when the call exists, the label is in the list and the quote is
  in that call, and its reason is a note, never a count. What was sent
  and answered is `friction-reading.<judge>.<hash>.json` in the attempt,
  the cache and the record; `--rejudge` asks again. `Instructions` is
  the wording the measurements were made with, pinned by hash in
  `FrictionReaderTests`: change it knowingly, and measure again.
- **A check has one of four roles, by the list that names it** (the user, 2026-11-26; `Roles`, `Exam.RoleOf`). In
  `grading.correctness` it says whether the stage was completed as intended: together those decide right or wrong, and
  none may ask a model (a `judge` or `decide` check there is refused). In `grading.integrity` it decides whether the
  try counts (a `fail` in any stage excludes the try with its reason, `error` never does). In `grading.quality` it is
  something preferred and not required: reported, deciding nothing. In no list it is an observation, counted with no
  preferred answer. A name in two lists is a problem, and `grading.pass` and `grading.validity`, the first two lists'
  earlier names, are refused with the new one. The role is in `stats.json` (`stages[].checks`, name to role) for the viewer.
- **Quality Checks held is the second measure** (step 1 of `project/plans/friction-to-checks.md`, 2026-12-12; the user
  chose the sum as well as each Check): per Try, the quality Checks it held of those asked and answered
  (`TryRow.QualityHeld`, `QualityAsked`; `Standard.QualityIn` says which apply), compared in `Configurations.Compare`
  as `Quality` on a cell and on `Pooled`, more being better. It makes no verdict, and nothing may join it with
  correctness into one number. An `error`, `needs-judge` or `outdated` quality Check is one fewer asked and never
  takes a Try out. Where every counted Try on both sides passed, the comparison's sentence says correctness does not
  tell them apart and reads quality. A Prediction's metric `quality_held`. Flagged steps stay beside it until step 4
  of that plan removes friction. The viewer shows it only where a quality Check is asked (`ExamPage.ColumnsFor`).
- **A check is declared at one of three levels, and a stage carries the
  union.** The exam's `grading.checks` reach every stage; a fixture's
  `checks` reach every stage run on it; a stage's own `checks` reach that stage
  (`Exam.ChecksFor`, exam then fixture then stage). A name at two levels is
  a problem. A check in a role's list that the exam does not declare has the role where it is asked
  (2026-12-11; until then it had to reach every stage): `Exam.CorrectnessFor` already read only what a stage carries. A stage's scripts
  resolve against the exam directory. A check's rate is over the times it
  was asked, so a stage-only check reports over one stage.
- **The fixture is the world; what is under test is a value's.** An exam
  names one fixture, or has Scenarios that each name one and hold their own Stages. The fixture's checks join the exam's
  (a clash is a problem) and its default `expect` sits under the stage's. Only
  `repo/` is ever copied into the work directory, so the checker and the
  expectations are unreachable from inside it by construction. Auspex does
  the checkout once per try, lays the configuration's files over it
  (`ConfigurationSet.Overlays`), runs the try's setup hook and commits; before each stage
  it restores that commit unless the exam is chained, and after each it
  collects `diff.patch`. Both go by the commit the try began from, never `HEAD`, which an agent that
  commits its work moves (issue 23): bare it is `refs/auspex/start` in the checkout (`Checkout.Mark`), through Harbor
  the repository's root commit, found in the container (`HarborCompile.StartCommit`), so nothing was added to the image. A value's `files` and a tree parameter are a
  directory in the exam or a git revision (`GitFiles`; the `rev` a full
  commit id, as a fixture's `source.rev` is, anything else refused), and are part of the
  value's hash by content or by `git:<rev>[:<paths>]`; Auspex never reads
  what is inside. A parameter must be declared (`params` on the fixture, or
  on the exam for what the program reads) before a value may set it.
- **A configuration through Harbor is compiled into its image, never its environment** (`axes-build.md`, slice 4). A
  value says who does the work, and `route: harbor` (or a vendor's agent) sends the try through Harbor; nb with no
  route runs bare. `HarborCompile.Job` then reads the configuration: its values' files are copied into
  `environment/repo/` before the image commits it; each text parameter the image reads (`image.params`, or all of them)
  is an `ARG` in the compiled Dockerfile, placed before the image's own steps; each tree parameter is a directory
  `environment/params/<NAME>/` (empty when nothing sets it) for a compose service to mount; the job's steps are the stages
  that apply; and each step's `tests/env.sh` carries `AUSPEX_CONFIGURATION`, `AUSPEX_SCENARIO` and `AUSPEX_PARAM_*`. A parameter is never put
  in the agent's environment, since it can say what is planted, and a secret parameter reaches neither the image nor
  the verifier yet. `auspex build` on such a configuration compares what the image build is handed (the compiled
  `environment/`) and builds no image, so what a Dockerfile step does with an argument is held to account by a check in
  the verifier (`fixtures/toolchain`'s `toolchain-built`), not by `build`. An image that cannot be built loses the
  try, and its reason is the build's own error (`Ingest.Said`).
- **The checks' container has the fixture's services too, each a fresh copy** (measured 2026-11-30, Harbor 0.26.0 on
  podman; the docs said otherwise until then). Harbor builds a separate verifier that names no environment from the
  task's `environment/`, compose file included (`models/task/verifier_mode.py`), so every service starts again beside
  the checks, on the same ports and under the same `image.hosts` names, with none of the agent's state. A check cannot
  bind a port a service holds. `fixtures/tally`'s `another-tally` fails if this changes.
- **A fixture says when its services are ready, as Harbor's health check** (`image.ready`, `FixtureReady`,
  `HarborCompile.Ready`, 2026-12-10; the first outside Exam lost three Tries' worth of work to a service that never
  started). The command is compiled as `[environment.healthcheck]` (waited on for `timeout_s` before the agent is set
  up) and as each step's `[steps.healthcheck]` (three tries, no wait), both run by Harbor in the agent's container,
  and into each `test.sh` as a wait before the first check. Harbor's `HealthcheckError` ends the trial with no agent
  started, and `Ingest.Said` puts it in Auspex's words, so the Try is lost with that reason. It does not rest on the
  engine's health gating, which Harbor turns off on podman. In the `image` block, so in `fixture.built`. Run on
  rootless podman with the control (`evidence-harbor` on `fixtures/tally`, by hand in a scratch root): ready, a
  service that exits at once, and a command that stops holding after the second Stage. `HarborCompile.FixedModes`
  writes every file of a compiled task 644 or 755, since git keeps no read bits and a rootless container's user is
  never the host's; no hash reads a mode.
- **A fixture's names go on Harbor's egress sidecar** (`image.hosts`, `HarborCompile.Named`, 2026-11-30). `main` and
  every service that declares no network join the sidecar's network namespace whenever any phase is not public, and
  the checks' never is, so podman refuses `extra_hosts` on `main`; the names are a partial
  `harbor-docker-egress-control-sidecar` service in the task's compose file, which compose merges with Harbor's own.
  That name is Harbor's internal one and is in `Harbor/Compile.cs` only: a Harbor pin that renames it breaks the
  field there and nowhere else. IPv4 only. The `image` block is in the record's `fixture.built`, so `hosts` is.
- **`program.nb` is required unless every configuration is a vendor's agent** (every one names an `agent` other than nb; `Exam.Load`, 2026-11-30).
- **A service hands evidence to the checks through `image.collect`, and only so** (issue 17, 2026-11-30). Each entry
  (`service`, `command`, `path`) is compiled into the task's `task.toml` twice, at the task's level so every stage's
  verifier gets it (`HarborCompile.Evidence`): a `[[verifier.collect]]` hook with the service, and an `[[artifacts]]`
  entry with the service and the path. Harbor runs the hook in the service's container after the agent's phase and
  the diff, downloads the path and uploads it into that step's separate verifier at the same path, which the step's
  `env.sh` names as `AUSPEX_EVIDENCE_<SERVICE>` (`FixtureCollect.Variable`). One entry a service; never `main`, whose
  files the agent wrote; never a path under `/app`, `/tests` or `/logs`. Harbor stops `main` before asking the
  service on a try's last step only, and a hook that fails is a line in `trial.log` and no file, so a check exits 3
  (`error`) when the file is missing. A service is not restored between stages, so the record accumulates. The
  `image` block is in the record's `fixture.built`, so `collect` is. Nothing ingests the evidence into the attempt: it stays under
  the try's `harbor/` (`steps/<stage>/artifacts/<path>`), and a bare run has none. Run on rootless podman with the
  control.
- **A vendor's agent, or `route: harbor`, runs through Harbor; nb without a
  route is run bare.** A value's `agent` is a vendor agent (`claude-code` on
  Anthropic models, `codex` on OpenAI's, `qwen-code` on Qwen's), with a pinned
  `agent_version` and a bare model of the agent's vendor, `provider` refused;
  nb names `harness`, `provider` and `model`, and `"route": "harbor"` makes it
  a Harbor agent. The plan is
  `project/plans/agent-neutral-runs.md`; what Harbor writes is
  `project/learnings/harbor.md`. `run` compiles each configuration once
  under `log/<id>/harbor/tasks/<configuration>/<exam>/`, one Harbor task whose
  steps are the stages that apply: each prompt as an `instruction.md`, the fixture's `repo/` (and only it, with the values' files)
  committed in the image `fixture.image` describes, the agent at its
  pin, and per step `tests/` with the exam, the fixture minus `repo/`, and a
  `test.sh` running every script check in Harbor's separate, offline
  verifier (one `reward.json` key per check). The compiled `task.toml`
  gives `[environment]` the same network policy as `[agent]` (the model's
  host allowed, or `no-network`), never `public`: Harbor applies a
  phase's policy only during the phase, so under a public environment a
  process the agent left running had the internet once its phase ended
  and between stages (`HarborCompile.Network`). A bridged task (an
  answer sheet) is held to the same (issue 14, 2026-12-06): Harbor's bridge
  would install Node and acpx from npm in the container on every trial, so
  the compiled image holds them (`HarborCompile.BridgeInstall`, acpx at
  Harbor's pin) and `oracle_user.py`, on import, replaces Harbor's
  `install_acpx` with a check of the image's version. That name is
  Harbor's internal one and is in `oracle_user.py` only; a pin that
  renames it, or moves acpx's version, fails the Try at setup. A vendor agent reaches the
  host of `auspex.json` `agents.<agent>.base_url`, exactly as spelled, its
  key in Harbor's process as `ANTHROPIC_API_KEY` or `OPENAI_API_KEY`; nb
  reaches the host of its provider's `Endpoint` in nb's config, or nothing
  (Mock), its endpoint `${VAR}`s passed by value and its key by name. Each
  try is one Harbor job in the try's `harbor/`; `Ingest` lifts each step into
  its stage's attempt and writes `core.json`, Auspex's own count, strictly: an
  unknown tool or event, a version other than the pin, or no trajectory
  fails it. An agent timeout is a completed attempt with `time_budget`;
  a vendor agent that took no turn at all is failed, since its model never
  answered (Codex retries an unreachable endpoint until the timeout).
  `grade` reads a Harbor attempt like any other: `Transcript.Read` takes
  `trajectory.json` when there is no `transcript.jsonl`, with `core.json`
  as the trailer (so a budget check reads Auspex's count, never the
  agent's) and the main agent's conversation as the windows (a subagent's
  calls are counted, not listed). A script check is not rerun on the host:
  its verdict is the attempt's `reward.json` key and its reason the first line
  of `verifier/<check>.out`, a missing key `error`. So it is fixed when the
  try is made: `HarborCompile.Outdated` compares the run's compiled
  `tests/` (the check's `test.sh` line, every file of the exam and fixture
  copies but `exam.json`, `combinations.json`, `retired.json`, `predictions/*.json`,
  `fixture.json`, the exam's and the fixture's own `README.md`, and another check's script, and `AUSPEX_EXPECT` in
  `env.sh`) with what compile would write now, and a difference, a check
  the run never compiled, or no compiled copy makes the verdict
  `outdated` (`Verdict.Outdated`), whose reason ends "make the attempt
  again". An outdated correctness check makes the stage undecided (`Grade.Pass`
  null, `ResultRow.Outdated`), out of every number like `needs-judge`; `grade`
  prints `Grade.OutdatedSummary`, which names the tries' directories to move
  out of the bank so that `run` makes them again. `loop_nudged` is
  `error` on a vendor agent's attempt, since only nb nudges; a script check
  that reads `AUSPEX_TRANSCRIPT` has none in the verifier.
- **nb in Harbor is the host's nb.** `auspex.json` `harbor.nb` is nb's
  self-contained linux-x64 publish; `run` builds it once into a
  `auspex-nb:<content hash>` image that each nb task's Dockerfile copies
  `/opt/nb` from, and refuses a publish whose `nb --version` is not the
  host nb's, since the host compiles the program (per stage, `{{work}}` as
  `/app`) and the image runs it. The agent (`Harbor/nb_agent.py`) is on
  Harbor's `PYTHONPATH` from `log/<id>/harbor/agents/`. nb writes its own
  ATIF to `agent/trajectory.json` (`--trajectory`), beside its JSONL
  (`agent/nb.jsonl`, with `nb.stderr.log` and `nb.exit`); ingest takes it
  as a vendor agent's. Bare stages get one too (`NB_TRAJECTORY`, so a runner
  script passes it on), though grading reads their JSONL. `NbTrajectoryTests`
  holds every `fixtures/nb-run` pair to reading the same both ways. The gate
  (`exams/gate`, `GateTests`, decision 12 of `agent-neutral-runs.md`) is opt-in:
  `AUSPEX_GATE=<publish dir> dotnet test --no-build --filter GateTests`,
  about five minutes on podman
  and uv needed; never rebuild while it runs. The filter takes `OracleGateTests` too (`exams/gate-oracle`,
  about four minutes). The publish must have `--acp`, so republish after an nb
  change the bridge sees.
- **Harbor's engine is rootless podman, and only podman.** `auspex.json` `harbor.engine`
  (`podman`, the default and the only value; `docker` and `modal` are refused with where their code went,
  `HarborConfig.Gone`) is Harbor's `environment.type` in
  every try's job file and the CLI nb's layer is built with; podman's
  local tag is `localhost/auspex-nb:<hash>`, spelled out so the compiled
  `COPY --from` resolves no short name. The log entry records it. Podman needs `podman.socket` running (Harbor's
  preflight probes `podman compose ls`), docker-compose v2 behind
  `podman compose` (podman-compose has no `ls` and rejects
  `exec --no-TTY`), a search registry, since the egress sidecar is
  `FROM gogost/gost`, and `compose_warning_logs = false`, since Harbor
  reads the compose banner as agent output; `run` checks the
  last three before anything starts (`HarborRun.CheckPodman`). The
  machine's setup is `docs/podman.md`; what was seen is
  `project/learnings/harbor.md`.
  The bare path's hooks pick their own engine (`command -v podman`).
- **A port on this machine reaches the agent through the relay, and only that port.** A base URL (or an nb
  provider's endpoint) whose host is loopback means the machine that runs Auspex (`HostRelay.Loopback`), unless
  the fixture's own services answer on that port (`image.serves`, as `fixtures/stub` declares 8765). A fixture
  names further ports in `image.host_ports`. `Runner.Relay` works out a run's ports and refuses when one does not
  answer; `HarborCompile.Task` writes `auspex-relay.py` and the `auspex-relay` service into the task's compose
  file (creating one for a fixture with no services, so `NET_RAW` is dropped there too) and compiles the policy
  with no host for a relayed model (`HarborCompile.Reached`), so the agent's phase is `no-network`. `Make` holds
  the host end while tries are made, at the directory the log entry recorded (`harbor.relay`). The relay passes bytes and holds no key. Never open the
  host's loopback to containers in its place. Not on a remote engine. A fixture's `image.allowed_hosts` join the
  model's host in the allowlist (`HarborCompile.Hosts`), and `run` warns, never refuses, when one of them is inside
  the engine's default container range (`HarborRun.SubnetWarning`). The plan is
  `project/plans/container-network-finish.md`; what was measured is `project/learnings/harbor.md`.
- **The engine is on this machine; a second machine file picks another.** `--config <file>` on `list`, `run` and
  `grade` reads that file in place of `exams/auspex.json` (relative paths still against `exams/`;
  `AuspexConfig.Source` is what messages call it). Modal, an engine off the machine, was taken out of the core on 2026-11-27 (`project/plans/remix.md`):
  `harbor.engine: modal` is refused with where it went (`HarborConfig.GoneWhere`), the code is at the git tag
  `modal-in-core`, and its plan, guide and example file are in `project/archive/` (`modal-runs.md` lists what it
  touched). The path for a remote engine went with it, having no other user.
- **Prose and names are edited without losing Tries** (2026-12-10, chunk 2 of the queue). A Check's `description`
  and `why` are out of `Standard.Hash`; a grade or a Prediction's pin made before then names `Standard.Earlier`, and
  every reader asks `Standard.Is` or `FileOf`, never compares a hash itself. A Markdown file at the top of an Exam's or
  a Fixture's directory is for people (`HarborCompile.ForPeople`): left out of `Outdated` and deleted from the compiled
  `tests/`, so no Check can be held to what it cannot read. A Configuration's `was` takes a plain earlier name
  (`Scenarios.Reader`, unless something is declared under it now), and `Layout.HarborJobTask` finds a task compiled
  under whatever the Configuration was called then by asking the same reader. Before that, a Try under a key from
  before whole Configurations lost its compiled task and every script Check went `outdated` on the next `grade`:
  `tern-docs`' 72 paid Attempts were one `grade` from it.
- **A script Check changed after a Try through Harbor is graded again by Harbor's verifier** (2026-12-11; the
  user's decision of 2026-12-06, measured in `project/learnings/harbor.md`). `Verbs.GradeAgain` runs before any
  grading: `Regrade.Needed` finds the Tries, `Regrade.Try` has Harbor run today's verifier over the Try's kept job, and
  `Grade.Attempt` then holds a changed Check to the task the Try was last graded again with (`AttemptContext.RegradeTask`)
  before calling it `outdated`. **Only a Check that `HarborCompile.Outdated` names against the run's own task reads the
  regrade's verdict** (`AttemptContext.Regraded`, `Verdict.Regraded`); every other Check keeps the verdict from when the
  Try was made, though Harbor reran it, so no number moves for a Check nobody edited, and a different second answer is
  printed, never applied. Harbor matches a trial to a task by the task's name, so the compiled task is renamed to the
  trial's `task_name` (a Try from before the rename is `proctor/<exam>`). A Try of steps keeps its job in
  `<try>/harbor/`, a plain task in its one Attempt's. Nothing of `regrade/` or `regraded/` is published, since the task
  holds the Exam's checks. A comparison pass (`--judge a=b`) regrades nothing. The gate holds it
  (`GateTests.ATryGradedAgainInHarborsVerifier_GivesTheVerdictsItHad`). Declaring the diff as an `[[artifacts]]` entry
  was tried and dropped: Harbor collects `/logs/artifacts` whatever is declared and marks the entry skipped. The viewer
  does not show `regraded` yet.
- **An interrupted trial is torn down by Auspex, never left to Harbor** (2026-12-10, measured on podman,
  `project/learnings/harbor.md`). On SIGINT Harbor exits partway through its own cleanup, and a signal to Auspex alone
  used to orphan Harbor with the trial still running. `HarborRun.Trial` holds an `Interrupt` around the Harbor process:
  `Subprocess.Run` gives Harbor ten seconds to end, kills its tree, and `TearDown` removes everything named for the
  trial (`IsOfTrial`: `<trial, lower case>__…`, so the environment's project and each step's verifier's), containers
  with `--depend` since the sidecar holds the others' network namespace. Only around a Harbor trial: every other verb,
  and a bare Try, end on an interrupt as any program does. Not covered, on purpose (the user): a kill that cannot be
  caught, a shutdown.
- **What is unsteady in Harbor sits behind one Auspex-facing surface** (the user, 2026-12-06, on taking Harbor's regrade
  into `grade`). Something of Harbor's that changes between releases (a command and its flags, a layout it writes, a
  name internal to it) is known to one file, which the rest of Auspex asks in Auspex's own words and is answered in
  them, as `Run/Ingest.cs` already turns a trial into an Attempt and `Harbor/Compile.cs` alone knows the sidecar's
  name. A new use of Harbor is built that way from the start, so a pin that breaks it is a change in one place.
- **A check of the layer costs nothing.** Auspex checks that it drives
  Harbor and reads back what Harbor wrote, never Harbor itself and never a
  model: the unit tests, the gate (nb on Mock) and conformance (each vendor
  agent on the stub) cover it, with no hosted model, judge or gateway. A
  hosted model runs only in an exam whose question is that model,
  its spend agreed first. `AUSPEX_CONFORMANCE=1 dotnet test --no-build
  --filter ConformanceTests` runs the stub tries and the oracle pass (each
  `code-change` stage's `reference/<stage>.sh` as Harbor's `solution/`,
  every script check 1); podman and uv needed, about twenty minutes, $0.
- **The stub model is the vendor agents' Mock.** `fixtures/stub/services/stub.py`
  speaks Anthropic Messages, OpenAI Responses and Chat Completions and
  reads its script from the prompt: `STUB:run=<cmd>` (one call to the
  agent's shell tool, then `tools: <every tool the request offered>`),
  `STUB:fail` (500s), `STUB:hang` (the call, then silence). It runs as a
  compose service from the fixture's `image.services` directory, which
  compile copies into the task's `environment/`; Harbor puts such a
  service in the main container's network namespace, so the agent reaches
  it at `localhost:8765` and the host listens on nothing. Its tool list is
  how `Ingest.Kinds` keeps up with an agent's pin: a tool it offers that
  `Kinds` lacks is a conformance miss before any model ever calls it.
- **Codex and Qwen Code are installed in the image, never at trial time.**
  Both come from npm on Node 22 by nvm under `~/.nvm`, where Harbor's agents
  look. Harbor's Codex agent skips its install when `codex --version` is the
  pin; Harbor's Qwen Code agent reinstalls from the network on every trial,
  so Auspex brings its own (`Harbor/qwen_code_agent.py`, imported like
  nb's), which fails setup when the image's version is not the pin. Harbor
  runs both with approvals and sandbox bypassed (it has no other mode), so
  `denied` is 0 by construction, as under Claude Code's
  `bypassPermissions`. No vendor agent sees the program template: its
  instruction is the stage's prompt. `auspex.json` `agents.codex.config` is a native
  Codex `config.toml` (relative to `exams/`) that Harbor merges its base
  URL over: what an endpoint needs of the agent, such as a llama-server,
  which takes only function tools (`web_search = "disabled"`,
  `[features] multi_agent = false`).
- **A comparison is two Configurations, read Scenario by Scenario.**
  Nothing is Live and there is no mark, file or verb for it. `Configurations.Compare` is the one place a Configuration is
  compared with another, by name: try against try by Mann–Whitney on the correctness
  checks held and on flagged steps, in each Scenario and
  across them by van Elteren, "better here, worse there" when Scenarios
  disagree. The report compares each Configuration with the Exam's baseline;
  `compare --label` is a list of such answers with no number across them. The report, `compare` and the viewer read that; nothing else
  compares. Fewer than 4 tries a side (or 3 against 5) can never confirm
  (`Tries.MinP` of two counts), and `run` says so. Once there are tries, what
  they could confirm is read from their values, ties as they are (`Tries.MinP`
  of two lists, carried as `Measure.Floor`, which is in no file): near the
  ceiling most tries hold the same checks, and four against four may be able
  to reach no p under 0.05 however they fall. "Cannot confirm" in the report,
  a prediction's outcome and `compare`'s `power` and cells go by that.
- **A measure carries one word, its assessment** (the user, 2026-12-09; `Measure.Assessment`, written with every
  Measure in `answer/4` and `configurations/5`): `better` or `worse` when confirmed, `leans_better` or `leans_worse`
  when not confirmed and one side is ahead by at least half of all pairings (`Measure.Lean`, Auspex's own threshold),
  `unclear` otherwise. It is read from the pairings the p is read from, so a page shows the word and each side's
  median and no percentage (`change` stays in the files and can point the other way). A lean decides nothing: a
  Prediction's outcome goes by confirmed alone. A sixth word since `answer/4` (2026-12-11): `too_few`, for a
  measure with no lean whose Tries could have confirmed nothing however they fell (`Measure.Floor`, which is in no
  file, so a `Measure` built without it reads `too_few`: build one through `Tries.Compare` or `Stratified`).
  **No difference seen is never "the same"** (the same day, rule 10 of `project/learnings/blood-rules/statistics.md`):
  a balanced measure's `direction` is `no_difference` (`Measure.NoDifference`), and so are the verdict and a
  Prediction's outcome; a Prediction of `same` can be contradicted and is never supported, since equivalence needs
  a margin these counts cannot meet. `ConfigurationTries.FailedIntegrity` is integrity's own count, over the
  Tries graded, said in the summary and as a comparison's caution.
  A comparison's verdict is checks held alone; every other measure it confirmed, each Check among them
  (`ComparedCell.ByCheck`), is named with the Scenarios where it was and was not (`Finding`, `findings`, and the end
  of the sentence), each Scenario read apart.
  A comparison counts its confirmed measures, each Check included (`Differences`, `confirmed_differences`), and `stats.json` sums each
  Configuration by name over its Scenarios (`totals`) and counts the Bank's Stale Tries (`stale_tries`): counts the
  agreed pages show, computed here so the viewer computes none.
- **Every id in the report carries a sentence.** `description` is the one
  key in a check spec that is not a check (`Checks.Description`); a script
  check must declare one, a built-in derives one from its fields
  (`Checks.Describe`). An exam's `description`, a stage's `about`, and a configuration's `note` and `why` travel in `stats.json`; a stage
  falls back to the first prompt line (`Exam.Describe`). `grade` writes each
  check's description, `why` and script path into every verdict.
- **An undecided stage is a third outcome.** `Grade.Pass` is `bool?`:
  false when a correctness check failed; null when nothing
  failed but a check is `needs-judge`, `outdated`, `error` or missing. A check that
  cannot decide is the check's weakness, not the configuration's: the try's
  stage reads `undecided` in the report (`Tries.cs`), never wrong.
- **A correctness check that errored takes its try out of every number, and is flagged** (the user, 2026-12-10;
  until then an `error` made the stage wrong). The try is not counted by the one rule every reader already has:
  `TryRow.Invalid`, which is now why a try is not counted, an integrity check failed or a correctness check errored
  ("<stage>: <check> errored and decided nothing"). So nothing new filters tries. `Errored.Of` (`Report/Errored.cs`)
  names each such check with its tries and first reason, and its sentence is printed by `grade`, `list` and `run`
  (before any try is made), is `errored_checks` in `stats.json` and a section of `summary.md`, and is a caution on
  every comparison that reads the configurations concerned. The try still counts toward `tries` wanted, so `run` makes
  no more of them into the same fault. A stage with a `fail` beside the error is wrong, and its try is counted unless
  another stage is undecided by an error. `needs-judge` and `outdated` are as before: the stage is undecided and the
  try stays counted, holding one check fewer. Beside it, `AgentErrorTries` (`Report/AgentErrors.cs`): tries a vendor's
  agent ended with `agent_error`, which can be its endpoint failing mid-work, are counted and said (`agent_errors`,
  a section, a caution), never excluded.
- **Every number is computed once, in `Report/Configurations.cs` and `Report/Tries.cs`.**
  `summary.md` and the viewer format; they never compute. If a number looks
  wrong, fix it in `stats.json` first. The unit is the try: each gives the
  correctness checks it held, of all that apply in its configuration, and
  its flagged steps. There is no HTML page: the viewer (`View/`) is.
- **Version and changelog.** `<Version>` in `Auspex.csproj` is what
  `--version` prints and `versions.auspex` records. Before 1.0 a minor bump
  is a breaking change to the layout, a file format or the vocabulary, and
  `CHANGELOG.md` says what broke and what still reads the old form; bump
  both in the same change.
- **`versions.nb` is `nb --version` from the host binary**, the `+commit`
  suffix stripped; `unknown` when it fails. It is read once per run.
- **nb's trailer carries `duration_ms` since nb 0.9** (nb f7df67f); the
  `max_duration_ms` check reads it and falls back to the attempt's wall time
  from the manifest. It carries no cost, so an nb attempt has none.
- **nb emits no `assistant_json` event**; the `answer_json` window is the last
  ` ```json ` fence in the last assistant message.
- **Program templates.** Placeholders are `{{prompt}}`, `{{stage}}` (the
  stage's id), `{{work}}` (the fixture checkout), `{{provider}}`, `{{model}}`,
  `{{harness}}`, `{{configuration}}`, `{{scenario}}`, `{{try_number}}` and
  `{{param.NAME}}` (a tree parameter as its directory). `{{work}}` is the path the *model* will
  see: the exam's `nb.mounts` replaces it when a runner is in effect, and a bare run ignores the mounts so
  `--runner none` stays a host shakedown. A prompt's newlines become nb continuation lines (` \`), so a
  multi-line prompt stays one directive. A prompt line that itself ends in a
  backslash cannot be expressed.
- **The judge is Auspex's own client, never nb.** `decide` posts to a
  `systemone` endpoint (the System One request, its `model` sent when the
  judge names one; Jev on OpenRouter's `/alpha/decisions` through a local
  gateway today; the wire format is the seam, not the vendor). Its answer
  is read unwrapped, `{model, answers, usage}`, as
  `Auspex.Tests/fixtures/openrouter-decisions.json` captured it, and its
  POST is hand-rolled on purpose: Microsoft.Extensions.AI has no decision
  abstraction and no .NET System One client is worth the dependency.
  `judge` goes through
  Microsoft.Extensions.AI's `IChatClient` over an OpenAI-dialect endpoint,
  so a provider change is a config line. Both are `Verdict`s like any
  check. The question is the exam's (the check spec), the endpoint is the
  machine's (`auspex.json` `judges`), and the key and endpoint are
  resolved at grade time only (`${VAR}` in both), so `list` and `run`
  need no key. Verdict files and the report keep the endpoint as written,
  so neither names the machine that graded. `Exam.Load` resolves each
  model check's judge when handed the config's judges; the test helper
  passes none, and `grade` resolves again itself.
- **A model check sees a window, never the transcript.** A change to what a window renders (`Window.Text`, `Cut`)
  changes the request, so every verdict over that window is asked again, on paid judges: the `tool_calls` cut became
  start-and-end on 2026-12-11 with that known. The fuller answer, deferred by the user the same day: give the judge
  tools to look around in the Try, not a block of text. `Window.Known`
  is the whole vocabulary; an empty part or a total over the judge's
  `max_window` is `error` before any call, because a decider answers an
  empty or cut state confidently. The configuration, the model's name and the try's number are
  in no window and no prompt.
- **`verdicts/<check>.<judge>.<hash>.json` is the cache and the record.**
  The hash covers the compiled request, the model, the threshold and the
  expectation; `grade` reuses a file that exists, unless its verdict is
  `error` (an endpoint that did not answer is retried), and `--rejudge`
  reuses nothing.
  The file keeps the request (key redacted), every response, each vote
  as read with why it was discarded, the reasoning, usage and the verdict.
  Deterministic checks are always recomputed. `--judge a=b` is a
  comparison pass: only the checks whose declared judge is `a` are
  evaluated, by `b`, into `b`'s files marked `applied: false`, and the log
  prints both verdicts per attempt; `checks.json` is never written. A model check's verdict names its judge (`Verdict.By`: name, kind,
  model, endpoint as written), so the grade carries it, and the report's
  judge rows are counted from the grades under the current standard
  (`Judge.Uses`), never from `verdicts/`: a published root, which has no
  verdict files, names the same judges. A comparison pass writes no grade,
  so its judge is not counted. Changing `with` in the exam and grading
  plain is how `b` becomes the applied judge, and a plain grade that reuses
  `b`'s file marks it applied.
- **A throttled judge is stopped for the pass, not retried per vote.**
  Every judge request goes through `JudgeClient.Send`: a refusal that
  `Throttle.Of` recognises (429, 503 or 529, or a rate-limit phrase in the
  body, as nb's `RateLimitRetry` reads one) is retried three times at 2, 4
  and 8 s or its `Retry-After`; a `Retry-After` over a minute, or a fourth
  refusal, stops that judge, and every later check on it is `error` with
  the endpoint's own words and no request. Nothing is lost, since the next
  `grade` asks an `error` again. The OpenAI SDK's retries are off
  (`ClientRetryPolicy(0)`), or each request is four underneath.
- **A Check names a kind of tool through one table, and asks no agent** (2026-12-11). `tool_args` takes `kind` in
  place of `name`: `Ingest.KindOf` is `Ingest.Kinds` read by tool name across every agent, so a tool's name must mean
  one kind whichever agent has it (`ChecksTests.AToolName_IsOneKind_WhicheverAgentHasIt`); a new tool in `Kinds` that
  clashes fails there. `pattern` is held to every string among a call's arguments, since agents name arguments
  differently; `result` to the result with the call's own id. Only `tool_args` takes a kind: `tools_used`,
  `tools_used_any` and `tool_sequence` still name tools. `min` and `max` (2026-12-13, step 2 of
  `project/plans/friction-to-checks.md`) make it a count of the calls that match everything named, passing with none
  when `max` allows; without them it is evaluated as before, so no verdict of a Check already written moves.
- **A judge's evidence is verified, its reasoning discarded.** A quote of a `diff` part is also held to each side of
  the diff with its markers cut (`Judge.Side`, 2026-12-11), apart, so none joins old code to new; the viewer's
  `Quote.Find` does not know that form, so such a quote is not marked on the page. Every quote
  must be a substring of the window with all whitespace removed from both,
  against the window as written or with its JSON string escapes undone
  (a judge quotes JSON compacted and unescaped); a vote with
  an unverifiable quote, no quote on a yes/no, or no JSON block is
  discarded but stays in the file. Fewer than two usable votes (one when
  `votes` is 1) is `error`; unanimous decides; a split or an `unknown`
  is `needs-judge`. The reason string is `yes 3/3 — "first quote"` (on a
  fail, `no 3/3, expected yes — "…"`; a `decide` likewise says
  `, expected <answer>` whenever its label is not it), so the
  matrix tooltip shows evidence without opening the attempt.
- **Calibration is not Auspex's job.** Whether a judge, a threshold or a
  rubric can be trusted is measured outside Auspex, by whoever chooses it;
  Auspex records which judge, model and prompt hash graded an attempt (the
  report's reproducibility section) and carries no kappa. The bench that
  measured the first decider (`project/plans/jev-trial.md`, September 2026)
  was moved out of this repository on 2026-11-28.
- **Check values from the stage.** A built-in field whose value is
  `"@expect"` reads `expect.<check name>.<field>` from the stage, then
  `expect.<field>`; a stage with neither yields `error`, never "does not
  apply", since a stage that wants to opt out declares its own checks. A
  model check's `expect: "@expect"` reads `expect.<check name>`, which is
  the expectation itself or `{ask, expect}`; `ask: "@expect"` reads the
  `ask` from there, so a shared `correct` check carries a per-stage rubric,
  and the verdict hash makes it a per-stage verdict file.
- **Hooks and script checks** run with `AUSPEX_EXAM_DIR`, `AUSPEX_FIXTURE`,
  `AUSPEX_EXAM`, `AUSPEX_CONFIGURATION` (the name), `AUSPEX_SCENARIO` and
  `AUSPEX_PARAM_<NAME>`, `AUSPEX_STAGE` (the stage's id), `AUSPEX_TRY_NUMBER` (the try's number),
  `AUSPEX_ATTEMPT_DIR`, `AUSPEX_WORK`, `AUSPEX_STAGE_JSON`, `AUSPEX_EXPECT` (the
  merged block), `AUSPEX_TRANSCRIPT`, `AUSPEX_DIFF`, `AUSPEX_RUNNER` (the
  runner script in effect, empty on a bare run), `AUSPEX_NB` and
  `AUSPEX_NB_CONFIG` (the host binary and its resolved config, which a
  hook mounts for the runner), `AUSPEX_CONTAINER` (`auspex-<exam>-<try id>`,
  which Auspex never uses), and `AUSPEX_WORK_MOUNT` (the path the model was told; the host path
  unless `nb.mounts` moved it). `hooks.configuration` runs once around a
  configuration's tries in a run (and in `build`), `hooks.try` once around
  each try (`try.setup.log`, `try.teardown.log`); `hooks.arm` and `hooks.sample`, proctor 0.3's names for them, are refused with the new ones, and a `try` hook is refused
  where a value runs through Harbor. Hooks run in the exam
  directory; script checks run in the stage's attempt, an exam's resolved against the
  exam directory and a fixture's against the fixture directory. Scripts exit
  0/1/2 for pass/fail/needs-judge; anything else is `error`, never folded
  into fail. A try's order is: fixture checkout, the values' files, setup hook,
  commit, then per stage restore (unless chained), nb, diff; then the teardown
  hook. Teardown runs whenever setup ran, even when setup failed, so
  it must be idempotent. `AUSPEX_WORK` is never deleted (`.auspex/` is
  gitignored).
- **nb gets the program on stdin, compiled on the host, bare or through a
  runner.** Each stage's resolved source is written as `program.nb`; Auspex then runs
  `nb --compile` on the host binary in the exam directory (so `@file`
  includes resolve against the exam) and writes the JSONL as
  `program.jsonl`; that is what goes down stdin, so the container never
  holds a path to a sheet. `program_hash` stays the source's. A program nb
  refuses loses the try. `RunNb` is one
  code path: without a runner it starts `nb --output jsonl [--config] -`
  itself with only `NO_COLOR` added to the environment; with one it starts
  the script with nothing on argv and the stage's environment plus `NO_COLOR`,
  and the script starts nb the same way. The bare path deliberately does not get that environment:
  `AUSPEX_EXPECT` in the model's reach would leak the answer. A runner that
  forwards its environment into the container wholesale would do the same.
- **The machine's config is never committed.** `exams/auspex.json` and
  `exams/nb.json` are gitignored; `*.example.json` beside them are the
  committed, host-neutral forms (`${LLM_GATEWAY}`, `${LLM_GATEWAY_KEY}`), and
  `run` says to copy them when the machine's own file is missing. The tests read
  `nb.example.json` for its Mock providers, so keep those in it.
- **The runner is the exam's, the binary is the machine's.** `exam.json`'s
  `nb` block (`runner`, relative to the exam directory like a hook, and
  `mounts`) says how the exam runs nb, because the runner only works with
  the hooks that make its container; `exams/auspex.json` says only where
  the host binary and its config are. `--runner` overrides for one run. A
  `runner` or `mounts` left in `auspex.json` is reported as a problem, not
  ignored.
- **Labels are the consumer's; Auspex has no tags.** `labels` on an exam
  or a fixture is a key with one or more string values that Auspex
  stores, prints, filters on (`list --label k[=glob]`) and records on every
  `results.jsonl` row, never interprets; the fixture's sit under the exam's,
  key by key. A stage has none (refused: "the exam's, not a stage's"), so a
  per-stage kind is lost with tasks; `exams/nb-changes/README.md` keeps its
  in a table. A `tags` field is reported as removed.
  Whether an exam is judged is `Exam.Judged`, derived from a check naming
  `judge` or `decide` (`Checks.AsksAModel`), not declared.
- **A configuration is declared data, and its hash is its identity.** The hash
  covers what it resolves to: who does the work, what it sets, its files by content
  in the order laid; not `from`, `note`, `why`, `labels` or `was`
  (`ConfigurationSet.HashOf`). Two that resolve to the same thing are refused.
  One whose content changed under the name that made tries stops `run`
  like any part that moved (`Stop`). Each stage's
  manifest records the exam, the configuration's key and hash
  (`configuration`), the stage with its own hash (`stage`: its id, prompt
  and answer sheet, `Parts.StageHash`), the try and `log`; the log entry
  keeps `exam_hash` (the definition itself is under `exams-seen/`, once per
  hash), each configuration it made tries of with what it resolved to
  and its record of parts (`met`), its stages, and the tries it set out to
  make, each with its id.
- **A try is matched by its record of parts** (slice 0 of
  `project/plans/whole-configurations-build.md`, 2026-12-05). `met.json` in
  the try's directory is written before its first stage, from the log
  entry's record for the configuration; a try never begun is matched by the
  entry's. Each part is a short JSON (`who`, `sets`, `limits`, …) or a hash
  of content, and a part that does not exist for the try has no key. Only
  what the agent meets is a part: never the standard, a reader's words or a
  run's conditions. The record must be the same on two machines, so nothing
  of the machine goes in (a tree by content or `git:<rev>`, a secret by its
  variable's name); `PartsTests` holds two roots to one record. Hooks that
  branch on `AUSPEX_CONFIGURATION`, or read a file that is not the hook, hide what
  they do from it. A try from before records (2026-12-05) with no `met.json` is stale,
  "made before parts were recorded": giving such a try a record
  (`Parts.AdoptOne`, 0.5 and 0.6) went with Axes, whose hashes it was held
  by. A record given then is still read, with what could not be checked
  named in it (`adopted.taken`); the 60 paid Tries of this machine
  (`tern-docs`, `agent-onboarding`) were given theirs on 2026-12-07.
- **Where a try started is measured, never met** (slice 1a of `whole-configurations-build.md`, 2026-12-05). Bare,
  a try's start is the git tree after the setup commit; through Harbor, `Starts.OfContext` of the compiled
  `environment/`, once per configuration per run. Both are `start_tree` in the manifests and `start` in `met.json`
  (written again once known), and no part of the record, so a start never stales a try. It is said, as the uncommitted
  mark is: `list`, `grade`, `stats.json` `started_differently`, a comparison's caution and its cells'
  `start_differs`. A bare start is never compared with one through Harbor.
- **A reader's points are leads, never a measure** (the user, 2026-12-12; `friction/4`). `summary.flagged_steps` is
  the rules' points alone, written so by `FrictionReader.Add` and read so by `Tries.ReadFriction`, which leaves a
  model's points out of the rollup too (and out of a `friction/3` file that summed them). The `reader` block, written
  even for an empty answer, is how a Try that was read is told from one that was not. What a reader or an agent finds
  becomes a Check, an observation first, and the Check's `why` says where it was seen: one line of the Analysis's
  Markdown (`Analysis.Inline`, `Analysis.WhyLinks`, which `grade` prints), links as viewer addresses. Decided against,
  the same day: a note on a Try, a findings file, an `examples` field on a Check.
- **A Check reads the record or the world, and only the first is tuned after the Tries** (the user, 2026-12-12). The
  record is what a Try kept: the trajectory, each Stage's diff, a service's evidence. Every built-in and model Check
  reads it, and so does a script that says `"reads": "record"` (`Checks.OfRecord`): it runs on the host over the
  Attempt's files for a Try through Harbor too (`AUSPEX_TRAJECTORY`, `AUSPEX_DIFF`, `AUSPEX_EVIDENCE_<SERVICE>`,
  `AUSPEX_WORK` empty), is in no compiled `test.sh` and is never named by `HarborCompile.Outdated`. Such a script is kept under `record/`
  in the Exam's or the Fixture's directory, refused elsewhere (`Layout.RecordDir`, `HarborCompile.ForHost`): that
  directory is never compiled into a task and never read by `Outdated`, so a record script, or a file it reads, can
  be added, changed, renamed or deleted with no world Check outdated (the review of 2026-12-12 found a helper file
  beside one regrading every Try). A script without the field needs the world (`Checks.NeedsWorld`): the verifier when the Try is
  made, Harbor's regrade when it changes. This is an exception carved out of leaning on Harbor, made knowingly:
  Harbor's verifier has no transcript and costs a container a Stage, and the loop Auspex is for (send it, read the
  Tries, write Checks for what was seen, dial it back) needs a Check written after the fact to be free. World
  scripts are for requirements known before any Try. `reads` is in `Standard.Hash` like any field of a spec.
  `auspex check` (`Grade/CheckTrial.cs`) is how a Check is tried: it calls `Checks.Evaluate` and writes nothing but a
  judge's `verdicts/` files; anything new there must keep writing no `checks.json` and no grade. `Ingest.Trial`
  copies a service's evidence into the Attempt (`evidence/<service>/`), and `Ingest.EvidenceFile` reads an earlier
  Attempt's where Harbor left it; `publish` takes none of it.
- **A practice run ends by saying what to read** (2026-12-11; `Verbs.ReadFirst`): each Stage's tool calls, ending and
  last message, in the agent's words and with none of Auspex's.
- **Practice is read, never counted** (slice 2 of `whole-configurations-build.md`, 2026-12-05; called a look until
  2026-12-06, when the user had it made a property of a Try under a plainer word). `run --practice` makes one Practice
  Try of each configuration asked for (`Bank.Missing(practice: true)`), is never stopped (`Stop`, uncommitted files, a
  snapshot git cannot make), and marks its log entry `practice: true` (`BankAttempt.Practice`, which still reads an
  entry marked `look: true`). `Bank.Of` is the bank without Practice, so every reader of it (gaps, stale, the report,
  `compare`, `coverage`, predictions, adoption) never sees one; `Bank.All` has them and numbers new tries after them;
  `Bank.Practice` and `BankSelection.Practice` are them, and `BankSelection.Read` (current and Practice) is what
  `grade` and `friction` read. `list` names them, `stats.json` `practice` counts them, the viewer lists them at
  `/{exam}/practice` (`Measured.Practice`), and `publish --practice` takes them. Anything new that reads the bank
  picks `Bank.Of` unless it grades or reads friction.
- **A try is whole or it is not counted** (slice 3 of `whole-configurations-build.md`, 2026-12-05; the user, after
  lining stages up across tries was gamed out and dropped). Where the stages are not chained (`Parts.Apart`), the
  `stages` part has moved only when the try lacks a stage as it is now (`Parts.Lacking`): the try is stale, "lacks
  stage E", and `StaleAttempt.Lacks` names the stages when nothing else moved, which is what a back-fill would find
  its tries by. Back-fill is not built (the plan's "Back-fill, later" says what it needs); `run` makes whole tries.
  A stage taken out, or narrowed away by its `when`, stales nothing: its attempts are `BankAttempt.Orphaned`,
  left out by `Bank.Of` as Practice Tries are, in `BankSelection.Orphaned`, and handed to nothing that grades or counts. A
  Practice Try is never stale, so its attempt is orphaned only when no stage of that id applies. `Bank.Missing` makes whole
  tries, numbered after every try of the configuration.
- **`run` and `publish` stop when no try of a configuration matches** (slice 4a of `whole-configurations-build.md`,
  2026-12-06). `Stop.Of` is the rule: a configuration asked for (for `publish`, each one named and not retired) with
  tries that are not lost, every one of them stale. It throws `AuspexStop`, which `Program` prints and turns into exit
  3; nothing is made, no log entry written. `run --start-over` passes it; `--practice` never meets it; `list` says when
  `run` will stop. `auspex keep <exam> --part <part> --reason` (`Verbs.Keeping`, `keep/1`) writes
  `exams/<exam>/kept.json` (`Exam/Kept.cs`, `kept/1`, in no hash, not asked to be committed, never outdating a compiled
  check): for a part, a record holding `then` matches an exam holding `now`, on the author's word. `Parts.Moved` and
  `Parts.Lacking` take the entries (`exam.Kept`), which chain (`Kept.Through`); on an exam that is not chained a
  `stages` entry is about one stage (`KeptEntry.Stage`, its two hashes), so a stage taken out later does not undo it.
  A try with no attempt of a stage asked now cannot be kept. Tries matched only through entries are `Kept.Of`: a line
  in `list`, `stats.json` `kept`, a section of `summary.md`, a caution on every comparison that reads them. An entry
  that leads to nothing the exam holds is `Kept.Idle`, said by `list`. So an attempt of a current try may hold a stage
  hash that is not today's, and `Bank.IsOrphaned` goes by the stage's id. An entry may name a `Configuration` (its key)
  and is then about that configuration's tries only (`Exam.KeptFor`, which every reader passes in place of `exam.Kept`):
  a measured entry always, a word given with `--configuration` or `--label`. The viewer says it on the Exam page (2026-12-12), with the report's other cautions.
- **`build` keeps by measurement** (slice 4b, 2026-12-06; `Build.Measure`, said by `Verbs.Measuring`). For each
  configuration with tries that no longer match: every part that moved must be one a start holds entirely
  (`fixture.source`, `lays`; through Harbor `fixture.services` too), every such try must have recorded a start and
  they must be one, and the start built now must be that one. Then the moved parts are kept with `by: "measurement"`;
  otherwise `SameStart.Why` says which failed, with the paths that differ, and nothing is written. Bare, the start is
  `Build.One`'s tree, refused when the exam declares a tree parameter (outside the checkout) or the fixture or a value
  supplies a file git ignores (a tree holds none). Through Harbor it is `Runner.HarborStart`: the task compiled as
  `run` compiles it (the route, nb's layer by its tag from `HarborRun.NbTag`, the relay's ports), nothing built or
  started. For this to be possible the fixture's hash is no longer in the compiled Dockerfile's first line or in the
  commit a checkout starts from, bare or in the image: only its id. A try through Harbor made before that has another
  start than one made after, which is said and stales nothing.
- **An exam's tries are its bank; `run` makes what is lacking.** The bank is
  every try every run of the exam set out to make (`Bank.Of`, which reads the
  log entries' lists, so a directory no entry lists is not seen). A try is
  current when every part of its record is today's, and stale otherwise
  (`Bank.Stale`, which names each part that moved). Per
  named configuration, missing is the exam's `tries` less its current
  tries that were not lost (`Bank.Missing`); a new try is numbered after
  every try of that configuration, and filed under an id of its own,
  `bank/<exam>/tries/<try id>/` (directly under `bank/<exam>/` for one made before 2026-12-06, read where it is:
  `Layout.Try`). Nothing is continued: a try whose run died, or
  that lost a stage, is made again whole by the next `run`, and its
  directory stays. `grade`, `friction` and `report` read the current tries
  and list the stale ones; a new or changed check is a regrade of every
  current try, never a rerun, except a script check through Harbor, whose
  verdicts are graded again in Harbor's verifier by the next `grade` (`Run/Regrade.cs`), and are `outdated` only
  where that cannot be done.
- **What a try meets is kept, and marked when it was not committed** (the user, 2026-12-03; the snapshot, slice 1b of
  `whole-configurations-build.md`, 2026-12-05). `Runner.Start` takes `Snapshot.Take` before anything is made and
  the log entry records it (`snapshot`); a root that is no repository (the tests' temp roots) gets none and no word. A snapshot
  git cannot make stops the run when files are uncommitted, since nothing can make that copy afterwards (the user,
  2026-12-06), and is a warning when all is committed.
  `run` no longer refuses: `Verbs.Run` prints `Uncommitted.Said` for the files of the exam's directory or of a
  fixture's not in git's HEAD as they are (`Uncommitted.Files`), and `--uncommitted` does nothing for one version.
  `Runner.Run` records the list it is handed in the log entry (`uncommitted`). The files Auspex writes beside an exam
  (`combinations.json`, `retired.json`, `predictions/`), a fixture's `source.exclude` directories and `Tree.Litter`
  are not asked for; an ignored file is, since a hook can read it. A try of such a run is counted and marked: `list`,
  the report (`stats.json` `uncommitted`, a section of `summary.md`) and every comparison's cautions carry
  `UncommittedTries.Sentence`, which names the snapshot's ref when there is one, and `publish` leaves the try out,
  says so first and publishes the rest (`left_out`). An entry from before 2026-12-04 has no list and is read as
  committed. The viewer says it on the Exam page (2026-12-12), not on a Try's own. `exams-seen/` is still written: adoption reads it, and a
  published root has no repository.
- **Reports are stamped and kept.** `report <exam>` writes
  `reports/<exam>/explore/`; one already there is moved into a directory
  named by its build time beside it. `stats.json` `built_from` is the
  stamp (`Stamp.Of`), which also says when one configuration's tries came from runs under different conditions.
- **Validation says "not yet" rather than silently skipping**: `answer_json_schema`, `max_cost`, a secret
  parameter through Harbor. A stage's
  `oracle` runs on nb only: bare, as nb's in-process oracle (its
  directives prepended by `Runner.OraclePrefix`); on Harbor, as
  `Harbor/oracle_user.py`, the simulated user, whose record ingest lines up
  with nb's trajectory (`Ingest.Oracle`). A vendor's agent beside a stage with a sheet
  is refused: Harbor leaves it no ATIF. A try with an answer sheet goes through Harbor only when it is
  one stage (`HarborCompile.Plain`): it is then compiled as a plain Harbor task, with no steps, and run by the
  single-task path into the try's layout (`Runner.RunAgentTask`), since the simulated user answers a task and never
  a step. A try of several stages with a sheet among them is refused through Harbor, and says to give it one stage
  (a stage's `when`) or to run it bare. An oracle's turn is a user step whose `extra.source` is
  `oracle`, with the sheet entries it answered from in `extra.keys`, the same bare and bridged; a question the oracle
  did not answer leaves no turn, only the ending (`oracle_miss`, `oracle_budget`), which through Harbor is in
  `core.json` and not in nb's own trajectory. The viewer shows the turn as the oracle's and says the ending.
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
- **An Analysis is someone's, and nothing a Try meets** (`project/plans/analysis.md`, 2026-12-10; decision 17 of
  `axes.md` cut "your agent's analysis" from the exam's page, and the user brought it back under these conditions).
  `analysis.md` is the agent's and `analysis.json` is written by `auspex analysis --stamp` and nothing else. Both are
  named in `Layout`, left out by `HarborCompile.ExamDefinition` (so neither outdates a verdict) and by
  `Uncommitted.Files`, and deleted from the copy of the exam compiled into a task's `tests/` (as a Prediction's JSON is, 2026-12-10), since one may say what is
  planted; the exam's hash and `Parts` read a named list of files and never saw them. Anything new that walks an exam's
  directory leaves the two out likewise. No page says an agent's words as Auspex's, nor puts Auspex's words in an agent's: the viewer shows, beside the heading, that it
  is a summary of the findings in its writer's words and who wrote it and when, then the Markdown, and nothing else (the user, 2026-12-13). What moved is read from the
  stamp's pins (`Analysis.Moved`), never declared by the writer, and is for the writer only: `auspex analysis` and
  `list` say it, the viewer never does. A citation is a viewer
  address and nothing else, so a new kind of thing to cite is first a page with an address. `publish` carries both
  files unedited. The lead (before the first heading) is refused over 60 words; the whole is a warning over 500.
- **`exam-authoring` is retired, and an Exam about Auspex grades with the Auspex it shows** (the user, 2026-12-11).
  It graded what an agent wrote with the host's build, whatever the checkout last built, so every commit could move
  verdicts with no hash moving; it pinned docs from before the rename, and had no current Tries. Its directory and
  `fixtures/authoring-*` were deleted (the last commit that holds them is `e934212`); its 36 Attempts by an earlier
  version stay in `bank/exam-authoring/`, read by nothing. A better one is to be built fresh
  (`project/todo.md`, "An Exam on writing Exams, built fresh"). `agent-onboarding` has the shape to copy: Auspex at a
  pinned revision is built inside the Fixture's image and the Checks call that `auspex` in Harbor's verifier, so the
  host's build never grades and a regrade rebuilds from the same pin.
- **The earlier words are no longer gated** (the user, 2026-11-28). `project/gate/old-words.sh` searched every
  tracked file for them until then, and kept the two models from being mixed while both were in the code. After
  slice 7 a review found none left as a concept, and the gate was bending ordinary sentences, so it was removed
  (it is in git history). The vocabulary table above is the rule: for the things it names, use its words. Sample,
  batch, suite and the like are plain English wherever they mean something else, and a comparison's `cell` (one
  Scenario of a comparison, `answer/4`) is its own word.
- **Built to be built on** (`project/plans/remix.md`, 2026-11-27). Other people's code stands beside Auspex: it reads
  the files and calls the commands. Four rules keep what is built ready for that, before anything is promised: a new
  file a person or a program may read carries a schema name and number (`answer/4`, `configurations/5`); a new verb can give
  its answer as JSON and says what its exit codes mean; nothing new under `exams/` or `fixtures/` means something on
  this machine only (that belongs in `auspex.json`); and no new branch on `harbor.engine` outside `Run/Harbor.cs`,
  `Harbor/Compile.cs` and `Exam/Exam.cs`'s `HarborConfig`. The one engine is rootless podman on Arch and Ubuntu.
  Docker was taken out on 2026-12-01 (the git tag `docker-in-core`, its guide `project/archive/docker.md`), and macOS
  is not run. A log entry that names no engine was made on Docker, which was the default then (`ResolvedHarbor`).
- **The runner tests are slow** (nb takes ~2 s to start per stage); filter them
  out while iterating on anything else: `--filter 'FullyQualifiedName!~RunnerTests'`.
