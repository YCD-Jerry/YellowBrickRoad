"""The way into the Throne Room (book XI): the short corridor behind the hall and the door in the round wall, and the three small
things that go with the story's closest moments: Oz's screen (ART-164), the Guardian's chest (ART-154) and the spectacles (ART-155).
Kit x, y = Unity x, z. Loose faces go through _toward, so nothing can be drawn inside out."""
import random
from math import pi, tau, sin, cos
from ec_kit import MB, P, lathe, wall, wbox, arch, arch_top, between, sweep, gem, ribbon, plan_sweep, cap
from ec_hall import _toward, _box, _board
from ec_palace import palace_leaf
from ec_props import _tube

FLOOR = 0.14
DOOR_W, DOOR_SPRING, DOOR_TOP = 4.0, 5.48, 7.0      # the door's opening; OzProps6.BuildPalace hangs the leaves at its edges
ROOM_FACE = 93.34                                   # the door's face in the round wall, just proud of the room's own plane
REVEAL = 0.34
HALL_END = 91.38
CORRIDOR_SPRING, CORRIDOR_TOP = 5.5, 7.4            # as the hall's back door, so the three arches line up


def throne_door(name, q=2):
    """The frame on the room's side: a round arch in cream and gold, its reveal in green, stones round it, filling the bay's hole."""
    mb = MB(name)
    half, top = 2.8, 7.36
    hole = arch(DOOR_W, 0.0, DOOR_SPRING, DOOR_TOP, "round", n=18)
    path = hole[1:] + [hole[0]]
    mb.push(wall(0.0, ROOM_FACE, FLOOR, 0.0, 1.0))
    between(mb, -half, half, arch_top(hole, floor=0.0, x0=-half, x1=half), [(-half, top), (half, top)], "EC_Jade")
    # The reveal, back to the corridor.
    for a, b in zip(path, path[1:]):
        f = [mb.v(a[0], a[1], 0.0), mb.v(b[0], b[1], 0.0), mb.v(b[0], b[1], -REVEAL), mb.v(a[0], a[1], -REVEAL)]
        mb.face(f, "EC_Verde")
    sweep(mb, path, [(0.0, 0.0), (0.0, 0.05), (0.04, 0.1), (0.17, 0.1), (0.2, 0.18), (0.3, 0.18), (0.36, 0.06), (0.46, 0.0)], "EC_Trim", closed=False, smooth=False)
    sweep(mb, path, [(0.09, 0.1), (0.09, 0.125), (0.13, 0.125), (0.13, 0.1)], "EC_Gold", closed=False, smooth=False)
    sweep(mb, path, [(0.46, 0.0), (0.46, 0.03), (0.51, 0.03), (0.51, 0.0)], "EC_Gold", closed=False, smooth=False)
    # Bases to the archivolt, cream with a gold line.
    for side in (-1, 1):
        u0, u1 = sorted((side * 1.97, side * 2.54))
        wbox(mb, u0, u1, 0.0, 0.5, 0.0, 0.24, "EC_Trim", chamfer=0.03)
        wbox(mb, u0, u1, 0.5, 0.56, 0.0, 0.27, "EC_Gold", chamfer=0.015)
    # Stones round the head, and one over each shoulder.
    if q >= 1:
        count = 13
        for i in range(count):
            th = pi * (i + 0.5) / count
            u, v = 2.62 * cos(th), DOOR_SPRING + (DOOR_TOP - DOOR_SPRING + 0.56) * sin(th)
            if v < top - 0.14:
                gem(mb, u, v, 0.07, 0.11, proud=0.05, rim=0.018)
        for side in (-1, 1):
            gem(mb, side * 2.42, 6.72, 0.16, 0.3, proud=0.08, rim=0.03)
            for v in (1.4, 2.3, 3.2, 4.1, 5.0):
                gem(mb, side * 2.64, v, 0.075, 0.13, proud=0.05, rim=0.018)
    # The keystone, in the middle of the crown.
    wbox(mb, -0.28, 0.28, DOOR_TOP - 0.02, top, 0.0, 0.22, "EC_Trim", chamfer=0.03)
    gem(mb, 0.0, DOOR_TOP + 0.17, 0.12, 0.15, w0=0.22, proud=0.05, rim=0.02)
    # The cornice over it all.
    wbox(mb, -half, half, top - 0.08, top, 0.0, 0.1, "EC_Gold", chamfer=0.02)
    mb.pop()
    return mb


def throne_leaf(name, side, q=2):
    """The palace door's own leaf, drawn to this door's height: the same hand made them."""
    return palace_leaf(name, side, q=q, kz=DOOR_TOP / 9.2)


def corridor(name, q=2):
    """Between the hall's back door and the Throne Room's: green marble, a long stone on each side, ribs over a round vault."""
    mb = MB(name)
    y0, y1 = HALL_END, ROOM_FACE - REVEAL + 0.01
    mid, half = (y0 + y1) / 2, (y1 - y0) / 2
    for sx in (-1.0, 1.0):
        mb.push(wall(sx * 2.0, mid, FLOOR, -sx, 0.0))
        wbox(mb, -half, half, 0.0, 1.05, 0.0, 0.05, "EC_Verde", bottom=False, chamfer=0.02)
        wbox(mb, -half, half, 0.0, 0.18, 0.05, 0.09, "EC_Trim", bottom=False, chamfer=0.015)
        wbox(mb, -half, half, 1.05, 1.11, 0.0, 0.08, "EC_Gold", bottom=False, chamfer=0.015)
        wbox(mb, -half, half, 1.11, CORRIDOR_SPRING, 0.0, 0.002, "EC_Jade", bottom=False)
        wbox(mb, -half, half, CORRIDOR_SPRING - 0.14, CORRIDOR_SPRING, 0.0, 0.12, "EC_Trim", chamfer=0.03)
        panel = [(-half + 0.14, 1.32), (half - 0.14, 1.32), (half - 0.14, 5.14), (-half + 0.14, 5.14)]
        sweep(mb, panel, [(-0.03, 0.0), (-0.015, 0.035), (0.015, 0.035), (0.03, 0.0)], "EC_Gold", smooth=False)
        if q >= 1:
            gem(mb, 0.0, 3.2, 0.22, 0.86, proud=0.1, rim=0.035)
            gem(mb, 0.0, 1.72, 0.09, 0.15, proud=0.05, rim=0.02)
            gem(mb, 0.0, 4.7, 0.09, 0.15, proud=0.05, rim=0.02)
        mb.pop()
    # The vault, from outline to outline; a rib at each end and one between.
    outline = [p for p in arch(4.0, 0.0, CORRIDOR_SPRING, CORRIDOR_TOP, "round", n=18)[2:]]
    outline.sort(key=lambda p: p[0])
    for a, b in zip(outline, outline[1:]):
        _toward(mb, [(a[0], y0, a[1] + FLOOR), (b[0], y0, b[1] + FLOOR), (b[0], y1, b[1] + FLOOR), (a[0], y1, a[1] + FLOOR)], "EC_Verde", (0.0, mid, FLOOR + 1.0))
    rib = [(p[0] * 0.965, CORRIDOR_SPRING + (p[1] - CORRIDOR_SPRING) * 0.955) for p in outline]
    for at in (y0 + 0.14, mid, y1 - 0.14):
        for (a, a_), (b, b_) in zip(zip(outline, rib), zip(outline[1:], rib[1:])):
            pts = ((a, a_), (b, b_))
            _toward(mb, [(a_[0], at - 0.09, a_[1] + FLOOR), (b_[0], at - 0.09, b_[1] + FLOOR), (b_[0], at + 0.09, b_[1] + FLOOR), (a_[0], at + 0.09, a_[1] + FLOOR)], "EC_Trim", (0.0, at, FLOOR + 1.0))
            for s in (-0.09, 0.09):
                _toward(mb, [(a[0], at + s, a[1] + FLOOR), (b[0], at + s, b[1] + FLOOR), (b_[0], at + s, b_[1] + FLOOR), (a_[0], at + s, a_[1] + FLOOR)], "EC_Trim", (0.0, at + s * 8.0, FLOOR + 1.0))
    # The wall over the door at the far end: the vault is 0.4 m higher than the door's head, and without this that was a slot looking straight into the Throne Room (N-145).
    door = arch(DOOR_W, 0.0, DOOR_SPRING, DOOR_TOP, "round", n=18)
    mb.push(wall(0.0, y1 - 0.015, FLOOR, 0.0, -1.0))
    between(mb, -2.0, 2.0, arch_top(door), outline, "EC_Verde")
    sweep(mb, door[2:], [(0.0, 0.0), (0.0, 0.03), (0.035, 0.05), (0.07, 0.0)], "EC_Gold", closed=False, smooth=False)
    gem(mb, 0.0, DOOR_TOP + 0.16, 0.075, 0.09, proud=0.04, rim=0.016)
    mb.pop()
    # The floor: green, gold lines down it, a gold sill at each end.
    z = FLOOR + 0.008
    _toward(mb, [(-2.0, y0, z), (2.0, y0, z), (2.0, y1, z), (-2.0, y1, z)], "EC_Inlay", (0.0, mid, z + 5.0))
    for x0, x1 in ((-1.7, -1.62), (1.62, 1.7)):
        _toward(mb, [(x0, y0, z + 0.006), (x1, y0, z + 0.006), (x1, y1, z + 0.006), (x0, y1, z + 0.006)], "EC_Gold", (x0, mid, z + 5.0))
    for ya, yb in ((y0, y0 + 0.1), (y1 - 0.1, y1)):
        _toward(mb, [(-2.0, ya, z + 0.006), (2.0, ya, z + 0.006), (2.0, yb, z + 0.006), (-2.0, yb, z + 0.006)], "EC_Gold", (0.0, ya, z + 5.0))
    return mb


# ---------------------------------------------------------------- Oz's screen (ART-164): three leaves, green with gold edges.

def _crown(u, half, shoulder, apex):
    """An ogee: the leaf's top, from its shoulder at the edge up to its point in the middle."""
    s = min(abs(u) / half, 1.0)
    return shoulder + (apex - shoulder) * (0.5 + 0.5 * cos(pi * s)) ** 0.85


def _screen_face(mb, half, shoulder, apex, q):
    foot = 0.11
    mb.push(lambda u, v, w: (u, v, w + 0.018))
    _screen_face_drawn(mb, half, shoulder, apex, q, foot)
    mb.pop()


def _screen_face_drawn(mb, half, shoulder, apex, q, foot):
    t = 0.0
    tops = [(half * (i / 16 - 1) * 2 + half, 0.0) for i in range(17)]
    line = [(u, _crown(u, half, shoulder, apex)) for u, _ in tops]
    between(mb, -half, half, [(-half, foot), (half, foot)], line, "EC_Verde")
    # The gold frame round the field, an inset one, and the head's stone.
    rim = [(-half, foot), (half, foot)] + list(reversed(line))
    rim = [(p[0], p[1]) for p in rim]
    inset = []
    for u, v in rim:
        inset.append((u * (1 - 0.1 / half), foot + 0.05 + (v - foot - 0.05) * (1 - 0.1 / (apex - foot)) if v > foot + 0.01 else foot + 0.05))
    # Its outer step rises straight off the field: flat, it lay in the field's own plane and fought it all the way round.
    sweep(mb, rim, [(-0.05, 0.0), (-0.042, 0.005), (0.0, 0.009), (0.012, 0.0)], "EC_Gold", smooth=False)
    if q < 1:
        return
    # The arch of gold, standing on the band across the foot, its head meeting at the stone.
    band = foot + 0.3
    head = shoulder - 0.28
    tip = head + 0.32
    arch_pts = []
    w = half - 0.1
    for i in range(10):
        th = pi / 2 * i / 9
        arch_pts.append((w * (1 - sin(th) ** 1.5) * -1.0 if False else -w * cos(th) ** 0.8, head - 0.55 + 0.55 * sin(th) ** 1.2 + (tip - head) * max(0.0, (th / (pi / 2)) ** 4)))
    ribbon(mb, [(-w, band + 0.02)] + arch_pts, 0.035, 0.012, w0=t, taper=False)
    ribbon(mb, [(w, band + 0.02)] + [(-p[0], p[1]) for p in arch_pts], 0.035, 0.012, w0=t, taper=False)
    # The lines down the leaf, and the studs on the middle one.
    spacing = w * 0.5
    for u in (-spacing, 0.0, spacing):
        v_top = (tip - 0.42) if u == 0.0 else head - 0.15
        ribbon(mb, [(u, band + 0.06), (u, v_top)], 0.022, 0.01, w0=t, taper=False)
    # The side leaves are shorter: the second stone keeps clear of the first.
    for v, r in ((band + 0.34, 0.1), (max(band + 0.57, head - 0.72), 0.09), (head - 0.42, 0.11)):
        gem(mb, 0.0, v, r * 0.34, r, w0=t, proud=0.03, rim=0.01)
    gem(mb, 0.0, tip - 0.14, 0.11, 0.22, w0=t, proud=0.05, rim=0.02)
    # The band and its little fans.
    ribbon(mb, [(-w, band), (-w * 0.5, band - 0.05), (0.0, band - 0.07), (w * 0.5, band - 0.05), (w, band)], 0.045, 0.014, w0=t, taper=False)
    for cu in (-w * 0.5, w * 0.5):
        fan = [(cu + w * 0.5 * cos(th), foot + 0.04 + (band - foot - 0.1) * sin(th)) for th in [pi * i / 8 for i in range(9)]]
        ribbon(mb, fan, 0.022, 0.01, w0=t, taper=False)


def _post(mb, x, y, h, q):
    r = 0.042
    p = (P("EC_Gold").to(r * 1.8, 0.0).to(r * 1.8, 0.14).brk().to(r * 1.25, 0.17).to(r, 0.2).brk().to(r, h).brk().to(r * 1.5, h + 0.02).to(r * 1.5, h + 0.06).brk().to(r * 1.1, h + 0.08)
         .to(r * 1.7, h + 0.13).to(0.0, h + 0.26))
    lathe(mb, p, 4 if q < 1 else 8, x, y, 0.0, th0=pi / 4)


def screen(name, q=2):
    """Oz's screen, 3 m across and tall enough to hide a man. Origin on the floor at its middle; its face to -y. Drawn on both sides: Toto knocks it over in chapter XV and shows its back."""
    mb = MB(name)
    bend = 0.35
    mid = 0.58
    side = 0.98
    tips = (mid + side * cos(bend), -side * sin(bend))
    leaves = (
        (0.0, 0.0, 0.0, -1.0, mid, 2.06, 2.56),
        ((mid + tips[0]) / 2, tips[1] / 2, -sin(bend), -cos(bend), side / 2, 1.9, 2.3),
        (-(mid + tips[0]) / 2, tips[1] / 2, sin(bend), -cos(bend), side / 2, 1.9, 2.3),
    )
    for ox, oy, nx, ny, half, shoulder, apex in leaves:
        half_in = half - 0.04
        mb.push(wall(ox, oy, 0.0, nx, ny))
        _screen_face(mb, half_in, shoulder, apex, q)
        mb.push(lambda u, v, w: (-u, v, -w))
        _screen_face(mb, half_in, shoulder, apex, q)
        mb.pop()
        # The field's top edge and foot, between its faces.
        t = 0.018
        line = [(-half_in + 2 * half_in * i / 16, 0.0) for i in range(17)]
        line = [(u, _crown(u, half_in, shoulder, apex)) for u, _ in line]
        for a, b in zip(line, line[1:]):
            _toward(mb, [(a[0], a[1], t), (b[0], b[1], t), (b[0], b[1], -t), (a[0], a[1], -t)], "EC_Gold", (a[0], a[1] + 5.0, 0.0))
        _toward(mb, [(-half_in, 0.11, t), (half_in, 0.11, t), (half_in, 0.11, -t), (-half_in, 0.11, -t)], "EC_Gold", (0.0, -5.0, 0.0))
        # The hinges on the posts.
        # One leaf's above the other's on the post they share, as a real hinge goes.
        for v in ((0.46, 1.62) if ox == 0.0 else (0.63, 1.79)):
            for u in (-half, half):
                # Each face's own, on its field: they used to meet in the leaf's middle and fight on all their sides.
                wbox(mb, u - 0.05, u + 0.05, v, v + 0.16, t, t + 0.03, "EC_Gold", chamfer=0.008)
                mb.push(lambda u_, v_, w_: (-u_, v_, -w_))
                wbox(mb, -u - 0.05, -u + 0.05, v, v + 0.16, t, t + 0.03, "EC_Gold", chamfer=0.008)
                mb.pop()
        mb.pop()
    for x, y, h in ((mid, 0.0, 2.08), (-mid, 0.0, 2.08), (tips[0], tips[1], 1.98), (-tips[0], tips[1], 1.98)):
        _post(mb, x, y, h, q)
    return mb


# ---------------------------------------------------------------- The mat inside the palace door.

def doormat(name, q=2):
    """On the hall's carpet, just inside the door: a thick pile with a gold band and a fringe at each short end. Its origin on the carpet, at its middle."""
    mb = MB(name)
    hx, hy, h = 1.2, 0.6, 0.028
    # Darker than the carpet it lies on, or it can't be told from it.
    _box(mb, -hx, hx, -hy, hy, 0.0, h, "EC_Inlay", bottom=False)
    for x0, x1, y0, y1 in ((-hx + 0.05, hx - 0.05, -hy + 0.05, -hy + 0.1), (-hx + 0.05, hx - 0.05, hy - 0.1, hy - 0.05), (-hx + 0.05, -hx + 0.1, -hy + 0.1, hy - 0.1), (hx - 0.1, hx - 0.05, -hy + 0.1, hy - 0.1)):
        _box(mb, x0, x1, y0, y1, h, h + 0.004, "EC_Gold", bottom=False)
    # Three lozenges down its middle, the middle one the largest.
    for cx, r in ((-0.62, 0.17), (0.0, 0.27), (0.62, 0.17)):
        ring = [(cx + r, 0.0), (cx, r), (cx - r, 0.0), (cx, -r)]
        inner = [(cx + r * 0.72, 0.0), (cx, r * 0.72), (cx - r * 0.72, 0.0), (cx, -r * 0.72)]
        for i in range(4):
            j = (i + 1) % 4
            _toward(mb, [(*ring[i], h + 0.004), (*ring[j], h + 0.004), (*inner[j], h + 0.004), (*inner[i], h + 0.004)], "EC_Gold", (cx, 0.0, 5.0))
        _toward(mb, [(cx + r * 0.3, 0.0, h + 0.004), (cx, r * 0.3, h + 0.004), (cx - r * 0.3, 0.0, h + 0.004), (cx, -r * 0.3, h + 0.004)], "EC_Emerald", (cx, 0.0, 5.0))
    # The fringe: cords spread a little as they lie.
    rng = random.Random(154)
    count = 40
    for side in (-1, 1):
        for i in range(count):
            y = -hy + 0.012 + (2 * hy - 0.024) * i / (count - 1)
            reach = 0.075 + rng.uniform(-0.012, 0.012)
            drift = rng.uniform(-0.012, 0.012)
            _toward(mb, [(side * hx, y - 0.007, 0.012), (side * hx, y + 0.007, 0.012), (side * (hx + reach), y + drift + 0.004, 0.004), (side * (hx + reach), y + drift - 0.004, 0.004)], "EC_Trim", (side * hx, y, 5.0))
    return mb


# ---------------------------------------------------------------- The Guardian's chest (ART-154) and what is in it.

def _pair(mb, x, y, z, yaw, tilt, r, q):
    """A pair of spectacles lying on the heap: two stones in gold rims, a bridge; tilted as it fell."""
    cy, sy = cos(yaw), sin(yaw)
    ct, st = cos(tilt), sin(tilt)

    def place(u, v, h):
        # Tilted about its own long axis, then turned, then set down.
        vv, hh = v * ct - h * st, v * st + h * ct
        return (x + u * cy - vv * sy, y + u * sy + vv * cy, z + hh)

    gap = r * 1.22
    sides = 8 if q < 2 else 12
    up = place(0.0, 0.0, 10.0)
    for cu in (-gap, gap):
        ring0 = [(cu + r * cos(tau * i / sides), r * sin(tau * i / sides)) for i in range(sides)]
        ring1 = [(cu + r * 0.84 * cos(tau * i / sides), r * 0.84 * sin(tau * i / sides)) for i in range(sides)]
        table = [(cu + r * 0.5 * cos(tau * i / sides), r * 0.5 * sin(tau * i / sides)) for i in range(sides)]
        for i in range(sides):
            j = (i + 1) % sides
            _toward(mb, [place(*ring0[i], r * 0.05), place(*ring0[j], r * 0.05), place(*ring1[j], r * 0.05), place(*ring1[i], r * 0.05)], "EC_Gold", up)
            _toward(mb, [place(*ring0[i], -r * 0.05), place(*ring0[j], -r * 0.05), place(*ring0[j], r * 0.05), place(*ring0[i], r * 0.05)], "EC_Gold", place(cu + (ring0[i][0] - cu) * 3, ring0[i][1] * 3, 0.0))
            _toward(mb, [place(*ring1[i], r * 0.03), place(*ring1[j], r * 0.03), place(*table[j], r * 0.1), place(*table[i], r * 0.1)], "EC_Emerald", up)
        _toward(mb, [place(*p, r * 0.1) for p in table], "EC_Emerald", up)
    # The bridge.
    bw = gap - r * 0.95
    _tube(mb, [place(-bw, 0.0, r * 0.04), place(-bw * 0.4, r * 0.16, r * 0.08), place(bw * 0.4, r * 0.16, r * 0.08), place(bw, 0.0, r * 0.04)], [r * 0.05] * 4, "EC_Gold", sides=4)
    # The band that goes round the head, lying back in the pair's own plane, and on the bigger ones the little padlock that closes it.
    if r > 0.028:
        reach = gap + r
        loop = [place(reach * cos(pi * k / 10), r * 0.1 + r * 1.5 * sin(pi * k / 10), 0.0) for k in range(11)]
        _tube(mb, loop, [max(r * 0.035, 0.0013)] * 11, "EC_Gold", sides=3)
    if r > 0.04 and q >= 2:
        lx, ly = gap + r * 1.02, -r * 0.22
        c = place(lx, ly, r * 0.1)
        b = r * 0.2
        mb.push(lambda x_, y_, z_: (c[0] + x_, c[1] + y_, c[2] + z_))
        _box(mb, -b, b, -b * 0.8, b * 0.8, 0.0, b * 0.7, "EC_Gold")
        mb.pop()


def _rivet(mb, u, v, w, r=0.016):
    mb.push(lambda x_, y_, z_: (u + x_, v + y_, w + z_))
    lathe(mb, P("EC_Gold").to(r, 0.0).to(r * 0.8, r * 0.42).to(r * 0.4, r * 0.66).to(0.0, r * 0.72), 8)
    mb.pop()


def _planks(mb, half, H, wall_t):
    """A side of the chest, seen from outside: three boards with a groove between, in wall space."""
    n = 3
    for i in range(n):
        v0, v1 = H * i / n, H * (i + 1) / n
        wbox(mb, -half, half, v0 + 0.001, v1 - 0.001, -wall_t + 0.012, 0.0, "EC_Wood", chamfer=0.006)
    wbox(mb, -half + 0.002, half - 0.002, 0.0, H - 0.006, -wall_t, -wall_t + 0.012, "EC_Deep", bottom=False)


def _corner(mb, half, H, q, wrap):
    """A gold corner on a side, in wall space: a strap up the edge, wider at top and foot like a bracket, with rivets. wrap +1 or -1: which end."""
    e = wrap * half
    w = lambda d: sorted((e, e - wrap * d))
    strap = 0.012
    u0, u1 = w(0.075)
    wbox(mb, u0, u1, 0.0, H, 0.0, strap, "EC_Gold", chamfer=0.004)
    for v0, v1 in ((0.0, 0.1), (H - 0.1, H)):
        u0, u1 = w(0.125)
        wbox(mb, u0, u1, v0, v1, 0.0, strap, "EC_Gold", chamfer=0.004)
    if q >= 1:
        for v in (0.05, 0.19, H * 0.5, H - 0.19, H - 0.05):
            _rivet(mb, e - wrap * 0.04, v, strap)
        for v in (0.05, H - 0.05):
            _rivet(mb, e - wrap * 0.095, v, strap, 0.013)


def spectacle_chest(name, q=2):
    """1.2 x 0.8 x 0.7, open, heaped with spectacles of every size (book XI). Origin on the floor at its middle; its front, with the lock, to -y; the lid hinged at the back and laid open past
    upright. The old box keeps the collider."""
    mb = MB(name)
    X, Y, H, wall_t = 0.6, 0.4, 0.7, 0.05
    # The walls, three boards each outside, and plain inside above the heap.
    for ox, oy, nx, ny, half in ((0.0, -Y, 0.0, -1.0, X), (0.0, Y, 0.0, 1.0, X), (-X, 0.0, -1.0, 0.0, Y), (X, 0.0, 1.0, 0.0, Y)):
        mb.push(wall(ox, oy, 0.0, nx, ny))
        _planks(mb, half, H, wall_t)
        _corner(mb, half, H, q, 1)
        _corner(mb, half, H, q, -1)
        mb.pop()
    t = wall_t
    for x0, x1, y0, y1 in ((-X, X, -Y, -Y + t), (-X, X, Y - t, Y), (-X, -X + t, -Y + t, Y - t), (X - t, X, -Y + t, Y - t)):
        _toward(mb, [(x0, y0, H), (x1, y0, H), (x1, y1, H), (x0, y1, H)], "EC_Wood", ((x0 + x1) / 2, (y0 + y1) / 2, H + 3.0))
    inner_x, inner_y = X - t, Y - t
    for a, b, at in (((-inner_x, -inner_y), (inner_x, -inner_y), (0.0, 3.0)), ((-inner_x, inner_y), (inner_x, inner_y), (0.0, -3.0)), ((-inner_x, -inner_y), (-inner_x, inner_y), (3.0, 0.0)), ((inner_x, -inner_y), (inner_x, inner_y), (-3.0, 0.0))):
        _toward(mb, [(a[0], a[1], 0.3), (b[0], b[1], 0.3), (b[0], b[1], H), (a[0], a[1], H)], "EC_Wood", (at[0], at[1], H / 2))
    # The lock: a shaped plate, a keyhole, a hasp over the rim.
    mb.push(wall(0.0, -Y, 0.0, 0.0, -1.0))
    plate = [(-0.04, H - 0.31), (0.04, H - 0.31), (0.075, H - 0.27), (0.04, H - 0.23), (0.1, H - 0.2), (0.1, H - 0.11), (0.05, H - 0.09), (0.05, H), (-0.05, H), (-0.05, H - 0.09), (-0.1, H - 0.11), (-0.1, H - 0.2), (-0.04, H - 0.23), (-0.075, H - 0.27)]
    mb.face([mb.v(u, v, 0.016) for u, v in plate], "EC_Gold")
    sweep(mb, plate, [(0.0, 0.016), (0.008, 0.0)], "EC_Gold", smooth=False)
    hole = [(0.012 * cos(tau * i / 10), H - 0.15 + 0.012 * sin(tau * i / 10)) for i in range(10)]
    mb.face([mb.v(u, v, 0.0165) for u, v in hole], "EC_Deep")
    mb.face([mb.v(-0.006, H - 0.2, 0.0165), mb.v(0.006, H - 0.2, 0.0165), mb.v(0.011, H - 0.155, 0.0165), mb.v(-0.011, H - 0.155, 0.0165)], "EC_Deep")
    for u, v in ((-0.075, H - 0.155), (0.075, H - 0.155), (0.0, H - 0.27), (0.0, H - 0.05)):
        _rivet(mb, u, v, 0.016, 0.012)
    mb.pop()
    # The handles: a plate on each end and a bail hanging from it.
    for sx in (-1, 1):
        mb.push(wall(sx * X, 0.0, 0.0, float(sx), 0.0))
        for u in (-0.14, 0.14):
            wbox(mb, u - 0.03, u + 0.03, H * 0.56, H * 0.7, 0.0, 0.012, "EC_Gold", chamfer=0.004)
        mb.pop()
        px = sx * (X + 0.022)
        path = [(px, -0.14, H * 0.63), (px + sx * 0.012, -0.14, H * 0.57), (px + sx * 0.03, -0.1, H * 0.46), (px + sx * 0.03, 0.1, H * 0.46), (px + sx * 0.012, 0.14, H * 0.57), (px, 0.14, H * 0.63)]
        _tube(mb, path, [0.011] * len(path), "EC_Gold", sides=8)
    # The heap, to the brim and over: a dark mound under them, then layer on layer.
    def height(x_, y_):
        s_ = max(abs(x_) / inner_x, abs(y_) / inner_y)
        return H * 0.92 + 0.15 * (1 - s_ ** 3)
    rows = 10
    for i in range(rows):
        for j in range(rows):
            a0, a1, b0, b1 = -1 + 2 * i / rows, -1 + 2 * (i + 1) / rows, -1 + 2 * j / rows, -1 + 2 * (j + 1) / rows
            pts = [(a * inner_x, b * inner_y) for a, b in ((a0, b0), (a1, b0), (a1, b1), (a0, b1))]
            _toward(mb, [(x_, y_, height(x_, y_)) for x_, y_ in pts], "EC_Inlay", (0.0, 0.0, 9.0), smooth=True)
    rng = random.Random(29)
    # Small ones along the walls, where the heap meets the wood.
    if q >= 2:
        for k in range(190):
            r = rng.uniform(0.018, 0.03)
            along = rng.uniform(-1.0, 1.0)
            edge = rng.uniform(0.74, 0.96) * rng.choice((-1.0, 1.0))
            x_, y_ = (along * (inner_x - r * 2.4), edge * (inner_y - r * 1.2)) if rng.random() < 0.6 else (edge * (inner_x - r * 2.4), along * (inner_y - r * 1.2))
            tilt = rng.uniform(-0.3, 0.3)
            _pair(mb, x_, y_, height(x_, y_) + 0.006 + r * abs(sin(tilt)), rng.uniform(-1.2, 1.2), tilt, r, q)
    # Small ones first, underneath; the big ones lie on top.
    layers = ((300, 0.02, 0.034, 0.006), (120, 0.03, 0.048, 0.02), (34, 0.046, 0.066, 0.034), (9, 0.07, 0.092, 0.048)) if q >= 2 else ((30, 0.03, 0.05, 0.01), (6, 0.06, 0.09, 0.04))
    for count, r0, r1, lift in layers:
        for k in range(count):
            r = rng.uniform(r0, r1)
            w_pair = r * 2.3
            yaw = rng.uniform(-0.9, 0.9)
            reach_x = inner_x - abs(cos(yaw)) * w_pair - r * 0.5
            reach_y = inner_y - abs(sin(yaw)) * w_pair - r * 0.9
            x_ = rng.uniform(-reach_x, reach_x)
            y_ = rng.uniform(-reach_y, reach_y)
            tilt = rng.uniform(-0.42, 0.42)
            z_ = height(x_, y_) + lift + r * abs(sin(tilt)) + 0.004
            _pair(mb, x_, y_, z_, yaw, tilt, r, q)
    # The lid, open: a curved plank top over two ends, hinged at the back edge.
    A = 1.9
    ca, sa = cos(A), sin(A)

    def lid(x, s, h):
        """s runs from the hinge forward over the closed chest; h up off it."""
        return (x, Y - s * ca + h * sa, H + s * sa + h * ca)

    span = 2 * Y
    rise = 0.14
    steps = 10
    arc = [(span * i / steps, rise * sin(pi * i / steps) ** 0.8) for i in range(steps + 1)]
    behind = lid(0.0, span / 2, 3.0)
    inside = lid(0.0, span / 2, -3.0)
    for (s0, h0), (s1, h1) in zip(arc, arc[1:]):
        _toward(mb, [lid(-X, s0, h0 + 0.02), lid(X, s0, h0 + 0.02), lid(X, s1, h1 + 0.02), lid(-X, s1, h1 + 0.02)], "EC_Wood", behind, smooth=True)
    # Its inside, a little in from the edges.
    t = 0.05
    _toward(mb, [lid(-X + t, t, 0.02), lid(X - t, t, 0.02), lid(X - t, span - t, 0.02), lid(-X + t, span - t, 0.02)], "EC_Wood", inside)
    # Its ends and its lips.
    for sx in (-1, 1):
        fan = [lid(sx * X, s, h + 0.02) for s, h in arc]
        low = [lid(sx * X, s, 0.0) for s, _ in arc]
        for i in range(steps):
            _toward(mb, [low[i], low[i + 1], fan[i + 1], fan[i]], "EC_Wood", (sx * 9.0, low[i][1], low[i][2]))
        # Inside the end.
        ix = sx * (X - t)
        fan_in = [lid(ix, s, 0.02) for s, h in arc]
        low_in = [lid(ix, s, 0.0) for s, _ in arc]
        for i in range(steps):
            _toward(mb, [low_in[i], low_in[i + 1], fan_in[i + 1], fan_in[i]], "EC_Wood", (-sx * 9.0, low_in[i][1], low_in[i][2]))
        _toward(mb, [lid(sx * X, 0.0, 0.0), lid(sx * X, span, 0.0), lid(ix, span, 0.0), lid(ix, 0.0, 0.0)], "EC_Wood", inside)
        # The gold corner straps, over the curve.
        for s_c in (0.09, span - 0.09):
            _toward(mb, [lid(sx * (X + 0.003), s_c - 0.08, 0.0), lid(sx * (X + 0.003), s_c + 0.08, 0.0), lid(sx * (X + 0.003), s_c + 0.08, rise * 0.6), lid(sx * (X + 0.003), s_c - 0.08, rise * 0.6)], "EC_Gold", (sx * 9.0, 0.0, 0.0))
    # The lips along the back and the front, and the plate that meets the lock.
    _toward(mb, [lid(-X, 0.0, 0.0), lid(X, 0.0, 0.0), lid(X, t, 0.0), lid(-X, t, 0.0)], "EC_Wood", inside)
    _toward(mb, [lid(-X, span - t, 0.0), lid(X, span - t, 0.0), lid(X, span, 0.0), lid(-X, span, 0.0)], "EC_Wood", inside)
    _toward(mb, [lid(-X, span, 0.0), lid(X, span, 0.0), lid(X, span, 0.02), lid(-X, span, 0.02)], "EC_Wood", lid(0.0, span + 3.0, 0.0))
    _toward(mb, [lid(-X, 0.0, 0.0), lid(X, 0.0, 0.0), lid(X, 0.0, 0.02), lid(-X, 0.0, 0.02)], "EC_Wood", lid(0.0, -3.0, 0.0))
    _toward(mb, [lid(-0.09, span + 0.002, -0.0), lid(0.09, span + 0.002, -0.0), lid(0.09, span + 0.002, 0.07), lid(-0.09, span + 0.002, 0.07)], "EC_Gold", lid(0.0, span + 3.0, 0.03))
    # The hinges.
    for x in (-0.36, 0.36):
        wbox_at = lambda u_, v_, w_: (x + u_, Y + w_, H + v_)
        mb.push(wbox_at)
        _toward(mb, [(-0.06, -0.09, 0.012), (0.06, -0.09, 0.012), (0.06, 0.02, 0.012), (-0.06, 0.02, 0.012)], "EC_Gold", (0.0, 0.0, 5.0))
        mb.pop()
    return mb


def spectacles(name, q=2):
    """A pair for one head (ART-155): 15 cm across, its origin between the lenses, looking to -y; two gold bands run back round the head to a little lock. Book XI: 'locked with a key'."""
    mb = MB(name)
    r, gap = 0.032, 0.041
    sides = 24
    for cu in (-gap, gap):
        ring = [(cu + r * cos(tau * i / sides), r * sin(tau * i / sides)) for i in range(sides)]
        mb.push(wall(0.0, 0.0, 0.0, 0.0, -1.0))
        lens = [(cu + (r - 0.002) * cos(tau * i / sides), (r - 0.002) * sin(tau * i / sides)) for i in range(sides)]
        # The stone, faceted, proud at the front and flat behind.
        table = [(cu + r * 0.56 * cos(tau * (i + 0.5) / 8), r * 0.56 * sin(tau * (i + 0.5) / 8)) for i in range(8)]
        a = [mb.v(p[0], p[1], 0.0015) for p in lens]
        for i in range(sides):
            j = (i + 1) % sides
            t = table[int(i * 8 / sides)]
            t2 = table[int(j * 8 / sides)]
            mb.face([a[i], a[j], mb.v(t2[0], t2[1], 0.005), mb.v(t[0], t[1], 0.005)], "EC_Emerald")
        mb.face([mb.v(p[0], p[1], 0.005) for p in table], "EC_Emerald")
        back = [mb.v(p[0], p[1], -0.0015) for p in reversed(lens)]
        mb.face(back, "EC_Emerald")
        sweep(mb, ring, [(-0.003, -0.002), (-0.003, 0.003), (0.0, 0.004), (0.003, 0.003), (0.003, -0.002), (-0.003, -0.002)], "EC_Gold", smooth=False)
        mb.pop()
    # The bridge, arched over the nose; a little stone where it meets each rim.
    mid = [(-gap + r, 0.004, 0.0), (-0.004, 0.012, 0.002), (0.004, 0.012, 0.002), (gap - r, 0.004, 0.0)]
    _tube(mb, [(p[0], p[2], p[1]) for p in mid], [0.0024] * 4, "EC_Gold", sides=6)
    # The bands: from each temple, round the back of the head, to the lock.
    front = gap + r
    for z in (0.0065, -0.0065):
        for side in (-1, 1):
            path = [(side * (front + 0.001), 0.0, z)]
            for i in range(1, 10):
                th = pi / 2 * i / 9
                path.append((side * (front + 0.012 * sin(th * 2.0) + 0.0) * cos(th) ** 0.6, 0.15 * sin(th) ** 1.4, z))
            _tube(mb, path, [0.0013] * len(path), "EC_Gold", sides=4)
    mb.push(wall(0.0, 0.15, 0.0, 0.0, 1.0))
    wbox(mb, -0.012, 0.012, -0.01, 0.01, -0.003, 0.004, "EC_Gold", chamfer=0.002)
    wbox(mb, -0.0015, 0.0015, -0.005, 0.004, 0.004, 0.0045, "EC_Deep")
    mb.pop()
    # The little square stones at the temples.
    for side in (-1, 1):
        mb.push(wall(side * (front + 0.001), 0.0, 0.0, 0.0, -1.0))
        gem(mb, 0.0, 0.0, 0.005, 0.005, proud=0.004, rim=0.002)
        mb.pop()
    return mb


# ---------------------------------------------------------------- Oz's own chair (N-116), behind the screen: plain wood, a green cushion, gone a little shabby. All that marble, and this is where he sits.

def oz_chair(name, q=2):
    """A plain armchair for a little old man. Origin on the floor at its middle; looks south (-y). About 0.62 wide, 0.62 deep, 1.17 tall."""
    mb = MB(name)
    hx, hy = 0.27, 0.25
    seat = 0.42
    n = 14 if q >= 2 else 6
    for s_ in (-1.0, 1.0):
        # The front legs, turned, going on up to hold the arms.
        leg = (P("EC_Wood").to(0.016, 0.0).to(0.022, 0.03).to(0.018, 0.07).to(0.027, 0.13).to(0.03, 0.2).to(0.022, 0.27).brk().to(0.03, 0.29).to(0.03, seat - 0.02).brk()
               .to(0.021, seat + 0.01).to(0.019, 0.5).to(0.025, 0.58).to(0.017, 0.65))
        lathe(mb, leg, n, s_ * hx, -hy, 0.0)
        # The back posts, leaning back a little as they rise, a knob on each.
        _tube(mb, [(s_ * hx, hy, 0.0), (s_ * hx, hy, seat), (s_ * hx, hy + 0.03, 0.8), (s_ * hx, hy + 0.06, 1.1)], [0.024, 0.027, 0.024, 0.022], "EC_Wood", sides=n)
        lathe(mb, P("EC_Wood").to(0.022, 1.1).to(0.03, 1.12).to(0.034, 1.14).to(0.018, 1.165).to(0.0, 1.17), n, s_ * hx, hy + 0.06, 0.0)
        # The arm, worn smooth, from the back post down onto the front leg, and a little past it.
        _tube(mb, [(s_ * hx, hy + 0.012, 0.72), (s_ * (hx + 0.012), 0.1, 0.71), (s_ * (hx + 0.02), -0.08, 0.69), (s_ * (hx + 0.01), -hy, 0.655), (s_ * hx, -hy - 0.035, 0.64), (s_ * hx, -hy - 0.05, 0.636)],
              [0.016, 0.022, 0.024, 0.025, 0.02, 0.01], "EC_Wood", sides=n, mouth="EC_Wood")
        # A stretcher along each side.
        _tube(mb, [(s_ * hx, -hy, 0.15), (s_ * hx, hy, 0.15)], [0.012, 0.012], "EC_Wood", sides=6)
    for y_, z_ in ((-hy, 0.12), (hy, 0.19)):
        _tube(mb, [(-hx, y_, z_), (hx, y_, z_)], [0.012, 0.012], "EC_Wood", sides=6)
    # The seat's frame, and the cushion, sagging where he sits.
    plan = [(-hx, -hy), (hx, -hy), (hx, hy), (-hx, hy)]
    plan_sweep(mb, plan, P("EC_Wood").to(0.0, 0.0).to(0.012, 0.008).to(0.012, 0.042).to(0.0, 0.05), seat - 0.05)
    cap(mb, plan, seat, "EC_Wood")
    cap(mb, list(reversed(plan)), seat - 0.05, "EC_Wood")
    nu, nv = (22, 20) if q >= 2 else (8, 8)
    edge = 0.02

    def rise(x, y):
        ex = max(0.0, 1.0 - (abs(x) / (hx - edge)) ** 4)
        ey = max(0.0, 1.0 - (abs(y) / (hy - edge)) ** 4)
        sag = 0.018 * max(0.0, 1.0 - (x * x + (y + 0.02) ** 2) / 0.04)
        return seat - 0.003 + (0.066 - sag) * (ex * ey) ** 0.45

    ids = []
    for j in range(nv + 1):
        y = -hy + edge + (2 * hy - 2 * edge) * j / nv
        row = []
        for i in range(nu + 1):
            x = -hx + edge + (2 * hx - 2 * edge) * i / nu
            row.append(mb.v(x, y, rise(x, y)))
        ids.append(row)
    for j in range(nv):
        for i in range(nu):
            mb.face([ids[j][i], ids[j][i + 1], ids[j + 1][i + 1], ids[j + 1][i]], "EC_Cloth", smooth=True)
    # The back: a shaped top rail and a lower one, three plain spindles between; a padded panel would be too grand for him.
    mb.push(wall(0.0, hy + 0.045, 0.0, 0.0, -1.0))
    _board(mb, hx, 0.95, lambda u: 1.04 + 0.03 * cos(pi * u / (2.0 * hx)), 0.014, "EC_Wood")
    mb.pop()
    mb.push(wall(0.0, hy + 0.012, 0.0, 0.0, -1.0))
    _board(mb, hx, 0.56, lambda u: 0.61, 0.012, "EC_Wood", n=2)
    mb.pop()
    for x in (-0.14, 0.0, 0.14):
        _tube(mb, [(x, hy + 0.012, 0.6), (x, hy + 0.03, 0.8), (x, hy + 0.045, 0.96)], [0.014, 0.018, 0.014], "EC_Wood", sides=6)
    # Brass tacks along the seat's front, a couple of them gone.
    for k in range(9):
        if k in (2, 6):
            continue
        x = -hx + 0.03 + (2 * hx - 0.06) * k / 8
        _tube(mb, [(x, -hy - 0.01, seat - 0.026), (x, -hy - 0.018, seat - 0.026)], [0.008, 0.006], "EC_Gold", sides=6, mouth="EC_Gold")
    return mb
