---
type: plan
title: The oracle behind an ask-the-user tool
created: 2026-12-27
status: superseded 2026-12-28 by `ask-tool.md`, which was built, and by the removal of the oracle; never built itself, kept for the reasoning. As written: draft; nothing built; five decisions open (end of file). This is the spike the halt of 2026-12-17 asks for (todo.md, "Watch: an answer sheet on a vendor agent"), and it replaces that entry's "way 3" as the place the direction is written down
---

# The oracle behind an ask-the-user tool

## What this is

Two efforts that turned out to be one.

- **The oracle is too forthcoming.** An agent that asks "is there anything else?" is
  handed every fact it has not yet been given. No person answers like that
  (`learnings/respondent-disclosure.md`), so an Exam with an answer sheet cannot tell an
  agent that interviews well from one that sweeps.
- **An answer sheet runs on nb only.** Harbor's simulated user leaves no trajectory for
  a vendor's agent, so a Stage with a sheet is refused beside Claude Code, Codex and
  Qwen Code (`Exam/Exam.cs`, `ValidateOracle`). The field's work-around is an MCP server
  with a tool for asking the user (`learnings/user-simulation.md`, SWE-Interact).

**The direction (the user, 2026-12-27):** build the server first. It is ours, so what it
does with a question is ours to change, and the experiments on disclosure get a place to
run. The oracle is pried out of Auspex as it goes: an Exam may still hold an answer
sheet, opaque to Auspex; the sheet's structure and rules belong to the server; Auspex
knows how to set the server up.

Everything below that line is Claude's proposal for how to stage it, not yet agreed.

## Words

- **The oracle's selector**: the one model call in the oracle. It reads the agent's
  message and the entries it is shown, and names the entries that answer it, or says the
  agent was not asking, or that no entry covers the question. nb's docs call it the
  judge. It is not a judge of Auspex's grading, which reads a finished Attempt.
- **The prose route**: the agent ends its turn with a question and nb's in-process
  oracle answers as the user. Today's only route; nb only.
- **The tool route**: the agent calls a tool with its question and the answer is the
  tool's result. What this plan adds.

## The boundary

**Setup in, a record out.** Auspex starts the server for a Try, hands it what the Stage
names, and reads back one file. Nothing else crosses.

*In.* The Stage's sheet as a file Auspex does not parse; the server's own settings (the
selector's nb config entry, the budget of answers, later a policy); where to write the
record. Auspex still hashes the sheet into the Stage's hash and still keeps it outside
the checkout and the agent's container, as now.

*Out.* A record of what was asked and given, one line a call, written by the server and
carrying a schema name and number as every file a program may read does. A sketch, to be
settled before any code (decision 2):

```json
{"schema":"oracle/1","at":"…","question":"…","given":["escalation-threshold"],"hinted":[],"verdict":"…","answer":"…"}
```

`oracle_hit`, `oracle_turns` and `oracle_misses` are graded from that record. Auspex no
longer reads entry ids out of the sheet, so `OracleSheetProblem`'s "no headed entries"
goes to the server, which refuses a sheet it cannot use when it starts.

*Where it runs.* On this machine, outside the agent's container, because the selector
holds a model key. The agent reaches it through the relay that already carries a port of
this machine to the agent's localhost (`Run/Relay.cs`; not yet read for this use). No
new branch on `harbor.engine`.

*In the trajectory.* An answer is a tool call and its result in the agent's own ATIF.
`Ingest` has no user steps to match and mark, so the question of where oracle marks go
in ATIF v2 does not arise for these Tries.

## Three conditions on the first version

1. **It answers exactly as nb's oracle does today.** The simplest form calls
   `nb --judge --sheet` for each question and keeps what has been given, as `--said`
   takes it. The comparison the user asked for on 2026-12-17, the tool route against
   the prose route, is only readable if the disclosure rules are the same on both
   sides. New rules come after it, never with it.
2. **The record is designed before the server.** It is the only thing Auspex's Checks
   and the report will know about a conversation with the user.
3. **nb's in-process oracle has a stated future.** It is the only prose route and the
   only one that leaves the prompt under test untouched. Once rules change in the
   server there are two oracles. Either they share the selection code, or the
   in-process one is frozen at today's rules and the docs say so (decision 3).

## What the tool route does not fix

- **A tool call is not a halt.** The agent is told the tool is there, and the tool's
  name and description are part of what a Try ran as. A Try on the tool route compares
  only with others on it. On Claude Code some of what is measured is the harness's
  stance on asking (Snorkel's numbers in `learnings/user-simulation.md`).
- **The harness's own ask tools.** `AskUserQuestion` and Codex's `request_user_input`
  exist under their own names. This plan injects one tool for every harness; whether to
  answer a harness's own instead is left open (decision 5).
- **It changes what `oracle` means in `exam.json`.** `oracle.judge` and `oracle.turns`
  become the server's settings. A minor version and a `CHANGELOG.md` entry; what still
  reads the old form is said there.

## The order of work

**Step 1. The selector alone, now, beside everything else.** No server, no agent, no
cost: a script over `nb --judge --sheet` on a local model.

- *Input.* One sheet and a fixed set of agent messages, each labelled with the entries
  its author means it to get. The kinds come from the review: a broad sweep, a named
  item, a proposal that breaks a fact, a compound question, a question that says why it
  is asked, a turn that is no question.
- *Varied.* A strong selector; a weak one; the strong one told the user is distracted
  ("an outage is on, you want the agent to get on with it"); a tighter `limit` with no
  such line. The third needs a flag in nb or a throwaway copy of the selector's prompt.
- *Counted.* Entries given for each kind of message, wrong entries, questions missed,
  and whether the same message gets the same answer twice.
- *Expected, to be overturned or not.* A weak selector is not a distracted user: it
  gives wrong entries and misses well-put questions, by the agent's phrasing, which is
  noise and the way one agent's style comes to be favoured. A line about distraction
  can only move which entries are picked, and has nothing to send for "just do it"
  unless the author wrote that entry. If the line and `limit: 1` give the same table,
  the rule is kept, because it can be read off the sheet.

**Step 2. The server at parity, and the record.** Conditions 1 and 2. Lift the refusal
of a sheet beside a vendor's agent for the tool route. Mock and the stub first, at no
cost, as `gate-oracle` did for the bridge. A chained Exam with a sheet may become
possible here, since "a simulated user answers a task, never a step" is the bridge's
limit and not a tool's; `Harbor/Compile.cs` has not been read for it.

**Step 3. The tool route against the prose route, on nb.** The Exam of 2026-12-17, as
written in todo.md: two Configurations, the same prompts and sheet, a local model.
Whether it asks, how often, about what, at which step, and where it ends up. A
Prediction is committed first.

**Step 4. Does the sheet change what an Exam concludes?** One underspecified task as
three Scenarios, by sheet: everything on a broad ask; `limit` with briefs; entries gated
by `mentions`, `after` and `once`. Two Configurations: a baseline, and one told to
interview before working. A Check on the workspace for each fact the task needs.
*Prediction:* the two tie under the first sheet and separate under the third. What is
read is whether the gap between Configurations moves from sheet to sheet, by eye across
three comparisons, since nothing is compared along Scenarios. Before writing it, look in
the Bank for how often the local model asks at all: an agent that never asks makes
every sheet look alike.

**Step 5. New policies in the server.** Only what steps 1 and 4 showed to matter, from
the gaps in the review: a fact given when the agent reaches the case it governs, a fact
given only when a proposal breaks it, a question that states its purpose. Each new
condition the selector has to decide adds its variance to a Try; an exact rule is
preferred wherever one does the job.

## Limits that stand

- Local models and Mock only until a model question is agreed; no paid Tries for
  plumbing.
- A Prediction is committed before steps 3 and 4.
- No random forgetting, no simulated embarrassment, no rule keyed on one word of the
  agent's (`learnings/respondent-disclosure.md`, "Human behaviour that should not be
  copied").

## Decisions open

1. **Is the order agreed?** Step 1 beside step 2, then 3, 4, 5.
2. **The record.** Its name, its fields, whether one file a Try or one a Stage.
3. **nb's in-process oracle.** Shared selection code, or frozen and said so.
4. **Where the server lives.** In nb beside `AnswerSheet.cs`; in Auspex; a repository of
   its own. It decides who owns the sheet's format.
5. **Who may set the oracle.** The Exam only, so the instrument is the same for
   everything compared; or a Configuration too, which the experiments want. Claude's
   lean: the Exam, and a Configuration only in an Exam that says the oracle is what it
   studies. With it: whether a harness's own ask tool is answered, or only ours.

## Read with

`learnings/respondent-disclosure.md` (what people do, and the gaps in the reveal
rules); `learnings/user-simulation.md` (what the field does); todo.md, "Watch: an
answer sheet on a vendor agent"; `plans/oracle-in-proctor.md` (the oracle as built,
question 4); `../nb/plans/oracle-resolver.md`, "Open questions";
`../nb/docs/conversation-program-cli.md`, *Reveal rules* and §8.3.
