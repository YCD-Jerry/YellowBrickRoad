# 女巫城堡院子里的树坑 SM_TreePit（N-237，第七章订，2026-11-07 夜）

第七章院子里那棵高树原来是从地砖里直接长出来的，下面垫一块平的土色圆片（`TreePit`）和一圈圆环（`TreePitRim`）。总指挥退回了平片版，点名由建模来做：一圈砌石立边，坑里是真的泥土。

## 交付

| 文件 | 说明 |
|---|---|
| `Assets/_Project/Art/Environment/Ch7/TreePit/SM_TreePit.fbx` | 两个物体：`Rim`（立边，6 964 三角面，材质槽 `C7_Flag_A/B/C`、`C7_Dust`，已对到第七章 `Ch7/Materials/` 的同名材质，环境光遮蔽烘在顶点色里）和 `Soil`（土面，90 706 三角面，材质 `M_TreePitSoil`） |
| `…/TreePit/M_TreePitSoil.mat` | URP Lit：底色图、金属度/光滑度图（R 金属度 0，A 光滑度）、法线图 |
| `…/TreePit/T_TreePitSoil_BaseColor.png` | 4096，sRGB |
| `…/TreePit/T_TreePitSoil_MetallicSmoothness.png` | 4096，线性 |
| `…/TreePit/T_TreePitSoil_Normal.png` | 4096，切线空间（OpenGL，Unity 默认） |
| `Assets/_Project/Art/Environment/Ch7/Castle/SM_CastleYard.fbx` | 院子铺地重出了一版：树周围的地砖挖出一个圆洞（见下面"院子的洞"） |

- **原点在坑中心、地砖顶面高度**（y=0 是地砖面），+Y 向上，米为单位。圆的，转多少度都一样。
- **放在 `Ch7Director.k_TreeAt` = (-217, y, 10)，y = 0.048**（那里地砖顶面的高度，从上往下打射线量的，打到 `PavingWalk`）。**不要放得更低**，原因见下面"土为什么只低 3 cm"。
- **立边**：13 块弧形石，每块长短、宽窄、高低都不一样（高出地砖 8 到 12 cm，宽 20 到 25 cm），顶面不平，棱角磨圆，有几处缺角；石缝 12 mm，填院子的灰土（`C7_Dust`）。用院子地砖的同一种石头（`C7_Flag_A/B/C`），颜色和周围地砖一致。内径 2.6 m，外沿半径 1.499 到 1.544 m；石脚埋到 -0.16，挖掉的地砖边缘藏在石块下面。
- **土**：深暖棕色，有颗粒（烘进贴图的细砂和法线），70 个小土块、720 粒碎土、16 颗小石子、17 片落叶（高树叶子的金黄、橙色和一片枯褐）、42 根干草；中间往树干方向微微隆起，靠立边的地方略低。土面伸到石块内侧底下 3.5 cm，石块和土之间没有缝。离中心 0.42 m 以内不放东西（树干和根的位置）。
- **碰撞体**：第七章给 `Rim` 加 Box（或几个 Box 拼一圈），`Soil` 不加。建模这边没加任何碰撞体。
- **尺寸**：Rim 3.084 × 0.283 × 3.071 m（含埋进地里的 16 cm），Soil 2.67 × 0.069 × 2.67 m（含土块和落叶）。

## 土为什么只低 3 cm（订单写的是约 5 cm）

第一次进 Unity 看，土面被一块平的米黄色面盖住，只有高的地方露出几块深色。查下来是第七章荒地的地面 `Environment/Waste/Ground`：一个 440 × 240 m 的方块，**顶面正好在 y=0**。院子地砖顶面才 0.03 到 0.07（平均 0.048），地砖下面就是这块沙地，坑挖到 5 cm 深就到了沙地顶上，再往下的东西都被它盖住。

所以土面改成平均比地砖低 3 cm，最深处（靠石块）低 4.5 cm；放在 y=0.048 时，土面每一点都比沙地高 2 mm 以上。立边高出地砖 8 到 12 cm，从坑里看石边有 11 到 16 cm，看上去仍然是下陷的土坑。如果第七章以后要更深的坑，得先在树下面把 `Waste/Ground` 挖开或压低（比如那一块换成别的地面），那时我再把土降回 5 cm，只改 `ch7_treepit.py` 里的 `SOIL` 一个数。审图场景里也加上了这块沙地（y=-0.048 的米黄平面），以后在 Blender 里就能看出来。

## 院子的洞（`SM_CastleYard`）

第七章说挖掉坑里的地砖由他们来做，但院子铺地是一个整体 mesh（`Paving`），石缝里的灰土是 z=0.02 的一整片，在 Unity 里没法只挖一块。我就在生成院子的脚本里挖了：`ch7_castle.py` 新加 `TREE_PIT = (-12, 10, 1.47, 1.40)`（城堡坐标的东、北，地砖切到 1.47 m，灰土切到 1.40 m，都在立边石块下面），`paving(..., pits=[TREE_PIT])`：

- 圆外的地砖不动；完全在圆里的去掉；被圆切到的那几块，顶面细分成 16 × 16 的网格，圆里的点推到圆上，倒角的侧面只留圆外的部分。
- 灰土在坑周围的方块里挖掉，用一圈四边形从方块边接到半径 1.40 的圆。
- **每块地砖从随机数里取值的次数和顺序都没变**，所以院子其余地方、柱子、柴堆和原来一模一样：用 `yard_diff.py` 比过新旧两个 FBX，柱子、柴堆的顶点 0 处不同；铺地不同的顶点只在坑周围 1.56 m 以内，加上灰土因为挖洞重新切块多出来的角点。
- 铺地三角面 12 416 → 18 342（被切的十来块地砖顶面细分）。blender-asset-qa 通过，警告和旧版完全一样，没有新问题。

第七章那边：`TreePit`、`TreePitRim` 两块平片可以删掉；坑里的地砖已经没了，不用再挖。

**第七章已接入（f789df42）**：放在 y=0.048，立边用一圈 16 个 Box 作碰撞体，两块平片删了，稻草堆往外挪了 30 cm；土面低 3 cm 先这样。它的截图在 `docs/reviews/ch7-n237/`。建模看过：立边坐在地砖上、切口不露，土面完整，没有要改的。

## 检查

- **blender-asset-qa（game，两个物体一起，z-fight 阈值 0.3 mm、接触 6 mm）**：通过，没有错误，闪烁面 0 对，没有悬空的件（每个土块、石子、落叶、干草都碰着土面）。接受的警告：
  - Rim UV 重叠 82%：按米铺的贴图坐标，和城堡、院子地砖一样，每块石头读同一张砂岩纹理，不烘贴图，不影响。
  - 重复顶点 Rim 1952 / Soil 252：硬边（石块的倒角、缺口，土块和石子的面）各自一圈顶点，不是没焊上的缝。
  - Soil 背靠背的面 2 对：土面上的小件（土块、落叶）底面和土面贴着的两处，朝下、看不见，不会闪。
  - 最低点 -0.16：立边石脚故意埋进地里。
- **Unity（编辑模式，第七章场景）**：Rim 6 964 三角面、顶点色有、四个材质对上了第七章的；Soil 90 706 三角面、`M_TreePitSoil`；三张贴图 4096。截图时只是不画 `TreePit`、`TreePitRim` 两块平片，场景没有改、没有保存（`dirty before=False after=False`）。

## 给第七章的小提醒

- 稻草堆 `StrawPile/SM_StrawSpill` 现在有一角搭在立边上（`03_unity.jpg` 前两张）。看上去像稻草散到石边上，也说得过去；要是想让它整个落在地砖上，往外挪 30 cm 左右。
- 树根贴近镜头时那块网纹是 `M_TallTree_Bark` 近距离的抖动淡出，不是树坑的问题。

## 做法

脚本 `SourceArt/blender/build/ch7/ch7_treepit.py`（Blender 5.2，`-b --factory-startup --python`）：

```
ch7_treepit.py -- --out D:/GameDev/_wip/treepit/final2 --size 4096 --sheet D:/GameDev/_wip/treepit/final2/review --tree Assets/_Project/Art/Environment/Ch7/Tree/SM_TallTree.fbx
ch7_castle.py  -- --only SM_CastleYard --out <文件夹>
qa_pit.py      -- <SM_TreePit.fbx>
yard_diff.py   -- <旧 SM_CastleYard.fbx> <新 SM_CastleYard.fbx>
```

- 立边：每块石头按弧长分段，顶面 6 行网格加三层噪声做不平，内外和端头倒角，顶面边上随机挖 2 到 4 个缺口，石缝里是灰土块；最后烘环境光遮蔽到顶点色。
- 土：320 × 110 的圆形网格按 `soil_z` 起伏；土块是细分次数不同的扭曲球，落叶是弯过的叶片，干草是细棱柱。程序化材质（Voronoi 颗粒、两层细噪声、潮湿的深色斑块、凹凸），用 Cycles 烘成三张 4096 贴图；干草和其他细东西读贴图角上一块纯色（防止 mip 混色，和 `SM_WitchMelted` 的流苏同一个办法）。
- Unity 这一步是 `D:\GameDev\_eval\treepit_round.ps1`（备份在 `docs/claude-setup/eval/`）：等编辑器锁和 guard（用户在玩就不往 Assets 放东西），复制 FBX 和贴图、建 `M_TreePitSoil`、对材质槽（`treepit_import.cs`），再截图（`treepit_shots.cs`）；`-Yard` 只换院子。`treepit_probe.cs` 列出坑里所有画出来的东西，这次就是靠它找到沙地。

## 图

- `01_views.jpg`：Blender，三视角（斜上、人眼高度、正上方），周围是按第七章切法切过的地砖和沙地；树干只用来看比例。
- `02_closeups.jpg`：立边近看、土面近看。
- `03_unity.jpg`：Unity 编辑模式，第七章场景里的高树下，放在 y=0.048，用的是新的院子铺地：玩家视角、侧面、高处俯看、土面近看。
