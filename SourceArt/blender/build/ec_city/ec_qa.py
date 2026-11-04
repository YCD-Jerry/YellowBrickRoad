"""Where a part's faces fight: blender-asset-qa counts z-fighting, this says which materials and where, so it can be fixed in the kit.
Two faces fight when they lie in one plane (within 2 mm), face the same way, and overlap.
Run: blender -b --factory-startup --python ec_qa.py -- <part or all> [q]   (works on the builders directly, no .blend needed)"""
import os
import sys
from collections import Counter, defaultdict
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import ec_city
from ec_kit import MATERIALS
from ec_towers import tower


def cross(a, b):
    return (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])


def inside(p, poly):
    hit = False
    n = len(poly)
    for i in range(n):
        a, b = poly[i], poly[(i + 1) % n]
        if (a[1] > p[1]) != (b[1] > p[1]) and p[0] < (b[0] - a[0]) * (p[1] - a[1]) / (b[1] - a[1]) + a[0]:
            hit = not hit
    return hit


def check(mb, eps=0.002):
    groups = defaultdict(list)
    for f, face in enumerate(mb.faces):
        pts = [mb.vx[i] for i in face]
        nx = ny = nz = 0.0
        for i in range(len(pts)):
            a, b = pts[i], pts[(i + 1) % len(pts)]
            nx += (a[1] - b[1]) * (a[2] + b[2])
            ny += (a[2] - b[2]) * (a[0] + b[0])
            nz += (a[0] - b[0]) * (a[1] + b[1])
        length = (nx * nx + ny * ny + nz * nz) ** 0.5
        if length < 1e-9:
            continue
        n = (nx / length, ny / length, nz / length)
        d = n[0] * pts[0][0] + n[1] * pts[0][1] + n[2] * pts[0][2]
        axis = max(range(3), key=lambda k: abs(n[k]))
        proj = [tuple(p[k] for k in range(3) if k != axis) for p in pts]
        c = (sum(p[0] for p in proj) / len(proj), sum(p[1] for p in proj) / len(proj))
        area = length / 2
        groups[(round(n[0], 2), round(n[1], 2), round(n[2], 2), round(d / eps / 2))].append((f, proj, c, area, pts[0]))
    pairs = Counter()
    where = {}
    for faces in groups.values():
        if len(faces) < 2 or len(faces) > 4000:
            continue
        for i in range(len(faces)):
            for j in range(i + 1, len(faces)):
                a, b = faces[i], faces[j]
                small, big = (a, b) if a[3] < b[3] else (b, a)
                if small[3] < 1e-5:
                    continue
                if inside(small[2], big[1]):
                    key = tuple(sorted((MATERIALS[mb.mats[a[0]]], MATERIALS[mb.mats[b[0]]])))
                    pairs[key] += 1
                    where.setdefault(key, []).append(tuple(round(v, 2) for v in small[4]))
    return pairs, where


def main():
    argv = sys.argv[sys.argv.index("--") + 1:]
    q = int(argv[1]) if len(argv) > 1 else 2
    jobs = {**{p: (v[0], v[1]) for p, v in ec_city.PARTS.items()}, **{p: (v[0], v[1]) for p, v in ec_city.EXTRA.items()}}
    names = list(jobs) if argv[0] == "all" else argv[0].split(",")
    total = 0
    for name in names:
        fn, kw = jobs[name]
        mb = tower(name, kw["apothem"], kw["height"], q=q, **{k: v for k, v in kw.items() if k not in ("apothem", "height")}) if fn is tower else fn(name, q=q, **kw)
        pairs, where = check(mb)
        count = sum(pairs.values())
        total += count
        print(f"QA {name}: {mb.tris} tris, {count} fighting pairs")
        for key, c in pairs.most_common(8):
            print(f"QA    {key[0]} / {key[1]}: {c}, e.g. {where[key][:3]}")
    print(f"QA total {total}")


if __name__ == "__main__":
    main()
