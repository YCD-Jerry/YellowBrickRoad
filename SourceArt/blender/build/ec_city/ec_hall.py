"""Inside the palace (book XI): the great hall, 'a big room with a green carpet and lovely green furniture set with emeralds', and the guest room, 'a sweet little room' with its bed,
its tiny perfume fountain, flowers in the window, a shelf of green books and a wardrobe full of green gowns. Kit x, y = Unity x, z. The old boxes stay as colliders. Faces not made by
the wall-space helpers go through _toward, which winds them to look at a given point, so nothing here can be drawn inside out."""
from math import pi, tau, sin, cos, sqrt
from ec_kit import MB, P, lathe, wall, wbox, arch, arch_top, between, sweep, gem, ribbon, spiral, frieze, finial, rect_plan, plan_sweep, cap, opening, frame_profile, ccw, tracery
from ec_props import _tube
from ec_dress import topiary_ball

FLOOR = 0.14
HX, Y0, Y1 = 9.7, 72.34, 91.4           # the hall's inside
COLS = (76.0, 82.0, 88.0)               # the columns' places along it, at x +-6
NAVE = 6.0
BEAM0, BEAM1 = 5.5, 6.3                 # the beam on the columns and round the walls, from the floor
CROWN = 11.3
DADO = 1.05
EDGES = (Y0, 74.6, 79.4, 85.4, Y1)      # bays along the side walls; the west door is in the second


def _toward(mb, pts, mat, at, uv=None, smooth=False):
    """A face that looks at a point, whichever way its corners were listed."""
    n = [0.0, 0.0, 0.0]
    for a, b in zip(pts, pts[1:] + pts[:1]):
        n[0] += a[1] * b[2] - a[2] * b[1]
        n[1] += a[2] * b[0] - a[0] * b[2]
        n[2] += a[0] * b[1] - a[1] * b[0]
    c = [sum(p[k] for p in pts) / len(pts) for k in range(3)]
    keep = n[0] * (at[0] - c[0]) + n[1] * (at[1] - c[1]) + n[2] * (at[2] - c[2]) > 0
    order = list(pts) if keep else list(reversed(pts))
    if uv is not None and not keep:
        uv = list(reversed(uv))
    mb.face([mb.v(*p) for p in order], mat, smooth=smooth, uv=uv)


def _box(mb, x0, x1, y0, y1, z0, z1, mat, bottom=True):
    """A plain box, all faces outward."""
    c = ((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2)
    away = lambda p: (2 * p[0] - c[0], 2 * p[1] - c[1], 2 * p[2] - c[2])
    faces = [
        [(x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)],
        [(x0, y0, z0), (x1, y0, z0), (x1, y0, z1), (x0, y0, z1)],
        [(x0, y1, z0), (x1, y1, z0), (x1, y1, z1), (x0, y1, z1)],
        [(x0, y0, z0), (x0, y1, z0), (x0, y1, z1), (x0, y0, z1)],
        [(x1, y0, z0), (x1, y1, z0), (x1, y1, z1), (x1, y0, z1)],
    ]
    if bottom:
        faces.append([(x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0)])
    for f in faces:
        m = [sum(p[k] for p in f) / 4 for k in range(3)]
        _toward(mb, f, mat, away(m))


def _frame_on(mb, o, uvec, vvec, nvec):
    """Pushes a wall space with its origin at o and these axes (u x v = n)."""
    mb.push(lambda u, v, w: (o[0] + u * uvec[0] + v * vvec[0] + w * nvec[0], o[1] + u * uvec[1] + v * vvec[1] + w * nvec[1], o[2] + u * uvec[2] + v * vvec[2] + w * nvec[2]))


def _nave_z(x):
    """The nave vault's height over the floor at x: a low round arch on the beams."""
    t = min(1.0, abs(x) / NAVE)
    return BEAM1 + (CROWN - BEAM1) * sqrt(max(0.0, 1.0 - t * t))


def _nave_outline(n=24):
    return [(NAVE - 2 * NAVE * i / n, _nave_z(NAVE - 2 * NAVE * i / n)) for i in range(n + 1)]


def _bay_window(mb, u0, u1, v0, v1, q, lights=1, widest=3.4):
    """A wall's bay with a tall arched light in it, gold round it, a gem at its head."""
    cu = (u0 + u1) / 2
    width = min(u1 - u0 - 1.1, widest)
    top = v1 - 0.28
    sill, spring = v0 + 0.25, top - width * 0.62
    hole = arch(width, sill, spring, top, "lancet", n=10, cu=cu)
    opening(mb, u0, u1, v0, v1, hole, 0.28, "EC_Jade", "EC_Verde", glass=None)
    tile = 6.0
    mb.face([mb.v(p[0], p[1], -0.28) for p in hole], "EC_Mosaic", uv=[(p[0] / tile + 0.31, p[1] / tile) for p in hole])
    sweep(mb, hole, [(0.0, 0.0), (0.0, 0.08), (0.1, 0.13), (0.2, 0.13), (0.26, 0.0)], "EC_Trim", smooth=False)
    sweep(mb, hole, [(0.27, 0.0), (0.27, 0.05), (0.31, 0.05), (0.31, 0.0)], "EC_Gold", smooth=False)
    long_ = min(0.86, (top - sill) * 0.27)
    gem(mb, cu, max((sill + spring) / 2 + 0.2, sill + long_ + 0.12), 0.3 * long_ / 0.86, long_, w0=-0.28, proud=0.2, rim=0.07)
    tall = v1 - v0 > 3.0
    bar_top = top - width * 0.7 if tall else spring + 0.5
    if q >= 1:
        for s_ in (-1, 1):
            sweep(mb, [(cu + s_ * width * 0.28, sill), (cu + s_ * width * 0.28, (sill + bar_top) / 2), (cu + s_ * width * 0.28, bar_top)], [(-0.016, -0.28), (-0.01, -0.22), (0.01, -0.22), (0.016, -0.28)], "EC_Gold", closed=False, smooth=False)
        for vv in (v0 + 0.8, (v0 + v1) / 2, v1 - 1.1) if tall else (v0 + 0.6, v1 - 0.85):
            for s_ in (-1, 1):
                gem(mb, cu + s_ * (width / 2 + 0.55), vv, 0.08, 0.16, proud=0.06, rim=0.02) if (u1 - u0 - width) / 2 > 0.75 else None


def _dado(mb, u0, u1, q):
    wbox(mb, u0, u1, 0.0, DADO, 0.0, 0.07, "EC_Verde", bottom=False, chamfer=0.02)
    wbox(mb, u0, u1, 0.0, 0.16, 0.07, 0.11, "EC_Trim", bottom=False, chamfer=0.015)
    wbox(mb, u0, u1, DADO, DADO + 0.06, 0.0, 0.13, "EC_Gold", bottom=False, chamfer=0.02)
    if q >= 1:
        pitch = 0.62
        count = max(1, int((u1 - u0 - 0.3) / pitch))
        for k in range(count):
            gem(mb, u0 + (u1 - u0) * (k + 0.5) / count, DADO * 0.55, 0.08, 0.13, w0=0.07, proud=0.05, rim=0.02)


def _pilaster(mb, u, q, half=0.34):
    wbox(mb, u - half - 0.05, u + half + 0.05, 0.0, 0.7, 0.0, 0.34, "EC_Trim", bottom=False, chamfer=0.05)
    wbox(mb, u - half, u + half, 0.7, BEAM0 - 0.52, 0.0, 0.26, "EC_Verde", bottom=False, chamfer=0.03)
    wbox(mb, u - half, u + half, BEAM0 - 0.52, BEAM0 - 0.46, 0.0, 0.3, "EC_Gold", bottom=False, chamfer=0.015)
    wbox(mb, u - half - 0.05, u + half + 0.05, BEAM0 - 0.46, BEAM0, 0.0, 0.36, "EC_Trim", bottom=False, chamfer=0.07)
    for vv, rh in ((1.4, 0.26), (2.9, 0.46), (4.3, 0.26)):
        gem(mb, u, vv, 0.12, rh, w0=0.26, proud=0.08, rim=0.03)


def _beam_face(mb, u0, u1, q):
    """The beam's face, on the walls and over the columns: a trim, a frieze of gems, a cornice."""
    wbox(mb, u0, u1, BEAM0, BEAM1, 0.0, 0.16, "EC_Trim", bottom=True, chamfer=0.03)
    frieze(mb, u0, u1, BEAM0 + 0.16, BEAM1 - 0.14, q, w0=0.16)
    wbox(mb, u0, u1, BEAM1 - 0.1, BEAM1, 0.16, 0.34, "EC_Trim", chamfer=0.04)


def _side_wall(mb, sign, q):
    cy = (Y0 + Y1) / 2
    mb.push(wall(sign * HX, cy, FLOOR, -float(sign), 0.0))
    # u runs along +y on the west wall, -y on the east: a bay's edges from y.
    for k, (a, b) in enumerate(zip(EDGES, EDGES[1:])):
        u0, u1 = sorted(((a - cy) * sign * -1.0, (b - cy) * sign * -1.0))
        if k == 1 and sign < 0:
            # The door to the guest room, 2 wide and 2.26 high, with a light over it.
            cu = (u0 + u1) / 2
            door_h = 2.26
            d0, d1 = cu - 1.0, cu + 1.0
            # The wall stops under the door's frame, or its ends lie in the frame's own plane.
            wbox(mb, u0, d0 - 0.01, 0.0, 3.1, 0.0, 0.002, "EC_Jade", bottom=False)
            wbox(mb, d1 + 0.01, u1, 0.0, 3.1, 0.0, 0.002, "EC_Jade", bottom=False)
            wbox(mb, d0 - 0.01, d1 + 0.01, door_h, 3.1, 0.0, 0.002, "EC_Jade", bottom=False)
            _dado(mb, u0, d0 - 0.3, q)
            _dado(mb, d1 + 0.3, u1, q)
            frame = [(d1, 0.0), (d1, door_h * 0.5), (d1, door_h), (cu, door_h), (d0, door_h), (d0, door_h * 0.5), (d0, 0.0)]
            sweep(mb, frame, [(0.0, 0.0), (0.0, 0.12), (0.12, 0.18), (0.24, 0.0)], "EC_Trim", closed=False, smooth=False)
            sweep(mb, frame, [(0.25, 0.0), (0.25, 0.06), (0.3, 0.06), (0.3, 0.0)], "EC_Gold", closed=False, smooth=False)
            wbox(mb, d0 - 0.36, d1 + 0.36, door_h + 0.24, door_h + 0.42, 0.0, 0.26, "EC_Trim", chamfer=0.05)
            gem(mb, cu, door_h + 0.33, 0.14, 0.14, w0=0.26, proud=0.07, rim=0.03)
            for f in ([(d0, 0.0, -0.6), (d0, door_h, -0.6), (d0, door_h, 0.0), (d0, 0.0, 0.0)],
                      [(d1, 0.0, -0.6), (d1, door_h, -0.6), (d1, door_h, 0.0), (d1, 0.0, 0.0)],
                      [(d0, door_h, -0.6), (d1, door_h, -0.6), (d1, door_h, 0.0), (d0, door_h, 0.0)]):
                mids = (cu, door_h * 0.5, -0.3)
                n = (f[1][0] - f[0][0], f[1][1] - f[0][1], f[1][2] - f[0][2]), (f[2][0] - f[1][0], f[2][1] - f[1][1], f[2][2] - f[1][2])
                nv = (n[0][1] * n[1][2] - n[0][2] * n[1][1], n[0][2] * n[1][0] - n[0][0] * n[1][2], n[0][0] * n[1][1] - n[0][1] * n[1][0])
                cf = (sum(p[0] for p in f) / 4, sum(p[1] for p in f) / 4, sum(p[2] for p in f) / 4)
                ok = nv[0] * (mids[0] - cf[0]) + nv[1] * (mids[1] - cf[1]) + nv[2] * (mids[2] - cf[2]) > 0
                order = f if ok else list(reversed(f))
                mb.face([mb.v(*p) for p in order], "EC_Verde")
            _bay_window(mb, u0, u1, 3.1, BEAM0, q, widest=2.2)
        else:
            _dado(mb, u0, u1, q)
            _bay_window(mb, u0, u1, DADO + 0.03, BEAM0, q)
    half = (Y1 - Y0) / 2
    for y in EDGES[1:-1]:
        _pilaster(mb, (y - cy) * sign * -1.0, q)
    _beam_face(mb, -half, half, q)
    mb.pop()


def _end_wall(mb, y, ny, hole, q):
    """A wall across the hall's end, with its door through it, up to the vault."""
    mb.push(wall(0.0, y, FLOOR, 0.0, ny))
    outline = _nave_outline()
    # Rising in u.
    top = [(-HX, BEAM1), (-NAVE - 1e-3, BEAM1)] + list(reversed(outline)) + [(NAVE + 1e-3, BEAM1), (HX, BEAM1)]
    bottom = arch_top(hole, floor=0.0, x0=-HX, x1=HX)
    between(mb, -HX, HX, bottom, top, "EC_Jade")
    path = hole[1:] + [hole[0]]
    sweep(mb, path, [(0.0, 0.0), (0.0, 0.16), (0.14, 0.24), (0.32, 0.24), (0.42, 0.0)], "EC_Trim", closed=False, smooth=False)
    sweep(mb, path, [(0.43, 0.0), (0.43, 0.08), (0.5, 0.08), (0.5, 0.0)], "EC_Gold", closed=False, smooth=False)
    for a, b in ((-HX, -NAVE), (NAVE, HX)):
        _beam_face(mb, a, b, q)
    door_half = max(abs(p[0]) for p in hole)
    for s_ in (-1, 1):
        a, b = sorted((s_ * (door_half + 0.62), s_ * NAVE))
        if b - a > 0.3:
            _dado(mb, a, b, q)
            cu = (a + b) / 2
            _gold = [(a + 0.25, DADO + 0.3), (b - 0.25, DADO + 0.3), (b - 0.25, BEAM0 - 0.3), (a + 0.25, BEAM0 - 0.3)]
            dense = []
            for i in range(4):
                p0, p1 = _gold[i], _gold[(i + 1) % 4]
                dense += [(p0[0] + (p1[0] - p0[0]) * t / 3, p0[1] + (p1[1] - p0[1]) * t / 3) for t in range(3)]
            sweep(mb, dense, [(-0.035, 0.0), (-0.02, 0.05), (0.02, 0.05), (0.035, 0.0)], "EC_Gold", smooth=False)
            gem(mb, cu, (DADO + BEAM0) / 2, 0.24, 0.72, proud=0.16, rim=0.06)
        a, b = sorted((s_ * (NAVE + 0.34), s_ * HX))
        _dado(mb, a, b, q)
        gem(mb, (a + b) / 2, 3.2, 0.26, 0.8, proud=0.16, rim=0.06)
    # A rose under the vault, over the door.
    apex = max(p[1] for p in hole)
    if q >= 1 and CROWN - apex > 2.0:
        cv = (apex + CROWN) / 2 + 0.25
        rr = (CROWN - apex) / 2 - 0.3
        rim = [(rr * cos(tau * i / 24), cv + rr * sin(tau * i / 24)) for i in range(24)]
        mb.face([mb.v(p[0], p[1], 0.02) for p in rim], "EC_Mosaic", uv=[(p[0] / 5.0, p[1] / 5.0) for p in rim])
        sweep(mb, rim, [(0.0, 0.02), (-0.02, 0.1), (0.08, 0.18), (0.16, 0.18), (0.22, 0.0)], "EC_Trim")
        sweep(mb, rim, [(0.22, 0.0), (0.23, 0.05), (0.27, 0.05), (0.28, 0.0)], "EC_Gold", smooth=False)
        gem(mb, 0.0, cv, 0.18, 0.2, w0=0.02, proud=0.12, rim=0.04)
    mb.pop()


def _vault(mb, q):
    """The nave's vault: ribs over each column and between, coffers between the ribs, gold roses in them; along the crown, leaded glass. The aisles' flat ceilings, coffered."""
    arc = 16 if q >= 1 else 8
    ribs = [Y0, 76.0, 79.0, 82.0, 85.0, 88.0, Y1]
    centre = lambda y: (0.0, y, FLOOR + BEAM1)

    def on(t, y, drop=0.0):
        # t from 0 to 1 over the vault, from +x to -x.
        a = pi * t
        x = NAVE * cos(a)
        z = BEAM1 + (CROWN - BEAM1) * sin(a)
        # Dropped towards the axis.
        return (x * (1.0 - drop / NAVE), y, FLOOR + BEAM1 + (z - BEAM1) * (1.0 - drop / (CROWN - BEAM1)))

    for ia, (y0, y1) in enumerate(zip(ribs, ribs[1:])):
        for i in range(arc):
            t0, t1 = i / arc, (i + 1) / arc
            crown_row = i in (arc // 2 - 1, arc // 2)
            mat = "EC_Mosaic" if crown_row else "EC_Verde"
            f = [on(t0, y0), on(t1, y0), on(t1, y1), on(t0, y1)]
            uv = None
            if crown_row:
                uv = [(p[0] / 5.0, p[1] / 5.0) for p in f]
            _toward(mb, f, mat, centre((y0 + y1) / 2), uv=uv, smooth=not crown_row)
            # A rose in every second coffer, away from the crown.
            if q >= 1 and not crown_row and i % 2 == 0:
                tm = (t0 + t1) / 2
                a = pi * tm
                # Wall space on the vault: n looks in and down, v along the arc, u along y.
                nx, nz = -cos(a), -sin(a)
                vx, vz = sin(a), -cos(a)
                # u = v x n
                ux, uy, uz = 0.0, vz * nx - vx * nz, 0.0
                o = on(tm, (y0 + y1) / 2)
                _frame_on(mb, o, (ux, uy, uz), (vx, 0.0, vz), (nx, 0.0, nz))
                gem(mb, 0.0, 0.0, 0.2, 0.2, w0=0.02, proud=0.1, rim=0.05)
                mb.pop()
    # Lines along the vault, in pale stone, closing the coffers; gold at the crown's glass.
    ys = [Y0 + (Y1 - Y0) * j / 18 for j in range(19)]
    for i in range(0, arc + 1, 2):
        t = i / arc
        drop = 0.06
        mat = "EC_Gold" if i in (arc // 2 - 2, arc // 2 + 2) else "EC_Trim"
        _tube(mb, [on(t, y, drop) for y in ys], [0.06 if mat == "EC_Trim" else 0.075] * len(ys), mat, sides=6 if q >= 1 else 4)
    for y in ribs[1:-1]:
        major = y in COLS
        path = [on(k / 28, y, 0.12) for k in range(29)]
        _tube(mb, path, [0.17 if major else 0.1] * len(path), "EC_Trim" if major else "EC_Gold", sides=8 if q >= 1 else 4)
        if major:
            # A gold edge either side of the great rib.
            for dy in (-0.2, 0.2):
                _tube(mb, [on(k / 28, y + dy, 0.05) for k in range(29)], [0.03] * 29, "EC_Gold", sides=4)
    # The aisles.
    for s_ in (-1, 1):
        x0, x1 = sorted((s_ * NAVE, s_ * HX))
        cx = (x0 + x1) / 2
        z = FLOOR + BEAM1
        count = 3
        grid = [Y0 + (Y1 - Y0) * j / 18 for j in range(19)]
        _toward(mb, [(x0, Y0, z), (x1, Y0, z), (x1, Y1, z), (x0, Y1, z)], "EC_Verde", (cx, (Y0 + Y1) / 2, 0.0))
        for j, y in enumerate(grid):
            if j % 2 == 0 and 0 < j < 18:
                _box(mb, x0, x1, y - 0.05, y + 0.05, z - 0.14, z, "EC_Trim")
        for i in range(1, count):
            xx = x0 + (x1 - x0) * i / count
            # A little shallower than the bars they cross, or their undersides fight at every crossing.
            _box(mb, xx - 0.05, xx + 0.05, Y0, Y1, z - 0.135, z - 0.005, "EC_Trim")
        if q >= 1:
            for j in range(0, 18, 2):
                y = (grid[j] + grid[j + 2]) / 2
                for i in range(count):
                    xx = x0 + (x1 - x0) * (i + 0.5) / count
                    # Looking down: u = +x, v = -y makes n = -z.
                    _frame_on(mb, (xx, y, z - 0.01), (1.0, 0.0, 0.0), (0.0, -1.0, 0.0), (0.0, 0.0, -1.0))
                    gem(mb, 0.0, 0.0, 0.16, 0.16, proud=0.07, rim=0.04)
                    mb.pop()


def _column(mb, x, y, q):
    h = BEAM0
    p = (P("EC_Trim").to(0.72, 0.0).to(0.72, 0.42).brk().to(0.62, 0.48).brk().m("EC_Gold").torus(0.05, 0.08, 3).m("EC_Trim").ogee(-0.1, 0.16, 3).m("EC_Verde").to(0.47, 0.82).to(0.41, h - 1.0).brk()
         .m("EC_Gold").torus(0.04, 0.08, 3).to(0.42, h - 0.9).curve(lambda t: (0.42 + 0.3 * t * t, h - 0.9 + 0.62 * t), 5).brk().torus(0.04, 0.08, 3).m("EC_Trim").to(0.74, h - 0.18).to(0.74, h).brk().to(0.5, h))
    flutes = (lambda th, z: 1.0 + 0.05 * cos(16 * th) if 0.9 < z < h - 1.05 else 1.0) if q >= 1 else None
    lathe(mb, p, 32 if q >= 1 else 10, x, y, FLOOR, rf=flutes)
    if q >= 1:
        # Leaves of gold round the capital.
        for i in range(8):
            a = tau * i / 8
            c, s = cos(a), sin(a)
            r0, r1, r2 = 0.43, 0.6, 0.72
            z0 = FLOOR + h - 0.9
            pts = [(x + r0 * c, y + r0 * s, z0), (x + r1 * c, y + r1 * s, z0 + 0.3), (x + r2 * c, y + r2 * s, z0 + 0.62)]
            _tube(mb, pts, [0.05, 0.075, 0.03], "EC_Gold", sides=5)
        for i in range(4):
            a = tau * i / 4 + pi / 4
            gem_at = (x + 0.46 * cos(a), y + 0.46 * sin(a))
            mb.push(wall(gem_at[0], gem_at[1], FLOOR, cos(a), sin(a)))
            gem(mb, 0.0, 2.7, 0.06, 0.16, proud=0.05, rim=0.02)
            mb.pop()


def _chandelier(mb, x, y, z_top, q):
    """Gold rings on a chain, emeralds hanging from them."""
    n = 10
    drop = z_top - (FLOOR + 6.6)
    z = z_top
    for i in range(int(drop / 0.16)):
        lathe(mb, P("EC_Gold").to(0.0, z - 0.14).to(0.035, z - 0.11).to(0.035, z - 0.03).to(0.0, z), 6, x, y, 0.0)
        z -= 0.16
    lathe(mb, P("EC_Gold").to(0.0, z - 0.8).to(0.05, z - 0.5).to(0.1, z - 0.42).to(0.14, z - 0.22).to(0.1, z - 0.05).to(0.0, z), 10, x, y, 0.0)
    for r, zz, count in ((1.18, z - 0.42, 12), (0.68, z - 0.14, 8)):
        ring = [(x + r * cos(tau * k / 24), y + r * sin(tau * k / 24), zz) for k in range(25)]
        _tube(mb, ring, [0.035] * 25, "EC_Gold", sides=6)
        for k in range(count):
            a = tau * k / count
            cx, cy = x + r * cos(a), y + r * sin(a)
            lathe(mb, P("EC_Emerald").to(0.0, zz - 0.4).to(0.06, zz - 0.28).brk().to(0.06, zz - 0.14).brk().to(0.0, zz - 0.03), 6, cx, cy, 0.0, flat=True)
            lathe(mb, P("EC_Gold").to(0.015, zz + 0.0).to(0.02, zz + 0.08).to(0.055, zz + 0.1).to(0.04, zz + 0.12), 6, cx, cy, 0.0)
            # The arm back to the middle.
            if k % 2 == 0:
                _tube(mb, [(cx, cy, zz), ((cx + x) / 2, (cy + y) / 2, zz + 0.1), (x, y, z - 0.2)], [0.02] * 3, "EC_Gold", sides=4)


def _settle(mb, x, y, side, q):
    """Book XI: 'lovely green furniture set with emeralds'. A long settle against the column line, its back to the wall, turned to the carpet. side +1 stands east, facing west."""
    w, d = 2.0, 0.7
    x0, x1 = x - d / 2, x + d / 2
    y0, y1 = y - w / 2, y + w / 2
    z = FLOOR
    back_x = x + side * (d / 2 - 0.08)
    seat_top = z + 0.46
    # Feet, seat rail, velvet cushion.
    for fy in (y0 + 0.1, y1 - 0.1, y):
        for fx in (x0 + 0.08, x1 - 0.08):
            lathe(mb, P("EC_Gold").to(0.0, z).to(0.045, z).to(0.03, z + 0.05).to(0.04, z + 0.12).to(0.05, z + 0.2).to(0.05, z + 0.26), 6, fx, fy, 0.0)
    _box(mb, x0, x1, y0, y1, z + 0.27, z + 0.36, "EC_Verde")
    _box(mb, x0 - 0.01, x1 + 0.01, y0 - 0.01, y1 + 0.01, z + 0.26, z + 0.29, "EC_Gold")
    plan_sweep(mb, rect_plan(x0 + 0.03, y0 + 0.08, x1 - 0.03, y1 - 0.08), P("EC_Cloth").to(0.0, 0.0).ovolo(0.02, 0.04, 2).to(0.02, 0.08).ovolo(-0.05, 0.03, 2), z + 0.36)
    cap(mb, rect_plan(x0 + 0.06, y0 + 0.11, x1 - 0.06, y1 - 0.11), z + 0.47, "EC_Cloth")
    # The back, its top in a low arch, gems in gold along it.
    mb.push(wall(back_x - side * 0.06, y, z + 0.36, -float(side), 0.0))
    top = [(-w / 2 + w * i / 16, 0.62 + 0.22 * sin(pi * i / 16)) for i in range(17)]
    between(mb, -w / 2, w / 2, [(-w / 2, 0.0), (w / 2, 0.0)], top, "EC_Cloth")
    sweep(mb, list(reversed(top)), [(-0.05, 0.0), (-0.05, 0.05), (0.0, 0.05), (0.03, 0.0)], "EC_Gold", closed=False, smooth=False)
    for u in (-0.62, 0.0, 0.62):
        gem(mb, u, 0.48 + (0.08 if u == 0 else 0.0), 0.09, 0.14, proud=0.07, rim=0.025)
    mb.pop()
    mb.push(wall(back_x + side * 0.02, y, z + 0.36, float(side), 0.0))
    between(mb, -w / 2, w / 2, [(-w / 2, 0.0), (w / 2, 0.0)], top, "EC_Verde")
    mb.pop()
    # The arms: a turned gold-capped post each end, an emerald on it.
    for ay in (y0 + 0.04, y1 - 0.04):
        _box(mb, x0 + 0.02, x1 - 0.02, ay - 0.035, ay + 0.035, z + 0.36, z + 0.66, "EC_Verde")
        _box(mb, x0, x1, ay - 0.05, ay + 0.05, z + 0.66, z + 0.7, "EC_Gold")
        lathe(mb, P("EC_Emerald").to(0.0, z + 0.7).to(0.05, z + 0.73).to(0.05, z + 0.77).to(0.0, z + 0.82), 6, x - side * (d / 2 - 0.1), ay, 0.0, flat=True)


def _urn(mb, x, y, q):
    z = FLOOR
    lathe(mb, P("EC_Trim").to(0.36, 0.0).to(0.36, 0.12).brk().to(0.28, 0.16).to(0.2, 0.26).to(0.28, 0.5).m("EC_Verde").to(0.42, 0.72).to(0.46, 0.88).to(0.36, 1.0).m("EC_Gold").to(0.38, 1.0).to(0.38, 1.05).to(0.33, 1.06).m("EC_Deep").to(0.0, 1.03), 18 if q >= 1 else 8, x, y, z)
    for a in (0.0, pi / 2, pi, 3 * pi / 2):
        mb.push(wall(x + 0.44 * cos(a), y + 0.44 * sin(a), z, cos(a), sin(a)))
        gem(mb, 0.0, 0.84, 0.05, 0.08, proud=0.03, rim=0.015)
        mb.pop()
    part = topiary_ball("t", q=q)
    offset = len(mb.vx)
    # The clipped tree without its own tub: it stands in the urn. Scaled to the room.
    s = 0.72
    mb.vx.extend((px * s + x, py * s + y, pz * s + z + 0.45) for px, py, pz in part.vx)
    for i, face in enumerate(part.faces):
        mb.faces.append([k + offset for k in face])
        mb.mats.append(part.mats[i])
        mb.smooth.append(part.smooth[i])
        if i in part.uvs:
            mb.uvs[len(mb.faces) - 1] = part.uvs[i]


def palace_hall(name, q=2):
    mb = MB(name)
    for sign in (-1, 1):
        _side_wall(mb, sign, q)
    _end_wall(mb, Y0, 1.0, arch(4.0, 0.0, 7.2, 9.2, "round", n=14), q)
    _end_wall(mb, Y1, -1.0, arch(4.0, 0.0, 5.5, 7.4, "round", n=14), q)
    # The door's reveals: the front's to the leaves, the back's to the corridor.
    for y0, y1, near in ((72.12, Y0, 7.2), (Y1, 91.7, 5.5)):
        hole = arch(4.0, 0.0, 7.2 if near == 7.2 else 5.5, 9.2 if near == 7.2 else 7.4, "round", n=14)
        for i in range(1, len(hole)):
            j = (i + 1) % len(hole)
            a, b = hole[i], hole[j]
            f = [(a[0], y0, FLOOR + a[1]), (b[0], y0, FLOOR + b[1]), (b[0], y1, FLOOR + b[1]), (a[0], y1, FLOOR + a[1])]
            _toward(mb, f, "EC_Verde", (0.0, (y0 + y1) / 2, FLOOR + 3.0))
    _vault(mb, q)
    # Beams along the columns, both faces, under the vault's spring.
    for s_ in (-1, 1):
        for ny, x in ((s_ * -1.0, s_ * (NAVE - 0.3)), (s_ * 1.0, s_ * (NAVE + 0.3))):
            mb.push(wall(x, (Y0 + Y1) / 2, FLOOR, ny, 0.0))
            _beam_face(mb, -(Y1 - Y0) / 2, (Y1 - Y0) / 2, q)
            mb.pop()
        z0, z1 = FLOOR + BEAM0, FLOOR + BEAM1
        _toward(mb, [(s_ * (NAVE - 0.3), Y0, z0), (s_ * (NAVE + 0.3), Y0, z0), (s_ * (NAVE + 0.3), Y1, z0), (s_ * (NAVE - 0.3), Y1, z0)], "EC_Trim", (s_ * NAVE, 82.0, 0.0))
        for y in COLS:
            _column(mb, s_ * NAVE, y, q)
        # The furniture.
        _settle(mb, s_ * 8.0, 80.0, s_, q)
        for y in (73.7, 90.3):
            _urn(mb, s_ * 8.6, y, q)
    # A gold line down each edge of the carpet; a border at each end.
    half, y0, y1 = 3.04, 73.4, 91.0
    z = FLOOR + 0.024
    _box(mb, -half - 0.1, -half, y0, y1, FLOOR, z, "EC_Gold", bottom=False)
    _box(mb, half, half + 0.1, y0, y1, FLOOR, z, "EC_Gold", bottom=False)
    # The carpet's pattern: a line of lozenges in gold down its length, a border of small ones. The cloth itself is the old carpet box, narrowed.
    z = FLOOR + 0.0222
    cen = (0.0, 82.0, 5.0)

    def line(a_, b_, w=0.028):
        dx, dy = b_[0] - a_[0], b_[1] - a_[1]
        ln = sqrt(dx * dx + dy * dy)
        nx, ny = -dy / ln * w, dx / ln * w
        _toward(mb, [(a_[0] - nx, a_[1] - ny, z), (b_[0] - nx, b_[1] - ny, z), (b_[0] + nx, b_[1] + ny, z), (a_[0] + nx, a_[1] + ny, z)], "EC_Gold", cen)

    for x_ in (-2.7, 2.7):
        line((x_, y0 + 0.3), (x_, y1 - 0.3), 0.03)
    for y_ in (y0 + 0.3, y1 - 0.3):
        line((-2.7, y_), (2.7, y_), 0.03)
    y_ = y0 + 2.0
    while y_ < y1 - 1.6:
        loz = [(0.0, y_ - 1.5), (1.7, y_), (0.0, y_ + 1.5), (-1.7, y_)]
        for a_, b_ in zip(loz, loz[1:] + loz[:1]):
            line(a_, b_)
        inner = [(0.0, y_ - 0.9), (1.0, y_), (0.0, y_ + 0.9), (-1.0, y_)]
        for a_, b_ in zip(inner, inner[1:] + inner[:1]):
            line(a_, b_, 0.02)
        y_ += 3.3
    _chandelier(mb, 0.0, 76.0, FLOOR + CROWN - 0.1, q)
    _chandelier(mb, 0.0, 82.0, FLOOR + CROWN - 0.1, q)
    _chandelier(mb, 0.0, 88.0, FLOOR + CROWN - 0.1, q)
    return mb


# ---------------------------------------------------------------- The guest room

RX0, RX1, RZ0, RZ1 = -17.7, -10.3, 74.3, 79.7     # inside: x, then the y the kit runs along
RH = 3.7
RCY = (RZ0 + RZ1) / 2
BED_Y0, BED_Y1 = 77.6, 79.56                      # the bed's posts; OzProps6City.DressCity2Guest stands its box here
WARD_X0, WARD_X1, WARD_Y0, WARD_Y1 = -17.44, -16.76, 74.38, 75.62     # the wardrobe's case, and its box


def _board(mb, half, z0, top, t, mat, n=12):
    """A board in wall space, its top shaped by top(u), which has to be the same both ways: its two faces and its edges along the top and foot."""
    line = [(-half + 2 * half * i / n, 0.0) for i in range(n + 1)]
    line = [(u, top(u)) for u, _ in line]
    for faces in (lambda u, v, w: (u, v, w), lambda u, v, w: (-u, v, -w)):
        mb.push(faces)
        mb.push(lambda u, v, w: (u, v, w + t))
        between(mb, -half, half, [(-half, z0), (half, z0)], line, mat)
        mb.pop()
        mb.pop()
    for a, b in zip(line, line[1:]):
        _toward(mb, [(a[0], a[1], t), (b[0], b[1], t), (b[0], b[1], -t), (a[0], a[1], -t)], mat, (a[0], a[1] + 5.0, 0.0))
    _toward(mb, [(-half, z0, t), (half, z0, t), (half, z0, -t), (-half, z0, -t)], mat, (0.0, -5.0, 0.0))


def _cloth(mb, at, nu, nv, front, back=None, thick=0.0015):
    """A sheet of cloth, at(a, b) for a and b from 0 to 1. front looks along (the way of a) x (the way of b), back the other way, a hair behind; either may be None, or a function of (a, b)."""
    rows = [[at(i / nu, j / nv) for i in range(nu + 1)] for j in range(nv + 1)]

    def normal(i, j):
        p0, p1 = rows[j][max(i - 1, 0)], rows[j][min(i + 1, nu)]
        q0, q1 = rows[max(j - 1, 0)][i], rows[min(j + 1, nv)][i]
        a = [p1[k] - p0[k] for k in range(3)]
        b = [q1[k] - q0[k] for k in range(3)]
        n = (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])
        ln = sqrt(n[0] * n[0] + n[1] * n[1] + n[2] * n[2]) or 1.0
        return (n[0] / ln, n[1] / ln, n[2] / ln)

    for look, mat in ((1.0, front), (-1.0, back)):
        if mat is None:
            continue
        ids = []
        for j in range(nv + 1):
            row = []
            for i in range(nu + 1):
                p, n = rows[j][i], normal(i, j)
                row.append(mb.v(p[0] + look * thick * n[0], p[1] + look * thick * n[1], p[2] + look * thick * n[2]))
            ids.append(row)
        for j in range(nv):
            for i in range(nu):
                f = [ids[j][i], ids[j][i + 1], ids[j + 1][i + 1], ids[j + 1][i]]
                m = mat((i + 0.5) / nu, (j + 0.5) / nv) if callable(mat) else mat
                mb.face(f if look > 0 else f[::-1], m, smooth=True)


def _hem_path(corners, step, fan=6):
    """A walk along corners, clockwise from above: (x, y, outward x, outward y, metres walked). It turns on the spot at each corner, so cloth hung out from it rounds the corner."""
    out = []
    s = 0.0
    last = None
    for a, b in zip(corners, corners[1:]):
        ln = sqrt((b[0] - a[0]) ** 2 + (b[1] - a[1]) ** 2)
        dx, dy = (b[0] - a[0]) / ln, (b[1] - a[1]) / ln
        n = (-dy, dx)
        if last:
            for f in range(1, fan):
                t = f / fan * pi / 2
                # Clockwise, by a quarter turn.
                out.append((a[0], a[1], last[0] * cos(t) + last[1] * sin(t), -last[0] * sin(t) + last[1] * cos(t), s))
        count = max(1, round(ln / step))
        for i in range(count + 1):
            t = i / count
            out.append((a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, n[0], n[1], s + ln * t))
        s += ln
        last = n
    return out, s


def _drape(mb, x, y, nx, ny, side, width, top, bottom, tie, folds=8.0, depth=0.03, outer="EC_Cloth", inner="EC_Silk"):
    """A long curtain held back by a cord: its fixed edge hangs at (x, y), its face looks along (nx, ny), and it reaches along that wall's u times side. outer on its face, inner behind."""
    mb.push(wall(x, y, 0.0, nx, ny))
    held = (top - tie) / (top - bottom)
    stand = depth * 1.3

    def at(a, b):
        if b < held:
            s_ = b / held
            frac = 1.0 - 0.8 * s_ * s_ * (3.0 - 2.0 * s_)
        else:
            frac = 0.2 + 0.22 * (b - held) / (1.0 - held)
        tight = max(0.0, 1.0 - abs(b - held) / held)
        p = tau * folds * a + 0.6 * sin(tau * 1.7 * a + b * 3.0)
        w = depth * (0.55 + 0.75 * tight) * (sin(p) + 0.3 * sin(2.3 * p + 0.8))
        return (side * a * width * frac, top + (bottom - top) * b, stand + w)

    nu, nv = int(folds * 10), 36
    # Rows run down, so a sheet reaching +u looks at the wall.
    if side > 0:
        _cloth(mb, at, nu, nv, inner, outer)
    else:
        _cloth(mb, at, nu, nv, outer, inner)
    mid = side * 0.1 * width
    ring = [(mid + (0.1 * width + 0.014) * cos(tau * k / 20), tie, stand + (depth * 1.5 + 0.014) * sin(tau * k / 20)) for k in range(21)]
    _tube(mb, ring, [0.009] * 21, "EC_Gold", sides=6)
    mb.pop()
    # A tassel on the cord.
    tx, ty = x - ny * mid + nx * (stand + depth * 1.5 + 0.02), y + nx * mid + ny * (stand + depth * 1.5 + 0.02)
    tassel = P("EC_Gold").to(0.0, tie - 0.24).to(0.022, tie - 0.225).to(0.027, tie - 0.12).to(0.012, tie - 0.095).to(0.017, tie - 0.075).to(0.009, tie - 0.04).to(0.0, tie - 0.01)
    lathe(mb, tassel, 12, tx, ty, 0.0, rf=lambda th, zz: 1.0 + (0.14 * cos(9.0 * th) if zz < tie - 0.12 else 0.0))


def _gown(mb, x, y, z_top, width, mat, q):
    """A green dress on a hanger, its width across the wardrobe: a gold hook and bar, a bodice with little puffed sleeves, gold at the waist, a long full skirt falling in folds."""
    n = 28 if q >= 1 else 8
    _tube(mb, [(x, y, z_top + 0.06), (x, y, z_top + 0.03), (x, y, z_top)], [0.005] * 3, "EC_Gold", sides=4)
    _tube(mb, [(x - 0.16, y, z_top - 0.035), (x, y, z_top), (x + 0.16, y, z_top - 0.035)], [0.006] * 3, "EC_Gold", sides=4)
    waist, hem = z_top - 0.44, z_top - 1.4

    def fold(th, zz):
        s_ = max(0.0, (waist - zz) / (waist - hem))
        return 1.0 + 0.17 * s_ * cos(7.0 * th + 0.4) + 0.06 * s_ * cos(13.0 * th)

    # Squashed across the rail: a dress hangs flat.
    mb.push(lambda x_, y_, z_: (x + x_, y + y_ * 0.3, z_))
    skirt = lambda t: (width * (0.98 - 0.62 * t ** 0.7), hem + 0.03 + (waist - hem - 0.03) * t)
    lathe(mb, (P("EC_Gold").to(0.0, hem).to(width, hem).to(width, hem + 0.03).brk().m(mat).to(*skirt(0.0)).curve(skirt, 9).brk()
               .m("EC_Gold").to(width * 0.37, waist).to(width * 0.37, waist + 0.03).brk()
               .m(mat).to(width * 0.34, waist + 0.03).to(width * 0.4, waist + 0.2).to(width * 0.5, waist + 0.32).to(width * 0.42, waist + 0.39).to(0.02, z_top - 0.03)), n, 0.0, 0.0, 0.0, rf=fold)
    for s_ in (-1.0, 1.0):
        z0 = waist + 0.24
        lathe(mb, P(mat).to(0.0, z0).to(width * 0.14, z0 + 0.02).to(width * 0.2, z0 + 0.07).to(width * 0.14, z0 + 0.13).to(0.0, z0 + 0.15), 10, s_ * width * 0.54, 0.0, 0.0)
    mb.pop()


def _leaf(mb, W, H, t, hinge, second_gem=True):
    """A panelled door in wall space: u from 0 to W, v from 0 to H, its faces at w = +-t/2, hung on u = hinge. The ring and hinges on its +w face."""
    sw = 0.075
    wf = t / 2 - 0.012
    for back in (False, True):
        if back:
            mb.push(lambda u, v, w: (W - u, v, -w))
        wbox(mb, 0.0, sw, 0.0, H, 0.0, t / 2, "EC_Verde", chamfer=0.006)
        wbox(mb, W - sw, W, 0.0, H, 0.0, t / 2, "EC_Verde", chamfer=0.006)
        wbox(mb, sw, W - sw, H - sw, H, 0.0, t / 2, "EC_Verde", chamfer=0.006)
        wbox(mb, sw, W - sw, 0.0, sw, 0.0, t / 2, "EC_Verde", chamfer=0.006)
        _toward(mb, [(sw, sw, wf), (W - sw, sw, wf), (W - sw, H - sw, wf), (sw, H - sw, wf)], "EC_Verde", (W / 2, H / 2, 5.0))
        for inset, proud in ((sw + 0.014, 0.008), (sw + 0.06, 0.005)):
            u0, u1, v0, v1 = inset, W - inset, inset, H - inset
            pts = []
            for a, b in (((u0, v0), (u1, v0)), ((u1, v0), (u1, v1)), ((u1, v1), (u0, v1)), ((u0, v1), (u0, v0))):
                pts += [(a[0] + (b[0] - a[0]) * k / 3, a[1] + (b[1] - a[1]) * k / 3) for k in range(3)]
            sweep(mb, pts, [(-0.012, wf), (-0.008, wf + proud), (0.008, wf + proud), (0.012, wf)], "EC_Gold", smooth=False)
        gem(mb, W / 2, H * 0.68, 0.05, 0.13, w0=wf, proud=0.035, rim=0.016)
        if second_gem:
            gem(mb, W / 2, H * 0.3, 0.04, 0.08, w0=wf, proud=0.03, rim=0.014)
        if back:
            mb.pop()
    hu = W - 0.04 if hinge == 0.0 else 0.04
    hv = H * 0.5
    gem(mb, hu, hv + 0.02, 0.012, 0.03, w0=t / 2, proud=0.01, rim=0.008)
    _tube(mb, [(hu + 0.024 * sin(tau * k / 14), hv - 0.03 + 0.024 * cos(tau * k / 14), t / 2 + 0.008) for k in range(15)], [0.0035] * 15, "EC_Gold", sides=5)
    for v in (0.22, H - 0.3):
        _tube(mb, [(hinge, v - 0.002, t / 2 + 0.002), (hinge, v, t / 2 + 0.002), (hinge, v + 0.08, t / 2 + 0.002)], [0.002, 0.009, 0.009], "EC_Gold", sides=8, mouth="EC_Gold")


def guest_door(name, side, q=2):
    """A leaf of the guest room's door (N-166): 1 x 2.26, 0.1 thick, panelled as the wardrobe's are, gold-edged, one small emerald on each face, a ring on each.
    Origin on the hinge at its foot, in the middle of its thickness; as EC2_RoomLeafW and E, side -1 reaches east (kit +x), side +1 reaches west."""
    mb = MB(name)
    W, H, t = 1.0, 2.26, 0.1
    mb.push(wall(0.0, 0.0, 0.0, 0.0, side * 1.0))
    _leaf(mb, W, H, t, 0.0, second_gem=False)
    # The ring on the other face, by its free edge there too.
    mb.push(lambda u, v, w: (W - u, v, -w))
    hu, hv = 0.04, H * 0.5
    gem(mb, hu, hv + 0.02, 0.012, 0.03, w0=t / 2, proud=0.01, rim=0.008)
    _tube(mb, [(hu + 0.024 * sin(tau * k / 14), hv - 0.03 + 0.024 * cos(tau * k / 14), t / 2 + 0.008) for k in range(15)], [0.0035] * 15, "EC_Gold", sides=5)
    mb.pop()
    mb.pop()
    return mb


def _wardrobe(mb, q):
    """In the south-west corner, clear of the window, doors to the east. The south one stands open against the south wall, so the gowns show from the door (book XI: 'a wardrobe full of green dresses, made of silk and satin and velvet')."""
    x0, x1, y0, y1 = WARD_X0, WARD_X1, WARD_Y0, WARD_Y1
    ym = (y0 + y1) / 2
    z = FLOOR
    base, head = z + 0.135, z + 2.1
    t = 0.03
    rect = rect_plan(x0, y0, x1, y1)
    plan_sweep(mb, rect, P("EC_Trim").to(0.03, 0.0).to(0.03, 0.09).to(0.012, 0.115).to(0.0, 0.135), z)
    cap(mb, rect, base, "EC_Deep")
    # The case, a real one: its sides, back and partition, under a head.
    below = head - 0.07
    _box(mb, x0, x1, y0, y0 + t, base, below, "EC_Verde", bottom=False)
    _box(mb, x0, x1, y1 - t, y1, base, below, "EC_Verde", bottom=False)
    _box(mb, x0, x0 + t, y0 + t, y1 - t, base, below, "EC_Deep", bottom=False)
    _box(mb, x0 + t, x1, ym - 0.015, ym + 0.015, base, below, "EC_Verde", bottom=False)
    _box(mb, x0, x1, y0, y1, below, head, "EC_Verde")
    # Its one side that shows, framed in gold.
    mb.push(wall((x0 + x1) / 2, y1, z, 0.0, 1.0))
    half = (x1 - x0) / 2 - 0.08
    pts = []
    for a, b in (((-half, 0.3), (half, 0.3)), ((half, 0.3), (half, 1.86)), ((half, 1.86), (-half, 1.86)), ((-half, 1.86), (-half, 0.3))):
        pts += [(a[0] + (b[0] - a[0]) * k / 3, a[1] + (b[1] - a[1]) * k / 3) for k in range(3)]
    sweep(mb, pts, [(-0.014, 0.0), (-0.01, 0.012), (0.01, 0.012), (0.014, 0.0)], "EC_Gold", smooth=False)
    gem(mb, 0.0, 1.1, 0.06, 0.16, proud=0.04, rim=0.016)
    mb.pop()
    # The cornice and the crest.
    plan_sweep(mb, rect, P("EC_Gold").to(0.0, 0.0).to(0.012, 0.006).to(0.012, 0.03).brk().m("EC_Trim").to(0.012, 0.03).ogee(0.05, 0.09, 3).to(0.07, 0.125).to(0.07, 0.17).to(0.0, 0.2), head)
    roof = head + 0.2
    cap(mb, rect, roof, "EC_Trim")
    mb.push(wall(x1, ym, roof, 1.0, 0.0))
    _board(mb, 0.5, 0.0, lambda u: 0.02 + 0.22 * cos(pi * u) ** 1.3 if abs(u) < 0.5 else 0.02, 0.012, "EC_Verde", n=16)
    gem(mb, 0.0, 0.105, 0.05, 0.075, w0=0.012, proud=0.035, rim=0.016)
    mb.pop()
    # The doors. The north one shut.
    H = below - base - 0.02
    W = (y1 - t) - (ym + 0.015) - 0.006
    mb.push(wall(x1 + 0.004, ym + 0.018, base + 0.01, 1.0, 0.0))
    _leaf(mb, W, H, t, W)
    mb.pop()
    # The south one open, hinged at the wall's end: its back looks north, into the room.
    a = pi * 86.0 / 180.0
    mb.push(wall(x1 + 0.004, y0 + t + 0.003, base + 0.01, cos(a), -sin(a)))
    _leaf(mb, W, H, t, 0.0)
    mb.pop()
    # Inside: the rail and the gowns, silk, velvet and satin.
    rx, rz = (x0 + x1) / 2, head - 0.2
    _tube(mb, [(rx, y0 + t, rz), (rx, ym - 0.015, rz)], [0.01, 0.01], "EC_Gold", sides=6)
    span = ym - 0.015 - y0 - t
    for k, (mat, w) in enumerate((("EC_Silk", 0.27), ("EC_Cloth", 0.25), ("EC_Jade", 0.28))):
        _gown(mb, rx, y0 + t + span * (k + 0.5) / 3, rz - 0.06, w, mat, q)


def _bed(mb, q):
    """Book XI: 'a soft comfortable bed that had sheets of green silk and a green velvet counterpane'. Its head on the north wall; four posts, a tester, curtains held back. Its box in Unity is solid, the curtains aren't."""
    cx = -16.0
    x0, x1, y0, y1 = cx - 0.6, cx + 0.6, BED_Y0, BED_Y1
    cy = (y0 + y1) / 2
    z = FLOOR
    rect = rect_plan(x0, y0, x1, y1)
    # The frame: a moulded rail with gold let into it.
    plan_sweep(mb, rect, P("EC_Verde").to(0.0, 0.17).to(0.014, 0.19).to(0.014, 0.26).brk().m("EC_Gold").to(0.02, 0.265).to(0.02, 0.295).brk().m("EC_Verde").to(0.014, 0.3).to(0.014, 0.35).to(0.0, 0.37), z)
    cap(mb, list(reversed(rect)), z + 0.17, "EC_Deep")
    # Silk sheets on a soft mattress.
    plan_sweep(mb, rect_plan(x0 + 0.03, y0 + 0.03, x1 - 0.03, y1 - 0.03), P("EC_Silk").to(0.0, 0.0).to(0.012, 0.03).to(0.015, 0.07).to(0.008, 0.105).to(-0.02, 0.125), z + 0.37)
    sheet = z + 0.495
    cap(mb, rect_plan(x0 + 0.05, y0 + 0.05, x1 - 0.05, y1 - 0.05), sheet, "EC_Silk")
    # The velvet counterpane: rumpled on top, rounding over the edges of the bed, falling in folds at the sides and foot, a gold band and a fringe at its hem.
    X0, X1, Yf, Yt = x0 + 0.03, x1 - 0.03, y0 + 0.03, y1 - 0.62
    ztop = z + 0.53

    def cover(a, b):
        px, py = X0 + (X1 - X0) * a, Yf + (Yt - Yf) * b
        e = min(1.0, min(a, 1.0 - a) * 8.0, b * 8.0)
        return (px, py, ztop + e * (0.007 * sin(px * 6.3 + py * 2.7) + 0.004 * sin(px * 14.0 - py * 8.0 + 1.3)))

    _cloth(mb, cover, 36, 40, "EC_Cloth", None, thick=0.0)
    path, _ = _hem_path([(X1, Yt), (X1, Yf), (X0, Yf), (X0, Yt)], 0.03)
    hem = z + 0.055
    fall = [(0.0, ztop), (0.014, ztop - 0.004), (0.03, ztop - 0.016), (0.044, ztop - 0.04), (0.054, ztop - 0.08), (0.06, ztop - 0.14)]
    steps = 13
    for k in range(1, steps + 1):
        fall.append((0.06 + 0.03 * k / steps, ztop - 0.14 + (hem - ztop + 0.14) * k / steps))
    gold = (len(fall) - 4, len(fall) - 3)

    def skirt(a, b):
        px, py, nx, ny, s_ = path[round(a * (len(path) - 1))]
        j = round(b * (len(fall) - 1))
        out, zz = fall[j]
        grow = max(0.0, (j - 3) / (len(fall) - 4))
        out += grow * (0.018 * sin(s_ * 23.0 + j * 0.16) + 0.008 * sin(s_ * 41.0 - j * 0.3 + 1.0))
        return (px + out * nx, py + out * ny, zz)

    _cloth(mb, skirt, len(path) - 1, len(fall) - 1, lambda a, b: "EC_Gold" if int(b * (len(fall) - 1)) in gold else "EC_Cloth", None, thick=0.0)
    for i in range(len(path)):
        px, py, _z = skirt(i / (len(path) - 1), 1.0)
        ln = 0.032 + 0.008 * sin(i * 2.4)
        _tube(mb, [(px, py, hem + 0.003), (px, py, hem - ln * 0.5), (px + 0.002 * sin(i * 1.7), py, hem - ln)], [0.0035, 0.003, 0.0015], "EC_Gold", sides=4, mouth="EC_Gold")
    # The silk sheet turned back over it, gold on its edge.
    turned = [(-0.26, 0.012), (-0.256, 0.026), (-0.24, 0.03), (-0.2, 0.034), (-0.08, 0.038), (-0.012, 0.036), (0.012, 0.022), (0.02, -0.002), (0.018, sheet - ztop)]

    def flap(a, b):
        px = X0 - 0.002 + (X1 - X0 + 0.004) * a
        j = round(b * (len(turned) - 1))
        dy, dz = turned[j]
        return (px, Yt + dy + 0.004 * sin(a * 11.0), ztop + dz + 0.003 * sin(a * 7.0 + 1.0) * (1.0 if 1 < j < 6 else 0.0))

    _cloth(mb, flap, 40, len(turned) - 1, lambda a, b: "EC_Gold" if b < 2.0 / (len(turned) - 1) else "EC_Silk", None, thick=0.0)
    # The headboard: a marble arch framed in gold, buttoned silk in it, an emerald at the crown.
    arch_at = lambda u: 1.1 + 0.5 * cos(pi * u / 1.2) ** 1.1
    mb.push(wall(cx, y1 + 0.04, z, 0.0, -1.0))
    line = [(-0.6 + 1.2 * i / 24, arch_at(-0.6 + 1.2 * i / 24)) for i in range(25)]
    between(mb, -0.6, 0.6, [(-0.6, 0.2), (0.6, 0.2)], line, "EC_Verde")
    sweep(mb, list(reversed(line)), [(-0.05, 0.0), (-0.05, 0.03), (-0.035, 0.05), (0.0, 0.05), (0.03, 0.01), (0.03, -0.045)], "EC_Gold", closed=False, smooth=False)

    def tufted(a, b):
        u = -0.48 + 0.96 * a
        v = 0.6 + (arch_at(u) - 0.17 - 0.6) * b
        return (u, v, 0.01 + 0.03 * abs(sin(pi * a * 5.0) * sin(pi * b * 4.0)) ** 0.7)

    _cloth(mb, tufted, 50, 40, "EC_Silk", None, thick=0.0)
    for i in range(1, 5):
        for j in range(1, 4):
            a, b = i / 5.0, j / 4.0
            p = tufted(a, b)
            gem(mb, p[0], p[1], 0.012, 0.012, w0=0.01, proud=0.018, rim=0.0)
    gem(mb, 0.0, arch_at(0.0) - 0.09, 0.075, 0.055, proud=0.04, rim=0.016)
    mb.pop()
    # Pillows on a bolster, and a little velvet cushion before them.
    _tube(mb, [(cx + 0.57 * (2.0 * i / 16 - 1.0), y1 - 0.13, sheet + 0.07) for i in range(17)], [0.03, 0.06, 0.072] + [0.078] * 11 + [0.072, 0.06, 0.03], "EC_Silk", sides=16, mouth="EC_Silk")
    for s_ in (-1.0, 1.0):
        _tube(mb, [(cx + s_ * 0.57, y1 - 0.13, sheet + 0.07), (cx + s_ * 0.6, y1 - 0.13, sheet + 0.07), (cx + s_ * 0.615, y1 - 0.13, sheet + 0.055)], [0.012, 0.018, 0.006], "EC_Gold", sides=8, mouth="EC_Gold")
        _pillow(mb, cx + s_ * 0.27, y1 - 0.3, sheet + 0.17, 0.26, 0.2, 0.075, pi * 52.0 / 180.0, "EC_Silk")
    _pillow(mb, cx - 0.04, y1 - 0.42, sheet + 0.14, 0.17, 0.125, 0.052, pi * 40.0 / 180.0, "EC_Cloth")
    # The four posts, turned and fluted, a tester on them.
    tz = z + 2.72
    shaft = (z + 0.54, tz - 0.3)
    flutes = lambda th, zz: 1.0 + (0.1 * cos(6.0 * th) if shaft[0] < z + zz < shaft[1] else 0.0)
    post = (P("EC_Gold").to(0.058, 0.0).to(0.058, 0.035).to(0.04, 0.06).to(0.04, 0.075).brk().m("EC_Verde").to(0.05, 0.1).to(0.05, 0.38).to(0.04, 0.42).brk()
            .m("EC_Gold").to(0.05, 0.44).to(0.05, 0.47).to(0.03, 0.5).brk().m("EC_Verde").to(0.03, 0.52).to(0.046, 0.62).to(0.036, 0.85).to(0.026, 1.2).to(0.023, 2.3).to(0.03, 2.42).brk()
            .m("EC_Gold").to(0.036, 2.44).to(0.036, 2.47).to(0.022, 2.5).to(0.022, 2.72))
    for px, py in rect:
        lathe(mb, post, 24, px, py, z, rf=flutes)
    plan_sweep(mb, rect, P("EC_Trim").to(0.0, 0.0).to(0.025, 0.02).to(0.025, 0.1).brk().m("EC_Gold").to(0.036, 0.1).to(0.036, 0.125).brk().m("EC_Trim").to(0.036, 0.125).ogee(0.04, 0.07, 3).to(0.0, 0.2), tz)
    cap(mb, rect, tz + 0.2, "EC_Trim")
    for px, py in rect:
        finial(mb, px, py, tz + 0.2, s=0.075, n=8)
    # Under it, a sunburst of silk gathered to a gold rose.
    hx_, hy_ = 0.6, (y1 - y0) / 2

    def burst(a, b):
        th = tau * a
        reach = min(hx_ / max(abs(cos(th)), 1e-6), hy_ / max(abs(sin(th)), 1e-6))
        return (cx + b * reach * cos(th), cy + b * reach * sin(th), tz + 0.17 * (1.0 - b) ** 1.2 + 0.012 * sin(44.0 * th) * sqrt(b) * min(1.0, (1.0 - b) * 6.0))

    _cloth(mb, burst, 176, 12, "EC_Silk", None, thick=0.0)
    lathe(mb, P("EC_Gold").to(0.0, tz + 0.08).to(0.02, tz + 0.09).to(0.055, tz + 0.12).to(0.065, tz + 0.15).to(0.04, tz + 0.18), 16, cx, cy, 0.0)
    # The valance, scalloped, velvet without and silk within, a gold band and fringe at its edge.
    loop, length = _hem_path([(cx, y1), (x1, y1), (x1, y0), (x0, y0), (x0, y1), (cx, y1)], 0.02)
    scallops = round(length / 0.42)
    pleats = round(length / 0.11)

    def valance(a, b):
        px, py, nx, ny, s_ = loop[round(a * (len(loop) - 1))]
        drop = 0.25 + 0.075 * abs(sin(pi * scallops * s_ / length))
        out = 0.03 + b * (0.012 + 0.01 * sin(tau * pleats * s_ / length))
        return (px + out * nx, py + out * ny, tz + 0.098 - b * (drop + 0.098))

    v_rows = 14
    _cloth(mb, valance, len(loop) - 1, v_rows, lambda a, b: "EC_Gold" if 0.84 <= b < 0.92 else "EC_Cloth", "EC_Silk")
    for i in range(len(loop) - 1):
        px, py, pz = valance(i / (len(loop) - 1), 1.0)
        ln = 0.036 + 0.008 * sin(i * 2.4)
        _tube(mb, [(px, py, pz + 0.003), (px, py, pz - ln * 0.5), (px + 0.002 * sin(i * 1.7), py, pz - ln)], [0.0035, 0.003, 0.0015], "EC_Gold", sides=4, mouth="EC_Gold")
    # The curtains, each held back to its post; and velvet on the wall behind the head, above the board.
    high = tz + 0.05
    low = z + 0.03
    for px, ux in ((x0 - 0.035, -1.0), (x1 + 0.035, 1.0)):
        # u runs along -y on the west side, +y on the east: the head ones reach south, the foot ones north.
        _drape(mb, px, y1, ux, 0.0, (1.0 if ux < 0 else -1.0), 0.62, high, low, z + 0.98, folds=7.0, depth=0.024)
        _drape(mb, px, y0, ux, 0.0, (-1.0 if ux < 0 else 1.0), 0.62, high, low, z + 0.98, folds=7.0, depth=0.024)

    def dossal(a, b):
        return (x0 + (x1 - x0) * a, y1 + 0.045 + 0.008 * sin(tau * 9.0 * a), tz + 0.02 + (z + 1.3 - tz) * b)

    _cloth(mb, dossal, 72, 6, None, "EC_Cloth", thick=0.0)


def _pillow(mb, x, y, z, a, b, h, lean, mat):
    """A pillow or cushion: two puffed faces meeting at a piped seam, its corners pinched out; lean tips its far edge up."""
    c, s = cos(lean), sin(lean)
    mb.push(lambda x_, y_, z_: (x + x_, y + y_ * c - z_ * s, z + y_ * s + z_ * c))

    def plan(u, v):
        return a * u * (1.0 - 0.09 * v * v), b * v * (1.0 - 0.12 * u * u)

    def face(side):
        def at(p, q):
            u, v = 2.0 * p - 1.0, 2.0 * q - 1.0
            px, py = plan(u, v)
            lift = ((1.0 - u * u) * (1.0 - v * v)) ** 0.55
            return (px, py, side * h * lift * (1.0 + 0.05 * sin(u * 7.0 + 1.0) * sin(v * 5.0)))
        return at

    _cloth(mb, face(1.0), 24, 18, mat, None, thick=0.0)
    _cloth(mb, face(-1.0), 24, 18, None, mat, thick=0.0)
    ring = []
    for k in range(64):
        t = k / 16.0
        f = t - int(t)
        u, v = ((2.0 * f - 1.0, -1.0), (1.0, 2.0 * f - 1.0), (1.0 - 2.0 * f, 1.0), (-1.0, 1.0 - 2.0 * f))[int(t)]
        ring.append(plan(u, v) + (0.0,))
    ring.append(ring[0])
    _tube(mb, ring, [0.004] * len(ring), "EC_Gold", sides=5)
    mb.pop()


def _shelf(mb, q):
    """On the north wall, past the bed: a shelf with its row of little green books, a second under it."""
    mb.push(wall(-12.6, RZ1, FLOOR, 0.0, -1.0))
    random_ = [0.31, 0.27, 0.34, 0.25, 0.3, 0.28, 0.33, 0.26, 0.29, 0.32, 0.24, 0.31, 0.27, 0.3, 0.33, 0.26, 0.28, 0.32]
    for v, count in ((1.75, 18), (1.2, 14)):
        wbox(mb, -1.0, 1.0, v - 0.04, v, 0.0, 0.24, "EC_Verde", chamfer=0.01)
        wbox(mb, -1.0, 1.0, v - 0.052, v - 0.04, 0.0, 0.245, "EC_Gold")
        for s_ in (-0.92, 0.92):
            wbox(mb, s_ - 0.02, s_ + 0.02, v - 0.2, v - 0.05, 0.0, 0.18, "EC_Gold", chamfer=0.006)
        u = -0.88
        for i in range(count):
            th = 0.05 + 0.025 * ((i * 3) % 4) / 3
            h = random_[i % len(random_)] * 0.75
            wbox(mb, u, u + th, v, v + h, 0.02, 0.17, "EC_Cloth" if i % 3 else "EC_Verde", bottom=False, chamfer=0.004)
            wbox(mb, u + 0.004, u + th - 0.004, v + h * 0.72, v + h * 0.8, 0.169, 0.176, "EC_Gold", bottom=False)
            u += th + 0.004
    mb.pop()


def guest_room(name, q=2):
    mb = MB(name)
    cx = (RX0 + RX1) / 2
    hx = (RX1 - RX0) / 2
    hy = (RZ1 - RZ0) / 2

    def panelled(u0, u1, gems=True):
        """A length of wall: a dado, a field framed in gold, a frieze and a cove. In the current wall space."""
        wbox(mb, u0, u1, 0.0, 3.5, 0.0, 0.002, "EC_Jade", bottom=False)
        wbox(mb, u0, u1, 0.0, 0.84, 0.002, 0.05, "EC_Verde", bottom=False, chamfer=0.012)
        wbox(mb, u0, u1, 0.0, 0.12, 0.05, 0.08, "EC_Trim", bottom=False, chamfer=0.01)
        wbox(mb, u0, u1, 0.84, 0.88, 0.0, 0.08, "EC_Gold", bottom=False, chamfer=0.012)
        wbox(mb, u0, u1, 3.05, 3.1, 0.0, 0.07, "EC_Gold", bottom=False, chamfer=0.012)
        wbox(mb, u0, u1, 3.1, 3.48, 0.002, 0.03, "EC_Verde", bottom=False)
        wbox(mb, u0, u1, 3.48, RH, 0.0, 0.2, "EC_Trim", bottom=True, chamfer=0.06)
        if q >= 1 and gems:
            n = max(1, int((u1 - u0) / 0.5))
            for k in range(n):
                gu = u0 + (u1 - u0) * (k + 0.5) / n
                gem(mb, gu, 3.29, 0.06, 0.09, w0=0.03, proud=0.035, rim=0.015)

    def framed(cu_, half, v0=1.05, v1=2.9, tall=0.46):
        """A panel framed in gold on the wall, a long stone at its middle."""
        pts = []
        u0_, u1_ = cu_ - half, cu_ + half
        for a, b in (((u0_, v0), (u1_, v0)), ((u1_, v0), (u1_, v1)), ((u1_, v1), (u0_, v1)), ((u0_, v1), (u0_, v0))):
            pts += [(a[0] + (b[0] - a[0]) * t / 3, a[1] + (b[1] - a[1]) * t / 3) for t in range(3)]
        sweep(mb, pts, [(-0.025, 0.0), (-0.015, 0.04), (0.015, 0.04), (0.025, 0.0)], "EC_Gold", smooth=False)
        inner = []
        i0, i1, j0, j1 = u0_ + 0.09, u1_ - 0.09, v0 + 0.09, v1 - 0.09
        for a, b in (((i0, j0), (i1, j0)), ((i1, j0), (i1, j1)), ((i1, j1), (i0, j1)), ((i0, j1), (i0, j0))):
            inner += [(a[0] + (b[0] - a[0]) * t / 3, a[1] + (b[1] - a[1]) * t / 3) for t in range(3)]
        sweep(mb, inner, [(-0.01, 0.0), (-0.006, 0.014), (0.006, 0.014), (0.01, 0.0)], "EC_Gold", smooth=False)
        gem(mb, cu_, (v0 + v1) / 2, tall * 0.43, tall, proud=0.12, rim=0.05)

    # North wall, with its bed and shelf.
    mb.push(wall(cx, RZ1, FLOOR, 0.0, -1.0))
    panelled(-hx, hx)
    framed(-0.42, 0.62, tall=0.4)
    mb.pop()
    # South wall.
    mb.push(wall(cx, RZ0, FLOOR, 0.0, 1.0))
    panelled(-hx, hx)
    # Framed panels on it, with a mirror's worth of gem.
    for cu_ in (-0.6, 1.9):
        framed(cu_, 0.95)
    mb.pop()
    # East wall: the door to the hall.
    door_y = 77.0
    mb.push(wall(RX1, RCY, FLOOR, -1.0, 0.0))
    # u runs along -y here: (RCY - y).
    d = (RCY - door_y)
    panelled(-hy, d - 1.01)
    panelled(d + 1.01, hy)
    framed(d - 1.86, 0.5, tall=0.4)
    framed(d + 1.86, 0.5, tall=0.4)
    wbox(mb, d - 1.01, d + 1.01, 2.26, 3.5, 0.0, 0.002, "EC_Jade", bottom=False)
    wbox(mb, d - 1.0, d + 1.0, 3.05, 3.1, 0.0, 0.07, "EC_Gold", bottom=False, chamfer=0.012)
    wbox(mb, d - 1.0, d + 1.0, 3.48, RH, 0.0, 0.2, "EC_Trim", bottom=True, chamfer=0.06)
    frame = [(d + 1.0, 0.0), (d + 1.0, 1.13), (d + 1.0, 2.26), (d, 2.26), (d - 1.0, 2.26), (d - 1.0, 1.13), (d - 1.0, 0.0)]
    sweep(mb, frame, [(0.0, 0.0), (0.0, 0.1), (0.1, 0.14), (0.2, 0.0)], "EC_Trim", closed=False, smooth=False)
    sweep(mb, frame, [(0.21, 0.0), (0.21, 0.06), (0.25, 0.06), (0.25, 0.0)], "EC_Gold", closed=False, smooth=False)
    gem(mb, d, 2.72, 0.12, 0.2, proud=0.08, rim=0.03)
    mb.pop()
    # West wall: the window, flowers on its sill.
    mb.push(wall(RX0, RCY, FLOOR, 1.0, 0.0))
    # u runs along +y; the window at the wall's middle.
    wh = arch(2.0, 1.0, 2.5, 3.0, "keel", n=14)
    opening(mb, -1.5, 1.5, 0.88, 3.05, wh, 0.3, "EC_Jade", "EC_Verde", glass=None)
    tile = 3.0
    mb.face([mb.v(p[0], p[1], -0.3) for p in wh], "EC_Mosaic", uv=[(p[0] / tile + 0.1, p[1] / tile) for p in wh])
    sweep(mb, wh, [(0.0, 0.0), (0.0, 0.08), (0.08, 0.13), (0.18, 0.13), (0.24, 0.0)], "EC_Trim", smooth=False)
    sweep(mb, wh, [(0.25, 0.0), (0.25, 0.06), (0.29, 0.06), (0.29, 0.0)], "EC_Gold", smooth=False)
    tracery(mb, 2.0, 1.0, 2.5, 3.0, "keel", 0.3, q, bars=3)
    gem(mb, 0.0, 1.78, 0.2, 0.56, w0=-0.3, proud=0.2, rim=0.05)
    for s_ in (-1, 1):
        gem(mb, s_ * 1.2, 2.82, 0.07, 0.13, proud=0.06, rim=0.02)
        gem(mb, s_ * 1.4, 1.85, 0.05, 0.16, proud=0.05, rim=0.015)
    panelled(-hy, -1.5)
    panelled(1.5, hy)
    wbox(mb, -1.5, 1.5, 0.0, 0.88, 0.0, 0.002, "EC_Jade", bottom=False)
    wbox(mb, -1.5, 1.5, 0.0, 0.84, 0.002, 0.05, "EC_Verde", bottom=False, chamfer=0.012)
    wbox(mb, -1.5, 1.5, 0.0, 0.12, 0.05, 0.08, "EC_Trim", bottom=False, chamfer=0.01)
    wbox(mb, -1.5, 1.5, 0.84, 0.88, 0.0, 0.08, "EC_Gold", bottom=False, chamfer=0.012)
    wbox(mb, -1.5, 1.5, 3.05, 3.5, 0.0, 0.002, "EC_Jade", bottom=False)
    wbox(mb, -1.5, 1.5, 3.05, 3.1, 0.0, 0.07, "EC_Gold", bottom=False, chamfer=0.012)
    wbox(mb, -1.5, 1.5, 3.48, RH, 0.0, 0.2, "EC_Trim", bottom=True, chamfer=0.06)
    # The sill and the flowers (book XI: 'Beautiful green flowers stood in the windows').
    wbox(mb, -1.14, 1.14, 0.94, 1.008, -0.3, 0.14, "EC_Trim", chamfer=0.02)
    wbox(mb, -0.96, 0.96, 1.008, 1.18, -0.2, 0.1, "EC_Verde", bottom=False, chamfer=0.02)
    wbox(mb, -0.96, 0.96, 1.06, 1.09, 0.1, 0.112, "EC_Gold", bottom=False)
    mb.pop()
    # Silk at it, on a gold rod, held back either side of the frame.
    rod_x, rod_z = RX0 + 0.17, FLOOR + 3.17
    _tube(mb, [(rod_x, RCY - 1.42 + 2.84 * k / 8, rod_z) for k in range(9)], [0.018] * 9, "EC_Gold", sides=8)
    for s_ in (-1.0, 1.0):
        knob = [(0.0, 0.018), (0.01, 0.028), (0.03, 0.02), (0.06, 0.04), (0.09, 0.046), (0.12, 0.034), (0.15, 0.002)]
        _tube(mb, [(rod_x, RCY + s_ * (1.42 + d), rod_z) for d, _ in knob], [r for _, r in knob], "EC_Gold", sides=10)
        _drape(mb, RX0 + 0.11, RCY + s_ * 1.34, 1.0, 0.0, -s_, 0.56, rod_z - 0.02, FLOOR + 0.05, FLOOR + 1.3, folds=6.0, depth=0.022, outer="EC_Silk", inner="EC_Silk")
    # The stems and blooms, in world space.
    wx = RX0 + 0.0
    for i in range(16 if q >= 1 else 6):
        t = (i + 0.5) / 16
        yy = RCY - 0.88 + 1.76 * t + 0.03 * sin(i * 2.3)
        xx = wx + 0.03 * sin(i * 3.1)
        h = 0.3 + 0.2 * abs(sin(i * 1.7))
        z = FLOOR + 1.16
        _tube(mb, [(xx, yy, z), (xx + 0.015, yy, z + h * 0.5), (xx + 0.03 * sin(i), yy + 0.02, z + h)], [0.009, 0.007, 0.005], "EC_Leaf", sides=4)
        # A bloom: six petals round a gold eye.
        bx, by, bz = xx + 0.03 * sin(i), yy + 0.02, z + h
        lathe(mb, P("EC_Jade" if i % 3 == 0 else "EC_Silk").to(0.0, -0.035).to(0.03, -0.022).to(0.06, 0.0).to(0.062, 0.012).to(0.03, 0.012).to(0.0, 0.006), 24, bx, by, bz, rf=lambda th, zz: 1.0 + 0.36 * cos(6.0 * th))
        lathe(mb, P("EC_Gold").to(0.016, 0.006).to(0.018, 0.016).to(0.0, 0.026), 8, bx, by, bz)
        for s_ in (-1, 1):
            lz = z + h * (0.3 + 0.25 * (s_ + 1))
            _tube(mb, [(xx, yy, lz), (xx + 0.012, yy + s_ * 0.05, lz + 0.03), (xx + 0.012, yy + s_ * 0.11, lz + 0.01)], [0.016, 0.022, 0.003], "EC_Leaf", sides=4)
    # The ceiling: coffers round a rose, a small lamp.
    z = FLOOR + RH - 0.001
    _toward(mb, [(RX0, RZ0, z), (RX1, RZ0, z), (RX1, RZ1, z), (RX0, RZ1, z)], "EC_Verde", (cx, RCY, 0.0))
    for i in range(1, 5):
        xx = RX0 + (RX1 - RX0) * i / 5
        _box(mb, xx - 0.03, xx + 0.03, RZ0, RZ1, z - 0.075, z - 0.006, "EC_Trim")
    for j in range(1, 4):
        yy = RZ0 + (RZ1 - RZ0) * j / 4
        _box(mb, RX0, RX1, yy - 0.03, yy + 0.03, z - 0.08, z - 0.003, "EC_Trim")
    if q >= 1:
        for i in range(5):
            for j in range(4):
                xx = RX0 + (RX1 - RX0) * (i + 0.5) / 5
                yy = RZ0 + (RZ1 - RZ0) * (j + 0.5) / 4
                _frame_on(mb, (xx, yy, z), (1.0, 0.0, 0.0), (0.0, -1.0, 0.0), (0.0, 0.0, -1.0))
                gem(mb, 0.0, 0.0, 0.11, 0.11, proud=0.05, rim=0.03)
                mb.pop()
    lathe(mb, P("EC_Gold").to(0.0, z - 0.72).to(0.12, z - 0.66).to(0.2, z - 0.55).to(0.2, z - 0.5).to(0.04, z - 0.42).to(0.02, z - 0.08).to(0.1, z - 0.05).to(0.1, z), 10, cx, RCY, 0.0)
    for k in range(6):
        a = tau * k / 6
        lathe(mb, P("EC_Emerald").to(0.0, z - 0.86).to(0.035, z - 0.76).to(0.035, z - 0.66).to(0.0, z - 0.58), 6, cx + 0.2 * cos(a), RCY + 0.2 * sin(a), 0.0, flat=True)
    # A rug, with a gold line and a gem-pattern border.
    fz = FLOOR + 0.018
    rx0, rx1, ry0, ry1 = -16.9, -11.2, 76.3, 79.3
    _toward(mb, [(rx0, ry0, fz), (rx1, ry0, fz), (rx1, ry1, fz), (rx0, ry1, fz)], "EC_Cloth", (cx, RCY, 5.0))
    line_z = fz + 0.005
    for (a0, a1, b0, b1) in ((rx0 + 0.16, rx1 - 0.16, ry0 + 0.14, ry0 + 0.17), (rx0 + 0.16, rx1 - 0.16, ry1 - 0.17, ry1 - 0.14), (rx0 + 0.14, rx0 + 0.17, ry0 + 0.14, ry1 - 0.14), (rx1 - 0.17, rx1 - 0.14, ry0 + 0.14, ry1 - 0.14)):
        _toward(mb, [(a0, b0, line_z), (a1, b0, line_z), (a1, b1, line_z), (a0, b1, line_z)], "EC_Gold", (cx, RCY, 5.0))
    rug_y = (ry0 + ry1) / 2
    loz = [(cx, rug_y - 1.0), (cx + 1.6, rug_y), (cx, rug_y + 1.0), (cx - 1.6, rug_y)]
    for a_, b_ in zip(loz, loz[1:] + loz[:1]):
        dx, dy = b_[0] - a_[0], b_[1] - a_[1]
        ln = sqrt(dx * dx + dy * dy)
        nx, ny = -dy / ln * 0.018, dx / ln * 0.018
        _toward(mb, [(a_[0] - nx, a_[1] - ny, line_z), (b_[0] - nx, b_[1] - ny, line_z), (b_[0] + nx, b_[1] + ny, line_z), (a_[0] + nx, a_[1] + ny, line_z)], "EC_Gold", (cx, RCY, 5.0))
    _bed(mb, q)
    _wardrobe(mb, q)
    _shelf(mb, q)
    # A little table by the bed, a lamp on it.
    tx, ty = -14.95, 79.25
    lathe(mb, P("EC_Gold").to(0.0, 0.0).to(0.16, 0.0).to(0.16, 0.02).to(0.03, 0.05).to(0.025, 0.56).to(0.05, 0.6).m("EC_Verde").to(0.26, 0.6).to(0.27, 0.62).to(0.26, 0.64).to(0.0, 0.64), 14, tx, ty, FLOOR)
    lathe(mb, P("EC_Gold").to(0.0, 0.64).to(0.06, 0.64).to(0.02, 0.68).to(0.02, 0.76), 8, tx, ty, FLOOR)
    lathe(mb, P("EC_Emerald").to(0.02, 0.76).to(0.07, 0.82).brk().to(0.07, 0.9).brk().to(0.0, 0.95), 6, tx, ty, FLOOR, flat=True)
    return mb
