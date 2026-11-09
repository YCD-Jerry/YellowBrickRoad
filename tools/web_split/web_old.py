# Read the old (2026-10-27) web build's data file: which texture formats did the WEB target use?
import sys, json, collections, io, re, os
import brotli, UnityPy
p = r"D:\GameDev\YellowBrickRoad\Builds\Web\Build\0805892ab93d4e6e53b7c8839862e245.data.unityweb"
raw = open(p, "rb").read()
d = brotli.decompress(raw)
print("data: compressed", len(raw) / 1048576, "uncompressed", len(d) / 1048576, "ratio", len(raw) / len(d))
open(sys.argv[1] + "/old_web.data", "wb").write(d)
env = UnityPy.load(sys.argv[1] + "/old_web.data")
FMT = {3:"RGB24",4:"RGBA32",5:"ARGB32",10:"DXT1",12:"DXT5",25:"BC7",28:"DXT1Crunched",29:"DXT5Crunched",1:"Alpha8",48:"ASTC4",54:"ASTC12"}
c = collections.Counter(); n = collections.Counter(); ex = {}
tot = collections.Counter()
for o in env.objects:
    t = o.type.name
    tot[t] += o.byte_size
    if t == "Texture2D":
        dd = o.parse_as_dict() if hasattr(o, "parse_as_dict") else o.read_typetree()
        f = dd.get("m_TextureFormat"); sd = dd.get("m_StreamData") or {}
        sz = o.byte_size + sd.get("size", 0)
        k = FMT.get(f, f); c[k] += sz; n[k] += 1
        name = dd.get("m_Name", "")
        if name.startswith(("LT_", "UI_Map", "UI_Logo", "T_Tree", "N_")) and len(ex) < 400:
            ex[name] = (k, dd.get("m_Width"), dd.get("m_Height"), dd.get("m_MipCount"), round(sz / 1048576, 2))
print("web texture formats", [(k, n[k], round(v / 1048576, 1)) for k, v in c.most_common()])
print("types top", [(k, round(v / 1048576, 1)) for k, v in tot.most_common(8)])
for k in sorted(ex)[:14]:
    print(k, ex[k])
print("T_Tree", {k: v for k, v in ex.items() if k.startswith("T_Tree")})
print("UI", {k: v for k, v in ex.items() if k.startswith("UI_")})
