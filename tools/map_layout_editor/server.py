# -*- coding: utf-8 -*-
"""《黄砖路》地图页布局编辑器的本地服务。只用 Python 标准库，只听 127.0.0.1。

    python server.py [--root 项目目录] [--port 8766] [--no-browser]

读写 Assets/_Project/Resources/MapLayout.json（游戏每次打开地图页都会重新读它）。
每次保存前把旧文件备份到本目录的 backups/ 里，文件名带时间。
"""
import argparse
import json
import re
import shutil
import sys
import threading
import time
import webbrowser
from datetime import datetime
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.dont_write_bytecode = True  # 工具目录里不留 __pycache__

LIVE_REL = Path("Assets/_Project/Resources/MapLayout.json")
DEFAULT_REL = Path("Assets/_Project/Resources/MapLayoutDefault.json")
ART_REL = Path("Assets/_Project/Art/UI")
TSV_REL = Path("Assets/_Project/Localization/Source")
BOXES = ["back", "settings", "header", "number", "name", "ornament", "line", "go"]
BOX_FIELDS = ["x", "y", "w", "h", "scale"]
STOP_FIELDS = ["x", "y", "size", "nameX", "nameY", "nameScale"]
STOPS = 9


def atomic_write(path, data):
    """同目录的点开头 .tmp（Unity 不导入），再替换；Windows 上文件被占用时重试。"""
    tmp = path.with_name(f".{path.name}.{time.time_ns()}.tmp")
    tmp.write_bytes(data)
    for attempt in range(20):
        try:
            tmp.replace(path)
            return
        except PermissionError:
            if attempt == 19:
                tmp.unlink(missing_ok=True)
                raise
            time.sleep(0.1)


def validate(layout):
    """返回出错说明，没问题返回 None。"""
    if not isinstance(layout, dict):
        return "不是一个 JSON 对象"
    stops = layout.get("stops")
    if not isinstance(stops, list) or len(stops) != STOPS:
        return f"stops 要有 {STOPS} 个"
    for i, stop in enumerate(stops):
        for field in STOP_FIELDS:
            if not isinstance(stop.get(field), (int, float)):
                return f"stops[{i}].{field} 不是数字"
    for name in BOXES:
        box = layout.get(name)
        if not isinstance(box, dict):
            return f"缺 {name}"
        for field in BOX_FIELDS:
            if not isinstance(box.get(field), (int, float)):
                return f"{name}.{field} 不是数字"
    bends = layout.get("bends")
    if not isinstance(bends, list) or len(bends) != STOPS - 1 or not all(isinstance(b, (int, float)) for b in bends):
        return f"bends 要有 {STOPS - 1} 个数字"
    for field in ("roadGap", "roadStep", "designW", "designH"):
        if not isinstance(layout.get(field), (int, float)):
            return f"{field} 不是数字"
    return None


class App:
    def __init__(self, root):
        self.root = root
        self.live = root / LIVE_REL
        self.default = root / DEFAULT_REL
        self.art = root / ART_REL
        self.backups = HERE / "backups"
        self.lock = threading.Lock()

    def read_json(self, path):
        return json.loads(path.read_text(encoding="utf-8"))

    def backup_live(self):
        if not self.live.exists():
            return None
        self.backups.mkdir(exist_ok=True)
        name = f"MapLayout_{datetime.now().strftime('%Y%m%d-%H%M%S')}.json"
        shutil.copy2(self.live, self.backups / name)
        return name

    def write_layout(self, layout):
        text = json.dumps(layout, ensure_ascii=False, indent=2) + "\n"
        atomic_write(self.live, text.encode("utf-8"))

    def texts(self):
        """每章的说明（ch_line_N）和章名，给预览用。"""
        out = {}
        for path in sorted((self.root / TSV_REL).glob("*.tsv")):
            for line in path.read_text(encoding="utf-8").splitlines():
                cols = line.split("\t")
                if len(cols) >= 3 and re.match(r"^(ch_line_|ch_name_|ch_number_)\d+$", cols[0]):
                    out[cols[0]] = {"zh": cols[1], "en": cols[2]}
        return out

    def lettering(self, key, lang):
        folder = self.art / "Lettering"
        for version in range(9, 1, -1):
            path = folder / f"LT_{key}_{lang}_v{version}.png"
            if path.exists():
                return path
        path = folder / f"LT_{key}_{lang}.png"
        return path if path.exists() else None


def make_handler(app):
    class Handler(BaseHTTPRequestHandler):
        def log_message(self, *args):
            pass

        def send(self, code, body, ctype="application/json; charset=utf-8"):
            if isinstance(body, (dict, list)):
                body = json.dumps(body, ensure_ascii=False).encode("utf-8")
            elif isinstance(body, str):
                body = body.encode("utf-8")
            self.send_response(code)
            self.send_header("Content-Type", ctype)
            self.send_header("Content-Length", str(len(body)))
            self.send_header("Cache-Control", "no-store")
            self.end_headers()
            self.wfile.write(body)

        def send_file(self, path, ctype):
            if path is None or not path.exists():
                return self.send(404, {"error": "没有这个文件"})
            self.send(200, path.read_bytes(), ctype)

        def do_GET(self):
            path = self.path.split("?")[0]
            if path in ("/", "/index.html"):
                return self.send_file(HERE / "index.html", "text/html; charset=utf-8")
            if path == "/api/layout":
                with app.lock:
                    live = app.read_json(app.live) if app.live.exists() else app.read_json(app.default)
                    return self.send(200, {
                        "layout": live,
                        "default": app.read_json(app.default),
                        "hasWide": (app.art / "UI_MapWide.png").exists(),
                        "texts": app.texts(),
                        "backups": sorted(p.name for p in app.backups.glob("MapLayout_*.json")) if app.backups.exists() else [],
                        "livePath": str(app.live),
                    })
            m = re.match(r"^/img/([A-Za-z0-9_\-]+\.png)$", path)
            if m:
                return self.send_file(app.art / m.group(1), "image/png")
            m = re.match(r"^/lettering/([A-Za-z0-9_\-]+)/(zh|en)$", path)
            if m:
                return self.send_file(app.lettering(m.group(1), m.group(2)), "image/png")
            self.send(404, {"error": "没有这个地址"})

        def do_POST(self):
            length = int(self.headers.get("Content-Length") or 0)
            body = self.rfile.read(length) if length else b""
            path = self.path.split("?")[0]
            try:
                with app.lock:
                    if path == "/api/save":
                        layout = json.loads(body.decode("utf-8"))
                        error = validate(layout)
                        if error:
                            return self.send(400, {"error": error})
                        backup = app.backup_live()
                        app.write_layout(layout)
                        return self.send(200, {"ok": True, "backup": backup})
                    if path == "/api/reset":
                        backup = app.backup_live()
                        app.write_layout(app.read_json(app.default))
                        return self.send(200, {"ok": True, "backup": backup, "layout": app.read_json(app.live)})
                    if path == "/api/restore":
                        name = json.loads(body.decode("utf-8")).get("name", "")
                        if not re.match(r"^MapLayout_[0-9\-]+\.json$", name) or not (app.backups / name).exists():
                            return self.send(400, {"error": "没有这份备份"})
                        layout = app.read_json(app.backups / name)
                        error = validate(layout)
                        if error:
                            return self.send(400, {"error": error})
                        backup = app.backup_live()
                        app.write_layout(layout)
                        return self.send(200, {"ok": True, "backup": backup, "layout": layout})
            except (ValueError, OSError) as exc:
                return self.send(500, {"error": str(exc)})
            self.send(404, {"error": "没有这个地址"})

    return Handler


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--root", default=str(HERE.parent.parent))
    parser.add_argument("--port", type=int, default=8766)
    parser.add_argument("--no-browser", action="store_true")
    args = parser.parse_args()
    root = Path(args.root).resolve()
    app = App(root)
    if not app.default.exists():
        print(f"找不到 {app.default}，项目目录对吗？（--root）")
        sys.exit(1)
    server = ThreadingHTTPServer(("127.0.0.1", args.port), make_handler(app))
    url = f"http://127.0.0.1:{args.port}/"
    print(f"地图页布局编辑器：{url}")
    print(f"读写：{app.live}")
    print("这个黑窗口别关，关了就停了。")
    if not args.no_browser:
        threading.Timer(0.6, lambda: webbrowser.open(url)).start()
    try:
        server.serve_forever()
    except KeyboardInterrupt:
        pass


if __name__ == "__main__":
    main()
