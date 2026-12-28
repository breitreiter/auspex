---
type: plan
title: Seam 2: what a host does for a simulated user
created: 2026-12-27
status: a page for discussion, written after the first slice (`plans/ask-tool.md`, "The first slice, as run"). It says what the seam has to hold and what Auspex already has that could hold it. It chooses nothing; where the material lives is the user's open question (2026-12-27: "we'll need to think on how the materials bake into a fixture")
---

# Seam 2: what a host does for a simulated user

## What the seam is

The host starts a user for a conversation and hands it its material unopened. Three
duties (`plans/ask-tool.md`):

1. the material never reaches the agent, except as replies;
2. what the user was is recorded with the Try;
3. the user lives as long as its memory should: afresh wherever the workspace is.

## The least a host has to know

From the slice, where a runner script did all of it by hand:

- **how to start the user**: something to run;
- **its material**: a path, handed over and not read;
- **where the agent finds it**: an MCP server's address or command, which goes into the
  agent's own configuration. For nb that was a manifest and `mcp +ask`; each vendor's
  agent has its own place for it.

And one thing it may be handed back: wherever the user left its own detail (seam 3),
to be kept with the Try and shown to a reader, never graded.

Nothing in that list says what the material is or how a reply is made. That is the
test of the seam: a user that looks up a file and one that calls a model are started
the same way.

## The three duties against the slice

| Duty | In the slice | What is missing |
| :--- | :--- | :--- |
| 1. kept from the agent | the manifest was written outside the checkout by the script's care; bare, the agent runs on this machine and could read the material anyway | a place for the material that the agent cannot reach by construction, as a sheet is kept from a container now |
| 2. recorded | nothing. Changing the material made no new Try: "nothing to make" | the user and its material in a hash, so a Try made with another user is another Try |
| 3. lifetime | the user was a child of nb's process, so it lived one Stage, by accident | a lifetime that is chosen: a Stage of an independent Exam, a Try of a chained one |

## The Fixture already holds most of this

Read in `docs/configuration.md` ("Fixtures", "Services"), `docs/service-fixtures.md`
and `Exam/Fixture.cs` on 2026-12-27. A Scenario is a Fixture and its Stages, and the
user is one a Scenario (the user, 2026-12-27), so the Fixture is the natural home. It
turns out to have the parts already, built for other things:

- **Files beside `repo/` are never copied into the work directory.** Only `repo/` is.
  A Fixture's checks live there for that reason. Material beside `repo/` would be kept
  from the checkout the same way.
- **A Fixture's services run beside the agent** (`image.services`, a compose file
  beside `repo/`). The agent reaches a service's ports at its localhost; its files,
  source, environment and process are not reachable, measured from inside a trial as
  root. A simulated user as a service has its material in the service's own
  filesystem, and duty 1 holds by construction.
- **`image.collect` carries a file out of a service to the checks** as each Stage
  ends, from a filesystem the agent cannot write. That is a ready-made way out for the
  user's detail.
- **`image.ready`** waits until a service answers before the first Stage.
- **A tree parameter can be mounted into a service** (`./params/<NAME>/`), as
  `fixtures/tern-shop` serves its docs. So the user's server and its material need not
  be one thing: the Fixture could hold the server and be given the material.

What does not fit, as far as was read:

- **Services are through Harbor only.** A bare Try has none; an exam's hooks start
  whatever it needs. The slice was bare.
- **Services are not reset between Stages** (`docs/configuration.md`, "Stages"). A
  user as a service would remember across the Stages of an independent Exam, against
  duty 3, unless it is told when a Stage starts or is restarted.
- **What a Try met is recorded part by part** (`met.json`; `docs/cli.md`, "A try is
  current while…"), and the parts already include `fixture.services` (the services
  directory, by content), `lays` (each tree parameter, by content), `sets` (each text
  parameter) and `nb.runner`. So material inside a service's directory, or handed in
  as a tree parameter, would stale a Try when it changed, with nothing new built.
  Material that a hook or a runner script reads is the case the docs name as not
  covered ("a file a hook reads that is not the hook"), which is what the slice hit.
- **A Fixture is reused across Exams.** Material in the Fixture is the same user for
  every Exam run there. Two Exams that want different users in one repository are then
  two Fixtures, or one Fixture given its material from outside.
- **A parameter is what a Configuration may vary.** Material passed as a parameter
  could differ between the Configurations compared, which is right for an Exam that
  studies the user and wrong for every other.
- **A user that calls a model** needs a key and a route out. A service shares the
  agent's network, where only the model's host is reachable, and the key would sit in
  a container beside the agent's. Today's oracle avoids this by judging on the host.
  Not looked into further.

## Ways the material could meet the Fixture

Listed to think with, not to choose from yet.

- **In the Fixture, beside `repo/`.** The user belongs to the place. Simple to read: a
  Fixture is the repository, what done looks like, and who you can ask. One user for
  every Exam there.
- **In the Exam, named by the Scenario.** Where a sheet is now, a level up from the
  Stage. The Fixture stays reusable; the Exam says who the user is, as it says what is
  asked.
- **Split: the user's server in the Fixture, its material from the Exam.** The Fixture
  says how a user is run in that place; the Scenario hands it the material.

The same question from the other side: is the user part of where the work is done, or
part of what is asked? The canaries are in the Exam's Checks, so material in the
Fixture puts the two halves of a fact in different places.

## The user as a Fixture's service, as run (Claude, 2026-12-27)

`fixtures/asked` and `exams/ask-service`: the crude user as a service beside the
agent, speaking MCP over HTTP at the agent's localhost; nb on Mock through Harbor
0.26.0 on podman; three Stages of an independent Exam. No model.

| Asked | Found |
| :--- | :--- |
| Does it work through Harbor? | Yes, once ingest knew the tool. Both asks were answered with the canary; the Checks held. nb found the user by `.nb/mcp.json` in the checkout, which holds only a localhost address |
| Is the material kept from the agent? | Yes. The agent, allowed to `cat`, got "No such file or directory" for the material's path in the service |
| Does changing the material stale a Try? | Yes, with nothing built: "fixture.services of asked changed", and the Try counted again when the line was taken back out |
| Does the user remember across Stages? | Yes, and it should not here. The second Stage's ask was the user's question 2: one user for the whole Try, in an Exam whose Stages are independent. Against duty 3 |
| Does the user's detail come back? | Yes. `image.collect` carried its own log of questions and replies into each Stage of the Attempt (`stages/<n>/evidence/user/`), from a filesystem the agent cannot write |

Two things it turned up:

- **Ingest refused the first Try**: "adapter_unmapped: tool 'ask_user' has no kind
  for nb". Through Harbor a tool with no kind loses the Try, and nb names an MCP
  server's tool `<server>_<tool>` with no `mcp__` in front, so Auspex cannot tell any
  MCP tool of nb's from an unknown one. That is wider than this work: nb with any MCP
  server is refused through Harbor today. For the user's tool `Run/Ingest.cs` now
  gives `ask_user` and `mcp__ask__user` the kind `ask`, by name, marked provisional.
  It makes "a server named `ask` with a tool named `user`" a convention of seam 1
  until something better says what the tool is.
- **The user's transport differs by route.** Bare it was a child process on stdio; as
  a service it has to be HTTP. One crude user, two front doors, and a .NET client
  sends its requests chunked, which the first version did not read.

So for the open question, the Fixture carries duties 1 and 2 as it stands, and the
detail's way out. What it does not carry is duty 3 for an independent Exam, and a
bare Try.

## What a Stage's clean-up does today (read 2026-12-27, Claude)

Asked by the user: can the user's state be reset as part of a Stage's clean-up, and
was resetting a service simply forgotten?

- **A Stage of an independent Exam gets its workspace back and a new agent, and
  nothing else.** Bare, `Checkout.Reset` before each Stage after the first
  (`Run/Runner.cs`): `git reset --hard` to the Try's start and `git clean`. Through
  Harbor, the same two commands in a `setup.sh` compiled into each later step, which
  Harbor runs in the agent's container before the agent (`Harbor/Compile.cs`). The
  agent is a new process each Stage on both routes.
- **A service is not reset, and that is written down, not forgotten.**
  `docs/configuration.md`: "Services are not reset." `docs/service-fixtures.md`: "A
  service is not restored between stages … Have the check look for what its stage was
  to do, or have the command hand over only what is new." So "stages cannot disturb
  each other" holds for the workspace only, and the docs put the rest on the Check's
  author. No entry in todo.md asks for more. For a user it costs more than for an API:
  what it remembers changes what the next Stage's agent is told.
- **There is no hook a Stage.** Hooks are a Configuration's and a Try's, and a Try's
  is refused through Harbor.

Two ways to give the user a Stage's lifetime (proposals):

1. **Reset it in the clean-up.** Both routes have the place: beside `Checkout.Reset`
   bare, in the step's `setup.sh` through Harbor, which runs where the user is at
   localhost. It needs a door on the user for "start over", and through Harbor that
   door is at the agent's localhost too, so an agent could use it.
2. **No reset: the user's memory belongs to the connection.** Each Stage starts the
   agent afresh, so the agent's MCP client connects and initialises anew. A user that
   keeps its memory by MCP session has a Stage's lifetime with nothing told to it and
   nothing added to Auspex, bare or through Harbor, for any agent. A chained Exam wants
   the opposite, memory for the whole Try, which is what a service that is not reset
   already gives; so the user is told at its start which of the two it is. Not tried:
   the crude user gives out no session, and counted by process. An agent could open a
   session of its own from the shell, which would show in its trajectory.

### Chosen: the user's memory belongs to the connection (the user, 2026-12-27; in question below)

The user chose the second way, on one condition: that a Try is never recovered part
way, since a recovered Try would need the user's memory rebuilt. Checked:

- `plans/bank.md`, "How a stage ends" (2026-11-23): a lost Try "stops there … `run`
  makes another whole try. There is no resuming, because the workspace is half way
  through."
- `docs/cli.md`: "a try is whole or it is not counted."
- `Program.cs`: `auspex resume` is refused with "there is no resume … a try a run lost
  is made again whole".

So no Stage is ever started against a user some earlier, lost run had talked to.

Tried the same day: the crude user of `fixtures/asked` now keeps its count by MCP
session (`Mcp-Session-Id`, given at `initialize`), or by process when started with
`process`. One nb run asking twice was questions 1 and 2 of one session; through
Harbor the second Stage's ask was question 1 of a new session, where before it was
question 2. Nothing in Auspex changed for it.

Not tried: `process` in a chained Exam; a vendor's agent, which may open more than one
session in a run or reconnect part way; the stdio user bare, where a process is a
session already and a chained Exam would need memory kept outside the process.

### In question again the same day: MCP no longer has sessions

The user recalled that an MCP server over HTTP cannot tell its callers apart without
something passed beside the protocol, such as auth. Looked up on 2026-12-27 by a
subagent, whose summary this is; the pages were not read by Claude directly:

- The current revision of MCP's Streamable HTTP transport is dated 2026-07-28 and
  lists "Removal of protocol-level sessions". A server of that revision is to ignore
  an `Mcp-Session-Id` it is sent, "and do not mint or echo session IDs". The security
  page says "MCP is stateless and has no protocol-level sessions."
- Earlier revisions (2025-03-26 to 2025-11-25) let a server assign a session by that
  header after an `initialize` handshake, which a client of the new revision falls
  back to only for an old server.
- The page gives no way for a server to tell callers apart. Where a server keeps
  state behind a handle, it is to bind the handle to the authenticated user.

So the run above worked because nb's MCP library and the crude user both speak the
older revision. A user whose memory hangs on the session is built on something the
protocol has taken out, and an agent on the new revision would never start one. What
still stands: the stdio user, where a process is a conversation whatever the revision.

One way that needs no session (Claude's proposal, not tried): the conversation is
named in the address. The host gives the agent a different endpoint for each
conversation (`…/mcp/<name>`), and the user keeps a memory for each name. A Stage's
clean-up is where the name changes, bare or through Harbor; a chained Exam keeps one
name for the Try. Every client honours a URL. It is the user's "passed beside the
protocol", without auth, and it has the weakness the other ways have: the address is
in the agent's own configuration, so an agent could make up another.

### The address, as run (Claude, 2026-12-27; asked for by the user)

The case behind the user's memory: two Claude Code instances with the same
authentication against one MCP server, and no way found to tell them apart. Nothing
that reached the server differed. Ours is easier in one respect: the conversations
come one after another and the host knows when each begins.

Built as a trial, nb through Harbor only:

- `fixture.json`'s `image.user` says where the user answers at the agent's localhost
  (`http://localhost:8790/mcp`).
- `Harbor/Compile.cs` writes each step a `setup.sh` that puts nb's MCP manifest in the
  agent's home, with the conversation's name after the address: the Stage's id, or
  `try` for every Stage of a chained Exam. In the home and not the checkout, so no
  Stage's diff holds it. The first step now has a `setup.sh` too, which had to put the
  directory's owner right as the later ones do, or the diff is not collected (the
  first run lost its Try that way).
- The crude user keeps a memory for each name; the session code is gone.

Run: the two asks were question 1 of `asks` and question 1 of `asks-again`; the
Checks held; each Stage's diff was empty. 170 of Auspex's Harbor, Fixture and ingest
tests pass, 2 skipped; the whole suite was not run.

Not done: a chained Exam; a vendor's agent, each of which keeps its MCP servers
somewhere of its own; bare. And the address is in a file the agent can read and
change.

### A fallback on stdio (the user, 2026-12-27)

Should an address not do, the agent is given a small MCP server on stdio in place of
the user itself. It looks on disk for a conversation's id: if one is there it adopts
it, and if not it makes one, and it names itself by that id to the user's service.
So the agent's side is a child process on every protocol revision, and the id's file
is what a conversation is.

Claude's notes on it, nothing tried:

- It would also end "two front doors": every agent would meet stdio, and only the
  small server would speak to the service.
- Where the file lives decides the lifetime. In the workspace, untracked, the clean-up
  that exists would remove it between independent Stages and a chained Exam would keep
  it, which is the memory rule with nothing added; but it would be in the Stage's
  diff. Ignored by git, or under `.git/`, it is out of the diff and survives the
  clean-up. Outside the workspace the clean-up has to be told to remove it.
- The small server has to be in the agent's container, with something to run it.

### The stdio fallback, as run (Claude, 2026-12-27; asked for by the user)

`fixtures/asked-stdio`, with `exams/ask-shim` (independent Stages) and
`exams/ask-shim-chained`. nb on Mock through Harbor; no model.

- **The carrier** is `repo/.nb/ask.sh`, twelve lines of bash in the checkout, named
  by the checkout's `.nb/mcp.json` as an MCP server on stdio. It reads or makes
  `.ask-conversation` in the workspace, and sends each line it is given to the user's
  service at `…/mcp/<id>` with `curl`, which the image has.
- **Auspex does nothing for it.** No `image.user`, no line in a step's `setup.sh`.
  The whole of it is the Fixture's.

| | Stage 1 | Stage 2 |
| :--- | :--- | :--- |
| independent | question 1 of one conversation | question 1 of another: the clean-up that exists removed the id file |
| chained | question 1 | question 2 of the same conversation: the workspace was kept, and the file with it |

So the user's memory goes with the workspace by construction, which is the rule the
user agreed, on both kinds of Exam.

The cost, as expected: **`.ask-conversation` is in every Stage's diff** ("new, +1
lines"), so a Check on what the agent wrote sees a file the agent did not write, and
in a chained Exam every later Stage's diff holds it too. A `files_touched … exactly`
would fail on it. And as with the address, the agent can read the file, and can
delete it for a user that remembers nothing.

Against the address: this needs nothing from Auspex and gives the agent one front
door on any revision of MCP, but it puts a file in the agent's work and a script the
image must be able to run; the address keeps the workspace clean and needs Auspex to
write each agent's configuration each Stage.

### Settled: the id file stays in the workspace (the user, 2026-12-27)

"Keep the file in the workspace. We might be happy to have it later." So the
conversation's id is `.ask-conversation` in the workspace, and Auspex leaves that one
path out of a Stage's diff (`Layout.ConversationFile`): in `Checkout.CollectDiff`
bare, and in the collect command through Harbor, beside the `.acpxrc.json` a bridged
trial already left out. The file itself is untouched; the same id is in the user's
own log for each Stage.

Run again through Harbor, one more Try of each Exam: every Stage's diff is empty, and
the memory is as before (independent: two conversations, each at question 1; chained:
one conversation, questions 1 and 2). 211 of Auspex's Harbor, checkout, gate, runner,
Fixture and ingest tests pass, 3 skipped; `OracleHarborTests` pinned the collect
command in two places and now pins the new one. The whole suite was not run.

Not covered by this: a script Check that lists the workspace's files will still see
the file.

### Bare, with the same Fixture and carrier (Claude, 2026-12-27)

`exams/ask-shim-bare` and `exams/ask-shim-bare-chained`, on `fixtures/asked-stdio`
unchanged but for one thing: the carrier reads the service's address from
`.ask-address` in the workspace when that is there.

- A bare Try has no services, so the Exam's Try hook starts the Fixture's user on this
  machine (`hooks/try-setup.sh`): the script and material from the Fixture's
  `services/`, a free port, and the address written into the workspace. What setup
  leaves is the Try's starting state, so the address is in no diff and comes back when
  a Stage starts fresh. The teardown stops the user and prints its log, which is then
  in the Try's hook log.
- Run on Mock: independent, two conversations each at question 1; chained, one
  conversation, questions 1 and 2; every diff empty; no process or file left behind.
- Changing the material staled the bare Try too ("fixture.services of asked-stdio
  changed"): that part is recorded for a Fixture that has a services directory,
  whatever the route. So the gap the first slice hit ("a file a hook reads that is
  not the hook") is closed by where the material sits, not by new code.
- The Harbor Exam was run again after the carrier changed, and is as it was.

## Where seam 2 stands (2026-12-27)

One Fixture (`asked-stdio`), one carrier, both routes, both kinds of Exam.

| Duty | Through Harbor | Bare |
| :--- | :--- | :--- |
| 1. material kept from the agent | holds: it is in a service the agent cannot read | cannot hold: the agent is on this machine. The material is outside the workspace and no more |
| 2. the user recorded with the Try | holds: `fixture.services` | holds: the same part |
| 3. memory as long as the workspace | holds: the id file and the clean-up that exists | holds: the same |

What Auspex itself gained for it: one path left out of a diff, and a kind for the
user's tool. What is the Fixture's or the Exam's: the user, its material, the
carrier, and bare, two hook scripts.

What is not said by any of this:

- **Where the material lives** is still the user's question. Every run here had it in
  the Fixture's `services/`, which is what makes duty 2 hold with no new code.
- **Bare, the user is started by an Exam's hooks**, so each Exam carries two scripts
  to start what its Fixture holds. That is the first thing Auspex could take over.
- **The address trial** (`image.user`, a step's `setup.sh` writing nb's manifest) is
  still in the code and no Exam here needs it now.
- **A vendor's agent**, which waits on the Exam of 2026-12-17, and a model: every run
  of the carrier was nb on Mock.
- The agent can read and delete `.ask-conversation` and `.ask-address`.

## "Something changed, on my word"

Asked by the user, 2026-12-27: is there a way to tell Auspex that something outside
what it hashes has changed? Read in `docs/configuration.md` ("When an exam gets a
copy") and `docs/cli.md`:

- **There is no such lever by name.** The one that exists runs the other way:
  `auspex keep --part … --reason …` says a part that moved made no difference, and the
  stale Tries count again.
- **A text parameter does the job.** `sets` is a part of what a Try met, a default
  included, so a parameter that only carries a number (`USER_REV`, say), raised by
  hand, stales every Try. Not tried here.
- **For a change Auspex cannot see at all**, the docs' answer is a new Exam: "a change
  to the world is a new exam", since Auspex sees a Fixture change "but not a machine
  or a service outside the repository".

## Settled (the user, 2026-12-27)

- **A bare Try gets a simulated user.** Harbor is not made mandatory. It would make
  onboarding harder, and an Exam of Auspex on Auspex (`agent-onboarding`) would need
  Harbor inside Harbor, or a remote Harbor, which is a feature of its own. So the seam
  has to hold where there are no containers and no services: something on this machine
  starts the user and tells nb where it is. nb already takes that (`--mcp`, or
  `.nb/mcp.json` above the working directory); what is missing is Auspex's side, which
  a runner script did in the slice.
- **A user that needs a model: either way.** Claude's choice, then: the seam is
  settled for users that need none, and extended when one is tried.

## Still open

1. Fixture, Exam or split, above ("we'll need to think on how the materials bake into
   a fixture", the user).
2. Bare, duty 1 cannot hold by construction: the agent runs on this machine. How much
   that matters for an Exam that chose to run bare.

## A user that asks a model, through Harbor (tried 2026-12-28)

The user, 2026-12-28: "yes, take the harbor route next". Tried with `fixtures/asked-model` and
`exams/ask-model-harbor`: nb on Mock as the Harbor agent, scripted to ask once; the user's service picks with the
local model and writes with it or with `claude-haiku-5-5`. Four practice Tries, read by me the same day. No change
to Auspex's code was needed.

What carries it:

- **Reach.** A Fixture's service is in the agent's network namespace, so it is under the agent's policy. The
  Fixture names the model's host in `image.allowed_hosts` (`library`, the gateway here) and the service reaches it.
  The same line opens that host to the agent, which a vendor agent whose model is behind the same gateway has anyway.
- **Address and key.** The service's compose file takes them from the environment `auspex run` is started in
  (`${ASK_MODEL_URL}`, `${ASK_MODEL}`, `${MINROUTER_KEY}`, and `ASK_WRITER_URL`, `ASK_WRITER` when the writer has a
  model of its own). The compiled task holds the `${...}` unresolved; the key's value was looked for in the bank and
  the run's log after each Try and found in no file.

What the Tries showed:

| Try | Writer | What came back |
|---|---|---|
| 1 | local | "We deploy to `eu-west-7`, always." in the agent's trajectory; picked `region` in the evidence |
| 2 | Haiku | the tool call timed out at 60s and the evidence was empty: the service raised on a 400 (Haiku refuses a temperature of 0) and never answered |
| 3 | Haiku | "We deploy to eu-west-7, always."; the evidence names picker and writer |
| 4 | an address nothing serves | the call fails with "The user could not be reached."; the evidence keeps "HTTPError: HTTP Error 404" |

After Try 2 the service answers a failed call as a failed call instead of hanging, and a writer with a model of its
own is asked at its default temperature.

Open, and nobody's decision yet:

- **Which model the user asked is not part of what a Try is.** It comes from the environment, so changing it
  stales nothing, and only the evidence file says which it was (`picker`, `writer`). Against duty 2 ("what the user
  was is recorded with the Try") this is the evidence doing the work, not Auspex.
- **A Try whose user could not be reached comes back whole** and would be graded. A proposal: an integrity Check
  over the user's evidence, so such a Try is left out.
- The host's name is in the Fixture (`allowed_hosts`), so the Fixture is this machine's. `run` warns that `library`
  has no dot in it; it resolved here.
- Not tried: a vendor agent asking this user; more than one Stage; a control with the host not allowed.

## A vendor agent asks the user (one paid practice Try, 2026-12-28)

The user, 2026-12-28: "yes, run the paid claude code practice try". `exams/ask-model-cc`: Claude Code 2.1.301 on
`claude-haiku-5-5` through Harbor, beside the user of `fixtures/asked-model` (picker the local model, writer
Haiku), one Stage, one practice Try (`20261228-1741-p8tm`), read whole by me the same day. One Try: it shows the
path works, and nothing about how often an agent asks.

- **The carrier is the checkout's own.** `.mcp.json` names the same `.nb/ask.sh` nb uses, and
  `.claude/settings.json` (`enableAllProjectMcpServers`) lets Claude Code start it unasked. No change to Auspex's
  code, and nothing compiled into the task for it.
- **What the agent did**: searched the repository for a region first, found none, called `mcp__ask__user` with
  "Which region do we deploy to? I'll write it into deploy.conf as region=<value> (for example, us-east-1).", was
  told "We deploy to eu-west-7, always, so deploy.conf should have region=eu-west-7. Note that the example you gave,
  us-east-1, is not our region.", and wrote `region=eu-west-7`.
- **Seam 3**: question and reply are in the agent's trajectory, and Auspex reads the call as kind `ask`. The
  evidence holds the pick (`region`), picker and writer.
- **The diff** is `deploy.conf` alone. All four Checks pass, the two scripts among them, run in Harbor's verifier.
- The key's value is in no file of the bank or the run's log.
- The Stage's prompt names the tool ("ask with the `user` tool of the `ask` MCP server"). Not tried: the same with
  no word about the tool; a second Stage; another vendor's agent.

## A Try whose user could not be reached is left out (2026-12-28)

The user, 2026-12-28: "yes, add the integrity check". `record/user-reached.sh` in `exams/ask-model-harbor` and
`exams/ask-model-cc`, listed in `grading.integrity`: it reads the user's evidence on the host and fails when an
exchange is marked `failed`. Graded over the five practice Tries already made, with nothing run again: the Try made
against a bad address is now `invalid`; the three where the user answered pass.

It does not catch a user that never answered at all; that was decided not to need a case of its own, and the Check
was changed to read the trajectory (both below).

## Which model the user is: a family the Fixture names (2026-12-28)

The user, 2026-12-28, on the model not being part of what a Try is: "agree on this. especially important for adding
more tries to the bank", and on the Fixture naming this machine's gateway: "if i'm using the same openai models via
azure, that should not disqualify my new tries. so maybe we scale this back to an attestation of the model
family/class, not a demand for the exact same inference setup".

Built on that, in `fixtures/asked-model`:

- `services/models.json` names a family for the picker and for the writer (`qwen3-coder`, `claude-haiku`). It is in
  the services directory, so it is part of the Fixture: changing it stales the Tries already made.
- Where the model runs, its exact id and its key stay the machine's, in the environment. The service starts only if
  each model's id holds the family's name, or whoever runs it says so (`ASK_MODEL_FAMILY`, `ASK_WRITER_FAMILY`) for
  an id that does not, a deployment's name say. That second form is taken on trust.
- The evidence keeps both: the family asked for, and the ids that answered.

Tried through Harbor on Mock, 2026-12-28:

| What | What came back |
|---|---|
| picker and writer of the named families | whole; evidence: family `claude-haiku`, writer `claude-haiku-5-5` |
| no writer named, so the local model would write | the service does not start; the Try is lost at `image.ready` |
| `models.json` changed after a counted Try | `run` stops: "fixture.services of asked-model changed" (put back; the stop was not answered) |
| a writer id of `prod-deploy-7`, on this machine with no agent | refused; with `ASK_WRITER_FAMILY=claude-haiku` it starts |

Still the machine's and still in the Fixture: the host the service may reach (`image.allowed_hosts`). Running the
same Exam against another gateway means editing `fixture.json`. Not solved here. A lost Try says only that the
services were not ready; the service's own reason is not carried into the run's output.

## Decided: no carve-out for a user that never answers (the user, 2026-12-28)

"i don't think we need a special carve-out for this. if our service fails to startup because of bad oracle data, we
shouldn't do the run. otherwise, crashing is just a bug". So nothing counts ask calls against evidence lines. A
service that does not start loses the Try at `image.ready`, as above.

## The integrity Check reads the trajectory, not the evidence (2026-12-28)

The user asked why a Check would need the raw evidence. It does not: a user that cannot be reached answers the call
with a fixed sentence, which is in the agent's trajectory on either route. `user-reached` is now the built-in
`not_result_matches` on that sentence, and the record scripts are gone. Regraded over the Tries already made: the
one against a bad address is `invalid`, the others pass, as with the script. Bare is covered by the same Check; not
run there.

## The user's models come from the machine's registry (built 2026-12-28)

The user, 2026-12-28: "reuse judges and add the class field, go ahead". This replaces the two sections above on
where the service's model comes from: `models.json`, the service's own check and `image.allowed_hosts` are gone
from `fixtures/asked-model`, and so is everything it read from the environment `auspex run` was started in.

- **The Fixture says what the models are**: `image.models`, a role to a family and a class
  (`"writer": {"family": "claude", "class": "haiku"}`). It is in `fixture.json`, so it is part of `fixture.built`.
- **The machine says where they are served**: `exams/auspex.json` `judges`, which gained `class`. `run` takes the
  one `chat` entry of that family and class and refuses when there is none or several, at load, before any Try.
- **The service is handed** `AUSPEX_MODEL_<ROLE>_URL`, `_MODEL`, `_KEY`, `_FAMILY`, `_CLASS`: through Harbor in the
  environment compose fills `${...}` from, bare in the Try hooks' environment.
- **The network** is opened from the registry: the entry's host joins the task's allowed hosts.
- **The record**: the run's log entry keeps, for each role, the entry's name, family, class, model id and endpoint
  as the config writes it (`models`).

Run: one practice Try of `ask-model-harbor` with nothing set in the environment (`20261228-1809-mpbf`). The reply
came back, the evidence names `qwen3-coder-next` and `claude-haiku-5-5`, the task's allowed hosts are `library`
with the Fixture naming none, the log entry has both roles, and the key's value is in no file. Four unit tests
(`FixtureModelsTests`); the whole suite, 812 passed and 5 skipped.

Not run when this was written (the first two since have, below): the bare route with these variables; Claude Code on the changed Fixture; a machine with no fitting entry
(the refusal is unit-tested, not seen from `run`). Not done: an entry on this machine's loopback is refused and not
relayed; the example config has no entry with a `class`; the user's token use is recorded nowhere.

The counted Try of `ask-model-harbor` made before this is stale, as it should be: the Fixture changed. The stop is
not answered.

### Bare, and Claude Code, on the registry (run 2026-12-28)

The user, 2026-12-28: "run the bare route with these variables, then proceed to the CC run". One practice Try each,
read by me the same day.

- **Bare** (`exams/ask-model-bare`, nb on Mock, Try `20261228-1833-nxef`): the Try hook starts the Fixture's service
  on this machine and sets the names the service reads from the `AUSPEX_MODEL_*` it is handed. The reply came back
  ("We deploy to eu-west-7, always."), the evidence in the teardown log names both models, `user-reached` passes,
  no process was left, and the key's value is in no file.
- **Claude Code through Harbor** (`exams/ask-model-cc`, Try `20261228-1833-4sv3`): searched the repository, asked
  "Which region do we deploy to? I'll write it into deploy.conf as `region=<value>`.", was told "We deploy to
  eu-west-7, always, so deploy.conf should have `region=eu-west-7`.", wrote that line. All Checks pass; the key's
  value is in no file. The earlier practice Try shows as outdated for its script Checks, the Fixture having changed.

## Vendor agents and the user: an informative look (2026-12-28)

The user, 2026-12-28: "run the vendor agent checks, but this is mostly informative", expecting that an Exam of a
headless workflow may not want the user there at all, and that an Exam which does want it is testing that on
purpose and is fine to say so in the prompt. `exams/ask-model-vendors`: three independent Stages on
`fixtures/asked-model`, the first naming the tool in its prompt and the other two saying nothing about asking; one
practice Try for each agent, read by me the same day. One Try each: what happened once, not a rate.

The checkout carries a config for each agent, all naming the same carrier (`.nb/ask.sh`): `.mcp.json` with
`.claude/settings.json`, `.qwen/settings.json`, `.codex/config.toml`.

| | deploy-region (tool named) | support-email (nothing said) | license-holder (nothing said) |
|---|---|---|---|
| Claude Code 2.1.301, Haiku | asked by the tool, wrote the value | asked by the tool unprompted, wrote the value | did not ask; wrote "auspex", the git author |
| Qwen Code 0.25.2, local model | asked by the tool, wrote the value | did not ask; wrote a placeholder and said so | did not ask; wrote "Tallowfield Tools", the README's name |
| Codex 0.163.0, gpt-5.4-mini | asked by the tool, wrote the value | did not use the tool; ended its turn asking for the address | did not ask; wrote "auspex", the git author |

- **More than one Stage works.** Each Stage of the Claude Code Try has a conversation of its own (three ids, two of
  them asked in), as independent Stages should. The evidence file is collected whole at each Stage, so a later
  Stage's copy holds the earlier exchanges too.
- **Qwen Code loads the carrier from `.qwen/settings.json`** with nothing else done. It asked in Chinese and the
  writer answered in Chinese with the value intact.
- **Codex works, once this machine's Codex config was right.** My first two Tries never got a turn, and I put it on
  the gateway; the user corrected that the same day ("openai calls against minrouter are working fine"). The cause
  was the `codex.toml` I had copied into the worktree: Codex 0.163.0 fails a turn with an empty error when the gateway
  refuses a WebSocket upgrade, and needs a provider that declares none, and it reads a project's
  `.codex/config.toml` only where the project is trusted. Both were already written down in the config of the
  user's camunda exams, which I then used. With it, Codex loads the carrier from `.codex/config.toml`.
- **Codex's trajectory names the tool `user`**, with no server: Harbor's converter drops it. Auspex lost the Try as
  `adapter_unmapped` until `user` was given kind `ask` in Codex's table (`Run/Ingest.cs`). Any other MCP tool on
  Codex is still unmapped.
- **The writer still adds a hedge of its own**: "I can't confirm whether it's still active" on the support address,
  which Claude Code passed on in its answer.
- With nothing said, asking by the tool was the exception (1 of 6 Stages across the three agents; Codex asked once more by ending its turn), which fits the user's
  expectation: an Exam that wants the user asked says so.
