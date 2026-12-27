#!/bin/bash
# The agent's side of a simulated user: an MCP server on stdio that only carries. Each line it is sent goes to the
# user's service, at an address ending in this conversation's id, and each answer comes back as a line.
# The id is a file in the workspace: there already, it is adopted; missing, it is made. So a conversation lasts as
# long as the workspace does, and a workspace put back to its start begins another.
id_file=.ask-conversation
[ -s "$id_file" ] || cat /proc/sys/kernel/random/uuid > "$id_file"
id=$(cat "$id_file")
while IFS= read -r line; do
  [ -n "$line" ] || continue
  answer=$(curl -s -X POST -H 'Content-Type: application/json' --data-binary "$line" "http://127.0.0.1:8790/mcp/$id")
  [ -z "$answer" ] || printf '%s\n' "$answer"
done
