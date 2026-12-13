---
type: learnings
title: Rules others learned the hard way: what invalidates a result
created: 2026-12-06
---

# Rules others learned the hard way: what invalidates a result

Build systems and pipeline trackers were read for this, more than eval tools, because they have twenty years of
wrong cache hits behind them. Every source below was fetched on 2026-12-06; quotations came through a summarising
fetch, so check the wording at the URL before quoting it further.

What matters most for Auspex:

- The record of parts is sound for what it names. Its weakness is the same one every mature system had first:
  an input nobody declared. Bazel, Fuchsia, Turborepo and DVC all found that asking authors to declare inputs is
  not enough, and each ended by either walling the input off or observing it.
- Three things a Try meets are identified today by a name that can move while the identity stays: a git `rev`
  that is not a commit id, an image tag with packages installed at build time, and a model name.
- Hooks and a bare runner inherit the whole environment of the process. Bazel and Turborepo both moved to an
  allowlist after wrong hits and poisoned caches, and both found the change painful when it came late.
- `keep` is better than its analogues. DVC's `dvc commit` and Gradle's `upToDateWhen` record no reason and no
  scope, and their docs warn about them. Nothing to change there.
- The Stop with three answers, the Look, and labels outside every hash are the right guard against the opposite
  failure, a check so strict that people route around it.

## 1. An input the tool cannot see must be walled off or observed, never left to the author to declare

**What went wrong.** Bazel's sandboxing guide states the starting position: "Without action sandboxing, Bazel
doesn't know if a tool uses undeclared input files", and when one changes Bazel "still believes that the build is
up-to-date and won't rebuild the action"; with a shared cache, "A bad cache entry in a shared cache affects every
developer on the project" (https://bazel.build/docs/sandboxing). Fuchsia builds on Ninja, which validates nothing,
so it added a tracer that watches the files each action reads and writes and fails the build on one not declared:
"Failing to declare an input would result in failing to re-run an action"
(https://fuchsia.dev/docs/development/build/hermetic_actions). DVC has neither. In March 2022 a user changed
training code that was not listed as a dependency, deleted the outputs, and `dvc repro` and `--force-downstream`
both answered that everything was up to date; the maintainer's answer was to add the file to the dependencies
(https://discuss.dvc.org/t/dvc-repro-force-downstream-not-working/1122).

**Auspex today.** `Exam/Parts.cs` hashes each hook script and the runner script by its own file
(`FileHash(Path.Combine(exam.Dir, script))`). A hook that sources a second file, or reads anything else under the
Exam's directory, changes what the Try meets with no part moving. CLAUDE.md names this hole. The Snapshot
(`Run/Snapshot.cs`) does keep the whole Exam directory and its Fixtures for each run, so the evidence exists; it is
compared by nothing.

**Verdict: lacks it, should have it.** Tracing file access is too much for Auspex. The smallest version uses what
is already taken: when an Exam has a hook or a runner, record the Snapshot's tree id of the Exam directory (less
the definition files and what Auspex writes there) beside the record as a measured value, as `start` is, and say
"files beside the hooks differ" in `list` and as a caution in a comparison when two sides differ in it. It stales
nothing and needs no declaration.

## 2. The environment is an input: pass an allowlist, and record what is passed through

**What went wrong.** Bazel issue 7026 (opened January 2019) says it in one line: "PATH is inherently
machine-specific and as such it poisons remote caches" (https://github.com/bazelbuild/bazel/issues/7026). Bazel's
remote caching page still lists "Environment variables leaking into an action" among its known issues
(https://bazel.build/remote/caching). Turborepo had the mirror case: a variable reached a task without being in its
hash, which in the maintainers' words "could cause unintended cache hits while working locally". They added Strict
Mode in 1.10 (June 2023), where "only important system environment variables and environment variables enumerated
inside of turbo.json" reach a task (https://turborepo.dev/blog/turbo-1-10-0), and made it the default in 2.0:
"Strict Mode for environment variables is now the default, moving from Loose Mode"
(https://turborepo.dev/docs/crafting-your-repository/upgrading). Gradle's guide admits the gap for its own tasks:
Gradle "does not track changes in environment variables for tasks"
(https://docs.gradle.org/current/userguide/common_caching_problems.html).

**Auspex today.** `Run/Subprocess.cs` adds the given variables to the inherited environment
(`psi.Environment[k] = v`), so a hook (`Run/Runner.cs`, the call at line 743) and a runner script see every
variable of the shell that started `auspex run`, plus whatever `~/.config/auspex/env` loaded. The record's `sets`
part holds declared parameters only, and a secret by its variable's name. Through Harbor this is already strict:
a parameter is never put in the agent's environment and the checks get a compiled `env.sh`.

**Verdict: lacks it, should have it.** The smallest version: start hooks and the runner with `AUSPEX_*`, `PATH`,
`HOME`, the locale and the engine's runtime variables, plus names the Exam declares to pass through; put the
declared names (never values) in the record. See rule 12 for how to bring it in: Bazel flipped its equivalent on
by default in 0.21, broke CI on two platforms, reverted, and only flipped it again in 9.0, almost seven years on.

## 3. A name that can move is not an identity: identify fetched content by what was fetched

**What went wrong.** A Nix fixed-output derivation is identified by the hash its author declares. NixOS/nix issue
7999 (March 2023, still open) describes the result: "You change a source url in a fetcher (perhaps indirectly, by
changing another field such as `version`), but forget to change the hash", and then "The build silently succeeds
using the previous data, and then the problem shows up down the line". The author adds: "I think just about
everyone who writes nix derivations has tripped over this problem at least once"
(https://github.com/NixOS/nix/issues/7999,
https://discourse.nixos.org/t/solving-the-forgot-to-change-the-hash-problem/26114). A maintainer's reply says why
it has stayed: "Today, if we have something at the desired store path, we're done. Period."

**Auspex today.** A Value's files and a tree parameter from git are identified as `git:<rev>[:<paths>]`
(`Exam/Parts.cs`, `Identity`). `Exam/Axes.cs` line 362 and `Exam/Fixture.cs` line 91 require only that `rev` is
not empty; `docs/configuration.md` says "rev: sha" but nothing holds it to one. `Run/GitFiles.cs` clones once into
`.auspex/files/<rev>` and runs `git checkout <rev>`. With a branch or tag as `rev`, the clone is never fetched
again, a second machine clones a later commit, and both record the same identity. That is the Nix failure with the
roles reversed: the name stays, the content moves, nothing is Stale.

**Verdict: lacks it, should have it.** The smallest version: `Exam.Load` refuses a `rev` that is not a full commit
id and says to write the commit. The alternative, resolving the name and recording the commit in the identity, is
more code for a case nobody needs.

## 4. An image built from a tag and a package install is a different image next month: keep the built thing

**What went wrong.** Epoch AI, on running SWE-bench at scale (July 2025): "images built at different times may not
be identical, even if the Dockerfiles and local context are the same", because "the Dockerfiles do not pin versions
for dependencies", and a build stops working "if a version of some dependency becomes unavailable, or moves to
another address". Their answer was a public registry of images built once
(https://epoch.ai/blog/swebench-docker). Docker's own guide gives the mechanism: "Image tags are mutable, meaning
a publisher can update a tag to point to a new image", and a cached `apt-get update` layer means "your build can
potentially get an outdated version" (https://docs.docker.com/build/building/best-practices/).

**Auspex today.** `fixture.built` is a hash of the `image` block as written (`Exam/Parts.cs`), and through Harbor
a Try's Start is the hash of the compiled `environment/`, the build context (`Starts.OfContext`). Neither sees the
built image. `fixtures/tern-shop/fixture.json` builds `FROM python:3.13`, `fixtures/jotcli` from
`node:22-bookworm-slim`, eight Fixtures run `apt-get install jq` unpinned, and `Harbor/Compile.cs` installs
`procps` and `ripgrep` the same way. A grep of `Run/` and `Harbor/` for an image id or digest found none
recorded. Two Tries a month apart can match part for part, have one Start, and have run on different Python
patch releases. `axes-and-identity.md` already says this "can only be recorded and said"; it is not yet recorded.

**Verdict: lacks it, should have it.** The smallest version: after a Try through Harbor, write the built image's id
(what `podman image inspect` gives) and the digest the `from` tag resolved to into the Try's manifests as measured
values, never parts, and say it as `started_differently` is said: in `list`, in `stats.json`, and as a caution on a
comparison whose sides ran on different images. Pinning by digest stays the author's choice; Docker's guide is fair
about its cost ("you're opting out of automated security fixes").

## 5. The model behind a name moves: record the model that answered

**What went wrong.** Chen, Zaharia and Zou (July 2023) measured one named service three months apart: "GPT-4
(March 2023) was reasonable at identifying prime vs. composite numbers (84% accuracy)" but "GPT-4 (June 2023) was
poor on these same questions (51% accuracy)", and concluded that "the behavior of the 'same' LLM service can change
substantially in a relatively short amount of time" (https://arxiv.org/abs/2307.09009). Vendors now say which of
their names are fixed; Anthropic's page states "Every Claude model ID is a pinned snapshot" and that an older alias
"is a convenience pointer that resolves to the dated ID"
(https://platform.claude.com/docs/en/about-claude/models/overview). A name passed through a gateway, a router or a
local server carries no such promise.

**Auspex today.** The `who` part holds the model as the Exam writes it (`Parts.WhoOf`). A grep of `Run/`, `Grade/`
and `Report/` found `model_name` only where the Harbor job is compiled (`Harbor/Compile.cs` line 305); I found no
place that reads back the model id the provider's responses name.

**Verdict: lacks it, should have it.** The smallest version: where a trajectory or nb's JSONL carries the model id
of a response, lift the distinct ids into `core.json` or the manifest as a measured value, and say when one
Configuration's Tries, or the two sides' on an Axis other than the assistant's, were answered by different ids.

## 6. Every setting that changes what the agent meets belongs in the identity, including the ones on the machine

**What went wrong.** promptfoo issue 1492 (August 2024): "the python provider is using the prompt as the cache
key, and not the params", so "it's not caching different parameters in different keys, which is causing incorrect
cache hits" (https://github.com/promptfoo/promptfoo/issues/1492). Inspect's eval sets pair a task with its earlier
log by an identifier, and that identifier has needed fields added after the fact: issue 2784 (November 2025),
"eval_set task_identifier should include model_args", reports that tasks differing only in model arguments "have
the same identifier", and notes that an earlier change had added the generate config the same way
(https://github.com/UKGovernmentBEIS/inspect_ai/issues/2784). It was closed the next day by PR 2790
(read 2026-12-09).

**Auspex today.** `who` is the agent, its version, the harness, provider, model and route. What the machine's
files add is in no part, by the rule that nothing of the machine goes in the record: `auspex.json`
`agents.codex.config` (a Codex `config.toml`; CLAUDE.md gives `web_search = "disabled"` and
`multi_agent = false` as its use), `agents.<agent>.base_url`, and the provider's entry in `nb.json`. The
manifest keeps each attempt's agent kwargs and environment (`Run/Runner.cs`, `AgentTrial`), so some of it is on
disk, compared by nothing. Two machines, or one machine before and after an edit to `auspex.json`, make Tries
that match and met different agents.

**Verdict: lacks it, should have it.** The rule that the record is the same on two machines is right and should
stay. The smallest version treats these as conditions of a run: hash the agent's config file and the provider
entry with secrets removed into the log entry, and let the stamp's `mixed` and a comparison's cautions say when
they differ. Whether tool settings such as web search should instead be the Exam's is a design question this
leaves open.

## 7. The tool's own version is an input: record it with every result, and decide on purpose whether it invalidates

**What went wrong.** Build tools settled this early and each differently. Gradle: "Gradle also considers the
*code* of the task as part of the inputs to the task"
(https://docs.gradle.org/current/userguide/incremental_build.html). ccache "includes the modification time
('mtime') and size of the compiler in the hash to ensure that results retrieved from the cache are accurate"
(https://ccache.dev/manual/latest.html). Eval tools met it later. The Inspect Evals guide on comparing over time:
"Upgrading inspect-evals can change evaluation results due to bug fixes, timeout adjustments, or dataset changes",
and "Without version-aware evaluation, score changes may be incorrectly attributed to model improvements rather
than changes in the evaluation itself"
(https://ukgovernmentbeis.github.io/inspect_evals/guides/comparisons-across-time.html). Bazel shows the third
option, recorded and deliberately not invalidating: for volatile status keys "Bazel pretends that the volatile file
never changes" (https://bazel.build/docs/user-manual). Harbor does the same with itself on a resume: `job.py`
copies the `harbor` block from the existing `lock.json` before comparing locks, so a newer Harbor does not refuse
(https://github.com/harbor-framework/harbor, `src/harbor/job.py` and `src/harbor/models/job/lock.py`).

**Auspex today.** A vendor agent's version is in `who`, so it stales. Auspex's, nb's and Harbor's versions are
in every log entry (`versions`), and `Report/Stamp.cs` says `mixed` when one Configuration's Tries came from runs
that differ in one. Friction rules and the standard carry versions of their own.

**Verdict: has it.** One gap, found by grep and not by reading every path: `mixed` appears only in
`Report/Stamp.cs`, and it is per Configuration, so a comparison whose two sides were each made under one version,
but not the same one, seems to carry no caution. If that is so, a caution there is the whole fix.

## 8. An override that says "treat this as up to date" needs a reason, a scope, an end, and a mark on every number

**What went wrong.** DVC's `dvc commit` exists "to force accepting these new versions without having to execute
stage commands", for edits such as comments, and its page warns that "DVC can't guarantee reproducibility in those
cases" (https://doc.dvc.org/command-reference/commit). It rewrites `dvc.lock` to the new hashes; the page describes
no record that the stage was accepted and not run, and no reason. Gradle's guide calls misuse of its equivalent a
"common mistake" (`upToDateWhen()`), and its newer annotation demands a reason in the code:
`@UntrackedTask(because = "Git tracks the state")`
(https://docs.gradle.org/current/userguide/incremental_build.html). Fuchsia's suppression, `hermetic_deps = false`,
is by convention accompanied by a TODO pointing to a bug and is meant to be removed
(https://fuchsia.dev/docs/development/build/hermetic_actions).

**Auspex today.** `auspex keep` refuses without `--reason` and writes `kept.json` with the part, its two hashes,
`by` (`word` or `measurement`), the reason and the date (`Exam/Kept.cs`). It narrows by `--configuration` and
`--value`. An entry stops applying when the part moves again (`Kept.Idle`, said by `list`). The reason travels in
`list`, `stats.json`, `summary.md` and every comparison's cautions (docs/cli.md, "When no try matches"), and
`build` replaces the word with a measurement where it can.

**Verdict: has it.** This is stricter than any of the three above. The one thing the others' history suggests
watching is volume: an Exam with many entries by word is the sign that a part is too coarse.

## 9. Fix the inputs before the work starts, because they change while it runs

**What went wrong.** Bazel issue 3360, "Important race condition when using remote cache without remote build",
was opened in July 2017: a source file edited during a build is hashed before and compiled after, so the uploaded
result's "contents do not match what would have been built from those input files", and other developers download
it. The guard (`--guard_against_concurrent_changes=lite`) became the default in Bazel 8.3, in 2025
(https://github.com/bazelbuild/bazel/issues/3360). The caching page still warns: "When an input file is modified
during a build, Bazel might upload invalid results to the remote cache" (https://bazel.build/remote/caching).

**Auspex today.** `Runner.Start` takes the Snapshot before anything is made, and `met.json` is written before a
Try's first Stage from the log entry's record. The checkout of each Try is made from the files on disk at that
moment, so an edit to a Fixture during a long run reaches the later Tries under the earlier record; but a bare
Try's Start is the git tree after the setup commit, so those Tries show as started differently
(`Starts.Spread`, CLAUDE.md "Where a try started is measured, never met"). Through Harbor a Configuration is
compiled once per run.

**Verdict: has it.** The race is detected by measurement and said, which is what Bazel took eight years to add.
An edited hook during a run is the uncovered case, and rule 1's measured value would cover it.

## 10. Nothing of the machine goes in an identity

**What went wrong.** Mozilla bug 1316329: Firefox's Windows builds had "zero cache hits because the working
directory" of each task "contains the Task ID, and sccache uses the full compiler commandline as an input to the
hash". The fix was to build through a symlink at a fixed path
(https://bugzilla.mozilla.org/show_bug.cgi?id=1316329). ccache carries both sides of it in its manual: by default
it "will include the current working directory (CWD) in the hash", and `base_dir`, which rewrites paths so two
users hit the same entries, is described as "kind of a brittle hack" (https://ccache.dev/manual/latest.html).

**Auspex today.** The record holds a tree by content or `git:<rev>`, a secret by its variable's name, and the
relay's host directory as a fixed word (`Run/Starts.cs`); `PartsTests` holds two roots to one record. `publish`
replaces the machine's name, home and root.

**Verdict: has it.**

## 11. Compare content, never modification times

**What went wrong.** rust-lang/cargo issue 8100 (April 2020), "Cargo occasionally fails to detect changed source
code files": the reporter had to "run `cargo clean`, then recompile to have my changes recognised". A maintainer
explained: "Cargo only tracks mtimes, and the 'orig' main has an mtime older than the last build"
(https://github.com/rust-lang/cargo/issues/8100). ccache's default compiler check is mtime and size for speed, and
its looser settings list the cost: "May miss content changes with identical timestamps"
(https://ccache.dev/manual/latest.html).

**Auspex today.** Every part is a short JSON or a SHA-256 of content (`Exam/Parts.cs`, `Exam/Tree.cs`), and
`Tree.Litter` keeps tool caches out of every hash.

**Verdict: has it.**

## 12. A check that is too strict gets switched off: give a graded answer, and bring new strictness in by warning first

**What went wrong.** Bazel turned `--incompatible_strict_action_env` on by default in 0.21 (late 2018). It broke
CI on macOS and Windows, was reverted with a flag, and the default was not flipped again until Bazel 9.0 in
November 2025 (https://github.com/bazelbuild/bazel/issues/7026). Gradle chose to under-invalidate on purpose and
says so: "Gradle tracks only the major version of Java as an input", because "Treating the minor number as an
input can decrease the likelihood of a cache hit for developer builds"
(https://docs.gradle.org/current/userguide/common_caching_problems.html). Turborepo shipped Strict Mode as an
option a year before making it the default, with a flag "to incrementally migrate"
(https://turborepo.dev/docs/crafting-your-repository/upgrading).

**Auspex today.** A part that moves is named, with its value then and now. Words for a reader (`about`, `note`,
`why`, labels) and the standard are in no part. The Stop asks a question with three answers and exit code 3,
`run --look` never stops, and `list`, `grade` and `report` never stop (docs/cli.md, "When no try matches"). A Stage
taken out makes Orphaned attempts and stales nothing.

**Verdict: has it.** It bears on rules 1 to 6: each should arrive as a measured value that is said, and stale or
stop nothing until it has been lived with. The Start and the uncommitted mark already work that way.

## 13. Limits are part of what was measured

**What went wrong.** Terminal-Bench's leaderboard update reports that one submission "modified timeouts in their
original Terminal-Bench 1.0 submission" and that its authors did not know this counted as altering the benchmark;
the maintainers now define cheating as altering the benchmark to give an agent an advantage and require a
trajectory for every passing trial (https://www.tbench.ai/news/leaderboard-integrity-update). The Inspect Evals
guide gives the innocent form: after a timeout was raised, "The score improvement from GPT-4o to GPT-5 could be
partly or wholly attributable to the longer timeout rather than model capability"
(https://ukgovernmentbeis.github.io/inspect_evals/guides/comparisons-across-time.html). Their rule is a
comparability number in the task's version that authors must bump by hand, which `axes-and-identity.md` already
notes fails silently when forgotten.

**Auspex today.** `limits` is a part for a Try through Harbor, `chained`, `oracle`, `nb.runner` and `nb.mounts` are
parts (`Parts.HowItRuns`), and a bare Try's budgets are in `program`, which is a part.

**Verdict: has it.** By content, with no number for an author to forget.

## 14. A shared store of results takes writes only from a producer whose inputs are known

**What went wrong.** Bazel's caching guide: "Take care in who has the ability to write to the remote cache. You may
want only your CI system to be able to write to the remote cache." The same page explains why a bad entry is hard
to undo: outputs are stored by name and hash, so nothing says which build produced one, and the remedy offered for
a poisoned cache is to delete all of it (https://bazel.build/remote/caching). The sandboxing guide adds that wiping
a remote cache "is not a feasible solution" (https://bazel.build/docs/sandboxing).

**Auspex today.** Every Try belongs to a log entry that records the machine, the versions and the Snapshot's ref.
A Try made while files were not committed is counted and marked wherever it is read, and `publish` leaves it out
and says so (`Run/Uncommitted.cs`, `Publish/Publish.cs`). A published root is read back as a Bank before it is
moved in.

**Verdict: has it.** Unlike a build cache, each Try can be traced to its run, so one bad run can be taken out
without emptying the Bank.

## 15. Normalise what the operating system does to file bytes

**What went wrong.** Gradle's list of caching problems across machines: with line endings converted on checkout,
"compilation outputs can't be re-used on Windows since the input sources are different"; "running the same build
on machines with different file encoding can yield different outputs"; tasks with symbolic links among their
inputs "will not be cached between Windows and Linux"
(https://docs.gradle.org/current/userguide/common_caching_problems.html).

**Auspex today.** Trees are hashed by the bytes on disk (`Exam/Tree.cs`). Nothing normalises line endings.

**Verdict: lacks it, does not apply.** The one engine is rootless podman on Arch and Ubuntu, and macOS and Windows
are not run (CLAUDE.md, "Built to be built on"). If a second operating system is ever added, this is the first
thing that will make two machines disagree about a record.

## Not verified

- That Bazel 0.21 was released in late 2018 and that the first flip was made by issue 6648: taken from the text of
  issue 7026, the release itself was not read.
- That Nix's sandbox became the default on Linux with NixOS 17.09: from a search result naming the NixOS wiki, the
  page was not fetched, and no rule above rests on it.
- That Harbor refuses a resume whose task digest moved: `lock.py` and the lines of `job.py` that compare
  `lock.json` and raise were read through the GitHub API; the documentation page for it was not found
  (`docs.harborframework.com/core-concepts/jobs/configs` does not mention the lock).
- The official SWE-bench note on moving its harness to containers (June 2024): the URL I had for it returned 404.
  Rule 4 rests on Epoch AI's post alone.
- Cargo's fingerprint including a hash of the rustc version: from a search result quoting Cargo's source docs; the
  page I fetched returned 404, so rule 7 does not cite it.
- Whether a provider's responses name a model id that Auspex's ingest could read, for each agent it runs: I found
  no code reading one, but did not open a trajectory to see what is there.
- Whether `compare` carries a caution when its two sides were made under different versions (rule 7): judged from
  a grep for "mixed" in `Report/`, not from reading `Report/Answers.cs` and `Report/Configurations.cs` whole.
- The Terminal-Bench update carries no date on its page.
- No write-up was found of a wrong decision made from a stale eval result in an eval tool. The eval-tool sources
  here are issue reports and guides, not postmortems.

## Sources

Bazel: https://bazel.build/docs/sandboxing, https://bazel.build/remote/caching,
https://bazel.build/basics/hermeticity, https://bazel.build/docs/user-manual (workspace status),
https://github.com/bazelbuild/bazel/issues/7026, https://github.com/bazelbuild/bazel/issues/3360.

Nix: https://github.com/NixOS/nix/issues/7999,
https://discourse.nixos.org/t/solving-the-forgot-to-change-the-hash-problem/26114,
https://www.tweag.io/blog/2020-05-25-flakes/ (read, not quoted: why flakes lock every input),
https://discourse.nixos.org/t/the-nix-sandbox-is-a-hidden-input/79269 (read, not quoted).

DVC: https://doc.dvc.org/command-reference/commit,
https://discuss.dvc.org/t/dvc-repro-force-downstream-not-working/1122,
https://github.com/treeverse/dvc/issues/4428 (read, not quoted: the run cache restoring what a stage said not to
cache).

Gradle, Turborepo, ccache, sccache, Cargo, Docker, Fuchsia:
https://docs.gradle.org/current/userguide/common_caching_problems.html,
https://docs.gradle.org/current/userguide/incremental_build.html,
https://docs.gradle.org/current/userguide/build_cache_concepts.html,
https://turborepo.dev/blog/turbo-1-10-0, https://turborepo.dev/docs/crafting-your-repository/upgrading,
https://ccache.dev/manual/latest.html, https://bugzilla.mozilla.org/show_bug.cgi?id=1316329,
https://github.com/rust-lang/cargo/issues/8100, https://docs.docker.com/build/building/best-practices/,
https://fuchsia.dev/docs/development/build/hermetic_actions,
https://reproducible-builds.org/docs/source-date-epoch/ (read, not quoted).

Eval tools and models: https://epoch.ai/blog/swebench-docker,
https://www.tbench.ai/news/leaderboard-integrity-update,
https://ukgovernmentbeis.github.io/inspect_evals/guides/comparisons-across-time.html,
https://inspect.aisi.org.uk/eval-sets.html, https://inspect.aisi.org.uk/CHANGELOG.html (first 100,000 characters),
https://github.com/UKGovernmentBEIS/inspect_ai/issues/2784,
https://github.com/promptfoo/promptfoo/issues/1492, https://github.com/promptfoo/promptfoo/pull/1493,
https://github.com/harbor-framework/harbor (`src/harbor/models/job/lock.py`, `src/harbor/job.py`),
https://arxiv.org/abs/2307.09009, https://platform.claude.com/docs/en/about-claude/models/overview.
