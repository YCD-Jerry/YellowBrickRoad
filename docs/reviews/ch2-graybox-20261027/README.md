# 第二章「稻草人」灰盒（2026-10-27）

从地图进入、能从头玩到尾的灰盒，结构和第一章相同：标题卡 → 开场旁白两页 → 可玩 → 结尾旁白三页 → 「第二章 · 完」→ 回地图（`GameSettings.CompleteChapter(2)`，第三章仍是"敬请期待"）。剧本见 `docs/chapters/ch2_scarecrow.md`。

## 生成入口

- 场景：`YBR/Build/Chapter 2 (The Scarecrow)`（`Scripts/Editor/Ch2Builder.cs`，是 `Ch0GrayboxBuilder` 的 partial，复用第一章的地面、砖路、小溪、小屋、多萝西、托托、镜头、HUD 和暂停菜单；OzLand / RoadPath / GrassField / CharacterArt 只调用没改）。
- 文字：`Localization/Source/Ch2.tsv`（62 条，键前缀 `ch2_`），`YBR/Setup/3. Import Localization Tables`。
- 地图：`MenuBuilder.k_ChapterScenes[2] = "Ch2_Scarecrow"`，重建 `YBR/Build/Main Menu` 后第二章可进入（前提是存档里第一章已通关；第三章仍锁定）。
- 流程：`Scripts/Narrative/Ch2Director.cs`。

## 布局

地形仍是 `OzLand`（原点附近平、东边有小溪河道），所以小溪照样流过，黄砖路在它西边平行北上。黄砖路从 (2,-46) 到岔路口 (0,14)；对的那条（Blender 黄砖模块）向北到森林边 (3,47)，错的那条是褪色的旧路带子加散砖，向西北到一个篱笆围住的农家院 (-20,46)。玉米地在路西 x∈[-14,-3]、z∈[-6,8]，稻草人在 (-8,1) 的杆子上面朝路，三只乌鸦停在旁边的玉米上。路边：井 (3.2,-36)、干草堆 (-5.5,-24)、鞠躬的芒奇金人 (4.2,-13.5)、两座圆顶小屋 (8,-10)、(-24,22)。北边 z 44–48 两排大树是森林边缘，只在路进去的地方留口。

## 碰撞体

- 实心：稻草人（胶囊 r0.3 h1.7，运动学刚体，Ignore Raycast 层）、杆子和横杆、所有蓝篱笆（整段一个 BoxCollider）、倒下的路标杆和桩、井圈、干草堆（球）、农家院的门、树干（胶囊）、灌木、石头、小屋（Blender 模型自带胶囊）、鞠躬的芒奇金人（StoryFigure 胶囊）。
- 不实心：玉米秆、叶和穗，散砖，旧路带子，乌鸦，草和花，水，篮子，路标的两块牌子。
- 动态物体（稻草人、乌鸦、芒奇金人）在 Ignore Raycast 层，NavMesh（狗的代理类型，运行时烘焙）不绕它们烘。稻草人的 NavMeshAgent 和 CompanionFollower 开始时关闭，被抱下杆子后打开并跟随多萝西。

## 数据检查（`D:\GameDev\_eval\ch2_checks.cs`，编辑模式）

```
menuScenes=[Ch0_Prologue,Ch1_FirstDay,Ch2_Scarecrow,,,,,,]  buildScenes=MainMenu,Ch0_Prologue,Ch1_FirstDay,Ch2_Scarecrow
Dorothy/Toto/Scarecrow/Pole/FallenSignpost/Cornfield/两条 RoadPath/OldRoad/Water/Grass/PauseMenu 齐全；Environment 有 NavMeshSurface（agentType 7001）+ NavMeshRuntimeBaker
Ch2Director 39 个对象引用全部接上（只有还没画的插画为空）；路线 78 点、路边 3 处（Well/Hay/House）、乌鸦 3 只
稻草人 脚离地 0.90 m，agent 和 follower 关闭，刚体运动学，可见部分高 2.19 m
互动：LookAtScarecrow 按一下 r3.6（Ch2/ch2_prompt_look）；Pole 按住 1.8 s r2.8（Ch2/ch2_prompt_free）
玉米 136 株，篱笆 12 段，树 126 棵，缺脚本 0；饱和度 0（Ch2_Volume）
Ch2 表 zh 62 / en 62，Director 用到 60 个键，缺 0
编译错误 0，控制台错误/警告 0
```

（检查里 `Hud=MISSING` 只是因为 HUD 物体叫 "HUD"；`GameObject.Find("Toto")` 找到的是模型里的子物体，按组件找 Toto 的 CompanionFollower 和 NavMeshAgent 都在。）

## 截图（编辑模式，临时相机，`D:\GameDev\_eval\ch2_shots.cs`，不进播放模式）

| 文件 | 内容 |
|---|---|
| `01_start_looking_north.png` | 起点：多萝西提着篮子，前方蓝篱笆、井、干草堆、圆顶小屋 |
| `02_well_and_fences.png` | 井和篱笆 |
| `03_cornfield_from_road.png` | 从路上看玉米地：篱笆、玉米、杆子上的稻草人、小屋 |
| `04_scarecrow_closeup.png` | 稻草人替身：布袋头画脸、尖帽、蓝衣、露稻草、张开的手臂；乌鸦在玉米上 |
| `05_fork_and_signpost.png` | 岔路口：倒下的路标，左边褪色旧路和散砖，右边鲜黄砖路 |
| `06_right_road_to_forest.png` | 对的路沿小溪北上，尽头是森林边缘 |
| `07_old_road_to_farm.png` | 错的路通向小屋和农家院 |
| `08_overview_from_south.png` | 俯瞰布局 |

## 之后

- 稻草人、乌鸦换 Tripo 模型（ART-132、ART-133 已下单）；稻草人走路要比多萝西"软"，需要自己的动作。
- 插画页 N2_Intro、N2_End1-3 和章名字图 `ch_title_2` 还没下单。
- 试玩由用户做：重点看按住 F 放他下来、稻草人跟随是否卡篱笆口、岔路口选错后的提示和绕回、结尾回地图。

## 2026-10-28 用户反馈后的修正

- **鞠躬**：稻草人不再整个人从脚底往前倒（像一块板）。新组件 `Scripts/Gameplay/BodyLean.cs` 在 Animator 之后把脊柱、胸、脖子三根骨头按比例往前折（脚不动），`Ch2Director.Lean()` 用正弦驱动角度；伸懒腰是 -10°，鞠躬 22°。方块替身退回只点头。铁皮人的鞠躬在第三章会话里，可以直接挂同一个组件。
- **面对面**：每段对话前 `FaceEachOther()`：多萝西和稻草人同时转向对方（抱下杆子后、岔路口两处、森林边缘）。
- **岔路口**：黄砖路现在是**一条**从南到森林的 RoadPath（96.6 m，岔路在 62.7 m 处）；错的那条在岔路口用同样的砖模块铺 7 m（`OldRoadBricks`），之后散砖越来越少、越来越小（7–26 m 线性淡出，116 块），底下一直是泥路带子（`Ch2_Dirt`）。截图 `05b_fork_from_above.png`、`07b_old_road_fading.png`。
- **成就「前面的世界，以后再来探索吧？」**（id `area_ahead`，英文用原神派蒙的台词 "Let's explore the area ahead of us later!"）：沿旧路走到离农家院门 5 m 以内解锁（`WatchTheOldRoad`），HUD 弹成就条。
- **主菜单成就页**：标题页多了「成就」按钮（开始旅程 → 成就 → 设置），`Scripts/Core/Achievements.cs` 登记全部成就（id + `ach_<id>` 名字 + `ach_<id>_line` 说明），页面每行名字、说明、已达成/还没有，没拿到的行变暗，顶部有「已收集 x / y」。Esc 或「返回」回标题。编辑模式截不到 Overlay 画布，成就页请在游戏里看。
