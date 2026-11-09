#!/usr/bin/env python3
"""lib.cs + a shot file -> one eval file; start it; wait for status.txt. Usage: run.py shot.cs [timeout_s]"""
import os, subprocess, sys, time
here = os.path.dirname(os.path.abspath(__file__))
shot, timeout = sys.argv[1], int(sys.argv[2]) if len(sys.argv) > 2 else 600
src = open(os.path.join(here, 'lib.cs'), encoding='utf8').read() + '\n' + open(os.path.join(here, shot), encoding='utf8').read()
every = sys.argv[3] if len(sys.argv) > 3 else '30'
src = src.replace('DOPOPPY', 'DOPOPPY_VALUE').replace('DOPOPPY_VALUE', os.environ.get('POPPY', 'false')).replace('EVERY', every).replace('SUFFIX', '' if every == '1' else '_p')
tmp = os.path.join(here, '_built.cs')
open(tmp, 'w', encoding='utf8').write(src)
status = r'D:\GameDev\_trailer\frames\status.txt'
os.makedirs(os.path.dirname(status), exist_ok=True)
if os.path.exists(status): os.remove(status)
env = dict(os.environ, UNITY_PROJECT_PATH=r'D:\GameDev\YellowBrickRoad')
r = subprocess.run(['unity', 'command', 'script', 'eval_file', '--file', tmp], capture_output=True, text=True, encoding='utf8', errors='replace', env=env)
print(r.stdout[-900:], r.stderr[-1500:])
if r.returncode != 0 or '"result":"started' not in r.stdout: sys.exit(1)
t0 = time.time()
while time.time() - t0 < timeout:
    if os.path.exists(status):
        print(round(time.time() - t0), 's:', open(status, encoding='utf8').read()); sys.exit(0)
    time.sleep(2)
print('timed out'); sys.exit(2)
