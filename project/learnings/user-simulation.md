---
type: learnings
title: User simulation — the state of the art, against Auspex's answer sheet
created: 2026-12-16
sources: Harbor v0.28.0 source and docs; nb's reveal rules (../nb/docs/conversation-program-cli.md); CoPref/CoShop (arXiv 2606.30863); BluePen (2612.17625); MIMESIS (2610.09484); Ask Precisely, Assume Wisely (2611.18905); MediQ (NeurIPS 2024); SWE-Interact (arXiv 2606.30573, and its repository); Mind the Sim2Real Gap (arXiv 2603.11245); On Evaluating User Simulators for Interactive Agents (arXiv 2611.24892v2); Ask or Assume? (arXiv 2603.26233); Snorkel, "Ping or Peek" (2026-11-05); search results for the rest
status: desk research, read once; numbers are as the papers give them. Read alongside todo.md, "Watch: an answer sheet on a vendor agent"
---

# User simulation

Auspex's answer sheet is a simulated user: nb's oracle (or `Harbor/oracle_user.py`
over Harbor's bridge) answers the agent from a sheet the agent never sees. It runs
on nb only, because Harbor's simulated-user trial leaves no ATIF trajectory for a
vendor agent (todo.md, "Watch"). This is what the field does, and what it found.

## How others connect a vendor agent to a simulated user

The point that matters most for the Watch: **the best-known coding benchmark with a
simulated user doesn't use Harbor's ACP bridge.**

- **SWE-Interact** (Scale, 2026-06; 75 tasks from SWE-bench Pro, SWE Atlas
  Refactoring and DeepSWE) runs on Harbor, in each vendor's own harness (Claude
  Code, Codex CLI, Kimi CLI, OpenCode for Gemini). The agent reaches the user through
  **an MCP-hosted `ask_user` tool**. The user is GPT 5.5 with an "Expert
  Nitpicker" persona, drawn from real messages in SWE-chat. It holds the whole
  spec, hands it over one requirement at a time, and can read the workspace with
  git, grep, sed and find. Grading is the original benchmark's verifier on the
  final patch; the user's approval doesn't count. A separate judge (Sonnet 4.6)
  scores committed checkpoints against sub-goal rubrics. The judge reads patches,
  not the trajectory. It is the third way out in the Watch entry, used by the
  reference benchmark, and that benchmark accepts the cost we wrote down: the
  agent is told the tool is there.
- **Harbor's own bridge** (0.22.0 on, RFC 0002) puts the simulated user in front of
  the agent's real prompt over ACP, so the prompt under test is unchanged. Its
  docs' example is a SWE-Interact task, but through the bridge. Only the user's
  side becomes ATIF (see the Watch).
- **Ask or Assume?** (OpenHands, Sonnet 4.5): a `clarify` tool; the user is
  GPT-5.1, limited to the withheld issue, answers "I don't have that information"
  out of scope, and never more than 3 turns.
- **Snorkel's "Ping or Peek"** runs Claude Code, Codex and OpenCode **as they come**,
  using "the exact same route to interacting with users as they do in the
  associated UIs", no tool added. The whole finding is about that route (below).

## What the field measured

**The harness decides whether the agent asks at all.** Snorkel (1,620 rollouts,
an ambiguous task with the grader readable in the workspace): by default, agents
asked 71% of the time and read the grader 23%. Claude Code asked 38% and read
the grader 60%. Fable in Claude Code asked in 0 of 15 runs and read the grader in
14; the post blames Claude Code telling the model the user can't answer
mid-task. Codex asked 89%. An "autonomy" line in the prompt took asking to 9%.
So a multi-turn Exam on a vendor harness measures the harness's stance on asking
as much as the model, and a Fixture that leaves the answer key readable gets
peeked at. Auspex's checks already live outside the checkout (Configuration.cs,
refusal 1); keep it that way.

**Going multi-turn costs a lot.** SWE-Interact's resolve rates, single-turn then
multi-turn: Opus 4.8 50.7% then 26.7%, GPT 5.5 48.0% then 24.7%, Gemini 3.5 Flash
29.3% then 17.3%, Kimi K2.6 25.3% then 14.7%, Sonnet 4.6 21.3% then 18.8%. The
ranking changes too. Cost per Try rose about 2 to 3.5 times (GPT 5.5 $2.78 to
$9.84, Opus 4.8 $5.09 to $11.80). Harbor's docs say one such task takes about
50 minutes. Dialogue SWE-Bench reports agents asking in only about 1–2% of
interactions when the task starts underspecified.

**Simulated users are too easy.** Sim2Real (31 simulators on τ-bench, against 451
people): simulators make "an 'easy mode' that inflates agent success rates
above the human baseline" (most above the humans' 63.6%, the top at 77.8%). They
are "excessively cooperative, stylistically uniform" (GPT-4o polite in 49% of
turns against 15% for people; short turns 1% against 29%). "Higher general model
capability does not necessarily yield more faithful user simulation" (Opus 4
scores below Sonnet 3.5). A persona prompt moved some behaviours closer to
people and the overall score down. LLM judges of the interactions inflate
quality too. Salesforce's RealUserSim: unprompted styles match real users 6–8%
of the time, hand-written directives overshoot, and grounding in real data cut
τ-bench success by about 3 points. "Simulated Customers Never Walk Away": the
simulator is accurate for users who go on to buy, and about four times as biased
for those who should give up.

**Measuring a simulator is itself hard.** On Evaluating User Simulators (UCLA and
Arena, 2026-12): four earlier ways of scoring simulators catch at most 6 of 10
deliberate faults, and none catches **agent favouritism** (the simulated user
treating one agent more kindly), "despite the shifts it causes in agents' scores
and ranks". Some even score higher for users told to accept broken work. They
propose three levels: whether the simulator reproduces a known ranking of
agents, population fidelity, and trace fidelity (goals, constraints, persona
kept). None of six simulators led on all three.

**τ²-bench** keeps its simulator honest by tying it to the environment: the user
has tools and state of their own (dual control), and the domain's affordances
constrain what it can say. Reliability is better where the domain constrains
the user most.

## What it means for Auspex

- **Comparison inside one Exam is the use that holds up.** Every finding about
  inflation is about absolute rates against people. Auspex compares a
  Configuration with its baseline under the same sheet and the same simulator.
  The danger left is favouritism: a simulator that treats one agent's style
  better, which moves the comparison. No suite measures that well yet.
- **The simulator is part of what a Try ran as.** The model playing the user, its
  persona and its prompt change results as much as the agent does. Whether
  they belong in the Configuration's hash or the Exam's is a question to settle
  before a vendor answer sheet is built.
- **A tool route changes what is measured** (Snorkel): Claude Code's prompt
  discourages asking, so a tool route of ours on Claude Code measures the
  harness's stance as well as the model. That's a finding to report, not a flaw
  to correct; but such a Configuration compares only with others that reach the
  user the same way. The bridge route avoids this, which is why it stays
  option 1 in the Watch.
- **Our sheet is closer to Ask or Assume? than to SWE-Interact:** an oracle
  answering questions, not a user driving requirements in one at a time. A
  driving user (persona, reveal schedule, reads the workspace) would be a new
  kind of Stage, not a setting on the sheet.
- **Checks that read only the workspace are the norm.** SWE-Interact grades the
  patch and checkpoint commits, never the target's trajectory. If Auspex took a
  vendor answer sheet without the target's ATIF, Checks on the workspace would
  still work, and only Checks on the transcript (and `read`, `grep`) would be
  lost. That is a weaker form of option 2 in the Watch to keep in mind, and it
  breaks the rule that an Attempt has a transcript, so it is the user's call.

## Disclosure: what the user gives, for which question

Added 2026-12-16 at the user's ask, with the point that real people need help
reasoning about a task, and often need context or narrowing before they can
answer a question at all.

### The field's policies, from most forthcoming to least

- **Improvise from a persona** (most simulators, τ-bench, SWE-Interact): the
  model holds the whole spec and decides what to say. A broad question gets
  everything. BluePen ("Learning How to Ask", arXiv 2612.17625) measured the
  cost: an uncontrolled, cooperative simulator let training reach 84.5% on
  ExercisePred, 14 points above the controlled setup, in about two turns,
  through one catch-all question. The authors call it reward hacking.
- **Select, never author** (MediQ's Fact-Select, and the work after it): the
  record is split into atomic facts, and each reply is the facts that answer
  this question, verbatim. Factuality went from 55.9% (prompted directly) to
  89.1%; the prompted variant "provide[s] inferences instead of reciting the
  facts". "Learning How to Ask" labels each atomic request FACT or ABSTAIN, so
  "I don't know" is a reply grounded in the record's silence.
- **Grounded in a preference set** ("Ask Precisely, Assume Wisely", arXiv
  2611.18905): the user holds only the minimal preferences that settle the
  ambiguity. A question that targets one gets that one. A proposal that
  violates one gets the violation named. Anything else gets "Please proceed
  with your best judgment". Against a free simulator, over-disclosure fell from
  3.06% to 1.68% (GPT-5), hallucinated user claims from 11% to 0% (Phi-4), and
  conversations got a little longer.
- **Disclosure as a dial** (BluePen): each simulated user has a fixed level,
  from "abstract, broad preferences" to "directly stating relevant
  information", plus verbosity and attention span. At low attention a
  compound question gets one part answered, "sometimes vaguely". "I don't
  know" counts as a turn.
- **Trained non-cooperation** (MIMESIS, arXiv 2610.09484): thirteen
  behaviours learned from real users, among them "clarification
  noncooperation" and "incremental goalpost shifting". Real users "leave
  preferences unstated, revise requirements, or provide incomplete answers to
  clarification questions". MIMESIS doesn't control disclosure per question.
- **Preferences built during the conversation** (CoPref and CoShop, "Beyond
  expert users", arXiv 2606.30863): the closest to the user's point, below.

### People who can't answer the question as asked

"Beyond expert users: agents should help users construct preferences, not just
elicit them" (Stanford, 2026-07) argues that simulators treat every user as an
expert, whose "preference state at every turn includes all features". Real
preferences "are constructed through interaction, shaped by what the user
encounters and learns from the agent". It sorts what a user needs into three
kinds, and the split varies by person:

- **search** features, which a plain question settles;
- **experience** features, which the user can only answer after seeing
  examples;
- **credence** features, which the user can only answer after a technical
  explanation.

In a study of 25 people (sweater shopping, 10 features), **no participant had
every feature answerable by a plain question**. Of those who asked for examples,
85% then stated a preference; of those who asked for explanations, 75%. In the
benchmark the simulator answers only from its current state, which starts one
feature short. A feature enters the state only through the action that unlocks
it: an example, an explanation, or the question. Results: claude-sonnet-4.6
scores 94.3% with full preferences given upfront and 27.6% after five turns
of building them. gpt-5.2 falls from 57.0% (all features answerable by a
question) to 27.7%. No model recovers more than 54% of the preference state,
and "no model proactively provides explanations for technical features".

Their point about expert simulators: since "the user can answer any
question, an agent's best strategy is to bombard users with questions
upfront" (gpt-5.2 asks a median of 9). An expert simulator rewards
interrogation, and a constructing one rewards teaching: examples that
surface something new, explanations of trade-offs, full descriptions. Their
model only grows and never revises a preference ("real preference
construction may be more iterative and less stable"), which is MIMESIS's
goalpost shifting from the other side.

The search found nothing that tests whether offering options in a question
gets better answers from real people; AGENT-CQ classifies question types but
doesn't compare how well people answer each. The narrowing the user describes
is studied above as examples and explanations, not as multiple choice.

### Where nb's answer sheet stands

The answer sheet is already the "select, never author" policy: a judge picks
entries, their bodies are sent verbatim, and the transcript stays checkable
(`../nb/docs/conversation-program-cli.md`, *Reveal rules*). It also has controls
the field mostly lacks:

- `limit: N` with `brief:` (a broad question gets a hook, never the fact);
- `mentions:` (a follow-up the model can only ask once it has been told);
- `after:` (an order to disclosure);
- `once`.

`mentions` and `after` are a hand-written form of CoPref's unlocking: an entry
appears only once the conversation has earned it.

**What it has no form for is the user's point.** Every entry is a search
feature: if the judge finds the question matches, the user answers. nb chose
this on purpose: "There is no deflection and no 'I'm not sure' reply". That
keeps the judge's job to "done, or asking?". But it means a sheet can't say:

- "this user can answer this only if offered the alternatives or shown an
  example; asked in the abstract, they don't know";
- "this user needs the trade-off explained before they have a view".

So an agent that interrogates and an agent that helps the user think score
the same. CoShop's numbers say that's where models differ most.

A form that keeps select-never-author, sketched for discussion and not
agreed: an entry rule that names what has to be in the question before the
body is given, such as `needs: options` or `needs: example` (judged), or
`needs: <terms>` (a string match, as `mentions` is). Under it, the entry's
`brief:` is used as the stuck reply ("I'm not sure, what are the choices?"),
written by the author and sent verbatim. The judge's task grows from "which
entries" to "which entries, and did the question offer choices". It's nb's
format, so it would be an nb change (todo.md, "Candidates for nb, not
auspex"). And it is the same question whatever agent asks, so a vendor answer
sheet, when it comes, should use the sheet as it is and not a disclosure policy
of its own.

## Not read

τ³-bench's simulator (secondary sources only); SWE-Together, SWE-DIVE, SWE-Touch,
ClarifySDK, ClarEval, CONTRA, RealUserSim, AGENT-CQ, USERVILLE and CollabLLM beyond search results; the appendices of CoPref, BluePen, MIMESIS and Ask Precisely (their simulator prompts), read only as summaries; the
Harbor cookbook's simulated-user recipe.
