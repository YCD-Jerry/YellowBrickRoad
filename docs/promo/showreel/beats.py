"""beats.py: measure the waltz's beat grid, check it for drift, find the downbeat phase (which of the 3 beats is "one") and the phrase
structure (where 4- and 8-bar phrases start: big changes in harmony/energy), so cuts can land on phrase starts, not just on bars."""
import numpy as np, librosa
y, sr = librosa.load(r'D:\GameDev\YellowBrickRoad\Assets\_Project\Audio\Ch1\MUS-C1_teddy_bear_waltz.ogg', sr=22050, mono=True)
dur = len(y) / sr
hop = 256
onset = librosa.onset.onset_strength(y=y, sr=sr, hop_length=hop)
tempo, beats = librosa.beat.beat_track(onset_envelope=onset, sr=sr, hop_length=hop, start_bpm=150, tightness=400)
bt = librosa.frames_to_time(beats, sr=sr, hop_length=hop)
print('duration %.2f s, tempo %s, %d beats' % (dur, tempo, len(bt)))
# Fit a straight line through the tracked beats: period and drift.
k = np.arange(len(bt)); A = np.vstack([k, np.ones_like(k)]).T
(per, t0), *_ = np.linalg.lstsq(A, bt, rcond=None)
res = bt - (per * k + t0)
print('fit beat %.5f s (%.3f BPM), first beat %.3f s; residual rms %.1f ms, max %.1f ms' % (per, 60 / per, t0, 1000 * res.std(), 1000 * np.abs(res).max()))
# Residual over time (drift?)
for i in range(0, len(bt), 24): print('  beat %3d at %6.2f s  off %+5.1f ms' % (i, bt[i], 1000 * res[i]))
# Downbeat phase: low-frequency (bass) energy at each beat; in a waltz "one" carries the bass.
S = np.abs(librosa.stft(y, n_fft=2048, hop_length=hop))
freqs = librosa.fft_frequencies(sr=sr, n_fft=2048)
low = S[freqs < 200].sum(axis=0)
chroma = librosa.feature.chroma_stft(S=S**2, sr=sr)
grid = per * np.arange(int((dur - t0) / per)) + t0
gi = librosa.time_to_frames(grid, sr=sr, hop_length=hop)
gi = gi[gi < S.shape[1]]
lowb = low[gi]
on_b = onset[np.minimum(gi, len(onset) - 1)]
for ph in range(3):
    print('phase %d: bass mean %.1f  onset mean %.2f' % (ph, lowb[ph::3].mean(), on_b[ph::3].mean()))
ph = int(np.argmax([lowb[p::3].mean() for p in range(3)]))
down = grid[ph::3]
print('downbeat phase %d, first downbeat %.3f s, bar %.4f s' % (ph, down[0], 3 * per))
# Phrase starts: chroma change between consecutive bars (novelty), and bar energy.
bars = librosa.time_to_frames(down, sr=sr, hop_length=hop)
bars = bars[bars < S.shape[1] - 1]
cb = np.array([chroma[:, a:b].mean(axis=1) for a, b in zip(bars[:-1], bars[1:])])
rms = librosa.feature.rms(y=y, hop_length=hop)[0]
eb = np.array([rms[a:b].mean() for a, b in zip(bars[:-1], bars[1:])])
nov = np.r_[0, np.linalg.norm(np.diff(cb, axis=0), axis=1)]
print('\nbar  time    energy  harmony-change')
for i in range(len(cb)):
    mark = ''
    if i % 4 == 0: mark += ' |4'
    if i % 8 == 0: mark += ' |8'
    print('%3d %6.2f   %.3f   %.3f %s %s' % (i, down[i], eb[i], nov[i], '#' * int(nov[i] * 20), mark))
