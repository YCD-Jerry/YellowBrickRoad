"""Line guides for the Emerald City's gate (ART-235, 2026-11-04, art pipeline), from Chapter 6's measurements.

The opening is 4.30 m wide, an elliptical arch springing at 5.40 m to a crown of 7.50 m. The frame is 10.84 m wide and 9 m high.
Beyond the posts it carries on the wall's own profile, measured on SM_EC_WallSegment: its solid top at 6.6 m (only the wall's
finials reach 8 m), 4.25 m thick. The leaves swing north into a pocket 6 m wide behind the arch. 150 px per metre, ground at
y = 1430, centre at x = 1024; the leaves at 190 px per metre, ground at y = 1480. No text.

    uv run --no-project --with pillow python SourceArt/tools/citygate_guides.py
"""
import math
import os

from PIL import Image, ImageDraw

OUT = "SourceArt/concept/ref/ART-235"
W, H, CX, GROUND, PPM = 2048, 1536, 1024, 1430, 150
HALF, SPRING, CROWN = 2.15, 5.4, 7.5
POST, FRAME, BLOCK_TOP, TOP, WING_TOP = 3.6, 5.42, 8.4, 9.0, 6.6
WALL, POST_OUT, LEAF_PLANE, POCKET = 2.13, 2.38, 0.45, 3.0
BACK, LINE, STONE, DARK, HOLE, BAND, GOLD = (205, 205, 205), (30, 30, 30), (92, 142, 108), (70, 116, 86), (14, 12, 10), (120, 168, 134), (196, 170, 96)


def p(x, h, ppm=PPM, ground=GROUND):
    return (CX + x * ppm, ground - h * ppm)


def arch(half=HALF, spring=SPRING, crown=CROWN, ppm=PPM, ground=GROUND):
    pts = [p(-half, 0, ppm, ground), p(-half, spring, ppm, ground)]
    for i in range(1, 60):
        a = math.pi - math.pi * i / 60
        pts.append(p(half * math.cos(a), spring + (crown - spring) * math.sin(a), ppm, ground))
    return pts + [p(half, spring, ppm, ground), p(half, 0, ppm, ground)]


def rect(d, x0, h0, x1, h1, fill):
    d.rectangle([p(min(x0, x1), max(h0, h1)), p(max(x0, x1), min(h0, h1))], fill=fill, outline=LINE, width=3)


def elevation():
    """Front and back share an outline: the block over the opening, the posts, the wings on the wall's profile."""
    im = Image.new("RGB", (W, H), BACK)
    d = ImageDraw.Draw(im)
    for s in (-1, 1):
        rect(d, s * POST, 0, s * FRAME, WING_TOP, STONE)
        rect(d, s * POST, 0, s * FRAME, 0.8, DARK)
        rect(d, s * POST, 4.7, s * FRAME, 5.3, BAND)
        rect(d, s * POST, 5.3, s * FRAME, 6.0, DARK)
    rect(d, -POST, 0, POST, BLOCK_TOP, STONE)
    d.polygon([p(-0.45, BLOCK_TOP), p(0, TOP), p(0.45, BLOCK_TOP)], fill=BAND, outline=LINE)
    for s in (-1, 1):
        rect(d, s * HALF, 0, s * POST, 8.0, DARK)
    ring = arch(HALF + 0.35, SPRING, CROWN + 0.45)
    d.polygon(ring, fill=BAND, outline=LINE)
    d.polygon(arch(), fill=HOLE, outline=LINE)
    return im


def side():
    """Seen along the wall, south (the road) to the left: the wall's end, the posts standing out to the south and the block stopping at the leaf plane."""
    im = Image.new("RGB", (W, H), BACK)
    d = ImageDraw.Draw(im)
    rect(d, -POST_OUT, 0, LEAF_PLANE, BLOCK_TOP, STONE)
    d.polygon([p(-1.2, BLOCK_TOP), p(-0.9, TOP), p(-0.6, BLOCK_TOP)], fill=BAND, outline=LINE)
    rect(d, -WALL, 0, WALL, WING_TOP, DARK)
    return im


def plan():
    """From above, south at the bottom, for reading only: the solid stone, the opening, the pocket and the leaves shut and open."""
    im = Image.new("RGB", (W, H), BACK)
    d = ImageDraw.Draw(im)
    def q(x, z):
        return (CX + x * PPM, 768 - z * PPM)
    d.rectangle([q(-FRAME, WALL), q(FRAME, -WALL)], fill=STONE, outline=LINE, width=3)
    for s in (-1, 1):
        d.rectangle([q(min(s * HALF, s * POST), -WALL), q(max(s * HALF, s * POST), -POST_OUT)], fill=DARK, outline=LINE, width=3)
    d.rectangle([q(-POCKET, WALL), q(POCKET, LEAF_PLANE)], fill=BACK, outline=LINE, width=3)
    d.rectangle([q(-HALF, LEAF_PLANE), q(HALF, -WALL)], fill=HOLE)
    d.rectangle([q(-HALF, LEAF_PLANE + 0.5), q(HALF, LEAF_PLANE)], fill=GOLD, outline=LINE, width=2)
    for s in (-1, 1):
        d.rectangle([q(min(s * HALF, s * (HALF + 0.5)), LEAF_PLANE + HALF), q(max(s * HALF, s * (HALF + 0.5)), LEAF_PLANE)], outline=GOLD, width=3)
    return im


def leaves():
    """Both leaves shut, one picture, the seam at x = 1024: 4.30 m wide and 7.50 m high at the crown."""
    im = Image.new("RGB", (W, H), BACK)
    d = ImageDraw.Draw(im)
    d.polygon(arch(ppm=190, ground=1480), fill=GOLD, outline=LINE)
    d.line([p(0, 0, 190, 1480), p(0, CROWN, 190, 1480)], fill=LINE, width=3)
    return im


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    elevation().save(f"{OUT}/GUIDE_front.png")
    elevation().save(f"{OUT}/GUIDE_back.png")
    side().save(f"{OUT}/GUIDE_side.png")
    plan().save(f"{OUT}/GUIDE_plan.png")
    leaves().save(f"{OUT}/GUIDE_leaves.png")
