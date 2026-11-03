"""Line guides for Dorothy's new house (ART-231, ART-232, 2026-11-03, art pipeline).

Four orthographic elevations at one scale, drawn from the numbers the game already uses (Ch0GrayboxBuilder.BuildHouse,
house_build.py), for GPT to paint over without moving anything, as the lettering guides were; the same files serve to
check what comes back. 200 px per metre, ground line at y = 1300, the house's centre at x = 1024, no text.

    uv run --no-project --with pillow python SourceArt/tools/house_turnaround_guides.py

Why the walls are 2.80 m here and not the old 2.60 m: with a door head at 2.40 m and a 0.15 m lintel over it, a 28 degree
roof from 2.60 m drops its eave to 2.41 m, in front of the lintel. Walls of 2.80 m and the same 4.25 m ridge (25 degrees)
keep the eave's edge at 2.64 m, clear above the frame.
"""
import os

from PIL import Image, ImageDraw

OUT = "SourceArt/concept/ref/ART-231"
W, H, GROUND, CX, PPM = 2048, 1536, 1300, 1024, 200
HALF_X, HALF_Z = 3.6, 3.1
WALL, RIDGE, FLOOR = 2.8, 4.25, 0.25
EAVE_Z, EAVE_H, GABLE_X = 3.45, 2.64, 3.9
DOOR_X, DOOR_TOP, JAMB, LINTEL = 0.6, 2.40, 0.14, 2.55
WIN_Z, WIN_W, WIN_LOW, WIN_HIGH, WIN_FRAME = 0.3, 1.0, 1.1, 1.9, 0.12
STEP_X, STEP_OUT = 0.8, 0.55
CHIMNEY_X, CHIMNEY_Z, CHIMNEY_HALF, CHIMNEY_TOP = 2.7, 1.0, 0.35, 5.0
BACK, LINE, WALLS, ROOF, STONE, HOLE, TRIM = (205, 205, 205), (30, 30, 30), (178, 160, 136), (150, 128, 104), (160, 158, 150), (14, 12, 10), (196, 176, 146)


def px(u, h):
    return (CX + u * PPM, GROUND - h * PPM)


def rect(d, u0, h0, u1, h1, fill):
    a, b = px(min(u0, u1), max(h0, h1)), px(max(u0, u1), min(h0, h1))
    d.rectangle([a, b], fill=fill, outline=LINE, width=3)


def poly(d, points, fill):
    pts = [px(*p) for p in points]
    d.polygon(pts, fill=fill)
    d.line(pts + pts[:1], fill=LINE, width=3)


def long_wall(side):
    """side -1: the front, door wall (viewer outside it, +x to the right); +1: the back (+x to the left)."""
    im = Image.new("RGB", (W, H), BACK)
    d = ImageDraw.Draw(im)
    chimney = CHIMNEY_X if side < 0 else -CHIMNEY_X
    if side < 0:      # behind the ridge from the front, in front of the back slope from behind
        rect(d, chimney - CHIMNEY_HALF, RIDGE - 0.5, chimney + CHIMNEY_HALF, CHIMNEY_TOP, STONE)
    rect(d, -GABLE_X, EAVE_H, GABLE_X, RIDGE, ROOF)
    if side > 0:
        rect(d, chimney - CHIMNEY_HALF, 3.6, chimney + CHIMNEY_HALF, CHIMNEY_TOP, STONE)
    rect(d, -HALF_X, FLOOR, HALF_X, EAVE_H, WALLS)
    rect(d, -HALF_X, 0, HALF_X, FLOOR, STONE)
    if side < 0:
        rect(d, -DOOR_X - JAMB, FLOOR, DOOR_X + JAMB, LINTEL, TRIM)
        rect(d, -DOOR_X, FLOOR, DOOR_X, DOOR_TOP, HOLE)
        rect(d, -STEP_X, 0, STEP_X, FLOOR, TRIM)
    return im


def gable(side):
    """side -1: the left gable, seen from outside it, the back wall on the image's left; +1: the right gable, the back wall on the image's right."""
    im = Image.new("RGB", (W, H), BACK)
    d = ImageDraw.Draw(im)
    back = side     # image direction of the back wall
    chimney = back * CHIMNEY_Z
    rect(d, chimney - CHIMNEY_HALF, 3.4, chimney + CHIMNEY_HALF, CHIMNEY_TOP, STONE)
    poly(d, [(-EAVE_Z, EAVE_H), (0, RIDGE + 0.1), (EAVE_Z, EAVE_H), (EAVE_Z, EAVE_H - 0.12), (0, RIDGE - 0.08), (-EAVE_Z, EAVE_H - 0.12)], ROOF)
    poly(d, [(-HALF_Z, FLOOR), (HALF_Z, FLOOR), (HALF_Z, WALL), (0, RIDGE - 0.08), (-HALF_Z, WALL)], WALLS)
    rect(d, -HALF_Z, 0, HALF_Z, FLOOR, STONE)
    u = back * WIN_Z
    rect(d, u - WIN_W / 2 - WIN_FRAME, WIN_LOW - WIN_FRAME, u + WIN_W / 2 + WIN_FRAME, WIN_HIGH + WIN_FRAME, TRIM)
    rect(d, u - WIN_W / 2, WIN_LOW, u + WIN_W / 2, WIN_HIGH, HOLE)
    rect(d, -back * HALF_Z, 0, -back * (HALF_Z + STEP_OUT), FLOOR, TRIM)
    return im


def door():
    """The door leaf, at 640 px per metre: 1.23 x 2.17 m, one straight-edged rectangle."""
    im = Image.new("RGB", (1024, 1536), BACK)
    d = ImageDraw.Draw(im)
    w, h = 1.23 * 640, 2.17 * 640
    d.rectangle([(1024 - w) / 2, (1536 - h) / 2, (1024 + w) / 2, (1536 + h) / 2], fill=TRIM, outline=LINE, width=3)
    return im


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    long_wall(-1).save(f"{OUT}/GUIDE_front.png")
    long_wall(1).save(f"{OUT}/GUIDE_back.png")
    gable(-1).save(f"{OUT}/GUIDE_left.png")
    gable(1).save(f"{OUT}/GUIDE_right.png")
    door().save(f"{OUT}/GUIDE_door.png")
