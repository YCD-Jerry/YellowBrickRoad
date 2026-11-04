"""The Tin Woodman's four views (ART-213 v3) lined up for Tripo: the same height, head and feet on the same rows (2026-11-04).

The views came in 1353 to 1372 px tall with the feet on rows 1375 to 1395, within 1.5 %. Each is scaled to 1372 px, its feet set on row
1400 and its middle on the centre of the 1086 x 1448 canvas, over its own background colour.

    uv run --no-project --with pillow --with numpy python SourceArt/tools/tripo_inputs_tin.py
"""
import os

import numpy as np
from PIL import Image

SRC = "SourceArt/concept/ART-213_tin_woodman_turnaround_v3_{}.png"
OUT = "SourceArt/tripo/tin_woodman_v3/input"
W, H, HEIGHT, FEET = 1086, 1448, 1372, 1400

os.makedirs(OUT, exist_ok=True)
for name in ["front", "left", "back", "right"]:
    im = Image.open(SRC.format(name)).convert("RGB")
    c = np.asarray(im).astype(int)
    ys, xs = np.nonzero(np.abs(c - c[5, 5]).max(2) > 18)
    box = (xs.min(), ys.min(), xs.max() + 1, ys.max() + 1)
    k = HEIGHT / (box[3] - box[1])
    body = im.crop(box).resize((round((box[2] - box[0]) * k), HEIGHT), Image.LANCZOS)
    out = Image.new("RGB", (W, H), tuple(int(v) for v in c[5, 5]))
    out.paste(body, ((W - body.width) // 2, FEET - HEIGHT))
    out.save(f"{OUT}/{name}.png")
    print(name, "scale %.3f" % k, body.size)
