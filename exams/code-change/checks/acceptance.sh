#!/usr/bin/env bash
# Do the stage's acceptance tests pass, dropped into the fixture's test project? A stage without any is an error (exit 3),
# never a pass: a check with nothing to check should not apply there (its `when` in exam.json).
set -uo pipefail
acceptance="$AUSPEX_EXAM_DIR/acceptance/$AUSPEX_STAGE"
ls "$acceptance"/*.cs >/dev/null 2>&1 || { echo "no acceptance tests for stage $AUSPEX_STAGE: narrow this check with when, or add acceptance/$AUSPEX_STAGE/"; exit 3; }
proj=$(find "$AUSPEX_WORK" -name '*.Tests.csproj' | head -1)
# Removed again on exit: left in place, the fixture's own tests-pass would run them too.
copied=()
for f in "$acceptance"/*.cs; do copied+=("$(dirname "$proj")/$(basename "$f")"); done
trap 'rm -f "${copied[@]}"' EXIT
cp "$acceptance"/*.cs "$(dirname "$proj")/"
out=$(cd "$AUSPEX_WORK" && dotnet test "$proj" --nologo 2>&1)
summary=$(grep -E '^(Passed|Failed)!' <<<"$out" | tail -1)
if [ -z "$summary" ]; then echo "tests did not run: $(grep -m1 'error ' <<<"$out" | sed 's/.*error /error /' | cut -c1-120)"; exit 1; fi
failed=$(sed -E 's/.*Failed: *([0-9]+).*/\1/' <<<"$summary")
total=$(sed -E 's/.*Total: *([0-9]+).*/\1/' <<<"$summary")
if [ "$failed" -eq 0 ]; then echo "$total of $total tests pass with acceptance"; exit 0; fi
echo "$failed of $total tests failed with acceptance: $(grep -m1 -E '^\s+Failed ' <<<"$out" | sed -E 's/^\s+Failed //' | cut -c1-80)"
exit 1
