# What the uncompressed pictures would weigh once compressed, two ways: stretched up to the next power of two with mips
# kept (npotScale ToLarger), or mips turned off where the sides are multiples of 4 (the rest still stretched).
# usage: python -I picture_fix.py OUT/objects.json [more dumps...]
import json, sys

MB = 1048576
RAW = {3: 0.5, 4: 1.0, 5: 1.0}      # RGB24 -> DXT1 (half a byte a pixel), RGBA32 -> DXT5 (one byte)


def pot(n):
    p = 1
    while p < n:
        p *= 2
    return p


def mips(r):
    return 4 / 3 if (r.get("mips") or 1) > 1 else 1


for path in sys.argv[1:]:
    rows = [r for r in json.load(open(path)) if r["type"] == "Texture2D" and r.get("fmt") in RAW]
    now = sum(r["size"] + r["ext"] for r in rows)
    larger = sum(pot(r["w"]) * pot(r["h"]) * RAW[r["fmt"]] * mips(r) for r in rows)
    nomips = sum(r["w"] * r["h"] * RAW[r["fmt"]] if r["w"] % 4 == 0 and r["h"] % 4 == 0 else pot(r["w"]) * pot(r["h"]) * RAW[r["fmt"]] * mips(r) for r in rows)
    print(f"{path.split('/')[-1]}: {len(rows)} uncompressed pictures, {now / MB:.1f} MB; stretched to a power of two with mips {larger / MB:.1f} MB; mips off where possible {nomips / MB:.1f} MB")
