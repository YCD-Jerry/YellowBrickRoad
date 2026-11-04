"""Line guides for the Chapter 5 raft (ART-233, 2026-11-04, art pipeline), from Chapter 5's numbers (OzProps5.BuildRaft).

6.4 m long, 4.5 m wide, the deck 0.40 m up; twelve logs 0.375 m thick along the length, held by three rows of wooden pins, flush with the deck (the book, and ch5_narr_raft: "fastened them together with wooden pins"). 300 px per
metre, 2048 x 1536, the centre at (1024, 768), or the waterline at y = 900 from the side and the bow. No text.

    uv run --no-project --with pillow python SourceArt/tools/raft_guides.py
"""
import os

from PIL import Image, ImageDraw

OUT = "SourceArt/concept/ref/ART-233"
W, H, PPM, LINE_Y = 2048, 1536, 300, 900
LENGTH, WIDTH, DECK, LOGS = 6.4, 4.5, 0.40, 12
BANDS = (-2.75, 0.0, 2.75)
BACK, LINE, LOG, END, ROPE = (205, 205, 205), (30, 30, 30), (128, 106, 82), (204, 178, 136), (218, 204, 170)


def blank():
    im = Image.new("RGB", (W, H), BACK)
    return im, ImageDraw.Draw(im)


def top():
    im, d = blank()
    log = WIDTH / LOGS
    for i in range(LOGS):
        y0 = 768 + (i * log - WIDTH / 2) * PPM
        d.rectangle([1024 - LENGTH / 2 * PPM, y0, 1024 + LENGTH / 2 * PPM, y0 + log * PPM], fill=LOG, outline=LINE, width=3)
    for z in BANDS:
        for i in range(LOGS):
            x, y = 1024 + z * PPM, 768 + ((i + 0.5) * log - WIDTH / 2) * PPM
            d.ellipse([x - 12, y - 12, x + 12, y + 12], fill=ROPE, outline=LINE, width=2)
    return im


def side():
    im, d = blank()
    d.rectangle([1024 - LENGTH / 2 * PPM, LINE_Y - DECK * PPM, 1024 + LENGTH / 2 * PPM, LINE_Y], fill=LOG, outline=LINE, width=3)
    return im


def bow():
    im, d = blank()
    log = WIDTH / LOGS
    for i in range(LOGS):
        cx = 1024 + (i + 0.5 - LOGS / 2) * log * PPM
        r = log / 2 * PPM
        d.ellipse([cx - r, LINE_Y - 2 * r, cx + r, LINE_Y], fill=END, outline=LINE, width=3)
    return im


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    top().save(f"{OUT}/GUIDE_top.png")
    side().save(f"{OUT}/GUIDE_side.png")
    bow().save(f"{OUT}/GUIDE_bow.png")
