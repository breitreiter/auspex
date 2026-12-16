---
type: learnings
title: Build or borrow — Auspex feature by feature against Harbor, RewardKit and Harbor Hub
created: 2026-12-16
sources: Harbor v0.28.0 source and docs (src/harbor, docs-mintlify, rewardkit, harbor-hub, hosted-harbor); hub.harborframework.com and its pricing page; launch coverage of Manifest and Harbor Hub (2026-12-15/16); this repository at fec6d6a
status: an inventory for the user's decision, not a plan. Each call is a recommendation; the user's balance (2026-12-16) is to keep a tool that works the way they think, borrow from FOSS where it is sensible, and not spend a lot of time building a weak replica of a popular package
---

# Build or borrow

**Why now.** Manifest (the Terminal-Bench team, $60M seed) is positioning Harbor
Hub as the place non-data-scientists put structure around their evals and
operationalize them, towards "eval-driven software": experiments tracked over
time, releases planned on hill-climbing predictions. That is close to Auspex's
space. Auspex is a personal project with a handful of users, so the question
isn't competition. It's where Auspex should own the work and where it should
stand on what Harbor gives away.

**The test.** If Harbor shipped this next month, would ours still be worth
having? If yes, because it encodes how the user thinks evals should work,
**keep** it. If not, **borrow** it (take theirs), keep it **thin** (as little of
ours as works), or **watch** (no work now, a trigger to look again).

**Where the opinions come from** (the user, 2026-12-16). Auspex holds two, from
different places, and they aren't equally tested:

- **Read the transcripts first; correctness Checks are the lines you don't
  cross.** From Hamel Husain's writing on evals (error analysis before any
  automated check, binary pass or fail, one domain expert who decides,
  `prior-art/judges.md`). The user has worked this way for about eighteen
  months, and it keeps working. Husain still teaches it: the evals FAQ, the
  2026 talk "The Revenge of the Data Scientist", and the book with Shreya
  Shankar (O'Reilly, 2026-10), whose third chapter is error analysis.
  This is the most tested opinion in Auspex. It lives in:
  - Check roles, with correctness first;
  - yes-or-no Checks and quoted evidence;
  - Practice Tries read before a counted run;
  - `tries`, `read`, `grep` and `auspex-reading`;
  - the viewer's reading pages.
- **The experiment discipline:** the Try as the unit, a baseline, the Prediction
  first, a significance test. Claude proposed it, it's textbook practice, and
  no statistician has reviewed it. It's Auspex's own in the workflow that makes
  it unavoidable and the page that says it plainly, not in the math.

Harbor's nearest to the first is `harbor analyze`, where an agent reads each
trial and writes a verdict. In Husain's order a person reads first and a
model takes over only what the person has already labelled. So the reading
pages for a person are a keep for both reasons: the practice and the user's
craft.

The user's own order depends on the domain (2026-12-16):

- **In a tool they know,** they read every Try cold before seeing any model's
  opinion, so nothing anchors them.
- **In one they don't** (Camunda), Claude first writes an explainer of the
  domain, so the user can take part. Then Claude reads and drafts an opinion.

The two modes want different things from Auspex:

- **Cold reading:** the reading pages without any model's Analysis or
  verdict in view, until the person asks to see it.
- **The unfamiliar case:** an explainer kept apart from the opinion, so the
  person can still read between the two.

Neither is built. `plans/audit.md` (another session's proposal, not agreed)
has a neighbour, "blind reading" with the Configuration masked, which hides
*which side* a Try is on, not what a model thought of it.

**Where the user's edge is.** The user is a UX designer for analytical tools
(observability: virtualization, netflow, traces, profiling, logs). What they
bring is workflow and visualization. So the keep column leans to how a person
moves from a question to an answer, and the borrow column takes the plumbing.

## What Harbor is, at 0.28.0, beside Auspex

- **Harbor (Apache-2.0):**
  - runs agents in containers on many backends;
  - tasks with steps;
  - ATIF trajectories;
  - an offline verifier;
  - network policy per phase;
  - regrade, and `run --diff`;
  - simulated users over ACP;
  - a local viewer that compares jobs as a task-by-agent grid;
  - `metric.py` aggregation (default: the mean reward);
  - pass@k;
  - `harbor analyze`, an agent that judges a trial against a rubric (default criteria: `reward_hacking`, `task_specification`);
  - `harbor check`, an agent that reviews a task's quality;
  - `harbor lint`.
- **RewardKit (`harbor-rewardkit`, its own package):**
  - verifiers as a directory of criteria: Python functions and judge TOML files;
  - 20+ built-in criteria over files, commands, data formats, HTTP, images and trajectories;
  - LLM, agent and JEV judges, judge sampling with a median and an agreement score;
  - weighted aggregation;
  - running the agent's code as an unprivileged user;
  - output is one reward JSON.
- **Harbor Hub (hosted; Developer $0, Team $200 a month, plus usage; alpha):**
  - a registry of tasks and datasets, versioned by digest;
  - uploading and sharing job results (private, org, public);
  - hosted runs (`--launch`) and hosted regrade;
  - inference resold at cost plus 8%;
  - leaderboards (Hub computes no scores: you bring rows);
  - an MCP server so a coding agent can list and read your jobs.

**What none of it has**, as far as we read:
- a Configuration (a change to a prompt, skill, MCP server, docs or setting) as the unit compared;
- a baseline;
- a Prediction made before the Tries;
- a significance test, or any statement of whether a difference is real;
- roles for Checks;
- staleness by content;
- an account of the results tied to its evidence.

Hub's comparison is a mean per job, and its leaderboards take numbers from you.

## The inventory

### Authoring an Exam

| Auspex | Harbor's nearest | Call | Why |
|---|---|---|---|
| Exam, Stage, Scenario, Fixture (`exam.json`, `fixture.json`) | Task, steps, dataset (`task.toml`, `dataset.toml`) | **Keep** | The Exam says what is under test; a task doesn't. Auspex already compiles to a Harbor task (`Harbor/Compile.cs`), so the authoring layer is ours and the format below it is theirs. Already the right split. |
| Configurations, `from`, the one baseline, Labels | none (jobs vary agent and model; `sweeps` is RL data collection) | **Keep** | This is the idea. Nothing in Harbor compares two versions of *your* thing. |
| Predictions, their pins | none | **Keep** | The guard on hill-climbing: write down what should move before you look. Hub's bet needs it and doesn't have it. |
| The answer sheet and its reveal rules (nb) | simulated users over ACP; a free model user | **Keep** the sheet; **watch** the bridge | `learnings/user-simulation.md`: the sheet's disclosure rules are ahead of most published work. The vendor-agent gap is todo.md, "Watch". |
| `auspex-exam` skill, `auspex check` | `harbor check` (agent reviews a task), `harbor lint` | **Keep**, borrow criteria | Ours plans an Exam around a product question; theirs checks one task's hygiene. Their `task_specification` criterion (does the instruction say what the tests check?) is worth copying into the skill's review. |
| `auspex setup` (keys only) | `harbor auth`, Hub secrets | **Keep, thin** | Exists so an agent never handles a key. Small, done. |

### Running

| Auspex | Harbor's nearest | Call | Why |
|---|---|---|---|
| A Try through Harbor: compile, job, relay, interrupt, network policy | Harbor itself | **Borrowed already** | The October decision. Keep `Harbor/` and `Run/Harbor.cs` as one Harbor-facing surface and push problems upstream. Pasta, podman and gateways never reach the user. |
| The bare runner (nb as a subprocess) | none | **Keep, thin** | Fast, $0 path for nb. Don't grow it. |
| The engine: rootless podman only | Docker, Modal, Daytona, EC2, Runloop, Vercel, … and Hub's hosted runs | **Borrow** when needed | If scale is ever needed, it's Harbor's backends or Hub's `--launch`, through `harbor.engine`, never ours. |
| Snapshot, Uncommitted, Starts, Making (the lock) | none at this grain | **Keep** | What makes a Try reproducible against a git tree. Harbor versions tasks by digest, but doesn't know a work tree. |

### Grading

| Auspex | Harbor's nearest | Call | Why |
|---|---|---|---|
| Check roles (correctness, integrity, quality, observation) | one reward, or named dimensions with weights | **Keep** | A role says what a Check is for. A weighted scalar hides that an integrity failure isn't a smaller success. |
| Built-in Check vocabulary (`Grade/Checks.cs`, 751 lines) | RewardKit's 20+ built-in criteria | **Borrow**, gradually | The least distinctive code we have. New file, command, JSON or HTTP checks should be RewardKit criteria a script Check calls, not new vocabulary. Keep only what reads Auspex's windows of a transcript. |
| Script Checks in Harbor's verifier | RewardKit in `tests/` | **Borrow** the format | A script Check that runs RewardKit and maps its `reward-details.json` to Checks gives authors RewardKit's library for nothing. Changes no role or count. |
| `judge` / `decide`, verdict files with quotes, `Quote.cs` | RewardKit judges (LLM, agent, JEV), sampling, agreement | **Keep** quotes; **borrow** sampling | Quoted evidence is a rule here (no model-authored claims). Repeated sampling with an agreement score is a good idea we don't have: worth taking. |
| Grades over time (`Standard`, `when`), regrade | Harbor regrade, Hub hosted regrade | **Keep** | Ours knows which grade belongs to which version of a Check. Theirs reruns the verifier. |
| Integrity Checks against gaming | `harbor analyze` `reward_hacking` | **Watch** | Same concern. Theirs is an agent's opinion per trial; ours is a Check with a role. Their rubric text is a useful list of what to look for. |

### Which Tries count

| Auspex | Harbor's nearest | Call | Why |
|---|---|---|---|
| The Bank: current, Stale, Kept, Retired, Practice, the Stop | `run --diff` (preview reuse, regrade, rerun against earlier jobs) | **Keep**; **watch** `--diff` | Ours is per Try by content hash, across every run ever made. Theirs is job against job. Stop extending ours where `--diff` would do. |
| The Log Entry | job directory and `result.json` | **Keep** | It's the record, not a grouping. |

### The numbers

| Auspex | Harbor's nearest | Call | Why |
|---|---|---|---|
| The report (`configurations/7`): per Configuration, Checks held, cost | job stats: mean reward, pass@k, tokens, cost | **Keep** | The unit is the Try and the question is the baseline. Their mean per job is a scoreboard. |
| Comparison with the baseline, Mann–Whitney, `MinP` | none | **Keep** the workflow; the math is textbook | Whether a difference is real is what non-data-scientists need done for them, and nobody else does it. The test itself is standard, and no statistician has reviewed how Auspex uses it: Claude proposed it, and the user doesn't count statistics among their strengths (2026-12-16). What's Auspex's own is that the workflow makes the question unavoidable (a baseline, a Prediction first) and the page answers it in plain words. |
| Prediction outcomes | none | **Keep** | |
| `compare`, `coverage` (`answer/6`) | none | **Keep** | |
| The Analysis, stamped and checked | `harbor analyze` summaries (an agent, per trial) | **Keep** | Ours is one account per Exam, every claim linked to evidence and checked. Theirs is a paragraph per trial. |
| Cautions, errored Checks, agent errors | error classification in the viewer | **Keep** | |

### Reading, and agents as readers

| Auspex | Harbor's nearest | Call | Why |
|---|---|---|---|
| `tries`, `read`, `grep` and `auspex-reading` | the local viewer's trial pages; Hub's MCP (list and summarize jobs) | **Keep** | Ours lets an agent count across every Try with a command behind each number. Hub's MCP is for an agent to *look at* jobs, not answer with evidence. |
| `auspex-answers`, `auspex-analysis` skills | none | **Keep** | |
| `Ingest` and `core.json` (Auspex's own count of tools and events) | ATIF (Harbor's) | **Keep, thin** | Needed because Checks read windows of a transcript. Follows ATIF and should keep following it. |

### Sharing and the viewer

The viewer is about 2,400 lines of C# and 440 of assets (Web Awesome vendored).
It's small, and it's where the user's craft goes.

| Auspex | Harbor's nearest | Call | Why |
|---|---|---|---|
| Exam page, Configuration page, comparison, Analysis, answers, lost Tries, Stale (to design) | the local viewer's job grid; Hub's job compare (task by task, mean reward) | **Keep, and invest** | These show what only Auspex computes, and they're analytical UX: the user's trade. The best use of the user's time in the whole project. |
| A Try's Stage page (trajectory reading) | Harbor's viewer, Hub's trial view (trajectory, verifier, logs, artifacts) | **Thin** | Generic trajectory browsing is what Hub is funded to polish. Ours should show what a Check saw and where it failed, and stop there. |
| Hosting: sign-in, public exams, export, deploy | Hub sharing (private, org, public), hosted UI | **Thin** | Keep the static export (the path at work) and the simple modes; build no more access control or hosting. |
| `publish` (scrubbed, refused by the `publish` block) | `harbor upload` | **Keep**; Hub as an optional sink later | A Try's Harbor job could go to Hub on request, never the other way (the CLI never trusts a site). Outward-facing: the user decides. |
| A registry of Exams | Hub registry | **Never** | Exams are shared by git, on purpose. |
| Leaderboards | Hub leaderboards | **Never** | Auspex isn't a benchmark. |

## What this adds up to

- **Keep and invest:**
  - Configurations, the baseline and Predictions;
  - the statistics and the comparison pages;
  - roles and quoted evidence;
  - the Bank's notion of what counts;
  - the answer sheet;
  - the reading tools;
  - the analytical pages of the viewer.

  This is the experiment discipline, and it's what Hub's "eval-driven software" pitch needs and doesn't have.
- **Borrow next**, each small, in this order:
  1. RewardKit inside script Checks, mapped to Checks;
  2. judge sampling with an agreement score in `judge` and `decide`;
  3. Harbor's `task_specification` and `reward_hacking` rubric text, in the `auspex-exam` skill and in integrity Checks.
- **Thin:**
  - the Check vocabulary, from now on;
  - the bare runner;
  - trajectory rendering;
  - viewer hosting.
- **Watch:**
  - the simulated-user bridge (todo.md, "Watch");
  - `run --diff`;
  - Hub as where results get shared;
  - Hub's MCP, if it grows past listing jobs.
- **Never:** a registry, leaderboards, hosted compute, a second engine.

The shape this points at: Auspex as the experiment layer on Harbor's output,
reading what Harbor and RewardKit write and adding what they don't. If Hub wins
the plumbing, Auspex is the discipline on top of it; if it doesn't, nothing was
lost.
