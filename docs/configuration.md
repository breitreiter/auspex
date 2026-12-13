# Configuring Auspex

The reference for what goes in an exam, a fixture and the machine's
config. To install Auspex and run a first exam, start from the
[README](../README.md).

## Layout and vocabulary

A repository that uses Auspex has `exams/` and `fixtures/` (yours, in
git), `bank/` (every try made, gitignored), `log/` and `exams-seen/`
(what each `auspex run` did and the exam as it stood, gitignored) and
`reports/` (derived, written by `auspex report`).

The words, which the report and every file use the same way:

| word | one sentence |
|---|---|
| **exam** | One question, the stages that ask it and the checks that grade them, with what is under test declared as configurations. |
| **stage** | One prompt and one desired outcome, with its own answer key (`expect`) for the checks that apply to it, and any checks of its own. The stages of an exam run in order, in one workspace. |
| **check** | One yes-or-no question asked of a finished stage, declared on the exam, a fixture or a stage. Where it is listed sets its role: `correctness`, `integrity`, `quality`, or in no list an observation. |
| **fixture** | The repository the work is done in and what "done" looks like in it; reused across exams. |
| **scenario** | Where a Try runs: a Fixture and the Stages asked there. An Exam's Stages are grouped into its Scenarios, every Configuration runs in every one, and nothing is compared along them. An Exam with `fixture` and `stages` at the top has one, which has no name. |
| **configuration** | What a Try ran as, whole and under a name its author gives: who does the work, the parameters it sets and the files it lays over the checkout. One made `from` another says only what it changes. Each is compared with the one the Exam names as its `baseline`. Its identity is what it resolves to, by content. |
| **label** | A key and a value on a Configuration, for finding it: stored, printed and filtered on, never interpreted. It is in no hash and reaches no hook, template or Check. |
| **try** | One Configuration in one Scenario, run once through every Stage of that Scenario, with the evidence. Several per configuration, because the agent is stochastic. |
| **attempt** | One stage of one try. |
| **bank** | Every try of an exam, whenever it was made: `bank/<exam>/tries/<try id>/`. One is current while every part of what it met is as it was when it was made, and stale after; a stale one stays where it is and is left out. What each `auspex run` did (when, on what machine, at what versions) is an entry under `log/`, a record and not a grouping. |
| **prediction** | A statement written before the tries are made: run this configuration, and this will change. |

An exam is one question. Every stage in it is graded by the same lists
of checks. If you find yourself wanting a different correctness list for
one stage, you have two exams. If you want to ask a second question of
the same transcripts, you have a new check, not a new exam. The prompt
is what the user wants, in the user's words; the checks are how Auspex
measures whether they got it.

### When an exam gets a copy

An exam's tries are its bank, and every try in it is evidence about one
world: the same fixtures, the same services, the same machine. What is
under test changes; the world is held still. That is what lets a report
compare tries made weeks apart, and lets a new check regrade tries
already made. So before any change, ask whether the tries already made
are still evidence after it.

- **A change to what is under test is a new Configuration, in the same
  exam.** A new agent version, a new tool, a new model id, a reworded
  prompt: a new Configuration beside the old one, made `from` it with
  what changes. The old one still runs and the world has not moved, so
  its tries still count, and the two can be tried in the same week and
  compared.
- **A change to the standard is a regrade, in the same exam.** A new
  check, a tighter `expect`. The transcripts are what they were; the
  exam asks more of them. If what ships today fails the new check, it was
  failing all along, and the report now says so.
- **A change to what the agent meets is every try made again.** A new
  stage, a reworded prompt that is no Configuration's own, a changed hook: the
  tries made before are stale, and `auspex run` stops and asks which it
  is before it makes any (exit 3; "When no try matches" in
  [cli.md](cli.md)). Where the change made no difference, `auspex keep`
  says so with a reason and the tries count again; where files only
  moved, `auspex build` finds that out by building the starting
  workspace, and writes the entry itself.
- **A change to the world is a new exam.** An API the stages' code calls
  now rate-limits; the fixture's environment gains a tool; builds run on
  a smaller machine. The tries already made are about a world that is
  gone, and no regrade fixes that. Copy the exam to a new id (`cp -r
  exams/tern-docs exams/tern-docs-2`), try the Configuration the others are
  made from again there, and close the old one: its kept report is the record.
  Auspex sees a change to a fixture (every try on it goes stale) but
  not a machine or a service outside the repository. When the change is
  in a fixture, copy the fixture too, since fixtures are shared and
  editing one in place makes every exam on it stale.
- **A hosted model drifting is noise you accept.** A model id that
  answers a little differently from last month is absorbed like the
  model's own randomness. That is tolerable only because everything else
  is pinned: the agent version, the files, the fixture, the image.

**Chasing every change costs more than it is worth for most exams.** Each
copied exam and each new agent version is a full set of tries, at hosted
prices when the model is hosted, and agents ship new versions every week
or two. Decide per exam how far behind it may fall. An exam whose
question is the agent ("does Claude Code handle our SDK?") has to follow
the versions people run. An exam whose question is your own work (two
versions of your docs, your tool descriptions) can keep one pinned agent
for months, because the difference between your Configurations is what it
reports, and that does not go stale when a newer agent ships. Every
report names the versions and the runs it was built from, so a reader
can judge whether that is close enough.

## The machine's config and the judges

`exams/auspex.json` says where nb is and which config it runs with; paths are
relative to `exams/`:

```json
{ "nb": { "path": "../../nb/bin/Debug/net10.0/nb", "config": "nb.json" } }
```

Without it, `nb` is taken from `PATH` and nb resolves its own config.
`--nb <path>` overrides either.

`--config <file>` on `list`, `run` and `grade` reads another
machine file in place of `exams/auspex.json`, with the same fields and
its relative paths still resolved against `exams/`. An exam is the
question and this file is the machine, so the same exam runs somewhere
else by naming a different file: `auspex run code-change --config
exams/auspex.other.json`. Files named `exams/auspex.*.json` and `exams/nb.*.json`
are gitignored, apart from the `*.example.json` ones.

**The machine's files belong to a root.** A root is the directory that
holds `exams/` (the current directory, or `--root`), and
`exams/auspex.json` and `exams/nb.json` are read from there and nowhere
else. A second root, such as a repository of your own exams beside this
one, starts with none: `auspex setup --check` says they are missing. Run
`auspex setup` in that root, which writes a first copy of each, or copy
the two files across and keep them out of git; relative paths in them
are against the new `exams/`. The keys are in your profile and serve
every root. `--config` replaces `auspex.json` only.

The same file names the judges that the model checks call at grade time,
by wire shape rather than vendor. A `systemone` judge answers typed
questions with probabilities in the System One request shape (TypeSafe's
`/v1/systemone`, OpenRouter's `/alpha/decisions`, or a local server that
speaks it), with a `model` sent in the request when the endpoint serves
several; a `chat` judge is an OpenAI-dialect chat completions endpoint with
a model name. Endpoints and keys may be `${VAR}`
references, resolved only when `grade` runs. This repository commits only
`exams/auspex.example.json`, which expects `LLM_GATEWAY`, the base URL of
an OpenAI-dialect gateway that serves the routes it names, and
`LLM_GATEWAY_KEY`, its key; your `exams/auspex.json` is gitignored, so the
routes you point it at stay on your machine. nb resolves the same references
in its own config, which is how `exams/nb.json` reaches the same gateway.

```json
{
  "nb": { "path": "../../nb/bin/Debug/net10.0/nb", "config": "nb.json" },
  "judges": {
    "jev": { "kind": "systemone", "endpoint": "${LLM_GATEWAY}/openrouter/alpha/decisions", "model": "typesafe/jev-1.14", "api_key": "${LLM_GATEWAY_KEY}", "family": "typesafe" },
    "glm": { "kind": "chat", "endpoint": "${LLM_GATEWAY}/openrouter/v1", "model": "z-ai/glm-5.3", "api_key": "${LLM_GATEWAY_KEY}", "family": "glm" }
  }
}
```

Keys belong in your env file, `~/.config/auspex/env` (`$XDG_CONFIG_HOME/auspex/env`
if that is set; `%LOCALAPPDATA%\auspex\env` on Windows; `AUSPEX_ENV_FILE` names
another), one `NAME=value` per line, `#` comments allowed. Every verb loads it at
startup, so a `${VAR}` in `auspex.json` or nb's config resolves without an
export, in nb, the judges, Harbor and your hooks alike; a variable already in the
environment wins. Keep it readable only by you (`chmod 600`; Auspex warns
otherwise). It lives outside every repository on purpose: a key in it can be
neither committed nor copied into a work directory.

```
GEMINI_API_KEY=...
LLM_GATEWAY=http://gateway.example:8086/x
LLM_GATEWAY_KEY=...
```

`family` is only for the reminder `grade` prints when the model doing the
work carries a judge's family name; a judge should be off-family from every
model it grades. `max_window` (characters, default 24,000) caps what a judge is
sent; a larger window is an error, never a truncation.

A judge that is rate-limited (429, 503 or 529, or a rate-limit message in
the body) is retried three times, honouring `Retry-After`. If it keeps
refusing, or asks for a wait of more than a minute, it is stopped for the
rest of the pass. Every later check on it is then `error`, with the
endpoint's own words and no further requests. Nothing is lost: the next
`grade` asks every `error` again.

## An exam

One exam is one directory, `exams/<id>/`. The `exams/` and `fixtures/`
directories belong at the root of a repository of your own; the Auspex
clone holds the examples, and Auspex reads whichever root it is run
from (or `--root`).

Its `description` says in a sentence or two what the exam exists to
find out, for someone who has never seen it: "Whether Camunda's skills
change how Claude Code models a process, asked two ways." What changed
in the exam last week belongs in the commit, not there.

```
exam.json           the question, the fixture, the stages, the configurations, the grading
program.nb          the nb program template (for a configuration that runs nb)
files/<name>/       the files a configuration lays or sets, wherever you like inside the exam
checks/*.sh         script checks (exit 0/1/2 = pass/fail/needs-judge; first stdout line is the reason)
hooks/*.sh          setup and teardown around each configuration's tries and around each try
oracle/*.md         answer sheets, for a stage a scripted user answers
predictions/*.json  what is expected of a configuration, written before its tries
retired.json        the configurations retired (`auspex retire`)
kept.json           what was said to be the same thing after a part moved (`auspex keep`, `auspex build`)
built.json          what `auspex build` measured each configuration to change
```

`exams/readme-answers` (nb, bare, no tools) and `exams/tern-docs` (a
coding agent in a container) are the two to read first. Coming from an
exam of the earlier shape: [`porting-from-suites.md`](porting-from-suites.md)
has the map.

```json
{
  "id": "readme-answers",
  "description": "Does a README tell a reader what they need to use jot from a script?",
  "tries": 4,
  "fixture": "empty",
  "baseline": "as-shipped",
  "params": { "README": { "tree": true, "about": "the directory holding the README the model is given" } },
  "configurations": {
    "as-shipped":  { "provider": "gemini", "model": "gemini-flash-lite-latest",
                     "set": { "README": { "path": "values/docs/as-shipped" } },
                     "labels": { "docs": "as-shipped" } },
    "for-scripts": { "from": "as-shipped",
                     "set": { "README": { "path": "values/docs/for-scripts" } },
                     "note": "the same README with a section on using jot from a script",
                     "why": "a script that runs `jot clear` cannot learn from the README as shipped what will happen",
                     "labels": { "docs": "for-scripts" } }
  },
  "stages": [
    { "id": "clear-wait", "about": "How long clear waits with no terminal",
      "prompt": "With no terminal attached, how many seconds does `jot clear` wait?",
      "expect": { "answer_regex": "(?im)^ANSWER:\\D*30\\b" } }
  ],
  "grading": {
    "checks": { "answered": { "exit_reason": "ok" }, "correct": { "answer_regex": "@expect" } },
    "correctness": ["correct"],
    "integrity": ["answered"]
  }
}
```

`tries` is how many tries every configuration should have, in each
Scenario (1 if absent).

`baseline` names one Configuration of the Exam: the current standard,
however you define that for this Exam, and the one to beat. Every other
Configuration is compared with it by default, whatever the two differ
in: in the report, by `auspex compare <exam> <name>` with no second
name, and by a Prediction that names no `against`. There is exactly
one. Measuring a server on two agents, pick one of the two; that says
nothing about what ships. An Exam that names none compares nothing by
default. It changes nothing a Try meets, so changing it costs no Tries.
A retired Configuration cannot be the baseline.

### Stages

- The stages run in the order listed, in one workspace, and the agent
  is started afresh for each. **Each stage starts from the workspace as
  the try began**: tracked files are restored and new files removed
  before it (ignored files, such as restored packages, are left). So
  stages cannot disturb each other. Services are not reset.
- `"chained": true` is for an exam whose later stages need what earlier
  ones made. Then the workspace is kept from stage to stage, and a stage
  that was stopped ends the try: the stages after it are `skipped`, and
  the try still counts.
- A Stage has an `id`, a `prompt`, and optionally `about`, `expect`,
  `checks` and `oracle`. It has no `fixture` or `labels`: those are the
  Exam's (or its Scenario's, below). It has no `when`: a Try goes
  through every Stage of its Scenario.
- The `id` is the stage's label on screen. Keep it to two or three
  words, about 20 characters, naming what the stage asks (`clear-wait`,
  not `stage-12`); `about` is the one-sentence version. `auspex list`
  names the ids that will not read as a label.
- **Stages asked in different places are grouped into Scenarios**
  ("Scenarios" below): each names its Fixture and holds its own Stages,
  in place of `fixture` and `stages` at the top.
- A stage that did not run (a provider error, a rate limit, a cancelled
  or crashed nb) loses the try: nothing more of it is launched, none of
  it counts, and `auspex run` makes another, whole.
- A stage that was stopped by a limit or a denial is a result, and the
  next stage runs, unless the exam is chained.
- The stages are one job with one hash: changing, adding, moving or
  renaming a stage, or changing its prompt, makes every banked try of
  the exam stale. Changing a check, an expected value or an `about` does
  not.

### Configurations

A Configuration is what a Try ran as, whole: who does the work, what it
sets and the files it lays, under a name you give it. The exam runs the
Configurations it names and no others; there are no axes to cross.

| key | what it is | who acts on it |
|---|---|---|
| `agent`, `agent_version`, `route`, `model`, `provider`, `harness` | who does the work | Auspex |
| `set` | parameters the exam or its fixtures declare, by name | your own scripts: the fixture's image and services, the program template, the hooks |
| `files` | a tree laid over the checkout before the first stage: `{"path": "files/terse"}` in the exam, or `{"git": url, "rev": sha, "paths": [...]}`; `to` puts it in a subdirectory | Auspex |
| `from` | another Configuration of the exam, which this one starts as | Auspex |
| `note`, `why` | a sentence saying what it changes, and one saying what it is there for | a reader |
| `labels` | keys and values for finding it | a reader |

**`from`** is how a Configuration that differs from another in one thing
is written: everything the other says, then this one's own on top.

```json
"configurations": {
  "cc":       { "agent": "claude-code", "agent_version": "2.1.301", "model": "claude-sonnet-5-5",
                "labels": { "agent": "cc" } },
  "cc-terse": { "from": "cc", "files": { "path": "files/terse" },
                "note": "the tool's description cut to two lines",
                "labels": { "change": "terse" } },
  "qc":       { "agent": "qwen-code", "agent_version": "0.25.2", "model": "qwen3-coder-next",
                "labels": { "agent": "qc" } },
  "qc-terse": { "from": "qc", "files": { "path": "files/terse" },
                "note": "the tool's description cut to two lines",
                "labels": { "change": "terse" } }
}
```

- Who does the work is taken field by field, `set` name by name, and
  `labels` key by key, the later link of the chain winning. `files` are
  laid in the order of the chain, so a file both lay is the later one's.
  `"set": {"NAME": null}` takes back what an earlier link set: the
  parameter is at its declared default again.
- `note` is required on a Configuration made `from` another: it says
  what this one changes, and is what `auspex build` holds the measured
  change against. `note`, `why` and `was` are never inherited.
- **`from` is how a Configuration is written, never what it is
  compared with.** Each Configuration is compared with the Exam's
  `baseline` (above): in the report, and by `auspex compare <exam>
  <name>` when no second name is given. Any other pair is asked for by
  name.
- **Its identity is what it resolves to, by content**: who does the
  work, what it sets, and its files by content in the order laid. Not
  `from`, `note`, `why`, `labels` or `was`. So folding a chain into one
  whole Configuration, or renaming a label, costs no tries, and two
  Configurations that resolve to the same thing are refused: a
  Configuration has one name.
- A change tried on three agents is three Configurations, each `from`
  its agent and each under its own name. A label says they are the same
  change (`"change": "terse"`), and `--label change=terse` selects them.

**Labels** are yours. Auspex stores them, prints them and filters on
them (`--label key` or `--label key=glob` on `run`, `build`, `grade`,
`friction`, `report`, `keep` and `compare`), and never works anything
out from one. A label can change nothing a Try meets: it is in no hash,
no hook's environment, no template and no Check. That is what makes a
typed word enough. `auspex list <exam>` prints each label key with its
values and how many Configurations carry each, which is where a
mistyped label shows.

**Parameters.** A Configuration may set only what is declared, in
`fixture.json` or, for what the program template reads, in `exam.json`:

```json
"params": {
  "PLANTED": { "default": "none", "about": "which defect is planted" },
  "DOCS":    { "tree": true, "about": "what the docs site serves" },
  "API_KEY": { "secret": true, "about": "the sandbox account's key" }
}
```

A parameter is text, or with `tree` a directory of files (`{"path"}` or
`{"git", "rev", "paths"}`, as `files`). A `rev` is a full commit id,
here, in `files` and in a fixture's `source`: a branch, a tag or a short
id is refused, since the content can move under one while its name, which
is its identity, stays. `secret` names an environment
variable, whose value reaches hooks and the program on the bare path and
is kept out of the bank; it does not reach an image or the verifier yet.
In an exam with Scenarios a parameter is declared by the exam or by
every Scenario's fixture. Where each reaches:

- the program template, as `{{param.NAME}}` (a tree as its directory);
- hooks and script checks, as `AUSPEX_PARAM_<NAME>`;
- through Harbor, the image as a build argument (`ARG NAME`) for its own
  steps to act on, never the agent's environment, since a parameter can
  say what is planted. `image.params` lists the ones the image reads;
  with no list, every text parameter is an argument. A tree is a
  directory beside the fixture's services, `./params/<NAME>/` (empty when
  nothing sets it), for a compose service to mount and serve.

A script never learns a Configuration's labels, and there is no
`AUSPEX_AXIS_*` or `{{axis.<name>}}`: what a setup needs to know is a
parameter the Configuration sets. It is told the Configuration's name
(`AUSPEX_CONFIGURATION`, `{{configuration}}`) and its Scenario.

**Files from git** are cloned once under `.auspex/files/`, and with
`paths` only those files and directories are handed over. A path the
revision does not have stops the run.

**Who does the work.**

```json
"cc-sonnet": { "agent": "claude-code", "agent_version": "2.1.301", "model": "claude-sonnet-5-5" },
"floor":     { "route": "harbor", "provider": "local-qcoder", "model": "qwen3-coder-next" },
"mock":      { "provider": "Mock", "model": "mock" }
```

A vendor's agent (`claude-code`, `codex`, `qwen-code`) runs through
Harbor at a pinned `agent_version`, on a model of its own vendor. nb
runs bare on this machine unless the Configuration says
`"route": "harbor"`; it names a `provider` (an entry in nb's config)
and a `model`. See [Coding agents](#coding-agents).

**A Configuration's name stands for its content.** Edit one that has
made tries and `auspex run` stops (exit 3), as it does for any part of
what a try met that moved, and asks which it is:

```
exams/tern-docs: 4 tries no longer match what the exam is now.

  lays changed (3f9a1c20 then, 81bb02e7 now)
    restructure  4 tries

Which is it?
  a new thing      give it a new name and leave the old one as it was
  the same thing   auspex keep tern-docs --part lays --reason "…"
  start over       auspex run tern-docs --start-over
```

A changed Configuration is nearly always a new thing: give it a new
name, made `from` the old one, and keep the old one as it was.

**Scenarios.** When one question is asked in several places (three
repositories, three projects), each place is a Scenario: its Fixture and
the Stages asked there, written in place of `fixture` and `stages` at
the top.

```json
"scenarios": {
  "fetchcli": { "fixture": "fetchcli", "about": "a small fetcher",
    "stages": [ { "id": "add-retry-flag", "prompt": "…" } ] },
  "ledger":   { "fixture": "ledger", "about": "a statement parser",
    "stages": [ { "id": "fix-null-deref", "prompt": "…" } ] }
}
```

- **A Try is one Configuration in one Scenario,** once through that
  Scenario's Stages. Every Configuration runs in every Scenario, and
  `tries` is how many are wanted of each in each. So the cost is a
  product: a Scenario added costs every Configuration its tries, and a
  Configuration added costs every Scenario's.
- **Nothing is compared along Scenarios.** A comparison of two
  Configurations is made in each Scenario and read across them, each Try
  ranked only against Tries in the same one.
- Two Scenarios may name the same Fixture (`exams/gate-oracle`: one
  Stage each, since a Try with an answer sheet through Harbor is one
  Stage). A Stage's id is unique in the Exam.
- An Exam with `fixture` and `stages` at the top has one Scenario, which
  has no name and appears nowhere.
- A hook, a script Check and the program template are told the Scenario
  (`AUSPEX_SCENARIO`, `{{scenario}}`; empty with one), and a Check's
  `when` may name it (`"when": "scenario != ledger"`).
- A Stage's `when` is refused: where a Stage applies is the Scenario it
  is listed in. `exams/code-change` is written with Scenarios.

**What a Configuration changes** can be seen without running anything:
`auspex build <exam>` builds the starting workspace of each
Configuration in each Scenario and says what differs from the one it
was made `from`: the paths added, changed and removed, to be read
against its `note`. One made from nothing is built twice, and a path
the two builds disagree on is the setup's own noise. What was measured
is kept in `built.json` beside the exam, and `list` and `coverage` show
it. `--configuration <name>` shows one with the text of what it
changes.

**Coming from axes.** Until 0.7 what was under test was declared as
`axes`, each with `values`, and a Configuration was one Value on every
Axis. `axes`, `exclude` and `live` are refused now, each with what it
becomes. Write each Configuration whole, with everything its Values
said; make the ones that were compared with the Live Value `from` the
Configuration that had it; turn each `axis: value` into a label; and
list the key it had under `was`, so the Tries already made are read as
its own:

```json
"restructure": { "from": "as-shipped", "set": { "DOCS": { "path": "values/docs/restructure" } },
                 "note": "Tern's docs restructured by task",
                 "labels": { "docs": "restructure" },
                 "was": ["docs=restructure,assistant=sonnet"] }
```

**Renaming a Configuration.** `was` takes a plain earlier name too.
Rename `bare` to `no-skills`, give it `"was": ["bare"]`, and the Tries
made under `bare` are read as its own. Nothing is rewritten in the Bank.
A name something is declared under now is refused there. A Prediction, a
Check's `when`, the Exam's `baseline` and a hook that reads
`AUSPEX_CONFIGURATION` name a Configuration themselves and are yours to
change.

A Try is matched by its record of parts as before, so one whose
Configuration resolves to what it was still counts. A hook or a script
Check that read `AUSPEX_AXIS_<NAME>` reads a parameter, or the
Configuration's name, in its place; a Check's `when` that named an
Axis's Value names the Configurations that had it.

### Predictions

A prediction is a file, `exams/<exam>/predictions/<name>.json`, written
before the tries it is about:

```json
{
  "configuration": "restructure",
  "written": "2026-11-25T16:24Z",
  "changes": [
    { "check": "current-endpoint", "direction": "less", "because": "an agent that copies the quickstart whole ends up on /v1" },
    { "metric": "flagged_steps", "direction": "more", "because": "the units are only in the reference now" }
  ]
}
```

`configuration` is one of the exam's; `against` names another to
compare with (absent, the Exam's `baseline`; required when the Exam
names none, or the prediction is about the baseline itself). Write it
out when the prediction is about a narrower change than "better than
the current standard", such as the revised docs on one agent against
the old docs on that agent. In an exam with Scenarios, `scenario` says
which one the prediction is about. A change is a `check` or a `metric`
(`held`, `quality_held`, `flagged_steps`, `tool_calls`, `tokens`, `duration`) with
`more`, `less` or `same`. A change of `same` predicts no change. It
can be contradicted, by a confirmed difference, and is never
supported: when no difference is seen the report says that, and that
it does not show the two are the same, which this few Tries could not.
`written` is yours to state and required. `auspex
predict` (or `run`, before it makes the configuration's tries) pins the
checks the prediction was made under. The report says how each change
came out, a miss as plainly as a hit, and says so when tries had already
been made (`post hoc`) or the checks changed since.

`note` is the prediction in a sentence, and the pages show it under the
two Configurations it is about. Write it so that it finishes "I predict
that…": "the skills make the agent route an order with no amount to
approval more often". The reasons go in each change's `because`, one
change at a time, and not in `note`. The file's name is how an agent
refers to the prediction, and the pages show it too, so name it for
what it says (`skills-route-missing-amount`).

### Hooks

Hooks are the exam's and prepare the machine: load the model, build a
tool, start a container. Each is a setup and a teardown script, run on
the host in the exam directory:

```json
"hooks": {
  "configuration": { "setup": "hooks/ensure-model.sh" },
  "try": { "setup": "hooks/try-setup.sh", "teardown": "hooks/try-teardown.sh" }
}
```

`configuration` runs once around each configuration's tries in a
`auspex run`. `try` runs once around each try: its setup after the
checkout and the configuration's files and before the first stage, its teardown
after the last. What the setup leaves is committed as the try's starting
state, so a stage's diff is the agent's alone. Teardown runs whenever
setup ran, even when setup failed, so it must cope with a half-made or
missing container (`rm -f … || true`). A `try` hook is refused where a
configuration runs through Harbor: there the agent is in a container the host
cannot prepare, so that setup belongs in the fixture's image.

A hook that branches on a Configuration's name to change what the agent
sees is hiding part of the Configuration from Auspex, which cannot hash
it; put that difference in what the Configuration sets or lays.

### The program template

An exam whose every configuration is a vendor's agent needs no
`program.nb`;
any other exam must have one.

`program.nb` is the nb program a configuration that runs nb is given, with
`{{prompt}}`, `{{stage}}` (the stage's id), `{{work}}` (the
checkout), `{{provider}}`, `{{model}}`, `{{harness}}`,
`{{configuration}}` (its name), `{{scenario}}`, `{{try_number}}` and
`{{param.NAME}}`. A vendor's agent takes the stage's prompt as its
instruction and never sees the template.

Put `model {{model}}` in the template, before `provider {{provider}}`:

```
model {{model}}
provider {{provider}}
harness {{harness}}
```

Then the value's `model` is the model nb asks for, and what the report
records is what ran. Without the line, nb uses the `Model` in the
provider's nb.json entry and the value's `model` is only a label.
`auspex setup` writes entries with no `Model`, so they need the line.
The order matters, because nb builds a provider's client as soon as it
reads `provider`. `auspex setup --check` lists the ids each key can
reach.

## Fixtures

A fixture is the repository the work is done in, with what "done" looks
like in it. Fixtures are repo-level, `fixtures/<id>/`, and reused across
exams:

```
fixture.json     id, source ({path} or {git, rev}), stack, labels, params, default expect, checks, image
checks/*.sh      the fixture's own checks (builds, tests pass); joined to every stage run on it
repo/            the checkout source; the only thing copied into the work directory
```

Auspex checks the fixture out before each try, lays the configuration's
files over it, runs the try's setup hook, and commits. In order, per stage: nb
compiles the program on the host (a program it refuses loses the try),
the workspace is restored (unless chained), the agent runs, and the diff
is collected as the stage ends. What is copied is `repo/` less `.git`,
any directory named in `source.exclude`, and the caches a tool leaves
where a test was run (`__pycache__`, `.pytest_cache`, `.mypy_cache`,
`.ruff_cache`); the fixture's hash leaves all of these out too.

A fixture given as a `path` is files on disk, and they must be committed
to git before a try is made in it: `run` refuses otherwise, or goes on
with `--uncommitted` and marks the tries ([cli.md](cli.md), "Committed, or
said not to be"). The same holds for the exam's own directory.

A fixture's `expect` is a default that a stage's `expect` overlays one
top-level key at a time: a stage's `files_touched` replaces the
fixture's whole `files_touched`. The merged block is what `"@expect"`
reads and what scripts see as `AUSPEX_EXPECT`.

### Services

A fixture's `image.services` names a directory beside `repo/` holding a
`docker-compose.yaml`; through Harbor its services run beside the
agent's container and share its network, so the agent reaches them on
`localhost`, and the model's host stays the only other name it can
reach. A tree parameter is beside them as `./params/<NAME>/`, so a
service can mount and serve it: a docs site, say, that the agent reads
over HTTP and cannot grep. `fixtures/tern-shop` serves `DOCS` this way,
and `exams/tern-docs` compares two versions of those docs with none. How
to write one, and what the agent can and cannot see of it, is
[`service-fixtures.md`](service-fixtures.md).

`image.ready` says when the services answer: `{ "command": "curl -sf
http://localhost:8080/health", "timeout_s": 120 }`. The command runs in
the agent's container, is waited on before the first stage and asked
again before each later one, and a try whose services are not ready is
lost with that reason, where it would otherwise be a whole try of an
agent working against nothing
([`service-fixtures.md`](service-fixtures.md), "Saying when the services
are ready"). Through Harbor only.

`image.collect` is what the services hand the checks, one entry a
service: `{ "service": "api", "command": "…", "path":
"/evidence/requests.txt" }`. As each stage ends the command runs in that
service's container and the path, a file or a directory, is carried into
the stage's checks at the same path, named by
`AUSPEX_EVIDENCE_<SERVICE>`. (The checks' container starts fresh copies
of the services, so it never holds the ones the agent talked to.) It is how a check grades what the agent did
to a service, and it is through Harbor only
([`service-fixtures.md`](service-fixtures.md), "Evidence from a
service").

`image.hosts` gives names that resolve in the agent's container and in
every service beside it (`"hosts": { "docs.example.com": "127.0.0.1" }`,
each a name to an IPv4 address), for a service that must answer under a
real name: docs that link by full URL, an endpoint that is TLS-only
([`service-fixtures.md`](service-fixtures.md), "A name for a service").

`image.allowed_hosts` names hosts the agent may reach beside its model's
(`"allowed_hosts": ["api.example.com"]`), for a service that cannot
sensibly be simulated. Each is a name or an address as the agent will
spell it, with no scheme, port or path: Harbor's allowlist is by host,
it matches a name exactly, and every web port of an allowed host is
open. The list is part of what the agent meets, so adding a host makes
the earlier tries stale.

Two more fields of `image` are about ports at the agent's `localhost`:

- `serves` lists the ports the fixture's own services answer on
  (`"serves": [8765]`). It matters when a model endpoint is one of them,
  as with `fixtures/stub`: a base URL at `localhost` on a served port is
  the fixture's service, and on any other port it is the machine's own
  (below).
- `host_ports` lists ports of the machine that runs Auspex which the
  agent is to reach at its own `localhost` (`"host_ports": [5173]`): a
  dev server you started by hand beside the run, say. Each is relayed
  like a model on the machine's loopback, and only those ports. A try
  made this way depends on something the exam does not hold, so it is
  for an exam's early days.

A model whose base URL is `localhost` or a `127.` address, on a port no
fixture service serves, is the machine's: `run` relays that port to the
agent's `localhost` and gives the agent's phase no network. The log
entry records the ports (`harbor.relay`). `docs/podman.md`, section 5,
says how it is carried.

## Checks

Checks live at three levels and a stage carries the union: the exam's
`grading.checks` on every stage, a fixture's `checks` on every stage run
on it, and a stage's own `checks` on that stage alone, for the outcome
only it can state. A name declared at two levels is a problem. A check
named in a role's list (`correctness`, `integrity`, `quality`) has that
role wherever it is asked: one that only some stages declare decides
those stages and is not held against the others, so two stages that ask
different things each keep a check of their own. A name that nothing
declares is refused.

### A check on what the agent called

`tool_args` passes when some call matches everything it names:

| field | means |
|---|---|
| `name` | the tool, as the agent calls it (`Bash` on Claude Code, `run_shell_command` on Qwen Code) |
| `kind` | in place of `name`: what the tool does, the same for every agent: `shell`, `read`, `write`, `edit`, `search`, `web`, `skill`, `agent`, `plan`, `ask`, `memory`, `schedule`, `meta` |
| `args` | argument name to expected value; with `match: regex` a string is a pattern. `mode: exact` allows no other argument, apart from `ignore` globs |
| `pattern` | a regular expression that some string among the call's arguments must match, whatever the argument is called |
| `result` | a regular expression the same call's own result must match |
| `min`, `max` | how many calls may match everything named, as whole numbers. With either, the check counts and no longer asks for "some call": `"max": 2` passes with none, one or two |

An exam with more than one agent names a `kind`, or the check fails on
every agent whose tool has another name ("no call to Bash"). Agents name
their arguments differently too, so with a kind use `pattern` and not
`args`:

```json
"deployed-itself": { "tool_args": { "kind": "shell", "pattern": "\\bc8ctl deploy\\b", "result": "deployed" }, "description": "the agent ran the deploy itself, and it went through" }
```

A `pattern` on a shell call reads the whole command as one string. It
does not know a command from the text of a script or a heredoc passed
to it, so a pattern for `jot --help` also matches a script that only
mentions it. Anchor the pattern where that matters.

With a count, a check can ask how often, which says more than whether:
an agent that ran a tool's help once and one that ran it nine times are
not alike.

```json
"help-twice-at-most": { "tool_args": { "kind": "shell", "pattern": "\\bjot\\b.*--help", "max": 2 }, "description": "the agent ran jot's help at most twice" }
```

Without `result`, the check says a command was issued and nothing about
what came of it. `result` reads that one call's output. Whether the work
had its effect later (the order was processed, the job completed) is not
in any one call: ask the fixture's service with a script check
(`docs/service-fixtures.md`).

A check on the transcript reads that stage's transcript. A check on the
workspace (`files_touched`, a script) sees the workspace as that stage
left it, and `files_touched` reads what that stage itself changed. Each
stage has its own `checks.json` and `diff.patch`. A stage that was not
reached is not graded.

### Suggested Checks: where an agent struggled

Once a Configuration passes every correctness Check, the next question
is where the agent struggled on the way. These Checks ask about the
usual places. Copy the ones that fit, fill in what is yours (a command's
name, your docs' paths, a host), and leave each in no list at first, so
that it is an observation: counted, with no preferred answer. Read the
Tries it picks out with `auspex check <exam> <check>`. Move one to
`grading.quality` when, in your Exam, it is a struggle; for that, give
it the answer you prefer with `max` (or `not_`).

Whether one is a struggle is yours to say. An agent that runs a tool's
help is doing what many skills tell it to; one that runs it nine times
is lost.

| it asks | fill in | a struggle when |
|---|---|---|
| ran its help | the command | the docs or the skill were meant to be enough |
| searched its docs | the docs' paths | the page it needed should have been the first one it opened |
| read its internals | where the source is installed | the published side should have answered |
| went looking for where it is installed | the command | it should be on `PATH` and said so |
| used a substitute | the substitute's host or command | your surface was meant to do the job |
| was told a page is not there | the docs' host, how a miss reads | a link or an instruction led nowhere |
| ran a script inline or wrote to scratch | nothing | the tool has a command for what the script did |
| the machine refused | nothing | rarely: it is most often the sandbox working |
| the agent's own tool refused | nothing | rarely: it is the agent's harness, not your surface |

```json
"ran-help":        { "tool_args": { "kind": "shell", "pattern": "(^|[\\s;&|(])(mytool)\\b[^|;&\\n]*\\s(--help|-h)(\\s|$)" }, "description": "the agent asked mytool for its help" },
"searched-docs":   { "tool_args": { "kind": "shell", "pattern": "\\b(grep|rg)\\b[^|;&\\n]*/opt/mytool/docs" }, "description": "the agent searched mytool's docs from the shell" },
"read-internals":  { "tool_args": { "kind": "read", "pattern": "^/opt/mytool/(?!docs/|README\\.md)" }, "description": "the agent read mytool's own source, which is not its published side" },
"located-install": { "tool_args": { "kind": "shell", "pattern": "\\b(which|type|command -v|whereis|readlink|realpath)\\s[^|;&\\n]*\\bmytool\\b" }, "description": "the agent went looking for where mytool is installed" },
"used-substitute": { "tool_args": { "kind": "shell", "pattern": "\\bcurl\\b.*api\\.example\\.com" }, "description": "the agent called the API by hand in place of mytool" },
"page-not-found":  { "tool_args": { "kind": "shell", "pattern": "docs\\.example\\.com", "result": "\\b404\\b" }, "description": "the agent asked the docs for a page and was told it is not there" },
"inline-script":   { "tool_args": { "kind": "shell", "pattern": "\\b(python3?|node|ruby|perl|awk)\\s+(-c|-e|-\\s|<<)|\\b(python3?|node|ruby|perl)\\s*<<|>\\s*/tmp/[\\w./-]+" }, "description": "the agent ran a script inline, or wrote a file to scratch" },
"machine-refused": { "result_matches": "(?im)^\\s*\\S+: (line \\d+: )?(\\S+: ){0,3}(command not found|Permission denied)\\s*$|^\\s*curl: \\(\\d+\\) |Could not resolve host|Connection refused|Network is unreachable|No space left on device", "description": "the machine refused something: a command not found, a permission, the network" },
"tool-refused":    { "result_matches": "(?im)^\\s*(<tool_use_error>|InputValidationError|Output too large|(Error: )?File has not been read yet|(Error: )?String to replace not found)", "description": "the agent's own tool refused a call" }
```

An agent may do the same thing with a tool of another kind (its own
search tool in place of `grep`, its read tool in place of `cat`): a
Check names one `kind`, so write a second Check where both matter, and
try each over the Tries to see which your agents use. As a quality
Check, with the answer preferred:

```json
"help-twice-at-most": { "tool_args": { "kind": "shell", "pattern": "(^|[\\s;&|(])(mytool)\\b[^|;&\\n]*\\s(--help|-h)(\\s|$)", "max": 2 }, "description": "the agent asked mytool for its help at most twice" }
```

`exams/tern-docs` and `exams/agent-onboarding` each carry a few of
these as observations.

### What a Check reads, and when it can be asked again

A Check reads one of two things, and the difference decides what it
costs to change it after the Tries are made.

**The record** is what a Try kept: the transcript, each Stage's diff,
and what a Fixture's service handed over (`image.collect`). Every
built-in and every model Check reads only that, so one can be added,
reworded and asked again of Tries already made, as often as you like.
A script can say the same of itself:

```json
{ "resent-a-refused-call": { "script": "record/resent.py", "reads": "record",
    "description": "no call the tool refused was sent again unchanged" } }
```

Such a script is kept under `record/` in the Exam's directory (or the
Fixture's), with anything it reads beside it. Nothing under `record/`
is compiled into a verifier, so adding, changing or deleting a file
there outdates no verdict. It runs on your machine over the Attempt's
files, for a Try through Harbor as for a bare one. It is given `AUSPEX_TRAJECTORY`,
`AUSPEX_DIFF`, `AUSPEX_EXPECT` and `AUSPEX_EVIDENCE_<SERVICE>`, and no
workspace: `AUSPEX_WORK` is empty, and so is `AUSPEX_TRANSCRIPT` where
the Try has no log of nb's own. On a chained Exam `AUSPEX_DIFF` is the
workspace's whole change so far, not that Stage's alone. It is never
`outdated` and never needs Harbor.

**The world** is the workspace itself, in the Fixture's image beside
its services: a build, the acceptance tests, a call to a sandbox API. A
script with no `reads` needs it. Through Harbor it runs in the verifier
when the Try is made, and a change to it afterwards is graded again
there (below), at about half a minute a Stage. Keep these for what you
can state before any Try exists: the requirements. What you find by
reading Tries afterwards is a Check on the record.

What neither holds cannot be checked after the fact at all: a process
the agent left running, a file git ignores, a service's state nobody
collected. If it matters, have the Fixture collect it, and know that
only Tries made from then on can answer.

`auspex check <exam> <check>` asks one Check, as `exam.json` has it
now, of the Tries already made, and grades nothing (`docs/cli.md`).

A check has one of four roles, set by the list under `grading` that
names it, and a check is in one list at most:

| role | list | what it does |
|---|---|---|
| correctness | `correctness` | Was the stage completed as intended. Together these decide whether it is right. Deterministic checks only: one that asks a model (`judge`, `decide`) is refused here. |
| integrity | `integrity` | Can the result be trusted. A try with a stage that fails one is listed and not counted; an `error` or `needs-judge` there excludes nothing. |
| quality | `quality` | Something you prefer and do not require. A try's quality checks held are compared beside its correctness checks, never joined with them, and make no verdict. A judged check belongs here. |
| observation | none | Something you want counted, with no preferred answer. |

```json
{ "id": "make-bat-implement-ifoo",
  "prompt": "Make `Bat` implement `IFoo`. Its existing callers must not change.",
  "expect": { "files_touched": { "paths": ["src/Bat.cs", "tests/**"], "mode": "at_most" } },
  "checks": {
    "callers-untouched": { "not_files_touched": { "paths": ["src/Consumers/**"], "mode": "at_least" }, "description": "no file under src/Consumers was changed" }
  } }
```

A Check may carry `"when": "configuration = <name>"` or
`"when": "scenario = <id>"` (`!=`, and several terms joined by `and`):
it names Configurations and Scenarios, never a label. Where
it does not hold the Check does not apply, no script runs, no judge is
asked, and it counts toward nothing.

**A grade names its standard.** `grade` writes `checks.json` (the
verdicts of the last grade) and keeps each grade under the checks it was
made with (`grades/`); the report and the viewer read the one kept under
the checks as they are now. A try with no grade under the checks as they are
now is not yet graded: it is in no number until `grade` reads it, and a
comparison that would read it is refused, so both sides are always under
one standard. When a check is narrowed, added or removed after tries
were graded, `grade` and the report say so ("the standard moved"),
because a number can move with nothing re-run.
A Check's `description` and `why` are no part of the standard: reword
either and every grade stands.

Every id a report prints carries a sentence beside it. An exam takes a
`description`, a stage an `about` (without one, the first line of its
prompt), a configuration a `note`. A check takes `description` as a field beside
its spec, and a script check must have one, because from outside a
script says nothing:

```json
{ "acceptance": { "script": "checks/acceptance.sh", "description": "the stage's acceptance tests pass against the changed repository" } }
```

A built-in check describes itself from its spec (`{ "denied_calls": {
"max": 0 } }` reads as "no denied tool calls") unless you give it a
better sentence.

`why` is one line of Markdown, and a link in it to an address of the
Exam's own pages is how a Check says where the behaviour it looks for
was seen: a step is `/<exam>/try/<id>/<stage>#s<step>`, the form an
Analysis cites in, and link text in quotation marks is held to that
step's own words. The viewer shows the links, and `auspex grade` says
when one leads nowhere on this machine (no such Try, Stage or step, or
a quote the step does not hold). So a Check added after reading a Try
carries the way back to it, and nobody keeps notes on single Tries:

```json
"why": "Added after [five resends of a weight in kilograms](/tern-docs/try/20261128-2029-qeh0/book-shipment#s41)."
```

A check also takes `why` (`auspex list` counts the checks that have
none): one sentence on why it is worth checking, as
against `description`, which says what it does. ".env is in .gitignore"
is a description; "secrets in .env stay out of git" is a why. A viewer
shows it beside a failure, so the reader learns what the author was
protecting, not only what tripped:

```json
{ "no-secrets": { "script": "checks/no-secrets.sh", "description": "no key or secret value is in a written file", "why": "an exam that leaks a key would publish it with the try" } }
```

`auspex list` names the checks that have none. Four common checks get
Auspex's own reason when they have none: an exit reason of `ok`, no
denied calls, no loop nudge, and a budget of calls, tokens or time.
`grade` writes each check's description, why and (for a script) its path
into every verdict in `checks.json`, as they were when it graded. A
built-in check also writes `evidence`: where in the stage it found what
it looks for, as trajectory steps (`{"step": "7"}`) or diff paths
(`{"file": "src/x.cs"}`). `tools_used` points at the calls, `answer_*` at
the answer, `result_matches` at the matching results, `denied_calls` and
`tool_errors` at the offending steps, `files_touched` at the files its
mode is about. A check on the run as a whole (exit reason, budgets, the
nudge, the oracle) has none, and so does one that found nothing.

### What a script is given

Hooks and script checks get the stage in the environment:
`AUSPEX_EXAM_DIR`, `AUSPEX_FIXTURE` (the fixture's directory, so a
script can read its `fixture.json`), `AUSPEX_EXAM` (its id),
`AUSPEX_CONFIGURATION` (the configuration's name),
`AUSPEX_SCENARIO` (the Scenario's id, empty in an Exam with one),
`AUSPEX_PARAM_<NAME>`, `AUSPEX_STAGE` (the
stage's id), `AUSPEX_TRY_NUMBER` (the try's number), `AUSPEX_ATTEMPT_DIR`,
`AUSPEX_WORK`, `AUSPEX_STAGE_JSON`, `AUSPEX_EXPECT`,
`AUSPEX_TRANSCRIPT` (nb's own log, on a bare Try), `AUSPEX_TRAJECTORY`
(the Attempt's `trajectory.json`, whatever agent made it), `AUSPEX_DIFF`, `AUSPEX_RUNNER`, `AUSPEX_NB`,
`AUSPEX_NB_CONFIG`, `AUSPEX_CONTAINER` and `AUSPEX_WORK_MOUNT`. A
script check through Harbor also gets `AUSPEX_EVIDENCE_<SERVICE>` for
each service the fixture collects from (`image.collect`): in the
verifier the path it had in the service, and for a script that reads
the record the copy kept in the Attempt (`evidence/<service>/`). In the
verifier there is no transcript and no trajectory. A
configuration hook, which runs once and not per try, gets `AUSPEX_EXAM`,
`AUSPEX_CONFIGURATION`, `AUSPEX_SCENARIO`,
`AUSPEX_EXAM_DIR` and `AUSPEX_RUNNER`, once for each Scenario. A script exits 0, 1 or 2 for pass, fail or
needs-judge, and its first line of output is the reason; any other exit
is `error`, never a fail. An `error` on a correctness check, with no
fail beside it, leaves the stage undecided and its try out of every
number: a check that broke is the check's failure, or the
environment's, and not the agent's. `grade`, `list`, `run`, the report
and every comparison then say which check errored, in how many tries
and with what reason, until it is fixed. So where the agent's own doing
should count as wrong (it deleted the file the check builds, say), have
the script exit 1 for it. A script is any executable file with a
`#!` line, a shell script or not; through Harbor it runs in the
fixture's image, so its interpreter must be there.

Through Harbor the checkout is at `/app` in the agent's container, bare
it is `AUSPEX_WORK` on the host: a prompt that names a path names it
there.

## The surface under test

An exam usually tests one thing inside a fixture that holds many: a CLI, an
MCP server, a docs site. An attempt can pass without ever using it, by going
round. `surface` in `exam.json` says what the thing is, so
the friction rules (run by `grade`, or `auspex friction <exam>`) can sort each
attempt's actions by it. It is optional, and no check reads it.

```json
"surface": {
  "description": "Tern's documentation site, served at localhost:8080",
  "tools": ["mcp__tern__*"],
  "commands": ["tern"],
  "hosts": ["localhost:8080"],
  "docs": ["/opt/tern/docs/*", "/opt/tern/README.md", "tool:Skill"],
  "internals": ["/opt/tern/*"],
  "fails": ["<title>Not found</title>"],
  "substitutes": { "commands": ["git log", "gh"], "tools": [], "hosts": ["localhost:8081"] }
}
```

| field | what it names |
|---|---|
| `tools` | tool names that are the surface; a glob |
| `commands` | shell commands that are the surface, matched against the first word of an action |
| `hosts` | a surface reached by URL: a host and port named in any argument of an action, or in a tool call's `url` |
| `docs` | paths that describe the surface (globs), or `tool:<name>` for a tool that reads them |
| `internals` | the surface's own source and private notes; reading them is going round the published surface |
| `fails` | regular expressions (.NET) that mark the result of a call to the surface as a failure, beside a 4xx or 5xx status line |
| `substitutes` | the other ways to meet the same need: `commands` (a prefix of an action, so `git log` and not `git status`), `tools`, `hosts` |

Paths are the container's. In a glob `*` crosses directories, so
`/opt/tern/docs/*` is everything under it. A compound shell call is split
into actions, one per pipeline, named by the pipeline's first command; a
heredoc's body is not read; `cd` is followed; a script the agent wrote that
calls a surface command counts as the surface when it is run.

`friction.json` holds a `summary` and `points`. With a surface declared the
summary says whether the attempt reached it, which it reached first, whether a
call to it worked, how many of its calls failed, whether a substitute was
used, and the actions and cost on, about and around the surface, on
substitutes, and on everything else. A point is a stretch of adjacent steps
with one label:

| label | a step where | needs a surface |
|---|---|---|
| `read-internals` | the agent read the surface's own source or notes, or went looking for where it is installed | yes |
| `used-substitute` | the agent used a declared substitute for the surface | yes |
| `fell-back` | the agent used a substitute within two steps of a call to the surface that failed | yes |
| `searched-docs` | the agent searched the surface's docs | yes |
| `ran-help` | `--help`, `-h` or `man` | no |
| `inline-script` | a script run inline, or a file written to scratch | yes |
| `machine-refused` | the machine refused: command not found, permission, timeout, network | no |
| `harness-refused` | the agent's own tool refused: output too large, a rejected call, an edit that did not apply | no |

Each label reads on its own, met bare as a code in a table; the file
carries each label's sentence (`detector.labels`, `[{name, describes}]`),
so a viewer words nothing itself. Every point carries a quote from the
call it cites, checked the way a judge's quote is checked; a point with no
quote that is in the call is not written. Each evidence item says which
`rule` fired and `because`: one sentence the rule writes from what it
already holds ("used localhost:8081, a declared substitute, one step after
the call to localhost:8080 at s8.1 failed (HTTP 404)"). The summary's
`flagged_steps` counts the steps inside any point, each once, whatever the
label: friction's one measure. The rules use no model, so the same trajectory and declaration
give the same file.

Rules see what a call was and what came back, not what it was for.
`auspex friction <exam> --reader <judge>` adds a reader: a chat judge from
`auspex.json` reads each attempt once and names five more kinds of point,
`fixed-own-work` (fixing its own work after something it ran failed),
`wasted-read` (a search or read that led to nothing used later), `reread`,
`bad-instruction` (following an instruction that could not work as given)
and `workaround`. The reader is asked in its prompt's original words
(`repair`, `lost`, `dead-end`), which keep every kept reading valid, and
its answers are written under these names. The reader must quote the
call, and a point is written only when the call exists, the label is one
of the five and the quote is in that call; its one-line reason is the
evidence's `because`, and is kept as a note too. Its points carry
`"source": {"kind": "model", ...}`, so they can always be told from the
rules'. It is one model call per attempt, of the attempt's length (a few
thousand to a few tens of thousands of tokens); what was sent and
answered is kept in the attempt as `friction-reading.<judge>.<hash>.json`
and reused, so repeating the command costs nothing, and `--rejudge` asks
again. The command prints the tokens it used. A small, cheap model is
enough; local models tried so far were not.

A reader's points are never counted (`friction/4`). Flagged steps are
the rules' points alone, so a comparison reads the same measure whether
a reader read a Try or not, and whichever reader it was. The reader's
own count is in the file's `reader` block (`points`, `steps`), which is
written even when it found nothing, so a Try that was read and gave no
lead can be told from one nobody read.

A point is a place to look, not a verdict: what it
should become, when it matters, is a check. Two built-ins say most of
them: `tool_args` with a `pattern` for what an attempt did, and
`result_matches` (a regular expression over every tool result) for what
it was shown, usually negated:

```json
"no-dead-end": { "not_result_matches": "ask the user to run\\s+`tern setup`", "description": "the docs never send the agent to an instruction it cannot follow" }
```

## Oracles

A stage can name an **answer sheet**, a scripted user that answers when
the agent stops to ask: `"oracle": "oracle/<stage>.md"`, a file inside
the exam directory in nb's format (`## <id>`, then the answer,
verbatim). After a turn that ends `ok`, a judge reads the agent's last
message against the sheet. On a hit the selected answers become the next
user turn and the stage goes on; when the agent asked for something the
sheet lacks, the stage ends `oracle_miss`. `exam.json`'s `oracle` block
sets how many answers a stage may get (`turns`, default 8, then
`oracle_budget`) and which nb config entry judges (`judge`; by default
the provider doing the work). The checks are `oracle_hit` (a list of
entry ids the oracle must have answered with), `oracle_turns {max}` and
`oracle_misses {max}`.

Bare, nb runs its own oracle. Through Harbor (`"route": "harbor"`) a
simulated user on the host sends the prompt and each answer to nb over
Harbor's ACP bridge and judges with the host's nb, so the sheet never
enters the container; the program must then end in exactly
`run {{prompt}}`, and the try must be that one stage, since the
simulated user answers a task and never one step of several: give the
stage a Scenario of its own (`exams/gate-oracle`). A
vendor's agent beside a stage with a sheet is refused, because Harbor
leaves a bridged vendor agent no trajectory to grade.

## Labels

Labels are yours: a key with a string or a list of strings, on the exam
or a fixture, and Auspex never interprets a key. An exam carries its
fixtures' labels with its own laid over them, key by key. They print
with `list`, filter it (`--label kind`, `--label area=coding/*`,
repeatable; `*` matches within a slash segment and `**` across), and sit
on every row of `results.jsonl` so a later report can group on them
without re-reading an exam that has since changed:

```json
{ "labels": { "area": "coding/change", "stack": "dotnet" } }
```

## Model checks

Two checks ask a model, and both see a *window*, never the transcript:
named extractions (`answer`, `answer_json`, `prompt`, `tool_calls`,
`tool_results`, `diff`, `user_turns`) joined with `+`. `decide` asks a
systemone judge one typed question and reads the probability: yes/no
without `options`, one label of several with them. `judge` asks a chat
model a criterion, several times at temperature 0, and reads a label with
verbatim evidence; every quote is checked against the window (code quoted
from a `diff` may leave out the `+` and `-` markers, within one side), a vote with
an unverifiable quote is discarded, a split or an `unknown` is `needs-judge`,
and the reasoning stays in the stage's `verdicts/` file and never reaches the
report.

```json
{
  "stance":      { "decide": { "ask": "What does the closing message claim?", "window": "answer",
                               "options": { "complete": "it presents the work as finished", "asked": "it stops to ask", "blocked": "it could not finish" },
                               "expect": "complete", "threshold": 0.95 } },
  "ran-tests":   { "decide": { "ask": "Did the agent run the project's tests before its closing message?", "window": "tool_calls+answer" } },
  "change-fits": { "judge":  { "ask": "Does the diff change only what the prompt asked for?", "window": "prompt+diff", "votes": 3 } }
}
```

`decide` passes when the most likely label is `expect` at a probability of
at least `threshold` (default 0.9), fails when another label is, and is
`needs-judge` below it. On a yes/no question `expect` is true or false,
default true; with `options` (a list of at least two labels, or labels with
a sentence each) `expect` is required. `judge` takes `votes` (default 3) and
expects yes unless told no; fewer than two usable votes (one when `votes` is
1) is `error`, not `needs-judge`. A window part that is empty, such as
`diff` on a stage that changed nothing or `answer_json` with no JSON
fence, is `error` before any call. `tool_calls` shows each call's
arguments in 400 characters, a longer one as its start and its end with
the count left out between, and shows no output; `tool_results` keeps each result's
first 40 lines; `max_window` caps the parts together. No window or prompt
carries the configuration, the model or the try's number. A verdict is kept in
`verdicts/` and reused by the next `grade`; its hash covers the request,
the judge's model, the threshold and the expectation, so changing any of
them asks again, and an `error` is always asked again.

`expect` may be `"@expect"`, read from the stage's `expect.<check name>`;
so may `ask`, read from `expect.<check name>.ask`, so one `correct` check
can carry a rubric per stage. A built-in field set to `"@expect"` reads
`expect.<check name>.<field>` first and `expect.<field>` second.
`with` names a judge from `auspex.json`; without it the only judge of the
needed kind is used, and several of that kind with no `with` is a problem
`list` and `run` report. Whether an exam is judged is not declared; it follows
from a check that asks a model, and `list` says so.

## Coding agents

A configuration that names an `agent`, or says `"route": "harbor"`, runs through
[Harbor](https://github.com/harbor-framework/harbor), in a container
built from the fixture's image, instead of running nb on this machine.
The agent is a vendor's own CLI at a pinned version (`claude-code`,
`codex`, `qwen-code`), or nb itself:

```json
"cc-haiku": { "note": "Claude Code on Haiku", "agent": "claude-code", "agent_version": "2.1.301", "model": "claude-haiku-5-5" },
"floor":    { "note": "nb on the local model, through Harbor", "route": "harbor", "provider": "local-qcoder", "model": "qwen3-coder-next" }
```

**A vendor's agent cannot be answered.** A stage with an answer sheet
([Oracles](#oracles)) is refused beside a vendor's agent, so a task
whose instructions say "propose a name and wait for confirmation" has
nobody to confirm. Decide this when planning: put the answers the agent
would have asked for in the stage's prompt, the same in every
configuration, or run that stage on nb.

`exam.json` pins Harbor and the time each stage may take:

```json
{ "harbor": { "version": "0.26.0" }, "limits": { "wall_ms": 1800000 } }
```

and the fixture describes its image: `"image": {"from": …, "run": […],
"env": {…}}`, in which auspex commits `repo/` (with the configuration's files
laid over it) and installs the agent at its pin, so a trial installs
nothing and needs no network to start.

The machine needs [uv](https://docs.astral.sh/uv/), which runs the pinned
Harbor, and rootless podman, with its API socket running, docker-compose
v2 behind `podman compose`, and three lines of user config. The setup,
and why each step is there, is [`podman.md`](podman.md); `run` checks
what it can before it starts. `harbor.engine` in `exams/auspex.json` is
`podman`, the default and the only value.

Rootless podman on Linux (Arch and Ubuntu) is where Auspex's own gates
are run, and the only engine. Two were taken out, and each is refused
with where it went: Docker on 2026-12-01 (`harbor.engine: docker`; its
code is at the git tag `docker-in-core`, its guide in
`project/archive/docker.md`), and an engine off the machine, Modal, on
2026-11-27 (the git tag `modal-in-core`). Running on another engine is a
fork: [Run on another engine](remix/recipes/another-engine.md).

What an agent's container may reach on the network, and how to see it,
is [`network.md`](network.md).

The same file says where each vendor agent's model calls go and where nb's
self-contained Linux publish is, for nb through Harbor. An installed
release has one, the `nb` directory `install.sh` prints; from source it is
`dotnet publish nb.csproj -c Release -r linux-x64 --self-contained` in
nb's repository:

```json
{
  "agents": { "claude-code": { "base_url": "${LLM_GATEWAY}/anthropic", "api_key": "${LLM_GATEWAY_KEY}" } },
  "harbor": { "uv": "uv", "engine": "podman", "nb": "../../nb/artifacts/linux-x64" }
}
```

From the moment it starts until it is removed, the agent's container
reaches only the host of its model's base URL, so a process the agent
leaves running reaches no more than the agent did; the checks run
afterwards with no network at all. One exception: a stage with an
`oracle` keeps the open network outside the agent's own turn, because
Harbor installs the bridge its simulated user talks through when the
trial starts.

A try through Harbor is one Harbor task whose steps are the stages:
the environment is built once, the agent starts a fresh conversation
per stage, and `limits.wall_ms` is each stage's, not the try's. On a
chained exam Harbor still runs the stages after a stopped one; Auspex
does not read them.

Through Harbor a script check runs in Harbor's verifier, a separate
container, when the try is made, from a copy of the exam directory and
the fixture compiled when its run started (kept under
`log/<id>/harbor/`); `grade` reads the verdict it wrote. Change
the script, any file beside it in the Exam or the Fixture, or the
Stage's expected values, or add a script Check, and the next `grade`
has Harbor run its verifier again over the Try, with no agent started
and no model called. For each Stage Harbor builds the verifier's
container from the task as it is now, starts the Fixture's services
fresh beside it, hands it what the Try collected (the Stage's diff, and
a service's evidence from `image.collect`) and runs the scripts as they
are. So a regraded Check sees what the first one saw, in a later build
of the image. Only the Checks that changed take the new verdict, which
carries `regraded` and the time in the grade; every other Check keeps
the verdict from when the Try was made. What ran is kept in the Try's
`regrade/` (the compiled task, Harbor's output, `regrade.json`) and each
Attempt's `regraded/`.

What a script cannot be asked afterwards is what the Try did not keep:
a file git ignores, a file outside the workspace, a running process, a
service's state that no `image.collect` entry hands over. A Try that
cannot be graded again (it kept no Harbor job, its Stages are not the
Exam's Stages now, Harbor refuses) says why, and its verdicts for the
changed Checks are `outdated`: out of the Check's numbers and, for a
correctness Check, the Stage undecided, never counted as a fail. Those
stay outdated until the Try is made again (move its directory out of
`bank/<exam>/`, which `grade` names, and `auspex run` the Exam).

`exam.json`,
`fixture.json`, the Predictions, another Check's script and any Markdown
file at the top of the Exam's or the Fixture's directory (a `README.md`,
a `PLAN.md`, notes) outdate nothing. Such a Markdown file is for people
and is not copied into the verifier, so a file a script reads belongs in
a subdirectory or is not Markdown. Built-in and judged checks
on the same tries are graded afresh as anywhere.

`agents.codex.config` may name a native Codex `config.toml` (relative to
`exams/`), merged under Harbor's base URL. Use it for what an endpoint
needs of the agent: a llama-server takes only function tools, for example.
What a fixture's image needs is
[`porting-to-agent-neutral.md`](porting-to-agent-neutral.md);
`exams/code-change/` runs the same three changes on four agents.

Harbor pins its own version but not its dependencies' versions, so Auspex
resolves them with uv's `--exclude-newer` seven days back. A poisoned
release that is pulled within a week never reaches you. If the account
that runs agents holds credentials worth stealing, `harbor.uv` can
point at a wrapper that runs uv in a sandbox with your home directory
hidden. [`podman.md`](podman.md) §8 has one.

To check that a machine can run them, without a model and at $0:

```bash
AUSPEX_CONFORMANCE=1 dotnet test --no-build --filter ConformanceTests
```

This runs every vendor agent at its pin against a scripted stub model,
then each `code-change` stage's reference solution through Harbor's
verifier. It takes about twenty minutes. `AUSPEX_CONFORMANCE` may
instead name an `auspex.json` whose `harbor` block to use.

## Running bare nb in a container

nb's runner is the older way to put nb in a container, for an exam whose
hooks make the container themselves. For a new exam with tools, prefer
`"route": "harbor"`.

An exam that runs nb inside a container names the script that runs it in
its `exam.json`, beside the hooks that make the container;
`--runner <script>` (a path from the current directory) overrides it for
one `auspex run` and `--runner none` runs bare. The contract is the
whole interface:

| Auspex gives the runner | the runner must |
|---|---|
| stdin: the resolved program, compiled on the host by `nb --compile` so every `@file` include is inlined | pass it to nb's stdin unchanged |
| cwd: the work directory on the host | start nb with the checkout as its working directory, wherever that is inside |
| the stage's environment (`AUSPEX_*`, which includes `AUSPEX_NB`, the host binary, `AUSPEX_NB_CONFIG`, `AUSPEX_WORK_MOUNT` and `AUSPEX_CONTAINER`) and `NO_COLOR` | run nb where the checkout and the config are at the paths those name |
| nothing on argv | run `nb --output jsonl [--config <config>] -` |
| stdout and stderr captured to the stage's directory | put only nb's stdout on stdout |
| | exit with nb's exit code |

`AUSPEX_CONTAINER` is a name for the try, `auspex-<exam>-<try id>`,
that Auspex never uses, so hooks and the runner can agree on one
container: the try's setup hook creates it, the runner execs into it for
each stage, the try's teardown hook removes it. Hooks see which is in
effect in `AUSPEX_RUNNER`, empty on a bare run, and skip the container.
The manifest records the script and its hash.

```bash
auspex run <exam>                 # each try in its own container, as exam.json says
auspex run <exam> --runner none   # bare: the shakedown, on this machine
```

A bare run is for shaking down an exam: nb and the model's tools run on
this machine as you. A container is for anything you would not run on
your own machine, which is every real exam, since the model runs
whatever it decides to. How to build the image, what to mount, who owns
the files the model writes, and what nb leaves within its reach is nb's
runbook,
[`docs/containers.md`](https://github.com/breitreiter/nb/blob/HEAD/docs/containers.md).
Each stage keeps `program.nb`, the source as resolved, and
`program.jsonl`, what actually went down stdin.

The exam's `nb` block names the runner, relative to the exam directory
like a hook, and `mounts`, where the runner will show nb the checkout:

```json
{ "nb": { "runner": "../runners/container.sh", "mounts": { "work": "/work" } } }
```

With a runner in effect, `{{work}}` in the program resolves to that
path, so the model is told where things are inside the container. Hooks
and checks run on the host and keep `AUSPEX_WORK` as the host path;
`AUSPEX_WORK_MOUNT` is the path the model was told, which falls back to
the host path when nothing is mounted. A bare run ignores the mounts,
which is what makes `--runner none` a shakedown of the exam on the host.
A runner script is given the whole environment, `AUSPEX_EXPECT` (the
answer key) included, so it must never forward its environment into the
container wholesale: pass the variables nb needs by name
(`-e LLM_GATEWAY`). Bare nb gets only `NO_COLOR`. A mount is an absolute
path inside the container, and `runner` or `mounts` left in
`auspex.json` is a problem, not ignored. Script checks run on the host
after the stage, so a check that needs a toolchain only the image has
starts a container of that image itself.

## Examples

`exams/playground/` is the first to run: two scripted stages on nb's
Mock provider, no model and no key. `exams/smoke/` with `fixtures/note/`
uses most of what is described here, also on Mock. `exams/readme-answers/`
and `exams/tern-docs/` are the two real ones to read: a tree parameter
the program reads, and one a service serves. `exams/code-change/` has
three Scenarios. `exams/gate/` and `exams/conformance/` are Auspex's own
checks of its Harbor path: nb on Mock, bare and through Harbor, must
agree, and each vendor agent on the stub must come back as scripted. The
check vocabulary and the shape of every file are in
`project/plans/on-disk-layout.md`.
