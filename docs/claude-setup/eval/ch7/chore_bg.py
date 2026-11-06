# The job panels' backdrops: the kitchen shots blurred (the job is the sharp thing), a little darker, and darker still round the edges so the eye goes to the middle.
import sys
from PIL import Image, ImageFilter, ImageDraw

ROOT = 'D:/GameDev/YellowBrickRoad/'
SRC = ROOT + 'SourceArt/concept/ref/chores/'
OUT = [SRC] + ([ROOT + 'Assets/_Project/Art/UI/Chores/'] if 'assets' in sys.argv else [])

W, H = 1280, 720
mask = Image.new('L', (W, H), 0)
# The vignette: 1 in an ellipse round the middle, falling to 0.42 at the corners.
d = ImageDraw.Draw(mask)
for i in range(60):
    k = i / 59
    level = int(255 * (0.42 + 0.58 * k))
    inset_x, inset_y = int(W * 0.42 * k), int(H * 0.42 * k)
    d.ellipse((-W * 0.18 + inset_x, -H * 0.18 + inset_y, W * 1.18 - inset_x, H * 1.18 - inset_y), fill=level)
mask = mask.filter(ImageFilter.GaussianBlur(60))

# All four the same way (commander's review: a sharp floor stood apart and drew the eye from the ash).
for name, dim, blur in (('scrub', 0.78, 9), ('sweep', 0.74, 9), ('stoke', 0.82, 9), ('trash', 0.74, 9)):
    im = Image.open(SRC + f'bg_{name}.png').convert('RGB')
    if name == 'stoke':
        # The hearth's front step is lit bright and goes olive when darkened: cut it off, keeping 16:9.
        w, h = im.size
        keep = int(h * 0.86)
        side = (w - keep * 16 // 9) // 2
        im = im.crop((side, 0, w - side, keep))
    im = im.resize((W, H), Image.LANCZOS)
    im = im.filter(ImageFilter.GaussianBlur(blur))
    black = Image.new('RGB', (W, H), (12, 9, 7))
    im = Image.blend(black, im, dim)
    im = Image.composite(im, black, mask)
    for folder in OUT:
        im.save(folder + f'T_ChoreBg_{name.capitalize()}.png')
    print(name, 'written')
