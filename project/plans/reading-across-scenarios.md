---
type: plan
title: Reading across Scenarios — one reading per measure, Checks that explain and are not tested, pages that show it
created: 2026-12-13
status: proposed by Claude from a survey asked for by the user, 2026-12-13. The layout was agreed on the canvas and every choice of "To settle" was settled by the user that day. Nothing built: it waits for friction's step 4 to be committed as 0.9.0, and is 0.10.0
---

# Reading across Scenarios

Since Scenarios, an Exam's Tries are a matrix: each Configuration in
each Scenario. Two questions were asked of it (the user, 2026-12-13):
are effects measured honestly, and are they said so that a reader who
is no statistician can act on them, on the Exam's page and above all on
a comparison's.

The answer of the survey: the tests are sound, the rules around them
are not yet honest across a matrix, and the viewer shows none of the
one reading that has power. This plan changes the rules first and the
pages after, since a page can only say what the model holds.

It takes up choice 5 of `whole-configurations-build-7.md` ("When is it
better here, worse there?") and the proposal there, "A comparison
summarized by its pairings", which is absorbed here and was never
built.

## What was found (the survey, 2026-12-13)

From `Report/Tries.cs`, `Report/Configurations.cs`, `Report/Answers.cs`,
the viewer's pages and that day's report of `agent-onboarding` (three
Scenarios, four Configurations, 4 Tries a cell).

Sound, and kept: the unit is the Try; the p is exact over ties;
van Elteren ranks a Try only against Tries of its own Scenario, so
Scenarios may differ in Stages and Checks; "no difference seen" is
never "the same"; `Floor` says when nothing could have been confirmed.

Not honest yet:

1. **"Better here, worse there" makes a verdict of noise.**
   `qwen-revised` against `qwen` has that verdict from one Try in each
   Scenario (pairings 0/4/12, 0/4/12, 4/0/12; each p = 1). With three
   Scenarios and no real difference, mixed directions are the usual
   outcome.
2. **The same rule discards findings.** Checks held "disagreed", so
   nothing was read as one, and tool calls and tokens, worse in all
   three Scenarios, have no reading across them. Only Checks held is
   asked whether its Scenarios disagree; every other measure is pooled
   whatever its Scenarios say.
3. **A cell of 4 against 4 confirms only at complete separation.** 16
   of 16 pairings is p = 0.029; 15 of 16 is 0.057. The reading across
   Scenarios is the only one with power.
4. **"Confirmed in toolshed, not confirmed in bikekitchen" reads as a
   difference between Scenarios.** Nothing tests one. In bikekitchen
   the pairings were 8/0/8, which could not have been confirmed
   however they fell.
5. **A Check has no reading across Scenarios.** 3/4 against 1/4 in
   every Scenario is confirmed in none.
6. **The tests multiply with the matrix.** One comparison holds 54
   measures at p < 0.05, the report 162, uncorrected. The count is
   shown ("22 of 54"); the caution is in `compare`'s JSON alone.
7. **A lean is often nothing.** Half of all pairings is reached by 4
   against 4 untied Tries that do not differ about 34% of the time
   (24 of the 70 deals; Claude's arithmetic, not a number Auspex
   computes). On tool calls, tokens and time that is about one false
   lean a row.
8. **Smaller.** Every Configuration is compared with the same baseline
   Tries, so one unlucky draw moves every row. A Prediction names one
   Scenario, so it is read only where power is least. Adding Tries
   until a result is confirmed is unguarded. `Sentence` hands `Said`
   0 and 0 for a pooled measure's counts, so a pooled measure that
   cannot be confirmed says "this many tries" where the Tries were
   alike.

How it is said:

- **No page shows a reading across Scenarios.** Nothing in `View/`
  reads `ReadAsOne`, the verdict or the sentence. "sonnet better,
  p < 0.001 over three Scenarios" is in `summary.md` and the CLI only.
- **The Exam's page shows one Scenario at a time**, each word that
  cell's own.
- **A comparison's page is a block for each Scenario under a count.**
  A reader asking whether a change worked adds up 18 words.
- **The typical Try is a median of a coarse count**, and often ties
  while the word leans. "Passed 3 of 4" is computed (`Passed`) and
  shown only as a total on a Configuration's page.

## The rules

### 1. Every whole-Try measure is read across the Scenarios, always

`Configurations.Compare` runs van Elteren over the Scenarios compared
for each measure of the whole Try, whichever way each Scenario points.
The verdict is the word across Scenarios for correctness Checks held.

Beside each reading, two descriptions and no more:

- **The tally of pairings**, added over the Scenarios compared: higher,
  lower, tied. Each pairing weighs alike. Van Elteren weighs a Scenario
  by 1/(n+m+1); the two differ only where Scenarios have unequal
  Tries, and the tally describes while the p confirms.
- **How the Scenarios point**: how many each way.

A comparison **reverses** (`reverses`, in place of
`better_here_worse_there`) only when a Scenario is confirmed better and
another confirmed worse. Any other split is in the tally.

Answers findings 1, 2 and, for an Exam with several Scenarios, 3.

**Its cost, said plainly:** real opposite effects cancel in a pooled
test, and at 4 against 4 a reversal is confirmed only by complete
separation both ways. A real reversal will usually read "unclear" with
a split tally. Nothing here tests whether Scenarios differ.

### 2. Among several Scenarios, one Scenario's word describes

In a comparison of more than one Scenario, a cell says which side was
ahead and in how many pairings: no `confirmed`, no assessment, no
outcome colour. "In X, not confirmed in Y" goes from `findings` and
from the sentence.

A comparison held to one Scenario (`compare --scenario`, a Prediction
that names one, an Exam with one) is that Scenario's test, as now.

Answers finding 4, and most of 6 and 7 where there are several
Scenarios.

### 3. A Check explains; it is not tested

First proposed as a Holm correction over every measure and Check, and
withdrawn the same day (the user): the loop is run, review, encode as
Checks, and a correction charges every Check for each new one. Encoding
what was learned would make results go away, and deleting a Check
would confirm another.

- **The tests of a comparison are a fixed four:** correctness Checks
  held, quality Checks held, tool calls, tokens (three where no quality
  Check is asked). Time is not compared (the user, 2026-12-13, "To
  settle" 4), and flagged steps goes with step 4 of
  `friction-to-checks.md`. An author cannot grow that family. The two
  sums are one test each however many Checks feed them.
- **A Check is counts.** On each side, in each Scenario where both are
  asked it and summed over them (12/12 against 3/12), with which way
  it points, sorted by the gap. It says where a sum's difference sits.
  No p-word, no `confirmed`. On the page the two counts have a word
  between them, "more often", "less often" or "as often", which says
  only which count is larger and has no outcome colour. This also
  answers finding 5 without a test.
- **A claim about one Check is a Prediction**, tested alone, as now.

So a Check added after the Tries costs nothing and takes nothing from
another. `confirmed_differences` counts the four; `findings` holds only
whole-Try measures.

### 4. Grading again under a new standard stays free, and is labelled

The report always reads every Try under the Checks as they are now.
That is kept whole. Why it is mostly sound: the test deals the Tries
again between the two sides, so it holds exactly when the choice to
write a Check came from what happened in the Tries and not from which
side it happened on. "An agent invented an endpoint, so that is a
Check", asked of every Try of both sides, is that case.

It goes wrong two ways, and neither asks an author to write every
Check first:

- **A Check chosen because it told the two sides apart.** The p on the
  Tries it was chosen from flatters. A Prediction's outcome is labelled
  post hoc when the Check it names was first graded after Tries it is
  read on were made (`tern-docs`' `restructure`, restated as
  `read-reference` on 2026-12-13, is the case; to check against what
  `Predictions.Stamp` and `StandardChanged` already say). A label,
  never a refusal.
- **One side's Tries read and not the other's.** The standard then
  holds the faults of the side that was read. No statistic mends it.
  "The standard moved" already says which Checks came after the first
  grade; `skills/auspex-exam` and `auspex-analysis` say to read both
  sides.

What settles a claim found in review: a Prediction, and Tries made
after it.

### 5. The pages show the reading across Scenarios

The layout and the words are settled in a design artifact, not in the
running viewer (the user, 2026-12-13): a canvas of its own, "Auspex:
reading across Scenarios", started that day with three artboards (the
Exam's Configurations over every Scenario, and two comparisons, one
clear and one where correctness cannot tell) and the open choices as
notes on it. Its artboards carry numbers Auspex's
own code gave for `agent-onboarding`: those in `stats.json` where the
reading exists today, and for the rest (`qwen-revised` read as one,
each Check's counts over the Scenarios) the same functions called over
the Bank, never a number made up. No number is worked out in `View/`.
Text by
`project/view/style-guide.md`: no method on the page, what a word rests
on one hover away.

Agreed on the canvas (the user, 2026-12-13), and what the viewer is
built to:

- **The Exam's page:** a Scenario picker, a dropdown since the number
  of Scenarios has no limit, with every Scenario as its first choice.
  Over every Scenario, one row for each Configuration against the
  baseline: Tries that passed of Tries made, then the word for Checks
  held, tool calls and tokens, each with how the Scenarios point ("in
  3 of 3", "lower in 2, higher in 1"). No time. One Scenario at a time
  stays, as the detail. (The open item of `project/todo.md`, "each
  Configuration's one line against the baseline".)
- **A comparison's page** has three sections in this order: Results,
  Scenarios, Checks. Every table has the same five columns at the same
  widths, so they line up down the page: the thing, the left side's
  value, how it compares, the baseline's value, the rest.
  - Results: a measure; the typical Try on each side; the word
    ("better than", "more than", "too alike to tell"); how the
    Scenarios point.
  - Scenarios: a Scenario; Tries passed on each side; one word for
    which way the left side pointed on Checks held; tool calls and
    tokens in the last column. No colour and no `confirmed` (rule 2).
    A Scenario's name sets the picker on Checks.
  - Checks: the Exam's Scenario picker again; a table for each role,
    headed "Correctness checks", "Integrity checks", "Observation
    checks"; times passed on each side with rule 3's word between;
    in how many Scenarios it passed more often, less often or as
    often. With one Scenario picked, that Scenario's counts alone.
    Arriving from a Prediction, its Scenario is already picked.
- **No layout has a slot for each Scenario, and no cell holds a
  Configuration's name**: either can be any number or length. A list
  of Scenarios is rows, a dropdown or "in N of M"; a name is in a
  header, where it wraps.
- **No sentences on the page.** A caution is a fact in the header
  ("Agent exited on an error: 1 try, qwen-revised in toolshed", the
  count a link), never a paragraph; the viewer's agent-error paragraph
  goes. What a word rests on (the pairs, the p) is its tooltip; a word
  that has one is underlined with dots.
- **"Passed N of M"** leads where the median led; the median and the
  range stay beside it in Results.
- **A confirmed word carries a marker** (the user, 2026-12-13): a
  ringed check beside it, in its colour, read aloud as "confirmed", so
  confirmed and unconfirmed words differ by more than colour and
  weight. Wherever a confirmed word is shown, on every page.
- **The Exam's page says the short word** (the user, 2026-12-13):
  "better", "more", "fewer". A comparison reads "[value] better than
  [value]", with a value on each side of the word; the Exam's row has
  no pair, so "than" has nothing to point at.

## Steps, in order

What is shown is settled first, in the design artifact; the model is
then built to give exactly that, and the viewer last (the user,
2026-12-13). The rules need no layout and the layout needs the rules,
so "To settle" comes before both. Each step in code builds and passes
the tests on its own. None makes, outdates or stales a Try: every
change is to how Tries on file are read.

0. **Friction's step 4** (`friction-to-checks.md`) is being built by
   another session: on 2026-12-13 its non-viewer half is in the tree
   uncommitted, as 0.9.0 with `configurations/6` and `answer/5`, and
   the viewer half is open. It rewrites the same lines of `Compare`,
   `Pooled`, `Findings`, the sentence, `Answers` and the viewer's
   columns, and leaves five measures, time among them. No code of
   this plan starts until it is committed.
1. **"To settle", with the user.** Done, 2026-12-13.
2. **The design artifact** (rule 5). The layout was agreed there on
   2026-12-13, and the words of "To settle" are drawn on it as
   settled; its notes hold the working consensus. Nothing is open:
   the marker for a confirmed word and the Exam page's short words
   were the last, both settled that day (rule 5).
3. **Rule 1 in `Configurations.Compare`:** pool always; the tally and
   the Scenarios each way as fields; the verdict's values; the
   sentence. The `Said` fault of finding 8 with it. Built 2026-12-13:
   `Measure.Pointing` on every measure read across Scenarios, the
   verdict `reverses` (`Configurations.Reverses`), the sentence and
   both methods texts, `docs/cli.md` and `skills/auspex-answers` on
   the verdict. `findings` still reads each Scenario apart until step
   4, so a cost confirmed only across Scenarios is in `read_as_one`
   and not yet in the sentence. Schemas are not bumped until step 7.
4. **Rules 2 and 3 in the files,** with the fields the artifact
   settled: a cell among several Scenarios without `confirmed` and
   assessment; `by_check` as counts in each Scenario and over them;
   `findings` and `confirmed_differences` of the four; time out of both; the methods
   text; `summary.md`. The viewer compiles against these records, so
   this step and the next land together. Built 2026-12-13 with step 5:
   `Measure.Among` (a cell among several, marked after the verdict has
   read each cell's own test for `reverses`; `p`, `confirmed` and
   `assessment` absent from the files); `CheckCompared` as counts with
   `more_often`, `less_often`, `as_often`, per cell and over the
   Scenarios (`by_check` at the top, with `CountPointing`); `by_stage`
   untested; `findings` and `confirmed_differences` of the four, read
   as one, which puts a cost confirmed only across Scenarios in the
   sentence; `Duration` out of the comparison, its pins and the
   viewer's tables. Added for the pages, so the viewer computes
   nothing: `passed` (`PassedTries`), each Scenario's typical Try read
   across (`medians`, `other_medians`) and `too_few_because` (`tries`
   or `alike`, To settle 8), from `CountsFloor`. Picking one Scenario
   on the Exam's page shows it as a cell among several, with no
   `confirmed` (the user, 2026-12-13): only `compare --scenario` and a
   Prediction that names one are a Scenario's own test.
5. **The viewer, to the artifact.** Built 2026-12-13 with step 4: the
   comparison page as Results, Scenarios and Checks in five columns,
   the Checks picker (`checks=`), the confirmed marker; the Exam's page
   over every Scenario as its picker's first choice, in the short
   words. A caution is a fact in the header of both pages, built in
   `Report/Cautions.cs` (a kind, a fact, the sentence, an address; one
   a kind, so it holds at any count), with the sentence a hover away
   (the user, 2026-12-13); `cautions` in an answer changed shape, for
   `answer/6` at step 7.
6. **Rule 4's label** on a Prediction's outcome, and a Prediction
   across Scenarios (To settle 1). Built: a change is `post_hoc` when
   the Check it names holds a decided verdict now on a Try whose first
   grade lacked it (`PredictionOutcomes.ChosenAfter`), and the
   Prediction then is too, with a label naming the Check; a Prediction
   that names no Scenario is read across every one (`Prediction.Pairs`,
   `Configurations.Stratified`), and one of a Check not asked in every
   Scenario is refused at load (Claude's reading in To settle 1, taken
   as it stood). `duration` is refused as a metric. `restructure` names
   `current-endpoint`, graded from the first, so is not post hoc: the
   restatement as `read-reference` was never written.
7. **Words and versions:** this is 0.10.0, with `answer/6` and
   `configurations/7` and its own CHANGELOG entry ("To settle" 5).
   `docs/cli.md`;
   `skills/auspex-answers` (what may be quoted as confirmed);
   `project/dev/report.md`.

## Not fixed by this

- **One Scenario, 4 against 4.** In `tern-docs`, or any question about
  one Scenario, there is nothing to pool. More Tries is the only
  answer.
- **A real reversal** is traded for the false one (rule 1's cost).
- **Across Configurations.** Each verdict is at 0.05 and all share the
  baseline's Tries.
- **The fixed four** are four tests at 0.05, and tool calls and tokens
  move together.
- **Adding Tries until confirmed.** Untouched, and a matrix has more
  cells to add to.
- **A verdict under a standard fitted to its own Tries** is said by a
  caution, not corrected.
- **Several Checks for one failure** count it several times in a sum.
  That weighting is the author's and is said nowhere.
- **How large.** Pairings and medians, no interval; "better" can still
  be "more consistent".
- **Unequal Tries a Scenario.** The tally and the p can then disagree,
  and "passed N of M" summed over Scenarios leans to the fuller one.

## To settle (the user)

1. **A Prediction across Scenarios. Settled** (the user, 2026-12-13):
   a Prediction names one Scenario or none. One that names none is
   read across every Scenario, by the same van Elteren as rule 1; it
   is the narrow way to say "with the new prompt structure, fewer
   tokens everywhere", which would be perverse to write for one
   Scenario. A list of Scenarios, "these two and not that one", stays
   refused. Claude's reading, not yet confirmed: a Prediction that
   names no Scenario and a Check not asked in every Scenario is
   refused when the Exam is loaded, since reading it over the
   Scenarios that ask it would be a list by another way.
2. **The lean. Settled** (the user, 2026-12-13): it is kept, with
   today's rule (ahead in at least half of all pairs), because it is
   not a statistical measure and was never meant as one: it spares a
   reader scanning a wall of numbers and checking each by hand where
   nothing can be confirmed. So no p decides it (the p < 0.2 proposed
   here is withdrawn, and finding 7 is answered by how it is drawn,
   not by a threshold). On the page it is a plain word with no outcome
   colour; colour and weight are for confirmed alone. In Results,
   where confirmed and unconfirmed words share a column, it says
   "leans" ("leans better", "leans more"); in the Scenarios table,
   where nothing is confirmed, the bare direction ("higher", "more").
   Read across Scenarios, the rule is applied to the tally of rule 1.
   A marker for confirmed, so the two kinds do not differ by colour
   alone, is in `project/todo.md`.
3. **A cell among several Scenarios. Settled** (the user,
   2026-12-13): `confirmed` is left out of such a cell in the files,
   and on the page it is the direction word of 2, with no colour. The
   cell keeps its pairings, its direction and its p. Claude's reading,
   not yet confirmed: its assessment stays but is never `better` or
   `worse`, only the describing values (`leans_*`, `unclear`,
   `too_few`), since those two are the confirmed words.
4. **The fixed four. Settled** (the user, 2026-12-13): each at 0.05,
   as now, with no correction among them, so one measure's word never
   depends on another's or on a Check being added. The methods text
   says what that leaves: a confirmed word on cost with no Prediction
   behind it is one of four tests.
   **Time left them** (the user, on the canvas, 2026-12-13: "Just
   drop time"): clock time depends on the machine and its load, which
   Auspex does not hold equal, so it is skewed by contention; and a
   local model against a hosted one compares the endpoints. Time is
   not compared and is on none of the Exam's or a comparison's tables,
   which leaves four that can be confirmed (three where no quality
   Check is asked). Claude's reading, not yet confirmed: a Try's own
   page still shows how long it took, and `duration` as a Prediction's
   metric and in the files goes the way the measure does.
5. **Versions. Settled** (the user, 2026-12-13): friction's removal
   ships alone as 0.9.0, and this is 0.10.0. So step 0 is a clean
   handover: the other session commits, then this starts.
6. **The words for cost. Settled** (the user, 2026-12-13): tool calls
   and tokens say "more than" and "fewer than" ("leans more", "leans
   fewer"), and Checks held keeps "better than" and "worse than".
   Confirmed, "more" has the bad outcome's colour and "fewer" the
   good one's. The files keep `better` and `worse` for every measure:
   only the page's word changes.
7. **"By scenario" on every row. Settled** (the user, 2026-12-13):
   how the Scenarios point is shown beside every word of Results,
   confirmed or not, with no colour. Like the lean it is a shortcut
   for reading the numbers, and an unconfirmed row is where it is
   needed most.
8. **Two phrases where nothing could be confirmed. Settled** (the
   user, 2026-12-13): "too few tries" where no outcome of so few Tries
   could be confirmed, and more Tries are the answer; "too alike to
   tell" where the Tries are enough and tie too often (`qwen-revised`
   against `qwen` on Checks held: 12 against 12, 36 of 48 pairings
   tied), and a Check that tells the two apart is. Claude's reading,
   not yet confirmed: the files keep `too_few` as the one assessment
   and gain a field for which cause; the line between the two is to be
   checked against how `Floor` is computed.

Every choice above is settled, and the readings marked as Claude's
were agreed with them (the user, 2026-12-13): a Try's page keeps its
duration and `duration` stops being a Prediction's metric (4); a
Prediction with no Scenario and a Check not asked in every one is
refused (1); a cell's assessment among several Scenarios (3); the
field beside `too_few` (8).

Time comes back only with work to hold the runtime environment equal,
which nobody has taken up. The stronger need now is that more Tries
are always easy to make, here or on another machine, and comparing
clock time would work against it.
