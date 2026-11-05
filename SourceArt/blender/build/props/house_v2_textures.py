"""One atlas for Dorothy's house (ART-231, material after ART-219): warm sun-baked boards, three tones, knots and long cathedral grain; stone; orange-red brick; iron for the door. Grain runs along x.
300 px per metre, so that a board's own texture comes from a random place and no two match. Run: uv run --no-project --with pillow --with numpy --with scipy python house_v2_textures.py <out folder>"""
import json
import os
import sys
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter

out = sys.argv[1]
os.makedirs(out, exist_ok=True)
W, H = 4096, 4096
PPM = 300.0
rng = np.random.default_rng(231)


def noise(shape, sigma):
    a = gaussian_filter(rng.standard_normal(shape).astype(np.float32), sigma, mode="wrap")
    return a / (a.std() + 1e-6)


def ramp(t, stops):
    xs = [s[0] for s in stops]
    return np.dstack([np.interp(t, xs, [s[1][c] for s in stops]) for c in range(3)]).astype(np.float32)


def wood(h, stops, knots):
    """Straight long grain, low in contrast, as sawn boards are; a few small knots it bends round; thin cracks; a broad cloud of weather."""
    yy, xx = np.mgrid[0:h, 0:W].astype(np.float32)
    bend = noise((h, W), (30, 500)) * 0.55
    for _ in range(knots):
        kx, ky, kr = rng.uniform(0, W), rng.uniform(0, h), rng.uniform(8, 20)
        d2 = ((xx - kx) / 3.0) ** 2 + (yy - ky) ** 2
        bend = bend + np.sign(yy - ky + 0.01) * np.exp(-d2 / (kr * kr * 5.0)) * 0.7
    grain = np.sin(2 * np.pi * (yy / 26.0 + bend))
    streak = noise((h, W), (2.5, 150))
    fine = noise((h, W), (0.7, 40))
    broad = noise((h, W), (40, 400))
    pores = np.clip((noise((h, W), (0.6, 7)) - 1.8) / 0.5, 0, 1)
    cracks = np.clip((noise((h, W), (0.6, 70)) - 2.0) / 0.4, 0, 1)
    t = np.clip(0.5 + 0.05 * grain + 0.09 * streak + 0.08 * fine + 0.1 * broad, 0, 1)
    col = ramp(t, stops) * (1 - pores[..., None] * 0.3) * (1 - cracks[..., None] * 0.65)
    # Where the weather has had it, the colour has gone out of the wood, in long patches. Only somewhat: the house is warm, not grey.
    faded = np.clip((noise((h, W), (24, 280)) - 0.3) * 0.5, 0, 0.32)[..., None]
    col = col * (1 - faded) + col.mean(axis=2, keepdims=True) * faded
    height = 0.5 + 0.05 * grain + 0.09 * streak + 0.06 * fine - 0.2 * pores - 0.45 * cracks
    for _ in range(knots):
        kx, ky, kr = rng.uniform(0, W), rng.uniform(0, h), rng.uniform(3, 8)
        x0, x1, y0, y1 = int(max(kx - kr * 5, 0)), int(min(kx + kr * 5, W)), int(max(ky - kr * 5, 0)), int(min(ky + kr * 5, h))
        d = np.hypot((xx[y0:y1, x0:x1] - kx) / 1.3, yy[y0:y1, x0:x1] - ky) / kr
        rings = 0.5 + 0.5 * np.sin(d * 8.0)
        a = np.clip(1.6 - d, 0, 1)[..., None] * 0.8
        c = np.array((0.2, 0.11, 0.05), dtype=np.float32) * (1 - rings[..., None]) + np.array((0.42, 0.26, 0.13), dtype=np.float32) * rings[..., None]
        col[y0:y1, x0:x1] = col[y0:y1, x0:x1] * (1 - a) + c * a
    return col, height


col = np.zeros((H, W, 3), dtype=np.float32)
hgt = np.full((H, W), 0.5, dtype=np.float32)
regions = {"w": W, "h": H, "ppm": PPM}
y = 0


def put(name, c, h_):
    global y
    n = c.shape[0]
    col[y:y + n, :c.shape[1]] = c
    hgt[y:y + n, :c.shape[1]] = h_
    regions[name] = [0, y, c.shape[1], n]
    y += n + 8


# Old boards, dry and darkened by years of sun, not new pine: the Prologue's warm light adds the orange.
LIGHT = [(0.0, (0.4, 0.27, 0.15)), (0.5, (0.58, 0.42, 0.25)), (1.0, (0.72, 0.58, 0.4))]
MID = [(0.0, (0.33, 0.22, 0.12)), (0.5, (0.49, 0.34, 0.2)), (1.0, (0.62, 0.47, 0.3))]
DARK = [(0.0, (0.26, 0.18, 0.11)), (0.5, (0.4, 0.28, 0.17)), (1.0, (0.52, 0.39, 0.26))]
PALE = [(0.0, (0.46, 0.34, 0.2)), (0.5, (0.66, 0.52, 0.34)), (1.0, (0.8, 0.68, 0.5))]
for name, stops, h_ in (("light", LIGHT, 720), ("mid", MID, 720), ("dark", DARK, 520), ("pale", PALE, 520)):
    c, h2 = wood(h_, stops, 14)
    put(name, c, h2)

# Stone: pale and rough, tan and grey, speckled.
for name, stops in (("stone_a", [(0.0, (0.42, 0.36, 0.28)), (0.5, (0.66, 0.58, 0.46)), (1.0, (0.82, 0.74, 0.6))]), ("stone_b", [(0.0, (0.34, 0.3, 0.24)), (0.5, (0.54, 0.48, 0.39)), (1.0, (0.7, 0.63, 0.52))])):
    a = noise((300, W), (10, 14))
    b = noise((300, W), (1.2, 1.2))
    t = np.clip(0.5 + 0.2 * a + 0.16 * b, 0, 1)
    put(name, ramp(t, stops), 0.5 + 0.2 * a + 0.13 * b)

# Brick: orange-red, burnt in places, a little rough.
a = noise((300, W), (12, 16))
b = noise((300, W), (1.0, 1.0))
t = np.clip(0.5 + 0.22 * a + 0.13 * b, 0, 1)
put("brick", ramp(t, [(0.0, (0.34, 0.11, 0.05)), (0.5, (0.64, 0.24, 0.1)), (1.0, (0.86, 0.42, 0.18))]), 0.5 + 0.12 * a + 0.14 * b)

# What shows between things: mortar, shadow; iron for the door.
a = noise((120, W), (1.5, 1.5))
put("mortar", np.clip(np.array((0.36, 0.29, 0.22), dtype=np.float32) * (1 + 0.16 * a)[..., None], 0, 1), np.full((120, W), 0.5, dtype=np.float32) + 0.1 * a)
put("gap", np.clip(np.array((0.075, 0.055, 0.04), dtype=np.float32) * (1 + 0.2 * a)[..., None], 0, 1), np.full((120, W), 0.5, dtype=np.float32) + 0.05 * a)
a = noise((120, W), (6, 9))
b = noise((120, W), (1, 1))
t = np.clip(0.42 + 0.27 * a + 0.12 * b, 0, 1)
put("iron", ramp(t, [(0.0, (0.07, 0.06, 0.055)), (0.55, (0.17, 0.14, 0.12)), (0.8, (0.31, 0.17, 0.09)), (1.0, (0.45, 0.24, 0.11))]), 0.5 + 0.14 * a + 0.1 * b)


def save(name, arr):
    Image.fromarray((np.clip(arr, 0, 1) * 255 + 0.5).astype(np.uint8)).save(os.path.join(out, name))


h_b = gaussian_filter(hgt, 0.6)
dx = (np.roll(h_b, -1, 1) - np.roll(h_b, 1, 1)) * 0.5
dy = (np.roll(h_b, -1, 0) - np.roll(h_b, 1, 0)) * 0.5
nx, ny, nz = -dx * 6.0, dy * 6.0, np.ones_like(h_b)
length = np.sqrt(nx * nx + ny * ny + nz * nz)
save("T_HouseV2_BaseColor.png", col)
save("T_HouseV2_Normal.png", np.dstack((nx / length, ny / length, nz / length)) * 0.5 + 0.5)
with open(os.path.join(out, "house_v2_regions.json"), "w", encoding="utf-8") as f:
    json.dump(regions, f)
print("saved", y)
