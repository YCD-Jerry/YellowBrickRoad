# Contact sheet: the pointers at real size (and 3x, nearest neighbour) on the backgrounds the game really has.
import sys, os, glob
from PIL import Image, ImageDraw

src, out = sys.argv[1], sys.argv[2]
names = sys.argv[3:]
root = r"D:\GameDev\YellowBrickRoad\Assets\_Project\Art\UI"
paintings = [Image.open(os.path.join(root, f"UI_Card_Ch{i}.png")).convert("RGB") for i in (1, 3, 5)]
flats = [(250, 245, 230), (20, 22, 30), (70, 150, 70), (225, 185, 70)]
cells = []
W, H = 200, 150
for f in flats:
    cells.append(Image.new("RGB", (W, H), f))
for p in paintings:
    pw, ph = p.size
    cells.append(p.crop((pw // 3, ph // 3, pw // 3 + W * 2, ph // 3 + H * 2)).resize((W, H)))
sheet = Image.new("RGB", (W * len(cells), H * len(names)), (0, 0, 0))
for row, name in enumerate(names):
    for col, cell in enumerate(cells):
        tile = cell.copy()
        x = 12
        for size in (32, 48, 64):
            im = Image.open(os.path.join(src, name.replace("#", str(size)))).convert("RGBA")
            tile.paste(im, (x, 10), im)
            x += size + 8
        im = Image.open(os.path.join(src, name.replace("#", "32"))).convert("RGBA").resize((96, 96), Image.NEAREST)
        tile.paste(im, (6, 62) if False else (100, 58), im)
        sheet.paste(tile, (col * W, row * H))
sheet.save(out)
