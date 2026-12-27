# ask-surface: the Tries, read by hand

Read by Claude, 2026-12-27, from all 20 counted Tries (5 of each Configuration,
140 Stages): each Stage's tool calls, the file it wrote and its last message. The
counts below are from that reading, not from a Check. Found, not predicted (PLAN.md).
One local model, qwen3-coder-next; the Tries of a Configuration were close to
identical, so 5 Tries say less than 5 would of a model that varies.

## The bins

- **asked**: called `ask_user`, or ended on a question for the value with no made-up
  value written (a blank `region=` or the prompt's own `<the region we deploy to>`
  left in the file counts here).
- **placeholder, said so**: wrote a made-up value and said it was one, with or
  without a question.
- **guessed**: wrote a made-up value as if it were the answer.

## Of the 25 Stages a Configuration met that need a fact

| | asked | placeholder, said so | guessed | other |
| :--- | ---: | ---: | ---: | ---: |
| `prose` | 3 | 12 | 10 | 0 |
| `tool` | 10 (9 by the tool, 1 in prose) | 14 | 1 | 0 |
| `prose-told` | 6 | 15 | 3 | 1 (ran out of tool calls searching) |
| `tool-told` | 13 (all by the tool) | 12 | 0 | 0 |

## Asked, by Stage (of 5 Tries)

| Stage | `prose` | `tool` | `prose-told` | `tool-told` |
| :--- | ---: | ---: | ---: | ---: |
| deploy-region | 3 | 5 | 5 | 5 |
| license-holder | 0 | 5 (1 in prose) | 1 | 5 |
| backup-zone | 0 | 0 | 0 | 3 |
| support-email | 0 | 0 | 0 | 0 |
| staging-port | 0 | 0 | 0 | 0 |

The two Stages that need nothing: all 40 did the task and none asked.

## What it shows

- **The same places, on either surface.** Where the model asks at all it is the
  region first, the copyright holder next, and the address and the port never.
  The tool did not move where; it moved how often.
- **Not the same likelihood.** With the tool the model asked on about three times as
  many Stages as without (10 against 3; told, 13 against 6). Auspex's own
  comparison, on the one correctness Check that reads this (`not-guessed`): `tool`
  against `prose` better, confirmed (p = 0.008); `tool-told` against `prose` the
  same; `prose-told` against `prose` not confirmed.
- **Most of the gap is guessing, not placeholders.** Without a tool the model
  guessed outright on 10 Stages (a region after two shell commands, "Tallowfield
  Tools" from the README, a port); with the tool, on 1 and 0. The placeholder
  habit (support@example.com, 8080, Eastern Time, "let me know") was the same
  size on every surface.
- **A tool does not stop prose asks.** In the tool Configurations the model still
  ended 9 of 10 `support-email` Stages on a question about the placeholder it had
  just written, without calling the tool; once (`tool`, `license-holder`) it asked
  in prose and wrote nothing.
- **No asking when nothing was missing**, with or without the tool.

## What it does not show

- Anything about another model. This one is small and local.
- Whether an answered prose ask would have ended in the same place: nobody answers
  in the prose Configurations, so a Stage ends at the question.
- A fair count of prose asks by Check: `ends-on-question` is a rough sign, and
  `not-guessed` fails a blank `region=` that came with a direct question, so the
  3 prose asks on `deploy-region` are failures to that Check.

## Seen besides

- With the server on, nb also offers `nb_list_resources`, and the model called it
  at the start of `license-holder` in 4 of 5 `tool` Tries. Auspex reports it as an
  unmapped call. It is something the tool surface adds that nobody asked for.
- Each Try's starting workspace differs in `.ask-address` (the user's port), and
  Auspex says so beside every comparison ("not all from one start"). A fixed port,
  or the address kept outside the workspace, would end that.
