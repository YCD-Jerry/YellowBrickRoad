# -*- coding: utf-8 -*-
"""
AUD-002 · 第一章声音：把 source/ 里的 CC0 原始文件裁剪、循环化、对齐响度，
输出到 Assets/_Project/Audio/Ch1/*.ogg（44.1 kHz；3D 音效单声道，环境立体声）。

用法（任意目录）：python build_ch1_audio.py [--root D:/GameDev/YellowBrickRoad]
只依赖 ffmpeg / ffprobe（PATH 里要有）。每个输出都在 README_v1.md 里有来源和改动说明。
"""
import argparse, json, os, re, subprocess, sys, tempfile

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, "source")
CH0_PACKS = os.path.join(HERE, "..", "free_assets_20261025", "unpacked")   # AUD-001 已下载的包（rpg80 锁声）

SFX_Q = "6"     # libvorbis 质量，短音效
AMB_Q = "5"     # 环境循环


def run(args):
    p = subprocess.run(args, capture_output=True, text=True, encoding="utf-8", errors="replace")
    if p.returncode != 0:
        sys.stderr.write(p.stderr)
        raise SystemExit("ffmpeg failed: " + " ".join(args))
    return p.stderr


def measure(path):
    """(integrated LUFS, true peak dBFS) via ebur128."""
    err = run(["ffmpeg", "-hide_banner", "-nostats", "-i", path, "-af", "ebur128=peak=true", "-f", "null", "-"])
    i = re.findall(r"^\s+I:\s+(-?[\d.]+) LUFS", err, re.M)
    pk = re.findall(r"^\s+Peak:\s+(-?[\d.]+) dBFS", err, re.M)
    return float(i[-1]) if i else -70.0, float(pk[-1]) if pk else -70.0


def duration(path):
    out = subprocess.run(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", path],
                         capture_output=True, text=True).stdout.strip()
    return float(out)


def render(src, dst, filt, channels, lufs=None, peak=None, ceiling=-1.0, q=SFX_Q, inputs=None):
    """Two passes: filter to a temp WAV (44.1 kHz, `channels`), measure, then apply one gain so the
    result sits at `lufs` (or `peak`), never above `ceiling` dBFS, and encode Vorbis."""
    tmp = tempfile.mktemp(suffix=".wav", dir=os.path.dirname(dst))
    cmd = ["ffmpeg", "-hide_banner", "-loglevel", "error", "-y"]
    for i in (inputs or [src]):
        cmd += ["-i", i]
    if inputs:
        cmd += ["-filter_complex", filt, "-map", "[out]"]
    else:
        cmd += ["-af", filt]
    cmd += ["-ar", "44100", "-ac", str(channels), "-c:a", "pcm_s24le", tmp]
    run(cmd)
    i, pk = measure(tmp)
    if peak is not None:
        gain = peak - pk
    else:
        gain = lufs - i
        gain = min(gain, ceiling - pk)
    run(["ffmpeg", "-hide_banner", "-loglevel", "error", "-y", "-i", tmp,
         "-af", "volume=%.2fdB" % gain, "-c:a", "libvorbis", "-q:a", q, dst])
    os.remove(tmp)
    fi, fpk = measure(dst)
    return {"file": os.path.basename(dst), "seconds": round(duration(dst), 3), "channels": channels,
            "lufs": fi, "peak_dbfs": fpk, "gain_db": round(gain, 2)}


# ---- filter helpers ----

def trim(head_db=-45, tail_db=-50, max_len=None, fade_out=0.03, fade_in=0.003):
    """Cut leading/trailing silence, cap the length, soften both ends."""
    f = ["silenceremove=start_periods=1:start_threshold=%ddB:start_silence=0.02" % head_db,
         "areverse", "silenceremove=start_periods=1:start_threshold=%ddB:start_silence=0.05" % tail_db, "areverse"]
    if max_len:
        f.append("atrim=0:%.3f" % max_len)
    f.append("afade=t=in:d=%.3f" % fade_in)
    if max_len and fade_out:
        f.append("afade=t=out:st=%.3f:d=%.3f" % (max_len - fade_out, fade_out))
    return ",".join(f)


def cut(start, end, fade=0.05):
    return "atrim=%.3f:%.3f,asetpts=PTS-STARTPTS,afade=t=in:d=%.3f,afade=t=out:st=%.3f:d=%.3f" % (
        start, end, fade, end - start - fade, fade)


def seamless(inp, start, length, xfade, out):
    """A loop of `length` s from `inp` at `start`: the `xfade` s after the loop end are crossfaded
    (equal power) onto the loop's first `xfade` s, so playing it round and round has no seam."""
    s, x, L = start, xfade, length
    pre = ""
    if not inp.endswith(":a"):          # a filter label can be read once, an input stream any number of times
        pre = "[%s]asplit=3[%s_1][%s_2][%s_3];" % (inp, inp, inp, inp)
        i1, i2, i3 = inp + "_1", inp + "_2", inp + "_3"
    else:
        i1 = i2 = i3 = inp
    return pre + (
        "[{i1}]atrim={a:.3f}:{b:.3f},asetpts=PTS-STARTPTS,afade=t=in:d={x:.3f}:curve=qsin[{o}head];"
        "[{i2}]atrim={b:.3f}:{c:.3f},asetpts=PTS-STARTPTS[{o}body];"
        "[{i3}]atrim={c:.3f}:{d:.3f},asetpts=PTS-STARTPTS,afade=t=out:d={x:.3f}:curve=qsin[{o}tail];"
        "[{o}tail][{o}head]amix=inputs=2:normalize=0[{o}seam];"
        "[{o}seam][{o}body]concat=n=2:v=0:a=1[{o}]"
    ).format(i1=i1, i2=i2, i3=i3, a=s, b=s + x, c=s + L, d=s + L + x, x=x, o=out)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--root", default=os.path.normpath(os.path.join(HERE, "..", "..", "..")))
    a = ap.parse_args()
    out_dir = os.path.join(a.root, "Assets", "_Project", "Audio", "Ch1")
    os.makedirs(out_dir, exist_ok=True)
    S = lambda *p: os.path.join(SRC, *p)
    O = lambda n: os.path.join(out_dir, n)
    report = []

    # 1. 女巫帽檐的小铃铛：三个变体，AudioDirector.Find("SFX-30") 随机取
    report.append(render(S("oga_various_laleksic", "bell.wav"), O("SFX-30_bell_a.ogg"),
                         trim(max_len=1.3, fade_out=0.35), 1, peak=-6))
    report.append(render(S("oga_100cc0_rubberduck", "bell_02.ogg"), O("SFX-30_bell_b.ogg"),
                         trim(max_len=0.6, fade_out=0.12), 1, peak=-6))
    report.append(render(S("oga_pleasing_bell_springspring", "pleasing-bell.wav"), O("SFX-30_bell_c.ogg"),
                         trim(head_db=-55, tail_db=-60, max_len=0.7, fade_out=0.1), 1, peak=-7))

    # 2. 银鞋踩砖路：4 个变体（Owlish step1-4），去掉房间尾巴
    for k, n in zip("abcd", (1, 2, 3, 4)):
        report.append(render(S("oga_owlish_media", "Footsteps", "step%d.wav" % n), O("SFX-31_brick_step_%s.ogg" % k),
                             trim(head_db=-40, max_len=0.30, fade_out=0.10), 1, peak=-9))

    # 3. 小溪：公园溪流录音切 40 s 做无缝循环；放在溪边的 3D 源，单声道
    river = S("oga_park_ambiences_thimras", "park_ambience_river_30s-90s.flac")
    report.append(render(river, O("AMB-11_brook_loop.ogg"),
                         seamless("0:a", 2.0, 40.0, 3.0, "out") , 1, lufs=-30, q=AMB_Q, inputs=[river]))

    # 4. 鸟：四句短叫 + 一段 30 s 晨鸟循环
    isaiah = S("oga_ambient_birds_isaiah658", "birds-isaiah658_0.ogg")
    chirp = S("oga_bird_chirping_syncopika", "birdchirping071414.wav")
    report.append(render(isaiah, O("SFX-32_bird_a.ogg"), cut(14.80, 17.35), 1, lufs=-22, ceiling=-4))
    report.append(render(isaiah, O("SFX-32_bird_b.ogg"), cut(24.75, 27.95), 1, lufs=-22, ceiling=-4))
    report.append(render(isaiah, O("SFX-32_bird_c.ogg"), cut(19.05, 20.30), 1, lufs=-22, ceiling=-4))
    report.append(render(chirp, O("SFX-32_bird_d.ogg"), cut(0.80, 2.50), 1, lufs=-22, ceiling=-4))
    # 文件头尾本来就安静（0–0.37 s、29.9 s 后），接缝放在那里，再做 0.6 s 交叉淡化
    report.append(render(isaiah, O("AMB-12_morning_birds_loop.ogg"),
                         seamless("0:a", 0.0, 29.9, 0.6, "out"), 2, lufs=-28, q=AMB_Q, inputs=[isaiah]))

    # 5. 多萝西吸鼻子（轻声抽泣见 README：缺，需用户在 Freesound 下载）
    report.append(render(S("oga_owlish_media", "Human", "sniff.wav"), O("SFX-33_sniff.ogg"),
                         trim(head_db=-45, tail_db=-55, max_len=1.0, fade_out=0.15), 1, lufs=-26, ceiling=-6))

    # 6. 女巫原地转三圈消失：a 柔和的气流上扬（1.4 s 内收束），b 一声温暖的和弦余音
    report.append(render(S("oga_teleport_ogrebane", "teleport.wav"), O("SFX-34_vanish_a.ogg"),
                         "atrim=0:1.55,afade=t=in:d=0.05,afade=t=out:st=1.15:d=0.4", 1, lufs=-22, ceiling=-6))
    report.append(render(S("oga_krank_virix", "summer_link.wav"), O("SFX-34_vanish_b.ogg"),
                         trim(max_len=1.25, fade_out=0.3), 1, lufs=-22, ceiling=-6))

    # 7. 锁门咔哒：AUD-001 已下载的 rubberduck rpg80 包（开门/关门直接复用 Ch0 的 SFX-11）
    for k, n in zip("ab", ("lock_01", "lock_02")):
        report.append(render(os.path.join(CH0_PACKS, "rpg80", n + ".ogg"), O("SFX-35_lock_click_%s.ogg" % k),
                             trim(head_db=-45, max_len=0.45, fade_out=0.08), 1, peak=-6))

    # 8. 奥兹草地环境：微风底 + 远处鸟 + 很轻的虫鸣，60 s 立体声无缝循环（替换堪萨斯的 AMB-01）
    wind = S("oga_mild_wind_bashar3a", "wind_background_noise_2.flac")
    crick = S("oga_crickets_wolfgang", "crickets_1.mp3")
    tmpdir = os.path.join(out_dir, "_tmp_layers")
    os.makedirs(tmpdir, exist_ok=True)
    layers = {
        "wind": (wind, seamless("0:a", 1.0, 38.0, 4.0, "out"), 2),
        "birds": (isaiah, seamless("0:a", 0.0, 29.9, 0.6, "out"), 2),
        "crickets": (crick, seamless("0:a", 0.2, 10.4, 0.8, "out"), 2),
    }
    paths = {}
    for name, (src, filt, ch) in layers.items():
        p = os.path.join(tmpdir, name + ".wav")
        run(["ffmpeg", "-hide_banner", "-loglevel", "error", "-y", "-i", src, "-filter_complex", filt,
             "-map", "[out]", "-ar", "44100", "-ac", str(ch), "-c:a", "pcm_s24le", p])
        i, _ = measure(p)
        run(["ffmpeg", "-hide_banner", "-loglevel", "error", "-y", "-i", p, "-af", "volume=%.2fdB" % (-30 - i),
             "-c:a", "pcm_s24le", p + ".n.wav"])
        paths[name] = p + ".n.wav"
    mix = (
        "[0:a]aloop=loop=-1:size=3000000,atrim=0:66,asetpts=PTS-STARTPTS[w];"
        "[1:a]aloop=loop=-1:size=3000000,atrim=0:66,asetpts=PTS-STARTPTS,highpass=f=700,lowpass=f=4500,volume=-15dB[b];"
        "[2:a]aloop=loop=-1:size=3000000,atrim=0:66,asetpts=PTS-STARTPTS,lowpass=f=6000,volume=-23dB[c];"
        "[w][b][c]amix=inputs=3:normalize=0[mix];" + seamless("mix", 0.0, 60.0, 4.0, "out"))
    report.append(render(None, O("AMB-10_oz_meadow_loop.ogg"), mix, 2, lufs=-36, q=AMB_Q,
                         inputs=[paths["wind"], paths["birds"], paths["crickets"]]))
    for p in os.listdir(tmpdir):
        os.remove(os.path.join(tmpdir, p))
    os.rmdir(tmpdir)

    with open(os.path.join(HERE, "output_inventory_v1.json"), "w", encoding="utf-8") as f:
        json.dump(report, f, ensure_ascii=False, indent=1)
    for r in report:
        print("%-30s %6.2fs  %dch  %6.1f LUFS  peak %6.1f  gain %+.1f dB" % (
            r["file"], r["seconds"], r["channels"], r["lufs"], r["peak_dbfs"], r["gain_db"]))


if __name__ == "__main__":
    main()
