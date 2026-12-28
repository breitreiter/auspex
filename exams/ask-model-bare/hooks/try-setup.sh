#!/usr/bin/env bash
# A bare Try has no services, so this starts the fixture's simulated user on this machine for the Try, on a port of
# its own, and leaves its address in the workspace for the carrier (.nb/ask.sh). What setup leaves is the Try's starting
# state, so the address is in no Stage's diff and comes back when a Stage starts fresh.
set -euo pipefail
state="${TMPDIR:-/tmp}/ask-user-$AUSPEX_EXAM-$AUSPEX_CONFIGURATION-$AUSPEX_TRY_NUMBER"
port=$(python3 -c 'import socket; s=socket.socket(); s.bind(("127.0.0.1",0)); print(s.getsockname()[1])')
# The user asks the models the Fixture names (image.models): Auspex hands this hook where each is served, as it does
# a service through Harbor, and the names the service reads are set from those, as the compose file does there.
export ASK_MODEL_URL=$AUSPEX_MODEL_PICKER_URL ASK_MODEL=$AUSPEX_MODEL_PICKER_MODEL ASK_MODEL_KEY_VAR=AUSPEX_MODEL_PICKER_KEY
export ASK_WRITER_URL=$AUSPEX_MODEL_WRITER_URL ASK_WRITER=$AUSPEX_MODEL_WRITER_MODEL ASK_WRITER_KEY_VAR=AUSPEX_MODEL_WRITER_KEY
export ASK_FAMILIES="picker $AUSPEX_MODEL_PICKER_FAMILY/$AUSPEX_MODEL_PICKER_CLASS, writer $AUSPEX_MODEL_WRITER_FAMILY/$AUSPEX_MODEL_WRITER_CLASS"
nohup python3 "$AUSPEX_FIXTURE/services/user.py" "$AUSPEX_FIXTURE/services/entries.txt" "$port" "$state.asks.jsonl" > "$state.log" 2>&1 &
echo $! > "$state.pid"
for _ in $(seq 50); do curl -sf "http://127.0.0.1:$port/health" > /dev/null && break; sleep 0.1; done
curl -sf "http://127.0.0.1:$port/health" > /dev/null || { echo "the simulated user did not start: $(cat "$state.log")"; exit 1; }
echo "http://127.0.0.1:$port/mcp" > "$AUSPEX_WORK/.ask-address"
echo "simulated user on port $port"
