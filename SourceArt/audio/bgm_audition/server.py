"""The BGM audition page's little server: serves this folder (with Range, so the player can seek),
keeps the user's choices in picks.json, and takes tracks he drops onto the page.

    python SourceArt/audio/bgm_audition/server.py        # http://localhost:8790/

GET  /api/state            -> picks.json (or {})
POST /api/state            -> replaces picks.json (the page sends the whole state, debounced)
POST /api/upload?name=x.mp3 -> saves the body to audio/custom/ and returns {"file": "audio/custom/..."}
"""
import json
import mimetypes
import os
import re
import sys
import urllib.parse
from http.server import SimpleHTTPRequestHandler, ThreadingHTTPServer

HERE = os.path.dirname(os.path.abspath(__file__))
PICKS = os.path.join(HERE, "picks.json")
PORT = int(os.environ.get("BGM_PORT", "8790"))
mimetypes.add_type("audio/ogg", ".ogg")
mimetypes.add_type("audio/mpeg", ".mp3")


class Handler(SimpleHTTPRequestHandler):
    def __init__(self, *a, **k):
        super().__init__(*a, directory=HERE, **k)

    def log_message(self, fmt, *args):
        pass

    def _json(self, obj, code=200):
        body = json.dumps(obj, ensure_ascii=False).encode("utf-8")
        self.send_response(code)
        self.send_header("Content-Type", "application/json; charset=utf-8")
        self.send_header("Content-Length", str(len(body)))
        self.send_header("Cache-Control", "no-store")
        self.end_headers()
        self.wfile.write(body)

    def do_GET(self):
        path = urllib.parse.urlparse(self.path).path
        if path == "/api/state":
            data = {}
            if os.path.exists(PICKS):
                with open(PICKS, encoding="utf-8") as f:
                    data = json.load(f)
            return self._json(data)
        if path in ("/", ""):
            self.path = "/index.html"
        rng = self.headers.get("Range")
        file = self.translate_path(urllib.parse.urlparse(self.path).path)
        if rng and os.path.isfile(file):
            m = re.match(r"bytes=(\d*)-(\d*)", rng)
            size = os.path.getsize(file)
            start = int(m.group(1)) if m and m.group(1) else 0
            end = int(m.group(2)) if m and m.group(2) else size - 1
            end = min(end, size - 1)
            if start > end:
                self.send_error(416)
                return
            self.send_response(206)
            self.send_header("Content-Type", mimetypes.guess_type(file)[0] or "application/octet-stream")
            self.send_header("Accept-Ranges", "bytes")
            self.send_header("Content-Range", f"bytes {start}-{end}/{size}")
            self.send_header("Content-Length", str(end - start + 1))
            self.end_headers()
            with open(file, "rb") as f:
                f.seek(start)
                left = end - start + 1
                while left > 0:
                    chunk = f.read(min(65536, left))
                    if not chunk:
                        break
                    try:
                        self.wfile.write(chunk)
                    except (ConnectionResetError, BrokenPipeError):
                        return
                    left -= len(chunk)
            return
        return super().do_GET()

    def end_headers(self):
        if not self.path.startswith("/audio/"):
            self.send_header("Cache-Control", "no-store")
        else:
            self.send_header("Accept-Ranges", "bytes")
        super().end_headers()

    def do_POST(self):
        parsed = urllib.parse.urlparse(self.path)
        n = int(self.headers.get("Content-Length", "0"))
        body = self.rfile.read(n)
        if parsed.path == "/api/state":
            try:
                data = json.loads(body.decode("utf-8"))
            except ValueError:
                return self._json({"error": "bad json"}, 400)
            tmp = PICKS + ".tmp"
            with open(tmp, "w", encoding="utf-8") as f:
                json.dump(data, f, ensure_ascii=False, indent=1)
            os.replace(tmp, PICKS)
            return self._json({"ok": True})
        if parsed.path == "/api/upload":
            name = urllib.parse.parse_qs(parsed.query).get("name", ["track.mp3"])[0]
            name = re.sub(r"[^\w.\- ()一-鿿]", "_", os.path.basename(name))
            if not name.lower().endswith((".mp3", ".ogg", ".wav", ".flac", ".m4a")):
                return self._json({"error": "audio files only"}, 400)
            folder = os.path.join(HERE, "audio", "custom")
            os.makedirs(folder, exist_ok=True)
            with open(os.path.join(folder, name), "wb") as f:
                f.write(body)
            return self._json({"file": "audio/custom/" + urllib.parse.quote(name)})
        self.send_error(404)


if __name__ == "__main__":
    print(f"BGM audition page: http://localhost:{PORT}/")
    ThreadingHTTPServer(("127.0.0.1", PORT), Handler).serve_forever()
