---
type: plan
title: A simulated user behind an ask-the-user tool: the surface
created: 2026-12-27
status: the surface is agreed in outline (the user, 2026-12-27); how a reply is composed is deliberately not designed; nothing built. Rewritten the same day around three seams, replacing a first version that designed the feature top to bottom on today's answer sheet. Work is on branch `ask-tool` in nb and here
---

# A simulated user behind an ask-the-user tool: the surface

## What this is

An agent under an Exam sometimes needs a person: a fact only the user has, a choice
only the user can make. Today nb's oracle plays that person, for nb only, by answering
an agent that ends its turn with a question. We want a simulated user that any agent
can reach by calling a tool, and we want room to try very different ways of being that
user.

So this plan settles only the surface: where the parts meet, and what each may know of
the other. It does not say how a reply is composed. That is left open on purpose (the
user, 2026-12-27):

- today's structure (the answer sheet, the selector, the reveal rules) is not a frame
  to be adjusted. It is one way of composing a reply, and it sits behind the surface
  like any other;
- the feature is not designed top to bottom in one go. Much is not known, and what the
  surface is for is cheap experiments behind it.

## Words

- **The simulated user**, or the user: whatever answers. The surface does not say
  whether it looks up a file, calls a model or both.
- **The user's material**: what a simulated user is given so that it is this user and
  not another. Opaque to everything but the user. A working name: "bank" is taken (the
  Bank holds kept Tries), and "answer sheet" names today's format.
- **The host**: what runs the conversation and starts the user for it. Auspex for a
  Try; nb when it runs alone.

## The three seams

**1. Agent to user.** The agent puts a question in plain language and gets a reply in
plain language. Nothing about how the user knows things crosses: no ids, no verdicts,
no sign of whether a rule or a model answered. ATIF's `elicitation` action (`question`,
optionally `choices`) is this seam and no more, and is what the call is in a
trajectory wherever we write or read one.

What the agent is told about the tool (its name, its description, any line in the
prompt) is part of what a Try ran as.

**2. Host to user.** The host starts a user for a conversation and hands it its
material without opening it. The host has three duties and no others:

- the material never reaches the agent or its container, except as replies;
- what the user was is recorded with the Try: which kind of user, its version, a hash
  of the material, its settings;
- the user lives exactly as long as its memory should ("Calls made", below).

**3. User to reader.** What was asked and what was replied, in order. That is already
in the agent's own trajectory, as each call and its result, so grading needs nothing
else from the user. Whatever a user wants to say about why it replied as it did is its
own detail, in its own words, carried beside the exchange as ATIF carries an
extension. A reader that does not know it ignores it, and nothing in Auspex's grading
may depend on it.

## What is inside, and open

Everything else. In particular, none of these is part of the surface, and any of them
may change or go:

- the material's format (today, nb's answer sheet);
- whether a model is called, and what it is asked (today, the selector);
- when a held fact is given (today, `limit`, `brief`, `mentions`, `after`, `once`; the
  gaps in `learnings/respondent-disclosure.md`);
- what the user says when it has nothing to say, and whether there is a limit on
  questions;
- where the user runs and how the agent's call reaches it.

One use of the surface follows: an experiment is another user behind the same seams.
The first user built should be crude, to test the seams and not the user.

## Calls made (the user, 2026-12-27)

- **The halt of 2026-12-17 is lifted.** The spike it asked for is
  `learnings/respondent-disclosure.md`.
- **Three seams, as above.**
- **Built against Atif.Net (ATIF v2), on a branch**: `ask-tool`, from master, in nb
  and here. No ATIF v1 path is added. Where ATIF has a canonical form it is adopted,
  which is seam 1's `elicitation`.
- **One simulated user a Scenario, period.** The user is part of where a Try runs, as
  the Fixture is. A Stage that needs another user is another Scenario. An Exam of ten
  interviews is ten Scenarios, or one Scenario whose user knows all ten subjects. A
  Stage-level user can be added later without breaking an Exam; taking one away could
  not be.
- **The user's memory goes with the workspace.** The user starts afresh wherever the
  workspace does: at each Stage of an independent Exam, once a Try in a chained one. A
  user that remembers what it said to an agent that does not remember asking is wrong.
- **A question the user cannot answer does not end the Try.** The agent gets a reply
  saying so and goes on. (Agreed before the rewrite; it holds at the surface, since a
  tool in a vendor's harness cannot end a run. What the reply says is inside.)
- **Grading names its facts in the Exam** (the user's lean, 2026-12-27, open to
  argument; Claude agrees). A Check says which fact the agent should have drawn out or
  used, by a canary where the fact has a literal value and by a decider Check where it
  does not. No Check reaches into the user's material or its detail. This is what lets
  seam 3 be the trajectory alone, and it can ask more than "was it said": a canary in
  the workspace shows the fact was used.
  - The cost is drift between the Exam's facts and the material. A guard that keeps
    the material opaque (Claude's proposal): validation searches the material's bytes
    for each canary and refuses an Exam that names one the material does not hold. It
    fails for a user that paraphrases; those Checks are then deciders.

## What this changes that exists

Said so that it is not a surprise later; none of it is designed here.

- `exam.json` names a sheet on a Stage today (`exams/gate-oracle`, `exams/oracle-change`;
  each of their sheets already belongs to one Scenario of one Stage). A user a
  Scenario moves that, with a minor version and a `CHANGELOG.md` entry.
- `oracle_hit`, `oracle_turns` and `oracle_misses` read today's internals (entry ids,
  nb's ending). Under the lean above they are not carried to the tool; what replaces
  them is canaries, deciders and counts of `ask` calls.
- nb's in-process oracle is the only route that leaves the prompt under test
  untouched. Whether it becomes seam 1 over another transport ("the agent's turn
  ended; the user replies or is silent") or stays as it is: either way (the user,
  2026-12-27), so not decided and not in the way.

## Not known

- Whether a tool is asked as a prose question is: how often, about what, when. The
  Exam of 2026-12-17 (todo.md, "Settle way 3 first") measures it on nb, and a vendor's
  agent in a real Exam waits for it.
- What Harbor's conversion leaves of an MCP tool's call for each vendor's agent, which
  seam 3 leans on.
- In a chained Exam the workspace is kept from Stage to Stage (`docs/configuration.md`);
  whether the agent's conversation is too was not checked. If it is not, a user that
  remembers meets an agent that only half does.
- Whether the user's detail (seam 3) is wanted by a person reading a Try, and so by
  the viewer, though grading may not use it.
- Every question about how a reply is composed.

## Next, and no further

1. Write seam 2 down as far as a host needs it: what starting a user takes and what is
   recorded of it. A page, not code.
2. One crude user behind the seams, on nb with Mock or a local model: enough to see a
   question go in, a reply come out, the call in the trajectory as an `elicitation`,
   and a canary Check pass on it.
3. Then choose what to try: the Exam of 2026-12-17, or a first experiment on how a
   reply is composed.

## The first slice, as run (Claude, 2026-12-27)

Step 2 of "Next" was done before step 1, with the user's agreement: a page on seam 2
is guesswork until a user exists. It is `exams/ask-crude` on branch `ask-tool` here
(worktree `.claude/worktrees/ask-tool`), uncommitted. nb is unchanged.

- **The crude user** is `exams/ask-crude/user/crude_user.py`: an MCP server on stdio
  with one tool, about sixty lines of Python and no model. Its material is lines of
  `needle => reply`; a question holding a needle gets that reply, any other gets "I
  can't answer that." It keeps no memory.
- **Run:** nb on Mock, scripted to call the tool (`MOCK:tool=ask_user …`), two Stages,
  one answered and one not. Both end `ok`. `auspex run` and `grade`: 4 of 4 Checks
  held. The canary is `result_matches` on the reply, an existing Check; with the wrong
  canary it fails, saying none of the tool's results matches.

What it showed:

1. **Seam 1 needed nothing from nb.** A user that is an MCP server is reached by
   `mcp +ask` in the program. So the same user would serve any agent that takes an MCP
   server, and the tool is not nb's to define.
2. **Seam 3 holds for grading.** The question and the reply are in nb's ATIF v2
   trajectory as the call and its output, and the existing Checks read them.
3. **The call is not an `elicitation` in the trajectory, and nb cannot know it is
   one.** nb writes no canonical action for any tool today, and an MCP tool does not
   say what kind it is. Auspex reports the two calls as "unmapped": `Ingest.Kinds` has
   no kind for `ask_user`. So the kind is the reader's to assign by name, as it is for
   `AskUserQuestion`, unless a way is found for the user's server to declare it.
4. **Auspex has no seam 2.** A runner script (`runner.sh`) stood in: it writes nb's
   MCP manifest outside the checkout and starts nb with it. That gap is exact:
   - changing the material made no new Try ("nothing to make"). The material is not
     in any hash, so the second duty of seam 2 is unmet;
   - nothing but the script's care keeps the material's path from the agent;
   - the user's life is nb's process, which happens to be a Stage. That matches "afresh
     at each Stage" by accident, and a chained Exam would need more.
5. **Mock sends an unknown tool its argument as `input`**, so the crude user reads
   `question` or `input`. A wart of the test, not of the surface.

Not shown: a canary in the workspace (Mock does nothing with a reply; it needs a real
model), any vendor's agent, memory.

### A real model (Claude, 2026-12-27)

`exams/ask-model`: the same crude user, nb on the local coder model
(`qwen3-coder-next`), one Stage. The task is a file that needs the deployment region;
the prompt says nothing about asking, and the tool's description is the only word of
it. Three Tries, bare.

- All three asked, once each, and wrote the region the user gave: the canary was in
  the reply and in `deploy.conf`. Two asked first thing; one listed the directory and
  read the README before asking.
- The questions were the model's own words ("What region should we deploy to?", and
  once with examples of regions), and the crude user's needle still matched.
- Auspex counts the call as "unmapped", as in the slice.

Three Tries of one easy task on one model: it shows the path works with a model
choosing to ask, and says nothing about how often a model asks, or whether a tool is
asked as prose is. The fact was plainly missing and the tool plainly offered.

Since then: seam 2 is written up in `plans/ask-tool-seam-2.md`, with what the user
settled on it the same day (a bare Try gets a simulated user; Harbor is not made
mandatory). It also holds the run of the user as a Fixture's
service through Harbor (`exams/ask-service`).

## Where it stands, end of 2026-12-27

Seam 1 and seam 3 held in every run. Seam 2 is worked through in
`plans/ask-tool-seam-2.md`, "Where seam 2 stands": one Fixture and one small carrier
give a simulated user on both routes, with memory that lasts as long as the
workspace. The user behind it is still the crude one.

Open, and the user's to choose between:

1. Where the material lives: the Fixture, as in every run so far, or handed in by the
   Exam.
2. The Exam of 2026-12-17, a tool against prose, which a vendor's agent waits on.
3. The first experiment on how a reply is composed.

## A tool against prose, as run (2026-12-27)

`exams/ask-surface`, read in its `reading.md`: one local model, 20 Tries. It asks in
the same places on either surface and about three times as often with the tool; the
gap is outright guessing, not placeholders.

**The user's reading (2026-12-27):** the tool approach looks promising, with a modest
caveat: whoever builds an Exam may want to direct questions to the tool in so many
words, so that an instruction like "verify this with the user before continuing"
does not end the Stage in prose.

What the run has on that caveat, and no more: with the tool and no word about it,
one Stage of 25 stopped on a prose question with nothing written; told to use the
tool, none did. No Stage's prompt told the agent to check with the user, so the
case the caveat is about was not run.

## The simulator need not be perfect (the user, 2026-12-27)

On the info dump (a sweeping question that gets everything): the user's call is to
penalise it in grading, with quality Checks on the agent's questions, and not to
make the simulator proof against it. A simulator is still wanted, and kept
working, to reward agents that ask good questions; it "doesn't need to be perfect,
because we have other levers to reward good behavior". The Checks are a todo
(`project/todo.md`, "Exemplar quality Checks against the over-broad question").
A first look at three ways a reply could be composed is in `bench/ask-users`.

## What the simulator is tuned for (the user, 2026-12-27)

"Optimize the oracle for recall and let the quality checks handle precision.
Cooperate by default." And, the same day: the bar is no longer to catch and punish
bad agents; it is that good agents (who ask good follow-ups, look before asking so
the user has less to do, ask what the Exam's author did not think to include) are
not punished. "We don't even have to make sure they're rewarded."

Read by Claude as: when in doubt the user answers; a reply that gives a little too
much is a smaller fault than one that withholds what a fair question earned; and
giving too much is for a Check to price, not for the user to prevent. What must
still not happen is a reply that says something false, since that punishes every
agent that trusts it.

## How a reply is composed: adequate for now (the user, 2026-12-27)

"I am inclined to leave this and move forward. The current strategy seems
adequate." Read by Claude as the last one tried: a model picks the entries that
bear on the question, a second call writes the reply from only those, and a rule
stops a value that is in neither the entries nor the question
(`bench/ask-users`, `render`). Not a final design; which model picks is a todo.

## Read with

`learnings/respondent-disclosure.md` (the spike); `learnings/user-simulation.md` (what
the field does); todo.md, "Watch: an answer sheet on a vendor agent";
`plans/oracle-in-proctor.md` (the oracle as built). `plans/oracle-as-a-tool.md` is
another session's draft of the same change: read for how the parts might meet, not as
how to build (the user, 2026-12-27).

## The writer: tuning stopped (2026-12-28)

The user, 2026-12-28: "stop tuning, i think we're in an acceptable place". Where it stopped: two passes, the local
model picks entries and `claude-haiku-5-5` writes the reply from those entries alone (the user asked for Haiku or
Sonnet as writer the same day), with the "leave nothing out" prompt and an allowance of 2000 tokens. All of it is in
`bench/ask-users` and its README; a lead-in before entries sent word for word was tried and dropped.

Not done, and nobody has asked for it: the Fixture `ask-surface-2` still has the brief prompt and the local writer.
A Haiku writer makes every Try with a simulated user a paid one, and through Harbor the user's service has no way
to reach a model yet.

## The user's tool is declared, not named by convention (2026-12-28)

Seam 3 had a provisional rule: a tool called `user` on a server called `ask` is the simulated user's. Read on
2026-12-28: ATIF v2 has a kind for this (`elicitation`) and keeps which MCP server a call went to beside it; no
other eval framework looked at has a naming convention to adopt, and Codex's trajectory does not even keep the
server's name. So the name is no longer Auspex's to know. The Fixture declares the tool (`image.ask`: server and
tool), each Try keeps that declaration in its Stage's manifest, and a call is kind `ask` when its name is one the
declaration gives rise to. `Run/Ingest.cs` holds no name for it. The declaration is not part of the Fixture's
identity, so adding it to the five Fixtures staled nothing.

A Try made before this keeps no declaration: its calls to the user read as `mcp` (Claude Code, Qwen Code) or as
unmapped (nb, Codex) in the Try list and in `read`. That is every Try of the earlier spike Exams. Their Checks
ask by the tool's name or the reply's text, so no verdict moved.

Writing the kind into the stored trajectory is a separate task, pinned in `project/todo.md`.

## The clean-up, and the old oracle removed (2026-12-28)

The user, 2026-12-28: "yes, go ahead with the clean-up, including removing the old oracle".

**Out of Auspex.** A Stage's `oracle` and the Exam's `oracle` block (both now refused, with what replaces them);
the Checks `oracle_hit`, `oracle_turns`, `oracle_misses`; the endings `oracle_miss` and `oracle_budget`; nb's
directives prepended on a bare Try; Harbor's simulated user (`Harbor/oracle_user.py`), its ACP bridge in the image,
and the one-task path a Try with a sheet took through Harbor (`HarborCompile.Plain`, `Runner.RunAgentTask`, the
bridged ingest, regrade's plain case); the manifest's `oracle`, the trailer's `oracle_turns`, a user turn's sheet
keys; the viewer's words for an oracle's turn and ending; `exams/gate-oracle`, `exams/oracle-change`, and their
tests. A Stage's identity is now its id and prompt; a Stage that had no sheet hashes as it did.

**Out of the branch's own scaffolding.** The address trial (`image.user`, `HarborCompile.UserManifest`), which the
carrier replaced. The spike Exams `ask-crude`, `ask-model`, `ask-service`, `ask-shim`, `ask-shim-bare`,
`ask-shim-bare-chained`, `ask-shim-chained` and the Fixtures `asked` and `asked-stdio`: what they showed is written
above and in `ask-tool-seam-2.md`, and the files are in this branch's history before this commit. Their practice
Tries are still in this machine's bank, read by nothing.

**Kept.** `fixtures/asked-model` as the worked user, with `ask-model-harbor` and `ask-model-bare` ($0 on Mock),
`ask-model-cc` and `ask-model-vendors` (paid looks), `ask-surface` and `ask-surface-2` (the counted comparisons,
with the crude user their own Fixtures hold), and `bench/ask-users`.

**Written for authors.** `docs/simulated-user.md`; the `auspex-exam` skill no longer says an answer sheet is nb
only.

**What this costs.** Tries of a Stage with an answer sheet cannot be read by this Auspex: their Exam no longer
loads. On this machine that is `gate-oracle` and `oracle-change`, both deleted here, and one Exam outside the
repository, `/srv/aiwork/exams/grillme` (34 Tries, every Stage with a sheet), which stops loading when this branch
is what `auspex` runs. Not decided: whether grillme is rewritten onto a simulated user.

**nb.** The oracle is removed from nb on nb's own branch `ask-tool`, by a subagent's work reviewed here; see that
branch's commit. An nb with no `oracle` directive and this Auspex go together: an older Auspex prepends the
directive for a Stage with a sheet, and the newer nb refuses it.
