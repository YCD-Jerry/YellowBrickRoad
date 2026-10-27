"""Chapter 1's story figures from Tripo (Smart Mesh P2.0 multiview, textured, auto-rigged with
Tripo's Mixamo skeleton): the Witch of the North and a Munchkin, made ready for Unity.

- Scaled to their height in the book's world (Tripo hands them over 1 m tall).
- The Witch's pointed cap, brim bells and all, is cut off into its own static mesh: in the story
  she takes it off, balances it on her nose and it turns into a slate. Its origin is the centre of
  the brim, so Unity can tip it from there; the brim centre (on the model, in metres) is printed.
- Exported as FBX with the house/yard settings (-Z forward, Y up), skeleton names kept
  (mixamorig:*), so Unity can map them as Humanoid and play the shared clips.

Headless:
  blender -b --factory-startup --python SourceArt/blender/build/figure_build.py -- --root D:/GameDev/YellowBrickRoad
"""
import os
import shutil
import sys

import bmesh
import bpy
from mathutils import Vector

FIGURES = {
    # name: (Tripo folder, height in metres hat and all, Unity folder, hat cut height on the 1 m model or None)
    # The book has the Munchkins "about as tall as Dorothy", and the Witch too; Dorothy is to be a
    # twelve-year-old of about 1.45 m (2026-10-27). Their tall hats count in these heights, so the
    # Witch's head (bone at 1.12 m) and the Munchkin's (1.13 m) come level with hers.
    "WitchNorth": ("witch_north", 1.59, "Witch", 0.755),
    "Munchkin": ("munchkin", 1.65, "Munchkin", None),
    # ART-127: the other two Munchkins' faces; built once their Tripo exports are in SourceArt/tripo/.
    "MunchkinElder": ("munchkin_elder", 1.62, "Munchkin", None),
    "MunchkinMoustache": ("munchkin_moustache", 1.65, "Munchkin", None),
}


def import_rigged(root, folder):
    path = os.path.join(root, "SourceArt", "tripo", folder, f"{folder}_tripo_p2_v1_rigged.fbx")
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=path)
    new = [o for o in bpy.data.objects if o not in before]
    armature = next(o for o in new if o.type == "ARMATURE")
    body = next(o for o in new if o.type == "MESH")
    return armature, body, new


def cut_hat(body, cut):
    """Moves every loose part lying wholly above `cut` (world z) into its own unskinned object."""
    matrix = body.matrix_world
    bm = bmesh.new()
    bm.from_mesh(body.data)
    seen, hat_faces = set(), set()
    for v in bm.verts:
        if v.index in seen:
            continue
        island, stack = [], [v]
        seen.add(v.index)
        while stack:
            x = stack.pop()
            island.append(x)
            for e in x.link_edges:
                o = e.other_vert(x)
                if o.index not in seen:
                    seen.add(o.index)
                    stack.append(o)
        if min((matrix @ x.co).z for x in island) >= cut:
            for x in island:
                hat_faces.update(f.index for f in x.link_faces)
    bm.free()

    bpy.ops.object.select_all(action="DESELECT")
    bpy.context.view_layer.objects.active = body
    body.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="DESELECT")
    bpy.ops.object.mode_set(mode="OBJECT")
    indices = hat_faces
    for poly in body.data.polygons:
        poly.select = poly.index in indices
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.separate(type="SELECTED")
    bpy.ops.object.mode_set(mode="OBJECT")
    hat = next(o for o in bpy.context.selected_objects if o != body)
    # A plain prop: no skin, no parent, transforms applied, origin at the brim's centre.
    for m in list(hat.modifiers):
        hat.modifiers.remove(m)
    hat.vertex_groups.clear()
    world = hat.matrix_world.copy()
    hat.parent = None
    hat.matrix_world = world
    bpy.ops.object.select_all(action="DESELECT")
    hat.select_set(True)
    bpy.context.view_layer.objects.active = hat
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    corners = [hat.matrix_world @ v.co for v in hat.data.vertices]
    lowest = min(c.z for c in corners)
    brim = Vector(((min(c.x for c in corners) + max(c.x for c in corners)) / 2,
                   (min(c.y for c in corners) + max(c.y for c in corners)) / 2, lowest))
    bpy.context.scene.cursor.location = brim
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    hat.name = "WitchHat"
    hat.data.name = "WitchHat"
    return hat, brim


def export(objects, path, armature=True):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objects:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, object_types={"ARMATURE", "MESH"},
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
        bake_space_transform=not armature, mesh_smooth_type="FACE", use_armature_deform_only=True,
        add_leaf_bones=False, primary_bone_axis="Y", secondary_bone_axis="X", bake_anim=False)


def build(root):
    for name, (folder, height, unity_folder, cut) in FIGURES.items():
        if not os.path.isdir(os.path.join(root, "SourceArt", "tripo", folder)):
            print(f"[figure_build] {name}: no Tripo export in SourceArt/tripo/{folder} yet, skipped")
            continue
        bpy.ops.wm.read_factory_settings(use_empty=True)
        armature, body, _ = import_rigged(root, folder)
        hat, brim = (None, None)
        if cut is not None:
            hat, brim = cut_hat(body, cut)
        # To size: the armature carries the body; the hat is scaled about the world origin with it.
        armature.scale = armature.scale * height
        if hat is not None:
            hat.scale = hat.scale * height
            hat.location = hat.location * height
            print(f"[figure_build] {name} hat brim centre (Blender, m): {tuple(round(v * height, 4) for v in brim)}")
        bpy.context.view_layer.update()

        out = os.path.join(root, "Assets", "_Project", "Art", "Characters", unity_folder)
        os.makedirs(out, exist_ok=True)
        export([armature, body], os.path.join(out, f"SK_{name}.fbx"))
        if hat is not None:
            export([hat], os.path.join(out, "SM_WitchHat.fbx"), armature=False)
        textures = os.path.join(root, "SourceArt", "tripo", folder, f"{folder}_tripo_p2_v1_rigged.fbm")
        source = next(os.path.join(textures, f) for f in os.listdir(textures))
        shutil.copyfile(source, os.path.join(out, f"T_{name}_BaseColor" + os.path.splitext(source)[1]))
        if name == "WitchNorth":
            # Her white gown came out grey-beige with the stars lost: graded, plus a metallic map.
            sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
            import figure_textures
            figure_textures.grade_witch(root)
        print(f"[figure_build] {name}: {len(body.data.polygons)} faces, {height} m -> {out}")


if __name__ == "__main__" and "--" in sys.argv:
    args = sys.argv[sys.argv.index("--") + 1:]
    build(args[args.index("--root") + 1])
