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

# Waltz grid (measured): beat 60/149.75 s, first downbeat 0.267 s into the song (the song is trimmed to start 0.25 s in).
BEAT = 60 / 149.75
BAR = 3 * BEAT
# The opening (user, 2026-11-10): no prologue, no storm wind. Dorothy in the Chapter 1 house opens the door (shot_house.cs: the door
# starts to turn at clip frame 55) and runs out; the waltz's first downbeat lands one frame after the door moves, and the cut to the
# FPV take comes one bar later, as she crosses the threshold.
DOOR_OPEN = 55
DOWN0 = (DOOR_OPEN + 1) / FPS
MUSIC_AT = DOWN0 - (0.267 - 0.25)          # film time the trimmed song starts
def bar(k): return round((DOWN0 + k * BAR) * FPS)   # film frame of bar k

# (clip, first frame used in the clip, length in frames)
shots = [('w1_house', 0, bar(1))]
plan = [  # clip, start frame in clip, bars it lasts
    ('aerial', 0, 15), ('w1_run', 60, 4), ('c5_poppy', 0, 4), ('c5_party', 30, 5),
    ('c6_far', 0, 4), ('c6_street', 0, 3), ('c6_fountain', 0, 3), ('c7_maze', 120, 3), ('c8_throne', 0, 3), ('menu3', 0, 7),
]
cuts = [bar(1)]
k = 1
for clip, start, bars in plan:
    a = bar(k); k += bars; b = bar(k)
    shots.append((clip, start, b - a)); cuts.append(b)
total = cuts[-1]
starts = [0] + cuts[:-1]
print('total', total / FPS, 's; cuts at', [round(c / FPS, 2) for c in cuts])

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
menu_a = starts[[s[0] for s in shots].index('menu3')] / FPS; end = total / FPS
words = [
    # The link, the name and the handle are now the title page's own lettering (shot_menu2.cs); only the music credit is typed.
    text('Music  Teddy Bear Waltz · Kevin MacLeod (incompetech.com) · CC BY 4.0', 24, 'h-62', menu_a + 2.0, end + 1, font=GUIDE_FONT, color='0xF5F0E0'),
]
g += ';[vf]' + ','.join(words) + f",fade=t=out:st={end - 0.8}:d=0.8:color=black[vout]"

# Sound: the door one frame after it moves, the waltz from the same moment. No wind, no storm (user, 2026-11-10).
def aud(path): inputs.extend(['-i', path]); return len([x for x in inputs if x == '-i']) - 1

amb = {}
for name in ['SFX-11_door_open', 'MUS-C1_teddy_bear_waltz']:
    hit = [os.path.join(r, f) for r, _, fs in os.walk(A) for f in fs if f == name + '.ogg']
    amb[name] = aud(hit[0])
door_t = (DOOR_OPEN + 1) / FPS
parts = [
    f"[{amb['SFX-11_door_open']}:a]adelay={int(door_t*1000)}|{int(door_t*1000)},volume=0.6[a0]",
    f"[{amb['MUS-C1_teddy_bear_waltz']}:a]atrim=start=0.25,asetpts=PTS-STARTPTS,afade=t=out:st={end - MUSIC_AT - 3.2}:d=3.2,adelay={int(MUSIC_AT*1000)}|{int(MUSIC_AT*1000)}[a1]",
]
g += ';' + ';'.join(parts) + f";[a0][a1]amix=inputs=2:normalize=0:duration=longest,atrim=0:{end},aresample=48000,loudnorm=I=-14:TP=-1.5:LRA=11,aresample=48000[aout]"

os.makedirs(os.path.join(T, 'out'), exist_ok=True)
out = os.path.join(T, 'out', f'showreel_{mode}' + (('_' + sys.argv[2]) if len(sys.argv) > 2 else '') + '.mp4')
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
