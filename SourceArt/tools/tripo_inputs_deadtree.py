"""ART-234's views ready for Tripo (2026-11-04): the tree's end-on views brought to its side views' scale, the stump's as they are.

The butt and tip were painted at 400 px per metre on the guide, the sides at 100, so the end-on views shrink to a quarter around the trunk's
axis, on their own background. Which end goes where: seen from the tree's left (the same as the Tin Woodman's left view), it is the far end
of side_a, the tip; from its right, the butt.

    uv run --no-project --with pillow python SourceArt/tools/tripo_inputs_deadtree.py
"""
import os
import shutil

from PIL import Image

C = "SourceArt/concept/"
TREE, STUMP = "SourceArt/tripo/deadtree_v3/input", "SourceArt/tripo/deadtree_stump_v3/input"
os.makedirs(TREE, exist_ok=True)
os.makedirs(STUMP, exist_ok=True)
shutil.copy(C + "ART-234_deadtree_v3_side_a.png", TREE + "/front.png")
shutil.copy(C + "ART-234_deadtree_v3_side_b.png", TREE + "/back.png")
for src, dst in (("tip", "left"), ("butt", "right")):
    im = Image.open(C + f"ART-234_deadtree_v3_{src}.png").convert("RGB")
    small = im.resize((im.width // 4, im.height // 4), Image.LANCZOS)
    out = Image.new("RGB", im.size, im.getpixel((5, 5)))
    out.paste(small, ((im.width - small.width) // 2, (im.height - small.height) // 2))
    out.save(f"{TREE}/{dst}.png")
for name in ("front", "right", "back", "left"):
    shutil.copy(C + f"ART-234_stump_v3_{name}.png", f"{STUMP}/{name}.png")
