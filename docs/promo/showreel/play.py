#!/usr/bin/env python3
"""Stop Play if running, enter Play in a scene: play.py Ch5_PoppyField | World/World"""
import os, re, subprocess, sys, time, datetime
here = os.path.dirname(os.path.abspath(__file__))
env = dict(os.environ, UNITY_PROJECT_PATH=r'D:\GameDev\YellowBrickRoad')
def ev(f):
    r = subprocess.run(['unity', 'command', 'script', 'eval_file', '--file', f], capture_output=True, text=True, encoding='utf8', errors='replace', env=env)
    return r.stdout + r.stderr
lock = r'D:\GameDev\_eval\editor.lock'
mine = os.path.exists(lock) and open(lock, encoding='utf-8-sig').read().startswith('showreel')
g = subprocess.run(['powershell', '-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', r'D:\GameDev\_eval\guard.ps1', 'showreel'], capture_output=True, text=True, env=env)
# 3 (in Play) is only fine when the Play is this capture's own, under its own lock
if g.returncode != 0 and not (g.returncode == 3 and mine): print('guard', g.returncode, g.stdout.strip()); sys.exit(g.returncode)
open(lock, 'w', encoding='utf8').write('showreel ' + datetime.datetime.now().isoformat(timespec='seconds') + ' capture\n')
ev(os.path.join(here, 'stop.cs'))
for i in range(40):
    if 'playing=False' in ev(r'D:\GameDev\_eval\playing.cs'): break
    time.sleep(2)
tmp = os.path.join(here, '_play.cs')
open(tmp, 'w', encoding='utf8').write(open(os.path.join(here, 'play_scene.cs'), encoding='utf8').read().replace('SCENEPATH', 'Assets/_Project/Scenes/' + sys.argv[1] + '.unity'))
print(ev(tmp)[-160:])
for i in range(90):
    time.sleep(2)
    o = ev(r'D:\GameDev\_eval\playing.cs')
    if 'playing=True' in o: print(o[-120:]); time.sleep(2); break
else: print('never entered Play', o[-300:]); sys.exit(1)
