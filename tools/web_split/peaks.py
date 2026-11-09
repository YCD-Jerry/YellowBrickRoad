import json, os, sys, re, collections
src = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "groups_real.py"), encoding="utf-8").read().split('print("\\n== closure')[0]
exec(src)
keys = ["MainMenu", "Ch0", "World", "T1", "T2", "T3", "T4", "T5", "Ch6", "Ch7", "Ch8"]
closure = {k: set() for k in keys}
for sg, v in sigs.items():
    for k in sg.split("+"):
        closure[k].update(v)
boot = closure["MainMenu"]; audio = {p for p in allp if p.lower().endswith((".ogg", ".wav", ".mp3"))}; core = closure["World"] - boot - audio
def n(*ks):
    u = set()
    for k in ks: u |= closure[k]
    return round(tot(u - boot - audio - core)[1], 1)
for c in [("T1","T2","T3"),("T2","T3"),("T1","T2","T3","T4"),("T2","T3","T4"),("T3","T4"),("T3","T4","T5"),("T4","T5")]:
    print(c, n(*c))
print("windows res set", round(tot(closure["World"] | closure["T1"])[1], 1), "T1+World-net-of-boot", round(tot((closure["World"] | closure["T1"]) - boot - audio)[1], 1))
print("Ch7 bundle if nothing else addressable (closure, as-is/compressed)", [round(x, 1) for x in tot(closure["Ch7"])])
print("Ch0 closure", [round(x, 1) for x in tot(closure["Ch0"])], "T4 closure", [round(x,1) for x in tot(closure["T4"])])
# Top RGBA32 outside boot
rg = sorted(((S[p][1] / MB, p.split("/")[-1]) for p in allp if (tex.get(os.path.splitext(os.path.basename(p))[0]) or {}).get("fmt") == 4 and p not in boot), reverse=True)
print("RGBA32 outside boot:", len(rg), round(sum(x for x, _ in rg), 1), [(round(a, 1), b) for a, b in rg[:10]])
rb = [p for p in boot if (tex.get(os.path.splitext(os.path.basename(p))[0]) or {}).get("fmt") == 4]
print("RGBA32 in boot:", len(rb), round(sum(S[p][1] for p in rb) / MB, 1))
