# Changelog

Auspex's version is `<Version>` in `Auspex.csproj`; `auspex --version`
prints it and every log entry (`log/<id>/entry.json`) records it under `versions.auspex`.
The project was called proctor until 2026-11-28, and entries from before then say so.
Before 1.0 a minor bump means a breaking change to the layout, the file
formats or the vocabulary; a patch bump does not.

## Unreleased

- **Fixed: an nb Try through Harbor that uses an MCP server is no longer
  lost** as `adapter_unmapped` (issue 30). nb names such a tool
  `<server>_<tool>`, which does not say it is a server's; nb now records
  the server and the tool on the call, and Auspex gives a call so
  recorded the kind `mcp`, through Harbor and bare. The names are as they
  were, so a Check that names one still holds. So are nb's own
  `nb_list_resources` and `nb_read_resource`, offered beside a server's
  tools. A Try made with an earlier nb is read as before: its record does
  not say which calls were an MCP server's.

## 0.11.0 — 2026-12-28

- **Breaking: the oracle is removed; a user the agent can ask is a
  service of the Fixture.** A Stage's `oracle` (an answer sheet), the
  Exam's `oracle` block, the Checks `oracle_hit`, `oracle_turns` and
  `oracle_misses`, and the endings `oracle_miss` and `oracle_budget` are
  gone, with Harbor's simulated user and its ACP bridge. An Exam that
  names any of them is refused and told what replaces it. A simulated
  user is now an MCP server among the Fixture's services, which the
  agent asks by a tool: on nb, Claude Code, Codex and Qwen Code alike,
  bare or through Harbor, in a Try of any number of Stages
  (`docs/simulated-user.md`; `fixtures/asked-model` is a worked one).
  Tries of a Stage with an answer sheet are no longer read: keep the
  release that made them to read them.
- **New: `image.ask`** names the tool a Fixture's simulated user is
  asked by. A call to it is kind `ask` under any agent's name for it,
  and each Try keeps the declaration it was made under. It is no part of
  the Fixture's identity.
- **New: `image.models`** names the models a Fixture's service asks, by
  family and class, and `judges` entries of `exams/auspex.json` gain
  `class`. The machine says where each is served; `run` hands the
  service the endpoint, the id and the key, opens the endpoint's host to
  the task and records which entry served each role. The Fixture holds
  no address and no key.
- **Fixed: a Codex Try that uses an MCP server is no longer lost** as
  `adapter_unmapped` (issue 31). Harbor's trajectory drops the server's
  name, so Auspex takes it from Codex's rollout: the Attempt's
  `trajectory.json` names the call `mcp__<server>__<tool>`, as on Claude
  Code and Qwen Code, and its kind is `mcp`. A Check that names a Codex
  MCP tool gives that whole name; `agent/trajectory.json` is Harbor's.
- **Fixed: an Exam of vendor agents was said to lack `program.nb`** on a
  machine that serves none of its Fixture's models. Only the missing
  models are said now.
- **Layout: `.ask-conversation`** in a workspace is the simulated user's
  conversation id, left out of every Stage's diff.

- **Layout: a bare Try's trajectory is ATIF v2, in
  `trajectory.atif.jsonl`.** Auspex asks nb for that name, and nb (from
  0.10.0) writes ATIF v2 to a `.jsonl` file. A Try
  through Harbor, and every Try made before, keeps `trajectory.json` in
  the version its agent wrote. An Attempt has one or the other; every
  command and the viewer read whichever is there, and `publish` copies
  it. `AUSPEX_TRAJECTORY` names the file the Attempt has, so a script
  check that parses it as one v1 JSON document is handed JSONL on a new
  bare Try: read `AUSPEX_STEPS`, which is the same whatever the agent
  and the version. An earlier nb writes v1.7 under the new name, which
  is read as it always was.

## 0.10.0 — 2026-12-22

- **Fixed: a new install could not read the example Exams.** The
  installer gives the latest release and the guide cloned `master`, whose
  Exams had been written for a later Auspex since 0.5.0: `auspex run
  playground`, the first command, ended in a JSON error. The guide clones
  the release's own tag now, the installer prints that line, and a
  release is offered as the latest only after the guide's own steps have
  worked on it in a clean container.
- **The exam skill says how to prove a Check**: break each part of the
  right answer alone, and try the right answer in more than one wording.
  In 5 of 8 Tries of `agent-onboarding`'s `toolshed`, an agent that had
  called its Checks proven had written ones that let a wrong unit through
  or failed a right answer. It also says to ask a chatbot what its people
  ask, with no reply format added.

- **A field `exam.json` does not have is a problem now**, wherever it
  is: `auspex list` and `run` name it. Until now an invented or misspelt
  field was dropped without a word. A key starting `//` is a comment.
- **When nb refuses a provider entry, the reason names the field it
  lacks.** It stopped at the colon before the list. The docs say which
  entry needs a `Model`: the one `ActiveProvider` names.

- **An export no longer refuses over a Try that was not published.**
  `publish` leaves out Tries made from uncommitted files, and
  `auspex-view --export` then stopped at any link to one. The words stay,
  the link goes, and the output names the Tries. Any other dead link
  still stops it.
- **Breaking: a comparison is read across its Scenarios, by a fixed four
  tests** (`project/plans/reading-across-scenarios.md`). Every Try is
  read as it was; what changes is how a comparison reads them.
  - Correctness Checks held, quality Checks held, tool calls and tokens
    are each read across every Scenario compared, a Try ranked only
    against Tries of its own Scenario (van Elteren), always, whichever
    way each Scenario points. The reading across has how the Scenarios
    point (`pointing`: better, worse, no difference) and each side's
    medians by Scenario (`medians`, `other_medians`).
  - The verdict is the reading across for correctness Checks held. A
    comparison `reverses` only when one Scenario is confirmed better
    and another confirmed worse; `better_here_worse_there` is no longer
    given. A stamped Analysis that pinned it still reads it.
  - Among several Scenarios, one Scenario's cell only describes: its
    Measures have no `p`, no `confirmed` and no `assessment`, only the
    direction and the pairings. A comparison of one Scenario
    (`--scenario`, or an Exam with one) is that Scenario's test, as
    before. `confirmed_differences` counts the four confirmed;
    `findings` is each of the other three confirmed, a `measure` and an
    `assessment`, and `role`, `in` and `not_in` are gone.
  - **Time is not compared.** `duration` is gone from a cell and the
    reading as one, and is refused as a Prediction's metric: name
    `tool_calls` or `tokens`. A stamped Analysis that pinned time says
    of it "not compared now" until it is stamped again.
  - **A Check is not tested**: it is counts on each side. `by_check`
    sums each Check over the Scenarios with a `direction` (`more_often`,
    `less_often`, `as_often`) and how the Scenarios point; a Check of
    one Scenario (`by_check` in a cell) and a Stage (`stages`) have no
    `measure`.
  - `passed` on a cell and the reading as one: the Tries that held
    every correctness Check, of the Tries, on each side.
  - A `too_few` assessment says why (`too_few_because`): `tries`, too
    few to confirm anything, or `alike`, enough Tries this much alike.
- **A comparison counts only the Checks both sides are asked.** A Check
  whose `when` asks it of one side alone is left out of Checks held,
  quality Checks held, `passed` and a Prediction's outcome on both
  sides, and named in a caution of kind `one_side`; a Prediction of such
  a Check is refused. A Configuration's own numbers still count every
  Check asked of it.
- **Breaking: a caution is a record**, in `cautions` of a comparison
  and, new, of the report: `kind`, a short `fact`, the whole `sentence`
  and the `address` of what it is about; one a kind. It was a sentence.
  Quote the `sentence`.
- **A Prediction that names no Scenario is read across every one**, by
  the same test, in an Exam with several (`across` on its outcome). A
  list of Scenarios stays refused, and so does one across every
  Scenario of a Check some Scenario does not ask.
- **A predicted change of a Check first graded after the Tries it is
  read on is post hoc** (`post_hoc` on the change, a label on the
  Prediction): the Check may have been chosen for what those Tries
  showed. A label, never a refusal.
- `answer/6` and `configurations/7`. Nothing reads the earlier forms:
  build the report again.
- The viewer: the comparison's page is Results, Scenarios and Checks
  in one grid, with a ringed check for confirmed; the Exam's page reads
  every Scenario by default where there are several, in short words;
  cautions are facts in the header of both; no page shows time. Stale
  Tries have no page and no count (`/<exam>/stale` is gone, 404): they
  are in no number, and `auspex list` says each with its reason.
- **A tool an MCP server brought has a kind: `mcp`.** A call to
  `mcp__<server>__<tool>` lost the Try as `adapter_unmapped` on every
  agent, since no table can list a Configuration's servers; it is now
  counted as kind `mcp`, and `tool_args` takes `"kind": "mcp"`. Qwen
  Code's `task_stop` is kind `shell`, as Claude Code's `TaskStop` is.
- **Where an agent's model calls went is recorded** (issue 9). Each
  stage's manifest has `endpoint`, the agent's `base_url` or nb's
  provider `Endpoint` as written, `${VAR}`s unresolved. It is no part
  of what a Try met, so a changed endpoint stales nothing, and the
  report does not show it. A Try made before records none.
- **Fixed: a directory a service handed over is kept.** `image.collect`
  takes a file or a directory as its `path`, and the verifier got
  either; the Attempt kept only a file, so a record Check of a
  directory found nothing. A Try made before the fix is read where
  Harbor left the directory.
- **`run --jobs N`** makes N Tries of a Configuration at once when nb
  runs bare; its hooks stay around all of them, and Tries through
  Harbor are still made one at a time. **A run refuses a Configuration
  another run on the machine is still making**, since both would take
  the same Try numbers: runs of different Configurations can go side by
  side in separate processes.
- **`auspex tries <exam>`** lists every Try in the Bank, one line
  each, with what became of it (counted, not counted, not graded,
  Stale, lost, Practice) and why, what it held, its turns, calls by
  kind, tokens and cost, and the Checks it did not pass. `--json`
  answers as `tries/1`. The first of the verbs for reading Tries
  (`project/plans/reading-tries.md`).
- **`auspex read <exam> <try>[/<stage>]`** prints a Try's Stages as
  pages to read: each step, what was written, the Checks that did not
  pass and the answer whole. Long text is cut and every cut says how
  much it leaves out; `--step N` prints a step whole, `--only <part>`
  one part, of every Try when none is named. `--json` answers as
  `read/1`, nothing cut. A lost Try is read as far as it left a record.
- **`auspex grep <exam> <regex>`** holds a regular expression to
  every line of the record of the Tries, whole: each hit with its Try,
  Stage and step, then in how many Tries of each Configuration, and
  the Tries with none. `--in`, `--kind` and `--try` narrow it;
  `--json` answers as `grep/1`. Nothing is graded and no Exam edited.
- **Fixed: `--configuration` given twice narrows to both** (issue 25).
  `run --configuration a --configuration b` made only `b`, and said
  nothing of `a`. The flag is repeatable now, as `--label` and `--try`
  are, on every verb it narrows; `compare`, which asks of one, refuses a
  second.
- **The viewer lists lost Tries** at `/<exam>/lost`, Practice ones
  among them, each with the Stage it was lost at and the run's reason,
  and its Stages open as far as they left a record. The Exam's page
  links there. A lost Try was on no page before.
- **A skill for reading Tries**, `skills/auspex-reading/`: the order
  to read one Try and a set in, and the rules that keep a finding
  true to the record. `auspex-exam` and `auspex-analysis` point at it;
  copy it into your agent beside them.
- **Fixed: every Try through Harbor failed to start** with `ImportError:
  cannot import name 'APIError' from 'postgrest.exceptions'`. uv took a
  pre-release of a dependency on its own (supabase 3.0.0a3, for Harbor
  0.26.0's `supabase>=2.28.2`). Auspex now runs Harbor with
  `--prerelease disallow` beside the 7-day cooldown.
- **`auspex <verb> --help` is that verb's help**: its entry of the usage
  and the flags that name it, cut from `auspex --help`, which still lists
  everything.
- **A practice or Stale Try's Stage page says so**, as a tag beside its
  title; hover it for what it means (a Stale one, what moved).
- **The viewer's Checks tables hang each role beside its Checks**, on the
  Exam's page and a Configuration's: a Kind column names the role on its
  first row, a rule runs above each role's group only, and Correctness and
  Integrity read louder than Quality and Observations. The Exam's page
  says which Stages a Check is asked of only where that differs.
- **"nb on Mock mock" is "nb on Mock"**: a model named as its provider
  is said once. `summary.md` keeps a blank line before "How this was
  counted" whichever section comes last.
- **A record script is handed the steps as `read --json` gives them**
  (#28): `AUSPEX_STEPS` names a file under the schema `steps/1`, each
  call unwrapped (Qwen Code's `tool_call`, Codex's `exec` script) with
  its kind, its arguments as typed and its own result. A script need
  not walk each agent's trajectory its own way any more.
- **Codex's code-mode header is taken off a result** (#28): `Script
  completed`, the wall time and `Output:` no longer open every result,
  so a `result` pattern anchored at the start matches. A `Script
  failed` result is now an error, which Codex marks nowhere else, so a
  Check on errors can count it.
- **Codex in code mode is read.** Codex 0.163 calls one tool, `exec`,
  whose input is a script that calls the others; a Try made with it
  was lost as `adapter_unmapped`. A script is now each tool it calls,
  in its order, with the arguments it gives (`exec_command` is kind
  `shell`, `apply_patch` is `edit`), and each is counted as a call, so
  a Check by kind or pattern reads it as it reads any agent's (#28).
  The script's one result is each tool's. A script that calls no tool
  is `exec`, kind `meta`.
- **Fixed: a `tool_args` Check's evidence is the calls that matched**
  (#27): the tool or kind, `args`, `pattern` and the call's own
  `result`, with `min` or `max` too. It was every call to the tool or
  kind, so the viewer and `auspex check` pointed at steps the Check was
  not about. One that matched nothing points at nothing. A result is
  held to the call of its own step. `grade` again to correct the
  evidence of Tries already graded.
- **Fixed: the viewer's folded step says what it hides** (#26): the
  lines after the first of a command, a result or a message, and the
  calls after the first, as `+212 lines, +2 calls`.

## 0.9.0 (first released in 0.10.0)

- **Breaking: friction is removed, whole.** Where an agent struggled is
  asked by Checks you write from what the Tries showed
  (`docs/configuration.md`, "Suggested Checks: where an agent
  struggled"), tried over Tries already made with `auspex check` and
  given a role like any other. Auspex no longer flags steps by rules of
  its own, and no model reads a Try for it. What went, and what each is
  now:
  - `auspex friction` and `--reader` are refused. Read the Tries and
    write a Check.
  - The `surface` block in `exam.json` is refused. What it named goes
    into the Checks: a command, a docs path, a host.
  - A Prediction's metric `flagged_steps` is refused: name
    `quality_held`, or the Check that asks what was meant.
  - `grade` no longer writes `friction.json` in an Attempt, `report` no
    longer writes one beside `stats.json`, and `publish` no longer
    carries it. A `friction.json` or `friction-reading.*.json` already
    in a Bank stays there and nothing reads it.
  - `configurations/6` and `answer/5`: `flagged` is gone from a Try, a
    Configuration's Tries, a cell and the reading as one; `friction`,
    `flagged_per_try` and `other_flagged_per_try` are gone from a
    cell of `compare`. `summary.md` loses the Flagged steps columns.
    Nothing reads the earlier forms: build the report again.
  - A stamped Analysis that pinned flagged steps says of it "not
    compared now" until it is stamped again.
  - No page of the viewer shows flagged steps or a Friction section,
    the Stage page among them: an Attempt's `friction.json` from
    before is left in the Bank and read by nothing.

## 0.8.0 (first released in 0.10.0)

- **Suggested Checks** for where an agent struggled, in
  `docs/configuration.md`: ran its help, searched its docs, read its
  internals, used a substitute and the rest, as specs to copy.
  `tern-docs` and `agent-onboarding` carry some as observations. An
  observation added after the first grade is said as one, not as a
  fault found later.
- **`tool_args` counts**: `min` and `max` hold how many calls match
  everything the Check names, so a Check can ask "ran its help at most
  twice". A Check without them is asked as before.
- **A comparison's sentence names the costs that lean** where every Try
  on both sides held every correctness Check: "Leaning worse, not
  confirmed: tool calls, tokens." They are all that tells such a pair
  apart, and the sentence named a cost only when confirmed.
- **The viewer shows an Exam's Analysis on the Exam's page**, in a
  section of its own, and no longer at `/<exam>/analysis`, which is
  gone. A citation of that address in an Analysis is refused by
  `auspex analysis`.
- **A Try in `compare`'s answer carries its Checks' answers by name**
  (`checks` on each Try): every Check that did not pass, whatever its
  role, and every observation with its answer, by Stage, with the
  verdict's reason. From a Check to its Tries, and to the Try that
  failed differently from the rest, without opening a file.
- **Breaking: `configurations/5`. Quality Checks held is a measure.**
  The `quality` role computed nothing until now. Each Try now gives the
  quality Checks it held, of those asked and answered (`quality_held`,
  `quality_asked` on a Try; absent where no quality Check applies), and
  every comparison carries the measure `quality` beside `held`, in each
  Scenario and read as one, compared the same way, more being better.
  It makes no verdict and is never joined with correctness: it is a
  finding when confirmed and is counted in `confirmed_differences`. A
  quality Check that errored, needs a judge or is outdated is one fewer
  asked and takes no Try out. Where every Try on both sides held every
  correctness Check, a comparison's sentence says so and reads quality
  in its place. A Prediction may name the metric `quality_held`.
  `summary.md` has a column for it, and the viewer shows it wherever a
  quality Check is asked. `answer/4`, not yet released,
  gains the same fields in place. Flagged steps are still computed
  beside it.
- **`run` warns when an agent's host is a name with no dot** (`library`):
  a statically linked agent such as Codex may never resolve it inside
  its container. Spell it in full.
- **Fixed: `grade` no longer ends on an exception when the Bank holds a
  Practice Try of a Configuration since taken out of the Exam** (issue
  24). Its Attempts are orphaned: kept, said, and read by nothing.
- **The env file no longer loses to a variable exported empty.** A
  value in `~/.config/auspex/env` is used when the environment holds
  the name with nothing in it.
- **`auspex setup` is no longer a wizard.** Breaking for anyone who
  scripted around it. It reads `exams/auspex.json` and `exams/nb.json`,
  asks for each `${VAR}` they name that nothing sets (a key at a prompt
  that shows nothing), keeps it in the env file, tries it where it is
  used, and exits; `auspex setup <NAME>` asks for one again. The config
  itself is written by you or your coding agent, never by setup, which
  only writes a first copy of each file where there is none. With no
  terminal it asks nothing, says what is not set and exits 0 (it was
  exit 2). Every variable is asked for unseen and never printed, an
  address as well as a key; a key written into the config itself is a
  `problem:` in `setup --check`. Gone: the provider menu and its catalogue, the jobs,
  `exams/setup.json` and `exams/sandbox-plan.md` (files left on a
  machine are read by nothing and can be deleted). A gateway is now an
  address and a variable like any other.
- **`setup --check` reads the config alone.** One line per variable and
  per place a key is used; `--probe` tries every key and prints the
  model ids it reaches, where `setup.json` held them before. Its lines
  changed: there is no `provider` or `job` line.
- **`auspex check <exam> <check>` tries one Check over Tries already
  made and grades nothing.** The Check is the one in `exam.json` as it
  is on disk. It lists the Attempts its `why` links to first, then every
  Attempt that did not pass or that the last grade answered otherwise,
  each with the step's address; `--linked` and `--try <id>` narrow it,
  and `--json` answers as `check/1`. Until now a Check was tuned with
  `grade`, and every wording tried became a standard with a grade on
  every Try. A model Check's cost is said first and its answers are kept
  for the `grade` that follows.
- **A script Check can say it reads only the record: `"reads": "record"`.**
  It then runs on the host over the Attempt's files, for a Try through
  Harbor too, with `AUSPEX_TRAJECTORY` (new, for every script),
  `AUSPEX_DIFF` and `AUSPEX_EVIDENCE_<SERVICE>`, and no workspace. It is
  compiled into no verifier, is never `outdated` and never needs a
  regrade, so it can be written after the Tries are made. It is kept
  under `record/` in the Exam's or the Fixture's directory (refused
  elsewhere), and nothing under `record/` outdates a verdict. Nothing
  changes for a script without the field. Adding the field to a Check
  changes the standard, as any change to a Check does.
- **What a service handed the Checks is kept in the Attempt**
  (`evidence/<service>/<file>`), for a script that reads the record. An
  Attempt made before this is read where Harbor left it. Not published.
- **A stamped Analysis pins its cited Predictions (`analysis/2`).**
  `analysis --stamp` records how each change of a cited Prediction had
  come out (`predictions`), and the page and `list` say when one reads
  otherwise now, as they do for a comparison. A stamp written as
  `analysis/1` is still read and says nothing of Predictions until the
  Analysis is stamped again.

- **A reader's points are no longer counted (`friction/4`).** Breaking
  for a file a reader added points to: `summary.flagged_steps` is the
  steps inside the rules' points only, and the reader's own count is
  `reader.points` and `reader.steps`. Until now `friction --reader`
  summed its points into flagged steps, so a comparison of Tries a
  reader had read with Tries it had not, or Tries read by two readers,
  mixed two measures and said nothing. A reader's points are places to
  look. A `friction/3` file is still read: one with no reader reads the
  same, and one with a reader's points is counted by the rules' points
  alone, with nothing to run again.
- **A Check's `why` is Markdown, and its links are viewer addresses.**
  A Check added after reading a Try links to the step where the
  behaviour was seen, in the form an Analysis cites in. The viewer
  renders the links, and `grade` says when one leads nowhere (no such
  Try, Stage or step here, or a quoted link text the step does not
  hold). No field was added.

- **`run --practice` prints what each Stage ended with**: its tool
  calls, how it ended, the agent's last message (twelve lines of it)
  and where the Stage is, and says to read a Practice Try before making
  the counted ones.
- **A step on the transcript page links to itself.** Its id is a link
  that opens the page on that step, to copy or send.
- **Breaking: `answer/4` and `configurations/4`.** Three words changed
  in the files `compare`, `coverage` and `report` write; nothing else
  about them did.
  - A measure's `direction`, and a comparison's `verdict`, is
    `no_difference` where it was `same`: the pairings balance, so none
    was seen. The sentence says "no difference seen on …". "The same"
    stated a finding that a handful of Tries a side cannot support.
  - A Prediction's outcome is `no_difference` where it was `no_effect`.
  - A measure's `assessment` has a sixth word, `too_few`: not confirmed,
    no lean, and these Tries could have confirmed no difference however
    they fell. `unclear` is now only the case where they could have.
  An Analysis stamped before this reads on; a pinned `unclear` that is
  now `too_few` is said as having moved.
- **A Prediction can say `same`**: no change in a Check or a metric. It
  is contradicted by a confirmed difference and never supported; when
  none is seen the report says so, and that this does not show the two
  are the same.
- **Integrity has its own count.** `failed_integrity` on a
  Configuration's tries in `stats.json` is the Tries an integrity Check
  took out, of those graded, apart from the ones a broken Check took
  out. `summary.md` lists them, and a comparison carries them as a
  caution, so an agent that cheats more is said to and does not only
  have fewer Tries.
- The report's methods text says what the test reacts to (one side being
  more consistent counts) and that checks held weights a Stage by its
  number of correctness Checks.
- **`tool_args` can name a kind of tool, a pattern and the call's result.**
  `kind` (`shell`, `read`, `skill`, …) in place of `name` makes one Check
  work across agents, whose tools have different names; `pattern` is a
  regular expression held to every string among the call's arguments;
  `result` is one the same call's own result must match. A Check that
  uses none of them reads as before.
- **A Check in a role's list need not reach every Stage.** One that only
  some Stages declare has its role where it is asked. Until now
  `grading.correctness`, `integrity` and `quality` refused it. A name
  nothing declares is still refused.
- **A judge may quote code from a diff without its `+` and `-`
  markers.** Such a quote was discarded as not verbatim, which left
  `judge` Checks over `diff` at `error` (13 of 48 refused quotes in the
  verdicts looked at). Each side of the diff is checked apart, so a
  quote cannot join old code to new. A verdict that was `error` is asked
  again by the next `grade`, as always.
- **The `tool_calls` window shows the end of a long call.** Arguments
  over 400 characters were cut after the first 400, which hid a command
  at the end of a heredoc from the judge. They now show their start and
  their end. **A model Check over `tool_calls` is asked again** for each
  Attempt that has a call that long, since the request changed.
- **`exams/exam-authoring` is retired**, with `fixtures/authoring-ledger`,
  `authoring-stock` and `authoring-widgets`. It graded the Exams an agent
  wrote with whatever Auspex the checkout had last built, not the one
  the agent was shown, and it still pinned docs from before the rename.
  It had no current Tries. `agent-onboarding` asks the same kind of
  question and grades with the Auspex in its Fixture's image. The files
  are in git history (last at `e934212`).
- **A script Check changed after a Try through Harbor is graded again,
  not left `outdated`.** `grade` has Harbor run its verifier again over
  each such Try, from what the Try kept (each Stage's diff, a service's
  evidence), with no agent started and no model called. It says so
  first, needs the engine, and takes about half a minute a Stage. A new
  script Check is graded over the Tries already made the same way.
  - Only the Checks that changed take the new verdict, which carries
    `regraded` (the time) in `checks.json` and the grade. A Check nobody
    changed keeps the verdict from when the Try was made, and `grade`
    says when it answered differently the second time.
  - A Try keeps what it was graded again with in `regrade/` (the
    compiled task, Harbor's output, `regrade.json` as `regrade/1`) and
    each Attempt the verifier's output in `regraded/`. Neither is
    published.
  - Still `outdated`, with the reason printed: a Try that kept no Harbor
    job, one whose Stages are not the Exam's now, one Harbor refuses.
    What a script cannot ask afterwards is what the Try did not keep (an
    ignored file, a process, a service's state nothing collected).
  - The verifier's image is a later build than the one the Try ran in.
  - Run on rootless podman on a Try of steps, a plain task and a paid
    Try made at Harbor 0.24.0. Not run: an interrupt during a regrade
    (it is torn down by the code a trial's is).

- **Three edits to an Exam no longer cost its Tries.**
  - *A Markdown file beside the Exam.* Editing `PLAN.md`, or any `.md`
    at the top of an Exam's or a Fixture's directory, marked every
    script Check of every Try through Harbor `outdated`. Only
    `README.md` was left out. Now all of them are, and none is copied
    into the verifier. **A script Check that read such a file through
    Harbor no longer finds it:** keep the file in a subdirectory.
  - *Rewording a Check.* A Check's `description` and `why` were part of
    the standard's hash, so rewording one left every Try "not yet
    graded". They are out of it. A grade made before this is filed under
    the earlier hash and is still read, until the first reword after
    upgrading: `grade` once then, and it does not happen again. A
    Prediction pinned under the earlier hash is read the same way.
  - *Renaming a Configuration.* `was` takes a plain earlier name, so
    Tries made under it are read as the renamed Configuration's.
- **Fixed: `grade` marked every script Check `outdated` for Tries filed
  under a key from before whole Configurations** (since 0.7). The task
  compiled for such a Try sits under the key of then, and was looked for
  under the name of now, so it read as "kept no compiled copy". Nothing
  was lost unless `grade` was run on such an Exam; if it was, `grade`
  again puts the verdicts back.
- **Ctrl-C during a Try through Harbor cleans up after itself.** Until
  now it left the Try's compose project in the engine for good: Harbor's
  egress sidecar still running, the other containers exited, and the
  network. And a signal sent to Auspex alone left Harbor running the
  trial to its end, model calls included, for a result nobody read.
  Auspex now takes SIGINT and SIGTERM while a trial runs, ends Harbor,
  removes what the trial left and exits 130; a second one leaves at
  once. The same removal after a trial that ran out of time now finds a
  verifier's project for each Stage and removes the sidecar, which it
  missed before.
- **A Prediction no longer reaches the Checks' container.** The copy of
  an Exam compiled into a Harbor task's `tests/` held
  `predictions/*.json`, which can say what is planted. The agent never
  saw that copy, but its code runs beside it when a Check runs it. No
  verdict was ever held to a Prediction, so none goes `outdated`.
- **A correctness Check that errors no longer counts against the agent,
  and is flagged until it is fixed.** A script that crashed or exited
  with something other than 0, 1 or 2, a built-in that could not read
  what it needs, or through Harbor a verifier that left no verdict, made
  the Stage wrong. Now, with no `fail` beside it, the Stage is undecided
  and its Try is listed and in no number, as a Try that failed an
  integrity Check is. `grade`, `list` and `run` name the Check, how many
  Tries it took out and its first reason; `stats.json` carries them as
  `errored_checks`, `summary.md` has a section, and every comparison
  that reads those Configurations has a caution. `run` says it before
  making anything, so nobody makes more Tries into the same fault.
  **Numbers can move:** a Try that was counted as wrong for an errored
  Check is now out of the count. A script that should count the agent's
  own doing as wrong exits 1 for it.
- **A vendor's agent that exited on an error of its own is said.** Such
  a Try (`agent_error`) can be the model's endpoint failing in the
  middle of the work. It is graded and counted as before; the report
  (`agent_errors` in `stats.json`, a section of `summary.md`) and every
  comparison's cautions now name the Tries, so a reader opens them.

- **A Fixture says when its services are ready, and a Try whose services
  are not is lost.** `image.ready` in `fixture.json` is a command and a
  `timeout_s`, run in the agent's container: waited on before the first
  Stage, asked again before each later one, and waited on by the Checks'
  container too. Where it does not succeed the Try is lost with "the
  fixture's services were not ready", and no agent is started. Before
  this a service that was slow gave the agent "connection refused" on
  its first look, and one that never started gave a whole Try of an
  agent working against nothing. It is compiled as Harbor's own health
  check, which does not depend on the engine's. Adding it to a Fixture
  changes what a Try met, so that Fixture's Tries go Stale; a Fixture
  that does not name it is unchanged. `docs/service-fixtures.md`,
  "Saying when the services are ready".
- **Every file of a compiled task is readable by anyone.** Git keeps no
  read bits, so a file of mode 640 in a checkout reached a rootless
  container unreadable, and a service whose config it was exited. A
  compiled task's files are now 644, or 755 where executable, and its
  directories 755, whatever the checkout's allow. No hash reads a mode,
  so nothing goes Stale.

- **An agent that commits its work is no longer graded as having changed
  nothing** (issue 23). A Stage's diff was taken against `HEAD`, which the
  agent's own `git commit` moves: `diff.patch` came out empty, and through
  Harbor every script Check was asked about the Fixture as it began. The
  diff is now taken against the commit the Try began from, and a Stage
  that starts fresh is restored to it, bare and through Harbor. Nothing
  in an image or a record changed, so no Try goes Stale. A Try already
  made in which the agent committed is still wrong: its empty diff is
  the evidence, and only making the Try again corrects it. The signs are
  an empty `diff.patch` beside a transcript with edits.

- **The Analysis: an agent's account of an Exam, kept beside it and
  held to its evidence.** `exams/<exam>/analysis.md` is plain Markdown
  written by the person's agent; every claim links the comparison, Try
  or transcript step behind it by the viewer's own address, and a link
  to a step in quotation marks is a quote. `auspex analysis <exam>`
  checks that every address resolves and every quote is in its step
  (`--json`: `analysis-check/1`); `--stamp --by "<harness>, <model>"
  [--with "<name>"]` writes `analysis.json` (`analysis/1`) with the
  byline and what each cited comparison read. The viewer shows it at
  `/<exam>/analysis` as its writer's account, with what has moved since
  the stamp, and `list` says the same in a line. Both files are in no
  hash and never compiled into a task. Auspex writes none of the prose
  and calls no model for it. The guide for the agent is
  `skills/auspex-analysis/`; `docs/cli.md`, "The Analysis". Nothing
  existing changed shape.
- **A comparison names every measure it confirmed.** Its verdict is
  still correctness Checks held and nothing else. After that its
  sentence now says each other measure confirmed and where
  ("Confirmed apart from that: missing-amount better in as-a-user-asks
  (not confirmed in as-camunda-asks); tokens worse in every scenario
  compared."), and the same is `findings` in `answer/3` and in each of
  `stats.json`'s comparisons. A comparison whose finding was a quality
  Check read as "the same" and nothing more. **`confirmed_differences`
  now counts each Check too**, so its numbers are larger than they
  were; `by_check` is in each cell of `stats.json`'s comparisons as it
  was in an answer's. Both schemas were already new in this release
  and keep their numbers.
- **The viewer:** a Prediction is headed by the two Configurations it
  is about, with its name beside them, and reads "1 of 2 predicted
  changes confirmed"; a role heads its Checks as one word; a Try's page
  names its Scenario and says how many Stages a Try has there; the
  Comparison page lists the confirmed measures by Scenario.
- `grade` said `--value`, a word from before Configurations, of the
  Tries it left alone.
- **Breaking: `friction.json` is `friction-rollup/2`.** Each kind of
  friction names every place it happened (`places`: the Try's number,
  the Stage, and the first step flagged there), where it named one
  example. `example` is still written. On a Configuration's page each
  line of friction has, under it, a link to every transcript it was
  seen in, opening at that step; the flagged steps a Try are a line
  over the table.
- **The viewer's pages are laid out again**, as agreed page by page on
  a layout canvas. The Exam page names the baseline and the Stale
  Tries, has a Scenarios section, and shows each Configuration as two
  lines under one bar (search, Scenario, a filter per label key,
  Compare): strips centred on the baseline, then one word for each
  measure against the baseline, with the pairings behind it in a
  tooltip. No page shows a percentage change. A Configuration's page is
  one page for every Scenario and compares nothing. A comparison is two
  columns, the baseline on the left, for one Scenario or all. Checks are
  grouped under what their role decides, with no badge. Stale Tries have
  a page (`/<exam>/stale`). Coverage has none: `/<exam>/coverage` goes
  to the Exam's page and still answers `?format=json`.
- **Breaking: every measure carries one word, its `assessment`**, read
  from its pairings: `better` or `worse` when confirmed, `leans_better`
  or `leans_worse` when not confirmed and one side is ahead by at least
  half of all pairings, `unclear` for anything nearer to even. A lean
  describes the tries on file and decides nothing; a Prediction's
  outcome still goes by confirmed alone. `compare` and `coverage` answer
  as `answer/3` (coverage names the `baseline`), and `list --json` as
  `list/2` (each Exam names its `baseline`). Nothing was removed from
  either.
- **Three counts a page used to lack**, so the viewer works none out.
  A comparison says its `confirmed_differences`: how many of its
  measures are confirmed, of those compared (`compare`, and each of the
  report's `comparisons`). `stats.json` has `totals`, each Configuration
  by name over every Scenario (counted Tries, how many passed, Stale
  Tries), and `stale_tries`, every Stale Try in the Bank.
- **Breaking: an Exam names one baseline, and `from` no longer says what
  is compared.** `"baseline": "<name>"` in `exam.json` names the one
  Configuration every other is compared with by default: in the report,
  by `auspex compare <exam> <name>` with no second name, by `compare
  --label`, and by a Prediction with no `against`. Until now each
  Configuration was compared with the one it was made `from`. An Exam
  that names no baseline compares nothing by default: add the line. A
  Prediction that relied on `from` and is about anything but the
  baseline needs its `against` written out. `stats.json` is
  `configurations/3`: it names the `baseline`, and `comparisons` is
  every other Configuration against it. The baseline changes nothing a
  Try meets, so adding or moving it costs no Tries. `retire` refuses the
  baseline and no longer refuses a Configuration another was made
  `from`; `--anyway` is accepted and does nothing. A retired
  Configuration cannot be named as the baseline. `list` prints it.
- **The viewer's Exam page shows one Scenario at a time** (tabs,
  `/<exam>?scenario=<id>`), a Configuration a row, with a filter by
  label above the table. A Configuration's page is
  `/<exam>/configuration/<name>?scenario=<id>`; the earlier
  `<name>@<scenario>` is sent there. Counts of Configurations no longer
  count one in each Scenario.
- **`compare`'s sentence says when it could have shown nothing.** "The
  same on correctness checks held" from Tries too alike or too few to
  confirm a difference now ends "which tries this much alike could not
  have shown to differ". A Prediction's `measure.direction` reads by the
  measure's own sense, as a cell's does (more flagged steps is `worse`);
  it meant only "higher" before. `methods` defines `change`,
  `direction`, `start_not_compared` and the friction labels.
- **A Configuration's `address` in an answer is by its name**
  (`/<exam>/configuration/<name>?scenario=<id>`), where it held the
  unit's key inside the code, escaped. "Better here, worse there" now
  says "None of these is confirmed" where no Scenario's difference is,
  and marks the ones that are.
- **`run` names a Configuration and its Scenario** where it printed the
  key the code holds (`scenario=toolshed,qwen`): `qwen in toolshed`
  where each stands, `qwen@toolshed/5/<stage>` as each Stage ends.

## 0.7.0

Breaking: an Exam's form, the commands that select and compare, and
`stats.json`, the answers and `combinations.json`. Axes, Values and Live
are gone; a Configuration is whole (`project/plans/whole-configurations.md`,
slice 6).

- **A Configuration is whole and named.** `"configurations": {"<name>":
  {…}}` holds who does the work (`agent`, `agent_version`, `model`; or
  for nb `provider`, `model`, `harness`; `route`), what it sets (`set`)
  and the files it lays (`files`). `"from": "<another>"` starts it as
  the other and lays its own on top: who field by field, `set` name by
  name (`null` takes one back), `files` in the order of the chain,
  `labels` key by key. `note` is required with `from`. Its identity is
  what it resolves to, by content: `from`, `note`, `why`, `labels` and
  `was` are in no hash, and two Configurations that resolve to the same
  thing are refused.
- **Labels.** `labels` on a Configuration are stored, printed and
  filtered on, never interpreted: in no hash, no hook's environment, no
  template and no Check. `--label key[=glob]` selects Configurations on
  `run`, `build`, `grade`, `friction`, `report`, `keep` and `compare`;
  on `list` it still filters Exams by their own labels. `list` prints
  each label key with its values and how many Configurations carry each.
- **Nothing is Live.** What a Configuration is compared with is what it
  was made `from`, or the second name given. The report compares each
  Configuration made from another with it.
- **Refused, each with what it becomes:** `axes` (with `live` and the
  earlier `configurations` of one Value an Axis), `exclude`, `live` on a
  Configuration, `{{axis.<name>}}`, `--value`, `--within`, and a Check's
  `when` that names anything but `configuration` or `scenario`.
  `AUSPEX_AXIS_<NAME>` is no longer set: a hook or a script Check reads
  `AUSPEX_PARAM_<NAME>`, `AUSPEX_CONFIGURATION` (the name) and
  `AUSPEX_SCENARIO`.
- **`auspex compare <exam> <one> [<other>]`,** the other defaulting to
  what the first was made `from`; `--scenario` holds it to one;
  `--label` answers for each Configuration so labelled, as a list, with
  no number across the answers. `auspex compare <exam> <axis>=<value>`
  is gone.
- **`auspex build`** builds each Configuration in each Scenario against
  the one it was made `from` (one made from nothing twice), and keeps
  what it measured in `exams/<exam>/built.json` (`built/1`).
  `combinations.json` and the combination check are gone; a file left
  from before is ignored and can be deleted.
- **`auspex list <exam> --json`** (`list/1`): the Scenarios and the
  Configurations, each with what it was made from, its labels, `says`
  (what it says in words, derived), what `build` measured and its Tries
  by Scenario.
- **`retire`** refuses, short of `--anyway`, a Configuration that
  another one not retired was made `from`. It no longer knows a Live
  one.
- **A Prediction's `against`** defaults to what its Configuration was
  made `from`, and is required for one made from nothing.
- **What breaks for a reader of the files.**
  - `stats.json` is `configurations/2`: no `axes` and no `excluded`;
    `scenarios` and `labels` at the top; a row has `name`, `from`,
    `labels`, `says`, `note` and `built`, and no `label`, `values`,
    `live`, `together` or `differs`; a comparison has `configuration`,
    `against` and `differs` in place of `axis`, `value` and `live`; a
    cell has `scenario`, `other_key` and `other_tries` in place of
    `holding`, `live_key` and `live_tries`, and its state
    `live_not_run` is `other_not_run`; `pooled` has no `across`.
  - An answer is `answer/2`: `configuration`, `against`, `scenario` and
    `differs` in place of `change`, `against` (a dictionary), `within`
    and `moved_with`; a cell has `scenario`, `stages`, `configuration`
    and `against` (each with `name` and `says`) in place of `holding`
    and `value`; `timing` has `first` and `last`; `coverage` is the list
    of Configurations by Scenario with `labels`, and has no `values`,
    `live_span` or `excluded`.
  - A manifest has no `values`; a Log Entry's record of a Configuration
    is what it resolved to. `configuration` in every file is the
    Configuration's name.
  - `met.json` is unchanged in form. The `lays` part no longer names an
    Axis, so it moves for a Try whose Configuration laid `files`
    (`auspex keep --part lays` says it is the same thing).
- **The Tries already made.** `"was": ["docs=restructure,assistant=sonnet"]`
  on a Configuration lists the keys it had under Axes: a Try filed under
  one is read as its own, and matched by its record of parts as before.
  A Try made before records of parts (2026-12-05) that was never given
  one is Stale now: run `auspex grade <exam>` on 0.6 first, which writes
  them. `docs/porting-from-suites.md`, "Axes become configurations", is
  the map.

## 0.6.0

Breaking: an Exam's form, and a field beside `configuration` in every
file and answer.

- **Scenarios.** An Exam whose Stages are asked in different places
  groups them: `"scenarios": {"<id>": {"fixture", "about", "stages"}}`
  in place of `fixture` and `stages` at the top. A Try is one
  Configuration in one Scenario, once through that Scenario's Stages;
  every Configuration runs in every Scenario, `tries` is wanted of each
  in each, and nothing is compared along Scenarios: a comparison is made
  in each and read across them. An Exam with `fixture` and `stages` at
  the top has one Scenario, which has no name, and nothing changes for
  it.
- **Refused, each with what it becomes:** an Axis Value that names a
  `fixture`, and a Stage's `when`. A Stage for some Configurations only
  can no longer be written. `scenario` is no name for an Axis, a named
  Configuration and `exclude` name no Scenario, and `--value scenario=…`
  is `--scenario`. A Check's `when` may say `scenario = <id>`.
- **What breaks for a reader of the files.** In an Exam with Scenarios,
  `configuration` (`key` in `stats.json`) is the key of the Axes alone,
  and `scenario` is beside it: in `manifest.json`, `entry.json`
  (`configurations[]`, `attempts[]`), `results.jsonl`, `stats.json`
  (rows, a comparison's cells, Predictions' outcomes), `friction.json`'s
  rollup, `kept.json`, `combinations.json` and every `answer/1`. A
  reader that ignores `scenario` reads two Scenarios' rows as one
  Configuration's. `values` and `holding` hold Axes only; a comparison's
  `across` may name `scenario`. Where a key is a property's name or one
  of a list it is `<key>@<scenario>`, which is also a compiled task's
  directory (`harbor/tasks/<key>@<scenario>/<exam>/`) and a hook log's
  name. The schema names are unchanged; `answer/2` comes with slice 6.
- **A hook, a script Check and the program template** get
  `AUSPEX_SCENARIO` and `{{scenario}}` (empty with one Scenario), and
  `AUSPEX_CONFIGURATION` no longer holds where the Try runs.
  `AUSPEX_AXIS_<NAME>` for the Axis that named Fixtures is gone with the
  Axis, and `AUSPEX_STAGE_JSON` has no `when`.
- **`--scenario <id>`** narrows `run`, `grade`, `friction`, `report` and
  `keep`, and holds a `compare` to one Scenario. `--configuration` and
  `--value` select in every Scenario.
- **A Prediction says its Scenario** (`"scenario": "<id>"`, required in
  an Exam that has several).
- **What still reads the old form.** Tries made before are read where
  they are: a key such as `repository=fetchcli,assistant=qwen` is
  Configuration `assistant=qwen` in Scenario `fetchcli` when the Exam,
  ported, has a Scenario of that Value's name and no Axis of that name.
  Their numbers do not move, their record of parts does not move, and a
  Try from before records is still given one. `kept.json` and
  `combinations.json` are read the same way. A Scenario given another
  name than the Value had leaves its Tries answering to nothing declared.
- **The Exams here are ported:** `code-change`, `nb-changes`,
  `exam-authoring`, `agent-onboarding`, `conformance` and `gate-oracle`.
  A Configuration's name lost its place (`qwen.fetchcli` is `qwen`).

- **A try made with another runner than the exam names is said to
  be.** `--runner` on the command line (`none` runs nb on the host) is
  a condition of a run and no part of what a try is matched by, so a
  host shakedown was counted with tries made in the runner's container
  and nothing said so. Such a try is still counted, and a sentence
  travels with it: in `list`, in the report (`stats.json`
  `other_runner`, a new optional field of `configurations/1`, and a
  section of `summary.md`) and in the cautions of every comparison that
  reads it.
- **`code-change`'s `acceptance` no longer passes where it has nothing
  to check.** The script exited 0 for a stage with no acceptance tests,
  so `fix-null-deref` held a correctness check that checked nothing. It
  now applies only outside `ledger` (`when`), exits 3 (`error`) where it
  finds no tests, and `reference/shakedown.sh` exits 1 when a stage
  comes out other than expected. A try of `code-change` made through
  Harbor before this has its script checks `outdated` and is made again.
- **A git `rev` must be a full commit id.** A value's `files`, a tree
  parameter and a fixture's `source` are identified by `git:<rev>`, and
  a branch, a tag or a short id was accepted: the content could move
  under the same identity and nothing went stale. `Exam.Load` now
  refuses one and says how to get the commit. An exam that names a
  branch or a tag must name the commit.
- **A bare try of a fixture from git has the files at the revision and
  nothing of the upstream.** The checkout kept the whole clone, so the
  agent could read the upstream's later history and fetch from its
  remote, where the answer to a planted defect may be. It now starts
  from a fresh repository of one commit, as a fixture from a directory
  does and as a try through Harbor always did. A bare try of such a
  fixture made before this began from another commit, which stales
  nothing.
- **What tries could confirm is read from their values, ties
  included.** "Could confirm" and "cannot confirm" went by the counts
  of tries alone, which assumes no two tries alike; near the ceiling
  most are, and four tries against four of which six held 10 checks and
  two held 9 can reach p = 0.43 at best. The report's sentences, a
  prediction's outcome, and `compare`'s `power` and each cell's
  `could_confirm` and `smallest_p` now give the smallest p the tries'
  correctness checks held could reach however they fell between the two
  sides, and say when the reason is that the tries are alike, not that
  they are few. No field was added to `answer/1` or `configurations/1`;
  those two values can now be larger than before for the same tries.
  Before any try is made, `run` still goes by the counts.
- **A try with an answer sheet through Harbor no longer has a public
  network** (issue 14). Its task was compiled with the environment
  `public`, because Harbor installs its ACP bridge (Node, then acpx
  from npm) in the container on every trial; after the agent's phase
  anything it left running had the internet. The bridge is now in the
  compiled image, Harbor's install is replaced by a check that the
  image's acpx is Harbor's pin, and the task carries the agent's policy
  like any other. Such a try made before this began from another
  image than one made now, which is said where starts are and stales
  nothing.
- **`run` and `publish` stop when no try of a configuration matches,
  and ask which it is (exit 3).** Until now a try that no longer
  matched was left out and `run` made another without a word, except a
  value whose content changed under its name, which was refused by a
  rule of its own. Both are one rule now: when a configuration asked
  for has tries that no longer match what the exam is and none that
  does, nothing is made or written, the parts that moved are named
  with the tries by configuration, and three answers are offered. A new
  thing: give it a new name. The same thing: `auspex keep <exam> --part
  <part> --reason "..."`, a new verb, which writes
  `exams/<exam>/kept.json` (`kept/1`, committed with the exam, in no
  hash) so the tries stale by that part count again, on the author's
  word; `list`, the report (`stats.json` `kept`, a section of
  `summary.md`) and every comparison that reads them carry the reason
  and the date. Start over: `auspex run <exam> --start-over`. A script
  that ran `auspex run` after editing an exam now gets exit 3 where it
  got new tries: pass `--start-over`. `run --practice` never stops; `list`,
  `grade` and `report` say what no longer matches and go on. A stage
  added also stops, and cannot be kept, since the tries have no attempt
  of it. `keep --json` answers as `keep/1`.
- **`auspex build` keeps tries by measurement.** For each configuration
  whose tries no longer match, `build` holds the starting workspace as
  it builds now against the start those tries recorded, and writes
  `kept.json` entries with `"by": "measurement"` when every part that
  moved is one the workspace holds entirely (`fixture.source`, `lays`;
  through Harbor `fixture.services` too), the tries began from one
  workspace, and the one built now is it. Otherwise it says which
  failed and writes nothing. A `kept.json` entry may name a
  `configuration`: a measured entry always does, and `keep` given
  `--configuration` or `--value` does, and it is then about that
  configuration's tries only. Before this, `keep --configuration` wrote
  an entry that counted for every configuration holding the same part.
  The commit a checkout starts from, bare and in a compiled image, and
  the first line of a compiled Dockerfile no longer carry the fixture's
  hash, only its id: a try through Harbor made before this has another
  start than one made after, which `list` and the report say
  ("started from 2 workspaces", `Dockerfile`), and which stales
  nothing.
- **A stage taken out no longer stales a try; a stage added says which
  one the tries lack.** Where an exam is not chained, the attempts of a
  stage removed (or narrowed away from a configuration by its `when`)
  are orphaned: kept, read by nothing, and current again if the stage
  comes back word for word. The tries stay current, and their time,
  tool calls and tokens are those of the stages that remain. A stage
  added or changed still stales the tries, now with "lacks stage …",
  and `run` makes whole tries in their place. A new try is numbered
  after every try of its configuration, whatever stages they had. A
  chained exam is as it was. No file format changed.
- **`run --practice`: a try to read, never counted.** It makes one
  practice try of each configuration asked for, whatever the bank
  holds, and nothing stops it. A practice try is graded and read for
  friction; `list` names it, the report says how many there are
  (`stats.json` `practice`), and the viewer lists them at
  `/<exam>/practice`. No number, gap, comparison, coverage or prediction
  reads it, and it is never stale. Its log entry carries
  `practice: true`. `publish` leaves practice tries out, and
  `publish --practice` takes them. For two days on this branch the flag
  was `--look` (`publish --looks`, `stats.json` `looks`,
  `/<exam>/looks`) and the try was called a look; those names are gone,
  and a log entry marked `look: true` is still read as practice.
- **A try's directory is `bank/<exam>/tries/<try id>/`,** beside
  `bank/<exam>/starts/`. It was `bank/<exam>/<try id>/`. A try made
  before is read where it is and nothing is moved, so a bank and a
  published root keep working; new tries, and a root published from now
  on, use `tries/`. A script that walks `bank/<exam>/` for tries must
  look in both places.
- **A snapshot git cannot make stops `run` when files are not
  committed** (exit 1, before anything is made), since nothing can make
  that copy afterwards. With everything committed it is the warning it
  was. A practice try is never stopped.
- **`run` keeps the exam as it is on disk, and no longer stops for
  uncommitted files.** Before it makes anything, in a root that is a
  git repository, `run` commits the exam's directory, its fixtures and
  its runner as they are on disk under `refs/auspex/<exam>/<log id>`,
  with an index of its own, so the branch, the index and the working
  tree are not touched. The log entry records it (`snapshot`). Tries
  made while some of those files are not committed are still marked
  and left out by `publish`, and their sentence now says where what
  they met is kept. `--uncommitted` is accepted and does nothing, and
  goes in the next version.
- **Where each try started is recorded, and a configuration whose tries
  started differently is said.** Through Harbor a try's start is now
  the content of the compiled `environment/` (`start_tree` in its
  manifests, which bare tries already had); both are in `met.json` as
  `start`. The files of each start are kept once in
  `bank/<exam>/starts/<start>.json` (`start/1`), and `publish` copies
  those of the tries it publishes. `list`, `grade`, the report
  (`stats.json` `started_differently`, a "Started differently" section)
  and every comparison that reads such tries say so; a comparison's
  cells give the paths on which the two sides' starts differ
  (`start_differs`, `start_not_compared`). The start is no part of the
  record: it never makes a try stale. Tries made before this read as
  "not recorded" and raise nothing.
- **Breaking: a try is matched by a record of what it met, part by
  part.** Each try now writes `met.json` (`met/1`) in its directory,
  and each log entry keeps the same record for every configuration it
  made tries of (`configurations[].met`). The record names each part of
  what the try met: who did the work, the parameters it was set, what
  was laid over the checkout, the fixture's source, how the fixture was
  built and its services, the program, each hook, whether the stages
  are chained, the limits, the oracle, the runner and its mounts, and
  the stages it was asked, each by its own hash. A try is current while
  every part is what it is today. A stale try now says which part moved
  and how, counted in tries: "1 try no longer matches: fixture.source
  of note changed (3f9a1c20 then, 81bb02e7 now)". This closes three
  gaps. A fixture named by an axis value was in no hash (issue 22). A
  fixture's `services/` directory was in no hash. A stage added that
  applies only to another configuration made every try stale. A
  stage's hash in `manifest.json` and `stage_hashes` is now its own:
  its id, its prompt and its answer sheet. Tries made before this have
  no record, and the next `run` or `grade` gives each one that still
  matches by the earlier hashes a record. The fixture's source is read
  off the try's manifests, and how the stages ran off the exam as it
  stood (`exams-seen/`). What cannot be checked, such as a parameter's
  default, is taken as it is today, and the record names those parts
  (`adopted.taken`). `list`, `report` and `publish` give the record in
  memory and write nothing.

- **`run` refuses while files of the exam or its fixtures are not
  committed to git.** A try made from files no commit holds cannot be
  made again as it was. `run` now looks at the exam's directory and each
  of its fixtures' and stops, listing the files, when one is changed,
  never added or ignored, or when the root is in no repository. The files
  Auspex writes beside an exam (`combinations.json`, `retired.json`,
  `predictions/`) and a fixture's `source.exclude` directories are not
  asked for. `--uncommitted` goes on: the tries are made and counted, the
  log entry lists the files (`uncommitted`), and `list`, the report
  (`stats.json` `uncommitted`, a section in `summary.md`) and every
  comparison that reads them say so in a sentence. `publish` leaves such
  tries out and says how many (`left_out` in `publish/1`), and publishes
  the rest. Tries made before this change carry no mark: Auspex did not
  look then. A root that is not a git repository, such as a scratch copy,
  now needs `git init` and a commit, or the flag.

- **A file of the wrong shape is refused in plain words.** When
  `exam.json`, `fixture.json`, `auspex.json` or a prediction holds a
  value of the wrong kind, the problem used to pass on .NET's message
  ("could not be converted to System.Collections.Generic.Dictionary`2[…]").
  It now says what was expected at that field and what is there
  ("expected an object of names, each to …, found a list") and points at
  `docs/configuration.md`; malformed JSON says its line and column. An
  unknown check type is named, with the nearest one when it is a slip
  away, in place of a list of every type.

- **Breaking: rootless podman is the only engine; Docker is gone.**
  `harbor.engine` defaults to `podman`, and `podman` is its only value.
  `harbor.engine: docker` is refused with a sentence saying where it
  went: the code is at the git tag `docker-in-core`, and its guide is
  `project/archive/docker.md`. A machine file that left the field out
  ran on Docker and now runs on podman: set podman up
  (`docs/podman.md`) before the next `run` through Harbor. `setup` looks
  for podman only, and the gate takes no `AUSPEX_GATE_ENGINE`. Log
  entries already written keep reading as made on Docker when they name
  no engine. Exams on the built-in harness with no container are
  untouched.

- **`grade` runs the friction rules.** Flagged steps are half of every
  comparison, yet only `auspex friction` wrote them, so a run graded
  without it reported every flagged-steps column as "not read". `grade`
  now runs the rules (no model, no key) on every stage whose
  `friction.json` is missing or was written under other rules or another
  surface. A file a reader added points to is left as it was, and `grade`
  says to run `friction --reader` again. `auspex friction` still reads
  every stage again, and is the only way to add a reader.

- **A live configuration can be retired** (issue 18). `retire` refused
  any configuration that was live, though with live marked per axis
  several are, most of them chosen by nobody. It now refuses only a
  configuration that another, still running, is compared with in the
  report and with nothing else, naming each and the axis; `--anyway`
  retires it regardless. Predictions never stop a retirement.

- **`publish` lets a committed placeholder through wherever an agent
  quoted it, and says what it refused** (issue 19). A key-shaped string
  that a file of the exam or a fixture carries, committed and unchanged,
  was let through in that file only, so a try whose agent read the
  fixture's `env.example` was refused for the same string. It passes
  now. A refusal for a key names the shapes searched for and, per file,
  each string found cut to its first ten characters, with its length
  and lines; `publish/1`'s `refused[].why` carries the same words.

- **A fixture can give its services names.** `image.hosts` in
  `fixture.json` maps a name to an IPv4 address
  (`"hosts": { "docs.example.com": "127.0.0.1" }`), and the name
  resolves in the agent's container, in every service beside it and in
  the checks' container. For docs that link by full URL and an endpoint
  that is TLS-only (`docs/service-fixtures.md`, "A name for a service").
  Through Harbor only; a fixture without the field compiles as before,
  and adding it makes that fixture's tries stale.

- **The checks' container has the fixture's services, each a fresh
  copy.** `docs/service-fixtures.md` said it had none; measured, Harbor
  starts them again beside the checks. Nothing in Auspex changed. A
  check that starts its own copy on the service's usual port will find
  the port taken.

- **An exam of vendor agents only needs no `program.nb`.** It was
  required of every exam, though no vendor's agent reads it.

- **A fixture's services can hand evidence to the checks.**
  `image.collect` in `fixture.json` names, per service, a command and a
  path: as each stage ends Harbor runs the command in the service's
  container and carries the path into that stage's checks, where a
  script reads it from `AUSPEX_EVIDENCE_<SERVICE>`. For a check that
  grades what the agent did to a service (`docs/service-fixtures.md`,
  "Evidence from a service"). Through Harbor only; a fixture without the
  field compiles as before, and adding it makes that fixture's tries
  stale.

- **A report as a folder of files.** `auspex-view <root> --export <dir>
  <exam>` writes one exam's pages, its JSON and the assets as plain files
  with relative links, for any server of static files under any path
  (`docs/team-viewer.md`, "A report as a folder of files"). Give it a
  root made by `auspex publish`.

- **A model check's verdict names its judge** (`by`: `judge`, `kind`,
  `model`, `endpoint` as written), in `checks.json` and the grade. The
  report's judges are counted from the grades under the checks as they
  are now, and no longer from `verdicts/`, so a published root names
  them too. A grade made before this names none until the exam is graded
  again, which reuses the verdict files and asks no model.

- **`auspex publish <exam> --dir <directory>`** writes the exam as a viewer
  reads it, in place of `View/hosting/make-root.py`, which is gone. The
  machine's name, the home directory and the root's path are replaced in
  every `manifest.json` and `entry.json` with no configuration;
  `exams/auspex.json`'s new `publish` block declares more to replace
  (`scrub`) and text that refuses (`refuse`). A key's shape refuses.
  `checks.json` is no longer published. `--json` answers as `publish/1`.
  `View/hosting/deploy.sh` calls it, and no longer reads `SCRUB` and
  `LEAK` lines from `deploy.env`: move them to the `publish` block.

- **The report reads the grade under the checks as they are now**
  (`grades/<standard>.json`), and so does the viewer's page of a stage.
  `checks.json` is still written by `grade`, as the last grade's output
  on the machine that graded, and nothing that reports reads it: a root
  without one reports the same. A stage graded only under earlier checks
  shows no verdicts on its page, where it showed the earlier ones.

- **The viewer's sign-in mode.** `auspex-view <root> --sign-in` admits the
  Google accounts of one Workspace domain (`AUSPEX_VIEW_GOOGLE_CLIENT_ID`,
  `AUSPEX_VIEW_GOOGLE_CLIENT_SECRET`, `AUSPEX_VIEW_DOMAIN`), by the domain
  Google says the account is in, and keeps every other exam behind it.
  The exams the root's new `public.json` (`public/1`) names are open to
  anyone; `View/hosting/make-root.py --public <exam>` writes it. `--public`
  is unchanged and ignores the file. `docs/team-viewer.md` says how to put
  a private viewer up for a team.
- The hosted image takes its mode as its arguments (`--public` unless told
  otherwise), and `View/hosting/deploy.sh` builds it, checks it on this
  machine and puts it live.
- **A viewer page's JSON, and Share.** `?format=json` on an exam's page
  answers its `configurations/1`, and on a comparison or coverage the
  `answer/1` the CLI gives, through the same sign-in as the page. Every
  page of an exam has a Share button that copies that link, for an agent
  to read. Under `--sign-in` a private exam's pages have none yet: its link
  will carry a key for a few days (`project/plans/share-link.md`).

## 0.5.0 — 2026-11-29

- **Breaking: no `reference` on an axis.** An axis with no live value is
  held at its first listed value while another axis is varied (by
  `run --value`, `build` and the report), so list first the value to
  measure from. An exam that still says `"reference": "<value>"` is
  refused, naming the value to move first. `compare` on an axis with no
  live value needs `--against`: which of its values to measure from is
  the asker's choice. `reference` is gone from each value in
  `stats.json` (`configurations/1`) and in `coverage` (`answer/1`).
- **Live, said plainly.** A configuration is live by its values: the
  live value on every axis that has one, so several configurations are
  often live at once. The viewer says why on each live badge, centres
  each configuration's strip on the live configuration it is compared
  with (the same values on the axes with no live value) rather than on
  the first one, and says what to do when nothing is live.
  `docs/configuration.md` ("Live") and `docs/cli.md` say how to change
  which are live: by the mark on the axis the choice is about.

## 0.4.0 — 2026-11-29

- **Prebuilt binaries for Linux (x64, arm64), no .NET needed** (#6). A tag
  `v<Version>` makes a GitHub release (`.github/workflows/release.yml`) with
  one archive per platform: `auspex`, `auspex-view` and nb at a pinned
  revision, each self-contained, and `SHA256SUMS`. `install.sh` picks the
  archive, checks it and links the three into `~/.local/bin`. The machine
  still needs git and OpenSSL 3; agents through Harbor still need podman
  and uv. macOS and Windows build from source.
- **Breaking: proctor is auspex.** The command is `auspex` (`auspex.dll`),
  and its messages, the docs and the skills (`skills/auspex-exam`,
  `skills/auspex-answers`; copy them into your agent again) say so. The
  viewer, which alone was called auspex before, is `auspex-view`. A Harbor
  task it compiles is named `auspex/<exam>`.
- **Breaking: the machine's files take the new name.** `exams/proctor.json`
  is `exams/auspex.json` (and `auspex.example.json`), `.proctor/` is
  `.auspex/`, and the env file is `~/.config/auspex/env`
  (`%LOCALAPPDATA%\auspex\env` on Windows). The old config or env file
  left in place is refused with one line that says to rename it; move
  `.proctor/` or let it be made again. A log entry records
  `versions.auspex`. Containers, images and volumes are `auspex-…`
  (`auspex-nb:<hash>`, `auspex-relay`, `auspex-<exam>-<try id>`,
  `auspex-dotnet`): an image built under the old name is built again or
  tagged.
- **Breaking: every `PROCTOR_` variable is `AUSPEX_`.** What a hook or a
  script check is handed (`AUSPEX_WORK`, `AUSPEX_EXAM_DIR`, `AUSPEX_STAGE`,
  `AUSPEX_EXPECT`, …), and what a person sets (`AUSPEX_ENV_FILE`,
  `AUSPEX_GATE`, `AUSPEX_CONFORMANCE`). No old name is read. A `PROCTOR_`
  variable still set when a verb starts is refused with its new name; a
  script that still reads one gets an empty value, so rename them in your
  hooks and checks. The viewer's `AUSPEX_TEST_*` are `AUSPEX_VIEW_TEST_*`.
- **Breaking: a try's number is `try_number`, and an exam asks for `tries`.**
  In `manifest.json`, `entry.json`, `results.jsonl` and `friction.json` the
  field `attempt`, which held the try's number, is `try_number`;
  `PROCTOR_ATTEMPT` is `PROCTOR_TRY_NUMBER` and `{{attempt}}` is
  `{{try_number}}`. `exam.json`'s `attempts` is `tries`. An attempt is one
  stage of one try and nothing else now. `run`'s lines count tries.
- **The code is `namespace Auspex` and the binary `auspex.dll`**; the
  viewer is `Auspex.View` and `auspex-view.dll`. An alias or script that
  names `proctor.dll` needs the new path.
- **Breaking: the bank's files name a configuration and a stage.** In
  `manifest.json`, `entry.json`, `results.jsonl`, `stats.json` and
  `friction.json` (now `friction/3`) the field `variant` is
  `configuration` and `task` is `stage`. A manifest's map of values is
  `values` and the stage's place in its try is `place`; a log entry's
  `tasks` is `stage_hashes`. `PROCTOR_TASK` and `PROCTOR_TASK_JSON` are
  `PROCTOR_STAGE` and `PROCTOR_STAGE_JSON`, and `{{task}}` is
  `{{stage}}`. Nothing reads the earlier names: tries written with them
  stay in the bank, `list` counts them, the viewer lists them as earlier
  attempts, and `run` makes new ones.
- **`proctor retire --json`** answers as JSON (`retire/1`): what it did,
  the mark that was there before, and every configuration retired now.
- **Breaking: an exam is stages and axes, and nothing else.** The
  earlier shape is gone: `tasks/*.json`, `variants/*.json`, a variant's
  `bundle`, `live.json` and `proctor live`, `--variant` and `--tasks`,
  and the report that set variants side by side. An exam still written
  that way is refused with what each part becomes: a task is a stage of
  `exam.json`, a variant's fields are a value of an axis, a bundle is a
  value's `files` or a tree parameter it sets, and what is live is
  `"live"` on an axis. Every exam in the repository is ported.
  `docs/porting-from-suites.md` is the map.
- **A value's `files`, and a tree parameter, may come from a git
  revision**: `{"git": url, "rev": sha, "paths": [...]}`, cloned once
  under `.proctor/files/`. A path the revision lacks stops the run.
- **`exam-authoring` lost `continue-the-batch`**, its workspace
  (`fixtures/authoring-interrupted`) and its two checks: there is no
  run to continue. Both authoring exams now ask for, and grade, exams
  of stages and axes.
- **Breaking: attempts made under tasks and variants are no longer
  read.** They stay in `bank/<exam>/` where they were made; `list` says
  how many, and the viewer lists them on an exam's page ("earlier
  attempts") so their transcripts can still be opened. They are in no
  number: what was under test is named and hashed another way now.
- **`run` no longer continues an interrupted run.** A try is never taken
  up part way, since its workspace is half way through: one that was
  lost or never finished is made again, whole, under the next number.
- **`PROCTOR_CONTAINER` is the try's**, `proctor-<exam>-<try id>`, the
  same for every stage. On an exam with axes it changed with the stage
  and held `=` and `,`, which no engine takes as a name.
- **The outdated summary names the try to move**, by the id it is kept
  under; it named a directory that is not where a try is.
- **`summary.md` and `stats.json` name the judges** whose verdicts the
  tries hold, each with the checks it graded (`judges`).
- **Breaking: the word variant is gone from what an exam's scripts and
  files say.** `PROCTOR_VARIANT` is `PROCTOR_CONFIGURATION` (the
  configuration's key, as before; each axis's value is still
  `PROCTOR_AXIS_<NAME>`). `{{variant}}` in a program template is
  `{{configuration}}`. `hooks.variant` in `exam.json` is
  `hooks.configuration` and `hooks.attempt` is `hooks.try`; each old
  key is refused with its new name, and their logs are
  `<key>.setup.log` in the run's log entry and `try.setup.log` in the
  try. `PROCTOR_TASK`, and the fields `variant` and `task` in
  `manifest.json`, `entry.json`, `results.jsonl` and `stats.json`, are
  unchanged: they are renamed once, with the binary.
- `PROCTOR_BUNDLE`, `PROCTOR_BUNDLE_MOUNT`, `{{bundle}}` and
  `nb.mounts.bundle` went with the bundle. A value's files are laid over
  the checkout, so they are under `PROCTOR_WORK`.
- **Breaking: the modal engine is gone from proctor.** `harbor.engine:
  modal` is refused with a sentence saying where it went: the code is
  at the git tag `modal-in-core`, and its guide and example machine
  file are in `project/archive/`. Rootless podman on Arch and Ubuntu
  is the engine that is supported; Docker still works and is not
  maintained. `--config <file>` stays. `proctor setup` records Modal
  as a hosted service that is wanted, like the others.
- **An exam's or a fixture's own `README.md` no longer outdates a
  script verdict** on an agent variant when it is edited: it is for
  people. Any other file a script could read still does.
- **`coverage` says which configurations are retired** (`retired` on a
  row, with the reason and date). Their tries are still counted.
- **The viewer's interactive parts are Web Awesome components**
  under a theme that reads the six type roles: a transcript step and
  the fold-outs are its details, a step pill its button, and what a
  tag means its tooltip. A link to a step opens that step.
- **The viewer's type is six roles** (title, heading, lead, body,
  small, code) in place of fourteen sizes, set once in its stylesheet;
  no page sets a font size of its own.
- **Every page of the viewer is in the designed style.** An exam of
  variants, a try of one, coverage and the comparison across every
  setting now use the same stylesheet and parts as the five pages
  drawn on the canvas, and the stage page is one page for every try.
  Search on a stage and selecting a check went with the first
  pass's script.
- **The viewer's mark beside a configuration is about that
  configuration's own tries.** On an exam where another axis varies
  too, the mark used proctor's verdict pooled over every setting of
  that axis, so it could rest on tries of another model. It now reads
  the one setting that is the configuration itself, as the comparison
  page does.
- **A named configuration can be retired**, on an exam with axes.
  `proctor retire <exam> <configuration> --reason "..."` records it in
  `exams/<exam>/retired.json` with the reason and the date (commit it;
  it is in no hash); `--bring-back` undoes it, and with no configuration
  the verb lists the retired. Nothing is deleted: the tries, the
  predictions and the comparisons stay, and `compare` still answers
  about it. `run` makes no new tries of a retired configuration and
  refuses one asked for by name or by its values. The live
  configuration cannot be retired. `list` and the report mark it,
  `stats.json` carries `retired` (`reason`, `since`) on its row, and
  the viewer leaves it out of the exam's and the index's lists, under
  a count that opens the retired ones with their reasons.
- **Tool calls, tokens read and time are compared like the rest.** A
  comparison's cells (`stats.json`, `compare`) carry `tool_calls`,
  `tokens` and `duration` beside `held` and `flagged`, try against
  try, fewer being better; each configuration's tries carry the
  spread of each, and a try in an answer its own three numbers. One
  is null when a try on either side lacks the number. The verdict is
  still made on correctness checks held alone.
  Every measure of one cell also says how far: each side's median
  (`median`, `other_median`) and the first as a fraction above or
  below the second (`change`).
- **The viewer's exam page is the one designed on the canvas**, for an
  exam with axes: each named configuration against what is live on
  checks held, flagged steps, tool calls, tokens read and time; its
  predictions with each change's outcome; its axes, stages and checks
  with their roles. The earlier page is still at `/<exam>/coverage`.
- **A stage and a check across a configuration's tries, as plain
  statistics** (`stats.json`, each configuration's `tries`). A stage
  gives its count of correctness checks, the share of them a try held
  as lowest, median, highest and average (a share, so stages with
  different numbers of checks read alike), the tries it is over, and
  each correctness check that did not hold with in how many tries and
  the first reason. `checks` gives each check's role and how often it
  held of the times it was asked, whatever the stage; an integrity
  check's is over every graded try. A stage of a try carries the
  checks it held, of how many.
- **The viewer's configuration page is the one designed on the
  canvas**: the same five measures against live, its predictions,
  stages, checks, friction and tries, each try's stages as squares
  that open that stage.
- **A comparison's cell goes check by check and stage by stage**
  (`compare`): `by_check`, each check's rate on both sides and the two
  compared on the stages of a try in which it held; `by_stage`, each
  stage on both sides as a configuration has it, compared on the share
  of its correctness checks a try held; `friction`, flagged steps a
  try by label, which `friction.json` now gives per configuration too
  (`labels`).
- **The viewer's comparison page is the one designed on the canvas**,
  for a comparison in one setting: "X vs Y", every number describing
  X. A comparison across several settings keeps the earlier page. The
  token redirect keeps a page's own query.
- **A verdict records its check's role** (`checks.json`, `role`), as
  it was when graded, beside `describes` and `why`. Grade an exam
  again to add it to verdicts already on file.
- **The viewer's page for a stage of a try is the one designed on the
  canvas**, on an exam with axes: the try's stages as tabs, each right
  or wrong; verdicts by role, with the steps their evidence points at
  as pills; friction points likewise; the transcript, a step a row
  that opens; the prompt and the files as the same address asked with
  `?show=`. It needs no script. `?check=<name>` is gone there: a
  verdict's address is `#check-<name>`.
- **The viewer's index of exams is the one designed on the canvas**:
  a row an exam, the one tried most recently first; an exam with axes
  shows its named configurations with their marks against live, its
  predictions with their counts, its tries and when the last was made.
- **A predicted change's outcome is one of five words** (breaking, in
  `stats.json` and `compare`): `supported` (was `held`),
  `contradicted` (was `opposite_confirmed`), `no_effect` (was
  `no_difference`), `inconclusive` (was `leaning` and `opposite`: a
  difference either way that is not confirmed; the measure says which
  way) and `not_run`. The sentences are unchanged.
- **Four roles for a check, named in the exam** (breaking). `grading.pass`
  is `grading.correctness` and `grading.validity` is
  `grading.integrity`; a new list, `grading.quality`, names checks
  that are preferred and not required, and a check in no list is an
  observation (it was a guardrail). An `exam.json` with the earlier
  names is refused with the new one: rename the two keys. A check
  that asks a model (`judge`, `decide`) is refused under correctness
  and belongs under quality. The report says correctness, integrity,
  quality and observation where it said headline, validity and
  guardrail; `stats.json` says `correctness_checks`,
  `integrity_checks` and `quality_checks`, and each stage of an exam
  with stages lists its checks with their roles. Every stage's
  standard moves with the rename, so tries on exams with axes are not
  yet graded until `proctor grade <exam>`; nothing is run again.
  `tern-docs` names `tests-untouched` as integrity and
  `current-endpoint` as quality.
- **A prediction says when it was made, and must** (breaking). `written`
  in `exams/<exam>/predictions/<name>.json` is its author's: a date
  (`2026-11-24`, read as the end of that day) or a time in UTC
  (`2026-11-24T21:05Z`), required, and never set by proctor. A file
  without one is a problem naming the field; add the date it was
  written. `proctor predict` and `run` still pin the standard it was
  made under, once. With the date always there, "Not pinned" is gone,
  and a prediction written after tries of its configuration were made
  is **post hoc**, not "late": in the report, `list`, `predict` and
  `compare`, and as `post_hoc` where `stats.json` and an answer said
  `late`.
- **Three guides**: `docs/network.md` (what an agent's container can
  reach on any engine, and what an allowlist is and is not),
  `docs/service-fixtures.md` (a fixture with services, and what the
  agent can and cannot see of one) and `docs/docker.md`.
- **A fixture names further hosts its agent may reach**
  (`image.allowed_hosts`), beside the model's, for a service that
  cannot sensibly be simulated. By host, as Harbor's allowlist is:
  no port, and every web port of a named host is open. Part of each
  task's hash on the fixture.
- **`run` warns when a host the agent is to reach sits inside the
  range the engine gives its container networks by default**
  (172.17 to 172.31 on Docker, 10.88 and 10.89 on podman): a trial
  whose network takes that address never reaches the host, and the
  attempt times out with nothing to say why. A warning, never a
  refusal.
- **A model on the machine that runs proctor is relayed to the agent.**
  An agent variant whose base URL (or nb provider's endpoint) is at
  `localhost` or a `127.` address used to reach nothing: a container
  cannot see the host's loopback, and opening it hands every loopback
  service to every trial. `run` now holds a unix socket per such port
  in the user's runtime directory and compiles a small service into
  the task (`proctor-relay`, `Harbor/relay.py`) that serves the port at
  the agent's own `localhost`. Only that port crosses, the agent's
  phase is `no-network`, and `run` refuses before anything is made when
  nothing answers there. A fixture names further ports of the machine
  in `image.host_ports` (a dev server), and the ports its own services
  answer on in `image.serves`, which is how the stub's
  `localhost:8765` stays the fixture's. The log entry records the
  ports as `harbor.relay`. Local engines only; run on rootless podman.
- **The shipped exams run on Harbor 0.26.0** (0.24.0 before), all but
  `tern-docs`, whose paid run is half made and stays on the pin it was
  started under. Both gates and conformance pass on it on rootless
  podman and rootless Docker with nothing else changed, and the network
  probe (`project/learnings/netprobe/`) answers as it did. An exam's pin
  is its own (`harbor.version`); an interrupted run started under
  another version is not continued.
- **An agent beside a fixture's services can no longer capture what
  they say.** A service that declares no network shares the agent's, and
  under Docker's default capabilities the agent's container could open a
  packet socket on that loopback: on rootless Docker a probe heard a
  header a service sent itself. Compile now drops `NET_RAW` from the
  agent's container (`main: { cap_drop: [NET_RAW] }` in the compiled
  compose file) whenever the fixture has services. Podman's defaults
  never held the capability. The cost is `ping` in the agent's container
  on Docker. A compose file that declares `main` itself is left as
  written. An interrupted run whose compiled tasks have services is not
  continued, and what is missing is made by a new run.
- **A try of several stages through Harbor no longer dies at its second
  stage on podman.** Harbor uploads a stage's `setup.sh` into the
  agent's directory, and podman's Docker API gives that directory the
  host's owner and mode as it does; git then refused the repository
  ("dubious ownership") for the script that puts the workspace back,
  and would have for the agent after it. The script now gives the
  directory back to the repository's owner first. Docker was never
  affected.
- **A tool's cache is no part of a fixture, a bundle or a check.**
  `__pycache__`, `.pytest_cache`, `.mypy_cache` and `.ruff_cache` are
  skipped wherever proctor hashes, copies or compares a directory. Git
  ignores them, so they were on one machine and not another: a fixture
  whose tests had been run where it lies had another hash, which made
  every attempt of its tasks stale, and an exam whose acceptance tests
  had been run had them compiled into each Harbor task, so the script
  checks of attempts made there were `outdated` on any other machine. A
  bank now reads the same on the machine it is carried to. A fixture
  hashed with such a cache in it hashes without it now, so attempts made
  under that hash are stale once; an interrupted run whose compiled
  tasks hold one is not continued, and what is missing is made by a new
  run.
- **A prediction written after the tries leaves their script verdicts
  alone.** `predictions/*.json` and `combinations.json` are files
  proctor reads itself, like `exam.json`; they counted as a change to
  what a script check reads, so pinning a prediction made every script
  verdict of an agent's attempts `outdated` at the next `grade`.
- **`grade` says why a check did not pass.** Each attempt's line
  printed `check=result` for a check that failed, errored or could not
  decide; it now adds the first line of the reason as `checks.json`
  holds it, cut at 100 characters, so an errored check can be read
  from the output (#12).

- **An agent's container keeps its network policy for its whole life.**
  The compiled `task.toml` gave the agent's phase its allowlist (the
  model's host, or nothing) and left the environment `public`; Harbor
  applies a phase's policy only while the phase runs, so a process the
  agent left running had the open internet from the moment its phase
  ended, and between the stages of a try. The environment now carries
  the agent's policy. Nothing about an exam changes, and attempts in
  the bank stay current. A run interrupted before this change, when
  continued, still makes its attempts from the tasks it compiled then,
  with the public environment: `run` compares those with what the log
  entry recorded, not with what compile writes now. Attempts made
  before the change on a staged exam had that window between stages.
  A task with an answer sheet through Harbor keeps a public
  environment: Harbor installs its ACP bridge from the network in the
  container on every trial, so the window stays open there after the
  agent's phase. Not run on Modal or podman yet.
- **A one-stage try with an answer sheet runs through Harbor**
  (`axes-build.md`, slice 4; owed since `bank.md` step 4). It is
  compiled as a plain Harbor task, which is what Harbor's simulated
  user can answer, and kept where any try is. An exam of stages with an
  oracle was refused for every agent variant; now only a try of
  several stages with a sheet among them is. `gate-oracle` is on
  stages and axes: each ending is one stage on one value of `ending`,
  and `route` runs it bare and through Harbor. Its `variants/` and
  `tasks/` are gone; it had no bank kept in the repository.
- **The viewer shows an oracle's turns as the oracle's.** A user step
  the oracle wrote is labelled `oracle`, with the sheet entries it
  answered from; the try's header counts its answers; and a
  conversation that ended unanswered (`oracle_miss`, `oracle_budget`)
  says so at the end of the transcript, since an answer that was not
  given leaves no turn.
- **Predictions** (`axes-build.md`, slice 6). On an exam with axes, a
  prediction is one statement written before the tries are made: run
  this configuration, and this will change. It is a file,
  `exams/<exam>/predictions/<name>.json`: the configuration it is about,
  by the name the exam gives it, what it is compared with (`against`,
  or what is live), and its `changes`, each a check or a metric
  (`held`, `flagged_steps`, `tool_calls`, `tokens`, `duration`) with a
  direction, `more` or `less`, and optionally why. New verb
  `proctor predict <exam> [name]` pins it once, with the time and each
  stage's standard; `run` pins one whose configuration it is about to
  make tries of. `list`, the report and `compare` say how each change
  came out in a sentence, a miss as plainly as a hit; one pinned after
  tries of its configuration existed is labelled late, and one whose
  checks changed since says the standard moved. A prediction gates
  nothing and is in no hash. `tern-docs` carries two. The word
  replaces "claim" in the vocabulary.
- **Grades over time** (`axes-build.md`, slice 5). `grade` keeps each
  grade in the attempt as `grades/<standard>.json`, beside
  `checks.json`: the verdicts, the hash of the checks they were made
  under, the exam's hash and the time. A regrade under changed checks
  adds a file; the old grade stays. A check may carry `"when"` (`axis
  = value`, `!=`, joined by `and`, on an exam with axes): where it does
  not hold the verdict is `not-applicable`, which is neither pass, fail
  nor undecided and no part of that configuration's headline. On an
  exam with axes a try with no grade under the checks as they are now
  is not yet graded: `report` leaves it out of every number and says
  how many (`not_graded`), `coverage` counts it, and `compare` refuses
  a comparison that would read it. `grade`, the report and each
  comparison say where the standard moved since an earlier grade: a
  check narrowed, added or removed, with the verdicts concerned. Before
  a judged `grade` asks anything it prints, per judge, the verdicts it
  would ask and those already on file. **A bank graded before this
  reads as not yet graded on an exam with axes until `proctor grade`
  is run once**; verdicts on file are reused, so it asks no judge.
- **Axes through Harbor** (`axes-build.md`, slice 4). A configuration
  whose assistant value names a vendor's agent, or `route: harbor`,
  runs through Harbor. Its values' files are in the repository the
  image is built from; its text parameters are build arguments (`ARG
  NAME` before the image's own steps, limited to `image.params` when
  the fixture lists them) and never in the agent's environment; a tree
  parameter is `environment/params/<NAME>/` for a compose service to
  mount; the job's steps are the stages that apply; the verifier's
  checks get `PROCTOR_AXIS_*` and `PROCTOR_PARAM_*`. `proctor build`
  compares what such a configuration's image build is handed and
  builds no image. A try whose image cannot be built is lost with the
  build's own error as its reason.
- **`tern-docs` is on axes.** Its three variants are the `docs` axis
  (`as-shipped` live, `restructure`, `none`) and an `assistant` axis of
  one value; the configurations keep the variants' names. The docs
  pages moved from `bundles/` to `values/docs/`, and `fixtures/tern-shop`
  takes them as the tree parameter `DOCS`, mounted from
  `./params/DOCS` where it was `./bundle`. It had no bank, so nothing
  is stale.
- **The viewer lives here** (`rename-to-auspex.md`, stage 1). auspex
  is `View/`, its own project in the same solution; `dotnet build`
  builds both and `dotnet test` runs both suites. It is started as
  before, `auspex <proctor root>`.
- **Axes: the pages** (`axes-build.md`, slice 3d). The viewer reads a
  bank laid out by try id and serves the addresses `compare` and
  `coverage` give: `/<exam>` (the configurations named or run, and
  what live spans), `/<exam>/coverage?as_of=`,
  `/<exam>/configuration/<key>`,
  `/<exam>/compare?change=…&against=…&as_of=…` (or
  `?configuration=<name>`), and `/<exam>/try/<id>/<stage>`. A
  comparison's page shows proctor's own numbers, worked out by
  proctor's code, as they stood at `as_of` and as they are now when
  tries were made since. A stage page takes `?check=<name>` to select
  a verdict.
- **Axes: two queries, answered as JSON** (`axes-build.md`, slice 3c).
  `proctor compare <exam> <axis>=<value>` (with `--against <value>`,
  `--within <axis>=<value>` and `--as-of <time>`) answers one value
  against another with every other axis held, from the report's own
  code: each setting with its tries, what was not run, the settings
  read as one, what so few tries could have shown, when each side was
  made, which other axis only ever moved with this one, how many other
  comparisons the report holds, and an address for the comparison,
  each configuration and each try. `proctor coverage <exam>` answers
  the tries of each value and configuration and of everything live
  spans. Both are schema `answer/1`, call no model and recommend
  nothing. `compare` is refused while a try in it is not graded.
  `skills/proctor-answers/` is the skill for an agent answering a
  person from them. `proctor compare <exam> --configuration <name>
  [--against <name>]` asks about a configuration: the axes on which it
  differs from what is live (or from the other) are compared as one
  change, in every setting where the exam carries it, and the answer
  says it is of those values together. A comparison's address is
  `/<exam>/compare?change=…&against=…&as_of=…` for both forms.
- **Axes: better here, worse there.** A comparison whose settings point
  different ways says so, in the report and in `compare`, and is not
  read as one: opposite differences cancelled into "the same". Each
  comparison in `stats.json` gains `verdict`.
- **Axes: a value built alone** (`axes-build.md`, slice 3b). New verb
  `proctor build <exam>`, for an exam with axes; it runs nothing and
  calls no model. It builds the starting workspace (the checkout, the
  values' files, the setup hooks) of the reference configuration
  twice, then of each value with every other axis at its reference,
  and says what each value changed: who does the work, the parameters
  it sets, the paths that differ and, with `--value`, their text, for
  whoever asked to read against the value's note. A path two builds of
  the reference disagree on is left out of every change. Each
  configuration the exam carries that is more than one value off the
  reference is held against its values built alone: it is their sum,
  more than their sum (some script reads more than one axis), or
  cannot be told (two values change the same lines). That result is
  kept in `exams/<exam>/combinations.json` (new, committed, in no
  hash), and `list`, the report's rows and every comparison that reads
  such a configuration say it. Nothing records whether anyone read
  what a value changes. **On an exam with axes, `note` on every value
  and `about` on every axis are now required.**
- **A staged try starts from what its setup hook left.** On the bare
  path the checkout is committed after the attempt setup hook, where it
  was committed before it. A stage's `diff.patch` now holds only what
  the agent changed, so `files_touched` no longer counts a file the
  hook wrote; the hook's own changes are `setup.patch` in the try, and
  a regrade puts them back before the stage's diff. Each stage's
  manifest gains `start_tree`. A try made before this still grades:
  its diff holds the hook's changes, and it has no patch.
- **Axes: `run` makes what is named** (`axes-build.md`, slice 3a).
  This changes the two entries below, which were never released.
  Nobody spans the cross product of an exam's axes any more. `proctor
  run <exam>` makes the configurations the exam names under
  `configurations`, and says to name one when there are none;
  `--configuration name` makes one of them; `--value axis=value` makes
  that value with every other axis at its reference, where it used to
  narrow the cross product. An axis's reference is its live value, or
  the value it names with the new `"reference"`, or its only value; an
  axis with none is named in the refusal. A configuration made this
  way and not named is carried from then on: `list`, `grade`,
  `friction` and `report` read it, and a plain `run` does not top it
  up. `list` shows a row per configuration named or made, and the
  exclusions as lines; the grid of two axes is gone. In `stats.json`
  (`configurations/1`) the rows are those configurations, the
  `excluded` state is gone and `excluded` is a list of the values
  declared impossible together; a comparison looks only where the
  value was named or made.
- **Axes, reported** (`axes-build.md`, slice 3, proctor's half).
  `proctor report` on an exam with axes writes `stats.json` as
  `configurations/1`: every configuration with its state (a
  configuration nobody ran is `not_run`, never left out), and each
  value of an axis against that axis's live value, cell by cell with
  the other axes held and read as one across them (the van Elteren
  test). Each comparison's sentence says which configurations it
  covered and which were not run.
- **Axes, run bare** (`axes-build.md`, slice 2). `proctor run` makes
  every configuration of an exam with axes that runs nb bare; `--value
  axis=value` and `--configuration name` narrow `run`, `grade` and
  `friction`. A try is kept at `bank/<exam>/<try id>/`, the id its time
  and four random characters, and its manifests name the value on each
  axis and a hash of the workspace each stage left. A value's files are
  laid over the checkout and committed before the first stage; declared
  parameters reach the program as `{{param.NAME}}` and hooks and checks
  as `PROCTOR_PARAM_<NAME>`. A value changed under a name that has made
  attempts is refused. Through Harbor, `report` and git-sourced files
  are not built for axes yet.
- **Axes, declared** (`axes-build.md`, slice 1; the model is
  `axes.md`). An exam of stages can declare `axes` in `exam.json` in
  place of `variants/`: each axis a named thing with values, one value
  optionally live, a configuration one value from each. A value sets
  parameters the base declares (`params` in `fixture.json`, or in
  `exam.json` for the program template), lays files over the checkout,
  says who does the work, or names a whole fixture for an axis of
  worlds; a stage may carry `when`. Refused at load, by field: an
  undeclared parameter, two axes setting one thing or writing one path,
  an overlay leaving the checkout, a condition naming something
  undeclared, a configuration with no stage. `proctor list` shows the
  axes and the configurations. Nothing runs a configuration yet.
- **The first real exams of stages, and how to port a suite.**
  `readme-answers` and `tern-docs` are staged: their `tasks/` are
  `stages` in `exam.json`, and both `reference/shakedown.sh` scripts
  read them there. `readme-answers` asks for 4 tries a variant, the
  fewest that can confirm a difference. The other exams stay tasks
  until each is next run. `docs/porting-from-suites.md` is the way from
  a 0.3 suite to an exam of stages, and the exam-writing skill
  (`skills/proctor-exam`) now writes stages.
- **Stages, defined** (`bank.md`, step 4, slice 1). An exam can be one
  job of stages: `fixture` and `stages` in `exam.json` in place of
  `tasks/`, each stage with an `id`, a `prompt` and optionally `about`,
  `expect`, `checks` and `oracle`. The job has one hash. `proctor list`
  shows the stages and names ids that will not read as a label.
- **Stages, run bare** (`bank.md`, step 4, slice 2). A bare nb variant
  runs a staged exam: one try is every stage in order in one workspace,
  nb started once per stage, kept at
  `bank/<exam>/<variant>/<n>/stages/<i>-<id>/`. A stage that did not run
  loses the try; `"chained": true` ends a try at a stopped stage and
  still counts it. A log entry of a staged exam carries `stages`, and a
  stage's manifest its `stage`.
- **Stages, graded** (slice 3). `proctor grade` writes a `checks.json`
  per stage. Transcript checks are each stage's; a workspace check is
  graded once against the try's diff, the exam's and the fixture's on
  the last stage and a stage's own on that stage.
- **Stages: every check is a stage's, and a stage starts fresh.** A
  workspace check (`files_touched`, a script) now runs for each stage
  that carries it and sees the workspace as that stage left it; each
  stage has its own `diff.patch`, and the try has none. Unless the exam
  says `"chained": true`, each stage starts from the workspace as the
  try began. This replaces the rule that a workspace check belongs to
  the last stage, on both runners.
- **Stages, through Harbor** (slice 6). An agent variant runs a staged
  exam as one Harbor task whose steps are the stages; one trial is one
  try, each step ingested as its stage. **Breaking for a staged exam
  written since slice 3:** a check that reads the workspace on a stage
  before the last is refused; declare it on the exam or the last stage.
- **Stages, reported by try** (slice 5). On a staged exam
  `proctor report` writes `stats.json` as `tries/1` (each variant's
  tries; headline checks held and flagged steps per try; each variant
  against live by Mann–Whitney, with a sentence and what moved most), a
  roll-up of what recurs in friction as `friction.json` beside it
  (`check-evidence.md`, C5.4), `results.jsonl` a row per stage and
  `summary.md`. `proctor run` notes when the attempts wanted are too few
  to confirm a difference between variants.
- **Stages, read for friction** (slice 4). `proctor friction` writes a
  `friction.json` per stage, from that stage's own steps; its `attempt`
  block carries `stage`. A stage not reached is skipped.
- **Breaking: `friction/2`, labels that read bare** (`check-evidence.md`,
  C5.1 and C5.3). The rules' labels are renamed (rules 0.10):
  `off-surface` to `read-internals`, `substitute` to `used-substitute`,
  `abandoned` to `fell-back`, `surface-search` to `searched-docs`,
  `help` to `ran-help`, `workaround` to `inline-script`, `environment` to
  `machine-refused`, `tool-error` to `harness-refused`. The reader's are
  written as `fixed-own-work` (was `repair`), `wasted-read` (`lost`),
  `bad-instruction` (`dead-end`), with `reread` and `workaround` kept; its
  prompt is unchanged, so every kept reading stays valid. Labels are
  objects with their sentence (`detector.labels`, `reader.labels`), each
  evidence item has `rule` and `because`, and the summary's
  `steps_in_a_point` is `flagged_steps`. Rerun `proctor friction` to
  rewrite existing files: the rules are free, a kept reading is reused.
- **Evidence on verdicts** (`check-evidence.md`, C3). A built-in check's
  verdict in `checks.json` carries `evidence`: the trajectory steps or
  diff paths where it found what it looks for, whatever the result, so a
  negated check that fails points at what it found. A check that found
  nothing, or is about the run as a whole, has none. Script and model
  checks have none yet.
- **Grading reads the trajectory.** An attempt with `trajectory.json` is
  graded from it, bare nb attempts included, as Harbor attempts already
  were; `transcript.jsonl` is read only when there is no trajectory or it
  doesn't parse. nb keeps under `extra` what its JSONL carries: the two
  read the same on every captured pair and on 1,164 of 1,165 real
  attempts. The other had an empty JSONL, and its trajectory held nb's
  result (`rate_limited`). A bare attempt's trailer is nb's own, read
  from the trajectory's `extra.result`. Every call now comes with its
  ATIF step id, which verdict evidence will point at (C3).
- **A check's `why`, and verdicts that explain themselves**
  (`project/plans/check-evidence.md`, C1 and C2). A check takes `why`
  beside `description`: one sentence on why it is worth checking.
  `proctor list` names checks without one; four guardrails (exit reason
  `ok`, no denied calls, no loop nudge, a budget) get proctor's own.
  `grade` writes `describes`, `why` and, for a script check, `script`
  (its path from proctor's root) into each verdict in `checks.json`.
  Verdict equality is still result and reason.
- **Breaking: no `report.html`.** `proctor report` writes `results.jsonl`,
  `stats.json` and `summary.md`; the HTML page, its chart, styles, script
  and embedded logo are gone. auspex is the viewer, and the page would
  otherwise have had to be refactored for stages. `summary.md` keeps the
  same blocks and wording, less one sentence about hovering and clicking.
- `run` and `grade` say where the bank stands (`project/plans/bank.md`,
  step 2). `run` opens with each variant's current, completed attempts of
  those the exam wants and how many it is making; with nothing missing it
  ends `nothing to make`, where it printed `<exam>: every variant has its
  N attempts of each task; nothing to make`. `grade` ends with a line per
  check: how many attempts it has a pass or fail for, how many of those are
  new with this grade, and how many it could not decide and why.
- **Breaking: the bank. There is no batch** (`project/plans/bank.md`, step
  1). Attempts live at `bank/<exam>/<variant>/<task>/<n>/`, whenever they
  were made. What one `proctor run` did is a log entry,
  `log/<id>/entry.json` (with its `status.json`, the variant hooks' output
  under `hooks/` and the compiled Harbor tasks under `harbor/`), and the
  exam's definition as it stood is kept once per hash under `exams-seen/`.
  Nothing under `attempts/` is read; `project/migrate/attempts-to-bank.py`
  moves it.

  | before | now |
  |---|---|
  | `attempts/<batch>/<variant>/<task>/<n>/` | `bank/<exam>/<variant>/<task>/<n>/` |
  | `attempts/<batch>/batch.json` | `log/<id>/entry.json`; its `exam_def` in `exams-seen/sha256-<hash>.json` |
  | `attempts/<batch>/<variant>/hooks/variant.setup.log` | `log/<id>/hooks/<variant>.setup.log` |
  | manifest `batch` | manifest `log` |
  | `--batch <id>` on `grade`, `friction`, `report` | gone |
  | `PROCTOR_BATCH` | gone; `PROCTOR_EXAM` is the exam's id |
  | `PROCTOR_CONTAINER` `proctor-<batch>-…` | `proctor-<exam>-<variant>-<task>-<attempt>` |
  | `results.jsonl` `batch`, `friction.json` `attempt.batch` | gone |
  | `stats.json` `built_from.batches`, `outdated_checks[].batches` | `built_from.log`; gone |

  `run` no longer continues an interrupted run for attempts whose compiled
  script checks are not the checks as they are now, so outdated attempts
  are made again by moving their directories out of the bank.

- **Breaking: the vocabulary is exam, variant, attempt and batch**
  (`project/plans/exam-variant-attempt.md`, step 1 of
  `project/plans/exam-variant-attempt-removal.md`). The words change and
  nothing else does; no old spelling is read, and existing runs are not
  migrated (make them again). The name map:

  | before | now |
  |---|---|
  | `suites/`, `suite.json`, `skills/proctor-suite/` | `exams/`, `exam.json`, `skills/proctor-exam/` |
  | `runs/<experiment>/`, `experiment.json` | `attempts/<batch>/`, `batch.json` |
  | `experiment.json` `suite`, `suite_hash`, `suite_def` | `batch.json` `exam`, `exam_hash`, `exam_def` (and `variants`, `tasks`: below) |
  | `arms` in `suite.json`, an arm's `samples` | `variants/<id>.json` beside `exam.json`, the exam's `attempts` (below) |
  | manifest `experiment`, `arm`, `sample`, `run_id`, `attempts` (retries), `suite_hash` | `batch`, `variant {id, hash}`, `attempt`, `id`, `tries`, `task {id, hash}` (below) |
  | `results.jsonl` `run_id`, `arm`, `sample`; `stats.json` `arms`, `k_cells`, `n_cells`, `attempted`, `runs` | `id`, `variant`, `attempt`; `variants`, `k_attempts`, `n_attempts`, `started`, `attempts` |
  | `friction.json` `friction/0`, `run {experiment, arm, task, sample}` | `friction/1`, `attempt {exam, batch, variant, task, attempt}` |
  | `PROCTOR_SUITE_DIR`, `PROCTOR_ARM`, `PROCTOR_SAMPLE`, `PROCTOR_EXPERIMENT`, `PROCTOR_CELL` | `PROCTOR_EXAM_DIR`, `PROCTOR_VARIANT`, `PROCTOR_ATTEMPT`, `PROCTOR_BATCH`, `PROCTOR_ATTEMPT_DIR` |
  | `{{arm}}`, `{{sample}}` | `{{variant}}`, `{{attempt}}` |
  | `hooks.arm`, `hooks.sample` (`arm.setup.log`, `sample.setup.log`) | `hooks.variant`, `hooks.attempt` (`variant.setup.log`, `attempt.setup.log`) |
  | `--arm`, `setup --check --live` | `--variant`, `setup --check --probe` |
  | a judge check's `samples` | `votes` |
  | the report's run, Run summary, Every run, run id | attempt, Attempt summary, Every attempt, batch |

  The spellings before suite/task (`evals/`, `eval.json`, `cases/`,
  `PROCTOR_EVAL_DIR`, `PROCTOR_CASE`, `PROCTOR_CASE_JSON`, `{{case}}`) are
  no longer read. `suite-authoring` is `exam-authoring`; `nb-changes`'
  `suite-green` check is `tests-green`. `project/gate/old-words.sh` fails
  on an old word outside its allow-list.

- **Breaking: variants are files, and a variant and a task each have a
  hash** (step 2 of `project/plans/exam-variant-attempt-removal.md`).
  Each variant is `exams/<exam>/variants/<id>.json`, declared data only:
  agent or runner, harness, provider, model, bundle, and a free-text
  `note` where a variant had `description`. `attempts` moves from each
  variant to `exam.json`, for every variant alike. An `exam.json` that
  still lists `variants`, or a variant with `attempts` or `description`,
  is refused with where it goes; every exam here was converted (where
  variants asked for different counts, the exam takes the smallest:
  `code-change` is 1). The exam's hash no longer covers variants. A
  variant's hash covers what it declares but its id and note, its bundle
  by content; a task's covers what the agent meets (the prompt, an
  oracle's answer sheet, the program template, the hooks and the fixture
  with its source), not the checks or expected values, so a changed check
  is a regrade and never a rerun. Manifests record `exam`,
  `variant {id, hash}` and `task {id, hash}` in place of `exam_hash`;
  `batch.json` keeps `exam_hash` and `exam_def` and adds `variants`
  (`{id, hash, def}`) and `tasks` (`{id, hash}`). `run` refuses a changed
  variant under an id that has made attempts, saying what changed: give
  it a new id. `resume` refuses a changed variant (its bundle included)
  as it refuses a changed exam. A git bundle may name `paths`, the part
  of its revision to hand over. Variants load in file-name order, so the
  reference (the first variant) is the first file by name. A `batch.json`
  from before this is refused, not read: make it again.

- **Breaking: an exam's attempts are a pool, and `run` fills its gaps**
  (step 3 of `project/plans/exam-variant-attempt-removal.md`). An exam's
  attempts are every attempt of every batch of it under `attempts/`; one is
  current while its variant's and its task's hashes are today's, and stale
  after. `proctor run <exam>` makes, per variant and task, the exam's
  `attempts` less the current, completed ones, in a new batch, numbering
  each after the attempts already on disk; with nothing missing it says so
  and makes nothing. Adding a variant makes only its attempts; changing a
  task makes only that task's again. **`proctor resume` is gone, with no
  alias:** after a crash, `proctor run <exam>` continues the interrupted
  batch in place (attempts `pending`, `running` or `failed`) while its
  runner, Harbor version, compiled Harbor tasks, engine and nb image still
  hold, says so, and otherwise says which changed and makes what is missing
  in a new batch. `proctor list <exam>` shows each variant's current
  attempts against those wanted, the stale ones and an interrupted batch.
  `grade`, `friction` and `report` take the exam, not a batch id, and read
  its current attempts; `--batch <id>`, `--variant` and `--tasks` narrow
  them (and `--variant`, `--tasks` narrow `run`). Stale attempts are listed
  with the hash that moved and never graded, read or counted; friction no
  longer reads attempts of a variant whose file is gone. `report` writes
  `reports/<exam>/explore/` in place of `reports/data/<batch>/`, moves an
  earlier report there into a directory named by when it was built, and no
  longer copies `batch.json`; `stats.json` drops `batch` for `built_from`
  (when, the batches, each variant's and task's hash, current and stale
  counts with each stale attempt's reason, the narrowing, and per variant
  the conditions that differed between its batches), which the page's
  reproducibility section shows, with a warning when one variant's
  attempts were made under mixed conditions. A report leaves out a variant
  with no current attempt. `results.jsonl` rows carry `batch`.
  `batch.json` lists the attempts it set out to make (`attempts`, each
  `{variant, task, attempt}`) in place of `planned`, and its `variants` and
  `tasks` are only those it made attempts of; a `batch.json` without
  `attempts` is refused, not read. `proctor baseline <batch>` and
  `report --against <batch>` still take a batch id until `live` replaces
  them.

- **Breaking: one variant may be live, and it is the report's reference;
  the baseline is gone** (step 4 of
  `project/plans/exam-variant-attempt-removal.md`). `proctor live <exam>
  <variant>` writes `exams/<exam>/live.json`, `{"variant": {"id", "hash"},
  "since"}`, to commit with the exam; `proctor live <exam>` says which is
  live. With a variant live, the report compares every other variant with
  it; with nothing live it compares none, and the verdict card shows the
  variants side by side ("Two variants, side by side", "None is live
  yet."). The first variant file by name is no longer the reference. A mark
  naming a variant with no file, or whose file has changed since it was
  marked, is a warning from `list`, `run`, `report` and `proctor live`, and
  nothing is live until a variant is marked again; delete the file to have
  none. `stats.json` drops `baseline` for `live` (`variant`, `since`, and
  `not_reference` when the mark does not hold or the variant has no
  attempt in the report); `comparisons` are against the live variant only.
  The page says "live" where it said "the reference" and drops the baseline
  block, the task cards' baseline columns and the chart's baseline mark.
  **Removed, with no replacement:** `proctor baseline`, `baseline.json`
  (`exams/code-change/baseline.json` is deleted; a leftover file is
  ignored), `report --against`, `--tolerance` and `--fail-on regression`.
  `agent-onboarding`'s reference variant `live` is `shipped`, and its
  trial's version key with it.

- **A script check on an agent variant that changed since the attempt is
  `outdated`, not silently the old verdict.** Its script ran in Harbor's
  verifier when the attempt was made, and `grade` only reads what it
  wrote, so an edited script returned the old script's verdict and a new
  one was `error` ("the verifier did not run this check"), failing every
  agent attempt when it was a headline check. Now `grade` compares the
  batch's compiled copy (the check's line in `test.sh`, the files of the
  exam and fixture copies but their definition files and other checks'
  scripts, `PROCTOR_EXPECT`) with the check as it is, and a difference, a
  check the batch never compiled, or no compiled copy is a new outcome in
  `checks.json`, `outdated`, whose reason says which and ends "make the
  attempt again". It is out of every rate like an undecided verdict,
  never a fail: an outdated headline check makes the attempt undecided.
  `grade` prints a line naming the attempts, the checks and the batches to
  move out of `attempts/` before `proctor run`; `results.jsonl` rows carry
  `outdated`, `stats.json` adds `outdated_checks` and a check rate's
  `outdated` count, and the report warns at the top, shows "· N outdated"
  beside a check's rate and "outdated" for such an attempt. Script checks
  on nb variants, built-in and judged checks are regraded as before.

Entries below this line, the unreleased ones above 0.3.6 included, use the
earlier words: suite (exam), arm (variant), experiment (batch), sample,
cell or run (attempt).

- `proctor friction <experiment> --reader <judge>`: a chat judge reads
  each run and adds the points rules cannot see (`repair`, `lost`,
  `reread`, `dead-end`, `workaround`), each with a quote checked against
  the call it cites and a model source. One call per run, kept in the
  cell and reused.
- A `result_matches` check: a regular expression over every tool result
  of a run, so `not_result_matches` fails a run that was shown something
  it should never be shown, whatever it did next.
- `proctor friction <experiment>` writes `friction.json` beside each
  completed cell's trajectory: the points where the run paid a cost the
  task did not ask for, each with a quote from the call it cites, and a
  summary. Rules only, no model and no key. A suite may declare a
  `surface` (what is under test, its docs and internals, the ways round
  it, what a failed call to it looks like), which the rules sort each
  run's actions by; `docs/configuration.md`, "The surface under test".
  `suites/tern-docs` declares one.
- An agent arm may name a `bundle`. It is the host's: hashed when the
  experiment starts, recorded in every cell's manifest, handed to arm
  hooks as `PROCTOR_BUNDLE`, and a changed one refuses `resume`, as on a
  bare arm. Nothing of it enters the agent's container; an `agent: nb`
  arm with a bundle cannot use `{{bundle}}` in its template (#11).
- An agent arm's bundle reaches a fixture's services: when the fixture has
  `image.services`, proctor copies the arm's bundle beside them as
  `bundle/` (empty for an arm without one), so a compose service can
  mount `./bundle` and serve it on the agent's `localhost`. The agent's
  own container still holds none of it. A fixture's services directory
  may no longer hold a `bundle` of its own.
- Ingest no longer fails a cell over a tool name the model made up when
  the agent refused the call with an error result (Sonnet calling `bash`
  under Claude Code 2.1.301). The call is counted, as kind `none`; an
  unknown tool that ran still fails the cell as `adapter_unmapped`.
- `suites/tern-docs` on `fixtures/tern-shop`: Claude Code on Sonnet
  implements six shipping functions against an invented carrier's API,
  with its docs as shipped, restructured, or absent; the arms differ only
  in the bundle.
- A Qwen Code call through its `tool_call` wrapper (how 0.25 calls a tool
  it loads on demand, `web_fetch` among them) is counted and graded as the
  tool inside, with that tool's arguments: `core.json`'s kinds, the
  `tool_calls` window and every `tool_*` check. Before, such a fetch
  counted as `meta` and no check could see it. `trajectory.json` keeps the
  wrapper. A cell ingested before this keeps its old `core.json`; a
  regrade reads the calls anew (#10).
- `tool_args` takes `match: regex`: each string in `args` is a .NET
  pattern over the call's string argument, so a check can ask for any URL
  under a base. `not_tool_args` with it asks that no call matches (#10).
- Agent arms run on Modal: `harbor.engine: modal` puts each cell's
  containers in Modal sandboxes on your Modal login, with no Docker or
  podman on the machine (`docs/modal.md`). `--config <file>` on `list`,
  `run`, `resume` and `grade` reads another machine file in place of
  `suites/proctor.json`, so a suite tried locally runs on Modal by naming
  `suites/proctor.modal.json` (`proctor.modal.example.json` is committed).
  On Modal, `run` refuses an agent arm whose model is on this network and
  a fixture with `image.services`, before anything starts. nb's layer for
  an `agent: nb` arm is copied into the task on Modal rather than built
  locally; on docker and podman nothing changed.
- `proctor setup` offers Modal as an experimental sandbox: choosing it
  writes `harbor.engine: modal` into `suites/proctor.json`, checks the
  Modal login, and goes on to the Claude Code and Codex steps. Daytona,
  E2B and Runloop are still recorded as intent only.
- The verdict card opens with a chart (inline SVG, no script): each arm's
  pass rate on its 95% interval, the baseline's own score marked beside it,
  and each arm's change in points with its interval, hollow when not
  confirmed. Below it, a line for each arm that moved and one for every arm
  that did not, where it had a paragraph per arm; `summary.md` has the same
  numbers as a table. A one-arm run with no baseline gets the card too (its
  *Result* row is gone). `stats.json` gains `score` on each baseline arm:
  the mean of the baseline's pinned scores over the tasks it was paired on.
  The arm-against-reference sentence leaves the card; Results has it.
- With a baseline, the card says whose runs it pinned when an arm was
  never among them (`stats.json` `baseline.pinned`), so an arm newer than
  the baseline does not read as "unchanged since then".
- Results compares each arm with the reference in one table, where it had a
  paragraph per arm.
- Results' verdict against the reference uses the card's words (direction,
  then confirmed or not), where it said "no detectable difference" beside a
  card that said "better (unconfirmed)".
- A check that could not grade more than one run, and more than 5 runs
  or 5% of those it applies to, is one warning above the numbers with its
  count per arm (`stats.json` `errored_checks`), and leaves the per-arm
  lists under Failures. `code-change`'s `change-fits` (13 of 27 runs, on
  every arm) had a near-identical block under each of five arms.
- A one-arm run with no baseline no longer states a detectable difference.
- A check whose value is `"@expect"` describes itself in a sentence ("the
  answer contains what the task expects", not "answer contains is what the
  task expects").
- The suite's checks are listed once, in Tasks; each task lists only the
  checks its fixture or its own file adds.
- With different sample counts per arm, the about table says which arm ran
  each task how many times, and the Tasks explainer no longer says every
  score averages several runs.
- The report review (`project/plans/report-structure.md`, 2026-11-02):
  - The verdict card says why a verdict is unconfirmed once, for the run, from
    its widest pairing (`stats.json` `mde` was the narrowest). With a baseline,
    each arm's row says how it stands against the reference arm, where the
    foot repeated "For the same reason" once per arm. An arm paired on fewer
    tasks says its own reach on its row (`mde_points` on its comparison).
  - *What ran* is *Run summary* (anchor `#run-summary`).
  - A check's `error` is out of its rate, as `needs-judge` is, and counted
    beside it; Failures lists it apart as "could not grade", where it said
    "failed". `stats.json` gains a per-arm `errored` list. A headline check
    that errored still fails the run, so pass rates do not move; guardrail
    rates do (`code-change`'s `change-fits` read 44% for `floor` with 5 of
    its 9 runs errored, and reads 100% of the 4 it graded).
  - Agent arms' cost: `cost_usd` from `core.json` reaches `results.jsonl`
    (`usage.cost_usd`), `stats.json` (`cost_usd`, `cost_total_usd`) and a
    Cost column in Cost and effort. nb reports none.
  - "Arms lost runs unequally" compares the share each arm decided, so arms
    with different sample counts that lost nothing no longer warn.
  - A failed run's reason leads with the headline check that failed it,
    not the first check declared.
  - `summary.md` keeps a multi-line reason in its table row (`<br>`).
  - The report no longer says nb where it means any harness: `exit_reason`
    reads "the run ends with 'ok'", "How each completed run ended", an
    "Ended" column.
  - A table wider than the page scrolls inside it.

- Judges no longer assume Cloudflare. A `systemone` judge may name a
  `model`, which `decide` sends in the request (OpenRouter's
  `/alpha/decisions` serves every decision model from one path); one
  without a `model` sends none, as before. The answer is read unwrapped
  (`{model, answers, usage}`); the Cloudflare gateway's `result` envelope
  is no longer read. `suites/proctor.example.json` routes all three judges
  through `${LLM_GATEWAY}/openrouter`: `typesafe/jev-1.14`, `z-ai/glm-5.3`
  and `moonshotai/kimi-k2.6`. A new judge model or endpoint changes every
  verdict hash, so the first `grade` after switching asks every model check
  again (decision models bill input only; the chat judges bill as
  OpenRouter prices them).

- A vendor agent's cell no longer carries a check that reads only nb's
  loop nudge (`loop_nudged` alone, or with a `description`): `checks.json`
  has no entry for it and its rate is over nb's cells, where it used to be
  `error` on every Claude Code, Codex and Qwen Code run. Combined with
  other fields it stays, the nudge part an `error` as before. Such a check
  in `grading.pass` or `grading.validity` beside a vendor arm is a problem,
  since those runs could never pass it. A cell graded before keeps its
  `error` until it is graded again.

- The report's arms table names an agent arm's harness as the agent at its
  pin (`claude-code 2.1.301`) and its provider as "—", where it printed
  `?` for both: the route an agent reached is the machine's and the
  experiment does not record it yet (#9).

- `suites/code-change`: stage 2's arms, `cc-sonnet` (Claude Code on
  claude-sonnet-5-5) and `codex` (Codex on gpt-5.5) on OpenAI's own route.
  `codex-mini` is gone; its October cells ran on the local qwen.

## 0.3.6 — 2026-11-01

- A Harbor trial that proctor kills for outrunning its wall limit is torn
  down: the containers, networks and images of its compose projects, found
  by their `com.docker.compose.project` label. Harbor's own `compose down
  --rmi local` is what a kill skipped, so a timed-out cell used to leave
  the agent's container running with two images behind it, and the
  failure only said to look. `docs/podman.md` §6b says what a trial leaves
  behind and who removes it.

- `suites/oracle-change`: the oracle on a real model. code-change's
  `add-retry-flag` with the semantics left out of the prompt; the answer
  sheet holds them, each deliberately not the conventional choice, and the
  acceptance tests check them, so an agent that guesses fails. nb on Haiku,
  bare and through Harbor, judged by Haiku.

- `checks/acceptance.sh` (code-change, oracle-change) removes the
  acceptance tests it copies into the work tree when it exits. Left in place,
  the fixture's own `tests-pass` ran them too, so the two checks failed
  together.

- The oracle has a gate: `suites/gate-oracle` and `OracleGateTests` run
  one Mock arm bare and through Harbor on three oracle tasks, one per ending,
  and assert the same counted core (apart from the judge's tokens), user
  turns and checks. The gate tests take `PROCTOR_GATE_ENGINE` (`docker`, the
  default, or `podman`); both gates are green on podman.

- The oracle runs on nb agent arms through Harbor
  (`project/plans/oracle-in-proctor.md`, work items 3 and 4), so `run` no
  longer refuses an oracle suite with an nb `agent` arm. Vendor arms beside
  an oracle task are still refused. `Harbor/oracle_user.py` (`OracleUser`)
  is compiled beside the agents with its prompt template when an agent arm
  meets an oracle task, and an oracle cell's job names it as the
  `user_agent`. It sends the task over the ACP bridge with
  `acpx --format json`, judges each finished `ok` turn with the host's
  `nb --judge`, and records each prompt, the judgements and the ending in
  `oracle-user.json`. The cell's compiled program drops the final `run`, and
  its diff leaves out the bridge's `.acpxrc.json`. Ingest lines the record up
  with nb's trajectory: it marks the answers `source: oracle` with their
  keys, as on the bare path, takes `oracle_miss` and `oracle_budget` from
  the record, and fails the cell on a broken judge. It records the judge's
  tokens in the manifest's `oracle`, outside the counted core.

- The oracle runs on bare nb arms (`project/plans/oracle-in-proctor.md`,
  work item 2): a cell of an oracle task gets `oracle @<sheet>`, `oracle
  provider <judge>` and `budget oracle_turns <n>` ahead of its template, and
  nb's in-process oracle answers. `oracle_hit`, `oracle_turns` and
  `oracle_misses` are checks now, read from the user turns nb marks
  `source: oracle` (with their `keys`) and the exit reason; one on a suite
  with no oracle task is a problem. An oracle suite with an `agent` arm is
  still refused at `run`. Also fixed: a `{max}` check given a bare number
  (`"denied_calls": 2`) threw from validation instead of reporting it.

- A task can name an answer sheet (`"oracle": "oracle/<task>.md"`, inside
  the suite directory), and `suite.json` takes an `oracle` block (`judge`,
  an nb config entry; `turns`, default 8). Validation only, for now
  (`project/plans/oracle-in-proctor.md`, work item 1). A vendor arm on a
  suite with an oracle task is refused. A template may not state the oracle
  itself, and with an nb agent arm it must end in exactly `run {{prompt}}`.
  `run` refuses an oracle suite as "not yet" until the oracle's run paths
  land.

- `NbAgent` is an ACP bridge target (nb's `plans/atif-and-acp.md` stage 5):
  it implements Harbor's `ACPAgentMixin`, declares `bridges={acp}`, and
  launches `nb --acp` with `--trajectory` in its logs dir, so nb rewrites
  `agent/trajectory.json` after every prompt and ingest reads it as on the
  direct path. Run once through Harbor 0.24 with the spike's scripted user
  on Mock (podman): two turns, one session. Nothing routes an arm through
  the bridge yet; that is the oracle's step 7.

- nb writes its own ATIF (`--trajectory`, nb's `plans/atif-and-acp.md` stage
  3), and `Run/NbAtif.cs` is gone. An nb cell in Harbor takes
  `agent/trajectory.json` as a vendor agent's, now with per-step model,
  tokens and cost. Bare cells gain `trajectory.json` beside
  `transcript.jsonl` (set by `NB_TRAJECTORY`, which a runner script passes
  on untouched); grading still reads the JSONL there. Needs nb at or after
  this change: an older nb ignores the variable, and its Harbor cells fail
  as "nb exited N without a trajectory".

## 0.3.5 — 2026-10-27

A bug bash: issues #2 to #5. Nothing that read before stops reading, hence
a patch.

- `grade` takes `--arm` (repeatable) and `--tasks`, grading only those
  cells and leaving the others' `checks.json` as they were, so a paid judge
  pass can be staged one arm at a time (#2). `baseline` refuses a second
  `--arm`; `report`'s note on ungraded cells counts them per arm.
- A judge's quote is verified with all whitespace removed, against the
  window as written and with its JSON string escapes undone, so a correct
  quote of indented or escaped JSON is no longer discarded (#3).
- A judge that stays throttled is stopped for the pass (#4): a 429, 503 or
  529, or a rate-limit phrase in the body, is retried at 2, 4 and 8 s or
  its `Retry-After`, then every later check on that judge is `error` with
  the endpoint's own words and no request. The OpenAI SDK no longer
  retries underneath. `grade` prints the stop, and errored checks per
  judge after its summary.
- Under `harbor.engine: podman`, `run` and `resume` refuse to start unless
  `podman compose` is docker-compose v2 and short image names resolve,
  saying what to install or add (#5). The README and the porting guide
  name the prerequisites, and how to reach a gateway on the host's
  loopback.
- Harbor's dependencies resolve under a seven-day cooldown
  (`uv tool run --exclude-newer "7 days"`), so a poisoned release pulled
  within the week never reaches a run; a Harbor pin under a week old
  fails to resolve until it ages.

## 0.3.4 — 2026-10-20

Agent arms on podman. Nothing that read before stops reading, hence a patch.

- `proctor.json` `harbor.engine` is the container engine Harbor drives,
  `docker` (the default) or `podman`: Harbor's job file states it as
  `environment.type`, and nb's layer is built in that engine's store
  (`localhost/proctor-nb:<hash>` under podman). Podman needs its API socket
  (`systemctl --user enable --now podman.socket`) and a compose frontend.
- `experiment.json` records the engine under `harbor.engine` (absent reads
  as `docker`), and `resume` refuses a changed one.

## 0.3.3 — 2026-10-20

Harbor conformance at no cost (`project/plans/harbor-conformance.md`).
Nothing that read before stops reading, hence a patch.

- `fixture.json` `image.services` names a directory beside `repo/` with a
  `docker-compose.yaml` of extra services, copied into each compiled task's
  `environment/`. Harbor runs them beside the agent, in its network
  namespace.
- `fixtures/stub`, a scripted model endpoint (Anthropic Messages, OpenAI
  Responses and Chat Completions; `STUB:run=`, `STUB:fail`, `STUB:hang`),
  and `suites/conformance`, every vendor agent against it.
  `ConformanceTests` (`PROCTOR_CONFORMANCE=1`) runs those cells and an oracle
  pass of `code-change`'s reference solutions through Harbor.
- Ingest maps the 16 tools the three agents offer at their pins that it
  lacked. Two kinds are new: `schedule` (Claude Code's `Cron*`,
  `ScheduleWakeup`) and `meta` (Qwen Code's `tool_search`, `tool_call`).
- `suites/agent-smoke` is retired: it is `Proctor.Tests/suites/harbor-unit`,
  test data that never runs.
- `code-change`'s `add-retry-flag` reference solution works again: it is a
  patch, and it no longer needs python.

## 0.3.2 — 2026-10-20

`code-change`'s first run on all four agents, and what it found. Nothing
that read before stops reading, hence a patch.

- Ingest knows nb's wire names: `todo_write` and `todo_read` (`todo` is the
  directive, not a tool) and `apply_patch`. Every nb cell that planned had
  failed `adapter_unmapped`.
- Ingest knows Codex's goal tools (`get_goal`, `create_goal`,
  `update_goal`, as `plan`) and `request_user_input`, a new kind, `ask`.
- `suites/proctor.json` `agents.codex` takes an optional `config`: a native
  Codex `config.toml`, relative to `suites/`, passed to Harbor's Codex agent,
  which merges the base URL over it. A llama-server Responses endpoint takes
  only function tools, so Codex on one needs `web_search = "disabled"` and
  `[features] multi_agent = false`. `config` on another agent is "not yet".

## 0.3.1 — 2026-10-18

Codex and Qwen Code as agents, and `code-change` ported to agent arms
(staging step 5 of `project/plans/agent-neutral-runs.md`). Nothing that
read before stops reading, hence a patch.

- `arm.agent` takes `codex` (OpenAI models: `gpt-…`, `o<n>…`, `codex-…`) and
  `qwen-code` (Qwen models: `qwen…`), each with a pinned `agent_version` and
  the model bare. `suites/proctor.json` `agents` takes `codex` and
  `qwen-code` beside `claude-code`; both are OpenAI-dialect routes, and the
  key travels as `OPENAI_API_KEY` in Harbor's process only.
- Both CLIs are installed in the task's image from npm, on Node 22 by nvm,
  at the pin. Codex is Harbor's own agent, which finds the pin and installs
  nothing. Qwen Code's Harbor agent reinstalls from the network on every
  trial, so proctor brings `Harbor/qwen_code_agent.py`, which checks the
  image's `qwen --version` against the pin instead and fails setup when it
  differs.
- Ingest maps each agent's tools to proctor's kinds (`Run/Ingest.cs`); an
  unknown tool is `adapter_unmapped`, as on Claude Code. Qwen Code's
  `save_memory` is a new kind, `memory`. Harbor runs both with approvals and
  sandbox bypassed, so `denied` is 0 by construction.
- `suites/code-change` runs four agent arms through Harbor: `floor` (nb on
  qwen3-coder-next, now `agent: nb`), `qwen` (Qwen Code on the same model),
  `cc-haiku` and `codex-mini` (one sample each). Its runner, mounts and
  sample hooks are gone; `fetchcli` and `widgets` gain an `image`. The
  `stays-in-work` validity check is dropped from it: it reads the
  transcript, which the verifier has none of, and in the agent's container
  there is nothing outside the checkout for it to guard. It moves, with
  the sample teardown hook, into `suite-authoring`, which still runs on the
  runner path and shared both. Its `baseline.json` is kept for `floor`.
- A vendor agent's run with no turn at all is failed at ingest ("its model
  never answered"), not a completed run: Codex retries an unreachable
  endpoint until the agent timeout, which would otherwise read as a
  `time_budget` run that did nothing.
- nb's Harbor agent took the key's variable as `secrets` (a list) while the
  job passed `secret`; it takes `secret` now. No run was affected: the only
  nb arm in Harbor so far was on Mock, which has no key.
- `docs/porting-to-agent-neutral.md`: the porting guide's draft, from the
  `code-change` move.

## 0.3.0 — 2026-10-18

nb as a Harbor agent, and the deterministic gate (staging step 4 of
`project/plans/agent-neutral-runs.md`). Two things in `suite.json` change
meaning, hence the minor bump:

- **`"agent": "nb"` now runs nb through Harbor.** It used to be the same as
  no agent (nb bare). An arm without `agent` is nb bare, exactly as before;
  no suite in this repository named `agent: nb`. The arm keeps `harness`,
  `provider` and `model`; `runner`, `command` and `agent_version` are
  refused on it, and `bundle` is "not yet".
- **`harbor` is no longer an arm id**: it is the experiment's directory for
  the compiled Harbor tasks, and an arm by that name put its cells there.

What lands:

- An nb arm's image copies nb's own layer: `suites/proctor.json` gains
  `harbor.nb`, nb's self-contained linux-x64 publish, which `run` builds once
  into a local `proctor-nb:<content hash>` image. Its `nb --version` must be
  the host nb's, which compiles the program; `resume` refuses a changed
  publish.
- The program is compiled on the host per cell, as on the bare path, with
  `{{work}}` as `/app`. nb's Harbor agent is proctor's
  (`Harbor/nb_agent.py`, compiled into `runs/<id>/harbor/agents/` and part
  of the compiled tree's hash); it uploads the program and nb's config and
  runs nb on stdin in `/app`.
- The agent reaches the host of its provider's `Endpoint` in nb's config,
  or nothing at all for a provider without one (Mock). The endpoint's
  `${VAR}`s go to the agent by value; the key's variable goes by name, its
  value only in Harbor's process environment.
- Ingest converts nb's JSONL (`agent/nb.jsonl`) to ATIF (`Run/NbAtif.cs`):
  one agent step per nb turn, and nb's own fields (a turn's source, a
  call's approval, a result's structured result, the trailer) under
  `extra`, which the ATIF reader reads back. An nb arm in Harbor fails as
  on the bare path: no result trailer before the time limit is a failed
  cell. `core.json` counts nb's denials.
- `loop_nudged` is graded on nb arms in Harbor; it stays `error` on a
  vendor agent's cell.
- `suites/gate/`: one Mock arm bare and the same arm through Harbor, five
  tasks. `GateTests` runs it when `PROCTOR_GATE` names the publish and
  asserts the two give the same nb transcript, counted core and
  `checks.json`, apart from timings and the checkout's path (a host
  directory bare, `/app` in the image).

## 0.2.6 — 2026-10-16

`grade` grades agent cells (staging step 3). Nothing on disk breaks; an nb
cell is read and graded as before, and no rendering changed.

- An agent cell's run is its ATIF `trajectory.json`, with `core.json` as the
  trailer: `exit_reason`, `max_tool_calls`, `max_tokens`, `max_duration_ms`
  and `denied_calls` read proctor's own count. The windows (answer, answer
  JSON, tool calls, tool results, user turns) are the main agent's
  conversation; a tool result is an error when the agent marked it so.
- A script check on an agent cell is not rerun: its verdict is the cell's
  `reward.json` key, its reason the first line of `verifier/<check>.out`. A
  missing key is `error`, with the script's output or the diff that did not
  apply as the reason.
- `loop_nudged` on an agent cell is `error`: only nb nudges.
- `core.json` gains `duration_ms`, the agent's phase alone, and takes Harbor's
  token counts when the trajectory has none.

## 0.2.5 — 2026-10-16

Agent arms: a real vendor CLI, run by Harbor in the fixture's image, as an
arm beside nb's. Staging step 2 of `project/plans/agent-neutral-runs.md`:
compile, run and ingest, for Claude Code. Nothing on disk breaks; an nb
suite runs exactly as before.

- An arm with `"agent": "claude-code"`, `"agent_version"` (pinned) and a
  bare Anthropic `model` runs through Harbor. The suite pins
  `harbor.version` and sets `limits.wall_ms`; every task's fixture declares
  an `image` (`from`, `env`, `run`). `codex` and `qwen-code` are "not yet".
  `limits.tool_calls`, `tokens` and `cost_usd` are "not yet"; a sample hook
  in a suite with an agent arm is refused (its setup goes in the image).
- `suites/proctor.json` gains `agents.claude-code` (`base_url`, `api_key`,
  `${VAR}` resolved at `run`) and `harbor.uv`. The base URL's host is the one
  name the agent's container may reach. See `proctor.example.json`.
- `run` compiles each agent arm's tasks under `runs/<id>/harbor/tasks/` and
  records `harbor` (version, tasks hash) and `versions.harbor` in
  `experiment.json`; `resume` refuses compiled tasks changed on disk. Each
  cell runs one Harbor job in `<cell>/harbor/`, with telemetry off and the key
  only in Harbor's environment.
- An agent cell holds `trajectory.json` (ATIF), `agent/` (native logs),
  `diff.patch`, `verifier/` and `reward.json` (one key per script check: 1
  pass, 0 fail, 2 needs-judge, absent error), and `core.json`: proctor's own
  count (turns, tool calls, kinds, tokens, exit reason). Its manifest has
  `agent` in place of `runner`, `harness` and `provider`, which are now
  optional. A Harbor exception other than a timeout, a version other than the
  pinned one, or a tool the mapping does not know fails the cell.
- `grade` skips an agent cell and says so: grading from the trajectory and
  the rewards is staging step 3.
- `Subprocess.Run` takes a timeout; the Harbor process is killed past the
  wall limit plus build, verifier and start-up time.

## 0.2.4 — 2026-10-10

Two fixes and `report --against`. Nothing on disk breaks; `stats.json` only
gains fields.

- `report <id> --against <other>` compares each arm with the arm of the same
  id in another experiment, of this suite or another, in place of the
  baseline: "did the new condition help each arm?". The other experiment's
  decided cells are rescored under this suite's lists from their
  `checks.json`, with no judge calls, and the gap rule below applies. An arm
  the other experiment lacks is listed as unpaired. `stats.json`
  `baseline.against` and `baseline.unpaired`; `--tolerance` and
  `--fail-on regression` work as with a baseline.

- A baseline whose pinned cells were never graded on one of the suite's
  current `pass` checks no longer rescores them to 0. Those tasks keep the
  pinned score, `stats.json` lists the check under `baseline.gaps` (check,
  experiment, tasks), and the report and `report`'s console output warn.
  Within an experiment a missing pass check still fails the run.
- A `null` in a suite's `arms`, `grading.pass` or `grading.validity` is a
  problem naming the field, not a crash.

## 0.2.3 — 2026-09-23

Reasons that read right at a skim. Nothing on disk breaks. A model check's
reason comes from its verdict file, which a plain `grade` reuses, so an
existing experiment gets the new `decide` and `judge` wording only with
`grade --rejudge`; the other changes apply on the next `grade` or `report`.

- A `decide` reason says `, expected <answer>` whenever the label is not the
  expected one (`yes p=0.98, expected no`), below the threshold too; a
  `judge` check that fails unanimously says `no 3/3, expected yes — "…"`.
- A check with several fields leads its reason with the parts that decided
  the verdict, then the rest.
- `summary.md` writes code in single backticks; a path inside quotes in a
  free-text reason is no longer wrapped as code.

## 0.2.2 — 2026-09-23

The report, redesigned: a verdict card up top, one card per task, and a
table of contents. Nothing on disk breaks; `stats.json` only gains fields.

- `stats.json`: `baseline.arms.<arm>.confirmed` (the whole 95% interval lies
  beyond the tolerance on the verdict's side, or within it for `held`);
  `baseline.arms.<arm>.tasks.<task>` gains `diff_points` and `verdict` (the
  same tolerance, per task); `comparisons[].tasks` is the per-task difference
  in points; `arms.<arm>.tasks.<task>` is `{score, passed, decided}`.
  `verdict` is unchanged and is still what `--fail-on regression` reads.
- `report.html`: a sticky rail of sections and tasks (hidden below 900px)
  with an inline scrollspy; the verdict card per arm (Better, Worse or
  Unchanged, confirmed or not, the tasks behind it, why it cannot be
  confirmed, and which arm to read with care); a card per task with its
  checks (its own first) and every arm's runs, score and baseline verdict,
  and each run that did not pass. The Checks section and Results by task
  are folded into the task cards. Explanations are muted; monospace is for
  commands and paths only. The run id moved to Reproducibility and method.
  The wizard hat is inlined from `assets/pointy-hat.svg`, credited in the
  footer (CC BY 3.0).
- `summary.md` carries the same blocks: the card as a list, a `###` per task.

## 0.2.1 — 2026-09-23

A task's own description of a shared check reaches the report
(`project/bugs/per-task-check-descriptions-never-reach-the-report.md`).

- `stats.json` `task_details.<task>.checks` is a list of
  `{name, level, description}` instead of names; `level` is `suite`,
  `fixture` or `task`. `descriptions.checks` carries a check only when every
  declaration describes it the same way. The field is a day old and read by
  nothing outside proctor, so this ships as a patch.
- The report's Tasks table column is "How it is measured": the task's
  fixture- and task-level checks, headline first, each with the task's own
  sentence. A headline every task declares under one name is on every row.
  The Checks table reads "per task; see Tasks" for a check the tasks describe
  differently, and Failures puts each task's sentence beside the task.

## 0.2.0 — 2026-09-23

The vocabulary and the layout, renamed to suite / task / sample / check
(`project/plans/suite-task-check.md`). Breaking:

- `evals/` is `suites/`, `eval.json` is `suite.json`, `cases/` is `tasks/`;
  `evals/eval-authoring` is `suites/suite-authoring`.
- `experiment.json`: `eval`, `eval_hash`, `eval_def`, `cases` are `suite`,
  `suite_hash`, `suite_def`, `tasks`. `manifest.json`: `case` and `eval_hash`
  are `task` and `suite_hash`. `baseline.json`: `eval_hash` and `cases` are
  `suite_hash` and `tasks`. `results.jsonl` rows say `task`; `stats.json`
  says `suite`, `tasks`, `n_tasks` and gains `task_details`.
- Hooks and script checks get `PROCTOR_SUITE_DIR`, `PROCTOR_TASK` and
  `PROCTOR_TASK_JSON`; the program template placeholder is `{{task}}`;
  `baseline --cases` is `--tasks`.
- Every reader accepts the 0.1 spellings for this release only: the
  directory and file names, the JSON keys under `runs/` and in a baseline,
  the old environment names beside the new, and `{{case}}`. Writers use
  the new ones. 0.3 drops the old ones.

Added:

- A task file may declare `checks`, its own beyond the suite's and its
  fixture's; a cell carries the union, and a name at two levels is a problem.
- `@expect` on a built-in field reads `expect.<check>.<field>` before
  `expect.<field>`; a model check's `ask` may be `"@expect"`, read from
  `expect.<check>.ask`.
- The report's Tasks table shows each task's fixture and its own checks;
  the Checks table says which tasks carry each check.

## 0.1.0 — 2026-09-22

The first slice: `list`, `run`, `resume`, `grade`, `report`, `baseline`;
fixtures, arm bundles and baselines; containerised runs; the `decide` and
`judge` model checks; the report rebuilt for a reader who was not there.
