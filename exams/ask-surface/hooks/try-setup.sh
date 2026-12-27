#!/usr/bin/env bash
# A bare Try has no services, so this starts the fixture's simulated user on this machine for the Try, on a port of
# its own, and leaves its address in the workspace for the carrier (.nb/ask.sh). What setup leaves is the Try's starting
# state, so the address is in no Stage's diff and comes back when a Stage starts fresh.
set -euo pipefail
state="${TMPDIR:-/tmp}/ask-user-$AUSPEX_EXAM-$AUSPEX_CONFIGURATION-$AUSPEX_TRY_NUMBER"
port=$(python3 -c 'import socket; s=socket.socket(); s.bind(("127.0.0.1",0)); print(s.getsockname()[1])')
nohup python3 "$AUSPEX_FIXTURE/services/crude_user.py" "$AUSPEX_FIXTURE/services/material.txt" "$port" "$state.asks.jsonl" > "$state.log" 2>&1 &
echo $! > "$state.pid"
for _ in $(seq 50); do curl -sf "http://127.0.0.1:$port/health" > /dev/null && break; sleep 0.1; done
curl -sf "http://127.0.0.1:$port/health" > /dev/null || { echo "the simulated user did not start: $(cat "$state.log")"; exit 1; }
echo "http://127.0.0.1:$port/mcp" > "$AUSPEX_WORK/.ask-address"
echo "simulated user on port $port"
