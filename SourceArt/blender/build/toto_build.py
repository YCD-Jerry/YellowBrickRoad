"""Build Toto, the little black dog, in Blender: a low-poly, riggable model.

    blender -b --factory-startup --python toto_build.py -- --root D:/GameDev/YellowBrickRoad

Or, inside a live Blender session, exec this file and call build(root): it rebuilds only the
"Toto" collection and leaves everything else alone.

Reference: the approved turnaround ART-012 v1 (split views). The book: "a little black dog, with long
silky hair and small black eyes that twinkled merrily on either side of his funny, wee nose."
The long coat is simplified into big hanging locks, as noted in the ART-012 review.

Authored straight in Blender space: the dog faces -Y (Blender's front view), up is +Z, metres,
origin on the ground between the four paws. Head top 0.46 m. FBX export maps -Y to Unity +Z.
"""
import argparse
import math
import os
import random
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

HEIGHT = 0.46                 # ground to the top of the head hair
REF_PX = HEIGHT / 344.0       # metres per pixel in the ART-012 split views (dog is 344 px tall)
COLL = "Toto"


def P(fwd, up, side=0.0):
    """Dog space -> Blender: fwd toward the nose, up, side toward the dog's left."""
    return Vector((side, -fwd, up))


# ---------------------------------------------------------------- scene helpers

def collection():
    coll = bpy.data.collections.get(COLL)
    if coll is None:
        coll = bpy.data.collections.new(COLL)
        bpy.context.scene.collection.children.link(coll)
    for o in list(coll.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    return coll


def material(name, color, roughness, specular=0.5):
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.diffuse_color = (*color, 1.0)
    mat.use_nodes = True
    bsdf = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    bsdf.inputs["Roughness"].default_value = roughness
    mat.roughness = roughness
    return mat


def link(obj, coll):
    for c in obj.users_collection:
        c.objects.unlink(obj)
    coll.objects.link(obj)
    return obj


# ---------------------------------------------------------------- reference images

def reference_images(root, coll):
    concept = os.path.join(root, "SourceArt", "concept")
    refs = [
        # view, file, rotation, location of the image centre
        ("left", "ART-012_toto_turnaround_v1_left.png", (math.pi / 2, 0, math.pi / 2), "FRONT"),
        ("front", "ART-012_toto_turnaround_v1_front.png", (math.pi / 2, 0, 0), "FRONT"),
    ]
    for view, filename, rotation, side in refs:
        path = os.path.join(concept, filename)
        if not os.path.exists(path):
            continue
        image = bpy.data.images.load(path, check_existing=True)
        w, h = image.size
        empty = bpy.data.objects.new(f"Ref_{view}", None)
        empty.empty_display_type = "IMAGE"
        empty.data = image
        empty.empty_display_size = max(w, h) * REF_PX
        empty.rotation_euler = rotation
        empty.show_empty_image_only_axis_aligned = True
        empty.empty_image_side = side
        empty.color[3] = 0.5
        empty.use_empty_image_alpha = True
        # The dog's paws (row 372 of 399) sit on the ground.
        z = (372 - h / 2) * REF_PX
        if view == "left":
            # Nose at column 26; the nose tip is modelled at fwd = NOSE_FWD.
            y = -NOSE_FWD + (w / 2 - 26) * REF_PX
            empty.location = (-0.45, y, z)
        else:
            empty.location = (0.0, 0.5, z)
        coll.objects.link(empty)


# ---------------------------------------------------------------- body

NOSE_FWD = 0.30
LEG_SIDE = 0.055

# (name, fwd, up, side, radius_side, radius_up)
SKELETON = [
    ("hip", -0.13, 0.20, 0.0, 0.075, 0.07),
    ("belly", 0.0, 0.205, 0.0, 0.08, 0.075),
    ("chest", 0.12, 0.215, 0.0, 0.08, 0.08),
    ("neck", 0.17, 0.275, 0.0, 0.058, 0.06),
    ("head", 0.20, 0.35, 0.0, 0.075, 0.07),
    ("muzzle", 0.265, 0.33, 0.0, 0.042, 0.036),
    ("nose", 0.295, 0.333, 0.0, 0.026, 0.024),
    ("tail0", -0.185, 0.245, 0.0, 0.03, 0.03),
    ("tail1", -0.215, 0.30, 0.0, 0.026, 0.026),
    ("tail2", -0.205, 0.355, 0.0, 0.023, 0.023),
    ("tail3", -0.165, 0.385, 0.0, 0.018, 0.018),
]
for s, tag in ((1, "L"), (-1, "R")):
    SKELETON += [
        (f"shoulder.{tag}", 0.12, 0.17, s * LEG_SIDE, 0.04, 0.04),
        (f"elbow.{tag}", 0.13, 0.09, s * LEG_SIDE, 0.032, 0.032),
        (f"wrist.{tag}", 0.135, 0.03, s * LEG_SIDE, 0.029, 0.026),
        (f"toe.{tag}", 0.16, 0.017, s * LEG_SIDE, 0.028, 0.017),
        (f"thigh.{tag}", -0.12, 0.17, s * LEG_SIDE, 0.046, 0.046),
        (f"knee.{tag}", -0.095, 0.10, s * LEG_SIDE, 0.036, 0.036),
        (f"hock.{tag}", -0.13, 0.05, s * LEG_SIDE, 0.028, 0.028),
        (f"ankle.{tag}", -0.125, 0.025, s * LEG_SIDE, 0.028, 0.025),
        (f"htoe.{tag}", -0.10, 0.017, s * LEG_SIDE, 0.028, 0.017),
    ]

EDGES = [("hip", "belly"), ("belly", "chest"), ("chest", "neck"), ("neck", "head"), ("head", "muzzle"),
         ("muzzle", "nose"), ("hip", "tail0"), ("tail0", "tail1"), ("tail1", "tail2"), ("tail2", "tail3")]
for tag in ("L", "R"):
    EDGES += [("chest", f"shoulder.{tag}"), (f"shoulder.{tag}", f"elbow.{tag}"), (f"elbow.{tag}", f"wrist.{tag}"),
              (f"wrist.{tag}", f"toe.{tag}"), ("hip", f"thigh.{tag}"), (f"thigh.{tag}", f"knee.{tag}"),
              (f"knee.{tag}", f"hock.{tag}"), (f"hock.{tag}", f"ankle.{tag}"), (f"ankle.{tag}", f"htoe.{tag}")]


def body(coll, mat):
    """Skin-modifier skeleton -> one closed quad mesh for torso, legs, neck, head and tail core."""
    names = [s[0] for s in SKELETON]
    mesh = bpy.data.meshes.new("Toto_Body")
    mesh.from_pydata([P(f, u, sd) for _, f, u, sd, _, _ in SKELETON],
                     [(names.index(a), names.index(b)) for a, b in EDGES], [])
    obj = link(bpy.data.objects.new("Toto_Body", mesh), coll)
    skin = obj.modifiers.new("Skin", "SKIN")
    skin.use_smooth_shade = True
    skin.branch_smoothing = 0.6
    layer = mesh.skin_vertices[0].data
    for i, (_, _, _, _, rs, ru) in enumerate(SKELETON):
        layer[i].radius = (rs, ru)
    layer[0].use_root = True
    sub = obj.modifiers.new("Subdivision", "SUBSURF")
    sub.levels = sub.render_levels = 1
    mesh.materials.append(mat)
    return obj


# ---------------------------------------------------------------- face

EYE = (0.262, 0.372, 0.041)       # fwd, up, side
NOSE = (0.312, 0.34)


def sphere_object(name, coll, mat, center, scale, radius, u=10, v=7):
    bm = bmesh.new()
    m = Matrix.Translation(center) @ Matrix.Diagonal((*scale, 1.0))
    bmesh.ops.create_uvsphere(bm, u_segments=u, v_segments=v, radius=radius, matrix=m)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    mesh.materials.append(mat)
    for p in mesh.polygons:
        p.use_smooth = True
    return link(bpy.data.objects.new(name, mesh), coll)


def face(coll, eye_mat, nose_mat):
    """Big round dark eyes either side of a funny, wee nose, set on the front of the head mop."""
    bm = bmesh.new()
    for side in (1, -1):
        m = Matrix.Translation(P(EYE[0], EYE[1], side * EYE[2]))
        bmesh.ops.create_uvsphere(bm, u_segments=10, v_segments=7, radius=0.019, matrix=m)
    eyes = bpy.data.meshes.new("Toto_Eyes")
    bm.to_mesh(eyes)
    bm.free()
    eyes.materials.append(eye_mat)
    for p in eyes.polygons:
        p.use_smooth = True
    link(bpy.data.objects.new("Toto_Eyes", eyes), coll)
    sphere_object("Toto_Nose", coll, nose_mat, P(NOSE[0], NOSE[1]), (1.3, 1.0, 0.85), 0.018, 10, 6)


# ---------------------------------------------------------------- fur hull: the silhouette

# (fwd, up, radius_side, radius_up): the coat hangs as a soft barrel almost to the paws.
HULL = [(-0.185, 0.19, 0.088, 0.1), (-0.09, 0.18, 0.108, 0.115), (0.03, 0.178, 0.112, 0.12),
        (0.13, 0.195, 0.102, 0.113), (0.19, 0.27, 0.082, 0.082)]
TAIL_HULL = [(-0.2, 0.27, 0.03, 0.03), (-0.225, 0.32, 0.045, 0.045), (-0.205, 0.375, 0.055, 0.05),
             (-0.15, 0.4, 0.05, 0.042), (-0.11, 0.39, 0.03, 0.028)]


def skin_chain(name, coll, mat, chain):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata([P(f, u) for f, u, _, _ in chain], [(i, i + 1) for i in range(len(chain) - 1)], [])
    obj = link(bpy.data.objects.new(name, mesh), coll)
    skin = obj.modifiers.new("Skin", "SKIN")
    skin.use_smooth_shade = True
    layer = mesh.skin_vertices[0].data
    for i, (_, _, rs, ru) in enumerate(chain):
        layer[i].radius = (rs, ru)
    layer[0].use_root = True
    sub = obj.modifiers.new("Subdivision", "SUBSURF")
    sub.levels = sub.render_levels = 1
    mesh.materials.append(mat)
    return obj


def hull(coll, fur):
    skin_chain("Toto_CoatHull", coll, fur, HULL)
    skin_chain("Toto_TailHull", coll, fur, TAIL_HULL)
    # The head mop: a round, slightly wide ball of hair around the skull.
    sphere_object("Toto_HeadHull", coll, fur, P(0.19, 0.36), (1.06, 1.0, 0.95), 0.09, 12, 8)
    # Fluffy boots around each paw.
    for side in (1, -1):
        for f in (0.135, -0.125):
            sphere_object("Toto_Boot", coll, fur, P(f, 0.05, side * LEG_SIDE), (1.0, 1.05, 1.0), 0.036, 8, 6)


# ---------------------------------------------------------------- long silky coat as big locks

def lock(bm, root, direction, flat_normal, length, width, thickness, droop=0.6, rings=4, segments=6, mat_index=0):
    """One lock of hair: a broad, flattened strand from `root` along `direction`, bending down under
    gravity by `droop`, staying wide until near its soft, rounded tip. Thin along `flat_normal`."""
    direction = direction.normalized()
    gravity = Vector((0, 0, -1))
    samples = [i / rings for i in range(rings)] + [0.93, 1.0]
    points = [root + direction * (s * length) + gravity * (s * s * length * droop) for s in samples]
    prev_ring = first_ring = None
    for i, c in enumerate(points[:-1]):
        s = samples[i]
        tangent = (points[i + 1] - c).normalized()
        n = (flat_normal - tangent * flat_normal.dot(tangent)).normalized()
        b = tangent.cross(n).normalized()
        taper = max(0.0, 1 - s ** 2.2) ** 0.5 * (0.75 + 0.25 * min(1.0, s * 4))
        ring = [bm.verts.new(c + b * (math.cos(2 * math.pi * k / segments) * width * taper)
                             + n * (math.sin(2 * math.pi * k / segments) * thickness * taper)) for k in range(segments)]
        if prev_ring:
            for k in range(segments):
                face = bm.faces.new((prev_ring[k], prev_ring[(k + 1) % segments], ring[(k + 1) % segments], ring[k]))
                face.material_index = mat_index
        else:
            first_ring = ring
        prev_ring = ring
    tip = bm.verts.new(points[-1])
    for k in range(segments):
        bm.faces.new((prev_ring[k], prev_ring[(k + 1) % segments], tip)).material_index = mat_index
    bm.faces.new(list(reversed(first_ring))).material_index = mat_index


def lock_along(bm, points, normals, width, thickness, segments=8, mat_index=0):
    """A broad, flattened lock through `points`, lying flat on a surface whose normals are `normals`;
    full width for most of its length, narrowing to a soft tip at the last point."""
    count = len(points)
    prev_ring = first_ring = None
    for i in range(count - 1):
        c = points[i]
        tangent = (points[i + 1] - c).normalized()
        n = (normals[i] - tangent * normals[i].dot(tangent)).normalized()
        b = tangent.cross(n).normalized()
        s = i / (count - 1)
        taper = max(0.0, 1 - s ** 3) ** 0.5 * (0.8 + 0.2 * min(1.0, s * 4))
        ring = [bm.verts.new(c + b * (math.cos(2 * math.pi * k / segments) * width * taper)
                             + n * (math.sin(2 * math.pi * k / segments) * thickness * taper)) for k in range(segments)]
        if prev_ring:
            for k in range(segments):
                face = bm.faces.new((prev_ring[k], prev_ring[(k + 1) % segments], ring[(k + 1) % segments], ring[k]))
                face.material_index = mat_index
        else:
            first_ring = ring
        prev_ring = ring
    tip = bm.verts.new(points[-1])
    for k in range(segments):
        bm.faces.new((prev_ring[k], prev_ring[(k + 1) % segments], tip)).material_index = mat_index
    bm.faces.new(list(reversed(first_ring))).material_index = mat_index


def flank_lock(bm, rng, f, side, top, hem, width, mat_index, rings=6):
    """A lock that starts at hull height `top`, flows down the flank on the hull's surface, and hangs
    `hem` metres below the bottom of the coat."""
    points, normals = [], []
    bottom, _ = hull_point(f, side, 0.0)
    hem = min(hem, bottom.z - 0.012)                        # the fringe never reaches the ground
    lift = 0.011 + rng.uniform(0.0, 0.006)                  # rests on the hull, overlapping its neighbours
    for k in range(rings + 1):
        t = k / rings
        h = top - (top + 0.35) * t                           # ends below the hull's bottom
        if h >= 0:
            p, n = hull_point(f, side, h)
        else:
            n = Vector((side, 0, 0))
            p = bottom + Vector((0, 0, -hem * min(1.0, -h / 0.35)))
        points.append(p + n * lift + Vector((0, rng.uniform(-0.004, 0.004), 0)))
        normals.append(n)
    lock_along(bm, points, normals, width, 0.016, mat_index=mat_index)


def hull_point(f, side, height):
    """A point on the coat hull's surface at body position `f`, on `side` (+1 left), at `height` 0..1
    from the bottom of the hull to the spine, and the outward normal there. Interpolates HULL."""
    u, rs, ru = HULL[0][1], HULL[0][2], HULL[0][3]
    for (f0, u0, s0, r0), (f1, u1, s1, r1) in zip(HULL, HULL[1:]):
        if f0 <= f <= f1:
            t = (f - f0) / (f1 - f0)
            u, rs, ru = u0 + (u1 - u0) * t, s0 + (s1 - s0) * t, r0 + (r1 - r0) * t
            break
    a = math.pi * (height - 0.5)          # height 1 = top of the back, 0 = bottom of the coat
    return P(f, u + math.sin(a) * ru, side * math.cos(a) * rs), Vector((side * math.cos(a), 0, math.sin(a)))


def coat(coll, fur, sheen):
    rng = random.Random(12)
    bm = bmesh.new()
    ear_bm = bmesh.new()          # its own object, so the ears can be weighted to the ear bones

    def J(v, amount):
        return v + Vector((rng.uniform(-amount, amount), rng.uniform(-amount, amount), rng.uniform(-amount, amount)))

    for side in (1, -1):
        # Broad locks parted along the spine, flowing down the flanks on the coat's surface, overlapping
        # like shingles, and ending in a soft, uneven hem just above the paws. Two staggered layers.
        for layer, (top, count, width) in enumerate(((1.0, 11, 0.037), (0.55, 10, 0.03))):
            for i in range(count):
                f = -0.185 + (i + 0.5 * layer) * (0.35 / (count - 1)) + rng.uniform(-0.012, 0.012)
                f = min(f, 0.175)
                flank_lock(bm, rng, f, side, top - rng.uniform(0.0, 0.08), hem=rng.uniform(0.025, 0.075),
                           width=width * rng.uniform(0.8, 1.25),
                           mat_index=1 if (layer == 0) == (rng.random() < 0.6) else 0)
        # Ears: two broad flaps of silky hair each, hanging from the top of the head past the jaw.
        for k in range(2):
            root = J(P(0.175 + k * 0.03, 0.42 - k * 0.012, side * 0.075), 0.003)
            lock(ear_bm, root, P(-0.02 + k * 0.05, -1, side * 0.35), P(0.15, 0, side), length=0.2 - k * 0.025,
                 width=0.042, thickness=0.018, droop=0.12, mat_index=1)
        # Cheek locks framing the face.
        for k in range(2):
            root = J(P(0.255, 0.35 - k * 0.03, side * 0.06), 0.003)
            lock(bm, root, P(0.25, -1, side * 0.5), P(1, 0, side * 0.6), length=0.08, width=0.026,
                 thickness=0.012, droop=0.1)

    # Crown: hair parted on top, falling forward and sideways (bangs that frame the eyes).
    for k in range(6):
        a = (k / 5 - 0.5) * 2.4
        root = J(P(0.2, 0.44, math.sin(a) * 0.04), 0.003)
        lock(bm, root, P(0.5, 0.3, math.sin(a) * 1.1), P(0.3, 1, math.sin(a) * 0.5), length=0.085, width=0.032,
             thickness=0.013, droop=0.8, mat_index=1)
    # Beard under the nose and chin.
    for k in range(3):
        x = (k - 1) * 0.02
        lock(bm, J(P(0.29, 0.315, x), 0.002), P(0.25, -1, x * 3), P(1, 0, 0), length=0.06, width=0.02,
             thickness=0.01, droop=0.05)
    # Chest bib: a ruff under the chin falling over the chest to between the front legs.
    for k in range(4):
        x = (k - 1.5) * 0.035
        lock(bm, J(P(0.235, 0.27, x), 0.003), P(0.25, -1, x * 1.2), P(1, 0, x * 3), length=0.12, width=0.032,
             thickness=0.016, droop=0.05)
    # Rump: locks rolling over the back end down to the hocks.
    for k in range(4):
        x = (k - 1.5) * 0.04
        lock(bm, J(P(-0.235, 0.26, x), 0.003), P(-0.3, -1, x * 1.2), P(-1, 0.3, x * 3), length=0.17, width=0.036,
             thickness=0.016, droop=0.2)
    # Tail plume: locks streaming back and down from the curled tail.
    for i, (f, u, r, _) in enumerate(TAIL_HULL[1:]):
        for side in (1, -1):
            root = J(P(f, u + r * 0.5, side * r * 0.6), 0.003)
            lock(bm, root, P(-0.45, -0.6 + i * 0.2, side * 0.35), P(0, 0.3, side), length=0.11 - i * 0.012,
                 width=0.042, thickness=0.016, droop=0.5, mat_index=1)

    for name, b in (("Toto_Coat", bm), ("Toto_Ears", ear_bm)):
        bmesh.ops.recalc_face_normals(b, faces=b.faces)
        mesh = bpy.data.meshes.new(name)
        b.to_mesh(mesh)
        b.free()
        mesh.materials.append(fur)
        mesh.materials.append(sheen)
        for p in mesh.polygons:
            p.use_smooth = True
        link(bpy.data.objects.new(name, mesh), coll)


def apply_modifiers(obj):
    with bpy.context.temp_override(object=obj, active_object=obj, selected_objects=[obj], selected_editable_objects=[obj]):
        for m in list(obj.modifiers):
            bpy.ops.object.modifier_apply(modifier=m.name)


# ---------------------------------------------------------------- rig

# (name, head, tail, parent, connected); points are (fwd, up, side) in dog space. Generic quadruped
# rig for Unity (Generic avatar); ".L"/".R" so Blender can mirror poses.
BONES = [
    ("root", (0.0, 0.0, 0.0), (0.12, 0.0, 0.0), None, False),
    ("hips", (-0.13, 0.2, 0.0), (-0.02, 0.205, 0.0), "root", False),
    ("spine", (-0.02, 0.205, 0.0), (0.1, 0.215, 0.0), "hips", True),
    ("chest", (0.1, 0.215, 0.0), (0.16, 0.26, 0.0), "spine", True),
    ("neck", (0.16, 0.26, 0.0), (0.19, 0.33, 0.0), "chest", True),
    ("head", (0.19, 0.33, 0.0), (0.3, 0.36, 0.0), "neck", True),
    ("tail.1", (-0.185, 0.245, 0.0), (-0.215, 0.3, 0.0), "hips", False),
    ("tail.2", (-0.215, 0.3, 0.0), (-0.205, 0.355, 0.0), "tail.1", True),
    ("tail.3", (-0.205, 0.355, 0.0), (-0.165, 0.385, 0.0), "tail.2", True),
    ("tail.4", (-0.165, 0.385, 0.0), (-0.11, 0.39, 0.0), "tail.3", True),
]
for _s, _t in ((1, "L"), (-1, "R")):
    _x = _s * LEG_SIDE
    BONES += [
        (f"ear.{_t}", (0.185, 0.415, _s * 0.075), (0.18, 0.24, _s * 0.1), "head", False),
        (f"upperarm.{_t}", (0.12, 0.17, _x), (0.13, 0.09, _x), "chest", False),
        (f"forearm.{_t}", (0.13, 0.09, _x), (0.135, 0.03, _x), f"upperarm.{_t}", True),
        (f"frontpaw.{_t}", (0.135, 0.03, _x), (0.17, 0.015, _x), f"forearm.{_t}", True),
        (f"thigh.{_t}", (-0.12, 0.17, _x), (-0.095, 0.1, _x), "hips", False),
        (f"shin.{_t}", (-0.095, 0.1, _x), (-0.13, 0.05, _x), f"thigh.{_t}", True),
        (f"hindfoot.{_t}", (-0.13, 0.05, _x), (-0.125, 0.022, _x), f"shin.{_t}", True),
        (f"hindpaw.{_t}", (-0.125, 0.022, _x), (-0.09, 0.015, _x), f"hindfoot.{_t}", True),
    ]


def armature(coll):
    data = bpy.data.armatures.new("Toto_Rig")
    rig = link(bpy.data.objects.new("Toto_Rig", data), coll)
    data.display_type = "STICK"
    rig.show_in_front = True
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    for name, head, tail, parent, connected in BONES:
        bone = data.edit_bones.new(name)
        bone.head, bone.tail = P(*head), P(*tail)
        if parent:
            bone.parent = data.edit_bones[parent]
            bone.use_connect = connected
    bpy.ops.object.mode_set(mode="OBJECT")
    data.bones["root"].use_deform = False
    return rig


def select_only(objs, active):
    for o in bpy.context.view_layer.objects:
        o.select_set(o in objs)
    bpy.context.view_layer.objects.active = active


def ear_weights(ears):
    """Ear locks bend from where they hang off the head: head at the root, the ear bone toward the tip."""
    head = ears.vertex_groups.new(name="head")
    sides = {1: ears.vertex_groups.new(name="ear.L"), -1: ears.vertex_groups.new(name="ear.R")}
    for v in ears.data.vertices:
        t = min(1.0, max(0.0, (0.415 - v.co.z) / 0.12))
        w = t * t * (3 - 2 * t)
        sides[1 if v.co.x > 0 else -1].add([v.index], w, "REPLACE")
        head.add([v.index], 1.0 - w, "REPLACE")


def rig_and_join(coll, body_obj):
    """Skins everything to one armature: automatic weights on the clean body core, copied onto the
    coat, hulls and face by nearest surface; the ears get their own falloff. Returns (mesh, rig)."""
    for name in ("Toto_CoatHull", "Toto_TailHull"):
        apply_modifiers(coll.objects[name])
    apply_modifiers(body_obj)
    rig = armature(coll)

    # Ear bones must not steal the skull while the body is weighted.
    for side in ("L", "R"):
        rig.data.bones[f"ear.{side}"].use_deform = False
    select_only([body_obj, rig], rig)
    bpy.ops.object.parent_set(type="ARMATURE_AUTO")
    for side in ("L", "R"):
        rig.data.bones[f"ear.{side}"].use_deform = True

    # Everything else that grows on the body: weights copied from the nearest point of the body core.
    grown = [o for o in coll.objects if o.type == "MESH" and o not in (body_obj,) and o.name != "Toto_Ears"]
    select_only(grown, grown[0])
    bpy.ops.object.join()
    fur = bpy.context.view_layer.objects.active
    fur.name = "Toto_Fur"
    transfer = fur.modifiers.new("Weights", "DATA_TRANSFER")
    transfer.object = body_obj
    transfer.use_vert_data = True
    transfer.data_types_verts = {"VGROUP_WEIGHTS"}
    transfer.vert_mapping = "POLYINTERP_NEAREST"
    transfer.layers_vgroup_select_src = "ALL"
    transfer.layers_vgroup_select_dst = "NAME"
    with bpy.context.temp_override(object=fur, active_object=fur):
        bpy.ops.object.datalayout_transfer(modifier=transfer.name)
    apply_modifiers(fur)

    ears = coll.objects["Toto_Ears"]
    ear_weights(ears)

    # One skinned mesh: the body is active, so the joined mesh keeps its Armature modifier.
    select_only([body_obj, fur, ears], body_obj)
    bpy.ops.object.join()
    body_obj.name = body_obj.data.name = "Toto"
    return body_obj, rig


def build(root, stage="all"):
    coll = collection()
    fur = material("M_TotoFur", (0.035, 0.035, 0.04), 0.55)
    sheen = material("M_TotoFurSheen", (0.065, 0.063, 0.07), 0.45)
    eye = material("M_TotoEye", (0.035, 0.02, 0.012), 0.08)
    nose = material("M_TotoNose", (0.02, 0.02, 0.022), 0.3)
    reference_images(root, coll)
    b = body(coll, fur)
    face(coll, eye, nose)
    hull(coll, fur)
    coat(coll, fur, sheen)
    if stage == "block":
        return coll
    rig_and_join(coll, b)
    return coll


def save_and_export(root):
    """SourceArt/blender/toto/SM_Toto.blend and the skinned FBX for Unity (Generic rig), with one take
    per action from toto_anim.py. Reference images stay in the .blend only."""
    src = os.path.join(root, "SourceArt", "blender", "toto")
    os.makedirs(src, exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(src, "SM_Toto.blend"))
    out_dir = os.path.join(root, "Assets", "_Project", "Art", "Characters", "Toto")
    os.makedirs(out_dir, exist_ok=True)
    toto, rig = bpy.data.objects["Toto"], bpy.data.objects["Toto_Rig"]
    select_only([toto, rig], rig)
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(out_dir, "SK_Toto.fbx"), use_selection=True, object_types={"ARMATURE", "MESH"},
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
        bake_space_transform=True, mesh_smooth_type="FACE", use_armature_deform_only=True,
        add_leaf_bones=False, primary_bone_axis="Y", secondary_bone_axis="X",
        bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
        bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0)
    print(f"[toto] faces={len(toto.data.polygons)} bones={len(rig.data.bones)} groups={len(toto.vertex_groups)}")


def main():
    sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    parser = argparse.ArgumentParser()
    parser.add_argument("--root", required=True)
    a = parser.parse_args(argv)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    build(a.root)
    import toto_anim
    toto_anim.animate(bpy.data.objects["Toto_Rig"])
    save_and_export(a.root)


if __name__ == "__main__":
    main()
