"""Each chapter's own music (N-154, 2026-11-05): the tracks the user picked in the audition room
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
    ("Ch0", "MUS-C0_lonelyhood", "lonelyhood", "the user's pick for the prologue (Kansas): replaces the intro and fetch cues in Chapter 0 only; the main menu still plays MUS-01"),
    ("Ch1", "MUS-C1_teddy_bear_waltz", "teddy_bear_waltz", "the user's pick for Chapter 1"),
    ("Ch2", "MUS-C2_path_to_lake_land", "path_to_lake_land", "Chapter 2: the three he had not turned down were Cattails, Path to Lake Land, The Field of Dreams"),
    ("Ch3", "MUS-C3b_willow_and_the_light", "willow_light", "Chapter 3 story cue (MUS-06): the forest"),
    ("Ch3", "MUS-C3_shores_of_avalon", "shores_avalon", "Chapter 3 play cue (MUS-02): after the forest, hope"),
    ("Ch4", "MUS-C4_lord_of_the_land", "lord_of_land", "the user's pick for Chapter 4"),
    ("Ch5", "MUS-C5_immersed", "immersed", "Chapter 5: his alternate pick"),
    ("Ch6", "MUS-C6_court_of_the_queen", "court_queen", "the user's pick for Chapter 6"),
    # Chapter 7 asks for its music by these full names (the Wicked Witch's chapter has five moods, not two cues); CC0 where there was one.
    ("Ch7", "MUS-70_wasteland", "desert_plains", "Chapter 7: the waste before the castle (CC0, Snabisch)"),
    ("Ch7", "MUS-71_raid", "bleeding_out", "Chapter 7: wolves, crows, bees coming (CC0, Brandon Morris)"),
    ("Ch7", "MUS-72_castle_quiet", "creepy_forest", "Chapter 7: inside the castle, quiet (CC0, Brandon Morris); the user moved it to Chapter 7"),
    ("Ch7", "MUS-73_battle", "majestic_hills", "Chapter 7: the showdown (Kevin MacLeod, CC BY 4.0)"),
    ("Ch7", "MUS-74_victory", "eternal_hope", "Chapter 7: after the witch melts (Kevin MacLeod, CC BY 4.0)"),
    # Chapter 8 asks for its music by full name too. MUS-80/81 (Over the Rainbow) are not here: no recording we may use, no lead sheet yet.
    # These two are first guesses from the pool the user had not hidden, both CC0; he can swap them in the audition room.
    ("Ch8", "MUS-82_farewell", "moonlit_lullaby", "Chapter 8: the farewell, very light (CC0)"),
    ("Ch8", "MUS-83_balloon", "field_of_dreams", "Chapter 8: the balloon rises (CC0)"),
]


def loudness(path):
    p = subprocess.run(["ffmpeg", "-nostats", "-i", path, "-af", "ebur128=peak=true", "-f", "null", "-"], capture_output=True, text=True)
    summary = p.stderr.split("Summary:")[-1]
    return float(re.search(r"I:\s+(-?[\d.]+) LUFS", summary).group(1))


def main():
    only = sys.argv[1:]      # e.g. MUS-7: only the files whose name starts with one of these
    for folder, name, tid, why in TABLE:
        if only and not any(name.startswith(o) for o in only):
            continue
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
