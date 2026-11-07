"""Chapter 7's three house chores, remade (N-228, the 第七章 session asked 2026-11-07; docs/briefs/ch7-chores-n228.md).

  SFX-171 log_on_grate    wood laid on the iron rack: a dull thud of wood on iron (3)
  SFX-172 ignite          the "whoomp" of a fire catching, 0.4 s (3)
  SFX-173 fire_flare      the fire leaps: a swell and crackle, about 1 s (3)
  SFX-174 stain_gleam     a stain rubbed off: one small bright glint, like a spark on brass (3)
  SFX-175 broom_sweep     the broom over the floor, 0.3 s a stroke, can be chained (3)
  SFX-176 ash_into_pan    ash swept into the pan: a soft puff (3)
  SFX-177 sack_rim_rub    coarse sacking dragged over the rim of a tin pail (3)
  SFX-178 sack_out_bucket the sack out of the pail and onto the floor: a soft thump with a clank of the rim (3)

Cut and layered from Kenney Impact Sounds and RPG Audio (CC0), our own fire loop (StarNinjas "Fireplace Sound loop", CC0) and
filtered noise. All flat (not 3D), meant for AudioDirector.PlayFlat. Sources: SourceArt/audio/CH7_SOUND_SOURCES.md.

Written to a staging folder (D:\\GameDev\\_wip\\audio\\out\\Ch7b) because nothing may go into Assets/ while the user plays
(TEAM section 6, rule 12); pass --assets to write straight into Assets/_Project/Audio/Ch7.
"""
import os
import sys

import numpy as np
import soundfile as sf

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import gen_footsteps as g  # noqa: E402

SR = g.SR
OLD = os.path.join(HERE, "free_assets_20261025", "unpacked")
KI = os.path.join(OLD, "kenney_impact", "Audio")
KR = os.path.join(OLD, "kenney_rpg", "Audio")
KU = os.path.join(OLD, "kenney_interface", "Audio")
FIRE = os.path.join(HERE, "free_assets_ch8", "fireplace-sound-loop", "fire.wav")
STAGE = r"D:\GameDev\_wip\audio\out\Ch7b"


def ki(name, i):
    return g.load(os.path.join(KI, f"{name}_00{i}.ogg"))


def kr(name):
    return g.load(os.path.join(KR, f"{name}.ogg"))


def place(out, sound, at, gain=1.0):
    i = int(at * SR)
    s = sound[: max(0, len(out) - i)]
    out[i:i + len(s)] += s * gain


def noise(seconds, lo, hi, seed):
    r = np.random.default_rng(seed)
    return g.lowpass(g.highpass(r.standard_normal(int(seconds * SR)), lo), hi)


def env(n, attack, decay):
    t = np.arange(n) / SR
    return np.minimum(1, t / max(attack, 1e-4)) * np.exp(-t / decay)


def write(folder, name, x):
    os.makedirs(folder, exist_ok=True)
    with sf.SoundFile(os.path.join(folder, name + ".ogg"), "w", SR, 1, format="OGG", subtype="VORBIS") as f:
        data = x.astype(np.float32)
        for i in range(0, len(data), 8192):
            f.write(data[i:i + 8192])


def main():
    folder = os.path.join(g.AUD, "Ch7") if "--assets" in sys.argv else STAGE

    def save(code, label, items, length, peak):
        for i, x in enumerate(items):
            write(folder, f"{code}_{label}_{'abc'[i]}", g.finish(x, length, peak))
        print(f"  {code} {label}: {len(items)}")

    fire = g.load(FIRE)

    # 171: wood laid on the rack
    items = []
    for k in range(3):
        out = np.zeros(int(0.7 * SR))
        place(out, g.lowpass(g.pitch(g.trim(ki("impactWood_heavy", k)), 0.8), 1400), 0.0, 0.9)
        place(out, g.lowpass(g.pitch(g.trim(ki("impactMetal_heavy", k)), 0.6), 1800), 0.01, 0.35)
        items.append(out)
    save("SFX-171", "log_on_grate", items, 0.6, 0.7)

    # 172: ignition, a soft whoomp
    items = []
    for k in range(3):
        n = int(0.5 * SR)
        body = noise(0.5, 150 + 30 * k, 1500 + 200 * k, 40 + k) * env(n, 0.04, 0.12)
        thump = np.sin(2 * np.pi * (60 + 6 * k) * np.arange(n) / SR) * env(n, 0.01, 0.1)
        items.append(body * 0.8 + thump * 0.5)
    save("SFX-172", "ignite", items, 0.45, 0.65)

    # 173: the fire leaps: a swell of rushing air under real crackle
    items = []
    for k in range(3):
        n = int(1.2 * SR)
        t = np.arange(n) / SR
        swell = noise(1.2, 200, 3500, 50 + k) * np.sin(np.pi * np.clip(t / 1.1, 0, 1)) ** 2
        crackle = g.highpass(fire[int((3 + 5 * k) * SR): int((3 + 5 * k) * SR) + n], 1500)
        crackle = crackle / (np.abs(crackle).max() + 1e-9) * (np.sin(np.pi * np.clip(t / 1.1, 0, 1)) ** 1.0)
        items.append(swell * 0.8 + crackle * 0.5)
    save("SFX-173", "fire_flare", items, 1.1, 0.7)

    # 174: the glint: one small bright tick and a thin ring, like a spark off brass
    items = []
    glass = g.trim(g.load(os.path.join(KU, "glass_005.ogg")))
    for k, p in enumerate((1.6, 1.85, 2.1)):
        out = np.zeros(int(0.5 * SR))
        place(out, g.lowpass(g.pitch(glass, p), 10000), 0.0, 0.8)
        t = np.arange(int(0.4 * SR)) / SR
        place(out, np.sin(2 * np.pi * 3136 * (p / 1.6) * t) * np.exp(-t / 0.07) * np.minimum(1, t / 0.002), 0.0, 0.12)
        items.append(out)
    save("SFX-174", "stain_gleam", items, 0.45, 0.5)

    # 175: the broom, one stroke
    items = []
    for k in range(3):
        n = int(0.34 * SR)
        t = np.arange(n) / SR
        stroke = noise(0.34, 1300 + 200 * k, 6500, 60 + k) * np.sin(np.pi * np.clip(t / 0.32, 0, 1)) ** 1.2
        grit = g.highpass(g.trim(kr(f"cloth{k + 2}")), 2500)[:n]
        out = stroke * 0.9
        out[: len(grit)] += grit * 0.25
        items.append(out)
    save("SFX-175", "broom_sweep", items, 0.32, 0.5)

    # 176: ash into the pan
    items = []
    for k in range(3):
        n = int(0.45 * SR)
        puff = noise(0.45, 250, 2200 - 200 * k, 70 + k) * env(n, 0.012, 0.09)
        soft = g.lowpass(g.pitch(g.trim(ki("impactSoft_medium", k)), 0.7), 700)
        out = puff * 0.9
        place(out, soft, 0.0, 0.5)
        items.append(out)
    save("SFX-176", "ash_into_pan", items, 0.4, 0.55)

    # 177: coarse sacking dragged over a tin rim
    items = []
    tin = g.trim(ki("impactTin_medium", 1))
    for k in range(3):
        n = int(0.55 * SR)
        t = np.arange(n) / SR
        rasp = noise(0.55, 700, 4800, 80 + k) * (0.6 + 0.4 * np.sin(2 * np.pi * (22 + 5 * k) * t)) * np.sin(np.pi * np.clip(t / 0.52, 0, 1))
        out = rasp * 0.8
        place(out, g.lowpass(g.pitch(tin, 0.9 + 0.05 * k), 3500), 0.0, 0.18)       # the rim answers once, faintly
        items.append(out)
    save("SFX-177", "sack_rim_rub", items, 0.5, 0.5)

    # 178: the sack out of the pail: a soft thump on the floor, the rim clanking against the pail
    items = []
    for k in range(3):
        out = np.zeros(int(0.9 * SR))
        place(out, g.lowpass(g.pitch(g.trim(ki("impactSoft_heavy", k)), 0.7), 450), 0.0, 1.0)
        dust = noise(0.5, 300, 2500, 90 + k) * env(int(0.5 * SR), 0.02, 0.1)
        place(out, dust, 0.0, 0.35)
        place(out, g.lowpass(g.pitch(g.trim(ki("impactTin_medium", k)), 0.7), 3800), 0.06, 0.4)
        items.append(out)
    save("SFX-178", "sack_out_bucket", items, 0.8, 0.7)
    print("written to", folder)


if __name__ == "__main__":
    main()
