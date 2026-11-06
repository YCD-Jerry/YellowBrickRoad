"""The P0 sounds of docs/audio/sfx_gaps_20261106.md (音效 session, 2026-11-06, the user said "先做P0").

  SFX-120 scarecrow steps (walk, 5)   SFX-121 tin woodman steps (5)   SFX-122 lion steps (5)
  SFX-165 / 166 / 167  the same three, run (the Footsteps run sets: k_Run)
  AMB-30 forest (loop)   AMB-31 deep forest (loop)   AMB-20 cornfield (loop)
  SFX-130 palace door opens (2)   SFX-131 palace door closes (2)
  SFX-132 pick up something small (3)   SFX-133 pick up something heavy (3)   UI-03 an item joins the bag (2)

Everything is cut and layered from CC0 recordings already in the repo (Kenney Impact Sounds, RPG Audio, Interface Sounds;
qubodup's wind1) and from our own SFX-17, SFX-32 and SFX-62; the rest is filtered noise. Sources: SourceArt/audio/P0_SOUND_SOURCES.md.
Files go to Assets/_Project/Audio/<folder> (see the table in main()).

    python SourceArt/audio/gen_p0_audio.py
"""
import os
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import gen_footsteps as g  # noqa: E402
import gen_ch7_audio as c7  # noqa: E402

SR = g.SR
AUD = g.AUD
OLD = os.path.join(HERE, "free_assets_20261025")
KI = os.path.join(OLD, "unpacked", "kenney_impact", "Audio")
KR = os.path.join(OLD, "unpacked", "kenney_rpg", "Audio")
KU = os.path.join(OLD, "unpacked", "kenney_interface", "Audio")
rng = np.random.default_rng(120)


def ki(name, i):
    return g.load(os.path.join(KI, f"{name}_00{i}.ogg"))


def kr(name):
    return g.load(os.path.join(KR, f"{name}.ogg"))


def ours(folder, name):
    return g.load(os.path.join(AUD, folder, name + ".ogg"))


def place(out, sound, at, gain=1.0):
    i = int(at * SR)
    s = sound[: max(0, len(out) - i)]
    out[i:i + len(s)] += s * gain


def bandnoise(seconds, lo, hi, seed):
    r = np.random.default_rng(seed)
    x = r.standard_normal(int(seconds * SR))
    return g.lowpass(g.highpass(x, lo), hi)


def gusts(seconds, seed, rate=0.25, depth=0.8):
    """A slow, random 0..1 swell: the wind's gusts."""
    r = np.random.default_rng(seed)
    n = int(seconds * SR)
    slow = g.lowpass(r.standard_normal(n), rate)
    slow = slow / np.abs(slow).max()
    return (1 - depth) + depth * (0.5 + 0.5 * slow)


def save(folder, code, label, items, length=None, peak=0.8, gains=None):
    for i, x in enumerate(items):
        x = g.finish(x, length if length else len(x) / SR, peak * (gains[i] if gains else 1.0))
        g.write(folder, f"{code}_{label}_{'abcdefgh'[i]}", x)
    print(f"  {code} {label}: {len(items)}")


# ---- companion steps ------------------------------------------------------------------------------------------

def scarecrow_step(i, run):
    body = g.lowpass(g.trim(ki("footstep_carpet", i % 5)), 2600)
    out = np.zeros(int(0.4 * SR))
    place(out, g.pitch(body, (0.95 + 0.03 * i) * (1.08 if run else 1.0)), 0.0, 0.85)
    cloth = g.highpass(g.trim(kr("cloth" + str(i % 4 + 1))), 1200)[: int(0.18 * SR)]
    place(out, cloth, 0.02, 0.35 if not run else 0.45)
    straw = bandnoise(0.12, 3000, 8000, 700 + i) * np.exp(-np.arange(int(0.12 * SR)) / (0.03 * SR))
    place(out, straw, 0.015, 0.22)
    return out


def tin_step(i, run):
    out = np.zeros(int(0.45 * SR))
    tin = g.lowpass(g.trim(ki("impactTin_medium", i % 5)), 5200)
    place(out, g.pitch(tin, (0.85 + 0.04 * i) * (1.06 if run else 1.0)), 0.0, 0.55)
    thud = g.lowpass(g.trim(ki("footstep_concrete", i % 5)), 1800)
    place(out, thud, 0.0, 0.55)
    click = g.pitch(kr("metalClick"), 0.9 + 0.05 * i)
    place(out, g.lowpass(g.trim(click), 6000), 0.035, 0.22)      # a stiff joint, a beat after the foot
    return out


def lion_step(i, run):
    out = np.zeros(int(0.5 * SR))
    pad = g.lowpass(g.trim(ki("impactSoft_heavy", i % 5)), 520)
    place(out, g.pitch(pad, (0.62 + 0.02 * i) * (1.1 if run else 1.0)), 0.0, 1.0)
    earth = g.lowpass(g.trim(ki("footstep_grass", i % 5)), 1500)
    place(out, g.pitch(earth, 0.75), 0.0, 0.45)
    return out


# ---- ambience --------------------------------------------------------------------------------------------------

def forest(seconds, seed, deep):
    n = int(seconds * SR)
    gust = gusts(seconds, seed)
    if deep:
        wind = bandnoise(seconds, 50, 380, seed + 1) * gust * 1.0
        leaf = bandnoise(seconds, 1500, 5000, seed + 2) * gust ** 2 * 0.05
        drone = np.sin(2 * np.pi * 43 * np.arange(n) / SR) * 0.03 * (0.6 + 0.4 * gusts(seconds, seed + 5, 0.1))
        bed = wind * 0.9 + leaf + drone
    else:
        wind = bandnoise(seconds, 70, 700, seed + 1) * gust * 0.7
        leaf = bandnoise(seconds, 2000, 7000, seed + 2) * gust ** 2 * 0.14
        bed = wind + leaf
    bed = bed / np.abs(bed).max() * 0.6
    creaks = [kr("creak1"), kr("creak2"), kr("creak3")]
    count = 4 if deep else 3
    for k in range(count):
        at = (seconds / (count + 1)) * (k + 1) + rng.uniform(-2, 2)
        c = g.lowpass(g.pitch(creaks[k % 3], rng.uniform(0.55, 0.7)), 1400)
        place(bed, c, at, 0.1 if deep else 0.07)
    if deep:
        for at in (seconds * 0.31, seconds * 0.74):          # a branch somewhere far off, once or twice a loop
            knock = g.lowpass(g.trim(ki("impactWood_heavy", 1)), 380)
            place(bed, g.pitch(knock, 0.7), at, 0.08)
    else:
        birds = [ours("Ch1", f"SFX-32_bird_{c}") for c in "abcd"]
        for k in range(5):                                    # a bird now and then, far off and dull
            b = g.lowpass(birds[k % 4], 3200)
            place(bed, b, seconds * (k + 0.5) / 5 + rng.uniform(-1.5, 1.5), 0.06)
    return bed


def cornfield(seconds, seed):
    gust = gusts(seconds, seed, rate=0.35, depth=0.85)
    rustle = bandnoise(seconds, 700, 3800, seed + 1) * gust ** 1.5 * 0.5
    low = bandnoise(seconds, 60, 450, seed + 2) * gust * 0.4
    bed = rustle + low
    bed = bed / np.abs(bed).max() * 0.55
    rust = [ours("Ch2", f"SFX-62_corn_rustle_{c}") if os.path.exists(os.path.join(AUD, "Ch2", f"SFX-62_corn_rustle_{c}.ogg"))
            else ours("Ch1", f"SFX-62_corn_rustle_{c}") for c in "abcd"]
    for k in range(9):
        place(bed, g.lowpass(rust[k % 4], 5000), seconds * (k + 0.5) / 9 + rng.uniform(-1, 1), 0.12)
    return bed


def main():
    # ---- companion steps
    for code, label, fn, folder in (("SFX-120", "scarecrow_step", scarecrow_step, "Ch2"),
                                    ("SFX-121", "tin_step", tin_step, "Ch3"),
                                    ("SFX-122", "lion_step", lion_step, "Ch4")):
        save(folder, code, label, [fn(i, False) for i in range(5)], length=0.32 if code != "SFX-122" else 0.42, peak=0.7)
    for code, label, fn, folder in (("SFX-165", "scarecrow_run", scarecrow_step, "Ch2"),
                                    ("SFX-166", "tin_run", tin_step, "Ch3"),
                                    ("SFX-167", "lion_run", lion_step, "Ch4")):
        save(folder, code, label, [fn(i, True) for i in range(5)], length=0.24 if code != "SFX-167" else 0.34, peak=0.75)

    # ---- ambience
    save("Ch3", "AMB-30", "forest", [c7.loopable(forest(42, 30, False), 42, 2.0)], peak=0.4)
    save("Ch4", "AMB-31", "deep_forest", [c7.loopable(forest(42, 31, True), 42, 2.0)], peak=0.4)
    save("Ch2", "AMB-20", "cornfield", [c7.loopable(cornfield(40, 20), 40, 2.0)], peak=0.4)

    # ---- the palace door
    opens, closes = [], []
    for k, (op, cl) in enumerate((("doorOpen_1", "doorClose_2"), ("doorOpen_2", "doorClose_4"))):
        out = np.zeros(int(2.4 * SR))
        door = g.lowpass(g.pitch(g.trim(kr(op)), 0.78 + 0.04 * k), 4500)
        place(out, door, 0.0, 0.9)
        cr = g.lowpass(g.pitch(kr("creak" + str(k + 1)), 0.6), 1800)
        place(out, cr, 0.25, 0.55)                                        # the long hinge
        latch = g.pitch(g.trim(kr("metalClick")), 0.7)
        place(out, g.lowpass(latch, 3500), 0.0, 0.4)                       # the great latch lifting
        opens.append(c7.echo(out, 0.09, 0.35, 3))
        out = np.zeros(int(2.0 * SR))
        slam = g.lowpass(g.pitch(g.trim(kr(cl)), 0.72 + 0.05 * k), 3800)
        place(out, slam, 0.0, 1.0)
        place(out, g.lowpass(g.trim(ki("impactWood_heavy", k)), 700), 0.0, 0.7)
        place(out, g.lowpass(g.pitch(g.trim(kr("metalLatch")), 0.7), 3500), 0.06, 0.4)
        closes.append(c7.echo(out, 0.1, 0.4, 3))
    save("Ch0", "SFX-130", "palace_door_open", opens, length=2.6, peak=0.8)
    save("Ch0", "SFX-131", "palace_door_close", closes, length=2.2, peak=0.85)

    # ---- picking up
    small = []
    for k, name in enumerate(("handleSmallLeather", "handleSmallLeather2", "beltHandle1")):
        s = g.trim(kr(name))
        small.append(g.pitch(s, 1.0 + 0.05 * k)[: int(0.35 * SR)])
    save("Ch0", "SFX-132", "pickup_small", small, length=0.35, peak=0.6)
    heavy = []
    for k in range(3):
        out = np.zeros(int(0.5 * SR))
        place(out, g.lowpass(g.trim(kr("dropLeather")), 2500), 0.0, 0.8)
        place(out, g.lowpass(g.pitch(g.trim(ki("impactMetal_light", k)), 0.8), 3000), 0.02, 0.45)
        heavy.append(out)
    save("Ch0", "SFX-133", "pickup_heavy", heavy, length=0.5, peak=0.65)
    bag = []
    for k, p in enumerate((1.3, 1.45)):
        out = np.zeros(int(0.7 * SR))
        t = np.arange(int(0.6 * SR)) / SR
        place(out, g.lowpass(g.pitch(g.trim(g.load(os.path.join(KU, "glass_003.ogg"))), p), 8000), 0.0, 0.8)
        place(out, np.sin(2 * np.pi * 1760 * p / 1.3 * t) * np.exp(-t / 0.12) * np.minimum(1, t / 0.004), 0.0, 0.06)
        bag.append(out)
    save("Ch0", "UI-03", "bag_add", bag, length=0.7, peak=0.4)


if __name__ == "__main__":
    main()
