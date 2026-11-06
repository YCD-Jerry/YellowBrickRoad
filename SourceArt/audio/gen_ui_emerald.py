"""UI-EMERALD: the sound for getting an emerald (N-182, 2026-11-06) - a clear, gentle glass ding with a little glitter,
0.8 to 1.5 s, nothing like a game-console level-up. Three variants a little apart in pitch so a run of them does not repeat.

Made from Kenney Interface Sounds (CC0): glass_001 / glass_002 for the two tinks, glass_004 for the shimmer that follows;
under them a quiet synthesised pair of sine partials (a sixth and a ninth up, slowly dying) so the ding rings for a second.
Licence: SourceArt/audio/UI_EMERALD_SOURCES.md.

    python SourceArt/audio/gen_ui_emerald.py
"""
import os
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import gen_footsteps as g  # noqa: E402

SR = g.SR
KI = os.path.join(HERE, "free_assets_20261025", "unpacked", "kenney_interface", "Audio")


def place(out, sound, at, gain=1.0):
    i = int(at * SR)
    s = sound[: max(0, len(out) - i)]
    out[i:i + len(s)] += s * gain


def ring(freq, seconds, decay):
    t = np.arange(int(seconds * SR)) / SR
    return np.sin(2 * np.pi * freq * t) * np.exp(-t / decay) * np.minimum(1, t / 0.004)


def main():
    tink1 = g.trim(g.load(os.path.join(KI, "glass_001.ogg")))
    tink2 = g.trim(g.load(os.path.join(KI, "glass_002.ogg")))
    shimmer = g.trim(g.load(os.path.join(KI, "glass_004.ogg")))
    for k, (p, base) in enumerate(((1.0, 1568.0), (1.06, 1661.0), (0.94, 1480.0))):
        out = np.zeros(int(1.5 * SR))
        place(out, g.lowpass(g.pitch(tink1, p), 9000), 0.0, 0.9)
        place(out, g.lowpass(g.pitch(tink2, p * 1.5), 9000), 0.13, 0.7)          # a fifth up, a beat later: the "ding-ding"
        place(out, ring(base, 1.3, 0.35), 0.0, 0.16)
        place(out, ring(base * 1.5, 1.2, 0.30), 0.13, 0.12)
        place(out, g.highpass(g.pitch(shimmer, p), 3000), 0.16, 0.35)             # the glitter
        x = g.finish(out, 1.4, 0.5)
        g.write("Ch0", f"UI-EMERALD_{'abc'[k]}", x)
        print("UI-EMERALD", 'abc'[k], round(len(x) / SR, 2), "s")


if __name__ == "__main__":
    main()
