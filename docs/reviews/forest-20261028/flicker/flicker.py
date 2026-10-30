# Flicker points: pixels in the far window (30-70% across, 30-60% down: the distant trees) whose brightness jumps by > 40/255 between frames t-1 and t
# and jumps back the other way between t and t+1 (motion makes steady changes; flicker reverses). Also writes a
# max-over-time map of those points. Usage: flicker.py <folder>
import sys, glob, numpy as np
from PIL import Image
d = sys.argv[1]
for kind in ("still", "walk"):
    fs = sorted(glob.glob(f"{d}/{kind}_*.png"))
    fr = [np.asarray(Image.open(f).convert("L"), dtype=np.int16) for f in fs]
    h, w = fr[0].shape; top = (slice(int(h * 0.3), int(h * 0.6)), slice(int(w * 0.3), int(w * 0.7)))   # the far trees round the vanishing point
    hits = np.zeros(fr[0].shape, dtype=np.uint8); counts = []
    for t in range(1, len(fr) - 1):
        a, b, c = fr[t-1][top], fr[t][top], fr[t+1][top]
        d1, d2 = b - a, c - b
        m = (np.abs(d1) > 40) & (np.abs(d2) > 40) & (np.sign(d1) != np.sign(d2))
        counts.append(int(m.sum())); hits[top] |= m.astype(np.uint8) * 255
    Image.fromarray(hits).save(f"{d}/{kind}_flicker.png")
    print(f"{kind}: flicker points per frame mean {np.mean(counts):.0f}, max {max(counts)}, total {sum(counts)}")
