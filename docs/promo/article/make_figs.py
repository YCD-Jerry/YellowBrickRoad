"""Typeset the X article figures with the game's own fonts (no generated lettering).

Usage:  python docs/promo/article/make_figs.py <repo root>
Writes only into docs/promo/article/: cover_zh.png, team_zh.png, team_en.png
Fonts (OFL): LXGW WenKai, Noto Sans SC, Libre Baskerville from Assets/_Project/Localization/Fonts.
"""
import sys, os
from PIL import Image, ImageDraw, ImageFont, ImageFilter

ROOT = sys.argv[1] if len(sys.argv) > 1 else "."
FONTS = os.path.join(ROOT, "Assets/_Project/Localization/Fonts")
OUT = os.path.join(ROOT, "docs/promo/article")
KAI = os.path.join(FONTS, "LXGWWenKai-Medium.ttf")
SANS = os.path.join(FONTS, "NotoSansSC-Regular.otf")
SERIF = os.path.join(FONTS, "LibreBaskerville-Regular.ttf")

INK = (20, 33, 61)        # #14213D, ink indigo (same as ART-359 A)
POPPY = (200, 50, 43)     # #C8322B, poppy red accent
EMERALD = (31, 122, 88)
PAPER = (251, 247, 238)
LINE = (214, 204, 184)
MUTED = (96, 104, 122)


def font(path, size):
    return ImageFont.truetype(path, size)


def text_w(draw, s, f, spacing=0):
    if spacing == 0:
        return draw.textlength(s, font=f)
    return sum(draw.textlength(c, font=f) for c in s) + spacing * (len(s) - 1)


def draw_runs(draw, x, y, runs, spacing=0):
    """runs: list of (text, font, colour). Draws left to right from x, baseline-aligned top y."""
    for s, f, col in runs:
        if spacing == 0:
            draw.text((x, y), s, font=f, fill=col)
            x += draw.textlength(s, font=f)
        else:
            for c in s:
                draw.text((x, y), c, font=f, fill=col)
                x += draw.textlength(c, font=f) + spacing
    return x


def runs_w(draw, runs, spacing=0):
    return sum(text_w(draw, s, f, spacing) for s, f, _ in runs) + (spacing if spacing else 0) * (len(runs) - 1)


# ---------------------------------------------------------------- cover
def cover_zh():
    plate = Image.open(os.path.join(ROOT, "SourceArt/concept/promo/ART-359_cover_plate_v1.png")).convert("RGB")
    W, H = 2400, 1351
    im = plate.resize((W, H), Image.LANCZOS).filter(ImageFilter.UnsharpMask(radius=1.2, percent=40, threshold=2))
    s = W / 1672.0  # scale from the 1672-wide plate, where the safe text box is x 423-1264, y 170-364
    d = ImageDraw.Draw(im)
    cx = W / 2 + 10 * s

    f1 = font(SANS, int(26 * s))
    f2 = font(KAI, int(78 * s))
    f3 = font(SANS, int(29 * s))
    f4 = font(SANS, int(22 * s))

    y = 168 * s
    l1 = "十五天 · 二十多个 AI · 一个 3D 绘本游戏"
    w = text_w(d, l1, f1, spacing=int(7 * s))
    draw_runs(d, cx - w / 2, y, [(l1, f1, INK)], spacing=int(7 * s))

    y += 52 * s
    l2 = [("不会写代码", f2, POPPY), ("的游戏制作人", f2, INK)]
    w = runs_w(d, l2)
    draw_runs(d, cx - w / 2, y, l2)

    y += 112 * s
    l3 = "代码交给 AI，我只负责试玩、拍板和付钱"
    w = text_w(d, l3, f3)
    d.text((cx - w / 2, y), l3, font=f3, fill=INK)

    y += 54 * s
    l4 = "雷霆俊叶 @leitingjunye"
    w = text_w(d, l4, f4)
    d.text((cx - w / 2, y), l4, font=f4, fill=INK)

    im.save(os.path.join(OUT, "cover_zh.png"), optimize=True)
    # crop checks: X may show the cover at 5:2 or 16:9
    h52 = int(W / 2.5)
    top = (H - h52) // 2
    im.crop((0, top, W, top + h52)).resize((1200, 480), Image.LANCZOS).save(os.path.join(OUT, "_check_cover_zh_5x2.png"))
    im.resize((400, 225), Image.LANCZOS).save(os.path.join(OUT, "_check_cover_zh_thumb.png"))


# ---------------------------------------------------------------- team chart
# Phone first: X shows article images at screen width (about 375 pt), so the
# canvas is 1200 wide and the smallest text is about 1/45 of the width.
TEAM = {
    "zh": dict(
        title="一个人，二十多个 Claude 会话",
        sub="每个文件只有一个主人",
        me=("我 · 制作人", "试玩 · 定标准 · 拍板 · 付钱"),
        boss=("总指挥", "审核 · 派活 · 不动手"),
        outside=[("GPT", "只画图"), ("Tripo", "生成角色模型")],
        groups=[
            ("章节", "序章 · 第一章 … 第八章", "每章一个会话"),
            ("共用脚本", "一个会话", "要改先问总指挥"),
            ("美术", "流水线 · 建模 · 审查", "把图变成模型"),
            ("声音", "音效", "环境声、脚步、音乐"),
            ("发布", "构建 · 网页 · 托管", "Windows 版和网页版"),
            ("宣发", "展示片 · 动画 · 长文", "包括你在读的这篇"),
        ],
        rules=["编辑器只有一台：排队用，锁有期限", "所有决定写进规则文件"],
        sign="雷霆俊叶 @leitingjunye",
        fh=KAI, fb=SANS, k=1.0,
    ),
    "en": dict(
        title="One person, twenty-odd Claude sessions",
        sub="Every file has exactly one owner",
        me=("Me · producer", "playtest · set the bar · decide · pay"),
        boss=("Commander", "reviews · dispatches · never builds"),
        outside=[("GPT", "draws only"), ("Tripo", "character models")],
        groups=[
            ("Chapters", "Prologue · Ch 1 … Ch 8", "one session each"),
            ("Shared code", "one session", "others ask first"),
            ("Art", "pipeline · modelling · review", "drawings into models"),
            ("Audio", "sound", "ambience, steps, music"),
            ("Release", "builds · web · hosting", "Windows and web"),
            ("Promo", "showreel · film · articles", "including this one"),
        ],
        rules=["One editor: queue for it, every lock has a deadline", "Every decision goes into the rules file"],
        sign="Jerry @ycdjry",
        fh=SERIF, fb=SANS, k=0.86,
    ),
}


def rbox(d, xy, fill, outline, width=2, r=16, dash=False):
    if not dash:
        d.rounded_rectangle(xy, radius=r, fill=fill, outline=outline, width=width)
        return
    d.rectangle(xy, fill=fill)
    x0, y0, x1, y1 = xy
    seg, gap = 12, 8
    for x in range(int(x0), int(x1), seg + gap):
        d.line((x, y0, min(x + seg, x1), y0), fill=outline, width=width)
        d.line((x, y1, min(x + seg, x1), y1), fill=outline, width=width)
    for y in range(int(y0), int(y1), seg + gap):
        d.line((x0, y, x0, min(y + seg, y1)), fill=outline, width=width)
        d.line((x1, y, x1, min(y + seg, y1)), fill=outline, width=width)


def centered(d, cx, y, s, f, col):
    d.text((cx - d.textlength(s, font=f) / 2, y), s, font=f, fill=col)


def fit(d, s, path, size, maxw):
    f = font(path, size)
    while d.textlength(s, font=f) > maxw and size > 10:
        size -= 1
        f = font(path, size)
    return f


def team(lang):
    t = TEAM[lang]
    k = t["k"]
    W, M = 1200, 40
    H = 1560
    im = Image.new("RGB", (W, H), PAPER)
    d = ImageDraw.Draw(im)
    cx = W / 2

    fT = fit(d, t["title"], t["fh"], int(62 * k) if lang == "zh" else 54, W - 2 * M)
    centered(d, cx, 48, t["title"], fT, INK)
    centered(d, cx, 138, t["sub"], font(t["fb"], 34), POPPY)

    # me
    bw, bh = 760, 140
    y0 = 220
    rbox(d, (cx - bw / 2, y0, cx + bw / 2, y0 + bh), (255, 255, 255), POPPY, width=4)
    centered(d, cx, y0 + 18, t["me"][0], font(t["fh"], 46), POPPY)
    centered(d, cx, y0 + 84, t["me"][1], fit(d, t["me"][1], t["fb"], 32, bw - 40), INK)

    # commander between GPT and Tripo
    y1 = y0 + bh + 60
    d.line((cx, y0 + bh, cx, y1), fill=INK, width=4)
    cw, ow, sg = 500, 270, 40
    rbox(d, (cx - cw / 2, y1, cx + cw / 2, y1 + bh), INK, INK)
    centered(d, cx, y1 + 18, t["boss"][0], font(t["fh"], 46), PAPER)
    centered(d, cx, y1 + 84, t["boss"][1], fit(d, t["boss"][1], t["fb"], 30, cw - 30), (226, 230, 240))
    for i, (name, desc) in enumerate(t["outside"]):
        ox = cx - cw / 2 - sg - ow if i == 0 else cx + cw / 2 + sg
        oy = y1 + 10
        rbox(d, (ox, oy, ox + ow, oy + bh - 20), PAPER, MUTED, width=3, dash=True)
        centered(d, ox + ow / 2, oy + 14, name, font(t["fh"], 40), EMERALD)
        centered(d, ox + ow / 2, oy + 72, desc, fit(d, desc, t["fb"], 30, ow - 24), MUTED)
        xa, xb = (ox + ow, cx - cw / 2) if i == 0 else (cx + cw / 2, ox)
        for x in range(int(xa) + 4, int(xb) - 4, 12):
            d.line((x, y1 + bh / 2, x + 6, y1 + bh / 2), fill=MUTED, width=3)

    # groups: 2 columns x 3 rows on a bus
    gw, gh, gap, vg = 540, 196, 40, 32
    gx0 = cx - (2 * gw + gap) / 2
    bus = y1 + bh + 50
    gy = bus + 40
    d.line((cx, y1 + bh, cx, bus), fill=INK, width=4)
    d.line((gx0 + gw / 2, bus, gx0 + gap + 1.5 * gw, bus), fill=INK, width=4)
    for c in range(2):
        x = gx0 + c * (gw + gap) + gw / 2
        d.line((x, bus, x, gy + 2 * (gh + vg)), fill=LINE if c >= 0 else INK, width=4)
        d.line((x, bus, x, gy), fill=INK, width=4)
    fG, fR = font(t["fh"], 44), None
    for i, (name, who, what) in enumerate(t["groups"]):
        c, r = i % 2, i // 2
        x = gx0 + c * (gw + gap)
        y = gy + r * (gh + vg)
        rbox(d, (x, y, x + gw, y + gh), (255, 255, 255), LINE, width=3)
        d.text((x + 32, y + 22), name, font=fG, fill=INK)
        d.text((x + 32, y + 88), who, font=fit(d, who, t["fb"], 33, gw - 64), fill=POPPY)
        d.text((x + 32, y + 138), what, font=fit(d, what, t["fb"], 30, gw - 64), fill=MUTED)

    ry = gy + 3 * gh + 2 * vg + 50
    for j, rule in enumerate(t["rules"]):
        centered(d, cx, ry + j * 52, rule, fit(d, rule, t["fb"], 32, W - 2 * M), INK)
    centered(d, cx, H - 66, t["sign"], font(t["fb"], 28), MUTED)

    im.save(os.path.join(OUT, f"team_{lang}.png"), optimize=True)
    # what a 375 pt wide phone shows, at 1 px per pt
    im.resize((375, int(H * 375 / W)), Image.LANCZOS).save(os.path.join(OUT, f"_check_team_{lang}_phone.png"))


if __name__ == "__main__":
    cover_zh()
    team("zh")
    team("en")
    print("ok")
