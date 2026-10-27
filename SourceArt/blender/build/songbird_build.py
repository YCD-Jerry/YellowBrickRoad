"""The Oz songbird from Tripo (ART-131, blue-and-white sheet; Smart Mesh P2.0 multiview, textured, no
rig), made ready for Unity: decimated under the prop budget, sized like a storybook bird, feet at the
origin, exported with the project's FBX settings (-Z forward, Y up). One mesh serves all three plumages;
the other two colours are the same texture hue-shifted (songbird_textures.py).

Headless:
  blender -b --factory-startup --python SourceArt/blender/build/songbird_build.py -- --root D:/GameDev/YellowBrickRoad
"""
import os
import sys

import bpy
from mathutils import Vector

HEIGHT = 0.22          # metres, a plump little bird readable from the ground
TRI_BUDGET = 5000      # PRD 10.4: small props


def build(root):
    src = os.path.join(root, "SourceArt", "tripo", "songbird", "songbird_tripo_p2_v1.fbx")
    out = os.path.join(root, "Assets", "_Project", "Art", "Environment", "Ch1")
    os.makedirs(out, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=src)
    mesh = next(o for o in bpy.data.objects if o.type == "MESH")
    bpy.ops.object.select_all(action="DESELECT")
    mesh.select_set(True)
    bpy.context.view_layer.objects.active = mesh
    # Free it of Tripo's empties, keeping its place, then bake everything into the vertices.
    bpy.ops.object.parent_clear(type="CLEAR_KEEP_TRANSFORM")
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

    tris = sum(len(p.vertices) - 2 for p in mesh.data.polygons)
    if tris > TRI_BUDGET:
        mod = mesh.modifiers.new("Decimate", "DECIMATE")
        mod.ratio = (TRI_BUDGET * 0.96) / tris
        bpy.ops.object.modifier_apply(modifier=mod.name)
    tris_after = sum(len(p.vertices) - 2 for p in mesh.data.polygons)

    corners = [mesh.matrix_world @ Vector(c) for c in mesh.bound_box]
    lo = Vector((min(c.x for c in corners), min(c.y for c in corners), min(c.z for c in corners)))
    hi = Vector((max(c.x for c in corners), max(c.y for c in corners), max(c.z for c in corners)))
    scale = HEIGHT / (hi.z - lo.z)
    # Feet on the origin, centred in plan.
    centre = Vector(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z))
    for v in mesh.data.vertices:
        v.co = (v.co - centre) * scale
    bpy.ops.object.shade_smooth()
    mesh.name = mesh.data.name = "Songbird"

    bpy.ops.export_scene.fbx(
        filepath=os.path.join(out, "SM_Songbird.fbx"), use_selection=True, object_types={"MESH"},
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
        bake_space_transform=True, mesh_smooth_type="FACE", bake_anim=False, path_mode="STRIP")
    size = hi - lo
    print(f"[songbird_build] {tris} -> {tris_after} tris, {HEIGHT} m tall, length {size.y * scale:.3f} m, "
          f"width {size.x * scale:.3f} m (Tripo faces {'-Y' if abs(lo.y) > abs(hi.y) else '+Y'} by extent) -> {out}")


if __name__ == "__main__" and "--" in sys.argv:
    args = sys.argv[sys.argv.index("--") + 1:]
    build(args[args.index("--root") + 1])
