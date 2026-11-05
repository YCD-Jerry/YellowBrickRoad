# T_ScarecrowFaces: for each of the 12 cells, where the ink is by row, and the gap between eyes/cheeks and mouth.
from PIL import Image
im = Image.open('D:/GameDev/YellowBrickRoad/Assets/_Project/Art/Characters/Scarecrow/T_ScarecrowFaces.png').convert('RGB')
W, H = im.size
print('atlas', W, H)
cw, ch = W / 4, H / 3
names = 'Smile Happy Puzzled Worried Sad Thinking Surprised EyesOpen EyesClosed MouthAh MouthOh Determined'.split()
for i, name in enumerate(names):
    x0, y0 = int((i % 4) * cw), int((i // 4) * ch)
    x1, y1 = int(x0 + cw), int(y0 + ch)
    rows = []
    for y in range(y0, y1):
        ink = [x for x in range(x0, x1) if min(im.getpixel((x, y))) < 235]
        if ink:
            rows.append((y - y0, min(ink) - x0, max(ink) - x0))
    # runs of inked rows
    runs, start, prev = [], None, None
    for r in rows:
        y = r[0]
        if start is None:
            start = y
        elif y != prev + 1:
            runs.append((start, prev))
            start = y
        prev = y
    if start is not None:
        runs.append((start, prev))
    mouth = runs[-1]
    xs = [r for r in rows if mouth[0] <= r[0] <= mouth[1]]
    print(f'{name:11s} ink runs {runs}  mouth h {mouth[1]-mouth[0]+1} w {max(r[2] for r in xs)-min(r[1] for r in xs)+1} x {min(r[1] for r in xs)}..{max(r[2] for r in xs)}')
