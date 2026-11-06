"""The Kansas atlas, recoloured to the Oz one where the graft uses it: her hair to the Oz hair, her skin to the Oz skin (Reinhard
transfer in Lab, mean and spread, measured on the faces each set covers). Pixels the graft does not use go flat grey.
python recolor.py <kansas tex> <oz tex> <uv_sets.json> <out> [strength]"""
import json
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ks_path, oz_path, sets_path, out = sys.argv[1:5]
strength = float(sys.argv[5]) if len(sys.argv) > 5 else 1.0
sets = json.load(open(sets_path))


def load(p):
    return np.asarray(Image.open(p).convert("RGB"), dtype=np.float32) / 255.0


def mask(polys, size, grow=0):
    W, H = size
    m = Image.new("L", size, 0)
    d = ImageDraw.Draw(m)
    for poly in polys:
        d.polygon([(u * W, (1 - v) * H) for u, v in poly], fill=255)
    if grow:
        m = m.filter(ImageFilter.MaxFilter(grow * 2 + 1))
    return np.asarray(m) > 127


def to_lab(rgb):
    c = np.where(rgb <= 0.04045, rgb / 12.92, ((rgb + 0.055) / 1.055) ** 2.4)
    M = np.array([[0.4124, 0.3576, 0.1805], [0.2126, 0.7152, 0.0722], [0.0193, 0.1192, 0.9505]], dtype=np.float32)
    xyz = c @ M.T / np.array([0.95047, 1.0, 1.08883], dtype=np.float32)
    f = np.where(xyz > 0.008856, np.cbrt(xyz), 7.787 * xyz + 16 / 116)
    return np.stack([116 * f[:, 1] - 16, 500 * (f[:, 0] - f[:, 1]), 200 * (f[:, 1] - f[:, 2])], axis=1)


def from_lab(lab):
    fy = (lab[:, 0] + 16) / 116
    fx = fy + lab[:, 1] / 500
    fz = fy - lab[:, 2] / 200
    f = np.stack([fx, fy, fz], axis=1)
    xyz = np.where(f ** 3 > 0.008856, f ** 3, (f - 16 / 116) / 7.787) * np.array([0.95047, 1.0, 1.08883], dtype=np.float32)
    Mi = np.linalg.inv(np.array([[0.4124, 0.3576, 0.1805], [0.2126, 0.7152, 0.0722], [0.0193, 0.1192, 0.9505]], dtype=np.float32))
    c = np.clip(xyz @ Mi.T, 0, 1)
    return np.where(c <= 0.0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - 0.055)


def hsv(rgb):
    mx, mn = rgb.max(1), rgb.min(1)
    d = mx - mn + 1e-6
    r, g, b = rgb[:, 0], rgb[:, 1], rgb[:, 2]
    h = np.where(mx == r, ((g - b) / d) % 6, np.where(mx == g, (b - r) / d + 2, (r - g) / d + 4)) * 60
    return h, np.where(mx > 0, (mx - mn) / (mx + 1e-6), 0), mx


def hairish(rgb):
    h, s, v = hsv(rgb)
    return ((h <= 32) | (h >= 350)) & (s >= 0.42) & (v >= 0.12) & (v <= 0.75)


def skinish(rgb):
    h, s, v = hsv(rgb)
    return (h >= 5) & (h <= 38) & (s >= 0.1) & (s <= 0.55) & (v >= 0.55)


ks = load(ks_path)
oz = load(oz_path)
ksz, ozz = (ks.shape[1], ks.shape[0]), (oz.shape[1], oz.shape[0])
m_kh, m_kp = mask(sets["ks_hair"], ksz), mask(sets["ks_patch"], ksz)
m_of, m_oh = mask(sets["oz_face"], ozz), mask(sets["oz_hair"], ozz)


def stats(img, m, test):
    px = img[m]
    px = px[test(px)]
    lab = to_lab(px)
    return lab.mean(0), lab.std(0), len(px)


oh = stats(oz, m_oh, hairish)
os_ = stats(oz, m_of, skinish)
kh = stats(ks, m_kh, hairish)
kp = stats(ks, m_kp, skinish)
for n, s in (("oz hair", oh), ("oz skin", os_), ("kansas hair", kh), ("kansas skin", kp)):
    print(n, "L a b", np.round(s[0], 1), "spread", np.round(s[1], 1), "pixels", s[2])

outimg = np.full_like(ks, 0.5)
use_h = mask(sets["ks_hair"], ksz, grow=6)
use_p = mask(sets["ks_patch"], ksz, grow=6)
use = use_h | use_p
px = ks[use]
lab = to_lab(px)
hairy = hairish(px) | (use_h[use] & ~use_p[use])          # all of the hair cap goes the hair's way, and hair-coloured bits of the patch (her brow)


def move(lab, src, dst):
    return (lab - src[0]) / np.maximum(src[1], 1e-3) * dst[1] + dst[0]


# `strength` scales the hair's move only (1 = all the way to the Oz hair); the skin always goes all the way to hers.
new = np.where(hairy[:, None], lab + (move(lab, kh, oh) - lab) * strength, move(lab, kp, os_))
outimg[use] = from_lab(new)
Image.fromarray((np.clip(outimg, 0, 1) * 255 + 0.5).astype(np.uint8)).save(out, quality=95)
print("wrote", out)
