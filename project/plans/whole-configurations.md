---
type: plan
title: Whole configurations with labels, and what a try is matched by
created: 2026-12-04
status: proposed; nothing built; parked 2026-12-04 and written again clean on 2026-12-05 for the model the conversation landed on. Slices 0 to 4 are worth building whatever is decided about axes
---

# Whole configurations with labels

Written from issues 21 and 22 and two days of conversation (2026-12-04
and 05). This is the plan as it stands. How it got here, what was
measured, what other tools do and the sources are in
[`../learnings/axes-and-identity.md`](../learnings/axes-and-identity.md);
the earlier text of this plan, with its withdrawn proposals, is in git
at `a4a8cde` as `where-who-what.md`.

Each part says whether the user decided it or it is proposed and to
confirm. **Axes go** (the user, 2026-12-05), which the whole plan
rests on.

## What is wrong

- **Issue 22:** a fixture named by an axis value is in no hash. Edit it
  and the tries stay current. Five more edits of the same kind were
  found (the learning has the table).
- **Issue 21:** an honest addition (a new axis, a stage for a new
  value) stales every try, and `run` makes them again without asking.
- **Both come from one thing.** A try is matched to the exam by a key
  that names every axis and by one hash for the whole exam. The key
  renames every try when an axis is added; the hash can say that
  something moved and never what, and misses what it was not told to
  read.
- **Two symptoms in daily use** (the user): too many configurations
  (hence `retire`), and configurations nobody can read from names that
  glue every value together.

What must survive anything (the user):

1. More tries can be added later.
2. Checks can be added and changed later.

## The model

### In one paragraph

An exam has **scenarios** (where the work is done), **configurations**
(what a try ran as, each whole and under a name its author gives) and
**labels** on configurations (for finding them, trusted as far as
anything somebody typed). A try is one configuration in one scenario,
once through that scenario's stages. What a try met is recorded part by
part, by content. A comparison is exactly two configurations. There
are no axes, no values, no key, no cross product, and nothing is live.

### The line it draws

**Auspex vouches for what it hashed and what it measured. Everything
somebody typed is the author's word, and is shown as that.**

| typed, trusted as a label | hashed or measured |
|---|---|
| a configuration's name, `note`, `labels`, `from` | what it resolves to (the record of parts) |
| | what its tries started from, and where two sides' starting points differ |
| | the tries, and the grades under a standard |

### A scenario (the user, agreed 2026-12-05)

An exam's stages are grouped into scenarios. A scenario names its
fixture and holds its stages in order. An exam with one scenario writes
`fixture` and `stages` at the top as it does now and never meets the
word.

```json
"scenarios": {
  "fetchcli": { "fixture": "fetchcli", "stages": [ { "id": "add-retry-flag", "…": "…" } ] },
  "ledger":   { "fixture": "ledger",   "stages": [ "…" ] }
}
```

- It replaces the axis whose values each name a fixture (`repository`,
  `project`, `planted`, `workspace`, `script`, `ending`) and every
  stage `when`: all 21 of them in `exams/` say only which place a stage
  belongs to.
- **Adding a scenario touches no try already made.** This is how
  fixture data grows.
- It amends B7 of `bank.md` ("several jobs are several exams").

**What it is and is not** (agreed, the user, 2026-12-05). A stage is what it is today: the one generic unit, its behaviour
set by `chained` or not. A scenario is not a kind of stage. It answers
one question that the axis of worlds and `when` answer today and that
something must answer once they go: **which stages does one try go
through, and in which fixture.**

- Seven of thirteen exams have one answer and never see the word.
- Four have a scenario a fixture (`code-change`, `agent-onboarding`,
  `nb-changes`, `exam-authoring`).
- Two have several scenarios on one fixture, a stage each
  (`conformance`, `gate-oracle`): a stage that fails on purpose loses
  its try, and a stage with an answer sheet goes through Harbor only
  alone. So "the stages of one fixture" is not enough, and the grouping
  has to be said.
- **It solves nothing that is broken today.** It is what replaces the
  axis that chooses a fixture. The other two ways to fill that gap
  were weighed: the place inside the configuration (every
  configuration times every place, and "cc-terse against cc" becomes
  several pairs nothing ties together), or one exam a place (nothing
  reads a configuration across them).
- **Scenarios are never combined.** A try runs in one. There is no
  crossing of two, as there is none of two configurations: a condition
  that is both is written as a scenario of its own. They meet only
  when read: a comparison pairs tries within each scenario and then
  gives one line across them, and never mixes tries of two.
- **The case it is for** (the user): an API, docs for writing against
  it, users in Rust, Go, Python and .NET. The docs are in the
  configuration; each language is a scenario with its own fixture.
- **It is where the author chooses between two ways to add work.** A
  stage added to a scenario rides in the same try: one container, one
  row to read, and the tries already made are short of it. A scenario
  added beside it has tries of its own and touches nothing.

### A matrix of two, and only two (the user, decided 2026-12-05)

Said plainly: a scenario is an axis in the general sense, and
scenario by configuration is a matrix. It came in with "read place by
place and then across". It is the matrix every other tool has (task
by system), and the least that pairs like with like.

**The two have different roles,** which no two axes had:

- **A configuration is what is studied.** It is the only thing ever
  compared.
- **A scenario is where.** Nothing compares one scenario with another;
  it only groups tries so that a comparison pairs within it.

**The rules that keep it from becoming axes again:**

- **Two, for good.** No third dimension, so a try's address
  (configuration, scenario, number) never changes shape.
- **Always full.** Every configuration runs in every scenario. There
  is no `exclude` and no list of scenarios on a configuration. An exam
  with a pair that cannot run (a vendor's agent beside a stage with an
  answer sheet) is refused, and is two exams.
- **Nothing is held and nothing is combined.** A try has one
  configuration; scenarios are grouped, never fixed at a value.

**What it brings back, and has to be handled:**

- **The cost is a product.** A scenario added costs every
  configuration its tries; a configuration added costs every
  scenario's. `run` says the count before it starts.
- **Whether a configuration is the same thing in each scenario.** Its
  files are laid over different fixtures and may land differently.
  Never assumed: what it did to the starting workspace is measured in
  each scenario, and shown for each.
- **A prediction names a configuration,** so how it came out is said
  for each scenario and across them.
- **The stop is by scenario:** a fixture that changed concerns the
  tries made in it and no others.
- **How it is shown,** which is the hard part ("How it lands").

**Weighed and not taken:** the scenario inside the configuration
(`cc-python`), as the agent is. No matrix, and a comparison is two
configurations and nothing else; it costs an entry for every pair and
the line across scenarios.

### A configuration (the user's leaning; the form is proposed)

```json
"configurations": {
  "cc":       { "agent": "claude-code", "agent_version": "2.1.301", "model": "claude-sonnet-5-5",
                "labels": { "agent": "cc" } },
  "cc-terse": { "from": "cc", "files": { "path": "changes/terse" },
                "note": "the tool's description cut to two lines",
                "labels": { "change": "terse" } },
  "qc-terse": { "from": "qc", "files": { "path": "changes/terse" }, "labels": { "change": "terse" } }
}
```

- **It is whole.** Who does the work (an agent at its pin and a model,
  or nb with its provider, and the route), the parameters it sets, the
  files it lays over the checkout, under one name. Three agents with
  and without one change are six configurations.
- **`from` is how it is written:** everything the other says, then
  this one's own on top, files laid in the order of the chain, labels
  inherited key by key. It is in no hash.
- **Its identity is what it resolves to,** by content.
- **Adding one touches nothing else.** No try's address names it, so
  issue 21's first failure is gone by construction.
- **`tries`** is how many are wanted of each configuration in each
  scenario, and a plain `auspex run <exam>` makes what is lacking of
  every configuration not retired, in every scenario (the user, decided
  2026-12-05: a run of part by default is a footgun). A name,
  `--label` and `--scenario` narrow it when asked.

### A label (the user)

- **Stored, printed, filtered on, never interpreted.** The same thing
  an exam and a fixture have today. `list`, `run`, `compare` and the
  viewer select by one (`--label change=terse`); nothing is computed
  from one.
- **A label can change nothing a try meets.** It is in no hash and
  reaches no hook, no program template and no check. `AUSPEX_AXIS_*`
  and `{{axis.<name>}}` go and nothing takes their place: a setup
  reads parameters. A check's `when` names configurations or scenarios,
  never a label. This is what makes tag-level trust enough.
- **A label finds; the measured difference tells.** What two
  configurations differ in is never read off their labels.
- **The agent is a label like any other** (the user, decided
  2026-12-05: the alternatives are too messy). So a change tried on
  three agents is written three times, each under its own name.

### Nothing is live (the user, decided)

Auspex cannot know what the developers and the writers are doing, so
"this is what ships today" is not its to say. Whoever wants the mark
makes a label and carries it.

- No `live` in `exam.json`; one left there is refused with "a label,
  if you want one".
- What a configuration is compared with is what it was made `from`,
  or the second name given.
- `retire` refuses nothing for being live.
- Nothing is adopted as far as Auspex knows. The author makes the next
  configuration `from` whichever they now build on, and folds a chain
  into the fixture when it suits them; identity is by content, so that
  costs no tries.

### A try

One configuration, in one scenario, once through that scenario's stages.
Its address is the two names and a number: `cc-terse`, `fetchcli`, 2.

**The try stays whole** (the user, decided). Once through every stage
is the unit a person reads and compares by. Stages are not split into
tries of their own, and a stage carries no files or parameters of its
own.

### What a try met is a record of parts (proposed)

Needed for both issues, and whatever becomes of axes. Each try
records:

| part | by |
|---|---|
| the configuration | what it resolves to: who does the work (agent, pin, model, provider, route), each parameter, each tree of files by content |
| the stages | the scenario's, in order, each by all of it |
| the fixture | its source by content; how it is built (the `image` block, `stack`, declared parameters and their defaults); its `services/` by content |
| the program | the template |
| the hooks | each script by content |
| how it runs | `chained`, `nb.runner` and `nb.mounts`, `limits`, the `oracle` block |
| where it started | the workspace after the files were laid and the setup hook ran (`start_tree`; through Harbor, a hash of the compiled `environment/`) |

- **A try is current while every part but the stages and the last is
  what it was.** The last is a measurement, not a match ("Whether the
  setup held"). The stages have rules of their own, next.
- **Auspex can say what moved:** "fixture tern-shop's source changed".
- **An edit undone makes the tries current again.**
- **Issue 22 is closed,** with the five of its kind: a stage dropped
  from a configuration, `chained` flipped, an exam parameter's
  default, `nb.mounts`, a fixture's `services/`.

### Stages (the user, decided)

- **A stage is matched by all of it:** whatever a stage declares that
  the agent meets. Today the prompt and the answer sheet. The rule is
  the whole stage, so what a stage gains later joins. Never by name.
  Its `about`, its checks and its expected values stay out, as now: a
  label and the standard.
- **Chained: the stage list in order is one part.** Add, remove, move
  or change a stage and the earlier tries no longer match, whole. A
  key of the wrong size, not one missing teeth.
- **Not chained: each attempt is matched by its own stage,** and a
  stage added or removed is missing data. Three states, worked out
  when read, never written into a try:

  | state | when | counts |
  |---|---|---|
  | current | the exam has the stage and the try an attempt of it | as now |
  | not asked | the exam has a stage the try has no attempt of | neither for nor against |
  | orphaned | the try has an attempt of a stage the exam no longer has | kept on disk, read by nothing, listed like stale tries |

- **A stage brought back word for word gets its old attempts back.**
- **It is the mild kind of missing data:** whether a try was asked a
  stage depends on when it was made, never on how the agent did. What
  it carries is time, which `built_from` already cautions about.
- "Not asked" is not `skipped`, which `run` writes when a try was lost
  or a chained try was stopped; `not_reached` counts against a try.
- **A stage added later is filled by whole new tries** (the user,
  2026-12-05: agreed for now, and only because nothing lets a person
  run part of a try; if filling one stage ever turns up as a repair
  done by hand, this is looked at again). `tries: 4` means four tries
  with every stage of the scenario, so `run` makes four more, whole.
  - It costs every stage to get one: a seventh stage in `tern-docs` is
    twenty-eight attempts for four wanted. The other twenty-four are
    not wasted (more tries of the old stages), and they are paid for.
  - Filling the one stage alone would mean an attempt put into a try
    made earlier. That needs what the bank has never had: a try made
    in two sittings, an attempt that can be lost without losing its
    try, and through Harbor a one-step task whose container never saw
    the stages before it, where its siblings' did.
  - **The cheap way to add work is a scenario,** which is the author's
    choice above. So no back-fill is built. Nine exams run one stage a
    try, where the two are the same thing; `tern-docs` is the only
    paid exam with several.

### When a part moves: the stop (proposed)

One rule in place of two (`RefuseChangedValues`, and stale tries made
again silently). When `run` or `publish` finds that tries no longer
match, and none has been made since, it stops, says which part moved
and how many tries are concerned, and asks which happened:

- **It is a new thing.** Then it is a configuration or a scenario under
  a new name, and what the earlier tries met is left as it was.
- **It is the same thing.** Two ways, and Auspex says which:
  - **by measurement:** `auspex build` finds that the tries would
    start from what they started from, and every other part is
    unchanged. Files moved from a configuration into the fixture; a
    pin moved into a parameter that lays the same tree. Nothing is
    asked of the author.
  - **on the author's word,** about that part, with a reason, where
    measurement does not reach (an image step, a service, a hook):
    `exams/<exam>/kept.json`, committed, in no hash, with a schema
    name. Every comparison that reads those tries says so, with the
    reason and the date.
- **Start over.** `run --start-over` (the name is mine; the user has
  no strong view between it and issue 21's `--anyway`) makes the tries again. The
  earlier ones stay on disk.

`list`, `grade` and `report` say the same and do not stop. **The stop
does not fire for a stage of an exam that is not chained;** that
leaves tries short of a stage, and `run` and `coverage` say which.

### Whether the setup held (proposed)

Two measurements, both from tries already made, and both free:

- **The same thing twice.** Two tries of one configuration in one
  scenario that started differently are said so by `grade`, `list` and
  every comparison that reads them. A setup script that fetches
  whatever is newest, or fails half way, shows here.
- **What differed between the sides.** A comparison lists the paths on
  which the two sides' starting points differ. A `cc-terse` that also
  touched `src/` shows here.

Neither reaches inside an image or a running service; that stays a
check's job (`toolchain-built`, `another-tally`).

### A comparison is two configurations (the user, decided)

- **`auspex compare <exam> <one> [<other>]`**, the other defaulting to
  what the first was made `from`. A configuration made from nothing
  needs the second name. A prediction likewise.
- **It is read scenario by scenario and then across them:**
  Mann–Whitney in each, van Elteren across, "better here, worse
  there" when scenarios disagree. This is `Configurations.Compare` as
  built, over scenarios where it was over the settings of other axes.
- **Within a scenario, stages are lined up.** The numbers at the top
  (checks held, flagged steps, tool calls, tokens, time) are taken
  over the stages both sides have, and only those, so every try in the
  comparison is counted over the same ones.
- **Every stage is in exactly one count and no share is given.** With
  ten stages on one side and one on the other, "ahead on every stage"
  and "ahead on a tenth" both mislead. `answer/2` carries the stages
  compared and the stages not compared, with the side that lacks each,
  as fields beside every number taken across stages.
- **The answer says what differed:** from the two definitions
  ("sets DOCS", "lays 2 files under docs/") and from the two sides'
  starting workspaces. Where a side has no tries in a scenario, it says
  so.
- **By label:** `auspex compare <exam> --label change=terse` is each
  configuration so labelled against what it was made `from`, as a list
  of two-configuration answers. The label only selects. No number
  across the pairs: "did it help on all three agents" is three
  answers, and whoever asked reads them together.

### It is never opaque (proposed)

Wherever a configuration is named (`list`, the report, `compare`, the
viewer) it carries three things, the first two derived:

- what it says, in words: who does the work, "sets DOCS", "lays 2
  files under docs/", and what it was made `from`;
- what that did to the starting workspace against its `from`, measured
  by `auspex build`: the paths added, changed and removed;
- its `note`, the author's sentence, held against the other two.

### Finding configurations (the user)

- **A table of configurations, filtered by label, paged.** That is
  the answer to clutter. `retire` stays for what is finished with.
- **Holes are the user's problem.** A list knows only what exists;
  "did we test on Qwen" is a filter. `exclude` goes.
- **A mistyped label is a silent miss,** so `list` prints each label
  key with its values and how many configurations carry each. The
  agent that writes the exam keeps the taxonomy tidy.
- **An agent gets the same list as JSON:** for each configuration its
  name, `note`, `from`, labels, the derived description, the measured
  difference from its parent, and tries by scenario.

### Looking, with no science (proposed)

`auspex run <exam> --look` is for the new feature run once to see what
happened and to have transcripts to talk about.

- **Nothing is asked:** the files need not be committed, nothing
  stops, nothing need be declared. It runs the working tree as it is,
  on the configurations and scenarios asked for.
- **Its tries are marked and counted nowhere:** in no number, no
  comparison, no prediction, never mixed with the others. They are
  graded, so the checks can be read against them.
- **They are for reading:** the viewer lists them apart with their
  transcripts, and `publish` takes them when asked, marked.
- A look that turns out to matter is made again as a configuration.
  Its tries are not promoted.

## How it lands (the user, 2026-12-05)

**The data and the commands can be built once. How it is shown
cannot.** The matrix, stages that do not line up and the end of live
each cut across pages the viewer has, and across what an agent reads.
What is below is a first try, not a design.

**It is right when three things work, and is tweaked until they do:**

- **a person and the product:** the viewer, read cold;
- **an agent and the product:** `compare`, `coverage`, `list` as JSON,
  `results.jsonl`, the skills;
- **a person and their agent:** the agent's answer to "did the new
  docs help" is one the person can check on a page.

**So the cost of going round is in the plan:** the last slice is
rounds, not a port. Each round is something built, looked at on a real
exam with real tries, by a person and by an agent, and changed. The
commands' answers carry a schema number so that a round can change
them (`answer/2`, then 3).

The viewer is dense, and its inline explanations have been taken out
more than once (the user). So a mark, never a sentence a row.

### Stages that do not line up (the user, 2026-12-05: try it, then rework on real data)

**Not built (the user, 2026-12-05, later the same day).** A try is
whole or it is not counted: a stage removed orphans its attempts, a
stage added stales the tries, and back-fill is to come. See slice 3 of
[`whole-configurations-build.md`](whole-configurations-build.md). What
follows, and "Not chained" under "Stages" above, is the earlier
thinking, kept.

The hard case: the exam has stages A, B, C, D; Foo has tries of A and
D, Bar of A and B.

The viewer has most of it already, because a stage's `when` makes the
same shape today. The compare page's Stages section shows "–" for a
side without a stage and "only in Bar" as the outcome; the
configuration page's Stages table gives "right in r of n tries" with
an n per stage. What is missing is one mark.

**A stage strip:** one slot a stage of the scenario, in order, no
words; its legend sits with the section heading.

```
Foo   ■ · · ■
Bar   ■ ■ · ·
      A B C D
```

- filled: every try has the stage
- half: some tries have it
- a faint dot: not asked. Not the dashed square (`sq-lost`), which
  means not reached or undecided.

**Exam page.** The strip sits in the Configuration cell beside "N of M
tries", and only when some configuration is short of a stage. The
measure cells stay: Checks held carries its own denominator. The table
does not line rows up; ticking two and comparing does.

**Compare page.**

```
Foo vs Bar   [ Foo is better · not confirmed ]
Stages   Foo ■ · · ■
         Bar ■ ■ · ·        1 of 4 in both

Tries · over stage A
  Checks held   Foo  ●●●● 3/3
                Bar  ●●●● 2/3
Stages
  A   3 over 2   right in 4 over 3 of 4   Higher, cannot confirm
  B   – over 2                            only in Bar
  D   3 over –                            only in Foo
```

- The two strips are a fact in the header beside "Tries" and "As of".
- The section's heading names the stages its numbers are over.
- The Stages table is as it is. B and D keep their one-sided numbers
  and get no outcome. C has no row and is two faint dots.
- No stage in both: the headline says "not compared".

**Configuration page.** "Stages in order" leaves a faint dot where a
try was not asked a stage, so the columns stay lined up. Orphaned
attempts are not drawn.

**The exam page's table across scenarios (to explore in the rounds).**
Today a row is
a configuration in one place (`cc.fetchcli`). Now `cc` runs in every
scenario, and its tries in two scenarios have different stages and
different counts of checks, so one row of numbers for `cc` would mix
them. No number is taken over a configuration's tries in several
scenarios; that much is fixed. First try: the table shows one scenario
at a time, picked above it, and the line across scenarios exists only
in a comparison, where it is paired. The others: a row for every pair
(the long list again), or a row a configuration with a small cell a
scenario (all at once, and wide).

**Later, not proposed:** a stage filter on the exam table (a chip a
stage, every measure over the chosen ones).

### An agent in the raw files

A try's directory will hold attempts nothing counts and lack ones the
exam asks. So: each attempt's manifest carries its stage's content
hash; `results.jsonl` carries a row for every stage of every try with
its state (`current`, `not_asked`, `orphaned`); and
`skills/auspex-answers` says to read `compare`, `coverage` and the
report, never the bank.

## Git (the user, 2026-12-05: yes)

Three things are called reproducing.

| | needs | git gives it |
|---|---|---|
| grade a try again | the recording | none needed: the bank has it |
| make another try of the same thing | everything the exam and its fixtures held, back on disk | **yes, exactly** |
| have that try meet the same world | the same base image, packages at build, agent, model behind the name | no |

The middle row is where Auspex is weak. Its hashes say that something
moved and cannot give the earlier thing back; `exams-seen/` keeps
`exam.json` and nothing else. The third row stays outside: it can
only be recorded and said.

1. **A part is named by git where it is a whole file or tree** (a
   fixture's `repo/` and `services/`, a hook, the template, a
   configuration's files). The parts cut out of a JSON file keep a
   hash of Auspex's own.
2. **Auspex keeps the snapshot itself, and stops refusing.** Before a
   run, the files of the exam and its fixtures as they are on disk are
   written as a commit under `refs/auspex/<exam>/<log id>`, with no
   change to the branch, the index or the working tree. Every try can
   then be made again, a look and an uncommitted one included; a
   rebase cannot lose it; the refusal of 2026-12-03 has nothing left
   to protect; `exams-seen/` goes.
3. **`run --at <revision>`** lays the exam and its fixtures out from
   that commit under `.auspex/` and makes more tries of anything ever
   tried. The checks stay today's. Found while planning the build: a
   try made of the exam as it was is not a try of the exam as it is,
   so the verbs that read (`list`, `grade`, `report`, `compare`) need
   `--at` too, and the code has one root where this needs two. The
   snapshot is built now; this waits until it is wanted.

**`--uncommitted` goes with the refusal** (mine; the user has no
strong view): a try made from files no branch held is still marked.

**Not yet: a change as a commit.** With 1 to 3 built, the weekly loop
can be run with nothing declared: edit on a branch, run, compare the
configuration at that commit with itself at `main`. Worth trying
before deciding how many declared configurations the loop needs.

**Costs.** The root must be a git repository (the tests' temporary
roots are made one, or keep Auspex's hashes). Auspex writes objects
and refs into the user's repository, never a branch; the refs are on
one machine until pushed. An ignored file a hook reads goes into the
snapshot by force, `Tree.Litter` stays out. A fixture cloned from
elsewhere is as retrievable as its remote. A published root has no
repository, so `publish` goes on carrying the definition.

## Harbor's grading (the user, 2026-12-05: worth investigating)

**Decided (the user, 2026-12-06): `grade` takes Harbor's regrade,**
after the work on Axes, as a slice of its own, on what the spike found
(`project/learnings/harbor.md`, "Harbor's regrade"). With one piece of
advice, which is a condition of the build: **the unsteady parts are
kept behind one Auspex-facing surface.** `grade` asks that surface to
grade a Try's Stages again under the Checks as they are, and is handed
verdicts as it is from any other Check. Harbor's command and its flags,
the layout it writes, which pins it works at, what it needs to have
been collected, and what it does when a file is missing are all behind
it and nowhere else, so a Harbor release that changes regrade is a
change in one file, held by the gate. The same goes for the diff's
`[[artifacts]]` entry, which the compile declares so that regrade does
not rest on Harbor's automatic collection.

Harbor's docs and source at 0.28.0, read by an agent; Auspex pins
0.26.0.

**Take its regrade.** A script check through Harbor is the one place
"checks can be changed later" does not hold: the verdict goes
`outdated` and the try must be made again, on the paid tries.
`harbor job regrade <job> -p <updated task>` runs an updated verifier
over a recorded trial and starts no agent.

- It needs the trial's `result.json` and `artifacts/manifest.json`, a
  task with a separate verifier, and every artifact the new verifier
  reads to have been collected. The task's name and ordered steps must
  be the same.
- `grade` would compile the task as it is now, regrade the try's job,
  and ingest the new rewards as a grade under the new standard.
  `outdated` remains only for a check that reads what the try never
  collected. Most of `HarborCompile.Outdated` goes.
- So collect more when a try is made: the trajectory always.
- **To find out first,** on `evidence-harbor` and podman, for nothing:
  that regrade works on podman at the pin; that a fixture's services
  start again beside it; what it costs in time.

**Leave the rest.** A reward is a number with no pass, fail, error or
needs-judge and no role. RewardKit runs inside the verifier, holds no
quote against a window, and bare nb tries would still need Auspex's
judge. Harbor's numbers are a mean per key. And every release from
0.24 on has a breaking note that touches grading; regrade earns being
held to at every pin, the rest does not.

**Seen on the way:**

- Harbor's docs: "Automatic collection from `/logs/artifacts/` will
  be removed soon". Auspex's diff is written to
  `/logs/artifacts/diff.patch` and `Harbor/Compile.cs` declares no
  `[[artifacts]]` entry for it. Not confirmed against a run; to check,
  and to file as an issue.
- Harbor says which trials do not count (`reward_valid`). `Ingest`
  could read that where it now reads the exception itself.

## What goes, what stays

| goes | becomes |
|---|---|
| axes, values, `exclude`, the cross product | scenarios, and configurations whole |
| the key `axis=value,…` | a configuration's name and a scenario's |
| the axis of worlds, a stage's `when` | scenarios |
| `live`, `HeldAt`, the live span, off live | nothing; `from`, and a label for whoever wants one |
| `--value` | a name, `--label`, `--scenario` |
| `AUSPEX_AXIS_*`, `{{axis.<name>}}` | `AUSPEX_PARAM_*`, `{{param.NAME}}` |
| `combinations.json`, the combination check | each configuration built against its `from` |
| `RefuseChangedValues`, silent remaking | the stop |
| one hash for the exam (`JobHash`) | the record of parts |
| the coverage grid by value | the list of configurations, filtered by label |
| `answer/1` (`change`, `within`, `holding`) | `answer/2`: two configurations, scenarios, stages compared, what differed, cautions |
| `exams-seen/`, the refusal of uncommitted files (if git, 7) | the snapshot |

Stays: stages and `chained`, checks, roles, the standard and its
moves, grading, friction, the bank and its log, tries and attempts,
fixtures, parameters, Harbor, predictions, `retire`, `publish`.

The vocabulary changes: **axis**, **value** and **live** go;
**scenario** and **label** come; **configuration** and **try** are
said again.

## What it costs

- **A third port of every exam in two weeks,** and of the viewer's
  axes pages, `docs/configuration.md`, `docs/cli.md`, both skills and
  `porting-from-suites.md`.
- **The glued names come back for agents:** `cc-terse`, `qc-terse`.
  Labels and retiring manage it; they do not remove it.
- **No holes, no schema.** A grid knew a cell not run and one declared
  impossible, and an agent read the axes to know what could be asked.
  Both are the list now.
- **A chain of `from` grows** and someone has to fold it.
- **Measuring "the same thing" needs a build,** so the stop is slower
  than a refusal where setup hooks are heavy.
- **Tries in a bank are named by key,** mapped once by the author.

## If axes stay

The smaller course: slices 0 to 4 below as they are, plus `before` on
an axis with a pin, and shorter names. It fixes both issues. It keeps
the clutter, the keys and a grid no exam fills.

## Slices

How slices 0 to 4 are built, file by file, is
[`whole-configurations-build.md`](whole-configurations-build.md).

Each ends with the suites green and something to look at. 0 to 4 are
built under axes as they are. 0 to 6 are the data and the commands,
built once; 7 is not.

0. **The record of parts.** Written into each stage's manifest and the
   log entry; `Bank.Stale` compares part by part and names the part.
   Closes issue 22. A try with no record is matched by the earlier
   hashes while they match, and given a record when `run` or `grade`
   next sees it.
1. **Whether the setup held.** The starting point recorded through
   Harbor too; "started differently" in `grade`, `list` and
   comparisons.
   Then the snapshot and `run --at`.
   Beside it and independent: regrade through Harbor, after its spike.
2. **Looking.** The flag, the mark, the viewer's list.
3. **Stages lined up.** Each attempt matched by its stage; not asked
   and orphaned; the top numbers over common stages; the stage strip;
   `results.jsonl`'s states.
4. **The stop,** the same thing by measurement and on the author's
   word, `kept.json`, `--start-over`. Closes the second half of
   issue 21.
5. **Scenarios.** The axis of worlds and stage `when` go; the six exams
   that have one are ported.
6. **Configurations whole, with labels.** Axes and `live` refused with
   what each part becomes; `compare` of two; `build` against `from`;
   the derived description; `answer/2`. Closes the first half of
   issue 21.
7. **How it lands, in rounds** ("How it lands"). The first: the
   viewer's list and filters, the table by scenario, the compare page
   by scenario, the list as JSON, the docs and both skills, on one
   real exam ported with paid tries. Then looked at by a person and by
   an agent, and changed, as many times as it takes. A minor version
   and the CHANGELOG at each round that changes a file.
8. **Later.** A sentence when a comparison's two sides were made far
   apart in time. A number across pairs whose measured differences are
   identical. The stage filter.

## Decided (the user)

2026-12-04:

- A comparison is exactly two configurations, read scenario by scenario
  and then across.
- Live dies; a label for whoever wants one.
- A filterable, paged table answers clutter; holes are the user's
  problem; an agent gets the list too.

2026-12-05:

- The word is **scenario**, and the concept is agreed: the fixture
  the work is done in and the stages asked there; a try runs in one.
  "Section" was dropped: like "stage" it suggests going through all of
  them, and these are alternatives.
- Axes go: an exam declares no axes and values, and Auspex neither
  builds a configuration out of them nor compares along one.
- The agent is a label like any other.
- A plain `run` fills every configuration not retired, in every
  scenario.
- The try stays whole; a stage is matched by all of it; a chained
  exam whose stage list changed is another thing; not chained, a stage
  added or removed is missing data; a stage brought back word for word
  gets its attempts back; a comparison counts every stage once and
  gives no share.
- No sentence a row is added to the viewer for any of this. The stage
  strip is built, looked at on real data, and reworked then.
- Git: the snapshot under Auspex's own ref, no refusal of uncommitted
  files, `run --at`.
- Harbor's regrade is worth the spike; building it waits for what the
  spike finds.
- Tries already in a bank: the author maps each old key to a
  configuration and a scenario once, recorded as a same-thing
  statement. For our own exams; no guide for anyone else yet.
- Scenario by configuration is a matrix of two, kept: two for good,
  always full, a configuration compared and a scenario never.
- The data and the commands are built once; how it is shown to a
  person and read by an agent is built in rounds, and the rounds are
  costed in.
- A stage added later is filled by whole new tries, with no
  back-fill. Tentative: it holds while `run` cannot be narrowed to a
  stage, and is reversed if back-filling shows up as a repair by hand.
- No strong view on the flag names: `--look`, `--start-over`, and
  `--uncommitted` going with the refusal, are mine.

## Open, for the user

Nothing that blocks building. What is left is found out in the rounds
of slice 7: the exam page's table across scenarios, the stage strip,
what an agent needs of the list.
