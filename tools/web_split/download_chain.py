# Estimates the first package's download at each step of docs/WEB_PACKAGING.md section 1, from what the web build really
# holds (dump_web.py) and the Brotli ratios measured by web_ratio.py. The ratios are at quality 9, scaled by CAL so that the
# whole data file comes out at its real 830.8 MB.
# usage: python -I download_chain.py OUT/web_objects.json
import collections, json, sys

MB = 1048576
BROTLI = {"Mesh": .362, "DXT5": .335, "DXT1": .630, "LT": .307, "UI": .675, "Shader": .424, "Font": .554, "rawother": .286, "Audio": .98, "Other": .4}
LZ4 = {"Mesh": .528, "DXT5": .355, "DXT1": .700, "LT": .349, "UI": .723, "Shader": .634, "Font": .685, "rawother": .334, "Audio": 1.0, "Other": .5}
rows = json.load(open(sys.argv[1]))
RAW = {3, 4, 5}


def kind(r):
    t = r["type"]
    if t == "Texture2D":
        f = r.get("fmt")
        if f in RAW:
            return "LT" if r["name"].startswith("LT_") else "UI" if r["name"].startswith("UI_") else "rawother"
        return {10: "DXT1", 12: "DXT5"}.get(f, "Other")
    return {"Mesh": "Mesh", "Shader": "Shader", "Font": "Font", "AudioClip": "Audio"}.get(t, "Other")


def weigh(rs, table):
    return sum((r["size"] + r["ext"]) * table[kind(r)] for r in rs)


whole = weigh(rows, BROTLI) / MB + 11.6 * .4
CAL = 830.8 / whole
print(f"whole data: estimated {whole:.1f}, real 830.8, scale {CAL:.3f}; raw {sum(r['size'] + r['ext'] for r in rows) / MB:.1f}; lz4 only {weigh(rows, LZ4) / MB:.1f}")
by_kind = collections.Counter()
for r in rows:
    by_kind[kind(r)] += r["size"] + r["ext"]
print("by kind", [(k, round(v / MB, 1)) for k, v in by_kind.most_common()])


def show(label, raw, down):
    print(f"{label:58s} raw {raw / MB:7.1f}  download {down * CAL / MB:7.1f}")


def dxt_size(r, pad=False):
    w, h = r["w"], r["h"]
    if pad:
        w, h = (w + 3) // 4 * 4, (h + 3) // 4 * 4
    per = 1.0 if r.get("fmt") in (4, 5) else 0.5  # RGBA32 -> DXT5, RGB24 -> DXT1
    return w * h * per * (4 / 3 if (r.get("mips") or 1) > 1 else 1)


def dxt_ratio(r):
    return BROTLI["DXT5"] if r.get("fmt") in (4, 5) else BROTLI["DXT1"]


menu = [r for r in rows if r["file"] == "sharedassets0.assets"]
res = [r for r in rows if r["file"] == "resources.assets"]
audio = [r for r in rows if r["type"] == "AudioClip"]
base = [r for r in rows if r["file"] in ("globalgamemanagers", "globalgamemanagers.assets", "unity default resources", "unity_builtin_extra", "level0")]
base_raw = sum(r["size"] + r["ext"] for r in base) + 11.6 * MB
base_down = weigh(base, BROTLI) + 11.6 * MB * .4
sized = lambda rs: sum(r["size"] + r["ext"] for r in rs)
menu_noaudio = [r for r in menu if r["type"] != "AudioClip"]

raw, down = sized(menu_noaudio) + sized(res) + sized(audio) + base_raw, weigh(menu_noaudio, BROTLI) + weigh(res, BROTLI) + weigh(audio, BROTLI) + base_down
show("menu + resources + audio + settings", raw, down)
raw -= sized(res); down -= weigh(res, BROTLI)
keep = [r for r in res if r["type"] != "Shader"]
show("WorldWarmup emptied (all of resources.assets taken as out)", raw, down)
raw -= sized(audio); down -= weigh(audio, BROTLI)
show("audio out", raw, down)
pics = [r for r in menu_noaudio if r["type"] == "Texture2D" and r.get("fmt") in RAW]
even = [r for r in pics if r["w"] % 4 == 0 and r["h"] % 4 == 0]
odd = [r for r in pics if r not in even]
print(f"  uncompressed pictures in the menu: {len(pics)}, {sized(pics) / MB:.1f} MB; multiples of 4: {len(even)}, {sized(even) / MB:.1f}; others: {len(odd)}, {sized(odd) / MB:.1f}")
raw += sum(dxt_size(r) for r in even) - sized(even)
down += sum(dxt_size(r) * dxt_ratio(r) for r in even) - weigh(even, BROTLI)
show("multiples of 4 compressed", raw, down)
raw += sum(dxt_size(r, True) for r in odd) - sized(odd)
down += sum(dxt_size(r, True) * dxt_ratio(r) for r in odd) - weigh(odd, BROTLI)
show("the rest padded and compressed", raw, down)
chap = [r for r in pics if r["name"].startswith("LT_ch")]
pad_of = lambda r: dxt_size(r, not (r["w"] % 4 == 0 and r["h"] % 4 == 0))
raw -= sum(pad_of(r) for r in chap); down -= sum(pad_of(r) * dxt_ratio(r) for r in chap)
show("chapter lettering out", raw, down)
maps = [r for r in pics if r["name"].startswith("UI_Map")]
raw -= sum(pad_of(r) for r in maps); down -= sum(pad_of(r) * dxt_ratio(r) for r in maps)
show("map pictures out", raw, down)
print(f"the same pictures as they are today, chapter lettering: raw {sized(chap) / MB:.1f}, download {weigh(chap, BROTLI) * CAL / MB:.1f}; compressed: raw {sum(pad_of(r) for r in chap) / MB:.1f}, download {sum(pad_of(r) * dxt_ratio(r) for r in chap) * CAL / MB:.1f}")
print("wasm + framework 11.3 on top of every line")
