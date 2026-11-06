"""SM_WitchMelted, stage 2: what is left of the Witch (book XII: 'a brown, melted, shapeless mass' spreading over the floor).
From stage 1's settled cloth: the clothes given their thickness, her belt and buckle and the buttons down her bodice where the cloth
put them, the shawl's yellow fringe lying on what is under it; a brown stain spread round the heap, pooled thicker at the cloth's
foot, reaching out to her right where the silver shoes lie (Ch7Builder3: 0.44..0.64 m to Unity +x); her black umbrella fallen
ahead of her to her left. One textured material (M_WitchMelted: the cloth, the fringe, the stain) baked here, the small hard
things on Chapter 7's slots. Origin on the floor where she stood (the top of her dais); Unity +z is where she faced.
A point at Unity (x, y, z) is at Blender (-x, -z, y), as in the castle kit (Unity's FBX import turns x round).

  blender -b --factory-startup --python melt_build.py -- --sim D:/GameDev/_wip/melt/sim.blend --out D:/GameDev/_wip/melt/build
        [--sheet <folder>] [--size 4096] [--nobake]
"""
import math
import os
import random
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

HERE = os.path.dirname(os.path.abspath(__file__))
args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
SIM = args[args.index("--sim") + 1]
OUT = args[args.index("--out") + 1]
SHEET = args[args.index("--sheet") + 1] if "--sheet" in args else None
SIZE = int(args[args.index("--size") + 1]) if "--size" in args else 4096
BAKE = "--nobake" not in args
os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=SIM)
sys.path.insert(0, os.path.join(HERE, ".."))
import ch7_castle as C          # the kit (MB, to_object, slots) # noqa: E402
from ch7_shapes import MB, frame, tube, circle, stud   # noqa: E402
from ch7_treasure import witch_umbrella                # noqa: E402

for _slot in ("C7_Oak", "C7_Brass", "C7_Ebony", "C7_Cloth", "C7_Iron", "C7_Leather", "C7_Steel"):
    if _slot not in C.ec_kit.M:
        C.ec_kit.M[_slot] = len(C.ec_kit.MATERIALS)
        C.ec_kit.MATERIALS.append(_slot)
C.LOOK.update({"C7_Oak": (0.36, 0.22, 0.12), "C7_Brass": (0.78, 0.55, 0.2), "C7_Ebony": (0.025, 0.02, 0.018), "C7_Cloth": (0.035, 0.035, 0.04),
               "C7_Iron": (0.075, 0.072, 0.075), "C7_Leather": (0.15, 0.08, 0.04), "C7_Steel": (0.6, 0.6, 0.62)})
rng = random.Random(1207)
sc = bpy.context.scene
for ob in list(sc.objects):
    if ob.name != "ClothesSettled":
        bpy.data.objects.remove(ob)
cloth = sc.objects["ClothesSettled"]
SHOES = [Vector((-0.44, -0.10)), Vector((-0.64, 0.14))]   # Ch7Builder3's shoes at Unity (x, z) (0.44, 0.1), (0.64, -0.14): Blender (-x, -z)


def smoothstep(a, b, x):
    t = min(1.0, max(0.0, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)


# ---------------------------------------------------------------- the cloth: tidied, read, thickened
bm = bmesh.new()
bm.from_mesh(cloth.data)
bmesh.ops.delete(bm, geom=[e for e in bm.edges if not e.link_faces], context="EDGES")      # stage 1's sewing threads
for _ in range(2):
    bmesh.ops.smooth_vert(bm, verts=bm.verts, factor=0.35, use_axis_x=True, use_axis_y=True, use_axis_z=True)
bm.normal_update()
bm.to_mesh(cloth.data)
bm.free()
me = cloth.data
part = [d.value for d in me.attributes["part"].data]
guv = [Vector((0.0, 0.0))] * len(me.vertices)
garment = me.uv_layers["Garment"].data
for poly in me.polygons:
    for li in poly.loop_indices:
        guv[me.loops[li].vertex_index] = Vector(garment[li].uv)
group = {g.name: g.index for g in cloth.vertex_groups}
in_group = {name: [v.index for v in me.vertices if any(gg.group == gi and gg.weight > 0.5 for gg in v.groups)] for name, gi in group.items()}
co = [v.co.copy() for v in me.vertices]
nor = [v.normal.copy() for v in me.vertices]
print("cloth verts", len(co), {k: len(v) for k, v in in_group.items()})

shell_mod = cloth.modifiers.new("Shell", "SOLIDIFY")
shell_mod.thickness = 0.002         # under the 3 mm the cloth kept between its layers, so no two faces touch
shell_mod.offset = 0.0
shell_mod.use_even_offset = False         # even thickness shot points half a metre out where the cloth folds back on itself
shell_mod.thickness_clamp = 0.5
shell_mod.use_rim = True
shell_mod.use_quality_normals = True
dg = bpy.context.evaluated_depsgraph_get()
shell_me = bpy.data.meshes.new_from_object(cloth.evaluated_get(dg), preserve_all_data_layers=True, depsgraph=dg)
shell = bpy.data.objects.new("Cloth", shell_me)
sc.collection.objects.link(shell)
bpy.data.objects.remove(cloth)
for p in shell_me.polygons:
    p.use_smooth = True

# The heap's foot: how far it reaches each way from its middle, near the floor.
low = [p for p in co if p.z < 0.06]
centre = sum(low, Vector()) / len(low)
centre.z = 0.0
BINS = 72
reach = [0.05] * BINS
for p in low:
    d = Vector((p.x - centre.x, p.y - centre.y))
    k = int((math.atan2(d.y, d.x) % math.tau) / math.tau * BINS) % BINS
    reach[k] = max(reach[k], d.length)
for _ in range(3):
    reach = [max(reach[k], 0.5 * (reach[k - 1] + reach[(k + 1) % BINS])) for k in range(BINS)]


def heap_reach(th):
    t = (th % math.tau) / math.tau * BINS
    k = int(t) % BINS
    f = t - int(t)
    return reach[k] * (1 - f) + reach[(k + 1) % BINS] * f


print("heap centre", tuple(round(c, 3) for c in centre), "reach", round(min(reach), 3), round(max(reach), 3))

# ---------------------------------------------------------------- the stain
HARM = [(rng.uniform(0.015, 0.045) / (k ** 0.8), rng.uniform(0, math.tau)) for k in range(2, 9)]


def wobble(th):
    return sum(a * math.cos(k * th + ph) for k, (a, ph) in zip(range(2, 9), HARM))


LOBES = []        # (direction, reach added): broad tongues of it running out under the shoes


def stain_reach(th):
    r = heap_reach(th) + 0.12 + wobble(th)
    for d, a in LOBES:
        r += a * math.exp(-(math.atan2(math.sin(th - d), math.cos(th - d)) / 0.6) ** 2)
    return r


# The shoes must lie on it, each a good 12 cm in from its edge: a tongue toward each that falls short.
for _ in range(4):
    for s in SHOES:
        d = s - centre.xy
        th = math.atan2(d.y, d.x)
        short = d.length + 0.12 - stain_reach(th)
        if short > 0.0:
            LOBES.append((th, short + 0.01))
for s in SHOES:
    d = s - centre.xy
    print("shoe at", tuple(round(c, 2) for c in s), "in from the edge", round(stain_reach(math.atan2(d.y, d.x)) - d.length, 3))


def stain_z(x, y):
    """The stain's surface over (x, y), or None outside it."""
    d = Vector((x - centre.x, y - centre.y))
    th = math.atan2(d.y, d.x)
    R = stain_reach(th)
    r = d.length
    if r > R:
        return None
    edge = R - r
    s = r - heap_reach(th)          # < 0 under the heap
    # Thicker where it ran out from under the cloth; thin under the heap, below the cloth lying flat there (two surfaces at one
    # height would flicker).
    film = 0.0024 * (1 - math.exp(-edge / 0.012)) * (0.5 + 0.5 * smoothstep(-0.06, -0.01, s))
    pool = 0.0038 * math.exp(-(max(s, 0.0) / 0.07) ** 2) * smoothstep(-0.03, 0.0, s) * (1 - math.exp(-edge / 0.02))
    return 0.0012 + film + pool


smb = bmesh.new()
s_uv = smb.loops.layers.uv.new("Garment")
s_part = smb.verts.layers.int.new("part")
M_ST, K_ST = 240, 34
rings = []
centre_v = smb.verts.new((centre.x, centre.y, stain_z(centre.x, centre.y)))
for k in range(1, K_ST + 1):
    rho = 1 - (1 - k / K_ST) ** 1.7
    ring = []
    for j in range(M_ST):
        th = math.tau * j / M_ST
        R = stain_reach(th) * (rho if k < K_ST else 1.0)
        x, y = centre.x + R * math.cos(th), centre.y + R * math.sin(th)
        z = stain_z(x, y) if k < K_ST else 0.0012
        ring.append(smb.verts.new((x, y, z)))
    rings.append(ring)
skirt = [smb.verts.new((v.co.x, v.co.y, 0.0)) for v in rings[-1]]
faces = []
for j in range(M_ST):
    faces.append(smb.faces.new((centre_v, rings[0][j], rings[0][(j + 1) % M_ST])))
for a, b in zip(rings, rings[1:]):
    for j in range(M_ST):
        faces.append(smb.faces.new((a[j], b[j], b[(j + 1) % M_ST], a[(j + 1) % M_ST])))
for j in range(M_ST):
    faces.append(smb.faces.new((rings[-1][j], skirt[j], skirt[(j + 1) % M_ST], rings[-1][(j + 1) % M_ST])))
for v in smb.verts:
    v[s_part] = 5
for f in faces:
    for loop in f.loops:
        loop[s_uv].uv = (loop.vert.co.x, loop.vert.co.y)
smb.normal_update()
for f in smb.faces:
    if f.normal.z < -0.1 or (abs(f.normal.z) < 0.1 and (f.calc_center_median().xy - centre.xy).dot(f.normal.xy) < 0):
        f.normal_flip()
stain_me = bpy.data.meshes.new("Stain")
smb.to_mesh(stain_me)
smb.free()
stain = bpy.data.objects.new("Stain", stain_me)
sc.collection.objects.link(stain)
for p in stain_me.polygons:
    p.use_smooth = True

# What things rest on: the cloth, the stain, the floor.
def support_tree():
    verts, polys = [], []
    for ob in (shell, stain):
        base = len(verts)
        verts += [ob.matrix_world @ v.co for v in ob.data.vertices]
        polys += [[base + i for i in p.vertices] for p in ob.data.polygons]
    base = len(verts)
    verts += [Vector((-3, -3, 0)), Vector((3, -3, 0)), Vector((3, 3, 0)), Vector((-3, 3, 0))]
    polys.append([base, base + 1, base + 2, base + 3])
    return BVHTree.FromPolygons(verts, polys)


tree = support_tree()


def support(x, y, above=0.6):
    hit = tree.ray_cast(Vector((x, y, above)), Vector((0, 0, -1)))
    return hit[0].z if hit[0] is not None else 0.0


# ---------------------------------------------------------------- the shawl's fringe
N_SHAWL, R_SHAWL = 96, 11
shawl_idx = [i for i, p in enumerate(part) if p == 3]
assert len(shawl_idx) == (R_SHAWL + 1) * (N_SHAWL + 1), len(shawl_idx)
base = shawl_idx[0]
S = lambda i, j: base + i * (N_SHAWL + 1) + j
edge = [(S(i, 0), S(i, 1)) for i in range(1, R_SHAWL + 1)] + [(S(R_SHAWL, j), S(R_SHAWL - 1, j)) for j in range(1, N_SHAWL)] + \
       [(S(i, N_SHAWL), S(i, N_SHAWL - 1)) for i in range(R_SHAWL, 0, -1)]
pts = [(co[a], (co[a] - co[b]).normalized(), nor[a]) for a, b in edge]
fmb = MB("Fringe")
f_uv = []
strands = 0
acc = 0.0
R_F, GAP, N_SEG = 0.0012, 0.007, 12
DOWN = Vector((0.0, 0.0, -1.0))


def rest(q, prev, gap):
    """q kept clear of what is under it (the cloth, the stain, the floor): cast from just above the strand, not from the sky,
    or a strand hanging under the shawl's edge would be put back on top of the shawl."""
    return max(q.z, support(q.x, q.y, above=max(q.z, prev.z) + 0.004) + gap)


def clear(q, gap):
    """q moved out from the nearest surface to gap, on the side it is on (a fold running steeply down is beside it, not under)."""
    loc, n, _, dist = tree.find_nearest(q)
    if loc is None or dist >= gap:
        return q
    away = q - loc
    return loc + (away.normalized() if away.length > 1e-7 else n) * gap


# Limp yarn: each strand leaves the edge along the shawl, bends down under its own weight a little more each step, slides along
# whatever it meets and lies down where it lands; smoothed, so it curves instead of bending at corners.
for (p0, o0, n0), (p1, o1, n1) in zip(pts, pts[1:]):
    seg = (p1 - p0).length
    t = (GAP - acc) / max(seg, 1e-6) if acc < GAP else 0.0
    while t < 1.0:
        o = o0.lerp(o1, t).normalized()
        side = o.cross(Vector((0.0, 0.0, 1.0)))
        side = side.normalized() if side.length > 1e-4 else Vector((1.0, 0.0, 0.0))
        d = (o + side * rng.uniform(-0.15, 0.15)).normalized()
        ds = rng.uniform(0.045, 0.065) / N_SEG
        sag = rng.uniform(0.3, 0.5)
        # Each strand its own clearance and its section turned its own way: strands that slide together down one fold, or lie
        # on the shawl, never put a flat side in one plane with another surface.
        gap = R_F * rng.uniform(1.3, 1.9)
        # Its root on the shawl's upper face 2 mm in from the edge, clear of it like the rest of the strand: buried in the 2 mm
        # cloth, the tube's sides lay a hair from the cloth's two faces.
        up = n0.lerp(n1, t).normalized()
        up = -up if up.z < 0.0 else up
        p = p0.lerp(p1, t) - o * 0.002 + up * (0.001 + gap)
        turn = rng.uniform(0.0, math.tau / 5)
        section = [(x * math.cos(turn) - y * math.sin(turn), x * math.sin(turn) + y * math.cos(turn)) for x, y in circle(R_F, 5)]
        path = [p.copy()]
        for k in range(N_SEG):
            q = path[-1]
            d = (d + DOWN * sag + side * rng.uniform(-0.1, 0.1)).normalized()
            hit = tree.ray_cast(q, d, ds + R_F)
            if hit[0] is not None and k:
                d = (d - hit[1] * d.dot(hit[1])).normalized()
            nq = clear(q + d * ds, gap)
            z = rest(nq, q, gap)
            if z > nq.z + 1e-6:
                nq.z = z
                flat = Vector((d.x, d.y, 0.0))
                d = flat.normalized() if flat.length > 1e-4 else side
            path.append(nq)
        for _ in range(3):
            path = [path[0]] + [(path[i - 1] + path[i] * 2 + path[i + 1]) / 4 for i in range(1, len(path) - 1)] + [path[-1]]
            for i in range(1, len(path)):
                path[i] = clear(path[i], gap)
                path[i].z = rest(path[i], path[i - 1], gap)
        tube(fmb, [tuple(v) for v in path], section, "C7_Cloth", caps=True,
             scale=lambda i, m: (1.0 - 0.3 * i / (m - 1), 1.0 - 0.3 * i / (m - 1)))
        strands += 1
        t += GAP / max(seg, 1e-6)
    acc = 0.0
print("fringe strands", strands)
fringe = C.B.to_object(fmb, C.materials())
fringe.name = "Fringe"
fme = fringe.data
fme.materials.clear()
fme.attributes.new("part", "INT", "POINT").data.foreach_set("value", [4] * len(fme.vertices))
g = fme.uv_layers.new(name="Garment")
for poly in fme.polygons:
    for li in poly.loop_indices:
        v = fme.vertices[fme.loops[li].vertex_index].co
        g.data[li].uv = (v.x + v.y, v.z)
fme.uv_layers.remove(fme.uv_layers["UVMap"])

# ---------------------------------------------------------------- the belt, its buckle, the buttons
hard = MB("Hard")
waist = sorted(in_group["waist"], key=lambda i: guv[i].x)
path = [tuple(co[i] + nor[i] * 0.0016) for i in waist]
tube(hard, path, [(-0.015, 0.0), (0.015, 0.0), (0.015, 0.0035), (-0.015, 0.0035)], "C7_Leather", closed=True, hard=True, normals=[tuple(nor[i]) for i in waist])
front = waist[0]
tang = (co[waist[1]] - co[waist[-1]]).normalized()
hard.push(frame(tuple(co[front] + nor[front] * 0.0052), tuple(nor[front]), tuple(tang)))
# The frame in four bars that meet without overlapping (overlapping bars' faces lie in one plane and flicker).
for x0, x1, y0, y1 in ((-0.024, 0.024, -0.021, -0.015), (-0.024, 0.024, 0.015, 0.021), (-0.024, -0.018, -0.015, 0.015), (0.018, 0.024, -0.015, 0.015)):
    C.box(hard, x0, x1, y0, y1, -0.0015, 0.0015, "C7_Brass", 0.0008)
C.box(hard, -0.003, 0.016, -0.0016, 0.0016, -0.0012, 0.0018, "C7_Brass", 0.0006)
hard.pop()
buttons = sorted(in_group["front"], key=lambda i: guv[i].y)
for k in range(6):
    i = buttons[round((len(buttons) - 1) * (0.06 + 0.88 * k / 5))]
    stud(hard, tuple(co[i] + nor[i] * 0.0014), tuple(nor[i]), 0.0062, "C7_Leather", n=12)

# ---------------------------------------------------------------- her umbrella, fallen ahead of her to her left
umb_mb = witch_umbrella("Umbrella")
umb = C.B.to_object(umb_mb, C.materials())
umb.name = "Umbrella"
umb.data.transform(Matrix.Scale(1.45 / 1.3, 4))      # she is built 1.3 m and stands 1.45 (Ch7Builder3)
# Out along the dais's diagonal (Unity -x, +z: ahead of her, to her left): her dais is flat only 0.9 m out where its steps cut in
# (+-x, +-z), 1.44 m along the diagonals. Its handle toward the heap, turned 7 degrees off the line so it doesn't point at her.
SPOT = math.radians(315)
ROLL, HEADING = math.radians(65), SPOT + math.radians(7)
handle = [v.co.z > -0.11 * 1.45 / 1.3 for v in umb.data.vertices]
best = None
for k in range(-80, 81):
    tilt = math.radians(k * 0.25)
    R = Matrix.Rotation(HEADING, 4, "Z") @ Matrix.Rotation(tilt, 4, "Y") @ Matrix.Rotation(-math.pi / 2, 4, "Y") @ Matrix.Rotation(ROLL, 4, "Z")
    zs = [(R @ v.co).z for v in umb.data.vertices]
    a = min(z for z, h in zip(zs, handle) if h)
    b = min(z for z, h in zip(zs, handle) if not h)
    if best is None or abs(a - b) < best[0]:
        best = (abs(a - b), tilt, R)
R = best[2]
umb.data.transform(R)
vs = [v.co.copy() for v in umb.data.vertices]
grip = sum((v for v, h in zip(vs, handle) if h), Vector()) / max(1, sum(handle))
cloth_tree = BVHTree.FromObject(shell, bpy.context.evaluated_depsgraph_get())
# Its crook just clear of the clothes (the shawl's ends reach past the heap's foot): out along the line until every point of it is
# 6 mm from the cloth.
for out in [0.04 + 0.01 * k for k in range(40)]:
    spot = centre + Vector((math.cos(SPOT), math.sin(SPOT), 0.0)) * (heap_reach(SPOT) + out)
    shift = Vector((spot.x - grip.x, spot.y - grip.y, 0.0))
    lift = -min(v.z for v in vs)
    for v in vs:
        s = stain_z(v.x + shift.x, v.y + shift.y)
        if s is not None:
            lift = max(lift, s - v.z + 0.0004)
    move = shift + Vector((0.0, 0.0, lift))
    near = min(cloth_tree.find_nearest(v + move)[3] for v in vs)
    if near >= 0.006:
        break
umb.data.transform(Matrix.Translation(move))
print("umbrella tilt", round(math.degrees(best[1]), 2), "lift", round(lift, 4), "out", round(out, 2), "from the cloth", round(near, 4))

hard_ob = C.B.to_object(hard, C.materials())
hard_ob.name = "Hard"

# ---------------------------------------------------------------- one textured part: the cloth, the fringe, the stain
atlas_mat = bpy.data.materials.new("M_WitchMelted")
for ob in (shell, fringe, stain):
    ob.data.materials.clear()
    ob.data.materials.append(atlas_mat)
bpy.ops.object.select_all(action="DESELECT")
for ob in (shell, fringe, stain):
    ob.select_set(True)
bpy.context.view_layer.objects.active = shell
bpy.ops.object.join()
atlas = bpy.context.view_layer.objects.active
atlas.name = "Atlas"
am = atlas.data
if "UVMap" not in am.uv_layers:
    am.uv_layers.new(name="UVMap")
am.uv_layers.active = am.uv_layers["UVMap"]
am.uv_layers["UVMap"].active_render = True
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.select_all(action="SELECT")
bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=0.0015, area_weight=0.0, scale_to_bounds=False)
bpy.ops.object.mode_set(mode="OBJECT")
a_part = [d.value for d in am.attributes["part"].data]
for poly in am.polygons:
    poly.select = a_part[poly.vertices[0]] != 4
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.uv.pack_islands(margin=0.0015, rotate=True)
bpy.ops.object.mode_set(mode="OBJECT")
# The fringe reads one flat colour from a square in the corner, kept clear of the rest: its strands are two or three texels wide,
# so their own islands would take in the black round them and their neighbours at every mip level, and in Unity it showed as a
# dark fuzz round the shawl. Everything else packed into the rest.
PATCH = 0.986
uvd = am.uv_layers["UVMap"].data
for poly in am.polygons:
    fringe_face = a_part[poly.vertices[0]] == 4
    for li in poly.loop_indices:
        if fringe_face:
            p = am.vertices[am.loops[li].vertex_index].co
            uvd[li].uv = (0.989 + 0.008 * ((37 * p.x + 53 * p.y) % 1.0), 0.989 + 0.008 * ((61 * p.z + 17 * p.x) % 1.0))
        else:
            uvd[li].uv = (uvd[li].uv[0] * (PATCH - 0.002), uvd[li].uv[1] * (PATCH - 0.002))
print("atlas tris", sum(len(p.vertices) - 2 for p in am.polygons))


# The bake material: everything from the part, where on the garment a point is, and how near the floor.
def node(nt, kind, loc, **inputs):
    n = nt.nodes.new(kind)
    n.location = loc
    for k, v in inputs.items():
        setattr(n, k, v)
    return n


def math_node(nt, op, a, b=None, loc=(0, 0), clamp=False):
    n = node(nt, "ShaderNodeMath", loc, operation=op, use_clamp=clamp)
    for k, x in enumerate((a, b)):
        if x is None:
            continue
        if isinstance(x, (int, float)):
            n.inputs[k].default_value = x
        else:
            nt.links.new(x, n.inputs[k])
    return n.outputs[0]


def mix(nt, fac, a, b, loc=(0, 0), kind="RGBA"):
    n = node(nt, "ShaderNodeMix", loc, data_type=kind, blend_type="MIX")
    ia, ib = (6, 7) if kind == "RGBA" else (2, 3)
    nt.links.new(fac, n.inputs[0])
    for k, x in ((ia, a), (ib, b)):
        if isinstance(x, tuple):
            n.inputs[k].default_value = (*x, 1.0) if kind == "RGBA" else x
        elif isinstance(x, (int, float)):
            n.inputs[k].default_value = x
        else:
            nt.links.new(x, n.inputs[k])
    return n.outputs[2 if kind == "RGBA" else 0]


def band(nt, x, lo, hi):
    """1 where lo < x < hi."""
    return math_node(nt, "MULTIPLY", math_node(nt, "GREATER_THAN", x, lo), math_node(nt, "LESS_THAN", x, hi))


atlas_mat.use_nodes = True
nt = atlas_mat.node_tree
nt.nodes.clear()
out = node(nt, "ShaderNodeOutputMaterial", (1600, 0))
bsdf = node(nt, "ShaderNodeBsdfPrincipled", (1300, 0))
nt.links.new(bsdf.outputs[0], out.inputs[0])
attr = node(nt, "ShaderNodeAttribute", (-1400, 300), attribute_name="part", attribute_type="GEOMETRY")
pv = attr.outputs["Fac"]
uvn = node(nt, "ShaderNodeUVMap", (-1400, 0), uv_map="Garment")
sep = node(nt, "ShaderNodeSeparateXYZ", (-1200, 0))
nt.links.new(uvn.outputs[0], sep.inputs[0])
geo = node(nt, "ShaderNodeNewGeometry", (-1400, -300))
gsep = node(nt, "ShaderNodeSeparateXYZ", (-1200, -300))
nt.links.new(geo.outputs["Position"], gsep.inputs[0])
z = gsep.outputs[2]
is_dress = band(nt, pv, -0.5, 2.5)
is_skirt = band(nt, pv, -0.5, 0.5)
is_shawl = band(nt, pv, 2.5, 4.5)
is_fringe = band(nt, pv, 3.5, 4.5)
is_stain = band(nt, pv, 4.5, 9.0)
# The dress: brown wool with a faint figured pattern, its dark band 11.5 cm deep at the hem (ART-267), a fine twill.
fig = node(nt, "ShaderNodeTexNoise", (-900, 200))
fig.inputs["Scale"].default_value = 14.0
fig.inputs["Detail"].default_value = 3.0
nt.links.new(uvn.outputs[0], fig.inputs["Vector"])
twill_vec = node(nt, "ShaderNodeVectorMath", (-1000, -100), operation="SCALE")
twill_vec.inputs["Scale"].default_value = 1.0
nt.links.new(uvn.outputs[0], twill_vec.inputs[0])
twill = node(nt, "ShaderNodeTexWave", (-800, -100), wave_type="BANDS", bands_direction="DIAGONAL")
twill.inputs["Scale"].default_value = 420.0
twill.inputs["Distortion"].default_value = 1.5
twill.inputs["Detail"].default_value = 1.0
nt.links.new(twill_vec.outputs[0], twill.inputs["Vector"])
wool = node(nt, "ShaderNodeTexNoise", (-800, -350))
wool.inputs["Scale"].default_value = 260.0
wool.inputs["Detail"].default_value = 6.0
nt.links.new(uvn.outputs[0], wool.inputs["Vector"])
hem = math_node(nt, "MULTIPLY", is_skirt, math_node(nt, "LESS_THAN", sep.outputs[1], 0.115))
dress_col = mix(nt, math_node(nt, "MULTIPLY", fig.outputs["Fac"], 1.0), (0.066, 0.032, 0.018), (0.084, 0.042, 0.024))
dress_col = mix(nt, hem, dress_col, (0.019, 0.013, 0.008))
shawl_col = mix(nt, wool.outputs["Fac"], (0.5, 0.27, 0.022), (0.62, 0.345, 0.03))
shawl_col = mix(nt, is_fringe, shawl_col, (0.52, 0.285, 0.024))
# The stain: deep brown, a little marbled where it ran, its edge darker where it is thinnest.
swirl = node(nt, "ShaderNodeTexNoise", (-800, -600))
swirl.inputs["Scale"].default_value = 5.0
swirl.inputs["Detail"].default_value = 4.0
swirl.inputs["Distortion"].default_value = 2.5
nt.links.new(geo.outputs["Position"], swirl.inputs["Vector"])
ramp = node(nt, "ShaderNodeValToRGB", (-600, -600))
ramp.color_ramp.elements[0].position, ramp.color_ramp.elements[0].color = 0.35, (0.026, 0.012, 0.005, 1)
ramp.color_ramp.elements[1].position, ramp.color_ramp.elements[1].color = 0.7, (0.058, 0.028, 0.011, 1)
nt.links.new(swirl.outputs["Fac"], ramp.inputs[0])
thin = math_node(nt, "SUBTRACT", 1.0, math_node(nt, "DIVIDE", math_node(nt, "SUBTRACT", z, 0.0012), 0.002, clamp=True), clamp=True)
stain_col = mix(nt, math_node(nt, "MULTIPLY", thin, 0.6), ramp.outputs[0], (0.016, 0.008, 0.004))
# Wet: the cloth near the floor soaks up the brown, darker and shinier up to a few centimetres.
wet_noise = node(nt, "ShaderNodeTexNoise", (-800, -850))
wet_noise.inputs["Scale"].default_value = 30.0
nt.links.new(geo.outputs["Position"], wet_noise.inputs["Vector"])
wet = math_node(nt, "SUBTRACT", 1.0, math_node(nt, "DIVIDE", math_node(nt, "SUBTRACT", z, 0.005), 0.012, clamp=True), clamp=True)
wet = math_node(nt, "MULTIPLY", wet, math_node(nt, "ADD", 0.65, math_node(nt, "MULTIPLY", wet_noise.outputs["Fac"], 0.5)), clamp=True)
cloth_col = mix(nt, is_shawl, dress_col, shawl_col)
cloth_col = mix(nt, math_node(nt, "MULTIPLY", wet, 0.55), cloth_col, (0.035, 0.016, 0.007))
col = mix(nt, is_stain, cloth_col, stain_col)
nt.links.new(col, bsdf.inputs["Base Color"])
rough_cloth = mix(nt, is_shawl, 0.86, 0.8, kind="FLOAT")
rough_cloth = mix(nt, wet, rough_cloth, 0.35, kind="FLOAT")
rough_stain = math_node(nt, "ADD", 0.06, math_node(nt, "MULTIPLY", thin, 0.22))
rough = mix(nt, is_stain, rough_cloth, rough_stain, kind="FLOAT")
nt.links.new(rough, bsdf.inputs["Roughness"])
# Relief: the twill and the wool's nap on the cloth, the faintest ripple on the stain.
h_cloth = mix(nt, is_shawl, math_node(nt, "MULTIPLY", twill.outputs["Fac"], 1.0), wool.outputs["Fac"], kind="FLOAT")
ripple = node(nt, "ShaderNodeTexNoise", (-800, -1100))
ripple.inputs["Scale"].default_value = 40.0
nt.links.new(geo.outputs["Position"], ripple.inputs["Vector"])
height = mix(nt, is_stain, h_cloth, ripple.outputs["Fac"], kind="FLOAT")
bump = node(nt, "ShaderNodeBump", (1000, -300))
bump.inputs["Distance"].default_value = 0.0004
bump.inputs["Strength"].default_value = 1.0
nt.links.new(mix(nt, is_stain, 0.6, 0.08, kind="FLOAT"), bump.inputs["Strength"])
nt.links.new(height, bump.inputs["Height"])
nt.links.new(bump.outputs[0], bsdf.inputs["Normal"])


def bake(kind, name, samples=1, float_buffer=False, **kw):
    img = bpy.data.images.new(name, SIZE, SIZE, alpha=False, float_buffer=float_buffer)
    img.colorspace_settings.name = "Non-Color"
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.image = img
    nt.nodes.active = tex
    sc.cycles.samples = samples
    bpy.ops.object.select_all(action="DESELECT")
    atlas.select_set(True)
    bpy.context.view_layer.objects.active = atlas
    bpy.ops.object.bake(type=kind, margin=8, use_clear=True, **kw)
    nt.nodes.remove(tex)
    return img


def read(img):
    """The image's pixels as a float32 array (rows bottom up, as Blender keeps them); the image is freed."""
    buf = np.empty(SIZE * SIZE * 4, np.float32)
    img.pixels.foreach_get(buf)
    bpy.data.images.remove(img)
    return buf.reshape(SIZE, SIZE, 4)


def write(arr, name):
    """Saves an (H, W, 4) array in 0..1 as an 8-bit PNG, the values as they are (no colour transform)."""
    img = bpy.data.images.new(name, SIZE, SIZE, alpha=True, float_buffer=False)
    img.colorspace_settings.name = "Non-Color"
    img.pixels.foreach_set(np.ascontiguousarray(arr, dtype=np.float32).ravel())
    img.filepath_raw = os.path.join(OUT, name + ".png")
    img.file_format = "PNG"
    img.save()
    bpy.data.images.remove(img)


if BAKE:
    import numpy as np
    sc.render.engine = "CYCLES"
    sc.cycles.device = "CPU"
    if not sc.world:
        sc.world = bpy.data.worlds.new("World")
    sc.world.light_settings.distance = 0.12
    # One at a time, freed as soon as read: the machine has little memory to spare while Unity and the other sessions run.
    ao = np.clip(read(bake("AO", "ao", samples=48))[..., 0], 0.0, 1.0).astype(np.float16)
    np.save(os.path.join(OUT, "bake_ao.npy"), ao[::4, ::4])
    corner = int(PATCH * SIZE)          # the fringe's square: its strands baked there on top of each other, painted over flat
    normal = read(bake("NORMAL", "normal", samples=4, normal_space="TANGENT"))
    normal[corner:, corner:] = (0.5, 0.5, 1.0, 1.0)
    write(normal, "T_WitchMelted_Normal")
    del normal
    rough = read(bake("ROUGHNESS", "rough"))
    rough[..., 3] = 1.0 - np.clip(rough[..., 0], 0.0, 1.0)      # URP's mask: metallic in R (none), smoothness in A
    rough[..., :3] = 0.0
    rough[corner:, corner:, 3] = 1.0 - 0.8
    write(rough, "T_WitchMelted_MetallicSmoothness")
    del rough
    base = read(bake("DIFFUSE", "base", float_buffer=True, pass_filter={"COLOR"}))
    lin = np.clip(base[..., :3] * (0.35 + 0.65 * ao[..., None].astype(np.float32)), 0.0, 1.0)
    lin[corner:, corner:] = np.array((0.52, 0.285, 0.024), np.float32) * 0.9     # the shawl's wool a little shaded, as on the shawl
    base[..., :3] = np.where(lin <= 0.0031308, lin * 12.92, 1.055 * np.power(lin, 1 / 2.4) - 0.055)
    base[..., 3] = 1.0
    del lin
    write(base, "T_WitchMelted_BaseColor")
    del base
    print("baked", SIZE)

bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, "preview.blend"))      # with the bake material's inputs, to look at
am.uv_layers.remove(am.uv_layers["Garment"])
for k in [a.name for a in am.attributes if a.name == "part"]:
    am.attributes.remove(am.attributes[k])

# ---------------------------------------------------------------- one object, exported
for ob in (umb, hard_ob):
    for uvl in list(ob.data.uv_layers):
        if uvl.name != "UVMap":
            ob.data.uv_layers.remove(uvl)
bpy.ops.object.select_all(action="DESELECT")
for ob in (atlas, umb, hard_ob):
    ob.select_set(True)
bpy.context.view_layer.objects.active = atlas
bpy.ops.object.join()
final = bpy.context.view_layer.objects.active
final.name = final.data.name = "SM_WitchMelted"
fm = final.data
for p in fm.polygons:
    p.use_smooth = p.material_index == 0 or p.use_smooth
print("final tris", sum(len(p.vertices) - 2 for p in fm.polygons), "materials", [m.name for m in fm.materials])
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, "melted.blend"))
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, "SM_WitchMelted.fbx"), use_selection=True, object_types={"MESH"}, apply_unit_scale=True,
                         apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True, mesh_smooth_type="FACE",
                         bake_anim=False, path_mode="STRIP", colors_type="SRGB", prioritize_active_color=True)
print("exported", os.path.join(OUT, "SM_WitchMelted.fbx"))
