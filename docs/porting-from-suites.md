# Porting an exam to stages and configurations

An exam written as tasks and variants (`exams/<id>/tasks/`,
`exams/<id>/variants/`), a suite of proctor 0.3 or earlier
(`suites/<id>/suite.json`, its arms), or an exam of 0.4 to 0.6 that
declares `axes`, does not load any more. This is
what to change. The reference for every field is
[`configuration.md`](configuration.md); the worked examples are
`exams/readme-answers` (a model answering, no sandbox),
`exams/tern-docs` (a coding agent in a container) and
`exams/code-change` (one question in three repositories).

`auspex list <exam>` on an exam of the earlier shape says what it found
and what each part becomes.

## The words

| Then | Before that | Now |
|---|---|---|
| exam | suite | exam |
| task | task | stage |
| variant | arm | a configuration, whole and named |
| a variant's fields | an arm's fields | the configuration's own fields |
| a variant's bundle | an arm's bundle | the configuration's `files`, or a tree parameter it sets |
| attempt | sample, cell | a try is every stage once; an attempt is one stage of it |
| the bank | experiment, `runs/<id>/` | the bank, `bank/<exam>/tries/<try id>/` |
| the live variant | baseline | the exam's `baseline`: the one configuration every other is compared with |

## The files

| Then | Now |
|---|---|
| `tasks/<task>.json`, one per task | `stages: [...]` in `exam.json`, in the order they run |
| a task's `fixture` | `fixture` on the exam, once; or one Scenario for each Fixture (below) |
| a task's `description` | the stage's `about` |
| a task's `labels` | the exam's `labels`; a stage has none |
| `variants/<id>.json`, one per variant | an entry under `configurations` in `exam.json`, by name |
| a variant's `note` | the configuration's `note`: what it changes |
| `runner: nb`, `harness`, `provider`, `model` | a configuration with `provider` and `model`; nb runs bare unless it says `"route": "harbor"` |
| `agent: nb` | `"route": "harbor"` |
| `agent`, `agent_version`, `model` | the same, on the configuration |
| `bundle: {path}` or `{git, rev, paths}` | `files: {…}` (laid over the checkout), or `set: {NAME: {…}}` for a tree a service or the program reads |
| `attempts` | `tries`: how many tries every configuration should have |
| `hooks.variant`, `hooks.attempt` | `hooks.configuration`, `hooks.try` |
| `live.json`, `auspex live` | `"baseline": "<the one the others are compared with>"` on the exam |
| `--variant`, `--tasks` | `--configuration <name>`, `--label key=value`; a stage is never run alone |

In `program.nb`, `{{variant}}` is `{{configuration}}`, and `{{bundle}}`
is gone: files a configuration lays are under `{{work}}`, and a tree it sets
is `{{param.NAME}}`. In hooks and script checks:

| Then | Now |
|---|---|
| `PROCTOR_VARIANT` | `AUSPEX_CONFIGURATION`, the configuration's name |
| `PROCTOR_BUNDLE`, `PROCTOR_BUNDLE_MOUNT` | gone; `AUSPEX_PARAM_<NAME>` for a parameter |
| `PROCTOR_TASK`, `PROCTOR_TASK_JSON` | `AUSPEX_STAGE`, `AUSPEX_STAGE_JSON`: the stage's id and the stage |
| `PROCTOR_ATTEMPT` | `AUSPEX_TRY_NUMBER`: the try's number |
| any other `PROCTOR_<NAME>` | `AUSPEX_<NAME>` |

From a suite of 0.3 or earlier, also: `suites/` is `exams/`,
`suite.json` is `exam.json`, `PROCTOR_SUITE_DIR` is `AUSPEX_EXAM_DIR`,
`PROCTOR_ARM` is `AUSPEX_CONFIGURATION`, `PROCTOR_SAMPLE` is
`AUSPEX_TRY_NUMBER`, `PROCTOR_CELL` is `AUSPEX_ATTEMPT_DIR`, and
`PROCTOR_EXPERIMENT` is gone.

## Variants become configurations

A variant is a configuration: who does the work, the parameters it sets
and the files it lays, under the name it had.

- **They differed in one thing** (two versions of the docs, on one
  agent): write the one that ships whole, and the other
  `{"from": "<the first>", …}` with only what changes and a `note`
  saying what that is. Name the one that ships as the exam's `baseline`.
- **They were different agents and models:** a configuration each, whole.
  None is made `from` another. Name one as the `baseline` and the others
  are compared with it; `auspex compare <exam> <one> <other>` compares
  any two.
- **They were a hand-written grid** (two doc sets on two models): four
  configurations, each changed one `from` its own model's unchanged one.
  A label says which share a change (`"labels": {"docs": "rewritten"}`),
  and `--label docs=rewritten` selects them.
- **They differed by a hook** (a setup script branching on the variant's
  id): move the difference into the configuration, as files or as a
  parameter the hook reads (`AUSPEX_PARAM_<NAME>`), where Auspex can see
  and hash it.

## Axes become configurations

An exam of 0.4 to 0.6 declared `axes`, each with `values`, and named
configurations as one value on every axis. `auspex list <exam>` refuses
`axes`, `exclude` and `live` with what each becomes.

| Then | Now |
|---|---|
| a named configuration `{"docs": "restructure", "assistant": "sonnet"}` | the same name, with everything those two values said: `agent`, `model`, `set`, `files` |
| an axis's `live` value | the configuration that had it is written whole, and the others `"from"` it |
| a value's `note` and `why` | the configuration's |
| `axis: value` as a way to find it | `"labels": {"docs": "restructure"}` |
| `exclude` | gone: an exam runs what it names |
| `--value axis=value`, `--within` | `--configuration <name>`, `--label key=value`, `--scenario <id>` |
| `auspex compare <exam> docs=restructure` | `auspex compare <exam> restructure`, against the exam's `baseline`, or a second name |
| `AUSPEX_AXIS_<NAME>`, `{{axis.<name>}}` | a parameter the configuration sets (`AUSPEX_PARAM_<NAME>`, `{{param.NAME}}`), or its name (`AUSPEX_CONFIGURATION`) |
| a check's `"when": "docs = none"` | `"when": "configuration = no-docs"` |
| `combinations.json` | `built.json`: each configuration against the one it was made `from` |
| `answer/1`, `configurations/1` | `answer/3`, `configurations/3` |

**The tries already made are kept.** List on each configuration the key
it had (`"was": ["docs=restructure,assistant=sonnet"]`) and a try filed
under that key is read as its own. It is then matched by its record of
parts like any other, so it counts while the configuration resolves to
what it was. Two things can make it stale: a hook that read
`AUSPEX_AXIS_*` had to be edited (the hook is a part; `auspex keep`
says it is the same thing, with your reason), or a value laid `files`
(the `lays` part no longer names an axis; `keep` again).

## Tasks become stages

- **Every task named the same fixture:** each task is a stage. A stage
  starts from the workspace as the try began, as a task had a fresh
  checkout.
- **The tasks named different fixtures:** each Fixture is a Scenario
  (`"scenarios": {"ledger": {"fixture": "ledger", "stages": [...]}}`),
  which holds the Stages asked there. A Try is then one Scenario's
  Stages, and every Configuration is run in every Scenario. A Stage's `when` is refused with this same change spelled out.
- **A task that fails on purpose** (a scripted outage), or one with an
  answer sheet that is to run through Harbor, wants a Try of its own: a
  Scenario of that one Stage, as
  `exams/conformance` and `exams/gate-oracle` do. A stage that does not
  run loses its whole try, so it would take the stages beside it with it.
- **A hook that set up one task** has no place: a `try` hook runs once
  around the try. Make it part of that world's fixture, or a stage's own
  doing.

Then two questions:

- **Does a later stage need what an earlier one made?** Leave stages
  fresh unless the work is one job done in steps; then set
  `"chained": true`.
- **How many tries?** The unit is the try, and a difference between two
  configurations needs 4 tries a side to be confirmed (or 3 against 5). Set
  `tries` to 4 or more for anything you mean to compare.

## What else changed

- **Changing a stage makes every try of the exam stale**, where changing
  a task touched only that task. Changing a check or an expected value is
  still only a regrade.
- **A correctness check must reach every stage**, from the exam, the
  fixture or the stage's own block.
- **`run` makes what is named.** It no longer continues an interrupted
  run: a try that was lost is made again, whole.
- **The report is by configuration**, each one against the exam's
  `baseline`. `auspex compare` and `auspex coverage` answer the same as JSON.

## The tries already made

Attempts made under tasks and variants stay in `bank/<exam>/` and are
read by nothing: what was under test is named and hashed another way,
so they are no configuration's tries. `auspex list` says how many are
there, and the viewer lists them from the exam's page, so their
transcripts can still be opened. Make the tries again to have numbers.

## Check the port

```bash
auspex list <exam>     # validates, and names what is wrong and where
auspex build <exam>    # what each configuration changes against the one it was made from, with nothing run
```

Then prove the checks without a model, as the examples do in
`reference/shakedown.sh`, before a paid run.
