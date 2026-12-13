# Grading, Checks and judges

Read before working on how a Stage is graded: `Grade/`, `Friction/`, `Exam/Judges.cs`, a Check spec, a role's list,
a judge, a window, a verdict file. Moved out of the root `CLAUDE.md` on 2026-12-13; the root still holds
what applies everywhere.

- **Grading writes beside the evidence.** `checks.json`, a model check's
  `verdicts/`, and `grades/` are the only files the grader adds to a stage's
  attempt. `report` and the viewer read the grade under the standard as
  it is now (`Standard.Read`, `grades/<standard>.json`), never `checks.json`,
  which is the last grade's output on the machine that graded.
- **A grade names its standard, and an earlier grade is kept.** Every `grade` writes `checks.json` (the verdicts as they
  are now) and `grades/<standard>.json` in the attempt: the same verdicts with the standard's hash (`Standard.Hash`),
  the exam's hash and the time. Graded again under the same checks, that file is replaced; under changed checks,
  another is added beside it. A try with no grade under the checks as they are now is **not yet
  graded**: it is left out of the report's numbers (`ConfigurationRow.NotGraded`, state `not_graded`), counted in
  `coverage`, and a `compare` that would read it is refused, so both sides of a comparison are always under one
  standard. `grade --label` or `--configuration` grades part of an exam and leaves the rest so. A check may carry
  `"when": "configuration = <name>"` or `"scenario = <id>"` (with `!=` and `and`): where it does not hold, the verdict is
  `not-applicable`, no script runs and no judge is asked, the check decides nothing there
  (`Standard.PassIn`), and it counts toward nothing. `Standard.Moves` compares the current grade with the earlier ones
  kept: a check narrowed away from where it had been decided, one added after the first grade, one removed. Each is
  a sentence in `grade`'s output, in the report ("The standard moved") and in every comparison that reads the tries
  concerned, because a number can move with nothing re-run. Before a judged grade asks anything, `Grade.Cost` counts
  what it would ask of each judge and what is already on file (`JudgeClient.Counting`).
- **Friction is beside grading, not in it, and `grade` runs its rules.** The rules write
  `friction.json` in an attempt and read only `trajectory.json` and the
  exam's `surface`; no check or verdict reads either, but the report does: flagged steps are half of every
  comparison, so `grade` runs the rules wherever the file is missing or was written under another `RulesVersion` or
  surface (`Friction.Rules`; it was a verb of its own until 2026-12-01, and an agent that skipped it as optional got
  a report with every flagged-steps column "not read"). A file a reader added points to is never rewritten by
  `grade`; it says to run `auspex friction --reader` again. `auspex friction` reads every stage again. The rules
  have their own version (`Friction.RulesVersion`, in every file and
  every point), bumped whenever a rule changes what it flags. They were
  ported from a Python trial in the viewer's old repository (`project/trials/friction.py` there;
  the contract is `project/view/friction-contract.md` here) and held to
  identical output on 702 trajectories when ported; a rule change is made in one
  place now, here. The rules call no model. `--reader <judge>` adds the
  reader stage (`FrictionReader`): one chat call per attempt through
  `JudgeClient`, so throttling and the test fakes are the judges'. It
  picks from five labels and must quote the call; a point is written
  only when the call exists, the label is in the list and the quote is
  in that call, and its reason is a note, never a count. What was sent
  and answered is `friction-reading.<judge>.<hash>.json` in the attempt,
  the cache and the record; `--rejudge` asks again. `Instructions` is
  the wording the measurements were made with, pinned by hash in
  `FrictionReaderTests`: change it knowingly, and measure again.
- **A check has one of four roles, by the list that names it** (the user, 2026-11-26; `Roles`, `Exam.RoleOf`). In
  `grading.correctness` it says whether the stage was completed as intended: together those decide right or wrong, and
  none may ask a model (a `judge` or `decide` check there is refused). In `grading.integrity` it decides whether the
  try counts (a `fail` in any stage excludes the try with its reason, `error` never does). In `grading.quality` it is
  something preferred and not required: reported, deciding nothing. In no list it is an observation, counted with no
  preferred answer. A name in two lists is a problem, and `grading.pass` and `grading.validity`, the first two lists'
  earlier names, are refused with the new one. The role is in `stats.json` (`stages[].checks`, name to role) for the viewer.
- **A check is declared at one of three levels, and a stage carries the
  union.** The exam's `grading.checks` reach every stage; a fixture's
  `checks` reach every stage run on it; a stage's own `checks` reach that stage
  (`Exam.ChecksFor`, exam then fixture then stage). A name at two levels is
  a problem. A check in a role's list that the exam does not declare has the role where it is asked
  (2026-12-11; until then it had to reach every stage): `Exam.CorrectnessFor` already read only what a stage carries. A stage's scripts
  resolve against the exam directory. A check's rate is over the times it
  was asked, so a stage-only check reports over one stage.
- **An undecided stage is a third outcome.** `Grade.Pass` is `bool?`:
  false when a correctness check failed; null when nothing
  failed but a check is `needs-judge`, `outdated`, `error` or missing. A check that
  cannot decide is the check's weakness, not the configuration's: the try's
  stage reads `undecided` in the report (`Tries.cs`), never wrong.
- **The judge is Auspex's own client, never nb.** `decide` posts to a
  `systemone` endpoint (the System One request, its `model` sent when the
  judge names one; Jev on OpenRouter's `/alpha/decisions` through a local
  gateway today; the wire format is the seam, not the vendor). Its answer
  is read unwrapped, `{model, answers, usage}`, as
  `Auspex.Tests/fixtures/openrouter-decisions.json` captured it, and its
  POST is hand-rolled on purpose: Microsoft.Extensions.AI has no decision
  abstraction and no .NET System One client is worth the dependency.
  `judge` goes through
  Microsoft.Extensions.AI's `IChatClient` over an OpenAI-dialect endpoint,
  so a provider change is a config line. Both are `Verdict`s like any
  check. The question is the exam's (the check spec), the endpoint is the
  machine's (`auspex.json` `judges`), and the key and endpoint are
  resolved at grade time only (`${VAR}` in both), so `list` and `run`
  need no key. Verdict files and the report keep the endpoint as written,
  so neither names the machine that graded. `Exam.Load` resolves each
  model check's judge when handed the config's judges; the test helper
  passes none, and `grade` resolves again itself.
- **A model check sees a window, never the transcript.** A change to what a window renders (`Window.Text`, `Cut`)
  changes the request, so every verdict over that window is asked again, on paid judges: the `tool_calls` cut became
  start-and-end on 2026-12-11 with that known. The fuller answer, deferred by the user the same day: give the judge
  tools to look around in the Try, not a block of text. `Window.Known`
  is the whole vocabulary; an empty part or a total over the judge's
  `max_window` is `error` before any call, because a decider answers an
  empty or cut state confidently. The configuration, the model's name and the try's number are
  in no window and no prompt.
- **`verdicts/<check>.<judge>.<hash>.json` is the cache and the record.**
  The hash covers the compiled request, the model, the threshold and the
  expectation; `grade` reuses a file that exists, unless its verdict is
  `error` (an endpoint that did not answer is retried), and `--rejudge`
  reuses nothing.
  The file keeps the request (key redacted), every response, each vote
  as read with why it was discarded, the reasoning, usage and the verdict.
  Deterministic checks are always recomputed. `--judge a=b` is a
  comparison pass: only the checks whose declared judge is `a` are
  evaluated, by `b`, into `b`'s files marked `applied: false`, and the log
  prints both verdicts per attempt; `checks.json` is never written. A model check's verdict names its judge (`Verdict.By`: name, kind,
  model, endpoint as written), so the grade carries it, and the report's
  judge rows are counted from the grades under the current standard
  (`Judge.Uses`), never from `verdicts/`: a published root, which has no
  verdict files, names the same judges. A comparison pass writes no grade,
  so its judge is not counted. Changing `with` in the exam and grading
  plain is how `b` becomes the applied judge, and a plain grade that reuses
  `b`'s file marks it applied.
- **A throttled judge is stopped for the pass, not retried per vote.**
  Every judge request goes through `JudgeClient.Send`: a refusal that
  `Throttle.Of` recognises (429, 503 or 529, or a rate-limit phrase in the
  body, as nb's `RateLimitRetry` reads one) is retried three times at 2, 4
  and 8 s or its `Retry-After`; a `Retry-After` over a minute, or a fourth
  refusal, stops that judge, and every later check on it is `error` with
  the endpoint's own words and no request. Nothing is lost, since the next
  `grade` asks an `error` again. The OpenAI SDK's retries are off
  (`ClientRetryPolicy(0)`), or each request is four underneath.
- **A Check names a kind of tool through one table, and asks no agent** (2026-12-11). `tool_args` takes `kind` in
  place of `name`: `Ingest.KindOf` is `Ingest.Kinds` read by tool name across every agent, so a tool's name must mean
  one kind whichever agent has it (`ChecksTests.AToolName_IsOneKind_WhicheverAgentHasIt`); a new tool in `Kinds` that
  clashes fails there. `pattern` is held to every string among a call's arguments, since agents name arguments
  differently; `result` to the result with the call's own id. Only `tool_args` takes a kind: `tools_used`,
  `tools_used_any` and `tool_sequence` still name tools. `min` and `max` (2026-12-13, step 2 of
  `project/plans/friction-to-checks.md`) make it a count of the calls that match everything named, passing with none
  when `max` allows; without them it is evaluated as before, so no verdict of a Check already written moves.
- **A judge's evidence is verified, its reasoning discarded.** A quote of a `diff` part is also held to each side of
  the diff with its markers cut (`Judge.Side`, 2026-12-11), apart, so none joins old code to new; the viewer's
  `Quote.Find` does not know that form, so such a quote is not marked on the page. Every quote
  must be a substring of the window with all whitespace removed from both,
  against the window as written or with its JSON string escapes undone
  (a judge quotes JSON compacted and unescaped); a vote with
  an unverifiable quote, no quote on a yes/no, or no JSON block is
  discarded but stays in the file. Fewer than two usable votes (one when
  `votes` is 1) is `error`; unanimous decides; a split or an `unknown`
  is `needs-judge`. The reason string is `yes 3/3 — "first quote"` (on a
  fail, `no 3/3, expected yes — "…"`; a `decide` likewise says
  `, expected <answer>` whenever its label is not it), so the
  matrix tooltip shows evidence without opening the attempt.
- **Calibration is not Auspex's job.** Whether a judge, a threshold or a
  rubric can be trusted is measured outside Auspex, by whoever chooses it;
  Auspex records which judge, model and prompt hash graded an attempt (the
  report's reproducibility section) and carries no kappa. The bench that
  measured the first decider (`project/plans/jev-trial.md`, September 2026)
  was moved out of this repository on 2026-11-28.
- **Check values from the stage.** A built-in field whose value is
  `"@expect"` reads `expect.<check name>.<field>` from the stage, then
  `expect.<field>`; a stage with neither yields `error`, never "does not
  apply", since a stage that wants to opt out declares its own checks. A
  model check's `expect: "@expect"` reads `expect.<check name>`, which is
  the expectation itself or `{ask, expect}`; `ask: "@expect"` reads the
  `ask` from there, so a shared `correct` check carries a per-stage rubric,
  and the verdict hash makes it a per-stage verdict file.
- **A reader's points are leads, never a measure** (the user, 2026-12-12; `friction/4`). `summary.flagged_steps` is
  the rules' points alone, written so by `FrictionReader.Add` and read so by `Tries.ReadFriction`, which leaves a
  model's points out of the rollup too (and out of a `friction/3` file that summed them). The `reader` block, written
  even for an empty answer, is how a Try that was read is told from one that was not. What a reader or an agent finds
  becomes a Check, an observation first, and the Check's `why` says where it was seen: one line of the Analysis's
  Markdown (`Analysis.Inline`, `Analysis.WhyLinks`, which `grade` prints), links as viewer addresses. Decided against,
  the same day: a note on a Try, a findings file, an `examples` field on a Check.
- **A Check reads the record or the world, and only the first is tuned after the Tries** (the user, 2026-12-12). The
  record is what a Try kept: the trajectory, each Stage's diff, a service's evidence. Every built-in and model Check
  reads it, and so does a script that says `"reads": "record"` (`Checks.OfRecord`): it runs on the host over the
  Attempt's files for a Try through Harbor too (`AUSPEX_TRAJECTORY`, `AUSPEX_DIFF`, `AUSPEX_EVIDENCE_<SERVICE>`,
  `AUSPEX_WORK` empty), is in no compiled `test.sh` and is never named by `HarborCompile.Outdated`. Such a script is kept under `record/`
  in the Exam's or the Fixture's directory, refused elsewhere (`Layout.RecordDir`, `HarborCompile.ForHost`): that
  directory is never compiled into a task and never read by `Outdated`, so a record script, or a file it reads, can
  be added, changed, renamed or deleted with no world Check outdated (the review of 2026-12-12 found a helper file
  beside one regrading every Try). A script without the field needs the world (`Checks.NeedsWorld`): the verifier when the Try is
  made, Harbor's regrade when it changes. This is an exception carved out of leaning on Harbor, made knowingly:
  Harbor's verifier has no transcript and costs a container a Stage, and the loop Auspex is for (send it, read the
  Tries, write Checks for what was seen, dial it back) needs a Check written after the fact to be free. World
  scripts are for requirements known before any Try. `reads` is in `Standard.Hash` like any field of a spec.
  `auspex check` (`Grade/CheckTrial.cs`) is how a Check is tried: it calls `Checks.Evaluate` and writes nothing but a
  judge's `verdicts/` files; anything new there must keep writing no `checks.json` and no grade. `Ingest.Trial`
  copies a service's evidence into the Attempt (`evidence/<service>/`), and `Ingest.EvidenceFile` reads an earlier
  Attempt's where Harbor left it; `publish` takes none of it.
