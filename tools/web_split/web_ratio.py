# How much does each kind of content really shrink on the road to the player? The web data file goes raw -> LZ4
# (data.unity3d inside webgl.data) -> Brotli (the .data.unityweb); a pack goes raw -> LZ4 and no further. Takes an even
# sample of each kind from the uncompressed webgl.data. Also prints the vertex layout of a few meshes and the shaders' names.
# usage: uv run --no-project --with UnityPy --with lz4 --with brotli python -I web_ratio.py <webgl.data> [MB per kind] [brotli quality]
import collections, json, sys
import UnityPy, brotli, lz4.block

UnityPy.config.FALLBACK_UNITY_VERSION = "6000.3.27f1"
path = sys.argv[1]
cap = int(sys.argv[2]) * 1048576 if len(sys.argv) > 2 else 48 * 1048576
quality = int(sys.argv[3]) if len(sys.argv) > 3 else 9
MB = 1048576
CHUNK = 131072
RAW = {3, 4, 5}
env = UnityPy.load(path)
kinds = collections.defaultdict(list)
names = []
for o in env.objects:
    t = o.type.name
    if t == "Texture2D":
        d = o.parse_as_dict()
        name, fmt = d.get("m_Name", ""), d.get("m_TextureFormat")
        if fmt in RAW:
            k = "raw " + (name[:3] if name.startswith(("LT_", "UI_", "N")) else "other")
        elif fmt == 10:
            k = "DXT1"
        elif fmt == 12:
            k = "DXT5"
        else:
            continue
        kinds[k].append(o)
    elif t in ("Mesh", "Font", "Shader"):
        kinds[t].append(o)
        if t == "Shader" and o.byte_size > 100000:
            d = o.parse_as_dict()
            parsed = d.get("m_ParsedForm") or {}
            names.append((round(o.byte_size / MB, 2), parsed.get("m_Name") or d.get("m_Name"), o.assets_file.name, len(parsed.get("m_SubShaders") or [])))
        if t == "Mesh" and o.byte_size > 8 * MB:
            d = o.parse_as_dict()
            vd = d.get("m_VertexData") or {}
            ch = [(c.get("format"), c.get("dimension")) if c.get("dimension") else None for c in vd.get("m_Channels") or []]
            print("mesh", d.get("m_Name"), round(o.byte_size / MB, 1), "verts", vd.get("m_VertexCount"), "data", len(vd.get("m_DataSize") or b""), "index", len(d.get("m_IndexBuffer") or b""), "fmt", d.get("m_IndexFormat"), "channels", [c for c in ch if c], "readable", d.get("m_IsReadable"), "compressed", d.get("m_MeshCompression"))


def lz4_chunks(data):
    return b"".join(lz4.block.compress(data[i:i + CHUNK], mode="high_compression", store_size=False) for i in range(0, len(data), CHUNK))


print("\nshaders over 0.1 MB:", sorted(names, reverse=True))
print(f"\nkind            total MB  sample MB   lz4/raw  brotli-q{quality}(lz4)/raw  brotli-q{quality}(raw)/raw")
for k in sorted(kinds, key=lambda x: -sum(o.byte_size for o in kinds[x])):
    objs = kinds[k]
    total = sum(o.byte_size for o in objs)
    ordered = sorted(objs, key=lambda o: o.byte_size)
    step = max(1, int(total / cap))
    picked = ordered[::step]
    blob = b"".join(o.get_raw_data() for o in picked)
    if not blob:
        continue
    lz = lz4_chunks(blob)
    a = brotli.compress(lz, quality=quality, lgwin=24)
    b = brotli.compress(blob, quality=quality, lgwin=24)
    print(f"{k:14s} {total/MB:9.1f} {len(blob)/MB:10.1f} {len(lz)/len(blob):9.3f} {len(a)/len(blob):18.3f} {len(b)/len(blob):18.3f}", flush=True)
# The whole data file as Brotli sees it, as a check on the quality used here against the real ratio.
for name, sf in env.files.items():
    pass
