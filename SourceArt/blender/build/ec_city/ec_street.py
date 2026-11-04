"""The houses and shops along the main street and the square, which she walks right past: the closest looks in the city.

Each part fills its plot exactly (OzProps6.Building's sizes), base centre at the origin, front to the south (-y), which the FBX
axes turn to Unity's +Z, the way the old Tripo houses faced. Book XI: "houses all built of green marble and studded everywhere
with sparkling emeralds ... window panes were of green glass"; little shops selling green things. Styles differ so a row of
them doesn't read as one model: the roof, the windows' arch and the door's surround change with the variant."""
from math import pi, tau, cos, sin
from ec_kit import (MB, P, lathe, plan_sweep, rect_plan, cap, wall, move, wbox, arch, opening, frame_profile, tracery, gem, sweep,
                    finial, egg, ribs, ribbon, spiral, between, arch_top, wall_with_hole, frieze)
from ec_palace import pilaster, facade_bay, balustrade, _graft
from ec_towers import tower
from ec_dress import balconette, window_box, awning_over, wall_lantern, banner

STYLES = [
    dict(window="keel", upper="round", roof="mansard", wall="EC_Marble"),
    dict(window="round", upper="lancet", roof="dome", wall="EC_Marble"),
    dict(window="lancet", upper="keel", roof="stepped", wall="EC_Jade"),
]


def door_bay(mb, u0, u1, h, q, width=1.7, top=3.0, shop=False):
    """A real doorway: a moulded surround, recessed double doors with panels and a gem each, a stained fanlight over them."""
    cu = (u0 + u1) / 2
    spring = top - width * 0.42
    hole = arch(width, 0.0, spring, top, "keel", n=10, cu=cu)
    half = (u1 - u0) / 2
    between(mb, u0, u1, arch_top(hole, 0.0, u0, u1), [(u0, h), (u1, h)], "EC_Marble")
    depth = 0.42
    # The reveal, the door slab and the fanlight behind it.
    n = len(hole)
    a = [mb.v(p[0], p[1], 0.0) for p in hole]
    b = [mb.v(p[0], p[1], -depth) for p in hole]
    for i in range(1, n):
        j = (i + 1) % n
        mb.face([a[i], a[j], b[j], b[i]], "EC_Trim", smooth=False)
    leaf_top = spring - 0.02
    mb.push(move(0.0, 0.0, -depth))
    fan = [p for p in hole if p[1] >= spring - 1e-3]
    mb.face([mb.v(p[0], p[1], 0.0) for p in fan], "EC_Glass")
    wbox(mb, cu - width / 2, cu + width / 2, 0.0, leaf_top, -0.02, 0.0, "EC_Deep")
    wbox(mb, cu - width / 2, cu + width / 2, leaf_top - 0.03, leaf_top + 0.05, 0.0, 0.05, "EC_Gold")
    wbox(mb, cu - 0.02, cu + 0.02, 0.0, leaf_top, 0.0, 0.03, "EC_Gold")
    if q >= 1:
        for side in (-1, 1):
            lc = cu + side * width / 4
            lw = width / 2 - 0.2
            for v0, v1 in ((0.18, 1.0), (1.14, leaf_top - 0.16)):
                wbox(mb, lc - lw / 2, lc + lw / 2, v0, v1, 0.0, 0.025, "EC_Marble", chamfer=0.012)
                edge = [(lc - lw / 2, v0), (lc + lw / 2, v0), (lc + lw / 2, v1), (lc - lw / 2, v1)]
                dense = [(edge[i][0] + (edge[(i + 1) % 4][0] - edge[i][0]) * t / 4, edge[i][1] + (edge[(i + 1) % 4][1] - edge[i][1]) * t / 4) for i in range(4) for t in range(4)]
                sweep(mb, dense, [(-0.02, 0.025), (0.0, 0.04), (0.02, 0.025)], "EC_Gold", smooth=False)
            gem(mb, lc, (1.14 + leaf_top - 0.16) / 2, 0.11, 0.2, w0=0.025, proud=0.05, rim=0.02)
            # The handle.
            lathe(mb, P("EC_Gold").to(0.035, 0).to(0.035, 0.28).to(0.0, 0.3), 6, 0, 0, 0) if False else None
            wbox(mb, cu + side * 0.1 - 0.02, cu + side * 0.1 + 0.02, 1.0, 1.25, 0.0, 0.06, "EC_Gold")
    mb.pop()
    # The surround.
    sweep(mb, hole[1:], frame_profile(0.2, 0.14, q), "EC_Trim", closed=False)
    sweep(mb, hole[1:], [(0.2, 0.14), (0.2, 0.2), (0.24, 0.2), (0.27, 0.0)], "EC_Gold", closed=False, smooth=False)
    if q >= 1:
        gem(mb, cu, top + 0.3, 0.16, 0.26, proud=0.09, rim=0.035)
        if q >= 2:
            for side in (-1, 1):
                base = (cu + side * width * 0.46, spring + 0.25)
                pts = [(base[0] + side * 0.5 * t, base[1] + 0.32 * t ** 0.8) for t in [i / 7 for i in range(8)]]
                pts += spiral(pts[-1][0] - side * 0.06, pts[-1][1], 0.06, 0.012, 0.0 if side > 0 else pi, side * 1.1, 6)[1:]
                ribbon(mb, pts, 0.05, 0.03)


def roof(mb, w, d, z, kind, q):
    """Over the cornice: a scale-tiled mansard with dormers, a dome on a drum, or stepped gables with a little lantern."""
    plan = rect_plan(-w / 2, -d / 2, w / 2, d / 2)
    if kind == "mansard":
        rise = min(2.6, w * 0.3)
        inset = rise * 0.42
        plan_sweep(mb, plan, P("EC_DomeTile").to(0.1, 0.0).to(-inset, rise).brk().m("EC_Gold").up(0.1).brk().to(-inset - 0.1, rise + 0.12), z)
        cap(mb, rect_plan(-w / 2 + inset + 0.1, -d / 2 + inset + 0.1, w / 2 - inset - 0.1, d / 2 - inset - 0.1), z + rise + 0.12, "EC_DomeTile")
        # Dormers on the street's slope.
        count = max(1, int(w / 2.8))
        for i in range(count):
            cu = -w / 2 + w * (i + 0.5) / count
            y = -d / 2 + inset * 0.42
            zz = z + rise * 0.42
            mb.push(wall(0.0, y, zz, 0.0, -1.0))
            hole = arch(0.6, 0.12, 0.72, 1.08, "keel", n=6, cu=cu)
            opening(mb, cu - 0.5, cu + 0.5, 0.0, 1.3, hole, 0.25, "EC_Trim", frame=frame_profile(0.07, 0.05, q))
            mb.pop()
            plan_sweep(mb, rect_plan(cu - 0.5, y, cu + 0.5, y + 1.4), P("EC_Gold").to(0.08, 1.3).up(0.1).brk().to(-0.2, 1.55), zz)
            finial(mb, cu, y + 0.5, zz + 1.5, s=0.2, n=6, gem=q >= 2)
        finial(mb, 0.0, 0.0, z + rise + 0.12, s=0.4, n=8)
    elif kind == "dome":
        r = min(w, d) * 0.36
        plan_sweep(mb, plan, P("EC_Trim").to(0.0, 0.0).to(-0.05, 0.1), z)
        cap(mb, plan, z + 0.1, "EC_DomeTile")
        balustrade(mb, plan, z + 0.1, q, h=0.8, spacing=0.34)
        lathe(mb, P("EC_Trim").to(r + 0.1, 0).to(r + 0.1, 0.5).brk().m("EC_Gold").torus(0.06, 0.16, 4), 32, 0, 0, z + 0.1)
        fn = egg(r, r * 0.62, 0.0, sharp=2.4, belly=0.5)
        zd = z + 0.76
        lathe(mb, P("EC_DomeTile").to(*fn(0.0)).curve(fn, 18 if q >= 2 else 10), 40 if q >= 2 else 20, 0, 0, zd, tile=(32, 0.5))
        ribs(mb, fn, 8, 0, 0, zd, 14 if q >= 2 else 8, 0.08, 0.03)
        finial(mb, 0.0, 0.0, zd + r * 0.6, s=0.45, n=8)
    else:   # stepped gables and a lantern
        plan_sweep(mb, plan, P("EC_DomeTile").to(0.05, 0.0).to(-min(w, d) * 0.3, 1.6).brk(), z)
        lid = min(w, d) * 0.3
        cap(mb, rect_plan(-w / 2 + lid, -d / 2 + lid, w / 2 - lid, d / 2 - lid), z + 1.6, "EC_DomeTile")
        mb.push(wall(0.0, -d / 2, z, 0.0, -1.0))
        below = 0.0
        for i, (half, top) in enumerate(((w * 0.32, 0.8), (w * 0.22, 1.5), (w * 0.12, 2.2))):
            # Each step starts where the last stops: from the same height their fronts lay in one plane and flickered.
            wbox(mb, -half, half, below, top, 0.0, 0.24, "EC_Marble", chamfer=0.05)
            below = top + 0.1
            wbox(mb, -half - 0.05, half + 0.05, top, top + 0.1, 0.0, 0.3, "EC_Trim", chamfer=0.02)
        gem(mb, 0.0, 1.45, 0.26, 0.5, w0=0.24, proud=0.1, rim=0.05)
        mb.pop()
        finial(mb, 0.0, -d / 2 + 0.12, z + 2.3, s=0.36, n=8)
    # Corner pinnacles, in any style.
    for x, y in ((-w / 2, -d / 2), (w / 2, -d / 2)):
        lathe(mb, P("EC_Trim").to(0.2, 0).to(0.2, 0.5).brk().ovolo(0.06, 0.08, 3).to(0.0, 0.62), 8, x, y, z)
        finial(mb, x, y, z + 0.58, s=0.26, n=6, gem=q >= 2)


def house(name, w, d, h, floors, style=0, door=True, q=2):
    """A house of the city: a heavier ground floor, upper floors of tall windows, a cornice, a roof of green scale tiles."""
    mb = MB(name)
    s = STYLES[style % len(STYLES)]
    plan = rect_plan(-w / 2, -d / 2, w / 2, d / 2)
    body = h * (0.7 if s["roof"] != "dome" else 0.74)
    ground = min(3.6, body / max(1, floors) + 0.5)
    upper = (body - ground) / max(1, floors - 1) if floors > 1 else 0.0
    bays = max(1, round(w / 2.7))
    b = w / bays
    # The base, the string courses.
    plan_sweep(mb, plan, P("EC_Trim").to(0.18, 0.0).up(0.42).brk().ogee(-0.18, 0.2, 3).to(0.0, 0.64))
    v = 0.0
    # The street's front, then the other three sides, simpler: the back and sides are only seen across the gaps.
    mb.push(wall(0.0, -d / 2, 0.0, 0.0, -1.0))
    mid = bays // 2
    for i in range(bays):
        u0 = -w / 2 + b * i
        if door and i == mid:
            door_bay(mb, u0, u0 + b, ground, q, width=min(1.8, b * 0.68), top=min(3.1, ground - 0.3))
        else:
            facade_bay(mb, u0, u0 + b, 0.0, ground, s["window"], q, wall_mat="EC_Marble", width_share=0.5, top_share=0.86, lights=2, sill_share=0.22, depth=0.34)
    for f in range(1, floors):
        v0 = ground + upper * (f - 1)
        for i in range(bays):
            u0 = -w / 2 + b * i
            facade_bay(mb, u0, u0 + b, v0, v0 + upper, s["upper"], q, wall_mat=s["wall"], width_share=0.46, top_share=0.86, lights=2, sill_share=0.14, depth=0.34)
    for i in range(bays + 1):
        u = -w / 2 + b * i
        pilaster(mb, u, ground if i not in (0, bays) else 0.0, body, 0.3 if i not in (0, bays) else 0.42, 0.12, q)
    # What people have hung on it. Windows are as facade_bay cut them.
    which = style % 3
    for i in range(bays):
        u0 = -w / 2 + b * i
        cu = u0 + b / 2
        if not (door and i == mid):
            ww = b * 0.5
            sill0 = ground * 0.22
            if which == 0:
                awning_over(mb, u0 + 0.12, u0 + b - 0.12, ground - 0.26, 1.05, 0.62, q)
            elif which == 1 and q >= 1:
                window_box(mb, cu, ww, sill0, q)
        for f in range(1, floors):
            v0 = ground + upper * (f - 1)
            sill = v0 + upper * 0.14
            ww = b * 0.46
            if (i + f + which) % 2 == 0:
                balconette(mb, cu, ww, sill, q)
            elif q >= 1:
                window_box(mb, cu, ww, sill, q)
    if q >= 1:
        for i in range(1, bays):
            if (i + which) % 2 == 1:
                wall_lantern(mb, -w / 2 + b * i, ground - 0.5, q)
    if which == 2 and floors >= 2:
        for u in (-w / 2, w / 2):
            banner(mb, u, body - 1.0, min(3.4, body - ground + 0.6), q)
    mb.pop()
    for a, c, e, nx, ny in ((w / 2, -w / 2, d / 2, 0.0, 1.0), (-d / 2, d / 2, -w / 2, -1.0, 0.0), (d / 2, -d / 2, w / 2, 1.0, 0.0)):
        length = abs(c - a)
        side_bays = max(1, round(length / 3.2))
        sb = length / side_bays
        mb.push(wall((a + c) / 2 if ny != 0 else e, e if ny != 0 else (a + c) / 2, 0.0, nx, ny))
        for f in range(floors):
            v0 = 0.0 if f == 0 else ground + upper * (f - 1)
            v1 = ground if f == 0 else v0 + upper
            for i in range(side_bays):
                u0 = -length / 2 + sb * i
                facade_bay(mb, u0, u0 + sb, v0, v1, s["upper"], min(q, 1), wall_mat="EC_Marble", width_share=0.42, top_share=0.84, lights=1, sill_share=0.18, depth=0.26, gem_top=False)
        mb.pop()
    # String courses, the cornice.
    for f in range(floors):
        v1 = ground + upper * f
        if f < floors - 1:
            plan_sweep(mb, plan, P("EC_Trim").to(0.0, -0.12).up(0.06, 0.1).brk().up(0.12).brk().m("EC_Gold").up(0.04).brk().m("EC_Trim").up(0.06, -0.05).to(0.0, 0.16), v1)
    if q >= 1:
        mb.push(wall(0.0, -d / 2, body - 0.42, 0.0, -1.0))
        frieze(mb, -w / 2, w / 2, 0.0, 0.34, q)
        mb.pop()
    plan_sweep(mb, plan, P("EC_Trim").to(0.0, -0.05).cornice(0.42, 0.62), body)
    z = body + 0.57
    if s["roof"] == "stepped":
        cap(mb, rect_plan(-w / 2 - 0.42, -d / 2 - 0.42, w / 2 + 0.42, d / 2 + 0.42), z, "EC_Trim")
    roof(mb, w, d, z, s["roof"], q)
    return mb


# ---------------------------------------------------------------- Shops (ART-158 and ART-205's designs, Book XI's goods)

def candy_jar(mb, x, y, z, s, q):
    """A glass-green jar with a gold lid and a heap of sweets."""
    lathe(mb, P("EC_Jade").to(0.24 * s, 0).ovolo(0.06 * s, 0.1 * s, 3).up(0.34 * s).brk().ovolo(-0.12 * s, 0.08 * s, 3).to(0.1 * s, 0.56 * s), 12 if q >= 2 else 8, x, y, z)
    lathe(mb, P("EC_Gold").to(0.17 * s, 0.56 * s).up(0.04 * s).brk().to(0.03 * s, 0.68 * s).torus(0.04 * s, 0.08 * s, 3).to(0.0, 0.76 * s), 12 if q >= 2 else 6, x, y, z)


def candy_ball(mb, x, y, z, r, q, mat="EC_Emerald"):
    n = 8 if q >= 2 else 5
    fn = lambda t: (r * sin(t * pi), z + r - r * cos(t * pi))
    p = P(mat).to(0.0, z)
    p.curve(fn, 5)
    lathe(mb, p, n, x, y, 0.0)


def hat(mb, x, y, z, s, q, mat="EC_Jade"):
    """A pointed green hat on a little stand."""
    lathe(mb, P("EC_Gold").to(0.07 * s, 0).to(0.02 * s, 0.26 * s).to(0.0, 0.26 * s), 8, x, y, z)
    z2 = z + 0.24 * s
    p = P(mat).to(0.3 * s, 0).up(0.03 * s).brk().to(0.15 * s, 0.05 * s).brk().m("EC_Gold").up(0.05 * s).brk().m(mat).to(0.03 * s, 0.42 * s).to(0.0, 0.45 * s)
    lathe(mb, p, 14 if q >= 2 else 8, x, y, z2)


def bolt(mb, x, y, z, s, mat):
    """A bolt of cloth, standing."""
    lathe(mb, P(mat).to(0.09 * s, 0).to(0.09 * s, 0.62 * s).to(0.0, 0.62 * s), 10, x, y, z)


def awning(mb, u0, u1, z_top, depth, drop, q, stripes=8):
    """A striped canvas over the door, scalloped along its edge. In wall space, hanging from z_top."""
    w = (u1 - u0) / stripes
    for i in range(stripes):
        a, b = u0 + w * i, u0 + w * (i + 1)
        mat = "EC_Trim" if i % 2 == 0 else "EC_Jade"
        mb.face([mb.v(a, z_top - drop, depth), mb.v(b, z_top - drop, depth), mb.v(b, z_top, 0.05), mb.v(a, z_top, 0.05)], mat, smooth=False)
        # The scallop under the edge.
        pts = [(a + (b - a) * t / 6, z_top - drop - 0.14 * sin(t / 6 * pi)) for t in range(7)]
        mb.face([mb.v(p[0], p[1], depth) for p in reversed(pts[::-1])] , mat) if False else None
        rows = [mb.v(p[0], p[1], depth) for p in pts]
        tops = [mb.v(p[0], z_top - drop, depth) for p in pts]
        for k in range(6):
            mb.face([rows[k], rows[k + 1], tops[k + 1], tops[k]], mat)


def shop(name, kind, w=6.0, d=5.0, h=6.0, q=2):
    """A little shop: a door under an awning on one side, a great bowed window of goods on the other, a hanging sign, a crest."""
    mb = MB(name)
    plan = rect_plan(-w / 2, -d / 2, w / 2, d / 2)
    body = 5.0
    door_w = w * 0.3
    pier = 0.5
    x_door0, x_door1 = -w / 2 + pier, -w / 2 + pier + door_w + 0.24
    x_win0, x_win1 = x_door1 + 0.3, w / 2 - pier
    plan_sweep(mb, plan, P("EC_Trim").to(0.14, 0.0).up(0.32).brk().ogee(-0.14, 0.14, 3).to(0.0, 0.5))
    mb.push(wall(0.0, -d / 2, 0.0, 0.0, -1.0))
    # The piers, each with a tall panel and a gem.
    for a, b in ((-w / 2, x_door0), (x_door1, x_win0), (x_win1, w / 2)):
        wbox(mb, a, b, 0.0, body, 0.0, 0.1, "EC_Marble", chamfer=0.03)
        c = (a + b) / 2
        hw = (b - a) * 0.3
        if q >= 1 and b - a > 0.4:
            gem(mb, c, 2.2, hw * 0.9, 0.38, w0=0.1, proud=0.08, rim=0.03)
    door_bay(mb, x_door0, x_door1, 3.9, q, width=door_w, top=3.0)
    awning(mb, x_door0 - 0.08, x_door1 + 0.08, 3.55, 1.25, 0.72, q)
    # The window's opening, floor to lintel: a stall board, a recess, gold glazing bars, goods on shelves behind.
    stall = 0.72
    win_top = 3.45
    between(mb, x_win0, x_win1, [(x_win0, 0.0), (x_win1, 0.0)], [(x_win0, stall), (x_win1, stall)], "EC_Marble")
    wbox(mb, x_win0 + 0.12, x_win1 - 0.12, 0.14, stall - 0.12, 0.0, 0.04, "EC_Jade", chamfer=0.02)
    wbox(mb, x_win0 - 0.02, x_win1 + 0.02, stall - 0.03, stall + 0.05, 0.0, 0.22, "EC_Trim", chamfer=0.03)
    between(mb, x_win0, x_win1, [(x_win0, win_top), (x_win1, win_top)], [(x_win0, 3.9), (x_win1, 3.9)], "EC_Marble")
    wbox(mb, x_win0 + 0.004, x_win1 - 0.004, win_top - 0.04, win_top + 0.02, 0.003, 0.16, "EC_Gold")
    # The recess: back, sides, floor, ceiling.
    rec = 1.5
    mb.push(move(0.0, 0.0, -rec))
    between(mb, x_win0, x_win1, [(x_win0, stall), (x_win1, stall)], [(x_win0, win_top), (x_win1, win_top)], "EC_Deep")
    mb.pop()
    # Floor and ceiling and sides of the recess.
    mb.face([mb.v(x_win0, stall, 0.0), mb.v(x_win0, stall, -rec), mb.v(x_win1, stall, -rec), mb.v(x_win1, stall, 0.0)], "EC_Trim")
    mb.face([mb.v(x_win0, win_top, -rec), mb.v(x_win0, win_top, 0.0), mb.v(x_win1, win_top, 0.0), mb.v(x_win1, win_top, -rec)], "EC_Deep")
    mb.face([mb.v(x_win0, stall, 0.0), mb.v(x_win0, win_top, 0.0), mb.v(x_win0, win_top, -rec), mb.v(x_win0, stall, -rec)], "EC_Deep")
    mb.face([mb.v(x_win1, stall, -rec), mb.v(x_win1, win_top, -rec), mb.v(x_win1, win_top, 0.0), mb.v(x_win1, stall, 0.0)], "EC_Deep")
    # A shelf at the back, a shelf in the middle.
    width = x_win1 - x_win0
    for shelf_v, w_at in ((stall + 1.0, -rec + 0.42), (stall + 1.75, -rec + 0.3)):
        wbox(mb, x_win0 + 0.05, x_win1 - 0.05, shelf_v - 0.04, shelf_v, -rec, w_at + 0.3, "EC_Gold", chamfer=0.01)
    # Bars: the frame's glazing in gold, a stained band across the top.
    for i in range(1, 3):
        u = x_win0 + width * i / 3
        wbox(mb, u - 0.03, u + 0.03, stall, win_top, -0.06, 0.03, "EC_Gold")
    head = win_top - 0.72
    wbox(mb, x_win0 + 0.004, x_win1 - 0.004, head - 0.03, head + 0.03, -0.06, 0.03, "EC_Gold")
    mb.face([mb.v(x_win0, head, -0.05), mb.v(x_win1, head, -0.05), mb.v(x_win1, win_top, -0.05), mb.v(x_win0, win_top, -0.05)], "EC_Glass")
    for i in range(3):
        c = x_win0 + width * (i + 0.5) / 3
        hole = arch(width / 3 * 0.72, head + 0.03, head + 0.3, head + 0.64, "keel", n=6, cu=c)
        sweep(mb, hole[1:], [(-0.02, -0.05), (-0.02, 0.0), (0.02, 0.0), (0.02, -0.05)], "EC_Gold", closed=False, smooth=False)
    mb.pop()
    # The goods, in world space under the same front: a row per shelf, one on the stall board.
    front_y = -d / 2

    def on_shelf(u, v, w_):
        return (u, front_y - w_, v)   # wall space to world for a south front

    rows = [(stall + 0.0, -0.45, 4), (stall + 1.0, -1.05, 5), (stall + 1.75, -1.2, 5)]
    for v, w_, count in rows:
        for i in range(count):
            u = x_win0 + 0.3 + (width - 0.6) * i / max(count - 1, 1)
            x, y, z = on_shelf(u, v, w_)
            if kind == "sweets":
                if i % 2 == 0:
                    candy_jar(mb, x, y, z, 0.68 if v > stall else 0.9, q)
                    if q >= 1:
                        for k in range(5):
                            a = k * 1.256
                            candy_ball(mb, x + 0.09 * cos(a), y + 0.09 * sin(a), z + 0.04, 0.055, q)
                else:
                    candy_ball(mb, x, y, z + 0.05, 0.11, q, "EC_Jade")
                    if q >= 2:
                        for k in range(6):
                            a = k * 1.05
                            candy_ball(mb, x + 0.13 * cos(a), y + 0.13 * sin(a), z, 0.06, q, "EC_Emerald" if k % 2 else "EC_Trim")
            else:
                if i % 2 == 0:
                    hat(mb, x, y, z, 0.78 if v > stall else 1.0, q)
                else:
                    bolt(mb, x, y, z, 0.8, "EC_Jade" if i % 4 == 1 else "EC_Marble")
                    bolt(mb, x + 0.2, y + 0.03, z, 0.68, "EC_Trim")
    # The upper part: three small round lights and a frieze; side walls.
    mb.push(wall(0.0, -d / 2, 0.0, 0.0, -1.0))
    for i in range(3):
        u0 = -w / 2 + w * i / 3
        facade_bay(mb, u0, u0 + w / 3, 3.9, body, "round", q, wall_mat="EC_Marble", width_share=0.36, top_share=0.82, lights=1, sill_share=0.2, depth=0.2, gem_top=False)
    mb.pop()
    for a, c, e, nx, ny in ((w / 2, -w / 2, d / 2, 0.0, 1.0), (-d / 2, d / 2, -w / 2, -1.0, 0.0), (d / 2, -d / 2, w / 2, 1.0, 0.0)):
        length = abs(c - a)
        mb.push(wall((a + c) / 2 if ny != 0 else e, e if ny != 0 else (a + c) / 2, 0.0, nx, ny))
        wbox(mb, -length / 2, length / 2, 0.0, body, -0.05, 0.0, "EC_Marble")
        mb.pop()
    plan_sweep(mb, plan, P("EC_Trim").to(0.0, -0.05).cornice(0.32, 0.5), body)
    cap(mb, rect_plan(-w / 2 - 0.32, -d / 2 - 0.32, w / 2 + 0.32, d / 2 + 0.32), body + 0.45, "EC_Trim")
    z = body + 0.45
    balustrade(mb, plan, z, q, h=0.6, spacing=0.3)
    # The crest over the door: a stepped pediment, one big emerald.
    mb.push(wall(0.0, -d / 2, z, 0.0, -1.0))
    for half, top in ((w * 0.36, 0.42), (w * 0.24, 0.84), (w * 0.1, 1.24)):
        wbox(mb, -half, half, 0.0, top, 0.0, 0.22, "EC_Marble", chamfer=0.04)
        wbox(mb, -half - 0.03, half + 0.03, top, top + 0.08, 0.0, 0.28, "EC_Trim", chamfer=0.02)
    gem(mb, 0.0, 0.78, 0.34, 0.66, w0=0.22, proud=0.14, rim=0.06)
    mb.pop()
    for x in (-w / 2, w / 2):
        lathe(mb, P("EC_Trim").to(0.18, 0).up(0.42).brk().to(0.0, 0.54), 8, x, -d / 2, z)
        finial(mb, x, -d / 2, z + 0.5, s=0.28, n=6, gem=q >= 2)
    # The hanging sign: an iron arm, a round emerald plaque.
    mb.push(wall(-w / 2 + 0.2, -d / 2, 3.95, 0.0, -1.0))
    wbox(mb, -0.02, 0.02, -0.02, 0.02, 0.0, 1.05, "EC_Gold")
    pts = spiral(0.0, -0.04, 0.02, 0.2, -0.3, 0.9, 9)
    mb.pop()
    plaque_y = -d / 2 - 0.75
    px, pz = -w / 2 + 0.2, 3.4
    lathe(mb, P("EC_Gold").to(0.015, 0.0).to(0.015, 0.14), 5, px, plaque_y, pz + 0.4)
    # The plaque: a disc on its side.
    from ec_kit import turn
    mb.push(lambda x_, y_, z_: (px + x_, plaque_y + z_ * 0.04 - 0.02, pz + y_))
    disc = [(0.34 * cos(tau * i / 20), 0.34 * sin(tau * i / 20)) for i in range(20)]
    mb.face([mb.v(p[0], p[1], 0.0) for p in disc], "EC_Emerald")
    sweep(mb, disc, [(0.0, -0.3), (0.0, 0.4), (0.05, 0.4), (0.05, -0.3)], "EC_Gold", smooth=False)
    if kind == "sweets":
        lathe(mb, P("EC_Trim").to(0.0, 0.3).to(0.04, 0.3).to(0.0, 0.3), 3, 0, 0, 0) if False else None
    mb.pop()
    return mb
