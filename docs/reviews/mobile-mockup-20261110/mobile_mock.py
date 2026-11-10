"""Phone landscape layout mock-up for the touch controls, built only from art already in the game.
iPhone 15 landscape: 852x393 pt, drawn at 2x (1704x786 px). Safe area in landscape: 59 pt left and right, 21 pt bottom.
Sizes follow docs/MOBILE_FEASIBILITY.md 5.2: stick base 130 pt, F button 68 pt, top words with 44 pt tap targets.
Usage: python mobile_mock.py <background 1704x786> <out_dir>
Writes mock_clean.png (what the player sees), mock_annotated.png (tap targets, zones, sizes) and mock_in_phone.png (in a phone outline)."""
import os
import sys

from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = "D:/GameDev/YellowBrickRoad"
UI = f"{ROOT}/Assets/_Project/Art/UI"
FONTS = f"{ROOT}/Assets/_Project/Localization/Fonts"
S = 2                       # px per pt
W, H = 852 * S, 393 * S
SAFE_L, SAFE_R, SAFE_B = 59 * S, 59 * S, 21 * S

bg = Image.open(sys.argv[1]).convert("RGBA").resize((W, H), Image.LANCZOS)
out = sys.argv[2]
os.makedirs(out, exist_ok=True)

zh = lambda pt: ImageFont.truetype(f"{FONTS}/LXGWWenKai-Medium.ttf", pt * S)
serif = lambda pt: ImageFont.truetype(f"{FONTS}/LibreBaskerville-Regular.ttf", pt * S)


def tinted(name, size, rgb, alpha):
    im = Image.open(f"{UI}/{name}.png").convert("RGBA").resize((size, size), Image.LANCZOS)
    a = im.getchannel("A").point(lambda v: v * alpha // 255)
    solid = Image.new("RGBA", im.size, rgb + (0,))
    solid.putalpha(a)
    return solid


def paste_c(dst, im, cx, cy):
    dst.alpha_composite(im, (int(cx - im.width / 2), int(cy - im.height / 2)))


def shadow_text(dst, xy, text, font, fill=(255, 250, 238, 255), anchor="la"):
    """Words over the picture: warm white with a soft dark halo, no plate (menu rule: words only)."""
    halo = Image.new("RGBA", dst.size, (0, 0, 0, 0))
    ImageDraw.Draw(halo).text(xy, text, font=font, fill=(20, 18, 12, 200), anchor=anchor, stroke_width=3 * S, stroke_fill=(20, 18, 12, 200))
    dst.alpha_composite(halo.filter(ImageFilter.GaussianBlur(4 * S)))
    ImageDraw.Draw(dst).text(xy, text, font=font, fill=fill, anchor=anchor)
    return ImageDraw.Draw(dst).textbbox(xy, text, font=font, anchor=anchor)


img = bg.copy()
boxes = []                  # (label, box) for the annotated version

# Left: floating stick (shown where the thumb landed). Base 130 pt, knob 56 pt, pushed up and right.
stick_c = (SAFE_L + 24 * S + 65 * S, H - SAFE_B - 20 * S - 65 * S)
paste_c(img, tinted("UI_Circle", 130 * S, (16, 22, 14), 115), *stick_c)
paste_c(img, tinted("UI_Ring", 130 * S, (255, 250, 236), 240), *stick_c)
paste_c(img, tinted("UI_Ring", 128 * S, (255, 250, 236), 160), *stick_c)
knob = Image.open(f"{UI}/UI_SliderKnob.png").convert("RGBA").resize((56 * S, 56 * S), Image.LANCZOS)
paste_c(img, knob, stick_c[0] + 24 * S, stick_c[1] - 20 * S)
boxes.append(("移动：左下浮动摇杆 130 pt，推到边缘自动跑", (stick_c[0] - 65 * S, stick_c[1] - 65 * S, stick_c[0] + 65 * S, stick_c[1] + 65 * S)))

# Right: F, the interact button, 68 pt, with the soft glow it has when something can be used.
f_c = (W - SAFE_R - 26 * S - 34 * S, H - SAFE_B - 30 * S - 34 * S)
paste_c(img, tinted("UI_Glow", 112 * S, (255, 236, 170), 150), *f_c)
paste_c(img, tinted("UI_Circle", 68 * S, (16, 22, 14), 120), *f_c)
paste_c(img, tinted("UI_Ring", 68 * S, (255, 250, 236), 230), *f_c)
d = ImageDraw.Draw(img)
d.text(f_c, "F", font=serif(32), fill=(255, 250, 238, 255), anchor="mm")
boxes.append(("交互 F：68 pt", (f_c[0] - 34 * S, f_c[1] - 34 * S, f_c[0] + 34 * S, f_c[1] + 34 * S)))

# The prompt the HUD already shows (F as the key picture), at about 1.4x its desktop size on the phone.
key = Image.open(f"{UI}/UI_KeyF.png").convert("RGBA").resize((24 * S, 24 * S), Image.LANCZOS)
px, py = W // 2, H - SAFE_B - 92 * S
label = "和蒙奇金人说话"
tw = ImageDraw.Draw(img).textlength(label, font=zh(17))
x0 = px - (24 * S + 8 * S + tw) / 2
img.alpha_composite(key, (int(x0), int(py - 12 * S)))
shadow_text(img, (x0 + 32 * S, py), label, zh(17), anchor="lm")

# Top: words only, 17 pt, each with a 44 pt tap target. Map and bag left, pause right.
top_y = 22 * S
b1 = shadow_text(img, (SAFE_L + 12 * S, top_y), "地图", zh(17), anchor="lm")
b2 = shadow_text(img, (b1[2] + 28 * S, top_y), "背包", zh(17), anchor="lm")
b3 = shadow_text(img, (W - SAFE_R - 12 * S, top_y), "暂停", zh(17), anchor="rm")


def tag(draw, xy, text, anchor="la"):
    if not text:
        return
    f = zh(10)
    bb = draw.textbbox(xy, text, font=f, anchor=anchor)
    draw.rounded_rectangle((bb[0] - 4 * S, bb[1] - 2 * S, bb[2] + 4 * S, bb[3] + 2 * S), radius=3 * S, fill=(18, 16, 12, 200))
    draw.text(xy, text, font=f, fill=(255, 230, 150, 255), anchor=anchor)


def target(b):
    cx, cy = (b[0] + b[2]) / 2, (b[1] + b[3]) / 2
    w = max(44 * S, b[2] - b[0] + 16 * S)
    return (cx - w / 2, cy - 22 * S, cx + w / 2, cy + 22 * S)


boxes.append(("地图、背包：点按区 44 pt", target(b1)))
boxes.append(("", target(b2)))
boxes.append(("暂停：点按区 44 pt", target(b3)))

clean = img.copy()
clean.convert("RGB").save(f"{out}/mock_clean.png")

# Annotated: the look zone, tap targets, safe area.
ann = img.copy()
over = Image.new("RGBA", ann.size, (0, 0, 0, 0))
o = ImageDraw.Draw(over)
o.rectangle((W // 2, 44 * S, W - SAFE_R, H - SAFE_B), fill=(120, 190, 255, 38), outline=(120, 190, 255, 200), width=S)
tag(o, (W // 2 + 14 * S, 54 * S), "右半屏拖动：转镜头（随时可看）")
o.rectangle((SAFE_L, 0, W - SAFE_R, H - SAFE_B), outline=(255, 120, 120, 200), width=S)
tag(o, (W // 2, H - SAFE_B + 4 * S), "红框：安全区，左右 59 pt（灵动岛、圆角），底 21 pt（横条）", anchor="ma")
for text, b in boxes:
    o.rectangle(b, outline=(255, 214, 90, 255), width=S)
    right = b[2] > W * 0.75
    tag(o, (b[2] if right else b[0], b[3] + 5 * S), text, anchor="ra" if right else "la")
tag(o, (W // 2, H - SAFE_B - 62 * S), "提示：现有 HUD 提示，字放大约 1.4 倍（17 pt）", anchor="mm")
ann.alpha_composite(over)
ann.convert("RGB").save(f"{out}/mock_annotated.png")

# In a phone outline, to judge sizes as on the device: black bezel, rounded screen, Dynamic Island on the left, home bar.
pad = 26 * S
ph = Image.new("RGBA", (W + 2 * pad, H + 2 * pad), (0, 0, 0, 0))
ImageDraw.Draw(ph).rounded_rectangle((0, 0, ph.width - 1, ph.height - 1), radius=72 * S, fill=(14, 14, 16, 255))
mask = Image.new("L", (W, H), 0)
ImageDraw.Draw(mask).rounded_rectangle((0, 0, W - 1, H - 1), radius=55 * S, fill=255)
screen = clean.copy()
screen.putalpha(mask)
ph.alpha_composite(screen, (pad, pad))
pd = ImageDraw.Draw(ph)
pd.rounded_rectangle((pad + 11 * S, pad + H / 2 - 63 * S, pad + 48 * S, pad + H / 2 + 63 * S), radius=19 * S, fill=(0, 0, 0, 255))
pd.rounded_rectangle((pad + W / 2 - 67 * S, pad + H - 9 * S, pad + W / 2 + 67 * S, pad + H - 4 * S), radius=3 * S, fill=(240, 240, 240, 220))
canvas = Image.new("RGB", (ph.width + 80, ph.height + 80), (236, 232, 224))
canvas.paste(ph, (40, 40), ph)
canvas.save(f"{out}/mock_in_phone.png")
print("ok", W, H)
