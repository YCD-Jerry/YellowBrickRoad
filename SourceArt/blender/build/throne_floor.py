"""The throne room's floor (Chapter 6): green marble covered with large emeralds set closely together.

Book XI (1900): "It was a big, round room with a high arched roof, and the walls and ceiling and floor were
covered with large emeralds set closely together." So the whole floor is emeralds, close-set, on green marble:
a lattice of large cut emeralds (rotated squares, a lighter table and four facets, a thin gold setting each),
a ring of larger emeralds round a gold band at the edge, and an eight-pointed star of them under the dome's
middle. Base: Poly Haven "Marble 01" by Rob Tuytel (CC0), tinted to emerald stone.

The floor is a Unity cylinder's top cap, whose UVs span the disc in 0..1, so the texture is the disc seen
from above, 23.6 m across.

Run: uv run --no-project --with pillow --with numpy python throne_floor.py <marble_diffuse.jpg> <out.png>
"""
import math
import random
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

SIZE = 2048
METRES = 23.6                      # the floor disc's diameter
PX = SIZE / METRES                 # pixels per metre


def tinted_marble(path):
    # The marble's slabs tiled 3 x 3 over the floor (about 8 m each would read as one slab).
    tile = Image.open(path).convert("L").resize((SIZE // 3 + 1, SIZE // 3 + 1), Image.LANCZOS)
    marble = Image.new("L", (SIZE, SIZE))
    for i in range(3):
        for j in range(3):
            marble.paste(tile, (i * (SIZE // 3), j * (SIZE // 3)))
    m = np.asarray(marble, dtype=np.float32) / 255.0
    # Pale veined stone -> deep emerald stone with lighter veins.
    dark = np.array([0.10, 0.30, 0.22])
    light = np.array([0.46, 0.72, 0.58])
    rgb = dark + (light - dark) * m[..., None] ** 1.6
    return Image.fromarray((np.clip(rgb, 0, 1) * 255).astype(np.uint8), "RGB")


RNG = random.Random(1900)


def vary(colour, amount):
    return tuple(max(0, min(255, int(v * amount))) for v in colour)


def emerald(draw, cx, cy, r, angle=0.0, shade=1.0):
    """A cut emerald seen from above: a square table and four facets, in a thin gold setting. `shade` varies
    its colour and brightness from its neighbours'; the facets differ gently (polished, not moulded)."""
    def corner(k, rr):
        a = math.radians(angle + 90 * k)
        return (cx + rr * math.cos(a), cy + rr * math.sin(a))
    outer = [corner(k, r) for k in range(4)]
    table = [corner(k, r * 0.5) for k in range(4)]
    gold = (196, 160, 72)
    draw.polygon([corner(k, r * 1.12) for k in range(4)], fill=gold)
    # Facets: lit from the top left, darker to the bottom right.
    shades = [(64, 190, 116), (46, 160, 96), (38, 140, 84), (54, 176, 106)]
    for k in range(4):
        draw.polygon([outer[k], outer[(k + 1) % 4], table[(k + 1) % 4], table[k]], fill=vary(shades[k], shade))
    draw.polygon(table, fill=vary((80, 206, 132), shade))
    # A glint on the table.
    gx, gy = corner(3, r * 0.22)
    draw.ellipse([gx - r * 0.08, gy - r * 0.08, gx + r * 0.08, gy + r * 0.08], fill=(210, 255, 225))


def main(marble_path, out_path):
    img = tinted_marble(marble_path)
    draw = ImageDraw.Draw(img)
    c = SIZE / 2
    radius = SIZE / 2

    # The close-set lattice: lozenge emeralds 0.36 m point to point on a 0.42 m diagonal grid, nearly
    # touching, inside the gold band, each a little lighter or darker, greener or bluer than the next (±10%).
    step = 0.42 * PX
    r = 0.18 * PX
    inner = radius - 1.1 * PX
    star = 2.6 * PX
    n = int(radius / step) + 2
    for i in range(-n, n + 1):
        for j in range(-2 * n, 2 * n + 1):
            x = c + i * step + (step / 2 if j % 2 else 0)
            y = c + j * step * 0.5
            d = math.hypot(x - c, y - c)
            if d + r > inner or d < star - r:
                continue
            emerald(draw, x, y, r, shade=RNG.uniform(0.9, 1.1))

    # The gold band at the edge and a ring of larger emeralds in it.
    band_out, band_in = radius - 0.25 * PX, radius - 1.0 * PX
    draw.ellipse([c - band_out, c - band_out, c + band_out, c + band_out], outline=(196, 160, 72), width=int(0.08 * PX))
    draw.ellipse([c - band_in, c - band_in, c + band_in, c + band_in], outline=(196, 160, 72), width=int(0.08 * PX))
    ring = (band_out + band_in) / 2
    count = 48
    for k in range(count):
        a = 2 * math.pi * k / count
        emerald(draw, c + ring * math.cos(a), c + ring * math.sin(a), 0.32 * PX, math.degrees(a))

    # The eight-pointed star in the middle, the room's centre: a bright gold medallion in a double gold ring,
    # sixteen rays (eight long in bright green and gold, eight short in gold), one great emerald.
    gold, pale_gold = (222, 184, 84), (246, 216, 128)
    draw.ellipse([c - star, c - star, c + star, c + star], fill=(40, 120, 80), outline=gold, width=int(0.12 * PX))
    draw.ellipse([c - star * 0.9, c - star * 0.9, c + star * 0.9, c + star * 0.9], outline=pale_gold, width=int(0.05 * PX))
    for k in range(16):
        a = 2 * math.pi * k / 16
        long = k % 2 == 0
        length = star * (0.86 if long else 0.6)
        side = (0.36 if long else 0.24) * PX
        tip = (c + length * math.cos(a), c + length * math.sin(a))
        left = (c + side * math.cos(a + math.pi / 2), c + side * math.sin(a + math.pi / 2))
        right = (c + side * math.cos(a - math.pi / 2), c + side * math.sin(a - math.pi / 2))
        draw.polygon([tip, left, right], fill=gold if long else pale_gold)
        if long:
            # A bright emerald inlaid down the middle of each long ray, lit side and shade side.
            mid = (c + length * 0.88 * math.cos(a), c + length * 0.88 * math.sin(a))
            inner_l = (c + side * 0.55 * math.cos(a + math.pi / 2), c + side * 0.55 * math.sin(a + math.pi / 2))
            inner_r = (c + side * 0.55 * math.cos(a - math.pi / 2), c + side * 0.55 * math.sin(a - math.pi / 2))
            draw.polygon([mid, inner_l, (c, c)], fill=(110, 236, 150))
            draw.polygon([mid, inner_r, (c, c)], fill=(60, 196, 112))
    draw.ellipse([c - 1.0 * PX, c - 1.0 * PX, c + 1.0 * PX, c + 1.0 * PX], fill=gold)
    emerald(draw, c, c, 0.85 * PX, shade=1.15)

    # Soften the drawn edges a touch, then the marble's own veining over the stones, faintly.
    img = img.filter(ImageFilter.GaussianBlur(0.6))
    marble = tinted_marble(marble_path)
    img = Image.blend(img, marble, 0.12)
    img.save(out_path)
    print(out_path, img.size)


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
