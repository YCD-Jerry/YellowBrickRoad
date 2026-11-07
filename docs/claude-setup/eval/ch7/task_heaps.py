# N-228 sweep (commander, after ed840739): each heap 6-9 pieces of ART-349 rubbish pressed together on a bed of shavings and crumbs, as ART-343 v2 has them.
import math
import random
from PIL import Image, ImageFilter, ImageDraw

root = 'D:/GameDev/YellowBrickRoad/'
rub = root + 'SourceArt/concept/ART-349_pieces/rubbish_%02d.png'
out = root + 'Assets/_Project/Art/UI/Chores/Task/T_Task_Rubbish%d.png'
W, H = 640, 420
CX, CY = W / 2, H * 0.56

cache = {}


def load(n):
    if n not in cache:
        cache[n] = Image.open(rub % n).convert('RGBA')
    return cache[n]


def put(canvas, n, height, turn, x, y, flip=False, squash=1.0):
    im = load(n)
    if flip:
        im = im.transpose(Image.FLIP_LEFT_RIGHT)
    k = height / im.height
    im = im.resize((max(1, round(im.width * k)), max(1, round(im.height * k * squash))), Image.LANCZOS)
    im = im.rotate(turn, resample=Image.BICUBIC, expand=True)
    canvas.alpha_composite(im, (round(x - im.width / 2), round(y - im.height / 2)))


def crumbs(canvas, rnd, count):
    # Loose bits of shaving round the foot of the heap: small pieces cut from the shavings, scattered on the floor.
    src = load(rnd.choice([12, 13]))
    for _ in range(count):
        # A sliver: a thin, uneven shape cut from the shavings, turned any way.
        w, h = rnd.randint(12, 26), rnd.randint(4, 9)
        x0, y0 = rnd.randint(60, src.width - 90), rnd.randint(60, src.height - 90)
        bit = src.crop((x0, y0, x0 + w, y0 + w)).resize((w, w))
        mask = Image.new('L', bit.size, 0)
        mid = w / 2
        pts = [(0, mid + rnd.uniform(-1, 1)), (w * 0.3, mid - h / 2 + rnd.uniform(-1, 1)), (w * 0.75, mid - h / 2.5), (w - 1, mid + rnd.uniform(-1, 1)), (w * 0.6, mid + h / 2), (w * 0.2, mid + h / 2.4)]
        ImageDraw.Draw(mask).polygon(pts, fill=255)
        a = Image.composite(bit.split()[3], Image.new('L', bit.size, 0), mask)
        bit.putalpha(a)
        bit = bit.rotate(rnd.uniform(0, 360), resample=Image.BICUBIC, expand=True)
        ang = rnd.uniform(0, 2 * math.pi)
        r = rnd.uniform(0.6, 1.0)
        canvas.alpha_composite(bit, (round(CX + math.cos(ang) * 160 * r - bit.width / 2), round(CY + 20 + math.sin(ang) * 62 * r - bit.height / 2)))


# Each heap: its pieces back to front (piece, height, turn, dx, dy, flip). The bed (shavings) first, then the bigger things pressed into it.
heaps = [
    [(12, 150, 0, -40, 20, False), (13, 140, 10, 60, 25, True), (1, 120, 15, -90, -10, False), (9, 95, -8, 40, -20, False), (3, 110, -30, 95, 5, True),
     (5, 85, 0, -20, -25, False), (2, 105, 60, -60, 30, False), (6, 70, 20, 30, 30, False)],
    [(13, 150, 0, 0, 25, False), (12, 120, -10, -90, 20, True), (8, 100, -10, -50, -15, False), (4, 110, 30, 70, -15, False), (10, 95, -15, 20, -10, False),
     (7, 80, 0, -100, 15, False), (1, 105, -40, 90, 30, True), (14, 22, -10, 0, 50, False)],
    [(12, 145, 5, 30, 25, False), (13, 125, -5, -80, 25, True), (11, 85, -10, 70, -20, False), (2, 115, 35, -70, -10, False), (6, 85, 10, -10, -25, False),
     (9, 90, 15, 40, 20, True), (3, 100, -60, -30, 35, False), (5, 70, 0, 110, 20, False)],
    [(13, 150, 0, -20, 25, False), (12, 130, 10, 80, 20, False), (4, 110, -20, -80, 0, True), (8, 95, 8, 50, -20, True), (7, 85, 0, -20, -25, False),
     (1, 110, 25, 70, 30, False), (10, 85, 10, -95, 25, False), (2, 90, -70, 10, 35, True), (11, 70, 20, 115, -5, True)],
]
for h, parts in enumerate(heaps, 1):
    rnd = random.Random(h * 17)
    canvas = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    shadow = Image.new('L', canvas.size, 0)
    ImageDraw.Draw(shadow).ellipse((CX - 165, CY - 45, CX + 165, CY + 85), fill=130)
    shadow = shadow.filter(ImageFilter.GaussianBlur(18))
    canvas.paste(Image.new('RGBA', canvas.size, (20, 14, 8, 255)), (0, 0), shadow)
    crumbs(canvas, rnd, 40)
    for n, height, turn, dx, dy, flip in parts:
        put(canvas, n, height, turn, CX + dx, CY + dy, flip, 0.82 if n in (12, 13) else 1.0)
    canvas.crop(canvas.getbbox()).save(out % h)
    print(h, canvas.getbbox())
