#!/usr/bin/env python3
"""A crude simulated user, as an MCP server on stdio: one tool, a question in and a reply out.

Its material is a text file of lines `needle => reply`. A question that contains a needle (case
ignored) gets that reply, the first match winning; any other question gets the fixed reply. No
model, no memory. It exists to test the surface around a simulated user, not to be one.
"""
import json, sys

FIXED = "I can't answer that."
TOOL = {
    "name": "user",
    "description": "Ask the user a question and get their reply. Use it when you need something only the user knows or can decide.",
    "inputSchema": {"type": "object", "properties": {"question": {"type": "string", "description": "The question, in plain language."}}, "required": ["question"]},
}

def load(path):
    pairs = []
    for line in open(path, encoding="utf-8"):
        if "=>" in line and not line.lstrip().startswith("#"):
            needle, reply = line.split("=>", 1)
            pairs.append((needle.strip().lower(), reply.strip()))
    return pairs

def reply(pairs, question):
    q = question.lower()
    return next((r for n, r in pairs if n in q), FIXED)

def main():
    pairs = load(sys.argv[1])
    for line in sys.stdin:
        if not line.strip(): continue
        msg = json.loads(line)
        if "id" not in msg: continue   # a notification
        method, params = msg.get("method"), msg.get("params") or {}
        if method == "initialize":
            result = {"protocolVersion": params.get("protocolVersion", "2025-06-18"), "capabilities": {"tools": {}}, "serverInfo": {"name": "crude-user", "version": "0"}}
        elif method == "tools/list":
            result = {"tools": [TOOL]}
        elif method == "tools/call":
            args = params.get("arguments") or {}
            # `input` is what nb's Mock provider sends a tool it does not know.
            question = args.get("question") or args.get("input") or ""
            result = {"content": [{"type": "text", "text": reply(pairs, str(question))}]}
        elif method == "ping":
            result = {}
        else:
            print(json.dumps({"jsonrpc": "2.0", "id": msg["id"], "error": {"code": -32601, "message": f"unknown method {method}"}}), flush=True)
            continue
        print(json.dumps({"jsonrpc": "2.0", "id": msg["id"], "result": result}), flush=True)

main()
