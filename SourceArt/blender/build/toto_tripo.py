"""Toto from Tripo, rigged in Blender for Unity: replaces the hand-built toto_build.py dog.

    blender -b --factory-startup --python toto_tripo.py -- --root D:/GameDev/YellowBrickRoad [--review DIR]

Source: SourceArt/tripo/toto/toto_tripo_p2_v1.fbx (Tripo Smart Mesh P2.0 multiview from ART-012 v1,
quads, one 4K base colour map). Tripo's own quadruped rig had no neck, head or tail bones, so Toto is
rigged here with the same skeleton and bone names as toto_build.py, which keeps toto_anim.py's clips
(Idle, Walk, Run, Sit, Wag) and Unity's Toto.controller working unchanged.

Steps:
  1. Import, apply Tripo's transform, scale to HEIGHT, paws on the ground at the origin. Faces -Y.
  2. Loose fur: the coat comes with ~45 separate lock islands. Specks are deleted; every other lock is
     kept but skinned rigidly (one blended weight set per lock, taken where it meets the body), so a
     lock moves with the skin under it instead of stretching between bones.
  3. Bones placed from the mesh landmarks (paws, nose, topline, tail), same hierarchy as toto_build.py.
  4. Weights: automatic (heat) weights on a closed voxel shell of the dog, copied onto the real mesh by
     nearest surface; at most 4 bones per vertex for Unity.
  5. Animation from toto_anim.py, then SM_Toto.blend + SK_Toto.fbx (toto_build.save_and_export) and a
     2K copy of the coat texture for Unity.
"""
import argparse
import math
import os
import sys

import bmesh
import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import toto_build as tb  # noqa: E402

HEIGHT = 0.46            # ground to the top of the head hair, as toto_build.py
SPECK_VERTS = 12         # loose islands this small are stray fragments, deleted
RIGID_LOCK_VERTS = 400   # loose islands up to this size are skinned as one rigid piece
VOXEL = 0.006            # weight shell resolution (m)
TEXTURE_SIZE = 2048      # PRD 10.4: companions get 2K textures
MATERIAL = "M_TotoCoat"


def P(fwd, up, side=0.0):
    return tb.P(fwd, up, side)


# ---------------------------------------------------------------- 1. import

def import_mesh(root, coll):
    path = os.path.join(root, "SourceArt", "tripo", "toto", "toto_tripo_p2_v1.fbx")
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=path)
    new = [o for o in bpy.data.objects if o not in before]
    mesh = next(o for o in new if o.type == "MESH")
    for o in new:
        if o is not mesh:
            bpy.data.objects.remove(o, do_unlink=True)
    tb.link(mesh, coll)
    mesh.parent = None
    tb.select_only([mesh], mesh)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

    # Tripo exports the dog facing -Y with its longest side 1 unit; bring it to HEIGHT with the paws on z = 0
    # and the origin centred between the paws.
    co = [v.co for v in mesh.data.vertices]
    lo_z = min(c.z for c in co)
    scale = HEIGHT / (max(c.z for c in co) - lo_z)
    feet = [c for c in co if c.z < lo_z + 0.03 / scale]
    centre = Vector((sum(c.x for c in feet) / len(feet), sum(c.y for c in feet) / len(feet), lo_z))
    for v in mesh.data.vertices:
        v.co = (v.co - centre) * scale
    mesh.name = mesh.data.name = "Toto"

    mat = mesh.data.materials[0]
    mat.name = MATERIAL
    return mesh


# ---------------------------------------------------------------- 2. loose fur

def islands(me):
    bm = bmesh.new()
    bm.from_mesh(me)
    seen, out = set(), []
    for v in bm.verts:
        if v.index in seen:
            continue
        stack, isl = [v], []
        seen.add(v.index)
        while stack:
            a = stack.pop()
            isl.append(a.index)
            for e in a.link_edges:
                b = e.other_vert(a)
                if b.index not in seen:
                    seen.add(b.index)
                    stack.append(b)
        out.append(isl)
    bm.free()
    out.sort(key=len, reverse=True)
    return out


def delete_specks(mesh):
    specks = [i for isl in islands(mesh.data) if len(isl) <= SPECK_VERTS for i in isl]
    if specks:
        bm = bmesh.new()
        bm.from_mesh(mesh.data)
        bm.verts.ensure_lookup_table()
        bmesh.ops.delete(bm, geom=[bm.verts[i] for i in specks], context="VERTS")
        bm.to_mesh(mesh.data)
        bm.free()
    return len(specks)


# ---------------------------------------------------------------- 3. bones

# (name, head, tail, parent, connected) in dog space (fwd, up, side), fitted to the Tripo mesh at HEIGHT:
# paws at fwd +0.164 / -0.153 and side 0.074, nose tip (0.292, 0.325), back line about 0.28 over the
# loin, the long ears hanging behind the eyes, the tail rising from the rump and curling forward over the
# back with its hair falling behind.
LEG_SIDE = 0.068
BONES = [
    ("root", (0.0, 0.0, 0.0), (0.12, 0.0, 0.0), None, False),
    ("hips", (-0.15, 0.2, 0.0), (-0.03, 0.2, 0.0), "root", False),
    ("spine", (-0.03, 0.2, 0.0), (0.08, 0.21, 0.0), "hips", True),
    ("chest", (0.08, 0.21, 0.0), (0.15, 0.26, 0.0), "spine", True),
    ("neck", (0.15, 0.26, 0.0), (0.18, 0.33, 0.0), "chest", True),
    ("head", (0.18, 0.33, 0.0), (0.285, 0.335, 0.0), "neck", True),
    ("tail.1", (-0.2, 0.25, 0.0), (-0.225, 0.3, 0.0), "hips", False),
    ("tail.2", (-0.225, 0.3, 0.0), (-0.23, 0.345, 0.0), "tail.1", True),
    ("tail.3", (-0.23, 0.345, 0.0), (-0.21, 0.37, 0.0), "tail.2", True),
    ("tail.4", (-0.21, 0.37, 0.0), (-0.165, 0.365, 0.0), "tail.3", True),
]
for _s, _t in ((1, "L"), (-1, "R")):
    _x = _s * LEG_SIDE
    BONES += [
        (f"ear.{_t}", (0.15, 0.4, _s * 0.08), (0.13, 0.22, _s * 0.115), "head", False),
        (f"upperarm.{_t}", (0.14, 0.18, _x), (0.15, 0.1, _x), "chest", False),
        (f"forearm.{_t}", (0.15, 0.1, _x), (0.155, 0.035, _x), f"upperarm.{_t}", True),
        (f"frontpaw.{_t}", (0.155, 0.035, _x), (0.19, 0.015, _x), f"forearm.{_t}", True),
        (f"thigh.{_t}", (-0.13, 0.18, _x), (-0.11, 0.11, _x), "hips", False),
        (f"shin.{_t}", (-0.11, 0.11, _x), (-0.15, 0.055, _x), f"thigh.{_t}", True),
        (f"hindfoot.{_t}", (-0.15, 0.055, _x), (-0.15, 0.025, _x), f"shin.{_t}", True),
        (f"hindpaw.{_t}", (-0.15, 0.025, _x), (-0.115, 0.015, _x), f"hindfoot.{_t}", True),
    ]


def armature(coll):
    tb.BONES[:] = BONES  # toto_build.armature reads its module table
    return tb.armature(coll)


# ---------------------------------------------------------------- 4. weights

def weight_shell(mesh, coll):
    """A closed, smooth copy of the dog for heat weighting: the coat's open lock sheets defeat it."""
    shell = mesh.copy()
    shell.data = mesh.data.copy()
    shell.name = "Toto_WeightShell"
    tb.link(shell, coll)
    remesh = shell.modifiers.new("Voxel", "REMESH")
    remesh.mode = "VOXEL"
    remesh.voxel_size = VOXEL
    smooth = shell.modifiers.new("Smooth", "SMOOTH")
    smooth.iterations = 4
    tb.apply_modifiers(shell)
    # Keep only the outer skin: the remesh also wraps cavities inside the coat, which stop heat weighting.
    parts = islands(shell.data)
    if len(parts) > 1:
        bm = bmesh.new()
        bm.from_mesh(shell.data)
        bm.verts.ensure_lookup_table()
        bmesh.ops.delete(bm, geom=[bm.verts[i] for isl in parts[1:] for i in isl], context="VERTS")
        bm.to_mesh(shell.data)
        bm.free()
    print(f"[toto] weight shell: {len(shell.data.vertices)} verts, dropped {len(parts) - 1} inner pieces")
    return shell


def skin(mesh, shell, rig):
    # Bone heat fails to converge on a 0.46 m dog, so weight it at ten times the size.
    for o in (shell, rig):
        o.scale = (10, 10, 10)
    bpy.context.view_layer.update()
    tb.select_only([shell, rig], rig)
    bpy.ops.object.parent_set(type="ARMATURE_AUTO")
    for o in (shell, rig):
        o.scale = (1, 1, 1)
    shell.parent = None
    shell.matrix_world.identity()
    bpy.context.view_layer.update()

    for g in mesh.vertex_groups:
        mesh.vertex_groups.remove(g)
    transfer = mesh.modifiers.new("Weights", "DATA_TRANSFER")
    transfer.object = shell
    transfer.use_vert_data = True
    transfer.data_types_verts = {"VGROUP_WEIGHTS"}
    transfer.vert_mapping = "POLYINTERP_NEAREST"
    transfer.layers_vgroup_select_src = "ALL"
    transfer.layers_vgroup_select_dst = "NAME"
    with bpy.context.temp_override(object=mesh, active_object=mesh):
        bpy.ops.object.datalayout_transfer(modifier=transfer.name)
    tb.apply_modifiers(mesh)
    bpy.data.objects.remove(shell, do_unlink=True)

    rigid = rigid_locks(mesh)

    tb.select_only([mesh], mesh)
    bpy.ops.object.vertex_group_limit_total(group_select_mode="ALL", limit=4)
    bpy.ops.object.vertex_group_normalize_all(group_select_mode="ALL", lock_active=False)
    bpy.ops.object.vertex_group_clean(group_select_mode="ALL", limit=0.001)

    mesh.parent = rig
    arm = mesh.modifiers.new("Armature", "ARMATURE")
    arm.object = rig
    used = {g.name: 0 for g in mesh.vertex_groups}
    for v in mesh.data.vertices:
        for g in v.groups:
            used[mesh.vertex_groups[g.group].name] += 1
    unweighted = sum(1 for v in mesh.data.vertices if not v.groups)
    print("[toto] verts per bone:", ", ".join(f"{k} {n}" for k, n in sorted(used.items())), "| unweighted", unweighted)
    return rigid


def rigid_locks(mesh):
    """Each loose lock takes one weight set: the average over the third of its vertices nearest the main
    body surface, where it grows from the coat."""
    groups = {g.index: g for g in mesh.vertex_groups}
    me = mesh.data
    parts = islands(me)
    body = set(parts[0])
    verts = [v.co for v in me.vertices]
    polys = [tuple(p.vertices) for p in me.polygons if p.vertices[0] in body]
    tree = BVHTree.FromPolygons(verts, polys)
    count = 0
    for isl in parts[1:]:
        if len(isl) > RIGID_LOCK_VERTS:
            continue
        rootward = sorted(isl, key=lambda i: tree.find_nearest(verts[i])[3])[: max(1, len(isl) // 3)]
        total = {}
        for i in rootward:
            for g in me.vertices[i].groups:
                total[g.group] = total.get(g.group, 0.0) + g.weight
        s = sum(total.values()) or 1.0
        for i in isl:
            for g in list(me.vertices[i].groups):
                groups[g.group].remove([i])
            for gi, w in total.items():
                groups[gi].add([i], w / s, "REPLACE")
        count += 1
    return count


# ---------------------------------------------------------------- 5. texture

def texture_for_unity(root, mesh):
    mat = mesh.data.materials[0]
    tex = next(n for n in mat.node_tree.nodes if n.type == "TEX_IMAGE")
    src = tex.image
    out_dir = os.path.join(root, "Assets", "_Project", "Art", "Characters", "Toto", "Textures")
    os.makedirs(out_dir, exist_ok=True)
    img = src.copy()
    img.scale(TEXTURE_SIZE, TEXTURE_SIZE)
    img.filepath_raw = os.path.join(out_dir, "T_TotoCoat_BaseColor.png")
    img.file_format = "PNG"
    img.save()
    return img.filepath_raw


# ---------------------------------------------------------------- review renders

def review(out_dir, rig, mesh, tag):
    """Workbench x-ray renders from the side and front with the bones drawn as thin sticks."""
    os.makedirs(out_dir, exist_ok=True)
    sc = bpy.context.scene
    sc.render.engine = "BLENDER_WORKBENCH"
    sc.display.shading.light = "STUDIO"
    sc.display.shading.color_type = "TEXTURE"
    sc.render.resolution_x, sc.render.resolution_y = 900, 700
    sticks = []
    if rig is not None and tag == "bones":
        sc.display.shading.show_xray = True
        sc.display.shading.xray_alpha = 0.55
        for pb in rig.pose.bones:
            a = rig.matrix_world @ pb.head
            b = rig.matrix_world @ pb.tail
            d = b - a
            bpy.ops.mesh.primitive_cylinder_add(radius=0.004, depth=d.length, location=(a + b) / 2)
            c = bpy.context.active_object
            c.rotation_mode = "QUATERNION"
            c.rotation_quaternion = d.to_track_quat("Z", "Y")
            sticks.append(c)
    else:
        sc.display.shading.show_xray = False
    cam = bpy.data.objects.get("ReviewCam") or bpy.data.objects.new("ReviewCam", bpy.data.cameras.new("ReviewCam"))
    if cam.name not in sc.collection.objects:
        sc.collection.objects.link(cam)
    sc.camera = cam
    cam.data.type = "ORTHO"
    cam.data.ortho_scale = 0.75
    for view, loc, rot in (("side", (2, 0, 0.23), (math.pi / 2, 0, math.pi / 2)),
                           ("front", (0, -2, 0.23), (math.pi / 2, 0, 0)),
                           ("threequarter", (1.4, -1.4, 0.6), (math.radians(75), 0, math.radians(45)))):
        cam.location, cam.rotation_euler = loc, rot
        sc.render.filepath = os.path.join(out_dir, f"toto_{tag}_{view}.png")
        bpy.ops.render.render(write_still=True)
    for c in sticks:
        bpy.data.objects.remove(c, do_unlink=True)


def pose_test(rig, frame_name):
    """Puts the rig in a stretched test pose: head turned, tail swung, one front leg forward, one hind leg back."""
    import toto_anim as ta
    rest = {b.name: b.matrix_local.to_3x3() for b in rig.data.bones}
    pose = {
        "head": ta.yaw(30) @ ta.pitch(-15),
        "neck": ta.pitch(-10),
        "tail.1": ta.yaw(25), "tail.2": ta.yaw(25), "tail.3": ta.yaw(20),
        "upperarm.L": ta.swing(35), "forearm.L": ta.pitch(50),
        "thigh.R": ta.swing(-30), "shin.R": ta.pitch(30),
        "ear.L": ta.roll(-25),
    }
    for pb in rig.pose.bones:
        pb.rotation_mode = "QUATERNION"
        m = pose.get(pb.name)
        if m is not None:
            b = rest[pb.name]
            pb.rotation_quaternion = (b.inverted() @ m @ b).to_quaternion()
    bpy.context.view_layer.update()


def clear_pose(rig):
    for pb in rig.pose.bones:
        pb.rotation_quaternion = (1, 0, 0, 0)
        pb.location = (0, 0, 0)


# ---------------------------------------------------------------- main

def build(root, review_dir=None, stage="all"):
    coll = tb.collection()
    mesh = import_mesh(root, coll)
    specks = delete_specks(mesh)
    rig = armature(coll)
    if review_dir:
        review(review_dir, rig, mesh, "bones")
    if stage == "bones":
        return mesh, rig
    shell = weight_shell(mesh, coll)
    rigid = skin(mesh, shell, rig)
    print(f"[toto] specks removed: {specks} verts, rigid locks: {rigid}")
    if review_dir:
        pose_test(rig, "test")
        review(review_dir, rig, mesh, "posed")
        clear_pose(rig)
    return mesh, rig


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    parser = argparse.ArgumentParser()
    parser.add_argument("--root", required=True)
    parser.add_argument("--review")
    parser.add_argument("--stage", default="all", choices=["bones", "skin", "all"])
    a = parser.parse_args(argv)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    mesh, rig = build(a.root, a.review, a.stage)
    if a.stage != "all":
        return
    import toto_anim
    toto_anim.animate(rig)
    print("[toto] texture:", texture_for_unity(a.root, mesh))
    tb.save_and_export(a.root)


if __name__ == "__main__":
    main()
