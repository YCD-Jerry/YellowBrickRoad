"""Tripo Open API (v3) helper: multiview -> model, rig, status, download.

The key is read from the TRIPO_API_KEY environment variable, never from this repo.
Calls go through the VPN proxy (HTTPS_PROXY, default http://127.0.0.1:10090).

  python tripo_api.py balance
  python tripo_api.py multiview dorothy --front F.png --left L.png --back B.png --right R.png --faces 12000
  python tripo_api.py rig dorothy --from <task_id> --rig-type biped --spec mixamo
  python tripo_api.py wait dorothy <task_id>

Every task is logged to SourceArt/tripo/<name>/tasks.jsonl and its files are
downloaded into that folder.
"""
import argparse
import json
import mimetypes
import os
import sys
import time
import urllib.request
import uuid
from pathlib import Path

BASE = "https://openapi.tripo3d.com/v3"
HERE = Path(__file__).resolve().parent


def opener():
    proxy = os.environ.get("HTTPS_PROXY") or "http://127.0.0.1:10090"
    return urllib.request.build_opener(urllib.request.ProxyHandler({"http": proxy, "https": proxy}))


def key():
    k = os.environ.get("TRIPO_API_KEY")
    if not k:
        sys.exit("TRIPO_API_KEY is not set")
    return k


def call(method, path, body=None, headers=None):
    h = {"Authorization": f"Bearer {key()}"}
    h.update(headers or {})
    if isinstance(body, dict):
        body = json.dumps(body).encode()
        h["Content-Type"] = "application/json"
    req = urllib.request.Request(BASE + path, data=body, method=method, headers=h)
    try:
        with opener().open(req, timeout=120) as r:
            data = json.loads(r.read())
    except urllib.error.HTTPError as e:
        sys.exit(f"{method} {path} -> HTTP {e.code}: {e.read().decode(errors='replace')}")
    if data.get("code") != 0:
        sys.exit(f"{method} {path} -> {data}")
    return data["data"]


def upload(path):
    p = Path(path)
    boundary = uuid.uuid4().hex
    mime = mimetypes.guess_type(p.name)[0] or "image/png"
    body = (
        f"--{boundary}\r\nContent-Disposition: form-data; name=\"file\"; filename=\"{p.name}\"\r\n"
        f"Content-Type: {mime}\r\n\r\n"
    ).encode() + p.read_bytes() + f"\r\n--{boundary}--\r\n".encode()
    tok = call("POST", "/files", body, {"Content-Type": f"multipart/form-data; boundary={boundary}"})["file_token"]
    print(f"uploaded {p.name} -> {tok}")
    return tok


def log(name, entry):
    d = HERE / name
    d.mkdir(exist_ok=True)
    with open(d / "tasks.jsonl", "a", encoding="utf-8") as f:
        f.write(json.dumps(entry, ensure_ascii=False) + "\n")


def download(name, task):
    d = HERE / name
    stamp = time.strftime("%Y%m%d_%H%M%S")
    for field, url in (task.get("output") or {}).items():
        if not isinstance(url, str) or not url.startswith("http"):
            continue
        ext = Path(url.split("?")[0]).suffix or ".bin"
        out = d / f"{name}_{task['type']}_{stamp}_{field}{ext}"
        with opener().open(url, timeout=600) as r:
            out.write_bytes(r.read())
        print(f"saved {out}")


def wait(name, task_id):
    while True:
        t = call("GET", f"/tasks/{task_id}")
        print(f"{t['status']:>9} {t.get('progress', 0):>3}%", flush=True)
        if t["status"] in ("success", "failed", "cancelled"):
            break
        time.sleep(10)
    log(name, {"event": "done", **t})
    if t["status"] != "success":
        sys.exit(f"task {t['status']}: {t.get('error_code')} {t.get('error_message')}")
    download(name, t)
    print(f"credits used: {t.get('credits_consumed')}")


def main():
    ap = argparse.ArgumentParser()
    sub = ap.add_subparsers(dest="cmd", required=True)
    sub.add_parser("balance")
    mv = sub.add_parser("multiview")
    mv.add_argument("name")
    for v in ("front", "left", "back", "right"):
        mv.add_argument(f"--{v}", required=(v == "front"))
    mv.add_argument("--model", default="P2-20260801")
    mv.add_argument("--faces", type=int, default=10000)
    mv.add_argument("--tris", action="store_true", help="triangles instead of quads")
    mv.add_argument("--texture-quality", default="detailed")
    mv.add_argument("--no-texture", action="store_true")
    mv.add_argument("--seed", type=int)
    rg = sub.add_parser("rig")
    rg.add_argument("name")
    rg.add_argument("--from", dest="src", required=True, help="task_id of the model")
    rg.add_argument("--rig-type", default="biped")
    rg.add_argument("--spec", default="mixamo")
    rg.add_argument("--format", default="fbx")
    wt = sub.add_parser("wait")
    wt.add_argument("name")
    wt.add_argument("task_id")
    a = ap.parse_args()

    if a.cmd == "balance":
        print(json.dumps(call("GET", "/user/balance"), indent=2))
        return
    if a.cmd == "wait":
        wait(a.name, a.task_id)
        return
    if a.cmd == "multiview":
        inputs = [{v: upload(getattr(a, v))} for v in ("front", "left", "back", "right") if getattr(a, v)]
        body = {"inputs": inputs, "model": a.model, "face_limit": a.faces, "quad": not a.tris,
                "texture": not a.no_texture, "pbr": not a.no_texture,
                "texture_quality": a.texture_quality, "auto_size": True}
        if a.seed is not None:
            body["model_seed"] = a.seed
        path = "/generation/multiview-to-model"
    else:
        body = {"input": a.src, "rig_type": a.rig_type, "out_format": a.format}
        if a.rig_type == "biped":
            body["spec"] = a.spec
        path = "/animations/rig"
    task_id = call("POST", path, body)["task_id"]
    print(f"task {task_id}")
    log(a.name, {"event": "create", "path": path, "body": body, "task_id": task_id})
    wait(a.name, task_id)


if __name__ == "__main__":
    main()
