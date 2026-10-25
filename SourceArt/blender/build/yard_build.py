"""Build the prologue yard props in Blender, headless and reproducible.

    blender -b --factory-startup --python yard_build.py -- --root D:/GameDev/YellowBrickRoad

References are the approved sheets ART-024 v2 (lean-to shed), ART-040 (stick), ART-041 (split-rail
fence) and ART-042 (hand water pump). Same conventions as furniture_build.py, whose helpers this
reuses: Unity coordinates (x right, y up, z forward, front facing -z), metres, origin at the ground
contact point (the stick's origin is its middle, where the graybox rigidbody sits).
"""
import argparse
import math
import os
import random
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import furniture_build as fb  # noqa: E402

fb.COLORS.update({
    "M_BarnRed": (0.55, 0.27, 0.22),
    "M_WoodWeathered": (0.50, 0.43, 0.34),
    "M_Hay": (0.72, 0.60, 0.38),
    "M_PumpGreen": (0.36, 0.45, 0.36),
})
U = fb.U


class YardPiece(fb.Piece):
    """Adds yaw and in-plane tilt about a pivot, for hinged doors and leaning boards."""

    def box_pivot(self, offset, size, material, pivot, yaw=0.0, tilt=0.0, pitch=0.0):
        """Box at `offset` from `pivot` (Unity coords, radians). `tilt` raises the box's +x end, `pitch`
        raises its +z end, then `yaw` turns it about the vertical axis through the pivot exactly like a
        Unity +Y rotation (+90 degrees takes +x to -z)."""
        sx, sy, sz = size
        verts = bmesh.ops.create_cube(self.bm, size=1.0)["verts"]
        bmesh.ops.scale(self.bm, vec=Vector((sx, sz, sy)), verts=verts)
        if tilt:
            bmesh.ops.rotate(self.bm, cent=Vector(), matrix=Matrix.Rotation(tilt, 3, "Y"), verts=verts)
        if pitch:
            bmesh.ops.rotate(self.bm, cent=Vector(), matrix=Matrix.Rotation(-pitch, 3, "X"), verts=verts)
        bmesh.ops.translate(self.bm, vec=U(*offset), verts=verts)
        if yaw:
            bmesh.ops.rotate(self.bm, cent=Vector(), matrix=Matrix.Rotation(-yaw, 3, "Z"), verts=verts)
        bmesh.ops.translate(self.bm, vec=U(*pivot), verts=verts)
        self._tag(verts, material)


# ---------------------------------------------------------------- shed (ART-024 v2)

SHED_W, SHED_D = 5.0, 4.0
SHED_HIGH, SHED_LOW = 3.1, 2.4      # lean-to roof: high on the left (-x), low on the right
DOOR_X, DOOR_W, DOOR_H = -1.5, 1.2, 2.1


def shed_height(x):
    return SHED_HIGH + (SHED_LOW - SHED_HIGH) * (x + SHED_W / 2) / SHED_W


def shed():
    """Faded red board-and-post shed with a lean-to roof and a doorway in the front (-z); the door is PR_ShedDoor."""
    rng = random.Random(24)
    p = YardPiece("PR_Shed")
    hw, hd = SHED_W / 2, SHED_D / 2
    board, gap, t = 0.22, 0.02, 0.04

    # Corner posts and a sill all round.
    for sx in (-1, 1):
        for sz in (-1, 1):
            h = shed_height(sx * hw) + 0.05
            p.box((sx * (hw - 0.08), h / 2, sz * (hd - 0.08)), (0.16, h, 0.16), "M_WoodWeathered")
    p.box((0, 0.06, -hd + 0.06), (SHED_W, 0.12, 0.12), "M_WoodWeathered")
    p.box((0, 0.06, hd - 0.06), (SHED_W, 0.12, 0.12), "M_WoodWeathered")
    for sx in (-1, 1):
        p.box((sx * (hw - 0.06), 0.06, 0), (0.12, 0.12, SHED_D), "M_WoodWeathered")    # side sills carry the side boards

    def boards_x(z, skip_door):
        x = -hw + 0.16 + board / 2
        while x < hw - 0.16:
            top = shed_height(x) - 0.02 + rng.uniform(-0.03, 0.01)
            in_door = skip_door and abs(x - DOOR_X) < DOOR_W / 2 + board / 2 - 0.02
            bottom = DOOR_H + 0.12 if in_door else 0.06      # boards stand on the sill
            if top > bottom:
                p.box((x, (top + bottom) / 2, z), (board, top - bottom, t), "M_BarnRed")
            x += board + gap

    def boards_z(x, top):
        z = -hd + 0.16 + board / 2
        while z < hd - 0.16:
            h = top - 0.02 + rng.uniform(-0.03, 0.01)
            p.box((x, (h + 0.06) / 2, z), (t, h - 0.06, board), "M_BarnRed")
            z += board + gap

    boards_x(-hd + 0.02, skip_door=True)
    boards_x(hd - 0.02, skip_door=False)
    boards_z(-hw + 0.02, SHED_HIGH)
    boards_z(hw - 0.02, SHED_LOW)

    # Horizontal girts on the outside (ART-024's cross plank on the side wall).
    p.box((hw + 0.022, 2.0, 0), (0.05, 0.14, SHED_D - 0.3), "M_WoodWeathered")      # nailed onto the boards
    p.box((0.6, 1.95, hd + 0.022), (SHED_W - 1.5, 0.14, 0.05), "M_WoodWeathered")

    # Door frame, sill board and doorstep.
    for side in (-1, 1):
        p.box((DOOR_X + side * (DOOR_W / 2 + 0.06), (DOOR_H + 0.15) / 2, -hd - 0.01), (0.12, DOOR_H + 0.15, 0.08), "M_WoodWeathered")
    p.box((DOOR_X, DOOR_H + 0.12, -hd - 0.01), (DOOR_W + 0.36, 0.14, 0.09), "M_WoodWeathered")
    p.box((DOOR_X, 0.08, -hd - 0.3), (DOOR_W + 0.3, 0.16, 0.5), "M_WoodWeathered")

    # Inside: a dark backing behind the boards so the gaps read as shadow, not light, and a hay floor.
    p.box((0, SHED_LOW / 2, hd - 0.07), (SHED_W - 0.3, SHED_LOW, 0.02), "M_WoodDark")
    p.box((-hw + 0.07, SHED_HIGH / 2, 0), (0.02, SHED_HIGH, SHED_D - 0.3), "M_WoodDark")
    p.box((hw - 0.07, SHED_LOW / 2, 0), (0.02, SHED_LOW, SHED_D - 0.3), "M_WoodDark")
    for x0, x1 in ((-hw + 0.1, DOOR_X - DOOR_W / 2), (DOOR_X + DOOR_W / 2, hw - 0.1)):
        p.box(((x0 + x1) / 2, SHED_LOW / 2, -hd + 0.07), (x1 - x0, SHED_LOW, 0.02), "M_WoodDark")
    p.box((0, 0.03, 0), (SHED_W - 0.3, 0.06, SHED_D - 0.3), "M_Hay")

    # Lean-to roof: weathered boards running down the slope, a few of them still red, past every edge.
    slope = math.atan2(SHED_HIGH - SHED_LOW, SHED_W)
    length = math.hypot(SHED_W + 0.7, SHED_HIGH - SHED_LOW)
    eave = hd + 0.35
    z = -eave
    while z < eave - 0.01:
        width = rng.uniform(0.24, 0.32)
        if eave - z - width < 0.15:
            width = eave - z                                   # the last board ends at the eave
        mat = "M_BarnRed" if rng.random() < 0.35 else "M_WoodWeathered"
        lift = rng.uniform(0.0, 0.01)
        center_y = (SHED_HIGH + SHED_LOW) / 2 + 0.12 + lift
        p.box_pivot((0, 0, 0), (length, 0.05, width - 0.006), mat, (0.0, center_y, z + width / 2), tilt=-slope)
        z += width
    # Rafters under the boards, running the full depth and showing their ends front and back.
    for x in (-2.2, -1.1, 0.0, 1.1, 2.2):
        y = shed_height(x) + 0.04
        p.box_pivot((0, 0, 0), (0.12, 0.14, 2 * eave), "M_WoodWeathered", (x, y, 0.0), tilt=-slope)
    return p


# Hinge of the shed door in the shed's own coordinates (Unity): the left jamb, just proud of the front.
SHED_DOOR_HINGE = (DOOR_X - DOOR_W / 2, 0.1, -SHED_D / 2 - 0.06)


def shed_door():
    """The braced shed door on its own, closed, with its origin on the hinge line so Unity can
    swing it open (+72 degrees about Y swings the free edge outward)."""
    p = YardPiece("PR_ShedDoor")
    hinge = (0.0, 0.0, 0.0)
    yaw = 0.0
    n = 5
    w = DOOR_W / n
    for i in range(n):
        p.box_pivot((w * (i + 0.5), DOOR_H / 2, 0), (w - 0.015, DOOR_H - 0.04 * (i % 2), 0.045), "M_BarnRed", hinge, yaw)
    for y in (0.35, DOOR_H - 0.35):
        p.box_pivot((DOOR_W / 2, y, -0.04), (DOOR_W - 0.06, 0.14, 0.04), "M_WoodWeathered", hinge, yaw)
        p.box_pivot((0.06, y, -0.07), (0.16, 0.05, 0.02), "M_Iron", hinge, yaw)
    brace = math.atan2(DOOR_H - 0.7, DOOR_W - 0.2)
    p.box_pivot((DOOR_W / 2, DOOR_H / 2, -0.04), (math.hypot(DOOR_H - 0.7, DOOR_W - 0.2), 0.13, 0.04), "M_WoodWeathered",
                hinge, yaw, tilt=brace)
    p.box_pivot((DOOR_W - 0.1, 1.05, -0.07), (0.05, 0.14, 0.04), "M_Iron", hinge, yaw)
    return p


# ---------------------------------------------------------------- fence (ART-041)

FENCE_SPAN = 2.4


def fence_post(name="PR_FencePost", seed=41):
    rng = random.Random(seed)
    p = YardPiece(name)
    h = 1.12 + rng.uniform(-0.05, 0.05)
    p.box_pivot((0, h / 2, 0), (0.15, h, 0.14), "M_WoodWeathered", (0, 0, 0), yaw=math.radians(rng.uniform(-6, 6)),
                tilt=math.radians(rng.uniform(-2, 2)))
    p.box((0, h + 0.01, 0), (0.12, 0.03, 0.11), "M_WoodWeathered")
    return p


def fence_segment(name, seed):
    """One post at the origin and two split rails reaching the next post FENCE_SPAN along +x."""
    rng = random.Random(seed)
    p = fence_post(name, seed)
    for y in (0.42, 0.82):
        sag = rng.uniform(-0.04, 0.03)
        tilt = math.atan2(sag, FENCE_SPAN)
        p.box_pivot((0, 0, 0), (FENCE_SPAN + 0.25, 0.1, 0.07), "M_WoodWeathered", (FENCE_SPAN / 2, y + sag / 2, -0.1),
                    tilt=tilt, pitch=math.radians(rng.uniform(-8, 8)))
    return p


# ---------------------------------------------------------------- pump (ART-042)

def pump():
    """Old cast-iron hand pump, green paint gone patchy, standing on a little plank platform."""
    p = YardPiece("PR_Pump")
    for sx in (-1, 1):
        for sz in (-1, 1):
            p.box((sx * 0.28, 0.1, sz * 0.28), (0.1, 0.2, 0.1), "M_WoodWeathered")
    for i in range(4):
        p.box((0, 0.23, -0.27 + i * 0.18), (0.72, 0.06, 0.16), "M_WoodWeathered")
    top = 0.26
    p.cylinder((0, top + 0.03, 0), 0.12, 0.06, "M_Iron", 14)
    p.cylinder((0, top + 0.42, 0), 0.075, 0.72, "M_PumpGreen", 14, radius_top=0.065)
    for y in (0.12, 0.45, 0.78):
        p.cylinder((0, top + y, 0), 0.085, 0.04, "M_PumpGreen", 14)
    p.cylinder((0, top + 0.8, 0), 0.08, 0.06, "M_Iron", 14)                  # cap, sitting on the barrel
    # Spout out the front, turning down at the tip.
    p.cylinder((0, top + 0.6, -0.16), 0.035, 0.22, "M_PumpGreen", 10, axis="z")
    p.cylinder((0, top + 0.56, -0.27), 0.032, 0.1, "M_PumpGreen", 10)
    # Handle: a swan-neck bar from the top, rising back and curving down.
    pivot = (0, top + 0.86, 0.02)
    p.box_pivot((0, 0.08, 0.04), (0.04, 0.2, 0.04), "M_PumpGreen", pivot, pitch=math.radians(-25))
    p.box_pivot((0, 0.17, 0.2), (0.035, 0.035, 0.3), "M_PumpGreen", pivot, pitch=math.radians(-12))
    p.box_pivot((0, 0.04, 0.38), (0.035, 0.035, 0.3), "M_PumpGreen", pivot, pitch=math.radians(-55))
    return p


# ---------------------------------------------------------------- stick (ART-040)

def stick():
    """Short weathered stick, slightly crooked, 0.7 m along z, centered on its middle."""
    p = YardPiece("PR_Stick")
    points = [(-0.01, 0.0, -0.35), (0.015, 0.005, -0.12), (-0.005, -0.004, 0.1), (0.02, 0.0, 0.35)]
    radii = [0.026, 0.024, 0.021, 0.018]
    for (a, b, r) in zip(points, points[1:], radii):
        ax, ay, az = a
        bx, by, bz = b
        length = math.dist(a, b)
        yaw = math.atan2(bx - ax, bz - az)
        mid = ((ax + bx) / 2, (ay + by) / 2, (az + bz) / 2)
        verts = bmesh.ops.create_cone(p.bm, cap_ends=True, segments=7, radius1=r, radius2=r * 0.92, depth=length + 0.02)["verts"]
        bmesh.ops.rotate(p.bm, cent=Vector(), matrix=Matrix.Rotation(math.pi / 2, 3, "X"), verts=verts)
        bmesh.ops.rotate(p.bm, cent=Vector(), matrix=Matrix.Rotation(-yaw, 3, "Z"), verts=verts)
        bmesh.ops.translate(p.bm, vec=U(*mid), verts=verts)
        p._tag(verts, "M_WoodDark")
    # Two twig stubs.
    p.box_pivot((0.04, 0.01, 0), (0.07, 0.02, 0.02), "M_WoodDark", (0.0, 0.0, -0.18), yaw=math.radians(-35))
    p.box_pivot((-0.035, 0.008, 0), (0.06, 0.018, 0.018), "M_WoodDark", (0.0, 0.0, 0.2), yaw=math.radians(30))
    return p


def pieces():
    return [shed(), shed_door(), fence_segment("PR_FenceA", 41), fence_segment("PR_FenceB", 42), fence_post(), pump(), stick()]


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    parser = argparse.ArgumentParser()
    parser.add_argument("--root", required=True)
    a = parser.parse_args(argv)

    bpy.ops.wm.read_factory_settings(use_empty=True)
    collection = bpy.data.collections.new("Yard")
    bpy.context.scene.collection.children.link(collection)
    objs = [piece.finish(collection) for piece in pieces()]

    src = os.path.join(a.root, "SourceArt", "blender", "yard")
    os.makedirs(os.path.join(src, "review"), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(src, "SM_Ch0_Yard.blend"))
    fb.render_lineup(objs, os.path.join(src, "review", "yard_lineup.png"))

    out = os.path.join(a.root, "Assets", "_Project", "Art", "Environment", "Ch0", "SM_Ch0_Yard.fbx")
    for o in bpy.context.scene.objects:
        o.select_set(o in objs)
    bpy.ops.export_scene.fbx(
        filepath=out, use_selection=True, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z", axis_up="Y", bake_space_transform=True, mesh_smooth_type="FACE",
        object_types={"MESH"}, add_leaf_bones=False)
    print(f"[yard] pieces={len(objs)} faces={sum(len(o.data.polygons) for o in objs)}")


if __name__ == "__main__":
    main()
