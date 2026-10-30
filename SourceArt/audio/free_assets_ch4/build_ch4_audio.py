# -*- coding: utf-8 -*-
"""
第四章 · 狮子的吼声：从 source/ 里两条 Wikimedia Commons 真狮录音做出游戏用的 ogg，
输出到 Assets/_Project/Audio/Ch4/（44.1 kHz 单声道，Vorbis）。

    uv run --no-project --with numpy python build_ch4_audio.py [--root D:/GameDev/YellowBrickRoad]

- SFX-40_lion_roar_far_a/b：狮子第一次出场，从林子里传来的一声，远、带林间回响。吼本身约 2 s，回响再拖约 1.5 s。
- SFX-41_lion_roar_near_a/b：卡利达那段，狮子就在身边回身一吼，近、饱满，只带一点室外空间感。
回响是脚本里用早期反射（树干之间 40–160 ms 的几次弹回）加 1.6 s 的暗色漫射尾音合成的卷积。
"""
import argparse, os, re, subprocess, tempfile
import numpy as np

SR = 44100
HERE = os.path.dirname(os.path.abspath(__file__))
ZOO = os.path.join(HERE, "source", "commons", "Lion_raring-sound1TamilNadu178.ogg")   # 公有领域
WILD = os.path.join(HERE, "source", "commons", "Lionroar.wav")                        # CC BY 4.0


def load(path, start, end):
    raw = subprocess.run(["ffmpeg", "-v", "error", "-ss", str(start), "-to", str(end), "-i", path,
                          "-ac", "1", "-ar", str(SR), "-f", "f32le", "-"], capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.float32).astype(np.float64)


def fade(x, a=0.02, r=0.25):
    x = x.copy()
    na, nr = int(a * SR), int(r * SR)
    x[:na] *= np.linspace(0, 1, na)
    x[-nr:] *= np.linspace(1, 0, nr) ** 2
    return x


def filt(x, lo=None, hi=None, order=2.0):
    n = len(x)
    f = np.fft.rfftfreq(n, 1 / SR)
    g = np.ones_like(f)
    if lo:
        g *= 1 / (1 + (lo / np.maximum(f, 1e-3)) ** (2 * order))
    if hi:
        g *= 1 / (1 + (f / hi) ** (2 * order))
    return np.fft.irfft(np.fft.rfft(x) * g, n)


def conv(x, ir):
    L = len(x) + len(ir)
    F = 1 << (L - 1).bit_length()
    return np.fft.irfft(np.fft.rfft(x, F) * np.fft.rfft(ir, F), F)[:L]


def forest_ir(seconds=1.6, seed=4):
    """Woods: a few distinct slap-backs off trunks (40-160 ms), then a dark diffuse tail."""
    rng = np.random.default_rng(seed)
    n = int(seconds * SR)
    t = np.arange(n) / SR
    ir = np.zeros(n)
    ir[0] = 1.0
    for ms, g in ((43, .32), (71, .26), (104, .22), (133, .17), (161, .13), (290, .08)):
        ir[int(ms / 1000 * SR)] += g
    tail = rng.standard_normal(n) * np.exp(-6.9 * t / seconds) * np.clip((t - 0.05) / 0.1, 0, 1)
    tail = filt(tail, lo=120, hi=1800)
    ir += tail / np.sqrt((tail ** 2).sum()) * 0.9
    return ir


def open_air_ir(seconds=0.7, seed=9):
    rng = np.random.default_rng(seed)
    n = int(seconds * SR)
    t = np.arange(n) / SR
    tail = filt(rng.standard_normal(n) * np.exp(-6.9 * t / seconds), lo=150, hi=5000)
    ir = tail / np.sqrt((tail ** 2).sum()) * 0.35
    ir[0] += 1.0
    return ir


def far(x):
    """Distance: lose the top and some body, a little less direct sound than echo."""
    d = filt(x, lo=90, hi=2200, order=1.5) * 0.8
    wet = conv(d, forest_ir())
    return wet + np.concatenate([d, np.zeros(len(wet) - len(d))]) * 0.25


def near(x):
    d = filt(x, lo=45, hi=9000, order=1.0)
    return conv(d, open_air_ir())


def write(x, path, lufs, ceiling=-1.5):
    tmp = tempfile.mktemp(suffix=".wav")
    pcm = (np.clip(x / (np.abs(x).max() + 1e-9) * 0.5, -1, 1) * 32767).astype("<i2")
    import wave
    with wave.open(tmp, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes(pcm.tobytes())
    err = subprocess.run(["ffmpeg", "-hide_banner", "-nostats", "-i", tmp, "-af", "ebur128=peak=true", "-f", "null", "-"],
                         capture_output=True, text=True, errors="replace").stderr
    i = float(re.findall(r"^\s+I:\s+(-?[\d.]+) LUFS", err, re.M)[-1])
    pk = float(re.findall(r"^\s+Peak:\s+(-?[\d.]+) dBFS", err, re.M)[-1])
    gain = min(lufs - i, ceiling - pk)
    subprocess.run(["ffmpeg", "-hide_banner", "-loglevel", "error", "-y", "-i", tmp, "-af", "volume=%.2fdB" % gain,
                    "-c:a", "libvorbis", "-q:a", "6", path], check=True)
    os.remove(tmp)
    print("%-32s %5.2fs" % (os.path.basename(path), len(x) / SR))


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--root", default=os.path.normpath(os.path.join(HERE, "..", "..", "..")))
    out = os.path.join(ap.parse_args().root, "Assets", "_Project", "Audio", "Ch4")
    os.makedirs(out, exist_ok=True)
    O = lambda n: os.path.join(out, n)

    # 第一次出场：远处林子里的一声（a：动物园录音第一声 0.40–2.45 s；b：野外录音里一口吸气加一声低吼 14.15–15.55 s）
    write(fade(far(fade(load(ZOO, 0.40, 2.45), 0.03, 0.30)), 0.0, 0.6), O("SFX-40_lion_roar_far_a.ogg"), lufs=-20)
    write(fade(far(fade(load(WILD, 14.15, 15.55), 0.05, 0.25)), 0.0, 0.6), O("SFX-40_lion_roar_far_b.ogg"), lufs=-20)
    # 卡利达那段：近处回身一吼（a：动物园第一声；b：动物园第二声 5.15–6.55 s，短一点）
    write(fade(near(fade(load(ZOO, 0.40, 2.45), 0.01, 0.25)), 0.0, 0.3), O("SFX-41_lion_roar_near_a.ogg"), lufs=-16)
    write(fade(near(fade(load(ZOO, 5.15, 6.55), 0.01, 0.25)), 0.0, 0.3), O("SFX-41_lion_roar_near_b.ogg"), lufs=-16)


if __name__ == "__main__":
    main()
