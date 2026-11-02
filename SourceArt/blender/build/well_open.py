# Usage: blender -b --factory-startup --python SourceArt/blender/build/well_open.py -- <project root> [output folder]
# Blender headless: the Tripo SM_StoneWell cut into Well and WellBucket, so the bucket can go down and come up (the user, 2026-11-02:
# drawing water at the well). WellBucket's origin is the top of its handle; the short rope above it stays out of both, Unity draws it.
# Writes SM_StoneWellOpen.fbx to Assets/_Project/Art/Environment/Ch2 (or the output folder). The texture stays T_StoneWell_BaseColor.
import bpy, bmesh, sys, os
import numpy as np
from mathutils import Vector

args = sys.argv[sys.argv.index("--") + 1:]
root = args[0]
source = os.path.join(root, "Assets/_Project/Art/Environment/Ch2")
out = args[1] if len(args) > 1 else source
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=os.path.join(source, "SM_StoneWell.fbx"))
well = next(o for o in bpy.data.objects if o.type == "MESH")
for s in bpy.context.selected_objects:
    s.select_set(False)
well.select_set(True)
bpy.context.view_layer.objects.active = well
bpy.ops.object.parent_clear(type="CLEAR_KEEP_TRANSFORM")
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
points = np.array([v.co[:] for v in well.data.vertices])

# The shaft's middle, from the stone ring below the rim.
ring = points[points[:, 2] < 0.5]
cx, cy = (ring[:, 0].min() + ring[:, 0].max()) / 2, (ring[:, 1].min() + ring[:, 1].max()) / 2
radii = np.hypot(points[:, 0] - cx, points[:, 1] - cy)
# The ring isn't quite round; the bucket hangs in the true middle of the shaft.
low = points[(points[:, 2] > 0.4) & (points[:, 2] < 0.8) & (radii < 0.42)]
cx, cy = (low[:, 0].min() + low[:, 0].max()) / 2, (low[:, 1].min() + low[:, 1].max()) / 2
radii = np.hypot(points[:, 0] - cx, points[:, 1] - cy)
print("ring centre", cx, cy, "ring out", np.hypot(ring[:, 0] - cx, ring[:, 1] - cy).max())
# Height against radius, near the middle: the bucket, the rope, then the drum.
for z0 in np.arange(0.3, 1.8, 0.1):
    band = points[(points[:, 2] >= z0) & (points[:, 2] < z0 + 0.1) & (radii < 0.42)]
    if len(band):
        print(f"z {z0:.1f}: n={len(band)} x {band[:, 0].min() - cx:.2f}..{band[:, 0].max() - cx:.2f} y {band[:, 1].min() - cy:.2f}..{band[:, 1].max() - cy:.2f}")

# The inside of the shaft: its lowest faces there, and how far in the stones come.
inner = points[(points[:, 2] > 0.5) & (points[:, 2] < 0.9) & (radii > 0.3)]
print("inner stones from r", np.hypot(inner[:, 0] - cx, inner[:, 1] - cy).min() if len(inner) else None)

BUCKET_R, BUCKET_LOW, BUCKET_TOP = float(os.environ.get("BUCKET_R", 0.3)), float(os.environ.get("BUCKET_LOW", 0.4)), float(os.environ.get("BUCKET_TOP", 1.08))
in_bucket = (radii < BUCKET_R) & (points[:, 2] > BUCKET_LOW) & (points[:, 2] < BUCKET_TOP)
print("bucket vertices", int(in_bucket.sum()))
mesh = bmesh.new()
mesh.from_mesh(well.data)
mesh.verts.ensure_lookup_table()
for f in mesh.faces:
    f.select = sum(bool(in_bucket[v.index]) for v in f.verts) * 2 > len(f.verts)
mesh.to_mesh(well.data)
mesh.free()
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.separate(type="SELECTED")
bpy.ops.object.mode_set(mode="OBJECT")
bucket = next(o for o in bpy.context.selected_objects if o is not well)
well.name = well.data.name = "Well"
bucket.name = bucket.data.name = "WellBucket"
b = [v.co for v in bucket.data.vertices]
top = max(p.z for p in b)
print("bucket z", min(p.z for p in b), top, "x", min(p.x for p in b) - cx, max(p.x for p in b) - cx, "y", min(p.y for p in b) - cy, max(p.y for p in b) - cy)
bpy.context.scene.cursor.location = Vector((cx, cy, top))
for s in bpy.context.selected_objects:
    s.select_set(False)
bucket.select_set(True)
bpy.context.view_layer.objects.active = bucket
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
well.select_set(True)
bpy.ops.export_scene.fbx(filepath=os.path.join(out, "SM_StoneWellOpen.fbx"), use_selection=True, apply_unit_scale=True, path_mode="STRIP", mesh_smooth_type="FACE")
print("EXPORTED")

# Look down the empty shaft.
for m in well.data.materials:
    m.use_nodes = True
    bsdf = next(x for x in m.node_tree.nodes if x.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Metallic"].default_value = 0.0
    tex = m.node_tree.nodes.new("ShaderNodeTexImage")
    tex.image = bpy.data.images.load(os.path.join(source, "T_StoneWell_BaseColor.png"))
    m.node_tree.links.new(tex.outputs[0], bsdf.inputs["Base Color"])
scene = bpy.context.scene
cam = bpy.data.objects.new("c", bpy.data.cameras.new("c"))
bpy.context.collection.objects.link(cam)
scene.camera = cam
sun = bpy.data.objects.new("s", bpy.data.lights.new("s", "SUN"))
bpy.context.collection.objects.link(sun)
sun.data.energy = 3
sun.rotation_euler = (0.5, 0.2, 0.3)
scene.world = bpy.data.worlds.new("w")
scene.world.use_nodes = True
scene.render.resolution_x = scene.render.resolution_y = 500
bucket.hide_render = True
c = Vector((cx, cy, 0.9))
for name, off in (("empty_side", Vector((0.6, -1, 0.7))), ("empty_cut", Vector((0.0, -0.5, 1.0)))):
    cam.location = c + off.normalized() * (3.2 if name == "empty_side" else 1.15)
    cam.rotation_euler = (c - cam.location).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = os.path.join(out, f"well_{name}.png")
    bpy.ops.render.render(write_still=True)
