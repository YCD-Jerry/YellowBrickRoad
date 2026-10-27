"""Build the Munchkin's round house for Chapter 1 in Blender, headless and reproducible.

    blender -b --factory-startup --python munchkin_house_build.py -- --root D:/GameDev/YellowBrickRoad

Reference: ART-125 v1 (concept/ART-125_munchkin_house_v1.png) and the house in ART-120c/d/e. The book:
"Each was round, with a big dome for a roof", painted blue, the Munchkins' favourite colour. A pale blue
round wall on a plinth ring, a deep blue dome with a lip and a knob on top, two round windows glowing
warm, an arched plank door in a raised arch frame with a brass knob, and stepping stones to the door.

Unity coordinates via furniture_build.U (x right, y up, z forward), metres, origin on the ground at the
centre of the wall, door facing -z. Round parts are lathed and smooth shaded; trim stays crisp.
"""
import argparse
import math
import os
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import furniture_build as fb  # noqa: E402

U = fb.U

WALL_R, WALL_H = 2.2, 2.3          # the Munchkins are about 1.45 m tall; the door suits them
PLINTH_R, PLINTH_H = 2.33, 0.26
DOME_R, DOME_H = 2.55, 2.0         # a flattened hemisphere that overhangs the wall a little
DOOR_W, DOOR_H = 1.0, 1.85         # arch opening: straight sides, round top
WINDOW_R, WINDOW_Y, WINDOW_YAW = 0.36, 1.35, 52.0

COLORS = {
    "M_MunchkinWall": (0.56, 0.73, 0.92),
    "M_MunchkinTrim": (0.66, 0.80, 0.96),
    "M_MunchkinDome": (0.10, 0.26, 0.78),
    "M_MunchkinDoor": (0.20, 0.38, 0.74),
    "M_WindowFrame": (0.46, 0.33, 0.21),
    "M_WindowGlow": (1.00, 0.76, 0.42),
    "M_Brass": (0.72, 0.55, 0.22),
    "M_Stone": (0.78, 0.74, 0.66),
}


class House:
    def __init__(self, name):
        self.name = name
        self.bm = bmesh.new()
        self.materials = []
        self.smooth = set()

    def slot(self, material):
        if material not in self.materials:
            self.materials.append(material)
        return self.materials.index(material)

    def lathe(self, profile, material, segments=48, smooth=True):
        """Surface of revolution about the y axis: profile is [(radius, height), ...] bottom to top;
        a radius of 0 closes it with a pole. Returns its vertices, to move or turn the part."""
        rings = []
        for r, h in profile:
            if r < 1e-5:
                rings.append([self.bm.verts.new(U(0, h, 0))])
                continue
            rings.append([self.bm.verts.new(U(r * math.cos(2 * math.pi * i / segments), h,
                                                 r * math.sin(2 * math.pi * i / segments))) for i in range(segments)])
        index = self.slot(material)
        faces = []
        for a, b in zip(rings, rings[1:]):
            for i in range(segments):
                j = (i + 1) % segments
                if len(a) == 1:
                    quad = (a[0], b[i], b[j])
                elif len(b) == 1:
                    quad = (a[i], b[0], a[j])
                else:
                    quad = (a[i], b[i], b[j], a[j])
                f = self.bm.faces.new(quad)
                f.material_index = index
                faces.append(f)
        if smooth:
            self.smooth.update(faces)
        return [v for ring in rings for v in ring]

    def prism(self, outline, depth, material, z, yaw=0.0, lift=0.0, smooth=False):
        """A flat shape in the x-y plane (outline of (x, y) points, counter-clockwise seen from -z),
        `depth` thick from z towards -z, then turned by `yaw` degrees about the vertical axis
        (positive turns the door side towards +x) and raised by `lift`."""
        front = [self.bm.verts.new(U(x, y + lift, z - depth)) for x, y in outline]
        back = [self.bm.verts.new(U(x, y + lift, z)) for x, y in outline]
        index = self.slot(material)
        faces = [self.bm.faces.new(front), self.bm.faces.new(list(reversed(back)))]
        n = len(outline)
        for i in range(n):
            j = (i + 1) % n
            faces.append(self.bm.faces.new((front[i], back[i], back[j], front[j])))
        for f in faces:
            f.material_index = index
        if yaw:
            self.turn(front + back, yaw)
        if smooth:
            self.smooth.update(faces)
        return faces

    def turn(self, verts, yaw):
        # Unity +yaw about y; in Blender space (U flips x and z) that is a rotation about +z by +yaw.
        bmesh.ops.rotate(self.bm, cent=Vector(), matrix=Matrix.Rotation(math.radians(yaw), 3, "Z"), verts=verts)

    def finish(self, collection):
        bmesh.ops.recalc_face_normals(self.bm, faces=self.bm.faces)
        fb.planar_uv(self.bm)
        for f in self.bm.faces:
            f.smooth = f in self.smooth
        mesh = bpy.data.meshes.new(self.name)
        self.bm.to_mesh(mesh)
        self.bm.free()
        for m in self.materials:
            mesh.materials.append(material(m))
        obj = bpy.data.objects.new(self.name, mesh)
        collection.objects.link(obj)
        return obj


def material(name):
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    color = COLORS[name]
    mat.diffuse_color = (*color, 1.0)
    mat.use_nodes = True
    bsdf = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    bsdf.inputs["Roughness"].default_value = 0.85 if name != "M_Brass" else 0.35
    if name == "M_WindowGlow":
        bsdf.inputs["Emission Color"].default_value = (*color, 1.0)
        bsdf.inputs["Emission Strength"].default_value = 1.5
    return mat


def circle(radius, n=32, cx=0.0, cy=0.0):
    return [(cx + radius * math.cos(2 * math.pi * i / n), cy + radius * math.sin(2 * math.pi * i / n)) for i in range(n)]


def arch_outline(width, height, n=16):
    """Straight sides and a semicircular top, base at y = 0."""
    r = width / 2
    spring = height - r
    pts = [(r, 0.0), (r, spring)]
    pts += [(r * math.cos(math.pi * i / n), spring + r * math.sin(math.pi * i / n)) for i in range(1, n)]
    pts += [(-r, spring), (-r, 0.0)]
    return pts


def wall_z(x, r=WALL_R):
    """z of the round wall's front face at sideways offset x (the door side is -z)."""
    return -math.sqrt(max(r * r - x * x, 0.0))


def build():
    h = House("SM_MunchkinHouse")

    # Plinth ring, wall, and a soft roll where the wall meets the dome.
    h.lathe([(PLINTH_R, 0.0), (PLINTH_R, PLINTH_H - 0.04), (PLINTH_R - 0.04, PLINTH_H), (WALL_R, PLINTH_H)], "M_MunchkinTrim")
    h.lathe([(WALL_R, PLINTH_H), (WALL_R, WALL_H)], "M_MunchkinWall")
    # Dome: a flattened hemisphere with a rounded lip that overhangs the wall, closed underneath.
    dome = [(WALL_R - 0.05, WALL_H), (DOME_R - 0.06, WALL_H - 0.02), (DOME_R, WALL_H + 0.06), (DOME_R + 0.01, WALL_H + 0.16)]
    for k in range(1, 17):
        a = (math.pi / 2) * k / 16
        dome.append((DOME_R * math.cos(a), WALL_H + 0.16 + DOME_H * math.sin(a)))
    dome[-1] = (0.0, dome[-1][1])
    h.lathe(dome, "M_MunchkinDome")
    top = WALL_H + 0.16 + DOME_H
    # The knob on top: a collar and a ball.
    h.lathe([(0.0, top - 0.05), (0.34, top - 0.05), (0.36, top + 0.04), (0.3, top + 0.1), (0.0, top + 0.1)], "M_MunchkinDome", segments=24)
    knob = [(0.0, top + 0.08)]
    for k in range(1, 12):
        a = math.pi * k / 12 - math.pi / 2
        knob.append((0.27 * math.cos(a), top + 0.35 + 0.27 * math.sin(a)))
    knob.append((0.0, top + 0.62))
    h.lathe(knob, "M_MunchkinDome", segments=24)

    # Door: a raised arch frame, the plank door set just inside it, planks marked by thin battens, a knob.
    z_door = wall_z(DOOR_W / 2 + 0.16)
    frame_outer = arch_outline(DOOR_W + 0.32, DOOR_H + 0.16)
    frame_inner = arch_outline(DOOR_W, DOOR_H)
    # The frame as a ring: outer arch minus inner arch, made as strips between the two outlines.
    for (ox, oy), (ox2, oy2), (ix, iy), (ix2, iy2) in zip(frame_outer, frame_outer[1:], frame_inner, frame_inner[1:]):
        h.prism([(ox, oy), (ox2, oy2), (ix2, iy2), (ix, iy)], 0.16, "M_MunchkinTrim", z_door + 0.02, lift=PLINTH_H)
    # The wall bulges out most in the middle (z = -WALL_R), so the flat door stands just in front of that,
    # behind the frame's face; its edges' gap to the curving wall is hidden by the frame.
    z_mid = -WALL_R
    h.prism(frame_inner, 0.04, "M_MunchkinDoor", z_mid - 0.005, lift=PLINTH_H)
    for x in (-0.25, 0.0, 0.25):
        h.prism([(x - 0.012, 0.04), (x + 0.012, 0.04), (x + 0.012, DOOR_H - 0.12 - abs(x) * 0.4), (x - 0.012, DOOR_H - 0.12 - abs(x) * 0.4)],
                0.012, "M_WindowFrame", z_mid - 0.045, lift=PLINTH_H)
    # Brass knob: lathed upright at the origin, then laid on its side to stick out of the door (-z).
    knob_verts = h.lathe([(0.0, 0.0), (0.025, 0.0), (0.03, 0.05), (0.055, 0.08), (0.05, 0.11), (0.0, 0.12)], "M_Brass", segments=12)
    bmesh.ops.rotate(h.bm, cent=Vector(), matrix=Matrix.Rotation(-math.pi / 2, 3, "X"), verts=knob_verts)
    bmesh.ops.translate(h.bm, vec=U(0.33, PLINTH_H + 0.95, z_mid - 0.04), verts=knob_verts)

    # Round windows either side: a wooden ring frame, warm glowing glass, a cross of glazing bars.
    for side in (-1, 1):
        yaw = side * WINDOW_YAW
        z = -WALL_R         # in front of the wall's bulge; the ring frame reaches back into the wall at its sides
        ring = []
        outer, inner = circle(WINDOW_R + 0.11, 28, 0, WINDOW_Y), circle(WINDOW_R, 28, 0, WINDOW_Y)
        for i in range(28):
            j = (i + 1) % 28
            ring.append([outer[i], outer[j], inner[j], inner[i]])
        for quad in ring:
            h.prism(quad, 0.16, "M_MunchkinTrim", z + 0.1, yaw=yaw)
        h.prism(circle(WINDOW_R + 0.01, 28, 0, WINDOW_Y), 0.02, "M_WindowGlow", z - 0.005, yaw=yaw)
        h.prism([(-0.022, WINDOW_Y - WINDOW_R), (0.022, WINDOW_Y - WINDOW_R), (0.022, WINDOW_Y + WINDOW_R), (-0.022, WINDOW_Y + WINDOW_R)],
                0.03, "M_WindowFrame", z - 0.025, yaw=yaw)
        h.prism([(-WINDOW_R, WINDOW_Y - 0.022), (WINDOW_R, WINDOW_Y - 0.022), (WINDOW_R, WINDOW_Y + 0.022), (-WINDOW_R, WINDOW_Y + 0.022)],
                0.03, "M_WindowFrame", z - 0.025, yaw=yaw)

    # A half-moon door step, then stepping stones down the path (-z): flat rounded ovals.
    for (x, z, rx, rz, height) in ((0.0, -2.42, 0.75, 0.42, 0.16), (-0.15, -3.05, 0.42, 0.3, 0.07),
                                   (0.12, -3.65, 0.4, 0.28, 0.06), (-0.1, -4.25, 0.38, 0.27, 0.05)):
        stone = h.lathe([(0.0, 0.0), (1.0, 0.0), (1.0, height - 0.03), (0.92, height), (0.0, height)], "M_Stone", segments=20)
        bmesh.ops.scale(h.bm, vec=Vector((rx, rz, 1.0)), verts=stone)
        bmesh.ops.translate(h.bm, vec=U(x, 0.0, z), verts=stone)
    return h


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    parser = argparse.ArgumentParser()
    parser.add_argument("--root", required=True)
    a = parser.parse_args(argv)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    collection = bpy.data.collections.new("MunchkinHouse")
    bpy.context.scene.collection.children.link(collection)
    obj = build().finish(collection)

    src = os.path.join(a.root, "SourceArt", "blender", "munchkin_house")
    os.makedirs(os.path.join(src, "review"), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(src, "SM_MunchkinHouse.blend"))
    review(obj, os.path.join(src, "review"))

    out_dir = os.path.join(a.root, "Assets", "_Project", "Art", "Environment", "Ch1")
    os.makedirs(out_dir, exist_ok=True)
    for o in bpy.context.scene.objects:
        o.select_set(o is obj)
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(out_dir, "SM_MunchkinHouse.fbx"), use_selection=True, apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True,
        mesh_smooth_type="FACE", object_types={"MESH"}, add_leaf_bones=False)
    print(f"[munchkin_house] faces={len(obj.data.polygons)} materials={len(obj.data.materials)}")


def review(obj, out_dir):
    """Workbench renders from the front three-quarter (as ART-125) and the side, for comparing with the sheet."""
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.light = "STUDIO"
    scene.display.shading.color_type = "MATERIAL"
    scene.display.shading.show_shadows = True
    scene.display.shading.show_cavity = True
    scene.render.resolution_x, scene.render.resolution_y = 1200, 900
    scene.world = bpy.data.worlds.new("Review")
    scene.world.color = (0.62, 0.62, 0.62)
    cam = bpy.data.objects.new("ReviewCam", bpy.data.cameras.new("ReviewCam"))
    scene.collection.objects.link(cam)
    scene.camera = cam
    target = U(0, 2.2, 0)
    for name, pos in (("front", U(0.0, 2.6, -11.0)), ("threequarter", U(-6.5, 4.0, -8.5)), ("side", U(10.5, 2.4, 0.0))):
        cam.location = pos
        cam.rotation_euler = (target - pos).to_track_quat("-Z", "Y").to_euler()
        scene.render.filepath = os.path.join(out_dir, f"munchkin_house_{name}.png")
        bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam)


if __name__ == "__main__":
    main()
