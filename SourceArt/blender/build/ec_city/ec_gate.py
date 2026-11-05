"""The city gate, modelled (ART-151), in place of the Tripo one and the patches its door cut needed. Same opening, hinges and leaf thickness, so the
director's swing and the gate room behind it don't change. Kit x, y = Unity x, z: south (-y) is the road.

Frame: two pillars of green marble, a band of gems over the arch, the great gem, low wings. Behind it a screen up to a crown over the wall's top, a cousin
of the palace's great arch, with a rose of leaded glass, and a turret each side at the wall's end, which is where the wall stops."""
from math import pi, tau, sin, cos
from ec_kit import MB, wall, move, wbox, arch, arch_top, between, sweep, gem, ribbon, spiral, frieze, finial, lathe, P, plan_sweep, rect_plan, cap, ccw
from ec_palace import turret, _graft
from ec_props import _tube

HALF, SPRING, TOP = 2.15, 5.4, 7.5     # the opening
BACK, LEAF = 0.99, 0.5                 # the frame's back; a leaf's thickness: closed it stands against the back
FRONT = 1.05                           # the pillars' front face, in wall space (w = -y)
BAND = 0.75                            # the arch band's face
NOTCH = 6.5                            # the wall stops here
WALL_TOP, WALL_THICK = 8.15, 2.1
CROWN = 14.0
PILLAR = (2.62, 3.86)
BELL_AT = (4.56, -0.75, 4.62)          # the bracket's end, where the bell swings from


def _outline(extra=0.0):
    return arch(2 * (HALF + extra), 0.0, SPRING, TOP + extra, "round", n=14)


def _tunnel(mb, near, far, w0, w1, mat):
    """Faces looking into an opening, from one outline at w0 back to another of the same length at w1. The floor edge is left open."""
    a = [mb.v(p[0], p[1], w0) for p in near]
    b = [mb.v(p[0], p[1], w1) for p in far]
    for i in range(1, len(near)):
        j = (i + 1) % len(near)
        mb.face([a[i], a[j], b[j], b[i]], mat)


def _annulus(mb, outer, inner, w, mat):
    """A flat face between two outlines of the same length, both counter-clockwise. The floor edge is left open."""
    for i in range(1, len(outer)):
        j = (i + 1) % len(outer)
        mb.face([mb.v(*inner[i], w), mb.v(*outer[i], w), mb.v(*outer[j], w), mb.v(*inner[j], w)], mat)


def _rect(u0, v0, u1, v1, n=4):
    """A rectangle's outline, counter-clockwise, with points along its sides so a swept line keeps its corners."""
    return [(u0 + (u1 - u0) * i / n, v0) for i in range(n)] + [(u1, v0 + (v1 - v0) * i / n) for i in range(n)] + [(u1 - (u1 - u0) * i / n, v1) for i in range(n)] + [(u0, v1 - (v1 - v0) * i / n) for i in range(n)]


GOLD_LINE = [(-0.035, 0.0), (-0.02, 0.05), (0.02, 0.05), (0.035, 0.0)]


def _gold_rect(mb, u0, v0, u1, v1, w, line=GOLD_LINE):
    sweep(mb, _rect(u0, v0, u1, v1), [(o, w + d) for o, d in line], "EC_Gold", smooth=False)


def _pillar(mb, x0, x1, y0, y1, side, q):
    """One pillar up from the ground, in the order of ART-151: a heavy base, a panel with a gem, a long slot with a gem at its head, a square gem, a stepped cap,
    a crystal. x0 < x1 in the kit's x."""
    prof = (P("EC_Verde").to(0.13, 0.0).to(0.13, 0.7).brk().ovolo(-0.13, 0.15, 3).to(0.0, 2.62).brk()
            .m("EC_Gold").to(0.03, 2.62).to(0.03, 2.67).brk().m("EC_Verde").ogee(0.09, 0.1, 4).up(0.1).brk().to(-0.05, 2.87).brk().to(-0.05, 5.98).brk()
            .to(0.03, 5.98).ogee(0.08, 0.1, 4).up(0.1).brk().to(0.0, 6.18).brk().to(0.0, 7.56).brk()
            .m("EC_Gold").to(0.03, 7.56).to(0.03, 7.61).brk().m("EC_Verde").ogee(0.12, 0.14, 4).up(0.1).brk().to(0.06, 7.85).brk().to(0.06, 8.0).brk().to(-0.1, 8.1))
    plan_sweep(mb, rect_plan(x0, y0, x1, y1), prof, 0.0)
    cap(mb, rect_plan(x0 + 0.1, y0 + 0.1, x1 - 0.1, y1 - 0.1), 8.1, "EC_Verde")
    cx = (x0 + x1) / 2
    finial(mb, cx, (y0 + y1) / 2 - 0.45, 8.1, s=0.44, n=10)
    mb.push(wall(0.0, y0, 0.0, 0.0, -1.0))
    cu = cx
    pw = (x1 - x0) / 2
    # The lower panel.
    _gold_rect(mb, cu - pw + 0.1, 1.05, cu + pw - 0.1, 2.46, 0.0)
    gem(mb, cu, 1.75, 0.32, 0.52, proud=0.17, rim=0.05)
    # The long slot, sunk a little: a gem at its head, a line under it.
    sw = 0.26
    wbox(mb, cu - sw, cu + sw, 3.1, 5.78, 0.05, 0.075, "EC_Deep")
    sweep(mb, _rect(cu - sw, 3.1, cu + sw, 5.78), [(-0.03, 0.075), (-0.02, 0.11), (0.02, 0.11), (0.03, 0.05)], "EC_Gold", smooth=False)
    gem(mb, cu, 5.12, 0.2, 0.42, w0=0.075, proud=0.13, rim=0.035)
    if q >= 1:
        gem(mb, cu, 3.5, 0.07, 0.15, w0=0.075, proud=0.05, rim=0.015)
        ribbon(mb, [(cu, 3.72 + 1.0 * i / 4) for i in range(5)], 0.045, 0.03, w0=0.075)
    # The square gem.
    _gold_rect(mb, cu - 0.38, 6.45, cu + 0.38, 7.32, 0.0)
    gem(mb, cu, 6.885, 0.3, 0.34, proud=0.16, rim=0.045)
    mb.pop()
    # Its side towards the road's eye: a panel on the outer face. The inner one looks at the arch's band.
    outer = x1 if side > 0 else x0
    mb.push(wall(outer, (y0 + y1) / 2, 0.0, float(side), 0.0))
    hw = (y1 - y0) / 2 - 0.3
    _gold_rect(mb, -hw, 3.1, hw, 5.78, 0.05 - 0.05)
    gem(mb, 0.0, 4.44, 0.2, 0.62, proud=0.12, rim=0.04)
    _gold_rect(mb, -hw, 6.45, hw, 7.32, 0.0)
    gem(mb, 0.0, 6.885, 0.24, 0.3, proud=0.12, rim=0.04)
    mb.pop()


def _bracket(mb, q):
    """The arm the bell hangs from, out of the east pillar's outer face: a flat bar, a scroll under it."""
    x, y, z = BELL_AT
    x0 = PILLAR[1]
    mb.push(wall(0.0, y - 0.03, 0.0, 0.0, -1.0))
    wbox(mb, x0 - 0.02, x + 0.04, z - 0.03, z + 0.03, 0.0, 0.06, "EC_Gold", chamfer=0.012)
    ribbon(mb, [(x0 + (x - x0 - 0.12) * t, z - 0.04 - 0.34 * (1 - t) ** 1.6) for t in [i / 8 for i in range(9)]], 0.05, 0.05, w0=0.005, taper=False)
    mb.pop()


def gate_frame(name, q=2):
    mb = MB(name)
    mb.push(wall(0.0, 0.0, 0.0, 0.0, -1.0))
    # Into the opening: from the band's inner edge, in two steps, to the leaves' plane; then behind them, a hair wider, to the frame's back.
    r3 = arch(6.0, 0.0, 5.6, 8.85, "round", n=14)
    r2 = arch(5.0, 0.0, 5.6, 8.05, "round", n=14)
    r1 = arch(4.62, 0.0, 5.45, 7.72, "round", n=14)
    r0 = _outline()
    r_back = _outline(0.03)
    _annulus(mb, r3, r2, BAND, "EC_Verde")
    _tunnel(mb, r2, r1, BAND, 0.12, "EC_Verde")
    _annulus(mb, r1, r0, 0.12, "EC_Verde")
    _tunnel(mb, r0, r0, 0.12, -BACK + LEAF - 0.01, "EC_Verde")
    _tunnel(mb, r_back, r_back, -BACK + LEAF - 0.01, -BACK - 0.11, "EC_Verde")
    sweep(mb, r1[1:] + [r1[0]], [(-0.03, 0.12), (-0.02, 0.17), (0.02, 0.17), (0.03, 0.12)], "EC_Gold", closed=False, smooth=False)
    sweep(mb, r2[1:] + [r2[0]], [(-0.05, BAND - 0.06), (-0.04, BAND + 0.07), (0.05, BAND + 0.07), (0.07, BAND)], "EC_Gold", closed=False, smooth=False)
    # The outside of the band: a moulded edge, gold inside it, going back to the screen.
    path = r3[2:]
    sweep(mb, path, [(-0.12, BAND), (-0.12, BAND + 0.08), (-0.04, BAND + 0.08), (-0.04, BAND + 0.14), (0.02, BAND + 0.14), (0.02, -BACK)], "EC_Verde", closed=False, smooth=False)
    sweep(mb, path, [(-0.17, BAND), (-0.17, BAND + 0.05), (-0.12, BAND + 0.05), (-0.12, BAND)], "EC_Gold", closed=False, smooth=False)
    # The gems of the band, the great gem at its crown.
    for i in range(1, 12):
        if i == 6:
            continue
        a = pi * i / 12
        gem(mb, 2.75 * cos(a), 5.6 + 2.8 * sin(a), 0.14, 0.17, w0=BAND, proud=0.1, rim=0.03)
    gem(mb, 0.0, 8.52, 0.47, 1.14, w0=BAND + 0.1, proud=0.3, rim=0.1)
    # The screen behind it all: wall to the crown, the door's hole through it, faced with the palace's language above the wall's top.
    crown = arch(2 * NOTCH, 0.0, WALL_TOP, CROWN, "keel", n=18)
    top = arch_top(crown)
    bottom = arch_top(r_back, floor=0.0, x0=-NOTCH, x1=NOTCH)
    mb.pop()
    for ny, y_plane in ((-1.0, BACK), (1.0, BACK + 0.11)):
        mb.push(wall(0.0, y_plane, 0.0, 0.0, ny))
        between(mb, -NOTCH, NOTCH, bottom, top, "EC_Jade")
        edge = list(top)
        sweep(mb, edge, [(-0.42, 0.0), (-0.42, 0.26), (-0.08, 0.32), (0.0, 0.42), (0.14, 0.42), (0.16, 0.0)], "EC_Trim", closed=False, smooth=False)
        sweep(mb, edge, [(-0.52, 0.0), (-0.52, 0.18), (-0.42, 0.18), (-0.42, 0.0)], "EC_Gold", closed=False, smooth=False)
        # A rose of leaded glass under the crown, the first bright thing on the way in.
        cv, rr = 11.55, 1.42
        rim = [(rr * cos(pi * 2 * i / 28), cv + rr * sin(pi * 2 * i / 28)) for i in range(28)]
        tile = 5.0
        mb.face([mb.v(p[0], p[1], 0.02) for p in rim], "EC_Mosaic", uv=[(p[0] / tile + 0.5, p[1] / tile) for p in rim])
        sweep(mb, rim, [(0.0, 0.02), (-0.02, 0.1), (0.08, 0.22), (0.18, 0.22), (0.26, 0.0)], "EC_Trim", smooth=True)
        sweep(mb, rim, [(0.26, 0.0), (0.27, 0.06), (0.32, 0.06), (0.33, 0.0)], "EC_Gold", smooth=False)
        for i in range(8):
            a = pi * 2 * i / 8 + pi / 8
            sweep(mb, [(0.3 * cos(a), cv + 0.3 * sin(a)), (0.85 * cos(a), cv + 0.85 * sin(a)), ((rr - 0.02) * cos(a), cv + (rr - 0.02) * sin(a))],
                  [(-0.022, 0.02), (-0.014, 0.075), (0.014, 0.075), (0.022, 0.02)], "EC_Gold", closed=False, smooth=False)
        gem(mb, 0.0, cv, 0.26, 0.3, w0=0.02, proud=0.16, rim=0.05)
        # Gold whips from the shoulders, gems at their tips, as on the palace.
        if q >= 1:
            for side in (-1, 1):
                pts = []
                for i in range(15):
                    t = i / 14
                    pts.append((side * (5.7 - 3.1 * t ** 1.25 + 0.2 * sin(t * pi * 2.4)), 8.6 + 3.2 * t ** 0.85))
                pts += spiral(pts[-1][0] + side * 0.2, pts[-1][1], 0.2, 0.04, pi if side > 0 else 0.0, -side * 1.3, 8)[1:]
                ribbon(mb, pts, 0.14, 0.05)
                if q >= 2:
                    for t0, length, lean in ((0.22, 1.05, 0.7), (0.5, 0.85, 0.65)):
                        base = pts[int(14 * t0)]
                        leaf = [(base[0] + side * length * lean * sin(s_ * pi / 2), base[1] + length * s_) for s_ in [j / 6 for j in range(7)]]
                        ribbon(mb, leaf, 0.09, 0.04)
                        gem(mb, leaf[-1][0], leaf[-1][1] + 0.1, 0.06, 0.1, proud=0.05, rim=0.015)
        mb.pop()
    # The wall's band and cornice carried across the screen's sides, level with the wall's.
    mb.push(wall(0.0, BACK, 0.0, 0.0, -1.0))
    for s_ in (-1, 1):
        a, b = sorted((s_ * (PILLAR[1] + 0.2), s_ * (NOTCH - 0.01)))
        frieze(mb, a, b, 5.62, 6.12, q)
        wbox(mb, a, b, 2.9, 3.05, 0.0, 0.1, "EC_Trim", chamfer=0.03)
        wbox(mb, a, b, 7.05, 7.3, 0.0, 0.22, "EC_Trim", chamfer=0.05)
        wbox(mb, a, b, 7.3, 7.36, 0.0, 0.26, "EC_Gold", chamfer=0.02)
    mb.pop()
    # Pillars, wings, piers.
    for side in (-1, 1):
        x0, x1 = sorted((side * PILLAR[0], side * PILLAR[1]))
        _pillar(mb, x0, x1, -FRONT, BACK - 0.22, side, q)
        # Wing: front at y = -0.4.
        u0, u1 = PILLAR[1] + 0.05, 5.32
        mb.push(wall(0.0, -0.4, 0.0, 0.0, -1.0))
        top_ = [(u0 + (u1 - u0) * i / 12, 2.78 - 0.5 * sin(i / 12 * pi / 2) ** 0.8) for i in range(13)]
        rising = top_ if side > 0 else [(-u, v) for u, v in reversed(top_)]
        lo, hi = rising[0][0], rising[-1][0]
        between(mb, lo, hi, [(lo, 0.0), (hi, 0.0)], rising, "EC_Verde")
        # A polygon goes right to left along its top: offsets are then up.
        along = list(reversed(rising))
        sweep(mb, along, [(-0.1, 0.0), (-0.1, 0.07), (-0.03, 0.07), (-0.03, 0.12), (0.05, 0.12), (0.05, -1.4)], "EC_Verde", closed=False, smooth=False)
        sweep(mb, along, [(-0.14, 0.0), (-0.14, 0.05), (-0.1, 0.05), (-0.1, 0.0)], "EC_Gold", closed=False, smooth=False)
        cw = side * (u0 + u1) / 2
        # Under the curve: a base course, and a panel drawn along the curve's shape.
        wbox(mb, min(side * u0, side * u1), max(side * u0, side * u1), 0.0, 0.34, 0.0, 0.1, "EC_Verde", chamfer=0.03)
        if q >= 1:
            low = [(side * (u0 + (u1 - u0) * i / 8), 0.6) for i in range(9)]
            high = [(side * (u0 + (u1 - u0) * i / 8) , 2.78 - 0.5 * sin(i / 8 * pi / 2) ** 0.8 - 0.4) for i in range(9)]
            loop = ccw(low + list(reversed(high)))
            shrink = [(cw + (p[0] - cw) * 0.86, p[1]) for p in loop]
            sweep(mb, shrink, GOLD_LINE, "EC_Gold", smooth=False)
        gem(mb, cw, 1.42, 0.17, 0.3, proud=0.1, rim=0.04)
        mb.pop()
        # The little pier at the wing's end.
        px0, px1 = sorted((side * 5.32, side * 6.12))
        prof = (P("EC_Verde").to(0.08, 0.0).to(0.08, 0.32).brk().ovolo(-0.08, 0.08, 3).to(0.0, 2.2).brk().m("EC_Gold").to(0.025, 2.2).to(0.025, 2.24).brk()
                .m("EC_Verde").ogee(0.07, 0.1, 3).up(0.08).brk().to(-0.06, 2.42))
        plan_sweep(mb, rect_plan(px0, -0.55, px1, 0.55), prof, 0.0)
        cap(mb, rect_plan(px0 + 0.06, -0.49, px1 - 0.06, 0.49), 2.42, "EC_Verde")
        finial(mb, (px0 + px1) / 2, 0.0, 2.42, s=0.24, n=8)
        mb.push(wall(0.0, -0.55, 0.0, 0.0, -1.0))
        cu = (px0 + px1) / 2
        _gold_rect(mb, cu - 0.26, 0.55, cu + 0.26, 2.0, 0.0)
        gem(mb, cu, 1.56, 0.16, 0.26, proud=0.09, rim=0.03)
        wbox(mb, cu - 0.05, cu + 0.05, 0.72, 1.18, 0.0, 0.03, "EC_Gold")
        mb.pop()
        # The wall's end, closed, in the wall's pale stone; a gold band level with the band on the wall.
        mb.push(wall(side * NOTCH, 0.0, 0.0, -float(side), 0.0))
        wbox(mb, -WALL_THICK - 0.02, WALL_THICK + 0.02, 0.0, WALL_TOP, 0.0, 0.03, "EC_Ivory")
        wbox(mb, -WALL_THICK - 0.02, WALL_THICK + 0.02, 5.8, 5.88, 0.03, 0.07, "EC_Gold", chamfer=0.015)
        mb.pop()
        # Behind the screen, between it and the wall's inner face.
        fx0, fx1 = sorted((side * 3.6, side * NOTCH))
        plan_sweep(mb, rect_plan(fx0, BACK + 0.11, fx1, WALL_THICK), P("EC_Marble").to(0.0, 0.0).to(0.0, 7.0).brk().m("EC_Trim").to(0.06, 7.0).to(0.06, 7.2).brk().to(0.0, 7.25).to(0.0, WALL_TOP), 0.0)
        cap(mb, rect_plan(fx0, BACK + 0.11, fx1, WALL_THICK), WALL_TOP, "EC_Trim")
        # A turret at the wall's end, half in it: the gate is where the wall stops, and from the road it should say so.
        _graft(mb, turret("gateTower", 2.2, 15.0, q, tiers=1), side * 8.6, -WALL_THICK, 0.0)
    finial(mb, 0.0, BACK - 0.3, CROWN - 0.1, s=0.82, n=12)
    _bracket(mb, q)
    return mb


def gate_leaf(name, side, q=2):
    """One leaf (ART-151): green marble, a double gold line inside the edge, a pointed panel, hinge straps, half of a great gem on the meeting edge, a pull at hand
    height on the stile. Origin on the hinge at the leaf's front; closed it runs along +y by its thickness; side +1 hangs on the east jamb, reaching west."""
    mb = MB(name)
    half = HALF
    outline = _outline()
    top_edge = arch_top(outline)
    thick = LEAF
    mb.push(move(-side * half, thick / 2))
    gold_line = GOLD_LINE
    for ny in (-1.0, 1.0):
        sign = 1.0 if ny < 0 else -1.0
        mb.push(wall(0.0, ny * thick / 2, 0.0, 0.0, ny))
        s = side * sign        # which way the leaf runs from its meeting edge (u = 0) to its hinge, on this face
        lo, hi = sorted((0.0, s * half))
        line = sorted(((p[0] * sign, p[1]) for p in top_edge), key=lambda p: p[0])
        between(mb, lo, hi, [(lo, 0.0), (hi, 0.0)], line, "EC_Verde")

        def half_arch(inset):
            inner = arch(2 * (half - inset), inset, SPRING, TOP - inset, "round", n=14)
            side_pts = [(p[0] * sign, p[1]) for p in inner]
            keep = [p for p in side_pts if p[0] * s > 0.0]
            meet = 0.09 * s
            return ccw([(meet, inset)] + sorted(keep, key=lambda p: (p[1] > SPRING, -abs(p[0]) if p[1] > SPRING else p[1])) + [(meet, TOP - inset)])

        sweep(mb, half_arch(0.12), gold_line, "EC_Gold", smooth=False)
        sweep(mb, half_arch(0.21), gold_line, "EC_Gold", smooth=False)
        # A raised pointed panel, with a gold line round it and a second inside; a low panel under it at her height.
        pw = half - 0.62
        cu = s * (half / 2 + 0.02)
        low0, low1 = 0.5, 2.3
        wbox(mb, cu - pw / 2, cu + pw / 2, low0, low1, 0.0, 0.06, "EC_Verde", chamfer=0.04)
        _gold_rect(mb, cu - pw / 2, low0, cu + pw / 2, low1, 0.0, [(-0.035, 0.0), (-0.025, 0.09), (0.025, 0.09), (0.04, 0.0)])
        _gold_rect(mb, cu - pw / 2 + 0.13, low0 + 0.13, cu + pw / 2 - 0.13, low1 - 0.13, 0.06, [(-0.018, 0.0), (-0.012, 0.03), (0.012, 0.03), (0.018, 0.0)])
        gem(mb, cu, (low0 + low1) / 2, 0.15, 0.3, w0=0.06, proud=0.07, rim=0.025)
        for i in range(4):
            su = cu - pw / 2 + pw * (i + 0.5) / 4
            wbox(mb, su - 0.045, su + 0.045, 2.47, 2.56, 0.0, 0.04, "EC_Gold", chamfer=0.016)
        pointed = arch(pw, 2.74, 4.55, 5.85, "lancet", n=10, cu=cu)
        sweep(mb, pointed, [(-0.035, 0.0), (-0.025, 0.09), (0.025, 0.09), (0.04, 0.0)], "EC_Gold", smooth=False)
        inner = arch(pw - 0.26, 2.87, 4.5, 5.55, "lancet", n=10, cu=cu)
        sweep(mb, inner, [(-0.018, 0.0), (-0.012, 0.03), (0.012, 0.03), (0.018, 0.0)], "EC_Gold", smooth=False)
        gem(mb, cu, 4.75, 0.09, 0.2, proud=0.06, rim=0.02)
        # Gems under the head of the arch.
        for t in (0.2, 0.42, 0.66):
            a = pi / 2 * t
            gem(mb, s * (half - 0.42) * cos(pi / 2 - a * 1.25), SPRING + (TOP - SPRING - 0.4) * sin(pi / 2 - a * 1.25), 0.07, 0.12, proud=0.05, rim=0.018)
        # The great gem, half of it, on the meeting edge.
        rw, rh, gv0 = 0.3, 0.5, 2.52
        a0 = ccw([(0.0, gv0 - rh), (s * rw, gv0), (0.0, gv0 + rh)])
        ring0 = [mb.v(p[0], p[1], 0.05) for p in a0]
        ring1 = [mb.v(p[0] * 0.55, gv0 + (p[1] - gv0) * 0.55, 0.15) for p in a0]
        for i in range(3):
            j = (i + 1) % 3
            mb.face([ring0[i], ring0[j], ring1[j], ring1[i]], "EC_Emerald")
        mb.face(ring1, "EC_Emerald")
        sweep(mb, a0, [(0.0, 0.05), (0.0, 0.09), (0.05, 0.09), (0.07, 0.0)], "EC_Gold", closed=False, smooth=False)
        # Hinge straps, on the road's side only: gold, a pointed end, three pins.
        if ny < 0:
            for v in (1.45, 4.05):
                a, b = sorted((s * (half - 0.25), s * half))
                wbox(mb, a, b, v - 0.16, v + 0.16, 0.0, 0.035, "EC_Gold", chamfer=0.012)
                for dv in (-0.08, 0.08):
                    wbox(mb, s * (half - 0.13) - 0.022, s * (half - 0.13) + 0.022, v + dv - 0.022, v + dv + 0.022, 0.03, 0.055, "EC_Gold")
        # The pull, where a hand can reach it.
        u_pull = s * 0.13
        wbox(mb, u_pull - 0.028, u_pull + 0.028, 0.95, 1.0, 0.0, 0.11, "EC_Gold")
        wbox(mb, u_pull - 0.028, u_pull + 0.028, 1.86, 1.91, 0.0, 0.11, "EC_Gold")
        mb.push(lambda x_, y_, z_: (x_, z_, -y_))
        lathe(mb, P("EC_Gold").to(0.0, 0.8).to(0.036, 0.88).to(0.024, 0.98).to(0.024, 1.2).brk().m("EC_Emerald").to(0.048, 1.28).to(0.048, 1.58).to(0.024, 1.66).brk().m("EC_Gold").to(0.024, 1.88).to(0.036, 1.98).to(0.0, 2.06), 10, u_pull, -0.11, 0.0)
        mb.pop()
        mb.pop()
    # The edges: round the outline and down the meeting edge.
    line = sorted(((p[0], p[1]) for p in top_edge if p[0] * side >= -1e-6), key=lambda p: -p[0] * side)
    pts = [(side * half, 0.0)] + line + [(0.0, 0.0)]
    for a_, b_ in zip(pts, pts[1:]):
        f = [mb.v(a_[0], -thick / 2, a_[1]), mb.v(b_[0], -thick / 2, b_[1]), mb.v(b_[0], thick / 2, b_[1]), mb.v(a_[0], thick / 2, a_[1])]
        mb.face(f if side < 0 else list(reversed(f)), "EC_Verde")
    mb.pop()
    return mb


def gate_bell(name, q=2):
    """The bell, by itself so it can swing: origin at the pivot on the bracket's end. Its rope is gate_rope. Not solid."""
    mb = MB(name)
    # Drawn from the mouth up (from the top down it came out inside out): a dark hollow, the lip, the shoulder, the crown.
    lathe(mb, (P("EC_Deep").to(0.0, -0.44).to(0.25, -0.44).brk().m("EC_Gold").to(0.25, -0.44).to(0.26, -0.49).to(0.27, -0.49).to(0.27, -0.47).to(0.26, -0.46)
               .curve(lambda t: (0.15 + 0.11 * (1.0 - t) ** 2, -0.33 - 0.13 * (1.0 - t)), 5).curve(lambda t: (0.1 + 0.05 * (1.0 - t) ** 2, -0.13 - 0.2 * (1.0 - t)), 5).brk()
               .to(0.055, -0.1).to(0.03, -0.07).to(0.0, -0.05)), 24 if q >= 2 else 8, 0.0, 0.0, 0.0)
    return mb


ROPE_TOP = -0.19        # up inside the bell, from the pivot: pulled down 0.25 m, its top still doesn't show under the lip at -0.49


def gate_rope(name, q=2):
    """The bell's rope by itself, so it can be pulled: a twist of two gold strands down to where she can reach, an emerald at its end. Origin at its top; it goes on the bell's pivot's x and y, ROPE_TOP under it. Not solid."""
    mb = MB(name)
    rope_top, rope_end = 0.0, 1.3 - BELL_AT[2] - ROPE_TOP
    n = 32
    for phase in (0.0, pi):
        lathe_path = [(0.016 * cos(phase + i * 1.15), 0.016 * sin(phase + i * 1.15), rope_top + (rope_end - rope_top) * i / n) for i in range(n + 1)]
        for a, b in zip(lathe_path, lathe_path[1:]):
            r = 0.014
            ring_a = [mb.v(a[0] + r * cos(k * pi / 2), a[1] + r * sin(k * pi / 2), a[2]) for k in range(4)]
            ring_b = [mb.v(b[0] + r * cos(k * pi / 2), b[1] + r * sin(k * pi / 2), b[2]) for k in range(4)]
            for k in range(4):
                k2 = (k + 1) % 4
                mb.face([ring_a[k], ring_b[k], ring_b[k2], ring_a[k2]], "EC_Gold", smooth=True)
    z = rope_end
    lathe(mb, P("EC_Gold").to(0.0, z - 0.03).to(0.05, z - 0.03).to(0.05, z + 0.03).to(0.016, z + 0.05), 8, 0.0, 0.0, 0.0)
    lathe(mb, P("EC_Emerald").to(0.0, z - 0.36).to(0.075, z - 0.14).brk().to(0.05, z - 0.03), 6, 0.0, 0.0, 0.0, flat=True)
    return mb


# ---------------------------------------------------------------- The little room behind the gate (book X; ART-153)

ROOM_HX = 3.0                           # inside, either side of the road
ROOM_Y0, ROOM_Y1 = BACK + 0.11, 7.75    # inside, from the screen's back to the north wall
ROOM_WALL = 0.5
ROOM_SPRING, ROOM_CROWN = 4.55, 7.82    # the vault, above the floor
ROOM_ROOF = 8.5
ROOM_DOOR_HALF, ROOM_DOOR_TOP = 1.5, 4.0
FLOOR = 0.14                            # the street's top
ROOM_PIERS = (-1.08, 1.08)              # pilasters along a side wall, from its middle, besides those in the corners


def _lancet_height(t, half, rise):
    """The height over the spring of a pointed arch of this half-width and rise, at t = |u| / half."""
    c = (rise * rise - half * half) / (2 * half)
    rad = half + c
    x = t * half + c
    return max(0.0, rad * rad - x * x) ** 0.5


def _vault(mb, q):
    """A groin vault over the whole room: four sectors, each a pointed barrel; the creases fall on the diagonals, where the ribs go."""
    cx, cy = 0.0, (ROOM_Y0 + ROOM_Y1) / 2
    hx, hy = ROOM_HX, (ROOM_Y1 - ROOM_Y0) / 2
    rise = ROOM_CROWN - ROOM_SPRING
    rows, cols = (10, 14) if q >= 1 else (4, 6)

    def point(sector, r, a):
        # sector 0, 2: towards the side walls, a barrel with its axis along x, its section in y. 1, 3: towards the end walls.
        if sector in (0, 2):
            s = 1.0 if sector == 0 else -1.0
            x, y = s * r * hx, r * a * hy
            return (cx + x, cy + y, FLOOR + ROOM_SPRING + _lancet_height(abs(y) / hy, hy, rise))
        s = 1.0 if sector == 1 else -1.0
        x, y = r * a * hx, s * r * hy
        return (cx + x, cy + y, FLOOR + ROOM_SPRING + _lancet_height(abs(x) / hx, hx, rise))

    for sector in range(4):
        grid = []
        for i in range(rows + 1):
            r = i / rows
            grid.append([mb.v(*point(sector, r, -1.0 + 2.0 * j / cols)) for j in range(cols + 1)])
        for i in range(rows):
            for j in range(cols):
                f = [grid[i][j], grid[i + 1][j], grid[i + 1][j + 1], grid[i][j + 1]]
                # Seen from below. Sectors 0 and 3 run the other way round.
                mb.face(f if sector in (1, 2) else list(reversed(f)), "EC_Verde", smooth=True)
    # The ribs: from each corner along the crease to the crown, and an arch on each wall.
    n = 16
    for sx, sy in ((1, 1), (1, -1), (-1, 1), (-1, -1)):
        path = []
        for i in range(n + 1):
            r = 1.0 - i / n * 0.995
            x, y = r * sx * hx, r * sy * hy
            path.append((cx + x, cy + y, FLOOR + ROOM_SPRING + _lancet_height(abs(y) / hy, hy, rise) - 0.03))
        _tube(mb, path, [0.075] * len(path), "EC_Gold", sides=8 if q >= 1 else 4)
    for sign, along_x in ((1, False), (-1, False), (1, True), (-1, True)):
        half = hx if along_x else hy
        path = []
        for i in range(25):
            u = -half + 2 * half * i / 24
            z = FLOOR + ROOM_SPRING + _lancet_height(abs(u) / half, half, rise) - 0.02
            path.append((cx + u, cy + sign * (hy - 0.06), z) if along_x else (cx + sign * (hx - 0.06), cy + u, z))
        _tube(mb, path, [0.07] * len(path), "EC_Gold", sides=6 if q >= 1 else 4)
    # The boss the lamp hangs from, and gems down the creases.
    lathe(mb, P("EC_Gold").to(0.0, -0.24).to(0.14, -0.18).to(0.2, -0.04).to(0.12, 0.04), 12, cx, cy, FLOOR + ROOM_CROWN)
    return cx, cy


def _lamp(mb, cx, cy, q):
    """ART-153's lantern on its chain: a gold cage round a glowing emerald."""
    top = FLOOR + ROOM_CROWN - 0.24
    z = top
    for i in range(7):
        # Links, every other one turned: small flattened boxes, enough at this size.
        lathe(mb, P("EC_Gold").to(0.0, z - 0.1).to(0.028, z - 0.085).to(0.028, z - 0.015).to(0.0, z), 6, cx, cy, 0.0)
        z -= 0.1
    lathe(mb, P("EC_Gold").to(0.0, z - 0.2).to(0.2, z - 0.2 - 0.14).to(0.25, z - 0.4).to(0.22, z - 0.42), 8, cx, cy, 0.0)
    cage_top, cage_bot = z - 0.42, z - 1.08
    lathe(mb, P("EC_Emerald").to(0.0, cage_bot + 0.02).to(0.17, cage_bot + 0.2).brk().to(0.17, cage_top - 0.12).brk().to(0.0, cage_top - 0.02), 6, cx, cy, 0.0, flat=True)
    for i in range(6):
        a = pi * 2 * i / 6 + pi / 6
        x, y = cx + 0.22 * cos(a), cy + 0.22 * sin(a)
        _tube(mb, [(x, y, cage_top), (x, y, (cage_top + cage_bot) / 2), (x, y, cage_bot)], [0.016] * 3, "EC_Gold", sides=4)
    lathe(mb, P("EC_Gold").to(0.0, cage_bot - 0.22).to(0.05, cage_bot - 0.16).to(0.24, cage_bot - 0.02).to(0.24, cage_bot + 0.03), 8, cx, cy, 0.0)


def _side_wall(mb, sign, q):
    """A side wall from inside: a low dado, three lancets of leaded glass, emeralds set all over (book X: 'the walls of which glittered with countless emeralds')."""
    hy = (ROOM_Y1 - ROOM_Y0) / 2
    cy = (ROOM_Y0 + ROOM_Y1) / 2
    mb.push(wall(sign * ROOM_HX, cy, FLOOR, -float(sign), 0.0))
    # Above the spring: the lunette, up to the vault's edge.
    rise = ROOM_CROWN - ROOM_SPRING
    lun = [(-hy + 2 * hy * i / 24, ROOM_SPRING + _lancet_height(abs(-hy + 2 * hy * i / 24) / hy, hy, rise)) for i in range(25)]
    between(mb, -hy, hy, [(-hy, ROOM_SPRING), (hy, ROOM_SPRING)], lun, "EC_Jade")
    gem(mb, 0.0, ROOM_SPRING + 1.42, 0.3, 0.72, proud=0.2, rim=0.07)
    # Below it, bay by bay.
    edges = [-hy] + list(ROOM_PIERS) + [hy]
    for u0, u1 in zip(edges, edges[1:]):
        cu = (u0 + u1) / 2
        hole = arch(0.92, 1.42, 3.2, 4.12, "lancet", n=8, cu=cu)
        wbox(mb, u0, u1, 0.0, 1.2, 0.0, 0.05, "EC_Verde", bottom=False)
        wbox(mb, u0, u1, 1.2, 1.26, 0.05, 0.1, "EC_Gold", chamfer=0.015)
        # The wall round the window, then the window, set back; lead and glass.
        side_top = 1.2
        between_top = [(u0, ROOM_SPRING), (u1, ROOM_SPRING)]
        lower = [(u0, side_top), (hole[0][0] - 1e-3, side_top)] + [(hole[0][0], hole[0][1])] + list(reversed(hole[2:])) + [(hole[1][0], hole[1][1]), (hole[1][0] + 1e-3, side_top), (u1, side_top)]
        lower = sorted(lower, key=lambda p: p[0])
        between(mb, u0, u1, lower, between_top, "EC_Jade")
        ring = hole
        n = len(ring)
        front = [mb.v(p[0], p[1], 0.0) for p in ring]
        back = [mb.v(p[0], p[1], -0.26) for p in ring]
        for i in range(n):
            j = (i + 1) % n
            mb.face([front[i], front[j], back[j], back[i]], "EC_Verde")
        tile = 3.2
        mb.face([mb.v(p[0], p[1], -0.26) for p in ring], "EC_Mosaic", uv=[(p[0] / tile + 0.37, p[1] / tile) for p in ring])
        sweep(mb, ring, [(0.0, 0.0), (0.02, 0.06), (0.09, 0.08), (0.14, 0.0)], "EC_Gold", smooth=False)
        if q >= 1:
            for vv in (0.4, 0.82):
                wide = max(1, round((u1 - u0 - 0.3) / 0.44))
                for k in range(wide):
                    gu = u0 + 0.15 + (u1 - u0 - 0.3) * (k + 0.5) / wide
                    gem(mb, gu, vv, 0.075, 0.1, w0=0.05, proud=0.05, rim=0.016)
            for k in (-1, 1):
                gem(mb, cu + k * 0.68, 2.6, 0.08, 0.17, proud=0.06, rim=0.018)
                gem(mb, cu + k * 0.68, 3.5, 0.07, 0.13, proud=0.05, rim=0.016)
                gem(mb, cu + k * 0.68, 1.75, 0.07, 0.13, proud=0.05, rim=0.016)
            gem(mb, cu, 4.36, 0.08, 0.13, proud=0.05, rim=0.016)
    wbox(mb, -hy, hy, ROOM_SPRING - 0.05, ROOM_SPRING + 0.05, 0.0, 0.08, "EC_Trim", chamfer=0.025)
    # The pilasters, gems on each.
    for u in edges:
        a, b = max(-hy, u - 0.27), min(hy, u + 0.27)
        wbox(mb, a, b, 0.0, 0.5, 0.0, 0.3, "EC_Trim", bottom=False, chamfer=0.04)
        wbox(mb, a + 0.03, b - 0.03, 0.5, ROOM_SPRING - 0.34, 0.0, 0.24, "EC_Verde", bottom=False)
        wbox(mb, a, b, ROOM_SPRING - 0.34, ROOM_SPRING - 0.28, 0.0, 0.29, "EC_Gold", bottom=False, chamfer=0.015)
        wbox(mb, a - 0.01, b + 0.01, ROOM_SPRING - 0.28, ROOM_SPRING + 0.04, 0.0, 0.33, "EC_Trim", bottom=False, chamfer=0.05)
        cu = (a + b) / 2
        for vv, rh in ((1.5, 0.28), (2.6, 0.2), (3.55, 0.28)):
            gem(mb, cu, vv, 0.1, rh, w0=0.24, proud=0.07, rim=0.022)
    mb.pop()


def _north_wall(mb, q):
    """The door to the street, inside and out; a great emerald over it inside (ART-153), a fan of glass over it outside."""
    half = ROOM_HX
    rise = ROOM_CROWN - ROOM_SPRING
    lun = [(-half + 2 * half * i / 24, ROOM_SPRING + _lancet_height(abs(-half + 2 * half * i / 24) / half, half, rise)) for i in range(25)]
    d, top = ROOM_DOOR_HALF, ROOM_DOOR_TOP
    e = 1e-3
    bottom = [(-half, 0.0), (-d - e, 0.0), (-d, top), (d, top), (d + e, 0.0), (half, 0.0)]
    mb.push(wall(0.0, ROOM_Y1, FLOOR, 0.0, -1.0))
    between(mb, -half, half, bottom, [(-half, ROOM_SPRING), (half, ROOM_SPRING)], "EC_Jade")
    between(mb, -half, half, [(-half, ROOM_SPRING), (half, ROOM_SPRING)], lun, "EC_Jade")
    wbox(mb, -half + 0.005, half - 0.005, ROOM_SPRING - 0.05, ROOM_SPRING + 0.05, 0.0, 0.08, "EC_Trim", chamfer=0.025)
    frame = [(-d, 0.0), (d, 0.0), (d, top * 0.5), (d, top), (0.0, top), (-d, top), (-d, top * 0.5)]
    sweep(mb, frame[1:] + [frame[0]], [(0.0, 0.0), (0.0, 0.1), (0.14, 0.14), (0.26, 0.0)], "EC_Trim", closed=False, smooth=False)
    sweep(mb, frame[1:] + [frame[0]], [(0.27, 0.0), (0.27, 0.05), (0.32, 0.05), (0.32, 0.0)], "EC_Gold", closed=False, smooth=False)
    gem(mb, 0.0, ROOM_SPRING + 1.45, 0.46, 1.05, proud=0.28, rim=0.1)
    for u in (-2.38, 2.38):
        gem(mb, u, 2.6, 0.12, 0.26, proud=0.08, rim=0.03)
        gem(mb, u, 1.3, 0.09, 0.15, proud=0.06, rim=0.02)
        gem(mb, u, 3.6, 0.09, 0.15, proud=0.06, rim=0.02)
    mb.pop()
    # The reveal, through the wall.
    y0, y1 = ROOM_Y1, ROOM_Y1 + ROOM_WALL
    for f in ([(d, 0.0, y1), (d, top, y1), (d, top, y0), (d, 0.0, y0)],
              [(-d, top, y1), (-d, 0.0, y1), (-d, 0.0, y0), (-d, top, y0)],
              [(d, top, y1), (-d, top, y1), (-d, top, y0), (d, top, y0)]):
        mb.face([mb.v(p[0], p[2], FLOOR + p[1]) for p in reversed(f)], "EC_Verde")
    # Its outer face: what she sees looking back down the street. A small front of its own, in the street's pale stone.
    hw = ROOM_HX + ROOM_WALL
    mb.push(wall(0.0, y1, FLOOR, 0.0, 1.0))
    bottom_o = [(-hw, 0.0), (-d - e, 0.0), (-d, top), (d, top), (d + e, 0.0), (hw, 0.0)]
    body_top = ROOM_ROOF - FLOOR
    between(mb, -hw, hw, bottom_o, [(-hw, body_top), (hw, body_top)], "EC_Ivory")
    # A plinth, a band of gems, a parapet.
    for a, b in ((-hw, -d - 0.32), (d + 0.32, hw)):
        wbox(mb, a, b, 0.0, 0.62, 0.0, 0.12, "EC_Trim", bottom=False, chamfer=0.04)
        wbox(mb, a, b, 0.62, 0.68, 0.0, 0.15, "EC_Gold", bottom=False, chamfer=0.015)
    # The door's frame, with a keel arch and a lunette of glass over the lintel.
    sweep(mb, frame[1:] + [frame[0]], [(0.0, 0.0), (0.0, 0.14), (0.14, 0.18), (0.26, 0.0)], "EC_Trim", closed=False, smooth=False)
    sweep(mb, frame[1:] + [frame[0]], [(0.27, 0.0), (0.27, 0.06), (0.32, 0.06), (0.32, 0.0)], "EC_Gold", closed=False, smooth=False)
    wbox(mb, -d - 0.34, d + 0.34, top + 0.26, top + 0.42, 0.0, 0.22, "EC_Trim", chamfer=0.05)
    keel = arch(d * 2 + 0.2, top + 0.42, top + 0.42, top + 2.24, "keel", n=12)
    keel_top = arch_top(keel)
    tile = 3.4
    pts = [(keel[1][0], keel[1][1])] + keel[3:-1] + [(keel[0][0], keel[0][1])]
    mb.face([mb.v(p[0], p[1], 0.04) for p in pts], "EC_Mosaic", uv=[(p[0] / tile + 0.5, p[1] / tile) for p in pts])
    for i in range(1, 6):
        a = pi * i / 6
        sweep(mb, [(0.3 * cos(a), top + 0.42 + 0.3 * sin(a)), (0.95 * d * cos(a), top + 0.42 + 1.0 * sin(a))], [(-0.02, 0.04), (-0.012, 0.09), (0.012, 0.09), (0.02, 0.04)], "EC_Gold", closed=False, smooth=False)
    lathe_top = list(reversed(keel_top))
    sweep(mb, lathe_top, [(-0.02, 0.0), (-0.02, 0.14), (0.14, 0.2), (0.26, 0.0)], "EC_Trim", closed=False, smooth=False)
    sweep(mb, lathe_top, [(0.27, 0.0), (0.27, 0.06), (0.32, 0.06), (0.32, 0.0)], "EC_Gold", closed=False, smooth=False)
    gem(mb, 0.0, top + 0.42, 0.2, 0.26, w0=0.04, proud=0.14, rim=0.05)
    gem(mb, 0.0, top + 2.86, 0.22, 0.42, proud=0.15, rim=0.05)
    # Pilasters at the corners and either side of the door, a frieze across.
    for u in (-hw + 0.3, -2.42, 2.42, hw - 0.3):
        a, b = u - 0.28, u + 0.28
        wbox(mb, a - 0.04, b + 0.04, 0.0, 0.8, 0.0, 0.28, "EC_Trim", bottom=False, chamfer=0.05)
        wbox(mb, a, b, 0.8, 6.35, 0.0, 0.2, "EC_Trim", bottom=False, chamfer=0.03)
        for vv, rh in ((2.1, 0.32), (3.6, 0.2), (5.0, 0.32)):
            gem(mb, u, vv, 0.12, rh, w0=0.2, proud=0.08, rim=0.03)
    wbox(mb, -hw, hw, 6.35, 6.47, 0.0, 0.24, "EC_Gold", chamfer=0.03)
    wbox(mb, -hw, -1.32, 6.47, 7.15, 0.0, 0.03, "EC_Jade")
    wbox(mb, 1.32, hw, 6.47, 7.15, 0.0, 0.03, "EC_Jade")
    frieze(mb, -hw, -1.32, 6.47, 7.15, q, w0=0.03)
    frieze(mb, 1.32, hw, 6.47, 7.15, q, w0=0.03)
    wbox(mb, -hw - 0.05, hw + 0.05, 7.15, 7.5, 0.0, 0.34, "EC_Trim", chamfer=0.08)
    wbox(mb, -hw - 0.05, hw + 0.05, 7.5, 7.56, 0.0, 0.38, "EC_Gold", chamfer=0.02)
    mb.pop()


def gate_room(name, q=2):
    """The room behind the gate: floor to vault inside, and its outside as far as can be seen. Kit x, y = Unity x, z. The old boxes stay as its colliders."""
    mb = MB(name)
    # The floor: green flags, a lozenge of gold and pale stone in the middle; it covers the street's paving, a hair above it.
    z = FLOOR + 0.012
    x0, x1, y0, y1 = -ROOM_HX, ROOM_HX, ROOM_Y0, ROOM_Y1
    cy = (y0 + y1) / 2
    mb.push(move(0.0, cy, z))
    cells = 6
    for i in range(cells):
        for j in range(cells):
            a0, a1 = x0 + (x1 - x0) * i / cells, x0 + (x1 - x0) * (i + 1) / cells
            b0, b1 = -(y1 - y0) / 2 + (y1 - y0) * j / cells, -(y1 - y0) / 2 + (y1 - y0) * (j + 1) / cells
            g = 0.018
            mb.face([mb.v(a0 + g, b0 + g, 0.0), mb.v(a1 - g, b0 + g, 0.0), mb.v(a1 - g, b1 - g, 0.0), mb.v(a0 + g, b1 - g, 0.0)], "EC_Verde")
    mb.face([mb.v(x0, -(y1 - y0) / 2, -0.004), mb.v(x1, -(y1 - y0) / 2, -0.004), mb.v(x1, (y1 - y0) / 2, -0.004), mb.v(x0, (y1 - y0) / 2, -0.004)], "EC_Trim")
    loz = [(0.0, -1.9), (1.7, 0.0), (0.0, 1.9), (-1.7, 0.0)]
    dense = []
    for a, b in zip(loz, loz[1:] + loz[:1]):
        dense += [(a[0] + (b[0] - a[0]) * t / 3, a[1] + (b[1] - a[1]) * t / 3) for t in range(3)]
    mb.face([mb.v(p[0], p[1], 0.003) for p in loz], "EC_Jade")
    mb.push(lambda x_, y_, z_: (x_, y_, z_ * 0.2))      # flat: an inlay, not a thing to trip on; any flatter and it fights the stone it lies on
    sweep(mb, dense, [(0.0, 0.0), (0.0, 0.08), (0.06, 0.08), (0.07, 0.0)], "EC_Gold", smooth=False)
    sweep(mb, [(p[0] * 0.8, p[1] * 0.8) for p in dense], [(0.0, 0.0), (0.0, 0.05), (0.03, 0.05), (0.04, 0.0)], "EC_Gold", smooth=False)
    gem(mb, 0.0, 0.0, 0.26, 0.32, proud=0.08, rim=0.05)
    mb.pop()
    mb.pop()
    for sign in (-1, 1):
        _side_wall(mb, sign, q)
    _north_wall(mb, q)
    cx, cy2 = _vault(mb, q)
    _lamp(mb, cx, cy2, q)
    # Round the gate inside: a gem row and a line of pale stone on the screen's back, under the vault's arch.
    half = ROOM_HX
    rise = ROOM_CROWN - ROOM_SPRING
    mb.push(wall(0.0, ROOM_Y0, FLOOR, 0.0, 1.0))
    outline = arch(2 * (HALF + 0.32), 0.0, SPRING, TOP + 0.32, "round", n=14)
    sweep(mb, outline[1:] + [outline[0]], [(-0.1, 0.0), (-0.1, 0.1), (0.04, 0.14), (0.1, 0.0)], "EC_Trim", closed=False, smooth=False)
    for i in range(1, 12):
        a = pi * i / 12
        gem(mb, (HALF + 0.42) * cos(a), SPRING + (TOP - SPRING + 0.42) * sin(a), 0.07, 0.1, proud=0.05, rim=0.018)
    for s_ in (-1, 1):
        gem(mb, s_ * 2.72, 2.6, 0.1, 0.24, proud=0.07, rim=0.025)
        gem(mb, s_ * 2.72, 1.3, 0.08, 0.14, proud=0.05, rim=0.02)
        wbox(mb, s_ * 2.72 - 0.26, s_ * 2.72 + 0.26, 0.0, 0.9, 0.0, 0.1, "EC_Verde", bottom=False, chamfer=0.03)
    mb.pop()
    # The table (ART-153): marble on two legs, a lamp and a bowl on it. Its box in Unity stays solid.
    tx, ty, tz = -2.1, 4.9, FLOOR
    wbox_top = [(tx - 0.62, ty - 0.42), (tx + 0.62, ty - 0.42), (tx + 0.62, ty + 0.42), (tx - 0.62, ty + 0.42)]
    plan_sweep(mb, wbox_top, P("EC_Verde").to(-0.02, 0.0).to(0.0, 0.03).to(0.0, 0.07).to(-0.02, 0.1), tz + 0.7)
    cap(mb, wbox_top, tz + 0.8, "EC_Verde")
    for sgn in (-1, 1):
        lx = tx + sgn * 0.42
        plan_sweep(mb, rect_plan(lx - 0.09, ty - 0.3, lx + 0.09, ty + 0.3), P("EC_Verde").to(0.05, 0.0).to(0.05, 0.1).to(0.0, 0.14).to(0.0, 0.6).to(0.03, 0.66).to(0.03, 0.7), tz)
    wbox_gold = [(tx - 0.64, ty - 0.44), (tx + 0.64, ty - 0.44), (tx + 0.64, ty + 0.44), (tx - 0.64, ty + 0.44)]
    plan_sweep(mb, wbox_gold, P("EC_Gold").to(-0.015, 0.0).to(0.0, 0.01).to(0.0, 0.025).to(-0.015, 0.035), tz + 0.73)
    lathe(mb, P("EC_Gold").to(0.0, 0.0).to(0.09, 0.0).to(0.05, 0.03).to(0.03, 0.05).to(0.14, 0.13).to(0.15, 0.14).to(0.13, 0.13).to(0.0, 0.09), 14, tx + 0.28, ty + 0.1, tz + 0.8)
    lathe(mb, P("EC_Gold").to(0.06, 0.0).to(0.06, 0.03).to(0.02, 0.05).to(0.02, 0.09), 8, tx - 0.3, ty - 0.08, tz + 0.8)
    lathe(mb, P("EC_Emerald").to(0.03, 0.09).to(0.06, 0.13).brk().to(0.06, 0.24).brk().to(0.0, 0.3), 6, tx - 0.3, ty - 0.08, tz + 0.8, flat=True)
    # Its sides and roof from outside, for the slot between it and the wall, and from high up.
    hw = ROOM_HX + ROOM_WALL
    for sign in (-1, 1):
        mb.push(wall(sign * hw, (WALL_THICK + ROOM_Y1 + ROOM_WALL) / 2, FLOOR, float(sign), 0.0))
        length = (ROOM_Y1 + ROOM_WALL - WALL_THICK) / 2
        wbox(mb, -length, length, 0.0, ROOM_ROOF - FLOOR, 0.0, 0.01, "EC_Ivory", bottom=False)
        wbox(mb, -length, length, 0.0, 0.62, 0.01, 0.12, "EC_Trim", bottom=False, chamfer=0.04)
        wbox(mb, -length, length, 6.35, 6.47, 0.01, 0.2, "EC_Gold", bottom=False, chamfer=0.03)
        wbox(mb, -length - 0.0, length, 7.15, 7.5, 0.01, 0.3, "EC_Trim", bottom=False, chamfer=0.08)
        wbox(mb, -length, length, 7.5, 7.56, 0.01, 0.34, "EC_Gold", bottom=False, chamfer=0.02)
        mb.pop()
    cap(mb, rect_plan(-hw, BACK + 0.11, hw, ROOM_Y1 + ROOM_WALL), ROOM_ROOF, "EC_Trim")
    # A parapet over the door's front.
    mb.push(wall(0.0, ROOM_Y1 + ROOM_WALL, ROOM_ROOF, 0.0, 1.0))
    for i in range(7):
        u = -hw + 0.28 + (2 * hw - 0.56) * i / 6
        wbox(mb, u - 0.275, u + 0.275, 0.0, 0.72, -0.5, 0.06, "EC_Trim", bottom=False, chamfer=0.04)
    wbox(mb, -hw, hw, -0.01, 0.2, -0.5, 0.1, "EC_Trim", bottom=False, chamfer=0.03)
    mb.pop()
    finial(mb, 0.0, ROOM_Y1 + ROOM_WALL - 0.22, ROOM_ROOF + 0.72, s=0.42, n=10)
    return mb


def room_leaf(name, side, q=2):
    """A leaf of the room's door to the street: 1.5 x 4, 0.2 thick. Origin on the hinge in the middle of its thickness; side +1 hangs on the east jamb, reaching west."""
    mb = MB(name)
    half, height, thick = ROOM_DOOR_HALF, ROOM_DOOR_TOP, 0.2
    # Wall-space panels on both faces.
    for ny in (-1.0, 1.0):
        s = -side * (1.0 if ny < 0 else -1.0)   # the way from the hinge to the meeting edge on this face
        mb.push(wall(0.0, ny * thick / 2, 0.0, 0.0, ny))
        lo, hi = sorted((0.0, s * half))
        wbox(mb, lo, hi, 0.0, height, 0.0, 0.003, "EC_Verde", bottom=False)
        cu = s * half / 2
        pw = half - 0.36
        _gold_rect(mb, cu - pw / 2, 0.3, cu + pw / 2, height - 0.32, 0.003)
        _gold_rect(mb, cu - pw / 2 + 0.1, 0.4, cu + pw / 2 - 0.1, height - 0.42, 0.003, [(-0.018, 0.0), (-0.012, 0.03), (0.012, 0.03), (0.018, 0.0)])
        gem(mb, cu, 2.45, 0.16, 0.34, proud=0.09, rim=0.03, w0=0.003)
        gem(mb, cu, 1.0, 0.09, 0.15, proud=0.05, rim=0.02, w0=0.003)
        gem(mb, cu, 3.3, 0.09, 0.15, proud=0.05, rim=0.02, w0=0.003)
        # A ring to pull, where a hand can reach.
        u_ring = s * (half - 0.14)
        wbox(mb, u_ring - 0.03, u_ring + 0.03, 1.02, 1.32, 0.003, 0.05, "EC_Gold", chamfer=0.012)
        mb.pop()
    # The edges.
    for f in ([(0.0, -thick / 2, 0.0), (0.0, thick / 2, 0.0), (0.0, thick / 2, height), (0.0, -thick / 2, height)],
              [(-side * half, thick / 2, 0.0), (-side * half, -thick / 2, 0.0), (-side * half, -thick / 2, height), (-side * half, thick / 2, height)],
              [(0.0, -thick / 2, height), (0.0, thick / 2, height), (-side * half, thick / 2, height), (-side * half, -thick / 2, height)]):
        mb.face([mb.v(*p) for p in (f if side > 0 else list(reversed(f)))], "EC_Verde")
    return mb


# ---------------------------------------------------------------- The Guardian's lodge outside the wall (ART-153, its outside): one box in Unity, as the Tripo one was

def gate_lodge(name, q=2):
    """A small steep house against the wall, with a low wall and a pier each side. Origin on the ground at its middle; its front looks south (-y). 7 x 3.8."""
    mb = MB(name)
    bx, y0, y1, eave, ridge = 1.62, -1.72, 1.9, 3.1, 5.35
    door_w, door_spring, door_top = 1.1, 1.72, 2.62

    # The front: a pointed door through it, stone up to the gable.
    mb.push(wall(0.0, y0, 0.0, 0.0, -1.0))
    door = arch(door_w, 0.0, door_spring, door_top, "lancet", n=8)
    door_edge = arch_top(door, floor=0.0, x0=-bx, x1=bx)
    gable = [(-bx, eave), (0.0, ridge), (bx, eave)]
    between(mb, -bx, bx, door_edge, gable, "EC_Jade")
    # The reveal and the door in it: planks, gold straps, a gem, a ring.
    near = door
    _tunnel(mb, [(p[0], p[1]) for p in near], [(p[0], p[1]) for p in near], 0.0, -0.22, "EC_Trim")
    mb.face([mb.v(p[0], p[1], -0.22) for p in near], "EC_Verde")
    planks = 5
    for i in range(1, planks):
        u = -door_w / 2 + door_w * i / planks
        wbox(mb, u - 0.008, u + 0.008, 0.02, door_spring + 0.62 * (1 - abs(u) / (door_w / 2)) ** 0.5, -0.22, -0.2, "EC_Deep", bottom=False)
    for v in (0.5, 1.5):
        wbox(mb, -door_w / 2, door_w / 2, v - 0.045, v + 0.045, -0.22, -0.185, "EC_Gold", bottom=False, chamfer=0.012)
    gem(mb, 0.0, 2.02, 0.15, 0.26, w0=-0.22, proud=0.09, rim=0.035)
    ring_pts = [(0.28 + 0.085 * cos(pi * 2 * i / 14), 1.06 + 0.085 * sin(pi * 2 * i / 14)) for i in range(14)]
    sweep(mb, ring_pts, [(-0.018, -0.2), (-0.012, -0.175), (0.012, -0.175), (0.018, -0.2)], "EC_Gold")
    # The arch round it, on two little columns' worth of stone.
    path = door[1:] + [door[0]]
    sweep(mb, path, [(0.0, 0.0), (0.0, 0.12), (0.08, 0.16), (0.2, 0.16), (0.26, 0.0)], "EC_Trim", closed=False, smooth=False)
    sweep(mb, path, [(0.27, 0.0), (0.27, 0.05), (0.31, 0.05), (0.31, 0.0)], "EC_Gold", closed=False, smooth=False)
    for s_ in (-1, 1):
        a, b = sorted((s_ * (door_w / 2 + 0.02), s_ * (door_w / 2 + 0.34)))
        wbox(mb, a, b, 0.0, 0.28, 0.0, 0.24, "EC_Trim", bottom=False, chamfer=0.03)
        wbox(mb, a, b, door_spring - 0.1, door_spring + 0.02, 0.0, 0.24, "EC_Trim", bottom=False, chamfer=0.03)
    # The gem in the gable, gold round a pale diamond; a course at the eaves.
    gem(mb, 0.0, 3.86, 0.34, 0.62, w0=0.0, proud=0.2, rim=0.09)
    diamond = [(0.0, 3.06), (0.62, 3.86), (0.0, 4.66), (-0.62, 3.86)]
    dense = []
    for a, b in zip(diamond, diamond[1:] + diamond[:1]):
        dense += [(a[0] + (b[0] - a[0]) * t / 3, a[1] + (b[1] - a[1]) * t / 3) for t in range(3)]
    sweep(mb, dense, [(-0.05, 0.0), (-0.04, 0.09), (0.04, 0.09), (0.05, 0.0)], "EC_Trim", smooth=False)
    # The gable's coping, up one slope and down the other.
    up = [(bx + 0.06, eave - 0.02), (0.0, ridge + 0.02), (-bx - 0.06, eave - 0.02)]
    sweep(mb, up, [(-0.14, 0.0), (-0.14, 0.14), (0.02, 0.2), (0.12, 0.2), (0.14, 0.0)], "EC_Trim", closed=False, smooth=False)
    mb.pop()

    # The sides, each with a lancet of glass; the back is against the wall.
    for sign in (-1, 1):
        mb.push(wall(sign * bx, (y0 + y1) / 2, 0.0, float(sign), 0.0))
        hl = (y1 - y0) / 2
        hole = arch(0.62, 1.02, 2.0, 2.62, "lancet", n=6)
        floor_edge = arch_top(hole, floor=0.0, x0=-hl, x1=hl)
        floor_edge = [(-hl, 0.0), (hole[0][0] - 1e-3, 0.0)] + [(hole[0][0], hole[0][1])] + floor_edge[2:-2] + [(hole[1][0], hole[1][1]), (hole[1][0] + 1e-3, 0.0), (hl, 0.0)]
        between(mb, -hl, hl, floor_edge, [(-hl, eave), (hl, eave)], "EC_Jade")
        # Under the sill: the wall carries on under the hole.
        between(mb, hole[0][0], hole[1][0], [(hole[0][0], 0.0), (hole[1][0], 0.0)], [(hole[0][0], hole[0][1]), (hole[1][0], hole[1][1])], "EC_Jade")
        n = len(hole)
        f = [mb.v(p[0], p[1], 0.0) for p in hole]
        g = [mb.v(p[0], p[1], -0.2) for p in hole]
        for i in range(n):
            j = (i + 1) % n
            mb.face([f[i], f[j], g[j], g[i]], "EC_Trim")
        tile = 2.4
        mb.face([mb.v(p[0], p[1], -0.2) for p in hole], "EC_Mosaic", uv=[(p[0] / tile + 0.2, p[1] / tile) for p in hole])
        sweep(mb, hole, [(0.0, 0.0), (0.0, 0.06), (0.08, 0.09), (0.12, 0.0)], "EC_Trim", smooth=False)
        wbox(mb, -hl, hl, eave - 0.2, eave - 0.14, 0.0, 0.05, "EC_Gold", bottom=False, chamfer=0.015)
        wbox(mb, -hl, hl, 0.0, 0.34, 0.0, 0.07, "EC_Trim", bottom=False, chamfer=0.025)
        mb.pop()
    # The roof: steep scale tiles either side of a gold ridge, overhanging at the eaves.
    ov = 0.24
    for sign in (-1, 1):
        ax, az = sign * (bx + ov), eave - 0.14
        bxr, bz = 0.0, ridge
        q0 = (ax, y0 - 0.14, az)
        q1 = (ax, y1, az)
        q2 = (bxr, y1, bz)
        q3 = (bxr, y0 - 0.14, bz)
        slope = ((bx + ov) ** 2 + (ridge - az) ** 2) ** 0.5
        length = y1 - y0 + 0.14
        fv = [mb.v(*q0), mb.v(*q1), mb.v(*q2), mb.v(*q3)]
        uvs = [(0.0, 0.0), (length / 1.6, 0.0), (length / 1.6, slope / 1.6), (0.0, slope / 1.6)]
        if sign > 0:
            mb.face(fv, "EC_DomeTile", uv=uvs)
        else:
            mb.face(list(reversed(fv)), "EC_DomeTile", uv=list(reversed(uvs)))
        # Under the eaves, closed.
        mb.face([mb.v(sign * bx, y0, az), mb.v(ax, y0 - 0.14, az), mb.v(ax, y1, az), mb.v(sign * bx, y1, az)] if sign > 0 else [mb.v(ax, y0 - 0.14, az), mb.v(sign * bx, y0, az), mb.v(sign * bx, y1, az), mb.v(ax, y1, az)], "EC_Trim")
        # Gold at the eave and up the verge.
        _tube(mb, [q0, ((q0[0] + q1[0]) / 2, (q0[1] + q1[1]) / 2, q0[2]), q1], [0.04] * 3, "EC_Gold", sides=6)
    _tube(mb, [(0.0, y0 - 0.14, ridge + 0.02), (0.0, (y0 + y1) / 2, ridge + 0.02), (0.0, y1, ridge + 0.02)], [0.07] * 3, "EC_Gold", sides=8)
    finial(mb, 0.0, y0 - 0.02, ridge + 0.1, s=0.42, n=8)
    finial(mb, 0.0, y1 - 0.1, ridge + 0.05, s=0.26, n=8)

    def pier(x, y, half_w, top, s_finial):
        prof = (P("EC_Trim").to(0.1, 0.0).to(0.1, 0.52).brk().ovolo(-0.1, 0.1, 3).m("EC_Verde").to(0.0, 0.62).to(0.0, top - 0.5).brk()
                .m("EC_Gold").to(0.02, top - 0.5).to(0.02, top - 0.46).brk().m("EC_Trim").ogee(0.08, 0.1, 3).up(0.22).brk().ovolo(-0.06, 0.06, 2).to(-0.12, top))
        plan_sweep(mb, rect_plan(x - half_w, y - half_w, x + half_w, y + half_w), prof, 0.0)
        cap(mb, rect_plan(x - half_w + 0.12, y - half_w + 0.12, x + half_w - 0.12, y + half_w - 0.12), top, "EC_Trim")
        finial(mb, x, y, top, s=s_finial, n=8)
        mb.push(wall(x, y - half_w, 0.0, 0.0, -1.0))
        gem(mb, 0.0, top * 0.56, 0.13, 0.3, proud=0.1, rim=0.035)
        if q >= 1:
            gem(mb, 0.0, top * 0.82, 0.08, 0.13, proud=0.06, rim=0.02)
            gem(mb, 0.0, top * 0.3, 0.08, 0.13, proud=0.06, rim=0.02)
        mb.pop()

    for s_ in (-1, 1):
        # The corner piers, the low wall with its battlements, the end pier.
        pier(s_ * (bx + 0.1), y0 + 0.02, 0.36, 3.5, 0.28)
        wx0, wx1 = sorted((s_ * (bx + 0.2), s_ * 3.3))
        yw0, yw1 = -0.5, 1.9
        mb.push(wall(0.0, yw0, 0.0, 0.0, -1.0))
        wbox(mb, wx0, wx1, 0.0, 2.05, 0.0, 0.002, "EC_Jade", bottom=False)
        wbox(mb, wx0, wx1, 0.0, 0.34, 0.0, 0.08, "EC_Trim", bottom=False, chamfer=0.03)
        wbox(mb, wx0, wx1, 1.72, 1.8, 0.0, 0.05, "EC_Gold", bottom=False, chamfer=0.015)
        gem(mb, (wx0 + wx1) / 2, 1.05, 0.16, 0.28, proud=0.09, rim=0.03)
        wbox(mb, wx0 - 0.02, wx1 + 0.02, 2.05, 2.2, -0.42, 0.06, "EC_Trim", chamfer=0.03)
        for k in range(3):
            cu = wx0 + (wx1 - wx0) * (k + 0.5) / 3
            wbox(mb, cu - 0.17, cu + 0.17, 2.2, 2.58, -0.36, 0.0, "EC_Trim", bottom=False, chamfer=0.03)
        mb.pop()
        pier(s_ * 3.38, yw0 + 0.12, 0.3, 3.05, 0.32)
    return mb


# ---------------------------------------------------------------- The green curtain (N-109: the way into the city, in place of the spectacles): green silk on a gold rail.

CURTAIN_W, CURTAIN_H = 1.78, 4.4      # a little over half the door: the east half's free edge goes behind the west's, or light shows down the middle


def curtain(name, side, q=2):
    """One half, in deep folds that stand being drawn aside: whoever uses it squeezes it along x to as little as a fifth. Origin at its top on the wall's side, running along x times side toward the door's
    middle, hanging down in z from under the rail. Both sides drawn, a hair apart: it is walked through. Gold at its head and hem, a gold fringe, gold rings on the rail. Not solid."""
    mb = MB(name)
    nx, nz = (220, 48) if q >= 2 else (70, 16)
    folds = 13.0

    def at(a, b):
        """a along it, 0 at the wall; b down it, 0 at the top."""
        # Pinched where it is gathered onto the rings, falling open further down; the folds differ in width and wander as they fall, or they read as corrugated iron.
        free = max(0.0, (a - 0.86) / 0.14)
        depth = (0.022 + 0.062 * min(1.0, b / 0.12) ** 0.7 + 0.018 * b) * (1.0 + 0.28 * min(1.0, b * 2.0) * sin(tau * 3.7 * a + b * 4.0 + 0.5)) * (1.0 - 0.75 * free)
        p = tau * folds * a + 0.9 * sin(tau * 2.3 * a + 0.7) + 0.5 * sin(tau * 5.1 * a + 2.0) + (1.5 * sin(b * 3.4 + a * 7.0) + 0.7 * sin(b * 7.3 + a * 13.0 + 1.0)) * b
        y = depth * (0.72 * sin(p) + 0.28 * sin(2.31 * p + 1.1))
        if side < 0:
            y += 0.075 * free * free * (3.0 - 2.0 * free) * min(1.0, b / 0.05)
        hem = 0.014 * sin(tau * 5.0 * a + 0.8) * max(0.0, b - 0.9) * 10.0
        return (side * a * CURTAIN_W, y, -b * CURTAIN_H + hem)

    gold = ((0.0, 0.005), (0.955, 0.98), (0.986, 0.992))
    rows = sorted(set([j / nz for j in range(nz + 1)]) | {e for band in gold for e in band})
    thick = 0.0015
    for look in (1.0, -1.0):
        ids = []
        for b in rows:
            row = [at(i / nx, b) for i in range(nx + 1)]
            out = []
            for i, pt in enumerate(row):
                dx, dy = (row[min(i + 1, nx)][k] - row[max(i - 1, 0)][k] for k in (0, 1))
                s = look * side * thick / (dx * dx + dy * dy) ** 0.5
                out.append(mb.v(pt[0] - s * dy, pt[1] + s * dx, pt[2]))
            ids.append(out)
        for j in range(len(rows) - 1):
            mid = (rows[j] + rows[j + 1]) / 2
            mat = "EC_Gold" if any(b0 <= mid < b1 for b0, b1 in gold) else "EC_Silk"
            for i in range(nx):
                f = [ids[j][i], ids[j][i + 1], ids[j + 1][i + 1], ids[j + 1][i]]
                # As listed, along x then down, it looks to +y when side is +1.
                mb.face(f[::-1] if look * side < 0 else f, mat, smooth=True)
    # The fringe at its hem, a strand to a column.
    if q >= 2:
        for i in range(nx + 1):
            x, y, z = at(i / nx, 1.0)
            ln = 0.056 + 0.012 * sin(i * 2.4)
            _tube(mb, [(x, y, z + 0.004), (x, y, z - ln * 0.5), (x + 0.002 * sin(i * 1.7), y, z - ln)], [0.0035, 0.003, 0.0015], "EC_Gold", sides=4, mouth="EC_Gold")
    # The rings, round where the rail runs.
    ring_z, ring_r = 0.045, 0.05
    for k in range(10):
        x = side * CURTAIN_W * (k + 0.5) / 10
        _tube(mb, [(x, ring_r * cos(tau * i / 12), ring_z + ring_r * sin(tau * i / 12)) for i in range(13)], [0.006] * 13, "EC_Gold", sides=5)
    return mb


def curtain_rail(name, q=2):
    """The rail, 3.6 m, gold; its origin under the middle, where the curtains' tops hang. A knob at each end, two brackets back to the wall 0.25 m to the north. Not solid."""
    mb = MB(name)
    z = 0.045
    half = 1.8
    _tube(mb, [(-half + 3.6 * i / 12, 0.0, z) for i in range(13)], [0.026] * 13, "EC_Gold", sides=12)
    knob = [(0.0, 0.026), (0.012, 0.04), (0.03, 0.026), (0.05, 0.03), (0.085, 0.058), (0.125, 0.066), (0.165, 0.052), (0.2, 0.018), (0.235, 0.002)]
    for s_ in (-1.0, 1.0):
        _tube(mb, [(s_ * (half + d), 0.0, z) for d, _ in knob], [r for _, r in knob], "EC_Gold", sides=12)
        x = s_ * (half - 0.04)
        _tube(mb, [(x, 0.0, z), (x, 0.1, z + 0.02), (x, 0.2, z + 0.05), (x, 0.25, z + 0.05)], [0.014, 0.014, 0.014, 0.03], "EC_Gold", sides=8)
    return mb
