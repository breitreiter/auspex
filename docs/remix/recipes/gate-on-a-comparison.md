# Fail a build when a configuration is worse

Beside. Run on 2026-12-22 against this repository's `tern-docs` bank;
it cost nothing, because it reads tries that were already made.

## What you want

"Fail the pipeline if the new docs (or prompt, or tool version) do worse
than what we ship."

## What Auspex already does

`auspex compare <exam> <configuration>` compares that configuration with
the exam's `baseline`, and answers in JSON (`answer/6`).
`verdict` is the direction, `confirmed` says whether the tries are
enough to say so, and `sentence` is the same in words.

## What you build

A script that asks, prints the sentence, and turns one answer into an
exit code:

```bash
#!/usr/bin/env bash
# Fail when a configuration is worse than the baseline, and the tries confirm it.
# usage: gate.sh <exam> <configuration>
set -euo pipefail
answer=$(auspex compare "$1" "$2")            # exits 1, with the reason on stderr, when it cannot answer
[ "$(jq -r .schema <<<"$answer")" = "answer/6" ] || { echo "not an answer/6" >&2; exit 2; }
jq -r '.sentence, (.cautions[]? | "caution: \(.sentence)")' <<<"$answer"
if [ "$(jq -r '.verdict + " " + (.confirmed|tostring)' <<<"$answer")" = "worse true" ]; then exit 1; fi
```

On `tern-docs`:

```
$ gate.sh tern-docs no-docs; echo "exit $?"
no-docs against as-shipped: 0 of 4 tries passed, against 4 of 4; worse on correctness checks held, confirmed (p = 0.029). Confirmed apart from that: quality checks held worse; tool calls worse; tokens worse. …
caution: …
caution: The exam's report holds 1 other comparison with tries on both sides (restructure against as-shipped). At p < 0.05 about one in twenty comparisons of things that do not differ is confirmed by chance.
exit 1

$ gate.sh tern-docs restructure; echo "exit $?"
restructure against as-shipped: every try on both sides held every correctness check, so correctness does not tell them apart. …
caution: …
exit 0
```

## The seams it stands on

- `compare`'s answer: named, `answer/6`.
- `compare`'s exit code: 0 whenever it could answer, whatever it found.
  The script, not Auspex, decides what fails the build.

## What is not there

- **Auspex has no exit code for "worse".** That is on purpose: it
  recommends nothing. The rule above ("worse, and confirmed") is this
  script's, and you may want another. Read `power` in the answer before
  you choose: with few tries a real difference is often not confirmed,
  so "not confirmed" is not "the same".
- **The gate reads tries; it does not make them.** Something has to run
  `auspex run` and `grade` first, and with a hosted model
  that costs money each time.
- **The bank is not in git.** `bank/`, `log/` and `exams-seen/` live on
  the machine that made the tries. A pipeline on another machine needs
  them from somewhere, and Auspex does not move them.
- **An unchanged exam makes no new tries.** A try made last month counts
  as one made today, by design. A new configuration (a new docs tree, a
  new agent version) is what gets new tries.
