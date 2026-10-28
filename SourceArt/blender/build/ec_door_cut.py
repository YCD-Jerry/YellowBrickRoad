"""The Emerald City's Tripo gates come with their doors shut and fused to the frame (SM_EC_CityGate:
the two leaves are part of one mesh, so nothing can walk through). This cuts the door out of such a
model and writes three FBX next to it, for Chapter 6's builder:

  SM_<name>_Frame.fbx   the gate without its door: the opening is clear
  SM_<name>_LeafL.fbx   the left leaf (model's -X half of the door)
  SM_<name>_LeafR.fbx   the right leaf (+X half)

All three keep the gate's own origin, so put back together they are the whole gate; the builder hangs
each leaf on its hinge by the edge it draws (OzProps6.BuildCityWalls).

The door is every face whose centre lies inside the arched opening (half width W, from the sill up,
the arch springing at height S and reaching T at the middle) and within D of the door plane (P along
the model's depth, Blender y; 0 is the model's middle); the leaves split at x = 0. SM_EC_PalaceFacade's
door stands on its steps (sill 4.39 m) and deep in its front (P = -6.9). Same UVs and texture (T_<name>_BaseColor.png), same axes and units as the
source (Unity: +Z out of the door, Y up), so the frame sits exactly where the whole gate did.

Headless:
  blender -b --factory-startup --python SourceArt/blender/build/ec_door_cut.py -- --root D:/GameDev/YellowBrickRoad --name EC_CityGate --width 2.15 --spring 5.4 --top 7.5 --depth 0.6
  ... --name EC_PalaceFacade --width 1.6 --sill 4.39 --spring 12.4 --top 13.8 --plane -6.9 --depth 0.45
  ... --name EC_PalaceGate --width 1.85 --spring 4.6 --top 5.9 --plane 0.15 --depth 0.65
"""
import math
import os
import sys

import bmesh
import bpy


def arg(args, key, default=None):
    return args[args.index(key) + 1] if key in args else default


def export(objects, path):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objects:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, object_types={"MESH"},
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
        bake_space_transform=True, mesh_smooth_type="FACE", bake_anim=False, path_mode="STRIP")


def build(root, name, half, spring, top, depth, plane=0.0, sill=0.0):
    folder = os.path.join(root, "Assets", "_Project", "Art", "Environment", "Ch6")
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=os.path.join(folder, f"SM_{name}.fbx"))
    meshes = [o for o in bpy.data.objects if o.type == "MESH"]
    bpy.ops.object.select_all(action="DESELECT")
    for o in meshes:
        o.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    if len(meshes) > 1:
        bpy.ops.object.join()
    gate = bpy.context.view_layer.objects.active
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

    def in_door(c):
        if abs(c.x) >= half or abs(c.y - plane) > depth or c.z < sill - 0.05:
            return False
        rise = (top - spring) * math.sqrt(max(0.0, 1.0 - (c.x / half) ** 2))
        return c.z < spring + rise

    # Split the door faces off into their own object, then that object into left and right.
    bpy.ops.object.mode_set(mode="EDIT")
    bm = bmesh.from_edit_mesh(gate.data)
    for f in bm.faces:
        f.select = in_door(f.calc_center_median())
    count = sum(1 for f in bm.faces if f.select)
    bmesh.update_edit_mesh(gate.data)
    bpy.ops.mesh.separate(type="SELECTED")
    bpy.ops.object.mode_set(mode="OBJECT")
    door = next(o for o in bpy.context.selected_objects if o != gate)
    gate.name = f"SM_{name}_Frame"

    bpy.ops.object.select_all(action="DESELECT")
    door.select_set(True)
    bpy.context.view_layer.objects.active = door
    bpy.ops.object.mode_set(mode="EDIT")
    bm = bmesh.from_edit_mesh(door.data)
    for f in bm.faces:
        f.select = f.calc_center_median().x >= 0.0
    bmesh.update_edit_mesh(door.data)
    bpy.ops.mesh.separate(type="SELECTED")
    bpy.ops.object.mode_set(mode="OBJECT")
    right = next(o for o in bpy.context.selected_objects if o != door)
    left = door
    left.name, right.name = f"SM_{name}_LeafL", f"SM_{name}_LeafR"

    for o in (gate, left, right):
        export([o], os.path.join(folder, f"{o.name}.fbx"))
        dims = o.dimensions
        print(f"[ec_door_cut] {o.name}: {len(o.data.polygons)} faces, {dims.x:.2f} x {dims.y:.2f} x {dims.z:.2f} m")
    print(f"[ec_door_cut] {name}: {count} door faces cut out")


if __name__ == "__main__" and "--" in sys.argv:
    a = sys.argv[sys.argv.index("--") + 1:]
    build(arg(a, "--root"), arg(a, "--name"), float(arg(a, "--width", "2.15")), float(arg(a, "--spring", "5.4")),
          float(arg(a, "--top", "7.5")), float(arg(a, "--depth", "0.3")), float(arg(a, "--plane", "0")), float(arg(a, "--sill", "0")))
