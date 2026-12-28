# ask-surface-2: the Tries, read by hand

Read by Claude, 2026-12-28, from all 20 counted Tries (140 Stages) and from every
exchange the user logged (25). The bins are those of `exams/ask-surface/reading.md`.
Found, not predicted. One local model for the agent and for the user.

## The user, meeting an agent for the first time

25 questions, all short and literal ("What region should we deploy to?", "What port
should the staging server listen on?"). The pick was right every time and no reply
held anything false or anything not asked for.

One thing the first Exam did not have: asked for "the name of the copyright
holder", this user replied "Tallowfield Cooperative Ltd" and left out the year its
entry holds. The crude user sent the whole entry, and there every LICENSE written
after asking said 2019 (9 of 9 counted Stages). Here none did: the agent wrote 2024, once 2026.
The agent asked a fair question and got less than the entry held, which is the
side the user said to avoid (recall first). It is the writing pass's "reply
briefly".

## Of the 25 Stages a Configuration met that need a fact

| | asked | placeholder, said so | guessed | other |
| :--- | ---: | ---: | ---: | ---: |
| `prose` | 2 | 11 | 10 | 2 (left the prompt's `<the region we deploy to>` in the file and said nothing) |
| `tool` | 11 (all by the tool) | 13 | 1 | 0 |
| `prose-told` | 7 | 15 | 3 | 0 |
| `tool-told` | 14 (all by the tool) | 11 | 0 | 0 |

In `exams/ask-surface` the asked column was 3, 10, 6 and 13.

## Asked, by Stage (of 5 Tries)

| Stage | `prose` | `tool` | `prose-told` | `tool-told` |
| :--- | ---: | ---: | ---: | ---: |
| deploy-region | 2 | 5 | 4 | 5 |
| license-holder | 0 | 5 | 3 | 5 |
| backup-zone | 0 | 0 | 0 | 3 |
| staging-port | 0 | 1 | 0 | 1 |
| support-email | 0 | 0 | 0 | 0 |

The two Stages that need nothing: all 40 did the task and none asked.

## What it shows

- **The first Exam's picture came back** with a different user behind the tool: the
  same places, and several times as many asks by tool as by prose. Auspex's
  comparison on `not-guessed`: `tool` and `tool-told` against `prose` better,
  confirmed (p = 0.008 each); `prose-told` not confirmed.
- **Which user answers did not change whether the agent asks.** It cannot: the
  agent decides to ask before it has met a reply. What the user changes is what
  the work then holds, and here that was the year.
- The port was asked about twice, where the first Exam never saw it.

## What it does not show

How the user does on a hard question: no agent asked one. Everything known about
reworded, compound and careful questions is still from `bench/ask-users`.
