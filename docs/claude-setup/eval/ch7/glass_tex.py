# N-217 (commander's review): an old amber glass pane for the maze's glass walls, 1024x1024 RGBA, laid on each face of the pane.
# Amber about 42% opaque; two soft diagonal glints; a faint ripple of old glass; small bubbles; darker towards the frame.
import math, random
from PIL import Image, ImageDraw, ImageFilter

S = 1024
random.seed(1900)
out = 'D:/GameDev/YellowBrickRoad/Assets/_Project/Art/Graybox/Ch7_MazeGlass.png'

base = (226, 168, 72)
rgb = Image.new('RGB', (S, S), base)
alpha = Image.new('L', (S, S), int(255 * 0.42))
px = rgb.load(); pa = alpha.load()
for y in range(S):
    for x in range(S):
        # Old glass ripples a little: broad soft bands, slightly wavy.
        r = math.sin((x * 0.018) + math.sin(y * 0.011) * 1.6) * 0.5 + 0.5
        k = 0.92 + 0.12 * r
        # Darker and denser towards the edges (the frame's shade, thicker glass at the rim).
        edge = min(x, y, S - 1 - x, S - 1 - y) / (S * 0.5)
        rim = max(0.0, 1.0 - edge / 0.12)
        c = tuple(min(255, int(v * k * (1 - 0.25 * rim))) for v in base)
        px[x, y] = c
        pa[x, y] = min(255, int(255 * (0.42 + 0.06 * r + 0.18 * rim)))

# Two diagonal glints: soft bright bands running up to the right, one wide and one narrow.
glint = Image.new('L', (S, S), 0)
d = ImageDraw.Draw(glint)
for (offset, width, level) in ((-260, 120, 175), (-60, 46, 220), (330, 70, 140)):
    d.polygon([(offset, S), (offset + width, S), (offset + width + S * 0.75, 0), (offset + S * 0.75, 0)], fill=level)
glint = glint.filter(ImageFilter.GaussianBlur(18))
light = Image.new('RGB', (S, S), (255, 244, 210))
rgb = Image.composite(light, rgb, glint)
alpha = Image.eval(Image.merge('L', [alpha]).point(lambda v: v), lambda v: v)
ga = glint.point(lambda v: int(v * 0.8))
alpha = Image.fromarray(None) if False else alpha
a2 = alpha.load(); g2 = ga.load()
for y in range(S):
    for x in range(S):
        a2[x, y] = min(255, a2[x, y] + g2[x, y])

# Bubbles: small rings with a bright edge, a few larger.
bub = Image.new('RGBA', (S, S), (0, 0, 0, 0))
bd = ImageDraw.Draw(bub)
for n in range(170):
    x, y = random.randint(20, S - 20), random.randint(20, S - 20)
    r = random.choice([2, 2, 3, 3, 4, 5, 7])
    bd.ellipse((x - r, y - r, x + r, y + r), outline=(255, 250, 225, 170), width=1)
    bd.point((x - r * 0.4, y - r * 0.4), fill=(255, 255, 240, 220))
rgba = rgb.convert('RGBA'); rgba.putalpha(alpha)
rgba = Image.alpha_composite(rgba, bub)
rgba.save(out)
print('written', out)
