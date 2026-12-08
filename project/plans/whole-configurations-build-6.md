---
type: plan
title: Building whole configurations — slice 6, Configurations whole
created: 2026-12-07
status: built 2026-12-07 (see "Built"); the user confirmed five of the choices that day (see "Confirmed"), the rest under "Mine to confirm" are Claude's
---

# Building whole configurations: slice 6, Configurations whole, with labels

The model is [`whole-configurations.md`](whole-configurations.md) ("A
configuration", "A label", "Nothing is live", "A comparison is two
configurations"). Slices 0 to 4 are
[`whole-configurations-build.md`](whole-configurations-build.md), slice 5
[`whole-configurations-build-5.md`](whole-configurations-build-5.md). This
is how slice 6 is built. The user said to go ahead on 2026-12-07 without
going through it first, so every choice here that the model does not make
is listed at the end to be confirmed.

## What changes for an author

```json
"configurations": {
  "as-shipped":  { "agent": "claude-code", "agent_version": "2.1.301", "model": "claude-sonnet-5-5",
                   "set": { "DOCS": { "path": "docs/as-shipped" } },
                   "labels": { "docs": "as-shipped" },
                   "was": ["docs=as-shipped,assistant=sonnet"] },
  "restructure": { "from": "as-shipped", "set": { "DOCS": { "path": "docs/restructure" } },
                   "note": "Tern's docs restructured by task",
                   "labels": { "docs": "restructure" },
                   "was": ["docs=restructure,assistant=sonnet"] }
}
```

- **A Configuration is whole and named.** Who does the work (`agent`,
  `agent_version`, `model`, or for nb `provider`, `model`, `harness`; and
  `route`), what it sets (`set`), the files it lays (`files`), under one
  name.
- **`from`** is everything the other says, then this one's own on top: who
  field by field, `set` name by name, `files` laid in the order of the
  chain, `labels` key by key. `note`, `why` and `was` are never inherited.
  It is in no hash. A chain that comes back to itself is refused.
- **`note`** is required on a Configuration made `from` another (what it
  changes), and optional on one made from nothing.
- **`labels`** are stored, printed and filtered on. In no hash, in no
  hook's environment, in no template and in no Check.
- **`was`** lists the keys this Configuration had under Axes
  (`docs=as-shipped,assistant=sonnet`). A Try in the Bank filed under one
  of them is read as this Configuration's, and is then matched by its
  record of parts like any other. The author's word, in no hash.
- **Refused, each with what it becomes:** `axes` (and with it `live` and
  the earlier `configurations` of one Value an Axis), `exclude`, `live` on
  a Configuration ("a label, if you want one"), `{{axis.<name>}}` ("a
  parameter: `{{param.NAME}}`"), `--value` and `--within`. `AUSPEX_AXIS_*`
  is no longer set: a hook reads `AUSPEX_CONFIGURATION`, `AUSPEX_SCENARIO`
  and `AUSPEX_PARAM_*`.
- **A Check's `when`** names `configuration` or `scenario`
  (`configuration = cc-terse`, `scenario != widgets`, joined by `and`).
- **A Prediction** names its `configuration`; `against` defaults to what
  that was made `from`, and is required for one made from nothing.

## The commands

- `auspex compare <exam> <one> [<other>]`, the other defaulting to what
  the first was made `from`. `--scenario` holds it to one Scenario.
  `--label k=v` answers for each Configuration so labelled against its
  `from`, as a list of answers and no number across them.
- `--configuration <name>` and `--label k[=glob]` narrow `run`, `grade`,
  `friction`, `report` and `keep`, with `--scenario`.
- `auspex build <exam>` builds each Configuration's starting workspace in
  each Scenario and holds it against the one it was made `from`: the paths
  added, changed and removed. One made from nothing is built twice, to see
  that its setup gives the same workspace both times. The result is kept
  in `exams/<exam>/built.json` (`built/1`), in no hash;
  `combinations.json` and the combination check go.
- `auspex list <exam>` shows the Scenarios, then the Configurations with
  what each was made `from`, its labels, and what it says in words (who
  does the work, "sets DOCS", "lays files under docs/"); then each label
  key with its values and how many Configurations carry each, so a
  mistyped label shows. `auspex list <exam> --json` is the same as
  `list/1`.
- `retire` no longer refuses the Live one. It still refuses, short of
  `--anyway`, one that another Configuration not retired was made `from`,
  since that one is compared with it.

## The files

- `stats.json` is `configurations/2`: no `axes`, no `excluded`; a row has
  `from`, `labels` and `says`, and no `values`, `live`, `together` or
  `differs`; a comparison names `configuration` and `against`, and its
  cells are Scenarios.
- An answer is `answer/2`: `configuration`, `against`, per cell the
  `scenario` and its `stages`, `differs` (what the two definitions say
  differently: who, sets, lays), the measures, cautions. `coverage` is the
  list of Configurations by Scenario.
- A manifest and a Log Entry keep `configuration` (the name) and
  `scenario`; `values` (the Value on each Axis) goes. One written before
  is read by `was`.
- `met.json` is unchanged in form. The `lays` part no longer names an
  Axis in its lines, so it moves for a Try whose Configuration laid a
  Value's `files`; a tree parameter's line is as it was.

## Inside

`Exam/Axes.cs` goes; `Exam/Configuration.cs` holds the definition, the
chain resolved, the units (each Configuration in each Scenario) and who
does the work. The unit's one string stays, and is
`scenario=<id>,<name>` inside the code (`Scenarios.Unit`), so slice 5's
edges are untouched. A Scenario stops being an Axis: a Stage carries its
Scenario's id.

Gone with Axes: `Axes.HeldAt`, `Alone`, `IsLive`, `Make`, `Carry` (a
Configuration is never made from a key, so one with Tries and no
definition is "not declared now"), `RefuseChangedValues`' last traces,
`Combinations`, and the giving of a record to a Try made before records
(`Parts.AdoptOne`, `Exam.EarlierJobHash`): it needed the hashes Axes
made. The 60 such Tries in this machine's Bank (`agent-onboarding`,
`tern-docs`) were given their records on 2026-12-07, before this slice.

## Sub-slices

- **6a.** The form, the refusals, `was`, the units, parts, hooks and
  templates; every Exam and test Exam ported; both suites green.
- **6b.** `compare` of two, `answer/2`, the report's comparisons against
  `from`, Predictions.
- **6c.** `build` against `from`, `built.json`.
- **6d.** `--label`, `list` with labels and `--json`, `retire`.
- **6e.** The viewer reads it (names, `from`, labels; no new page), the
  docs, both skills, the changelog, 0.7.0. Then the gates and
  conformance.

## What would count against it

1. A paid Try of `tern-docs` or `agent-onboarding` comes out Stale by a
   part after a faithful port, other than `lays` where a Value laid files.
2. A place is found that needs to know which label a Configuration
   carries in order to compute something.
3. `build` against `from` cannot say anything useful where the two
   Configurations differ in who does the work and nothing else (the
   workspace is the same; that is the answer, and it should read so).

## Confirmed (the user, 2026-12-07)

- `was` as the mapping of Tries made before, on the Configuration, in
  place of a same-thing statement in `kept.json`.
- `--label` on `list` still filters Exams by their own labels; the
  Configurations' labels are shown, and filtered on by the other verbs.
- `"set": {"NAME": null}` takes back a parameter an earlier link of the
  chain set. `from` is inheritance read at every load and the partner
  of the default comparison, so without it a Configuration could not
  say "as that one, with this not set" and keep the comparison.
- Two Configurations that resolve to the same thing are refused, an
  A/A comparison under two names with them.
- A hook learns who does the work by reading `exam.json`, since its
  environment does not say.

## Mine to confirm

- `note` required only with `from`.
- No "stages not compared" in `answer/2`: every Configuration runs every
  Stage of a Scenario, so both sides always have the same ones. The cell
  names its Stages.
- `retire` refusing one that others were made `from`, short of
  `--anyway`.
- `built.json` as the record of what `build` measured.
- A Try made before records of parts that has none on disk is Stale and
  is not given one any more.
- The viewer loses its Axis pages now and gets nothing in their place
  until slice 7.

## Built (2026-12-07)

6a to 6e, in one pass; both suites green at 0.7.0.

- **As planned:** the form and the refusals, `from`, labels, `was`,
  `compare` of two and by label, `answer/2`, `configurations/2`, `build`
  against `from` with `built.json`, `list --json`, `retire` by `from`,
  the docs, both skills, every Exam ported.
- **Added while porting:** `"set": {"NAME": null}` takes back a
  parameter an earlier link of the chain set. `tern-docs`'s `no-docs`,
  made `from` `as-shipped`, needed it: without it the two resolved to
  the same thing. Refused on a Configuration made from nothing.
- **Two Configurations that resolve to the same thing are refused,**
  which also refuses an A/A comparison under two names. A test that
  wanted one gives the second an explicit `harness`.
- **A hook cannot learn who does the work** from its environment. The
  shared `exams/code-change/hooks/ensure-model.sh` reads the
  Configuration's model out of `exam.json`, along `from`. That edit
  moved `hook.configuration.setup` for every Exam that shares it, so
  `agent-onboarding`'s 48 paid Tries are Stale; the user said to leave
  them so (2026-12-07), and not to delete them yet.
- **Count against 1:** `tern-docs`'s 12 paid Tries are current after the
  port, read through `was`, 4 of each Configuration as before.
- **Count against 3:** a Configuration that differs from the one it was
  made from only in who does the work reads "the same starting
  workspace: only who does the work differs".
- **`readme-answers` lost its `openai` Value,** which no Configuration
  named: the guide says to change `provider` and `model` on `as-shipped`
  before the first run.
- **Test Exams:** `axes-answers` is five Configurations in two
  Scenarios, better in one and worse in the other; its second assistant
  and the "moved together" plant are gone with what they tested.
- **Not built:** `--scenario` on `list` and `publish`; a Prediction
  across Scenarios; an unknown field on a Configuration is ignored, not
  refused; nothing checks that two links of a chain lay the same path;
  the viewer has no list by label and no table by Scenario (slice 7).
