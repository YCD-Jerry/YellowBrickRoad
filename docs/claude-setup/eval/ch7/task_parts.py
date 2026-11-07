# N-228: placeholder parts cut from the approved target pictures (ART-341 stoke, ART-342 scrub, ART-344 trash) until ART-349/350 come:
# the copper beads (lit, dark), a log, the log pile, the hearth with its fire turned down, the fire on its own, a glint. Writes to ch7eval/parts/ (and with
# "assets" also to Art/UI/Chores/Task/). Each mask is soft-edged; the fire's alpha comes from its own light (bright on the dark hearth).
import os, sys, math
from PIL import Image, ImageDraw, ImageFilter, ImageChops

ROOT = 'D:/GameDev/YellowBrickRoad/'
SRC = ROOT + 'SourceArt/concept/'
OUT = ['D:/GameDev/_wip/ch7eval/parts/'] + ([ROOT + 'Assets/_Project/Art/UI/Chores/Task/'] if 'assets' in sys.argv else [])
for o in OUT:
    os.makedirs(o, exist_ok=True)

stoke = Image.open(SRC + 'ART-341_ch7_task_stoke_v1.png').convert('RGB')


def save(im, name):
    for o in OUT:
        im.save(o + name + '.png')
    print(name, im.size)


def cut(src, box, mask_fn, feather=3):
    """The box of src, alpha from mask_fn(draw, w, h) drawn in white on black, softened."""
    piece = src.crop(box).convert('RGBA')
    w, h = piece.size
    mask = Image.new('L', (w, h), 0)
    mask_fn(ImageDraw.Draw(mask), w, h)
    if feather:
        mask = mask.filter(ImageFilter.GaussianBlur(feather))
    piece.putalpha(mask)
    return piece


# The beads: two lit (left), one dark (right), at y about 955 under the hearth.
def bead(cx, cy, r=24):
    return cut(stoke, (cx - r - 6, cy - r - 6, cx + r + 6, cy + r + 6), lambda d, w, h: d.ellipse((6, 6, w - 6, h - 6), fill=255), feather=1.2)


save(bead(697, 955), 'T_Task_BeadLit')
save(bead(833, 955), 'T_Task_BeadDark')

# One log: the lifted one, a rotated rectangle about its centre (it leans up to the right ~ 28 degrees).
def log_mask(d, w, h):
    cx, cy, half_l, half_t, ang = w / 2, h / 2, 128, 52, math.radians(-29)
    pts = []
    for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
        x, y = sx * half_l, sy * half_t
        pts.append((cx + x * math.cos(ang) - y * math.sin(ang), cy + x * math.sin(ang) + y * math.cos(ang)))
    d.polygon(pts, fill=255)


log = cut(stoke, (210, 490, 490, 690), log_mask)
# Turned level, so the panel can turn it as it likes.
log = log.rotate(-29, resample=Image.BICUBIC, expand=True)
save(log.crop(log.getbbox()), 'T_Task_Log')

# The pile, bottom left: a polygon round the stacked logs.
pile = cut(stoke, (20, 700, 360, 960), lambda d, w, h: d.polygon([(10, 200), (60, 120), (95, 30), (170, 18), (265, 60), (330, 150), (335, 215), (250, 250), (130, 250), (10, 240)], fill=255))
save(pile, 'T_Task_LogPile')

# The fire alone: its own light makes its alpha (bright on the dark hearth), only inside a soft oval round the flames.
fire_box = (560, 560, 1020, 830)
fire = stoke.crop(fire_box)
w, h = fire.size
# Fire, not wood: bright and much redder than blue (the logs are brown, lum under ~140).
alpha = Image.new('L', (w, h), 0)
fp, ap = fire.load(), alpha.load()
for y in range(h):
    for x in range(w):
        r, g, b = fp[x, y]
        lum = 0.3 * r + 0.59 * g + 0.11 * b
        k = max(0.0, min(1.0, (lum - 135) / 70)) * max(0.0, min(1.0, (r - b - 90) / 60))
        ap[x, y] = int(255 * k)
oval = Image.new('L', (w, h), 0)
ImageDraw.Draw(oval).ellipse((10, 0, w - 10, h - 20), fill=255)
oval = oval.filter(ImageFilter.GaussianBlur(24))
alpha = ImageChops.multiply(alpha, oval)
flame = fire.convert('RGBA')
flame.putalpha(alpha)
save(flame, 'T_Task_Fire')

# The hearth: the opening (pot, grate, stones), the pile, lifted log and beads outside it; the fire turned down to embers; soft edges to sit on the blurred hearth.
hx0, hy0, hx1, hy1 = 470, 200, 1180, 905
hearth = stoke.crop((hx0, hy0, hx1, hy1)).convert('RGBA')
hw, hh = hearth.size
# Turn the flames down: where the fire's alpha is, blend toward a dark ember red, so the fire layer can grow from nothing.
fa = Image.new('L', (hw, hh), 0)
fa.paste(alpha, (fire_box[0] - hx0, fire_box[1] - hy0))
fa = fa.point(lambda v: 255 if v > 24 else 0).filter(ImageFilter.MaxFilter(9)).filter(ImageFilter.GaussianBlur(5))
ember = Image.new('RGBA', (hw, hh), (74, 30, 14, 255))
hearth = Image.composite(ember, hearth, fa)
edge = Image.new('L', (hw, hh), 0)
ImageDraw.Draw(edge).rectangle((30, 20, hw - 30, hh - 30), fill=255)
edge = edge.filter(ImageFilter.GaussianBlur(18))
hearth.putalpha(edge)
save(hearth, 'T_Task_Hearth')

# A four-point glint, warm white, for a spot scrubbed clean (until ART-346).
S = 160
glint = Image.new('RGBA', (S, S), (0, 0, 0, 0))
px = glint.load()
for y in range(S):
    for x in range(S):
        dx, dy = (x - S / 2) / (S / 2), (y - S / 2) / (S / 2)
        r = math.hypot(dx, dy)
        ray = max(math.exp(-(dx * 14) ** 2) * max(0, 1 - abs(dy)), math.exp(-(dy * 14) ** 2) * max(0, 1 - abs(dx)))
        core = math.exp(-(r * 5) ** 2)
        a = min(1.0, ray * 0.9 + core)
        px[x, y] = (255, 246, 222, int(255 * a))
save(glint, 'T_Task_Glint')

# Sweep (ART-343 v2, real rubbish): three heaps on the dark floor and what lies in the dustpan. Alpha: an oval round each, times "not the floor" (the
# floor is a dark grey-brown; the rubbish is lighter or more coloured), so the scattered bits keep their own edges.
sweep = Image.open(SRC + 'ART-343_ch7_task_sweep_v2.png').convert('RGB')


def heap(box, name, inset=(8, 8, 8, 8)):
    piece = sweep.crop(box)
    w, h = piece.size
    oval = Image.new('L', (w, h), 0)
    ImageDraw.Draw(oval).ellipse((inset[0], inset[1], w - inset[2], h - inset[3]), fill=255)
    oval = oval.filter(ImageFilter.GaussianBlur(10))
    own = Image.new('L', (w, h), 0)
    pp, op = piece.load(), own.load()
    for y in range(h):
        for x in range(w):
            r, g, b = pp[x, y]
            lum = 0.3 * r + 0.59 * g + 0.11 * b
            chroma = max(r, g, b) - min(r, g, b)
            op[x, y] = int(255 * max(0.0, min(1.0, max((lum - 58) / 40, (chroma - 14) / 30))))
    own = own.filter(ImageFilter.GaussianBlur(0.8))
    a = ImageChops.multiply(own, oval)
    out = piece.convert('RGBA')
    out.putalpha(a)
    save(out.crop(out.getbbox()), name)


heap((280, 245, 540, 420), 'T_Task_Rubbish1')
heap((130, 435, 395, 610), 'T_Task_Rubbish2')
heap((65, 635, 335, 815), 'T_Task_Rubbish3')
