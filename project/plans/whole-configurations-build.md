---
type: plan
title: Building whole configurations — slices 0 to 4
created: 2026-12-05
status: slices 0 to 2 built (2026-12-05); 3 and 4 to build. Slices 0 to 4 of `whole-configurations.md`, each built under axes as they are. Slices 5 to 7 get their plan after these have been lived with
---

# Building whole configurations: slices 0 to 4

The model is [`whole-configurations.md`](whole-configurations.md). This
is how its first five slices are built: what is written, in which
file, in what form, and how each is known to work. Line numbers are
from `6611ef7`.

## What this plan is for

Slices 0 to 4 change what a try is matched by and what happens when
it no longer matches. None of them removes axes, so each can be built,
released and lived with before the exams are ported.

| slice | what | closes | who builds it |
|---|---|---|---|
| 0 | the record of parts | issue 22, and five holes of its kind | driven closely |
| 1 | whether the setup held; the snapshot | | from this plan |
| 2 | looking | | from this plan |
| 3 | stages lined up | the half of issue 21 that is about stages | driven closely |
| 4 | the stop | the half of issue 21 that is about silence | driven closely |

"Driven closely" because a mistake there is silent: a try counted
that should not be, which is the bug this started from. The other half
of issue 21 (a new axis renames every try) is closed only when axes go
(slice 6).

## What would count against it

Found while building, any of these stops the slice and comes back to
the user:

1. A part cannot be computed without running something (then it is a
   measurement and belongs in slice 1, not in the record).
2. Two tries that an author would call the same thing differ in a part
   for a reason of the machine's (a path, a time, a locale). The
   record has to be the same on two machines or `publish` is broken.
3. Bringing in the tries already in a bank takes more than what is
   written under "Tries made before" in slice 0.
4. After slice 3, a real exam's comparison is over fewer stages than a
   person reading it expects, often.

## Rules for every slice

- **A schema name and number on every new file** (`met/1`, `start/1`,
  `kept/1`), per `remix.md`.
- **A minor version bump and a CHANGELOG entry** in the change that
  alters a file's form: slices 0, 1, 3 and 4 each do.
- **Nothing in the bank is rewritten.** A file may be added beside a
  try; a manifest written by a finished run is not touched.
- **Every sentence a verb prints about a part names the part,** in the
  words of the table in slice 0, and says how many tries.
- **`dotnet test --no-build` green, both suites,** before a slice is
  called built. The gates (`GateTests`, `ConformanceTests`) are run
  once after slices 0 and 3, since both touch what a Harbor try
  writes.

---

## Slice 0: the record of parts

**BUILT 2026-12-05.** `Exam/Parts.cs`, `met.json` in every try and
`met` in every log entry's configurations; `Bank.Stale` part by part;
tries made before given a record by `run` and `grade`;
`Auspex.Tests/PartsTests.cs` (26 tests). Both suites green, and the
gates run once as the rules ask: `GateTests` and `OracleGateTests`
(5 min) and `ConformanceTests` (40 min, not the 20 CLAUDE.md says) pass
on podman. Decided while building, to confirm:

- **`params` is not in `fixture.built`.** What a parameter resolves to
  is `sets` or `lays` already, and leaving the declarations out keeps
  `fixture.built` exactly what the earlier job hash held, so a try made
  before reads it as held, not taken.
- **A part a try cannot meet has no key:** `program` is not there for a
  vendor's agent (it never sees the template), `nb.runner` and
  `nb.mounts` only on a bare run, `limits` only through Harbor, and
  `oracle` only where a stage the try is asked has a sheet. Otherwise a
  runner edit would stale every Harbor try.
- **A secret parameter is recorded by its variable,** as `$NAME`, never
  its value.
- **The configuration's hash is no longer compared.** `who`, `sets`,
  `lays` and the fixture's parts cover everything in it.
  `RefuseChangedValues` still guards a value's name until slice 4.
- **`stages` is said by the stages** ("stages changed (loops no longer
  asked)"), from the record's list, not by two hashes: the first look
  showed two hashes give a person nothing to act on.
- **`lays` is taken, for a try made before, when a tree parameter has a
  default,** since no earlier hash covered a default.
- **`publish` writes each try's record** rather than copying the file, so
  a try given its record in memory carries it too.
- **The version is not bumped here.** `CHANGELOG.md`'s Unreleased section
  already holds breaking changes over 0.5.0 (podman only), so the next
  release is a minor one whatever this slice does; the entry is there.

What it looked like (a scratch copy of `smoke`, two tries of each named
configuration, then a file added to the fixture, `loops` narrowed to
`extra = smoke` and `chained` set):

```
  2 tries no longer match, not counted: chained changed (false then, true now); fixture.source of note changed (72c9c9c3 then, b4b41e4f now); stages changed (loops no longer asked)
  2 tries no longer match, not counted: chained changed (false then, true now); fixture.source of note changed (72c9c9c3 then, b4b41e4f now)
```

The bank on this machine (`tern-docs`) holds only tries of the earlier
shape, which nothing reads, so no real tries were given a record here.
A machine with a bank of `code-change` is still the look the plan asks
for.

Today a try is matched by two hashes: its configuration's, and one for
the whole exam (`Exam.JobHash`, `Exam/Exam.cs:823`, handed to every
stage alike at `:491`). The second covers the fixture only when the
exam names one (`:491`, `def.Fixture is null ? null : …`), never reads
a stage's `when`, and can say only "the stages changed".

This slice writes down, for each try, each part it met, and compares
part by part.

### The parts (`met/1`)

One record a try. Every stage of a try shares it: a try has one
configuration and one fixture (`Run/Runner.cs:398`).

A part's value is a string: a short piece of JSON where that is
readable, a hash where it is content. A part that does not exist for
this try (no hooks, no services) has no key.

| key | value | from |
|---|---|---|
| `who` | JSON: `agent`, `agent_version`, `harness`, `provider`, `model`, `route` (`bare` or `harbor`), as resolved | `Axes.AssistantOf` (`Exam/Axes.cs:408`) |
| `sets` | JSON: every declared text parameter with the value it resolves to in this configuration, by name. A default counts | `Axes.Params` (`Exam/Axes.cs:163`), text parameters only |
| `lays` | hash over, in the order laid: each value's `files` (its identity, and `to`), then each tree parameter by name with its identity. An identity is the tree's content hash or `git:<rev>[:<paths>]`, as `ValueHash` takes it today (`Exam/Axes.cs:395`) | `Axes.Overlays`, `Axes.Params` |
| `fixture.source` | the fixture's source: content hash, or `git:<rev>` | `Fixture.Hash` (`Exam/Fixture.cs:165`) |
| `fixture.built` | hash of JSON: the fixture's `id`, `source` as declared, `stack`, `image`, `params` | `fixture.json` |
| `fixture.services` | content hash of the `image.services` directory | `Tree.Hash`, nothing excluded but `Tree.Litter` |
| `program` | hash of `program.nb`'s bytes | the exam's directory |
| `hook.configuration.setup`, `hook.configuration.teardown`, `hook.try.setup`, `hook.try.teardown` | hash of the script's bytes | `Hooks` |
| `chained` | `true` or `false` | `ExamDef.Chained` |
| `limits` | JSON as declared | `ExamDef.Limits` |
| `oracle` | JSON as declared | `ExamDef.Oracle` |
| `nb.runner` | hash of the declared runner script's bytes | `ExamDef.Nb.Runner`, against the exam's directory |
| `nb.mounts` | JSON as declared | `ExamDef.Nb.Mounts` |
| `stages` | hash over, in order, each stage that applies in this configuration: its id and its stage hash | `Exam.StagesOf` |

**A stage's hash** is over its id, its prompt and the bytes of its
answer sheet. That is all of a stage the agent meets today; whatever a
stage gains later that the agent meets joins this hash, and nothing
else is the rule (the user, 2026-12-05). The path of the sheet is not
in it. A stage's id is in it: the program template can hand it to the
model (`{{stage}}`), and it makes a stage with the same prompt twice
two stages.

**The fixture is the try's,** resolved for its configuration
(`Exam.FixtureOf` through `Axes.FixtureOf`, `Exam/Axes.cs:185`). This
is what closes issue 22.

**Left out, on purpose:**

- the checks, their scripts, the expected values, the roles: the
  standard, and so a regrade;
- `about`, `description`, `note`, `why`, `labels`, `surface`, `tries`;
- `retired.json`, `combinations.json`, `predictions/`;
- the conditions of a run, which the log entry already records and
  `Stamp` already reports as mixed: versions, the Harbor pin, `--runner`
  given on the command line, `auspex.json`.

**Known not to be covered,** and said in `docs/cli.md`: a file a hook
reads that is not the hook, and what an image step or a service does
with what it is handed. Slice 1 measures some of the first; a check in
the verifier holds the second to account.

### The code

- **`Exam/Parts.cs`, new.** `record Met(string Schema, SortedDictionary<string,string> Parts, List<Ref> Stages, string? Start, Adopted? Adopted)`.
  `Parts.Of(Exam exam, Assistant a)` gives today's record for a
  configuration. It is built from small functions over `ExamDef`, a
  stage list and a configuration's key, with no file read beyond the
  ones named in the table, so the same functions serve "Tries made
  before" below. `Parts.Moved(Met then, Met now)` gives the keys that
  differ, each with its two values.
- **`Exam/Exam.cs`.** `Exam.StageHashes` becomes each stage's own hash.
  `JobHash` is kept as `EarlierJobHash`, private, for "Tries made
  before" only, and loses its other callers (`Run/Runner.cs:182`,
  `:713`; `Report/Stamp.cs:34`, which takes the stage's own hash).
- **`Exam/Layout.cs`.** `Layout.MetFile` is `met.json`, in the try's
  directory: `bank/<exam>/<try id>/met.json`.
- **`Run/Runner.cs`.**
  - `Start` (`:163`) puts each configuration's record in the log entry:
    `SeenConfiguration` gains `Met`. That is what a try the run never
    began is matched by.
  - `RunTry` (`:332`) and `RunAgentTry` (`:390`) write `met.json` when
    the try's directory is made, before the first stage.
  - `Manifest.Stage.Hash` is the stage's own hash from here on. A try
    with no `met.json` has the earlier job hash there, and nothing
    reads it but "Tries made before".
- **`Run/Bank.cs`.** `BankAttempt` gains `Met? Met` (the try's, or the
  log entry's for the configuration). `Bank.Stale` (`:108`):
  1. the configuration is not declared now: as today;
  2. no record: "Tries made before", below;
  3. otherwise `Parts.Moved` against today's. Nothing moved is
     current. A record of an earlier `met` version is held only to the
     keys it has.
- **What is printed.** One line a part that moved, the tries counted:

  ```
  12 tries no longer match: fixture.source of tern-shop changed (3f9a1c20 then, 81bb02e7 now)
   4 tries no longer match: chained changed (false then, true now)
  ```

  `Bank.Describe` (`:148`) groups by part. A JSON part prints the
  fields that differ, never the whole.
- **`Publish/Publish.cs`.** `met.json` is copied with a try; `ReadBack`
  (`:268`) then reads it like any bank.
- **`Runner.RefuseChangedValues`** (`:235`) stays until slice 4.

### Tries made before

A try with no `met.json`, from a log entry with no `Met`.

`Parts.Adopt(root, exam)` is called by `run` and by `grade` before
either reads the bank, and writes a `met.json` beside each such try
that passes. `list`, `report` and `publish` do the same in memory and
write nothing; `list` says how many tries are waiting.

A try passes when the two hashes it was made under are today's, worked
out the earlier way (the configuration's hash as now;
`EarlierJobHash`). It did not pass: it is stale as it is today, and
the line says "made before parts were recorded" with the earlier
reason.

For a try that passes, each part is one of:

| | parts | how |
|---|---|---|
| read off the try | `fixture.source` | `manifest.fixture.hash`, which every attempt already has (`Run/Runner.cs:502`) |
| read off the run | `chained`, `limits`, `oracle`, `nb.mounts`, `stages` | worked out by the same functions from the exam as it stood, `exams-seen/<exam hash>.json` |
| held by the earlier hashes | `who`, `lays`, `program`, the hooks, each stage's hash | the hashes matched, so these are today's |
| taken as today's | `sets` (a default may have moved), `fixture.built` (where the exam names no fixture), `fixture.services`, `nb.runner` | cannot be known |

The record says which: `adopted: { "on": "<date>", "taken": [ … ] }`.
`exams-seen` missing puts the second row in `taken` too. From the next
read the try is matched like any other, so the first row finds a
fixture that changed under tries made before (the audit issue 22 asks
for), and every later edit to a `taken` part is caught.

`run` and `grade` say once: "38 tries from before parts were recorded
were given a record; 4 parts of each could not be checked and were
taken as they are today: sets, fixture.built, fixture.services,
nb.runner".

### Tests

`Auspex.Tests/PartsTests.cs`, new, on `smoke` and `TestRepo`
(`Run`, `EditJson`, `EditStage`, `Write`, `LoadExam`). Each: run once,
make the edit, `Bank.Select`, then undo it.

| edit | expect |
|---|---|
| the source of a fixture named by an axis value | that configuration's tries stale, `fixture.source`; the others current |
| a stage's `when` narrowed so a configuration loses a stage | that configuration stale, `stages`; one that kept its stages current |
| a stage added that applies in another configuration only | this configuration current (today: every try stale) |
| `chained` set | all stale, `chained` |
| an exam parameter's default | stale, `sets` |
| `nb.mounts` set | stale, `nb.mounts` |
| a file under a fixture's `services/` (on a copy of `evidence-harbor`, compiled, not run) | stale, `fixture.services` |
| a hook script; `program.nb`; `fixture.json`'s `image` | stale, by that part's name |
| a value's file | that configuration stale, `lays` |
| a stage's `about`; a check's script; `expect` | current |
| any of the above, undone | current again |
| two parts at once | both named |

And: the record is the same from two roots at different paths; a try
never begun is matched by its log entry's record; a published root
reads back current.

Adoption, on a bank made and then stripped of `met.json` and the
entry's `Met`: a pass writes the record with its `taken`; `list`
writes nothing; an edit to `services/` after adoption is stale; a
manifest whose `fixture.hash` is not today's is stale by
`fixture.source` straight away; a try whose earlier hashes moved stays
stale with the earlier reason.

Changed: `RunnerTests.Run_AfterAStageChanged_EveryTryIsStale_AndIsMadeAgain`
(`:145`) still holds, by `stages`; its message changes.

**Look at:** `auspex list` on a scratch copy of `smoke` after each of
the six edits of the learning's table, and on a machine that holds a
real bank of `code-change`. **It teaches:** whether the parts are the
right grain (a line a person understands and can act on), and whether
any fixture did change under paid tries.

---

## Slice 1: whether the setup held

**BUILT 2026-12-05** (1a, 1b; 1d spiked, nothing built). Both suites
green (Auspex.Tests 689 passed, 4 skipped; View 57). Decided while
building, to confirm:

- **The start is written into `met.json` once known**: bare, after the
  setup commit; through Harbor, before the try. The record's parts are
  never touched, and `Bank.Stale` ignores `start`.
- **The relay's host directory is read as a fixed word** in the compose
  file when the start through Harbor is hashed: it is the machine's
  (the user's runtime directory and the run's id), and every Harbor try
  that reaches this machine would otherwise have a start of its own.
- **A start's file is named by its hash with the colon made a dash**
  (`starts/git-<tree>.json`, `starts/sha256-<hash>.json`), so it is a
  file name on Windows too.
- **`starts/` sits beside the tries in `bank/<exam>/`**, as planned.
  Four tests and one viewer test counted every directory there as a
  try; they now count the ones with `stages/` (`TestRepo.TryDirs`).
  The viewer itself already skipped it. Anyone else's script that does
  the same will see one more directory.
- **A snapshot that git cannot make is a warning**, and the tries are
  made all the same.
- **The uncommitted sentence names the snapshot** ("…it is counted,
  and what it met is kept at refs/auspex/…"); with none it says, as
  before, that it cannot be made again as it was.
- **`Uncommitted.Refusal` is gone**, replaced by `Uncommitted.Said`, the
  line `run` prints as it goes on.
- **No version bump**, for the reason given under slice 0.

Not looked at: `list` on `exam-authoring` and `agent-onboarding`,
whose tries on this machine are none, so whether real setups make the
same workspace twice is still to learn from the first real run. 1d is
written up in `project/learnings/harbor.md`, "Harbor's regrade": it
works on podman at the pin and at 0.27.0, in a fifth of the time of
making the try, and the user decides whether `grade` takes it.

### 1a. The start, recorded and compared

**Today.** A bare try records `start_tree`, the git tree of the commit
after the files were laid and the setup hook ran
(`Checkout.CommitSetup`, `Run/Checkout.cs:34`; set at
`Run/Runner.cs:486`). A try through Harbor records nothing
(`RunAgentTry` and `RunAgentTask` never set it). Nothing reads it but
a test.

**Build.**

- **Through Harbor, the start is a content hash of the compiled
  `environment/`** of the try's task
  (`log/<id>/harbor/tasks/<configuration>/<exam>/environment`,
  `Tree.Hash`). It is what the image build is handed, not the image.
  Set on each stage's manifest as `start_tree`, and in `met.json` as
  `start`. Bare, `met.json` gets the same value the manifests have.
- **The files of a start, kept once:**
  `bank/<exam>/starts/<start>.json`, `start/1`: `{ schema, start,
  files: { "<path>": "<hash>" } }`. Bare, from `git ls-tree -r` of the
  setup commit. Through Harbor, each file under `environment/`. Written
  when no file of that name is there, so a configuration's tries share
  one. `Run/Build.cs` already makes this map for `build` (`Built.Files`,
  `:45`); the code moves to where both use it.
- **`Run/Starts.cs`, new.** `Starts.Of(root, exam, current)` gives,
  for each configuration whose current tries have more than one start,
  the starts with their tries and the paths on which they differ.
  `Starts.Between(a, b)` gives the paths added, changed and removed
  between two.
- **Said, as the uncommitted mark is** (its path through the code is
  the model: `Run/Uncommitted.cs:48`, `Verbs.cs:504`,
  `Report/Configurations.cs:62`, `:174`, `:329`):
  - `list` and `grade`: "sonnet: its 4 tries started from 2 workspaces
    (1 path differs: vendor/lock.json)";
  - the report: `stats.json` `started_differently`, a section of
    `summary.md`;
  - every comparison that reads those tries: a caution.
- **What differed between the sides.** In each cell of a comparison
  where each side has one start, `Starts.Between` them:
  `ComparedCell` and `CellAnswer` gain `start_differs` (`added`,
  `changed`, `removed`, each a list of paths, cut at fifty with the
  count). A side with several starts, or with none recorded, says so in
  its place. A bare side against one through Harbor is not compared:
  the two are different kinds of tree.
- **`Publish`** copies `starts/`.

**Not done here:** the viewer. `stats.json` and `answer/1` carry it;
showing it waits for slice 7.

**Tests,** `StartsTests.cs`: a try hook that writes a random number
into the workspace gives as many starts as tries, the path named; a
hook that writes a constant gives one; two configurations whose values
lay different files give `start_differs` with exactly those paths; a
try with no start reads "not recorded" and raises nothing;
`AxesHarborTests` compiles a task and gets a start that does not move
when compiled again in another root.

**Look at:** `list` on `exam-authoring` and `agent-onboarding`, whose
configuration hooks build Auspex at a pinned revision. **It teaches:**
whether real setups make the same workspace twice, and if not, whether
the paths that differ are noise (a timestamp in a build output) that
needs a way to be left out.

### 1b. The snapshot (the user, 2026-12-05: yes)

- **`Run/Snapshot.cs`, new.** Before a run makes anything, in a root
  that is a git repository: the files of the exam's directory, of each
  fixture it names and of the runner it names, as they are on disk,
  written as a commit whose parent is `HEAD`, under
  `refs/auspex/<exam>/<log id>`. Done with an index file of its own
  (`GIT_INDEX_FILE`), so the branch, the user's index and the working
  tree are not touched. An ignored file is added by force, since a
  hook can read it; `Tree.Litter` and a fixture's `source.exclude` are
  left out, as `Uncommitted.Files` leaves them (`Run/Uncommitted.cs`).
- **The log entry records it:** `snapshot: { ref, commit, tree }`.
- **`run` no longer refuses uncommitted files.** `--uncommitted` is
  accepted and does nothing, for one version, then goes. The list is
  still taken and recorded, the tries are still marked, and `publish`
  still leaves them out (the user, 2026-12-03): what changed is that
  they can be made again.
- **A root that is no repository** (the tests' temporary ones) gets no
  snapshot and no complaint.
- `exams-seen/` is still written: "Tries made before" reads it, and a
  published root has no repository.

**Tests,** `SnapshotTests.cs`, in a temporary repository: after a run
with an edited, unstaged fixture file, `git show <ref>:<path>` is the
edited file, `git status` and `HEAD` are what they were, and the
user's staged changes are still staged; an ignored file is in the
snapshot, `__pycache__` is not; two runs make two refs.

### 1c. `run --at <revision>`: not in this plan

Laying an exam out from a commit and making tries of it is small
(`GitFiles` does as much for a value's files). But a try made of the
exam as it was is, by slice 0, not a try of the exam as it is, so
`list`, `grade`, `report` and `compare` would leave it out. For
`--at` to be of use, those verbs need it too: the exam loaded from a
revision while the bank is read from the root. That is one definition
root and one bank root where the code has one root throughout
(`Exam.Load(root, …)`, `Layout`). **To be planned when it is wanted;**
1b is what makes it possible later, and is all that has to be done
now.

### 1d. Harbor's regrade: the spike, and nothing built

On `Auspex.Tests/exams/evidence-harbor`, on podman, by hand, for
nothing:

1. Make one try. Change a script check so its verdict would flip.
2. Compile the task as it is now. `harbor job regrade <job> -p <task>`
   at the pin (0.26.0), and again at the newest release.
3. Write down in `project/learnings/harbor.md`: whether it ran on
   podman; whether the fixture's services started beside the verifier;
   what it wrote and where; how long it took against making the try
   again; what it said when the new check read a file the try never
   collected.
4. On the way: whether `diff.patch` reaches the verifier without an
   `[[artifacts]]` entry of its own, and file the issue if it rides on
   the automatic collection Harbor's docs say will go.

Then the user decides whether `grade` takes it.

---

## Slice 2: looking

`auspex run <exam> --look`: a run made to be read.

**BUILT 2026-12-05.** Both suites green (Auspex.Tests 693 passed, 4
skipped; View 58). Decided while building, to confirm:

- **`Bank.Of` is the bank without looks**, and `Bank.All` has them. So
  every reader that was there (gaps, stale, the report, `compare`,
  `coverage`, predictions, adoption, `RefuseChangedValues`) leaves them
  out without being touched, and only `grade`, `friction`, `list`,
  `publish --looks` and the viewer's page ask for them.
- **A look of a configuration the exam does not carry** is refused as a
  plain run refuses it (`ForRun`), and a retired one likewise: "nothing
  stops it" is about the bank and git, not about what can be made.
- **A look made from uncommitted files is left out by `publish
  --looks`** as any try is: the snapshot is not in the published root.
- **`report` with only looks refuses as before, and says the looks are
  there** ("It has 1 look (mock/1), which a report never reads").
- **The exam page links "1 look"** beside the earlier attempts' link,
  from `stats.json` `looks`, so the viewer counts nothing itself.
- **Recorded, not filed** (the user, 2026-12-05: no generated issues
  for now): `diff.patch` reaches the verifier only through Harbor's
  automatic collection of `/logs/artifacts`, which our compile does not
  declare (slice 1d).

Looked at on `playground` in a scratch root, before any commit: the look
ran, graded (its `builds` and `tests-pass` errored on a machine with no
Node, as any try's would), `list` named it with its id, and `report`
refused, naming it. Not looked at in the viewer by hand; the viewer's
test opens its page and its stage.

**Build.**

- **`Program.cs`:** `--look`, a flag of `run`, parsed as
  `--uncommitted` is (`:114`).
- **`Verbs.Run`** (`Verbs.cs:49`): with `--look`, nothing stops (not
  uncommitted files, not `RefuseChangedValues`, and after slice 4 not
  the stop), and what is made is **one try of each configuration
  asked for**, whatever the bank holds, by `--value` or
  `--configuration`, or of every named configuration.
- **`LogEntry`** gains `Look` (`look: true`). A try's number is taken
  from its configuration's sequence like any other, so a number still
  names one try.
- **`Run/Bank.cs`:** `BankAttempt.Look` is its entry's. `BankSelection`
  gains `Looks`, apart from `Current` and `Stale`. A look is in
  neither, is never said to be stale, fills no gap (`Gaps`, `:126`)
  and is not a try `RefuseChangedValues` holds a name to.
- **Who reads them:**

  | verb | looks |
  |---|---|
  | `grade`, `friction` | graded and read, with the current tries |
  | `list` | counted on a line of their own, with their ids |
  | `report`, `compare`, `coverage`, `predict` | never |
  | `publish` | left out; `--looks` takes them, marked |

- **The report says they exist:** `stats.json` `looks` (how many, and
  of which configurations) and one line of `summary.md`.
- **The viewer:** `/{exam}/looks`, as `/{exam}/earlier` is made
  (`View/Server.cs:158`, `Pages.Held`, `ExamPage.EarlierLink`): the
  tries with their stages, each opening the stage's page. To check
  while building: that a stage's page opens for a try no configuration
  counts.
- **`docs/cli.md`** and `skills/auspex-exam`: when to look and when to
  measure.

**Tests,** `LookTests.cs`: a look with uncommitted files runs; it
makes one try though the exam wants four and has none; `run` after it
still makes four; `grade` grades it; `report`'s numbers are the same
with and without it; `compare` does not read it; a value changed
between a look and a run does not refuse the run; `publish` leaves it
out and `--looks` takes it.

**Look at:** a new exam run once with `--look` before anything is
committed, then read in the viewer. **It teaches:** whether one try a
configuration is the right amount, and whether "never counted" holds
up the first time a look turns out to be interesting.

---

## Slice 3: stages lined up

After slice 0 any change to a configuration's stages stales its tries,
by `stages`. This slice makes that true only of a chained exam. In any
other, each attempt is matched by its own stage, and a try may be
short of a stage or hold one the exam has dropped.

### The states

Worked out when read. Nothing is written into a try.

| state | when |
|---|---|
| current | the try has an attempt of a stage, and the exam has a stage that applies in the configuration with that hash |
| not asked | a stage applies in the configuration and the try has no attempt of it |
| orphaned | the try has an attempt whose stage hash is no stage of the exam that applies in the configuration |

A stage brought back as it was has its hash back, so its attempts are
current again. A stage reworded orphans the old attempts and leaves
every try not asked the new one.

### The code

- **`Run/Bank.cs`.**
  - `Bank.Stale`: where `chained` is false in the record and now, the
    `stages` part is not compared. Chained, as slice 0.
  - `BankAttempt.Orphaned`. `BankSelection` gains `Orphaned`, apart
    from `Current`, `Stale` and `Looks`; nothing downstream is handed
    one. (`Results.Collect`, `Report/Results.cs:35`, and
    `Grade.Attempts`, `Grade/Grade.cs:21`, look a stage up by id and
    throw when it is gone.)
  - **`Gaps` and `Missing` count whole tries.** Today both count by
    stage and `Missing` numbers by stage (`:126`, `:136`), which is
    right only while every stage has the same gap. A configuration
    lacks `tries` less the least number of current attempts any of its
    stages has; `Missing` gives that many tries, each with every stage
    that applies, numbered after every try of the configuration.
    `Standing` (`Run/Runner.cs:143`) prints from the same count and
    says why: "sonnet: 4 of 4 on 5 stages, 0 of 4 on error-handling;
    making 4".
  - **No back-fill** (the user, 2026-12-05, for now): `run` makes whole
    tries. Nothing in `run` can be narrowed to a stage.
- **`Report/Tries.cs`.**
  - `TryStage` gains what each stage contributed: `Flagged`,
    `ToolCalls`, `TokensIn`, `DurationMs`. The try's totals are their
    sums. (Today `DurationMs` sums every manifest of the try, `:122`,
    which would count an orphan.)
  - A stage with no attempt is `not_asked`: a result of its own, apart
    from `undecided` and `not_reached` (`:110`). It adds nothing to
    what was held and nothing to what it is of.
  - `TryRow.Of` is the try's own: the correctness checks of the stages
    it was asked. (Today it is one number a configuration, `:97`.)
  - `Tries.Over(row, stages)` gives a try's row over some of its
    stages, from its `TryStage`s. Nothing is read again.
- **`Report/Configurations.cs`, `Compare`** (`:122`). In each cell:
  - **the stages compared** are those every try of both sides was
    asked;
  - every number of the cell (held, flagged, tool calls, tokens, time)
    is over `Tries.Over(row, those)`;
  - `ComparedCell` gains `stages_compared` and `stages_not_compared`,
    the second with, for each stage, how many tries of each side have
    it;
  - no stage compared: the cell's state is `no_common_stage`, with the
    others (`:141`), and it is left out of what is pooled.
  - The table by stage (`Report/Answers.cs:204`) is as it is: each
    stage with each side's own tries of it.
- **`Report/Answers.cs`.** `CellAnswer` carries the two lists.
  `answer/1` keeps its number: fields are added, and where every try
  has every stage each number is what it was. `CoverageRow` gains, for
  a configuration, each stage with how many current tries have it.
- **`Report/Results.cs`.** A row for every stage of every current try,
  with `state`: `current`, `not_asked` (a row with no attempt behind
  it), and `orphaned` (from `BankSelection.Orphaned`, the last in the
  file and read by nothing in Auspex). This is the file an agent
  opens.
- **`grade` and `friction`** read current attempts, as now. `list` says
  how many attempts are orphaned and of which stages.
- **`ConfigurationRow.Made`** and the tries a prediction counts are
  tries with any current attempt.
- **The viewer, a first try** (slice 7 reworks it): on the
  configuration page a faint dot where a try was not asked a stage
  (`View/ConfigurationPage.cs:162`, a class of its own beside
  `sq-lost`); on the compare page the two strips in the header and the
  stages the numbers are over in the section's heading
  (`View/ComparePage.cs:40`, `:127`). Shown only where some try is
  short of a stage.

### To watch

"The stages every try of both sides was asked" lets one old try, made
when the exam had a single stage, cut a comparison down to that stage.
It is the rule that keeps every try and counts each over the same
stages. The other rule (the stages both sides have at all, and only
the tries that have every one of them) keeps the stages and drops
tries. Built as written; sign 4 above is this going wrong.

### Tests

`StagesTests.cs`, on `smoke` (four stages) and `StagedRunTests`'
chained exam.

| do | expect |
|---|---|
| run; add a stage; `list` | every try current, each not asked the new stage; `run` would make as many whole tries as `tries` |
| then `run` | the new tries have every stage; the old stages have twice the tries |
| run; remove a stage | its attempts orphaned, every try current, the report unmoved for the other stages |
| then put it back as it was | its attempts current again |
| put it back with another prompt | still orphaned; every try not asked the new one |
| any of these on a chained exam | every try stale, by `stages` |
| compare a configuration whose tries have stages 1 to 3 with one whose tries have 1 to 4 | `stages_compared` 1 to 3; each number equal to the same comparison made with stage 4 never added; stage 4 in `stages_not_compared` with both counts |
| compare two with no stage in common | `no_common_stage`, nothing pooled, no verdict |
| a try's totals after a stage is removed | less that stage's tool calls, tokens and time |
| `results.jsonl` | one row a stage a try, with the three states |

Changed: `RunnerTests.Run_AfterAStageChanged_EveryTryIsStale_AndIsMadeAgain`
becomes two, chained and not. `TriesTests`' and `AnswersTests`'
numbers do not move, since their tries are whole.

**Look at:** `tern-docs` with a seventh stage added, on the machine
that has its paid tries: `list`, the report, a comparison of two
`docs` values, the compare page. **It teaches:** whether "not asked"
reads as missing data to a person and to an agent, and what the stage
strip needs.

---

## Slice 4: the stop

Today a try that no longer matches is left out and `run` makes
another, saying nothing (issue 21). One case is refused instead: a
value's content changed under its name (`RefuseChangedValues`). This
slice makes one rule of the two.

### The rule

`run` and `publish` stop, before anything is made or written, when a
configuration they were asked for has tries that no longer match and
none that does. The second half is what lets work go on after the
author has answered: once a try of the thing as it is exists, the
earlier ones are history.

```
exams/tern-docs: 12 tries no longer match what the exam is now.

  fixture.source of tern-shop changed (3f9a1c20 then, 81bb02e7 now)
    docs=live,assistant=sonnet        4 tries
    docs=restructure,assistant=sonnet 4 tries
    docs=none,assistant=sonnet        4 tries

Which is it?
  a new thing      give it a new name and leave the old one as it was
  the same thing   auspex build tern-docs     finds out by measurement
                   auspex keep tern-docs --part fixture.source --reason "…"
  start over       auspex run tern-docs --start-over
```

- **Exit code 3,** for `run` and `publish`: stopped, and the author is
  asked. 1 stays a failure.
- `list`, `grade` and `report` print the first two blocks and go on.
- `run --look` never stops.
- A stage of an exam that is not chained never stops anything
  (slice 3).

### The same thing

`exams/<exam>/kept.json`, `kept/1`, committed with the exam and in no
hash, beside `retired.json`:

```json
{ "schema": "kept/1",
  "kept": [
    { "part": "fixture.source", "then": "sha256:3f9a…", "now": "sha256:81bb…",
      "by": "word", "reason": "a typo in the README", "date": "2026-12-06" } ] }
```

- **What an entry does:** for that part, a record that holds `then`
  matches an exam that holds `now`. Entries chain. An entry whose
  `now` is no longer what the exam holds does nothing, and `list`
  says so.
- **`Exam/Kept.cs`, new,** as `Exam/Retired.cs` is. `Bank.Stale` asks
  it before it calls a part moved.
- **On the author's word: `auspex keep <exam> --part <part> --reason
  "<text>"`,** a new verb. It writes an entry for each pair of values
  that part has between tries that no longer match and the exam.
  `--configuration` narrows it. `--json` answers as `keep/1`. Exit 0
  when it wrote, 1 when no try is stale by that part. A reason is
  required.
- **By measurement: `auspex build <exam>`.** For each configuration
  with tries that no longer match, it builds the starting workspace as
  it does now (`Run/Build.cs:155`) and writes entries with `by:
  "measurement"` when all of these hold:
  - every part that moved is one the start holds entirely: bare,
    `fixture.source` and `lays`; through Harbor, those and
    `fixture.services`;
  - every such try recorded a start (slice 1), and they are one;
  - the start built now is that one.

  Otherwise it says which of the three failed and writes nothing. The
  case it is for: files moved between a value and the fixture, or a
  pin moved into a parameter that lays the same tree.
- **It travels with the tries.** A comparison or a report that reads a
  try matched through an entry says so: by word, as a caution with the
  reason and the date; by measurement, as a line.
  `ConfigurationsFile` gains `kept`; `publish` copies `kept.json`.

### Start over

`run --start-over` makes the tries. The earlier ones stay where they
are and stay left out.

### What goes

`Runner.RefuseChangedValues` and its tests: a value changed under its
name is `who`, `sets` or `lays` moved, and stops like any part.

### Tests

`StopTests.cs`:

| do | expect |
|---|---|
| run; edit a hook; `run` | exit 3, the part and the count named, nothing made, no log entry |
| then `run --start-over` | the tries made; `run` again makes nothing and does not stop |
| run; edit a hook; `run --configuration` of another configuration whose tries match | runs |
| `keep --part hook.try.setup --reason` | `kept.json` has the pair; the tries are current; a comparison of them carries the reason |
| `keep` with no reason; with a part nothing is stale by | exit 1, nothing written |
| edit the hook again after keeping | stale again; the first entry "no longer applies" in `list` |
| move a value's files into the fixture, the laid tree the same; `build` | entries by measurement for `fixture.source` and `lays`; tries current |
| the same, with a hook edited too | `build` writes nothing and names `hook.try.setup` |
| the same, with tries that started from two workspaces | `build` writes nothing and says so |
| `publish` with tries that no longer match and none that does | exit 3 |
| a value's content changed under its name | stops by `lays`, in place of the earlier refusal |
| `run --look` in any of these | runs |

**Look at:** the next real edit to a fixture that has paid tries.
**It teaches:** whether the three answers are the ones an author
reaches for, and how often "the same thing" is said by word against
found by measurement. If it is nearly always by word, the stop is a
speed bump with a reason field, and that is worth knowing before
slice 6 leans on it.

---

## Not in this plan

- Scenarios, whole configurations, labels, the end of `live`
  (slices 5 and 6), and the rounds (slice 7).
- `run --at` (1c) and anything built on Harbor's regrade (1d).
- Back-fill of one stage.
- The viewer beyond the first try in slice 3 and the page of looks in
  slice 2.
- Taking `exams-seen/` away.

## Decided while writing this

Four are confirmed and say so. The other six are mine and still to
confirm.

1. **The record is a try's, in `met.json`,** and not in each stage's
   manifest, since every stage of a try shares it and a finished
   manifest is not rewritten for a try made before.
2. **A stage's id is in its hash.** So a stage renamed is another
   stage. The decision was "all of it, never by name alone"; this is
   the reading that needs nothing guessed about `{{stage}}`.
   **Confirmed (the user, 2026-12-05),** with what it is for: a new
   stage that only looks like a dead one must not bring the old
   attempts back without anyone saying so, and an author who wants a
   dead stage back must have a way to get it, which is to restore it
   word for word, id included.
3. **Small parts are kept as readable JSON,** so a line can say
   "model changed" and not two hashes.
4. **`--runner` on the command line is a condition of a run, not a
   part.** The runner the exam declares is a part.
5. **A try made before gets a record with what could not be checked
   named in it,** and is not made stale for having none.
6. **In a comparison, the stages compared are those every try of both
   sides was asked** ("To watch", slice 3). **Confirmed (the user,
   2026-12-05),** on one condition: how strong the comparison is must
   be plain wherever it is read, so the stages compared and the stages
   left out are said beside every answer, never only in the JSON.
7. **`keep` is a verb,** and `build` is what writes the entries found
   by measurement. **Confirmed (the user, 2026-12-05).**
8. **The stop is exit 3.** **Confirmed (the user, 2026-12-05).**
9. **`run --at` waits** (1c): the snapshot is built, the reading at a
   revision is not planned.
10. **`--uncommitted` does nothing for one version, then goes.** The
    mark and `publish` leaving such tries out stay.
