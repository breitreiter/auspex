# The viewer's style guide

The rules a page follows that are not in the code. This is a seed, started
2026-12-13 with how a page explains itself. Type, colour and components are
still in `View/CLAUDE.md` and `one.css`, and move here when they are next
touched.

## Explaining

How much a page explains depends on how often a person meets it. There are
three cases. Read a new piece of text against the one its page falls in.

### 1. A screen met rarely: explain inline, at length

This covers setup, configuration, and anything a person does once or now and
then. The task is unusual, so nobody learns the screen by repeating it, and
the room the text takes is worth spending.

- Open the screen with a few sentences: what it is for, and what the person
  will have when they finish.
- Beside each unusual or consequential choice, say what it decides and what
  follows from each answer. Do this where the choice is, not in a block at
  the top.
- Say what the person must understand before going on: a cost, something
  that cannot be undone, or something the screen cannot check for them.

The viewer has no screen like this yet. `auspex setup` is the nearest thing,
on the command line.

### 2. A screen in the normal flow: design it out, then link or hover

This covers the Exam, a Configuration, a comparison, a Try: the pages a person
comes back to. Every sentence of explanation here costs room on every visit,
and it piles up. The "How this is counted" section grew a line at a time until
it was a wall, and was removed on 2026-12-13.

- First make the screen clear without words: the order of things, a heading,
  what a column is called.
- A number or a word may be shown as if it had a simple reading (*better*,
  *leans worse*, *2 lost*), so that a reader new to this can act on it.
  What it rests on is then one step away for the reader who wants it:
  - a **tooltip** says what this datum rests on, in a sentence or two. An
    assessment's pairings are the model (`ExamPage.Assessed`,
    `Pages.Tipped`).
  - a **link** goes to the evidence (a Try, a Try's step) or to
    the method in the docs. How anything is counted in general lives in the
    docs, reached from the footer (`Pages.Close`) and nowhere else.
- Never a paragraph of method, commentary or disclaimer on the page. A fact
  about these Tries in particular is the exception: one that changes how a
  number should be read, such as a Check that errored or Tries made from
  uncommitted files, is Auspex's sentence under the header. It is said, not
  explained.

### 3. The exception: a section's note, for someone who knows nothing

Each section has a heading and a short note beside it (`ExamPage.Section`).
Many people who read a report will never write an Exam. Some do not know how
Auspex works, or what an eval is. The note is for them, and it is the one
place a normal-flow page teaches.

A note introduces the concept the section is named for, narrowly, and ties it
to something the reader came to find out. It says what the thing is, in the
reader's terms, and why it matters to their question.

- **About the concept, never about the screen.** Do not narrate the layout
  ("on the left", "hover the word", "each opens the try"). If the screen
  needs that, case 2 applies: fix the screen, or use a tooltip.
- **Still true if the section were laid out differently, or empty.** A note
  that holds a name or a number from this page (`{left} is on the left`) is
  narrating.
- **Not a definition made of other Auspex terms.** "A check is one yes-or-no
  question asked of a finished stage" sends the reader off to look up
  *stage*. Say it in words they already have.
- **For the reader, not the author.** "Add scenarios to…" is advice for
  whoever writes the Exam. Someone reading a report can do nothing with it.
- **One or two sentences.** The same concept gets the same note on every page
  it heads.

The model to follow is Configurations on the Exam page:

> The variations you're trying to test. This can include things you control
> (docs, tools) and things you don't (model, harness).

It says what the thing is and why it is there, gives the reader examples they
will recognise, and describes nothing on the screen.

The example to avoid is Scenarios on the comparison page:

> The baseline is on the left, no-docs on the right. Each side shows its
> typical try, then its lowest and highest. The word between them is how
> no-docs did against the baseline; hover it for what it rests on.

It narrates the screen, holds names from this page, and says nothing about
what a Scenario is or why the reader should care.

### The notes as they stand (2026-12-13)

These were measured against case 3 and then read by the user. **Every note on
the Exam page is fine as it is:** Configurations, Scenarios, Predictions
(it explains the value and introduces the concept) and Stages. Two changed
that day:

- **Analysis** says it is a summary of the findings, in its writer's words,
  before the byline.
- **Checks** was a definition made of other terms that named a Check's
  "role", which appears nowhere on the page. It now says what Checks do and
  why they matter, in the user's words.

The Configuration page's notes were replaced the same day, in the user's
words: Results ("How this configuration is performing", no longer narrating
the row; the measures are to be made to read on their own, `project/todo.md`),
Stages, Predictions, Checks and Tries.

The rest are not yet read:

| page | section | reading |
|---|---|---|
| Index | Exams | a definition made of other terms, then a line narrating the order of the list |
| Comparison | Scenarios | the example to avoid |

## Words

- **Not "in no number"** (the user, 2026-12-17). Say what is left out of
  what: "not counted in the exam's results", "ignored when the counts are
  worked out". The phrase is all over the code's comments and the CLI's
  sentences; bring each over when its text is next edited.
