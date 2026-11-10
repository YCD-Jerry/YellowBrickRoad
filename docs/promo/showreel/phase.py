"""phase.py: fold the song's low-band onsets (5 ms resolution) over the 0.800 s bar and over 3 beats, so the bar line's phase is read from
the whole piece at once; also folds the full-band onsets (the melody's attack) to see where the ear hears 'one'."""
import subprocess
import numpy as np
song = r'D:\GameDev\YellowBrickRoad\Assets\_Project\Audio\Ch1\MUS-C1_teddy_bear_waltz.ogg'
sr = 8000; hop = 40; BAR = 0.8
def env(filt):
    a = np.frombuffer(subprocess.run(['ffmpeg', '-v', 'error', '-i', song, '-ac', '1', '-ar', str(sr)] + filt + ['-f', 'f32le', '-'], capture_output=True).stdout, np.float32)
    e = np.array([np.sqrt((a[i:i + 80] ** 2).mean()) for i in range(0, len(a) - 80, hop)])
    return np.maximum(0, np.diff(e, prepend=e[0]))
for name, filt in [('bass <180 Hz', ['-af', 'lowpass=f=180,lowpass=f=180']), ('full band', [])]:
    on = env(filt)
    t = np.arange(len(on)) * hop / sr + 80 / sr / 2
    nb = 160    # 5 ms bins over a bar
    ph = ((t % BAR) / BAR * nb).astype(int) % nb
    fold = np.bincount(ph, weights=on, minlength=nb)
    k = int(np.argmax(fold))
    top = np.argsort(fold)[::-1][:6]
    print('%s: bar phase peak at %.3f s (bins: %s)' % (name, k * BAR / nb, ' '.join('%.3f' % (b * BAR / nb) for b in top)))
    beats = [fold[(k + int(j * nb / 3)) % nb] for j in range(3)]
    print('   strength at beats 1, 2, 3 from that peak: %s' % ' '.join('%.0f' % b for b in beats))
