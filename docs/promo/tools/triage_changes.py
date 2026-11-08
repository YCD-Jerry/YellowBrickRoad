import subprocess, re, os, collections
os.chdir(r"D:\GameDev\YellowBrickRoad")
out = subprocess.run(["git","-c","core.quotepath=off","status","--porcelain"],capture_output=True,text=True,encoding="utf-8").stdout
mods=[l[3:].strip().strip('"') for l in out.splitlines() if l.startswith(" M")]
def show(p):
    r=subprocess.run(["git","show","HEAD:"+p],capture_output=True)
    return r.stdout
def norm(b):
    t=b.decode("utf-8","replace")
    t=t.replace("\r\n","\n")
    # local file ids differ across regeneration; compare the multiset of lines with ids blanked
    t=re.sub(r"(--- !u!\d+ &)-?\d+",r"\1X",t)
    t=re.sub(r"fileID: -?\d+","fileID: N",t)
    return collections.Counter(t.split("\n"))
res=collections.defaultdict(list)
for p in mods:
    ext=os.path.splitext(p)[1].lower()
    if ext in (".png",".jpg",".txt",".tga") and p.startswith("docs/"): res["reviews (shots, not game)"].append(p); continue
    if p.startswith("SourceArt"): res["SourceArt"].append(p); continue
    try: a=show(p); b=open(p,"rb").read()
    except Exception as e: res["err"].append(p); continue
    if ext in (".png",".wav",".fbx",".mp3",".ogg",".jpg"):
        res["binary changed"].append(p); continue
    na,nb=norm(a),norm(b)
    if na==nb: res["same content (ids only, reorder)"].append(p); continue
    d=(na-nb)+(nb-na)
    res["real text change"].append((p,sum(d.values()),[k[:70] for k in list((nb-na).keys())[:3]]))
for k,v in res.items():
    print("==",k,len(v))
    if k.startswith("reviews") or k=="SourceArt": continue
    for x in v[:90]: print("  ",x)
