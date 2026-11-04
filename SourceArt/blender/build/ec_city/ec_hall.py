"""Inside the palace (book XI): the great hall, 'a big room with a green carpet and lovely green furniture set with emeralds', and the guest room, 'a sweet little room' with its bed,
its tiny perfume fountain, flowers in the window, a shelf of green books and a wardrobe full of green gowns. Kit x, y = Unity x, z. The old boxes stay as colliders. Faces not made by
the wall-space helpers go through _toward, which winds them to look at a given point, so nothing here can be drawn inside out."""
from math import pi, tau, sin, cos, sqrt
from ec_kit import MB, P, lathe, wall, wbox, arch, arch_top, between, sweep, gem, ribbon, spiral, frieze, finial, rect_plan, plan_sweep, cap, opening, frame_profile, ccw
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


def _bay_window(mb, u0, u1, v0, v1, q, lights=1):
    """A wall's bay with a tall arched light in it, gold round it, a gem at its head."""
    cu = (u0 + u1) / 2
    width = min(u1 - u0 - 1.1, 3.4)
    top = v1 - 0.28
    hole = arch(width, v0 + 0.25, top - width * 0.62, top, "lancet", n=10, cu=cu)
    opening(mb, u0, u1, v0, v1, hole, 0.28, "EC_Jade", "EC_Verde", glass=None)
    tile = 6.0
    mb.face([mb.v(p[0], p[1], -0.28) for p in hole], "EC_Mosaic", uv=[(p[0] / tile + 0.31, p[1] / tile) for p in hole])
    sweep(mb, hole, [(0.0, 0.0), (0.0, 0.08), (0.1, 0.13), (0.2, 0.13), (0.26, 0.0)], "EC_Trim", smooth=False)
    sweep(mb, hole, [(0.27, 0.0), (0.27, 0.05), (0.31, 0.05), (0.31, 0.0)], "EC_Gold", smooth=False)
    gem(mb, cu, (v0 + 0.25 + top - width * 0.62) / 2 + 0.2, 0.3, 0.86, w0=-0.28, proud=0.2, rim=0.07)
    if q >= 1:
        for s_ in (-1, 1):
            sweep(mb, [(cu + s_ * width * 0.28, v0 + 0.25), (cu + s_ * width * 0.28, v0 + 1.4), (cu + s_ * width * 0.28, top - width * 0.7)], [(-0.016, -0.28), (-0.01, -0.22), (0.01, -0.22), (0.016, -0.28)], "EC_Gold", closed=False, smooth=False)
        for vv in (v0 + 0.8, (v0 + v1) / 2, v1 - 1.1):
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
            wbox(mb, u0, d0, 0.0, 3.1, 0.0, 0.002, "EC_Jade", bottom=False)
            wbox(mb, d1, u1, 0.0, 3.1, 0.0, 0.002, "EC_Jade", bottom=False)
            wbox(mb, d0, d1, door_h, 3.1, 0.0, 0.002, "EC_Jade", bottom=False)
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
            _bay_window(mb, u0, u1, 3.1, BEAM0, q)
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
            if j % 2 == 0:
                _box(mb, x0, x1, y - 0.05, y + 0.05, z - 0.14, z, "EC_Trim")
        for i in range(1, count):
            xx = x0 + (x1 - x0) * i / count
            _box(mb, xx - 0.05, xx + 0.05, Y0, Y1, z - 0.14, z, "EC_Trim")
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
    lathe(mb, P("EC_Gold").to(0.0, z).to(0.1, z - 0.05).to(0.14, z - 0.22).to(0.1, z - 0.42).to(0.05, z - 0.5).to(0.0, z - 0.8), 10, x, y, 0.0)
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
    _box(mb, x0, x1, y0, y1, z + 0.26, z + 0.36, "EC_Verde")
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

    def line(a_, b_, w=0.016):
        dx, dy = b_[0] - a_[0], b_[1] - a_[1]
        ln = sqrt(dx * dx + dy * dy)
        nx, ny = -dy / ln * w, dx / ln * w
        _toward(mb, [(a_[0] - nx, a_[1] - ny, z), (b_[0] - nx, b_[1] - ny, z), (b_[0] + nx, b_[1] + ny, z), (a_[0] + nx, a_[1] + ny, z)], "EC_Gold", cen)

    for x_ in (-2.7, 2.7):
        line((x_, y0 + 0.3), (x_, y1 - 0.3), 0.02)
    for y_ in (y0 + 0.3, y1 - 0.3):
        line((-2.7, y_), (2.7, y_), 0.02)
    y_ = y0 + 2.0
    while y_ < y1 - 1.6:
        loz = [(0.0, y_ - 1.5), (1.7, y_), (0.0, y_ + 1.5), (-1.7, y_)]
        for a_, b_ in zip(loz, loz[1:] + loz[:1]):
            line(a_, b_)
        inner = [(0.0, y_ - 0.9), (1.0, y_), (0.0, y_ + 0.9), (-1.0, y_)]
        for a_, b_ in zip(inner, inner[1:] + inner[:1]):
            line(a_, b_, 0.012)
        y_ += 3.3
    _chandelier(mb, 0.0, 76.0, FLOOR + CROWN - 0.1, q)
    _chandelier(mb, 0.0, 82.0, FLOOR + CROWN - 0.1, q)
    _chandelier(mb, 0.0, 88.0, FLOOR + CROWN - 0.1, q)
    return mb


# ---------------------------------------------------------------- The guest room

RX0, RX1, RZ0, RZ1 = -17.7, -10.3, 74.3, 79.7     # inside: x, then the y the kit runs along
RH = 3.7
RCY = (RZ0 + RZ1) / 2


def _gown(mb, x, y, z_top, width, q):
    """A dress on a hanger, facing along x: gold hook, bodice, a long full skirt."""
    n = 12 if q >= 1 else 6
    _tube(mb, [(x, y, z_top + 0.1), (x, y, z_top + 0.02), (x, y, z_top - 0.02)], [0.008] * 3, "EC_Gold", sides=4)
    # Squashed along x: a dress hangs flat.
    mb.push(lambda x_, y_, z_: (x + x_ * 0.42, y + y_, z_))
    lathe(mb, (P("EC_Cloth").to(0.03, z_top - 0.04).to(width * 0.5, z_top - 0.1).to(width * 0.42, z_top - 0.3).to(width * 0.32, z_top - 0.52).brk().m("EC_Gold").to(width * 0.34, z_top - 0.54).to(width * 0.34, z_top - 0.57).brk()
               .m("EC_Cloth").to(width * 0.42, z_top - 0.72).curve(lambda t: (width * (0.42 + 0.5 * t ** 0.8), z_top - 0.72 - 0.9 * t), 5).to(0.0, z_top - 1.62)), n, 0.0, 0.0, 0.0)
    mb.pop()


def _wardrobe(mb, q):
    """Against the south-west corner, doors to the east, one standing open on the gowns (book XI: 'a wardrobe full of green dresses, made of silk and satin and velvet')."""
    x0, x1, y0, y1 = -17.4, -16.8, 74.45, 75.95
    z = FLOOR
    top = z + 2.2
    plan_sweep(mb, rect_plan(x0, y0, x1, y1), P("EC_Trim").to(0.04, 0.0).to(0.04, 0.12).brk().to(0.0, 0.14).m("EC_Verde").to(0.0, 2.02).brk().m("EC_Gold").to(0.015, 2.02).to(0.015, 2.05).brk().m("EC_Trim").ogee(0.05, 0.08, 3).up(0.05).brk(), z)
    cap(mb, rect_plan(x0 - 0.065, y0 - 0.065, x1 + 0.065, y1 + 0.065), z + 2.2, "EC_Trim")
    # The crest.
    mb.push(wall(x1 + 0.066, (y0 + y1) / 2, z + 2.2, 1.0, 0.0))
    crest = [(-0.75 + 1.5 * i / 12, 0.26 * sin(pi * i / 12) ** 1.6) for i in range(13)]
    between(mb, -0.75, 0.75, [(-0.75, 0.0), (0.75, 0.0)], crest, "EC_Verde")
    gem(mb, 0.0, 0.11, 0.07, 0.09, proud=0.05, rim=0.02)
    mb.pop()
    # The north half is open: the inside, dark, and the gowns on a rail. The south half keeps its door.
    ym = (y0 + y1) / 2
    xf = x1 + 0.002
    _toward(mb, [(xf, ym, z + 0.16), (xf, y1 - 0.04, z + 0.16), (xf, y1 - 0.04, z + 2.0), (xf, ym, z + 2.0)], "EC_Deep", (5.0, ym, z + 1.0))
    mb.push(wall(xf, (y0 + ym) / 2, z, 1.0, 0.0))
    hw = (ym - y0) / 2 - 0.02
    wbox(mb, -hw, hw, 0.18, 2.0, 0.0, 0.025, "EC_Verde", bottom=False, chamfer=0.01)
    for inset, line in ((0.07, [(-0.02, 0.025), (-0.012, 0.05), (0.012, 0.05), (0.02, 0.025)]), (0.15, [(-0.012, 0.025), (-0.008, 0.04), (0.008, 0.04), (0.012, 0.025)])):
        pts = []
        u0_, u1_, v0_, v1_ = -hw + inset, hw - inset, 0.18 + inset, 2.0 - inset
        for a, b in (((u0_, v0_), (u1_, v0_)), ((u1_, v0_), (u1_, v1_)), ((u1_, v1_), (u0_, v1_)), ((u0_, v1_), (u0_, v0_))):
            pts += [(a[0] + (b[0] - a[0]) * t / 3, a[1] + (b[1] - a[1]) * t / 3) for t in range(3)]
        sweep(mb, pts, line, "EC_Gold", smooth=False)
    gem(mb, 0.0, 1.15, 0.07, 0.14, w0=0.025, proud=0.05, rim=0.018)
    mb.pop()
    # The open door: hinged at the north edge, standing straight out into the room.
    dy0, dy1 = y1 - 0.03, y1 + 0.0
    _box(mb, x1, x1 + hw * 2, dy0, dy1, z + 0.18, z + 2.0, "EC_Verde")
    _box(mb, x1 + hw * 2 - 0.1, x1 + hw * 2 - 0.08, dy0 - 0.012, dy0, z + 0.3, z + 1.88, "EC_Gold")
    _box(mb, x1 + 0.08, x1 + 0.1, dy0 - 0.012, dy0, z + 0.3, z + 1.88, "EC_Gold")
    # The rail and the gowns stand a little out of the case: it is shallow, a dress is not.
    rx = x1 + 0.09
    _tube(mb, [(rx, ym + 0.02, z + 1.86), (rx, (ym + y1) / 2, z + 1.86), (rx, y1 - 0.03, z + 1.86)], [0.012] * 3, "EC_Gold", sides=5)
    for k, (gy, w) in enumerate(((ym + 0.15, 0.23), (ym + 0.36, 0.25), (ym + 0.56, 0.22))):
        _gown(mb, rx, gy, z + 1.84, w, q)
    if q >= 1:
        lathe(mb, P("EC_Gold").to(0.0, z + 2.26).to(0.04, z + 2.27).to(0.03, z + 2.3).to(0.0, z + 2.32), 6, (x0 + x1) / 2, ym, 0.0)


def _bed(mb, q):
    """Book XI: 'a soft comfortable bed that had sheets of green silk and a green velvet counterpane'. Its head on the north wall; four posts and a tester."""
    cx, cy = -16.0, 78.9
    x0, x1, y0, y1 = cx - 0.6, cx + 0.6, cy - 1.0, cy + 1.0
    z = FLOOR
    # The frame.
    _box(mb, x0, x1, y0, y1, z + 0.2, z + 0.38, "EC_Verde")
    _box(mb, x0 - 0.012, x1 + 0.012, y0 - 0.012, y1 + 0.012, z + 0.3, z + 0.33, "EC_Gold")
    # Silk, a soft mattress.
    plan_sweep(mb, rect_plan(x0 + 0.03, y0 + 0.03, x1 - 0.03, y1 - 0.03), P("EC_Jade").to(0.0, 0.0).to(0.015, 0.06).ovolo(-0.03, 0.05, 2), z + 0.38)
    cap(mb, rect_plan(x0 + 0.06, y0 + 0.06, x1 - 0.06, y1 - 0.06), z + 0.49, "EC_Jade")
    # The velvet counterpane, over the foot two-thirds, hanging down the sides, a gold edge on it.
    px0, px1 = x0 - 0.02, x1 + 0.02
    py0, py1 = y0 - 0.02, cy + 0.32
    ztop = z + 0.515
    hang = z + 0.24
    c_ = (cx, (py0 + py1) / 2, z + 0.3)
    _toward(mb, [(px0 + 0.05, py0 + 0.05, ztop), (px1 - 0.05, py0 + 0.05, ztop), (px1 - 0.05, py1, ztop), (px0 + 0.05, py1, ztop)], "EC_Cloth", (cx, cy, 5.0))
    for f, at in (([(px0, py0, hang), (px0, py1, hang), (px0 + 0.05, py1, ztop), (px0 + 0.05, py0 + 0.05, ztop)], (-30.0, cy, 1.0)),
                  ([(px1, py0, hang), (px1, py1, hang), (px1 - 0.05, py1, ztop), (px1 - 0.05, py0 + 0.05, ztop)], (0.0, cy, 1.0)),
                  ([(px0, py0, hang), (px1, py0, hang), (px1 - 0.05, py0 + 0.05, ztop), (px0 + 0.05, py0 + 0.05, ztop)], (cx, 60.0, 1.0))):
        _toward(mb, f, "EC_Cloth", at)
    _box(mb, px0 + 0.03, px1 - 0.03, py1 - 0.03, py1, z + 0.49, ztop + 0.006, "EC_Jade")
    for f, at in (([(px0, py0, hang), (px0, py1, hang), (px0, py1, hang + 0.03), (px0, py0, hang + 0.03)], (-30.0, cy, 1.0)),
                  ([(px1, py0, hang), (px1, py1, hang), (px1, py1, hang + 0.03), (px1, py0, hang + 0.03)], (0.0, cy, 1.0))):
        shifted = [(p[0] + (-0.002 if at[0] < cx else 0.002), p[1], p[2]) for p in f]
        _toward(mb, shifted, "EC_Gold", at)
    # Pillows.
    for dx in (-0.27, 0.27):
        mb.push(lambda x_, y_, z_, dx=dx: (cx + dx + x_ * 1.25, cy + 0.68 + y_ * 0.66, z_))
        lathe(mb, P("EC_Jade").to(0.0, z + 0.49).to(0.17, z + 0.51).to(0.22, z + 0.58).to(0.17, z + 0.65).to(0.0, z + 0.67), 10, 0.0, 0.0, 0.0)
        mb.pop()
    # The headboard, gold and a gem; four posts; a tester with its curtain and its gold fringe.
    mb.push(wall(cx, y1 + 0.0, z, 0.0, -1.0))
    hb = [(-0.6 + 1.2 * i / 14, 0.95 + 0.42 * sin(pi * i / 14) ** 0.8) for i in range(15)]
    between(mb, -0.6, 0.6, [(-0.6, 0.2), (0.6, 0.2)], hb, "EC_Verde")
    sweep(mb, list(reversed(hb)), [(-0.05, 0.0), (-0.05, 0.05), (0.0, 0.05), (0.03, 0.0)], "EC_Gold", closed=False, smooth=False)
    gem(mb, 0.0, 1.0, 0.11, 0.18, proud=0.07, rim=0.03)
    for u in (-0.36, 0.36):
        gem(mb, u, 0.92, 0.05, 0.09, proud=0.04, rim=0.015)
    mb.pop()
    post_top = z + 2.72
    for px, py in ((x0, y0), (x1, y0), (x0, y1), (x1, y1)):
        lathe(mb, (P("EC_Gold").to(0.05, z).to(0.05, z + 0.04).to(0.032, z + 0.08).m("EC_Verde").to(0.04, z + 0.2).to(0.04, z + 0.5).brk().m("EC_Gold").torus(0.012, 0.04, 2).m("EC_Verde").to(0.026, z + 0.6).to(0.022, post_top - 0.06).brk().m("EC_Gold").to(0.035, post_top - 0.03).to(0.035, post_top)), 8, px, py, 0.0)
    tz = post_top
    rect = [(x0 - 0.02, y0 - 0.02), (x1 + 0.02, y0 - 0.02), (x1 + 0.02, y1 + 0.02), (x0 - 0.02, y1 + 0.02)]
    plan_sweep(mb, rect, P("EC_Trim").to(0.0, 0.0).to(0.03, 0.03).to(0.03, 0.12).brk().m("EC_Gold").to(0.035, 0.12).to(0.035, 0.15).brk().m("EC_Trim").to(0.0, 0.18), tz)
    cap(mb, rect, tz + 0.18, "EC_Trim")
    _toward(mb, rect and [(x0 - 0.02, y0 - 0.02, tz), (x1 + 0.02, y0 - 0.02, tz), (x1 + 0.02, y1 + 0.02, tz), (x0 - 0.02, y1 + 0.02, tz)], "EC_Cloth", (cx, cy, 0.0))
    # Curtains drawn back to the head posts: gathered, in folds.
    for side_x in (x0, x1):
        n = 10
        for i in range(n):
            t0, t1 = i / n, (i + 1) / n
            ax = side_x + 0.012 * sin(t0 * 14)
            bx = side_x + 0.012 * sin(t1 * 14)
            yy0, yy1 = y1 - 0.34 * t0, y1 - 0.34 * t1
            zlow = z + 0.42
            f = [(ax, yy0, tz), (bx, yy1, tz), (bx, yy1, zlow + 0.2 * t1), (ax, yy0, zlow + 0.2 * t0)]
            _toward(mb, f, "EC_Cloth", (-30.0 if side_x == x0 else 0.0, y1, 1.0))
            _toward(mb, [(p[0] + (0.003 if side_x == x0 else -0.003), p[1], p[2]) for p in f], "EC_Jade", (0.0 if side_x == x0 else -30.0, y1, 1.0))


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
            wbox(mb, u + 0.004, u + th - 0.004, v + h * 0.72, v + h * 0.8, 0.169, 0.172, "EC_Gold", bottom=False)
            u += th + 0.004
    mb.pop()


def guest_room(name, q=2):
    mb = MB(name)
    cx = (RX0 + RX1) / 2
    hx = (RX1 - RX0) / 2
    hy = (RZ1 - RZ0) / 2

    def panelled(u0, u1, gems=True):
        """A length of wall: a dado, a field framed in gold, a frieze and a cove. In the current wall space."""
        wbox(mb, u0, u1, 0.0, RH, 0.0, 0.002, "EC_Jade", bottom=False)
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

    # North wall, with its bed and shelf.
    mb.push(wall(cx, RZ1, FLOOR, 0.0, -1.0))
    panelled(-hx, hx)
    mb.pop()
    # South wall.
    mb.push(wall(cx, RZ0, FLOOR, 0.0, 1.0))
    panelled(-hx, hx)
    # Framed panels on it, with a mirror's worth of gem.
    for cu_ in (-1.6, 1.4):
        pts = []
        u0_, u1_, v0_, v1_ = cu_ - 0.95, cu_ + 0.95, 1.05, 2.9
        for a, b in (((u0_, v0_), (u1_, v0_)), ((u1_, v0_), (u1_, v1_)), ((u1_, v1_), (u0_, v1_)), ((u0_, v1_), (u0_, v0_))):
            pts += [(a[0] + (b[0] - a[0]) * t / 3, a[1] + (b[1] - a[1]) * t / 3) for t in range(3)]
        sweep(mb, pts, [(-0.025, 0.0), (-0.015, 0.04), (0.015, 0.04), (0.025, 0.0)], "EC_Gold", smooth=False)
        gem(mb, cu_, 1.98, 0.2, 0.46, proud=0.12, rim=0.05)
    mb.pop()
    # East wall: the door to the hall.
    door_y = 77.0
    mb.push(wall(RX1, RCY, FLOOR, -1.0, 0.0))
    # u runs along -y here: (RCY - y).
    d = (RCY - door_y)
    panelled(-hy, d - 1.0)
    panelled(d + 1.0, hy)
    wbox(mb, d - 1.0, d + 1.0, 2.26, RH, 0.0, 0.002, "EC_Jade", bottom=False)
    wbox(mb, d - 1.0, d + 1.0, 3.05, 3.1, 0.0, 0.07, "EC_Gold", bottom=False, chamfer=0.012)
    wbox(mb, d - 1.0, d + 1.0, 3.48, RH, 0.0, 0.2, "EC_Trim", bottom=True, chamfer=0.06)
    frame = [(d + 1.0, 0.0), (d + 1.0, 1.13), (d + 1.0, 2.26), (d, 2.26), (d - 1.0, 2.26), (d - 1.0, 1.13), (d - 1.0, 0.0)]
    sweep(mb, frame, [(0.0, 0.0), (0.0, 0.1), (0.1, 0.14), (0.2, 0.0)], "EC_Trim", closed=False, smooth=False)
    sweep(mb, frame, [(0.21, 0.0), (0.21, 0.05), (0.25, 0.05), (0.25, 0.0)], "EC_Gold", closed=False, smooth=False)
    gem(mb, d, 2.72, 0.12, 0.2, proud=0.08, rim=0.03)
    mb.pop()
    # West wall: the window, flowers on its sill.
    mb.push(wall(RX0, RCY, FLOOR, 1.0, 0.0))
    # u runs along +y; the window at the wall's middle.
    wh = arch(2.0, 1.0, 2.5, 3.0, "keel", n=10)
    opening(mb, -1.5, 1.5, 0.88, 3.05, wh, 0.3, "EC_Jade", "EC_Verde", glass=None)
    tile = 3.0
    mb.face([mb.v(p[0], p[1], -0.3) for p in wh], "EC_Mosaic", uv=[(p[0] / tile + 0.1, p[1] / tile) for p in wh])
    sweep(mb, wh, [(0.0, 0.0), (0.0, 0.06), (0.08, 0.1), (0.16, 0.0)], "EC_Trim", smooth=False)
    sweep(mb, wh, [(0.17, 0.0), (0.17, 0.04), (0.2, 0.04), (0.2, 0.0)], "EC_Gold", smooth=False)
    for u in (-0.34, 0.34):
        wbox(mb, u - 0.012, u + 0.012, 1.0, 2.9, -0.3, -0.26, "EC_Gold", bottom=False)
    wbox(mb, -1.0, 1.0, 2.02, 2.04, -0.3, -0.26, "EC_Gold", bottom=False)
    panelled(-hy, -1.5)
    panelled(1.5, hy)
    wbox(mb, -1.5, 1.5, 0.0, 0.88, 0.0, 0.002, "EC_Jade", bottom=False)
    wbox(mb, -1.5, 1.5, 0.0, 0.84, 0.002, 0.05, "EC_Verde", bottom=False, chamfer=0.012)
    wbox(mb, -1.5, 1.5, 0.0, 0.12, 0.05, 0.08, "EC_Trim", bottom=False, chamfer=0.01)
    wbox(mb, -1.5, 1.5, 0.84, 0.88, 0.0, 0.08, "EC_Gold", bottom=False, chamfer=0.012)
    wbox(mb, -1.5, 1.5, 3.05, RH, 0.0, 0.002, "EC_Jade", bottom=False)
    wbox(mb, -1.5, 1.5, 3.05, 3.1, 0.0, 0.07, "EC_Gold", bottom=False, chamfer=0.012)
    wbox(mb, -1.5, 1.5, 3.48, RH, 0.0, 0.2, "EC_Trim", bottom=True, chamfer=0.06)
    # The sill and the flowers (book XI: 'Beautiful green flowers stood in the windows').
    wbox(mb, -1.14, 1.14, 0.94, 1.0, -0.3, 0.14, "EC_Trim", chamfer=0.02)
    wbox(mb, -0.96, 0.96, 1.0, 1.18, -0.2, 0.1, "EC_Verde", bottom=False, chamfer=0.02)
    wbox(mb, -0.96, 0.96, 1.06, 1.09, 0.1, 0.112, "EC_Gold", bottom=False)
    mb.pop()
    # The stems and blooms, in world space.
    wx = RX0 + 0.0
    for i in range(16 if q >= 1 else 6):
        t = (i + 0.5) / 16
        yy = RCY - 0.88 + 1.76 * t + 0.03 * sin(i * 2.3)
        xx = wx + 0.03 * sin(i * 3.1)
        h = 0.3 + 0.2 * abs(sin(i * 1.7))
        z = FLOOR + 1.16
        _tube(mb, [(xx, yy, z), (xx + 0.015, yy, z + h * 0.5), (xx + 0.03 * sin(i), yy + 0.02, z + h)], [0.009, 0.007, 0.005], "EC_Leaf", sides=4)
        lathe(mb, P("EC_Jade" if i % 3 == 0 else "EC_Emerald").to(0.0, -0.03).to(0.05, 0.0).to(0.035, 0.025).to(0.0, 0.03), 6, xx + 0.03 * sin(i), yy + 0.02, z + h, flat=True)
        for s_ in (-1, 1):
            lz = z + h * (0.3 + 0.25 * (s_ + 1))
            _tube(mb, [(xx, yy, lz), (xx + 0.012, yy + s_ * 0.05, lz + 0.03), (xx + 0.012, yy + s_ * 0.11, lz + 0.01)], [0.016, 0.022, 0.003], "EC_Leaf", sides=4)
    # The ceiling: coffers round a rose, a small lamp.
    z = FLOOR + RH - 0.001
    _toward(mb, [(RX0, RZ0, z), (RX1, RZ0, z), (RX1, RZ1, z), (RX0, RZ1, z)], "EC_Verde", (cx, RCY, 0.0))
    for i in range(1, 5):
        xx = RX0 + (RX1 - RX0) * i / 5
        _box(mb, xx - 0.03, xx + 0.03, RZ0, RZ1, z - 0.08, z, "EC_Trim")
    for j in range(1, 4):
        yy = RZ0 + (RZ1 - RZ0) * j / 4
        _box(mb, RX0, RX1, yy - 0.03, yy + 0.03, z - 0.08, z, "EC_Trim")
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
    rx0, rx1, ry0, ry1 = -16.9, -11.2, 75.0, 79.0
    _toward(mb, [(rx0, ry0, fz), (rx1, ry0, fz), (rx1, ry1, fz), (rx0, ry1, fz)], "EC_Cloth", (cx, RCY, 5.0))
    line_z = fz + 0.002
    for (a0, a1, b0, b1) in ((rx0 + 0.16, rx1 - 0.16, ry0 + 0.14, ry0 + 0.17), (rx0 + 0.16, rx1 - 0.16, ry1 - 0.17, ry1 - 0.14), (rx0 + 0.14, rx0 + 0.17, ry0 + 0.14, ry1 - 0.14), (rx1 - 0.17, rx1 - 0.14, ry0 + 0.14, ry1 - 0.14)):
        _toward(mb, [(a0, b0, line_z), (a1, b0, line_z), (a1, b1, line_z), (a0, b1, line_z)], "EC_Gold", (cx, RCY, 5.0))
    loz = [(cx, RCY - 1.2), (cx + 1.6, RCY), (cx, RCY + 1.2), (cx - 1.6, RCY)]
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
