# N-194: ART-322 (the dirty pot) laid exactly over ART-321 v1n: trimmed to its own pot, scaled to the clean pot's box, placed there,
# the overlap of the two shapes measured, then the clean pot's alpha used for both so a wipe never shows an edge. Writes v1n and the game textures.
from PIL import Image, ImageChops

ROOT = 'D:/GameDev/YellowBrickRoad/'
clean = Image.open(ROOT + 'SourceArt/concept/ART-321_ch7_pot_clean_v1n.png').convert('RGBA')
dirty = Image.open(ROOT + 'SourceArt/concept/ART-322_ch7_pot_dirty_v1.png').convert('RGBA')

ca = clean.split()[3]
cbox = ca.point(lambda v: 255 if v > 8 else 0).getbbox()
da = dirty.split()[3].point(lambda v: 0 if v < 8 else v)
dirty.putalpha(da)
dbox = da.point(lambda v: 255 if v > 8 else 0).getbbox()
part = dirty.crop(dbox).resize((cbox[2] - cbox[0], cbox[3] - cbox[1]), Image.LANCZOS)
laid = Image.new('RGBA', clean.size, (0, 0, 0, 0))
laid.paste(part, cbox[:2])

cm = ca.point(lambda v: 255 if v > 128 else 0)
dm = laid.split()[3].point(lambda v: 255 if v > 128 else 0)
both = ImageChops.multiply(cm, dm).histogram()[255]
either = ImageChops.lighter(cm, dm).histogram()[255]
only_clean = ImageChops.subtract(cm, dm).histogram()[255]
print('clean box', cbox, 'dirty box', dbox, 'overlap (IoU)', round(both / either, 4), 'clean-only pixels', only_clean)

# Where the clean pot is and the dirty colour isn't, fill from the nearest dirty colour by a few dilations, so the edge is dirty too.
rgb = laid.convert('RGB')
from PIL import ImageFilter
filled = rgb
for _ in range(6):
    grown = filled.filter(ImageFilter.MaxFilter(3))
    filled = Image.composite(filled, grown, dm)
    dm = dm.filter(ImageFilter.MaxFilter(3))
out = filled.convert('RGBA')
out.putalpha(ca)
import sys
out.save(ROOT + 'SourceArt/concept/ART-322_ch7_pot_dirty_v1n.png')
if 'assets' in sys.argv:   # only while the editor is not building
    out.save(ROOT + 'Assets/_Project/Art/UI/Chores/T_Chore_PotDirty.png')
    clean.save(ROOT + 'Assets/_Project/Art/UI/Chores/T_Chore_PotClean.png')
    Image.open(ROOT + 'SourceArt/concept/ART-323_ch7_rag_v1n.png').save(ROOT + 'Assets/_Project/Art/UI/Chores/T_Chore_Rag.png')
# A check picture: the left half clean, the right half dirty, on grey.
check = Image.new('RGBA', clean.size, (90, 90, 90, 255))
half = Image.new('L', clean.size, 0)
half.paste(255, (clean.size[0] // 2, 0, clean.size[0], clean.size[1]))
check.alpha_composite(Image.composite(out, clean, half))
check.convert('RGB').save(ROOT + 'docs/reviews/ch7-round8/chores_pot_halves.png')
print('written')
