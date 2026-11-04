"""What makes a street lived in (ART-150's shopping street): clipped trees in their tubs, gold iron balconies, window boxes, awnings, lanterns and banners.
All of it in wall space where it hangs on a house, so ec_street.house can put it on any front. Leaves are opaque shingles like the game's own trees, each
with its own tone from T_EC_Leaf (8 x 8 cells: rows 0-3 deep cypress, rows 4-7 bright box). No alpha, so they cost nothing to sort."""
import random
from math import pi, tau, cos, sin, sqrt
from ec_kit import MB, P, lathe, wall, wbox, gem, finial
from ec_props import _tube, tree_tub


def _cross(a, b):
    return (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])


def _unit(v):
    d = sqrt(v[0] * v[0] + v[1] * v[1] + v[2] * v[2]) or 1.0
    return (v[0] / d, v[1] / d, v[2] / d)


def leaf(mb, p, n, length, width, rng, deep=True, droop=0.75):
    """One shingle at p, facing n, its tip hanging down and out."""
    down = (0.0, 0.0, -1.0)
    d = sum(a * b for a, b in zip(down, n))
    t = _unit((down[0] - n[0] * d * droop + rng.uniform(-0.4, 0.4), down[1] - n[1] * d * droop + rng.uniform(-0.4, 0.4), down[2] - n[2] * d * droop))
    s = _cross(t, n)
    a, b, lift = length * 0.32, length * 0.68, length * 0.22

    def at(x, y, z):
        return (p[0] + t[0] * x + s[0] * y + n[0] * z, p[1] + t[1] * x + s[1] * y + n[1] * z, p[2] + t[2] * x + s[2] * y + n[2] * z)

    row = rng.randrange(0, 4) if deep else rng.randrange(4, 8)
    col = rng.randrange(0, 8)
    cx, cy = col / 8.0, row / 8.0
    c = 1.0 / 8.0
    uv = [(cx + c * 0.5, cy + c * 0.04), (cx + c * 0.96, cy + c * 0.5), (cx + c * 0.5, cy + c * 0.96), (cx + c * 0.04, cy + c * 0.5)]
    corners = [at(-a, 0.0, -lift * 0.4), at(0.0, width, 0.0), at(b, 0.0, lift), at(0.0, -width, 0.0)]
    # Wound so its face looks along n.
    mb.face([mb.v(*q) for q in corners], "EC_Leaf", uv=uv)


def foliage(mb, surface, normal, count, length, width, rng, deep):
    """Leaves in a sunflower's spiral over a surface given by t 0-1 and an angle."""
    golden = pi * (3.0 - sqrt(5.0))
    for i in range(count):
        t = (i + 0.5) / count
        th = i * golden
        p = surface(t, th)
        n = normal(t, th, p)
        leaf(mb, p, n, length * rng.uniform(0.8, 1.2), width * rng.uniform(0.85, 1.15), rng, deep)


def _core(mb, profile, cz=0.0):
    """The dark mass inside the leaves, so a gap between them is shade, not sky."""
    p = P("EC_Deep")
    for r, z in profile:
        p.to(r, z)
    lathe(mb, p, 12, 0.0, 0.0, cz)


def topiary_cone(name, q=2, height=4.7, radius=0.62):
    """A cypress clipped to a tall flame (ART-150), in a marble tub."""
    mb = tree_tub(name, q=q)
    rng = random.Random(61)
    base = 0.52
    bump = [(rng.uniform(0, tau), rng.uniform(0.03, 0.07), rng.randint(2, 4)) for _ in range(3)]

    def r_at(t, th=0.0):
        body = radius * (1.0 - t) ** 0.72 * min(1.0, (t + 0.03) / 0.1) ** 0.6
        return body * (1.0 + sum(a * sin(n * th + ph + t * 7.0) for ph, a, n in bump))

    def surface(t, th):
        r = r_at(t, th)
        return (r * cos(th), r * sin(th), base + t * height)

    def normal(t, th, p):
        slope = (r_at(max(t - 0.02, 0.0), th) - r_at(min(t + 0.02, 1.0), th)) / (0.04 * height)
        return _unit((cos(th), sin(th), slope))

    count = 1500 if q >= 2 else 420
    foliage(mb, surface, normal, count, 0.3 if q >= 2 else 0.55, 0.085 if q >= 2 else 0.17, rng, True)
    _core(mb, [(r_at(i / 8.0) * 0.86, base + i / 8.0 * height) for i in range(9)] + [(0.0, base + height)])
    return mb


def topiary_ball(name, q=2):
    """Box clipped into two balls on a clear stem, a gold band on it, in the same tub."""
    mb = tree_tub(name, q=q)
    rng = random.Random(29)
    lathe(mb, P("EC_Verde").to(0.05, 0.5).to(0.04, 2.9).to(0.0, 2.9), 8, 0.0, 0.0, 0.0)
    lathe(mb, P("EC_Gold").to(0.075, 1.0).up(0.09).to(0.0, 1.09), 8, 0.0, 0.0, 0.0)
    for cz, r, count in ((1.95, 0.82, 1050), (3.1, 0.54, 520)):
        if q < 2:
            count = count // 4

        def surface(t, th, cz=cz, r=r):
            z = 1.0 - 2.0 * t
            rr = sqrt(max(0.0, 1.0 - z * z))
            k = r * (1.0 + 0.05 * sin(5.0 * th + z * 6.0))
            return (k * rr * cos(th), k * rr * sin(th), cz + k * z)

        def normal(t, th, p, cz=cz):
            return _unit((p[0], p[1], p[2] - cz))

        foliage(mb, surface, normal, count, 0.22 if q >= 2 else 0.42, 0.075 if q >= 2 else 0.14, rng, False)
        fn = [(r * 0.86 * sin(i / 8.0 * pi), cz - r * 0.86 * cos(i / 8.0 * pi)) for i in range(9)]
        _core(mb, fn)
    return mb


# ---------------------------------------------------------------- On a house's front, in wall space (u along, v up, w out)

def balconette(mb, cu, w, sill, q):
    """A shallow balcony under a window: a moulded slab on two corbels, a railing of gold bars that curl at the top."""
    half = w / 2 + 0.26
    out = 0.58
    wbox(mb, cu - half, cu + half, sill - 0.14, sill, 0.0, out, "EC_Trim", chamfer=0.03)
    for side in (-1, 1):
        wbox(mb, cu + side * (half - 0.24) - 0.07, cu + side * (half - 0.24) + 0.07, sill - 0.5, sill - 0.14, 0.0, 0.4, "EC_Trim", chamfer=0.03)
    if q < 1:
        return
    rail = 0.86
    sides = 6 if q >= 2 else 3
    r = 0.016 if q >= 2 else 0.03
    # The front rail and the two returns.
    _tube(mb, [(cu - half + 0.03, sill + rail, 0.02), (cu - half + 0.03, sill + rail, out - 0.04), (cu + half - 0.03, sill + rail, out - 0.04), (cu + half - 0.03, sill + rail, 0.02)], [r * 1.6] * 4, "EC_Gold", sides, mouth="EC_Gold")
    bars = max(5, int(2 * half / 0.15)) if q >= 2 else 4
    for i in range(bars + 1):
        u = cu - half + 0.03 + (2 * half - 0.06) * i / bars
        _tube(mb, [(u, sill, out - 0.04), (u, sill + rail, out - 0.04)], [r, r], "EC_Gold", 4, mouth="EC_Gold")
    if q >= 2:
        # The whiplash in the middle of the rail: two curls and a gem.
        for side in (-1, 1):
            pts = []
            for i in range(14):
                t = i / 13.0
                pts.append((cu + side * (0.04 + 0.34 * t), sill + 0.2 + 0.46 * sin(t * pi * 0.9), out - 0.02))
            _tube(mb, pts, [r * 1.25] * len(pts), "EC_Gold", 5, mouth="EC_Gold")
        gem(mb, cu, sill + 0.42, 0.05, 0.1, w0=out - 0.02, proud=0.03, rim=0.012)


def window_box(mb, cu, w, sill, q):
    """A marble box on the sill with a low hedge of leaves in it."""
    half = w / 2 + 0.06
    wbox(mb, cu - half, cu + half, sill + 0.0, sill + 0.28, 0.14, 0.5, "EC_Trim", chamfer=0.03)
    wbox(mb, cu - half + 0.05, cu + half - 0.05, sill + 0.28, sill + 0.34, 0.18, 0.46, "EC_Deep")
    if q >= 1:
        rng = random.Random(int(cu * 37 + sill * 91))
        count = int(w * (60 if q >= 2 else 18))
        for i in range(count):
            u = cu + rng.uniform(-half + 0.05, half - 0.05)
            ww = rng.uniform(0.2, 0.46)
            vv = sill + 0.34 + rng.uniform(0.0, 0.2)
            n = _unit((rng.uniform(-0.5, 0.5), rng.uniform(0.2, 1.0), rng.uniform(0.3, 1.0)))
            # n is (u, v, w) here, in the wall's own space.
            leaf(mb, (u, vv, ww), (n[0], n[2], n[1]), 0.2 if q >= 2 else 0.34, 0.06 if q >= 2 else 0.11, rng, False, droop=0.4)


def awning_over(mb, u0, u1, v_top, depth, drop, q, stripes=8):
    """Striped canvas over a ground-floor bay, scalloped along its edge, on two gold arms. Hung from v_top."""
    w = (u1 - u0) / stripes
    for i in range(stripes):
        a, b = u0 + w * i, u0 + w * (i + 1)
        mat = "EC_Trim" if i % 2 == 0 else "EC_Jade"
        mb.face([mb.v(a, v_top - drop, depth), mb.v(b, v_top - drop, depth), mb.v(b, v_top, 0.02), mb.v(a, v_top, 0.02)], mat)
        mb.face([mb.v(a, v_top, 0.02), mb.v(b, v_top, 0.02), mb.v(b, v_top - drop, depth), mb.v(a, v_top - drop, depth)], mat)
        pts = [(a + (b - a) * t / 6, v_top - drop - 0.13 * sin(t / 6 * pi)) for t in range(7)]
        low = [mb.v(p[0], p[1], depth) for p in pts]
        high = [mb.v(p[0], v_top - drop, depth) for p in pts]
        for k in range(6):
            mb.face([low[k], low[k + 1], high[k + 1], high[k]], mat)
            mb.face([high[k], high[k + 1], low[k + 1], low[k]], mat)
    if q >= 1:
        _tube(mb, [(u0 + 0.02, v_top - drop, depth + 0.01), (u1 - 0.02, v_top - drop, depth + 0.01)], [0.018, 0.018], "EC_Gold", 5, mouth="EC_Gold")
        for u in (u0 + 0.06, u1 - 0.06):
            _tube(mb, [(u, v_top - drop * 0.1, 0.0), (u, v_top - drop, depth)], [0.015, 0.015], "EC_Gold", 4, mouth="EC_Gold")


def wall_lantern(mb, u, v, q):
    """A gold swan-neck arm from the wall and an emerald lantern hanging from it."""
    reach = 0.5
    arm = [(u, v, 0.0), (u, v + 0.14, reach * 0.4), (u, v + 0.12, reach * 0.85), (u, v - 0.02, reach)]
    _tube(mb, arm, [0.022, 0.018, 0.016, 0.014], "EC_Gold", 5 if q >= 2 else 3, mouth="EC_Gold")
    if q < 1:
        return
    n = 10 if q >= 2 else 6
    prof = P("EC_Gold").to(0.015, -0.02).to(0.075, -0.09).brk().m("EC_Emerald").to(0.1, -0.2).to(0.1, -0.36).to(0.07, -0.44).brk().m("EC_Gold").to(0.085, -0.46).to(0.02, -0.54).to(0.0, -0.58)
    mb.push(lambda x, y, z: (u + x, v + z, reach + y))
    lathe(mb, prof, n, 0.0, 0.0, 0.0)
    mb.pop()


def banner(mb, u, v_top, length, q):
    """A long green banner with a gold edge and an emerald, on a short gold pole, standing out from a pilaster."""
    width = 0.5
    out = 0.32
    _tube(mb, [(u, v_top, 0.0), (u, v_top, out + 0.5)], [0.025, 0.02], "EC_Gold", 5, mouth="EC_Gold")
    lathe_at = lambda x, y, z: (u + y * 0.0 + x * 0.0, v_top, out + 0.5)
    # The cloth hangs in a plane square to the wall, a little swag in it, cut to a point.
    rows = 10 if q >= 2 else 3
    for i in range(rows):
        t0, t1 = i / rows, (i + 1) / rows
        for k in range(2):
            a0 = 0.02 + width * (k / 2.0)
            a1 = 0.02 + width * ((k + 1) / 2.0)

            def corner(a, t):
                shrink = 1.0 if t < 0.84 else (1.0 - t) / 0.16
                mid = 0.02 + width / 2
                a_ = mid + (a - mid) * shrink
                v = v_top - 0.03 - length * t
                return (u + 0.012 * sin(t * 9.0 + a * 4.0), v, a_ + 0.0)

            q0, q1, q2, q3 = corner(a0, t0), corner(a1, t0), corner(a1, t1), corner(a0, t1)
            mb.face([mb.v(*q0), mb.v(*q1), mb.v(*q2), mb.v(*q3)], "EC_Jade")
            mb.face([mb.v(*q3), mb.v(*q2), mb.v(*q1), mb.v(*q0)], "EC_Jade")
    if q >= 1:
        for a in (0.05, 0.02 + width - 0.03):
            path = [(u, v_top - 0.03 - length * i / 8.0 * 0.84, a) for i in range(9)]
            _tube(mb, path, [0.012] * 9, "EC_Gold", 3, mouth="EC_Gold")
        for side in (-1, 1):
            mb.push(wall(u + side * 0.024, 0.0, 0.0, side, 0.0) if False else (lambda x, y, z, side=side: (u + side * (0.018 + z), v_top + y - length * 0.42, 0.02 + width / 2 - side * x)))
            gem(mb, 0.0, 0.0, 0.11, 0.2, proud=0.04, rim=0.02)
            mb.pop()
