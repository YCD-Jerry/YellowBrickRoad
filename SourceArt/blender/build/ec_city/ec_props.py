"""What stands in the street at arm's length: the arch over the street's mouth, lamps, benches, tree tubs. Base centre at the origin,
front south. The arch is there to frame the palace at the street's far end as she walks in from the gate."""
from math import pi, tau, cos, sin, exp
from ec_kit import (MB, P, lathe, plan_sweep, rect_plan, cap, wall, wbox, arch, gem, sweep, finial, ribbon, spiral, between, arch_top, frieze, frame_profile, turn)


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


# ---------------------------------------------------------------- Fountains (N-81)

def _tube(mb, path, radii, mat, sides=8, mouth=None):
    """A round bar along a 3D path: gold ribs and the swan-neck nozzles. mouth: the material closing its far end."""
    def unit(v):
        length = (v[0] * v[0] + v[1] * v[1] + v[2] * v[2]) ** 0.5
        return (v[0] / length, v[1] / length, v[2] / length)

    def cross(a_, b_):
        return (a_[1] * b_[2] - a_[2] * b_[1], a_[2] * b_[0] - a_[0] * b_[2], a_[0] * b_[1] - a_[1] * b_[0])

    m = len(path)
    t = unit(tuple(path[1][k] - path[0][k] for k in range(3)))
    nrm = unit(cross((0, 0, 1) if abs(t[2]) < 0.9 else (1, 0, 0), t))
    rows = []
    for i in range(m):
        t = unit(tuple(path[min(i + 1, m - 1)][k] - path[max(i - 1, 0)][k] for k in range(3)))
        d = sum(nrm[k] * t[k] for k in range(3))
        nrm = unit(tuple(nrm[k] - d * t[k] for k in range(3)))
        bin_ = cross(t, nrm)
        rows.append([mb.v(*[path[i][k] + radii[i] * (cos(tau * j / sides) * nrm[k] + sin(tau * j / sides) * bin_[k]) for k in range(3)]) for j in range(sides)])
    for a_, b_ in zip(rows, rows[1:]):
        for j in range(sides):
            j1 = (j + 1) % sides
            mb.face([a_[j], a_[j1], b_[j1], b_[j]], mat, smooth=True)
    if mouth:
        mb.face(list(rows[-1]), mouth)
    return t


def _petal(th, rho, lobes, scallop):
    """The bowls' outline: round lobes between sharp cusps, like a shell, growing from nothing at the stem to full at the rim."""
    return 1.0 + scallop * rho * (2.0 * abs(cos(lobes * th / 2.0)) - 1.0)


def foot_top(s, z):
    return z + 0.05 + s * 0.1 + s * 0.4 + s * 0.12


def _baluster(mb, z, h, s, q):
    """A stone vase of a stem: a moulded foot, a fluted swelling low down, a slim neck, a gold knop. Returns its top and neck radius."""
    n = 96 if q >= 2 else 36
    foot = P("EC_Trim").to(s * 2.0, z).up(0.05 + s * 0.1).brk().ogee(-s * 0.55, s * 0.4, 3).m("EC_Gold").torus(s * 0.06, s * 0.12, 3).to(s * 0.8, foot_top(s, z))
    lathe(mb, foot, n)
    z1 = foot.z
    hb = z + h - z1
    body = P("EC_Trim")
    for i in range(25 if q >= 2 else 11):
        t = i / (24 if q >= 2 else 10)
        body.to(s * (0.72 + 0.62 * exp(-(((t - 0.22) / 0.24) ** 2))), z1 + hb * t)

    def flutes(th, zz):
        t = (zz - z1) / hb
        window = max(0.0, min(1.0, t / 0.04, (0.6 - t) / 0.14))
        return 1.0 + 0.05 * window * (2.0 * abs(cos(6.0 * th)) - 1.0)

    lathe(mb, body, n, rf=flutes if q >= 2 else None)
    neck = s * 0.72
    top = z + h
    knop = P("EC_Gold").to(neck * 1.05, top - 0.34 * s).torus(neck * 0.22, 0.14 * s, 4).m("EC_Trim").to(neck, top - 0.14 * s).ogee(neck * 0.5, 0.14 * s, 3)
    lathe(mb, knop, n)
    return top, neck * 1.5


def _bowl(mb, z, r, s, q, lobes=12, scallop=0.07):
    """A carved shell of a bowl: a curved underside with a gold rib in each cusp, a gold lip, a dished inside for the water.
    The water itself is Chapter 5's. Returns where the next stem stands and the pool (height, narrowest radius, widest radius)."""
    n = 144 if q >= 2 else 72
    depth = 0.24 + r * 0.14
    rim_z = z + depth
    rows = 14 if q >= 2 else 7
    under = P("EC_Trim")
    for i in range(rows + 1):
        rho = i / rows
        under.to(s + (r - s) * rho, z + depth * rho * rho)
    lathe(mb, under, n, rf=lambda th, zz: _petal(th, ((zz - z) / depth) ** 0.5, lobes, scallop))
    lip = 0.05 + r * 0.02
    rim = P("EC_Gold").to(r, rim_z).torus(lip * 0.5, lip * 0.7, 4).m("EC_Trim").to(r - lip * 0.1, rim_z + lip * 0.72).to(r - lip * 1.5, rim_z + lip * 0.6)
    lathe(mb, rim, n, rf=lambda th, zz: _petal(th, 1.0, lobes, scallop))
    # Inside: a dish from the lip down to the floor, always above the underside.
    thick = 0.12 + r * 0.02
    inner_r = r - lip * 1.5
    top_in = rim_z + lip * 0.6
    floor_z = z + thick
    span = top_in - floor_z
    dish = P("EC_Verde")
    for i in range(rows + 1):
        rho = 1.0 - i / rows
        dish.to(inner_r * rho, floor_z + span * rho * rho)
    lathe(mb, dish, n, rf=lambda th, zz: _petal(th, max(0.0, (zz - floor_z) / span) ** 0.5, lobes, scallop))
    level = rim_z - lip * 0.2
    rho = ((level - floor_z) / span) ** 0.5
    pool = (level, inner_r * rho * (1.0 - scallop * rho), inner_r * rho * (1.0 + scallop * rho))
    if q >= 1:
        for k in range(lobes):
            th = (k + 0.5) * tau / lobes
            path, radii = [], []
            for i in range(rows + 1):
                rho = 0.1 + 0.88 * i / rows
                rr = (s + (r - s) * rho) * (1.0 - scallop * rho)
                path.append((rr * cos(th), rr * sin(th), z + depth * rho * rho - 0.004))
                radii.append((0.012 + 0.006 * r) * min(1.0, 0.15 + i / (rows * 0.35)))
            _tube(mb, path, radii, "EC_Gold", 6, mouth="EC_Gold")
    return floor_z, rim_z, pool, depth


def _console(mb, a, neck, z_low, z0, depth, r, s, q):
    """A gold scroll console from the stem to the bowl's underside, in the plane of its radius: a curl at each end, an S between."""
    c0 = 0.06 + 0.035 * r
    c1 = c0 * 0.62
    cu0, cv0 = neck + c0 * 0.7, z_low
    cu1 = s + (r - s) * 0.56
    cv1 = z0 + depth * 0.56 * 0.56 - c1 * 1.05
    k = 14 if q >= 2 else 7
    pts = list(spiral(cu0, cv0, c0 * 0.22, c0, pi / 2 + 1.2 * tau, -1.2, k * 2))
    p0, p3 = (cu0, cv0 + c0), (cu1, cv1 - c1)
    handle = (p3[0] - p0[0]) * 0.5
    for i in range(1, k):
        t = i / k
        mt = 1.0 - t
        pts.append((mt ** 3 * p0[0] + 3 * mt * mt * t * (p0[0] + handle) + 3 * mt * t * t * (p3[0] - handle) + t ** 3 * p3[0],
                    mt ** 3 * p0[1] + 3 * mt * mt * t * p0[1] + 3 * mt * t * t * p3[1] + t ** 3 * p3[1]))
    pts += list(spiral(cu1, cv1, c1, c1 * 0.22, -pi / 2, 1.2, k * 2))
    h = 0.016 + 0.008 * r
    wd = 0.024 + 0.012 * r
    prof = [(-h, -wd * 0.7), (-h, wd * 0.7), (-h * 0.6, wd), (h * 0.6, wd), (h, wd * 0.7), (h, -wd * 0.7), (h * 0.6, -wd), (-h * 0.6, -wd), (-h, -wd * 0.7)]
    mb.push(wall(0.0, 0.0, 0.0, sin(a), -cos(a)))
    sweep(mb, pts, prof, "EC_Gold", closed=False, scale=lambda t: 0.55 + 0.75 * sin(pi * t))
    mb.pop()


def _nozzle(mb, a, radius, z, q, size=1.0):
    """A small gold swan neck on the basin's rim, leaning in towards the stem, ringed in the middle and opening like a trumpet.
    Returns its mouth and the way it points."""
    n = 12 if q >= 2 else 6
    x, y = radius * cos(a), radius * sin(a)
    lathe(mb, P("EC_Gold").to(0.07 * size, 0.0).ovolo(0.015 * size, 0.025 * size, 2).to(0.03 * size, 0.06 * size).to(0.0, 0.06 * size), n, x, y, z)
    length, height = 0.16 * size, 0.24 * size
    ctrl = ((0.0, 0.0), (0.0, height * 0.65), (length * 0.4, height * 0.72), (length, height))
    path, radii = [], []
    steps = 14 if q >= 2 else 6
    for i in range(steps + 1):
        t = i / steps
        mt = 1.0 - t
        inward = 3 * mt * mt * t * ctrl[1][0] + 3 * mt * t * t * ctrl[2][0] + t ** 3 * ctrl[3][0]
        up = 3 * mt * mt * t * ctrl[1][1] + 3 * mt * t * t * ctrl[2][1] + t ** 3 * ctrl[3][1]
        path.append((x - inward * cos(a), y - inward * sin(a), z + 0.04 * size + up))
        ring = max(0.0, 1.0 - abs(t - 0.42) / 0.07)
        flare = max(0.0, (t - 0.72) / 0.28) ** 2
        radii.append((0.024 - 0.009 * t + 0.012 * ring + 0.018 * flare) * size)
    t_end = _tube(mb, path, radii, "EC_Gold", n, mouth="EC_Deep")
    return path[-1], t_end


def fountain(name, r, q=2, tiers=3):
    """A fountain to walk round: a wide basin of pale stone and dark green panels, a fluted stem, shell bowls one over another on gold
    scrolls, an emerald crystal at the top, gold swan necks on the rim. The water is Chapter 5's; here are only the places for it:
    .jets (name, position, direction, kind: spout / arc / spill) and .pools (height, narrowest radius, widest radius)."""
    mb = MB(name)
    mb.jets = []
    mb.pools = []

    def jet(at, way, kind):
        mb.jets.append((f"Jet_{len(mb.jets) + 1:02d}", at, way, kind))

    n = 144 if q >= 2 else 48
    rim_h = 0.62 + r * 0.05
    wall_r = r * 0.9
    inner = wall_r - 0.22 - r * 0.02
    floor_z = 0.2
    outer = P("EC_Trim").to(r, 0.0).up(0.09).brk().to(r - 0.03, 0.13).to(wall_r + 0.14, 0.15).brk().ogee(-0.1, 0.12, 3).m("EC_Gold").torus(0.02, 0.035, 3).to(wall_r, 0.15 + 0.12 + 0.035)
    lathe(mb, outer, n)
    band_low, band_high = outer.z, rim_h - 0.16
    lathe(mb, P("EC_Verde").to(wall_r, band_low).to(wall_r, band_high), n)
    top = P("EC_Gold").to(wall_r, band_high).to(wall_r + 0.015, band_high).torus(0.02, 0.035, 3).m("EC_Trim").ovolo(0.1, 0.09, 3).up(0.035).brk().to(wall_r + 0.09, rim_h).to(inner + 0.03, rim_h).to(inner, rim_h - 0.03).brk().to(inner, floor_z).brk().m("EC_Verde").to(0.0, floor_z)
    lathe(mb, top, n)
    mb.pools.append((rim_h - 0.1, inner, inner))
    # Panels: stone pilasters, and in each bay a gem with a gold scroll to either side.
    count = 12 if r > 2 else 8
    bay = tau * wall_r / count
    mid = (band_low + band_high) / 2
    high = band_high - band_low
    if q >= 1:
        for k in range(count):
            a = tau * k / count
            mb.push(wall(wall_r * cos(a), wall_r * sin(a), 0.0, cos(a), sin(a)))
            gem(mb, 0.0, mid, high * 0.2, high * 0.36, proud=0.05, rim=0.022)
            mb.pop()
            a1 = a + tau * 0.5 / count
            mb.push(wall(wall_r * cos(a1), wall_r * sin(a1), 0.0, cos(a1), sin(a1)))
            wbox(mb, -0.055, 0.055, band_low - 0.005, band_high + 0.005, -0.02, 0.05, "EC_Trim", chamfer=0.012)
            wbox(mb, -0.075, 0.075, band_high - 0.03, band_high, 0.0, 0.07, "EC_Gold")
            wbox(mb, -0.075, 0.075, band_low, band_low + 0.03, 0.0, 0.07, "EC_Gold")
            mb.pop()
            if q >= 2:
                # An inset frame: two gold lines along the curve of the wall, two uprights, a small gem either side of the great one.
                half = (bay * 0.5 - 0.12) / wall_r
                fh = high * 0.5 - 0.05
                rf_ = wall_r + 0.006
                corners = lambda th, zz: (rf_ * cos(th), rf_ * sin(th), zz)
                for zz in (mid - fh, mid + fh):
                    arc_ = [corners(a - half + 2 * half * i / 10, zz) for i in range(11)]
                    _tube(mb, arc_, [0.009] * 11, "EC_Gold", 5, mouth="EC_Gold")
                for th in (a - half, a + half):
                    _tube(mb, [corners(th, mid - fh), corners(th, mid), corners(th, mid + fh)], [0.009] * 3, "EC_Gold", 5, mouth="EC_Gold")
                for side in (-1, 1):
                    a2 = a + side * half * 0.56
                    mb.push(wall(wall_r * cos(a2), wall_r * sin(a2), 0.0, cos(a2), sin(a2)))
                    gem(mb, 0.0, mid, high * 0.08, high * 0.14, proud=0.03, rim=0.012)
                    mb.pop()
    # The stem and the bowls, up to the crystal.
    z = floor_z
    radii = {3: (r * 0.56, r * 0.31), 2: (r * 0.56,)}[tiers]
    stem_h = r * 0.72
    s = min(0.34, 0.2 * r)
    for i, bowl_r in enumerate(radii):
        st = s * (1.0 - 0.3 * i)
        h = stem_h * (1.0 - 0.28 * i)
        z_top, neck = _baluster(mb, z, h, st, q)
        floor_b, rim_b, pool, depth = _bowl(mb, z_top, bowl_r, neck, q)
        mb.pools.append(pool)
        if q >= 1:
            for k in range(4):
                _console(mb, tau * (k + 0.125) / 4, st * 0.8, z_top - h * 0.3, z_top, depth, bowl_r, neck, q)
        # Water falls off every other lobe.
        for k in range(0, 12, 2):
            a = tau * k / 12
            rr = bowl_r * 1.07
            jet((rr * cos(a), rr * sin(a), rim_b), (cos(a) * 0.5, sin(a) * 0.5, -0.866), "spill")
        z = floor_b
    # The crystal, a ring of small mouths at its foot, and the plume from its tip.
    fs = 0.2 + r * 0.05
    z_f = z + fs * 0.1
    lathe(mb, P("EC_Trim").to(fs * 0.6, z).up(fs * 0.1).to(0.0, z_f), 24)
    tip = finial(mb, 0.0, 0.0, z_f, s=fs, n=24 if q >= 2 else 10)
    for k in range(6):
        a = tau * (k + 0.5) / 6
        rr = fs * 0.42
        zz = z_f + fs * 0.08
        path = [(rr * cos(a), rr * sin(a), zz), ((rr + 0.04) * cos(a), (rr + 0.04) * sin(a), zz + 0.015), ((rr + 0.07) * cos(a), (rr + 0.07) * sin(a), zz + 0.05)]
        way = _tube(mb, path, [0.016, 0.014, 0.018], "EC_Gold", 6, mouth="EC_Deep")
        jet(path[-1], way, "arc")
    jet((0.0, 0.0, tip + 0.02), (0.0, 0.0, 1.0), "spout")
    # Swan necks round the rim, arcing in to the stem.
    necks = 8 if r > 2 else 4
    for k in range(necks):
        at, way = _nozzle(mb, tau * (k + 0.25) / necks, wall_r - 0.03, rim_h, q, 1.0 if r > 2 else 0.72)
        jet(at, way, "arc")
    return mb
