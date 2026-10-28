"""Draws the Kansas prairie's grass atlas for the Prologue (2 x 2 cells, transparent background):
  cell 0 (bottom left)  dense sun-burnt bunch grass
  cell 1 (bottom right) tall bluestem with seed heads
  cell 2 (top left)     short dry grass, a little greener at the roots
  cell 3 (top right)    tall grass with bare seed stems
After ART-025: straw golds and dusty tans, as in "the sun had burned the tops of the long blades
until they were the same gray color to be seen everywhere". The game bends the cards in the wind,
lights them and greys the whole picture; the colours here are the plants' own. Transparent pixels
carry a mid straw so mip-mapped edges don't go dark.

  python -I SourceArt/tools/prairie_atlas.py Assets/_Project/Art/Environment/Ch0/Textures/T_PrairieGrassAtlas.png
"""
import math
import random
import sys

from PIL import Image, ImageDraw, ImageFilter

CELL = 512
SS = 2  # supersampling


def lerp(a, b, t):
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(len(a)))


def blade(draw, x0, size, length, lean, width, root, tip):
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
    for half, shade in ((pts_left, 1.0), (pts_right, 0.8)):
        for i in range(steps):
            t = (i + 0.5) / steps
            c = lerp(root, tip, t ** 0.7)
            c = tuple(min(255, int(v * shade)) for v in c)
            draw.polygon([half[i], half[i + 1], mid[i + 1], mid[i]], fill=c + (255,))


ROOTS = [(104, 92, 58), (118, 104, 62), (96, 96, 60), (124, 108, 70)]
TIPS = [(222, 192, 124), (206, 172, 102), (232, 206, 146), (190, 160, 96), (214, 196, 150)]
GREEN_ROOTS = [(88, 98, 52), (100, 108, 58)]


def grass(draw, rng, size, count, tall=1.0, roots=ROOTS, lean=0.2):
    for _ in range(count):
        x0 = rng.uniform(0.06, 0.94) * size
        length = rng.uniform(0.45, 0.97) * tall
        blade(draw, x0, size, min(length, 0.98), rng.uniform(-lean, lean), rng.uniform(0.018, 0.034),
              rng.choice(roots), rng.choice(TIPS))


def stem(draw, x0, size, top, lean, colour=(150, 128, 82)):
    pts = [(x0 + lean * (i / 10) ** 2 * size, size - (size - top) * i / 10) for i in range(11)]
    draw.line(pts, fill=colour + (255,), width=max(2, int(0.007 * size)))
    return pts[-1]


def bluestem_head(draw, rng, x, y, size):
    """Big bluestem's 'turkey foot': three thin spikes splaying from the top."""
    for a in (-28, 0, 26):
        a = math.radians(a + rng.uniform(-8, 8))
        for k in range(8):
            r = 0.006 * size
            ox, oy = x + math.sin(a) * k * 0.011 * size, y - math.cos(a) * k * 0.011 * size
            draw.ellipse([ox - r, oy - r * 1.6, ox + r, oy + r * 1.6], fill=(150, 122, 84, 255))


def cell(kind, seed):
    size = CELL * SS
    img = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    draw = ImageDraw.Draw(img)
    rng = random.Random(seed)
    if kind == 0:
        grass(draw, rng, size, 54)
    elif kind == 1:
        grass(draw, rng, size, 30, tall=0.85)
        for _ in range(6):
            x0 = rng.uniform(0.2, 0.8) * size
            top = stem(draw, x0, size, rng.uniform(0.14, 0.26) * size, rng.uniform(-0.08, 0.08))
            bluestem_head(draw, rng, top[0], top[1], size)
        grass(draw, rng, size, 10, tall=0.5)
    elif kind == 2:
        grass(draw, rng, size, 40, tall=0.6, roots=GREEN_ROOTS + ROOTS, lean=0.28)
    else:
        grass(draw, rng, size, 34, tall=0.95)
        # Bare seed stems only: drawn heads read as bright flecks across the field in game (2026-10-28 look pass).
        for _ in range(7):
            x0 = rng.uniform(0.15, 0.85) * size
            stem(draw, x0, size, rng.uniform(0.06, 0.22) * size, rng.choice((-1, 1)) * 0.05)
    return img.resize((CELL, CELL), Image.LANCZOS)


def main(out):
    atlas = Image.new("RGBA", (CELL * 2, CELL * 2), (0, 0, 0, 0))
    # PIL's y runs down; Unity's v runs up: cell 0 bottom left, 1 bottom right, 2 top left, 3 top right.
    for kind, (cx, cy) in enumerate(((0, 1), (1, 1), (0, 0), (1, 0))):
        atlas.paste(cell(kind, 300 + kind), (cx * CELL, cy * CELL))
    # Bleed colour into the transparent pixels: blur colour weighted by alpha, then divide the alpha back
    # out, so the edges carry the blades' own straw instead of darkening toward transparent black.
    r, g, b, a = atlas.split()
    weighted = [Image.composite(ch, Image.new("L", atlas.size, 0), a) for ch in (r, g, b)]
    blurred = [ch.filter(ImageFilter.GaussianBlur(8)) for ch in weighted]
    alpha_blur = a.filter(ImageFilter.GaussianBlur(8))
    straw = (176, 150, 96)
    px_a = alpha_blur.load()
    channels = [ch.load() for ch in blurred]
    base = Image.new("RGB", atlas.size, straw)
    px_b = base.load()
    w, h = atlas.size
    for y in range(h):
        for x in range(w):
            wa = px_a[x, y]
            if wa > 8:
                px_b[x, y] = tuple(min(255, channels[i][x, y] * 255 // wa) for i in range(3))
    out_img = Image.merge("RGBA", (*base.split(), a))
    out_img.paste(atlas, (0, 0), atlas)
    out_img.save(out)


if __name__ == "__main__":
    main(sys.argv[1])
