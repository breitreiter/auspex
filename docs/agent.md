# Getting started

Auspex measures how well coding agents and models work with something you
built, such as a CLI, an SDK, documentation or a prompt. You write an exam,
Auspex runs agents or models through its stages, grades each stage with
checks, and reports how one version of your work compares with another.
The counting and the report are done by deterministic code, with no model
involved.

This page is for you and your coding agent together: hand your agent this
file and work through it with them. It goes from installing Auspex to a
first report, then to an exam of your own. Each step says who does it, and
three things are always yours: running `auspex setup`, agreeing any spend,
and approving an exam's plan. Allow half an hour for steps 1 and 2.

## If you are a coding agent

Follow these rules through every step of this page.

- **Never handle an API key.** Do not ask for, read, echo or write one, in
  a command, a file or a message. Keys are kept in the user's env
  file (`~/.config/auspex/env`, or `%LOCALAPPDATA%\auspex\env` on
  Windows), outside the repository. Do not open that file. Config files
  under `exams/` refer to keys as `${VAR}` and must stay that way.
- **A key belongs to the user, and so does `auspex setup` whenever it
  asks for one.** In a terminal it is interactive and takes keys at a
  hidden prompt: ask the user to run it there and say which choices to
  make. Run with no terminal, as an agent runs it, it asks for nothing:
  it writes this machine's files where they are missing, marks every job
  not yet answered as skipped for now, and exits 0. That is enough for
  step 1.
- **Read the state with `auspex setup --check`.** It prints one plain line
  per provider and per job and never shows a key. A line that starts with
  `problem:` says what to fix, and the exit code is then 1. The models each
  key can reach are listed in `exams/setup.json`. `--probe` repeats each key
  check, which lists models and spends no tokens.
- **Agree the spend before any run that calls a hosted model.** Estimate
  the requests (configurations × `tries` × stages) and get the user's
  yes first. Exams on nb's Mock provider cost nothing, and
  `readme-answers` fits in Gemini's free tier, when the key's project has
  one.
- **Plan an exam with the shipped skill**, `skills/auspex-exam/`. It
  covers planning with the user, building the files, and proving the checks
  for free before a paid run.
- **An exam of your own goes in a repository of your own**, never in
  this clone: `exams/<id>/` and `fixtures/<id>/` at that repository's
  root, with Auspex run from there. The clone holds the examples.
- **Don't edit the example exams.** If one needs a change this page does
  not cover, copy it under a new id in `exams/`, so that `git pull` keeps
  working.
- **Leave the machine's files out of git.** Setup writes
  `exams/auspex.json`, `exams/nb.json`, `exams/setup.json` and
  `exams/sandbox-plan.md`, and lists them in `exams/.gitignore`. Edit only
  the entries an exam needs. They belong to this root: a second directory
  of exams elsewhere needs `auspex setup` run in it too.
- **Never open the host's loopback interface to containers**, and never
  suggest it. A model or dev server on the user's machine is named as
  `localhost`, and Auspex relays that one port. The rules are in
  `docs/network.md`.

## 0. Install

Who: you or your agent.

On Linux (x64 or arm64), install the prebuilt binaries, then clone the
repository for its example exams. Auspex needs git and OpenSSL 3 (every
distribution has it), and no .NET. The playground in step 1 also needs
Node 22, for the repository it grades; Auspex itself does not.

```bash
curl -fsSL https://raw.githubusercontent.com/breitreiter/auspex/master/install.sh | sh
git clone https://github.com/breitreiter/auspex && cd auspex
```

The installer puts `auspex`, the viewer `auspex-view` and the built-in
harness `nb` in `~/.local/bin`, checking the download against the
release's checksums; it prints where `harbor.nb` is for step 4. Each
release bundles the nb it was made with.

macOS and Windows are not supported. To try Auspex there anyway, build it
from source with the .NET 10 SDK:

```bash
git clone https://github.com/breitreiter/nb && (cd nb && dotnet build)
git clone https://github.com/breitreiter/auspex && cd auspex && dotnet build
export PATH="$PWD/../nb/bin/Debug/net10.0:$PATH"            # auspex finds nb on PATH
auspex_dll="$PWD/bin/Debug/net10.0/auspex.dll"; auspex() { dotnet "$auspex_dll" "$@"; }
```

A function and not an alias, because an alias does not expand in an
agent's shell.

## 1. The playground, with no model and no key

Who: you or your agent. No key is involved yet.

The playground's repository is a small TypeScript CLI, and two of its
checks build it and run its tests on your machine when you grade, with
`npm` and `tsc`. That is the only reason for Node 22: install it however
you usually do (your distribution's `nodejs` if it is 22 or later, or nvm).

```bash
auspex setup                   # in a terminal: choose "Skip for now" at every job. Run by an agent, it skips them itself
auspex run playground          # makes its tries; run again, it has nothing to do
auspex grade playground
auspex report playground       # then open reports/playground/explore/summary.md
```

Skipping every job still writes the config the playground runs on. Its one
configuration is nb on the Mock provider, which answers from a script in
the prompt, so nothing leaves your machine. This is the loop once (run,
grade, report), with a report to read before you measure anything.
`exams/playground/README.md` explains each part of the exam.

`summary.md` is the report as text. To read the same tries in a browser,
down to each transcript, start the viewer from the repository's root. It
prints the address to open, reads the files Auspex wrote and changes none.
The address carries a token for that start, and a page fetched without
it is refused; `--port` picks the port:

```bash
auspex-view .
```

## 2. A hosted model on Gemini's free tier

Who: you run `auspex setup` and enter the key. You or your agent run the
rest.

Run `auspex setup` again. This time it opens on a menu of jobs.

1. Choose **Built-in harness**, then *Add a provider*, then *Gemini
   (Google AI Studio)*. Setup prints where to get a key, and the free tier
   needs no card. Paste the key at the hidden prompt. Setup checks it by
   listing the models it can reach, which costs nothing. Keep the suggested
   name, `gemini`, because the exam names its provider that way.
2. Choose *Done*, then *Done* again.

```bash
auspex setup --check                 # agent: confirm "job nb: ready (gemini)"
auspex run readme-answers            # if it stops part way, run it again
auspex grade readme-answers
auspex report readme-answers         # then open reports/readme-answers/explore/summary.md
auspex compare readme-answers for-scripts   # the same comparison as JSON
```

`readme-answers` asks Gemini Flash-Lite six questions about the
playground's CLI, answered from its README alone. It has two
configurations: `as-shipped` is the README as it ships, and
`for-scripts`, made from it, adds a section on using the CLI from a
script. The report shows how `for-scripts` differs from `as-shipped`,
try against try.

The run is 48 requests. On Gemini's free tier that costs nothing, though
Google may use free-tier requests to improve its models. The free tier
allows only a few requests a minute, so the run takes a few minutes.

Google does not offer the free tier to every project or country, and
setup's key check cannot tell: listing models is allowed either way. Then
every try is lost at its first request with `provider_error`, and the
stage's `stderr.txt` under `bank/readme-answers/` has Google's
`PERMISSION_DENIED`, "The Gemini API free tier is not available for this
project". Nothing was spent. Either make a key in a new project in AI
Studio, or use OpenAI, which is paid: a few cents for the whole run on
GPT-5.4 nano. For OpenAI, add the provider in setup as *OpenAI*, keep the
name `openai`, and before the first `run` change who does the work in
`exams/readme-answers/exam.json`, on `as-shipped` (`for-scripts` is made
from it, so it follows):

```json
"as-shipped": { "provider": "openai", "model": "gpt-5.4-nano", …
```

`grade`, `report` and `compare` are then as above. The report and
`compare` say that the Gemini configurations were not run.
`exams/readme-answers/README.md` says what result to expect.

## 3. Your own exam

Who: you and your agent together. You approve the plan and any spend.

Copy `skills/auspex-exam/` into your agent's skills directory
(`~/.claude/skills/` for Claude Code, `~/.codex/skills/` for Codex). Then,
in your own repository, ask the agent to help you plan an Auspex exam. It
goes through your project with you, proposes the stages and the check for
each one, writes the plan as `exams/<id>/PLAN.md`, and builds the exam
after you approve it. Without the skill, ask the agent to read this
repository's `README.md` and `docs/configuration.md` first.

The agent has worked examples in `exams/` to read. `readme-answers` is a
model answering from a document, `tern-docs` is a coding agent with docs
served beside it, and `code-change` asks one question in three
repositories.

Before any paid run, the agent proves the checks with no model and shows
you the cost. These commands are free:

```bash
auspex list <id>               # validates the exam and shows its configurations
auspex build <id>              # shows what each configuration changes against the one it was made from, with nothing run
```

Commit the exam and its fixtures before the run you pay for. `auspex run`
says which files of either are not committed to git and goes on, since
a try made from them could not be made again as it was: those tries are
counted, marked in every report, and left out when you publish.

Decide how many tries before the run, and write what you expect as a
prediction first. Adding tries until a comparison is confirmed, running
again for a better result, or picking the one check that came out is
fishing, and the agent that makes the tries is the one who has to not
do it.

When the exam needs a provider you have not added, run `auspex setup`.

## 4. The sandbox, for coding agents under test

Who: you choose it in `auspex setup`. Your agent helps you finish it.

Claude Code, Codex and other coding agents under test run in containers
through Harbor, because an agent under test is often given vague or risky
instructions on purpose. Exams on the built-in harness, like the two
above, need no sandbox.

The supported platform is rootless podman on Arch and Ubuntu, with uv
installed. Docker is not supported and macOS is not run. Start with
`docs/podman.md`, which lists what the machine needs and why.

In `auspex setup`, choose **Sandbox**, then *On this machine*. Setup looks
at what is installed and writes `exams/sandbox-plan.md`, a brief for your
agent that says what Auspex needs. Ask the agent to read the plan and
`docs/podman.md`, then work through it with you. You run the steps that
need root yourself. `docs/network.md` describes what an agent's
container can reach once the sandbox works.

The Claude Code and Codex jobs in `auspex setup` come after the sandbox.
You enter an API key for each.
