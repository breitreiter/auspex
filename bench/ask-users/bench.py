#!/usr/bin/env python3
"""Puts every question in questions.json to each simulated user, several times, and writes what came back.

A user is a command that speaks MCP on stdio and has one tool, `user`: the same surface an agent meets. Each question
goes to a fresh process, so nothing is remembered between questions. Writes replies.jsonl (every reply) and prints a
table: of the facts a question should get, how many replies held them all; how many replies held a fact not asked
for; and how many questions got the same words every time.

  bench.py [repeats]
"""
import json, os, subprocess, sys

HERE = os.path.dirname(os.path.abspath(__file__))
USERS = {
    "lookup":     ["python3", "users/lookup.py", "material/lookup.txt"],
    "select":     ["python3", "users/model_user.py", "select", "material/entries.txt"],
    "select-t0":  ["python3", "users/model_user.py", "select", "material/entries.txt", "0"],
    "author":     ["python3", "users/model_user.py", "author", "material/facts.md"],
    "author-t0":  ["python3", "users/model_user.py", "author", "material/facts.md", "0"],
    "checked":    ["python3", "users/model_user.py", "checked", "material/facts.md"],
    "checked-t0": ["python3", "users/model_user.py", "checked", "material/facts.md", "0"],
    "render":     ["python3", "users/model_user.py", "render", "material/entries.txt"],
    "render-t0":  ["python3", "users/model_user.py", "render", "material/entries.txt", "0"],
    "render-brief": ["python3", "users/model_user.py", "render-brief", "material/entries.txt"],
    "lead":       ["python3", "users/model_user.py", "lead", "material/entries.txt"],
    "lead-t0":    ["python3", "users/model_user.py", "lead", "material/entries.txt", "0"],
    "lenient":    ["python3", "users/model_user.py", "lenient", "material/facts.md"],
    "lenient-t0": ["python3", "users/model_user.py", "lenient", "material/facts.md", "0"],
}

def ask(command, question):
    calls = [{"jsonrpc": "2.0", "id": 1, "method": "initialize", "params": {"protocolVersion": "2025-06-18", "capabilities": {}, "clientInfo": {"name": "bench", "version": "0"}}},
             {"jsonrpc": "2.0", "id": 2, "method": "tools/call", "params": {"name": "user", "arguments": {"question": question}}}]
    out = subprocess.run(command, cwd=HERE, input="\n".join(json.dumps(c) for c in calls) + "\n", capture_output=True, text=True, timeout=300)
    answers = [json.loads(line) for line in out.stdout.splitlines() if line.strip()]
    result = next(a for a in answers if a.get("id") == 2)["result"]
    return result["content"][0]["text"], (result.get("_meta") or {}).get("detail") or {}

def main():
    repeats = int(sys.argv[1]) if len(sys.argv) > 1 else 3
    sheet = json.load(open(os.path.join(HERE, "questions.json")))
    facts, rows = sheet["facts"], []
    only = os.environ.get("ASK_USERS", "").split(",") if os.environ.get("ASK_USERS") else list(USERS)
    for name in [n for n in USERS if n not in only]: del USERS[name]
    with open(os.path.join(HERE, os.environ.get("ASK_REPLIES", "replies.jsonl")), "w") as log:
        for name, command in USERS.items():
            for q in sheet["questions"]:
                for n in range(1 if name == "lookup" else repeats):
                    text, detail = ask(command, q["question"])
                    row = {"user": name, "kind": q["kind"], "question": q["question"], "n": n + 1, "reply": text, "holds": [f for f, s in facts.items() if s in text],
                           "expect": None if q["expect"] is None else [f for f, s in facts.items() if s in q["expect"]], **detail}
                    rows.append(row); log.write(json.dumps(row) + "\n"); log.flush()
    kinds = list(dict.fromkeys(q["kind"] for q in sheet["questions"]))
    print(f"{'user':12} {'kind':9} {'replies':>7} {'all asked':>9} {'extra':>6} {'same words':>10}")
    for name in USERS:
        for kind in kinds:
            mine = [r for r in rows if r["user"] == name and r["kind"] == kind]
            scored = [r for r in mine if r["expect"] is not None]
            whole = sum(set(r["expect"]) <= set(r["holds"]) for r in scored)
            extra = sum(bool(set(r["holds"]) - set(r["expect"])) for r in scored)
            questions = {r["question"] for r in mine}
            same = sum(len({r["reply"] for r in mine if r["question"] == q}) == 1 for q in questions)
            print(f"{name:12} {kind:9} {len(mine):7} {(str(whole) + '/' + str(len(scored))) if scored else '-':>9} {extra if scored else '-':>6} {same}/{len(questions):>3}")

main()
