# What decides whether a texture really gets compressed? Cross-tabulates importer settings against the
# real format in a built player (build_objects.json from dump_build.py). Read only.
# usage: python -I format_law.py OUT/build_objects.json
import json, os, re, sys, collections
os.chdir(r"D:\GameDev\YellowBrickRoad")
objs = json.load(open(sys.argv[1]))
FMT = {1: "Alpha8", 3: "RGB24", 4: "RGBA32", 5: "ARGB32", 10: "DXT1", 12: "DXT5", 25: "BC7", 63: "R8"}
real = {r["name"]: r for r in objs if r["type"] == "Texture2D" and r.get("name")}
rx = lambda k, t: (re.search(rf"^\s*{k}: (-?\d+)", t, re.M) or [None, "?"])[1]
tab = collections.Counter(); ex = {}
for d, _, fs in os.walk("Assets"):
    for f in fs:
        if not f.lower().endswith((".png.meta", ".jpg.meta", ".tga.meta", ".jpeg.meta")):
            continue
        stem = f.rsplit(".", 2)[0]
        r = real.get(stem)
        if not r or r.get("fmt") in (None, 1, 63):
            continue
        t = open(os.path.join(d, f), encoding="utf-8", errors="ignore").read()
        m = re.search(r"buildTarget: DefaultTexturePlatform[\s\S]*?textureCompression: (\d)", t)
        tc = m.group(1) if m else "?"
        w, h = r["w"], r["h"]
        pot = (w & (w - 1)) == 0 and (h & (h - 1)) == 0
        key = (f"tc={tc}", f"npotScale={rx('nPOTScale', t)}", "POT" if pot else ("mult4" if w % 4 == 0 and h % 4 == 0 else "notMult4"), f"mips={'y' if (r.get('mips') or 1) > 1 else 'n'}", f"type={rx('textureType', t)}", FMT.get(r["fmt"], r["fmt"]))
        tab[key] += 1
        ex.setdefault(key, []).append(f"{stem} {w}x{h}")
for k, v in sorted(tab.items(), key=lambda x: (x[0][0], x[0][1], x[0][2], -x[1])):
    print(v, *k, "e.g.", ex[k][0])
