# Usage: python SourceArt/blender/build/oz_sky_gradient.py <output folder>   (needs pillow; no Blender despite the folder)
# Chapter 1's painted sky (commander, 2026-11-03, after ART-218 v3): a bright azure, paler and warmer down to the horizon.
# A latitude-longitude strip for Skybox/Panoramic, 4 x 1024: only the elevation matters. Ch1Builder.Ch1Horizon uses it.
import os, sys
from PIL import Image

HORIZON, LOW, MID, TOP, GROUND = "#FBE9C4", "#C8E5F4", "#74BCF0", "#4296E6", "#6E9A58"


def rgb(code):
    return tuple(int(code[i:i + 2], 16) / 255 for i in (1, 3, 5))


def lerp(a, b, u):
    return tuple(x + (y - x) * u for x, y in zip(a, b))


def smooth(u):
    u = max(0.0, min(1.0, u))
    return u * u * (3 - 2 * u)


image = Image.new("RGB", (4, 1024))
for row in range(1024):
    e = 90 - (row + 0.5) / 1024 * 180      # the top row of the picture is straight up
    if e < 0:
        c = lerp(rgb(HORIZON), rgb(GROUND), min(1.0, -e / 6))
    elif e < 7:
        c = lerp(rgb(HORIZON), rgb(LOW), smooth(e / 7))
    elif e < 28:
        c = lerp(rgb(LOW), rgb(MID), smooth((e - 7) / 21))
    else:
        c = lerp(rgb(MID), rgb(TOP), smooth((e - 28) / 50))
    for x in range(4):
        image.putpixel((x, row), tuple(round(v * 255) for v in c))
image.save(os.path.join(sys.argv[1], "T_OzSkyGradient.png"))
