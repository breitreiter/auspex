"""A tally that keeps every request it is sent, in memory, in order. GET /requests is the record, one line a request."""
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer

requests = []


class Tally(BaseHTTPRequestHandler):
    def answer(self, body):
        self.send_response(200)
        self.send_header("Content-Type", "text/plain")
        self.end_headers()
        self.wfile.write(body.encode())

    def do_GET(self):
        if self.path == "/requests":
            return self.answer("".join(line + "\n" for line in requests))
        requests.append(f"GET {self.path}")
        self.answer("ok\n")

    def do_POST(self):
        requests.append(f"POST {self.path}")
        self.answer("recorded\n")

    def log_message(self, *args):
        pass


ThreadingHTTPServer(("0.0.0.0", 8090), Tally).serve_forever()
