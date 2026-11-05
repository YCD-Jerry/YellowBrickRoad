"""The Great Head of Oz (book XI, XV), sculpted as a field and cut into its moving parts.
Not a person's face: a made thing, a mask for a throne, long planes and a still, heavy gaze. No hair, no ears, no neck (book XI: 'without a body').
The mass is lofted from curves up the head (its profile, its width); the features are relief on that mass, so they grow out of its planes.
Units: the head's height is 1, chin at z 0; x to its left, f toward the front. The kit's y is -f.
Run: uv run --no-project --with numpy --with scipy --with scikit-image python ozhead_sdf.py <out.npz> [voxel, in head heights]"""
import sys
from math import pi
import numpy as np
from scipy.interpolate import PchipInterpolator
from scipy.ndimage import gaussian_filter, map_coordinates
from skimage import measure

out = sys.argv[1]
V = float(sys.argv[2]) if len(sys.argv) > 2 else 0.004


def curve(pts):
    a = np.array(pts, dtype=np.float64)
    fn = PchipInterpolator(a[:, 0], a[:, 1])
    lo, hi = a[0, 0], a[-1, 0]
    return lambda t: fn(np.clip(t, lo, hi)).astype(np.float32)


def smin(a, b, k):
    h = np.clip(0.5 + 0.5 * (b - a) / k, 0.0, 1.0)
    return b + (a - b) * h - k * h * (1.0 - h)


def smax(a, b, k):
    return -smin(-a, -b, k)


def smooth(a, b, t):
    s = np.clip((t - a) / (b - a), 0.0, 1.0)
    return s * s * (3.0 - 2.0 * s)


def bump(x, z, cx, cz, sx, sz, px=2.0, pz=2.0):
    return np.exp(-(np.abs(x - cx) / sx) ** px - (np.abs(z - cz) / sz) ** pz)


xs = np.arange(0.0, 0.36, V, dtype=np.float32)
fs = np.arange(-0.52, 0.54, V, dtype=np.float32)
zs = np.arange(-0.03, 1.03, V, dtype=np.float32)
x, f, z = np.meshgrid(xs, fs, zs, indexing="ij")

# ---------------------------------------------------------------- The mass, lofted

def dome(top, base, z0=0.72, knots=(0.0, 0.25, 0.45, 0.6, 0.72, 0.82, 0.9, 0.95, 0.98, 1.0)):
    """The crown: a true ellipse from z0 to the top, from base to top, or it comes to a point."""
    return [(z0 + (1.0 - z0) * t, top + (base - top) * (1.0 - t * t) ** 0.5) for t in knots]


def chin(foot, base, z1=0.06, knots=(1.0, 0.9, 0.75, 0.55, 0.3, 0.12)):
    """The same under the chin, so it rounds off and doesn't end in a nub."""
    return [(z1 - z1 * t, foot + (base - foot) * (1.0 - t * t) ** 0.5) for t in knots]


FOOT = 0.285            # where the slices close, under the chin
TOP_F = -0.045          # and over the crown
FRONT = curve(chin(FOOT, 0.372) + [(0.09, 0.378), (0.14, 0.362), (0.18, 0.36), (0.25, 0.375), (0.33, 0.385), (0.45, 0.388), (0.55, 0.388), (0.62, 0.388)] + dome(TOP_F, 0.38))
BACK = curve(chin(FOOT, 0.14) + [(0.10, 0.04), (0.16, -0.08), (0.25, -0.17), (0.33, -0.25), (0.45, -0.33), (0.55, -0.385), (0.65, -0.40)] + dome(TOP_F, -0.395))
WIDE = curve(chin(0.0, 0.142) + [(0.10, 0.183), (0.15, 0.215), (0.25, 0.25), (0.35, 0.272), (0.45, 0.288), (0.60, 0.294)] + dome(0.0, 0.296))

fr, ba, wi = FRONT(z), BACK(z), WIDE(z)
ce = (fr + ba) / 2
ROUND = 2.7     # how flat the front is across: a mask's, not a ball's
rf = ((x / np.maximum(wi, 1e-3)) ** ROUND + (np.maximum(f - ce, 0.0) / np.maximum(fr - ce, 1e-3)) ** ROUND) ** (1.0 / ROUND)
rb = np.sqrt((x / np.maximum(wi, 1e-3)) ** 2 + (np.minimum(f - ce, 0.0) / np.maximum(ce - ba, 1e-3)) ** 2)
d = (np.where(f >= ce, rf, rb) - 1.0) * 0.3
d = np.maximum(d, -z)
d = np.maximum(d, z - 1.0)

# ---------------------------------------------------------------- The relief: added to the front, in head heights

front = smooth(0.08, 0.26, f)

# The nose: from the brow, one long plane, a narrow ridge; a wedge under it so it grows from the cheeks.
NF = curve([(0.335, 0.0), (0.345, 0.07), (0.365, 0.088), (0.40, 0.078), (0.45, 0.056), (0.52, 0.026), (0.58, 0.006), (0.62, 0.0)])
NW = curve([(0.335, 0.05), (0.36, 0.04), (0.40, 0.029), (0.50, 0.025), (0.58, 0.03), (0.62, 0.04)])
soft_x = np.sqrt(x * x + 0.003 ** 2) - 0.003
relief = NF(z) * np.clip(1.0 - soft_x / (NW(z) * 1.6), 0.0, 1.0)
relief = relief + 0.42 * NF(z) * smooth(0.352, 0.4, z) * np.exp(-(x / (NW(z) * 2.6)) ** 2.0)
# Its wings, and the nostrils under them.
relief = relief + 0.028 * bump(x, z, 0.05, 0.348, 0.028, 0.021)
relief = relief - 0.03 * bump(x, z, 0.026, 0.333, 0.014, 0.007)
# The brow: a hard edge above the eyes, one line with the nose's root.
bz = 0.597 + 0.03 * np.sin(np.clip(x / 0.25, 0.0, 1.0) * pi * 0.8)
under = np.where(z < bz, 0.016, 0.055)
relief = relief + (0.012 + 0.024 * smooth(0.0, 0.1, x)) * (1.0 - smooth(0.2, 0.285, x)) * np.exp(-((z - bz) / under) ** 2)
# The sockets: deep, so the eyes sit in shadow.
relief = relief - 0.075 * bump(x, z, 0.128, 0.527, 0.082, 0.046, 2.4, 2.2)
# Cheekbones high and hard, the hollow under them; a long plane from the nose's wing to the jaw.
slant = z - 0.3 * (x - 0.19)      # rising outward: level, they read as a shelf across the face
relief = relief + 0.026 * bump(x, slant, 0.19, 0.43, 0.085, 0.04)
relief = relief - 0.03 * bump(x, z + 0.25 * (x - 0.21), 0.215, 0.29, 0.065, 0.085)
# Two hard edges: under the cheekbone, and from the nose's wing to the mouth's corner, so the muzzle stands proud.
ridge = 0.405 + 0.3 * (x - 0.19)
relief = relief - 0.016 * smooth(0.0, 0.02, ridge - z) * smooth(0.075, 0.12, x) * (1.0 - smooth(0.2, 0.33, ridge - z)) * (1.0 - smooth(0.22, 0.27, x))
muzzle = (x - 0.055) * 0.864 + (z - 0.345) * 0.504
relief = relief - 0.016 * smooth(-0.002, 0.012, muzzle) * (1.0 - smooth(0.33, 0.4, z)) * (1.0 - smooth(0.16, 0.26, x)) * smooth(0.14, 0.2, z)
# Over the lip, the groove down its middle.
relief = relief + 0.012 * bump(x, z, 0.0, 0.3, 0.06, 0.028)
relief = relief - 0.005 * np.exp(-(x / 0.009) ** 2) * bump(x * 0.0, z, 0.0, 0.3, 1.0, 0.022)
# The lips: wide, thin, shut, the corners a little down.
def line_at(a):
    return 0.25 - 0.013 * (a / 0.11) ** 2 + 0.003 * np.exp(-(a / 0.018) ** 2)


line = line_at(x)
relief = relief + 0.026 * np.exp(-(x / 0.098) ** 4) * np.exp(-((z - line - 0.016) / 0.015) ** 4)
relief = relief + 0.03 * np.exp(-(x / 0.078) ** 4) * np.exp(-((z - line + 0.02) / 0.02) ** 4)
relief = relief - 0.014 * np.exp(-((z - line) / 0.0032) ** 2) * np.exp(-(x / 0.118) ** 6)
# The dip under the lip, the chin square and forward.
relief = relief - 0.016 * bump(x, z, 0.0, 0.178, 0.065, 0.016)
relief = relief + 0.018 * bump(x, z, 0.0, 0.085, 0.1, 0.05, 3.0, 2.0)
# The forehead's two faint planes, meeting in a line down its middle.
relief = relief + 0.006 * np.exp(-(x / 0.05) ** 2) * bump(x * 0.0, z, 0.0, 0.76, 1.0, 0.12)

d = d - relief * front

# ---------------------------------------------------------------- The planes: a chisel's, so the light breaks on edges and doesn't slide over a doll's cheek

def cap(a, bx, cz, x0, z0, k=0.008):
    """Takes off everything in front of the plane f = a + bx (x - x0) + cz (z - z0)."""
    global d
    d = smax(d, f - (a + bx * (x - x0) + cz * (z - z0)), k)


BEHIND = 1.35           # how far round the head the face's plates reach, in radians from the front
CORNER = 0.33           # where the mouth's line leaves the lips and runs up the cheek
CHEEK_Z0 = 0.25 - 0.013 * (0.118 / 0.11) ** 2
th = np.arctan2(x, f - 0.02)
line_j = np.where(th < CORNER, line, CHEEK_Z0 + (th - CORNER) * 0.17)

cap(0.38, -1.5, 0.1, 0.16, 0.42)        # the mask's front turns to its side
# The jaw is its own plate, so its planes stop at its edge.
d = np.where(z < line_j, smax(d, f - (0.375 - 1.4 * (x - 0.1) + 0.25 * (z - 0.2)), 0.008), d)
d = gaussian_filter(d, 1.0, mode="mirror")

# ---------------------------------------------------------------- The eyes: lids round a ball, in the socket

EYE_X, EYE_F, EYE_Z, EYE_R = 0.128, 0.25, 0.525, 0.068
u = np.clip((x - (EYE_X - 0.07)) / 0.14, 0.0, 1.0)
arc = np.clip(np.sin(pi * u ** 0.92), 0.0, 1.0) ** 0.72
upper = EYE_Z + 0.0 + 0.017 * arc + 0.016 * (u - 0.5)
lower = EYE_Z - 0.005 - 0.012 * arc + 0.016 * (u - 0.5)
between = np.abs(z - (upper + lower) / 2) - (upper - lower) / 2      # < 0 between the lids
along = np.abs(x - EYE_X) - 0.07
ball = np.sqrt((x - EYE_X) ** 2 + (f - EYE_F) ** 2 + (z - EYE_Z) ** 2)

# The lids grow out of the socket's floor; the upper one is heavier.
lids = ball - (EYE_R + 0.011 + 0.008 * smooth(EYE_Z, EYE_Z + 0.035, z))
d = smin(d, lids, 0.01)
opening = np.maximum(np.maximum(between, along), EYE_F + 0.012 - f)
d = smax(d, -opening, 0.004)
d = np.maximum(d, -(ball - (EYE_R + 0.002)))

# ---------------------------------------------------------------- The plates: one surface for each part that moves, cut clean; the joints get a gold moulding in the kit

jaw = np.maximum(z - line_j, th - BEHIND)
NOSE_W = curve([(0.32, 0.075), (0.40, 0.062), (0.50, 0.05), (0.60, 0.05)])
WING = 0.27


def brow_low_at(a):
    return 0.572 + 0.03 * np.sin(np.clip(a / 0.25, 0.0, 1.0) * pi * 0.8)


def brow_high_at(a):
    # A wing: high at the nose's root, coming to a point at the temple, a small peak in its middle.
    return brow_low_at(a) + 0.09 * np.clip(1.0 - (a / WING) ** 1.6, 0.0, 1.0) + 0.03 * np.exp(-(a / 0.028) ** 1.3)


brow_low, brow_high = brow_low_at(x), brow_high_at(x)
NOSE_FOOT = 0.332
nose_plate = np.maximum(np.maximum(np.maximum(x - NOSE_W(z), z - brow_low), NOSE_FOOT - z), 0.12 - f)
brow_plate = np.maximum(np.maximum(np.maximum(z - brow_high, brow_low - z), x - WING), 0.12 - f)
tee = np.minimum(nose_plate, brow_plate)
cheek = np.maximum(np.maximum(np.maximum(z - brow_low - 0.008, th - BEHIND), -jaw), -tee)

base = d.copy()     # the mouldings lie on this
d = d - 0.003 * smooth(0.0, 0.002, -tee)     # the T stands a little proud

GAP = 0.001
parts = {"Jaw": jaw, "Wing": brow_plate, "Nose": nose_plate, "Cheeks": cheek, "Shell": -np.minimum(np.minimum(jaw, tee), cheek)}
result = {}
origin = np.array([-xs[-1], fs[0], zs[0]], dtype=np.float32)
d_full = np.concatenate([d[:0:-1], d], axis=0)
for name, region in parts.items():
    half = np.maximum(d, region + GAP)
    field = np.concatenate([half[:0:-1], half], axis=0)
    verts, faces, _, _ = measure.marching_cubes(field, 0.0, spacing=(V, V, V))
    deep = map_coordinates(d_full, verts[faces].mean(axis=1).T / V, order=1)
    # 0 the painted face, 2 the dark inside that shows when a plate moves.
    mats = np.zeros(len(faces), dtype=np.int8)
    mats[deep < -0.003] = 2
    result[name + "_v"] = (verts + origin).astype(np.float32)
    result[name + "_f"] = faces.astype(np.int32)
    result[name + "_m"] = mats
    print(name, "verts", len(verts), "faces", len(faces), "inside", int((mats == 2).sum()))

# ---------------------------------------------------------------- The joints' lines on the surface


def sample(p):
    idx = np.stack([np.abs(p[..., 0]) / V, (p[..., 1] - fs[0]) / V, (p[..., 2] - zs[0]) / V])
    return map_coordinates(base, idx.reshape(3, -1), order=1, mode="nearest").reshape(p.shape[:-1])


def surface(o, u):
    """Where the rays o + t u first meet the surface; those that miss are dropped."""
    ts = np.arange(0.0, 0.8, V * 0.5, dtype=np.float32)
    vals = sample(o[:, None, :] + ts[None, :, None] * u[:, None, :])
    inside = vals < 0
    first = inside.argmax(axis=1)
    keep = inside.any(axis=1) & (first > 0)
    n = np.arange(len(o))
    a, b = vals[n, first - 1], vals[n, first]
    t = ts[first - 1] + V * 0.5 * a / np.maximum(a - b, 1e-6)
    return (o + u * t[:, None])[keep]


def from_front(px, pz):
    px, pz = np.asarray(px, dtype=np.float32), np.asarray(pz, dtype=np.float32)
    return surface(np.stack([px, np.full_like(px, 0.6), pz], axis=1), np.tile(np.array([0.0, -1.0, 0.0], dtype=np.float32), (len(px), 1)))


def from_round(pth, pz):
    pth, pz = np.asarray(pth, dtype=np.float32), np.asarray(pz, dtype=np.float32)
    o = np.stack([np.sin(pth) * 0.62, 0.02 + np.cos(pth) * 0.62, pz], axis=1)
    return surface(o, np.stack([-np.sin(pth), -np.cos(pth), np.zeros_like(pth)], axis=1))


def angle_of(p):
    return float(np.arctan2(p[0], p[1] - 0.02))


def steady(p):
    q = p.copy()
    q[1:-1] = (p[:-2] + 2 * p[1:-1] + p[2:]) / 4
    return q


lines, line_plates, line_lifts = [], [], []


def add(p, plate, centred=False, rounds=2, lift=0.0):
    """A line on the head's left, mirrored, carried by that plate; centred ones start at the middle and join their mirror there."""
    for _ in range(rounds):
        p = steady(p)
    flip = p * np.array([-1.0, 1.0, 1.0], dtype=np.float32)
    if centred:
        lines.append(np.concatenate([flip[:0:-1], p]))
        line_plates.append(plate)
        line_lifts.append(lift)
    else:
        lines.extend([p, flip])
        line_plates.extend([plate, plate])
        line_lifts.extend([lift, lift])


# The mouth, along the lips and on up the cheek to the joint behind.
ax = np.linspace(0.0, 0.118, 40)
mouth = from_front(ax, line_at(ax))
ath = np.linspace(angle_of(mouth[-1]), BEHIND, 34)[1:]
add(np.concatenate([mouth, from_round(ath, CHEEK_Z0 + (ath - CORNER) * 0.17)]), "Cheeks", centred=True)
# The joints running up the head to the crown.
az = np.linspace(0.02, 0.975, 100)
add(from_round(np.full_like(az, BEHIND), az), "Shell")
add(from_round(np.full_like(az, 2.25), az), "Shell")
for rib in (0.62, 0.92):
    r = from_round(np.full_like(az, rib), az)
    add(r[r[:, 2] > brow_high_at(np.abs(r[:, 0])) + 0.002], "Shell")
# The T: its nose's sides, under the brow to the temple and on round to the joint, over the brow.
root = float(NOSE_W(np.array([0.575]))[0])
az = np.linspace(NOSE_FOOT, float(brow_low_at(root)), 40)
add(from_front(NOSE_W(az), az), "Nose")
ax = np.linspace(0.0, root, 14)
add(from_front(ax, brow_low_at(ax)), "Nose", centred=True)
ax = np.linspace(0.0, float(NOSE_W(np.array([NOSE_FOOT]))[0]), 18)
foot = from_front(ax, np.full_like(ax, NOSE_FOOT))
foot[:, 1] = np.polyval(np.polyfit(foot[:, 0] ** 2, foot[:, 1], 1), foot[:, 0] ** 2)
add(foot, "Nose", centred=True)
ax = np.linspace(root, WING, 50)
under = from_front(ax, brow_low_at(ax))
ath = np.linspace(angle_of(under[-1]), BEHIND, 22)[1:]
add(np.concatenate([under, from_round(ath, np.full_like(ath, float(brow_low_at(WING))))]), "Wing")
ax = np.linspace(0.0, WING, 90)
add(from_front(ax, brow_high_at(ax)), "Wing", centred=True)
# Two more over the wing, following its edges: sheets laid one on another.
for t in (0.36, 0.68):
    ax = np.linspace(0.0, WING * 0.77, 64)
    add(from_front(ax, brow_low_at(ax) + t * (brow_high_at(ax) - brow_low_at(ax))), "Wing", centred=True, lift=0.003)
# Over the forehead a pointed arch, the city's own, one inside the other.
for half_w, z0, z1 in ((0.088, 0.66, 0.93), (0.052, 0.66, 0.86)):
    at = np.linspace(1.0, 0.0, 56)
    ax, az = half_w * np.cos(at * pi / 2) ** 0.75, z0 + (z1 - z0) * at
    keep = az > brow_high_at(ax) + 0.002
    add(from_front(ax[keep], az[keep]), "Shell", centred=True)

e = V * 1.5
for i, p in enumerate(lines):
    g = np.stack([sample(p + np.eye(3, dtype=np.float32)[k] * e) - sample(p - np.eye(3, dtype=np.float32)[k] * e) for k in range(3)], axis=1)
    n_ = g / np.maximum(np.linalg.norm(g, axis=1, keepdims=True), 1e-6)
    result[f"line{i}_p"] = (p + n_ * line_lifts[i]).astype(np.float32)
    result[f"line{i}_n"] = n_.astype(np.float32)
print("lines", len(lines), "points", sum(len(p) for p in lines))
result["line_plates"] = np.array(line_plates)
hinge = from_round(np.array([BEHIND]), np.array([CHEEK_Z0 + (BEHIND - CORNER) * 0.17]))
g = np.stack([sample(hinge + np.eye(3, dtype=np.float32)[k] * e) - sample(hinge - np.eye(3, dtype=np.float32)[k] * e) for k in range(3)], axis=1)
result["hinge_p"] = hinge[0].astype(np.float32)
result["hinge_n"] = (g[0] / np.linalg.norm(g[0])).astype(np.float32)
print("hinge", hinge[0])
np.savez_compressed(out, eye=np.array([EYE_X, EYE_F, EYE_Z, EYE_R]), **result)
