# Usage: blender -b --factory-startup --python SourceArt/blender/build/bread_build.py -- <output folder> [review.png]
# The bread on Dorothy's cupboard (N-75, Chapter 1): a long loaf with three cuts and a round one beside it, in one mesh
# with its origin on the counter between them. Writes SM_Bread.fbx and T_Bread.png (top-down UV, painted here), 1 unit = 1 m.
import bpy, bmesh, sys, os, math
import numpy as np
from mathutils import Vector

args = sys.argv[sys.argv.index("--") + 1:]
out = args[0]
review = args[1] if len(args) > 1 else None
bpy.ops.wm.read_factory_settings(use_empty=True)

SPAN = 0.30  # half the UV's width and depth in metres, round the origin
LOAVES = [
    # centre x, y (Blender's ground plane), half length, half width, height, turn in degrees, cuts
    (-0.045, 0.02, 0.135, 0.058, 0.082, 28.0, 3),
    (0.115, -0.045, 0.062, 0.062, 0.078, 0.0, 1),
]


def wobble(x, y, seed):
    return (math.sin(x * 37.0 + seed) * math.cos(y * 29.0 - seed) + 0.5 * math.sin(x * 71.0 - y * 53.0 + seed * 2.0)) * 0.5


def cut_depth(u, v, cuts):
    """0 to 1: how deep the baker's cuts are at (u along the loaf, v across it), both -1 to 1."""
    if cuts == 1:
        a = max(0.0, 1.0 - abs(u - v) / 0.17) * max(0.0, 1.0 - (abs(u + v) / 1.2) ** 4)
        b = max(0.0, 1.0 - abs(u + v) / 0.17) * max(0.0, 1.0 - (abs(u - v) / 1.2) ** 4)
        return max(a, b)
    best = 0.0
    for c in (-0.52, 0.0, 0.52):
        slant = (u - c) * 1.0 + v * 0.26
        best = max(best, max(0.0, 1.0 - abs(slant) / 0.075) * max(0.0, 1.0 - (abs(v) / 0.78) ** 4))
    return best


bm = bmesh.new()
unroll_u = bm.verts.layers.float.new("unroll_u")
unroll_v = bm.verts.layers.float.new("unroll_v")
for index, (cx, cy, hl, hw, height, turn, cuts) in enumerate(LOAVES):
    sphere = bmesh.ops.create_uvsphere(bm, u_segments=128, v_segments=72, radius=1.0)
    t = math.radians(turn)
    co, si = math.cos(t), math.sin(t)
    for v in sphere["verts"]:
        x, y, z = v.co
        # Unrolled from the crown, so the sides aren't stretched: the angle from the top, along its direction, with the equator at 1.
        reach = math.acos(max(-1.0, min(1.0, z))) / (math.pi / 2)
        across = math.hypot(x, y)
        v[unroll_u], v[unroll_v] = (x / across * reach, y / across * reach) if across > 1e-5 else (0.0, 0.0)
        v.co = Vector((x, y, z))
        # A squared-off dome: flat underneath, soft shoulders, ends a little rounder.
        if z < 0.0:
            z = z * 0.14
        else:
            z = z ** 0.86
        r = math.hypot(x, y)
        fat = r ** 0.7 / r if r > 1e-5 else 1.0
        x, y = x * fat, y * fat
        cut = cut_depth(x, y, cuts)
        depth = cut * max(0.0, z) * 0.17
        puff = (1.0 - cut) * 0.02 * max(0.0, z)
        lumps = wobble(x * hl, y * hw, index + 1.0) * 0.022 * max(0.0, z)
        lx, ly = x * hl, y * hw
        # UV in metres from the origin, the painter's frame below.
        uu, vv = v[unroll_u] * hl * 1.25, v[unroll_v] * hw * 1.25
        v[unroll_u], v[unroll_v] = cx + uu * co - vv * si, cy + uu * si + vv * co
        v.co = Vector((cx + lx * co - ly * si, cy + lx * si + ly * co, max(0.0, z * (1.0 + puff + lumps) - depth) * height))
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
uv = bm.loops.layers.uv.new("UVMap")
for face in bm.faces:
    face.smooth = True
    for loop in face.loops:
        x, y = loop.vert[unroll_u], loop.vert[unroll_v]
        loop[uv].uv = ((x + SPAN) / (2 * SPAN), (y + SPAN) / (2 * SPAN))
mesh = bpy.data.meshes.new("SM_Bread")
bm.to_mesh(mesh)
bm.free()
obj = bpy.data.objects.new("SM_Bread", mesh)
bpy.context.scene.collection.objects.link(obj)

# ---- The crust, painted from the same shape ----
S = 1024
ys, xs = np.mgrid[0:S, 0:S]
px = (xs + 0.5) / S * 2 * SPAN - SPAN
py = (ys + 0.5) / S * 2 * SPAN - SPAN
rng = np.random.default_rng(1900)


def noise(cells, amount):
    grid = rng.random((cells + 1, cells + 1))
    gx, gy = xs / S * cells, ys / S * cells
    i, j = gx.astype(int), gy.astype(int)
    fx, fy = gx - i, gy - j
    fx, fy = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy)
    a = grid[j, i] * (1 - fx) + grid[j, i + 1] * fx
    b = grid[j + 1, i] * (1 - fx) + grid[j + 1, i + 1] * fx
    return ((a * (1 - fy) + b * fy) - 0.5) * amount


deep = np.array([0.60, 0.34, 0.14])
gold = np.array([0.80, 0.55, 0.27])
pale = np.array([0.96, 0.84, 0.60])
flour = np.array([0.95, 0.90, 0.80])
image = np.tile(gold, (S, S, 1))
for cx, cy, hl, hw, height, turn, cuts in LOAVES:
    t = math.radians(turn)
    dx, dy = px - cx, py - cy
    # Back from the unrolled frame: `reach` 0 at the crown, 1 at the table; (u, v) as the geometry's cuts have them.
    uu = (dx * math.cos(t) + dy * math.sin(t)) / (hl * 1.25)
    vv = (-dx * math.sin(t) + dy * math.cos(t)) / (hw * 1.25)
    reach = np.hypot(uu, vv)
    inside = reach <= 1.04
    r = np.sin(np.clip(reach, 0.0, 1.0) * math.pi / 2)
    fat = np.where(reach > 1e-5, r ** 0.7 / np.maximum(reach, 1e-5), 0.0)
    u, v = uu * fat, vv * fat
    toast = np.clip(0.42 * (1.0 - reach) + 0.08 + noise(14, 0.45) + noise(48, 0.25), 0.0, 1.0)
    crust = gold[None, None] * (1 - toast[..., None]) + deep[None, None] * toast[..., None]
    cut = np.vectorize(cut_depth)(u, v, cuts)
    cut = np.clip(cut * 1.5, 0, 1)
    colour = crust * (1 - cut[..., None]) + pale[None, None] * cut[..., None]
    dust = np.clip(noise(90, 2.2) - 0.72, 0, 1) * (1 - r) * 0.7
    colour = colour * (1 - dust[..., None]) + flour[None, None] * dust[..., None]
    colour *= 1.0 + noise(180, 0.09)[..., None]
    image[inside] = colour[inside]
image = np.clip(image, 0, 1)
tex = bpy.data.images.new("T_Bread", S, S, alpha=False)
# A byte image: these go into the PNG as they are, in sRGB.
tex.pixels = np.dstack([image, np.ones((S, S))]).reshape(-1).tolist()
tex.filepath_raw = os.path.join(out, "T_Bread.png")
tex.file_format = "PNG"
tex.save()

mat = bpy.data.materials.new("M_Bread")
mat.use_nodes = True
bsdf = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
node = mat.node_tree.nodes.new("ShaderNodeTexImage")
node.image = tex
mat.node_tree.links.new(node.outputs[0], bsdf.inputs[0])
bsdf.inputs["Roughness"].default_value = 0.72
mesh.materials.append(mat)

bpy.ops.object.select_all(action="DESELECT")
obj.select_set(True)
bpy.context.view_layer.objects.active = obj
bpy.ops.export_scene.fbx(filepath=os.path.join(out, "SM_Bread.fbx"), use_selection=True, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
                         axis_forward="-Z", axis_up="Y", bake_space_transform=True, mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False)
low = [v.co for v in mesh.vertices]
print("BREAD verts", len(low), "tris", sum(len(p.vertices) - 2 for p in mesh.polygons),
      "x", min(c.x for c in low), max(c.x for c in low), "y", min(c.y for c in low), max(c.y for c in low), "z", min(c.z for c in low), max(c.z for c in low))

if review:
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 64
    scene.render.resolution_x, scene.render.resolution_y = 1100, 700
    scene.render.filepath = review
    bpy.ops.mesh.primitive_plane_add(size=1.2, location=(0, 0, 0))
    wood = bpy.data.materials.new("Counter")
    wood.use_nodes = True
    next(n for n in wood.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs[0].default_value = (0.5, 0.36, 0.22, 1)
    bpy.context.object.data.materials.append(wood)
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
    scene.collection.objects.link(cam)
    scene.camera = cam
    cam.location = (0.05, -0.55, 0.32)
    cam.rotation_euler = (Vector((0.03, 0, 0.03)) - cam.location).to_track_quat("-Z", "Y").to_euler()
    cam.data.lens = 50
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
    scene.collection.objects.link(sun)
    sun.data.energy = 3.0
    sun.rotation_euler = (math.radians(50), math.radians(-30), 0)
    world = bpy.data.worlds.new("W")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.6, 0.6, 0.6, 1)
    scene.world = world
    bpy.ops.render.render(write_still=True)
