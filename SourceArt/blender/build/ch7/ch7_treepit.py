"""The pit round the tall tree in the Witch's yard (N-237, Chapter 7's order of 2026-11-07, the commander's word): it grows out of
earth, not out of the flagstones.

  Rim   A ring of kerb stones round a pit 2.6 m across inside: thirteen curved stones, every one its own length, width and height
        (8 to 12 cm above the flags), worn (their tops uneven, their arrises rounded off and chipped here and there), in the
        yard's own flag stone (C7_Flag_A/B/C), the joints between them pointed with the yard's dust (C7_Dust), set deep (their feet
        16 cm down) so the cut flags round them never show.
  Soil  Earth 3 cm below the flags (4.5 at its lowest, by the stones): a little raised toward the trunk, uneven, grainy, with clods,
        a few pebbles, fallen leaves from the tree (its golds) and bits of dry grass; one textured material (M_TreePitSoil), baked
        here. Not the 5 cm asked for: Chapter 7's waste (Environment/Waste/Ground) has its top at the yard's 0, only 4.8 cm under the
        flags' top, and comes up through anything lower; every point of the earth stays 2 mm and more above it.

Origin at the pit's middle on the flags' top (y = 0 is the flags' surface; the yard's flags stand 0.04 to 0.065 above the yard's
own 0, so it goes at about y 0.05), +Y up, metres. Two objects, Rim and Soil; colliders are Chapter 7's (a box for the rim).
Round, so its turn does not matter. Run:
  blender -b --factory-startup --python ch7_treepit.py -- --out <folder> [--size 4096] [--nobake] [--sheet <folder>] [--tree <SM_TallTree.fbx>]
"""
import math
import os
import random
import sys
from math import cos, exp, pi, sin, sqrt, tau

import bmesh
import bpy
from mathutils import Matrix, Vector, noise

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import ch7_castle as C   # the castle's slots and its kit # noqa: E402
from ch7_castle import B, MB, oquad, bake_ao      # noqa: E402
from ch7_shapes import tube                       # noqa: E402

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
OUT = args[args.index("--out") + 1] if "--out" in args else None
SHEET = args[args.index("--sheet") + 1] if "--sheet" in args else None
TREE = args[args.index("--tree") + 1] if "--tree" in args else None
SIZE = int(args[args.index("--size") + 1]) if "--size" in args else 4096
BAKE = "--nobake" not in args

R_IN = 1.30          # the pit's inside, 2.6 m across
GAP = 0.012          # the joints between the kerb stones
ZB = -0.16           # the stones' feet
SOIL = -0.032        # the earth below the flags (the waste's top 0.048 down: the earth's lowest point, -0.0457, stays above it)
R_SOIL = R_IN + 0.035  # the earth runs in under the stones' inner faces
TRUNK = 0.42         # nothing lies closer to the middle than this: the trunk and its root flare stand there
rng = random.Random(237)


def smoothstep(a, b, x):
    t = min(1.0, max(0.0, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)


def wear(x, y, s, seed=0.0):
    return noise.fractal(Vector((x * s + seed, y * s - seed, 0.37 * s + seed)), 0.6, 2.0, 4)


def gquad(mb, ids, mat, hint, smooth=True):
    p = [Vector(mb.vx[i]) for i in ids]
    if (p[1] - p[0]).cross(p[2] - p[0]).dot(Vector(hint)) < 0:
        ids = list(reversed(ids))
    mb.face(ids, mat, smooth=smooth)


def grid(mb, rows, mat, hint, smooth=True):
    """Quads between consecutive rows of points, sharing their vertices (smooth across them); hint(i, j) faces them."""
    ids = [[mb.v(*p) for p in row] for row in rows]
    for i in range(len(rows) - 1):
        for j in range(len(rows[i]) - 1):
            gquad(mb, [ids[i][j], ids[i][j + 1], ids[i + 1][j + 1], ids[i + 1][j]], mat, hint(i, j), smooth)
    return ids


# ---------------------------------------------------------------- the rim

def kerb(mb, a0, a1, srng):
    """One curved kerb stone from angle a0 to a1."""
    ri = R_IN + srng.uniform(-0.006, 0.006)
    w = srng.uniform(0.2, 0.25)
    ro = ri + w
    zt = srng.uniform(0.08, 0.12)
    slope = srng.uniform(-0.012, 0.012)           # one end a little higher than the other
    lean = srng.uniform(0.0, 0.008)               # the outer edge worn lower, walked on
    ci, co, ce = srng.uniform(0.02, 0.034), srng.uniform(0.015, 0.026), srng.uniform(0.012, 0.022)
    mat = srng.choice(("C7_Flag_A", "C7_Flag_A", "C7_Flag_B", "C7_Flag_C"))
    seed = srng.uniform(0, 100)
    # Chips off its arrises: (angle, on the inner or outer arris, reach, depth).
    chips = [(srng.uniform(a0, a1), srng.choice((ri, ro)), srng.uniform(0.025, 0.07), srng.uniform(0.005, 0.016)) for _ in range(srng.randint(2, 4))]
    # And its ends' corners knocked round.
    for a in (a0, a1):
        for r in (ri, ro):
            if srng.random() < 0.5:
                chips.append((a, r, srng.uniform(0.03, 0.05), srng.uniform(0.005, 0.01)))
    m = max(6, int((a1 - a0) * ro / 0.025))
    K = 6

    def dent(x, y):
        d = 0.0
        for ca, cr, rad, depth in chips:
            q = sqrt((x - cr * cos(ca)) ** 2 + (y - cr * sin(ca)) ** 2)
            if q < rad:
                d += depth * (1 - (q / rad) ** 2) ** 2
        return d

    def ztop(r, a):
        t = (a - a0) / (a1 - a0)
        x, y = r * cos(a), r * sin(a)
        return (zt + slope * (t - 0.5) - lean * (r - ri) / w + 0.0035 * wear(x, y, 4.0, seed) + 0.0025 * wear(x, y, 12.0, seed)
                + 0.0012 * wear(x, y, 40.0, seed) - dent(x, y))

    def row(r, inset, zfn):
        b0, b1 = a0 + inset / r, a1 - inset / r
        return [(r * cos(b0 + (b1 - b0) * j / m), r * sin(b0 + (b1 - b0) * j / m), zfn(r, b0 + (b1 - b0) * j / m)) for j in range(m + 1)]

    radii = [ri + ci + (w - ci - co) * i / (K - 1) for i in range(K)]
    tops = [row(r, ce, ztop) for r in radii]
    edge_in = row(ri, 0.0, lambda r, a: ztop(ri + ci, a) - 0.85 * ci - 0.7 * dent(r * cos(a), r * sin(a)))
    edge_out = row(ro, 0.0, lambda r, a: ztop(ro - co, a) - 0.85 * co - 0.7 * dent(r * cos(a), r * sin(a)))
    foot_in = row(ri, 0.0, lambda r, a: ZB)
    foot_out = row(ro, 0.0, lambda r, a: ZB)
    # Its faces not dead true: each a few millimetres in and out, as a hand-dressed stone is.
    def bulge(rw, sign):
        for i, p in enumerate(rw):
            k = 1.0 + sign * 0.0035 * wear(p[0], p[1], 6.0, seed + 5.0) / sqrt(p[0] ** 2 + p[1] ** 2)
            rw[i] = (p[0] * k, p[1] * k, p[2])
    for rw, sign in ((edge_in, -1.0), (foot_in, -1.0), (edge_out, 1.0), (foot_out, 1.0)):
        bulge(rw, sign)
    out = lambda p: (p[0], p[1], 0.0)
    grid(mb, tops, mat, lambda i, j: (0, 0, 1))
    grid(mb, [edge_in, tops[0]], mat, lambda i, j: (-edge_in[j][0], -edge_in[j][1], 1.0))
    grid(mb, [tops[-1], edge_out], mat, lambda i, j: (edge_out[j][0], edge_out[j][1], 1.0))
    grid(mb, [foot_in, edge_in], mat, lambda i, j: (-foot_in[j][0], -foot_in[j][1], 0.0))
    grid(mb, [edge_out, foot_out], mat, lambda i, j: out(foot_out[j]))
    for j, s in ((0, -1.0), (m, 1.0)):
        a = a0 if j == 0 else a1
        tang = (-sin(a) * s, cos(a) * s, 0.0)
        oquad(mb, [foot_in[j], foot_out[j], edge_out[j], edge_in[j]], mat, tang)
        cap = [edge_in[j]] + [t[j] for t in tops] + [edge_out[j]]
        for k in range(1, len(cap) - 1):
            oquad(mb, [cap[0], cap[k], cap[k + 1]], mat, (tang[0], tang[1], 0.6))
    return ri, ro, zt


def joint(mb, a, srng):
    """The pointing in the joint at angle a: dust a little below the stones' tops, its sides inside the stones."""
    z1 = srng.uniform(0.035, 0.055)
    r0, r1 = R_IN + 0.012, R_IN + 0.19
    h0, h1 = (GAP / 2 + 0.008) / r0, (GAP / 2 + 0.008) / r1
    p = lambda r, h, z: (r * cos(a + h), r * sin(a + h), z)
    top = [p(r0, -h0, z1), p(r0, h0, z1), p(r1, h1, z1), p(r1, -h1, z1)]
    oquad(mb, top, "C7_Dust", (0, 0, 1))
    oquad(mb, [p(r0, -h0, ZB + 0.02), p(r0, h0, ZB + 0.02), top[1], top[0]], "C7_Dust", (-cos(a), -sin(a), 0))
    oquad(mb, [p(r1, -h1, ZB + 0.02), p(r1, h1, ZB + 0.02), top[2], top[3]], "C7_Dust", (cos(a), sin(a), 0))


def rim():
    mb = MB("Rim")
    lengths = [rng.uniform(0.8, 1.25) for _ in range(13)]
    total = sum(lengths)
    a = rng.uniform(0, tau)
    r_mid = R_IN + 0.11
    half = GAP / 2 / r_mid
    ends, outer = [], []
    for L in lengths:
        b = a + tau * L / total
        _, ro, _ = kerb(mb, a + half, b - half, random.Random(rng.random()))
        outer.append(ro)
        ends.append(b)
        a = b
    for b in ends:
        joint(mb, b, rng)
    print("rim: stones", len(lengths), "outer radius", round(min(outer), 3), "..", round(max(outer), 3), "tris", mb.tris)
    return mb


# ---------------------------------------------------------------- the soil

def soil_z(x, y):
    r = sqrt(x * x + y * y)
    return (SOIL + 0.011 * exp(-(r / 0.75) ** 2) - 0.006 * smoothstep(0.95, 1.3, r)
            + 0.0055 * wear(x, y, 2.4, 3.0) + 0.004 * wear(x, y, 8.0, 7.0) + 0.002 * wear(x, y, 22.0, 11.0))


def ground():
    """The earth: a disc in rings 1.8 cm apart, its foot run in under the stones."""
    bm = bmesh.new()
    M, N = 320, 110
    centre = bm.verts.new((0.0, 0.0, soil_z(0.0, 0.0)))
    rings = []
    for k in range(1, N + 1):
        r = R_SOIL * k / N
        rings.append([bm.verts.new((r * cos(tau * j / M), r * sin(tau * j / M), soil_z(r * cos(tau * j / M), r * sin(tau * j / M)))) for j in range(M)])
    for j in range(M):
        bm.faces.new((centre, rings[0][j], rings[0][(j + 1) % M]))
    for a, b in zip(rings, rings[1:]):
        for j in range(M):
            bm.faces.new((a[j], b[j], b[(j + 1) % M], a[(j + 1) % M]))
    bm.normal_update()
    for f in bm.faces:
        if f.normal.z < 0:
            f.normal_flip()
    me = bpy.data.meshes.new("Ground")
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new("Ground", me)
    bpy.context.scene.collection.objects.link(ob)
    return ob


def spots(n, r0, r1, apart, avoid=()):
    """n places in the ring r0..r1 at least `apart` from each other and from `avoid`."""
    got = []
    tries = 0
    while len(got) < n and tries < n * 400:
        tries += 1
        r = sqrt(rng.uniform(r0 * r0, r1 * r1))
        a = rng.uniform(0, tau)
        p = (r * cos(a), r * sin(a))
        if all((p[0] - q[0]) ** 2 + (p[1] - q[1]) ** 2 > apart * apart for q in got + list(avoid)):
            got.append(p)
    return got


def lumps(spec, part):
    """Clods or pebbles: (x, y, size, squash) each an icosphere knocked out of round, half sunk."""
    bm = bmesh.new()
    for x, y, s, squash in spec:
        sub = bmesh.new()
        bmesh.ops.create_icosphere(sub, subdivisions=2 if s > 0.025 else (1 if s > 0.008 else 0), radius=1.0)
        seed = rng.uniform(0, 100)
        rough = 0.28 if part == 1 else 0.12
        turn = Matrix.Rotation(rng.uniform(0, tau), 3, "Z") @ Matrix.Rotation(rng.uniform(-0.3, 0.3), 3, "X")
        for v in sub.verts:
            d = v.co.copy()
            k = 1.0 + rough * noise.noise(d * 1.7 + Vector((seed, seed, seed))) + 0.5 * rough * noise.noise(d * 4.1 + Vector((seed, 0, 0)))
            v.co = turn @ Vector((d.x * k * s, d.y * k * s * rng.uniform(0.75, 1.0), d.z * k * s * squash))
        sink = soil_z(x, y) + s * squash * 0.25
        for v in sub.verts:
            v.co += Vector((x, y, sink))
        tmp = bpy.data.meshes.new("tmp")
        sub.to_mesh(tmp)
        sub.free()
        bm.from_mesh(tmp)
        bpy.data.meshes.remove(tmp)
    me = bpy.data.meshes.new("Lumps%d" % part)
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new(me.name, me)
    bpy.context.scene.collection.objects.link(ob)
    return ob


LEAF_TONES = [(0.96, 0.68, 0.1), (0.98, 0.76, 0.14), (0.9, 0.58, 0.07), (0.86, 0.5, 0.06), (0.62, 0.36, 0.1)]   # the tree's, and one gone brown


def leaves(places):
    """Fallen leaves from the tree, lying on the earth, their sides curled up a little along the midrib; 'tone' which colour."""
    vs, fs, uv, tone = [], [], [], []
    NL, NW = 9, 5
    for x, y in places:
        L = rng.uniform(0.06, 0.1)
        W = L * rng.uniform(0.5, 0.7)
        yaw = rng.uniform(0, tau)
        cup = rng.uniform(0.08, 0.2)
        curl = rng.uniform(-0.15, 0.25)
        t_idx = rng.randrange(len(LEAF_TONES))
        fwd, side = Vector((cos(yaw), sin(yaw), 0)), Vector((-sin(yaw), cos(yaw), 0))
        base = len(vs)
        for i in range(NL + 1):
            t = i / NL
            hw = 0.5 * W * sin(pi * t) ** 0.75 * (1.0 - 0.25 * t) + 0.002
            for k in range(NW + 1):
                s = -1.0 + 2.0 * k / NW
                p = Vector((x, y, 0.0)) + fwd * (L * (t - 0.4)) + side * (s * hw)
                lift = cup * abs(s) * hw + curl * L * (t - 0.45) ** 2
                p.z = max(soil_z(p.x, p.y) + 0.0015, soil_z(x, y) + 0.002 + lift)
                vs.append(p)
                uv.append((t, 0.5 + 0.5 * s))
                tone.append(t_idx)
        for i in range(NL):
            for k in range(NW):
                a = base + i * (NW + 1) + k
                fs.append((a, a + 1, a + NW + 2, a + NW + 1))
    me = bpy.data.meshes.new("Leaves")
    me.from_pydata([tuple(v) for v in vs], [], fs)
    lay = me.uv_layers.new(name="Part")
    for poly in me.polygons:
        for li in poly.loop_indices:
            lay.data[li].uv = uv[me.loops[li].vertex_index]
    me.attributes.new("tone", "INT", "POINT").data.foreach_set("value", tone)
    me.update()
    for poly in me.polygons:
        if poly.normal.z < 0:
            poly.flip()
    ob = bpy.data.objects.new("Leaves", me)
    bpy.context.scene.collection.objects.link(ob)
    return ob


def grass(places):
    """Bits of dry grass: thin flat blades lying on the earth."""
    mb = MB("Grass")
    section = [(-0.0014, 0.0), (0.0014, 0.0), (0.0, 0.0007)]
    for x, y in places:
        L = rng.uniform(0.04, 0.1)
        yaw = rng.uniform(0, tau)
        bend = rng.uniform(-0.4, 0.4)
        path = []
        for i in range(7):
            t = i / 6
            a = yaw + bend * t
            q = Vector((x, y, 0)) + Vector((cos(a), sin(a), 0)) * (L * (t - 0.5))
            q.z = soil_z(q.x, q.y) + 0.0009 + 0.006 * sin(pi * t) * rng.uniform(0.0, 1.0)
            path.append(tuple(q))
        tube(mb, path, section, "C7_Dust", caps=True)
    ob = B.to_object(mb, C.materials())
    ob.data.materials.clear()
    return ob


def tagged(ob, part, part_uv=True):
    me = ob.data
    me.attributes.new("part", "INT", "POINT").data.foreach_set("value", [part] * len(me.vertices))
    if "tone" not in me.attributes:
        me.attributes.new("tone", "INT", "POINT").data.foreach_set("value", [0] * len(me.vertices))
    if part_uv and "Part" not in me.uv_layers:
        lay = me.uv_layers.new(name="Part")
        for poly in me.polygons:
            for li in poly.loop_indices:
                v = me.vertices[me.loops[li].vertex_index].co
                lay.data[li].uv = (v.x, v.y)
    for k in [u.name for u in me.uv_layers if u.name not in ("Part",)]:
        me.uv_layers.remove(me.uv_layers[k])
    for p in me.polygons:
        p.use_smooth = True
    return ob


def soil():
    g = tagged(ground(), 0)
    clod_at = spots(70, TRUNK + 0.05, R_IN - 0.06, 0.07)
    crumb_at = spots(720, TRUNK + 0.02, R_IN - 0.02, 0.016, clod_at)
    spec = [(x, y, rng.uniform(0.012, 0.022) if rng.random() < 0.65 else rng.uniform(0.024, 0.045), rng.uniform(0.45, 0.7)) for x, y in clod_at]
    spec += [(x, y, rng.uniform(0.003, 0.0085), rng.uniform(0.5, 0.85)) for x, y in crumb_at]
    clods = tagged(lumps(spec, 1), 1)
    pebble_at = spots(16, TRUNK + 0.05, R_IN - 0.04, 0.1, clod_at)
    pebbles = tagged(lumps([(x, y, rng.uniform(0.007, 0.018), rng.uniform(0.5, 0.8)) for x, y in pebble_at], 2), 2)
    leaf_at = spots(17, TRUNK + 0.08, R_IN - 0.08, 0.16)
    lv = tagged(leaves(leaf_at), 3)
    grass_at = spots(42, TRUNK + 0.04, R_IN - 0.05, 0.06)
    gr = tagged(grass(grass_at), 4)
    mat = bpy.data.materials.new("M_TreePitSoil")
    for ob in (g, clods, pebbles, lv, gr):
        ob.data.materials.clear()
        ob.data.materials.append(mat)
    bpy.ops.object.select_all(action="DESELECT")
    for ob in (g, clods, pebbles, lv, gr):
        ob.select_set(True)
    bpy.context.view_layer.objects.active = g
    bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active
    ob.name = ob.data.name = "Soil"
    print("soil: clods", len(clod_at), "crumbs", len(crumb_at), "pebbles", len(pebble_at), "leaves", len(leaf_at), "grass", len(grass_at),
          "tris", sum(len(p.vertices) - 2 for p in ob.data.polygons))
    return ob, mat


# ---------------------------------------------------------------- the soil's texture

def node(nt, kind, loc=(0, 0), **kw):
    n = nt.nodes.new(kind)
    n.location = loc
    for k, v in kw.items():
        setattr(n, k, v)
    return n


def mathn(nt, op, a, b=None, clamp=False):
    n = node(nt, "ShaderNodeMath", operation=op, use_clamp=clamp)
    for k, x in enumerate((a, b)):
        if x is None:
            continue
        if isinstance(x, (int, float)):
            n.inputs[k].default_value = x
        else:
            nt.links.new(x, n.inputs[k])
    return n.outputs[0]


def mix(nt, fac, a, b, kind="RGBA"):
    n = node(nt, "ShaderNodeMix", data_type=kind, blend_type="MIX")
    ia, ib = (6, 7) if kind == "RGBA" else (2, 3)
    if isinstance(fac, (int, float)):
        n.inputs[0].default_value = fac
    else:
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
    return mathn(nt, "MULTIPLY", mathn(nt, "GREATER_THAN", x, lo), mathn(nt, "LESS_THAN", x, hi))


def lin(c):
    return tuple(v ** 2.2 for v in c)


def soil_material(mat):
    """Everything from the part (and the leaf's tone), where a point is and which way it faces."""
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = node(nt, "ShaderNodeOutputMaterial")
    bsdf = node(nt, "ShaderNodeBsdfPrincipled")
    nt.links.new(bsdf.outputs[0], out.inputs[0])
    pv = node(nt, "ShaderNodeAttribute", attribute_name="part", attribute_type="GEOMETRY").outputs["Fac"]
    tv = node(nt, "ShaderNodeAttribute", attribute_name="tone", attribute_type="GEOMETRY").outputs["Fac"]
    geo = node(nt, "ShaderNodeNewGeometry")
    pos = geo.outputs["Position"]
    nz = node(nt, "ShaderNodeSeparateXYZ")
    nt.links.new(geo.outputs["Normal"], nz.inputs[0])
    puv = node(nt, "ShaderNodeSeparateXYZ")
    nt.links.new(node(nt, "ShaderNodeUVMap", uv_map="Part").outputs[0], puv.inputs[0])
    is_soil, is_clod, is_peb, is_leaf = (band(nt, pv, k - 0.5, k + 0.5) for k in range(4))

    def tex(kind, scale, detail=2.0, **kw):
        n = node(nt, kind, **kw)
        n.inputs["Scale"].default_value = scale
        if "Detail" in n.inputs:
            n.inputs["Detail"].default_value = detail
        nt.links.new(pos, n.inputs["Vector"])
        return n

    # Earth: dark warm brown, mottled, a little damper (darker) in patches, full of grains.
    mott = tex("ShaderNodeTexNoise", 5.0, 4.0).outputs["Fac"]
    damp = tex("ShaderNodeTexNoise", 1.6, 2.0).outputs["Fac"]
    grains = tex("ShaderNodeTexVoronoi", 260.0, feature="F1")
    grain_d = grains.outputs["Distance"]
    grain_c = grains.outputs["Color"]
    gsep = node(nt, "ShaderNodeSeparateColor")
    nt.links.new(grain_c, gsep.inputs[0])
    grit = tex("ShaderNodeTexVoronoi", 600.0, feature="F1")

    def stretch(x, lo, hi):
        """A noise's few tenths round 0.5 spread over 0..1, or it barely tells one place from another."""
        n = node(nt, "ShaderNodeMapRange", clamp=True)
        nt.links.new(x, n.inputs[0])
        n.inputs[1].default_value, n.inputs[2].default_value = lo, hi
        return n.outputs[0]
    fine = stretch(tex("ShaderNodeTexNoise", 90.0, 6.0).outputs["Fac"], 0.36, 0.64)
    finer = stretch(tex("ShaderNodeTexNoise", 320.0, 3.0).outputs["Fac"], 0.36, 0.64)
    earth = mix(nt, stretch(mott, 0.3, 0.7), lin((0.2, 0.13, 0.08)), lin((0.3, 0.2, 0.12)))
    earth = mix(nt, mathn(nt, "MULTIPLY", fine, 0.55), earth, lin((0.38, 0.27, 0.17)))
    earth = mix(nt, mathn(nt, "MULTIPLY", mathn(nt, "SUBTRACT", 1.0, finer), 0.5), earth, lin((0.12, 0.08, 0.05)))
    wet = stretch(damp, 0.5, 0.66)
    earth = mix(nt, mathn(nt, "MULTIPLY", wet, 0.4), earth, lin((0.16, 0.1, 0.06)))
    # Grains: pale dry ones and dark ones, a few millimetres each, in about one cell in three.
    speck = mathn(nt, "MULTIPLY", mathn(nt, "LESS_THAN", grain_d, 0.4), mathn(nt, "GREATER_THAN", gsep.outputs[0], 0.62))
    earth = mix(nt, speck, earth, lin((0.5, 0.4, 0.28)))
    dark = mathn(nt, "MULTIPLY", mathn(nt, "LESS_THAN", grain_d, 0.38), mathn(nt, "LESS_THAN", gsep.outputs[1], 0.25))
    earth = mix(nt, dark, earth, lin((0.08, 0.05, 0.03)))
    sand = mathn(nt, "MULTIPLY", mathn(nt, "LESS_THAN", grit.outputs["Distance"], 0.3), 0.6)
    earth = mix(nt, sand, earth, lin((0.44, 0.35, 0.25)))
    # Clods: the same earth, drier and paler on top where the sun has had them.
    clod = mix(nt, mathn(nt, "MULTIPLY", mathn(nt, "MAXIMUM", nz.outputs[2], 0.0), 0.6), earth, lin((0.36, 0.25, 0.15)))
    # Pebbles: grey-buff stones.
    pmot = tex("ShaderNodeTexNoise", 60.0, 3.0).outputs["Fac"]
    peb = mix(nt, pmot, lin((0.45, 0.4, 0.33)), lin((0.6, 0.54, 0.44)))
    # Leaves: the tone, darker along the midrib and the side veins, browning at the tip and in spots.
    ramp = node(nt, "ShaderNodeValToRGB")
    els = ramp.color_ramp.elements
    els[0].position, els[0].color = 0.0, (*lin(LEAF_TONES[0]), 1)
    els[1].position, els[1].color = 1.0, (*lin(LEAF_TONES[-1]), 1)
    for k, c in enumerate(LEAF_TONES[1:-1], start=1):
        e = els.new(k / (len(LEAF_TONES) - 1))
        e.color = (*lin(c), 1)
    ramp.color_ramp.interpolation = "CONSTANT"
    nt.links.new(mathn(nt, "DIVIDE", mathn(nt, "ADD", tv, 0.5), float(len(LEAF_TONES))), ramp.inputs[0])
    s_abs = mathn(nt, "ABSOLUTE", mathn(nt, "SUBTRACT", puv.outputs[1], 0.5))
    midrib = mathn(nt, "LESS_THAN", s_abs, 0.035)
    veins = mathn(nt, "LESS_THAN", mathn(nt, "FRACT", mathn(nt, "MULTIPLY", mathn(nt, "SUBTRACT", puv.outputs[0], mathn(nt, "MULTIPLY", s_abs, 0.9)), 7.0)), 0.08)
    vein = mathn(nt, "MAXIMUM", midrib, mathn(nt, "MULTIPLY", veins, mathn(nt, "GREATER_THAN", s_abs, 0.05)))
    leaf = mix(nt, mathn(nt, "MULTIPLY", vein, 0.35), ramp.outputs[0], lin((0.45, 0.25, 0.06)))
    brown = mathn(nt, "MAXIMUM", mathn(nt, "MULTIPLY", mathn(nt, "GREATER_THAN", puv.outputs[0], 0.88), 0.6),
                  mathn(nt, "MULTIPLY", mathn(nt, "GREATER_THAN", tex("ShaderNodeTexNoise", 45.0, 2.0).outputs["Fac"], 0.66), 0.5))
    leaf = mix(nt, brown, leaf, lin((0.4, 0.22, 0.08)))
    col = mix(nt, is_clod, earth, clod)
    col = mix(nt, is_peb, col, peb)
    col = mix(nt, is_leaf, col, leaf)
    nt.links.new(col, bsdf.inputs["Base Color"])
    rough = mix(nt, wet, 0.95, 0.86, kind="FLOAT")
    rough = mix(nt, is_peb, rough, 0.6, kind="FLOAT")
    rough = mix(nt, is_leaf, rough, 0.62, kind="FLOAT")
    nt.links.new(rough, bsdf.inputs["Roughness"])
    # Relief: the grains and grit in the earth and clods, the veins on the leaves.
    h_earth = mathn(nt, "ADD", mathn(nt, "MULTIPLY", mathn(nt, "SUBTRACT", 1.0, mathn(nt, "MINIMUM", grain_d, 0.5)), 0.45),
                    mathn(nt, "ADD", mathn(nt, "MULTIPLY", mathn(nt, "SUBTRACT", 1.0, mathn(nt, "MINIMUM", grit.outputs["Distance"], 0.6)), 0.3),
                          mathn(nt, "MULTIPLY", fine, 0.5)))
    height = mix(nt, is_leaf, h_earth, mathn(nt, "SUBTRACT", 1.0, vein), kind="FLOAT")
    bump = node(nt, "ShaderNodeBump")
    bump.inputs["Distance"].default_value = 0.003
    nt.links.new(mix(nt, is_leaf, 0.9, 0.25, kind="FLOAT"), bump.inputs["Strength"])
    nt.links.new(height, bump.inputs["Height"])
    nt.links.new(bump.outputs[0], bsdf.inputs["Normal"])
    return nt


# ---------------------------------------------------------------- bake, export

PATCH = 0.986
GRASS_SRGB = (0.74, 0.6, 0.33)


def atlas_uv(ob):
    """One atlas for the earth, clods, pebbles and leaves; the grass, too thin for its own islands at a distance, reads one flat
    straw colour from a square in the corner (as the Witch's shawl's fringe does)."""
    me = ob.data
    if "UVMap" not in me.uv_layers:
        me.uv_layers.new(name="UVMap")
    me.uv_layers.active = me.uv_layers["UVMap"]
    me.uv_layers["UVMap"].active_render = True
    bpy.ops.object.select_all(action="DESELECT")
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=0.002, area_weight=0.0, scale_to_bounds=False)
    bpy.ops.object.mode_set(mode="OBJECT")
    part = [d.value for d in me.attributes["part"].data]
    for poly in me.polygons:
        poly.select = part[poly.vertices[0]] != 4
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.uv.pack_islands(margin=0.002, rotate=True)
    bpy.ops.object.mode_set(mode="OBJECT")
    uvd = me.uv_layers["UVMap"].data
    for poly in me.polygons:
        g = part[poly.vertices[0]] == 4
        for li in poly.loop_indices:
            if g:
                p = me.vertices[me.loops[li].vertex_index].co
                uvd[li].uv = (0.989 + 0.008 * ((37 * p.x + 53 * p.y) % 1.0), 0.989 + 0.008 * ((61 * p.z + 17 * p.x) % 1.0))
            else:
                uvd[li].uv = (uvd[li].uv[0] * (PATCH - 0.002), uvd[li].uv[1] * (PATCH - 0.002))


def bake_soil(ob, nt):
    import numpy as np
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"
    sc.cycles.device = "CPU"
    if not sc.world:
        sc.world = bpy.data.worlds.new("World")
    sc.world.light_settings.distance = 0.15

    def bake(kind, name, samples=1, float_buffer=False, **kw):
        img = bpy.data.images.new(name, SIZE, SIZE, alpha=False, float_buffer=float_buffer)
        img.colorspace_settings.name = "Non-Color"
        t = nt.nodes.new("ShaderNodeTexImage")
        t.image = img
        nt.nodes.active = t
        sc.cycles.samples = samples
        bpy.ops.object.select_all(action="DESELECT")
        ob.select_set(True)
        bpy.context.view_layer.objects.active = ob
        bpy.ops.object.bake(type=kind, margin=8, use_clear=True, **kw)
        nt.nodes.remove(t)
        return img

    def read(img):
        buf = np.empty(SIZE * SIZE * 4, np.float32)
        img.pixels.foreach_get(buf)
        bpy.data.images.remove(img)
        return buf.reshape(SIZE, SIZE, 4)

    def write(arr, name):
        img = bpy.data.images.new(name, SIZE, SIZE, alpha=True, float_buffer=False)
        img.colorspace_settings.name = "Non-Color"
        img.pixels.foreach_set(np.ascontiguousarray(arr, dtype=np.float32).ravel())
        img.filepath_raw = os.path.join(OUT, name + ".png")
        img.file_format = "PNG"
        img.save()
        bpy.data.images.remove(img)

    corner = int(PATCH * SIZE)
    ao = np.clip(read(bake("AO", "ao", samples=64))[..., 0], 0.0, 1.0).astype(np.float16)
    normal = read(bake("NORMAL", "normal", samples=4, normal_space="TANGENT"))
    normal[corner:, corner:] = (0.5, 0.5, 1.0, 1.0)
    write(normal, "T_TreePitSoil_Normal")
    del normal
    rough = read(bake("ROUGHNESS", "rough"))
    rough[..., 3] = 1.0 - np.clip(rough[..., 0], 0.0, 1.0)      # URP's mask: metallic in R (none), smoothness in A
    rough[..., :3] = 0.0
    rough[corner:, corner:, 3] = 0.25
    write(rough, "T_TreePitSoil_MetallicSmoothness")
    del rough
    base = read(bake("DIFFUSE", "base", float_buffer=True, pass_filter={"COLOR"}))
    lin_ = np.clip(base[..., :3] * (0.3 + 0.7 * ao[..., None].astype(np.float32)), 0.0, 1.0)
    lin_[corner:, corner:] = np.array(lin(GRASS_SRGB), np.float32) * 0.9
    base[..., :3] = np.where(lin_ <= 0.0031308, lin_ * 12.92, 1.055 * np.power(lin_, 1 / 2.4) - 0.055)
    base[..., 3] = 1.0
    del lin_
    write(base, "T_TreePitSoil_BaseColor")
    del base
    print("baked", SIZE)


def export(rim_ob, soil_ob):
    os.makedirs(OUT, exist_ok=True)
    B.sky_world(strength=1.0)
    bake_ao(rim_ob, samples=128, distance=0.5)
    me = soil_ob.data
    for k in [u.name for u in me.uv_layers if u.name != "UVMap"]:
        me.uv_layers.remove(me.uv_layers[k])
    for k in [a.name for a in me.attributes if a.name in ("part", "tone")]:
        me.attributes.remove(me.attributes[k])
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, "treepit.blend"))
    bpy.ops.object.select_all(action="DESELECT")
    rim_ob.select_set(True)
    soil_ob.select_set(True)
    path = os.path.join(OUT, "SM_TreePit.fbx")
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"MESH"}, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
                             axis_forward="-Z", axis_up="Y", bake_space_transform=True, mesh_smooth_type="FACE", bake_anim=False, path_mode="STRIP",
                             colors_type="SRGB", prioritize_active_color=True)
    for ob in (rim_ob, soil_ob):
        print(ob.name, "tris", sum(len(p.vertices) - 2 for p in ob.data.polygons))
    print("exported", path)


# ---------------------------------------------------------------- the review: the yard's flags round it, the tree's stump in it

def review(rim_ob, soil_ob):
    os.makedirs(SHEET, exist_ok=True)
    sc = bpy.context.scene
    # The soil as URP Lit reads its maps.
    m = bpy.data.materials.new("SoilReview")
    nt = m.node_tree
    b = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    tb = nt.nodes.new("ShaderNodeTexImage")
    tb.image = bpy.data.images.load(os.path.join(OUT, "T_TreePitSoil_BaseColor.png"))
    tm = nt.nodes.new("ShaderNodeTexImage")
    tm.image = bpy.data.images.load(os.path.join(OUT, "T_TreePitSoil_MetallicSmoothness.png"))
    tm.image.colorspace_settings.is_data = True
    tm.image.alpha_mode = "CHANNEL_PACKED"
    tn = nt.nodes.new("ShaderNodeTexImage")
    tn.image = bpy.data.images.load(os.path.join(OUT, "T_TreePitSoil_Normal.png"))
    tn.image.colorspace_settings.is_data = True
    nm = nt.nodes.new("ShaderNodeNormalMap")
    inv = nt.nodes.new("ShaderNodeMath")
    inv.operation = "SUBTRACT"
    inv.inputs[0].default_value = 1.0
    nt.links.new(tb.outputs["Color"], b.inputs["Base Color"])
    nt.links.new(tm.outputs["Alpha"], inv.inputs[1])
    nt.links.new(inv.outputs[0], b.inputs["Roughness"])
    nt.links.new(tn.outputs["Color"], nm.inputs["Color"])
    nt.links.new(nm.outputs["Normal"], b.inputs["Normal"])
    soil_ob.data.materials[0] = m
    # The rim's vertex shade on its stone colours (on copies: the review's flags share the slots and have no shade baked).
    for k, src in enumerate(list(rim_ob.data.materials)):
        mat = src.copy()
        rim_ob.data.materials[k] = mat
        t = mat.node_tree
        bb = next(n for n in t.nodes if n.type == "BSDF_PRINCIPLED")
        attr = t.nodes.new("ShaderNodeVertexColor")
        attr.layer_name = "Col"
        mul = t.nodes.new("ShaderNodeMix")
        mul.data_type = "RGBA"
        mul.blend_type = "MULTIPLY"
        mul.inputs[0].default_value = 1.0
        mul.inputs[6].default_value = bb.inputs["Base Color"].default_value
        t.links.new(attr.outputs["Color"], mul.inputs[7])
        t.links.new(mul.outputs[2], bb.inputs["Base Color"])
    # The yard's flags round it (as Chapter 7 will cut them): a flag the rim's circle crosses has its top cut back to 1.47 m from
    # the middle, under the stones; the yard's dust under them all, a ring outside the pit.
    CUT = 1.47
    fm = MB("Flags")
    frng = random.Random(5)
    for i in range(-6, 6):
        for j in range(-6, 6):
            x0, y0 = i * 0.62 + (0.31 if j % 2 else 0.0), j * 0.55
            x1, y1 = x0 + 0.62 - 0.012, y0 + 0.55 - 0.012
            h = frng.uniform(0.045, 0.055)
            fmat = frng.choice(("C7_Flag_A", "C7_Flag_B", "C7_Flag_C"))
            rs = [sqrt(x * x + y * y) for x, y in ((x0, y0), (x1, y0), (x1, y1), (x0, y1))]
            if min(rs) >= CUT:
                C.flag(fm, x0, x1, y0, y1, -0.05, h, fmat, ch=0.025)
            elif max(rs) > CUT:
                n = 12

                def snap(x, y):
                    r = sqrt(x * x + y * y)
                    return (x, y) if r >= CUT else (x * CUT / max(r, 1e-6), y * CUT / max(r, 1e-6))
                rows = [[(*snap(x0 + (x1 - x0) * a / n, y0 + (y1 - y0) * b / n), -0.05 + h) for a in range(n + 1)] for b in range(n + 1)]
                grid(fm, rows, fmat, lambda i, j: (0, 0, 1), smooth=False)
    flags = B.to_object(fm, C.materials())
    dm = MB("Dust")
    for j in range(96):
        a, b = tau * j / 96, tau * (j + 1) / 96
        oquad(dm, [(1.4 * cos(a), 1.4 * sin(a), -0.03), (6 * cos(a), 6 * sin(a), -0.03), (6 * cos(b), 6 * sin(b), -0.03), (1.4 * cos(b), 1.4 * sin(b), -0.03)],
              "C7_Dust", (0, 0, 1))
    B.to_object(dm, C.materials())
    # Chapter 7's waste under it all, its top at the yard's 0 (Environment/Waste/Ground, a sand-coloured box): whatever of the
    # earth went below it would not be seen in the game either.
    wm = MB("Waste")
    oquad(wm, [(-6, -6, -0.048), (6, -6, -0.048), (6, 6, -0.048), (-6, 6, -0.048)], "C7_Dust", (0, 0, 1))
    waste = B.to_object(wm, C.materials())
    sand = bpy.data.materials.new("WasteReview")
    next(n for n in sand.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (*lin((0.78, 0.68, 0.45)), 1)
    waste.data.materials[0] = sand
    if TREE:
        before = set(bpy.data.objects)
        bpy.ops.import_scene.fbx(filepath=TREE)
        for o in set(bpy.data.objects) - before:
            if o.type != "MESH" or o.name.split(".")[0] not in ("Stump", "Trunk"):
                bpy.data.objects.remove(o)
            else:
                o.location.z -= 0.05      # the tree stands on the yard's 0, 5 cm under the flags' top
                bark = bpy.data.materials.new("BarkReview")
                next(n for n in bark.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (*lin((0.42, 0.32, 0.22)), 1)
                o.data.materials.clear()
                o.data.materials.append(bark)
    B.sky_world(top=(0.25, 0.45, 0.9), horizon=(0.75, 0.82, 0.9), strength=1.0)
    B.sun(azimuth_deg=300, elevation_deg=38, energy=3.6)
    tree = [o for o in bpy.data.objects if o.name.split(".")[0] in ("Stump", "Trunk")]
    views = [("q", (3.2, -3.6, 2.4), (0.0, 0.0, 0.0)), ("eye", (0.4, -3.4, 1.45), (0.0, 0.2, 0.0)), ("top", (0.0, -0.05, 5.6), (0.0, 0.0, 0.0)),
             ("close_rim", (1.9, -1.6, 0.55), (1.2, -0.7, 0.03)), ("close_soil", (0.25, -1.45, 0.75), (0.55, -0.55, -0.04))]
    for tag, eye, target in views:
        for o in tree:
            o.hide_render = tag == "top"      # from above the trunk hides it all: the pit alone
        B.camera(eye, target, 35.0)
        B.render(os.path.join(SHEET, f"SM_TreePit_{tag}.png"), 1280, 800, 48)
    print("review", SHEET)


if __name__ == "__main__" and "--review-only" in args:
    # Just the review again, from a finished build's treepit.blend and its textures (--out names that build's folder).
    bpy.ops.wm.open_mainfile(filepath=os.path.join(OUT, "treepit.blend"))
    review(bpy.data.objects["Rim"], bpy.data.objects["Soil"])
elif __name__ == "__main__":
    B.clean_scene()
    rim_mb = rim()
    rim_ob = B.to_object(rim_mb, C.materials())
    rim_ob.name = rim_ob.data.name = "Rim"
    soil_ob, soil_mat = soil()
    if OUT:
        nt = soil_material(soil_mat)
        atlas_uv(soil_ob)
        if BAKE:
            bake_soil(soil_ob, nt)
        export(rim_ob, soil_ob)
        if SHEET and BAKE:
            review(rim_ob, soil_ob)
