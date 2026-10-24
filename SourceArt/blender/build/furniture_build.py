"""Build the prologue furniture in Blender, headless and reproducible.

    blender -b --factory-startup --python furniture_build.py -- --root D:/GameDev/YellowBrickRoad

References are the approved prop sheets ART-030 to ART-039 (stove, dish cupboard, table, chair,
Dorothy's bed, Henry and Em's bed, washstand, bucket, oil lamp). Every piece is its own object
with its origin at the floor contact point, authored in Unity coordinates (x right, y up,
z forward, front facing -z) like house_build.py, at real-world scale in metres.
"""
import argparse
import math
import os
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

COLORS = {
    "M_Iron": (0.30, 0.22, 0.18),
    "M_Brass": (0.62, 0.48, 0.24),
    "M_WoodLight": (0.62, 0.45, 0.29),
    "M_WoodDark": (0.42, 0.31, 0.22),
    "M_PaintBlue": (0.47, 0.54, 0.56),
    "M_Tin": (0.62, 0.62, 0.60),
    "M_Enamel": (0.86, 0.85, 0.80),
    "M_Quilt": (0.70, 0.52, 0.45),
    "M_QuiltGray": (0.48, 0.48, 0.50),
    "M_Linen": (0.86, 0.82, 0.74),
    "M_Glass": (0.70, 0.75, 0.75),
}


def U(x, y, z):
    """Unity position -> Blender position (FBX export with -Z forward / Y up flips x and z)."""
    return Vector((-x, -z, y))


class Piece:
    """Collects primitives into one mesh object; faces carry a material slot."""

    def __init__(self, name):
        self.name = name
        self.bm = bmesh.new()
        self.materials = []

    def _slot(self, material):
        if material not in self.materials:
            self.materials.append(material)
        return self.materials.index(material)

    def _place(self, verts, center, rot_x=0.0, rot_z=0.0):
        if rot_x:
            bmesh.ops.rotate(self.bm, cent=Vector(), matrix=Matrix.Rotation(rot_x, 3, "X"), verts=verts)
        if rot_z:
            bmesh.ops.rotate(self.bm, cent=Vector(), matrix=Matrix.Rotation(rot_z, 3, "Y"), verts=verts)
        bmesh.ops.translate(self.bm, vec=U(*center), verts=verts)

    def _tag(self, verts, material):
        index = self._slot(material)
        vset = set(verts)
        for f in self.bm.faces:
            if all(v in vset for v in f.verts):
                f.material_index = index

    def box(self, center, size, material, rot_x=0.0, rot_z=0.0):
        sx, sy, sz = size
        verts = bmesh.ops.create_cube(self.bm, size=1.0)["verts"]
        bmesh.ops.scale(self.bm, vec=Vector((sx, sz, sy)), verts=verts)
        self._place(verts, center, rot_x, rot_z)
        self._tag(verts, material)

    def cylinder(self, center, radius, height, material, segments=12, radius_top=None, axis="y"):
        """Upright cylinder (axis y) or lying along x / z; radius_top makes a cone/taper."""
        r2 = radius if radius_top is None else radius_top
        verts = bmesh.ops.create_cone(self.bm, cap_ends=True, segments=segments, radius1=radius, radius2=r2, depth=height)["verts"]
        if axis == "x":
            bmesh.ops.rotate(self.bm, cent=Vector(), matrix=Matrix.Rotation(math.pi / 2, 3, "Y"), verts=verts)
        elif axis == "z":
            bmesh.ops.rotate(self.bm, cent=Vector(), matrix=Matrix.Rotation(math.pi / 2, 3, "X"), verts=verts)
        self._place(verts, center)
        self._tag(verts, material)

    def sphere(self, center, radius, material):
        verts = bmesh.ops.create_uvsphere(self.bm, u_segments=10, v_segments=6, radius=radius)["verts"]
        self._place(verts, center)
        self._tag(verts, material)

    def torus(self, center, radius, thickness, material, segments=12):
        """Thin ring standing in the x-y plane (like a door ring handle)."""
        ring = []
        for i in range(segments):
            a = 2 * math.pi * i / segments
            c = Vector((center[0] + math.cos(a) * radius, center[1] + math.sin(a) * radius, center[2]))
            ring.append(c)
        for i in range(segments):
            p, q = ring[i], ring[(i + 1) % segments]
            mid = (p + q) / 2
            length = (q - p).length
            ang = math.atan2(q.y - p.y, q.x - p.x)
            verts = bmesh.ops.create_cube(self.bm, size=1.0)["verts"]
            bmesh.ops.scale(self.bm, vec=Vector((length, thickness, thickness)), verts=verts)
            bmesh.ops.rotate(self.bm, cent=Vector(), matrix=Matrix.Rotation(-ang, 3, "Y"), verts=verts)
            bmesh.ops.translate(self.bm, vec=U(mid.x, mid.y, mid.z), verts=verts)
            self._tag(verts, material)

    def finish(self, collection):
        bmesh.ops.recalc_face_normals(self.bm, faces=self.bm.faces)
        planar_uv(self.bm)
        mesh = bpy.data.meshes.new(self.name)
        self.bm.to_mesh(mesh)
        self.bm.free()
        for m in self.materials:
            mesh.materials.append(material(m))
        obj = bpy.data.objects.new(self.name, mesh)
        collection.objects.link(obj)
        return obj


def planar_uv(bm):
    uv = bm.loops.layers.uv.verify()
    for f in bm.faces:
        n = f.normal
        ax = max(range(3), key=lambda i: abs(n[i]))
        for loop in f.loops:
            co = loop.vert.co
            loop[uv].uv = (co.x, co.y) if ax == 2 else (co.y, co.z) if ax == 0 else (co.x, co.z)


def material(name):
    mat = bpy.data.materials.get(name)
    if mat is None:
        mat = bpy.data.materials.new(name)
        mat.diffuse_color = (*COLORS[name], 1.0)
        mat.use_nodes = True
        bsdf = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        bsdf.inputs["Base Color"].default_value = (*COLORS[name], 1.0)
        bsdf.inputs["Roughness"].default_value = 0.8
    return mat


# ---------------------------------------------------------------- pieces (front faces -z)

def stove(c):
    """ART-030: rusty cast-iron cookstove, curved legs, two burners, oven door, stovepipe."""
    p = Piece("PR_Stove")
    w, d, top = 0.9, 0.7, 0.78
    for sx in (-1, 1):
        for sz in (-1, 1):
            p.cylinder((sx * (w / 2 - 0.08), 0.13, sz * (d / 2 - 0.08)), 0.045, 0.26, "M_Iron", 8, radius_top=0.035)
    p.box((0, 0.3, 0), (w + 0.04, 0.06, d + 0.04), "M_Iron")
    p.box((0, 0.53, 0), (w, 0.46, d), "M_Iron")
    p.box((0, top - 0.02, 0), (w + 0.08, 0.05, d + 0.08), "M_Iron")
    for x, r in ((-0.18, 0.15), (0.2, 0.11)):
        p.cylinder((x, top + 0.015, -0.05), r, 0.02, "M_Iron", 16)
    p.box((0.12, 0.52, -d / 2 - 0.015), (0.42, 0.34, 0.03), "M_Iron")      # oven door
    p.box((-0.27, 0.58, -d / 2 - 0.015), (0.2, 0.2, 0.03), "M_Iron")       # firebox door
    p.box((-0.27, 0.4, -d / 2 - 0.015), (0.2, 0.08, 0.03), "M_Iron")       # ash drawer
    for x, y in ((0.0, 0.52), (-0.2, 0.58), (-0.27, 0.4)):
        p.sphere((x, y, -d / 2 - 0.05), 0.025, "M_Brass")
    p.cylinder((0.25, top + 0.06, 0.2), 0.11, 0.1, "M_Iron", 12)
    p.cylinder((0.25, top + 0.85, 0.2), 0.08, 1.5, "M_Iron", 12)          # stovepipe up toward the roof
    return p


def cupboard(c):
    """ART-031: painted dish cupboard, two-door base, open hutch with tin plates and cups."""
    p = Piece("PR_Cupboard")
    w, d = 1.3, 0.45
    p.box((0, 0.04, 0), (w, 0.08, d), "M_PaintBlue")
    p.box((0, 0.45, 0), (w, 0.74, d), "M_PaintBlue")
    p.box((0, 0.85, 0), (w + 0.06, 0.05, d + 0.04), "M_WoodLight")
    for sx in (-1, 1):
        p.box((sx * w / 4, 0.45, -d / 2 - 0.012), (w / 2 - 0.06, 0.62, 0.025), "M_PaintBlue")
        p.sphere((sx * 0.06, 0.48, -d / 2 - 0.04), 0.022, "M_Brass")
    hd = 0.28
    p.box((0, 1.33, d / 2 - hd / 2 - 0.01), (w - 0.06, 0.9, 0.02), "M_WoodLight")          # back board
    for sx in (-1, 1):
        p.box((sx * (w / 2 - 0.05), 1.33, d / 2 - hd / 2), (0.05, 0.9, hd), "M_PaintBlue")
    for y in (1.2, 1.55):
        p.box((0, y, d / 2 - hd / 2), (w - 0.1, 0.03, hd), "M_WoodLight")
    p.box((0, 1.8, d / 2 - hd / 2), (w + 0.04, 0.06, hd + 0.04), "M_PaintBlue")
    for x in (-0.42, -0.3):
        p.cylinder((x, 1.36, d / 2 - 0.12), 0.12, 0.015, "M_Tin", 16, axis="z")             # plates on edge
    for x in (0.18, 0.3, 0.42):
        p.cylinder((x, 1.26, d / 2 - 0.14), 0.045, 0.1, "M_Tin", 10)                        # cups
    for x in (-0.38, -0.2):
        p.cylinder((x, 0.9, d / 2 - 0.14), 0.11, 0.05, "M_Tin", 14)                         # bowls on the counter
    p.cylinder((0.3, 1.62, d / 2 - 0.13), 0.11, 0.015, "M_Tin", 16, axis="z")
    return p


def table(c):
    """ART-032, with legs lengthened to a dining height of 0.75 m."""
    p = Piece("PR_Table")
    w, d, h = 1.0, 1.4, 0.75
    for i in range(4):
        x = -w / 2 + w / 8 + i * w / 4
        p.box((x, h - 0.025, 0), (w / 4 - 0.01, 0.05, d), "M_WoodLight")
    p.box((0, h - 0.1, 0), (w - 0.12, 0.1, d - 0.16), "M_WoodLight")
    for sx in (-1, 1):
        for sz in (-1, 1):
            p.box((sx * (w / 2 - 0.08), (h - 0.05) / 2, sz * (d / 2 - 0.1)), (0.07, h - 0.05, 0.07), "M_WoodLight")
    return p


def chair(c):
    """ART-033 v2: simple chair, three back slats, stretchers."""
    p = Piece("PR_Chair")
    s, seat = 0.42, 0.45
    p.box((0, seat, 0), (s, 0.04, s), "M_WoodLight")
    for sx in (-1, 1):
        for sz in (-1, 1):
            p.box((sx * (s / 2 - 0.03), seat / 2, sz * (s / 2 - 0.03)), (0.04, seat, 0.04), "M_WoodLight")
        p.box((sx * (s / 2 - 0.03), 0.15, 0), (0.025, 0.025, s - 0.06), "M_WoodLight")
    for x in (-0.12, 0, 0.12):
        p.box((x, seat + 0.22, s / 2 - 0.03), (0.05, 0.4, 0.025), "M_WoodLight")
    p.box((0, seat + 0.45, s / 2 - 0.03), (s + 0.02, 0.08, 0.04), "M_WoodLight")
    return p


def child_bed(c):
    """ART-034 v2: Dorothy's small wooden bed, arched head and foot boards, patchwork quilt.
    Long axis along z (head at +z). Raised, open underneath so Toto can hide."""
    p = Piece("PR_Bed_Dorothy")
    w, l, rail = 0.9, 1.8, 0.4
    for sz in (-1, 1):
        for sx in (-1, 1):
            hgt = 0.95 if sz > 0 else 0.7
            p.box((sx * (w / 2 - 0.04), hgt / 2, sz * (l / 2 - 0.04)), (0.08, hgt, 0.08), "M_WoodLight")
            p.sphere((sx * (w / 2 - 0.04), hgt + 0.04, sz * (l / 2 - 0.04)), 0.055, "M_WoodLight")
        board_h = 0.42 if sz > 0 else 0.26
        base = 0.45
        p.box((0, base + board_h / 2, sz * (l / 2 - 0.04)), (w - 0.1, board_h, 0.04), "M_WoodLight")
    for sx in (-1, 1):
        p.box((sx * (w / 2 - 0.04), rail, 0), (0.05, 0.12, l - 0.12), "M_WoodLight")
    p.box((0, rail + 0.07, 0), (w - 0.12, 0.12, l - 0.14), "M_Linen")                      # mattress
    p.box((0, rail + 0.15, -0.12), (w - 0.06, 0.05, l - 0.45), "M_Quilt")                   # quilt
    p.box((0, rail + 0.19, l / 2 - 0.27), (w - 0.28, 0.1, 0.32), "M_Linen")                 # pillow
    return p


def double_bed(c):
    """ART-035: Henry and Em's iron bed with a worn gray quilt. Long axis along x (head at -x)."""
    p = Piece("PR_Bed_Em")
    l, w = 2.0, 1.35
    for sx in (-1, 1):
        post_h = 1.0 if sx < 0 else 0.75
        for sz in (-1, 1):
            p.cylinder((sx * (l / 2 - 0.03), post_h / 2, sz * (w / 2 - 0.03)), 0.03, post_h, "M_Iron", 8)
            p.sphere((sx * (l / 2 - 0.03), post_h + 0.03, sz * (w / 2 - 0.03)), 0.045, "M_Brass")
        top = post_h - 0.08
        p.cylinder((sx * (l / 2 - 0.03), top, 0), 0.02, w - 0.06, "M_Iron", 8, axis="z")
        p.cylinder((sx * (l / 2 - 0.03), 0.42, 0), 0.02, w - 0.06, "M_Iron", 8, axis="z")
        for i in range(5):
            z = -w / 2 + (i + 1) * w / 6
            p.cylinder((sx * (l / 2 - 0.03), (top + 0.42) / 2, z), 0.012, top - 0.42, "M_Iron", 6)
    for sz in (-1, 1):
        p.cylinder((0, 0.4, sz * (w / 2 - 0.03)), 0.02, l - 0.06, "M_Iron", 8, axis="x")
    p.box((0, 0.5, 0), (l - 0.1, 0.16, w - 0.08), "M_Linen")
    p.box((0.12, 0.6, 0), (l - 0.35, 0.06, w), "M_QuiltGray")
    for sz in (-1, 1):
        p.box((-l / 2 + 0.25, 0.63, sz * 0.3), (0.3, 0.1, 0.5), "M_Linen")
    return p


def washstand(c):
    """ART-037: wooden washstand with an enamel basin and a pitcher."""
    p = Piece("PR_Washstand")
    w, d, h = 0.55, 0.85, 0.8
    p.box((0, h - 0.02, 0), (w, 0.04, d), "M_WoodDark")
    for sx in (-1, 1):
        for sz in (-1, 1):
            p.box((sx * (w / 2 - 0.04), (h - 0.04) / 2, sz * (d / 2 - 0.04)), (0.05, h - 0.04, 0.05), "M_WoodDark")
    p.box((0, 0.22, 0), (w - 0.08, 0.03, d - 0.08), "M_WoodDark")
    p.cylinder((0, h + 0.05, 0.08), 0.22, 0.1, "M_Enamel", 18, radius_top=0.25)
    p.cylinder((0, h + 0.13, -0.25), 0.07, 0.22, "M_Enamel", 12, radius_top=0.05)
    return p


def bucket(c):
    """ART-038: wooden bucket with iron bands and a rope handle."""
    p = Piece("PR_Bucket")
    p.cylinder((0, 0.17, 0), 0.13, 0.34, "M_WoodDark", 14, radius_top=0.16)
    for y, r in ((0.08, 0.14), (0.27, 0.157)):
        p.cylinder((0, y, 0), r + 0.006, 0.025, "M_Iron", 14)
    return p


def oil_lamp(c):
    """ART-039: tin kerosene lamp with a glass chimney."""
    p = Piece("PR_OilLamp")
    p.cylinder((0, 0.02, 0), 0.07, 0.04, "M_Tin", 12)
    p.cylinder((0, 0.08, 0), 0.06, 0.08, "M_Tin", 12, radius_top=0.05)
    p.cylinder((0, 0.19, 0), 0.04, 0.16, "M_Glass", 12, radius_top=0.03)
    return p


PIECES = [stove, cupboard, table, chair, child_bed, double_bed, washstand, bucket, oil_lamp]


def render_lineup(objs, out_path):
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.light = "STUDIO"
    scene.display.shading.color_type = "MATERIAL"
    scene.display.shading.show_shadows = True
    scene.display.shading.show_cavity = True
    scene.render.resolution_x, scene.render.resolution_y = 1600, 900
    scene.world = bpy.data.worlds.new("Review")
    scene.world.color = (0.62, 0.62, 0.62)

    # Lay the pieces out in a row for the review render only; the saved file keeps them at the origin.
    saved = [o.location.copy() for o in objs]
    x = 0.0
    for o in objs:
        width = o.dimensions.x
        o.location = U(-(x + width / 2), 0, 0)
        x += width + 0.35
    center = U(-x / 2, 0.7, 0)
    cam_data = bpy.data.cameras.new("ReviewCam")
    cam_data.lens = 35
    cam = bpy.data.objects.new("ReviewCam", cam_data)
    scene.collection.objects.link(cam)
    scene.camera = cam
    pos = center + U(-1.5, 3.0, -0.95 * x)
    cam.location = pos
    cam.rotation_euler = (center - pos).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = out_path
    bpy.ops.render.render(write_still=True)
    for o, loc in zip(objs, saved):
        o.location = loc
    bpy.data.objects.remove(cam)


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    p = argparse.ArgumentParser()
    p.add_argument("--root", required=True)
    a = p.parse_args(argv)

    bpy.ops.wm.read_factory_settings(use_empty=True)
    collection = bpy.data.collections.new("Furniture")
    bpy.context.scene.collection.children.link(collection)
    objs = [make(None).finish(collection) for make in PIECES]

    src = os.path.join(a.root, "SourceArt", "blender", "furniture")
    os.makedirs(os.path.join(src, "review"), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(src, "SM_Ch0_Furniture.blend"))
    render_lineup(objs, os.path.join(src, "review", "furniture_lineup.png"))

    out = os.path.join(a.root, "Assets", "_Project", "Art", "Environment", "Ch0", "SM_Ch0_Furniture.fbx")
    for o in bpy.context.scene.objects:
        o.select_set(o in objs)
    bpy.ops.export_scene.fbx(
        filepath=out, use_selection=True, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z", axis_up="Y", bake_space_transform=True, mesh_smooth_type="FACE",
        object_types={"MESH"}, add_leaf_bones=False)
    print(f"[furniture] pieces={len(objs)} faces={sum(len(o.data.polygons) for o in objs)}")


if __name__ == "__main__":
    main()
