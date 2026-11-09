# Web split survey: walk guid references from each build scene and Resources item, then
# report what each seed reaches, what is shared between chapters, and a first-fit simulation
# of Unity's sharedassetsN layout to compare with the real Windows build. Read only.
import os, re, struct, collections, json, sys
root = r"D:\GameDev\YellowBrickRoad"; os.chdir(root)
MB = 1048576.0
guid2path = {}
for base in ["Assets", "Packages", "Library/PackageCache"]:
    for d, _, fs in os.walk(base):
        for f in fs:
            if f.endswith(".meta"):
                p = os.path.join(d, f)
                try:
                    with open(p, encoding="utf-8", errors="ignore") as h:
                        for line in h:
                            if line.startswith("guid:"):
                                guid2path[line.split()[1]] = p[:-5].replace("\\", "/"); break
                except OSError: pass
rx = re.compile(rb"guid: ([0-9a-f]{32})")
TEXT = {".unity", ".prefab", ".mat", ".controller", ".overridecontroller", ".asset", ".anim", ".playable", ".mixer", ".signal", ".lighting", ".physicmaterial", ".physicsmaterial2d", ".spriteatlas", ".preset", ".shadervariants", ".fontsettings", ".shadergraph", ".shadersubgraph"}
METAREF = {".fbx", ".obj", ".blend", ".glb"}   # externalObjects remap: materials the model pulls in
SKIPREF = re.compile(r"\.(cs|asmdef|hlsl|cginc|uss|uxml|tsv|md|dll)$", re.I)
cache = {}
def refs(p):
    if p in cache: return cache[p]
    out = set()
    e = os.path.splitext(p)[1].lower()
    srcs = []
    if e in TEXT: srcs.append(p)
    if e in METAREF: srcs.append(p + ".meta")
    for s in srcs:
        try:
            with open(s, "rb") as h: b = h.read()
        except OSError: continue
        # skip editor-only font source reference
        for g in set(rx.findall(b)):
            q = guid2path.get(g.decode())
            if q and not SKIPREF.search(q): out.add(q)
    cache[p] = out
    return out
def walk(seeds, stop=frozenset()):
    seen = set(); st = list(seeds)
    while st:
        p = st.pop()
        if p in seen or p in stop: continue
        seen.add(p)
        if os.path.isfile(p):
            st.extend(q for q in refs(p) if q not in seen)
    return seen

def img_size(p, e):
    try:
        with open(p, "rb") as h: b = h.read(30)
        if e == ".png" and b[:8] == b"\x89PNG\r\n\x1a\n":
            return struct.unpack(">II", b[16:24])
        if e == ".tga":
            return struct.unpack("<HH", b[12:16])
        if e in (".jpg", ".jpeg"):
            with open(p, "rb") as h:
                if h.read(2) != b"\xff\xd8": return None
                while True:
                    c = h.read(1)
                    while c and c != b"\xff": c = h.read(1)
                    m = h.read(1)
                    if not m: return None
                    if m[0] in (0xC0, 0xC1, 0xC2):
                        h.read(3); y, x = struct.unpack(">HH", h.read(4)); return x, y
                    n = h.read(2)
                    if len(n) < 2: return None
                    h.seek(struct.unpack(">H", n)[0] - 2, 1)
    except Exception:
        return None
    return None
plat_rx = re.compile(r"buildTarget: (\w+)\s*\n\s*maxTextureSize: (\d+)\s*\n\s*resizeAlgorithm: \d+\s*\n\s*textureFormat: (-?\d+)\s*\n\s*textureCompression: (\d+)\s*\n\s*compressionQuality: \d+\s*\n\s*crunchedCompression: (\d)\s*\n\s*allowsAlphaSplitting: \d\s*\n\s*overridden: (\d)")
def tex_info(p):
    try: t = open(p + ".meta", encoding="utf-8", errors="ignore").read()
    except OSError: return dict(max=8192, mip=True, tc=1, web=None, pc=None)
    m = re.search(r"maxTextureSize: (\d+)", t); mx = int(m.group(1)) if m else 2048
    tc = re.search(r"textureCompression: (\d+)", t); tcv = int(tc.group(1)) if tc else 1
    mip = re.search(r"enableMipMap: (\d)", t)
    info = dict(max=mx, tc=tcv, mip=bool(mip and mip.group(1) == "1"), web=None, pc=None, crunch=False)
    for b, ma, f, c, cr, ov in plat_rx.findall(t):
        if b == "DefaultTexturePlatform":
            info["max"] = int(ma); info["tc"] = int(c); info["crunch"] = cr == "1"
        if b in ("WebGL", "Web") and ov == "1":
            info["web"] = (int(ma), int(c), f, cr == "1")
        if b == "Standalone" and ov == "1":
            info["pc"] = (int(ma), int(c), f, cr == "1")
    return info
def est(p):
    """returns (bytes_pc, bytes_web, kind, note)"""
    if not os.path.isfile(p): return (0, 0, "missing", "")
    e = os.path.splitext(p)[1].lower(); s = os.path.getsize(p)
    if e in (".png", ".jpg", ".jpeg", ".tga", ".psd", ".exr", ".hdr", ".tif", ".tiff"):
        sz = img_size(p, e); w, h = sz if sz else (2048, 2048)
        i = tex_info(p)
        def calc(mx, tc):
            W, H = w, h
            while max(W, H) > mx: W = max(1, W // 2); H = max(1, H // 2)
            bpp = 4.0 if tc == 0 else 1.0   # BC7/DXT5 1 B/px; none 4 B/px
            return W * H * bpp * (1.33 if i["mip"] else 1.0), W, H
        pc = i["pc"] or (i["max"], i["tc"], "", False)
        web = i["web"] or (i["max"], i["tc"], "", False)
        a, W, H = calc(pc[0], pc[1]); b, W2, H2 = calc(web[0], web[1])
        return (a, b, "texture", f"{W}x{H} tc={pc[1]} web={W2}x{H2}{' ovr' if i['web'] else ''}")
    if e in METAREF: return (s * .8, s * .8, "model", "")
    if e in (".wav", ".ogg", ".mp3", ".aif", ".aiff", ".flac"): return (s, s, "audio", "")
    if e == ".unity": return (s / 3, s / 3, "scene", "")
    if e == ".asset": return (s / 2, s / 2, "asset", "")
    if e in (".anim", ".controller", ".prefab", ".mat"): return (s / 4, s / 4, "anim/prefab/mat", "")
    if e in (".ttf", ".otf"): return (s, s, "font", "")
    if e in (".shader", ".shadergraph", ".shadersubgraph", ".cs", ".hlsl", ".cginc"): return (0, 0, "shader", "")
    return (s, s, "other", "")

scenes = [("MainMenu", "Assets/_Project/Scenes/MainMenu.unity"), ("Ch0", "Assets/_Project/Scenes/Ch0_Prologue.unity"),
          ("World", "Assets/_Project/Scenes/World/World.unity"), ("T1", "Assets/_Project/Scenes/World/Ch1_Tile.unity"),
          ("T2", "Assets/_Project/Scenes/World/Ch2_Tile.unity"), ("T3", "Assets/_Project/Scenes/World/Ch3_Tile.unity"),
          ("T4", "Assets/_Project/Scenes/World/Ch4_Tile.unity"), ("T5", "Assets/_Project/Scenes/World/Ch5_Tile.unity"),
          ("Ch6", "Assets/_Project/Scenes/Ch6_EmeraldCity.unity"), ("Ch7", "Assets/_Project/Scenes/Ch7_WickedWitch.unity"),
          ("Ch8", "Assets/_Project/Scenes/Ch8_HomeAgain.unity")]
res = []
for d, _, fs in os.walk("Assets"):
    dd = d.replace("\\", "/")
    if "/Resources" in dd and "/Editor" not in dd:
        for f in fs:
            if not f.endswith(".meta"): res.append(os.path.join(d, f).replace("\\", "/"))
warm = "Assets/_Project/Resources/WorldWarmup.asset"
credits_a = "Assets/_Project/Resources/CreditsAssets.asset"
res_other = [r for r in res if r not in (warm, credits_a)]
settings = ["ProjectSettings/GraphicsSettings.asset", "ProjectSettings/QualitySettings.asset", "ProjectSettings/ProjectSettings.asset", "ProjectSettings/EditorBuildSettings.asset"]
# settings files reference guids (URP assets, preloaded, input actions, localization settings)
def settings_seeds():
    out = set()
    for s in settings:
        try: b = open(s, "rb").read()
        except OSError: continue
        for g in set(rx.findall(b)):
            q = guid2path.get(g.decode())
            if q and not SKIPREF.search(q): out.add(q)
    return out
sset = [p for p in settings_seeds() if p.split("/")[-1] not in () and not any(p.endswith(n[1]) for n in scenes)]
seeds = dict(scenes)
closure = {k: walk([v]) for k, v in seeds.items()}
closure["Res:Warmup"] = walk([warm])
closure["Res:Credits"] = walk([credits_a])
closure["Res:Other"] = walk(res_other)
closure["Settings"] = walk(sset)
E = {}
def size(paths, idx=1):
    tot = 0
    for p in paths:
        if p not in E: E[p] = est(p)
        tot += E[p][idx]
    return tot
def kinds(paths, idx=1):
    c = collections.Counter()
    for p in paths:
        if p not in E: E[p] = est(p)
        c[E[p][2]] += E[p][idx]
    return c
def show(paths, n=25, idx=1, indent="  "):
    items = []
    for p in paths:
        if p not in E: E[p] = est(p)
        items.append((E[p][idx], p, E[p][3]))
    for s, p, note in sorted(items, reverse=True)[:n]:
        if s < 1024: break
        print(f"{indent}{s/MB:7.2f}  {p}  {note}")
def folder_rollup(paths, depth=5, n=14, idx=1, indent="  "):
    c = collections.Counter()
    for p in paths:
        if p not in E: E[p] = est(p)
        c["/".join(p.split("/")[:depth])] += E[p][idx]
    for k, v in c.most_common(n):
        if v < 1024: break
        print(f"{indent}{v/MB:7.1f}  {k}")

print("guids", len(guid2path), "settings seeds", len(sset))
for s in sorted(sset): print("  setting ->", s)
print("\n=== closure per seed (estimate, PC / Web MB) + by kind(web)")
for k, c in closure.items():
    ks = kinds(c)
    print(f"{k:12s} {size(c,0)/MB:8.1f} {size(c,1)/MB:8.1f}  files {len(c):6d}  " + ", ".join(f"{a}:{b/MB:.0f}" for a, b in ks.most_common(5)))

# First-fit simulation of the Windows layout: Resources first (resources.assets), then scenes in order.
print("\n=== first-fit simulation vs real Windows build")
real = {"Res": 307.90 + 17.28, "Settings": 5.89 + 1.06, "MainMenu": 457.49 + 33.56 + .3 + .2, "Ch0": 39.10 + 30.84 + 11.89 + 2.02, "World": .1 + .8, "T1": .1 + 7.2, "T2": 26.40 + 8.94 + 2.86, "T3": 16.83 + 4.79 + 3.40, "T4": 102.42 + 9.04 + 3.87, "T5": 24.46 + 9.84 + 2.81, "Ch6": 234.43 + 83.64 + 4.85, "Ch7": 316.54 + 53.28 + 1.87, "Ch8": 32.66 + 36.01 + 5.07}
assigned = set(); layout = {}
order = [("Settings", closure["Settings"]), ("Res", closure["Res:Warmup"] | closure["Res:Credits"] | closure["Res:Other"])] + [(k, closure[k]) for k, _ in scenes]
for k, c in order:
    new = c - assigned; layout[k] = new; assigned |= c
    print(f"{k:9s} est PC {size(new,0)/MB:8.1f}  real Windows {real.get(k,0):8.1f}  ratio {real.get(k,0)/max(size(new,0)/MB,.01):5.2f}   est web {size(new,1)/MB:8.1f}")

# Web first package as things stand: Settings + Resources + MainMenu + (World, because it must exist to walk the map)
print("\n=== MainMenu closure, biggest")
show(closure["MainMenu"], 40, 1)
print("  --- by folder"); folder_rollup(closure["MainMenu"], 5, 18)
print("\n=== World closure not in MainMenu, biggest")
w = closure["World"] - closure["MainMenu"]
print(f"  {size(w)/MB:.1f} MB"); show(w, 30, 1); print("  --- by folder"); folder_rollup(w, 5, 18)
print("\n=== Warmup closure not in World/MainMenu", )
w2 = closure["Res:Warmup"] - closure["World"] - closure["MainMenu"]
print(f"  {size(w2)/MB:.1f} MB"); folder_rollup(w2, 5, 14); show(w2, 12, 1)
print("  warmup vs T1 overlap", len(closure["Res:Warmup"] & closure["T1"]), "of", len(closure["Res:Warmup"]), "T1", len(closure["T1"]))
print("  warmup not in T1 or World:", f"{size(closure['Res:Warmup']-closure['T1']-closure['World'])/MB:.1f} MB")
print("\n=== Res:Credits"); show(closure["Res:Credits"], 15, 1)
print(f"  total {size(closure['Res:Credits'])/MB:.1f}")
print("\n=== Res:Other"); show(closure["Res:Other"], 12, 1)
print(f"  total {size(closure['Res:Other'])/MB:.1f}")
print("\n=== Settings closure"); show(closure["Settings"], 15, 1); print(f"  total {size(closure['Settings'])/MB:.1f}")

# Audio: who references each clip
print("\n=== audio by referrer")
audio = [p for p in set().union(*closure.values()) if est(p)[2] == "audio"]
print(f"  total audio files {len(audio)} {size(audio)/MB:.1f} MB")
for k in closure:
    a = [p for p in audio if p in closure[k]]
    if a: print(f"  {k:12s} {len(a):4d}  {size(a)/MB:7.1f} MB")

# Signature grouping (chapter content only)
print("\n=== sharing signatures (who reaches each asset), biggest; excludes Res:Warmup, uses scene closures + Credits/Other")
ch_keys = [k for k, _ in scenes]
sig = collections.defaultdict(set)
for p in set().union(*[closure[k] for k in ch_keys]):
    sig[tuple(k for k in ch_keys if p in closure[k])].add(p)
rows = sorted(((size(v), k, v) for k, v in sig.items()), reverse=True)
for s, k, v in rows[:45]:
    print(f"{s/MB:8.1f}  {'+'.join(k)}  ({len(v)} files)")
json.dump({ "+".join(k): sorted(v) for s, k, v in rows }, open(sys.argv[1], "w"), indent=0)

print("\n=== exclusive to each scene")
for k in ch_keys:
    others = set().union(*[closure[o] for o in ch_keys if o != k])
    ex = closure[k] - others
    print(f"{k:9s} exclusive {size(ex)/MB:8.1f} MB ; closure {size(closure[k])/MB:8.1f} MB")

print("\n=== detail of important shared sets")
for label, a, b in [("Ch0 & Ch8", "Ch0", "Ch8"), ("Ch6 & Ch8", "Ch6", "Ch8"), ("Ch6 & Ch7", "Ch6", "Ch7"), ("Ch7 & Ch8", "Ch7", "Ch8"), ("T4 & T5", "T4", "T5"), ("T5 & Ch6", "T5", "Ch6")]:
    i = closure[a] & closure[b]
    print(f"--- {label}: {size(i)/MB:.1f} MB; minus MainMenu&World: {size(i-closure['MainMenu']-closure['World'])/MB:.1f}")
    folder_rollup(i - closure["MainMenu"] - closure["World"], 6, 10, 1, "    ")
    show(i - closure["MainMenu"] - closure["World"], 8, 1, "    ")
print("\n=== per scene biggest non-MainMenu/World")
for k in ch_keys[1:]:
    if k == "World": continue
    x = closure[k] - closure["MainMenu"] - closure["World"]
    print(f"--- {k} net {size(x)/MB:.1f} MB")
    print("   kinds: " + ", ".join(f"{a}:{b/MB:.0f}" for a, b in kinds(x).most_common(6)))
    show(x, 10, 1, "    ")
