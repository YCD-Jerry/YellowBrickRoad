"""The rock set's colour map with its moss brought up to this world's green: what is already mossy (more green than the stone round it) goes greener and a little brighter, the bare stone a little warmer and lighter.
Run: uv run --no-project --with pillow --with numpy --with scipy python rock_mossy_grade.py <diff jpg> <normal jpg> <out folder>"""
import os
import sys
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter

diff, normal, out = sys.argv[1], sys.argv[2], sys.argv[3]
os.makedirs(out, exist_ok=True)
a = np.asarray(Image.open(diff).convert("RGB"), dtype=np.float32) / 255.0
# Greenness over the local stone: how much green stands above the mean of red and blue.
r, g, b = a[..., 0], a[..., 1], a[..., 2]
green = g - (r * 0.62 + b * 0.38)
yellow = (g + r) * 0.5 - b
moss = np.clip((gaussian_filter(green, 1.5) + 0.018) / 0.05, 0, 1) * np.clip(yellow / 0.1, 0, 1)
moss = gaussian_filter(moss, 2.0)[..., None]
luma = a.mean(axis=2, keepdims=True)
stone = a * 0.72 + luma * np.array((1.16, 1.06, 0.92), dtype=np.float32) * 0.28 + 0.03
mossy = luma * 1.14 * np.array((0.78, 1.16, 0.4), dtype=np.float32) + (a - luma) * 0.8
result = stone * (1 - moss * 0.92) + mossy * moss * 0.92
Image.fromarray((np.clip(result, 0, 1) * 255 + 0.5).astype(np.uint8)).save(os.path.join(out, "T_Rock_Mossy_BaseColor.png"))
Image.open(normal).convert("RGB").save(os.path.join(out, "T_Rock_Mossy_Normal.png"))
print("moss share", float(moss.mean()))
