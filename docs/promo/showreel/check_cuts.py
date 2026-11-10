"""check_cuts.py film.mp4: decode the film, find picture cuts (big frame differences) and bass hits (low-band onsets) on their own,
and print how far each cut is from the nearest bass hit. Nothing is taken from edit.py, so this checks the result, not the intent."""
import subprocess, sys
import numpy as np
f = sys.argv[1]
w, h = 192, 108
raw = subprocess.run(['ffmpeg', '-v', 'error', '-i', f, '-vf', f'scale={w}:{h},format=gray', '-f', 'rawvideo', '-'], capture_output=True).stdout
v = np.frombuffer(raw, np.uint8).reshape(-1, h, w).astype(np.float32)
d = np.abs(np.diff(v, axis=0)).mean(axis=(1, 2))
med = np.median(d)
cuts = [i + 1 for i in range(1, len(d) - 1) if d[i] > max(12, 6 * med) and d[i] > 2.5 * d[i - 1] and d[i] > 2.5 * d[i + 1]]
sr = 8000
a = np.frombuffer(subprocess.run(['ffmpeg', '-v', 'error', '-i', f, '-ac', '1', '-ar', str(sr), '-af', 'lowpass=f=180,lowpass=f=180', '-f', 'f32le', '-'], capture_output=True).stdout, np.float32)
hop = 40   # 5 ms
env = np.array([np.sqrt((a[i:i + 160] ** 2).mean()) for i in range(0, len(a) - 160, hop)])
on = np.maximum(0, np.diff(env, prepend=env[0]))
print('%d cuts found' % len(cuts))
offs = []
for c in cuts:
    t = c / 60
    i0, i1 = int((t - 0.25) * sr / hop), int((t + 0.25) * sr / hop)
    j = i0 + int(np.argmax(on[i0:i1]))
    near = j * hop / sr
    strength = on[j] / (np.median(on[i0:i1]) + 1e-9)
    offs.append(t - near)
    print('cut at %6.3f s (frame %4d): strongest bass onset within 250 ms at %6.3f s, off %+4.0f ms (x%.0f over the local median)' % (t, c, near, 1000 * (t - near), strength))
print('mean |off| %.0f ms' % (1000 * np.mean(np.abs(offs))))
