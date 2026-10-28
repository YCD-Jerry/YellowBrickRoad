# -*- coding: utf-8 -*-
"""
序章音乐方案 A：Kevin MacLeod（incompetech.com，CC BY 4.0）现成曲目的试听片段。

    python make_excerpts.py <放原曲 mp3 的文件夹>

原曲不进仓库（下载地址在 CANDIDATES 里）。每个候选按游戏里那一段的长度截一段：
循环段把截取终点之后的 3 s 用等功率交叉淡化叠回开头，可以直接无缝循环试听；
MUS-04 不循环，只在尾部淡出。只用 ffmpeg。
"""
import os, re, subprocess, sys, tempfile

BASE = "https://incompetech.com/music/royalty-free/mp3-royaltyfree/"

# cue, 候选名, 原曲标题, 起点 s, 长度 s, 是否循环
CANDIDATES = [   # 起止点由能量曲线挑在乐句之间较安静处（见 README）
    ("MUS-01", "A1", "Touching Moments One - Pulse", 1.0, 62.4, True),
    ("MUS-01", "A2", "Midsummer Sky", 11.9, 56.2, True),
    ("MUS-02", "A1", "Two Together", 11.9, 81.5, True),
    ("MUS-02", "A2", "Water Droplets on the River", 3.2, 78.8, True),
    ("MUS-03", "A1", "March of the Mind", 7.6, 49.1, True),
    ("MUS-03", "A2", "Immersed", 4.2, 56.7, True),
    ("MUS-04", "A1", "Lift Motif", 0.8, 16.0, False),
    ("MUS-04", "A2", "Greta Sting", 0.0, 18.0, False),
    ("MUS-05", "A1", "Atlantean Twilight", 7.7, 79.5, True),
    ("MUS-05", "A2", "Moonstone", 10.7, 81.3, True),
    ("MUS-06", "A1", "Feather Waltz", 10.7, 73.4, True),
    ("MUS-06", "A2", "Reminiscing", 3.5, 63.6, True),
]
XFADE = 3.0
TARGET_LUFS = -24.0   # 试听时各候选一样响，方便比较；进游戏时再按 Ch0 的 RMS 规则调


def loudness(path):
    err = subprocess.run(["ffmpeg", "-hide_banner", "-nostats", "-i", path, "-af", "ebur128=peak=true",
                          "-f", "null", "-"], capture_output=True, text=True, errors="replace").stderr
    i = float(re.findall(r"^\s+I:\s+(-?[\d.]+) LUFS", err, re.M)[-1])
    pk = float(re.findall(r"^\s+Peak:\s+(-?[\d.]+) dBFS", err, re.M)[-1])
    return i, pk


def slug(t):
    return "".join(c if c.isalnum() else "_" for c in t).strip("_")


def main(src_dir):
    here = os.path.dirname(os.path.abspath(__file__))
    for cue, cand, title, start, length, loop in CANDIDATES:
        src = os.path.join(src_dir, title + ".mp3")
        dst = os.path.join(here, "%s_%s_%s.ogg" % (cue, cand, slug(title)))
        if loop:
            x = XFADE
            fc = ("[0:a]asplit=3[a][b][c];"
                  "[a]atrim={s}:{s2},asetpts=PTS-STARTPTS,afade=t=in:d={x}:curve=qsin[head];"
                  "[b]atrim={s2}:{e},asetpts=PTS-STARTPTS[body];"
                  "[c]atrim={e}:{e2},asetpts=PTS-STARTPTS,afade=t=out:d={x}:curve=qsin[tail];"
                  "[tail][head]amix=inputs=2:normalize=0[seam];[seam][body]concat=n=2:v=0:a=1[out]"
                  ).format(s=start, s2=start + x, e=start + length, e2=start + length + x, x=x)
        else:
            fc = "[0:a]atrim={s}:{e},asetpts=PTS-STARTPTS,afade=t=out:st={f}:d=2.5[out]".format(
                s=start, e=start + length, f=length - 2.5)
        tmp = tempfile.mktemp(suffix=".wav")
        subprocess.run(["ffmpeg", "-hide_banner", "-loglevel", "error", "-y", "-i", src, "-filter_complex", fc,
                        "-map", "[out]", "-ar", "44100", "-ac", "2", "-c:a", "pcm_s24le", tmp], check=True)
        i, pk = loudness(tmp)
        gain = min(TARGET_LUFS - i, -1.5 - pk)
        subprocess.run(["ffmpeg", "-hide_banner", "-loglevel", "error", "-y", "-i", tmp, "-af", "volume=%.2fdB" % gain,
                        "-c:a", "libvorbis", "-q:a", "6", dst], check=True)
        os.remove(tmp)
        print(dst)


if __name__ == "__main__":
    main(sys.argv[1])
