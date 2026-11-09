"""Serve a web build on this machine the way a real host does, so load times and memory mean something.

python -m http.server sends no Content-Encoding, so the page falls back to decompressing in JavaScript:
slower and heavier than players will ever see. This sends the Brotli files as Brotli.

    python tools/web_split/serve_web.py [folder] [port]

Open http://localhost:8080 (localhost, not an IP: browsers only ask for Brotli on secure origins).
Only listens on this machine. Close the window to stop it.
"""
import functools
import http.server
import os
import sys

TYPES = (
    (".wasm.unityweb", "application/wasm"),
    (".framework.js.unityweb", "application/javascript"),
    (".data.unityweb", "application/octet-stream"),
    (".unityweb", "application/octet-stream"),
)


class Handler(http.server.SimpleHTTPRequestHandler):
    def _brotli_type(self):
        path = self.path.split("?", 1)[0]
        for suffix, kind in TYPES:
            if path.endswith(suffix):
                return kind
        return None

    def guess_type(self, path):
        for suffix, kind in TYPES:
            if str(path).endswith(suffix):
                return kind
        return super().guess_type(path)

    def end_headers(self):
        if self._brotli_type():
            self.send_header("Content-Encoding", "br")
        super().end_headers()

    def log_message(self, *args):
        pass


def main():
    folder = sys.argv[1] if len(sys.argv) > 1 else r"D:\GameDev\YBR_Release\Builds\Web"
    port = int(sys.argv[2]) if len(sys.argv) > 2 else 8080
    if not os.path.isfile(os.path.join(folder, "index.html")):
        sys.exit("No index.html in " + folder)
    handler = functools.partial(Handler, directory=folder)
    server = http.server.ThreadingHTTPServer(("127.0.0.1", port), handler)
    print(f"Serving {folder}\nOpen http://localhost:{port}\nClose this window to stop.")
    server.serve_forever()


if __name__ == "__main__":
    main()
