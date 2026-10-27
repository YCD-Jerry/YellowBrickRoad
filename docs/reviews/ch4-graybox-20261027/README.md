# 第四章「胆小的狮子」灰盒（2026-10-27 夜）

从地图进入、能从头玩到尾的灰盒，结构和第三章相同：标题卡 → 开场旁白两页 → 可玩 → 结尾旁白两页 → 「第四章 · 完」→ 回地图（`GameSettings.CompleteChapter(4)`，第五章仍是"敬请期待"）。剧本见 `docs/chapters/ch4_cowardly_lion.md`（原著第六、七章）；PRD 第 5 节有步骤表。

## 生成入口

- 场景：`YBR/Build/Chapter 4 (The Cowardly Lion)`（`Scripts/Editor/Ch4Builder.cs`，`Ch0GrayboxBuilder` 的 partial；新道具、地面和森林在 `Scripts/Editor/OzProps4.cs`；复用第一章的砖路、多萝西、托托、镜头、HUD、暂停菜单，第三章的 `ForestLight/ForestPost/Metal/BuildEmeraldGlint` 和 OzProps 的走路版稻草人、篮子；OzLand / RoadPath / GrassField / CharacterArt / CompanionFollower / 第 0–3 章的文件只调用没改）。
- 文字：`Localization/Source/Ch4.tsv`（136 条，键前缀 `ch4_`），`YBR/Setup/3. Import Localization Tables`。
- 地图：`MenuBuilder.k_ChapterScenes[4] = "Ch4_CowardlyLion"`，已重建 `YBR/Build/Main Menu`（前提是存档里第三章已通关或开发者模式；第五章仍锁定）。
- 流程：`Scripts/Narrative/Ch4Director.cs`。

## 布局

地形仍是 `OzLand`，但第四章的地面网格是自己生成的 `Ch4Ground`：在 `OzLand.GroundHeight` 上挖出两道**真缺口**（第一道中心 z=-10、宽 7 m、深 7 m；第二道中心 z=18、宽 10 m、深 8 m，整条横贯 140 m 的地面，沟底各 70 块尖石），北端 z>44 下沉成河床（-2.6 m，水面 -1.7 m），河对岸 z≥60 是一块平的远景草地加黄砖路和 26 棵树（不实心）。黄砖路分三段（南段 41 m、中段 12 m、北段 14 m，每段在沟岸和河岸前几米就停住，不悬在沟上），砖上 114 根枯枝；狮子藏在 (-7,-31) 的树后；搭桥的大树在第二道沟南岸 (3.2, 12.2)，16 m 高；两只卡利达关闭着藏在 (-6.5,3) 和 (7,5.5)；森林出口 (0.5, 41.5)；翡翠城远景 z=230。481 棵 Quaternius 大树（比第三章更密更大，间距 4 m），6 道阳光柱，雾 0.0085，太阳 1.75，曝光 -0.05（第三章的 ForestLight/ForestPost 再压暗一点，B16 的硬阳光和清楚的近景不变）。

## 碰撞体

- 实心：狮子（胶囊沿身长 r0.55 h2.6，运动学刚体）、铁皮人（胶囊 r0.32 h1.8，运动学刚体）、稻草人（胶囊 r0.3 h1.7，运动学刚体）、两只卡利达（胶囊沿身长 r0.5 h2.4，运动学刚体，没有代理，由 Director 移动）、搭桥的大树（站着时树干胶囊 16.2 m；倒下后换成桥面：一块走道、两端斜坡、两侧隐形栏杆，共 5 个碰撞体，倒下前整体关闭）、两道沟两岸的空气墙（6 段 + 第二道沟桥位的 2 块"门"，树倒下时门关掉、树落沟时门再打开）、河岸和地面三边的空气墙、树干（胶囊）、灌木、石头。
- 不实心：枯枝、枯叶、沟底尖石、河水、对岸远景、草、蕨、花、阳光柱、翡翠城远景。
- 动态物体（四个伙伴、卡利达、大树、桥面）在 Ignore Raycast 层或开始时关闭，NavMesh（狗的代理类型 7001，运行时烘焙）不绕它们烘；地面在镜头碰撞层。狮子的 NavMeshAgent 和 CompanionFollower 开始时关闭，加入后打开；跳沟时骑手和狮子的代理关掉、落地后 Warp 到对岸；过桥时伙伴的代理关掉、由 Director 直线走过桥面、到对岸再 Warp。
- 多萝西骑狮子：`PlayerController` 和 `CharacterController` 暂时关闭，挂到狮背的 Saddle 点上一起飞，落地 `Teleport` 回地面；镜头目标是她的子物体，所以镜头跟着飞，`CameraLookDriver` 一直开着，鼠标随时能转。

## 数据检查（`D:\GameDev\_eval\ch4_checks.cs`，编辑模式）

```
menuScenes=[Ch0_Prologue,Ch1_FirstDay,Ch2_Scarecrow,Ch3_TinWoodman,Ch4_CowardlyLion,,,,]  buildScenes=MainMenu,Ch0_Prologue,Ch1_FirstDay,Ch2_Scarecrow,Ch3_TinWoodman,Ch4_CowardlyLion
Dorothy/Scarecrow/TinWoodman/Lion/Gulf1/Gulf2/BridgeTree/ChopTree/ChopRoot/SlapLion/RideScarecrow/RideDorothy/CallLion/EmeraldCityFar/River/Water/FarBank/YellowBrickRoad/DeadBranches/Grass/PauseMenu/SunShafts/Boundary 齐全；Environment 有 NavMeshSurface（agentType 7001）+ NavMeshRuntimeBaker
Kalidah1/2 关闭、有胶囊；roads=3（41.0 / 12.2 / 13.8 m）；gates=2 bankWalls=6 gulfRocks=140 deckActive=False deckColliders=5 deadBranches=114
地面 layer=1，35391 顶点；第一道沟 岸 -0.1 / 底 -7.0；第二道沟 岸 0.0 / 底 -8.0 / 对岸 -0.9；河床 -2.6；起点 0.0
多萝西 (1,0.03,-52) 有 PlayerController 和 Footsteps；稻草人、铁皮人、狮子、托托脚离地 0.00，都是运动学 + Ignore Raycast；稻草人、铁皮人跟随开着，狮子关着（agent 关着）；followers=4
大树 (3.2,0,12.2) 胶囊 16.2，顶 17.4 m，运动学
Ch4Director 71 个对象引用，缺 0（只有没画的插画为空）；m_Gates=2 m_Kalidahs=2 m_Glint=12
互动：SlapLion 按一下 r3；RideScarecrow / RideDorothy 按一下 r3.6（狮子的子物体，跟着他走）；CallLion 按一下 r3.6（北岸）；ChopTree 按一下 r3.2；ChopRoot 按一下 r2.6（北岸）
树 481、阳光柱 6、空气墙 10、灌木 40、缺脚本 0
雾 0.0085，太阳 1.75，饱和度 0，曝光 -0.05（Ch4_Volume）
Ch4 表 zh 136 / en 136，Director + Builder + OzProps4 用到 136 个键，缺 0，多余 0
编译错误 0（ch4_types.cs 能取到 Ch4Director 和 BuildChapter4）
```

## 截图（编辑模式，临时相机，`D:\GameDev\_eval\ch4_shots.cs`，不进播放模式）

| 文件 | 内容 |
|---|---|
| `01_start_dead_branches.png` | 起点：落满枯枝的黄砖路进黑森林 |
| `02_lion_in_the_trees.png` | 从路上看向狮子藏身的树后 |
| `03_lion_closeup.png` | 狮子替身：身体、鬃毛、头三个方块 |
| `04_first_gulf_from_road.png` | 从路上看第一道深沟：路断了，对岸的路接着 |
| `05_first_gulf_from_side.png` | 从侧面看第一道沟：真缺口，沟底尖石 |
| `06_kalidah_woods.png` | 沟对岸更阴森的树林 |
| `07_second_gulf_and_tree.png` | 第二道沟和南岸的大树 |
| `08_bridge_tree_closeup.png` | 大树近看：树根、砍口、树冠分在两侧 |
| `09_forest_exit_and_river.png` | 森林出口，前面是河 |
| `10_river_and_glint.png` | 河、对岸田野和路、地平线上的翡翠城 |
| `11_overview_from_south.png` | 俯瞰整片森林、两道沟和河 |
| `12_party_at_start.png` | 起点的多萝西、稻草人、铁皮人方块 |
| `look_1_wide` / `look_2_story` / `look_3_close` | 三个固定机位（REFERENCE_SAC C2）：路进黑森林、沟边的剧情机位、路边草和枯枝近景 |
| `reference_vs_graybox.jpg` | 左列参考（`reference_sac_b612.jpg`），右列三机位 |

和参考差在哪里（第一轮，灰盒）：森林确实暗而清楚，光斑和硬阴影在；但树种仍只有 Quaternius 的几种，枯枝是深色圆柱、没有枯叶的层次，沟壁是光秃的草地色、缺岩石质感，大树是光圆柱加几团球。等 ART-142 总览图到了再按它调色、补沟壁岩石和树种。

## 用户第一轮试玩反馈（2026-10-28 凌晨，已改）

- 多萝西骑在狮背上时还在走路：骑乘期间关掉她的 `HumanoidAnimator`，Speed 归零，落地再打开。
- 伙伴们堵住树桥入口：树倒后托托、稻草人、铁皮人、狮子退到桥南 4–12 m 的路上等，玩家过桥后才由 Director 走过去。
- 砖路悬在沟上：三段路各在沟岸前约 4 m、河岸前约 3.5 m 停住（砖路模块会比折线末端再伸出一截）。

## 之后

- 狮子换 Tripo 模型（ART-140 已下单），卡利达换 ART-141，铁皮人换第三章的 ART-134。
- 插画页 N4_Intro、N4_End1-2 和章名字图 `ch_title_4` 还没下单；声音（狮吼、卡利达低吼、树倒、落沟）还没有，现在吼声、低吼用字幕，落地和砍树用 SFX-23、SFX-25。
- 试玩由用户做，重点看：狮子跳出来打翻稻草人和铁皮人、按 F 拍鼻子；三次跳沟（尤其第二次玩家骑在狮背上镜头是否跟得顺、落地后能不能走）；狮子跳回去时伙伴会不会卡在岸边；砍树、树倒、走过树桥（桥上两侧有隐形栏杆）；卡利达追上桥、砍树根、树落沟后伙伴都在北岸；出森林到河边、回地图。
