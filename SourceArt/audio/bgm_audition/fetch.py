"""Download the BGM candidates in manifest.py into audio/ (previews, not committed) and write catalog.json.

    python SourceArt/audio/bgm_audition/fetch.py            # everything missing
    python SourceArt/audio/bgm_audition/fetch.py opium      # just these ids

Sources are public pages (OpenGameArt, incompetech). Each OpenGameArt page's licence line is read and
saved next to the track so a wrong licence in manifest.py shows up in catalog.json ('page_license').
Long WAV/FLAC are re-encoded to Ogg (q5) so the page stays light; MP3/OGG are kept as downloaded.
"""
import html
import json
import os
import re
import subprocess
import sys
import urllib.parse

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import manifest  # noqa: E402

AUDIO = os.path.join(HERE, "audio")
RAW = os.path.join(HERE, "raw")
FFMPEG = "ffmpeg"
UA = "Mozilla/5.0"


def curl(url, out=None):
    cmd = ["curl", "-s", "-L", "-m", "180", "-A", UA, url]
    if out:
        cmd += ["-o", out]
    p = subprocess.run(cmd, capture_output=True)
    return p.stdout.decode("utf-8", "ignore") if not out else p.returncode == 0


def oga_page(slug):
    s = curl("https://opengameart.org/content/" + slug)
    lic = sorted(set(re.findall(r"(CC0|CC-BY[- ]SA[ 0-9.]*|CC-BY[ 0-9.]*|OGA-BY[ 0-9.]*|GPL[ 0-9.v]*)", s)))
    files = list(dict.fromkeys(re.findall(r'href="(https://opengameart.org/sites/default/files/[^"]+\.(?:ogg|mp3|wav|flac|oga))"', s)))
    return lic, files


def duration(path):
    p = subprocess.run(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", path], capture_output=True)
    try:
        return round(float(p.stdout.decode().strip()), 1)
    except ValueError:
        return 0


def to_ogg(src, dst):
    subprocess.run([FFMPEG, "-v", "error", "-y", "-i", src, "-c:a", "libvorbis", "-q:a", "5", dst], check=True)


def fetch(t):
    os.makedirs(AUDIO, exist_ok=True)
    os.makedirs(RAW, exist_ok=True)
    t = dict(t)
    final = None
    for ext in (".mp3", ".ogg"):
        if os.path.exists(os.path.join(AUDIO, t["id"] + ext)):
            final = t["id"] + ext
    if t["kind"] == "inc":
        if not final:
            dst = os.path.join(AUDIO, t["id"] + ".mp3")
            url = t["url"].replace(" ", "%20")
            if not curl(url, dst) or os.path.getsize(dst) < 100000:
                if os.path.exists(dst):
                    os.remove(dst)
                print("  FAILED", t["id"], url)
                return None
            final = t["id"] + ".mp3"
        t["page_license"] = "CC BY 4.0 (incompetech catalog)"
    else:
        lic, files = oga_page(t["slug"])
        t["page_license"] = ", ".join(lic)
        if not final:
            pick = t["pick"]
            if not pick:
                pick = next((os.path.basename(f) for f in files if f.endswith((".ogg", ".mp3"))), "")
            match = [f for f in files if os.path.basename(f) == pick or urllib.parse.unquote(os.path.basename(f)) == urllib.parse.unquote(pick)]
            if not match:
                print("  NO FILE", t["id"], pick, [os.path.basename(f) for f in files])
                return None
            raw = os.path.join(RAW, t["id"] + os.path.splitext(urllib.parse.unquote(match[0]))[1])
            if not curl(match[0], raw) or os.path.getsize(raw) < 20000:
                print("  FAILED", t["id"], match[0])
                return None
            if raw.endswith((".wav", ".flac")):
                to_ogg(raw, os.path.join(AUDIO, t["id"] + ".ogg"))
                final = t["id"] + ".ogg"
            else:
                os.replace(raw, os.path.join(AUDIO, t["id"] + os.path.splitext(raw)[1]))
                final = t["id"] + os.path.splitext(raw)[1]
    t["file"] = "audio/" + final
    t["seconds"] = duration(os.path.join(AUDIO, final))
    t["mb"] = round(os.path.getsize(os.path.join(AUDIO, final)) / 1e6, 1)
    print("  ok", t["id"], t["seconds"], "s", t["mb"], "MB", "|", t["page_license"])
    return t


def main():
    only = set(sys.argv[1:])
    out = []
    for t in manifest.TRACKS:
        if only and t["id"] not in only:
            continue
        r = fetch(t)
        if r:
            out.append(r)
    path = os.path.join(HERE, "catalog.json")
    old = {}
    if os.path.exists(path):
        old = {x["id"]: x for x in json.load(open(path, encoding="utf-8"))["tracks"]}
    for r in out:
        old[r["id"]] = r
    ordered = [old[t["id"]] for t in manifest.TRACKS if t["id"] in old]
    json.dump({"chapters": [dict(id=c[0], zh=c[1], en=c[2], brief=c[3]) for c in manifest.CHAPTERS], "tracks": ordered},
              open(path, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print(len(ordered), "tracks in catalog.json")


if __name__ == "__main__":
    main()
