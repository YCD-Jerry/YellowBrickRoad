"""Chapter 1's wheat: the grass atlas (grass_atlas.py) turned ripe gold, for the fields along the yellow brick road
(ART-120c: golden fields between the Munchkins' farms). Same layout and alpha, so YBR/OzGrass and GrassField use it
unchanged; only the colour moves: green blades become straw gold, darker at the root.

    uv run --no-project --with pillow --with numpy python SourceArt/tools/wheat_atlas.py
"""
import os

import numpy as np
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SOURCE = os.path.join(ROOT, "Assets", "_Project", "Art", "Environment", "Ch1", "T_OzGrassAtlas.png")
TARGET = os.path.join(ROOT, "Assets", "_Project", "Art", "Environment", "Ch1", "T_OzWheatAtlas.png")

image = np.asarray(Image.open(SOURCE).convert("RGBA")).astype(np.float32) / 255.0
rgb, alpha = image[..., :3], image[..., 3:]
# Brightness from the grass, colour from a straw ramp: shadowed ochre to sunlit pale gold.
light = rgb.mean(axis=2, keepdims=True)
light = (light - light.min()) / max(1e-6, light.max() - light.min())
dark = np.array([0.55, 0.38, 0.10])
bright = np.array([1.00, 0.86, 0.42])
gold = dark + (bright - dark) * light
out = np.concatenate([gold, alpha], axis=2)
Image.fromarray((out * 255).clip(0, 255).astype(np.uint8), "RGBA").save(TARGET)
print("wrote", TARGET)
