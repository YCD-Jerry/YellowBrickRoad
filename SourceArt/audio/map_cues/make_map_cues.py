"""Two short cues for the big map: opening = two soft glass notes rising a fifth (with a breath of air swelling in),
closing = the same two notes falling (the air going out). Mono 44.1 kHz 16-bit wavs.
py -3 make_map_cues.py OUT_DIR"""
import sys, wave, os
import numpy as np

SR = 44100
out = sys.argv[1]
os.makedirs(out, exist_ok=True)
rng = np.random.default_rng(7)


def note(freq, length, level=1.0):
    t = np.arange(int(SR * length)) / SR
    parts = [(1.0, 1.0, 0.55), (2.01, 0.34, 0.30), (3.0, 0.14, 0.16), (4.17, 0.06, 0.09)]
    y = np.zeros_like(t)
    for ratio, amp, tau in parts:
        y += amp * np.sin(2 * np.pi * freq * ratio * t) * np.exp(-t / tau)
    attack = np.minimum(1.0, t / 0.006)
    return level * y * attack


def air(length, rising):
    n = int(SR * length)
    noise = rng.standard_normal(n)
    # a soft low-passed breath: moving average, then shaped by a swell
    kernel = np.ones(24) / 24
    noise = np.convolve(noise, kernel, mode="same")
    t = np.linspace(0, 1, n)
    shape = np.sin(np.pi * t) ** 2
    shape = np.where(t < 0.5, shape, shape) if rising else shape[::-1] * 0 + shape
    return noise * shape


def reverb(x):
    y = x.copy()
    for delay, gain in ((0.031, 0.32), (0.047, 0.26), (0.071, 0.2), (0.097, 0.14)):
        d = int(SR * delay)
        y[d:] += gain * x[:-d]
    # one more pass for a tail
    z = y.copy()
    d = int(SR * 0.13)
    z[d:] += 0.28 * y[:-d]
    return z


def place(buf, sig, at):
    i = int(SR * at)
    buf[i:i + len(sig)] += sig[: len(buf) - i]


def make(name, first, second, gap, air_rising):
    total = 1.5
    buf = np.zeros(int(SR * total))
    place(buf, note(first, 1.1, 0.9), 0.0)
    place(buf, note(second, 1.1, 1.0 if air_rising else 0.85), gap)
    a = air(0.55, air_rising) * 0.06
    place(buf, a, 0.0 if air_rising else 0.05)
    buf = reverb(buf)
    # fade the very end so it never clicks
    fade = int(SR * 0.25)
    buf[-fade:] *= np.linspace(1, 0, fade)
    buf = buf / np.max(np.abs(buf)) * 0.55
    pcm = (buf * 32767).astype("<i2")
    with wave.open(os.path.join(out, name + ".wav"), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(pcm.tobytes())
    print(name, "peak", float(np.max(np.abs(buf))), "seconds", total)


E5, B5 = 659.25, 987.77
make("UI-MAP-OPEN", E5, B5, 0.13, True)
make("UI-MAP-CLOSE", B5, E5, 0.11, False)
