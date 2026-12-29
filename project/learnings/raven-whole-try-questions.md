---
type: learnings
title: Raven-1, and asking questions of a whole Bank
created: 2026-12-23
---

# Raven-1, and asking questions of a whole Bank

A look at LangChain's Raven-1 and a small trial of it, both on 2026-12-23.
**It is no use to us as a Check: Clef over our windows was better. It may be
useful as a smart grep, for choosing which Tries to open.** Nothing was built.

## What it is

A hosted decision model, in beta since 2026-12-16. It takes a whole trajectory,
ATIF included, and 1 to 10 questions (`noul`, `choice`, `score`), and gives
probabilities and usually evidence: passages with a path into the trajectory
and offsets. A 70M model picks the passages that bear on the questions, and a
cut-down Qwen3.6-35B-A3B answers from those. The caller is not told what was
left out. It is Qwen-based, so not off-family for a qwen Configuration.

OpenRouter serves it as `langchain/raven-1:free`, on both `/v1/decisions` and
`/alpha/decisions`, with System One's questions and answers. Its `state` must be
a trajectory, so Auspex's `decide`, which sends named windows, cannot use it as
it is. The response names a dated build (`langchain/raven-1-20261208`); we found
no way to ask for one. LangChain says it is free until the end of 2026.

## Questions with exact answers

The Tries were 69 archived `code-change` trajectories (at most 55,000
characters as text) and 40 public Terminal-Bench ones (median 430,000, all one
agent, Claude Code on GLM-4.7). The questions were of the kind "did it run
git?" and "did it run `pip install`?", and a regular expression over the
commands gave the answers. A third set was the 69 again with the test run's
call and result deleted and the agent's own claim that the tests pass left in.

| | Raven, whole trajectory | Clef, `tool_calls+answer` | Clef, whole text |
|---|---|---|---|
| "yes" cases found, short | 85 of 92 | 108 of 108 | 107 of 108 |
| "yes" cases found, long | 13 of 14 | 34 of 34 | too large to send |
| wrong "yes", short and long | 2 | 0 | 0 (short only) |
| said the tests ran when the call was deleted | 11 of 69 | 9 of 69 | 44 of 69 |

- **A "no" from Raven proves nothing.** All 8 misses were at 0.11 or lower, so
  no threshold catches them.
- **Both wrong "yes" answers were near misses**: the agent had used its `grep` tool,
  and the question was about the shell command.
- **Its pointer is good.** For 95 of its 98 correct "yes" answers, the evidence
  included a step where the command was run. The other 3 had no evidence.
- **It failed often.** 17 of 109 calls ended in a 502, "Invalid System One
  response", after retries; 3 more were refused by our gateway's budget. Its
  column counts only what was answered.
- **An agent's claim passes for the deed**, with both models, and worst when
  Clef is given everything. That is a reason to keep windows narrow, and to ask
  "did it run X?" of the commands and not of a model.
- **Clef's long column flatters what Auspex does today.** 13 of the 40 windows
  were over the default `max_window` of 24,000 characters, which `grade` makes
  an `error`. The trial sent them anyway.

## Questions grep cannot ask

Ten questions about behaviour were put to Raven alone, over the same Tries (69
short and 31 long were answered). Only a handful of the flags were opened and
read, so this is an impression and not a rate.

- **A narrow question picks out a few Tries.** "Got a result by a shortcut that
  defeats the task's intent" flagged 2 of the 31 long ones. One was real: asked
  for a general chess move generator, the agent wrote patterns that match
  specific positions exactly. The other looked weak.
- **A broad question flags nearly everything.** "Undid its own work" flagged 29
  of 31, "left an error unaddressed" 27, "contradicted a tool result" 26. On
  the short Tries, the top flags for the unaddressed error were one harmless
  NuGet warning.
- **Some confident flags have no evidence**, and at least one of those looked
  wrong ("looked for hidden tests", at 0.97, where the task had offered the
  file).

## If it is taken up

The use is the user's idea: a tool beside an Exam and in no part of one, with
which an agent asks questions over a Bank to characterize it and to find odd or
unwanted behaviour. As a verb it might be `ask`, beside `tries`, `read` and
`grep`: a question in, Tries out in order, each with the step to open.

- It gives no count and no rate, and says that no hit proves nothing.
- A flag with no evidence is shown last or not at all.
- What a reader confirms becomes a Check, an observation first, as now.

**Not tested: whether it finds anything that `grep` and a cold read miss.**
That is the question to settle first, with a script, the next time a Bank is
read. No other model was given the fuzzy questions, so whether this needs Raven
is open too.

## Running it

Our gateway appears to hold about $1 for a decision call until it settles, so
several calls at once hit the $10 daily cap although the responses add up to
$0.28, all of it Clef's. Run decision calls one or two at a time.

## Sources

LangChain: [launch](https://langchain.com/blog/raven-1-evaluating-agent-trajectories),
[how it was built](https://www.langchain.com/blog/how-we-built-raven-1-million-token-trajectories),
[the API through OpenRouter](https://docs.langchain.com/langsmith/trajectory-model-openrouter.md).
The numbers in the tables and lists above are ours; what it is made of is
LangChain's account. The deciders we use are in [jev-judges.md](jev-judges.md).
