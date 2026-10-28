"""Prologue sounds, second pass (2026-10-29, docs/chapters/ch0_asset_needs.md section 2): the codes that were
still synthesized placeholders or stand-ins get CC0 recordings, from SourceArt/audio/free_assets_ch0_sfx
(sources and licences in its README). Same rules as swap_free_sfx.py: the AUD-001 code stays in the file name,
each file is matched to the loudness of the placeholder it replaces, beds loop with an equal-power crossfade.

  SFX-09 under the bed   claws on bare wood ("Skittering Dog"), muffled as if under the bed frame, 2 variants
  SFX-20 Toto slipping   the same recording, its densest slide
  SFX-16 house lifting   a big wooden groan: "Tree Creaking" slowed to a house's pitch, a floorboard creak on top
  SFX-25 colour chime    two chime phrases out of "Wind Chimes", raised an octave to sound glassy
  UI-02  prompt tick     Kenney Interface glass tick, short
  AMB-03 cyclone outside the existing wind bed with a slow low swirl under it (the same wind an octave down)

SFX-06/07/08 (paws, barks, whimper) already are CC0 small-dog recordings from the first pass and stay.

    uv run --no-project --with numpy --with soundfile python SourceArt/audio/swap_free_sfx_v2.py
"""
import os
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import swap_free_sfx as base  # noqa: E402  (trim, fade, hits, loopable, lowpass, write, rms, SR)

SR = base.SR
HERE = os.path.dirname(os.path.abspath(__file__))
NEW = os.path.join(HERE, "free_assets_ch0_sfx")
OLD = os.path.join(HERE, "free_assets_20261025")


def load(path):
    keep = base.SRC
    base.SRC = os.path.dirname(path)
    try:
        return base.load(os.path.basename(path))
    finally:
        base.SRC = keep


def resample(x, factor):
    """Play `factor` times slower (and lower): 1.33 = a third longer, about five semitones down."""
    t = np.arange(int(len(x) * factor)) / factor
    return np.interp(t, np.arange(len(x)), x)


def loudest_window(x, seconds, step=0.05):
    n, s = int(seconds * SR), int(step * SR)
    best, at = -1.0, 0
    for i in range(0, max(1, len(x) - n), s):
        r = base.rms(x[i:i + n])
        if r > best:
            best, at = r, i
    return x[at:at + n]


def onset_windows(x, count, seconds, min_gap):
    """`count` windows of `seconds` that each start on a clear onset, loudest first, at least `min_gap` apart."""
    win = int(0.02 * SR)
    env = np.convolve(np.abs(x), np.ones(win) / win, mode="same")
    rise = np.maximum(0, np.diff(env, prepend=env[0]))
    order = np.argsort(rise)[::-1]
    picks = []
    for i in order:
        if len(picks) >= count:
            break
        if i + int(seconds * SR) >= len(x):
            continue
        if all(abs(i - p) > int(min_gap * SR) for p in picks):
            picks.append(int(i))
    return [x[max(0, p - int(0.01 * SR)): p + int(seconds * SR)] for p in picks]


def main():
    skitter = load(os.path.join(NEW, "source", "skittering_dog_199919_hq_preview.mp3"))
    # Under the bed: two half-second bursts of claws, the top taken off so they sound boxed in.
    for letter, burst in zip("ab", base.hits(skitter, 2, min_gap=1.5, length=0.8, threshold=0.3)):
        base.write(f"SFX-09_under_bed_{letter}", base.fade(base.lowpass(burst, 2800), fade_out=0.15), reference="SFX-09_under_bed_a")
    slide = loudest_window(skitter, 0.6)
    base.write("SFX-20_toto_slip", base.fade(slide, fade_in=0.01, fade_out=0.12))

    creak = load(os.path.join(NEW, "source", "tree_creak.flac"))
    groan = resample(base.trim(creak), 1.33)
    floor = load(os.path.join(NEW, "unpacked", "laleksic", "floor_creak2.wav"))
    floor = base.trim(floor) * 0.5
    n = max(len(groan), int(0.4 * SR) + len(floor))
    mix = np.zeros(n)
    mix[:len(groan)] += groan
    mix[int(0.4 * SR):int(0.4 * SR) + len(floor)] += floor
    mix = mix[: int(3.6 * SR)]
    base.write("SFX-16_house_lift", base.fade(mix, fade_in=0.05, fade_out=0.6))

    # The pack's chimes are tubes tuned low (fundamentals 270-450 Hz); the brief wants a soft glassy chime, so the
    # brightest loop is raised an octave (twice as fast), with only the very top taken off.
    chimes = resample(load(os.path.join(NEW, "unpacked", "chimes", "Free Wind Chimes Ogg", "wind_chimes_loop_1.ogg")), 0.5)
    for letter, phrase in zip("ab", onset_windows(chimes, 2, 1.6, min_gap=8.0)):
        soft = base.lowpass(phrase, 9000)
        base.write(f"SFX-25_color_bloom_{letter}", base.fade(soft, fade_in=0.005, fade_out=0.6), reference="SFX-25_color_bloom_a")

    tick = load(os.path.join(OLD, "unpacked", "kenney_interface", "Audio", "glass_002.ogg"))
    base.write("UI-02_prompt_tick", base.fade(base.trim(tick)[: int(0.22 * SR)], fade_out=0.06))

    wind = load(os.path.join(OLD, "sfx", "wind", "wind1.wav"))
    bed = wind[: int(42 * SR)]
    swirl = base.lowpass(resample(wind, 2.0)[: len(bed)], 180) * 1.6
    swirl *= 0.75 + 0.25 * np.sin(2 * np.pi * np.arange(len(bed)) / SR / 7.0)   # a slow swell every 7 s
    base.write("AMB-03_cyclone_outside", base.loopable(bed + swirl, crossfade=2.0))


if __name__ == "__main__":
    os.chdir(base.ROOT)
    main()
