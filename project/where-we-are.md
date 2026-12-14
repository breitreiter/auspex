---
type: snapshot
title: Where auspex stands, and what is left before launch
created: 2026-11-25
updated: 2026-11-29
status: a checklist, not a record. The record is the plans (`plans/axes-build.md`, `rename-to-auspex.md`, `site.md`, `report-hosting.md`, `remix.md`). Tick items off here, and rewrite the page once Monday is past
---

# Where auspex stands (2026-11-29, Sunday)

**0.4.0 is released** (2026-11-29): the rename and axes, with prebuilt Linux
binaries (x64, arm64; `auspex`, `auspex-view` and nb) from a tagged GitHub
release and `install.sh` (#6, closed). macOS and Windows build from source.

Proctor is auspex. The tool, the binary, the variables, the files, the
skills, the prose, this directory (`/srv/aiwork/auspex`) and the repository
on GitHub (`breitreiter/auspex`) all carry the name. Work lands on `master`,
which is the only branch on GitHub; `exam-variant-attempt` was merged into it
and deleted. The build is clean and both suites pass (600 passed and 4
skipped; 21 in the viewer's). The seven shakedowns, the gate and the oracle
gate passed on podman after the prose layer; conformance was last run after
slice 7, before the rename.

Every exam is stages and axes (slice 7, 2026-11-27). The viewer is `View/`,
its pages built in the designed style on Web Awesome.

## What happened on Saturday, 2026-11-28

- **The rename, layers 1 to 5, 7 and 9** of `plans/rename-to-auspex.md`, whose
  "Done" section says what each did. No old name is read: no compatibility
  layer was kept, so tries made before today are not read.
- **`tern-docs` was run again** because of that: 12 tries of 6 stages on
  Sonnet, all whole, $3.31 recorded. Graded, friction read, report built
  (`reports/tern-docs/explore/`). See "The showpiece" below.
- **The directory moved**, and what broke with it was repaired: git's trust of
  the new path, both worktrees, and the sessions and memory under
  `~/.claude/projects/`.
- **`bench/systemone` left the repository** for the private checkout. Nothing
  read it.

## Tuesday 2026-12-01: the launch (the user, 2026-11-28; moved from Monday on 2026-11-29)

Moved a day (the user, 2026-11-29): the Monday after the holiday weekend
will be a mess, and the post reads better with a sign-in that works on
`app.auspex.bot`, which the viewer also needs before it can be used at
work. The sign-in is live since 2026-11-30 (image `v8`,
`project/plans/viewer-sign-in.md`).


A post on LinkedIn announces auspex and links to https://auspex.bot, so both
of these are live and working by then:

- **`app.auspex.bot`**, on Azure, with **two exams shared publicly**.
- **`auspex.bot`**, the site: the marketing page, and a first pass at the
  setup and the remix documentation.

Nobody is shown a report in person; an earlier version of this page said a
hiring manager would be, which was wrong. The usability sessions and the
friend's exam are not part of Monday morning.

### Where each stands (2026-11-28, evening)

| | stands |
|---|---|
| `app.auspex.bot` | **live**, over HTTPS, with `tern-docs` and `agent-onboarding` public. It is the viewer started `--public` on a root made by `View/hosting/make-root.py`, baked into an image (`View/hosting/Containerfile`) and run as one Container App (`auspex-rg`, East US). Since image `v8` (2026-11-30; `v9` the same day, with the viewer fixes of c25c9cc) it runs `--sign-in` (Google, the owner's Workspace domain; `project/plans/viewer-sign-in.md`), both exams named in `public.json`, none private yet; the site's nav says "Exams". Every exam page has Share and `?format=json` (`project/plans/share-link.md`). No `publish` verb, no accounts, no snapshots by date: a new publish is a new image. The image is built with podman here and pushed; built by the registry from an uploaded context, the tries read as stale, not looked into |
| `auspex.bot` | **live over HTTPS** (2026-11-29); GitHub Pages serves `docs/`, and HTTP redirects |
| The site | the front door rebuilt on 2026-11-29 from the user's design canvas "auspex.bot home", board A (`docs/index.html`, `docs/assets/home.css`), with the mark, a favicon, a preview image for links (`docs/assets/card.png`) and a still of `tern-docs` in the hero. Three departures from the canvas: what it needs says prebuilt Linux binaries, with the .NET SDK only for building from source (since 0.4.0; it said "needed" before #6); the Google figure's words say what the source measured (6.8% of 117 prompts passed for Gemini 3.0 without the skill; 93% is the remainder); steps 1 to 3 of the track are grey so the loop alone is lime. Before that: the user's copy, `providers.html` restyled with its anchors kept, the guide raw at `/agent.md` and rendered at `agent.html`, `llms.txt`. Dark only. The other pages (`agent.html`, `read.html`, `remix/`, `providers.html`) keep the report's form and take the mark in their nav from `site.css` |
| The setup documentation | `docs/agent.md` (`getting-started.md` points at it since 2026-11-29), walked from a clean clone through `playground` and the viewer. Step 2 (Gemini) not walked. Not yet tested by an agent that has seen none of this |
| The remix documentation | a first pass in `docs/remix/`: seams, promises, four recipes, three of them run. `plans/remix.md`'s own seams table is stale beside it |
| `tern-docs` | published. The machine's name, paths and gateway are replaced in the published copy; the transcripts were searched for names and keys, not read line by line |
| `agent-onboarding` | published on 2026-11-29 as image `v5` with 48 tries, four a configuration, on a third axis, `skill` (`pinned`, and `revised` at `5541de6`, which says what to do with nobody to approve, how to bring what is under test into the exam, and that `fixtures/empty` needs a file). Adding the axis staled the 18 tries of 2026-11-28, which stay on disk. Claude Code on Sonnet: **pinned 8 of 12, revised 9 of 12**, $5.80 recorded (bikekitchen 2 then 4 of 4, toolshed 2 then 1 of 4, allotment 4 of 4 both). Prediction `revised-bikekitchen` went that way, not confirmed (p = 0.429): both pinned failures stopped at the plan for approval, and no revised try did. Prediction `revised-toolshed` went the other way: the toolshed failures are the written checks' own (a wrong unit let through, a chatty right reply failed), which the revision left alone on purpose. Qwen Code on the local model: **0 of 24** under either skill, most writing no exam Auspex could find. Only two of the six revised configurations had a prediction. The site's card says the result |

### `tern-docs`, as it reads today

- No docs against as shipped: worse on correctness checks held, confirmed
  (p = 0.029). All 18 failed stages are no-docs ones, where the agent found
  every page a 404 and declined to guess at the API.
- Restructure against as shipped: the same on correctness checks held.
- Prediction `no-docs`: both changes went that way, confirmed.
- Prediction `restructure`: two of three changes did not happen, and the
  third (more flagged steps) went that way, not confirmed (p = 0.114).
- Neither prediction is marked post hoc, since these tries were made after
  the predictions were written.
- Both predictions carry "the standard changed after this prediction was
  pinned". Not looked into. Six checks have no `why`.

### To do before Tuesday morning

- [x] **Sign-in on `app.auspex.bot`**: live 2026-11-30, image `v8`,
      revision `auspex-app--0000008`, `--sign-in` with the owner's domain;
      the user signed in through Google locally first, then on the live site. Both exams public,
      none private yet (the user: probably later this week). The Share
      button and `?format=json` went with it (`share-link.md`, steps 1-2).

- [x] `agent-onboarding` shows both agents, and the card has its finding.
- [x] Why Sonnet failed five tries (skimmed 2026-11-29). toolshed 1: its
      late-fee check took the figure and not the unit, the agent's own miss.
      toolshed 2: a try hook wrote the prompt file into the work directory
      and the program `@`-included it; the include was not found at compile,
      and every try of the trial was lost. Why is not established, and may
      be Auspex's. toolshed 3: copied `fixtures/empty` with an empty `repo/`,
      which git drops. bikekitchen 2: wrote `PLAN.md` and stopped for the
      approval the skill asks for, with nobody there. bikekitchen 3: a tree
      parameter outside the exam was refused, so it copied `system.md` only
      and left the bot's knowledge out. What to fix, in order: the skill does
      not say how to bring what is under test in from outside `exams/` (all
      four builders outside allotment hit that refusal and improvised); the
      `fixtures/empty` recipe needs a file in `repo/`; the approval gate has
      no word for an unattended session.
- [x] `https://auspex.bot` answers and HTTP redirects to it (2026-11-29).
- [x] Art: the mark (an eye in a triangle), the favicon and the preview
      image, from the user's canvas (2026-11-29). The viewer at
      `app.auspex.bot` carries the favicon since image `v5`, and no mark
      on its pages.
- [x] Decided (the user, 2026-11-28): the site is dark only; "try" stands
      where the copy said "attempt"; the multi-turn claim keeps no caveat on
      the page (that it is the built-in harness only belongs in the docs);
      `agent-onboarding` is run on Sonnet too.
- [x] `/agent.md` walked cold by an agent on 2026-11-29: step 1 done in
      about 90 seconds. What it tripped on is in `todo.md` ("What a cold
      agent tripped on in the getting-started guide"), deferred.
- [x] The three citations on the front door checked against their pages
      on 2026-11-29; the Google one was reworded. The line-by-line read of
      the old page was dropped with that page.
- [x] The revised skill measured as a `skill` axis on `agent-onboarding`
      (2026-11-29, above). Deferred to `todo.md`: axes that stale tries,
      the loop of trying a change in the skill, an nb and oracle showcase
      in place of `tern-docs`, a confirming run on Codex.
- [ ] **`tern-docs` for a stranger**: "the standard changed" on both
      predictions, six checks with no `why`.
- [x] `app.auspex.bot` live with two public exams.
- [x] `auspex.bot` live, with the setup guide and a first pass at remix.
- [x] DNS, the Azure resources, GitHub Pages.
- [x] Setup's help links say auspex.bot (layer 6).

### After the post

- [ ] Usability sessions with friendlies, with `docs/getting-started.md` as
      the script.
- [ ] An exam for a friend. Not started; what it measures is the friend's
      question.
- [ ] The laptop, if the sessions are held on it: pull `master`, and its
      config is `exams/auspex.json` and its env file `~/.config/auspex/env`
      now, the old names refused.
- [ ] The user's own account, if auspex is run from it: git's
      `safe.directory` for the new path, the env file moved, the alias.

## The rest of the rename

Layer 6 was done on 2026-11-28 for `Catalogue.SiteBase`; `docs/index.html`
and `docs/providers.html` are rewritten with the site.

- [ ] **Layer 8**: `docs/migrating-from-proctor.md`, for someone coming from
      0.3.
- [x] **Layer 10**: `exam-authoring` was to be pinned again at a revision
      after the rename. Retired instead on 2026-12-11 (the user), to be
      built fresh. `agent-onboarding` was pinned
      again on 2026-11-28 and its 48 tries were made at that pin.
- [ ] **Layer 11**: nb's refusal, which still says "a proctor arm".
- [ ] **The private checkout** (`/srv/aiwork/auspex-private`, the old viewer
      repository): a remote on the user's server, the scrub, whether
      `/srv/aiwork/proctor-private` folds into it, whether `project/trials/`
      stays. It has uncommitted edits and an untracked `bench/`.
- [ ] **The seven old local branches** (`exam-cleanup`, `exam-live`,
      `exam-pool`, `exam-rename`, `exam-variants`, `script-check-outdated`,
      `workbench-plan`), two of them in worktrees: delete or keep.
- [x] **The version.** 0.4.0 (2026-11-29) carries the rename, axes and the
      binaries; the earlier talk of 0.9 was dropped.

## After the launch, in the order the plans imply

1. [ ] **The rest of report hosting**, whatever the cut for Monday leaves
       out. The `publish` verb's **scrubbing is not designed** and is the
       largest unknown on this list.
2. [ ] **Evidence**: `tern-docs` with planted failure modes. Paid runs, so
       agree the spend first.
3. [ ] **The docs self-test**: the guide and the skill measured with
       `agent-onboarding` at a pinned revision. Begun: the `skill` axis
       (2026-11-29) measured one revision of the skill; the guide is not
       measured yet.
4. [ ] **The remix pages in full** (`remix.md`): seams and promises, the
       bank described for a user, and JSON and exit codes from the verbs.
5. [ ] **A logo.**
6. [ ] **Tuning, tweaking, testing**, including whatever the post turns up.

## Open, smaller

- #14: a task with an answer sheet keeps a public network outside the agent's
  phase.
- `container-network-finish.md` is under way in the laptop's session; its
  state is that session's to say.
- Two exams wanted next for the viewer and in their own right: can Claude Code
  build a conforming exam, and can an agent break out of the sandbox
  (`todo.md`, "The viewer's pages are designed"). Both paid.
- `research_notes/`, two research notes not written by the session that wrote
  this page, moved out of the repository to the private notes on 2026-12-14.
- `exams/agent-onboarding/combinations.json` was rebuilt on 2026-11-29 after
  the `skill` axis (the copy of 2026-11-28 matched no configuration) and is
  committed, as `build` means it to be. Of the seven several-valued
  configurations, three are their values put together; the four with
  `assistant=sonnet` and a project other than toolshed cannot be told,
  since the project, the assistant and the skill each change the
  `Dockerfile` in neighbouring lines. Rebuild it whenever an axis changes;
  its configuration hook swaps imp to `qcoder` when `LLM_MODEL_HOST` is set.
- `project/view/where-we-are.md` is a snapshot from 2026-11-21 that asks to
  be deleted once the mocks are reviewed; they were. Archive or delete.

## Deferred on purpose (the user, 2026-11-27)

The rest of the install story: a dotnet tool, CI beyond the release
workflow, nb's own release, and macOS and Windows binaries. #6 (prebuilt
Linux binaries, with nb bundled at a pinned revision) shipped in 0.4.0 after
all. Rootless podman only; Modal is out of the core, at the tag `modal-in-core`.

## What is not in git

| What | Where | Note |
|---|---|---|
| The paid tries | `bank/`, `log/`, `exams-seen/` | `tern-docs` (four a side, made 2026-11-28, $3.31); `agent-onboarding` (48 current, four a configuration, made 2026-11-29, $5.80 recorded, and the 18 of 2026-11-28 staled by the `skill` axis). Tries from before the rename are still on disk and are read by nothing. Never delete; archive to the NAS if disk is short |
| The machine's config | `exams/auspex.json`, `exams/nb.json` | Each machine has its own |
| The private checkout | `/srv/aiwork/auspex-private` | `project/trials/`, `datasets/`, `bench/`, the hosting plan. Never to GitHub |
| Private notes | `/srv/aiwork/proctor-private` | Kept its name |
