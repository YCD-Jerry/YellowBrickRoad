# Across every pack of a split web build: what is stored in more than one pack (by type and name), and what loading a set of scenes
# needs (their own packs plus every shared pack used by any of them, read from WebGroups' manifest).
# usage: uv run --no-project --with UnityPy python -I pack_overlap.py <Builds/WebStep1> <web_split_manifest.txt> [scene,scene,... ...]
import collections, os, re, sys
import UnityPy

UnityPy.config.FALLBACK_UNITY_VERSION = "6000.3.27f1"
MB = 1048576
root, manifest = sys.argv[1], sys.argv[2]
packs = os.path.join(root, "StreamingAssets", "aa", "WebGL")
files = {f: os.path.getsize(os.path.join(packs, f)) for f in os.listdir(packs) if f.endswith(".bundle")}

where = collections.defaultdict(set)
sizes = {}
raw = {}  # a pack's size once unpacked: what it holds in memory while loaded
for f in sorted(files):
    env = UnityPy.load(os.path.join(packs, f))
    total = 0
    for inner in env.file.files.values():
        r = getattr(inner, "reader", inner)
        total += getattr(r, "Length", 0) or len(getattr(r, "bytes", b"") or b"")
    raw[f] = total
    for o in env.objects:
        t = o.type.name
        if t not in ("Texture2D", "Mesh", "AudioClip", "Font", "Shader", "AnimationClip", "Material", "Cubemap"):
            continue
        try:
            d = o.parse_as_dict()
        except Exception:
            continue
        name = d.get("m_Name") or ((d.get("m_ParsedForm") or {}).get("m_Name") if t == "Shader" else "")
        if not name:
            continue
        ext = (d.get("m_StreamData") or {}).get("size", 0) or (d.get("m_Resource") or {}).get("m_Size", 0)
        where[(t, name)].add(f)
        sizes[(t, name)] = max(sizes.get((t, name), 0), o.byte_size + ext)
twice = {k: v for k, v in where.items() if len(v) > 1}
extra = sum(sizes[k] * (len(v) - 1) for k, v in twice.items())
print(f"named objects in more than one pack: {len(twice)}, extra copies {extra / MB:.1f} MB raw")
for k, v in sorted(twice.items(), key=lambda p: -sizes[p[0]] * (len(p[1]) - 1))[:20]:
    print(f"  {sizes[k] / MB:7.2f} x{len(v)}  {k[0]:10s} {k[1]}  in {', '.join(sorted(x.split('_assets_')[0].split('_scenes_')[0] for x in v))}")

# Which packs a set of scenes needs.
used_by = {}
for line in open(manifest, encoding="utf-8"):
    m = re.match(r"(Web_Shared_\w+): .* used by (.+)$", line.strip())
    if m:
        used_by.setdefault(m.group(1).lower(), set()).update(m.group(2).split("+"))


def pack_of(prefix):
    return [f for f in files if f.startswith(prefix + "_")]


always = [f for f in files if f.startswith(("3f6495cc", "localization"))]
for arg in sys.argv[3:]:
    scenes = set(arg.split(","))
    need = set(always)
    for s in scenes:
        need.update(pack_of("web_" + s.lower() + "_scenes"))
    for group, users in used_by.items():
        if users & scenes:
            need.update(pack_of(group + "_assets"))
    print(f"\n{arg}: {len(need)} packs, {sum(files[f] for f in need) / MB:.1f} MB LZ4, {sum(raw[f] for f in need) / MB:.1f} MB unpacked")
    for f in sorted(need, key=lambda f: -files[f]):
        print(f"  {files[f] / MB:7.2f} LZ4 {raw[f] / MB:7.2f} raw  {f.split('_assets_')[0].split('_scenes_')[0]}")
