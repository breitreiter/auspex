---
type: plan
title: Friction to Checks — the second measure becomes the quality role, and the rules become suggested Checks
created: 2026-12-12
status: agreed in outline with the user, 2026-12-12. Step 1 built the same day and reviewed by the user on 2026-12-13; steps 2 and 3 built 2026-12-13 (session auspex-3c); step 4 built 2026-12-13, not yet deployed
---

# Friction to Checks

Friction goes: the rules, the reader, `friction.json`, the `surface`
block and flagged steps as a measure. What it was for stays, in two
parts. The second axis of a comparison becomes the `quality` role, which
exists and computes nothing today. The rules become a page of suggested
Checks an author copies and gives a role.

## Why (the evidence, 2026-12-12)

- **Each rule is already a Check-shaped question.** Seven of the eight
  labels can be asked with `tool_args` (`kind`, `pattern`, `result`),
  `result_matches` or `tool_errors`, negated where the preferred answer
  is "did not". `tern-docs`' author wrote `docs-fetched` and
  `docs-curled` by hand: the surface rule again. Only `fell-back` (a
  failed call, then a substitute within two steps) cannot be asked.
- **The sum told nothing the rest did not.** `tern-docs`: flagged steps
  confirmed worse for `no-docs` beside acceptance, tool calls, tokens
  and time, and its flags restate the Configuration (no docs, so the
  agent probed the API). The outside Exam (`../camunda`): 150 Attempts,
  83 with no flag, the rest `ran-help` (49), `inline-script` (45) and
  refusals (27); every finding in its `findings.md` came from reading
  transcripts. `agent-onboarding`: the largest label is
  `machine-refused` (63 points), which is the sandbox.
- **The sum has no direction.** It adds what the skill tells an agent to
  do (`ran-help`), the sandbox working and real detours into one "fewer
  is better" number, which is half of every comparison though two Exams
  declare a `surface`. With none declared the rules found 8 to 60% of
  what readers called friction (`project/view/friction-contract.md`).
- **The reader** gave 7 points over 14 Stages in the outside Exam and
  put the tool's fault on the agent. Since `friction/4` nothing counts
  its points. The agent writing the Analysis reads with more context.

## The principle (the user, 2026-12-12)

Correctness Checks say what the business needs of the work. A
Configuration that saturates them is done. Past that an author may
optimise: look for where a saturating Configuration struggled, and tune
for it. That is optimising, never proving correctness, and the two are
never blended into one score. So there are two measures of Checks, each
its own:

- **correctness Checks held**: the verdict, alone, as now.
- **quality Checks held**: the second measure, in the place flagged
  steps holds now. Tokens, tool calls and time stay beside it as they
  are.

An observation still has no preferred answer and counts toward neither.
A suggested Check starts as an observation; its author moves it to
`grading.quality` on deciding it is a struggle in that Exam. The
direction is the author's, Check by Check: `ran-help` may be a struggle
in one Exam and the intended path in another.

## Steps, in order

Each step builds and passes the tests on its own. Removal is its own
step, last, and takes everything: nothing of friction is left "for
now".

### 1. Quality is computed

- `Tries.cs`: per Try, the quality Checks held of those that apply
  (as `held` is for correctness; `not-applicable` counts toward
  nothing; a quality Check that is `error`, `needs-judge` or `outdated`
  is one fewer asked, never a Try taken out, since quality decides
  nothing).
- `Configurations.Compare`: the measure `quality_held`, Mann–Whitney in
  each Scenario and van Elteren across, with its assessment and
  `Floor` like any other. Each quality Check on its own is already in
  `ByCheck`.
- A Prediction's metric `quality_held`.
- The comparison's sentence when correctness is saturated: where both
  sides hold every correctness Check in every Try (the case `Floor`
  already words as "tries this much alike could not have shown to
  differ"), say so and lead with quality and the costs.
- A judged Check may be a quality Check (only correctness refuses one).
  Then the measure depends on a judge; the judge rows already say which.
- Schemas: `configurations/5`. `answer/4` is unreleased, so it changes
  in place.

**Decided (the user, 2026-12-12): both**, the summed measure as well
as each Check. A Prediction and the row at a glance need one number,
and unlike flagged steps every term in this sum has a direction its
author chose.

**Built, 2026-12-12.** As above, with these particulars: a Try's
numbers are `quality_held` and `quality_asked`; the measure is
`quality` on a cell and on the reading as one; it is a finding when
confirmed ("quality checks held") and counted among the confirmed
differences; the saturated sentence reads quality and leaves the costs
to the findings that follow it, which name only what was confirmed. An
Analysis's pins keep `quality_held` when a comparison has it
(`analysis/2` unchanged: a pin from before has no such key and nothing
is said to have moved). `summary.md` has a column. The viewer shows
it where a quality Check is asked: a column of the Exam's and a
Configuration's tables, a row of a comparison. `tern-docs` (one
quality Check, `current-endpoint`) is the only shipped Exam with any.

### 2. What the suggested Checks need of the vocabulary

- **A count on `tool_args`**: `max` (and `min`), over the calls that
  match, so "ran help more than twice" can be asked. Once and nine
  times differ more on this axis than on correctness.
- **`fell-back`**: decide between a small form on `tool_args`
  (`after: {pattern, result, within}`: a matching call within N steps
  after a call that matched the other) and dropping it. It was 57
  points, all in `tern-docs`. Recommended: build it only if writing the
  `tern-docs` Checks in step 3 wants it.
- **Shell words**, known loss: the rules read a command as actions with
  heredoc bodies dropped (`Friction/Shell.cs`); a `pattern` reads the
  whole string, so it can match text inside a script. Accept it, say it
  on the docs page, and do not carry `Shell.cs` over for it.

Any change to what `tool_args` accepts is additive, so no standard
moves for a Check already written.

**Built, 2026-12-13.** `min` and `max` on `tool_args`: with either, the
Check counts the calls that match everything named (the `result`
included) and passes with none when `max` allows it. A Check without
them is evaluated as before, reason strings included. The known loss on
shell words is said in `docs/configuration.md`. `fell-back` is not
built and waits on step 3, as recommended above. After the review of
step 1 (the user, 2026-12-13): where correctness cannot tell two
Configurations apart, the comparison's sentence also names the costs
that lean and are not confirmed; the sentence is for agents (`compare`,
`summary.md`) and is not on any page of the viewer.

### 3. The suggested Checks

A section of `docs/configuration.md` and of `skills/auspex-exam`, no
new mechanism and no new file format: Check specs to copy, each with
what to fill in (the surface's commands, its docs' paths, its internal
paths, a substitute's host) and one sentence on when it is a struggle
and when it is not.

- ran its help; searched its docs; read its internals or looked for
  where it is installed; used a substitute; ran a script inline or
  wrote to scratch; the machine refused; the agent's own tool refused.
- The patterns come from the rules as they are (`Friction.cs`'s
  regexes), so what was measured on 702 trajectories is not thrown
  away.
- The skill's lifecycle (already owed, `project/todo.md` chunk 6):
  saturate correctness; read Tries; name a struggle in the Analysis;
  code it as an observation; move it to `quality` when it is one.
- Port the two Exams that declare a `surface`: `tern-docs` and
  `agent-onboarding` get the Checks their surface stood for, as
  observations or quality by their README's intent. Built-ins regrade
  for nothing, through Harbor too, so no paid Try is made again; their
  standard moves, which `Standard.Moves` says ("added after the first
  grade").
- `tern-docs`' Prediction `restructure` names `flagged_steps`: rewrite
  that change to name the Check it meant (the agent went looking in the
  reference). Its `written` stays; say in the file that the line was
  restated on this date, since the outcome would otherwise read as
  made before the Tries.

**Built, 2026-12-13.** The section is "Suggested Checks: where an agent
struggled" in `docs/configuration.md`, and the skill's "A struggle no
Check asks about" starts from it. Each new Check was tried over the
Tries already made with `auspex check` before it was graded. Ported, all
as observations:

- `tern-docs`: `read-reference`, `docs-not-found`, `probed-sandbox`
  (beside `docs-fetched` and `docs-curled`, which its author had
  written). An inline-script Check was tried and left out: it answered
  yes in every Stage of both documented Configurations, which is the
  agent writing the code.
- `agent-onboarding`: `ran-help`, `searched-docs`, `read-internals`,
  `internals-from-shell`, `located-install`. Its agents search and read
  from the shell far more than with their own tools (a Check on the
  search tool answered no in all 48 Stages), which is why two of these
  name `shell`. The refusals were left out: they are the sandbox.
- `fell-back` was not wanted by either port and is dropped.
- `tern-docs`' Prediction `restructure`: the `flagged_steps` line is
  taken out, and its note says so. Restated as `read-reference`, more,
  it came out confirmed (p = 0.029) on a Check written after the Tries,
  which is not a Prediction's outcome; `read-reference` stands as a
  finding of the comparison.
- An observation added after the first grade is no longer worded as a
  fault ("it answers yes in N and no in M", `Standard.Moves`).

The `surface` blocks stay in both Exams until step 4 refuses them.

### 4. Friction is removed

- Code: `Friction/` whole (`Friction.cs`, `Reader.cs`, `Shell.cs`), the
  `friction` verb, `grade`'s rules pass, `Tries.ReadFriction` and the
  rollup, `flagged_steps` in `Measure` lists, `Answers`, `Stamp`,
  `PredictionOutcomes`, `Analysis` (a citation of a friction point),
  `Bank`/`Layout` names, `Publish` (the file is no longer carried).
- The viewer: flagged-steps columns and cells, the step marks from
  friction points, the friction section of a Stage's page. A Check's
  evidence already marks steps (`Checks.Evidence`); check that every
  suggested Check's does.
- Refused, since each has been public since 0.4 to 0.8, with what it
  becomes: the `surface` block in `exam.json` (the suggested Checks,
  with the page's address); a Prediction's `flagged_steps`
  (`quality_held`, or the Check by name); `auspex friction` and
  `--reader` (read the Tries and write Checks; the Analysis skill).
- On disk: `friction.json` and `friction-reading.*.json` in Attempts
  already made stay and are read by nothing. Nothing is deleted from a
  Bank.
- Tests: `FrictionTests`, `FrictionReaderTests` and the 702-trajectory
  fixtures go with the code; `project/view/friction-contract.md` moves
  to `project/archive/`.
- Words: `CLAUDE.md` (the friction bullet, the `friction/4` bullet of
  today, the table rows, "flagged steps are half of every comparison"),
  `docs/cli.md`, `docs/configuration.md`, `docs/remix/`, both skills,
  the site's copy where it says friction. Sweep with a search for
  `friction`, `flagged` and `surface`; what cannot be removed is in
  `project/archive/` or a CHANGELOG entry, and nowhere else.
- Version 0.9.0 and its CHANGELOG entry: what broke, and that nothing
  reads the old form.

**Built, 2026-12-13, the non-viewer half.** As listed, with these
particulars: `configurations/6` and `answer/5`; the two refusals in
files are tested (`ExamTests`, `PredictionsTests`), the verb's and the
flag's are not, as no refused verb is. The model's fields had to come
off the viewer's Configuration, Exam and comparison pages for it to
build, so those are done. A stamped Analysis that pinned
`flagged_steps` reads "not compared now" and is not refused.
`project/view/friction-contract.md` is in `project/archive/`. 

**Built, 2026-12-13, the viewer half.** The Stage page shows no Friction
section, no flagged-steps fact and no step marks, and reads no
`friction.json` (an older Bank's file is left where it is; a test holds
one and asserts the page shows nothing of it). "Open flagged steps"
and the friction styles are out of `page.js` and `one.css`; the lilac
tag is the integrity role's alone (`tag-integrity`). `View/CLAUDE.md`
says friction is gone and which design notes still speak of it; those
are in the words of their day and are not rewritten.
`project/view/surface.md` is `project/archive/friction-surface.md`.
Not yet deployed.

## What this supersedes

- Today's `friction/4` work (a reader's points are leads, uncommitted
  in the tree on 2026-12-12) is overtaken: commit it or drop it, but
  build nothing more on it. The part that stands is the path it agreed:
  a lead, the Analysis, an observation Check whose `why` links to the
  step.
- `project/todo.md` chunk 5's open item (the Try's row in `compare`
  carrying "the reader's leads") loses the leads; the Checks' answers
  by name stand.
- "Tuning Checks after the Tries are made" (trying one Check over Tries
  with nothing written) matters more now, since it is how a suggested
  Check is fitted to an Exam.

## Not in this plan

- A model that reads Tries for leads. If one comes back it is a skill
  step for the user's own agent, and nothing Auspex counts.
- Any score that joins correctness and quality.
