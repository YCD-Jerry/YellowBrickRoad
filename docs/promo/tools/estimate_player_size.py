# Walk what the 11 build scenes reach (guid references through text assets) and estimate
# what goes into the player. No Unity. Rough: textures from real pixel size + meta max size.
import os, re, struct, subprocess, collections, json
root=r"D:\GameDev\YellowBrickRoad"; os.chdir(root)
guid2path={}
for base in ["Assets","Packages"]:
    for d,_,fs in os.walk(base):
        for f in fs:
            if f.endswith(".meta"):
                p=os.path.join(d,f)
                try:
                    with open(p,encoding="utf-8",errors="ignore") as h:
                        for line in h:
                            if line.startswith("guid:"):
                                guid2path[line.split()[1]]=p[:-5].replace("\\","/"); break
                except OSError: pass
print("guids",len(guid2path))
rx=re.compile(rb"guid: ([0-9a-f]{32})")
TEXT={".unity",".prefab",".mat",".controller",".overridecontroller",".asset",".anim",".playable",".mixer",".signal",".lighting",".physicmaterial",".physicsmaterial2d",".spriteatlas",".preset",".shadervariants",".fontsettings"}
seeds=[l.split("path:")[1].strip() for l in open("ProjectSettings/EditorBuildSettings.asset",encoding="utf-8") if "path:" in l and l.strip().startswith("path:")]
def walk(seeds):
    seen=set(); st=list(seeds)
    while st:
        p=st.pop()
        if p in seen: continue
        seen.add(p)
        if not os.path.isfile(p): continue
        if os.path.splitext(p)[1].lower() in TEXT:
            with open(p,"rb") as h: b=h.read()
            for g in set(rx.findall(b)):
                q=guid2path.get(g.decode())
                if q and q not in seen: st.append(q)
        # shaders pull nothing here
    return seen
res=[]
for d,_,fs in os.walk("Assets"):
    if os.sep+"Resources" in d or "/Resources" in d.replace("\\","/"):
        if "/Editor" in d.replace("\\","/"): continue
        for f in fs:
            if not f.endswith(".meta"): res.append(os.path.join(d,f).replace("\\","/"))
reach=walk(seeds+res)
def png_size(p):
    with open(p,"rb") as h:
        b=h.read(26)
    if b[:8]==b"\x89PNG\r\n\x1a\n": return struct.unpack(">II",b[16:24])
    return None
def jpg_size(p):
    with open(p,"rb") as h:
        b=h.read(2)
        if b!=b"\xff\xd8": return None
        while True:
            c=h.read(1)
            while c and c!=b"\xff": c=h.read(1)
            m=h.read(1)
            if not m: return None
            if m[0] in (0xC0,0xC1,0xC2):
                h.read(3); y,x=struct.unpack(">HH",h.read(4)); return x,y
            n=h.read(2)
            if len(n)<2: return None
            h.seek(struct.unpack(">H",n)[0]-2,1)
def tex_meta(p):
    t=open(p+".meta",encoding="utf-8",errors="ignore").read()
    mx=[int(x) for x in re.findall(r"maxTextureSize: (\d+)",t)]
    platforms=re.findall(r"buildTarget: (\w+)\s+maxTextureSize: (\d+)\s+resizeAlgorithm: \d+\s+textureFormat: (-?\d+)\s+textureCompression: (\d+)\s+compressionQuality: \d+\s+crunchedCompression: (\d)\s+allowsAlphaSplitting: \d\s+overridden: (\d)",t)
    ms=8192; 
    m=re.search(r"maxTextureSize: (\d+)",t)
    if m: ms=int(m.group(1))
    tc=re.search(r"textureCompression: (\d+)",t)
    mip=re.search(r"enableMipMap: (\d)",t)
    tp=re.search(r"textureType: (\d+)",t)
    for b,ma,f,c,cr,ov in platforms:
        if b in("WebGL","Web") and ov=="1": ms=int(ma)
    for b,ma,f,c,cr,ov in platforms:
        if b=="DefaultTexturePlatform": ms=min(ms,int(ma)) if int(ma) else ms; tcv=int(c)
    return ms,(mip and mip.group(1)=="1"),(tc and int(tc.group(1)))
cat=collections.Counter(); raw=collections.Counter(); big=[]; 
for p in reach:
    if not os.path.isfile(p) or p.endswith((".cs",".asmdef",".hlsl",".cginc",".shader",".shadergraph",".uss",".uxml")): 
        continue
    e=os.path.splitext(p)[1].lower(); s=os.path.getsize(p)
    if e in(".png",".jpg",".jpeg",".tga",".psd",".exr",".hdr",".tif",".tiff"):
        sz=None
        try: sz=png_size(p) if e==".png" else jpg_size(p) if e in(".jpg",".jpeg") else None
        except Exception: pass
        w,h=sz if sz else (2048,2048)
        ms,mip,tc=tex_meta(p) if os.path.exists(p+".meta") else (8192,True,1)
        while max(w,h)>ms: w=max(1,w//2); h=max(1,h//2)
        # BC7/DXT5 ~1 B/px, DXT1 0.5; uncompressed 4 (textureCompression 0)
        bpp=4.0 if tc==0 else 0.8
        est=w*h*bpp*(1.33 if mip else 1.0)
        cat["texture"]+=est; raw["texture"]+=s; big.append((est,p,f"{w}x{h}",tc))
    elif e in(".fbx",".obj",".blend",".glb"):
        cat["model(file size proxy x0.8)"]+=s*0.8; raw["model(file size proxy x0.8)"]+=s; big.append((s*0.8,p,"",""))
    elif e in(".wav",".ogg",".mp3",".aif",".flac"):
        cat["audio(source size)"]+=s; raw["audio(source size)"]+=s; big.append((s,p,"",""))
    elif e==".unity":
        cat["scene(yaml/3)"]+=s/3; raw["scene(yaml/3)"]+=s; big.append((s/3,p,"",""))
    elif e in(".asset",):
        cat["asset(yaml or binary /2)"]+=s/2; raw["asset(yaml or binary /2)"]+=s; big.append((s/2,p,"",""))
    elif e in(".anim",".controller",".prefab",".mat"):
        cat["anim/prefab/mat(/4)"]+=s/4; raw["anim/prefab/mat(/4)"]+=s
    else:
        cat["other"]+=s; raw["other"]+=s; big.append((s,p,"",""))
MB=1048576
print("reached files",len(reach),"seeds",len(seeds),"resources",len(res))
tot=0
for k,v in cat.most_common():
    tot+=v; print(f"{k:34s} est {v/MB:8.1f} MB   source {raw[k]/MB:8.1f} MB")
print("TOTAL est (uncompressed data file)", round(tot/MB,1),"MB")
print("--- top 40 single items")
for e,p,dim,tc in sorted(big,reverse=True)[:40]:
    print(f"{e/MB:7.1f} {p} {dim} tc={tc}")
# by top folder
fold=collections.Counter()
for e,p,dim,tc in big:
    parts=p.split("/")
    fold["/".join(parts[:5])]+=e
print("--- by folder")
for k,v in fold.most_common(20): print(f"{v/MB:7.1f} {k}")
# unreached Art size, untracked references
out=subprocess.run(["git","-c","core.quotepath=off","status","--porcelain"],capture_output=True,text=True,encoding="utf-8").stdout
untracked=[l[3:].strip().strip('"') for l in out.splitlines() if l.startswith("??")]
print("--- untracked things the build reaches")
for u in untracked:
    u=u.rstrip("/")
    hits=[p for p in reach if p==u or p.startswith(u+"/")]
    if hits: print("  ",u,len(hits))
