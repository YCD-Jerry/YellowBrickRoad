"""Chapter 1's countryside props in Blender, headless and reproducible: a sunflower and a blue picket fence.

    blender -b --factory-startup --python countryside_build.py -- --root D:/GameDev/YellowBrickRoad

Reference: ART-120c (concept/ART-120c_ch1_end1_v2.png): the Munchkins' farms along the yellow brick road,
blue fences with round knobs on the posts and sunflowers taller than Dorothy behind them. Low poly with
clean colour blocks (style B), so a few hundred of them cost little on the web.

- SM_Sunflower: about 1.9 m, origin at the foot of the stem, the head facing -z (Unity +z after export)
  and nodding a little; stem, two pairs of leaves, a brown seed disc and a ring of yellow petals.
- SM_FenceSection: one 2 m bay of fence along x, origin at the left post's foot: two posts with ball
  knobs, two rails and four pickets. Unity lines bays up end to end.

Unity coordinates via furniture_build.U (x right, y up, z forward), metres.
"""
import math
import os
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import furniture_build as fb  # noqa: E402

U = fb.U

COLORS = {
    "M_SunflowerStem": (0.30, 0.52, 0.18),
    "M_SunflowerPetal": (1.00, 0.78, 0.10),
    "M_SunflowerDisc": (0.30, 0.17, 0.07),
    "M_FenceBlue": (0.22, 0.40, 0.82),
}


def material(name):
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    color = COLORS[name]
    mat.diffuse_color = (*color, 1.0)
    mat.use_nodes = True
    bsdf = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    bsdf.inputs["Roughness"].default_value = 0.8
    return mat


class Part:
    def __init__(self, name):
        self.name = name
        self.bm = bmesh.new()
        self.materials = []

    def slot(self, material_name):
        if material_name not in self.materials:
            self.materials.append(material_name)
        return self.materials.index(material_name)

    def add(self, verts_faces, material_name, matrix=Matrix()):
        index = self.slot(material_name)
        verts, faces = verts_faces
        made = [self.bm.verts.new(matrix @ Vector(v)) for v in verts]
        for f in faces:
            face = self.bm.faces.new([made[i] for i in f])
            face.material_index = index

    def finish(self, collection):
        bmesh.ops.recalc_face_normals(self.bm, faces=self.bm.faces)
        fb.planar_uv(self.bm)
        mesh = bpy.data.meshes.new(self.name)
        self.bm.to_mesh(mesh)
        self.bm.free()
        for f in mesh.polygons:
            f.use_smooth = False
        for m in self.materials:
            mesh.materials.append(material(m))
        obj = bpy.data.objects.new(self.name, mesh)
        collection.objects.link(obj)
        return obj


def cylinder(radius, height, segments=8, y0=0.0, top_radius=None):
    top_radius = radius if top_radius is None else top_radius
    verts, faces = [], []
    for ring, (r, y) in enumerate(((radius, y0), (top_radius, y0 + height))):
        for i in range(segments):
            a = 2 * math.pi * i / segments
            verts.append(U(r * math.cos(a), y, r * math.sin(a)))
    for i in range(segments):
        j = (i + 1) % segments
        faces.append((i, j, segments + j, segments + i))
    faces.append(tuple(range(segments)))
    faces.append(tuple(range(2 * segments - 1, segments - 1, -1)))
    return verts, faces


def sphere(radius, rings=5, segments=8, centre=(0, 0, 0), squash=1.0):
    verts, faces = [], []
    cx, cy, cz = centre
    verts.append(U(cx, cy - radius * squash, cz))
    for r in range(1, rings):
        phi = math.pi * r / rings
        for s in range(segments):
            theta = 2 * math.pi * s / segments
            verts.append(U(cx + radius * math.sin(phi) * math.cos(theta), cy - radius * squash * math.cos(phi),
                           cz + radius * math.sin(phi) * math.sin(theta)))
    verts.append(U(cx, cy + radius * squash, cz))
    top = len(verts) - 1
    for s in range(segments):
        faces.append((0, 1 + (s + 1) % segments, 1 + s))
    for r in range(rings - 2):
        for s in range(segments):
            a = 1 + r * segments + s
            b = 1 + r * segments + (s + 1) % segments
            faces.append((a, b, b + segments, a + segments))
    base = 1 + (rings - 2) * segments
    for s in range(segments):
        faces.append((base + s, base + (s + 1) % segments, top))
    return verts, faces


def box(sx, sy, sz, centre):
    cx, cy, cz = centre
    verts = [U(cx + x * sx / 2, cy + y * sy / 2, cz + z * sz / 2) for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)]
    faces = [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]
    return verts, faces


def leaf(length, width):
    """A flat pointed leaf from the origin along +x (Unity), a little cupped."""
    verts = [U(0, 0, 0), U(length * 0.35, 0.02, width / 2), U(length * 0.7, 0.03, width * 0.35), U(length, -0.02, 0),
             U(length * 0.7, 0.03, -width * 0.35), U(length * 0.35, 0.02, -width / 2), U(length * 0.5, 0.05, 0)]
    faces = [(0, 1, 6), (1, 2, 6), (2, 3, 6), (3, 4, 6), (4, 5, 6), (5, 0, 6)]
    return verts, faces


def sunflower(collection):
    part = Part("SM_Sunflower")
    stem_h = 1.62
    part.add(cylinder(0.022, stem_h, 6, top_radius=0.016), "M_SunflowerStem")
    for i, (y, yaw, length) in enumerate(((0.45, 20, 0.30), (0.75, 200, 0.28), (1.05, 110, 0.24), (1.3, 290, 0.2))):
        m = Matrix.Translation(U(0, y, 0)) @ Matrix.Rotation(math.radians(yaw), 4, "Z") @ Matrix.Rotation(math.radians(-25), 4, "Y")
        part.add(leaf(length, length * 0.7), "M_SunflowerStem", m)
    # The head: a disc facing forward (-z in Unity terms, towards the road once turned), nodding 15 degrees.
    head = Matrix.Translation(U(0, stem_h + 0.12, -0.04)) @ Matrix.Rotation(math.radians(-15), 4, "X")
    disc_r, petal_l = 0.13, 0.13
    disc = cylinder(disc_r, 0.05, 14)
    rot_to_face = Matrix.Rotation(math.radians(90), 4, "X")    # cylinder axis (Unity y) to Unity -z
    part.add(disc, "M_SunflowerDisc", head @ rot_to_face @ Matrix.Translation(U(0, -0.025, 0)))
    petals = 18
    for i in range(petals):
        a = 2 * math.pi * (i + 0.5 * (i % 2)) / petals
        r0 = disc_r * 0.9
        cx, cy = math.cos(a), math.sin(a)
        tx, ty = -cy, cx
        w = 0.035
        lift = -0.015 if i % 2 else -0.005
        verts = [U(cx * r0 + tx * w, cy * r0 + ty * w, lift), U(cx * (r0 + petal_l), cy * (r0 + petal_l), lift - 0.03),
                 U(cx * r0 - tx * w, cy * r0 - ty * w, lift)]
        part.add((verts, [(0, 1, 2)]), "M_SunflowerPetal", head @ Matrix.Translation(U(0, 0, -0.03)))
    return part.finish(collection)


def fence_section(collection):
    part = Part("SM_FenceSection")
    bay, post_h = 2.0, 1.0
    for x in (0.0, bay):
        part.add(box(0.1, post_h, 0.1, (x, post_h / 2, 0)), "M_FenceBlue")
        part.add(sphere(0.085, centre=(x, post_h + 0.07, 0)), "M_FenceBlue")
    for y in (0.35, 0.75):
        part.add(box(bay, 0.08, 0.05, (bay / 2, y, 0.06)), "M_FenceBlue")
    for i in range(4):
        x = bay * (i + 1) / 5
        part.add(box(0.09, 0.8, 0.03, (x, 0.4, 0.1)), "M_FenceBlue")
        part.add(box(0.064, 0.064, 0.03, (x, 0.82, 0.1)), "M_FenceBlue",
                 Matrix.Translation(U(x, 0.82, 0.1)) @ Matrix.Rotation(math.radians(45), 4, "Y") @ Matrix.Translation(-U(x, 0.82, 0.1)))
    return part.finish(collection)


def export(obj, path):
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, object_types={"MESH"}, apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True,
        mesh_smooth_type="FACE", bake_anim=False)


def build(root):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    collection = bpy.context.scene.collection
    out = os.path.join(root, "Assets", "_Project", "Art", "Environment", "Ch1")
    os.makedirs(out, exist_ok=True)
    for make in (sunflower, fence_section):
        obj = make(collection)
        export(obj, os.path.join(out, f"{obj.name}.fbx"))
        tris = sum(len(p.vertices) - 2 for p in obj.data.polygons)
        print(f"[countryside_build] {obj.name}: {tris} triangles, {tuple(round(d, 2) for d in obj.dimensions)} m -> {out}")


if __name__ == "__main__" and "--" in sys.argv:
    args = sys.argv[sys.argv.index("--") + 1:]
    build(args[args.index("--root") + 1])
