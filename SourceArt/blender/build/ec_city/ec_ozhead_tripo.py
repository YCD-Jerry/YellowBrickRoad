"""The Head of Oz from Tripo (N-157; SourceArt/tripo/oz_head), cut so that it can do what the book asks (XI: the eyes turned slowly and looked at her sharply and steadily, then the mouth moved; XV: he worked them with strings).
The mesh came as one piece with its eyes painted on and its jaw only a line of gold. This makes four objects of it in one FBX, 4 m tall:
  Shell  all that stays, with a dark lining inside so that nothing shows through at the gaps or the nostrils.
  Jaw    cut along the gold seam, hinged on the rosette at the ears; its origin is on the hinge, local x its axis.
  EyeL, EyeR  real balls behind the lids, origin at the middle, gazing along local +z (Unity), the face's way.
Kit z is up and the face looks to kit -y, which is Unity +z. The Unity side: Scripts/Editor/OzHeadArt.cs.
Run: blender -b --factory-startup --python ec_ozhead_tripo.py -- --out <folder> [--sheet <folder>]"""
import os
import sys
from math import cos, pi, radians, sin, sqrt

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
sys.path.insert(0, os.path.join(HERE, "..", "ch7"))
import ch7_shapes  # the kit's paths
import ec_blend as B

SOURCE = "D:/GameDev/YellowBrickRoad/SourceArt/tripo/oz_head/oz_head_tripo_p2_v1.fbx"
SIZE = 4.0              # metres; the model comes 1 m tall
MOUTH_Z = 0.252
HINGE = (0.092, 0.448)  # y, z of the rosettes
# Where the jaw parts from the face, seen from the front (|x|, z): along the mouth's dark line from the middle to its corner, then on up the gold seam to the rosette by the ear. Measured off the picture on the mesh.
FRONT = [(0.0, 0.252), (0.05, 0.25), (0.1, 0.247), (0.135, 0.25), (0.15, 0.257), (0.163, 0.277), (0.178, 0.299), (0.193, 0.32), (0.208, 0.335), (0.223, 0.355), (0.238, 0.372), (0.253, 0.382), (0.268, 0.408), (0.283, 0.442), (0.3, 0.46)]
# And seen from the side (y, z): under the rosette, down behind, forward along under the jaw to below the chin. Above this it's the front's line that decides.
UNDER = [(-0.5, 0.6), (0.082, 0.6), (0.082, 0.408), (0.104, 0.412), (0.114, 0.22), (0.1, 0.188), (0.06, 0.148), (-0.02, 0.108), (-0.1, 0.076), (-0.18, 0.04), (-0.24, 0.034), (-0.5, 0.034)]
EYES = {"EyeL": (-0.135, 0.5625), "EyeR": (0.13, 0.5625)}   # x, z of each iris; L and R as one faces him
EYE_R = 0.05
IRIS_R = 0.0225
LINING = "M_OzInside"
SKIN = "M_OzHead"
EYE = "M_OzEye"


def heal(me):
    """Tripo wound some patches backwards and left small holes (one on the lip, specks on the brow). Nobody sees them when both sides are drawn; in the engine you look straight through. Each patch made to face out, every small hole closed in the colours round it."""
    bm = bmesh.new()
    bm.from_mesh(me)
    uvs = bm.loops.layers.uv.active
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    bm.normal_update()
    middle = Vector((0.0, 0.0, 0.55))
    seen, turned, patches = set(), 0, 0
    for start in bm.faces:
        if start.index in seen:
            continue
        seen.add(start.index)
        stack, part = [start], [start]
        while stack:
            f = stack.pop()
            for e in f.edges:
                for o in e.link_faces:
                    if o.index not in seen:
                        seen.add(o.index)
                        stack.append(o)
                        part.append(o)
        patches += 1
        if len(part) > 4000:
            continue
        way = sum(f.normal.dot((f.calc_center_median() - middle).normalized()) * f.calc_area() for f in part) / max(sum(f.calc_area() for f in part), 1e-9)
        if way < -0.15:
            bmesh.ops.reverse_faces(bm, faces=part)
            turned += 1
    # The holes, by walking round their edges.
    todo = {e for e in bm.edges if e.is_boundary}
    total = len(todo)
    loops = []
    while todo:
        e = todo.pop()
        loop = [e]
        stack = list(e.verts)
        while stack:
            v = stack.pop()
            for o in v.link_edges:
                if o in todo:
                    todo.discard(o)
                    loop.append(o)
                    stack.extend(o.verts)
        loops.append(loop)
    filled = 0
    for loop in loops:
        if len(loop) > 60:
            continue
        made = bmesh.ops.holes_fill(bm, edges=loop, sides=0)["faces"]
        for f in made:
            f.smooth = True
            for l in f.loops:
                other = next((q for q in l.vert.link_loops if q.face not in made), None)
                if other:
                    l[uvs].uv = other[uvs].uv
        filled += len(made) > 0
    bm.normal_update()
    print("patches", patches, "turned", turned, "open edges", total, "in", len(loops), "loops,", filled, "closed, open edges left", sum(1 for e in bm.edges if e.is_boundary))
    bm.to_mesh(me)
    bm.free()
    me.update()


def load():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=SOURCE)
    ob = next(o for o in bpy.context.scene.objects if o.type == "MESH")
    me = ob.data
    if me.has_custom_normals:
        bpy.context.view_layer.objects.active = ob
        ob.select_set(True)
        bpy.ops.mesh.customdata_custom_splitnormals_clear()
    me.transform(ob.matrix_world)
    ob.matrix_world = Matrix.Identity(4)
    heal(me)
    image = next(n for n in me.materials[0].node_tree.nodes if n.type == "TEX_IMAGE").image
    return ob, image


def face_colours(me, image):
    w, h = image.size
    px = np.zeros(w * h * 4, dtype=np.float32)
    image.pixels.foreach_get(px)
    px = px.reshape((h, w, 4))
    uv = me.uv_layers.active.data
    out = np.zeros((len(me.polygons), 3))
    for poly in me.polygons:
        total = np.zeros(3)
        for li in poly.loop_indices:
            u, v = uv[li].uv
            total += px[int(v % 1.0 * h) % h, int(u % 1.0 * w) % w][:3]
        out[poly.index] = total / poly.loop_total
    return out


def cut_eyes(ob, image):
    """Takes each painted eye out of the skin: from the iris, out over everything that isn't the green of the lids; the dark pupil and its rim go whatever their colour. Then each ball goes as far forward as it can behind what's left. Returns where they go."""
    me = ob.data
    colours = face_colours(me, image)
    green = (colours[:, 1] > colours[:, 0] * 1.06) & (colours[:, 1] > colours[:, 2] * 1.06)
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.faces.ensure_lookup_table()
    gone = set()
    irises = {}
    for name, (ex, ez) in EYES.items():
        near = [f for f in bm.faces if abs(f.calc_center_median().x - ex) < 0.09 and abs(f.calc_center_median().z - ez) < 0.05 and f.calc_center_median().y < -0.1]
        seed = min(near, key=lambda f: (f.calc_center_median().x - ex) ** 2 + (f.calc_center_median().z - ez) ** 2)
        part = {seed.index}
        stack = [seed]
        while stack:
            f = stack.pop()
            for e in f.edges:
                for o in e.link_faces:
                    c = o.calc_center_median()
                    if o.index in part or abs(c.x - ex) >= 0.085 or abs(c.z - ez) >= 0.04:
                        continue
                    if not green[o.index] or (c.x - ex) ** 2 + (c.z - ez) ** 2 < (IRIS_R * 1.25) ** 2:
                        part.add(o.index)
                        stack.append(o)
        for f in bm.faces:
            c = f.calc_center_median()
            col = colours[f.index]
            if abs(c.x - ex) < 0.07 and abs(c.z - ez) < 0.036 and c.y < -0.1 and col.min() > 0.33 and col.max() - col.min() < 0.26:
                part.add(f.index)
        cos_ = np.array([bm.faces[i].calc_center_median()[:] for i in part])
        apex = float(cos_[np.argsort((cos_[:, 0] - ex) ** 2 + (cos_[:, 2] - ez) ** 2)[:8], 1].mean())
        irises[name] = (ex, apex, ez)
        print(name, "faces", len(part), "x", round(cos_[:, 0].min(), 3), round(cos_[:, 0].max(), 3), "z", round(cos_[:, 2].min(), 3), round(cos_[:, 2].max(), 3), "painted apex y", round(apex, 3))
        gone |= part
    bmesh.ops.delete(bm, geom=[bm.faces[i] for i in gone], context="FACES_ONLY")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bm.to_mesh(me)
    bm.free()
    me.update()
    # Each ball where the painted eye's surface was. The lids and what Tripo left behind them run into it, and it hides that; being a ball it can turn without coming through anything.
    places = {}
    for name, (ex, apex, ez) in irises.items():
        places[name] = Vector((ex, apex + 0.002 + EYE_R, ez))
        print(name, "ball", [round(c, 3) for c in places[name]], "radius", EYE_R)
    return places


def front_line(x):
    x = abs(x)
    for (x0, z0), (x1, z1) in zip(FRONT, FRONT[1:]):
        if x <= x1:
            return z0 + (z1 - z0) * (x - x0) / (x1 - x0)
    return FRONT[-1][1]


def inside_jaw(p):
    """Which side of the cut a point of the head is on: below the line seen from the front, and within the jaw's shape seen from the side."""
    if p.z >= front_line(p.x):
        return False
    hit = False
    n = len(UNDER)
    for i in range(n):
        y0, z0 = UNDER[i]
        y1, z1 = UNDER[(i + 1) % n]
        if (z0 > p.z) != (z1 > p.z) and p.y < y0 + (p.z - z0) / (z1 - z0) * (y1 - y0):
            hit = not hit
    return hit


def slice_near(bm, a, b, normal, test, margin=0.012):
    """Cuts only the faces close to this length of the line, so that a plane doesn't run on across the rest of the head."""
    lo, hi = [min(a[i], b[i]) - margin for i in range(3)], [max(a[i], b[i]) + margin for i in range(3)]
    faces = [f for f in bm.faces if test(f) and all(lo[i] < f.calc_center_median()[i] < hi[i] for i in range(3))]
    if not faces:
        return
    bmesh.ops.bisect_plane(bm, geom=faces + list({e for f in faces for e in f.edges}) + list({v for f in faces for v in f.verts}), dist=1e-5, plane_co=a, plane_no=normal)


def cut_jaw(ob):
    """Slices the skin along the jaw's line and takes it away as an object of its own."""
    me = ob.data
    bm = bmesh.new()
    bm.from_mesh(me)
    front = lambda f: f.calc_center_median().y < 0.1
    for side in (1, -1):
        for (x0, z0), (x1, z1) in zip(FRONT, FRONT[1:]):
            no = Vector((-(z1 - z0) * side, 0.0, x1 - x0)).normalized()
            slice_near(bm, (side * x0, -0.5, z0), (side * x1, 0.1, z1), no, front)
    back = lambda f: f.calc_center_median().z < front_line(f.calc_center_median().x) + 0.012
    for (y0, z0), (y1, z1) in zip(UNDER[1:], UNDER[2:]):
        no = Vector((0.0, -(z1 - z0), y1 - y0)).normalized()
        slice_near(bm, (-0.5, y0, z0), (0.5, y1, z1), no, back)
    jaw_me = bpy.data.meshes.new("Jaw")
    bm_jaw = bm.copy()
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if inside_jaw(f.calc_center_median())], context="FACES_ONLY")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bm.to_mesh(me)
    bm.free()
    bmesh.ops.delete(bm_jaw, geom=[f for f in bm_jaw.faces if not inside_jaw(f.calc_center_median())], context="FACES_ONLY")
    bmesh.ops.delete(bm_jaw, geom=[v for v in bm_jaw.verts if not v.link_faces], context="VERTS")
    # The back of the plate a little inside the skin it slides under as it opens, so that the two never fight. Nothing at the front.
    for v in bm_jaw.verts:
        v.co.x *= 1.0 - 0.018 * max(0.0, min(1.0, (v.co.y + 0.12) / 0.22))
    bm_jaw.to_mesh(jaw_me)
    bm_jaw.free()
    jaw = bpy.data.objects.new("Jaw", jaw_me)
    bpy.context.scene.collection.objects.link(jaw)
    print("jaw faces", len(jaw_me.polygons), "shell faces", len(me.polygons))
    return jaw


def plate_edge(ob, slot, flap=None):
    """The cut edge isn't paper-thin: a band of the dark lining back from it, so that when the jaw opens there's a thickness to see. On the jaw, along its top, the band goes on up behind the face as a flap (`flap`: how high): the curtain that the mask's maker would hang there, or you'd see straight through at the corners of the mouth when it opens."""
    me = ob.data
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.normal_update()

    def on_cut(e):
        m = (e.verts[0].co + e.verts[1].co) / 2
        if abs(m.z - front_line(m.x)) < 0.002 and m.y < 0.1:
            return True
        for (y0, z0), (y1, z1) in zip(UNDER[1:], UNDER[2:]):
            dy, dz = y1 - y0, z1 - z0
            t = max(0.0, min(1.0, ((m.y - y0) * dy + (m.z - z0) * dz) / (dy * dy + dz * dz)))
            if (m.y - y0 - t * dy) ** 2 + (m.z - z0 - t * dz) ** 2 < 0.002 ** 2:
                return True
        return False

    rim = [e for e in bm.edges if e.is_boundary and on_cut(e)]
    normals = {}
    for e in rim:
        for v in e.verts:
            normals[v] = Vector((v.co.x, v.co.y, 0.0)).normalized()
    made = bmesh.ops.extrude_edge_only(bm, edges=rim)
    new_verts = {g for g in made["geom"] if isinstance(g, bmesh.types.BMVert)}
    new_faces = {f for v in new_verts for f in v.link_faces}
    for f in new_faces:
        f.material_index = slot
    for e in bm.edges:
        a, b = e.verts
        if a in new_verts and b in normals:
            a.co = b.co - normals[b] * 0.016
        elif b in new_verts and a in normals:
            b.co = a.co - normals[a] * 0.016
    if flap:
        top = [e for e in bm.edges if e.verts[0] in new_verts and e.verts[1] in new_verts and abs((e.verts[0].co.z + e.verts[1].co.z) / 2 - front_line((e.verts[0].co.x + e.verts[1].co.x) / 2)) < 0.006]
        up = bmesh.ops.extrude_edge_only(bm, edges=top)
        raised = {g for g in up["geom"] if isinstance(g, bmesh.types.BMVert)}
        for v in raised:
            way = Vector((v.co.x, v.co.y, 0.0)).normalized()
            v.co += Vector((0.0, 0.0, flap)) - way * 0.006
        strip = {f for v in raised for f in v.link_faces}
        for f in strip:
            f.material_index = slot
            f.normal_update()
            mid = f.calc_center_median()
            if f.normal.dot(Vector((mid.x, mid.y, 0.0))) < 0.0:
                f.normal_flip()
        print(ob.name, "flap of", len(strip), "faces")
    print(ob.name, "edge band over", len(rim), "edges,", len(new_faces), "faces")
    bm.to_mesh(me)
    bm.free()
    me.update()


def lining(hull, places):
    """What you see through the gaps: a dark body filling the head, facing out, closed. Its surface is found by looking out from the head's axis in every direction to the first thing there (the skin as it was before the cuts, or a ball), and coming back a margin from the nearest of those; so it can't come through anywhere, and the jaw and eyes have room to move."""
    slices, sides, margin = 44, 72, 0.03
    cy = 0.015
    zs = np.linspace(0.075, 0.925, slices)
    reach = np.zeros((slices, sides))
    misses = 0
    for k, z in enumerate(zs):
        o = Vector((0.0, cy, float(z)))
        for a in range(sides):
            th = (a + 0.5) / sides * 2.0 * pi
            d = Vector((cos(th), sin(th), 0.0))
            hit = hull.ray_cast(o, d)
            r = hit[3] if hit[0] is not None else None
            if r is None:
                misses += 1
                r = 0.05
            for c in places.values():
                q = o - c
                b, cc = q.dot(d), q.dot(q) - (EYE_R + 0.004) ** 2
                if b * b - cc > 0.0 and -b - sqrt(b * b - cc) > 0.0:
                    r = min(r, -b - sqrt(b * b - cc))
            reach[k, a] = r
    kept = reach.copy()
    for k in range(slices):
        for a in range(sides):
            kept[k, a] = min(reach[q, (a + b) % sides] for q in range(max(0, k - 2), min(slices, k + 3)) for b in range(-2, 3))
    kept = np.maximum(kept - margin, 0.015)
    bm = bmesh.new()
    rows = []
    for k, z in enumerate(zs):
        rows.append([bm.verts.new((kept[k, a] * cos((a + 0.5) / sides * 2.0 * pi), cy + kept[k, a] * sin((a + 0.5) / sides * 2.0 * pi), float(z))) for a in range(sides)])
    foot, crown = bm.verts.new((0.0, cy, float(zs[0]))), bm.verts.new((0.0, cy, float(zs[-1])))
    for a in range(sides):
        a1 = (a + 1) % sides
        bm.faces.new((foot, rows[0][a1], rows[0][a]))
        bm.faces.new((crown, rows[-1][a], rows[-1][a1]))
        for k in range(slices - 1):
            bm.faces.new((rows[k][a], rows[k][a1], rows[k + 1][a1], rows[k + 1][a]))
    me = bpy.data.meshes.new("Lining")
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new("Lining", me)
    bpy.context.scene.collection.objects.link(ob)
    print("lining faces", len(me.polygons), "misses", misses, "radius", round(float(kept.min()), 3), round(float(kept.max()), 3))
    return ob


def ball(name, centre):
    """The eye, gazing to kit -y: its picture laid on from the front, so that its rings are round. Origin at its middle."""
    bm = bmesh.new()
    rows, sides = 28, 48
    pole = bm.verts.new((0.0, -EYE_R, 0.0))
    back = bm.verts.new((0.0, EYE_R, 0.0))
    uv_of = {pole: (0.5, 0.5)}
    grid = []
    for i in range(1, rows):
        th = pi * (i / rows) ** 1.25
        row = []
        for k in range(sides):
            ph = 2.0 * pi * k / sides
            v = bm.verts.new((EYE_R * sin(th) * cos(ph), -EYE_R * cos(th), EYE_R * sin(th) * sin(ph)))
            r = th / pi * 0.5
            uv_of[v] = (0.5 + r * cos(ph), 0.5 + r * sin(ph))
            row.append(v)
        grid.append(row)
    uv_of[back] = (0.5, 0.0)
    for k in range(sides):
        k1 = (k + 1) % sides
        bm.faces.new((pole, grid[0][k1], grid[0][k]))
        bm.faces.new((back, grid[-1][k], grid[-1][k1]))
        for i in range(rows - 2):
            bm.faces.new((grid[i][k], grid[i][k1], grid[i + 1][k1], grid[i + 1][k]))
    layer = bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        f.smooth = True
        for l in f.loops:
            l[layer].uv = uv_of[l.vert]
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    ob.location = centre
    return ob


def eye_picture(path):
    """A real iris, sharper than Tripo's paint can be from this close, in the concept's colours (ART's front view: dull gold, black pupil, a dark edge, cream round it). By its angle from the pole, as `ball` lays it on."""
    n = 1024
    yy, xx = np.mgrid[0:n, 0:n]
    dx, dy = (xx + 0.5) / n - 0.5, (yy + 0.5) / n - 0.5
    r = np.hypot(dx, dy) * 2.0          # 1 at the back of the ball
    a = np.arctan2(dy, dx)
    iris = np.arcsin(IRIS_R / EYE_R) / pi
    pupil = iris * 0.47
    rng = np.random.default_rng(11)
    streak = np.zeros((n, n))
    for f in (17, 29, 53, 89, 151):
        streak += np.sin(a * f + rng.uniform(0.0, 6.28)) * (1.0 / np.sqrt(f)) * np.sin(r / iris * rng.uniform(4.0, 9.0) + rng.uniform(0.0, 6.28))
    streak = streak / np.abs(streak).max()
    t = np.clip((r - pupil) / (iris - pupil), 0.0, 1.0)
    gold = np.array((0.6, 0.43, 0.14))
    olive = np.array((0.29, 0.21, 0.065))
    edge = np.array((0.09, 0.07, 0.03))
    iris_col = gold[None, None] * (1.0 - t[..., None] ** 1.3) + olive[None, None] * t[..., None] ** 1.3
    iris_col = iris_col * (1.0 + 0.42 * streak[..., None])
    iris_col = iris_col * (1.0 - np.clip((t - 0.82) / 0.18, 0.0, 1.0)[..., None]) + edge[None, None] * np.clip((t - 0.82) / 0.18, 0.0, 1.0)[..., None]
    # A soft dark ring round the pupil, as the painted one has.
    near = np.clip(1.0 - (r - pupil) / (iris * 0.16), 0.0, 1.0)[..., None]
    iris_col = iris_col * (1.0 - near * 0.65)
    cream = np.array((0.72, 0.67, 0.52))
    sclera = cream[None, None] * (1.0 - 0.5 * np.clip((r - iris) / (iris * 1.5), 0.0, 1.0)[..., None] ** 1.2)
    # Where the iris meets the white: soft, a few pixels.
    mix = np.clip((r - iris) / 0.006, 0.0, 1.0)[..., None]
    col = iris_col * (1.0 - mix) + sclera * mix
    black = np.clip((pupil - r) / 0.004, 0.0, 1.0)[..., None]
    col = col * (1.0 - black) + np.array((0.012, 0.012, 0.014))[None, None] * black
    im = bpy.data.images.new("T_OzHead_Eye", n, n, alpha=False)
    rgba = np.concatenate((np.clip(col, 0.0, 1.0), np.ones((n, n, 1))), axis=2).astype(np.float32)
    im.pixels.foreach_set(rgba.ravel())
    im.file_format = "PNG"
    im.filepath_raw = path
    im.save()
    return im


def set_slots(ob, *names):
    me = ob.data
    me.materials.clear()
    for s in names:
        me.materials.append(bpy.data.materials.get(s) or bpy.data.materials.new(s))


def join(target, others):
    bpy.ops.object.select_all(action="DESELECT")
    for o in others:
        o.select_set(True)
    target.select_set(True)
    bpy.context.view_layer.objects.active = target
    bpy.ops.object.join()


def shade(ob, angle):
    me = ob.data
    bm = bmesh.new()
    bm.from_mesh(me)
    for f in bm.faces:
        f.smooth = True
    for e in bm.edges:
        if len(e.link_faces) == 2 and e.calc_face_angle(0.0) > radians(angle):
            e.smooth = False
    bm.to_mesh(me)
    bm.free()


def build(eye_png):
    ob, image = load()
    hull = BVHTree.FromObject(ob, bpy.context.evaluated_depsgraph_get())
    places = cut_eyes(ob, image)
    jaw = cut_jaw(ob)
    ob.name = ob.data.name = "Shell"
    # Two slots on each piece: its own skin, and the lining.
    set_slots(ob, SKIN, LINING)
    set_slots(jaw, SKIN, LINING)
    plate_edge(ob, 1)
    plate_edge(jaw, 1, flap=0.062)
    # In the shell's slot order, skin then lining, so that it joins on.
    inner = lining(hull, places)
    set_slots(inner, SKIN, LINING)
    for f in inner.data.polygons:
        f.material_index = 1
    join(ob, [inner])
    # Tripo's own faceting is in its planes and its gold; keep the seams between plates hard.
    shade(ob, 42.0)
    shade(jaw, 42.0)
    balls = []
    im = eye_picture(eye_png)
    for name, c in places.items():
        b = ball(name, c)
        set_slots(b, EYE)
        balls.append(b)
    # Metres, and each piece's origin where it turns.
    jaw_o = Vector((0.0, HINGE[0], HINGE[1]))
    for v in jaw.data.vertices:
        v.co -= jaw_o
    jaw.location = jaw_o
    parts = [ob, jaw] + balls
    for p in parts:
        p.data.transform(Matrix.Scale(SIZE, 4))
        p.location = Vector(p.location) * SIZE
        p.data.update()
    for b, c in zip(balls, places.values()):
        print(b.name, "at (Unity, under a yaw of 0)", [round(-c.x * SIZE, 3), round(c.z * SIZE, 3), round(-c.y * SIZE, 3)])
    print("hinge at (Unity)", [0.0, round(HINGE[1] * SIZE, 3), round(-HINGE[0] * SIZE, 3)])
    return parts, image, im


def preview(parts, image, eye_image):
    tex = {SKIN: image, EYE: eye_image}
    for name, im in tex.items():
        m = bpy.data.materials[name]
        m.use_nodes = True
        tree = m.node_tree
        b = next(n for n in tree.nodes if n.type == "BSDF_PRINCIPLED")
        t = tree.nodes.new("ShaderNodeTexImage")
        t.image = im
        tree.links.new(t.outputs["Color"], b.inputs["Base Color"])
        b.inputs["Roughness"].default_value = 0.55 if name == SKIN else 0.25
    m = bpy.data.materials[LINING]
    m.use_nodes = True
    b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    b.inputs["Base Color"].default_value = (0.012, 0.018, 0.012, 1)
    b.inputs["Roughness"].default_value = 0.8
    # Cycles draws both sides of a face, and the engine doesn't. The look-dev has to match or it shows what no player will.
    for name in tex.keys() | {LINING}:
        m = bpy.data.materials[name]
        tree = m.node_tree
        out = next(n for n in tree.nodes if n.type == "OUTPUT_MATERIAL")
        surface = out.inputs["Surface"].links[0].from_socket
        mix = tree.nodes.new("ShaderNodeMixShader")
        geo = tree.nodes.new("ShaderNodeNewGeometry")
        clear = tree.nodes.new("ShaderNodeBsdfTransparent")
        tree.links.new(geo.outputs["Backfacing"], mix.inputs[0])
        tree.links.new(surface, mix.inputs[1])
        tree.links.new(clear.outputs[0], mix.inputs[2])
        tree.links.new(mix.outputs[0], out.inputs["Surface"])


def shoot(parts, folder):
    os.makedirs(folder, exist_ok=True)
    B.sky_world(top=(0.5, 0.65, 0.55), horizon=(0.7, 0.8, 0.7), strength=1.0)
    B.sun(azimuth_deg=200, elevation_deg=40, energy=2.0)
    jaw = next(p for p in parts if p.name == "Jaw")
    eyes = [p for p in parts if p.name.startswith("Eye")]
    c = Vector((0.0, 0.0, 2.0))
    views = [("front", (0.0, -7.5, 1.2), (0.0, 0.0, 1.9)), ("q", (3.4, -6.6, 0.6), (0.0, 0.0, 1.8)), ("side", (8.0, -0.4, 1.4), (0.0, -0.2, 1.6)), ("face", (0.6, -3.6, 1.7), (0.0, -1.0, 1.5))]
    for pose, open_, look in (("shut", 0.0, 0.0), ("open", 7.0, 12.0)):
        jaw.rotation_euler = (radians(open_), 0.0, 0.0)
        for e in eyes:
            e.rotation_euler = (0.0, 0.0, radians(look))
        for tag, eye, target in views:
            if pose == "open" and tag in ("q",):
                continue
            B.camera(eye, target, 50.0)
            B.render(f"{folder}/{pose}_{tag}.png", 640, 640, 16)
    jaw.rotation_euler = (0.0, 0.0, 0.0)
    for e in eyes:
        e.rotation_euler = (0.0, 0.0, 0.0)


def export(parts, out, image):
    os.makedirs(out, exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    for p in parts:
        p.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    path = os.path.join(out, "SM_OZ_GreatHead2.fbx")
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"MESH"}, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                             mesh_smooth_type="FACE", bake_anim=False, path_mode="STRIP")
    src = bpy.path.abspath(image.filepath)
    open(os.path.join(out, "T_OzHead_BaseColor.jpg"), "wb").write(open(src, "rb").read())
    print("SM_OZ_GreatHead2", round(os.path.getsize(path) / 1048576, 2), "MB", [(p.name, sum(len(q.vertices) - 2 for q in p.data.polygons)) for p in parts])


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:]
    out = args[args.index("--out") + 1] if "--out" in args else None
    sheet = args[args.index("--sheet") + 1] if "--sheet" in args else None
    png_dir = out or sheet
    os.makedirs(png_dir, exist_ok=True)
    parts, image, eye_image = build(os.path.join(png_dir, "T_OzHead_Eye.png"))
    if out:
        export(parts, out, image)
    if sheet:
        preview(parts, image, eye_image)
        shoot(parts, sheet)
