"""One atlas for Dorothy's house (ART-231, material after ART-219): old boards, years of Kansas sun on them: dark weathered brown with long patches worn pale and long cracks, warm rather than grey; shingles shaded from a dark head
to a bright butt, so that each row reads; stone; orange-red brick; iron for the door. Grain runs along x, on the shingles along y. Its colours are measured against the Tripo shell it has to beat: T_HouseExterior's middle is (0.51, 0.39, 0.29).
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
SHINGLE_H = 320
rng = np.random.default_rng(231)


def noise(shape, sigma):
    a = gaussian_filter(rng.standard_normal(shape).astype(np.float32), sigma, mode="wrap")
    return a / (a.std() + 1e-6)


def ramp(t, stops):
    xs = [s[0] for s in stops]
    return np.dstack([np.interp(t, xs, [s[1][c] for s in stops]) for c in range(3)]).astype(np.float32)


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def old_wood(h, under, worn, amount, knots):
    """A dark weathered wood under long patches worn pale, their edges torn along the grain; long dark cracks; a few knots. amount: how much of it is worn."""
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
    t = np.clip(0.5 + 0.05 * grain + 0.08 * streak + 0.08 * fine + 0.12 * broad, 0, 1)
    col = ramp(t, under)
    # Worn: long patches, their edges broken by the grain.
    field = 0.85 * noise((h, W), (16, 460)) + 0.24 * noise((h, W), (5, 130)) + 0.14 * fine + 0.06 * grain
    wear = smooth(0.72 - 1.9 * amount, 1.28 - 1.9 * amount, field)[..., None]
    col = col * (1 - wear) + ramp(np.clip(0.5 + 0.2 * streak + 0.14 * fine, 0, 1), worn) * wear
    pores = np.clip((noise((h, W), (0.6, 7)) - 1.8) / 0.5, 0, 1)
    # Cracks: long and thin, wider in their middles, and a few fine ones.
    long_cracks = smooth(1.75, 2.35, noise((h, W), (1.1, 110)))
    fine_cracks = smooth(2.0, 2.5, noise((h, W), (0.6, 40)))
    dark = np.clip(0.3 * pores + 0.9 * long_cracks + 0.55 * fine_cracks, 0, 0.92)[..., None]
    col = col * (1 - dark) + np.array((0.075, 0.052, 0.035), dtype=np.float32) * dark
    height = 0.5 + 0.04 * grain + 0.08 * streak + 0.05 * fine + 0.05 * wear[..., 0] - 0.18 * pores - 0.7 * long_cracks - 0.35 * fine_cracks
    for _ in range(knots):
        kx, ky, kr = rng.uniform(0, W), rng.uniform(0, h), rng.uniform(3, 8)
        x0, x1, y0, y1 = int(max(kx - kr * 5, 0)), int(min(kx + kr * 5, W)), int(max(ky - kr * 5, 0)), int(min(ky + kr * 5, h))
        d = np.hypot((xx[y0:y1, x0:x1] - kx) / 1.3, yy[y0:y1, x0:x1] - ky) / kr
        rings = 0.5 + 0.5 * np.sin(d * 8.0)
        a = np.clip(1.6 - d, 0, 1)[..., None] * 0.8
        c = np.array((0.14, 0.09, 0.05), dtype=np.float32) * (1 - rings[..., None]) + np.array((0.34, 0.24, 0.14), dtype=np.float32) * rings[..., None]
        col[y0:y1, x0:x1] = col[y0:y1, x0:x1] * (1 - a) + c * a
    return col, height


col = np.zeros((H, W, 3), dtype=np.float32)
hgt = np.full((H, W), 0.5, dtype=np.float32)
regions = {"w": W, "h": H, "ppm": PPM, "shingle_h": SHINGLE_H}
y = 0


def put(name, c, h_):
    global y
    n = c.shape[0]
    col[y:y + n, :c.shape[1]] = c
    hgt[y:y + n, :c.shape[1]] = h_
    regions[name] = [0, y, c.shape[1], n]
    y += n + 8


# Measured in the Prologue's light against the old shell from the same cameras: its sunny wall is 0.5, the first try here 0.71.
UNDER = [(0.0, (0.25, 0.17, 0.11)), (0.5, (0.38, 0.27, 0.18)), (1.0, (0.5, 0.38, 0.27))]
WORN = [(0.0, (0.44, 0.35, 0.26)), (0.5, (0.54, 0.44, 0.33)), (1.0, (0.66, 0.56, 0.44))]
UNDER_WARM = [(0.0, (0.27, 0.17, 0.09)), (0.5, (0.42, 0.28, 0.16)), (1.0, (0.55, 0.39, 0.25))]
WORN_WARM = [(0.0, (0.5, 0.36, 0.22)), (0.5, (0.63, 0.48, 0.31)), (1.0, (0.76, 0.62, 0.44))]
for name, under, worn, amount, h_ in (("light", UNDER, WORN, 0.48, 300), ("mid", UNDER, WORN, 0.42, 420), ("dark", UNDER, WORN, 0.34, 300), ("pale", UNDER_WARM, WORN_WARM, 0.55, 420)):
    c, h2 = old_wood(h_, under, worn, amount, 14)
    put(name, c * (0.82 if name == "pale" else 0.93), h2)


def log_strip(sh):
    """One log, its top at the strip's top: dark bark with long flakes of it gone, bare pale wood under them, mostly on its upper half; long checks; a few knots. The light that a log holds is painted in too, as on the old shell: bright along its upper shoulder, falling away under its belly, near black where it meets the next."""
    f = np.linspace(0, 1, sh, dtype=np.float32)[:, None]
    streak = noise((sh, W), (1.6, 120))
    fine = noise((sh, W), (0.6, 30))
    broad = noise((sh, W), (18, 300))
    bark = ramp(np.clip(0.5 + 0.1 * streak + 0.07 * fine + 0.14 * broad, 0, 1), [(0.0, (0.3, 0.21, 0.14)), (0.5, (0.45, 0.33, 0.23)), (1.0, (0.57, 0.45, 0.33))])
    bias = 0.85 * np.exp(-(((f - 0.34) / 0.3) ** 2)) - 0.35
    field = 0.8 * noise((sh, W), (6.5, 75)) + 0.32 * noise((sh, W), (2.2, 25)) + 0.1 * fine + bias
    flake = smooth(0.5, 0.56, field)
    bare = ramp(np.clip(0.5 + 0.2 * streak + 0.12 * fine + 0.1 * broad, 0, 1), [(0.0, (0.47, 0.36, 0.25)), (0.5, (0.54, 0.42, 0.3)), (1.0, (0.62, 0.5, 0.37))])
    c = bark * (1 - flake[..., None]) + bare * flake[..., None]
    # The bark's torn edge round a flake, darker than either.
    ring = np.clip(gaussian_filter(flake, 1.5) - flake, 0, 1)
    c = c * (1 - np.clip(ring * 1.6, 0, 0.6))[..., None]
    pores = np.clip((noise((sh, W), (0.6, 7)) - 1.8) / 0.5, 0, 1)
    checks = smooth(1.8, 2.3, noise((sh, W), (0.9, 130))) + 0.6 * smooth(2.0, 2.5, noise((sh, W), (0.6, 40)))
    dark = np.clip(0.3 * pores + checks, 0, 0.92)[..., None]
    c = c * (1 - dark) + np.array((0.07, 0.05, 0.035), dtype=np.float32) * dark
    h_ = 0.5 + 0.07 * streak + 0.05 * fine - 0.1 * flake - 0.16 * pores - 0.65 * checks
    yy, xx = np.mgrid[0:sh, 0:W].astype(np.float32)
    for _ in range(9):
        kx, ky, kr = rng.uniform(0, W), rng.uniform(sh * 0.25, sh * 0.75), rng.uniform(4, 10)
        x0, x1, y0_, y1 = int(max(kx - kr * 4, 0)), int(min(kx + kr * 4, W)), int(max(ky - kr * 4, 0)), int(min(ky + kr * 4, sh))
        d = np.hypot((xx[y0_:y1, x0:x1] - kx) / 1.5, yy[y0_:y1, x0:x1] - ky) / kr
        rings = (0.5 + 0.5 * np.sin(d * 8.0))[..., None]
        a = np.clip(1.5 - d, 0, 1)[..., None] * 0.85
        c[y0_:y1, x0:x1] = c[y0_:y1, x0:x1] * (1 - a) + (np.array((0.13, 0.085, 0.05), dtype=np.float32) * (1 - rings) + np.array((0.36, 0.25, 0.15), dtype=np.float32) * rings) * a
        h_[y0_:y1, x0:x1] -= (a[..., 0] * 0.25)
    # This game's grading deepens every dark, so these stay gentle: the groove's real depth does the rest.
    held = (0.6 + 0.4 * smooth(0.0, 0.11, f)) * (1 + 0.12 * np.exp(-(((f - 0.25) / 0.16) ** 2))) * (1 - 0.3 * smooth(0.55, 1.0, f)) * (1 - 0.4 * smooth(0.89, 1.0, f))
    return c * held[..., None], h_


LOG_STRIP = 110
LOGS = 10
pieces = [log_strip(LOG_STRIP) for _ in range(LOGS)]
put("log", np.vstack([p[0] for p in pieces]), np.vstack([p[1] for p in pieces]))
regions["log_strip"] = LOG_STRIP

# Shingles: split wood, its grain along y; each is mapped so that its head is at the region's top and its butt at the bottom. The head lies in the shade of the row above and the butt in the sun.
yy = np.linspace(0, 1, SHINGLE_H, dtype=np.float32)[:, None]
split = noise((SHINGLE_H, W), (70, 5))
fine = noise((SHINGLE_H, W), (30, 1.4))
tone = noise((SHINGLE_H, W), (120, 70))
t = np.clip(0.5 + 0.1 * split + 0.07 * fine + 0.24 * tone, 0, 1)
c = ramp(t, [(0.0, (0.3, 0.21, 0.13)), (0.5, (0.54, 0.4, 0.27)), (1.0, (0.76, 0.61, 0.44))])
wear = smooth(0.3, 0.9, 0.7 * noise((SHINGLE_H, W), (60, 14)) + 0.4 * fine)[..., None]
c = c * (1 - wear * 0.6) + np.array((0.68, 0.57, 0.44), dtype=np.float32) * wear * 0.6
shade = 0.5 + 0.5 * smooth(0.02, 0.8, yy)
c = c * shade[..., None]
# Tiles: each shingle has one to itself, so that it differs from the next in tone and its edges fall dark.
TILE = 170
tiles = rng.uniform(0.8, 1.04, W // TILE + 1)
across = np.arange(W, dtype=np.float32)
edge = np.minimum(across % TILE, TILE - 1 - across % TILE)
c = c * (tiles[(across // TILE).astype(int)] * (0.62 + 0.38 * smooth(0.0, 9.0, edge)))[None, :, None] * np.array((1.0, 0.9, 0.8), dtype=np.float32)
regions["shingle_tile"] = TILE
cracks = smooth(1.7, 2.3, noise((SHINGLE_H, W), (50, 0.9)))[..., None]
c = c * (1 - cracks * 0.8) + np.array((0.06, 0.04, 0.03), dtype=np.float32) * cracks * 0.8
put("shingle", c, 0.5 + 0.1 * split + 0.05 * fine - 0.5 * cracks[..., 0])

# Stone: pale and rough, tan and grey, speckled.
for name, stops in (("stone_a", [(0.0, (0.34, 0.28, 0.21)), (0.5, (0.52, 0.44, 0.33)), (1.0, (0.65, 0.56, 0.43))]), ("stone_b", [(0.0, (0.28, 0.24, 0.18)), (0.5, (0.43, 0.37, 0.28)), (1.0, (0.56, 0.48, 0.37))])):
    a = noise((230, W), (10, 14))
    b = noise((230, W), (1.2, 1.2))
    t = np.clip(0.5 + 0.2 * a + 0.16 * b, 0, 1)
    put(name, ramp(t, stops), 0.5 + 0.2 * a + 0.13 * b)

# Brick: orange-red, burnt in places, a little rough.
a = noise((230, W), (12, 16))
b = noise((230, W), (1.0, 1.0))
t = np.clip(0.5 + 0.22 * a + 0.13 * b, 0, 1)
put("brick", ramp(t, [(0.0, (0.34, 0.11, 0.05)), (0.5, (0.64, 0.24, 0.1)), (1.0, (0.86, 0.42, 0.18))]), 0.5 + 0.12 * a + 0.14 * b)

# What shows between things: mortar, shadow; iron for the door.
a = noise((120, W), (1.5, 1.5))
put("mortar", np.clip(np.array((0.36, 0.29, 0.22), dtype=np.float32) * (1 + 0.16 * a)[..., None], 0, 1), np.full((120, W), 0.5, dtype=np.float32) + 0.1 * a)
put("gap", np.clip(np.array((0.05, 0.036, 0.026), dtype=np.float32) * (1 + 0.2 * a)[..., None], 0, 1), np.full((120, W), 0.5, dtype=np.float32) + 0.05 * a)
a = noise((120, W), (6, 9))
b = noise((120, W), (1, 1))
t = np.clip(0.42 + 0.27 * a + 0.12 * b, 0, 1)
put("iron", ramp(t, [(0.0, (0.07, 0.06, 0.055)), (0.55, (0.17, 0.14, 0.12)), (0.8, (0.31, 0.17, 0.09)), (1.0, (0.45, 0.24, 0.11))]), 0.5 + 0.14 * a + 0.1 * b)
assert y <= H, y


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
wood = col[:regions["pale"][1]]
print("saved", y, "wood mean", wood.reshape(-1, 3).mean(0).round(3), "p10", np.percentile(wood.reshape(-1, 3), 10, axis=0).round(3), "p90", np.percentile(wood.reshape(-1, 3), 90, axis=0).round(3))
