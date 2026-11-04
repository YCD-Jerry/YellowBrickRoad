"""The dome's fish-scale tile. A tiling base colour, with a slightly different green on every scale and a thin gold-dark edge.
Run: uv run --no-project --with pillow --with numpy python ec_textures.py <out_folder>"""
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
dark_g = np.array([0.03, 0.3, 0.2])
mid_g = np.array([0.12, 0.62, 0.38])
light_g = np.array([0.5, 0.92, 0.62])
pane = np.where(pick2 < 0.6, dark_g + (mid_g - dark_g) * (pick2 / 0.6), mid_g + (light_g - mid_g) * ((pick2 - 0.6) / 0.4))
pane = pane * (0.82 + 0.5 * np.clip(d[..., None] * 3.0, 0, 1))
lead = np.clip((0.045 - d) / 0.015, 0, 1)[..., None]
pane = pane * (1 - lead) + np.array([0.06, 0.08, 0.05]) * lead
Image.fromarray((np.clip(pane, 0, 1) * 255 + 0.5).astype(np.uint8)).save(out + "/T_EC_Quarries_BaseColor.png")
print("saved", out)
