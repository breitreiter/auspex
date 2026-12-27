#!/usr/bin/env bash
# As exams/ask-crude/runner.sh, with that exam's crude user and this exam's material.
# The manifest is written outside the checkout, so the agent's workspace never holds the path to the material.
set -euo pipefail
manifest="$AUSPEX_ATTEMPT_DIR/user-mcp.json"
cat > "$manifest" <<JSON
{"servers":{"ask":{"type":"stdio","command":"python3","args":["$AUSPEX_EXAM_DIR/../ask-crude/user/crude_user.py","$AUSPEX_EXAM_DIR/user/material.txt"]}}}
JSON
exec "$AUSPEX_NB" --output jsonl --config "$AUSPEX_NB_CONFIG" --mcp "$manifest" -
