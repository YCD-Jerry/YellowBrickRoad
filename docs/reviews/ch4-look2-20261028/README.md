# 第四章画面第二轮（2026-10-28，"第四章"会话）

对照 GPT 的总览图 `SourceArt/concept/ART-142_ch4_deep_forest_overview_v1.png`（REFERENCE_SAC B16：硬阳光、清楚的近景、暗处不发黑）。编辑模式临时相机截图（`D:\GameDev\_eval\ch4_look2.cs`，机位和第一轮 `ch4-look-20261028` 相同），`before_after.jpg` 左列第一轮、右列第二轮。没有试玩。

## 改了什么（`Ch4Builder.cs`、`OzProps4.cs`）

- **沟是石头峡谷，不再是草坡**：每道沟底 90 根尖石柱（1.6–4.2 m），两侧沟壁每 1.4–2.2 m 一块岩面，顶齐沟沿；路口、跳沟点和桥位 ±5 m 内岩面比沟沿低 0.6 m，挡不住跳跃和树桥。Quaternius 岩石（CC0），换成灰石材质 `Ch4_Cliff` / `Ch4_CliffDark`（原包的沙漠贴图偏橙）。**不实心**（删掉了自带的 MeshCollider；空气墙外，没人能到）。
- **砖路落满枯叶**：枯枝减半变细，每处 4–8 片三色落叶（`Ch4_DeadLeaf` 橙、`Ch4_DeadLeafRed` 红褐、`Ch4_DeadLeafGold` 金黄）。不实心。
- **路边像花园边**：新函数 `BuildRoadsideDressing`，三段路两侧 2–4 m 内放花丛和蕨（不实心）和少量小石头（3.2 m 以外，**实心**，岩石自带 MeshCollider），避开起点、沟岸、大树、狮子和卡利达的位置、河岸。
- **光变暖**：太阳 (1, 0.89, 0.68)、强度 2.0，阴影 0.82；环境光提亮偏暖绿；阳光柱金色。
- 林中和路边的石头换成苔绿灰 `Ch4_MossyRock`。
- 每段砖路两端 2.4 m 内不长草（砖模块会伸出折线末端，草从砖里长出来）。

## 还差（第三轮）

- 大树仍是圆柱加球；等 Tripo 或换 Quaternius 大树。
- 落叶是方片，近看像纸屑；以后换成叶片贴图的小面片。
- ART-142 的瀑布和河对岸的果树、花海没做；河还是平面水。
- 狮子、卡利达仍是方块（等 Tripo：`Art/Characters/CowardlyLion/SK_CowardlyLion.fbx`、`Art/Characters/Kalidah/SK_Kalidah.fbx`）。
