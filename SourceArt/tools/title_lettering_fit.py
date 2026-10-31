"""Chapter title lettering (ART-210) laid out like the prologue's LT_ch_title_0 (2026-10-31, art pipeline).

GPT's transparent titles come in at slightly different sizes (2048x768, 2117x743, 1774x887...) and with the words
filling anywhere from 58 % to 90 % of the height. The title card sizes lettering by its picture's height, so each
title is cut to its letters and set again in a 2048x768 transparent canvas, as large as fits in 2008 x 576 px (the
prologue's own letters span 2009 x 574) and centred. Written as LT_ch_title_N_<lang>_v3.png beside GPT's v2, which
the game then prefers (MenuUi.Lettering takes the highest version).

    uv run --no-project --with pillow --with numpy python SourceArt/tools/title_lettering_fit.py LT_ch_title_2_en_v2.png ...
"""
import os
import sys

import numpy as np
from PIL import Image

FOLDER = "SourceArt/concept/lettering"
CANVAS = (2048, 768)
BOX = (2008, 576)


def fit(name):
    im = Image.open(os.path.join(FOLDER, name)).convert("RGBA")
    alpha = np.asarray(im)[..., 3]
    ys, xs = np.nonzero(alpha > 8)
    letters = im.crop((xs.min(), ys.min(), xs.max() + 1, ys.max() + 1))
    scale = min(BOX[0] / letters.width, BOX[1] / letters.height)
    letters = letters.resize((round(letters.width * scale), round(letters.height * scale)), Image.LANCZOS)
    out = Image.new("RGBA", CANVAS, (0, 0, 0, 0))
    out.alpha_composite(letters, ((CANVAS[0] - letters.width) // 2, (CANVAS[1] - letters.height) // 2))
    target = name.replace("_v2.png", "_v3.png")
    out.save(os.path.join(FOLDER, target))
    print(f"{name} -> {target}: letters {letters.width} x {letters.height} (x{scale:.2f})")


if __name__ == "__main__":
    for arg in sys.argv[1:]:
        fit(arg)
