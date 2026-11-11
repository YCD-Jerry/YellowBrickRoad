#!/usr/bin/env python3
"""Assemble the showreel: shots cut on the waltz's bars, the warm flash, typed words, music and effects.
edit.py [preview|master]  ->  D:\\GameDev\\_trailer\\out\\showreel_<mode>.mp4"""
import os, subprocess, sys
T = r'D:\GameDev\_trailer'
A = r'D:\GameDev\YellowBrickRoad\Assets\_Project\Audio'
FONT = r'D\:/GameDev/YellowBrickRoad/Assets/_Project/Localization/Fonts/LXGWWenKai-Medium.ttf'
# The HUD's objective line (the game's quest guide): Libre Baskerville for Latin, warm white (0.96, 0.94, 0.88). The user wants the music credit in it.
GUIDE_FONT = r'D\:/GameDev/YellowBrickRoad/Assets/_Project/Localization/Fonts/LibreBaskerville-Regular.ttf'
FPS = 60
mode = sys.argv[1] if len(sys.argv) > 1 else 'preview'
# LANG=en: the English end card (shot_menu_en.cs, Jerry / @ycdjry); everything else is the same film.
LANG = os.environ.get('LANG_CUT', 'zh')
END = 'menu_en' if LANG == 'en' else 'menu3'

# Waltz grid (beats3.py, 2026-11-10 evening): one bar is one bass hit, exactly 0.800 s (225 BPM in 3/4), the first bar line 0.088 s
# into the song, steady to 16 ms over the whole piece. Phrases are 8 bars (6.4 s; bars 7, 15, ... breathe out), halves of 4.
# (The old grid, 0.4007 s beats and 1.202 s bars, was 1.5 real bars: half the old cuts fell mid-bar.)
BAR = 0.800
SONG_BAR0 = 0.105      # the attack of "one" (phase.py: the song folded over the 0.8 s bar; melody attack 0.095-0.11 s, bass swells to 0.115-0.145 s)
# The opening: Dorothy in the Chapter 1 house opens the door (shot_house.cs, clip frame 55) and runs out; the cut to the FPV take comes
# when she reaches the spiral's centre (clip frame 217). The song plays from its first note; its bar 4 lands on that cut.
DOOR_OPEN = 55
CENTRE = 217
CUT_BAR = 4
MUSIC_AT = (CENTRE + 1) / FPS - SONG_BAR0 - CUT_BAR * BAR      # film time the song starts
def bar(k): return round((MUSIC_AT + SONG_BAR0 + k * BAR) * FPS)   # film frame of song bar k

# (clip, first frame used in the clip, length in frames)
shots = [('w1_house', 0, bar(CUT_BAR))]
plan = [  # clip, start frame in clip, last bar (song bar the shot ends on)
    ('aerial', 0, 26),          # 22 bars: from the spiral to the fork
    ('w1_run', 60, 32),         # phrase ends at 32
    ('c4_leap', 17, 40), ('c5_party', 30, 48),                           # one phrase each: the Lion's leap (bullet time; take-off on bar 33, landing on bar 39), the party
    ('c6_far', 0, 52), ('c6_street', 0, 56),                            # the Emerald City, a phrase
    ('c6_fountain', 0, 60), ('c7_maze', 128, 64),                       # a phrase: the fountain, then the walls rise
    ('c8_throne', 0, 68),
    (END, 24, 78),          # the end card; its swap (clip frame 216) lands on bar 72
]
# SHORT=1: the 29-second cut for WeChat Moments (user, 2026-11-10): the game only, no title page, link or names.
SHORT = os.environ.get('SHORT') == '1'
if SHORT:
    plan = [
        ('aerial', 0, 12),          # 8 bars: up from the spiral and along Chapter 1's road
        ('c4_leap', 17, 20),        # 8 bars: the Lion's leap (take-off on bar 13, landing on bar 19); it replaces the poppy close-up (user, 2026-11-11)
        ('c5_party', 30, 24),
        ('c6_far', 0, 28), ('c7_maze', 128, 32),
        ('c8_throne', 0, 35),       # 3 bars, the music fades out over it
    ]
cuts = [bar(CUT_BAR)]
k = CUT_BAR
for clip, start, last in plan:
    a = bar(k); b = bar(last); k = last
    shots.append((clip, start, b - a)); cuts.append(b)
total = cuts[-1]
starts = [0] + cuts[:-1]
print('total', total / FPS, 's; cuts at', [round(c / FPS, 2) for c in cuts]); print('music at %.3f s' % MUSIC_AT)

inputs, chains = [], []
for i, (clip, start, n) in enumerate(shots):
    inputs += ['-i', os.path.join(T, 'clips', clip + '.mp4')]
    chains.append(f'[{i}:v]trim=start_frame={start}:end_frame={start + n},setpts=PTS-STARTPTS,setsar=1[v{i}]')
    have = int(subprocess.run(['ffprobe', '-v', 'error', '-count_packets', '-select_streams', 'v', '-show_entries', 'stream=nb_read_packets', '-of', 'csv=p=0', os.path.join(T, 'clips', clip + '.mp4')], capture_output=True, text=True).stdout)
    assert start + n <= have, f'{clip}: needs {start + n} frames, has {have}'
g = ';'.join(chains) + ';' + ''.join(f'[v{i}]' for i in range(len(shots))) + f'concat=n={len(shots)}:v=1:a=0[cat]'

nin = len(shots)
g += ';[cat]null[vf]'

# Typed words in the game's UI font, white, no plate; they only fade, never move.
def text(t, size, y, a, b, fin=0.35, fout=0.3, box=False, font=None, color='white'):
    t = t.replace(':', r'\:').replace("'", "\u2019")
    al = f"if(lt(t,{a}),0,if(lt(t,{a}+{fin}),(t-{a})/{fin},if(lt(t,{b}-{fout}),1,if(lt(t,{b}),({b}-t)/{fout},0))))"
    return f"drawtext=fontfile='{font or FONT}':text='{t}':fontsize={size}:fontcolor={color}:x=(w-text_w)/2:y={y}:alpha='{al}':borderw=2:bordercolor=black@0.55:shadowcolor=black@0.5:shadowx=0:shadowy=2"
end = total / FPS
menu_a = (starts[[s[0] for s in shots].index(END)] / FPS) if not SHORT else end - 4.4   # SHORT: the credit over the last shot, small
words = [
    # The link, the name and the handle are now the title page's own lettering (shot_menu2.cs); only the music credit is typed.
    text('Music  Teddy Bear Waltz · Kevin MacLeod (incompetech.com) · CC BY 4.0', 18 if SHORT else 24, 'h-48' if SHORT else 'h-62', menu_a + 2.0, end + 1, font=GUIDE_FONT, color='0xF5F0E0'),
]
if SHORT: words = []    # user, 2026-11-10: 「署名不需要」 - no words at all in the WeChat cut
g += ';[vf]' + ','.join(words + [f'fade=t=out:st={end - 0.8}:d=0.8:color=black']) + '[vout]'

# Sound: the door one frame after it moves; through the open door the meadow and birds (the game's Oz ambience, AMB-10 and AMB-12,
# which it only plays once the door is open); the waltz from the cut. No wind, no storm (user, 2026-11-10).
def aud(path): inputs.extend(['-i', path]); return len([x for x in inputs if x == '-i']) - 1

amb = {}
for name in ['SFX-11_door_open', 'AMB-10_oz_meadow_loop', 'AMB-12_morning_birds_loop', 'MUS-C1_teddy_bear_waltz']:
    hit = [os.path.join(r, f) for r, _, fs in os.walk(A) for f in fs if f == name + '.ogg']
    amb[name] = aud(hit[0])
door_t = (DOOR_OPEN + 1) / FPS
CUT_T = (CENTRE + 1) / FPS          # the cut to the FPV take
amb_end = CUT_T + 2.6
parts = [
    f"[{amb['SFX-11_door_open']}:a]adelay={int(door_t*1000)}|{int(door_t*1000)},volume=0.6[a0]",
    f"[{amb['AMB-10_oz_meadow_loop']}:a]atrim=0:{amb_end - door_t},afade=t=in:d=1.0,afade=t=out:st={CUT_T - door_t - 0.2}:d=2.6,adelay={int(door_t*1000)}|{int(door_t*1000)},volume=0.55[a1]",
    f"[{amb['AMB-12_morning_birds_loop']}:a]atrim=0:{amb_end - door_t},afade=t=in:d=1.2,afade=t=out:st={CUT_T - door_t - 0.2}:d=2.6,adelay={int(door_t*1000)}|{int(door_t*1000)},volume=0.45[a2]",
    f"[{amb['MUS-C1_teddy_bear_waltz']}:a]afade=t=out:st={end - MUSIC_AT - 3.2}:d=3.2,adelay={int(MUSIC_AT*1000)}|{int(MUSIC_AT*1000)}[a3]",
]
g += ';' + ';'.join(parts) + f";[a0][a1][a2][a3]amix=inputs=4:normalize=0:duration=longest,atrim=0:{end},aresample=48000,loudnorm=I=-14:TP=-1.5:LRA=11,aresample=48000[aout]"

os.makedirs(os.path.join(T, 'out'), exist_ok=True)
out = os.path.join(T, 'out', f'showreel_{mode}' + ('_short' if SHORT else '') + ('_en' if LANG == 'en' else '') + (('_' + sys.argv[2]) if len(sys.argv) > 2 else '') + '.mp4')
tags = ['-map_metadata', '-1', '-map_chapters', '-1', '-fflags', '+bitexact', '-flags:v', '+bitexact', '-flags:a', '+bitexact', '-metadata', 'title=', '-metadata', 'encoder=']
col = ['-colorspace', 'bt709', '-color_primaries', 'bt709', '-color_trc', 'iec61966-2-1', '-color_range', 'tv']
common = ['ffmpeg', '-y', '-v', 'error'] + inputs + ['-filter_complex', g, '-map', '[vout]', '-map', '[aout]', '-r', str(FPS)]
if mode == 'preview':
    cmd = common + ['-c:v', 'libx264', '-preset', 'veryfast', '-crf', '20', '-pix_fmt', 'yuv420p'] + col + ['-c:a', 'aac', '-b:a', '192k', '-movflags', '+faststart'] + tags + [out]
    subprocess.run(cmd, check=True)
else:
    rate = sys.argv[2] if len(sys.argv) > 2 else '16000'
    v = ['-c:v', 'libx264', '-preset', 'slow', '-profile:v', 'high', '-pix_fmt', 'yuv420p', '-b:v', rate + 'k', '-maxrate', str(int(rate) * 3 // 2) + 'k', '-bufsize', str(int(rate) * 2) + 'k', '-g', '120', '-bf', '2', '-flags', '+cgop'] + col
    log = os.path.join(T, 'out', 'pass')
    subprocess.run(common + v + ['-pass', '1', '-passlogfile', log, '-an', '-f', 'null', 'NUL'], check=True)
    subprocess.run(common + v + ['-pass', '2', '-passlogfile', log, '-c:a', 'aac', '-profile:a', 'aac_low', '-b:a', '192k', '-ac', '2', '-movflags', '+faststart'] + tags + [out], check=True)
print(out)
