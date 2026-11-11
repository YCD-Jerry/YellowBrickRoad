"""A listening page for the new sounds (2026-11-06): every code with a line on where it will play, and a button per variant.

    python SourceArt/audio/sfx_audition/server.py        # http://localhost:8791/

Serves this folder and, under /audio/, Assets/_Project/Audio (with Range, so the player can seek). GET /api/list gives the groups.
"""
import json
import mimetypes
import os
import urllib.parse
from http.server import SimpleHTTPRequestHandler, ThreadingHTTPServer

HERE = os.path.dirname(os.path.abspath(__file__))
AUDIO = os.path.normpath(os.path.join(HERE, "..", "..", "..", "Assets", "_Project", "Audio"))
KENNEY = os.path.normpath(os.path.join(HERE, "..", "free_assets_20261025", "unpacked", "kenney_interface", "Audio"))
PORT = int(os.environ.get("SFX_PORT", "8791"))
mimetypes.add_type("audio/ogg", ".ogg")

# (group, [(code prefix, where it plays)])
GROUPS = [
    ("打开、关闭地图的候选（Kenney Interface Sounds，CC0；这里已压到很小声）", [
        ("UI-01", "现在在用的翻页声，这里按游戏里的 0.6 音量放，拿来对比"),
        ("open_00", "打开：四个变体，选一个最顺耳的"), ("close_00", "关闭：四个变体，选一个最顺耳的"),
        ("maximize_00", "展开：另一类，更像拉开"), ("minimize_00", "收起：另一类，更像合上"),
    ]),
    ("第八章", [
        ("AMB-80", "广场人群的欢呼和低语（循环）"), ("SFX-110", "人群喊“再见”"), ("SFX-111", "屏风倒地"), ("SFX-112", "绳子崩断（关键音）"),
        ("SFX-113", "气球充气"), ("AMB-81", "气球的火（循环）"), ("SFX-114", "小猫叫（a 到 c 是奥兹学的，d 是真的小猫）"),
        ("SFX-115", "碰鞋跟，a 低、b 中、c 高，一下比一下高"), ("SFX-116", "风呼啸，三下重落的步子"), ("SFX-117", "落在草地上打滚"),
        ("SFX-118", "挤奶"), ("SFX-119", "水壶浇水"), ("AMB-82", "堪萨斯傍晚（循环）"),
        ("MUS-82", "告别段（临时，用户没隐藏过的候选里挑的）"), ("MUS-83", "气球升空（临时）"),
    ]),
    ("得翡翠", [("UI-EMERALD", "每得一颗翡翠，三个变体")]),
    ("第七章擦锅", [("SFX-136", "湿布擦铜锅，三个略有不同"), ("SFX-137", "锅擦干净的一声叮")]),
    ("第七章家务（N-228）", [
        ("SFX-171", "柴落在铁架上"), ("SFX-172", "点燃的呼"), ("SFX-173", "火旺起来"), ("SFX-174", "污渍擦净的亮音"),
        ("SFX-175", "扫帚刷地一下"), ("SFX-176", "灰进簸箕"), ("SFX-177", "粗麻布蹭桶沿"), ("SFX-178", "袋子出桶落地"),
    ]),
    ("P0：同伴脚步", [
        ("SFX-120", "稻草人走"), ("SFX-165", "稻草人跑"), ("SFX-121", "铁皮人走"), ("SFX-166", "铁皮人跑"), ("SFX-122", "狮子走"), ("SFX-167", "狮子跑"),
    ]),
    ("P0：环境", [("AMB-30", "第三章暗林（循环）"), ("AMB-31", "第四章深林（循环）"), ("AMB-20", "第二章玉米地（循环）")]),
    ("P0：门和拾取", [
        ("SFX-130", "宫殿大门开"), ("SFX-131", "宫殿大门关"), ("SFX-132", "F 捡小东西"), ("SFX-133", "F 捡重东西"), ("UI-03", "背包里多一样东西"),
    ]),
]


VOLS = {"UI-01": 0.6}
QUIET = ("open_00", "close_00", "maximize_00", "minimize_00")


def listing():
    files = {}
    kenney = {n: n for n in os.listdir(KENNEY) if n.endswith(".ogg")} if os.path.isdir(KENNEY) else {}
    for root, _, names in os.walk(AUDIO):
        for n in names:
            if n.endswith(".ogg"):
                files[n] = os.path.relpath(os.path.join(root, n), AUDIO).replace("\\", "/")
    out = []
    for group, items in GROUPS:
        rows = []
        for prefix, note in items:
            if prefix in QUIET:
                hits = sorted(n for n in kenney if n.startswith(prefix))
                rows.append({"code": prefix.rstrip("_0"), "note": note, "vol": 0.25, "files": [{"name": n[:-4], "url": "/kenney/" + n} for n in hits]})
                continue
            hits = sorted((n, p) for n, p in files.items() if n.startswith(prefix))
            rows.append({"code": prefix, "note": note, "vol": VOLS.get(prefix), "files": [{"name": n[:-4], "url": "/audio/" + p} for n, p in hits]})
        out.append({"group": group, "items": rows})
    return out


class Handler(SimpleHTTPRequestHandler):
    def __init__(self, *a, **k):
        super().__init__(*a, directory=HERE, **k)

    def log_message(self, fmt, *args):
        pass

    def translate_path(self, path):
        p = urllib.parse.unquote(urllib.parse.urlparse(path).path)
        if p.startswith("/audio/"):
            full = os.path.normpath(os.path.join(AUDIO, p[len("/audio/"):]))
            return full if full.startswith(AUDIO) else os.path.join(HERE, "index.html")
        if p.startswith("/kenney/"):
            full = os.path.normpath(os.path.join(KENNEY, p[len("/kenney/"):]))
            return full if full.startswith(KENNEY) else os.path.join(HERE, "index.html")
        return super().translate_path(path)

    def do_GET(self):
        if self.path.split("?")[0] == "/api/list":
            body = json.dumps(listing(), ensure_ascii=False).encode("utf-8")
            self.send_response(200)
            self.send_header("Content-Type", "application/json; charset=utf-8")
            self.send_header("Content-Length", str(len(body)))
            self.send_header("Cache-Control", "no-store")
            self.end_headers()
            self.wfile.write(body)
            return
        super().do_GET()


if __name__ == "__main__":
    print(f"http://localhost:{PORT}/")
    ThreadingHTTPServer(("127.0.0.1", PORT), Handler).serve_forever()
