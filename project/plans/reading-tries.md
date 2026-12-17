# Reading Tries as an agent

Agreed with the user on 2026-12-15, from a usage report by an agent that built an Exam and read 12 Tries of it
in one session. It is the "middle layer for an agent that investigates" of `project/todo.md` (2026-11-09),
with evidence from use.

## What the report found

- No command shows a Try to an agent. Each read began with `find`, learning the trajectory's shape and writing
  Python.
- A digest cut the reading by ten: 909 KB of trajectories folded to 88 KB.
- The findings came from one question asked of every Try, not from reading one top to bottom.
- Three wrong statements reached the user, each from a view that was cut and did not say so (#26 and #27 are
  two of them).

## The rule

A cut says how much it cut and gives the address that opens it whole. A search runs over the full text and
says how many Tries had no hit. Nothing here may show part of something as if it were all of it.

## Decided

- Three verbs, not six: `tries`, `read`, `grep`. What was written and the answers are sections of `read`.
- The reading rules are a skill of their own, which `auspex-exam`, `auspex-analysis` and `auspex-answers`
  point to.
- Whether a kept trial ingested again counts is deferred until lost Tries are readable (cut 6).

## Cuts, in order

1. **#27 and #26.** A `tool_args` Check's evidence is the calls that matched everything it names (`Found` in
   `Grade/Checks.cs`). A folded step says what it hides. The fold rule (a heredoc as a line and byte count, the
   commands around it kept) lives in one place, which the viewer and `read` both use.
2. **`auspex tries <exam>`.** One line a Try, Practice and lost included: Configuration, Scenario, counted or
   not and why not, turns, calls by kind, tokens, cost, the Checks that did not pass. `--json` under a schema
   name; `--configuration`, `--label`, `--scenario` as elsewhere.
3. **`auspex read <exam> <try>[/<stage>]`.** Markdown, in this order: a header line; each step (what the agent
   said, each call, each result); what was written; the Checks that did not pass, with reasons; the answer,
   whole.
   - `--step N` prints one step uncut.
   - A result is head and tail with the count cut; a line the agent's own error flag marks is never cut. No
     broad error regex.
   - A file read is cut to two lines.
   - An agent's quirks are normalised as the record is read, and the evidence on disk stays as it was made:
     Claude Code's result repeated under `[stdout]`, Qwen Code's `tool_call {name, arguments}` wrapper
     (`Ingest.Called` already knows it).
   - What was written is general: the diff as a file list with sizes, small files whole.
   - A section can be asked for alone, and with no Try named it is printed for every Try (every answer, side
     by side).
   - `--json` under a schema name. A record script is handed the same normalised form, so a script writes no
     walk of its own and there is one normaliser.
4. **`auspex grep <exam> <regex>`.** `--in command|result|said|answer|wrote`, `--kind`, `--configuration`. One
   line a hit: Try, Configuration, step address, the matching line. It ends with how many Tries had a hit and
   how many had none. `--json`.
5. **The reading skill**, shipped with cut 3 since it names the commands:
   - one Try: the answer, the Checks that did not pass, each failed call and the agent's next move, then the
     steps in order;
   - a set: the table, then the Tries of one Configuration together, then the Configurations against each
     other;
   - a claim of absence ("never mentions", "no Try did") needs `grep` over the full record;
   - counts come from a command, never from a read;
   - every finding carries a step address, and the step is opened before the address is passed on;
   - a behaviour is traced to its source before it is attributed: told by a file, offered by a tool, or the
     model's own;
   - when a behaviour differs between Configurations, ask whether the measure causes it;
   - a script Check's reason names what was examined, on a pass too.
6. **Lost Tries are readable**: in `tries`, `read` and the viewer, with the reason. Nothing about what counts
   changes.
7. **Keep what the agent was given**: tool definitions with their descriptions, the system prompt, the skill
   listing, one file an Attempt. A spike per agent first: the relay passes bytes and reads nothing, so there
   is no capture point today.

## Not now

- An Exam-supplied summariser of a written file, until a second Exam wants one.
- A helper module for record scripts; cut 3's normalised form is in its place, handed over as `AUSPEX_STEPS`
  (2026-12-17, issue 28).
- `auspex ingest <try>`, after cut 6.
- Asking a provider's limit before the image is built: a todo entry.

## How it is tried

The agent that wrote the report reads a set of Tries it has not seen with `tries`, `read` and `grep` alone,
made by an agent these were not shaped around, and reports again. What it still has to script is the next
list.

## What is built

- **Cut 1** (2026-12-15): #27 and #26. The viewer's fold stayed its own, one line with the count of what it hides;
  the heredoc fold is `read`'s (`Report/Fold.cs`), since an open step in the viewer shows the command whole.
- **Cut 2** (2026-12-15): `auspex tries`, `tries/1` (`Report/TryList.cs`). The printed line leaves observations
  out; the JSON has them.
- **Cut 3** (2026-12-15): `auspex read`, `read/1` (`Report/Reading.cs`). The section flag is `--only`, since
  `--part` is `keep`'s. A lost Try that left a trajectory reads like any other, which is cut 6's half for the
  command line. Handing a record script the normalised form was built on 2026-12-17 (issue 28): `AUSPEX_STEPS`,
  `steps/1`, from `Reading.StepsOf`. On the eight counted Tries of the report,
  909 KB of trajectories read as 106 KB of pages.
- **Cut 4** (2026-12-15): `auspex grep`, `grep/1` (`Report/Grep.cs`). Without `--try` it searches current,
  Practice and lost Tries; a Stale Try when named. `said` includes the answer, so the default places hold no line
  twice. Beside it, Codex's code mode (`exec`) is unwrapped in `Ingest.Called`, which had lost the report's
  Codex Practice Tries.
- **Cut 5** (2026-12-15): `skills/auspex-reading/`. `auspex-answers` does not point at it: it answers from
  `compare` and `coverage` and reads no transcript.
- **Cut 6** (2026-12-15): the viewer's `/<exam>/lost` (`Pages.Lost`, from `TryList.LostOf`), linked from the
  Exam's page as the Practice Tries are. A lost Try that is otherwise Stale is left off, as the report leaves it.
