"""The crow's spread wing (Chapter 2, N-80): cut from GPT's sheet ART-133 (the raised wing of the flying pose), the
grey background keyed out and the body masked off, turned so the root is on the left and the leading edge on top. The
Tripo crow (SM_Crow) stands with its wings folded and has no bones; CrowFlight bends this card along its span.

Run: uv run --no-project --with pillow --with numpy python crow_wing.py <ART-133.png> <out.png>
"""
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = np.array([1120.0, 462.0])    # the wing's root in the sheet
TIP = np.array([890.0, 130.0])      # towards its tip
KEEP = [(830, 40), (1240, 40), (1240, 425), (1150, 442), (1075, 485), (1040, 430), (830, 300)]    # all wing, none of body or tail
SCALE = 3


def main(source, out):
    sheet = Image.open(source).convert("RGB")
    rgb = np.asarray(sheet, dtype=np.float32)
    grey = np.median(rgb[40:90, 1300:1450].reshape(-1, 3), axis=0)
    away = np.abs(rgb - grey).max(axis=2)
    alpha = np.clip((away - 14.0) / 20.0, 0, 1)
    keep = Image.new("L", sheet.size, 0)
    ImageDraw.Draw(keep).polygon(KEEP, fill=255)
    mask = Image.fromarray((alpha * np.asarray(keep, dtype=np.float32)).astype(np.uint8))

    # Turned so that span is +x and the leading edge up (a rotation, no mirror).
    span = (TIP - ROOT) / np.linalg.norm(TIP - ROOT)
    lead = np.array([span[1], -span[0]])
    ys, xs = np.nonzero(np.asarray(mask) > 128)
    points = np.stack([xs, ys], axis=1) - ROOT
    u, v = points @ span, points @ lead
    u0, u1, v0, v1 = 0.0, np.percentile(u, 99.9) + 4, np.percentile(v, 0.1) - 4, np.percentile(v, 99.9) + 4
    width, height = int((u1 - u0) * SCALE), int((v1 - v0) * SCALE)
    # PIL's affine maps output to input.
    origin = ROOT + span * u0 + lead * v1
    coefficients = (span[0] / SCALE, -lead[0] / SCALE, origin[0], span[1] / SCALE, -lead[1] / SCALE, origin[1])
    colour = sheet.transform((width, height), Image.AFFINE, coefficients, Image.BICUBIC)
    cut = mask.transform((width, height), Image.AFFINE, coefficients, Image.BICUBIC)
    # Drawn a little inside the outline: the sheet's soft edge is half grey, and the game lifts the wing's colour.
    cut = cut.filter(ImageFilter.GaussianBlur(1.5)).point(lambda a: 255 if a > 120 else 0).filter(ImageFilter.MinFilter(9)).filter(ImageFilter.GaussianBlur(0.8))

    # Colour bled outward under the cut, so no grey halo shows at the edge when mipped.
    solid = np.asarray(cut, dtype=np.float32) / 255.0 > 0.9
    pixels = np.asarray(colour, dtype=np.float32).copy()
    for _ in range(32):
        grown = np.asarray(Image.fromarray(solid.astype(np.uint8) * 255).filter(ImageFilter.MaxFilter(3))) > 0
        new = grown & ~solid
        if not new.any():
            break
        blurred = np.asarray(Image.fromarray(pixels.astype(np.uint8)).filter(ImageFilter.BoxBlur(2)), dtype=np.float32)
        pixels[new] = blurred[new]
        solid = grown
    Image.fromarray(np.dstack([pixels.astype(np.uint8), np.asarray(cut)]), "RGBA").save(out)
    print(out, width, height, "shoulder at", round((v1 - 0) / (v1 - v0), 3), "of the chord from the leading edge", "aspect", round((u1 - u0) / (v1 - v0), 3))


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
