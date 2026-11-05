"""The sellers' carts on the street (book XI: 'green pop-corn', 'green hats'; ART-159): two big wheels, a painted body with brass at its corners, handles, a striped canopy
with a scalloped edge. Origin on the ground at the middle; long way along x, handles to +x, its selling side to -y. No alpha anywhere: the glass is drawn as solid crystal."""
from math import pi, tau, cos, sin
from ec_kit import MB, P, lathe, wall, wbox, gem, ribbon, plan_sweep, rect_plan, cap
from ec_props import _tube

BODY_X, BODY_Y, BODY_Z0, BODY_Z1 = 0.72, 0.36, 0.48, 0.92
WHEEL_R, WHEEL_Y = 0.42, 0.47
WHEEL_X = -0.2


def _on_axle(y, x=WHEEL_X):
    """Lathes turn about z; a wheel about y, at a side of the cart."""
    return lambda x_, y_, z_: (x + x_, y - z_, WHEEL_R + y_)      # a quarter turn: swapping y and z alone would be a mirror, and turn the wheel inside out


def _wheel(mb, side, q):
    mb.push(_on_axle(side * WHEEL_Y))
    n = 20 if q >= 1 else 10
    # The rim, the tyre, the hub: z here runs along the axle.
    lathe(mb, P("EC_Verde").to(WHEEL_R - 0.07, -0.035).to(WHEEL_R - 0.015, -0.035).brk().m("EC_Deep").to(WHEEL_R, -0.03).to(WHEEL_R, 0.03).brk().m("EC_Verde").to(WHEEL_R - 0.015, 0.035).to(WHEEL_R - 0.07, 0.035).to(WHEEL_R - 0.07, -0.035), n, 0.0, 0.0, 0.0)
    lathe(mb, P("EC_Gold").to(0.0, -0.09).to(0.05, -0.08).to(0.07, -0.04).to(0.08, -0.03).to(0.08, 0.03).to(0.07, 0.04).to(0.05, 0.08).to(0.0, 0.09), 12 if q >= 1 else 6, 0.0, 0.0, 0.0)
    for i in range(10 if q >= 1 else 6):
        a = tau * i / (10 if q >= 1 else 6)
        c, s = cos(a), sin(a)
        _tube(mb, [(0.06 * c, 0.06 * s, 0.0), (0.2 * c, 0.2 * s, 0.0), ((WHEEL_R - 0.05) * c, (WHEEL_R - 0.05) * s, 0.0)], [0.017, 0.014, 0.012], "EC_Verde", sides=5 if q >= 1 else 3)
    mb.pop()


def _body(mb, q):
    x, y, z0, z1 = BODY_X, BODY_Y, BODY_Z0, BODY_Z1
    plan = rect_plan(-x, -y, x, y)
    plan_sweep(mb, plan, P("EC_Verde").to(0.0, 0.0).to(0.0, z1 - z0).brk().to(0.015, z1 - z0).to(0.015, z1 - z0 + 0.03), z0)
    cap(mb, rect_plan(-x - 0.015, -y - 0.015, x + 0.015, y + 0.015), z1 + 0.03, "EC_Verde")
    mb.face([mb.v(-x, y, z0), mb.v(x, y, z0), mb.v(x, -y, z0), mb.v(-x, -y, z0)], "EC_Deep")
    # Planks: dark lines; a brass band top and bottom; brass at the corners; on the front a gold cartouche round a gem.
    for ny, half in ((-1.0, x), (1.0, x)):
        mb.push(wall(0.0, ny * y, z0, 0.0, ny))
        for v in (0.14, 0.28):
            wbox(mb, -half, half, v - 0.005, v + 0.005, 0.0, 0.004, "EC_Deep", bottom=False)
        for a, b in ((-half - 0.012, -half + 0.09), (half - 0.09, half + 0.012)):
            wbox(mb, a, b, -0.01, z1 - z0 + 0.03, 0.0, 0.016, "EC_Gold", bottom=False, chamfer=0.005)
        # Clear of the wheel: on either face that's the handle's end.
        cu = -ny * 0.38
        gem(mb, cu, (z1 - z0) / 2, 0.075, 0.11, proud=0.05, rim=0.02)
        for s_ in (-1, 1):
            pts = [(cu + s_ * (0.09 + 0.16 * t), (z1 - z0) / 2 + 0.05 * sin(t * pi * 1.6)) for t in [i / 6 for i in range(7)]]
            ribbon(mb, pts, 0.028, 0.012)
        mb.pop()
    for ny, half in ((-1.0, y), (1.0, y)):
        mb.push(wall(ny * x, 0.0, z0, ny, 0.0))
        for v in (0.14, 0.28):
            wbox(mb, -half, half, v - 0.005, v + 0.005, 0.0, 0.004, "EC_Deep", bottom=False)
        mb.pop()
    # The axle, a skirt under the body, a rest at the handle end.
    _tube(mb, [(WHEEL_X, -WHEEL_Y, WHEEL_R), (WHEEL_X, 0.0, WHEEL_R), (WHEEL_X, WHEEL_Y, WHEEL_R)], [0.022] * 3, "EC_Deep", sides=6)
    lathe(mb, P("EC_Verde").to(0.0, 0.0).to(0.05, 0.02).to(0.035, 0.1).to(0.03, 0.48), 6, x - 0.12, 0.0, 0.0)


def _handles(mb, q):
    for s_ in (-1, 1):
        y = s_ * 0.22
        path = [(BODY_X - 0.05, y, BODY_Z0 + 0.1), (BODY_X + 0.18, y, BODY_Z0 + 0.14), (BODY_X + 0.38, y, BODY_Z0 + 0.28), (BODY_X + 0.56, y, BODY_Z0 + 0.34)]
        _tube(mb, path, [0.024] * 4, "EC_Verde", sides=6)
        lathe(mb, P("EC_Gold").to(0.0, -0.035).to(0.03, -0.028).to(0.036, 0.0).to(0.03, 0.028).to(0.0, 0.035), 8, path[-1][0] + 0.01, y, path[-1][2])


def _canopy(mb, q, stripes=8):
    """Four turned posts, a roof of stripes curved a little, a scalloped edge all round both ways, tassels at the posts."""
    px, py, eave, ridge = BODY_X - 0.03, BODY_Y - 0.01, 1.88, 2.14
    for sx in (-1, 1):
        for sy in (-1, 1):
            prof = (P("EC_Gold").to(0.024, BODY_Z1 + 0.02).to(0.03, BODY_Z1 + 0.06).brk().m("EC_Verde").to(0.018, BODY_Z1 + 0.1).to(0.018, 1.25).brk().m("EC_Gold").to(0.028, 1.29).to(0.018, 1.33).brk()
                    .m("EC_Verde").to(0.018, eave - 0.08).brk().m("EC_Gold").to(0.026, eave - 0.05).to(0.026, eave - 0.02).to(0.018, eave))
            lathe(mb, prof, 8 if q >= 1 else 4, sx * px, sy * py, 0.0)
            lathe(mb, P("EC_Gold").to(0.0, eave - 0.01).to(0.028, eave + 0.015).to(0.034, eave + 0.04).to(0.028, eave + 0.065).to(0.0, eave + 0.09), 8, sx * (px + 0.05), sy * (py + 0.08), 0.0)

    def rise(t):
        # From the eave (t = 0) to the ridge (t = 1): a little hollow, as cloth hangs.
        return eave + (ridge - eave) * t ** 1.3

    ex, ey = px + 0.05, py + 0.08
    cols = 6 if q >= 1 else 3
    for s_ in (-1, 1):
        for i in range(stripes):
            x0, x1 = -ex + 2 * ex * i / stripes, -ex + 2 * ex * (i + 1) / stripes
            mat = "EC_Jade" if i % 2 == 0 else "EC_Verde"
            for j in range(cols):
                t0, t1 = j / cols, (j + 1) / cols
                f = [mb.v(x0, s_ * ey * (1 - t0), rise(t0)), mb.v(x1, s_ * ey * (1 - t0), rise(t0)), mb.v(x1, s_ * ey * (1 - t1), rise(t1)), mb.v(x0, s_ * ey * (1 - t1), rise(t1))]
                if s_ > 0:
                    f = list(reversed(f))
                mb.face(f, mat, smooth=True)
                mb.face(list(reversed(f)), "EC_Deep", smooth=True)
            # A scallop under this stripe, seen from both sides; a gold edge.
            cx = (x0 + x1) / 2
            half = (x1 - x0) / 2
            arc = [(cx + half * cos(pi - pi * k / 6), eave - 0.1 * sin(pi * k / 6)) for k in range(7)]
            verts = [mb.v(p[0], s_ * ey, p[1]) for p in arc]
            front = list(verts)
            mb.face(front if s_ > 0 else list(reversed(front)), mat)
            mb.face(list(reversed(front)) if s_ > 0 else front, mat)
        _tube(mb, [(-ex, s_ * ey, eave), (0.0, s_ * ey, eave), (ex, s_ * ey, eave)], [0.012] * 3, "EC_Gold", sides=4)
    # The ends, gabled, in the same stripes' dark.
    for s_ in (-1, 1):
        rows = [(-ey + 2 * ey * i / 8) for i in range(9)]
        for a, b in zip(rows, rows[1:]):
            ta, tb = 1 - abs(a) / ey, 1 - abs(b) / ey
            f = [mb.v(s_ * ex, a, eave), mb.v(s_ * ex, b, eave), mb.v(s_ * ex, b, rise(tb)), mb.v(s_ * ex, a, rise(ta))]
            mb.face(f if s_ > 0 else list(reversed(f)), "EC_Verde")
            mb.face(list(reversed(f)) if s_ > 0 else f, "EC_Deep")
    _tube(mb, [(-ex, 0.0, ridge + 0.005), (0.0, 0.0, ridge + 0.005), (ex, 0.0, ridge + 0.005)], [0.016] * 3, "EC_Gold", sides=6)


def _lemonade(mb, q):
    top = BODY_Z1 + 0.03
    # A big jar: a heavy crystal shell over the lemonade's green; brass stand, lid, tap.
    cx, cy = 0.0, -0.02
    lathe(mb, P("EC_Gold").to(0.0, top).to(0.2, top).to(0.2, top + 0.03).to(0.15, top + 0.05).to(0.15, top + 0.06), 14, cx, cy, 0.0)
    jar = (P("EC_Crystal").to(0.14, top + 0.06).curve(lambda t: (0.14 + 0.1 * sin(t * pi / 2), top + 0.06 + 0.12 * t), 4).curve(lambda t: (0.24 + 0.012 * sin(t * pi), top + 0.18 + 0.14 * t), 3)
           .curve(lambda t: (0.24 - 0.09 * t * t, top + 0.32 + 0.1 * t), 4))
    lathe(mb, jar, 16 if q >= 1 else 8, cx, cy, 0.0)
    lathe(mb, P("EC_Gold").to(0.16, top + 0.42).to(0.17, top + 0.44).to(0.13, top + 0.48).to(0.03, top + 0.5).to(0.03, top + 0.52).to(0.042, top + 0.55).to(0.03, top + 0.58).to(0.0, top + 0.59), 14, cx, cy, 0.0)
    _tube(mb, [(cx, cy - 0.23, top + 0.13), (cx, cy - 0.3, top + 0.13), (cx, cy - 0.32, top + 0.09)], [0.012] * 3, "EC_Gold", sides=6)
    # Glasses, on a tray in front.
    for gx, gy in ((0.34, -0.17), (0.46, -0.13), (0.38, -0.03), (0.5, 0.0)):
        lathe(mb, P("EC_Crystal").to(0.0, top).to(0.034, top).to(0.04, top + 0.11).to(0.03, top + 0.11).to(0.0, top + 0.03), 8, gx, gy, 0.0)
    # A crate of lemons, leaves on them.
    bx0, bx1, by0, by1 = -0.6, -0.27, -0.2, 0.15
    plan_sweep(mb, rect_plan(bx0, by0, bx1, by1), P("EC_Verde").to(0.0, 0.0).to(0.0, 0.1), top)
    cap(mb, rect_plan(bx0, by0, bx1, by1), top + 0.1, "EC_Deep")
    for i, (lx, ly) in enumerate(((-0.52, -0.1), (-0.42, -0.04), (-0.34, -0.12), (-0.5, 0.04), (-0.37, 0.07), (-0.44, -0.12))):
        r = 0.055
        lathe(mb, P("EC_Emerald").to(0.0, top + 0.08).to(r * 0.7, top + 0.1).to(r, top + 0.14).to(r * 0.7, top + 0.18).to(0.0, top + 0.2), 7, lx, ly, 0.0)


def _popcorn(mb, q):
    top = BODY_Z1 + 0.03
    # A gold tray heaped with green popcorn; paper cones ready in a rack.
    x0, x1, y0, y1 = -0.34, 0.5, -0.27, 0.27
    plan_sweep(mb, rect_plan(x0, y0, x1, y1), P("EC_Gold").to(0.0, 0.0).to(0.015, 0.1).to(0.03, 0.11).to(0.0, 0.12), top)
    cap(mb, rect_plan(x0, y0, x1, y1), top + 0.1, "EC_Deep")
    cx, cy = (x0 + x1) / 2, 0.0
    count = 80 if q >= 1 else 20
    for i in range(count):
        a = i * 2.399963
        t = (i + 0.5) / count
        r = t ** 0.5
        lx, ly = cx + r * cos(a) * 0.38, cy + r * sin(a) * 0.23
        z = top + 0.1 + 0.26 * (1 - t) ** 0.8 + 0.02 * ((i * 7) % 3 - 1)
        s = 0.027 + (i % 3) * 0.006
        mat = "EC_Jade" if i % 4 == 0 else "EC_Leaf"
        lathe(mb, P(mat).to(0.0, z - s).to(s * 0.8, z - s * 0.4).to(s, z + s * 0.2).to(s * 0.5, z + s * 0.8).to(0.0, z + s), 5, lx, ly, 0.0)
    for gx in (-0.58, -0.47):
        for gy in (-0.14, -0.03, 0.08):
            lathe(mb, P("EC_Trim").to(0.0, top).to(0.05, top + 0.2).to(0.042, top + 0.2).to(0.0, top + 0.03), 8, gx, gy, 0.0)


def _hats(mb, q):
    top = BODY_Z1 + 0.03

    def hat(cx, cy, z, tall=0.13, brim=0.15, crown=0.08, band="EC_Gold"):
        lathe(mb, (P("EC_Verde").to(0.0, z).to(brim, z).to(brim, z + 0.012).brk().to(crown + 0.005, z + 0.018).brk().m(band).to(crown + 0.002, z + 0.022).to(crown, z + 0.05).brk().m("EC_Verde").to(crown * 0.9, z + tall).to(crown * 0.5, z + tall + 0.012).to(0.0, z + tall + 0.012)),
              14 if q >= 1 else 7, cx, cy, 0.0)

    # A stand of two shelves, hats on them; two on poles at the ends.
    plan_sweep(mb, rect_plan(-0.58, -0.28, 0.58, 0.28), P("EC_Verde").to(0.0, 0.0).to(0.0, 0.05), top)
    cap(mb, rect_plan(-0.58, -0.28, 0.58, 0.28), top + 0.05, "EC_Gold")
    plan_sweep(mb, rect_plan(-0.46, -0.03, 0.46, 0.25), P("EC_Verde").to(0.0, 0.0).to(0.0, 0.3), top + 0.05)
    cap(mb, rect_plan(-0.46, -0.03, 0.46, 0.25), top + 0.35, "EC_Gold")
    for gx in (-0.42, -0.14, 0.14, 0.42):
        hat(gx, -0.15, top + 0.05, tall=0.1 + (abs(gx) > 0.3) * 0.04, band="EC_Gold" if gx < 0 else "EC_Emerald")
    for gx in (-0.3, 0.0, 0.3):
        hat(gx, 0.11, top + 0.35, tall=0.15, brim=0.13, crown=0.07, band="EC_Emerald" if gx == 0.0 else "EC_Gold")
    for gx in (-0.56, 0.56):
        lathe(mb, P("EC_Gold").to(0.012, top + 0.05).to(0.012, top + 0.5), 5, gx, 0.2, 0.0)
        hat(gx, 0.2, top + 0.5, tall=0.2, brim=0.12, crown=0.06)


def _sacks(mb, q):
    """What's in the handcart: sacks and a crate."""
    top = BODY_Z1 - 0.06
    for sx, sy, r, h in ((-0.42, -0.12, 0.17, 0.32), (-0.06, 0.1, 0.19, 0.36), (0.32, -0.08, 0.16, 0.3)):
        lathe(mb, P("EC_Jade").to(0.0, top).to(r * 0.8, top + 0.02).curve(lambda t: (r * (0.8 + 0.2 * sin(t * pi)), top + 0.02 + h * 0.75 * t), 4).to(r * 0.28, top + h * 0.86).to(r * 0.34, top + h).to(0.0, top + h - 0.01),
              9 if q >= 1 else 5, sx, sy, 0.0)
    plan_sweep(mb, rect_plan(0.26, 0.08, 0.6, 0.3), P("EC_Verde").to(0.0, 0.0).to(0.0, 0.22), top)
    cap(mb, rect_plan(0.26, 0.08, 0.6, 0.3), top + 0.22, "EC_Trim")


def cart(name, kind="lemonade", q=2):
    mb = MB(name)
    _body(mb, q)
    for s_ in (-1, 1):
        _wheel(mb, s_, q)
    _handles(mb, q)
    if kind == "hand":
        _sacks(mb, q)
        return mb
    _canopy(mb, q)
    {"lemonade": _lemonade, "popcorn": _popcorn, "hats": _hats}[kind](mb, q)
    return mb
