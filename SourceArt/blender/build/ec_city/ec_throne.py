"""The Throne Room (book XI): 'a big, round room with a high arched roof, and the walls and ceiling and floor were covered with large emeralds set closely together. In the center of
the roof was a great light, as bright as the sun.' ART-162 for its order, ART-163 for the throne. Kit x, y = Unity x, z. The old slabs stay as its colliders and shadow."""
from math import pi, tau, sin, cos, sqrt, tan, atan2
from ec_kit import MB, P, lathe, wall, wbox, arch, arch_top, between, sweep, gem, ribbon, frieze, finial, rect_plan, plan_sweep, cap, ccw
from ec_props import _tube
from ec_hall import _toward, _box, _frame_on

CX, CY = 0.0, 105.0
FLOOR = 0.14
R = 11.7
BAYS = 16
S = 2 * R * tan(pi / BAYS)
ENT0, ENT1 = 8.3, 9.2       # the entablature, from the floor
EAVE = 12.0                 # the wall's top, where the dome starts
DOME_TOP = 18.2             # the dome's crown, were it not open for the light
OCULUS = 2.3
DOOR_HALF, DOOR_TOP = 2.75, 7.3
THRONE_Y = 113.0


def _bay_space(k, r=R):
    a = tau * k / BAYS
    return wall(CX + r * sin(a), CY + r * cos(a), FLOOR, -sin(a), -cos(a))


def _studs(mb, u0, u1, v0, v1, pitch, rw, rh, w0=0.0, proud=0.07, rim=0.018):
    """Large emeralds set closely together: a lattice of them over a stretch of wall."""
    rows = max(1, int((v1 - v0) / (pitch * 0.72)))
    cols = max(1, int((u1 - u0) / pitch))
    du = (u1 - u0) / cols
    dv = (v1 - v0) / rows
    for j in range(rows):
        odd = j % 2
        for i in range(cols + (0 if odd else 1) - (0 if odd else 1)):
            u = u0 + du * (i + 0.5) + (0.0 if not odd else 0.0)
            if odd and i == cols - 1:
                continue
            u = u + (du / 2 if odd else 0.0)
            gem(mb, u, v0 + dv * (j + 0.5), rw, rh, w0=w0, proud=proud, rim=rim)


def _bay(mb, k, q):
    door = k == BAYS // 2
    mb.push(_bay_space(k))
    h = S / 2
    pier = 0.46
    if door:
        hole = [(-DOOR_HALF, 0.0), (DOOR_HALF, 0.0), (DOOR_HALF, DOOR_TOP - 0.01), (DOOR_HALF - 0.01, DOOR_TOP), (-DOOR_HALF + 0.01, DOOR_TOP), (-DOOR_HALF, DOOR_TOP - 0.01)]
        wbox(mb, -h, -DOOR_HALF, 0.0, ENT0, 0.0, 0.002, "EC_Jade", bottom=False) if h > DOOR_HALF else None
        wbox(mb, DOOR_HALF, h, 0.0, ENT0, 0.0, 0.002, "EC_Jade", bottom=False) if h > DOOR_HALF else None
        wbox(mb, -h, h, DOOR_TOP, ENT0, 0.0, 0.002, "EC_Jade", bottom=False)
    else:
        # The dado, its gems; the great light, leaded, with a long emerald in it; the wall round it set with stones.
        wbox(mb, -h, h, 0.0, 1.15, 0.0, 0.08, "EC_Verde", bottom=False, chamfer=0.02)
        wbox(mb, -h, h, 0.0, 0.2, 0.08, 0.13, "EC_Trim", bottom=False, chamfer=0.02)
        wbox(mb, -h, h, 1.15, 1.22, 0.0, 0.14, "EC_Gold", bottom=False, chamfer=0.02)
        for i in range(5):
            gem(mb, -h + pier + (S - 2 * pier) * (i + 0.5) / 5, 0.68, 0.1, 0.16, w0=0.08, proud=0.06, rim=0.025)
        width = 2.05
        sill, spring, top = 1.65, 6.05, 7.75
        hole = arch(width, sill, spring, top, "lancet", n=10)
        left = [(-h, 1.22), (hole[0][0] - 1e-3, 1.22), (hole[0][0], sill)] + list(reversed(hole[2:])) + [(hole[1][0], sill), (hole[1][0] + 1e-3, 1.22), (h, 1.22)]
        left = sorted(left, key=lambda p: p[0])
        between(mb, -h, h, left, [(-h, ENT0), (h, ENT0)], "EC_Jade")
        between(mb, hole[0][0], hole[1][0], [(hole[0][0], 1.22), (hole[1][0], 1.22)], [(hole[0][0], sill), (hole[1][0], sill)], "EC_Jade")
        n = len(hole)
        f = [mb.v(p[0], p[1], 0.0) for p in hole]
        g = [mb.v(p[0], p[1], -0.34) for p in hole]
        for i in range(n):
            j = (i + 1) % n
            mb.face([f[i], f[j], g[j], g[i]], "EC_Verde")
        tile = 6.5
        mb.face([mb.v(p[0], p[1], -0.34) for p in hole], "EC_Mosaic", uv=[(p[0] / tile + 0.17 * (k % 5), p[1] / tile) for p in hole])
        sweep(mb, hole, [(0.0, 0.0), (0.0, 0.1), (0.1, 0.16), (0.22, 0.16), (0.3, 0.0)], "EC_Trim", smooth=False)
        sweep(mb, hole, [(0.31, 0.0), (0.31, 0.07), (0.36, 0.07), (0.36, 0.0)], "EC_Gold", smooth=False)
        gem(mb, 0.0, 4.2, 0.62, 2.1, w0=-0.34, proud=0.42, rim=0.09)
        if q >= 1:
            gem(mb, 0.0, 6.78, 0.22, 0.4, w0=-0.34, proud=0.2, rim=0.05)
            gem(mb, 0.0, 1.92, 0.14, 0.2, w0=-0.34, proud=0.14, rim=0.03)
        # The stones in the spandrels of the arch, high up beside its point.
        for s_ in (-1, 1):
            gem(mb, s_ * 1.15, 7.45, 0.16, 0.3, proud=0.1, rim=0.035)
    # Upper wall: above the entablature, set all over with stones.
    wbox(mb, -h, h, ENT1, EAVE - 0.2, 0.0, 0.002, "EC_Verde", bottom=False)
    if q >= 1:
        _studs(mb, -h + pier + 0.06, h - pier - 0.06, ENT1 + 0.1, EAVE - 0.22, 0.72, 0.2, 0.28, w0=0.002, proud=0.11, rim=0.03)
    # The entablature.
    wbox(mb, -h, h, ENT0, ENT1, 0.0, 0.3, "EC_Trim", chamfer=0.05)
    wbox(mb, -h, h, ENT0, ENT0 + 0.06, 0.3, 0.34, "EC_Gold", chamfer=0.02)
    frieze(mb, -h, h, ENT0 + 0.14, ENT1 - 0.14, q, wall_mat="EC_Verde", w0=0.3)
    wbox(mb, -h, h, ENT1 - 0.08, ENT1, 0.3, 0.44, "EC_Trim", chamfer=0.03)
    wbox(mb, -h, h, EAVE - 0.34, EAVE, 0.0, 0.34, "EC_Trim", chamfer=0.1)
    wbox(mb, -h, h, EAVE - 0.4, EAVE - 0.34, 0.0, 0.24, "EC_Gold", chamfer=0.02)
    # The pier at this bay's left edge, shared with the last: a marble shaft, gems up it, a gold capital, a stone crystal on a plinth before it.
    for u in (-h,):
        wbox(mb, u - pier, u + pier, 1.0, ENT0 - 0.62, 0.0, 0.3, "EC_Verde", bottom=False, chamfer=0.04)
        wbox(mb, u - pier - 0.05, u + pier + 0.05, ENT0 - 0.62, ENT0 - 0.56, 0.0, 0.36, "EC_Gold", bottom=False, chamfer=0.02)
        wbox(mb, u - pier - 0.04, u + pier + 0.04, ENT0 - 0.56, ENT0, 0.0, 0.42, "EC_Gold", bottom=False, chamfer=0.1)
        for vv, rw, rh in ((2.9, 0.2, 0.54), (4.35, 0.15, 0.28), (5.75, 0.2, 0.54)):
            gem(mb, u, vv, rw, rh, w0=0.3, proud=0.13, rim=0.05)
        # Up the wall above the entablature, a slim pier in the same line.
        wbox(mb, u - 0.26, u + 0.26, ENT1, EAVE - 0.4, 0.0, 0.18, "EC_Trim", bottom=False, chamfer=0.03)
        gem(mb, u, (ENT1 + EAVE) / 2 - 0.2, 0.1, 0.34, w0=0.18, proud=0.08, rim=0.03)
    mb.pop()


def _pier_foot(mb, k, q):
    """Before each pier: a plinth and a tall crystal of emerald. Not in the doorway."""
    a = tau * (k - 0.5) / BAYS
    # The pier's own line, between two bays.
    r_ = R / cos(pi / BAYS) - 0.62
    x, y = CX + r_ * sin(a), CY + r_ * cos(a)
    lathe(mb, (P("EC_Trim").to(0.52, 0.0).to(0.52, 0.2).brk().to(0.42, 0.26).to(0.36, 0.34).to(0.36, 0.86).brk().m("EC_Gold").to(0.44, 0.86).to(0.44, 0.92).brk().m("EC_Trim").to(0.48, 0.96).to(0.48, 1.08).to(0.3, 1.1)), 8, x, y, FLOOR, th0=pi / 8)
    lathe(mb, P("EC_Gold").to(0.26, 1.08).to(0.26, 1.14).to(0.2, 1.16), 6, x, y, FLOOR)
    lathe(mb, P("EC_Emerald").to(0.16, 1.14).to(0.27, 1.5).brk().to(0.25, 2.5).brk().to(0.0, 3.2), 6, x, y, FLOOR, flat=True)


def _dome(mb, q):
    """Sixteen gores, gold ribs, each gore set with large stones shrinking towards the light."""
    def on(k_angle, t, drop=0.0):
        # t: 0 at the eave, 1 at the oculus. A true dome of revolution.
        phi = t * atan2(DOME_TOP - EAVE, R)
        # A slightly pointed section: elliptical.
        rr = OCULUS + (R - OCULUS) * cos(t * pi / 2)
        z = EAVE + (DOME_TOP - EAVE) * sin(t * pi / 2)
        return (CX + (rr - drop) * sin(k_angle), CY + (rr - drop) * cos(k_angle), FLOOR + z - drop * 0.4)

    rows = 10 if q >= 1 else 5
    centre = (CX, CY, FLOOR + 3.0)
    for k in range(BAYS):
        a0, a1 = tau * (k - 0.5) / BAYS, tau * (k + 0.5) / BAYS
        am = tau * k / BAYS
        for j in range(rows):
            t0, t1 = j / rows, (j + 1) / rows
            _toward(mb, [on(a0, t0), on(a1, t0), on(a1, t1), on(a0, t1)], "EC_Verde", centre, smooth=True)
        # Large emeralds set closely together: as many as fit across the gore at each height, staggered, shrinking towards the light.
        span = a1 - a0
        for row, t in enumerate((0.05, 0.14, 0.23, 0.32, 0.41, 0.5, 0.59, 0.68, 0.77, 0.86)):
            rr = OCULUS + (R - OCULUS) * cos(t * pi / 2)
            width = rr * span
            size = 0.2 + 0.26 * (1.0 - t)
            count = max(1, int((width - 0.3) / (size * 1.9)))
            if q < 1 and row % 2:
                continue
            for c_ in range(count):
                of = (c_ + 0.5) / count - 0.5 + (0.0 if row % 2 == 0 or count == 1 else 0.25 / count)
                f_ = of * 0.92 + 0.5

                def chord(t_):
                    p_a, p_b = on(a0, t_), on(a1, t_)
                    return tuple(p_a[n_] + (p_b[n_] - p_a[n_]) * f_ for n_ in range(3))

                o = chord(t)
                p1 = chord(t + 0.02)
                vx, vy, vz = p1[0] - o[0], p1[1] - o[1], p1[2] - o[2]
                ln = sqrt(vx * vx + vy * vy + vz * vz)
                vx, vy, vz = vx / ln, vy / ln, vz / ln
                nx, ny, nz = centre[0] - o[0], centre[1] - o[1], centre[2] - o[2]
                d = nx * vx + ny * vy + nz * vz
                nx, ny, nz = nx - d * vx, ny - d * vy, nz - d * vz
                ln = sqrt(nx * nx + ny * ny + nz * nz)
                nx, ny, nz = nx / ln, ny / ln, nz / ln
                ux, uy, uz = vy * nz - vz * ny, vz * nx - vx * nz, vx * ny - vy * nx
                _frame_on(mb, o, (ux, uy, uz), (vx, vy, vz), (nx, ny, nz))
                gem(mb, 0.0, 0.0, size * 0.66, size, proud=0.1, rim=0.02 + size * 0.06)
                mb.pop()
        # The rib at this gore's edge, gold on pale stone.
        path = [on(a0, i / 16, 0.1) for i in range(17)]
        _tube(mb, path, [0.14 - 0.08 * i / 16 for i in range(17)], "EC_Trim", sides=6 if q >= 1 else 4)
        path = [on(a0, i / 16, 0.2) for i in range(17)]
        _tube(mb, path, [0.05 - 0.02 * i / 16 for i in range(17)], "EC_Gold", sides=5 if q >= 1 else 3)
    # Gold rings round the dome.
    for t, rad in ((0.0, 0.1), (0.5, 0.05), (1.0, 0.16)):
        ring = [on(tau * i / 64, t, 0.12) for i in range(65)]
        _tube(mb, ring, [rad] * 65, "EC_Gold", sides=6 if q >= 1 else 4)
    # The great light: a disc as bright as the sun, set about with petals of leaded glass.
    z_top = FLOOR + DOME_TOP
    rim = [(CX + OCULUS * sin(tau * i / 32), CY + OCULUS * cos(tau * i / 32), z_top) for i in range(32)]
    uvs = [(p[0] / 4.0, p[1] / 4.0) for p in rim]
    _toward(mb, rim, "EC_Mosaic", centre, uv=uvs)
    disc = [(CX + 1.02 * sin(tau * i / 24), CY + 1.02 * cos(tau * i / 24), z_top - 0.12) for i in range(24)]
    _toward(mb, disc, "EC_Sun", centre)
    ring = [(CX + 1.04 * sin(tau * i / 48), CY + 1.04 * cos(tau * i / 48), z_top - 0.12) for i in range(49)]
    _tube(mb, ring, [0.05] * 49, "EC_Gold", sides=6)
    for i in range(12):
        a = tau * i / 12
        path = [(CX + 1.05 * sin(a), CY + 1.05 * cos(a), z_top - 0.1), (CX + 1.7 * sin(a), CY + 1.7 * cos(a), z_top - 0.05), (CX + OCULUS * sin(a), CY + OCULUS * cos(a), z_top - 0.02)]
        _tube(mb, path, [0.028, 0.022, 0.028], "EC_Gold", sides=4)


def _floor(mb, q):
    """Emeralds set closely together: green marble flags on the square, each with a stone at its middle; a gold ring and an eight-pointed star; nothing raised enough to trip over."""
    z = FLOOR + 0.008
    centre = (CX, CY, 10.0)
    rr = R + 0.02
    pitch = 1.05
    _toward(mb, [(CX + rr * sin(tau * i / 48), CY + rr * cos(tau * i / 48), z - 0.004) for i in range(48)], "EC_Gold", centre)
    n = int(rr / pitch) + 2
    half = pitch / 2 - 0.018
    for i in range(-n, n + 1):
        for j in range(-n, n + 1):
            # The grid on the diagonal: lozenges.
            cx_ = CX + (i - j) * pitch * 0.7071
            cy_ = CY + (i + j) * pitch * 0.7071
            d = half * 1.4142
            corner = [(cx_, cy_ - d), (cx_ + d, cy_), (cx_, cy_ + d), (cx_ - d, cy_)]
            if max(((p[0] - CX) ** 2 + (p[1] - CY) ** 2) ** 0.5 for p in corner) > rr:
                continue
            _toward(mb, [(p[0], p[1], z) for p in corner], "EC_Inlay", centre)
            if q >= 1:
                s = d * 0.3
                top = [(cx_, cy_ - s * 0.55), (cx_ + s * 0.55, cy_), (cx_, cy_ + s * 0.55), (cx_ - s * 0.55, cy_)]
                low = [(cx_, cy_ - s), (cx_ + s, cy_), (cx_, cy_ + s), (cx_ - s, cy_)]
                zt, zl = z + 0.012, z + 0.002
                for a_ in range(4):
                    b_ = (a_ + 1) % 4
                    _toward(mb, [(*low[a_], zl), (*low[b_], zl), (*top[b_], zt), (*top[a_], zt)], "EC_Emerald", centre)
                _toward(mb, [(p[0], p[1], zt) for p in top], "EC_Emerald", centre)
    # Rings and a star, a hair above the flags.
    # Each layer 5 mm over the last: at 1 mm the rings, the star and its lines fought from any distance. The stones' tops are 12 mm up, so the rings go over them.
    zr = z + 0.018

    def band(r0, r1, mat="EC_Gold", n=64):
        for i in range(n):
            a0, a1 = tau * i / n, tau * (i + 1) / n
            _toward(mb, [(CX + r0 * sin(a0), CY + r0 * cos(a0), zr), (CX + r0 * sin(a1), CY + r0 * cos(a1), zr), (CX + r1 * sin(a1), CY + r1 * cos(a1), zr), (CX + r1 * sin(a0), CY + r1 * cos(a0), zr)], mat, centre)

    band(5.9, 6.05)
    band(5.55, 5.62)
    band(2.5, 2.6)
    band(R - 0.5, R - 0.42)
    zs = zr + 0.005
    points = 16
    star = []
    for i in range(points):
        a = tau * i / points
        rad = 5.2 if i % 4 == 0 else (2.7 if i % 2 == 0 else 1.5)
        star.append((CX + rad * sin(a), CY + rad * cos(a), zs))
    for i in range(points):
        p0, p1 = star[i], star[(i + 1) % points]
        _toward(mb, [(CX, CY, zs), p0, p1], "EC_Trim" if i % 2 == 0 else "EC_Deep", centre)
        # A gold line round it, and down each ray.
        dx, dy = p1[0] - p0[0], p1[1] - p0[1]
        ln = sqrt(dx * dx + dy * dy)
        nx, ny = -dy / ln * 0.022, dx / ln * 0.022
        zg = zs + 0.005
        _toward(mb, [(p0[0] - nx, p0[1] - ny, zg), (p1[0] - nx, p1[1] - ny, zg), (p1[0] + nx, p1[1] + ny, zg), (p0[0] + nx, p0[1] + ny, zg)], "EC_Gold", centre)
        if i % 2 == 0:
            dx, dy = p0[0] - CX, p0[1] - CY
            ln = sqrt(dx * dx + dy * dy)
            nx, ny = -dy / ln * 0.014, dx / ln * 0.014
            _toward(mb, [(CX - nx, CY - ny, zg), (p0[0] - nx, p0[1] - ny, zg), (p0[0] + nx, p0[1] + ny, zg), (CX + nx, CY + ny, zg)], "EC_Gold", centre)
    # The great stone at the middle.
    mb.push(move_up(CX, CY, zs))
    gem(mb, 0.0, 0.0, 0.62, 0.62, proud=0.024, rim=0.06)
    mb.pop()


def move_up(x, y, z):
    """Wall space lying on the floor, looking up: u = x, v = y."""
    return lambda u, v, w: (x + u, y + v, z + w)


def _dais(mb, q):
    """Round steps of green marble with gold edges (the commander), gems set round the risers."""
    tiers = ((2.3, 0.0, 0.18), (1.85, 0.18, 0.36))
    for r, z0, z1 in tiers:
        lathe(mb, (P("EC_Verde").to(r - 0.02, 0.0).to(r, 0.01).to(r, z1 - z0 - 0.04).brk().m("EC_Gold").to(r + 0.025, z1 - z0 - 0.04).to(r + 0.025, z1 - z0 - 0.005).brk().m("EC_Verde").to(r - 0.02, z1 - z0).to(0.0, z1 - z0)), 48 if q >= 1 else 16, CX, THRONE_Y, FLOOR + z0)
    if q >= 1:
        for r, z0, z1, count in ((2.3, 0.0, 0.18, 22), (1.85, 0.18, 0.36, 18)):
            for i in range(count):
                a = tau * i / count
                mb.push(wall(CX + r * sin(a), THRONE_Y + r * cos(a), FLOOR + (z0 + z1) / 2 - 0.02, sin(a), cos(a)))
                gem(mb, 0.0, 0.0, 0.05, 0.05, proud=0.03, rim=0.012)
                mb.pop()


def throne_room(name, q=2):
    mb = MB(name)
    for k in range(BAYS):
        _bay(mb, k, q)
        if k not in (BAYS // 2, BAYS // 2 + 1):
            _pier_foot(mb, k, q)
    _dome(mb, q)
    _floor(mb, q)
    _dais(mb, q)
    return mb


def throne(name, q=2):
    """ART-163: 'a big throne of green marble'. Origin on the dais at its middle; looks south (-y)."""
    mb = MB(name)
    w, seat_z, seat_d = 1.05, 0.62, 0.72

    def panel_gem(cu, cv, rw, rh, w0=0.0):
        gem(mb, cu, cv, rw, rh, w0=w0, proud=0.09, rim=0.035)

    # The seat's block and its cushion of marble.
    plan_sweep(mb, rect_plan(-w, -0.5, w, 0.42), P("EC_Verde").to(0.04, 0.0).to(0.04, 0.1).brk().to(0.0, 0.12).to(0.0, seat_z - 0.1).brk().m("EC_Gold").to(0.02, seat_z - 0.1).to(0.02, seat_z - 0.07).brk().m("EC_Verde").to(0.0, seat_z - 0.05), 0.0)
    plan_sweep(mb, rect_plan(-w + 0.04, -0.54, w - 0.04, 0.42), P("EC_Verde").to(0.0, 0.0).ovolo(0.03, 0.05, 2).to(0.03, 0.12).ovolo(-0.06, 0.05, 2), seat_z - 0.05)
    cap(mb, rect_plan(-w + 0.07, -0.51, w - 0.07, 0.39), seat_z + 0.12, "EC_Verde")
    mb.push(wall(0.0, -0.5, 0.0, 0.0, -1.0))
    panel_gem(0.0, 0.3, 0.2, 0.2)
    for s_ in (-1, 1):
        ribbon(mb, [(s_ * (0.25 + 0.52 * t), 0.12 + 0.3 * t) for t in [i / 6 for i in range(7)]], 0.035, 0.02)
        ribbon(mb, [(s_ * (0.25 + 0.52 * t), 0.48 - 0.3 * t) for t in [i / 6 for i in range(7)]], 0.035, 0.02)
    mb.pop()
    # The back: a tall pointed slab, framed in gold, its great stone at the head.
    top_z = 3.4
    back_y0, back_y1 = 0.3, 0.62
    mb.push(wall(0.0, back_y0, 0.0, 0.0, -1.0))
    hole = arch(1.72, seat_z + 0.1, 2.5, top_z, "lancet", n=8)
    between(mb, -0.86, 0.86, [(-0.86, seat_z + 0.1), (0.86, seat_z + 0.1)], arch_top(hole), "EC_Verde")
    inner = arch(1.36, seat_z + 0.22, 2.42, top_z - 0.3, "lancet", n=8)
    sweep(mb, inner, [(-0.03, 0.0), (-0.02, 0.05), (0.02, 0.05), (0.03, 0.0)], "EC_Gold", smooth=False)
    edge = hole[2:]
    sweep(mb, edge, [(-0.1, 0.0), (-0.1, 0.06), (0.0, 0.1), (0.05, 0.1), (0.06, 0.0)], "EC_Verde", closed=False, smooth=False)
    panel_gem(0.0, 2.55, 0.26, 0.42)
    panel_gem(0.0, 1.65, 0.09, 0.15)
    ribbon(mb, [(0.0, 1.84 + 0.28 * i / 4) for i in range(5)], 0.03, 0.02, taper=False)
    ribbon(mb, [(0.0, 0.85 + 0.6 * i / 4) for i in range(5)], 0.03, 0.02, taper=False)
    for s_ in (-1, 1):
        ribbon(mb, [(s_ * (0.05 + 0.5 * t), 2.2 - 0.52 * t) for t in [i / 5 for i in range(6)]], 0.03, 0.02, taper=False)
    mb.pop()
    # Its back, seen from behind the throne.
    mb.push(wall(0.0, back_y1, 0.0, 0.0, 1.0))
    between(mb, -0.86, 0.86, [(-0.86, 0.0), (0.86, 0.0)], arch_top(hole), "EC_Verde")
    gem(mb, 0.0, 2.2, 0.2, 0.36, proud=0.08, rim=0.03)
    mb.pop()
    # The top gem, with its stone.
    mb.push(wall(0.0, back_y0 - 0.02, 0.0, 0.0, -1.0))
    gem(mb, 0.0, top_z + 0.08, 0.2, 0.32, proud=0.14, rim=0.05)
    mb.pop()
    # The arms: blocks with gems, tops overhanging; the posts behind them rising beside the back.
    for s_ in (-1, 1):
        a0, a1 = sorted((s_ * (w - 0.04), s_ * (w + 0.36)))
        plan_sweep(mb, rect_plan(a0, -0.56, a1, 0.42), (P("EC_Verde").to(0.05, 0.0).to(0.05, 0.14).brk().to(0.0, 0.18).to(-0.03, 0.86).brk().m("EC_Gold").to(0.0, 0.86).to(0.0, 0.89).brk().m("EC_Verde").to(0.05, 0.93).to(0.05, 1.02).brk().to(0.0, 1.05)), 0.0)
        cap(mb, rect_plan(a0, -0.56, a1, 0.42), 1.05, "EC_Verde")
        mb.push(wall(0.0, -0.56, 0.0, 0.0, -1.0))
        cu = (a0 + a1) / 2
        gem(mb, cu, 0.64, 0.12, 0.2, proud=0.09, rim=0.03)
        gem(mb, cu, 0.33, 0.07, 0.09, proud=0.06, rim=0.02)
        mb.pop()
        px0, px1 = sorted((s_ * 0.88, s_ * 1.16))
        plan_sweep(mb, rect_plan(px0, 0.3, px1, 0.62), P("EC_Verde").to(0.0, 0.0).to(0.0, 2.36).brk().to(0.05, 2.38).to(0.05, 2.5).brk().to(0.0, 2.52), 0.0)
        cap(mb, rect_plan(px0, 0.3, px1, 0.62), 2.52, "EC_Verde")
        mb.push(wall(0.0, 0.3, 0.0, 0.0, -1.0))
        cu = (px0 + px1) / 2
        for vv, rh in ((2.18, 0.14), (1.82, 0.1), (1.36, 0.1)):
            gem(mb, cu, vv, 0.075, rh, proud=0.06, rim=0.02)
        mb.pop()
        finial(mb, cu, 0.46, 2.52, s=0.2, n=8)
    return mb
