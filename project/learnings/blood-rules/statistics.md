---
type: learnings
title: Rules others learned the hard way: statistics across Stages and Tries
created: 2026-12-06
---

# Rules others learned the hard way: statistics across Stages and Tries

## Summary

1. Auspex already has the rule that cost other fields the most: the unit is the Try, never the Check or the Stage, so correlated Checks inside one run are not counted as independent evidence.
2. The largest gap is what stands beside the p. A reader gets "better, confirmed (p = 0.029)" with no interval and no effect size in the sentence, although `Measure` already holds the pairings (higher, lower, tied) that are the natural effect size of this test.
3. Adding Tries until a comparison is confirmed is the one mistake the Bank makes easy and nothing guards. A sentence that says "Tries were added after this comparison was first read" is the smallest guard.
4. Multiplicity is said once, in `compare`, and not in the report. `by_check` and `by_stage` in `answer/1` each carry a `Confirmed` flag at 0.05 with no count of how many were tested.
5. `Tries.MinP` assumes no ties. With Checks near the ceiling, 4 against 4 Tries often cannot reach p < 0.05 whatever happens, and the report still says the counts "could confirm".
6. The sum of Checks held across Stages weights a Stage by how many Checks it has, and a comparison can hide Stages that point opposite ways. Auspex refuses to pool settings that disagree and does not apply the same rule to Stages.
7. The task brief said there is no multiple-comparison handling and no effect size. Both are partly wrong: `Report/Answers.cs` adds a caution that counts the other comparisons, and `Measure` carries the medians, a relative change and the pairings. There is no correction and no interval. Tries of two Configurations are independent samples, as the brief said.
8. The earlier survey (`project/learnings/prior-art/stats.md`) is out of date in its premise: it assumed a binary pass per case with cases shared between arms, and recommended Wilson, Newcombe and McNemar. Auspex now compares a count per Try by exact Mann–Whitney, so its paired recommendations no longer describe the design. Its points on the minimum detectable effect and on Holm still stand and are still not built.

## 1. The unit of analysis is the independent run, not the item inside it

**Rule.** Count as one observation the thing that was sampled independently; items that share a run, a passage or a workspace are one cluster.

**What went wrong.** Lazic (2010) surveyed one issue of a neuroscience journal and found that "12% of papers had pseudoreplication and a further 36% were suspected of having pseudoreplication", where "Pseudoreplication occurs when observations are not statistically independent, but treated as if they are" (abstract via https://www.ebi.ac.uk/europepmc/webservices/rest/search?query=EXT_ID:20074371&resultType=core&format=json). Miller (2024) found the same in model evals: "clustered standard errors can be over 3X larger than naive standard errors", and "Failure to adjust standard errors for clustered sampling may lead an unsuspecting analyst" to see a difference that is not there (https://arxiv.org/html/2411.00640). METR bootstraps "over task families, then tasks, then runs" for the same reason (https://arxiv.org/html/2503.14499).

**What Auspex does.** `Tries.Compare` and `Configurations.Compare` (`Report/Tries.cs`, `Report/Configurations.cs`) rank Tries. Checks and Stages of one Try, which share a workspace and on a chained Exam fail together, are summed into one number per Try before any test. `Bank.Of` keeps a Try whole or leaves it out.

**Verdict: has it.** Ten Checks in one Try are one observation here, which is exactly the correction the clustered standard error makes.

## 2. One run is not a result, and temperature 0 does not make it one

**Rule.** Report a stochastic agent from several independent runs, with their spread, whatever the sampling temperature.

**What went wrong.** Bjarnason, Silva and Monperrus (2026) ran six agent configurations ten times each on SWE-bench Verified: "single-run pass@1 estimates vary by 2.2 to 6.0 percentage points depending on which run is selected", and "reported improvements of 2–3 percentage points may reflect evaluation noise rather than genuine algorithmic progress" (https://arxiv.org/html/2602.07150v2). Atil et al. (2024) measured "accuracy variations up to 15% across naturally occurring runs" at settings meant to be deterministic (https://arxiv.org/abs/2408.04667). Kapoor et al. (2024) re-ran published agents and found "many reported accuracy scores were above the maximum of five runs", noting that "agent evaluations are rarely accompanied by error bars" (https://arxiv.org/html/2407.01502). Reimers and Gurevych (2017) showed that a seed alone "can result in statistically significant (p < 10^-4) differences" (https://arxiv.org/abs/1707.09861). Miller advises against lowering temperature to cut variance and recommends resampling instead: "Going from K=1 (no resampling of answers) to K=2, the total variance is reduced by 1/3."

**What Auspex does.** An Exam asks for `tries` of each named Configuration, `Runner.Standing` (`Run/Runner.cs`) says before the run when that count can never confirm a difference, and `docs/cli.md` says "Plan for at least 4 tries of each configuration". A Look (`run --look`) is one Try that is read and never counted.

**Verdict: has it.** Several Tries are the default, and the single Try has its own name and is kept out of every number.

## 3. With small counts, use the exact permutation p over the tied ranks

**Rule.** When most values tie, compute the p from the permutation distribution of the observed midranks, not from a table that assumes no ties and not from the normal approximation.

**What went wrong.** Tools disagree silently. SciPy's exact method says "No correction is made for ties", and its automatic choice takes the exact method only when a sample is 8 or smaller "and there are no ties", so small tied samples get the asymptotic p (https://docs.scipy.org/doc/scipy/reference/generated/scipy.stats.mannwhitneyu.html). Current R instead does what is right for such data: "exact inference is performed using the conditional/permutation distribution given the observed ranks" (https://stat.ethz.ch/R-manual/R-devel/library/stats/html/wilcox.test.html). Two people running "the same test" on a count from 0 to 10 with 4 Tries a side can therefore print different p-values.

**What Auspex does.** `Tries.MannWhitneyP` assigns midranks and lists every way to deal the pooled ranks to the two sides while there are at most 400,000 such ways (12 against 12 is 2.7 million, so that case falls to the tie-corrected normal approximation). `Configurations.Stratified` does the same per stratum for van Elteren.

**Verdict: has it.** This is the conditional permutation test R now uses. One thing to state in `methods`: above 400,000 arrangements the p is approximate, and which of the two was used is not recorded in `Measure`.

## 4. Say what the planned number of runs could detect, given the ties

**Rule.** Before the runs and beside every unconfirmed result, state the smallest difference the design could have detected.

**What went wrong.** Card et al. (2020) found that "underpowered experiments are common in the NLP literature", that they "make it more difficult to discern the difference between statistical noise" and real gains, and that they "increase the chances of exaggerated findings" (https://arxiv.org/abs/2010.06595). Miller makes power analysis one of five recommendations: "Using power analysis to determine whether an eval (or a random subsample) is capable of testing a hypothesis". Bjarnason et al. give the agent-eval numbers: at their median variance a 2-point improvement on SWE-bench Verified needs about 9 full runs and a 1-point improvement about 36.

**What Auspex does.** `Tries.MinP(n, m)` is `2 / C(n+m, n)`, the smallest p two untied samples can give. `Runner.Standing`, `Configurations.Said`, `PredictionOutcomes.Compute` and the `Power` record in `Report/Answers.cs` use it to say "cannot confirm" or "could confirm a difference only if nearly every try on one side beat nearly every try on the other".

**Verdict: lacks it, should have it.** The floor is right for untied data and wrong for the data Auspex has. Worked by hand for this note: 4 against 4 Tries where six hold 10 Checks and two hold 9 has its most extreme arrangement at p = 0.43, yet `MinP(4, 4)` is 0.029 and the report says the counts could confirm. The smallest version: after the Tries are graded, compute the smallest p attainable from the pooled values as observed (the most extreme deal of the same midranks, which `MannWhitneyP` already enumerates) and use that in the `Power` note and in "cannot confirm". Before the run, keep `MinP` and say it assumes no ties.

## 5. A p-value never travels without an effect size and an interval

**Rule.** Beside every difference show how large it is, in the unit the test is about, with an interval and the counts on each side.

**What went wrong.** The American Statistical Association felt it had to say so formally in 2016: "Scientific conclusions and business or policy decisions should not be based only on whether a p-value passes a specific threshold" and "A p-value, or statistical significance, does not measure the size of an effect or the importance of a result" (https://www.amstat.org/asa/files/pdfs/p-valuestatement.pdf). Agarwal et al. (2021) showed that deep reinforcement learning papers, mostly on 3 or 5 runs, drew conclusions from point estimates that fuller analysis reversed ("der may in fact be better than otr, unlike what the reported point estimates suggest"); they "advocate for reporting interval estimates of aggregate performance" and "emphasize using statistical thinking but avoid statistical significance tests" (https://arxiv.org/abs/2108.13264, https://arxiv.org/html/2108.13264). Their headline comparison is the probability that a run of X beats a run of Y, with a stratified bootstrap interval. METR's own note shows what an honest interval looks like at agent-eval sizes: a 50% horizon of 4 hours 49 minutes with a "95% confidence interval of 1 hr 49 mins to 20 hrs 25 mins" (https://metr.org/notes/2026-01-22-time-horizon-limitations/).

**What Auspex does.** `Measure` (`Report/Tries.cs`) holds `Higher`, `Lower`, `Tied`, `Pairings`, the two medians and `Change` (the medians' relative difference). The viewer prints the pairings in a tooltip (`View/ExamPage.cs`). The sentence every reader and agent sees (`Configurations.Said`) is direction, "confirmed" or not, and the p. There is no interval anywhere, and a pooled (van Elteren) `Measure` has no medians at all.

**Verdict: lacks it, should have it.** The smallest version costs no new statistics: put the pairings in the sentence ("higher in 12 of 16 pairings, lower in 1, tied in 3"), since `Higher / Pairings` is the probability-of-superiority effect size that belongs to this test (https://en.wikipedia.org/wiki/Mann%E2%80%93Whitney_U_test), and print both sides' range, which `Spread` already has. An interval is the second step: an exact interval for the shift is what R's `conf.int` gives, and that needs care with ties.

## 6. Know what Mann–Whitney tests: whether one side tends to be higher, not medians or means

**Rule.** Describe a Mann–Whitney result as "a Try of A tends to hold more than a Try of B", and do not describe its size by a difference of medians.

**What went wrong.** The test "produces a statistically significant result when the medians of the two groups are in fact identical" in some cases, and reading it as a test of medians needs a pure location shift (https://en.wikipedia.org/wiki/Mann%E2%80%93Whitney_U_test). R's manual warns that even the estimate printed beside the test "does **not** estimate the difference in medians". Fagerland and Sandvik (2009) found that "small differences in variances and moderate degrees of skewness can produce large deviations" from the nominal error rate, and that "the problem of lack of robustness of this test is more serious than is thought to be the case" (abstract via https://www.ebi.ac.uk/europepmc/webservices/rest/search?query=EXT_ID:19247980&resultType=core&format=json). Two Configurations with the same typical Try and different spread (one reliable, one erratic) is exactly the unequal-variance case.

**What Auspex does.** `Tries.Compare` takes the direction from the pairings (`higher` against `lower`), which is the right reading. It then fills `Median`, `OtherMedian` and `Change`, and the viewer shows those as the evidence of a Prediction's outcome (`View/ExamPage.cs`, near line 257). With counts from 0 to 10 the medians often tie while the direction does not, and `Change` is null whenever the other median is zero. The doc comment says the medians "say how far, never whether".

**Verdict: lacks it, should have it.** The direction is sound; the size shown beside it is the wrong quantity for the test. The smallest version is rule 5's: lead with the pairings, keep the medians as description. A second sentence in `methods` should say that the test also reacts to a difference in spread, so "better" can mean "more consistent".

## 7. Do not add runs until the result is significant

**Rule.** Fix the number of runs before looking, or use a test built for looking; a p read after "a few more" is not the p it claims to be.

**What went wrong.** Miller (2010) simulated checking after every observation and stopping at the first p < 0.05: the false positive rate was 26.1%, "more than five times what you probably thought the significance level was", and with repeated looks "all the reported significance levels become meaningless". His rule: "Decide on a sample size in advance and wait until the experiment is over" (https://www.evanmiller.org/how-not-to-run-an-ab-test.html). Simmons, Nelson and Simonsohn (2011) named flexible data collection among the practices by which "flexibility in data collection, analysis, and reporting dramatically increases actual false-positive rates" and proposed disclosure as the "simple, low-cost" remedy (abstract via https://www.ebi.ac.uk/europepmc/webservices/rest/search?query=EXT_ID:22006061&resultType=core&format=json). The industrial answer for people who will look anyway is the always-valid p-value of Johari, Pekelis and Walsh, for tests whose users "endogenously choose samples sizes" (https://arxiv.org/abs/1512.04922).

**What Auspex does.** Nothing guards it. The Bank accepts Tries at any time, `tries` in `exam.json` can be raised after a report, and `Bank.Missing` then makes the difference. `Answers.cs` reports `TriesSince` (Tries made after an `as_of`) and a `Timing` caution when the two sides were made a day or more apart, which is about drift, not about peeking. A Prediction is marked post hoc when Tries of its Configuration predate it (`PredictionOutcomes.Compute`), but a Prediction does not say how many Tries it will be judged on, so Tries added after an unconfirmed reading do not mark it.

**Verdict: lacks it, should have it.** A sequential test is too much for 4 to 12 Tries. The smallest version follows Simmons et al.: disclosure. Let a Prediction carry the number of Tries it will be read at, and mark its outcome when it is read at any other count. For comparisons without a Prediction, add a caution when a side's counted Tries come from log entries made after a grade of the other Tries of that comparison already existed ("Tries were added after this comparison could first be read; the p assumes the count was fixed in advance").

## 8. Write the hypothesis down before the runs, and mark what was not

**Rule.** A claim made before the data is a test; a pattern found afterwards is a lead, and the report must say which it is.

**What went wrong.** Gelman and Loken (2013): "Researcher degrees of freedom can lead to a multiple comparisons problem, even in settings where researchers perform only a single analysis on their data", because the analysis chosen depended on how the data came out; "without preregistration or the equivalent, it is difficult to take p = 0.01 as evidence for much of anything" (https://sites.stat.columbia.edu/gelman/research/unpublished/p_hacking.pdf). In agent evals the forks are the metric, the Checks, the Stages kept and the Configuration compared against.

**What Auspex does.** `Exam/Predictions.cs` holds one Configuration, what it is compared with, and each expected change as a Check or a metric with a direction, with a required `written` time. `PredictionOutcomes.Compute` marks it post hoc when Tries predate it and says when the standard changed after it was pinned (`Predictions.Stamp`). The test is fixed in code, so the analysis itself has no forks.

**Verdict: has it.** The metric, the direction, the comparison and the grading standard are all pinned before the Tries, and a miss is reported as plainly as a hit. The planned number of Tries is the one fork left open (rule 7).

## 9. Count the comparisons and say the count wherever a result is shown

**Rule.** When several comparisons are tested, report how many, and either adjust or label the unadjusted ones as exploratory.

**What went wrong.** The earlier survey recorded that 3 of 8 adjacent MMLU rank gaps stopped being significant after correction for the 36 pairwise comparisons a nine-model ranking implies (`prior-art/stats.md`, evalci). Gelman and Loken's point in rule 8 is the same problem without the fishing. An Auspex Exam with two Axes of three Values, two headline metrics, three more counts (tool calls, tokens, duration) and per-Check and per-Stage breakdowns tests dozens of hypotheses per report.

**What Auspex does.** `Answers.Compare` (`Report/Answers.cs`, near line 250) lists the other comparisons against Live that have Tries on both sides and adds: "At p < 0.05 about one in twenty comparisons of things that do not differ is confirmed by chance." That caution is in `answer/1` only. The report (`Configurations.cs`, `stats.json`, `summary.md`) carries no such sentence, and the count covers only Values against Live on Checks held: not flagged steps, not tool calls, tokens or duration, and not `by_check` and `by_stage`, each of which is a `Measure` with its own `Confirmed` at 0.05.

**Verdict: lacks it, should have it.** The caution is the right idea in one place. The smallest version: say the count in the report too; count every `Measure` that carries `Confirmed`; and make `Confirmed` on `by_check` and `by_stage` descriptive only (or drop the flag there), since those are the breakdowns a reader searches after the fact. A Holm adjustment across the headline family (each Value against Live on Checks held) is the next step and is one sort and one loop. A Prediction's changes are the exception that needs no adjustment beyond their own number, because they were named in advance.

## 10. "Not confirmed" is not "the same"

**Rule.** Never word an unconfirmed difference, or a tie in a small sample, as evidence that there is no difference; showing sameness needs a margin fixed in advance and far more data.

**What went wrong.** Altman and Bland gave the rule its name in 1995, "Absence of evidence is not evidence of absence" (BMJ; record via https://www.ebi.ac.uk/europepmc/webservices/rest/search?query=EXT_ID:7647644&resultType=core&format=json). Lakens (2017): "Currently, researchers often incorrectly conclude an effect is absent based a nonsignificant result", and "Scientists should be able to provide support for the absence of a meaningful effect", which takes an equivalence test against a smallest effect of interest (abstract via the same service, EXT_ID:28736600). Miller's paper reports model pairs where "the differences on HumanEval and MGSM are not statistically significant at the 5% level"; readers of leaderboards take such pairs as tied.

**What Auspex does.** `Answers.Compare` writes: "A smaller difference would not be confirmed, and is not shown to be absent", and when the counts are too few: "\"The same\" or \"not confirmed\" here says nothing about whether there is a difference." `methods` says "A configuration with no counted try is not run, never no change". Against that, `Configurations.Said` prints "the same on correctness checks held" whenever the pairings balance, the direction word is `same`, and a Prediction's outcome is `no_effect` with "it did not happen. No difference in 4 against 4 tries" when the counts could confirm.

**Verdict: has it.** The caution is explicit and travels with the answer. Two wordings undercut it and are worth changing: "the same" for balanced pairings (say "no difference seen"), and `no_effect` for a Prediction, which states a finding the data cannot support at these counts.

## 11. Equivalence needs its own test and a stated margin

**Rule.** To claim that a cheaper Configuration is as good, test against a margin of indifference chosen beforehand.

**What went wrong.** See Lakens above: the two one-sided tests procedure exists because people kept reading p > 0.05 as equivalence.

**What Auspex does.** Nothing, on purpose: `Report/Answers.cs` says Auspex does no decision support (decision 17 of `project/plans/axes.md`).

**Verdict: lacks it, does not apply.** With 4 to 12 Tries a side no practical margin could be met, so the test would only ever answer "not shown". Rule 10's wording is the part that applies. If Exams grow to dozens of Tries this should be revisited.

## 12. Pair by task when the same tasks are run by both sides, but pair the right thing

**Rule.** When two systems answer the same questions, analyse the per-question differences; with stochastic agents, average the repeats per question first.

**What went wrong.** Miller: "We therefore recommend using the paired version of the standard error estimate wherever practicable", because question scores of frontier models correlate "between 0.3 and 0.7" and the unpaired analysis throws that away (https://www.anthropic.com/research/statistical-approach-to-model-evals). Wang (2025) adds that with stochastic models "reducing prediction noise by averaging can significantly increase statistical power", which is what makes pairing by question pay (https://arxiv.org/abs/2512.21326). Both results are about hundreds of questions.

**What Auspex does.** Tries of two Configurations are independent samples (`Tries.Compare` takes two unordered lists). Try 3 of one Configuration has no partner in the other. Settings of the other Axes are the strata of `Configurations.Stratified`, which is the same idea as pairing (compare like with like) applied where Auspex has a shared structure.

**Verdict: lacks it, does not apply.** Pairing Tries by their number would be wrong, since the numbers mean nothing. Pairing by Stage is valid (average each Stage over a Configuration's Tries, then difference), but an Exam has 1 to 6 Stages, and a paired test on 6 differences is weaker than the Try-level test. The brief's statement that the samples are independent is correct. The useful part of the idea is rule 13.

## 13. Do not let a sum hide tasks that point opposite ways

**Rule.** When an outcome is nested (Checks in Stages in Tries), either model the levels or show the per-task results beside the total and say how the total weights them.

**What went wrong.** Agarwal et al. showed that aggregate scores over a few tasks were dominated by a few of them and proposed per-task-stratified intervals and performance profiles instead. Luettgau et al. (2025) built hierarchical models for evals because "advanced AI evaluations often have a nested hierarchical structure", aimed at "low-data scenarios (e.g., < 20 data points per evaluation)" (https://arxiv.org/abs/2505.05602). METR found its aggregate fit "very sensitive" to the easiest tasks (reported in its March 2026 note, seen only through a search summary; see Not verified).

**What Auspex does.** A Try's number is `TryRow.Held`, the Checks held summed over its Stages, so a Stage with eight Checks weighs eight times a Stage with one, and on a chained Exam a Try that stops early loses every later Check at once. `StageTally.Share` (`Report/Tries.cs`) gives each Stage's share per Try, and `ByStage` in `Report/Answers.cs` compares each Stage by Mann–Whitney on that share. Nothing checks whether Stages disagree. Across settings of the other Axes Auspex does check: `Configurations.Compare` refuses to pool and says "better here, worse there", because "opposite differences would cancel".

**Verdict: lacks it, should have it.** A mixed model is out of proportion for 4 to 12 Tries and would put a fitted model between the reader and the Tries. The smallest version reuses the rule Auspex already has: when `by_stage` directions point opposite ways, say "better in Stage A, worse in Stage B" in the comparison's sentence, and state in `methods` that the total weights a Stage by its number of Checks. Ranking Tries by the mean of per-Stage shares instead of the raw sum would remove the weighting; that is a change of the headline number and needs its own decision.

## 14. Reliability is its own number

**Rule.** Report how often a task is done right every time, separately from how often it is done right on average.

**What went wrong.** Yao et al. (2024) introduced pass^k, "the chance that all k i.i.d. task trials are successful, averaged across tasks", after finding that the best agent with about 61% average success was "quite inconsistent (pass^8 <25% in retail)" (https://arxiv.org/abs/2406.12045, https://arxiv.org/html/2406.12045). Anthropic's guide gives the arithmetic: at 75% per trial "the probability of passing all three is (0.75)³ ≈ 42%" (https://www.anthropic.com/engineering/demystifying-evals-for-ai-agents). Rabanser et al. (2026): "compressing agent behavior into a single success metric obscures critical operational flaws", and "recent capability gains have only yielded small improvements in reliability" (https://arxiv.org/abs/2602.16666). Inspect now ships both reducers, `pass_at_{k}` ("Probability of at least 1 correct sample given k epochs") and `pass_k_{k}` ("Probability that all k epoch attempts succeed") (https://inspect.aisi.org.uk/metrics.html). Bjarnason et al. recommend reporting pass@k as the optimistic bound and pass^k as the pessimistic one.

**What Auspex does.** `ConfigurationTries.Passed` counts the Tries that held every correctness Check, `StageTally.Right` of `Of` counts per Stage the Tries that got it right, and `Spread` gives the lowest, middle and highest Try. So "right in 3 of 8 Tries" is in the report beside the Checks held. No comparison is made on it: `Compare` tests Checks held and flagged steps only.

**Verdict: has it.** The all-or-nothing count per Stage and per Try is shown and is the observed form of pass^k. Because Mann–Whitney also reacts to spread (rule 6), a reliability difference can already surface as "better"; saying so in `methods` is enough.

## 15. A difference between runs made under different conditions is a difference in conditions

**Rule.** Compare only runs made under matched, recorded conditions, and say so when they were not.

**What went wrong.** Anthropic (2026) measured that container resources alone moved agent scores: "the gap between the most- and least-resourced setups on Terminal-Bench 2.0 was 6 percentage points (p < 0.01)", and concluded that "leaderboard differences below 3 percentage points deserve skepticism until the eval configuration is documented and matched" (https://www.anthropic.com/engineering/infrastructure-noise). Kapoor et al. traced reproduction failures to "insufficient standardization of the benchmark", such as a rate limit in WebArena's environment. Henderson et al. (2017): "non-determinism in standard benchmark environments, combined with variance intrinsic to the methods, can make reported results tough to interpret" (https://arxiv.org/abs/1709.06560).

**What Auspex does.** A Try's record of parts (`Exam/Parts.cs`) makes a Try Stale when what the agent met has moved. `Stamp.Of` says when one Configuration's Tries came from runs under different conditions. `Answers.Compare` adds cautions when the two sides were made a day or more apart, when starts differ (`start_differs`), when a part was Kept on the author's word, and when another Axis moved together with the one compared.

**Verdict: has it.** This is the area where Auspex is ahead of the practice surveyed. A statistical point follows from it: two sides made in two batches are not exchangeable, which the permutation p assumes, and the `Timing` caution is the honest statement of that.

## Not verified

- That the van Elteren test assumes the effect has the same direction in every stratum and loses power, or cancels, when strata disagree. I believe it and Auspex's refusal to pool disagreeing settings is built on it, but I found no fetched source that states it. A search confirmed only that van Elteren (1960) proposed two weighting schemes and that the weights `1/(n+m+1)` used in `Configurations.Stratified` are the "locally best" kind (search summary of clinical trial analysis plans; not fetched).
- Divine, Norton, Barón and Juarez-Colunga (2018), "The Wilcoxon–Mann–Whitney Procedure Fails as a Test of Medians", The American Statistician. The publisher returned 403. The claim is supported here by Wikipedia and the R manual instead.
- The simulation numbers in Simmons, Nelson and Simonsohn (2011) for optional stopping. Only the abstract was read. The 26.1% figure in rule 7 is Evan Miller's.
- Altman and Bland (1995): only the title, authors and journal were confirmed; the indexed record has no abstract and bmj.com returned 403.
- That exact tests on coarse discrete data are conservative in general (true size below the nominal level). The worked 4 against 4 example in rule 4 is my own arithmetic, not a cited result.
- SWE-bench leaderboard practice of single runs: stated by Bjarnason et al. according to a search summary ("this single-run approach has become standard practice across research papers, model releases, and community leaderboards"); I did not see that sentence in the fetched text, and did not fetch the leaderboard's own rules.
- Aider's benchmark practice: the leaderboard notes page (https://aider.chat/docs/leaderboards/notes.html) says nothing about repeated runs or variance. That it reports single runs is an inference from that silence.
- METR's March 2026 note on modelling assumptions and the outside critiques of the time-horizon method (LessWrong posts) were seen only as search summaries.
- HAL (Kapoor et al. 2025): only the abstract was read ("21,730 agent rollouts across 9 models and 9 benchmarks", "a total cost of about $40,000"). I found nothing in it on repetitions per task and cite it for nothing above.
- Madaan et al. (2024), "Quantifying Variance in Evaluation Benchmarks": only the abstract was read ("we rarely quantify the variance in our evaluation benchmarks"). It concerns seed variance of trained models on large benchmarks and supports rule 2 only in general.
- The Mann–Whitney properties in rules 5 and 6 are quoted from Wikipedia and the R and SciPy manuals, not from the primary papers (Fay and Proschan 2010 was confirmed to exist; only one sentence of its abstract was read).

## Sources

All fetched on 2026-12-06 unless marked as a search summary above.

- Miller, "Adding Error Bars to Evals" (2024): https://arxiv.org/abs/2411.00640 , https://arxiv.org/html/2411.00640 , https://www.anthropic.com/research/statistical-approach-to-model-evals
- Anthropic, "Demystifying evals for AI agents" (2026-01-09): https://www.anthropic.com/engineering/demystifying-evals-for-ai-agents
- Anthropic, "Quantifying infrastructure noise in agentic coding evals" (2026-02-05): https://www.anthropic.com/engineering/infrastructure-noise
- Bjarnason, Silva, Monperrus, "On Randomness in Agentic Evals" (2026): https://arxiv.org/html/2602.07150v2
- Kapoor et al., "AI Agents That Matter" (2024): https://arxiv.org/abs/2407.01502 , https://arxiv.org/html/2407.01502
- Kapoor et al., "Holistic Agent Leaderboard" (2025): https://arxiv.org/abs/2510.11977
- Rabanser et al., "Towards a Science of AI Agent Reliability" (2026): https://arxiv.org/abs/2602.16666
- Yao et al., "τ-bench" (2024): https://arxiv.org/abs/2406.12045 , https://arxiv.org/html/2406.12045
- Kwa et al., "Measuring AI Ability to Complete Long Software Tasks" (2025): https://arxiv.org/abs/2503.14499 , https://arxiv.org/html/2503.14499
- METR, "Time horizon limitations" (2026-01-22): https://metr.org/notes/2026-01-22-time-horizon-limitations/
- Atil et al., "Non-Determinism of 'Deterministic' LLM Settings" (2024): https://arxiv.org/abs/2408.04667
- Madaan et al., "Quantifying Variance in Evaluation Benchmarks" (2024): https://arxiv.org/abs/2406.10229
- Wang, "Measuring all the noises of LLM Evals" (2025): https://arxiv.org/abs/2512.21326
- Luettgau et al., "HiBayES" (2025): https://arxiv.org/abs/2505.05602
- Agarwal et al., "Deep Reinforcement Learning at the Edge of the Statistical Precipice" (2021): https://arxiv.org/abs/2108.13264 , https://arxiv.org/html/2108.13264
- Henderson et al., "Deep Reinforcement Learning that Matters" (2017): https://arxiv.org/abs/1709.06560
- Reimers and Gurevych, "Reporting Score Distributions Makes a Difference" (2017): https://arxiv.org/abs/1707.09861
- Card et al., "With Little Power Comes Great Responsibility" (2020): https://arxiv.org/abs/2010.06595
- Gelman and Loken, "The garden of forking paths" (2013): https://sites.stat.columbia.edu/gelman/research/unpublished/p_hacking.pdf
- American Statistical Association, statement on p-values (2016): https://www.amstat.org/asa/files/pdfs/p-valuestatement.pdf
- Evan Miller, "How Not To Run an A/B Test" (2010): https://www.evanmiller.org/how-not-to-run-an-ab-test.html
- Johari, Pekelis, Walsh, "Always Valid Inference" (2015): https://arxiv.org/abs/1512.04922
- Europe PMC records (abstracts) for Lazic 2010, Lakens 2017, Altman and Bland 1995: https://www.ebi.ac.uk/europepmc/webservices/rest/search?query=EXT_ID:20074371%20OR%20EXT_ID:28736600%20OR%20EXT_ID:7647644&resultType=core&format=json
- Europe PMC records for Fay and Proschan 2010 and Fagerland and Sandvik 2009: https://www.ebi.ac.uk/europepmc/webservices/rest/search?query=EXT_ID:19247980%20OR%20EXT_ID:22006075%20OR%20EXT_ID:20414472&resultType=core&format=json
- Europe PMC record for Simmons, Nelson, Simonsohn 2011: https://www.ebi.ac.uk/europepmc/webservices/rest/search?query=EXT_ID:22006061&resultType=core&format=json
- SciPy, `mannwhitneyu`: https://docs.scipy.org/doc/scipy/reference/generated/scipy.stats.mannwhitneyu.html
- R, `wilcox.test`: https://stat.ethz.ch/R-manual/R-devel/library/stats/html/wilcox.test.html
- Wikipedia, "Mann–Whitney U test": https://en.wikipedia.org/wiki/Mann%E2%80%93Whitney_U_test
- Inspect AI, scoring metrics: https://inspect.aisi.org.uk/metrics.html (it still says an interval is "Useful for deciding, for example, whether two models' accuracy intervals overlap", the reading the earlier survey warned against)
- Aider leaderboard notes: https://aider.chat/docs/leaderboards/notes.html
