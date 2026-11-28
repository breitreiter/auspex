# Remix

Auspex is built to be built on. It is one person's daily tool, kept small
on purpose, and it will not grow to cover every setup. What it does
instead is leave its work where your own code can reach it: plain files
with names, commands that answer in JSON, and scripts it runs under a
short contract.

These pages are written for a coding agent, and for the person reading
over its shoulder. If you want auspex to do something it does not do,
start here.

## Two ways

**Beside.** Your code reads auspex's files and calls its commands.
Auspex itself is unchanged, so taking a new version of it is a version
bump and a read of the changelog. Everything [promised](promises.md) is
about this way.

**Inside.** You fork the repository and change the C#. Nothing is
promised: the internals move every week. What helps is that the
repository is written for an agent to work in. `CLAUDE.md` at its root
has a table of every file and what it holds, each file is one concern,
and the tests cost nothing to run.

Try beside first. A recipe that can only be done inside is a sign that a
seam is missing, and worth an issue.

## What auspex will not do for you

These are the tool's character, and a remix should not work around them
quietly:

- It recommends nothing. `compare` and `coverage` say what was found and
  how sure the tries allow anyone to be. The decision is yours or your
  agent's.
- It writes no prose report. Every number in a report is counted by
  deterministic code. If your remix has a model write a summary, say on
  the page that the summary is the model's.
- It calls no hosted model unless an exam asks for one.

## The platform that is supported

Rootless podman on Arch and on Ubuntu. That is where tries are made
every day, and a break there is a bug.

- **Docker on Linux** is not maintained. It last worked on the date its
  guide gives ([docker.md](../docker.md)).
- **macOS** is not run.
- An engine off the machine is not in auspex. One was built and taken
  out again; the code is kept at the git tag `modal-in-core`.

Exams on the built-in harness with no container run wherever .NET does.
If you need another engine, see
[Run on another engine](recipes/another-engine.md): you would own it.

## The pages

- [Seams](seams.md): every place other code can stand beside auspex, and
  how firm each is.
- [Promises](promises.md): what you can rely on today, and what you
  cannot.
- Recipes, each run against this repository before it was written down:
  - [A table of your own over a report](recipes/a-table-of-your-own.md)
    (beside)
  - [Fail a build when a value is worse](recipes/gate-on-a-comparison.md)
    (beside)
  - [Add a check of your own](recipes/add-a-script-check.md) (beside)
  - [Run on another engine](recipes/another-engine.md) (inside; not run)

The guides these pages lean on: [configuration.md](../configuration.md)
for every field of an exam, a fixture and the machine's config, and
[cli.md](../cli.md) for every verb and flag.

Auspex is free under the MIT license.
