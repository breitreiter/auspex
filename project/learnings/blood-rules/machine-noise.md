---
type: learnings
title: Rules others learned the hard way: noise from the machine
created: 2026-12-06
---

## Summary

Auspex already has the two rules that cost other people most: a run that never ran is a lost Try and not a
wrong answer, and nothing is retried inside a Try. Its grading is offline and its timeout is part of what a Try met.
What it lacks is mostly on the recording side, and one thing on the design side.

1. Tries run one Configuration after another (`Runner.Make`), so a bad hour at the provider or on the machine hits
   one side of a comparison only. Interleaving in randomized rounds is the oldest rule in benchmarking and is cheap.
2. No CPU or memory limit is written into a compiled task and none is recorded, nor is the machine's size or load.
   Anthropic measured 6 points on Terminal-Bench 2.0 from this alone.
3. A vendor agent that exits non-zero is a completed Attempt (`agent_error`) and is graded, whatever killed it. A
   provider outage in the middle of a Try is counted against the agent.
4. A `time_budget` ending is counted against the agent, wall time is the only limit enforced, and the report does
   not say how many Attempts ended that way on each side.
5. The model is recorded as the name the author wrote. What the provider actually served is not recorded, and base
   images are floating tags whose digest is not recorded either.

## Corrections to the brief

The brief's claims hold, with these precisions, checked in the code on 2026-12-06.

- Tries are not interleaved or randomized: `Bank.Missing` (`Run/Bank.cs`) lists them Configuration by
  Configuration in the Exam's order and `Runner.Make` (`Run/Runner.cs`) groups by Configuration, with the
  configuration hook around each group.
- Concurrency is not unrecorded so much as fixed: `HarborCompile.Job` writes `n_concurrent_trials: 1`,
  `n_attempts: 1` and `retry.max_retries: 0`, and a run makes one Try at a time. Nothing stops a second `auspex run`
  or other work on the machine, and nothing records it.
- The compiled `task.toml` (`HarborCompile.TaskToml`) sets `[agent] timeout_sec` (the Exam's `limits.wall_ms`),
  `build_timeout_sec = 1800` and `[verifier] timeout_sec = 900`, and no `cpus`, `memory_mb` or `storage_mb`. In the
  Harbor source cached on this machine (a git checkout; I did not check that it is the pin) those three default to
  none, so the container most likely gets whatever the machine has.
- The log entry records `Host`, `Versions` (auspex, nb, harbor), the engine, the Snapshot and the command line. A
  manifest records `Started` and `DurationMs`. Nothing records cores, memory, load, the podman version, the kernel,
  the image digest, API latency, retries by the agent's own client, or the model id a response named.
- On the bare path nb's `provider_error`, `rate_limited` and `cancelled` lose the Try (`StageEnd.NotRun`). Through
  Harbor only `AgentTimeoutError` and `NonZeroAgentExitCodeError` are completed Attempts; every other Harbor
  exception loses the Try (`Ingest.Trial`).

## Rule 1. State the resource limits of every run, and record them with the result

**What went wrong.** Anthropic (Gian Segato, 5 February 2026) ran Terminal-Bench 2.0 on Kubernetes and found their
scores did not match the leaderboard, with "as many as 6% of tasks ... failing because of pod errors". Varying only
the resources given to the container, "the gap between the most- and least-resourced setups on Terminal-Bench 2.0
was 6 percentage points (p < 0.01)". Infrastructure errors went "from 5.8% at strict enforcement to 0.5% when
uncapped". On SWE-bench the effect was smaller: 1.54 points between 1x and 5x RAM over 227 problems with 10 samples
each. Their conclusion: "leaderboard differences below 3 percentage points deserve skepticism until the eval
configuration is documented and matched", and a lead of a few points "might just be a bigger VM."
https://www.anthropic.com/engineering/infrastructure-noise

**What Auspex does today.** `Harbor/Compile.cs` `TaskToml` writes no `cpus` and no `memory_mb`; a Fixture's
`image` block has no field for them; `Exam/Parts.cs` has a `limits` part that holds only what `limits` in
`exam.json` says, which is `wall_ms`. The log entry (`Run/Runner.cs`, `LogEntry`) has no machine size.

**Verdict: lacks it, should have it.** Auspex is on the uncapped end, which is the end with the fewest spurious
kills, but it means a Try on a 32-core machine and one on a laptop are the same Try as far as any record says. The
smallest version: let a Fixture's `image` name `cpus` and `memory_mb`, write them into the compiled `task.toml`,
put them in the record of parts beside `wall_ms`, and when a Fixture names none, record in the log entry what the
container was given (the machine's cores and memory).

## Rule 2. Give a floor and a ceiling for resources, not one number, and calibrate the band

**What went wrong.** Same source. On Kubernetes a task's spec was both the reservation and the kill limit, so
"there's zero headroom for transient spikes" and a container died on a momentary peak. Anthropic recommends "that
evals specify both parameters per task, not a single pinned value" and that "The band between them should be
calibrated so that scores at the floor and ceiling fall within noise of each other." Up to about 3x the task's spec
the extra room only removed infrastructure errors (5.8% to 2.1%, p < 0.001) and the score did not move (p = 0.40);
beyond it the agent began to solve tasks it otherwise could not.
https://www.anthropic.com/engineering/infrastructure-noise

**What Auspex does today.** One machine, rootless podman, one Try at a time, no orchestrator that reserves
anything (`HarborConfig`, `docs/podman.md`).

**Verdict: lacks it, does not apply.** There is no scheduler whose reservation and limit could coincide. If rule 1
is built, the limit it writes is a ceiling only, and the lesson that carries over is to set it with headroom.

## Rule 3. A run that did not run is not a wrong answer, and a retry is of the whole run, for infrastructure only, on the record

**What went wrong.**
- OpenHands (issue opened 8 December 2025): the same SWE-bench Verified subset read 30/50 once and 39/50 on
  re-evaluation. Part of the cause, in the maintainer's words: "They were counted as FAILED but really the agent
  didn't even spawn." https://github.com/OpenHands/benchmarks/issues/140
- HAL (Princeton, arXiv 2510.11977, appendix A3): a harness "marks these as incorrect answers when they are
  actually infrastructure failures", of rate-limit failures that "fail silently". https://arxiv.org/html/2510.11977
- Harbor issue 3627 (12 October 2026): an image pull that died on home Wi-Fi was a plain `RuntimeError`, the same
  class agents raise, so "I can either retry every `RuntimeError`, including real agent failures, or retry
  nothing." https://github.com/harbor-framework/harbor/issues/3627
- Harbor issue 3776 (20 October 2026), the mistake in the other direction: an agent that stopped on its own budget
  matched the pattern for an API usage limit, so it was "retried and its reward is dropped".
  https://github.com/harbor-framework/harbor/issues/3776
- Inspect's documentation warns that retries of errored samples "carry with them some risk of distribution shift"
  and that "you should do some post-hoc analysis to ensure that retried samples don't have significantly different
  results"; it keeps the original errors in `error_retries`. https://inspect.aisi.org.uk/handling-errors.html
- Google (John Micco, 27 May 2016): a test marked flaky reports "a failure only if it fails 3 times in a row. This
  reduces false positives, but encourages developers to ignore flakiness".
  https://testing.googleblog.com/2016/05/flaky-tests-at-google-and-how-we.html

**What Auspex does today.** A hook failure, a Harbor exception other than the two named above, nb's
`provider_error` or `rate_limited`, an image that will not build, or a vendor agent with zero turns loses the Try
(`Ingest.Trial`, `StageEnd.NotRun`, `docs/cli.md` "lost"). A lost Try is in no number, stays on disk, is listed in
the report (`stats.json` `lost`, "Lost tries" in `summary.md`), and the next `run` makes another whole one under
the next number. Harbor's own retries are off (`max_retries: 0`). A budget ending is never retried.

**Verdict: has it.** This is the strongest part of Auspex in this area. One thing to watch, from Inspect's warning:
making lost Tries again is still a retry conditioned on an outcome, so if one Value loses many more Tries than the
other (say its install is heavier), the survivors are a selected sample. The report lists the lost per
Configuration; a comparison does not yet caution when the two sides differ much in it.

## Rule 4. An agent that died of the provider in the middle of its work is infrastructure too

**What went wrong.** The HAL and Epoch sources below are about this line being drawn at the wrong place. Epoch AI
(Florian Brand and Jean-Stanislas Denain, 23 December 2025) saw, on the same model through different providers,
"RateLimitErrors", "empty or cut-off responses, although the `max_tokens` are not reached" and responses that "run
into a timeout", and said of their own quick study: "We retry each sample up to three times in case of errors and
score (API) errors as failed samples", adding that on their Benchmarking Hub they make sure no errors remain before
a score is reported. https://epoch.ai/gradient-updates/why-benchmarking-is-hard
Harbor issue 1664 (16 May 2026): three retries inside 27 seconds against a per-minute quota, so "a single
rate-limit burst kills an in-flight trial that would otherwise have recovered with a longer wait".
https://github.com/harbor-framework/harbor/issues/1664

**What Auspex does today.** `Ingest.Trial` maps `NonZeroAgentExitCodeError` to the exit reason `agent_error` and
the Attempt is completed and graded; only a vendor agent that took no turn at all is lost. So Claude Code or Codex
exiting after ten turns because its endpoint returned 529 is a graded, most likely failed, Attempt. On the bare
path nb names `provider_error` and `rate_limited` itself and those lose the Try. For judges the rule is kept in
full (`JudgeClient.Send`, `Throttle.Of`: a refusal is `error`, never a verdict, and is asked again).

**Verdict: lacks it, should have it.** The smallest version: the report counts `agent_error` endings per
Configuration and a comparison carries a caution when either side has any, so a reader opens them. A second step,
per agent and behind conformance, is to read the agent's own log for its provider-error ending and lose the Try
then, as nb's `provider_error` does.

## Rule 5. The timeout is part of the task: fix it, publish it, and never let it differ between the sides

**What went wrong.** Terminal-Bench (news post, updated 10 September 2025) took a top submission off the
leaderboard because it had set every task's timeout to 30 minutes where most are 5: 75 tasks raised, 3 lowered.
The maintainers wrote "Timeouts affect task difficulty" and said the submitter "acted in good faith"; the rule
adopted was default timeouts only, with a checklist at approval.
https://www.tbench.ai/news/leaderboard-integrity-and-timeouts

**What Auspex does today.** `limits.wall_ms` is required where a Value runs through Harbor (`Exam/Exam.cs`), it is
the `limits` part of a Try's record (`Exam/Parts.cs`), and a change to it makes the Tries Stale, so two sides of a
comparison cannot have run under different timeouts unseen.

**Verdict: has it.** The limit is the Exam's, not the run's, and there is no flag that multiplies it for one run.

## Rule 6. Wall time measures the provider and the machine as well as the agent: budget in work, or at least say who timed out

**What went wrong.**
- Anthropic, same post: "In certain configurations, time limits too start playing a role", and "pass rates
  fluctuate with time of day, likely because API latency varies with traffic patterns and incidents" (they say
  this is not formally quantified). https://www.anthropic.com/engineering/infrastructure-noise
- Inspect separates the two clocks because of this: a `working_limit` "measures only the time spent working (as
  opposed to retrying in response to rate limits or waiting on other shared resources)", and "samples that
  encounter limits are still scored, albeit nearly always as "incorrect"". It also has token and message limits.
  https://inspect.aisi.org.uk/setting-limits.html
- HAL, appendix A4.2: "Our parallel evaluation setup introduces variance in timing measurements due to VM
  provisioning, network effects, and server load." https://arxiv.org/html/2510.11977
- Harbor issue 2549 (31 July 2026): a verifier that downloads its toolchain took 13 to 16 s on a cloud host and
  120.1 s, a `VerifierTimeoutError` and no reward, on a throttled laptop: "the task fails for a reason that has
  nothing to do with the code under test". https://github.com/harbor-framework/harbor/issues/2549

**What Auspex does today.** Wall time is the only limit enforced through Harbor; `limits.tool_calls`, `tokens`
and `cost_usd` are refused as "not yet implemented" (`Exam/Exam.cs`). `AgentTimeoutError` is a completed Attempt
with `time_budget` (`Ingest.Trial`), graded like any other. I found no place in `Report/Configurations.cs`,
`Report/Tries.cs` or `Report/Answers.cs` that counts endings by exit reason, so a comparison does not say that one
side timed out more often. `core.json` holds `DurationMs`; nothing separates time waiting on the model from time
working.

**Verdict: lacks it, should have it.** Scoring a timeout as the agent's result is the same choice Inspect and
Terminal-Bench made and is defensible; what is missing is the means to see when it was the machine. The smallest
version: per Configuration the report gives how many Attempts ended `time_budget`, and a comparison cautions when
the sides differ in it. The next step is the step or token limit the Exam already has a field for, so that an Exam
can choose a budget a slow hour cannot spend.

## Rule 7. When the time is up the agent must actually be dead before anything is collected

**What went wrong.** Harbor issue 4657 (5 December 2026, Docker environment, Harbor 0.22.0, "the code path is the
same in 0.28.0"): "The agent timed out at 11:16:26 and the verifier started at 11:16:29. The agent kept running
until 11:22:58 and made 16 tool calls, including file edits and a rebuild, while the verifier was grading the
workspace." Killing the host-side `compose exec` client does not stop the process in the container. Harbor issue
59 ("Send CTRL+C upon agent timeout") has been open since October 2025.
https://github.com/harbor-framework/harbor/issues/4657

**What Auspex does today.** Auspex leaves the timeout to Harbor. Two things limit the damage: the verifier is a
separate container (`environment_mode = "separate"`), so only the diff collection happens beside a surviving
agent, and CLAUDE.md already notes that a process the agent left running outlives its phase (the reason
`[environment]` gets the agent's network policy). But a Try of several Stages keeps one container, so an agent
that outlived Stage 1's timeout could still be editing during Stage 2. I did not test whether podman's compose
path behaves as the Docker one in the issue does.

**Verdict: lacks it, should have it.** The smallest version is a measurement, not a feature: a conformance case
(the stub's `STUB:hang` script is already there) with two Stages that asserts no file changes and no agent process
after the first Stage's timeout. If it fails, the compiled collect hook can kill the agent user's processes first.

## Rule 8. Interleave the sides of a comparison in randomized rounds

**What went wrong.** Abedi and Brecht (ICPE 2017) replayed 30 days of EC2 traces through the usual ways of
comparing two alternatives. Running all trials of A and then all of B "falsely report[s] that the performance of
two identical systems differ by 38% using a confidence level of 95%"; at least 4% of such comparisons were flawed
on all but two traces, and "The confidence intervals obtained using this technique may provide a false sense of
rigor". Plain alternation fails when the environment changes periodically, so the rule is Randomized Multiple
Interleaved Trials: each round holds one trial of every alternative, in an order drawn anew.
https://research.spec.org/icpe_proceedings/2017/proceedings/p287.pdf
Anthropic's time-of-day remark (rule 6) and Anthropic's postmortem of 17 September 2025 say the same of model
APIs: a routing bug hit 0.8% of Sonnet 4 requests at first and 16% in the worst hour of 31 August, and "Each bug
produced different symptoms on different platforms at different rates".
https://anthropic.com/engineering/a-postmortem-of-three-recent-issues

**What Auspex does today.** `Bank.Missing` returns every Try of the first Configuration, then every Try of the
next, and `Runner.Make` runs them in that order, so with five Tries a side at twenty minutes each the two sides
are run about two hours apart, and a difference between the hours reads to Mann-Whitney as a difference between
the Values. The stamp (`Report/Stamp.cs`) says when a
Configuration's Tries came from runs under different versions or engines, not when two Configurations were run at
different times.

**Verdict: lacks it, should have it.** This is the cheapest change with the largest effect on what a comparison
means. The smallest version: `run` orders Tries by round (Try 1 of each Configuration asked for, then Try 2), each
round shuffled with a seed kept in the log entry. The configuration hook, which today wraps one Configuration's
Tries, would have to run setup for all first and teardown for all last, or the order stays as it is for an Exam
that has one.

## Rule 9. Do not run trials in parallel unless the provider and the machine can take it

**What went wrong.** HAL, appendix A3: "Running parallel evaluations quickly hits rate limits across all
providers", so evaluators had to "run tests sequentially or negotiate special access with each provider".
https://arxiv.org/html/2510.11977
Harbor issue 4597 (3 December 2026): a rate-limited agent's trials sleep while holding concurrency slots until
"all `n_concurrent_trials` slots are held by sleeping trials". Harbor issue 2348: concurrent trials deadlock on a
shared image build lock. https://github.com/harbor-framework/harbor/issues/4597
https://github.com/harbor-framework/harbor/issues/2348

**What Auspex does today.** One Try at a time; `n_concurrent_trials: 1` in every job file
(`HarborCompile.Job`).

**Verdict: has it.** By construction, and at the cost of wall time. If parallel Tries are ever added, rule 1 and
rule 10 have to come first, since contention is then made by Auspex itself.

## Rule 10. Record the machine with every run, so that noise can be found afterwards

**What went wrong.** Anthropic could explain their mismatch with the leaderboard only because they could see pod
errors and vary one setting; their rule is that the configuration "should thus be reported". Yangze Liu, "Silent
Instrument Errors Reorder Agent Leaderboards" (arXiv 2611.04399, 3 November 2026), re-derived published results
and found, among others, an agent of which "only about half of its episodes were scored and the rest were stored
as failures", and asks every report to "report the graded fraction" and "pin evaluator versions with a published
re-grade diff". https://arxiv.org/abs/2611.04399
METR checked its own change of harness by pairing: the same tasks and models under Vivaria and Inspect, with "two
models (GPT-4o and o3) had statistically significantly higher scores under Vivaria than Inspect".
https://metr.org/blog/2026-1-29-time-horizon-1-1

**What Auspex does today.** Good on versions and on what was graded: the log entry has host name, auspex, nb and
Harbor versions, the engine, the Snapshot and the Start; the standard is hashed and each grade kept under it;
`not_graded`, undecided and lost are counted apart. Missing: logical cores, memory, load average at the start of a
Try, kernel and podman version, the container's limits, and whether another run was going on.

**Verdict: lacks it, should have it.** The versions half is done; the machine half is a few fields. The smallest
version: a `machine` block in `entry.json` (cores, memory, kernel, podman version) and, per Try's manifest, the
1-minute load average when it started. No report needs to read them yet; they are for the day a number looks odd.

## Rule 11. Grading must not touch the network or install anything

**What went wrong.** SWE-bench issue 700 (23 October 2026): four `psf/requests` instances in Verified call the
live `httpbin.org` during evaluation; the same patch read 132/133 and then 133/133 ("resolved: true") when the
site returned a 502. Issue 488 is the same instance failing its gold patch inside Kubernetes, and issue 646 the
same class behind a proxy. https://github.com/SWE-bench/SWE-bench/issues/700
Harbor issue 2549 (rule 6) is the verifier installing its toolchain inside its own time limit.

**What Auspex does today.** The compiled verifier is `environment_mode = "separate"` with
`network_mode = "no-network"` (`HarborCompile.TaskToml`); script Checks are compiled into the image's `tests/`;
the Fixture's services start fresh beside the Checks. Bare, a script Check runs on the host with whatever network
the host has.

**Verdict: has it.** Through Harbor it is enforced. On the bare path it is the author's discipline; the skill
could say so.

## Rule 12. Prove a Check is deterministic by running it more than once on a known answer

**What went wrong.** Brown et al., "Large Language Monkeys" (arXiv 2407.21787): "we identified that 11.3% of
problems have flaky test suites that do not produce consistent results when running them on the same candidate
solution"; of 34 such problems in SWE-bench Lite, "In 30 of these 34 cases, we observed flakiness even on the
correct solutions provided by the dataset authors". Their workaround was to "run the test suite 11 times and use
majority voting". https://arxiv.org/pdf/2407.21787
Google: "about 1.5% of all test runs reporting a "flaky" result", "Almost 16% of our tests have some level of
flakiness", and "about 84% of the transitions we observe from pass to fail involve a flaky test".
https://testing.googleblog.com/2016/05/flaky-tests-at-google-and-how-we.html

**What Auspex does today.** Each Exam's `reference/shakedown.sh` and the conformance oracle pass prove the Checks
once on the solved and unsolved cases. Through Harbor a script Check runs once, when the Try is made, and is never
run again (`HarborCompile.Outdated`); bare, `grade` recomputes it, which would show a flake only by accident.

**Verdict: lacks it, should have it.** A Fixture's acceptance tests are ordinary tests, and the base rate above
says about one in ten suites flakes. The smallest version: the shakedown convention (and the `auspex-exam` skill)
runs the solved and unsolved cases several times and fails when a Check disagrees with itself; no change to the
runner.

## Rule 13. Pin what the environment is built from, down to the digest, or record what it resolved to

**What went wrong.** Same paper: `astropy__astropy-6938` "was flaky on some machines and not others", and "this
specific issue is due to unpinned versions of dependencies in the docker environments that run the unit tests".
SWE-bench issue 328 (18 February 2025) is that instance's gold patch failing under a later harness, and issue 681
a gold patch that fails because NumPy 2.0 arrived. https://github.com/SWE-bench/SWE-bench/issues/328
OpenAI's account of the original SWE-bench (23 February 2026) says the same of its environments: "some tests could
spuriously fail" by operating system or Python version.
https://openai.com/en/index/why-we-no-longer-evaluate-swe-bench-verified

**What Auspex does today.** Harbor is pinned and resolved with a seven-day `--exclude-newer` (`Run/Harbor.cs`);
vendor agents are pinned and checked in the image; nb is pinned by content hash. But a Fixture's image is `from`
a floating tag (`mcr.microsoft.com/dotnet/sdk:10.0`, `node:22-bookworm-slim` in `fixtures/*/fixture.json`), the
record's `fixture.built` hashes the `image` block as written, and a Start through Harbor is the hash of the
compiled `environment/` (`Starts.OfContext`), not of the image built from it. A base image that moved between two
runs is seen by nothing.

**Verdict: lacks it, should have it.** The smallest version: after the build, record the image's digest in the
Try's manifest and treat a difference as `start_differs` does today (said, never Stale). Refusing a `from` with no
digest is the stricter form and can wait.

## Rule 14. Pin the model snapshot and the provider, and record what actually answered

**What went wrong.**
- Epoch AI: "the biggest factor of variance in evaluation results, however, is the provider of the model itself,
  especially for open models"; one model across 15 providers ranged from about 80% to under 40% on GPQA Diamond.
  https://epoch.ai/gradient-updates/why-benchmarking-is-hard
- Aider (21 November 2024): Qwen 2.5 Coder 32B scored from 72.2% down to 61.7% by quantization and provider, and
  51.9% where "Ollama's local API server defaults to a tiny 2k context window, and silently discards data that
  exceeds it". https://aider.chat/2024/11/21/quantization.html
- HAL, appendix A3: "Together AI changed their DeepSeek R1 endpoint to serve DeepSeek R1 0528 on release day", so
  "Evaluations run before and after this switch cannot be compared"; and "aggregators like OpenRouter could serve
  different quantizations of a model for the same endpoint name by default". https://arxiv.org/html/2510.11977
- Moonshot's K2 Vendor Verifier (run of 15 November 2025): tool-call schema accuracy for one model from 83.05% to
  100% by vendor. https://github.com/MoonshotAI/K2-Vendor-Verifier
- Chen, Zaharia and Zou (arXiv 2307.09009): GPT-4 at 84% on one task in March 2023 and 51% in June under the same
  name. https://arxiv.org/abs/2307.09009
- Anthropic's postmortem (rule 8): the same model differed by platform, 0.18% of requests misrouted on Bedrock at
  the peak against 16% in the worst hour first-party.

**What Auspex does today.** A Value's `model` is in the `who` part as written (`claude-sonnet-5-5`, `gpt-5.5` in
`exams/code-change/exam.json`: aliases, not dated snapshots), and the endpoint is the machine's
(`agents.<agent>.base_url`, or nb's provider), which is in no record on purpose. `Run/Ingest.cs` does not lift a
model id out of the trajectory, though ATIF has a `model_name` on the agent and on each step. Every Try has its
time, so drift can be dated afterwards. The memory notes say hosted models here go through a local gateway, which
is one more thing between the name and what answers.

**Verdict: lacks it, should have it.** The smallest version: `core.json` keeps the distinct model ids the
trajectory's steps name, the stamp says "mixed" when one Configuration's Tries were answered by more than one, and
`docs/configuration.md` tells authors to write a dated snapshot and, for an open model, to fix the provider at the
gateway. Whether the endpoint's host belongs in the log entry (it names the machine) is a decision for the user.

## Rule 15. Say how much of what was run was graded, and under which grader

**What went wrong.** "Silent Instrument Errors" again: a re-grading step with a faulty mode check "misreads four
files" and "collapses their scores by 59 to 82 points while printing no error"; the HAL maintainers confirmed
three of the four errors within five weeks. Epoch notes that "OpenAI only ran 477 of the 500 problems in SWE-bench
Verified" for infrastructure reasons, and Epoch's own runs use 484. https://arxiv.org/abs/2611.04399
https://epoch.ai/gradient-updates/why-benchmarking-is-hard

**What Auspex does today.** A grade names its standard and earlier grades are kept (`Grade/Standard.cs`); a Try
with no grade under today's Checks is `not_graded` and a `compare` that would read it is refused; an undecided
Stage is a third outcome; an `outdated` script Check decides nothing; `Standard.Moves` is a sentence in every
comparison; the stamp counts current and Stale.

**Verdict: has it.** This was built for other reasons (regrades) and covers the rule.

## Not verified

- METR's own handling of infrastructure failures, token budgets and reruns in its time-horizon runs. I fetched
  only the Time Horizon 1.1 post, which compares harnesses and says nothing on these; the GPT-5 report page
  redirected and I did not follow it up.
- SWE-bench's 2024 note on moving the harness to Docker and its recommended machine size and worker count: the
  URL I tried returned 404. That issue 720 reports "298/300 golden resolved" on arm64 is from the issue's title
  only.
- The two "harness fidelity" issues (Harbor 3322, SWE-bench 665) are from one outside project collecting failure
  modes, not from maintainers, and neither has a maintainer's answer I read. I did not use them as evidence.
- Terminal-Bench 2.1's reasons per task: the repository says only that "26 tasks were modified to fix bugs,
  modify timeouts or resources, or improve robustness to reward hacking". A third-party page's claim that longer
  timeouts moved one model from 68.3% to 75.3% is not from a primary source.
- UK AISI or `inspect_evals` issues about infrastructure noise in particular: I read Inspect's documentation, not
  its issue tracker. Aider's notes on API errors during benchmark runs: only the quantization post was read.
- Harbor's default `cpus` and `memory_mb` at the pinned version on podman: read from a cached git checkout whose
  version I did not match to the pin, and not measured in a container.
- Whether Harbor issue 4657 (the agent outliving its timeout) happens on rootless podman.
- Duet benchmarking (running both sides at once on one machine) came up in search results only.

## Sources

Fetched in this session, 2026-12-06. Web pages were read through a fetch tool that extracts passages, so a
quotation from one should be checked against the page before it is repeated elsewhere; the quotations from the two
PDFs, the Google post and the GitHub issues were read as raw text.

- https://www.anthropic.com/engineering/infrastructure-noise
- https://anthropic.com/engineering/a-postmortem-of-three-recent-issues
- https://epoch.ai/gradient-updates/why-benchmarking-is-hard
- https://arxiv.org/html/2510.11977 (HAL, body and appendices)
- https://arxiv.org/abs/2611.04399 (abstract only)
- https://metr.org/blog/2026-1-29-time-horizon-1-1
- https://www.tbench.ai/news/leaderboard-integrity-and-timeouts
- https://github.com/harbor-framework/terminal-bench-2-1
- https://github.com/harbor-framework/harbor/issues/1664, /2348, /2549, /3627, /3776, /4597, /4657 (read with `gh`;
  2348 and 4597 in part)
- https://github.com/SWE-bench/SWE-bench/issues/328, /488, /700 (read with `gh`, the opening post of each)
- https://github.com/OpenHands/benchmarks/issues/140
- https://arxiv.org/pdf/2407.21787 (sections 4.2.1 and appendix B, from the PDF's text)
- https://inspect.aisi.org.uk/handling-errors.html
- https://inspect.aisi.org.uk/setting-limits.html
- https://research.spec.org/icpe_proceedings/2017/proceedings/p287.pdf (from the PDF's text)
- https://testing.googleblog.com/2016/05/flaky-tests-at-google-and-how-we.html
- https://aider.chat/2024/11/21/quantization.html
- https://github.com/MoonshotAI/K2-Vendor-Verifier
- https://arxiv.org/abs/2307.09009 (abstract only)
- https://openai.com/en/index/why-we-no-longer-evaluate-swe-bench-verified
