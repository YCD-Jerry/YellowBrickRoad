"""SM_SilverShoe, stage 1: the shoe's shape as one closed solid built from signed distance fields (mm, Blender axes: toe to -y,
her left shoe so the big-toe side is -x, ground at z 0), meshed with OpenVDB. Shape and size follow the silver shoes on
Dorothy's model (SK_Dorothy, dorothy14_oz): round toe, low heel, a band across the instep in front of the opening.
blender -b --factory-startup --python shoe_sdf.py -- <out dir>
Writes <out>/high.blend (object ShoeHigh, metres) and <out>/fields.npz (what stage 2 needs to tell the parts apart)."""
import math
import os
import sys
import time

import bpy
import numpy as np
import openvdb as vdb

out = sys.argv[sys.argv.index("--") + 1]
os.makedirs(out, exist_ok=True)
t0 = time.time()
V = 0.3                                   # voxel, mm
X0, X1, Y0, Y1, Z0, Z1 = -56.0, 56.0, -128.0, 128.0, -3.0, 100.0
nx, ny, nz = (int(round((b - a) / V)) + 1 for a, b in ((X0, X1), (Y0, Y1), (Z0, Z1)))
xs, ys, zs = (a + V * np.arange(n) for a, n in ((X0, nx), (Y0, ny), (Z0, nz)))
print("grid", nx, ny, nz)


def smoothstep(e0, e1, x):
    t = np.clip((x - e0) / (e1 - e0), 0.0, 1.0)
    return t * t * (3 - 2 * t)


def smootherstep(e0, e1, x):
    """C2 ramp: its kinks would show in the silver (a ramp's edge drew lines on the toe, 2026-11-06)."""
    t = np.clip((x - e0) / (e1 - e0), 0.0, 1.0)
    return t * t * t * (t * (6 * t - 15) + 10)


def smin(a, b, k):
    h = np.maximum(k - np.abs(a - b), 0.0) / k
    return np.minimum(a, b) - h * h * k * 0.25


def smax(a, b, k):
    return -smin(-a, -b, k)


def pchip(xk, yk, x):
    """Monotone cubic through (xk, yk), flat beyond the ends."""
    xk, yk = np.asarray(xk, float), np.asarray(yk, float)
    h = np.diff(xk)
    d = np.diff(yk) / h
    m = np.zeros_like(yk)
    for i in range(1, len(yk) - 1):
        if d[i - 1] * d[i] > 0:
            w1, w2 = 2 * h[i] + h[i - 1], h[i] + 2 * h[i - 1]
            m[i] = (w1 + w2) / (w1 / d[i - 1] + w2 / d[i])
    x = np.clip(x, xk[0], xk[-1])
    i = np.clip(np.searchsorted(xk, x) - 1, 0, len(h) - 1)
    t = (x - xk[i]) / h[i]
    h00, h10, h01, h11 = 2 * t ** 3 - 3 * t ** 2 + 1, t ** 3 - 2 * t ** 2 + t, -2 * t ** 3 + 3 * t ** 2, t ** 3 - t ** 2
    return h00 * yk[i] + h10 * h[i] * m[i] + h01 * yk[i + 1] + h11 * h[i] * m[i + 1]


def cspline(xk, yk, x):
    """Natural cubic spline through (xk, yk), flat beyond the ends: C2, so the silver shows no line at the knots (a monotone
    cubic's curvature jumps there, and drew lines across the toe, 2026-11-06)."""
    xk, yk = np.asarray(xk, float), np.asarray(yk, float)
    n = len(xk)
    h = np.diff(xk)
    A = np.zeros((n, n))
    r = np.zeros(n)
    A[0, 0] = A[-1, -1] = 1
    for i in range(1, n - 1):
        A[i, i - 1], A[i, i], A[i, i + 1] = h[i - 1], 2 * (h[i - 1] + h[i]), h[i]
        r[i] = 6 * ((yk[i + 1] - yk[i]) / h[i] - (yk[i] - yk[i - 1]) / h[i - 1])
    M = np.linalg.solve(A, r)
    x = np.clip(x, xk[0], xk[-1])
    i = np.clip(np.searchsorted(xk, x) - 1, 0, n - 2)
    t0, t1 = xk[i + 1] - x, x - xk[i]
    return (M[i] * t0 ** 3 + M[i + 1] * t1 ** 3) / (6 * h[i]) + (yk[i] / h[i] - M[i] * h[i] / 6) * t0 + (yk[i + 1] / h[i] - M[i + 1] * h[i] / 6) * t1


# ---- The sole's outline (outer edge), a girl's left shoe 240 mm long, 91 mm across the ball. ----
CTRL = [(-6, -120), (-26, -114), (-38, -100), (-44, -80), (-45, -55), (-41, -30), (-35, -5), (-33, 20), (-34, 50), (-32, 80),
        (-24, 104), (-11, 118), (2, 120), (15, 117), (26, 105), (32, 84), (34, 55), (36, 25), (38, 0), (42, -25), (46, -50),
        (44, -74), (36, -97), (24, -111), (10, -118)]


def catmull_closed(pts, per=40):
    p = np.array(pts, float)
    n = len(p)
    res = []
    for i in range(n):
        p0, p1, p2, p3 = p[(i - 1) % n], p[i], p[(i + 1) % n], p[(i + 2) % n]
        t01 = np.linalg.norm(p1 - p0) ** 0.5
        t12 = np.linalg.norm(p2 - p1) ** 0.5
        t23 = np.linalg.norm(p3 - p2) ** 0.5
        m1 = (p2 - p1 + t12 * ((p1 - p0) / t01 - (p2 - p0) / (t01 + t12)))
        m2 = (p2 - p1 + t12 * ((p3 - p2) / t23 - (p3 - p1) / (t12 + t23)))
        for t in np.linspace(0, 1, per, endpoint=False):
            a = 2 * t ** 3 - 3 * t ** 2 + 1
            b = t ** 3 - 2 * t ** 2 + t
            c = -2 * t ** 3 + 3 * t ** 2
            d = t ** 3 - t ** 2
            res.append(a * p1 + b * m1 + c * p2 + d * m2)
    return np.array(res)


poly = catmull_closed([(x, 1.025 * y) for x, y in CTRL])          # 246 mm long, as her shoe
# Resample by arc length.
seg = np.linalg.norm(np.diff(np.vstack([poly, poly[:1]]), axis=0), axis=1)
s = np.concatenate([[0], np.cumsum(seg)])
u = np.linspace(0, s[-1], 720, endpoint=False)
closed = np.vstack([poly, poly[:1]])
poly = np.stack([np.interp(u, s, closed[:, 0]), np.interp(u, s, closed[:, 1])], axis=1)
print("outline length", round(poly[:, 1].max() - poly[:, 1].min(), 2), "width", round(poly[:, 0].max() - poly[:, 0].min(), 2))


def sdf_polygon(px, py, P):
    """Signed distance (negative inside) from points to the closed polygon P."""
    A = P
    B = np.roll(P, -1, axis=0)
    best = np.full(px.shape, np.inf)
    inside = np.zeros(px.shape, bool)
    for a, b in zip(A, B):
        ex, ey = b[0] - a[0], b[1] - a[1]
        wx, wy = px - a[0], py - a[1]
        t = np.clip((wx * ex + wy * ey) / (ex * ex + ey * ey), 0, 1)
        dx, dy = wx - ex * t, wy - ey * t
        best = np.minimum(best, dx * dx + dy * dy)
        cond = ((a[1] > py) != (b[1] > py)) & (px < (b[0] - a[0]) * (py - a[1]) / (b[1] - a[1] + 1e-12) + a[0])
        inside ^= cond
    return np.where(inside, -1, 1) * np.sqrt(best)


GX, GY = np.meshgrid(xs, ys, indexing="ij")
D2 = np.empty(GX.shape, np.float32)
for i0 in range(0, nx, 64):
    D2[i0:i0 + 64] = sdf_polygon(GX[i0:i0 + 64], GY[i0:i0 + 64], poly)
print("2d sdf", round(time.time() - t0, 1), "s")
INSET = 3.0                               # the last (the foot inside) sits this far inside the sole's edge
DL2 = D2 + INSET
# The last's half width and centre at each y.
c_y = np.zeros(ny)
w_y = np.zeros(ny)
for j in range(ny):
    row = DL2[:, j]
    ins = np.nonzero(row < 0)[0]
    if len(ins) == 0:
        continue
    i0, i1 = ins[0], ins[-1]
    xa = xs[i0 - 1] + V * row[i0 - 1] / (row[i0 - 1] - row[i0])
    xb = xs[i1] + V * row[i1] / (row[i1] - row[i1 + 1])
    c_y[j], w_y[j] = (xa + xb) / 2, (xb - xa) / 2
has = w_y > 0
# Row by row the half width changes fast near the round ends, and its kinks between rows showed as ripples on the heel
# (2026-11-06). So keep q = w^2 / ((y - toe end)(heel end - y)), which varies slowly, smooth it, and get w back from it.
y_tl, y_hl = poly[:, 1].min() + INSET, poly[:, 1].max() - INSET
span_y = (ys - y_tl) * (y_hl - ys)
ok = has & (ys > y_tl + 1.5) & (ys < y_hl - 1.5)
q_y = np.interp(ys, ys[ok], (w_y[ok] ** 2) / span_y[ok])
k = np.ones(21) / 21
q_y = np.convolve(np.pad(q_y, 10, mode="edge"), k, mode="valid")
c_y = np.convolve(np.pad(np.interp(ys, ys[ok], c_y[ok]), 10, mode="edge"), k, mode="valid")
w_y = np.sqrt(q_y * np.clip(span_y, 0, None))
has = w_y > 0
print("last from y", round(y_tl, 2), "to", round(y_hl, 2), "widest", round(2 * w_y.max(), 2))


def half_width(yq):
    return np.sqrt(np.interp(yq, ys, q_y) * np.clip((yq - y_tl) * (y_hl - yq), 0, None))

# ---- Heights along the shoe (mm). ----
TS = 5.5                                  # sole thickness
b_y = np.where(ys < -80, 7.0 * ((-80 - ys) / 43.0) ** 3, 0.0) + 16.0 * smootherstep(-36, 31, ys)   # sole bottom: toe spring, shank, heel seat
zb_y = b_y + TS                           # the last's bottom = the insole
# Her upper bulges past the sole a little above it (97.5 mm across at 15 mm up, the sole 91): the last widens by this much
# from the insole to 10 mm above it, less at the heel.
B_y = 5.0 - 2.0 * smoothstep(10, 80, ys)
R_E = 16.0
y_e = y_tl + R_E
E = np.clip(1 - np.clip((y_e - ys) / R_E, 0, 1) ** 3, 0, 1) ** (1 / 3)      # curvature 0 where it meets the rest
E[ys >= y_e] = 1.0
# Lower behind the throat than a real foot, so the quarters curve in towards the topline and cup the heel.
# Heights measured off her shoe's side view: toe box 39 mm 11 mm from the tip, 43 at 21, 45 at 43, the band 59 at the throat.
H_y = cspline([-130, -112, -100, -80, -60, -45, -35, -20, 0, 20, 45, 80, 130], [30, 32, 34.5, 38, 40.5, 46, 51, 56, 60, 65, 70, 88, 104], ys) * E
H_y[~has] = 0
# The topline: the height the upper is cut at, along y, and a ramp in front of the throat so the vamp is kept.
Tq_y = cspline([-55, -30, -5, 17, 38, 60, 81, 103, 126], [48, 48, 48, 50.5, 54, 60, 67.5, 76, 80], ys)
Ttop_y = Tq_y + 80.0 * smoothstep(-33, -51, ys)
gnorm_y = np.sqrt(1 + np.gradient(Ttop_y, V) ** 2)
P_LAT, Q_UP = 2.2, 2.0


def row_interp(arr, yq):
    f = np.clip((yq - Y0) / V, 0, ny - 1.001)
    i = f.astype(np.int64)
    t = f - i
    return arr[i] * (1 - t) + arr[i + 1] * t


def last_G(j0, j1):
    """The last as an implicit (negative inside), rows j0..j1. Beyond its ends the outline's own 2D distance, so the end walls
    fall between voxels like everything else (a cut-off there snapped them to voxel rows: arcs on the heel, 2026-11-06)."""
    X = xs[:, None, None]
    Z = zs[None, None, :]
    Yr = ys[j0:j1][None, :, None]
    zb = zb_y[j0:j1][None, :, None]
    ye = Yr + 0 * Z
    c = row_interp(c_y, ye)
    wr = half_width(ye)
    Hr = row_interp(H_y, ye)
    Bb = row_interp(B_y, ye) * smootherstep(0.0, 25.0, wr)
    w = np.maximum(wr + Bb * smootherstep(-2.0, 14.0, Z - zb), 1e-3)
    H = np.maximum(Hr, 1e-3)
    s_ = np.abs(X - c) / w
    u_ = np.maximum(Z - zb, 0) / H
    L = np.maximum(2 * w * H / (w + H), 1e-3)          # smooth (a min() kinked where w = H and beaded the toe)
    G2 = ((s_ ** P_LAT + u_ ** Q_UP) ** (1 / Q_UP) - 1) * L
    G = np.maximum(zb - Z, G2)
    G = np.maximum(G, Z - (Z1 - 4))
    G = np.where((wr > 0.05) & (Hr > 0.05), G, np.maximum(DL2[:, j0:j1][:, :, None], 0.05) + 0 * Z)
    return G.astype(np.float32)


SLAB = 40
BG = 4.0                                  # narrow band, voxels
gG = vdb.FloatGrid(BG)
for j0 in range(0, ny, SLAB):
    j1 = min(ny, j0 + SLAB)
    G = np.clip(last_G(j0, j1) / V, -BG, BG)          # interior stays active (-BG): the implicit is no distance near the ends
    gG.copyFromArray(np.ascontiguousarray(G), ijk=(0, j0, 0), tolerance=1e-4)
pts, quads = gG.convertToQuads(0.0)
print("last mesh", pts.shape, quads.shape, round(time.time() - t0, 1), "s")
e_ = np.sort(np.concatenate([quads[:, [0, 1]], quads[:, [1, 2]], quads[:, [2, 3]], quads[:, [3, 0]]]), axis=1)
print("last mesh open edges", int((np.unique(e_, axis=0, return_counts=True)[1] == 1).sum()))
gD = vdb.FloatGrid.createLevelSetFromPolygons(pts.astype(np.float32), quads=quads.astype(np.uint32), halfWidth=14.0)
print("last level set", round(time.time() - t0, 1), "s")

# ---- The parts. ----
THK = 1.3                                 # upper leather
ST_Y0, ST_HALF, ST_LEAN = -42.0, 5.5, 0.25   # the band across the instep: centre, half width, lean
st_n = np.array([0.0, 1.0, ST_LEAN]) / math.hypot(1.0, ST_LEAN)
st_d = st_n @ np.array([0.0, ST_Y0, 45.0])


def fields(j0, j1):
    X = xs[:, None, None]
    Y = ys[j0:j1][None, :, None]
    Z = zs[None, None, :]
    D = np.empty((nx, j1 - j0, nz), np.float32)
    gD.copyToArray(D, ijk=(0, j0, 0))
    D = D * V
    d2 = D2[:, j0:j1][:, :, None]
    b = b_y[j0:j1][None, :, None]
    zb = zb_y[j0:j1][None, :, None]
    C = (Z - Ttop_y[j0:j1][None, :, None]) / gnorm_y[j0:j1][None, :, None]     # > 0 above the topline
    thick = THK + 0.9 * np.exp(-(C / 1.6) ** 2)                                # a rolled collar edge
    upper = np.maximum(-D, D - thick)
    upper = smax(upper, C, 1.1)
    # Sole: a slab following b(y), rounded edges.
    r = 0.9
    w1 = d2 + r
    w2 = np.abs(Z - (b + TS / 2)) - TS / 2 + r
    sole = np.sqrt(np.maximum(w1, 0) ** 2 + np.maximum(w2, 0) ** 2) + np.minimum(np.maximum(w1, w2), 0) - r
    # Heel block: inset from the sole's edge, a little narrower at the ground, concave breast.
    dh = d2 + 0.7 + 1.5 * np.clip(1 - Z / 16.0, 0, 1)
    yb = 32.0 - 3.5 * (X / 34.0) ** 2
    heel = smax(dh, yb - Y, 1.6)
    heel = smax(heel, -Z, 0.8)
    heel = np.maximum(heel, Z - (b + 1.0))
    # The band across the instep, on the upper.
    band = np.abs(st_n[1] * Y + st_n[2] * Z - st_d) - ST_HALF
    strap = smax(band, np.maximum(1.0 - D, D - (THK + 1.1)), 0.5)
    strap = smax(strap, 24.0 - Z, 1.2)
    strap = smax(strap, C, 0.6)
    F = smin(upper, sole, 0.6)
    F = smin(F, heel, 0.5)
    F = smin(F, strap, 0.35)
    return F, D, C


gF = vdb.FloatGrid(BG)
Dlow = []                                  # the last's distance on a 0.6 mm grid, for stage 2
for j0 in range(0, ny, SLAB):
    j1 = min(ny, j0 + SLAB)
    F, D, C = fields(j0, j1)
    Fv = np.clip(F / V, -BG, BG).astype(np.float32)
    gF.copyFromArray(np.ascontiguousarray(Fv), ijk=(0, j0, 0), tolerance=1e-4)
    Dlow.append(D[::2, (-j0) % 2::2, ::2].astype(np.float16))
pts, quads = gF.convertToQuads(0.0)
print("shoe mesh", pts.shape, quads.shape, round(time.time() - t0, 1), "s")
P = np.empty_like(pts)
P[:, 0] = X0 + V * pts[:, 0]
P[:, 1] = Y0 + V * pts[:, 1]
P[:, 2] = Z0 + V * pts[:, 2]
# Taubin smoothing (no shrinking): the mesher leaves faint terraces where a nearly flat surface crosses its grid, and the
# silver showed them as lines across the toe at exact grid heights (z 42.9 and 45.3, 2026-11-07). Six rounds take out
# ripples of hundredths of a millimetre and leave anything over a millimetre (the rims, the band) as it is.
ed = np.concatenate([quads[:, [0, 1]], quads[:, [1, 2]], quads[:, [2, 3]], quads[:, [3, 0]]]).astype(np.int64)
ed = np.unique(np.sort(ed, axis=1), axis=0)
deg = np.bincount(ed.ravel(), minlength=len(P)).astype(np.float64)
Pd = P.astype(np.float64)
for _ in range(6):
    for lam in (0.5, -0.53):
        acc = np.stack([np.bincount(ed[:, 0], weights=Pd[ed[:, 1], i], minlength=len(Pd)) + np.bincount(ed[:, 1], weights=Pd[ed[:, 0], i], minlength=len(Pd))
                        for i in range(3)], 1)
        Pd += lam * (acc / np.maximum(deg, 1)[:, None] - Pd)
print("smoothed; largest move mm", round(float(np.abs(Pd - P).max()), 4), round(time.time() - t0, 1), "s")
P = Pd.astype(np.float32)
P /= 1000.0
me = bpy.data.meshes.new("ShoeHigh")
me.vertices.add(len(P))
me.vertices.foreach_set("co", P.ravel())
me.loops.add(quads.size)
me.loops.foreach_set("vertex_index", quads[:, ::-1].astype(np.int32).ravel())
me.polygons.add(len(quads))
me.polygons.foreach_set("loop_start", np.arange(0, quads.size, 4, dtype=np.int32))
me.update(calc_edges=True)
me.validate()
ob = bpy.data.objects.new("ShoeHigh", me)
bpy.context.scene.collection.objects.link(ob)
me.shade_smooth()
# Outward normals: the signed volume must be positive.
a, b_, c_, d_ = (P[quads[:, ::-1][:, i]] for i in range(4))
vol = (np.einsum("ij,ij->i", a, np.cross(b_, c_)) + np.einsum("ij,ij->i", a, np.cross(c_, d_))).sum() / 6
print("signed volume cm3", round(vol * 1e6, 2))
if vol < 0:
    me.flip_normals()
print("bounds mm x", round(P[:, 0].min() * 1000, 2), round(P[:, 0].max() * 1000, 2), "y", round(P[:, 1].min() * 1000, 2), round(P[:, 1].max() * 1000, 2),
      "z", round(P[:, 2].min() * 1000, 2), round(P[:, 2].max() * 1000, 2))
Dl = np.concatenate(Dlow, axis=1)
np.savez_compressed(os.path.join(out, "fields.npz"), D=Dl, D2=D2, gx0=X0, gy0=Y0, gstep=V, B_y=B_y, x0=X0, y0=Y0, z0=Z0, step=2 * V, poly=poly, ys=ys, b_y=b_y, zb_y=zb_y,
                    Ttop_y=Ttop_y, gnorm_y=gnorm_y, c_y=c_y, w_y=w_y, H_y=H_y, st=np.array([ST_Y0, ST_HALF, ST_LEAN]), thk=THK, ts=TS)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out, "high.blend"))
print("saved", round(time.time() - t0, 1), "s")
