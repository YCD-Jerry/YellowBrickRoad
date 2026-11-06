"""Chapter 8's humbug (book XV; concept ART-296 v2): the things Oz shows them in the corner behind the screen. "I used to be a
ventriloquist ... This [the Head] I hung from the ceiling by a wire; I stood behind the screen and pulled a thread, to make the eyes
move and the mouth open. ... I wore a mask when I was a lovely Lady; and when I was a Terrible Beast I sewed many skins together, with
slats to keep their sides out. As for the Ball of Fire ... It was really a ball of cotton, but when oil was poured upon it the ball
burned fiercely."

One FBX each, origin on the floor at the middle (the fire's at the ball's middle), front to kit -y (Unity +z):
  SM_TrickFire   Cotton, Lamp, Cord, Flame (glowing; a little oil lamp on the ball, its cord up to the ceiling)
  SM_TrickLady   Lady: a dress on a wooden stand, the mask on a stick with curls and flowers
  SM_TrickHead   Cart: the trolley the paper Head rides on, spools, cranks, pulleys and the strings to the eyes; the Head is Chapter 6's
  SM_TrickBeast  Beast: slats woven into a body, skins and fleece sewn over them, a rhinoceros's head with five eyes, five arms, five legs
Run: blender -b --factory-startup --python ch8_tricks.py -- [--out <folder>] [--sheet <folder>] [--only A,B]
"""
import math
import os
import random
import sys
from math import acos, atan2, copysign, cos, pi, radians, sin, sqrt, tau

import bmesh
import bpy
from mathutils import Matrix, Vector, noise
from mathutils.bvhtree import BVHTree

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
sys.path.insert(0, os.path.join(HERE, "..", "ec_city"))
sys.path.insert(0, os.path.join(HERE, "..", "ch7"))
import ec_blend as B
import ec_kit
from ec_city import bake_ao
from ec_kit import P, lathe
from ch7_shapes import MB, frame, tube, circle, ball, torus
from ch8_kansas import box, oquad

SLOTS = ["T8_Cotton", "T8_Brass", "T8_Cord", "T8_Flame", "T8_Wood", "T8_WoodDark", "T8_Iron", "T8_DressGreen", "T8_DressDark", "T8_Cream",
         "T8_Gold", "T8_Ribbon", "T8_Mask", "T8_Cheek", "T8_Lips", "T8_Ink", "T8_Hair", "T8_Petal", "T8_PetalPink", "T8_FlowerHeart",
         "T8_Leaf", "T8_Hide", "T8_HideDark", "T8_Fleece", "T8_Horn", "T8_Eye", "T8_Thread", "T8_Paper", "T8_White", "T8_WoodMid", "T8_HideRed"]
for _slot in SLOTS:
    if _slot not in ec_kit.M:
        ec_kit.M[_slot] = len(ec_kit.MATERIALS)
        ec_kit.MATERIALS.append(_slot)
LOOK = {"T8_Cotton": (0.82, 0.8, 0.74), "T8_Brass": (0.72, 0.5, 0.2), "T8_Cord": (0.5, 0.38, 0.22), "T8_Flame": (1.0, 0.6, 0.2),
        "T8_Wood": (0.36, 0.19, 0.07), "T8_WoodDark": (0.17, 0.085, 0.03), "T8_Iron": (0.06, 0.06, 0.06), "T8_DressGreen": (0.17, 0.42, 0.14),
        "T8_DressDark": (0.05, 0.2, 0.06), "T8_Cream": (0.78, 0.72, 0.52), "T8_Gold": (0.85, 0.6, 0.2), "T8_Ribbon": (0.75, 0.32, 0.3),
        "T8_Mask": (0.88, 0.82, 0.72), "T8_Cheek": (0.85, 0.42, 0.4), "T8_Lips": (0.62, 0.06, 0.06), "T8_Ink": (0.03, 0.025, 0.02),
        "T8_Hair": (0.78, 0.48, 0.12), "T8_Petal": (0.92, 0.85, 0.72), "T8_PetalPink": (0.85, 0.45, 0.45), "T8_FlowerHeart": (0.9, 0.62, 0.12),
        "T8_Leaf": (0.12, 0.3, 0.08), "T8_Hide": (0.42, 0.26, 0.13), "T8_HideDark": (0.25, 0.13, 0.06), "T8_Fleece": (0.75, 0.68, 0.52),
        "T8_Horn": (0.62, 0.55, 0.42), "T8_Eye": (0.75, 0.45, 0.08), "T8_Thread": (0.55, 0.45, 0.3), "T8_Paper": (0.8, 0.73, 0.58), "T8_White": (0.9, 0.9, 0.86),
        "T8_WoodMid": (0.3, 0.155, 0.055), "T8_HideRed": (0.3, 0.12, 0.055)}


def grid_surface(mb, f, nu, nv, mat, closed_u=True, smooth=True, flip=False):
    """A surface from f(u, v) -> point over a grid, u round (closed) and v along; faces wind so that (du x dv) is out, or in when flip."""
    rows = [[mb.v(*f(i / nu, j / nv)) for i in range(nu + (0 if closed_u else 1))] for j in range(nv + 1)]
    m = nu if closed_u else nu
    for j in range(nv):
        for i in range(m):
            i1 = (i + 1) % nu if closed_u else i + 1
            q = [rows[j][i], rows[j][i1], rows[j + 1][i1], rows[j + 1][i]]
            mb.face(q[::-1] if flip else q, mat, smooth=smooth)
    return rows


def blob_radius(d, radius, bumps, fluff=0.0):
    r = radius
    for bd, h, w in bumps:
        a = d.angle(bd)
        r += h * math.exp(-(a / w) ** 2)
    if fluff:
        r += fluff * noise.noise(d * 9.0)
    return r


def blob(mb, center, radius, mat, bumps=(), nu=32, nv=18, squash=(1.0, 1.0, 1.0), fluff=0.0):
    """A lumpy ball: a sphere whose radius swells where it faces each bump (dir, height, width), a little noise over it (fluff)."""
    cx, cy, cz = center

    def at(u, v):
        th, ph = u * tau, v * pi
        d = Vector((sin(ph) * cos(th), sin(ph) * sin(th), -cos(ph)))
        r = blob_radius(d, radius, bumps, fluff)
        return (cx + d.x * r * squash[0], cy + d.y * r * squash[1], cz + d.z * r * squash[2])
    # u round, v from the bottom pole up: (du x dv) points out for a sphere walked this way.
    rows = []
    for j in range(nv + 1):
        if j == 0 or j == nv:
            rows.append([mb.v(*at(0.0, j / nv))] * nu)
        else:
            rows.append([mb.v(*at(i / nu, j / nv)) for i in range(nu)])
    for j in range(nv):
        for i in range(nu):
            i1 = (i + 1) % nu
            mb.face([rows[j][i], rows[j][i1], rows[j + 1][i1], rows[j + 1][i]], mat, smooth=True)


def rand_dir(rng):
    z = rng.uniform(-1, 1)
    a = rng.uniform(0, tau)
    r = sqrt(1 - z * z)
    return Vector((r * cos(a), r * sin(a), z))


# ---------------------------------------------------------------- the ball of fire

def fire_parts():
    rng = random.Random(15)
    cotton, lamp, cord, flame = MB("Cotton"), MB("Lamp"), MB("Cord"), MB("Flame")
    puffs = [(Vector((0.0, 0.0, 0.0)), 0.19)]
    for _ in range(40):
        d = rand_dir(rng)
        puffs.append((d * rng.uniform(0.16, 0.18), rng.uniform(0.075, 0.095)))
    for _ in range(90):
        d = rand_dir(rng)
        puffs.append((d * rng.uniform(0.215, 0.23), rng.uniform(0.035, 0.05)))

    def puff_r(d):
        # Where a ray from the middle leaves each puff; a soft maximum of those, so the puffs meet in shallow creases.
        acc = 0.0
        for c, r in puffs:
            b = d.dot(c)
            disc = b * b - c.length_squared + r * r
            if disc > 0:
                acc += (b + sqrt(disc)) ** 36
        return acc ** (1 / 36) + 0.0025 * noise.noise(d * 30.0)

    def at(u, v):
        th, ph = u * tau, v * pi
        d = Vector((sin(ph) * cos(th), sin(ph) * sin(th), -cos(ph)))
        r = puff_r(d)
        return (d.x * r, d.y * r, d.z * r * 0.92)
    nu, nv = 168, 96
    rows = [[cotton.v(*at(0.0, 0.0))] * nu] + [[cotton.v(*at(i / nu, j / nv)) for i in range(nu)] for j in range(1, nv)] + [[cotton.v(*at(0.0, 1.0))] * nu]
    for j in range(nv):
        for i in range(nu):
            i1 = (i + 1) % nu
            cotton.face([rows[j][i], rows[j][i1], rows[j + 1][i1], rows[j + 1][i]], "T8_Cotton", smooth=True)
    # The lamp sits on the ball's top, a little in the cotton: a brass bowl, a neck, the burner, the wick; a bail for the cord.
    top = puff_r(Vector((0.0, 0.0, 1.0))) * 0.92 - 0.015
    p = P("T8_Brass").to(0.0, top - 0.03).to(0.05, top - 0.028).ovolo(0.02, 0.03, 3).to(0.068, top + 0.02).to(0.06, top + 0.035).brk()
    p.to(0.025, top + 0.05).up(0.02).brk().to(0.035, top + 0.075).up(0.012).brk().to(0.012, top + 0.09).up(0.012).brk().to(0.0, top + 0.102)
    lathe(lamp, p, 20)
    # The bail stands well over the flame, so the cord it hangs from is out of the fire.
    bail = [(0.068 * cos(a), 0.0, top + 0.03 + 0.23 * sin(a)) for a in [pi * i / 16 for i in range(17)]]
    tube(lamp, bail, circle(0.0045, 8), "T8_Brass", up=(0.0, 1.0, 0.0))
    for sd in (-1, 1):
        ball(lamp, (sd * 0.068, 0.0, top + 0.03), 0.008, "T8_Brass", n=8, rings=5)
    # The flame on the wick.
    f = P("T8_Flame").to(0.0, top + 0.1)
    for i in range(1, 8):
        t = i / 8
        f.to(0.02 * sin(pi / 2 * min(1.0, t * 2.4)) ** 0.7 * (1 - t) ** 0.6 + 0.002 * (1 - t), top + 0.1 + 0.075 * t)
    f.to(0.0, top + 0.18)
    lathe(flame, f, 10)
    # The cord from the loop up to the ceiling, a knot near the top.
    z0 = top + 0.26
    tube(cord, [(0.0, 0.0, z0 - 0.004), (0.002, 0.001, z0 + 0.5), (0.0, 0.0, z0 + 1.4)], circle(0.006, 8), "T8_Cord", up=(1.0, 0.0, 0.0))
    knot = [(0.018 * cos(a), 0.018 * sin(a), z0 + 1.2 + 0.004 * sin(3 * a)) for a in [tau * i / 14 for i in range(14)]]
    tube(cord, knot, circle(0.007, 6), "T8_Cord", closed=True)
    return [("Cotton", cotton, (0.0, 0.0, 0.0)), ("Lamp", lamp, (0.0, 0.0, 0.0)), ("Cord", cord, (0.0, 0.0, 0.0)), ("Flame", flame, (0.0, 0.0, top + 0.1))]


# ---------------------------------------------------------------- the lovely lady

WAIST = 1.0
SHOULDER = 1.31


def lady_parts():
    rng = random.Random(8)
    mb = MB("Lady")
    # The stand: a cross of planks with braces, a square post through the dress up to the mask.
    for a in (0.0, pi / 2):
        mb.push(lambda x, y, z, a=a: (x * cos(a) - y * sin(a), x * sin(a) + y * cos(a), z))
        box(mb, -0.31, 0.31, -0.035, 0.035, 0.025 + 0.002 * (a > 0), 0.085, "T8_Wood", 0.008)
        for s in (-1, 1):
            box(mb, s * 0.31 - 0.04, s * 0.31 + 0.04, -0.04, 0.04, 0.0, 0.031, "T8_WoodDark", 0.006)
            tube(mb, [(s * 0.2, 0.0, 0.085), (s * 0.03, 0.0, 0.225)], [(-0.016, -0.012), (0.016, -0.012), (0.016, 0.012), (-0.016, 0.012)], "T8_Wood", hard=True, up=(0.0, 1.0, 0.0))
        mb.pop()
    box(mb, -0.026, 0.026, -0.026, 0.026, 0.05, SHOULDER - 0.01, "T8_Wood", 0.005)
    lathe(mb, P("T8_Wood").to(0.016, SHOULDER - 0.03).up(0.3).brk().to(0.0, SHOULDER + 0.28), 10)
    skirt(mb, rng)
    bodice(mb, rng)
    for s in (-1, 1):
        sleeve(mb, rng, s)
    sash(mb, rng)
    mask(mb, rng)
    return [("Lady", mb, (0.0, 0.0, 0.0))]


def skirt(mb, rng):
    """Gathered from the waist, falling in folds; a green overskirt with a ragged hem over a ragged cream petticoat, a cream drape across
    the front."""
    phase = rng.uniform(0, tau)

    def radius(t, th, flare):
        r = 0.145 + flare * (t ** 0.75)
        folds = 1.0 + (0.025 + 0.07 * t) * sin(11 * th + phase + 0.6 * sin(3 * th)) + 0.02 * t * sin(5 * th + 1.3)
        return r * folds

    def skirt_at(u, v, z0, z1, flare, rag, out=0.0, depth=0.85):
        th = u * tau
        t = v
        r = radius(t, th, flare) + out
        z = WAIST - 0.02 - (WAIST - 0.02 - z1) * t
        if v >= 1.0 - 1e-6:
            z += rag * (0.5 + 0.5 * sin(23 * th + phase) * cos(7 * th)) + 0.015 * noise.noise(Vector((cos(th) * 3, sin(th) * 3, 1.5)))
        return (r * cos(th), r * sin(th) * depth, z)
    # Petticoat: from under the overskirt down to near the floor.
    grid_surface(mb, lambda u, v: skirt_at(u, v, WAIST, 0.24, 0.29, 0.05, out=-0.004), 64, 14, "T8_Cream")
    grid_surface(mb, lambda u, v: skirt_at(u, v, WAIST, 0.24, 0.29, 0.05, out=-0.012), 64, 14, "T8_Cream", flip=True)
    # Overskirt: shorter, wider, its hem in tatters.
    grid_surface(mb, lambda u, v: skirt_at(u, v, WAIST, 0.38, 0.27, 0.07), 64, 14, "T8_DressGreen")
    grid_surface(mb, lambda u, v: skirt_at(u, v, WAIST, 0.38, 0.27, 0.07, out=-0.006), 64, 14, "T8_DressDark", flip=True)
    # The drape: two swags of cream on the overskirt, three folds each, gathered at the hips and the front under knots.
    fold = [(-0.004, -1.0), (0.005, -0.85), (0.009, -0.3), (0.01, 0.2), (0.008, 0.75), (0.002, 1.0)]
    for u0, u1, sag in ((0.56, 0.75, 0.4), (0.75, 0.94, 0.36)):
        for k in range(3):
            pts, outs = [], []
            for i in range(25):
                t = i / 24
                u = u0 + (u1 - u0) * t
                v = 0.08 + sag * (1.0 - 0.27 * k) * sin(pi * t) ** 1.3
                pts.append(skirt_at(u, v, WAIST, 0.38, 0.27, 0.07, out=0.012 + 0.006 * (2 - k) * sin(pi * t) ** 0.5))
                outs.append(Vector((cos(u * tau), sin(u * tau), 0.0)))
            tang = [Vector(pts[min(i + 1, 24)]) - Vector(pts[max(i - 1, 0)]) for i in range(25)]
            across = [tuple(outs[i].cross(tang[i]).normalized()) for i in range(25)]
            tube(mb, pts, [(a, b * 0.026) for a, b in fold], "T8_Cream", normals=across,
                 scale=lambda i, n: (1.0, 0.45 + 0.55 * sin(pi * i / (n - 1)) ** 0.6))
    for u in (0.56, 0.75, 0.94):
        x, y, z = skirt_at(u, 0.08, WAIST, 0.38, 0.27, 0.07, out=0.018)
        ball(mb, (x, y, z), 0.026, "T8_Cream", n=12, rings=7, squash=0.8)


def bodice(mb, rng):
    """The bodice on the stand's shoulders: a dress form's chest and waist, green, a darker front panel trimmed in gold, the neckline."""
    prof = [(WAIST - 0.03, 0.135, 0.1), (WAIST + 0.05, 0.13, 0.095), (WAIST + 0.13, 0.15, 0.115), (WAIST + 0.21, 0.165, 0.125),
            (WAIST + 0.27, 0.165, 0.115), (SHOULDER - 0.02, 0.15, 0.09), (SHOULDER, 0.1, 0.06), (SHOULDER + 0.01, 0.035, 0.03)]

    def at(u, v):
        th = u * tau
        k = v * (len(prof) - 1)
        i = min(int(k), len(prof) - 2)
        f = k - i
        z = prof[i][0] + (prof[i + 1][0] - prof[i][0]) * f
        rx = prof[i][1] + (prof[i + 1][1] - prof[i][1]) * f
        ry = prof[i][2] + (prof[i + 1][2] - prof[i][2]) * f
        return (rx * cos(th), ry * sin(th), z)
    grid_surface(mb, at, 40, 21, "T8_DressGreen")
    # The front panel: a V of darker green from the neckline to a point below the waist, gold down its edges and along the neckline.
    def on(u, v, out):
        x, y, z = at(u, v)
        n = Vector((x / max(abs(x), 1e-6) * 0 + x, y, 0.0)).normalized()
        return (x + n.x * out, y + n.y * out, z)
    front = 0.75                       # u of the front (th = 3/2 pi: -y)
    for side in (-1, 1):
        pts = [on(front + side * (0.06 - 0.045 * k / 10), k / 10 * 0.86, 0.004) for k in range(11)]
        tube(mb, pts, circle(0.006, 6), "T8_Gold")
    neck = [on(u / 32, 0.86, 0.004) for u in range(33)]
    tube(mb, neck, circle(0.007, 6), "T8_Gold", closed=False)
    panel = []
    for k in range(11):
        v = k / 10 * 0.86
        w = 0.06 - 0.045 * k / 10
        row = [on(front + w * (2 * i / 6 - 1), v, 0.002) for i in range(7)]
        panel.append([mb.v(*p) for p in row])
    for k in range(10):
        for i in range(6):
            mb.face([panel[k][i], panel[k][i + 1], panel[k + 1][i + 1], panel[k + 1][i]][::-1], "T8_DressDark", smooth=True)


def sleeve(mb, rng, s):
    """A puffed cream sleeve at the shoulder, empty, gathered at its foot by a green ribbon with a bow."""
    c = (s * 0.175, 0.0, SHOULDER - 0.07)
    bumps = [(Vector((s * 0.3, rng.uniform(-1, 1), rng.uniform(-1, 1))).normalized(), 0.012, 0.5) for _ in range(6)]
    blob(mb, c, 0.075, "T8_Cream", bumps, nu=20, nv=12, squash=(1.0, 0.9, 1.1))
    band = [(c[0] + 0.062 * cos(a) * 0.4 + s * 0.02, 0.07 * sin(a), c[2] - 0.06 + 0.02 * cos(a)) for a in [tau * i / 16 for i in range(16)]]
    tube(mb, band, circle(0.009, 6), "T8_DressGreen", closed=True)
    knot = (c[0] + s * 0.03, -0.07, c[2] - 0.065)
    for d in (-1, 1):
        loop = [knot, (knot[0] + d * 0.035, knot[1] - 0.01, knot[2] + 0.02), (knot[0] + d * 0.05, knot[1] - 0.012, knot[2]), (knot[0] + d * 0.03, knot[1] - 0.008, knot[2] - 0.015), knot]
        tube(mb, loop, [(-0.003, -0.01), (0.003, -0.01), (0.003, 0.01), (-0.003, 0.01)], "T8_DressGreen", up=(0.0, 1.0, 0.0))
        tube(mb, [knot, (knot[0] + d * 0.02, knot[1] - 0.005, knot[2] - 0.05), (knot[0] + d * 0.03, knot[1], knot[2] - 0.1)],
             [(-0.002, -0.008), (0.002, -0.008), (0.002, 0.008), (-0.002, 0.008)], "T8_DressGreen", up=(0.0, 1.0, 0.0))


def sash(mb, rng):
    """A cream sash at the waist, tied in front, its two ends hanging."""
    band = [((0.142 + 0.006) * cos(a), (0.102 + 0.006) * sin(a), WAIST + 0.0) for a in [tau * i / 40 for i in range(40)]]
    tube(mb, band, [(-0.004, -0.03), (0.004, -0.03), (0.004, 0.03), (-0.004, 0.03)], "T8_Cream", closed=True, up=(0.0, 0.0, 1.0))
    knot = (0.0, -0.112, WAIST)
    ball(mb, knot, 0.022, "T8_Cream", n=10, rings=7, squash=0.8)
    for d in (-1, 1):
        loop = [(knot[0] + d * 0.01, knot[1], knot[2]), (knot[0] + d * 0.06, knot[1] - 0.012, knot[2] + 0.035), (knot[0] + d * 0.085, knot[1] - 0.01, knot[2]),
                (knot[0] + d * 0.055, knot[1] - 0.012, knot[2] - 0.03), (knot[0] + d * 0.01, knot[1], knot[2] - 0.004)]
        tube(mb, loop, [(-0.004, -0.018), (0.004, -0.018), (0.004, 0.018), (-0.004, 0.018)], "T8_Cream", up=(0.0, 1.0, 0.0))
        tail = [(knot[0] + d * 0.012, knot[1] - 0.004, knot[2] - 0.015), (knot[0] + d * 0.03, knot[1] - 0.02, knot[2] - 0.15), (knot[0] + d * 0.05, knot[1] - 0.03, knot[2] - 0.3)]
        tube(mb, tail, [(-0.003, -0.022), (0.003, -0.022), (0.003, 0.022), (-0.003, 0.022)], "T8_Cream", up=(0.0, 1.0, 0.0))


def mask(mb, rng):
    """The mask on its stick: a smiling painted face (white, rosy cheeks, red lips, black eyes and brows), golden curls round it, a
    wreath of flowers, a pink ribbon falling to the shoulder."""
    mc = Vector((0.0, -0.01, 1.6))          # the face's middle
    W, H, D = 0.085, 0.115, 0.06

    def face(u, v):
        # u across (-1..1), v up (-1..1): an egg, fuller at the brow, its front bulged.
        x = u * W * (1.0 - 0.18 * max(0.0, -v) ** 2)
        z = v * H
        d = max(0.0, 1 - u * u - (v * 0.95) ** 2)
        y = -D * d ** 0.5 - 0.012 * math.exp(-((u / 0.18) ** 2 + ((v + 0.05) / 0.3) ** 2)) * (1 if abs(v) < 0.5 else 0)
        return Vector((mc.x + x, mc.y + y, mc.z + z))
    n = 24
    rows = []
    for j in range(n + 1):
        v = -1 + 2 * j / n
        row = []
        for i in range(n + 1):
            u = -1 + 2 * i / n
            k = sqrt(max(0.0, 1 - v * v * 0.92))
            row.append(mb.v(*face(u * k, v)))
        rows.append(row)
    for j in range(n):
        for i in range(n):
            mb.face([rows[j][i], rows[j][i + 1], rows[j + 1][i + 1], rows[j + 1][i]][::-1], "T8_Mask", smooth=True)

    def paint(u, v, out=0.0018):
        p = face(u, v)
        q = face(u + 0.01, v)
        r = face(u, v + 0.01)
        nrm = (q - p).cross(r - p).normalized()
        if nrm.y > 0:
            nrm = -nrm
        return tuple(p + nrm * out)

    def patch(cu, cv, ru, rv, mat, k=12, shape=None, out=0.0018):
        pts = []
        for i in range(k):
            a = tau * i / k
            du, dv = ru * cos(a), rv * sin(a)
            if shape:
                du, dv = shape(a, du, dv)
            pts.append(paint(cu + du, cv + dv, out))
        c = mb.v(*paint(cu, cv, out))
        idx = [mb.v(*p) for p in pts]
        for i in range(k):
            mb.face([c, idx[i], idx[(i + 1) % k]][::-1], mat, smooth=True)
    for s in (-1, 1):
        # Eyes: almond, black, a lash flick at the outer corner; brows: thin arcs.
        patch(s * 0.36, 0.2, 0.19, 0.075, "T8_White", 16, shape=lambda a, du, dv: (du, dv * (1.25 if dv > 0 else 0.8)), out=0.0014)
        patch(s * 0.34, 0.21, 0.07, 0.058, "T8_Ink", 14, out=0.0026)
        lid = [paint(s * (0.17 + 0.4 * t), 0.21 + 0.095 * sin(pi * t ** 0.85) + (0.03 * (t - 0.85) / 0.15 if t > 0.85 else 0.0), 0.003) for t in [i / 10 for i in range(11)]]
        tube(mb, lid, circle(0.0019, 5), "T8_Ink")
        brow = [paint(s * (0.18 + 0.4 * t), 0.43 + 0.08 * sin(pi * t), 0.0022) for t in [i / 8 for i in range(9)]]
        tube(mb, brow, circle(0.0016, 5), "T8_Ink")
        patch(s * 0.5, -0.22, 0.2, 0.13, "T8_Cheek", 14, out=0.0012)
    # Lips: a smile, red, the corners turned up.
    patch(0.0, -0.52, 0.3, 0.07, "T8_Lips", 18, shape=lambda a, du, dv: (du, dv + 0.12 * (du / 0.3) ** 2))
    # The hair: a mass behind and round the face down to the jaw, rolled into curls all round its edge.
    hair = [(Vector((s_ * 0.8, -0.2, -0.5)).normalized(), 0.03, 0.5) for s_ in (-1, 1)]
    blob(mb, (mc.x, mc.y + 0.03, mc.z + 0.005), 0.1, "T8_Hair", hair, nu=24, nv=16, squash=(1.12, 0.72, 1.18))
    ring = []
    for k in range(15):
        a = pi * (-0.32 + 1.64 * k / 14)
        ring.append((mc.x + 0.112 * cos(a), mc.z + 0.01 + 0.128 * sin(a), a))
    for cx, cz, a in ring:
        spiral(mb, (cx, mc.y + 0.008, cz), 0.03, (cos(a), -0.35, sin(a)), "T8_Hair")
    # The wreath: flowers over the left brow and crown, leaves between; a ribbon from it down to the shoulder.
    flowers = [(-0.08, 0.1, 0.04, "T8_Petal"), (-0.03, 0.135, 0.032, "T8_PetalPink"), (0.025, 0.14, 0.028, "T8_Petal"), (-0.105, 0.05, 0.03, "T8_PetalPink"),
               (0.065, 0.12, 0.024, "T8_PetalPink")]
    for dx, dz, r, mat in flowers:
        at = Vector((mc.x + dx, mc.y - 0.005, mc.z + dz))
        flower(mb, rng, at, Vector((dx * 2.0, -0.6, dz * 3.0)).normalized(), r, mat)
    for k in range(7):
        a = pi * (0.3 + 0.5 * k / 6)
        at = Vector((mc.x - 0.1 * cos(a) * 1.05, mc.y + 0.01, mc.z + 0.05 + 0.1 * sin(a)))
        leaf(mb, at, Vector((-cos(a), -0.4, sin(a))).normalized(), 0.035)
    for k, (dx, ln) in enumerate(((-0.0, 0.3), (0.025, 0.24))):
        rib = [(mc.x - 0.115 + dx * 0.3 + 0.012 * sin(t * 7 + k), mc.y - 0.015 - 0.01 * t, mc.z + 0.03 - ln * t) for t in [i / 10 for i in range(11)]]
        tube(mb, rib, [(-0.0015, -0.012), (0.0015, -0.012), (0.0015, 0.012), (-0.0015, 0.012)], "T8_Ribbon", up=(0.0, 1.0, 0.0),
             normals=[(cos(0.8 * t + k), sin(0.8 * t + k) * 0.3, 0.0) for t in [i / 10 for i in range(11)]])


def spiral(mb, center, r, out, mat):
    """A curl: a tube rolled into a spiral facing `out`."""
    o = Vector(out).normalized()
    a = Vector((0.0, 1.0, 0.0))
    if abs(o.dot(a)) > 0.9:
        a = Vector((1.0, 0.0, 0.0))
    u = o.cross(a).normalized()
    w = o.cross(u)
    pts = []
    for i in range(22):
        t = i / 21
        ang = t * tau * 1.6
        rr = r * (1.0 - 0.75 * t)
        p = Vector(center) + u * rr * cos(ang) + w * rr * sin(ang) + o * (0.012 * t)
        pts.append(tuple(p))
    tube(mb, pts, circle(r * 0.32, 7), mat, scale=lambda i, n: (1.0 - 0.55 * i / (n - 1),) * 2)


def flower(mb, rng, at, normal, r, mat):
    """Five rounded petals round a golden heart, facing `normal`."""
    mb.push(frame(tuple(at), tuple(normal), (1.0, 0.0, 0.0)))
    for k in range(5):
        a = tau * k / 5 + rng.uniform(-0.1, 0.1)
        c = (r * 0.55 * cos(a), r * 0.55 * sin(a), 0.002)
        mb.push(frame(c, (0.12 * cos(a), 0.12 * sin(a), 1.0), (cos(a), sin(a), 0.0)))
        blob(mb, (0.0, 0.0, 0.0), r * 0.5, mat, [], nu=10, nv=6, squash=(1.0, 0.75, 0.22))
        mb.pop()
    blob(mb, (0.0, 0.0, r * 0.12), r * 0.28, "T8_FlowerHeart", [], nu=10, nv=6, squash=(1.0, 1.0, 0.5))
    mb.pop()


def leaf(mb, at, direction, length):
    d = Vector(direction).normalized()
    side = d.cross(Vector((0.0, 1.0, 0.0)))
    if side.length < 1e-3:
        side = Vector((1.0, 0.0, 0.0))
    side.normalize()
    up = side.cross(d)
    # A closed blade: a thin diamond section (edge, midrib top, edge, midrib under) along a gentle arch, drawn to a point at each end.
    at = Vector(at)
    loc = {}

    def vert(q):
        i = mb.v(*q)
        loc[i] = Vector(q)
        return i
    centres, rings = [], []
    for i in range(1, 8):
        t = i / 8
        w = length * 0.32 * sin(pi * t)
        c = at + d * length * t + up * 0.006 * sin(pi * t)
        centres.append(c)
        rings.append([vert(c - side * w - up * 0.002 * sin(pi * t)), vert(c + up * 0.0012), vert(c + side * w - up * 0.002 * sin(pi * t)), vert(c - up * 0.0012)])
    ends = [vert(at), vert(at + d * length)]

    def face(idx, out):
        a, b, c = (loc[i] for i in idx[:3])
        mb.face(idx if (b - a).cross(c - a).dot(out) > 0 else idx[::-1], "T8_Leaf", smooth=True)
    for k in range(6):
        for j in range(4):
            j1 = (j + 1) % 4
            mid = ((loc[rings[k][j]]) + (loc[rings[k][j1]])) / 2 - centres[k]
            face([rings[k][j], rings[k][j1], rings[k + 1][j1], rings[k + 1][j]], mid)
    for tip, ring, c in ((ends[0], rings[0], centres[0]), (ends[1], rings[-1], centres[-1])):
        for j in range(4):
            j1 = (j + 1) % 4
            mid = ((loc[ring[j]]) + (loc[ring[j1]])) / 2 - c
            face([tip, ring[j], ring[j1]], mid)


# ---------------------------------------------------------------- the Head's cart

# The Head is Chapter 6's (SM_OZ_GreatHead2, 4 m, its foot at its origin, its face to kit -y), at a third of that on the cart; Ch8Builder places it.
HEAD_FBX = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../../../Assets/_Project/Art/Environment/Ch6/SM_OZ_GreatHead2.fbx"))
HEAD_SCALE = 0.32
DECK = 0.285                    # the deck's top
HEAD_Z = DECK + 0.05            # the Head's foot, on its block
FRAME_X = 0.475                 # the side frames' middle
PULLEY = (-0.24, 1.06, 0.034)   # y, z, the thread's radius round it
SPOOL_Z = 0.75
WOUND = 0.034


def load_head():
    """Chapter 6's Head where it stands on the cart, its look from its own pictures; for the rays and the sheets, never exported."""
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=HEAD_FBX)
    m = Matrix.Translation((0.0, 0.0, HEAD_Z)) @ Matrix.Scale(HEAD_SCALE, 4)
    pics = os.path.dirname(HEAD_FBX)
    verts, polys = [], []
    for o in [o for o in bpy.data.objects if o not in before]:
        if o.type != "MESH":
            bpy.data.objects.remove(o)
            continue
        o.matrix_world = m @ o.matrix_world
        mw = o.matrix_world
        base = len(verts)
        verts += [mw @ v.co for v in o.data.vertices]
        polys += [tuple(base + i for i in p.vertices) for p in o.data.polygons]
        look = bpy.data.materials.new("Look_" + o.name)
        look.use_nodes = True
        bsdf = next(n for n in look.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        pic = os.path.join(pics, "T_OzHead_Eye.png" if o.name.startswith("Eye") else "T_OzHead_BaseColor.jpg")
        if os.path.exists(pic):
            tex = look.node_tree.nodes.new("ShaderNodeTexImage")
            tex.image = bpy.data.images.load(pic)
            look.node_tree.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
        bsdf.inputs["Roughness"].default_value = 0.55
        o.data.materials.clear()
        o.data.materials.append(look)
    return BVHTree.FromPolygons(verts, polys)


def hit(tree, origin, direction):
    loc, nrm, _, dist = tree.ray_cast(Vector(origin), Vector(direction).normalized())
    assert loc is not None, ("missed the Head", origin, direction)
    return loc, nrm, dist


def screw_eye(mb, at, normal, pull):
    """A brass screw-eye in the paper: its shank in, its ring standing out along the thread's pull. Returns the ring's middle."""
    n = Vector(normal).normalized()
    tube(mb, [tuple(at - n * 0.012), tuple(at + n * 0.004)], circle(0.0016, 6), "T8_Brass")
    c = at + n * 0.0105
    axis = n.cross(Vector(pull)).normalized()
    torus(mb, tuple(c), tuple(axis), 0.0065, 0.0065, 0.0016, "T8_Brass", seg=12, sides=5, x_hint=tuple(n))
    return c


def spool(mb, centre, axis, half, core, flange, thread=True):
    """A thread spool: wooden core and cheeks, thread wound on in ridges."""
    mb.push(frame(centre, axis, (0.0, 0.0, 1.0) if abs(axis[2]) < 0.9 else (1.0, 0.0, 0.0)))
    t = 0.007
    lathe(mb, P("T8_WoodDark").to(0.0, -half - t).to(flange, -half - t).brk().to(flange + 0.002, -half - t * 0.5).to(flange, -half).brk().to(core, -half).brk()
          .to(core, half).brk().to(flange, half).to(flange + 0.002, half + t * 0.5).to(flange, half + t).brk().to(0.0, half + t), 20)
    if thread:
        p = P("T8_Thread").to(core - 0.003, -half + 0.001).to(WOUND, -half + 0.001)
        k = 18
        for i in range(1, k):
            p.to(WOUND - (0.0012 if i % 2 else 0.0), -half + 0.001 + (2 * half - 0.002) * i / k)
        p.to(WOUND, half - 0.001).to(core - 0.003, half - 0.001)
        lathe(mb, p, 20)
    mb.pop()


def crank(mb, end, axis, arm_dir, arm=0.07):
    """An iron crank arm off an axle's end, a turned wooden handle at its tip pointing on along the axle."""
    a, d = Vector(axis).normalized(), Vector(arm_dir).normalized()
    e = Vector(end)
    tube(mb, [tuple(e - d * 0.012), tuple(e + d * arm)], [(-0.011, -0.005), (0.011, -0.005), (0.011, 0.005), (-0.011, 0.005)], "T8_Iron", hard=True,
         normals=tuple(a))
    tip = e + d * arm
    mb.push(frame(tuple(tip), tuple(a), tuple(d)))
    lathe(mb, P("T8_Iron").to(0.0, -0.006).to(0.0045, -0.006).brk().to(0.0045, 0.008).brk().m("T8_WoodMid").to(0.009, 0.01).to(0.012, 0.035).to(0.011, 0.07)
          .to(0.008, 0.08).to(0.0, 0.083), 12)
    mb.pop()


def wheel(mb, centre, side):
    """A small cart wheel: a wooden disc with a dished face, an iron tyre, a brass boss and the axle's nut, facing out along x."""
    mb.push(frame(centre, (side, 0.0, 0.0), (0.0, 0.0, 1.0)))
    lathe(mb, P("T8_Brass").to(0.0, -0.022).to(0.022, -0.022).brk().to(0.024, -0.02).brk().m("T8_WoodMid").to(0.026, -0.016).to(0.05, -0.012).to(0.071, -0.016).brk()
          .to(0.071, 0.016).brk().to(0.05, 0.012).to(0.026, 0.016).brk().m("T8_Brass").to(0.024, 0.02).brk().to(0.022, 0.028).brk().to(0.012, 0.03)
          .m("T8_Iron").to(0.011, 0.042).brk().to(0.0, 0.042), 24)
    lathe(mb, P("T8_Iron").to(0.068, -0.019).to(0.083, -0.019).brk().to(0.085, -0.016).to(0.085, 0.016).to(0.083, 0.019).brk().to(0.068, 0.019), 32)
    for k in range(8):
        a = tau * k / 8
        lathe(mb, P("T8_Iron").to(0.0, 0.0).to(0.0035, 0.0).to(0.003, 0.0025).to(0.0, 0.003), 6, 0.077 * cos(a), 0.077 * sin(a), 0.0185)
    mb.pop()


def ratchet(mb, centre, axis, r, half, teeth, mat):
    """A ratchet wheel on an axle: saw teeth round a disc, drawn as fans from its middle so every cap stays convex from the centre."""
    mb.push(frame(centre, axis, (0.0, 0.0, 1.0)))
    ring = []
    for k in range(teeth):
        a0 = tau * k / teeth
        ring += [(r * cos(a0), r * sin(a0)), ((r - 0.006) * cos(a0 + 0.02), (r - 0.006) * sin(a0 + 0.02))]
    n = len(ring)
    for z, sign in ((-half, -1), (half, 1)):
        c = mb.v(0.0, 0.0, z)
        idx = [mb.v(x, y, z) for x, y in ring]
        for i in range(n):
            f = [c, idx[i], idx[(i + 1) % n]]
            mb.face(f if sign > 0 else f[::-1], mat)
    lo = [mb.v(x, y, -half) for x, y in ring]
    hi = [mb.v(x, y, half) for x, y in ring]
    for i in range(n):
        j = (i + 1) % n
        mb.face([lo[i], lo[j], hi[j], hi[i]], mat)
    mb.pop()


def head_parts():
    rng = random.Random(6)
    tree = load_head()
    mb, wire = MB("Cart"), MB("Wire")
    # The undercarriage: two side beams, three cross beams let into them, a deck of planks across with their nails.
    for sd in (-1, 1):
        box(mb, sd * 0.445, sd * 0.515, -0.52, 0.52, 0.17, 0.26, "T8_WoodDark", 0.006)
    for y in (-0.47, 0.0, 0.47):
        box(mb, -0.455, 0.455, y - 0.03, y + 0.03, 0.172, 0.258, "T8_WoodDark", 0.005)
    for sd in (-1, 1):
        for ey in (-1, 1):
            box(mb, sd * 0.5135, sd * 0.5175, ey * 0.4, ey * 0.522, 0.185, 0.245, "T8_Iron", 0.0)
            box(mb, sd * 0.4435, sd * 0.516, ey * 0.5185, ey * 0.5235, 0.185, 0.245, "T8_Iron", 0.0)
            for at, nrm in (((sd * 0.5165, ey * 0.43, 0.215), (sd, 0.0, 0.0)), ((sd * 0.5165, ey * 0.49, 0.215), (sd, 0.0, 0.0)),
                            ((sd * 0.475, ey * 0.5225, 0.215), (0.0, ey, 0.0))):
                mb.push(frame(at, nrm))
                lathe(mb, P("T8_Iron").to(0.0, 0.0).to(0.0075, 0.0).to(0.0065, 0.0035).to(0.0, 0.0048), 8)
                mb.pop()
    w, gap = 0.104, 0.0125
    for k in range(9):
        y0 = -0.52 + k * (w + gap)
        dz = rng.uniform(-0.0015, 0.0015)
        box(mb, -0.55 + rng.uniform(-0.006, 0.0), 0.55 + rng.uniform(0.0, 0.006), y0, y0 + w, 0.26, DECK + dz, ("T8_Wood", "T8_WoodMid")[k % 2], 0.004)
        for sd in (-1, 1):
            for dy in (0.026, w - 0.026):
                lathe(mb, P("T8_Iron").to(0.0, DECK + dz - 0.002).to(0.0055, DECK + dz - 0.002).to(0.005, DECK + dz + 0.0012).to(0.0, DECK + dz + 0.0018), 8,
                      sd * 0.48, y0 + dy)
    # The wheels hang under the side beams on blocks, their axles through them.
    for sd in (-1, 1):
        for y in (-0.38, 0.38):
            box(mb, sd * 0.445, sd * 0.515, y - 0.06, y + 0.06, 0.05, 0.172, "T8_WoodDark", 0.006)
            tube(mb, [(sd * 0.43, y, 0.085), (sd * 0.535, y, 0.085)], circle(0.009, 10), "T8_Iron")
            wheel(mb, (sd * 0.552, y, 0.085), sd)
    # The block the Head stands on, and four chocks hard against its foot.
    box(mb, -0.26, 0.26, -0.22, 0.27, DECK - 0.004, HEAD_Z, "T8_WoodDark", 0.008)
    mid = Vector((0.0, 0.025, HEAD_Z + 0.022))
    for d in ((1.0, 0.0, 0.0), (-1.0, 0.0, 0.0), (0.0, 1.0, 0.0), (0.0, -1.0, 0.0)):
        d = Vector(d)
        at, _, _ = hit(tree, mid + d * 0.5, -d)
        mb.push(frame((at.x, at.y, HEAD_Z), (0.0, 0.0, 1.0), tuple(d)))
        box(mb, 0.002, 0.05, -0.04, 0.04, -0.003, 0.04, "T8_Wood", 0.005)
        # An iron strap over each chock and down its outer face.
        box(mb, 0.006, 0.0545, -0.022, 0.022, 0.038, 0.043, "T8_Iron", 0.0)
        box(mb, 0.0505, 0.0535, -0.022, 0.022, 0.002, 0.041, "T8_Iron", 0.0)
        mb.pop()
    # The side frames: two posts, rails, knee braces; a spool between the posts with its crank behind, a pulley on top for the eye's thread.
    yf, yb = -0.3, 0.14
    for sd in (-1, 1):
        x = sd * FRAME_X
        for y in (yf, yb):
            box(mb, x - 0.0275, x + 0.0275, y - 0.0275, y + 0.0275, DECK - 0.004, 0.99, "T8_Wood", 0.005)
        box(mb, x - 0.0305, x + 0.0305, -0.36, 0.2, 0.952, 1.0, "T8_WoodMid", 0.006)
        box(mb, x - 0.0225, x + 0.0225, yf + 0.022, yb - 0.022, 0.55, 0.59, "T8_WoodMid", 0.004)
        for y0, y1 in ((yf - 0.01, -0.48), (yb + 0.01, 0.43)):
            tube(mb, [(x, y0, 0.5), (x, y1, DECK - 0.012)], [(-0.015, -0.02), (0.015, -0.02), (0.015, 0.02), (-0.015, 0.02)], "T8_Wood", hard=True,
                 normals=(1.0, 0.0, 0.0))
        # Bolt heads where the rails meet the posts, on the outer face.
        for y in (yf, yb):
            for z in (0.976, 0.57):
                ox = x + sd * (0.0305 if z > 0.9 else 0.0275)
                mb.push(frame((ox - sd * 0.002, y, z), (sd, 0.0, 0.0)))
                lathe(mb, P("T8_Iron").to(0.0, 0.0).to(0.009, 0.0).to(0.008, 0.004).to(0.0, 0.0055), 8)
                mb.pop()
        spool(mb, (x, (yf + yb) / 2 + 0.0, SPOOL_Z), (0.0, 1.0, 0.0), 0.17, 0.016, 0.05)
        tube(mb, [(x, yf - 0.05, SPOOL_Z), (x, yb + 0.06, SPOOL_Z)], circle(0.0055, 10), "T8_Iron")
        mb.push(frame((x, yf - 0.05, SPOOL_Z), (0.0, -1.0, 0.0)))
        lathe(mb, P("T8_Brass").to(0.0, -0.004).to(0.012, -0.004).brk().to(0.012, 0.008).brk().to(0.0, 0.009), 6, flat=True, apothem=True)
        mb.pop()
        crank(mb, (x, yb + 0.05, SPOOL_Z), (0.0, 1.0, 0.0), (sd * 0.5, 0.0, -1.0), 0.075)
        yr = yb - 0.0275 - 0.008
        ratchet(mb, (x, yr, SPOOL_Z), (0.0, 1.0, 0.0), 0.03, 0.0035, 14, "T8_Brass")
        zp = SPOOL_Z + 0.085
        tube(mb, [(x - sd * 0.012, yb - 0.02, zp), (x - sd * 0.012, yr - 0.006, zp)], circle(0.0035, 8), "T8_Iron")
        tube(mb, [(x - sd * 0.012, yr, zp + 0.008), (x - sd * 0.004, yr, SPOOL_Z + 0.029)], [(-0.0025, -0.006), (0.0025, -0.006), (0.0025, 0.006), (-0.0025, 0.006)],
             "T8_Iron", hard=True, normals=(1.0, 0.0, 0.0))
        # The pulley in its iron fork on the top rail.
        py, pz, pr = PULLEY
        mb.push(frame((x, py, pz), (0.0, 1.0, 0.0), (1.0, 0.0, 0.0)))
        lathe(mb, P("T8_Brass").to(0.0, -0.0085).to(0.043, -0.0085).brk().to(0.045, -0.006).to(pr - 0.0005, -0.0015).to(pr - 0.0005, 0.0015).to(0.045, 0.006).brk()
              .to(0.043, 0.0085).brk().to(0.0, 0.0085), 24)
        mb.pop()
        for dy in (-0.013, 0.013):
            tube(mb, [(x, py + dy, 0.995), (x, py + dy, pz + 0.012)], [(-0.012, -0.0018), (0.012, -0.0018), (0.012, 0.0018), (-0.012, 0.0018)], "T8_Iron",
                 hard=True, normals=(0.0, 1.0, 0.0))
        tube(mb, [(x, py - 0.02, pz), (x, py + 0.02, pz)], circle(0.004, 8), "T8_Iron")
        # The eye's thread: from a screw-eye at the eye's outer corner, out over the pulley's top and down onto the spool.
        at, nrm, _ = hit(tree, (sd * 0.262, -1.0, HEAD_Z + HEAD_SCALE * 2.25), (0.0, 1.0, 0.0))
        c = (x - at.x, pz - at.z)
        L = sqrt(c[0] ** 2 + c[1] ** 2)
        phi = atan2(at.z - pz, at.x - x)
        beta = acos(pr / L)
        th0 = max((phi + beta, phi - beta), key=lambda t: sin(t)) % tau
        th_end = 0.0 if sd > 0 else pi
        ring = screw_eye(mb, at, nrm, (sd, 0.0, 0.0))
        arc = [(x + pr * cos(t), py, pz + pr * sin(t)) for t in [th0 + (th_end - th0) * i / 10 for i in range(11)]]
        thread = [tuple(ring)] + arc + [(x + sd * WOUND, py, SPOOL_Z)]
        span = Vector(arc[0]) - ring
        loc, _, _, dist = tree.ray_cast(ring + span.normalized() * 0.01, span.normalized())
        if loc is not None and dist < span.length - 0.01:
            print("WARNING: the eye's thread goes through the Head", sd, round(dist, 3))
        tube(mb, thread, circle(0.0012, 5), "T8_Thread")
    # The jaw's thread: from a screw-eye under the chin straight down to a spool on the deck, cranked from the right.
    chin, cn, _ = hit(tree, (0.0, -1.0, HEAD_Z + 0.15), (0.0, 1.0, 0.0))
    ring = screw_eye(mb, chin, cn, (0.0, 0.0, -1.0))
    sy, sz = chin.y + WOUND + 0.004, DECK + 0.055
    for sd in (-1, 1):
        box(mb, sd * 0.085, sd * 0.115, sy - 0.035, sy + 0.035, DECK - 0.004, sz + 0.02, "T8_WoodDark", 0.004)
    spool(mb, (0.0, sy, sz), (1.0, 0.0, 0.0), 0.065, 0.014, 0.042)
    tube(mb, [(-0.125, sy, sz), (0.19, sy, sz)], circle(0.005, 10), "T8_Iron")
    crank(mb, (0.18, sy, sz), (1.0, 0.0, 0.0), (0.0, -1.0, 0.0), 0.065)
    tube(mb, [tuple(ring), (0.0, sy - WOUND, sz)], circle(0.0012, 5), "T8_Thread")
    # The wire it hung by: a screw-eye in the crown and an iron wire up to the ceiling, a hook at its top.
    top, tn, _ = hit(tree, (0.0, 0.02, 3.0), (0.0, 0.0, -1.0))
    ring = screw_eye(wire, top, tn, (1.0, 0.0, 0.0))
    z1 = top.z + 1.5
    tube(wire, [tuple(ring), (ring.x, ring.y, z1 + 0.001)], circle(0.0015, 6), "T8_Iron")
    torus(wire, (ring.x, ring.y, z1 + 0.012), (0.0, 1.0, 0.0), 0.012, 0.012, 0.0018, "T8_Iron", seg=12, sides=5)
    return [("Cart", mb, (0.0, 0.0, 0.0)), ("Wire", wire, (0.0, 0.0, 0.0))]


# ---------------------------------------------------------------- the terrible beast

# Book XV: "when I was a Terrible Beast I sewed many skins together, with slats to keep their sides out." ART-296 v2: a rhinoceros's head,
# five eyes, five arms, five legs; a body woven of slats, skins and fleece sewn over it. Front to kit -y, origin on the floor under the body.
BODY_Y0, BODY_L = -0.6, 1.2
NS, NH = 22, 12                          # the body's staves and hoops
HOOPS = [0.07 + 0.86 * j / (NH - 1) for j in range(NH)]
HB, HF = Vector((0.0, -0.8, 1.47)), Vector((0.0, -1.32, 1.33))     # the head's axis, back to snout
HD = (HF - HB).normalized()
HL = (HF - HB).length
HX = Vector((1.0, 0.0, 0.0))
HU = HD.cross(HX).normalized()
HEAD_PROF = [(t, w * 1.18, h * 1.18) for t, w, h in ((-0.12, 0.0, 0.0), (-0.1, 0.06, 0.06), (-0.06, 0.105, 0.105), (0.0, 0.135, 0.138), (0.1, 0.158, 0.165),
             (0.25, 0.168, 0.172), (0.45, 0.152, 0.15), (0.7, 0.122, 0.118), (0.88, 0.1, 0.092), (0.95, 0.083, 0.075), (0.985, 0.055, 0.048), (1.0, 0.0, 0.0))]
NECK = [Vector((0.0, -0.44, 1.12)), Vector((0.0, -0.6, 1.36)), Vector((0.0, -0.84, 1.46))]


def sgnpow(x, e):
    return copysign(abs(x) ** e, x)


def oface(mb, idx, pts, out, mat, smooth=True):
    """A face wound so that its normal points along `out`."""
    a, b, c = pts[0], pts[1], pts[2]
    mb.face(idx if (b - a).cross(c - a).dot(out) > 0 else idx[::-1], mat, smooth=smooth)


def body_at(u, th, off=0.0):
    """The basket: an egg along y, its section an ellipse round y. The point `off` out from it, and the normal there."""
    u = min(max(u, 0.0), 1.0)
    s = max(sin(pi * u), 1e-4) ** 0.55
    a, b = 0.33 * s, 0.31 * s
    cz = 1.06 + 0.04 * (1.0 - u)
    n = Vector((cos(th) / a, 0.0, sin(th) / b)).normalized()
    return Vector((a * cos(th), BODY_Y0 + BODY_L * u, cz + b * sin(th))) + n * off, n


def head_frame(t):
    k = max(i for i in range(len(HEAD_PROF) - 1) if HEAD_PROF[i][0] <= t) if t > HEAD_PROF[0][0] else 0
    (t0, w0, h0), (t1, w1, h1) = HEAD_PROF[k], HEAD_PROF[min(k + 1, len(HEAD_PROF) - 1)]
    f = 0.0 if t1 == t0 else min(max((t - t0) / (t1 - t0), 0.0), 1.0)
    f = 0.5 - 0.5 * cos(pi * f)
    return w0 + (w1 - w0) * f, h0 + (h1 - h0) * f


def head_at(t, phi, off=0.0):
    """The rhinoceros's head: a boxy loaf along HD, flatter underneath. The point `off` out from it, and the normal there."""
    def p(t_, ph):
        w, h = head_frame(t_)
        s = sgnpow(sin(ph), 2 / 2.6)
        return HB + HD * (HL * t_) + HX * (w * sgnpow(cos(ph), 2 / 2.6)) + HU * (h * s * (0.88 if s < 0 else 1.0))
    q = p(t, phi)
    n = (p(t + 0.004, phi) - p(t - 0.004, phi)).cross(p(t, phi + 0.01) - p(t, phi - 0.01))
    axis = HB + HD * (HL * t)
    if n.length < 1e-9:
        n = HD if t > 0.5 else -HD
    n = n.normalized()
    if n.dot(q - axis) < 0:
        n = -n
    return q + n * off, n


def neck_at(t, phi, off=0.0):
    a, b, c = NECK
    centre = a * (1 - t) ** 2 + b * 2 * t * (1 - t) + c * t * t
    d = ((b - a) * 2 * (1 - t) + (c - b) * 2 * t).normalized()
    up = d.cross(HX).normalized()
    r = 0.125 - 0.02 * t
    n = HX * cos(phi) + up * sin(phi)
    return centre + n * (r + off), n


def shell(mb, at, nu, nv, t_out, t_in, mat, inner=None):
    """A skin over (su, sv) in [0, 1]^2, at(su, sv, off) -> point: outer and inner faces and a rim, so that it is closed whichever side shows."""
    P_out = [[at(i / nu, j / nv, t_out(i / nu, j / nv) if callable(t_out) else t_out) for j in range(nv + 1)] for i in range(nu + 1)]
    P_in = [[at(i / nu, j / nv, t_in) for j in range(nv + 1)] for i in range(nu + 1)]
    o = [[mb.v(*p) for p in row] for row in P_out]
    q = [[mb.v(*p) for p in row] for row in P_in]
    ci, cj = nu // 2, nv // 2
    a, b, c = P_out[ci][cj], P_out[ci + 1][cj], P_out[ci + 1][cj + 1]
    flip = (b - a).cross(c - a).dot(P_out[ci][cj] - P_in[ci][cj]) < 0
    edges = set()
    for i in range(nu):
        for j in range(nv):
            f = [o[i][j], o[i + 1][j], o[i + 1][j + 1], o[i][j + 1]]
            g = [q[i][j], q[i + 1][j], q[i + 1][j + 1], q[i][j + 1]]
            if flip:
                f, g = f[::-1], g[::-1]
            mb.face(f, mat, smooth=True)
            mb.face(g[::-1], inner or mat, smooth=True)
            edges.update((f[k], f[(k + 1) % 4]) for k in range(4))
    inv = {o[i][j]: q[i][j] for i in range(nu + 1) for j in range(nv + 1)}
    for a_, b_ in list(edges):
        if (b_, a_) not in edges:
            mb.face([b_, a_, inv[a_], inv[b_]], inner or mat)


def whip(mb, at, t_out, t_in, inset, step=0.032):
    """Whip stitches round a skin's edge: over the edge, from a little in on the outside to the same on the inside."""
    for ed, inward in ((lambda s: (s, 0.0), (0.0, 1.0)), (lambda s: (s, 1.0), (0.0, -1.0)), (lambda s: (0.0, s), (1.0, 0.0)), (lambda s: (1.0, s), (-1.0, 0.0))):
        pts = [at(*ed(i / 24), t_out) for i in range(25)]
        n = max(2, int(sum((pts[i + 1] - pts[i]).length for i in range(24)) / step))
        for k in range(n):
            su, sv = ed((k + 0.5) / n)
            di, dj = inward[0] * inset[0], inward[1] * inset[1]
            a = at(su + di, sv + dj, t_out + 0.002)
            b = at(su - di * 0.3, sv - dj * 0.3, (t_out + t_in) / 2)
            c = at(su + di, sv + dj, t_in - 0.002)
            if (b - a).length > 0.04:
                continue            # by the body's pointed ends, where the edge folds on itself
            tube(mb, [tuple(a), tuple(b), tuple(c)], circle(0.0014, 5), "T8_Thread")


def wool(p, scale=20.0):
    """Wool locks: 1 in the middle of a lock, 0 in the creases between them."""
    d = noise.voronoi(p * scale)[0]
    return min(1.0, (d[1] - d[0]) * 3.5) ** 0.5


# The fleece lumps draw from their own stream, its seed chosen so that no lump happens to lie flat along a slat or another lump (QA).
WOOL = random.Random(0)
WOOL_SEED = int(os.environ.get("WOOL_SEED", "6"))


def fleece_lumps(mb, rng, centre, r, k=7, size=0.03, axis=(0.0, 0.0, 1.0)):
    """A ring of woolly lumps round `axis` (k=1: one lump at the centre)."""
    rng = WOOL
    ax = Vector(axis).normalized()
    u = ax.cross(Vector((1.0, 0.0, 0.0)) if abs(ax.x) < 0.9 else Vector((0.0, 1.0, 0.0))).normalized()
    v = ax.cross(u)
    for i in range(k):
        a = tau * i / k + rng.uniform(-0.12, 0.12)
        c = Vector(centre) + (u * cos(a) + v * sin(a)) * (r if k > 1 else 0.0)
        bumps = [(rand_dir(rng), size * 0.25, 0.6) for _ in range(6)]
        # Neighbours one big, one small, so that no two lumps lie along each other.
        blob(mb, tuple(c), size * (1.12 if i % 2 else 0.88) * rng.uniform(0.96, 1.04), "T8_Fleece", bumps, nu=14, nv=9, fluff=size * 0.08)


def body_panel(u0, u1, th0, th1, seed, rag_u=0.03, rag_t=0.12):
    """A skin over part of the body, its ends and sides ragged."""
    def at(su, sv, off):
        e0 = rag_u * noise.noise(Vector((sv * 4.0, seed, 0.3)))
        e1 = rag_u * noise.noise(Vector((sv * 4.0, seed, 5.3)))
        s0 = rag_t * noise.noise(Vector((su * 5.0, seed, 1.7)))
        s1 = rag_t * noise.noise(Vector((su * 5.0, seed, 8.1)))
        u = u0 + e0 + (u1 + e1 - u0 - e0) * su
        th = th0 + s0 + (th1 + s1 - th0 - s0) * sv
        base = body_at(u, th)[0]
        wr = 0.0035 * (0.5 + 0.5 * noise.noise(Vector((base.x * 9.0, base.y * 5.0 + seed, base.z * 9.0))))
        return body_at(u, th, off + wr)[0]
    return at


def spots(mb, rng, at, off, n, mat):
    """Dark patches on a skin, as on a cow's hide."""
    for _ in range(n):
        su, sv, r = rng.uniform(0.15, 0.85), rng.uniform(0.15, 0.85), rng.uniform(0.03, 0.07)
        k = 14
        rim, rim_uv = [], []
        for i in range(k):
            a = tau * i / k
            rr = r * (1.0 + 0.35 * noise.noise(Vector((cos(a) * 2.0, sin(a) * 2.0, su * 9.0))))
            rim_uv.append((su + rr * cos(a) / 0.7, sv + rr * sin(a) / 1.1))
            rim.append(at(*rim_uv[-1], off))
        c = at(su, sv, off)
        mid = [at(su + (p_su - su) * 0.5, sv + (p_sv - sv) * 0.5, off) for p_su, p_sv in rim_uv]
        ci = mb.v(*c)
        idx = [mb.v(*p) for p in rim]
        mdx = [mb.v(*p) for p in mid]
        out = c - at(su, sv, off - 0.01)
        for i in range(k):
            i1 = (i + 1) % k
            oface(mb, [ci, mdx[i], mdx[i1]], [c, mid[i], mid[i1]], out, mat)
            oface(mb, [mdx[i], idx[i], idx[i1], mdx[i1]], [mid[i], rim[i], rim[i1]], out, mat)


def basket(mb):
    """The body's frame: staves along it and hoops round it, woven over and under, a turned boss at each end where the staves meet."""
    dh = HOOPS[1] - HOOPS[0]
    slat = [(-0.016, -0.004), (0.016, -0.004), (0.016, 0.004), (-0.016, 0.004)]
    for k in range(NS):
        th = tau * (k + 0.5) / NS
        pts, nrms, us = [], [], []
        for i in range(49):
            u = 0.025 + 0.95 * i / 48
            w = 0.005 * cos(pi * (u - HOOPS[0]) / dh) * (1 if k % 2 else -1)
            p, n = body_at(u, th, 0.004 + w)
            pts.append(tuple(p))
            nrms.append(tuple(n))
            us.append(u)
        tube(mb, pts, slat, ("T8_Wood", "T8_WoodMid")[k % 2], hard=True, normals=nrms,
             scale=lambda i, n, us=us: (min(1.0, max(sin(pi * us[i]), 1e-3) ** 0.55 / 0.6), 1.0))
    for j, u in enumerate(HOOPS):
        pts, nrms = [], []
        for i in range(NS * 6):
            th = tau * i / (NS * 6)
            # Over the staves that go under here, under those that go over.
            p, n = body_at(u, th, 0.004 + 0.0035 * (-1) ** j * cos(NS / 2 * (th - tau * 0.5 / NS)))
            pts.append(tuple(p))
            nrms.append(tuple(n))
        tube(mb, pts, [(-0.018, -0.005), (0.018, -0.005), (0.018, 0.005), (-0.018, 0.005)], "T8_WoodMid", hard=True, normals=nrms, closed=True)
    for u, d in ((0.0, -1.0), (1.0, 1.0)):
        c, _ = body_at(u, 0.0)
        c.x = 0.0
        c.z = 1.06 + 0.04 * (1.0 - u)
        mb.push(frame(tuple(c - Vector((0.0, d * 0.03, 0.0))), (0.0, d, 0.0)))
        lathe(mb, P("T8_WoodDark").to(0.0, 0.0).to(0.075, 0.0).brk().to(0.078, 0.008).to(0.07, 0.04).to(0.04, 0.052).to(0.0, 0.055), 18)
        mb.pop()


def bundle(mb, path, n, r, w, th, binds=(), twist=0.0):
    """A limb of slats: n flat slats round a line, bound with cord at the fractions `binds`."""
    pts = [Vector(p) for p in path]
    m = len(pts)
    T = [(pts[min(i + 1, m - 1)] - pts[max(i - 1, 0)]).normalized() for i in range(m)]
    fr = []
    for t_ in T:
        up = Vector((0.0, 0.0, 1.0)) if abs(t_.z) < 0.9 else Vector((1.0, 0.0, 0.0))
        nn = (up - t_ * up.dot(t_)).normalized()
        fr.append((nn, t_.cross(nn)))
    for k in range(n):
        a = tau * k / n + twist
        sp, sn = [], []
        for i, p in enumerate(pts):
            nn, bb = fr[i]
            d = nn * cos(a) + bb * sin(a)
            sp.append(tuple(p + d * r))
            sn.append(tuple(d))
        tube(mb, sp, [(-w / 2, -th / 2), (w / 2, -th / 2), (w / 2, th / 2), (-w / 2, th / 2)], ("T8_Wood", "T8_WoodMid")[k % 2], hard=True, normals=sn)
    for f in binds:
        x = f * (m - 1)
        i0 = min(int(x), m - 2)
        c = pts[i0].lerp(pts[i0 + 1], x - i0)
        for s_ in (-1, 0, 1):
            torus(mb, tuple(c + T[i0] * s_ * 0.0085), tuple(T[i0]), r + th / 2 + 0.003, r + th / 2 + 0.003, 0.0042, "T8_Cord", seg=16, sides=6)


def line(a, b, k=5):
    return [tuple(Vector(a).lerp(Vector(b), i / (k - 1))) for i in range(k)]


def hand(mb, rng, wrist, elbow, sd):
    """A glove of hide: the palm, four fingers curling under, the thumb on the inner side; a cuff of fleece at the wrist."""
    hd = ((Vector(wrist) - Vector(elbow)).normalized() + Vector((0.0, 0.0, -0.6))).normalized()
    pn = Vector((0.0, 0.0, -1.0))
    pn = (pn - hd * pn.dot(hd)).normalized()
    side = hd.cross(pn)
    thumb = -1.0 if side.x * sd > 0 else 1.0
    mb.push(frame(tuple(Vector(wrist) + hd * 0.015), tuple(hd), tuple(pn), (1.22, 1.22, 1.22)))
    blob(mb, (0.0, 0.0, 0.05), 0.052, "T8_Hide", [(rand_dir(rng), 0.004, 0.6) for _ in range(4)], nu=20, nv=12, squash=(0.48, 0.95, 1.1))
    for k, ln in enumerate((0.085, 0.1, 0.095, 0.08)):
        y = -0.036 + 0.024 * k
        path = [(0.0, y, 0.083 + 0.002 * k), (0.004, y * 1.06, 0.085 + ln * 0.45), (0.018, y * 1.1, 0.085 + ln * 0.85), (0.04, y * 1.12, 0.085 + ln * 1.05)]
        tube(mb, path, circle(0.0115, 10), "T8_Hide", scale=lambda i, n: (1.0 - 0.22 * i / (n - 1),) * 2)
        ball(mb, path[-1], 0.0115 * 0.78, "T8_Hide", n=10, rings=6)
        # A seam stitch across each knuckle.
        kn = Vector(path[1])
        tube(mb, [tuple(kn + Vector((-0.012, -0.006, 0.0))), tuple(kn + Vector((-0.013, 0.0, 0.0))), tuple(kn + Vector((-0.012, 0.006, 0.0)))], circle(0.0013, 5), "T8_Thread")
    tp = [(0.012, thumb * 0.035, 0.03), (0.022, thumb * 0.06, 0.06), (0.035, thumb * 0.066, 0.09)]
    tube(mb, tp, circle(0.012, 10), "T8_Hide", scale=lambda i, n: (1.0 - 0.2 * i / (n - 1),) * 2)
    ball(mb, tp[-1], 0.012 * 0.8, "T8_Hide", n=10, rings=6)
    mb.pop()
    fleece_lumps(mb, rng, wrist, 0.035, k=7, size=0.026, axis=tuple(hd))


def foot(mb, rng, ankle):
    """A club of hide on the floor, three toes in front with horn nails; fleece round the ankle."""
    a = Vector(ankle)
    c = Vector((a.x, a.y - 0.03, 0.065))
    blob(mb, tuple(c), 0.085, "T8_Hide", [(rand_dir(rng), 0.006, 0.5) for _ in range(5)], nu=24, nv=14, squash=(0.85, 1.2, 0.76))
    for k in (-1, 0, 1):
        t = Vector((c.x + k * 0.042, c.y - 0.092, 0.031))
        blob(mb, tuple(t), 0.031, "T8_Hide", [], nu=14, nv=9, squash=(0.9, 1.15, 1.0))
        mb.push(frame(tuple(t + Vector((0.0, -0.028, 0.006))), (0.0, -1.0, -0.35)))
        lathe(mb, P("T8_Horn").to(0.0, -0.006).to(0.013, -0.006).to(0.011, 0.008).to(0.0, 0.024), 10)
        mb.pop()
    fleece_lumps(mb, rng, a + Vector((0.0, 0.0, 0.0)), 0.048, k=8, size=0.033)


def beast_eye(mb, t, phi):
    """A glass eye in a brass ring, looking ahead."""
    p, n = head_at(t, phi, 0.0)
    g = (n + HD * 0.8).normalized()
    c = p + n * 0.006
    ball(mb, tuple(c), 0.034, "T8_White", n=18, rings=10)
    torus(mb, tuple(p + n * 0.006), tuple(n), 0.035, 0.035, 0.0072, "T8_Brass", seg=22, sides=8)
    for ang, mat, lift in ((0.52, "T8_Eye", 0.0016), (0.24, "T8_Ink", 0.0032)):
        mb.push(frame(tuple(c), tuple(g)))
        R = 0.034 + lift
        tip = mb.v(0.0, 0.0, R)
        rings = []
        for j in (1, 2, 3):
            al = ang * j / 3
            rings.append([mb.v(R * sin(al) * cos(tau * i / 16), R * sin(al) * sin(tau * i / 16), R * cos(al)) for i in range(16)])
        for i in range(16):
            mb.face([tip, rings[0][i], rings[0][(i + 1) % 16]], mat, smooth=True)
            for j in range(2):
                mb.face([rings[j][i], rings[j + 1][i], rings[j + 1][(i + 1) % 16], rings[j][(i + 1) % 16]], mat, smooth=True)
        mb.pop()


def horn(mb, t, phi, height, r0, back):
    p, n = head_at(t, phi, -0.012)
    path = [p + n * (height * k / 10) - HD * (back * (k / 10) ** 2) for k in range(11)]
    tube(mb, [tuple(q) for q in path], circle(r0, 18), "T8_Horn", scale=lambda i, m: ((1 - i / (m - 1)) ** 0.85 * 0.96 + 0.04,) * 2)


def ear(mb, t, phi):
    base, n = head_at(t, phi, -0.014)
    up = (n * 0.55 + HU * 0.6 - HD * 0.55).normalized()
    side = up.cross(HD).normalized()
    cup = up.cross(side).normalized()
    if cup.dot(HD) > 0:
        cup = -cup

    def at(su, sv, off):
        r = 2 * sv - 1
        wd = max(0.002, 0.052 * sin(pi * (0.18 + 0.82 * su)) ** 0.7)
        return base + up * (0.14 * su) + side * (wd * r) + cup * (0.022 * r * r * (0.3 + su) + off)
    shell(mb, at, 10, 8, 0.003, -0.003, "T8_Hide", inner="T8_HideDark")


def head(mb, rng):
    nu, nv = 56, 52
    ts = [HEAD_PROF[0][0] + (1.0 - HEAD_PROF[0][0]) * j / nv for j in range(nv + 1)]
    back, front = mb.v(*head_at(ts[0], 0.0)[0]), mb.v(*head_at(1.0, 0.0)[0])
    rows = [[mb.v(*head_at(t, tau * i / nu)[0]) for i in range(nu)] for t in ts[1:-1]]
    for j in range(len(rows) - 1):
        for i in range(nu):
            i1 = (i + 1) % nu
            mb.face([rows[j][i], rows[j][i1], rows[j + 1][i1], rows[j + 1][i]], "T8_Hide", smooth=True)
    for i in range(nu):
        i1 = (i + 1) % nu
        mb.face([back, rows[0][i1], rows[0][i]], "T8_Hide", smooth=True)
        mb.face([front, rows[-1][i], rows[-1][i1]], "T8_Hide", smooth=True)
    # A darker skin sewn over the crown and down the cheeks.
    def crown(su, sv, off):
        return head_at(0.04 + 0.42 * su + 0.02 * noise.noise(Vector((sv * 3.0, 2.0, 0.0))), radians(18 + 144 * sv) + 0.12 * noise.noise(Vector((su * 4.0, 7.0, 0.0))),
                       off)[0]
    shell(mb, crown, 22, 30, 0.004, 0.0005, "T8_HideDark")
    whip(mb, crown, 0.004, 0.0005, (0.06, 0.04))
    for t, phi in ((0.31, 90 - 40), (0.31, 90 + 40), (0.43, 90), (0.55, 90 - 36), (0.55, 90 + 36)):
        beast_eye(mb, t, radians(phi))
    horn(mb, 0.8, radians(90), 0.31, 0.066, 0.1)
    horn(mb, 0.64, radians(90), 0.085, 0.032, 0.014)
    for phi in (90 - 64, 90 + 64):
        ear(mb, 0.06, radians(phi))
    # The wicker cap over the back of the skull: three slats along it on the skin, arches lashed across over them.
    for k, t in enumerate((-0.03, 0.06, 0.15)):
        pts, nrms = [], []
        for i in range(31):
            phi = radians(32 + 116 * i / 30)
            p, n = head_at(t, phi, 0.0112)
            pts.append(tuple(p))
            nrms.append(tuple(n))
        tube(mb, pts, [(-0.011, -0.0025), (0.011, -0.0025), (0.011, 0.0025), (-0.011, 0.0025)], "T8_Wood", hard=True, normals=nrms)
    for k, phi in enumerate((60, 90, 120)):
        pts, nrms = [], []
        for i in range(21):
            t = -0.07 + 0.29 * i / 20
            p, n = head_at(t, radians(phi), 0.0062)
            pts.append(tuple(p))
            nrms.append(tuple(n))
        tube(mb, pts, [(-0.011, -0.0025), (0.011, -0.0025), (0.011, 0.0025), (-0.011, 0.0025)], "T8_WoodMid", hard=True, normals=nrms)
    # The mouth: a dark seam from cheek to cheek under the snout, wooden teeth along it.
    lip = [head_at(0.5 + 0.45 * i / 12, radians(-26), -0.002)[0] for i in range(13)]
    lip += [head_at(0.95, radians(-26 - 128 * i / 10), -0.002)[0] for i in range(1, 10)]
    lip += [head_at(0.95 - 0.45 * i / 12, radians(206), -0.002)[0] for i in range(13)]
    tube(mb, [tuple(p) for p in lip], circle(0.0065, 8), "T8_Ink")
    for phi in (-26, 206):
        for i in range(7):
            t = 0.56 + 0.06 * i
            p, n = head_at(t, radians(phi), 0.0)
            d = (n * 0.35 - HU * 0.9).normalized()
            mb.push(frame(tuple(p - d * 0.004), tuple(d)))
            lathe(mb, P("T8_Paper").to(0.0, 0.0).to(0.009, 0.0).to(0.007, 0.012).to(0.0, 0.028), 8)
            mb.pop()
    # Cross stitches down the seams along the cheeks.
    for phi in (90 - 82, 90 + 82):
        for i in range(16):
            t = 0.08 + 0.034 * i
            for s_ in (-1, 1):
                a = head_at(t - 0.009, radians(phi - s_ * 4), 0.0006)[0]
                m = head_at(t, radians(phi), 0.0022)[0]
                b = head_at(t + 0.009, radians(phi + s_ * 4), 0.0006)[0]
                tube(mb, [tuple(a), tuple(m), tuple(b)], circle(0.0014, 5), "T8_Thread")


def beast_parts():
    rng = random.Random(5)
    WOOL.seed(WOOL_SEED)
    mb = MB("Beast")
    basket(mb)
    # Skins over the back and hindquarters, a dark one over the middle, one under the chest; spots on the big one; all whip-stitched.
    for at, t0, t1, mat, (iu, iv), sp in ((body_panel(0.4, 0.74, -0.05, pi + 0.05, 1.0), 0.014, 0.018, "T8_Hide", (0.06, 0.032), 9),
                                         (body_panel(0.64, 0.97, -0.3, pi + 0.3, 6.0), 0.0195, 0.0235, "T8_HideRed", (0.06, 0.03), 0),
                                         (body_panel(0.3, 0.56, 0.4, pi - 0.4, 2.0), 0.025, 0.029, "T8_HideDark", (0.07, 0.05), 0),
                                         (body_panel(0.06, 0.32, pi + 0.55, tau - 0.55, 3.0), 0.014, 0.018, "T8_Hide", (0.07, 0.06), 4)):
        shell(mb, at, 36, 56, t1, t0, mat)
        whip(mb, at, t1, t0, (iu, iv))
        if sp:
            spots(mb, rng, at, t1 + 0.0035, sp, "T8_HideDark")
    # A fleece over the shoulders and down the sides, thick and in locks.
    pelt = body_panel(0.015, 0.43, -0.55, pi + 0.55, 4.0, rag_u=0.04, rag_t=0.18)

    def pelt_t(su, sv):
        fall = min(1.0, 5.0 * min(su, 1 - su, sv, 1 - sv)) ** 0.6
        return 0.017 + 0.006 + (0.03 + 0.03 * wool(pelt(su, sv, 0.0))) * fall
    shell(mb, pelt, 48, 96, pelt_t, 0.017, "T8_Fleece")
    # The neck: hide over a frame, its seam underneath; a mane of fleece along the top.
    path = [tuple(neck_at(i / 12, 0.0, -0.125 + 0.02 * i / 12)[0]) for i in range(13)]
    tube(mb, path, circle(0.125, 24), "T8_Hide", scale=lambda i, n: (1.0 - 0.16 * i / (n - 1),) * 2)
    for i in range(18):
        t = 0.05 + 0.9 * i / 17
        for s_ in (-1, 1):
            a = neck_at(t - 0.02, radians(-90 - s_ * 6), 0.0005)[0]
            m = neck_at(t, radians(-90), 0.0022)[0]
            b = neck_at(t + 0.02, radians(-90 + s_ * 6), 0.0005)[0]
            tube(mb, [tuple(a), tuple(m), tuple(b)], circle(0.0014, 5), "T8_Thread")

    def mane(su, sv, off):
        return neck_at(-0.05 + 1.0 * su, radians(15 + 150 * sv) + 0.15 * noise.noise(Vector((su * 5.0, 9.0, 0.0))), off)[0]

    def mane_t(su, sv):
        fall = min(1.0, 5.0 * min(su, 1 - su, sv, 1 - sv)) ** 0.6
        return 0.006 + (0.04 + 0.035 * wool(mane(su, sv, 0.0), 16.0)) * fall
    shell(mb, mane, 30, 30, mane_t, 0.0, "T8_Fleece")
    head(mb, rng)
    # Five arms: two high, two low, one from under the chest; each two bundles of slats, a wooden elbow, a glove of a hand.
    for u, th, sd in ((0.13, 0.3, 1), (0.13, pi - 0.3, -1), (0.16, -0.6, 1), (0.16, pi + 0.6, -1), (0.19, -pi / 2, 0)):
        root, n = body_at(u, th, -0.03)
        elbow = root + n * 0.16 + Vector((sd * 0.02, -0.22, -0.1))
        wrist = elbow + Vector((sd * 0.025, -0.22, -0.15))
        bundle(mb, line(root, elbow), 3, 0.022, 0.029, 0.008, binds=(0.45, 0.85), twist=0.3)
        bundle(mb, line(elbow, wrist), 3, 0.02, 0.027, 0.008, binds=(0.3, 0.8), twist=0.9)
        ball(mb, tuple(elbow), 0.039, "T8_WoodDark", n=14, rings=8)
        fleece_lumps(mb, rng, tuple(body_at(u, th, 0.02)[0]), 0.045, k=7, size=0.034, axis=tuple(n))
        hand(mb, rng, tuple(wrist), tuple(elbow), sd)
    # Five legs: two before, two behind, one under the middle; bundles of slats, wooden knees, fleece at hip and ankle, feet of hide.
    for u, th, dy in ((0.22, -pi / 2 + 0.75, -0.03), (0.22, -pi / 2 - 0.75, -0.03), (0.78, -pi / 2 + 0.75, 0.04), (0.78, -pi / 2 - 0.75, 0.04), (0.5, -pi / 2, 0.0)):
        hip, n = body_at(u, th, -0.03)
        knee = Vector((hip.x * 1.15, hip.y + dy, 0.47))
        ankle = Vector((hip.x * 1.2, hip.y + dy * 1.4, 0.13))
        bundle(mb, line(hip, knee), 4, 0.031, 0.032, 0.009, binds=(0.3, 0.75), twist=0.2)
        bundle(mb, line(knee, ankle - Vector((0.0, 0.0, 0.05))), 4, 0.028, 0.03, 0.009, binds=(0.3, 0.7), twist=0.6)
        ball(mb, tuple(knee), 0.052, "T8_WoodDark", n=16, rings=9)
        fleece_lumps(mb, rng, tuple(body_at(u, th, 0.02)[0]), 0.05, k=8, size=0.036, axis=tuple(n))
        foot(mb, rng, tuple(ankle))
    # The tail: a rope of fleece from the rump.
    for i in range(10):
        t = i / 9
        a = Vector((0.0, 0.6, 1.1)) * (1 - t) ** 2 + Vector((0.0, 0.8, 1.08)) * 2 * t * (1 - t) + Vector((0.0, 0.86, 0.76)) * t * t
        fleece_lumps(mb, rng, tuple(a), 0.0, k=1, size=0.058 - 0.022 * t)
    return [("Beast", mb, (0.0, 0.0, 0.0))]


# ---------------------------------------------------------------- build, look, export

PARTS = {"SM_TrickFire": (fire_parts, 0.4), "SM_TrickLady": (lady_parts, 0.4), "SM_TrickHead": (head_parts, 0.5), "SM_TrickBeast": (beast_parts, 0.5)}
GRAINED = ("T8_Wood", "T8_WoodDark", "T8_WoodMid")


def grain_uv(ob):
    """Wood in metres along each piece's length, so that the grain runs along the boards."""
    slots = [m.name for m in ob.data.materials]
    if not any(s in GRAINED for s in slots):
        return
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    uv = bm.loops.layers.uv.active or bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        if slots[f.material_index] not in GRAINED:
            continue
        co = [v.co for v in f.verts]
        size = [max(c[i] for c in co) - min(c[i] for c in co) for i in range(3)]
        n = [abs(c) for c in f.normal]
        flat = n.index(max(n))
        rest = [i for i in range(3) if i != flat]
        u_axis = max(rest, key=lambda i: size[i])
        v_axis = next(i for i in rest if i != u_axis)
        for loop in f.loops:
            loop[uv].uv = (loop.vert.co[u_axis], loop.vert.co[v_axis])
    bm.to_mesh(ob.data)
    bm.free()


def materials():
    out = []
    for name in ec_kit.MATERIALS:
        m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
        m.use_nodes = True
        b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        b.inputs["Base Color"].default_value = (*LOOK.get(name, (0.5, 0.5, 0.5)), 1)
        b.inputs["Roughness"].default_value = {"T8_Brass": 0.35, "T8_Gold": 0.3, "T8_Mask": 0.45, "T8_Lips": 0.4, "T8_Eye": 0.2}.get(name, 0.85)
        b.inputs["Metallic"].default_value = 1.0 if name in ("T8_Brass", "T8_Gold") else 0.0
        if name == "T8_Flame":
            b.inputs["Emission Color"].default_value = (1.0, 0.6, 0.2, 1)
            b.inputs["Emission Strength"].default_value = 6.0
        out.append(m)
    return out


def build(part):
    B.clean_scene()
    mats = materials()
    obs = []
    for name, mb, at in PARTS[part][0]():
        ob = B.to_object(mb, mats)
        ob.name = ob.data.name = name
        if tuple(at) != (0.0, 0.0, 0.0):
            for v in ob.data.vertices:
                v.co -= Vector(at)
            ob.location = at
        grain_uv(ob)
        obs.append(ob)
        print(f"{part}/{name}: {mb.tris} tris")
    bpy.context.view_layer.update()
    return obs


VIEWS = {"SM_TrickFire": [("front", (0.0, -1.6, 0.25), (0.0, 0.0, 0.15)), ("q", (1.0, -1.1, 0.7), (0.0, 0.0, 0.2)), ("lamp", (0.25, -0.5, 0.55), (0.0, 0.0, 0.35))],
         "SM_TrickLady": [("front", (0.0, -2.6, 1.0), (0.0, 0.0, 0.9)), ("q", (1.6, -1.9, 1.2), (0.0, 0.0, 0.9)), ("face", (0.12, -0.6, 1.62), (0.0, 0.0, 1.58)),
                          ("side", (2.4, 0.0, 1.0), (0.0, 0.0, 0.9)), ("back", (-1.2, 2.0, 1.2), (0.0, 0.0, 0.9)), ("hem", (0.8, -1.2, 0.35), (0.0, 0.0, 0.35))],
         "SM_TrickHead": [("front", (0.0, -3.4, 1.0), (0.0, 0.0, 0.8)), ("q", (2.3, -2.6, 1.5), (0.0, 0.0, 0.75)), ("side", (3.2, 0.0, 0.9), (0.0, 0.0, 0.8)),
                          ("back", (-1.9, 2.7, 1.3), (0.0, 0.0, 0.75)), ("pulley", (1.0, -0.85, 1.25), (0.42, -0.24, 1.0)),
                          ("spool", (0.55, -1.0, 0.55), (0.03, -0.32, 0.38)), ("wheel", (1.1, -0.95, 0.25), (0.55, -0.38, 0.12)),
                          ("crank", (1.0, 0.75, 0.9), (0.47, 0.2, 0.72)), ("deck", (0.0, -0.9, 2.6), (0.0, 0.0, 0.3))],
         "SM_TrickBeast": [("front", (0.0, -4.6, 1.2), (0.0, -0.3, 0.95)), ("q", (3.0, -3.6, 1.9), (0.0, -0.25, 0.9)), ("side", (4.4, -0.25, 1.1), (0.0, -0.25, 0.95)),
                           ("back", (-2.6, 3.6, 1.7), (0.0, 0.0, 0.9)), ("head", (0.95, -2.15, 1.75), (0.0, -1.05, 1.45)), ("hands", (1.3, -1.9, 0.95), (0.18, -0.8, 0.72)),
                           ("feet", (1.1, -1.4, 0.35), (0.15, -0.35, 0.12)), ("weave", (1.25, 0.55, 0.75), (0.22, 0.25, 0.85)), ("top", (0.4, -0.3, 3.8), (0.0, -0.3, 1.0))]}


def shoot(obs, folder, part):
    os.makedirs(folder, exist_ok=True)
    bpy.ops.mesh.primitive_plane_add(size=40, location=(0.0, 0.0, -0.8 if part == "SM_TrickFire" else 0.0))
    g = bpy.context.object
    gm = bpy.data.materials.new("Ground")
    gm.use_nodes = True
    next(n for n in gm.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (0.4, 0.34, 0.28, 1)
    g.data.materials.append(gm)
    B.sky_world(top=(0.5, 0.5, 0.52), horizon=(0.8, 0.74, 0.66), strength=1.0)
    B.sun(azimuth_deg=210, elevation_deg=40, energy=3.0)
    for tag, eye, target in VIEWS[part]:
        B.camera(eye, target, 50.0)
        B.render(f"{folder}/{part}_{tag}.png", 720, 720, 24)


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
    for part in PARTS:
        if only and part not in only:
            continue
        if "--out" in args:
            export(build(part), args[args.index("--out") + 1], part)
        if "--sheet" in args:
            shoot(build(part), args[args.index("--sheet") + 1], part)
