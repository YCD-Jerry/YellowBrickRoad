"""Shapes for Chapter 7's props, on the Emerald City's mesh builder: tubes along any 3D path, rings and chains, cut gems in their settings, chamfered blocks.
Blender metres, z up; a prop's front is -y (kit y = -Unity z, so Unity's forward). Faces wind outward: Cycles draws both sides and won't show a mistake, the engine will."""
import os
import sys
from math import atan2, cos, hypot, pi, sin, sqrt, tau

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "ec_city"))
import ec_kit
from ec_kit import MB, P, lathe

# Slot names in the FBX; Ch7PropArt.cs makes a material for each.
SLOTS = ["C7_Gold", "C7_GoldAged", "C7_Silver", "C7_Iron", "C7_Steel", "C7_Brass", "C7_Oak", "C7_Ash", "C7_Ebony", "C7_Cloth", "C7_Stone", "C7_Slate", "C7_Rope", "C7_Straw", "C7_StrawDark",
         "C7_Leather", "C7_Silk", "C7_Rag", "C7_Fur", "C7_Dark", "C7_Diamond", "C7_Ruby", "C7_Emerald"]
for _slot in SLOTS:
    if _slot not in ec_kit.M:
        ec_kit.M[_slot] = len(ec_kit.MATERIALS)
        ec_kit.MATERIALS.append(_slot)


def sub(a, b):
    return (a[0] - b[0], a[1] - b[1], a[2] - b[2])


def plus(a, b, s=1.0):
    return (a[0] + b[0] * s, a[1] + b[1] * s, a[2] + b[2] * s)


def dot(a, b):
    return a[0] * b[0] + a[1] * b[1] + a[2] * b[2]


def cross(a, b):
    return (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])


def nrm(a):
    l = sqrt(dot(a, a)) or 1.0
    return (a[0] / l, a[1] / l, a[2] / l)


def ortho(a, t):
    """a with its part along the unit vector t taken out."""
    return nrm(plus(a, t, -dot(a, t)))


def smooth(a, b, x):
    s = max(0.0, min(1.0, (x - a) / (b - a)))
    return s * s * (3 - 2 * s)


def frame(origin, z_axis, x_hint=(1.0, 0.0, 0.0), scale=(1.0, 1.0, 1.0)):
    """Local space with its z along z_axis and its x as near x_hint as it can be; right-handed, so windings hold."""
    z = nrm(z_axis)
    if abs(dot(nrm(x_hint), z)) > 0.999:
        x_hint = (0.0, 1.0, 0.0) if abs(z[1]) < 0.9 else (1.0, 0.0, 0.0)
    x = ortho(x_hint, z)
    y = cross(z, x)
    sx, sy, sz = scale
    return lambda a, b, c: (origin[0] + a * sx * x[0] + b * sy * y[0] + c * sz * z[0], origin[1] + a * sx * x[1] + b * sy * y[1] + c * sz * z[1], origin[2] + a * sx * x[2] + b * sy * y[2] + c * sz * z[2])


def circle(r, n=8):
    return [(r * cos(tau * i / n), r * sin(tau * i / n)) for i in range(n)]


def rect(w, h):
    return [(-w, -h), (w, -h), (w, h), (-w, h)]


def tube(mb, path, section, mat, closed=False, caps=True, hard=False, scale=None, normals=None, up=None, cap_mat=None):
    """A section (s, t, counter-clockwise) along a 3D path. scale(i, n) -> (ss, st). hard: every edge of the section stays a crease.
    cap_mat: the ends' material, when it is not the sides' (a log's cut ends)."""
    n = len(path)
    T = []
    for i in range(n):
        a = path[i - 1] if closed or i > 0 else path[i]
        b = path[(i + 1) % n] if closed or i < n - 1 else path[i]
        T.append(nrm(sub(b, a)))
    if normals is not None:
        N = [ortho(normals[i] if isinstance(normals, list) else normals, T[i]) for i in range(n)]
    else:
        cur = ortho(up or ((0.0, 0.0, 1.0) if abs(T[0][2]) < 0.9 else (1.0, 0.0, 0.0)), T[0])
        N = []
        for i in range(n):
            cur = ortho(cur, T[i])
            N.append(cur)
    Bi = [cross(T[i], N[i]) for i in range(n)]
    m = len(section)

    def at(i, k):
        ss, st = scale(i, n) if scale else (1.0, 1.0)
        s, t = section[k]
        p = plus(plus(path[i], Bi[i], s * ss), N[i], t * st)
        return mb.v(*p)

    last = n if closed else n - 1
    if hard:
        for k in range(m):
            k1 = (k + 1) % m
            a = [at(i, k) for i in range(n)]
            c = [at(i, k1) for i in range(n)]
            for i in range(last):
                i1 = (i + 1) % n
                mb.face([a[i], a[i1], c[i1], c[i]], mat, smooth=True)
    else:
        rows = [[at(i, k) for k in range(m)] for i in range(n)]
        for i in range(last):
            i1 = (i + 1) % n
            for k in range(m):
                k1 = (k + 1) % m
                mb.face([rows[i][k], rows[i1][k], rows[i1][k1], rows[i][k1]], mat, smooth=True)
    if caps and not closed:
        mb.face([at(0, k) for k in range(m)], cap_mat or mat)
        mb.face([at(n - 1, k) for k in range(m - 1, -1, -1)], cap_mat or mat)


def torus(mb, center, axis, rx, ry, wire, mat, seg=16, sides=6, x_hint=(1.0, 0.0, 0.0)):
    mb.push(frame(center, axis, x_hint))
    path = [(rx * cos(tau * i / seg), ry * sin(tau * i / seg), 0.0) for i in range(seg)]
    tube(mb, path, circle(wire, sides), mat, closed=True, normals=(0.0, 0.0, 1.0))
    mb.pop()


def ball(mb, center, r, mat, n=10, rings=6, squash=1.0):
    prof = P(mat)
    for i in range(rings + 1):
        a = -pi / 2 + pi * i / rings
        prof.to(r * cos(a) if 0 < i < rings else 0.0, r * squash * sin(a))
    lathe(mb, prof, n, center[0], center[1], center[2])


def stud(mb, center, normal, r, mat, n=8, x_hint=(1.0, 0.0, 0.0)):
    """A rivet's dome, its foot a little sunk."""
    mb.push(frame(center, normal, x_hint))
    lathe(mb, P(mat).to(r, -r * 0.4).to(r, 0.0).to(r * 0.72, r * 0.42).to(0.0, r * 0.6), n)
    mb.pop()


def convex(mb, faces, mat, center, smooth_faces=False):
    """Faces of a convex thing, each turned to face away from its middle."""
    for pts in faces:
        n = (0.0, 0.0, 0.0)
        for i in range(len(pts)):
            n = plus(n, cross(pts[i], pts[(i + 1) % len(pts)]))
        mid = tuple(sum(p[k] for p in pts) / len(pts) for k in range(3))
        if dot(n, sub(mid, center)) < 0:
            pts = pts[::-1]
        mb.face([mb.v(*p) for p in pts], mat, smooth=smooth_faces)


def cuboid(mb, x0, x1, y0, y1, z0, z1, mat, b=0.0):
    """A block, chamfered by b."""
    c = ((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2)
    X, Y, Z = (x0, x1), (y0, y1), (z0, z1)
    Xi, Yi, Zi = (x0 + b, x1 - b), (y0 + b, y1 - b), (z0 + b, z1 - b)
    px = lambda i, j, k: (X[i], Yi[j], Zi[k])
    py = lambda i, j, k: (Xi[i], Y[j], Zi[k])
    pz = lambda i, j, k: (Xi[i], Yi[j], Z[k])
    faces = []
    for i in (0, 1):
        faces.append([px(i, 0, 0), px(i, 1, 0), px(i, 1, 1), px(i, 0, 1)])
        faces.append([py(0, i, 0), py(1, i, 0), py(1, i, 1), py(0, i, 1)])
        faces.append([pz(0, 0, i), pz(1, 0, i), pz(1, 1, i), pz(0, 1, i)])
    if b > 0:
        for i in (0, 1):
            for j in (0, 1):
                faces.append([px(i, j, 0), py(i, j, 0), py(i, j, 1), px(i, j, 1)])
                faces.append([px(i, 0, j), pz(i, 0, j), pz(i, 1, j), px(i, 1, j)])
                faces.append([py(0, i, j), pz(0, i, j), pz(1, i, j), py(1, i, j)])
                for k in (0, 1):
                    faces.append([px(i, j, k), py(i, j, k), pz(i, j, k)])
    convex(mb, faces, mat, c)


def brilliant(mb, center, normal, r, mat, x_hint=(1.0, 0.0, 0.0), stretch=1.0, sides=8):
    """A gem cut like a real one: table, stars, kites, girdle facets, and a pavilion under them. Flat, so each facet catches its own light."""
    mb.push(frame(center, normal, x_hint, (stretch, 1.0, 1.0)))
    step = tau / sides
    table = [(r * 0.56 * cos(k * step), r * 0.56 * sin(k * step), r * 0.42) for k in range(sides)]
    mid = [(r * 0.8 * cos((k + 0.5) * step), r * 0.8 * sin((k + 0.5) * step), r * 0.22) for k in range(sides)]
    gird = [(r * cos(k * step / 2), r * sin(k * step / 2), 0.0) for k in range(sides * 2)]
    culet = (0.0, 0.0, -r * 0.55)
    faces = [table]
    for k in range(sides):
        k1 = (k + 1) % sides
        faces.append([table[k], table[k1], mid[k]])
        faces.append([table[k], mid[k - 1], gird[2 * k], mid[k]])
        faces.append([mid[k], gird[2 * k], gird[2 * k + 1]])
        faces.append([mid[k], gird[2 * k + 1], gird[(2 * k + 2) % (sides * 2)]])
    for k in range(sides * 2):
        faces.append([gird[k], gird[(k + 1) % (sides * 2)], culet])
    convex(mb, faces, mat, (0.0, 0.0, -r * 0.05))
    mb.pop()


def cabochon(mb, center, normal, r, mat, x_hint=(1.0, 0.0, 0.0), stretch=1.0, tall=0.6, n=20):
    """A polished dome of a stone."""
    mb.push(frame(center, normal, x_hint, (stretch, 1.0, 1.0)))
    prof = P(mat).to(r, -r * 0.1).to(r, 0.0)
    for i in range(1, 7):
        a = pi / 2 * i / 6
        prof.to(r * cos(a) if i < 6 else 0.0, r * tall * sin(a))
    lathe(mb, prof, n)
    mb.pop()


def bezel(mb, center, normal, r, h, mat, x_hint=(1.0, 0.0, 0.0), stretch=1.0, n=16):
    """The gold round a stone: a stepped collar, its lip turned in over the girdle."""
    mb.push(frame(center, normal, x_hint, (stretch, 1.0, 1.0)))
    lathe(mb, P(mat).to(r * 1.32, -h * 0.5).to(r * 1.28, h * 0.25).to(r * 1.12, h * 0.4).to(r * 1.08, h).to(r * 0.94, h * 0.95).to(r * 0.9, -h * 0.2), n)
    mb.pop()


def set_gem(mb, center, normal, r, stone, kind="brilliant", rim="C7_Gold", x_hint=(1.0, 0.0, 0.0), stretch=1.0, n=16):
    """A stone in its setting, its girdle a little above the surface."""
    h = r * 0.34
    bezel(mb, center, normal, r, h, rim, x_hint, stretch, n)
    at = plus(center, nrm(normal), h * 0.5)
    if kind == "brilliant":
        brilliant(mb, at, normal, r * 0.98, stone, x_hint, stretch)
    else:
        cabochon(mb, at, normal, r * 0.98, stone, x_hint, stretch)


def walk(path, spacing):
    """Points at even steps along a polyline, with its direction there."""
    out = []
    left = 0.0
    for a, b in zip(path, path[1:]):
        d = sub(b, a)
        l = sqrt(dot(d, d))
        if l < 1e-9:
            continue
        t = nrm(d)
        s = left
        while s <= l:
            out.append((plus(a, t, s), t))
            s += spacing
        left = s - l
    return out


def chain(mb, path, length, width, wire, mat, seg=10, sides=5, seed_axis=(0.0, 1.0, 0.0)):
    """Links along a path, each turned a quarter from the last. length, width: a link's outer size."""
    rx, ry = length / 2 - wire, width / 2 - wire
    for i, (at, t) in enumerate(walk(path, (length - 2 * wire) * 1.02)):
        n0 = ortho(seed_axis if abs(dot(nrm(seed_axis), t)) < 0.95 else (0.0, 0.0, 1.0), t)
        n = n0 if i % 2 == 0 else cross(t, n0)
        torus(mb, at, n, rx, ry, wire, mat, seg, sides, x_hint=t)
