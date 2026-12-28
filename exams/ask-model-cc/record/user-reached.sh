#!/usr/bin/env bash
# Was the simulated user there every time it was asked? Its service writes each exchange to its evidence, and marks
# one where its own model could not be asked ("failed"). Such a Stage says nothing about the agent.
set -euo pipefail
[ -f "${AUSPEX_EVIDENCE_USER:-}" ] || { echo "no evidence from the user's service"; exit 3; }
failed=$(grep -c '"failed":' "$AUSPEX_EVIDENCE_USER" || true)
asked=$(grep -c . "$AUSPEX_EVIDENCE_USER" || true)
[ "$failed" = 0 ] || { echo "the user could not be reached for $failed of $asked questions: $(grep -m1 -o '"failed": "[^"]*"' "$AUSPEX_EVIDENCE_USER")"; exit 1; }
echo "the user answered all $asked questions"
