"""The Great Head of Oz as the kit's parts, from the surfaces ozhead_sdf.py sculpts (book XI: 'an enormous Head, without a body'; XV: 'many thicknesses of paper' and 'a carefully painted face').
Four plates that stay (shell, cheeks, the brow's wing, the nose), a jaw on its hinge, an eye to place twice. Each plate carries the gold moulding of its joints.
Origin of the plates: on the head's axis at the chin's level; of the jaw: on its hinge's line; of the eye: its middle, its pupil toward kit -y (Unity's forward).
Run: uv run --no-project --with numpy --with scipy --with scikit-image python ozhead_sdf.py <head.npz> 0.003
     blender -b --factory-startup --python ec_ozhead.py -- <head.npz> <out folder> [--look <folder>]"""
import os
import sys
from math import cos, pi, radians, sin

import bpy
import numpy as np
from mathutils import Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import ec_blend as B
from ec_city import bake_ao

argv = sys.argv[sys.argv.index("--") + 1:]
data = np.load(argv[0])
out = argv[1]
H = 4.0         # metres, chin to crown: a good deal bigger than any giant's (book XI), and it still fits the room
RATIO = {"Shell": 0.1, "Cheeks": 0.16, "Wing": 0.2, "Nose": 0.26, "Jaw": 0.16}
# The joints' moulding, in head heights: a stepped section, like sheets laid one on another.
SECTION = [(-0.0048, -0.003), (-0.0048, 0.0024), (-0.0026, 0.0024), (-0.0026, 0.0048), (0.0026, 0.0048), (0.0026, 0.0024), (0.0048, 0.0024), (0.0048, -0.003)]
BOSS = [(0.012, 0.012), (0.0125, 0.0075), (0.024, 0.0075), (0.0245, 0.0035), (0.031, 0.0035), (0.032, -0.004)]
# The eye, from its pupil back: angle from the pole, how far out, which slot. A shallow dish for the iris, so light pools in it.
EYE_RINGS = [(1, 0.982, 0), (15, 0.982, 0), (15, 0.984, 1), (26, 0.988, 1), (36, 0.998, 1), (36, 1.0, 2), (38, 1.0, 3), (46, 1.0, 3), (60, 1.0, 3), (80, 1.0, 3), (110, 1.0, 3), (140, 1.0, 3), (179, 1.0, 3)]


def material(name):
    found = bpy.data.materials.get(name)
    if found:
        return found
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    return m


def kit(p):
    """From the sculptor's x, f, z to the kit's, in metres."""
    return p * np.array([H, -H, H])


def relax(v, f, mask, rounds, amount=0.6):
    """Each masked vertex moves toward the mean of its neighbours."""
    a = np.concatenate([f[:, 0], f[:, 1], f[:, 2]])
    b = np.concatenate([f[:, 1], f[:, 2], f[:, 0]])
    count = np.bincount(a, minlength=len(v)).astype(np.float64)[:, None]
    count[count == 0] = 1
    for _ in range(rounds):
        total = np.zeros_like(v, dtype=np.float64)
        np.add.at(total, a, v[b])
        v = np.where(mask[:, None], v + (total / count - v) * amount, v)
    return v


def from_arrays(name, v, polys, mats, slots):
    """polys: flat triangles (n, 3), or a list of tuples."""
    me = bpy.data.meshes.new(name)
    if isinstance(polys, np.ndarray):
        me.vertices.add(len(v))
        me.vertices.foreach_set("co", np.asarray(v, dtype=np.float32).ravel())
        n = len(polys)
        me.loops.add(n * 3)
        me.loops.foreach_set("vertex_index", polys.ravel())
        me.polygons.add(n)
        me.polygons.foreach_set("loop_start", np.arange(n) * 3)
    else:
        me.from_pydata([tuple(p) for p in v], [], polys)
    for slot in slots:
        me.materials.append(material(slot))
    me.update(calc_edges=True)
    me.polygons.foreach_set("material_index", np.asarray(mats, dtype=np.int32))
    me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
    me.update()
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    return ob


def plate(name):
    v = kit(data[name + "_v"].astype(np.float64))
    f = data[name + "_f"].astype(np.int32)
    # A touch everywhere so the voxels don't show; much under the chin, where the slices close to a point.
    v = relax(v, f, np.ones(len(v), dtype=bool), 2, 0.5)
    v = relax(v, f, v[:, 2] < 0.07 * H, 24)
    # Going to the kit's axes mirrors it, and Cycles draws both sides so a render won't show that: the engine will.
    if np.einsum("ij,ij->i", v[f[:, 0]], np.cross(v[f[:, 1]], v[f[:, 2]])).sum() < 0:
        f = f[:, ::-1]
    ob = from_arrays("SM_EC2_Oz" + name, v, f, np.where(data[name + "_m"] == 2, 1, 0), ["EC_OzGold" if name == "Wing" else "EC_OzFace", "EC_OzInside"])
    bpy.ops.object.select_all(action="DESELECT")
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    less = ob.modifiers.new("Less", "DECIMATE")
    less.ratio = RATIO[name]
    bpy.ops.object.modifier_apply(modifier=less.name)
    return ob


def moulding(name):
    """Every joint this plate carries, swept with the stepped section, as one object."""
    vs, polys = [], []
    tags = data["line_plates"]
    for i, tag in enumerate(tags):
        if str(tag) != name:
            continue
        P = kit(data[f"line{i}_p"].astype(np.float64))
        N = data[f"line{i}_n"].astype(np.float64) * np.array([1.0, -1.0, 1.0])
        T = np.gradient(P, axis=0)
        T /= np.maximum(np.linalg.norm(T, axis=1, keepdims=True), 1e-9)
        Bi = np.cross(T, N)
        Bi /= np.maximum(np.linalg.norm(Bi, axis=1, keepdims=True), 1e-9)
        N2 = np.cross(Bi, T)
        m = len(SECTION)
        start = len(vs)
        for a in range(len(P)):
            for sx, sy in SECTION:
                vs.append(P[a] + Bi[a] * sx * H + N2[a] * sy * H)
        for a in range(len(P) - 1):
            for b in range(m):
                polys.append((start + a * m + b, start + a * m + (b + 1) % m, start + (a + 1) * m + (b + 1) % m, start + (a + 1) * m + b))
        polys.append(tuple(start + b for b in range(m - 1, -1, -1)))
        polys.append(tuple(start + (len(P) - 1) * m + b for b in range(m)))
    return from_arrays(name + "_Moulding", vs, polys, [0] * len(polys), ["EC_OzGold"]) if vs else None


def bosses():
    """The jaw's hinge, one each side: where the mouth's line meets the joint behind."""
    hp, hn = data["hinge_p"], data["hinge_n"]
    vs, polys = [], []
    SEGS = 40
    for side in (-1, 1):
        at = Vector((side * float(hp[0]) * H, -float(hp[1]) * H, float(hp[2]) * H))
        q = Vector((side * float(hn[0]), -float(hn[1]), float(hn[2]))).normalized().to_track_quat("Z", "Y")
        start = len(vs)
        for r, h in BOSS:
            for k in range(SEGS):
                a = 2 * pi * k / SEGS
                vs.append(tuple(at + q @ Vector((cos(a) * r * H, sin(a) * r * H, h * H))))
        for j in range(len(BOSS) - 1):
            for k in range(SEGS):
                k2 = (k + 1) % SEGS
                polys.append((start + j * SEGS + k, start + (j + 1) * SEGS + k, start + (j + 1) * SEGS + k2, start + j * SEGS + k2))
        polys.append(tuple(start + k for k in range(SEGS)))
    return from_arrays("Boss", vs, polys, [0] * len(polys), ["EC_OzGold"])


def eyeball():
    """A sphere in rings about its pole, the rings where the colours change, so each edge is a true circle."""
    R = float(data["eye"][3]) * H
    SEGS = 56
    vs, polys, mats = [], [], []
    for ang, out_r, _ in EYE_RINGS:
        a = radians(ang)
        for k in range(SEGS):
            t = 2 * pi * k / SEGS
            # The pole on kit -y.
            vs.append((R * out_r * sin(a) * cos(t), -R * out_r * cos(a), R * out_r * sin(a) * sin(t)))
    for j in range(len(EYE_RINGS) - 1):
        for k in range(SEGS):
            k2 = (k + 1) % SEGS
            polys.append((j * SEGS + k, (j + 1) * SEGS + k, (j + 1) * SEGS + k2, j * SEGS + k2))
            mats.append(EYE_RINGS[j][2])
    last = (len(EYE_RINGS) - 1) * SEGS
    polys += [tuple(range(SEGS)), tuple(last + k for k in range(SEGS - 1, -1, -1))]
    mats += [EYE_RINGS[0][2], EYE_RINGS[-1][2]]
    return from_arrays("SM_EC2_OzEye", vs, polys, mats, ["EC_OzPupil", "EC_OzIris", "EC_OzGold", "EC_OzBall"])


def join_into(target, others):
    bpy.ops.object.select_all(action="DESELECT")
    for ob in others:
        if ob:
            ob.select_set(True)
    target.select_set(True)
    bpy.context.view_layer.objects.active = target
    if len(bpy.context.selected_objects) > 1:
        bpy.ops.object.join()


def finish(ob):
    """Smooth, but the steps of the moulding and the plates' cut edges stay hard; flat UVs since these slots tile nothing."""
    me = ob.data
    me.set_sharp_from_angle(angle=radians(38))
    uv = me.uv_layers.new(name="UVMap")
    co = np.zeros(len(me.vertices) * 3)
    me.vertices.foreach_get("co", co)
    co = co.reshape(-1, 3)
    corners = np.zeros(len(me.loops), dtype=np.int32)
    me.loops.foreach_get("vertex_index", corners)
    uv.uv.foreach_set("vector", (co[corners][:, [0, 2]] / H).ravel())


def white(ob):
    me = ob.data
    attr = me.color_attributes.new("Col", "BYTE_COLOR", "POINT")
    attr.data.foreach_set("color_srgb", [1.0] * (4 * len(me.vertices)))
    me.color_attributes.active_color = attr


def painted(ob, first_extra, skin):
    """The baked occlusion with more bite, and the face's paint on it (book XV: 'a carefully painted face'): the sockets, under the nose and lip, the lines of the mouth.
    In the red the shader reads as occlusion, so it darkens the light and not the ivory's hue. The mouldings stay clean: buried in the plate, they bake nearly black."""
    me = ob.data
    attr = me.color_attributes["Col"]
    n = len(me.vertices)
    c = np.zeros(n * 4)
    attr.data.foreach_get("color_srgb", c)
    c = c.reshape(-1, 4)
    co = np.zeros(n * 3)
    me.vertices.foreach_get("co", co)
    co = co.reshape(-1, 3) / H
    ao = c[:, 0] ** 1.5
    if skin:
        x, z, front = np.abs(co[:, 0]), co[:, 2], co[:, 1] < -0.1

        def g(cx, cz, sx, sz):
            return np.exp(-((x - cx) / sx) ** 2 - ((z - cz) / sz) ** 2)

        muzzle = (x - 0.055) * 0.864 + (z - 0.345) * 0.504
        under_bone = (0.405 + 0.3 * (x - 0.19)) - z
        shade = (1 - 0.5 * g(0.128, 0.535, 0.085, 0.05)) * (1 - 0.4 * g(0.0, 0.325, 0.06, 0.016)) * (1 - 0.35 * g(0.118, 0.232, 0.018, 0.016)) * (1 - 0.35 * g(0.0, 0.19, 0.07, 0.013))
        shade = shade * (1 - 0.25 * np.exp(-(muzzle / 0.012) ** 2) * ((z > 0.235) & (z < 0.35)))
        shade = shade * (1 - 0.25 * np.exp(-((under_bone - 0.018) / 0.018) ** 2) * np.clip((x - 0.09) / 0.05, 0, 1) * np.clip((0.25 - x) / 0.04, 0, 1))
        ao = np.where(front, ao * shade, ao)
    ao[first_extra:] = 1.0
    c[:, :3] = ao[:, None]
    c[:, 3] = 1.0
    attr.data.foreach_set("color_srgb", c.ravel())
    me.update()


def tris(ob):
    return sum(len(p.vertices) - 2 for p in ob.data.polygons)


def volume(ob):
    """Signed, in cubic metres: closed things that face outward come out positive."""
    co = [v.co for v in ob.data.vertices]
    total = 0.0
    for p in ob.data.polygons:
        a = co[p.vertices[0]]
        for i in range(1, len(p.vertices) - 1):
            total += a.dot(co[p.vertices[i]].cross(co[p.vertices[i + 1]])) / 6.0
    return total


B.clean_scene()
B.sky_world(strength=1.0)
for m_name in ("EC_OzFace", "EC_OzInside", "EC_OzGold", "EC_OzPupil", "EC_OzIris", "EC_OzBall"):
    material(m_name)
plates, first_extra = {}, {}
for name in ("Shell", "Cheeks", "Wing", "Nose", "Jaw"):
    ob = plate(name)
    extras = [moulding(name)]
    if name == "Shell":
        extras.append(bosses())
    for extra in extras:
        if extra:
            print(" ", extra.name, "volume", round(volume(extra), 5))
    first_extra[name] = len(ob.data.vertices)
    join_into(ob, extras)
    finish(ob)
    plates[name] = ob
    print(ob.name, tris(ob), "tris", "volume", round(volume(ob), 3))
eye = eyeball()
print(eye.name, tris(eye), "tris", "volume", round(volume(eye), 4))
finish(eye)
white(eye)
# The occlusion with every plate and both eyes in place, so the brow darkens the sockets.
eye_at = data["eye"] * H
eye.location = (float(eye_at[0]), -float(eye_at[1]), float(eye_at[2]))
other = bpy.data.objects.new("EyeOther", eye.data)
other.location = (-float(eye_at[0]), -float(eye_at[1]), float(eye_at[2]))
bpy.context.scene.collection.objects.link(other)
for name, ob in plates.items():
    bake_ao(ob, samples=48, distance=1.6)
    painted(ob, first_extra[name], name != "Wing")

if "--look" not in argv:
    os.makedirs(out, exist_ok=True)
    hp = data["hinge_p"]
    # The jaw hangs from its hinge's line.
    plates["Jaw"].location = (0.0, float(hp[1]) * H, -float(hp[2]) * H)
    bpy.ops.object.select_all(action="DESELECT")
    plates["Jaw"].select_set(True)
    bpy.context.view_layer.objects.active = plates["Jaw"]
    bpy.ops.object.transform_apply(location=True, rotation=False, scale=False)
    bpy.data.objects.remove(other)
    eye.location = (0.0, 0.0, 0.0)
    for ob in list(plates.values()) + [eye]:
        bpy.ops.object.select_all(action="DESELECT")
        ob.select_set(True)
        bpy.context.view_layer.objects.active = ob
        path = os.path.join(out, ob.name + ".fbx")
        bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"MESH"}, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
                                 axis_forward="-Z", axis_up="Y", bake_space_transform=True, mesh_smooth_type="FACE", bake_anim=False, path_mode="STRIP",
                                 colors_type="SRGB", prioritize_active_color=True)
        print(ob.name, round(os.path.getsize(path) / 1048576, 2), "MB")
    print("tris in all", sum(tris(ob) for ob in plates.values()) + tris(eye) * 2)
    print("place: jaw at", 0.0, round(float(hp[2]) * H, 4), round(float(hp[1]) * H, 4), "eye at", [round(float(c), 4) for c in eye_at[:3]], "(Unity: x, z up, -f along z)")
