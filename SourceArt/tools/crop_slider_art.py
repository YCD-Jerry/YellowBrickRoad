"""Crop Codex's slider art to the visible rail so the three layers line up in Unity:
UI_SliderTrack (ART-101 v3 recessed gold trough), UI_SliderFill (ART-099 emerald rail, revealed
left to right by value), UI_SliderKnob (ART-100 silver handle)."""
import os
from PIL import Image

os.chdir(r"D:\GameDev\YellowBrickRoad")
C = "SourceArt/concept/"
O = "Assets/_Project/Art/UI/"


def bbox(im):
    return im.getchannel("A").point(lambda a: 255 if a > 10 else 0).getbbox()


track = Image.open(C + "ART-101_slider_recessed_gold_track_v3.png").convert("RGBA")
fill = Image.open(C + "ART-099_slider_emerald_track_v1.png").convert("RGBA")
# Both rails share one canvas; crop them to the union of their outlines so they stay aligned.
a, b = bbox(track), bbox(fill)
box = (min(a[0], b[0]), min(a[1], b[1]), max(a[2], b[2]), max(a[3], b[3]))
track.crop(box).save(O + "UI_SliderTrack.png")
fill.crop(box).save(O + "UI_SliderFill.png")

knob = Image.open(C + "ART-100_slider_silver_handle_v1.png").convert("RGBA")
k = bbox(knob)
side = max(k[2] - k[0], k[3] - k[1])
cx, cy = (k[0] + k[2]) // 2, (k[1] + k[3]) // 2
knob = knob.crop((cx - side // 2, cy - side // 2, cx + side // 2, cy + side // 2)).resize((512, 512), Image.LANCZOS)
knob.save(O + "UI_SliderKnob.png")
print("rail", box, (box[2] - box[0], box[3] - box[1]), "ratio", round((box[2] - box[0]) / (box[3] - box[1]), 2))
