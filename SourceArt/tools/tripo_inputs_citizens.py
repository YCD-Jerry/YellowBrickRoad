"""The twelve Emerald City people's four views (ART-247..258) lined up for Tripo: the same height, feet on the same row (N-110, 2026-11-05).

Each view is scaled so the figure stands 1372 px tall, its feet on row 1400 and its middle on the centre of a 1448 x 1448 canvas
(square, since the arms stretch as wide as she is tall), over its own background colour.

    python SourceArt/tools/tripo_inputs_citizens.py
"""
import glob
import os
import re

import numpy as np
from PIL import Image

SIZE, HEIGHT, FEET = 1448, 1372, 1400

for sheet in sorted(glob.glob("SourceArt/concept/ART-2[45][0-9]_ec_*_tpose_v1.png")):
    key = re.search(r"_ec_(.+)_tpose", sheet).group(1)
    out_dir = f"SourceArt/tripo/ec_{key}/input"
    os.makedirs(out_dir, exist_ok=True)
    report = []
    for name in ["front", "left", "back", "right"]:
        im = Image.open(sheet[:-4] + f"_{name}.png").convert("RGB")
        c = np.asarray(im).astype(int)
        ys, xs = np.nonzero(np.abs(c - c[5, 5]).max(2) > 18)
        box = (xs.min(), ys.min(), xs.max() + 1, ys.max() + 1)
        k = HEIGHT / (box[3] - box[1])
        body = im.crop(box).resize((round((box[2] - box[0]) * k), HEIGHT), Image.LANCZOS)
        if body.width > SIZE:
            raise SystemExit(f"{sheet} {name}: {body.width} px wide does not fit")
        canvas = Image.new("RGB", (SIZE, SIZE), tuple(int(v) for v in c[5, 5]))
        canvas.paste(body, ((SIZE - body.width) // 2, FEET - HEIGHT))
        canvas.save(f"{out_dir}/{name}.png")
        report.append(f"{name} x{k:.2f} {body.width}w")
    print(key, "; ".join(report))
