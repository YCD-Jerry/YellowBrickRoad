"""clean_lettering.py in.png out.png: drop the faint haze GPT leaves round lettering (alpha far from the solid strokes), fade the faint rim,
crop to the letters with 16 px clear on every side. Colours are untouched."""
import sys
import numpy as np
from PIL import Image, ImageFilter
im = Image.open(sys.argv[1]).convert('RGBA')
a = np.array(im)
alpha = a[..., 3].astype(np.float32)
solid = Image.fromarray(((alpha > 200) * 255).astype(np.uint8))
near = np.array(solid.filter(ImageFilter.MaxFilter(13))) > 0          # within 6 px of a solid stroke
alpha[~near] = 0
alpha = np.where(alpha <= 40, 0, alpha)                               # the faint film that sits on the background
a[..., 3] = alpha.astype(np.uint8)
ys, xs = np.nonzero(a[..., 3])
pad = 16
box = (max(xs.min() - pad, 0), max(ys.min() - pad, 0), min(xs.max() + pad + 1, a.shape[1]), min(ys.max() + pad + 1, a.shape[0]))
out = Image.fromarray(a).crop(box)
out.save(sys.argv[2])
print(sys.argv[2], out.size)
