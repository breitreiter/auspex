---
type: plan
title: Where, who and what changed — three fixed dimensions in place of axes, and what a try is matched by
created: 2026-12-04
status: parked 2026-12-04 (the user: pin it, circle back); proposed; nothing built; thirteen decisions open (end of file). Slices 0, 1, 2 and 4 are worth building whatever is decided
---

# Where, who and what changed

Written from issues 21 and 22 and the conversation of 2026-12-04. The
proposals are mine and to confirm; what the user said is marked.

## Where this stands (end of the sitting, 2026-12-04)

Parked. Read this first: the user's leaning moved after "The model"
below was written, and that section has not been rewritten to it.

**The user's leaning:**

- **A comparison is exactly two configurations, full stop.**
- **Axes are demoted to something like tags:** a way to search and
  filter configurations, trusted as far as any tag somebody typed.

**What that does to the model below (mine, to confirm):**

- "Who" and "What was changed" stop being dimensions. A configuration
  is whole again: who does the work, the parameters, the files, under a
  name the author gives. It may be written `from` another. Three agents
  with and without one change is six configurations.
- A tag is a label, which Auspex already has on exams and fixtures:
  stored, printed, filtered on, never interpreted. A configuration
  gets `labels` (`agent: cc`, `tool-docs: terse`), inherited through
  `from` key by key. `list`, `run` and the viewer select by them;
  nothing is computed from one. `axes.md` kept axes apart from labels
  so that nobody would mistake the interpreted thing for the other;
  this gives up the interpreted thing.
- **A tag finds; the measured difference tells.** What two
  configurations differ in is never read off their tags. It is read
  off their definitions and their tries' starting workspaces ("Whether
  the setup held"). That is what makes tag-level trust enough.
- `compare <exam> <one> <other>`, the other defaulting to what the
  first is made `from`. Nothing is pooled across agents: "did it help
  on all three" is three answers, and whoever asked reads them
  together.
- It is still read section by section and then across them (the user,
  2026-12-04, agreeing): pairing by task is what every source
  recommends, and without it two configurations with tries in
  different sections are compared as if they were alike.
- **Live dies** (the user): no mark, and a label for whoever wants
  one. Read every `live` below as gone.
- Unchanged by the leaning: sections, the record of parts, the stop,
  whether the setup held, looking, git, and Harbor's regrade.

So, of "The model": read "Who: an assistant", "What was changed: a
change", "A try, and its address" and "A comparison is a change against
the base" as superseded; the rest stands. Slice 5 becomes
"configurations whole, with labels", and is smaller.

## Where this comes from

Issue 22: a fixture named by an axis value is in no hash. Issue 21: an
honest addition (a new axis, a stage for a new value) stales every try,
and `run` makes them again without asking. Both come from one thing: a
try is matched to the exam by a key that names every axis and by one
hash for the whole exam.

Stepping back (the user, 2026-12-04):

- If the work were only "keep adding checks" there would be no problem:
  a recording can be graded any number of ways.
- The trouble is the change made after reading transcripts, which
  nobody predicted when the exam was written. An axis is a blunt way to
  record one: it holds a one-line prompt change and a swap of half the
  agent's surface alike.
- Axes cannot be enforced, because the environment does not come apart
  into pieces. The setup scripts are trusted to realise each value, so
  they are themselves a source of damaged tries.
- Two symptoms already: **clutter** (hence `retire`) and **opaque
  configurations** (a key that names every axis, and names that glue
  the values together: `sonnet-revised.bikekitchen`).

What must survive, whatever else changes (the user):

1. More tries can be added later.
2. Checks can be added and changed later.

## Two jobs, and which one is needed

Axes do two jobs.

- **Identity.** What a try met, so that a later try can be told to be
  of the same thing and counted with it. Both lines above need this.
- **Composition.** The claim that a configuration is its values put
  together, so a grid can be filled and one axis read with the others
  held. Neither line needs this, and it is the part that rests on
  trusting the setup scripts.

Nearly everything hard in issue 21 is composition: the key that must
name every axis, `before`, a changed value refused under its name, two
axes touching one path, the combination check, `HeldAt`.

## What the exams use axes for

Every axis in `exams/` on 2026-12-04:

| what it is | axes | exams |
|---|---|---|
| where the work is done, with the stages that belong there | `repository`, `project`, `planted`, `workspace`, `script`, `ending` | code-change, agent-onboarding, nb-changes, exam-authoring, conformance, gate-oracle |
| who does it | `assistant`, `route` | all |
| one thing somebody changed | `docs`, `skill`, `extra` | tern-docs, readme-answers, exam-authoring, agent-onboarding, smoke |

- No exam crosses two things somebody chose to change.
- Every stage `when` in `exams/` (21 of them) says only which place a
  stage belongs to. No check in `exams/` has a `when`.
- The clutter is the first row times the second: `code-change` names
  15 configurations for 5 assistants, `agent-onboarding` 12 for 4.

## What other tools do (looked up 2026-12-04)

Three passes over official docs and source, by agents; a quote was
read through a summarising fetch, so check one before repeating it
elsewhere. "Not documented" means the pages read did not say.

**Nobody else declares a grid across runs.** Braintrust, LangSmith,
Weave and MLflow each have a named run of one setup (an experiment, a
run), and a comparison is "pick two, one is the baseline". promptfoo
alone declares a matrix (prompts by providers by tests), and only
inside one execution. Product experiments (Microsoft's platform) run
each change as its own two-arm test against a control and found
interactions between them in "0.002%" of pairs.

**The fixed dimensions are the same everywhere: task, system,
repetition.** Inspect: task by model by epoch. Harbor: task by agent by
sample. A one-off treatment is a task argument (Inspect's `-T`), an
agent setting, or a new task. None has a general factor.

**The baseline is usually the parent.** DVC: an experiment is a named
child of a commit and is shown beside it. asv: "by default, the parent
of the tested commit". Braintrust: the most recent experiment on the
same git branch.

**"The same thing" is decided one of two ways, and each has our bug.**

- By content. Harbor refuses to resume a job whose `lock.json` task
  digest moved. Weave versions an object when its code or parameters
  change. asv ignores results whose benchmark `version` moved, by
  default "a hash of the source code of the benchmark function and
  setup"; a changed helper or data file invalidates nothing, which is
  issue 22 exactly.
- By the author's word. Inspect's eval set reuses a log on task file,
  name, arguments, model and an author-set `version`; an edit with no
  bump is reused silently. Inspect Evals bumps "when a task changes in
  a way that breaks fair evaluation comparisons". METR: "we recommend
  not meaningfully changing the task. Instead, you can create a new
  task".

**Adding tries later, pooled, is rare.** Repetitions are an option of
one execution everywhere (`trial_count`, `num_repetitions`, `--repeat`,
`trials`, epochs). Inspect's eval set can be amended with more epochs.
Harbor cannot: a larger `n_samples` is another job. No hosted platform
documents pooling across executions. The bank is ahead here.

**Grading later is common.** `inspect score`, `harbor job regrade`
("without rerunning the agent"; it needs every artifact the new
verifier reads to have been collected), Braintrust, LangSmith and
MLflow on kept traces.

**Saying what differed is rare and valued.** Weave's comparison lists
each side's model version, properties and dataset version, with "Diff
only", and warns "Dataset inconsistency detected… compare the results
with care". CodSpeed's changelog describes diffing the two runs'
environments. MLflow keeps the git commit and the uncommitted diff.

**On rigour.**

- Pair by task, and say the smallest effect a comparison could confirm
  (Miller, "Adding Error Bars to Evals", 2024). Its formulas are for
  many questions and give no procedure for 4 to 20 tries.
- Agents vary run to run at temperature 0; ten runs on SWE-bench
  Verified resolve about two points (Bjarnason, Silva and Monperrus,
  2026).
- The environment moves scores by itself: resource settings alone
  moved Terminal-Bench by six points (Anthropic, "Quantifying
  infrastructure noise"). Bencher and asv run base and head back to
  back for this reason.
- A full factorial needs every combination to be runnable, and NIST
  advises against it past four factors. One change at a time does as
  well where runs are few, effects are large and they add up.
- The apparatus has its own checks: an A/A test (the same thing twice
  must not differ) and the sample-ratio check. Neither says a
  treatment did what was meant.

Sources are listed at the end.

## How it is used (the user, 2026-12-04)

- **Across agents is a normal Thursday.** Claude Code, Qwen Code and
  Codex, side by side, every time.
- **Fixture data grows when there is free time.** Places and stages are
  added for as long as the exam lives.
- **The aim is always small:** one tool call improved, a couple of
  markdown files. A change is tried, read, and kept or dropped.
- **Sometimes there is no science.** A new feature is run once to see
  what happened and to have transcripts to talk about. Nothing is
  compared and nothing is being improved.

So the three kinds in the table above are the model, each a dimension
of its own, and there is a fourth thing that is no comparison at all.

## What follows from that

1. **Three fixed dimensions in place of free axes:** where, who, and
   what was changed. They are what the exams use and what every other
   tool fixes. Who is a dimension and not a property of a
   configuration, because a change is read across all three agents
   every time.
2. **A change is tried against the exam as it is, one at a time.**
   Changes are not crossed with each other: nobody has, NIST's handbook
   and the product-experiment practice say it is rarely worth it, and
   with few tries and small additive effects one at a time does as
   well.
3. **A change ends.** It is adopted and becomes how the exam is, or it
   is dropped. Either way it leaves the lists. This is the answer to
   clutter that `retire` was standing in for.
4. **Match by content, part by part, and say which part moved.** By
   content, because an author's version number is the silent failure
   Inspect has. Part by part, because one hash is asv's bug and ours.
5. **Measure what differed and whether the setup held,** since trust in
   the setup scripts is the weak point and both can be read off the
   tries.
6. **Looking is not measuring, and gets its own door** with none of the
   ceremony.

## The model

The words "section" and "change" are provisional (open, 2).

### Where: a section

An exam's stages are grouped into **sections**. A section names its
fixture and holds its stages in order. An exam with one section writes
`fixture` and `stages` at the top as it does now and never meets the
word.

- The axis of worlds and every stage `when` go.
- **Adding a section touches no try already made.** That is how fixture
  data grows. A stage added to an existing section is a different
  section's worth of work for every try in it, so new data goes in a
  new section unless the old tries are meant to be made again.
- This amends B7 of `bank.md` ("several jobs are several exams").

### Who: an assistant

Declared once, by name, as the values of an `assistant` axis are today:
an agent at its pin and a model, or nb with its provider, and the
route.

```json
"assistants": {
  "cc":    { "agent": "claude-code", "agent_version": "2.1.301", "model": "claude-sonnet-5-5" },
  "qc":    { "agent": "qwen-code",   "agent_version": "0.25.2",  "model": "qwen3-coder-next" },
  "codex": { "agent": "codex",       "agent_version": "0.163.0", "model": "gpt-5.5" }
}
```

### What was changed: a change

The exam with no change is **the base**: the fixture as it is, the
parameters at their defaults. A change is a named difference from it.

```json
"changes": {
  "restructure": {
    "note": "a quickstart per language, the Python one left on /v1",
    "set": { "DOCS": { "path": "docs/restructure" } }
  },
  "restructure-2": { "from": "restructure", "files": { "path": "changes/quickstart-fix", "to": "docs" } }
}
```

- **It can say what a value can say today,** less who does the work:
  parameters the base declares, files laid over the checkout. It adds
  no steps.
- **`from` builds on another change;** files are laid in the order of
  the chain. Two changes are never otherwise put together.
- **Its identity is what it resolves to,** by content. `from` is how it
  is written, and in no hash.
- **Adding one touches nothing else.** No try's address names it.
  Issue 21's first failure is gone by construction and `before` is not
  needed.

### A try, and its address

A try is one assistant, in one section, with one change or none, once.
Its address is those three names and a number: `restructure`, `cc`,
`toolshed`, 2. "Configuration" stays the word for what a try ran as, an
assistant with a change or with none; nobody has to name one.

- **`tries`** is how many are wanted of the base, for each assistant in
  each section. `auspex run <exam>` makes those.
- **`auspex run <exam> restructure`** makes as many of that change, on
  every assistant in every section; `--assistant` and `--section`
  narrow either. A change is run when someone asks, so the changes
  lying about cost nothing.

### A comparison is a change against the base

- **`compare <exam> restructure`** is against the base (or, with a
  `from`, also against that), in each assistant and section, then
  across them: Mann–Whitney in each, van Elteren across, and "better
  here, worse there" when they disagree. A tool call that helps Claude
  Code and hurts Codex is said so. This is `Configurations.Compare`
  as built, over two known dimensions.
- **`compare <exam> --assistant qc --against cc`** reads one assistant
  against another, on the base, across sections.
- **The answer says what differed,** from the change's definition and
  from the two sides' starting workspaces as the tries recorded them,
  and where a side has no tries (a section added since).
- A prediction names a change, and is otherwise as it is.

### A change ends

- **Dropped:** `retire`, with its reason and date, as today.
- **Adopted:** the author makes the base what the change made it (moves
  the files into the fixture, changes the default) and takes the change
  out. Auspex then finds the base moved, and finds by measurement that
  it now starts from what the change's tries started from. Those tries
  are the base's from then on, with nothing made again and nothing
  taken on anyone's word.
- The base's earlier tries stay, as the base as it was until that date,
  so the comparison that justified adopting the change can still be
  read. How that is addressed is open (4).

### It is never opaque

Wherever a change is named (`list`, the report, `compare`, the viewer)
it carries three things, the first two derived:

- what it changes, in words: "sets DOCS", "lays 2 files under docs/";
- what that did to the starting workspace, measured by `auspex build`
  against the base: the paths added, changed and removed;
- its `note`, the author's sentence, held against the other two.

`build` loses the combination check and `combinations.json`: nothing is
added up.

### What a try met is a record of parts

For both issues, and needed whether or not axes go. Each try records:

| part | by |
|---|---|
| the assistant | agent, pin, model, provider, route |
| the change | what it resolves to: each parameter, each tree of files by content |
| the stages | the section's, in order, each by prompt and answer sheet |
| the fixture | its source by content; how it is built (the `image` block, `stack`, declared parameters and their defaults); its `services/` by content |
| the program | the template |
| the hooks | each script by content |
| how it runs | `chained`, `nb.runner` and `nb.mounts`, `limits`, the `oracle` block |
| where it started | the workspace after the files were laid and the setup hook ran (`start_tree`; through Harbor, a hash of the compiled `environment/`) |

A try is current while every part but the last is what it was. From
that:

- **Issue 22 is closed,** and five more of its kind found on a scratch
  copy of `smoke`: a stage's `when` narrowed so a configuration loses a
  stage, `chained` flipped, an exam parameter's default, `nb.mounts`,
  and (by reading) a fixture's `services/`. All leave tries current
  today.
- **Auspex can say what moved:** "fixture tern-shop's source changed".
- **An edit undone makes the tries current again.**
- **A change reaches only the tries that met it.**

### When a part moves: three answers, one rule

One rule replaces two (`RefuseChangedValues`, and stale tries made
again silently). When `run` or `publish` finds that tries no longer
match, and none has been made since, it stops, says which part moved
and how many tries are concerned, and asks which happened:

- **It is a new thing.** Then it is a change, or a section, or an
  assistant, under a new name, and what the earlier tries met is left
  as it was.
- **It is the same thing.** Two ways, and Auspex says which:
  - **by measurement:** `auspex build` finds that the tries would start
    from what they started from, and every other part is unchanged.
    Files moved between a change and the fixture, a pin moved into a
    parameter that lays the same tree. Nothing is asked of the author;
    adopting a change is this.
  - **on the author's word,** about that part, with a reason, where
    measurement does not reach (an image step, a service, a hook):
    `exams/<exam>/kept.json`, committed, in no hash, with a schema
    name. Every comparison that reads those tries says so, with the
    reason and the date.
- **Start over.** `run --start-over` makes the tries again. The earlier
  ones stay on disk.

`list`, `grade` and `report` say the same and do not stop.

### Whether the setup held

Two measurements, both from tries already made:

- **The same thing twice.** Two tries of one address that started
  differently are said so by `grade`, `list` and every comparison that
  reads them. A setup script that fetches whatever is newest, or fails
  half way, shows here.
- **What differed between the sides.** A comparison lists the paths on
  which the two sides' starting points differ. A `restructure` that
  also touched `src/` shows here.

Neither reaches inside an image or a running service; that stays a
check's job (`toolchain-built`, `another-tally`).

### Looking, with no science

`auspex run <exam> --look` (the flag's name is open, 6) is for the new
feature run once to see what happened.

- **Nothing is asked:** the files need not be committed, nothing stops,
  no change need be declared. It runs the working tree as it is, on the
  assistants and sections asked for.
- **Its tries are marked and counted nowhere:** in no number, no
  comparison, no prediction, and never mixed with the others. They are
  graded, so the checks can be read against them.
- **They are for reading and for talking about:** the viewer lists them
  apart with their transcripts, and `publish` takes them when asked,
  marked.
- A look that turns out to matter is made again as a change. Its tries
  are not promoted.

## What goes, what stays

| goes | becomes |
|---|---|
| free axes and values, `exclude`, named configurations | sections, assistants, changes |
| the key `axis=value,…` and glued names | change, assistant, section |
| the axis of worlds, a stage's `when` | sections |
| `live` on an axis, `HeldAt` | the base |
| `--value`, `--configuration` | a change's name, `--assistant`, `--section` |
| `AUSPEX_AXIS_*`, `{{axis.<name>}}` | `AUSPEX_PARAM_*`, `{{param.NAME}}`; a setup reads parameters only |
| `combinations.json`, the combination check | each change built against the base |
| `RefuseChangedValues`, silent remaking | the stop |
| the coverage grid by value | tries by change, assistant and section |

Stays as it is: stages, checks, roles, the standard and its moves,
grading, friction, the bank and its log, tries and attempts, fixtures,
parameters, Harbor, predictions, `retire`, `publish`, the uncommitted
mark. A check's `when` names a change or an assistant.

Honestly said: this is axes with three of them fixed and the third
tried one value at a time. What is given up is the free axis and the
crossing of two changes; what is gained is that nothing has to be named
for every axis, and that adding to any dimension disturbs nothing.

## What it costs

- **A third port of every exam in two weeks,** and of the viewer's
  axes pages, `docs/configuration.md`, `docs/cli.md`, both skills and
  `porting-from-suites.md`. It is closer to proctor 0.3 (arms and
  tasks), so the map from `master` gets shorter.
- **Two changes cannot be tried together** except by writing a third
  `from` one of them. If that turns out to be wanted often, this was
  the wrong call.
- **Something that is neither where, who nor a change has no home:** a
  customer's toolchain version held as a world of its own, swept and
  never adopted (`axes.md`'s Go 1.20). Here it is sections, or a change
  that is never adopted. No exam has one today.
- **Tries in a bank are named by key.** See decision 5.
- **Measuring "the same thing" needs a build,** so the stop is slower
  than a refusal where the setup hooks are heavy.

## If axes stay

The smaller course, for comparison: slices 0, 1 and 4 below as they
are, plus `before` on an axis with a pin (the value's hash when tries
were first placed there), and shorter names. It fixes both issues. It
keeps the clutter, the keys, and a grid no exam fills, and gives
looking no door.

## Opaque configurations with tags, gamed out (2026-12-04; mine, to confirm)

The user: the experience is about the same for a person, perhaps not
for an agent; the viewer compares two configurations already;
predictions name whole configurations already; a comparison of tag
against tag, untrusted, is mostly being more honest about what is
claimed today. Agreed on all four. What walking through it turned up:

### The line it draws

**Auspex vouches for what it hashed and what it measured. Everything
somebody typed is the author's word, and is shown as that.**

| typed, and trusted as a tag | hashed or measured |
|---|---|
| a configuration's name, its `note`, its `labels`, its `from` | what it resolves to (the record of parts) |
| | what its tries started from, and where two sides' starting points differ |
| | the tries, and the grades under a standard |

For that to hold, **a label can change nothing a try meets.** It is in
no hash and reaches no hook, no program template and no check
(`AUSPEX_AXIS_*` and `{{axis.<name>}}` go, and nothing takes their
place). A setup reads parameters. A check's `when` names
configurations, never a label. This is the rule that makes a tag a tag.

### A Thursday

One tool description reworded, on three agents.

```json
"configurations": {
  "cc":          { "agent": "claude-code", "…": "…", "labels": { "agent": "cc" }, "live": true },
  "cc-terse":    { "from": "cc",    "files": { "path": "changes/terse" }, "labels": { "change": "terse" } },
  "qc-terse":    { "from": "qc",    "files": { "path": "changes/terse" }, "labels": { "change": "terse" } },
  "codex-terse": { "from": "codex", "files": { "path": "changes/terse" }, "labels": { "change": "terse" } }
}
```

- `auspex run <exam> --label change=terse` makes the three.
- `auspex compare <exam> cc-terse` is against `cc`, section by section
  and across them. Three commands, three answers.
- **Tag against tag needs no algebra of labels:** `auspex compare
  <exam> --label change=terse` is each configuration so labelled
  against what it was made `from`, as a list of two-configuration
  answers. The label only selects. Each answer carries the measured
  difference, so three pairs that are not the same change show it
  ("in codex-terse the sides also differ in `AGENTS.md`").
- **No number across the pairs,** at least at first. One could be
  given later where the measured differences are identical, which is
  a stronger ground than "every other axis held" ever was.
- **Adopting is moving `live`** to `cc-terse` and retiring `cc`. The
  next change is made `from` it. Folding the files into the fixture
  later costs nothing, since identity is what a configuration resolves
  to.

### Where it is the same or better

- **The viewer:** the compare page takes two configurations as it does.
  The coverage page by axis and value becomes a list of configurations
  filtered and grouped by label.
- **Predictions:** unchanged.
- **A configuration read cold** is clearer than a key: its derived
  description and measured difference, where a key gave three names to
  be trusted.

### Where it bites

1. **The clutter and the glued names come back for agents.** Three
   agents and five changes are fifteen entries, each needing a name of
   its own, so `cc-terse` and `qc-terse`. That is both of the symptoms
   this started from, at two parts where it was three (the place is a
   section now). Labels and retiring manage it; they do not remove it.
   The alternative is to keep one structural exception, the agent: a
   change written once and run on each. See open 11.
2. **A mistyped label is a silent miss.** `agent: cc` beside
   `agent: claude-code`, and a filter leaves half out. `list` should
   print each label key with its values and how many configurations
   carry each, so a value with one carrier is seen.
3. **There are no holes any more.** A grid knew a cell that had not
   been run, and one declared impossible. A list of configurations
   knows only what exists. "Where have we no data" becomes a question
   the agent answers from labels, on their word. `exclude` goes.
4. **For an agent, the schema it read is gone.** The axes were the
   declaration an agent read to know what could be asked (`axes.md`,
   decision 2). In its place `coverage` gives, for each configuration:
   name, `note`, `from`, labels, the derived description, the measured
   difference from its parent, tries by section. That is more to read
   and says more. `answer/1` becomes `answer/2`: two configurations,
   cells by section, what differed, cautions; `change`, `within` and
   `holding` go. `skills/auspex-answers` is rewritten.
5. **A chain of `from` grows** as changes are adopted one after
   another. It is only how a configuration is written, so it can be
   flattened at any time; someone has to do it.

### The user's answers to the four (2026-12-04)

1. Clutter: a filterable table of configurations with controls made
   from the labels, paged. That is enough.
2. Mistyped labels: fair; the agent that writes the exam has to keep
   the taxonomy tidy.
3. Holes are the user's problem now. The list and its filters answer
   "did we test on Qwen".
4. An agent may need the list too (as JSON).

### What becomes of live (the user: "quite clever, and it will die")

**What it does today, with one mark an axis:**

- It says which axes are ours and which are our users': an axis with a
  live value is a choice we made, one without is swept.
- So one mark means "what we ship, on everything our users run". Moved
  once, it moves for every agent.
- It is what everything else is compared with, where every other axis
  is held (`HeldAt`), and what a prediction is against.
- It gives coverage its two readings: the live span (what we ship,
  crossed with what users run, and how much of it has tries) and how
  far off live a configuration is (`OffLive`).

**Why it dies:** a whole configuration has no axes, so nothing says
which part of it is ours and which the user's. That distinction was the
clever part, and it is exactly what "opaque" gives up.

**What each job becomes:**

| job | becomes |
|---|---|
| what to compare with | `from`. Better where they differ: "against what it was made from" stays true after live moves |
| where the other axes are held | nothing; there is nothing to hold |
| a prediction's other side | `from`, or `against` |
| the live span, off live | a filter on the list |
| "what we ship", moved once for all agents | the open part, below |

**Three ways to say what ships:**

- **A mark on each configuration.** Plain, and it can say what the
  axis could not: shipped on Claude Code, not yet on Codex. Moving it
  is one edit an agent, and two of three moved is a state nothing
  notices.
- **A label** (`status: live`). Then Auspex computes nothing from it
  and live is gone as a concept, kept only as a habit.
- **No mark: the roots are what ships.** A configuration made `from`
  nothing is the exam as it is, on one agent. A change is whatever is
  made from one. Adopting is making the exam that way (the files into
  the fixture, the default changed): one edit, every agent, and by
  measurement the change's tries become the root's. This is the old
  cleverness back, held by the fixture where an axis held it, and with
  git it is `main`: the moves of live are commits. It asks that a root
  say who does the work and nothing more, which is decision 11 by
  another door; and adopting goes through the stop, so it is as good
  as the measurement of "the same thing" is.

**Decided: live dies** (the user, 2026-12-04). Auspex cannot know what
the developers and the writers are doing, so "this is what ships
today" is not its to assert, and asserting it is a little dishonest.
Whoever wants the mark makes a label and carries it. So the second of
the three, and from it:

- No `live` in `exam.json`; one left there is refused with "a label,
  if you want one".
- `compare` with one name is against its `from`; a configuration made
  from nothing needs the second name. A prediction likewise.
- `retire` refuses nothing for being live.
- Nothing is adopted as far as Auspex knows. The author makes the next
  change `from` whichever configuration they now build on, and folds a
  chain into the fixture when it suits them.
- The argument for keeping the agent structural through the roots
  (open 11) goes with it. With the user's first answer above (a
  filterable table is enough), 11 leans to "a tag like any other".

## Stages, once there are tries (the user's question, 2026-12-04; mine, to confirm)

The worry: stages 1 and 2 have tries, a stage is put between them, and
the last stage now starts from everything the new one did. Comparing
its old tries with its new ones is jagged.

**That is right, and it is why a section's stages, in order, are part
of what a try met.** Add, remove or move one and the section's tries no
longer match; `run` stops and says so. No comparison is ever made
across two stage lists, and a try stays whole: what it held is counted
"of all that apply", so two tries with different stages have no common
measure anyway.

**What an inserted stage really changes depends on the exam:**

- **Chained:** everything after it. Everything before it is untouched,
  since nothing later can reach back.
- **Independent** (the default): the workspace is restored before each
  stage, so the files are what they were. What is outside the workspace
  is not restored: a service keeps what it was sent, the container
  keeps what was installed. So "the same" is likely and not shown.

**What the exams have** (2026-12-04): none is chained. Nine of
thirteen run one stage a try. Four run several independent ones:
`tern-docs` and `readme-answers` six, and the scripted `smoke`, `gate`
and `playground`.

**So, proposed** (withdrawn 2026-12-05; see "The try stays whole"):

1. **A section's stage list is fixed once it has tries.** To change it,
   copy the section under a new name and leave the old one, as METR and
   Inspect Evals advise for a task. Two configurations are compared in
   the sections both have tries in, and the answer says where one has
   tries the other lacks.
2. **New work is a new section,** which touches nothing. This is how
   fixture data grows.
3. **A stage means "the same sitting, in this order".** Work that does
   not need the sitting is better as a section of its own: adding and
   removing it is then free, and the question of what a stage left
   behind does not arise. It costs a container a stage where it was a
   container a try, and the measure changes from one try's count over
   six stages to six sections read together. What that does to what
   four tries a side can confirm has not been worked out.

Not proposed: counting an old try for the stages before an inserted
one, or for all of them when a stage is added at the end. It is true
to what they met, and it makes tries of different lengths in one
section, which is the jaggedness again.

### Stages were doing two things (the user, 2026-12-05)

- **The first: one long piece of work, looked at part way, or given a
  natural follow-on.** That is chained.
- **The second: a bundle of loosely related tests of one thing.** From
  early work on an in-product chat assistant: twenty-odd tests, each
  setting up the system prompt and tools, a user prompt (and some fake
  history, later mostly an oracle), a fake state of the world for that
  one test, then run as an nb program and graded. Nothing continued
  from one to the next. They were together because the job was "test
  this assistant". It was dropped for its complexity: every step was a
  small configuration of its own.

**What follows** (mine; withdrawn 2026-12-05, see "The try stays
whole"):

- **The two get a word each.** A stage is the first and only the
  first: the stages of a section always build on each other, and
  `chained` goes. The second is the section: one test, with its own
  state of the world, run as a try of its own. This settles open 13
  the way "Stages, once there are tries" leaned.
- **The through line is the configuration.** "The thing being tested"
  (the assistant's system prompt and tools, on some agent) is said
  once, for every section. What made each step a small configuration
  was that the subject and the test were set up in the same place.
- **A section carries its own state of the world,** the way a
  configuration carries its change: `files` laid over the fixture and
  `set` on declared parameters, with its prompt, its answer sheet and
  its expected values. Twenty tests are twenty short entries over one
  fixture, never twenty fixtures. A section with one stage is written
  flat.
- **The order is fixed:** the fixture, then the section's files, then
  the configuration's. A section and a configuration may not lay the
  same path or set the same parameter; that is refused at load (it is
  today's refusal of two axes touching one path, kept for the one pair
  left). It is what stops a test from quietly redefining the subject.
- **What a try met** gains the section's files and parameters as a
  part.
- **There is no "once through the whole suite"** as a unit. Each
  section has its tries; a configuration is read section by section and
  then across them, which is pairing by test. The exams that run
  several independent stages become that many sections: `tern-docs`
  and `readme-answers` six each.
- **The cost** is a container a section where there was one a try,
  through Harbor. For a chat test on bare nb with no tools there is no
  container at all.
- The word is still open (2). "Case" and "question" are the nearest;
  an exam is "one question" in the vocabulary today.

### The try stays whole; stages are lined up, not walled off (the user, 2026-12-05)

The user, against the two proposals above: stages are grouped in one
try for the reader's sake. A configuration's tries, each once through
everything, are easy to look at and to compare, and they stay roughly
comparable with caveats everyone understands. A try for every section
makes both the quick read and the close one harder, and the uneven
tries still have to be lined up. Walling sections off buys little.

**Agreed, and withdrawn:** independent stages as sections of their own,
a section's stage list fixed once it has tries, and "no once through
the whole suite". Each moved the lining up somewhere else and took
away the one unit a person reads, the try. `chained` stays as it is.
A section is a place and its stages, as it was before these two
proposals: one stage or several, and a try is once through them.

**What does need doing is smaller: say what each attempt met, not what
the exam is.** Today one hash for the whole exam covers every stage's
prompt, so any edit to any stage stales every try. In the record of
parts, a try lists its stages in order, each by content (prompt,
answer sheet). Then:

- **Not chained:** an attempt is the same thing while its own stage is.
  The workspace is restored before each stage, so another stage being
  added, removed or reworded does not touch it. (What is outside the
  workspace is not restored: a service keeps what it was sent. Said,
  not shown, as today.)
- **Chained:** an attempt is the same thing while its stage and every
  stage before it are. A stage put in the middle leaves the earlier
  ones alone and makes the later ones something else. Added at the end,
  it touches nothing.

**A comparison lines up by stage.** Two configurations are compared on
the stages whose attempts on both sides met the same thing. A try's
count is taken over those stages, so every try in the comparison is
counted over the same ones. The stages left out are named with why
and how many tries each side has of them: "stage 4 was added on
2026-12-05: two tries here, none there"; "stages 3 and 4 follow a
stage that was put in before them: compared up to stage 2". This is
the caveat everyone understands, written down by Auspex.

**The stop does not fire for a stage.** Adding, removing or rewording
a stage is not a new thing; it leaves tries short of a stage, and
`run` and `coverage` say which. The stop keeps to what every stage of
a try meets: the fixture, the program template, the hooks, how it
runs.

**Open: how the short tries are filled.**

- Whole new tries only. Simple, a try stays whole, and it pays for
  every stage to get one: four more tries of `tern-docs` for a seventh
  stage is twenty-eight attempts for four wanted.
- Or, where not chained, `run` makes only the missing stage for the
  tries that lack it (the back-fill `bank.md` planned and never built).
  Sound for the workspace, since the stage starts from the same commit.
  Through Harbor it is a fresh container from the same image, so it is
  as close as two tries are, not closer. It makes a try whose attempts
  were made on different days.

Leaning to the first until the cost is felt, since nothing else in
the bank makes a try in two sittings.

**Kept from "Stages were doing two things":** the user's account of
the two uses, as history. The bundle of loosely related tests is what
an unchained exam with several stages already is. Its per-test state
of the world (files and parameters on a stage) is not proposed: it is
the "small configuration a step" that got the bundle dropped.

### A stage added or removed is missing data (the user, 2026-12-05)

The user: read a stage added after a try as skipped for that try, and
ignore the attempts of a stage that has since gone ("orphaned"). The
comparison is still uneven, but it is now a question of missing data,
which is easier. An orphan must be told apart for good: add
`handle_error`, remove it, add it back some day, and the old attempts
must not come back by name.

**Agreed. Three states, all worked out when read, none written into a
try:**

- **not asked:** the exam has a stage this try has no attempt of.
  Counts neither for nor against. (Not `skipped`, which is written by
  `run` and means stopped or lost; `not_reached` counts against.)
- **orphaned:** the try has an attempt of a stage the exam no longer
  has, or has under other content. Kept on disk, read by nothing,
  listed like stale tries are.
- **current:** both have it, the same.

**This missing data is the mild kind.** Whether a try was asked a stage
depends on when the try was made, never on how the agent did, so
leaving it out biases nothing. What it does carry is time: the tries
that have the new stage are the later ones, which is the caution
`built_from` already gives for mixed conditions.

**A stage is matched by its content, not its name** (prompt, answer
sheet; chained, the stages before it too). So:

- `handle_error` brought back with another prompt: the old attempts
  stay orphaned.
- Brought back word for word: they are current again. They met exactly
  what a new attempt would, which is the rule everywhere else in this
  plan (the same thing by measurement).

If the second is not wanted, content cannot do it and something has to
be said: a committed record of the removal beside `retired.json`
(stage, content, date), after which that content is orphaned whatever
the exam says. Not proposed until it is wanted; it is one more file
an author can forget.

**An agent in the raw files.** A try's directory will hold attempts
nothing counts and lack ones the exam asks. Three things, cheapest
first: each attempt's manifest already names its stage and gains the
stage's content hash, so a reader can tell; `results.jsonl`, which
`report` writes, carries a row for every stage of every try with its
state (`current`, `not_asked`, `orphaned`), so the file an agent is
likeliest to open is already lined up; and `skills/auspex-answers`
says to read `compare`, `coverage` and the report, never the bank.

### Stages: what the user decided (2026-12-05)

1. **A stage is matched by all of it.** Whatever a stage declares that
   the agent meets is in the match, in full. Today that is the prompt
   and the answer sheet; the rule is the whole stage, not the prompt,
   so anything a stage gains later joins it. (Its `about`, its checks
   and its expected values stay out, as now: a label and the standard.)
2. **A stage brought back word for word gets its old attempts back.**
   No record of removals.
3. **Chained: a changed stage list is another thing.** Add, remove,
   move or change a stage of a chained exam and its earlier tries no
   longer match, whole: not a key missing teeth, a key of the wrong
   size. This replaces "the stages before the inserted one stay
   comparable" above. That was true to what they met, and it is a
   special case for a kind of exam nobody has; the stage list in order
   is simply a part of what a chained try met, and the stop applies.
4. **Not chained: missing data, lined up as well as can be.**

**How a partly lined-up comparison is said.** The user's case: A and C
have ten stages, B has one. "C is ahead of B on every stage" misleads,
since it is one stage; "on a tenth" misleads the other way, as if B
were ahead on the other nine. So:

- **Every stage of the exam is in exactly one count,** and the counts
  are given together, never as a share: "of 10 stages: 1 compared (C
  ahead), 9 not compared (B has no tries of them)". Where both sides
  have everything: "of 10: C ahead on 9, A on 1".
- **No percentage of stages,** in `compare`, the report or the viewer.
  A share needs a denominator and neither one is right.
- **The number across stages names its stages:** "over the 1 stage
  both have", in the same sentence as the number, and in `answer/1` as
  fields (`stages_compared`, `stages_not_compared` with the side that
  lacks each), so an agent cannot quote the one without the other.
- **Coverage comes first when it is partial:** the line about what was
  not compared is above the result, not in the cautions under it.

Auspex still says who is ahead on what was compared and no more; what
one stage of ten is worth is the reader's.

**Pinned (the user, 2026-12-05): how this is shown is not settled.**
The four points above are what must be true of the numbers, and they
hold for `compare` and `answer/1`. In the viewer they ask for room it
does not have: it is already dense, and several passes have taken out
inline text that explains what a row means. No sentence per row is to
be added for this. What the viewer does with a partly lined-up
comparison waits for a design of its own.

### Showing stages that do not line up (2026-12-05; mine, to confirm)

The hard case: the exam has stages A, B, C, D; Foo has tries of A and
D, Bar of A and B. Asked for with no sentence a row.

**The viewer has most of it already,** because a stage's `when` makes
the same shape today (in `code-change` a configuration runs only its
repository's stages). The compare page's Stages section shows "–" for
a side without a stage and "only in Bar" as the outcome
(`View/ComparePage.cs`); the configuration page's Stages table gives
"right in r of n tries" with an n per stage. What is missing is one
mark, and what the top numbers are taken over.

**The mark: a stage strip.** One slot a stage of the exam, in the
exam's order, no words; its legend sits with the section heading, as
`project/view/exam-page.md` already asks.

```
Foo   ■ · · ■
Bar   ■ ■ · ·
      A B C D
```

- filled: every try has the stage
- half: some tries have it (a stage added after the first tries)
- a faint dot: not asked. Not the dashed square (`sq-lost`), which
  already means not reached or undecided.

**Exam page, the configurations table.** The strip sits in the
Configuration cell beside "N of M tries", and only when some
configuration of the exam is short of a stage; an exam where all line
up shows nothing new. The measure cells stay: Checks held already
carries its own denominator, and rows already differ in it under
`when`. The table does not line rows up. Ticking two and comparing
does.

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

- The two strips, one above the other, are a fact in the header beside
  "Tries" and "As of". The column both fill is the explanation.
- The headline and all five measures are taken over the stages both
  sides have, and only those: checks held, and flagged steps, tool
  calls, tokens and time too, since a try's totals over different
  stages are no more comparable. The section's heading names them.
- The Stages table is as it is. B and D keep their one-sided numbers
  for close reading and get no outcome. C has no row (neither side has
  it) and is two faint dots in the strip.
- No stage in both: the headline says "not compared"; the note for
  that is already there.

**Configuration page.** In the tries table, "Stages in order" leaves a
faint dot where a try was not asked a stage, so the columns stay lined
up from try to try. Orphaned attempts are not drawn. The Stages table
does not change.

**`compare` and `answer/1`** carry the same: the stages compared, and
the stages not compared with the side that lacks each, as fields beside
every number taken across stages.

**Later, not proposed:** a stage filter on the exam table (a chip a
stage, every measure taken over the chosen ones, a row that lacks one
dashed out). It would make the table itself line up and it sits well
with filtering by label. It is more than this needs.

## Git (the user's question, 2026-12-04; mine, to confirm)

Whether to lean on git more, and whether that helps the core need: to
take the same shot again, any number of times.

### What "again" needs, and what git gives

Three different things are called reproducing.

| | needs | git gives it |
|---|---|---|
| grade a try again | the recording | no, and none is needed: the bank has it |
| make another try of the same thing | everything the exam and its fixtures held, back on disk | **yes, exactly** |
| have that try meet the same world | the same base image, the same packages at build, the same agent, the same model behind the same name | no |

The middle row is where Auspex is weak today and git is strong.
Auspex's own hashes (`Tree.Hash`, a value's, the job's) say that
something moved and cannot give the earlier thing back. `exams-seen/`
keeps `exam.json` and nothing else: not a hook, not the template, not
a fixture. So a try made a month ago can be recognised and cannot be
made again once a file has changed. A git tree id says the same and
is also the address of the content.

The third row is outside git and stays so. What can be done there is
to record what was met (the image's digest, the agent's version, the
start point of slice 1) and to say when it moved between two sides of
a comparison. A model that is withdrawn ends the shots, whatever is
kept.

### How far the others go (the lookups above; DVC's refs from memory)

- **Record only.** Inspect keeps origin, commit and `dirty` and never
  compares them. MLflow keeps the commit and the uncommitted diff.
  Braintrust keeps git fields when the organisation allows it. This is
  where Auspex is: `entry.json` has `repo.commit` and `repo.dirty`.
- **Keyed by commit.** asv, Bencher and CodSpeed file a result under
  the commit it measured and compare with the parent or the base
  branch. asv can go back and measure an old commit, because it builds
  from the commit and not from the working tree.
- **In git.** DVC keeps each experiment as a commit under a ref of its
  own, made without touching the branch, the working tree included
  when it is dirty. Harbor pins a task to a full commit or a digest.

### Proposed: three things, and one not yet

**1. A part is named by git where it is a whole file or tree.** A
fixture's `repo/` and `services/`, a hook, the template, a change's
files: each by the id git gives it at the commit. The parts cut out of
a JSON file (the prompts, the `image` block) keep a hash of Auspex's
own, since git only knows the file. The record of parts is unchanged
in shape; most of its hashes become addresses.

**2. Auspex keeps the snapshot itself, and stops refusing.** Before a
run, the files of the exam and its fixtures as they are on disk are
written as a commit under a ref of Auspex's own
(`refs/auspex/<exam>/<log id>`), with no change to the branch, the
index or the working tree. Then:

- every try can be made again, a look and an uncommitted one included,
  because what it met is held by a ref and not by whether someone
  committed;
- a rebase or a squash cannot lose it;
- the refusal of 2026-12-03 has nothing left to protect. Whether the
  mark stays ("made from files no branch held") is the user's;
- `exams-seen/` goes: git holds the definition, whole.

**3. `run --at <revision>` makes more tries of anything ever tried.**
The exam and its fixtures are laid out from that commit under
`.auspex/` (as `GitFiles` already does for a value's files) and run
from there. The checks stay today's, as for any regrade. This is the
core need, served directly.

**Not yet: a change as a commit.** With 1 to 3 built, the Thursday
loop needs nothing declared: edit the tool's description on a branch,
run, and compare the base at that commit with the base at `main`.
Adopting is a merge, and because a part is named by content the tries
made on the branch are the base's after it, squashed or not. That is
how asv, Bencher and CodSpeed work, and it is the loop the team
already has. It does not replace a declared change for alternatives
meant to stand side by side for good (`tern-docs`' three docs trees).
So: build 1 to 3 first, run the loop on commits for a while, and only
then decide how much of slice 5's `changes` is wanted.

### What it costs

- **The root must be a git repository.** It is in practice; the tests'
  temporary roots are not, so they are made one or keep Auspex's own
  hashes as the fallback.
- **Auspex writes into the user's repository:** objects and refs, never
  a branch. The refs are not pushed unless asked, so a snapshot of
  uncommitted work is on one machine until it is.
- **An ignored file a hook reads** has to be put in the snapshot by
  force, and `Tree.Litter` left out, or the snapshot is not what was
  met.
- **Large fixtures** are in the repository already if they are
  committed; a snapshot of uncommitted ones adds them to the object
  store.
- **A fixture cloned from elsewhere** (`source.git` and `rev`) is as
  retrievable as its remote.
- **A published root** has no repository behind it, so `publish` goes
  on carrying the definition.

## Harbor's grading (the user's question, 2026-12-04; mine, to confirm)

Whether to lean on Harbor's own grading. Harbor's docs and source at
0.28.0 (2026-12-03), read by an agent; Auspex pins 0.26.0.

### Where Auspex is

- A script check through Harbor already runs in Harbor's separate
  verifier, compiled into `tests/`, one `reward.json` key a check.
- **When such a check changes, its verdict is `outdated` and the try
  must be made again.** This is the one place "checks can be changed
  later" does not hold, and it is on the paid tries.
- Built-in checks, model checks and every bare nb try are graded on the
  host and never meet Harbor.

### Take: regrade

`harbor job regrade <job> -p <updated task>` (and `harbor trial
regrade`) runs an updated verifier over a recorded trial: "No agent
environment is started." Since 0.21.0; several steps since 0.23.0; not
marked experimental.

- **It needs** the trial's `result.json` and `artifacts/manifest.json`,
  a task with a separate verifier (Auspex compiles that), and "every
  artifact required by the updated verifier was collected by the source
  trial and still exists". Not the workspace, not the container.
- **Its limits:** the task's name and its ordered steps must be the
  same; a single step cannot be regraded alone; a failed step leaves no
  reward for the trial.
- **It writes** a new trial and never changes the source, which is how
  `grades/<standard>.json` already sits beside an earlier grade.
- **For Auspex:** `grade` compiles the task as it is now, regrades the
  try's job, and ingests the new rewards as a grade under the new
  standard. `outdated` remains only for a check that reads something
  the try never collected. Most of `HarborCompile.Outdated` goes.
- **So collect more when the try is made:** the trajectory always
  (`artifacts = ["/logs/agent/trajectory.json"]`), so a check written
  later can read it. What was not collected cannot be regraded, ever.

**To find out before building,** on `evidence-harbor` and podman, for
nothing: that regrade works on podman at the pin (the docs do not say
it was tried); that a fixture's services start again beside a regrade
(inferred from how a separate verifier is built, not stated); what it
costs in time, since the verifier's image is built again.

### Leave

- **The reward as a verdict.** A reward is "labeled numeric metrics".
  There is no pass, fail, error or needs-judge, and no role. "The check
  could not decide" against "the agent was wrong" has nowhere to live
  in it. Auspex goes on reading a number per check and making its own
  verdict.
- **RewardKit as the judge.** A real package: rubrics, samples with a
  median and an agreement, Jev, a judge over the trajectory. But it
  runs inside the verifier, so it needs a key and a network there; it
  does not hold a quote against a window; whether it keeps the whole
  prompt was not found; and bare nb tries would still need Auspex's
  judge, so there would be two.
- **Its numbers.** A mean per key. No interval, no test, and its hub
  does not compute a leaderboard's rows.

### Why no further

Harbor releases about every two weeks, and every release from 0.24 on
has a breaking note that touches grading (the separate verifier made
the default, `*-pass` needing 1.0, RewardKit failing where it scored 0,
`n_attempts` renamed). Each thing leaned on is one more to hold to at
every pin. Regrade earns that; the rest does not.

### Two things seen on the way

- **"Automatic collection from `/logs/artifacts/` will be removed
  soon"** (Harbor's docs). Auspex's diff is written to
  `/logs/artifacts/diff.patch` by a collect hook, and
  `Harbor/Compile.cs` declares no `[[artifacts]]` entry for it (it does
  for a service's evidence). If the diff rides on automatic collection,
  a later pin loses it and every script check with it. Not confirmed
  against a run; to check, and to file as an issue.
- **Harbor says which trials do not count** (`reward_valid`, by the
  kind of exception: an infrastructure failure is retried and in
  "neither the numerator nor the denominator"). That is Auspex's lost
  try. `Ingest` could read Harbor's classification where it now reads
  the exception itself.

## Slices

Each ends with the suites green and something to look at.

0. **The record of parts.** Written into each stage's manifest and the
   log entry; `Bank.Stale` compares part by part and names the part.
   Under axes as they are. Closes issue 22 and the five holes. A try
   with no record is matched by the earlier hashes while they match,
   and given a record when `run` or `grade` next sees it.
1. **Whether the setup held.** The starting point recorded through
   Harbor too; "started differently" in `grade`, `list` and
   comparisons.
   Then, if decision 8 goes that way, **the snapshot and
   `run --at`** ("Git", 1 to 3), before anything below.
   Beside it, and independent of everything else here: **regrade
   through Harbor** ("Harbor's grading"), after its spike.
2. **Looking.** The flag, the mark, the viewer's list. It is small,
   independent of the rest, and wanted now.
3. **Sections.** The world axis and stage `when` go; the six exams that
   have one are ported.
4. **The stop,** the same thing by measurement and on the author's
   word, `kept.json`, `--start-over`. Closes issue 21.
5. **Assistants and changes.** The base, a try's address, `compare`
   over assistants and sections, `build` against the base, the derived
   description, adopting. Axes are refused with what each part becomes.
6. **The viewer, the docs, the skills.** A minor version and the
   CHANGELOG, at the slice that changes a file.
7. **Later.** More tries of a change no longer declared, made from the
   commit its tries recorded. A sentence when a comparison's two sides
   were made far apart in time, since the model and the machine drift.

## Open, for the user

1. **Do free axes go?** Slices 3 and 5 depend on it. Slices 0, 1, 2 and
   4 do not.
2. **The words.** "Section" is "task" everywhere else, and that word is
   refused here with its earlier meaning; "job" is `bank.md`'s word and
   Harbor's for something else. "Change" is already a line of a
   prediction, and "treatment" and "candidate" are not words here.
3. **Is a change ever run without being asked for?** Proposed: no; a
   plain `run` fills the base.
4. **The base as it was.** After a change is adopted, how the earlier
   base's tries are named and reached: by date, or by a name the author
   gives when adopting.
5. **Tries already in a bank.** Proposed: no reader for the earlier
   form, and no loss either: the author maps each old key to a change,
   an assistant and a section once, recorded as a same-thing statement
   like any other. The alternative is `LogEntry.Earlier`: kept on disk,
   read by nothing.
6. **`--look`, and `--uncommitted` beside it.** A look is not counted;
   an uncommitted try is counted and marked (the user, 2026-12-03).
   With looking built, whether the second is still wanted.
7. **`--start-over`,** or issue 21's `--anyway`.
8. **Git.** Whether Auspex keeps its own snapshot under a ref and stops
   refusing uncommitted files, and whether the improvement loop is
   tried on commits before `changes` are built ("Git").
9. **Two configurations, and sections.** Decided (the user,
   2026-12-04): a comparison of two configurations is read section by
   section and then across them.
10. **Harbor's regrade.** Whether `grade` regrades a changed script
   check through Harbor in place of `outdated`, after the three things
   to find out ("Harbor's grading").
11. **The agent: a tag like any other, or the one thing kept
   structural?** As a tag, every change is written once per agent and
   named per agent. Kept structural, a change is written once and a
   comparison is still exactly two (a change on an agent against that
   agent without it). ("Opaque configurations with tags, gamed out".)
12. **What ships.** Decided (the user, 2026-12-04): live dies; a label
   for whoever wants one ("What becomes of live").
13. **Stages.** Decided (the user, 2026-12-05; "Stages: what the user
   decided"): the try stays whole; a stage is matched by all of it; a
   chained exam whose stage list changed is another thing; not chained,
   a stage added or removed is missing data, and a comparison counts
   every stage once and gives no share. Open inside it: how the
   viewer shows a partly lined-up comparison without more text
   (proposed: "Showing stages that do not line up"); whether a
   stage added later is filled by whole new tries or by that stage
   alone.

## Sources

Harnesses: inspect.aisi.org.uk/tasks.html, /eval-sets.html,
/eval-logs.html, /scoring-workflow.html;
github.com/UKGovernmentBEIS/inspect_ai (`_eval/evalset.py`,
`log/_log.py`);
ukgovernmentbeis.github.io/inspect_evals/guides/comparisons-across-time.html;
docs.harborframework.com (core-concepts, jobs/configs, jobs/regrade,
jobs/error-classification, news/harbor-registry);
github.com/harbor-framework/harbor (`models/job/lock.py`, `job.py`);
tbench.ai/news/leaderboard-integrity-update;
github.com/princeton-pli/hal-harness;
github.com/METR/task-standard, github.com/METR/vivaria
(docs/tutorials/create-task.md).

Platforms: docs.braintrust.dev/evaluate/run-evaluations,
/evaluate/compare-experiments,
/kb/re-running-scorers-without-re-running-tasks;
docs.langchain.com/langsmith/evaluation-concepts, /repetition,
/evaluate-existing-experiment, /manage-datasets;
promptfoo.dev/docs/configuration/guide, /docs/usage/command-line;
docs.coreweave.com/weave/guides/evaluation/compare_evals,
/guides/tracking/objects;
mlflow.org/docs/latest/genai/eval-monitor/comparing-evaluation-runs,
/genai/version-tracking/track-application-versions-with-mlflow.

Trackers: asv.readthedocs.io/en/latest/benchmarks.html, /commands.html;
bencher.dev/docs/explanation/thresholds,
/docs/how-to/track-benchmarks;
doc.dvc.org/command-reference/exp/show;
codspeed.io/changelog/2026-07-07-environment-change-detection-in-run-comparisons
(from a search result, the page not read);
docs.growthbook.io/kb/experiments/aa-tests.

Statistics and design: arxiv.org/abs/2411.00640 (Miller);
arxiv.org/abs/2407.01502 (Kapoor et al.); arxiv.org/abs/2602.07150
(Bjarnason, Silva and Monperrus); arxiv.org/abs/2510.11977 (HAL,
abstract only); anthropic.com/engineering/infrastructure-noise;
itl.nist.gov/div898/handbook/pri/section3/pri333.htm;
en.wikipedia.org/wiki/One-factor-at-a-time_method (for Czitrom 1999,
the paper itself not read);
microsoft.com/en-us/research/articles/a-b-interactions-a-call-to-relax.

Not read: Montgomery; Kohavi, Tang and Xu beyond its index. That a
control should be run alongside, not reused from weeks before, is an
inference from the drift findings; no source tested it.
