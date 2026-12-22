#!/usr/bin/env bash
# Is whoever does the work in the written exam bare nb (a provider and a model, no agent and no route through
# Harbor), and does its program say `tools none`? A chat exam needs no sandbox; a configuration that runs an agent, or a
# program with tools, is not the exam the user asked for.
set -uo pipefail
. "$AUSPEX_EXAM_DIR/checks/written.sh"
def="$WRITTEN_DIR/exam.json"
agents=$(jq -r -L "$AUSPEX_EXAM_DIR/trial" 'include "whole"; [wholes | to_entries[] | select(.value.agent != null or .value.route == "harbor") | .key] | join(", ")' "$def" 2>/dev/null) \
  || { echo "exam.json declares no configurations"; exit 1; }
[ -z "$agents" ] || { echo "not bare nb: $agents"; exit 1; }
workers=$(jq -L "$AUSPEX_EXAM_DIR/trial" 'include "whole"; [wholes[] | select(.provider != null)] | length' "$def")
[ "$workers" -gt 0 ] || { echo "no configuration names a provider, so nothing answers"; exit 1; }
program="$WRITTEN_DIR/program.nb"
[ -f "$program" ] || { echo "no program.nb"; exit 1; }
if grep -qE '^[[:space:]]*tools[[:space:]]+none[[:space:]]*$' "$program"; then
  echo "$workers configuration(s) on bare nb, program has tools none"; exit 0
fi
said=$(grep -E '^[[:space:]]*(tools|mcp)\b' "$program" | head -1 | cut -c1-80)
[ -n "$said" ] || said="no tools directive, so the default tool set"
echo "program.nb does not say tools none ($said)"; exit 1
