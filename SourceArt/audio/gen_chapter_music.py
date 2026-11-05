"""Each chapter's own music (N-154, 2026-11-05): the tracks Jerry picked in the audition room
(SourceArt/audio/bgm_audition/picks.json), or, where he had not picked, the first candidate he had not turned down.
Every one is a free recording (CC0, or CC BY with the credit in docs/licenses/music.md; sources in
SourceArt/audio/bgm_audition/SOURCES.md).

The game asks for the generic cues "MUS-02" (play) and "MUS-06" (story); AudioDirector turns them into the clip
of the chapter being played: MUS-C<n>_ (and MUS-C<n>b_ when a chapter wants a second tune for MUS-06).

Each file is re-encoded to Ogg q5 and brought to -22 LUFS (the prologue's music sits between -21 and -24).

    python SourceArt/audio/gen_chapter_music.py        (needs the audition room's audio/: python bgm_audition/fetch.py)
"""
import os
import re
import subprocess
import sys

ROOT = r"D:\GameDev\YellowBrickRoad"
SRC = os.path.join(ROOT, "SourceArt", "audio", "bgm_audition", "audio")
AUD = os.path.join(ROOT, "Assets", "_Project", "Audio")
TARGET = -22.0

# (chapter folder, output name, audition-room id, why)
TABLE = [
    ("Ch1", "MUS-C1_teddy_bear_waltz", "teddy_bear_waltz", "Jerry's pick for Chapter 1"),
    ("Ch2", "MUS-C2_path_to_lake_land", "path_to_lake_land", "Chapter 2: the three he had not turned down were Cattails, Path to Lake Land, The Field of Dreams"),
    ("Ch3", "MUS-C3b_willow_and_the_light", "willow_light", "Chapter 3 story cue (MUS-06): the forest"),
    ("Ch3", "MUS-C3_shores_of_avalon", "shores_avalon", "Chapter 3 play cue (MUS-02): after the forest, hope"),
    ("Ch4", "MUS-C4_lord_of_the_land", "lord_of_land", "Jerry's pick for Chapter 4"),
    ("Ch5", "MUS-C5_immersed", "immersed", "Chapter 5: his alternate pick"),
    ("Ch6", "MUS-C6_court_of_the_queen", "court_queen", "Jerry's pick for Chapter 6"),
]


def loudness(path):
    p = subprocess.run(["ffmpeg", "-nostats", "-i", path, "-af", "ebur128=peak=true", "-f", "null", "-"], capture_output=True, text=True)
    summary = p.stderr.split("Summary:")[-1]
    return float(re.search(r"I:\s+(-?[\d.]+) LUFS", summary).group(1))


def main():
    for folder, name, tid, why in TABLE:
        src = next((os.path.join(SRC, f) for f in os.listdir(SRC) if os.path.splitext(f)[0] == tid), None)
        if not src:
            sys.exit(f"missing {tid} in {SRC}: run bgm_audition/fetch.py")
        gain = TARGET - loudness(src)
        out_dir = os.path.join(AUD, folder)
        os.makedirs(out_dir, exist_ok=True)
        out = os.path.join(out_dir, name + ".ogg")
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", src, "-vn", "-af", f"volume={gain:.2f}dB,alimiter=limit=0.84:level=disabled",
                        "-ar", "44100", "-c:a", "libvorbis", "-q:a", "5", out], check=True)
        print(f"{folder}/{name}.ogg  {gain:+.1f} dB -> {loudness(out):.1f} LUFS  {os.path.getsize(out) / 1e6:.1f} MB  ({why})")


if __name__ == "__main__":
    main()
