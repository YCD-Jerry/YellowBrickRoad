# Compares two dumps (dump_build.py for Windows, dump_web.py for the web): textures by real format and size,
# which pictures differ, and what each object type weighs.
# usage: python -I compare_builds.py OUT/build_objects.json OUT/web_objects.json
import collections, json, sys

FMT = {1: "Alpha8", 3: "RGB24", 4: "RGBA32", 5: "ARGB32", 7: "RGB565", 10: "DXT1", 12: "DXT5", 24: "BC6H", 25: "BC7", 26: "BC4", 27: "BC5", 28: "DXT1Crunched", 29: "DXT5Crunched", 63: "R8"}
MB = 1048576
win_all, web_all = json.load(open(sys.argv[1])), json.load(open(sys.argv[2]))


def fmt(r):
    return FMT.get(r.get("fmt"), str(r.get("fmt")))


def weigh(rows):
    c = collections.Counter()
    for r in rows:
        c[r["type"]] += r["size"] + r["ext"]
    return c


def textures(rows):
    # The same name can appear more than once: keep the heaviest, as that's the one that matters here.
    out = {}
    for r in rows:
        if r["type"] == "Texture2D" and r.get("name"):
            cur = out.get(r["name"])
            if cur is None or r["size"] + r["ext"] > cur["size"] + cur["ext"]:
                out[r["name"]] = r
    return out


def formats(rows):
    n, b = collections.Counter(), collections.Counter()
    for r in rows:
        if r["type"] == "Texture2D":
            n[fmt(r)] += 1
            b[fmt(r)] += r["size"] + r["ext"]
    return [(k, n[k], round(v / MB, 1)) for k, v in b.most_common()]


w, b = weigh(win_all), weigh(web_all)
print("total MB: windows", round(sum(w.values()) / MB, 1), "web", round(sum(b.values()) / MB, 1))
print("\ntype                  windows      web")
for t, _ in (w + b).most_common(12):
    print(f"{t:20s} {w[t]/MB:8.1f} {b[t]/MB:8.1f}")
print("\nformats windows", formats(win_all))
print("formats web    ", formats(web_all))

tw, tb = textures(win_all), textures(web_all)
print("\npictures: windows", len(tw), "web", len(tb), "only windows", len(set(tw) - set(tb)), "only web", len(set(tb) - set(tw)))
same_size, moved = [], collections.Counter()
smaller, fmt_diff = [], []
for name in sorted(set(tw) & set(tb)):
    a, c = tw[name], tb[name]
    if (a["w"], a["h"]) != (c["w"], c["h"]):
        smaller.append((name, a, c))
    else:
        same_size.append(name)
    if fmt(a) != fmt(c):
        fmt_diff.append((name, a, c))
        moved[(fmt(a), fmt(c))] += 1
print("same size", len(same_size), "different size", len(smaller))
print("format changes windows -> web", moved.most_common())
print("\nbiggest size differences (name, windows, web):")
for name, a, c in sorted(smaller, key=lambda x: -(x[1]["size"] + x[1]["ext"]))[:25]:
    print(f"  {name:44s} {a['w']}x{a['h']} {fmt(a)} {(a['size']+a['ext'])/MB:.1f}  ->  {c['w']}x{c['h']} {fmt(c)} {(c['size']+c['ext'])/MB:.1f}")
print("\nuncompressed on the web, heaviest:")
raw = [r for r in tb.values() if fmt(r) in ("RGBA32", "RGB24", "ARGB32")]
print(" count", len(raw), "MB", round(sum(r["size"] + r["ext"] for r in raw) / MB, 1))
for r in sorted(raw, key=lambda x: -(x["size"] + x["ext"]))[:15]:
    print(f"  {r['name']:44s} {r['w']}x{r['h']} {fmt(r)} mips={r.get('mips')} {(r['size']+r['ext'])/MB:.1f}")
mult4 = [r for r in raw if r["w"] % 4 == 0 and r["h"] % 4 == 0]
print(" sides multiples of 4:", len(mult4), round(sum(r["size"] + r["ext"] for r in mult4) / MB, 1), "MB; the rest:", len(raw) - len(mult4), round(sum(r["size"] + r["ext"] for r in raw if r not in mult4) / MB, 1), "MB")
print("\ntree pictures (windows -> web):")
for name in sorted(n for n in set(tw) | set(tb) if "tree" in n.lower() or "pine" in n.lower() or "oak" in n.lower() or "birch" in n.lower()):
    a, c = tw.get(name), tb.get(name)
    desc = lambda r: "none" if r is None else f"{r['w']}x{r['h']} {fmt(r)} {(r['size']+r['ext'])/MB:.1f}"
    print(f"  {name:44s} {desc(a)}  ->  {desc(c)}")
