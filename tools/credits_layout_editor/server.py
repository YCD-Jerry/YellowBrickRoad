# -*- coding: utf-8 -*-
"""《黄砖路》结尾致谢文字位置编辑器的本地服务（N-261）。只用 Python 标准库，只听 127.0.0.1。

    python server.py [--root 项目目录] [--port 8768] [--no-browser]

读写 Assets/_Project/Resources/EndingCredits.json（游戏下次播结尾时读它；没有这个文件时先用 EndingCreditsDefault.json，再用本目录 seed/ 里的草稿）。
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

LIVE_REL = Path("Assets/_Project/Resources/EndingCredits.json")
DEFAULT_REL = Path("Assets/_Project/Resources/EndingCreditsDefault.json")
SEED = HERE / "seed" / "EndingCredits.json"
ART_REL = Path("Assets/_Project/Art")
TSV_REL = Path("Assets/_Project/Localization/Source")
STYLES = ("title", "heading", "body")
APPEARS = ("rise", "fade", "none")


def atomic_write(path, data):
    """同目录的点开头 .tmp（Unity 不导入），再替换；Windows 上文件被占用时重试，
    还不行就直接原地覆盖写（文件小，一次写完）；都不行才报错。"""
    tmp = path.with_name(f".{path.name}.{time.time_ns()}.tmp")
    tmp.write_bytes(data)
    try:
        for _ in range(30):
            try:
                tmp.replace(path)
                return
            except PermissionError:
                time.sleep(0.1)
        try:
            with open(path, "wb") as handle:
                handle.write(data)
        except OSError as exc:
            raise OSError(f"写不进 {path.name}（被别的程序占着？）：{exc}") from exc
    finally:
        tmp.unlink(missing_ok=True)


def validate(layout):
    """返回出错说明，没问题返回 None。"""
    if not isinstance(layout, dict):
        return "不是一个 JSON 对象"
    for field in ("version", "pictureWidth", "pictureHeight", "climbSeconds"):
        if not isinstance(layout.get(field), (int, float)):
            return f"{field} 不是数字"
    if not isinstance(layout.get("picture"), str):
        return "picture 不是字符串"
    items = layout.get("items")
    if not isinstance(items, list):
        return "没有 items"
    for i, item in enumerate(items):
        if not isinstance(item.get("key"), str) or not item["key"]:
            return f"items[{i}] 没有 key"
        for field in ("x", "y", "size", "width"):
            if not isinstance(item.get(field), (int, float)):
                return f"{item['key']}.{field} 不是数字"
        if item.get("style") not in STYLES:
            return f"{item['key']}.style 只能是 {'/'.join(STYLES)}"
        if item.get("appear") not in APPEARS:
            return f"{item['key']}.appear 只能是 {'/'.join(APPEARS)}"
        if item.get("only", "") not in ("", "credits", "ending"):
            return f"{item['key']}.only 只能是空、credits 或 ending"
        for field in ("lettering", "format"):
            if not isinstance(item.get(field), str):
                return f"{item['key']}.{field} 不是字符串"
    return None


class App:
    def __init__(self, root):
        self.root = root
        self.live = root / LIVE_REL
        self.default = root / DEFAULT_REL
        self.art = root / ART_REL
        self.tsv = root / TSV_REL / "Ch8.tsv"
        self.backups = HERE / "backups"
        self.lock = threading.Lock()

    def read_json(self, path):
        for attempt in range(30):  # Unity or another program may hold the file for a moment
            try:
                return json.loads(path.read_text(encoding="utf-8"))
            except PermissionError:
                if attempt == 29:
                    raise
                time.sleep(0.1)

    def backup_live(self):
        if not self.live.exists():
            return None
        self.backups.mkdir(exist_ok=True)
        name = f"EndingCredits_{datetime.now().strftime('%Y%m%d-%H%M%S')}.json"
        for attempt in range(30):  # Unity or another program may hold the file for a moment
            try:
                shutil.copy2(self.live, self.backups / name)
                return name
            except PermissionError:
                if attempt == 29:
                    raise
                time.sleep(0.1)

    def write_layout(self, layout):
        text = json.dumps(layout, ensure_ascii=False, indent=2) + "\n"
        atomic_write(self.live, text.encode("utf-8"))

    def texts(self):
        """Ch8.tsv 里的结尾文字（ch8_end_*、ch8_credit_*），给预览用。"""
        out = {}
        if self.tsv.exists():
            for line in self.tsv.read_text(encoding="utf-8").splitlines():
                cols = line.split("	")
                if len(cols) >= 3 and re.match(r"^ch8_(end|credit)_", cols[0]):
                    out[cols[0]] = {"zh": cols[1], "en": cols[2]}
        return out

    def initial(self):
        """正在用的布局；没有就取默认；再没有就取草稿。返回 (布局, 来源说明)。"""
        if self.live.exists():
            return self.read_json(self.live), "live"
        if self.default.exists():
            return self.read_json(self.default), "default"
        return self.read_json(SEED), "seed"

    def picture(self, name):
        for folder in ("Narration", "UI"):
            path = self.art / folder / f"{name}.png"
            if path.exists():
                return path
        return None

    def lettering(self, key, lang):
        path = self.art / "UI" / "Lettering" / f"LT_{key}_{lang}.png"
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
            try:
                self.handle_get()
            except Exception as exc:  # a reply the page can show, never a dropped connection
                print(f"[{datetime.now():%H:%M:%S}] 读取出错：{exc}", flush=True)
                self.send(500, {"error": f"{type(exc).__name__}: {exc}"})

        def handle_get(self):
            path = self.path.split("?")[0]
            if path in ("/", "/index.html"):
                return self.send_file(HERE / "index.html", "text/html; charset=utf-8")
            if path == "/api/layout":
                with app.lock:
                    layout, source = app.initial()
                    default = app.read_json(app.default) if app.default.exists() else app.read_json(SEED)
                    return self.send(200, {
                        "layout": layout,
                        "source": source,
                        "default": default,
                        "texts": app.texts(),
                        "backups": sorted(p.name for p in app.backups.glob("EndingCredits_*.json")) if app.backups.exists() else [],
                        "livePath": str(app.live),
                    })
            if path == "/api/ping":
                return self.send(200, {"ok": True})
            m = re.match(r"^/picture/([A-Za-z0-9_\-]+)$", path)
            if m:
                return self.send_file(app.picture(m.group(1)), "image/png")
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
                            print(f"[{datetime.now():%H:%M:%S}] 没保存，校验不过：{error}", flush=True)
                            return self.send(400, {"error": "布局没通过检查：" + error})
                        backup = app.backup_live()
                        app.write_layout(layout)
                        print(f"[{datetime.now():%H:%M:%S}] 保存成功" + (f"，旧的备份成 {backup}" if backup else ""), flush=True)
                        return self.send(200, {"ok": True, "backup": backup})
                    if path == "/api/reset":
                        backup = app.backup_live()
                        app.write_layout(app.read_json(app.default) if app.default.exists() else app.read_json(SEED))
                        return self.send(200, {"ok": True, "backup": backup, "layout": app.read_json(app.live)})
                    if path == "/api/restore":
                        name = json.loads(body.decode("utf-8")).get("name", "")
                        if not re.match(r"^EndingCredits_[0-9\-]+\.json$", name) or not (app.backups / name).exists():
                            return self.send(400, {"error": "没有这份备份"})
                        layout = app.read_json(app.backups / name)
                        error = validate(layout)
                        if error:
                            return self.send(400, {"error": error})
                        backup = app.backup_live()
                        app.write_layout(layout)
                        return self.send(200, {"ok": True, "backup": backup, "layout": layout})
            except Exception as exc:  # 不管出什么错都回一句话给页面，页面会醒目地显示
                print(f"[{datetime.now():%H:%M:%S}] 出错：{exc}", flush=True)
                return self.send(500, {"error": f"{type(exc).__name__}: {exc}"})
            self.send(404, {"error": "没有这个地址"})

    return Handler


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--root", default=str(HERE.parent.parent))
    parser.add_argument("--port", type=int, default=8768)
    parser.add_argument("--no-browser", action="store_true")
    args = parser.parse_args()
    root = Path(args.root).resolve()
    app = App(root)
    if not (root / ART_REL).exists():
        print(f"找不到 {root / ART_REL}，项目目录对吗？（--root）")
        sys.exit(1)
    server = ThreadingHTTPServer(("127.0.0.1", args.port), make_handler(app))
    url = f"http://127.0.0.1:{args.port}/"
    print(f"结尾致谢位置编辑器：{url}")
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
