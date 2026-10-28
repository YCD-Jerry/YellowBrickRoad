# 堪萨斯版多萝西 SK_DorothyKansas（ART-189，2026-10-28 晚）

- **来源：**Tripo 智能网格 P2.0 多视图（ART-189 v1 四视图，四边面 12000，实得 13741 面），贴图后用人形 Mixamo 绑定，共花 140 积分。原件和审图截图在 `SourceArt/tripo/dorothy_kansas/`。
- **构建：**`figure_build.py` 里的 "DorothyKansas"，身高 1.45 m，和 SK_Dorothy 一致。裙骨和裙子权重跟另外两个版本相同（下摆离地 0.354 m，比 Oz 裙短；四个方向的下摆半径为前 0.16、后 0.19、左 0.21、右 0.21 m），SkirtSpring 按她自己的网格量下摆。
- **导入：**CharacterArt 按人形导入，缩放 1，自己的材质 M_DorothyKansasPrint，贴图 T_DorothyKansas_BaseColor.jpg。gait_diag：humanScale 0.795，髋高 0.784 m，膝 6/6。

## 裙子验收（8 帧逐顶点）

| 动作 | 穿出顶点（最深） |
|---|---|
| Idle / Walk / Jog / PickUp / Sleep | 0 |
| Run3（多萝西现在用的跑步） | 68（14.3 cm，都在侧面小腿） |
| Run2 | 20 |
| Run（已不用） | 101 |
| PickUpGround（蹲下） | 1984，**未解决**，见上一级 README 末尾 |

试过把 SkirtSpring 的留空从 3.5 cm 加到 5 cm 和 8 cm，Run3 只降到 62 和 56，压不到 20 以下，所以保留默认值。剩下的是跑步时小腿甩到侧面那一下：她的裙子比 Oz 版短、窄，侧面两根裙骨往外摆的余量不够。

## v2（2026-10-29）：按 ART-189 v2 重做

v1 照单子画了两条辫子，违反 STYLE_GUIDE（双麻花辫是电影造型）。v2 改成后颈布条低扎、围裙、碎花裙。Tripo P2.0 多视图，四边面 12000，实得 12467 面，花 140 积分。按新流程，白模先从六个角度看过：后脑是布条扎的头发，只有一张脸，然后才贴图。截图在 `SourceArt/tripo/dorothy_kansas_v2/review/`。

裙子（8 帧逐顶点）：Idle、Walk、Jog、PickUp、Sleep 都是 0；Run 122（几乎都是后跟踢起时的鞋）；Run3 30；PickUpGround2 263（主要是后脚鞋底从跪着的裙摆后面露出来）；PickUpGround 1981（蹲下时盖不住，序章现在用的就是这段）。gait_diag：humanScale 0.795，膝 6/6。
