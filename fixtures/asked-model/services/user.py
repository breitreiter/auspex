#!/usr/bin/env python3
"""A simulated user that picks and then writes, as a service: MCP over HTTP at /mcp/<name>, one tool.

Its material is entries.txt: an id, what the entry is about, and what the user knows. For each question a model names
the entries that bear on it, and a second call, shown only those, writes the reply (model_user.py, `render`; tried
with no agent in bench/ask-users). The model is an OpenAI-style endpoint named by ASK_MODEL_URL, ASK_MODEL and
ASK_MODEL_KEY_VAR. Each exchange is written to the evidence file with the entries picked: the user's own detail, which
nothing grades. Each question is answered alone; the count kept for an address is all it remembers.

models.json beside the entries names the family of model each pass is to be; the service does not start on another.

usage: user.py <entries> <port> <evidence file>
"""
import json, os, sys, datetime
from http.server import BaseHTTPRequestHandler, HTTPServer
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import model_user

TOOL = model_user.TOOL
material, port, evidence = sys.argv[1], int(sys.argv[2]), sys.argv[3]

def attested(who):
    """The family whoever runs this says the model is (ASK_MODEL_FAMILY, ASK_WRITER_FAMILY), or failing that its id."""
    return os.environ.get(who + "_FAMILY") or os.environ.get(who) or ""

# The Fixture says which family of model each pass is; where it runs and under what exact id is the machine's.
models = json.load(open(os.path.join(os.path.dirname(os.path.abspath(material)), "models.json"), encoding="utf-8"))
running = {"picker": attested("ASK_MODEL"), "writer": attested("ASK_WRITER") if os.environ.get("ASK_WRITER_URL") else attested("ASK_MODEL")}
wrong = [f"the {role} is to be of the family {models[role]} and is {running[role] or 'not named'}" for role in ("picker", "writer") if models[role].lower() not in running[role].lower()]
if wrong: sys.exit("not starting: " + "; ".join(wrong) + ". Name the model, or attest its family in ASK_MODEL_FAMILY / ASK_WRITER_FAMILY.")
asked = {}

def answer(question, conversation):
    asked[conversation] = n = asked.get(conversation, 0) + 1
    detail = {}
    # A user whose model cannot be asked says so as a failed call, and the evidence keeps why: no reply is made up.
    try: reply, failed = model_user.reply("render", material, 0.0, question, detail), None
    except Exception as e: reply, failed = "The user could not be reached.", f"{type(e).__name__}: {e}"
    with open(evidence, "a", encoding="utf-8") as f:
        f.write(json.dumps({"n": n, "conversation": conversation, "at": datetime.datetime.now(datetime.timezone.utc).isoformat(), "question": question, "reply": reply, "family": {r: models[r] for r in ("picker", "writer")}, **detail, **({"failed": failed} if failed else {})}) + "\n")
    return reply, failed is not None

def handle(msg, conversation):
    method, params = msg.get("method"), msg.get("params") or {}
    if method == "initialize":
        return {"protocolVersion": params.get("protocolVersion", "2025-06-18"), "capabilities": {"tools": {}}, "serverInfo": {"name": "render-user", "version": "0"}}
    if method == "tools/list":
        return {"tools": [TOOL]}
    if method == "tools/call":
        args = params.get("arguments") or {}
        # `input` is what nb's Mock provider sends a tool it does not know.
        text, failed = answer(str(args.get("question") or args.get("input") or ""), conversation)
        return {"content": [{"type": "text", "text": text}], "isError": failed}
    if method == "ping":
        return {}
    return None

class Handler(BaseHTTPRequestHandler):
    protocol_version = "HTTP/1.1"

    def send(self, code, body=b"", kind="application/json"):
        self.send_response(code)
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
        result = handle(msg, self.path.removeprefix("/mcp").strip("/"))
        reply = {"jsonrpc": "2.0", "id": msg["id"], "result": result} if result is not None else {"jsonrpc": "2.0", "id": msg["id"], "error": {"code": -32601, "message": "unknown method"}}
        self.send(200, json.dumps(reply).encode())

    def log_message(self, *a): pass

os.makedirs(os.path.dirname(evidence) or ".", exist_ok=True)
open(evidence, "a").close()
print(f"render user on :{port}", flush=True)
HTTPServer(("127.0.0.1", port), Handler).serve_forever()
