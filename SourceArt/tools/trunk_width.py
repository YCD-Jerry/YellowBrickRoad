# Headless Blender: how wide each Tripo tree really is near the ground (world metres at scale 1, roots included),
# against the capsule radius ForestPlanting gives it. Output: one line per tree.
import bpy, glob, os, math
root = 'D:/GameDev/YellowBrickRoad/Assets/_Project/Art/Environment'
files = sorted(glob.glob(root + '/Ch1/SM_Tree_*.fbx') + glob.glob(root + '/Forest/SM_Tree_*.fbx') + glob.glob(root + '/Forest/Undergrowth/SM_UG_*Log*.fbx') + glob.glob(root + '/Forest/Undergrowth/SM_UG_*Stump*.fbx'))
for f in files:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    try:
        bpy.ops.import_scene.fbx(filepath=f)
    except Exception as e:
        print('FAIL', f, e); continue
    verts = []
    for o in bpy.data.objects:
        if o.type != 'MESH':
            continue
        if 'LOD1' in o.name or 'LOD2' in o.name:
            continue
        m = o.matrix_world
        verts.extend(m @ v.co for v in o.data.vertices)
    if not verts:
        continue
    zmin = min(v.z for v in verts); zmax = max(v.z for v in verts)
    h = zmax - zmin
    cx = sum(v.x for v in verts if v.z < zmin + 0.3 * h) / max(1, sum(1 for v in verts if v.z < zmin + 0.3 * h))
    cy = sum(v.y for v in verts if v.z < zmin + 0.3 * h) / max(1, sum(1 for v in verts if v.z < zmin + 0.3 * h))
    out = []
    for frac in (0.02, 0.05, 0.1, 0.2):
        band = [v for v in verts if zmin + (frac - 0.02) * h <= v.z <= zmin + frac * h]
        if band:
            rs = sorted(math.hypot(v.x - cx, v.y - cy) for v in band)
            out.append('%.0f%%h r50=%.2f r90=%.2f max=%.2f' % (frac * 100, rs[len(rs) // 2], rs[int(len(rs) * .9)], rs[-1]))
    print('TREE', os.path.basename(f), 'h=%.2f' % h, ' | '.join(out))
