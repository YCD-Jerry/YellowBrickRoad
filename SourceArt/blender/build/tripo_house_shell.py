"""Dorothy's Kansas farmhouse: the Tripo exterior (ART-187 v2, HD H3.1 multiview) made to fit the prologue's house.

The prologue's SM_House (house_build.py) is a set of parts the story drives (HS_Floor, HS_Wall_*, HS_Roof,
HS_Door, HS_Trapdoor: the room cutaway, the door leaf, the cyclone-cellar lid), so the Tripo model does not
replace it. It is an exterior shell, SM_HouseExterior, that sits round it:
  - long walls along x, the door wall towards Unity -z (Blender +Y here, as for the Chapter 1 props);
  - the wall footprint (measured on the walls, below the eaves) scaled to the plan's 7.2 x 6.2 m outside,
    centred on the house origin, its foot on the ground;
  - T_HouseDoor.png baked from the door Tripo painted, straight on and hinge side left, for the real door leaf
    (Ch0GrayboxBuilder.AddDoorFaces), before the cut takes it away;
  - the openings cut out of the shell's walls: the door 1.2 x 1.89 m from the floor top (0.25 m), under the model's lintel, stopping at the doorstep (DOOR_FRONT), in the middle of
    the front wall, and in each gable wall the four panes of the window Tripo painted, where it painted them
    (read off straight-on shots, 2026-11-02, GABLE_PANES), so its own frame and glazing bars stay and the room
    shows through. They were once cut at the plan's window (1.0 x 0.8 m), which was not where the model's
    window is: a square hole through the frame with the room in it, like a picture stuck on.
Exported with the project's FBX settings next to T_HouseExterior_BaseColor.png and _Normal.png.

Headless:
  blender -b --factory-startup --python SourceArt/blender/build/tripo_house_shell.py -- --root D:/GameDev/YellowBrickRoad
"""
import math
import os
import shutil
import sys

import bmesh
import bpy
from mathutils import Vector

FOLDER, STEM = "dorothy_house", "dorothy_house_tripo_h31_v1"
OUT = os.path.join("Assets", "_Project", "Art", "Environment", "Ch0")
HALF_X, HALF_Y = 3.6, 3.1            # outer wall faces (house_build HALF_X, HALF_Z)
FLOOR_TOP = 0.25
DOOR_W, DOOR_H = 1.2, 1.89   # up to the underside of Tripo's own lintel (2.14 m, read off a straight-on shot, 2026-11-02)
DOOR_FRONT = 3.09                     # the door's cut stops here, where Tripo's doorstep starts (read off the step's faces, 2026-11-02)
PAINTED_DOOR = (-0.63, 0.65, 0.35, 2.12)   # the painted door's Blender x from, to and height from, to
# Each gable's window panes, keyed by the Unity x side: (Unity z from, z to) for its two columns, (height from, to) for its two rows.
GABLE_PANES = {
    1: (((0.13, 0.68), (0.79, 1.33)), ((1.20, 1.60), (1.67, 2.08))),      # +x
    -1: (((0.02, 0.57), (0.66, 1.23)), ((1.20, 1.61), (1.67, 2.09))),     # -x
}
RIDGE_Z = 2.6 + HALF_Y * math.tan(math.radians(28.0))   # house_build RIDGE_Y (walls 2.6 m, pitch 28 degrees)
CUT_DEPTH = 0.35                     # how far from the wall plane faces count as that wall
ROOM_X, ROOM_Y = 3.43, 2.955         # the room side of the shell's wall faces (±3.47, ±2.99 measured); nothing of the shell may come further in than this
ROOM_Z = (0.2, 2.55)                 # from the floor to under the eaves


def load(path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=path)
    meshes = [o for o in bpy.data.objects if o.type == "MESH"]
    bpy.ops.object.select_all(action="DESELECT")
    for o in meshes:
        o.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    bpy.ops.object.parent_clear(type="CLEAR_KEEP_TRANSFORM")
    if len(meshes) > 1:
        bpy.ops.object.join()
    body = bpy.context.view_layer.objects.active
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    return body


def bounds(vs):
    return (Vector((min(c.x for c in vs), min(c.y for c in vs), min(c.z for c in vs))),
            Vector((max(c.x for c in vs), max(c.y for c in vs), max(c.z for c in vs))))


def turn(body, angle):
    body.rotation_euler = (0, 0, angle)
    bpy.ops.object.transform_apply(rotation=True)


def bake_door(body, path):
    """The painted door, front faces only, from the texture alone (no light). Gaps between boards are filled from their neighbours."""
    import numpy as np
    x0, x1, z0, z1 = PAINTED_DOOR
    w, h = 1024, 1416
    tex = bpy.data.images.load(os.path.join(os.path.dirname(path), "T_HouseExterior_BaseColor.png"))
    tw, th = tex.size
    src = np.empty(tw * th * 4, dtype=np.float32)
    tex.pixels.foreach_get(src)
    src = src.reshape(th, tw, 4)
    out = np.zeros((h, w, 3), dtype=np.float32)
    done = np.zeros((h, w), dtype=bool)
    me = body.data
    uv = me.uv_layers.active.data
    sx, sz = w / (x1 - x0), h / (z1 - z0)
    for p in me.polygons:
        if p.normal.y < 0.2:
            continue
        vs = [me.vertices[i].co for i in p.vertices]
        if max(v.x for v in vs) < x0 or min(v.x for v in vs) > x1 or max(v.z for v in vs) < z0 or min(v.z for v in vs) > z1 or min(v.y for v in vs) < HALF_Y - CUT_DEPTH:
            continue
        uvs = [uv[l].uv for l in p.loop_indices]
        for t in range(1, len(vs) - 1):
            a, b, c = vs[0], vs[t], vs[t + 1]
            ua, ub, uc = uvs[0], uvs[t], uvs[t + 1]
            d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z)
            if abs(d) < 1e-10:
                continue
            for py in range(max(int((min(a.z, b.z, c.z) - z0) * sz), 0), min(int((max(a.z, b.z, c.z) - z0) * sz) + 1, h)):
                for qx in range(max(int((min(a.x, b.x, c.x) - x0) * sx), 0), min(int((max(a.x, b.x, c.x) - x0) * sx) + 1, w)):
                    X, Z = x0 + (qx + 0.5) / sx, z0 + (py + 0.5) / sz
                    l1 = ((b.z - c.z) * (X - c.x) + (c.x - b.x) * (Z - c.z)) / d
                    l2 = ((c.z - a.z) * (X - c.x) + (a.x - c.x) * (Z - c.z)) / d
                    l3 = 1 - l1 - l2
                    if l1 < 0 or l2 < 0 or l3 < 0:
                        continue
                    u, v = l1 * ua.x + l2 * ub.x + l3 * uc.x, l1 * ua.y + l2 * ub.y + l3 * uc.y
                    out[py, qx] = src[int((v % 1) * th) % th, int((u % 1) * tw) % tw, :3]
                    done[py, qx] = True
    for _ in range(64):
        if done.all():
            break
        total, count = np.zeros_like(out), np.zeros((h, w), dtype=np.float32)
        for axis, shift in ((0, 1), (0, -1), (1, 1), (1, -1)):
            total += np.roll(out * done[..., None], shift, axis)
            count += np.roll(done, shift, axis)
        grow = ~done & (count > 0)
        out[grow] = total[grow] / count[grow, None]
        done |= grow
    rgba = np.concatenate((out, np.ones((h, w, 1), dtype=np.float32)), axis=2)
    img = bpy.data.images.new("T_HouseDoor", w, h, alpha=False)
    img.pixels.foreach_set(rgba.ravel())
    img.filepath_raw = path
    img.file_format = "PNG"
    img.save()
    print(f"[house] door baked: {path}")


def build(root, out=None):
    body = load(os.path.join(root, "SourceArt", "tripo", FOLDER, f"{STEM}.fbx"))
    vs = [v.co for v in body.data.vertices]
    lo, hi = bounds(vs)
    h = hi.z - lo.z
    band = lambda a, b: [c for c in (v.co for v in body.data.vertices) if lo.z + a * h < c.z < lo.z + b * h]
    # Long walls along x.
    wl, wh = bounds(band(0.15, 0.35))
    if wh.y - wl.y > wh.x - wl.x:
        turn(body, math.pi / 2)
    # Door wall towards +Y: the doorstep is the lowest thing that sticks out of the wall footprint.
    vs = [v.co for v in body.data.vertices]
    lo, hi = bounds(vs)
    wl, wh = bounds(band(0.15, 0.35))
    centre = (wl + wh) / 2
    low = [c for c in vs if c.z < lo.z + 0.06 * h and not (wl.y + 0.02 < c.y < wh.y - 0.02)]
    step_y = sum(c.y for c in low) / max(len(low), 1) - centre.y
    if step_y < 0:
        turn(body, math.pi)
    vs = [v.co for v in body.data.vertices]
    lo, hi = bounds(vs)
    wl, wh = bounds(band(0.15, 0.35))
    sx, sy = 2 * HALF_X / (wh.x - wl.x), 2 * HALF_Y / (wh.y - wl.y)
    cx, cy = (wl.x + wh.x) / 2, (wl.y + wh.y) / 2
    # Height: the ridge (highest point of the middle half of the roof, away from the chimney at one end) at the
    # plan's ridge height, so the walls and roof pitch come out as house_build's.
    mid = [c for c in (v.co for v in body.data.vertices) if abs(c.x - cx) < 0.25 * (wh.x - wl.x)]
    sz = RIDGE_Z / (max(c.z for c in mid) - lo.z)
    for v in body.data.vertices:
        v.co = Vector(((v.co.x - cx) * sx, (v.co.y - cy) * sy, (v.co.z - lo.z) * sz))
    lo, hi = bounds([v.co for v in body.data.vertices])
    print(f"[house] scale x{sx:.3f} y{sy:.3f} z{sz:.3f}; now {hi.x-lo.x:.2f} x {hi.y-lo.y:.2f} x {hi.z:.2f} m (with eaves, step)")

    bake_door(body, os.path.join(root, OUT, "T_HouseDoor.png") if out is None else os.path.join(out, "T_HouseDoor.png"))

    # Openings: the shell is an open surface, so booleans cap the holes. Instead each opening's four sides are
    # bisected into the mesh (straight edges) and the faces inside the box are deleted.
    openings = [
        ("door", (0.0, (HALF_Y - CUT_DEPTH + DOOR_FRONT) / 2, FLOOR_TOP + DOOR_H / 2), (DOOR_W, DOOR_FRONT - (HALF_Y - CUT_DEPTH), DOOR_H), 1),
    ]
    for side, (columns, rows) in GABLE_PANES.items():
        for z0, z1 in columns:
            for h0, h1 in rows:
                # Unity +z is Blender -Y here, and Unity +x is Blender -X.
                openings.append((f"pane x{side:+d} z{z0}", (-side * HALF_X, -(z0 + z1) / 2, (h0 + h1) / 2), (2 * CUT_DEPTH, z1 - z0, h1 - h0), 0))
    bm = bmesh.new()
    bm.from_mesh(body.data)
    for name, centre, size, depth_axis in openings:
        c, half = Vector(centre), Vector(size) / 2
        for axis in range(3):
            if axis == depth_axis and name != "door":
                continue    # the depth axis is not bisected, but the doorstep keeps a straight edge
            for sign in (-1, 1):
                co = c.copy()
                co[axis] += sign * half[axis]
                no = Vector((0, 0, 0))
                no[axis] = 1
                # Only the faces round the opening: a plane through the whole mesh left a dark band up and down the
                # wall along its line, where the split changed the smooth normals.
                faces = [f for f in bm.faces if all(min(v.co[k] for v in f.verts) <= c[k] + half[k] and max(v.co[k] for v in f.verts) >= c[k] - half[k] for k in range(3))]
                geom = list({v for f in faces for v in f.verts}) + list({e for f in faces for e in f.edges}) + faces
                bmesh.ops.bisect_plane(bm, geom=geom, plane_co=co, plane_no=no)
        inside = [f for f in bm.faces if all(abs(f.calc_center_median()[k] - c[k]) < half[k] - 1e-4 for k in range(3))]
        bmesh.ops.delete(bm, geom=inside, context="FACES")
        print(f"[house] {name}: {len(inside)} faces cut")
    # Tripo's surface has spikes and the sides of its painted recesses reaching up to 0.4 m into the room (N-87, the user's
    # screenshot 48: black and pale shards either side of the door). Pressed flat onto the wall's room side, so nothing is
    # left sticking in and no hole opens in the walls. The roof is left alone.
    pressed = 0
    for v in bm.verts:
        if not ROOM_Z[0] < v.co.z < ROOM_Z[1] or abs(v.co.x) > 3.7 or abs(v.co.y) > 3.2:
            continue
        over_x, over_y = ROOM_X - abs(v.co.x), ROOM_Y - abs(v.co.y)
        if over_x <= 0 or over_y <= 0:
            continue    # already on or outside a wall
        # To the nearest wall.
        if over_y <= over_x:
            v.co.y = math.copysign(ROOM_Y, v.co.y)
        else:
            v.co.x = math.copysign(ROOM_X, v.co.x)
        pressed += 1
    print(f"[house] {pressed} vertices pressed back out of the room")
    # The cuts leave n-gons that Unity's importer calls self-intersecting and drops: triangulate them here.
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4], quad_method="BEAUTY", ngon_method="BEAUTY")
    bm.to_mesh(body.data)
    bm.free()

    bpy.ops.object.shade_smooth()
    body.name = body.data.name = "SM_HouseExterior"
    # The boolean cutters bring an empty material slot; keep only the house's own material.
    keep = [m for m in body.data.materials if m is not None]
    for poly in body.data.polygons:
        if body.data.materials[poly.material_index] is None:
            poly.material_index = 0
    while len(body.data.materials) > len(keep):
        body.data.materials.pop(index=len(body.data.materials) - 1)
    for i, m in enumerate(keep):
        body.data.materials[i] = m
        m.name = "M_HouseExterior"
    tris = sum(len(p.vertices) - 2 for p in body.data.polygons)
    dest = os.path.join(root, OUT) if out is None else out
    os.makedirs(dest, exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    body.select_set(True)
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(dest, "SM_HouseExterior.fbx"), use_selection=True, object_types={"MESH"},
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
        bake_space_transform=True, mesh_smooth_type="FACE", bake_anim=False, path_mode="STRIP")
    textures = os.path.join(root, "SourceArt", "tripo", FOLDER, f"{STEM}.fbm")
    for f in os.listdir(textures):
        low = f.lower()
        if "basecolor" in low:
            shutil.copyfile(os.path.join(textures, f), os.path.join(dest, "T_HouseExterior_BaseColor" + os.path.splitext(f)[1].lower()))
        elif "normal" in low:
            shutil.copyfile(os.path.join(textures, f), os.path.join(dest, "T_HouseExterior_Normal" + os.path.splitext(f)[1].lower()))
    print(f"[house] SM_HouseExterior: {tris} tris -> {dest}")


if __name__ == "__main__" and "--" in sys.argv:
    args = sys.argv[sys.argv.index("--") + 1:]
    build(args[args.index("--root") + 1], args[args.index("--out") + 1] if "--out" in args else None)
