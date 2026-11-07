"""Lays images out in a grid with a caption under each, saved as a JPEG.
python sheet.py <out.jpg> <cols> <cell width> <img>=<caption> ..."""
import sys

from PIL import Image, ImageDraw, ImageFont

out, cols, cw = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
items = [a.split("=", 1) for a in sys.argv[4:]]
ims = []
for path, cap in items:
    im = Image.open(path).convert("RGB")
    ims.append((im.resize((cw, round(im.height * cw / im.width)), Image.LANCZOS), cap))
ch = max(im.height for im, _ in ims)
pad, capH = 12, 40
rows = (len(ims) + cols - 1) // cols
sheet = Image.new("RGB", (cols * cw + (cols + 1) * pad, rows * (ch + capH) + (rows + 1) * pad), (24, 24, 24))
try:
    font = ImageFont.truetype("C:/Windows/Fonts/msyh.ttc", 22)
except OSError:
    font = ImageFont.load_default()
d = ImageDraw.Draw(sheet)
for k, (im, cap) in enumerate(ims):
    x, y = pad + (k % cols) * (cw + pad), pad + (k // cols) * (ch + capH + pad)
    sheet.paste(im, (x, y))
    d.text((x + 4, y + im.height + 8), cap, fill=(225, 225, 225), font=font)
sheet.save(out, quality=88)
print("sheet", out, sheet.size)
