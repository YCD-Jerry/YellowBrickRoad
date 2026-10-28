# 林下植物（森林地面）素材 — 来源和许可

2026-10-29，美术流水线会话，总指挥派。全部是 Quaternius 的模型，**CC0 1.0**（公有领域，可商用，不需要署名）。

| 游戏里 | 源文件 | 出处 | 许可 |
|---|---|---|---|
| SM_UG_Fern（蕨，0.7 m 高，约 2.3 m 宽） | source/Fern_1.fbx | Quaternius Stylized Nature MegaKit（免费 Standard 版），quaternius.com | CC0，见 MegaKit_License.txt |
| SM_UG_GroundLeaves（地面阔叶，0.25 m） | source/Plant_7_Big.fbx | 同上 | CC0 |
| SM_UG_BroadPlant（阔叶小植物，0.9 m） | source/Plant_1_Big.fbx | 同上 | CC0 |
| SM_UG_Shrub（灌木，1.1 m） | source/Bush_Common.fbx | 同上 | CC0 |
| SM_UG_Mushroom（小蘑菇，0.2 m） | source/Mushroom_Common.fbx | 同上 | CC0 |
| SM_UG_Mushroom_Shelf（树舌菌，0.35 m，减面到 1200） | source/Mushroom_Laetiporus.fbx | 同上 | CC0 |
| SM_UG_Log_Moss（带苔藓和小蘑菇的倒木，约 2.3 m 长） | source/WoodLog_Moss.glb | Quaternius Ultimate Nature Pack，"Wood Log with Moss"，https://poly.pizza/m/nwsYvcI0bC | CC0（Poly Pizza 标 Public Domain） |
| SM_UG_Log（光倒木，约 2.4 m 长） | source/WoodLog.glb | 同包 "Wood Log"，https://poly.pizza/m/L4E32Wee6C | CC0 |
| SM_UG_Stump_Moss（带苔藓树桩，0.55 m） | source/TreeStump_Moss.glb | 同包 "Tree Stump with Moss"，https://poly.pizza/m/nFvEbUX6LE | CC0 |
| SM_UG_Rock_Moss（带苔藓石头，0.6 m） | source/Rock_Moss.glb | 同包 "Rock Moss"，https://poly.pizza/m/Oar39tFugM | CC0 |

贴图 `textures/`：Leaves.png、Leaves_TwistedTree.png、Mushrooms.png 来自 MegaKit；**Leaves_Green.png 是 Claude 改的**：Leaves.png 里紫色那一块（Plant_7 用的）色相转成绿色，其他不变。

Ultimate Nature Pack 原本放在 Google Drive（quaternius.com/packs/ultimatenature.html），那天 Drive 报"下载次数超限"，所以四个模型是从 Poly Pizza 单个下的，同一作者、同一许可。

## 怎么重做

1. `blender -b --factory-startup --python SourceArt/blender/build/forest_undergrowth.py -- --root D:/GameDev/YellowBrickRoad`：合并成一个网格，按高度缩放，原点在底部中心，材质改名 UG_*，导出到 `Assets/_Project/Art/Environment/Forest/Undergrowth/`，贴图一起拷过去。
2. Unity：`YBR/Setup/8. Import Forest Undergrowth`（`ForestUndergrowthArt.cs`）建 M_UG_* 材质（叶子 alpha 裁剪、双面）并重映射。灌木叶子用白色遮罩染成和 NatureArt 奥兹灌木一样的绿；木头颜色比原包更棕（原值在我们的光下发粉）。

碰撞体（放的人负责）：倒木、树桩、灌木、石头是实心；蕨、植物、蘑菇不是。

检查图和尺寸：`docs/reviews/undergrowth-20261029/`。没有试玩。
