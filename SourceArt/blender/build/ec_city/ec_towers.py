"""The Emerald City's towers (ART-090's skyline): tall jade shafts, long lancet windows, gold belts, pointed caps.

q is the detail: 2 up close (hero), 1 from across the city, 0 on the skyline. Each level is drawn by the same code, so the
LODs keep one silhouette instead of being decimated."""
from math import pi, tau, cos, sin, tan
from ec_kit import (MB, P, lathe, wall, move, wbox, arch, opening, frame_profile, tracery, gem, sweep, scroll_pair, finial,
                    egg, onion, ribs, ribbon)


def side_of(apothem, n):
    return 2 * apothem * tan(pi / n)


def shaft_tier(mb, cx, cy, z0, h, apothem, n, q, wall_mat="EC_Jade", kind="lancet", lights=1, depth=0.5, th0=0.0, scroll=False, blind=False):
    """One tier of an n-sided shaft: a real lancet opening in each side, a colonnette standing at each corner. Blind: no opening,
    plain stone with a thin framed panel and a gem, the rest for the eye between the rows of windows."""
    s = side_of(apothem, n)
    for k in range(n):
        a = th0 + tau * k / n
        mb.push(wall(cx + apothem * cos(a), cy + apothem * sin(a), z0, cos(a), sin(a)))
        if blind:
            mb.face([mb.v(-s / 2, 0.0, 0.0), mb.v(s / 2, 0.0, 0.0), mb.v(s / 2, h, 0.0), mb.v(-s / 2, h, 0.0)], wall_mat)
            if q >= 1 and s > 0.9:
                u0, u1, v0, v1 = -s * 0.32, s * 0.32, h * 0.12, h * 0.88
                panel = [(u0 + (u1 - u0) * i / 3, v0) for i in range(3)] + [(u1, v0 + (v1 - v0) * i / 6) for i in range(6)] + [(u1 - (u1 - u0) * i / 3, v1) for i in range(3)] + [(u0, v1 - (v1 - v0) * i / 6) for i in range(6)]
                sweep(mb, panel, [(-0.04, 0.0), (-0.02, 0.05), (0.02, 0.05), (0.04, 0.0)], "EC_Gold", smooth=False)
                gem(mb, 0.0, h * 0.5, min(0.32, s * 0.2), min(0.62, s * 0.34), proud=0.1, rim=0.04)
            mb.pop()
            continue
        w = s * 0.5 / lights
        sill = max(h * 0.05, 0.25)
        top = h * 0.95
        for i in range(lights):
            cu = -s / 2 + s * (i + 0.5) / lights
            spring = top - w * (1.25 if kind == "lancet" else 0.75)
            hole = arch(w, sill, spring, top, kind, n=8 if q >= 2 else 4, cu=cu)
            if lights == 1:
                u0, u1 = -s / 2, s / 2
            else:
                u0, u1 = -s / 2 + s * i / lights, -s / 2 + s * (i + 1) / lights
            frame = frame_profile(min(0.22, w * 0.22), 0.08, q) if q >= 1 else None
            opening(mb, u0, u1, 0.0, h, hole, depth, wall_mat, frame=frame)
            if q >= 1:
                tracery(mb, w, sill, spring, top, kind, depth, q, bars=2 if w > 0.7 else 1, cu=cu)
            if scroll and q >= 2:
                scroll_pair(mb, cu, top + (h - top) * 0.05, w * 0.9, (h - top) * 0.85, 0.02)
        mb.pop()
    # A colonnette on each corner, to catch the light up the shaft.
    if q >= 1:
        r = min(0.2, s * 0.09)
        k_c = 1 / cos(pi / n)
        for k in range(n):
            a = th0 + pi / n + tau * k / n
            lathe(mb, P("EC_Trim").to(r * 1.5, 0).up(0.2).to(r, 0.28).to(r, h - 0.28).to(r * 1.5, h - 0.2).up(0.2).to(0.0, h),
                  8 if q >= 2 else 5, cx + apothem * k_c * cos(a), cy + apothem * k_c * sin(a), z0)
    return z0 + h


def band(mb, cx, cy, z, apothem, n, h=0.5, proj=0.2, mat="EC_Trim", gold_line=True, q=1, th0=0.0, next_apothem=None):
    """A string course round the shaft; a thin gold line on it."""
    p = P(mat).to(apothem, 0).up(h * 0.25, proj * 0.6).brk().up(h * 0.2, proj * 0.4).brk()
    if gold_line:
        p.m("EC_Gold").up(h * 0.15).brk().m(mat)
    p.up(h * 0.15).brk().up(h * 0.25, -proj * 0.5).to(next_apothem or apothem, h)
    lathe(mb, p, n, cx, cy, z, flat=True, th0=th0, apothem=True)
    return z + h


def plinth(mb, cx, cy, z, apothem, n, h, q, th0=0.0):
    """The base: a batter, a moulded torus, a step in to the shaft."""
    p = P("EC_Marble").to(apothem + h * 0.16, 0).up(h * 0.56, -h * 0.03).brk()
    p.m("EC_Trim").up(h * 0.08, h * 0.03).brk().ogee(-h * 0.08, h * 0.16, 4).up(h * 0.05).brk()
    p.m("EC_Gold").torus(0.06, h * 0.05, 4).m("EC_Trim").to(apothem, z * 0 + h)
    lathe(mb, p, n, cx, cy, z, flat=True, th0=th0, apothem=True)
    return z + h


def gem_ring(mb, cx, cy, z, apothem, n, size, th0=0.0, proud=0.12):
    """A gem on every side of the shaft at height z."""
    for k in range(n):
        a = th0 + tau * k / n
        mb.push(wall(cx + apothem * cos(a), cy + apothem * sin(a), z, cos(a), sin(a)))
        gem(mb, 0.0, 0.0, size * 0.62, size, proud=proud, rim=size * 0.14)
        mb.pop()


def belvedere(mb, cx, cy, z, apothem, n, q, th0=0.0):
    """Where the shaft meets its cap: corbels, a gold belt, an open arcade with a pale cornice."""
    s = side_of(apothem, n)
    if q >= 1:
        for k in range(n):
            a = th0 + tau * k / n
            mb.push(wall(cx + apothem * cos(a), cy + apothem * sin(a), z, cos(a), sin(a)))
            for u in (-s * 0.25, s * 0.25):
                for i in range(3):
                    wbox(mb, u - 0.13, u + 0.13, i * 0.22, 0.22 + i * 0.22, 0.0, 0.14 + 0.14 * i, "EC_Trim")
            mb.pop()
    top = z + 0.66
    gallery = apothem + 0.5
    p = P("EC_Trim").to(apothem, 0.0).to(gallery, 0.66).brk().m("EC_Gold").up(0.18).brk().m("EC_Trim").to(gallery - 0.05, 0.84).to(apothem + 0.05, 0.84)
    lathe(mb, p, n, cx, cy, z, flat=True, th0=th0, apothem=True)
    z = top + 0.18
    h = max(1.6, apothem * 0.6)
    sg = side_of(apothem + 0.05, n)
    if q >= 1:
        z = shaft_tier(mb, cx, cy, z, h, apothem + 0.05, n, q, wall_mat="EC_Trim", kind="round", depth=0.25, th0=th0)
    else:
        lathe(mb, P("EC_Trim").to(apothem + 0.05, 0).to(apothem + 0.05, h), n, cx, cy, z, flat=True, th0=th0, apothem=True)
        z += h
    z = band(mb, cx, cy, z, apothem + 0.05, n, h=0.6, proj=0.35, mat="EC_Gold", gold_line=False, q=q, th0=th0)
    return z


def spire_cap(mb, cx, cy, z, r, kind, q, ribs_n=16, th0=0.0):
    """The cap: a pointed egg (ART-090's towers), a tall lancet (the great tower) or a needle; ribs, a collar, a gold finial."""
    if kind == "crystal":
        lathe(mb, P("EC_Trim").to(r * 0.78, -0.12).to(r * 0.97, -0.04).brk().m("EC_Gold").torus(0.1 + r * 0.02, 0.16, 4), 24 if q >= 1 else 8, cx, cy, z)
        return finial(mb, cx, cy, z + 0.12, s=r * 0.85, n=12 if q >= 2 else 6)
    if kind == "dome":
        h, fn = r * 1.25, egg(r, r * 1.25, 0.0, sharp=2.1, belly=0.6)
    elif kind == "egg":
        h, fn = r * 2.15, egg(r, r * 2.15, 0.0, sharp=1.7, belly=0.72)
    elif kind == "lance":
        h, fn = r * 3.8, egg(r, r * 3.8, 0.0, sharp=1.45, belly=0.82)
    else:   # needle
        h, fn = r * 6.5, egg(r, r * 6.5, 0.0, sharp=1.05, belly=1.0)
    up = 22 if q >= 2 else 14 if q >= 1 else 8
    around = 48 if q >= 2 else 24 if q >= 1 else 12
    # The eave: closes the underside back to the shaft, a gold roll at the lip.
    lip = P("EC_Trim").to(r * 0.78, -0.12).to(r * 0.97, -0.04).brk().m("EC_Gold").torus(0.1 + r * 0.02, 0.16, 4)
    lathe(mb, lip, around, cx, cy, z)
    p = P("EC_DomeTile").to(*fn(0.0))
    p.curve(fn, up)
    lathe(mb, p, around, cx, cy, z + 0.12, th0=th0, tile=(ribs_n * 4, max(0.5, r * 0.3)))
    z += 0.12
    if q >= 1:
        ribs(mb, fn, ribs_n if q >= 2 else ribs_n // 2, cx, cy, z, up, max(0.06, r * 0.035), max(0.03, r * 0.012), th0=th0)
    finial(mb, cx, cy, z + h * 0.97, s=max(0.55, r * 0.34), n=10 if q >= 2 else 6)
    return z + h


def tower(name, apothem, height, q=1, n=12, cap="egg", wall_mat="EC_Jade", cap_ratio=1.18, tiers=None, gem_rings=True, blind=1, rounds=True):
    """A free-standing tower, feet at the origin: the plinth, a plain lower part, long tiers of lancets each a little narrower,
    a belt, a cap. height is to the finial's foot. A plain base and a rest between the rows keep it from reading as all slits."""
    mb = MB(name)
    n_q = n if q >= 1 else max(8, n // 2)
    cap_r = apothem * cap_ratio
    cap_h = {"crystal": cap_r * 2.9, "dome": cap_r * 1.25, "egg": cap_r * 2.15, "lance": cap_r * 3.8, "needle": cap_r * 6.5}[cap]
    z = plinth(mb, 0.0, 0.0, 0.0, apothem, n_q, max(2.6, apothem * 0.9), q)
    shaft = height - cap_h - z - max(1.6, apothem * 0.6) - 1.9
    count = tiers or max(2, round(shaft / max(13.0, apothem * 5.0)))
    short = min(3.2, shaft * 0.09) if rounds else 0.0
    tall = (shaft - short * (count - 1) - 1.2 * (count - 1)) / count
    a = apothem
    taper = 0.05
    for i in range(count):
        if q >= 1:
            z = shaft_tier(mb, 0.0, 0.0, z, tall, a, n_q, q, wall_mat if i >= blind else "EC_Marble" if wall_mat == "EC_Jade" else wall_mat, scroll=i >= blind, blind=i < blind)
        else:
            z = simple_tier(mb, z, tall, a, n_q, wall_mat, glass=i >= blind)
        if i < count - 1:
            z = band(mb, 0.0, 0.0, z, a, n_q, h=0.6, proj=0.18, q=q)
            if rounds:
                if q >= 1:
                    z = shaft_tier(mb, 0.0, 0.0, z, short, a, n_q, q, "EC_Marble", kind="round", depth=0.3)
                else:
                    z = simple_tier(mb, z, short, a, n_q, "EC_Marble")
            a2 = a * (1 - taper)
            z = band(mb, 0.0, 0.0, z, a, n_q, h=0.6, proj=0.16, q=q, next_apothem=a2)
            a = a2
    z = band(mb, 0.0, 0.0, z, a, n_q, h=0.6, proj=0.22, q=q)
    apothem = a
    cap_r = apothem * cap_ratio
    z = belvedere(mb, 0.0, 0.0, z, apothem, n_q, q)
    spire_cap(mb, 0.0, 0.0, z, cap_r, cap, q)
    return mb


def grand_spire(name, q=1):
    """The great tower of ART-090: three stages stepping in, slim shafts climbing its shoulders, a tall lancet cap, the
    star of the city on its tip. Feet at the origin, about 165 m to the point."""
    mb = MB(name)
    n1, n2, n3 = (24, 24, 16) if q >= 1 else (12, 12, 8)
    a1, a2, a3 = 10.0, 8.2, 6.4
    z = plinth(mb, 0.0, 0.0, 0.0, a1, n1, 7.0, q)

    def stage(z, apothem, n, height, count):
        th = (height - 0.6 * (count - 1)) / count
        for i in range(count):
            if q >= 1:
                z = shaft_tier(mb, 0.0, 0.0, z, th, apothem, n, q, "EC_Jade", lights=1, depth=0.8, scroll=True)
            else:
                mb.push(move(0.0, 0.0))
                z = simple_tier(mb, z, th, apothem, n, "EC_Jade")
                mb.pop()
            if i < count - 1:
                z = band(mb, 0.0, 0.0, z, apothem, n, h=0.6, proj=0.2, q=q)
                if q >= 1:
                    gem_ring(mb, 0.0, 0.0, z + 0.9, apothem, n // 2, 0.5, proud=0.14)
        return z

    def setback(z, a_from, a_to, n):
        p = P("EC_Trim").to(a_from, 0).up(0.5, 0.25).brk().m("EC_Gold").up(0.2).brk().m("EC_Trim").up(0.25, 0.12).brk().to(a_to, 2.2).brk().m("EC_Gold").up(0.14)
        lathe(mb, p, n, 0.0, 0.0, z, flat=True, apothem=True)
        return z + 2.34

    z = stage(z, a1, n1, 62.0, 3)
    z = setback(z, a1, a2, n1)
    z = stage(z, a2, n2, 42.0, 2)
    z = setback(z, a2, a3, n2)
    z = stage(z, a3, n3, 24.0, 1)
    z = band(mb, 0.0, 0.0, z, a3, n3, h=0.7, proj=0.25, q=q)
    z = belvedere(mb, 0.0, 0.0, z, a3, n3, q)
    top = spire_cap(mb, 0.0, 0.0, z, a3 * 1.12, "lance", q, ribs_n=16)

    # The shoulder shafts: tall slim towers fused to the shaft, each its own height, like crystals on a stem.
    for x, y, a, h, cap_kind in ((-10.5, -3.0, 2.3, 118.0, "needle"), (10.2, -4.0, 2.0, 96.0, "needle"), (4.0, -10.6, 2.6, 78.0, "egg"),
                                 (-5.0, -10.2, 2.2, 62.0, "egg"), (-8.5, 7.0, 2.2, 88.0, "egg"), (8.0, 7.0, 2.4, 108.0, "needle")):
        part = tower("shoulder", a, h, q=q, n=12 if q >= 1 else 8, cap=cap_kind, tiers=max(2, int(h / 22.0)))
        offset = len(mb.vx)
        mb.vx.extend((px + x, py + y, pz) for px, py, pz in part.vx)
        for i, face in enumerate(part.faces):
            mb.faces.append([k + offset for k in face])
            mb.mats.append(part.mats[i])
            mb.smooth.append(part.smooth[i])
            if i in part.uvs:
                mb.uvs[len(mb.faces) - 1] = part.uvs[i]
    return mb


def simple_tier(mb, z, h, apothem, n, wall_mat, glass=True):
    """The skyline's tier: a plain facet with a glass strip proud of it, no holes."""
    lathe(mb, P(wall_mat).to(apothem, 0).to(apothem, h), n, 0.0, 0.0, z, flat=True, apothem=True)
    if not glass:
        return z + h
    s = side_of(apothem, n)
    for k in range(n):
        a = tau * k / n
        mb.push(wall(apothem * cos(a), apothem * sin(a), z, cos(a), sin(a)))
        w = s * 0.56
        hole = arch(w, h * 0.05, h * 0.95 - w * 1.25, h * 0.95, "lancet", n=3)
        mb.face([mb.v(p[0], p[1], 0.02) for p in hole], "EC_Glass")
        mb.pop()
    return z + h
