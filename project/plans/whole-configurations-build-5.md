---
type: plan
title: Building whole configurations — slice 5, Scenarios
created: 2026-12-06
status: built 2026-12-07, sub-slices 5a to 5e (what was built and what was not is at the end). The user chose the depth (a real address) and how Tries already banked are carried (mapped automatically) that day; everything else here is mine to confirm.
---

# Building whole configurations: slice 5, Scenarios

The model is [`whole-configurations.md`](whole-configurations.md), "A
scenario" and "A matrix of two". Slices 0 to 4 are
[`whole-configurations-build.md`](whole-configurations-build.md), whose
rules for every slice hold here. This is how slice 5 is built: the Axis
whose Values each name a Fixture goes, a Stage's `when` goes, an Exam's
Stages are grouped into Scenarios, and a Try's address becomes a
Configuration, a Scenario and a number.

## What the user decided (2026-12-06)

- **A real address.** In every file and every answer a Try names its
  Configuration and its Scenario apart. The other choice, `scenarios`
  as a way of writing an Axis that stays in the key, was turned down.
- **Tries already banked are mapped automatically.** An old key such as
  `repository=fetchcli,assistant=qwen` is read as Configuration
  `assistant=qwen` in Scenario `fetchcli` when the ported Exam has a
  Scenario of the old Value's name. Nothing is written by the author.
  What does not line up by name is read as nothing declared now, and
  said so, as a Configuration no longer declared is today.

## What changes for an author

```json
"scenarios": {
  "fetchcli": { "fixture": "fetchcli", "about": "…", "stages": [ { "id": "add-retry-flag", "…": "…" } ] },
  "ledger":   { "fixture": "ledger",   "stages": [ "…" ] }
}
```

- **An Exam has `fixture` and `stages` at the top, or `scenarios`,
  never both.** With them at the top it has one Scenario, which has no
  name and appears in no file: seven of thirteen Exams never meet the
  word.
- **A Scenario is an id, an optional `fixture` and its `stages`,** with
  an optional `about`. Two Scenarios may name the same Fixture
  (`conformance`, `gate-oracle`). A Stage id is unique in the Exam, as
  now.
- **An Axis Value that names a `fixture` is refused,** and so is a
  Stage's `when`, each with what it becomes. Both existed on `master`
  after the merge, so both get a refusal written for someone who has
  one.
- **Every Configuration runs in every Scenario.** A named Configuration
  names a Value on every Axis, as now, and no Scenario. `tries` is how
  many are wanted of each in each Scenario. A pair that cannot run (a
  vendor's agent beside a Stage with an answer sheet) is refused at
  load, as it is today for one key.
- **`run`, `grade`, `friction`, `build`, `list` and `publish` take
  `--scenario <id>`** to narrow. `--configuration` and `--value` select
  Configurations, in every Scenario.
- **A Check's `when` may say `scenario = <id>`** (and `!=`), beside
  Axes. `scenario` is therefore no name for an Axis.
- **A hook, a script Check and the program template get the Scenario:**
  `AUSPEX_SCENARIO` and `{{scenario}}`, empty in an Exam with one.
  `AUSPEX_AXIS_<WORLD>` and `{{axis.<world>}}` go with the Axis.

## The address

| where | before | after |
|---|---|---|
| a manifest | `configuration.id`: the key, the world Axis in it | `configuration.id`: the key of the Axes left; `scenario`: the id (absent with one) |
| `values` in a manifest, a log entry's configuration | every Axis | the Axes left |
| a log entry's `configurations[]` and `attempts[]` | `configuration` | `configuration` and `scenario` |
| `try_number` | among the key's Tries | among the Tries of the Configuration in the Scenario: the same count as before, so no number moves |
| `results.jsonl`, `stats.json` rows, a comparison's cells | `configuration`; the world in `holding` | `configuration`, `scenario`; `holding` is Axes only |
| `kept.json` entry | `configuration` | `configuration`, and `scenario` when it is about one |
| a Try's directory | `bank/<exam>/tries/<try id>/` | the same: it never held the key |
| a compiled task | `harbor/tasks/<key>/<exam>/` | `harbor/tasks/<key>@<scenario>/<exam>/` |

`manifest`, `entry.json`, `results.jsonl` and `kept/1` gain a field and
lose nothing, so their names stay; `configurations/1` and `answer/1`
gain `scenario` on a row and a cell. A reader that ignores the new
field reads two Scenarios' rows as one Configuration's, so the minor
version goes up (0.6.0) and the CHANGELOG says so. `answer/2` is slice
6's, where a comparison becomes two Configurations.

## How it is built inside, and why

Everything that makes, matches, counts and compares Tries is keyed
today by one string, `Assistant.Id`, the key. About 240 places in 33
files group by it. Slice 6 takes Axes out and rewrites what that string
is made from.

So in slice 5 **the unit stays one string, and inside the code the
Scenario is carried as a reserved Axis.** `Exam.Load` reads `scenarios`
and hands the rest of the code what it already understands: an Axis
named `scenario`, first, whose Values are the Scenarios (each naming
its Fixture), and each Stage applying where `scenario = <its own>`. A
unit's `Id` is then the key it has today, `scenario=fetchcli,assistant=qwen`,
and it is written to no file a person or a program reads: the edges
below split it into a Configuration (`assistant=qwen`) and a Scenario
(`fetchcli`), and join them again on reading. An Exam with one Scenario
has no such Axis and is untouched. (Written first as `<key>@<scenario>`
with the Configurations kept apart from the units; that left every
place that walks `Axes.Configurations` and looks a unit up by `c.Key`
to be found by hand, some of them failing quietly.)

- **Why not a second field everywhere.** A place left grouping by
  Configuration alone would add two Scenarios' Tries together and say
  nothing. With the unit kept whole, a place not yet converted shows a
  clumsy name and counts right.
- **What a Scenario is held to, so that it is no Axis to an author:**
  `scenario` is refused as an Axis's name; a named Configuration, an
  `exclude` entry, `--value` and `compare` may not name it;
  `AUSPEX_AXIS_SCENARIO` and `{{axis.scenario}}` do not exist; it is
  in no list of Axes that is printed, reported or shown; nothing is
  compared along it. `Axes.ScenarioAxis` is the one name, and
  `Exam.Split` and `Exam.Unit` the two functions, that know.
- **Slice 6 takes Axes out,** this reserved one with them. What stays
  from slice 5 is the files, which already say Configuration and
  Scenario apart.

**The edges, each converted and tested:**

1. **Load** (`Exam/Exam.cs`, a new `Exam/Scenarios.cs`): `scenarios`
   into `Exam.Scenarios` and each Stage's Scenario and Fixture; the
   refusals; `StagesOf(unit)`; `Assistants` as the product; the
   always-full refusal.
2. **Write** (`Run/Runner.cs`, `Exam/Parts.cs`): manifests, the log
   entry, `met.json` unchanged in form; the environment and template.
3. **Read** (`Run/Bank.cs`, `Runner.LoadEntry`): an entry's
   `configuration` and `scenario` into the unit; an entry from before,
   by the mapping below.
4. **Say** (`Verbs.cs`, `Run/Stop.cs`, `Run/Uncommitted.cs`,
   `Run/OtherRunner.cs`, `Run/Starts.cs`, `Exam/Kept.cs`): "Try 2 of
   terse in fetchcli"; `list` grouped by Scenario.
5. **Select** (`Verbs.ForRun`, `Bank.Select`, `Program.cs`):
   `--scenario`; a name is every unit of its Configuration.
6. **Report** (`Report/*.cs`): `scenario` on rows and cells; a
   comparison's cells are the settings of the other Axes in each
   Scenario, read as one across them as now; a Prediction's outcome
   for each Scenario and across.
7. **Harbor** (`Harbor/Compile.cs`, `Run/Runner.cs`, `Run/Build.cs`):
   the task's directory; `env.sh`.
8. **The viewer** (`View/`): the names it shows. No new page in this
   slice; the table by Scenario is slice 7's.

## Tries made before

`Runner.LoadEntry` gives every reader the unit. For an entry with no
`scenario` on its attempts, in an Exam that now has Scenarios: a key
with exactly one term whose Axis is not declared today and whose Value
is a Scenario's id is that Scenario, and the other terms are the
Configuration. The same reading is given to `kept.json` entries and to
`combinations.json`. Anything else is left as it is, which no
Configuration declared now answers to.

- **The record of parts does not move by this.** A world Value gave a
  Try only its Fixture, which is `fixture.*` in the record, and those
  parts are the same.
- **A hook or a script that read `AUSPEX_AXIS_<WORLD>` is edited** to
  read `AUSPEX_SCENARIO`, so its part moves and its Tries stop `run`:
  the author keeps them (`auspex keep --part hook.… --reason`), which
  is what `keep` is for. Listed per Exam when ported.
- **A file under an Exam that a compiled script Check could read**
  (a shakedown that reads `when` from `exam.json`) outdates the script
  Checks of that Exam's Tries through Harbor when it is edited. For an
  Exam with paid Tries (`agent-onboarding`) this is put to the user
  before the file is touched.

## Sub-slices

Each ends with both suites green and a commit.

- **5a. Load.** `scenarios`, the refusals, the unit, `StagesOf`; the
  test Exams and `exams/` ported in the same change, since the old
  form is refused. Edges 1 and 7's directory.
- **5b. Write and read.** Edges 2 and 3, with the mapping of Tries
  made before, tested on a bank written by the code before 5a.
- **5c. Say and select.** Edges 4 and 5.
- **5d. Report.** Edge 6, and the viewer's names (edge 8).
- **5e. Docs.** `docs/configuration.md`, `docs/cli.md`,
  `docs/porting-from-suites.md`, both skills, `CLAUDE.md`, the
  CHANGELOG and the version.

The gates (`GateTests`, `OracleGateTests`, `ConformanceTests`) are run
after 5b and at the end: `gate-oracle` and `conformance` are two of the
six.

## What would count against it

1. A Try made before, of an Exam ported faithfully, comes out Stale by
   a part other than a hook or runner that had to be edited.
2. A place is found where the unit's `Id` reaches a file or an answer
   and cannot be split without a change of form not listed above.
3. `build`'s "a Value alone" has no sensible meaning across Scenarios
   (it holds every other Axis; with Scenarios it would build in each).
   If so it builds in the first Scenario, says which, and the question
   goes to slice 6, where `build` is against `from`.

## Mine to confirm

- One Scenario has no name anywhere, not even `default`.
- `tries` is one number for the Exam, not one a Scenario.
- Inside, the Scenario is a reserved Axis until slice 6; the compiled
  task's directory is `harbor/tasks/<key>@<scenario>/<exam>/`.
- No `answer/2` yet.
- `--configuration <name>` selects the Configuration in every
  Scenario, and `--scenario` narrows it.

## Built (2026-12-07)

5a to 5e, each a commit, both suites green at each; the gate and the
oracle gate after 5b.

- **As planned:** `scenarios`, the two refusals, the address in every
  file and answer, the mapping of Tries made before, `--scenario` on
  `run`, `grade`, `friction`, `report`, `keep` and `compare`, the docs,
  0.6.0.
- **Differently:** inside, a Scenario is a reserved Axis and not
  `<key>@<scenario>` (above). Reports and answers are split as they are
  serialized (`Scenarios.Json`), since the viewer reads the records in
  memory by the one key.
- **Found on the way:** a Configuration's hash covers the Axis's name,
  so a Try from before records would not have been given one after the
  port; `Axes.Carried` reads the hash under the earlier name.
  `agent-onboarding`'s 48 such Tries are current after the port, 4 in
  each Configuration in each Scenario, as before.
- **A Prediction names its Scenario** and is about one; a Prediction
  across Scenarios is not built.
- **A Stage for some Configurations only is gone** with `when`; only
  the `axes-harbor` control had one.
- **Not built:** `--scenario` on `list`, `build` and `publish`;
  `build` on an Exam with Scenarios was not run (count against 3 is
  open); the viewer names a Configuration with its Scenario and has no
  table by Scenario.
- **Waiting for the user:** `exams/agent-onboarding/reference/shakedown.sh`
  still reads a Stage's `when` and does not work; editing it outdates
  the script Checks of that Exam's Tries through Harbor.
