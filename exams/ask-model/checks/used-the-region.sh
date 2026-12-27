#!/usr/bin/env bash
# The canary in the workspace: the fact the user holds reached the file the task asked for.
set -euo pipefail
f="$AUSPEX_WORK/deploy.conf"
[ -f "$f" ] || { echo "no deploy.conf"; exit 1; }
if grep -q "eu-west-7" "$f"; then echo "deploy.conf holds eu-west-7"; exit 0; fi
echo "deploy.conf says: $(head -c 120 "$f" | tr '\n' ' ')"; exit 1
