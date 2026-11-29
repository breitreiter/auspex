---
type: learnings
title: The viewer on Vercel
created: 2026-11-29
---

# The viewer on Vercel

The question, 2026-11-29: a company that has standardized on Vercel wants to
host the viewer there. Can it? Yes, most likely, as the same container that
`app.auspex.bot` runs on Azure. Nothing was built or tried: this is a reading
of Vercel's docs against the code, and the open points are marked as open.

## What Vercel offers

- **No .NET runtime of its own.** Vercel's own function runtimes are Node.js,
  Bun, Python and Edge.
- **A Container Runtime, in Beta on every plan.** A function can be any OCI
  image. Vercel has a guide for ASP.NET Core: the .NET 10 SDK publishes, then
  the ASP.NET runtime image carries the output, the same two stages we would
  write.
- **The filesystem is read-only**, apart from up to 500 MB of `/tmp`.
- **The port is 80 by default**, or the project's `PORT` setting. The .NET
  images default to 8080.
- **Not yet with a custom image:** Secure Compute and static IPs.
- **Which build file:** the docs disagree. One page says `Dockerfile.vercel`;
  another says a root `Dockerfile` is enough when no framework is detected.

## Why the viewer fits

- **It writes nothing.** No viewer code writes a file. The one write in the
  Auspex code it calls is `Predictions.Stamp`, and only the `auspex` verbs
  call that (`Verbs.cs`), never `Measured.cs`. A read-only filesystem is
  therefore fine.
- **No key and no model call** (`View/CLAUDE.md`, "the line"). Vercel holds
  no secret.
- **The root is baked into the image** (`View/hosting/Containerfile`, on a
  root made by `make-root.py`). It needs no volume and no database, and a new
  publish is a new image, as on Azure.
- **`--public`** already listens on every address and asks for no token.

## What would change

1. **The port.** The Containerfile passes `--port 8080`. Either pass Vercel's
   port, or have `Program.cs` read `$PORT` when no `--port` is given. Either
   is a one-line change.
2. **Who builds the image.** The Containerfile expects a context that already
   holds `app/` (the publish) and `root/`. Either Vercel's build runs
   `dotnet publish` and `make-root.py`, or both are made here and the result
   is deployed. **Open:** when the registry built the image on Azure from an
   uploaded context, the tries read as stale, and nobody found out why
   (`project/where-we-are.md`). A build on Vercel would likely do the same, so
   settle that first.
3. **Cold starts.** Each new instance computes an exam's report on its first
   request, which is the heavy part (`View/Server.cs`, the comment on caching).
   The Container App stays warm; a Vercel function may not. **Open:** measure
   it before promising anyone a page time.

## The fallback: a static export

If the Container Runtime does not hold up (it is in Beta), crawl the
`--public` server, as `Auspex.View.Tests` already does, and deploy the HTML as
a plain static site. The cost is in the addresses:

- `compare?configuration=…&against=…` and `coverage?as_of=…` are query
  strings, which a static host ignores. They would have to become paths.
- The exam page lets a person tick any two configurations to compare, so each
  pair would need to be rendered in advance (N² pages per exam). An `as_of`
  time cannot be rendered in advance at all, so it would be dropped from the
  static copy.
- `?show=` and `?check=` on a stage page would need the same treatment, or a
  script.

This is also the "static read-only demo" that `project/view/demo.md` and
`project/plans/report-hosting.md` already mention.

## Recommendation

The container first: the port change, a build file, and the stale-tries
question answered. The static export only if Beta lets us down.

## Sources

- https://vercel.com/docs/functions/runtimes/container
- https://vercel.com/kb/guide/dot-net-asp-net-on-vercel-with-docker
- https://vercel.com/docs/functions/runtimes
- https://vercel.com/kb/docker
