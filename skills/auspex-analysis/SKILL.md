---
name: auspex-analysis
description: Write or rewrite an auspex exam's Analysis — the standing account kept beside the exam (exams/<exam>/analysis.md) that says what it asks, what it shows now and why, with every claim linked to the comparison or the transcript step behind it — and check and stamp it with `auspex analysis`.
---

# Writing an Exam's Analysis

An Exam's pages say what was measured. They do not say why a planted
trap did not spring, or that an agent with no docs stops and does not
guess. Someone who read the transcripts knows those things. The Analysis
is where they are kept: one Markdown file beside the Exam,
`exams/<exam>/analysis.md`, shown by the viewer under a byline as its
writer's account. Auspex writes none of it. It checks that every link
leads to something the Exam holds and that every quote is in the step it
cites, and afterwards says what has moved.

This is a different job from answering a question (the `auspex-answers`
skill). An answer is for one person and one question. The Analysis is
for whoever opens the Exam next, cold, with no one to ask.

## The rules

1. **Write for someone opening the Exam cold.** The lead (everything
   before the first heading, at most 60 words) says what the Exam asks
   and what it shows now. A page may show it alone.
2. **State, not story.** Present tense. No dated headings, nothing run
   by run, no "we then tried".
3. **Every edit is a rewrite.** Read the Analysis that is there, keep
   what still matters in its own words where they hold, and cut the
   rest with no note that it was cut. Git keeps earlier editions. If
   the picture has not changed, change nothing.
4. **History has to change what a reader does now.** "An earlier trap
   was too easy, so this one hides the unit" earns its place. "The first
   run was on the 28th" does not.
5. **Do not narrate the tables.** The pages already show them. Read
   transcripts, and say why, what is surprising, and what connects.
   `auspex tries`, `auspex read` and `auspex grep` are how to read
   them, and the `auspex-reading` skill has the rules: a claim that
   something is absent comes from a search of the whole record, a
   count from a command, and a step is opened before it is cited.
6. **A measured claim links its comparison and uses Auspex's word for
   it.** A measure is `better` or `worse` (say "confirmed"),
   `leans_better` or `leans_worse` (say "leans"), `too_few` (say the
   Tries are too few or too alike to tell), or `unclear`. Never
   write "better" over a lean. Use the words and leave the figures on
   the page they link to: a figure in prose goes stale silently, a word
   is pinned. **None seen is never "never".** "No Try failed" is said
   with how many Tries it is of, never as "cannot fail" or "however many
   Tries are made": four clean Tries still allow a side that fails half
   the time, and the comparison's sentence says how often. And more
   Tries may take a lean away as well as confirm it: never write that
   they "would settle it" one way.
7. **A count of your own is said to be yours, inside the sentence**,
   with what you read linked: "In the 15 of the 18 failed Attempts I
   read, the change is empty." Nothing on the page marks it as yours
   but your words, so say how much you read. Never add an aside about
   what Auspex does not measure: a reader takes it for a fault in
   Auspex, not a Check the Exam lacks.
8. **Housekeeping goes in only when it changes how a claim above is
   read.** `list` and the report already say what is Stale, not built
   or not graded.
9. **Where the Exam came from and what it is for are the person's to
   say.** Ask them. Never guess an intent from the files.
10. **Run `auspex analysis <exam>` until it has nothing, then stamp.**

Under 500 words is the aim; the verb warns over that. Play the hits:
four findings a reader will remember beat twelve they will not.

## Citations

A citation is an ordinary Markdown link whose target is the viewer's
address for the thing. `compare` and `coverage` give these addresses in
their answers (`address`, and each Try's), so copy them from there.

| cite | target |
|---|---|
| a comparison | `/<exam>/compare?configuration=<a>&against=<b>` (add `&scenario=<id>` to hold it to one; leave `as_of` off) |
| a Configuration | `/<exam>/configuration/<name>` |
| a Try | `/<exam>/try/<id>` |
| a Stage of a Try | `/<exam>/try/<id>/<stage>` |
| a step of its transcript | `/<exam>/try/<id>/<stage>#s<step_id>` |
| a Prediction | `/<exam>#prediction-<name>` |

Put the link on the words that make the claim, not on "here" or on a
bracketed number:

```markdown
The restructure [leans worse on cost](/tern-docs/compare?configuration=restructure&against=as-shipped) and nothing more.
```

**A quote** is a link to a step whose whole text is in quotation marks.
Auspex holds it to that step: it must be the step's own words, whitespace
aside, with `...` where you leave something out.

```markdown
The agent says why: ["I haven't implemented `book`, because I can't read Tern's API documentation ... I don't want to guess any of those."](/tern-docs/try/20261128-2029-qeh0/book-shipment#s9)
```

A step's id is `step_id` in the Attempt's trajectory (`trajectory.json`,
or `trajectory.atif.jsonl` on a bare Try), and the
number beside the step on the Stage's page. To paraphrase, take the
quotation marks off: the link then only says where to look.

A link to anywhere else (a URL, a file) is allowed and not checked.

## Check, then stamp

```bash
auspex analysis <exam>            # checks; writes nothing; exit 1 with something to fix
auspex analysis <exam> --json     # the same as analysis-check/1
auspex analysis <exam> --stamp --by "<harness>, <model>" [--with "<name>"]
```

The stamp writes `analysis.json` beside the Markdown: the byline, and
what each cited comparison read and how each cited Prediction had come
out at that moment. From then on `auspex list` and `auspex analysis`
say what has moved (the viewer does not: a reader sees the Analysis as
you wrote it, so keeping it true is yours): a comparison whose word changed ("leaned worse when written,
confirmed worse now"), a Prediction whose outcome changed, a cited Try that no
longer counts, Tries made since, or the text itself edited after the
stamp. Never edit `analysis.json` by hand. Commit the two files
together.

`--by` is you: the harness and the model, as in
`"Claude Code, claude-fable-5-2"`.

`--with` names a person, and only when that person changed what the
Analysis says: corrected a claim, told you something the Bank does not
hold, turned down a draft. Someone who asked for an Analysis and
accepted it did not write it with you; leave them off. A name given once
carries over to later stamps; `--with ""` takes the names off. If you
are unsure whether the person wants their name on it, ask.

## Shapes, by how old the Exam is

These are examples. Headings are yours to choose.

- **Before the first Try.** The lead says what the Exam asks. Then what
  each Prediction expects and why (link them), and what would make the
  result uninteresting. Nothing is measured yet, so nothing is claimed.
- **First results.** What the comparisons show, in Auspex's words; what
  the transcripts say about why; whether each Prediction held; what the
  Tries cannot yet tell apart.
- **A long-lived Exam.** What it shows now; what it has stopped being
  able to show (a ceiling, a trap every agent now avoids); the one or
  two things tried before that a reader would otherwise try again.

`exams/tern-docs/analysis.md` is a worked example of the second shape.

## What you saw that no Check asks about

Reading transcripts turns up behaviour nobody planned a Check for. Give
it a short section of its own, "Seen, not yet a Check" or your wording:
the pattern, how to recognise it, and links to two steps that show it.
Keep the section when you rewrite, until each pattern is one of three
things: a Check (then cite its numbers and drop the description), shown
not to recur, or judged not worth a rule, which you say. That section
is what stops the next writer reading every transcript again to find
the same thing. Do not keep notes on single Tries anywhere else; a Try
worth pointing at is quoted here. Making it a Check is in the
`auspex-exam` skill, "A struggle no Check asks about".

## When it has moved

`auspex list <exam>` says so, and `auspex analysis <exam>` lists each
move. Read what moved, read the transcripts of
the Tries made since, and rewrite by rule 3: the Analysis as it should
read today, not a paragraph appended to the old one. Then check and
stamp again.
