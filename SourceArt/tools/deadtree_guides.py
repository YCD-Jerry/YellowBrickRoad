"""Line guides for the Chapter 4 bridge tree (ART-234, 2026-11-04, art pipeline), from Chapter 4's numbers (OzProps4 k_Bridge*).

The trunk above the cut is 19.2 m long, lying with its butt to one side: 1.30 m thick at the butt, 0.85 m at 16 m, where
the walk ends, no branch before that. The stump is 0.8 m high, its top the same 1.30 m circle, spreading to 2.2 m at
the ground on five roots. No text, for GPT to paint over and to check what comes back.

    uv run --no-project --with pillow python SourceArt/tools/deadtree_guides.py
"""
import math
import os

from PIL import Image, ImageDraw

OUT = "SourceArt/concept/ref/ART-234"
W, H = 2048, 1536
BACK, LINE, BARK, CUT = (205, 205, 205), (30, 30, 30), (120, 104, 88), (196, 170, 130)
BUTT, AT_WALK, TIP, LENGTH, WALK = 1.30, 0.85, 0.42, 19.2, 16.0


def radius(t):
    """The trunk's radius t metres from the butt."""
    if t <= WALK:
        return (BUTT + (AT_WALK - BUTT) * t / WALK) / 2
    return (AT_WALK + (TIP - AT_WALK) * (t - WALK) / (LENGTH - WALK)) / 2


def side(butt_left):
    """100 px per metre, the axis at y = 768: side view, the walk's top edge up. Branches only past 16 m."""
    im = Image.new("RGB", (W, H), BACK)
    d = ImageDraw.Draw(im)

    def x(t):
        return 64 + t * 100 if butt_left else W - 64 - t * 100

    # Thick enough to read at a distance and for Tripo to model: broken off about 0.15 m thick. The two below the axis stay short: this end lies on the far bank.
    for t, end, rise, half in [(16.3, 19.1, 2.6, 0.17), (17.0, 18.9, -0.9, 0.13), (17.9, 19.6, 1.7, 0.11), (18.4, 19.7, -0.7, 0.09)]:
        ex, ey = x(end), 768 - rise * 100
        d.polygon([(x(t - half), 768), (x(t + half), 768), (ex + 8, ey), (ex - 8, ey)], fill=BARK, outline=LINE)
    ts = [i * 0.2 for i in range(int(LENGTH / 0.2) + 1)]
    top = [(x(t), 768 - radius(t) * 100) for t in ts]
    bottom = [(x(t), 768 + radius(t) * 100) for t in reversed(ts)]
    d.polygon(top + bottom, fill=BARK)
    d.line(top + bottom + top[:1], fill=LINE, width=3)
    return im


def end(butt):
    """400 px per metre, on the axis: the butt's cut face, or the tip with the thicker trunk behind it."""
    im = Image.new("RGB", (W, H), BACK)
    d = ImageDraw.Draw(im)
    r = BUTT / 2 * 400
    d.ellipse([W / 2 - r, H / 2 - r, W / 2 + r, H / 2 + r], fill=CUT if butt else BARK, outline=LINE, width=3)
    if not butt:
        for dx, dy in [(0.9, -0.9), (-0.8, 0.5), (0.2, 1.1)]:
            d.line([W / 2, H / 2, W / 2 + dx * 300, H / 2 + dy * 300], fill=BARK, width=60)
        q = TIP / 2 * 400
        d.ellipse([W / 2 - q, H / 2 - q, W / 2 + q, H / 2 + q], fill=CUT, outline=LINE, width=3)
    return im


def stump(turn):
    """400 px per metre, the ground at y = 1100: 0.8 m high, the top 1.30 m across, five roots out to 1.1 m. turn: quarter turns."""
    im = Image.new("RGB", (W, H), BACK)
    d = ImageDraw.Draw(im)
    top, half = 1100 - 0.8 * 400, BUTT / 2 * 400
    d.polygon([(W / 2 - half, top), (W / 2 + half, top), (W / 2 + half + 40, 1100), (W / 2 - half - 40, 1100)], fill=BARK)
    d.line([(W / 2 - half, top), (W / 2 - half - 40, 1100)], fill=LINE, width=3)
    d.line([(W / 2 + half, top), (W / 2 + half + 40, 1100)], fill=LINE, width=3)
    # Five thick roots, each a lobe from the trunk's foot out to the ground: the near ones in front, the far ones behind are the same shape.
    for i in range(5):
        u = math.sin(math.radians(turn * 90 + i * 72 + 15))
        foot, tip = W / 2 + u * half * 0.8, W / 2 + u * 440
        d.polygon([(foot - 56, 1100 - 170), (foot + 56, 1100 - 170), (tip + 26, 1100), (tip - 26, 1100)], fill=BARK, outline=LINE)
    d.ellipse([W / 2 - half, top - 26, W / 2 + half, top + 26], fill=CUT, outline=LINE, width=3)
    return im


def rings():
    """The cut face straight on, 1000 px per metre: one picture for both faces, projected on the trunk's butt and the stump's top."""
    im = Image.new("RGB", (W, H), BACK)
    d = ImageDraw.Draw(im)
    r = BUTT / 2 * 1000
    d.ellipse([W / 2 - r, H / 2 - r, W / 2 + r, H / 2 + r], fill=CUT, outline=LINE, width=3)
    return im


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    side(True).save(f"{OUT}/GUIDE_tree_side_a.png")
    side(False).save(f"{OUT}/GUIDE_tree_side_b.png")
    end(True).save(f"{OUT}/GUIDE_tree_butt.png")
    end(False).save(f"{OUT}/GUIDE_tree_tip.png")
    for i, name in enumerate(["front", "right", "back", "left"]):
        stump(i).save(f"{OUT}/GUIDE_stump_{name}.png")
    rings().save(f"{OUT}/GUIDE_cut.png")
