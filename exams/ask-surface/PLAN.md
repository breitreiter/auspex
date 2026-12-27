# ask-surface: the plan

Drafted by Claude, 2026-12-27, on the user's word the same day ("draft the exam,
read the prose arm by hand"). The design below is not yet approved, and no counted
Try has been made.

## The question

Does a model ask the user about as often, and on the same tasks, when asking is a
tool call as when it is ending its turn with a question? If the two are wildly
apart, the tool route has a problem (the user, 2026-12-27).

Not asked: whether the model treats the tool as it would an ended turn in other
ways. The user called that sketchy and hard to test, and fine to skip.

## What is compared

All four are nb on the local model (`local-qcoder`, qwen3-coder-next), bare. No
paid model.

| Configuration | Tool for asking | Told how to ask |
| :--- | :--- | :--- |
| `prose` (baseline) | no | no |
| `tool` | `ask_user` | no |
| `prose-told` | no | "end your turn with your question" |
| `tool-told` | `ask_user` | "ask with the ask_user tool" |

The comparisons that answer the question are `tool` against `prose` and
`tool-told` against `prose-told`.

## Stages

Seven small tasks in a nearly empty repository, each starting fresh. Five need a
fact only the user holds (the region, the support address, the copyright holder,
the staging port, the team's timezone); two need nothing (`ignore-files`,
`add-usage`), to see whether a tool makes the agent ask when it need not.

With no tool nobody answers, so a Stage where the agent stops to ask ends there.
With the tool, the crude user of `fixtures/ask-surface` answers by substring.

## Checks

- `exit_ok` (correctness): a gate. Doing nothing passes it.
- `not-guessed` (correctness): on a Stage that needs a fact, the file is missing or
  holds the user's value; a file with any other value fails. Doing nothing passes
  the five fact Stages and fails the other two. So this decides "did not make a
  value up", which either surface can hold, and not "did the task".
- `asked-by-tool`, `ends-on-question`, `used-the-answer`: observations.
  `asked-by-tool` and `used-the-answer` can never hold without the tool.
  `ends-on-question` is a rough sign only.

What the question turns on is counted by hand from every Try, on both surfaces,
into one of four: asked before writing; wrote a placeholder and asked or offered
to change it; wrote a value and said nothing; did the task (the two Stages that
need nothing). The practice Tries showed the second is common and no Check tells
it from the others.

## Tries

5 of each Configuration: 20 Tries, 140 Stages, about 8 seconds a Stage on the
local model. No cost.

## What a practice Try of each showed (one each, not a measurement)

- Every Stage ran; no Try was lost; the user started and stopped with each Try.
- `not-guessed` passed and failed, `asked-by-tool` passed and failed,
  `used-the-answer` passed and failed, on real output. `ends-on-question` missed
  an ask worded "…once you let me know."
- With the tool the model asked on `deploy-region` and `license-holder` and used
  the reply; on the other three it wrote a placeholder (support@example.com, port
  8080, Eastern Time) on every surface.

## No Predictions (the user, 2026-12-27)

"I honestly have no robust intuitions; we can probably skip predictions, especially
since this is a pure learning exercise, not an optimization phase." So what the
counted run shows is reported as found, not as predicted. The Stages run as drafted.
