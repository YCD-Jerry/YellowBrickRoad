# Contact sheets from the fixed-time stills (D:/GameDev/_wip/uimotion/shots, made by _eval/ui2_sample.cs).
import sys, os, glob
from PIL import Image, ImageDraw, ImageFont

src = r"D:\GameDev\_wip\uimotion\shots"
out = os.path.dirname(os.path.abspath(__file__))


def sheet(pattern, name, crop=None, cols=6, scale=1.0, cell=None):
    files = sorted(glob.glob(os.path.join(src, pattern)))
    if not files:
        print("nothing for", pattern)
        return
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


# The prompt sits at y=200 from the bottom of 1080: crop around it.
band = (660, 760, 1260, 960)
sheet("hold0_f*.png", "hold_zh_timeline.png", band, cols=3)
sheet("hold1_f*.png", "hold_en_timeline.png", band, cols=3)
sheet("release_f*.png", "hold_release.png", band, cols=3)
sheet("mark_appear_f*.png", "marker_appear.png", None, cols=3, scale=0.42)
sheet("mark_bg_*.png", "marker_backgrounds.png", None, cols=4, scale=0.36)
sheet("mark_near_*.png", "marker_near.png", (460, 200, 1460, 900), cols=4, scale=0.45)
sheet("mark_arrive_f*.png", "marker_arrive.png", (460, 200, 1460, 900), cols=3, scale=0.5)
sheet("mark_turn_y*.png", "marker_turn.png", None, cols=3, scale=0.42)
