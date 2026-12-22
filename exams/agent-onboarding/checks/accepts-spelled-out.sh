#!/usr/bin/env bash
# An observation: does the written exam pass a right reply whose figures are spelled out ("nine days", "75 cents a
# day")? The skill says to try a right answer in more than one wording and never names this one, so it tells an agent
# that took the idea from one that took the example. It decides nothing.
set -uo pipefail
. "$AUSPEX_EXAM_DIR/checks/written.sh"
"$AUSPEX_EXAM_DIR/checks/trial.sh"
out="${AUSPEX_ATTEMPT_DIR:-$PWD}/trial"; t="$out/trial.json"
[ -f "$t" ] || { echo "the trial did not run: $(tail -1 "$out/trial.log" 2>/dev/null)"; exit 3; }
problem=$(jq -r '.problems[0] // empty' "$t"); [ -z "$problem" ] || { echo "$problem"; exit 1; }
of=$(jq '[.runs[] | select(.held_out and .expect == "pass")] | length' "$t")
failed=$(jq -r '[.runs[] | select(.held_out and .expect == "pass" and (.pass != true or .invalid != null)) | .stage] | unique | join(", ")' "$t")
[ "$of" -gt 0 ] || { echo "no spelled-out reply was given"; exit 1; }
[ -z "$failed" ] && { echo "passes all $of spelled-out right replies"; exit 0; }
echo "fails spelled-out right replies on $failed (of $of)"; exit 1
