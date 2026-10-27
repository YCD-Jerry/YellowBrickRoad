# 第三章「铁皮人」灰盒（2026-10-27）

从地图进入、能从头玩到尾的灰盒，结构和第二章相同：标题卡 → 开场旁白两页 → 可玩 → 结尾旁白两页 → 「未完待续」→ 回地图（`GameSettings.CompleteChapter(3)`，第四章仍是"敬请期待"）。剧本见 `docs/chapters/ch3_tin_woodman.md`（主体原著第五章，甲虫一段原著第六章）。

## 生成入口

- 场景：`YBR/Build/Chapter 3 (The Tin Woodman)`（`Scripts/Editor/Ch3Builder.cs`，`Ch0GrayboxBuilder` 的 partial，复用第一章的地面、砖路、小溪、多萝西、托托、镜头、HUD 和暂停菜单；OzLand / RoadPath / GrassField / CharacterArt / CompanionFollower 只调用没改）。走路版稻草人和篮子在新文件 `Scripts/Editor/OzProps.cs`（第二章仍用自己的杆上稻草人，场景没变）。
- 文字：`Localization/Source/Ch3.tsv`（103 条，键前缀 `ch3_`），`YBR/Setup/3. Import Localization Tables`。
- 地图：`MenuBuilder.k_ChapterScenes[3] = "Ch3_TinWoodman"`，已重建 `YBR/Build/Main Menu`（前提是存档里第二章已通关；第四章仍锁定）。
- 流程：`Scripts/Narrative/Ch3Director.cs`。

## 布局

地形仍是 `OzLand`。黄砖路从 (1,-50) 北上到 (0,56)，始终在 x∈[-2,2]。呻吟触发点 (1,-14)；铁皮人在路西的空地 (-7,-6) 面朝路，旁边一棵砍了一半的大树；小木屋 (-10,5)，门朝东南；挡路树枝 z≈22；甲虫 z≈31；森林出口 (0,42)，z>38 树渐稀；翡翠城远景在 z=230。整片地 494 棵 Quaternius 大树（路两侧 1.45–1.75 倍，树冠在路上方相接），7 道阳光柱（向下的聚光灯），淡雾 0.006，硬阴影，环境光偏冷；小木屋里一盏暖色点光和一扇小窗。

## 碰撞体

- 实心：铁皮人（胶囊 r0.32 h1.8，运动学刚体，Ignore Raycast 层）、稻草人（胶囊 r0.3 h1.7，运动学刚体，Ignore Raycast 层）、砍了一半的树、小木屋的地板、墙、屋顶、床、架子（墙和地板在镜头碰撞层，视角留在屋内）、挡路树枝（整体一个 BoxCollider + 雕刻 NavMeshObstacle，砍开后一起关掉，Ignore Raycast 层）、树枝两侧的隐形挡墙、树干（胶囊）、灌木、石头。
- 不实心：甲虫、眼泪、油壶、斧头、篮子、草、蕨、花、水、阳光柱、翡翠城远景。
- 铁皮人的 NavMeshAgent 和 CompanionFollower 开始时关闭，腿上油后打开并跟随；稻草人和托托从一开始就跟随。NavMesh（狗的代理类型 7001）运行时烘焙。

## 数据检查（`D:\GameDev\_eval\ch3_checks.cs`，编辑模式）

```
menuScenes=[Ch0_Prologue,Ch1_FirstDay,Ch2_Scarecrow,Ch3_TinWoodman,,,,,]  buildScenes=MainMenu,Ch0_Prologue,Ch1_FirstDay,Ch2_Scarecrow,Ch3_TinWoodman
Dorothy/Scarecrow/TinWoodman/Cottage/OilCan/Shelf/BlockedRoad/Beetle/EmeraldCityFar/ChoppedTree/YellowBrickRoad/Water/Grass/PauseMenu/SunShafts 齐全；Environment 有 NavMeshSurface（agentType 7001）+ NavMeshRuntimeBaker
followers=3：TinWoodman 关闭（agent 关闭）、Scarecrow 开、Toto 开
多萝西 (1,-0.85,-43) 在地面上，有 PlayerController 和 Footsteps（砖路脚步 SFX-31）
稻草人 脚离地 0.00，可见部分高 2.19 m；铁皮人 脚离地 0.00，可见部分高 2.39 m（举斧），锈斑 11 处（下巴 2 处初始关闭），斧头在右手
Ch3Director 96 个对象引用，只有 m_GlintLight（故意不用）和没画的插画为空；瞳孔 2、眼泪 2、锈斑 1/4/4/2、树枝碎片 10、翡翠城 12 块
互动：LookAtTinMan 按一下 r3.6；ShelfSpot 按住 1.8 s；OilNeck/OilArms/OilLegs/OilJaw 按住 1.2 s r2.6（都是铁皮人的子物体，跟着他走）；ChopBranch 按一下 r3.2
树 494、阳光柱 7、隐形挡墙 2、灌木 36、缺脚本 0；砖路长 107.4 m；树枝有 BoxCollider + 雕刻障碍；小木屋 10 个碰撞体，架子 2.08 m，油壶 2.11 m
雾 0.006，太阳 2.0，饱和度 0，曝光 0.05（Ch3_Volume；画面对照第一轮之后的值）
Ch3 表 zh 103 / en 103，Director + Builder 用到 103 个键，缺 0，多余 0
编译错误 0（控制台里 StoryDirector 的 CS0136 是另一个会话编辑时的旧记录，已修）
```

## 截图（编辑模式，临时相机，`D:\GameDev\_eval\ch3_shots.cs`，不进播放模式）

| 文件 | 内容 |
|---|---|
| `01_start_into_the_forest.png` | 起点：多萝西、稻草人（提篮子）、托托，黄砖路进树林 |
| `02_road_under_the_trees.png` | 路在大树下，阳光柱 |
| `03_clearing_from_road.png` | 从路上看空地：铁皮人举斧站在阳光里，右边是小木屋 |
| `04_tin_woodman_closeup.png` | 铁皮人替身：罐子头、漏斗帽、铆钉圆筒身、关节锈斑、举起的斧头 |
| `05_tin_woodman_face.png` | 脸：眼睛、瞳孔、鼻子、下巴 |
| `06_cottage_outside.png` | 小木屋外观，门里看得见架子上的油壶 |
| `07_cottage_shelf.png` | 屋内：暖光、窗（相机位置偏，架子在画面外，试玩时看） |
| `08_blocked_road.png` | 挡路的树枝（三根粗枝加叶团） |
| `09_beetle_on_the_road.png` | 砖路上的甲虫 |
| `10_forest_exit_and_glint.png` | 森林出口，地平线上的翡翠城 |
| `11_overview_from_south.png` | 俯瞰整片森林 |

## 画面对照第一轮（`docs/REFERENCE_SAC.md` B16 / C 节，总指挥 2026-10-27 晚要求）

三个固定机位（`D:\GameDev\_eval\ch3_look.cs`，可重跑；`before_*` 是灰盒刚搭好时，`after_*` 是这一轮之后）：`1_wide` 路上向空地看、`2_story` 从多萝西那边看铁皮人、`3_close` 贴地看路边草和小木屋。`before_after.jpg` 左列参考（`reference_sac_b612.jpg`）、中列改前、右列改后。

| 项 | 改前 | 改后 |
|---|---|---|
| 太阳 | 强度 1.15，偏橙，阴影 0.9 | 强度 2.0，近白 (1, 0.95, 0.8)，阴影 1.0；仰角 52° 不变 |
| 环境光 | 很暗的绿灰 | 天空偏蓝 (0.4, 0.52, 0.6)、赤道绿 (0.36, 0.46, 0.3)、地面深 (0.14, 0.17, 0.1) |
| 雾 | 指数雾 0.022 绿灰（远树糊成一片） | 指数雾 0.006 淡青（只软化远处） |
| 阳光柱 | 聚光灯 7 + 半透明雾气筒（近看像玻璃） | 聚光灯 9，去掉雾气筒，只留地上的光斑 |
| 后期 | 曝光 -0.05，景深 18–55 m | 曝光 +0.05，景深 30–80 m |

和参考差在哪里：森林的暗是树冠遮出来的，光斑和硬阴影已经清楚；但草地在树荫里仍偏暗偏闷，Sac 的草更亮更饱和；树是 Quaternius 几何树，树种少，树冠边缘硬；小木屋是方块，没有参考里木棚的细节。下一轮：树荫里的环境光再抬一点、换更多树种、等 ART-138 总览图定调色。

## 之后

- 铁皮人换 Tripo 模型（ART-134 已下单）；小木屋和油壶换 Tripo 道具（ART-135 已下单）。
- 插画页 N3_Intro、N3_Story1-5、N3_End1-2 和章名字图 `ch_title_3` 还没下单；声音（呻吟、关节嘎吱、油壶、砍树）还没有，现在用 SFX-35 咔哒声代替上油、SFX-23 代替树枝落地、呻吟用字幕。
- 阳光柱现在只是聚光灯的光斑，以后换体积光或贴片。
- 试玩由用户做：重点看循声找人（呻吟字幕每 7 秒一次）、小木屋里举起稻草人、三次上油的动作、铁皮人跟随会不会卡树、砍树枝后三人一狗能不能过、甲虫一段、出森林时雾散和绿光、回地图。
