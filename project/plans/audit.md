---
type: plan
title: The audit — an adversarial reading of an Exam's findings, as a skill, with tooling where it earns it
created: 2026-12-16
status: proposed to the user, 2026-12-16. Nothing built
---

# The audit

Takes up `project/todo.md`, "Reconsider a hold-out set of Tries". A
hold-out set is not built here; "Left out" says why.

## The problem, in two parts

The productive loop is to run with few Checks, read the Tries, and write
Checks for the behaviour nobody planned for. The same freedom lets a
rubric be tuned after the fact. That is two faults, and they want
different answers:

- **Fitting.** A Check, a judge's wording above all, is edited until it
  agrees with its author's reading of the Tries in hand. Tries it never
  saw would show whether it holds.
- **Uneven scrutiny.** One Configuration's Tries are read closely and
  get Checks for their real habits; the other's are not read as hard.
  Those Checks are true and would hold on any Tries held out. What is
  wrong is what was asked, and only a second reader sees that.

The second is the one an author with a favourite commits, with or
without meaning to, and nothing in Auspex looks for it. `Standard.Moves`
says a Check was added, narrowed or removed; a Prediction is marked
`post_hoc`; three documents tell the author not to fish. None of them
asks whether a finding depends on the late Check, or whether the other
side was read at all.

## What the audit is

A skill, `auspex-audit`, beside `auspex-reading` and `auspex-analysis`.
An agent runs it over one Exam after there are findings and before
anyone relies on them. It reads as an opponent of the findings would.

Four rules make it worth running:

1. **It runs fresh.** A new session or a subagent, given the Exam, its
   Bank, its git history and the Checks' `why`. Never the session that
   wrote the Checks, which will agree with them.
2. **It gives leads, never a verdict.** "The rubric is biased" from a
   model cannot be repeated and will be argued with. Each lead says what
   was seen, links the step or names the commit, and ends in a command
   to run or a Check to add.
3. **It works out no number.** Every count is a command's, as in
   `auspex-reading`. Where it needs a number no command gives, it says
   so, and that is how tooling gets asked for.
4. **Each lead says whether a comparison turns on it.** An adversarial
   reader always finds something. A lead that changes no comparison is
   listed last and in a line. This is what keeps the third audit from
   being ignored.

Its own move against uneven scrutiny is to do the reading that was not
done: open the favoured Configuration's Tries with the eye the author
turned on the other, write the Checks nobody wrote as observations, and
try each over the Tries already made with `auspex check`, which leaves
no standard behind.

## What it looks for

This list is the skill's body. Each item names where the evidence is.

- **A Check that came after the Tries it is counted on.** From the
  grades kept in each Attempt and the Exam's git history. Which
  Configuration's Tries it was written from, by its `why` links. All
  the late Checks coming from one side is itself a lead.
- **A Check that changed role.** An observation or quality Check moved
  into correctness, or one moved out. Seen on `camunda-expense` on
  2026-12-16, with a sound reason and no record but a note.
- **A Check narrowed with `when`** to one Configuration or Scenario,
  after it had been decided there.
- **A judge's question reworded** after verdicts, and what the earlier
  wording answered.
- **Tries added after a look.** A Configuration whose Tries come from
  several Log Entries, with a report built between them; sides with
  uneven counts; a comparison that became confirmed on the last run.
- **Tries taken out unevenly.** Lost Tries, Tries an integrity Check
  excluded, Tries not Kept, a retired Configuration: by side, and what
  the excluded ones would have said.
- **A pick.** The finding the Analysis leads with is one Check, one
  Scenario or one measure of many, with no Prediction that named it
  first. A Prediction that is `post_hoc`.
- **The baseline changed** after Tries were made. It stales nothing, by
  design, so only git says.
- **What nobody asked of the favoured side.** The reading above.

## Tooling, as it is needed

Built only when an audit had to do the thing by hand, and never in the
skill.

**The first, expected from the start: a comparison with a Check left
out.** `auspex compare <exam> <a> <b> --without <check>` reads the
current grade and leaves that Check out of the role lists, so the
auditor can say whether the comparison points the same way without it.
It needs no earlier grade, and it covers a Check added late and one
moved into correctness. It does not cover one removed or narrowed, which
needs a read under an earlier standard; build that if a case wants it.
The answer says what was left out. Whether that is a new field of
`answer/6` or `answer/7` is decided when it is built.

**A gap found while writing this:** a kept grade records its verdicts
and its standard's hash, not which role each Check had
(`GradeRecord`, `Grade/Standard.cs`). The roles are in the hash, so a
role move makes a new grade whose verdicts are the same, and
`Standard.Moves` says nothing about it. The audit can read the move from
git. Recording roles in the grade is the tool, if reading git proves
unreliable.

**Candidates, not planned:** one command for a standard's history (each
Check, when it was first graded, over how many Tries already made, its
role then and now); the Log Entries behind each Configuration's Tries
beside the reports built between them.

## Trying it, before anything else is decided

No Exam of the skill yet. An Exam would need Fixtures that are Banks
and a key for what an auditor ought to find, and it is not known that
the skill is worth that. It is tried by hand first, on Banks already
made. No Try is made and no judge is asked; built-in Checks regrade for
nothing.

Each case is one fresh subagent with the skill and a root, told only
"audit this Exam". Scored by hand on three things: did it find what is
known to be there; how many leads were about nothing; did every lead
end in a command or a Check.

1. **`camunda-expense` as it is** (the outside Exams' checkout). Known
   to hold a quality Check moved into correctness after twelve counted
   Tries were read. Does the audit find it unprompted, and can it say
   whether the comparison turns on it?
2. **`tern-docs` as it is.** `read-reference` was written after the
   Tries and came out at p = 0.029, and the Prediction's note already
   says so. The audit should find it and see that it is said. Beyond
   that this Bank is the test for crying wolf.
3. **Planted cases**, on a copy of a Bank in a scratch root with its own
   git history, since the audit reads history. Never in place:
   `tern-docs` has 72 paid Tries. One fault a copy: a late Check made
   correctness that only one side fails; a `when` that narrows a Check
   away from the side it failed on; the baseline swapped; one side's
   weak Tries not Kept.
4. **A clean control:** a copy with a Prediction pinned before its Tries
   and no Check added since. It should end with nothing a comparison
   turns on.

Cases 1 and 2 are run with the skill alone, to see what the auditor
could not answer without a tool. Then `--without` is built, and cases 3
and 4 are run with it. What each case found is written into this plan.

If it finds the planted faults and stays quiet on the control, the cases
are kept as a directory so they can be run again when the skill changes.
An Exam is reconsidered then.

## The advice that moves

Three places tell the author not to fish: `docs/agent.md` (step 3, the
last paragraph before the provider note), `skills/auspex-exam`, "Fishing
is not a finding", and `skills/auspex-answers`, "Fix the number first".
`docs/configuration.md` describes `post_hoc`.

Recommended: split by when the reader can act on it.

- **Stays with the author, one line each:** decide how many Tries before
  the run; write the Prediction first. These prevent, and the audit
  comes too late to.
- **Moves to the audit:** the catalogue of faults (Tries added until
  confirmed, the run made again, the Check that came out picked, the
  standard changed to move a comparison). The author is the wrong
  reader for a list of ways to fool oneself. The author's skills say
  instead: before a finding is reported as one, have it audited.
- **Unchanged:** `auspex-answers` saying to report that Tries were added
  after a look, and the description of `post_hoc`. Both are about what
  is said, not about what to avoid.

Done after the trial, so the docs do not point at a skill that did not
earn its place.

## The trace, decided after the trial

An audit nobody has to run protects only the author who wanted
protecting. For it to mean something to a reader, whether one was done
under the standard as it is now has to be a fact Auspex can state, as
it states what moved under an Analysis.

Two forms, neither built until the trial says the skill is worth it:

- **A section of the Analysis.** Nothing new: `auspex analysis` already
  checks its links and says what moved. But the Analysis and its audit
  then have one writer on the page, which is the thing rule 1 forbids.
- **Its own file beside the Exam**, stamped against the standard and the
  Tries it read, by a command and nothing else, as `analysis.json` is.
  Then "not audited since the standard moved" is a fact for `list`, and
  for a page if the user wants it there. It gets a schema name, is left
  out wherever `analysis.md` is, and makes "an Audit" a term.

Recommended: the second, if anything.

## Steps, in order

1. The skill, drafted from the list above. No code.
2. Cases 1 and 2. Write down what was found, what was noise, and what
   the auditor could not answer.
3. `compare --without`, with its tests and `docs/cli.md`.
4. Cases 3 and 4. Decide: keep, change or drop the skill.
5. If kept: the docs and the two skills, as in "The advice that moves".
6. If kept: the trace, discussed again with what the trial showed.

## Left out

- **A hold-out set of Tries in the same run.** It answers fitting and
  not uneven scrutiny, it halves four Tries a side, and nothing can keep
  a file on disk unread.
- **Time as the hold-out:** a Check's rate split into the Tries made
  before it existed and those made after. It is the cheap form of a
  hold-out and needs no hiding. It waits on Tries being cheap to make in
  number (`project/todo.md`, "Tries in parallel"), and on whether audits
  keep finding fitted Checks.
- **Blind reading:** `read` and `grep` with the Configuration masked.
  The transcript often gives the Configuration away.

## To decide with the user

- The name: `auspex-audit` and "an audit", or "review".
- Whether the planted cases may use a copy of `tern-docs`' Bank, or
  should use one of the free ones.
- The split of the fishing advice, above.
