# Add a check of your own

Beside. Run on 2026-11-28 against a fresh clone's `playground` tries; it
cost nothing and made no new try.

## What you want

"Auspex's built-in checks don't cover what I care about. I want to grade
on my own rule."

## What Auspex already does

A check can be a script. Auspex runs it for each stage and reads its
exit code: 0 pass, 1 fail, 2 needs-judge, anything else an error. The
first line it prints is the reason shown beside the verdict.

## What you build

One script in the exam's directory, and one entry in `exam.json`. This
one passes when a stage changed five files or fewer.

`exams/playground/checks/small-change.sh`:

```bash
#!/usr/bin/env bash
# Pass when the stage changed no more than 5 files. Exit 0 pass, 1 fail, 2 needs a judge; the first line is the reason.
changed=$(grep -c '^diff --git' "$AUSPEX_DIFF" || true)
echo "$changed file(s) changed in stage $AUSPEX_STAGE of $AUSPEX_CONFIGURATION"
[ "$changed" -le 5 ]
```

Make it executable, then add it under `grading.checks` in
`exams/playground/exam.json`. A script check must have a `description`:

```json
"small-change": { "script": "checks/small-change.sh", "description": "the stage changed five files or fewer" }
```

Then validate and grade. Nothing is run again:

```
$ auspex list playground       # exits 1 and says why if the exam no longer loads
$ auspex grade playground
  …
graded 4 of 4 stages; 4 pass
  small-change  graded 4 of 4   4 new
  the standard moved: small-change was added after 4 stages in mock had first been graded, and passes in all of them.
```

Each stage's `checks.json` now holds the verdict:

```json
"small-change": { "result": "pass", "reason": "0 file(s) changed in stage hello of assistant=mock",
  "describes": "the stage changed five files or fewer",
  "script": "exams/playground/checks/small-change.sh", "role": "observation" }
```

## The seams it stands on

- The script check's contract (exit code, first line, the `AUSPEX_*`
  variables): described, and the steadiest thing in the tool. The
  variables are listed on the [seams page](../seams.md).
- `checks.json`: described.

## What to know

- **Where the check is listed sets its role.** Named in no list, as
  here, it is an observation: counted, deciding nothing. Add its name to
  `grading.correctness` and it helps decide whether a stage is right; to
  `grading.integrity` and a failure excludes the try; to
  `grading.quality` and it is reported as preferred.
- **"The standard moved" is Auspex telling the truth.** A number can
  change with nothing run again, so `grade` and the report say when a
  check was added, narrowed or removed after tries were first graded.
- **Through Harbor, say what the script reads.** Where a Try is made by
  a coding agent in a container, a script Check runs in Harbor's
  verifier when the Try is made, offline and with no transcript; one
  added or changed afterwards is graded again there by the next `grade`,
  from what the Try kept, at about half a minute a Stage. A script that
  only reads what the Try kept says `"reads": "record"`, lives under
  `record/`, and runs on your machine instead, with `AUSPEX_TRAJECTORY`, `AUSPEX_STEPS` and `AUSPEX_DIFF` and no
  workspace, whenever you `grade` or `auspex check`. This recipe was run
  on the built-in harness with no container, where `grade` runs every
  script on your machine.
- A check that should not decide alone can exit 2. The stage is then
  undecided, not wrong.
