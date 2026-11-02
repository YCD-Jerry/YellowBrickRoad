"""The Emerald City's stone (Chapter 6), two tiling textures on Poly Haven "Marble 01" by Rob Tuytel (CC0), tinted green.

T_EC_Marble: plain green marble for walls and anything else that was flat colour.
T_EC_Paving: book XI, "the pavement was of the same green marble, and where the blocks were joined together were
rows of emeralds, set closely": two blocks by two, thin gold-dark joints with emeralds along them.

Run: uv run --no-project --with pillow --with numpy python ec_marble.py <marble_diffuse.jpg> <out_folder>
"""
import sys
from PIL import Image, ImageFilter
import numpy as np

SIZE = 1024


def tinted(path):
    image = Image.open(path).convert("L").resize((SIZE, SIZE), Image.LANCZOS)
    v = np.asarray(image, dtype=np.float32) / 255.0
    v = (v - v.mean()) / max(v.std(), 1e-3)
    v = np.clip(0.5 + v * 0.2, 0.0, 1.0)
    dark, light = np.array([0.20, 0.50, 0.38]), np.array([0.62, 0.86, 0.72])
    return dark[None, None] + (light - dark)[None, None] * v[..., None]


def seamless(rgb):
    """Cross-fades the edges so the photo tiles."""
    fade = SIZE // 12
    out = rgb.copy()
    ramp = np.linspace(0.0, 1.0, fade)[:, None]
    out[:fade] = rgb[:fade] * ramp[..., None] + rgb[-fade:] * (1.0 - ramp[..., None])
    ramp = np.linspace(0.0, 1.0, fade)[None, :]
    row = out.copy()
    out[:, :fade] = row[:, :fade] * ramp[..., None] + row[:, -fade:] * (1.0 - ramp[..., None])
    return out


def paving(stone):
    out = stone.copy()
    block = SIZE // 2
    yy, xx = np.mgrid[0:SIZE, 0:SIZE]
    # Each block a little lighter or darker than its neighbour.
    shade = {(0, 0): 1.03, (1, 0): 0.93, (0, 1): 0.96, (1, 1): 1.06}
    for (i, j), s in shade.items():
        out[((yy // block) == j) & ((xx // block) == i)] *= s
    # Joints: distance to the nearest line, wrapping.
    dx = np.minimum(xx % block, block - xx % block)
    dy = np.minimum(yy % block, block - yy % block)
    joint = np.minimum(dx, dy)
    out[joint < 22] = out[joint < 22] * 0.55
    gold = np.array([0.72, 0.62, 0.28])
    rim = (joint >= 19) & (joint < 22)
    out[rim] = gold
    # Emeralds set closely along the joints: a diamond each, lit on one facet.
    pitch = block // 8
    along_x = (dy < 22)
    along_y = (dx < 22)
    for mask, a, b in ((along_x, xx, dy), (along_y, yy, dx)):
        u = np.abs((a % pitch) - pitch / 2)
        diamond = (u + b) < 19
        lit = (a % pitch) < pitch / 2
        out[mask & diamond & lit] = np.array([0.42, 0.98, 0.64])
        out[mask & diamond & ~lit] = np.array([0.08, 0.62, 0.36])
    return out


def save(rgb, path):
    Image.fromarray((np.clip(rgb, 0, 1) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(0.6)).save(path)


stone = seamless(tinted(sys.argv[1]))
save(stone, f"{sys.argv[2]}/T_EC_Marble_BaseColor.png")
save(paving(stone), f"{sys.argv[2]}/T_EC_Paving_BaseColor.png")
