"""SM_SilverShoe, stage 3: the textures, painted from where each texel sits on the shoe (stage 2's position and normal maps),
so nothing breaks at UV seams. Parts are told apart with stage 1's distance fields. Writes, for URP Lit:
T_SilverShoe_BaseColor.png (sRGB), T_SilverShoe_MetallicSmoothness.png (R metallic, A smoothness), T_SilverShoe_Normal.png
(tangent space, OpenGL: the high mesh's normals with the stitches, seams and grain on top). Works in chunks (little memory).
python shoe_tex.py <s1 dir> <s2 dir> <out dir>"""
import math
import os
import sys
import time

import numpy as np
from PIL import Image

s1, s2, out = sys.argv[1:4]
os.makedirs(out, exist_ok=True)
t0 = time.time()
F = np.load(os.path.join(s1, "fields.npz"))
P = np.load(os.path.join(s2, "position.npy"))
P *= 1000.0                                                     # mm, rows from the bottom (Blender's order)
NO = np.load(os.path.join(s2, "normal_os.npy"))
cover = np.load(os.path.join(s2, "cover.npy"))
RES = P.shape[0]
valid = np.abs(P).sum(-1) > 1e-6
print("texels", RES, "valid", round(float(valid.mean()), 3), "covered", round(float(cover.mean()), 3))


def load_png(name):
    im = np.asarray(Image.open(os.path.join(s2, name)).convert("RGB"))
    return im[::-1]                                              # to Blender's row order


GEO_N8 = load_png("geo_normal.png")
AO8 = load_png("ao.png")[..., 0]

# ---- Stage 1's fields at points ----
Dg = F["D"].astype(np.float32)
x0, y0, z0, st = (float(F[k]) for k in ("x0", "y0", "z0", "step"))
D2g = F["D2"]
gx0, gy0, gst = float(F["gx0"]), float(F["gy0"]), float(F["gstep"])
ys_ = F["ys"]
b_y, zb_y, Ttop_y, gnorm_y, c_y = F["b_y"], F["zb_y"], F["Ttop_y"], F["gnorm_y"], F["c_y"]
ST_Y0, ST_HALF, ST_LEAN = (float(v) for v in F["st"])
THK, TS = float(F["thk"]), float(F["ts"])
st_n = np.array([0.0, 1.0, ST_LEAN]) / math.hypot(1.0, ST_LEAN)
st_d = float(st_n @ np.array([0.0, ST_Y0, 45.0]))


def trilinear(g, o, step, x, y, z):
    fx, fy, fz = (np.clip((v - oo) / step, 0, n - 1.001) for v, oo, n in zip((x, y, z), o, g.shape))
    ix, iy, iz = fx.astype(int), fy.astype(int), fz.astype(int)
    tx, ty, tz = fx - ix, fy - iy, fz - iz
    r = 0
    for dx in (0, 1):
        for dy in (0, 1):
            for dz in (0, 1):
                w = (tx if dx else 1 - tx) * (ty if dy else 1 - ty) * (tz if dz else 1 - tz)
                r = r + w * g[ix + dx, iy + dy, iz + dz]
    return r


def bilinear(g, o, step, x, y):
    fx, fy = (np.clip((v - oo) / step, 0, n - 1.001) for v, oo, n in zip((x, y), o, g.shape))
    ix, iy = fx.astype(int), fy.astype(int)
    tx, ty = fx - ix, fy - iy
    return (g[ix, iy] * (1 - tx) * (1 - ty) + g[ix + 1, iy] * tx * (1 - ty) + g[ix, iy + 1] * (1 - tx) * ty + g[ix + 1, iy + 1] * tx * ty)


def smin(a, b, k):
    h = np.maximum(k - np.abs(a - b), 0.0) / k
    return np.minimum(a, b) - h * h * k * 0.25


def smax(a, b, k):
    return -smin(-a, -b, k)


def smoothstep(e0, e1, x):
    t = np.clip((x - e0) / (e1 - e0), 0.0, 1.0)
    return t * t * (3 - 2 * t)


# ---- Value noise (3D), for grain and gentle variation ----
def _hash(i, j, k):
    n = np.sin(i * 127.1 + j * 311.7 + k * 74.7) * 43758.5453
    return n - np.floor(n)


def vnoise(x, y, z):
    ix, iy, iz = np.floor(x), np.floor(y), np.floor(z)
    fx, fy, fz = x - ix, y - iy, z - iz
    ux, uy, uz = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy), fz * fz * (3 - 2 * fz)
    r = 0
    for dx in (0, 1):
        for dy in (0, 1):
            for dz in (0, 1):
                w = (ux if dx else 1 - ux) * (uy if dy else 1 - uy) * (uz if dz else 1 - uz)
                r = r + w * _hash(ix + dx, iy + dy, iz + dz)
    return r * 2 - 1


def fbm(x, y, z, scale, octaves=3):
    r, a, s, tot = 0, 1.0, 1.0 / scale, 0
    for _ in range(octaves):
        r = r + a * vnoise(x * s + 17.3, y * s - 4.1, z * s + 9.7)
        tot += a
        a *= 0.5
        s *= 2.03
    return r / tot


idx_all = np.nonzero(valid.ravel())[0]
Pflat = P.reshape(-1, 3)
NOflat = NO.reshape(-1, 3)
AOflat = AO8.reshape(-1)
y_tip = float(np.min(F["poly"][:, 1]))
cb = float(np.interp(118.0, ys_, c_y))
UPPER, SOLE, HEEL, STRAP = 0, 1, 2, 3
LIFT = 3.6                                                      # top lift height on the heel, mm
INSET = 3.0                                                     # the last sits this far inside the sole edge (stage 1)


def fields(ix):
    """Everything the painting needs at the texels ix: parts, seam coordinates, angles."""
    p = Pflat[ix].astype(np.float64)
    nrm = NOflat[ix].astype(np.float64)
    nrm /= np.maximum(np.linalg.norm(nrm, axis=1, keepdims=True), 1e-9)
    X, Y, Z = p[:, 0], p[:, 1], p[:, 2]
    D = trilinear(Dg, (x0, y0, z0), st, X, Y, Z)
    d2 = bilinear(D2g, (gx0, gy0), gst, X, Y)
    b = np.interp(Y, ys_, b_y)
    zb = np.interp(Y, ys_, zb_y)
    cx = np.interp(Y, ys_, c_y)
    C = (Z - np.interp(Y, ys_, Ttop_y)) / np.interp(Y, ys_, gnorm_y)
    thick = THK + 0.9 * np.exp(-(C / 1.6) ** 2)
    upper = smax(np.maximum(-D, D - thick), C, 1.1)
    r = 0.9
    w1 = d2 + r
    w2 = np.abs(Z - (b + TS / 2)) - TS / 2 + r
    sole = np.sqrt(np.maximum(w1, 0) ** 2 + np.maximum(w2, 0) ** 2) + np.minimum(np.maximum(w1, w2), 0) - r
    dh = d2 + 0.7 + 1.5 * np.clip(1 - Z / 16.0, 0, 1)
    heel = smax(dh, 32.0 - 3.5 * (X / 34.0) ** 2 - Y, 1.6)
    heel = smax(heel, -Z, 0.8)
    heel = np.maximum(heel, Z - (b + 1.0))
    vband = st_n[1] * Y + st_n[2] * Z - st_d
    strap = smax(np.abs(vband) - ST_HALF, np.maximum(1.0 - D, D - (THK + 1.1)), 0.5)
    strap = smax(strap, 24.0 - Z, 1.2)
    strap = smax(strap, C, 0.6)
    part = np.stack([np.abs(upper), np.abs(sole), np.abs(heel), np.abs(strap)]).argmin(0)
    # The insole is both the last's bottom and the sole's top: inside the last's outline it belongs to the upper.
    part = np.where((part == SOLE) & (d2 < -(INSET + 0.6)) & (nrm[:, 2] > 0.4) & (Z > b + TS * 0.5), UPPER, part)
    outer = (part == UPPER) & (D > thick * 0.5)
    inner = (part == UPPER) & ~outer
    insole = inner & (Z < zb + 1.2) & (nrm[:, 2] > 0.55)
    return dict(p=p, nrm=nrm, X=X, Y=Y, Z=Z, D=D, d2=d2, zb=zb, cx=cx, C=C, vband=vband, part=part, outer=outer, inner=inner,
                insole=insole, lining=inner & ~insole, silver=outer | (part == STRAP), isst=part == STRAP,
                on_up=outer & (Z > zb + 1.0), under=(part == SOLE) & (nrm[:, 2] < -0.6), isheel=part == HEEL,
                seltop=outer & (C < -1.0) & (C > -5.0),
                f_cap=Y - (y_tip + 48.0 - 0.009 * (X - cx) ** 2), phi_toe=np.arctan2(X - cx, Z - zb),
                phi_top=np.arctan2(X, Y - 45.0), phi_plan=np.arctan2(X, Y))


# Pass 1: points on each stitch line, to measure along it.
CURVES = {
    "cap": (lambda f: f["f_cap"], -1.6, 0.12, lambda f: f["on_up"], "phi_toe"),
    "band": (lambda f: f["vband"], 0.0, 0.15, lambda f: f["isst"] & (f["D"] > THK + 0.6), "phi_toe"),
    "top": (lambda f: f["C"], -2.8, 0.1, lambda f: f["seltop"], "phi_top"),
    "ins": (lambda f: f["d2"], -7.5, 0.1, lambda f: f["insole"], "phi_plan"),
    "sole": (lambda f: f["d2"], -5.5, 0.1, lambda f: f["under"], "phi_plan"),
}
samples = {k: ([], []) for k in CURVES}
counts = np.zeros(6, np.int64)
CH = 500000
for c0 in range(0, len(idx_all), CH):
    f = fields(idx_all[c0:c0 + CH])
    for k, (fld, tg, tol, sel, ph) in CURVES.items():
        m = sel(f) & (np.abs(fld(f) - tg) < tol)
        samples[k][0].append(f[ph][m])
        samples[k][1].append(f["p"][m])
    counts += [f["outer"].sum(), f["lining"].sum(), f["insole"].sum(), (f["part"] == SOLE).sum(), f["isheel"].sum(), f["isst"].sum()]
print("parts: outer, lining, insole, sole, heel, band", counts.tolist(), round(time.time() - t0, 1), "s")


def arc_from(ph, pts, nb=1440):
    """Arc length (mm) along a line as a function of the angle it is sorted by."""
    lo, hi = np.percentile(ph, 0.2), np.percentile(ph, 99.8)
    bins = np.linspace(lo, hi, nb + 1)
    k = np.clip(np.digitize(ph, bins) - 1, 0, nb - 1)
    cnt = np.bincount(k, minlength=nb)
    q = np.stack([np.bincount(k, weights=pts[:, i], minlength=nb) for i in range(3)], 1)
    ok = cnt > 0
    q = q[ok] / cnt[ok][:, None]
    mids = ((bins[:-1] + bins[1:]) / 2)[ok]
    seg = np.linalg.norm(np.diff(q, axis=0), axis=1)
    seg = np.minimum(seg, np.median(seg) * 4)
    arc = np.concatenate([[0], np.cumsum(seg)])
    return (lambda v: np.interp(v, mids, arc)), arc[-1]


ARC = {}
for k, (phs, pts) in samples.items():
    ARC[k], L = arc_from(np.concatenate(phs), np.concatenate(pts))
    print("line", k, round(L, 1), "mm")
del samples


def stitches(dn, t, period=2.9, dash=2.05, width=0.55, height=0.11):
    """Raised thread dashes: dn across the row (mm), t along it (mm). Returns (height mm, thread mask 0..1)."""
    a = np.mod(t, period)
    on = a < dash
    across = np.clip(1 - (dn / (width / 2)) ** 2, 0, 1)
    along = np.where(on, np.sin(np.pi * np.clip(a / dash, 0, 1)) ** 0.35, 0)
    hgt = height * np.sqrt(across) * along
    hole = np.exp(-(((a - (dash + period) / 2) / 0.22) ** 2 + (dn / 0.25) ** 2)) * ~on
    mask = (across > 0.15) * along
    return hgt - 0.06 * hole, np.clip(mask, 0, 1)


def paint(ix):
    f = fields(ix)
    X, Y, Z, nrm, C, d2 = f["X"], f["Y"], f["Z"], f["nrm"], f["C"], f["d2"]
    n = len(ix)
    H = np.zeros(n)
    thread = np.zeros(n)
    groove = np.zeros(n)
    silver, on_up, isst, under, isheel = f["silver"], f["on_up"], f["isst"], f["under"], f["isheel"]

    def row(sel, dn, t, **kw):
        h_, m_ = stitches(dn[sel], t[sel], **kw)
        H[sel] += h_
        thread[sel] = np.maximum(thread[sel], m_)

    # Cap toe: the cap lies over the vamp, its back edge 48 mm behind the tip; a row of stitches on it.
    fc = f["f_cap"]
    H[:] += np.where(on_up, 0.16 * smoothstep(0.5, -0.4, fc), 0)
    groove[:] += np.where(on_up, np.exp(-((fc - 0.05) / 0.28) ** 2), 0) * 0.8
    row(on_up & (np.abs(fc + 1.6) < 0.6), fc + 1.6, ARC["cap"](f["phi_toe"]))
    # The band across the instep: a row near each edge, stopping short of its ends; edges turned under.
    vb = f["vband"]
    tb = ARC["band"](f["phi_toe"])
    for e in (-1, 1):
        row(isst & (np.abs(vb - e * (ST_HALF - 1.4)) < 0.6) & (Z > 26.0), vb - e * (ST_HALF - 1.4), tb)
    H[:] += np.where(isst, 0.03 * smoothstep(ST_HALF - 0.3, ST_HALF - 1.0, np.abs(vb)), 0)
    # Topline: a row 2.8 mm below the rolled edge.
    row(f["seltop"] & (np.abs(C + 2.8) < 0.6), C + 2.8, ARC["top"](f["phi_top"]))
    # Back seam down the middle of the heel, a row each side.
    back = f["outer"] & (Y > 100) & (nrm[:, 1] > 0.35) & (C < -4.0)
    dxs = X - cb
    H[:] += np.where(back, -0.22 * np.exp(-(dxs / 0.35) ** 2), 0)
    groove[:] += np.where(back, np.exp(-(dxs / 0.4) ** 2), 0) * 0.9
    for e in (-1, 1):
        row(back & (np.abs(dxs - e * 1.7) < 0.6) & (Z > f["zb"] + 2.0), dxs - e * 1.7, Z)
    # Insole: a stitched border 4.5 mm inside its edge.
    row(f["insole"] & (np.abs(d2 + 7.5) < 0.6), d2 + 7.5, ARC["ins"](f["phi_plan"]), period=2.6, dash=1.8, width=0.5, height=0.08)
    # Sole: a channel round the underside with the stitch marks in it.
    H[:] += np.where(under, -0.15 * np.exp(-((d2 + 5.5) / 0.45) ** 2), 0)
    groove[:] += np.where(under, np.exp(-((d2 + 5.5) / 0.5) ** 2), 0) * 0.5
    a_ = np.mod(ARC["sole"](f["phi_plan"]), 2.6)
    H[:] += np.where(under & (np.abs(d2 + 5.5) < 0.6), -0.08 * np.exp(-((a_ - 1.3) / 0.35) ** 2 - ((d2 + 5.5) / 0.3) ** 2), 0)
    # Heel: stacked leather lifts, a top lift at the bottom.
    layer = np.floor((Z - LIFT) / 3.2)
    zl = np.mod(Z - LIFT, 3.2)
    heel_line = isheel & (Z > LIFT - 0.3) & (np.abs(nrm[:, 2]) < 0.7)
    hl = np.where(heel_line, np.exp(-(zl / 0.18) ** 2) + np.exp(-((zl - 3.2) / 0.18) ** 2), 0)
    H[:] += -0.06 * hl
    H[:] += np.where(isheel & (np.abs(Z - LIFT) < 0.5), -0.12 * np.exp(-((Z - LIFT) / 0.2) ** 2), 0)
    # Grain.
    g_fine = fbm(X, Y, Z, 0.35, 2)
    g_lin = fbm(X, Y, Z, 0.6, 3)
    low = fbm(X, Y, Z, 18.0, 3)
    H[:] += np.where(silver, 0.006 * g_fine, 0)
    H[:] += np.where(f["inner"], 0.014 * g_lin, 0)
    H[:] += np.where((f["part"] == SOLE) | isheel, 0.010 * g_lin, 0)
    # Colours (sRGB), metallic, smoothness.
    ao = AOflat[ix].astype(np.float64) / 255.0
    col = np.zeros((n, 3))
    met = np.zeros(n)
    smo = np.zeros(n)

    def put(mask, rgb, m, s):
        col[mask] = rgb[mask] if np.ndim(rgb) == 2 else rgb
        met[mask] = m[mask] if np.ndim(m) else m
        smo[mask] = s[mask] if np.ndim(s) else s

    # Silver: fully metal, smoothness about 0.72, a silver-grey base (sRGB about 200-210). Tried on the dais in Unity at 0.80,
    # 0.64 and 0.56: all read as silver; 0.80 mirrors streaks of blue sky, 0.64 is an even satin silver; 0.72 sits between. At 0.55 metallic on a near-white base
    # (as the Chapter 1 shoes had it) it read as cream patent leather lying in the stain on the dais (the commander, via Chapter 7,
    # 2026-11-07); Chapter 7's test with metallic 1 and smoothness +0.16 read as silver at once. (An earlier 0.92 had looked blue
    # in Chapter 7's sky. Silver's own colour is a touch warm, about 0.97 : 0.96 : 0.91, so the base leans that way, not cool:
    # in shade, where a metal shows only the sky, that keeps it grey rather than blue.)
    put(silver, np.array([0.82, 0.81, 0.775])[None, :] * (1 + 0.035 * low[:, None]) * (0.72 + 0.28 * ao[:, None]), 1.0,
        np.clip(0.72 + 0.03 * low - 0.05 * g_fine - 0.10 * (1 - ao), 0, 1))
    put(f["lining"], np.array([0.74, 0.58, 0.42])[None, :] * (1 + 0.05 * g_lin[:, None] + 0.04 * low[:, None]) * (0.55 + 0.45 * ao[:, None]), 0.0,
        0.32 + 0.04 * g_lin)
    wear = np.exp(-((Y + 60) / 22) ** 2 - (X / 25) ** 2) * 0.6 + np.exp(-((Y - 95) / 16) ** 2 - (X / 18) ** 2)
    put(f["insole"], np.array([0.79, 0.64, 0.48])[None, :] * (1 + 0.04 * g_lin[:, None] - 0.08 * wear[:, None]) * (0.6 + 0.4 * ao[:, None]), 0.0,
        0.30 + 0.05 * wear)
    edge = (f["part"] == SOLE) & ~under
    put(edge, np.array([0.34, 0.215, 0.135])[None, :] * (1 + 0.05 * g_lin[:, None]) * (0.65 + 0.35 * ao[:, None]), 0.0, 0.52 + 0.04 * g_lin)
    scuff = np.clip(0.5 * np.exp(-((Y + 70) / 25) ** 2) + 0.35 * np.exp(-((Y + 115) / 8) ** 2) + 0.15 * low, 0, 1)
    put(under, np.array([0.52, 0.38, 0.26])[None, :] * (1 + 0.06 * g_lin[:, None] + 0.10 * scuff[:, None]), 0.0, 0.28 - 0.08 * scuff)
    alt = np.where(np.mod(layer, 2) == 0, 1.0, -1.0)
    put(isheel & (Z >= LIFT), np.array([0.31, 0.20, 0.125])[None, :] * (1 + 0.035 * alt[:, None] + 0.05 * g_lin[:, None]) * (0.7 + 0.3 * ao[:, None]),
        0.0, 0.45)
    put(isheel & (Z < LIFT), np.array([0.13, 0.10, 0.08])[None, :] * (1 + 0.08 * g_lin[:, None]), 0.0, 0.30)
    col *= (1 - 0.35 * np.clip(hl, 0, 1))[:, None]
    col *= (1 - 0.25 * np.clip(groove, 0, 1))[:, None]
    smo -= 0.15 * np.clip(groove, 0, 1)
    trgb = np.where(silver[:, None], np.array([0.70, 0.70, 0.72])[None, :], np.array([0.55, 0.42, 0.30])[None, :])
    col = col * (1 - thread[:, None]) + trgb * (0.75 + 0.25 * ao[:, None]) * thread[:, None]
    met = met * (1 - thread) + 0.15 * thread * silver
    smo = smo * (1 - thread) + 0.35 * thread
    pc = np.array([[0.8, 0.8, 0.85], [0.6, 0.35, 0.2], [0.3, 0.15, 0.1], [0.4, 0.6, 0.9]])
    dbg = pc[f["part"]]
    dbg[f["lining"]] = (0.9, 0.7, 0.4)
    dbg[f["insole"]] = (0.95, 0.85, 0.5)
    return H, col, met, smo, dbg


u8 = lambda a: np.clip(a * 255 + 0.5, 0, 255).astype(np.uint8)
Hfull = np.zeros(RES * RES, np.float32)
base = np.full((RES * RES, 3), 153, np.uint8)
ms = np.zeros((RES * RES, 4), np.uint8)
ms[:, 3] = 128
dbgm = np.zeros((RES * RES, 3), np.uint8)
for c0 in range(0, len(idx_all), CH):
    ix = idx_all[c0:c0 + CH]
    H, col, met, smo, dbg = paint(ix)
    Hfull[ix] = H
    base[ix] = u8(col)
    ms[ix, 0] = ms[ix, 1] = ms[ix, 2] = u8(met)
    ms[ix, 3] = u8(smo)
    dbgm[ix] = u8(dbg)
print("painted", round(time.time() - t0, 1), "s")
Hfull = Hfull.reshape(RES, RES)

# Detail normals from the height (tangent frames from the position map), blended onto the baked normals, in row blocks.
nf8 = np.zeros((RES, RES, 3), np.uint8)
cov_rows = np.nonzero(valid.any(1))[0]
mid = cov_rows[len(cov_rows) // 2]
Tm = (np.roll(P[mid], -1, 0) - np.roll(P[mid], 1, 0)) / 2
cover = valid
texel = float(np.median(np.linalg.norm(Tm[cover[mid]], axis=-1)))
BL = 256
for r0 in range(0, RES, BL):
    a0, a1 = max(0, r0 - 1), min(RES, r0 + BL + 1)
    Pm = P[a0:a1]
    Nm = NO[a0:a1] / np.maximum(np.linalg.norm(NO[a0:a1], axis=-1, keepdims=True), 1e-9)
    Hb = Hfull[a0:a1]
    Tu = (np.roll(Pm, -1, 1) - np.roll(Pm, 1, 1)) / 2
    Tv = np.zeros_like(Pm)
    Tv[1:-1] = (Pm[2:] - Pm[:-2]) / 2
    hu = (np.roll(Hb, -1, 1) - np.roll(Hb, 1, 1)) / 2
    hv = np.zeros_like(Hb)
    hv[1:-1] = (Hb[2:] - Hb[:-2]) / 2
    bad = (np.linalg.norm(Tu, axis=-1) > 4 * texel) | (np.linalg.norm(Tv, axis=-1) > 4 * texel)
    Tp = Tu - Nm * (Nm * Tu).sum(-1, keepdims=True)
    Tp /= np.maximum(np.linalg.norm(Tp, axis=-1, keepdims=True), 1e-9)
    Bp = np.cross(Nm, Tp)
    sgn = np.sign((Bp * Tv).sum(-1, keepdims=True))
    sgn[sgn == 0] = 1
    Bp *= sgn
    a11, a12 = (Tu * Tp).sum(-1), (Tu * Bp).sum(-1)
    a21, a22 = (Tv * Tp).sum(-1), (Tv * Bp).sum(-1)
    det = a11 * a22 - a12 * a21
    det = np.where(np.abs(det) < 1e-12, 1e-12, det)
    gT = (hu * a22 - hv * a12) / det
    gB = (hv * a11 - hu * a21) / det
    gT[bad] = 0
    gB[bad] = 0
    nd = np.stack([-gT, -gB, np.ones_like(gT)], -1)
    nd /= np.linalg.norm(nd, axis=-1, keepdims=True)
    n1 = GEO_N8[a0:a1].astype(np.float32) / 127.5 - 1
    n1 /= np.maximum(np.linalg.norm(n1, axis=-1, keepdims=True), 1e-9)
    nf = np.stack([n1[..., 0] + nd[..., 0], n1[..., 1] + nd[..., 1], n1[..., 2]], -1)
    nf /= np.linalg.norm(nf, axis=-1, keepdims=True)
    nf[~valid[a0:a1]] = (0, 0, 1)
    s0 = r0 - a0
    nf8[r0:r0 + BL] = u8(nf[s0:s0 + BL] * 0.5 + 0.5)
print("normals; texel", round(texel, 4), "mm", round(time.time() - t0, 1), "s")


def save8(arr, name, mode):
    Image.fromarray(arr[::-1], mode).save(os.path.join(out, name), optimize=True)
    print("wrote", name, round(os.path.getsize(os.path.join(out, name)) / 1e6, 1), "MB")


save8(base.reshape(RES, RES, 3), "T_SilverShoe_BaseColor.png", "RGB")
save8(ms.reshape(RES, RES, 4), "T_SilverShoe_MetallicSmoothness.png", "RGBA")
save8(nf8, "T_SilverShoe_Normal.png", "RGB")
save8(dbgm.reshape(RES, RES, 3), "debug_parts.png", "RGB")
np.save(os.path.join(out, "height.npy"), Hfull.astype(np.float16))
print("done", round(time.time() - t0, 1), "s")
