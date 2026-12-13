# History and the old words

Read before writing a refusal, a porting note, or code that reads Tries or files made by an earlier version: what
each old word and field became, and what is refused for it. Moved out of the root `CLAUDE.md` on 2026-12-13; the root still holds
what applies everywhere.

## Vocabulary, as it changed

**Axis, Value and Live are old words** (slice 6 of whole configurations,
2026-12-07), like variant, suite, arm and batch before them. An Exam is
Stages (grouped into Scenarios) and Configurations, each whole. `axes`,
`exclude`, `live`, `{{axis.<name>}}`, `--value` and `--within` are refused
with what each becomes, since 0.4 to 0.6 were public; `AUSPEX_AXIS_*` is
not set. A Try filed under a key of that time (`docs=none,assistant=sonnet`)
is read as the Configuration that lists the key under `was`
(`Scenarios.Reader`). Nothing is Live: what a Configuration is compared
with is the Exam's baseline (the root `CLAUDE.md`), or the second name given.

**There is one shape** (slice 7 of `axes-build.md`, 2026-11-27). Tasks as files, variants, bundles, `live.json`, `--variant`,
`--tasks`, `auspex live`, the continuation of an interrupted run, and the
report of variants side by side went then; `Exam.Load` refuses the earlier
shape and says what each part becomes, and `docs/porting-from-suites.md` is
the map. "Variant" is an old word now, like suite, arm and batch before it.

**A refusal is written for someone coming from `master`** (proctor 0.3:
suites, arms, tasks as files, `hooks.arm` and `hooks.sample`, `grading.pass`,
`{{arm}}`, `{{sample}}`, `{{task}}`, `--arm`, `baseline`, `resume`), who is
everyone outside this branch. A form that only ever existed on this branch
(`variants/`, `hooks.variant`, `--variant`, `auspex live`) gets none.

**The names kept for the rename are gone** (2026-11-28, layer 1 of stage 2 in
`project/plans/rename-to-auspex.md`). In `manifest.json`, `entry.json`,
`results.jsonl`, `stats.json` and `friction.json` (`friction/4`) a
configuration's name is `configuration` and a stage is `stage`; a manifest's
`place` is the stage's place in its try;
a log entry's `stage_hashes` is each stage it ran with its own hash (the job's hash in an entry from before 2026-12-05).
`AUSPEX_STAGE`, `AUSPEX_STAGE_JSON` and `{{stage}}` hold a stage. In code a
stage is a `StageDef` (`Exam.Stages`) and one stage of one try a
`BankAttempt`. Nothing reads the earlier field names: no compatibility layer
is kept for tries made on this branch (the user, 2026-11-28), since everyone
else is on `master`. A try's number among its configuration's is `try_number` in those files,
`AUSPEX_TRY_NUMBER` and `{{try_number}}` (`try` in a manifest was already
the try's id), and how many tries an exam wants of each named configuration
is `tries` in `exam.json`; `stats.json` still calls a try's number `n`. Who does the work in a
configuration is an `Assistant` (`ConfigurationSet.AssistantOf`), whose `Id`
is the unit's key: the Configuration in one Scenario.

**The project was proctor until 2026-11-28** (stage 2 of the same plan, whose
"Done" section says what each layer did). The code is `namespace Auspex` and
builds `auspex.dll` (the viewer, which alone held the name before, is
`Auspex.View` and `auspex-view.dll`); every variable is `AUSPEX_*`; the
machine's files are `exams/auspex.json`, `.auspex/` and `~/.config/auspex/env`;
containers and images are `auspex-…`; the skills are `skills/auspex-exam` and
`skills/auspex-answers`; messages and docs use the new name. **Its casing**
(the user, 2026-11-29): in running text it is Auspex, a proper noun; it is
lowercase "auspex" only in the logo lockup beside the mark, and wherever it
is literal (a command, a path, a URL, a file name, an identifier). The CLI's
own messages still say auspex in lowercase. No old name is read:
a `PROCTOR_` variable, `exams/proctor.json` or `~/.config/proctor/env` left
in place is refused with its new name. The repository on GitHub and this
directory took the name the same day; GitHub redirects the old URL. `exam-authoring`,
the last Exam that still said proctor, was retired on 2026-12-11 (below).
`agent-onboarding` was pinned again on
2026-11-28, at a revision after the rename, and says Auspex. Records keep the
old name: `project/archive/`, `project/learnings/`, `project/view/`, most of
`project/plans/`, past CHANGELOG entries, captured fixtures and the
published reports. "proctor 0.3" is what `master` was before the merge.

**Attempts made by an earlier version** (log entries with no stages, no try
ids, or the earlier field names, `LogEntry.Earlier`) stay on disk and are read by nothing: `Bank.Entries`
skips them, `list` counts them (`Bank.Earlier`), and the viewer lists them
at `/{exam}/earlier` so their transcripts can still be opened. `tern-docs`
has 72 paid tries in the bank of this machine: a change under
`exams/tern-docs/` or `fixtures/tern-shop/` beyond a definition file or a
README outdates or stales them.

**The freeze** of `project/plans/bank.md` was closed on 2026-12-11 as met by the Stop
(`project/todo.md`). Its back-fill, a new or
changed script Check graded over Tries already made through Harbor, is
`Run/Regrade.cs` (2026-12-11).

## Conventions

- **`exam-authoring` is retired, and an Exam about Auspex grades with the Auspex it shows** (the user, 2026-12-11).
  It graded what an agent wrote with the host's build, whatever the checkout last built, so every commit could move
  verdicts with no hash moving; it pinned docs from before the rename, and had no current Tries. Its directory and
  `fixtures/authoring-*` were deleted (the last commit that holds them is `e934212`); its 36 Attempts by an earlier
  version stay in `bank/exam-authoring/`, read by nothing. A better one is to be built fresh
  (`project/todo.md`, "An Exam on writing Exams, built fresh"). `agent-onboarding` has the shape to copy: Auspex at a
  pinned revision is built inside the Fixture's image and the Checks call that `auspex` in Harbor's verifier, so the
  host's build never grades and a regrade rebuilds from the same pin.
- **The earlier words are no longer gated** (the user, 2026-11-28). `project/gate/old-words.sh` searched every
  tracked file for them until then, and kept the two models from being mixed while both were in the code. After
  slice 7 a review found none left as a concept, and the gate was bending ordinary sentences, so it was removed
  (it is in git history). The vocabulary table in the root `CLAUDE.md` is the rule: for the things it names, use its words. Sample,
  batch, suite and the like are plain English wherever they mean something else, and a comparison's `cell` (one
  Scenario of a comparison, `answer/4`) is its own word.
