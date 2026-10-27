# 第五章「罂粟花田」灰盒（2026-10-28 凌晨）

从地图进入、能从头玩到尾的灰盒，结构和第四章相同：标题卡（含一句简介 `ch5_card_blurb`）→ 开场旁白两页 → 可玩 → 结尾旁白两页 → 「第五章 · 完」→ 回地图（`GameSettings.CompleteChapter(5)`，第六章仍是"敬请期待"）。剧本见 `docs/chapters/ch5_poppy_field.md`（原著第八、九章）；PRD 第 5 节有步骤表。

## 生成入口

- 场景：`YBR/Build/Chapter 5 (The Poppy Field)`（`Scripts/Editor/Ch5Builder.cs`，`Ch0GrayboxBuilder` 的 partial；新道具、地面、河和花田在 `Scripts/Editor/OzProps5.cs`；复用第一章的砖路、多萝西、托托、镜头、HUD、暂停菜单和 `OzLight/OzPost`，第四章的狮子和铁皮人方块、OzProps 的走路版稻草人和篮子；OzLand / RoadPath / GrassField / CharacterArt / CompanionFollower / 第 0–4 章的文件只调用没改）。
- 文字：`Localization/Source/Ch5.tsv`（119 条，键前缀 `ch5_`），`YBR/Setup/3. Import Localization Tables`。
- 地图：`MenuBuilder.k_ChapterScenes[5] = "Ch5_PoppyField"`，已重建 `YBR/Build/Main Menu`（前提是存档里第四章已通关或开发者模式；第六章仍锁定）。
- 流程：`Scripts/Narrative/Ch5Director.cs`。

## 布局

地形仍是 `OzLand`，但第五章的地面网格是自己生成的 `Ch5Ground`（z -60…60，17061 顶点）：一条东西向的真河横贯整块地（河心 z=5，岸到岸 18 m，河床 -2.6 m，水面 -1.7 m，`YBR/OzWater` 向东流 1.1 m/s），离河 16 m 内是平地，30 m 外接 OzLand 的小丘。黄砖路两段（南段 40.9 m 到南岸前停住，北段 51 m 从北岸往北）。南岸是第四章森林的边（281 棵 Quaternius 树，从岸往南渐密），北岸是草地和 1798 株罂粟（x 5–62、z 15–52，向北、向西递增；合成 12 块网格存在 `Art/Graybox/Ch5_Poppies/`）。坐标表见剧本文档。

## 碰撞体

- 实心：地面（网格碰撞体，镜头碰撞层）、四边空气墙、两岸空气墙（水深过膝处，默认层，烘进 NavMesh；渡河期间 Director 关掉再打开）、木筏 `SM_Raft`（盒 3×0.3×2，运动学）、三棵做筏的小树（胶囊，砍倒后关掉）、树干（胶囊）、灌木、狮子（胶囊 r0.55 h2.6）、铁皮人（r0.32 h1.8）、稻草人（r0.3 h1.7）、野猫 `SM_Wildcat`（胶囊沿身长 r0.22 h1.0）、托托，都是运动学刚体。
- 不实心：河水、深水触发器（掉进去回最近的岸上起点）、罂粟、草、蕨、石、撑杆 `SM_Pole`、鹳 `SM_Stork`、田鼠 `SM_FieldMouse`、女王 `SM_MouseQueen`、小推车 `SM_MouseTruck`、哨子 `SM_Whistle`、篮子。
- 动态物体在 Ignore Raycast 层或开始时关闭，NavMesh（狗的代理类型 7001，运行时烘焙）不绕它们烘。渡河：伙伴的代理关掉、挂到筏上的座位点；多萝西的 `PlayerController` 和 `CharacterController` 关掉、挂到座位点，镜头目标是她的子物体所以跟着筏走，`CameraLookDriver` 一直开着；登岸 `Teleport` 回地面、伙伴 Warp 到北岸。

## 数据检查（`D:\GameDev\_eval\ch5_checks.cs`，编辑模式，不进播放模式）

```
menuScenes=[Ch0_Prologue,Ch1_FirstDay,Ch2_Scarecrow,Ch3_TinWoodman,Ch4_CowardlyLion,Ch5_PoppyField,,,]  buildScenes=MainMenu,Ch0_Prologue,…,Ch4_CowardlyLion,Ch5_PoppyField
Dorothy/Scarecrow/TinWoodman/Lion/River/Water/RiverWallSouth/RiverWallNorth/DeepWater/RaftTree1-3/ChopRaftTree1/SM_Raft/BoardRaft/GrabTail/RaftRoute/Poppies/Grass/PauseMenu/Boundary/DriveWildcat/YellowBrickRoad 齐全；Environment 有 NavMeshSurface（agentType 7001）+ NavMeshRuntimeBaker
SM_Stork / SM_Wildcat / SM_FieldMouse / SM_MouseQueen / SM_MouseTruck / SM_Whistle 关闭着，原点都在底面（bottom-pivot 0.00–0.01），Ignore Raycast 层；野猫 1 个碰撞体，其余 0
roads=2（40.9 / 51.0 m）raftLogs=6 poppyChunks=12 poppyVerts=86304；木筏 (3.5,-1.55,-2) 盒 3×0.3×2 运动学
地面 layer=1；起点 0.0、南岸 0.0、筏位 -1.9、河床 -2.6、北岸 0.0、登岸 0.0、醒来 0.0、狮子床 0.0、章末 -0.1；水面 -1.7（YBR/OzWater，无碰撞）
多萝西 (1,-0.04,-16) 有 PlayerController 和 Footsteps；稻草人、铁皮人、狮子、托托脚离地 0.00，运动学 + Ignore Raycast，跟随和代理都开着；followers=4
Ch5Director 93 个对象引用，缺 0（只有没画的插画为空）；m_RaftTrees=3 m_ChopTrees=3 m_RaftLogs=6 m_RaftSeats=5 m_RaftRoute=3 m_RaftDrift=3 m_RaftTow=2
互动：ChopRaftTree1-3 按一下 r3.2；BoardRaft r3.6（筏的子物体）；GrabTail r4.5（狮子的子物体，跟着他）；DriveWildcat r4.5
树 281、空气墙 6、灌木 22、缺脚本 0；雾 0.004，太阳 2.00@44°，饱和度 0，对比 18，曝光 0.1（Ch5_Volume）
Ch5 表 zh 119 / en 119，Director + Builder + OzProps5 用到 118 个键，缺 0，多余 1（ch5_hint_road，备用）
编译错误 0（ch5_types.cs 能取到 Ch5Director 和 BuildChapter5），控制台自建场景起无新错误
```

## 截图（编辑模式，临时相机，`D:\GameDev\_eval\ch5_shots.cs`，不进播放模式；为了拍照把关闭的占位临时打开，拍完重新打开场景不保存）

| 文件 | 内容 |
|---|---|
| `01_south_bank_start.png` | 起点：黄砖路出森林到南岸 |
| `02_raft_trees.png` | 做筏的三棵小树 |
| `03_raft_at_the_edge.png` | 水边拼好的木筏 |
| `04_river_from_south_bank.png` | 从南岸看河和对岸的花田、鹳 |
| `05_river_downstream.png` | 顺着河往东看下游 |
| `06_landing_north_bank.png` | 北岸下游的登岸点 |
| `07_poppies_along_the_bank.png` | 沿岸往西走，罂粟渐密 |
| `08_poppy_bed_dense.png` | 花田深处，狮子睡的地方附近 |
| `09_wake_meadow_and_road.png` | 醒来的草地、小推车、北段黄砖路 |
| `10_creature_boxes.png` | 女王、田鼠、野猫、小推车方块 |
| `11_overview_from_south.png` | 从南边 40 m 高俯瞰：森林、河、花田 |
| `12_party_at_start.png` | 起点的多萝西、托托、稻草人、铁皮人、狮子 |
| `look_1_wide` / `look_2_story` / `look_3_close` | 三个固定机位（REFERENCE_SAC C2）：北岸沿河的宽景、南岸看筏和河的剧情机位、花田近景 |
| `reference_vs_graybox.jpg` | 左列参考（`reference_sac_b612.jpg`、site_05、site_06），右列三机位 |

和参考差在哪里（第一轮，灰盒）：光是对的方向——晴朗蓝天、近白硬阳光、饱和的绿、几乎没雾（B16），草密、花田鲜红、河水有流动的波纹和岸边泡沫。差的是：罂粟是红方块加绿棒，没有花瓣和花心，远看像一片红点；河岸是直的、两侧坡是光的（没有石头、沙、芦苇），对岸的树只有一排；Sac 的画面有大圆石和蕨类、土路、层次更多的近景。鹳、野猫、田鼠都是方块。等 ART-170 总览图到了再按它调色、补岸边细节和花的造型（Tripo 一株罂粟母型 + 实例化）。

## 之后

- 田鼠女王和田鼠（ART-171）、野猫（ART-172）、鹳（ART-173）换 Tripo；木筏、撑杆、小推车、哨子走 Tripo H3.1；狮子 / 铁皮人 / 稻草人跟第二到四章一起换。
- 插画页 N5_Intro、N5_End1-2 和章名字图 `ch_title_5` 还没下单；声音（水声、落水、翅膀、吱吱、哨子）还没有。
- 试玩由用户做，重点看：三棵树的砍倒和木筏拼出；上筏后镜头是否跟得顺、五人是否都在筏上；河中央稻草人留在杆上、筏子漂走；按 F 抓尾巴、狮子拖筏、登岸后所有人都在北岸能走；往西走时鹳飞来放下稻草人；花田里画面变暗变红、脚步变慢、托托倒下、多萝西倒下后醒在草地；野猫被赶走；四十只田鼠拉车进花田再拉回来、狮子上车下车；最后沿路往北到"第五章 · 完"、回地图。
