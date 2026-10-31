"""The Scarecrow's face atlas with room for his nose (2026-10-31, the user: the eyes and smile sat under his nose).

GPT's ART-132F atlas (4 x 3 faces, each cell about 362 px square) draws the mouth just under the eyes, the way a
face without a nose looks. The Tripo Scarecrow has a big cone nose in the middle of the sack, so on his head the
eyes, the nose and the mouth fought for the same spot. This keeps every brow, eye and cheek where GPT drew it and
moves only the mouth down by MOUTH_DROP px, in a cell made that much taller (so the atlas is 1448 x 1356 and a cell
362 x 452). OzProps places the decal at the same px-to-metre scale both ways (no squash), eyes above the nose tip,
mouth below it.

The mouth of a cell is every dark shape whose centre lies in the middle strip (x 125-237 of the cell) and below
y 200: the eyes sit either side of that strip and the brows above it.

    uv run --no-project --with pillow --with numpy --with scipy python SourceArt/tools/scarecrow_face_atlas.py
"""
import numpy as np
from PIL import Image
from scipy import ndimage

SOURCE = "SourceArt/concept/ART-132F_scarecrow_face_atlas_v1.png"
TARGET = "Assets/_Project/Art/Characters/Scarecrow/T_ScarecrowFaces.png"
COLUMNS, ROWS = 4, 3
MOUTH_DROP = 90


def main():
    src = np.asarray(Image.open(SOURCE).convert("RGB")).astype(np.uint8)
    h, w, _ = src.shape
    cw, ch = w // COLUMNS, h // ROWS
    out_h = ch + MOUTH_DROP
    # GPT's paper is not quite white; fill with it so the moved mouth leaves no lighter patch behind.
    paper = np.median(src.reshape(-1, 3), axis=0).astype(np.uint8)
    out = np.empty((out_h * ROWS, cw * COLUMNS, 3), np.uint8)
    out[:] = paper
    for row in range(ROWS):
        for col in range(COLUMNS):
            cell = src[row * ch:(row + 1) * ch, col * cw:(col + 1) * cw].copy()
            dark = cell.astype(int).sum(axis=2) < 3 * 150
            labels, count = ndimage.label(dark)
            mouth = np.zeros_like(dark)
            for i, (cy, cx) in enumerate(ndimage.center_of_mass(dark, labels, range(1, count + 1)), start=1):
                if 125 <= cx <= 237 and cy > 200:
                    mouth |= labels == i
            # The mouth with its soft edge: a few px round the dark core.
            soft = ndimage.binary_dilation(mouth, iterations=4)
            moved = np.empty((out_h, cw, 3), np.uint8)
            moved[:] = paper
            ys, xs = np.nonzero(soft)
            moved[ys + MOUTH_DROP, xs] = cell[ys, xs]
            cell[soft] = paper
            target = np.empty((out_h, cw, 3), np.uint8)
            target[:] = paper
            target[:ch] = cell
            target = np.minimum(target, moved)
            out[row * out_h:(row + 1) * out_h, col * cw:(col + 1) * cw] = target
            print(f"cell {row},{col}: mouth {int(mouth.sum())} px")
    Image.fromarray(out).save(TARGET)
    print("wrote", TARGET, out.shape[1], "x", out.shape[0])


if __name__ == "__main__":
    main()
