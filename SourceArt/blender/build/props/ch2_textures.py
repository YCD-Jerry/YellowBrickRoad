"""One sheet for Chapter 2's weathered wood: the fallen signpost and the Scarecrow's pole and crossbar (docs/reviews/audit-ch2-20261105). Silver-grey wood that has stood out for years,
faded paint flaking off the boards (with no letters a reader could make out: the weather has had them), split pale wood for the breaks, rope. It leaves a height map, which ch2_props.py
uses to move the mesh too.
Run: uv run --no-project --with pillow --with numpy --with scipy python ch2_textures.py <out folder>"""
import json
import os
import sys
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter

out = sys.argv[1]
os.makedirs(out, exist_ok=True)
W, H = 2048, 2048
rng = np.random.default_rng(202)


def noise(shape, sigma):
    a = gaussian_filter(rng.standard_normal(shape).astype(np.float32), sigma, mode="wrap")
    return a / (a.std() + 1e-6)


def ramp(t, stops):
    xs = [s[0] for s in stops]
    return np.dstack([np.interp(t, xs, [s[1][c] for s in stops]) for c in range(3)]).astype(np.float32)


def weathered(w, h, seed_shift=0.0):
    """Grain along x. Silver on the raised grain, brown-black down in the checks, a warmer brown where it has been out of the rain."""
    grain = noise((h, w), (0.9, 42))
    broad = noise((h, w), (10, 180))
    warm = noise((h, w), (26, 90))
    t = np.clip(0.54 + 0.2 * grain + 0.16 * broad + seed_shift, 0, 1)
    col = ramp(t, [(0.0, (0.13, 0.1, 0.08)), (0.35, (0.31, 0.26, 0.21)), (0.65, (0.5, 0.45, 0.39)), (1.0, (0.72, 0.68, 0.61))])
    tint = np.clip(0.5 + 0.35 * warm, 0, 1)[..., None]
    col = col * (1 - tint * 0.4) + col * np.array((1.14, 0.93, 0.72), dtype=np.float32) * tint * 0.4
    # Checks: long dark splits along the grain, which open and close.
    split = noise((h, w), (0.7, 60))
    opening = np.clip(noise((h, w), (8, 110)) * 0.5 + 0.5, 0, 1)
    check = np.clip((split - 1.75) / 0.35, 0, 1) * opening
    col = col * (1 - check[..., None] * 0.86)
    height = 0.5 + 0.09 * grain + 0.08 * broad - 0.42 * check
    return col, height


col = np.zeros((H, W, 3), dtype=np.float32)
hgt = np.full((H, W), 0.5, dtype=np.float32)
regions = {"w": W, "h": H}

# ---- The post's wood, 2048 x 700: the post, the stump, the pole and the crossbar all take a strip of it.
c, h_ = weathered(W, 700)
col[:700], hgt[:700] = c, h_
regions["post"] = [0, 0, W, 700]

# ---- A board's face, 2048 x 500: the wood, and over it what is left of the paint.
c, h_ = weathered(W, 500, 0.04)
paint = np.array((0.85, 0.8, 0.66), dtype=np.float32) * (1 + 0.08 * noise((500, W), (20, 60)))[..., None]
# It holds where the grain is low and sheltered, and flakes in long tongues along the grain.
hold = 0.62 + 0.3 * noise((500, W), (3, 60)) + 0.26 * noise((500, W), (40, 220))
hold = np.clip((hold - 0.24) / 0.06, 0, 1)
# Where the lettering was: only a darker stain in the paint, broken and sliding down the grain. Nothing here spells anything.
stain = np.zeros((500, W), dtype=np.float32)
x = 200.0
while x < W - 300:
    w_ = rng.uniform(46, 120)
    yy, xx = np.mgrid[0:500, 0:W].astype(np.float32)
    blot = np.exp(-(((xx - x) / w_) ** 4 + ((yy - 250 - rng.uniform(-30, 30)) / rng.uniform(56, 110)) ** 4))
    stain = np.maximum(stain, blot * rng.uniform(0.25, 0.6))
    x += w_ * rng.uniform(1.8, 3.4)
stain = gaussian_filter(stain, (4, 14)) * np.clip(0.55 + 0.5 * noise((500, W), (3, 22)), 0, 1)
painted = paint * (1 - stain[..., None] * 0.62) + np.array((0.22, 0.17, 0.12), dtype=np.float32) * stain[..., None] * 0.62
col[710:1210] = c * (1 - hold[..., None]) + painted * hold[..., None]
hgt[710:1210] = h_ * 0.8 + 0.12 * hold
regions["board"] = [0, 710, W, 500]

# ---- The board's edge and back: bare wood.
c, h_ = weathered(W, 200, 0.02)
col[1220:1420], hgt[1220:1420] = c, h_
regions["edge"] = [0, 1220, W, 200]

# ---- Split wood, for the breaks: paler than the weathered skin, but not new: it broke years ago.
a = noise((360, W), (1.0, 60))
b = noise((360, W), (7, 180))
t = np.clip(0.55 + 0.26 * a + 0.2 * b, 0, 1)
split_col = ramp(t, [(0.0, (0.2, 0.14, 0.09)), (0.45, (0.46, 0.35, 0.24)), (1.0, (0.68, 0.56, 0.4))])
line = np.clip((a - 1.5) / 0.6, 0, 1)[..., None]
col[1430:1790] = split_col * (1 - line) + np.array((0.11, 0.08, 0.05), dtype=np.float32) * line
hgt[1430:1790] = 0.5 + 0.2 * a - 0.3 * line[..., 0]
regions["split"] = [0, 1430, W, 360]

# ---- Rope, 2048 x 240: three strands twisted, along x.
yy, xx = np.mgrid[0:240, 0:W].astype(np.float32)
twist = (xx / 62.0 + yy / 80.0) % 1.0
strand = np.sin(twist * np.pi) ** 0.6
hairs = noise((240, W), (0.6, 5))
t = np.clip(strand * 0.85 + 0.09 * hairs, 0, 1)
col[1800:2040] = ramp(t, [(0.0, (0.12, 0.09, 0.05)), (0.5, (0.42, 0.34, 0.2)), (1.0, (0.67, 0.57, 0.38))])
hgt[1800:2040] = 0.3 + 0.5 * strand
regions["rope"] = [0, 1800, W, 240]


def save(name, arr):
    Image.fromarray((np.clip(arr, 0, 1) * 255 + 0.5).astype(np.uint8)).save(os.path.join(out, name))


h_blur = gaussian_filter(hgt, 0.7)
dx = (np.roll(h_blur, -1, 1) - np.roll(h_blur, 1, 1)) * 0.5
dy = (np.roll(h_blur, -1, 0) - np.roll(h_blur, 1, 0)) * 0.5
nx, ny, nz = -dx * 7.0, dy * 7.0, np.ones_like(h_blur)
length = np.sqrt(nx * nx + ny * ny + nz * nz)
save("T_Ch2Wood_BaseColor.png", col)
save("T_Ch2Wood_Normal.png", np.dstack((nx / length, ny / length, nz / length)) * 0.5 + 0.5)
np.save(os.path.join(out, "ch2wood_height.npy"), gaussian_filter(hgt, 3.0))
with open(os.path.join(out, "ch2wood_regions.json"), "w", encoding="utf-8") as f:
    json.dump(regions, f)
print("saved", out)
