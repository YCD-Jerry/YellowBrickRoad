# N-230/N-231: the delivered pieces (ART-349 rubbish, ART-350 stove) into the job's parts, at the placeholder paths.
# Heaps: four small heaps, each a few pieces of different rubbish laid over one another, with a soft shadow under them.
import math
import random
from PIL import Image, ImageFilter, ImageDraw

root = 'D:/GameDev/YellowBrickRoad/'
rub = root + 'SourceArt/concept/ART-349_pieces/rubbish_%02d.png'
stove = root + 'SourceArt/concept/ART-350_pieces/stove_%02d.png'
out = root + 'Assets/_Project/Art/UI/Chores/Task/T_Task_%s.png'


def piece(n, height, turn, flip=False):
    im = Image.open(rub % n).convert('RGBA')
    if flip:
        im = im.transpose(Image.FLIP_LEFT_RIGHT)
    k = height / im.height
    im = im.resize((max(1, round(im.width * k)), max(1, round(im.height * k))), Image.LANCZOS)
    return im.rotate(turn, resample=Image.BICUBIC, expand=True)


# (piece, height px, turn deg, centre x, centre y, flip) on a 520x340 canvas; drawn in order, back to front.
heaps = [
    [(12, 130, 0, 250, 215, False), (1, 150, 20, 175, 175, False), (5, 120, -10, 320, 165, False), (3, 125, -35, 270, 230, True)],
    [(13, 120, 0, 270, 220, False), (8, 120, -8, 200, 180, False), (2, 140, 50, 330, 170, False), (10, 120, -15, 250, 170, False)],
    [(4, 130, 25, 300, 225, False), (6, 120, 5, 210, 185, False), (11, 105, -10, 330, 175, False), (1, 120, -30, 260, 235, True)],
    [(14, 30, -8, 260, 245, False), (9, 120, 6, 300, 190, False), (12, 110, 10, 200, 210, True), (7, 115, -5, 250, 160, False), (3, 115, 70, 330, 230, False)],
]
for h, parts in enumerate(heaps, 1):
    canvas = Image.new('RGBA', (520, 340), (0, 0, 0, 0))
    shadow = Image.new('L', canvas.size, 0)
    ImageDraw.Draw(shadow).ellipse((95, 175, 425, 300), fill=120)
    shadow = shadow.filter(ImageFilter.GaussianBlur(22))
    canvas.paste(Image.new('RGBA', canvas.size, (20, 14, 8, 255)), (0, 0), shadow)
    for n, height, turn, x, y, flip in parts:
        p = piece(n, height, turn, flip)
        canvas.alpha_composite(p, (round(x - p.width / 2), round(y - p.height / 2)))
    canvas.crop(canvas.getbbox()).save(out % f'Rubbish{h}')

Image.open(stove % 1).convert('RGBA').save(out % 'Hearth')
for level, n in enumerate([3, 2, 4, 5]):
    Image.open(stove % n).convert('RGBA').save(out % f'Fire{level}')
for i, n in enumerate([6, 7, 8], 1):
    Image.open(stove % n).convert('RGBA').save(out % f'Log{i}')
print('ok')
