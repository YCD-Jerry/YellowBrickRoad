"""Synthesize the prologue's sound set from AUD-001, in code.

    python gen_ch0_audio.py <out_dir>

Every file is named by its AUD-001 code and written as Ogg Vorbis. Ambiences and music loops are seamless (their tails are
wrapped onto their starts). The six music cues are original placeholder motifs (felt piano, soft strings,
plucks, celesta) written to AUD-001's tempo and mood; no borrowed melody. Replace any file with a better
one of the same name (e.g. AI-generated music from AUD-001's prompts) and the game picks it up.
"""
import os
import sys

import numpy as np

SR = 44100
RNG = np.random.default_rng(1939 + 61)
OUT = "."


# ---------------------------------------------------------------- DSP toolkit

def t_axis(seconds):
    return np.arange(int(seconds * SR)) / SR


def noise(seconds):
    return RNG.standard_normal(int(seconds * SR))


def band(x, lo=None, hi=None, slope=2.0):
    """Zero-phase band filter in the frequency domain, soft-edged (`slope` = rolloff steepness)."""
    n = len(x)
    f = np.fft.rfftfreq(n, 1 / SR)
    spec = np.fft.rfft(x)
    gain = np.ones_like(f)
    if lo:
        gain *= 1 / (1 + (lo / np.maximum(f, 1e-3)) ** (2 * slope))
    if hi:
        gain *= 1 / (1 + (f / hi) ** (2 * slope))
    return np.fft.irfft(spec * gain, n)


def smooth_noise(seconds, rate_hz, seed_shift=0):
    """A slowly wandering control signal in 0..1 (periodic, so loops stay seamless)."""
    n = int(seconds * SR)
    x = band(RNG.standard_normal(n), hi=rate_hz, slope=3.0)
    x = (x - x.min()) / (x.max() - x.min() + 1e-9)
    return x


def env_adsr(n, a, d, s, r, sustain_len=None):
    a, d, r = int(a * SR), int(d * SR), int(r * SR)
    hold = n - a - d - r if sustain_len is None else int(sustain_len * SR)
    hold = max(0, hold)
    e = np.concatenate([np.linspace(0, 1, max(a, 1)), np.linspace(1, s, max(d, 1)), np.full(hold, s),
                        np.linspace(s, 0, max(r, 1))])
    return np.pad(e, (0, max(0, n - len(e))))[:n]


def exp_decay(n, seconds):
    return np.exp(-np.arange(n) / (seconds * SR))


def reverb(x, seconds=1.6, mix=0.25, predelay=0.012, bright=4000, stereo=True):
    """Convolution with a decaying noise tail: soft, roomy, never metallic."""
    n_ir = int(seconds * SR)
    outs = []
    for ch in range(2 if stereo else 1):
        ir = RNG.standard_normal(n_ir) * exp_decay(n_ir, seconds / 6.9)
        ir = band(ir, lo=120, hi=bright)
        ir = np.concatenate([np.zeros(int(predelay * SR)), ir])
        ir /= np.sqrt((ir ** 2).sum()) + 1e-9
        size = len(x) + len(ir)
        wet = np.fft.irfft(np.fft.rfft(x, size) * np.fft.rfft(ir, size), size)[:len(x) + len(ir) - 1]
        dry = np.pad(x, (0, len(wet) - len(x)))
        outs.append(dry * (1 - mix) + wet * mix * 0.9)
    return np.stack(outs, axis=1) if stereo else outs[0]


def wrap_loop(x, length):
    """Fold everything past `length` back onto the start, so a loop's tail flows into its head."""
    n = int(length * SR)
    out = x[:n].copy()
    tail = x[n:]
    while len(tail):
        k = min(len(tail), n)
        out[:k] += tail[:k]
        tail = tail[k:]
    return out


def crossfade_loop(x, fade=1.0):
    """Seamless loop for noise beds: the last `fade` seconds blend into the first."""
    k = int(fade * SR)
    head, body, tail = x[:k], x[k:-k] if x.ndim == 1 else x[k:-k], x[-k:]
    w = np.linspace(0, 1, k)
    if x.ndim > 1:
        w = w[:, None]
    blended = tail * (1 - w) + head * w
    return np.concatenate([blended, body])


def pan(mono, position):
    """Equal-power pan, position -1 (left) .. 1 (right), may be an array."""
    a = (np.asarray(position) + 1) * np.pi / 4
    return np.stack([mono * np.cos(a), mono * np.sin(a)], axis=1)


def normalize(x, peak_db=-1.0, rms_db=None):
    if rms_db is not None:
        rms = np.sqrt(np.mean(x ** 2)) + 1e-9
        x = x * (10 ** (rms_db / 20) / rms)
    peak = np.abs(x).max() + 1e-9
    limit = 10 ** (peak_db / 20)
    if peak > limit:
        x = np.tanh(x / limit * 0.9) * limit / np.tanh(0.9)          # gentle soft clip, no hard edge
    return x


def write(name, x, rms_db=None, peak_db=-1.0):
    """Ogg Vorbis: small enough for git, and Unity imports it directly."""
    x = normalize(np.asarray(x, dtype=np.float64), peak_db, rms_db)
    if name.startswith(("SFX", "UI")):
        # One-shots start and end on silence, so they never click when played or cut.
        n = len(x)
        fade = np.ones(n)
        fade[: int(0.001 * SR)] = np.linspace(0, 1, int(0.001 * SR))
        k = min(n // 3, int(0.03 * SR))
        fade[-k:] = np.linspace(1, 0, k) ** 2
        x = x * (fade if x.ndim == 1 else fade[:, None])
    import soundfile
    data = np.clip(x if x.ndim > 1 else x[:, None], -1, 1)
    # Written in blocks: libsndfile's Vorbis encoder crashes on one very long write.
    with soundfile.SoundFile(os.path.join(OUT, name + ".ogg"), "w", SR, data.shape[1], format="OGG", subtype="VORBIS") as f:
        for i in range(0, len(data), 8192):
            f.write(data[i:i + 8192])
    print(f"{name:28s} {len(x) / SR:6.2f}s  ch={data.shape[1]}")


# ---------------------------------------------------------------- instruments

def midi_hz(m):
    return 440.0 * 2 ** ((m - 69) / 12)


def felt_piano(m, seconds, velocity=0.7):
    """A soft felt-damped piano note: a few slightly inharmonic partials, a woolly hammer, gentle decay."""
    f0 = midi_hz(m)
    n = int(seconds * SR)
    t = np.arange(n) / SR
    out = np.zeros(n)
    for k in range(1, 9):
        fk = f0 * k * np.sqrt(1 + 0.0004 * k * k)
        if fk > 9000:
            break
        amp = velocity / k ** 1.5
        decay = (2.6 + 3.0 * (60 - m) / 60) / (1 + 0.45 * (k - 1))
        out += amp * np.sin(2 * np.pi * fk * t + RNG.uniform(0, 6.28)) * np.exp(-t / max(decay, 0.25))
    out *= np.minimum(1, t / 0.006)
    hammer = band(noise(0.04), lo=200, hi=1800) * exp_decay(int(0.04 * SR), 0.008) * 0.25 * velocity
    out[:len(hammer)] += hammer
    damp = np.ones(n)
    k = int(0.15 * SR)
    damp[-k:] = np.linspace(1, 0, k)
    return band(out * damp, hi=2800 + 2500 * velocity)


def strings(m, seconds, attack=1.4, release=1.6, bright=1400, detune=0.12):
    """A soft string section pad: detuned saws, slow bow, slight vibrato, warm low-pass."""
    n = int(seconds * SR)
    t = np.arange(n) / SR
    out = np.zeros(n)
    for d in (-detune, 0.0, detune * 0.7):
        f = midi_hz(m + d) * (1 + 0.003 * np.sin(2 * np.pi * 4.8 * t + RNG.uniform(0, 6)))
        phase = np.cumsum(f) / SR
        saw = np.zeros(n)
        for k in range(1, 14):
            if midi_hz(m) * k > 8000:
                break
            saw += np.sin(2 * np.pi * k * phase) / k
        out += saw
    return band(out, hi=bright, slope=1.5) * env_adsr(n, attack, 0.3, 0.85, release) * 0.18


def pluck(m, seconds, bright=0.5):
    """Karplus-Strong plucked string, soft and woody."""
    f = midi_hz(m)
    period = int(SR / f)
    n = int(seconds * SR)
    buf = band(RNG.standard_normal(period * 4), hi=2500 * bright + 800)[:period]
    out = np.zeros(n)
    for i in range(n):
        out[i] = buf[i % period]
        buf[i % period] = 0.497 * (buf[i % period] + buf[(i + 1) % period])
    return out * np.minimum(1, np.arange(n) / (0.002 * SR)) * 0.6


def bell(m, seconds, ratio=(1, 2.76, 5.4, 8.9), velocity=0.5):
    """Celesta / glass bell: a few inharmonic partials with fast-decaying highs."""
    n = int(seconds * SR)
    t = np.arange(n) / SR
    out = np.zeros(n)
    for i, r in enumerate(ratio):
        out += np.sin(2 * np.pi * midi_hz(m) * r * t) * np.exp(-t / (seconds / (1.5 + 2.2 * i))) / (1 + i * 1.6)
    return out * np.minimum(1, t / 0.003) * velocity


def place(track, clip, at, gain=1.0):
    i = max(0, int(at * SR))
    if i >= len(track):
        return
    k = min(len(clip), len(track) - i)
    track[i:i + k] += clip[:k] * gain


# ---------------------------------------------------------------- music (original placeholder motifs)

# A gentle four-bar motif in D (scale degrees above D4), shared by MUS-01, 02 and 06.
MOTIF = [(0, 9), (1, 7), (2, 4), (3, 2),  (4, 4), (5, 2), (6, 0), (7, None),
         (8, 9), (9, 11), (10, 9), (11, 7), (12, 4), (14, 2), (15, None)]          # (beat, semitones over D4)
CHORDS = [(50, [0, 4, 7, 11, 14]), (47, [0, 3, 7, 10]), (43, [0, 4, 7, 11]), (45, [0, 5, 7, 10])]  # Dmaj9 Bm7 Gmaj7 A7sus


def chord_pad(track, beat, bars, chord, bpm, gain=1.0, bright=1100):
    root, ints = chord
    sec = 60 / bpm
    for i in ints:
        place(track, strings(root + i, bars * 4 * sec + 1.5, attack=1.8, release=1.8, bright=bright), beat * sec, gain / len(ints))


def mus_storybook(bpm, bars, motif_gain, extras, name, rms):
    sec = 60 / bpm
    length = bars * 4 * sec
    track = np.zeros(int((length + 6) * SR))
    for b in range(0, bars, 2):
        chord = CHORDS[(b // 2) % len(CHORDS)]
        chord_pad(track, b * 4, 2, chord, bpm, gain=0.9)
        # Low piano roots on the bar line, an occasional fifth.
        place(track, felt_piano(chord[0] - 12, 5, 0.45), b * 4 * sec, 0.8)
        place(track, felt_piano(chord[0] - 5, 4, 0.3), (b * 4 + 6) * sec, 0.6)
    for rep in range(bars // 4):
        start = rep * 16
        softer = 0.85 if rep % 2 else 1.0                      # every other phrase answers more quietly
        for beat, semis in MOTIF:
            if semis is None:
                continue
            velocity = (0.55 if beat % 4 == 0 else 0.42) * softer
            place(track, felt_piano(62 + semis, 4, velocity), (start + beat + 0.02 * RNG.standard_normal()) * sec, motif_gain)
    extras(track, sec, bars)
    wet = reverb(track, seconds=2.6, mix=0.32)
    loop = np.stack([wrap_loop(wet[:, 0], length), wrap_loop(wet[:, 1], length)], axis=1)
    write(name, loop, rms_db=rms)


def mus_01():
    # Intro pages: 60 BPM, very sparse, a breath of warmth.
    def extras(track, sec, bars):
        for b in range(0, bars, 4):
            place(track, strings(74, 6 * sec, attack=2.5, release=2.5, bright=2200), (b * 4 + 9) * sec, 0.35)
    mus_storybook(60, 16, 0.9, extras, "MUS-01_intro", rms=-24)


def mus_02():
    # Fetch: 76 BPM, the same motif with plucked strings and tiny wooden taps.
    def extras(track, sec, bars):
        for b in range(bars):
            root = CHORDS[(b // 2) % len(CHORDS)][0] + 12
            for i, s in enumerate((0, 7, 12, 7)):
                place(track, pluck(root + s, 1.2, 0.5), (b * 4 + i) * sec, 0.35)
            for beat in (1, 3):
                tap = band(noise(0.05), lo=900, hi=4000) * exp_decay(int(0.05 * SR), 0.01)
                place(track, tap, (b * 4 + beat) * sec, 0.12)
    mus_storybook(76, 24, 0.85, extras, "MUS-02_fetch", rms=-23)


def mus_03():
    # Wind rising: low strings, wide piano, and a separate soft pulse layer the game can pull out.
    bpm, bars = 66, 16
    sec = 60 / bpm
    length = bars * 4 * sec
    bed = np.zeros(int((length + 6) * SR))
    for b in range(0, bars, 4):
        low = 38 if (b // 4) % 2 == 0 else 39                         # D2 / Eb2: a slow, uneasy lean
        place(bed, strings(low, 4 * 4 * sec + 2, attack=2.5, release=2.5, bright=700), b * 4 * sec, 1.2)
        place(bed, strings(low + 7, 4 * 4 * sec + 2, attack=3, release=2.5, bright=800), b * 4 * sec, 0.6)
    for i in range(bars * 2):
        if RNG.random() < 0.55:
            m = int(RNG.choice([62, 65, 69, 70, 74, 57]))
            place(bed, felt_piano(m, 5, 0.35), (i * 2 + RNG.uniform(0, 0.5)) * sec, 0.7)
    pulse = np.zeros_like(bed)
    for beat in range(bars * 4):
        k = band(noise(0.25), hi=180) * exp_decay(int(0.25 * SR), 0.06)
        place(pulse, k, beat * sec, 0.9 if beat % 2 == 0 else 0.5)
    for name, x, rms in (("MUS-03_wind_bed", bed, -25), ("MUS-03_wind_pulse", pulse, -30)):
        wet = reverb(x, seconds=2.2, mix=0.3)
        write(name, np.stack([wrap_loop(wet[:, 0], length), wrap_loop(wet[:, 1], length)], axis=1), rms_db=rms)


def mus_04():
    # The house rises: unease opening into wonder, ~15 s, soft tail, no climax.
    track = np.zeros(int(19 * SR))
    for i, (m, at) in enumerate(((50, 0), (53, 0), (57, 0.5), (62, 4), (66, 6), (69, 7.5), (74, 9))):
        place(track, strings(m, 14 - at, attack=3.0, release=3.0, bright=1600 + 200 * i), at, 0.7)
    for i, m in enumerate((62, 66, 69, 74, 78, 81)):
        place(track, felt_piano(m, 4, 0.4), 5 + i * 1.1, 0.6)
    for i, m in enumerate((86, 90, 93)):
        place(track, bell(m, 4, velocity=0.25), 10.5 + i * 0.7, 0.5)
    write("MUS-04_lift", reverb(track, seconds=3.0, mix=0.35), rms_db=-24)


def mus_05():
    # Floating room: sustained strings, a few celesta notes, sparse piano. 58 BPM.
    bpm, bars = 58, 16
    sec = 60 / bpm
    length = bars * 4 * sec
    track = np.zeros(int((length + 6) * SR))
    pads = [(50, [0, 4, 7, 11]), (43, [7, 11, 14, 19]), (47, [3, 7, 10, 14]), (45, [5, 9, 12, 16])]
    for b in range(0, bars, 4):
        chord_pad(track, b * 4, 4, pads[(b // 4) % len(pads)], bpm, gain=1.0, bright=1500)
    for i in range(bars):
        if RNG.random() < 0.6:
            place(track, bell(int(RNG.choice([81, 83, 86, 88, 90])), 3, velocity=0.2), (i * 4 + RNG.choice([1, 2, 3])) * sec, 0.5)
        if RNG.random() < 0.45:
            place(track, felt_piano(int(RNG.choice([62, 66, 69, 71])), 4, 0.35), (i * 4) * sec, 0.6)
    wet = reverb(track, seconds=3.2, mix=0.38)
    write("MUS-05_floating", np.stack([wrap_loop(wet[:, 0], length), wrap_loop(wet[:, 1], length)], axis=1), rms_db=-25)


def mus_06():
    # Falling asleep: the intro motif, slower and softer, a lullaby. 56 BPM.
    def extras(track, sec, bars):
        pass
    mus_storybook(56, 16, 0.7, extras, "MUS-06_lullaby", rms=-26)


# ---------------------------------------------------------------- ambience

def wind_bed(seconds, lo, hi, gust_rate, gust_depth, whistle=0.0, panning=0.0):
    base = band(noise(seconds + 2), lo=lo, hi=hi, slope=2.0)
    gust = smooth_noise(seconds + 2, gust_rate)
    body = base * (1 - gust_depth + gust_depth * gust)
    if whistle:
        w = band(noise(seconds + 2), lo=hi * 0.8, hi=hi * 1.3, slope=4) * gust ** 2 * whistle
        body += w
    if panning:
        pos = (smooth_noise(seconds + 2, 0.05) * 2 - 1) * panning
        st = pan(body, pos)
    else:
        st = np.stack([body, band(noise(seconds + 2), lo=lo, hi=hi, slope=2.0) * (1 - gust_depth + gust_depth * gust)], axis=1)
    return crossfade_loop(st[: int((seconds + 1) * SR)], fade=1.0)


def ambience():
    # Soft and dark: the breeze is air moving over a flat land, not hiss.
    write("AMB-01_prairie_breeze", wind_bed(50, 90, 750, 0.12, 0.6, panning=0.35), rms_db=-34)
    write("AMB-02_wind_rising", wind_bed(40, 60, 900, 0.25, 0.7, whistle=0.05, panning=0.6), rms_db=-28)
    roar = wind_bed(40, 35, 650, 0.4, 0.6, whistle=0.04, panning=0.4)
    rumble = band(noise(41), hi=90) * 0.8
    roar[:, 0] += rumble[:len(roar)]
    roar[:, 1] += rumble[:len(roar)][::-1]
    write("AMB-03_cyclone_outside", roar, rms_db=-24)
    inside = wind_bed(40, 45, 380, 0.2, 0.5, panning=0.2)
    write("AMB-04_storm_inside", inside, rms_db=-30)


# ---------------------------------------------------------------- foley

def burst(seconds, lo, hi, decay, attack=0.002):
    n = int(seconds * SR)
    x = band(noise(seconds), lo=lo, hi=hi) * exp_decay(n, decay)
    return x * np.minimum(1, np.arange(n) / (attack * SR))


def creak(seconds, f0=180, f1=120, roughness=0.6, body=(380, 950)):
    """Wood creak: a train of friction impulses whose rate glides, through the board's resonances."""
    n = int(seconds * SR)
    t = np.arange(n) / SR
    rate = np.linspace(f0, f1, n) * (1 + 0.15 * np.sin(2 * np.pi * 3.1 * t))
    phase = np.cumsum(rate) / SR
    pulses = (np.diff(np.floor(phase), prepend=0) > 0).astype(float)
    pulses *= 1 + roughness * RNG.standard_normal(n) * 0.5
    x = np.zeros(n)
    for fr in body:
        x += band(pulses, lo=fr * 0.8, hi=fr * 1.25, slope=3)
    x += band(pulses, lo=1500, hi=3500) * 0.2
    return x * env_adsr(n, seconds * 0.15, seconds * 0.2, 0.8, seconds * 0.4)


def thump(seconds, freq=70, decay=0.12):
    n = int(seconds * SR)
    t = np.arange(n) / SR
    tone = np.sin(2 * np.pi * freq * t * (1 - 0.3 * t / seconds)) * exp_decay(n, decay)
    return tone + burst(seconds, 80, 600, decay * 0.4) * 0.6


def foley():
    for i in range(6):
        step = burst(0.28, 300, 3500, 0.03 + 0.01 * RNG.random()) * 0.8 + burst(0.28, 60, 300, 0.05) * 0.7
        grit = band(noise(0.28), lo=2500, hi=7000) * exp_decay(int(0.28 * SR), 0.04) * 0.25
        write(f"SFX-01_grass_step_{chr(97 + i)}", step + grit, rms_db=-26)
    for i in range(6):
        step = thump(0.35, 90 + 15 * RNG.random(), 0.05) * 0.8 + burst(0.35, 400, 2500, 0.02) * 0.5
        if i % 2 == 0:
            place(step, creak(0.25, 260, 200, body=(520, 1150)) * 0.25, 0.04)
        write(f"SFX-02_wood_step_{chr(97 + i)}", reverb(step, 0.5, 0.15, stereo=False), rms_db=-25)
    lift = band(noise(0.35), lo=800, hi=6000) * env_adsr(int(0.35 * SR), 0.03, 0.1, 0.4, 0.2) * 0.5
    write("SFX-03_stick_pickup", lift + burst(0.35, 300, 1500, 0.02) * 0.6, rms_db=-26)
    t = t_axis(0.5)
    swish = band(noise(0.5), lo=500, hi=3000) * np.sin(np.pi * t / 0.5) ** 2
    write("SFX-04_stick_toss", swish, rms_db=-28)
    for i in range(3):
        land = burst(0.5, 600, 3000, 0.015) + 0.5 * thump(0.5, 220 + 40 * i, 0.03)
        place(land, burst(0.2, 800, 3000, 0.01) * 0.4, 0.09 + 0.03 * i)
        write(f"SFX-05_stick_land_{chr(97 + i)}", land, rms_db=-24)
    for i in range(4):
        patter = np.zeros(int(0.7 * SR))
        for k in range(5):
            place(patter, burst(0.08, 500, 4000, 0.008) * (0.6 + 0.4 * RNG.random()), 0.04 + k * 0.11 + 0.02 * RNG.random())
        write(f"SFX-06_toto_paws_{chr(97 + i)}", patter, rms_db=-28)
    for i in range(2):
        shuffle = np.zeros(int(0.9 * SR))
        for k in range(6):
            place(shuffle, burst(0.12, 300, 2500, 0.03) * 0.5, 0.05 + k * 0.13)
        shuffle += band(noise(0.9), lo=1500, hi=6000) * env_adsr(int(0.9 * SR), 0.1, 0.2, 0.5, 0.3) * 0.15
        write(f"SFX-09_under_bed_{chr(97 + i)}", reverb(shuffle, 0.4, 0.15, stereo=False), rms_db=-30)
    rustle = band(noise(0.8), lo=700, hi=6000) * env_adsr(int(0.8 * SR), 0.08, 0.2, 0.6, 0.35)
    write("SFX-10_lift_toto", rustle, rms_db=-28)
    write("SFX-21_catch_toto", band(noise(0.6), lo=600, hi=5500) * env_adsr(int(0.6 * SR), 0.02, 0.15, 0.5, 0.3), rms_db=-27)
    write("SFX-11_door_open", reverb(creak(1.1, 140, 90, body=(300, 720, 1400)), 0.8, 0.2, stereo=False), rms_db=-26)
    close = creak(0.6, 120, 160, body=(300, 720)) * 0.6
    place(close, thump(0.6, 85, 0.08), 0.5)
    write("SFX-11_door_close", reverb(np.pad(close, (0, int(0.6 * SR))), 0.8, 0.2, stereo=False), rms_db=-24)
    ring = bell(64, 0.4, ratio=(1, 2.3, 3.9), velocity=0.4) * 0.5 + burst(0.4, 1500, 5000, 0.01) * 0.4
    write("SFX-12_iron_ring", ring, rms_db=-28)
    hatch = creak(1.2, 110, 70, body=(240, 600, 1100))
    place(hatch, thump(0.4, 75, 0.06) * 0.5, 1.0)
    write("SFX-13_trapdoor_open", reverb(np.pad(hatch, (0, int(0.5 * SR))), 0.9, 0.2, stereo=False), rms_db=-25)
    shut = thump(1.0, 65, 0.15)
    place(shut, ring[: int(0.3 * SR)] * 0.4, 0.05)
    write("SFX-14_trapdoor_close", reverb(shut, 0.9, 0.2, stereo=False), rms_db=-22)
    shudder = thump(1.6, 45, 0.4) + band(noise(1.6), hi=200) * exp_decay(int(1.6 * SR), 0.5)
    for k in range(3):
        place(shudder, creak(0.5, 200 - 40 * k, 120, body=(330 + 60 * k, 800)) * 0.5, 0.1 + k * 0.35)
    write("SFX-15_house_shudder", reverb(shudder, 1.0, 0.2), rms_db=-20)
    lift_off = band(noise(3.5), hi=120) * env_adsr(int(3.5 * SR), 0.5, 0.5, 0.8, 1.2)
    for k in range(6):
        place(lift_off, creak(0.7, 150 - 10 * k, 90, body=(260 + 30 * k, 700)) * 0.6, 0.2 + k * 0.5)
    rattle = np.zeros_like(lift_off)
    for k in range(20):
        place(rattle, burst(0.05, 800, 4000, 0.008) * 0.3, 1.0 + k * 0.1 + 0.03 * RNG.random())
    write("SFX-16_house_lift", reverb(lift_off + rattle, 1.2, 0.25), rms_db=-20)
    for i in range(4):
        c = creak(0.6 + 0.4 * RNG.random(), 160 + 40 * RNG.random(), 100, body=(280 + 60 * i, 700 + 80 * i))
        write(f"SFX-17_house_creak_{chr(97 + i)}", reverb(c, 1.0, 0.25), rms_db=-30)
    for i in range(2):
        scrape = band(noise(0.6), lo=300, hi=2000) * env_adsr(int(0.6 * SR), 0.05, 0.1, 0.6, 0.25) * 0.5
        place(scrape, creak(0.3, 240, 200, body=(600, 1300)) * 0.4, 0.15)
        write(f"SFX-18_chair_shift_{chr(97 + i)}", scrape, rms_db=-30)
    for i in range(2):
        tap = thump(0.6, 160 + 30 * i, 0.04)
        place(tap, bell(76 + i, 0.3, ratio=(1, 2.7), velocity=0.2), 0.02)
        write(f"SFX-19_bucket_sway_{chr(97 + i)}", tap, rms_db=-30)
    slip = np.zeros(int(0.6 * SR))
    for k in range(8):
        place(slip, burst(0.05, 1200, 6000, 0.006) * 0.7, k * 0.045)
    write("SFX-20_toto_slip", slip, rms_db=-26)
    bedding = band(noise(1.0), lo=150, hi=2500) * env_adsr(int(1.0 * SR), 0.1, 0.3, 0.4, 0.5)
    place(bedding, creak(0.4, 180, 150, body=(350, 900)) * 0.3, 0.35)
    write("SFX-22_mattress", bedding, rms_db=-30)
    for i in range(2):
        write(f"SFX-23_quilt_rustle_{chr(97 + i)}", band(noise(0.8), lo=900, hi=7000) * env_adsr(int(0.8 * SR), 0.1, 0.2, 0.5, 0.4), rms_db=-34)
    landing = thump(2.4, 40, 0.5) * 1.2 + band(noise(2.4), hi=160) * exp_decay(int(2.4 * SR), 0.4)
    place(landing, creak(0.6, 150, 90, body=(260, 650)) * 0.35, 0.25)
    write("SFX-24_house_lands", reverb(landing, 1.6, 0.25), rms_db=-18)
    for i in range(2):
        shimmer = np.zeros(int(2.0 * SR))
        notes = (86, 90, 93) if i == 0 else (88, 91, 95)
        for k, m in enumerate(notes):
            place(shimmer, bell(m, 1.6, ratio=(1, 2.01, 3.0, 4.2), velocity=0.35), 0.06 + k * 0.16)
        write(f"SFX-25_color_bloom_{chr(97 + i)}", reverb(shimmer, 2.2, 0.4), rms_db=-28)
    page = band(noise(0.3), lo=1200, hi=8000) * np.sin(np.pi * t_axis(0.3) / 0.3) ** 1.5 * 0.6
    write("UI-01_page_turn", page, rms_db=-32)
    tick = burst(0.18, 800, 3000, 0.01) * 0.6 + bell(83, 0.18, ratio=(1, 2.4), velocity=0.15)
    write("UI-02_prompt_tick", tick, rms_db=-34)


def main():
    global OUT
    OUT = sys.argv[1]
    os.makedirs(OUT, exist_ok=True)
    foley()
    ambience()
    mus_01()
    mus_02()
    mus_03()
    mus_04()
    mus_05()
    mus_06()


if __name__ == "__main__":
    main()
