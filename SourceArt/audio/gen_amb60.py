"""AMB-60: the Emerald City street heard from behind windows (音效 session, 2026-11-05; Chapter 6's order, N-110).

Order: far, muffled voices of a town going about its day, now and then a plate or glass, a door closing,
a little bell; words never clear; no crowd roar, no vehicles, nothing modern, no music; mono; 40-60 s loop.

Made only from CC0 recordings already in SourceArt/audio (licences in TOTO_VOICE_SOURCES.md and
free_assets_*/SOURCE_LICENSES*):
  - voices: "Background voices" (OpenGameArt, HaelDB, CC0): 2 min of murmuring voices. Low-passed to about
    1 kHz and high-passed at 140 Hz so it sounds like it comes through a wall, and mixed from two different
    stretches (one reversed) so no phrase can be recognised or repeat inside the loop.
  - plates and glasses: Kenney Impact Sounds (CC0), softened.
  - doors: Kenney RPG Audio doorClose (CC0), softened.
  - bell: SFX-30_bell_b (rubberduck's 100 CC0 SFX), very quiet and far.

    python SourceArt/audio/gen_amb60.py

The voice recording is fetched from https://opengameart.org/content/background-voices into
SourceArt/audio/free_assets_amb60/background_voices.mp3 on first run.
"""
import glob
import os
import subprocess

import numpy as np
import soundfile as sf

ROOT = r"D:\GameDev\YellowBrickRoad"
SA = os.path.join(ROOT, "SourceArt", "audio")
OUT = os.path.join(ROOT, "Assets", "_Project", "Audio", "Ch6", "AMB-60_emerald_street_loop.ogg")
SR = 44100
LEN = 52.0
rng = np.random.default_rng(60)
VOICES = os.path.join(SA, "free_assets_amb60", "background_voices.mp3")
URL = "https://opengameart.org/sites/default/files/montageAudio-20120409%40020248.mp3"


def load(path):
    d, r = sf.read(path, always_2d=True)
    m = d.mean(axis=1)
    if r != SR:
        t = np.arange(int(len(m) * SR / r)) * r / SR
        m = np.interp(t, np.arange(len(m)), m)
    return m


def band(x, lo, hi):
    """Smooth band-pass in the frequency domain."""
    X = np.fft.rfft(x)
    f = np.fft.rfftfreq(len(x), 1 / SR)
    gain = 1 / (1 + (f / hi) ** 6) * (1 - 1 / (1 + (f / lo) ** 4))
    return np.fft.irfft(X * gain, len(x))


def rms(x):
    return float(np.sqrt(np.mean(x * x)))


def db(x):
    return 10 ** (x / 20)


def main():
    if not os.path.exists(VOICES):
        os.makedirs(os.path.dirname(VOICES), exist_ok=True)
        subprocess.run(["curl", "-s", "-L", "-m", "120", "-A", "Mozilla/5.0", "-o", VOICES, URL], check=True)
    n = int(LEN * SR)
    v = load(VOICES)
    # Two stretches of the recording, the second reversed, so nothing can be understood.
    a = v[int(8 * SR): int(8 * SR) + n]
    b = v[int(62 * SR): int(62 * SR) + n][::-1]
    bed = band(a, 140, 1000) * 0.7 + band(b, 140, 1100) * 0.55
    # A slow swell so the street breathes (about a 17 s cycle, +-2 dB).
    t = np.arange(n) / SR
    bed *= db(-2 + 4 * (0.5 + 0.5 * np.sin(2 * np.pi * t / 17.3 + 1.0)))
    bed *= db(-28) / rms(bed)

    ev = np.zeros(n)

    def place(sound, at, level, lo=200, hi=3200):
        s = band(sound, lo, hi)
        s *= db(level) / (rms(s) + 1e-9)
        i = int(at * SR)
        end = min(n, i + len(s))
        ev[i:end] += s[: end - i]

    plates = sorted(glob.glob(os.path.join(SA, "free_assets_20261025", "unpacked", "kenney_impact", "Audio", "impactPlate_light_*.ogg")))
    glasses = sorted(glob.glob(os.path.join(SA, "free_assets_20261025", "unpacked", "kenney_impact", "Audio", "impactGlass_light_*.ogg")))
    doors = sorted(glob.glob(os.path.join(SA, "free_assets_20261025", "unpacked", "kenney_rpg", "Audio", "doorClose_*.ogg")))
    bell = os.path.join(ROOT, "Assets", "_Project", "Audio", "Ch1", "SFX-30_bell_b.ogg")
    # Event times keep 3 s clear of both ends so the seam stays clean; spread by hand-picked spacing.
    for at in (4.1, 11.8, 19.5, 27.3, 34.6, 42.2, 47.4):
        place(load(str((plates + glasses)[int(rng.integers(0, len(plates + glasses)))])), at + rng.uniform(-0.6, 0.6), -22, 400, 2800)
    for at in (15.2, 38.8):
        place(load(str(doors[int(rng.integers(0, len(doors)))])), at, -19, 120, 1400)
    for at in (23.6, 44.9):
        place(load(bell), at, -27, 600, 3600)

    ev = np.tanh(ev * 4) / 4        # round off the clinks' sharp peaks
    x = bed + ev
    # Loop seam: equal-power crossfade of the last 3 s into the first 3 s.
    k = int(3 * SR)
    head, tail = x[:k], x[-k:]
    w = np.linspace(0, np.pi / 2, k)
    x = np.concatenate([head * np.sin(w) + tail * np.cos(w), x[k:-k]])
    x *= db(-29) / rms(x)
    x = np.tanh(x * 2.2) / 2.2      # soft ceiling, so the loudest clink stays below the voices' own level plus a little
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    with sf.SoundFile(OUT, "w", SR, 1, format="OGG", subtype="VORBIS") as f:
        data = x.astype(np.float32)
        for i in range(0, len(data), 8192):
            f.write(data[i:i + 8192])
    print(f"{os.path.basename(OUT)}  {len(x) / SR:.1f}s  rms {20 * np.log10(rms(x)):.1f} dB  peak {np.abs(x).max():.2f}")


if __name__ == "__main__":
    main()
