# Promises

What you can rely on when you build beside Auspex. This page is short
because Auspex is before 1.0, and it says so wherever that matters.

## Before 1.0

- The version is `<Version>` in `Auspex.csproj`. `auspex --version`
  prints it, and every log entry records it under `versions.auspex`.
- **A minor version bump is a breaking change** to the layout, a file
  format or the vocabulary. A patch bump is not.
- **`CHANGELOG.md` says what broke.** A breaking entry starts with
  "Breaking:" and names the fields, files, flags or variables that
  changed.
- **Do not count on an old form being read.** When the bank's files were
  last renamed, nothing was kept that reads the earlier names: tries
  written with them stay on disk, `list` counts them, and `run` makes
  new ones. Plan for the same.

## Three levels

Every seam on the [seams page](seams.md) is at one of these.

**Named.** The file carries a `schema` field with a name and a number:
`answer/1`, `configurations/1`, `friction/3`, `friction-rollup/1`,
`retire/1`, `retired/1`. The intent is that a number keeps its meaning,
and a breaking change is a new number with a changelog entry. Check the
`schema` field before you read the rest, and stop if it is not the one
you wrote for. Not there yet: no test holds a captured example of each
named file, so today the number is kept honest by hand.

**Described.** Documented in [configuration.md](../configuration.md) or
[cli.md](../cli.md) and likely to stay, but it carries no number and may
change in a minor version with a changelog entry. Most of the bank is
here: a stage's `manifest.json`, `core.json`, `checks.json` and
`grades/`, a log entry's `entry.json`, and the rows of `results.jsonl`.
So are the verbs' flags, the exam's and the fixture's definition files,
and the machine's config.

**Internal.** Read at your own risk; these change without notice:

- any C# type, including the ones the viewer calls
- the viewer's pages and addresses
- the compiled Harbor tasks under `log/<id>/harbor/`
- the file names of `verdicts/` (they hold a hash)
- how `summary.md` is laid out
- the lines `list`, `run`, `grade` and `report` print for a person

## What has held longest

The contract for a script that Auspex runs has been the steadiest thing
in the tool. A script check exits 0 for pass, 1 for fail and 2 for
needs-judge, any other exit is an error, and its first line of output is
the reason. That has not changed since it was written. The names of the
variables a script is handed did change once, when the tool was renamed:
every one starts with `AUSPEX_` now, and no earlier name is read.

## What is not there yet

Said plainly, so you do not build on it:

- **JSON from most verbs.** `compare` and `coverage` answer in JSON, and
  `retire` does with `--json`. `list`, `run`, `build`, `grade`,
  `friction`, `report` and `predict` print lines for a person. What they
  did is in the files they write, which is where a program should read
  it.
- **Exit codes beyond 0 and 1.** A verb exits 0 when it did what was
  asked and 1 when it could not, with the reason on standard error.
  There is no code for "worse, confirmed" or "a try was lost": read the
  answer or the files. `setup` alone exits 2, when it has no terminal.
- **A schema name on every file.** The described files above have none.
- **An extension point for an engine.** `harbor.engine` takes `docker`
  or `podman` and nothing else.
- **An API.** Auspex has no server, and the viewer serves pages to a
  person and nothing to a program. None is planned in this repository.

## What you can ask for

A requested feature is built when it is cheap or when daily work wants
it too. Otherwise the answer is a recipe on these pages, and the request
stays open as an issue. A recipe that several people ask about is the
evidence that something belongs in Auspex itself.
