"""AMB-05: light rain on a wooden roof, for the house up in the clouds (the user's note C0-3, 2026-11-02).
Made here from numbers, no source recording, so nothing to license. Three layers:
  hiss     pink-ish noise band-limited to about 1.2-9 kHz, the far body of the rain, breathing slowly;
  patter   thousands of tiny ticks with a short decay at random pitches, the near drops;
  roof     rarer soft low knocks (250-700 Hz) of heavier drops on the boards.
The tail wraps round the end, and the noise and the breathing are periodic, so the loop has no seam. 24 s, stereo.

  uv run --no-project --with numpy python -I SourceArt/audio/gen_rain_loop.py Assets/_Project/Audio/Ch0/AMB-05_rain_light.ogg
"""
import subprocess
import sys
import tempfile
import wave
import os

import numpy as np

RATE = 44100
SECONDS = 24
N = RATE * SECONDS


def shaped_noise(rng, low, high, tilt):
    """White noise shaped in the frequency domain: periodic, so it loops on its own."""
    spectrum = np.fft.rfft(rng.standard_normal(N))
    freq = np.fft.rfftfreq(N, 1 / RATE)
    gain = np.power(np.maximum(freq, 20.0) / 1000.0, tilt)
    gain *= 1.0 / (1.0 + np.power(low / np.maximum(freq, 1.0), 4))
    gain *= 1.0 / (1.0 + np.power(freq / high, 4))
    out = np.fft.irfft(spectrum * gain, N)
    return out / np.max(np.abs(out))


def breathing(rng, depth):
    """A slow swell made of whole cycles over the loop, so it closes."""
    t = np.arange(N) / N
    env = np.ones(N)
    for cycles in (1, 2, 3, 5):
        env += depth / cycles * np.sin(2 * np.pi * (cycles * t + rng.random()))
    return env / env.max()


def scatter(rng, count, low, high, decay_low, decay_high, gain_low, gain_high):
    """Damped sine ticks at random times; each wraps round the end of the loop."""
    out = np.zeros(N)
    for _ in range(count):
        start = rng.integers(N)
        length = int(RATE * rng.uniform(decay_low, decay_high) * 5)
        t = np.arange(length) / RATE
        tick = np.sin(2 * np.pi * rng.uniform(low, high) * t) * np.exp(-t / (length / RATE / 5))
        tick *= np.minimum(1.0, t * RATE / 12.0) * rng.uniform(gain_low, gain_high)
        idx = (start + np.arange(length)) % N
        np.add.at(out, idx, tick)
    return out / np.max(np.abs(out))


def channel(rng):
    hiss = shaped_noise(rng, 1200, 9000, -0.35) * breathing(rng, 0.14)
    patter = scatter(rng, 5200, 2200, 8500, 0.0008, 0.004, 0.25, 1.0)
    roof = scatter(rng, 420, 250, 700, 0.006, 0.02, 0.2, 1.0)
    return 0.62 * hiss + 0.3 * patter + 0.28 * roof


def main(path):
    # Two channels from different seeds: rain has no centre.
    left, right = channel(np.random.default_rng(1902)), channel(np.random.default_rng(1900))
    stereo = np.stack((left, right), axis=1)
    stereo = stereo / np.max(np.abs(stereo)) * 0.7
    pcm = (stereo * 32767).astype(np.int16)
    print(f"[rain] rms {np.sqrt(np.mean(stereo ** 2)):.3f} peak {np.max(np.abs(stereo)):.3f}; "
          f"seam step {np.max(np.abs(stereo[0] - stereo[-1])):.3f}, typical step {np.mean(np.abs(np.diff(stereo, axis=0))):.3f}")
    with tempfile.TemporaryDirectory() as folder:
        temp = os.path.join(folder, "rain.wav")
        with wave.open(temp, "wb") as out:
            out.setnchannels(2)
            out.setsampwidth(2)
            out.setframerate(RATE)
            out.writeframes(pcm.tobytes())
        subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", temp, "-c:a", "libvorbis", "-q:a", "5", path], check=True)
    print(f"[rain] wrote {path}: {os.path.getsize(path) // 1024} KB")


if __name__ == "__main__":
    main(sys.argv[1])
