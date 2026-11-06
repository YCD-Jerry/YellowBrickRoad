"""Chapter 7's pot-scrubbing sounds (the 第七章 session asked, 2026-11-07).

  SFX-136 cloth_wipe a/b/c : a wet cloth wiping a copper pot, 0.3 s each, soft (played about every 0.34 s while the mouse is held)
  SFX-137 clean_ding       : the pot is clean: one clear small-bell / glass-cup "ding", 0.8 s, dying away naturally

Cut from Kenney RPG Audio cloth (CC0), Kenney Impact Sounds impactBell_heavy and impactGlass_light (CC0), with a little filtered noise
and a faint squeak; no new downloads. Sources: SourceArt/audio/CH7_SOUND_SOURCES.md.

The files are written to a staging folder first (D:\\GameDev\\_wip\\audio\\out\\Ch7), because nothing may be written into Assets/ while
the user plays (TEAM section 6, rule 12); copy them to Assets/_Project/Audio/Ch7/ once guard.ps1 returns 0.

    python SourceArt/audio/gen_ch7_chores.py [--assets]      (--assets writes straight into Assets/_Project/Audio/Ch7)
"""
import os
import sys

import numpy as np
import soundfile as sf

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import gen_footsteps as g  # noqa: E402

SR = g.SR
KI = os.path.join(HERE, "free_assets_20261025", "unpacked", "kenney_impact", "Audio")
KR = os.path.join(HERE, "free_assets_20261025", "unpacked", "kenney_rpg", "Audio")
STAGE = r"D:\GameDev\_wip\audio\out\Ch7"


def place(out, sound, at, gain=1.0):
    i = int(at * SR)
    s = sound[: max(0, len(out) - i)]
    out[i:i + len(s)] += s * gain


def bandnoise(seconds, lo, hi, seed):
    r = np.random.default_rng(seed)
    return g.lowpass(g.highpass(r.standard_normal(int(seconds * SR)), lo), hi)


def write(folder, name, x):
    os.makedirs(folder, exist_ok=True)
    with sf.SoundFile(os.path.join(folder, name + ".ogg"), "w", SR, 1, format="OGG", subtype="VORBIS") as f:
        data = x.astype(np.float32)
        for i in range(0, len(data), 8192):
            f.write(data[i:i + 8192])


def main():
    folder = os.path.join(g.AUD, "Ch7") if "--assets" in sys.argv else STAGE
    # ---- the wet cloth: a swish that swells and dies, grit of cloth over it, a faint squeak of cloth on metal
    for k, (seed, low, high) in enumerate(((11, 700, 3600), (12, 600, 3200), (13, 800, 4200))):
        n = int(0.32 * SR)
        t = np.arange(n) / SR
        swish = bandnoise(0.32, low, high, seed) * np.sin(np.pi * np.clip(t / 0.3, 0, 1)) ** 1.5
        cloth = g.highpass(g.trim(g.load(os.path.join(KR, f"cloth{k + 1}.ogg"))), 900)[:n]
        squeak = np.sin(2 * np.pi * (2300 + 500 * np.sin(np.pi * np.clip(t / 0.3, 0, 1))) * t) * np.sin(np.pi * np.clip(t / 0.3, 0, 1)) ** 3
        out = swish * 0.9
        out[: len(cloth)] += cloth * 0.45
        out += squeak * 0.05
        x = g.finish(out, 0.3, 0.45)
        write(folder, f"SFX-136_cloth_wipe_{'abc'[k]}", x)
    # ---- the ding: a small bell's body, a glass cup's tick on top, left to ring
    bell = g.trim(g.load(os.path.join(KI, "impactBell_heavy_000.ogg")))
    glass = g.trim(g.load(os.path.join(KI, "impactGlass_light_001.ogg")))
    out = np.zeros(int(1.0 * SR))
    place(out, g.lowpass(g.pitch(bell, 1.9), 7000), 0.0, 0.8)
    place(out, g.pitch(glass, 1.15), 0.0, 0.5)
    t = np.arange(int(0.8 * SR)) / SR
    place(out, np.sin(2 * np.pi * 2093 * t) * np.exp(-t / 0.22) * np.minimum(1, t / 0.003), 0.0, 0.1)     # the pitch it rings at (C7)
    x = g.finish(out, 0.85, 0.6)
    write(folder, "SFX-137_clean_ding", x)
    print("written to", folder)


if __name__ == "__main__":
    main()
