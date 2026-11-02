"""Chapter 2's corn, made here from numbers, no source recording, so nothing to license.
  SFX-62_corn_rustle_a..d  Dorothy brushing through tall dry corn: a soft bed of air, many small papery leaf ticks;
  SFX-63_corn_wind         a long gust running out through the field: it swells, moves up and passes on.
Nobody has listened to these but the numbers: the user judges them in the game.

  uv run --no-project --with numpy python -I SourceArt/audio/gen_ch2_audio.py Assets/_Project/Audio/Ch1
"""
import os
import subprocess
import sys
import tempfile
import wave

import numpy as np

RATE = 44100


def lowpass(x, hz):
    a = np.exp(-2 * np.pi * hz / RATE)
    y = np.zeros_like(x)
    s = 0.0
    for i, v in enumerate(x):
        s = (1 - a) * v + a * s
        y[i] = s
    return y


def band(x, low, high):
    return lowpass(x - lowpass(x, low), high)


def envelope(n, attack, release):
    env = np.ones(n)
    a, r = int(attack * RATE), int(release * RATE)
    env[:a] = np.linspace(0, 1, a) ** 1.5
    env[-r:] *= np.linspace(1, 0, r) ** 1.5
    return env


def leaf_ticks(rng, n, per_second, shape):
    """Dry leaves against each other: many tiny papery ticks, thicker where `shape` is high."""
    out = np.zeros(n)
    length = int(0.012 * RATE)
    tick = np.exp(-np.linspace(0, 7, length))
    count = int(per_second * n / RATE)
    weights = shape[: n - length] / shape[: n - length].sum()
    for at in rng.choice(n - length, count, p=weights):
        out[at:at + length] += tick * rng.normal(0, 1, length) * rng.uniform(0.2, 1.0) ** 2
    return band(out, 1800, 9000)


def rustle(seed, seconds):
    rng = np.random.default_rng(seed)
    n = int(seconds * RATE)
    # One brush: quick in, slower out, with a second touch inside it.
    t = np.arange(n) / n
    shape = np.exp(-((t - 0.3) / 0.22) ** 2) + 0.55 * np.exp(-((t - 0.68) / 0.16) ** 2) + 0.02
    air = band(rng.normal(0, 1, n), 900, 6000) * shape
    return (air * 0.5 + leaf_ticks(rng, n, 260, shape) * 1.6) * envelope(n, 0.02, 0.12)


def wind(seed, seconds):
    rng = np.random.default_rng(seed)
    n = int(seconds * RATE)
    t = np.arange(n) / n
    shape = np.exp(-((t - 0.32) / 0.26) ** 2) * (1 + 0.25 * np.sin(2 * np.pi * 3.1 * t + 1.0)) + 0.015
    body = band(rng.normal(0, 1, n), 180, 900) * shape
    # The hiss rises and falls with the gust, a moment behind it.
    late = np.exp(-((t - 0.42) / 0.24) ** 2) + 0.015
    hiss = band(rng.normal(0, 1, n), 1500, 7000) * late
    return (body * 1.1 + hiss * 0.55 + leaf_ticks(rng, n, 150, late) * 1.1) * envelope(n, 0.1, 0.9)


def write(folder, name, mono, peak=0.8):
    mono = mono - np.mean(mono)
    mono = mono / np.max(np.abs(mono)) * peak
    pcm = (mono * 32767).astype(np.int16)
    with tempfile.TemporaryDirectory() as temp:
        path = os.path.join(temp, "x.wav")
        with wave.open(path, "wb") as out:
            out.setnchannels(1)
            out.setsampwidth(2)
            out.setframerate(RATE)
            out.writeframes(pcm.tobytes())
        target = os.path.join(folder, name + ".ogg")
        subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", path, "-c:a", "libvorbis", "-q:a", "5", target], check=True)
    print(f"{name}: {len(mono) / RATE:.2f} s, rms {np.sqrt(np.mean(mono ** 2)):.3f}")


def main(folder):
    os.makedirs(folder, exist_ok=True)
    for i, (seed, seconds) in enumerate(((91, 0.8), (92, 1.1), (93, 0.65), (94, 1.3))):
        write(folder, "SFX-62_corn_rustle_" + "abcd"[i], rustle(seed, seconds), 0.55)
    write(folder, "SFX-63_corn_wind", wind(95, 5.0), 0.7)


if __name__ == "__main__":
    main(sys.argv[1])
