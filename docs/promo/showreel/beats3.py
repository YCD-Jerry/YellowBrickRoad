"""beats3.py: the waltz's true grid. Bar = one bass hit (oom-pah-pah). Fit bar period and phase to the bass onsets over the whole song,
then score each bar for harmony change to find where 4- and 8-bar phrases start. Prints a phrase table to pick cuts from."""
import numpy as np, librosa
y, sr = librosa.load(r'D:\GameDev\YellowBrickRoad\Assets\_Project\Audio\Ch1\MUS-C1_teddy_bear_waltz.ogg', sr=22050, mono=True)
hop = 64; fps = sr / hop
S = np.abs(librosa.stft(y, n_fft=4096, hop_length=hop))
freqs = librosa.fft_frequencies(sr=sr, n_fft=4096)
bass = S[(freqs > 30) & (freqs < 180)].sum(axis=0)
bon = np.maximum(0, np.diff(bass, prepend=bass[0]))
onset = librosa.onset.onset_strength(y=y, sr=sr, hop_length=hop)
dur = len(y) / sr
best = None
for per in np.arange(0.795, 0.808, 0.00005):
    n = int((dur - 1) / per)
    for ph in np.arange(0, per, 0.002):
        idx = np.round((ph + per * np.arange(n)) * fps).astype(int)
        idx = idx[idx < len(bon)]
        sc = bon[idx].sum()
        if best is None or sc > best[0]: best = (sc, per, ph)
_, BAR, PH = best
print('bar %.5f s (%.3f beat BPM), first bar line %.4f s' % (BAR, 180 / BAR, PH))
# check drift: local phase in 20 s windows
for w0 in range(0, int(dur) - 20, 20):
    bestl = None
    for d in np.arange(-0.06, 0.061, 0.002):
        ks = np.arange(int((w0 - PH) / BAR) + 1, int((w0 + 20 - PH) / BAR))
        idx = np.round((PH + d + BAR * ks) * fps).astype(int); idx = idx[(idx >= 0) & (idx < len(bon))]
        sc = bon[idx].sum()
        if bestl is None or sc > bestl[0]: bestl = (sc, d)
    print('  %3d-%3d s: phase offset %+.0f ms' % (w0, w0 + 20, 1000 * bestl[1]))
# also the beat level: are beats 2 and 3 at +1/3, +2/3 bar? (onsets)
for f in [0, 1 / 3, 2 / 3, 0.5]:
    ks = np.arange(int((dur - 1 - PH) / BAR))
    idx = np.round((PH + BAR * (ks + f)) * fps).astype(int); idx = idx[idx < len(onset)]
    print('  onset at bar fraction %.2f: %.2f' % (f, onset[idx].mean()))
chroma = librosa.feature.chroma_cqt(y=y, sr=sr, hop_length=512)
cfps = sr / 512
nb = int((dur - PH) / BAR)
cb = np.array([chroma[:, int((PH + BAR * i) * cfps):int((PH + BAR * (i + 1)) * cfps)].mean(axis=1) for i in range(nb)])
cb = cb / (np.linalg.norm(cb, axis=1, keepdims=True) + 1e-9)
nov = np.r_[1, 1 - (cb[1:] * cb[:-1]).sum(axis=1)]
rms = librosa.feature.rms(y=y, hop_length=512)[0]
eb = np.array([rms[int((PH + BAR * i) * cfps):int((PH + BAR * (i + 1)) * cfps)].mean() for i in range(nb)])
# which offset of a 4-bar / 8-bar grid has the most harmony change at its starts
for L in (4, 8):
    sc = [nov[o::L].mean() for o in range(L)]
    print('%d-bar grid: change at start by offset %s' % (L, ' '.join('%.3f' % s for s in sc)))
np.save(r'D:\GameDev\_wip\showreel\grid.npy', np.array([BAR, PH]))
print('\nbar  time   energy change')
for i in range(min(nb, 110)):
    print('%3d %6.2f  %.3f  %.3f %s' % (i, PH + BAR * i, eb[i], nov[i], '#' * int(nov[i] * 60)))
