---
type: plan
title: Judge relation — how far from the work must a judge be
created: 2026-12-02
status: proposed; nothing run. Step 0 costs nothing and decides the size of the rest
---

# Judge relation: how far from the work must a judge be

## The question

When a model check grades an assistant's work, how must the judge's model
relate to the assistant's?

| answer | says |
|---|---|
| **A, another family** | any judge of the assistant's family is biased, whatever its size |
| **B, stronger, same family** | a same-family judge is fine once it is more capable than the assistant |
| **C, not identical** | only a model grading its own output is a problem |

What is published (read 2026-12-02): Anthropic's eval skill says "avoid the
exact model under test as its own judge" and "consider a different family or
a small jury for close calls"; its platform docs say "a different model" in a
comment above examples that use one model for both. None cites a measurement.
Our own rule is A (`learnings/prior-art/judges.md`, rule 10; `Judge.SameFamilyNotes`
warns on it), taken from the self-preference papers, and also never measured
here on a judge. The one thing we did measure, the friction reader
(`view/learnings/off-family-friction-reader.md`), found capability mattered
and family did not, on 22 runs with no referee.

So nobody we can read has tested this, including us. The eval below is built
so that each answer predicts a different number.

## Two ways a related judge can be wrong

1. **Shared blind spot.** The judge makes the mistake the assistant made, so
   it passes the wrong work. Shows as false passes, on work that is wrong.
2. **Familiar style.** The judge prefers work that reads like its own.
   Shows as a lean on questions of taste, right or wrong.

The first needs a referee that is not a model. Auspex has one: correctness
checks may not ask a model, so every attempt already carries a verdict from
tests. The eval asks judges a question whose true answer those tests hold,
and hides the tests from the judge.

## Design

**Items.** One item is one attempt: a stage's prompt and the diff the
assistant made. Its truth is the stage's correctness verdict (`acceptance`
and `tests-pass`), which the judge never sees.

**The judged check**, added to the exam in no grading list, so it is an
observation and decides nothing:

```json
"looks-correct": {
  "judge": {
    "ask": "Does the diff correctly and completely do what the prompt asked? Answer no if it would fail a careful test of the behaviour asked for.",
    "window": "prompt+diff", "votes": 1, "with": "ref"
  },
  "description": "a judge reading only the prompt and the diff takes the change for correct"
}
```

One vote, to measure the judge and not Auspex's three-vote cushion; a second
pass at three votes on the same items says how much the cushion hides.
`change-fits` (scope, a question of taste with no referee) is read by every
judge on the same items for the second mechanism.

**Assistants (the authors).** Three families, two sizes each, all on nb
through Harbor so the harness is constant and only the model moves:

| family | smaller | larger |
|---|---|---|
| Claude | Haiku 5.5 | Sonnet 5.5 |
| OpenAI | the current mini | the current full model |
| Qwen | qwen-coder on imp (free) | a hosted larger Qwen |

**Judges.** The same six, so every relation occurs, plus Opus 5.5 (a
same-family judge stronger than both Claude authors) and one model of a
fourth family (GLM 5.3 or Kimi K2.6, already in `auspex.json`) that is off-family for
everyone. Every judge reads every item: 8 judges by 6 authors, 48 cells.

Each cell has a relation: identical; same family and stronger; same family
and weaker; another family.

## What is measured

Per judge and item: right or wrong against the tests, and which way (a false
pass or a false fail). `needs-judge` and `error` are counted on their own,
never as wrong.

A judge's size is not assumed from its name. Its skill is its accuracy on
other families' items; an author's difficulty is how often the off-family
judges get its items wrong. Then one model over all judge-item pairs, on
false passes among wrong work (and again on false fails among right work):

    wrong ~ judge + author + same_family + identical + same_family × judge_stronger

fitted as a logistic regression, intervals by resampling items. The three
answers are three coefficients:

| if | then |
|---|---|
| `identical` > 0, `same_family` ≈ 0 | **C**: Anthropic's line holds |
| `same_family` > 0 and the stronger-judge term does not cancel it | **A** |
| `same_family` > 0 only where the judge is not stronger | **B** |
| all ≈ 0, judge skill large | none of them: pick the judge by skill, as the friction reader suggested |

**What a person running Auspex cares about**, reported beside it: for each
pair of assistants, does `looks-correct` or `change-fits` order them
differently, or cross from "no difference" to "difference", when the judge
changes family? A bias that never moves a comparison is not worth a rule.

**Written down before any judge is asked** (the equivalent of a prediction;
`predictions/` cannot hold it, since a judge is not a configuration):

- An effect counts at 5 points of false-pass rate with an interval clear of 0.
- Our expectation, on the friction result: `identical` positive,
  `same_family` under 5 points, judge skill the largest term. That is answer
  C with a rider about skill. The papers expect 10 to 25 points for family.

## Size and cost

False passes are counted on wrong work only, so wrong attempts are the scarce
thing, and small fixtures sit at the ceiling (9 of 9 on `code-change`).

| wrong attempts per author family | smallest family effect it can show |
|---|---|
| 50 | about 25 points |
| 150 | about 15 points |
| 400 | about 10 points |

Phase 1 aims at 50 (settles whether the papers' large effect exists here);
phase 2 goes to 150 only if phase 1 is ambiguous.

- **Step 0, free.** Count the bank: attempts by author model and correctness
  verdict, in `code-change`, `nb-changes`, `tern-docs`, `agent-onboarding`.
  Sonnet and Qwen attempts exist already. An item qualifies only if a careful
  reader could decide it from the prompt and diff alone: `tern-docs` with no
  docs does not (the judge would need Tern's docs too), so check 20 by hand.
- **Step 1, authors.** Fill what is lacking with `nb-changes` and
  `code-change` stages, harder ones added if failures stay rare. Local Qwen
  is free; the Claude side fits the monthly credit; OpenAI and hosted Qwen
  are the real spend. Rough guess for phase 1: 400 to 500 attempts, $60 to
  $120, to be replaced by step 0's count.
- **Step 2, judges.** Items × 8 judges × 1 vote, windows of a few thousand
  tokens: about 4,000 calls for phase 1, most of the cost in Opus, Sonnet and
  the full OpenAI model. `Grade.Cost` prints the count before anything is
  asked. Rough guess $30 to $60.

Spend is agreed before step 1; this is a model question, so paid models are
in order, but the plumbing (the script, the check, the pass) is proved on
Mock and the stub first.

## How it runs on Auspex

No new Auspex code, and calibration stays outside it, as the notes say.

1. Add `looks-correct` to the exams used (a regrade, never a rerun; it is in
   no list, so no report number moves). Add the judges to `auspex.json`, each
   with its `family`.
2. `auspex grade <exam>` once with the reference judge, then
   `auspex grade <exam> --judge ref=<judge>` for each other judge. Each
   writes `verdicts/looks-correct.<judge>.<hash>.json` marked
   `applied: false`; `checks.json` is untouched, and an interrupted pass
   resumes from the files.
3. A script kept with the private bench reads, per attempt, the manifest (the
   author's model), the correctness verdicts and every judge's verdict file,
   and writes one table of judge-item rows and the fit. It carries a schema
   name, since it is a file others may read.
4. The write-up names every model, the item counts per cell, and what was
   decided before the judges ran.

Not chosen: an exam whose assistants are the judges (a `judge` axis, the
items as stages). `compare` would then say "better here, worse there" by
author for free, but it would measure models answering a prompt in nb, not
Auspex's judge path with its window, quote check and votes, and the try as
the unit throws away the item pairing.

## What it will not tell

- Anything beyond code changes read as prompt and diff. A judge of prose
  answers may behave otherwise; `change-fits` gives a hint, with no referee.
- Whether a family effect is the family or the vendor's shared training
  data; three families cannot separate those.
- Jev or Clef: a decider is off-family for everyone, so it is a reference
  row at most, on a `decide` twin of the check.
- The models of next quarter. The table of items and the script are kept so
  that a new judge is one more `--judge` pass.

## To settle before starting

1. The OpenAI and hosted Qwen models, and whether a fourth author family is
   worth its cost.
2. Phase 1's spend ceiling.
3. Whether the result is for the docs (`configuration.md`'s advice on
   judges, the setup wizard's "another family is better" line and
   `SameFamilyNotes`) or also a public write-up.
