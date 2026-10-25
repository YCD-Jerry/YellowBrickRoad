"""Compose Codex's two English title halves (ART-097 "The Wizard", ART-098 "of Oz") into one logo:
"The Wizard" on top, "of Oz" below it, a little to the right and tucked up under the word, the way
a two-line storybook title is set. Output: Assets/_Project/Art/UI/UI_Logo_en.png."""
import os
from PIL import Image

os.chdir(r"D:\GameDev\YellowBrickRoad")


def trimmed(path):
    im = Image.open(path).convert("RGBA")
    box = im.getchannel("A").point(lambda a: 255 if a > 10 else 0).getbbox()
    return im.crop(box)


top = trimmed("SourceArt/concept/ART-097_title_the_wizard_en_v1.png")
bottom = trimmed("SourceArt/concept/ART-098_title_of_oz_en_v1.png")
# "Oz" reads as the second, slightly smaller line: its height about 80% of "The Wizard".
scale = top.height * 0.8 / bottom.height
bottom = bottom.resize((round(bottom.width * scale), round(bottom.height * scale)), Image.LANCZOS)

overlap = round(top.height * 0.08)          # tuck the second line up under the descenders
shift = round(top.width * 0.22)             # set it right of centre, under "zard"
width = max(top.width, shift + bottom.width)
height = top.height + bottom.height - overlap
pad = 24
canvas = Image.new("RGBA", (width + pad * 2, height + pad * 2), (0, 0, 0, 0))
canvas.alpha_composite(top, (pad, pad))
canvas.alpha_composite(bottom, (pad + shift, pad + top.height - overlap))
canvas.save("Assets/_Project/Art/UI/UI_Logo_en.png")
print(canvas.size, top.size, bottom.size)
