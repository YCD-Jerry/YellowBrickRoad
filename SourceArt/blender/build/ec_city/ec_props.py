"""What stands in the street at arm's length: the arch over the street's mouth, lamps, benches, tree tubs. Base centre at the origin,
front south. The arch is there to frame the palace at the street's far end as she walks in from the gate."""
from math import pi, tau, cos, sin
from ec_kit import (MB, P, lathe, plan_sweep, rect_plan, cap, wall, wbox, arch, gem, sweep, finial, ribbon, spiral, between, arch_top, frieze, frame_profile)


def street_arch(name, q=2):
    """Clear 7 m wide, 8.6 m to the crown, piers 1.4 wide, top 11.5 m with its finials. Solid piers (OzProps6City)."""
    mb = MB(name)
    half, pier, depth = 3.5, 1.4, 1.5
    spring, apex, top = 5.8, 8.6, 10.2
    outer = half + pier
    n = 18 if q >= 2 else 9
    hole = arch(half * 2, 0.0, spring, apex, "keel", n=n)
    for ny, y in ((-1.0, -depth / 2), (1.0, depth / 2)):
        mb.push(wall(0.0, y, 0.0, 0.0, ny))
        between(mb, -outer, outer, arch_top(hole, 0.0, -outer, outer), [(-outer, top), (outer, top)], "EC_Marble")
        for side in (-1, 1):
            a, b = sorted((side * outer, side * half))
            wbox(mb, a - (0.12 if side < 0 else 0.0), b + (0.12 if side > 0 else 0.0), 0.0, 1.0, 0.0, 0.14, "EC_Trim", chamfer=0.03)
            c = (a + b) / 2
            for v0, v1 in ((1.3, spring - 0.3),):
                edge = [(a + 0.2, v0), (b - 0.2, v0), (b - 0.2, v1), (a + 0.2, v1)]
                dense = [(edge[i][0] + (edge[(i + 1) % 4][0] - edge[i][0]) * t / 5, edge[i][1] + (edge[(i + 1) % 4][1] - edge[i][1]) * t / 5) for i in range(4) for t in range(5)]
                sweep(mb, dense, [(-0.05, 0.0), (-0.03, 0.06), (0.0, 0.06), (0.03, 0.0)], "EC_Trim", smooth=False)
                gem(mb, c, (v0 + v1) / 2 + 0.7, 0.26, 0.5, proud=0.1, rim=0.05)
                gem(mb, c, (v0 + v1) / 2 - 0.8, 0.16, 0.3, proud=0.08, rim=0.03)
            # The lantern on a bracket, each side of the arch, on the street's side only.
        sweep(mb, hole[1:], frame_profile(0.42, 0.22, q), "EC_Trim", closed=False)
        sweep(mb, hole[1:], [(0.42, 0.22), (0.42, 0.28), (0.5, 0.28), (0.56, 0.0)], "EC_Gold", closed=False, smooth=False)
        gem(mb, 0.0, apex + 0.72, 0.42, 0.68, proud=0.2, rim=0.09)
        if q >= 1:
            for side in (-1, 1):
                pts = [(side * (0.65 + 3.2 * t), apex + 0.6 - 1.7 * t ** 1.6) for t in [i / 12 for i in range(13)]]
                pts += spiral(pts[-1][0] - side * 0.14, pts[-1][1] + 0.02, 0.14, 0.03, 0.0 if side > 0 else pi, side * 1.2, 8)[1:]
                ribbon(mb, pts, 0.09, 0.05)
                if q >= 2:
                    for t0 in (0.3, 0.55, 0.8):
                        x0, y0 = side * (0.65 + 3.2 * t0), apex + 0.6 - 1.7 * t0 ** 1.6
                        leaf = [(x0 + side * 0.24 * s, y0 + 0.36 * sin(s * pi * 0.55)) for s in [i / 6 for i in range(7)]]
                        ribbon(mb, leaf, 0.06, 0.03)
        frieze(mb, -outer, outer, top - 1.0, top - 0.46, q)
        mb.pop()
    # The soffit under the arch, its ends.
    n_pts = len(hole)
    fr = [mb.v(p[0], -depth / 2, p[1]) for p in hole]
    bk = [mb.v(p[0], depth / 2, p[1]) for p in hole]
    for i in range(1, n_pts):
        j = (i + 1) % n_pts
        mb.face([fr[i], bk[i], bk[j], fr[j]], "EC_Marble")
    for side in (-1, 1):
        mb.push(wall(side * outer, 0.0, 0.0, side * 1.0, 0.0))
        wbox(mb, -depth / 2, depth / 2, 0.0, top, -0.02, 0.0, "EC_Marble")
        mb.pop()
    plan = rect_plan(-outer, -depth / 2, outer, depth / 2)
    plan_sweep(mb, plan, P("EC_Trim").to(0.0, -0.04).cornice(0.32, 0.5), top)
    cap(mb, rect_plan(-outer - 0.32, -depth / 2 - 0.32, outer + 0.32, depth / 2 + 0.32), top + 0.45, "EC_Trim")
    for x in (-outer + pier / 2, outer - pier / 2):
        lathe(mb, P("EC_Trim").to(0.34, 0).up(0.3).brk().ovolo(0.08, 0.1, 3).to(0.0, 0.46), 8, x, 0.0, top + 0.45)
        finial(mb, x, 0.0, top + 0.86, s=0.6, n=10)
    finial(mb, 0.0, 0.0, top + 0.45, s=0.9, n=10)
    return mb


def street_lamp(name, q=2):
    """A fluted green marble post, gold collars, a cage of gold round an emerald lantern, a small finial. 3.6 m, solid post."""
    mb = MB(name)
    p = P("EC_Trim").to(0.2, 0).up(0.16).brk().ogee(-0.07, 0.1, 3).m("EC_Gold").torus(0.03, 0.05, 3).m("EC_Marble")
    p.to(0.095, 0.5).to(0.075, 2.35).brk().m("EC_Gold").torus(0.03, 0.05, 3).m("EC_Trim").to(0.075, 2.5).brk().ogee(0.05, 0.08, 3)
    flutes = (lambda th, z: 1.0 + 0.09 * cos(8 * th) if 0.55 < z < 2.3 else 1.0) if q >= 2 else None
    lathe(mb, p, 24 if q >= 2 else 8, rf=flutes)
    z = 2.63
    # The lantern: emerald body, four gold ribs, a pointed gold roof.
    fn = lambda t: (0.14 + 0.16 * sin(t * pi) ** 0.7, z + 0.62 * t)
    lathe(mb, P("EC_Emerald").to(*fn(0.0)).curve(fn, 10 if q >= 2 else 5), 16 if q >= 2 else 8, flat=q < 2)
    for k in range(6 if q >= 2 else 4):
        th = tau * k / (6 if q >= 2 else 4)
        pts = [fn(i / 8) for i in range(9)]
        rows = [(mb.v((r + 0.02) * cos(th - 0.09), (r + 0.02) * sin(th - 0.09), zz), mb.v((r + 0.02) * cos(th + 0.09), (r + 0.02) * sin(th + 0.09), zz)) for r, zz in pts]
        for a, b in zip(rows, rows[1:]):
            mb.face([a[0], a[1], b[1], b[0]], "EC_Gold")
    roof = P("EC_Gold").to(0.2, 0).up(0.03).brk().to(0.03, 0.22).to(0.0, 0.26)
    lathe(mb, roof, 16 if q >= 2 else 8, 0, 0, z + 0.6)
    finial(mb, 0.0, 0.0, z + 0.82, s=0.13, n=6, gem=False)
    return mb


def bench(name, q=2):
    """A marble bench 1.8 long on two carved ends, a thin gold line along its seat."""
    mb = MB(name)
    w, d, h = 1.8, 0.5, 0.48
    plan_sweep(mb, rect_plan(-w / 2, -d / 2, w / 2, d / 2), P("EC_Marble").to(0.0, h - 0.1).up(0.03, 0.03).brk().up(0.04).brk().m("EC_Gold").up(0.012).brk().m("EC_Marble").up(0.02, -0.03).to(0.0, h))
    cap(mb, rect_plan(-w / 2, -d / 2, w / 2, d / 2), h, "EC_Marble")
    for side in (-1, 1):
        x = side * (w / 2 - 0.2)
        plan_sweep(mb, rect_plan(x - 0.14, -d / 2 + 0.05, x + 0.14, d / 2 - 0.05), P("EC_Trim").to(0.05, 0.0).up(0.05).brk().to(-0.02, 0.1).to(-0.02, h - 0.1))
        mb.push(wall(x, -d / 2 + 0.06, 0.0, 0.0, -1.0))
        gem(mb, 0.0, 0.22, 0.05, 0.09, proud=0.03, rim=0.012)
        mb.pop()
    return mb


def tree_tub(name, q=2):
    """A round marble tub for the street's trees, gold at the lip; 1.1 wide, 0.55 tall."""
    mb = MB(name)
    p = P("EC_Marble").to(0.4, 0).ovolo(0.06, 0.05, 3).to(0.48, 0.42).brk().m("EC_Gold").torus(0.03, 0.06, 3).m("EC_Trim").to(0.55, 0.52).to(0.53, 0.55).to(0.42, 0.55).brk().m("EC_Deep").to(0.42, 0.5).to(0.0, 0.5)
    lathe(mb, p, 32 if q >= 2 else 12)
    if q >= 2:
        for k in range(8):
            a = tau * k / 8
            mb.push(wall(0.46 * cos(a), 0.46 * sin(a), 0.0, cos(a), sin(a)))
            gem(mb, 0.0, 0.24, 0.05, 0.1, proud=0.03, rim=0.012)
            mb.pop()
    return mb
