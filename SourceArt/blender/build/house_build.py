"""Build the prologue farmhouse shell in Blender, headless and reproducible.

    blender -b --factory-startup --python house_build.py -- --root D:/GameDev/YellowBrickRoad

Layout follows SourceArt/STYLE_GUIDE.md "小屋结构（定稿）" and matches the Unity graybox
(Ch0GrayboxBuilder.BuildHouse): 7.2 x 6.2 m outside, walls 2.6 m, door centered on the front
long wall, one window in each gable, roof ridge parallel to the door wall, pitch 28 degrees.

Everything is authored in Unity coordinates (x right, y up, z forward) and converted once in U(),
so the numbers here read the same as the Unity builder. Each wall is its own object so the
in-game room cutaway can hide walls one by one. UVs are planar in metres (1 UV unit = 1 m) so
tileable textures can be applied in Unity with plain tiling.
"""
import argparse
import math
import os
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

FLOOR_TOP = 0.25
WALL_H = 2.6
HALF_X = 3.6          # outer half-width (walls centered at x = +-3.5, 0.2 thick)
HALF_Z = 3.1          # outer half-depth (walls centered at z = +-3.0)
WALL_T = 0.2
DOOR_W, DOOR_H = 1.2, 2.2
WIN_W, WIN_H, WIN_Z, WIN_Y = 1.0, 0.8, 0.3, 1.1
PITCH = math.radians(28.0)
RIDGE_Y = WALL_H + HALF_Z * math.tan(PITCH)
TRAP_X, TRAP_Z, TRAP = 0.3, 0.0, 1.0

COLORS = {
    "M_WallPlanks": (0.56, 0.51, 0.44),
    "M_Trim": (0.42, 0.32, 0.23),
    "M_Roof": (0.46, 0.39, 0.33),
    "M_Floor": (0.50, 0.38, 0.27),
    "M_Door": (0.47, 0.35, 0.24),
    "M_Glass": (0.62, 0.68, 0.72),
    "M_Iron": (0.16, 0.15, 0.15),
}


def U(x, y, z):
    """Unity position -> Blender position (FBX export with -Z forward / Y up flips x and z)."""
    return Vector((-x, -z, y))


# ---------------------------------------------------------------- mesh helpers

class Builder:
    """Collects boxes and prisms into one bmesh, each face tagged with a material slot."""

    def __init__(self, name, materials):
        self.name = name
        self.materials = materials
        self.bm = bmesh.new()

    def box(self, center, size, material, rot_x=0.0, rot_y=0.0):
        """center and size in Unity coordinates; optional rotation in radians about Unity x / y."""
        sx, sy, sz = size
        geom = bmesh.ops.create_cube(self.bm, size=1.0)
        verts = geom["verts"]
        bmesh.ops.scale(self.bm, vec=Vector((sx, sz, sy)), verts=verts)  # Unity (x, y, z) sizes -> Blender (x, z-depth, y-height)
        if rot_x:
            # U() mirrors both x and z, so a rotation about Unity x keeps its sign about Blender X.
            bmesh.ops.rotate(self.bm, cent=Vector(), matrix=Matrix.Rotation(rot_x, 3, "X"), verts=verts)
        if rot_y:
            bmesh.ops.rotate(self.bm, cent=Vector(), matrix=Matrix.Rotation(rot_y, 3, "Z"), verts=verts)
        bmesh.ops.translate(self.bm, vec=U(*center), verts=verts)
        self._tag(verts, material)

    def prism(self, points, thickness_axis, thickness, material):
        """Extrude a flat polygon (Unity coords) by thickness along a Unity axis ('x' or 'z')."""
        verts = [self.bm.verts.new(U(*p)) for p in points]
        face = self.bm.faces.new(verts)
        offset = {"x": (thickness, 0, 0), "z": (0, 0, thickness)}[thickness_axis]
        result = bmesh.ops.extrude_face_region(self.bm, geom=[face])
        moved = [g for g in result["geom"] if isinstance(g, bmesh.types.BMVert)]
        bmesh.ops.translate(self.bm, vec=U(*offset), verts=moved)
        bmesh.ops.recalc_face_normals(self.bm, faces=self.bm.faces)
        self._tag(verts + moved, material)

    def _tag(self, verts, material):
        index = self.materials.index(material)
        vset = set(verts)
        for f in self.bm.faces:
            if all(v in vset for v in f.verts):
                f.material_index = index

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
    """UVs in metres, projected along each face's dominant axis, so planks run horizontally."""
    uv = bm.loops.layers.uv.verify()
    for f in bm.faces:
        n = f.normal
        ax = max(range(3), key=lambda i: abs(n[i]))
        for loop in f.loops:
            co = loop.vert.co
            if ax == 2:      # Blender Z = Unity up: floors and roofs
                loop[uv].uv = (co.x, co.y)
            elif ax == 0:    # faces pointing along Blender X
                loop[uv].uv = (co.y, co.z)
            else:
                loop[uv].uv = (co.x, co.z)


def material(name):
    mat = bpy.data.materials.get(name)
    if mat is None:
        mat = bpy.data.materials.new(name)
        mat.diffuse_color = (*COLORS[name], 1.0)
        mat.use_nodes = True
        bsdf = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        bsdf.inputs["Base Color"].default_value = (*COLORS[name], 1.0)
        bsdf.inputs["Roughness"].default_value = 0.85
    return mat


# ---------------------------------------------------------------- house parts

def build(collection):
    walls = ["M_WallPlanks", "M_Trim", "M_Glass"]
    objs = []

    # Floor (with the trap door hole) and the sill beam it sits on; always visible.
    b = Builder("HS_Floor", ["M_Floor", "M_Trim"])
    hx, hz, h = TRAP_X, TRAP_Z, TRAP / 2
    inner_x, inner_z = 3.4, 2.9
    y = FLOOR_TOP / 2
    b.box(((-inner_x + hx - h) / 2, y, 0), (hx - h + inner_x, FLOOR_TOP, 2 * inner_z), "M_Floor")
    b.box(((hx + h + inner_x) / 2, y, 0), (inner_x - hx - h, FLOOR_TOP, 2 * inner_z), "M_Floor")
    b.box((hx, y, (-inner_z + hz - h) / 2), (TRAP, FLOOR_TOP, hz - h + inner_z), "M_Floor")
    b.box((hx, y, (hz + h + inner_z) / 2), (TRAP, FLOOR_TOP, inner_z - hz - h), "M_Floor")
    for sx in (-1, 1):
        b.box((sx * (HALF_X - 0.1), 0.08, 0), (0.24, 0.16, 2 * HALF_Z + 0.04), "M_Trim")
    for sz in (-1, 1):
        b.box((0, 0.08, sz * (HALF_Z - 0.1)), (2 * HALF_X + 0.04, 0.16, 0.24), "M_Trim")
    b.box((0, 0.06, -HALF_Z - 0.3), (1.4, 0.12, 0.6), "M_Trim")      # doorstep
    objs.append(b.finish(collection))

    # Front long wall with the door opening and its frame.
    b = Builder("HS_Wall_Front", walls)
    zc = -3.0
    side_w = HALF_X - DOOR_W / 2
    for sx in (-1, 1):
        b.box((sx * (DOOR_W / 2 + side_w / 2), WALL_H / 2, zc), (side_w, WALL_H, WALL_T), "M_WallPlanks")
    lintel_h = WALL_H - (FLOOR_TOP + DOOR_H)
    b.box((0, FLOOR_TOP + DOOR_H + lintel_h / 2, zc), (DOOR_W, lintel_h, WALL_T), "M_WallPlanks")
    for sx in (-1, 1):
        b.box((sx * (DOOR_W / 2 + 0.06), FLOOR_TOP + DOOR_H / 2, zc - 0.12), (0.12, DOOR_H, 0.05), "M_Trim")
    b.box((0, FLOOR_TOP + DOOR_H + 0.06, zc - 0.12), (DOOR_W + 0.24, 0.12, 0.05), "M_Trim")
    for sx in (-1, 1):   # corner boards on the front corners
        b.box((sx * (HALF_X - 0.06), WALL_H / 2, zc - 0.11), (0.14, WALL_H, 0.04), "M_Trim")
    objs.append(b.finish(collection))

    # Back long wall, no openings.
    b = Builder("HS_Wall_Back", walls)
    b.box((0, WALL_H / 2, 3.0), (2 * HALF_X, WALL_H, WALL_T), "M_WallPlanks")
    for sx in (-1, 1):
        b.box((sx * (HALF_X - 0.06), WALL_H / 2, 3.11), (0.14, WALL_H, 0.04), "M_Trim")
    objs.append(b.finish(collection))

    # Gable walls: rectangle with the window opening, plus the triangle up to the ridge.
    for name, sx in (("HS_Wall_Left", -1), ("HS_Wall_Right", 1)):
        b = Builder(name, walls)
        xc = sx * 3.5
        inner = 2 * HALF_Z - 2 * WALL_T     # wall spans between the long walls
        z0, z1 = -HALF_Z + WALL_T, HALF_Z - WALL_T
        w0, w1 = WIN_Z - WIN_W / 2, WIN_Z + WIN_W / 2
        y0, y1 = WIN_Y, WIN_Y + WIN_H
        b.box((xc, WALL_H / 2, (z0 + w0) / 2), (WALL_T, WALL_H, w0 - z0), "M_WallPlanks")
        b.box((xc, WALL_H / 2, (w1 + z1) / 2), (WALL_T, WALL_H, z1 - w1), "M_WallPlanks")
        b.box((xc, y0 / 2, WIN_Z), (WALL_T, y0, WIN_W), "M_WallPlanks")
        b.box((xc, (y1 + WALL_H) / 2, WIN_Z), (WALL_T, WALL_H - y1, WIN_W), "M_WallPlanks")
        # Gable triangle above the eaves.
        tri = [(xc - WALL_T / 2, WALL_H, -HALF_Z), (xc - WALL_T / 2, WALL_H, HALF_Z), (xc - WALL_T / 2, RIDGE_Y - 0.02, 0)]
        b.prism(tri, "x", WALL_T, "M_WallPlanks")
        # Window: frame, cross muntins and glass, pushed slightly out of the wall.
        out = xc + sx * 0.11
        b.box((out, y0 - 0.05, WIN_Z), (0.05, 0.1, WIN_W + 0.2), "M_Trim")
        b.box((out, y1 + 0.05, WIN_Z), (0.05, 0.1, WIN_W + 0.2), "M_Trim")
        b.box((out, (y0 + y1) / 2, w0 - 0.05), (0.05, WIN_H + 0.2, 0.1), "M_Trim")
        b.box((out, (y0 + y1) / 2, w1 + 0.05), (0.05, WIN_H + 0.2, 0.1), "M_Trim")
        b.box((xc, (y0 + y1) / 2, WIN_Z), (0.04, WIN_H, 0.04), "M_Trim")
        b.box((xc, (y0 + y1) / 2, WIN_Z), (0.04, 0.04, WIN_W), "M_Trim")
        b.box((xc, (y0 + y1) / 2, WIN_Z), (0.02, WIN_H, WIN_W), "M_Glass")
        objs.append(b.finish(collection))

    # Roof: two slabs with stepped shingle rows, overhanging the walls, plus a ridge board.
    b = Builder("HS_Roof", ["M_Roof", "M_Trim"])
    overhang_x, overhang_z = 0.3, 0.35
    run = HALF_Z + overhang_z
    slope_len = run / math.cos(PITCH)
    length = 2 * (HALF_X + overhang_x)
    rows = 9
    for sz in (-1, 1):
        mid_run = run / 2
        center_y = RIDGE_Y + 0.08 - mid_run * math.tan(PITCH)
        b.box((0, center_y, sz * mid_run), (length, 0.1, slope_len), "M_Roof", rot_x=sz * PITCH)
        for r in range(rows):
            t = (r + 0.5) / rows
            d = t * run
            cy = RIDGE_Y + 0.15 - d * math.tan(PITCH)
            b.box((0, cy, sz * d), (length, 0.05, slope_len / rows + 0.04), "M_Roof", rot_x=sz * (PITCH + math.radians(3)))
    b.box((0, RIDGE_Y + 0.17, 0), (length + 0.05, 0.12, 0.22), "M_Trim")
    # Fascia boards along the gable edges.
    for sx in (-1, 1):
        for sz in (-1, 1):
            mid_run = run / 2
            cy = RIDGE_Y - 0.02 - mid_run * math.tan(PITCH)
            b.box((sx * (HALF_X + overhang_x), cy, sz * mid_run), (0.06, 0.2, slope_len), "M_Trim", rot_x=sz * PITCH)
    objs.append(b.finish(collection))

    # Door leaf (separate, pivot at its hinge side) and trap door lid (pivot at its back edge).
    b = Builder("HS_Door", ["M_Door", "M_Iron"])
    b.box((DOOR_W / 2 - 0.02, DOOR_H / 2, 0), (DOOR_W - 0.04, DOOR_H - 0.02, 0.06), "M_Door")
    for yy in (0.4, DOOR_H - 0.4):
        b.box((DOOR_W / 2, yy, -0.04), (DOOR_W - 0.12, 0.12, 0.03), "M_Door")
    # Iron thumb-latch handle on the outside face (-z): back plate, two standoffs and a pull grip,
    # with the thumb press above it; inside (+z) a latch bar with a lift knob drops into a keeper.
    hx, hy = DOOR_W - 0.13, DOOR_H * 0.47
    b.box((hx, hy, -0.037), (0.07, 0.26, 0.014), "M_Iron")                                     # back plate
    for dy in (-0.08, 0.08):
        b.box((hx, hy + dy, -0.062), (0.024, 0.024, 0.05), "M_Iron")                         # standoffs
    b.box((hx, hy, -0.092), (0.03, 0.2, 0.026), "M_Iron")                                      # pull grip
    b.box((hx, hy + 0.15, -0.05), (0.03, 0.022, 0.04), "M_Iron", rot_x=0.4)                  # thumb press
    b.box((DOOR_W - 0.16, hy + 0.13, 0.042), (0.26, 0.03, 0.024), "M_Iron")                   # latch bar (inside)
    b.box((DOOR_W - 0.2, hy + 0.1, 0.06), (0.025, 0.06, 0.025), "M_Iron")                     # lift knob (inside)
    door = b.finish(collection)
    door.location = U(-DOOR_W / 2, FLOOR_TOP, -3.0)
    objs.append(door)

    b = Builder("HS_Trapdoor", ["M_Door", "M_Iron"])
    b.box((0, 0.025, -TRAP / 2), (TRAP - 0.02, 0.05, TRAP - 0.02), "M_Door")
    for zz in (-0.2, -0.8):
        b.box((0, 0.055, zz), (TRAP - 0.1, 0.02, 0.1), "M_Door")
    b.box((0, 0.059, -0.5), (0.16, 0.02, 0.16), "M_Iron")                                  # ring plate, on the lid
    trap = b.finish(collection)
    trap.location = U(TRAP_X, FLOOR_TOP, TRAP_Z + TRAP / 2)
    objs.append(trap)
    return objs


# ---------------------------------------------------------------- review renders and export

def render_views(objs, out_dir):
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.light = "STUDIO"
    scene.display.shading.color_type = "MATERIAL"
    scene.display.shading.show_shadows = True
    scene.display.shading.show_cavity = True
    scene.render.resolution_x, scene.render.resolution_y = 1280, 860
    scene.render.film_transparent = False
    scene.world = bpy.data.worlds.new("Review")
    scene.world.color = (0.62, 0.62, 0.62)

    cam_data = bpy.data.cameras.new("ReviewCam")
    cam = bpy.data.objects.new("ReviewCam", cam_data)
    scene.collection.objects.link(cam)
    scene.camera = cam
    target = U(0, 1.6, 0)
    views = {
        "threequarter": U(-9.5, 7.5, -10.5),
        "front": U(0, 2.2, -14),
        "gable": U(14, 2.6, 0),
        "back": U(7, 6, 11),
    }
    os.makedirs(out_dir, exist_ok=True)
    for name, pos in views.items():
        cam.location = pos
        cam.rotation_euler = (target - pos).to_track_quat("-Z", "Y").to_euler()
        cam_data.lens = 40
        scene.render.filepath = os.path.join(out_dir, f"house_{name}.png")
        bpy.ops.render.render(write_still=True)

    # Interior from above with the roof and the front wall hidden, like the in-game cutaway.
    hidden = [o for o in objs if o.name in ("HS_Roof", "HS_Wall_Front")]
    for o in hidden:
        o.hide_render = True
    pos = U(0, 9, -6.5)
    cam.location = pos
    cam.rotation_euler = (U(0, 0.5, 0.3) - pos).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = os.path.join(out_dir, "house_interior.png")
    bpy.ops.render.render(write_still=True)
    for o in hidden:
        o.hide_render = False
    bpy.data.objects.remove(cam)


def export_fbx(objs, path):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    for o in bpy.context.scene.objects:
        o.select_set(o in objs)
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z", axis_up="Y", bake_space_transform=True, mesh_smooth_type="FACE",
        object_types={"MESH"}, add_leaf_bones=False, path_mode="AUTO")


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    p = argparse.ArgumentParser()
    p.add_argument("--root", required=True)
    a = p.parse_args(argv)

    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    collection = bpy.data.collections.new("House")
    scene.collection.children.link(collection)

    objs = build(collection)
    src = os.path.join(a.root, "SourceArt", "blender", "house")
    os.makedirs(src, exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(src, "SM_House.blend"))
    render_views(objs, os.path.join(src, "review"))
    export_fbx(objs, os.path.join(a.root, "Assets", "_Project", "Art", "Environment", "Ch0", "SM_House.fbx"))
    tris = sum(len(o.data.polygons) for o in objs)
    print(f"[house] objects={len(objs)} faces={tris}")


if __name__ == "__main__":
    main()
