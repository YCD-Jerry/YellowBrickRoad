"""The city's own textures: green marble in blocks, polished stone, the pavement with its rows of emeralds, window quarries, the dome's leaded glass, the
crystals' insides and the fish-scale tile. All tile seamlessly. Made here, not from a photo, so they can be 2K and more and nothing repeats a stain.
Run: uv run --no-project --with pillow --with numpy --with scipy python ec_textures.py <out_folder>"""
import sys
import numpy as np
from PIL import Image

# On this disk a write now and then fails with "Invalid argument" and works a moment later (something else has the file for an instant).
_pil_save = Image.Image.save


def _save_retrying(self, fp, *args, **kwargs):
    import time
    for attempt in range(12):
        try:
            return _pil_save(self, fp, *args, **kwargs)
        except OSError:
            if attempt == 11:
                raise
            time.sleep(4)


Image.Image.save = _save_retrying

SIZE = 1024
COLS = 4          # scales across one repeat; the rows are staggered, so 4 rows of half height
ROWS = 4

out = sys.argv[1]
yy, xx = np.mgrid[0:SIZE, 0:SIZE].astype(np.float32)
u = xx / SIZE * COLS
v = yy / SIZE * ROWS
rng = np.random.default_rng(11)
shade = rng.random((ROWS * 2, COLS * 2))

best = np.full((SIZE, SIZE), -1.0, dtype=np.float32)
dist = np.zeros((SIZE, SIZE), dtype=np.float32)
pick = np.zeros((SIZE, SIZE), dtype=np.float32)
# Each scale a round tongue hanging from its row: painted from the top row down so lower scales lap over upper ones.
for r in range(-1, ROWS + 1):
    for c in range(-1, COLS + 1):
        cx = c + (0.5 if r % 2 else 0.0)
        cy = r + 0.5
        dx = np.minimum(np.abs(u - cx), np.minimum(np.abs(u - cx + COLS), np.abs(u - cx - COLS)))
        dy = v - cy
        dy = np.where(np.abs(dy - ROWS) < np.abs(dy), dy - ROWS, np.where(np.abs(dy + ROWS) < np.abs(dy), dy + ROWS, dy))
        d = np.sqrt((dx / 0.56) ** 2 + (np.maximum(dy, 0.0) / 0.92) ** 2)
        inside = (d < 1.0) & (dy > -1.1) & (dx < 0.56)
        pick[inside] = shade[r % (ROWS * 2) if r >= 0 else 0, c % (COLS * 2)] if False else 0
        best[inside] = 1
        dist[inside] = d[inside]
        pick[inside] = shade[(r + ROWS) % (ROWS * 2), (c + COLS) % (COLS * 2)]

deep = np.array([0.1, 0.5, 0.36])
mid = np.array([0.2, 0.7, 0.5])
light = np.array([0.48, 0.92, 0.7])
t = pick[..., None]
body = np.where(t < 0.5, deep + (mid - deep) * (t / 0.5), mid + (light - mid) * ((t - 0.5) / 0.5))
# Each scale rounds over: lighter at its belly, darker to its root.
round_ = (1.05 - 0.45 * np.clip(1 - dist, 0, 1) ** 0.5)[..., None]
rgb = body * (0.72 + 0.5 * dist[..., None] ** 2.2) * round_
edge = np.clip((dist - 0.9) / 0.1, 0.0, 1.0)[..., None]
gold = np.array([0.82, 0.68, 0.3])
rgb = rgb * (1 - edge * 0.85) + gold * edge * 0.85
under = np.clip((dist - 0.965) / 0.035, 0, 1)[..., None]
rgb = rgb * (1 - under * 0.8)
Image.fromarray((np.clip(rgb, 0, 1) * 255 + 0.5).astype(np.uint8)).save(out + "/T_EC_DomeScale_BaseColor.png")

# ---- Everything below tiles seamlessly: all its noise is made on a wrapped grid.
from scipy.ndimage import gaussian_filter

tau_ = 6.283185307


def wnoise(n, sigma, seed):
    a = gaussian_filter(np.random.default_rng(seed).standard_normal((n, n)).astype(np.float32), sigma, mode="wrap")
    return a / (a.std() + 1e-6)


def warp(a, dx, dy):
    from scipy.ndimage import map_coordinates
    n = a.shape[0]
    yy_, xx_ = np.mgrid[0:n, 0:n].astype(np.float32)
    return map_coordinates(a, [yy_ + dy, xx_ + dx], order=1, mode="grid-wrap")


def veins(n, seed, scale=1.0):
    """Marble's veins, 0-1: long lines running aslant, wandering, thickening and fading out, with thinner ones crossing them. Classic turbulence on a
    sine, with whole periods across the repeat so it tiles. Never the closed loops that a noise's zero crossings make."""
    r = n / 2048.0
    yy_, xx_ = np.mgrid[0:n, 0:n].astype(np.float32)
    g = np.random.default_rng(seed)
    a0, b0 = int(g.integers(2, 4)), int(g.integers(1, 3))
    wander = wnoise(n, 110 * r * scale, seed + 1) * 1.5 + wnoise(n, 34 * r * scale, seed + 2) * 0.55 + wnoise(n, 11 * r * scale, seed + 3) * 0.16
    main = (1 - np.abs(np.sin(tau_ * (a0 * xx_ / n + b0 * yy_ / n) + wander))) ** (30.0 / max(r, 0.5))
    main = main * np.clip(wnoise(n, 130 * r, seed + 4) * 0.9 + 0.55, 0, 1)
    wander2 = wnoise(n, 70 * r * scale, seed + 5) * 1.3 + wnoise(n, 18 * r * scale, seed + 6) * 0.4
    thin = (1 - np.abs(np.sin(tau_ * (-b0 * 2 * xx_ / n + a0 * 2 * yy_ / n) + wander2))) ** (70.0 / max(r, 0.5))
    thin = thin * np.clip(wnoise(n, 90 * r, seed + 7) * 0.9 + 0.2, 0, 1)
    return np.clip(main + thin * 0.6, 0, 1)


def breccia(n, seed):
    """Soft cloudy patches with a little edge to them, the way polished jade breaks up. 0-1, about 0.5."""
    r = n / 2048.0
    a = wnoise(n, 46 * r, seed) + wnoise(n, 15 * r, seed + 1) * 0.4
    return np.clip(0.5 + np.tanh(a * 1.7) * 0.5, 0, 1)


def normal_from(height, strength):
    dx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * 0.5
    dy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * 0.5
    nx, ny = -dx * strength, dy * strength
    nz = np.ones_like(height)
    length = np.sqrt(nx * nx + ny * ny + nz * nz)
    return np.dstack((nx / length, ny / length, nz / length)) * 0.5 + 0.5


def save(name, arr):
    Image.fromarray((np.clip(arr, 0, 1) * 255 + 0.5).astype(np.uint8)).save(out + "/" + name)


def ramp(t, stops):
    t = np.clip(t, 0, 1)
    xs = [s[0] for s in stops]
    return np.dstack([np.interp(t, xs, [s[1][c] for s in stops]) for c in range(3)]).astype(np.float32)


N = 2048

# ---- The windows: diamond panes, light enough for the room behind to show through. Alpha 0 on the lead, which the shader turns to gold.
PANES = 4
yy2, xx2 = np.mgrid[0:1024, 0:1024].astype(np.float32)
u = xx2 / 1024 * PANES
v = yy2 / 1024 * PANES
a_, b_ = u + v, u - v
cell_a, cell_b = np.floor(a_), np.floor(b_)
fa, fb = a_ - cell_a, b_ - cell_b
d = np.minimum(np.minimum(fa, 1 - fa), np.minimum(fb, 1 - fb))
pick2 = np.random.default_rng(5).random((2 * PANES, 2 * PANES))[np.mod(cell_a, 2 * PANES).astype(int), np.mod(cell_b, 2 * PANES).astype(int)]
pane = ramp(pick2, [(0.0, (0.08, 0.36, 0.22)), (0.7, (0.15, 0.5, 0.3)), (1.0, (0.4, 0.74, 0.48))])
pane = pane * (0.86 + 0.34 * np.clip(d[..., None] * 3.0, 0, 1))
lead = np.clip((0.038 - d) / 0.012, 0, 1)
Image.fromarray((np.dstack((np.clip(pane, 0, 1), 1 - lead)) * 255 + 0.5).astype(np.uint8), "RGBA").save(out + "/T_EC_Quarries_BaseColor.png")

# ---- Green marble, for the walls: ART-156's mottled jade in coursed blocks. One repeat is 4.8 m: two blocks of 2.4 x 1.2 in four courses,
# every other course moved half a block. In full colour. Its joints go in the normal map too.
yy3, xx3 = np.mgrid[0:N, 0:N].astype(np.float32)
course = (yy3 / N * 4).astype(int)
across = xx3 / N * 2 + np.where(course % 2 == 1, 0.5, 0.0)
block = np.floor(across).astype(int) % 2
fx, fy = across - np.floor(across), yy3 / N * 4 - course
d_px = np.minimum(np.minimum(fx, 1 - fx) * N / 2, np.minimum(fy, 1 - fy) * N / 4)
block_tone = np.random.default_rng(3).random((4, 2))[course, block]
vein = veins(N, 31)
fleck = breccia(N, 8)
cloud = np.clip(0.5 + 0.28 * wnoise(N, 120, 12) + 0.12 * wnoise(N, 34, 13), 0, 1)
t = np.clip(0.06 + 0.42 * cloud + 0.2 * fleck + 0.26 * block_tone, 0, 1)
stone = ramp(t, [(0.0, (0.2, 0.42, 0.29)), (0.4, (0.32, 0.58, 0.41)), (0.72, (0.47, 0.71, 0.53)), (1.0, (0.67, 0.84, 0.68))])
stone = stone * (1 - vein[..., None] * 0.62) + np.array((0.88, 0.94, 0.8), dtype=np.float32) * vein[..., None] * 0.62
joint = np.clip((3.0 - d_px) / 2.0, 0, 1)
arris = np.clip((10.0 - d_px) / 7.0, 0, 1) * (1 - joint)
stone = stone * (1 - joint[..., None] * 0.68) * (1 + arris[..., None] * 0.08)
save("T_EC_Ashlar_BaseColor.png", stone)
save("T_EC_Ashlar_Normal.png", normal_from(gaussian_filter(1 - np.clip((6.0 - d_px) / 6.0, 0, 1), 0.8) + 0.02 * wnoise(N, 2, 40), 5.0))

# ---- The same blocks in clean ivory, for the palace: taking the colour out of the green marble left dirty stains.
course = (yy3 / N * 4).astype(int)
ivory_t = np.clip(0.62 + 0.14 * wnoise(N, 120, 22) + 0.14 * (block_tone - 0.5), 0, 1)
ivory = ramp(ivory_t, [(0.0, (0.74, 0.71, 0.62)), (0.6, (0.88, 0.85, 0.76)), (1.0, (0.96, 0.94, 0.87))])
vein_i = veins(N, 26, 0.9)
ivory = ivory * (1 - vein_i[..., None] * 0.2)
ivory = ivory * (1 - joint[..., None] * 0.55) * (1 + arris[..., None] * 0.04)
save("T_EC_AshlarPale_BaseColor.png", ivory)

# ---- Polished stone with no blocks, grey, for tinting: ivory trim, verde, jade. Warm veins against a slight cloud.
vein2 = veins(N, 51, 0.8)
cloud2 = 0.5 + 0.24 * wnoise(N, 110, 52) + 0.1 * wnoise(N, 30, 53)
polished = np.clip(0.84 + (cloud2 - 0.5) * 0.08 - vein2 * 0.12, 0, 1)
save("T_EC_Veins_BaseColor.png", np.dstack((polished, polished * 0.985, polished * 0.95)))

# ---- The pavement. Book XI: "a pavement of the same green marble, and where the blocks were joined together were rows of emeralds, set closely,
# and glittering in the brightness of the sun." One repeat is 4.8 m: three blocks of 1.6 m a course, three courses, each moved a third.
# Alpha is 1 on the emeralds, which the shader makes glitter.
course = (yy3 / N * 3).astype(int)
across = xx3 / N * 3 + course / 3.0
block = np.floor(across).astype(int) % 3
fx, fy = across - np.floor(across), yy3 / N * 3 - course
to_x = np.minimum(fx, 1 - fx) * N / 3
to_y = np.minimum(fy, 1 - fy) * N / 3
vein3 = veins(N, 71)
cloud3 = np.clip(0.5 + 0.24 * wnoise(N, 110, 72) + 0.1 * wnoise(N, 30, 73), 0, 1)
tone3 = np.random.default_rng(9).random((3, 3))[course, block]
t = np.clip(0.26 + 0.44 * cloud3 + 0.34 * tone3, 0, 1)
pave = ramp(t, [(0.0, (0.2, 0.42, 0.31)), (0.5, (0.32, 0.56, 0.42)), (1.0, (0.5, 0.71, 0.56))])
pave = pave * (1 - vein3[..., None] * 0.6) + np.array((0.93, 0.97, 0.86), dtype=np.float32) * vein3[..., None] * 0.6
JOINT = 13.0        # half the row of emeralds, in texels: 6 cm wide
BEAD = N / 4.8 * 0.062   # one every 6.2 cm
# The beads along the horizontal joints, then along the vertical ones, whole numbers per repeat so they meet at the seam.
per = round(N / BEAD)
pitch = N / per
hx = (xx3 + pitch / 2) % pitch - pitch / 2
hy = np.minimum(fy, 1 - fy) * N / 3
vy = (yy3 + pitch / 2) % pitch - pitch / 2
vx = np.minimum(fx, 1 - fx) * N / 3
r_h = np.hypot(hx, hy)
r_v = np.hypot(vx, vy)
horizontal = hy < vx
r_bead = np.where(hy < vx, r_h, r_v)
groove = np.minimum(hy, vx)
in_row = groove < JOINT
gold_edge = np.clip((JOINT + 2.5 - groove) / 2.5, 0, 1) * (groove >= JOINT - 0.5)
gem_mask = np.clip((10.8 - r_bead) / 1.5, 0, 1) * in_row
pave = pave * (1 - np.clip((JOINT + 1 - groove) / 2.0, 0, 1)[..., None]) + np.array((0.08, 0.2, 0.13), dtype=np.float32) * np.clip((JOINT + 1 - groove) / 2.0, 0, 1)[..., None]
pave = pave * (1 - gold_edge[..., None] * 0.8) + np.array((0.86, 0.68, 0.32), dtype=np.float32) * gold_edge[..., None] * 0.8
shade = np.clip(1 - r_bead / 11.0, 0, 1)
gem_rgb = ramp(shade, [(0.0, (0.0, 0.22, 0.1)), (0.5, (0.03, 0.62, 0.28)), (0.85, (0.3, 0.95, 0.55)), (1.0, (0.85, 1.0, 0.88))])
pave = pave * (1 - gem_mask[..., None]) + gem_rgb * gem_mask[..., None]
Image.fromarray((np.dstack((np.clip(pave, 0, 1), gem_mask)) * 255 + 0.5).astype(np.uint8), "RGBA").save(out + "/T_EC_Pave_BaseColor.png")
bump = np.clip(groove / JOINT, 0, 1) * 0.5
bump = np.maximum(bump, gem_mask * (0.25 + 0.75 * np.sqrt(np.clip(1 - (r_bead / 11.0) ** 2, 0, 1))) * in_row)
save("T_EC_Pave_Normal.png", normal_from(gaussian_filter(bump, 0.7), 5.0))

# ---- Walnut for the Guardian's chest (ART-154): the grain runs along u, tiled by the world's metres.
wood_n = 1024
wood_rng = np.random.default_rng(41)
long_grain = gaussian_filter(wood_rng.random((wood_n, wood_n)), (1.1, 60.0), mode="wrap")
long_grain = (long_grain - long_grain.min()) / (long_grain.max() - long_grain.min())
broad = gaussian_filter(wood_rng.random((wood_n, wood_n)), (12.0, 150.0), mode="wrap")
broad = (broad - broad.min()) / (broad.max() - broad.min())
wood_t = np.clip(0.2 + 0.8 * (0.55 * broad + 0.45 * long_grain), 0, 1).astype(np.float32)
save("T_EC_Wood_BaseColor.png", ramp(wood_t, [(0.0, (0.16, 0.07, 0.035)), (0.5, (0.34, 0.16, 0.08)), (1.0, (0.56, 0.31, 0.16))]))

# ---- Leaves: 8 x 8 opaque cells, rows 0-3 of the image's bottom deep cypress, rows 4-7 bright box. A midrib, darker at the root, lighter at the tip, a sunny side.
LS = 1024
c = LS // 8
leafmap = np.zeros((LS, LS, 3), dtype=np.float32)
g5 = np.random.default_rng(55)
yl, xl = np.mgrid[0:c, 0:c].astype(np.float32)
fxl, fyl = xl / c, yl / c        # 0 at the cell's left and top
for row in range(8):
    for col in range(8):
        deep = row < 4
        t_ = g5.random()
        tone = ramp(np.array([[t_]], dtype=np.float32), [(0.0, (0.05, 0.22, 0.12)), (0.5, (0.09, 0.32, 0.15)), (1.0, (0.15, 0.42, 0.18))] if deep else [(0.0, (0.2, 0.46, 0.14)), (0.5, (0.32, 0.58, 0.18)), (1.0, (0.48, 0.7, 0.24))])[0, 0]
        along = 1.0 - fyl       # 0 at the root, which is at the bottom of the cell as the image is stored
        cell = tone[None, None, :] * (0.72 + 0.5 * along[..., None]) * (0.92 + 0.16 * fxl[..., None])
        rib = np.exp(-(np.abs(fxl - 0.5) / 0.025) ** 2)[..., None]
        cell = cell * (1 - rib * 0.3) + np.array((0.62, 0.74, 0.34), dtype=np.float32) * rib * 0.3
        y0 = LS - (row + 1) * c
        leafmap[y0:y0 + c, col * c:(col + 1) * c] = cell
save("T_EC_Leaf_BaseColor.png", leafmap)

# ---- Velvet and silk: a fine even weave, a little slub. Tinted in the material.
CS = 512
yc, xc = np.mgrid[0:CS, 0:CS].astype(np.float32)
weave = 0.5 + 0.25 * np.sin(xc / CS * np.pi * 2 * 128) * np.sin(yc / CS * np.pi * 2 * 128)
slub = np.random.default_rng(77).normal(0.0, 1.0, (CS, CS)).astype(np.float32)
clothv = np.clip(0.86 + 0.09 * weave + 0.035 * slub, 0, 1)
save("T_EC_Cloth_BaseColor.png", np.stack([clothv, clothv, clothv], axis=-1))

# ---- The inside of the crystals: long fracture planes and soft clouds. Grey, tiling. The shader multiplies two looks along the refracted ray.
n3 = 1024
inner = np.clip(0.35 + 0.22 * wnoise(n3, 50, 81) + veins(n3, 82, 1.2) * 0.9 + 0.5 * veins(n3, 85, 0.6), 0, 1)
save("T_EC_Inner_BaseColor.png", np.dstack((inner, inner, inner)))

# ---- Leaded glass for the great dome (ART-160): long irregular emerald panes in thin gold came, every pane its own deep or bright green. One repeat
# holds 22 x 22 cells. In full colour, alpha 0 on the came.
n4 = 4096
CELLS = 13
g = np.random.default_rng(21)
px4 = (np.arange(CELLS)[None, :] + 0.15 + g.random((CELLS, CELLS)) * 0.7) * n4 / CELLS
py4 = (np.arange(CELLS)[:, None] + 0.15 + g.random((CELLS, CELLS)) * 0.7) * n4 / CELLS
yy4, xx4 = np.mgrid[0:n4, 0:n4].astype(np.float32)
d1 = np.full((n4, n4), 1e12, dtype=np.float32)
d2 = np.full((n4, n4), 1e12, dtype=np.float32)
owner = np.zeros((n4, n4), dtype=np.int32)
for i in range(CELLS * CELLS):
    x0, y0 = px4.flat[i], py4.flat[i]
    for wx in (-n4, 0, n4):
        for wy in (-n4, 0, n4):
            cx0, cy0 = x0 + wx, y0 + wy
            if cx0 < -n4 * 0.2 or cx0 > n4 * 1.2 or cy0 < -n4 * 0.2 or cy0 > n4 * 1.2:
                continue
            x_0, x_1 = max(int(cx0 - n4 * 0.34), 0), min(int(cx0 + n4 * 0.34), n4)
            y_0, y_1 = max(int(cy0 - n4 * 0.34), 0), min(int(cy0 + n4 * 0.34), n4)
            if x_0 >= x_1 or y_0 >= y_1:
                continue
            dd = (xx4[y_0:y_1, x_0:x_1] - cx0) ** 2 + (yy4[y_0:y_1, x_0:x_1] - cy0) ** 2
            s1, s2, so = d1[y_0:y_1, x_0:x_1], d2[y_0:y_1, x_0:x_1], owner[y_0:y_1, x_0:x_1]
            closer = dd < s1
            s2[:] = np.where(closer, s1, np.minimum(s2, dd))
            so[:] = np.where(closer, i, so)
            s1[:] = np.where(closer, dd, s1)
edge_px = (np.sqrt(d2) - np.sqrt(d1)) * 0.5
tone4 = g.random(CELLS * CELLS)[owner]
glass = ramp(tone4, [(0.0, (0.01, 0.34, 0.19)), (0.5, (0.02, 0.46, 0.25)), (0.85, (0.05, 0.6, 0.33)), (1.0, (0.16, 0.74, 0.44))])
# Hand-made glass: long faint streaks, the same way across a whole pane.
streaks = 1 + 0.07 * gaussian_filter(np.random.default_rng(90).standard_normal((1024, 1024)).astype(np.float32), (2, 22), mode="wrap")[np.ix_(np.arange(n4) // 4, np.arange(n4) // 4)][..., None] * 12
glass = glass * (0.8 + 0.46 * np.clip(edge_px[..., None] / 40.0, 0, 1)) * streaks
came4 = np.clip((5.0 - edge_px) / 1.6, 0, 1)
Image.fromarray((np.dstack((np.clip(glass, 0, 1), 1 - came4)) * 255 + 0.5).astype(np.uint8), "RGBA").save(out + "/T_EC_Mosaic_BaseColor.png")
print("saved", out)
