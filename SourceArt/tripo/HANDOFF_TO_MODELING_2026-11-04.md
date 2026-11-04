# 交接给“建模”会话（2026-11-04，美术流水线）

用户决定 Tripo 只做人物（`docs/backlog/2026-11-04-night.md` D-1），这批不再上传 Tripo，改由建模会话用 Blender 做。质量优先，慢没关系（D-3）。铁皮人不在这里：继续用现有模型（D-2）。

下面的数字都来自游戏，章节代码按它们留了位置。图是参考；图和数字冲突时听数字。尺寸要动先问对应章。

**参考图用 `SourceArt/concept/` 里的原图，不要用 `tripo/*/input/`：** input 是为 Tripo 处理过的（枯树的端面缩到 1/4，并且转了方向）。
比例底图在 `SourceArt/concept/ref/ART-23x/GUIDE_*.png`，画底图的脚本在 `SourceArt/tools/`（`house_turnaround_guides.py`、`raft_guides.py`、`deadtree_guides.py`、`citygate_guides.py`），比例尺写在脚本里（如房子 200 px/m，城门 150 px/m）。

| 模型 | 路径 | 谁要 | 参考图 |
|---|---|---|---|
| 多萝西的家 | `Environment/Ch0/SM_HouseV2.fbx` | 序章、第一章、大地图 | `ART-231_house_turnaround_v1_front`、`_v2_back/left/right`；材质看 `ART-219_house_concept_v1` |
| 木筏 | `SM_Raft` 原路径（问第五章） | 第五章 | `ART-233_raft_v1_top/side/bow/threequarter` |
| 枯树 | `Environment/Ch4/SM_DeadTree.fbx` | 第四章 | `ART-234_deadtree_v3_side_a/side_b/butt/tip`、`ART-234_cut_v3` |
| 树桩 | `Environment/Ch4/SM_DeadTreeStump.fbx` | 第四章 | `ART-234_stump_v3_front/right/back/left`、`ART-234_cut_v3` |
| 城门框和门板 | `Environment/Ch6/`（路径问第五章） | 第六章 | `ART-235_citygate_v2_front/back/side`、`ART-235_leaves_v2_outside/inside` |
| 城门铃 | `Environment/Ch6/SM_EC_GateBell.fbx` | 第六章 | `ART-235_gatebell_v1_side/front` |

路径相对 `Assets/_Project/Art/`。旧的 `SM_House`、`SM_HouseExterior`、`tripo_house_shell.py` 保留，新模型放新路径。

## 多萝西的家

- 外墙 7.2 × 6.2 m，墙高 2.8 m，屋脊 4.25 m（坡度 25°），檐口约 2.64 m。
- 门在正面正中，净宽 1.2 m，地板 0.25 m 到门顶 2.40 m。窗 1.0 × 0.8 m，窗台 1.10 m，窗心往后墙偏 0.3 m。门前台阶 1.6 × 0.55 m，顶面 0.25 m。
- 门窗洞必须真打通，要和 `HS_` 室内墙的开口对齐。
- 方向：`front` 站在门外看，门在正中；`back` 站在后墙外看，烟囱在画面左；`left` 是站在门外时左手边的山墙，后墙在画面左、台阶在画面右；`right` 相反。
- 门板单独做：1.23 × 2.17 × 0.06 m，贴 `ART-232_door_leaf_v1_outside`、`ART-232_door_leaf_v2_inside`。
- 模型到了以后代码要跟着改的地方，见 `SourceArt/ART_QUEUE.md`“新房子到货后要跟着调的地方”。这些归序章、第一章和大地图，改之前听总指挥分配。

## 木筏

- 6.4 × 4.5 m，甲板面 0.40 m，12 根直径约 0.38 m 的圆木顺长边，三排木钉。
- 用木钉，不用绳子（原著和旁白 `ch5_narr_raft` 都是 wooden pins）。
- 原点在底面中心，船头 +z，一个整体。

## 枯树和树桩

- `SM_DeadTree`：原点在断口中心，+y 沿树干，断口以上长 19.2 m；根部直径 1.36 m，15.5 m 处约 1.1 m。头 16 m 内以及两侧 1 m 内不长枝（人要走过去）。它是躺着用的，模型 -z 朝上（`side_a` 的上方对应 -z）。
- `SM_DeadTreeStump`：原点在地面中心，断口高 0.8 m，最高 1.33 m，根占地约 2.8 m。伸出去的根不超过 0.3 m 高（第四章的要求）。
- 两个断面都用 `ART-234_cut_v3` 圆内的年轮，图里多画的根裁掉。
- 两件都要是封闭网格。

## 城门

翡翠城要整体回炉（N-66）。下面是旧的 ART-235 尺寸，和新设计冲突时由你和第五章定。

- 门洞净宽 4.30 m，椭圆拱，起拱 5.40 m，拱顶 7.50 m。框总宽 10.84 m，高 9 m。门柱到 x ±3.6，门柱块宽 8.4 m。
- 翼墙实心到 6.6 m（宝石带 4.7–5.3 m，压顶 5.3–6.0 m），z ±2.13。门柱向南到 z -2.72。z 0.45 以北、x ±3 内不放东西（门板要开）。
- 门板：拱线外扩 5 cm，厚 0.5 m，铰链在 x ±2.20、z 0.45，中缝重叠约 1 cm。
- 城门铃：铃径约 0.3 m，总长约 1.2 m，原点在墙上的挂点。装在东门柱南面（z -2.72，x 2.6–3.4，y 2.5）。不实心。

**碰撞：** 房子、木筏、枯树、树桩、城门和门板都要实心（模型里不用带，各章现在各自建碰撞体）；铃不实心。
