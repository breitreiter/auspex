# A user the agent can ask

Some work cannot be finished from what the agent is given: the region to
deploy to is in nobody's README, and a careful agent asks. Auspex has no
user of its own to answer. An Exam that wants one brings it as a service
of its Fixture, and the agent asks it by a tool.

`fixtures/asked-model` is a worked one, with `exams/ask-model-harbor`
(nb through Harbor) and `exams/ask-model-bare` (nb bare) as the Exams
that run it for free on Mock. Auspex shipped an *oracle* until
2026-12-28, an answer sheet named by a Stage; an Exam that still names
one is told so, and this is what replaces it.

## When to have one

- **The Exam is about asking.** Does the agent ask when it should, ask
  well, and use the answer? Then give it a user, and say in the Stage's
  prompt that the tool is there. In one look at three vendor agents on
  2026-12-28, an agent that was not told asked by the tool in one Stage
  of six, and otherwise guessed or ended its turn with the question.
- **The work is headless.** In real use nobody is there to answer, and
  the agent has some other way to flag a fault. Leave the user out, and
  put what the agent would have asked for in the prompt.

A Stage still ends when the agent first stops. An agent that ends its
turn with a question, and does not call the tool, is answered by nobody.

## The parts

| Part | Where | What it is |
|---|---|---|
| The user | the Fixture's `services/` | an MCP server over HTTP with one tool, and what the user knows |
| The carrier | the Fixture's `repo/` | a script the agent's MCP config starts, which passes each call to the user |
| The declaration | `fixture.json`, `image.ask` | which tool is the user's, so a call to it is read as kind `ask` |
| The models | `fixture.json`, `image.models` | what the user's own models are; the machine says where they are served |

### The user

A service like any other ([service-fixtures.md](service-fixtures.md)):
it shares the agent's network, so the agent reaches it at `localhost`,
and the agent can read neither its script nor what it knows.
`fixtures/asked-model/services/user.py` answers in two passes. One model
picks the entries of `entries.txt` that bear on the question, and a
second, shown only those, writes the reply:

```
# id | what it is about | what the user knows
region | where we deploy | We deploy to eu-west-7, always.
```

It is built to answer rather than to withhold: a good question that the
author did not foresee should still get what the user knows. Asking
unrealistically broad questions is for a quality Check to penalise, not
for the user to refuse.

The user is yours to change or replace. Auspex asks three things of it:
that it answers MCP's `initialize`, `tools/list` and `tools/call` at the
address the carrier posts to; that it tells conversations apart by the
last part of that address; and that when it cannot answer, it says so as
a failed call and does not make a reply up.

### The carrier

No agent can be pointed at a per-Try address by Auspex, and MCP over
HTTP gives a server no way to tell two conversations apart. So the
checkout holds a small stdio server, `.nb/ask.sh`, which every agent
starts from its own config file and which posts each line to the user:

| Agent | The file that starts it |
|---|---|
| nb | `.nb/mcp.json` |
| Claude Code | `.mcp.json`, and `.claude/settings.json` with `enableAllProjectMcpServers` |
| Qwen Code | `.qwen/settings.json` |
| Codex | `.codex/config.toml` (and `/app` trusted in the machine's `codex.toml`) |

The carrier keeps the conversation's id in `.ask-conversation`, in the
workspace. So the user's memory goes with the workspace: a Stage that
starts fresh starts a new conversation, and the Stages of a chained Exam
share one. The file is left out of every Stage's diff.

There is one user for a Scenario. Stages that need users who know
different things belong in different Scenarios.

### The declaration

```json
"image": { "services": "services", "ask": { "server": "ask", "tool": "user" } }
```

The names are the ones the checkout's config gives the server and the
user gives its tool. Each agent names the call its own way (`ask_user`,
`mcp__ask__user`, `user`); with the declaration all of them are kind
`ask`, in the Try list, in `auspex read` and to a `tool_args` Check that
asks by `kind`. Without it the call is some MCP tool, or on nb and Codex
a tool with no kind, and the Try is lost.

### The models

The Fixture says what each model is, by family and class, and holds no
address and no key ([service-fixtures.md](service-fixtures.md), "A
service that asks a model"). A Try made on another machine, with the
same family and class served from somewhere else, counts beside yours.

## Bare

A bare Try has no services. The Try's setup hook starts the user on the
machine, on a port of its own, and leaves the address in the workspace
as `.ask-address`, where the carrier looks first; the teardown hook
stops it. `exams/ask-model-bare/hooks/` has both. The hook is handed the
same `AUSPEX_MODEL_*` variables a service is.

## Grading

- **What the agent did with the answer** is a Check on the work: plant a
  detail only the user knows (`eu-west-7`) and look for it in the
  result. `result_matches` asks it of what the tool returned.
- **Whether the agent asked** is `tool_args` with `"kind": "ask"`.
- **A user who could not be reached says nothing about the agent.** The
  worked user answers such a call "The user could not be reached." Make
  that an integrity Check, so the Try is left out and never counted
  against the agent:

  ```json
  "user-reached": { "not_result_matches": "The user could not be reached\\.",
                    "description": "no question to the user went unanswered" }
  ```

- **What the user picked and why** is its own record. The worked user
  writes each exchange to a file the Fixture collects (`image.collect`),
  so it is kept with the Try. No Check needs it: the question and the
  reply are in the trajectory.

## What it does not do

- It does not answer an agent that ends its turn to ask.
- Its tokens are counted nowhere.
- A model endpoint on the machine's own loopback is refused, not relayed.
