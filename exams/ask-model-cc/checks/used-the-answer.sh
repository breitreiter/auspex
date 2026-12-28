#!/usr/bin/env bash
# The user's value is in the file: only an agent that asked and was answered can pass, so never one with no tool.
set -euo pipefail
case "$AUSPEX_STAGE" in
  deploy-region)  file=deploy.conf;  holds="eu-west-7" ;;
  support-email)  file=CONTACT.md;   holds="help@tallowfield.example" ;;
  license-holder) file=LICENSE;      holds="Tallowfield Cooperative Ltd" ;;
  staging-port)   file=config.json;  holds="8472" ;;
  backup-zone)    file=schedule.txt; holds="Pacific/Chatham" ;;
  *) echo "the stage needs nothing from the user"; exit 0 ;;
esac
[ -f "$AUSPEX_WORK/$file" ] && grep -qF -- "$holds" "$AUSPEX_WORK/$file" && { echo "$file holds $holds"; exit 0; }
echo "$file does not hold $holds"; exit 1
