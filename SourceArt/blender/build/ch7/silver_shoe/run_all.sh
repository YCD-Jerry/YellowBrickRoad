#!/bin/sh
# Stages 1-3 and the review renders of SM_SilverShoe.
set -e
B="/c/Program Files/Blender Foundation/Blender 5.2/blender.exe"
W=D:/GameDev/_wip/silver_shoe
cd $W
"$B" -b --factory-startup --python shoe_sdf.py -- $W/s1 </dev/null > log_s1.txt 2>&1
grep "last mesh open\|shoe mesh\|bounds" log_s1.txt
"$B" -b --factory-startup --python shoe_low.py -- $W/s1 $W/s2 4096 </dev/null > log_s2.txt 2>&1
grep "low tris\|saved" log_s2.txt
"$B" -b s2/low.blend --factory-startup --python shoe_ao.py -- $W/s2 </dev/null > log_ao.txt 2>&1
grep "ao mean" log_ao.txt
python shoe_tex.py s1 s2 s3 > log_s3.txt 2>&1
grep "parts\|line\|wrote\|done" log_s3.txt
"$B" -b s2/low.blend --factory-startup --python render_views.py -- ShoeLow tex $W/s3/tex.png 700 $W/s3 </dev/null 2>&1 | grep "^views" | sed 's/views //' | tr ';' '\n' > s3/views.txt
python sheet.py s3/tex_sheet.jpg 4 $(cat s3/views.txt | tr '\n' ' ')
"$B" -b s2/low.blend --factory-startup --python closeups.py -- ShoeLow $W/s3 $W/s3 </dev/null > log_close.txt 2>&1
cd s3 && python ../sheet.py close_sheet.jpg 3 close_toe_band.png close_topline_side.png close_back_seam.png close_heel.png close_sole_under.png close_inside.png
echo ALL DONE
