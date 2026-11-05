"""Brings Dorothy's house and its door into the project (run holding the editor lock)."""
import filecmp
import os
import shutil
import time

OUT = "D:/GameDev/_wip/props_out/"
TEX = "C:/Users/ycd_1/AppData/Local/Temp/claude/D--GameDev-YellowBrickRoad/621df456-172a-4db7-98f2-036233dfa999/scratchpad/housetex/"
ART = "D:/GameDev/YellowBrickRoad/Assets/_Project/Art/Environment/Ch0/"
for src, dst in (
    (OUT + "SM_HouseV2.fbx", ART + "SM_HouseV2.fbx"),
    (OUT + "SM_HouseDoorV2.fbx", ART + "SM_HouseDoorV2.fbx"),
    (TEX + "T_HouseV2_BaseColor.png", ART + "T_HouseV2_BaseColor.png"),
    (TEX + "T_HouseV2_Normal.png", ART + "T_HouseV2_Normal.png"),
    (OUT + "SM_DeadTree.fbx", ART + "../Ch4/SM_DeadTree.fbx"),
    (OUT + "SM_DeadTreeStump.fbx", ART + "../Ch4/SM_DeadTreeStump.fbx"),
):
    if os.path.exists(dst) and filecmp.cmp(src, dst, shallow=False):
        continue
    for attempt in range(6):
        try:
            shutil.copyfile(src, dst)
            break
        except OSError as e:
            print("copy waits", e)
            time.sleep(10)
    print("in", os.path.basename(dst), os.path.getsize(dst) // 1024, "KB")
