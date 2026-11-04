"""The palace of Oz, the great dome, and the low buildings of the skyline.

The palace is an outer shell round rooms that already exist in the game (OzProps6.BuildPalace): the door's plane is y 72
(4 wide, 9.2 high, sill at the street), the hall x +-10, y 72-92, 7.6 high, the guest room west of it, the corridor at
y 92-93, the throne room a 12 m circle at y 105, 18 high plus its own dome. Nothing here enters those rooms: the shell's
walls stand outside them, and the portal projects south, into the square, as far as y 66.
Coordinates are world (Unity x, Unity z, up), the street at z 0.14, so the palace stays where the game expects it."""
from math import pi, tau, cos, sin
from ec_kit import (MB, P, lathe, plan_sweep, rect_plan, cap, wall, move, wbox, arch, opening, frame_profile, tracery, gem, sweep,
                    scroll_pair, finial, egg, ribs, ribbon, spiral, between, arch_top, frieze)
from ec_towers import shaft_tier, band, plinth, belvedere, spire_cap, tower, gem_ring, side_of, simple_tier

STREET = 0.14
DOOR_W, DOOR_SPRING, DOOR_TOP = 4.0, 7.2, 9.2     # OzProps6.BuildPalace uses the same numbers for its leaves and jambs


def pilaster(mb, u, v0, v1, width, proud, q, mat="EC_Trim"):
    """A flat pilaster on the wall: base, fluted shaft, capital."""
    h = width / 2
    wbox(mb, u - h * 1.25, u + h * 1.25, v0, v0 + 0.5, 0.0, proud + 0.1, mat, chamfer=0.04)
    wbox(mb, u - h * 1.12, u + h * 1.12, v0 + 0.5, v0 + 0.75, 0.0, proud + 0.05, mat, chamfer=0.03)
    wbox(mb, u - h, u + h, v0 + 0.75, v1 - 0.9, 0.0, proud, mat)
    if q >= 2:
        flutes = 3
        for i in range(flutes):
            fu = u - h + width * (i + 0.5) / flutes
            wbox(mb, fu - width * 0.05, fu + width * 0.05, v0 + 1.05, v1 - 1.2, proud - 0.005, proud + 0.018, "EC_Marble")
    wbox(mb, u - h * 1.1, u + h * 1.1, v1 - 0.9, v1 - 0.65, 0.0, proud + 0.05, "EC_Gold" if q >= 1 else mat)
    wbox(mb, u - h * 1.2, u + h * 1.2, v1 - 0.65, v1 - 0.25, 0.0, proud + 0.1, mat, chamfer=0.04)
    wbox(mb, u - h * 1.4, u + h * 1.4, v1 - 0.25, v1, 0.0, proud + 0.18, mat, chamfer=0.03)


def facade_bay(mb, u0, u1, v0, v1, kind, q, wall_mat="EC_Marble", depth=0.6, width_share=0.56, top_share=0.86, lights=2, gem_top=True, sill_share=0.08):
    """One bay of a flat front: a real opening with its frame, tracery, a gem or scrolls above it."""
    w = (u1 - u0) * width_share
    h = v1 - v0
    cu = (u0 + u1) / 2
    sill = v0 + h * sill_share
    top = v0 + h * top_share
    spring = top - (w * 1.05 if kind == "lancet" else w * 0.62)
    hole = arch(w, sill, spring, top, kind, n=10 if q >= 2 else 5, cu=cu)
    opening(mb, u0, u1, v0, v1, hole, depth, wall_mat, frame=frame_profile(min(0.3, w * 0.14), 0.12, q) if q >= 1 else None)
    if q >= 1:
        tracery(mb, w, sill, spring, top, kind, depth, q, bars=lights, cu=cu)
        # The sill: a thin moulded shelf.
        wbox(mb, cu - w / 2 - 0.15, cu + w / 2 + 0.15, sill - 0.14, sill, 0.0, 0.22, "EC_Trim", chamfer=0.03)
    room = v1 - top
    if q >= 2 and room > 0.5:
        if gem_top:
            gem(mb, cu, top + room * 0.5, min(0.3, room * 0.22), room * 0.32, proud=0.12, rim=0.05)
        for side in (-1, 1):
            base = (cu + side * w * 0.5, spring + w * 0.1)
            pts = [(base[0] + side * (u1 - u0) * 0.2 * t, base[1] + (top - spring) * 0.9 * t ** 0.8) for t in [i / 7 for i in range(8)]]
            pts += spiral(pts[-1][0] - side * 0.1, pts[-1][1], 0.1, 0.02, 0.0 if side > 0 else pi, side * 1.1, 7)[1:]
            ribbon(mb, pts, 0.07, 0.035)
    elif q == 1 and gem_top and room > 0.5:
        gem(mb, cu, top + room * 0.5, min(0.3, room * 0.22), room * 0.32, proud=0.12, rim=0)


def front(mb, x0, x1, y, nx, ny, z0, levels, bay, q, pil=0.7):
    """A run of bays, one level over another, on a wall through (x0, y) to (x1, y) or along y. levels: (height, kind, options)."""
    length = abs(x1 - x0)
    count = max(1, round(length / bay))
    b = length / count
    mb.push(wall((x0 + x1) / 2 if ny != 0 else y, y if ny != 0 else (x0 + x1) / 2, z0, nx, ny))
    v = 0.0
    for height, kind, opt in levels:
        for i in range(count):
            u0 = -length / 2 + b * i
            facade_bay(mb, u0, u0 + b, v, v + height, kind, q, **opt)
        if q >= 1:
            for i in range(count + 1):
                pilaster(mb, -length / 2 + b * i, v, v + height, pil, 0.22, q)
        v += height
    mb.pop()


def block(mb, x0, y0, x1, y1, z0, levels, bay, q, cornice=1.2, south_only=False):
    """A rectangular building: four fronts, a moulded base and a cornice between each level, a flat lid, a balustrade."""
    plan = rect_plan(x0, y0, x1, y1)
    plan_sweep(mb, plan, P("EC_Trim").to(0.45, 0.0).up(0.8).brk().ogee(-0.45, 0.45, 3), z0)
    sides = [(x0, x1, y0, 0.0, -1.0), (x1, x0, y1, 0.0, 1.0), (y0, y1, x0, -1.0, 0.0), (y1, y0, x1, 1.0, 0.0)]
    for a, b, c, nx, ny in sides[:1] if south_only else sides:
        front(mb, a, b, c, nx, ny, z0, levels, bay, q)
    v = z0
    for i, (height, _, _) in enumerate(levels):
        v += height
        if i < len(levels) - 1:
            plan_sweep(mb, plan, P("EC_Trim").to(0.0, -0.25).up(0.12, 0.2).brk().up(0.26).brk().m("EC_Gold").up(0.1).brk().m("EC_Trim").up(0.12, -0.1).to(0.0, 0.35), v)
    if q >= 1:
        for a, b, c, nx, ny in (sides[:1] if south_only else sides):
            length = abs(b - a)
            mb.push(wall((a + b) / 2 if ny != 0 else c, c if ny != 0 else (a + b) / 2, v - 1.0, nx, ny))
            frieze(mb, -length / 2, length / 2, 0.0, 0.8, q)
            mb.pop()
    plan_sweep(mb, plan, P("EC_Trim").to(0.0, -0.1).cornice(cornice, 1.3), v)
    v += 1.2
    inner = rect_plan(x0 + 0.3, y0 + 0.3, x1 - 0.3, y1 - 0.3)
    cap(mb, rect_plan(x0 - cornice, y0 - cornice, x1 + cornice, y1 + cornice), v, "EC_Trim")
    balustrade(mb, plan, v, q)
    return v


def balustrade(mb, plan, z, q, h=1.1, spacing=0.42):
    """Turned balusters between a rail and a plinth round the roof's edge; a post with an urn every few metres."""
    plan_sweep(mb, plan, P("EC_Trim").to(0.25, 0.0).up(0.2).to(0.0, 0.25), z)
    plan_sweep(mb, plan, P("EC_Trim").to(0.2, h - 0.14).up(0.14, 0.05).brk().to(0.0, h), z)
    n = len(plan)
    for i in range(n):
        ax, ay = plan[i]
        bx, by = plan[(i + 1) % n]
        length = ((bx - ax) ** 2 + (by - ay) ** 2) ** 0.5
        count = int(length / (spacing if q >= 2 else spacing * 2.5))
        for k in range(1, count):
            t = k / count
            x, y = ax + (bx - ax) * t, ay + (by - ay) * t
            if q >= 2:
                lathe(mb, P("EC_Trim").to(0.07, 0.2).to(0.11, 0.42).to(0.05, h - 0.3).to(0.08, h - 0.16), 6, x, y, z)
            elif q >= 1:
                lathe(mb, P("EC_Trim").to(0.09, 0.2).to(0.09, h - 0.16), 4, x, y, z, flat=True)
        posts = max(1, int(length / 9.0))
        for k in range(posts):
            t = k / posts
            x, y = ax + (bx - ax) * t, ay + (by - ay) * t
            plan_sweep(mb, rect_plan(x - 0.28, y - 0.28, x + 0.28, y + 0.28), P("EC_Trim").to(0.0, 0.0).to(0.0, h + 0.1).brk().to(0.08, h + 0.2).up(0.1).to(0.0, h + 0.3), z)
            if q >= 1:
                finial(mb, x, y, z + h + 0.3, s=0.32, n=6, gem=q >= 2)


def great_dome(mb, cx, cy, z0, radius, q):
    """The palace's dome over the throne room: a drum of tall windows, a colonnade of buttresses, ribs, a lantern."""
    n = 32 if q >= 2 else 24
    z = z0
    drum = radius * 0.62
    z = shaft_tier(mb, cx, cy, z, drum, radius, n, q, wall_mat="EC_Marble", kind="round", depth=0.9, scroll=True)
    p = P("EC_Trim").to(radius, 0).cornice(1.1, 1.6).brk().m("EC_Gold").up(0.22).brk().m("EC_Trim").to(radius + 0.7, 2.0)
    lathe(mb, p, n, cx, cy, z, flat=True, apothem=True)
    z += 2.0
    # An attic of round lights between the drum and the dome.
    z = shaft_tier(mb, cx, cy, z, 3.0, radius - 0.4, n, q, wall_mat="EC_Trim", kind="round", depth=0.4)
    z = band(mb, cx, cy, z, radius - 0.4, n, h=0.7, proj=0.5, mat="EC_Gold", gold_line=False, q=q)
    r = radius - 0.2
    h = r * 1.28
    fn = egg(r, h, 0.0, sharp=2.1, belly=0.62)
    up = 40 if q >= 2 else 20
    around = 96 if q >= 2 else 48
    lathe(mb, P("EC_DomeTile").to(*fn(0.0)).curve(fn, up), around, cx, cy, z, tile=(24 * 6, 1.1))
    ribs(mb, fn, 24, cx, cy, z, up, 0.42, 0.18, t0=0.0, t1=0.86)
    # Bands of gems up the dome's panels, between the ribs.
    if q >= 1:
        for t, count, size in ((0.16, 24, 0.75), (0.36, 24, 0.6), (0.56, 12, 0.5)):
            rr, zz = fn(t)
            for k in range(count):
                a = tau * (k + 0.5) / count
                mb.push(wall(cx + rr * cos(a), cy + rr * sin(a), z + zz, cos(a), sin(a)))
                gem(mb, 0.0, 0.0, size * 0.62, size, proud=0.22, rim=0.1)
                mb.pop()
    # The lantern.
    rt, zt = fn(0.86)
    z_l = z + zt
    lr = max(rt, 1.8) * 0.92
    lathe(mb, P("EC_Gold").to(rt + 0.5, -0.3).up(0.5).brk().to(lr, 0.35), 24, cx, cy, z_l)
    z_l = shaft_tier(mb, cx, cy, z_l + 0.3, 3.4, lr, 12, q, wall_mat="EC_Trim", kind="round", depth=0.3)
    z_l = band(mb, cx, cy, z_l, lr, 12, h=0.4, proj=0.3, mat="EC_Gold", gold_line=False)
    return spire_cap(mb, cx, cy, z_l, lr * 1.08, "egg", q, ribs_n=12)


def portal(mb, q):
    """The palace door within a great recessed arch, its rings stepping in: the frontispiece on the square's axis.
    Its floor is the street, its inner end the door's plane (y 71.7 + the reveal), so the door and its leaves stay put."""
    z0 = STREET
    half = 9.5          # x +-9.5
    face_y = 66.0
    deep = 5.7
    top = 34.0
    arch_w, spring, apex = 13.2, 15.5, 26.5
    n_arc = 24 if q >= 2 else 12
    rings = 5 if q >= 2 else 3
    step = 0.6 / rings

    def ring(k):
        s = 1.0 - k * step
        return arch(arch_w * s, 0.0, spring * (0.62 + 0.38 * s), apex * (0.66 + 0.34 * s), "keel", n=n_arc)

    mb.push(wall(0.0, face_y, z0, 0.0, -1.0))
    between(mb, -half, half, arch_top(ring(0), 0.0, -half, half), [(-half, top), (half, top)], "EC_Marble")
    # The base against the piers.
    for side in (-1, 1):
        a, b = sorted((side * half, side * arch_w / 2))
        wbox(mb, a - (0.28 if side < 0 else 0.0), b + (0.28 if side > 0 else 0.0), 0.0, 1.4, 0.0, 0.3, "EC_Trim", chamfer=0.06)
    d_step = deep / rings
    for k in range(rings):
        outer, inner = ring(k), ring(k + 1)
        w0, w1 = -d_step * k, -d_step * (k + 1)
        n = len(outer)
        ao = [mb.v(p[0], p[1], w0) for p in outer]
        am = [mb.v(p[0], p[1], w1) for p in outer]
        for i in range(1, n):
            j = (i + 1) % n
            mb.face([ao[i], ao[j], am[j], am[i]], "EC_Trim" if k % 2 == 0 else "EC_Marble", smooth=False)
        bo = [mb.v(p[0], p[1], w1) for p in outer]
        bi = [mb.v(p[0], p[1], w1) for p in inner]
        for i in range(1, n):
            j = (i + 1) % n
            mb.face([bi[i], bo[i], bo[j], bi[j]], "EC_Marble")
        # Gems round the arch on each step; a gold line along its inner edge.
        if q >= 1:
            for i in range(3, n - 1, 2 if q >= 2 else 4):
                mx = (outer[i][0] + inner[i][0]) / 2
                my = (outer[i][1] + inner[i][1]) / 2
                gem(mb, mx, my, 0.16 + 0.015 * (rings - k), 0.22 + 0.02 * (rings - k), w0=w1, proud=0.09, rim=0.03)
        sweep(mb, inner[1:], [(-0.05, w1), (-0.05, w1 + 0.16), (0.06, w1 + 0.16), (0.1, w1)], "EC_Gold", closed=False, smooth=False)
    # The recess's back wall round the door; a tall stained light over the door.
    last = ring(rings)
    door = arch(DOOR_W, 0.0, DOOR_SPRING, DOOR_TOP, "keel", n=10)
    mb.push(move(0.0, 0.0, -deep))
    half_last = max(abs(p[0]) for p in last)
    between(mb, -half_last, half_last, arch_top(door, 0.0, -half_last, half_last), arch_top(last), "EC_Marble")
    sweep(mb, door[1:], frame_profile(0.24, 0.16, 2), "EC_Trim", closed=False)
    sweep(mb, door[1:], [(0.24, 0.16), (0.24, 0.24), (0.28, 0.24), (0.32, 0.0)], "EC_Gold", closed=False, smooth=False)
    light_top = max(p[1] for p in last) - 1.0
    light_w = min(2.6, half_last * 1.1)
    light = arch(light_w, 10.7, light_top - 2.6, light_top, "lancet", n=10)
    mb.face([mb.v(p[0], p[1], 0.04) for p in light], "EC_Glass")
    sweep(mb, light, frame_profile(0.2, 0.12, q), "EC_Trim")
    tracery(mb, light_w, 10.7, light_top - 2.6, light_top, "lancet", 0.0, q, bars=3)
    gem(mb, 0.0, 10.15, 0.34, 0.44, proud=0.14, rim=0.06)
    # The door's reveal, into the door plane at y 72.
    n = len(door)
    a = [mb.v(p[0], p[1], 0.0) for p in door]
    b = [mb.v(p[0], p[1], -0.3) for p in door]
    for i in range(1, n):
        j = (i + 1) % n
        mb.face([a[i], a[j], b[j], b[i]], "EC_Deep", smooth=False)
    mb.pop()
    # Above the arch: the great gem, smaller ones down the shoulders, a long gold line to each pier.
    gem(mb, 0.0, apex + 2.8, 1.15, 1.95, proud=0.5, rim=0.2)
    if q >= 1:
        for side in (-1, 1):
            for u, v, s in ((3.3, apex + 0.6, 0.55), (5.6, apex - 3.0, 0.46), (7.4, apex - 8.2, 0.4)):
                gem(mb, side * u, v, s * 0.62, s, proud=0.14, rim=0.06)
            pts = sorted(((side * (1.7 + 6.9 * t), apex + 2.0 - 9.5 * t ** 1.5) for t in [i / 16 for i in range(17)]), key=lambda p: p[0])
            ribbon(mb, pts, 0.15, 0.08)
    mb.pop()
    # The piers' outer sides, and a column against each.
    for side in (-1, 1):
        mb.push(wall(side * half, face_y + deep / 2, z0, side * 1.0, 0.0))
        wbox(mb, -deep / 2, deep / 2, 0.0, top, -0.02, 0.0, "EC_Marble")
        mb.pop()
        lathe(mb, P("EC_Trim").to(0.46, 0).up(0.6).brk().ogee(-0.2, 0.3, 3).to(0.26, spring * 0.92).brk().m("EC_Gold").torus(0.1, 0.28, 4).m("EC_Trim").to(0.36, spring * 0.92 + 0.8).brk().to(0.0, spring * 0.92 + 1.4),
              12 if q >= 2 else 6, side * (arch_w / 2 + 0.55), face_y - 0.42, z0)
    # The piers' faces: tall framed panels, each with a column of gems; a band of little keel arches under the cornice.
    mb.push(wall(0.0, face_y, z0, 0.0, -1.0))
    pier_u0, pier_u1 = arch_w / 2 + 1.05, half - 0.3
    for side in (-1, 1):
        a, b = sorted((side * pier_u0, side * pier_u1))
        for v0, v1 in ((1.9, 12.0), (12.6, 23.0)):
            panel = [(a, v0), (b, v0), (b, v1), (a, v1)]
            panel = [(a + (b - a) * i / 4, v0) for i in range(4)] + [(b, v0 + (v1 - v0) * i / 8) for i in range(8)] + [(b - (b - a) * i / 4, v1) for i in range(4)] + [(a, v1 - (v1 - v0) * i / 8) for i in range(8)]
            sweep(mb, panel, [(-0.1, 0.0), (-0.06, 0.1), (0.0, 0.1), (0.06, 0.0)], "EC_Trim", smooth=False)
            cu = (a + b) / 2
            count = max(2, int((v1 - v0) / 2.4))
            for i in range(count):
                gem(mb, cu, v0 + (v1 - v0) * (i + 0.5) / count, 0.24, 0.42, proud=0.1, rim=0.05)
    frieze_v = 27.0 + 3.6
    wbox(mb, -half, half, frieze_v - 0.3, frieze_v, 0.0, 0.26, "EC_Trim", chamfer=0.06)
    wbox(mb, -half, half, frieze_v - 0.14, frieze_v - 0.08, 0.2, 0.32, "EC_Gold")
    arcs = 11 if q >= 2 else 7
    width = 2 * half / arcs
    for i in range(arcs):
        cu = -half + width * (i + 0.5)
        outline = arch(width * 0.62, frieze_v + 0.1, frieze_v + 1.0, frieze_v + 1.85, "keel", n=6, cu=cu)
        mb.face([mb.v(p[0], p[1], 0.05) for p in outline], "EC_Glass")
        sweep(mb, outline, frame_profile(0.12, 0.14, q), "EC_Trim")
    mb.pop()
    # The cornice over the frontispiece.
    plan = rect_plan(-half, face_y, half, 71.7)
    plan_sweep(mb, plan, P("EC_Trim").to(0.0, 0.0).cornice(1.0, 1.4), z0 + top - 1.4)
    cap(mb, rect_plan(-half - 1, face_y - 1, half + 1, 72.7), z0 + top, "EC_Trim")
    return top


def palace_portal(name, q=2):
    """What stands south of the door's plane: the frontispiece and its twin towers. Seen from inside through the open door."""
    mb = MB(name)
    portal(mb, q)
    for side in (-1, 1):
        _graft(mb, tower("portalTower", 2.7, 49.0, q=q, n=12, cap="egg", wall_mat="EC_Marble", tiers=4), side * 12.2, 68.8, STREET)
    return mb


def palace_body(name, q=2):
    """The shell round the rooms: wings, the mass over the hall, the hall's dome, the rotunda and the great dome. Top about 75 m."""
    mb = MB(name)
    z0 = STREET
    levels = [(9.0, "keel", {"width_share": 0.6, "top_share": 0.88, "lights": 2}),
              (9.0, "lancet", {"width_share": 0.46, "top_share": 0.9, "lights": 2}),
              (3.6, "round", {"width_share": 0.4, "top_share": 0.86, "lights": 1, "gem_top": False, "depth": 0.3})]
    top = 0.0
    for side in (-1, 1):
        x0, x1 = (10.4, 24.0) if side > 0 else (-24.0, -10.4)
        top = block(mb, x0, 71.6, x1, 118.0, z0, levels, 4.8, q)
    # The body between the wings, behind the frontispiece, over the hall: it hides the hall's flat roof.
    plan = rect_plan(-10.4, 72.0, 10.4, 92.5)
    plan_sweep(mb, plan, P("EC_Marble").to(0.0, 7.8).to(0.0, top - z0).brk().m("EC_Trim").cornice(0.9, 1.2), z0)
    cap(mb, rect_plan(-11.3, 71.1, 11.3, 93.4), top + 1.2, "EC_Trim")
    # Pavilions on the wings' south corners.
    for side in (-1, 1):
        _graft(mb, tower("cornerTower", 3.0, 38.0, q=q, n=12, cap="egg", wall_mat="EC_Marble", tiers=3), side * 24.0, 70.4, z0)
    # The hall's dome, low and round, showing over the frontispiece.
    r_h = 8.2
    z_h = top + 1.2
    great_h = shaft_tier(mb, 0.0, 83.0, z_h, 3.8, r_h, 24, q, wall_mat="EC_Trim", kind="round", depth=0.5)
    band(mb, 0.0, 83.0, great_h, r_h, 24, h=0.6, proj=0.5, mat="EC_Gold", gold_line=False)
    fn = egg(r_h, r_h * 1.05, 0.0, sharp=2.2, belly=0.58)
    lathe(mb, P("EC_DomeTile").to(*fn(0.0)).curve(fn, 26 if q >= 2 else 14), 72 if q >= 2 else 36, 0.0, 83.0, great_h + 0.6, tile=(16 * 6, 1.0))
    ribs(mb, fn, 16, 0.0, 83.0, great_h + 0.6, 22 if q >= 2 else 12, 0.24, 0.09)
    finial(mb, 0.0, 83.0, great_h + 0.6 + r_h * 1.03, s=1.1, n=10)
    # The throne room's rotunda, then the great dome on top.
    plan_r = 16.5
    lathe(mb, P("EC_Marble").to(plan_r + 1.2, 0).to(plan_r + 1.0, top - z0).brk().m("EC_Trim").cornice(0.6, 1.2).to(plan_r, top - z0 + 1.2), 32, 0.0, 105.0, z0, flat=True, apothem=True)
    great_dome(mb, 0.0, 105.0, top + 1.2, plan_r, q)
    return mb


def palace_leaf(name, side, q=2):
    """One leaf of the palace door, its origin on its hinge, closed in the plane y 0: side +1 hangs on the east jamb and reaches west.
    Half the keel arch; stiles, rails and panels in relief on both faces, a gem in each panel, gold scrollwork over the top."""
    from ec_kit import wall_with_hole
    mb = MB(name)
    half = DOOR_W / 2
    outline = arch(DOOR_W, 0.0, DOOR_SPRING, DOOR_TOP, "keel", n=14)
    top_edge = arch_top(outline)
    thick = 0.25
    # x from the leaf's meeting edge (0 in door space) to its hinge (side * half); drawn in door space, moved to the hinge.
    for face, ny in ((-1.0, -1.0), (1.0, 1.0)):
        # Seen from each face, u runs one way or the other: draw the leaf's span in whichever direction is left to right.
        sign = 1.0 if ny < 0 else -1.0
        mb.push(move(-side * half, 0.0))
        mb.push(wall(0.0, ny * thick / 2, 0.0, 0.0, ny))
        lo, hi = sorted((0.0, side * sign * half))
        line = [((p[0] * sign), p[1]) for p in top_edge]
        line.sort(key=lambda p: p[0])
        between(mb, lo, hi, [(lo, 0.0), (hi, 0.0)], line, "EC_Deep")
        # The relief: a stile along the hinge and the meeting edge, rails, and three panels.
        hinge_u = side * sign * half
        s = 1.0 if hinge_u > 0 else -1.0
        st = 0.2
        spring = DOOR_SPRING
        wbox(mb, lo, lo + st, 0.0, spring, 0.0, 0.08, "EC_Gold", chamfer=0.02)
        wbox(mb, hi - st, hi, 0.0, spring, 0.0, 0.08, "EC_Gold", chamfer=0.02)
        for v0, v1 in ((0.0, 0.3), (2.7, 2.92), (6.7, 6.92)):
            wbox(mb, lo, hi, v0, v1, 0.0, 0.08, "EC_Gold", chamfer=0.02)
        for v0, v1, size in ((0.3, 2.7, 0.5), (2.92, 6.7, 0.8)):
            inner = (lo + st + 0.08, hi - st - 0.08)
            wbox(mb, inner[0], inner[1], v0 + 0.1, v1 - 0.1, 0.0, 0.03, "EC_Marble")
            r = [(inner[0], v0 + 0.1), (inner[1], v0 + 0.1), (inner[1], v1 - 0.1), (inner[0], v1 - 0.1)]
            r = [(inner[0] + (inner[1] - inner[0]) * i / 4, v0 + 0.1) for i in range(4)] + [(inner[1], v0 + 0.1 + (v1 - v0 - 0.2) * i / 6) for i in range(6)] + [(inner[1] - (inner[1] - inner[0]) * i / 4, v1 - 0.1) for i in range(4)] + [(inner[0], v1 - 0.1 - (v1 - v0 - 0.2) * i / 6) for i in range(6)]
            sweep(mb, r, [(-0.05, 0.03), (-0.03, 0.06), (0.0, 0.06), (0.03, 0.03)], "EC_Trim", smooth=False)
            cu = (inner[0] + inner[1]) / 2
            cv = (v0 + v1) / 2
            gem(mb, cu, cv, size * 0.45, size * 0.72, w0=0.03, proud=0.1, rim=0.05)
            if q >= 2:
                for sgn in (-1, 1):
                    for corner in (-1, 1):
                        x0 = cu + sgn * size * 0.45
                        pts = [(x0 + sgn * 0.26 * t, cv + corner * ((v1 - v0) * 0.18 + (v1 - v0) * 0.16 * t)) for t in [i / 7 for i in range(8)]]
                        pts.sort(key=lambda p: p[0])
                        ribbon(mb, pts, 0.05, 0.03, w0=0.03)
        # A big gem in the arch's head of the leaf.
        gem(mb, (lo + hi) / 2, 7.7, 0.32, 0.5, proud=0.12, rim=0.06)
        mb.pop()
        mb.pop()
    # The edges: round the outline and down the meeting edge.
    mb.push(move(-side * half, 0.0))
    line = sorted(((p[0], p[1]) for p in top_edge if p[0] * side >= -1e-6), key=lambda p: -p[0] * side)
    pts = [(side * half, 0.0)] + line + [(0.0, 0.0)]
    for a_, b_ in zip(pts, pts[1:]):
        f = [mb.v(a_[0], -thick / 2, a_[1]), mb.v(b_[0], -thick / 2, b_[1]), mb.v(b_[0], thick / 2, b_[1]), mb.v(a_[0], thick / 2, a_[1])]
        # Outward is away from the leaf's middle; which way round depends on the side.
        mb.face(f if side < 0 else list(reversed(f)), "EC_Deep")
    mb.pop()
    return mb


def _graft(mb, part, x, y, z):
    offset = len(mb.vx)
    mb.vx.extend((px + x, py + y, pz + z) for px, py, pz in part.vx)
    for i, face in enumerate(part.faces):
        mb.faces.append([k + offset for k in face])
        mb.mats.append(part.mats[i])
        mb.smooth.append(part.smooth[i])
        if i in part.uvs:
            mb.uvs[len(mb.faces) - 1] = part.uvs[i]


def domed_pavilion(name, radius, q=1, drum_ratio=0.6):
    """ART-090's low round building: an arcaded drum, a broad ribbed dome. Feet at the origin."""
    mb = MB(name)
    n = 24 if q >= 1 else 12
    z = plinth(mb, 0.0, 0.0, 0.0, radius, n, 2.4, q)
    if q >= 1:
        z = shaft_tier(mb, 0.0, 0.0, z, radius * drum_ratio, radius, n, q, "EC_Marble", kind="keel", depth=0.5)
    else:
        z = simple_tier(mb, z, radius * drum_ratio, radius, n, "EC_Marble")
    z = band(mb, 0.0, 0.0, z, radius, n, h=0.8, proj=0.5, mat="EC_Gold", gold_line=False)
    r = radius * 1.02
    fn = egg(r, r * 0.92, 0.0, sharp=2.3, belly=0.56)
    lathe(mb, P("EC_DomeTile").to(*fn(0.0)).curve(fn, 18 if q >= 1 else 8), 48 if q >= 1 else 16, 0.0, 0.0, z, tile=(16 * 5, 1.0))
    if q >= 1:
        ribs(mb, fn, 16, 0.0, 0.0, z, 12, 0.2, 0.07)
    finial(mb, 0.0, 0.0, z + r * 0.9, s=max(0.7, radius * 0.08), n=8)
    return mb


def low_range(name, width, depth, q=1, floors=2):
    """A long low building for the city's skirts: arcades, a cornice, a balustrade. Feet at the origin, front south."""
    mb = MB(name)
    levels = [(6.0, "keel", {"width_share": 0.62, "top_share": 0.86, "lights": 2})]
    if floors >= 2:
        levels.append((5.0, "lancet", {"width_share": 0.42, "top_share": 0.86, "lights": 1, "gem_top": q >= 2}))
    if floors >= 3:
        levels.append((4.0, "round", {"width_share": 0.42, "top_share": 0.86, "lights": 1, "gem_top": False}))
    block(mb, -width / 2, -depth / 2, width / 2, depth / 2, 0.0, levels, 4.0, q)
    return mb


def high_block(name, width, depth, height, q=1, crown="egg"):
    """A tall building, not a tower: long orders of windows stepping back as it climbs, each stage its own cornice and
    balustrade, a dome or a pointed cap at the very top. Feet at the origin, front south."""
    mb = MB(name)
    stages = [0.5, 0.3, 0.2]
    inset = [0.0, min(width, depth) * 0.13, min(width, depth) * 0.26]
    z = 0.0
    body = height * 0.8
    for i, share in enumerate(stages):
        h = body * share
        w, d = width / 2 - inset[i], depth / 2 - inset[i]
        orders = max(1, round(h / 11.0))
        level = h / orders
        levels = [(level, "lancet" if k % 2 == 0 else "keel", {"width_share": 0.46, "top_share": 0.9, "lights": 2, "sill_share": 0.06}) for k in range(orders)]
        z = block(mb, -w, -d, w, d, z, levels, 4.6, q, cornice=0.9)
    r = width / 2 - inset[2] - 1.4
    z0 = z
    z = shaft_tier(mb, 0.0, 0.0, z, max(3.0, r * 0.6), r, 16, q, "EC_Trim", kind="round", depth=0.4)
    z = band(mb, 0.0, 0.0, z, r, 16, h=0.5, proj=0.3, mat="EC_Gold", gold_line=False)
    spire_cap(mb, 0.0, 0.0, z, r * 1.08, crown, q, ribs_n=12)
    # Four pinnacles at the top stage's corners.
    w, d = width / 2 - inset[2], depth / 2 - inset[2]
    for x, y in ((-w, -d), (w, -d), (w, d), (-w, d)):
        _graft(mb, tower("pin", 1.1, 11.0, q=max(0, q - 1), n=8, cap="needle", tiers=1), x, y, z0 - 2.0)
    return mb
