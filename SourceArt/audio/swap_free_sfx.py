"""Swap the prologue's synthesized placeholder sounds for the free CC0 recordings Codex collected
(SourceArt/audio/free_assets_20261025, first candidates of scene_selection_v2.md).

Each replacement keeps its AUD-001 code in the file name, so the game picks it up unchanged, and is
matched to the loudness (RMS) of the placeholder it replaces so the mix stays balanced. Long
recordings (dog paws, barks, cloth whooshes) are cut into single hits. Ambience beds get an
equal-power crossfade at the seam so they loop. Codes without a proper candidate (SFX-16 house
lift, SFX-20 Toto slipping, SFX-25 colour chime, UI-02 prompt tick) and all music keep the
synthesized placeholders.

    python SourceArt/audio/swap_free_sfx.py
"""
import io
import os
import subprocess

import numpy as np
import soundfile as sf

ROOT = r"D:\GameDev\YellowBrickRoad"
SRC = os.path.join(ROOT, "SourceArt", "audio", "free_assets_20261025")
OUT = os.path.join(ROOT, "Assets", "_Project", "Audio", "Ch0")
SR = 44100


def load(rel):
    data, rate = sf.read(os.path.join(SRC, rel), always_2d=True)
    mono = data.mean(axis=1)
    if rate != SR:      # linear resample is fine for effects
        t = np.arange(int(len(mono) * SR / rate)) * rate / SR
        mono = np.interp(t, np.arange(len(mono)), mono)
    return mono.astype(np.float64)


def rms(x):
    return float(np.sqrt(np.mean(x * x))) if len(x) else 0.0


def trim(x, threshold=0.02, pad=0.01):
    """Cut leading and trailing silence (relative to the peak)."""
    env = np.abs(x)
    above = np.where(env > threshold * env.max())[0]
    if len(above) == 0:
        return x
    a = max(0, above[0] - int(pad * SR))
    b = min(len(x), above[-1] + int(pad * 4 * SR))
    return x[a:b]


def fade(x, fade_in=0.004, fade_out=0.03):
    x = x.copy()
    n_in, n_out = min(len(x), int(fade_in * SR)), min(len(x), int(fade_out * SR))
    if n_in:
        x[:n_in] *= np.linspace(0, 1, n_in)
    if n_out:
        x[-n_out:] *= np.linspace(1, 0, n_out)
    return x


def lowpass(x, cutoff):
    """One-pole low-pass, run twice for a gentler slope."""
    a = np.exp(-2 * np.pi * cutoff / SR)
    for _ in range(2):
        y = np.empty_like(x)
        acc = 0.0
        for i, v in enumerate(x):
            acc = (1 - a) * v + a * acc
            y[i] = acc
        x = y
    return x


def hits(x, count, min_gap=0.12, length=0.35, threshold=0.25):
    """The `count` loudest separate onsets in a recording, each cut to `length` seconds."""
    win = int(0.01 * SR)
    env = np.convolve(np.abs(x), np.ones(win) / win, mode="same")
    peaks = []
    gap = int(min_gap * SR)
    order = np.argsort(env)[::-1]
    for i in order:
        if env[i] < threshold * env.max() or len(peaks) >= count * 4:
            break
        if all(abs(i - p) > gap for p in peaks):
            peaks.append(i)
    peaks = sorted(peaks, key=lambda p: -env[p])[:count]
    out = []
    for p in sorted(peaks):
        start = p
        while start > 0 and env[start] > 0.1 * env[p] and p - start < int(0.08 * SR):
            start -= 1
        out.append(fade(trim(x[max(0, start - int(0.005 * SR)): start + int(length * SR)])))
    return out


def loopable(x, seconds=None, crossfade=1.5):
    """Equal-power crossfade of the tail into the head, so the bed loops without a click."""
    if seconds:
        x = x[: int(seconds * SR)]
    n = int(crossfade * SR)
    head, tail = x[:n], x[-n:]
    t = np.linspace(0, np.pi / 2, n)
    blended = head * np.sin(t) + tail * np.cos(t)
    return np.concatenate([blended, x[n:-n]])


def placeholder_rms(name):
    """Loudness of the synthesized placeholder as committed (git HEAD~0 of the first swap's parent),
    so re-running never measures a file this script already replaced."""
    rel = f"Assets/_Project/Audio/Ch0/{name}.ogg"
    pointer = subprocess.run(["git", "-C", ROOT, "show", f"{PLACEHOLDER_COMMIT}:{rel}"], capture_output=True)
    if pointer.returncode != 0 or not pointer.stdout:
        return None
    # The audio lives in Git LFS: turn the pointer back into the file.
    blob = subprocess.run(["git", "-C", ROOT, "lfs", "smudge"], input=pointer.stdout, capture_output=True)
    if blob.returncode != 0 or not blob.stdout:
        return None
    data, _ = sf.read(io.BytesIO(blob.stdout), always_2d=True)
    return rms(trim(data.mean(axis=1)))


# The last commit whose Audio/Ch0 still held only the synthesized placeholders.
PLACEHOLDER_COMMIT = "58028ae"


def write(name, x, reference=None, gain=1.0):
    """Write OUT/name.ogg at the loudness of `reference` (default: the file it replaces)."""
    target = placeholder_rms(reference or name)
    if target and rms(x) > 0:
        x = x * (target / rms(x))
    x = x * gain
    peak = np.abs(x).max()
    if peak > 0.97:
        x = x * (0.97 / peak)
    # Written in blocks: libsndfile's Vorbis encoder dies on long single writes.
    with sf.SoundFile(os.path.join(OUT, name + ".ogg"), "w", SR, 1, format="OGG", subtype="VORBIS") as f:
        data = x.astype(np.float32)
        for i in range(0, len(data), 8192):
            f.write(data[i:i + 8192])
    print(f"  {name}.ogg  {len(x) / SR:5.2f}s")


def remove(name):
    for ext in (".ogg", ".ogg.meta"):
        path = os.path.join(OUT, name + ext)
        if os.path.exists(path):
            os.remove(path)


K_IMPACT = "unpacked/kenney_impact/Audio/"
K_RPG = "unpacked/kenney_rpg/Audio/"
WOOD = "unpacked/wood_metal/"


def main():
    letters = "abcdef"
    # Footsteps: Kenney's five grass and five wood steps (the placeholders had six).
    for code, kind in (("SFX-01_grass_step", "grass"), ("SFX-02_wood_step", "wood")):
        ref = placeholder_rms(code + "_a")
        for i in range(5):
            write(f"{code}_{letters[i]}", fade(trim(load(f"{K_IMPACT}footstep_{kind}_00{i}.ogg"))), reference=code + "_a")
        remove(f"{code}_f")

    write("SFX-03_stick_pickup", fade(trim(load("unpacked/rpg80/item_wood_01.ogg"))))
    write("SFX-04_stick_toss", hits(load("supplement_v2/wind/cloth_whooshes_hq_preview.mp3"), 1, length=0.6, threshold=0.4)[0])
    for i, letter in enumerate("abc"):
        write(f"SFX-05_stick_land_{letter}", fade(trim(load(f"{K_IMPACT}impactWood_light_00{i}.ogg"))), reference="SFX-05_stick_land_a")

    # Toto's paws: four single steps out of the 17 s dog-paws recording.
    paws = hits(load("supplement_v2/dogs/dog_paws_hq_preview.mp3"), 4, min_gap=0.1, length=0.14)
    for letter, hit in zip("abcd", paws):
        write(f"SFX-06_toto_paws_{letter}", hit, reference="SFX-06_toto_paws_a")

    # Toto's barks (new codes; Barker used a synthesized bark): happy ones, and a worried whimper.
    barks = hits(load("supplement_v2/dogs/dog_barking_mono.wav"), 2, min_gap=0.25, length=0.4)
    barks += hits(load("supplement_v2/dogs/small_dog_barks_hq_preview.mp3"), 2, min_gap=0.25, length=0.4)
    for letter, bark in zip("abcd", barks):
        write(f"SFX-07_toto_bark_{letter}", bark, reference="SFX-06_toto_paws_a", gain=2.2)
    whimper = load("supplement_v2/dogs/small_dog_whimper_run_hq_preview.mp3")
    write("SFX-08_toto_whimper", fade(trim(whimper[: int(1.6 * SR)])), reference="SFX-06_toto_paws_a", gain=1.6)

    for letter, cloth in (("a", "cloth1"), ("b", "cloth2")):
        write(f"SFX-09_under_bed_{letter}", fade(trim(load(f"{K_RPG}{cloth}.ogg"))), reference="SFX-09_under_bed_a")
    write("SFX-10_lift_toto", fade(trim(load(f"{K_RPG}cloth3.ogg"))))
    write("SFX-11_door_open", fade(trim(load(f"{K_RPG}doorOpen_1.ogg"))))
    write("SFX-11_door_close", fade(trim(load(f"{K_RPG}doorClose_1.ogg"))))
    write("SFX-12_iron_ring", fade(trim(load(f"{K_RPG}metalLatch.ogg"))))
    write("SFX-13_trapdoor_open", fade(trim(load(f"{K_RPG}creak1.ogg"))))
    write("SFX-14_trapdoor_close", fade(trim(load(f"{WOOD}wood_close_01.ogg"))))
    write("SFX-15_house_shudder", fade(trim(load(f"{WOOD}wood_cracking_01.ogg")), fade_out=0.2), gain=0.8)
    creaks = [f"{K_RPG}creak1.ogg", f"{K_RPG}creak2.ogg", f"{K_RPG}creak3.ogg", f"{WOOD}wood_squeak_01.ogg"]
    for letter, creak in zip("abcd", creaks):
        write(f"SFX-17_house_creak_{letter}", fade(trim(load(creak)), fade_out=0.1), reference="SFX-17_house_creak_a")
    for letter, squeak in (("a", "wood_squeak_01"), ("b", "wood_squeak_02")):
        write(f"SFX-18_chair_shift_{letter}", fade(trim(load(f"{WOOD}{squeak}.ogg"))), reference="SFX-18_chair_shift_a")
    for i, letter in enumerate("ab"):
        write(f"SFX-19_bucket_sway_{letter}", fade(trim(load(f"{K_IMPACT}impactWood_light_00{i}.ogg"))), reference="SFX-19_bucket_sway_a", gain=0.7)
    write("SFX-21_catch_toto", fade(trim(load(f"{K_RPG}cloth4.ogg"))))
    # The mattress: a cloth press over a soft bed-frame creak.
    cloth, creak = fade(trim(load(f"{K_RPG}cloth2.ogg"))), fade(trim(load(f"{K_RPG}creak3.ogg"))) * 0.45
    n = max(len(cloth), len(creak))
    write("SFX-22_mattress", np.pad(cloth, (0, n - len(cloth))) + np.pad(creak, (0, n - len(creak))))
    for letter, c in (("a", "cloth1"), ("b", "cloth3")):
        write(f"SFX-23_quilt_rustle_{letter}", fade(trim(load(f"{K_RPG}{c}.ogg"))), reference="SFX-23_quilt_rustle_a")
    # The landing, heard in the dark: a heavy soft thud under a wooden one, muffled.
    soft, wood = fade(trim(load(f"{K_IMPACT}impactSoft_heavy_000.ogg"))), fade(trim(load(f"{K_IMPACT}impactWood_heavy_000.ogg"))) * 0.6
    n = max(len(soft), len(wood))
    land = np.pad(soft, (0, n - len(soft))) + np.pad(wood, (0, n - len(wood)))
    write("SFX-24_house_lands", fade(lowpass(np.pad(land, (0, int(0.4 * SR))), 1800), fade_out=0.3))
    write("UI-01_page_turn", fade(trim(load(f"{K_RPG}bookFlip1.ogg"))))

    # Ambience beds, looped.
    write("AMB-01_prairie_breeze", loopable(load("supplement_v2/wind/prairie_breeze_hq_preview.mp3"), seconds=60, crossfade=3))
    write("AMB-02_wind_rising", loopable(load("sfx/wind/wind3.wav"), crossfade=2))
    write("AMB-03_cyclone_outside", loopable(np.tile(load("supplement_v2/wind/wind_woosh_loop.ogg"), 4), crossfade=1.5))
    write("AMB-04_storm_inside", loopable(lowpass(load("sfx/wind/wind1.wav"), 700), crossfade=2))


if __name__ == "__main__":
    main()
