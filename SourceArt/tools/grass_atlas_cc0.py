"""Oz's meadow grass atlas from CC0 hand-painted art (2026-10-30, Chapter 2's request; user: "the grass is just some
grass put down... is there better-modelled grass"). 2048 x 2048, 2 x 2 cells of 1024, each cell's bottom edge is the
ground and the grass grows up from it, the same layout as T_OzGrassAtlas:

    top-left  dense grass                 top-right  tall wild grass with plumes
    bottom-left grass with daisies        bottom-right grass with buttercups and purple spikes

Sources (SourceArt/free_assets_grass/README.md): FabinhoSC's "Stylized Grass and Bush Textures" (OpenGameArt, CC0)
for the grass and the spiky flowers, Quaternius' Stylized Nature MegaKit flower sheet (CC0) for the daisy and
buttercup heads. Leaf colour only, no baked light: greens pulled towards one leaf green, a little darker at the
root and yellower at the tips; the shader tints them by the ground. Transparent pixels carry the nearest leaf colour
outward (no black fringes under mipmapping).

    uv run --no-project --with pillow --with numpy python SourceArt/tools/grass_atlas_cc0.py
"""
import os
import random
from collections import deque

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SRC = os.path.join(ROOT, "SourceArt", "free_assets_grass", "source")
OUT = os.path.join(ROOT, "SourceArt", "free_assets_grass", "T_OzGrassAtlas_CC0.png")
CELL = 1024
rng = random.Random(7)


def load(name):
    return Image.open(os.path.join(SRC, name)).convert("RGBA")


def trim(im):
    return im.crop(im.getchannel("A").point(lambda a: 255 if a > 16 else 0).getbbox())


def place(cell, im, cx, width, flip=False):
    """Pastes `im` (trimmed) `width` px wide, centred at x = cx, standing on the cell's bottom edge."""
    im = trim(im)
    if flip:
        im = im.transpose(Image.FLIP_LEFT_RIGHT)
    h = int(im.height * width / im.width)
    im = im.resize((width, h), Image.LANCZOS)
    cell.alpha_composite(im, (int(cx - width / 2), CELL - h))


def leaf_green(cell, strength=0.55):
    """Pulls the greens towards one leaf green with a root-to-tip gradient (darker root, yellower tip); flowers
    (anything not green) are left alone."""
    a = np.asarray(cell).astype(np.float32)
    rgb = a[..., :3] / 255.0
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    green = (g > r * 0.9) & (g > b * 1.1) & (a[..., 3] > 0)
    y = np.linspace(1.0, 0.0, CELL)[:, None] * np.ones((1, CELL))          # 1 at the top (tips), 0 at the root
    target = np.stack([0.30 + 0.22 * y, 0.50 + 0.18 * y, 0.16 + 0.02 * y], -1)
    lum = (0.3 * r + 0.59 * g + 0.11 * b)[..., None]
    shaded = target * (0.55 + 0.9 * lum)                                      # keep the painted blade detail
    out = rgb.copy()
    out[green] = rgb[green] * (1 - strength) + shaded[green] * strength
    a[..., :3] = np.clip(out, 0, 1) * 255
    return Image.fromarray(a.astype(np.uint8), "RGBA")


def flower_heads():
    """The MegaKit flower sheet's blobs, largest first: (image, mean colour)."""
    sheet = np.asarray(load("MegaKit_Flowers.png"))
    alpha = sheet[..., 3] > 20
    seen = np.zeros(alpha.shape, bool)
    heads = []
    h, w = alpha.shape
    for y0 in range(0, h, 6):
        for x0 in range(0, w, 6):
            if not alpha[y0, x0] or seen[y0, x0]:
                continue
            q = deque([(y0, x0)])
            seen[y0, x0] = True
            pts = []
            while q:
                y, x = q.popleft()
                pts.append((y, x))
                for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    ny, nx = y + dy, x + dx
                    if 0 <= ny < h and 0 <= nx < w and alpha[ny, nx] and not seen[ny, nx]:
                        seen[ny, nx] = True
                        q.append((ny, nx))
            if len(pts) < 2000:
                continue
            ys, xs = zip(*pts)
            mask = np.zeros(alpha.shape, bool)
            mask[ys, xs] = True
            crop = sheet.copy()
            crop[~mask, 3] = 0
            box = (min(xs), min(ys), max(xs) + 1, max(ys) + 1)
            img = Image.fromarray(crop, "RGBA").crop(box)
            heads.append((img, sheet[ys, xs, :3].mean(0)))
    return heads


def recolour(img, fn):
    a = np.asarray(img).astype(np.float32)
    a[..., :3] = fn(a[..., :3] / 255.0) * 255
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "RGBA")


def daisy(head):
    """A peach five-petal head made a white daisy: light petals go near-white, the orange middle stays yellow."""
    def f(c):
        sat = c.max(-1) - c.min(-1)
        warm = (c[..., 0] > 0.8) & (c[..., 2] < 0.35) & (sat > 0.45)       # the orange-yellow middle
        out = np.where(warm[..., None], np.stack([np.full(c.shape[:2], 0.98), np.full(c.shape[:2], 0.80), np.full(c.shape[:2], 0.18)], -1),
                       0.93 + 0.07 * c.mean(-1, keepdims=True))
        return out
    return recolour(head, f)


def stems_and_heads(cell, head, count, size, top, bottom, rng):
    """Thin green stems from the ground with a flower head on each."""
    d = ImageDraw.Draw(cell)
    for _ in range(count):
        x = rng.randint(120, CELL - 120)
        ty = rng.randint(top, bottom)
        lean = rng.randint(-40, 40)
        d.line([(x, CELL), (x + lean // 2, (CELL + ty) // 2), (x + lean, ty)], fill=(70, 120, 40, 255), width=7)
        s = int(size * rng.uniform(0.8, 1.15))
        hd = head.resize((s, int(head.height * s / head.width)), Image.LANCZOS)
        cell.alpha_composite(hd, (x + lean - s // 2, ty - hd.height // 2))


def bleed(img, rounds=24):
    """Transparent pixels take the colour of their nearest opaque neighbour (alpha unchanged)."""
    a = np.asarray(img).astype(np.float32)
    rgb, alpha = a[..., :3].copy(), a[..., 3]
    known = alpha > 8
    for _ in range(rounds):
        if known.all():
            break
        acc = np.zeros_like(rgb)
        cnt = np.zeros(alpha.shape, np.float32)
        for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            k = np.roll(known, (dy, dx), (0, 1))
            acc += np.roll(rgb, (dy, dx), (0, 1)) * k[..., None]
            cnt += k
        grow = (~known) & (cnt > 0)
        rgb[grow] = acc[grow] / cnt[grow][..., None]
        known = known | grow
    rgb[~known] = rgb[known].mean(0)
    a[..., :3] = rgb
    return Image.fromarray(a.astype(np.uint8), "RGBA")


def main():
    dense_a, plumes, spikes, dense_b = load("grassbrushcc001.png"), load("grassbrushcc002.png"), load("grassbushcc005.png"), load("grassbushcc008.png")
    heads = flower_heads()
    peach = min(heads, key=lambda h: abs(h[1][0] - 0.92 * 255) + abs(h[1][1] - 0.75 * 255) + abs(h[1][2] - 0.55 * 255))[0]
    yellow = max(heads, key=lambda h: h[1][0] + h[1][1] - 2 * h[1][2])[0]

    def grass_bed():
        c = Image.new("RGBA", (CELL, CELL), (0, 0, 0, 0))
        place(c, dense_b, 300, 620)
        place(c, dense_a, 720, 600, flip=True)
        place(c, dense_a, 512, 700)
        return c

    cells = []
    # 1 dense grass
    c = grass_bed()
    place(c, dense_b, 160, 380, flip=True)
    place(c, dense_b, 870, 380)
    cells.append(leaf_green(c))
    # 2 tall wild grass with plumes
    c = Image.new("RGBA", (CELL, CELL), (0, 0, 0, 0))
    place(c, plumes, 330, 600)
    place(c, plumes, 700, 560, flip=True)
    place(c, dense_a, 512, 520)
    c = recolour(c, lambda x: np.clip(x * np.array([1.25, 1.3, 1.1]) + 0.04, 0, 1))   # the plume grass is painted dark
    cells.append(leaf_green(c, 0.45))
    # 3 grass with daisies
    c = grass_bed()
    stems_and_heads(c, daisy(peach), 7, 90, 330, 560, rng)
    cells.append(leaf_green(c))
    # 4 grass with buttercups and purple spikes
    c = grass_bed()
    purple = recolour(spikes, lambda x: np.where((x[..., :1] > x[..., 1:2] * 1.4), x[..., [0, 1, 2]] * [0.62, 0.45, 1.0] + [0, 0, 0.35], x))
    place(c, purple, 250, 560)
    place(c, purple, 790, 520, flip=True)
    stems_and_heads(c, yellow, 6, 70, 420, 620, rng)
    cells.append(leaf_green(c))

    atlas = Image.new("RGBA", (2 * CELL, 2 * CELL), (0, 0, 0, 0))
    for i, c in enumerate(cells):
        atlas.alpha_composite(c, ((i % 2) * CELL, (i // 2) * CELL))
    atlas = bleed(atlas)
    atlas.save(OUT)
    print(f"[grass] {OUT}: {atlas.size}")


if __name__ == "__main__":
    main()
