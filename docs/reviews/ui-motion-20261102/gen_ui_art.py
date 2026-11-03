# Draws every texture of G-10 / G-11 / G-12 from vectors (signed distance fields), so they stay
# crisp at any size and can be redrawn by anyone from this one file.
#   uv run --no-project --with pillow --with numpy python gen_ui_art.py <out_dir> [candidates]
import sys, os, math
import numpy as np
from PIL import Image

# Palette: book gold and one emerald, with an ink edge so every shape reads on any background.
INK = np.array([0.055, 0.105, 0.085])
EDGE_GOLD = np.array([0.965, 0.800, 0.420])
GOLD_LIT = np.array([1.000, 0.925, 0.640])
GOLD_DEEP = np.array([0.680, 0.470, 0.170])
CREAM = np.array([1.000, 0.975, 0.860])
EM_LIT = np.array([0.420, 0.930, 0.680])
EM_MID = np.array([0.090, 0.660, 0.440])
EM_DEEP = np.array([0.020, 0.360, 0.250])
EM_DARK = np.array([0.012, 0.215, 0.160])


def grid(w, h, ss):
    xs = (np.arange(w * ss) + 0.5) / ss
    ys = (np.arange(h * ss) + 0.5) / ss
    return np.meshgrid(xs, ys)


def sd_poly(x, y, pts):
    """Signed distance to a polygon: negative inside. Units are whatever x, y are in."""
    pts = np.asarray(pts, dtype=np.float64)
    d = np.full(x.shape, 1e18)
    s = np.ones(x.shape)
    n = len(pts)
    j = n - 1
    for i in range(n):
        ex, ey = pts[j] - pts[i]
        wx, wy = x - pts[i][0], y - pts[i][1]
        t = np.clip((wx * ex + wy * ey) / (ex * ex + ey * ey), 0, 1)
        bx, by = wx - ex * t, wy - ey * t
        d = np.minimum(d, bx * bx + by * by)
        c1 = y >= pts[i][1]
        c2 = y < pts[j][1]
        c3 = ex * wy > ey * wx
        flip = (c1 & c2 & c3) | (~c1 & ~c2 & ~c3)
        s = np.where(flip, -s, s)
        j = i
    return s * np.sqrt(d)


def cover(sd, px):
    """Anti-aliased coverage of sd < 0, where px is one output pixel in sd's units (supersampling does the rest)."""
    return np.clip(0.5 - sd / px, 0, 1)


class Canvas:
    """Premultiplied RGBA at ss times the output size; box-filtered down on save."""

    def __init__(self, w, h, ss=4):
        self.w, self.h, self.ss = w, h, ss
        self.c = np.zeros((h * ss, w * ss, 3))
        self.a = np.zeros((h * ss, w * ss))

    def over(self, color, alpha):
        color = np.asarray(color, dtype=np.float64)
        if color.ndim == 1:
            color = np.broadcast_to(color, self.c.shape)
        alpha = np.clip(alpha, 0, 1)
        self.c = color * alpha[..., None] + self.c * (1 - alpha[..., None])
        self.a = alpha + self.a * (1 - alpha)

    def image(self):
        ss = self.ss
        h, w = self.h, self.w
        c = self.c.reshape(h, ss, w, ss, 3).mean(axis=(1, 3))
        a = self.a.reshape(h, ss, w, ss).mean(axis=(1, 3))
        safe = np.where(a > 1e-5, a, 1)
        rgb = np.clip(c / safe[..., None], 0, 1)
        return Image.fromarray((np.dstack([rgb, a]) * 255 + 0.5).astype(np.uint8), "RGBA")


def lerp_color(a, b, t):
    t = np.clip(t, 0, 1)[..., None]
    return np.asarray(a) * (1 - t) + np.asarray(b) * t


def gem(canvas, x, y, px, outline, facets, thick_ink, thick_gold, soft=None):
    """A faceted stone in a gold bezel with an ink edge. `facets` = [(polygon, color_fn or color)]."""
    if soft is not None:
        canvas.over(INK, soft[1] * np.clip(1 - sd_poly(x, y, outline) / soft[0], 0, 1) ** 2)
    sd = sd_poly(x, y, outline)
    canvas.over(INK, cover(sd - thick_gold - thick_ink, px))
    gold = lerp_color(GOLD_LIT, EDGE_GOLD * 0.86, (x + y - (x + y).min()) / max(1e-6, np.ptp(x + y)))
    canvas.over(gold, cover(sd - thick_gold, px))
    inside = cover(sd, px)
    for polygon, color in facets:
        fill = color(x, y) if callable(color) else color
        canvas.over(fill, cover(sd_poly(x, y, polygon), px) * inside)


# ---------------------------------------------------------------- the emerald pointer (G-11)
TIP = (3.0, 3.0)   # hotspot, in the 64-unit design grid


def dart_outline():
    # The Emerald Dart: a stone cut to an arrowhead; the notched back and long spine make the silhouette.
    return [(3, 3), (56, 22.5), (34.5, 34.5), (22.5, 56)]


def draw_dart(size, state="normal", ss=8):
    u = size / 64.0
    w = h = size
    x, y = grid(w, h, ss)
    x = x / u
    y = y / u
    px = 1.0 / u
    # Pressed: the whole stone sinks a little toward its tip; the hotspot never moves.
    shrink = 0.93 if state == "press" else 1.0
    x = TIP[0] + (x - TIP[0]) / shrink
    y = TIP[1] + (y - TIP[1]) / shrink
    outline = dart_outline()
    t, r, n, l = outline
    # Spine from tip to notch; inner table (a smaller dart) on it.
    tbl_t = (17.0, 17.0)
    tbl_r = (37.0, 25.0)
    tbl_n = (30.5, 30.5)
    tbl_l = (25.0, 37.0)
    lit = {"normal": 0.0, "hover": 0.11, "press": -0.16}[state]

    def tone(c):
        c = np.asarray(c)
        return np.clip(c + lit * (np.array([1, 1, 1]) - c if lit > 0 else c), 0, 1)

    facets = [
        (dart_outline(), lambda X, Y: lerp_color(tone(EM_MID), tone(EM_DEEP), (X + Y - 20) / 70)),
        ([t, l, tbl_l, tbl_t], tone(EM_LIT)),            # upper left: catches the light
        ([t, tbl_t, tbl_r, r], tone(EM_MID)),            # upper right
        ([l, n, tbl_n, tbl_l], tone(EM_MID * 0.72)),     # lower left
        ([r, tbl_r, tbl_n, n], tone(EM_DARK)),           # lower right: the shadow side
        ([tbl_t, tbl_r, tbl_n, tbl_l], lambda X, Y: lerp_color(tone(EM_LIT * 0.96), tone(EM_MID * 0.86), (X + Y - 30) / 26)),
    ]
    # Ink and gold keep the same real thickness as the pointer shrinks: thin lines must survive 32 px.
    thick_ink = max(0.75 * px, 1.1)
    thick_gold = max(1.15 * px, 1.8)
    c = Canvas(w, h, ss)
    gem(c, x, y, px, outline, facets, thick_ink, thick_gold)
    # One clean highlight sliver on the lit facet, cream so it reads even on green.
    glint = [(9.5, 11.0), (23.0, 18.5), (21.0, 22.0)]
    c.over(CREAM, cover(sd_poly(x, y, glint), px) * (0.95 if state != "press" else 0.5))
    if state == "hover":
        # A four-point spark beside the tip says "this can be clicked" without changing the silhouette.
        spark_at = (45.0, 8.0)
        d = star(x - spark_at[0], y - spark_at[1], max(12.0, 8.0 * px))
        c.over(INK, cover(d - 1.2, px) * 0.9)
        c.over(GOLD_LIT, cover(d, px))
    return c.image()


def star(x, y, r):
    """A slim four-point star, as a distance-like field."""
    ax, ay = np.abs(x), np.abs(y)
    return (ax ** 0.42 + ay ** 0.42) ** (1 / 0.42) - r * 0.95


def kite_outline():
    # Candidate B: an emerald-cut octagon drawn out into a point.
    return [(3, 3), (27, 11), (43, 27), (43, 37), (37, 43), (27, 43), (11, 27)]


def draw_kite(size, ss=8):
    u = size / 64.0
    x, y = grid(size, size, ss)
    x = x / u
    y = y / u
    px = 1.0 / u
    o = kite_outline()
    t = [(15, 15), (29, 19), (36, 27), (36, 33), (33, 36), (27, 36), (19, 29)]
    facets = [
        (o, lambda X, Y: lerp_color(EM_MID, EM_DEEP, (X + Y - 20) / 60)),
        (t, lambda X, Y: lerp_color(EM_LIT, EM_MID, (X + Y - 30) / 40)),
    ]
    c = Canvas(size, size, ss)
    gem(c, x, y, px, o, facets, max(0.9 * px, 1.25), max(1.0 * px, 1.7))
    c.over(CREAM, cover(sd_poly(x, y, [(9, 10.5), (19, 17), (17, 20)]), px) * 0.95)
    return c.image()


def draw_winged(size, ss=8):
    # Candidate C: the dart with a gold tail bead, more brooch than arrow.
    u = size / 64.0
    x, y = grid(size, size, ss)
    x = x / u
    y = y / u
    px = 1.0 / u
    im = draw_dart(size, "normal", ss)
    bead = np.hypot(x - 39, y - 39) - 6.0
    c = Canvas(size, size, ss)
    c.over(INK, cover(bead - 1.5, px))
    c.over(GOLD_LIT, cover(bead, px))
    base = np.asarray(c.image(), dtype=np.float32) / 255.0
    top = np.asarray(im, dtype=np.float32) / 255.0
    a = top[..., 3:]
    out = top[..., :3] * a + base[..., :3] * base[..., 3:] * (1 - a)
    oa = a + base[..., 3:] * (1 - a)
    rgb = np.where(oa > 1e-4, out / np.maximum(oa, 1e-4), 0)
    return Image.fromarray((np.dstack([rgb, oa]) * 255 + 0.5).astype(np.uint8), "RGBA")


# ---------------------------------------------------------------- the marker (G-10)
def draw_marker_gem(size=256, ss=4):
    # A long emerald on its point: the point touches the place being marked.
    u = size / 256.0
    x, y = grid(size, size, ss)
    x, y = x / u, y / u
    px = 1.0 / u
    o = [(128, 14), (182, 66), (182, 126), (128, 242), (74, 126), (74, 66)]
    t = [(128, 58), (152, 80), (152, 116), (128, 164), (104, 116), (104, 80)]
    facets = [
        (o, lambda X, Y: lerp_color(EM_MID, EM_DEEP, (Y - 40) / 200)),
        ([(128, 14), (74, 66), (104, 80), (128, 58)], EM_LIT),
        ([(128, 14), (182, 66), (152, 80), (128, 58)], EM_MID * 1.1),
        ([(74, 66), (74, 126), (104, 116), (104, 80)], EM_MID),
        ([(182, 66), (182, 126), (152, 116), (152, 80)], EM_DEEP),
        ([(74, 126), (128, 242), (128, 164), (104, 116)], EM_MID * 0.72),
        ([(182, 126), (128, 242), (128, 164), (152, 116)], EM_DARK),
        (t, lambda X, Y: lerp_color(EM_LIT * 1.02, EM_MID * 0.9, (Y - 58) / 106)),
    ]
    c = Canvas(size, size, ss)
    gem(c, x, y, px, o, facets, 6.5, 8.0)
    c.over(CREAM, cover(sd_poly(x, y, [(109, 73), (125, 62), (116, 96)]), px) * 0.95)
    return c.image()


def draw_marker_glint(size=256, ss=2):
    # Only the table's highlight, cross-faded over the gem for a slow shimmer.
    u = size / 256.0
    x, y = grid(size, size, ss)
    x, y = x / u, y / u
    px = 1.0 / u
    t = [(128, 58), (152, 80), (152, 116), (128, 164), (104, 116), (104, 80)]
    c = Canvas(size, size, ss)
    fall = np.clip(1 - (y - 58) / 106, 0, 1)
    c.over(CREAM, cover(sd_poly(x, y, t), px) * fall)
    return c.image()


def draw_halo(size=256, ss=1):
    # Soft dark shadow around the stone: it holds the shape on bright sky and yellow brick alike.
    x, y = grid(size, size, ss)
    d = np.hypot((x - size / 2) / (size * 0.28), (y - size / 2) / (size * 0.40))
    a = np.clip(1 - d, 0, 1) ** 1.6
    c = Canvas(size, size, ss)
    c.over(INK, a)
    return c.image()


def draw_chevron(size=128, ss=4):
    # Points right; the code rotates it. A gold arrowhead with a notched back, kin to the pointer.
    u = size / 128.0
    x, y = grid(size, size, ss)
    x, y = x / u, y / u
    px = 1.0 / u
    o = [(100, 64), (42, 26), (56, 64), (42, 102)]
    sd = sd_poly(x, y, o)
    c = Canvas(size, size, ss)
    c.over(INK, cover(sd - 6, px))
    c.over(lerp_color(GOLD_LIT, EDGE_GOLD, (y - 26) / 76), cover(sd, px))
    return c.image()


def ring_field(x, y, size, radius):
    return np.abs(np.hypot(x - size / 2, y - size / 2) - radius)


def draw_ring_thin(size=256, ss=2):
    # A fine line over a soft ink line: the ripple, the ground ring and the closing flourish.
    x, y = grid(size, size, ss)
    r = size * 0.46
    d = ring_field(x, y, size, r)
    c = Canvas(size, size, ss)
    c.over(INK, np.clip(1 - d / (size * 0.03), 0, 1) * 0.55)
    c.over(np.array([1, 1, 1]), cover(d - size * 0.012, 1.0))
    return c.image()


def draw_marker_ground(size=512, ss=2):
    # A pool of light lying on the ground: drawn thick because perspective squashes it to a thin ellipse.
    x, y = grid(size, size, ss)
    r = size * 0.46
    rad = np.hypot(x - size / 2, y - size / 2)
    d = np.abs(rad - r)
    pool = np.clip(rad / r, 0, 1) ** 2.5 * (rad <= r) * 0.28
    c = Canvas(size, size, ss)
    c.over(np.array([1, 1, 1]), pool)
    c.over(INK, np.clip(1 - d / (size * 0.04), 0, 1) * 0.45)
    c.over(np.array([1, 1, 1]), cover(d - size * 0.016, 1.0))
    return c.image()


# ---------------------------------------------------------------- the plain marker (N-5, replaces the emerald)
PLAIN_WHITE = np.array([1.0, 1.0, 1.0])
PLAIN_INK = np.array([0.05, 0.06, 0.07])


def draw_plain_diamond(size=128, ss=4):
    # White, with a thin dark edge so it holds on bright ground. Shown at 32 px: 7 texels of edge are about 1.75 px.
    u = size / 128.0
    x, y = grid(size, size, ss)
    x, y = x / u, y / u
    px = 1.0 / u
    sd = sd_poly(x, y, [(64, 13), (115, 64), (64, 115), (13, 64)])
    c = Canvas(size, size, ss)
    c.over(PLAIN_INK, cover(sd - 7.0, px))
    c.over(PLAIN_WHITE, cover(sd, px))
    return c.image()


def draw_plain_arrow(size=64, ss=4):
    # A small plain triangle pointing right; the code turns it. Shown at 20 px.
    u = size / 64.0
    x, y = grid(size, size, ss)
    x, y = x / u, y / u
    px = 1.0 / u
    sd = sd_poly(x, y, [(50, 32), (18, 13), (18, 51)])
    c = Canvas(size, size, ss)
    c.over(PLAIN_INK, cover(sd - 5.5, px))
    c.over(PLAIN_WHITE, cover(sd, px))
    return c.image()


# ---------------------------------------------------------------- the hold ring (G-12)
HOLD_R = 0.86        # ring radius / half the texture


def draw_hold_track(size=256, ss=4):
    x, y = grid(size, size, ss)
    r = size / 2 * HOLD_R
    d = ring_field(x, y, size, r)
    c = Canvas(size, size, ss)
    c.over(INK, np.clip(1 - d / 14, 0, 1) * 0.5)
    c.over(np.asarray(CREAM), cover(d - 3.0, 1.0) * 0.9)
    return c.image()


def draw_hold_sweep(size=256, ss=4):
    x, y = grid(size, size, ss)
    r = size / 2 * HOLD_R
    d = ring_field(x, y, size, r)
    c = Canvas(size, size, ss)
    c.over(INK, cover(d - 11.5, 1.0) * 0.85)
    c.over(np.array([1, 1, 1]), cover(d - 8.0, 1.0))
    return c.image()


def draw_hold_jewel(size=64, ss=6):
    # The little stone set at twelve o'clock, where the sweep begins and ends.
    u = size / 64.0
    x, y = grid(size, size, ss)
    x, y = x / u, y / u
    px = 1.0 / u
    o = [(32, 8), (48, 32), (32, 56), (16, 32)]
    facets = [(o, EM_MID), ([(32, 8), (16, 32), (32, 32)], EM_LIT), ([(32, 56), (48, 32), (32, 32)], EM_DEEP)]
    c = Canvas(size, size, ss)
    gem(c, x, y, px, o, facets, 3.0, 4.0)
    return c.image()


def draw_soft_dot(size=64, ss=2):
    x, y = grid(size, size, ss)
    d = np.hypot(x - size / 2, y - size / 2) / (size / 2)
    a = np.clip(1 - d, 0, 1) ** 2
    core = np.clip(1 - d / 0.3, 0, 1)
    c = Canvas(size, size, ss)
    c.over(np.array([1, 1, 1]), np.maximum(a * 0.75, core))
    return c.image()


def draw_disc(size=256, ss=1):
    x, y = grid(size, size, ss)
    d = np.hypot(x - size / 2, y - size / 2) / (size / 2)
    a = np.clip(1 - d, 0, 1) ** 1.8
    c = Canvas(size, size, ss)
    c.over(np.array([1, 1, 1]), a)
    return c.image()


def draw_star(size=128, ss=4):
    x, y = grid(size, size, ss)
    x -= size / 2
    y -= size / 2
    d = star(x, y, size * 0.5)
    c = Canvas(size, size, ss)
    c.over(np.array([1, 1, 1]), cover(d, 1.0))
    return c.image()


def main():
    out = sys.argv[1]
    os.makedirs(out, exist_ok=True)
    if len(sys.argv) > 2 and sys.argv[2] == "plain":
        draw_plain_diamond().save(os.path.join(out, "Marker_Diamond.png"))
        draw_plain_arrow().save(os.path.join(out, "Marker_Arrow.png"))
        return
    if len(sys.argv) > 2 and sys.argv[2] == "candidates":
        for name, fn in {"A_dart": lambda s: draw_dart(s), "B_kite": draw_kite, "C_bead": draw_winged}.items():
            for s in (32, 48, 64, 128):
                fn(s).save(os.path.join(out, f"cand_{name}_{s}.png"))
        return
    for s in (32, 48, 64):
        for state in ("normal", "hover", "press"):
            draw_dart(s, state).save(os.path.join(out, f"Cursor_{s}_{state}.png"))
    draw_marker_gem().save(os.path.join(out, "Marker_Gem.png"))
    draw_marker_glint().save(os.path.join(out, "Marker_Glint.png"))
    draw_halo().save(os.path.join(out, "Marker_Halo.png"))
    draw_chevron().save(os.path.join(out, "Marker_Chevron.png"))
    draw_ring_thin().save(os.path.join(out, "Ring_Thin.png"))
    draw_marker_ground().save(os.path.join(out, "Marker_Ground.png"))
    draw_hold_track().save(os.path.join(out, "Hold_Track.png"))
    draw_hold_sweep().save(os.path.join(out, "Hold_Sweep.png"))
    draw_hold_jewel().save(os.path.join(out, "Hold_Jewel.png"))
    draw_soft_dot().save(os.path.join(out, "Soft_Dot.png"))
    draw_disc().save(os.path.join(out, "Soft_Disc.png"))
    draw_star().save(os.path.join(out, "Spark_Star.png"))


if __name__ == "__main__":
    main()
