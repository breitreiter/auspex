# A private viewer for your team

How to put the viewer (`auspex-view`) on a host your team can reach, so the
people in your organisation can read your exams' reports by link, and nobody
else can. It is how `app.auspex.bot` runs.

What it gives:

- Sign-in with Google, for the accounts of **one Google Workspace domain**,
  and nobody else. A person who joins or leaves your organisation is
  handled by your directory, not by the viewer.
- Exams you choose can be public: readable by anyone, with no sign-in.
  The rest need the sign-in.
- Read-only. The viewer holds no model key, makes no model call and writes
  nothing. What it serves is baked into its image when the image is built:
  a new report is a new image.

What it does not give, yet: a list of people finer than a domain, a link
that shares one report with someone outside the domain, or uploading a
report without building an image. Everyone who signs in sees every exam in
the image.

**If all you have is a site that serves files**, or you only want to
send one report to someone, skip all of this: [a report as a folder of
files](#a-report-as-a-folder-of-files), at the end, needs no container,
no Google client and no host of your own.

## What you need

- Your organisation on **Google Workspace** (a legacy free G Suite domain
  works). A consumer Gmail account cannot sign in: the viewer admits an
  account by the domain Google says it belongs to, not by its address.
- Someone who can create a project in your organisation's Google Cloud
  console (no billing is needed for sign-in).
- A host that runs a container and ends TLS in front of it: Azure Container
  Apps is the worked example below; any host that does both will serve.
- On the machine that builds the image: this repository with `dotnet build`
  done, the .NET 10 SDK, Python 3, and podman (or Docker).

## 1. The Google client

In the **Google Cloud console** (`console.cloud.google.com`, not the
Workspace Admin console at `admin.google.com`, which has no projects),
signed in as someone in your domain:

1. Create a project **inside your organisation**: the project picker at
   the top of the page, then **New project**, with your domain as its
   **Organisation** and as its **Parent resource** (older forms call it
   "Location"), not "No organisation". If your domain is not offered,
   Internal (step 2) will not be either; choose External there instead,
   since the viewer checks the domain itself.
2. **Google Auth Platform → Branding** (or "OAuth consent screen"): give the
   app a name. For **Audience**, choose **Internal**. Internal is Google's
   own form of "this domain only": only your organisation's accounts can
   sign in at all, Google does not review the app, and no privacy policy
   page is asked for. The viewer checks the domain itself too, so a client
   made External by mistake still admits no one else.
3. **Data access**: the scopes `openid` and `.../auth/userinfo.email`. The
   viewer asks for nothing more, so Google sends no name or picture.
4. **Clients → Create client**, type **Web application**. Under
   **Authorised redirect URIs** add `https://<your host>/signin-google`,
   and `http://localhost:5300/signin-google` to try it on your own machine
   first. Leave "Use this client for an AI-powered agent" unticked.
5. **Click Save**, at the very bottom of the client's page: a small
   button, easy to miss. Until you do, nothing you entered is kept, and
   signing in fails with `Error 400: redirect_uri_mismatch`, which names
   the address the viewer sent. The same holds whenever you add a redirect
   URI later. A saved change can take a few minutes to reach Google's
   sign-in.

Keep the client ID and the client secret. The secret goes into your host's
secret store and nowhere else: never into the image or a committed file.

## 2. The root and the image

The viewer serves a **root**: a directory shaped like Auspex's own, holding
only what the pages read. `auspex publish` makes one from yours, an exam at
a time into the same directory:

```bash
auspex publish readme-answers --dir /tmp/team-root
auspex publish our-exam --dir /tmp/team-root
echo '{ "schema": "public/1", "exams": ["readme-answers"] }' > /tmp/team-root/public.json
```

- Each exam listed in the root's `public.json` (`public/1`) is open to
  anyone. The others need a sign-in. With no file, every exam needs one.
  The file is the deployment's, so you write it; `publish` does not.
- Every current, whole try goes in, and of each stage only the evidence
  and its grades. `checks.json`, a judge's verdict files and the work
  directory stay on your machine.
- In the manifests and log entries, where a machine's name, its paths and
  its gateway are recorded, your machine's name, your home directory and
  the path of Auspex's root are replaced. Anything else to replace there,
  and any text that must never go out, is declared in `exams/auspex.json`
  (`publish.scrub`, `publish.refuse`; [cli.md](cli.md#publishing)).
- Anything shaped like an API key refuses the publish and nothing is
  written; the output names each file and what in it looked like a key,
  cut short. A placeholder your exam or a fixture commits (an
  `env.example`'s `sk-ant-your-key`) does not refuse, even quoted in a
  trajectory. The evidence itself is never edited, so what a trajectory still
  says of your machine is listed as the first lines of the output:
  **read those files** before the root goes anywhere.

Then the image, from a directory holding the viewer's publish as `app/`
and the root as `root/`:

```bash
dotnet publish View/Auspex.View.csproj -c Release -o /tmp/ctx/app
cp -r /tmp/team-root /tmp/ctx/root
cp View/hosting/Containerfile /tmp/ctx/Dockerfile
podman build -t team-viewer:1 /tmp/ctx
```

`View/hosting/deploy.sh` does all of this in one step, searches the root
for leaks, runs the image on this machine and reads every exam's page
before it pushes anything. It reads its registry, app and scrubs from
`~/.config/auspex/deploy.env`; the script's head says what goes there.

## 3. Try it on your own machine

```bash
export AUSPEX_VIEW_GOOGLE_CLIENT_ID=<client id>
export AUSPEX_VIEW_GOOGLE_CLIENT_SECRET=<client secret>
export AUSPEX_VIEW_DOMAIN=example.org
dotnet View/bin/Debug/net10.0/auspex-view.dll /tmp/team-root --sign-in --port 5300
```

Open `http://localhost:5300`. The public exams are listed; any other exam's
address sends you to `/sign-in`. Sign in with an account of the domain and
every exam is listed, with "Signed in as …" at the top of the index. An
account outside the domain comes back to `/sign-in`, which names it and
says why.

The viewer refuses to start when a variable is missing, when the domain is
not one bare domain (`example.org`: no `@`, `*`, comma or scheme), or when
`public.json` names an exam the root does not hold, and says which.

## 4. Run it on your host

The image runs `auspex-view /root-published --port 8080 --public` unless it
is given other arguments. For a team, give it **`--sign-in`**, and:

- the three variables, the secret from the host's secret store;
- **one copy** of the container. The sign-in cookie is protected by keys
  each copy makes when it starts, so a second copy cannot read the first
  one's cookies, and a new image signs everyone out (signing in again is
  one click);
- TLS in front, forwarding `X-Forwarded-Proto` and `X-Forwarded-Host`, so
  that the address Google sends people back to is `https://<your host>/…`.
  Every proxy in front is trusted, so the container must be reachable only
  through the host's ingress.

On **Azure Container Apps**, with the image pushed to a registry the app
can pull from:

```bash
az containerapp create -g <group> -n team-viewer --environment <environment> \
  --image <registry>/team-viewer:1 --ingress external --target-port 8080 \
  --min-replicas 1 --max-replicas 1 \
  --secrets google-secret=<client secret> \
  --env-vars AUSPEX_VIEW_GOOGLE_CLIENT_ID=<client id> \
             AUSPEX_VIEW_GOOGLE_CLIENT_SECRET=secretref:google-secret \
             AUSPEX_VIEW_DOMAIN=example.org \
  --args=--sign-in
```

`--args=--sign-in` is written with `=` so that `az` does not read
`--sign-in` as one of its own flags. Bind your own host name to the app
(`az containerapp hostname add` and `bind`), and make sure it is the one
in the client's redirect URI. Ingress health checks can use `/healthz`,
which is open.

A new report is a new image: make the root again, build, push, and point
the app at the new tag (`az containerapp update --image …`).

## Reading it with an agent

Every page of an exam has a **Share** button, which copies a link to the
exam's results as JSON (`?format=json`): the same answer `auspex compare`
gives, or the exam's `configurations/7`. Paste it to
your agent. An agent cannot sign in with Google, so for now only a
public exam's link works for it; a private exam's pages have no Share
button until its link can carry a key that expires after a few days.

## 5. As a remix

The viewer is one container with its root baked in, so a remix that keeps
the image as it is and changes what surrounds it needs nothing from us:
your own build of the root, your own registry, your own host. What lives in
the image's code, and would be a fork today: the sign-in provider (Google
only), the rule that admits a person (one domain), and the pages.

What is planned, and not built: sharing one report with a list of addresses
and domains, whose readers sign in with a code sent by email. Until then, see
[behind a login by email](#behind-a-login-by-email).

## A report as a folder of files

One exam's report can be written out as plain files: the same pages the
viewer serves, with nothing running behind them. Any server of static
files will do, under any path, behind whatever login your site already
has. Two commands, from your Auspex root:

```bash
auspex publish our-exam --dir /tmp/our-exam-root
auspex-view /tmp/our-exam-root --export /tmp/our-exam-report our-exam
```

The first makes the published root (above: your machine taken out of the
records, and refused if anything shaped like a key is in it; read the
files it lists before going on). The second writes the folder: the exam's
page as `index.html`, every page under it in a directory of its own, and
`assets/`. Upload the folder, or zip it and send it.

- **It is one exam at one moment.** A new report is a new export that
  replaces the old folder. Whoever exports is the one whose tries are in
  it: several people adding tries to one report is what the viewer on a
  host is for.
- **Every link is relative**, so the folder works at
  `https://reports.example.org/anything/our-exam/` as well as at a
  site's top. No address in it carries a query string.
- **Auspex's own JSON is in it**: `index.json` beside the exam's page
  (`configurations/7`), and beside each comparison's page
  (`answer/6`). The Share button copies that file's address, for an agent
  to read where the host lets it.
- **To look at it on your own machine**, serve it:
  `python3 -m http.server -d /tmp/our-exam-report`, or
  `npx serve /tmp/our-exam-report`. Opened straight from disk the pages
  read correctly and their links work, but a browser will not run their
  scripts from a file, so nothing folds, filters or compares.
- What is left out is what needs a server: the list of exams, sign-in,
  and comparing as of an arbitrary time.
- **A link to a try that was not published is left as text.** `publish`
  leaves out tries made from uncommitted files, and an Analysis or a check
  may cite one. The export names them.

### Behind a login by email

To let everyone at another organisation read a report, and nobody else,
put the folder behind a login that sends a code by email. Readers need no
account and no particular mail provider. This is how with Cloudflare, on
the free plan; you need Node and a Cloudflare account.

1. In an empty directory, make `blank/index.html` with nothing of the report
   in it, and `wrangler.jsonc`:

   ```json
   {
     "name": "a-neutral-name",
     "compatibility_date": "2026-11-23",
     "workers_dev": true,
     "preview_urls": false,
     "assets": { "directory": "./blank" }
   }
   ```

   The name is in the address, so it should not say whose report it is.
   Run `npx wrangler login`, then `npx wrangler deploy`. **The page is public
   at this point**, which is why it is blank.
2. In the Cloudflare dashboard, under **Zero Trust → Integrations → Identity
   providers**, add **One-time PIN**.
3. Under **Workers & Pages**, open the Worker, then **Access → Protect this
   Worker behind Access**. Choose **All traffic**, not "Previews only", with
   a policy that allows **Emails ending in** `@example.com`. Several domains
   or addresses all go under **Include**; under **Require**, a reader would
   have to match every one.
4. Under **Zero Trust → Access controls → Applications**, leave One-time PIN as
   the application's only login method.
5. **Check it signed out**: `curl -sI https://<the address>/` must answer `302`
   to `cloudflareaccess.com`. If it answers `200`, it is not locked.
6. Only then set `directory` to the exported folder, run `npx wrangler deploy`
   again, and repeat the check, on `/index.json` too.
7. Sign in with an address that is allowed, and try one that is not. Then send
   the link. A mail filter may hold the code: it comes from
   `noreply@notify.cloudflare.com`.

An agent cannot sign in this way. To take the report down, delete the
Worker.

