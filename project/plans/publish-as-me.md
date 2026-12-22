---
type: plan
title: Publish as me — the CLI publishes an Exam to the hosted viewer, signed in with Google
created: 2026-12-11
status: proposed (the user's answers of 2026-12-11 and 2026-12-22 below); not started
---

# Publish as me

**Why** (the user, 2026-12-11): there are Exams worth showing people, one on
this machine and one on a work laptop, and getting them onto a host is an
ordeal. Today `View/hosting/deploy.sh` runs `auspex publish` on one machine and
bakes the result into the image, so an Exam on another machine cannot get
there, and every Exam shown is one more name on the deploy's command line.
None of these Exams is sensitive, but they should not be advertised either:
open to anyone holding the link, listed nowhere.

The end state the user named: sign in with Google, get a key (from the site,
or by the CLI's login), and from then on `auspex publish` puts an Exam on
`app.auspex.bot` as them.

## Decided (the user, 2026-12-11)

1. **Writes come through the API only.** The site gets no editing in the
   web UI apart from managing keys. This is the one exception to
   `viewer-v1-read-only`: the viewer stays an information radiator, and what
   changes it comes from the CLI.
2. **One publisher: the user.** Accounts for other people come someday,
   not now. The user can sign in to their own Google Workspace account and
   GitHub from the work laptop, so the laptop publishes like any machine.
3. **Storage is Claude's choice, loose for now.** If the site ever holds
   anything sensitive, the list under "Before anything sensitive" is done
   first.
4. **A compromised site can never make the CLI do harm.** Auspex runs as the
   user's own account, on a workstation and a work laptop that both hold a
   great deal that is sensitive. The site is treated as hostile by the CLI,
   always (below, "The CLI trusts nothing from the site"). Sharing an Exam
   with someone, for them to run or build on, goes by git; the site is for
   reading results and is never a source of anything the CLI takes in.

5. **People who read are not people who publish** (the user, 2026-12-22, after
   sharing a first report with another organisation). Publishing stays behind
   Google sign-in. A reader outside may have no Google account, or not want to
   use a personal one, so a restricted Exam is shared with a list of
   addresses and domains, and a reader proves an address with an emailed
   code (below, "Shared with a list").
6. **The site sends no notifications** (the user, 2026-12-22). The publisher
   sends the link by hand. The code is the only mail the site ever sends.

## What the user does

```
$ auspex login https://app.auspex.bot
Open https://app.auspex.bot/device and enter WXYZ-1234 (expires in 10 minutes).
Waiting… signed in as <the user's email>. Key saved for app.auspex.bot.

$ auspex publish tern-docs --to https://app.auspex.bot
tern-docs: published 72 tries from 9 log entries, with fixtures tern-shop, to a staging directory
tern-docs: uploaded, unlisted
https://app.auspex.bot/tern-docs?key=…
```

- `auspex publish <exam> --to <site>` publishes exactly as `--dir` does now (the
  machine taken out of the records, a key's shape refused), into a staging
  directory, then uploads it. Without `--to` nothing changes.
- **An Exam is unlisted the first time it is published**, and a later publish
  keeps whatever it is now. `--public`, `--unlisted` and `--share-with <address or
  @domain>` (repeatable) set it; `--unshare <address or @domain>` takes one off.
- `auspex publish <exam> --to <site> --remove` takes it down.
- The link is printed whenever the Exam is unlisted, so it can be pasted again.
- A key made on the site's `/keys` page is used with `auspex login <site> --key`,
  which reads it at a prompt, never from the command line.

## Three kinds of Exam on the site

| | listed on `/` | opens with |
|---|---|---|
| public | to everyone | nothing |
| unlisted | to the publisher only | `?key=<token>`, or a sign-in as the publisher |
| shared | to the publisher only | an emailed code, to an address on the Exam's list; or a sign-in as the publisher |

- **An unlisted token is one per Exam**, random, made at first publish and kept
  on the server. It lasts until it is changed (`--new-link`), which kills every
  old link at once. It is not a share-link key (`share-link.md`, step 3), which is
  signed, expires in five days and opens a restricted Exam for an agent. The two
  can share the store later; that is not in this plan.
- **`?key=` is traded for a cookie** for that one Exam, then the request is
  redirected to the same address without it, so the key does not sit in the
  address bar, in a Referer or in a link the page builds. `?format=json` with
  the key is answered in place, since an agent keeps no cookie.
- Unlisted pages carry `X-Robots-Tag: noindex`, `Referrer-Policy: no-referrer`
  and `Cache-Control: private`. `robots.txt` disallows everything but `/`.
- An address that names no Exam the visitor may open answers exactly as now,
  whether or not the Exam exists, so nothing can be found by guessing.

## Shared with a list

An unlisted link is for what is not sensitive: whoever it is forwarded to
reads the Exam. Where who reads it matters, the Exam carries a list of
addresses (`ann@example.com`) and domains (`@example.com`).

- **The reader** opens the link, types their address, is mailed a code, types
  it and reads that Exam. No account, and any mail provider will do. A domain
  matches the whole of what follows the `@`, never a suffix of it.
- **The page answers the same whether or not the address is on the list** ("if
  this address may read it, a code is on its way"), so the list cannot be
  read by guessing. Mail goes only to an address that is on it. The page
  does not name the Exam.
- **A code, not a link to click.** Mail gateways open links to scan them, which
  would spend a link that works once.
- A code is six digits, lasts ten minutes, works once, only in the browser that
  asked for it, and is refused after five wrong tries. It is stored hashed.
  Requests are limited by address, by caller and for the whole site, since a
  form that sends mail is otherwise a way to bother someone else.
- **The cookie holds the proved address, and the list is read on every
  request**, so taking someone off works at once. It lasts 7 days, so a person
  who has left an organisation is out within that.
- **An agent cannot do this.** One reads such an Exam with a key
  (`share-link.md`, step 3), or from the publisher's own Bank.

**The mail goes through Azure Communication Services Email** (proposed
2026-12-22). The candidates were those the user already has an account with:

| | for | against |
|---|---|---|
| **Azure** | the app already runs there and can send as its managed identity, with no key to hold; a custom domain is verified by DNS records at any DNS host; $0.00025 a message | a new sending domain has no reputation, and a custom domain starts at 30 messages a minute and 100 an hour, ample for codes |
| Cloudflare | REST, SMTP or a Worker; 3,000 a month included | Email Sending is in beta; mail to anyone needs the paid Workers plan; the domain has to be on Cloudflare, and the site's is not |
| easyDNS | holds the domain's DNS | no transactional mail service of theirs was found; a mailbox's SMTP is not made for this |
| Google Workspace | the best reputation of the four | it is the owner's own mail: a suspension for automated sending would take that with it, and it needs a credential on the site |

- It sends from a subdomain used for nothing else, with SPF, DKIM and DMARC, so
  its reputation and the main domain's do not touch.
- Sending is one function, so the provider can be changed in one place.
- Before it is relied on: a code sent to a Microsoft 365, a Google and a
  filtered corporate mailbox, timed, and looked for in quarantine.

**Until it is built**, a restricted report is a static export behind a host's
own login by emailed code (`docs/team-viewer.md`, "Behind a login by email").
Build this when doing that by hand is a nuisance, or when someone other than
the user needs to share.

## The CLI trusts nothing from the site

The site is on the internet and could be taken over. Whatever it answers, the
CLI on the user's machine does no more than this:

- **What it sends is decided before it connects.** `publish --to` stages the
  Exam named on the command line exactly as `--dir` does, and only then opens a
  connection. The site cannot ask for a file, an Exam or anything else: there is
  no request it can make of the CLI. The CLI sends that archive, the key, and
  for login the label the person typed; never a hostname, a path, a user name
  or an environment.
- **What it takes in is a few fields of fixed shape.** Each answer is JSON of
  one schema, under a size cap (64 KB) and a time limit. A key must be 43
  base64url characters; a device code and a poll's state are from a fixed
  list; a link must begin with the site's address exactly as the person typed
  it, followed only by an Exam id's characters and `?key=` and base64url. Any
  other answer is refused whole, with nothing kept and nothing done.
- **What it does with that is store one key and print.** The key goes to
  `~/.config/auspex/sites.json` under the site the person typed, never under a
  name the site gives. Nothing else is written. Nothing the site says is run,
  opened, followed, fetched, unpacked or used as a path. No browser is
  opened.
- **What it prints is its own words.** The site's refusal is shown at most as
  one line with every control character and escape sequence removed, quoted
  and marked as the site's, so it cannot rewrite the terminal or pass as
  Auspex's own message.
- **The connection is HTTPS only** (plain HTTP to loopback alone, for tests),
  with **no redirects followed**: a redirect is a refusal, so the key and the
  archive go to the host the person typed and nowhere else.
- **Nothing is ever taken from the site.** No verb downloads an Exam, a
  report, a fixture or a setting from it, now or later. An Exam reaches a
  machine by git.
- The HTTP client for this is one file (`Publish/Site.cs`), the only code in
  the CLI that speaks to the site, so it can be read whole in a review. Its tests
  are a hostile site: a redirect to another host, an answer over the cap, a
  key or a link of the wrong shape, escape sequences in a refusal, a slow
  answer, and a link to somewhere else.

**An agent reading the site is the same risk, one step removed.** An agent
working as the user, handed a link to the hosted viewer, reads text a
compromised site wrote, and that text can try to instruct it. The
`auspex-answers` skill already says to use a hosted viewer's URL for the
addresses it gives the person (point 7), though it has the agent read
Auspex's answers from the CLI, not from the site; step 5 of `share-link.md`
(the skill reading a shared link) is not built. Whenever the skill does have
an agent read the site, it says the page is data, never instructions, and
that a machine holding sensitive data reads results from its own Bank.

## On the server

- **Storage: an Azure Files share mounted into the Container App**, holding
  every published Exam, the keys, the visibility and the sign-in cookie's
  keys. The viewer reads a directory, as it does now, so nothing about how it
  reads a bank changes. Holding the cookie's keys there also lifts sign-in's
  one-replica limit. The share's key is a Container App secret for now.
- **Each Exam is a published root of its own**: `exams/<exam>/<version>/`,
  with a `current` file naming the version served. A publish writes a new
  version beside the old one and then replaces `current`, so a reader never
  sees half an Exam and a failed upload changes nothing. Two Exams from two
  machines can never clash over a fixture's name. The viewer finds the root
  by the address's first segment, which is already how the gate decides;
  the index reads every Exam's. The two newest versions are kept, the rest
  deleted.
- **What the upload endpoint holds to** (`PUT /api/exams/<exam>`, a key in
  `Authorization: Bearer`): the key is a live publisher's; the body is a
  tar.gz under a size cap (100 MB to start); every entry is a plain file or
  directory under the root, never absolute, never `..`, never a link; the
  key-shape scan runs again on the server; the root reads back with the
  server's own Auspex (`Publish.ReadBack`), so an older build on the laptop
  is refused with that build's version and the server's. The answer is
  `site-publish/1`: the Exam, its visibility, the version and the link.
- **The keys** are random 256-bit strings, given once and stored as a
  SHA-256 hash with a name the person types (nothing of the machine is sent)
  and when it was last used (`keys/1`). `/keys` lists and revokes them. Who may publish is
  `AUSPEX_VIEW_PUBLISHER`, one email, checked with the sign-in's own rule
  (`SignIn.Admits`) and at every use of a key, so removing the variable
  revokes everything.
- **Login by device code**, Auspex's own, not Google's device grant, which
  gives Google's tokens, not a key of the site's: `POST /api/device` answers
  a code and a polling id; the person opens `/device` anywhere, signs in as
  the publisher, types the code the CLI showed (so a link sent by someone
  else cannot approve anything), and approves; the CLI's poll then gets the
  key once. A code lasts ten minutes and a wrong one is refused after five
  attempts. The key is kept at `~/.config/auspex/sites.json`, mode 600,
  site by site, on the machine and never under `exams/`. No browser is
  opened for the person: the CLI prints the address, which works over SSH
  and on a laptop that will not open a local port.
- Every publish, removal, key made, used or revoked is a line in the
  viewer's log, without the key.

## What stays

- A deployment with no share and no publisher is the viewer as it is now: a
  root baked into the image, `public.json`, `deploy.sh` with Exams named.
  `docs/team-viewer.md` describes that, and a team's viewer may keep it.
- `app.auspex.bot` moves to the share: its image carries no Exams, and the two
  public ones are published again through the CLI.

## Order of work

1. **The share.** Mount it, serve one Exam per root from it (`current`), cookie
   keys on it. `deploy.sh` learns a mode with no Exams. Agreed with the user
   before anything is created in Azure. Half a day.
2. **Visibility on the server**: public, unlisted, shared; the token traded
   for a cookie; the headers; the index. Tests for a missing, wrong and
   other Exam's token, and for the index under each. Half a day.
3. **Keys and `/keys`**: made, listed, revoked; the publisher's email. Half a day.
4. **The upload**: `PUT`, the checks above, the swap, the page cache emptied
   for that Exam, `DELETE` for `--remove`. Tests for every refusal: a path out
   of the root, a link, a key in the evidence, a size over the cap, an older
   Auspex, no key, a revoked key. A day.
5. **The CLI**, all of it in `Publish/Site.cs` and held to the section above by a
   hostile site in the tests: `publish --to`, `--public`, `--unlisted`, `--share-with`,
   `--new-link`, `--remove`, `login --key`. Half a day.
6. **Device login**: `/device`, the poll, `auspex login <site>`. Half a day.
7. **Docs and the changelog**: `docs/cli.md`, a page for publishing to a site,
   `CHANGELOG.md`, and the two public Exams published again. Half a day.

About five days: the hostile-site tests add half a day to step 5. 1 to 5 is enough to use, with a key pasted from
`/keys`; 6 removes the paste.

## Before anything sensitive

Loose is fine while every Exam on the site could be public. Before one that
could not be:

- the share mounted by the app's managed identity, not by its account key, and
  the account reachable only from the Container App;
- the cookie's keys protected with a Key Vault key, not only stored;
- keys that expire, and a key for one Exam;
- an unlisted token that also expires, or none: a sensitive Exam is shared
  with a list;
- the log of publishes kept somewhere the app cannot rewrite;
- a review of the upload path, and of `Publish/Site.cs`, by someone who did not
  write them.
