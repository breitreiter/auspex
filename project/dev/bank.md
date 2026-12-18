# The Bank, staleness and the Stop

Read before working on which Tries count and when they go Stale: `Run/Bank.cs`, `Run/Stop.cs`, `Exam/Kept.cs`,
`Exam/Parts.cs`, `Run/Starts.cs`, `Run/Build.cs`, `Run/Snapshot.cs`, `Run/Uncommitted.cs`, Practice, a
Configuration's hash. Moved out of the root `CLAUDE.md` on 2026-12-13; the root still holds
what applies everywhere.

- **Prose and names are edited without losing Tries** (2026-12-10, chunk 2 of the queue). A Check's `description`
  and `why` are out of `Standard.Hash`; a grade or a Prediction's pin made before then names `Standard.Earlier`, and
  every reader asks `Standard.Is` or `FileOf`, never compares a hash itself. A Markdown file at the top of an Exam's or
  a Fixture's directory is for people (`HarborCompile.ForPeople`): left out of `Outdated` and deleted from the compiled
  `tests/`, so no Check can be held to what it cannot read. A Configuration's `was` takes a plain earlier name
  (`Scenarios.Reader`, unless something is declared under it now), and `Layout.HarborJobTask` finds a task compiled
  under whatever the Configuration was called then by asking the same reader. Before that, a Try under a key from
  before whole Configurations lost its compiled task and every script Check went `outdated` on the next `grade`:
  `tern-docs`' 72 paid Attempts were one `grade` from it.
- **A configuration is declared data, and its hash is its identity.** The hash
  covers what it resolves to: who does the work, what it sets, its files by content
  in the order laid; not `from`, `note`, `why`, `labels` or `was`
  (`ConfigurationSet.HashOf`). Two that resolve to the same thing are refused.
  One whose content changed under the name that made tries stops `run`
  like any part that moved (`Stop`). Each stage's
  manifest records the exam, the configuration's key and hash
  (`configuration`), the stage with its own hash (`stage`: its id, prompt
  and answer sheet, `Parts.StageHash`), the try and `log`; the log entry
  keeps `exam_hash` (the definition itself is under `exams-seen/`, once per
  hash), each configuration it made tries of with what it resolved to
  and its record of parts (`met`), its stages, and the tries it set out to
  make, each with its id.
- **A try is matched by its record of parts** (slice 0 of
  `project/plans/whole-configurations-build.md`, 2026-12-05). `met.json` in
  the try's directory is written before its first stage, from the log
  entry's record for the configuration; a try never begun is matched by the
  entry's. Each part is a short JSON (`who`, `sets`, `limits`, …) or a hash
  of content, and a part that does not exist for the try has no key. Only
  what the agent meets is a part: never the standard, a reader's words or a
  run's conditions. The record must be the same on two machines, so nothing
  of the machine goes in (a tree by content or `git:<rev>`, a secret by its
  variable's name); `PartsTests` holds two roots to one record. Hooks that
  branch on `AUSPEX_CONFIGURATION`, or read a file that is not the hook, hide what
  they do from it. A try from before records (2026-12-05) with no `met.json` is stale,
  "made before parts were recorded": giving such a try a record
  (`Parts.AdoptOne`, 0.5 and 0.6) went with Axes, whose hashes it was held
  by. A record given then is still read, with what could not be checked
  named in it (`adopted.taken`); the 60 paid Tries of this machine
  (`tern-docs`, `agent-onboarding`) were given theirs on 2026-12-07.
- **Where a try started is measured, never met** (slice 1a of `whole-configurations-build.md`, 2026-12-05). Bare,
  a try's start is the git tree after the setup commit; through Harbor, `Starts.OfContext` of the compiled
  `environment/`, once per configuration per run. Both are `start_tree` in the manifests and `start` in `met.json`
  (written again once known), and no part of the record, so a start never stales a try. It is said, as the uncommitted
  mark is: `list`, `grade`, `stats.json` `started_differently`, a comparison's caution and its cells'
  `start_differs`. A bare start is never compared with one through Harbor.
- **A practice run ends by saying what to read** (2026-12-11; `Verbs.ReadFirst`): each Stage's tool calls, ending and
  last message, in the agent's words and with none of Auspex's.
- **Practice is read, never counted** (slice 2 of `whole-configurations-build.md`, 2026-12-05; called a look until
  2026-12-06, when the user had it made a property of a Try under a plainer word). `run --practice` makes one Practice
  Try of each configuration asked for (`Bank.Missing(practice: true)`), is never stopped (`Stop`, uncommitted files, a
  snapshot git cannot make), and marks its log entry `practice: true` (`BankAttempt.Practice`, which still reads an
  entry marked `look: true`). `Bank.Of` is the bank without Practice, so every reader of it (gaps, stale, the report,
  `compare`, `coverage`, predictions, adoption) never sees one; `Bank.All` has them and numbers new tries after them;
  `Bank.Practice` and `BankSelection.Practice` are them, and `BankSelection.Read` (current and Practice) is what
  `grade` reads. `list` names them, `stats.json` `practice` counts them, the viewer lists them at
  `/{exam}/practice` (`Measured.Practice`), and `publish --practice` takes them. Anything new that reads the bank
  picks `Bank.Of` unless it grades.
- **A try is whole or it is not counted** (slice 3 of `whole-configurations-build.md`, 2026-12-05; the user, after
  lining stages up across tries was gamed out and dropped). Where the stages are not chained (`Parts.Apart`), the
  `stages` part has moved only when the try lacks a stage as it is now (`Parts.Lacking`): the try is stale, "lacks
  stage E", and `StaleAttempt.Lacks` names the stages when nothing else moved, which is what a back-fill would find
  its tries by. Back-fill is not built (the plan's "Back-fill, later" says what it needs); `run` makes whole tries.
  A stage taken out, or narrowed away by its `when`, stales nothing: its attempts are `BankAttempt.Orphaned`,
  left out by `Bank.Of` as Practice Tries are, in `BankSelection.Orphaned`, and handed to nothing that grades or counts. A
  Practice Try is never stale, so its attempt is orphaned only when no stage of that id applies. `Bank.Missing` makes whole
  tries, numbered after every try of the configuration.
- **`run` and `publish` stop when no try of a configuration matches** (slice 4a of `whole-configurations-build.md`,
  2026-12-06). `Stop.Of` is the rule: a configuration asked for (for `publish`, each one named and not retired) with
  tries that are not lost, every one of them stale. It throws `AuspexStop`, which `Program` prints and turns into exit
  3; nothing is made, no log entry written. `run --start-over` passes it; `--practice` never meets it; `list` says when
  `run` will stop. `auspex keep <exam> --part <part> --reason` (`Verbs.Keeping`, `keep/1`) writes
  `exams/<exam>/kept.json` (`Exam/Kept.cs`, `kept/1`, in no hash, not asked to be committed, never outdating a compiled
  check): for a part, a record holding `then` matches an exam holding `now`, on the author's word. `Parts.Moved` and
  `Parts.Lacking` take the entries (`exam.Kept`), which chain (`Kept.Through`); on an exam that is not chained a
  `stages` entry is about one stage (`KeptEntry.Stage`, its two hashes), so a stage taken out later does not undo it.
  A try with no attempt of a stage asked now cannot be kept. Tries matched only through entries are `Kept.Of`: a line
  in `list`, `stats.json` `kept`, a section of `summary.md`, a caution on every comparison that reads them. An entry
  that leads to nothing the exam holds is `Kept.Idle`, said by `list`. So an attempt of a current try may hold a stage
  hash that is not today's, and `Bank.IsOrphaned` goes by the stage's id. An entry may name a `Configuration` (its key)
  and is then about that configuration's tries only (`Exam.KeptFor`, which every reader passes in place of `exam.Kept`):
  a measured entry always, a word given with `--configuration` or `--label`. The viewer says it on the Exam page (2026-12-12), with the report's other cautions.
- **`build` keeps by measurement** (slice 4b, 2026-12-06; `Build.Measure`, said by `Verbs.Measuring`). For each
  configuration with tries that no longer match: every part that moved must be one a start holds entirely
  (`fixture.source`, `lays`; through Harbor `fixture.services` too), every such try must have recorded a start and
  they must be one, and the start built now must be that one. Then the moved parts are kept with `by: "measurement"`;
  otherwise `SameStart.Why` says which failed, with the paths that differ, and nothing is written. Bare, the start is
  `Build.One`'s tree, refused when the exam declares a tree parameter (outside the checkout) or the fixture or a value
  supplies a file git ignores (a tree holds none). Through Harbor it is `Runner.HarborStart`: the task compiled as
  `run` compiles it (the route, nb's layer by its tag from `HarborRun.NbTag`, the relay's ports), nothing built or
  started. For this to be possible the fixture's hash is no longer in the compiled Dockerfile's first line or in the
  commit a checkout starts from, bare or in the image: only its id. A try through Harbor made before that has another
  start than one made after, which is said and stales nothing.
- **An exam's tries are its bank; `run` makes what is lacking.** The bank is
  every try every run of the exam set out to make (`Bank.Of`, which reads the
  log entries' lists, so a directory no entry lists is not seen). A try is
  current when every part of its record is today's, and stale otherwise
  (`Bank.Stale`, which names each part that moved). Per
  named configuration, missing is the exam's `tries` less its current
  tries that were not lost (`Bank.Missing`); a new try is numbered after
  every try of that configuration, and filed under an id of its own,
  `bank/<exam>/tries/<try id>/` (directly under `bank/<exam>/` for one made before 2026-12-06, read where it is:
  `Layout.Try`). Nothing is continued: a try whose run died, or
  that lost a stage, is made again whole by the next `run`, and its
  directory stays. `grade` and `report` read the current tries
  and list the stale ones; a new or changed check is a regrade of every
  current try, never a rerun, except a script check through Harbor, whose
  verdicts are graded again in Harbor's verifier by the next `grade` (`Run/Regrade.cs`), and are `outdated` only
  where that cannot be done.
- **A Try is taken out of the Bank by hand, and leaves a mark** (2026-12-18; the walk of 2026-12-17, finding 1).
  When a Try must leave (its agent printed a secret, say), its directory is moved out whole and an empty one put back
  holding `withdrawn.json` (`withdrawn/1`: `reason`, `since`). Its Log Entry still names it, so without the mark the Bank
  would read it as lost, count it and link a page that is not there. `Bank.All` leaves a withdrawn Try out, so nothing
  that reads the Bank sees it; `Bank.Withdrawn` lists them for `list` and for `run`, which numbers new Tries after them so
  that a number names one Try if one is brought back. There is no verb: delete the mark and move the Try back to
  restore it. This machine's archive is `/srv/aiwork/proctor-private/bank-archive/`.
- **What a try meets is kept, and marked when it was not committed** (the user, 2026-12-03; the snapshot, slice 1b of
  `whole-configurations-build.md`, 2026-12-05). `Runner.Start` takes `Snapshot.Take` before anything is made and
  the log entry records it (`snapshot`); a root that is no repository (the tests' temp roots) gets none and no word. A snapshot
  git cannot make stops the run when files are uncommitted, since nothing can make that copy afterwards (the user,
  2026-12-06), and is a warning when all is committed.
  `run` no longer refuses: `Verbs.Run` prints `Uncommitted.Said` for the files of the exam's directory or of a
  fixture's not in git's HEAD as they are (`Uncommitted.Files`), and `--uncommitted` does nothing for one version.
  `Runner.Run` records the list it is handed in the log entry (`uncommitted`). The files Auspex writes beside an exam
  (`combinations.json`, `retired.json`, `predictions/`), a fixture's `source.exclude` directories and `Tree.Litter`
  are not asked for; an ignored file is, since a hook can read it. A try of such a run is counted and marked: `list`,
  the report (`stats.json` `uncommitted`, a section of `summary.md`) and every comparison's cautions carry
  `UncommittedTries.Sentence`, which names the snapshot's ref when there is one, and `publish` leaves the try out,
  says so first and publishes the rest (`left_out`). An entry from before 2026-12-04 has no list and is read as
  committed. The viewer says it on the Exam page (2026-12-12), not on a Try's own. `exams-seen/` is still written: adoption reads it, and a
  published root has no repository.
