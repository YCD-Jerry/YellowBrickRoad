"""Packs the art pipeline's CC0 grass atlas (grass_atlas_cc0.py -> T_OzGrassAtlas_CC0.png) into the layout
GrassField reads (T_OzGrassAtlas.png):
  cell 0 (bottom left)  dense grass        <- CC0 top left
  cell 1 (bottom right) wild grass         <- CC0 top right
  cell 2 (top left)     daisies in grass   <- CC0 bottom left
  cell 3 (top right)    buttercups, spikes <- CC0 bottom right
Each cell's plants stand on its bottom edge; they are stretched upward (at most 1.5x, so the blades get a
little slimmer, never wider) until they nearly fill the cell, because GrassField sizes a tuft by its cell
(the CC0 cells used only about 60% of their height). Transparent pixels carry the nearest leaf's colour
(alpha-weighted bleed), so mip-mapped edges never go dark.

  python SourceArt/tools/grass_atlas_pack.py Assets/_Project/Art/Environment/Ch1/T_OzGrassAtlas_CC0.png Assets/_Project/Art/Environment/Ch1/T_OzGrassAtlas.png
"""
import sys

import numpy as np
from PIL import Image, ImageFilter

LEAF = (86, 122, 30)


def main(source, out):
    src = Image.open(source).convert("RGBA")
    w, h = src.size
    c = w // 2
    # (x, y) of each cell in the CC0 image -> where it goes in ours (PIL's y runs down, Unity's v up).
    moves = {(0, 0): (0, c), (c, 0): (c, c), (0, c): (0, 0), (c, c): (c, 0)}
    packed = Image.new("RGBA", (w, h), LEAF + (0,))
    for (x, y), dest in moves.items():
        cell = src.crop((x, y, x + c, y + c))
        alpha = np.asarray(cell)[..., 3]
        top = int(np.where(alpha.max(1) > 20)[0].min())
        stretch = min(1.5, c * 0.97 / (c - top))
        height = int((c - top) * stretch)
        plants = cell.crop((0, top, c, c)).convert("RGBa").resize((c, height), Image.LANCZOS).convert("RGBA")
        tile = Image.new("RGBA", (c, c), LEAF + (0,))
        tile.alpha_composite(plants, (0, c - height))
        packed.paste(tile, dest)

    px = np.asarray(packed).astype(np.float32) / 255.0
    alpha = px[..., 3:4]
    premultiplied = Image.fromarray((np.concatenate([px[..., :3] * alpha, alpha], -1) * 255).astype(np.uint8), "RGBA")
    filled = np.zeros_like(px[..., :3])
    weight = np.zeros_like(alpha)
    for radius in (2, 6, 16, 40, 90):
        blurred = np.asarray(premultiplied.filter(ImageFilter.GaussianBlur(radius))).astype(np.float32) / 255.0
        a = blurred[..., 3:4]
        take = (weight < 0.5) & (a > 0.06)
        filled = np.where(take, blurred[..., :3] / np.maximum(a, 1e-4), filled)
        weight = np.where(take, 1.0, weight)
    filled = np.where(weight > 0.5, filled, np.array(LEAF, np.float32) / 255.0)
    rgb = px[..., :3] * alpha + filled * (1.0 - alpha)
    Image.fromarray((np.concatenate([np.clip(rgb, 0, 1), alpha], -1) * 255 + 0.5).astype(np.uint8), "RGBA").save(out)


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
