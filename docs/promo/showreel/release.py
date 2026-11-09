#!/usr/bin/env python3
"""Between batches: leave Play, hand the editor back (World only, clean), drop the lock. TEAM 6.11."""
import os, subprocess, time
here = os.path.dirname(os.path.abspath(__file__))
env = dict(os.environ, UNITY_PROJECT_PATH=r'D:\GameDev\YellowBrickRoad')
def ev(f):
    r = subprocess.run(['unity', 'command', 'script', 'eval_file', '--file', f], capture_output=True, text=True, encoding='utf8', errors='replace', env=env)
    return r.stdout + r.stderr
ev(os.path.join(here, 'stop.cs'))
for i in range(60):
    o = ev(r'D:\GameDev\_eval\playing.cs')
    if 'playing=False' in o: break
    time.sleep(2)
print(o[-140:])
print(ev(r'D:\GameDev\_eval\hand_back.cs')[-120:])
lock = r'D:\GameDev\_eval\editor.lock'
if os.path.exists(lock): os.remove(lock)
print('lock gone', not os.path.exists(lock))
