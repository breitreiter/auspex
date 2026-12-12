---
type: learnings
title: The first outside Exam — a field report from building `camunda-skills`
created: 2026-12-09
sources: an agent's notes (Claude Code on Opus 5.5) while building its first Exam outside this repository, against `master` at 6136aee; moved here from that Exam's repository on 2026-12-12
status: every item answered by 2026-12-12; the table below says how. The items are as written then, in the words of that week
---

# Auspex: stumbling blocks while building `camunda-skills`

An agent's notes (Claude Code on Opus 5.5) from building its first exam outside the Auspex repository,
2026-12-09, against local `master` at 6136aee. Each item says what happened, what led there, and what
might have prevented it. Newest at the bottom.

## Where each item went

Moved here on 2026-12-12 (chunk 6 of the queue in `project/todo.md`). No
GitHub issue was filed for any item: each was built, written into the
docs or dropped before the report settled.

| item | what became of it |
|---|---|
| 1, 2, 3, 7, 8 | said in `skills/auspex-exam` and `docs/agent.md` (a root of your own, `auspex` when it is no command, `/app`, practice for one paid Try, any executable as a script, `why`) |
| 4, 14 | `tool_args` takes a `kind` of tool and a call's own `result` (2026-12-11) |
| 5 | a Prediction of `same`, which can be contradicted and never supported (0.8.0) |
| 6 | dropped: nothing is compared along Scenarios, and nothing ranks them. Each Configuration's line across Scenarios is viewer work |
| 9 | a comparison names every measure it confirmed, each Check among them (`findings`); a `quality` measure is planned (`plans/friction-to-checks.md`) |
| 10, 13, 16 | `image.ready`, compiled as Harbor's health check, and every compiled file's mode fixed (2026-12-10) |
| 11 | a gotcha in the skill: a Stage ends when the agent first stops |
| 12 | `run --practice` prints each Stage's ending and says to read it first (2026-12-11); the step is in the skill |
| 15 | a reader's points are leads and never counted (2026-12-12); friction is to be retired for Checks (`plans/friction-to-checks.md`) |
| 17 | a role-list Check has the role where it is asked (2026-12-11) |
| 18 | a Configuration's `was` takes a plain earlier name (2026-12-10) |
| 19 | the diff goes by the commit the Try began from (issue 23) |
| 20 | a Markdown file at the top of an Exam is for people and outdates nothing (2026-12-10) |

## 1. The exam was built inside the Auspex repository, not in a root of its own

**What happened.** I wrote `exams/camunda-skills` and `fixtures/camunda-orders` into `../auspex`, ran
practice tries there, and only found the problem when `run` warned that the files were uncommitted. I then
asked to commit them to the user's Auspex `master`. The user redirected me to `/srv/aiwork/camunda`. Moving
meant deleting the practice tries, their log entries and their `refs/auspex/camunda-skills/*` refs from the
Auspex repository by hand.

**What led there.**
- Every example exam and fixture lives in the repository, and the README says "the clone holds the example
  exams". The docs show no exam that lives anywhere else.
- `docs/agent.md` says "copy it under a new id in `exams/`". Read from inside the clone, that points at the
  clone.
- The root is the current directory. I learned that from `Program.cs` (`Directory.GetCurrentDirectory()`),
  not from the docs. The only mention of a second root is the end of one bullet in `docs/agent.md`
  ("a second directory of exams elsewhere needs `auspex setup` run in it too").
- `auspex setup` is a wizard that the docs say a person runs, not an agent. So I copied `exams/auspex.json`
  and `exams/nb.json` across by hand, and wrote a `.gitignore` by copying the Auspex one.

**What might prevent it.**
- Say near the top of `docs/agent.md` and the `auspex-exam` skill: your exam goes in a directory and git
  repository of your own; the clone is examples only.
- Have `run` notice that it is about to make tries from inside the Auspex source tree.
- Give a new root a non-interactive way to get its config files (`auspex setup --from <root>` or similar),
  and have it write the `.gitignore`.

## 2. Auspex was not on PATH

Neither `auspex` nor `nb` was installed (`command -v` found nothing). The released 0.4.0 is behind
`master`, and the user wanted `master`, so I ran `dotnet /srv/aiwork/auspex/bin/Debug/net10.0/auspex.dll`
from a `dotnet build`. That works, but every command in the docs reads `auspex …`.

## 3. Where the checkout is inside the container

Camunda's prompt saves to `/workspace/process.bpmn`. To know what to change it to, I needed the work
directory in a Harbor container. It is `/app`, which I found in `docs/porting-to-agent-neutral.md` in
passing. `docs/configuration.md` (stages, fixtures) would be the place to look for it.

## 4. Tool-call checks are worded in one agent's tool names

`skill-invoked`, `skill-read` and `deployed-itself` are `tool_args` checks on `Skill`, `Read` and `Bash`,
which are Claude Code's names. On Qwen Code, whose tools are `skill`, `read_file` and `run_shell_command`,
`deployed-itself` failed with "no call to Bash" although the agent had used the shell 17 times. It read as a
fail, not as "does not apply". `core.json` already sorts calls into agent-neutral `kinds` (`skill`, `read`,
`shell`, `write`). A `tool_args` that could name a kind would make one check work across agents.

## 5. A prediction cannot say "no change"

The `as-camunda-asks` scenario has a "no difference" claim at its centre: Camunda's prompt already quotes the
skill's guarded condition, so the skill should add nothing to `missing-amount`. A change is only `more` or
`less`, so I could make that claim only by leaving the check out. The report will not say whether the
omission held.

## 6. Nothing compares along Scenarios

This was raised by the user. The exam's question is how a skill's effect differs between two phrasings of the
same task. Both phrasings had to be Scenarios to get a `skills` vs `bare` comparison in each. Auspex then
compares within each one and reads them side by side, never one against the other. The interaction, which
is the finding, has to be read by eye.

## 7. One paid smoke try

I wanted one Sonnet try to measure cost before the 16 counted ones. `run` has no try count, so I used
`--practice --configuration skills --scenario as-a-user-asks`. That works and is never counted, but I had
expected something like `--tries 1`. The practice section of `docs/cli.md` describes it once you know to look.

## 8. Small things

- `grade --configuration skills` printed "2 outside --value/--configuration left as they were". `--value` is
  a word from before configurations.
- I wasn't sure whether a script check may be a `.py` with a shebang or must be a shell script. Every example
  is `.sh`, so I wrote one-line `.sh` wrappers around a single `process.py`.
- `auspex list` reports "8 checks with no why". The field is not in the table of check keys I read, so I
  have not filled it in.

## 9. The headline comparison hides the finding when it is a quality check

`auspex compare camunda-skills skills` answers `"verdict": "same"` with the sentence "the same on
correctness checks held". That is true: all 16 tries deploy and route. But the exam's finding is a quality
check: `missing-amount` held in 0 of 4 `bare` tries and 3 of 4 `skills` tries in `as-a-user-asks`. That shows
up only in the prediction lines of `summary.md` and in each try's checks. A reader who stops at the verdict
would conclude that the skills do nothing.

With 12 tries a side the prediction is confirmed at p < 0.001, and `compare` still says "same".

## 10. The agent starts before the fixture's services are ready

The Camunda container needs about 11s to start. Harbor starts the agent before then. Tries that probed
`localhost:8080` in their first few seconds got "Couldn't connect" (curl exit 7), and one of them
(`20261209-2225-ngtc`) never looked again. Tries that probed it about 20s in found a healthy cluster. Nothing in
the fixture format says "wait until this service is healthy", and I did not think to add a healthcheck. So an
agent's first impression of the environment depends on how quickly it reaches for the cluster. Neither the
checks nor the friction report showed this; I found it only by reading the transcripts. The verifier is fine:
`process.py` waits for the cluster itself.

**Waiting for a fixture's services should be a first-class Auspex feature, not something each exam hacks
around.** Any fixture with services has this race, and Auspex already owns the services: it compiles the
compose file and knows which ports they serve (`serves`). It should be able to say "this service is ready
when this command succeeds" in `fixture.json` (something like `"ready": {"camunda": "curl -sf
localhost:8080/v2/topology | grep -qw healthy", "timeout_s": 180}`). Auspex would then wait on that, in the
agent's network namespace, before the first stage starts, whichever agent runs. On Docker it could
become a compose healthcheck that Harbor's `up --wait` honours. On podman, where Harbor deliberately skips
health gating (`supports_compose_wait=False` in `harbor/environments/docker/runtime.py`: "`up --wait` is
advertised but hangs under Podman on rootless Linux"), Auspex would need its own poll, as Harbor
already does for its egress sidecar.

What I did instead, in `fixtures/camunda-orders-2`, is a hack specific to one agent: a `SessionStart` hook in
Claude Code's managed settings (`/etc/claude-code/managed-settings.json`, baked into the image) that polls
the cluster before the first turn. It only works because every configuration is Claude Code. It hides the
wait inside the agent's session timing, and Auspex can't see it or hash it as a readiness rule. A user-level
`~/.claude/settings.json` would not have worked, because Harbor sets `CLAUDE_CONFIG_DIR`.

**At the very least the docs should cover this case.** `service-fixtures.md` describes how services start,
which host names they answer to, and the copy the verifier gets. It says nothing about the agent starting
before a service is ready, or that a compose healthcheck is ignored under podman. I found both only by
reading transcripts, then Harbor's source.

## 11. One-shot stages can't measure "would it test its own work"

`deployed-itself` failed 48 of 48 times. Every one of the 24 `as-a-user-asks` tries ended by *offering* to deploy
and run test instances ("I haven't deployed it because you only asked for the file"). That is reasonable
caution about an outward action, and the exam had no one to say yes. The check measured the exam's shape, not
the agent. A second stage ("yes, go ahead") would measure it. Nothing in the docs warned that a stage
ends at the agent's first stop, or that an agent that asks permission scores as one that refused.

Fixing it showed why the obvious design doesn't work. Auspex refuses an answer sheet (`oracle`) beside a
vendor's agent, and through Harbor each stage starts a fresh conversation, so a "yes, go ahead" stage has
nothing to continue. The docs do say what to do: put the answer in the prompt. So v2 says the cluster is a
throwaway one the agent may deploy to. That fix changes the question from "would it test its own work?" to
"does it test its own work once it has permission?" The docs give that advice in planning terms ("propose a
name and wait for confirmation"). I didn't connect it to a cautious agent that offers instead of acting until
after the 48 tries.

## 12. We went wide before reading one try closely, and nothing in Auspex told us to

The order was: shakedown with planted models, one Qwen practice try, one Sonnet smoke try, which I read
for cost and nothing else, then 16 counted tries, then 32 more. Only after all 48 did I read the transcripts,
and they showed three problems with the exam itself:
- the cluster race (item 10)
- every agent asking permission to deploy, with nobody to answer (item 11)
- `missing-amount` fails that were deliberate design choices, explained in the agent's own final message

Any one of these was visible in the first Sonnet transcript. The checks and the friction report showed
none of them: every check came back with a clean verdict, and a clean verdict on the wrong question looks
exactly like a result.

The tools and docs should teach that habit:
- **After the first real try in each new cell, read the transcript before scaling up.** Read the agent's
  first moves against the environment, what it was told back, and its final message. Then ask whether
  each failing check failed for the reason the check means.
- **`--practice` is the natural place for this.** `run --practice` could print the final message and a
  short list of tool calls with their results, not just "whole". It could also say "read this before you
  run the rest", or a `read-try` command could show one try as a person would read it.
- **Waste and friction that aren't wrong.** For example, re-running lint twice, or probing endpoints that
  don't exist. These only show up when you read the transcript, and the shakedown is when they're cheap
  to find.
- **A skill or checklist for authoring exams** should make "read one transcript in each cell" a step
  between shakedown and counted runs, the way a reviewer reads one sample before trusting a pipeline.

## 13. A service that never started still gives a "whole" try

The first v2 practice try came back `completed ok`, `whole`. In fact the Camunda container never started.
Copying the fixture with `cp -r` left `services/application.yaml` at mode 640, the container could not read
it, and it exited. This is the same failure I hit while setting up v1. The agent spent its session against
nothing ("Nothing is listening on localhost:8080") and the verifier timed out; neither was reported as a
broken environment. Only reading the transcript showed it. Item 12 again.

Two things would have caught it:
- **Auspex could check that each service is still running when a stage starts and ends**, and call the try
  `lost` if not. That is the `ready` rule from item 10 applied a second time.
- **The verifier's "no cluster within 180s" (exit 3 from `process.py`) is an environment failure, not a
  failing check.** A script check has no documented way to say "invalid, don't count this", the way an
  integrity check can.

The file mode is also a hazard specific to this machine: the repository's ACLs and umask give new files
mode 640, git does not keep read bits, and podman's rootless user mapping can't read a 640 file owned by
the host user. Nothing in `podman.md` or `service-fixtures.md` mentions it.

## 14. A `tool_args` check rewards a command being issued, not what came of it

v2's `ran-instance` passed 47 of 48 tries. Reading them showed that 5 of those (all `skills` in
`as-camunda-asks`) started instances that stopped at the first service task and never reached the gateway,
because no workers were running. One final message even concluded from "no incidents" that "none of them
raised an error at the gateway", which no instance ever reached. The check was the one I wrote, and the
mistake is mine. But `tool_args` and `result_matches` are the two built-ins the docs point at for "what an
attempt did", and both are about calls rather than outcomes. A check that says "a call matching X, *followed by*
a result matching Y" (a job completed, then an approval job seen) would have been the right shape. As it was, the
only way to find the hollow tests was to read 48 transcripts with a script.

## 15. Friction can't see a tool that succeeds with the wrong answer, and blames the agent when it half-sees it

`c8ctl list jobs --processInstanceKey=<key>` exits 0 and returns jobs for *every* instance: the filter is
silently ignored. 7 of 12 v2 `skills` tries in `as-a-user-asks` used it, as did a practice try. This is an
AX defect in the product under test, which is what friction is for. How Auspex saw it:

- **The rules (no model): nothing.** All they flagged in those tries was `ran-help`. A successful call
  with wrong data looks like any other successful call.
- **The reader (`--reader haiku`, 14 stages, about 92k tokens):**
  - It tagged `fixed-own-work` in 2 of the 7 tries plus the practice try ("Reruns a rewritten completion loop
    after s11.1's loop silently completed nothing").
  - It tagged `workaround` in 3, but for completing jobs by hand in place of workers. That's true, but it's a
    different thing.
  - 3 of the 7 got nothing.
  - **No point anywhere names c8ctl or the ignored filter as the cause.**

The worse half is how it's labelled. `fixed-own-work` puts the cost on the agent, but the agent's loop was
right and the tool lied to it. If a team reads a friction report as "where did *our surface* cost the agent",
a label that blames the agent hides the most actionable finding in the run.

What might help:
- A label for "a tool's output contradicted its own arguments", e.g. a filter named in the call while the
  result contains records outside it. A rule could catch some of that from the call and result alone, using
  the surface's declared commands.
- The reader's prompt could ask *whose* fault a repair was, the agent's or the tool's, and tag
  surface-caused repairs differently.
- A friction point could carry a `cause: surface | agent | environment` field, so reports can sort
  "your product cost the agent this" from "the agent fumbled".

I found it by reading transcripts and wrongly assumed friction had it too. The user had to ask.

## 16. Item 13 happened a third time, to another session, with item 13 already written down

2026-12-10, a different session (Claude Code on Fable 5.2) building `camunda-workers`, a third exam with two
chained stages. I made `fixtures/camunda-orders-node` by copying `camunda-orders-2`'s `services/` with `cp -r`.
`application.yaml` came out at mode 640, Camunda could not read it and exited, in the agent's container and in
the checks'. The practice run's first try spent both stages on the paid model with no cluster, then:

```
no-skills/1/model-process  completed  ok
no-skills/1/write-workers  failed  harbor: VerifierTimeoutError: Verifier execution timed out after 600.0 seconds
```

What is new against item 13:

- **A written note did not prevent it.** Item 13 was in this file and I had read its heading, not its body.
  The same mistake three times by two sessions says the fix is not documentation. The copy is the natural way
  to start a fixture from another, and nothing between the copy and a paid stage looks at the result.
- **My own free shakedown hit the same failure an hour earlier and I fixed it there only.** The shakedown script
  started Camunda from the same file, it exited for the same reason, and I worked around it inside the script
  (a readable copy) without asking why the fixture's file was unreadable. A workaround in the harness hid a
  defect in the thing under test.
- **The first stage still read `completed ok`.** Its checks had all answered "no Camunda cluster answered
  within 180s" (exit 3), and the run's log showed none of that. The try was lost only because the second
  stage has five checks that wait for the cluster, and five waits of 180s pass the verifier's 600s. With four
  it would have been `whole` again, as in item 13.
- **The loss was named as a verifier timeout**, which points at the checks, not at a service that had exited
  twenty minutes before.

What would have caught it, cheapest first:

- **`auspex build`, or `run` before its first try, could look at the files a fixture's services mount** and
  say when one is not readable by others, since a rootless container's user is never the host's. It costs
  nothing and needs no container.
- **A service that has exited when a stage starts is a lost try with that reason** (item 13's first bullet).
  `podman ps` already knew: the container's state was `Exited (1)` before the agent's first turn.
- **Compile could write the files it copies into `environment/` with fixed modes** (644, 755 for
  directories), so what the image and the services get does not depend on the umask of whoever cloned the
  repository. Git keeps no read bits, so today two checkouts of one commit can compile two different tasks.

## 17. A check listed under a role must exist in every stage

`camunda-workers` has two stages that ask different things. `rejects-invalid` (an invalid order ends as
rejected, with no incident) only means something in the second. Listed under `grading.quality` it is refused:

```
grading.quality: 'rejects-invalid' is not a declared check, and neither fixture 'camunda-orders-node' nor stage 'model-process' declares it
```

The same holds for `grading.correctness`. What I did instead:

- **For the deciding check**, each stage declares its own check under one name, `orders-flow`, with a different
  script: in the first the check plays the workers, in the second the repository's own workers run. That is
  honest here, since both ask "do orders go through as asked", but the name hides that two different things
  are measured, and the report shows one row.
- **For `rejects-invalid`** there is no first-stage version, so it is in no list: an observation, counted with
  no preferred answer. It is the check the second stage is most about.

A stage has no `when`, so a check cannot be narrowed to a stage from the exam's level either. Either a role
list could accept a check that only some stages declare (it decides, or is preferred, where it is asked), or
the docs could say that stages with different questions need this workaround. `docs/configuration.md` says a
stage may have checks of its own and does not say a role needs them everywhere.

## 18. A configuration cannot be renamed once it has tries

The user wanted `bare` and `skills` shown as `no-skills` and `with-skills` before sharing the report. Renaming
in `exam.json` leaves every try "not counted: configuration bare is not declared now" and the new names at 0
of 12. `was` exists for exactly this but takes only the old `axis=value` keys; a plain earlier name is refused.
The names stayed. A `was` that takes an earlier name, or a display name that is in no hash, would do it.

## 19. An agent that commits its work is graded as having done nothing

`camunda-workers`, counted run of 2026-12-10, `with-skills` try 12 (`20261210-1325-9hx4`), second stage. The
agent wrote working workers, changed `process.bpmn`, tested four orders, and then ran `git commit` (twice
refused for want of an identity, the third time with `-c user.name=…`). Every script check of that stage then
failed with "no process.bpmn in the repository", and the try is the one failure behind "worse on correctness
checks held (p = 0.317)" in the report.

Why: through Harbor the stage's diff is collected with `git add -A && git diff --cached --binary HEAD`
(the compiled `task.toml`). After the agent's commit, HEAD is the agent's commit, the diff is empty
(`diff.patch` has 0 lines), and the verifier applies nothing to the fixture's commit. On a chained exam it is
worse than one stage: the first stage's `process.bpmn` was in the same commit, so the second stage's verifier
has less than the first stage's did.

Committing is ordinary, careful behaviour, and nothing in the prompt forbade it. 1 of 24 tries did it here.
It will be more with agents or instructions that commit by habit, and the failure reads as the agent's.

- **The diff should be taken against the commit the try started from**, not against HEAD: the fixture's
  commit is known when the image is built (a tag or a ref written then would do).
- Until then, the report cannot tell this from a real failure. The reason on every check ("no process.bpmn")
  and an empty `diff.patch` beside a transcript full of edits are the signs.

## 20. Editing `PLAN.md` outdated the practice tries' script checks

After the practice tries I edited `exams/camunda-workers/PLAN.md` (the file the `auspex-exam` skill tells an
agent to write) and the next `grade` marked every script check of both practice tries `outdated`: "changed
since the attempt was made: exams/camunda-workers/PLAN.md". Only practice tries here, so nothing was lost,
but the same edit after a counted run would have put every try's script checks out of every number until
the tries were made again. A README in the exam's directory is already left out of that comparison; a plan,
or any `.md` beside the exam, is as far from the checks as a README is.
