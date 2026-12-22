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
three things are always yours: typing a key into `auspex setup`, agreeing
any spend, and approving an exam's plan. Allow half an hour for steps 1 and 2.

## If you are a coding agent

Follow these rules through every step of this page.

- **Never handle an API key.** Do not ask for, read, echo or write one, in
  a command, a file or a message. Keys are kept in the user's env
  file (`~/.config/auspex/env`, or `%LOCALAPPDATA%\auspex\env` on
  Windows), outside the repository. Do not open that file. Config files
  under `exams/` refer to keys as `${VAR}` and must stay that way.
- **You write the config; the user types the key.** A provider, a vendor
  agent's endpoint or a judge is an entry you add to `exams/nb.json` or
  `exams/auspex.json`, with its key written as `${SOME_NAME}`
  (`docs/configuration.md` has the fields). `auspex setup` then reads
  those two files, asks the user for each variable that nothing sets, at
  a prompt that shows nothing (an address as well as a key: every
  variable is treated as a secret), keeps it in their env file and tries
  it. Never write a key itself into a config file: `setup --check` calls
  that a problem.
  Ask the user to run it in their own terminal. Run by you, with no
  terminal, it asks for nothing, says what is not set, and prints the
  line to give the user: the directory and the program in full, because
  `auspex` may be a command in your shell only (a function, a source
  build) and setup works on the directory it is run in. Give them that
  line, not "run `auspex setup`".
- **Read the state with `auspex setup --check`.** It prints one plain line
  per variable the config names and per place a key is used, and never a
  value. A line that starts with `problem:` says what to fix, and the exit
  code is then 1. `--probe` tries every key by listing the models it
  reaches, which spends no tokens, and prints the ids: choose an exam's
  model from those.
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
  not cover, copy it under a new id in `exams/`, so that moving
  the clone to a newer release keeps working.
- **Leave the machine's files out of git.** `exams/auspex.json` and
  `exams/nb.json` are this machine's; setup writes a first copy of each
  where there is none, lists them in `exams/.gitignore` unless git
  already ignores them there, and never edits
  one that exists. Add only the entries an exam needs. They belong to
  this root: a second directory of exams elsewhere has its own.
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
git clone --branch "v$(auspex --version | cut -d' ' -f2)" https://github.com/breitreiter/auspex && cd auspex
```

The installer puts `auspex`, the viewer `auspex-view` and the built-in
harness `nb` in `~/.local/bin`, checking the download against the
release's checksums. Each release bundles the nb it was made with. It
also prints a path for `harbor.nb`: that is for an Exam that runs nb
itself in a container, which none of the steps here does
(`docs/porting-to-agent-neutral.md`).

The clone is taken at the tag of the release you installed, and git says
it is on a "detached HEAD", which is meant: the examples, docs and skills
on `master` may be written for an Auspex that is not released yet. If
`auspex` is not found, the installer has said which directory to add to
`PATH`. To move to a newer release, run the installer again and then, in
the clone:

```bash
git fetch --tags && git checkout "v$(auspex --version | cut -d' ' -f2)"
```

macOS and Windows are not supported. To try Auspex there anyway, build it
from source with the .NET 10 SDK:

```bash
git clone https://github.com/breitreiter/nb && (cd nb && dotnet build)
git clone https://github.com/breitreiter/auspex && cd auspex && dotnet build
export PATH="$PWD/../nb/bin/Debug/net10.0:$PATH"            # auspex finds nb on PATH
auspex_dll="$PWD/bin/Debug/net10.0/auspex.dll"; auspex() { dotnet "$auspex_dll" "$@"; }
view_dll="$PWD/View/bin/Debug/net10.0/auspex-view.dll"; auspex-view() { dotnet "$view_dll" "$@"; }
```

Functions and not aliases, because an alias does not expand in an
agent's shell. They last only for the shell they are typed in, and an
agent's shell is often new for every command: put the last three lines
in a file, with the paths written out in full, and `source` it at the
start of each command.

## 1. The playground, with no model and no key

Who: you or your agent. No key is involved yet.

The playground's repository is a small TypeScript CLI, and two of its
checks build it and run its tests on your machine when you grade, with
`npm` and `tsc`. That is the only reason for Node 22: install it however
you usually do (your distribution's `nodejs` if it is 22 or later, or nvm).

```bash
auspex setup                   # writes this machine's first config; there is no key to ask for yet
auspex run playground          # makes its tries; run again, it has nothing to do
auspex grade playground
auspex report playground       # then open reports/playground/explore/summary.md
```

`auspex setup` writes the config the playground runs on. Its one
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

Who: your agent adds the provider. You get the key and type it. You or
your agent run the rest.

1. Your agent adds one entry to `ChatProviders` in `exams/nb.json`. The
   name is `gemini`, because the exam names its provider that way:

   ```json
   { "Name": "gemini", "Provider": "Gemini", "ApiKey": "${GEMINI_API_KEY}" }
   ```

2. You get a key from Google AI Studio (*Get API key*; the free tier
   needs no card, and Google may use free-tier requests to improve its
   models). <https://auspex.bot/providers.html> has the link for each
   provider.
3. You run `auspex setup` in your own terminal. It asks for
   `GEMINI_API_KEY`: paste the key and press Enter. Nothing is shown. It
   keeps the key in your env file and tries it by listing the models it
   reaches, which costs nothing.

```bash
auspex setup --check                 # agent: confirm "variable GEMINI_API_KEY: set in the env file" and no problem: line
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

The run is 48 requests, which an agent agrees with you before it starts,
as for any run on a hosted model. On Gemini's free tier that costs nothing, though
Google may use free-tier requests to improve its models. The free tier
allows only a few requests a minute, so the run takes a few minutes.

Google does not offer the free tier to every project or country, and
setup's key check cannot tell: listing models is allowed either way. Then
every try is lost at its first request with `provider_error`, and the
stage's `stderr.txt` under `bank/readme-answers/` has Google's
`PERMISSION_DENIED`, "The Gemini API free tier is not available for this
project". Nothing was spent. Either make a key in a new project in AI
Studio, or use OpenAI, which is paid: a few cents for the whole run on
GPT-5.4 nano. For OpenAI, your agent adds the entry
`{ "Name": "openai", "Provider": "OpenAI", "ApiKey": "${OPENAI_API_KEY}" }`
to `exams/nb.json`, you run `auspex setup` and paste the key, and before
the first `run` you change who does the work in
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
(`~/.claude/skills/` for Claude Code, `~/.codex/skills/` for Codex), and
`skills/auspex-reading/` beside it, which is how the agent reads the
Tries it makes. Then,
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

When the exam needs a provider this machine does not have, your agent
adds its entry with the key as `${NAME}`, and you run `auspex setup`.
A gateway that fronts several vendors is the same: an address and a key,
each a variable if you like, named wherever the entries use them.

## 4. The sandbox, for coding agents under test

Who: your agent, with you. You run the steps that need root.

Claude Code, Codex and other coding agents under test run in containers
through Harbor, because an agent under test is often given vague or risky
instructions on purpose. Exams on the built-in harness, like the two
above, need no sandbox.

The supported platform is rootless podman on Arch and Ubuntu, with uv
installed. Docker is not supported and macOS is not run. Start with
`docs/podman.md`, which lists what the machine needs and why.

`auspex setup --check` says whether podman and uv are found. Ask the
agent to read `docs/podman.md` and work through it with you; the route
depends on your distribution and on what the machine allows, so it is a
conversation and not a script. `auspex run` checks the rest of what
podman needs before it starts anything. `docs/network.md` describes what
an agent's container can reach once the sandbox works.

A vendor's agent then needs an entry of its own in `exams/auspex.json`
(`agents.claude-code`, `agents.codex`: a `base_url` and an `api_key` as
`${NAME}`), which your agent writes, and `auspex setup` asks you for the
key. The address is the vendor's own API or any gateway that speaks the
agent's dialect.
