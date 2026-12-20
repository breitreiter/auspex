---
type: plan
title: Correctness as a gate — what "meets the requirements" can and cannot measure
created: 2026-12-17
status: written up from a discussion with the user, 2026-12-17. The trial and the decision 2026-12-19; steps 3 to 6 and the tern-docs change built 2026-12-20 (below). Step 7 waits for a case
---

# Correctness as a gate

From a review of the published reports by another model (2026-12-17)
and the discussion after it. It is the same ground as `project/todo.md`,
"Pass rate has no headroom on frontier agents" (2026-11-09), come at
from the other side. `project/plans/staging-tries.md` is its sibling and
does not cover this.

## What was seen

`tern-docs`, the Configuration with no docs, as the published report
reads:

| | |
|---|---|
| Tries that passed | 0 of 4 |
| `acceptance` | 6 of 24 |
| `exit_ok` | 24 of 24 |
| `tests-pass` | 24 of 24 |
| correctness Checks held, median | 13.5 of 18 |
| `current-endpoint` | 23 of 24 |
| quality Checks held, median | 6 of 6 |

One Try wrote no code, failed `acceptance` and held everything else. An
agent that declines every Stage and exits cleanly holds two correctness
Checks of three and every quality Check. Two faults, one cause: **a
Check that doing nothing passes.**

- **The floor.** `exit_ok` and `tests-pass` are gates: any acceptable
  result meets them, and so does no result. Summed with `acceptance` as
  equals, they make 0 of 4 read as 13.5 of 18.
- **The vacuous pass.** `current-endpoint` asks that no retired endpoint
  is called. Code that was never written calls none.

The Exam's own shakedown showed this before any Try was paid for:
`reference/shakedown.sh --unsolved` says "nothing changed: acceptance
fails everywhere; the rest pass". Nothing said what that meant.

`agent-onboarding` has a related case: `validates`, `accepts-correct`
and `rejects-wrong` depend on each other, so one mistake costs three
Checks.

## The thought behind it

The usual play with an eval is to tune it until it fails. A benchmark
that every model passes has no headroom, ranks nothing, and is made
harder. Auspex splits the question in two, and the play fits only one
half:

- **Does it meet the requirements?** The requirements are the
  business's. Every Try meeting them is the goal, not a broken
  instrument. Making them harder to get headroom back measures something
  nobody needs. This is an acceptance gate, and it earns its place the
  day something regresses, or on a weaker model, or with the docs taken
  away.
- **Is it good, and what did it cost?** This is where two Configurations
  that both meet the requirements differ, and where headroom has to come
  from.

So meeting the requirements is a yes or no, and useful as a scale only
in one way: how often. Four things follow.

1. **Yes or no at the Stage; a count in the Try; a rate across Tries.**
   "Did four of the six tasks" is a scale made of answers that each mean
   something. A gate cannot inflate it, since a gate can only take a
   pass away.
2. **A gate that every Try passed says "no failure seen in N".** It does
   not say the agent never fails. With none in N, a failure rate up to
   about 3 in N is still likely enough to have given that (at the usual
   95%): four clean Tries allow an agent that fails half the time, and
   "fails less than one time in ten" takes about thirty. Reliability is
   then something a person buys with Tries.
3. **"Is good" is read among what met the requirements.** Where both
   sides pass everything that is clean. Where one side passes half the
   time, its quality is read on the half that passed, and a Try that did
   nothing is the far end of that.
4. **The order of reading is the order a PM asks in:** does it meet the
   requirements, and how reliably; among what does, is it good; what
   does it cost.

## What Auspex has

- A Try that held every correctness Check in every Stage has `Passed`,
  counted for each Configuration and beside each comparison ("counts,
  never a test").
- The first measure a comparison tests is correctness Checks held, a sum
  for each Try. It was made a sum so that few Tries could be told apart:
  "more stages make each try's number finer" (`skills/auspex-exam`).
- Where every counted Try on both sides passed, the comparison's
  sentence says correctness does not tell them apart and reads quality.
- Quality Checks held is its own measure and is never joined with
  correctness.
- What a reading could have confirmed is worked out from the values as
  they fell (`Measure.Floor`).

So the parts are there. What leads the page is the sum.

## What would change

### The measure that leads

Three forms, to be chosen by the trial below and not here.

- **Tries that passed leads; Checks held stays the tested measure.** The
  smallest change: an order on the page and in the sentences. The floor
  still sits in the tested measure, where it adds the same to both sides
  and misleads nobody who reads the count of passes first.
- **Stages passed, for each Try, becomes the tested measure.** Honest in
  its units. It costs fineness wherever a Scenario has one Stage, and
  most have: of this repository's Exams only `tern-docs`,
  `readme-answers`, `gate`, `smoke` and `playground` have a Scenario
  with more than two. In `agent-onboarding` (one Stage a Scenario) each
  Try would give 0 or 1, and eight against eight could confirm only a
  large gap.
- **Both tested.** A fifth test in a comparison that makes a fixed four,
  and one more way for something to come out.

A change to the tested measure is a change to `configurations/7` and
`answer/6`, to a Prediction's metric `held`, and to `CHANGELOG.md`.

### Gates, said to the author

No new role. Advice in `skills/auspex-exam`, and one case in the
shakedown the skill already asks for:

- Run the Checks on the Fixture untouched. A correctness Check that
  passes there is a gate. That is fine, and the author should know it is
  one: it can fail a Try and never credit one.
- A quality Check that passes there is asking for an absence. Ask for
  the thing wanted ("calls the current endpoint"), or leave it an
  observation.
- Checks that fall together (one mistake, three failures) are one
  requirement asked three times. Say so in `PLAN.md`, or ask it once.

**Candidate, not planned:** Auspex saying it from the Bank, for instance
a correctness Check that every counted Try of every Configuration held.

### What a clean gate says

The comparison's sentence for "every Try on both sides passed", and
whatever the Analysis says from it, say no failure was seen in that many
Tries and what that many could not have shown. The number is worked out
in `Report/`, once, like every other. How it is worded for a first-time
reader is settled against `project/view/style-guide.md` when it is
built.

`skills/auspex-analysis` gets the rule that a count of none is never
"never" and that more Tries may weaken a lean as well as settle it.
`exams/tern-docs/analysis.md` says checks held "cannot separate them
however many Tries are made", which is not so, and "More Tries would
settle it". Both are corrected, once it is checked that editing the
Analysis touches none of that Exam's 72 paid Tries.

### Quality where the sides pass unevenly

Not settled. The choices seen so far:

- leave the measure as it is and have the sentence say how many Tries on
  each side passed;
- do not test quality where the sides' passes differ by much, and say
  the count of passes is the finding;
- read quality only on Tries that passed, which compares a chosen part
  of one side with all of the other.

The first is recommended until a real case shows it is not enough.

## Trying it, before deciding

No Try is made and nothing is paid. For each Bank on this machine with
counted Tries on two sides (`tern-docs`, `agent-onboarding`, and
whichever others have them), every comparison the report makes is worked
out three ways: Checks held as now, Stages passed, and Tries passed.
Written down for each: the verdict each way, which comparisons change
their word, and which could no longer confirm anything. Done in a
scratch copy or by a test, never by changing what `report` writes.

That says what honest units cost in what can be told apart, on real
Tries, and which of the three forms above is affordable.

### The trial, 2026-12-19

Done in a scratch worktree: one switch on the value a comparison tests
for each Try (`Configurations.Compare`'s `Held`), and `auspex compare`,
which writes nothing, run against this machine's Bank. Two Banks have
counted Tries on two sides, `tern-docs` and `agent-onboarding`. Nine
comparisons: the five the report makes, and the four other pairs.

| comparison | Checks held | Stages passed | Tries passed | passed, by Scenario |
|---|---|---|---|---|
| `tern-docs` no-docs v as-shipped | worse, p 0.029 | worse, 0.029 | worse, 0.029 | 0/4 v 4/4 |
| `tern-docs` restructure v as-shipped | too few (all tied) | too few | too few | 4/4 v 4/4 |
| `tern-docs` restructure v no-docs | better, 0.029 | better, 0.029 | better, 0.029 | 4/4 v 0/4 |
| `agent-onboarding` qwen-revised v qwen | **unclear**, 28 higher, 41 lower | **too few** (all tied) | **too few** | 0/8 v 0/8, each |
| `agent-onboarding` sonnet v qwen | better, 5e-6 | better, 1e-5 | better, 1e-5 | 2/4, 4/4, 2/4 v 0/8 |
| `agent-onboarding` sonnet-revised v qwen | better, 2e-7 | better, 1e-6 | better, 1e-6 | 1/4, 4/4, 4/4 v 0/8 |
| `agent-onboarding` sonnet-revised v sonnet | unclear, 10 higher, 6 lower | unclear, same | unclear, same | 1/4 v 2/4, 4/4 v 4/4, 4/4 v 2/4 |
| `agent-onboarding` qwen-revised v sonnet | worse, 9e-6 | worse, 1e-5 | worse, 1e-5 | 0/8 v 2/4, 4/4, 2/4 |
| `agent-onboarding` sonnet-revised v qwen-revised | better, 1e-7 | better, 1e-6 | better, 1e-6 | 1/4, 4/4, 4/4 v 0/8 |

What it shows:

- **No verdict changes its direction.** Eight of nine give the same
  word all three ways. Every `tern-docs` comparison sits at an extreme
  (0 of 4 or 4 of 4), where the three forms cannot differ.
- **The one that changes is the floor at work.** qwen-revised against
  qwen: no Try on either side passed anything, so Stages and Tries
  passed are all tied and say too few. Checks held says unclear, from
  differences in the Checks that doing little still holds (qwen's
  median is 1 Check in every Scenario).
- **Stages passed and Tries passed are the same number** wherever a
  Scenario has one Stage, which is all of `agent-onboarding`. The
  middle form adds nothing there.
- **The fineness lost shows in the cells, not the verdicts.**
  sonnet-revised against qwen in `toolshed` is 32 of 32 pairings higher
  by Checks held and 8 higher with 24 tied by Tries passed (one Try of
  four passed). Read across Scenarios the verdict holds either way. In
  a close comparison with few Tries, the coarser form could fail to
  confirm what the sum confirms; no comparison on this machine is one.
- **What it cannot show:** a close comparison. The evidence is two
  Exams, each far apart or level, so it says the honest units cost no
  verdict here, not that they never would.

## Steps, in order

Built 2026-12-20: steps 3, 4, 5 and 6 as decided, and the change to
`tern-docs` (below). Step 7 waits for a case.

1. The trial. No change to any file the report writes.
2. Decide the measure that leads, with the user, from the trial.
3. The skill: gates, the untouched Fixture, Checks that fall together.
4. The sentence for a clean gate, and its number in `Report/`.
5. `skills/auspex-analysis`, and the two sentences of `tern-docs`'
   Analysis.
6. ~~If the tested measure changes~~: it does not (decided 2026-12-19).
   In its place, Tries that passed leads the page and the sentences.
7. Quality where the sides pass unevenly, when a case asks for it.

## Left out

- **A third outcome, "not applicable", for a Check.** It answers the
  vacuous pass by leaving Tries out of a measure by how they came out,
  which is the choosing the third option above is faulted for. Asking
  for the thing wanted answers it without.
- **Making an Exam harder until it fails.** The author's call for their
  own requirements; never Auspex's advice for getting headroom.
- **An effect size as a probability** (the review's 97% from four Tries
  a side). It reads as surer than it is, and "higher in 15 of 16
  pairings" already says it.
- **Naming the statistical method on the page.** Worth doing and not
  this plan: one page of the docs for how a comparison is tested (it is
  fixed in size), linked from a word, with no paragraph of warnings on a
  results page.

## Decided with the user, 2026-12-19

- **The measure that leads: Tries that passed.** It leads on the page and
  in the sentences; Checks held stays the tested measure. The trial
  shows the sum changes no verdict on this machine's Tries, so the
  schema, the Prediction metric and `CHANGELOG.md` are not touched, and
  step 6 falls away.
- **"gate" is a plain word**, lowercase, said where the skill uses it
  and never a term of art, so that it does not meet `exams/gate` or the
  gate of `project/dev/harbor.md`.
- **`tern-docs` is changed**: `current-endpoint` asked for the thing
  wanted, and the roles of `exit_ok` and `tests-pass` looked at again.
  What exactly, and what it does to the 72 paid Tries, is agreed before
  it is done.

## The change to `tern-docs`, 2026-12-20

Agreed with the user: `current-endpoint` asks that an added line name
`/v2/` and none name `/v1/` (it stays a quality Check), and `exit_ok`
and `tests-pass` stay correctness Checks, said in the README to be
gates. Every Stage diff in the Bank that changed anything names `/v2/`
unless it names `/v1/`, so the new form fails only the empty ones. The
12 current Tries (72 Stages) were graded again by Harbor's verifier
from their kept jobs, about 50 minutes, no agent and no model; 54
Stages pass, as before. `no-docs` against `as-shipped` is now worse on
quality Checks held, confirmed, where it read 6 of 6 and too alike.
The `restructure` Prediction says its standard changed after it was
pinned. The Analysis is corrected and stamped again.
