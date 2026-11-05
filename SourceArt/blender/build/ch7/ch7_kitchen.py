"""The Yellow Castle's kitchen (book XII: Dorothy works there, "to clean the pots and kettles and sweep the floor and keep the fire fed
with wood"), after ART-287 (inside) and ART-288 (outside): a stone house against the north wall under a yellow standing-seam roof, two
chimneys; inside, yellow stone walls, a flagged floor, beams and boards overhead, a great fireplace with a hood, a masonry stove,
a cupboard (the Golden Cap is kept there), a heavy table.

On Ch7Builder3's graybox, in the castle's frame (ch7_castle.py: east, north, up; origin the yard's middle, Unity (-205, 0, 0)):
the kitchen's walls 0.4 thick from east -7.2 to 7.2 and north 4.8 to the castle wall at 14, its door 1.8 wide in the south wall.
  SM_CastleKitchen     Shell (outside, roof, chimneys, inside, floor, ceiling, fireplace, stove), KitchenDoor (origin on its hinge;
                       it stands open against the wall inside and turns shut with a negative turn about Unity y), Embers (the fire bed).
  SM_KitchenCupboard   Body, DoorL, DoorR (origins on their hinges); its own origin on the floor at its middle, doors to Unity +x.
  SM_KitchenTable      Table, Things (bread board, jug, bowl, cloth); origin on the floor at its middle.
  SM_KitchenPot / SM_KitchenKettle   Pot + PotGrime, Kettle + KettleGrime: the grime a skin over the copper (N-168).
  SM_Broom, SM_AshPiles (AshA, AshB, AshC), SM_HearthLogs (the wood on the fire), SM_FirewoodBasket, SM_Pail, SM_WaterButt, SM_StrawPallet, SM_Loaf.
Small things have their origins on the floor at their middles, so the graybox's spots take them as they are.
Run: blender -b --factory-startup --python ch7_kitchen.py -- [--out <folder>] [--sheet <folder>] [--only A,B]
"""
import os
import random
import sys
from math import cos, pi, radians, sin, sqrt, tau

import bpy
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import ch7_castle as C
from ch7_castle import B, MB, TONES, ashlar, around, bake_ao, block, box, circle, ec_kit, flag, frame, oquad, pieces, side_frame, stone_face, to_kit, tube

SLOTS = ["C7_Roof", "C7_Beam", "C7_Board", "C7_Soot", "C7_StoveIron", "C7_Copper", "C7_Grime", "C7_Ashes", "C7_Ember", "C7_OldStraw", "C7_Linen", "C7_Blanket",
         "C7_Clay", "C7_Bread", "C7_Water", "C7_Broom", "C7_Floor_A", "C7_Floor_B", "C7_Inside"]
for _slot in SLOTS:
    if _slot not in ec_kit.M:
        ec_kit.M[_slot] = len(ec_kit.MATERIALS)
        ec_kit.MATERIALS.append(_slot)
C.LOOK.update({"C7_Roof": (0.92, 0.68, 0.12), "C7_Beam": (0.22, 0.14, 0.08), "C7_Board": (0.32, 0.21, 0.12), "C7_Soot": (0.09, 0.08, 0.07),
               "C7_StoveIron": (0.08, 0.08, 0.085), "C7_Copper": (0.75, 0.38, 0.18), "C7_Grime": (0.1, 0.085, 0.07), "C7_Ashes": (0.36, 0.34, 0.32), "C7_Blanket": (0.33, 0.31, 0.29),
               "C7_Ember": (1.0, 0.35, 0.06), "C7_OldStraw": (0.72, 0.58, 0.3), "C7_Linen": (0.82, 0.76, 0.62), "C7_Clay": (0.6, 0.36, 0.2),
               "C7_Bread": (0.68, 0.44, 0.2), "C7_Water": (0.12, 0.2, 0.22), "C7_Broom": (0.62, 0.5, 0.26), "C7_Floor_A": (0.36, 0.31, 0.25),
               "C7_Floor_B": (0.3, 0.26, 0.21), "C7_Inside": (0.04, 0.035, 0.03)})

E0, E1, N0, N1 = -7.2, 7.2, 4.8, 14.0      # outside of the walls; the north side is the castle wall's face
WT = 0.4
EAVE = 3.5                                   # top of the walls outside
CEIL = 3.2                                   # the ceiling's boards inside
DOOR_HALF, DOOR_TOP = 0.9, 2.5
RIDGE_N = (N0 + N1) / 2
PITCH = 0.45                                 # rise per run
HEARTH = (-5.6, 12.0, 12.9)                  # the fireplace: its middle east, its mouth's front and the firebox's back (north)
STOVE = (5.0, 12.6)
WINDOWS = [(-4.0, 1.5, 2.3), (4.0, 1.5, 2.3)]  # on the south wall: east, sill, head


def roof_z(n):
    """The roof's height over north n: up from the south eave to the ridge, down again to the castle wall."""
    return EAVE - 0.1 + PITCH * (RIDGE_N - abs(n - RIDGE_N) - (N0 - 0.35))


# The south wall's top: up into the roof's underside at the outer face, but under the sheet where the stones stand proud.
WALL_TOP = roof_z(N0 - 0.04) - 0.01


# ---------------------------------------------------------------- the house

def shell_parts():
    rng = random.Random(287)
    mb = MB("Shell")
    mb.push(to_kit)
    # Outside: south, east and west walls in dressed stone, with the door and two small windows in the south one.
    holes = [(-DOOR_HALF, DOOR_HALF, 0.0, DOOR_TOP)] + [(e - 0.3, e + 0.3, s, h) for e, s, h in WINDOWS]
    for start, end, hs in (((E0, N0), (E1, N0), holes), ((E0, N1), (E0, N0), []), ((E1, N0), (E1, N1), [])):
        fr, length = side_frame(start, end)
        mb.push(fr)
        # Walked with the outside on the right: the south face runs west to east, so east e sits at e - E0 along it.
        mapped = [(a - E0, b - E0, c, d) for a, b, c, d in hs]
        gable = start[1] != end[1]
        top = (lambda u, s=start, en=end: roof_z(s[1] + (en[1] - s[1]) * u / length) - 0.03) if gable else None
        ashlar(mb, rng, length, 0.0, (roof_z(RIDGE_N) if gable else WALL_TOP), mapped, top=top)
        if gable:
            # Raking stones under the verge, over the courses' cut ends; their joints meet at the ridge.
            k = 2 * max(1, round(length / 1.7))
            for i in range(k):
                x0, x1 = length * i / k, length * (i + 1) / k
                stone_face(mb, x0 + 0.004, x1 - 0.004, top(x0) - 0.26, top(x0) - 0.004, rng.choice(TONES), 0.05,
                           zt1=top(x1) - 0.004, zb1=top(x1) - 0.26)
        else:
            # A string course in the eaves' shade.
            box(mb, -0.05, length + 0.05, -0.08, 0.0, EAVE - 0.34, EAVE - 0.14, rng.choice(TONES), 0.02)
        for a, b, c, d in mapped:
            arched = d < DOOR_TOP + 0.01 and b - a > 1.0
            # The opening's sides through the wall, and its head: a stone lintel over the door, a round head over each window.
            for x, s in ((a, 1), (b, -1)):
                oquad(mb, [(x, 0.0, c), (x, WT, c), (x, WT, d), (x, 0.0, d)], rng.choice(TONES), (s, 0, 0))
            oquad(mb, [(a, 0.0, d), (b, 0.0, d), (b, WT, d), (a, WT, d)], rng.choice(TONES), (0, 0, -1))
            if c > 0.01:
                oquad(mb, [(a - 0.05, -0.08, c), (b + 0.05, -0.08, c), (b, WT, c), (a, WT, c)], rng.choice(TONES), (0, -0.2, 1))
            if arched:
                stone_face(mb, a - 0.25, b + 0.25, d, d + 0.45, rng.choice(TONES), 0.05)
            else:
                stone_face(mb, a - 0.12, b + 0.12, d, d + 0.3, rng.choice(TONES), 0.05)
                stone_face(mb, a - 0.12, b + 0.12, c - 0.14, c, rng.choice(TONES), 0.05)
                # Bars, and the frame of the little casement behind them.
                for k in range(1, 4):
                    x = a + (b - a) * k / 4
                    tube(mb, [(x, 0.12, c), (x, 0.12, d)], circle(0.012, 6), "C7_GateIron")
                box(mb, a, b, 0.24, 0.28, c, d, "C7_Board", 0.0)
                oquad(mb, [(a + 0.05, 0.239, c + 0.05), (b - 0.05, 0.239, c + 0.05), (b - 0.05, 0.239, d - 0.05), (a + 0.05, 0.239, d - 0.05)], "C7_Water", (0, -1, 0))
        mb.pop()
    # The roof: yellow sheets with standing seams, from eave to ridge on the south; the north slope runs into the castle wall.
    for sgn, n_eave in ((-1, N0 - 0.35), (1, N1)):
        z_eave = roof_z(n_eave if sgn < 0 else N1)
        a = Vector((E0 - 0.3, n_eave, roof_z(n_eave))) if sgn < 0 else Vector((E1 + 0.3, N1, roof_z(N1)))
        b = Vector((E1 + 0.3, n_eave, roof_z(n_eave))) if sgn < 0 else Vector((E0 - 0.3, N1, roof_z(N1)))
        r = Vector((0.0, RIDGE_N, roof_z(RIDGE_N)))
        up = Vector((0.0, r.y - a.y, r.z - a.z))
        nrm = Vector((b - a)).cross(up).normalized()
        if nrm.z < 0:
            nrm = -nrm
        oquad(mb, [a, b, b + up, a + up], "C7_Roof", nrm)
        oquad(mb, [a - nrm * 0.03, b - nrm * 0.03, b + up - nrm * 0.03, a + up - nrm * 0.03], "C7_Board", -nrm)
        along = (b - a).normalized()
        for k in range(int((b - a).length / 0.52) + 1):
            p = a + along * (0.1 + k * 0.52)
            tube(mb, [tuple(p + nrm * 0.02), tuple(p + up + nrm * 0.02)], [(-0.012, 0.0), (0.012, 0.0), (0.008, 0.035), (-0.008, 0.035)], "C7_Roof", hard=True, normals=tuple(nrm))
        # The eave's fold and the barge edges.
        tube(mb, [tuple(a + nrm * 0.01), tuple(b + nrm * 0.01)], circle(0.025, 6), "C7_Roof")
    tube(mb, [(E0 - 0.32, RIDGE_N, roof_z(RIDGE_N) + 0.03), (E1 + 0.32, RIDGE_N, roof_z(RIDGE_N) + 0.03)], circle(0.07, 8), "C7_Roof")
    for e in (E0 - 0.3, E1 + 0.3):
        for n0, n1 in ((N0 - 0.35, RIDGE_N), (N1, RIDGE_N)):
            tube(mb, [(e, n0, roof_z(n0) + 0.01), (e, n1, roof_z(n1) + 0.01)], [(-0.03, -0.12), (0.03, -0.12), (0.03, 0.04), (-0.03, 0.04)], "C7_Roof", hard=True)
    # Two chimneys, over the fireplace and the stove.
    for (ce, cn), w in (((HEARTH[0], 13.2), 0.9), ((STOVE[0], 13.2), 0.6)):
        z0, z1 = roof_z(cn) - 0.4, roof_z(RIDGE_N) + 1.1
        for start, end in around(w / 2, w / 2):
            fr, length = side_frame((ce + start[0], cn + start[1]), (ce + end[0], cn + end[1]))
            mb.push(fr)
            ashlar(mb, rng, length, z0, z1, course=(0.26, 0.32), block=(0.35, 0.6))
            mb.pop()
        box(mb, ce - w / 2 - 0.08, ce + w / 2 + 0.08, cn - w / 2 - 0.08, cn + w / 2 + 0.08, z1, z1 + 0.14, rng.choice(TONES), 0.02)
        oquad(mb, [(ce - w / 2 + 0.1, cn - w / 2 + 0.1, z1 + 0.141), (ce + w / 2 - 0.1, cn - w / 2 + 0.1, z1 + 0.141), (ce + w / 2 - 0.1, cn + w / 2 - 0.1, z1 + 0.141), (ce - w / 2 + 0.1, cn + w / 2 - 0.1, z1 + 0.141)], "C7_Soot", (0, 0, 1))

    # Inside: the walls' faces, walked with the room on the right so that they look in. The north side is the castle wall's own
    # face (ch7_castle.py), the fireplace against it.
    i0, i1, j0, j1 = E0 + WT, E1 - WT, N0 + WT, N1
    inner_holes = [(-DOOR_HALF, DOOR_HALF, 0.0, DOOR_TOP)] + [(e - 0.3, e + 0.3, s, h) for e, s, h in WINDOWS]
    for start, end, hs in (((i0, j0), (i0, j1), []), ((i1, j1), (i1, j0), []),
                           ((i1, j0), (i0, j0), [(i1 - b, i1 - a, c, d) for a, b, c, d in inner_holes])):
        fr, length = side_frame(start, end)
        mb.push(fr)
        ashlar(mb, rng, length, 0.0, CEIL, hs, course=(0.3, 0.4), block=(0.45, 1.0))
        mb.pop()
    # The floor: big flags, dark with use.
    oquad(mb, [(i0, j0, 0.0), (i1, j0, 0.0), (i1, j1, 0.0), (i0, j1, 0.0)], "C7_Soot", (0, 0, 1))
    n = j0
    while n < j1 - 0.05:
        d = min(j1 - n, rng.uniform(0.55, 0.9))
        if j1 - (n + d) < 0.3:
            d = j1 - n
        e = i0 - rng.uniform(0.0, 0.5)
        while e < i1 - 0.02:
            w = rng.uniform(0.6, 1.2)
            a, b = max(e, i0), min(e + w, i1)
            e += w
            if b - a > 0.1:
                g = rng.uniform(0.008, 0.014)
                flag(mb, a + g, b - g, n + g, n + d - g, 0.0, rng.uniform(0.02, 0.035), rng.choice(("C7_Floor_A", "C7_Floor_B")), ch=0.025,
                     tilt=tuple(rng.uniform(-0.006, 0.006) for _ in range(4)))
        n += d
    for a, b in ((-DOOR_HALF, DOOR_HALF),):
        flag(mb, a, b, N0, j0, 0.0, 0.04, "C7_Stone_C", ch=0.03)
    # The ceiling: beams across the room, north to south, boards over them; the dark of the roof space above.
    oquad(mb, [(i0, j0, CEIL + 0.04), (i1, j0, CEIL + 0.04), (i1, j1, CEIL + 0.04), (i0, j1, CEIL + 0.04)], "C7_Board", (0, 0, -1))
    k = 0
    e = i0 + 0.05
    while e < i1 - 0.05:
        w = min(i1 - e, rng.uniform(0.22, 0.32))
        box(mb, e + 0.004, e + w - 0.004, j0, j1, CEIL + 0.005, CEIL + 0.04, "C7_Board", 0.004)
        e += w
    for e in [i0 + 0.6 + 1.45 * k for k in range(9)]:
        if e > i1 - 0.4:
            break
        box(mb, e - 0.13, e + 0.13, j0 - 0.02, j1 + 0.06, CEIL - 0.28, CEIL, "C7_Beam", 0.025)
    box(mb, i0, i1, j0, j0 + 0.22, CEIL - 0.22, CEIL, "C7_Beam", 0.02)
    box(mb, i0, i1, j1 - 0.22, j1, CEIL - 0.22, CEIL, "C7_Beam", 0.02)
    fireplace(mb, rng)
    stove(mb, rng)
    mb.pop()
    return mb


def fireplace(mb, rng):
    """The great fireplace against the castle wall: stone cheeks and a lintel round its mouth, a hearthstone before it, a hood of
    stone sooted black going up into the ceiling, a crane with a hook (ART-287)."""
    ce, front, cn = HEARTH
    w, mouth_h = 2.2, 1.25
    # Cheeks and lintel, in big blocks, back to the castle wall.
    for x0, x1 in ((ce - w / 2, ce - 0.8), (ce + 0.8, ce + w / 2)):
        z = 0.0
        while z < mouth_h - 0.01:
            h = min(mouth_h - z, rng.uniform(0.32, 0.42))
            block(mb, rng, x0 + 0.005, x1 - 0.005, front, N1, z + 0.004, z + h - 0.004, bevel=0.025)
            z += h
    block(mb, rng, ce - w / 2, ce + w / 2, front - 0.04, N1, mouth_h, mouth_h + 0.35, bevel=0.03)
    # The firebox: its back and sides, black with soot; the hearthstone.
    oquad(mb, [(ce - 0.8, cn, 0.0), (ce + 0.8, cn, 0.0), (ce + 0.8, cn, mouth_h), (ce - 0.8, cn, mouth_h)], "C7_Soot", (0, -1, 0))
    for x, s in ((ce - 0.8, 1), (ce + 0.8, -1)):
        oquad(mb, [(x, front, 0.0), (x, cn, 0.0), (x, cn, mouth_h), (x, front, mouth_h)], "C7_Soot", (s, 0, 0))
    oquad(mb, [(ce - 0.8, front, mouth_h - 0.005), (ce + 0.8, front, mouth_h - 0.005), (ce + 0.8, cn, mouth_h - 0.005), (ce - 0.8, cn, mouth_h - 0.005)], "C7_Soot", (0, 0, -1))
    oquad(mb, [(ce - 0.8, front, 0.012), (ce + 0.8, front, 0.012), (ce + 0.8, cn, 0.012), (ce - 0.8, cn, 0.012)], "C7_Soot", (0, 0, 1))
    flag(mb, ce - w / 2 - 0.1, ce + w / 2 + 0.1, front - 0.55, front, 0.0, 0.06, "C7_Stone_C", ch=0.03)
    # The hood: from the lintel's top, leaning back to a narrower flue at the ceiling.
    z0, z1 = mouth_h + 0.35, CEIL
    b0 = [(ce - w / 2, front - 0.04), (ce + w / 2, front - 0.04)]
    b1 = [(ce - 0.55, cn - 0.45), (ce + 0.55, cn - 0.45)]
    oquad(mb, [(b0[0][0], b0[0][1], z0), (b0[1][0], b0[1][1], z0), (b1[1][0], b1[1][1], z1), (b1[0][0], b1[0][1], z1)], "C7_Soot", (0, -1, 0.6))
    for s, (p0, p1) in ((-1, (b0[0], b1[0])), (1, (b0[1], b1[1]))):
        oquad(mb, [(p0[0], p0[1], z0), (p0[0], N1, z0), (p1[0], N1, z1), (p1[0], p1[1], z1)], "C7_Soot", (s, -0.3, 0.3))
    # Courses drawn on the hood: thin ledges every few tenths.
    for k in range(1, 5):
        t = k / 5
        zz = z0 + (z1 - z0) * t
        xl = b0[0][0] + (b1[0][0] - b0[0][0]) * t
        xr = b0[1][0] + (b1[1][0] - b0[1][0]) * t
        yy = b0[0][1] + (b1[0][1] - b0[0][1]) * t
        box(mb, xl, xr, yy - 0.02, yy + 0.01, zz - 0.012, zz + 0.012, "C7_Soot", 0.004)
    # The crane: an iron arm on the cheek, a chain and a hook for the cauldron (the cauldron is SM_KitchenPot's big brother, here).
    tube(mb, [(ce - 0.78, cn - 0.15, 0.2), (ce - 0.78, cn - 0.15, 1.15)], circle(0.02, 6), "C7_GateIron")
    tube(mb, [(ce - 0.78, cn - 0.15, 1.05), (ce - 0.1, cn - 0.45, 1.05)], circle(0.016, 6), "C7_GateIron")
    tube(mb, [(ce - 0.1, cn - 0.45, 1.05), (ce - 0.1, cn - 0.45, 0.72)], circle(0.008, 5), "C7_GateIron")
    mb.push(frame((ce - 0.1, cn - 0.45, 0.28), (0.0, 0.0, 1.0)))
    ec_kit.lathe(mb, ec_kit.P("C7_StoveIron").to(0.0, 0.0).to(0.16, 0.02).to(0.23, 0.12).to(0.25, 0.26).to(0.22, 0.38).to(0.23, 0.41).to(0.205, 0.41).to(0.19, 0.39), 16)
    mb.pop()
    tube(mb, [(ce - 0.32, cn - 0.45, 0.68), (ce - 0.1, cn - 0.45, 0.82), (ce + 0.12, cn - 0.45, 0.68)], circle(0.007, 5), "C7_GateIron")


def stove(mb, rng):
    """The stove (the graybox's): a masonry range with an iron top and an oven door, its flue pipe going up through the ceiling."""
    ce, cn = STOVE
    w, d, h = 1.6, 1.0, 0.86
    x0, x1, y0, y1 = ce - w / 2, ce + w / 2, cn - d / 2, cn + d / 2
    for start, end in around(w / 2, d / 2):
        fr, length = side_frame((ce + start[0], cn + start[1]), (ce + end[0], cn + end[1]))
        front = start[1] < 0 and end[1] < 0
        holes = [(w / 2 - 0.32, w / 2 + 0.32, 0.18, 0.62), (w / 2 - 0.25, w / 2 + 0.25, 0.05, 0.15)] if front else []
        mb.push(fr)
        ashlar(mb, rng, length, 0.0, h, holes, course=(0.26, 0.32), block=(0.3, 0.55))
        mb.pop()
    box(mb, x0 - 0.04, x1 + 0.04, y0 - 0.04, y1 + 0.04, h, h + 0.04, "C7_StoveIron", 0.008)
    for cx in (ce - 0.4, ce + 0.35):
        tube(mb, [(cx, cn, h + 0.04), (cx, cn, h + 0.05)], circle(0.17, 16), "C7_StoveIron")
    box(mb, ce - 0.32, ce + 0.32, y0 - 0.05, y0 + 0.03, 0.18, 0.62, "C7_StoveIron", 0.01)
    tube(mb, [(ce - 0.22, y0 - 0.06, 0.52), (ce + 0.22, y0 - 0.06, 0.52)], circle(0.012, 6), "C7_GateIron")
    box(mb, ce - 0.25, ce + 0.25, y0 - 0.01, y0 + 0.1, 0.05, 0.15, "C7_Soot", 0.004)
    tube(mb, [(ce + 0.55, cn + 0.3, h + 0.04), (ce + 0.55, cn + 0.3, CEIL + 0.05)], circle(0.09, 12), "C7_StoveIron")
    tube(mb, [(ce + 0.55, cn + 0.3, 2.2), (ce + 0.55, cn + 0.3, 2.26)], circle(0.105, 12), "C7_StoveIron")


def door_leaf():
    """The kitchen's plank door, hung on the west jamb at the reveal's inner end: modelled shut, its origin on the hinge; turned about
    Unity y by a negative angle it swings into the room (-85 stands it open beside the wall). Straps and a ring outside, ledges inside."""
    mb = MB("KitchenDoor")
    hinge = (-DOOR_HALF + 0.03, N0 + WT - 0.04, 0.02)
    mb.push(to_kit)
    # Local x east along the leaf, y north into the room.
    mb.push(frame(hinge, (0.0, 0.0, 1.0), (1.0, 0.0, 0.0)))
    W, H, T = 2 * DOOR_HALF - 0.06, DOOR_TOP - 0.04, 0.07
    for i in range(7):
        box(mb, W * i / 7 + 0.004, W * (i + 1) / 7 - 0.004, -T, 0.0, 0.0, H, "C7_GateWood", 0.006)
    for z in (0.3, 1.2, 2.1):
        box(mb, 0.0, W - 0.1, -T - 0.012, -T, z, z + 0.09, "C7_GateIron", 0.003)
        box(mb, 0.12, W - 0.05, 0.0, 0.05, z - 0.06, z + 0.12, "C7_GateWood", 0.008)
    from ch7_shapes import torus
    torus(mb, (W - 0.22, -T - 0.013, 1.05), (0.0, 1.0, 0.0), 0.08, 0.08, 0.012, "C7_GateIron", seg=14, sides=6)
    mb.pop()
    mb.pop()
    return mb, (-hinge[0], -hinge[1], hinge[2])


def embers():
    mb = MB("Embers")
    mb.push(to_kit)
    ce, front, cn = HEARTH
    rng = random.Random(5)
    for k in range(40):
        x, y = ce + rng.uniform(-0.6, 0.6), rng.uniform(front + 0.15, cn - 0.1)
        r = rng.uniform(0.03, 0.07)
        mb.push(frame((x, y, 0.008), (0.0, 0.0, 1.0)))
        ec_kit.lathe(mb, ec_kit.P(rng.choice(("C7_Ember", "C7_Ashes", "C7_Soot"))).to(r, 0.0).to(r * 0.6, r * 0.5).to(0.0, r * 0.6), 6)
        mb.pop()
    mb.pop()
    return mb


def kitchen_parts():
    door, at = door_leaf()
    return [("Shell", shell_parts(), (0.0, 0.0, 0.0)), ("KitchenDoor", door, at), ("Embers", embers(), (0.0, 0.0, 0.0))]


# ---------------------------------------------------------------- furniture and the three jobs' things (each at its own origin)

def planks(mb, x0, x1, y0, y1, z0, z1, mat, along="x", w=0.16, rng=None):
    """Boards side by side over a rectangle, each its own box with a small gap."""
    rng = rng or random.Random(0)
    if along == "x":
        y = y0
        while y < y1 - 0.01:
            b = min(y1, y + w + rng.uniform(-0.02, 0.02))
            box(mb, x0, x1, y + 0.003, b - 0.003, z0, z1 + rng.uniform(-0.003, 0.003), mat, 0.006)
            y = b
    else:
        x = x0
        while x < x1 - 0.01:
            b = min(x1, x + w + rng.uniform(-0.02, 0.02))
            box(mb, x + 0.003, b - 0.003, y0, y1, z0, z1 + rng.uniform(-0.003, 0.003), mat, 0.006)
            x = b


def cupboard_parts():
    """A tall plank cupboard, two doors on strap hinges, shelves inside, jugs on top (ART-287); doors face +east (Unity +x)."""
    rng = random.Random(31)
    body = MB("Body")
    body.push(to_kit)
    D, W, H = 0.6, 1.5, 2.0       # east-west depth, north-south width, height
    x0, x1, y0, y1 = -D / 2, D / 2, -W / 2, W / 2
    box(body, x0, x1 - 0.04, y0, y0 + 0.04, 0.08, H, "C7_Board", 0.006)
    box(body, x0, x1 - 0.04, y1 - 0.04, y1, 0.08, H, "C7_Board", 0.006)
    box(body, x0, x0 + 0.03, y0 + 0.04, y1 - 0.04, 0.08, H, "C7_Board", 0.004)
    for z in (0.08, 0.7, 1.32, H - 0.04):
        box(body, x0 + 0.03, x1 - 0.04, y0 + 0.04, y1 - 0.04, z, z + 0.035, "C7_Board", 0.004)
    box(body, x0 - 0.04, x1 + 0.02, y0 - 0.04, y1 + 0.04, H, H + 0.06, "C7_Board", 0.01)
    box(body, x0 + 0.02, x1 - 0.06, y0 + 0.02, y1 - 0.02, 0.0, 0.08, "C7_Board", 0.006)
    # Two jugs and a pot on top.
    for (yy, r, hh, mat) in ((-0.45, 0.1, 0.26, "C7_Clay"), (-0.18, 0.07, 0.15, "C7_Clay"), (0.35, 0.12, 0.2, "C7_Copper")):
        body.push(frame((0.0, yy, H + 0.06), (0.0, 0.0, 1.0)))
        ec_kit.lathe(body, ec_kit.P(mat).to(0.0, 0.0).to(r * 0.7, 0.0).to(r, hh * 0.35).to(r * 0.95, hh * 0.7).to(r * 0.55, hh * 0.9).to(r * 0.62, hh).to(r * 0.5, hh).to(r * 0.45, hh * 0.85), 14)
        body.pop()
    body.pop()
    leaves = []
    for name, side in (("DoorL", -1), ("DoorR", 1)):
        mb = MB(name)
        hinge = (x1 - 0.02, side * (W / 2 - 0.04), 0.1)
        mb.push(to_kit)
        mb.push(frame(hinge, (0.0, 0.0, 1.0), (0.0, -side, 0.0)))
        dw = W / 2 - 0.05
        for i in range(4):
            box(mb, dw * i / 4 + 0.003, dw * (i + 1) / 4 - 0.003, -0.012 * side, 0.012 * side, 0.0, H - 0.14, "C7_Board", 0.005)
        for z in (0.22, H - 0.42):
            box(mb, -0.02, dw * 0.6, side * 0.012, side * 0.02, z, z + 0.05, "C7_GateIron", 0.003)
        mb.push(frame((dw - 0.08, side * 0.012, 1.0), (0.0, side, 0.0)))
        ec_kit.lathe(mb, ec_kit.P("C7_GateIron").to(0.0, 0.0).to(0.02, 0.0).to(0.022, 0.03).to(0.0, 0.045), 8)
        mb.pop()
        mb.pop()
        mb.pop()
        leaves.append((name, mb, (-hinge[0], -hinge[1], hinge[2])))
    return [("Body", body, (0.0, 0.0, 0.0))] + leaves


def table_parts():
    """The heavy table (ART-287): a thick plank top, square legs, stretchers, a bread board, a jug, a bowl, a cloth over its end."""
    rng = random.Random(41)
    mb = MB("Table")
    mb.push(to_kit)
    L, W, H = 2.2, 0.95, 0.8
    planks(mb, -L / 2, L / 2, -W / 2, W / 2, H - 0.07, H, "C7_Board", along="x", w=0.24, rng=rng)
    for sx in (-1, 1):
        for sy in (-1, 1):
            box(mb, sx * (L / 2 - 0.12) - 0.06, sx * (L / 2 - 0.12) + 0.06, sy * (W / 2 - 0.1) - 0.06, sy * (W / 2 - 0.1) + 0.06, 0.0, H - 0.07, "C7_Beam", 0.012)
        box(mb, sx * (L / 2 - 0.12) - 0.04, sx * (L / 2 - 0.12) + 0.04, -W / 2 + 0.1, W / 2 - 0.1, 0.16, 0.24, "C7_Beam", 0.01)
    box(mb, -L / 2 + 0.12, L / 2 - 0.12, -0.04, 0.04, 0.2, 0.28, "C7_Beam", 0.01)
    for sy in (-1, 1):
        box(mb, -L / 2 + 0.1, L / 2 - 0.1, sy * (W / 2 - 0.1) - 0.04, sy * (W / 2 - 0.1) + 0.04, H - 0.17, H - 0.075, "C7_Beam", 0.01)
    mb.pop()
    things = MB("Things")
    things.push(to_kit)
    box(things, -0.9, -0.45, -0.2, 0.15, H, H + 0.03, "C7_Board", 0.008)
    for (x, y, r, hh, mat) in ((0.45, 0.2, 0.08, 0.2, "C7_Clay"), (0.75, -0.1, 0.13, 0.07, "C7_Clay")):
        things.push(frame((x, y, H), (0.0, 0.0, 1.0)))
        if hh > 0.1:
            ec_kit.lathe(things, ec_kit.P(mat).to(0.0, 0.0).to(r * 0.75, 0.0).to(r, hh * 0.4).to(r * 0.8, hh * 0.8).to(r * 0.5, hh * 0.92).to(r * 0.58, hh).to(r * 0.46, hh).to(r * 0.4, hh * 0.9), 14)
        else:
            ec_kit.lathe(things, ec_kit.P(mat).to(0.0, 0.0).to(r * 0.5, 0.0).to(r, hh).to(r * 0.9, hh).to(r * 0.45, 0.012).to(0.0, 0.012), 16)
        things.pop()
    # The cloth over the table's end, hanging down its side.
    cols, rows = 6, 8
    pts = {}
    for j in range(rows + 1):
        for i in range(cols + 1):
            u, v = i / cols, j / rows
            y = -W / 2 + 0.05 + u * 0.4
            if v < 0.45:
                x, z = L / 2 - 0.35 + v / 0.45 * 0.35, H + 0.004
            else:
                x, z = L / 2 + 0.012, H - (v - 0.45) / 0.55 * 0.45
            pts[(i, j)] = (x, y + 0.01 * sin(v * 9 + u * 4), z)
    for j in range(rows):
        for i in range(cols):
            q = [pts[(i, j)], pts[(i + 1, j)], pts[(i + 1, j + 1)], pts[(i, j + 1)]]
            hint = (0, 0, 1) if j < rows * 0.45 - 0.5 else (1, 0, 0)
            oquad(things, q, "C7_Linen", hint)
            oquad(things, [(a - (0.003 if hint[0] else 0), b, c - (0.003 if hint[2] else 0)) for a, b, c in q], "C7_Linen", tuple(-h for h in hint))
    things.pop()
    return [("Table", mb, (0.0, 0.0, 0.0)), ("Things", things, (0.0, 0.0, 0.0))]


def vessel(name, profile, mat, grime_mat="C7_Grime", handle=None, spout=None, n=20):
    """A lathed copper vessel and its grime: the same profile a hair larger, so the dirty one hides the clean one (N-168)."""
    out = []
    for nm, m, grow in ((name, mat, 0.0), (name + "Grime", grime_mat, 0.004)):
        mb = MB(nm)
        mb.push(to_kit)
        p = ec_kit.P(m)
        for r, z in profile:
            p.to(r + (grow if r > 0 else 0.0), z + (grow if z > 0.01 else 0.0))
        ec_kit.lathe(mb, p, n)
        if handle:
            tube(mb, handle_path(handle, grow), circle(0.01 + grow, 6), m)
        if spout:
            tube(mb, spout, circle(0.016 + grow, 8), m)
        mb.pop()
        out.append((nm, mb, (0.0, 0.0, 0.0)))
    return out


def handle_path(h, grow):
    r, z0, z1 = h
    return [(-r - grow, 0.0, z0), (-r * 0.75 - grow, 0.0, z1), (0.0, 0.0, z1 + 0.06 + grow), (r * 0.75 + grow, 0.0, z1), (r + grow, 0.0, z0)]


def pot_parts():
    prof = [(0.0, 0.0), (0.16, 0.0), (0.22, 0.04), (0.24, 0.16), (0.23, 0.28), (0.25, 0.3), (0.235, 0.3), (0.215, 0.27), (0.21, 0.04), (0.0, 0.025)]
    return vessel("Pot", prof, "C7_Copper", handle=(0.24, 0.27, 0.38))


def kettle_parts():
    prof = [(0.0, 0.0), (0.11, 0.0), (0.14, 0.04), (0.15, 0.12), (0.12, 0.2), (0.06, 0.24), (0.065, 0.26), (0.0, 0.27)]
    return vessel("Kettle", prof, "C7_Copper", handle=(0.09, 0.22, 0.32), spout=[(0.13, 0.0, 0.07), (0.2, 0.0, 0.14), (0.25, 0.0, 0.22)])


def broom_parts():
    mb = MB("Broom")
    mb.push(to_kit)
    rng = random.Random(3)
    # Leaning: its foot on the floor, its stick to the wall, as it stood in the graybox.
    tip = Vector((0.0, 0.0, 0.0))
    top = Vector((0.0, 0.32, 1.48))
    axis = (top - tip).normalized()
    tube(mb, [tuple(tip + axis * 0.3), tuple(top)], circle(0.016, 8), "C7_Beam")
    for k in range(70):
        a = rng.uniform(0, tau)
        r = rng.uniform(0.0, 0.07)
        base = tip + axis * 0.3 + Vector((r * cos(a), r * sin(a) * 0.5, 0.0)) * 0.4
        foot = tip + Vector((r * 1.7 * cos(a), r * 1.2 * sin(a), 0.0))
        spin = rng.uniform(0, tau)
        tube(mb, [tuple(base), tuple(foot + Vector((0.0, 0.0, 0.01)))], [(0.004 * cos(spin + tau * q / 3), 0.004 * sin(spin + tau * q / 3)) for q in range(3)], "C7_Broom", caps=False)
    for z in (0.26, 0.3):
        mb.push(frame(tuple(tip + axis * z), tuple(axis)))
        ec_kit.lathe(mb, ec_kit.P("C7_OldStraw").to(0.0, -0.015).to(0.045, -0.015).to(0.045, 0.015).to(0.0, 0.015), 10)
        mb.pop()
    mb.pop()
    return [("Broom", mb, (0.0, 0.0, 0.0))]


def ash_parts():
    out = []
    for name, seed, r in (("AshA", 1, 0.45), ("AshB", 2, 0.32), ("AshC", 3, 0.55)):
        rng = random.Random(seed)
        mb = MB(name)
        mb.push(to_kit)
        rings, segs = 5, 18
        prev = None
        for j in range(rings + 1):
            t = j / rings
            pts = []
            for i in range(segs):
                a = tau * i / segs
                rr = r * (1.0 - t) * (1.0 + 0.25 * sin(a * 3 + seed) + rng.uniform(-0.06, 0.06)) * (0.7 if i % 2 else 1.0) ** 0.2
                pts.append((rr * cos(a), rr * sin(a) * 0.72, 0.004 + 0.03 * (1 - (1 - t) ** 2) * (r / 0.45)))
            if prev:
                for i in range(segs):
                    oquad(mb, [prev[i], prev[(i + 1) % segs], pts[(i + 1) % segs], pts[i]], "C7_Ashes", (0, 0, 1))
            prev = pts
        for k in range(8):
            x, y = rng.uniform(-r, r) * 0.7, rng.uniform(-r, r) * 0.5
            mb.push(frame((x, y, 0.008), (0.0, 0.0, 1.0)))
            ec_kit.lathe(mb, ec_kit.P("C7_Soot").to(0.02, 0.0).to(0.0, 0.015), 5)
            mb.pop()
        mb.pop()
        out.append((name, mb, (0.0, 0.0, 0.0)))
    return out


def log_ring(rng, r, sides=7):
    return [(r * cos(tau * k / sides) * rng.uniform(0.85, 1.12), r * sin(tau * k / sides) * rng.uniform(0.85, 1.12)) for k in range(sides)]


def hearth_logs_parts():
    """The wood on the fire: three logs crossed on the fire bed, charred."""
    rng = random.Random(7)
    mb = MB("HearthLogs")
    mb.push(to_kit)
    for (x0, y0, x1, y1, z) in ((-0.45, -0.12, 0.42, 0.1, 0.07), (-0.38, 0.14, 0.4, -0.12, 0.08), (-0.2, -0.05, 0.25, 0.05, 0.19)):
        r = rng.uniform(0.06, 0.08)
        ring = log_ring(rng, r)
        tube(mb, [(x0, y0, z), (x1, y1, z + rng.uniform(-0.02, 0.02))], ring, "C7_Soot")
    mb.pop()
    return [("HearthLogs", mb, (0.0, 0.0, 0.0))]


def firewood_basket_parts():
    """A basket of split wood by the fire, for the job of keeping it fed."""
    rng = random.Random(8)
    mb = MB("FirewoodBasket")
    mb.push(to_kit)
    ec_kit.lathe(mb, ec_kit.P("C7_OldStraw").to(0.0, 0.0).to(0.24, 0.0).to(0.3, 0.32).to(0.31, 0.34).to(0.29, 0.34).to(0.28, 0.32).to(0.22, 0.03).to(0.0, 0.03), 18)
    for k in range(9):
        a = rng.uniform(0, tau)
        r = rng.uniform(0.0, 0.16)
        x, y = r * cos(a), r * sin(a)
        tilt = Vector((rng.uniform(-0.25, 0.25), rng.uniform(-0.25, 0.25), 1.0)).normalized()
        p0 = Vector((x, y, 0.05))
        tube(mb, [tuple(p0), tuple(p0 + tilt * rng.uniform(0.45, 0.6))], log_ring(rng, rng.uniform(0.035, 0.05), 6), "C7_Bark")
    mb.pop()
    return [("FirewoodBasket", mb, (0.0, 0.0, 0.0))]


def pail_parts():
    """A wooden pail of water, iron hooped, a rope handle (the one that always stands by the kitchen door)."""
    mb = MB("Pail")
    mb.push(to_kit)
    staves = 14
    for i in range(staves):
        a0, a1 = tau * i / staves + 0.01, tau * (i + 1) / staves - 0.01
        for (r0, r1, z0, z1, mat) in ((0.15, 0.19, 0.0, 0.42, "C7_GateWood"),):
            for (ra, rb) in ((r0, r1),):
                p = lambda a, r, z: (r * cos(a), r * sin(a), z)
                oquad(mb, [p(a0, ra, z0), p(a1, ra, z0), p(a1, rb, z1), p(a0, rb, z1)], mat, (cos((a0 + a1) / 2), sin((a0 + a1) / 2), 0))
                oquad(mb, [p(a0, ra - 0.015, z0 + 0.02), p(a1, ra - 0.015, z0 + 0.02), p(a1, rb - 0.015, z1), p(a0, rb - 0.015, z1)], mat, (-cos((a0 + a1) / 2), -sin((a0 + a1) / 2), 0))
                oquad(mb, [p(a0, rb, z1), p(a1, rb, z1), p(a1, rb - 0.015, z1), p(a0, rb - 0.015, z1)], mat, (0, 0, 1))
    for z in (0.08, 0.34):
        r = 0.15 + 0.04 * z / 0.42 + 0.004
        tube(mb, [(r * cos(tau * k / 24), r * sin(tau * k / 24), z) for k in range(24)], [(-0.003, -0.015), (0.003, -0.015), (0.003, 0.015), (-0.003, 0.015)], "C7_GateIron", closed=True, hard=True, normals=(0.0, 0.0, 1.0))
    oquad(mb, [(0.148 * cos(tau * k / 14), 0.148 * sin(tau * k / 14), 0.02) for k in range(14)], "C7_GateWood", (0, 0, 1))
    oquad(mb, [(0.178 * cos(tau * k / 14), 0.178 * sin(tau * k / 14), 0.36) for k in range(14)], "C7_Water", (0, 0, 1))
    tube(mb, [(-0.19, 0.0, 0.38), (-0.15, 0.0, 0.55), (0.0, 0.0, 0.62), (0.15, 0.0, 0.55), (0.19, 0.0, 0.38)], circle(0.009, 5), "C7_OldStraw")
    mb.pop()
    return [("Pail", mb, (0.0, 0.0, 0.0))]


def water_butt_parts():
    """The water butt (水缸): a staved tub higher than her waist, iron hoops, a board lid half over it, a dipper on the lid."""
    rng = random.Random(12)
    mb = MB("WaterButt")
    mb.push(to_kit)
    prof = [(0.0, 0.0), (0.36, 0.0), (0.4, 0.15), (0.43, 0.42), (0.42, 0.7), (0.39, 0.86), (0.37, 0.86), (0.38, 0.7), (0.39, 0.42), (0.36, 0.17), (0.0, 0.17)]
    ec_kit.lathe(mb, ec_kit.P("C7_GateWood").to(*prof[0]).to(*prof[1]).to(*prof[2]).to(*prof[3]).to(*prof[4]).to(*prof[5]).to(*prof[6]).to(*prof[7]).to(*prof[8]).to(*prof[9]).to(*prof[10]), 28)
    for z, r in ((0.12, 0.395), (0.45, 0.432), (0.78, 0.405)):
        tube(mb, [(r * cos(tau * k / 32), r * sin(tau * k / 32), z) for k in range(32)], [(-0.003, -0.02), (0.003, -0.02), (0.003, 0.02), (-0.003, 0.02)], "C7_GateIron", closed=True, hard=True, normals=(0.0, 0.0, 1.0))
    for k in range(28):
        a = tau * k / 28
        tube(mb, [(0.405 * cos(a), 0.405 * sin(a), 0.16), (0.437 * cos(a), 0.437 * sin(a), 0.45), (0.395 * cos(a), 0.395 * sin(a), 0.85)], [(-0.002, -0.004), (0.002, -0.004), (0.002, 0.004), (-0.002, 0.004)], "C7_Soot", hard=True, normals=(cos(a), sin(a), 0.0))
    oquad(mb, [(0.37 * cos(tau * k / 28), 0.37 * sin(tau * k / 28), 0.76) for k in range(28)], "C7_Water", (0, 0, 1))
    for i in range(4):
        y = -0.36 + i * 0.18
        box(mb, -0.42, 0.06, y + 0.004, y + 0.176, 0.865, 0.89, "C7_Board", 0.005)
    box(mb, -0.3, 0.0, -0.36, 0.36, 0.84, 0.865, "C7_Board", 0.004)
    tube(mb, [(-0.25, -0.05, 0.9), (0.05, 0.1, 0.92)], circle(0.012, 6), "C7_Beam")
    mb.push(frame((0.11, 0.13, 0.89), (0.0, 0.0, 1.0)))
    ec_kit.lathe(mb, ec_kit.P("C7_GateWood").to(0.0, 0.0).to(0.05, 0.0).to(0.07, 0.05).to(0.064, 0.05).to(0.045, 0.008).to(0.0, 0.008), 12)
    mb.pop()
    mb.pop()
    return [("WaterButt", mb, (0.0, 0.0, 0.0))]


def straw_pallet_parts():
    """Where Dorothy sleeps: a ticking sack stuffed with straw, a grey blanket folded at its foot, straw poking out (book XII)."""
    rng = random.Random(15)
    mb = MB("StrawPallet")
    mb.push(to_kit)
    L, W = 1.6, 0.8
    cols, rows = 12, 6
    pts = {}
    for j in range(rows + 1):
        for i in range(cols + 1):
            u, v = i / cols, j / rows
            x, y = (u - 0.5) * L, (v - 0.5) * W
            puff = sin(u * pi) ** 0.4 * sin(v * pi) ** 0.5
            pts[(i, j)] = (x * (1 - 0.05 * (1 - puff)), y * (1 - 0.08 * (1 - puff)), 0.02 + 0.13 * puff + rng.uniform(-0.006, 0.006))
    for j in range(rows):
        for i in range(cols):
            oquad(mb, [pts[(i, j)], pts[(i + 1, j)], pts[(i + 1, j + 1)], pts[(i, j + 1)]], "C7_Linen", (0, 0, 1))
    oquad(mb, [(-L / 2, -W / 2, 0.003), (L / 2, -W / 2, 0.003), (L / 2, W / 2, 0.003), (-L / 2, W / 2, 0.003)], "C7_Linen", (0, 0, 1))
    box(mb, L / 2 - 0.42, L / 2 - 0.05, -W / 2 + 0.04, W / 2 - 0.04, 0.12, 0.2, "C7_Blanket", 0.03)
    for k in range(40):
        side = rng.choice((-1, 1))
        x, y = side * rng.uniform(0.5, 0.68), rng.uniform(-0.3, 0.3)
        a = rng.uniform(-0.7, 0.7) + (0.0 if side > 0 else pi)
        tube(mb, [(x, y, 0.05), (x + 0.24 * cos(a), y + 0.24 * sin(a), 0.004 + rng.uniform(0, 0.02))], circle(0.003, 3), "C7_OldStraw", caps=False)
    mb.pop()
    return [("StrawPallet", mb, (0.0, 0.0, 0.0))]


def loaf_parts():
    out = []
    for name, L, W, H in (("Loaf", 0.3, 0.17, 0.13),):
        mb = MB(name)
        mb.push(to_kit)
        cols, rows = 12, 8
        pts = {}
        for j in range(rows + 1):
            for i in range(cols):
                a = tau * i / cols
                v = j / rows
                el = -pi / 2 + pi * v
                r = cos(el)
                z = (sin(el) + 1) / 2 * H if el > 0 else 0.008 * (1 + sin(el))
                pts[(i, j)] = (L / 2 * r * cos(a), W / 2 * r * sin(a), z if el > 0 else 0.008 * (v * 2))
        for j in range(rows):
            for i in range(cols):
                q = [pts[(i, j)], pts[((i + 1) % cols, j)], pts[((i + 1) % cols, j + 1)], pts[(i, j + 1)]]
                c = Vector((sum(p[0] for p in q) / 4, sum(p[1] for p in q) / 4, sum(p[2] for p in q) / 4 - H * 0.3))
                oquad(mb, q, "C7_Bread", c)
        for k in range(3):
            x = -L / 4 + k * L / 4
            box(mb, x - 0.008, x + 0.008, -W * 0.3, W * 0.3, H - 0.012, H + 0.002, "C7_Linen", 0.003)
        mb.pop()
        out.append((name, mb, (0.0, 0.0, 0.0)))
    return out


PARTS = {"SM_CastleKitchen": (kitchen_parts, 1.5), "SM_KitchenCupboard": (cupboard_parts, 0.5), "SM_KitchenTable": (table_parts, 0.5),
         "SM_KitchenPot": (pot_parts, 0.15), "SM_KitchenKettle": (kettle_parts, 0.15), "SM_Broom": (broom_parts, 0.2), "SM_AshPiles": (ash_parts, 0.1),
         "SM_HearthLogs": (hearth_logs_parts, 0.15), "SM_FirewoodBasket": (firewood_basket_parts, 0.2), "SM_Pail": (pail_parts, 0.15),
         "SM_WaterButt": (water_butt_parts, 0.3), "SM_StrawPallet": (straw_pallet_parts, 0.2), "SM_Loaf": (loaf_parts, 0.05)}

# Where the graybox has them (Unity, the castle's frame + (-205, 0, 0)); for the review shots and for 第七章.
PLACES = {"SM_KitchenCupboard": (-6.5, 7.0), "SM_KitchenTable": (0.0, 10.6), "SM_KitchenPot": (4.7, 12.6, 0.91), "SM_KitchenKettle": (5.4, 12.6, 0.91),
          "SM_Broom": (6.0, 5.6), "SM_HearthLogs": (-5.6, 12.45), "SM_FirewoodBasket": (-3.9, 12.6), "SM_Pail": (1.8, 4.3), "SM_WaterButt": (-4.6, 5.9),
          "SM_StrawPallet": (4.6, 8.8), "SM_Loaf": (-0.5, 10.6, 0.8)}


def build(part):
    B.clean_scene()
    mats = C.materials()
    obs = []
    for name, mb, at in PARTS[part][0]():
        ob = B.to_object(mb, mats)
        ob.name = ob.data.name = name
        if tuple(at) != (0.0, 0.0, 0.0):
            for v in ob.data.vertices:
                v.co -= Vector(at)
            ob.location = at
        obs.append(ob)
        print(f"{part}/{name}: {mb.tris} tris")
    bpy.context.view_layer.update()
    return obs


def look(folder):
    """The kitchen with everything in its place, and the castle round it, as the review sees it."""
    os.makedirs(folder, exist_ok=True)
    B.clean_scene()
    mats = C.materials()
    for part in PARTS:
        for name, mb, at in PARTS[part][0]():
            ob = B.to_object(mb, mats)
            ob.name = name
            if part in PLACES:
                pe, pn = PLACES[part][:2]
                pz = PLACES[part][2] if len(PLACES[part]) > 2 else 0.0
                ob.location = to_kit(pe, pn, pz)
            elif tuple(at) != (0.0, 0.0, 0.0):
                for v in ob.data.vertices:
                    v.co -= Vector(at)
                ob.location = at
            if name == "KitchenDoor":
                ob.rotation_euler = (0.0, 0.0, radians(85.0))   # Unity y -85: open
    for name, mb, at in C.yard_parts() + C.castle_parts():
        B.to_object(mb, mats)
    B.sky_world(top=(0.25, 0.45, 0.9), horizon=(0.75, 0.82, 0.9), strength=1.0)
    B.sun(azimuth_deg=300, elevation_deg=38, energy=3.6)
    lamp = bpy.data.lights.new("Fire", "POINT")
    lamp.energy, lamp.color = 900.0, (1.0, 0.55, 0.25)
    lo = bpy.data.objects.new("Fire", lamp)
    lo.location = to_kit(-5.6, 12.0, 0.7)
    bpy.context.scene.collection.objects.link(lo)
    lamp2 = bpy.data.lights.new("Room", "POINT")
    lamp2.energy, lamp2.color = 500.0, (1.0, 0.85, 0.6)
    lo2 = bpy.data.objects.new("Room", lamp2)
    lo2.location = to_kit(0.5, 8.0, 2.6)
    bpy.context.scene.collection.objects.link(lo2)
    K = to_kit
    for tag, eye, target in (("inside", K(5.8, 5.6, 1.6), K(-4.0, 12.5, 1.0)), ("hearth", K(-3.2, 9.2, 1.5), K(-5.6, 13.0, 0.9)), ("stove", K(2.6, 9.0, 1.5), K(5.0, 12.6, 0.8)),
                             ("door_in", K(0.0, 12.5, 1.6), K(0.0, 4.8, 1.3)), ("outside", K(3.0, -6.0, 1.7), K(0.0, 8.0, 2.4)), ("roof", K(10.0, -4.0, 9.0), K(0.0, 9.0, 3.5)),
                             ("eave", K(9.0, 1.5, 2.0), K(6.4, 5.2, 3.6)), ("gable_w", K(-11.0, 1.0, 6.0), K(-7.2, 8.5, 4.4)), ("door_out", K(-1.8, 1.6, 1.6), K(0.2, 6.5, 1.1))):
        B.camera(eye, target, 35.0 if tag != "inside" else 50.0)
        B.render(f"{folder}/{tag}.png", 960, 600, 32)


def export(obs, out, part):
    os.makedirs(out, exist_ok=True)
    B.sky_world(strength=1.0)
    for ob in obs:
        bake_ao(ob, samples=24, distance=PARTS[part][1])
    bpy.ops.object.select_all(action="DESELECT")
    for ob in obs:
        ob.select_set(True)
    path = os.path.join(out, part + ".fbx")
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"MESH"}, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                             mesh_smooth_type="FACE", bake_anim=False, path_mode="STRIP", colors_type="SRGB", prioritize_active_color=True)
    print(part, round(os.path.getsize(path) / 1048576, 2), "MB")


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    only = args[args.index("--only") + 1].split(",") if "--only" in args else None
    if "--sheet" in args:
        look(args[args.index("--sheet") + 1])
    if "--out" in args:
        for part in PARTS:
            if only and part not in only:
                continue
            export(build(part), args[args.index("--out") + 1], part)
