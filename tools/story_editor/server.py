# -*- coding: utf-8 -*-
"""《黄砖路》剧情文字编辑器的本地服务。只用 Python 标准库，只听 127.0.0.1。

    python server.py [--root 项目目录] [--port 8765] [--no-browser]

保存时的约定：每次都重新读磁盘上的文件，只换用户动过的那一格，其余字节原样写回
（注释、行尾、结尾换行都不碰），因为别的会话今天也在改这些 tsv。
"""
import argparse
import json
import os
import re
import sys
import threading
import time
import urllib.error
import urllib.request
import webbrowser
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
sys.dont_write_bytecode = True  # 工具目录里不留 __pycache__
import rules  # noqa: E402

TSV_DIR = Path("Assets/_Project/Localization/Source")
DIRECTOR_DIR = Path("Assets/_Project/Scripts/Narrative")
NOTES_FILE = Path("docs/story_notes.tsv")
NOTES_HEADER = "key\tdelete\tnote\ttime"
COLUMNS = {"zh": 1, "en": 2}


# ---------- tsv 读写（字节级） ----------

def split_lines(data):
    """按 \\n 切，每行保留自己的行尾，拼回去和原文件一字节不差。"""
    return re.findall(rb"[^\n]*\n|[^\n]+$", data)


def line_ending(line):
    return b"\r\n" if line.endswith(b"\r\n") else b"\n" if line.endswith(b"\n") else b""


def read_rows(path):
    """[(key, zh, en, section)]，section 是它上面最近的注释行。"""
    rows, section = [], ""
    for raw in split_lines(path.read_bytes()):
        text = raw.decode("utf-8").rstrip("\r\n")
        if text.startswith("#"):
            section = text.lstrip("# ").strip()
            continue
        if not text.strip():
            continue
        cols = text.split("\t")
        if cols[0].strip() == "key":
            continue
        rows.append((cols[0].strip(), cols[1] if len(cols) > 1 else "", cols[2] if len(cols) > 2 else "", section))
    return rows


def atomic_write(path, data):
    """同目录的 .tmp（Unity 不导入 .tmp 和点开头的文件），再替换；Windows 上文件被占用时重试。"""
    tmp = path.with_name(f".{path.name}.{os.getpid()}.tmp")
    tmp.write_bytes(data)
    for attempt in range(20):
        try:
            os.replace(tmp, path)
            return
        except PermissionError:
            if attempt == 19:
                tmp.unlink(missing_ok=True)
                raise
            time.sleep(0.1)


def clean_value(value):
    """tsv 一格放不下制表符和换行（导入器按 \\t 切行），都换成空格。"""
    return re.sub(r"[\t\r\n]+", " ", value)


def replace_cell(data, key, column, value, expect=None):
    """返回 (新字节, 磁盘上的旧值)。key 不存在抛 KeyError；expect 对不上抛 Conflict。"""
    lines = split_lines(data)
    target = key.encode("utf-8")
    for index, raw in enumerate(lines):
        ending = line_ending(raw)
        body = raw[:len(raw) - len(ending)] if ending else raw
        if body.startswith(b"#"):
            continue
        cols = body.split(b"\t")
        if cols[0].strip() != target:
            continue
        while len(cols) <= column:
            cols.append(b"")
        old = cols[column].decode("utf-8")
        if expect is not None and old != expect:
            raise Conflict(old)
        cols[column] = value.encode("utf-8")
        lines[index] = b"\t".join(cols) + ending
        return b"".join(lines), old
    raise KeyError(key)


class Conflict(Exception):
    def __init__(self, current):
        super().__init__(current)
        self.current = current


# ---------- 备注（docs/story_notes.tsv） ----------

def escape_note(text):
    return text.replace("\\", "\\\\").replace("\n", "\\n").replace("\r", "").replace("\t", " ")


def unescape_note(text):
    return re.sub(r"\\(.)", lambda m: "\n" if m.group(1) == "n" else m.group(1), text)


def read_notes(path):
    notes = {}
    if not path.exists():
        return notes
    for line in path.read_text(encoding="utf-8").split("\n"):
        cols = line.rstrip("\r").split("\t")
        if not cols[0] or cols[0] == "key" or cols[0].startswith("#"):
            continue
        notes[cols[0]] = {
            "delete": len(cols) > 1 and cols[1].strip() == "1",
            "note": unescape_note(cols[2]) if len(cols) > 2 else "",
            "time": cols[3] if len(cols) > 3 else "",
        }
    return notes


def write_note(path, key, delete, note):
    """重新读文件，只换这一行；备注空且没勾“想删掉”就去掉这一行。"""
    notes_lines = path.read_text(encoding="utf-8").split("\n") if path.exists() else [NOTES_HEADER, ""]
    stamp = time.strftime("%Y-%m-%d %H:%M:%S")
    new_line = None
    if delete or note.strip():
        new_line = f"{key}\t{'1' if delete else ''}\t{escape_note(note.strip())}\t{stamp}"
    out, done = [], False
    for line in notes_lines:
        if line.split("\t")[0] == key:
            if new_line:
                out.append(new_line)
            done = True
        else:
            out.append(line)
    if not done and new_line:
        if out and out[-1] == "":
            out.insert(len(out) - 1, new_line)
        else:
            out.append(new_line)
    path.parent.mkdir(parents=True, exist_ok=True)
    atomic_write(path, "\n".join(out).encode("utf-8"))
    return {"delete": delete, "note": note.strip(), "time": stamp if new_line else ""}


# ---------- 数据 ----------

class Store:
    """一次运行的状态。changes 只在内存里：记下本次运行每一格最初的样子，用来列差异和撤销。"""

    def __init__(self, root):
        self.root = Path(root).resolve()
        self.source_dir = self.root / TSV_DIR
        self.notes_path = self.root / NOTES_FILE
        self.lock = threading.Lock()
        self.changes = {}  # (stem, key, field) -> {"original": str, "current": str, "time": str}
        self.files = [stem for stem, _ in rules.CHAPTERS if (self.source_dir / f"{stem}.tsv").exists()]
        if not self.files:
            raise SystemExit(f"找不到 tsv：{self.source_dir}")

    def path_of(self, stem):
        if stem not in self.files:  # 白名单：文件名从不直接拼进路径
            raise KeyError(stem)
        return self.source_dir / f"{stem}.tsv"

    def stamps(self):
        result = {stem: self.path_of(stem).stat().st_mtime_ns for stem in self.files}
        result["notes"] = self.notes_path.stat().st_mtime_ns if self.notes_path.exists() else 0
        return result

    def snapshot(self):
        names = {}
        rows_by_stem = {}
        for stem in self.files:
            rows_by_stem[stem] = read_rows(self.path_of(stem))
            names.update({row[0]: row[1] for row in rows_by_stem[stem]})

        chapters, entries = [], []
        for stem, label in rules.CHAPTERS:
            if stem not in rows_by_stem:
                continue
            rows = rows_by_stem[stem]
            keys = [row[0] for row in rows]
            director = self.root / DIRECTOR_DIR / f"{stem}Director.cs"
            if director.exists():
                usage, walked = rules.scan_director(director.read_text(encoding="utf-8"), names)
                order = rules.story_order(keys, walked)
            else:
                usage, order = {}, keys
            position = {key: i for i, key in enumerate(order)}
            marks = rules.load_sources(self.root, stem, keys)
            title = next((row[1] for row in rows if re.match(r"ch\d_title$", row[0])), label)
            chapters.append({"id": stem, "label": label, "title": title})
            for tsv_index, (key, zh, en, section) in enumerate(rows):
                category, speaker = rules.classify(key, usage)
                source, source_note, source_at = marks.get(key, ("未标注", "章文档里没有提到这条", ""))
                entries.append({
                    "file": stem, "key": key, "zh": zh, "en": en, "section": section,
                    "category": category, "speaker": speaker,
                    "source": source, "sourceNote": source_note, "sourceAt": source_at,
                    "order": position.get(key, tsv_index), "tsvOrder": tsv_index,
                })
        entries.sort(key=lambda e: ([c["id"] for c in chapters].index(e["file"]), e["order"]))
        return {
            "chapters": chapters, "entries": entries, "categories": rules.CATEGORY_ORDER,
            "sources": rules.SOURCES, "notes": read_notes(self.notes_path),
            "changes": self.change_list(), "stamps": self.stamps(),
            "root": str(self.root), "notesFile": str(NOTES_FILE).replace("\\", "/"),
        }

    def change_list(self):
        items = []
        for (stem, key, field), change in self.changes.items():
            if change["original"] != change["current"]:
                items.append({"file": stem, "key": key, "field": field, **change,
                              "warnings": rules.warnings_for(change["current"], change["original"])})
        items.sort(key=lambda item: item["time"], reverse=True)
        return items

    def save(self, stem, key, field, value, expect, force):
        column = COLUMNS[field]
        value = clean_value(value)
        path = self.path_of(stem)
        with self.lock:
            data = path.read_bytes()
            try:
                updated, old = replace_cell(data, key, column, value, None if force else expect)
            except Conflict as conflict:
                return {"ok": False, "conflict": True, "current": conflict.current}
            if updated != data:
                atomic_write(path, updated)
            slot = (stem, key, field)
            change = self.changes.setdefault(slot, {"original": old, "current": old, "time": ""})
            change["current"] = value
            change["time"] = time.strftime("%H:%M:%S")
            return {
                "ok": True, "value": value, "time": change["time"],
                "changes": self.change_list(),
            }

    def save_note(self, key, delete, note):
        with self.lock:
            return write_note(self.notes_path, key, bool(delete), note)


# ---------- HTTP ----------

class Handler(BaseHTTPRequestHandler):
    store = None
    page_path = HERE / "index.html"

    def log_message(self, *args):
        pass

    def _trusted(self):
        """只认从本机页面来的请求：防 DNS 重绑定和别的网页跨站写文件。"""
        port = self.server.server_address[1]
        host_ok = self.headers.get("Host") in {f"127.0.0.1:{port}", f"localhost:{port}"}
        origin = self.headers.get("Origin")
        origin_ok = origin is None or origin in {f"http://127.0.0.1:{port}", f"http://localhost:{port}"}
        return host_ok and origin_ok

    def _send(self, status, body, content_type="application/json; charset=utf-8"):
        self.send_response(status)
        self.send_header("Content-Type", content_type)
        self.send_header("Content-Length", str(len(body)))
        self.send_header("Cache-Control", "no-store")
        self.end_headers()
        self.wfile.write(body)

    def _json(self, status, payload):
        self._send(status, json.dumps(payload, ensure_ascii=False).encode("utf-8"))

    def do_GET(self):
        if not self._trusted():
            return self._json(403, {"error": "forbidden"})
        path = self.path.split("?")[0]
        if path in ("/", "/index.html"):
            return self._send(200, self.page_path.read_bytes(), "text/html; charset=utf-8")
        if path == "/api/data":
            return self._json(200, self.store.snapshot())
        if path == "/api/stamps":
            return self._json(200, self.store.stamps())
        if path == "/api/ping":
            return self._json(200, {"app": "story_editor", "root": str(self.store.root)})
        return self._json(404, {"error": "not found"})

    def do_POST(self):
        if not self._trusted() or "application/json" not in (self.headers.get("Content-Type") or ""):
            return self._json(403, {"error": "forbidden"})
        try:
            length = int(self.headers.get("Content-Length") or 0)
            body = json.loads(self.rfile.read(length).decode("utf-8"))
            if self.path == "/api/save":
                if body["field"] not in COLUMNS:
                    return self._json(400, {"error": "bad field"})
                return self._json(200, self.store.save(
                    body["file"], body["key"], body["field"], str(body["value"]),
                    body.get("expect"), bool(body.get("force"))))
            if self.path == "/api/note":
                return self._json(200, {"ok": True, **self.store.save_note(
                    body["key"], body.get("delete"), str(body.get("note", "")))})
            return self._json(404, {"error": "not found"})
        except KeyError as missing:
            return self._json(404, {"error": f"找不到：{missing}"})
        except (ValueError, TypeError) as bad:
            return self._json(400, {"error": str(bad)})
        except OSError as failed:
            return self._json(500, {"error": f"写文件失败：{failed}"})


def already_running(port, root):
    """这个端口上已经是同一项目的编辑器：直接开浏览器就行，不用再起一个。"""
    try:
        with urllib.request.urlopen(
                urllib.request.Request(f"http://127.0.0.1:{port}/api/ping"), timeout=1) as reply:
            info = json.load(reply)
        return info.get("app") == "story_editor" and Path(info["root"]) == Path(root).resolve()
    except (urllib.error.URLError, OSError, ValueError, KeyError):
        return False


def main():
    default_root = HERE.parent.parent
    parser = argparse.ArgumentParser(description="《黄砖路》剧情文字编辑器")
    parser.add_argument("--root", default=str(default_root), help="项目目录（测试时指向副本）")
    parser.add_argument("--port", type=int, default=8765)
    parser.add_argument("--no-browser", action="store_true")
    args = parser.parse_args()
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8", errors="replace")

    # 从系统代理里摘掉本机（用户总开着 VPN，already_running 不该走代理）
    os.environ["NO_PROXY"] = "127.0.0.1,localhost"

    if already_running(args.port, args.root):
        url = f"http://127.0.0.1:{args.port}/"
        print(f"编辑器已经在运行：{url}")
        if not args.no_browser:
            webbrowser.open(url)
        return

    Handler.store = Store(args.root)
    server = None
    for port in range(args.port, args.port + 20):
        try:
            server = ThreadingHTTPServer(("127.0.0.1", port), Handler)
            break
        except OSError:
            continue
    if server is None:
        raise SystemExit("端口都被占用了")
    url = f"http://127.0.0.1:{server.server_address[1]}/"
    print(f"剧情编辑器：{url}")
    print(f"项目目录：{Handler.store.root}")
    print("关掉这个窗口就停止。")
    if not args.no_browser:
        threading.Timer(0.3, webbrowser.open, [url]).start()
    try:
        server.serve_forever()
    except KeyboardInterrupt:
        pass


if __name__ == "__main__":
    main()
