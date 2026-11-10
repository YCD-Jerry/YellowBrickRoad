"""tune_c7.py R0 R1 H0 H1 LOOKPAST FOV [every]: fill shot_c7.cs's numbers into _c7.cs and run it."""
import os, subprocess, sys
here = os.path.dirname(os.path.abspath(__file__))
names = ['RADIUS0', 'RADIUS1', 'HEIGHT0', 'HEIGHT1', 'LOOKPAST', 'FOV']
s = open(os.path.join(here, 'shot_c7.cs'), encoding='utf8').read()
for n, v in zip(names, sys.argv[1:7]): s = s.replace(n, v + 'f')
open(os.path.join(here, '_c7.cs'), 'w', encoding='utf8').write(s)
every = sys.argv[7] if len(sys.argv) > 7 else '10'
sys.exit(subprocess.run([sys.executable, os.path.join(here, 'run.py'), '_c7.cs', '1200', every]).returncode)
