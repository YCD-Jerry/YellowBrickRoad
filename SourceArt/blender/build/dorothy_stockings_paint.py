"""Paints the shoes' UV triangles of Dorothy's Oz texture as grey-white wool, keeping the folds' light and dark. See dorothy_stockings.py.

  python SourceArt/blender/build/dorothy_stockings_paint.py <stockings_uv.json>
"""
import json
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

Image.MAX_IMAGE_PIXELS = None
T = "Assets/_Project/Art/Characters/Dorothy/Textures/"
im = Image.open(T + "T_DorothyOz_BaseColor.png").convert("RGB")
W, H = im.size
mask = Image.new("L", (W, H), 0)
draw = ImageDraw.Draw(mask)
for tri in json.load(open(sys.argv[1])):
    draw.polygon([(u * W, (1 - v) * H) for u, v in tri], fill=255)
mask = mask.filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.GaussianBlur(1.5))
a = np.asarray(im, float)
m = np.asarray(mask, float)[..., None] / 255
lum = (a @ np.array([.299, .587, .114]))
inside = np.asarray(mask) > 128
if not inside.any():
    raise SystemExit("no shoe triangles: nothing painted")
print("shoe share of texture", round(float(inside.mean()), 4), "mean luminance", round(float(lum[inside].mean()), 1))
# The existing ankle socks' colour, from the texture's own pale cloth just outside the painted shoes; soft shading, a little dust on the sole.
ring = np.asarray(mask.filter(ImageFilter.MaxFilter(25)), float) > 128
ring &= ~(np.asarray(mask) > 8)
pale = ring & (lum > 170) & (np.abs(a[..., 0] - a[..., 2]) < 40)
sock = np.median(a[pale], axis=0) if pale.any() else np.array([206., 202., 192.])
print('sock colour', sock.round(), 'from', int(pale.sum()), 'pixels')
detail = np.asarray(Image.fromarray(lum.astype('uint8')).filter(ImageFilter.GaussianBlur(9)), float)
shade = np.clip(1.0 + (detail - lum[inside].mean()) / 255 * 0.45, 0.8, 1.05)
wool = sock[None, None] * shade[..., None]
out = a * (1 - m) + wool * m
Image.fromarray(np.clip(out, 0, 255).astype("uint8")).save(T + "T_DorothyStockings_BaseColor.jpg", quality=92, subsampling=0)
print("written", W, H)
