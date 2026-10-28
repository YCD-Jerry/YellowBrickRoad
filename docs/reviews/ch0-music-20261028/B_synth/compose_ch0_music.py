# -*- coding: utf-8 -*-
"""
序章音乐方案 B：同一个动机、同一套乐器，代码作曲 + SoundFont 渲染。

    uv run --no-project --with tinysoundfont --with numpy --with mido python compose_ch0_music.py --sf2 <GeneralUser-GS.sf2> [--out <dir>]

乐器（六段全一样）：钢琴 (GM 0)、柔弦 (GM 49 Slow Strings)、大提琴 (GM 42)、竖琴 (GM 46)、钢片琴 (GM 8)。
音色库：GeneralUser GS v2.0.3（S. Christian Collins），许可：可无限制用于个人或商业音乐创作，
https://github.com/mrbumpy409/GeneralUser-GS 。渲染出的音乐是本项目原创作品。

动机（D 大调，8 小节，原创；开头是级进下行，没有八度大跳，和《Over the Rainbow》无关）：
  | F#5. E5 D5 A4 | B4 D5 E5- | F#5 A5 G5. F#5 | E5--- |
  | F#5. E5 D5 A4 | B4 G5 F#5 E5 | D5 E5 F#5 B4 C#5 | D5--- |
每段输出 .ogg（循环段已把尾巴叠回开头，可无缝循环）和 .mid（以后换真人或更好的音源时直接用）。
"""
import argparse, os, re, subprocess, tempfile, wave
import numpy as np

SR = 44100
PIANO, STRINGS, CELLO, HARP, CELESTA = 0, 1, 2, 3, 4
PROGRAMS = {PIANO: 0, STRINGS: 49, CELLO: 42, HARP: 46, CELESTA: 8}

# ---- the motif: (start beat, length in beats, midi) over 8 bars of 4/4 ----
N = {"A3": 57, "B3": 59, "C#4": 61, "D4": 62, "E4": 64, "F#4": 66, "G4": 67, "G#4": 68, "A4": 69, "B4": 71,
     "C#5": 73, "D5": 74, "E5": 76, "F5": 77, "F#5": 78, "G5": 79, "G#5": 80, "A5": 81, "Bb4": 70, "B5": 83, "D6": 86}
MOTIF = [
    (0, 1.5, "F#5"), (1.5, .5, "E5"), (2, 1, "D5"), (3, 1, "A4"),
    (4, 1, "B4"), (5, 1, "D5"), (6, 2, "E5"),
    (8, 1, "F#5"), (9, 1, "A5"), (10, 1.5, "G5"), (11.5, .5, "F#5"),
    (12, 3, "E5"),
    (16, 1.5, "F#5"), (17.5, .5, "E5"), (18, 1, "D5"), (19, 1, "A4"),
    (20, 1, "B4"), (21, 1, "G5"), (22, 1, "F#5"), (23, 1, "E5"),
    (24, 1, "D5"), (25, .5, "E5"), (25.5, .5, "F#5"), (26, 1, "B4"), (27, 1, "C#5"),
    (28, 4, "D5"),
]
# one chord per bar for the 8-bar phrase (root, chord tones as midi)
HARMONY = [("D", [50, 57, 62, 66]), ("G", [43, 55, 59, 62]), ("Bm", [47, 54, 59, 62]), ("A", [45, 52, 57, 61]),
           ("D", [50, 57, 62, 66]), ("Em", [40, 55, 59, 64]), ("A", [45, 52, 57, 61]), ("D", [50, 57, 62, 66])]
# the same phrase in D minor, for the wind (MUS-03) and the first half of the lift (MUS-04)
MINOR = {"F#5": "F5", "C#5": "C#5", "B4": "Bb4"}
HARMONY_MINOR = [("Dm", [50, 57, 62, 65]), ("Bb", [46, 53, 58, 62]), ("Gm", [43, 55, 58, 62]), ("A", [45, 52, 57, 61])] * 2


class Score:
    def __init__(self, bpm, beats_per_bar=4):
        self.bpm, self.bpb, self.ev = bpm, beats_per_bar, []

    def note(self, chan, beat, length, midi, vel):
        self.ev.append((beat, length, int(midi), int(np.clip(vel, 1, 127)), chan))

    def seconds(self, beats):
        return beats * 60.0 / self.bpm

    def motif(self, chan, at, vel, transpose=0, stretch=1.0, minor=False, bars=8, art=0.95):
        for b, l, n in MOTIF:
            if b >= bars * 4:
                continue
            name = MINOR.get(n, n) if minor else n
            self.note(chan, at + b * stretch, l * stretch * art, N[name] + transpose, vel - (6 if l < 1 else 0))


def render(score, sf2, total_beats, tail_s=5.0, seed=1):
    import tinysoundfont as tsf
    rng = np.random.default_rng(seed)
    syn = tsf.Synth(samplerate=SR, gain=-6)
    sfid = syn.sfload(sf2)
    for ch, prog in PROGRAMS.items():
        syn.program_select(ch, sfid, 0, prog)
    syn.control_change(STRINGS, 7, 92); syn.control_change(CELLO, 7, 100)
    syn.control_change(HARP, 7, 96); syn.control_change(CELESTA, 7, 84)
    for ch, p in ((PIANO, 64), (STRINGS, 52), (CELLO, 50), (HARP, 80), (CELESTA, 84)):
        syn.control_change(ch, 10, p)
    msgs = []
    for beat, length, midi, vel, ch in score.ev:
        jit = rng.normal(0, 0.006) if ch in (PIANO, HARP, CELESTA) else 0
        on = max(0.0, score.seconds(beat) + jit)
        msgs.append((on, 1, ch, midi, int(np.clip(vel + rng.normal(0, 4), 1, 127))))
        msgs.append((on + score.seconds(length), 0, ch, midi, 0))
    msgs.sort(key=lambda m: (m[0], m[1]))
    total = int((score.seconds(total_beats) + tail_s) * SR)
    out = np.zeros((total, 2), np.float32)
    pos = 0
    for t, kind, ch, midi, vel in msgs + [(total / SR, -1, 0, 0, 0)]:
        n = int(t * SR) - pos
        if n > 0:
            buf = syn.generate(n)
            out[pos:pos + n] = np.frombuffer(buf, dtype=np.float32).reshape(-1, 2)
            pos += n
        if kind == 1:
            syn.noteon(ch, midi, vel)
        elif kind == 0:
            syn.noteoff(ch, midi)
    return out


def reverb(x, seconds=2.6, mix=0.28, seed=7):
    rng = np.random.default_rng(seed)
    n = int(seconds * SR)
    t = np.arange(n) / SR
    ir = rng.standard_normal((n, 2)) * np.exp(-6.9 * t / seconds)[:, None]
    # darker tail: one-pole low-pass on the impulse response
    for c in range(2):
        y, a = 0.0, 0.35
        col = ir[:, c]
        for i in range(n):
            y = y + a * (col[i] - y); col[i] = y
    ir /= np.sqrt((ir ** 2).sum(axis=0, keepdims=True))
    L = len(x) + n
    F = 1 << (L - 1).bit_length()
    wet = np.stack([np.fft.irfft(np.fft.rfft(x[:, c], F) * np.fft.rfft(ir[:, c], F), F)[:L] for c in range(2)], 1)
    dry = np.vstack([x, np.zeros((n, 2))])
    return (1 - mix) * dry + mix * wet * 0.9


def wrap_loop(x, length_s):
    """Seamless loop: everything after `length_s` (the ring-out) is added onto the start."""
    L = int(length_s * SR)
    y = x[:L].copy()
    tail = x[L:]
    k = 0
    while k < len(tail):
        seg = tail[k:k + L]
        y[:len(seg)] += seg
        k += L
    return y


def finish(x, path, rms_db, loop_s=None, fade_s=None, length_s=None):
    if loop_s:
        x = wrap_loop(x, loop_s)
    if length_s:
        x = x[:int(length_s * SR)].copy()
    if fade_s:
        n = int(fade_s * SR)
        x[-n:] *= np.linspace(1, 0, n)[:, None] ** 2
    rms = np.sqrt(np.mean(x ** 2)) + 1e-9
    x = x * (10 ** (rms_db / 20) / rms)
    peak = np.abs(x).max()
    if peak > 0.89:
        x *= 0.89 / peak
    tmp = tempfile.mktemp(suffix=".wav")
    with wave.open(tmp, "wb") as w:
        w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((np.clip(x, -1, 1) * 32767).astype("<i2").tobytes())
    # preview level: -24 LUFS like the A excerpts (the MUS-03 pulse sits 6 dB under its bed)
    err = subprocess.run(["ffmpeg", "-hide_banner", "-nostats", "-i", tmp, "-af", "ebur128=peak=true", "-f", "null", "-"],
                         capture_output=True, text=True, errors="replace").stderr
    i = float(re.findall(r"^\s+I:\s+(-?[\d.]+) LUFS", err, re.M)[-1])
    pk = float(re.findall(r"^\s+Peak:\s+(-?[\d.]+) dBFS", err, re.M)[-1])
    target = -30.0 if path.endswith("_pulse.ogg") else -24.0
    gain = min(target - i, -1.5 - pk)
    subprocess.run(["ffmpeg", "-hide_banner", "-loglevel", "error", "-y", "-i", tmp, "-af", "volume=%.2fdB" % gain,
                    "-c:a", "libvorbis", "-q:a", "6", path], check=True)
    os.remove(tmp)


def write_midi(score, path):
    import mido
    mid = mido.MidiFile(ticks_per_beat=480)
    tracks = {}
    for ch, prog in PROGRAMS.items():
        tr = mido.MidiTrack(); mid.tracks.append(tr)
        tr.append(mido.MetaMessage("set_tempo", tempo=mido.bpm2tempo(score.bpm), time=0))
        tr.append(mido.Message("program_change", channel=ch, program=prog, time=0))
        tracks[ch] = (tr, [])
    for beat, length, midi, vel, ch in score.ev:
        tracks[ch][1].append((int(beat * 480), "note_on", midi, vel))
        tracks[ch][1].append((int((beat + length) * 480), "note_off", midi, 0))
    for ch, (tr, evs) in tracks.items():
        evs.sort(key=lambda e: (e[0], e[1] == "note_on"))
        last = 0
        for t, kind, midi, vel in evs:
            tr.append(mido.Message(kind, channel=ch, note=midi, velocity=vel, time=t - last)); last = t
    mid.save(path)


# ---------------------------------------------------------------- the six cues

def pad(s, chan, at_bar, chords, vel, bpb=4, low=0, top=True):
    for i, (_, tones) in enumerate(chords):
        b = (at_bar + i) * bpb
        for m in (tones[1:] if top else tones):
            s.note(chan, b, bpb * 0.98, m + low, vel)


def mus_01():
    """开场三页旁白：60 bpm，16 小节 = 64 s。钢琴低八度轻声说出动机，灰色的五度弦乐垫底，第 5 小节起大提琴给一点暖。"""
    s = Score(60)
    s.motif(PIANO, 0, 52, transpose=-12)
    for i, (_, t) in enumerate(HARMONY):
        s.note(PIANO, i * 4, 3.8, t[0] - 12 + 12, 38)
        s.note(PIANO, i * 4 + 2, 1.8, t[1], 30)
    pad(s, STRINGS, 0, [("D5", [38, 50, 57])] * 4, 34, top=False)          # open fifth: the gray prairie
    pad(s, STRINGS, 4, HARMONY[4:], 40)
    for i, (_, t) in enumerate(HARMONY[4:]):
        s.note(CELLO, (4 + i) * 4, 3.9, t[0], 46)
    # second half: chords only, the motif's head far away on celesta
    for i, (_, t) in enumerate(HARMONY):
        b = (8 + i) * 4
        for k, m in enumerate(t[1:]):
            s.note(PIANO, b + k * 0.5, 3.4 - k * 0.5, m, 34)
    s.motif(CELESTA, 8 * 4, 40, bars=4)
    pad(s, STRINGS, 8, HARMONY, 36)
    return s, 16 * 4, dict(loop=True, rms=-24)


def mus_02():
    """和托托玩：88 bpm，24 小节 ≈ 65 s。竖琴拨弦打轻快的八分音符，钢琴原样唱动机，中段钢片琴接过来。"""
    s = Score(88)
    for rep in range(3):
        for i, (_, t) in enumerate(HARMONY):
            b = (rep * 8 + i) * 4
            pattern = [t[0] + 12, t[1] + 12, t[2] + 12, t[1] + 12] * 2
            for k, m in enumerate(pattern):
                s.note(HARP, b + k * 0.5, 0.45, m, 52 if k % 2 == 0 else 42)
            s.note(CELLO, b, 1.6, t[0], 40); s.note(CELLO, b + 2, 1.6, t[0] + 7, 34)
    s.motif(PIANO, 0, 64, art=0.8)
    s.motif(CELESTA, 32, 56, art=0.8)
    pad(s, STRINGS, 8, HARMONY, 30)
    s.motif(PIANO, 64, 60, art=0.8)
    s.motif(CELESTA, 64, 38, transpose=12, bars=4, art=0.8)
    return s, 24 * 4, dict(loop=True, rms=-23)


def mus_03():
    """起风、找托托：两轨同长（64 bpm，16 小节 = 60 s），D 小调。底层 bed = 弦乐和大提琴慢慢说小调的动机；
    脉冲 pulse = 钢琴低音 D 八分音符 + 竖琴闷音，游戏按风力把 pulse 推上来。"""
    bed, pulse = Score(64), Score(64)
    for rep in range(2):
        pad(bed, STRINGS, rep * 8, HARMONY_MINOR, 38 + rep * 6)
        for i, (_, t) in enumerate(HARMONY_MINOR):
            bed.note(CELLO, (rep * 8 + i) * 4, 3.9, t[0], 44)
    bed.motif(CELLO, 0, 50, transpose=-12, minor=True, bars=4, stretch=2.0, art=0.98)
    bed.motif(STRINGS, 32, 44, minor=True, bars=4, stretch=2.0, art=0.98)
    for bar in range(16):
        root = HARMONY_MINOR[bar % 8][1][0]
        for k in range(8):
            pulse.note(PIANO, bar * 4 + k * 0.5, 0.3, root - 12 + (12 if k % 4 == 2 else 0), 50 if k % 2 == 0 else 38)
        pulse.note(HARP, bar * 4 + 3.5, 0.3, root + 12, 34)
    return (bed, pulse), 16 * 4, dict(loop=True, rms=(-25, -30))


def mus_04():
    """屋子升空：72 bpm，最后的和弦在 13.3 s 落下，整段截到 17 s（最后 2.5 s 淡出），不循环。小调的弦乐往上推，第 3 小节转进 D 大调，
    钢片琴和竖琴把动机的开头抛上去，最后一个 D 大调（加九音）留着自然消失。"""
    s = Score(72)
    s.note(CELLO, 0, 4, 38, 52); s.note(STRINGS, 0, 4, 57, 44); s.note(STRINGS, 0, 4, 62, 44); s.note(STRINGS, 0, 4, 65, 48)
    s.note(CELLO, 4, 4, 46, 58); s.note(STRINGS, 4, 2, 58, 54); s.note(STRINGS, 4, 2, 62, 54); s.note(STRINGS, 4, 2, 65, 56)
    s.note(STRINGS, 6, 2, 60, 60); s.note(STRINGS, 6, 2, 64, 60); s.note(STRINGS, 6, 2, 67, 62)
    for k, m in enumerate([62, 66, 69, 74, 78, 81, 86, 90]):                  # harp sweep into D major
        s.note(HARP, 8 + k * 0.25, 2.0, m, 60 - k * 2)
    s.motif(CELESTA, 8.5, 62, bars=2, art=0.9)
    s.motif(PIANO, 8.5, 48, transpose=12, bars=2, art=0.9)
    for m in (50, 57, 62, 64, 66, 69):
        s.note(STRINGS if m > 52 else CELLO, 8, 8, m, 62)
    s.note(PIANO, 16, 4, 62, 50); s.note(PIANO, 16, 4, 66, 46); s.note(PIANO, 16, 4, 76, 44); s.note(CELESTA, 16, 4, 90, 40)
    return s, 5 * 4, dict(loop=False, rms=-24, tail=2.0, length=17.0)


def mus_05():
    """空中的屋子、救托托：56 bpm，16 小节 ≈ 69 s。D 利底亚（G#），钢片琴在高处慢一倍地唱动机，
    竖琴慢慢琶音，句尾停在 A 上不解决，留一点悬念。"""
    s = Score(56)
    LYD = [("D", [50, 57, 62, 66, 68]), ("E/D", [50, 56, 59, 64, 68]), ("D", [50, 57, 62, 66, 69]), ("E/D", [50, 56, 59, 64, 71])]
    for rep in range(4):
        for i, (_, t) in enumerate(LYD):
            b = (rep * 4 + i) * 4
            for k, m in enumerate(t[1:] + [t[2] + 12]):
                s.note(HARP, b + k * 0.8, 3.0, m + 12, 40)
            s.note(STRINGS, b, 3.95, t[0] + 12, 30); s.note(STRINGS, b, 3.95, t[3] + 12, 28)
    s.motif(CELESTA, 0, 52, bars=4, stretch=2.0, art=0.9)
    s.motif(PIANO, 32, 44, bars=3, stretch=2.0, art=0.9)
    s.note(PIANO, 56, 7.5, N["A4"], 40); s.note(PIANO, 56, 7.5, N["E5"], 36); s.note(CELESTA, 60, 3.5, N["B5"], 34)
    return s, 16 * 4, dict(loop=True, rms=-25)


def mus_06():
    """躺床、睡着：3/4 拍 66 bpm，24 小节 ≈ 65 s。左手摇篮一样晃 D-A-F#，动机放成三拍子，第 9 小节起柔弦进来，最后钢片琴回声。"""
    s = Score(66, beats_per_bar=3)
    WALTZ = [(0, 2, "F#5"), (2, 1, "E5"), (3, 2, "D5"), (5, 1, "A4"), (6, 1, "B4"), (7, 1, "D5"), (8, 1, "E5"),
             (9, 3, "E5"), (12, 2, "F#5"), (14, 1, "A5"), (15, 2, "G5"), (17, 1, "F#5"), (18, 3, "E5"), (21, 3, "E5"),
             (24, 2, "F#5"), (26, 1, "E5"), (27, 2, "D5"), (29, 1, "A4"), (30, 1, "B4"), (31, 1, "G5"), (32, 1, "F#5"),
             (33, 1, "E5"), (34, 1, "D5"), (35, 1, "C#5"), (36, 3, "D5"), (39, 3, "D5"), (42, 3, "D5"), (45, 3, "D5")]
    for rep in range(3):
        for i, (_, t) in enumerate(HARMONY + HARMONY[-4:] * 0):
            b = (rep * 8 + i) * 3
            s.note(PIANO, b, 2.9, t[0], 40); s.note(PIANO, b + 1, 1.9, t[1] + 12, 30); s.note(PIANO, b + 2, 0.9, t[2] + 12, 28)
        if rep >= 1:
            pad(s, STRINGS, rep * 8, HARMONY, 30, bpb=3)
    for rep, (ch, vel, tr) in enumerate([(PIANO, 50, -12), (PIANO, 46, 0), (CELESTA, 40, 0)]):
        for b, l, n in WALTZ:
            if b < 24:
                s.note(ch, rep * 24 + b, l * 0.95, N[n] + tr, vel)
    return s, 24 * 3, dict(loop=True, rms=-26)


CUES = {"MUS-01_intro": mus_01, "MUS-02_fetch": mus_02, "MUS-03_wind": mus_03,
        "MUS-04_lift": mus_04, "MUS-05_floating": mus_05, "MUS-06_lullaby": mus_06}


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--sf2", required=True)
    ap.add_argument("--out", default=os.path.dirname(os.path.abspath(__file__)))
    a = ap.parse_args()
    os.makedirs(a.out, exist_ok=True)
    for name, fn in CUES.items():
        score, beats, opt = fn()
        parts = score if isinstance(score, tuple) else (score,)
        rms = opt["rms"] if isinstance(opt["rms"], tuple) else (opt["rms"],)
        suffixes = ("_bed", "_pulse") if len(parts) == 2 else ("",)
        for part, r, suf in zip(parts, rms, suffixes):
            dry = render(part, a.sf2, beats, tail_s=opt.get("tail", 5.0))
            wet = reverb(dry, seconds=3.2 if name.startswith("MUS-04") else 2.6)
            loop_s = part.seconds(beats) if opt["loop"] else None
            fade = None if opt["loop"] else 2.5
            finish(wet, os.path.join(a.out, name + suf + ".ogg"), r, loop_s=loop_s, fade_s=fade,
                   length_s=opt.get("length"))
            write_midi(part, os.path.join(a.out, name + suf + ".mid"))
            print(name + suf, "done")


if __name__ == "__main__":
    main()
