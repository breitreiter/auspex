---
type: plan
title: Viewer sign-in — the "sign-in required" mode
created: 2026-11-29
status: built and live on app.auspex.bot (image v8, 2026-11-30); merged to master
---

# Viewer sign-in

The build plan for the third viewer mode that `report-hosting.md` decided on
2026-11-29: **sign-in required**, with Google sign-in inside the app and the
one Google Workspace domain it admits given at deploy time. Exams marked public stay
readable with no sign-in. That plan says what and why. This one says how,
in an order that can be built and checked a step at a time.

Live on `app.auspex.bot` since 2026-11-30 (image `v8`, revision
`auspex-app--0000008`): the user's client is Internal under the owner's
domain, a local sign-in through Google worked first, and both exams are
public. The site's nav says "Exams", with no "Sign in" (decided).

**Why now** (the user, 2026-11-29): the launch post moved to Tuesday
2026-12-01 and reads better with a sign-in that works on `app.auspex.bot`,
and the viewer cannot be used at work without one. It is built on a branch,
overnight, as far as it gets. `app.auspex.bot` is the first deployment; the
user builds the team viewer on Vercel separately, on a work machine, and
brings back what it teaches.

## Decided already (report-hosting.md)

- Google is the only sign-in. ASP.NET's Google handler runs in the app, not
  a host's built-in authentication, so the mode works the same on Azure,
  Vercel or anywhere else.
- **Who may sign in is everyone in one domain** (the user, 2026-11-29, in
  place of the earlier "`*@domain` or an exact email"): each deployment has
  a single Google Workspace domain, given at deploy time, and only that
  domain's accounts may sign in. Nothing finer. A domain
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

- **Decided on 2026-11-29 from the open list** (the user): sign-ins need not
  survive a deploy (one copy of the app, re-authenticate after a new image);
  no "Sign in" in the site's nav while only one domain can sign in; the
  public exams are named in the root's `public.json`, made now, before more
  people make roots; and the defaults below (a 14-day sliding sign-in, sign
  out by a link, a misspelled exam sent to sign-in like a private one).
- **Docs owed with it**: how to set up a private viewer for a team, plain or
  as a remix (below).

## Built (2026-11-29, overnight, branch `viewer-sign-in`)

Steps 1 to 5 and 8 below, and the deploy script of step 7, as planned,
with these departures:

- The challenge also sends `prompt=select_account`, so someone refused for
  the wrong account can pick another, and asks only for `openid email`: no
  profile, so Google sends no name or picture.
- `Server.Local` keeps a return address only when it is a path on the
  site (`/x`, never `//x` or `/\x`).
- The image's mode is its arguments: `ENTRYPOINT` ends at `--port 8080`
  and `CMD ["--public"]`, so the live app is unchanged until a deploy
  passes `--args=--sign-in` (az reads a bare `--sign-in` as its own flag).
- `View/hosting/deploy.sh` is the v5 and v6 recipe as one script, the mode
  an argument; this machine's registry, app and scrubs are in
  `~/.config/auspex/deploy.env`. Its leak check lets a key-shaped string
  through only in a file identical to the committed one (the shakedown's
  planted fake key in `agent-onboarding`). `make-root.py` copies an exam's
  directory over one an earlier exam's borrowed file had made.
- Not tested against Google itself: the tests forge the server's own
  cookie, and the decision made on Google's answer (`SignIn.Keep`) is
  tested on claims as the handler maps them from v3 userinfo, which is the
  endpoint the 10.0.15 handler calls (`email_verified`, `hd`).

## The build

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
| `AUSPEX_VIEW_DOMAIN` | the one Google Workspace domain admitted |

The viewer refuses to start in `--sign-in` mode when any of them is missing,
or when the domain is not a bare domain (an `@`, a `*`, a comma, a slash or
a scheme in it), and says which.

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
- On the ticket: refuse unless `email_verified` is true and `hd` is the
  domain (compared case-insensitively). An account outside them is
  signed out at once and sent to `/sign-in?error=not-listed&email=<email>`;
  the page says that this site admits accounts in its organisation's
  domain, and names the email so someone in the wrong Google account can
  tell. A consumer account has no `hd` and lands there too.
- The challenge sends Google's `hd` parameter with the domain, so the
  account chooser offers only that domain's accounts. It is a hint, not
  the check: the check is the claim. A remote failure (the person
  cancelled, or Google returned an error) goes to `/sign-in?error=google`
  through `OnRemoteFailure`, never to ASP.NET's error page.
- `GET /sign-out` clears the cookie and goes to `/`. It is a GET because the
  viewer has no forms and no antiforgery setup, and signing out does no
  harm worth a CSRF defence.
- The cookie holds the email and nothing else. Nothing is logged about who
  signed in, which matches the viewer having no logging today.
- The settings and the domain check are one record, `SignIn` in
  `View/SignIn.cs` (`SignIn.FromEnvironment`, `SignIn.Admits(hd,
  verified)`), so the check can be tested without a server.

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

Decided (the user, 2026-11-29): `maxReplicas: 1` on a `--sign-in`
deployment, and a new image signs people out; re-authenticating is
painless. If that ever stops being true, persist the key ring (Blob Storage
through `Azure.Extensions.AspNetCore.DataProtection.Blobs` on Azure; Vercel
would need its own answer).

### The interstitial

`/sign-in` goes back to being a page: the closed-beta wording from
report-hosting.md, the button (Google's standard one, vendored as an asset
like everything else, so the page fetches nothing from Google until it is
pressed), and the error above it when there is one. Under `--public` it
stays the redirect to `/` it is now, since there is nothing to sign in to
there.

The site's nav stays "Exams" (the user, 2026-11-29): while one domain can
sign in, a public "Sign in" is a door only its owner can use. The owner goes
to `app.auspex.bot/sign-in`, and a private page sends them there by itself.

## Order of work

1. `SignIn.cs` and its tests: the settings refused when missing or not a
   bare domain, `hd` matched case-insensitively, no `hd` refused, unverified
   refused, an email whose spelling is in the domain but whose `hd` is not
   refused.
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
7. Deploy (below).
8. The guide: `docs/team-viewer.md`, how to set up a private viewer for a
   team: the Google client, the root, the image, the variables, on any host
   that runs a container, with Azure Container Apps as the worked example
   and Vercel pointed at once the user's learnings come back. It says what
   a remix would change (its own image, its own root-making) and nothing
   more until someone remixes it.

Steps 1 to 5 are about the day `report-hosting.md` estimated. Step 6 needs
the user, for the Google client.

## Deploying it on app.auspex.bot

The user's part, in the Google Cloud console: a project made under the
domain's organisation (not a personal project), its OAuth consent screen
with the user type **Internal**, and an OAuth client of type "Web
application" with the authorised redirect URI
`https://app.auspex.bot/signin-google`. Internal is Google's own form of
"one domain only": only accounts of the organisation that owns the project
can sign in, Google does not review the app, and no privacy policy page is
asked for. The viewer still checks `hd` itself, so a project made External
by mistake admits no one else. A team's deployment does the same in its
company's organisation.

Then, on the Container App: the id and secret as Container App secrets
mapped to the two variables, `AUSPEX_VIEW_DOMAIN` set to the owner's
domain, the entry point changed from `--public` to `--sign-in`
(`View/hosting/Containerfile`), `maxReplicas: 1`, and the root made with
`make-root.py … --public tern-docs --public agent-onboarding <any private
exams>`. The `deploy.sh` owed in `todo.md` should take the mode as an
argument rather than this being a second recipe.

## What comes after the domain list (not this plan)

Written down so the first build does not close these off, not to be built
now:

- **A report shared with someone outside the domain, not publicly.** The
  likeliest first request, and the answer when it comes (the user,
  2026-11-29): a shared key that opens one exam's report and nothing else,
  and expires after about five days. No account, no address list. So the
  gate should decide per exam, from a function handed the exam and who is
  asking, so that "holds a key for this exam" is one more case and not a
  rewrite. The plan that builds it, as a Share button whose link an agent
  can read too, is `share-link.md` (2026-11-30).
- **Something a domain cannot express**: one person in a domain but not the
  rest, a second domain for a contractor, roles. That is user management,
  and `todo.md` already says where its list would live.

## Settled since

- **The consent screen is Internal**, one domain per deployment (above).
- **The owner's domain is a Workspace domain** (the user, 2026-11-29): a
  legacy free G Suite domain, whose accounts carry the `hd` claim, so
  `app.auspex.bot` can admit the owner by domain. Which domain is deploy
  configuration and is not written in the repository.

## Open

- **What a private exam is on `app.auspex.bot`**: none exist yet, so signed
  in and anonymous see the same two exams there. One private exam (a
  scripted one such as `playground` would do) makes the sign-in visible.
