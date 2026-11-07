# N-228 (commander): stain 4's long drips read as dirty water, not char, and cut short they end in a blur: in its place stain 1 turned round (no drips).
from PIL import Image
src = 'D:/GameDev/YellowBrickRoad/SourceArt/concept/ART-346_pieces/stain_01.png'
out = 'D:/GameDev/YellowBrickRoad/Assets/_Project/Art/UI/Chores/Task/T_Task_Stain4.png'
im = Image.open(src).convert('RGBA').rotate(180)
im.crop(im.getbbox()).save(out)
print(Image.open(out).size)
