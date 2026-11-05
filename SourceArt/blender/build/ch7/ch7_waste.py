"""Chapter 7's waste (the modelling list's item 6). The boulders and stones are Poly Haven's Namaqualand scans (CC0; SourceArt/free_assets_ch7_waste/README.md), cut down and sized.
The sharp stones are cut here, by planes, from cliff_side's rock: nothing in that set has an edge sharp enough for book XII's 'a place with many sharp rocks'.
Run: blender -b --factory-startup --python ch7_waste.py -- --src <downloads> --out <folder> [--only A,B] [--sheet <folder>]"""
import os
import random
import sys
from math import atan2, cos, floor, hypot, pi, radians, sin, tau

import bmesh
import bpy
import numpy as np
from mathutils import Euler, Matrix, Vector, noise

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import ch7_shapes  # the kit's paths
import ec_blend as B
from ec_city import bake_ao

# name: scan, object in it, its longest way across in metres, triangles to keep, how deep it sits in the ground as a share of its height.
SCANS = {
    "SM_WasteBoulder_A": ("namaqualand_boulder_03", None, 3.1, 11000, 0.07),
    "SM_WasteBoulder_B": ("namaqualand_boulder_04", None, 2.5, 10000, 0.07),
    "SM_WasteBoulder_C": ("namaqualand_boulder_05", None, 1.5, 8000, 0.08),
    "SM_WasteBoulder_D": ("namaqualand_boulder_06", None, 1.2, 8000, 0.08),
    "SM_WasteBoulder_E": ("namaqualand_boulder_02", None, 2.6, 15000, 0.05),
    "SM_WasteStone_A": ("namaqualand_stones_01", "namaqualand_stones_01_a_LOD0", 0.42, 900, 0.12),
    "SM_WasteStone_B": ("namaqualand_stones_01", "namaqualand_stones_01_b_LOD0", 0.6, 900, 0.12),
    "SM_WasteStone_C": ("namaqualand_stones_01", "namaqualand_stones_01_c_LOD0", 0.36, 900, 0.12),
    "SM_WasteStone_D": ("namaqualand_stones_01", "namaqualand_stones_01_d_LOD0", 0.5, 900, 0.12),
    "SM_WasteStone_E": ("namaqualand_stones_01", "namaqualand_stones_01_e_LOD0", 0.4, 900, 0.12),
}
TEXTURES = {"namaqualand_boulder_03": "A", "namaqualand_boulder_04": "B", "namaqualand_boulder_05": "C", "namaqualand_boulder_06": "D", "namaqualand_boulder_02": "E", "namaqualand_stones_01": "Stones"}

# name: seed, then each blade of it: height, half width, half depth, how far the tip leans (x, y), where its foot is (x, y), how far it's tipped over (about x, about y, degrees), its turn.
SHARDS = {
    "SM_SharpRock_A": (3, [(2.5, 0.46, 0.2, (0.3, 0.1), 0.0, 0.0, 0, 5, 0), (1.55, 0.36, 0.16, (-0.22, 0.06), 0.46, 0.14, -4, -13, 40), (1.0, 0.3, 0.13, (0.14, -0.1), -0.42, -0.1, 10, 12, 110), (0.62, 0.24, 0.12, (-0.1, 0.08), 0.1, -0.36, 16, -6, 200)]),
    "SM_SharpRock_B": (11, [(1.7, 0.36, 0.17, (-0.24, 0.1), 0.0, 0.0, 3, -5, 0), (1.0, 0.28, 0.13, (0.2, -0.08), -0.32, 0.12, -7, 12, 70), (0.55, 0.2, 0.11, (0.08, 0.1), 0.26, -0.2, 14, -12, 150)]),
    "SM_SharpRock_C": (23, [(1.1, 0.27, 0.12, (0.2, -0.1), 0.0, 0.0, -4, 6, 0), (0.62, 0.2, 0.1, (-0.12, 0.08), 0.22, 0.12, 8, -14, 100)]),
    "SM_SharpRock_D": (37, [(0.68, 0.17, 0.08, (-0.12, 0.06), 0.0, 0.0, 6, 8, 0), (0.34, 0.13, 0.07, (0.05, -0.04), -0.14, -0.08, -14, 16, 60)]),
    "SM_SharpRock_E": (51, [(0.38, 0.11, 0.055, (0.07, 0.04), 0.0, 0.0, 9, -7, 0)]),
}


def set_slot(ob, name):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    ob.data.materials.clear()
    ob.data.materials.append(m)
    return m


def scan_part(src, part):
    """One rock of a scan: cut down, sized, its origin on the ground under its middle, the lowest of it a little under, as a stone lies."""
    pid, pick, across, keep, sink = SCANS[part]
    B.clean_scene()
    bpy.ops.import_scene.fbx(filepath=os.path.join(src, pid, pid + "_2k.fbx"))
    meshes = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    ob = next(o for o in meshes if pick is None or o.name == pick)
    for o in list(bpy.context.scene.objects):
        if o is not ob:
            bpy.data.objects.remove(o)
    bpy.context.view_layer.objects.active = ob
    ob.select_set(True)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    tris = sum(len(p.vertices) - 2 for p in ob.data.polygons)
    d = ob.modifiers.new("Less", "DECIMATE")
    d.ratio = min(1.0, keep / tris)
    bpy.ops.object.modifier_apply(modifier=d.name)
    me = ob.data
    cos_ = [v.co for v in me.vertices]
    low = Vector((min(c.x for c in cos_), min(c.y for c in cos_), min(c.z for c in cos_)))
    high = Vector((max(c.x for c in cos_), max(c.y for c in cos_), max(c.z for c in cos_)))
    k = across / max(high.x - low.x, high.y - low.y)
    centre = (low + high) * 0.5
    for v in me.vertices:
        v.co = Vector((v.co.x - centre.x, v.co.y - centre.y, v.co.z - low.z - (high.z - low.z) * sink)) * k
    me.update()
    for p in me.polygons:
        p.use_smooth = True
    ob.name = me.name = part
    set_slot(ob, "M_Waste_" + TEXTURES[pid])
    return [ob]


def cleave(bm, point, normal):
    """Cuts away what lies on the normal's side of a plane and closes the cut with one flat face."""
    geom = bm.verts[:] + bm.edges[:] + bm.faces[:]
    bmesh.ops.bisect_plane(bm, geom=geom, plane_co=point, plane_no=normal, clear_outer=True, clear_inner=False)
    bmesh.ops.holes_fill(bm, edges=bm.edges[:], sides=0)


def shard_mesh(name, seed, h, w, d, lean, target=None):
    """A blade of rock, as a hull of a broken foot, thin shoulders and a tip, cleaved lengthways by planes that meet in knife edges, and chipped along them.
    Each big face is one flat cut with a little undulation in it, and the edges between them stay hard."""
    rng = random.Random(seed)
    pts = []
    n_foot = 6
    foot = []
    for k in range(n_foot):
        a = tau * k / n_foot + rng.uniform(-0.3, 0.3)
        r = rng.uniform(0.8, 1.1)
        foot.append(Vector((w * r * cos(a), d * r * sin(a), -0.24 * h)))
    tip = Vector((lean[0], lean[1], h))
    pts += foot + [tip]
    # A pyramid of foot and tip is sharp by nature; a few points just outside its faces give it ridges that run up to the tip, and it stays sharp.
    for k in range(5):
        i = rng.randrange(n_foot)
        t = rng.uniform(0.12, 0.62)
        mid = foot[i].lerp(foot[(i + 1) % n_foot], rng.uniform(0.25, 0.75))
        point = mid.lerp(tip, t)
        out = Vector((point.x - tip.x * t, point.y - tip.y * t, 0.0))
        pts.append(point + out * rng.uniform(0.05, 0.22))
    bm = bmesh.new()
    for p in pts:
        bm.verts.new(p)
    bmesh.ops.convex_hull(bm, input=bm.verts[:])
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=0.001)
    inner = [v for v in bm.verts if not v.link_faces]
    if inner:
        bmesh.ops.delete(bm, geom=inner, context="VERTS")
    # The big cuts: planes taking off whole corners and shoulders, never the tip.
    centre = Vector((0.0, 0.0, h * 0.2))
    # Long cuts down its sides, and one slanting past the tip so that it ends in a blade and not a cone.
    for i in range(4):
        side = rng.uniform(0.0, tau)
        n = Vector((cos(side), sin(side), rng.uniform(0.0, 0.12))).normalized()
        far = max((v.co - centre).dot(n) for v in bm.verts)
        at = centre + n * far * rng.uniform(0.66, 0.88)
        if (tip - at).dot(n) < -0.02 * h:
            cleave(bm, at, n)
    for i in range(2):
        side = rng.uniform(0.0, tau)
        out = Vector((cos(side), sin(side), 0.0))
        along = Vector((-out.y, out.x, 0.0))
        reach = max((v.co - Vector((0.0, 0.0, v.co.z))).dot(out) for v in bm.verts if v.co.z < 0.0)
        stays = out * reach * rng.uniform(0.5, 0.82) + Vector((0.0, 0.0, -0.24 * h))
        n = (tip - stays).cross(along).normalized()
        if n.dot(out) < 0.0:
            n = -n
        cleave(bm, tip - n * 0.002, n)
    # Chips along the edges: small planes taken off near a corner, more at the foot than near the tip.
    size = max(w, d)
    for i in range(int(16 + h * 10)):
        v = rng.choice(bm.verts[:])
        if v.co.z > h * 0.5 or v.co.z < -0.02 * h:
            continue
        n = (v.co - centre)
        n.z *= 0.4
        n = (n.normalized() + Vector((rng.uniform(-0.55, 0.55), rng.uniform(-0.55, 0.55), rng.uniform(-0.3, 0.5)))).normalized()
        cleave(bm, v.co - n * size * rng.uniform(0.02, 0.07), n)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    # Which big face each triangle comes from, so that the edges between them can stay hard however finely it's cut.
    facet = bm.faces.layers.int.new("facet")
    for i, f in enumerate(bm.faces):
        f[facet] = i
    bmesh.ops.triangulate(bm, faces=bm.faces[:], quad_method="BEAUTY", ngon_method="BEAUTY")
    step = target or max(0.028, h * 0.034)
    for _ in range(5):
        long = [e for e in bm.edges if e.calc_length() > step * 1.5]
        if not long:
            break
        bmesh.ops.subdivide_edges(bm, edges=long, cuts=1, use_grid_fill=False)
        bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 3], quad_method="BEAUTY", ngon_method="BEAUTY")
    # Undulation in each face: strata running across the blade, and a little of everything.
    tilt = Euler((rng.uniform(-0.5, 0.5), rng.uniform(-0.5, 0.5), rng.uniform(0.0, tau))).to_matrix()
    shift = Vector((rng.uniform(0, 50), rng.uniform(0, 50), rng.uniform(0, 50)))
    amp = min(0.02, 0.005 + h * 0.005)
    moved = {}
    for v in bm.verts:
        p = tilt @ v.co
        strata = noise.fractal(Vector((p.x * 1.1, p.y * 1.1, p.z * 7.0)) + shift, 1.0, 2.0, 3)
        rough = noise.fractal(v.co * 6.0 + shift, 1.0, 2.1, 3)
        foot = max(0.0, 1.0 - max(0.0, v.co.z) / max(0.1, h * 0.25))
        moved[v] = v.co + v.normal * (strata * amp * 1.2 + rough * amp * 0.6) + v.normal * foot * 0.012 * h
    for v, co in moved.items():
        v.co = co
    # The hard edges.
    bm.edges.ensure_lookup_table()
    hard = [e for e in bm.edges if len(e.link_faces) == 2 and e.link_faces[0][facet] != e.link_faces[1][facet]]
    bmesh.ops.split_edges(bm, edges=hard)
    for f in bm.faces:
        f.smooth = True
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    set_slot(ob, "M_Waste_Sharp")
    return ob


def cluster(name, seed, blades, at=(0.0, 0.0), turn=0.0, scale=1.0):
    """Blades broken from one bed, standing together, as one object."""
    rng = random.Random(seed)
    made = []
    for h, w, d, lean, x, y, tx, ty, tz in blades:
        ob = shard_mesh(name + "_part", rng.randrange(10 ** 6), h, w, d, lean)
        ob.location = (x, y, 0.0)
        ob.rotation_euler = (radians(tx), radians(ty), radians(tz))
        made.append(ob)
    bpy.ops.object.select_all(action="DESELECT")
    for ob in made:
        ob.select_set(True)
    bpy.context.view_layer.objects.active = made[0]
    if len(made) > 1:
        bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    ob.name = ob.data.name = name
    ob.location = (at[0], at[1], 0.0)
    ob.rotation_euler = (0.0, 0.0, radians(turn))
    ob.data.transform(Matrix.Scale(scale, 4))
    bpy.context.view_layer.update()
    return ob


def shard_part(part):
    B.clean_scene()
    seed, blades = SHARDS[part]
    return [cluster(part, seed, blades)]


def field_part():
    """Where the Tin Woodman lands (Ch7Director.k_RockSide is its origin): a bed of sharp stones round a clear place for him, the great rock that broke him behind it, open on the side toward the tree."""
    B.clean_scene()
    rng = random.Random(77)
    obs = []
    # The great rock, where the graybox's TheRock is: Unity (-2.2, 0, -1.6) is here (2.2, 1.6).
    great = [(3.0, 0.72, 0.36, (0.46, 0.18), 0.0, 0.0, 0, 6, 0), (2.15, 0.54, 0.28, (-0.34, 0.14), 1.02, 0.34, -5, -15, 40), (1.65, 0.46, 0.24, (0.3, -0.2), -0.96, 0.3, 8, 15, 120), (1.2, 0.36, 0.2, (-0.2, 0.14), 0.36, -0.86, 16, -8, 210), (0.85, 0.28, 0.15, (0.12, 0.1), -0.62, -0.7, 15, 15, 300)]
    obs.append(cluster("Shard_Great", 901, great, at=(2.2, 1.6)))
    spots = [(2.2, 1.6, 1.5)]
    # The rest: thrown about, thick behind him, thin toward where people come from, none in the clear place round him.
    names = list(SHARDS)
    count = 0
    tries = 0
    while count < 84 and tries < 3500:
        tries += 1
        a = rng.uniform(0.0, tau)
        r = 2.3 + 6.2 * rng.random() ** 1.3
        x, y = r * cos(a), r * sin(a)
        # Open toward the tree and the castle.
        toward = max(cos(a - radians(-70.0)), 0.0)
        if toward > 0.55 and rng.random() < 0.85:
            continue
        pick = rng.choices(names, weights=(1.6, 3.0, 5.0, 6.0, 5.0))[0]
        k = rng.uniform(0.75, 1.25)
        seed, blades = SHARDS[pick]
        wide = max(b[1] for b in blades) * k
        if any((x - sx) ** 2 + (y - sy) ** 2 < (sr + wide * 1.5) ** 2 for sx, sy, sr in spots):
            continue
        spots.append((x, y, wide))
        obs.append(cluster(f"Shard_{count:02d}", rng.randrange(10 ** 6), blades, at=(x, y), turn=rng.uniform(0.0, 360.0), scale=k))
        count += 1
    obs.append(bed(rng))
    obs.append(rubble(rng, spots))
    bpy.context.view_layer.update()
    return obs


def clear_of_him(x, y):
    """0 in the clear place round him and on the way in from the tree, 1 in the thick of the field."""
    r = hypot(x, y)
    a = atan2(y, x)
    way = max(cos(a - radians(-70.0)), 0.0)
    return max(0.0, min(1.0, (r - 1.9) / 1.1)) * max(0.0, 1.0 - way * 1.25) * max(0.0, min(1.0, (9.6 - r) / 1.6))


def bed(rng):
    """The rock the blades broke out of, just showing through the ground in broken low plates. Under an ankle's height, so nothing needs to climb it; not solid."""
    bm = bmesh.new()
    size = 0.26
    n = int(10.0 / size)
    heights = {}

    def height(i, j):
        if (i, j) not in heights:
            x, y = i * size, j * size
            lay = noise.fractal(Vector((x * 0.42 + 3.0, y * 0.42, 1.0)), 1.0, 2.0, 4) + 0.3 * noise.noise(Vector((x * 1.9, y * 1.9, 2.0)))
            h = (lay + 0.12) * clear_of_him(x, y) * 0.3
            # In layers, as the rock lies.
            h = floor(h / 0.045) * 0.045 + 0.35 * (h % 0.045)
            heights[(i, j)] = min(h, 0.15)
        return heights[(i, j)]

    verts = {}

    def point(i, j):
        if (i, j) not in verts:
            k = random.Random(i * 7919 + j)
            verts[(i, j)] = bm.verts.new((i * size + k.uniform(-0.09, 0.09), j * size + k.uniform(-0.09, 0.09), max(height(i, j), 0.0) - 0.02))
        return verts[(i, j)]

    for i in range(-n, n):
        for j in range(-n, n):
            if max(height(i, j), height(i + 1, j), height(i + 1, j + 1), height(i, j + 1)) <= 0.0:
                continue
            bm.faces.new((point(i, j), point(i + 1, j), point(i + 1, j + 1), point(i, j + 1)))
    me = bpy.data.meshes.new("Bed")
    bmesh.ops.triangulate(bm, faces=bm.faces[:])
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new("Bed", me)
    bpy.context.scene.collection.objects.link(ob)
    set_slot(ob, "M_Waste_Sharp")
    return ob


def rubble(rng, spots):
    """What broke off them: little sharp chips, thick at each blade's foot, thin everywhere else."""
    bm = bmesh.new()
    chips = []
    for sx, sy, sr in spots:
        for _ in range(int(6 + 26 * sr)):
            a, r = rng.uniform(0.0, tau), sr * 1.1 + rng.random() ** 1.6 * (0.5 + sr * 1.4)
            chips.append((sx + r * cos(a), sy + r * sin(a)))
    for _ in range(120):
        a, r = rng.uniform(0.0, tau), rng.uniform(1.4, 10.5)
        chips.append((r * cos(a), r * sin(a)))
    for x, y in chips:
        if hypot(x, y) < 1.5:
            continue
        # Each a flake: long one way, flat, with a broken ridge along it that isn't over its middle. Never a little pyramid.
        size = rng.uniform(0.018, 0.085) * (0.6 + 1.1 * rng.random() ** 2.5)
        turn = rng.uniform(0.0, tau)
        cx, sx = cos(turn), sin(turn)
        long_ = rng.uniform(1.2, 2.3)
        high = size * rng.uniform(0.35, 1.0)

        def at(u, v, z):
            return bm.verts.new((x + (u * long_ * cx - v * sx) * size, y + (u * long_ * sx + v * cx) * size, z))

        lean = rng.uniform(-0.55, 0.55)
        ridge = [at(-0.62, lean + rng.uniform(-0.12, 0.12), high * rng.uniform(0.45, 0.8)), at(rng.uniform(-0.2, 0.3), lean, high), at(0.68, lean + rng.uniform(-0.12, 0.12), high * rng.uniform(0.3, 0.75))]
        foot = [at(-1.0, rng.uniform(-0.3, 0.3), -0.012), at(-0.35, -rng.uniform(0.75, 1.2), -0.012), at(0.4, -rng.uniform(0.75, 1.2), -0.012), at(1.0, rng.uniform(-0.3, 0.3), -0.012), at(0.4, rng.uniform(0.75, 1.2), -0.012), at(-0.35, rng.uniform(0.75, 1.2), -0.012)]
        for a, b, c in ((foot[0], foot[1], ridge[0]), (foot[1], foot[2], ridge[1]), (foot[1], ridge[1], ridge[0]), (foot[2], foot[3], ridge[2]), (foot[2], ridge[2], ridge[1]), (foot[3], foot[4], ridge[2]), (foot[4], foot[5], ridge[1]), (foot[4], ridge[1], ridge[2]), (foot[5], foot[0], ridge[0]), (foot[5], ridge[0], ridge[1])):
            bm.faces.new((a, b, c))
    me = bpy.data.meshes.new("Rubble")
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new("Rubble", me)
    bpy.context.scene.collection.objects.link(ob)
    set_slot(ob, "M_Waste_Sharp")
    return ob


def preview(ob, src):
    """Stand-ins for the render: the real maps, by the UVs for a scan, by a box projection for a cut stone."""
    for slot in ob.material_slots:
        m = slot.material
        if m is None or m.use_nodes and any(n.type == "TEX_IMAGE" for n in m.node_tree.nodes):
            continue
        m.use_nodes = True
        tree = m.node_tree
        b = next(n for n in tree.nodes if n.type == "BSDF_PRINCIPLED")
        t = tree.nodes.new("ShaderNodeTexImage")
        pid = next((p for p, tag in TEXTURES.items() if m.name == "M_Waste_" + tag), None)
        if pid:
            t.image = bpy.data.images.load(os.path.join(src, pid, pid + "_diff_2k.jpg"), check_existing=True)
        else:
            t.image = bpy.data.images.load(os.path.join(src, "cliff_side", "cliff_side_diff_2k.jpg"), check_existing=True)
            t.projection = "BOX"
            t.projection_blend = 0.05
            c = tree.nodes.new("ShaderNodeTexCoord")
            mp = tree.nodes.new("ShaderNodeMapping")
            mp.inputs["Scale"].default_value = (0.8, 0.8, 0.8)
            tree.links.new(c.outputs["Object"], mp.inputs["Vector"])
            tree.links.new(mp.outputs["Vector"], t.inputs["Vector"])
        tree.links.new(t.outputs["Color"], b.inputs["Base Color"])
        b.inputs["Roughness"].default_value = 0.9


def bounds(obs):
    pts = [ob.matrix_world @ Vector(c) for ob in obs for c in ob.bound_box]
    return Vector((min(p[i] for p in pts) for i in range(3))), Vector((max(p[i] for p in pts) for i in range(3)))


def shoot(obs, folder, part, src):
    os.makedirs(folder, exist_ok=True)
    for ob in obs:
        preview(ob, src)
    lo, hi = bounds(obs)
    centre, size = (lo + hi) / 2, (hi - lo).length
    bpy.ops.mesh.primitive_plane_add(size=max(size * 6, 8), location=(centre.x, centre.y, 0.0))
    ground = bpy.context.object
    gm = bpy.data.materials.new("Ground")
    gm.use_nodes = True
    next(n for n in gm.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (0.66, 0.5, 0.26, 1)
    ground.data.materials.append(gm)
    B.sky_world(top=(0.42, 0.6, 0.95), horizon=(0.95, 0.85, 0.65), strength=1.0)
    B.sun(azimuth_deg=215, elevation_deg=48, energy=4.0)
    views = [("a", centre + Vector((0.62, -1.0, 0.42)).normalized() * size * 1.5, centre), ("b", centre + Vector((-1.0, 0.45, 0.3)).normalized() * size * 1.5, centre)]
    if part == "SM_SharpField":
        views = [("a", Vector((2.6, -7.6, 1.5)), Vector((0.4, 0.6, 0.7))), ("b", Vector((7.0, -7.0, 6.0)), Vector((0.0, 1.0, 0.0)))]
    for tag, eye, target in views:
        B.camera(tuple(eye), tuple(target), 42.0 if part == "SM_SharpField" else 50.0)
        bpy.context.scene.camera.data.clip_start = 0.01
        B.render(f"{folder}/{part}_{tag}.png", 620, 620, 32)


def export(obs, out, part, ao):
    os.makedirs(out, exist_ok=True)
    if ao:
        B.sky_world(strength=1.0)
        for ob in obs:
            bake_ao(ob, samples=24, distance=ao)
    bpy.ops.object.select_all(action="DESELECT")
    for ob in obs:
        ob.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]
    path = os.path.join(out, part + ".fbx")
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"MESH"}, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                             mesh_smooth_type="FACE", bake_anim=False, path_mode="STRIP", colors_type="SRGB", prioritize_active_color=True)
    print(part, "objects", len(obs), "tris", sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in obs), "dims", [round(c, 2) for c in (bounds(obs)[1] - bounds(obs)[0])], round(os.path.getsize(path) / 1048576, 2), "MB")


def grade(path, out, target):
    """The scans are red African rock, and on this yellow land they stood out like termite mounds. Their light and shade stay; most of their colour goes to the land's own pale ochre, a little of the original left in it. Values are the pictures' own (sRGB), not linear."""
    source = bpy.data.images.load(path)
    w, h = source.size
    px = np.zeros(w * h * 4, dtype=np.float32)
    source.pixels.foreach_get(px)
    rgb = px.reshape((-1, 4))[:, :3]
    light = rgb @ np.array((0.3, 0.59, 0.11), dtype=np.float32)
    mean = float(light.mean())
    gain = light / mean
    ochre = np.outer(gain ** 1.15, np.array(target, dtype=np.float32))
    kept = rgb * (sum(target) / 3.0 / mean)
    px.reshape((-1, 4))[:, :3] = np.clip(0.78 * ochre + 0.22 * kept, 0.0, 1.0)
    im = bpy.data.images.new(os.path.basename(out), w, h, alpha=False)
    im.pixels.foreach_set(px)
    im.file_format = "JPEG"
    im.filepath_raw = out
    im.save(quality=92)
    print(os.path.basename(out), round(os.path.getsize(out) / 1048576, 1), "MB", "mean was", round(mean, 3))


def maps(src, out):
    """The maps Unity can take: the diffuse JPGs as they are, the scans' EXR normals as PNG, the numbers untouched."""
    os.makedirs(out, exist_ok=True)
    for pid, tag in TEXTURES.items():
        grade(os.path.join(src, pid, pid + "_diff_2k.jpg"), os.path.join(out, f"T_Waste_{tag}_BaseColor.jpg"), (0.62, 0.52, 0.36))
        scan = bpy.data.images.load(os.path.join(src, pid, pid + "_nor_gl_2k.exr"))
        scan.colorspace_settings.name = "Non-Color"
        w, h = scan.size
        px = np.zeros(w * h * 4, dtype=np.float32)
        scan.pixels.foreach_get(px)
        im = bpy.data.images.new(f"T_Waste_{tag}_Normal", w, h, alpha=False, is_data=True)
        im.colorspace_settings.name = "Non-Color"
        im.pixels.foreach_set(px)
        im.file_format = "PNG"
        im.filepath_raw = os.path.join(out, f"T_Waste_{tag}_Normal.png")
        im.save()
        print(tag, "normal", round(os.path.getsize(im.filepath_raw) / 1048576, 1), "MB", w, h, "mean", [round(float(px[c::4].mean()), 3) for c in range(3)])
    grade(os.path.join(src, "cliff_side", "cliff_side_diff_2k.jpg"), os.path.join(out, "T_Waste_Sharp_BaseColor.jpg"), (0.6, 0.49, 0.32))
    open(os.path.join(out, "T_Waste_Sharp_Normal.jpg"), "wb").write(open(os.path.join(src, "cliff_side", "cliff_side_nor_gl_2k.jpg"), "rb").read())


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:]
    src = args[args.index("--src") + 1]
    out = args[args.index("--out") + 1] if "--out" in args else None
    only = args[args.index("--only") + 1].split(",") if "--only" in args else None
    sheet = args[args.index("--sheet") + 1] if "--sheet" in args else None
    if out and not only:
        maps(src, out)
    parts = list(SCANS) + list(SHARDS) + ["SM_SharpField"]
    for part in parts:
        if only and part not in only:
            continue
        if part in SCANS:
            obs = scan_part(src, part)
            ao = None
        elif part in SHARDS:
            obs = shard_part(part)
            ao = SHARDS[part][1][0][0] * 0.3
        else:
            obs = field_part()
            ao = 0.8
        if out:
            export(obs, out, part, ao)
        if sheet:
            shoot(obs, sheet, part, src)
