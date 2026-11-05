import bpy, bmesh, sys, os, json, math, itertools
from mathutils import Vector
from mathutils.bvhtree import BVHTree
D=r"D:\GameDev\YellowBrickRoad\Assets\_Project\Art\Environment\Ch6\City"
bpy.ops.wm.read_factory_settings(use_empty=True)
for f in ["SM_EC2_Hall"]: bpy.ops.import_scene.fbx(filepath=os.path.join(D,f+".fbx"))
trees=[]
for o in bpy.data.objects:
    if o.type!='MESH': continue
    bm=bmesh.new(); bm.from_mesh(o.data); bm.transform(o.matrix_world); bmesh.ops.triangulate(bm,faces=bm.faces[:])
    trees.append(BVHTree.FromPolygons([v.co.copy() for v in bm.verts],[[v.index for v in f.verts] for f in bm.faces]))
W={"M0":(3,83),"M1":(7.5,75.5),"M2":(8,86),"M3":(-4,87),"M4":(-7.5,84),"M5":(4,78.5)}
bad=[]
for (a,pa),(b,pb) in itertools.combinations(W.items(),2):
    A=Vector(pa);B=Vector(pb);n=int((A-B).length/0.25)
    worst=9;wp=None
    for i in range(n+1):
        p=A.lerp(B,i/n)
        for h in (0.3,0.9,1.5):
            q=Vector((p.x,p.y,0.14+h))
            for t in trees:
                loc,nrm,idx,d=t.find_nearest(q,0.3)
                if loc is not None and d<worst: worst=d;wp=(round(p.x,2),round(p.y,2),h)
    bad.append((a,b,round(worst,2),wp))
print("PATHS",json.dumps([x for x in bad if x[3]]))
