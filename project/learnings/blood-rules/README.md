---
type: learnings
title: Rules others learned the hard way
created: 2026-12-06
---

# Rules others learned the hard way

A survey of 2026-12-06, asked for by the user after the work on Axes: on
the assumption that other people have rules written in blood that Auspex
has not yet run into, read what went wrong for them and what rule each
adopted. It is a different reading from
[`../prior-art.md`](../prior-art.md) (2026-11-15), which compared tools
by feature from their docs and code. This one read issue trackers,
changelogs, postmortems, retractions and papers, in the five areas where
Auspex wrote a rule of its own since November.

| file | area | rules | has it | lacks it, should have it | does not apply |
|---|---|---|---|---|---|
| [`invalidation.md`](invalidation.md) | what invalidates a result | 15 | 8 | 6 | 1 |
| [`machine-noise.md`](machine-noise.md) | noise from the machine, not the model | 15 | 5 | 9 | 1 |
| [`wrong-checks.md`](wrong-checks.md) | Checks that are wrong | 14 | 5 | 8 | 1 |
| [`contamination.md`](contamination.md) | contamination and leaks | 13 | 5 | 7 | 1 |
| [`statistics.md`](statistics.md) | statistics across Stages and Tries | 15 | 7 | 6 | 2 |
| | | 72 | 30 | 36 | 6 |

Each rule has what went wrong and where it is written, what Auspex does
today, and a verdict. The verdicts are the reader's, not the user's:
nothing here is decided, and nothing was built.

## How far to trust it

Each file was written by one research agent in one sitting. Every rule
carries a link the agent fetched, and each file ends with what it could
not verify. Afterwards:

- **Nine claims about Auspex's own code were read against the source
  and hold:** an `error` on a correctness Check makes the Stage wrong
  (`Grade.Pass`); a git `rev` need only be non-empty (`Exam/Axes.cs`,
  `Exam/Fixture.cs`); Tries are made one Configuration after another
  (`Bank.Missing`); the compiled `task.toml` sets no CPU or memory; a
  vendor agent's non-zero exit is a completed `agent_error` Attempt
  (`Run/Ingest.cs`); hooks inherit the whole environment
  (`Run/Subprocess.cs`); `Tries.MinP` assumes no ties; the `code-change`
  shakedown asserts nothing and its `acceptance.sh` passes a Stage with
  no acceptance tests; a bare checkout of a `source.git` Fixture keeps
  the whole clone (`Checkout.Base`).
- **Four citations were fetched again by another reader and hold:**
  Anthropic's post on infrastructure noise (5 February 2026: 6 points on
  Terminal-Bench 2.0 from resources alone), Abedi and Brecht at ICPE
  2017 (two identical systems reported as 38% apart when trials are not
  interleaved), OpenAI's audit of SWE-bench Verified (23 February 2026:
  59.4% of 138 audited problems with material issues), and NixOS/nix
  issue 7999 (open since March 2023).
- **The rest is unchecked.** The agents' fetch tool summarises pages, so
  a quotation's wording should be read at its link before it is repeated
  anywhere. Each file's "Not verified" list is the place to start.

Three statements in the briefs the agents were given were wrong, and the
files correct them: an errored correctness Check is not undecided; a
caution about multiple comparisons does exist, in `compare`; and "the
Checks are unreachable from the work directory by construction" holds
through Harbor or inside a runner's container, not for a bare run with
no runner.

## The 36 that Auspex lacks, in three groups

The order within a group is by how much a wrong number it prevents for
how little work. It is a first sort for the user to argue with.

### A number can be wrong today, and the fix is small

Built on 2026-12-06: 1 to 4. For 3, `acceptance` no longer applies in
`ledger` (its `when`), the script exits 3 where it finds no tests, and
the shakedown exits 1 when a Stage comes out other than expected; the
change outdates the script Checks of any Try of `code-change` made
through Harbor before it. Not built: 5, which is a decision.

1. **A git `rev` that is a branch or a tag is accepted as a pin**
   (invalidation 3). The content moves under the same identity and
   nothing goes Stale. Refuse a `rev` that is not a full commit id.
2. **A bare Try of a `source.git` Fixture has the upstream's whole
   history, and its remote** (contamination 1): the leak SWE-bench
   shipped. No shipped Exam is exposed, since `nb-changes` runs through
   Harbor, which removes `.git`. Remove it and start a fresh repository
   in `Checkout.Base` too.
3. **A Check with nothing to check passes** (wrong-checks 5):
   `exams/code-change/checks/acceptance.sh` exits 0 for a Stage with no
   acceptance tests, and that Exam's shakedown asserts nothing. It is
   the Exam an author copies from.
4. **The report says counts of Tries "could confirm" when, with ties,
   they cannot** (statistics 4): `Tries.MinP` is the best case with no
   two Tries alike, and near the ceiling most Tries are alike.
5. **A Check that broke counts against the agent** (wrong-checks 8), and
   **so does a provider outage in the middle of a vendor agent's work**
   (machine-noise 4). Both are decisions about where infrastructure
   ends, and both are made the other way for bare nb.

### Nothing is wrong yet, but nothing would show it: record and say

6. **Resource limits and the machine** (machine-noise 1, 10): none is
   set in the compiled task and none is recorded.
7. **What actually answered and what was actually built**
   (invalidation 4, 5; machine-noise 13, 14): the model id the provider
   served, the digest the base image resolved to.
8. **The machine's settings the agent meets** (invalidation 6):
   `agents.codex.config`, the base URL, the nb provider entry are in no
   part and compared by nothing.
9. **Who timed out, per side of a comparison** (machine-noise 6).
10. **A bare Try with no runner, said as the uncommitted mark is said**
    (contamination 4).
11. **Something beside the p** (statistics 5, 6): the pairings are
    computed and reach only a tooltip; there is no interval.
12. **The count of comparisons, in the report and over every number
    marked confirmed** (statistics 9).
13. **Stages that point opposite ways under one sum** (statistics 13).
14. **A correctness Check nobody ever held, or nobody ever failed**
    (wrong-checks 10), and **a judge model that changed under the same
    standard** (wrong-checks 13).
15. **Tries added after a comparison could first be read**
    (statistics 7): a planned count on the Prediction, and a caution.

### New machinery, each a design of its own

16. **Prove the Checks, by the tool, on record** (wrong-checks 1, 3, 7;
    machine-noise 12): a reference solution passes, doing nothing
    fails, planted wrong solutions fail, and the same work graded twice
    gives the same verdict. Today it is a convention per Exam.
17. **Interleave the sides of a comparison in randomized rounds**
    (machine-noise 8).
18. **Read trajectories for cheating** (contamination 7): every source
    found cheating only by reading logs. The parts exist in friction's
    shell reader.
19. **`publish` hands out the answers** (contamination 9): reference
    solutions and acceptance tests in plain text, no canary, no
    `noindex`.
20. **An allowlist for what hooks and the bare runner inherit**
    (invalidation 1, 2), brought in as a warning first: Bazel's first
    attempt to flip that default broke CI.
21. **Stages of one Try share a container** (contamination 12), and
    **an agent past its time may still be running when the diff is
    collected** (machine-noise 7).

Three more are true and are the author's to hold, not the tool's: a
public repository at a pinned revision is in the model's training
(contamination 8), nothing the agent can see should name the evaluation
(contamination 11), and a hidden test may demand only what the prompt
asks (wrong-checks 2). They belong in `skills/auspex-exam`.

## Where Auspex is ahead

The files say so where they found it: `keep` is stricter than DVC's
`dvc commit` or Gradle's `upToDateWhen`; every grade is kept under the
standard it was graded by; judges are kept out of correctness and must
quote; through Harbor the grader is in a container of its own; a lost
Try is made again whole and never retried in part; the exact p with
ties is computed correctly.
