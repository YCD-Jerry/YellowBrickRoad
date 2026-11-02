"""Chapter 3's tin and axe, made here from numbers, no source recording, so nothing to license.
  SFX-60_tin_groan_a..c  a man's "mm... mm-mm" through a rusted tin throat: a low hum with a nasal formant, its pitch
                         straining and catching, ringing in a thin metal shell;
  SFX-61_tin_creak_a..d  a rusted hinge: stick-slip pulses, slowing and speeding, exciting inharmonic metal modes;
  SFX-56_chop_a..c       an axe into a trunk: a dull wooden knock, a dry split, the bite of the steel;
  SFX-56_fall            a small tree going over: cracking fibres, the crown's rush of leaves, a soft heavy thud.
Nobody has listened to these but the numbers: the user judges them in the game.

  uv run --no-project --with numpy python -I SourceArt/audio/gen_ch3_audio.py Assets/_Project/Audio/Ch3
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


def resonate(x, hz, q):
    """A two-pole resonator: one mode of the tin or the wood, rung by x."""
    r = np.exp(-np.pi * hz / (q * RATE))
    c1, c2 = 2 * r * np.cos(2 * np.pi * hz / RATE), -r * r
    y = np.zeros_like(x)
    y1 = y2 = 0.0
    for i, v in enumerate(x):
        y0 = (1 - r) * v + c1 * y1 + c2 * y2
        y[i] = y0
        y2, y1 = y1, y0
    return y


def smooth_curve(rng, n, points, depth):
    xs = np.linspace(0, n, points)
    return np.interp(np.arange(n), xs, rng.normal(0, depth, points))


def envelope(n, attack, release):
    env = np.ones(n)
    a, r = int(attack * RATE), int(release * RATE)
    env[:a] = np.linspace(0, 1, a)
    env[-r:] *= np.linspace(1, 0, r)
    return env


def groan(seed, seconds, base, catches):
    rng = np.random.default_rng(seed)
    n = int(seconds * RATE)
    t = np.arange(n) / RATE
    pitch = base * (1 + 0.1 * np.sin(np.pi * t / seconds) - 0.08 * t / seconds + smooth_curve(rng, n, int(seconds * 7), 0.022))
    # A strained voice opens and shuts unevenly: the phase stutters a little.
    phase = 2 * np.pi * np.cumsum(pitch) / RATE
    voice = sum(np.sin(phase * h + rng.random()) / h ** 0.85 for h in range(1, 26))
    # Where the rust catches, the hum all but stops.
    level = np.ones(n)
    for at in catches:
        level *= 1 - 0.85 * np.exp(-((t - at) / 0.05) ** 2)
    voice = voice * lowpass(level, 40.0) * (1 + 0.28 * np.sin(2 * np.pi * 21 * t + 2 * smooth_curve(rng, n, 9, 1)))
    # The closed mouth: mostly the nose's low formant.
    closed = resonate(voice, 240, 5) * 1.0 + resonate(voice, 1050, 9) * 0.28 + resonate(voice, 2300, 12) * 0.08
    # The tin throat: a short comb and a few thin modes.
    delay = int(0.0034 * RATE)
    comb = closed.copy()
    comb[delay:] += 0.55 * closed[:-delay]
    shell = sum(resonate(closed, hz, q) * g for hz, q, g in ((610, 45, .5), (1487, 60, .32), (2763, 70, .18)))
    out = comb + shell
    return out * envelope(n, 0.14, 0.35)


def creak(seed, seconds):
    rng = np.random.default_rng(seed)
    n = int(seconds * RATE)
    rate = 26 + 46 * np.abs(smooth_curve(rng, n, 7, 1.0))
    phase = np.cumsum(rate) / RATE
    pulses = np.zeros(n)
    for k in range(int(phase[-1])):
        at = np.searchsorted(phase, k + rng.normal(0, 0.1))
        if 0 < at < n:
            pulses[at] = rng.uniform(0.3, 1.0)
    noisy = pulses + rng.standard_normal(n) * 0.012
    shift = rng.uniform(0.94, 1.06)
    out = sum(resonate(noisy, hz * shift, q) * g for hz, q, g in
              ((930, 22, 1.0), (1720, 30, .8), (2890, 38, .6), (4310, 42, .32), (6050, 40, .14)))
    return out * envelope(n, 0.02, 0.1)


def chop(seed):
    rng = np.random.default_rng(seed)
    n = int(0.7 * RATE)
    t = np.arange(n) / RATE
    hit = np.zeros(n)
    hit[0] = 1.0
    wood = sum(resonate(hit, hz, q) * g for hz, q, g in ((148 * rng.uniform(.92, 1.08), 5, 1.6), (331, 7, 1.0), (640, 9, .55), (1180, 10, .25)))
    split = rng.standard_normal(n) * np.exp(-t / 0.022)
    split = resonate(split, 2300, 2) * 0.32 + split * 0.05
    steel = sum(np.sin(2 * np.pi * hz * t) * g for hz, g in ((3180, .05), (4720, .03))) * np.exp(-t / 0.05)
    return wood + split + steel


def fall(seed):
    rng = np.random.default_rng(seed)
    n = int(2.2 * RATE)
    t = np.arange(n) / RATE
    out = np.zeros(n)
    # Fibres letting go, closer and closer together.
    for at in np.sort(rng.uniform(0, 1.0, 18)) ** 0.7 * 0.55:
        i = int(at * RATE)
        m = int(0.05 * RATE)
        out[i:i + m] += rng.standard_normal(m) * np.exp(-np.arange(m) / (0.007 * RATE)) * rng.uniform(.1, .34)
    out = resonate(out, 1400, 2) + out * 0.2
    # The crown's rush.
    leaves = lowpass(rng.standard_normal(n), 5200) - lowpass(rng.standard_normal(n), 600) * 0.4
    out += leaves * 0.11 * np.exp(-((t - 0.55) / 0.3) ** 2)
    # The thud, then settling.
    thud = np.zeros(n)
    thud[int(0.7 * RATE)] = 1.0
    out += resonate(thud, 62, 4) * 5 + resonate(thud, 118, 5) * 2.4
    out += leaves * 0.05 * np.exp(-np.maximum(t - 0.72, 0) / 0.5) * (t > 0.72)
    return out * envelope(n, 0.002, 0.25)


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
    write(folder, "SFX-60_tin_groan_a", groan(61, 2.4, 92, [1.05]))
    write(folder, "SFX-60_tin_groan_b", groan(62, 1.5, 104, [0.7]))
    write(folder, "SFX-60_tin_groan_c", groan(63, 3.0, 86, [0.9, 1.75]))
    for i, (seed, seconds) in enumerate(((71, 0.5), (72, 0.8), (73, 1.2), (74, 0.35))):
        write(folder, "SFX-61_tin_creak_" + "abcd"[i], creak(seed, seconds), 0.6)
    for i, seed in enumerate((81, 82, 83)):
        write(folder, "SFX-56_chop_" + "abc"[i], chop(seed), 0.85)
    write(folder, "SFX-56_fall", fall(91), 0.8)


if __name__ == "__main__":
    main(sys.argv[1])
