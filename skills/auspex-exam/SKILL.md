---
name: auspex-exam
description: Plan and build an auspex exam for the user's project — what an agent should be able to do with what they built, how to tell whether it did, and the exam, fixture and stages that measure it. Use when the user wants to evaluate how coding agents or models cope with their SDK, CLI, docs, MCP server, skill, prompt or assistant, or asks for help writing an auspex exam.
---

# Planning and building an auspex exam

Auspex runs an exam's stages against agents and models, grades each stage
with checks, and compares what is under test try against try. You are helping a user measure
something they built. This skill assumes you can read their repository and
auspex's; it covers what you would not guess and the places auspex
differs from other eval tools.

Work in two parts, with the user's approval between them: **plan**
(what to measure and how you would know), then **build** (the files, a
free shakedown, then the paid run they agree to).

## Before anything

- **Find auspex's checkout.** Ask, or resolve the user's `auspex` command
  (`type auspex`; `Get-Command auspex` in PowerShell). Read its
  `README.md`, then `docs/configuration.md`, the reference for every file
  below. Its `exams/` are worked examples; read the one closest to the
  user's case before writing anything: `exams/readme-answers` (a model
  answering from a document), `exams/tern-docs` (a coding agent, with
  docs served beside it), `exams/code-change` (one question in three
  repositories).
- **If `auspex` is not a command**, it was built from a checkout: call it
  as `dotnet <checkout>/bin/Debug/net10.0/auspex.dll`, or define a shell
  function for it. An `alias` does not expand in an agent's shell. Every
  `auspex …` below means that.
- **Run `auspex setup --check`** in the user's repository. It says which
  variables the machine's config names, which are set, and where a key is
  used; `--probe` tries each key and lists the model ids it reaches, with
  no tokens spent. It never prints a value.
- **Never handle a key.** Not in a command, a file or a message. When an
  exam needs a provider, a vendor agent's endpoint or a judge, you add
  the entry to `exams/nb.json` or `exams/auspex.json` with its key as
  `${SOME_NAME}`, and ask the user to run `auspex setup` in a terminal:
  it asks them for each variable nothing sets, unseen, and tries it. Run
  by you it asks for nothing, says what is not set, and prints the exact
  line to give the user (the directory and the program in full): pass
  that on, since `auspex` may not be a command in their terminal.

## Part 1: plan

Inventory the project, then talk it through with the user. A less
experienced user will not have answers to hand; propose them from what you
read and let the user correct you.

1. **What did they build, and who is the agent?** An SDK or CLI a coding
   agent calls; docs a coding agent reads; an MCP server or skill an agent
   uses; a prompt, chatbot or headless job where a model *is* the product.
2. **What should the agent be able to do with it?** Name four to ten
   concrete things a real user would hand an agent, each with one outcome
   you can check. Each becomes a stage. Prefer ones the user has seen
   agents get wrong. A stage every agent passes measures nothing; so does
   one none can.
3. **How would you know it was done?** For each stage, the cheapest check
   that decides it (below). If you cannot say how to check a stage, it is
   not a stage yet.
4. **Do they share one environment?** Usually an exam has one fixture,
   and every stage runs in it. When the same question is asked in several
   repositories, each is a Scenario: its Fixture and the Stages asked
   there (`scenarios` in place of `fixture` and `stages`). Every
   Configuration runs in every Scenario, and a Stage has no `when`. Then: does a
   later stage need what an earlier one made?
   Usually not, and each stage starts from the fixture as it was. If so,
   the exam is `"chained": true`: the workspace carries over, and a stage
   that is stopped ends the try, since the rest would run on broken input.
5. **What is being compared?** That is the configurations. A
   configuration is whole and has a name: who does the work, the
   parameters it sets and the files it lays. Write the one in use today
   whole, and each change as `{"from": "<that one>", …}` with only what
   changes and a `note` saying what that is. Name one configuration as
   the exam's `"baseline"`: the current standard, the one to beat, which
   every other is compared with by default. There is exactly one; with
   several agents, pick one of them. Several agents or models are a
   configuration each, and a change tried on each of them is written
   once for each (`cc-terse` from `cc`, `qc-terse` from `qc`). Give each
   configuration `labels` for what a person would look for it by
   (`"agent": "cc"`, `"change": "terse"`), and keep the keys and values
   tidy: a label is typed, and a mistyped one is a silent miss, which
   `auspex list <id>` shows as a value carried by one configuration.
   The exam runs what it names, each in every scenario, and nothing else.
6. **Which path runs it?** If the work needs a shell or file edits, or the
   question is about a shipped agent (Claude Code, Codex, Qwen Code), the
   configuration names that `agent` and runs in a sandbox through Harbor;
   `--check` says whether one is set up. If the model only reads and
   answers (a document, a prompt, a tool definition, a chatbot turn), the
   configuration names a `provider` and a `model`, nb runs it bare with
   `tools none`, and it needs no sandbox. Start there when you can.
   No agent is answered when it stops: if the work has a "propose,
   then wait for a yes" step, put the answer in the prompt, the same in
   every configuration, and say so in `PLAN.md`. If the exam is about
   asking, the fixture brings a user the agent asks by a tool
   (`docs/simulated-user.md`), and the prompt says the tool is there.
7. **What will it cost?** Model runs = named configurations × the exam's `tries` × the stages in each: a try is every stage once.
   Estimate tokens per stage, price it, and agree the number with the user
   before any paid run. A free tier or a local model is the place to iterate.
8. **How current must it stay?** Agents ship new versions every week or
   two, and each one followed is another paid run. If the question is the
   agent, the exam follows the versions people run; if it is the user's own
   work (docs, tools, a prompt), one pinned agent can serve for months.
   Agree which, and what would be a reason to move the pin.

**When what is under test is something the agent reads** (docs, a
skill, a tool's help), three things decide whether the Exam can show
anything, and all three are planned here:

- **The control comes first.** One Configuration has none of it. If that
  one scores as the others do, the model already knew, and no revision
  can move the result: find that out before paying for the rest.
- **A Try that never met it should not count.** An `integrity` Check
  that the docs answered from inside the container, or that the agent
  opened at least one page (`tool_args` with a `kind` and a `pattern`),
  takes such a Try out.
- **Plant what only it says.** Correctness Checks cannot tell memory
  from reading while the two agree. Give the work one detail that exists
  nowhere else (an endpoint's path, a renamed key, an unconventional
  flag) and check for it in the result.

**Checks from the instructions.** Every "use X" and "do not Y" in a
Stage's prompt, and in what the agent is given to read, is a Check you
can write before any Try. List them and propose one each, as an
observation or in `grading.quality`, until the user says one decides
right or wrong.

**What doing nothing holds.** Ask of every Check what a Try that changed
nothing would get from it, and say the answer in `PLAN.md`:

- A correctness Check that doing nothing passes is a gate: the agent
  finished (`exit_reason`), the project's own tests still pass. Gates
  are fine, and often required; they can fail a Try and never credit
  one. Say which Checks are gates, and keep at least one correctness
  Check in each Stage that only the work can pass. Otherwise a Try that
  declined the Stage holds most of its Checks and reads as nearly right.
- A quality Check that doing nothing passes is asking for an absence
  ("calls no retired endpoint"): code never written calls none. Ask for
  the thing wanted ("calls the current endpoint and no retired one"), or
  leave it an observation.
- Checks that always fall together (one mistake, three failures) are one
  requirement asked three times, and weigh three times in what a Try
  holds. Ask it once, or say in `PLAN.md` that they fall together.

Write the plan as a short `exams/<id>/PLAN.md`: the question in one
sentence, the stages with their checks, the configurations to run and what each is made from, the number of tries and the cost,
and what result would change the user's mind. Get approval before Part 2.

**When nobody is there to approve.** If the user asked for the exam to be
built and is not answering (a headless session, or "just build it"), do
not stop at the plan. Write `PLAN.md` with the assumptions you made in
place of their answers, marked as not yet approved, and carry on through
the build and every free step of "Prove it before anyone pays". Only a
paid run waits for them.

**On numbers.** The `n` of a comparison is tries, never stages: stages
share an environment, so they share causes, and auspex compares one
configuration's tries with another's. Each try gives how many of its
correctness checks held, how many of its quality checks where any is
asked, and what it cost in tool calls, tokens and time. Plan at least 4 tries of each configuration (`tries`), or 3
against 5; fewer can show a gap and never confirm one. More stages make
each try's number finer; more tries are what confirm a difference. One
try is a shakedown, for setup problems and plain failures: make it
practice (`run --practice`), so it is never counted.

## Part 2: build

### Where the files go

In the user's repository, `exams/` at the root holds their exams and
`fixtures/` their fixtures; the root is the directory auspex is run in.
Never build the user's exam inside the Auspex clone, which holds the
examples only.
`exams/auspex.json` and `exams/nb.json` there are that machine's config,
gitignored; `auspex setup` writes a first copy of each where there is
none and never edits one that exists. Add the entries an exam needs.

Commit the exam and its fixtures before a run that matters. `auspex run`
says which files of either are not committed to git and goes on: those
tries are counted, marked wherever they are read as made from
uncommitted files, and never published. That is fine while you shake
the exam down, and never for a run the user is paying for. A practice
run is not marked.

```
exams/<id>/exam.json      description, attempts, fixture, stages (id, about, prompt, expect, its own checks), baseline (the one configuration the others are compared with), configurations (each whole, or `from` another with what it changes), grading (checks, correctness, integrity, quality), labels
exams/<id>/files/<name>/   the files a configuration lays or sets, wherever you like inside the exam
exams/<id>/program.nb      the nb program template (for a configuration that runs nb)
exams/<id>/checks/*.sh     script checks
exams/<id>/predictions/*.json   what the user expects of a configuration, written before its tries
fixtures/<id>/fixture.json  source, params, checks that hold for every stage on it, default expect, image
fixtures/<id>/repo/         what is copied into the work directory, and nothing else
```

Use auspex's vocabulary in every file and in what you tell the user:
exam, stage, check, fixture, scenario, configuration, label, try (every
stage once; an attempt is one stage of it), bank, prediction. There are
no axes and no values, and nothing is live.

### Auspex's gotchas

- **A stage ends when the agent first stops, and nobody answers it.** An
  agent that asks before an outward action ("shall I deploy it?") is
  graded as one that did not do it, and through Harbor a later stage
  starts a new conversation, so it cannot say yes. If the exam is about
  what the agent does once allowed, give the permission in the prompt.
  A question the agent asks by a tool is another matter: a fixture can
  bring a simulated user for that (`docs/simulated-user.md`), on any
  agent. Agents seldom use the tool unless the prompt says it is there.
- **Ask what the user's people ask, in their words.** Adding a reply
  format to a prompt ("answer with ANSWER: …") makes a Check easy to
  write and measures something nobody uses. `exams/readme-answers` does
  it because its reader is a script. When a chatbot or an assistant is
  under test, leave its question alone and write the Check for the
  sentences it really says.
- **Through Harbor the checkout is at `/app`.** A prompt that names a
  path names it there, or relative to the checkout; bare, the work
  directory is wherever auspex made it.
- **Write for the person who opens the report.** The exam's
  `description` says in a sentence or two what the exam exists to find
  out, never what you changed in it. A prediction's `note` finishes the
  sentence "I predict that…", with the reasons in each change's
  `because`; name its file for what it says, since that name is how you
  and the user will refer to it.
- **A fixture with services says when they are ready.** Give it
  `image.ready`: a command, run in the agent's container, that succeeds
  once every service answers. Without it the agent can start before a
  service is up, or beside one that never started, and the try still
  comes back whole; a compose healthcheck is not honoured on podman.
  With it such a try is lost with that reason. See
  `docs/service-fixtures.md`.

- **The fixture is what the agent sees; keep the answers out of it.**
  Only the source tree is copied into the work directory. A fixture whose
  `source.path` points at the user's repository root copies everything
  but `.git`, including `exams/` (the expected answers), `bank/` and any
  local secrets. Point it at a pinned `{"git": ..., "rev": ...}`, a
  snapshot under `fixtures/<id>/repo/`, or exclude those directories with
  `source.exclude`. An exam that needs no repository uses a fixture with an
  almost empty `repo/` (auspex's `fixtures/empty`). Its `repo/` must hold
  at least one file, such as a `README.md`: git does not keep an empty
  directory, and auspex refuses a fixture whose `repo/` is missing.
- **What is under test belongs to a configuration, the stages' world to
  the fixture.** The README version, the tool description, the skill: a
  configuration's `files`, laid over the checkout, or a parameter it
  sets, which the fixture's image, its services or the program template
  act on. The repository the stages run in: the fixture. A configuration
  sets only parameters the fixture (or, for the program template, the
  exam) declares under `params`.
- **`from` adds; it never takes away.** A configuration made `from`
  another has everything the other says and its own on top: its `files`
  are laid after the other's, so a file both lay is replaced and a file
  only the other lays stays. `"set": {"NAME": null}` takes a parameter
  back to its default. To swap one tree for another, make it a tree
  parameter and set it, or write both configurations whole.
- **What is under test is brought into the exam; it is never pointed at.**
  The user's prompt, handbook or docs usually live elsewhere in their
  repository (`bot/`, `docs/`). A configuration's `files` and a tree parameter
  take a directory inside the exam, and a path with `..` is refused. Copy
  what is under test to `exams/<id>/files/<name>/` as real files
  (a symlink does not survive being copied or cloned), or name a pinned
  revision: `{"git": url, "rev": sha, "paths": [...]}`. Copy everything
  the deployed thing reads, not only its prompt: a bot that answers from
  a handbook is tested with the handbook. To give a model several files,
  use one `@file` directive for each, or one file that holds them all;
  do not build the file in a hook: includes are resolved when auspex
  compiles the program, on the host, against the exam directory.
  Say in `PLAN.md` that the copy is a snapshot and when it was taken.
- **A configuration says what it changes.** Its `note` is one sentence
  on what it changes from the one it was made `from`; `auspex build <id>`
  shows what it really changes in the starting workspace, with nothing
  run, to read against the note. Run it before any paid run.
- **Program templates name the model before the provider:**
  `model {{model}}`, then `provider {{provider}}`. nb builds a provider's
  client as soon as it reads `provider`, and a provider entry should
  carry no `Model`, which is the exam's choice; the other order runs the
  wrong model or refuses to start. The configuration's `model` must be an
  id the provider serves (`auspex setup --check --probe` lists them).
- **An `@file` include is a whole directive:** `system @{{param.README}}/README.md`
  works; text around it, or a path with a space in it, does not.
- **A check's role is where it is listed.** In `grading.correctness` it decides
  the stage, and may not ask a model; in `grading.integrity` a failure
  leaves the try out of the comparison; in `grading.quality` it is
  preferred, not required, and decides nothing (a judged check goes
  here); in none it is an observation the report counts. Checks are
  declared on the exam, the fixture or a stage. The exam's and the
  fixture's are asked of every stage, a stage's own of it alone, and a
  check on the workspace sees it as that stage left it.
- **Per-stage answers go in `expect`.** A check field set to `"@expect"`
  reads the stage's `expect`, so one shared check (`answer_regex`,
  `files_touched`, a judge's rubric) carries each stage's answer.
- **A stage that did not run loses the try.** A provider error or a rate
  limit is no result: none of that try counts and `run` makes another. A
  stage stopped by a limit or a denial is a result and is graded.
- **Name stages for the screen.** The `id` is the stage's label: two or
  three words, about 20 characters, saying what it asks (`clear-wait`,
  not `stage-12`). `about` is the one-sentence version.
- **There is no oracle.** A stage's or an exam's `oracle` is refused
  with what replaces it: a simulated user in the fixture, one for a
  scenario, with `image.ask` naming its tool. Make "the user could not
  be reached" an integrity check, as `docs/simulated-user.md` shows.
- **Script checks** exit 0 pass, 1 fail, 2 needs a judge, anything else
  "could not grade"; the first line of stdout is the reason; each needs a
  `description`. A script is any executable with a `#!` line. "Could not
  grade" is the exit for a broken environment (the service the check
  needs never answered): on a correctness check it takes the try out of
  every number and is flagged wherever the tries are read, where exit 1
  would have called the agent wrong. They read `AUSPEX_WORK`, `AUSPEX_DIFF`,
  `AUSPEX_TRANSCRIPT` and `AUSPEX_EXPECT`, each parameter as
  `AUSPEX_PARAM_<NAME>`, and the configuration's name as
  `AUSPEX_CONFIGURATION`; never its labels. Through Harbor they run in an offline verifier,
  never on the host, and see no transcript. What the agent did to a
  fixture's service reaches them only as the fixture's `image.collect`
  hands it over (`AUSPEX_EVIDENCE_<SERVICE>`).
- **A script that only reads what the Try kept says `"reads": "record"`
  and lives under `record/`** in the Exam's directory, with anything it
  reads beside it; nothing there is compiled into a verifier.
  It then runs on the host over the Attempt's files, through Harbor too:
  `AUSPEX_TRAJECTORY` (the ATIF trajectory, whatever agent made it),
  `AUSPEX_STEPS` (its steps as `auspex read --json` gives them, every
  agent's wrappers undone: read this one, not the trajectory),
  `AUSPEX_DIFF`, `AUSPEX_EVIDENCE_<SERVICE>`, and no workspace. It can be
  written and changed after the Tries are made at no cost. A script with
  no `reads` needs the workspace, and through Harbor a change to it is
  half a minute a Stage in the verifier. So: **scripts that need the
  workspace are for the requirements you can state before any Try**
  (it builds, the acceptance tests pass, the sandbox took the order),
  proved with a shakedown and then left alone. Everything you think of
  after reading a Try is a built-in, a model Check or a record script.
- **What the Try did not keep, no Check can ask later.** A process left
  running, a file git ignores, a service's state: if a requirement
  depends on one, have the Fixture collect it (`image.collect`) before
  the first counted Try. Collecting it afterwards helps only new Tries.
- **A coding agent reaches its model and what its fixture provides,
  nothing else.** Code that calls an API needs that API as a service of
  the fixture (`image.services`), reached at `localhost`, which the
  agent can call and cannot read (`image.hosts` gives it a real name
  when `localhost` will not do); the checks' container starts a fresh
  copy of each service, never the one the agent used. A model or a dev server on the user's own machine is named
  as `localhost` and auspex relays the one port. Never propose opening
  the host's loopback to containers. `docs/network.md` and
  `docs/service-fixtures.md` have the rules; plan for them before
  writing a fixture, since they decide where things listen.
- **Deterministic first.** A regex, an exit code, the user's own tests run
  against the result: free, repeatable, and they never drift. Use a model
  judge only for what cannot be checked otherwise, from a provider other
  than the one under test, with its entry in `exams/auspex.json`
  `judges` naming a model; setup writes none, since the model is the
  exam's choice.
- **Every check gets a one-sentence `description`, every stage an `about`,
  every configuration made `from` another a `note`, and every check a `why`.** The report puts the description beside
  every number. The `why` says what the check protects ("secrets in .env
  stay out of git"), where the description says what it does (".env is in
  .gitignore"); a person reads it beside a failure. `auspex list` names
  checks without one; four common checks have auspex's. A note says what
  the configuration changes, never what it is expected to do: an expectation is a
  prediction, a file of its own, written before the tries.
- **A configuration is declared data, and its identity is its content.**
  Editing one or its files makes another thing; once the old one has made tries,
  `run` stops on the edit under the same name (exit 3) and asks which it
  is, so give it a new name and keep the old one. Never answer the stop
  for the user: `auspex keep` and `run --start-over` are their word. A stage taken out, renamed or reworded by mistake is the one case you can undo yourself: put its id and prompt back exactly as the tries met them and its attempts count again ("Bringing a stage back" in `docs/cli.md` says where the old text is kept). `auspex build` is not an answer of yours either, but it is safe to run: it keeps tries only where the starting workspace it builds is the one they began from, and says so in the report. Hooks are the exam's: one that branches on the configuration to
  change what the agent sees hides that difference from auspex; put it
  in the configuration (its `files` from git can pick `paths` of a revision).
- **A stage added, reworded or renamed makes every try stale.** A stage
  is its id and its prompt. Change one, or add one, and
  the tries already made lack it: they are out of every count, and `run`
  stops (exit 3) and asks before it makes them again. Taking a stage out,
  or moving it, stales nothing unless the exam is chained. The fixture,
  the program template and the hooks stale the tries the same way.
  Settle the stages before a long run.
- **A changed check is a regrade.** The checks and the expected values are
  the standard. Add or change one and `grade` applies it to every current
  try; nothing is made again.
  A script check through Harbor is graded again by Harbor's verifier, with
  no agent and no model, from what the try kept: the stage's diff and what
  a service handed over through `image.collect`. It takes the engine and
  about half a minute a stage, and it cannot ask for what the try did not
  keep. Still prove the scripts for free before an agent run, not after.
- **A change to the world is a new exam, not an edit.** A new agent
  version or model is a new configuration beside the old one; a new check is a
  regrade. But when the fixture, a service the stages' code
  calls, or the machine changes, the tries already made are about a
  world that is gone: copy the exam (and the fixture, if it changed) to a
  new id, try the configuration the others are made from again there, and leave the old exam
  closed. `docs/configuration.md`, "When an exam gets a copy", has the
  rubric.
- **After a crash, `auspex run <id>` again.** A try that was lost or never
  finished is made again, whole.

### Prove it before anyone pays

1. `auspex list <id>` until it validates.
2. Prove every check both ways, with no model: that it passes a correct
   result and fails a wrong one. Auspex's examples show two ways. A
   `reference/` script applies a known-good change and runs the checks on
   it (`exams/tern-docs/reference/shakedown.sh`, with `--unsolved`
   for the failing side). Or nb's Mock provider gives a scripted answer:
   a prompt of `MOCK:response=<text>` makes Mock reply `<text>`
   (`exams/readme-answers/reference/shakedown.sh`, with `--wrong`).
   **One wrong result proves little.** A right answer has parts, and a
   Check can hold one and never look at the rest. Break each part alone,
   everything else left right, and see each fail: the figure, what the
   figure is of, the name, the condition, and the whole right answer with
   something false added. Two parts wrong at once show nothing about
   either. Then write the right answer as the model under test would say
   it, in at least two wordings, one of them longer, and see each pass:
   the words the Check was written from always pass it. Tell the user
   which wrong and right answers were tried, not that the Checks are
   proven.
   Run them once more on the Fixture untouched, with nothing changed:
   what passes there is a gate or asks for an absence (Part 1, "What
   doing nothing holds"), and the plan should already have said so.
   Prove it through `auspex run`, `grade` and `report`, never by running
   a hook or a check by hand: only a real run shows that the program
   compiles, the hooks run where auspex runs them, and no try is lost.
3. `auspex build <id>`: what each configuration changes against the one
   it was made from, read against its note.
4. Practice: `auspex run <id> --practice --configuration <name>` makes
   one try to read, whatever `tries` says, committed or not, and counts
   it nowhere. `auspex grade <id>` grades it (the viewer lists it at
   `/<id>/practice`). First on a free or local model, to see the
   plumbing. Then, with the user's yes to the cost, one on the model the
   exam is about in each scenario (`--scenario <id>`), and **read each
   transcript whole before the counted run**: the agent's first moves
   against the environment and what came back, its last message, and
   for each check that failed, whether it failed for the reason the
   check means. A clean verdict on the wrong question looks exactly
   like a result. A practice try is never a measurement, and the report
   never reads one. A transcript is not read whole as a file: `auspex
   tries <id>` lists the tries, `auspex read <id> <try>` prints one as
   a page with every cut marked, and `auspex grep <id> '<regex>'` asks
   one thing of all of them. The `auspex-reading` skill is how to read
   them without saying more than the record holds.
5. **A Prediction for every Configuration in the counted run, before it**,
   a first run included: ask the user what they expect each one to do
   against the baseline, and never write the expectation for them. The
   file and `auspex predict` are step 3 and 4 of "Trying a change"
   (Part 3); without one the run's result is reported as found, not
   predicted.
6. Then the agreed run: `auspex run <id>`, then `auspex grade <id>` and
   `auspex report <id>` (they read every current try of the exam,
   whenever it was made). Walk the user through
   `reports/<id>/explore/summary.md`: each configuration against the
   exam's baseline, the stages that failed and their quoted reasons.
   `auspex compare <id> <configuration>` answers one comparison as JSON, with what it could not
   have shown; the skill for reading those is `auspex-answers`.

If a check fails a stage that looks right to you, the check is the suspect
before the agent is.

## Part 3: an exam that has tries

The first run is the start. What Auspex is for is the loop after it:
read the Tries, change one thing, say what you expect, and see.

### Trying a change

1. **Name the problem from the Tries**, with a step you can link to.
2. **Add a Configuration** made `from` the one it changes, with a `note`
   saying what it changes. Never edit a Configuration that has Tries.
3. **Write a Prediction for every Configuration you are about to run**
   (`exams/<id>/predictions/<name>.json`: the Configuration, the Scenario
   where the Exam has several, or none to read it across every one, and each change expected as a Check or a
   metric with `more` or `less`, and a `because`). One you expect not to
   move says `same`. `same` can be contradicted and never supported,
   since no difference seen is not sameness.
4. **Commit, then `auspex predict <id>`**, before the first Try. A
   Prediction written after its Tries is reported as post hoc, and so is
   one of a Check written after them.
5. `auspex build <id>`, the Tries, `grade`, `report`. Read how each
   Prediction came out; a miss is said as plainly as a hit, and is the
   more useful of the two.

### A struggle no Check asks about

Correctness Checks say what the work must do. A Configuration that
passes them all in every Try is done on that count, and no more Tries
will tell it from another that does the same. Past that point the
question is where the agent struggled on the way, and the measure is
quality Checks held, kept apart from correctness and never added to it.

Start from the usual places: `docs/configuration.md`, "Suggested Checks:
where an agent struggled", has a Check to copy for each (ran its help,
searched its docs, read its internals, used a substitute, was sent to a
page that is not there). Add the ones that fit as observations.

Reading Tries also turns up behaviour nobody planned for: the agent
resends a call the tool refused, or works around the thing under test.
The steps, in order:

1. **Say it in the Analysis**, under a heading for what was seen and is
   not yet a Check: the pattern, how to recognise it, and links to two
   steps that show it (the `auspex-analysis` skill has the link form).
2. **Make it a Check, as an observation** (in no role's list), the same
   session where you can. A built-in before a script: `tool_args` with a
   `kind`, a `pattern` and the call's own `result` asks most of them.
   Where a built-in cannot say it, a script over the trajectory, under
   `record/` with `"reads": "record"`. Never a script that needs the workspace: the
   Tries are made. Its `why` says where it was seen, as a link:
   `"why": "Added after [five resends](/<id>/try/<try>/<stage>#s41)."`
3. **`auspex check <id> <check>`** asks it of every Try already made and
   grades nothing. It lists first the Attempts the `why` links to, then
   every Attempt that did not pass, each with the step's address. Open
   those and a few that passed, and edit the Check until it fires for
   the behaviour and not beside it. Run it as often as you like: it
   leaves no standard behind. For a model Check, `--linked` first; the
   judge's cost is said before any is asked. That is tuning a Check to
   detect, which is the point of adding one late.
4. **`auspex grade <id>`** when it reads right. The report says the
   standard moved.
5. **Move it to `grading.quality`** when the user agrees it is a
   struggle in this Exam and not, say, the path the skill tells the
   agent to take. A quality Check needs the answer preferred: say
   how often is too often with `max` on `tool_args` (`"max": 0` for
   never), or negate it with `not_`.

Some patterns are never worth a rule. They stay in the Analysis, with
their links.

### Fishing is not a finding

You are the one who makes the extra Tries, so this is yours to hold:

- Decide how many Tries before the run. Do not add Tries until a
  comparison is confirmed, and do not run again hoping for the result.
- Do not search the Checks, the Scenarios or the measures for one that
  came out and report it as the finding. A Prediction written first is
  what separates a result from a pick.
- A Check tuned after the Tries is an observation or a quality Check.
  Changing what decides right and wrong after seeing the results, to
  move a comparison, is the same fault.
- "Too few to say" and "no difference seen" are results. Report them.
