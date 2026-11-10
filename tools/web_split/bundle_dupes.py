# What is in a pack, and how much of it is also in the data file (stored twice)? Matches by type and name, so two
# different assets sharing a name count as one; good enough for sizes.
# usage: python -I bundle_dupes.py OUT/data.json OUT/bundle.json [OUT/baseline_data.json]
import collections, json, sys

MB = 1048576
FMT = {3: "RGB24", 4: "RGBA32", 5: "ARGB32", 10: "DXT1", 12: "DXT5", 25: "BC7", 1: "Alpha8"}
data = json.load(open(sys.argv[1]))
pack = json.load(open(sys.argv[2]))
base = json.load(open(sys.argv[3])) if len(sys.argv) > 3 else None
weight = lambda r: r["size"] + r["ext"]
named = lambda rows: {(r["type"], r["name"]) for r in rows if r.get("name")}
in_data = named(data)

dup, own = collections.Counter(), collections.Counter()
rows = []
for r in pack:
    key = (r["type"], r.get("name"))
    if r.get("name") and key in in_data:
        dup[r["type"]] += weight(r)
        rows.append((weight(r), r))
    else:
        own[r["type"]] += weight(r)
print(f"pack raw {sum(map(weight, pack)) / MB:.1f} MB: also in the data file {sum(dup.values()) / MB:.1f}, only in the pack {sum(own.values()) / MB:.1f}")
print("stored twice, by type:", [(k, round(v / MB, 1)) for k, v in dup.most_common(8)])
print("only in the pack, by type:", [(k, round(v / MB, 1)) for k, v in own.most_common(8)])
print("\nthe 30 largest stored twice:")
for w, r in sorted(rows, key=lambda x: -x[0])[:30]:
    extra = f" {r['w']}x{r['h']} {FMT.get(r.get('fmt'), r.get('fmt'))}" if r["type"] == "Texture2D" else ""
    print(f"  {w / MB:7.2f}  {r['type']:10s} {r['name']}{extra}")
print("\nthe 15 largest only in the pack:")
for r in sorted((r for r in pack if (r["type"], r.get("name")) not in in_data), key=lambda r: -weight(r))[:15]:
    print(f"  {weight(r) / MB:7.2f}  {r['type']:10s} {r.get('name')}")
if base:
    b, d = collections.Counter(), collections.Counter()
    for r in base:
        b[r["type"]] += weight(r)
    for r in data:
        d[r["type"]] += weight(r)
    print(f"\ndata file raw: baseline {sum(b.values()) / MB:.1f} -> now {sum(d.values()) / MB:.1f}")
    for t, _ in (b + d).most_common(8):
        print(f"  {t:12s} {b[t] / MB:8.1f} -> {d[t] / MB:8.1f}")
    gone = named(base) - in_data
    print("left the data file:", len(gone), "named objects,", round(sum(weight(r) for r in base if (r["type"], r.get("name")) in gone) / MB, 1), "MB")
