"""The cellar ladder of Uncle Henry's house (playtest N-24; the user asked for this one to be modelled in Blender, no Tripo).
Home-made: two rough-hewn rails, not quite straight, with round rungs pushed through them and showing a little past
the far side. Rung spacing comes from Em's climbing clip: her hands and feet rise 0.52 m a cycle, two rungs, at 21
degrees from upright, so 0.2785 m along the rails. Rails stand 0.41 m apart, where the clip's hands are.

Coordinates: Blender X across, Z along the rails (Unity tips the whole ladder 21 degrees), origin where the rails
cross the floor. Rung k is at z = -0.06 + 0.2785 k. UVs are 1 unit = 1 m with the grain along the wood, for M_WoodWeathered.
Exported for Unity with the house/yard settings (-Z forward, Y up).

Headless:  blender -b --factory-startup --python ladder_build.py -- --root D:/GameDev/YellowBrickRoad
"""
import math
import os
import random
import sys

import bmesh
import bpy
from mathutils import Vector

TOP = 0.48             # above the floor
BOTTOM = -2.65         # below the floor, into the dark
RAIL_X = 0.205
RAIL_WIDE = 0.055      # across the ladder's face
RAIL_DEEP = 0.042      # front to back
CHAMFER = 0.009
RUNG_RADIUS = 0.0165
RUNG_STEP = 0.2785
RUNG_FIRST = -0.06
SEED = 1900


def rail(bm, uv, x, rng):
    """One rail: a chamfered bar in short lengths, each ring pushed a little off true."""
    lengths = int((TOP - BOTTOM) / 0.16)
    bow = rng.uniform(0.002, 0.006) * rng.choice((-1, 1))
    phase = rng.uniform(0.0, math.pi)
    hw, hd, c = RAIL_WIDE / 2, RAIL_DEEP / 2, CHAMFER
    section = [(hw - c, hd), (hw, hd - c), (hw, c - hd), (hw - c, -hd), (c - hw, -hd), (-hw, c - hd), (-hw, hd - c), (c - hw, hd)]
    rings = []
    for i in range(lengths + 1):
        z = BOTTOM + (TOP - BOTTOM) * i / lengths
        off_x = bow * math.sin(z * 1.1 + phase) + rng.uniform(-0.0012, 0.0012)
        off_y = rng.uniform(-0.0012, 0.0012)
        thick = rng.uniform(0.97, 1.03)
        rings.append([bm.verts.new((x + off_x + px * thick, off_y + py * thick, z)) for px, py in section])
    run = [0.0]
    for k in range(len(section)):
        a, b = section[k], section[(k + 1) % len(section)]
        run.append(run[-1] + math.dist(a, b))
    for i in range(lengths):
        for k in range(len(section)):
            n = (k + 1) % len(section)
            face = bm.faces.new((rings[i][k], rings[i][n], rings[i + 1][n], rings[i + 1][k]))
            u0, u1 = run[k] + x, run[k + 1] + x
            v0 = BOTTOM + (TOP - BOTTOM) * i / lengths
            v1 = BOTTOM + (TOP - BOTTOM) * (i + 1) / lengths
            for loop, co in zip(face.loops, ((u0, v0), (u1, v0), (u1, v1), (u0, v1))):
                loop[uv].uv = co
    # The sawn ends: the top one slightly slanted, as if cut by eye.
    for ring, flip in ((rings[0], True), (rings[-1], False)):
        face = bm.faces.new(list(reversed(ring)) if flip else ring)
        for loop in face.loops:
            loop[uv].uv = (loop.vert.co.x + 0.3, loop.vert.co.y + 0.3)
    slant = rng.uniform(-0.012, 0.012)
    for v in rings[-1]:
        v.co.z += slant * (v.co.x - x) / (RAIL_WIDE / 2)


def rung(bm, uv, z, rng):
    """One round rung, worn thinner in the middle where feet go, right through both rails and a little past."""
    sides = 8
    half = RAIL_X + RAIL_WIDE / 2 + 0.014
    tilt = rng.uniform(-0.004, 0.004)
    offset = rng.uniform(-0.002, 0.002)
    stations = [-1.0, -0.72, -0.3, 0.3, 0.72, 1.0]
    rings = []
    for s in stations:
        radius = RUNG_RADIUS * (1.0 - 0.14 * max(0.0, 1.0 - abs(s) / 0.72)) * rng.uniform(0.98, 1.02)
        ring = []
        for a in range(sides):
            angle = a / sides * math.tau
            ring.append(bm.verts.new((s * half, offset + math.cos(angle) * radius, z + s * tilt + math.sin(angle) * radius)))
        rings.append(ring)
    for i in range(len(stations) - 1):
        for a in range(sides):
            n = (a + 1) % sides
            face = bm.faces.new((rings[i][a], rings[i][n], rings[i + 1][n], rings[i + 1][a]))
            u0, u1 = a / sides * 0.1 + z, (a + 1) / sides * 0.1 + z
            coords = ((u0, stations[i] * half), (u1, stations[i] * half), (u1, stations[i + 1] * half), (u0, stations[i + 1] * half))
            for loop, co in zip(face.loops, coords):
                loop[uv].uv = co
    for ring, flip in ((rings[0], True), (rings[-1], False)):
        face = bm.faces.new(list(reversed(ring)) if flip else ring)
        for loop in face.loops:
            loop[uv].uv = (loop.vert.co.y, loop.vert.co.z)


def build(root):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    rng = random.Random(SEED)
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    rail(bm, uv, -RAIL_X, rng)
    rail(bm, uv, RAIL_X, rng)
    k = 0
    while True:
        z = RUNG_FIRST + RUNG_STEP * k
        if z > TOP - 0.1:
            break
        k += 1
    count = 0
    z = RUNG_FIRST + RUNG_STEP * (k - 1)
    while z > BOTTOM + 0.08:
        rung(bm, uv, z, rng)
        count += 1
        z -= RUNG_STEP
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new("SM_CellarLadder")
    bm.to_mesh(mesh)
    bm.free()
    for polygon in mesh.polygons:
        polygon.use_smooth = False
    material = bpy.data.materials.new("M_WoodWeathered")
    mesh.materials.append(material)
    body = bpy.data.objects.new("SM_CellarLadder", mesh)
    bpy.context.scene.collection.objects.link(body)
    body.select_set(True)
    bpy.context.view_layer.objects.active = body

    out = os.path.join(root, "Assets", "_Project", "Art", "Environment", "Ch0")
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(out, "SM_CellarLadder.fbx"), use_selection=True, object_types={"MESH"},
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
        bake_space_transform=True, mesh_smooth_type="FACE", bake_anim=False)
    corners = [Vector(c) for c in body.bound_box]
    size = Vector((max(c.x for c in corners) - min(c.x for c in corners), max(c.y for c in corners) - min(c.y for c in corners), max(c.z for c in corners) - min(c.z for c in corners)))
    print(f"[ladder_build] {count} rungs, {len(mesh.polygons)} faces, {size.x:.3f} x {size.y:.3f} x {size.z:.3f} m")


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else ["--root", "D:/GameDev/YellowBrickRoad"]
    build(args[args.index("--root") + 1])
