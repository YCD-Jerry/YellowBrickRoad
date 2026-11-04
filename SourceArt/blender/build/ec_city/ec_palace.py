"""The palace of Oz, the great dome, and the low buildings of the skyline.

The palace is an outer shell round rooms that already exist in the game (OzProps6.BuildPalace): the door's plane is y 72
(4 wide, 9.2 high, sill at the street), the hall x +-10, y 72-92, 7.6 high, the guest room west of it, the corridor at
y 92-93, the throne room a 12 m circle at y 105, 18 high plus its own dome. Nothing here enters those rooms: the shell's
walls stand outside them, and the portal projects south, into the square, as far as y 66.
Coordinates are world (Unity x, Unity z, up), the street at z 0.14, so the palace stays where the game expects it."""
from math import pi, tau, cos, sin
from ec_kit import (MB, P, lathe, plan_sweep, rect_plan, cap, wall, move, wbox, arch, opening, frame_profile, tracery, gem, sweep,
                    scroll_pair, finial, egg, ribs, ribbon, spiral, between, arch_top, frieze, wcolumn, M, ccw)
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
    """The palace's dome over the throne room, the biggest thing in the middle of the city: a drum of tall round-headed windows,
    an attic, a broad ribbed dome banded with gold and studded with gems, a small lantern and the city's largest crystal."""
    n = 32 if q >= 2 else 24
    z = z0
    drum = radius * 0.56
    z = shaft_tier(mb, cx, cy, z, drum, radius, n, q, wall_mat="EC_Marble", kind="round", depth=0.9, scroll=True)
    p = P("EC_Trim").to(radius, 0).cornice(1.1, 1.6).brk().m("EC_Gold").up(0.22).brk().m("EC_Trim").to(radius + 0.7, 2.0)
    lathe(mb, p, n, cx, cy, z, flat=True, apothem=True)
    z += 2.0
    z = shaft_tier(mb, cx, cy, z, 3.0, radius - 0.4, n, q, wall_mat="EC_Trim", kind="round", depth=0.4)
    z = band(mb, cx, cy, z, radius - 0.4, n, h=0.7, proj=0.5, mat="EC_Gold", gold_line=False, q=q)
    r = radius - 0.2
    h = r * 1.08
    fn = egg(r, h, 0.0, sharp=2.5, belly=0.54)
    up = 40 if q >= 2 else 20
    around = 96 if q >= 2 else 48
    lathe(mb, P("EC_Trim").to(r * 0.9, -0.15).to(r * 0.99, -0.05).brk().m("EC_Gold").torus(0.22, 0.34, 4), around, cx, cy, z)
    lathe(mb, P("EC_DomeTile").to(*fn(0.0)).curve(fn, up), around, cx, cy, z + 0.2, tile=(24 * 6, 1.2))
    z += 0.2
    t_top = 0.93
    ribs(mb, fn, 24, cx, cy, z, up, 0.5, 0.2, t0=0.0, t1=t_top)
    # Gold hoops round the dome, and gems between the ribs.
    for t_ in (0.28, 0.56):
        rr, zz = fn(t_)
        lathe(mb, P("EC_Gold").to(rr + 0.02, -0.14).torus(0.13, 0.28, 4), around, cx, cy, z + zz)
    if q >= 1:
        for t_, count, size in ((0.14, 24, 0.85), (0.42, 24, 0.68), (0.7, 12, 0.6)):
            rr, zz = fn(t_)
            for k in range(count):
                a = tau * (k + 0.5) / count
                mb.push(wall(cx + rr * cos(a), cy + rr * sin(a), z + zz, cos(a), sin(a)))
                gem(mb, 0.0, 0.0, size * 0.62, size, proud=0.24, rim=0.1)
                mb.pop()
    # A small lantern: it should read as the dome's finial, not as another dome.
    rt, zt = fn(t_top)
    z_l = z + zt
    lr = radius * 0.11
    lathe(mb, P("EC_Gold").to(rt + 0.4, -0.5).up(0.4).brk().to(lr + 0.3, 0.3).to(lr, 0.5), 24, cx, cy, z_l)
    z_l = shaft_tier(mb, cx, cy, z_l + 0.5, 3.0, lr, 8, q, wall_mat="EC_Trim", kind="round", depth=0.25)
    z_l = band(mb, cx, cy, z_l, lr, 8, h=0.4, proj=0.3, mat="EC_Gold", gold_line=False)
    return spire_cap(mb, cx, cy, z_l, lr * 1.2, "egg", q, ribs_n=8)


def portal(mb, q):
    """The palace door within a great recessed arch, its rings stepping in; over it a frieze, and a pointed crest with the city's
    great gem. The floor is the street, the inner end the door's plane, so the door and its leaves stay where the rooms expect them."""
    z0 = STREET
    half = 9.5
    face_y = 66.0
    deep = 5.7
    pier_top = 27.4
    crest = 7.0
    arch_w, spring, apex = 13.2, 14.5, 24.6
    n_arc = 24 if q >= 2 else 12
    rings = 5 if q >= 2 else 3
    step = 0.6 / rings

    def ring(k):
        s = 1.0 - k * step
        return arch(arch_w * s, 0.0, spring * (0.62 + 0.38 * s), apex * (0.66 + 0.34 * s), "keel", n=n_arc)

    top_edge = [(-half + 2 * half * i / 24, pier_top + crest * (1 - abs(-1 + 2 * i / 24) ** 1.5)) for i in range(25)]
    mb.push(wall(0.0, face_y, z0, 0.0, -1.0))
    between(mb, -half, half, arch_top(ring(0), 0.0, -half, half), top_edge, "EC_Marble")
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
            mb.face([ao[i], ao[j], am[j], am[i]], "EC_Trim" if k % 2 == 0 else "EC_Verde", smooth=False)
        bo = [mb.v(p[0], p[1], w1) for p in outer]
        bi = [mb.v(p[0], p[1], w1) for p in inner]
        for i in range(1, n):
            j = (i + 1) % n
            mb.face([bi[i], bo[i], bo[j], bi[j]], "EC_Verde" if k % 2 == 0 else "EC_Marble")
        if q >= 1 and k % 2 == 0:
            for i in range(3, n - 1, 2 if q >= 2 else 4):
                mx = (outer[i][0] + inner[i][0]) / 2
                my = (outer[i][1] + inner[i][1]) / 2
                gem(mb, mx, my, 0.16 + 0.015 * (rings - k), 0.22 + 0.02 * (rings - k), w0=w1, proud=0.09, rim=0.03)
        sweep(mb, inner[1:], [(-0.05, w1), (-0.05, w1 + 0.16), (0.06, w1 + 0.16), (0.1, w1)], "EC_Gold", closed=False, smooth=False)
    # The back of the recess, round the door; a tall stained light over the door.
    last = ring(rings)
    door = arch(DOOR_W, 0.0, DOOR_SPRING, DOOR_TOP, "round", n=14)
    mb.push(move(0.0, 0.0, -deep))
    half_last = max(abs(p[0]) for p in last)
    between(mb, -half_last, half_last, arch_top(door, 0.0, -half_last, half_last), arch_top(last), "EC_Marble")
    sweep(mb, door[1:], frame_profile(0.24, 0.16, 2), "EC_Trim", closed=False)
    sweep(mb, door[1:], [(0.24, 0.16), (0.24, 0.24), (0.28, 0.24), (0.32, 0.0)], "EC_Gold", closed=False, smooth=False)
    light_top = max(p[1] for p in last) - 0.9
    light_w = min(2.8, half_last * 1.05)
    light_base = DOOR_TOP + 1.2
    if light_top - light_base > 1.0:
        lspring = max(light_base + 0.4, light_top - light_w * 1.05)
        light = arch(light_w, light_base, lspring, light_top, "lancet", n=10)
        mb.face([mb.v(p[0], p[1], 0.04) for p in light], "EC_Glass")
        sweep(mb, light, frame_profile(0.2, 0.12, q), "EC_Trim")
        tracery(mb, light_w, light_base, lspring, light_top, "lancet", 0.0, q, bars=2)
    n = len(door)
    a = [mb.v(p[0], p[1], 0.0) for p in door]
    b = [mb.v(p[0], p[1], -0.3) for p in door]
    for i in range(1, n):
        j = (i + 1) % n
        mb.face([a[i], a[j], b[j], b[i]], "EC_Deep", smooth=False)
    mb.pop()
    # The piers: a tall green panel over a shorter one, gems up each. Slim columns against them.
    pier_u0, pier_u1 = arch_w / 2 + 1.0, half - 0.32
    for side in (-1, 1):
        a, b = sorted((side * pier_u0, side * pier_u1))
        for v0, v1 in ((1.9, 8.4), (9.0, 24.4)):
            wbox(mb, a, b, v0, v1, 0.0, 0.03, "EC_Verde")
            panel = [(a + (b - a) * i / 3, v0) for i in range(3)] + [(b, v0 + (v1 - v0) * i / 8) for i in range(8)] + [(b - (b - a) * i / 3, v1) for i in range(3)] + [(a, v1 - (v1 - v0) * i / 8) for i in range(8)]
            sweep(mb, panel, [(-0.1, 0.03), (-0.07, 0.13), (0.0, 0.13), (0.05, 0.03)], "EC_Gold", smooth=False)
            cu = (a + b) / 2
            count = max(1, int((v1 - v0) / 3.2))
            for i in range(count):
                gem(mb, cu, v0 + (v1 - v0) * (i + 0.5) / count, 0.3, 0.56, w0=0.03, proud=0.12, rim=0.06)
    # Over the arch: a hood of gold following its curve, and a medallion in each spandrel, a gem in rings of gold and stone.
    outer_arch = ring(0)
    sweep(mb, outer_arch[2:-1], [(0.34, 0.0), (0.34, 0.1), (0.42, 0.14), (0.5, 0.1), (0.5, 0.0)], "EC_Gold", closed=False, smooth=False)
    sweep(mb, outer_arch[2:-1], [(0.5, 0.0), (0.5, 0.06), (0.74, 0.06), (0.74, 0.0)], "EC_Verde", closed=False, smooth=False)
    sweep(mb, outer_arch[2:-1], [(0.74, 0.0), (0.74, 0.08), (0.8, 0.08), (0.8, 0.0)], "EC_Gold", closed=False, smooth=False)
    if q >= 1:
        for side in (-1, 1):
            cu, cv = side * 6.0, apex - 2.2
            rad = 1.05
            for r_, prof, mat in ((rad, [(0.0, 0.0), (0.0, 0.14), (0.1, 0.18), (0.2, 0.14), (0.2, 0.0)], "EC_Gold"), (rad * 0.66, [(0.0, 0.0), (0.0, 0.1), (0.08, 0.1), (0.08, 0.0)], "EC_Gold")):
                ring_pts = [(cu + r_ * cos(tau * i / 28), cv + r_ * sin(tau * i / 28)) for i in range(28)]
                sweep(mb, ring_pts, prof, mat, smooth=False)
            disc = [(cu + rad * cos(tau * i / 28), cv + rad * sin(tau * i / 28)) for i in range(28)]
            mb.face([mb.v(pt[0], pt[1], 0.03) for pt in disc], "EC_Verde")
            gem(mb, cu, cv, 0.42, 0.6, w0=0.03, proud=0.2, rim=0.08)
            for i in range(8):
                ang = tau * (i + 0.5) / 8
                gem(mb, cu + rad * 0.83 * cos(ang), cv + rad * 0.83 * sin(ang), 0.07, 0.07, w0=0.03, proud=0.05, rim=0.0)
    # The frieze across the pier tops, the great gem in the crest, gold along the crest's edge.
    frieze(mb, -half, half, pier_top - 1.5, pier_top - 0.4, q, wall_mat="EC_Verde")
    wbox(mb, -half - 0.1, half + 0.1, pier_top - 0.4, pier_top - 0.1, 0.0, 0.34, "EC_Trim", chamfer=0.06)
    gem(mb, 0.0, pier_top + 3.0, 1.15, 1.95, proud=0.55, rim=0.22)
    if q >= 1:
        for side in (-1, 1):
            for u, v, s in ((3.4, pier_top + 2.0, 0.42), (5.8, pier_top + 1.0, 0.32)):
                gem(mb, side * u, v, s * 0.62, s, proud=0.14, rim=0.05)
    edge = list(top_edge)
    sweep(mb, edge, [(-0.4, 0.0), (-0.4, 0.28), (-0.06, 0.34), (0.0, 0.42), (0.1, 0.42), (0.12, 0.0)], "EC_Trim", closed=False, smooth=False)
    sweep(mb, edge, [(-0.5, 0.0), (-0.5, 0.2), (-0.42, 0.2), (-0.42, 0.0)], "EC_Gold", closed=False, smooth=False)
    mb.pop()
    # Behind the crest, its back and the roof between; the piers' outer sides; pinnacles on the piers, the crystal on the crest.
    mb.push(wall(0.0, face_y + deep, z0, 0.0, 1.0))
    back_edge = [(-u, v) for u, v in reversed(top_edge)]
    between(mb, -half, half, [(-half, pier_top - 8), (half, pier_top - 8)], back_edge, "EC_Marble")
    mb.pop()
    for a_, b_ in zip(top_edge, top_edge[1:]):
        mb.face([mb.v(a_[0], face_y, z0 + a_[1]), mb.v(b_[0], face_y, z0 + b_[1]), mb.v(b_[0], face_y + deep, z0 + b_[1]), mb.v(a_[0], face_y + deep, z0 + a_[1])], "EC_DomeTile")
    for side in (-1, 1):
        mb.push(wall(side * half, face_y + deep / 2, z0, side * 1.0, 0.0))
        wbox(mb, -deep / 2, deep / 2, 0.0, pier_top, -0.02, 0.0, "EC_Marble")
        mb.pop()
        lathe(mb, P("EC_Trim").to(0.46, 0).up(0.6).brk().ogee(-0.2, 0.3, 3).to(0.26, spring * 0.92).brk().m("EC_Gold").torus(0.1, 0.28, 4).m("EC_Trim").to(0.36, spring * 0.92 + 0.8).brk().to(0.0, spring * 0.92 + 1.4),
              12 if q >= 2 else 6, side * (arch_w / 2 + 0.55), face_y - 0.42, z0)
        lathe(mb, P("EC_Trim").to(0.62, 0).up(0.3).brk().to(0.45, 0.45).to(0.45, 1.5).brk().m("EC_Gold").up(0.08, 0.1).brk().m("EC_Trim").to(0.0, 1.85), 8, side * (half - 0.45), face_y + 0.5, z0 + pier_top, flat=True)
        finial(mb, side * (half - 0.45), face_y + 0.5, z0 + pier_top + 1.8, s=0.62, n=8)
    finial(mb, 0.0, face_y + 0.4, z0 + pier_top + crest - 0.25, s=1.15, n=10)
    return pier_top + crest


def in_ivory(mb):
    """The palace is the one building of pale stone (ART-160): an emerald only looks precious against something light."""
    swap = {M["EC_Marble"]: M["EC_Ivory"], M["EC_Jade"]: M["EC_Verde"]}
    mb.mats = [swap.get(m, m) for m in mb.mats]
    return mb


def turret(name, a, h, q, cap="dome", tiers=2):
    """The palace's own tower: eight-sided, stocky, a plain base, long windows above, a ribbed dome and a crystal (ART-160)."""
    return tower(name, a, h, q=q, n=8, cap=cap, wall_mat="EC_Marble", cap_ratio=1.22, tiers=tiers + 1, blind=1, rounds=False)


def palace_portal(name, q=2):
    """What stands south of the door's plane: the frontispiece and its twin towers. Seen from inside through the open door."""
    mb = MB(name)
    portal(mb, q)
    for side in (-1, 1):
        _graft(mb, turret("portalTower", 2.9, 46.0, q), side * 12.2, 68.8, STREET)
    return in_ivory(mb)


def palace_body(name, q=2):
    """The shell round the rooms: low galleries spreading wide, wings of two orders, the mass over the hall, the rotunda and the great
    dome ringed with turrets. Top about 90 m."""
    mb = MB(name)
    z0 = STREET
    arcade = {"width_share": 0.78, "top_share": 0.9, "lights": 3, "sill_share": 0.03, "depth": 1.6}
    levels = [(9.0, "keel", arcade),
              (9.0, "lancet", {"width_share": 0.5, "top_share": 0.9, "lights": 2}),
              (3.6, "round", {"width_share": 0.4, "top_share": 0.86, "lights": 1, "gem_top": False, "depth": 0.3})]
    low = [(9.0, "keel", arcade), (3.4, "round", {"width_share": 0.4, "top_share": 0.86, "lights": 1, "gem_top": False, "depth": 0.3})]
    top = 0.0

    def columns(x0, x1, height):
        count = max(1, round((x1 - x0) / 4.8))
        for i in range(count + 1):
            wx = x0 + (x1 - x0) * i / count
            mb.push(wall(wx, 71.6, z0, 0.0, -1.0))
            wcolumn(mb, 0.0, 0.5, 0.0, height, 0.24, q)
            mb.pop()

    for side in (-1, 1):
        x0, x1 = (10.4, 24.0) if side > 0 else (-24.0, -10.4)
        top = block(mb, x0, 71.6, x1, 118.0, z0, levels, 4.8, q)
        columns(x0, x1, 8.7)
        gx0, gx1 = (24.0, 46.0) if side > 0 else (-46.0, -24.0)
        block(mb, gx0, 71.6, gx1, 86.0, z0, low, 4.8, q, cornice=0.8)
        columns(gx0, gx1, 8.7)
        # Turrets: at the wings' south corners, the galleries' ends, and four round the great dome.
        _graft(mb, turret("cornerTower", 3.3, 40.0, q), side * 24.0, 70.4, z0)
        _graft(mb, turret("endTower", 3.2, 27.0, q, tiers=1), side * 46.0, 71.0, z0)
        for y in (87.0, 123.0):
            _graft(mb, turret("domeTower", 3.0, 62.0, q, tiers=3), side * 21.5, y, z0)
    # The body between the wings, behind the frontispiece, over the hall: it hides the hall's flat roof.
    plan = rect_plan(-10.4, 72.0, 10.4, 92.5)
    plan_sweep(mb, plan, P("EC_Marble").to(0.0, 7.8).to(0.0, top - z0).brk().m("EC_Trim").cornice(0.9, 1.2), z0)
    cap(mb, rect_plan(-11.3, 71.1, 11.3, 93.4), top + 1.2, "EC_Trim")
    # The rotunda, then the great dome on top.
    plan_r = 20.0
    lathe(mb, P("EC_Marble").to(plan_r + 1.2, 0).to(plan_r + 1.0, top - z0).brk().m("EC_Trim").cornice(0.6, 1.2).to(plan_r, top - z0 + 1.2), 32, 0.0, 105.0, z0, flat=True, apothem=True)
    great_dome(mb, 0.0, 105.0, top + 1.2, plan_r, q)
    return in_ivory(mb)


def palace_leaf(name, side, q=2):
    """One leaf of the palace door, in the city gate's language (ART-235): deep green marble, a double gold line inside the edge, a
    pointed panel, a row of gems round the head, a great gem split down the meeting edge, a tall gold pull. Origin on its hinge,
    closed in the plane y 0; side +1 hangs on the east jamb and reaches west."""
    mb = MB(name)
    half = DOOR_W / 2
    outline = arch(DOOR_W, 0.0, DOOR_SPRING, DOOR_TOP, "round", n=14)
    top_edge = arch_top(outline)
    thick = 0.25
    gold_line = [(-0.035, 0.0), (-0.02, 0.05), (0.02, 0.05), (0.035, 0.0)]
    for ny in (-1.0, 1.0):
        sign = 1.0 if ny < 0 else -1.0
        mb.push(move(-side * half, 0.0))
        mb.push(wall(0.0, ny * thick / 2, 0.0, 0.0, ny))
        s = side * sign        # which way the leaf runs from its meeting edge (u = 0) to its hinge, on this face
        lo, hi = sorted((0.0, s * half))
        line = sorted(((p[0] * sign, p[1]) for p in top_edge), key=lambda p: p[0])
        between(mb, lo, hi, [(lo, 0.0), (hi, 0.0)], line, "EC_Verde")

        def half_arch(inset):
            inner = arch(DOOR_W - 2 * inset, inset, DOOR_SPRING, DOOR_TOP - inset, "round", n=14)
            side_pts = [(p[0] * sign, p[1]) for p in inner]
            keep = [p for p in side_pts if p[0] * s > 0.0]
            meet = 0.08 * s
            return ccw([(meet, inset)] + sorted(keep, key=lambda p: (p[1] > DOOR_SPRING, -abs(p[0]) if p[1] > DOOR_SPRING else p[1])) + [(meet, DOOR_TOP - inset)])

        sweep(mb, half_arch(0.14), gold_line, "EC_Gold", smooth=False)
        sweep(mb, half_arch(0.24), gold_line, "EC_Gold", smooth=False)
        # The pointed panel, raised a little.
        pw = half - 0.56
        cu = s * (half / 2 - 0.03)
        pointed = arch(pw, 0.5, 5.6, 7.15, "lancet", n=10, cu=cu)
        mb.face([mb.v(p[0], p[1], 0.03) for p in pointed], "EC_Verde")
        sweep(mb, pointed, [(0.0, 0.03), (0.03, 0.06), (0.06, 0.03), (0.08, 0.0)], "EC_Gold", smooth=False)
        # Gems round the head, between the line and the panel.
        for a_ in (0.2, 0.52, 0.84):
            th = a_ * pi / 2
            gu, gv = s * (half - 0.46) * sin(th), DOOR_SPRING + (DOOR_TOP - DOOR_SPRING - 0.46) * cos(th)
            gem(mb, gu, gv, 0.09, 0.14, proud=0.05, rim=0.02)
        gem(mb, cu, 2.0, 0.17, 0.3, w0=0.03, proud=0.07, rim=0.03)
        # The great gem, half of it, on the meeting edge.
        rw, rh, gv0 = 0.42, 0.66, 4.3
        a0 = ccw([(0.0, gv0 - rh), (s * rw, gv0), (0.0, gv0 + rh)])
        ring0 = [mb.v(p[0], p[1], 0.05) for p in a0]
        ring1 = [mb.v(p[0] * 0.55, gv0 + (p[1] - gv0) * 0.55, 0.15) for p in a0]
        for i in range(3):
            j = (i + 1) % 3
            mb.face([ring0[i], ring0[j], ring1[j], ring1[i]], "EC_Emerald")
        mb.face(ring1, "EC_Emerald")
        sweep(mb, a0, [(0.0, 0.05), (0.0, 0.09), (0.05, 0.09), (0.07, 0.0)], "EC_Gold", smooth=False)
        # The pull: a gold rod with an emerald in it, standing off the leaf on two brackets.
        u_pull = s * 0.62
        wbox(mb, u_pull - 0.03, u_pull + 0.03, 2.9, 2.96, 0.0, 0.1, "EC_Gold")
        wbox(mb, u_pull - 0.03, u_pull + 0.03, 3.64 + 1.4, 3.7 + 1.4, 0.0, 0.1, "EC_Gold")
        mb.push(lambda x_, y_, z_: (x_, z_, -y_))
        lathe(mb, P("EC_Gold").to(0.0, 2.7).to(0.04, 2.86).to(0.028, 3.0).to(0.028, 3.72).brk().m("EC_Emerald").to(0.07, 3.84).to(0.07, 4.2).to(0.028, 4.34).brk().m("EC_Gold").to(0.028, 5.0).to(0.04, 5.2).to(0.0, 5.36), 8, u_pull, -0.1, 0.0)
        mb.pop()
        mb.pop()
        mb.pop()
    # The edges: round the outline and down the meeting edge.
    mb.push(move(-side * half, 0.0))
    line = sorted(((p[0], p[1]) for p in top_edge if p[0] * side >= -1e-6), key=lambda p: -p[0] * side)
    pts = [(side * half, 0.0)] + line + [(0.0, 0.0)]
    for a_, b_ in zip(pts, pts[1:]):
        f = [mb.v(a_[0], -thick / 2, a_[1]), mb.v(b_[0], -thick / 2, b_[1]), mb.v(b_[0], thick / 2, b_[1]), mb.v(a_[0], thick / 2, a_[1])]
        mb.face(f if side < 0 else list(reversed(f)), "EC_Verde")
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
