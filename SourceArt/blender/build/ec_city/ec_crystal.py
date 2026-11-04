"""The city's tall towers: green glass crystals (ART-090), not round shafts with caps. Each is a broad shard with unequal facets, drawn in on
a long curve from its foot, leaning a little away from its cluster, cut off at a slant, gold along every edge. Fused in clusters they grow
the way a real crystal druse does. Three sizes only, so the skyline has a first, a second and a third thing to look at.
They are cut as an emerald is: each facet a proud table with a bevel either side, the shaft stepping in by stages, and they are lived in: gold
floors and rows of pointed windows, so that a hundred metres reads as a hundred metres and a tower reads as a tower."""
import random
from math import pi, tau, cos, sin
from ec_kit import MB, P, lathe
from ec_props import _tube

TILE = 30.0      # metres of the mosaic glass per repeat


def _shard(mb, cx, cy, r0, h, q, sides=6, th0=0.0, lean=(0.0, 0.0), twist=0.0, waist=0.36):
    """One crystal. h is to its shoulder; the slanted point goes on above that. Returns the point's height."""
    rng = random.Random(int(r0 * 97 + h * 13 + sides + th0 * 31))
    first_vertex = len(mb.vx)
    # Unequal facets: each corner its own angle and its own reach.
    spans = [1.0 + rng.uniform(-0.28, 0.28) for _ in range(sides)]
    total = sum(spans)
    angles, acc = [], 0.0
    for s in spans:
        angles.append(acc / total * tau)
        acc += s
    reach = [1.0 + rng.uniform(-0.16, 0.16) for _ in range(sides)]
    # The cut: the shoulder rises towards one side, and the point sits off the axis, over the high side.
    cut_dir = rng.uniform(0.0, tau)

    rows = 26 if q >= 2 else 14 if q >= 1 else 6
    stages = max(2, int(h / 24.0))

    def radius(t):
        # Each stage a little in from the one below, over the height of one row.
        x = t * stages
        k_ = int(x)
        step = k_ + min(1.0, (x - k_) * rows / stages)
        return r0 * (waist + (1.0 - waist) * (1.0 - t) ** 1.5) * (1.0 - 0.03 * step)

    def corner(k, t, out=0.0):
        k_ = k % sides
        r = radius(t) * reach[k_] + out
        a = th0 + twist * t + angles[k_]
        x = cx + lean[0] * t * t + r * cos(a)
        y = cy + lean[1] * t * t + r * sin(a)
        rise = radius(1.0) * 0.9 * (0.5 + 0.5 * cos(a - cut_dir)) * max(0.0, (t - 0.9) / 0.1)
        return (x, y, h * t + rise)

    BEVEL = 0.15
    across = ((0.0, BEVEL), (BEVEL, 1.0 - BEVEL), (1.0 - BEVEL, 1.0)) if q >= 1 else ((0.0, 1.0),)

    def on_facet(k, t, s, out=0.0):
        """A point on facet k at height t and s across it. The facet's middle stands proud of the line between its corners, as a cut stone's table does."""
        a, b = corner(k, t), corner(k + 1, t)
        ax_, ay_ = cx + lean[0] * t * t, cy + lean[1] * t * t
        mx, my = (a[0] + b[0]) / 2 - ax_, (a[1] + b[1]) / 2 - ay_
        length = (mx * mx + my * my) ** 0.5 or 1.0
        lift = (radius(t) * 0.07 * min(1.0, s / BEVEL, (1.0 - s) / BEVEL) if q >= 1 else 0.0) + out
        return (a[0] + (b[0] - a[0]) * s + mx / length * lift, a[1] + (b[1] - a[1]) * s + my / length * lift, a[2] + (b[2] - a[2]) * s)

    for k in range(sides):
        for i in range(rows):
            t0, t1 = i / rows, (i + 1) / rows
            for s0, s1 in across:
                pts = [on_facet(k, t0, s0), on_facet(k, t0, s1), on_facet(k, t1, s1), on_facet(k, t1, s0)]
                u0 = (angles[k] * r0 * 1.1) / TILE
                width0 = ((pts[1][0] - pts[0][0]) ** 2 + (pts[1][1] - pts[0][1]) ** 2) ** 0.5
                width1 = ((pts[2][0] - pts[3][0]) ** 2 + (pts[2][1] - pts[3][1]) ** 2) ** 0.5
                # Panes drawn out upwards, along the crystal's grain.
                uv = [(u0 - width0 / 2 / TILE, pts[0][2] / (TILE * 4)), (u0 + width0 / 2 / TILE, pts[1][2] / (TILE * 4)),
                      (u0 + width1 / 2 / TILE, pts[2][2] / (TILE * 4)), (u0 - width1 / 2 / TILE, pts[3][2] / (TILE * 4))]
                mb.face([mb.v(*p) for p in pts], "EC_Crystal", uv=uv)

    def ring(t, tall, out, mat):
        for k in range(sides):
            for s0, s1 in across:
                a, b = on_facet(k, t, s0, out), on_facet(k, t, s1, out)
                c, d = on_facet(k, t, s1), on_facet(k, t, s0)
                mb.face([mb.v(*a), mb.v(*b), mb.v(b[0], b[1], b[2] + tall), mb.v(a[0], a[1], a[2] + tall)], mat)
                mb.face([mb.v(a[0], a[1], a[2] + tall), mb.v(b[0], b[1], b[2] + tall), mb.v(c[0], c[1], c[2] + tall), mb.v(d[0], d[1], d[2] + tall)], mat)
                mb.face([mb.v(*d), mb.v(*c), mb.v(*b), mb.v(*a)], mat)

    def window(k, t, s, wide, tall):
        """A pointed window with a gold rim, let into the table."""
        s0, s1 = s - wide / 2, s + wide / 2
        dt, peak = tall / h / 2, 0.6 * tall / h / 2
        outline = [(s0, t - dt), (s1, t - dt), (s1, t + dt), (s, t + dt + peak), (s0, t + dt)]
        grow = 1.28
        pane = [on_facet(k, t_, s_, 0.05) for s_, t_ in outline]
        lip = [on_facet(k, t + (t_ - t) * 1.12, s + (s_ - s) * 1.12, 0.1) for s_, t_ in outline]
        foot = [on_facet(k, t + (t_ - t) * grow, s + (s_ - s) * grow, 0.015) for s_, t_ in outline]
        mb.face([mb.v(*p) for p in pane], "EC_Glass", uv=[(0.0, 0.0), (1.0, 0.0), (1.0, 1.0), (0.5, 1.3), (0.0, 1.0)])
        for i_ in range(5):
            j_ = (i_ + 1) % 5
            mb.face([mb.v(*foot[i_]), mb.v(*foot[j_]), mb.v(*lip[j_]), mb.v(*lip[i_])], "EC_Gold")
            mb.face([mb.v(*lip[i_]), mb.v(*lip[j_]), mb.v(*pane[j_]), mb.v(*pane[i_])], "EC_Gold")

    if q >= 1:
        # The floors: gold lines, so that a hundred metres reads as a hundred metres; a broader one at each stage.
        gap = 11.0 if q >= 2 else 22.0
        z = gap
        while z < h * 0.88:
            ring(z / h, 0.1 if q >= 2 else 0.22, 0.03 if q >= 2 else 0.06, "EC_Gold")
            z += gap
        for k_ in range(1, stages):
            ring(k_ / stages - 0.2 / h, 0.46, 0.1, "EC_Gold")
        # The windows, in rows up each table, thinning towards the point.
        pitch = 4.4 if q >= 2 else 8.8
        z = 9.0
        while z < h * 0.84:
            t = z / h
            frac = t * stages - int(t * stages)
            if 0.12 < frac < 0.92:
                for k in range(sides):
                    a, b = corner(k, t), corner(k + 1, t)
                    width = ((b[0] - a[0]) ** 2 + (b[1] - a[1]) ** 2) ** 0.5
                    usable = width * (1.0 - 2.0 * BEVEL - 0.06)
                    cols = int(usable / (2.7 if q >= 2 else 5.4))
                    for c_ in range(cols):
                        if rng.random() < 0.08:
                            continue
                        window(k, t, 0.5 + usable / width * ((c_ + 0.5) / cols - 0.5), 1.15 / width, 3.0)
            z += pitch
        for k in range(sides):
            path = [corner(k, i / rows, 0.02) for i in range(rows + 1)]
            thick = max(0.06, r0 * 0.02)
            _tube(mb, path, [thick * (1.0 - 0.5 * i / rows) for i in range(rows + 1)], "EC_Gold", 5 if q >= 2 else 3, mouth="EC_Gold")
    # The foot: pale stone flaring out, its sides following the shard's own.
    n = len(angles)
    foot_h = min(4.0, 1.4 + r0 * 0.22)
    for k in range(n):
        a0, a1 = th0 + angles[k], th0 + angles[(k + 1) % n]
        r_a, r_b = r0 * reach[k], r0 * reach[(k + 1) % n]
        low = [(cx + r_a * 1.1 * cos(a0), cy + r_a * 1.1 * sin(a0), 0.0), (cx + r_b * 1.1 * cos(a1), cy + r_b * 1.1 * sin(a1), 0.0)]
        high = [(cx + r_a * 0.99 * cos(a0), cy + r_a * 0.99 * sin(a0), foot_h), (cx + r_b * 0.99 * cos(a1), cy + r_b * 0.99 * sin(a1), foot_h)]
        mb.face([mb.v(*low[0]), mb.v(*low[1]), mb.v(*high[1]), mb.v(*high[0])], "EC_Trim")
    if q >= 1:
        ring(foot_h / h, 0.3, 0.05, "EC_Gold")
    # The point: facets from the slanted shoulder to an apex over the high side.
    tip_h = radius(1.0) * 2.0
    rt = radius(1.0)
    ax = cx + lean[0] + rt * 0.3 * cos(cut_dir)
    ay = cy + lean[1] + rt * 0.3 * sin(cut_dir)
    az = h + rt * 0.9 + tip_h
    apex = mb.v(ax, ay, az)
    for k in range(sides):
        for s0, s1 in across:
            a, b = on_facet(k, 1.0, s0), on_facet(k, 1.0, s1)
            mb.face([mb.v(*a), mb.v(*b), apex], "EC_Crystal")
    tips = getattr(mb, "tips", [])
    tips.append((ax, ay, az))
    mb.tips = tips
    spans = getattr(mb, "height_spans", [])
    spans.append((first_vertex, len(mb.vx), az))
    mb.height_spans = spans
    return az


def crystal_cluster(name, q=1, items=()):
    """A main crystal and those grown against it. items: (dx, dy, r, h, sides, turn, lean x, lean y)."""
    mb = MB(name)
    for dx, dy, r, h, sides, turn, lx, ly in items:
        _shard(mb, dx, dy, r, h, q, sides=sides if q >= 1 else max(4, sides - 1), th0=turn, lean=(lx, ly), twist=0.0)
    return mb


# First size: one. About 130 m to the point; its shoulders rise at their own heights, as in ART-090.
GRAND = ((0.0, 0.0, 18.0, 100.0, 7, 0.2, 0.0, 0.0), (-16.0, -7.0, 9.5, 86.0, 6, 0.5, -3.0, -1.0), (15.0, -9.0, 8.5, 68.0, 5, 1.1, 3.0, -2.0),
         (4.0, -18.0, 7.5, 48.0, 6, 0.0, 1.0, -3.0), (-12.0, 12.0, 8.5, 74.0, 5, 0.8, -2.0, 2.0), (14.0, 11.0, 7.5, 56.0, 6, 0.3, 2.5, 2.0),
         (-22.0, 7.0, 5.5, 36.0, 5, 0.1, -2.0, 1.0), (24.0, -1.0, 5.0, 30.0, 5, 0.6, 2.0, 0.0))
# Second size: three clusters.
CRYSTAL_A = ((0.0, 0.0, 10.5, 72.0, 6, 0.0, 0.0, 0.0), (-10.0, -4.0, 5.6, 52.0, 5, 0.4, -2.0, -1.0), (9.0, -5.0, 5.0, 38.0, 6, 0.9, 2.0, -1.0), (1.0, 10.5, 5.4, 58.0, 5, 0.2, 0.0, 2.0))
CRYSTAL_B = ((0.0, 0.0, 9.0, 60.0, 6, 0.3, 1.0, 0.0), (8.5, -4.0, 4.6, 36.0, 5, 0.0, 2.0, -1.0), (-7.5, 3.0, 4.0, 28.0, 5, 0.7, -2.0, 0.5))
CRYSTAL_C = ((0.0, 0.0, 9.0, 46.0, 5, 0.6, 0.0, 0.0), (-8.5, 2.5, 4.6, 32.0, 6, 0.2, -2.0, 0.0), (7.0, 6.0, 4.0, 24.0, 5, 0.0, 1.5, 1.0))
# Third size: lone crystals, none like another.
PRISM_A = ((0.0, 0.0, 6.0, 36.0, 5, 0.0, 1.5, 0.0), (5.0, 3.0, 2.8, 20.0, 5, 0.5, 1.0, 0.5))
PRISM_B = ((0.0, 0.0, 5.0, 27.0, 6, 0.5, -1.0, 0.5),)
PRISM_C = ((0.0, 0.0, 3.8, 17.0, 5, 0.2, 0.5, 0.0),)
