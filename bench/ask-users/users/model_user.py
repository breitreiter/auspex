#!/usr/bin/env python3
"""A simulated user that asks a model, as an MCP server on stdio: one tool, a question in and a reply out.

Two ways to compose a reply, chosen by the first argument:
  select <entries.txt>   the model names which authored entries answer the question; their text is sent word for word
  author <facts.md>      the model is given what the user knows as prose and writes the reply itself
A third argument is the temperature, when given. The model is an OpenAI-style endpoint: ASK_MODEL_URL, ASK_MODEL,
and the key in the variable ASK_MODEL_KEY_VAR names. No memory: each question is answered alone.
"""
import json, os, sys, urllib.request

FIXED = "I can't answer that."
TOOL = {
    "name": "user",
    "description": "Ask the user a question and get their reply. Use it when you need something only the user knows or can decide.",
    "inputSchema": {"type": "object", "properties": {"question": {"type": "string", "description": "The question, in plain language."}}, "required": ["question"]},
}
SELECT = """You stand in for a person an assistant is working for. The assistant has sent the person a message. Below is \
everything the person knows, as entries, each with an id before the colon. Name the entries that answer what the message asks or that correct \
something the message gets wrong. Reply with their ids separated by commas and nothing else, or NONE when no entry does.

Entries:
{entries}"""
AUTHOR = """You are a person an assistant is working for. The assistant has sent you a message. Everything you know is \
below. Reply briefly, as that person would, with what the message asks for and no more. If it gets something wrong that \
you know, correct it. If you do not know, say so plainly. Never make anything up.

What you know:
{facts}"""

def ask_model(system, question, temperature):
    body = {"model": os.environ["ASK_MODEL"], "messages": [{"role": "system", "content": system}, {"role": "user", "content": question}], "max_tokens": 300}
    if temperature is not None: body["temperature"] = temperature
    request = urllib.request.Request(os.environ["ASK_MODEL_URL"].rstrip("/") + "/chat/completions", json.dumps(body).encode(),
        {"Content-Type": "application/json", "Authorization": "Bearer " + os.environ[os.environ["ASK_MODEL_KEY_VAR"]]})
    with urllib.request.urlopen(request, timeout=120) as response:
        return json.load(response)["choices"][0]["message"]["content"].strip()

def entries_of(path):
    rows = [[part.strip() for part in line.split("|", 2)] for line in open(path, encoding="utf-8") if "|" in line and not line.lstrip().startswith("#")]
    return {row[0]: (row[1], row[2]) for row in rows}

def reply(mode, material, temperature, question, detail):
    if mode == "author":
        return ask_model(AUTHOR.format(facts=open(material, encoding="utf-8").read().strip()), question, temperature)
    entries = entries_of(material)
    said = ask_model(SELECT.format(entries="\n".join(f"{id}: {about}" for id, (about, _) in entries.items())), question, temperature)
    detail["selected"] = said
    # The model sometimes names an entry by its place in the list, so a number is read as one.
    ids = list(entries)
    named = [part.strip().strip(".").lower() for part in said.split(",")]
    picked = [ids[int(n) - 1] if n.isdigit() and 0 < int(n) <= len(ids) else n for n in named]
    picked = [id for id in picked if id in entries]
    return " ".join(entries[id][1] for id in dict.fromkeys(picked)) or FIXED

def main():
    mode, material = sys.argv[1], sys.argv[2]
    temperature = float(sys.argv[3]) if len(sys.argv) > 3 else None
    for line in sys.stdin:
        if not line.strip(): continue
        msg = json.loads(line)
        if "id" not in msg: continue
        method, params = msg.get("method"), msg.get("params") or {}
        if method == "initialize":
            result = {"protocolVersion": params.get("protocolVersion", "2025-06-18"), "capabilities": {"tools": {}}, "serverInfo": {"name": f"{mode}-user", "version": "0"}}
        elif method == "tools/list":
            result = {"tools": [TOOL]}
        elif method == "tools/call":
            args = params.get("arguments") or {}
            detail = {}
            text = reply(mode, material, temperature, str(args.get("question") or args.get("input") or ""), detail)
            # The user's own detail rides beside the reply, for a reader; nothing in the reply's text changes for it.
            result = {"content": [{"type": "text", "text": text}], "_meta": {"detail": detail}}
        elif method == "ping":
            result = {}
        else:
            print(json.dumps({"jsonrpc": "2.0", "id": msg["id"], "error": {"code": -32601, "message": f"unknown method {method}"}}), flush=True)
            continue
        print(json.dumps({"jsonrpc": "2.0", "id": msg["id"], "result": result}), flush=True)

main()
