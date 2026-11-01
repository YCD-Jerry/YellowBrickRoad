"""Chapter title lettering (ART-210) laid out like the prologue's LT_ch_title_0 (2026-10-31, art pipeline).

GPT's transparent titles come in at slightly different sizes (2048x768, 2117x743, 1774x887...) and with the words
filling anywhere from 58 % to 90 % of the height. The title card sizes lettering by its picture's height, so each
title is cut to its letters and set again in a 2048x768 transparent canvas, as large as fits in 2008 x 576 px (the
prologue's own letters span 2009 x 574) and centred. Written as LT_ch_title_N_<lang>_v3.png beside GPT's v2, which
the game then prefers (MenuUi.Lettering takes the highest version).

    uv run --no-project --with pillow --with numpy --with scipy python SourceArt/tools/title_lettering_fit.py LT_ch_title_2_en_v2.png ...

A source outside the v2 naming is given as source=target, paths under the lettering folder, e.g.
raw/ART-210_1_zh_guide_attempt.png=LT_ch_title_1_zh_v3.png (the user picked that one, 2026-11-01). Its hidden
colours under full transparency (GPT's black ground and blue glow) are replaced by the nearest letter colour and
alpha below 8 is cut, so filtering and mipmaps cannot bring the glow back as a fringe.
"""
import os
import sys

import numpy as np
from PIL import Image
from scipy import ndimage

FOLDER = "SourceArt/concept/lettering"
CANVAS = (2048, 768)
BOX = (2008, 576)


def clean(im):
    """Alpha under 8 to 0; every transparent pixel takes the colour of the nearest solid one."""
    px = np.asarray(im).copy()
    px[..., 3][px[..., 3] < 8] = 0
    solid = px[..., 3] >= 200
    _, (iy, ix) = ndimage.distance_transform_edt(~solid, return_indices=True)
    clear = px[..., 3] == 0
    px[..., :3][clear] = px[iy[clear], ix[clear], :3]
    return Image.fromarray(px, "RGBA")


def fit(name, target=None):
    im = clean(Image.open(os.path.join(FOLDER, name)).convert("RGBA"))
    alpha = np.asarray(im)[..., 3]
    ys, xs = np.nonzero(alpha > 8)
    letters = im.crop((xs.min(), ys.min(), xs.max() + 1, ys.max() + 1))
    scale = min(BOX[0] / letters.width, BOX[1] / letters.height)
    letters = letters.resize((round(letters.width * scale), round(letters.height * scale)), Image.LANCZOS)
    out = Image.new("RGBA", CANVAS, (0, 0, 0, 0))
    out.alpha_composite(letters, ((CANVAS[0] - letters.width) // 2, (CANVAS[1] - letters.height) // 2))
    target = target or name.replace("_v2.png", "_v3.png")
    out.save(os.path.join(FOLDER, target))
    print(f"{name} -> {target}: letters {letters.width} x {letters.height} (x{scale:.2f})")


if __name__ == "__main__":
    for arg in sys.argv[1:]:
        fit(*arg.split("="))
