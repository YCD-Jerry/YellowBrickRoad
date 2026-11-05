import bpy, bmesh, sys, os, json
from mathutils.bvhtree import BVHTree
from collections import defaultdict
args = sys.argv[sys.argv.index("--")+1:]
out=args[0]; res={}
for f in args[1:]:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=f)
    clusters=defaultdict(lambda:[0,None,set()])
    for ob in [o for o in bpy.data.objects if o.type=='MESH']:
        bm=bmesh.new(); bm.from_mesh(ob.data); bm.transform(ob.matrix_world); bmesh.ops.triangulate(bm,faces=bm.faces[:])
        bm.faces.ensure_lookup_table()
        tree=BVHTree.FromBMesh(bm,epsilon=0.001)
        for i,j in tree.overlap(tree):
            if i>=j: continue
            a,b=bm.faces[i],bm.faces[j]
            if a.normal.dot(b.normal)<0.999: continue
            d=abs((b.calc_center_median()-a.calc_center_median()).dot(a.normal))
            if d>0.001: continue
            # require real area overlap: centroid of one inside other's bbox approx
            c=a.calc_center_median()
            k=(round(c.x/2),round(c.y/2),round(c.z/2))
            e=clusters[k]; e[0]+=1; e[1]=(round(c.x,2),round(c.y,2),round(c.z,2),tuple(round(x,2) for x in a.normal))
            for fc in (a,b): e[2].add(ob.material_slots[fc.material_index].name if fc.material_index<len(ob.material_slots) else '?')
        bm.free()
    res[os.path.basename(f)]=sorted([[v[0],v[1],sorted(v[2])] for v in clusters.values()],key=lambda x:-x[0])[:12]
json.dump(res,open(out,'w'),ensure_ascii=False)
