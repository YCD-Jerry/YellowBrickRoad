# Usage: blender -b --factory-startup --python SourceArt/blender/build/sunflower_bloom.py -- <project root>
# Blender headless: Chapter 1's sunflower that opens and turns its face to Dorothy (the user, 2026-11-02), cut from the Tripo
# SM_Sunflower: a Stem, and a Head with its origin at the neck and a shape key "Closed" that folds the petals forward over the
# disc into a bud. Writes Assets/_Project/Art/Environment/Ch1/SM_SunflowerBloom.fbx. The texture is the same T_Sunflower_BaseColor.
import bpy, bmesh, sys, os, math
import numpy as np
from mathutils import Vector, Matrix

root = sys.argv[sys.argv.index("--") + 1]
out = os.path.join(root, "Assets/_Project/Art/Environment/Ch1")
fbx_out = os.environ.get("BLOOM_OUT", out)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=os.path.join(out, "SM_Sunflower.fbx"))
tree = next(o for o in bpy.data.objects if o.type == "MESH")
for s in bpy.context.selected_objects:
    s.select_set(False)
tree.select_set(True)
bpy.context.view_layer.objects.active = tree
bpy.ops.object.parent_clear(type="CLEAR_KEEP_TRANSFORM")
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

points = np.array([v.co[:] for v in tree.data.vertices])
# The head: everything high up. Its plane by PCA, its normal towards the front (-y, Unity +z).
top = points[points[:, 2] > 1.3]
centre = top.mean(axis=0)
_, _, axes = np.linalg.svd(top - centre)
normal = axes[2]
if normal[1] > 0:
    normal = -normal
print("head centre", centre, "normal", normal)
heights = (points - centre) @ normal
radial = points - centre - np.outer(heights, normal)
radii = np.linalg.norm(radial, axis=1)
HEAD_R, HEAD_BACK, HEAD_FRONT = 0.62, -0.27, 0.3
is_head = (radii < HEAD_R) & (heights > HEAD_BACK) & (heights < HEAD_FRONT) & (points[:, 2] > 1.05)
# The neck: where the stem passes the back of the head.
neck_ring = points[(heights > HEAD_BACK - 0.05) & (heights < HEAD_BACK + 0.05) & (radii < 0.16)]
neck = neck_ring.mean(axis=0) if len(neck_ring) else centre - normal * 0.25
print("neck", neck, "from", len(neck_ring), "vertices; head vertices", int(is_head.sum()), "of", len(points))
# The disc's edge, from the picture: seed disc about 0.47 m across.
DISC = 0.2
radial_sorted = np.sort(radii[is_head])
print("radii in head", radial_sorted[::max(1, len(radial_sorted) // 12)])

# Split by faces whose vertices are mostly in the head.
mesh = bmesh.new()
mesh.from_mesh(tree.data)
mesh.verts.ensure_lookup_table()
select = [f for f in mesh.faces if sum(is_head[v.index] for v in f.verts) * 2 > len(f.verts)]
for f in mesh.faces:
    f.select = False
for f in select:
    f.select = True
mesh.to_mesh(tree.data)
mesh.free()
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.separate(type="SELECTED")
bpy.ops.object.mode_set(mode="OBJECT")
head = next(o for o in bpy.context.selected_objects if o is not tree)
stem = tree
stem.name = stem.data.name = "Stem"
head.name = head.data.name = "Head"
print("stem tris", sum(len(p.vertices) - 2 for p in stem.data.polygons), "head tris", sum(len(p.vertices) - 2 for p in head.data.polygons))

# The bud: each petal point turns forward about the disc's rim, the disc itself draws in a little.
n = Vector(normal)
c = Vector(centre)
FOLD = math.radians(82.0)
head.shape_key_add(name="Basis", from_mix=False)
closed = head.shape_key_add(name="Closed", from_mix=False)
for i, v in enumerate(head.data.vertices):
    p = v.co.copy()
    h = (p - c).dot(n)
    flat = p - c - n * h
    r = flat.length
    if r < 1e-5:
        continue
    out_dir = flat / r
    u = max(0.0, min(1.0, (r - DISC) / 0.07))
    u = u * u * (3 - 2 * u)
    rim = c + out_dir * DISC * 0.72 + n * h * 0.5
    if r <= DISC:
        moved = c + out_dir * r * 0.72 + n * h
    else:
        along = r - DISC
        angle = FOLD * u
        # Length along the petal goes from pointing out to pointing forward, and a slight inward lean closes the tip.
        moved = rim + out_dir * math.cos(angle) * along + n * (math.sin(angle) * along + h)
        moved -= out_dir * (0.25 * along * u)
    closed.data[i].co = moved

# The Head's origin at the very top of the Stem, where the cut is, so the two stay joined however the head turns.
stem_points = np.array([v.co[:] for v in stem.data.vertices])
near_axis = stem_points[np.hypot(stem_points[:, 0] - neck[0], stem_points[:, 1] - neck[1]) < 0.14]
cut_z = near_axis[:, 2].max()
cut = near_axis[near_axis[:, 2] > cut_z - 0.05]
neck = cut.mean(axis=0)
print("stem cut at", neck, "from", len(cut))
cursor = bpy.context.scene.cursor
cursor.location = Vector(neck)
for s in bpy.context.selected_objects:
    s.select_set(False)
head.select_set(True)
bpy.context.view_layer.objects.active = head
bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
print("head origin", head.location, "dims", tuple(round(d, 3) for d in head.dimensions), "stem dims", tuple(round(d, 3) for d in stem.dimensions))

stem.select_set(True)
head.select_set(True)
bpy.ops.export_scene.fbx(filepath=os.path.join(fbx_out, "SM_SunflowerBloom.fbx"), use_selection=True, apply_unit_scale=True, path_mode="STRIP",
                         mesh_smooth_type="FACE", use_mesh_modifiers=False, bake_anim=False, add_leaf_bones=False)
print("EXPORTED")

# A look at the bud.
scene = bpy.context.scene
for m in head.data.materials:
    m.use_nodes = True
    bsdf = next(x for x in m.node_tree.nodes if x.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Metallic"].default_value = 0.0
    tex = m.node_tree.nodes.new("ShaderNodeTexImage")
    tex.image = bpy.data.images.load(os.path.join(out, "T_Sunflower_BaseColor.png"))
    m.node_tree.links.new(tex.outputs[0], bsdf.inputs["Base Color"])
cam = bpy.data.objects.new("c", bpy.data.cameras.new("c"))
bpy.context.collection.objects.link(cam)
scene.camera = cam
sun = bpy.data.objects.new("s", bpy.data.lights.new("s", "SUN"))
bpy.context.collection.objects.link(sun)
sun.data.energy = 3
sun.rotation_euler = (0.9, 0.2, 0.3)
world = bpy.data.worlds.new("w")
scene.world = world
world.use_nodes = True
scene.render.resolution_x = 500
scene.render.resolution_y = 500
preview = sys.argv[sys.argv.index("--") + 2] if len(sys.argv) > sys.argv.index("--") + 2 else None
if preview:
    for key, value in (("open", 0.0), ("half", 0.5), ("closed", 1.0)):
        closed.value = value
        for name, off in (("front", Vector((0, -1, 0.1))), ("side", Vector((1, -0.2, 0)))):
            cam.location = c + off.normalized() * 2.2
            cam.rotation_euler = (c - cam.location).to_track_quat("-Z", "Y").to_euler()
            scene.render.filepath = os.path.join(preview, f"bloom_{key}_{name}.png")
            bpy.ops.render.render(write_still=True)
