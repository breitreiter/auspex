# The report and its statistics

Read before working on a number, a comparison or a sentence the report, `compare` or `coverage` gives: `Report/`,
`stats.json`, `answer/6`, the Analysis. The rules behind them are `project/learnings/blood-rules/statistics.md`. Moved out of the root `CLAUDE.md` on 2026-12-13; the root still holds
what applies everywhere.

- **Quality Checks held is the second measure** (step 1 of `project/plans/friction-to-checks.md`, 2026-12-12; the user
  chose the sum as well as each Check): per Try, the quality Checks it held of those asked and answered
  (`TryRow.QualityHeld`, `QualityAsked`; `Standard.QualityIn` says which apply), compared in `Configurations.Compare`
  as `Quality` on a cell and on `Pooled`, more being better. It makes no verdict, and nothing may join it with
  correctness into one number. An `error`, `needs-judge` or `outdated` quality Check is one fewer asked and never
  takes a Try out. Where every counted Try on both sides passed, the comparison's sentence says correctness does not
  tell them apart, says how many Tries saw no failure and what so few still allow (`Configurations.NoFailureSeen`:
  1 − 0.05^(1/n) of the side with fewer, as "about 1 time in k"; none seen is never "never"), and reads quality.
  **Tries that passed leads** (`project/plans/correctness-as-a-gate.md`, the user, 2026-12-19): every other comparison
  sentence opens with each side's Tries that passed (`Passing`), before the tested measure, which is still
  correctness Checks held; the viewer's Exam page has the column in one Scenario as across them. A Prediction's metric `quality_held`. The viewer shows it only where a quality Check is asked (`ExamPage.ColumnsFor`).
- **A comparison is two Configurations, read Scenario by Scenario.**
  Nothing is Live and there is no mark, file or verb for it. `Configurations.Compare` is the one place a Configuration is
  compared with another, by name: try against try by Mann–Whitney on the correctness
  checks held, the quality checks held and each cost, in each Scenario and
  across them by van Elteren, always where more than one was compared, whichever way each points (rule 1 of
  `project/plans/reading-across-scenarios.md`, 2026-12-13). A measure read across them carries the tally of pairings
  and `Pointing`, how many Scenarios point each way; the verdict is `reverses` only where one Scenario is confirmed
  better on checks held and another confirmed worse. Why a reading could confirm nothing ("this many tries" or "tries
  this much alike") is whether the counts alone could (`tooFew` in `Compare`), never a guess from 0 and 0. The report compares each Configuration with the Exam's baseline;
  `compare --label` is a list of such answers with no number across them. The report, `compare` and the viewer read that; nothing else
  compares. Fewer than 4 tries a side (or 3 against 5) can never confirm
  (`Tries.MinP` of two counts), and `run` says so. Once there are tries, what
  they could confirm is read from their values, ties as they are (`Tries.MinP`
  of two lists, carried as `Measure.Floor`, which is in no file): near the
  ceiling most tries hold the same checks, and four against four may be able
  to reach no p under 0.05 however they fall. "Cannot confirm" in the report,
  a prediction's outcome and `compare`'s `power` and cells go by that.
- **A measure carries one word, its assessment** (the user, 2026-12-09; `Measure.Assessment`, written with every
  Measure in `answer/6` and `configurations/7`): `better` or `worse` when confirmed, `leans_better` or `leans_worse`
  when not confirmed and one side is ahead by at least half of all pairings (`Measure.Lean`, Auspex's own threshold),
  `unclear` otherwise. It is read from the pairings the p is read from, so a page shows the word and each side's
  median and no percentage (`change` stays in the files and can point the other way). A lean decides nothing: a
  Prediction's outcome goes by confirmed alone. A sixth word since `answer/4` (2026-12-11): `too_few`, for a
  measure with no lean whose Tries could have confirmed nothing however they fell (`Measure.Floor`, which is in no
  file, so a `Measure` built without it reads `too_few`: build one through `Tries.Compare` or `Stratified`).
  **No difference seen is never "the same"** (the same day, rule 10 of `project/learnings/blood-rules/statistics.md`):
  a balanced measure's `direction` is `no_difference` (`Measure.NoDifference`), and so are the verdict and a
  Prediction's outcome; a Prediction of `same` can be contradicted and is never supported, since equivalence needs
  a margin these counts cannot meet. `ConfigurationTries.FailedIntegrity` is integrity's own count, over the
  Tries graded, said in the summary and as a comparison's caution.
  **A comparison's tests are a fixed four** (rule 3 of `project/plans/reading-across-scenarios.md`, 2026-12-13):
  correctness Checks held, quality Checks held, tool calls, tokens, each at 0.05, read across the Scenarios or in the
  one. Time is not compared (`Duration` is gone from cells, `Pooled` and pins; `TryRow.DurationMs` stays for a Try's
  page). The verdict is checks held alone; `Finding` and `findings` are the other three where confirmed, and
  `Differences` counts the four. **Among several Scenarios a cell describes** (rule 2): `Compare` marks its measures
  `Measure.Among` (`Describing()`) after the verdict has read each cell's own test for `reverses`, and `p`,
  `confirmed` and `assessment` are then absent from the files (`PSaid`, `ConfirmedSaid`, `Assessment` null).
  **A Check is counts** (`CheckCompared`: held of asked on each side, `more_often`, `less_often` or `as_often`, sorted
  by `Gap`), in each cell and over the Scenarios (`Comparison.ByCheck`, with `CountPointing`); a Stage is tallies
  (`StageCompared`). Nothing tests a Check or a Stage, so an author cannot grow the family. `PassedTries` counts the
  Tries that passed, per cell and read as one; `Measure.Medians` and `OtherMedians` are each Scenario's typical Try
  read across; `Measure.TooFewBecause` says why `too_few` (`CountsFloor`: the counts alone could confirm nothing).
  **A comparison counts only the Checks both sides are asked** (the user, 2026-12-13): `Configurations.Common` is
  what a Scenario's two units are both asked, as "stage/check"; a Try keeps the ones it held (`TryRow.Holds`,
  `QualityHolds`) so `HeldOn`, `PassedOn` and `QualityOn` recount it, in a cell, read as one and in a Prediction's
  outcome. A Configuration's own row counts everything asked of it. A check asked of one side alone is a `one_side`
  caution.
  **A caution is a fact and a sentence** (`Report/Cautions.cs`, rule 5): `Caution` has a kind, a short `Fact` for a
  page's header, the whole `Sentence` and an `Address`; `Cautions.Merged` makes one a kind, its fact holding at any
  count ("24 tries · 2 configurations in 3 scenarios", "5 checks added"). A comparison's `cautions` and the report's
  (`ConfigurationsFile.Cautions`) are these; the viewer shows the fact and never the sentence. A kind whose reason is the same for every unit
  (an agent error's explanation, a kept entry's quote) gives each caution `Each` and `Why`, and the merged sentence lists
  what each is about and says the reason once (the walk of 2026-12-17, finding 9); any other kind joins its sentences.
  `stats.json` sums each
  Configuration by name over its Scenarios (`totals`) and counts the Bank's Stale Tries (`stale_tries`): counts the
  agreed pages show, computed here so the viewer computes none.
- **Every id in the report carries a sentence.** `description` is the one
  key in a check spec that is not a check (`Checks.Description`); a script
  check must declare one, a built-in derives one from its fields
  (`Checks.Describe`). An exam's `description`, a stage's `about`, and a configuration's `note` and `why` travel in `stats.json`; a stage
  falls back to the first prompt line (`Exam.Describe`). `grade` writes each
  check's description, `why` and script path into every verdict.
- **A correctness check that errored takes its try out of every number, and is flagged** (the user, 2026-12-10;
  until then an `error` made the stage wrong). The try is not counted by the one rule every reader already has:
  `TryRow.Invalid`, which is now why a try is not counted, an integrity check failed or a correctness check errored
  ("<stage>: <check> errored and decided nothing"). So nothing new filters tries. `Errored.Of` (`Report/Errored.cs`)
  names each such check with its tries and first reason, and its sentence is printed by `grade`, `list` and `run`
  (before any try is made), is `errored_checks` in `stats.json` and a section of `summary.md`, and is a caution on
  every comparison that reads the configurations concerned. The try still counts toward `tries` wanted, so `run` makes
  no more of them into the same fault. A stage with a `fail` beside the error is wrong, and its try is counted unless
  another stage is undecided by an error. `needs-judge` and `outdated` are as before: the stage is undecided and the
  try stays counted, holding one check fewer. Beside it, `AgentErrorTries` (`Report/AgentErrors.cs`): tries a vendor's
  agent ended with `agent_error`, which can be its endpoint failing mid-work, are counted and said (`agent_errors`,
  a section, a caution), never excluded.
- **Reports are stamped and kept.** `report <exam>` writes
  `reports/<exam>/explore/`; one already there is moved into a directory
  named by its build time beside it. `stats.json` `built_from` is the
  stamp (`Stamp.Of`), which also says when one configuration's tries came from runs under different conditions.
- **An Analysis is someone's, and nothing a Try meets** (`project/plans/analysis.md`, 2026-12-10; decision 17 of
  `axes.md` cut "your agent's analysis" from the exam's page, and the user brought it back under these conditions).
  `analysis.md` is the agent's and `analysis.json` is written by `auspex analysis --stamp` and nothing else. Both are
  named in `Layout`, left out by `HarborCompile.ExamDefinition` (so neither outdates a verdict) and by
  `Uncommitted.Files`, and deleted from the copy of the exam compiled into a task's `tests/` (as a Prediction's JSON is, 2026-12-10), since one may say what is
  planted; the exam's hash and `Parts` read a named list of files and never saw them. Anything new that walks an exam's
  directory leaves the two out likewise. No page says an agent's words as Auspex's, nor puts Auspex's words in an agent's: the viewer shows, beside the heading, that it
  is a summary of the findings in its writer's words and who wrote it and when, then the Markdown, and nothing else (the user, 2026-12-13). What moved is read from the
  stamp's pins (`Analysis.Moved`), never declared by the writer, and is for the writer only: `auspex analysis` and
  `list` say it, the viewer never does. A citation is a viewer
  address and nothing else, so a new kind of thing to cite is first a page with an address. `publish` carries both
  files unedited. The lead (before the first heading) is refused over 60 words; the whole is a warning over 500.
