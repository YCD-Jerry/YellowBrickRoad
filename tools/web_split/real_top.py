import json, sys, collections, re
o = json.load(open(sys.argv[1]))
MB = 1048576
def S(r): return r["size"] + r["ext"]
FMT = {3:"RGB24",4:"RGBA32",5:"ARGB32",10:"DXT1",12:"DXT5",25:"BC7",24:"BC6H",28:"DXT1Crunched",29:"DXT5Crunched",7:"RGB565",2:"ARGB4444",1:"Alpha8",9:"R16",62:"RG16",63:"R8",17:"RGBAHalf",20:"RGBAFloat"}
for f in ["sharedassets0.assets","resources.assets","sharedassets1.assets"]:
    rows = [r for r in o if r["file"] == f and r["type"] == "Texture2D"]
    print("=====", f, "textures", len(rows), f"{sum(S(r) for r in rows)/MB:.1f} MB")
    c = collections.Counter(); n = collections.Counter()
    for r in rows:
        k = FMT.get(r.get("fmt"), r.get("fmt")); c[k] += S(r); n[k] += 1
    print("  by format:", [(k, n[k], round(v/MB,1)) for k, v in c.most_common()])
    fam = collections.Counter(); fn = collections.Counter()
    for r in rows:
        name = r["name"]; g = re.sub(r"[_\-]?\d+.*$","",name)
        g = "/".join(name.split("_")[:2]); fam[g] += S(r); fn[g] += 1
    print("  families:", [(k, fn[k], round(v/MB,1)) for k, v in fam.most_common(24)])
    for r in sorted(rows, key=S, reverse=True)[:30]:
        print(f"   {S(r)/MB:7.2f} {r['name']:46s} {r.get('w')}x{r.get('h')} {FMT.get(r.get('fmt'),r.get('fmt'))} mips={r.get('mips')}")
print("===== all files: texture formats")
c = collections.Counter(); n = collections.Counter()
for r in o:
    if r["type"] == "Texture2D":
        k = FMT.get(r.get("fmt"), r.get("fmt")); c[k] += S(r); n[k] += 1
print([(k, n[k], round(v/MB,1)) for k, v in c.most_common()])
print("===== audio")
aud = [r for r in o if r["type"]=="AudioClip"]
print(len(aud), round(sum(S(r) for r in aud)/MB,1), collections.Counter(r.get("load") for r in aud))
print("===== meshes top")
for r in sorted((r for r in o if r["type"]=="Mesh"), key=S, reverse=True)[:25]:
    print(f"   {S(r)/MB:7.2f} {r['name']:50s} {r['file']}")
print("===== shaders by file (MB)")
c = collections.Counter()
for r in o:
    if r["type"] == "Shader": c[r["file"]] += S(r)
print([(k, round(v/MB,1)) for k, v in c.most_common()])
big = sorted((r for r in o if r["type"]=="Shader"), key=S, reverse=True)[:10]
print([(r["name"], round(S(r)/MB,2), r["file"]) for r in big])
print("===== fonts")
print([(r["name"], round(S(r)/MB,1), r["file"]) for r in o if r["type"]=="Font"])
print("errors", sum(1 for r in o if "err" in r))
