"""The ground's design. Book XI gives the pavement ("the same green marble, and where the blocks were joined together were rows of
emeralds"); the texture draws that. This part lays what a great city adds on top: a green runner with gold edges from the gate to the
palace, cream kerbs along the street, a wheel of rays round each fountain and a border round the square. All of it flat, inlaid, a hair
above the slabs: nothing here is solid, and everything stands on it. Kit x, y = Unity x, z. All faces wound upward through _toward."""
from math import tau, sin, cos
from ec_kit import MB
from ec_hall import _toward

TOP = 0.14                      # the street's and the square's top (OzProps6.k_StreetTop)
FIELD, INLAY, GEM = 0.008, 0.014, 0.02      # the layers above it: far enough apart not to fight in the depth buffer at 100 m
FROM, TO = 10.2, 70.6           # the runner, from the gate room's door to the palace steps
STREET_END = 52.0
SQUARE = (22.0, 52.0, 72.0)     # half width, from, to
STREET = 5.0
RUNNER = 0.85                   # half width
FOUNTAINS = ((0.0, 30.0, 1.62, 3.3), (0.0, 62.0, 3.32, 9.3))    # x, y, the basin's radius, the wheel's radius


def _flat(mb, pts, mat, z):
    cx = sum(p[0] for p in pts) / len(pts)
    cy = sum(p[1] for p in pts) / len(pts)
    _toward(mb, [(p[0], p[1], TOP + z) for p in pts], mat, (cx, cy, TOP + z + 50.0))


def _rect(mb, x0, x1, y0, y1, mat, z):
    _flat(mb, [(x0, y0), (x1, y0), (x1, y1), (x0, y1)], mat, z)


def _ring(mb, cx, cy, r0, r1, mat, z, n=96, a0=0.0, a1=tau):
    for i in range(n):
        s, e = a0 + (a1 - a0) * i / n, a0 + (a1 - a0) * (i + 1) / n
        _flat(mb, [(cx + r0 * sin(s), cy + r0 * cos(s)), (cx + r1 * sin(s), cy + r1 * cos(s)), (cx + r1 * sin(e), cy + r1 * cos(e)), (cx + r0 * sin(e), cy + r0 * cos(e))], mat, z)


def _stone(mb, x, y, r, stretch=1.0):
    """A low cut stone, a lozenge, its table up."""
    low = [(x, y - r * stretch), (x + r, y), (x, y + r * stretch), (x - r, y)]
    top = [(x, y - r * stretch * 0.5), (x + r * 0.5, y), (x, y + r * stretch * 0.5), (x - r * 0.5, y)]
    z0, z1 = TOP + GEM - 0.002, TOP + GEM + 0.016
    for a in range(4):
        b = (a + 1) % 4
        _toward(mb, [(*low[a], z0), (*low[b], z0), (*top[b], z1), (*top[a], z1)], "EC_Emerald", (x, y, z1 + 3.0))
    _toward(mb, [(*p, z1) for p in top], "EC_Emerald", (x, y, z1 + 3.0))


def _lozenge(mb, x, y, rx, ry, q):
    """A gold-edged lozenge let into the runner, with its stone."""
    _flat(mb, [(x, y - ry), (x + rx, y), (x, y + ry), (x - rx, y)], "EC_Gold", INLAY)
    k = 0.86
    _flat(mb, [(x, y - ry * k), (x + rx * k, y), (x, y + ry * k), (x - rx * k, y)], "EC_Deep", GEM - 0.003)
    if q >= 1:
        _stone(mb, x, y, rx * 0.42, ry / rx)


def _wheel(mb, cx, cy, r0, r1, q):
    """Rays round a fountain: a green disc, cream rays with gold edges, a frieze of stones at the rim."""
    w = r1 - r0
    _ring(mb, cx, cy, r0, r1 - w * 0.02, "EC_Inlay", FIELD)
    _ring(mb, cx, cy, r0, r0 + 0.1, "EC_Gold", INLAY)
    rays = 24 if r1 > 6 else 16
    out = r0 + w * 0.68
    half = tau / rays * 0.27
    for i in range(rays):
        a = tau * i / rays
        far = out if i % 2 == 0 else r0 + w * 0.5
        tip = (cx + far * sin(a), cy + far * cos(a))
        rm = r0 + w * 0.12
        left = (cx + rm * sin(a - half), cy + rm * cos(a - half))
        right = (cx + rm * sin(a + half), cy + rm * cos(a + half))
        near = r0 + 0.1
        foot_l = (cx + near * sin(a - half * 0.75), cy + near * cos(a - half * 0.75))
        foot_r = (cx + near * sin(a + half * 0.75), cy + near * cos(a + half * 0.75))
        _flat(mb, [foot_l, left, tip, right, foot_r], "EC_Trim", INLAY)
        if q >= 1:
            # Gold down its two long edges.
            for p in (left, right):
                bx, by = tip[0] - p[0], tip[1] - p[1]
                length = (bx * bx + by * by) ** 0.5
                nx, ny = by / length * 0.022, -bx / length * 0.022
                _flat(mb, [(p[0] - nx, p[1] - ny), (p[0] + nx, p[1] + ny), (tip[0] + nx, tip[1] + ny), (tip[0] - nx, tip[1] - ny)], "EC_Gold", GEM - 0.003)
            if i % 2:
                m = r0 + w * 0.68
                _stone(mb, cx + m * sin(a), cy + m * cos(a), w * 0.028)
    band0, band1 = r0 + w * 0.8, r0 + w * 0.93
    _ring(mb, cx, cy, band0 - 0.03, band0 + 0.03, "EC_Gold", INLAY)
    _ring(mb, cx, cy, band1 - 0.03, band1 + 0.03, "EC_Gold", INLAY)
    _ring(mb, cx, cy, band0 + 0.03, band1 - 0.03, "EC_Deep", INLAY)
    if q >= 1:
        mid = (band0 + band1) / 2
        count = int(tau * mid / (w * 0.13 * 1.25)) // 2 * 2
        for i in range(count):
            a = tau * (i + 0.5) / count
            _stone(mb, cx + mid * sin(a), cy + mid * cos(a), (band1 - band0) * 0.26)
    _ring(mb, cx, cy, r1 - w * 0.03, r1, "EC_Trim", INLAY)


def _runner(mb, y0, y1, q):
    """A stretch of the runner: green, two gold lines each side, a lozenge every 4.8 m on the pavement's own courses."""
    _rect(mb, -RUNNER, RUNNER, y0, y1, "EC_Inlay", FIELD)
    for side in (-1, 1):
        a, b = side * (RUNNER - 0.02), side * (RUNNER - 0.1)
        _rect(mb, min(a, b), max(a, b), y0, y1, "EC_Gold", INLAY)
        a, b = side * (RUNNER - 0.16), side * (RUNNER - 0.185)
        _rect(mb, min(a, b), max(a, b), y0, y1, "EC_Gold", INLAY)
    y = 4.8 * round(y0 / 4.8 + 0.5)
    while y < y1 - 0.5:
        if y > y0 + 0.5:
            _lozenge(mb, 0.0, y, 0.44, 0.92, q)
        y += 4.8


def _kerb(mb, x, y0, y1):
    """A cream kerb along the street's edge, over the slab's little step down to the floor beside it, with a gold line."""
    side = 1 if x > 0 else -1
    inner, outer = x - side * 0.24, x + side * 0.14
    drop = -0.05
    _rect(mb, min(inner, outer), max(inner, outer), y0, y1, "EC_Trim", FIELD)
    line0, line1 = x - side * 0.17, x - side * 0.14
    _rect(mb, min(line0, line1), max(line0, line1), y0, y1, "EC_Gold", INLAY)
    # Its outer face, down to the floor.
    at = (x + side * 5.0, (y0 + y1) / 2, TOP)
    _toward(mb, [(outer, y0, TOP + FIELD), (outer, y1, TOP + FIELD), (outer, y1, TOP + drop), (outer, y0, TOP + drop)], "EC_Trim", at)


def _border(mb, q):
    """Round the square: a green band between gold lines, with a stone every 2.4 m."""
    hw, y0, y1 = SQUARE
    inset, band = 0.55, 0.62
    runs = (
        ((-hw + inset, y0 + inset), (-STREET - 0.3, y0 + inset)),
        ((STREET + 0.3, y0 + inset), (hw - inset, y0 + inset)),
        ((-hw + inset, y1 - inset), (-9.4, y1 - inset)),
        ((9.4, y1 - inset), (hw - inset, y1 - inset)),
        ((-hw + inset, y0 + inset), (-hw + inset, y1 - inset)),
        ((hw - inset, y0 + inset), (hw - inset, y1 - inset)),
    )
    for a, b in runs:
        along_x = abs(b[0] - a[0]) > abs(b[1] - a[1])

        def strip(w0, w1, mat, z):
            if along_x:
                _rect(mb, a[0], b[0], a[1] + w0, a[1] + w1, mat, z)
            else:
                _rect(mb, a[0] + w0, a[0] + w1, a[1], b[1], mat, z)
        strip(-band / 2, band / 2, "EC_Inlay", FIELD)
        strip(-band / 2, -band / 2 + 0.05, "EC_Gold", INLAY)
        strip(band / 2 - 0.05, band / 2, "EC_Gold", INLAY)
        if q >= 1:
            start, end = (a[0], b[0]) if along_x else (a[1], b[1])
            n = max(1, int(abs(end - start) / 2.4))
            for i in range(n):
                t = start + (end - start) * (i + 0.5) / n
                x, y = (t, a[1]) if along_x else (a[0], t)
                _stone(mb, x, y, 0.13)


def city_pave(name, q=2):
    mb = MB(name)
    (sx, sy, sb, sr), (cx, cy, cb, cr) = FOUNTAINS
    _runner(mb, FROM, sy - sr, q)
    _runner(mb, sy + sr, cy - cr, q)
    # From the wheel to the palace steps.
    if cy + cr < TO:
        _runner(mb, cy + cr, TO, q)
    _wheel(mb, sx, sy, sb, sr, q)
    _wheel(mb, cx, cy, cb, cr, q)
    for x in (-STREET, STREET):
        _kerb(mb, x, FROM, STREET_END)
    _border(mb, q)
    return mb
