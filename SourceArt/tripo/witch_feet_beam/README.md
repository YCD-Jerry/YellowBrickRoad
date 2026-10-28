# ART-193 屋角木梁下的腿和银鞋（第一章，2026-10-28 晚）

- **来源：**Tripo 高精度 H3.1，用 GPT 四分之三视图单图生成（4K、去光照、PBR、三角面 5000），实得 4657 面，花 55 积分。
- **构建：**`SourceArt/blender/build/tripo_witch_feet.py`，输出 `Assets/_Project/Art/Environment/Ch1/SM_WitchFeetBeam.fbx`，配 `T_WitchFeetBeam_BaseColor.png` 和 `_Normal.png`。三个部件共用一个材质。
- **尺寸：**梁长 1.3 m，整体 1.30 × 0.86 × 0.58 m。原点在梁底面中心，脚朝 Unity −z。
- **三个子物体**（剧情里腿会消失、鞋留下）：
  - `SM_WitchFeetBeam_Beam`：3194 三角
  - `SM_WitchFeetBeam_Legs`：753 三角
  - `SM_WitchFeetBeam_Shoes`：710 三角
- **怎么拆的：**伸出梁顶面投影之外、在出脚那一侧的面，深色算腿（袜子），浅色算鞋。梁投影以内，偏下方的深色面也算腿。
- **已知小瑕疵**（试到第三版，按规矩停下，没有再改）：
  - 腿伸进梁开口的那一圈袜子仍算在梁上。腿隐藏后，那里看起来就是洞口里面的暗处。
  - 梁底面有几块深色木纹被算进了腿。腿隐藏后梁底会缺几小块，但那一面贴着地，平常看不到。
- **截图：**`review/unity_parts_tinted.png` 按部件上色：白是梁，红是腿，青是鞋。`unity_shoes_only.png` 是只留鞋的样子。
