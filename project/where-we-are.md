---
type: snapshot
title: Where auspex stands, and what is left before launch
created: 2026-11-25
updated: 2026-11-28
status: a checklist, not a record. The record is the plans (`plans/axes-build.md`, `rename-to-auspex.md`, `site.md`, `report-hosting.md`, `remix.md`). Tick items off here, and rewrite the page once Monday is past
---

# Where auspex stands (2026-11-28, Saturday afternoon)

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

## What happened today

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

## Monday morning, 2026-11-30: the launch (the user, 2026-11-28)

A post on LinkedIn announces auspex and links to https://auspex.bot, so both
of these are live and working by then:

- **`app.auspex.bot`**, on Azure, with **two exams shared publicly**.
- **`auspex.bot`**, the site: the marketing page, and a first pass at the
  setup and the remix documentation.

Nobody is shown a report in person; an earlier version of this page said a
hiring manager would be, which was wrong. The usability sessions and the
friend's exam are not part of Monday morning.

### Where each stands today

| | stands | plan |
|---|---|---|
| `app.auspex.bot` | **nothing built.** No `publish` verb, no snapshot mode in the viewer, no container file for the viewer. On Azure: no resource group, and the subscription is not registered for Container Apps. No Google OAuth client. No DNS record for `app` | `plans/report-hosting.md`: decisions, and proposals not yet agreed |
| `auspex.bot` | **nothing built.** The domain answers with the registrar's parking page. GitHub Pages is not enabled on the repository. `docs/index.html` is the old proctor page | `plans/site.md`, `site-ia.md` |
| The site's copy | sections 1 to 4, 6 and 8 drafted and edited by the user | `plans/site-copy.md` |
| The setup documentation | `docs/getting-started.md`, written for a person and their agent, to be served at `/agent.md` too. Walked from a clean clone on 2026-11-28: install, setup with every job skipped, `playground` to a report and the viewer all work. Step 2 (Gemini) was not walked, having no key. The viewer was missing from it and was added | `site-ia.md`, "For your agent" |
| The remix documentation | **nothing written.** `docs/remix/` does not exist; the plan has six decisions open | `plans/remix.md` |
| The first public exam | `tern-docs`: 12 tries made today, graded, reported. Not yet read by hand for host and gateway names, which the plan asks before anything is public | below |
| The second public exam | **not chosen for certain.** The plans name `agent-onboarding`, which has no tries and waits for layer 10 of the rename | `site.md`, "Evidence" |
| A logo | none; the hat is retired | `todo.md` |
| Setup's help links | point at `https://auspex.bot/providers.html` as of today, dead until the site is up | layer 6 |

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

### To do before Monday morning

- [ ] **Agree the cut for `app.auspex.bot`.** The plan as proposed (a
      `publish` verb, content-addressed blobs, sign-in with an invite list)
      is more than a day and a half. What the post needs is two public
      exams readable without signing in.
- [ ] **What only the user can do**: the DNS records at the registrar
      (apex and `www` to GitHub Pages, `app` to Azure), a Google OAuth
      client if sign-in is in the cut, the yes to making resources on
      Azure, and the yes to turning on GitHub Pages.
- [ ] **A snapshot mode in the viewer** and a container for it.
- [ ] **The two exams published**, each read by hand first.
- [ ] **The site**: the shell on the viewer's tokens, the copy, the report
      cards linked to the public exams, `providers.html` restyled with its
      anchors kept, a placeholder mark for the logo.
- [ ] **`/agent.md`** served from `docs/getting-started.md`, and tested by
      an agent that has seen none of this.
- [ ] **A first pass at `docs/remix/`.**
- [ ] **The line-by-line read** of the page against the repository, and the
      quoted strings of the five citations checked against the live pages.
- [x] **`tern-docs` has tries the tool reads.**
- [x] **Setup's help links say auspex.bot** (layer 6).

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
- [ ] **Layer 10**: `agent-onboarding` and `exam-authoring` pinned again at a
      revision after the rename. A real try of either waits for it.
- [ ] **Layer 11**: nb's refusal, which still says "a proctor arm".
- [ ] **The private checkout** (`/srv/aiwork/auspex-private`, the old viewer
      repository): a remote on the user's server, the scrub, whether
      `/srv/aiwork/proctor-private` folds into it, whether `project/trials/`
      stays. It has uncommitted edits and an untracked `bench/`.
- [ ] **The seven old local branches** (`exam-cleanup`, `exam-live`,
      `exam-pool`, `exam-rename`, `exam-variants`, `script-check-outdated`,
      `workbench-plan`), two of them in worktrees: delete or keep.
- [ ] **The version.** One revision when the work in flight is done,
      tentatively 0.9; the rename is under "Unreleased".

## After the launch, in the order the plans imply

1. [ ] **The rest of report hosting**, whatever the cut for Monday leaves
       out. The `publish` verb's **scrubbing is not designed** and is the
       largest unknown on this list.
2. [ ] **Evidence**: `tern-docs` with planted failure modes. Paid runs, so
       agree the spend first.
3. [ ] **The docs self-test**: the guide and the skill measured with
       `agent-onboarding` at a pinned revision (layer 10 first).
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
- `research_notes/` at the root is untracked: two notes, not written by the
  session that wrote this page.

## Deferred on purpose (the user, 2026-11-27)

The install story: #6 (prebuilt binaries), a dotnet tool, CI, nb's own
release, and the .NET and sibling-nb build. It hurts, but Monday doesn't need
it. Rootless podman only; Modal is out of the core, at the tag `modal-in-core`.

## What is not in git

| What | Where | Note |
|---|---|---|
| The paid tries | `bank/`, `log/`, `exams-seen/` | `tern-docs` (four a side, made 2026-11-28, $3.31). Tries from before the rename are still on disk and are read by nothing. Never delete; archive to the NAS if disk is short |
| The machine's config | `exams/auspex.json`, `exams/nb.json` | Each machine has its own |
| The private checkout | `/srv/aiwork/auspex-private` | `project/trials/`, `datasets/`, `bench/`, the hosting plan. Never to GitHub |
| Private notes | `/srv/aiwork/proctor-private` | Kept its name |
