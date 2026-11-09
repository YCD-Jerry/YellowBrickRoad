# Read-only: list every object in a web build's data with its real size and format, in the same shape as
# dump_build.py, so the same scripts can read it. Takes the uncompressed Library/Bee/artifacts/WebGL/webgl.data,
# or a Brotli .data.unityweb / .data.br (needs brotli, and memory for both).
# usage: uv run --no-project --with UnityPy --with brotli python -I dump_web.py OUT/web_objects.json <data file>
import collections, json, sys
import UnityPy

UnityPy.config.FALLBACK_UNITY_VERSION = "6000.3.27f1"
out_path, data = sys.argv[1], sys.argv[2]
if data.endswith((".unityweb", ".br")):
    import brotli
    data = brotli.decompress(open(data, "rb").read())
env = UnityPy.load(data)
rows = []
for o in env.objects:
    t = o.type.name
    rec = dict(file=getattr(o.assets_file, "name", "?"), type=t, size=o.byte_size, name="", ext=0)
    if t in ("Texture2D", "Mesh", "AudioClip", "Shader", "AnimationClip", "Material", "Font", "TextAsset", "Sprite", "Cubemap", "Texture3D", "Texture2DArray", "RenderTexture", "MonoBehaviour", "NavMeshData"):
        try:
            d = o.parse_as_dict()
            rec["name"] = d.get("m_Name", "")
            if t in ("Texture2D", "Cubemap", "Texture3D", "Texture2DArray"):
                rec.update(fmt=d.get("m_TextureFormat"), w=d.get("m_Width"), h=d.get("m_Height"), mips=d.get("m_MipCount"), read=d.get("m_IsReadable"))
                rec["ext"] = (d.get("m_StreamData") or {}).get("size", 0)
            elif t == "AudioClip":
                rec["ext"] = (d.get("m_Resource") or {}).get("m_Size", 0)
                rec["load"] = d.get("m_LoadType")
            elif t == "Mesh":
                rec["ext"] = (d.get("m_StreamData") or {}).get("size", 0)
        except Exception as e:
            rec["err"] = str(e)[:80]
    rows.append(rec)
json.dump(rows, open(out_path, "w"))
by_file = collections.defaultdict(collections.Counter)
for r in rows:
    by_file[r["file"]][r["type"]] += r["size"] + r["ext"]
for f, k in sorted(by_file.items(), key=lambda x: -sum(x[1].values())):
    print(f"{f:28s} {sum(k.values())/1048576:8.1f} MB  " + ", ".join(f"{a}:{b/1048576:.1f}" for a, b in k.most_common(6)))
print("objects", len(rows), "with errors", sum(1 for r in rows if "err" in r))
