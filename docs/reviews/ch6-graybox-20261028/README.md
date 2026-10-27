# 第六章「翡翠城」灰盒（2026-10-28 早）

从地图进入、能从头玩到尾的灰盒，结构和第五章相同：标题卡（含一句简介 `ch6_card_blurb`）→ 开场旁白两页 → 可玩 → 结尾旁白两页 → 「第六章 · 完」→ 回地图（`GameSettings.CompleteChapter(6)`，第七章仍是"敬请期待"）。剧本见 `docs/chapters/ch6_emerald_city.md`（原著第十、十一章和第十二章开头）；PRD 第 5 节有步骤表。

## 生成入口

- 场景：`YBR/Build/Chapter 6 (The Emerald City)`（`Scripts/Editor/Ch6Builder.cs`，`Ch0GrayboxBuilder` 的 partial；城市、建筑、人物占位和地面在 `Scripts/Editor/OzProps6.cs`；复用第一章的砖路、多萝西、托托、镜头、HUD、暂停菜单和 `OzLight/OzPost`，第四章的狮子和铁皮人（Tripo 铁皮人经 `OzProps.TinWoodmanModel`）、OzProps 的走路版稻草人和篮子；OzLand / RoadPath / GrassField / CharacterArt / CompanionFollower / OzClouds / 第 0–5 章的文件只调用没改）。
- 文字：`Localization/Source/Ch6.tsv`（145 条，键前缀 `ch6_`），`YBR/Setup/3. Import Localization Tables`。
- 地图：`MenuBuilder.k_ChapterScenes[6] = "Ch6_EmeraldCity"`，已重建 `YBR/Build/Main Menu`（前提是存档里第五章已通关或开发者模式；第七章仍锁定）。
- 流程：`Scripts/Narrative/Ch6Director.cs`。

## 布局

地面 `Ch6Ground`（x -60…60，z -70…130，24321 顶点）：城内及墙前 2 m 全平，往南渐接 OzLand 的小丘。城墙 x ±44、z 0…120，唯一的城门在 (0,0)，门房在门内；大街 x ±5、z 10…52，宫殿广场 x ±22、z 52…72，宫殿 40×20 在 z 72…92，圆形觐见室 24 径在 z 93…117；客房在大厅西侧。城里其余空地是 30 栋背景房（天际线），玩家被看不见的墙留在街和广场上。所有占位的名字、尺寸、坐标和碰撞体见剧本文档。

## 数据检查（`D:\GameDev\_eval\ch6_checks.cs`，编辑模式，不进播放模式）

```
menuScenes=[Ch0_Prologue,…,Ch5_PoppyField,Ch6_EmeraldCity,,]  buildScenes=MainMenu,Ch0…Ch6_EmeraldCity
Dorothy/Scarecrow/TinWoodman/Lion/EmeraldCity/EC_CityGate/EC_GateRoom/EC_SpectacleChest/EC_GateGuardian/EC_Soldier/EC_Maid/EC_PalaceFacade/EC_PalaceHall/EC_GuestRoom/EC_ThroneRoom/EC_Throne/EC_Screen/EC_Archway/EC_LemonadeCart/EC_Child/EC_Shop_Sweets/EC_Shop_Clothes/EC_CourtyardFountain/RingBell/OpenChest/AskGuardian/TableauCamera/Grass/PauseMenu/Boundary/YellowBrickRoad 齐全；Environment 有 NavMeshSurface（agentType 7001）+ NavMeshRuntimeBaker
占位普查（名字 = 资产清单，原点都在底面 bottom-pivot 0.00）：EC_WallSegment ×41 (2.0,8.6,10.0)、EC_WallTower ×4、EC_CityGate (8.0,9.0,2.8) 5 个碰撞体、EC_GateRoom (7.0,7.5,7.0)、EC_SpectacleChest、EC_Spectacles ×5 关闭、EC_House_A ×17 (8.1,9.0,8.0)、EC_House_B ×14 (8,12,8)、EC_House_C ×11 (7,7,7)、EC_Shop_Sweets/Clothes (6.2,6,6)、EC_StreetLamp ×8、EC_Bench ×3、EC_PlanterTree ×6、EC_Fountain_Street (3,2.3,3)、EC_CourtyardFountain (6,4.6,6)、EC_LemonadeCart、EC_Handcart、EC_Archway (6,7,1)、EC_PalaceFacade (40.6,34,24.6) 39 个碰撞体、EC_PalaceHall (20.6,10.3,19.7)、EC_GuestRoom (8.6,4.3,6.6)、EC_GreenBed、EC_PerfumeFountain、EC_Wardrobe、EC_Doormat、EC_ThroneRoom (24.8,26,24.8) 32 个碰撞体、EC_Throne (2,3.5,2)、EC_Screen、OZ_GreatHead/LovelyLady/TerribleBeast/BallOfFire 关闭（野兽 1 个碰撞体，其余 0）、EC_GateGuardian/Soldier/Maid、EC_Citizen_M ×4、EC_Citizen_F ×4、EC_Child、EC_LemonadeSeller（运动学胶囊，Ignore Raycast 层）
射线：墙前 20 m 处向北撞到城墙；大街上向西 5.0 m 撞到 EC_House_A；觐见室门、客房门畅通
多萝西 (0,-0.53,-34) 有 PlayerController 和 Footsteps；稻草人、铁皮人、狮子、托托、守门人、士兵、女仆脚离地 0.00，运动学 + Ignore Raycast；守门人/士兵/女仆有代理（跟随关着，Director 用 MoveTo/Lead）
Ch6Director 81 个对象引用，缺 0（只有没画的插画为空）；m_HallWaits=3 m_GateLeaves=2 m_InnerLeaves=2 m_PalaceLeaves=2 m_Spectacles=5 m_SpectacleMounts=5（多萝西、铁皮人挂在 mixamorig:Head，托托挂嘴点，稻草人、狮子挂方块头）m_Citizens=8
互动：RingBell r3.5 (2,1.2,-2.2)；OpenChest r3.2 (1.4,0.9,4.9)；AskGuardian r3.5 (0,1.1,2.2)，都是按一下
树 77、灯 10、缺脚本 0；雾 0.004，太阳 2.00@44°，饱和度 0，对比 18，曝光 0.1，colorFilter 白（Ch6_Volume）
Ch6 表 zh 145 / en 145，Director + Builder + OzProps6 用到 145 个键，缺 0，多余 0
编译：ch6_types.cs 能取到 Ch6Director 和 BuildChapter6；控制台自建场景起无新错误
```

## 截图（编辑模式，临时相机，`D:\GameDev\_eval\ch6_shots.cs`，不进播放模式；为了拍照把关闭的化身临时打开、城门临时开着，拍完重新打开场景不保存）

| 文件 | 内容 |
|---|---|
| `01_road_to_the_wall.png` | 黄砖路尽头看绿墙和城门 |
| `02_gate_and_bell.png` | 城门、翡翠和铃铛 |
| `03_gate_room.png` | 门房：守门人、桌子、眼镜箱、里门 |
| `04_street_from_the_arch.png` | 从拱门看大街到宫殿 |
| `05_lemonade_cart.png` | 柠檬水车、卖水的、孩子 |
| `06_square_and_palace.png` | 广场喷泉和宫殿正面 |
| `07_palace_hall.png` | 宫殿大厅（地毯、柱子、走廊） |
| `08_guest_room.png` | 客房：绿床、小喷泉、衣柜、窗 |
| `09_throne_room_great_head.png` | 觐见室里的大头 |
| `10_lovely_lady.png` / `11_terrible_beast.png` / `12_ball_of_fire.png` | 另外三副样子（游戏里是绘本页的布景） |
| `13_overview_from_south.png` | 从南边 75 m 高俯瞰整座城 |
| `14_party_at_start.png` | 起点的五人 |
| `look_1_wide` / `look_2_story` / `look_3_close` | 三个固定机位（REFERENCE_SAC C2）：城外看城的宽景、大街的剧情机位、觐见室近景 |
| `reference_vs_graybox.jpg` | 左列参考（`reference_sac_b612.jpg`、site_05、site_06），右列三机位 |

和参考差在哪里（第一轮，灰盒）：城外一格是最接近的——晴朗蓝天、近白硬阳光、密草野花、Quaternius 树、翡翠墙在阳光下有明暗（B16）。差的是：城里全是纯色方块，没有大理石纹、翡翠镶嵌只是方片、窗是平片，房子没有拱门窗和檐口；街上没有人味（居民是方块柱）；觐见室靠两盏点光，墙面平、翡翠不发光、拱顶是平盘；Sac 的画面有层次丰富的近景、材质和大圆石。等 ART-150 总览和 ART-151~168 单体到了，按它们调色、换 Tripo 模型、给翡翠加发光和反射、觐见室加体积光。

## 之后

- 清单 A–E 的 Tripo 模型原路径替换（美术流水线）；觐见布景参考 ART-183。
- 插画页 N6_Intro、N6_End1-2、章名字图 `ch_title_6` 还没下单；章节卡 ART-180 已到，等接入。声音（铃、门、锁、人声、奥兹）还没有。
- 试玩由用户做，重点看：按铃后大门两扇向内开、守门人站在门里；眼镜戴到五个人头上的位置（多萝西、铁皮人是头骨挂点）和画面变淡绿；里门开后伙伴能跟进大街；居民见狮子退开；宫殿门开后士兵走进去再回来；女仆带路、客房的相机拉近是否舒服；第二天自己走到觐见室时大头的眼睛跟着转、说话时嘴动；回大厅后三位伙伴各自走去觐见室、绘本页上的布景图是否画出来（觐见室相机离屏渲染）；最后回城门按 F 开锁、画面退回原色、出门往西到"第六章 · 完"、回地图。
