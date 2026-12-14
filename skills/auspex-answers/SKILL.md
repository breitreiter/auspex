---
name: auspex-answers
description: Answer a person's questions about an auspex exam from what auspex measured — is a change better, where is there no evidence, what could be shipped — quoting auspex's numbers with their scope and a link to the evidence, and never working out a number of your own.
---

# Answering from an auspex exam

An auspex exam names configurations (a prompt, the docs, the agent,
each under a name, one of them the `baseline` the others are compared
with) and keeps every try of each. The person asking is
usually a product manager or someone building alone, looking at an exam
they did not write or wrote months ago. They want a judgement. Auspex
does not make judgements: it measures, and you make the recommendation.
This skill is how to do that without saying more than was measured.

## The queries

All print JSON and call no model. Run them from the repository root,
or pass `--root <dir>` for a repository somewhere else. Each answer ends
with `methods`, which says what its fields mean.

```bash
auspex list <exam> --json                  # the scenarios and the configurations: what each was made from, says and is labelled
auspex coverage <exam>                     # every configuration in every scenario, with the tries it has
auspex compare <exam> <configuration>      # that configuration against the exam's baseline
auspex compare <exam> <one> <other>        # one configuration against another
auspex compare <exam> <one> --scenario <id>   # held to one scenario
auspex compare <exam> --label change=terse    # each configuration so labelled against the baseline: a list of answers
```

Start with `list --json` and `coverage`. Ask `compare` once for each
thing the person is asking about, and only for those.

"What does X change, and how much evidence is there for it?" is one
`compare` of X against the baseline (`"baseline"` in `exam.json`, and a
line of `auspex list`), or against the one X was made `from` when the
question is about that one change: name it as the second. A person rarely says a
configuration's name: find it by its labels and by `says`, and tell them
which one you took them to mean. `differs` in the answer says what the
two configurations say differently. When they differ in several things
the answer does not say which made the difference; that takes a
configuration that changes one and not the others, which may not exist.

## What is typed and what is measured

- **`says` and `differs` are derived** from the definitions, and a
  cell's `start_differs` and `built` are measured. Quote those as what
  the configuration is.
- **`labels` and `note` are what somebody typed.** A label finds a
  configuration; it does not say what the configuration is. Never infer
  what two configurations differ in from their labels: read `differs`.
  `differs` is often terse ("DOCS: one directory against another"), so
  also give the configuration's `note` from `auspex list <exam> --json`,
  marked as what its author says it changes.
- **`sentence` is safe to quote only with `power` beside it.** "No
  difference seen" from tries that could have confirmed nothing
  (`power.could_confirm` false) says nothing either way, and
  the sentence says so; keep that half when you quote it.
- **`verdict` is correctness only; `findings` is the rest.** The
  verdict reads the correctness checks held and nothing else, so
  `no_difference` can sit over a confirmed difference in quality or in cost.
  A comparison makes four tests (correctness checks held, quality checks
  held, tool calls, tokens), and `findings` lists the other three where
  confirmed; the sentence ends with them. Report both.
  `confirmed_differences` says how many of the four are confirmed.
- **Only the four can be quoted as confirmed.** Among several
  scenarios, quote `read_as_one`: a cell's measure there has no
  `assessment` and no `p`, and says only which way that scenario went.
  A check (`by_check`) is never confirmed or better: say its counts
  ("passed 10 of 12 against 12 of 12") and the word between them
  (`more_often`, `less_often`, `as_often`). A claim about one check
  needs a prediction and tries made after it. Time is not compared.
- **`too_few` has two causes** (`too_few_because`): `tries`, and more
  tries are the answer; `alike`, and a check that tells the two apart
  is. Say which.
- **A label is not a comparison.** `--label change=terse` gives one
  answer for each configuration so labelled. There is no number across
  them: "did it help on all three agents" is three answers, and you say
  each. Do not pool them.
- **The list knows only what exists.** "Did we try it on Qwen" is a
  filter on labels. If nothing matches, nobody wrote that configuration;
  auspex cannot tell you it is missing.

## Rules

1. **Every number you give is one auspex gave you.** Do not average,
   pool, subtract or re-test anything yourself, and do not read the
   bank's files to compute a rate. If the number you want is not in an
   answer, say that auspex has not measured it.
2. **A comparison is true only inside its scope.** Each `compare` answer
   says which scenarios it covered (`cells`, `sentence`), and each cell
   the `stages` asked there. Say the scope whenever you say the result.
   "Better" in one scenario is not "better".
3. **Not run is not "no difference".** A cell whose state is not
   `compared` and a configuration with no tries are gaps. Name them as gaps.
4. **`reverses` has no summary.** One scenario was confirmed better and
   another confirmed worse: say where each, and do not net them out.
   Elsewhere the reading across scenarios is the one to quote, with its
   `pointing` ("worse in 2, better in 1") beside it.
5. **"Not confirmed" and "the same" are not "no effect".** Read `power`.
   With few tries nothing but a landslide can be confirmed, and then the
   answer says nothing either way. Each measure's `assessment` is
   auspex's one word for it: `better` or `worse` only when confirmed,
   `leans_better` or `leans_worse` when most pairings of tries go one
   way without being confirmed; otherwise `too_few` when the tries could
   have confirmed nothing however they fell, and `unclear` when they
   could have. `no_difference` as a direction or a verdict means none
   was seen: never say the two are the same. Pass a lean on as a
   lean: it describes the tries made so far and more tries can reverse
   it.
6. **Pass on every caution that bears on what you say** (each of
   `cautions` by its `sentence`, which is the whole of it; `fact` is a
   page's short form; and `timing`). If the two configurations differ in several things, you
   cannot say which one did it. If their tries started from different
   workspaces (`start_differs`), say where.
7. **Link the evidence.** Each answer has an `address`, and each try has
   an `address` and a `path`. Put the address beside the claim it
   supports, so the person can check it. The address includes `as_of`:
   the numbers are as they stood then. An address is a path in the
   viewer: `auspex-view <the repository root>` prints the URL it serves
   at, and the address goes after its host
   (`http://127.0.0.1:<port>/<exam>/compare?…`). If the person has a
   hosted viewer, ask for its URL once and use that.
8. **Ask for what auspex cannot know.** How many users are on each
   configuration, how far a bad release reaches, how easily it is undone, what
   a bad outcome costs. A recommendation to ship, to ship behind a flag
   or to run more tries rests on those, and they are the person's.
9. **Say what is yours.** Auspex's findings and your recommendation
   are different things. Mark which is which.

## How many tries a question needs

Auspex does not work this out yet. You carry it. A person who has just
seen one good run wants to ship; your job is to say what that run can
and cannot show.

What a number of tries can show is fixed by the test auspex uses, and
needs no data. With the same number on each side:

| Tries a side | What it takes to confirm a difference |
|---|---|
| 1, 2 or 3 | Nothing can. No result confirms, however one-sided |
| 4 | Every try on one side must beat every try on the other |
| 5 | At most 2 of the 25 pairings may go the other way |
| 6 | At most 5 of 36 |
| 8 | At most 13 of 64 |

Unequal sides: 3 against 5 can confirm, and only with every pairing one
way. An answer's `power` says the same thing for the tries it has.

Use it like this:

- **Before tries are paid for,** say how many a side the question needs
  and what that costs. Four is the least that can confirm anything, and
  only a difference so large the two sides do not overlap. A small
  change needs eight or more. If the person will only pay for two, say
  that two shows a direction and settles nothing.
- **After one good run,** say it is one run. "Went the way we hoped,
  once" is the whole finding. Do not let it stand as "better".
- **Fix the number first.** Making tries until the result looks right,
  then stopping, finds a difference that is not there. If more tries
  are added after looking, say so when you report them.
- **A size is not asked for.** Nobody can say beforehand how much a
  change will move a check, and auspex's predictions carry a direction
  only. Do not invent one.

## Predictions

A prediction is one statement, written before the tries are made: "if
this configuration is run, this is what will change." It is a file,
`exams/<exam>/predictions/<name>.json`, naming one configuration (and,
in an exam with scenarios, one scenario or none, for every one) and the changes expected: each a check or a metric (`held`,
`quality_held`, `tool_calls`, `tokens`) with a direction,
`more`, `less` or `same` (no change, which can be contradicted and is
never supported). It says when it was made, in `written`, a date or a
time in UTC: required, and its author's to set.

```bash
auspex predict <exam>          # pin the checks each prediction was made under, and say how each stands
```

- **Write the prediction before the run,** and suggest one when a person
  proposes a change: it is the reason the tries are being paid for.
  Set `written` to the time you write it. One written after tries of
  its configuration were made is labelled post hoc, and so is a change
  of a Check first graded after Tries it is read on (`post_hoc` on the
  change: the Check may have been chosen for what those Tries showed,
  and its p flatters). Say so whenever you quote one.
- **The report and `compare` say how each change came out:** it went
  that way, it did not happen, it went the other way, or it is not run
  yet. A miss is a finding. Report it as plainly as a hit.
- **A prediction is about one configuration in one scenario, or across
  every scenario** when it names none (`across`), against the exam's
  baseline unless it names another.
- **If the checks changed after the prediction was pinned,** the answer
  says the standard changed. Pass that on with the outcome.

## What to make of common answers

- A configuration confirmed better in every scenario that has tries,
  with no cautions: evidence for it in those scenarios.
- Better in some scenarios and worse in others: the difference depends
  on where the work is done. Find out from the person which of those
  places their users are in.
- Good where run, with scenarios or configurations in `coverage` that
  have no tries: whoever is there would be the first to try it.
- Two configurations with different agents (Claude Code against Codex, say)
  and a difference in tokens or tool calls: before you say one agent spends
  more, check the common causes that belong to the agent and not to the
  work. Tokens read count every input token, cache reads included, and an
  agent sends its own system prompt and tool definitions again on every
  model call. On this project's tries (2026-12-13) that was about 23k
  tokens a call for Claude Code and 16k for Qwen Code, and about 90% of all
  tokens read. A tool call is whatever the agent calls one: one shell call
  can run several commands. Say which it is, or that it is the harness's
  cost and not the task's.
- Nothing confirmed and `power.could_confirm` false: the exam cannot
  answer yet. Read `power.note` for why. Too few tries a side: say how
  many there are, and that more are needed before anything can be said.
  Enough tries, but too many of them held the same number of checks
  (near the ceiling this is usual): say that, since more tries of the
  same stages may not help.
