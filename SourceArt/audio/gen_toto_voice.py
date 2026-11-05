"""Toto's voice and the Emerald City gate bell (音效 session, 2026-11-05; user notes N-84, N-107).

All sources are CC0 recordings already in SourceArt/audio/free_assets_20261025 (licences in
free_assets_20261025/README_v2.md, free_assets_ch1/SOURCE_LICENSES_v1.md, and TOTO_VOICE_SOURCES.md).

 SFX-07 happy barks: small-dog barks and yips cut from the 'Dog 1' pitched copy of the pauliuw dog pack
   (SFX-07_toto_bark_d..g). The two barks from the big-dog mono recording (a, b; spectral centre about
   700 Hz, too deep for a small black terrier) are retired; c (kyles' small dog) stays.
 SFX-08 worried whimpers: three whimpers cut from the pack's 'Sad Dog' (SFX-08_toto_whimper_b..d),
   next to the existing SFX-08_toto_whimper. Kept quiet and short for waiting behind a door.
 SFX-70 gate bell: a silvery two-ping tinkle of about 2.4 s (the book's "a silvery tinkle"), for the pull-rope
   at the Emerald City gate.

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

    # Gate bell: the book says "a silvery tinkle", so two small bright pings (laleksic's bell, then
    # rubberduck's bell_02 a little higher and softer) with a short shimmer of high partials, about 2.2 s.
    ping_a = load(os.path.join(ROOT, "SourceArt", "audio", "free_assets_ch1", "source", "oga_various_laleksic", "bell.wav"))
    ping_b = load(os.path.join(ROOT, "SourceArt", "audio", "free_assets_ch1", "source", "oga_100cc0_rubberduck", "bell_02.ogg"))
    n = int(2.4 * SR)
    t = np.arange(n) / SR
    x = np.zeros(n)
    a_ = norm(ping_a[: int(1.5 * SR)], 0.7)
    x[:len(a_)] += a_
    off = int(0.32 * SR)
    b_ = norm(ping_b, 0.45)
    x[off:off + len(b_)] += b_
    for start, amp in ((0.0, 0.10), (0.32, 0.06)):
        tt = np.clip(t - start, 0, None)
        for f, ratio_amp, t60 in ((3263, 1.0, 1.4), (5200, 0.45, 1.0), (7900, 0.2, 0.7)):
            x += amp * ratio_amp * np.sin(2 * np.pi * f * tt) * 10 ** (-3 * tt / t60) * (t >= start) * np.minimum(1, tt / 0.004)
    # A little room: two soft echoes.
    for delay, g in ((0.071, 0.22), (0.113, 0.12)):
        d = int(delay * SR)
        x[d:] += g * x[:-d].copy()
    env = np.ones(n)
    k = int(0.9 * SR)
    env[-k:] = np.linspace(1, 0, k)
    write(OUT6, "SFX-70_gate_bell", norm(fade(x * env, fout=0.01), 0.8))


if __name__ == "__main__":
    main()
