# Join real Windows object sizes to the reference signatures, and size a proposed split.
# Windows column: measured textures/audio/fonts by name; meshes = fbx size * k (k from measured totals).
# Web column: same, but textures above the web import size scaled down (no web override exists today).
import json, os, sys, re, collections, struct
os.chdir(r"D:\GameDev\YellowBrickRoad")
P = sys.argv[1]
MB = 1048576.0
sigs = json.load(open(P + "/sigs.json"))
objs = json.load(open(P + "/build_objects.json"))
tex = {}; aud = {}; font = {}
for r in objs:
    s = r["size"] + r["ext"]
    if r["type"] == "Texture2D" and r["name"]: tex[r["name"]] = r
    if r["type"] == "AudioClip" and r["name"]: aud[r["name"]] = s
    if r["type"] == "Font" and r["name"]: font[r["name"]] = s
mesh_real = sum(r["size"] + r["ext"] for r in objs if r["type"] == "Mesh")
anim_real = sum(r["size"] + r["ext"] for r in objs if r["type"] == "AnimationClip")
allp = set()
for v in sigs.values(): allp.update(v)
fbx_total = sum(os.path.getsize(p) for p in allp if p.lower().endswith((".fbx", ".obj", ".glb")) and os.path.isfile(p))
ast_total = sum(os.path.getsize(p) for p in allp if p.endswith(".asset") and os.path.isfile(p))
# meshes live in fbx and in .asset; apportion measured mesh total by source size
k_mesh = mesh_real / max(1, fbx_total + ast_total * .5)
print(f"mesh real {mesh_real/MB:.0f} MB; fbx {fbx_total/MB:.0f}; .asset {ast_total/MB:.0f}; k {k_mesh:.3f}")
plat_rx = re.compile(r"buildTarget: (\w+)\s*\n\s*maxTextureSize: (\d+)\s*\n\s*resizeAlgorithm: \d+\s*\n\s*textureFormat: (-?\d+)\s*\n\s*textureCompression: (\d+)\s*\n\s*compressionQuality: \d+\s*\n\s*crunchedCompression: (\d)\s*\n\s*allowsAlphaSplitting: \d\s*\n\s*overridden: (\d)")
def web_max(p):
    try: t = open(p + ".meta", encoding="utf-8", errors="ignore").read()
    except OSError: return None
    d = {b: (int(m), o) for b, m, f, c, cr, o in plat_rx.findall(t)}
    if d.get("WebGL", (0, "0"))[1] == "1": return d["WebGL"][0]
    return d.get("DefaultTexturePlatform", (8192, "0"))[0]
miss = 0
def sizes(p):
    """(windows, web, web_compressed) bytes"""
    global miss
    if not os.path.isfile(p): return (0, 0, 0)
    e = os.path.splitext(p)[1].lower(); stem = os.path.splitext(os.path.basename(p))[0]; s = os.path.getsize(p)
    if e in (".png", ".jpg", ".jpeg", ".tga", ".psd", ".exr", ".tif"):
        r = tex.get(stem)
        if not r:
            miss += 1
            return (0, 0, 0)
        w = r["size"] + r["ext"]; web = w
        mx = web_max(p) or 8192
        W, H = r.get("w") or 0, r.get("h") or 0
        while max(W, H) > mx and max(W, H) > 0:
            W //= 2; H //= 2; web /= 4
        # "compressed": any RGBA32 at 1 B/px with its mips (BC7), for the web-only override we propose
        comp = web
        if r.get("fmt") == 4:
            comp = web / 4
        return (w, web, comp)
    if e in (".ogg", ".wav", ".mp3"):
        v = aud.get(stem, s * .54); return (v, v, v)
    if e in (".ttf", ".otf"):
        v = font.get(stem, 0); return (v, v, v)
    if e in (".fbx", ".obj", ".glb"):
        v = s * k_mesh; return (v, v, v)
    if e == ".asset":
        v = s * .5 * k_mesh; return (v, v, v)
    if e == ".unity":
        v = s / 5; return (v, v, v)
    if e in (".anim", ".controller", ".prefab", ".mat"):
        v = s / 12; return (v, v, v)
    if e in (".cs", ".shader", ".shadergraph", ".shadersubgraph", ".hlsl", ".cginc"): return (0, 0, 0)
    return (s, s, s)
S = {p: sizes(p) for p in allp}
print("textures not matched by name", miss)
def tot(paths): return tuple(sum(S[p][i] for p in paths) / MB for i in range(3))
keys = ["MainMenu", "Ch0", "World", "T1", "T2", "T3", "T4", "T5", "Ch6", "Ch7", "Ch8"]
closure = {k: set() for k in keys}
for sg, v in sigs.items():
    for k in sg.split("+"):
        closure[k].update(v)
print("\n== closure (Windows measured-ish / web same settings / web lettering compressed)")
for k in keys:
    print(f"{k:9s} {tot(closure[k])[0]:7.1f} {tot(closure[k])[1]:7.1f} {tot(closure[k])[2]:7.1f}")
def is_audio(p): return p.lower().endswith((".ogg", ".wav", ".mp3"))
# --- proposed groups. Order matters: first rule that matches takes the asset.
boot = closure["MainMenu"]
audio = {p for p in allp if is_audio(p)}
core = (closure["World"] - boot) - audio
def audio_group(p):
    m = re.search(r"/Audio/(Ch\d)/", p)
    return f"audio_{m.group(1).lower()}" if m else "audio_other"
groups = collections.defaultdict(set)
groups["boot(data)"] = set(boot)
groups["core"] = set(core)
for p in audio - boot:
    groups[audio_group(p)].add(p)
taken = boot | core | audio
content = ["Ch0", "T1", "T2", "T3", "T4", "T5", "Ch6", "Ch7", "Ch8"]
for sg, v in sigs.items():
    who = tuple(k for k in sg.split("+") if k in content)
    rest = [p for p in v if p not in taken]
    if not rest or not who: continue
    if len(who) == 1: g = f"only_{who[0]}"
    elif set(who) == {"Ch6", "Ch8"}: g = "city(Ch6+Ch8)"
    elif set(who) == {"Ch7", "Ch8"}: g = "waste(Ch7+Ch8)"
    elif set(who) == {"Ch0", "Ch8"}: g = "farmhome(Ch0+Ch8)"
    elif set(who) == {"Ch0", "T1"}: g = "kansas_t1(Ch0+T1)"
    elif set(who) == {"T1", "T2"}: g = "meadow(T1+T2)"
    elif set(who) <= {"T1", "T2", "T3", "T4", "T5", "Ch6", "Ch7", "Ch8", "Ch0"} and len(who) >= 3 and any(x in who for x in ("T1","T2","T3","T4","T5")): g = "land_shared(>=3 incl tiles)"
    elif set(who) >= {"Ch6", "Ch7"} or set(who) == {"Ch0", "Ch6", "Ch8"} or set(who) == {"Ch0", "Ch7", "Ch8"}: g = "late_shared(Ch6/7/8)"
    else: g = "other_pairs:" + "+".join(who)
    groups[g].update(rest)
print("\n== proposed groups (MB: Windows-format / web as is / web with lettering+UI compressed); files")
order = sorted(groups.items(), key=lambda kv: -tot(kv[1])[1])
for g, v in order:
    a, b, c = tot(v)
    print(f"{g:34s} {a:7.1f} {b:7.1f} {c:7.1f}  {len(v):5d}")
print("sum", [round(sum(tot(v)[i] for v in groups.values()), 1) for i in range(3)])
print("\n== details")
for g in sorted(groups):
    if g.startswith("other_pairs") or g in ("land_shared(>=3 incl tiles)", "late_shared(Ch6/7/8)", "farmhome(Ch0+Ch8)", "core"):
        v = groups[g]
        items = sorted(((S[p][1], p) for p in v), reverse=True)[:8]
        print(g, [(round(s / MB, 1), p.split("/")[-1]) for s, p in items if s > 200000])
# what each entry point must download, and bundles live in memory
need = {
    "Ch0(prologue)": ["core", "only_Ch0", "farmhome(Ch0+Ch8)", "kansas_t1(Ch0+T1)", "land_shared(>=3 incl tiles)", "audio_ch0"],
    "T1": ["core", "only_T1", "kansas_t1(Ch0+T1)", "meadow(T1+T2)", "land_shared(>=3 incl tiles)", "audio_ch1"],
    "T2": ["core", "only_T2", "meadow(T1+T2)", "land_shared(>=3 incl tiles)", "audio_ch2"],
    "T3": ["core", "only_T3", "land_shared(>=3 incl tiles)", "audio_ch3"],
    "T4": ["core", "only_T4", "land_shared(>=3 incl tiles)", "audio_ch4"],
    "T5": ["core", "only_T5", "land_shared(>=3 incl tiles)", "audio_ch5"],
    "Ch6": ["core", "only_Ch6", "city(Ch6+Ch8)", "land_shared(>=3 incl tiles)", "late_shared(Ch6/7/8)", "audio_ch6"],
    "Ch7": ["core", "only_Ch7", "waste(Ch7+Ch8)", "late_shared(Ch6/7/8)", "audio_ch7"],
    "Ch8": ["core", "only_Ch8", "city(Ch6+Ch8)", "waste(Ch7+Ch8)", "land_shared(>=3 incl tiles)", "late_shared(Ch6/7/8)", "audio_ch8"],
}
print("\n== per entry: bundles needed; actual closure check (reach minus boot)")
for k, gs in need.items():
    u = set().union(*(groups.get(g, set()) for g in gs))
    key = k.split("(")[0]
    c = closure[key] - boot
    missing = c - u - audio
    print(f"{k:16s} group-sum web {tot(u)[1]:7.1f} / compressed {tot(u)[2]:7.1f}; needed by refs {tot(c-audio)[1]:7.1f}; refs not covered by these groups {tot(missing)[1]:6.1f} MB ({len(missing)} files)")
# Ordinary-player cumulative + peak pairs in memory
print("\n== seam pairs (web, loaded together, groups union without double count, as-is / compressed)")
for a, b in [("T1", "T2"), ("T2", "T3"), ("T3", "T4"), ("T4", "T5")]:
    u = (closure["World"] | closure[a] | closure[b]) - audio
    print(a, b, [round(x, 1) for x in tot(u)])
print("\n== web boot detail, by kind")
kinds = collections.Counter();
for p in boot:
    e = os.path.splitext(p)[1].lower(); kinds[e] += S[p][1]
print({k: round(v / MB, 1) for k, v in kinds.most_common(8)})
print("boot lettering by family (windows real):")
fam = collections.Counter()
for p in boot:
    b = os.path.basename(p)
    fam[re.sub(r"_\d.*$", "", b)[:14]] += S[p][0]
print({k: round(v / MB, 1) for k, v in fam.most_common(14)})
print("total unique (web as is)", round(tot(allp)[1], 1), "compressed", round(tot(allp)[2], 1), "windows", round(tot(allp)[0], 1))
