---
type: plan
title: The Analysis — an agent's account of an Exam, kept beside it and held to its evidence
created: 2026-12-10
status: built 2026-12-10, steps 1 to 6 ("Built"); the Stage page marking a quoted span is the one part left
---

# The Analysis

An Exam's page says what was measured. It does not say why the planted
trap in `tern-docs` did not spring, or that an agent without docs stops
and does not guess. Someone who read the transcripts knows those things,
and today they are said in a message and lost.

An **Analysis** is that account: prose about one Exam, written by the
person's agent in a session (with the person or without), kept beside the
Exam, and shown by the viewer as someone's analysis and none of
Auspex's. Auspex writes none of it and calls no model for it. What Auspex
does is what it does for a Prediction: it keeps the statement, checks
what can be checked, and says when the Bank has moved under it.

This takes up `project/todo.md`, "A home for the analysis beside the
report", and the questions listed there.

## How it sits with "no decision support"

Decision 17 of `axes.md` cut "Your agent's analysis" from the Exam page
on 2026-11-24: the analysis was often poor, and it read as "hand the
transcripts to a model and ask for a report". The user brought it back
on 2026-12-10 under conditions, and these are what keeps the decision's
reason intact:

- It is marked as an analysis and carries a byline. No page says an
  agent's words as Auspex's.
- Every link in it resolves, every quote is in the step it cites, and a
  cited comparison that reads differently now is said to have moved.
- Auspex still recommends nothing. The hosted viewer still has no model
  key and still writes nothing.

## Decided with the user (2026-12-10)

- **One document an Exam, rewritten whole.** Sections as stored units
  were gamed out and dropped: files of their own make adding cheap and
  cutting awkward, and the document turns into a change log. Headings are
  the writer's choice. Git keeps earlier editions; the Log Entries keep
  what ran when.
- **The byline** is the harness and model that wrote the latest edition,
  and `with` a person only when that person changed what it says (corrected
  a claim, supplied something the Bank does not hold, turned down a draft).
  A name carries over between editions. Nothing records who contributed
  what.
- **A budget.** The lead (everything before the first heading) is at most
  60 words, refused over that, since a page may show it alone. The whole
  is a warning over 500 words.
- **Markdown**, CommonMark with tables, raw HTML off. Figures of the
  writer's own (SVG) are for later.
- **A skill of its own**, `skills/auspex-analysis/`, not part of
  `auspex-answers`: answering a question and keeping a standing document
  pull different ways.

## The worked example

Written by hand for `tern-docs` before any code, from `compare`, the
grades and the trajectories:
`/srv/aiwork/proctor-private/views/tern-docs-analysis-worked-example.md`
(outside the repository until the file is one Auspex knows, see "Files"
below). The user read it as a good exemplar. What it showed:

- The guidance works: every finding worth having came from reading
  transcripts, none from the tables.
- Quoted steps carry the piece (three of them, against four links to
  comparisons), so quote checking is in the first build.
- Written well, the prose uses the assessment words ("leans worse",
  "confirmed") and almost no figures. So pinning the word a citation
  showed is enough, and filling Auspex's numbers into the prose can wait.
- Two claims rest on the writer's own count ("15 of the 18 failed
  Attempts"). Auspex has no number for them. See "The writer's own
  counts".
- Housekeeping (`build` not run, the standard moved) restates `list` and
  the report, and was the weakest part.

## Files

| file | written by | holds |
|---|---|---|
| `exams/<exam>/analysis.md` | the agent | the prose, plain Markdown, no front matter |
| `exams/<exam>/analysis.json` (`analysis/1`) | `auspex analysis --stamp`, nothing else | the byline (`written_by`, `with`), when it was stamped, the hash of the Markdown it checked, and a pin for each link |

Two files so that the prose stays plain Markdown a person can read on
GitHub, Auspex needs no YAML, and what Auspex vouches for is written by
Auspex.

Both are committed with the Exam and in no hash, like `predictions/`.
They must be added wherever the files Auspex keeps beside an Exam are
already left out, or a new Analysis would hurt paid Tries:

- the Exam's hash and every part of a Try's record (`Parts`);
- `HarborCompile.Outdated` and the copy of the Exam compiled into a
  task's `tests/` (an Analysis may say what is planted, so it must never
  reach a container);
- `Uncommitted.Files`, which does not ask for them.

A test holds `tern-docs`-shaped data to this: add both files, and no Try
is Stale, no verdict `outdated`, no file uncommitted.

## A link is a viewer address

No new scheme. A link's target is the path the viewer serves and
`compare` and `coverage` already answer with, so an agent copies it from
an answer:

| target | cites |
|---|---|
| `/<exam>/compare?configuration=<a>&against=<b>[&scenario=<id>]` | a comparison |
| `/<exam>/configuration/<name>` | a Configuration |
| `/<exam>/try/<id>` | a Try |
| `/<exam>/try/<id>/<stage>` | an Attempt |
| `/<exam>/try/<id>/<stage>#s<step_id>` | a step of an Attempt |
| `/<exam>#prediction-<name>` | a Prediction |

`as_of` is left off a comparison's address: the pin says what it read.
A link to anywhere else (a URL, a file) is allowed and not checked.
A Check's verdict and a friction point have no address in the viewer
today (the stage page reads only `?show=`), so the first build cites the
step they sit on.

**A quote** is a link to a step whose text is in quotation marks. It is
checked against that step by the judge's rule (`Quote.Find`: a substring
with all whitespace removed); `...` splits it into parts, each checked,
in order.

## The verb

`auspex analysis <exam>` checks and writes nothing:

- every address names something the Exam and its Bank hold;
- every quote is in its step;
- a Try cited is current (a Stale, Practice or Orphaned one is said);
- the lead's length (a problem) and the whole's (a warning).

`--stamp --by "<harness>, <model>" [--with "<name>"]` checks, and when
nothing is a problem writes `analysis.json`: the byline, the time, the
Markdown's hash, and for each cited comparison what `Configurations.Compare`
says now (the verdict, and each measure's assessment). `--with` given
once carries over; `--with ""` takes the names off.

`--json` answers as `analysis-check/1`. Exit 0 with nothing to fix, 1
with problems, 2 for a usage error.

`list` says one line when an Exam's Analysis has moved or was edited
since its stamp.

## What "moved" means

Read by the viewer and by the verb from the pins, never declared by the
writer:

- a cited comparison whose verdict or a measure's assessment is no
  longer the one pinned ("leaned worse when written, confirmed worse
  now");
- a cited Try that is no longer current;
- Tries made of a cited Configuration since the stamp, as a count;
- the Markdown's hash is not the one stamped: "edited since it was
  checked".

A paragraph that cites nothing (where the Exam came from, what was tried
before) never moves.

## The viewer

- Markdig, in `View/` only (added with the CLI), raw HTML disabled.
- `/<exam>/analysis`: the byline first ("Analysis. Written by Claude
  Code, claude-fable-5-2, with <name>. Stamped 2026-12-10."), then what
  moved, then the prose. A link that is a citation shows what it cites
  and, where it moved, both words. Quotes are set off as quotes.
- The Exam's page gets one line that leads there, with the byline and
  the count of what moved. Whether the lead itself is shown on the Exam's
  page waits for the layout being redone in the canvas, and is the
  user's.
- A stage page marks the quoted span when it is opened from a quote
  (`Quote.Find` already gives the span). Second round.
- An Exam with no Analysis shows nothing about one.

## Publish and export

`publish` and the static export carry both files. `publish.scrub` and
`publish.refuse` apply to the Markdown as to any evidence. A byline that
names a person is printed by `publish` before anything is moved in, so
a name never reaches a public page unseen.

## The skill

`skills/auspex-analysis/SKILL.md`, the guidance as revised by the worked
example:

1. Write for someone opening the Exam cold. The lead says what the Exam
   asks and what it shows now.
2. State, not story: present tense, no dated headings, nothing run by run.
3. Every edit is a rewrite. Keep what still matters, in its words where
   they hold; cut the rest with no note. If the picture has not changed,
   change nothing.
4. History has to change what a reader does now.
5. Do not narrate the tables. Read transcripts: say why, what is
   surprising, what connects.
6. A measured claim links its comparison and uses Auspex's word for it.
   A quote links its step.
7. A count of your own is said to be yours, with what you read linked.
8. Housekeeping goes in only when it changes how a claim above is read.
9. Where the Exam came from and what it is for are the person's to say:
   ask, never guess. That conversation is what earns `with`.
10. Run `auspex analysis <exam>` until it has nothing, then `--stamp`.

Shapes by age (before the first Try, first results, a long-lived Exam)
are examples in it, not a template. `tern-docs` gets the worked example
as its Analysis, and the skill points at it.

## The writer's own counts

"Seen in 15 of 18 failed Attempts" is the writer's claim, and so are the
stumbles the todo note lists from the first outside Exam. Auspex cannot
check the count. In the first build it is a rule of the skill (7) and a
sentence under the byline: a count with no link to a comparison is the
writer's. Whether the Markdown gets a form for it (so the page can set
such a sentence apart, and the verb can hold it to linking what was
read) is decided after two or three real Analyses show what writers do.

## Checked against the code (2026-12-10)

What the sections above assumed and the code says otherwise, and what
they left open. Where this section and another disagree, this one holds.

- **The quote rule moves into the core.** `Quote.Find` is in
  `View/Quote.cs`, and the viewer references Auspex, never the reverse.
  Move it to the core as it is (`namespace Auspex`; `Shell.Squash` is
  the same squash) and have `View/Pages.cs` call it there. One rule, one
  place.
- **Markdig goes on `Auspex.csproj`** (by `dotnet add package`), since
  the verb must find links the way the page does; the viewer gets it
  through its project reference. A citation is an inline link in
  Markdig's tree whose target starts `/<exam>/`. A quote is a citation of
  a step whose whole text is inside quotation marks, straight or curly.
  A link inside a code span or a fence is no link.
- **A step is `step_id` in `trajectory.json`**, the id the stage page
  already anchors as `id="s<step_id>"`. A quote is looked for in the
  step's `message`, in each tool call's arguments and in each
  observation's content, each apart: every part of a quote split by
  `...` must be in one of them, in order. No JSON unescaping in the first
  build; a quote that needs it is reworded or shortened.
- **The stage in an address** is what the viewer's route takes
  (`/{exam}/try/{id}/{stage}`); resolve it with the viewer's own lookup,
  moved or shared, never a second one. An Exam with Scenarios: check
  what `compare` answers as a Try's address and accept exactly that.
- **The Exam's hash and `Parts` need no change**: both read a named list
  of files (`Exam.HashDefinition`), not the directory. The test still
  holds them to it. The real edits are three:
  `HarborCompile.ExamDefinition` (so neither file outdates a verdict),
  the copy of the Exam into a task's `tests/` (`CopyTree(exam.Dir, …)`
  in `HarborCompile.Task`, which leaves nothing out today, `predictions/`
  included: leave both files out there), and the `own`
  list in `Uncommitted.Files`. Names go in `Exam/Layout.cs`.
- **`publish` already carries both**: it copies the Exam's directory
  whole. But `publish.scrub` is applied to `manifest.json` and
  `entry.json` only. Apply it to `analysis.md` too, check what
  `publish.refuse` searches and make sure it covers the file, and add the
  byline line. `analysis.json` carries no machine name by construction
  (the byline is typed, the time is UTC).
- **A pin** is, for each cited comparison (its Configuration, what it is
  against, and its Scenario or none): the verdict, and each measure's
  assessment word, across Scenarios and in each cell. A comparison
  `compare` refuses (a Try not yet graded) is a problem at `--stamp` and
  "cannot be read now" on the page. A cited Prediction, Configuration or
  Try is only held to existing (a Try also to being current); a
  Prediction's outcome is not pinned in the first build.
- **Words are counted in the text a reader sees**: link targets and
  Markdown marks are not words; split on whitespace.
- **No front matter.** The worked example has one and cites steps as
  `#step-6`. Step 6 of the build drops the front matter, turns each into
  `#s<step_id>` after confirming the id against the trajectory, and runs
  the verb over it until it has nothing.
- **Tests run on scripted data**: `Auspex.Tests/exams/axes-answers`
  (`make.sh`) for comparisons and pins, a `TestRepo` Mock Exam for steps
  and quotes. No model, and nothing written under `exams/tern-docs/`
  until step 6, where the only file added is the Analysis itself, after
  step 1's test has passed.

Each build step ends with `dotnet build`, both test suites green (the
runner tests may be filtered while iterating), and a commit of its own.
Stop and ask rather than guess where a page's layout is concerned: the
Exam's page is being laid out again in the canvas, so step 4 adds its one
line where `predictions` are listed today and nothing else there.

## Built (2026-12-10)

All six steps, in one session. Where the build differs from the
sections above:

- **`publish` does not scrub the Markdown.** The plan said scrub
  applies "as to any evidence", and evidence is never edited: scrub
  rewrites `manifest.json` and `entry.json` only. The Analysis goes as
  written, `publish.refuse` and the key search read it like every file,
  and `publish` says the byline and how many cited Tries it left out.
  Editing it would also make the published page say "edited since it
  was checked".
- **A quote is also tried with Markdown's marks taken out** (backtick,
  asterisk, backslash, from both the quote and the step), since a step
  says `` `book` `` and the page shows it without them. All parts of a
  quote must be in one text of the step, in order.
- **`list` says a line for every Analysis**, moved or not: the byline
  and the stamp, so an agent knows one exists.
- **The line on the Exam's page is under the header**, above the first
  section, until the layout redone in the canvas says where it goes.
- **A citation of another Exam is a problem**, since an Analysis across
  Exams is not in this plan; so is `as_of` on a cited comparison.
- **Exit 2** is `--stamp` with no `--by`, or `--by`/`--with` without
  `--stamp`.
- **Built 2026-12-12:** the Stage page marks what the Analysis, or a
  Check's `why`, quotes of its steps (`Analysis.QuotesOf`), whether or
  not the page was opened from the quote, since a static export has no
  way to know. **Not built:** the byline in
  `publish --json` (dropped, 2026-12-12). A Prediction's outcome is
  pinned since 2026-12-12 (`analysis/2`).

`tern-docs` has the worked example as its Analysis.

## Build order

Each step is free: scripted Exams, no model.

1. The two files left out of every hash, record and compiled copy, with
   the test that holds it.
2. `auspex analysis`: addresses and quotes checked, the budget, `--json`.
3. `--stamp`, the pins, what moved, the line in `list`.
4. The viewer's page and the line on the Exam's page.
5. `publish` and the export.
6. The skill, `tern-docs`'s Analysis, `docs/cli.md`, `CLAUDE.md`, the
   changelog. Nothing existing changes shape, so no minor version.

About two days.

## Not in this plan

- A comparison over time ("friction is up in recent Tries"). Nothing
  compares along time today, so such a claim has nothing to cite. A
  measure first, then the sentence.
- Auspex's numbers filled into the prose; the viewer's own parts
  (a comparison's row, a Try's strip) placed inside it; SVG.
- Counts Auspex could own that the worked example wanted: which docs
  pages a Try opened, an Attempt whose change is empty.
- An Analysis across Exams (the first outside Exam spans two). Dropped
  by the user on 2026-12-12, with the byline in `publish --json` and a
  form for the writer's own counts.
- The commands behind each number kept beside the prose
  (`project/view/direction.md`, "Kept queries").
- The agent's mark on a step (`project/view/build-plan.md`, "Later").

## Waits for the user

- Whether the lead is shown on the Exam's page or only the line that
  leads to the Analysis.
- The form, if any, for the writer's own counts.
- "Analysis" as the term of art (capitalized, added to the vocabulary
  when built).
