---
name: auspex-reading
description: Read the Tries of an auspex exam as an agent — one Try, or one question asked of all of them — with `auspex tries`, `auspex read` and `auspex grep`, so that every finding has a step behind it, every count comes from a command, and nothing is claimed from a cut view. Use before a counted run (the practice Tries), when a result looks off, or when someone asks why the agents did what they did.
---

# Reading the Tries of an Exam

A Try's record is too long to read as it is: a single Stage is often
over 100 KB, most of it files the agent read back, heredocs and output
said twice. Auspex has three commands that make it readable, and a few
rules that keep what you say about it true. They exist because the
mistakes a reader makes here are confident ones: each came from a view
that was cut and did not look cut.

Run the commands from the repository root, or pass `--root <dir>`.

```bash
auspex tries <exam>                        # every Try in a line: what became of it, what it cost, what it did not pass
auspex read <exam> <try>                   # one Try as a page: steps, what it wrote, Checks not passed, the answer
auspex read <exam> <try>/<stage> --step 7  # one step whole, nothing cut
auspex read <exam> --only answer           # one part of every Try: steps, wrote, checks or answer
auspex grep <exam> '<regex>'               # one question of every Try, over the whole record
```

A Try is named by its id or by the end of it (`9dg3`). Each command
takes `--configuration`, `--label` and `--scenario`, and `--json` for a
script (`tries/1`, `read/1`, `grep/1`). `docs/cli.md`, "Reading the
Tries", has every flag.

## Start from the table

`auspex tries <exam>` first, always. It shows what no report does: the
Practice Tries, the Tries that were lost and why, the Stale ones. A
lost Try is often the most interesting transcript there is, and it can
be read like any other as far as it left a record.

Read the table before any page. Which Tries cost twice the rest, which
made no tool call of a kind the others made, which did not pass a Check
its siblings passed: those are the pages to open.

## One Try

Read a page in this order, which is not the order it is printed in:

1. **The answer.** It is the cheapest part and it frames the rest: what
   the agent believes it did, and what it says it did not test.
2. **The Checks that did not pass**, each with its reason and the steps
   its evidence points at. Open those steps.
3. **Each call marked an error**, and the agent's next move after it.
   Whether it understood the error is usually visible in one step.
4. **What it wrote.** Two Tries with the same verdicts can have built
   different things.
5. **The steps in order**, last. By now you know what to look for.

When a cut mark hides something you are about to rely on, open the
step: `--step N`. A page is for finding where to look. A claim rests
on the step.

## A set of Tries

1. The table.
2. **The Tries of one Configuration together.** Whether they are alike
   is itself a finding: four Tries that wrote the same file line for
   line were told what to write; four different designs were not.
   `auspex read <exam> --only wrote --configuration <name>` and `--only
   answer` put them side by side.
3. **The Configurations against each other**, on what step 2 turned up.

The findings come from asking one thing of every Try, not from reading
each top to bottom. That is `auspex grep`:

```bash
auspex grep <exam> '(^|[;&|])\s*sleep\s+[0-9]' --kind shell --in command
auspex grep <exam> 'deprecated' --in result
auspex grep <exam> 'did not test|untested|not verified' --in answer
```

It prints each hit with its step, then in how many Tries of each
Configuration there was one, and names the Tries with none. Read the
last lines as carefully as the hits: "4 of 4 against 1 of 4" is the
finding, and a Try listed as not searched says nothing either way.

## Rules

**A claim of absence needs the whole record.** "Never mentions", "never
ran", "no Try did" are the claims a cut view gets wrong: the mention
was past the cut. Make them from `auspex grep`, which reads everything,
and say what you searched. Never make one from a page.

**Counts come from a command.** Not from memory of what you read. "Three
sleeps" is `auspex grep`'s number or it is a guess.

**Every finding carries a step address**, as `<try>/<stage>` and the
step's id, and you open the step before you pass the address on. The
first question about any finding is "which step". In an Analysis the
address is a link (`/<exam>/try/<id>/<stage>#s<step_id>`; the
`auspex-analysis` skill has the forms).

**Trace a behaviour to its source before you attribute it.** When an
agent does something odd, search the files its Configuration laid for
the string, and the results of the tools it called. Then say which it
was: told by a file, offered by a tool, or the model's own. A habit
copied from a template in a skill is a fact about the skill.

**When a behaviour differs between Configurations, ask whether the
measure causes it.** An agent that chains a write and a read in one
shell line has to wait between them, and one that makes them in
separate turns does not: more sleeps is then a difference in how the
calls are shaped, not in how the agents cope.

**One Try shows what can happen.** Keep what you saw in a transcript
apart from what you reproduced by hand, and say which a claim is. A
stumble that recurs across Tries is evidence; one that does not is an
anecdote.

**A verdict says what it was a verdict of.** A pass on a lint that ran
a smaller ruleset in two Tries is not the same pass. Read a Check's
reason on the Tries that passed as well, and when you write a script
Check, have its reason name what it examined, on a pass too.

## From a finding to a Check

A question worth asking of every Try from now on belongs in the Exam.
Write it as a Check with no role, which makes it an observation
(`tool_args` with a `pattern`, or a record script), try it over the
Tries already made with `auspex check <exam> <check>`, which grades
nothing and costs nothing, then `auspex grade`. The `auspex-exam`
skill covers writing Checks.

## What the record does not hold

- **The tool definitions and the system prompt the agent was given.** A
  phrase in a transcript that is in no file the Configuration laid may
  have come from a tool's description, which no file in the Attempt
  holds. Say that the source is not on record.
- **Anything from a Stage with no trajectory.** `auspex read` says so
  and names the agent's own log, if it left one, under the Attempt's
  `agent/` directory.

The files themselves, when a command does not answer: an Attempt is
`bank/<exam>/tries/<try>/stages/<n>-<stage>/`, with `trajectory.json`
or `trajectory.atif.jsonl` (the record, in ATIF v1 or v2), `diff.patch`, `manifest.json`, `core.json` (the counts),
`grades/` (the verdicts) and `verifier/` (a workspace Check's output).
`auspex read` prints the directory at the top of each page.
