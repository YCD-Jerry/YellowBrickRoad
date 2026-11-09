# Read-only: scan Library/Artifacts files written in a time window, report Texture2D formats.
import os, sys, collections, re, datetime as dt
import UnityPy
UnityPy.config.FALLBACK_UNITY_VERSION = '6000.3.27f1'
lib, start, end = sys.argv[1], dt.datetime.fromisoformat(sys.argv[2]).timestamp(), dt.datetime.fromisoformat(sys.argv[3]).timestamp()
FMT = {1:"Alpha8",3:"RGB24",4:"RGBA32",5:"ARGB32",10:"DXT1",12:"DXT5",25:"BC7",7:"RGB565",28:"DXT1Crunched",29:"DXT5Crunched",24:"BC6H",26:"BC4",27:"BC5"}
c = collections.Counter(); rows = {}; files = 0
for d, _, fs in os.walk(os.path.join(lib, "Artifacts")):
    for f in fs:
        p = os.path.join(d, f)
        if "." in f: continue
        try: st = os.stat(p)
        except OSError: continue
        if not (start <= st.st_mtime <= end): continue
        if st.st_size > 60_000_000: continue
        files += 1
        try:
            env = UnityPy.load(p)
            for o in env.objects:
                if o.type.name == "Texture2D":
                    t = o.parse_as_dict(); n = t.get("m_Name", ""); k = FMT.get(t.get("m_TextureFormat"), t.get("m_TextureFormat"))
                    c[k] += 1
                    rows[n] = (k, t.get("m_Width"), t.get("m_Height"), (t.get("m_StreamData") or {}).get("size"))
        except Exception:
            pass
print("files scanned", files, "textures", len(rows), c.most_common())
for n in ("LT_ch_title_2_zh_v3", "LT_ch_name_0_en", "UI_MapBackdrop", "UI_MapStop_1", "UI_Logo_zh", "UI_Card_Ch5", "T_Tree_Pine_Normal", "T_Em_BaseColor", "UI_MenuBackground"):
    print(n, rows.get(n))
print("LT_ formats", collections.Counter(v[0] for k, v in rows.items() if k.startswith("LT_")))
print("UI_ formats", collections.Counter(v[0] for k, v in rows.items() if k.startswith("UI_")))
print("T_ formats", collections.Counter(v[0] for k, v in rows.items() if k.startswith("T_")))

print("BC7:", [k for k,v in rows.items() if v[0]=="BC7"][:12])
for n in sys.argv[4:]:
    print(n, rows.get(n))
print("sample tc=2 like", {k:v for k,v in list(rows.items()) if k.startswith(("LT_ch_title","UI_MapStop"))}.__repr__()[:600])
