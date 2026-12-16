# Harbor and containers

Read before working on a Try through Harbor: `Harbor/`, `Run/Harbor.cs`, `Run/Ingest.cs`, `Run/Relay.cs`,
`Run/Regrade.cs`, `Run/Interrupt.cs`, a Fixture's `image` block, a vendor's agent, podman, the gate or conformance. Moved out of the root `CLAUDE.md` on 2026-12-13; the root still holds
what applies everywhere.

- **A configuration through Harbor is compiled into its image, never its environment** (`axes-build.md`, slice 4). A
  value says who does the work, and `route: harbor` (or a vendor's agent) sends the try through Harbor; nb with no
  route runs bare. `HarborCompile.Job` then reads the configuration: its values' files are copied into
  `environment/repo/` before the image commits it; each text parameter the image reads (`image.params`, or all of them)
  is an `ARG` in the compiled Dockerfile, placed before the image's own steps; each tree parameter is a directory
  `environment/params/<NAME>/` (empty when nothing sets it) for a compose service to mount; the job's steps are the stages
  that apply; and each step's `tests/env.sh` carries `AUSPEX_CONFIGURATION`, `AUSPEX_SCENARIO` and `AUSPEX_PARAM_*`. A parameter is never put
  in the agent's environment, since it can say what is planted, and a secret parameter reaches neither the image nor
  the verifier yet. `auspex build` on such a configuration compares what the image build is handed (the compiled
  `environment/`) and builds no image, so what a Dockerfile step does with an argument is held to account by a check in
  the verifier (`fixtures/toolchain`'s `toolchain-built`), not by `build`. An image that cannot be built loses the
  try, and its reason is the build's own error (`Ingest.Said`).
- **The checks' container has the fixture's services too, each a fresh copy** (measured 2026-11-30, Harbor 0.26.0 on
  podman; the docs said otherwise until then). Harbor builds a separate verifier that names no environment from the
  task's `environment/`, compose file included (`models/task/verifier_mode.py`), so every service starts again beside
  the checks, on the same ports and under the same `image.hosts` names, with none of the agent's state. A check cannot
  bind a port a service holds. `fixtures/tally`'s `another-tally` fails if this changes.
- **A fixture says when its services are ready, as Harbor's health check** (`image.ready`, `FixtureReady`,
  `HarborCompile.Ready`, 2026-12-10; the first outside Exam lost three Tries' worth of work to a service that never
  started). The command is compiled as `[environment.healthcheck]` (waited on for `timeout_s` before the agent is set
  up) and as each step's `[steps.healthcheck]` (three tries, no wait), both run by Harbor in the agent's container,
  and into each `test.sh` as a wait before the first check. Harbor's `HealthcheckError` ends the trial with no agent
  started, and `Ingest.Said` puts it in Auspex's words, so the Try is lost with that reason. It does not rest on the
  engine's health gating, which Harbor turns off on podman. In the `image` block, so in `fixture.built`. Run on
  rootless podman with the control (`evidence-harbor` on `fixtures/tally`, by hand in a scratch root): ready, a
  service that exits at once, and a command that stops holding after the second Stage. `HarborCompile.FixedModes`
  writes every file of a compiled task 644 or 755, since git keeps no read bits and a rootless container's user is
  never the host's; no hash reads a mode.
- **A fixture's names go on Harbor's egress sidecar** (`image.hosts`, `HarborCompile.Named`, 2026-11-30). `main` and
  every service that declares no network join the sidecar's network namespace whenever any phase is not public, and
  the checks' never is, so podman refuses `extra_hosts` on `main`; the names are a partial
  `harbor-docker-egress-control-sidecar` service in the task's compose file, which compose merges with Harbor's own.
  That name is Harbor's internal one and is in `Harbor/Compile.cs` only: a Harbor pin that renames it breaks the
  field there and nowhere else. IPv4 only. The `image` block is in the record's `fixture.built`, so `hosts` is.
- **A service hands evidence to the checks through `image.collect`, and only so** (issue 17, 2026-11-30). Each entry
  (`service`, `command`, `path`) is compiled into the task's `task.toml` twice, at the task's level so every stage's
  verifier gets it (`HarborCompile.Evidence`): a `[[verifier.collect]]` hook with the service, and an `[[artifacts]]`
  entry with the service and the path. Harbor runs the hook in the service's container after the agent's phase and
  the diff, downloads the path and uploads it into that step's separate verifier at the same path, which the step's
  `env.sh` names as `AUSPEX_EVIDENCE_<SERVICE>` (`FixtureCollect.Variable`). One entry a service; never `main`, whose
  files the agent wrote; never a path under `/app`, `/tests` or `/logs`. Harbor stops `main` before asking the
  service on a try's last step only, and a hook that fails is a line in `trial.log` and no file, so a check exits 3
  (`error`) when the file is missing. A service is not restored between stages, so the record accumulates. The
  `image` block is in the record's `fixture.built`, so `collect` is. Nothing ingests the evidence into the attempt: it stays under
  the try's `harbor/` (`steps/<stage>/artifacts/<path>`), and a bare run has none. Run on rootless podman with the
  control.
- **A vendor's agent, or `route: harbor`, runs through Harbor; nb without a
  route is run bare.** A value's `agent` is a vendor agent (`claude-code` on
  Anthropic models, `codex` on OpenAI's, `qwen-code` on Qwen's), with a pinned
  `agent_version` and a bare model of the agent's vendor, `provider` refused;
  nb names `harness`, `provider` and `model`, and `"route": "harbor"` makes it
  a Harbor agent. The plan is
  `project/plans/agent-neutral-runs.md`; what Harbor writes is
  `project/learnings/harbor.md`. `run` compiles each configuration once
  under `log/<id>/harbor/tasks/<configuration>/<exam>/`, one Harbor task whose
  steps are the stages that apply: each prompt as an `instruction.md`, the fixture's `repo/` (and only it, with the values' files)
  committed in the image `fixture.image` describes, the agent at its
  pin, and per step `tests/` with the exam, the fixture minus `repo/`, and a
  `test.sh` running every script check in Harbor's separate, offline
  verifier (one `reward.json` key per check). The compiled `task.toml`
  gives `[environment]` the same network policy as `[agent]` (the model's
  host allowed, or `no-network`), never `public`: Harbor applies a
  phase's policy only during the phase, so under a public environment a
  process the agent left running had the internet once its phase ended
  and between stages (`HarborCompile.Network`). A bridged task (an
  answer sheet) is held to the same (issue 14, 2026-12-06): Harbor's bridge
  would install Node and acpx from npm in the container on every trial, so
  the compiled image holds them (`HarborCompile.BridgeInstall`, acpx at
  Harbor's pin) and `oracle_user.py`, on import, replaces Harbor's
  `install_acpx` with a check of the image's version. That name is
  Harbor's internal one and is in `oracle_user.py` only; a pin that
  renames it, or moves acpx's version, fails the Try at setup. A vendor agent reaches the
  host of `auspex.json` `agents.<agent>.base_url`, exactly as spelled, its
  key in Harbor's process as `ANTHROPIC_API_KEY` or `OPENAI_API_KEY`; nb
  reaches the host of its provider's `Endpoint` in nb's config, or nothing
  (Mock), its endpoint `${VAR}`s passed by value and its key by name. Each
  try is one Harbor job in the try's `harbor/`; `Ingest` lifts each step into
  its stage's attempt and writes `core.json`, Auspex's own count, strictly: an
  unknown tool or event, a version other than the pin, or no trajectory
  fails it. An agent timeout is a completed attempt with `time_budget`;
  a vendor agent that took no turn at all is failed, since its model never
  answered (Codex retries an unreachable endpoint until the timeout).
  `grade` reads a Harbor attempt like any other: `Transcript.Read` takes
  `trajectory.json` when there is no `transcript.jsonl`, with `core.json`
  as the trailer (so a budget check reads Auspex's count, never the
  agent's) and the main agent's conversation as the windows (a subagent's
  calls are counted, not listed). A script check is not rerun on the host:
  its verdict is the attempt's `reward.json` key and its reason the first line
  of `verifier/<check>.out`, a missing key `error`. So it is fixed when the
  try is made: `HarborCompile.Outdated` compares the run's compiled
  `tests/` (the check's `test.sh` line, every file of the exam and fixture
  copies but `exam.json`, `combinations.json`, `retired.json`, `predictions/*.json`,
  `fixture.json`, the exam's and the fixture's own `README.md`, and another check's script, and `AUSPEX_EXPECT` in
  `env.sh`) with what compile would write now, and a difference, a check
  the run never compiled, or no compiled copy makes the verdict
  `outdated` (`Verdict.Outdated`), whose reason ends "make the attempt
  again". An outdated correctness check makes the stage undecided (`Grade.Pass`
  null, `ResultRow.Outdated`), out of every number like `needs-judge`; `grade`
  prints `Grade.OutdatedSummary`, which names the tries' directories to move
  out of the bank so that `run` makes them again. `loop_nudged` is
  `error` on a vendor agent's attempt, since only nb nudges; a script check
  that reads `AUSPEX_TRANSCRIPT` has none in the verifier.
- **nb in Harbor is the host's nb.** `auspex.json` `harbor.nb` is nb's
  self-contained linux-x64 publish; `run` builds it once into a
  `auspex-nb:<content hash>` image that each nb task's Dockerfile copies
  `/opt/nb` from, and refuses a publish whose `nb --version` is not the
  host nb's, since the host compiles the program (per stage, `{{work}}` as
  `/app`) and the image runs it. The agent (`Harbor/nb_agent.py`) is on
  Harbor's `PYTHONPATH` from `log/<id>/harbor/agents/`. nb writes its own
  ATIF to `agent/trajectory.json` (`--trajectory`), beside its JSONL
  (`agent/nb.jsonl`, with `nb.stderr.log` and `nb.exit`); ingest takes it
  as a vendor agent's. Bare stages get one too (`NB_TRAJECTORY`, so a runner
  script passes it on), though grading reads their JSONL. `NbTrajectoryTests`
  holds every `fixtures/nb-run` pair to reading the same both ways. The gate
  (`exams/gate`, `GateTests`, decision 12 of `agent-neutral-runs.md`) is opt-in:
  `AUSPEX_GATE=<publish dir> dotnet test --no-build --filter GateTests`,
  about five minutes on podman
  and uv needed; never rebuild while it runs. The filter takes `OracleGateTests` too (`exams/gate-oracle`,
  about four minutes). The publish must have `--acp`, so republish after an nb
  change the bridge sees.
- **Harbor's engine is rootless podman, and only podman.** `auspex.json` `harbor.engine`
  (`podman`, the default and the only value; `docker` and `modal` are refused with where their code went,
  `HarborConfig.Gone`) is Harbor's `environment.type` in
  every try's job file and the CLI nb's layer is built with; podman's
  local tag is `localhost/auspex-nb:<hash>`, spelled out so the compiled
  `COPY --from` resolves no short name. The log entry records it. Podman needs `podman.socket` running (Harbor's
  preflight probes `podman compose ls`), docker-compose v2 behind
  `podman compose` (podman-compose has no `ls` and rejects
  `exec --no-TTY`), a search registry, since the egress sidecar is
  `FROM gogost/gost`, and `compose_warning_logs = false`, since Harbor
  reads the compose banner as agent output; `run` checks the
  last three before anything starts (`HarborRun.CheckPodman`). The
  machine's setup is `docs/podman.md`; what was seen is
  `project/learnings/harbor.md`.
  The bare path's hooks pick their own engine (`command -v podman`).
- **A port on this machine reaches the agent through the relay, and only that port.** A base URL (or an nb
  provider's endpoint) whose host is loopback means the machine that runs Auspex (`HostRelay.Loopback`), unless
  the fixture's own services answer on that port (`image.serves`, as `fixtures/stub` declares 8765). A fixture
  names further ports in `image.host_ports`. `Runner.Relay` works out a run's ports and refuses when one does not
  answer; `HarborCompile.Task` writes `auspex-relay.py` and the `auspex-relay` service into the task's compose
  file (creating one for a fixture with no services, so `NET_RAW` is dropped there too) and compiles the policy
  with no host for a relayed model (`HarborCompile.Reached`), so the agent's phase is `no-network`. `Make` holds
  the host end while tries are made, at the directory the log entry recorded (`harbor.relay`). The relay passes bytes and holds no key. Never open the
  host's loopback to containers in its place. Not on a remote engine. A fixture's `image.allowed_hosts` join the
  model's host in the allowlist (`HarborCompile.Hosts`), and `run` warns, never refuses, when one of them is inside
  the engine's default container range (`HarborRun.SubnetWarning`). The plan is
  `project/plans/container-network-finish.md`; what was measured is `project/learnings/harbor.md`.
- **The engine is on this machine; a second machine file picks another.** `--config <file>` on `list`, `run` and
  `grade` reads that file in place of `exams/auspex.json` (relative paths still against `exams/`;
  `AuspexConfig.Source` is what messages call it). Modal, an engine off the machine, was taken out of the core on 2026-11-27 (`project/plans/remix.md`):
  `harbor.engine: modal` is refused with where it went (`HarborConfig.GoneWhere`), the code is at the git tag
  `modal-in-core`, and its plan, guide and example file are in `project/archive/` (`modal-runs.md` lists what it
  touched). The path for a remote engine went with it, having no other user.
- **A script Check changed after a Try through Harbor is graded again by Harbor's verifier** (2026-12-11; the
  user's decision of 2026-12-06, measured in `project/learnings/harbor.md`). `Verbs.GradeAgain` runs before any
  grading: `Regrade.Needed` finds the Tries, `Regrade.Try` has Harbor run today's verifier over the Try's kept job, and
  `Grade.Attempt` then holds a changed Check to the task the Try was last graded again with (`AttemptContext.RegradeTask`)
  before calling it `outdated`. **Only a Check that `HarborCompile.Outdated` names against the run's own task reads the
  regrade's verdict** (`AttemptContext.Regraded`, `Verdict.Regraded`); every other Check keeps the verdict from when the
  Try was made, though Harbor reran it, so no number moves for a Check nobody edited, and a different second answer is
  printed, never applied. Harbor matches a trial to a task by the task's name, so the compiled task is renamed to the
  trial's `task_name` (a Try from before the rename is `proctor/<exam>`). A Try of steps keeps its job in
  `<try>/harbor/`, a plain task in its one Attempt's. Nothing of `regrade/` or `regraded/` is published, since the task
  holds the Exam's checks. A comparison pass (`--judge a=b`) regrades nothing. The gate holds it
  (`GateTests.ATryGradedAgainInHarborsVerifier_GivesTheVerdictsItHad`). Declaring the diff as an `[[artifacts]]` entry
  was tried and dropped: Harbor collects `/logs/artifacts` whatever is declared and marks the entry skipped. The viewer
  does not show `regraded` yet.
- **An interrupted trial is torn down by Auspex, never left to Harbor** (2026-12-10, measured on podman,
  `project/learnings/harbor.md`). On SIGINT Harbor exits partway through its own cleanup, and a signal to Auspex alone
  used to orphan Harbor with the trial still running. `HarborRun.Trial` holds an `Interrupt` around the Harbor process:
  `Subprocess.Run` gives Harbor ten seconds to end, kills its tree, and `TearDown` removes everything named for the
  trial (`IsOfTrial`: `<trial, lower case>__…`, so the environment's project and each step's verifier's), containers
  with `--depend` since the sidecar holds the others' network namespace. Only around a Harbor trial: every other verb,
  and a bare Try, end on an interrupt as any program does. Not covered, on purpose (the user): a kill that cannot be
  caught, a shutdown.
- **What is unsteady in Harbor sits behind one Auspex-facing surface** (the user, 2026-12-06, on taking Harbor's regrade
  into `grade`). Something of Harbor's that changes between releases (a command and its flags, a layout it writes, a
  name internal to it) is known to one file, which the rest of Auspex asks in Auspex's own words and is answered in
  them, as `Run/Ingest.cs` already turns a trial into an Attempt and `Harbor/Compile.cs` alone knows the sidecar's
  name. A new use of Harbor is built that way from the start, so a pin that breaks it is a change in one place.
- **Every new Harbor release is read for one thing first** (the user, 2026-12-16): whether a simulated-user trial now
  leaves the target agent's ATIF trajectory. Until it does, an answer sheet runs on nb only (`Exam/Exam.cs:830`),
  and that is costing us now. What to look for and the other ways out are in `project/todo.md`, "Watch: an answer
  sheet on a vendor agent".
- **A check of the layer costs nothing.** Auspex checks that it drives
  Harbor and reads back what Harbor wrote, never Harbor itself and never a
  model: the unit tests, the gate (nb on Mock) and conformance (each vendor
  agent on the stub) cover it, with no hosted model, judge or gateway. A
  hosted model runs only in an exam whose question is that model,
  its spend agreed first. `AUSPEX_CONFORMANCE=1 dotnet test --no-build
  --filter ConformanceTests` runs the stub tries and the oracle pass (each
  `code-change` stage's `reference/<stage>.sh` as Harbor's `solution/`,
  every script check 1); podman and uv needed, about twenty minutes, $0.
- **The stub model is the vendor agents' Mock.** `fixtures/stub/services/stub.py`
  speaks Anthropic Messages, OpenAI Responses and Chat Completions and
  reads its script from the prompt: `STUB:run=<cmd>` (one call to the
  agent's shell tool, then `tools: <every tool the request offered>`),
  `STUB:fail` (500s), `STUB:hang` (the call, then silence). It runs as a
  compose service from the fixture's `image.services` directory, which
  compile copies into the task's `environment/`; Harbor puts such a
  service in the main container's network namespace, so the agent reaches
  it at `localhost:8765` and the host listens on nothing. Its tool list is
  how `Ingest.Kinds` keeps up with an agent's pin: a tool it offers that
  `Kinds` lacks is a conformance miss before any model ever calls it.
- **Codex and Qwen Code are installed in the image, never at trial time.**
  Both come from npm on Node 22 by nvm under `~/.nvm`, where Harbor's agents
  look. Harbor's Codex agent skips its install when `codex --version` is the
  pin; Harbor's Qwen Code agent reinstalls from the network on every trial,
  so Auspex brings its own (`Harbor/qwen_code_agent.py`, imported like
  nb's), which fails setup when the image's version is not the pin. Harbor
  runs both with approvals and sandbox bypassed (it has no other mode), so
  `denied` is 0 by construction, as under Claude Code's
  `bypassPermissions`. No vendor agent sees the program template: its
  instruction is the stage's prompt. `auspex.json` `agents.codex.config` is a native
  Codex `config.toml` (relative to `exams/`) that Harbor merges its base
  URL over: what an endpoint needs of the agent, such as a llama-server,
  which takes only function tools (`web_search = "disabled"`,
  `[features] multi_agent = false`).
