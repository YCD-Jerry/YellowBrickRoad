#!/usr/bin/env python3
"""Contact sheet of a frames folder: sheet.py folder [count] -> frames/<folder>_sheet.png, right way up."""
import os, subprocess, sys
root = r'D:\GameDev\_trailer\frames'
name, want = sys.argv[1], int(sys.argv[2]) if len(sys.argv) > 2 else 9
fs = sorted(x for x in os.listdir(os.path.join(root, name)) if x.endswith('.png'))
pick = [fs[round(i * (len(fs) - 1) / max(want - 1, 1))] for i in range(want)] if len(fs) >= want else fs
cols = 3 if len(pick) > 4 else len(pick)
w, h = 640, 360
args = ['ffmpeg', '-y', '-v', 'error']
for p in pick: args += ['-i', os.path.join(root, name, p)]
g = ''.join(f'[{i}]vflip,scale={w}:{h}[v{i}];' for i in range(len(pick)))
lay = '|'.join(f'{i % cols * w}_{i // cols * h}' for i in range(len(pick)))
g += ''.join(f'[v{i}]' for i in range(len(pick))) + f'xstack=inputs={len(pick)}:layout={lay}'
out = os.path.join(root, name + '_sheet.png')
if len(pick) == 1: g = f'[0]vflip,scale={w}:{h}'
subprocess.run(args + ['-filter_complex', g, '-frames:v', '1', out], check=True)
print(out, len(fs), 'frames')
