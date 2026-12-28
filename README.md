# Auspex

**See how AI agents behave with what you built.**

Agents are reading your docs and your website. They're using your API, CLI
or MCP server. Auspex measures whether what you built helped an agent
reach a goal or a correct answer, and whether your last change made it
better or worse.

You describe the work and what "done" looks like. Auspex runs real agents
at it in sandboxed environments, several times each, grades every try with
checks you can read, and says what changed and whether so few tries can
confirm it.

## Why measure

The thing you shipped for agents is often not used at all. An agent says
it is done when it is not, and its own summary tells you what it planned,
not what it did. A fix that works for one model and harness may not hold
for the next version. Models are non-deterministic, so one good attempt in
your own setup says little about what your users' agents will do.

Auspex measures outcomes, efficiency and unwanted side effects across
the agents your users actually have, and keeps the comparison honest:
one good attempt doesn't mean the problem is gone.

## What it runs

- **Coding agents.** Claude Code, Codex and Qwen Code run through
  [Harbor](https://github.com/harbor-framework/harbor), one container
  per try, each pinned to a version. Each try gets a fresh checkout of a
  fixture repository, with your MCP server, skill, docs or prompt laid
  into it or served beside it. What is under test is declared as configurations,
  each whole and named: who does the work, what it sets and the files it
  lays. One made `from` another says only what it changes, so two
  configurations that differ only in the docs measure the docs.
- **Assistants and conversations.** For an in-product assistant, a
  chatbot or a headless job, Auspex bundles a lightweight harness: you
  supply the system prompt, the tools and the model, from any local or
  hosted provider. A fixture can bring a simulated user, who knows what
  the prompt did not say and whom the agent asks by a tool
  ([docs/simulated-user.md](docs/simulated-user.md)).

## How it grades

A check is one yes-or-no question asked of a finished stage of a try.
Three kinds mix as an exam needs:

- **Static**, no model: how it ended, turns and tool calls, wall
  time, whether the diff stayed in scope, your own tests against the
  result.
- **Judge**: a model sees one named window of the transcript and one
  question. It must answer with quotes, every quote is verified against
  the window, and several votes must agree. A split is undecided, never
  a default.
- **Classifier**: a typed classifier reads the window and returns a label
  with a probability, against a threshold.

Auspex counts turns, tool calls and how a stage ended from the trajectory
itself, never from the agent's own report.

## The report

Numbers as files (`stats.json`, `results.jsonl`) and a plain markdown
summary, with a viewer (`View/`) for reading tries, transcripts and
comparisons on a page. Every configuration is compared with the one
the exam names as its baseline, try against try, in each scenario and read across
them: better, worse or the same, and whether the tries made can confirm
it. A comparison says what it could not have
shown, so "no difference" can't stand in for "couldn't tell". No model
writes any of it; a judge's role ends at a label and a quote.

`auspex compare` and `auspex coverage` give the same answers as JSON,
for a coding agent answering a person.

Two exams are published, tries and transcripts included, at
[app.auspex.bot](https://app.auspex.bot), and the site is
[auspex.bot](https://auspex.bot).

## Install

On Linux (x64 or arm64), with git and OpenSSL 3, and no .NET:

```bash
curl -fsSL https://raw.githubusercontent.com/breitreiter/auspex/master/install.sh | sh
git clone --branch "v$(auspex --version | cut -d' ' -f2)" https://github.com/breitreiter/auspex && cd auspex
auspex setup
```

The installer puts `auspex`, the viewer `auspex-view` and its bundled
harness `nb` in `~/.local/bin`; the clone, at the release you installed,
holds the docs, the skills and the example exams. Running
coding agents also needs rootless podman (the only engine; Docker was
taken out on 2026-12-01) and uv. macOS and Windows are not supported; to try them, build
from source with the .NET 10 SDK, as
[`docs/agent.md`](docs/agent.md) shows.

`auspex setup` writes this machine's first config and, from then on,
asks you for each key the config names and nothing sets. Your coding
agent writes the config and names a key as `${NAME}`; you type the key
in your own terminal, where nothing is shown, and it goes to a file in
your user profile, never to the repository or the agent. The full walk
through is in [`docs/agent.md`](docs/agent.md).

## Get started

[`docs/agent.md`](docs/agent.md) goes from an install to
a first report in three steps:

1. **The playground** ([`exams/playground`](exams/playground)): a
   scripted exam on a small TypeScript CLI. No model, no key.
2. **A real model** ([`exams/readme-answers`](exams/readme-answers)):
   two versions of a README compared on a free hosted model. A
   documentation change, measured.
3. **Your own exam**, planned with your coding agent using the skill in
   [`skills/auspex-exam/`](skills/auspex-exam/).

The loop is always the same:

```bash
auspex run <exam>      # makes the tries the exam lacks; after a crash, the same command makes what was lost
auspex grade <exam>
auspex report <exam>   # reports/<exam>/explore/summary.md
```

## Documentation

- [`docs/agent.md`](docs/agent.md): install to first report, for you and your agent
- [`docs/cli.md`](docs/cli.md): every command and flag; tries, what is compared, the report
- [`docs/configuration.md`](docs/configuration.md): exams, stages, configurations and labels, fixtures, checks, judges, and the machine's config
- [`docs/network.md`](docs/network.md): what a coding agent's container can reach, and why
- [`docs/service-fixtures.md`](docs/service-fixtures.md): a fixture that brings an API or a docs site the agent can call and cannot read
- [`docs/simulated-user.md`](docs/simulated-user.md): a user the agent can ask, as a service of the fixture
- [`docs/podman.md`](docs/podman.md): running coding agents on rootless podman, the one engine
- [`docs/porting-to-agent-neutral.md`](docs/porting-to-agent-neutral.md): what a fixture needs for a coding agent to run in it
- [`docs/porting-from-suites.md`](docs/porting-from-suites.md): moving an exam of the earlier shapes (suites, variants, axes) to stages and configurations

## What it is not

- **Not a cloud service.** Exams, transcripts, verdicts and reports are
  files in your repository. The only network traffic is the agents' model
  calls and the judge's.
- **Not a leaderboard.** The question is never which agent is best. It is
  whether what you built works for the agents your users have, and
  whether your last change helped.

## License

MIT.
