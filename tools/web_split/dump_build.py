# Read-only: list every object in the Windows player's data files with its real size.
import json, os, sys, collections
import UnityPy
data = sys.argv[2] if len(sys.argv) > 2 else r"D:\GameDev\YBR_Release\Builds\Windows\YellowBrickRoad_Data"
out = []
files = ["globalgamemanagers", "globalgamemanagers.assets", "resources.assets"] + [f"sharedassets{i}.assets" for i in range(11)] + [f"level{i}" for i in range(11)]
for f in files:
    p = os.path.join(data, f)
    if not os.path.exists(p):
        continue
    env = UnityPy.load(p)
    n = 0
    for sf_name, sf in env.files.items():
        objs = getattr(sf, "objects", None)
        if objs is None:
            continue
        for pid, o in objs.items():
            t = o.type.name
            rec = dict(file=f, type=t, size=o.byte_size, name="", ext=0)
            if t in ("Texture2D", "Mesh", "AudioClip", "Shader", "AnimationClip", "Material", "Font", "TextAsset", "Sprite", "Cubemap", "Texture3D", "Texture2DArray", "RenderTexture", "MonoBehaviour", "NavMeshData"):
                try:
                    d = o.parse_as_dict() if hasattr(o, "parse_as_dict") else o.read_typetree()
                    rec["name"] = d.get("m_Name", "")
                    if t in ("Texture2D", "Cubemap", "Texture3D", "Texture2DArray"):
                        rec.update(fmt=d.get("m_TextureFormat"), w=d.get("m_Width"), h=d.get("m_Height"), mips=d.get("m_MipCount"), read=d.get("m_IsReadable"))
                        sd = d.get("m_StreamData") or {}
                        rec["ext"] = sd.get("size", 0)
                    elif t == "AudioClip":
                        res = d.get("m_Resource") or {}
                        rec["ext"] = res.get("m_Size", 0)
                        rec["load"] = d.get("m_LoadType")
                    elif t == "Mesh":
                        sd = d.get("m_StreamData") or {}
                        rec["ext"] = sd.get("size", 0)
                except Exception as e:
                    rec["err"] = str(e)[:80]
            out.append(rec)
            n += 1
    print(f, n, flush=True)
json.dump(out, open(sys.argv[1], "w"))
c = collections.defaultdict(lambda: collections.Counter())
for r in out:
    c[r["file"]][r["type"]] += r["size"] + r["ext"]
for f, k in c.items():
    print(f"{f:28s} {sum(k.values())/1048576:8.1f} MB  " + ", ".join(f"{a}:{b/1048576:.1f}" for a, b in k.most_common(6)))
