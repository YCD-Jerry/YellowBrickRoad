# 第八章：缝气球的桌子和三卷绸（建模，2026-11-06）

`docs/chapters/ch8_assets.md` 第 8 项，不要概念图。原著第十七章：奥兹裁绸子，多萝西一条条缝起来，先浅绿，再深绿，最后翡翠绿。剧本（`ch8_outline.md`）：玩家走到桌边按 F 三次，缝这三条。

源文件：`SourceArt/blender/build/ch8/ch8_sewing.py`。导入：`Scripts/Editor/Ch8PropArt.cs`，菜单 `YBR/Setup/Chapter 8 Models`。

## 每件是什么

| 件 | 物体 | 面数 | 内容 | 自评 |
|---|---|---|---|---|
| `SM_SewTable` | `Table` | 5.8 千 | 一张朴素的工作台，和第六章奥兹那把扶手椅（`EC2_OzChair`）一个木头、一个做法：1.6×0.8，面高 0.78；厚桌面、两头横向的封边木、桌裙、前面一个抽屉带铜拉手、四条车木腿、H 形横撑。桌上：奥兹的大剪刀（张开放着）、番茄形针插（绿萼、插着针）、两轴绿线、铜顶针、一卷皮尺、一块裁缝划粉 | 92 |
| `SM_SilkStrips` | `SilkLight`、`SilkDark`、`SilkEmerald` | 各 2.8 千 | 三卷绸：卷筒在桌子后面，绸子展开铺到桌前沿，再软软地垂下 16 cm；铺平的一段有不规则的起伏。三条各是一个物体，导演可以缝一条关一条 | 92 |

"窗边椅子"：用第六章已经有的 `EC2_OzChair`（`ec_door.oz_chair`），不重做。要放到窗边就在第八章里挪。

## 怎么放（给第八章）

- **`SM_SewTable`**：原点在桌子中心，地面上，正面（她站着缝的一边）朝 Unity +z。放在 `BuildCh8Balloon` 的 `tableAt`，旋转 0，正好替换 `SewTable` 灰盒（1.6×0.8×0.8，关渲染、留碰撞体）。实心：桌子（家具）；桌上的小东西不另加碰撞体。
- **`SM_SilkStrips`**：放在同一个 `tableAt`，旋转 0。三条的位置和灰盒 `Silk` 一样：浅绿 x −0.5、深绿 0、翡翠绿 +0.5（Unity）。三个子物体 `SilkLight`、`SilkDark`、`SilkEmerald` 可以直接填进 `m_SilkOnTable`，替换三块灰盒绸条。不实心。

## 材质

- 桌子的木头和铜：第六章的 `City_EC_Wood`、`City_EC_Gold`（`OzProps6City` 建的）。`Ch8PropArt` 按名字找，找不到会警告。
- 绸子：气球的三种暗花绸 `M_Silk_Light`、`M_Silk_Dark`、`M_Silk_Emerald`，桌上的料子和缝出来的气球是同一种。
- 其余：剪刀、针用 `GF8_Steel`，大头针头用 `GF8_PinRed`、`GF8_PinWhite`；针插、萼片、两色线、皮尺、划粉用 `S8_*`。

## QA（blender-asset-qa，`qa_props.py`，按导出的 FBX 查）

四个物体全部通过：`Table`、`SilkLight`、`SilkDark`、`SilkEmerald`。

修掉的：
- 桌裙四块板在转角处共面：长板插进端板，去掉倒角。
- 剪刀柄和刀片的面相距不到 0.3 mm。
- 工具原来是单独的物体，划粉在那个物体里没有挨着别的零件，QA 判成悬空；工具并进桌子，同一个物体。

## 图

Blender 渲染（`blender/`）：正面、斜看、工具、绸子、桌下、俯看。
