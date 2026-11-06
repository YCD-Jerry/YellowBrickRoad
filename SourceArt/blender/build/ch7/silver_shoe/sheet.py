import sys
from PIL import Image
out, cols = sys.argv[1], int(sys.argv[2])
fs = sys.argv[3:]
ims = [Image.open(f).convert("RGB") for f in fs]
w, h = ims[0].size
rows = (len(ims) + cols - 1) // cols
s = Image.new("RGB", (w * cols, h * rows), (200, 200, 200))
for i, im in enumerate(ims):
    s.paste(im, ((i % cols) * w, (i // cols) * h))
s.save(out, quality=90)
