# Contact sheets for the plain marker (N-5), from D:/GameDev/_wip/uimotion/shots2 (made by _eval/ui2_sample2.cs).
import os, glob
from PIL import Image, ImageDraw

src = r"D:\GameDev\_wip\uimotion\shots2"
out = os.path.dirname(os.path.abspath(__file__))


def sheet(pattern, name, crop=None, cols=4, scale=1.0):
    files = sorted(glob.glob(os.path.join(src, pattern)))
    tiles = []
    for f in files:
        im = Image.open(f).convert("RGB")
        if crop:
            im = im.crop(crop)
        if scale != 1.0:
            im = im.resize((int(im.width * scale), int(im.height * scale)), Image.LANCZOS)
        d = ImageDraw.Draw(im)
        label = os.path.splitext(os.path.basename(f))[0]
        d.rectangle((0, 0, 8 + 7 * len(label), 15), fill=(0, 0, 0))
        d.text((4, 2), label, fill=(255, 255, 255))
        tiles.append(im)
    w, h = tiles[0].size
    rows = (len(tiles) + cols - 1) // cols
    s = Image.new("RGB", (w * cols, h * rows))
    for i, t in enumerate(tiles):
        s.paste(t, ((i % cols) * w, (i // cols) * h))
    s.save(os.path.join(out, name))
    print(name, s.size)


sheet("bg_*.png", "plain_backgrounds.png", None, 4, 0.5)
sheet("near_*.png", "plain_near.png", None, 3, 0.45)
sheet("turn_y*.png", "plain_turn.png", None, 3, 0.45)
sheet("fade*.png", "plain_fades.png", None, 3, 0.45)
sheet("hold_f*.png", "hold_no_jewel.png", (760, 780, 1160, 940), 4, 1.0)
