# Run on another engine

**Inside: this is a fork.** Not run for this page. Nothing here is
promised, and the files named below move.

## What you want

"I need the coding agents under test to run on Docker, on macOS, or on a
sandbox service, and Auspex supports rootless podman on Linux."

## What Auspex already does

Coding agents under test run in containers through Harbor. Auspex
compiles each try into a Harbor task, starts Harbor, and reads back what
Harbor wrote. Which engine Harbor uses is one setting in the machine's
config, `harbor.engine`: `docker` or `podman`.

- **Podman, rootless, on Arch and Ubuntu** is supported:
  [podman.md](../../podman.md).
- **Docker on Linux** is in the code and is the default when the field
  is left out, but it is not maintained. Its guide,
  [docker.md](../../docker.md), says when it last worked: 2026-11-27,
  rootless Docker 29.1.3. If that is your engine, start there, and
  expect to fix what has drifted since.
- **macOS** is not run. What the guides say of it comes from other
  projects' documentation and issues.
- **A sandbox service** was built once and taken out. The code is at the
  git tag `modal-in-core`, as an example of what an engine off the
  machine needed.

## What you build

A fork. There is no extension point for an engine yet, so a new one
means changing Auspex's source. What depends on the engine is kept to
three files, and a change that needs a fourth is a sign you are off the
path:

| file | what is there |
|---|---|
| `Exam/Exam.cs`, `HarborConfig` | the setting and the list of engines it accepts |
| `Run/Harbor.cs` | starting Harbor with the engine, the checks made before a run (`CheckPodman`), building the image that carries the built-in harness |
| `Harbor/Compile.cs` | what a try compiles to: the task, its network policy, its compose file |

What an engine has to provide, read from those files and from
[network.md](../../network.md):

- Harbor must have an environment type for it.
- An image built on the machine must be usable by the tasks, or the
  built-in harness has to reach the task some other way.
- The network policy must hold: during the agent's phase the container
  reaches the model's host and nothing else, and nothing more afterwards.
- A port on your machine reaches the agent only through the relay, which
  needs a unix socket mounted into the task. An engine off the machine
  cannot do that.

## How to check a fork without spending anything

The repository has two checks of exactly this layer, and neither calls a
hosted model. Both are in `CLAUDE.md`, with their environment variables:

- **The gate** runs the built-in harness on a scripted model both with
  and without Harbor and asserts the two agree.
- **Conformance** runs each vendor's agent at its pinned version against
  a scripted stand-in for the model.

If both pass on your engine, Auspex drives Harbor there and reads back
what it wrote. That is the bar podman is held to.

## What is not there

- An extension point. If you build an engine, an issue saying what you
  had to touch is the most useful thing you can send back: it is how the
  seam gets drawn.
- Anyone to maintain it but you. That is the arrangement, said plainly.
