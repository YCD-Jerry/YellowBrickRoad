#!/bin/bash
# The lost-mesh scan by itself: one short lock, an hour's wait at most, nothing saved. Also sourced by the rebuild scripts through scan_step.
export UNITY_PROJECT_PATH='D:\GameDev\YellowBrickRoad'
L=/d/GameDev/_eval/editor.lock; E=/d/GameDev/_eval; END=$(( $(date +%s) + 3600 ))
release() { grep -q 大地图 $L 2>/dev/null && rm -f $L; }
playing() { unity command script eval_file --file 'D:\GameDev\_eval\playing.cs' 2>&1 | grep -q 'playing=False' && return 1; return 0; }
got=0
set -o noclobber
while [ $(date +%s) -lt $END ]; do
  if [ ! -f $L ] && [ ! -f $E/import.lock ] && echo "大地图 丢网格扫描" > $L 2>/dev/null; then
    sleep 20
    if grep -q 大地图 $L; then
      if playing; then release; else got=1; break; fi
    fi
  fi
  sleep 10
done
set +o noclobber
[ $got = 1 ] || { echo "NO LOCK: $(cat $L)"; exit 6; }
printf '\xEF\xBB\xBF大地图 丢网格扫描 %s\n' "$(date '+%F %T')" > $L
. $E/scan_step.sh
scan_step; r=$?
unity command script eval_file --file 'D:\GameDev\_eval\hand_back.cs' --timeout 120 2>&1 | tail -1 | cut -c1-100
release; echo "== done $(date '+%T') scan exit $r"; exit $r
