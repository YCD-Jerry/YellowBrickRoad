"""Chapter 6's three audience pages from GPT's ART-183: each its own framing and its own light."""
from PIL import Image, ImageEnhance
import numpy as np

src = 'D:/GameDev/YellowBrickRoad/SourceArt/concept/ART-183_ch6_audiences_v1_%s.png'
out = 'D:/GameDev/YellowBrickRoad/Assets/_Project/Art/Narration/N6_%s.png'
W, H = 1600, 900


def crop(im, cx, cy, width):
    """A 16:9 window `width` of the image wide (0..1) round (cx, cy)."""
    w, h = im.size
    cw = width * w
    ch = cw * 9 / 16
    x0 = min(max(cx * w - cw / 2, 0), w - cw)
    y0 = min(max(cy * h - ch / 2, 0), h - ch)
    return im.crop((int(x0), int(y0), int(x0 + cw), int(y0 + ch))).resize((W, H), Image.LANCZOS)


def grade(im, lift, gain, gamma, vignette, save_name):
    a = np.asarray(im.convert('RGB'), dtype=np.float32) / 255.0
    a = np.clip(a * np.array(gain) + np.array(lift), 0, 1) ** gamma
    yy, xx = np.mgrid[0:H, 0:W]
    r = np.sqrt(((xx - W / 2) / (W / 2)) ** 2 + ((yy - H / 2) / (H / 2)) ** 2)
    a *= (1.0 - vignette * np.clip(r - 0.45, 0, 1) ** 1.5)[..., None]
    Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).save(out % save_name)


lady = Image.open(src % 'lady')
# Morning, silver and rose: the whole room first, then her alone from the shoulders up, soft and high-key.
grade(crop(lady, 0.5, 0.48, 1.0), (0.03, 0.02, 0.05), (1.08, 0.96, 1.04), 0.92, 0.25, 'Lady1')
grade(crop(lady, 0.5, 0.363, 0.22), (0.06, 0.04, 0.07), (1.08, 0.97, 1.03), 0.88, 0.3, 'Lady2')

beast = Image.open(src % 'beast')
# The room gone dark, a cold light from under it: from the floor, then its eyes filling the page.
grade(crop(beast, 0.5, 0.5, 1.0), (0.0, 0.0, 0.01), (0.82, 0.74, 0.8), 1.32, 0.85, 'Beast1')
grade(crop(beast, 0.6, 0.33, 0.42), (0.0, 0.0, 0.01), (0.86, 0.8, 0.82), 1.25, 0.8, 'Beast2')

fire = Image.open(src % 'fire')
# Green burnt out of the picture: wide, far back; then close and white-hot.
grade(crop(fire, 0.5, 0.52, 1.0), (0.03, 0.0, 0.0), (1.14, 0.86, 0.66), 1.08, 0.7, 'Fire1')
grade(crop(fire, 0.5, 0.3, 0.46), (0.08, 0.02, 0.0), (1.24, 0.94, 0.66), 0.9, 0.6, 'Fire2')
print('ok')
