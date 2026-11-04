"""Textures for the raft (ART-233), the dead tree and its stump (ART-234). The raft's bark is the approved top view itself, which is sharp
enough to stand on. The tree's views are too soft for a trunk she walks along (72 px/m), so its bark is painted here flake by flake in the
same manner: thousands of serrated leaf-shaped flakes laid over each other in long bands that wander and interlace, grey-tan plates on
caramel-edged scales over dark furrows, knots the bands flow round. Each texture also leaves a height map, which wood_props.py uses to move
the mesh itself, so the outline is bark too.
Run: uv run --no-project --with pillow --with numpy --with scipy python wood_textures.py <repo root> <out folder>"""
import json
import os
import sys
import numpy as np
from PIL import Image, ImageFilter
from scipy.ndimage import gaussian_filter, map_coordinates

root, out = sys.argv[1], sys.argv[2]
os.makedirs(out, exist_ok=True)
concept = os.path.join(root, "SourceArt", "concept")


def save(name, arr):
    Image.fromarray((np.clip(arr, 0, 1) * 255 + 0.5).astype(np.uint8)).save(os.path.join(out, name))


def normal_map(height, strength):
    """Tangent-space normals, green up (Unity's convention), from a height in image rows: row 0 is the top of the texture."""
    dx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * 0.5
    dy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * 0.5
    nx, ny = -dx * strength, dy * strength
    nz = np.ones_like(height)
    length = np.sqrt(nx * nx + ny * ny + nz * nz)
    return np.dstack((nx / length, ny / length, nz / length)) * 0.5 + 0.5


def disc(path, centre, radius, size, rim, grade=(1.0, 1.0, 1.0)):
    """The cut face: the rings inside the circle, a dark line of bark at the very edge."""
    img = Image.open(path).convert("RGB").crop((centre[0] - radius, centre[1] - radius, centre[0] + radius, centre[1] + radius)).resize((size, size), Image.LANCZOS)
    a = np.asarray(img, dtype=np.float32) / 255.0 * np.array(grade, dtype=np.float32)
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32)
    d = np.hypot(xx - size / 2, yy - size / 2) / (size / 2)
    edge = np.clip((d - 0.93) / 0.04, 0, 1)[..., None]
    return a * (1 - edge) + np.array(rim, dtype=np.float32) * edge


# ---------------------------------------------------------------- The raft

top_full = Image.open(os.path.join(concept, "ART-233_raft_v1_top.png")).convert("RGB")
top = top_full.crop((45, 68, 1400, 1020))
SIZE = 2048
deck_h = round(952 * SIZE / 1355)
atlas = np.zeros((SIZE, SIZE, 3), dtype=np.float32)
deck = np.asarray(top.resize((SIZE, deck_h), Image.LANCZOS).filter(ImageFilter.UnsharpMask(2, 60, 2)), dtype=np.float32) / 255.0
atlas[:deck_h] = deck
cut_path = os.path.join(concept, "ART-234_cut_v3.png")
face = disc(cut_path, (712, 520), 425, SIZE - deck_h - 20, (0.27, 0.14, 0.06))
atlas[deck_h + 10:deck_h + 10 + face.shape[0], 10:10 + face.shape[1]] = face
second = np.rot90(face, 1) * np.array([0.94, 0.9, 0.84])
atlas[deck_h + 10:deck_h + 10 + face.shape[0], 30 + face.shape[1]:30 + 2 * face.shape[1]] = second
# Where the picture's pegs really are. They are then painted out of the deck, with bark from further along the same log, so that the modelled
# pegs are the only ones and no ghost shows beside them.
pix = np.asarray(top, dtype=np.float32) / 255.0
ROWS = 12
pegs = []
scale = SIZE / 1355.0
yy_, xx_ = np.mgrid[0:deck_h, 0:SIZE].astype(np.float32)
for r in range(ROWS):
    y0, y1 = int(r * 952 / ROWS), int((r + 1) * 952 / ROWS)
    for gx in (142 - 45, 725 - 45, 1308 - 45):
        x0, x1 = max(gx - 36, 0), min(gx + 36, 1355)
        win = pix[y0:y1, x0:x1]
        mask = (win[..., 0] > 0.8) & (win[..., 1] > 0.64) & (win[..., 2] > 0.4)
        ys, xs = np.nonzero(mask)
        if ys.size >= 40:
            cx, cy = x0 + float(np.median(xs)), y0 + float(np.median(ys))
        else:
            cx, cy = float(gx), (y0 + y1) / 2.0
        pegs.append([r, cx / 1355.0, (cy - y0) / (y1 - y0), 0.052])
        # A soft disc of bark from further along, wide enough to take the peg's painted shadow too.
        px_, py_ = cx * scale, cy * deck_h / 952.0
        patch = np.clip((42.0 - np.hypot(xx_ - px_, yy_ - py_)) / 12.0, 0, 1)[..., None]
        box = np.nonzero(patch[..., 0])
        src_x = box[1] + (130 if px_ < SIZE / 2 else -130)
        atlas[box] = atlas[box] * (1 - patch[box]) + atlas[box[0], src_x] * patch[box]
save("T_Raft_BaseColor.png", atlas)
grey = atlas.mean(axis=2)
detail = grey - gaussian_filter(grey, 18)
save("T_Raft_Normal.png", normal_map(gaussian_filter(detail, 0.7), 7.0))
np.save(os.path.join(out, "raft_height.npy"), detail.astype(np.float32))
regions = {"raft": {"size": SIZE, "deck_h": deck_h, "rows": ROWS, "disc": [10, deck_h + 10, face.shape[0]], "disc2": [30 + face.shape[1], deck_h + 10, face.shape[0]], "pegs": pegs}}


# ---------------------------------------------------------------- Bark, painted flake by flake

def noise(shape, sigma, rng):
    a = gaussian_filter(rng.standard_normal(shape).astype(np.float32), sigma, mode="wrap")
    return a / (a.std() + 1e-6)


class Bark:
    def __init__(self, width, height, ppm, dark, seed):
        self.w, self.h, self.ppm = width, height, ppm
        self.rng = np.random.default_rng(seed)
        self.col = np.ones((height, width, 3), dtype=np.float32) * np.array(dark, dtype=np.float32)
        self.hgt = np.zeros((height, width), dtype=np.float32)
        self.fib = noise((512, 2048), (0.7, 16), self.rng)

    def flake(self, cx, cy, length, half, tone, edge, lift, teeth=0.2):
        """One flake, drawn with its grain along x. Sizes in pixels. y wraps."""
        rng = self.rng
        x0, x1 = int(cx - length / 2 - 6), int(cx + length / 2 + 6)
        y0, y1 = int(cy - half * 1.4 - 8), int(cy + half * 1.4 + 8)
        xi = np.arange(max(x0, 0), min(x1, self.w))
        if xi.size < 4:
            return
        yi = np.arange(y0, y1)
        u, vp = np.meshgrid((xi - cx) / (length / 2), yi - cy)
        vp = vp - half * rng.uniform(-0.5, 0.5) * u * u
        env = np.clip(1.0 - np.abs(u) ** 2.4, 0, 1) ** 0.62
        count = max(4, int(length / 13))
        nodes = np.linspace(-1, 1, count)
        top_t = 1.0 - teeth * np.interp(u, nodes, rng.random(count) ** 1.5) * 2
        low_t = 1.0 - teeth * np.interp(u, nodes, rng.random(count) ** 1.5) * 2
        hw = half * env * np.where(vp < 0, top_t, low_t)
        d = np.abs(vp)
        alpha = np.clip(hw - d + 0.7, 0, 1)
        soft = self.ppm * 0.012
        shadow = np.clip((hw + soft - d) / (soft * 1.4), 0, 1) * (env > 0.02) * 0.5
        e = np.clip(d / np.maximum(hw, 0.5), 0, 1)
        iy = np.ix_(yi % self.h, xi)
        fy, fx = rng.integers(0, 512), rng.integers(0, 2048)
        fibre = self.fib[np.ix_((yi + fy) % 512, (xi + fx) % 2048)]
        body = tone[None, None, :] * (0.84 + 0.2 * (u * 0.5 + 0.5))[..., None] * (1 + 0.08 * fibre)[..., None]
        rim = np.clip((e - 0.76) / 0.2, 0, 1)[..., None]
        edge_c = np.where((vp < 0)[..., None], edge[None, None, :], edge[None, None, :] * 0.6)
        colour = body * (1 - rim * 0.78) + edge_c * rim * 0.78
        a3 = alpha[..., None]
        dst = self.col[iy] * (1 - shadow[..., None])
        self.col[iy] = dst * (1 - a3) + colour * a3
        h_new = lift + 0.05 * u + 0.16 * (1 - e * e) + 0.015 * fibre
        self.hgt[iy] = self.hgt[iy] * (1 - alpha) + h_new * alpha

    def bands(self, breadth):
        rng = self.rng
        widths = []
        y = 0.0
        while y < self.h:
            bw = rng.uniform(0.72, 1.35) * breadth * self.ppm
            widths.append(bw)
            y += bw
        scale = self.h / sum(widths)
        out = []
        y = 0.0
        for bw in widths:
            out.append((y + bw * scale / 2, bw * scale))
            y += bw * scale
        return out

    def warp(self, along, around, amp, knots=()):
        """Straight bands become wandering ones; bands part round the knots like water round a stone."""
        rng = self.rng
        yy, xx = np.mgrid[0:self.h, 0:self.w].astype(np.float32)
        dy = noise((self.h, self.w), (around * self.ppm, along * self.ppm), rng) * amp * self.ppm
        dx = noise((self.h, self.w), (around * self.ppm, along * self.ppm), rng) * amp * 0.5 * self.ppm
        span = float(self.h)
        for ka, kb, kr in knots:
            da = xx - ka * self.ppm
            db = (yy - kb * self.ppm + span / 2) % span - span / 2
            rp = kr * self.ppm
            d = np.hypot(da / 2.0, db)
            dy += np.sign(db + 0.01) * np.exp(-(d / (rp * 2.2)) ** 2) * rp * 1.2
        coords = [yy - dy, xx - dx]
        self.col = np.dstack([map_coordinates(self.col[..., c], coords, order=1, mode="grid-wrap") for c in range(3)])
        self.hgt = map_coordinates(self.hgt, coords, order=1, mode="grid-wrap")
        for ka, kb, kr in knots:
            self.knot(ka * self.ppm, kb * self.ppm, kr * self.ppm)

    def knot(self, cx, cy, r):
        x0, x1 = int(max(cx - r * 2.4, 0)), int(min(cx + r * 2.4, self.w))
        y0, y1 = int(cy - r * 1.6), int(cy + r * 1.6)
        xi, yi = np.arange(x0, x1), np.arange(y0, y1)
        xx, yy = np.meshgrid(xi - cx, yi - cy)
        d = np.hypot(xx / 1.45, yy) / r
        iy = np.ix_(yi % self.h, xi)
        alpha = np.clip((1.35 - d) / 0.25, 0, 1)[..., None]
        rings = 0.5 + 0.5 * np.sin(d * 22.0 + 2.0 * np.sin(np.arctan2(yy, xx) * 3))
        wood = np.array((0.26, 0.17, 0.11), dtype=np.float32) * (1 - rings[..., None]) + np.array((0.58, 0.41, 0.25), dtype=np.float32) * rings[..., None]
        eye = np.clip((0.3 - d) / 0.1, 0, 1)[..., None]
        wood = wood * (1 - eye) + np.array((0.06, 0.04, 0.03), dtype=np.float32) * eye
        self.col[iy] = self.col[iy] * (1 - alpha) + wood * alpha
        rim = np.exp(-((d - 1.05) / 0.2) ** 2)
        self.hgt[iy] = self.hgt[iy] * (1 - alpha[..., 0]) + (0.42 + 0.3 * rim - 0.4 * eye[..., 0] + 0.03 * rings) * alpha[..., 0]


def paint(width, height, ppm, palette, seed, breadth, small, medium, large, knots=(), wander=(1.3, 0.35, 0.1), small_fill=0.26):
    p = {k: np.array(v, dtype=np.float32) for k, v in palette.items()}
    b = Bark(width, height, ppm, p["dark"], seed)
    rng = b.rng
    bands = b.bands(breadth)
    for yc, bw in bands:    # A deep layer under it all, so that the furrow proper is a thin dark line.
        x = rng.uniform(-medium[1] * ppm, 0)
        while x < width:
            length = rng.uniform(*medium) * ppm
            b.flake(x, yc + bw * rng.normal(0, 0.03), length, bw * rng.uniform(0.42, 0.5), p["deep"] * rng.uniform(0.85, 1.15), p["deep"] * 1.5, 0.14)
            x += length * rng.uniform(0.25, 0.45)
    for yc, bw in bands:    # Scales: most of the surface.
        for lane in (-0.28, 0.0, 0.28):
            x = rng.uniform(-small[1] * ppm, 0)
            while x < width:
                length = rng.uniform(*small) * ppm
                tone = p["caramel"] if rng.random() < 0.2 else p["brown"] if rng.random() < 0.6 else p["taupe"]
                b.flake(x, yc + bw * (lane + rng.normal(0, 0.09)), length, bw * rng.uniform(0.09, 0.17), tone * rng.uniform(0.88, 1.12), p["edge"], 0.3)
                x += length * rng.uniform(small_fill * 0.7, small_fill * 1.3)
    for yc, bw in bands:    # Plates: along the band's crown.
        x = rng.uniform(-medium[1] * ppm, 0)
        while x < width:
            length = rng.uniform(*medium) * ppm
            tone = p["grey"] if rng.random() < 0.6 else p["taupe"]
            b.flake(x, yc + bw * rng.normal(0, 0.16), length, bw * rng.uniform(0.16, 0.27), tone * rng.uniform(0.9, 1.1), p["edge"], 0.46)
            x += length * rng.uniform(0.5, 1.0)
    for yc, bw in bands:    # The great pale leaves, few and far between, some with small scales on them.
        x = rng.uniform(0, large[1] * ppm)
        while x < width:
            length = rng.uniform(*large) * ppm
            cy = yc + bw * rng.normal(0, 0.12)
            b.flake(x, cy, length, bw * rng.uniform(0.2, 0.34), p["pale"] * rng.uniform(0.92, 1.06), p["edge"], 0.6, teeth=0.14)
            for _ in range(rng.integers(1, 5)):
                l2 = rng.uniform(*small) * ppm
                b.flake(x + rng.uniform(-0.45, 0.45) * length, cy + bw * rng.normal(0, 0.14), l2, bw * rng.uniform(0.05, 0.1), p["caramel"] * rng.uniform(0.9, 1.1), p["edge"], 0.74)
            x += length * rng.uniform(1.6, 4.0)
    for yc, bw in bands:    # Tiny serrated scales over everything, the grain of the whole.
        x = rng.uniform(-small[1] * ppm, 0)
        while x < width:
            length = rng.uniform(*small) * ppm * 0.55
            tone = p["brown"] if rng.random() < 0.45 else p["taupe"] if rng.random() < 0.6 else p["caramel"]
            b.flake(x, yc + bw * rng.normal(0, 0.27), length, bw * rng.uniform(0.03, 0.065), tone * rng.uniform(0.85, 1.12), p["edge"], 0.66, teeth=0.26)
            x += length * rng.uniform(0.3, 0.6)
    b.warp(wander[0], wander[1], wander[2], knots)
    return b.col, np.clip(b.hgt, 0, 1)


def streak(width, height, seed):
    """Split pale wood, for the broken ends: long grain along x, dark lines in it."""
    rng = np.random.default_rng(seed)
    a = noise((height, width), (1.0, 70), rng)
    b = noise((height, width), (7, 200), rng)
    t = np.clip(0.62 + 0.26 * a + 0.22 * b, 0, 1)[..., None]
    c = np.array((0.58, 0.36, 0.17)) * (1 - t) + np.array((0.98, 0.79, 0.52)) * t
    line = np.clip((a - 1.5) / 0.6, 0, 1)[..., None]
    return c * (1 - line) + np.array((0.2, 0.11, 0.06)) * line


TREE = {"dark": (0.19, 0.14, 0.1), "deep": (0.36, 0.27, 0.2), "brown": (0.44, 0.32, 0.23), "taupe": (0.55, 0.46, 0.37), "grey": (0.66, 0.59, 0.5), "pale": (0.78, 0.71, 0.6), "caramel": (0.72, 0.52, 0.33), "edge": (0.86, 0.67, 0.43)}
STUMP = TREE

# The dead tree: 8192 x 4096, 422 px/m, because she walks along it. The trunk's strip, then three limbs, then the cut and the split wood.
W, H = 8192, 4096
PPM = W / 19.4
strip_h = int(round(4.3 * PPM))
col = np.zeros((H, W, 3), dtype=np.float32)
hgt = np.zeros((H, W), dtype=np.float32)
c, h = paint(W, strip_h, PPM, TREE, 41, 0.31, (0.26, 0.55), (0.55, 1.05), (1.0, 1.9), knots=((3.6, 1.05, 0.09), (11.9, 2.9, 0.08), (7.6, 3.75, 0.06)), wander=(0.95, 0.3, 0.14))
col[:strip_h], hgt[:strip_h] = c, h
y = strip_h + 8
branches = []
x = 0
for i, (length, around, breadth) in enumerate(((4.2, 1.9, 0.21), (2.6, 1.15, 0.15), (3.0, 1.2, 0.15))):
    bw, bh = int(length * PPM), int(around * PPM)
    c, h = paint(bw, bh, PPM, TREE, 50 + i, breadth, (0.16, 0.34), (0.32, 0.62), (0.6, 1.1), knots=((1.4, around * 0.3, 0.05),) if i == 0 else (), wander=(0.8, 0.22, 0.05))
    col[y:y + bh, x:x + bw], hgt[y:y + bh, x:x + bw] = c, h
    branches.append([x, y, bw, bh])
    x += bw + 8
y2 = y + max(b[3] for b in branches) + 8
cut_size = H - y2 - 8
def chopped(face_):
    """Tool marks along x (the hinge's way), the wood's rings under them: an axe's face, and a duller one than the picture's clean slice."""
    n_ = face_.shape[0]
    r_ = np.random.default_rng(234)
    marks = gaussian_filter(r_.standard_normal((n_, n_)).astype(np.float32), (1.2, 70), mode="wrap")
    marks /= marks.std() + 1e-6
    broad = gaussian_filter(r_.standard_normal((n_, n_)).astype(np.float32), (9, 90), mode="wrap")
    broad /= broad.std() + 1e-6
    shade = 1.0 + 0.1 * np.clip(marks, -2.5, 2.5) + 0.07 * broad
    return face_ * np.array((0.74, 0.68, 0.6), dtype=np.float32) * shade[..., None]


face = chopped(disc(cut_path, (712, 520), 425, cut_size, (0.2, 0.12, 0.07)))
col[y2:y2 + cut_size, 8:8 + cut_size] = face
sx = 8 + cut_size + 8
col[y2:y2 + cut_size, sx:W - 8] = streak(W - 8 - sx, cut_size, 61)
save("T_DeadTree_BaseColor.png", col)
save("T_DeadTree_Normal.png", normal_map(gaussian_filter(hgt, 0.7), 9.0))
np.save(os.path.join(out, "deadtree_height.npy"), gaussian_filter(hgt, 6.0))
regions["tree"] = {"w": W, "h": H, "ppm": PPM, "strip_h": strip_h, "branches": branches, "cut": [8, y2, cut_size], "wood": [sx, y2, W - 8 - sx, cut_size]}

# The stump: 4096 x 2048. One sheet: around runs across, and down the wall and out along the root runs down, so the strands flow from the
# wall into the roots with no seam at all. Below it the cut.
SP = 820.0
strip_w, strip_h = 4096, 1500
c, h = paint(strip_h, strip_w, SP, STUMP, 71, 0.27, (0.24, 0.5), (0.5, 0.95), (0.95, 1.7), wander=(0.75, 0.25, 0.08))
col = np.zeros((2048, 4096, 3), dtype=np.float32)
hgt = np.zeros((2048, 4096), dtype=np.float32)
col[:strip_h], hgt[:strip_h] = np.transpose(c, (1, 0, 2)), h.T
cut_size = 2048 - strip_h - 16
face = chopped(disc(cut_path, (712, 520), 425, cut_size, (0.17, 0.09, 0.04)))
col[strip_h + 8:strip_h + 8 + cut_size, 8:8 + cut_size] = face
sx_ = 8 + cut_size + 8
col[strip_h + 8:strip_h + 8 + cut_size, sx_:4096 - 8] = streak(4096 - 8 - sx_, cut_size, 62)
save("T_DeadTreeStump_BaseColor.png", col)
save("T_DeadTreeStump_Normal.png", normal_map(gaussian_filter(hgt, 0.8), 12.0))
np.save(os.path.join(out, "stump_height.npy"), gaussian_filter(hgt, 5.0))
regions["stump"] = {"w": 4096, "h": 2048, "strip": [strip_w, strip_h], "cut": [8, strip_h + 8, cut_size], "wood": [sx_, strip_h + 8, 4096 - 8 - sx_, cut_size]}

with open(os.path.join(out, "regions.json"), "w", encoding="utf-8") as f:
    json.dump(regions, f, indent=1)
print("saved", out)
