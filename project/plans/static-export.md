---
type: plan
title: Static export — the viewer's pages as files, for a host that serves a folder
created: 2026-11-30
status: proposed (the user, 2026-11-30); after launch
---

# Static export

**Why** (the user, 2026-11-30): some teams already have a site that hosts
hand-uploaded content (at the user's work, one subdomain per upload, serving
`index.html` in a folder). For them an exam's report as a folder of files is
less to run than the hosted viewer: no container, no Google client, the
host's own login in front.

## The two risks, and why this avoids them

Weighed first (the user):

1. **Never adding server-side interaction**, because a static SPA became
   the product.
2. **Two views to keep up**, each needing its own automated checks.

Both come from a second front end. This is not one. The export is **the same
viewer rendering the same pages, written to files** instead of served. So:

- The hosted viewer keeps every server feature it gains (share keys, upload,
  whatever comes). The export leaves out what a folder cannot do, as
  `--public` already leaves out sign-in.
- There is one renderer to test. The export adds one test of its own, a
  mechanical one (below).

The one rule it adds is one already held (`viewer-v1-read-only`): **every
read-only page is drawn from the root alone and reachable by a link from
its exam's page.** A page that breaks that breaks the read-only rule first.

## What it is

**One exam per export** (the user, 2026-11-30): `auspex-view <root> --export
<dir> <exam>`. An export is one exam's report at one moment, uploaded as one
folder: no index of other exams, no link out to them, nothing to keep in
step between uploads. A new report is a new upload that replaces the old.
Several people adding results to one report as they go is what the team
viewer is for (`report-hosting.md`, "Several people, one report"), not this.

It is made from the same root `make-root.py` makes
(with the same scrubs and the same leak search as `deploy.sh`; that search
moves into a place both call). It:

1. starts from the exam's page and renders every page under it it can
   reach by a link, in process, through the same handlers the server uses;
2. gives each address a file:
   - `/{exam}` → `index.html` at the folder's top, and its
     `?format=json` → `index.json`; the pages under it below that;
   - a page with a query string (`compare?…`, `coverage?as_of=…`, a stage's
     `?show=…`) → a directory named from its parameters, in a fixed order;
   - `/{exam}/try/{id}`, a redirect today → the first stage's file, linked
     to directly;
   - `/assets/…` copied as is;
3. rewrites every link in what it writes to the file it maps to. Only the
   exporter knows about files; the pages are unchanged;
4. leaves out what needs a server: sign-in, the local token, the Share
   key. The Share button copies the address of the page's `index.json`, so
   an agent can read the JSON when the host allows it;
5. writes nothing outside `<dir>`.

Links stay rooted at `/` while the host gives each upload its own
subdomain, as the user's does. A host that serves an upload under a path
needs `--base <path>` or relative links: a few lines in the rewriting, not a
pass over the pages. Build it when such a host is named.

## The test

Export a scripted root (`axes-answers`, made by `make.sh`), then:

- every `href` and `src` in every file resolves to a file in `<dir>`, or is
  an outside URL from an allowed list;
- no link carries a query string;
- the exam's page and JSON are there, no other exam's page is, and each JSON equals the hosted
  viewer's answer (as `ShareTests` holds it to the CLI's);
- one Playwright walk of the folder, served by a plain static server, shows
  no console error.

## Not in this plan

- **Where the tries come from.** An export is of one machine's bank, as
  `app.auspex.bot` is. Several people running one exam into one site is a
  shared bank, not an export: their tries pushed to a bucket with the
  bank's layout and pulled by whoever publishes
  (`project/learnings/where-runs-live.md`; the upload verb deferred in
  `viewer-sign-in.md`). **Not the bank in git**: it is gitignored because
  a try can carry keys and is hundreds of megabytes. Tries and log entries
  are append-only directories with unique ids, so banks merge without
  conflict wherever they are stored.
- A single-file or single-page app. Nothing here is rendered in the browser
  that is not rendered by the hosted viewer today.
- A verb in `auspex` itself. The CLI does not hold the viewer; the guide
  says to run `auspex-view --export`.

## Order of work

1. Move the leak search out of `deploy.sh` to where the export can call it.
2. The exporter: crawl, map, rewrite, copy assets.
3. The test above.
4. `docs/team-viewer.md`: a section "As a folder", export and upload.

About a day.
