"""Chapter 8's sounds, first pass from CC0 recordings (音效 session, 2026-11-06; docs/chapters/ch8_assets.md sound table).

Codes (Assets/_Project/Audio/Ch8/): the music MUS-80 to 83 is not here (MUS-80 is the Over the Rainbow arrangement, which needs a
licensed or our own recording; see docs/chapters/ch8_assets.md).
  AMB-80 plaza crowd (cheer and murmur, loop)      SFX-110 the crowd calls goodbye (3)      SFX-111 the screen falls (3)
  SFX-112 the rope snaps (3)                       SFX-113 balloon filling (2)              AMB-81 the balloon's fire (loop)
  SFX-114 cats: Oz's mew and the real one (4)      SFX-115 heel clicks, each variant higher: _a, _b, _c (3)
  SFX-116 wind howls, three heavy steps (3)        SFX-117 tumbling on the grass (3)        AMB-82 Kansas evening (loop)
  SFX-118 milking (3)                              SFX-119 watering can (2)

Sources: Meow (dino1489), Cat Purr and Meow, Kitten Mew, Fireplace Sound loop (StarNinjas), Applause in a large hall (CC0),
Crowd Shouting/Speaking Ambience (CC0), 40 CC0 water / splash / slime SFX (rockseller), Kenney Impact Sounds and RPG Audio (CC0),
wind1 (qubodup), Yo Frankie grass steps (Raagan, CC BY 3.0), Crickets ambient noise (Wolfgang_). Milking and the rope's snap are
made from filtered noise and a little tone; the rest are cut from the recordings. Licences: SourceArt/audio/CH8_SOUND_SOURCES.md.

    python SourceArt/audio/dl_ch8.py ; python SourceArt/audio/gen_ch8_audio.py
"""
import glob
import os
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import gen_footsteps as g  # noqa: E402
import gen_ch7_audio as c7  # noqa: E402

SR = g.SR
ROOT = g.ROOT
SRC = os.path.join(HERE, "free_assets_ch8")
SRC7 = os.path.join(HERE, "free_assets_ch7")
OLD = os.path.join(HERE, "free_assets_20261025")
KEN, KRPG = c7.KEN, c7.KRPG
FOLDER = "Ch8"
rng = np.random.default_rng(8)


def save(code, label, items, length=None, peak=0.8, gains=None):
    """gains: per-variant factor on the peak, to even out loudness between recordings."""
    for i, x in enumerate(items):
        x = g.finish(x, length if length else len(x) / SR, peak * (gains[i] if gains else 1.0))
        g.write(FOLDER, f"{code}_{label}_{'abcdefgh'[i]}", x)
    print(f"  {code} {label}: {len(items)}")


def bandnoise(seconds, lo, hi, seed):
    r = np.random.default_rng(seed)
    x = r.standard_normal(int(seconds * SR))
    return g.lowpass(g.highpass(x, lo), hi)


def place(out, sound, at, gain=1.0):
    i = int(at * SR)
    s = sound[: max(0, len(out) - i)]
    out[i:i + len(s)] += s * gain


def main():
    # ---- crowd
    shout = g.load(os.path.join(SRC, "crowd-shoutingspeaking-ambience", "crowd_shouting_0.ogg"))
    clap = g.load(os.path.join(SRC, "applause-in-a-large-hall-or-church", "applause-clapping-church-crowd-immersive.wav"))
    n = int(41 * SR)
    bed = np.zeros(n)
    bed[:min(n, len(shout))] += g.lowpass(shout[:n], 2200) * 0.5 / np.abs(shout).max()
    bed[:min(n, len(clap))] += g.lowpass(clap[:n], 4000) * 0.45 / np.abs(clap).max()
    save("AMB-80", "plaza_crowd", [c7.loopable(bed, 41, 2.0)], peak=0.22)
    # "goodbye": a swell out of the shouting, three different stretches
    env = np.convolve(np.abs(shout), np.ones(int(0.2 * SR)) / int(0.2 * SR), mode="same")
    starts = [int(i) for i in np.argsort(env)[::-1]]
    picks, chosen = [], []
    for s in starts:
        if all(abs(s - c) > 4 * SR for c in chosen) and s > 1 * SR and s < len(shout) - 3 * SR:
            chosen.append(s)
        if len(chosen) == 3:
            break
    for s in sorted(chosen):
        seg = shout[s - int(0.8 * SR): s + int(1.8 * SR)].copy()
        seg *= np.minimum(1, np.linspace(0, 3, len(seg)))      # a swell in
        picks.append(seg)
    save("SFX-110", "crowd_goodbye", picks, length=2.6, peak=0.4)

    # ---- the screen falls, the rope snaps, the balloon fills
    wood = [g.load(os.path.join(KEN, f"impactWood_heavy_00{i}.ogg")) for i in (0, 1, 2)]
    cloth = [g.load(os.path.join(KRPG, f"cloth{i}.ogg")) for i in (1, 2, 3)]
    def fall(w, c):
        out = np.zeros(int(1.6 * SR))
        place(out, g.trim(g.pitch(w, 0.85)), 0.0, 1.0)
        place(out, g.trim(c), 0.05, 0.9)
        place(out, g.trim(g.pitch(w, 0.7)), 0.45, 0.6)
        place(out, g.trim(g.pitch(c, 1.1)), 0.5, 0.5)
        return out
    save("SFX-111", "screen_falls", [fall(wood[i], cloth[i]) for i in range(3)], length=1.6)
    snaps = []
    for seed in (1, 2, 3):
        out = np.zeros(int(1.0 * SR))
        crack = g.highpass(bandnoise(0.02, 800, 9000, seed), 1500) * np.exp(-np.arange(int(0.02 * SR)) / (0.003 * SR))
        place(out, crack, 0.0, 1.0)
        t = np.arange(int(0.6 * SR)) / SR
        rasp = bandnoise(0.6, 1200, 4500, seed + 10) * np.exp(-t / 0.12) * (0.6 + 0.4 * np.sin(2 * np.pi * (28 + 6 * seed) * t))
        place(out, rasp, 0.0, 0.5)
        place(out, g.trim(g.pitch(wood[seed - 1], 0.75)), 0.12, 0.45)
        snaps.append(out)
    save("SFX-112", "rope_snap", snaps, length=1.0)
    whoosh = g.load_any(os.path.join(OLD, "supplement_v2", "wind", "cloth_whooshes_hq_preview.mp3"))
    fills = []
    for seed, p0 in ((1, 0.9), (2, 1.0)):
        r = np.random.default_rng(seed)
        out = np.zeros(int(3.0 * SR))
        for k in range(9):
            seg = c7.hits(whoosh, 1, 0.5, threshold=0.3)[0]
            place(out, g.pitch(seg, p0 + 0.03 * k), 0.15 + 0.28 * k, 0.4 + 0.07 * k)
        fills.append(out)
    save("SFX-113", "balloon_fill", fills, length=3.0, peak=0.95)
    fire = g.load(os.path.join(SRC, "fireplace-sound-loop", "fire.wav"))
    save("AMB-81", "balloon_fire", [c7.loopable(fire[: int(29 * SR)], 29, 1.5)], peak=0.9)

    # ---- cats, heel clicks, wind steps, tumble
    cats = [g.trim(g.load(os.path.join(SRC, "meow", "Meow.ogg"))), g.trim(g.load(os.path.join(SRC, "cat-purr-meow", "cat_mewfood.wav"))),
            g.trim(g.load(os.path.join(SRC, "cat-purr-meow", "cat_mewpurr.wav")))[: int(1.2 * SR)], g.trim(g.load(os.path.join(SRC, "kitten-mew", "kitten_mew-1.wav")))]
    save("SFX-114", "cat_mew", cats, length=1.4, peak=0.75, gains=[1, 1, 1, 0.4])    # the kitten sample is dense, so it sits lower on the peak
    glass = [g.load(os.path.join(KEN, f"impactGlass_light_00{i}.ogg")) for i in (0, 1, 2)]
    clicks = [g.pitch(g.trim(glass[i]), p) for i, p in enumerate((1.0, 1.19, 1.41))]
    save("SFX-115", "heel_click", clicks, length=0.4, peak=0.6)
    wind = g.load(os.path.join(OLD, "sfx", "wind", "wind1.wav"))
    steps = []
    for seed in (0, 1, 2):
        out = np.zeros(int(3.4 * SR))
        w = wind[int((2 + 5 * seed) * SR): int((2 + 5 * seed + 3.4) * SR)]
        w = g.lowpass(w, 2500)
        out[: len(w)] += w / np.abs(w).max() * 0.55 * np.minimum(1, np.linspace(0.2, 1.6, len(w)))
        for k, at in enumerate((0.9, 1.55, 2.2)):
            t = np.arange(int(0.5 * SR)) / SR
            thump = np.sin(2 * np.pi * 60 * t) * np.exp(-8 * t)
            place(out, thump, at, 0.8)
            place(out, g.lowpass(g.trim(g.pitch(wood[(seed + k) % 3], 0.7)), 900), at, 0.7)
        steps.append(out)
    save("SFX-116", "wind_three_steps", steps, length=3.4, peak=0.8)
    grass = [g.load(os.path.join(HERE, "free_assets_footsteps", "frankie", f)) for f in ("grass_l.flac", "grass_r.flac")]
    tumbles = []
    for seed in (0, 1, 2):
        out = np.zeros(int(1.8 * SR))
        for k, at in enumerate((0.0, 0.22, 0.5, 0.8, 1.1)):
            place(out, g.pitch(g.trim(grass[k % 2]), 0.8 + 0.05 * k), at + 0.03 * seed, 0.9)
        place(out, g.trim(cloth[seed]), 0.05, 0.9)
        place(out, g.trim(g.pitch(cloth[(seed + 1) % 3], 0.9)), 0.6, 0.7)
        place(out, g.lowpass(g.trim(g.pitch(wood[seed], 0.6)), 700), 0.1, 0.6)
        tumbles.append(out)
    save("SFX-117", "tumble_grass", tumbles, length=1.8)

    # ---- milking, the watering can
    milk = []
    for seed, rate in ((1, 3.6), (2, 4.2), (3, 3.2)):
        out = np.zeros(int(2.4 * SR))
        t = 0.05
        k = 0
        while t < 2.1:
            dur = 0.09
            burst = bandnoise(dur, 1800 + 200 * (k % 3), 7000, seed * 100 + k) * np.hanning(int(dur * SR))
            place(out, burst, t, 0.8)
            tt = np.arange(int(0.12 * SR)) / SR
            place(out, np.sin(2 * np.pi * (520 + 18 * k) * tt) * np.exp(-tt / 0.03), t + 0.04, 0.3)      # the pail fills: the ring climbs
            t += 1 / rate * rng.uniform(0.9, 1.1)
            k += 1
        milk.append(out)
    save("SFX-118", "milking", milk, length=2.4, peak=0.7)
    water = [g.load(os.path.join(SRC7, "40-cc0-water-splash-slime-sfx", "x", f"loop_water_0{i}.ogg")) for i in (1, 2)]
    save("SFX-119", "watering_can", [x[: int(2.8 * SR)] for x in water], length=2.8, peak=0.6)

    # ---- Kansas evening
    breeze = g.load(os.path.join(ROOT, "Assets", "_Project", "Audio", "Ch0", "AMB-01_prairie_breeze.ogg"))
    crick = g.load_any(os.path.join(HERE, "free_assets_ch1", "source", "oga_crickets_wolfgang", "crickets_1.mp3"))
    bell = g.lowpass(g.load(os.path.join(ROOT, "Assets", "_Project", "Audio", "Ch1", "SFX-30_bell_c.ogg")), 1800)
    n = int(44 * SR)
    def tile(s):
        return np.tile(s, int(np.ceil(n / len(s))))[:n]
    bed = tile(breeze) / np.abs(breeze).max() * 0.6 + tile(crick) / np.abs(crick).max() * 0.35
    for at in (9.0, 25.0, 37.0):         # a cow's bell, far off
        place(bed, bell, at, 0.12)
    save("AMB-82", "kansas_evening", [c7.loopable(bed, 44, 2.0)], peak=0.45)


if __name__ == "__main__":
    main()
