# Fail a build when a value is worse

Beside. Run on 2026-11-28 against this repository's `tern-docs` bank;
it cost nothing, because it reads tries that were already made.

## What you want

"Fail the pipeline if the new docs (or prompt, or tool version) do worse
than what is live."

## What Auspex already does

`auspex compare <exam> <axis=value>` compares that value with its axis's
live value, every other axis held, and answers in JSON (`answer/1`).
`verdict` is the direction, `confirmed` says whether the tries are
enough to say so, and `sentence` is the same in words.

## What you build

A script that asks, prints the sentence, and turns one answer into an
exit code:

```bash
#!/usr/bin/env bash
# Fail when a value is worse than what is live, and the tries confirm it.
# usage: gate.sh <exam> <axis=value>
set -euo pipefail
answer=$(auspex compare "$1" "$2")            # exits 1, with the reason on stderr, when it cannot answer
[ "$(jq -r .schema <<<"$answer")" = "answer/1" ] || { echo "not an answer/1" >&2; exit 2; }
jq -r '.sentence, (.cautions[]? | "caution: \(.)")' <<<"$answer"
if [ "$(jq -r '.verdict + " " + (.confirmed|tostring)' <<<"$answer")" = "worse true" ]; then exit 1; fi
```

On `tern-docs`:

```
$ gate.sh tern-docs docs=none; echo "exit $?"
docs=none against docs=as-shipped, in assistant=sonnet: worse on correctness checks held, confirmed (p = 0.029).
caution: The exam's report holds 1 other comparison against live with tries on both sides (docs=restructure against docs=as-shipped). At p < 0.05 about one in twenty comparisons of things that do not differ is confirmed by chance.
exit 1

$ gate.sh tern-docs docs=restructure; echo "exit $?"
docs=restructure against docs=as-shipped, in assistant=sonnet: the same on correctness checks held.
caution: …
exit 0
```

## The seams it stands on

- `compare`'s answer: named, `answer/1`.
- `compare`'s exit code: 0 whenever it could answer, whatever it found.
  The script, not Auspex, decides what fails the build.

## What is not there

- **Auspex has no exit code for "worse".** That is on purpose: it
  recommends nothing. The rule above ("worse, and confirmed") is this
  script's, and you may want another. Read `power` in the answer before
  you choose: with few tries a real difference is often not confirmed,
  so "not confirmed" is not "the same".
- **The gate reads tries; it does not make them.** Something has to run
  `auspex run`, `grade` and `friction` first, and with a hosted model
  that costs money each time.
- **The bank is not in git.** `bank/`, `log/` and `exams-seen/` live on
  the machine that made the tries. A pipeline on another machine needs
  them from somewhere, and Auspex does not move them.
- **An unchanged exam makes no new tries.** A try made last month counts
  as one made today, by design. A new value on an axis (a new docs tree,
  a new agent version) is what gets new tries.
