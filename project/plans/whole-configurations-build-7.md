---
type: plan
title: Building whole configurations — slice 7, how it lands, in rounds
created: 2026-12-07
status: round 1 built 2026-12-07, not yet looked at by the user; every choice here is Claude's and waits for them
---

# Building whole configurations: slice 7, how it lands, in rounds

The model is [`whole-configurations.md`](whole-configurations.md), "How
it lands", "Finding configurations" and "It is never opaque". Slices 0 to
6 built the data and the commands once. This slice is rounds: something
built, looked at on a real Exam with real Tries by a person and by an
agent, and changed. Each round is a section here, with what was built,
what was seen, and what is put to the user.

## The real Exams

- **`tern-docs`:** 12 paid Tries, three Configurations, one Scenario.
  Current since slice 6, read through `was`.
- **`agent-onboarding`:** three Scenarios, four Configurations, two of
  them each made `from` another. Its 48 paid Tries are Stale and are left
  so (the user, 2026-12-07). For this slice the two Configurations on the
  local model (`qwen`, `qwen-revised`) were made again, free, 4 Tries
  each in each Scenario (`run --label assistant=qwen --start-over`,
  2026-12-07), with a Prediction for each Scenario committed first. The
  two on Sonnet have no current Tries, which is itself something to look
  at: a Configuration not run beside ones that were.

No paid Try is made in this slice.

## Round 1 (2026-12-07)

### Built

- **The Exam page shows one Scenario at a time.** Scenario tabs above
  the Configurations table (`/<exam>?scenario=<id>`, the first unless
  asked); a row is a Configuration, by its name alone. The model's first
  try, taken as written: no number is taken over a Configuration's Tries
  in several Scenarios, and the line across Scenarios exists only in a
  comparison.
- **A label filter.** Above the table, each label key with its values
  and how many Configurations carry each (the report's `labels`, as
  `list` prints them). A value pressed keeps the rows that carry it:
  values of one key are alternatives, keys narrow each other, as
  `--label` does. In the page's script, kept in the address
  (`#labels=assistant%3Dqwen`), and carried along by the Scenario tabs.
- **A Configuration's page is addressed by its name,**
  `/<exam>/configuration/<name>?scenario=<id>`, with the same Scenario
  tabs. `<name>@<scenario>` in the path is sent there.
- **Counts are of Configurations,** not of rows: the Exam page's
  "Configurations 4", the index's list (each once), "1 retired".
- **Stages are listed under the Scenario they are asked in,** numbered
  within it.
- **Coverage is a table,** a row a Configuration and a column a
  Scenario, each cell the Tries it has there and a link to the
  Configuration in that Scenario. It was a row for each pair.
- **`run` says a unit as `qwen in toolshed`** where it stands, and
  `qwen@toolshed/5/exact-answers` as a Try goes by; both printed the key
  the code holds (`scenario=toolshed,qwen`) until now.

### An agent's read (2026-12-07)

A fresh agent with `skills/auspex-answers` and the CLI, and no source,
plan or Bank file, was asked of `tern-docs`: "did restructuring the docs
help or hurt, and what about having no docs at all? How sure are we?" It
ran `list --json`, `coverage` and two `compare`s, and its answer was
right: no docs worse and confirmed at the smallest p four against four
give; the restructure not shown to differ and not shown harmless, both
sides at the ceiling. It kept Auspex's findings apart from its own
recommendation and asked for what Auspex cannot know.

Changed from what it reported:

- **The top sentence said "the same" of Tries that could have confirmed
  nothing.** It now ends "which tries this much alike could not have
  shown to differ" (or "this many tries").
- **A Prediction's measure called more flagged steps `better`** where
  the same measure in the cell was `worse`: there it only meant higher.
  It now reads by the measure's own sense, as the cell's does.
- **`methods` defines** `change`, a measure's `direction`,
  `start_not_compared` and each friction label.
- **The skill says** how an address becomes a link (the viewer's URL),
  to give a Configuration's `note` from `list --json` beside `differs`,
  and to quote `sentence` with `power`.

Reported and left, for the user:

- **Two `compare` answers were 54 KB.** Most is `checks`, `by_check` and
  `by_stage`, identical on both sides where nothing differed. A brief
  form, or leaving out rows where the sides are equal, would be a change
  of the answer's form.
- **`compare` does not carry a Configuration's `note`;** `list` does.
- **The caution on several comparisons counts Configurations compared,**
  not the measures and Stages inside each.
- **`labels` is three things:** a Configuration's labels, a Prediction's
  caution sentences, a friction label.
- **`standard_changed` does not say which Check moved.**
- **The agent could check that an answer agrees with itself,** not that
  it matches the evidence: the skill tells it not to read the Bank, and
  it had no viewer to open an address in.

### On real Tries across Scenarios (2026-12-08)

24 Tries of `agent-onboarding` on the local model (`qwen`,
`qwen-revised`, 4 each in three Scenarios; free), graded without a
judge. The model wrote no Exam in 21 of 24, so every Try held 0 to 2 of
4 Checks: a floor, which is what showed the faults.

- **A Configuration's `address` in `answer/2` was the unit's key,**
  escaped (`/configuration/scenario%3Dtoolshed%2Cqwen`). The guards
  looked for `scenario=` and the escape hid it. It is the name with
  `?scenario=`, and the guards look for either spelling.
- **"Better here, worse there" came from one Try each way,** p = 1 in
  every Scenario, and read as a finding. The sentence now says "None of
  these is confirmed", and marks a Scenario whose difference is. The
  rule itself is unchanged and is the user's (below).
- **The comparison page said "this many tries cannot confirm"** of 4
  against 4, which can; the Tries were too alike. It says "these tries".
- **A test compared two answers asked a moment apart** by their
  addresses, which end in the minute: it failed across a minute's turn.
- The three Predictions read "inconclusive, median 1 vs 1, p = 1", each
  under its Scenario. The Exam page, coverage and the Configuration
  pages held up with 4 Configurations in 3 Scenarios and 66 Stale Tries
  beside 24 current.

### Not built in this round

- **Paging.** The filter is the answer to a long list for now; a page of
  rows is added when an Exam has more than fit.
- **The filter without script.** A page reads the same without it, with
  every row shown.
- **The stage strip,** since a Try is whole or not counted (slice 3).
- **`--scenario` on `list` and `publish`,** a Prediction across
  Scenarios.

### Seen on the way, not changed

- **A Try being made reads as lost.** While `run` is going, each Try it
  set out to make and has not finished is counted lost by `list`, the
  report and the viewer ("0 of 4 tries · 4 lost"). A Log Entry does not
  say whether its run is over, so nothing can tell the two apart. It
  was so before this slice.

### For the user

1. One Scenario at a time, or all at once in a wide table?
2. The filter in the page's script, so it costs no page per combination
   in a static export, against a filter the server applies and a link
   without script can hold.
3. Whether the index should say anything of Scenarios beside a
   Configuration's name.
4. Whether a Try being made should be told apart from a lost one, which
   needs the Log Entry to record that its run ended.
5. **When is it "better here, worse there"?** (A rule is proposed
   below, "A comparison summarized by its pairings".) Today, when any Scenario
   leans one way and any other leans the other, however slightly: one
   Try in sixteen pairings is enough, and the Scenarios are then not
   read as one. The alternative is to call it that only when a
   Scenario's difference is confirmed each way (or could be), and
   otherwise read them as one. The first never hides a real reversal
   behind a pooled "the same"; the second does not make a verdict of
   noise.

## The agreed pages, built in the viewer (2026-12-09)

After the layouts were agreed and Auspex gave the numbers they show
(the baseline, the assessment, `confirmed_differences`, `totals`,
`stale_tries`), the three pages were built in `View/` from the
artboards, with a page for Stale Tries, and the Coverage page went.
`View/CLAUDE.md` says what each page holds now.

- **Held to the artboards,** on `agent-onboarding`'s real Tries: the
  Exam page, `qwen` against `qwen-revised`, and each Configuration's
  page render as drawn.
- **Where the build went past the artboard:** the bar's Scenario and
  label selects are Web Awesome dropdowns (no select is vendored). A
  comparison's cautions are listed under the docs link, since an answer
  carries them and the artboard had no place for them. "Differs in"
  shows each name, with the values as its title. On a comparison an
  observation reads "differs" or "unclear", never better or worse. A
  Stage's reasons are grouped by their first line. On a Configuration's
  page a friction label is said in the words Auspex defines it by.
- **Settled on the way:** Friction is on file for every Scenario; the
  artboard's `qwen` had rows for toolshed alone because it had no
  flagged step elsewhere.
- **Still the user's:** the helper texts and the tooltip sentences
  (Claude's placeholders); whether "needs data" is a sixth state; the
  lean's threshold.
- **Not done:** the bad-outcome colour is still faint at normal weight;
  lost, Kept and Practice Tries are where they were; `--scenario` on
  `list` and `publish`.

## The Exam page, as the user read it (2026-12-08)

Round 1's Exam page is not kept as it is. These are noted and not
fixed one by one: the report's layout is one piece of work, to be done
with care before this is merged, probably in Claude Design. At the
least round 1's own changes are put right; at best the layout is done
again for the data model as it is now (Configurations whole, Scenarios,
Labels, `from`).

1. **The tabs are misused,** and the information architecture of the
   Configurations section is a mess. (Round 1's Scenario tabs.)
2. **The label filter's chips look like buttons.** (Round 1.)
3. **A row with no Tries has no checkbox,** so the names do not line up.
4. **The rows are a noisy blender of chips again:** `from`, each Label
   and "no tries yet" as badges under the name. (Round 1 put the Labels
   and `from` there.)
5. **The labels over a whisker strip read as its axis:** the change at
   the left end and the median at the right look like "this line runs
   from −0% to 1/4".
6. **The Compare button is in a strange place,** and is disabled until
   two are ticked. Disabled-until-satisfied is bad: people do not know
   why it is disabled.
7. **The text under the table reads as clutter** (how to read a cell
   and a strip).
8. **The helper text at the left is incomprehensible** generated prose
   again ("A configuration is what a try ran as, whole and under a
   name…").

Of the choices under "For the user", 1 (one Scenario at a time or a
wide table) and 2 (where the filter runs) are part of that work and are
not decided apart from it.

## The Exam page, agreed (the user, 2026-12-08)

Drawn with the user on the layout canvas (a private Design artifact,
its artboard "Exam page, agreed") and agreed there. Not built: `View/`
is as round 1 left it. Each of the eight points above is answered. Top
to bottom:

- **Scenarios**, a section above Configurations, left out when the Exam
  has one Scenario: one line on what Scenarios are for, then each
  Scenario's name and its one line.
- **Configurations.** One bar over the table in place of the Scenario
  tabs, the Label chips and the Compare row: search, the Scenario as a
  select, one select for each Label key, and at the right the count
  selected and Compare. Compare is never disabled; pressed with fewer
  than two selected, it says to select two.
- **A row is two lines.** First the checkbox, the name and the strips.
  Second the count of Tries ("4 tries", "not run yet") and, under each strip,
  a comparison word with the change at the left and the row's own
  median at the right: "unclear: +6%   229k". The word is "better" or
  "worse" only when confirmed, and coloured then; otherwise "unclear".
  Every row has a checkbox, disabled where there is nothing to compare.
  `from`, the Label chips, the "no tries yet" badge and the paragraph
  under the table are gone.
- **The baseline comes first,** with the rows measured against it under
  it. It says "baseline" after its run count and, lightly, in each cell
  where the others give a change. This needs the baseline the author
  marks (proposed below); until that is built there is nothing on the
  row to say what a change is measured against.
- **Predictions.** Outcome and evidence are one column: the outcome tag
  and the numbers, and under them what each side has and whether it is
  enough ("qwen-revised 4 tries · qwen 4 tries: too few to confirm").
  With a plan of Tries (proposed below) that line reads against the
  plan.
- **Stages.** A group heading is the Scenario's name and the word
  "scenario" in the description grey; the Scenario's description is not
  repeated there.
- **Checks** have no role badge (the user, 2026-12-09): they are always
  grouped by role under a plain heading that says what the role decides
  ("Correctness checks decide whether a run got it right"). Colour is
  kept for what can be clicked and for good and bad outcomes, on every
  page. **How this is counted** is as built.
- **The helper text** of Scenarios, Configurations, Predictions and
  Stages is the user's own wording, on the canvas; it is copied from
  there, not rewritten.

Owed before it can be built whole: the baseline mark, and one quantity
that gives both the comparison word and the change (a Measure's
direction and its change can disagree today). The Scenario select shows
one Scenario at a time; a reading across Scenarios is a todo, not part
of this page.

## The Comparison page, as the user read it (2026-12-08)

Next on the canvas after the Exam page. Its second pass, described
below, was agreed by the user on 2026-12-09 (the artboard "Comparison,
agreed 9 Dec"). Not built: `View/` is as round 1 left it.

1. **"How this is counted"** could mostly be reduced to a link to the
   docs.
2. **The introductory wall of text** could be reduced to some KPIs.
3. **The 1/4 links** will not scale to dozens of Tries.
4. **The table is a grid, but every qwen-revised cell says
   "qwen-revised".**
5. **There is only checks held,** no other metric.

The first pass reused the Exam page's table under each Scenario. The
user, on it (2026-12-09):

6. **A pairwise diff should run in two columns, top to bottom,** with a
   reliable identity for the left and the right.
7. **Possibly a third column between them** to aid the comparison.
8. **The small multiple charts are not helping here.**

The second pass on the canvas ("Comparison, working") is that: the
baseline on the left and the other on the right, named once at the top,
and between them the right side's change against the left ("unclear:
+6%", or "better" and "worse" in colour when confirmed). No strips:
each side gives its median and its lowest to highest run. Under each
Scenario are its run counts, the five metrics, and the runs that passed
each Check on each side, grouped by role under plain headings as on
the Exam page. The text at the top is a row of facts and "How
this is counted" is a link. Left open when it was agreed: how the Scenarios lean when
nothing is confirmed (the pairings tally below would say), and
"confirmed differences" as a count, which the report does not give
today.

## The Configuration page, as read on 2026-12-09

Claude's ten points on the page as built, each with the user's answer.
Agreed by the user on 2026-12-09 as it stands on the canvas
("Configuration page, agreed 9 Dec"), after the two passes below, the
Predictions section kept whole.

1. **It says what it is last** ("Made of", at the foot). The user: the
   page relies on Labels for identity, because identity is too complex
   to unpack.
2. **The main finding is buried** (why Checks failed, small, in the
   Stages table). The user: more concerned that the page takes the
   difference from the ancestor as the thing to show and not, at best,
   the difference from what is live. So everything here is measured
   against the baseline the author marks, as on the other pages.
3. **The Scenario tabs are back,** and the facts above them belong to
   the tab.
4. **"No predictions for this configuration"** though three name it.
   The user: a Configuration named on either side of a Prediction is a
   participant in it. The page lists every Prediction that names it.
5. **The "vs" block is the old cell.**
6. **Colour marks categories and things that are not outcomes** (role
   badges, friction in purple, an observation at 0% as if bad).
7. **The Friction table's only rows are folded.** The user: unrolled by
   default; nobody clicks a dim grey label.
8. **Helper texts.** The user: rewritten for the final, as on the other
   pages.
9. **The words drift between pages.** The user: "run" is a word for
   helper text and never for the product's own UI, since a person who
   asks their agent about "run 3" makes it translate, and "try 3" is
   Auspex's word. The agreed Exam and Comparison artboards were brought
   over on the same day: "4 tries"; "not run yet" stays, being the verb.
10. **"Stages, in order" is noise on a Scenario of one Stage.** The
    user: fair, and modest.

The first pass: the top carries the author's sentence, who does the
work, what it sets, the Labels as plain text and the baseline; one row
for each Scenario in place of the tabs; Stages says each reason once
with the Checks it failed; Checks are grouped by role with a column for
each Scenario; Friction is unrolled; the Tries are grouped by Scenario;
"Made of" is gone.

**No comparison on this page** (the user, 2026-12-09, asked how a
Configuration would find its baseline among several). It is a report on
how this one Configuration did, and the Comparison page is where two
are compared. So the baseline left the top and the comparison word left
Results, which now gives the typical Try and the lowest and highest.
The page no longer needs the baseline mark. Still on it: the
Predictions that name the Configuration, which are comparisons by
nature.

## Coverage, folded into the Exam page (the user, 2026-12-09)

The viewer gets no Coverage page. The agreed Exam page already lists
every Configuration with the Tries it has, and what Coverage had beyond
that goes onto it; `auspex coverage` stays as the agent's JSON. On the
canvas's Exam artboard:

- **A row's count is Tries made against Tries wanted:** "4 tries" when
  it has them all, "2 of 4 tries" when some are owed, "not run yet" at
  none.
- **After it, that Configuration's Stale Tries** in the Scenario shown,
  as a link to them ("4 stale").
- **At the top, the Exam's Stale Tries** as a fact, with one line on
  what Stale means and that they are counted in nothing on the page.

Lost with the page: every Scenario at once, since the Exam page shows
one by its select. Shown nowhere yet: lost, Kept and Practice Tries.
Owed in the build: the Stale count for the whole Exam and a page the
"stale" links open.

## The assessment, in five words (the user, 2026-12-09)

Decided on the canvas. Not built. It takes the pairings tally below as
the one quantity an assessment is read from, on every measure.

**What a cell says of a Configuration against the baseline is one of
five words:** better, leans better, unclear, leans worse, worse.

- **better, worse:** confirmed, as today. In the outcome colours.
- **leans better, leans worse:** not confirmed, and ahead by at least
  half of all pairings in the Scenario (12 to 4 of 16, or 8 to 0 with 8
  tied). No colour: colour still means confirmed. The threshold is
  Claude's, a common convention for a large effect, and is to be tuned;
  it goes in the methods page.
- **unclear:** anything nearer to even.

**No percentage.** The change in the median is gone from the Exam and
Comparison pages. It came from another quantity than the word and could
point the other way (toolshed tokens: 9 pairings higher and 7 lower,
the median 5% lower), and there is none when the baseline's median is
0. Each side's median shows the size.

**The evidence is in a tooltip on the word** (Web Awesome's, which the
viewer already ships): the tally and one sentence on what it means.
"Each qwen-revised try set beside each qwen try, 16 pairings: higher in
14, lower in 2. Most go one way, but with 4 tries a side that could
still be chance." The user's hope is that the word is right often
enough that someone who is not a data scientist can trust it.

**A lean decides nothing else.** A Prediction's outcome goes by
confirmed only.

On the Exam page a cell is the word and the row's own median. On the
Comparison page the middle column is the word alone. `qwen-revised`
against `qwen`, 15 cells: 2 worse, 6 leans worse, 7 unclear, where
before 13 said unclear.

**Built in Auspex (2026-12-09).** A Measure already carried its tally
(`higher`, `lower`, `tied`, `pairings`). It now carries the word too,
`assessment` (`Measure.Assessment`, the threshold `Measure.Lean`), in
`answer/3` and `configurations/3`. On `agent-onboarding` it gives what
the canvas shows: 2 worse, 6 leans worse, 7 unclear. `list --json` is
`list/2` and names the baseline, as coverage's answer does. The pages
do not show the word yet.

**The counts the agreed pages show, built the same day.** A comparison
carries `confirmed_differences` (confirmed, of the measures compared):
2 of 15 for `qwen-revised` against `qwen`. `stats.json` carries
`totals`, each Configuration by name over every Scenario (counted
Tries, how many passed, Stale Tries: `qwen` 12, 0 and 12), and
`stale_tries` for the Exam (66, which counts Tries of Configurations
the Exam no longer names too). Stale Tries by Configuration in one
Scenario were already each row's `stale`.

**To investigate (the user): a sixth state, "needs data".** "Unclear"
covers two things: the Tries are there and come out even, and there are
too few Tries to say. The second is "unclear, and here is what is
needed from you", and may want its own word with the Tries it would
take.

Also settled the same day: the Prediction sizes proposal below is
deferred past slice 7, and the Predictions section stays whole on the
Configuration page.

## Proposed: a comparison summarized by its pairings (2026-12-08)

Proposed by Claude at the user's asking, and put here as the proposed
rule. Not built. It answers choice 5 under "For the user".

**The summary of a comparison is its tally of pairings.** Every Try of
one Configuration is paired with every Try of the other, inside a
Scenario and never across two, and each pairing is higher, lower or
tied on the measure. The counts are added over the Scenarios compared.
A cell already carries them (`higher`, `lower`, `tied`, `pairings`).

On the Tries of 2026-12-08, `qwen` against `qwen-revised`, correctness
Checks held:

| Scenario | higher | lower | tied | of |
|---|---|---|---|---|
| toolshed | 4 | 0 | 12 | 16 |
| allotment | 4 | 0 | 12 | 16 |
| bikekitchen | 0 | 4 | 12 | 16 |
| all three | 8 | 4 | 36 | 48 |

The sentence: "higher in 8 of 48 pairings, lower in 4, tied in 36; not
confirmed."

**Beside it, two things and no more:**

1. Confirmed or not, by the exact p as now (Mann–Whitney in one
   Scenario, van Elteren across them), with whether these Tries could
   have confirmed anything.
2. How the Scenarios lean: how many each way. A comparison **reverses**
   only when a difference is confirmed in each direction. Otherwise the
   Scenarios are read as one, and the tally shows any split.

So "better here, worse there" from any lean each way goes, and with it
the refusal to read such Scenarios as one.

**Why it holds up:**

- It is the quantity Mann–Whitney ranks: wins plus half the ties over
  all pairings is the probability of superiority (0.54 above), wins
  less losses over all pairings is Cliff's delta (0.08).
- Van Elteren tests this same tally within Scenarios, so the summary
  and the p describe one thing.
- Three counts do not cancel as a net number does: a real reversal is
  many wins and many losses, and reads so.
- No threshold is printed. The bands for Cliff's delta (negligible to
  large) are conventions of other fields.

**What the page and the methods text must say:**

- The pairings come from far fewer Tries (48 from 24 above) and are not
  independent observations. The tally describes; only the p confirms.
- One line for each measure (Checks held, flagged steps, tool calls,
  tokens, time). Nothing folds correctness and cost into one score:
  that would be a recommendation, which Auspex does not make.

**What it changes:** the verdict's rule and the sentence in
`Configurations.Compare`, the tally across Scenarios as a field of the
answer (so `answer/3` and `configurations/3`, a minor version and the
CHANGELOG), the skill's rule 4, `docs/cli.md`, and the comparison page.

**To settle before building:** whether the tally across Scenarios
weighs each pairing alike (as above) or each Scenario as van Elteren
does, 1/(n+m+1), which differ only where Scenarios have unequal
numbers of Tries; and what the verdict's values become
(`better_here_worse_there` to `reverses`, kept only for the confirmed
case).

## One baseline for an Exam (the user, 2026-12-08 and 2026-12-09)

Reading the working layout, the user found that dropping Live had put
ancestry where a business comparison had been. "This is worse than what
we ship because of that" is the comparison the report was first in
service to. `from` is how a Configuration is written, and became what
it is compared with only because nothing else was left. The two are not
the same: in `agent-onboarding`, `qwen` (the pinned skill, what ships)
is written `from` `qwen-revised`, so the page shows what ships as a
change to the proposal.

Live went on 2026-12-04 because Auspex cannot know what ships today,
and a Label was to carry the mark for whoever wanted it. A Label is
never interpreted, so it can filter and cannot be what a number is
measured against. With whole Configurations there is also seldom one
thing shipped: a change tried on three agents has three.

**Decided (the user, 2026-12-09), not built: an Exam has exactly one
baseline.** "Baseline" is flattened to mean the current gold standard,
however the author defines that for this Exam: the one Configuration to
beat. An author measuring a server on two agents picks one of the two.
That says nothing of what ships, and both may ship. It replaces the
proposal of 2026-12-08 that several could be marked, which left every
other Configuration to find its own among them (named on each, by the
tree of `from`, or by a Label, each with a cost).

- **Every other Configuration is measured against the baseline** in
  the report, on the Exam page and as `compare`'s default, whatever
  the two differ in. `from` goes back to being how a Configuration is
  written.
- **A reader may name any other pair,** as `compare` already takes two
  names, and a Prediction names its own `against`. A question inside
  one agent ("the revised skill on Sonnet against the pinned one on
  Sonnet") is asked that way, and is no default.

**The rest, agreed the same day:**

- **The mark is one field on the Exam** (`baseline`, a Configuration's
  name, in no hash), never a flag on a Configuration, so two cannot be
  written.
- **An Exam that names none compares nothing by default.** There is no
  fallback to `from`; an Exam written before this shows each
  Configuration's own numbers until its author adds the line.
- **A Prediction's `against` defaults to the baseline and is written
  out when it is anything else.** That is where an author says "I am
  predicting this moves the needle for Codex", and not "this improves on
  the current standard" (the user). Today it defaults to `from`, so a
  Prediction that relies on that needs the line.
- **A retired Configuration cannot be the baseline.**

**Built (2026-12-09).** `Exam.Baseline`, validated at load (a
Configuration of the Exam, and not retired). The report, `compare`,
`compare --label`, a Prediction's `against` and the viewer's rows as
they stand all go by it, and `stats.json` names it
(`configurations/3`). `retire` refuses the baseline; its refusal of a
Configuration another was made `from` went, since nothing compares by
`from` now, and `--anyway` does nothing. `agent-onboarding` names
`qwen`, `tern-docs` and `readme-answers` name `as-shipped`; no Try of
any went Stale. The other Exams name none yet, and so compare nothing
by default: `code-change` (five agents, none made `from` another, so
nothing was compared before either), and the gates and controls. Not
done: `baseline` in `list --json`, which waits for the answers' next
version with the tally.

It moves the report's default comparisons, so `configurations/3`. On
the canvas the Exam and Comparison artboards are redrawn with `qwen` as
the baseline and the real numbers of `qwen-revised` against it. Seen
there: where the baseline's median is 0 a Measure has no `change`, and
the line beside the comparison word needs something else to say (the
artboard's "unclear: 0 to 5" is a stand-in).

**The working layout assumes it** (the Design canvas of 2026-12-08): a
row is two lines, the strips beside the name and, under each strip, one
right-aligned line with a comparison word, the change and the row's own
median; a baseline's row shows its median alone. Drawn with the numbers
as they are, measured against `from`.

**Seen while drawing it:** a Measure's direction and its change can
disagree. `qwen` against `qwen-revised` in toolshed, tokens: direction
`better` (lower in 9 of 16 pairings, higher in 7) with a median 6%
higher. A line that reads "better: +6%" would be wrong to a reader, so
the word and the number shown beside it must come from one quantity.

## Proposed: a Prediction says how big, and Auspex says how many Tries (the user, 2026-12-08)

The user, rewriting the Predictions text, on what a Prediction is good
for: a modest record of who proposes changes well; a good statement of
what a new Configuration is for; and, most of all, the case for making
enough Tries to settle a hypothesis. For the last, either the author
names the number of Tries or Auspex estimates it. Proposed: neither
alone.

- **The author cannot name the number.** It depends on how big the
  difference is and how much the agent varies, and a guess runs low.
- **Auspex cannot estimate it alone.** Before any Try there is no size
  to estimate from. After a few there is one, a rough one, and "run
  until it confirms" is a look taken again and again: each is another
  chance at p < 0.05 by luck.

**Proposed, not built:**

- **A Prediction's change may say how big.** In the terms of the
  pairings tally: of one Try of each, set side by side, how often this
  Configuration's is the better ("3 times in 4"). Optional; a change
  with only `more` or `less` is as now.
- **Auspex computes the Tries a side that size needs** to be confirmed
  with a stated chance, for the comparison it already makes
  (Mann–Whitney). By Noether's approximation, two-sided 0.05 and an 80%
  chance, equal sides: n = 1.31 / (p − 0.5)², so about 8 a side at 9 in
  10, about 21 at 3 in 4, about 130 at 6 in 10. It assumes few ties;
  near the ceiling more are needed, which `Tries.MinP` over the values
  already measures for "cannot confirm".
- **The Prediction keeps that number as its plan,** and its outcome is
  read at that number. So the count was written before the Tries, as
  the Prediction was, and stopping when a result looks good is visible.
- **Once there are Tries, the page says the rate seen beside the rate
  expected.** A description; it sets no new target.

**What it changes:** how many Tries are wanted stops being one number
for the Exam. The user, the same day: an Exam-wide count had seemed
wrong before, and this is why; sometimes one thing needs more
repetitions. So `tries` in `exam.json` becomes the least any
Configuration gets, and a Configuration with a planned Prediction wants
what the plan says (it and what it is measured against). `Bank.Missing`
reads that.

**To settle before building:** the field's name and form (a rate, or
the words); the chance to aim for (80% is convention, not Auspex's);
whether the plan is per change or per Prediction when its changes ask
for different counts; whether the side measured against must match the
count or may stay smaller (unequal sides need more in total); and
whether a cost is said beside the count (Auspex has the tokens of the
Tries made, and no prices).

**A plan must not let later Tries reopen it** (the user's case, the
same day). Prediction foo says A is better than B, and each has 8
Tries. Prediction bar says A is better than C and plans 40 a side, so A
comes to have 40. Read on every Try, foo is then 40 against 8: a fair
comparison in itself (A's further Tries were made for bar, not for how
foo was going), and still a second reading of foo that can turn a
settled outcome over with no new Try of B.

- **A Prediction with a plan is read on the first n Tries of each
  side, by Try number,** and stays there. foo keeps A's 1 to 8 against
  B's 1 to 8.
- **Two answers for one pair may then stand side by side:** foo's at 8
  a side, and the table's and `compare`'s on every Try, 40 against 8.
  The Prediction says so ("settled at 8 a side; A has 32 more since").
- **bar reads A's first 8 again,** which foo has read. That is what
  sharing a baseline is, and it makes the two Predictions lean
  together: weak Tries of A flatter B and C both. More Tries of A
  lessen it.
- **A Prediction with no size has no plan** and reads every Try as
  now, so it moves whenever either side gains Tries. It does today.

To settle with the rest: what the first n are when some of them are
Stale or lost (the first n that count, or the Prediction waits).

**On the page** (the working layout): a Prediction's outcome and its
evidence are one column, and under them a line says what each side has
and whether it is enough ("qwen-revised 4 runs · qwen 4 runs: too few
to confirm"). With a plan that line reads against it.

## The first Exam written outside the repository (the user, 2026-12-10)

`camunda-skills`, written by an agent in a root of its own, and read by
the user on the pages built on 2026-12-09. The agent's own notes are
`auspex_issues.md` in that root; what is taken from them is below the
user's.

### As the user read its pages

- **An Exam's description was a wall of text** saying what the agent
  had lately changed in the Exam, where it should say in a sentence or
  two what the Exam exists to find out. Wanted: writing guidance for a
  description. Built: in the skill and `docs/configuration.md`.
- **The pair a Prediction is about is hard to find.** The Predictions
  themselves are the most visible thing in the section, and the two
  Configurations each compares are not. Built: the pair heads the
  Prediction, as a link to their comparison, with the Scenario.
- **"1 of 2 changes supported" reads wrongly:** as "the data supports
  1 of 2 of the changes you propose to make", when it means 1 of the 2
  changes predicted. Built: "1 of 2 predicted changes confirmed".
- **A Prediction's name is nowhere on the page.** An agent names it in
  conversation (`skills-user`), which is fine, and the reader has to
  guess which one is meant. Built: the name is beside the pair.
- **A Prediction's text held its rationale too,** which made it hard to
  read. Wanted: authoring guidance that a Prediction's statement reads
  as the end of a sentence that begins "I predict that…", with the
  reasons kept in each change's `because`. Built: in the same two.
- **The sentence explaining each role makes the list of Checks hard to
  read.** Built: the heading is the role alone ("Correctness",
  "Quality"), and what it decides is the heading's title.

### A comparison names every confirmed measure (built)

From the agent's item 9. `compare camunda-skills skills`, 12 Tries a
side, answers `same` on correctness Checks held and counts 5 confirmed
differences of 10, all of them cost (tokens, duration, tool calls). The
Exam's finding is in the same answer under `by_check`: `missing-amount`,
a quality Check, held in 8 of 12 against 0 of 12, p = 0.0007,
confirmed. So the top of the answer, and the Exam page's row, read as
"changes nothing and costs more".

- **The sentence names every confirmed measure** after its reading of
  correctness: "Confirmed: `missing-amount` better in as-a-user-asks;
  tokens and duration worse in both."
- **`confirmed_differences` counts the per-Check measures too.** What
  a field means changes, so the schema numbers go up.
- **The verdict stays on correctness.** A quality Check is preferred,
  not required. And this Exam then counts 24 measures at p < 0.05 each,
  where it counted 10: more of them will be confirmed by luck, which is
  why they are named and do not move the verdict.

### A Check is read across Scenarios; a Scenario is still not compared with another

From the agent's item 6, which the user had raised. The Exam's question
is how the skills' effect differs between two phrasings of one task,
each a Scenario:

    as-camunda-asks   missing-amount   skills 12/12   bare 12/12   unclear
    as-a-user-asks    missing-amount   skills  8/12   bare  0/12   better

- **Built: a line for each Check saying where it was confirmed
  and where it was not** (`findings`; on the Comparison page under the
  facts, when more than one Scenario was compared), as "better here, worse there" says for
  correctness Checks held. It stays inside the rule that nothing is
  compared along Scenarios.
- **Not built, and noted as the case that raised it: one Configuration
  compared with itself in another Scenario** (bare, 12/12 under
  Camunda's prompt and 0/12 under a user's, is the prompt's own
  effect). It means something only where two Scenarios share a Fixture
  and Checks. The phrasing cannot be a Configuration today, since a
  vendor's agent is handed the Stage's prompt and no template.
- **Neither tests the interaction.** Confirmed in one Scenario and not
  in the other is two results side by side, and does not confirm that
  the Scenarios differ.
- 12/12 against 12/12 reads "unclear": Auspex has no word for "no
  difference seen", which is also why a Prediction cannot say "no
  change" (the agent's item 5).

### A Try's Stages, as the user read them (2026-12-10)

The user had talked over a second Stage with the agent, took the Exam
to have two, and read a Try's page as showing only the first. Each
Scenario has one Stage, so each Try has one; the page gave no sign of
that.

- **Built: the Try page says which Scenario it ran in and how many
  Stages a Try has there** ("the only stage" over a Try of one).
- **Not built: the Exam page's list of Stages is to be laid out again,** so that
  two Scenarios of one Stage each do not read as an Exam of two
  Stages.
- **A step that is open no longer repeats its first line** (the folded
  row's preview is hidden while the step is open; a tool call's
  command likewise). In the stylesheet, not yet seen in a browser.

### A follow-up turn for a vendor's agent (known, not designed)

Why the second Stage never landed, and the agent's item 11. Every one
of 48 Tries ended by offering to deploy and waiting for a yes, and the
Exam had nobody to give it. A Stage through Harbor starts a fresh
conversation, so a second Stage has no offer to answer, and an answer
sheet is refused beside a vendor's agent (the oracle runs on nb only).
A chained Exam keeps the workspace between Stages and not the
conversation. The way round is the docs': put the answer in the prompt,
which changes the question from "would it check its own work" to "does
it, once allowed".

Known for some time (the user, the same day), and when last looked at
there was no way to do it. It needs one of:

- **a bridge over ACP that goes both ways,** so Auspex can speak to
  the harness during a Stage as it speaks to nb;
- **a way to hand the harness a made-up history and have it resume
  from there.**

### Friction on the Configuration page, as the user read it (2026-12-10)

- **A line was a link over its whole row,** where every other page
  makes the words the link. Built: the row is plain, and under it is a
  row the full width of the table with a link to every Try the line
  was seen in, each opening the transcript at the step first flagged
  (`friction-rollup/2`, `places`). So "5 of 12" opens the five.
- **"Flagged steps per try" sat at the foot of the list** and read as
  one more line of friction. Built: it is a line over the table.
- **A reader's labels were shown as their names** (`workaround`,
  `fixed-own-work`). Built: in words, as the rules' labels are.
- **How it holds up with many Tries. Not built.** A line is one thing
  that happened (a label and its detail) in one Scenario, so the list
  does not grow with the Tries; it grows with the distinct details,
  and a detail is often a command as the agent typed it, so each one
  seen in a single Try is a line of its own, with no limit. Proposed:
  the lines seen in two Tries or more are shown, most Tries first, and
  those seen in one are folded under a count.

### From the agent's notes, done and not (2026-12-10)

Done: `grade`'s `--value` (its item 8); in the docs and the skill, an
Exam goes in a root of your own (1), the checkout is `/app` through
Harbor (3), a script is any executable and a Check takes `why` (8), a
Stage ends at the agent's first stop (11), one Practice Try on the real
model in each Scenario read whole before the counted run (12), the
agent may start before a service is ready and how to keep a Try whose
service never answered out of the numbers (10, 13), files under
`services/` need read permission for others (13).

Not done, each confirmed against the code:

- **A fixture says when a service is ready** (10, 13), the most useful
  of them. Where the wait can run for a vendor's agent is to be looked
  at in Harbor first.
- **`tool_args` by kind** (`shell`, `read`, `skill`), so one Check
  works across agents (4). `Ingest.Kinds` already sorts the calls.
- **`setup` for a new root without the wizard** (1).
- **Compiled service files made readable at compile time** (13): it
  may change a start's hash on a machine where they were not.
- **A Prediction of "no change"** (5), with Prediction sizes.
- **A Check on what came of a call** (14): better answered by evidence
  from the service (`image.collect`) than by a call-then-result
  built-in.
- **Friction that says whose fault a repair was** (15): changes the
  reader's pinned instructions and `friction/3`.
