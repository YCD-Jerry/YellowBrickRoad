"""Chapter 8's small things of the farm and the fire. Book XVII: "the Tin Woodman chopped a big pile of wood, and now he made a fire of
it, and Oz held the bottom of the balloon over the fire so that the hot air that arose from it would be caught in the silken bag."
Book XXIV: "Aunt Em had just come out of the house to water the cabbages"; Uncle Henry "was milking the cows".

  SM_Cabbage     CabbageA, CabbageB, CabbageC: three kinds (a tight round head, a smaller looser one, a crinkled savoy), each its origin on the
                 ground at its middle
  SM_WateringCan Can: Aunt Em's galvanised can, origin at its foot; the spout to kit -y (Unity +z)
  SM_Milking     Stool (three legs), Pail and Milk: the stool at the origin, the pail beside it
  SM_WoodPile    Pile: the split wood heaped (each piece dropped onto the ones before it), a chopping block, chips; origin at the heap's middle
  SM_Bonfire     Logs (leaning together, charred above; the ash, the embers and a ring of stones with them), Flames (glowing; scale them to
                 flicker)
The cow and the kitten are animals: a CC0 model or Tripo, not modelled here.
Run: blender -b --factory-startup --python ch8_farm.py -- [--out <folder>] [--sheet <folder>] [--only A,B]
"""
import os
import random
import sys
from math import cos, pi, sin, sqrt, tan, tau

import bmesh
import bpy
from mathutils import Vector, noise

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
sys.path.insert(0, os.path.join(HERE, "..", "ec_city"))
sys.path.insert(0, os.path.join(HERE, "..", "ch7"))
import ec_blend as B
import ec_kit
from ec_city import bake_ao
from ec_kit import MB, P, lathe
from ch7_shapes import frame, tube, circle, ball, smooth
from ch8_tricks import blob, rand_dir, shell

SLOTS = ["F8_Cabbage", "F8_CabbageDark", "F8_CabbagePale", "F8_Rib", "K8_Tin", "F8_TinDark", "K8_Fence", "F8_Milk", "F8_Bark", "F8_Split",
         "F8_EndGrain", "F8_Char", "F8_Ash", "F8_Flame", "F8_Ember", "F8_Soil", "F8_Stone"]
for _slot in SLOTS:
    if _slot not in ec_kit.M:
        ec_kit.M[_slot] = len(ec_kit.MATERIALS)
        ec_kit.MATERIALS.append(_slot)
LOOK = {"F8_Cabbage": (0.2, 0.36, 0.2), "F8_CabbageDark": (0.1, 0.24, 0.13), "F8_CabbagePale": (0.48, 0.58, 0.32), "F8_Rib": (0.62, 0.7, 0.5),
        "K8_Tin": (0.36, 0.37, 0.37), "F8_TinDark": (0.2, 0.2, 0.2), "K8_Fence": (0.29, 0.17, 0.085), "F8_Milk": (0.86, 0.85, 0.8),
        "F8_Bark": (0.16, 0.1, 0.06), "F8_Split": (0.62, 0.46, 0.28), "F8_EndGrain": (0.7, 0.55, 0.36), "F8_Char": (0.03, 0.025, 0.02),
        "F8_Ash": (0.35, 0.33, 0.3), "F8_Flame": (1.0, 0.55, 0.15), "F8_Ember": (0.9, 0.25, 0.05), "F8_Soil": (0.22, 0.16, 0.1),
        "F8_Stone": (0.42, 0.4, 0.37)}
METAL = {"K8_Tin", "F8_TinDark"}
GLOW = {"F8_Flame": 6.0, "F8_Ember": 2.0}
Z = Vector((0.0, 0.0, 1.0))


def bezier(p0, p1, p2, n):
    p0, p1, p2 = Vector(p0), Vector(p1), Vector(p2)
    return [tuple((1 - t) ** 2 * p0 + 2 * (1 - t) * t * p1 + t * t * p2) for t in [i / (n - 1) for i in range(n)]]


RIDGE = [(1.0, -0.5), (0.6, 0.6), (0.0, 1.0), (-0.6, 0.6), (-1.0, -0.5), (0.0, -1.6)]     # a vein's section: steep feet, a low crown, a keel


def vein(mb, at, path, r0, r1, lift, mat="F8_Rib", flat=0.6, proud=0.0006, rmax=None, depth=None):
    """A raised vein along a skin: path [(su, sv)] through at(su, sv, off); flattened onto the skin (its depth `flat` of its width), its
    top up to `proud` out of the face at `lift` (less where it is thin), its feet sunk in the skin, so that it meets the skin steeply.
    rmax(su): the most its radius may be there (well inside a narrow blade's edges). depth: the most it may reach under the face, so that
    it does not come out under a thin blade."""
    pts, nrm, rad, fl = [], [], [], []
    m = len(path)
    for i, (su, sv) in enumerate(path):
        ri = r0 + (r1 - r0) * i / (m - 1)
        if rmax:
            ri = min(ri, rmax(su))
        # Square to the skin itself, not to the way it was thickened (a cupped or ruffled blade tilts away from that).
        e = 0.004
        nn = (at(min(su + e, 1.0), sv, 0.0) - at(max(su - e, 0.0), sv, 0.0)).cross(at(su, min(sv + e, 1.0), 0.0) - at(su, max(sv - e, 0.0), 0.0)).normalized()
        if nn.dot(at(su, sv, 0.001) - at(su, sv, 0.0)) < 0:
            nn = -nn
        fi = flat if depth is None else min(flat, (depth + min(proud, 0.6 * flat * ri)) / (1.8 * ri))
        pts.append(tuple(at(su, sv, lift) + nn * (min(proud, 0.6 * fi * ri) - fi * ri)))
        nrm.append(tuple(nn))
        rad.append(ri)
        fl.append(fi)
    tube(mb, pts, RIDGE, mat, normals=nrm, scale=lambda i, n: (rad[i], rad[i] * fl[i]))


# ---------------------------------------------------------------- cabbages

class Leaf:
    """An outer cabbage leaf: a blade along a curving centre line in the upright plane through its angle, cupped, its margin ruffled,
    its upper face to the head; where it comes up against the head it lies on it, `clear` out from the head's middle."""

    T = 0.0015          # half its thickness

    def __init__(self, rng, angle, base_r, z0, length, width, th0, b1, b2, cup, ruffle, crinkle, hc, head_r, clear):
        self.d = Vector((cos(angle), sin(angle), 0.0))
        self.side = Vector((-self.d.y, self.d.x, 0.0))
        self.width, self.cup, self.ruffle, self.crinkle = width, cup, ruffle, crinkle
        self.seed = rng.uniform(0, 50)
        self.hc, self.head_r, self.clear = hc, head_r, clear
        self.n = 64
        p = self.d * base_r + Vector((0.0, 0.0, z0))
        self.line, self.th = [p.copy()], [th0]
        for i in range(self.n):
            s = (i + 0.5) / self.n
            th = th0 + b1 * s - b2 * s * s
            p = p + (self.d * cos(th) + Z * sin(th)) * (length / self.n)
            self.line.append(p.copy())
            s1 = (i + 1) / self.n
            self.th.append(th0 + b1 * s1 - b2 * s1 * s1)

    def at(self, su, sv, off):
        r = 2 * sv - 1
        f = su * self.n
        i = min(int(f), self.n - 1)
        a = f - i
        c = self.line[i].lerp(self.line[i + 1], a)
        th = self.th[i] * (1 - a) + self.th[i + 1] * a
        up = -self.d * sin(th) + Z * cos(th)
        w = self.half_width(su)
        p = c + self.side * (w * r)
        lift = self.cup * r * r * (0.4 + 0.6 * su) + self.ruffle * sin(16.0 * su + self.seed + 2.0 * r) * abs(r) ** 3
        if self.crinkle:
            lift += self.crinkle * noise.noise(p * 35.0 + Vector((self.seed, 0.0, 0.0))) * min(1.0, abs(r) * 3.0)
        p = p + up * lift
        v = p - self.hc
        dist = v.length
        b = smooth(self.hc.z - 0.75 * self.head_r, self.hc.z - 0.35 * self.head_r, p.z)
        if b > 0 and dist < self.clear:
            p = p + v / dist * (b * (self.clear - dist))
            up = (up * (1 - b) - v / dist * b).normalized()
        return p + up * off

    def half_width(self, su):
        s = su ** 0.75
        return self.width * max(0.05, sin(pi * s) ** 0.5 * (0.25 + 0.75 * smooth(0.0, 0.3, su))) * (1.0 + 0.04 * sin(11.0 * su + self.seed))

    def make(self, mb, mat, nu, nv, rib):
        shell(mb, self.at, nu, nv, self.T, -self.T, mat)
        vein(mb, self.at, [(0.08 + 0.85 * i / 10, 0.5) for i in range(11)], rib * 1.3, rib * 0.2, self.T, flat=0.4,
             rmax=lambda su: 0.3 * self.half_width(su))
        for sgn in (-1, 1):
            for su0 in (0.25, 0.45, 0.65):
                vein(mb, self.at, [(su0 + 0.2 * (q / 6) ** 1.2, 0.5 + sgn * 0.4 * q / 6) for q in range(7)], rib * 0.32, rib * 0.12, self.T)


def wrapper(mb, hc, R, thick, a, el0, el1, az_w, seed, mat, rib=0.0):
    """A leaf wrapped round the head: a patch of the sphere R from its middle, from el0 below up to a waved top edge about el1."""
    d = Vector((cos(a), sin(a), 0.0))
    side = Vector((-d.y, d.x, 0.0))

    def at(su, sv, off):
        r = 2 * sv - 1
        top = el1 - 0.25 * r * r + 0.05 * sin(3.0 * r + seed)
        el = el0 + (top - el0) * su
        az = r * az_w * (1.0 - 0.15 * su)
        return hc + ((d * cos(az) + side * sin(az)) * cos(el) + Z * sin(el)) * (R + off)
    shell(mb, at, 10, 10, thick, 0.0, mat)
    if rib:
        vein(mb, at, [(0.02 + 0.93 * i / 9, 0.5) for i in range(10)], rib * 1.4, rib * 0.3, thick, flat=0.35)
        for sgn in (-1, 1):
            for su0 in (0.15, 0.4, 0.62):
                vein(mb, at, [(su0 + 0.25 * q / 5, 0.5 + sgn * 0.4 * q / 5) for q in range(6)], rib * 0.35, rib * 0.12, thick)


def cabbage(name, rng, r, hz, leaves, length, width, cup, ruffle, crinkle, mats, nu=18, nv=12, stagger=0.0035):
    """mats: outer leaves, inner leaves and wrappers, the head. stagger: each leaf's foot that much above the last's."""
    mb = MB(name)
    hc = Vector((0.0, 0.0, hz))
    # The head: a lumpy ball, three young leaves over its top, five older ones wrapped round it, each further out than the last.
    blob(mb, tuple(hc), r * 0.94, mats[2], [(rand_dir(rng), r * 0.02, 0.6) for _ in range(8)], nu=28, nv=18, squash=(1.0, 1.0, 0.92))
    for j in range(3):
        wrapper(mb, hc, r * (0.972 + 0.02 * j), r * 0.012, tau * j / 3 + rng.uniform(-0.2, 0.2), 0.25, 1.4, 0.95, rng.uniform(0, 9), mats[2])
    for k in range(5):
        wrapper(mb, hc, r * (1.044 + 0.04 * k), r * 0.02, tau * k / 5 + rng.uniform(-0.2, 0.2), -0.6, 0.95, 1.0, rng.uniform(0, 9),
                mats[1] if k % 2 else mats[0], rib=r * 0.035)
    clear = r * 1.224 + 0.003
    # The outer leaves round it on a spiral: the outer ones longest, rising and then arching out and down; the inner ones more upright,
    # cupping the foot of the head.
    for k in range(leaves):
        f = k / (leaves - 1)
        leaf = Leaf(rng, k * 2.39996 + rng.uniform(-0.1, 0.1), r * 0.22, 0.004 + stagger * k, length * (1.0 - 0.25 * f) * rng.uniform(0.92, 1.06),
                    width * (1.0 - 0.2 * f) * rng.uniform(0.92, 1.06), 0.3 + 0.3 * f, 0.2 + 0.45 * f, 0.95 - 0.45 * f, cup * (1.0 + 0.6 * f),
                    ruffle, crinkle, hc, r, clear + 0.006 * (leaves - 1 - k))
        leaf.make(mb, mats[0] if f < 0.45 else mats[1], nu, nv, 0.0065 * length / 0.24)
    # A little heap of earth round the stalk.
    lathe(mb, P("F8_Soil").to(0.0, -0.01).to(0.07, -0.01).to(0.06, 0.008).to(0.03, 0.018).to(0.0, 0.02), 14)
    return mb


# Each cabbage its own seed, chosen among a few so that no two of its leaves happen to lie flat on each other (CAB_SEEDS="a,b,c" to try others).
CAB_SEEDS = [int(x) for x in os.environ.get("CAB_SEEDS", "3,3,5").split(",")]


def cabbage_parts():
    rng = random.Random(CAB_SEEDS[0])
    a = cabbage("CabbageA", rng, 0.105, 0.125, 10, 0.25, 0.14, 0.05, 0.012, 0.0, ("F8_CabbageDark", "F8_Cabbage", "F8_CabbagePale"),
                 stagger=float(os.environ.get("CAB_STAGGER", "0.006")))
    rng = random.Random(CAB_SEEDS[1])
    b = cabbage("CabbageB", rng, 0.085, 0.105, 8, 0.21, 0.12, 0.045, 0.014, 0.0, ("F8_Cabbage", "F8_Cabbage", "F8_CabbagePale"))
    rng = random.Random(CAB_SEEDS[2])
    c = cabbage("CabbageC", rng, 0.1, 0.12, 9, 0.24, 0.14, 0.05, 0.008, 0.006, ("F8_CabbageDark", "F8_CabbageDark", "F8_Cabbage"), nu=20, nv=14)
    return [("CabbageA", a, (0.0, 0.0, 0.0)), ("CabbageB", b, (0.0, 0.0, 0.0)), ("CabbageC", c, (0.0, 0.0, 0.0))]


# ---------------------------------------------------------------- the watering can

def can_parts():
    mb = MB("Can")
    rx, ry, h = 0.1, 0.08, 0.24

    def oval(z, grow=0.0, n=40):
        return [((rx + grow) * cos(tau * i / n), (ry + grow) * sin(tau * i / n), z) for i in range(n)]
    # The body: an oval drum, a rolled foot and top, two swaged ribs round it.
    zs = [(0.0, -0.004), (0.006, 0.0), (0.07, 0.0), (0.074, 0.003), (0.078, 0.0), (0.17, 0.0), (0.174, 0.003), (0.178, 0.0), (h - 0.006, 0.0),
          (h, 0.004), (h + 0.004, 0.006), (h + 0.008, 0.004), (h + 0.006, 0.0)]
    rows = [[mb.v(*p) for p in oval(z, g)] for z, g in zs]
    for r0, r1 in zip(rows, rows[1:]):
        for i in range(40):
            i1 = (i + 1) % 40
            mb.face([r0[i], r0[i1], r1[i1], r1[i]], "K8_Tin", smooth=True)
    c = mb.v(0.0, 0.0, 0.0)
    for i in range(40):
        mb.face([c, rows[0][(i + 1) % 40], rows[0][i]], "K8_Tin")
    # The soldered seam up the back-left of the drum.
    a_s = 2.3
    seam = [((rx + 0.0004) * cos(a_s), (ry + 0.0004) * sin(a_s), z) for z in (0.008, h - 0.008)]
    tube(mb, seam, [(-0.003, -0.0006), (0.003, -0.0006), (0.003, 0.0006), (-0.003, 0.0006)], "K8_Tin", hard=True,
         normals=(cos(a_s) / rx, sin(a_s) / ry, 0.0))
    # The mouth: dark inside, a floor a little down.
    inner = [[mb.v(*p) for p in oval(z, -0.004)] for z in (h + 0.006, h - 0.02)]
    for i in range(40):
        i1 = (i + 1) % 40
        mb.face([rows[-1][i], rows[-1][i1], inner[0][i1], inner[0][i]], "K8_Tin", smooth=True)
        mb.face([inner[0][i], inner[0][i1], inner[1][i1], inner[1][i]], "F8_TinDark", smooth=True)
    ci = mb.v(0.0, 0.0, h - 0.02)
    for i in range(40):
        mb.face([ci, inner[1][i], inner[1][(i + 1) % 40]], "F8_TinDark")
    # A lid over the front half of the mouth, sitting in it; the back half open for filling.
    half = [((rx - 0.006) * cos(pi + pi * i / 20), (ry - 0.006) * sin(pi + pi * i / 20)) for i in range(21)]
    top = [mb.v(x, y, h + 0.01) for x, y in half]
    bot = [mb.v(x, y, h) for x, y in half]
    for i in range(20):
        mb.face([bot[i], bot[i + 1], top[i + 1], top[i]], "K8_Tin", smooth=True)
    mb.face([bot[20], bot[0], top[0], top[20]], "K8_Tin")
    ct, cb = mb.v(0.0, -0.42 * ry, h + 0.01), mb.v(0.0, -0.42 * ry, h)
    for i in range(20):
        mb.face([ct, top[i], top[i + 1]], "K8_Tin")
        mb.face([cb, bot[i + 1], bot[i]], "K8_Tin")
    # The spout from low on the front up and out, the rose on its end.
    sp = bezier((0.0, -ry + 0.012, 0.05), (0.0, -ry - 0.09, 0.1), (0.0, -ry - 0.19, 0.29), 12)
    tube(mb, sp, circle(0.016, 12), "K8_Tin", scale=lambda i, n: (1.0 - 0.5 * i / (n - 1),) * 2)
    axis = (Vector(sp[-1]) - Vector(sp[-2])).normalized()
    mb.push(frame(tuple(Vector(sp[-1]) - axis * 0.005), tuple(axis)))
    lathe(mb, P("K8_Tin").to(0.0, 0.0).to(0.008, 0.0).to(0.03, 0.03).brk().to(0.031, 0.034).brk().m("F8_TinDark").to(0.0, 0.032), 20)
    for k in range(12):
        a = tau * k / 12
        for r in (0.01, 0.02):
            ball(mb, (r * cos(a + r * 30), r * sin(a + r * 30), 0.0335), 0.0018, "F8_TinDark", n=6, rings=4)
    mb.pop()
    # A stay from the body to the spout; the bail over the top from front to back, the handle at the back.
    zs_ = h * 0.72
    k = min(range(12), key=lambda i: abs(sp[i][2] - zs_))
    tube(mb, [(0.0, -ry + 0.002, zs_), (0.0, sp[k][1], zs_)], [(-0.003, -0.0015), (0.003, -0.0015), (0.003, 0.0015), (-0.003, 0.0015)], "K8_Tin",
         hard=True, normals=(0.0, 0.0, 1.0))
    strap = [(-0.002, -0.009), (0.002, -0.009), (0.002, 0.009), (-0.002, 0.009)]
    bail = [(0.0, -(ry - 0.001) + 2 * (ry - 0.001) * i / 16, h + 0.008 + 0.1 * sin(pi * i / 16)) for i in range(17)]
    tube(mb, bail, strap, "K8_Tin", normals=(1.0, 0.0, 0.0))
    back = [(0.0, ry - 0.002 + 0.065 * sin(pi * i / 12) ** 0.8, 0.05 + 0.16 * i / 12) for i in range(13)]
    tube(mb, back, strap, "K8_Tin", normals=(1.0, 0.0, 0.0))
    return [("Can", mb, (0.0, 0.0, 0.0))]


# ---------------------------------------------------------------- the milking stool and the pail

def milking_parts():
    stool, pail, milk = MB("Stool"), MB("Pail"), MB("Milk")
    seat_z = 0.3
    lathe(stool, P("K8_Fence").to(0.0, seat_z - 0.035).to(0.145, seat_z - 0.035).brk().to(0.15, seat_z - 0.03).to(0.15, seat_z - 0.006).to(0.144, seat_z)
          .brk().to(0.0, seat_z + 0.002), 28)
    for k in range(3):
        a = tau * k / 3 + 0.3
        top = (0.08 * cos(a), 0.08 * sin(a), seat_z - 0.02)
        foot = (0.17 * cos(a), 0.17 * sin(a), 0.0042)
        tube(stool, [foot, top], circle(0.017, 10), "K8_Fence", scale=lambda i, n: ((0.8, 1.0)[i],) * 2)
    # The pail: tapered tin, a rolled rim, ears and a wire bail lying down to one side; milk most of the way up.
    px, py = 0.42, -0.06
    prof = P("K8_Tin").to(0.0, 0.0).to(0.1, 0.0).brk().to(0.104, 0.004).to(0.104, 0.012).brk().to(0.102, 0.016).to(0.124, 0.24).brk()
    prof.to(0.129, 0.244).to(0.13, 0.25).to(0.126, 0.253).brk().to(0.121, 0.246).m("F8_TinDark").to(0.1, 0.02).to(0.0, 0.02)
    lathe(pail, prof, 32, px, py, 0.0)
    for s in (-1, 1):
        pail.push(frame((px + s * 0.124, py, 0.215), (s, 0.0, 0.0)))
        lathe(pail, P("K8_Tin").to(0.0, -0.004).to(0.012, -0.004).to(0.012, 0.006).brk().to(0.0, 0.008), 10)
        pail.pop()
    bail = [(px + 0.132 * cos(pi * i / 16), py - 0.06 * sin(pi * i / 16), 0.215 + 0.03 * sin(pi * i / 16)) for i in range(17)]
    tube(pail, bail, circle(0.0028, 6), "F8_TinDark")
    lathe(milk, P("F8_Milk").to(0.0, 0.195).to(0.118, 0.195).brk().to(0.116, 0.188).to(0.0, 0.188), 32, px, py, 0.0)
    return [("Stool", stool, (0.0, 0.0, 0.0)), ("Pail", pail, (0.0, 0.0, 0.0)), ("Milk", milk, (0.0, 0.0, 0.0))]


# ---------------------------------------------------------------- the wood the Tin Woodman chopped, and the fire

def split_log(mb, rng, a, b, r, kind, roll, bands=None, cap=("F8_EndGrain", "F8_EndGrain"), sides=None, cut=0.45):
    """A length of wood from a to b: kind 0 a round, 1 a half, 2 a quarter (lying on a split face when roll is 3/2 pi); furrowed bark round,
    pale on the split faces, its ends chopped across at a slant (up to `cut`). bands: [(t, mat)] along it, the bark up to each t that mat
    (the fire's logs: bark below, charred above)."""
    ax = Vector(b) - Vector(a)
    ln = ax.length
    ax.normalize()
    ref = Z if abs(ax.z) < 0.9 else Vector((1.0, 0.0, 0.0))
    u = (ref - ax * ref.dot(ax)).normalized()
    v = ax.cross(u)
    span = (tau, pi, pi / 2)[kind]
    n = sides or (14, 10, 6)[kind]
    seed = rng.uniform(0, 100)
    sec = [[span * i / n + roll, "F8_Bark"] for i in range(n + (0 if kind == 0 else 1))]
    if kind != 0:
        sec.append([None, "F8_Split"])
        sec[-2][1] = "F8_Split"
    m = len(sec)
    cuts = []
    for _ in range(2):
        al, phi = rng.uniform(0.0, cut), rng.uniform(0, tau)
        cuts.append((tan(al) * cos(phi), tan(al) * sin(phi)))
    bands = bands or [(1.0, None)]
    ts = sorted(set([0.0, 1 / 3, 2 / 3, 1.0] + [t for t, _ in bands]))
    rings = []
    for t in ts:
        swell = 1.0 + 0.03 * noise.noise(Vector((t * ln * 3.0, seed, 0.0)))
        ring = []
        for ang, _ in sec:
            if ang is None:
                x, y = r * 0.04 * noise.noise(Vector((t * 5.0, seed, 1.0))), r * 0.04 * noise.noise(Vector((t * 5.0, seed, 2.0)))
            else:
                rr = r * swell * (1.0 + 0.06 * noise.noise(Vector((cos(ang) * 2, sin(ang) * 2, seed))) + 0.06 * noise.noise(Vector((cos(ang) * 6, sin(ang) * 6, t * ln * 8.0 + seed))))
                x, y = rr * cos(ang), rr * sin(ang)
            along = ln * t + (cuts[0][0] * x + cuts[0][1] * y if t == 0.0 else (cuts[1][0] * x + cuts[1][1] * y if t == 1.0 else 0.0))
            ring.append(mb.v(*(Vector(a) + ax * along + u * x + v * y)))
        rings.append(ring)
    for j in range(len(ts) - 1):
        band = next(bm for bt, bm in bands if bt >= ts[j + 1] - 1e-9)
        for k in range(m):
            k1 = (k + 1) % m
            mat = sec[k][1] if band is None or sec[k][1] != "F8_Bark" else band
            mb.face([rings[j][k], rings[j][k1], rings[j + 1][k1], rings[j + 1][k]], mat, smooth=(mat != "F8_Split"))
    mb.face(rings[0][::-1], cap[0])
    mb.face(rings[-1], cap[1])


def seg_dist(p1, q1, p2, q2):
    """The least distance between the segments p1-q1 and p2-q2."""
    d1, d2, r = q1 - p1, q2 - p2, p1 - p2
    a, e, f = d1.dot(d1), d2.dot(d2), d2.dot(r)
    c, b = d1.dot(r), d1.dot(d2)
    den = a * e - b * b
    s = min(1.0, max(0.0, (b * f - c * e) / den)) if den > 1e-12 else 0.0
    t = (b * s + f) / e
    if t < 0.0:
        t, s = 0.0, min(1.0, max(0.0, -c / a))
    elif t > 1.0:
        t, s = 1.0, min(1.0, max(0.0, (b - c) / a))
    return ((p1 + d1 * s) - (p2 + d2 * t)).length


def pile_parts():
    rng = random.Random(9)
    mb = MB("Pile")
    # Each piece dropped from above onto the ground or the pieces already down, so every one rests on something: most along x, some across.
    PEN = 0.006
    placed = []                          # (segment a, segment b, radius) of each piece's body, for the drop
    pieces = []                          # (middle, half its length, radius, kind)

    def body(c, d, r, kind, z):
        """The piece's body as a capsule: rounds about their axis; halves and quarters, lying on a split face, above it."""
        ax = d.normalized()
        u = (Z - ax * Z.dot(ax)).normalized()
        v = ax.cross(u)
        off = Vector((0.0, 0.0, 0.0)) if kind == 0 else (u * 0.5 * r if kind == 1 else u * 0.42 * r - v * 0.42 * r)
        rad = r if kind == 0 else (0.5 * r if kind == 1 else 0.42 * r)
        cz = Vector((c.x, c.y, z)) + off
        dd = d * max(0.0, 1.0 - (rad + 0.5 * r) / d.length)
        return cz - dd, cz + dd, rad

    def rest(c, d, r, kind):
        floor = r - PEN if kind == 0 else -PEN / 2
        near = [p for p in placed if seg_dist(p[0], p[1], Vector((c.x, c.y, p[0].z)) - d, Vector((c.x, c.y, p[1].z)) + d) < r + p[2] + 0.05]
        z = max([floor] + [max(p[0].z, p[1].z) + p[2] + r + 0.02 for p in near])
        while z > floor:
            pa, pb, rad = body(c, d, r, kind, z - 0.002)
            if any(seg_dist(pa, pb, qa, qb) < rad + qr - PEN for qa, qb, qr in near):
                break
            z -= 0.002
        return max(z, floor)

    for i in range(60):
        across = rng.random() < 0.1
        ang = (pi / 2 if across else 0.0) + rng.uniform(-0.25, 0.25)
        ln = rng.uniform(0.36, 0.52)
        d = Vector((cos(ang) * ln / 2, sin(ang) * ln / 2, rng.uniform(-0.02, 0.02)))
        r = rng.uniform(0.045, 0.065)
        kind = rng.choice((0, 1, 1, 2, 2, 2))
        best = None
        for _ in range(10):
            c = Vector((rng.uniform(-0.7, 0.7), rng.uniform(-0.42, 0.42), 0.0))
            z = rest(c, d, r, kind)
            mound = 0.62 * max(0.0, 1.0 - (c.x / 0.78) ** 2 - (c.y / 0.48) ** 2)
            if best is None or z - mound < best[0]:
                best = (z - mound, c, z)
        _, c, z = best
        pa, pb, rad = body(c, d, r, kind, z)
        placed.append((pa, pb, rad))
        pieces.append((Vector((c.x, c.y, z)), d, r, kind))
    kept = 0
    for i, (cz, d, r, kind) in enumerate(pieces):
        pa, pb, rad = placed[i]
        if not any(seg_dist(pa, pb, qa, qb) < rad + qr - 0.002 for j, (qa, qb, qr) in enumerate(placed) if j != i):
            continue
        roll = (0.0 if kind == 0 else 1.5 * pi) + rng.uniform(-0.12, 0.12)
        split_log(mb, rng, cz - d, cz + d, r, kind, rng.uniform(0, tau) if kind == 0 else roll)
        kept += 1
    top = max(max(p[0].z, p[1].z) + p[2] for p in placed)
    # The chopping block beside it, its top chopped a little aslant; chips round its foot.
    bx, by = 1.15, 0.2
    split_log(mb, rng, Vector((bx, by, -0.01)), Vector((bx, by, 0.32)), 0.2, 0, rng.uniform(0, tau), cap=("F8_Bark", "F8_EndGrain"), sides=22,
              cut=0.06)
    for k in range(16):
        phi = rng.uniform(0, tau)
        a0 = rng.uniform(-0.6, 0.6)
        ln, w = rng.uniform(0.04, 0.09), rng.uniform(0.015, 0.03)
        dvec = Vector((cos(phi + a0), sin(phi + a0), 0.0))
        c = Vector((bx + cos(phi) * 0.2, by + sin(phi) * 0.2, 0.0)) + dvec * (ln * 0.4)
        s = Vector((-dvec.y, dvec.x, 0.0))
        zt = 0.006 + 0.0007 * k
        pts = [c - dvec * ln / 2 - s * w / 2, c + dvec * ln / 2 - s * w / 3, c + dvec * ln / 2 + s * w / 3, c - dvec * ln / 2 + s * w / 2]
        tq = [mb.v(*(p + Vector((0.0, 0.0, zt)))) for p in pts]
        bq = [mb.v(*(p + Vector((0.0, 0.0, zt - 0.009)))) for p in pts]
        mb.face(tq, "F8_Split")
        mb.face(bq[::-1], "F8_Split")
        for i in range(4):
            j = (i + 1) % 4
            mb.face([bq[i], bq[j], tq[j], tq[i]], "F8_Split")
    print("Pile:", kept, "of 60 pieces, top", round(top, 3))
    return [("Pile", mb, (0.0, 0.0, 0.0))]


def fire_parts():
    rng = random.Random(12)
    logs, flames = MB("Logs"), MB("Flames")
    # A bed of ash, ragged at its edge; the logs leaning in together over it, bark at their feet and charred above; a ring of stones.
    lathe(logs, P("F8_Ash").to(0.0, 0.0).to(0.42, 0.0).brk().to(0.4, 0.01).to(0.25, 0.03).to(0.0, 0.035), 36,
          rf=lambda th, z: 1.0 + 0.1 * noise.noise(Vector((cos(th) * 2.5, sin(th) * 2.5, 7.0))))
    for k in range(7):
        a = tau * k / 7 + rng.uniform(-0.15, 0.15)
        foot = Vector((0.36 * cos(a), 0.36 * sin(a), 0.03))
        top = Vector((0.04 * cos(a + 0.4), 0.04 * sin(a + 0.4), 0.5 + rng.uniform(-0.05, 0.05)))
        split_log(logs, rng, foot, top, rng.uniform(0.04, 0.055), 0, rng.uniform(0, tau), bands=[(0.3, None), (1.0, "F8_Char")],
                  cap=("F8_EndGrain", "F8_Char"), sides=14, cut=0.3)
    for k in range(11):
        a = tau * k / 11 + rng.uniform(-0.1, 0.1)
        rs = rng.uniform(0.06, 0.085)
        blob(logs, (0.45 * cos(a), 0.45 * sin(a), rs * 0.2), rs, "F8_Stone", [(rand_dir(rng), rs * 0.2, 0.5) for _ in range(6)], nu=16, nv=10,
             squash=(1.0, 0.8, 0.55), fluff=rs * 0.12)
    # Embers glowing in the ash, none touching the next.
    em = []
    while len(em) < 24:
        r, a = 0.28 * sqrt(rng.random()), rng.uniform(0, tau)
        p, s = Vector((r * cos(a), r * sin(a), 0.035)), rng.uniform(0.018, 0.032)
        if all((p - q).length > (s + t) * 1.15 for q, t in em):
            em.append((p, s))
    for p, s in em:
        blob(logs, tuple(p), s, "F8_Ember", [(rand_dir(rng), 0.006, 0.6) for _ in range(3)], nu=10, nv=6, squash=(1.0, 1.0, 0.55))
    # Tongues of flame: tall twisting teardrops from the middle, smaller ones round them, their feet at different heights.
    for k in range(9):
        big = k < 3
        a = tau * k / 9 + rng.uniform(-0.3, 0.3)
        r0 = 0.05 if big else 0.14
        base = Vector((r0 * cos(a), r0 * sin(a), 0.035 + 0.006 * k))
        hgt = rng.uniform(0.55, 0.75) if big else rng.uniform(0.25, 0.4)
        wid = 0.11 if big else 0.06
        lean = Vector((rng.uniform(-0.05, 0.05), rng.uniform(-0.05, 0.05), 0.0))
        pts, scl = [], []
        for i in range(13):
            t = i / 12
            pts.append(tuple(base + lean * t * t + Vector((0.025 * sin(t * 6 + k), 0.025 * cos(t * 5 + k), hgt * t))))
            scl.append(0.35 + 0.65 * sin(pi / 2 * t / 0.3) if t <= 0.3 else 0.03 + 0.97 * ((1 - t) / 0.7) ** 1.3)
        tube(flames, pts, circle(wid, 12), "F8_Flame", scale=lambda i, n, s=scl: (s[i], s[i]))
    return [("Logs", logs, (0.0, 0.0, 0.0)), ("Flames", flames, (0.0, 0.0, 0.0))]


# ---------------------------------------------------------------- build, look, export

PARTS = {"SM_Cabbage": (cabbage_parts, 0.15), "SM_WateringCan": (can_parts, 0.1), "SM_Milking": (milking_parts, 0.15), "SM_WoodPile": (pile_parts, 0.3),
         "SM_Bonfire": (fire_parts, 0.25)}
SPREAD = {"CabbageA": (-0.6, 0.0), "CabbageB": (0.0, 0.0), "CabbageC": (0.6, 0.0)}       # apart for the sheets only


GRAINED = {"F8_Bark", "F8_Split", "K8_Fence"}


def grain_uv(ob):
    """Wood in metres along each piece's length, so that the weathered grain runs along the wood."""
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
        b.inputs["Roughness"].default_value = 0.35 if name in METAL else (0.15 if name == "F8_Milk" else 0.75)
        b.inputs["Metallic"].default_value = 1.0 if name in METAL else 0.0
        if name in GLOW:
            b.inputs["Emission Color"].default_value = (*LOOK[name], 1)
            b.inputs["Emission Strength"].default_value = GLOW[name]
        out.append(m)
    return out


def build(part):
    B.clean_scene()
    mats = materials()
    obs = []
    for name, mb, at in PARTS[part][0]():
        ob = B.to_object(mb, mats)
        ob.name = ob.data.name = name
        grain_uv(ob)
        obs.append(ob)
        print(f"{part}/{name}: {mb.tris} tris")
    bpy.context.view_layer.update()
    return obs


VIEWS = {"SM_Cabbage": [("row", (0.0, -2.1, 1.2), (0.0, 0.0, 0.1)), ("close", (0.3, -0.6, 0.5), (0.6, 0.0, 0.1)), ("top", (0.0, -0.1, 2.4), (0.0, 0.0, 0.0)),
                        ("low", (-0.45, -0.75, 0.28), (-0.6, 0.0, 0.1))],
         "SM_WateringCan": [("side", (0.85, -0.25, 0.32), (0.0, -0.08, 0.16)), ("q", (0.55, -0.7, 0.55), (0.0, -0.08, 0.16)),
                            ("back", (-0.45, 0.65, 0.6), (0.0, 0.0, 0.18))],
         "SM_Milking": [("q", (0.8, -1.0, 0.7), (0.2, 0.0, 0.15)), ("top", (0.25, -0.35, 1.1), (0.25, 0.0, 0.15))],
         "SM_WoodPile": [("front", (0.3, -3.0, 1.2), (0.3, 0.0, 0.3)), ("q", (2.2, -2.0, 1.4), (0.3, 0.0, 0.25)), ("close", (0.0, -1.1, 0.55), (-0.2, -0.2, 0.25))],
         "SM_Bonfire": [("front", (0.0, -2.0, 0.7), (0.0, 0.0, 0.32)), ("q", (1.3, -1.1, 1.1), (0.0, 0.0, 0.25))]}


def shoot(obs, folder, part):
    folder = os.path.abspath(folder)
    os.makedirs(folder, exist_ok=True)
    for ob in obs:
        if ob.name in SPREAD:
            ob.location = (*SPREAD[ob.name], 0.0)
    bpy.ops.mesh.primitive_plane_add(size=20, location=(0.0, 0.0, -0.001))
    g = bpy.context.object
    gm = bpy.data.materials.new("Ground")
    gm.use_nodes = True
    next(n for n in gm.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (0.4, 0.34, 0.28, 1)
    g.data.materials.append(gm)
    B.sky_world(top=(0.5, 0.5, 0.52), horizon=(0.8, 0.74, 0.66), strength=1.0)
    B.sun(azimuth_deg=210, elevation_deg=40, energy=3.0)
    for tag, eye, target in VIEWS[part]:
        B.camera(eye, target, 50.0)
        bpy.context.scene.camera.data.clip_start = 0.01
        B.render(os.path.join(folder, f"{part}_{tag}.png"), 720, 720, 24)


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
