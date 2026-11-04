"""The city's own textures: dressed stone, window quarries and the dome's fish-scale tile. The scale: a tiling base colour, with a slightly different green on every scale and a thin gold-dark edge.
Run: uv run --no-project --with pillow --with numpy python ec_textures.py <out_folder> <T_EC_Marble_BaseColor.png>"""
import sys
import numpy as np
from PIL import Image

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

# ---- The windows: small diamond panes in dark lead, each pane its own green, a little lighter towards its middle.
PANES = 4
u = xx / SIZE * PANES
v = yy / SIZE * PANES
a = u + v
b = u - v
cell_a = np.floor(a)
cell_b = np.floor(b)
fa = a - cell_a
fb = b - cell_b
d = np.minimum(np.minimum(fa, 1 - fa), np.minimum(fb, 1 - fb))
h = (cell_a * 12.9898 + cell_b * 78.233)
# Tiling: the cell indices wrap with the repeat.
ca = np.mod(cell_a, 2 * PANES)
cb = np.mod(cell_b, 2 * PANES)
pane_rng = np.random.default_rng(5).random((2 * PANES, 2 * PANES))
pick2 = pane_rng[ca.astype(int), cb.astype(int)][..., None]
dark_g = np.array([0.01, 0.16, 0.09])
mid_g = np.array([0.03, 0.4, 0.2])
light_g = np.array([0.32, 0.82, 0.5])
pane = np.where(pick2 < 0.82, dark_g + (mid_g - dark_g) * (pick2 / 0.82), mid_g + (light_g - mid_g) * ((pick2 - 0.82) / 0.18))
pane = pane * (0.82 + 0.5 * np.clip(d[..., None] * 3.0, 0, 1))
lead = np.clip((0.045 - d) / 0.015, 0, 1)[..., None]
pane = pane * (1 - lead) + np.array([0.06, 0.08, 0.05]) * lead
Image.fromarray((np.clip(pane, 0, 1) * 255 + 0.5).astype(np.uint8)).save(out + "/T_EC_Quarries_BaseColor.png")

# ---- Dressed stone: fine veins from the marble photo's detail only, coursed blocks with thin joints, each block a shade its own.
# One repeat is 4.8 m: two blocks of 2.4 x 1.2 in each of four courses, every other course moved half a block. Grey, for tinting.
marble = np.asarray(Image.open(sys.argv[2]).convert("L").resize((SIZE, SIZE), Image.LANCZOS), dtype=np.float32) / 255.0
from PIL import ImageFilter
blur = np.asarray(Image.fromarray((marble * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(40)), dtype=np.float32) / 255.0
veins = np.clip(0.5 + (marble - blur) * 1.5, 0, 1)
# The same veins alone, for polished stone and mouldings: no blocks, no patchwork.
polished = 0.82 + (veins - 0.5) * 0.5
Image.fromarray((np.clip(polished, 0, 1) * 255 + 0.5).astype(np.uint8)).convert("RGB").save(out + "/T_EC_Veins_BaseColor.png")
course = (yy / SIZE * 4).astype(int)
across = xx / SIZE * 2 + np.where(course % 2 == 1, 0.5, 0.0)
block = np.floor(across).astype(int) % 2
tone = np.random.default_rng(3).random((4, 2)) * 0.09 - 0.045
stone = 0.8 + (veins - 0.5) * 0.3 + tone[course, block]
fx = across - np.floor(across)
fy = yy / SIZE * 4 - course
d_px = np.minimum(np.minimum(fx, 1 - fx) * SIZE / 2, np.minimum(fy, 1 - fy) * SIZE / 4)
joint = np.clip((3.2 - d_px) / 2.0, 0, 1)
arris = np.clip((9.0 - d_px) / 6.0, 0, 1) * (1 - joint)
stone = stone * (1 - joint * 0.62) * (1 + arris * 0.05)
Image.fromarray((np.clip(stone, 0, 1) * 255 + 0.5).astype(np.uint8)).convert("RGB").save(out + "/T_EC_Ashlar_BaseColor.png")
# ---- Mosaic glass for the dome and the crystals: irregular emerald panes in thin gold leads (ART-160). One repeat, 12 x 12 cells.
CELLS = 12
g = np.random.default_rng(21)
px = (np.arange(CELLS)[None, :] + g.random((CELLS, CELLS))) * SIZE / CELLS
py = (np.arange(CELLS)[:, None] + g.random((CELLS, CELLS))) * SIZE / CELLS
d1 = np.full((SIZE, SIZE), 1e12, dtype=np.float32)
d2 = np.full((SIZE, SIZE), 1e12, dtype=np.float32)
owner = np.zeros((SIZE, SIZE), dtype=np.int32)
for i in range(CELLS * CELLS):
    x0, y0 = px.flat[i], py.flat[i]
    for wx in (-SIZE, 0, SIZE):
        for wy in (-SIZE, 0, SIZE):
            cx0, cy0 = x0 + wx, y0 + wy
            if cx0 < -SIZE * 0.34 or cx0 > SIZE * 1.34 or cy0 < -SIZE * 0.34 or cy0 > SIZE * 1.34:
                continue
            d = (xx - cx0) ** 2 + (yy - cy0) ** 2
            closer = d < d1
            d2 = np.where(closer, d1, np.minimum(d2, d))
            owner = np.where(closer, i, owner)
            d1 = np.where(closer, d, d1)
edge_px = (np.sqrt(d2) - np.sqrt(d1)) * 0.5
tones = g.random(CELLS * CELLS)
tone = tones[owner][..., None]
low, midg, high = np.array([0.02, 0.3, 0.16]), np.array([0.035, 0.42, 0.23]), np.array([0.1, 0.6, 0.34])
glass = np.where(tone < 0.72, low + (midg - low) * (tone / 0.72), midg + (high - midg) * ((tone - 0.72) / 0.28))
# Each pane a little brighter towards its middle, like light through thick glass; a streak of colour across it.
glass = glass * (0.82 + 0.42 * np.clip(edge_px[..., None] / 34.0, 0, 1))
lead = np.clip((2.2 - edge_px) / 1.2, 0, 1)[..., None]
glass = glass * (1 - lead) + np.array([0.72, 0.56, 0.22]) * lead
Image.fromarray((np.clip(glass, 0, 1) * 255 + 0.5).astype(np.uint8)).save(out + "/T_EC_Mosaic_BaseColor.png")
print("saved", out)
