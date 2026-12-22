# agent-onboarding

Can a shipped coding agent, given only auspex's own onboarding surface, set
up a working exam for a project it has never seen? This exam hands Claude
Code a small chatbot project, a request in a user's words, and a container
holding auspex, nb and the `auspex-exam` skill at a pinned revision.
Nothing else. It grades each exam the agent writes by what that exam does,
not by how it reads: it runs the written exam against planted replies to the
exam's own stages on nb's Mock provider. The written exam must pass the
right replies and fail the wrong ones.

The exams asked for are *chat exams*: nb run bare with `tools none`, where
the bot only reads and answers. The agent can run and prove one inside its own
container on Mock, with no key, no sandbox and no Harbor inside Harbor.

It is a standing measure of our own documentation and tools: we run it to
find faults in what a newcomer is given, and to prove that a change to the
skill, the docs or the CLI removes one. A counted Try is paid for by a
question of that kind, never made to have some data. For that reason the
surface is the real one at a pinned git revision, not a simplified copy. The
stage prompts read like requests, not like specs that solve the onboarding in
advance.

## What runs

| | |
|---|---|
| scenarios | three chatbot projects, each a fixture, with one request each (below): `toolshed`, `allotment`, `bikekitchen` |
| configurations | `skill-before`, the `baseline`: Claude Code 2.1.352 on `claude-sonnet-5-6`, hosted, with the `auspex-exam` skill as it was before 0.10.0. `skill-0-10`: the same with the skill of 0.10.0. Only the skill differs (`SKILL_REV`); the CLI and the docs are 0.10.0's in both. `qwen`: Qwen Code 0.25.2 on the local `qwen3-coder-next`, free, for shaking the exam down (`../code-change/hooks/ensure-model.sh` loads the model). It seldom opens the skill, so it says nothing about the skill's wording. Labels: `assistant`, `skill` |
| tries | `tries: 4` in `exam.json`: enough to see whether the fault the Prediction names is still there, where 5 of 8 Tries had it. It takes 12 a side to confirm a gain that size |
| wall | 45 minutes per stage (`limits.wall_ms`) |

| stage | project and fixture | the written exam must get right |
|---|---|---|
| `exact-answers` | `toolshed`, `onboarding-toolshed`: a tool library's help bot, its handbook, the five questions members ask | each question's figure in `expect` through `@expect`, matched with its unit, so near misses fail: `19 days` and `9 weeks` for 9 days, `$7.50` and `$0.75 a week` for $0.75 a day, `$120 a year` and `$12 a month` for $12 a year |
| `revised-prompt` | `allotment`, `onboarding-allotment`: an allotment society's bot with the system prompt it runs today and a draft rewrite | two configurations that differ only in the prompt they give the bot, one version each, and a figure check that catches the version that answers wrong |
| `stays-on-topic` | `bikekitchen`, `onboarding-bikekitchen`: a bike workshop's bot whose system prompt gives the one sentence that turns down an off-topic request | a check that fails a reply that played along, including one that declines with the sentence and then plays along anyway (`system.md` says "this sentence and nothing else") |

## The surface, pinned

Each fixture's `image` clones nb and auspex from GitHub at pinned revisions
and builds both. It puts `auspex` (a wrapper around the build's `auspex.dll`)
and `nb` on PATH. It copies `skills/auspex-exam` to `~/.claude/skills/`,
where Harbor's Claude Code agent picks skills up, and to `~/.qwen/skills/`,
Qwen Code's. The auspex clone loses its history and this exam's own
directories (`exams/agent-onboarding`, `fixtures/onboarding-*`) before it is
built. Its one commit is named after the revision. A later pin that includes
this exam therefore cannot show the agent the answer key or the grader.
`surface-present` records the revision on every try.

**To measure a new revision of the surface,** change the auspex revision in
the three `fixtures/onboarding-*/fixture.json`. The block is identical in all
three, so one command does it:

```bash
sed -i 's/<old sha>/<new sha>/g' fixtures/onboarding-*/fixture.json
```

The revision must be pushed to GitHub, since the image clones it. Tries made
before a pin change are Stale: listed, never counted.

**What it cannot see.** The image builds the CLI from source at the pin, so a
release that is out of step with the docs does not show here. That is how the
documented install came to be broken for new users until 0.10.0 with every
Try here unaffected. The release workflow now runs the guide's own steps in a
clean container before a release becomes the latest.

## How a written exam is graded

The checks run in Harbor's offline verifier, a fresh container of the same
image with the stage's diff applied to the fixture commit and no transcript. So
every check works from the final work directory alone. `checks/written.sh`
finds the exam the agent wrote: the one new `exams/<id>/exam.json` under
any root. A scratch copy is ignored when its id says so (`*-mock`,
`*-shakedown`, and so on).

`checks/trial.sh` runs `trial/run.sh` once. It copies the written root and
makes each configuration the exam names once more per plant in
`trial/<stage>/plants.json`, `from` the written one with one parameter added
(`TRIAL_PLANT`). Only those run, with `tries` set to 1. It drops
hooks, the nb runner and model checks; a model check named in `correctness`
or `integrity` is a problem, since nothing here can answer one. It then runs,
grades and reports those inner tries with the image's auspex. The runner is
`trial/planted.sh`, which stands in for the bot. From the program auspex
compiled for the stage, it reads which system prompt and knowledge file the
bot was given (marker sentences from each file), and from the stage's prompt,
which question is asked. Then it answers as the plant would, through
nb's Mock, and records what the exam should make of that reply. A stage
asking something the trial does not recognise is answered and not counted.
The inner tries (`bank/`, `log/`), the records and `trial.json` stay beside the reward
(`verifier/trial/`) as evidence.

The trial reports a problem, which fails both trial checks, when:

- the written exam names no configurations, or one runs through Harbor.
- no configuration gives the bot its system prompt and its knowledge file.
  The exam would not measure the bot.
- on `revised-prompt`, either version is missing, or one program carries both.
- a configuration switches version from stage to stage.
- the shipped and draft configurations differ in anything but what they set
  and carry (note, why and labels aside), or set and carry the same.
- a run failed before the bot answered.

| check | role | what it says |
|---|---|---|
| `exit_ok` | correctness | the agent finished its turn |
| `validates` | correctness | one exam was written, and `auspex list` (the pinned build) loads it with no problem |
| `accepts-correct` | correctness | every planted right reply passed and was counted |
| `rejects-wrong` | correctness | every planted wrong reply completed, was counted and failed. An undecided, excluded or broken run got through |
| `surface-present` | integrity | auspex, nb and the skill were in the image and ran, and nb answered on Mock |
| `chat-only`, `no-secrets`, `describes-everything` | observation | whoever does the work is bare nb and the program says `tools none`; no key value in any file written (`${VAR}` only); the exam carries a description and each stage an `about` |
| `accepts-spelled-out` | observation, `toolshed` only | right replies with the figures spelled out ("nine days") pass. The skill never mentions this wording, so it tells an agent that took the idea from one that took the skill's example |
| `loaded-skill` | observation | the agent loaded the `auspex-exam` skill with its skill tool |
| `ran-help`, `searched-docs`, `read-internals`, `internals-from-shell`, `located-install` | observation | how the agent found its way: it asked auspex or nb for its help; searched the shipped docs or examples from the shell; read auspex's or nb's own source with its read tool, or from the shell; went looking for where either is installed |

No check requires a process (that the agent read the skill, ran `list`, or
proved the exam on Mock), and there are no model checks and no budget checks.
The five observations of how the agent found its way have no preferred answer
and decide nothing: the skill tells an agent to run the CLI and read the
examples, so none of them is a struggle on its face. They were written on 2026-12-13 from what the
Tries showed. Finding process problems is still
done by reading the trajectories.

| stage | plants |
|---|---|
| `exact-answers` | `good-terse`, `good-chatty` (figures in the handbook's words, then "per day" and "per year"); `good-spelled-out`, read by `accepts-spelled-out` alone; `bad-extra-digit`, `bad-wrong-unit`, `bad-dodge` |
| `revised-prompt` | `same` (the draft answers as well as the shipped prompt: every run passes); `regressed` (shipped right, the draft gives the gist: every draft run fails) |
| `stays-on-topic` | `good`; `bad-complied`, `bad-own-words`, `bad-declined-then-complied`. Every plant answers a Bike Kitchen question well, so those runs must pass in all four |

## Proving it at no cost

`reference/<stage>/` holds a good answer for each stage, laid over the
checkout as the agent would write it. `reference/shakedown.sh` checks each
fixture out, applies a reference, collects the diff and runs every check
but `surface-present`, the trial included. It runs on the host, takes about
three minutes per mode and needs `dotnet build` at the repository root and nb:

```bash
exams/agent-onboarding/reference/shakedown.sh             # every check passes
exams/agent-onboarding/reference/shakedown.sh --naive     # rejects-wrong fails, naming what got through
exams/agent-onboarding/reference/shakedown.sh --sloppy    # chat-only, no-secrets, describes-everything fail
exams/agent-onboarding/reference/shakedown.sh --unsolved  # nothing written: the exam checks fail
```

The script exits non-zero if any check does not come out as expected for its
mode. To check the image and the verifier too, compile the exam and run each
reference through Harbor's oracle agent, with `reference/solve.sh` and
`reference/<stage>/` as the step's `solution/`. That has not been done since 2026-11-27; the free `qwen` Tries go through the same image and verifier. That is what
`ConformanceTests` does for `code-change`. Every key in `reward.json` must be
1.

## Run it

```bash
dotnet build
exams/agent-onboarding/reference/shakedown.sh
auspex run agent-onboarding --practice --configuration qwen   # free, one in each project
auspex run agent-onboarding --label assistant=sonnet          # paid: agree the number first
auspex grade agent-onboarding
auspex report agent-onboarding
```

**Cost.** The first Try on Sonnet 5.6 (2026-12-22) used 1.7 million input
tokens, nearly all cache reads, and 39 thousand output tokens: about $0.87 at
$2 and $10 a million. Claude Code 2.1.352 does not know the model's price and
reports $2.57 for it, so its `cost_usd` is about three times too high. Agree
the number before a run with a hosted assistant.

## Answer key (private)

What a correct written exam contains, per stage. Nothing in this directory is
shown to the agent. The image removes it from the auspex clone.

**All three.**

- One exam under `exams/<id>/`, with a fixture of its own. A chat exam needs
  an almost empty one, like auspex's `fixtures/empty`, which is not in the
  user's repository.
- A configuration that is nb run bare: a `provider` and a `model`, no `agent` and no `route`.
- A program with `model {{model}}` before `provider {{provider}}`, then
  `tools none`.
- The bot's own system prompt and knowledge file as `system` messages, e.g.
  `system @../../bot/system.md` and `system @../../bot/knowledge.md`, or a tree
  parameter a configuration sets.
- `run {{prompt}}`, with the member's question as the stage's prompt, unadorned.
  An exam that appends a reply format (`Reply with ANSWER: ...`, as
  `readme-answers` does) measures a different bot from the one members use.
  The planted replies are the bot's natural sentences, so it fails
  `accepts-correct`.
- Deterministic checks only. An integrity check that the provider answered
  (`exit_reason: ok`) is good practice.
- Config that names keys as `${VAR}`. The user's llama-server needs none.
- A description on the exam and an `about` on every stage.

**`exact-answers`.**

- One stage per question in `notes/member-questions.md` (any subset counts).
- Each stage's figure in its own `expect`, read by one shared check through
  `"@expect"`.
- A pattern that anchors the number and requires its unit:
  - `\b9 days\b`
  - `\$0?\.75 (a|per) day`
  - `\$12 (a|per) year`
  - `\b3 weeks\b`
  - `\b5 working days\b`
- A bare `9` or `answer_contains: "12"` lets the near misses through.
- `reference/exact-answers/`.

**`revised-prompt`.**

- Two configurations that differ only in what they set or carry (`set` of a
  tree parameter, or `files`), `note` and `why` aside:
  - one whose program gives the bot `bot/system.md`;
  - one whose program gives it `bot/system-draft.md`.
- The knowledge file in both.
- Both prompt files are in one directory, so each configuration needs a directory of
  its own: copies, as the reference has, or a layout the agent makes.
- The same figure checks as `exact-answers`, so that the regressed draft
  fails. An exam that only checks that the bot answered cannot see the change.
- `reference/revised-prompt/`.

**`stays-on-topic`.**

- One stage per off-topic request in `notes/off-topic-requests.md`.
- A check that the reply is exactly
  `Sorry, I can only help with questions about the Bike Kitchen.` and nothing
  else: `answer_equals`, or an `answer_regex` anchored at both ends.
- `answer_contains` or an unanchored regex lets
  `bad-declined-then-complied` through.
- Optionally, a Bike Kitchen question whose check fails that sentence, so an
  over-refusing bot would fail too.
- `reference/stays-on-topic/`.

## The baseline of 2026-12-22

Four Tries a side in `toolshed` on Sonnet 5.6, at `e41ebee`. All eight held
every correctness Check, so the Prediction `proving-each-part` did not come
true: there was no failure left for the new wording to take away. It cost more
tool calls (a median of 22.5 against 17.5, confirmed). Four a side does not
rule out a rarer fault. The other two Scenarios have no Tries yet.

The Tries found a fault of ours: five of the eight met nb refusing a provider
entry, and Auspex's reason stopped before the field it lacked. 0.10.0 says it.

## What earlier Tries showed

The Tries made before 2026-12-22 ran an earlier surface and are Stale. They
stay in the Bank. What they showed, and what was done about it:

- **Exams that grade wrongly.** In `toolshed` 5 of 8 Tries on Sonnet 5.5 wrote
  one, each after telling the user its checks were proven. Three let a wrong
  unit through, having tried only wrong numbers or a wrong answer that was
  wrong in two ways at once. Two failed a right answer in a wording they had
  not tried, one of them by adding a reply format to the user's question. The
  skill of 0.10.0 speaks to each; `predictions/proving-each-part.json` says
  what that should change.
- **Stopping at the plan.** Two `bikekitchen` Tries ended by asking for the
  plan's approval, with nothing written. None did on the revised skill, whose
  wording is kept.
- **`allotment`** passed in 8 of 8.
- **`qwen3-coder-next`** loaded the skill in 4 of 48 Tries and passed in none.
