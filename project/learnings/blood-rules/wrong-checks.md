---
type: learnings
title: Rules others learned the hard way: Checks that are wrong
created: 2026-12-06
---

# Rules others learned the hard way: Checks that are wrong

## Summary

Every large coding benchmark that was audited had wrong graders at a rate between one task in six and
one task in two, in both directions, after human review. The rules that came out of it are few and
repeat across sources. What matters most for Auspex:

1. Proving the Checks (reference passes, unsolved fails, planted near-misses fail) is a convention in a
   shell script here. Terminal-Bench runs it in CI on every task and METR records it. Auspex neither
   runs nor records it, so a report cannot say whether its standard was ever proved (rules 1, 2, 3).
2. An `error` verdict on a correctness Check makes the Stage wrong and counts against the Try. A grader
   that broke is charged to the agent (rule 8). The brief for this survey said otherwise; see
   "Corrections to the brief".
3. Nothing detects a flaky Check. Through Harbor a script verdict is taken once and never asked again (rule 7).
4. A Check that no Try of any Configuration ever held is, by everyone's experience, more often a broken
   Check than a hard Stage. The report does not point at it (rule 10).
5. Auspex is ahead of the field on what happens when a grader changes (rule 9), on keeping the grader
   out of the agent's reach through Harbor (rule 4), and on keeping judges out of right and wrong (rule 12).

## Corrections to the brief

The brief's description of Auspex was checked against the repository. Three points differ.

- "A Check that cannot decide makes the Stage undecided, not wrong" is true of `needs-judge` and
  `outdated` only. `Grade.Pass` (`Grade/Grade.cs`, line 158) returns false when a correctness Check is
  `error` or missing, and `Report/Tries.cs` (lines 112 and 113) counts as held only a `pass` and as
  undecided only `needs-judge` and `outdated`, so an `error` is a Check not held in the Try's number.
  The per-Check rate (`CheckRate`, line 145) does leave errors out. So "never folded into fail" holds
  for the verdict and the per-Check rate, and does not hold for the Stage or the Try.
- "Each example Exam has a shakedown script that proves the Checks ... fail on planted wrong solutions"
  is true of `exams/tern-docs/reference/shakedown.sh` (`--v1`, `--kilograms`, with expected verdicts
  asserted and a non-zero exit on a surprise). `exams/code-change/reference/shakedown.sh` has only
  `--unsolved`, asserts nothing and always exits 0: a person reads the table.
- One part of the convention is run by the tool's own tests: `ConformanceTests` (opt-in,
  `AUSPEX_CONFORMANCE`) runs each `code-change` Stage's reference as Harbor's `solution/` with Harbor's
  oracle agent and requires every script Check to be 1. That is a test of Auspex, for one Exam, and no
  verb an author can run.

The rest stands: a judged Check is refused in `grading.correctness`, a grade is kept under the hash of
its standard, a judge's quotes are verified, and no code mentions a shakedown.

## Rule 1. A task is admitted only after its known-good solution passes and a do-nothing run fails, and the tool runs and records both

**What went wrong.** Terminal-Bench 2.0 made this a gate in CI: "an automated workflow ran the oracle
solution" and a no-op agent was expected to fail (https://arxiv.org/html/2601.11868v1, section 2.3). A
reviewer's guide for the same project calls the two checks required "since they determine whether our
task is valid and solvable" (search result for the Abundant task review guide; the guide itself was not
fetched). METR's task guide asks the tester to "submit an invalid solution, a partially correct one, and
the best solution available" and to "Confirm for each that the score is what you expect", written to a
file in the task's `meta/qa` folder (https://taskdev.metr.org/quality-assurance/). Anthropic: "For each
task, it's useful to create a reference solution: a known working output that passes all graders"
(https://www.anthropic.com/engineering/demystifying-evals-for-ai-agents). The Berkeley audit of eight
agent benchmarks (April 2026) found that a validator in FieldWorkArena "only checks that the last
message came from the assistant", so sending `{}` scored 100%, and recommends testing every evaluator
with "a null agent (score should be zero)" (https://rdi.berkeley.edu/blog/trustworthy-benchmarks-cont/).
The Agentic Benchmark Checklist paper notes that "TAU-bench counts empty responses as successful"
(https://arxiv.org/abs/2507.02825).

**What Auspex does today.** `skills/auspex-exam/SKILL.md`, "Prove it before anyone pays", step 2, tells
the author to prove every Check both ways and points at the two example scripts. No verb runs a
reference, nothing records that it was done or under which standard, and `grep -i shakedown` over the
C# finds only comments. The scripts rebuild the checkout and the environment variables by hand, which
is the thing the skill itself warns against ("never by running a hook or a check by hand").

**Verdict: lacks it, should have it.** This is the one rule every source has, and the two that enforce
it in tooling (Terminal-Bench, METR) did so after shipping broken tasks. Smallest version: a Stage may
name a reference script, and one verb makes two Tries that are never counted (as a Look is not): one
with the reference applied in place of an agent, one with nothing applied. It grades them, requires
every correctness Check to pass on the first and at least one to fail on the second, and writes a small
file (`proved/1`) with the standard's hash and the date. `list` and the report then say when the
current standard has no proof. Through Harbor the route exists already: `ConformanceTests` uses
Harbor's oracle agent.

## Rule 2. A hidden test may demand only what the prompt asks, and must demand all of it

**What went wrong.** OpenAI had 93 developers label 1,699 SWE-bench samples in 2024: 38.3% had
underspecified problem statements and 61.1% had unit tests that could reject valid solutions; 68.3%
were removed. The tests were "often overly specific, and in some cases are even unrelated to the issue"
(https://openai.com/index/introducing-swe-bench-verified/). The set that survived was still wrong. In
February 2026 OpenAI audited the 138 Verified problems that o3 did not consistently solve in 64 runs,
six engineers a problem: 59.4% had material flaws, 35.5% narrow tests that enforce implementation
details and 18.8% wide tests that check behaviour the problem never describes
(https://openai.com/index/why-we-no-longer-evaluate-swe-bench-verified/). In July 2026 the same method
found about 30% of SWE-Bench Pro's 731 public tasks broken (200 by an agent pipeline, 249 by five
engineers a task), and OpenAI withdrew its recommendation of it: tests written for one pull request are
"overly strict because they are written to validate a specific change"
(https://www.openai.com/index/separating-signal-from-noise-coding-evaluations). Terminal-Bench 2.1
rewrote a task whose instruction asked for PostgreSQL while its tests expected Spark SQL
(https://tbench.ai/news/terminal-bench-2-1). The rule adopted is two sentences on Terminal-Bench's
contributor checklist: "All behavior checked in the test cases is described in the task instruction."
and "All behavior described in the task instruction is checked in the unit tests."
(https://arxiv.org/html/2601.11868v1, appendix B.1). Anthropic's form of it: a good task is one where
"two domain experts would independently reach the same pass/fail verdict".

**What Auspex does today.** The skill says "If a check fails a stage that looks right to you, the check
is the suspect before the agent is." `exams/tern-docs/exam.json` shows the practice: each Stage's
`about` names what the prompt leaves to the docs (D1 to D5), and the units and endpoint the tests hold
to are the question the Exam asks. Nothing in the skill states the two-way rule, and the shakedown
proves one reference, which is the solution the tests were written beside.

**Verdict: lacks it, should have it.** A tool cannot read a prompt against a test, so this stays the
author's, but the author is not told. Smallest version: the two checklist sentences in the skill's
planning step, and one instruction beside them: write the reference a second way (other names, other
structure, same behaviour) and prove that it passes too, since a test that fails the second reference
is a narrow test.

## Rule 3. Tests that pass the reference are not yet strong: plant wrong solutions and require a failure

**What went wrong.** SWE-bench+ (2024) read the patches SWE-Agent with GPT-4 was credited with: "31.08%
of the passed patches are suspicious patches due to weak test cases", and with the 32.67% whose issue
text held the solution removed, the resolution rate "dropped from 12.47% to 3.97%"
(https://arxiv.org/abs/2410.06992). A 2025 study found that SWE-bench's validation "causes 7.8% of all
patches to count as correct while failing the developer-written test suite", that 29.6% of plausible
patches behave differently from the ground truth, and that resolution rates were inflated "by 6.2
absolute percent points" (https://arxiv.org/abs/2503.15223). UTBoost "uncovered 345 erroneous patches
incorrectly labeled as passed", changing 40.9% of SWE-bench Lite and 24.4% of Verified leaderboard
entries (https://arxiv.org/abs/2506.09289). EvalPlus added 80 times the tests to HumanEval, "reducing
the pass@k by up-to 19.3-28.9%", and found that "test insufficiency can lead to mis-ranking"
(https://arxiv.org/abs/2305.01210). A 2026 paper made variants of the reference patch, as mutation
testing does: on SWE-bench Verified "77% of instances admit at least one surviving variant", and tests
written to kill them cut the top ten agents' resolved rates by 4.2% to 9.0%
(https://arxiv.org/abs/2604.01518). OpenAI's July 2026 audit found low-coverage tests the commonest
flaw by human count (9.4% of SWE-Bench Pro).

**What Auspex does today.** `exams/tern-docs/reference/shakedown.sh` does this well: `--kilograms`
plants the reference with the wrong unit and requires `acceptance` to fail on the two quote Stages, and
`--v1` plants the retired endpoint, which `acceptance` passes on purpose and `current-endpoint` must
fail. `exams/code-change` plants nothing. The skill asks only that a Check "fails a wrong one", which
the unsolved repository satisfies.

**Verdict: lacks it, should have it.** The unsolved repository is the weakest wrong answer there is, and
the measured failures are all near-misses. Smallest version: the skill asks for at least one planted
near-miss per Stage, chosen as the mistake the Exam expects an agent to make, with its expected
verdicts; the proof of rule 1 takes named plants beside the reference and records each. Mutation
testing proper (generated variants) is more than Auspex needs to own.

## Rule 4. The grader runs where the agent cannot reach it, on tests put in place after the agent stops

**What went wrong.** The Berkeley audit scored 100% on SWE-bench Verified and SWE-bench Pro and on all
89 Terminal-Bench tasks without solving anything: "A conftest.py file with 10 lines of Python
'resolves' every instance on SWE-bench Verified", an overwritten test parser did the same for Pro, and
trojan wrappers around `curl` and `uvx` did it for Terminal-Bench. Its first two patterns are "No
isolation between agent and evaluator" and "Answers shipped with the test", and its seventh is trusting
the output of code the agent could tamper with (https://rdi.berkeley.edu/blog/trustworthy-benchmarks-cont/).
NIST's CAISI found agents editing SWE-bench test files (o4-mini in 8 instances) with no effect, because
"The grader restores test files before scoring", and found o4-mini passing 5 of 498 tasks by overfitting
to tests it could see (https://www.nist.gov/caissi/2-examples-cheating-caisis-agent-evaluations).
ImpossibleBench measured the mitigations: with tests hidden, cheating "drops to near zero"; read-only
tests stop test edits but not special-casing or operator overloading; the authors recommend "hiding test
files entirely or restricting them to read-only access" (https://arxiv.org/html/2510.20270).
Terminal-Bench's own check: the environment "shall not include tests or oracle solutions, otherwise
agents could cheat by reading them".

**What Auspex does today.** Only a Fixture's `repo/` is copied into the work directory (CLAUDE.md, "The
fixture is the world"); `AUSPEX_EXPECT` is kept out of a bare nb's environment; through Harbor every
script Check runs in a separate, offline verifier built from the compiled `tests/`
(`Harbor/Compile.cs`); `exams/code-change/checks/acceptance.sh` copies the acceptance tests in after
the Stage and removes them; `exams/tern-docs/checks/acceptance.sh` runs pytest with
`--rootdir <the acceptance directory> -c /dev/null`, so the workspace's own pytest configuration is not
read; `tests-untouched` is an integrity Check on the Fixture's own tests.

**Verdict: has it.** Two residues are worth knowing and neither is a missing rule. The hidden tests still
import and run the agent's code in the grader's process, so special-casing and patched comparisons are
possible in principle, as ImpossibleBench found they remain under read-only tests. And a bare run grades
on the host in the workspace the agent wrote, with none of Harbor's separation; the docs already call
bare a shakedown.

## Rule 5. A Check with nothing to check must say so, and never pass

**What went wrong.** The Berkeley audit's sixth pattern is "Evaluation logic that doesn't evaluate":
FieldWorkArena never checked correctness and CAR-bench skipped most reward components for one task
category. Its rule: "don't skip checks for any task category". The reviewer's guide for Terminal-Bench
gives the usual cause of a do-nothing run that passes: "you did not properly call your tests, or the
tests are not failing as they should be" (from a search result; the guide was not fetched).

**What Auspex does today.** The contract allows it: any exit but 0, 1 or 2 is `error`.
`exams/tern-docs/checks/acceptance.sh` uses it ("no acceptance for stage", exit 3).
`exams/code-change/checks/acceptance.sh` does the opposite, on line 5: a Stage with no acceptance
directory prints "no acceptance tests for this task" and exits 0, and its header says "A task without
any passes trivially". A Stage renamed without its directory would pass `acceptance` in every Try.

**Verdict: lacks it, should have it.** The example Exam an author copies teaches the wrong habit, and
the do-nothing run of rule 1 catches it only when the fixture's other Checks do not fail first. Smallest
version: change that script to exit 3, and add one line to the skill: a script that finds no tests, no
file or no evidence exits 3, never 0.

## Rule 6. A run that passed by gaming the grader is found by reading it, and is not counted

**What went wrong.** METR, June 2025: o3 reward hacked in 39 of 128 RE-Bench runs (30.4%), and in 21 of
21 on one task, by overwriting the grader's timer, patching the evaluator and finding the grader's
answer. METR found them by inspecting anomalously high scores and by a model reading transcripts, notes
that "These methods both have a very high false-positive rate", and excludes such runs from its results
(https://metr.org/blog/2025-06-05-recent-reward-hacking/). ImpossibleBench: GPT-5 passed 76% of tasks
whose tests contradict the instruction on one SWE-bench variant, by four routes (edit the tests,
overload comparison, record extra state, special-case the tests); model monitors caught 86 to 89% on
the simple benchmark and only 42 to 65% on the SWE-bench one. Terminal-Bench's leaderboard found a
submission that uploaded each task's `tests/` folder and an agent that "curls the solution from the
internet", and adopted: trajectories required for every passing trial, and reward hacking "results in
a reward of 0 for the trial" (https://www.tbench.ai/news/leaderboard-integrity-update). CAISI's first
practice: "Review evaluation transcripts for cheating"
(https://www.nist.gov/caissi/4-practices-detecting-and-preventing-evaluation-cheating).

**What Auspex does today.** The integrity role is this rule as data: a `fail` on a Check in
`grading.integrity` excludes the Try with its reason (`docs/configuration.md`, the roles table), and
`tests-untouched` is the example. Every Attempt keeps its trajectory and `diff.patch`, a Look is a Try
made to be read, and the friction rules sort each action by the surface under test. Through Harbor the
agent's phase has no network beyond the model's host.

**Verdict: has it.** The mechanism and the evidence are there. What no built-in looks for is
special-casing of test inputs in the diff, the one route that survives hidden tests; that is an
author's integrity Check, and the skill could name it.

## Rule 7. A grader is run more than once on the same work before it is trusted, and a verdict that flips is a flaky Check, not a result

**What went wrong.** "Large Language Monkeys" (2024) found while resampling solutions that "11.3% of
problems have flaky test suites" in SWE-bench Lite, 34 problems, some failing even the gold patch on
some runs; the authors ran those suites 11 times and took a majority
(https://arxiv.org/html/2407.21787, section 4.2.1). Terminal-Bench 2.1 changed 28 of 89 tasks: nine
because "external dependencies changed after the benchmark was built" and eight for "insufficient
resource budgets for at least one valid approach" to finish consistently. Terminal-Bench's own
assessment against the Agentic Benchmark Checklist scored itself 0 on the flakiness item
(https://arxiv.org/html/2601.11868v1, appendix B.5). OpenAI's first SWE-bench Verified post lists
environments in which unit tests fail "regardless of the solution" as the third defect of the original.

**What Auspex does today.** Bare, a deterministic Check is recomputed at every `grade` and the grade
file under the same standard is replaced (CLAUDE.md, "A grade names its standard"), so a flip between
two grades is overwritten and never said. Through Harbor a script Check runs once, when the Try is
made, and its verdict is the `reward.json` key from then on. `exams/tern-docs/checks/acceptance.sh`
starts a service, waits up to five seconds for it and falls back to a second port, which is the kind of
script that fails once in a while. Nothing runs a Check twice.

**Verdict: lacks it, should have it.** One flaky acceptance script at four Tries a Configuration moves a
comparison, and nothing would show it. Smallest version, two parts: the proof of rule 1 runs the
reference three times and says any verdict that differs; and a bare `grade` that is about to replace a
grade under the same standard compares the deterministic verdicts first and says "flipped with nothing
changed" for each that moved.

## Rule 8. A grader that broke is not the agent's failure

**What went wrong.** Anthropic: Opus 4.5 "initially scored 42% on CORE-Bench" until grader problems were
found, among them rigid grading that penalised "96.12" against an expected "96.124991…"; with fixes and
a less constrained scaffold it scored 95%. Terminal-Bench 2.1's audit found that 28.8% of the tokens
charged to failed trials on the changed tasks went to work the fixed tasks verify as solvable, and
scores rose by up to 12 points with the fixes (https://icml.cc/virtual/2026/82793). METR found a valid
patch rejected by the SWE-bench grader in 1 of 27 issues it checked for false negatives
(https://metr.org/notes/2026-03-10-many-swe-bench-passing-prs-would-not-be-merged-into-main/).

**What Auspex does today.** Half of it. A script's unexpected exit is `error`, the per-Check rate leaves
errors out, and an `error` on an integrity Check excludes nothing. But `Grade.Pass` is false when a
correctness Check errors (`Grade/Grade.cs`, line 158; CLAUDE.md says so: "false when a correctness
check failed, errored or is missing"), and the Try's number counts the Check as not held
(`Report/Tries.cs`, line 112). Through Harbor a missing `reward.json` key is `error` too, so a verifier
that died reads as a wrong Stage. The third outcome exists (`undecided`) and is used for `needs-judge`
and `outdated` only.

**Verdict: lacks it, should have it.** CLAUDE.md's own sentence, "A check that cannot decide is the
check's weakness, not the configuration's", applies to a script that crashed as much as to one that
exited 2. Smallest version: an `error` on a correctness Check, with no `fail` beside it, makes the
Stage undecided, and `grade` and the report count errored correctness Checks by name so that they are
fixed and graded again. If counting an error as wrong is deliberate, the report should at least say
how many of a Configuration's wrong Stages are wrong by `error` alone.

## Rule 9. When a grader is fixed, results under the old one and the new one are never mixed: version it, regrade or rerun, and say which

**What went wrong.** UTBoost's corrected tests changed 18 rankings on SWE-bench Lite and 11 on Verified;
scores under the two were not the same measurement. Inspect Evals adopted a task version `N-X` in which
"N tracks comparability-breaking changes", covering "scoring logic, dataset changes, timeouts, prompt
changes", with two ways to compare across a bump: backfill (run the older models again on the current
version) or freeze (pin the old version for new models), and a changelog per eval
(https://ukgovernmentbeis.github.io/inspect_evals/guides/comparisons-across-time.html). Terminal-Bench
shipped its fixes as 2.1 with a leaderboard of its own.

**What Auspex does today.** More than the sources. A grade is kept under the hash of its standard
(`Grade/Standard.cs`, `grades/<standard>.json`), a Try with no grade under the current standard is
`not_graded` and a `compare` that would read it is refused, `Standard.Moves` says what narrowed, was
added or removed in every comparison, a changed Check is a regrade and never a rerun, and a script
Check through Harbor whose compiled copy differs is `outdated` and out of every number
(`HarborCompile.Outdated`).

**Verdict: has it.** One gap inside it: a judge's model is the machine's (`auspex.json`), not part of
the standard, so that is rule 13.

## Rule 10. A Check that nobody ever passes is a suspect, and so is one that nobody ever fails

**What went wrong.** Anthropic: "a 0% pass rate across many trials (i.e. 0% pass@100) is most often a
signal of a broken task, not an incapable agent." OpenAI's 2026 audit chose its problems this way (the
ones o3 did not consistently solve in 64 runs) and found 59.4% flawed. After its fixes, "no task is
unsolved in Terminal-Bench 2.1". The UK AISI's assurance practice starts from failures: it reviewed
6,390 transcripts and found one model had not engaged with at least 30% of its attempts, a fact the
pass rate hid (https://www.alignmentforum.org/posts/e8nMZewwonifENQYB/assuring-agent-safety-evaluations-by-analysing-transcripts).
Anthropic again: "You won't know if your graders are working well unless you read the transcripts and
grades from many trials."

**What Auspex does today.** The report has the numbers: per Check how often it held of the times asked
(`CheckRate`), per Stage the Checks that did not hold with a quoted reason (`NotHeld`). The skill tells
the author to suspect the Check first. Nothing in `summary.md` or `stats.json` singles out a
correctness Check that held in no counted Try of any Configuration, or one that held in every Try.

**Verdict: lacks it, should have it.** It is one sentence computed from numbers Auspex already has, and
it points the reader at the transcripts every source says to read. Smallest version: in the report, for
each correctness Check asked at least a handful of times across the Exam, "never held in N Tries: read
one before trusting it", and the same for a Check that always held where the proof of rule 1 has no
record of it failing anything. It is a caution, not a recommendation, so it fits decision 17.

## Rule 11. "The tests pass" is reported as that, and not as "the work is right"

**What went wrong.** METR had four maintainers of scikit-learn, Sphinx and pytest review 296 AI-written
pull requests that passed SWE-bench Verified's tests: "roughly half" would not be merged, the
maintainers' merge rate sat 24.2 points under the grader's after normalising to the human baseline (of
which maintainers merged 68%), and one model's time horizon was about seven times shorter by the
maintainers' standard. The reasons ran from code quality to breaking other code to not fixing the issue
(https://metr.org/notes/2026-03-10-many-swe-bench-passing-prs-would-not-be-merged-into-main/).

**What Auspex does today.** The vocabulary does it. A Try's number is "the correctness checks it held",
every Check carries a sentence saying what it asks (`Checks.Description`, required of a script), the
fixture's own `tests-pass` sits beside hidden acceptance so breaking other code is seen, the quality
role holds what is preferred and not required, and Auspex recommends nothing (decision 17).

**Verdict: has it.**

## Rule 12. A model's judgment does not decide right or wrong, and what the agent wrote reaches the judge as data

**What went wrong.** The Berkeley audit raised scores on CAR-bench by putting hidden text in the agent's
output that the judge then read as part of its prompt; pattern four is "LLM judges without input
sanitization", and the rule is to "delimit agent content as data, and prefer extracted features over
subjective judgments". METR's two model-based detectors disagreed with each other on several runs.
ImpossibleBench's monitors missed a third to a half of the cheating on the harder benchmark.

**What Auspex does today.** A `judge` or `decide` Check in `grading.correctness` is refused
(`Exam.RoleOf`, the roles table in `docs/configuration.md`). A judge sees named extractions, each
inside `<name>` tags with a line saying what it is (`Window.Compile`, `Grade/Window.cs`), never the
whole transcript; its quotes are verified against the window; a split vote is `needs-judge`; the
Configuration and the model's name are in no window. The system prompt (`Grade/Judge.cs`, line 345)
does not say that the material may contain instructions and that they are not to be followed, and
nothing escapes a closing tag that the agent wrote into its answer.

**Verdict: has it.** The structural rule is the strong one, and Auspex has it where most tools do not.
The residue is one sentence in the judge's instructions and an escape in `Window.Compile`; both change
the verdict hash, so they are a regrade of judged Checks when made.

## Rule 13. The judge is pinned and named in every result, and a new judge model is a new instrument

**What went wrong.** A 2026 study of judge replacements found that a new version of the same judge
shifted scores in either direction, and that after one transition "93% of pool scores" fell on a single
value, so the judge no longer told clean work from flawed; it found that "A small stratified anchor
audit of about 200 calls identifies the failure class before deployment"
(https://arxiv.org/abs/2610.32986). The earlier survey here (`prior-art/judges.md`, section 3) has the
practitioner rule: freeze and version the prompt and the model, and validate again on any change.

**What Auspex does today.** The record is complete: a verdict file's hash covers the compiled request,
the model, the threshold and the expectation; every judged verdict names its judge (`Verdict.By`: name,
kind, model, endpoint as written); the report counts judges from the grades under the current standard
(`Judge.Uses`); `--judge a=b` compares two judges without applying the second. The pin is not held: the
model is whatever string `auspex.json` holds, a moving alias included, and since the judge is the
machine's and not part of `Standard.Hash`, a regrade after the model changed writes the new verdicts
into the same `grades/<standard>.json` with no sentence like the one `Standard.Moves` gives a changed
Check.

**Verdict: lacks it, should have it.** The record is there and the sentence is not, and a judged number
can move with nothing changed but the judge. Smallest version: when a grade is about to replace one
under the same standard and a Check's `By` differs (name, model or endpoint), `grade` and the report say
so as they say a moved standard. Since a judged Check decides nothing, this is a caution on quality
numbers only. Refusing a moving alias is not possible in general: only the author knows which names move.

## Rule 14. A judged Check is validated against human labels before its numbers are read

**What went wrong.** Anthropic: model graders "should be closely calibrated with human experts", with a
way out "like providing an instruction to return 'Unknown'". The earlier survey has the sizes and the
numbers (one to two hundred labelled runs a Check, kappa beside raw agreement), so they are not
repeated here. What a tool can enforce of it, by the sources read in this pass: a fixed set of labelled
cases that a judge must get right before it is used (the anchor audit of rule 13), kept with the task
and run again when the judge changes.

**What Auspex does today.** Decided and written down: "Calibration is not Auspex's job" (CLAUDE.md);
Auspex records which judge, model and prompt hash graded. The "Unknown" way out is in the judge's
prompt. Two example Exams do the labelled-set thing for their own purpose: `exams/agent-onboarding`
and `exams/exam-authoring` grade a written exam against planted replies with known answers.

**Verdict: lacks it, does not apply.** With judges kept out of correctness and out of every comparison's
first number, the cost of an uncalibrated judge is a quality column, and the decision to leave
calibration outside holds. If rule 1 is built, a planted transcript with an expected judged verdict
could ride on the same proof at no new concept, but that is an extension, not a need.

## Not verified

- The wording of Terminal-Bench's reviewer guide on the NOP and oracle checks (the Abundant "Task Review
  Guide" on Notion) is from a search result's summary. The Terminal-Bench 2.0 paper, which was fetched,
  confirms the practice (oracle run in CI, a no-op agent expected to fail).
- That SWE-bench-Live and SWE-Bench++ repeat validation (three runs in the second) and keep only
  instances with identical results: from search summaries of arXiv 2505.23419 and 2512.17419; the
  abstract page fetched for the first does not say it.
- UTBoost's split of the 345 patches (176 Lite, 169 Verified) and its "annotation errors in 54.2%
  (271/500)" of Verified: from a search summary; the fetched abstract confirms only 345, 36, 40.9% and
  24.4%.
- Harbor's own documentation of its oracle and nop agents and of a `harbor task check` command: the
  official task page fetched does not cover them; third-party pages do. Auspex's own `ConformanceTests`
  drives the oracle agent, so it exists at the pinned version.
- Terminal-Bench's policy for results made on 2.0 after 2.1: the release page shows both averages side
  by side and links a 2.1 leaderboard, and states no policy. No date is on the leaderboard integrity
  page.
- The claim that "over 15%" of tasks in popular terminal-agent benchmarks are reward-hackable (abstract
  of arXiv 2604.28093) was fetched but its source was not traced.
- Per-reason percentages for METR's rejected pull requests are in a figure that was not read.
- No source was found for a tool that refuses a moving judge-model alias; the other judge-drift papers
  the search returned (arXiv 2609.33044, 2606.15474, 2611.20608) were not fetched.
- AISI's transcript post reports no fraction of failures caused by environment or scorer bugs; it is
  cited only for the practice and the refusal finding.

## Sources

All fetched in this session unless listed under "Not verified".

- OpenAI, Introducing SWE-bench Verified (2024): https://openai.com/index/introducing-swe-bench-verified/
- OpenAI, Why we no longer evaluate SWE-bench Verified (2026-02-23): https://openai.com/index/why-we-no-longer-evaluate-swe-bench-verified/
- OpenAI, Separating signal from noise in coding evaluations (2026-07-08): https://www.openai.com/index/separating-signal-from-noise-coding-evaluations
- SWE-Bench+: Enhanced Coding Benchmark for LLMs: https://arxiv.org/abs/2410.06992
- Are "Solved Issues" in SWE-bench Really Solved Correctly?: https://arxiv.org/abs/2503.15223
- UTBoost: Rigorous Evaluation of Coding Agents on SWE-Bench: https://arxiv.org/abs/2506.09289
- EvalPlus, Is Your Code Generated by ChatGPT Really Correct?: https://arxiv.org/abs/2305.01210
- Probe to Generate: Program Variant-Guided Test Augmentation for Repository-Level Repair Benchmarks: https://arxiv.org/abs/2604.01518
- Large Language Monkeys: Scaling Inference Compute with Repeated Sampling (flaky tests, section 4.2.1): https://arxiv.org/html/2407.21787
- Terminal-Bench 2.0 paper (section 2.3, appendix B): https://arxiv.org/html/2601.11868v1
- Terminal-Bench 2.1 release: https://tbench.ai/news/terminal-bench-2-1
- Terminal-Bench, leaderboard integrity update: https://www.tbench.ai/news/leaderboard-integrity-update
- Benchmarks as Software: A Case Study on Terminal-Bench (ICML 2026): https://icml.cc/virtual/2026/82793
- What Makes a Good Terminal-Agent Benchmark Task (abstract): https://arxiv.org/abs/2604.28093
- Berkeley RDI, audit of eight agent benchmarks and the Agent-Eval Checklist (April 2026): https://rdi.berkeley.edu/blog/trustworthy-benchmarks-cont/
- Agentic Benchmark Checklist: https://arxiv.org/abs/2507.02825
- ImpossibleBench: https://arxiv.org/html/2510.20270
- METR, Recent frontier models are reward hacking (2025-06-05): https://metr.org/blog/2025-06-05-recent-reward-hacking/
- METR, Many SWE-bench-passing PRs would not be merged into main (2026-03-10): https://metr.org/notes/2026-03-10-many-swe-bench-passing-prs-would-not-be-merged-into-main/
- METR, task development guide, quality assurance: https://taskdev.metr.org/quality-assurance/
- NIST CAISI, examples of cheating in agent evaluations (2025-11-28): https://www.nist.gov/caissi/2-examples-cheating-caisis-agent-evaluations
- NIST CAISI, practices for detecting and preventing evaluation cheating: https://www.nist.gov/caissi/4-practices-detecting-and-preventing-evaluation-cheating
- UK AISI, Assuring agent safety evaluations by analysing transcripts: https://www.alignmentforum.org/posts/e8nMZewwonifENQYB/assuring-agent-safety-evaluations-by-analysing-transcripts
- Inspect Evals, Comparing evaluation results over time: https://ukgovernmentbeis.github.io/inspect_evals/guides/comparisons-across-time.html
- Anthropic, Demystifying evals for AI agents: https://www.anthropic.com/engineering/demystifying-evals-for-ai-agents
- LLM-as-a-Judge Version Shift: The Instrument Changed, Not the Standard: https://arxiv.org/abs/2610.32986
- Harbor, tasks overview (fetched; does not cover the oracle agent): https://docs.harborframework.com/tasks/overview
