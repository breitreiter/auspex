# A fixture with services

Some stages need something to talk to: an API the code under change
calls, a documentation site, a scripted model. A fixture can bring such
services with it. They run beside the agent, the agent reaches them on
the network, and it cannot read their source or their configuration.
That last part is the point: a planted behaviour stays planted when the
agent can only ask.

Checked on 2026-11-27 with Harbor 0.26.0 on rootless podman 5.7.0 and
rootless Docker 29.1.3, both on Linux. Docker has since been taken out
(2026-12-01); where this page compares the two, that is what was
measured then. Nothing here was run on macOS.

Two fixtures in this repository have services, and are the examples to
copy: `fixtures/stub` (one service, a scripted model) and
`fixtures/tern-shop` (an API and a docs site).

## The layout

```
fixtures/<id>/
  fixture.json
  repo/                      the only thing the agent's container holds
  services/
    docker-compose.yaml
    api.py                   whatever the services run
  checks/
```

```json
"image": { "from": "python:3.13", "services": "services" }
```

`image.services` names the directory. Auspex copies it into each
task's build context beside the image, never into `repo/`, and Harbor
starts its services with the agent's container.

## The compose file

```yaml
services:
  api:
    image: python:3.13-alpine
    command: ["python", "-u", "/srv/api.py"]
    volumes:
      - ./api.py:/srv/api.py:ro
```

- **Declare no `networks`, no `network_mode` and no `ports`.** Harbor
  puts a service that declares neither of the first two in the agent's
  network namespace, so the agent reaches it at `localhost:<port>` and
  your machine listens on nothing. A service that declares one of them
  is left as written and is then somewhere else.
- **The agent uses `localhost`, not the service's name.** Service names
  do not resolve from the agent's container. Write `localhost` wherever
  the repository's settings or the prompt say where the service is, or
  give the service a name of your own (the next section).
- **Every service shares one set of ports** with the agent and with each
  other. Pick ports that do not collide, and not ones the agent's own
  work is likely to bind (a dev server's default, say).
- **Mount what the service runs, read-only, by relative path.** Paths
  are relative to the services directory.
- **Use an image the engine can pull by its full name.** Images are
  pulled by the engine, so the agent's network policy does not stop
  them; a short name needs podman's search registry
  ([`podman.md`](podman.md), section 3).
- Leave `main` out. It is the agent's container and Harbor's to define.
  Auspex adds one line for it (below); if you declare `main` yourself,
  yours is kept and Auspex's is not added.

One directory appears beside the compose file for a service to mount:

- `./params/<NAME>`: each tree parameter the fixture declares, empty
  when the configuration sets none. A docs service mounts one and serves
  it, so the agent reads the docs over HTTP and cannot search them on
  disk. `fixtures/tern-shop`'s docs site serves `./params/DOCS`.

## Saying when the services are ready

Harbor starts the agent as soon as the containers are started, and on
podman it does not honour a compose `healthcheck` or `depends_on:
condition: service_healthy`. Left at that, a service that takes ten
seconds to come up answers "connection refused" to an agent that reaches
for it in the first few, and some agents never look again. A service
that failed to start at all (a bad command, a config it cannot parse)
leaves the agent working against nothing, and the try comes back whole.

So a fixture with services says when they are ready:

```json
"image": {
  "services": "services",
  "ready": { "command": "curl -sf http://localhost:8080/health", "timeout_s": 120 }
}
```

- **The command runs in the agent's container,** where every service is
  at `localhost` and under its `image.hosts` names, with the tools the
  fixture's image holds. It succeeds (exit 0) once everything the agent
  will reach answers; for several services, join their probes with
  `&&`. Without `curl` or `wget` in the image, bash can ask a port:
  `bash -c '</dev/tcp/127.0.0.1/8080'`.
- **Before the first stage it is waited on** for up to `timeout_s`
  (120 when not given), and the agent is started only once it succeeds.
- **Before each later stage it is asked again,** three times at most.
  A service that answered once and no longer does has exited.
- **A try whose services are not ready is lost,** with that as its
  reason ("the fixture's services were not ready"), and the next `run`
  makes another. No agent is started against nothing and nothing of
  the try is counted.
- **The checks wait on the same command** before the first of them
  runs, as the checks' container gets a fresh copy of every service
  that starts as late. Where it never succeeds they run all the same
  and each says what it found; the command's last words are in the
  attempt's `verifier/ready.out`.
- It is part of the fixture's `image` block, so it is part of what a
  try met: adding or changing it makes the tries already made stale.

File modes are no longer yours to mind. Git keeps no read bits, so a
checkout under a tight umask, or a fixture copied with `cp`, can hold a
file of mode 640, which a rootless container's user cannot read; a
service whose config was such a file exited before the agent's first
turn. Auspex now writes every file of a compiled task readable by
anyone (644, or 755 where it was executable).

## A name for a service

`localhost` is not always enough. Docs that link to themselves by a full
URL, a client that dials one fixed host, or an endpoint that is TLS-only
and whose certificate names a host all need the service to answer under
a real name. The fixture says which names resolve, and to what:

```json
"image": {
  "from": "python:3.13", "services": "services",
  "hosts": { "docs.example.com": "127.0.0.1", "api.example.com": "127.0.0.1" }
}
```

- **Each name resolves to its address in the agent's container and in
  every service beside it.** `127.0.0.1` is a service of the fixture,
  since they share one loopback. The address is IPv4.
- **Do not write `extra_hosts` on `main` yourself.** The agent's
  container joins another container's network namespace, and podman
  then refuses host entries on it ("cannot set extra host entries when
  the container is joined to another containers network namespace").
  Auspex puts the names where they are accepted.
- **A name still needs a port and, for HTTPS, a certificate.** The name
  only resolves. A service that is to answer `https://api.example.com`
  listens on 443 with a certificate for that name, and the image trusts
  the authority that signed it (a step in `image.run`).
- **A name you map is the service's for the whole try**, whatever the
  network policy: the agent never reaches the real host of that name
  from its container. A vendor's own web tools are another matter
  ([`network.md`](network.md), "Vendor web tools are off").
- The checks' container resolves the same names (below).

`hosts` is part of the `image` block, so changing it makes the tries
already made stale.

Checked on 2026-11-30 with Harbor 0.26.0 on rootless podman 5.7.0:
`fixtures/tally` answers at `tally.test`, and the second stage of
`Auspex.Tests/exams/evidence-harbor` reaches it by that name. Not run on
Docker.

## What the agent can and cannot see

Measured from inside a trial, the agent running as root:

| Of the service | podman | Docker |
|---|---|---|
| Its ports at `localhost` | reached | reached |
| Which ports are listening | seen | seen |
| Its process | not visible | not visible |
| Its files, source and environment | not reachable | not reachable |
| Its traffic on the shared loopback | not readable | not readable, because Auspex drops `NET_RAW` |

On Docker a container holds the `NET_RAW` capability by default, and
with it an agent could capture everything a service says on the loopback
they share: one service calling another, a header with a secret in it.
Auspex writes `main: { cap_drop: [NET_RAW] }` into the task's compose
file, and the capture is then refused. The cost is `ping` for the agent
on Docker. (A task has a compose file when its fixture has services or
a port of your machine is relayed to it, so those are the tasks with no
ping there.)

So:

- **What a service holds and does not send is out of the agent's
  reach.** What it answers to a request is not. If the API will hand its
  planted behaviour to anyone who asks the right URL, the agent may ask.
- **The agent can use the service as a client would, as often as it
  likes.** It can probe it, and it can change its state. A check that
  depends on the service's state should not trust the copy the agent
  talked to (below).
- **The agent cannot take over a port a service holds**, though it can
  bind any other.

## The checks get services of their own

Checks run after the agent, in a separate container with no network.
Harbor builds that container from the same environment as the agent's,
compose file included, so **every service of the fixture is started
again beside the checks, fresh**: the same ports at `localhost`, the
same names (`image.hosts`), and none of the state the agent left. It is
never the copy the agent talked to. (Until 2026-11-30 this page said the
checks get no services. That was wrong.)

What follows from it:

- **A check can use the service as it finds it**, on its usual port. It
  is the better test: the service the checks ask is one the agent never
  touched. Reset or configure it first if the check needs a known state.
- **A check cannot start a second copy on the same port**, since the
  first holds it. One that wants its own process (to pass it test-only
  settings, say) starts it from the fixture's copy on a spare port:

  ```bash
  python -u "$AUSPEX_FIXTURE/services/tern_api.py" &
  ```

  `exams/tern-docs/checks/acceptance.sh` does this, and moves to a spare
  port when the usual one is taken, which in the checks' container it
  always is.
- **A port that cannot move is the service's.** When the code under
  change dials one fixed address (443 on a named host), the check has to
  use the copy that is there, so the service needs a way to be reset and
  configured over its own API.
- **Nothing the agent did to a service is visible here.** That is the
  next section.
- **A shakedown on the host is not the same.** There no service runs
  until the check starts one, so write the check to work both ways: use
  what answers, start one when nothing does.

Checked on 2026-11-30 with Harbor 0.26.0 on rootless podman 5.7.0:
`fixtures/tally`'s check `another-tally` asks the tally from inside the
checks' container in every stage, and passes when it answers with an
empty record. Not run on Docker.

## Evidence from a service

Some checks grade what the agent did to a service: which records it
created, which endpoints it called and in what order. Only the service
the agent talked to knows that, and the checks cannot reach it. So the
fixture says what each service hands over:

```json
"image": {
  "from": "python:3.13", "services": "services",
  "collect": [
    { "service": "api",
      "command": "mkdir -p /evidence && wget -qO /evidence/requests.txt http://127.0.0.1:8090/requests",
      "path": "/evidence/requests.txt" }
  ]
}
```

As each stage ends, after the agent's turn and after the diff is taken,
Harbor runs `command` in that service's own container, copies `path` (a
file or a directory) out of it, and puts it at the same path in the
container that stage's checks run in. A check reads where from
`AUSPEX_EVIDENCE_<SERVICE>`, the service's name in capitals with
anything else as an underscore (`AUSPEX_EVIDENCE_API`):

```bash
[ -f "$AUSPEX_EVIDENCE_API" ] || { echo "no evidence from the api"; exit 3; }
grep -qxF "POST /records/alpha" "$AUSPEX_EVIDENCE_API"
```

- **It comes from the service's filesystem, which the agent cannot
  write.** It is still a record of what the service was sent, and the
  agent can send it anything. Grade what the record says happened; do
  not treat it as a secret the agent could not have shaped.
- **One entry a service.** For more than one file, make `path` a
  directory.
- **`path` is absolute and is the same in both containers**, so it may
  not be under `/app`, `/tests` or `/logs`, which the checks' container
  uses.
- **A command that fails stops nothing.** Harbor notes it in the trial's
  log and goes on, and the check then finds no file. Exit with something
  other than 0, 1 or 2 there, so the stage reads `error` (the evidence
  did not arrive) and never as the agent's failure.
- **The command runs in the service's container, with its tools.** In an
  Alpine image `localhost` resolves to IPv6 first: ask `127.0.0.1` when
  the service listens on IPv4 only. A service that writes its record to
  a file as it goes needs only `"command": "true"`.
- **A service is not restored between stages.** The workspace is; the
  service keeps what earlier stages of the try did to it, and each
  stage's evidence is the record up to then. Have the check look for
  what its stage was to do, or have the command hand over only what is
  new.
- **On the last stage of a try the agent's container is stopped before
  the service is asked**; on the earlier ones it is not, so a process
  the agent left running can still call the service while the command
  runs.
- **Through Harbor only.** A bare run starts no services, so there is no
  evidence and the variable is not set.

`collect` is part of the `image` block, so changing it makes the tries
already made stale: what a check can see is part of what a try was made
under.

### When the agent adds dependencies

The checks have no network, and the image holds only the packages the
fixture started with. An agent that adds a dependency downloads it
during its turn, into a cache in its own container; a check that then
builds the agent's tree finds the cache without it and cannot fetch.
The cache has to travel to the checks, and `collect` can carry it when a
service shares it:

```yaml
services:
  main:
    cap_drop: [NET_RAW]
    volumes:
      - packages:/var/cache/packages
  packages:
    image: python:3.13-alpine
    command: ["sleep", "infinity"]
    depends_on: [main]
    volumes:
      - packages:/var/cache/packages
volumes:
  packages:
```

```json
"collect": [ { "service": "packages", "command": "true", "path": "/var/cache/packages" } ]
```

`/var/cache/packages` stands for wherever the package manager keeps
what it downloads.

- The volume takes the image's content at that path when `main` first
  mounts it, so what `image.run` restored is still there. `depends_on`
  makes `main` the first.
- The checks find the whole cache at the same path, the fixture's
  packages and the agent's additions, and build offline.
- Declaring `main` here means Auspex leaves it as written: keep the
  `cap_drop` line, which Auspex otherwise adds.
- The agent needs the package registry during its turn
  (`image.allowed_hosts`), and nothing else.
- The whole cache is copied out and in on every stage. Keep it to the
  package cache, not a build tree.

Run on 2026-11-30 with Harbor 0.26.0 on rootless podman 5.7.0, with a
stand-in for the cache: a file the image held and one the agent added in
each stage all reached the checks. Not run with a real package manager,
and not on Docker.

Checked on 2026-11-30 with Harbor 0.26.0 on rootless podman 5.7.0, on a
try of three stages, with the agent's network closed and under an
allowlist. Not run on Docker. `fixtures/tally` with
`Auspex.Tests/exams/evidence-harbor` is the scripted example, with no
model.

## A model that is a service

`fixtures/stub` runs a scripted model as a service, and the agents' base
URLs point at `http://localhost:8765`. Since a base URL at `localhost`
otherwise means the machine that runs Auspex, the fixture says the port
is its own:

```json
"image": { "from": "…", "services": "services", "serves": [8765] }
```

Only a port a model endpoint uses needs listing. `tern-shop` lists none.

## A service that asks a model

A service may need a model of its own: a simulated user that writes its
replies, say. The fixture says what the model is, and the machine says
where it is served, so the fixture holds no address and no key:

```json
"image": { "services": "services", "models": { "writer": { "family": "claude", "class": "haiku" } } }
```

```yaml
services:
  user:
    image: python:3.13-alpine
    command: ["python", "-u", "/user/user.py"]
    environment:
      MODEL_URL: ${AUSPEX_MODEL_WRITER_URL}
      MODEL: ${AUSPEX_MODEL_WRITER_MODEL}
      MODEL_KEY: ${AUSPEX_MODEL_WRITER_KEY}
```

The endpoint is an OpenAI-dialect chat completions one (a `chat` entry
of `judges`). Its host is opened to the task, and so to the agent, which
shares the service's network; the key is in the service's environment,
which the agent cannot read. `fixtures/asked-model` is a worked one.
Checked through Harbor on podman and on a bare try on 2026-12-28; bare,
the try's hook is handed the same variables and starts the service itself
(`exams/ask-model-bare`).

## A service you cannot bring

- **A real service on the internet** that cannot sensibly be simulated:
  name its host in `image.allowed_hosts`. Every web port of that host is
  then open to the agent ([`network.md`](network.md)).
- **Something running on your machine**, early in an exam's life: name
  its port in `image.host_ports`, and it is relayed to the agent's
  `localhost`. The exam then depends on something it does not hold, so
  no one else can run it and no later run is the same. Move it into
  `services/` before the results matter.

## Changing a service

The job's hash covers the fixture's `repo/` and its `image` block, not
the files under `services/`. Edit a service and the tries already
made stay current, though they met a different service. Treat it as
[`configuration.md`](configuration.md), "When an exam gets a copy",
says of any change to the world: copy the fixture and the exam to new
ids.

## Proving it for free

Before any model runs: a `reference/` script that applies a known-good
change and runs the checks, with a failing side
(`exams/tern-docs/reference/shakedown.sh`). That a machine runs
services beside an agent at all is what conformance shows, with the stub
as the model and no cost ([`podman.md`](podman.md), section 7).

## Moving between machines

`fixtures/stub` ran unchanged on rootless podman and rootless Docker.
Use images published for both Intel and Apple processors if the exam
will move between an Apple laptop and a Linux server; the `python:*-alpine` images
do. Harbor is changing how services are placed on Docker (its pull
request 4427, open on 2026-11-26, gives each service its own namespace,
reached by name). The exam's `harbor.version` pin is what keeps a
fixture working as written until Auspex follows.
