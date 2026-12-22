---
type: plan
title: The team viewer — one plan for what is hosted
created: 2026-11-30
status: the shape, the progression and the decisions agreed (the user, 2026-11-30); nothing open. Nothing here is built beyond what "What exists" lists. It replaces the unbuilt parts of report-hosting.md, share-link.md and static-export.md, which go to the archive when step 9 is done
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

## The progression (the user, 2026-11-30)

Three stages, each a gate a person passes only when the one before has
started to cost them. Every "should the viewer also…" is answered by which
stage it belongs to.

| stage | the person says | what they use | what it asks of them |
|---|---|---|---|
| 1 | I'm getting started and learning Auspex | the export: a folder, put on a server of static files or sent to someone | nothing: no site, no sign-in, no host |
| 2 | I use this a lot and sending exams around is getting annoying | a team viewer of their own, or `app.auspex.bot` once it takes sign-ups | a Workspace domain, a host with a disk, a key from setup |
| 3 | My company's sign-in or stack is unusual | their own viewer, built from the remix documentation | their own code |

What follows from it:

- **Three ways a report is viewed, in this order** (the user, 2026-11-30).
  In the team viewer, which is the best of them. From a web server that
  serves only static files, which the export must do: it is what the
  first company to adopt this has. From a folder on disk, which is
  optional: do it if it is cheap and skip it if it is hard, since anyone
  can start a static server from npm or Python.
- **What that asks of the export.** Relative links, which
  `static-export.md` left rooted at `/`: they make the folder work under
  any path on a static server, and they are also all that opening from
  disk needs of the links. The pages' scripts stay modules
  (`<script type="module">`), which every static server serves. From
  disk a browser refuses them, so the page shows its text with the
  components inert; one classic bundle fixes that (tried, see part 6) and
  is the optional piece, built last in step 3 or not at all.
- **The team viewer stays opinionated.** Google, one domain, a disk. A
  second sign-in provider, a rule finer than a domain or a host without a
  disk is stage 3, and the answer is the remix documentation, not an
  option. So the remix recipe (step 11) is part of the product, not a
  note owed.
- **`app.auspex.bot` taking sign-ups is not in this plan.** When it comes,
  a Workspace domain is the natural tenant (a root a domain, the `hd` claim
  already says which), which needs no handles.
- **One owner per exported exam is right at stage 1**, where there is one
  person. Sharing one report among several is what stage 2 is for.
- **At stage 1 the export is how a person reads their own exams too** (the
  user, 2026-11-30), in place of starting the local viewer: no port bound,
  nothing left running, and sharing is the obvious thing, a zip of the
  folder, with no chance of sending someone a `127.0.0.1` link.
  `docs/agent.md`'s first report becomes an export, opened. So the export
  is one command a beginner's agent runs after `report`, and takes several
  exams' folders side by side if asked, each still one exam. The local
  viewer stays in the tool, since it is what renders the pages and what a
  comparison of any two configurations or an `as_of` needs; it leaves the
  guide's first path. What an export cannot answer, it says where the page
  would have linked: a pair nobody linked to, a time.

## What exists (2026-11-30)

| part | state |
|---|---|
| Three modes: loopback with a token, `--public`, `--sign-in` (Google, one Workspace domain, `hd` checked) | built, live on `app.auspex.bot` (v9) |
| `public.json` (`public/1`): the exams open to anyone | built |
| `?format=json` on the exam, compare and coverage pages; Share button on public exams | built |
| `make-root.py` and `deploy.sh`: a root of what the viewer reads, scrubbed, leak-searched, baked into an image | built; Python and bash, this machine's |
| The share key (one exam, five days, in the link) | decided on the 30th, dropped the same day (part 4) |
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

**Built 2026-11-30** (`Publish/Publish.cs`, `--dir` only), with three
departures from the above, each found in the building:

- **A try not yet graded is published**, and counted in the output. The
  bank is read from the log entries' lists (`Bank.Of`), so a try an entry
  lists and the root lacks reads there as lost, which would be false. For
  the same reason lost and stale tries need nothing sent: their entries
  say what they are.
- **The root's path is replaced too** (`<root>`), beside the machine's
  name (`machine`, matched as a word) and the home directory (`~`).
- **The copy is read back before it lands**: loaded as a bank from a
  staging directory, and refused if any try would not read as current.
  This is the check step 6 wants, on the sending side.

Owed: the report's judges are counted from `verdicts/` (`Judge.Uses`),
which is never published, so a published root names no judge. It was so
under `make-root.py` as well. The answer is a summary carried in the
grade, not the verdict files: `project/todo.md`, "A grade says which
judge made it", to do before step 3 (the user, 2026-11-30).

### 4. One key a person, from setup, that reads and publishes

**The key in a URL is dropped** (the user, 2026-11-30). `share-link.md`
decided a five-day key that opens one exam, carried in the link the Share
button copies. In its place: the CLI holds the person's key, and a request
without one is refused in words that say what to do. One key, one flow, and
no key ever in an address, an access log or a chat history.

A key is the person's email, its expiry and an HMAC over them from
`AUSPEX_VIEW_KEY_SECRET` (a host secret, required under `--sign-in`).
Nothing is stored, a single key cannot be revoked, changing the secret
revokes all. It lasts 30 days and acts as that person: it reads every exam
they could read signed in, and it publishes. It is how a CLI acts as a
person without Google's device flow or a second OAuth client, and what
makes "who added what" true, since the email is signed by the server.
Anyone in the domain may read and publish to any exam; narrower waits
until someone asks.

**How a person gets and sets it**: in `auspex setup`, with the viewer's
address.

1. `<viewer>/key`, signed in with Google as for any private page, has one
   button. Pressing it shows the key once, with a copy button and the date
   it stops working. It is a POST refused from any other origin and stores
   nothing: the viewer's pages still change no state.
2. `auspex setup` gains one job, **the team viewer**, skippable like the
   rest. It asks for the viewer's address, prints the address of the page
   in step 1 on a line of its own, and takes the key at a secret prompt.
   The address goes to `auspex.json` as `viewer.url` (the machine's file),
   the key to the env file as `AUSPEX_VIEWER_KEY`, typed by the person and
   never passed through an agent or a command line, as a model's key is.
   Setup then asks the viewer whether it takes the key, and says the email
   and the date it answered with. The rerun menu offers the job again,
   which is how a key is renewed.
3. `setup --check` says, in plain lines for an agent: whether a viewer is
   set, whether a key is, and when it expires, which is readable in the
   key itself; never the key. `--probe` asks the viewer. A key that expires
   within five days is a line there, not a `problem:`.

**Reading: `auspex read <url>`.** A person pastes a page's address from
the viewer to their agent, and the agent runs this. It fetches that page's
JSON (`?format=json`) with the key in a header and prints it:
`configurations/1` for an exam, `answer/1` for a comparison or coverage,
exactly what the page's own JSON is. It works out nothing. The address
must be under `viewer.url`: the key is sent nowhere else. A public exam
needs no key, by `read` or by a plain fetch. The Share button on a private
exam copies the page's address, which a signed-in person opens and an
agent hands to `read`.

**Publishing**: `auspex publish <exam>` with neither `--dir` nor `--to`
sends to `viewer.url`; `--to <url>` names another viewer for one run, and
its key is then that viewer's to refuse. One viewer and one key a machine
(`todo.md`, "More than one viewer on a machine").

**The agent is told, since it is the agent that runs these.** Setup needs
a terminal and a person, so every way `read` or `publish` can lack what it
needs ends in the same sentence, addressed to whoever reads the output:
ask the user to run `auspex setup` and give the team viewer its address and
a key, which they get at `<viewer>/key`.

| what is wrong | found | exit |
|---|---|---|
| no `viewer.url` (and for `publish`, no `--to`) | before anything is read | 2 |
| no `AUSPEX_VIEWER_KEY`, and the exam is not public | before anything is sent | 2 |
| the key has expired | on this machine, from the key | 2 |
| the viewer refuses the key (a changed secret, another viewer's key) | on the first request, before any file is sent | 2 |

The viewer's own refusal is the same words as text, with a 401: to a
publish, and to any request for a private exam's JSON that carries no key
or cookie, so an agent that fetched the link itself, with no CLI, is told
to use `auspex read` and what the person must do first. (A page asked for
without `format=json` still goes to the sign-in, for a person.)
`docs/cli.md`, `docs/agent.md`, `docs/team-viewer.md` and the
`auspex-answers` and `auspex-exam` skills say that reading a private
report and publishing need this one job of setup done by the person.

**What dropping the URL key costs**, accepted:

- Someone who reads reports and has not installed Auspex cannot hand a
  private report to their agent. Public exams still work by a plain link.
  If such a reader turns up, the key in a link can be added without undoing
  anything here.
- One report sent to someone outside the domain is an export, sent as a
  folder (stage 1's answer): a copy, which does not expire. Since 2026-12-22
  the plan is a list of addresses and domains on the Exam, proved by an
  emailed code (`publish-as-me.md`, "Shared with a list").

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

**No shared folder** (the user, 2026-11-30). Merging into a published
root on a drive the team shares was weighed as a way round the one owner,
and dropped: under the progression one owner is right at stage 1. Nothing
is lost for `app.auspex.bot` by it: the merge is still written, for the
viewer (part 5), as a function over two directories, and a hosted service
of a root a domain calls the same one.

**Built 2026-11-30** (`View/Export.cs`, `auspex-view <root> --export <dir>
<exam>`), as `static-export.md` has it, with relative links. Tried on
`tern-docs` from a published root: 234 pages in under a minute, read in
Chrome from a plain static server under a subpath with a clean console.
Beyond that plan: the exam page's Compare button takes any two
configurations, so the export holds a comparison of every ordered pair
and the button carries the map. Opened from disk the pages read and
their links work, and the components are inert, as below; the bundle
that would fix that is not built. Not done of that plan's test: the
Playwright walk (the check in Chrome was by hand), and the leak search
is `publish`'s, since the export is made from a published root.

**The scripts from a folder on disk** (tried 2026-11-30, Chrome headless,
Web Awesome 3.14.0). As the pages are written, nothing registers: Chrome
refuses both module scripts from `file://` ("origin 'null' has been
blocked by CORS policy"), so the page shows its text with every component
inert. The stylesheets and fonts load. Bundled into one classic script
(`esbuild --bundle --format=iife`, 268 KB minified, `components.js` and
`page.js` together) and loaded with `<script defer>` by a relative path,
the components register and draw, their icons included, with nothing in
the console. So opening from disk, which is optional, costs a bundle
among the assets, written by `tools/vendor_webawesome.py` with a pinned
esbuild when the components are vendored, and a script tag only the
exporter writes; the served viewer keeps its modules. Not tried: Firefox and Safari; `page.js`'s Share
button, which has no meaning in an export and is left out of it.

## Not in this plan

- User management finer than a domain, roles, who may upload to which
  exam, per-exam visibility inside a domain.
- A key in a link, and "share with a person" with its dialog and chosen
  expiry (part 4 says what is done instead).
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
| 2a | A grade says which judge made it, and the report counts judges from grades (built 2026-11-30) | an hour | 1 |
| 3 | Static export for a server of static files, links relative; its section in `docs/team-viewer.md`. Optional and last: one classic bundle so it also opens from disk (below) | 1 day | 2 |
| 4 | A try is its id, shown by its tail; the merged-bank test | 1 to 2 days, the riskiest: it touches `Bank`, `Tries`, `Configurations`, `Answers`, `Grade` | |
| 6 | Find out why tries read as stale when a registry builds the image (`where-we-are.md`): if hashes differ off this machine, uploads fail the same way | hours | |
| 7 | The person's key: the secret, `/key`, the gate taking it in a header, the 401's words; setup's team viewer job with `--check`; `auspex read` | 1 and a half days | |
| 8 | `--uploads`, the merge, the record, `publish` to a viewer with its four refusals, the pages' "who" | 2 days | 4, 6, 7 |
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
4. **A CLI acts as a person by that person's key**, which reads and
   publishes; no key in a URL (part 4).
   Google's "Use this client for an AI-powered agent" checkbox on an OAuth
   client (read 2026-11-30, support.google.com/cloud/answer/15549257) is
   not a replacement: it is a self-declared label on a client that acts on
   behalf of a user, grants nothing, and still needs that user's consent in
   a browser. It gives an agent no identity of its own, and the page names
   no flow a CLI could use without a person. It matters only if the viewer
   ever calls Google's own MCP endpoints, which it does not.
5. **The verb is `auspex publish`**, with `--dir` and `--to`.
- **What the export does about this machine's names** (the user, 2026-11-30). A
  beginner's first export must not be refused: the machine's name is in
  every log entry, and a bare run's trajectory holds paths under the home
  directory. So the machine's name and the home directory are
  replaced in `manifest.json` and `entry.json` with no configuration; a
  key shape anywhere still refuses; and what is left of the machine in a
  trajectory is said, not refused, as the export's first line ("this
  folder names this machine in N files", with the files), since the person
  may be about to send it. `publish` to a viewer does the same.
