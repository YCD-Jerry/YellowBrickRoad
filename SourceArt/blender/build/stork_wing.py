"""The stork's spread wing (Chapter 5, C5-2): cut from GPT's flying sheet ART-173b (the view from above), the grey
background keyed out, so the wing is the one GPT drew. The Tripo stork (SM_Stork) stands with its wings folded and
has no bones; StorkFlight bends this card along its span and its folded wings are drawn in by a blend shape.

Run: uv run --no-project --with pillow --with numpy python stork_wing.py <ART-173b.png> <out.png>
"""
import sys

import numpy as np
from PIL import Image, ImageFilter

BOX = (1340, 240, 1760, 545)       # the right-hand wing in the sheet: root on the left, leading edge on top
SCALE = 3


def main(source, out):
    crop = Image.open(source).convert("RGB").crop(BOX)
    crop = crop.resize((crop.width * SCALE, crop.height * SCALE), Image.LANCZOS)
    rgb = np.asarray(crop, dtype=np.float32)
    # The background is a flat grey, so a feather is whatever is far from it: white above, black below.
    grey = np.median(rgb[:30, -60:].reshape(-1, 3), axis=0)
    away = np.abs(rgb - grey).max(axis=2)
    alpha = np.clip((away - 16.0) / 22.0, 0, 1)
    mask = Image.fromarray((alpha * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.5))
    mask = mask.point(lambda v: 255 if v > 110 else 0).filter(ImageFilter.GaussianBlur(0.8))
    # A corner of the tail stands in the crop's bottom left.
    mask = np.asarray(mask).copy()
    mask[800:, :40] = 0
    mask = Image.fromarray(mask)
    # Colour bled outward under the cut, so no grey halo shows at the edge when mipped.
    solid = np.asarray(mask, dtype=np.float32) / 255.0 > 0.9
    colour = rgb.copy()
    for _ in range(24):
        grown = np.asarray(Image.fromarray(solid.astype(np.uint8) * 255).filter(ImageFilter.MaxFilter(3))) > 0
        new = grown & ~solid
        if not new.any():
            break
        blurred = np.asarray(Image.fromarray(colour.astype(np.uint8)).filter(ImageFilter.BoxBlur(2)), dtype=np.float32)
        colour[new] = blurred[new]
        solid = grown
    result = np.dstack([colour.astype(np.uint8), np.asarray(mask)])
    Image.fromarray(result, "RGBA").save(out)
    print(out, result.shape)


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
