"""The Winged Monkey's wings (N-157 after; the commander, 2026-11-06): Tripo rigged only the body, so its wings went with its arms.
Three bones a side under mixamorig:Spine2 (WingL1..3 on the left, +x in Blender, WingR1..3), from the root on the shoulder
blade up to the top of the wing's arc, out to the wrist, and down the primaries to the tip; every wing vertex weighted
to them by where it hangs along the span, the root blended into the back. Not Humanoid bones: the avatar and the clips
are untouched. Gameplay/WingBeat.cs installs itself on every figure that has them and moves them (flap, glide, fold).

POSES holds the same angles as WingBeat.cs, so that the look-dev here and the game agree; each turn is "from one way toward
another" (from down toward back, ...), which reads the same in Blender and in Unity whatever their handedness.

figure_build.py calls add_wings() for the WingedMonkey after sizing. On its own, for a look:
  blender -b --factory-startup --python figure_wings.py -- --look <folder> [--fbx <built SK_WingedMonkey.fbx>]
"""
import math
import os
import sys

import bpy
from mathutils import Matrix, Quaternion, Vector

# On the figure as built, 1.2 m tall, Blender world, the left wing (+x); the right mirrors it. Measured off the Tripo mesh:
# the root at the top of the shoulder blade, the top of the arc, the wrist where the primaries start, the primaries' tip. The root is high, at the
# leading edge, as a bird's shoulder is: lower, and the wing's inner edge above it swung forward through his shoulder as the wing lay flat.
CHAIN = [Vector((0.075, 0.11, 0.975)), Vector((0.2, 0.135, 0.99)), Vector((0.305, 0.17, 0.87)), Vector((0.355, 0.2, 0.4))]
# Which vertices are wing: behind the back and on the arm's side bones as Tripo weighted them.
WING_BONES = ("Shoulder", "Arm", "ForeArm", "Hand")
BEHIND = 0.025

# Angles in degrees. pitch: the wing's trailing edge from hanging down toward the back (the wing lies flat to fly);
# rise: the wing from out toward up, at the root; open2, open3: the forearm and the primaries from down toward out, in the wing.
GLIDE = {"pitch": 76.0, "rise": 6.0, "open2": 34.0, "open3": 56.0}
FOLD = {"pitch": 8.0, "rise": -6.0, "open2": -6.0, "open3": -10.0}
BEAT = 8.5   # radians a second: Ch7Flyer's beat, so that the body rises on the downstroke


def flap(t):
    """The beat at time t: top of the stroke where Ch7Flyer's body starts to rise; the wing tucks its hand on the way up."""
    a = t * BEAT + math.pi / 2.0
    up = max(0.0, -math.sin(a))
    return {"pitch": 72.0 + 8.0 * math.sin(a), "rise": 12.0 + 40.0 * math.cos(a), "open2": 36.0 - 22.0 * up, "open3": 58.0 - 44.0 * up}


def towards(a, b, degrees):
    """The turn that takes direction a toward direction b by `degrees`."""
    axis = a.cross(b)
    if axis.length < 1e-6:
        return Quaternion()
    return Quaternion(axis.normalized(), math.radians(degrees))


def turns(side, angles):
    """The three bones' turns in the character's space at rest. side: +1 left (+x), -1 right."""
    down, back, up = Vector((0.0, 0.0, -1.0)), Vector((0.0, 1.0, 0.0)), Vector((0.0, 0.0, 1.0))
    out = Vector((side, 0.0, 0.0))
    first = towards(out, up, angles["rise"]) @ towards(down, back, angles["pitch"])
    return [first, towards(down, out, angles["open2"]), towards(down, out, angles["open3"])]


def names(side):
    return [f"Wing{'L' if side > 0 else 'R'}{i}" for i in (1, 2, 3)]


def smooth(a, b, x):
    t = max(0.0, min(1.0, (x - a) / (b - a)))
    return t * t * (3.0 - 2.0 * t)


def add_wings(armature, body):
    """The bones and the weights. Call with the figure at its height (world metres)."""
    inv = armature.matrix_world.inverted()
    bpy.ops.object.select_all(action="DESELECT")
    armature.select_set(True)
    bpy.context.view_layer.objects.active = armature
    bpy.ops.object.mode_set(mode="EDIT")
    eb = armature.data.edit_bones
    for side in (1, -1):
        parent = eb["mixamorig:Spine2"]
        pts = [Vector((p.x * side, p.y, p.z)) for p in CHAIN]
        for i, name in enumerate(names(side)):
            b = eb.get(name) or eb.new(name)
            b.head = inv @ pts[i]
            b.tail = inv @ pts[i + 1]
            b.roll = 0.0
            b.parent = parent
            b.use_connect = i > 0
            b.use_deform = True
            parent = b
    bpy.ops.object.mode_set(mode="OBJECT")

    groups = {g.index: g.name.replace("mixamorig:", "") for g in body.vertex_groups}
    for side in (1, -1):
        for name in names(side):
            if name not in body.vertex_groups:
                body.vertex_groups.new(name=name)
    spine = body.vertex_groups["mixamorig:Spine2"]
    mw = body.matrix_world
    elbow_x, wrist_x = CHAIN[1].x, CHAIN[2].x
    counts = {1: 0, -1: 0}
    for v in body.data.vertices:
        p = mw @ v.co
        if p.y < BEHIND or abs(p.x) < 0.035:
            continue
        side = 1 if p.x > 0 else -1
        lr = "Left" if side > 0 else "Right"
        top = max(v.groups, key=lambda g: g.weight) if len(v.groups) else None
        if top is None or not any(groups[top.group] == lr + k for k in WING_BONES):
            continue
        x = abs(p.x)
        # Where it hangs along the span: on the upper arm, the forearm or the primaries, blended at the joints.
        w3 = smooth(wrist_x - 0.035, wrist_x + 0.035, x)
        w2 = smooth(elbow_x - 0.045, elbow_x + 0.045, x) * (1.0 - w3)
        w1 = 1.0 - w2 - w3
        # The root grows out of the back, only right where it joins: the feathers above and below it go with the wing.
        root = smooth(0.045, 0.015, (Vector((x, p.y, p.z)) - CHAIN[0]).length) * smooth(0.085, 0.055, p.y)
        ws = {names(side)[0]: w1 * (1.0 - root), names(side)[1]: w2, names(side)[2]: w3}
        for g in list(v.groups):
            body.vertex_groups[g.group].remove([v.index])
        for name, w in ws.items():
            if w > 0.001:
                body.vertex_groups[name].add([v.index], w, "REPLACE")
        if root > 0.001:
            spine.add([v.index], w1 * root, "REPLACE")
        counts[side] += 1
    print(f"[figure_wings] wing vertices: left {counts[1]}, right {counts[-1]}")
    return counts


def pose(armature, angles_by_side):
    """Sets the wing bones' pose from the character-space turns, as WingBeat.cs does: each bone's own turn = R0^-1 * turn * R0."""
    for side in (1, -1):
        for name, turn in zip(names(side), turns(side, angles_by_side)):
            pb = armature.pose.bones[name]
            r0 = (armature.matrix_world.to_quaternion() @ pb.bone.matrix_local.to_quaternion()).normalized()
            pb.rotation_mode = "QUATERNION"
            pb.rotation_quaternion = r0.inverted() @ turn @ r0
    bpy.context.view_layer.update()


def look(folder, fbx=None):
    sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "ec_city"))
    sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "ch7"))
    import ch7_shapes  # the kit's paths
    import ec_blend as B
    root = "D:/GameDev/YellowBrickRoad"
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=fbx or f"{root}/Assets/_Project/Art/Characters/WingedMonkey/SK_WingedMonkey.fbx")
    body = next(o for o in bpy.context.scene.objects if o.type == "MESH")
    armature = next(o for o in bpy.context.scene.objects if o.type == "ARMATURE")
    if "WingL1" not in armature.data.bones:
        add_wings(armature, body)
    m = body.data.materials[0]
    m.use_nodes = True
    tree = m.node_tree
    b = next(n for n in tree.nodes if n.type == "BSDF_PRINCIPLED")
    t = tree.nodes.new("ShaderNodeTexImage")
    t.image = bpy.data.images.load(f"{root}/Assets/_Project/Art/Characters/WingedMonkey/T_WingedMonkey_BaseColor.jpg")
    tree.links.new(t.outputs["Color"], b.inputs["Base Color"])
    armature.hide_render = True
    B.sky_world(top=(0.55, 0.65, 0.8), horizon=(0.9, 0.88, 0.82), strength=1.0)
    B.sun(azimuth_deg=215, elevation_deg=48, energy=2.0)
    os.makedirs(folder, exist_ok=True)
    poses = [("rest", None), ("fold", FOLD), ("glide", GLIDE)] + [(f"flap{int(f * 100):02d}", flap((f * 2.0 * math.pi - math.pi / 2.0) / BEAT)) for f in (0.0, 0.25, 0.5, 0.75)]
    for tag, angles in poses:
        if angles is None:
            for pb in armature.pose.bones:
                pb.rotation_quaternion = Quaternion()
            bpy.context.view_layer.update()
        else:
            pose(armature, angles)
        for view, eye in (("back", (0.9, 3.2, 1.9)), ("side", (3.4, -0.6, 1.0)), ("front", (-1.0, -3.2, 1.3))):
            B.camera(eye, (0.0, 0.1, 0.75), 50.0)
            B.render(f"{folder}/{tag}_{view}.png", 520, 520, 10)


if __name__ == "__main__" and "--" in sys.argv:
    args = sys.argv[sys.argv.index("--") + 1:]
    if "--look" in args:
        look(args[args.index("--look") + 1], args[args.index("--fbx") + 1] if "--fbx" in args else None)
