"""sync.py master.mp4: where the waltz starts in the final mix (cross-correlation of the source song against the decoded master)."""
import glob, subprocess, sys
import numpy as np
def pcm(path, start=0.0, dur=None):
    a = ['ffmpeg', '-v', 'error', '-ss', str(start)] + (['-t', str(dur)] if dur else []) + ['-i', path, '-ac', '1', '-ar', '8000', '-f', 'f32le', '-']
    return np.frombuffer(subprocess.run(a, capture_output=True, check=True).stdout, dtype=np.float32)
song = glob.glob(r'D:\GameDev\YellowBrickRoad\Assets\_Project\Audio\**\MUS-C1_teddy_bear_waltz.ogg', recursive=True)[0]
ref = pcm(song, 2.0, 6.0)                      # the song from 2 s in (edit.py plays it from its start)
mix = pcm(sys.argv[1], 0.0, 12.0)              # film 0..12 s
c = np.correlate(mix, ref, 'valid')
lag = int(np.argmax(c)) / 8000
expected = float(sys.argv[2]) if len(sys.argv) > 2 else 218 / 60 - 0.267 - 3 * 60 / 149.75
print('song starts at film %.3f s (expected %.3f)' % (lag - 2.0, expected))
