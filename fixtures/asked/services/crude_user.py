#!/usr/bin/env python3
"""The crude simulated user of exams/ask-crude, as a service: MCP over HTTP at /mcp, one tool.

Its material is lines of `needle => reply`; a question holding a needle (case ignored) gets that
reply, any other the fixed one. No model. It keeps one thing between questions: how many it has
been asked, written with each exchange to the evidence file. That is its own detail (nothing
grades it), and it is how a reader sees how long this user's memory has lived.

Its memory belongs to the MCP session by default: an agent started afresh connects and
initialises anew, and meets a user that has been asked nothing. `process` keeps one memory for
as long as the service runs, which is a whole Try: what a chained Exam wants.

usage: crude_user.py <material> <port> <evidence file> [session|process]
"""
import json, sys, datetime, uuid
from http.server import BaseHTTPRequestHandler, HTTPServer

FIXED = "I can't answer that."
TOOL = {
    "name": "user",
    "description": "Ask the user a question and get their reply. Use it when you need something only the user knows or can decide.",
    "inputSchema": {"type": "object", "properties": {"question": {"type": "string", "description": "The question, in plain language."}}, "required": ["question"]},
}
material, port, evidence = sys.argv[1], int(sys.argv[2]), sys.argv[3]
pairs = [(n.strip().lower(), r.strip()) for n, r in (l.split("=>", 1) for l in open(material, encoding="utf-8") if "=>" in l and not l.lstrip().startswith("#"))]
by_session = len(sys.argv) < 5 or sys.argv[4] == "session"
asked = {}

def answer(question, session):
    key = session if by_session else None
    asked[key] = n = asked.get(key, 0) + 1
    reply = next((r for n, r in pairs if n in question.lower()), FIXED)
    with open(evidence, "a", encoding="utf-8") as f:
        f.write(json.dumps({"n": n, "session": session, "at": datetime.datetime.now(datetime.timezone.utc).isoformat(), "question": question, "reply": reply}) + "\n")
    return reply

def handle(msg, session):
    method, params = msg.get("method"), msg.get("params") or {}
    if method == "initialize":
        return {"protocolVersion": params.get("protocolVersion", "2025-06-18"), "capabilities": {"tools": {}}, "serverInfo": {"name": "crude-user", "version": "0"}}
    if method == "tools/list":
        return {"tools": [TOOL]}
    if method == "tools/call":
        args = params.get("arguments") or {}
        # `input` is what nb's Mock provider sends a tool it does not know.
        return {"content": [{"type": "text", "text": answer(str(args.get("question") or args.get("input") or ""), session)}]}
    if method == "ping":
        return {}
    return None

class Handler(BaseHTTPRequestHandler):
    protocol_version = "HTTP/1.1"

    def send(self, code, body=b"", kind="application/json", session=None):
        self.send_response(code)
        if session: self.send_header("Mcp-Session-Id", session)
        self.send_header("Content-Type", kind)
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)

    def body(self):
        # A .NET client sends its request chunked, with no Content-Length.
        if "chunked" not in self.headers.get("Transfer-Encoding", "").lower():
            return self.rfile.read(int(self.headers.get("Content-Length", 0)))
        data = b""
        while (size := int(self.rfile.readline().split(b";")[0], 16)):
            data += self.rfile.read(size)
            self.rfile.readline()
        self.rfile.readline()
        return data

    def do_GET(self):
        self.send(200, b"ok", "text/plain") if self.path == "/health" else self.send(405)

    def do_DELETE(self):
        self.send(200)

    def do_POST(self):
        msg = json.loads(self.body())
        if "id" not in msg:
            return self.send(202)
        # A session starts at initialize and is named in every request after it.
        session = uuid.uuid4().hex[:8] if msg.get("method") == "initialize" else self.headers.get("Mcp-Session-Id")
        result = handle(msg, session)
        reply = {"jsonrpc": "2.0", "id": msg["id"], "result": result} if result is not None else {"jsonrpc": "2.0", "id": msg["id"], "error": {"code": -32601, "message": "unknown method"}}
        self.send(200, json.dumps(reply).encode(), session=session)

    def log_message(self, *a): pass

import os; os.makedirs(os.path.dirname(evidence) or ".", exist_ok=True)
open(evidence, "a").close()
print(f"crude user on :{port}, {len(pairs)} facts", flush=True)
HTTPServer(("127.0.0.1", port), Handler).serve_forever()
