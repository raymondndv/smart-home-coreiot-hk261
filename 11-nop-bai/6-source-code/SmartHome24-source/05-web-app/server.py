import http.server
import socketserver
import urllib.parse
import json
import os
import requests

PORT = 8080
COREIOT_BASE = "https://app.coreiot.io"
WEB_DIR = os.path.dirname(os.path.abspath(__file__))


class SmartHomeHandler(http.server.SimpleHTTPRequestHandler):
    def __init__(self, *args, **kwargs):
        super().__init__(*args, directory=WEB_DIR, **kwargs)

    def _proxy_coreiot(self, method):
        target_url = COREIOT_BASE + self.path
        content_len = int(self.headers.get("Content-Length", 0))
        body = self.rfile.read(content_len) if content_len > 0 else None

        headers = {"Accept": "application/json"}
        if self.headers.get("Content-Type"):
            headers["Content-Type"] = self.headers["Content-Type"]
        if self.headers.get("X-Authorization"):
            headers["X-Authorization"] = self.headers["X-Authorization"]

        try:
            resp = requests.request(
                method=method,
                url=target_url,
                headers=headers,
                data=body,
                timeout=15,
            )
            self.send_response(resp.status_code)
            self.send_header("Content-Type", resp.headers.get("Content-Type", "application/json"))
            self.send_header("Access-Control-Allow-Origin", "*")
            self.end_headers()
            self.wfile.write(resp.content)
        except Exception as e:
            self.send_response(502)
            self.send_header("Content-Type", "application/json")
            self.end_headers()
            self.wfile.write(json.dumps({"error": str(e)}).encode("utf-8"))

    def do_OPTIONS(self):
        self.send_response(204)
        self.send_header("Access-Control-Allow-Origin", "*")
        self.send_header("Access-Control-Allow-Methods", "GET, POST, PUT, DELETE, OPTIONS")
        self.send_header("Access-Control-Allow-Headers", "Content-Type, X-Authorization")
        self.end_headers()

    def do_GET(self):
        if self.path.startswith("/api/"):
            return self._proxy_coreiot("GET")
        return super().do_GET()

    def do_POST(self):
        if self.path.startswith("/api/"):
            return self._proxy_coreiot("POST")
        self.send_error(404)

    def do_DELETE(self):
        if self.path.startswith("/api/"):
            return self._proxy_coreiot("DELETE")
        self.send_error(404)

    def log_message(self, format, *args):
        if self.path.startswith("/api/"):
            print(f"[PROXY] {self.command} {self.path}")


class ReusableTCPServer(socketserver.ThreadingMixIn, socketserver.TCPServer):
    allow_reuse_address = True


if __name__ == "__main__":
    print(f"SmartHome CoreIoT Web App running at http://127.0.0.1:{PORT}")
    print(f"Proxying /api/* -> {COREIOT_BASE}/api/* (CORS-free)")
    with ReusableTCPServer(("127.0.0.1", PORT), SmartHomeHandler) as httpd:
        try:
            httpd.serve_forever()
        except KeyboardInterrupt:
            print("\nServer stopped.")
