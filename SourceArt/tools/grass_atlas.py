"""(Superseded 2026-10-30 by the CC0 atlas, grass_atlas_pack.py; kept for reference.) Draws the meadow's grass-and-wildflower atlas for Chapter 1 (2 x 2 cells, transparent background):
  cell 0 (bottom left)  dense grass blades
  cell 1 (bottom right) taller wild grass with seed heads
  cell 2 (top left)     daisies in grass
  cell 3 (top right)    buttercups and purple spikes in grass
Each cell's bottom edge is the ground. The game bends the cards in the wind and lights them; the
colours here are the plants' own. Transparent pixels carry the nearest blades' green so mip-mapped edges don't
go dark.

  python SourceArt/tools/grass_atlas.py Assets/_Project/Art/Environment/Ch1/T_OzGrassAtlas.png
"""
import math
import random
import sys

from PIL import Image, ImageDraw, ImageFilter

CELL = 512
SS = 2  # supersampling


def lerp(a, b, t):
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(len(a)))


def blade(draw, rng, x0, size, length, lean, width, root, tip):
    """A tapered, gently curved blade from (x0, ground) up `length`, leaning `lean` sideways."""
    steps = 24
    pts_left, pts_right = [], []
    for i in range(steps + 1):
        t = i / steps
        x = x0 + lean * t * t * size
        y = size - t * length * size
        w = width * (1 - t) ** 0.9 * size
        dx = 2 * lean * t * size
        dy = -length * size
        n = math.hypot(dx, dy) or 1
        nx, ny = -dy / n, dx / n
        pts_left.append((x + nx * w / 2, y + ny * w / 2))
        pts_right.append((x - nx * w / 2, y - ny * w / 2))
    # Two halves in slightly different shades, as a folded blade catches the light.
    mid = [(l[0] * 0.5 + r[0] * 0.5, l[1] * 0.5 + r[1] * 0.5) for l, r in zip(pts_left, pts_right)]
    for half, shade in ((pts_left, 1.0), (pts_right, 0.82)):
        for i in range(steps):
            t = (i + 0.5) / steps
            c = lerp(root, tip, t ** 0.8)
            c = tuple(min(255, int(v * shade)) for v in c)
            draw.polygon([half[i], half[i + 1], mid[i + 1], mid[i]], fill=c + (255,))


def grass(draw, rng, size, count, tall=1.0):
    roots = [(46, 82, 26), (58, 96, 30), (40, 74, 30)]
    tips = [(150, 196, 74), (176, 206, 92), (128, 182, 70), (196, 204, 104)]
    for _ in range(count):
        x0 = rng.uniform(0.08, 0.92) * size
        length = rng.uniform(0.45, 0.95) * tall
        blade(draw, rng, x0, size, min(length, 0.97), rng.uniform(-0.18, 0.18), rng.uniform(0.022, 0.04),
              rng.choice(roots), rng.choice(tips))


def seed_head(draw, rng, x, y, size):
    for k in range(9):
        a = math.radians(rng.uniform(-35, 35))
        ox, oy = x + math.sin(a) * k * 0.006 * size, y + k * 0.012 * size
        r = 0.007 * size
        draw.ellipse([ox - r, oy - r * 1.8, ox + r, oy + r * 1.8], fill=(196, 188, 150, 255))


def stem(draw, x0, size, top, lean, colour=(70, 112, 40)):
    pts = [(x0 + lean * (i / 10) ** 2 * size, size - (size - top) * i / 10) for i in range(11)]
    draw.line(pts, fill=colour + (255,), width=max(2, int(0.008 * size)))
    return pts[-1]


def daisy(draw, rng, x, y, size):
    r = rng.uniform(0.028, 0.04) * size
    for k in range(12):
        a = 2 * math.pi * k / 12 + rng.uniform(-0.1, 0.1)
        px, py = x + math.cos(a) * r, y + math.sin(a) * r * 0.55
        draw.ellipse([px - r * 0.55, py - r * 0.28, px + r * 0.55, py + r * 0.28], fill=(250, 248, 238, 255))
    draw.ellipse([x - r * 0.38, y - r * 0.3, x + r * 0.38, y + r * 0.3], fill=(240, 186, 40, 255))


def buttercup(draw, rng, x, y, size):
    r = rng.uniform(0.018, 0.026) * size
    for k in range(5):
        a = 2 * math.pi * k / 5
        px, py = x + math.cos(a) * r * 0.6, y + math.sin(a) * r * 0.45
        draw.ellipse([px - r * 0.6, py - r * 0.5, px + r * 0.6, py + r * 0.5], fill=(252, 206, 36, 255))
    draw.ellipse([x - r * 0.3, y - r * 0.25, x + r * 0.3, y + r * 0.25], fill=(214, 150, 20, 255))


def spike(draw, rng, x, y, size):
    for k in range(10):
        r = (0.014 - k * 0.0009) * size
        cy = y + k * 0.016 * size
        c = lerp((150, 110, 214), (110, 80, 180), k / 10)
        draw.ellipse([x - r, cy - r * 1.3, x + r, cy + r * 1.3], fill=c + (255,))


def cell(kind, seed):
    size = CELL * SS
    img = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    draw = ImageDraw.Draw(img)
    rng = random.Random(seed)
    if kind == 0:
        grass(draw, rng, size, 46)
    elif kind == 1:
        grass(draw, rng, size, 26, tall=1.05)
        for _ in range(5):
            x0 = rng.uniform(0.2, 0.8) * size
            top = stem(draw, x0, size, rng.uniform(0.04, 0.2) * size, rng.uniform(-0.1, 0.1), (120, 140, 60))
            seed_head(draw, rng, top[0], top[1], size)
    elif kind == 2:
        grass(draw, rng, size, 20, tall=0.6)
        for _ in range(6):
            x0 = rng.uniform(0.15, 0.85) * size
            top = stem(draw, x0, size, rng.uniform(0.3, 0.6) * size, rng.uniform(-0.08, 0.08))
            daisy(draw, rng, top[0], top[1], size)
        grass(draw, rng, size, 10, tall=0.4)
    else:
        grass(draw, rng, size, 18, tall=0.6)
        for _ in range(3):
            x0 = rng.uniform(0.2, 0.8) * size
            top = stem(draw, x0, size, rng.uniform(0.15, 0.3) * size, rng.uniform(-0.05, 0.05))
            spike(draw, rng, top[0], top[1], size)
        for _ in range(6):
            x0 = rng.uniform(0.12, 0.88) * size
            top = stem(draw, x0, size, rng.uniform(0.38, 0.62) * size, rng.uniform(-0.08, 0.08))
            buttercup(draw, rng, top[0], top[1], size)
        grass(draw, rng, size, 8, tall=0.4)
    # Resize premultiplied, so the transparent black round the blades never darkens their edges.
    return img.convert("RGBa").resize((CELL, CELL), Image.LANCZOS).convert("RGBA")


def main(out):
    atlas = Image.new("RGBA", (CELL * 2, CELL * 2), (0, 0, 0, 0))
    # PIL's y runs down; Unity's v runs up: cell 0 bottom left, 1 bottom right, 2 top left, 3 top right.
    for kind, (cx, cy) in enumerate(((0, 1), (1, 1), (0, 0), (1, 0))):
        atlas.paste(cell(kind, 100 + kind), (cx * CELL, cy * CELL))
    # Bleed colour into the transparent pixels: blur colour weighted by alpha, then divide the alpha back
    # out, so mip-mapped edges carry the blades' own greens instead of darkening toward transparent black
    # (the old plain blur left a black rim round every tuft).
    import numpy as np
    px = np.asarray(atlas).astype(np.float32) / 255.0
    alpha = px[..., 3:4]
    premultiplied = Image.fromarray((np.concatenate([px[..., :3] * alpha, alpha], -1) * 255).astype(np.uint8), "RGBA")
    filled = np.zeros_like(px[..., :3])
    weight = np.zeros_like(alpha)
    for radius in (2, 6, 16, 40, 90):
        blurred = np.asarray(premultiplied.filter(ImageFilter.GaussianBlur(radius))).astype(np.float32) / 255.0
        a = blurred[..., 3:4]
        take = (weight < 0.5) & (a > 0.06)
        filled = np.where(take, blurred[..., :3] / np.maximum(a, 1e-4), filled)
        weight = np.where(take, 1.0, weight)
    filled = np.where(weight > 0.5, filled, np.array([88, 128, 48], np.float32) / 255.0)
    # Opaque pixels keep their own colour; the rest take the bleed, blended by their alpha.
    rgb = px[..., :3] * alpha + filled * (1.0 - alpha)
    out_img = Image.fromarray((np.concatenate([np.clip(rgb, 0, 1), alpha], -1) * 255 + 0.5).astype(np.uint8), "RGBA")
    out_img.save(out)


if __name__ == "__main__":
    main(sys.argv[1])
