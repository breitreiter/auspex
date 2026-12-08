#!/usr/bin/env bash
# Configuration setup: make sure the model box is serving the model this configuration's assistant needs. Blocks until healthy.
# LLM_MODEL_HOST is the ssh host that runs the models behind the gateway, with a `swap-model` on
# its PATH; unset, the gateway is trusted to serve the profile itself.
set -euo pipefail
# The model is the configuration's own, read from exam.json along what it was made `from`. Another exam's hook may
# name the profile as the first argument instead.
model=$(jq -r --arg c "${AUSPEX_CONFIGURATION:-}" 'def of($n): .configurations[$n] as $x | if $x == null then empty else ($x.model // (if $x.from then of($x.from) else empty end)) end; of($c)' "$AUSPEX_EXAM_DIR/exam.json" 2>/dev/null || true)
case "${1:-$model}" in
  qcoder|qwen3-coder-next) profile=qcoder ;;
  *) echo "no model profile for ${1:-${model:-configuration ${AUSPEX_CONFIGURATION:-}}}; nothing to do"; exit 0 ;;
esac
host="${LLM_MODEL_HOST:-}"
[ -n "$host" ] || { echo "LLM_MODEL_HOST not set; trusting the gateway to serve $profile"; exit 0; }
current=$(ssh "$host" 'swap-model status' 2>/dev/null | awk '{print $2}' | head -1 || true)
if [ "$current" = "$profile" ]; then echo "$host already serving $profile"; exit 0; fi
echo "$host is serving '${current:-nothing}'; switching to $profile"
ssh "$host" 'swap-model stop all' && ssh "$host" "swap-model $profile"
