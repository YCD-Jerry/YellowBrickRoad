import sys
from PIL import Image
ts = [float(x) for x in sys.argv[1].split(',')]
cols = int(sys.argv[2]) if len(sys.argv) > 2 else 4
w = 2560 // cols; h = w * 9 // 16
rows = (len(ts) + cols - 1) // cols
sh = Image.new('RGB', (w * cols, h * rows))
for i, t in enumerate(ts):
    sh.paste(Image.open('out/stills/t_%05.2f.png' % t).convert('RGB').resize((w, h)), ((i % cols) * w, (i // cols) * h))
sh.save('out/sheet.jpg', quality=88)
