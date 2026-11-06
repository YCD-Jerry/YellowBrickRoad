"""Chapter 8's gifts from Oz (book XVI). Brains: "he mixed with the bran a great many pins and needles", and the Scarecrow's head
"bulged out at the top with brains"; Heart: Oz cut "a small, square hole in the left side of the Tin Woodman's breast", put the
heart in, then "replaced the square of tin, soldering it neatly together where it had been cut"; Courage: from "a square green bottle"
into "a green-gold dish, beautifully carved".

  SM_Pins        Pins: pins and needles through the Scarecrow's hat, on his head bone's mount (origin 0.2 m over the head joint, his axes)
  SM_TinPatch    Patch: the new square of tin and its solder, on the Tin Woodman's chest (origin at the patch's middle, his axes)
  SM_GreenBottle Bottle, Stopper: origin on the floor at its middle, front to kit -y (Unity +z)
  SM_GoldDish    Dish, Courage (what is poured in it): origin on the floor at its middle
The pins and the patch are laid on the characters' own surfaces (their Tripo FBX, rest pose) by rays; those models are only looked at.
Run: blender -b --factory-startup --python ch8_gifts.py -- [--out <folder>] [--sheet <folder>] [--only A,B]
"""
import os
import random
import sys
from math import cos, pi, sin, sqrt, tau

import bpy
from mathutils import Vector, noise
from mathutils.bvhtree import BVHTree

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
sys.path.insert(0, os.path.join(HERE, "..", "ec_city"))
sys.path.insert(0, os.path.join(HERE, "..", "ch7"))
import ec_blend as B
import ec_kit
from ec_city import bake_ao
from ec_kit import P, lathe
from ch7_shapes import MB, frame, tube, circle, ball, torus

CHARS = os.path.normpath(os.path.join(HERE, "../../../../Assets/_Project/Art/Characters"))
SLOTS = ["GF8_Steel", "GF8_PinRed", "GF8_PinBlack", "GF8_PinWhite", "GF8_PinBlue", "GF8_Tin", "GF8_Solder", "GF8_Glass", "GF8_Cork",
         "GF8_Gold", "GF8_Enamel", "GF8_Courage"]
for _slot in SLOTS:
    if _slot not in ec_kit.M:
        ec_kit.M[_slot] = len(ec_kit.MATERIALS)
        ec_kit.MATERIALS.append(_slot)
LOOK = {"GF8_Steel": (0.72, 0.73, 0.75), "GF8_PinRed": (0.55, 0.03, 0.03), "GF8_PinBlack": (0.02, 0.02, 0.02), "GF8_PinWhite": (0.85, 0.84, 0.8),
        "GF8_PinBlue": (0.05, 0.12, 0.45), "GF8_Tin": (0.7, 0.71, 0.72), "GF8_Solder": (0.42, 0.42, 0.4), "GF8_Glass": (0.02, 0.16, 0.06),
        "GF8_Cork": (0.45, 0.3, 0.16), "GF8_Gold": (0.85, 0.62, 0.22), "GF8_Enamel": (0.03, 0.3, 0.12), "GF8_Courage": (0.36, 0.4, 0.06)}
METAL = {"GF8_Steel", "GF8_Tin", "GF8_Solder", "GF8_Gold"}
CONTEXT = []        # the character a part is laid on, kept in the scene for the sheets, never exported
PLACE = {}          # where a laid-on object sits on its character, for the sheets and the occlusion; it exports at its own origin


def load_char(path):
    """A character in its rest pose; returns a ray tree over its meshes and its armature."""
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=path)
    new = [o for o in bpy.data.objects if o not in before]
    CONTEXT.extend(new)
    arm = next(o for o in new if o.type == "ARMATURE")
    verts, polys = [], []
    dg = bpy.context.evaluated_depsgraph_get()
    for o in new:
        if o.type != "MESH":
            continue
        e = o.evaluated_get(dg)
        me = e.to_mesh()
        base = len(verts)
        verts += [o.matrix_world @ v.co for v in me.vertices]
        polys += [tuple(base + i for i in p.vertices) for p in me.polygons]
        e.to_mesh_clear()
    return BVHTree.FromPolygons(verts, polys), arm


def joint(arm, name):
    return arm.matrix_world @ arm.data.bones[name].head_local


# ---------------------------------------------------------------- brains: pins and needles

def pins_parts():
    rng = random.Random(16)
    tree, arm = load_char(os.path.join(CHARS, "Scarecrow", "SK_Scarecrow.fbx"))
    origin = joint(arm, "mixamorig:Head") + Vector((0.0, 0.0, 0.2))
    PLACE["Pins"] = origin
    mb = MB("Pins")
    heads = ["GF8_Steel"] * 5 + ["GF8_PinRed"] * 2 + ["GF8_PinBlack"] * 2 + ["GF8_PinWhite", "GF8_PinBlue"]

    def axis_at(z):
        """The middle of the hat's cone at height z: the mean of where rays from all round meet it."""
        guess = Vector((origin.x, origin.y, z))
        hits = []
        for k in range(24):
            d = Vector((cos(tau * k / 24), sin(tau * k / 24), 0.0))
            loc, _, _, _ = tree.ray_cast(guess + d * 0.6, -d)
            if loc is not None:
                hits.append(loc)
        return sum(hits, Vector()) / len(hits) if hits else guess

    made = 0
    while made < 56:
        z = origin.z + rng.uniform(0.06, 0.17)
        th = rng.uniform(0.0, tau)
        c = axis_at(z)
        d = Vector((cos(th), sin(th), 0.0))
        loc, nrm, _, _ = tree.ray_cast(c + d * 0.6, -d)
        if loc is None or nrm.z < -0.3:
            continue
        r = Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(-1, 1)))
        way = (nrm + Vector((0.0, 0.0, 0.35)) + r * 0.3).normalized()
        out = rng.uniform(0.04, 0.075)
        base = loc - way * 0.018 - origin
        tip = loc + way * out - origin
        if made % 5 < 3:
            # A needle or a pin point first: a spike of steel, sharp at its end.
            tube(mb, [tuple(base), tuple(base.lerp(tip, 0.6)), tuple(tip)], circle(0.0022, 6), "GF8_Steel",
                 scale=lambda i, n: ((1.0, 0.9, 0.06)[i],) * 2)
        else:
            # A pin the other way round: its shank out of the hat and its round head, steel or glass.
            tube(mb, [tuple(base), tuple(tip)], circle(0.002, 6), "GF8_Steel")
            ball(mb, tuple(tip + way * 0.0035), 0.0062, heads[rng.randrange(len(heads))], n=10, rings=6)
        made += 1
    return [("Pins", mb, (0.0, 0.0, 0.0))]


# ---------------------------------------------------------------- heart: the square of new tin

PATCH_C = (0.065, 1.15)       # x, z of its middle on the chest, the Tin Woodman's left (kit +x)
PATCH_HALF = 0.046


def patch_parts():
    tree, arm = load_char(os.path.join(CHARS, "TinWoodman", "SK_TinWoodman.fbx"))
    mb = MB("Patch")

    def on(x, z):
        loc, nrm, _, _ = tree.ray_cast(Vector((x, -2.0, z)), Vector((0.0, 1.0, 0.0)))
        assert loc is not None, ("missed the chest", x, z)
        return loc, nrm.normalized()
    centre, _ = on(*PATCH_C)
    PLACE["Patch"] = centre
    k = 12
    grid = []
    for i in range(k + 1):
        row = []
        for j in range(k + 1):
            x = PATCH_C[0] - PATCH_HALF + 2 * PATCH_HALF * i / k
            z = PATCH_C[1] - PATCH_HALF + 2 * PATCH_HALF * j / k
            row.append(on(x, z))
        grid.append(row)
    o = [[mb.v(*(p + n * 0.0024 - centre)) for p, n in row] for row in grid]
    q = [[mb.v(*(p - n * 0.0006 - centre)) for p, n in row] for row in grid]
    for i in range(k):
        for j in range(k):
            # x then z on a front-facing chest: (dx x dz) points to -y, out of the chest.
            mb.face([o[i][j], o[i + 1][j], o[i + 1][j + 1], o[i][j + 1]], "GF8_Tin", smooth=True)
            mb.face([q[i][j], q[i + 1][j], q[i + 1][j + 1], q[i][j + 1]][::-1], "GF8_Tin", smooth=True)
    ring = [(i, 0) for i in range(k)] + [(k, j) for j in range(k)] + [(i, k) for i in range(k, 0, -1)] + [(0, j) for j in range(k, 0, -1)]
    for a_, b_ in zip(ring, ring[1:] + ring[:1]):
        mb.face([o[a_[0]][a_[1]], q[a_[0]][a_[1]], q[b_[0]][b_[1]], o[b_[0]][b_[1]]], "GF8_Tin")
    # The solder: an uneven bead all round the cut, a little over the edge onto the old tin.
    bead, scl = [], []
    for s, (i, j) in enumerate(ring):
        p, n = grid[i][j]
        bead.append(tuple(p + n * 0.0016 - centre))
        scl.append(1.0 + 0.35 * noise.noise(Vector((s * 0.37, 2.0, 0.0))))
    tube(mb, bead, circle(0.0032, 8), "GF8_Solder", closed=True, scale=lambda i, n: (scl[i],) * 2, normals=[tuple(grid[i][j][1]) for i, j in ring])
    # Where the iron was held longest: a few blobs on the bead.
    for s in (3, 17, 29, 41):
        i, j = ring[s]
        p, n = grid[i][j]
        ball(mb, tuple(p + n * 0.0025 - centre), 0.0042, "GF8_Solder", n=10, rings=6, squash=0.7)
    chest = joint(arm, "mixamorig:Spine1")
    upper = joint(arm, "mixamorig:Spine2")
    for nm, j_ in (("Spine1", chest), ("Spine2", upper)):
        d = centre - j_
        print(f"PATCH from {nm}: kit {tuple(round(c, 4) for c in d)} Unity {(round(-d.x, 4), round(d.z, 4), round(-d.y, 4))}")
    return [("Patch", mb, (0.0, 0.0, 0.0))]


# ---------------------------------------------------------------- courage: the square green bottle and the carved dish

def rsquare(half, e, n=48):
    """A square with rounded corners (superellipse, exponent e; 2 is a circle)."""
    out = []
    for i in range(n):
        a = tau * (i + 0.5) / n
        c, s = cos(a), sin(a)
        r = half / (abs(c) ** e + abs(s) ** e) ** (1.0 / e)
        out.append((r * c, r * s))
    return out


def loft(mb, rings, mat, cap_bottom=True, cap_top=True):
    """Rings of (z, [(x, y)...]) stacked; faces out, caps fanned."""
    rows = [[mb.v(x, y, z) for x, y in pts] for z, pts in rings]
    n = len(rows[0])
    for r0, r1 in zip(rows, rows[1:]):
        for i in range(n):
            i1 = (i + 1) % n
            mb.face([r0[i], r0[i1], r1[i1], r1[i]], mat, smooth=True)
    if cap_bottom:
        c = mb.v(0.0, 0.0, rings[0][0])
        for i in range(n):
            mb.face([c, rows[0][(i + 1) % n], rows[0][i]], mat, smooth=False)
    if cap_top:
        c = mb.v(0.0, 0.0, rings[-1][0])
        for i in range(n):
            mb.face([c, rows[-1][i], rows[-1][(i + 1) % n]], mat, smooth=False)


def bottle_parts():
    glass, stopper = MB("Bottle"), MB("Stopper")
    # Height, half-width, squareness: a square body with rounded corners, square shoulders into a round neck, a lip.
    prof = [(0.0, 0.041, 8.0), (0.004, 0.045, 8.0), (0.012, 0.0465, 8.0), (0.19, 0.0465, 8.0), (0.2, 0.0455, 7.0), (0.212, 0.04, 5.0),
            (0.222, 0.03, 3.5), (0.23, 0.019, 2.4), (0.236, 0.0145, 2.0), (0.268, 0.0135, 2.0), (0.27, 0.0175, 2.0), (0.278, 0.0178, 2.0),
            (0.281, 0.0155, 2.0)]
    loft(glass, [(z, rsquare(h, e)) for z, h, e in prof], "GF8_Glass")
    # A cork stopper with a waxed top.
    lathe(stopper, P("GF8_Cork").to(0.0, 0.262).to(0.0118, 0.262).to(0.0126, 0.281).brk().to(0.0152, 0.282).to(0.0158, 0.296).brk().to(0.012, 0.3)
          .to(0.0, 0.301), 18)
    return [("Bottle", glass, (0.0, 0.0, 0.0)), ("Stopper", stopper, (0.0, 0.0, 0.0))]


def dish_parts():
    dish, drink = MB("Dish"), MB("Courage")
    # A shallow gold bowl on a foot, carved outside in twelve lobes, a band of green enamel under the scalloped rim.
    lobes = lambda th, z: 1.0 + (0.035 * max(0.0, cos(12 * th)) ** 0.6 if 0.02 < z < 0.058 else 0.0)
    lathe(dish, P("GF8_Gold").to(0.0, 0.0).to(0.045, 0.0).brk().to(0.047, 0.004).to(0.042, 0.008).to(0.03, 0.014).to(0.028, 0.02)
          .to(0.06, 0.026).to(0.085, 0.036).to(0.1, 0.047).to(0.108, 0.056).brk().m("GF8_Enamel").to(0.111, 0.058).to(0.112, 0.064).brk()
          .m("GF8_Gold").to(0.114, 0.066).to(0.116, 0.07).brk().to(0.111, 0.071).brk().to(0.104, 0.064).to(0.09, 0.054).to(0.06, 0.041)
          .to(0.03, 0.036).to(0.0, 0.035), 72, rf=lobes)
    # The scallops on the rim: little gold beads all round.
    for k in range(24):
        a = tau * (k + 0.5) / 24
        ball(dish, (0.1145 * cos(a), 0.1145 * sin(a), 0.0705), 0.0042, "GF8_Gold", n=8, rings=5)
    # The carving: a leaf of green enamel between each two lobes on the bowl's outside, edged and veined in gold.
    wall = [(0.055, 0.02506), (0.06, 0.026), (0.085, 0.036), (0.1, 0.047), (0.106, 0.05375)]
    seg = [sqrt((b[0] - a[0]) ** 2 + (b[1] - a[1]) ** 2) for a, b in zip(wall, wall[1:])]

    def on_wall(t, off):
        """(r, z) a fraction t of the way up the outer wall, `off` out of it."""
        d = t * sum(seg)
        for (a, b), ln in zip(zip(wall, wall[1:]), seg):
            if d <= ln or b is wall[-1]:
                f = min(d / ln, 1.0)
                nr, nz = (b[1] - a[1]) / ln, -(b[0] - a[0]) / ln
                return a[0] + (b[0] - a[0]) * f + nr * off, a[1] + (b[1] - a[1]) * f + nz * off
            d -= ln

    def leaf_at(c, t, s, off):
        r, z = on_wall(t, off)
        th = c + s * 0.1 * max(sin(pi * t), 0.0) ** 0.8
        return Vector((r * cos(th), r * sin(th), z))
    for k in range(12):
        c = tau * (k + 0.5) / 12
        rows = [[leaf_at(c, i / 10, -1 + 2 * j / 4, 0.0007) for j in range(5)] for i in range(11)]
        idx = [[dish.v(*p) for p in row] for row in rows]
        for i in range(10):
            for j in range(4):
                q = [idx[i][j], idx[i + 1][j], idx[i + 1][j + 1], idx[i][j + 1]]
                pa, pb, pc = rows[i][j], rows[i + 1][j], rows[i + 1][j + 1]
                out = Vector((cos(c), sin(c), -0.3))
                dish.face(q if (pb - pa).cross(pc - pa).dot(out) > 0 else q[::-1], "GF8_Enamel", smooth=True)
        for s, rad in ((-1, 0.0011), (1, 0.0011), (0, 0.0007)):
            tube(dish, [tuple(leaf_at(c, i / 10, s, 0.0004)) for i in range(11)], circle(rad, 5), "GF8_Gold")
    # What Oz pours in: a disc of it at two-thirds of the depth.
    r_top = 0.083
    lathe(drink, P("GF8_Courage").to(0.0, 0.0505).to(r_top, 0.0505).brk().to(r_top - 0.003, 0.046).to(0.0, 0.046), 48)
    return [("Dish", dish, (0.0, 0.0, 0.0)), ("Courage", drink, (0.0, 0.0, 0.0))]


# ---------------------------------------------------------------- build, look, export

PARTS = {"SM_Pins": (pins_parts, 0.15), "SM_TinPatch": (patch_parts, 0.1), "SM_GreenBottle": (bottle_parts, 0.15), "SM_GoldDish": (dish_parts, 0.12)}


def materials():
    out = []
    for name in ec_kit.MATERIALS:
        m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
        m.use_nodes = True
        b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        b.inputs["Base Color"].default_value = (*LOOK.get(name, (0.5, 0.5, 0.5)), 1)
        b.inputs["Roughness"].default_value = {"GF8_Steel": 0.2, "GF8_Tin": 0.25, "GF8_Solder": 0.45, "GF8_Gold": 0.25, "GF8_Glass": 0.05,
                                               "GF8_Enamel": 0.15, "GF8_Courage": 0.08}.get(name, 0.2 if name.startswith("GF8_Pin") else 0.8)
        b.inputs["Metallic"].default_value = 1.0 if name in METAL else 0.0
        out.append(m)
    return out


def build(part):
    B.clean_scene()
    CONTEXT.clear()
    PLACE.clear()
    mats = materials()
    obs = []
    for name, mb, at in PARTS[part][0]():
        ob = B.to_object(mb, mats)
        ob.name = ob.data.name = name
        obs.append(ob)
        print(f"{part}/{name}: {mb.tris} tris")
    for ob in obs:
        if ob.name in PLACE:
            ob.location = PLACE[ob.name]
    bpy.context.view_layer.update()
    return obs


VIEWS = {"SM_Pins": [("front", (0.0, -1.3, 1.55), (0.0, 0.0, 1.5)), ("q", (0.8, -0.9, 1.75), (0.0, 0.0, 1.52)), ("close", (0.25, -0.38, 1.62), (0.02, 0.0, 1.55)),
                     ("back", (-0.7, 1.0, 1.7), (0.0, 0.0, 1.52))],
         "SM_TinPatch": [("front", (0.0, -1.0, 1.2), (0.0, 0.0, 1.12)), ("close", (0.12, -0.42, 1.18), (0.06, -0.12, 1.15)), ("raking", (0.45, -0.3, 1.2), (0.06, -0.12, 1.15))],
         "SM_GreenBottle": [("front", (0.0, -0.75, 0.22), (0.0, 0.0, 0.14)), ("q", (0.45, -0.55, 0.4), (0.0, 0.0, 0.14))],
         "SM_GoldDish": [("q", (0.3, -0.35, 0.3), (0.0, 0.0, 0.035)), ("top", (0.05, -0.12, 0.42), (0.0, 0.0, 0.04)), ("side", (0.0, -0.5, 0.06), (0.0, 0.0, 0.04))]}


def shoot(obs, folder, part):
    os.makedirs(folder, exist_ok=True)
    bpy.ops.mesh.primitive_plane_add(size=20, location=(0.0, 0.0, 0.0))
    g = bpy.context.object
    gm = bpy.data.materials.new("Ground")
    gm.use_nodes = True
    next(n for n in gm.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (0.4, 0.34, 0.28, 1)
    g.data.materials.append(gm)
    B.sky_world(top=(0.5, 0.5, 0.52), horizon=(0.8, 0.74, 0.66), strength=1.0)
    B.sun(azimuth_deg=210, elevation_deg=40, energy=3.0)
    for tag, eye, target in VIEWS[part]:
        B.camera(eye, target, 50.0)
        bpy.context.scene.camera.data.clip_start = 0.01      # the close views stand a few centimetres off
        B.render(f"{folder}/{part}_{tag}.png", 720, 720, 24)


def export(obs, out, part):
    os.makedirs(out, exist_ok=True)
    B.sky_world(strength=1.0)
    for ob in obs:
        bake_ao(ob, samples=24, distance=PARTS[part][1])
    # Exported at their own origins: the mounts give their places.
    for ob in obs:
        ob.location = (0.0, 0.0, 0.0)
    bpy.context.view_layer.update()
    bpy.ops.object.select_all(action="DESELECT")
    for ob in obs:
        ob.select_set(True)
    path = os.path.join(out, part + ".fbx")
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"MESH"}, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                             mesh_smooth_type="FACE", bake_anim=False, path_mode="STRIP", colors_type="SRGB", prioritize_active_color=True)
    print(part, round(os.path.getsize(path) / 1048576, 2), "MB")


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    only = args[args.index("--only") + 1].split(",") if "--only" in args else None
    for part in PARTS:
        if only and part not in only:
            continue
        if "--out" in args:
            export(build(part), args[args.index("--out") + 1], part)
        if "--sheet" in args:
            shoot(build(part), args[args.index("--sheet") + 1], part)
