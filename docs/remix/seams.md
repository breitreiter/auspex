# Seams

The places other code can stand beside Auspex. Each has a level, which
the [promises page](promises.md) defines: **named** (the file says its
schema and number), **described** (documented, no number), or
**internal**.

Everything below is under an Auspex root: the directory that holds
`exams/`. Every verb takes `--root <dir>` and otherwise uses the current
directory.

## The files

### The bank: one directory per try

`bank/<exam>/<try id>/` is one try: one configuration, run once through
every stage that applies in it. Each stage of the try is an attempt, at
`bank/<exam>/<try id>/stages/<i>-<stage>/`.

| file in an attempt | holds | level |
|---|---|---|
| `manifest.json` | what this attempt is: `exam`, `configuration` (its key and hash), `stage`, `try` (the try's id), `try_number`, `place`, `values`, `model`, `fixture`, `log` (the run that made it), `started`, `ended`, `duration_ms`, `versions`, `status` | described |
| `status` | one word: `completed`, `failed` or `skipped`; `pending` or `running` while its run is under way | described |
| `trajectory.json` or `trajectory.atif.jsonl` | what the agent did, in ATIF; an attempt has one of them. `trajectory.json` is one JSON document (`schema_version` says which version; `ATIF-v1.7` from the agents Harbor runs). `trajectory.atif.jsonl` is ATIF v2, a record a line, which the built-in harness writes with no container. This is Harbor's format, not Auspex's | the format is Harbor's |
| `transcript.jsonl` | nb's own event stream, on an attempt made by the built-in harness with no container | described |
| `core.json` | Auspex's own count from the trajectory, on an attempt made through Harbor: `exit_reason`, `turns`, `tool_calls`, `denied`, `kinds`, `input_tokens`, `cached_tokens`, `output_tokens`, `cost_usd`, `duration_ms` | described |
| `diff.patch` | what this stage changed in the repository | described |
| `checks.json` | the verdicts of the last grade on this machine, which no report reads, by check name: `result` (`pass`, `fail`, `error`, `needs-judge`, `outdated`, `not-applicable`), `reason`, `describes`, `why`, `script`, `role`, and on a model check `by` (the judge that decided: `judge`, `kind`, `model`, `endpoint` as written) | described |
| `grades/<standard>.json` | the same verdicts kept under the standard they were graded with, and what the report and the viewer read (the one under the standard as it is now; the file is named by the first 16 hex digits of its hash): `standard`, `exam_hash`, `graded`, `checks` | described |
| `verdicts/` | a model check's request, responses and votes | the contents are described; the file names are internal |
| `program.nb`, `program.jsonl` | the program nb was given, as resolved and as compiled | described |
| `reward.json`, `verifier/`, `agent/` | what Harbor's verifier and agent wrote, on an attempt made through Harbor | Harbor's |

A try's `harbor/` directory is the Harbor job as Harbor left it, and is
internal.

What is not in a try's directory: the repository the work was done in.
That is under `.auspex/work/`, and may be gone.

### The log: one directory per run

`log/<id>/entry.json` is what one `auspex run` did: the `exam` and its
`exam_hash`, each configuration it made tries of with its values as they
stood (`configurations`), `stage_hashes`, every attempt it set out to
make with its try's id (`attempts`), `created`, `command_line`, `host`,
`versions`, and the state of the repository. Described.

The bank is what the log entries list. A directory under `bank/` that no
entry lists is not seen by any verb. `exams-seen/<hash>.json` is the
exam's definition as it stood under each hash, kept once.

A try is **current** when the hashes it was made under are the hashes of
the exam today, and **stale** otherwise. `grade` and `report` read current tries only.

### The report

`auspex report <exam>` writes `reports/<exam>/explore/`. A report
already there is moved into a directory beside it, named by when it was
built.

| file | holds | level |
|---|---|---|
| `stats.json` | every number of the report: `scenarios`, `baseline`, `stages` (each check's role), `configurations` (per configuration its tries, what each held, per-stage tallies), `comparisons` (each configuration against the baseline, with a `sentence`), `predictions`, `lost`, `excluded`, and `built_from`, the stamp of what it was built from | **named**, `configurations/7` |
| `results.jsonl` | one row per stage of every current try: `configuration`, `stage`, `try_number`, `status`, `exit_reason`, `usage`, `tool_calls`, `denied_calls`, `duration_ms`, `checks` (name to verdict), `pass`, `reasons`, `labels` | described |
| `summary.md` | the same numbers for a person | internal layout |

Every number is computed once, for `stats.json`. `summary.md` and the
viewer only format it. If you want a number, take it from `stats.json`
and do not work it out again from `results.jsonl`, or your page and the
report will one day disagree.

### The definition

`exams/<exam>/exam.json`, `fixtures/<id>/fixture.json` and the machine's
`exams/auspex.json`, all in [configuration.md](../configuration.md).
Described. Two files beside an exam are named: `retired.json` is
`retired/1`. `predictions/<name>.json` and `built.json` are
described.

## The commands

All in [cli.md](../cli.md). Which of them a program can read:

| verb | answers a program with | level |
|---|---|---|
| `compare <exam> <configuration> [<other>]` | JSON on standard output: one configuration against the exam's baseline (or `<other>`), scenario by scenario and read as one. `verdict`, `confirmed`, `sentence`, `differs`, the tries on each side with their paths, `not_run`, `power`, `cautions` | **named**, `answer/6` |
| `coverage <exam>` | JSON on standard output: where the exam has tries and where it has none | **named**, `answer/6` |
| `retire <exam> … --json` | JSON on standard output: what it did and what is retired now | **named**, `retire/1` |
| `publish <exam> --dir <dir> --json` | a published root in `<dir>`, and JSON on standard output: what was published, which files still name this machine, or which refused it | **named**, `publish/1` |
| `report <exam>` | the files above | as above |
| `grade <exam>` | `checks.json` and `grades/` in each attempt | described |
| `run <exam>` | the tries, and a log entry | described |
| `list`, `build`, `predict` | lines for a person | internal |
| `setup --check` | plain lines for an agent; a line starting `problem:` says what to fix | described |

**Exit codes.** 0 when the verb did what was asked. 1 when it could not,
with the reason on standard error and nothing changed. `setup --check`
exits 1 when it prints a `problem:` line, and `setup` exits 2 when there
is no terminal. That is all there is: `run` exits 0 when it made its
tries even if one was lost, and `compare` exits 0 whatever it found. To
learn what happened, read the answer or the files.

`skills/auspex-answers/` in the repository is written for an agent
answering a person from `compare` and `coverage`: quote Auspex's
numbers, keep each inside its scope, link the evidence.

## Scripts Auspex runs for you

This is how Auspex is extended without changing it: it runs your script
with an environment and reads an exit code.

### A script check

Declared on the exam, a fixture or a stage as
`{ "<name>": { "script": "checks/x.sh", "description": "…" } }`. The
description is required.

- Exit **0** is pass, **1** is fail, **2** is needs-judge. Any other
  exit is `error`, never a fail.
- The first line of output is the reason.
- It runs in the stage's attempt directory.

What it is handed, as environment variables:

| variable | holds |
|---|---|
| `AUSPEX_EXAM`, `AUSPEX_EXAM_DIR` | the exam's id and directory |
| `AUSPEX_FIXTURE` | the fixture's directory |
| `AUSPEX_CONFIGURATION` | the configuration's name; in an exam with several scenarios, `scenario=<id>,<name>` |
| `AUSPEX_PARAM_<NAME>` | each parameter the configuration sets |
| `AUSPEX_STAGE`, `AUSPEX_STAGE_JSON` | the stage's id and its definition |
| `AUSPEX_TRY_NUMBER` | the try's number among its configuration's |
| `AUSPEX_ATTEMPT_DIR` | the attempt's directory |
| `AUSPEX_WORK`, `AUSPEX_WORK_MOUNT` | the repository as the stage left it, and the path the model was told |
| `AUSPEX_TRANSCRIPT`, `AUSPEX_TRAJECTORY`, `AUSPEX_DIFF` | nb's own log (a bare Try), the Attempt's ATIF trajectory (whichever of the two files it has), and the stage's diff |
| `AUSPEX_STEPS` | a script that reads the record only: the trajectory's steps as `read --json` gives them (`steps/1`) |
| `AUSPEX_EXPECT` | the stage's expected values, merged |
| `AUSPEX_RUNNER`, `AUSPEX_NB`, `AUSPEX_NB_CONFIG`, `AUSPEX_CONTAINER` | for hooks and a runner |

Where the try is made matters. On the built-in harness with no
container, a script check runs on your machine whenever you `grade`, so
a new check grades tries already made. Through Harbor, a script check
runs in Harbor's verifier when the try is made, offline, with no
transcript; `grade` reads its verdict back, and if you change the
script the next `grade` has Harbor's verifier answer again from what
the Try kept. A script that says `"reads": "record"` is the exception:
it runs on your machine over the Attempt's files, with no workspace,
and `auspex check <exam> <check>` asks it (or any Check that reads the
record) of Tries already made with nothing graded, as `check/1`.

### Hooks

`hooks.configuration` runs once around a configuration's tries, and
`hooks.try` once around each try, each a setup and a teardown script
with the same environment. Teardown runs whenever setup ran. A `try`
hook is refused where a value runs through Harbor. Described, in
[configuration.md](../configuration.md).

### The runner

An exam's `nb.runner` names a script that starts the built-in harness
somewhere else, such as a container your hooks made. It gets the
compiled program on standard input, the stage's environment, and nothing
on its command line; it must run `nb --output jsonl -` with that input
and exit with nb's exit code. Described, in configuration.md under
"Running bare nb in a container".

## The machine's config

`exams/auspex.json` says what is true of one machine: where the built-in
harness is, where each vendor's agent sends its model calls, the
container engine, and the judges. `--config <file>` on `list`, `run` and
`grade` reads another file in its place, so one exam runs on two
machines unchanged.

### A judge is a wire shape

A model check names a judge, and a judge is an endpoint by the shape of
its requests, not by vendor:

- `chat`: an OpenAI-dialect chat completions endpoint and a model name.
- `systemone`: a System One endpoint, which answers typed questions with
  probabilities.

Anything that speaks one of the two can be a judge, including a server
of your own. Endpoints and keys may be `${VAR}` and are resolved only
when `grade` runs.

### The engine

`harbor.engine` is `podman`, the default and the only value; anything
else is refused, `docker` and `modal` with where their code went. There is no extension point. In the
source, what depends on the engine is kept to three files: `Run/Harbor.cs`
(the engine's checks before a run, the image for the built-in harness),
`Harbor/Compile.cs` (what a try compiles to) and `HarborConfig` in
`Exam/Exam.cs` (the setting). See
[Run on another engine](recipes/another-engine.md).

## What is not a seam

- **The viewer.** It serves pages to a person on the loopback interface,
  behind a token it prints when it starts. It has no API. It reads the
  same files listed above, so a page of your own can too.
- **The C#.** Every type is internal. The viewer calls a handful of them
  directly, which is a convenience of living in the same repository and
  not something to copy.
