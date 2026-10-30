import sys
from PIL import Image
import numpy as np
src, dst = sys.argv[1], sys.argv[2]
a = np.asarray(Image.open(src).convert("RGB")).astype(np.float32) / 255
l = a @ np.array([0.3, 0.59, 0.11])
lo, hi = np.percentile(l, 3), np.percentile(l, 97)
n = np.clip((l - lo) / (hi - lo), 0, 1)
stone = np.array([0.64, 0.64, 0.62])
moss = np.array([0.40, 0.48, 0.30])
shade = 0.32 + 0.9 * n
m = np.clip((0.5 - n) / 0.5, 0, 1)[..., None] * 0.7
c = (stone * (1 - m) + moss * m) * shade[..., None]
Image.fromarray((np.clip(c, 0, 1) * 255).astype(np.uint8)).resize((1024, 1024), Image.LANCZOS).save(dst)
print("ok", c.mean(axis=(0, 1)))
