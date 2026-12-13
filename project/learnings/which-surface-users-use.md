---
type: learnings
title: Which surface a user reaches for — the agent or the product's own UI
created: 2026-12-07
status: a quick survey (seven searches, one paper read closely, the rest known from search summaries) and the user's own interviews; thin evidence, dated on purpose; look again before leaning on it
---

# Which surface a user reaches for

The question, for a product with both a UI of its own and a surface for
agents: when does a person stay in Claude Code, Codex or the like to get
a job done, and when do they go to the product's UI? It matters to an
Exam's author, who has to decide what the agent must be able to do and
what can be left to "the user will do that in the UI".

## What an Exam's author should take from it

1. **Do not assume the user will open the product's UI for any step.**
   Nothing found says which steps people leave the agent for, and what
   there is says it varies by person more than by task. In a two-hour
   "show us how you use the product" interview (the user, 2026-12-06,
   one person, the product not named here) the participant did not open
   the product's UI once.
2. **So an Exam of an agent-facing surface covers the whole job**,
   the parts that look like they belong to the UI included: finding out
   whether it worked, and reading the result. If the agent can only
   confirm success by sending the user to a dashboard, that is a gap in
   the surface and a Stage should show it.
3. **Do not cut an Exam's scope by kind of task** ("nobody would delete
   through an agent"). The one study that looked found no such pattern.
4. **None of this is stable.** Hosts are starting to render a product's
   own UI inside the conversation, which moves the line again. This
   note is what was known in December 2026.

## What was found

**One study asks the question directly.** Dizon, Sta. Maria, Deja and
Sumi, "Delegating or Doing? Understanding User Behavior in Hybrid
Human-Agent Interfaces", HAI '26 (https://arxiv.org/abs/2608.19551).
73 undergraduates, a small content-management system with a GUI and a
chat agent over the same API, 16 create, read, update and delete tasks,
behavioural logs and no self-report.

- The kind of operation did not predict delegation (not significant;
  deletes drew slightly more chat than updates, against what an account
  by risk would predict).
- The person did: about half the variance was between participants.
  The authors offer dispositional trust as a hypothesis, not a finding.
- The agent cut clicks and navigation and did not cut time on task.

Students, toy tasks, one small model, one session. It does not carry
far. It does agree with the user's own seven or so self-reports, which
show no pattern by task either.

**Adjacent, known here from search summaries only:**

- Chat against a dashboard, 134 industrial decision-makers: chat
  matched on accuracy, with lower workload and a time advantage on
  simpler tasks (https://arxiv.org/abs/2605.31287).
- DirectGPT, CHI 2024: direct manipulation preferred for specific,
  local edits (https://arxiv.org/pdf/2310.03691).
- A generated UI preferred to plain chat in 84% of judgments, mostly on
  data-heavy tasks (https://arxiv.org/pdf/2508.19227).
- Nielsen's "articulation barrier": many users cannot put intent into
  prose; commentary adds that an expert who knows the exact filter is
  faster clicking. Argument, not measurement
  (https://jakobnielsenphd.substack.com/p/prompt-driven-ai-ux-hurts-usability).
- A field experiment across 7,137 knowledge workers with an assistant
  built into their office applications: use varied mostly by firm and
  by the worker's earlier habits (https://arxiv.org/pdf/2504.11436).

## What was not found

- Any study of a developer leaving a coding agent for a product's own
  UI. There is vendor writing on both sides: for staying in the
  conversation (https://modelcontextprotocol.io/extensions/apps/overview)
  and for linking out (https://engineering.monday.com/?p=11624).
- Anything in the field or over time. The direct evidence is one lab
  session.
- Anything on checking as the trigger: going to the UI to verify what
  the agent said. A guess of Claude's at the mechanism, untested.
