---
type: learnings
title: What we learned building this
created: 2026-09-17
---

# What we learned building this

Written after the fact, recording what the runs said rather than what the plans
hoped. Negative results belong here as much as wins: a technique that did not
survive contact with a real nb log is worth more to the next reader than one
that did.

| document | what it covers |
|---|---|
| [prior-art.md](prior-art.md) | The research pass. What eval frameworks, trackers, the judge literature, small-N statistics and readout conventions already solved, the four things none of them did, and the three decisions that follow. Raw findings with URLs under `prior-art/`. |
| [test-framework-patterns.md](test-framework-patterns.md) | What xUnit, pytest, JUnit, snapshot testers and flaky-test conventions lend an eval runner: ids, fixtures, three outcomes, record-review-approve. And the one mismatch none of them can paper over. |
| [ci-distribution.md](ci-distribution.md) | How other repos pull proctor and nb into GitHub Actions: nuget.org tool packages pinned in a manifest, a thin composite action, report-don't-gate. And what nb needs first. |
| [sharing-reports-in-slack.md](sharing-reports-in-slack.md) | A `report.html` attached in Slack renders as a page, script and all, since about June 2026. Slack does not document it and the rollout is uneven, so tell users "may render, download always works", keep the report readable without JS, and a list of hand tests for what is still open. |
| [where-runs-live.md](where-runs-live.md) | Commit the definitions and the report, archive transcripts to a bucket in the on-disk layout, never LFS. The `archive` and `fetch` verbs. |
| [name-collisions.md](name-collisions.md) | The name "proctor" checked against evals, o11y and package registries on 2026-09-17. Kept. Bare `Proctor` is taken on nuget.org, PyPI and npm; publish as `Dreamlands.Proctor` if ever. |
| [nb-coupling.md](nb-coupling.md) | How much of proctor is nb-shaped, measured: ~110 of 1,924 lines. What a modular harness or an nb-as-orchestrator would cost, why `program.nb` is the expensive part, and why an arm labelled `claude-code` is the real exposure. |
| [jev-judges.md](jev-judges.md) | First pass on TypeSafe's Jev and the System One shape as proctor's judge: what the independent evaluations actually say, why it cannot quote evidence and what to do instead, the MIT clones that run it locally, and Cloudflare's `typesafe/jev` binding. Open line in [../plans/jev-judge-research.md](../plans/jev-judge-research.md). |
| [raven-whole-try-questions.md](raven-whole-try-questions.md) | LangChain's Raven-1 tried on whole trajectories (2026-12-23). No use as a Check: Clef over our windows found every case and Raven missed some, confidently. Possibly useful as a smart grep over a Bank, for choosing which Tries to open; what to test before building that. |
| [respondent-disclosure.md](respondent-disclosure.md) | Why a cooperative person does not give a fact they hold when asked broadly, from the human literature (witness and clinical interviewing, surveys, expert and requirements elicitation, pragmatics), read on 2026-12-27 for the oracle. A broad prompt gets a minority of what is held and "anything else?" at most one item; nine access conditions with their evidence, mapped onto nb's reveal rules, the gaps, and what not to copy from people. Inferences for discussion; nothing built. Beside [user-simulation.md](user-simulation.md), which covers the simulators. |
| [two-modes-and-baselines.md](../archive/two-modes-and-baselines.md) | An interview with a working agent bench in industry, anonymised: a baseline is pinned cells not pinned numbers, explore and guard are two different modes, grade the final state and not the transcript, expectations live with the fixture, and isolation is verified rather than enforced. |
| [harbor.md](harbor.md) | Harbor, the Terminal-Bench 2.0 harness, read against proctor on 2026-10-12. It already is most of `agent-neutral-runs.md` (containers, network policy per phase, real cc/Codex/Qwen Code with pinned versions, ATIF, regrade), and it stops at a mean reward. Proctor is the layer above: roles, intervals, baselines, the report. nb stays for custom harnesses and tool-less tests. An integration shape, the risks, and the spike that would settle it. |
| [engines-diy.md](engines-diy.md) | A brain dump for an agent asked to keep Docker working, bring Modal back or try an engine nobody has run: the six things proctor needs to be true on an engine, where the engine shows in the code, what each engine cost, and how to check one for free. Written the day the core was cut to rootless podman; raw material for a recipe. |
| [viewer-on-vercel.md](viewer-on-vercel.md) | Whether the viewer can be hosted on Vercel (2026-11-29, docs only, nothing tried): yes, most likely, as the same container through Vercel's Container Runtime (Beta). It needs a port change and a build file, and two questions are open: why the tries read as stale when a registry builds the image, and how long a cold start takes. The fallback is a static export, which would mean turning query-string pages into paths. |
| [scope.md](scope.md) | Microsoft's Scope (2026-10-19) read against proctor: a product team's agent-experience platform that judges everything with a model and reports fractions. What to take (check dependencies, ATIF as the one format, cost with provenance), what to leave (personas, the platform), and why the oracle has to move up into proctor now that agent arms run through Harbor. |
| [axes-and-identity.md](axes-and-identity.md) | Issues 21 and 22 looked into (2026-12-04): which edits leave tries current when they should not, measured; what the axes in `exams/` are actually used for (where, who, one change); how other eval tools, benchmark trackers and git handle the same; what we take from it. Where the proposal landed on stages, and how it moved. The proposal is `../plans/whole-configurations.md`. |
| [which-surface-users-use.md](which-surface-users-use.md) | When a person stays in their coding agent and when they go to the product's own UI: a quick survey (December 2026) and the user's interviews. Almost nothing is measured, what is says it varies by person and not by task, so an Exam covers the whole job and assumes no step is left to the UI. |
