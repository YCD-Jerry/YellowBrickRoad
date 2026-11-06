"""Chapter 4's beasts from Tripo (Smart Mesh P2.0 multiview, textured, auto-rigged with Tripo's
"other"/animal skeleton): the Cowardly Lion and a Kalidah, made ready for Unity.

- The rigged export (<folder>_tripo_p2_v1_rigged.fbx) becomes SK_<Name>.fbx: scaled to the height in
  metres, feet on the ground, centred, head towards Unity +z (Tripo faces -Y in Blender), the
  skeleton kept so Unity imports it as Generic and plays the clips below.
- Every animated export beside it (<folder>_tripo_p2_v1_<motion>.fbx, Tripo's preset or generated
  motions) becomes Animations/A_<Name>_<Motion>.fbx at the same scale, animation baked, one clip
  per file, like Dorothy's Mixamo clips.

Headless:
  blender -b --factory-startup --python SourceArt/blender/build/tripo_beast_build.py -- --root D:/GameDev/YellowBrickRoad --only CowardlyLion
"""
import os
import shutil
import sys

import bpy
from mathutils import Vector

BEASTS = {
    # name: (Tripo folder, height in metres, Unity folder under Art/Characters)
    "CowardlyLion": ("lion", 1.8, "CowardlyLion"),    # ART-140; OzProps4's placeholder: mane top 1.8 m
    "Kalidah": ("kalidah", 1.6, "Kalidah"),           # ART-141; head top 1.6 m
    "Wolf": ("ch7_wolf", 1.15, "Wolf"),               # ART-271; 0.9 m at the shoulder, ear tips 1.15 m
    "Cow": ("ch8_cow", 1.75, "Cow"),                  # ART-310 (Chapter 8); 2.2 m long, 1.3 m at the shoulder, horn tips 1.75 m
    "Kitten": ("ch8_kitten", 0.29, "Kitten"),          # ART-311 (Chapter 8); 0.32 m long as the graybox (0.14 x 0.2 x 0.32), 0.29 m to the top of the raised tail, clearly smaller than Toto
}


def import_fbx(path):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=path)
    new = [o for o in bpy.data.objects if o not in before]
    armature = next(o for o in new if o.type == "ARMATURE")
    meshes = [o for o in new if o.type == "MESH"]
    return armature, meshes


def fit(armature, meshes, height):
    """Scales the armature (the meshes ride on it) to `height` and stands it centred on the origin."""
    bpy.context.view_layer.update()
    cs = [m.matrix_world @ v.co for m in meshes for v in m.data.vertices]
    lo = Vector((min(c.x for c in cs), min(c.y for c in cs), min(c.z for c in cs)))
    hi = Vector((max(c.x for c in cs), max(c.y for c in cs), max(c.z for c in cs)))
    s = height / (hi.z - lo.z)
    armature.scale = armature.scale * s
    base = Vector(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z)) * s
    armature.location = armature.location - base
    bpy.context.view_layer.update()
    return s, (hi - lo) * s


def export(objects, path, anim):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objects:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, object_types={"ARMATURE", "MESH"},
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
        bake_space_transform=False, mesh_smooth_type="FACE", use_armature_deform_only=True,
        add_leaf_bones=False, primary_bone_axis="Y", secondary_bone_axis="X",
        bake_anim=anim, bake_anim_use_all_actions=False, bake_anim_use_nla_strips=False,
        bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0)


OUT = None   # --out <folder>: write there instead of the Unity folder, to look before it goes in


def build(root, only=None):
    for name, (folder, height, unity_folder) in BEASTS.items():
        if only and name not in only:
            continue
        src_dir = os.path.join(root, "SourceArt", "tripo", folder)
        rigged = os.path.join(src_dir, f"{folder}_tripo_p2_v1_rigged.fbx")
        if not os.path.isfile(rigged):
            print(f"[beast] {name}: no {rigged}, skipped")
            continue
        out = OUT or os.path.join(root, "Assets", "_Project", "Art", "Characters", unity_folder)
        os.makedirs(out, exist_ok=True)

        bpy.ops.wm.read_factory_settings(use_empty=True)
        armature, meshes = import_fbx(rigged)
        s, size = fit(armature, meshes, height)
        export([armature] + meshes, os.path.join(out, f"SK_{name}.fbx"), anim=False)
        print(f"[beast] {name}: SK scale x{s:.3f}, {size.x:.2f} wide x {size.y:.2f} long x {size.z:.2f} tall, "
              f"{sum(len(m.data.polygons) for m in meshes)} faces, {len(armature.data.bones)} bones -> {out}")
        textures = f"{rigged[:-4]}.fbm"
        # The static SM_ export already left T_<Name>_BaseColor.png (same texture); only copy when missing.
        if os.path.isdir(textures) and not os.path.isfile(os.path.join(out, f"T_{name}_BaseColor.png")):
            for f in os.listdir(textures):
                if f.lower().endswith((".jpg", ".jpeg", ".png")):
                    shutil.copyfile(os.path.join(textures, f), os.path.join(out, f"T_{name}_BaseColor" + os.path.splitext(f)[1].lower()))
                    break

        for f in sorted(os.listdir(src_dir)):
            prefix = f"{folder}_tripo_p2_v1_"
            if not (f.startswith(prefix) and f.endswith(".fbx")) or f.endswith("_rigged.fbx"):
                continue
            motion = f[len(prefix):-4]
            bpy.ops.wm.read_factory_settings(use_empty=True)
            armature, meshes = import_fbx(os.path.join(src_dir, f))
            fit(armature, meshes, height)
            frames = armature.animation_data.action.frame_range if armature.animation_data and armature.animation_data.action else None
            if frames:
                bpy.context.scene.frame_start, bpy.context.scene.frame_end = int(frames[0]), int(frames[1])
            anim_dir = os.path.join(out, "Animations")
            os.makedirs(anim_dir, exist_ok=True)
            clip = os.path.join(anim_dir, f"A_{name}_{motion.capitalize()}.fbx")
            export([armature] + meshes, clip, anim=True)
            print(f"[beast] {name}: {motion} frames {frames} -> {clip}")


if __name__ == "__main__" and "--" in sys.argv:
    args = sys.argv[sys.argv.index("--") + 1:]
    only = args[args.index("--only") + 1].split(",") if "--only" in args else None
    OUT = args[args.index("--out") + 1] if "--out" in args else None
    build(args[args.index("--root") + 1], only)
