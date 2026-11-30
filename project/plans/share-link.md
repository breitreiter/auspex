---
type: plan
title: Share by link — a page's JSON, with a key when the exam is private
created: 2026-11-30
status: decided (the user, 2026-11-30); steps 1 and 2 built on the branch viewer-sign-in (2026-11-30); 3 to 5 after launch
---

# Share by link

**Why** (the user, 2026-11-30): the first thing someone does with a hosted
report is ask their agent "what do you make of these results?", and behind
the sign-in an agent gets nothing, because no agent can sign in with Google:
that takes a person at a browser. Shared links are the groundwork both for
that and for sharing a report outside the domain, which `viewer-sign-in.md`
("What comes after the domain list") already answered: a key that opens one
exam's report and nothing else, for about five days.

A link with its key in the URL reaches every agent that can fetch a URL:
Claude Code's WebFetch, Claude Desktop and claude.ai (pasted into the chat),
curl in a script. No header, no token in an environment. It replaces the
per-person read token proposed in the same conversation. Not reached: an
agent whose fetches come from a vendor's servers cannot reach a viewer on a
private network (a team's deployment behind a VPN); one on the person's own
machine can.

## What the person sees

- A **Share** button at the top right of an exam's page and of every page
  under it (configurations, tries, stages, compare, coverage, earlier).
- Clicking it puts a URL on the clipboard and shows a toast saying so:
  - **a public exam**: the URL of the exam's JSON, with no key;
  - **a private exam** (only a signed-in person sees it at all): the same
    URL with `key=…` appended, which opens that exam and nothing else, and
    stops working after five days. The toast says until when.
- Under `--public` every exam is public, so the button never mints a key.
  Run locally (loopback), it copies the local URL, which an agent on the same
  machine can read.

**No warning dialog yet** (the user, 2026-11-30). Copying a private link is
one click and a toast. Anyone who holds that URL reads that exam for five
days, from anywhere, signed in or not. The dialog that explains this, and
lets the person change the expiry, comes with "share with a person", the
feature after this one.

## The JSON

- **Any page's JSON is the page's URL with `?format=json`**, so the gate,
  which decides by the URL's first segment (the exam), needs nothing new
  for it, and a page's address and its JSON's never drift apart.
- The exam's page answers its `configurations/1` (`stats.json`, as
  `Configurations.Compute` makes it); compare and coverage answer
  `answer/1`, exactly as the CLI's `compare --json` and `coverage --json`.
  The viewer formats; it computes nothing (the CLAUDE.md rule), so these are
  Auspex's own answers.
- What the Share button copies from a page below the exam: open question 1.
- Every JSON answer carries `Referrer-Policy: no-referrer` and
  `Cache-Control: private, no-store` when a key opened it.

## The key

- **Stateless and signed**: the exam's id and the expiry, with an HMAC over
  both from `AUSPEX_VIEW_SHARE_SECRET`, a new variable from the host's
  secret store, required under `--sign-in`. Not the cookie's in-memory keys:
  a key must outlive a deploy, or every new report breaks every link.
- **It names no person.** Who minted it is written to the viewer's log when
  it is minted, not into the key, since the key is readable by whoever holds
  it.
- **It opens one exam**: every page and JSON under `/{exam}/`, and not the
  index, so it never says what else the deployment holds. A key for one exam
  presented on another is the sign-in redirect, like any private page.
- **Minted on a POST** (`/{exam}/share`), only by a signed-in person, only
  for an exam they can read, refused when the `Origin` header is not the
  viewer's own. The viewer writes nothing to disk for it: the "read-only"
  rule (`viewer-v1-read-only`) holds.
- **No revoking one key.** There is nowhere to record a revocation. Changing
  `AUSPEX_VIEW_SHARE_SECRET` revokes every key at once; five days is the
  bound otherwise. Said in `docs/team-viewer.md`.
- A key in a URL is in the host's access logs and the recipient's chat
  history for its life. Accepted, for five days.

## Order of work

1. `?format=json` on the exam's page, compare and coverage; tests that each
   answers its schema and goes through the same gate as the page.
2. The Share button and the toast, public exams only (no key yet). Web
   Awesome 3.14 as vendored has no toast; take the library's if it has one,
   or the nearest component it has, before writing one.
3. The key: `AUSPEX_VIEW_SHARE_SECRET`, mint, check in the gate, expiry;
   tests for a forged key, an expired key, a key for another exam, a key on
   the index, a mint without a sign-in and one from another origin.
4. `deploy.sh` requires the variable under `--sign-in`; `docs/team-viewer.md`
   says what a link opens and how to revoke all of them.
5. The `auspex-answers` skill reads a shared link as it reads the CLI's
   answers.

## Decided (the user, 2026-11-30)

The three questions below, as proposed: the exam's JSON from a page below
it; a key opens the pages and the JSON; steps 1 and 2 before Tuesday, the
key after. A comparison and coverage have JSON of their own (`answer/1`),
so their Share copies their own address, not the exam's.

## Built (2026-11-30, steps 1 and 2)

- `?format=json` on `/{exam}`, `/{exam}/compare` and `/{exam}/coverage`,
  serialized as the CLI serializes its answers (`Verbs.AnswerJson`); a
  refusal is Auspex's words as text, 422; any other page of an exam says
  where the exam's JSON is, 404. Kept by the page cache like a page.
- The Share button in the crumbs row of every page of an exam with axes,
  and Web Awesome's `wa-toast` (3.14, vendored for it). Under `--sign-in` a
  private exam's pages carry no button until the key exists. Run locally,
  the link carries the start's token, and a request with the token and
  `?format=json` is answered with no cookie.
- `deploy.sh` reads each public exam's JSON before it pushes.
- Tests: `View/Auspex.View.Tests/ShareTests.cs`, the JSON held to the CLI's
  answer. Screenshots: outside the repository.

## Open (decided above, kept for the record)

1. **On a page below the exam, what does Share copy?** The exam's JSON from
   every page (the simplest, and what the button promises), or that page's
   own JSON, which for a configuration, a try or a stage needs a schema that
   does not exist yet (`try/1`?). Proposed: the exam's JSON now; a page's own
   when its schema is written.
2. **Does a key open the HTML pages too, or only the JSON?** Proposed: both,
   so a person who is sent the link can drop `?format=json` and read it.
3. **Before Tuesday or after?** Steps 1 and 2 touch only public exams.
   Step 3 is a second way through the gate, and would rather not be built
   against a deadline.
