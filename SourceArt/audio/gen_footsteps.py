"""Footsteps, redone from well-known free packs (N-153, 2026-11-05; the user: the old ones were not good).

Single, clean steps (no sequences) from:
  - Fantozzi's Footsteps (Grass/Sand & Stone), CC0, OpenGameArt, 50 favourites: sand and stone, left and right, three each.
  - Different steps on wood, stone, leaves, gravel and mud (kdd / qubodup), CC0, 100+ favourites.
  - Footsteps (avas_ter), CC BY 3.0: grass and wood derived from swuing's Freesound recordings (also CC BY 3.0), gravel from
    Ali_6868 (CC0), and a dog's run derived from sabotovat's wolf run (CC BY 3.0).
  - Grass Foot Step Sounds (Yo Frankie!), Raagan, CC BY 3.0.
  - Dog paws on a floor (Nitromonkey101, CC0, Freesound preview already in free_assets_20261025).
Sources and licences: SourceArt/audio/FOOTSTEPS_SOURCES.md.

Each ground has a WALK pool and a RUN pool. A run is not just louder: its hits are cut tighter, taken up a few percent in
pitch and given a sharper edge, and the game (Footsteps.cs) plays them at run cadence, with longer strides.

  SFX-01 grass walk      SFX-81 grass run          (SFX-01_grass_step_a..e overwritten in place, so scenes already built use them)
  SFX-02 wood walk       SFX-82 wood run           (SFX-02_wood_step_a..e overwritten, f new)
  SFX-31 brick/stone walk SFX-83 brick/stone run   (SFX-31_brick_step_a..d in Ch1 overwritten, e, f new)
  SFX-84 dirt walk       SFX-85 dirt run           (new)
  SFX-06 dog walk        SFX-87 dog run            (SFX-06_toto_paws_a..d overwritten, e..h new)

    python SourceArt/audio/gen_footsteps.py     (sources are fetched into SourceArt/audio/free_assets_footsteps/ on first run)
"""
import io
import os
import subprocess
import sys

import numpy as np
import soundfile as sf

ROOT = r"D:\GameDev\YellowBrickRoad"
SA = os.path.join(ROOT, "SourceArt", "audio")
SRC = os.path.join(SA, "free_assets_footsteps")
AUD = os.path.join(ROOT, "Assets", "_Project", "Audio")
SR = 44100
OGA = "https://opengameart.org/sites/default/files/"
rng = np.random.default_rng(153)


def curl(url, out):
    os.makedirs(os.path.dirname(out), exist_ok=True)
    if not os.path.exists(out) or os.path.getsize(out) < 1000:
        subprocess.run(["curl", "-s", "-L", "-m", "180", "-A", "Mozilla/5.0", "-o", out, url], check=True)


def fetch_sources():
    curl(OGA + "%5Bkdd%5DDifferentSteps_0.zip", os.path.join(SRC, "kdd.zip"))
    curl(OGA + "Fantozzi-footsteps.7z", os.path.join(SRC, "fantozzi.7z"))
    curl(OGA + "footsteps_0.zip", os.path.join(SRC, "avas.zip"))
    curl(OGA + "sfx_step_grass_l.flac", os.path.join(SRC, "frankie", "grass_l.flac"))
    curl(OGA + "sfx_step_grass_r.flac", os.path.join(SRC, "frankie", "grass_r.flac"))
    import zipfile
    for name, zname in (("kdd", "kdd.zip"), ("avas", "avas.zip")):
        folder = os.path.join(SRC, name)
        if not os.path.isdir(folder):
            zipfile.ZipFile(os.path.join(SRC, zname)).extractall(folder)
    if not os.path.isdir(os.path.join(SRC, "fantozzi")):
        os.makedirs(os.path.join(SRC, "fantozzi"))
        subprocess.run([r"C:\Windows\System32\tar.exe", "-xf", os.path.join(SRC, "fantozzi.7z"), "-C", os.path.join(SRC, "fantozzi")], check=True)


def load(path):
    d, r = sf.read(path, always_2d=True)
    m = d.mean(axis=1)
    if r != SR:
        t = np.arange(int(len(m) * SR / r)) * r / SR
        m = np.interp(t, np.arange(len(m)), m)
    return m.astype(np.float64)


def load_any(path):
    if path.endswith(".mp3"):
        raw = subprocess.run(["ffmpeg", "-v", "error", "-i", path, "-f", "wav", "-"], capture_output=True).stdout
        d, r = sf.read(io.BytesIO(raw), always_2d=True)
        m = d.mean(axis=1)
        t = np.arange(int(len(m) * SR / r)) * r / SR
        return np.interp(t, np.arange(len(m)), m)
    return load(path)


def trim(x, threshold=0.04, pad=0.004):
    env = np.abs(x)
    above = np.where(env > threshold * env.max())[0]
    if len(above) == 0:
        return x
    return x[max(0, above[0] - int(pad * SR)): above[-1] + int(0.01 * SR)]


def pitch(x, ratio):
    """Resample: higher and a little shorter for ratio > 1."""
    n = int(len(x) / ratio)
    return np.interp(np.arange(n) * ratio, np.arange(len(x)), x)


def highpass(x, hz):
    X = np.fft.rfft(x)
    f = np.fft.rfftfreq(len(x), 1 / SR)
    return np.fft.irfft(X * (1 - 1 / (1 + (f / hz) ** 4)), len(x))


def lowpass(x, hz):
    X = np.fft.rfft(x)
    f = np.fft.rfftfreq(len(x), 1 / SR)
    return np.fft.irfft(X / (1 + (f / hz) ** 4), len(x))


def finish(x, length, peak=0.7):
    x = x[: int(length * SR)]
    n = min(len(x), int(0.03 * SR))
    x = x.copy()
    x[-n:] *= np.linspace(1, 0, n)
    x[: int(0.002 * SR)] *= np.linspace(0, 1, int(0.002 * SR))
    return x * (peak / np.abs(x).max())


def write(folder, name, x):
    os.makedirs(os.path.join(AUD, folder), exist_ok=True)
    with sf.SoundFile(os.path.join(AUD, folder, name + ".ogg"), "w", SR, 1, format="OGG", subtype="VORBIS") as f:
        data = x.astype(np.float32)
        for i in range(0, len(data), 8192):
            f.write(data[i:i + 8192])


def build(folder, walk_names, run_names, bases, walk_len=0.34, run_len=0.24, walk_pitches=(1.0, 0.96, 1.04), run_pitch=1.06):
    """bases: list of mono arrays (single steps). Walk: pitch variants of every base, unhurried; run: tighter, higher, sharper."""
    walk = []
    for b in bases:
        for p in walk_pitches:
            walk.append(finish(pitch(trim(b), p), walk_len))
    order = rng.permutation(len(walk))
    walk = [walk[i] for i in order]
    for name, x in zip(walk_names, walk):
        write(folder if not isinstance(folder, tuple) else folder[0], name, x)
    runs = []
    for b in bases:
        for p in (run_pitch, run_pitch * 1.04):
            runs.append(finish(highpass(pitch(trim(b), p), 150), run_len, peak=0.8))
    order = rng.permutation(len(runs))
    runs = [runs[i] for i in order]
    for name, x in zip(run_names, runs):
        write(folder if not isinstance(folder, tuple) else folder[1], name, x)
    print(f"  {len(walk_names)} walk + {len(run_names)} run  ({walk_names[0].split('_')[0]})")


def names(code, label, letters):
    return [f"{code}_{label}_{c}" for c in letters]


def main():
    fetch_sources()
    fa = os.path.join(SRC, "fantozzi", "Fantozzi-footsteps", "flac")
    kdd = os.path.join(SRC, "kdd")
    av = os.path.join(SRC, "avas", "footsteps")
    fr = os.path.join(SRC, "frankie")
    L = "abcdefghijkl"

    stone = [load(os.path.join(fa, f"Fantozzi-Stone{s}{i}.flac")) for s in "LR" for i in (1, 2, 3)] + [load(os.path.join(kdd, "stone01.ogg"))]
    sand = [load(os.path.join(fa, f"Fantozzi-Sand{s}{i}.flac")) for s in "LR" for i in (1, 2, 3)] + [load(os.path.join(kdd, "mud02.ogg"))]
    grass = [load(os.path.join(fr, "grass_l.flac")), load(os.path.join(fr, "grass_r.flac"))] + [load(os.path.join(av, "grass", f"{i}.ogg")) for i in range(0, 6)]
    wood = [load(os.path.join(kdd, f"wood0{i}.ogg")) for i in (1, 2, 3)] + [load(os.path.join(av, "wood", f"{i}.ogg")) for i in range(0, 6)]

    # Brick road and stone streets (SFX-31 lives in Chapter 1's folder, the run set in Chapter 0's with the others).
    build(("Ch1", "Ch0"), names("SFX-31", "brick_step", L[:6]), names("SFX-83", "brick_run", L[:6]), stone, walk_pitches=(1.0, 0.95))
    build("Ch0", names("SFX-84", "dirt_walk", L[:6]), names("SFX-85", "dirt_run", L[:6]), sand, walk_pitches=(1.0, 0.95))
    build("Ch0", names("SFX-01", "grass_step", L[:6]), names("SFX-81", "grass_run", L[:6]), grass, walk_pitches=(1.0, 0.95), run_pitch=1.05)
    build("Ch0", names("SFX-02", "wood_step", L[:6]), names("SFX-82", "wood_run", L[:6]), wood, walk_pitches=(1.0, 0.95), run_pitch=1.05)

    # Toto: a small dog's paws. The wolf run's pads taken up a third are light, quick taps; the dog paws on a floor add a few
    # softer ones. Walk: about four taps a second; run: the same pads higher and cut short.
    wolf = [load(os.path.join(av, "dog", f"{i}.ogg")) for i in range(0, 8)]
    paws = load_any(os.path.join(SA, "free_assets_20261025", "supplement_v2", "dogs", "dog_paws_hq_preview.mp3"))
    env = np.convolve(np.abs(paws), np.ones(int(0.008 * SR)) / int(0.008 * SR), mode="same")
    peaks = []
    for i in np.argsort(env)[::-1]:
        if env[i] < 0.2 * env.max() or len(peaks) >= 6:
            break
        if all(abs(i - p) > int(0.12 * SR) for p in peaks):
            peaks.append(i)
    floor_paws = [paws[max(0, p - int(0.01 * SR)): p + int(0.14 * SR)] for p in sorted(peaks)]
    dog_walk = [finish(lowpass(pitch(trim(w), 1.33), 6000), 0.18, peak=0.6) for w in wolf[:4]] + [finish(trim(p), 0.14, peak=0.55) for p in floor_paws[:4]]
    dog_run = [finish(highpass(pitch(trim(w), 1.5 + 0.03 * i), 200), 0.13, peak=0.7) for i, w in enumerate(wolf[:6])]
    for name, x in zip(names("SFX-06", "toto_paws", L[:8]), dog_walk):
        write("Ch0", name, x)
    for name, x in zip(names("SFX-87", "toto_run", L[:6]), dog_run):
        write("Ch0", name, x)
    print(f"  {len(dog_walk)} dog walk + {len(dog_run)} dog run")


if __name__ == "__main__":
    main()
