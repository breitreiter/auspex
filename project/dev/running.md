# nb, the bare runner and the checkout

Read before working on how nb is run bare or a checkout is made: `Run/Runner.cs`, `Run/Checkout.cs`,
`Run/GitFiles.cs`, program templates, hooks, script Checks' environment, a runner, the oracle. Moved out of the root `CLAUDE.md` on 2026-12-13; the root still holds
what applies everywhere.

- **The fixture is the world; what is under test is a value's.** An exam
  names one fixture, or has Scenarios that each name one and hold their own Stages. The fixture's checks join the exam's
  (a clash is a problem) and its default `expect` sits under the stage's. Only
  `repo/` is ever copied into the work directory, so the checker and the
  expectations are unreachable from inside it by construction. Auspex does
  the checkout once per try, lays the configuration's files over it
  (`ConfigurationSet.Overlays`), runs the try's setup hook and commits; before each stage
  it restores that commit unless the exam is chained, and after each it
  collects `diff.patch`. Both go by the commit the try began from, never `HEAD`, which an agent that
  commits its work moves (issue 23): bare it is `refs/auspex/start` in the checkout (`Checkout.Mark`), through Harbor
  the repository's root commit, found in the container (`HarborCompile.StartCommit`), so nothing was added to the image. A value's `files` and a tree parameter are a
  directory in the exam or a git revision (`GitFiles`; the `rev` a full
  commit id, as a fixture's `source.rev` is, anything else refused), and are part of the
  value's hash by content or by `git:<rev>[:<paths>]`; Auspex never reads
  what is inside. A parameter must be declared (`params` on the fixture, or
  on the exam for what the program reads) before a value may set it.
- **`program.nb` is required unless every configuration is a vendor's agent** (every one names an `agent` other than nb; `Exam.Load`, 2026-11-30).
- **`versions.nb` is `nb --version` from the host binary**, the `+commit`
  suffix stripped; `unknown` when it fails. It is read once per run.
- **nb's trailer carries `duration_ms` since nb 0.9** (nb f7df67f); the
  `max_duration_ms` check reads it and falls back to the attempt's wall time
  from the manifest. It carries no cost, so an nb attempt has none.
- **nb emits no `assistant_json` event**; the `answer_json` window is the last
  ` ```json ` fence in the last assistant message.
- **Program templates.** Placeholders are `{{prompt}}`, `{{stage}}` (the
  stage's id), `{{work}}` (the fixture checkout), `{{provider}}`, `{{model}}`,
  `{{harness}}`, `{{configuration}}`, `{{scenario}}`, `{{try_number}}` and
  `{{param.NAME}}` (a tree parameter as its directory). `{{work}}` is the path the *model* will
  see: the exam's `nb.mounts` replaces it when a runner is in effect, and a bare run ignores the mounts so
  `--runner none` stays a host shakedown. A prompt's newlines become nb continuation lines (` \`), so a
  multi-line prompt stays one directive. A prompt line that itself ends in a
  backslash cannot be expressed.
- **Hooks and script checks** run with `AUSPEX_EXAM_DIR`, `AUSPEX_FIXTURE`,
  `AUSPEX_EXAM`, `AUSPEX_CONFIGURATION` (the name), `AUSPEX_SCENARIO` and
  `AUSPEX_PARAM_<NAME>`, `AUSPEX_STAGE` (the stage's id), `AUSPEX_TRY_NUMBER` (the try's number),
  `AUSPEX_ATTEMPT_DIR`, `AUSPEX_WORK`, `AUSPEX_STAGE_JSON`, `AUSPEX_EXPECT` (the
  merged block), `AUSPEX_TRANSCRIPT`, `AUSPEX_DIFF`, `AUSPEX_RUNNER` (the
  runner script in effect, empty on a bare run), `AUSPEX_NB` and
  `AUSPEX_NB_CONFIG` (the host binary and its resolved config, which a
  hook mounts for the runner), `AUSPEX_CONTAINER` (`auspex-<exam>-<try id>`,
  which Auspex never uses), and `AUSPEX_WORK_MOUNT` (the path the model was told; the host path
  unless `nb.mounts` moved it). `hooks.configuration` runs once around a
  configuration's tries in a run (and in `build`), `hooks.try` once around
  each try (`try.setup.log`, `try.teardown.log`); `hooks.arm` and `hooks.sample`, proctor 0.3's names for them, are refused with the new ones, and a `try` hook is refused
  where a value runs through Harbor. Hooks run in the exam
  directory; script checks run in the stage's attempt, an exam's resolved against the
  exam directory and a fixture's against the fixture directory. Scripts exit
  0/1/2 for pass/fail/needs-judge; anything else is `error`, never folded
  into fail. A try's order is: fixture checkout, the values' files, setup hook,
  commit, then per stage restore (unless chained), nb, diff; then the teardown
  hook. Teardown runs whenever setup ran, even when setup failed, so
  it must be idempotent. `AUSPEX_WORK` is never deleted (`.auspex/` is
  gitignored).
- **nb gets the program on stdin, compiled on the host, bare or through a
  runner.** Each stage's resolved source is written as `program.nb`; Auspex then runs
  `nb --compile` on the host binary in the exam directory (so `@file`
  includes resolve against the exam) and writes the JSONL as
  `program.jsonl`; that is what goes down stdin, so the container never
  holds a path to a sheet. `program_hash` stays the source's. A program nb
  refuses loses the try. `RunNb` is one
  code path: without a runner it starts `nb --output jsonl [--config] -`
  itself with only `NO_COLOR` added to the environment; with one it starts
  the script with nothing on argv and the stage's environment plus `NO_COLOR`,
  and the script starts nb the same way. The bare path deliberately does not get that environment:
  `AUSPEX_EXPECT` in the model's reach would leak the answer. A runner that
  forwards its environment into the container wholesale would do the same.
- **The runner is the exam's, the binary is the machine's.** `exam.json`'s
  `nb` block (`runner`, relative to the exam directory like a hook, and
  `mounts`) says how the exam runs nb, because the runner only works with
  the hooks that make its container; `exams/auspex.json` says only where
  the host binary and its config are. `--runner` overrides for one run. A
  `runner` or `mounts` left in `auspex.json` is reported as a problem, not
  ignored.
- **Validation says "not yet" rather than silently skipping**: `answer_json_schema`, `max_cost`, a secret
  parameter through Harbor. A stage's
  `oracle` runs on nb only: bare, as nb's in-process oracle (its
  directives prepended by `Runner.OraclePrefix`); on Harbor, as
  `Harbor/oracle_user.py`, the simulated user, whose record ingest lines up
  with nb's trajectory (`Ingest.Oracle`). A vendor's agent beside a stage with a sheet
  is refused: Harbor leaves it no ATIF. A try with an answer sheet goes through Harbor only when it is
  one stage (`HarborCompile.Plain`): it is then compiled as a plain Harbor task, with no steps, and run by the
  single-task path into the try's layout (`Runner.RunAgentTask`), since the simulated user answers a task and never
  a step. A try of several stages with a sheet among them is refused through Harbor, and says to give it one stage
  (a stage's `when`) or to run it bare. An oracle's turn is a user step whose `extra.source` is
  `oracle`, with the sheet entries it answered from in `extra.keys`, the same bare and bridged; a question the oracle
  did not answer leaves no turn, only the ending (`oracle_miss`, `oracle_budget`), which through Harbor is in
  `core.json` and not in nb's own trajectory. The viewer shows the turn as the oracle's and says the ending.

- **Tries side by side, and one run per Configuration** (the user, 2026-12-14). `run --jobs N` makes a bare
  Configuration's Tries N at a time (`Runner.Side`): Configurations still go one after another, each between its own
  setup and teardown hooks, so a hook that holds something for its Configuration (a model loaded on imp) still holds
  it for every Try. A Try's hooks then run side by side, so an Exam's try hooks must not share anything between Tries.
  Through Harbor a Try stays one at a time (`n_concurrent_trials` 1), not yet looked at. What the Tries share is
  written under one lock (`status.json`'s counts, `starts/`), the log is synchronized, and a bare Try keeps its start
  in a local (`RunTry`): the `startTree` field is Harbor's only. A run holds an OS lock on each Configuration it may
  make (`Run/Making.cs`, `.auspex/running/<exam>/<key>.lock`) before it reads the Bank, because a Try's number is the
  Configuration's highest plus one and a run reads another's Tries in progress as lost: a second run of a held
  Configuration is refused whole, and runs of different Configurations go side by side in separate processes.
