"""Fetch the free recordings gen_ch8_audio.py cuts from (OpenGameArt, CC0) into free_assets_ch8/.

    python SourceArt/audio/dl_ch8.py
"""
import os
import re
import subprocess
import zipfile

BASE = os.path.join(os.path.dirname(os.path.abspath(__file__)), "free_assets_ch8")
SLUGS = "meow cat-purr-meow kitten-mew fireplace-sound-loop fire-crackling applause-in-a-large-hall-or-church crowd-shoutingspeaking-ambience".split()


def curl(url, out=None):
    p = subprocess.run(["curl", "-s", "-L", "-m", "120", "-A", "Mozilla/5.0"] + (["-o", out] if out else []) + [url], capture_output=True)
    return p.stdout.decode("utf-8", "ignore") if not out else ""


for slug in SLUGS:
    folder = os.path.join(BASE, slug)
    os.makedirs(folder, exist_ok=True)
    page = curl("https://opengameart.org/content/" + slug)
    urls = list(dict.fromkeys(re.findall(r'href="(https://opengameart.org/sites/default/files/[^"]+\.(?:ogg|mp3|wav|flac|zip))"', page)))[:4]
    for u in urls:
        fn = os.path.join(folder, os.path.basename(u).replace("%20", "_"))
        if not os.path.exists(fn):
            curl(u, fn)
        if fn.endswith(".zip") and not os.path.isdir(os.path.join(folder, "x")):
            zipfile.ZipFile(fn).extractall(os.path.join(folder, "x"))
    print(slug, [os.path.basename(u) for u in urls])
