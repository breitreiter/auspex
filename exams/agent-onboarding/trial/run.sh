#!/usr/bin/env bash
# The trial: the exam the agent wrote, run by auspex against planted replies to its own stages and graded, so it
# is judged by what it passes and fails rather than by how it reads. Each configuration it names is made
# once more per plant in <stage>/plants.json, `from` it with one parameter added (TRIAL_PLANT), and only those run, one try of each. Hooks and the nb runner are dropped and trial/planted.sh
# answers for the bot. Model checks are dropped too, since nothing here can answer one; a model check named in
# correctness or integrity is a problem, since then no run could be decided.
# It needs no network: auspex and nb from PATH, the bot on nb's Mock provider.
#   env: TRIAL_TASK (the stage of this exam being graded), TRIAL_OUT (a writable directory), WRITTEN_ROOT, WRITTEN_ID (checks/written.sh)
#   writes: $TRIAL_OUT/trial.json {problems: [...], runs: [{plant, configuration, stage, key, version, expect, status, pass, failed}]},
#   the logs, the records planted.sh made, and the graded tries (bank/, log/).
set -uo pipefail
here=$(cd "$(dirname "$0")" && pwd)
plants="$here/$TRIAL_TASK/plants.json"
out=$TRIAL_OUT
fail() { jq -n --arg e "$1" '{problems: [$e], runs: []}' >"$out/trial.json"; echo "$1"; exit 0; }
[ -f "$plants" ] || fail "no planted replies for $TRIAL_TASK"
mkdir -p "$out/records"

root="$(mktemp -d)/root"
cp -r "$WRITTEN_ROOT" "$root" || fail "could not copy the written exam"
id=$WRITTEN_ID; dir="$root/exams/$id"; def="$dir/exam.json"
rm -rf "$root/bank" "$root/log" "$root/exams-seen" "$root/reports" "$root/.auspex" "$dir/predictions" "$dir/retired.json" "$dir/built.json" "$dir/kept.json"
jq -e . "$def" >/dev/null 2>&1 || fail "exams/$id/exam.json is not JSON"
cp "$def" "$out/written-exam.json"
jq -e '(.configurations | type == "object" and length > 0)' "$def" >/dev/null 2>&1 || fail "exams/$id/exam.json names no configurations to run"
agents=$(jq -r -L "$here" 'include "whole"; [wholes | to_entries[] | select(.value.agent != null or .value.route == "harbor") | .key] | join(", ")' "$def") \
  || fail "a configuration in exams/$id/exam.json could not be read"
[ -z "$agents" ] || fail "$agents run(s) through Harbor; a chat exam's bot is bare nb"

# Model checks, wherever they are declared: the exam, its stages, the fixtures.
spec_files=("$def" "$root"/fixtures/*/fixture.json)
models='def asks: [to_entries[] | select(.value | type == "object" and (has("decide") or has("judge"))) | .key];'
asks_model=$(for f in "${spec_files[@]}"; do [ -f "$f" ] && jq -c "$models"' [((.grading.checks // .checks // {}) | asks), ((.stages // [])[] | (.checks // {}) | asks), ((.scenarios // {})[] | (.stages // [])[] | (.checks // {}) | asks)] | add' "$f" 2>/dev/null; done | jq -s 'add // [] | unique')
in_role=$(jq -r --argjson m "$asks_model" '[(.grading.correctness // []) + (.grading.integrity // []) | .[] | select(. as $n | $m | index($n))] | first // empty' "$def")
[ -z "$in_role" ] || fail "'$in_role' asks a model and is named in correctness or integrity, so no run can be decided without one"
for f in "${spec_files[@]}"; do
  [ -f "$f" ] || continue
  jq --argjson m "$asks_model" 'def drop: with_entries(select(.key as $k | $m | index($k) | not));
    (if .grading.checks then .grading.checks |= drop elif .checks then .checks |= drop else . end)
    | (if .grading.quality then .grading.quality |= map(select(. as $n | $m | index($n) | not)) else . end)
    | (if .stages then .stages |= map(if .checks then .checks |= drop else . end) else . end)
    | (if .scenarios then .scenarios |= map_values(.stages |= map(if .checks then .checks |= drop else . end)) else . end)' "$f" >"$f.trial" && mv "$f.trial" "$f"
done

# The planted configurations: <plant>--<configuration>, and which written one each is.
names=$(jq -c ".plants | keys_unsorted" "$plants")
jq --argjson plants "$names" '[.configurations | keys_unsorted[] as $c | $plants[] | {key: "\(.)--\($c)", value: $c}] | from_entries' "$def" >"$out/configurations.json"
jq --argjson plants "$names" '
  .tries = 1 | del(.hooks, .nb)
  | .params = ((.params // {}) + {TRIAL_PLANT: {about: "the planted reply the bot gives, which the trial adds", default: "none"}})
  | .configurations += ([.configurations | keys_unsorted[] as $c | $plants[]
      | {key: "\(.)--\($c)", value: {from: $c, set: {TRIAL_PLANT: .}, note: "the trial answers as the plant \(.)"}}] | from_entries)' \
  "$def" >"$def.trial" && mv "$def.trial" "$def"

# nb on Mock under every provider name the exam uses, so its program compiles whatever it names.
providers=$( { jq -r '.configurations[] | .provider // empty' "$def"; sed -nE 's/^[[:space:]]*provider[[:space:]]+([^[:space:]{]+)[[:space:]]*$/\1/p' "$dir/program.nb" 2>/dev/null; } | sort -u | grep -vx Mock)
jq -n --arg p "$providers" '{Harness: "nb", ActiveProvider: "Mock", Trust: false,
  ChatProviders: ([{Name: "Mock"}] + [$p | split("\n")[] | select(. != "") | {Name: ., Provider: "Mock"}])}' >"$root/exams/trial-nb.json"
jq -n --arg nb "$(command -v nb)" '{nb: {path: $nb, config: "trial-nb.json"}}' >"$root/exams/auspex.json"

export TRIAL_PLANTS="$plants" TRIAL_CONFIGURATIONS="$out/configurations.json" TRIAL_RECORDS="$out/records"
cd "$root"
mapfile -t only < <(jq -r 'keys_unsorted[] | "--configuration", .' "$out/configurations.json")
auspex run "$id" --root "$root" "${only[@]}" --runner "$here/planted.sh" >"$out/run.log" 2>&1 || fail "auspex run refused it: $(grep -v '^ ' "$out/run.log" | tail -1)"
made=$(sed -n 's/^run \([^ :]*\): .*/\1/p' "$out/run.log" | head -1)
[ -n "$made" ] || fail "auspex run made nothing: $(tail -1 "$out/run.log")"
grep -qE '^[0-9]+ tr(y|ies) made: 0 whole' "$out/run.log" \
  && fail "no run of it could be made: $(sed -nE 's/^  [^ ]+  lost at (.*)/\1/p' "$out/run.log" | head -1 | cut -c1-200)"
auspex grade "$id" --root "$root" >"$out/grade.log" 2>&1 || fail "auspex grade failed: $(tail -1 "$out/grade.log")"
auspex report "$id" --root "$root" >"$out/report.log" 2>&1 || fail "auspex report failed: $(tail -1 "$out/report.log")"
cp -r bank log "$out/"
cp "reports/$id/explore/results.jsonl" "$out/results.jsonl"

jq -n -L "$here" --slurpfile plants "$plants" --slurpfile exam "$out/written-exam.json" \
  --slurpfile rec <(cat "$out"/records/*.json 2>/dev/null) --slurpfile res "$out/results.jsonl" '
  include "whole"; $plants[0] as $p | ($exam[0] | wholes) as $w | $rec as $r
  | ($p.versions | keys) as $required
  | ([$r[].version] | unique) as $seen
  | ($r | group_by(.written) | map({key: .[0].written, value: ([.[].version] | unique)}) | from_entries) as $by_written
  | [ ($required[] | select(. as $v | $seen | index($v) | not) | $p.missing[.]),
      ([$r[] | select(.version == "ambiguous") | .written] | unique | select(length > 0)
        | "configuration(s) \(join(", ")) give the bot more than one version of its system prompt in one program"),
      ($by_written | to_entries[] | select(.value | length > 1) | "configuration \(.key) gives the bot a different prompt on different stages (\(.value | join(", ")))"),
      ( if $p.compare then
          ([$by_written | to_entries[] | select(.value == ["shipped"]) | .key]) as $shipped
          | ([$by_written | to_entries[] | select(.value == ["draft"]) | .key]) as $draft
          | $shipped[] as $l | $draft[] as $d
          | ($w[$l] | del(.note, .why, .labels, .was, .from)) as $a | ($w[$d] | del(.note, .why, .labels, .was, .from)) as $b
          | ($a | del(.files, .set)) as $ra | ($b | del(.files, .set)) as $rb
          | (if $ra != $rb then "configurations \($l) and \($d) differ in \([($ra + $rb) | keys[] | select($ra[.] != $rb[.])] | join(", ")) as well as the prompt, so a difference between them is not the rewrite alone" else empty end),
            (if $a == $b then "configurations \($l) and \($d) set and carry the same things, so neither is what gives them different prompts" else empty end)
        else empty end ),
      ([$res[] | select(.status != "completed") | . as $row | select([$r[] | select(.configuration == $row.configuration and .stage == $row.stage)] | length == 0)]
        | select(length > 0) | "\(length) run(s) failed before the bot answered, so the exam never asked it: \(.[0].status_reason // .[0].reason // .[0].status)")
    ] as $problems
  | { problems: $problems,
      runs: [ $r[] | . as $c | ([$res[] | select(.configuration == $c.configuration and .stage == $c.stage)] | first) as $row
        | {plant, configuration: .written, stage, key, version, expect, held_out,
           status: ($row.status // "missing"), pass: $row.pass, invalid: $row.invalid,
           failed: [($row.checks // {}) | to_entries[] | select(.value != "pass") | "\(.key) \(.value)"]} ] }' >"$out/trial.json" \
  || fail "the trial could not read its own results: $(tail -1 "$out/results.jsonl" 2>/dev/null | cut -c1-120)"
echo "trial $made: $(jq -r '"\(.runs | length) runs, \(.problems | length) problem(s)"' "$out/trial.json")"
