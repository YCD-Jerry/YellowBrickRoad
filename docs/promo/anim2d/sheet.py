import sys
from PIL import Image
# usage: sheet.py t1,t2,... [cols] [crop: x0,y0,x1,y1 in 1920x1080 pixels]
ts = [float(x) for x in sys.argv[1].split(',')]
cols = int(sys.argv[2]) if len(sys.argv) > 2 else 4
crop = [int(v) for v in sys.argv[3].split(',')] if len(sys.argv) > 3 else None
w = 2560 // cols
ims = []
for t in ts:
    im = Image.open('out/stills/t_%05.2f.png' % t).convert('RGB')
    if crop: im = im.crop(crop)
    ims.append(im.resize((w, w * im.height // im.width)))
h = ims[0].height
rows = (len(ts) + cols - 1) // cols
sh = Image.new('RGB', (w * cols, h * rows))
for i, im in enumerate(ims):
    sh.paste(im, ((i % cols) * w, (i // cols) * h))
sh.save('out/sheet.jpg', quality=90)
