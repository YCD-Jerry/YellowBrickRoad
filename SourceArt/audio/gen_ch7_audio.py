"""Chapter 7's sounds, first pass from CC0 (and a few CC BY) recordings (音效 session, 2026-11-05; docs/chapters/ch7_assets.md sound table).

Codes (new, Assets/_Project/Audio/Ch7/; the chapter plays them with AudioDirector.PlayAt / PlayFlat, a random variant each time):
  SFX-90 wolf howl (3)        SFX-91 wolf snarl and pounce (4)   SFX-92 crow caw (5)          SFX-93 bee swarm (2 short loops)
  SFX-94 spear drops (3)      SFX-95 flying monkey wings (3)     SFX-96 flying monkey screech (4)
  SFX-97 silver whistle (2)   SFX-98 golden cap spell (3)        SFX-99 iron bar trip and fall (3)
  SFX-100 umbrella swing (3)  SFX-101 water splash (4)           SFX-102 melting (3)           SFX-103 well pump (3)
  SFX-104 heart lost (2)      SFX-105 heart mended (2)
  AMB-70 castle: wind, fire-less cold, a drip (40 s loop)        AMB-71 night yard: crickets and a thin wind (40 s loop)
Music (MUS-70..74) comes from gen_chapter_music.py.

Sources (licences in SourceArt/audio/CH7_SOUND_SOURCES.md): 80 CC0 creature SFX (Chasersgaming), Wolf Monster Sound, Crow caw (Snabisch),
Crow, Single Bee sound (CC BY 3.0), Bat screeches, Evil Screech 1 (2DPIXX), Large Wings Flap (michaelvanham), Dragon Flap,
Whistle (mold / Kim Lightyear, CC BY 3.0), Cure Magic, Sand spell, 40 CC0 water / splash / slime SFX (rockseller), Steam release sounds
(XilliX), 30 CC0 SFX loops, Heartbeat (supergamez2014), Dripping water loop (supergamez2014), Kenney Impact Sounds, Kenney RPG Audio,
Nox_Sound's cloth whooshes, wind1 (qubodup), Crickets ambient noise (Wolfgang_/2DPIXX).

    python SourceArt/audio/gen_ch7_audio.py     (sources from the download folder fetched by dl_ch7.py; see the script's header)
"""
import glob
import os
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import gen_footsteps as g  # noqa: E402  (loading helpers, pitch, filters, writer)

SR = g.SR
ROOT = g.ROOT
SRC = os.path.join(HERE, "free_assets_ch7")
OLD = os.path.join(HERE, "free_assets_20261025")
KEN = os.path.join(OLD, "unpacked", "kenney_impact", "Audio")
KRPG = os.path.join(OLD, "unpacked", "kenney_rpg", "Audio")
rng = np.random.default_rng(7)
FOLDER = "Ch7"


def src(*parts):
    return os.path.join(SRC, *parts)


def echo(x, delay, gain, n=2):
    y = np.concatenate([x, np.zeros(int(delay * SR * n))])
    for k in range(1, n + 1):
        d = int(delay * SR * k)
        y[d:d + len(x)] += x * gain ** k
    return y


def hits(x, count, length, threshold=0.25, min_gap=0.25):
    win = int(0.01 * SR)
    env = np.convolve(np.abs(x), np.ones(win) / win, mode="same")
    peaks = []
    for i in np.argsort(env)[::-1]:
        if env[i] < threshold * env.max() or len(peaks) >= count * 6:
            break
        if all(abs(i - p) > int(min_gap * SR) for p in peaks):
            peaks.append(i)
    peaks = sorted(sorted(peaks, key=lambda p: -env[p])[:count])
    out = []
    for p in peaks:
        a = max(0, p - int(0.03 * SR))
        out.append(x[a: a + int(length * SR)])
    return out


def loopable(x, seconds, cross=1.5):
    x = x[: int(seconds * SR)]
    n = int(cross * SR)
    w = np.linspace(0, np.pi / 2, n)
    return np.concatenate([x[:n] * np.sin(w) + x[-n:] * np.cos(w), x[n:-n]])


def save(code, label, items, length=None, peak=0.8, folder=FOLDER):
    for i, x in enumerate(items):
        x = g.finish(x, length if length else len(x) / SR, peak)
        g.write(folder, f"{code}_{label}_{'abcdefgh'[i]}", x)
    print(f"  {code} {label}: {len(items)}")


def main():
    cre = src("80-cc0-creature-sfx", "x")
    # ---- wolves
    howl = g.trim(g.load(os.path.join(cre, "howl.ogg")))
    wolf = g.trim(g.load_any(src("wolf-monster-sound", "wolf_monster_6.mp3")))
    save("SFX-90", "wolf_howl", [echo(g.pitch(howl, 0.8), 0.22, 0.4), g.lowpass(echo(g.pitch(wolf, 0.92), 0.25, 0.35), 5000), echo(g.pitch(howl, 0.68), 0.3, 0.45, 3)], peak=0.8)
    snarls = [g.pitch(g.trim(g.load(os.path.join(cre, f"grunt_0{i}.ogg"))), 0.72) for i in (1, 2, 3)] + [g.pitch(g.trim(g.load(os.path.join(cre, "barking_01.ogg"))), 0.7)]
    save("SFX-91", "wolf_snarl", [g.lowpass(s, 4500) for s in snarls], length=0.9, peak=0.85)

    # ---- crows, bees
    caw = g.trim(g.load(src("crow-caw", "crow_caw.wav")))
    crow = g.trim(g.load(src("crow", "crow_0.ogg")))
    save("SFX-92", "crow_caw", [caw, g.pitch(caw, 0.9), crow, g.pitch(crow, 1.1), g.pitch(caw, 1.15)], length=0.7)
    bee = g.load(src("single-bee-sound", "x", "bee.wav"))
    swarms = []
    for seed in (1, 2):
        r = np.random.default_rng(seed)
        mix = np.zeros(int(3.4 * SR))
        for _ in range(7):
            b = g.pitch(bee, r.uniform(0.85, 1.2))
            start = int(r.uniform(0, 1.0) * SR)
            reps = np.tile(b, 3)[: len(mix) - start]
            mix[start: start + len(reps)] += reps * r.uniform(0.5, 1.0)
        swarms.append(g.lowpass(loopable(mix, 3.4, 0.5), 5500))
    save("SFX-93", "bee_swarm", swarms, peak=0.7)

    # ---- spears, wings, screech, whistle, spells
    metal = [g.load(os.path.join(KEN, f"impactMetal_light_00{i}.ogg")) for i in (0, 1, 2)]
    wood = [g.load(os.path.join(KEN, f"impactWood_heavy_00{i}.ogg")) for i in (0, 1, 2)]
    def clatter(m, w):
        out = np.zeros(int(0.9 * SR))
        for at, s in ((0.0, w), (0.11, g.pitch(m, 0.8)), (0.27, g.pitch(m, 0.9) * 0.6), (0.4, g.pitch(w, 1.2) * 0.4)):
            s = g.trim(s)
            i = int(at * SR)
            out[i:i + len(s)] += s[: len(out) - i]
        return out
    save("SFX-94", "spear_drop", [clatter(metal[i], wood[i]) for i in range(3)], length=0.9)
    wings = g.trim(g.load(src("large-wings-flap", "x", "wings_flap_large.ogg")))
    dragon = g.trim(g.load(src("dragon-flap-0", "dragonflap.wav")))
    save("SFX-95", "monkey_wings", [wings, g.pitch(wings, 1.15), g.pitch(dragon, 1.2)], length=1.4)
    bats = [g.trim(g.load(src("bat-screeches", "x", "ogg", f"bat_0{i}.ogg"))) for i in (1, 2, 3)]
    evil = g.trim(g.load(src("evil-screech-1", "evil_screech_1.ogg")))[: int(1.8 * SR)]
    save("SFX-96", "monkey_screech", [g.pitch(b, 0.68) for b in bats] + [g.pitch(evil, 1.1)], length=1.3)
    whistle = g.load(src("whistle", "Kim_Lightyear_-_Whistle.wav"))
    w = hits(whistle, 2, 0.9, threshold=0.35, min_gap=1.5)
    save("SFX-97", "silver_whistle", [g.pitch(x, 1.12) for x in w], length=0.8, peak=0.7)
    cure = [g.load(src("cure-magic", "x", f"Cure{i}.wav")) for i in (1, 2, 3, 4, 5)]
    sand = g.load(src("sand-spell", "sand-spell.flac"))
    save("SFX-98", "gold_cap_spell", [g.pitch(cure[0], 0.85), g.pitch(cure[1], 0.8), g.pitch(sand, 0.9)], length=1.8, peak=0.75)

    # ---- iron bar, umbrella, water, melting, well
    heavy_metal = [g.load(os.path.join(KEN, f"impactMetal_medium_00{i}.ogg")) for i in (0, 1, 2)]
    cloth = [g.load(os.path.join(KRPG, f"cloth{i}.ogg")) for i in (1, 2, 3)]
    def trip(m, c, w):
        out = np.zeros(int(1.2 * SR))
        for at, s in ((0.0, g.pitch(m, 0.8) * 0.8), (0.08, c * 0.8), (0.32, g.pitch(w, 0.9))):
            s = g.trim(s)
            i = int(at * SR)
            out[i:i + len(s)] += s[: len(out) - i]
        return out
    save("SFX-99", "bar_trip", [trip(heavy_metal[i], cloth[i], wood[i]) for i in range(3)], length=1.2)
    whooshes = g.load_any(os.path.join(OLD, "supplement_v2", "wind", "cloth_whooshes_hq_preview.mp3"))
    sw = hits(whooshes, 3, 0.6, threshold=0.4, min_gap=0.8)
    save("SFX-100", "umbrella_swing", [g.pitch(x, p) for x, p in zip(sw, (0.9, 1.0, 1.1))], length=0.55)
    save("SFX-101", "splash", [g.trim(g.load(src("40-cc0-water-splash-slime-sfx", "x", f"splash_{n:02d}.ogg"))) for n in (3, 5, 8, 11)], length=1.4)
    steam = [g.load(src("steam-release-sounds", "x", f"steam hisses - Marker #{i}.wav")) for i in (1, 2, 3)]
    save("SFX-102", "melt", [g.lowpass(g.pitch(s, p), 5000) for s, p in zip(steam, (0.85, 0.75, 0.7))], length=1.8, peak=0.7)
    pump = [g.load(src("30-cc0-sfx-loops", "x", f"pump_0{i}.ogg")) for i in (1, 2)]
    chain = g.load(os.path.join(KRPG, "chain_02.ogg")) if os.path.exists(os.path.join(KRPG, "chain_02.ogg")) else pump[0]
    save("SFX-103", "well_pump", [pump[0][: int(2.4 * SR)], pump[1][: int(2.4 * SR)], g.pitch(pump[0], 0.9)[: int(2.4 * SR)]], length=2.4, peak=0.7)

    # ---- hearts
    beat = g.load(src("heartbeat-single-sound", "heartbeat.mp3_.flac"))
    t = np.arange(int(0.5 * SR)) / SR
    thump = np.sin(2 * np.pi * 55 * t) * np.exp(-9 * t)
    lost = g.trim(beat)[: int(0.9 * SR)]
    save("SFX-104", "heart_lost", [lost + np.pad(thump, (0, max(0, len(lost) - len(thump))))[: len(lost)] * 0.4, g.pitch(lost, 0.85)], length=0.9)
    save("SFX-105", "heart_mended", [cure[3], cure[4]], length=1.8, peak=0.7)

    # ---- ambience
    wind = g.load(os.path.join(OLD, "sfx", "wind", "wind1.wav"))
    drip = g.load(src("dripping-water-loop", "atmosbasement.mp3_.flac"))
    amb2 = g.load(src("30-cc0-sfx-loops", "x", "ambient_02.ogg"))
    n = int(44 * SR)
    def bed(parts):
        out = np.zeros(n)
        for s, gain in parts:
            reps = np.tile(s, int(np.ceil(n / len(s))))[:n]
            out += reps * gain / (np.abs(s).max() + 1e-9)
        return out
    castle = g.lowpass(bed([(wind, 0.5), (drip, 0.35), (amb2, 0.18)]), 3500)
    save("AMB-70", "castle", [loopable(castle, 44, 2.0)], peak=0.45)
    crick = g.load_any(os.path.join(ROOT, "SourceArt", "audio", "free_assets_ch1", "source", "oga_crickets_wolfgang", "crickets_1.mp3"))
    night = bed([(crick, 0.55), (g.lowpass(wind, 900), 0.3)])
    save("AMB-71", "night_yard", [loopable(night, 44, 2.0)], peak=0.4)


if __name__ == "__main__":
    main()
