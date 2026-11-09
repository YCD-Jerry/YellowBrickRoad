import json, os, sys, re, collections
src = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "groups_real.py"), encoding="utf-8").read().split('print("\\n== closure')[0]
exec(src)
keys = ["MainMenu", "Ch0", "World", "T1", "T2", "T3", "T4", "T5", "Ch6", "Ch7", "Ch8"]
closure = {k: set() for k in keys}
for sg, v in sigs.items():
    for k in sg.split("+"):
        closure[k].update(v)
boot = closure["MainMenu"]
audio = {p for p in allp if p.lower().endswith((".ogg", ".wav", ".mp3"))}
core = closure["World"] - boot - audio
print("boot", [round(x,1) for x in tot(boot)], "core(no audio)", [round(x,1) for x in tot(core)], "audio", [round(x,1) for x in tot(audio)])
got = set(boot) | core
for k in ["Ch0", "T1", "T2", "T3", "T4", "T5", "Ch6", "Ch7", "Ch8"]:
    need = closure[k] - boot - audio - core
    new = need - got
    got |= need
    print(f"{k:4s} refs net {tot(need)[1]:7.1f} /{tot(need)[2]:7.1f} walking-order new {tot(new)[1]:7.1f}")
print("unique total excl boot,audio", round(tot(got - boot)[1], 1))
for a, b in [("T1", "T2"), ("T2", "T3"), ("T3", "T4"), ("T4", "T5")]:
    u = (closure[a] | closure[b]) - boot - audio - core
    print("pair", a, b, round(tot(u)[1], 1))
# Signature table, real sizes (web as is), exact signatures
rows = []
for sg, v in sigs.items():
    who = tuple(k for k in sg.split("+") if k not in ("MainMenu", "World"))
    if "MainMenu" in sg.split("+") or "World" in sg.split("+"): continue
    rest = [p for p in v if p not in audio]
    rows.append((tot(rest)[1], sg, len(rest)))
big = [r for r in sorted(rows, reverse=True) if r[0] >= 2]
print("signatures >=2 MB:", len(big), "; below:", len(rows) - len(big), round(sum(r[0] for r in rows if r[0] < 2), 1), "MB")
for s, g, n in big: print(f"{s:7.1f} {g} ({n})")
# Ch6+Ch8 detail: citizens vs city; Ch0+Ch8 detail
cit = [p for p in sigs.get("Ch6+Ch8", []) if "/Characters/" in p or "Citizen" in p or "M_" in p.split("/")[-1][:2]]
print("Ch6+Ch8 citizens", round(tot(cit)[1], 1), len(cit), "of", round(tot(sigs.get("Ch6+Ch8", []))[1], 1))
c8 = collections.Counter()
for p in sigs.get("Ch6+Ch8", []):
    c8["/".join(p.split("/")[3:6])] += S[p][1]
print({k: round(v / MB, 1) for k, v in c8.most_common(10)})
c0 = collections.Counter()
for p in sigs.get("Ch0+Ch8", []):
    c0["/".join(p.split("/")[3:5])] += S[p][1]
print("Ch0+Ch8", {k: round(v / MB, 1) for k, v in c0.most_common(8)})
print("only Ch0 top", sorted(((round(S[p][1] / MB, 1), p.split("/")[-1]) for p in sigs.get("Ch0", [])), reverse=True)[:6])
# textures format by importer compression
rows = collections.Counter();
FMT = {3:"RGB24",4:"RGBA32",10:"DXT1",12:"DXT5",1:"Alpha8"}
for p in allp:
    if p.lower().endswith((".png", ".jpg", ".tga")) and os.path.exists(p + ".meta"):
        t = open(p + ".meta", encoding="utf-8", errors="ignore").read()
        m = plat_rx.findall(t)
        d = {b: (f, c, o) for b, _, f, c, _, o in m}
        r = tex.get(os.path.splitext(os.path.basename(p))[0])
        if r:
            ty = re.search(r"textureType: (\d+)", t)
            rows[(d.get("DefaultTexturePlatform", ("?", "?", "?"))[1], ty.group(1) if ty else "?", FMT.get(r.get("fmt"), r.get("fmt")))] += 1
print("default tc, textureType, real format -> count")
for k, v in sorted(rows.items(), key=lambda x: -x[1])[:16]: print(k, v)
# audio clips real
aud_rows = [r for r in objs if r["type"] == "AudioClip"]
print("audio load types", collections.Counter(r.get("load") for r in aud_rows), round(sum(r["ext"] for r in aud_rows) / MB, 1))
