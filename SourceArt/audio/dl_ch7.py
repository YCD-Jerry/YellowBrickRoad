"""Fetch the free recordings gen_ch7_audio.py cuts from (OpenGameArt, CC0 unless the page says otherwise) into free_assets_ch7/.

    python SourceArt/audio/dl_ch7.py
"""
import os
import re
import subprocess
import zipfile

BASE = os.path.join(os.path.dirname(os.path.abspath(__file__)), "free_assets_ch7")
SLUGS = ("wolf-monster-sound 80-cc0-creature-sfx crow-caw crows-singing crow single-bee-sound whistle "
         "40-cc0-water-splash-slime-sfx large-wings-flap dragon-flap-0 bat-screeches evil-screech-1 steam-release-sounds "
         "30-cc0-sfx-loops dripping-water-loop cure-magic heartbeat-single-sound sand-spell").split()


def curl(url, out=None):
    p = subprocess.run(["curl", "-s", "-L", "-m", "120", "-A", "Mozilla/5.0"] + (["-o", out] if out else []) + [url], capture_output=True)
    return p.stdout.decode("utf-8", "ignore") if not out else ""


for slug in SLUGS:
    folder = os.path.join(BASE, slug)
    os.makedirs(folder, exist_ok=True)
    page = curl("https://opengameart.org/content/" + slug)
    urls = list(dict.fromkeys(re.findall(r'href="(https://opengameart.org/sites/default/files/[^"]+\.(?:ogg|mp3|wav|flac|zip))"', page)))[:3]
    for u in urls:
        fn = os.path.join(folder, os.path.basename(u).replace("%20", "_"))
        if not os.path.exists(fn):
            curl(u, fn)
        if fn.endswith(".zip") and not os.path.isdir(os.path.join(folder, "x")):
            zipfile.ZipFile(fn).extractall(os.path.join(folder, "x"))
    print(slug, [os.path.basename(u) for u in urls])
