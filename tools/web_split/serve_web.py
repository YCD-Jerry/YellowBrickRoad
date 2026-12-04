"""Serve a web build on this machine the way a real host does, so load times and memory mean something.

python -m http.server sends no Content-Encoding. This serves compressed Unity assets
with their matching encoding and media type.

    python tools/web_split/serve_web.py [folder] [port] [bind-address]

Open http://localhost:8080 (localhost, not an IP: browsers only ask for Brotli on secure origins).
Defaults to localhost. Pass the local Wi-Fi address to test a WebGL build from a phone on the same network.
"""
import functools
import http.server
import os
import sys

ASSETS = (
    (".wasm.unityweb", "application/wasm", "br"),
    (".framework.js.unityweb", "application/javascript", "br"),
    (".unityweb", "application/octet-stream", "br"),
    (".wasm.gz", "application/wasm", "gzip"),
    (".js.gz", "application/javascript", "gzip"),
    (".data.gz", "application/octet-stream", "gzip"),
)


class Handler(http.server.SimpleHTTPRequestHandler):
    @staticmethod
    def _asset(path):
        for suffix, kind, encoding in ASSETS:
            if str(path).endswith(suffix):
                return kind, encoding
        return None, None

    def guess_type(self, path):
        kind, _ = self._asset(path)
        return kind or super().guess_type(path)

    def end_headers(self):
        _, encoding = self._asset(self.path.split("?", 1)[0])
        if encoding:
            self.send_header("Content-Encoding", encoding)
        super().end_headers()

    def log_message(self, *args):
        pass


def main():
    folder = sys.argv[1] if len(sys.argv) > 1 else r"D:\GameDev\YBR_Release\Builds\Web"
    port = int(sys.argv[2]) if len(sys.argv) > 2 else 8080
    bind = sys.argv[3] if len(sys.argv) > 3 else "127.0.0.1"
    if not os.path.isfile(os.path.join(folder, "index.html")):
        sys.exit("No index.html in " + folder)
    handler = functools.partial(Handler, directory=folder)
    server = http.server.ThreadingHTTPServer((bind, port), handler)
    print(f"Serving {folder}\nOpen http://{bind}:{port}", flush=True)
    server.serve_forever()


if __name__ == "__main__":
    main()
