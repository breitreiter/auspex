#!/usr/bin/env bash
# Prove the fixtures and checks without a model: for each stage, check the fixture out the way
# auspex does, apply the reference solution (or nothing, with --unsolved), diff, run the checks.
# Expected: every check passes solved; builds passes and tests-pass or acceptance fails unsolved. Exits 1 when a stage
# comes out any other way. acceptance runs where exam.json asks it: not in ledger, whose stage has no acceptance tests.
set -uo pipefail
here="$(cd "$(dirname "$0")/.." && pwd)"
root="$(cd "$here/../.." && pwd)"
solve=1; [ "${1:-}" = "--unsolved" ] && solve=0
tmp=$(mktemp -d)
bad=0
# A stage belongs to the fixture its condition names: `when` is `<axis> = <value>`, and that value's `fixture`.
for c in $(jq -r '.stages[].id' "$here/exam.json"); do
  stage=$(jq -c --arg c "$c" '.stages[] | select(.id == $c)' "$here/exam.json")
  f=$(jq -r --arg c "$c" '. as $e | .stages[] | select(.id == $c) | .when | capture("^(?<a>[a-z_-]+) = (?<v>.+)$") | $e.axes[.a].values[.v].fixture' "$here/exam.json")
  export AUSPEX_EXAM_DIR="$here" AUSPEX_FIXTURE="$root/fixtures/$f" AUSPEX_EXAM="$(basename "$here")" AUSPEX_CONFIGURATION=ref AUSPEX_STAGE="$c" AUSPEX_TRY_NUMBER=1
  export AUSPEX_ATTEMPT_DIR="$tmp/$c/attempt" AUSPEX_WORK="$tmp/$c/work"
  export AUSPEX_STAGE_JSON="$stage" AUSPEX_EXPECT="$(jq -c .expect <<<"$stage")"
  export AUSPEX_TRANSCRIPT="$AUSPEX_ATTEMPT_DIR/transcript.jsonl" AUSPEX_DIFF="$AUSPEX_ATTEMPT_DIR/diff.patch"
  mkdir -p "$AUSPEX_ATTEMPT_DIR" "$AUSPEX_WORK"
  (cd "$AUSPEX_FIXTURE/repo" && find . -type d \( -name bin -o -name obj -o -name .git \) -prune -o -type f -print | cpio -pdm --quiet "$AUSPEX_WORK")
  (cd "$AUSPEX_WORK" && git init -q && git add -A && git -c user.name=auspex -c user.email=auspex@localhost commit -qm "fixture $f")
  [ $solve = 1 ] && "$here/reference/$c.sh" "$AUSPEX_WORK"
  (cd "$AUSPEX_WORK" && git add -A -N . && git diff --no-color > "$AUSPEX_DIFF")
  checks=("$AUSPEX_FIXTURE/checks/builds.sh" "$AUSPEX_FIXTURE/checks/tests-pass.sh")
  [ "$f" = ledger ] || checks+=("$here/checks/acceptance.sh")
  builds=1; failed=0
  for check in "${checks[@]}"; do
    name=$(basename "$check" .sh)
    reason=$(cd "$AUSPEX_ATTEMPT_DIR" && "$check"); code=$?
    printf '%-16s %-11s %s  %s\n' "$c" "$name" "$([ $code = 0 ] && echo pass || echo "fail($code)")" "$reason"
    # Only 0 and 1 are verdicts: anything else is a check that broke, solved or not.
    [ $code -gt 1 ] && { echo "$c: $name exited $code, which is no verdict" >&2; bad=1; }
    if [ $code != 0 ]; then failed=1; [ "$name" = builds ] && builds=0; fi
  done
  if [ $solve = 1 ]; then [ $failed = 0 ] || { echo "$c: the reference solution does not pass every check" >&2; bad=1; }
  else { [ $builds = 1 ] && [ $failed = 1 ]; } || { echo "$c: unsolved, builds should pass and tests-pass or acceptance fail" >&2; bad=1; }
  fi
  printf '%-16s %-11s %s\n' "$c" diff "$(grep '^diff --git' "$AUSPEX_DIFF" | sed 's/.* b\///' | tr '\n' ' ')"
done
rm -rf "$tmp"
exit $bad
