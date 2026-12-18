---
type: plan
title: Staging Tries — exploring a Configuration before anything is predicted
created: 2026-12-17
status: written up from a discussion with the user, 2026-12-17. Not agreed. Nothing built
---

# Staging Tries

Takes up the question deferred in `project/todo.md`, "Predictions get
forgotten before a first run": how Auspex should encourage people and
agents to stage their Tries, steering toward good practice without
asking for bookkeeping that buys nothing.

## The two pulls

Auspex has to be rigorous, because agents are stochastic and statistics
are the tool for that. Its users are PMs and developers who have
forgotten their statistics course and are not used to working from a
hypothesis. Much of what a person does with it is not a test of
anything:

- "We have never run on Codex. Does this even work on Codex?"
- "We have never turned thinking off. Are the results reasonable without
  it?"
- "What if Qwen had web search? Would it behave differently?"

These are not lapses in rigor. Science calls them exploratory work and
calls the other kind confirmatory. The fault is passing one off as the
other: reporting the Tries that suggested an idea as the evidence for
it.

So the rule this plan builds toward is **gate the claim, never the
entry.** Anyone may run anything with no theory. What needs a Prediction
is the word "predicted". Auspex mostly has the gate already (a result
with no Prediction is reported as found; a Prediction written after its
Tries is `post hoc`). What it lacks is the entry.

## What exploring is

Not "one more Try". It is a new Configuration, and a question with a
large answer. What the person does next is always the same two things:
skim the Checks for the one every Try failed, which answers the question
at once, and then read the traces to get the grain of the run.

That gives an exploring run a shape of its own:

- **Only the new Configuration runs.** The baseline's Tries are in the
  Bank already.
- **Two or three Tries.** The aim is to see which Checks come out the
  same on every Try, not to confirm a difference. Counts that are all or
  nothing need no test: three failures of three, beside a baseline that
  never fails, reads by itself.
- **They are counted Tries.** Practice does not fit, since a
  Configuration that turns out well would have its first Tries thrown
  away.
- **It needs a question and a number of Tries, both said before the
  run.** Not a Prediction. "Does it work on Codex, three Tries" is
  enough.

## What it has today

| stage | what it answers | what Auspex has |
|---|---|---|
| Practice | does the plumbing work; what does one Try look like | built (`run --practice`) |
| exploring | does this Configuration work at all; what does it do | no home |
| a baseline spread | how do the Configurations we have stand | runs, but the skill asks a Prediction for each |
| a change with a Prediction | did it change what I said it would | built |

Three things stand in the way of the second and third rows:

1. **`tries` is one number for the Exam.** `run --configuration <new>`
   makes as many Tries of it as every other Configuration has, and no
   flag asks for fewer.
2. **The skill asks for a Prediction for every Configuration before any
   counted run, "a first run included"** (`skills/auspex-exam`, "Prove
   it before anyone pays", step 5). The user narrowed that on
   2026-12-17: a baseline and an ad hoc question need none.
3. **The page for it is the comparison.** With two Tries a side it can
   only say "too few", which is true and is not what was asked.

## The first reading

The order a person reads an exploring run in, and where each answer is
now:

1. **Did it run?** Lost and failed Tries, with their reasons: `auspex
   tries`.
2. **Did the change take?** Did the agent ever call search; are there no
   thinking tokens. Without this, "no difference" may mean the change
   never happened. Auspex cannot know this in general. It is a Check the
   author writes with the Configuration, as an observation: a Try in
   which Qwen had search and never used it is still a Try of that
   Configuration, so it is not an `integrity` Check.
3. **Which Checks came out the same on every Try, and differently from
   the baseline?** The counts are in the report. Nothing puts these
   Checks first.
4. **The traces:** `auspex read`, `auspex grep`.

The three questions above want different steps. Codex is answered at 1
or 3. Thinking off is a question of the floor, read from correctness.
Web search is about behaviour, so observations and tool calls answer it
and correctness may not move.

What may be built from this is one answer that gives the four in order
for one Configuration, with no statistic on it, as JSON under a schema
name and as a page that formats it (the model before the viewer). It is
not designed here; "Trying it" says why.

## What becomes of the Tries

When an exploring run looks good, the person wants to go on and test it.
Going on only when the start looked good biases the count a little.

- **As built:** the Prediction written then is `post hoc`, and the
  report says how many Tries had been made before it. That is honest and
  costs nothing.
- **The cleaner form:** the Prediction is read only on Tries made after
  it was written, and the earlier ones are said to be left out of it. A
  comparison still reads them all. This is "time as the hold-out", which
  `project/plans/audit.md` leaves out as too dear; here it costs the two
  or three exploring Tries. It needs the Exam to want a full set of
  Tries after the Prediction, which `tries` cannot say now.

Recommended: stay with the first until exploring runs are being made,
then decide on the second with real cases.

## A run that cannot answer

"Run until it comes out" is real, and so is burning tokens for no
reason. Telling waste from exploring by what the person meant is not
possible, and this plan does not try. Two things can be said before a
Try is paid for, from numbers Auspex already has:

- **Too few to confirm.** The least p a comparison of n against m can
  give (`Tries.MinP`): three against three never goes under 0.1. `run`
  says this from the Exam's `tries` already, and the report says it
  afterwards from the Tries as they fell (`too_few`). What is missing
  is saying it for the run being asked for: one Configuration, fewer
  Tries than `tries`.
- **Nothing left to gain.** A baseline that holds every correctness
  Check on every Try can only be matched or done worse than.

Neither stops the run. An exploring run is too few to confirm by design,
so the sentence has to say what the run can show (which Checks every Try
holds or fails), not only what it cannot.

For Tries added after a look: decide the number before the run, as the
skill says now, and leave the rest to the audit, which already lists
"Tries added after a look".

## A Check that was wrong

Out of the same discussion, and the same rule (routine, not restraint).
A judge marks a sound answer down for a cosmetic mismatch; the author
sees it in a Try and fixes the Check. That is repairing an instrument.
The skill gives it two answers: "the check is the suspect before the
agent is", and under "Fishing is not a finding", that changing what
decides right and wrong after the results "to move a comparison" is a
fault. Nobody can audit a motive, their own included.

The bias is not in the edit. It is in which verdicts were opened: the
one that surprised. Failures that were expected, passes that were wrong
and verdicts the fix newly turns over are not read. The routine that
answers it:

1. Say the fix as a rule about answers ("a difference in formatting does
   not matter"), not about one Try.
2. Try it over every Try with `auspex check` and read what would move,
   on every Configuration.
3. Open a few that did not move: some that passed, and some failures
   that were expected.
4. Keep the answer that was defended as a case the Check must get right.

Steps 2 and 3 are what "A struggle no Check asks about" already does for
a new Check. This asks the same of a correctness Check that is changed.
Whether `check` can show what would move against the kept grade is not
known; the trial finds out. This overlaps `audit.md`, "The advice that
moves", and the two are edited together.

## Trying it, before anything is designed

By hand first, with the commands there are, on the user's own three
questions.

1. One of the three on Qwen on imp, which is free: a new Configuration
   of an Exam that has a Bank, three Tries, read in the order above.
   Written down: which of the four answers took more than one command,
   what had to be worked out by hand, and what the report said that did
   not help.
2. A second, of another kind (behaviour where the first was the floor,
   or the other way about).
3. Codex, if the user agrees the cost.

Until a flag asks for fewer Tries, an exploring run is made by stopping
`run` after three, or in a copy of the Exam with `tries` set to 3.

## Steps, in order

1. The trial, cases 1 and 2. No code.
2. The skill, since most of it is advice:
   - step 5 of "Prove it before anyone pays" asks for a Prediction only
     where a change is tested; a baseline spread and an exploring run
     say their question and their number of Tries;
   - a part for exploring: the shape above, the Check that the change
     took, the order of reading;
   - Part 1 asks only what a first Practice Try needs, and leaves
     Configurations, the number of Tries, cost and how current it must
     stay until that Try has been read;
   - the routine for a Check that was wrong, in place of the line about
     moving a comparison.
3. A way to ask for fewer Tries of one Configuration. A flag on `run` is
   the small form; `list` and `coverage` then say "3 of 4" as they do
   now.
4. What the trial showed was missing from the first reading, as an
   answer with a schema name, then its page.
5. `run` saying, for the run asked for, what it can and cannot show
   (it says the first half now, from `tries`).
6. Decide the cleaner form of "What becomes of the Tries".
7. The sweep of `summary.md`, `compare`'s sentences and the skills for
   warnings the viewer has already dropped, done after step 2 so the
   words about few Tries and no Prediction are written once.

## To decide with the user

- Whether exploring gets a name and a capital. "Look" was Practice's
  word until 2026-12-06 and is not free.
- Whether an exploring run is asked for by a flag on `run`, or by
  something the Configuration says.
- Whether the Check that the change took is advice only, or something a
  Configuration can name so the first reading knows which Check it is.
- Whether the routine for a wrong Check belongs here or in `audit.md`.
- Codex in the trial, and its cost.
