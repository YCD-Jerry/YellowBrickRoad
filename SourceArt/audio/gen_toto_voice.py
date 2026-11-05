"""Toto's voice and the Emerald City gate bell (音效 session, 2026-11-05; user notes N-84, N-107).

All sources are CC0 recordings already in SourceArt/audio/free_assets_20261025 (licences in
free_assets_20261025/README_v2.md, free_assets_ch1/SOURCE_LICENSES_v1.md, and TOTO_VOICE_SOURCES.md).

 SFX-07 happy barks: small-dog barks and yips cut from the 'Dog 1' pitched copy of the pauliuw dog pack
   (SFX-07_toto_bark_d..g). The two barks from the big-dog mono recording (a, b; spectral centre about
   700 Hz, too deep for a small black terrier) are retired; c (kyles' small dog) stays.
 SFX-08 worried whimpers: three whimpers cut from the pack's 'Sad Dog' (SFX-08_toto_whimper_b..d),
   next to the existing SFX-08_toto_whimper. Kept quiet and short for waiting behind a door.
 SFX-70 gate bell: one bell strike (Kenney heavy bell clang with a small bright ping from laleksic's bell)
   with a synthesized ring-out of about 4 s, for the pull-rope at the Emerald City gate.

    python SourceArt/audio/gen_toto_voice.py
"""
import os

import numpy as np
import soundfile as sf

ROOT = r"D:\GameDev\YellowBrickRoad"
SRC = os.path.join(ROOT, "SourceArt", "audio", "free_assets_20261025")
OUT = os.path.join(ROOT, "Assets", "_Project", "Audio", "Ch0")
OUT6 = os.path.join(ROOT, "Assets", "_Project", "Audio", "Ch6")
SR = 44100
DOG = os.path.join(SRC, "supplement_v2", "dog_pack", "unpacked", "Dog")


def load(path):
    d, r = sf.read(path, always_2d=True)
    m = d.mean(axis=1)
    if r != SR:
        t = np.arange(int(len(m) * SR / r)) * r / SR
        m = np.interp(t, np.arange(len(m)), m)
    return m.astype(np.float64)


def cut(x, start, dur, pad=0.01):
    a = max(0, int((start - pad) * SR))
    return x[a:int((start + dur + pad) * SR)].copy()


def fade(x, fin=0.004, fout=0.03):
    x = x.copy()
    a, b = min(len(x), int(fin * SR)), min(len(x), int(fout * SR))
    if a:
        x[:a] *= np.linspace(0, 1, a)
    if b:
        x[-b:] *= np.linspace(1, 0, b)
    return x


def norm(x, peak):
    return x * (peak / np.abs(x).max())


def write(folder, name, x):
    os.makedirs(folder, exist_ok=True)
    with sf.SoundFile(os.path.join(folder, name + ".ogg"), "w", SR, 1, format="OGG", subtype="VORBIS") as f:
        data = x.astype(np.float32)
        for i in range(0, len(data), 8192):
            f.write(data[i:i + 8192])
    print(f"  {name}.ogg  {len(x) / SR:5.2f}s")


def main():
    dog1 = load(os.path.join(DOG, "Dog 1.wav"))
    # Happy: two proper barks, a yip, and a yip-woof phrase. Peak 0.56 like the kept small-dog bark (c).
    write(OUT, "SFX-07_toto_bark_d", norm(fade(cut(dog1, 0.06, 0.37)), 0.56))
    write(OUT, "SFX-07_toto_bark_e", norm(fade(cut(dog1, 6.18, 0.37)), 0.56))
    write(OUT, "SFX-07_toto_bark_f", norm(fade(cut(dog1, 1.44, 0.15)), 0.5))
    write(OUT, "SFX-07_toto_bark_g", norm(fade(cut(dog1, 5.81, 0.74), fout=0.05), 0.56))
    for letter in "ab":
        for ext in (".ogg", ".ogg.meta"):
            p = os.path.join(OUT, f"SFX-07_toto_bark_{letter}{ext}")
            if os.path.exists(p):
                os.remove(p)
                print("  retired", os.path.basename(p))

    sad = load(os.path.join(DOG, "Sad Dog.wav"))
    for letter, (t, d) in zip("bcd", ((0.14, 1.41), (1.75, 0.93), (3.18, 0.56))):
        write(OUT, f"SFX-08_toto_whimper_{letter}", norm(fade(cut(sad, t, d), fin=0.02, fout=0.12), 0.45))

    # Gate bell: heavy clang + bright ping, then a comb-filter ring-out so it decays over ~4 s.
    clang = load(os.path.join(SRC, "unpacked", "kenney_impact", "Audio", "impactBell_heavy_000.ogg"))
    ping = load(os.path.join(ROOT, "SourceArt", "audio", "free_assets_ch1", "source", "oga_various_laleksic", "bell.wav"))
    n = int(4.2 * SR)
    dry = np.zeros(n)
    dry[:len(clang)] += norm(clang, 0.8)
    p = norm(ping[: int(1.2 * SR)], 0.5)
    dry[:len(p)] += p
    # The ring: the clang's own pitch (about 379 Hz) with its inharmonic bell partials, each dying away
    # over 2-4 s, laid under the recorded strike so the tail is a real ring and not just echo.
    t = np.arange(n) / SR
    for ratio, amp, t60 in ((1.0, 0.30, 4.0), (2.0, 0.22, 3.2), (2.76, 0.18, 2.6), (5.4, 0.08, 1.6)):
        dry += amp * np.sin(2 * np.pi * 379 * ratio * t) * 10 ** (-3 * t / t60) * np.minimum(1, t / 0.01)
    wet = np.zeros(n)
    for delay, g in ((0.0297, 0.93), (0.0371, 0.92), (0.0411, 0.91), (0.0437, 0.90)):
        d = int(delay * SR)
        y = dry.copy()
        for i in range(d, n):
            y[i] += g * y[i - d]
        wet += y
    x = dry + 0.10 * wet
    # A soft one-pole low-pass on the tail so the ring-out does not hiss.
    a = np.exp(-2 * np.pi * 5000 / SR)
    acc = 0.0
    for i in range(n):
        acc = (1 - a) * x[i] + a * acc
        x[i] = acc
    env = np.ones(n)
    k = int(2.0 * SR)
    env[-k:] = np.linspace(1, 0, k)
    write(OUT6, "SFX-70_gate_bell", norm(fade(x * env, fout=0.01), 0.85))


if __name__ == "__main__":
    main()
