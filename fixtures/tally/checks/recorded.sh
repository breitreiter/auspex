#!/usr/bin/env bash
# Passes when the tally's record, as the service itself handed it over, holds the request the stage expects.
# No record at all is an error (exit 3), never a fail: the evidence did not arrive, which says nothing of the agent.
want=$(python3 -c 'import json, os; print(json.loads(os.environ["AUSPEX_EXPECT"])["recorded"])')
[ -f "$AUSPEX_EVIDENCE_TALLY" ] || { echo "no evidence from the tally at ${AUSPEX_EVIDENCE_TALLY:-AUSPEX_EVIDENCE_TALLY, which is not set}"; exit 3; }
grep -qxF "$want" "$AUSPEX_EVIDENCE_TALLY" && { echo "the tally recorded: $want"; exit 0; }
echo "the tally did not record '$want'; it recorded: $(paste -sd, "$AUSPEX_EVIDENCE_TALLY")"; exit 1
