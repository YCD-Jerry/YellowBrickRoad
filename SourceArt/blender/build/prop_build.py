"""Small props from Tripo (Smart Mesh P2.0, textured, no skeleton), made ready for Unity.

- Scaled to their real size (Tripo hands them over 1 m across their longest side).
- Origin at the centre of the base, standing on it, so Unity places them on a shelf or table top.
- Exported as FBX with the house/yard settings (-Z forward, Y up), and the texture copied beside it.

Headless:
  blender -b --factory-startup --python SourceArt/blender/build/prop_build.py -- --root D:/GameDev/YellowBrickRoad
"""
import os
import shutil
import sys

import bpy
from mathutils import Vector

PROPS = {
    # name: (Tripo folder, file stem, width across in metres, Unity folder)
    # ART-126b: Dorothy's basket of bread, a hand basket about 34 cm across.
    "Basket": ("basket", "basket_tripo_p2_v1", 0.34, "Props"),
}


def build(root):
    for name, (folder, stem, width, unity_folder) in PROPS.items():
        bpy.ops.wm.read_factory_settings(use_empty=True)
        source = os.path.join(root, "SourceArt", "tripo", folder, f"{stem}.fbx")
        bpy.ops.import_scene.fbx(filepath=source)
        meshes = [o for o in bpy.data.objects if o.type == "MESH"]
        bpy.ops.object.select_all(action="DESELECT")
        for o in meshes:
            o.select_set(True)
        bpy.context.view_layer.objects.active = meshes[0]
        if len(meshes) > 1:
            bpy.ops.object.join()
        body = bpy.context.view_layer.objects.active
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        corners = [body.matrix_world @ v.co for v in body.data.vertices]
        lo = Vector((min(c.x for c in corners), min(c.y for c in corners), min(c.z for c in corners)))
        hi = Vector((max(c.x for c in corners), max(c.y for c in corners), max(c.z for c in corners)))
        scale = width / max(hi.x - lo.x, hi.y - lo.y)
        base = Vector(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z))
        for v in body.data.vertices:
            v.co = (v.co - base) * scale
        body.name = f"SM_{name}"
        out = os.path.join(root, "Assets", "_Project", "Art", unity_folder)
        os.makedirs(out, exist_ok=True)
        bpy.ops.export_scene.fbx(
            filepath=os.path.join(out, f"SM_{name}.fbx"), use_selection=True, object_types={"MESH"},
            apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
            bake_space_transform=True, mesh_smooth_type="FACE", bake_anim=False)
        textures = os.path.join(root, "SourceArt", "tripo", folder, f"{stem}.fbm")
        picture = next(os.path.join(textures, f) for f in os.listdir(textures))
        shutil.copyfile(picture, os.path.join(out, f"T_{name}_BaseColor" + os.path.splitext(picture)[1]))
        size = (hi - lo) * scale
        print(f"[prop_build] {name}: {len(body.data.polygons)} faces, {size.x:.3f} x {size.y:.3f} x {size.z:.3f} m -> {out}")


if __name__ == "__main__" and "--" in sys.argv:
    args = sys.argv[sys.argv.index("--") + 1:]
    build(args[args.index("--root") + 1])
