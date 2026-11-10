"""beats2.py: which pulse is right? Autocorrelation of the onset envelope and of the bass, at beat and bar lags; tempogram peaks."""
import numpy as np, librosa
y, sr = librosa.load(r'D:\GameDev\YellowBrickRoad\Assets\_Project\Audio\Ch1\MUS-C1_teddy_bear_waltz.ogg', sr=22050, mono=True)
hop = 128
fps = sr / hop
onset = librosa.onset.onset_strength(y=y, sr=sr, hop_length=hop)
S = np.abs(librosa.stft(y, n_fft=4096, hop_length=hop))
freqs = librosa.fft_frequencies(sr=sr, n_fft=4096)
bass = S[(freqs > 30) & (freqs < 180)].sum(axis=0)
bass_on = np.maximum(0, np.diff(bass, prepend=bass[0]))
def ac(x):
    x = x - x.mean(); r = np.correlate(x, x, 'full')[len(x) - 1:]; return r / r[0]
for name, x in [('onset', onset), ('bass onsets', bass_on)]:
    r = ac(x)
    print(name)
    for lag_s in [0.2003, 0.2667, 0.4007, 0.5333, 0.8013, 1.0667, 1.2020, 1.6000, 2.4040, 3.2000, 4.8080, 6.4]:
        i = int(round(lag_s * fps)); w = 3
        print('  lag %.3f s  r %.3f' % (lag_s, r[i - w:i + w + 1].max()))
    # strongest peaks between 0.3 and 7 s
    lo, hi = int(0.3 * fps), int(7 * fps)
    pk = np.argsort(r[lo:hi])[::-1]
    seen = []
    for p in pk:
        t = (p + lo) / fps
        if all(abs(t - s) > 0.08 for s in seen): seen.append(t)
        if len(seen) == 10: break
    print('  top peaks', ' '.join('%.3f' % s for s in sorted(seen)))
