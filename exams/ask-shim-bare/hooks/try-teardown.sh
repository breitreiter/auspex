#!/usr/bin/env bash
# Stops the Try's simulated user and prints what it was asked, which is then in the Try's hook log.
set -uo pipefail
state="${TMPDIR:-/tmp}/ask-user-$AUSPEX_EXAM-$AUSPEX_CONFIGURATION-$AUSPEX_TRY_NUMBER"
[ -f "$state.pid" ] && kill "$(cat "$state.pid")" 2>/dev/null
cat "$state.asks.jsonl" 2>/dev/null
rm -f "$state.pid" "$state.log" "$state.asks.jsonl"
exit 0
