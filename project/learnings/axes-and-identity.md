---
type: learnings
title: What a try is matched by, and what axes are used for
created: 2026-12-04
---

# What a try is matched by, and what axes are used for

From one sitting on issues 21 and 22 (2026-12-04): the code read, a
scratch copy of `smoke` probed, three lookups of other tools. Pinned
here; the proposal that came out of it is
[`../plans/where-who-what.md`](../plans/where-who-what.md), parked with
decisions open (listed at its end). Nothing was built. The section on
stages was added the next day.

## Measured: which edits leave tries current

A scratch root, `smoke` run once on Mock, then one edit a copy and
`auspex list`. Auspex at `a69501b`.

| edit | tries |
|---|---|
| a hook script, `program.nb`, the fixture's `repo/` or `fixture.json` (the exam names the fixture) | stale, all of them, as meant |
| a value's file | that configuration's stale; `run` refuses the changed value |
| a stage's `about` | current, as meant: a label |
| **a fixture named by an axis value** (issue 22) | current |
| **a stage's `when` narrowed so a configuration loses a stage** | current, though its tries ran four stages and three apply |
| **`chained` set** | current |
| **an exam parameter declared with a default** | current |
| **`nb.mounts` set** | current |

By reading, not probed: a fixture's `services/` directory is in no
hash (`Fixture.ComputeHash` takes the source tree; the job's hash takes
the `image` block as JSON). In `tern-shop` that directory is Tern's
sandbox API and the docs server.

Why, in one line each:

- The job's hash is one for the exam, over every stage's id and prompt.
  It never reads `when`, so it cannot tell which stages a configuration
  met, and it stales everyone when a stage is added for one.
- It takes the fixture only when the exam names one.
- A configuration's key names every axis, so a new axis renames every
  try.
- One hash can say that something moved and never what.

Also seen: this machine's bank holds only `tern-docs`, 36 attempts in
the earlier shape. The check issue 22 asks for (has a fixture of
`code-change`, `nb-changes`, `agent-onboarding` or `exam-authoring`
changed since tries were made in it) has to be done where those banks
are. Each manifest's `fixture.hash` against today's is enough.

## Counted: what the axes in `exams/` are

| what it is | axes |
|---|---|
| where the work is done, with the stages that belong there | `repository`, `project`, `planted`, `workspace`, `script`, `ending` |
| who does it | `assistant`, `route` |
| one thing somebody changed | `docs`, `skill`, `extra` |

- No exam crosses two things somebody chose to change.
- All 21 stage `when`s say which place a stage belongs to. No check has
  a `when`.
- The named configurations are the first row times the second: 15 in
  `code-change` for 5 assistants, 12 in `agent-onboarding` for 4.

## How it is used (the user)

- Claude Code, Qwen Code and Codex side by side is every week's work.
- Fixture data is added when there is time.
- The aim is small: one tool call, a couple of markdown files.
- Sometimes a new feature is run once only to read the transcripts and
  talk about them. No comparison, no improvement.
- Already felt: too many configurations (hence `retire`), and
  configurations nobody can read from their names.
- Must survive anything: more tries later, and checks added and changed
  later.

## What other tools do

Docs and source read by agents on 2026-12-04; the sources are listed in
the plan. A quote went through a summarising fetch.

- **No one declares a grid across runs.** A named run of one setup, and
  "pick two, one is the baseline" (Braintrust, LangSmith, Weave,
  MLflow). promptfoo has a matrix inside one execution only.
- **Task, system, repetition are the fixed dimensions** (Inspect,
  Harbor). A one-off treatment is a task argument, an agent setting or
  a new task.
- **The baseline is usually the parent** (DVC, asv, Braintrust).
- **"The same thing" is by content or by the author's word, and each
  fails silently somewhere.** asv hashes the benchmark's own functions
  and misses a helper. Inspect's eval set reuses a log when a task was
  edited and its `version` was not bumped. Harbor refuses a resume
  whose task digest moved, and is the only one that refuses.
- **Tries added later and pooled are rare.** Inspect's eval set can add
  epochs. Harbor cannot: more samples is another job. No hosted
  platform documents it. The bank is unusual and worth keeping.
- **Grading later is common** (`inspect score`, `harbor job regrade`,
  Braintrust, LangSmith, MLflow).
- **Saying what differed between two setups is rare.** Weave lists both
  sides' versions with "Diff only" and warns when the dataset or the
  scorer differs.
- **The environment moves scores by itself.** Resource settings alone
  moved Terminal-Bench by six points (Anthropic). Ten runs resolve
  about two points on SWE-bench Verified (Bjarnason et al., 2026).
- **A full factorial needs every combination to be runnable.** NIST
  advises against it past four factors; product experiments run each
  change against a control and find interactions in 0.002% of pairs.
- **The apparatus has its own checks:** the same thing run twice must
  not differ (an A/A test). No one checks that a treatment did what was
  meant.

## What we take from it

1. **Axes do two jobs and only one is needed.** Identity (what a try
   met) is needed for more tries later. Composition (a configuration is
   its values put together) is not, rests on trusting setup scripts,
   and is where issue 21's difficulty comes from.
2. **The three kinds above are the model the exams already have.**
   Where, who, and one change at a time against the exam as it is.
3. **What a try met should be a record of named parts,** by content,
   for the configuration that met them. It closes issue 22 and the
   holes above, and lets Auspex say which part moved. This is wanted
   whatever becomes of axes.
4. **Git answers one of three kinds of "again".** Grading again needs
   only the recording. Making another try of the same thing needs the
   files back, which Auspex's hashes cannot give and a git tree can.
   Meeting the same world (image tags, packages fetched at build, the
   model behind a name) is outside git; it can only be recorded and
   said.
5. **Looking is not measuring.** A run made only to be read wants no
   commit, no stop and no number.
6. **Two measurements are free and untaken:** whether two tries of one
   thing started from the same workspace, and on which paths the two
   sides of a comparison started differently.

## Where the user was leaning when it was parked

- A comparison is exactly two configurations.
- Axes become tags: for searching and filtering configurations, and
  trusted no further than a tag. What two configurations differ in is
  then measured, never read off a tag.
- Live dies. Auspex cannot know what ships, so it does not say;
  comparison is against what a configuration was made from, and a
  label serves whoever wants the mark.
- On Harbor: its regrade is worth taking, since a changed script check
  through Harbor is the one place checks cannot be changed later (the
  verdict goes `outdated`). Its rewards, its judge package and its
  numbers are not. Harbor's docs say automatic collection from
  `/logs/artifacts/` is to be removed, which is where Auspex's diff is
  written; not yet checked against a run.

## Where we landed on stages (the user, 2026-12-05)

- **Stages did two things.** One long piece of work, looked at part way
  or given a follow-on: chained. And a bundle of loosely related tests
  of one thing, with nothing carried from one to the next: what an
  exam with several stages that is not chained is.
- **The try stays whole.** Once through every stage is the unit a
  person reads and compares by. A try for every independent stage was
  proposed and withdrawn: the uneven tries still have to be lined up,
  and the unit is lost. So was a per-stage state of the world (files
  and parameters on a stage): it is the "small configuration a step"
  that got the earlier bundle dropped.
- **A stage is matched by all of it:** whatever a stage declares that
  the agent meets. Today the prompt and the answer sheet; the rule is
  the whole stage, so what a stage gains later joins. Never by name.
- **Chained, a changed stage list is another thing.** The earlier tries
  no longer match, whole: a key of the wrong size, not one missing
  teeth.
- **Not chained, a stage added or removed is missing data.** An attempt
  is the same thing while its own stage is. A try with no attempt of a
  stage was *not asked* it, which counts neither for nor against
  (unlike `not_reached`, which counts against). An attempt of a stage
  the exam no longer has is *orphaned*: kept, read by nothing. Both are
  worked out when read; nothing is written into a try. A stage brought
  back word for word gets its old attempts back.
- **It is the mild kind of missing data.** Whether a try was asked a
  stage depends on when it was made, never on how the agent did. What
  it carries is time: the tries with the new stage are the later ones.
- **A comparison counts every stage once and gives no share.** With ten
  stages on one side and one on the other, "ahead on every stage" and
  "ahead on a tenth" both mislead. The numbers at the top are taken
  over the stages both sides have, and say which.
- **Shown with a mark, not a sentence.** The viewer is dense and has
  had its inline explanations taken out more than once. Proposed, not
  confirmed: a strip with a slot for each stage of the exam (filled,
  half, a faint dot for not asked), on the exam page only when
  something is uneven and on the compare page for both sides. The
  compare page already shows a one-sided stage ("–", "only in Bar"),
  since a stage's `when` makes the same shape today.
- **A raw reader can be misled.** A try's directory will hold attempts
  nothing counts and lack ones the exam asks, so an agent is pointed at
  `compare`, `coverage` and the report, and `results.jsonl` carries
  each stage's state.
- **Seen in the code:** `skipped` is an attempt's status already, set
  when a try was lost at an earlier stage or a chained try was stopped
  (`AttemptStatus.Skipped`). No exam is chained; four run several
  independent stages a try.
- **Open:** whether a stage added later is filled by whole new tries
  (simple, and pays for every stage to get one) or by that stage alone.

## Not known

- Whether the improvement loop can live on commits alone (a branch
  against `main`, adopting by merge), with nothing declared in
  `exam.json`. Thought likely; not tried.
- Whether two changes are ever wanted together.
- How much of the viewer rests on axes; `AxesPages.cs`, `ComparePage.cs`
  and `Measured.cs` were sized, not read.
- Whether a control should be run alongside every time. Inferred from
  the drift findings; no source tested it.
