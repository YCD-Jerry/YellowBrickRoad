# Is the parser right about formats? Two independent checks, neither trusting the format number alone:
# 1. stored size must equal what that format needs for w, h and mips.
# 2. raw bytes of a mostly transparent lettering image: RGBA32 has alpha at every 4th byte with long runs of 0.
import json, os, sys, collections
import UnityPy
data_dir, objects_json = sys.argv[1], sys.argv[2]
BPP = {1: 8, 3: 24, 4: 32, 5: 32, 10: 4, 12: 8, 25: 8}
NAME = {1: "Alpha8", 3: "RGB24", 4: "RGBA32", 5: "ARGB32", 10: "DXT1", 12: "DXT5", 25: "BC7"}
def expected(w, h, mips, fmt):
    total = 0
    for _ in range(mips):
        if fmt in (10, 12, 25):
            total += max(1, (w + 3) // 4) * max(1, (h + 3) // 4) * (8 if fmt == 10 else 16)
        else:
            total += w * h * BPP[fmt] // 8
        w = max(1, w // 2); h = max(1, h // 2)
    return total
objs = json.load(open(objects_json))
ok = bad = 0; bad_rows = []
for r in objs:
    if r["type"] != "Texture2D" or r.get("fmt") not in BPP or not r.get("w"): continue
    want = expected(r["w"], r["h"], r.get("mips") or 1, r["fmt"])
    got = r["ext"] if r["ext"] else None
    if got is None: continue
    if abs(want - got) <= max(64, want * .01): ok += 1
    else: bad += 1; bad_rows.append((r["name"], NAME[r["fmt"]], r["w"], r["h"], want, got))
print("size matches format:", ok, "mismatch:", bad, bad_rows[:8])
# raw bytes
env = UnityPy.load(os.path.join(data_dir, "sharedassets0.assets"))
res = open(os.path.join(data_dir, "sharedassets0.assets.resS"), "rb")
done = 0
for o in env.objects:
    if o.type.name != "Texture2D": continue
    d = o.parse_as_dict()
    n = d.get("m_Name", "")
    if n not in ("LT_ch_title_2_zh_v3", "UI_MapBackdrop", "UI_MapStop_1"): continue
    sd = d["m_StreamData"]
    res.seek(sd["offset"]); b = res.read(d["m_Width"] * d["m_Height"] * 4)
    a = b[3::4]
    zero = sum(1 for x in a[:2000000] if x == 0) / min(len(a), 2000000)
    full = sum(1 for x in a[:2000000] if x == 255) / min(len(a), 2000000)
    print(n, d["m_Width"], d["m_Height"], "fmt", d["m_TextureFormat"], "mips", d["m_MipCount"], f"alpha byte: 0 {zero:.1%}, 255 {full:.1%}", "stream", sd["size"], "first pixels", b[:12].hex())
    done += 1
