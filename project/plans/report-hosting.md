---
type: plan
title: Report hosting — app.auspex.bot
created: 2026-11-27
status: decisions (the user, 2026-11-27 to 29) and a proposal for the rest. Nothing built; the sign-in mode's build plan is viewer-sign-in.md
---

# Report hosting

The one part of auspex that runs somewhere other than the user's
machine: the viewer, hosted, so a report can be shared by link.

## Decided (the user, 2026-11-27)

- **`app.auspex.bot`, on Azure.**
- **Sign-in with Google**, and nothing else.
- **Invite-only alpha.** Accounts are added by hand. Someone who signs in
  with an email that isn't on the list sees a friendly page: online
  auspex is in invite-only alpha, and the tool itself is free in the
  repository (link). It is not an error page, and there is no sign-up
  form.
- **The sign-in flow (the user, 2026-11-28):**
  1. The site's home page has a "Sign in" link to the interstitial.
  2. The interstitial, `app.auspex.bot/sign-in`, says that online auspex
     is a closed beta and that the tool is free in the repository, and
     carries a standard "Sign in with Google" button.
  3. A failed sign-in comes back to the interstitial with an error above
     the button. The error says which failure it was: Google sign-in
     didn't complete, or the email isn't on the invite list (named, so a
     person who used the wrong Google account can tell).
  4. A successful sign-in goes to the account's exam list on
     `app.auspex.bot`, or to the page it was going to when sign-in was
     asked for.
- **Signing in is never needed to read a public snapshot.** A public link
  opens with no interstitial.
- **A public mode: an exam shared publicly at a stable URL**, readable
  without signing in. We need it ourselves, for the site's evidence.
- **Report hosting only.** No runs, no judges, no keys, and no model
  call on the server (the viewer makes none today).
- **A verb uploads.** Scrubbing sensitive data is pinned: hard, important,
  and not designed here (below).
- **No promise to keep enough to regrade.** The viewer is nearly the
  only reader. Keep regrade material only where it is cheap.
- ~~**The allowlist starts as a text file** in the old auspex repository.~~
  Replaced on 2026-11-29 by the list of patterns below.

## Decided (the user, 2026-11-29)

- **One feature, two deployments.** The viewer gains a third mode beside
  loopback-with-a-token and `--public`: **sign-in required**. That means
  Google sign-in in the app (ASP.NET's Google handler, not a host's built-in
  authentication, so that the mode works on any host) and a list of allowed
  patterns, `*@domain` or an exact email, given as configuration at deploy
  time. A `*@domain` line matches only when the ID token's `hd` claim is that
  domain. Exams still marked public stay readable with no sign-in.
  - **Everyone in a domain, and nothing finer** (the user, 2026-11-29,
    later the same day): the list is Workspace domains only, matched on
    `hd`, with no exact-email lines. The user's estimate is that this is
    enough for a few months, until someone wants something odd or to share
    a report outside their organisation but not publicly.
    The build plan is `viewer-sign-in.md`.
  - **`app.auspex.bot`** lists the owner's domain, which admits the same
    people as an invite list of one. The two public exams stay public.
  - **A team's own deployment**, on the host its IT controls (Vercel is one,
    `project/learnings/viewer-on-vercel.md`), lists the company's domain and
    may register its OAuth app as Internal. The case to make to IT: it holds
    no key, makes no model call, every asset is vendored so a page fetches
    nothing, and Google is the only third party.
- **Deferred until a second user wants to share reports here**: the upload
  verb, handles, each account's exam list, snapshots by date, and user
  management (`project/todo.md`, "User management for the hosted viewer").
  Until then a publish is a new image, as today. The sections below about
  those parts are still proposals for that day.

## Several people, one report (requirement; the user, 2026-11-30)

What the team viewer is for, beside sign-in: **coworkers on one project add
results to one exam's report as they make them**, each from their own
machine, without rebuilding the site and without stepping on each other.
The static export (`static-export.md`) is one exam from one bank at one
moment, and cannot do this.

So the upload, when it is built, must:

- **add, not replace**: a person's new tries join the exam's report and
  everyone else's stay;
- **merge without conflict** where nothing conflicts: tries and log entries
  are append-only directories with unique ids, so two people's tries of the
  same exam never collide by name;
- **say plainly where they do conflict**, which is the definition, not the
  tries: two people running the exam under different `exam.json`s, values or
  fixtures. Which definition the report is read against, and so which tries
  are current and which stale, is decided by the server from what was
  uploaded, and the page says whose tries are stale and why. **The latest
  upload's definition wins** (the user, 2026-11-30): an exam has no owner,
  and anyone who can upload to it can move its definition. Who may upload to
  which exam waits until someone asks for it;
- **record who added what**, so a try in the report can be traced to the
  person and machine whose bank it came from.
- **consider making an uploaded try immutable** (the user, 2026-11-30; to
  weigh when the upload is designed). A definition has many good reasons to
  change; the record of a try that was submitted has almost none. The two
  that do: **excluding** it (a disqualification, kept and marked, as
  `retired.json` marks a configuration), and **deleting** it (it holds
  something sensitive), recorded as deleted, by whom and when. Neither edits
  the try in place, and a corrected try is a new try. This already matches
  the bank, where a try is never continued, only made again whole. Grading
  is the part to settle: a grade under changed checks is added beside the
  old (`grades/`), but one under the same checks replaces its file, and
  `checks.json` is rewritten each time. On the server a regrade would have
  to be an added grade, never a changed one.

This replaces "a publish is a new image" for anyone but a single owner, and
is why the upload verb cannot wait for long once a second person runs an
exam that is hosted.

## What is uploaded (proposal)

The viewer reads, per attempt, `manifest.json`, `checks.json`,
`core.json`, `trajectory.json` and `friction.json`. Through
`View/Measured.cs` it also calls proctor's own code: `Exam.Load`,
`Bank.Of`, `Configurations.Compute`, `Answers.Compare`, `Predictions.Load`.
That code reads the exam's definition, the log entries (the bank is what
they list) and each attempt's `grades/`. It also hashes each task's
fixture *by content*, to tell current attempts from stale ones.

So the hosted copy cannot be "the bank, uploaded". If it were, the
server would need every fixture's source tree just to hash it. Instead,
**`publish` takes a snapshot on the user's machine**, where everything
is, and freezes what only that machine can work out:

- **Kept**: the exam's definition files (`exam.json`, `tasks/`,
  `variants/` or `axes`, `predictions/`, `live.json`, `retired.json`),
  each fixture's `fixture.json` without `repo/`, the log entries the
  attempts came from, and per attempt `manifest.json`, `checks.json`,
  `grades/`, `core.json`, `trajectory.json` (or `transcript.jsonl` for
  bare nb), `friction.json` and `diff.patch` (small, and half of a
  regrade if the fixture is ever uploaded too).
- **Left behind**: the work directory, `harbor/` (the job, container logs
  and verifier output), `verdicts/` (requests and responses: large, and
  they hold the judged windows again), `program.nb` and `program.jsonl`,
  every fixture's `repo/`, and stale attempts.
- **Frozen**: a `snapshot.json` (schema `snapshot/1`, per `remix.md`'s
  rule) with the exam, variant and task hashes as computed at publish
  time, the standard's hash, proctor's version, and when. The server
  takes current-or-stale from it and never hashes a fixture. A hosted
  report is therefore "as of publish", and the page says so.

The viewer gains one mode: read a snapshot in place of a root. That is
also how `project/view/demo.md`'s static read-only demo falls out. The
public mode *is* the demo, so that plan folds into this one.

## Publishing again: content-addressed, so every publish is incremental (proposal)

An exam grows: every run adds attempts. It also changes underneath:
new checks, regrades of old attempts (a new `checks.json`, another file
in `grades/`), an edited definition, and attempts that go stale. So
neither "upload everything every time" nor "upload what is new since
last time" is right. The first is wasteful, and the second misses every
regrade and edit.

What fits is **storing each file by its content hash and making a
snapshot a list of files.**

- **A blob** is one file's bytes, stored under its SHA-256
  (`blobs/<hash>`), and never changed or replaced.
- **A snapshot** is `snapshot.json`: the frozen hashes above, plus every
  path the viewer will read, each with the hash of its blob. It is small
  (a line per file) and is the only thing written in full each time.
- **`publish`** builds the list locally, asks the server which of those
  hashes it lacks, uploads only those blobs (the server checks each
  hash), then writes the snapshot and moves the exam's "latest" pointer
  to it. If an upload is cut off, nothing changes: the pointer moves
  last, and the next publish skips the blobs that already arrived.

This covers each kind of change without a special case:

| what changed | what uploads |
|---|---|
| a new run | its attempts' files; everything else is already there |
| a regrade, or a new check | each attempt's new `checks.json` and `grades/` file: a few KB each. The trajectories, nearly all the bytes, are unchanged and not sent |
| an edited definition | the changed definition files |
| attempts gone stale | nothing: they drop out of the new list. Their blobs stay while an older snapshot still lists them |
| nothing | the snapshot, and `publish` says nothing changed |

The dated snapshots cost nearly nothing, because they share blobs. A
blob no kept snapshot lists can be deleted. That collection, and how
many old snapshots to keep, is decided when storage is worth counting.

## The verb (proposal)

`auspex publish <exam> [--public]` builds the snapshot and prints what
would be sent compared with the latest: attempts added, regraded or
dropped, definition files changed, and the bytes to upload. After a
confirmation (it sends files off the machine), it uploads only those
blobs. `--yes` skips the confirmation, for an agent or a script.
Without `--yes` and without a terminal, it never waits on input: it
prints the summary, says to pass `--yes`, and exits non-zero having
sent nothing. That is the bug `jotcli` plants, and we don't ship it. Its JSON answer and exit codes are written down, again per
`remix.md`. Earlier snapshots stay reachable, unlisted, so a link to
"as of" a date keeps working.

**Scrubbing is pinned.** Until it is designed, `publish` refuses
nothing, and the confirmation names where secrets can hide: endpoints
and host names in manifests and log entries, paths, and whatever the
agent printed in a trajectory. Our own public exams are read by hand
before `--public`, as the old todo asked.

## Addresses (proposal)

- `app.auspex.bot/<handle>/<exam>`: the latest snapshot. Public or
  signed-in, by the snapshot's flag.
- `app.auspex.bot/<handle>/<exam>/<published-at>`: one snapshot, for good.
- `<handle>` is the account's, set when the account is added by hand.

## Where it runs on Azure (proposal)

The precedent is `../dreamlands` (`imp/reference/deployment_ops.md`):
a static front end, the API on Azure Functions (Consumption), and Cosmos
DB (Serverless). The viewer is ASP.NET rendered on the server, not an
API behind a static page, so Functions fits it badly. The proposal:

- **Azure Container Apps on the consumption plan, scaling to zero.**
  It is the same container the viewer builds locally. The cost is near
  nothing at this traffic, and a cold start on the first visit is
  acceptable for an alpha.
- **Built-in authentication (Easy Auth) with the Google provider**, with
  anonymous requests allowed through. The app decides: a public snapshot
  is served to anyone, everything else needs a signed-in email on the
  allowlist, and anyone else is sent to `/sign-in`, with the error when
  they did sign in. The interstitial itself is anonymous. Check
  that Easy Auth can return a failed or unlisted sign-in to our own page,
  rather than to its own error. If it can't, the Google sign-in moves into
  the app (ASP.NET's Google handler), which is a day's work.
- **Blob Storage** for snapshots. No database: the allowlist is a file
  baked into the deploy for now, and a snapshot's flag lives in its
  `snapshot.json`.
- **DNS**: `app.auspex.bot` to the Container App, and the apex to
  GitHub Pages (`site.md`).

## Open

- **Scrubbing**: what counts as sensitive, found how, and whether
  `publish` redacts or refuses.
- **Who may set `--public`**: any invited account, or only us during
  the alpha?
- **Size**: a cap per snapshot, and whether trajectories are compressed.
- **The read-only rule** (`viewer-v1-read-only`): uploading is a CLI
  write, so the hosted viewer stays read-only.
