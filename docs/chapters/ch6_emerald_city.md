# 第六章 · 翡翠城 / Chapter Six · The Emerald City

> 原著：L. Frank Baum, *The Wonderful Wizard of Oz* (1900)。城墙、铃铛、守门人、绿眼镜是第十章 "The Guardian of the Gates"；绿大理石街道、绿胡子士兵、女仆、客房、四次觐见（大头、美丽的夫人、可怕的野兽、火球）是第十一章 "The Wonderful Emerald City of Oz"；"只能去温基人的国土"和守门人指路是第十二章 "The Search for the Wicked Witch" 的开头。公有领域（Project Gutenberg #55）。英文标 **原著** 的句子直接引用原文（个别处删节、合并）；中文全部是我们自己的翻译，不用任何已出版译本。1939 年电影的任何东西都不用（没有"Horse of a Different Color"、没有装饰艺术塔楼、没有马拉车、没有"美容院"段落；城市景观按 `docs/EMERALD_CITY_ASSETS.md` 第一节的原著描述）。
>
> 字符串表：`Assets/_Project/Localization/Source/Ch6.tsv`（键名前缀 `ch6_`，145 条）。流程：`Scripts/Narrative/Ch6Director.cs`。场景：`Scripts/Editor/Ch6Builder.cs`（城市、建筑、人物占位和地面 `OzProps6.cs`）→ `YBR/Build/Chapter 6 (The Emerald City)` → `Scenes/Ch6_EmeraldCity.unity`。PRD 第 5 节有步骤表。

> **2026-11-05 改编变更（总指挥 N-109）：** 绿眼镜取消，改成穿过门房尽头的绿幕，第十章的眼镜情节不再用；下面提到眼镜的旧说明以 `Ch6.tsv` 和 `Ch6Director.cs` 为准。奥兹的门常关，所有人都是先进门、门关，出来时门先开（N-113、N-117）。

## 一句话

黄砖路在一道高大的绿墙前到了头。按铃，守门人开门：人人必须戴上绿眼镜，托托也不例外，钥匙一锁，世界从此泛着淡淡的绿。穿过城门是绿大理石的大街：绿房子、绿衣服的人、绿糖果店、卖绿柠檬水的小车；孩子一看见狮子就躲到妈妈身后。宫殿门口的绿胡子士兵进去通报：奥兹愿意见他们，但一天只见一个人。女仆带多萝西去了世界上最可爱的小房间。第二天早上，她一个人走进圆圆的觐见室，宝座上是一个没有身体的巨大的头："杀死西方的恶女巫，再来见我。"接下来三个早晨，稻草人见到美丽的夫人，铁皮人见到可怕的野兽，狮子见到一团火球，答案全都一样。四个人商量：只能去西边。守门人打开眼镜的锁，告诉他们没有路——朝着太阳落下的方向走。**他每次都是另一副样子，可要的都是同一件事。**第六章 · 完。

## 改编说明

- **城门只有一道**（原著和资产清单都是一道门）。任务书写的"出西门"改成：回到同一道城门，守门人开锁、指路，出门后往西走到章末点。守门人指路的对话按原著第十二章。
- **其他三人的觐见不抢镜头**。用户规则是镜头永远不从玩家手里拿走，所以稻草人、铁皮人、狮子各自走进觐见室时，玩家看到的是一页"绘本页"：觐见室里的布景（美丽的夫人 / 可怕的野兽 / 火球换上去）由觐见室自己的一台关闭的相机（`TableauCamera`）在那一刻渲染成贴图，放在旁白页的插图位；文字是原著的对话。玩家的相机一直留在她身上，等候时她可以在大厅和客房里走动。
- **奥兹"眼睛会转、嘴会动"**：大头的两只眼睛在 `Update` 里慢慢转向多萝西，说话时下颌方块一张一合（`OzTalk`）。
- **居民躲狮子**：原著"孩子们都跑开躲到妈妈身后"扩展成所有居民：狮子走到 6 m 内，居民退开到离家 4 m 为止，狮子走远再慢慢回到原位（`CitizensShyOfTheLion`）。
- **眼镜**：原著是"两条金带绕到脑后、小钥匙锁住"。游戏里按 F 开箱，守门人依次给五个人（含托托）戴上，画面在 2 秒内变成淡绿（`colorFilter` 0.84/1/0.86，饱和 +12，不是全绿），离城开锁时退回。
- **夜晚**用黑场加一句旁白代替，四个早晨各一次。原著里四人各有一间房；游戏只建了多萝西的客房，三个伙伴在大厅等。
- 第十二章的"你们四个一起走"的结尾旁白是我们的主题句，不是原著。士兵的"我没见过他，是隔着屏风说的"也按原著（屏风 `EC_Screen` 已放在宝座旁，第八章揭穿时用）。

## 结构

标题卡（`ch6_card_blurb`）→ 开场旁白两页 → 可玩 → 结尾旁白两页 → "第六章 · 完" → 回地图（`GameSettings.CompleteChapter(6)`，第七章入口解锁，仍"敬请期待"）。

| 步 | 玩家做什么 | 镜头与规则 |
|---|---|---|
| 6-0 | 标题卡、开场旁白 | 黑场；旁白页按空格翻 |
| 6-1 | 沿黄砖路走到城墙前，**按 F** 按铃；大门打开，守门人谈话（原著第十章） | 自由走，台词 `Musing`；谈话时站住 |
| 6-2 | 进门房，**按 F** 从眼镜箱取眼镜；守门人给五个人戴上、锁好；画面变淡绿；里门打开 | 站住看 |
| 6-3 | 沿大街自由逛到宫殿广场（糖果店、柠檬水车、居民躲狮子），几处 `Musing` | 自由走，目标标记在宫殿门 |
| 6-4 | 士兵接待，进去通报，回来说"一天只见一个"；女仆带路，**跟着她**到客房；夜晚 | 跟女仆走时自由；谈话站住 |
| 6-5 | 第二天早上女仆来叫：**自己走**穿过大厅、走廊到觐见室，走到宝座前；大头对话（原著第十一章）；**自己走**回大厅 | 镜头始终是玩家的；伙伴在大厅等 |
| 6-6 | 三个早晨：稻草人 / 铁皮人 / 狮子各自走去觐见室，玩家看两页"绘本页"（布景贴图 + 原著对话），他们回来汇报；等候时可在大厅、客房走动 | 旁白页期间不动，其余自由 |
| 6-7 | 四人商量；回城门**按 F** 请守门人开锁（画面退回原色）；守门人指路；出门往西到章末点 | 自由走，目标标记 |

## 剧本

格式：`键 ｜ 说话人 ｜ 出处`。完整文本以 `Ch6.tsv` 为准。

### 6-0 标题与开场

- `ch6_title`、`ch6_card_blurb`（我们写的）
- `ch6_intro_1`、`ch6_intro_2` ｜ 旁白 ｜ **原著（X，改写合并）** the green glow became brighter… a great wall… high and thick and of a bright green colour… a bell beside the gate

### 6-1 城墙与守门人

- `ch6_dor_001`、`ch6_sc_001`、`ch6_lion_001` ｜ 我们加的（Musing）；`ch6_narr_wall` ｜ **原著（X）**
- `ch6_narr_bell` ｜ **原著（X）** a silvery tinkle… a high arched room, the walls of which glistened with countless emeralds
- `ch6_guard_001` … `ch6_guard_004`、`ch6_dor_002`、`ch6_sc_002`、`ch6_dor_003` ｜ **原著（X）** What do you wish in the Emerald City? / We came here to see the Great Oz. / It has been many years since anyone asked me to see Oz… / But it is not a foolish errand… / So he is… you must put on the spectacles. / Why? / Because if you did not wear spectacles the brightness and glory of the Emerald City would blind you…

### 6-2 绿眼镜

- `ch6_narr_spectacles` ｜ **原著（X）** a big box… filled with spectacles of every size and shape… even Toto… two golden bands… locked together by a little key
- `ch6_guard_005`、`ch6_dor_004`、`ch6_guard_006`、`ch6_guard_007` ｜ 我们加的；`ch6_narr_locked` ｜ **原著（X）** put on his own glasses… a big golden key from a peg on the wall… opened another gate

### 6-3 大街

- `ch6_narr_street` ｜ **原著（XI，删节）** beautiful houses all built of green marble… rows of emeralds… green glass… even the sky and the sun were green… green clothes… greenish skins
- `ch6_dor_005`、`ch6_sc_003`、`ch6_tin_001`、`ch6_lion_002`、`ch6_child_001`、`ch6_dor_006` ｜ 按原著的街景细节改写成台词（green candy and green pop-corn、no horses nor animals、children hid behind their mothers、green lemonade… green pennies）

### 6-4 宫殿

- `ch6_soldier_001` … `ch6_soldier_004`、`ch6_dor_007` … `ch6_dor_009` ｜ **原著（XI）** What do you wish? / Step inside, and I will carry your message to him. / I have never seen him. But I spoke to him as he sat behind his screen… / He says that he will grant you an audience… he will admit but one each day… / That is very kind of Oz.
- `ch6_narr_soldier_goes` ｜ **原著（XI，删节）** a green carpet and lovely green furniture set with emeralds… wipe their feet upon a green mat
- `ch6_maid_001` … `ch6_maid_004`、`ch6_dor_010`、`ch6_dor_011`、`ch6_narr_night` ｜ **原著（XI）** Follow me and I will show you your room. / Make yourself perfectly at home, and if you wish for anything ring the bell. / Oz will send for you tomorrow morning. ／ 夜晚一段按原著各人的过夜方式合并

### 6-5 大头（原著第十一章，逐句）

- `ch6_narr_morning`、`ch6_narr_throne_room` ｜ **原著（XI）** a big, round room with a high arched roof… a big throne of green marble
- `ch6_oz_001` … `ch6_oz_010`、`ch6_dor_012` … `ch6_dor_020` ｜ **原著（XI）** I am Oz, the Great and Terrible. Who are you, and why do you seek me? / I am Dorothy, the Small and Meek… / Where did you get the silver shoes? … / Kill the Wicked Witch of the West. / But I cannot! … / Now go, and do not ask to see me again until you have done your task.
- `ch6_narr_dismissed`、`ch6_dor_021` ｜ **原著（XI）** There is no hope for me…；`ch6_sc_004`、`ch6_tin_002`、`ch6_lion_003` 我们加的

### 6-6 另外三次觐见（绘本页）

- `ch6_narr_next_day`（我们加的，每天一句）
- `ch6_sc_005`、`ch6_narr_lady_1`、`ch6_narr_lady_2`、`ch6_sc_006`、`ch6_dor_022`、`ch6_sc_007` ｜ **原著（XI）** a most lovely Lady… green silk gauze… wings… / I am only a Scarecrow, stuffed with straw… / I never grant favors without some return… / I'm afraid we're in for it.
- `ch6_tin_003`、`ch6_narr_beast_1`、`ch6_narr_beast_2`、`ch6_tin_004`、`ch6_sc_008`、`ch6_tin_005` ｜ **原著（XI）** a most terrible Beast… five eyes… five long arms… / I am a Woodman, and made of tin… / Help Dorothy to kill the Wicked Witch of the West…
- `ch6_lion_004`、`ch6_narr_fire_1`、`ch6_narr_fire_2`、`ch6_lion_005`、`ch6_dor_023`、`ch6_lion_006` ｜ **原著（XI）** a Ball of Fire… singed his whiskers… / I am a Cowardly Lion, afraid of everything… / Bring me proof that the Wicked Witch is dead… / What shall we do now?

### 6-7 往西

- `ch6_dor_024` … `ch6_dor_027`、`ch6_lion_007` … `ch6_lion_009`、`ch6_sc_009`、`ch6_sc_010`、`ch6_tin_006`、`ch6_tin_007` ｜ **原著（XII）** There is only one thing we can do… go to the land of the Winkies… / Then I shall never have courage. / And I shall never have brains. / And I shall never have a heart. / And I shall never see Aunt Em and Uncle Henry. / I suppose we must try it… / I will go with you; but I'm too much of a coward to kill the Witch. / … I am such a fool. / I haven't the heart to harm even a Witch…
- `ch6_dor_028`、`ch6_guard_008`、`ch6_narr_unlocked` ｜ 我们加的（原著只说 "unlocked their spectacles"）
- `ch6_dor_029` … `ch6_dor_031`、`ch6_guard_009` … `ch6_guard_012` ｜ **原著（XII）** Which road leads to the Wicked Witch of the West? / There is no road. No one ever wishes to go that way. / … Keep to the West, where the sun sets, and you cannot fail to find her.
- `ch6_sc_011`、`ch6_dor_032`、`ch6_end_1`、`ch6_end_2`（我们加的，主题）、`ch6_end_card`

### 目标、提示、按键

见 `Ch6.tsv` 的 `ch6_obj_*`、`ch6_hint_*`、`ch6_prompt_*`。互动键永远是 **F**，本章三处按一下：按铃、取眼镜、请守门人开锁。

## 场景布局（灰盒，Ch6Builder / OzProps6）

坐标 (x, z)。地面 `Ch6Ground`（x -60…60，z -70…130，24321 顶点）：z ≥ -2 全平（高度 0），往南 2…18 m 内从平地渐变到 OzLand 的小丘。城内铺一层绿大理石地板（`CityFloor` 88×120，顶面 0.10），大街、广场、门房通道、宫殿和觐见室地面再铺一层（顶面 **0.14**，城里所有能走的地方都是这个高度）。

- 黄砖路 (0.5,-66)→(0,-3.2)，起点 (0,-34)：多萝西、托托、稻草人（提篮子）、铁皮人、狮子（本章五人从头到尾一起）。
- **城墙**：x = ±44，z = 0 和 120；`EC_WallSegment` 10×8×2 共 41 段，`EC_WallTower` 5 径×12 高四角；`EC_CityGate` 在 (0,0)：两根 2×9 的柱子、4×3 的门楣、门洞 4 宽 6 高，两扇门叶 1.96×6×0.3 以 x=±2 为轴向内开 105°；`EC_GateBell` 挂在东柱前 (2.6,-1.4)，按铃点 `RingBell` (2,1.2,-2.2) r3.5。
- **门房** `EC_GateRoom` 中心 (0,4.75)，内空 6×6×7：南面接门洞，北面 3 m 门（两扇 1.5×4 门叶向内开）；桌子 (-2.1,4.9)，`EC_SpectacleChest` 1.2×0.7×0.8 开盖在 (2.1,4.9)，`OpenChest` (1.4,0.94,4.9) r3.2；5 副 `EC_Spectacles`（托托的 0.6 倍）起初关闭，戴上时挂到各人头部挂点（多萝西、铁皮人用 Humanoid 头骨 `BoneMount`，托托用嘴点上方，稻草人、狮子用方块头）；守门人 `EC_GateGuardian` 站 (0,3.2)，开门时在 (0,0.9)；`AskGuardian` (0,1.1,2.2) r3.5。
- **大街** x ±5，z 10…52：`EC_Archway` 6×1×7 在 z=10.5；西侧（面朝 +X）`EC_House_A` z15、`EC_Shop_Sweets` z22.5、`EC_House_B` z30、`EC_House_C` z38.5、`EC_House_A` z47；东侧（面朝 -X）`EC_House_C` z14、`EC_House_A` z22.5、`EC_Shop_Clothes` z30.5、`EC_House_B` z38、`EC_House_A` z47；`EC_StreetLamp` ×8（x ±4.5，z 14/26/38/50）、`EC_Bench` ×3、`EC_PlanterTree` ×6、`EC_Fountain_Street` (0,30) 3 径；`EC_LemonadeCart` (3.4,40) + `EC_LemonadeSeller` (4.4,40) + `EC_Child` (2.2,40.4)；`EC_Handcart` (-3.8,47)；居民 `EC_Citizen_M`/`_F` 各 4，散在街上和广场。街两侧 x=±5.6 和广场 x=±21.7、z=52（街外）、z=72（宫殿外）有看不见的空气墙，玩家只在街和广场活动；城里其余空地按 12 m 网格放 30 栋 A/B/C 背景房（无门），只作天际线。
- **广场** x ±22，z 52…72：`EC_CourtyardFountain` (0,62) 6 径×4；两侧各一栋 B（z58）和 A（z67）面朝广场。
- **宫殿** `EC_PalaceFacade` 中心 (0,82)，40×20×25 的空壳：正面 5×7 门洞（`EC_PalaceGate` 两扇 2.5×7 门叶）、柱廊 8 根、檐部、台阶、顶上 14 径翡翠穹顶；`EC_Soldier`（绿胡子、长枪）站 (2.6,68.4)；`EC_PalaceHall` 内空 20×12×10（x ±10，z 72.3…91.7）：绿地毯、4 根柱、`EC_Doormat` (0,73.2)、两张长凳；西墙 z 76…78 开门通 **`EC_GuestRoom`**（中心 (-14.5,77)，内空 7×6×4：`EC_GreenBed` (-16,78.9)、`EC_PerfumeFountain` (-12.7,75.4)、`EC_Wardrobe` (-17.1,75.2) 挂绿缎裙、西墙一扇 2×2 绿玻璃窗）；大厅北墙中间 4 m 开口接走廊（x ±2，z 91.7…93）。
- **觐见室** `EC_ThroneRoom` 中心 (0,105)，24 径×18 高：24 块 3.3×18×0.5 墙板围成圆，正南一块空出做门，每块墙三排翡翠；天花板圆盘、顶上 8 径翡翠球；`EC_Throne` 2×2×3.5 在 (0,113) 的台座上，面朝门；`EC_Screen` 3×0.1×2.5 在 (5,112)；`OZ_GreatHead`（2.4×3×2.2 方块头 + 眼睛 + 下颌 + 身后 4.6 径发光球 + 点光）悬在宝座上方 3.2 m；`OZ_LovelyLady` 1.8（人形 + 翅膀 + 王冠）、`OZ_TerribleBeast` 2.5 高 3 长（五眼五臂五腿）、`OZ_BallOfFire` 1.5 径（发光 + 橙色点光，悬 4.6 m）都在宝座前，起初关闭；`TableauCamera` 在 (0,2.94,96) 看向宝座，关闭。
- 宫殿里的点：`HallSpot` (-3,79)，伙伴等候点 (3,77)/(5,80.5)/(-2,83)，`RoomDoor` (-9,77)，`RoomSpot` (-14,77)，`ThroneDoor` (0,93)，`ThroneStand` (0,108.5)，`MaidPost` (3,83)。
- 章末点 `ChapterEnd` (-26,-9)，城门外往西。
- 城外：77 棵 Quaternius 树（离路 3.2 m、离城门 12 m 内没有）、18 丛灌木、40 株蕨、GrassField 草（只在 z<-3）。积云 `OzClouds`。
- 光照照第一章 `OzLight/OzPost`（REFERENCE_SAC B16）：太阳 2.0、44°，雾 0.004，对比 18，曝光 0.1；室内各一盏绿白点光（门房、大厅、走廊、客房、觐见室两盏；奥兹的头和火球自带一盏），共 10 盏。戴眼镜后 Director 把 `colorFilter` 推到 (0.84, 1, 0.86)、饱和 +12；开锁后退回。

### 占位（名字 = `docs/EMERALD_CITY_ASSETS.md` 的资产名，尺寸照表，原点地面中心，门朝 +Z，`EmeraldStone` / `EmeraldGlass`）

本章用到的清单项：A 节 EC_CityGate、EC_WallSegment、EC_WallTower、EC_GateRoom、EC_SpectacleChest、EC_Spectacles、EC_GateBell；B 节 EC_House_A/B/C、EC_Shop_Sweets、EC_Shop_Clothes、EC_LemonadeCart、EC_Handcart、EC_StreetLamp、EC_Fountain_Street、EC_Bench、EC_PlanterTree、EC_Archway（EC_PavingTile 用地板贴色代替）；C 节 EC_PalaceFacade、EC_PalaceGate（门叶是 Facade 的子物体 `PalaceLeaf_Left/Right`）、EC_PalaceHall、EC_ThroneRoom、EC_Throne、EC_Screen、EC_GuestRoom、EC_GreenBed、EC_PerfumeFountain、EC_Wardrobe、EC_CourtyardFountain、EC_Doormat；D 节 OZ_GreatHead、OZ_LovelyLady、OZ_TerribleBeast、OZ_BallOfFire；E 节 EC_GateGuardian、EC_Soldier、EC_Maid、EC_Citizen_M/_F、EC_Child、EC_LemonadeSeller。清单外没有新增资产（桌子、长凳、枪是占位的子部件，不另立名字）。Tripo 模型回来时只换 `MeshFilter/MeshRenderer`，碰撞体按表重算。

### 碰撞体

- 实心（Default 层烘进 NavMesh，建筑在镜头碰撞层 1）：地面（网格碰撞体）、四边和城外空气墙、城内所有空气墙、城墙段、角塔（胶囊）、城门柱和门楣、门房墙顶、拱门、所有房屋和店面（盒）、街灯柱（胶囊）、长凳、花盆、两座喷泉和客房小喷泉（胶囊）、柠檬水车、小推车、眼镜箱、桌子、宫殿外壳和柱廊、台阶、大厅墙顶柱、走廊、客房墙顶、床、衣柜、觐见室 23 块墙板和门楣、天花板、台座、宝座、屏风。
- 实心但在 Ignore Raycast 层（动态，不烘进 NavMesh）：三对门叶（城门、里门、宫殿门，开着关着都挡人）、守门人 / 士兵 / 女仆 / 8 个居民 / 孩子 / 卖柠檬水的（运动学胶囊）、稻草人 / 铁皮人 / 狮子 / 托托（运动学胶囊）、可怕的野兽（盒，只在布景里出现）。
- 不实心：眼镜、铃铛和拉绳、擦鞋垫、地毯、翡翠装饰、窗玻璃、喷泉水面、灯罩、大头、美丽的夫人、火球、草、蕨、云、相机触发区（门房、大厅、客房、走廊各一个 `CameraRadiusZone`）。

## 之后要换的东西

- 清单 A–E 的 Tripo 模型（ART-151~168 参考图已下单）原路径替换；觐见布景参考 ART-183。
- 插画页 N6_Intro、N6_End1-2；章名字图 `ch_title_6`；章节卡 ART-180 已到（`SourceArt/concept/ART-180_card_ch6_v2.png`，由美术流水线接入 `m_CardPaintings`）。
- 声音：铃铛、城门开合、钥匙锁、街市人声、奥兹的声音（现在用 UI-01 / SFX-24 顶替）。
- 居民、守门人、士兵、女仆现在是方块，没有走路动画；Tripo 人物到了走 StoryFigure/HumanoidAnimator 管线。
- 四次觐见里奥兹的声音、大头的光效（现在是发光球 + 点光）。
