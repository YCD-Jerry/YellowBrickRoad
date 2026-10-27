"""Three plumages from Tripo's one blue-and-white songbird texture (ART-131): the blue feathers are
hue-shifted to red-orange and to yellow-green, leaving the white belly, the orange beak and feet and the
dark eyes alone (only pixels whose hue sits in the blue band move).

  uv run --no-project --with pillow python -I SourceArt/blender/build/songbird_textures.py D:/GameDev/YellowBrickRoad
"""
import os
import sys

from PIL import Image

# name, hue shift in degrees (blue sits near 215 degrees)
PLUMAGES = {"Blue": 0, "Red": 145, "Yellow": -165}
BLUE_BAND = (170, 260)
MAX_SIZE = 1024        # a bird the size of a hand needs no more


def build(root):
    folder = os.path.join(root, "Assets", "_Project", "Art", "Environment", "Ch1")
    textures = os.path.join(root, "SourceArt", "tripo", "songbird", "songbird_tripo_p2_v1.fbm")
    source = next(os.path.join(textures, f) for f in os.listdir(textures))
    image = Image.open(source).convert("RGB")
    if max(image.size) > MAX_SIZE:
        image = image.resize((MAX_SIZE, MAX_SIZE), Image.LANCZOS)
    hsv = image.convert("HSV")
    h, s, v = hsv.split()
    hd = h.load()
    sd = s.load()
    w, hgt = image.size
    for name, shift in PLUMAGES.items():
        if shift == 0:
            out = image
        else:
            h2 = h.copy()
            d = h2.load()
            delta = int(round(shift * 255 / 360))
            for y in range(hgt):
                for x in range(w):
                    hue = hd[x, y] * 360 / 255
                    if BLUE_BAND[0] <= hue <= BLUE_BAND[1] and sd[x, y] > 60:
                        d[x, y] = (hd[x, y] + delta) % 256
            out = Image.merge("HSV", (h2, s, v)).convert("RGB")
        out.save(os.path.join(folder, f"T_Songbird_{name}.png"))
        print("[songbird_textures] wrote", f"T_Songbird_{name}.png", out.size)


if __name__ == "__main__":
    build(sys.argv[1])
