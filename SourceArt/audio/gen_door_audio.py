"""Chapter 1's door, made here from numbers, no source recording, so nothing to license.
  MUS-07_door_light  the music of the door opening: a shimmer and a harp climbing with the light for 0.8 s, strings opening
                     on D major at the white, a slow turn to G and home, bells falling like the pollen. In D, the relative
                     major of MUS-02 (B minor, measured), which comes in under its tail.
Nobody has listened to this but the numbers: the user judges it in the game. It stands in until the Over the Rainbow
arrangement arrives.

  uv run --no-project --with numpy python -I SourceArt/audio/gen_door_audio.py Assets/_Project/Audio/Ch1
"""
import os
import subprocess
import sys
import tempfile
import wave

import numpy as np

RATE = 44100
LENGTH = 17.0
PEAK = 0.8      # Ch1DoorLight.k_Rise: the top of the light


def midi(n):
    return 440.0 * 2 ** ((n - 69) / 12)


def lowpass(x, hz):
    # One pole, twice, in the frequency domain's cheap cousin: fast enough for 17 s of stereo.
    a = np.exp(-2 * np.pi * hz / RATE)
    y = np.zeros_like(x)
    for _ in range(2):
        s = 0.0
        out = np.empty_like(x)
        for i, v in enumerate(x if _ == 0 else y):
            s = (1 - a) * v + a * s
            out[i] = s
        y = out
    return y


def smooth(u):
    u = np.clip(u, 0, 1)
    return u * u * (3 - 2 * u)


def string_section(rng, notes, start, end, n, attack, release):
    """A bowed chord: for each note several detuned voices of a soft sawtooth, with slow vibrato. Stereo."""
    t = np.arange(n) / RATE
    env = smooth((t - start) / attack) * (1 - smooth((t - end) / release))
    left, right = np.zeros(n), np.zeros(n)
    for note in notes:
        for _ in range(6):
            f = midi(note) * 2 ** (rng.normal(0, 7) / 1200)
            rate, depth, phase = rng.uniform(4.2, 5.4), rng.uniform(0.002, 0.004), rng.uniform(0, 6.28)
            arg = 2 * np.pi * f * (t + depth / (2 * np.pi * rate) * np.sin(2 * np.pi * rate * t + phase))
            # Sawtooth's first harmonics, falling fast: warm, no buzz.
            voice = sum(np.sin(k * arg + rng.uniform(0, 6.28)) / k ** 1.7 for k in range(1, 7) if k * f < 6000)
            pan = rng.uniform(0.2, 0.8)
            left += voice * (1 - pan)
            right += voice * pan
    return left * env, right * env


def pluck(out_l, out_r, at, note, level, pan, decay, partials):
    length = int(min(decay * 5, 4.0) * RATE)
    start = int(at * RATE)
    length = min(length, len(out_l) - start)
    if length <= 0:
        return
    t = np.arange(length) / RATE
    f = midi(note)
    tone = sum(a * np.sin(2 * np.pi * f * k * t) * np.exp(-t / (decay / (1 + i * 0.7))) for i, (k, a) in enumerate(partials))
    tone *= smooth(t / 0.002) * level
    out_l[start:start + length] += tone * (1 - pan)
    out_r[start:start + length] += tone * pan


def reverb(rng, x, seconds=2.6, wet=0.32):
    """A hall by convolution with decaying noise, its highs dying first."""
    n = int(seconds * RATE)
    t = np.arange(n) / RATE
    ir = rng.normal(0, 1, n) * np.exp(-t / (seconds / 5.5)) * smooth(t / 0.012)
    ir = np.fft.irfft(np.fft.rfft(ir) * (1 / (1 + (np.fft.rfftfreq(n, 1 / RATE) / 3200) ** 2)), n)
    ir /= np.sqrt((ir ** 2).sum())
    size = len(x) + n
    tail = np.fft.irfft(np.fft.rfft(x, size) * np.fft.rfft(ir, size), size)[: len(x)]
    return x + tail * wet


def build(seed=7):
    rng = np.random.default_rng(seed)
    n = int(LENGTH * RATE)
    t = np.arange(n) / RATE
    left, right = np.zeros(n), np.zeros(n)

    # The light climbing: airy noise rising to the peak and thinning away after it.
    air = rng.normal(0, 1, (2, n))
    rise = smooth(t / PEAK) ** 2 * np.exp(-np.maximum(t - PEAK, 0) / 0.9)
    bright = air - np.stack([lowpass(air[0], 3500), lowpass(air[1], 3500)])
    left += bright[0] * rise * 0.05
    right += bright[1] * rise * 0.05

    # D major opens at the white; G with D on top; home, wider. Low strings arrive a breath after the high ones.
    D = [38, 45, 50, 54, 57, 62, 66, 69, 76]
    G = [43, 50, 55, 59, 62, 67, 71, 74]
    D2 = [38, 50, 57, 62, 66, 69, 74, 78]
    for notes, start, end, attack, release, level in (
        (D, PEAK - 0.42, 6.4, 0.5, 1.8, 0.055),
        (G, 5.6, 10.4, 1.6, 1.8, 0.05),
        (D2, 9.6, 14.2, 1.8, 2.8, 0.05),
    ):
        a, b = string_section(rng, notes, start, end, n, attack, release)
        left += a * level
        right += b * level

    # A harp up the D major scale with the door, landing on the peak.
    scale = [50, 52, 54, 55, 57, 59, 61, 62, 64, 66, 67, 69, 71, 73, 74, 76, 78, 79, 81, 83, 85, 86]
    harp = [(1, 1.0), (2, 0.42), (3, 0.16), (4, 0.06)]
    for i, note in enumerate(scale):
        u = i / (len(scale) - 1)
        pluck(left, right, 0.04 + (PEAK - 0.04) * u ** 0.85, note, 0.11 + 0.05 * u, 0.25 + 0.5 * u, 1.3, harp)

    # Bells falling slowly after the white, like the pollen in the air: D pentatonic, thinning out.
    bell = [(1, 1.0), (2.76, 0.32), (5.4, 0.1)]
    fall = [(1.05, 90), (1.55, 88), (2.15, 85), (2.95, 83), (3.85, 81), (5.1, 78), (6.6, 81), (7.2, 78), (8.6, 76), (10.4, 74), (12.4, 78)]
    for i, (at, note) in enumerate(fall):
        pluck(left, right, at, note, 0.085 * (1 - i * 0.05), 0.3 + 0.4 * (i % 2), 1.9, bell)

    fade = 1 - smooth((t - (LENGTH - 2.5)) / 2.5)
    left, right = reverb(rng, left * fade), reverb(rng, right * fade)
    stereo = np.stack([left, right], axis=1)
    stereo *= 0.5 / np.abs(stereo).max()    # -6 dB: it sits with the door's creak and the air
    return stereo


def write_ogg(stereo, path):
    pcm = (np.clip(stereo, -1, 1) * 32767).astype(np.int16)
    with tempfile.TemporaryDirectory() as folder:
        temp = os.path.join(folder, "x.wav")
        with wave.open(temp, "wb") as w:
            w.setnchannels(2)
            w.setsampwidth(2)
            w.setframerate(RATE)
            w.writeframes(pcm.tobytes())
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", temp, "-c:a", "libvorbis", "-q:a", "6", path], check=True)


def report(stereo):
    mono = stereo.mean(axis=1)
    for a, b in ((0, 0.4), (0.4, 0.8), (0.8, 1.2), (1.2, 2), (2, 4), (4, 6), (6, 8), (8, 10), (10, 12), (12, 14), (14, 16), (16, 17)):
        s = mono[int(a * RATE):int(b * RATE)]
        print(f"{a:5.1f}-{b:4.1f} s  rms {20 * np.log10(np.sqrt((s ** 2).mean()) + 1e-9):6.1f} dB")
    print("clipped samples:", int((np.abs(stereo) >= 1).sum()), " left-right correlation:", round(float(np.corrcoef(stereo[:, 0], stereo[:, 1])[0, 1]), 2))


if __name__ == "__main__":
    out = build()
    report(out)
    write_ogg(out, os.path.join(sys.argv[1], "MUS-07_door_light.ogg"))
