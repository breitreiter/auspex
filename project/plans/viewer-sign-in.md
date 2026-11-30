---
type: plan
title: Viewer sign-in — the "sign-in required" mode
created: 2026-11-29
status: plan, nothing built. Decisions are the user's in report-hosting.md (2026-11-28 and 2026-11-29); the rest is proposed here
---

# Viewer sign-in

The build plan for the third viewer mode that `report-hosting.md` decided on
2026-11-29: **sign-in required**, with Google sign-in inside the app and the
Google Workspace domains it admits given at deploy time. Exams marked public stay
readable with no sign-in. That plan says what and why. This one says how,
in an order that can be built and checked a step at a time.

Until it is built, `app.auspex.bot` runs `--public` with only public exams in
its root, the site's nav has no "Sign in", and `/sign-in` redirects to `/`
(image `v7`, 2026-11-29). Nothing public needs this mode: it is owed before
a team's own deployment, or before anything that is not public goes on
`app.auspex.bot`.

## Decided already (report-hosting.md)

- Google is the only sign-in. ASP.NET's Google handler runs in the app, not
  a host's built-in authentication, so the mode works the same on Azure,
  Vercel or anywhere else.
- **Who may sign in is everyone in a domain** (the user, 2026-11-29, in
  place of the earlier "`*@domain` or an exact email"): a list of Google
  Workspace domains given at deploy time, and nothing finer. A domain
  matches only when the ID token's `hd` claim is that domain, never by the
  email's spelling, so a consumer Google account cannot get in by its
  address. A person who joins or leaves is the domain's directory's
  business, not the viewer's. The user's estimate is that this is enough
  for a few months; it is not built to last longer than it is enough. What
  should end it, when someone asks: something a domain cannot express, or
  sharing one report with someone outside the organisation but not with
  everyone (see "What comes after the domain list" below). User management
  (`todo.md`, "User management for the hosted viewer") is part of that day,
  not this plan.
- `/sign-in` is the interstitial: closed beta, the tool is free in the
  repository, and a standard "Sign in with Google" button. A failed sign-in
  comes back to it with the reason above the button: Google sign-in did not
  complete, or this email is not on the list (named, so someone in the wrong
  Google account can tell). A successful one goes to the page that asked for
  it, or to `/`.
- Signing in is never needed to read a public exam.
- Deferred until a second user wants to share reports: the upload verb,
  handles, each account's exam list, snapshots by date, user management.
  Signed in, a person sees every exam in the root.
- The viewer stays read-only (`viewer-v1-read-only`). Signing in is not a
  write.

## Proposed

### The three modes, on the command line

```
auspex-view <root>                     loopback, the per-start token (today)
auspex-view <root> --public            every address, no token, every exam public (today)
auspex-view <root> --sign-in           every address; public exams open, the rest behind Google
```

`--public` and `--sign-in` together is a usage error. `--sign-in` reads its
configuration from the environment, since every host can set environment
variables and keep secrets in them:

| variable | holds |
|---|---|
| `AUSPEX_VIEW_GOOGLE_CLIENT_ID` | the OAuth client's id |
| `AUSPEX_VIEW_GOOGLE_CLIENT_SECRET` | its secret (a host secret, never in the image) |
| `AUSPEX_VIEW_DOMAINS` | the Google Workspace domains admitted, separated by commas |

The viewer refuses to start in `--sign-in` mode when any of them is missing,
or when an entry is not a bare domain (an `@`, a `*` or a scheme in it),
and says which. An empty list is refused too: a deployment nobody can sign in to is
a mistake.

### Which exams are public

Today a root made for `--public` holds only public exams, so "public" is
the whole root. Under `--sign-in` the root holds both kinds, so the mark has
to be written down. It belongs in the root, since the root is what gets
deployed: `<root>/public.json`, `{"schema": "public/1", "exams": ["tern-docs", …]}`
(a new file a program reads carries a schema name, per `remix.md`).
`make-root.py` writes it from a `--public <exam>` argument. No `public.json`
means no public exams. `--public` mode ignores the file.

### The gate

One middleware, after the asset and health routes:

- Always open: `/assets/*`, `/healthz`, `/sign-in`, the sign-in callback
  (`/signin-google`) and `/sign-out`.
- `/` for an anonymous visitor lists the public exams only, with the
  "Sign in" link. Signed in, it lists all of them and shows the email and
  "Sign out".
- `/{exam}` and everything under it: open if the exam is in `public.json`.
  Otherwise an anonymous visitor is redirected to
  `/sign-in?returnUrl=<path and query>`, and a signed-in one is let through.
  An exam that does not exist is a 404 either way. A private exam must not
  be revealed to an anonymous visitor by a 404 that differs from the
  redirect: every non-public exam name, real or not, redirects.
- The page cache that `--public` keeps (`Server.cs`) caches only pages that
  are the same for everyone: public exams' pages and the assets. The index
  differs by who is looking and is never cached in this mode.

### Signing in

- Cookie authentication, with Google as the challenge scheme. The cookie is
  `HttpOnly`, `Secure` and `SameSite=Lax` (`Strict` would drop it on the
  redirect back from Google), and lasts 14 days, sliding.
- `GET /sign-in/google?returnUrl=…` starts the challenge. The return URL is
  kept only when it is a local path (`Url.IsLocalUrl` or its equivalent), so
  the interstitial cannot be used as an open redirect.
- On the ticket: refuse unless `email_verified` is true and `hd` is one of
  the domains (compared case-insensitively). An account outside them is
  signed out at once and sent to `/sign-in?error=not-listed&email=<email>`;
  the page says that this site admits accounts in its organisation's
  domain, and names the email so someone in the wrong Google account can
  tell. A consumer account has no `hd` and lands there too.
- The challenge sends Google's `hd` parameter when there is one domain, so
  the account chooser offers only that domain's accounts. It is a hint, not
  the check: the check is the claim. A remote failure (the person
  cancelled, or Google returned an error) goes to `/sign-in?error=google`
  through `OnRemoteFailure`, never to ASP.NET's error page.
- `GET /sign-out` clears the cookie and goes to `/`. It is a GET because the
  viewer has no forms and no antiforgery setup, and signing out does no
  harm worth a CSRF defence.
- The cookie holds the email and nothing else. Nothing is logged about who
  signed in, which matches the viewer having no logging today.
- The domain check is a pure function (`Domains.Admit(hd, verified,
  domains)`) with the parsing of the variable beside it, in its own file,
  `View/Domains.cs`, so it can be tested without a server.

### Behind a proxy

Azure Container Apps and Vercel both end TLS in front of the container. The
app needs `UseForwardedHeaders` (proto and host) so that the redirect URI it
sends Google is `https://app.auspex.bot/signin-google` and not the
container's `http://…:8080`. Only in `--sign-in` mode, and trusting any
proxy, since the container is reachable only through the host's ingress.

### Keys for the cookie

ASP.NET protects the cookie with Data Protection keys, which by default are
made at start and kept in memory. Two things break that on
`app.auspex.bot`: the Container App is set to `maxReplicas: 2`, and a cookie
made by one replica is unreadable by the other; and every restart or new
image signs everyone out.

Proposal for the alpha: set `maxReplicas: 1` on a `--sign-in` deployment,
and accept that a new image signs people out (signing in again is one click
on Google). Writing that down beats adding a storage dependency for one
user. When a second user arrives, persist the key ring (Blob Storage through
`Azure.Extensions.AspNetCore.DataProtection.Blobs` on Azure; Vercel would
need its own answer). **The user to confirm.**

### The interstitial

`/sign-in` goes back to being a page: the closed-beta wording from
report-hosting.md, the button (Google's standard one, vendored as an asset
like everything else, so the page fetches nothing from Google until it is
pressed), and the error above it when there is one. Under `--public` it
stays the redirect to `/` it is now, since there is nothing to sign in to
there.

The site's nav gets "Sign in" back (to `app.auspex.bot/sign-in`) only when
`app.auspex.bot` runs this mode. Until then it says "Exams".

## Order of work

1. `Domains.cs` and its tests: parsing (blank entries, an `@` or `*` refused),
   `hd` matched case-insensitively, no `hd` refused, unverified refused, an
   email whose spelling is in the domain but whose `hd` is not refused.
2. `public.json`: read in `Bank` or `Server`, written by `make-root.py
   --public`. Tests: no file, a listed exam, an unlisted one.
3. The mode: `--sign-in` in `Program.cs`, configuration from the environment
   with its refusals, the cookie and Google schemes
   (`dotnet add View/Auspex.View.csproj package Microsoft.AspNetCore.Authentication.Google`),
   forwarded headers, the gate, sign-out.
4. The interstitial with its two errors, and the index's anonymous and
   signed-in forms.
5. Tests for the gate with a test authentication scheme standing in for
   Google: anonymous to public is 200, anonymous to private is a redirect
   with the return URL, anonymous to a missing exam is the same redirect,
   signed in to private is 200, the index lists the right exams each way, a
   non-local return URL is dropped, and an unlisted email lands on the error.
   None of them calls Google.
6. Run it on this machine against a real Google client, with
   `http://localhost` as a redirect URI on that client, before anything is
   deployed.
7. Deploy (below), then put "Sign in" back in the site's nav.

Steps 1 to 5 are about the day `report-hosting.md` estimated. Step 6 needs
the user, for the Google client.

## Deploying it on app.auspex.bot

The user's part, in the Google Cloud console: an OAuth client of type "Web
application", the consent screen External with the app's name and the
site's privacy line, and the authorised redirect URI
`https://app.auspex.bot/signin-google`. A team's deployment can make its
consent screen Internal instead, which is the case for IT in
report-hosting.md.

Then, on the Container App: the id and secret as Container App secrets
mapped to the two variables, `AUSPEX_VIEW_DOMAINS` set to the owner's
domain, the entry point changed from `--public` to `--sign-in`
(`View/hosting/Containerfile`), `maxReplicas: 1`, and the root made with
`make-root.py … --public tern-docs --public agent-onboarding <any private
exams>`. The `deploy.sh` owed in `todo.md` should take the mode as an
argument rather than this being a second recipe.

## What comes after the domain list (not this plan)

Written down so the first build does not close these off, not to be built
now:

- **A report shared with someone outside the domain, not publicly.** The
  likeliest first request. Either an exact address admitted to one exam
  (the exam's own list beside `public.json`), or a link carrying a token
  that opens one exam with no sign-in. The gate should therefore decide per
  exam, from a function that is handed the exam and the person, so that a
  third answer ("this person, this exam") is one more case and not a
  rewrite.
- **Something a domain cannot express**: one person in a domain but not the
  rest, a second domain for a contractor, roles. That is user management,
  and `todo.md` already says where its list would live.

## Settled since

- **The owner's domain is a Workspace domain** (the user, 2026-11-29): a
  legacy free G Suite domain, whose accounts carry the `hd` claim, so
  `app.auspex.bot` can admit the owner by domain. Which domain is deploy
  configuration and is not written in the repository.

## Open

- **Data Protection keys**: confirm `maxReplicas: 1` and sign-out on deploy
  (above). If this mode is to serve for months, persisting the key ring may
  be worth doing in the first build rather than later.
- **What a private exam is on `app.auspex.bot`**: none exist yet. Until one
  does, this mode can be built and run locally without changing what the
  public site serves.
- **The site's privacy line**: Google's consent screen for an External app
  asks for a privacy policy URL. `auspex.bot` has none; a short page saying
  the viewer keeps an email in a cookie and nothing else would do.
