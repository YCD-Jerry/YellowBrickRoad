"""Grades the Witch of the North's Tripo texture towards ART-123 v2 and makes her metallic map.

Tripo baked her white gown, hair and hat as a dull grey-beige, so in the game she read as grey and
the little silver stars on her gown (fine light lines in the texture) disappeared. This:

- lifts the pale, unsaturated parts (gown, hat, hair) to a warm cream, leaving skin and eyes alone;
- picks out the stars (thin lines lighter than the cloth round them) and makes them silver;
- makes the brim bells a clean gold;
- writes T_WitchNorth_Metallic (R metallic, A smoothness: bells gold metal, stars glinting silver).

The ungraded texture stays in SourceArt/tripo/witch_north/; figure_build.py runs this after copying
it. On its own (headless):
  blender -b --factory-startup --python SourceArt/blender/build/figure_textures.py -- --root D:/GameDev/YellowBrickRoad
"""
import os
import sys

import bpy
import numpy as np

CREAM = np.array([0.97, 0.945, 0.9], np.float32)   # gown white at the cloth's usual brightness
SILVER = np.array([0.95, 0.96, 1.0], np.float32)
GOLD = np.array([0.96, 0.76, 0.34], np.float32)   # bright: full metal mirrors the dark ground and reads olive


def box_blur(x, r):
    k = 2 * r + 1
    c = np.pad(np.pad(x, r, mode="edge").cumsum(0).cumsum(1), ((1, 0), (1, 0)))
    return (c[k:, k:] - c[:-k, k:] - c[k:, :-k] + c[:-k, :-k]) / (k * k)


def grade(rgb):
    """rgb: HxWx3 sRGB floats. Returns (graded rgb, metallic rgba)."""
    mx, mn = rgb.max(2), rgb.min(2)
    sat = (mx - mn) / np.maximum(mx, 1e-4)
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    hue = np.degrees(np.arctan2(np.sqrt(3) * (g - b), 2 * r - g - b)) % 360
    lum = rgb @ np.array([0.299, 0.587, 0.114], np.float32)

    pale = np.clip((0.24 - sat) / 0.08, 0, 1) * np.clip((lum - 0.35) / 0.15, 0, 1)
    gold = np.clip((sat - 0.4) / 0.1, 0, 1) * ((hue > 26) & (hue < 52))
    stars = np.clip((lum - box_blur(lum, 3) - 0.012) / 0.03, 0, 1) * pale

    # The cloth keeps its own shading (folds), scaled so its usual brightness lands on cream.
    cloth = np.median(lum[sat < 0.18])
    shade = np.clip(lum / cloth, 0, 1.1)[..., None] ** 1.4
    out = rgb * (1 - pale[..., None]) + CREAM * 0.9 * shade * pale[..., None]
    out = out * (1 - stars[..., None]) + SILVER * stars[..., None]
    out = out * (1 - gold[..., None]) + GOLD * np.clip(mx / 0.72, 0, 1.15)[..., None] * gold[..., None]

    metal = np.zeros(rgb.shape[:2] + (4,), np.float32)
    metal[..., 0] = np.maximum(0.75 * gold, 0.7 * stars)
    metal[..., 3] = 0.25 + 0.4 * gold + 0.5 * stars
    return np.clip(out, 0, 1), np.clip(metal, 0, 1)


def load(path):
    image = bpy.data.images.load(path)
    w, h = image.size
    px = np.empty(w * h * 4, np.float32)
    image.pixels.foreach_get(px)
    bpy.data.images.remove(image)
    return px.reshape(h, w, 4)


def save(rgba, path, colour=True):
    h, w = rgba.shape[:2]
    image = bpy.data.images.new(os.path.basename(path), w, h, alpha=True)
    if not colour:
        image.colorspace_settings.name = "Non-Color"
    image.pixels.foreach_set(rgba.ravel())
    image.filepath_raw = path
    image.file_format = "PNG"
    image.save()
    bpy.data.images.remove(image)


def grade_witch(root):
    folder = os.path.join(root, "SourceArt", "tripo", "witch_north", "witch_north_tripo_p2_v1_rigged.fbm")
    source = next(os.path.join(folder, f) for f in os.listdir(folder))
    out = os.path.join(root, "Assets", "_Project", "Art", "Characters", "Witch")
    px = load(source)
    rgb, metal = grade(px[..., :3])
    save(np.concatenate([rgb, np.ones(rgb.shape[:2] + (1,), np.float32)], 2), os.path.join(out, "T_WitchNorth_BaseColor.png"))
    save(metal, os.path.join(out, "T_WitchNorth_Metallic.png"), colour=False)
    print(f"[figure_textures] Witch graded -> {out}")


if __name__ == "__main__" and "--" in sys.argv:
    args = sys.argv[sys.argv.index("--") + 1:]
    grade_witch(args[args.index("--root") + 1])
