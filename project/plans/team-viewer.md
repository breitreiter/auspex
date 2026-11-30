---
type: plan
title: The team viewer — one plan for what is hosted
created: 2026-11-30
status: the shape and five decisions agreed (the user, 2026-11-30); one question open (the shared folder). Nothing here is built beyond what "What exists" lists. It replaces the unbuilt parts of report-hosting.md, share-link.md and static-export.md, which go to the archive when step 9 is done
---

# The team viewer

One plan for the hosted viewer, written from every ask made between
2026-11-27 and 2026-11-30 (`report-hosting.md`, `viewer-sign-in.md`,
`share-link.md`, `static-export.md`, `todo.md`, `docs/team-viewer.md`,
`learnings/viewer-on-vercel.md`). Those were written one feature at a time,
each around what the last one had built, and they now disagree with each
other. This says what the whole thing is, what each earlier proposal
becomes, and the order to build it in.

## What it is for

A team runs exams on several machines. Its people, and their agents, read
one report per exam at one address, which grows as tries are made, with
nobody rebuilding a site. Some reports are public, some are sent to one
outsider for a few days, the rest are the organisation's.

## What exists (2026-11-30)

| part | state |
|---|---|
| Three modes: loopback with a token, `--public`, `--sign-in` (Google, one Workspace domain, `hd` checked) | built, live on `app.auspex.bot` (v9) |
| `public.json` (`public/1`): the exams open to anyone | built |
| `?format=json` on the exam, compare and coverage pages; Share button on public exams | built |
| `make-root.py` and `deploy.sh`: a root of what the viewer reads, scrubbed, leak-searched, baked into an image | built; Python and bash, this machine's |
| The share key (one exam, five days) | decided, not built |
| Upload, several people's tries in one report | required, not designed |
| Static export | proposed, not built |
| Handles, per-account lists, dated snapshots, blob store, user management | proposed, not built |

## Where the plans disagree

1. **A snapshot of one bank, or a report several banks add to.**
   `report-hosting.md` proposes `publish` as a frozen snapshot of one
   machine's bank (hashes computed there, blobs by content). Its own later
   section requires several people adding to one report. A snapshot cannot
   be merged: its frozen hashes are one machine's.
2. **`/<handle>/<exam>`, or an exam with no owner.** Addresses by account
   were proposed on the 27th; on the 30th an exam has no owner and anyone
   who can upload can move its definition. The pages already live at
   `/<exam>`.
3. **"A new report is a new image", or "without rebuilding the site".**
4. **"Deferred until a second user", or "cannot wait for long".**
5. **"The viewer writes nothing"** (the guide, the Vercel note's whole
   argument) against a server that accepts uploads.
6. **An uploaded try is immutable**, while `checks.json` is rewritten by
   every grade and a grade under the same checks replaces its file.
7. **Three makers of the published form**: `make-root.py`, the `publish`
   proposal's snapshot, and the export's "same root, same scrubs, leak
   search moved somewhere both can call".
8. **Found in the code, in no plan: banks do not merge today.** A try is
   keyed by configuration and number in about thirty places
   (`Bank.Of`'s lost set, `Configurations.NotGraded`, `Tries`, `Answers`,
   `Measured.Report`'s `ToDictionary`). Two people each have a try 1 of the
   same configuration. Merged, one person's lost try marks the other's
   lost, and the exam page throws. The ids are unique; the numbers are not.

## The shape

**One artifact, three ways it travels.**

The artifact is a **published root**: a directory in the layout of an
Auspex root (`exams/`, `fixtures/`, `bank/`, `log/`) that holds only what
the viewer reads, scrubbed. It is what `make-root.py` makes now. The viewer
already reads exactly this, with Auspex's own code, so there is no snapshot
format, no blob store and no second read mode.

| it travels | by | for |
|---|---|---|
| baked into an image | `deploy.sh`, as today | a report that changes rarely; a host with no disk |
| written out as pages | `auspex-view --export` | a host that serves a folder; one exam at one moment |
| **uploaded to a running viewer** | `auspex publish <exam> --to <url>` | **a team: the report grows as people make tries** |

**The viewer's store is a root.** A viewer that takes uploads serves a root
on a writable directory, and an upload is merged into it: the tries and log
entries added, the definition replaced. Every page is computed from that
root as it is now, by the code that computes it on a laptop. Current or
stale, graded or not, is worked out on the server from the latest
definition, the same way as anywhere. So "the latest upload's definition
wins" needs no rule of its own: the definition files are simply the last
ones written.

What that drops from the earlier proposals: `snapshot.json` and frozen
hashes, content-addressed blobs, handles, per-account exam lists, and
snapshots by date (`as_of` on compare and coverage already answers "as of
then" from the tries' own times).

## The parts

### 1. A try is its id (groundwork, in Auspex's core)

`BankAttempt` carries its try's id from the log entry, and everything that
groups or looks up a try does it by id. A try's number stays what it is in
the files (the number on the machine that made it, `try_number`), and what
`run` counts with on that machine. Where a page or a report says "try 3"
the pages and the report show the try's id instead (the user, 2026-11-30):
tries of a configuration are interchangeable, so a number says nothing an
id does not, and the only need is to point at one aloud. An id is
`20261129-1625-lnic`; a page shows its tail, `lnic`, with the whole id in
the address and on hover, and one more piece of the id where two tails in
an exam are the same.

- `stats.json` keeps `n` and gains the try's id beside it, so
  `configurations/1` stays readable (a field added, none changed).
- The test: make `axes-answers`' bank twice in two scratch roots
  (`make.sh`), copy one into the other, and hold `report`, `compare` and
  `coverage` to the counts of both together, with a lost try in one.

### 2. The report reads the grade under the current standard

`Results` reads `checks.json`; `Standard` already keeps the same verdicts
in `grades/<standard>.json`. The report reads the grade file of the
standard as it is now, which is what "not yet graded" already tests for.
`checks.json` stays as `grade`'s local output and is not published. Then
a try's files are of three kinds, and the kind decides what an upload may
do:

| kind | files | on the server |
|---|---|---|
| evidence | `manifest.json`, `status`, `core.json`, `trajectory.json` or `transcript.jsonl`, `diff.patch` | written once; a second upload of the same try with different bytes is refused |
| derived | `grades/<standard>.json`, `friction.json` | added; one under the same standard or rules version replaces the earlier, and the upload's record says so |
| this machine's | `checks.json`, `verdicts/`, `harbor/`, the work directory, `program.*` | never sent |

A corrected try is a new try. This is the immutability asked for on the
30th. A grade replaced under the same standard is recorded and its earlier
bytes are not kept (the user, 2026-11-30): regrading until a prediction
holds is possible, and so is inventing the findings whole, so the record of
who replaced what is the proportionate answer.

### 3. `auspex publish`: the published root, made by Auspex

`make-root.py` becomes a verb, since three things need what it makes and
its scrubs are the hard part.

```
auspex publish <exam> --dir <dest>     the published root, as files
auspex publish <exam> --to <url>       the same, sent to a viewer
```

- **What goes**: the exam's definition and its fixtures (by content, since
  the job's hash covers them), the log entries of its current tries, and
  per stage the evidence and derived files above. Current, whole, graded
  tries only. Stale and lost tries stay home.
- **Scrubbing, as far as it is designed here.** Three layers, all on the
  sending machine: only files on the list are sent; replacements declared
  in `auspex.json` (`publish.scrub`, the machine's file, never the exam's)
  are applied to `manifest.json` and `entry.json`; then everything to be
  sent is searched for the machine's name, the user's home directory, any
  declared `publish.refuse` text, and key shapes, and a hit **refuses**,
  naming the files. A trajectory is never redacted: evidence that was
  quietly edited is worse than a try left out. This is `deploy.sh`'s leak
  search, moved to where every route calls it. Reading by hand before
  something is made public stays.
- **`--to`** asks the viewer what it holds, prints what would be sent
  (tries added, grades added or replaced, whether the definition differs
  from the one there and whose tries that will stale), and sends after a
  confirmation. `--yes` skips it; with no terminal and no `--yes` it sends
  nothing and exits non-zero. Its answer is JSON as `publish/1`, with its
  exit codes written down (`remix.md`'s rules).
- `deploy.sh` calls `publish --dir`; `make-root.py` is deleted.

### 4. Keys: one signed, stateless kind, two uses

`share-link.md`'s key, generalised by one field. A key is its use, its
subject, its expiry and an HMAC over them from `AUSPEX_VIEW_SHARE_SECRET`.
Nothing is stored, a single key cannot be revoked, changing the secret
revokes all.

| use | subject | lasts | minted by | opens |
|---|---|---|---|---|
| read | one exam | 5 days | Share, on a private exam's page | that exam's pages and JSON, nothing else (`share-link.md`, steps 3 to 5, unchanged) |
| upload | the person's email | 30 days | a signed-in person, at `/upload-key` | `publish --to`, as that person |

The upload key is how a CLI acts as a person without Google's device flow
or a second OAuth client, and it is what makes "who added what" true: the
email is in the key, signed by the server. Anyone in the domain may upload
to any exam; narrower waits until someone asks (the user, 2026-11-30).

**How a person gets and sets it** (the user, 2026-11-30): in `auspex
setup`, with the viewer's address.

1. `<viewer>/upload-key`, signed in with Google as for any private page,
   has one button. Pressing it shows the key once, with a copy button and
   the date it stops working. It is a POST refused from any other origin,
   like the Share key's, and stores nothing: the viewer's pages still
   change no state.
2. `auspex setup` gains one job, **the team viewer**, skippable like the
   rest. It asks for the viewer's address, prints the address of the page
   in step 1 on a line of its own, and takes the key at a secret prompt. The address goes
   to `auspex.json` as `publish.viewer` (the machine's file, beside
   `publish.scrub`), the key to the env file as `AUSPEX_PUBLISH_KEY`,
   typed by the person and never passed through an agent or a command
   line, as a model's key is. Setup then asks the viewer whether it takes
   the key, and says the email and the date it answered with. The rerun
   menu offers the job again, which is how a key is renewed.
3. `auspex publish <exam>` with neither `--dir` nor `--to` sends to
   `publish.viewer`; `--to <url>` is for another viewer, with the same key
   refused there unless that viewer shares the secret. One key and one
   address a machine, until someone publishes to two.
4. `setup --check` says, in plain lines for an agent: whether a viewer is
   set, whether a key is, and when it expires, which is readable in the
   key itself; never the key. `--probe` asks the viewer. A key that expires
   within five days is a line there, not a `problem:`.

**The agent is told, since it is the agent that runs `publish`.** Setup
needs a terminal and a person, so every way `publish` can lack what it
needs ends in the same sentence, addressed to whoever reads the output:
ask the user to run `auspex setup` and give the team viewer its address and
an upload key, which they get at `<viewer>/upload-key`.

| what is wrong | found | exit |
|---|---|---|
| no `publish.viewer` and no `--to` | before anything is read | 2 |
| no `AUSPEX_PUBLISH_KEY` | before anything is read | 2 |
| the key has expired | on this machine, from the key | 2 |
| the viewer refuses the key (a changed secret, another viewer's key) | on the first request, before any file is sent | 2 |

The viewer's own refusal is the same words as text, with a 401, so a
script that calls it without the CLI is told too. Nothing is sent in any
of the four. `docs/cli.md`, `docs/agent.md` and the `auspex-exam` skill say
that publishing needs this one job of setup done by the person.

Later, if renewing every 30 days annoys people: the loopback hand-back
`gh` and `gcloud` use, where setup listens on a local port and the browser
returns the key with nothing pasted.

### 5. The viewer takes uploads

`auspex-view <root> --sign-in --uploads`, on a root it may write.

- **Receiving.** The files arrive in a staging directory, are checked
  (names on the list, the try ids the entry lists, evidence not already
  there with other bytes), and are moved in: tries and log entries by
  rename, then the definition. One writer at a time per exam. The exam's
  cached pages are dropped.
- **The record.** Each upload writes `uploads/<id>/upload.json`
  (`upload/1`): who, when, the exam, Auspex's version, the repository
  commit the entry recorded, the definition's hash before and after, the
  tries added, the grades replaced. Append-only, and the only thing the
  server writes that did not come from a machine.
- **What the pages say** (read-only still; the pages gain no form): on a
  try, who added it and when; on the exam, whose upload the definition is
  as of, and when tries are stale or not yet graded, whose they are and
  why, since the fix is theirs to make ("grade and publish again").
- **Public stays the deployment's.** `public.json` is edited by whoever
  runs the deployment. No upload can make anything readable by the world.
- **Taking a try out.** `auspex publish <exam> --exclude <try> --reason`
  marks it (kept, shown as excluded, in no number); `--delete <try>
  --reason` removes its files and leaves the record of who and when. Both
  are upload records. Built after the rest works.
- **With a disk, the cookie's keys persist** (in the store, outside the
  root's exams), so a deploy no longer signs everyone out. Still one
  replica.
- The server still makes no model call and holds no model key. It grades
  nothing: a grade arrives with the try.

**The host needs a disk.** A mounted volume: Azure Files on Container
Apps, a volume on anything that runs a container. A host with none (Vercel)
can run the baked image or serve the export, and cannot take uploads. No
bucket-backed store is planned (the user, 2026-11-30: Vercel is the
fallback only if the export cannot be made to work).

### 6. The static export

As `static-export.md` has it, unchanged except that its root comes from
`publish --dir`. One exam, one moment, a folder. About a day, and
independent of parts 4 and 5.

**It is the first thing a real team will live with** (the user,
2026-11-30): a company whose site already hosts uploaded folders adopts
this with no container and no Google client, so it is built before the
uploads. Its cost, as it stands, is that each exam has one owner: the
person whose bank the export is made from.

**Open: a shared folder would take that cost away.** The merge of part 5
is a function over two directories, and the server is only one caller of
it. `publish --to <directory>` could merge into a published root on a
folder the team already shares (a synced drive, a network share), and
anyone could export from that merged root. Tries and log entries are
directories with unique ids, so a syncing drive has nothing to conflict on
but the definition, where the last writer wins as on the server. It needs
part 1 (a try is its id) and no server, no key and no sign-in. Not tried;
what a syncing drive does to a half-written try is the thing to find out.

## Not in this plan

- User management finer than a domain, roles, who may upload to which
  exam, per-exam visibility inside a domain.
- "Share with a person": the dialog and a chosen expiry.
- A second sign-in provider.
- Pulling other people's tries down to a laptop. The server is where the
  merged bank is read. (Part 1 makes it possible later.)
- Anything that runs or grades on the server.

## Order of work

Each step lands whole and leaves `app.auspex.bot` working. The export comes
first, since it is what gets adopted; the uploads follow.

| # | step | size (estimate) | needs |
|---|---|---|---|
| 1 | The report reads the grade under the current standard | half a day | |
| 2 | `auspex publish --dir`, scrubs and refusals; `deploy.sh` on it; `make-root.py` gone | 1 day | 1 |
| 3 | Static export, and its section in `docs/team-viewer.md` | 1 day | 2 |
| 4 | A try is its id, shown by its tail; the merged-bank test | 1 to 2 days, the riskiest: it touches `Bank`, `Tries`, `Configurations`, `Answers`, `Grade` | |
| 5 | If agreed: `publish --to <directory>`, the merge into a shared folder | 1 day | 2, 4 |
| 6 | Find out why tries read as stale when a registry builds the image (`where-we-are.md`): if hashes differ off this machine, uploads fail the same way | hours | |
| 7 | Keys: the read key (share-link steps 3 to 5), then the upload key, its page, and setup's team viewer job with `--check` | 1 and a half days | |
| 8 | `--uploads`, the record, `publish` to a viewer with its four refusals, the pages' "who" | 2 days, less if 5 built the merge | 4, 6, 7 |
| 9 | `app.auspex.bot` onto a volume, with one private exam, published to by the verb | half a day | 8 |
| 10 | `--exclude`, `--delete` | half a day | 8 |
| 11 | `docs/team-viewer.md` rewritten around the three ways; `cli.md`; the remix recipe owed in `todo.md`; the earlier plans archived | 1 day | |

Nothing before Tuesday's post. Steps 1 to 3 are the path to a company's
first report, about two and a half days.

## Decided (the user, 2026-11-30)

1. **The host has a disk; Vercel is not a requirement.** A company's first
   deployment is the static export, and Vercel is the fallback if the
   export cannot be made to work. No bucket-backed store.
2. **A try is shown by its id**, not a number (part 1).
3. **A grade under the same standard replaces the earlier**, and the
   upload's record says which and by whom (part 2).
4. **A CLI acts as a person by a per-person upload key** (part 4).
   Google's "Use this client for an AI-powered agent" checkbox on an OAuth
   client (read 2026-11-30, support.google.com/cloud/answer/15549257) is
   not a replacement: it is a self-declared label on a client that acts on
   behalf of a user, grants nothing, and still needs that user's consent in
   a browser. It gives an agent no identity of its own, and the page names
   no flow a CLI could use without a person. It matters only if the viewer
   ever calls Google's own MCP endpoints, which it does not.
5. **The verb is `auspex publish`**, with `--dir` and `--to`.

## Open

- **The shared folder** (part 6): whether `publish --to <directory>` is
  built, so that an exported report need not have one owner.
