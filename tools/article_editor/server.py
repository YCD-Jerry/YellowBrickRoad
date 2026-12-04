"""Edit the existing public article HTML and publish the selected language to R2."""

import argparse
import hashlib
import html
from html.parser import HTMLParser
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys
import tempfile
import threading
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from urllib.error import URLError
from urllib.request import urlopen
import webbrowser

EDITOR = Path(__file__).resolve().parent
ARTICLE = EDITOR.parent / "download_site" / "article"
BUCKET = "wizofoz-web"
PUBLIC = "https://wizofoz.cc/article/"
LANGUAGES = {"zh", "en"}
EDITABLE_TAGS = {"h1", "h2", "p", "li", "figcaption"}
VOID_TAGS = set("area base br col embed hr img input link meta param source track wbr".split())
UI_FILES = {"/": "index.html", "/editor.css": "editor.css", "/editor.js": "editor.js", "/preview.css": "preview.css"}
LOCK = threading.Lock()
PENDING = Path(os.environ.get("LOCALAPPDATA", tempfile.gettempdir())) / "YBRArticleEditor"


def write_atomic(path, contents):
    path.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.NamedTemporaryFile(dir=path.parent, suffix=".tmp", delete=False) as local:
        local.write(contents)
    try:
        Path(local.name).replace(path)
    finally:
        Path(local.name).unlink(missing_ok=True)


def pending_path(lang):
    return PENDING / (lang + ".json")


def pending_values(lang, article):
    try:
        pending = json.loads(pending_path(lang).read_bytes())
    except FileNotFoundError:
        return None
    return pending["previousValues"] if pending["revision"] == article.revision else None


class Article(HTMLParser):
    def __init__(self, raw):
        super().__init__(convert_charrefs=False)
        self.raw = raw
        self.source = raw.decode("utf-8")
        self.revision = hashlib.sha256(raw).hexdigest()
        self.lines = [0, *(match.end() for match in re.finditer("\n", self.source))]
        self.stack = []
        self.runs = []
        self.sections = []
        self.title = None
        self.toc = {}
        self.feed(self.source)
        self.close()
        if not self.runs or self.title is None:
            raise ValueError("找不到文章正文或标题。")

    def source_offset(self):
        line, col = self.getpos()
        return self.lines[line - 1] + col

    def handle_starttag(self, tag, attrs):
        if tag in VOID_TAGS:
            return
        attrs = dict(attrs)
        block = None
        in_article = any(frame[0] == "article" for frame in self.stack)
        in_nav = any(frame[0] == "nav" for frame in self.stack)
        if in_article and not in_nav and tag in EDITABLE_TAGS:
            block = {"tag": tag, "id": attrs.get("id"), "runs": []}
            if tag == "h2" and block["id"]:
                self.sections.append(block)
        start = self.source_offset() + len(self.get_starttag_text())
        self.stack.append((tag, attrs, block, start))

    def handle_endtag(self, tag):
        for i in range(len(self.stack) - 1, -1, -1):
            kind, attrs, _, start = self.stack[i]
            if kind != tag:
                continue
            end = self.source_offset()
            if self.stack[i][2] is not None and not self.stack[i][2]["runs"]:
                block = self.stack[i][2]
                block["runs"].append(len(self.runs))
                self.runs.append((end, end, block))
            if tag == "title":
                self.title = (start, end)
            if tag == "a" and (attrs.get("href") or "").startswith("#"):
                if any("toc" in (frame[1].get("class") or "").split() for frame in self.stack[:i]):
                    self.toc[attrs["href"][1:]] = (start, end)
            del self.stack[i:]
            break

    def handle_data(self, data):
        block = next((frame[2] for frame in reversed(self.stack) if frame[2] is not None), None)
        if block is None:
            return
        start = self.source_offset()
        end = start + len(data)
        if block["runs"] and self.runs[block["runs"][-1]][1] == start:
            previous, _, _ = self.runs[-1]
            self.runs[-1] = (previous, end, block)
        else:
            block["runs"].append(len(self.runs))
            self.runs.append((start, end, block))

    def handle_entityref(self, name):
        self.handle_reference()

    def handle_charref(self, name):
        self.handle_reference()

    def handle_reference(self):
        reference = re.match(r"&(?:#[xX][0-9a-fA-F]+|#\d+|[a-zA-Z][a-zA-Z0-9]*);?", self.source[self.source_offset():])
        if reference:
            self.handle_data(reference[0])

    def splice(self, changes):
        source = self.source
        for start, end, value in sorted(changes, reverse=True):
            source = source[:start] + value + source[end:]
        return source

    def values(self):
        return [html.unescape(self.source[start:end]) for start, end, _ in self.runs]

    def payload(self):
        return {
            "revision": self.revision,
            "preview": self.splice([
                (start, end, f'<span data-edit="{index}">{self.source[start:end]}</span>')
                for index, (start, end, _) in enumerate(self.runs)
            ]).replace("<head>", '<head><base href="/article/"><link rel="stylesheet" href="/preview.css">', 1),
            "values": self.values(),
            "sections": [{"id": block["id"], "runs": block["runs"]} for block in self.sections],
        }

    def render(self, values):
        originals = self.values()
        if not isinstance(values, list) or len(values) != len(originals):
            raise ValueError("文章段落已变化，请重新打开编辑器。")
        changes = []
        changed_sections = {}
        for index, (original, value) in enumerate(zip(originals, values)):
            if not isinstance(value, str) or len(value) > 24000:
                raise ValueError("有一段文字过长或格式无效。")
            if value == original:
                continue
            if any(char in value for char in "\r\n\x00"):
                raise ValueError("请在现有段落内修改文字。")
            start, end, block = self.runs[index]
            changes.append((start, end, html.escape(value)))
            if block["tag"] == "h1" or block["id"] in self.toc:
                changed_sections[block["id"]] = block
        for block_id, block in changed_sections.items():
            label = "".join(values[index] for index in block["runs"]).strip()
            if not label:
                raise ValueError("标题需要保留文字。")
            start, end = self.title if block["tag"] == "h1" else self.toc[block_id]
            changes.append((start, end, html.escape(label)))
        return self.splice(changes).encode("utf-8")


def wrangler():
    node = shutil.which("node")
    override = os.environ.get("YBR_ARTICLE_WRANGLER")
    if override and node and Path(override).is_file():
        return [node, override]
    npm = shutil.which("npm")
    candidate_paths = [Path(npm).parent / "node_modules/npm/bin/npx-cli.js"] if npm else []
    if node:
        # Reuse the same npm installation and cached Wrangler used by the download site.
        caches = {Path.home() / "AppData/Local/npm-cache", Path.home() / ".npm"}
        if os.environ.get("LOCALAPPDATA"):
            caches.add(Path(os.environ["LOCALAPPDATA"]) / "npm-cache")
        for cache in caches:
            candidate_paths.extend(cache.glob("_npx/*/node_modules/wrangler/bin/wrangler.js"))
        candidates = [path for path in candidate_paths if path.is_file() and path.name == "wrangler.js"]
        if candidates:
            return [node, str(max(candidates, key=lambda path: path.stat().st_mtime))]
        for path in candidate_paths:
            if path.is_file() and path.name == "npx-cli.js":
                return [node, str(path), "--yes", "wrangler"]
    raise RuntimeError("找不到 Node.js 或 Wrangler。请安装 Node.js，再在终端运行 npx wrangler login。")


def upload_article_file(relative_path, file, content_type):
    command = [*wrangler(), "r2", "object", "put", f"{BUCKET}/article/{relative_path}",
               "--remote", "--file", str(file), "--content-type", content_type,
               "--cache-control", "no-cache, max-age=0, must-revalidate"]
    env = dict(os.environ, WRANGLER_SEND_METRICS="false")
    cached = EDITOR.parent.parent / ".wrangler" / "cache" / "pages.json"
    if not env.get("CLOUDFLARE_ACCOUNT_ID") and cached.is_file():
        account = json.loads(cached.read_bytes()).get("account_id")
        if account:
            env["CLOUDFLARE_ACCOUNT_ID"] = account
    output = None if sys.stdin.isatty() and sys.stdout.isatty() else subprocess.PIPE
    try:
        result = subprocess.run(command, cwd=EDITOR.parent.parent, env=env, timeout=75,
                                stdout=output, stderr=subprocess.STDOUT,
                                encoding="utf-8", errors="replace", check=False)
    except subprocess.TimeoutExpired as error:
        raise RuntimeError("发布超时，可以点击保存并发布重试。") from error
    if result.returncode:
        if result.stdout:
            print(result.stdout, flush=True)
        if re.search(r"CLOUDFLARE_API_TOKEN|not logged in|authentication|oauth", result.stdout or "", re.I):
            raise RuntimeError("当前进程没有 Cloudflare 发布权限。请双击启动器使用本机登录，或配置 CLOUDFLARE_API_TOKEN。")
        raise RuntimeError("Cloudflare 上传失败。请根据终端提示检查网络或登录后重试。")
    return PUBLIC + relative_path


def publish(lang, file):
    return upload_article_file(f"{lang}.html", file, "text/html; charset=utf-8")


def save_and_publish(lang, data):
    path = ARTICLE / (lang + ".html")
    with LOCK:
        article = Article(path.read_bytes())
        if article.revision != data.get("revision"):
            return 409, {"error": "文章文件已在别处修改。请先复制当前文字，再刷新页面读取新版。"}
        updated = article.render(data.get("values"))
        current = Article(updated)
        previous = pending_values(lang, article)
        with tempfile.TemporaryDirectory(prefix="ybr-article-") as temporary:
            upload = Path(temporary) / path.name
            upload.write_bytes(updated)
            write_atomic(pending_path(lang), json.dumps({
                "revision": current.revision,
                "previousValues": article.values() if previous is None else previous,
            }, ensure_ascii=False).encode("utf-8"))
            if updated != article.raw:
                write_atomic(path, updated)
            try:
                url = publish(lang, upload)
            except (OSError, RuntimeError) as error:
                return 502, {"article": current.payload(), "local": True, "error": str(error)}
            pending_path(lang).unlink(missing_ok=True)
            try:
                with urlopen(f"{url}?revision={current.revision[:16]}", timeout=8) as response:
                    verified = response.read(500_000) == updated
            except (URLError, OSError, ValueError):
                verified = False
            return 200, {"article": current.payload(), "verified": verified}


class Handler(BaseHTTPRequestHandler):
    def reply(self, status, body, mime):
        self.send_response(status)
        self.send_header("Content-Type", mime)
        self.send_header("Cache-Control", "no-store")
        self.send_header("X-Content-Type-Options", "nosniff")
        self.send_header("Content-Security-Policy",
                         "default-src 'self'; img-src 'self' https://i0.wp.com https://assets.claude.com; "
                         "object-src 'none'; frame-ancestors 'self'; form-action 'none'")
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)

    def json_reply(self, status, value):
        self.reply(status, json.dumps(value, ensure_ascii=False).encode("utf-8"), "application/json; charset=utf-8")

    @property
    def host(self):
        return f"127.0.0.1:{self.server.server_port}"

    def do_GET(self):
        if self.headers.get("Host") != self.host:
            self.send_error(403)
            return
        lang = re.fullmatch(r"/api/article/(zh|en)", self.path)
        if lang:
            try:
                with LOCK:
                    article = Article((ARTICLE / (lang[1] + ".html")).read_bytes())
                    previous = pending_values(lang[1], article)
                    self.json_reply(200, {**article.payload(), "pending": previous is not None, "previousValues": previous})
            except (ValueError, OSError) as error:
                self.json_reply(500, {"error": str(error)})
            return
        if self.path in UI_FILES:
            path = EDITOR / UI_FILES[self.path]
        elif re.fullmatch(r"/article/(?:reading\.css|article\.css|(?:zh|en)\.html|images/[\w-]+\.webp)", self.path):
            path = ARTICLE / self.path.removeprefix("/article/")
        else:
            self.send_error(404)
            return
        mime = {".html": "text/html; charset=utf-8", ".css": "text/css; charset=utf-8",
                ".js": "text/javascript; charset=utf-8", ".webp": "image/webp"}[path.suffix]
        try:
            body = path.read_bytes()
        except FileNotFoundError:
            self.send_error(404)
            return
        self.reply(200, body, mime)

    def do_POST(self):
        if self.headers.get("Host") != self.host or self.headers.get("Origin") != "http://" + self.host:
            self.send_error(403)
            return
        lang = re.fullmatch(r"/api/article/(zh|en)", self.path)
        if not lang or self.headers.get_content_type() != "application/json":
            self.send_error(400)
            return
        try:
            size = int(self.headers.get("Content-Length", "0"))
            if not 0 < size <= 512_000:
                raise ValueError("文章请求大小无效。")
            data = json.loads(self.rfile.read(size))
            if not isinstance(data, dict):
                raise ValueError("文章请求格式无效。")
            status, result = save_and_publish(lang[1], data)
        except (UnicodeError, ValueError) as error:
            status, result = 400, {"error": str(error)}
        except OSError as error:
            status, result = 500, {"error": f"文件保存失败：{error}"}
        self.json_reply(status, result)


if __name__ == "__main__":
    options = argparse.ArgumentParser()
    options.add_argument("--port", type=int, default=8767)
    options.add_argument("--no-browser", action="store_true")
    args = options.parse_args()
    with ThreadingHTTPServer(("127.0.0.1", args.port), Handler) as server:
        address = f"http://127.0.0.1:{server.server_port}/"
        print(f"Article editor · {address}", flush=True)
        if not args.no_browser:
            webbrowser.open(address)
        try:
            server.serve_forever()
        except KeyboardInterrupt:
            pass
