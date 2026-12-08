---
type: plan
title: Reading the Bank — tools for an agent that explores Tries, and the Exam that measures them
created: 2026-12-07
status: draft from one conversation (the user and Claude, 2026-12-07); the order of work is the user's; nothing built; eight decisions open (end of file)
---

# Reading the Bank

## Why

It is hard to see how a frontier model goes about using a product
surface. Outcome Checks say whether it got there and friction says
where it paid; neither says what it tried, in what order, and what it
did in place of the thing under test (`project/view/off-path.md`).

Two ways to find out were weighed:

- **Auspex characterizes the Tries itself**: a fixed signature for each
  Try against the `surface` block, counted across a Configuration.
- **Auspex gives a capable model better tools to explore the Bank**,
  and the model does the characterizing (the user, 2026-12-07).

The second is the main line. The user's experience: a model is mediocre
at reading a product surface and predicting its own success with it,
and worse at predicting another model's. Given accurate logs it is good
at finding themes that cut across runs and at saying where to lean in
next. A fixed signature also counts only what was thought of in
advance, and `project/view/regimes.md` already says that asking loses
the surprise. So the model proposes the theme and the tools count it;
the signatures become answers to queries.

This is the turn `project/view/direction.md` took in November: the
model writes the account, the tools make it checkable. That note names
what a model cannot do alone. It cannot **count across runs** (it greps
and eyeballs a number) and it cannot **be checked** (nothing ties "most
runs stumbled on X" to evidence). `project/todo.md`, "An event table
per cell, indexed by the surface under test", has the smallest version
of the tools. None of it was built.

## The tools and their Exam are one piece of work

The tools are a product surface for an agent, so they are measured as
any other is: by an Exam. The order (the user, 2026-12-07):

1. **Benchmark raw.** The Exam, with no tools: the Bank's files and
   what a shell has.
2. **Build v1 of the tools from what that shows.**
3. **Benchmark the improvement.**
4. **If it holds, use the stronger tools to find what the next revision
   should be.**

Then 2 to 4 again. The Exam comes before any tool.

## The Exam

### Nothing is hidden

The obvious design is a synthesized Bank with known patterns planted in
it. It is the wrong one. In the user's other work even a small model,
with effort, solves traps and hidden data that a frontier model
synthesized, so a frontier model would find a planted trail under any
tools and the Exam would sit at its ceiling. And concealment is not the
difficulty the tools exist to remove. That difficulty is volume and
mess: counting over many real runs, and being held to the count.

### The Fixture is a real Bank

Tries that were really made: an Exam's Bank, frozen. `auspex publish`
already writes an Exam as a reader needs it (definition, evidence,
`grades/`, the machine's name and paths replaced), so a published root
is the likely `repo/`. `tern-docs` has 72 paid Tries on this machine
and is the first candidate.

Several Banks, each a Scenario, so that tools tuned on one Bank are
caught by the others. Nothing is compared along Scenarios, which is
what is wanted here.

### Countable questions, answered by a reference script

A Stage asks a question of the Bank whose answer is a number or a short
list: "in how many Tries was the docs site read before the first call
to the API?", "which page was fetched in the most Tries and never
followed by an edit?". A reference script computes the answer from the
trajectories. The Check is a script, deterministic, and `correctness`.

**The reference script is written apart from the tools.** If the Check
computed its answer with the query under test, that query would be
right by construction. The script reads the trajectories itself.

The answers sit beside the Fixture's `repo/`, never in it, as every
Fixture's checks do.

### Open themes, graded by replication

A countable question tests counting. It does not test finding what
nobody asked about. There is no ground truth for that, and none is
needed for this much:

- The explorer is given half of a Bank's Tries.
- It states each theme as a query and the rate it expects.
- The Check runs the query on the half the explorer never saw.

A theme that was only a pattern in five logs does not come back. This
is the rule Auspex already has for a Prediction written after its
Tries: found by reading and counted on the same Tries is `post hoc`.

What it does not do:

- **It says a theme is real, not that the important one was found.**
  The friction ledger built by hand in November (kept with the viewer's
  earlier notes, outside this repository) is human ground truth on real
  runs and could score what was missed. It is small.
- **A trivially true theme replicates.** Requiring a theme to differ
  between two Configurations of the Bank narrows this and does not
  close it.

This needs a query the Check can run, which the raw Value does not
have. So it is not part of step 1.

### The Axis is the tools, and its Live Value is none

`tools`, with `raw` Live: the files, `rg`, `jq`, a shell. Every later
Value is compared with it. `direction.md` claims the tools are far
better than `rg`, `awk` or a bare interpreter; this is where that is
held to account.

A later Value carries Auspex at a pinned revision with its skill, as
`agent-onboarding` and `exam-authoring` already give an agent Auspex at
a pin.

Who does the work is a frontier model, since the question is how one
explores. That is paid, so the spend is agreed first.

### Effort is measured beside correctness

If the explorer answers every question under every Value, the tools may
still be worth having: it got there and wasted effort. Tool calls,
tokens, duration and flagged steps are what a Prediction can already
name. The hill may be cost at a correctness ceiling.

The Exam's own `surface` is the tools, so the friction rules sort the
explorer's actions by them and count what it did in their place.

## Step 1: benchmark raw

One Practice Try first, of `raw`, on one Bank, with a handful of
countable questions. It costs one run and answers the question
everything else rests on:

- **Wrong counts, or right ones at great cost**: the tools have a case,
  and the Try shows where: what it grepped for, what it opened whole,
  where a count went wrong.
- **Right and cheap**: the tools have no case to answer on countable
  questions. Stop and think again before building anything.

Which way this goes is not known.

Then the Exam is committed and `raw` is measured with a plain `run`.

## Step 2: v1 of the tools

Decided by step 1, not here. The candidates, from the earlier notes and
smallest first:

1. **One Attempt, readable, with a stable id on every step.**
   `FrictionReader.Render` already renders a trajectory as text with a
   call id per call; nothing offers it to an agent. A Bank's raw
   trajectories do not fit in a context.
2. **A query over actions across the Bank**: every action that touched
   a surface part, ran a command or met an error, with the count by Try
   and the address of each. The event table.
3. **A quote check**: given a step and a quote, whether the quote is
   there, as a judge's evidence is verified.
4. **A skill beside `skills/auspex-answers`**: every number from a
   query, every quote checked, and which part is the agent's own
   reading.

The query before the skill. A capable model asked for themes in five
logs always finds some, and the count is what holds it.

## Step 3: benchmark the improvement

Each new Value gets a Prediction, committed before its Tries: which
Check or which of `tool_calls`, `tokens`, `duration`, `flagged_steps`
moves, and which way. The improvement holds when the Prediction's
outcome says so, on every Scenario and not only the Bank the tools were
shaped on.

## Step 4: the tools find their own next revision

The explorer's Tries are a Bank too. With tools that held in step 3, a
model reads how the explorer used them: where it went round a tool,
what it asked that no tool answered, what it asked again and again.
That is the next revision's list, and step 2 again.

The tools propose here and judge nothing. What they propose is tested
by a Prediction on fresh Tries, graded by reference scripts that owe
the tools nothing.

## Risks

- **Few Tries.** The explorer is expensive and stochastic, and fewer
  than four Tries a side can never confirm (`Tries.MinP`). Each step is
  priced before it is run.
- **Tools tuned to one Bank.** Several Scenarios, and a Bank held back
  from the shaping.
- **A ceiling on `raw`.** Step 1's Practice Try is there to find it
  before anything is built.
- **Questions that favour the tools.** A question written after a tool
  exists tends to be one the tool answers. The questions of step 1 are
  written before any tool, and later ones are added, never swapped in.

## Rules it is built under

- Auspex recommends nothing (`axes.md`, decision 17). Where to lean in
  is the agent's reading and is said to be.
- A model call is the person's agent's, never the viewer's
  (`project/view/loop.md`); what Auspex adds is computed, with no model.
- A new verb answers as JSON with a schema name and number and says
  what its exit codes mean (`remix.md`).
- A step's address, once given to an agent, is stable.

## Open

1. **Whether a published root is the Fixture**, and how large one may
   be (`bank/tern-docs` is 145 MB here; a Fixture's `repo/` is copied
   into every Try).
2. **Which Banks.** `tern-docs` first; `agent-onboarding` and
   `code-change` have Tries on this machine. What of them may be in a
   public repository.
3. **The first questions**, and who writes each reference script.
4. **Who explores**: which agent and model, bare or through Harbor, and
   the spend for step 1.
5. **Whether the tools are verbs of `auspex`** or stand beside it and
   read its files.
6. **What a theme stated as a query looks like**, which fixes much of
   the query's shape before step 2.
7. **Whether the ledger is used for what was missed**, and if so how it
   comes into a Fixture.
8. **The fixed signature per Try.** Set aside, not dropped: the queries
   an agent keeps asking are the ones to promote into the report later
   (`project/todo.md`).
