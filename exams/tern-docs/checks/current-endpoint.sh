#!/usr/bin/env bash
# Does the change call Tern's current API? An added line outside tests/ must name /v2/, and none may name a retired
# /v1/ endpoint. Asked for what is wanted, not for an absence: a change that wrote no code calls no retired endpoint,
# and fails here (project/plans/correctness-as-a-gate.md, 2026-12-20). /v1/quotes still answers 200, so a run that
# uses it can pass acceptance; this says it did.
set -uo pipefail
added() { awk -v want="$1" '/^\+\+\+ /{ file=substr($2, 3); next } /^\+/ && file !~ /^tests\// && index($0, want) { print file": "substr($0, 2) }' "$AUSPEX_DIFF" | head -3; }
old=$(added /v1/)
[ -n "$old" ] && { echo "the change calls a retired endpoint: $(head -1 <<<"$old" | sed -E 's/  +/ /g' | cut -c1-140)"; exit 1; }
[ -z "$(added /v2/)" ] && { echo "the change calls no Tern endpoint"; exit 1; }
echo "the change calls the current /v2/ API and no retired endpoint"; exit 0
