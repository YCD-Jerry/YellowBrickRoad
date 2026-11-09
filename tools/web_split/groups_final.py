# Final grouping table for docs/WEB_PACKAGING.md (reuses groups_real's size model through exec of its top half).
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
core = (closure["World"] - boot) - audio
content = ["Ch0", "T1", "T2", "T3", "T4", "T5", "Ch6", "Ch7", "Ch8"]
groups = collections.defaultdict(set)
groups["boot"] = set(boot); groups["core"] = set(core)
for p in audio - boot:
    m = re.search(r"/Audio/(Ch\d)/", p); groups["audio_" + (m.group(1).lower() if m else "other")].add(p)
taken = boot | core | audio
for sg, v in sigs.items():
    who = tuple(k for k in sg.split("+") if k in content)
    for p in v:
        if p in taken or not who: continue
        if len(who) == 1: g = "only_" + who[0]
        elif "/Art/Characters/" in p or "/Art/Props/" in p or "Graybox/Ch4_CowardlyLion" in p: g = "companions+props"
        elif set(who) == {"Ch6", "Ch8"}: g = "city"
        elif set(who) == {"Ch7", "Ch8"}: g = "waste"
        elif set(who) == {"Ch0", "Ch8"}: g = "farmhome"
        elif set(who) == {"Ch0", "T1"}: g = "kansas_t1"
        elif set(who) == {"T1", "T2"}: g = "meadow"
        elif "Ch6" in who and "Ch7" in who: g = "late_shared"
        elif any(x in who for x in ("T1", "T2", "T3", "T4", "T5")): g = "forest"
        else: g = "late_shared"
        groups[g].add(p)
def u(*gs):
    r = set()
    for g in gs: r |= groups.get(g, set())
    return r
print("| group | windows fmt | web as-is | web compressed | files |")
for g, v in sorted(groups.items(), key=lambda kv: -tot(kv[1])[1]):
    a, b, c = tot(v); print(f"{g:18s} {a:7.1f} {b:7.1f} {c:7.1f} {len(v):5d}")
# who needs which group, derived from the references, not by hand
owner = {}
for g, v in groups.items():
    for p in v: owner[p] = g
print("\nentry -> groups (derived): web as-is / compressed")
seen = set(groups["boot"])
walk = ["Ch0", "T1", "T2", "T3", "T4", "T5", "Ch6", "Ch7", "Ch8"]
cum = cumc = 0
got = set(["boot"])
for k in walk:
    need = {owner[p] for p in closure[k] if p in owner} - {"boot"}
    need.add("core")
    aud = "audio_" + ("ch" + k[-1])
    if aud in groups: need.add(aud)
    a = tot(u(*need))
    new = need - got
    n = tot(u(*new)); got |= need
    cum += n[1]; cumc += n[2]
    print(f"{k:4s} bundles {a[1]:7.1f}/{a[2]:7.1f}  new for a player walking in order {n[1]:7.1f}/{n[2]:7.1f}  cumul {cum:7.1f}/{cumc:7.1f}  {sorted(need)}")
print("\nseam pairs: bundles of both sides plus core (memory holds whole bundle), as-is/compressed")
def b(k):
    need = {owner[p] for p in closure[k] if p in owner} - {"boot"}; need.add("core")
    aud = "audio_ch" + k[-1]
    if aud in groups: need.add(aud)
    return need
for x, y in [("T1", "T2"), ("T2", "T3"), ("T3", "T4"), ("T4", "T5")]:
    a = tot(u(*(b(x) | b(y)))); print(x, y, round(a[1], 1), round(a[2], 1))
for k in ("Ch6", "Ch7", "Ch8", "Ch0"):
    a = tot(u(*b(k))); print(k, round(a[1], 1), round(a[2], 1))
print("\nboot compressed", [round(x, 1) for x in tot(groups["boot"])])
print("boot without chapter lettering (LT_ch_*) moved out: as-is", round(tot(groups["boot"] - {p for p in boot if "LT_ch_" in p})[1], 1), "compressed", round(tot(groups["boot"] - {p for p in boot if "LT_ch_" in p})[2], 1))
print("LT_ch set", [round(x, 1) for x in tot({p for p in boot if "LT_ch_" in p})])
print("MapStop+backdrop", [round(x, 1) for x in tot({p for p in boot if "UI_MapStop" in p or "UI_MapBackdrop" in p})])
print("fonts", [round(x, 1) for x in tot({p for p in boot if p.endswith((".ttf", ".otf"))})])
# Top big web textures that a web-only cap could reach (already 4096+ on web)
rows = []
for p in allp:
    if p.lower().endswith((".png", ".jpg", ".tga")) and S[p][1] > 15 * MB:
        rows.append((round(S[p][1] / MB, 1), p.split("/")[-1], owner.get(p)))
print("biggest web textures", sorted(rows, reverse=True)[:18])
