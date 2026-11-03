# 第四章 · 胆小的狮子 / Chapter Four · The Cowardly Lion

> 原著：L. Frank Baum, *The Wonderful Wizard of Oz* (1900)。狮子登场和加入是第六章 "The Cowardly Lion"；两道深沟、卡利达、树桥、走到河边是第七章 "The Journey to the Great Oz"。公有领域（Project Gutenberg #55）。英文标 **原著** 的句子直接引用原文（个别处删节、合并）；中文全部是我们自己的翻译，不用任何已出版译本。1939 年电影的任何东西都不用（狮子是原著的大狮子：鬃毛、会说话、像一匹小马那么大；没有电影里的卷发、蝴蝶结和演员的脸）。
>
> 字符串表：`Assets/_Project/Localization/Source/Ch4.tsv`（键名前缀 `ch4_`）。流程：`Scripts/Narrative/Ch4Director.cs`。场景：`Scripts/Editor/Ch4Builder.cs`（道具 `OzProps4.cs`）→ `YBR/Build/Chapter 4 (The Cowardly Lion)`。PRD 第 5 节有步骤表。

## 一句话

森林更深更暗，黄砖路上落满枯枝。一声吼叫，一头大狮子跳到路中间，一爪把稻草人打得翻滚，又要咬托托；多萝西冲上去拍了他鼻子一下，骂他"欺负小狗"。狮子哭了：他是胆小鬼，一害怕心就狂跳。铁皮人说，那正说明你有一颗心。狮子加入，要向奥兹要勇气。一道深沟横在路上，狮子"怕得厉害，可还是跳了"，一次次把大家驮过去；第二道沟更宽，铁皮人砍倒大树搭桥，两只卡利达追上桥来，狮子回头大吼，铁皮人砍断树根，树和怪兽一起落进沟里。森林稀疏下来，前方一条宽河，河对岸远处闪着翡翠城的绿光。**他们谁也没发现，这一天里，他们都已经用过了自己想要的东西。**第四章 · 完。

## 改编说明

- 原著里狮子的一爪也把铁皮人打倒在路上（锡皮上一点印子都没有）；游戏里照做：稻草人翻滚到路边，铁皮人倒下，多萝西扶起他们。
- "心跳得厉害" → "那证明你有一颗心" 这句原著是**铁皮人**说的（"For my part, I have no heart; so I cannot have heart disease"），稻草人问的是"你有脑子吗"。任务书里把两句分给了稻草人和铁皮人，这里按原著归还给原说话人；铁皮人的"我倒希望有一颗心能跳"（"I wish I had a heart to beat"）在原著是卡利达掉下去之后说的，游戏里也放在那里（4-5 末）。
- 三次跳沟按原著顺序：稻草人先（"摔下去一点也伤不着我"），再多萝西抱着托托，最后铁皮人。原著里狮子每次都自己跳回来接下一个；游戏里也是，玩家在对岸看他跳回去。每次都是玩家按 F 发起；多萝西那一次玩家骑在狮背上飞过去，**镜头始终是玩家的**。
- 第二道沟的树：原著是铁皮人砍到快断，狮子用前腿一推；游戏里铁皮人砍三下后狮子推，树倒下搭成桥。砍断树根也是铁皮人（按 F）。卡利达落进沟里，原著说"摔得粉碎"，我们的版本只说"把咆哮的怪兽一起带了下去"（PRD：没有战斗和失败，也不要残忍）。
- 渡河、木筏、罂粟花田留给第五章；本章结尾是河边过夜，狮子守夜（我们加的一小段，原著里他们是在树下过夜）。
- 结尾旁白的"数了数"是我们的主题句，不是原著。

## 结构

标题卡 → 开场旁白两页 → 可玩 → 结尾旁白两页 → "第四章 · 完" → 回地图（`GameSettings.CompleteChapter(4)`，第五章入口仍锁定）。

| 步 | 玩家做什么 | 镜头与规则 |
|---|---|---|
| 4-0 | 标题卡、开场旁白 | 黑场；旁白页按空格翻 |
| 4-1 | 沿落满枯枝的黄砖路往北走，三个伙伴跟着 | 自由走，台词 `Musing` 自动推进 |
| 4-2 | 吼声，狮子跳到路中间，打翻稻草人和铁皮人，扑向托托；**按 F** 拍他的鼻子 | 狮子登场时多萝西站住（`SetPlayerControl(false)`），镜头永远是玩家的；之后可自由跑到狮子跟前 |
| 4-3 | 听狮子的话；他加入 | 对话按空格；托托先躲在多萝西身后，一句话后才跟上 |
| 4-4 | 走到第一道沟边；**三次按 F**：驮稻草人、自己坐上去、请他回去驮铁皮人 | 每次狮子蹲下、一纵、落地；多萝西那次玩家骑在狮背上，镜头跟着飞过去，鼠标仍能转镜头 |
| 4-5 | 卡利达低吼；第二道沟；**按 F** 请铁皮人砍树，树倒成桥；走过去；卡利达追上桥，狮子回头大吼；**按 F** 请铁皮人砍断树根 | 玩家自己走过树桥（桥上两侧有空气墙，掉不下去）；伙伴跟在后面过桥 |
| 4-6 | 走出森林到河边、望见翡翠城 | 树渐稀；河边旁白；地平线上绿光一闪，多萝西先看见、大家一起望过去，绿光一次比一次亮，托托冲到岸边叫，伙伴们激动（从第三章末尾挪过来，用户 2026-10-29；原著第十章才看见翡翠城，这是我们加的）；再说怎么过河；结尾旁白、"第四章 · 完"、回地图 |

## 剧本

格式：`键 ｜ 说话人 ｜ 中文 ｜ English`。标 **原著** 的英文引自原文，括号里是章号。完整文本以 `Ch4.tsv` 为准，这里列顺序和出处。

### 4-0 标题与开场

- `ch4_title` ｜ 第四章 · 胆小的狮子 ｜ Chapter Four · The Cowardly Lion
- `ch4_intro_1` ｜ 旁白 ｜ **原著（VI）** All this time Dorothy and her companions had been walking through the thick woods. The road was still paved with yellow brick, but these were much covered by dried branches and dead leaves…
- `ch4_intro_2` ｜ 旁白 ｜ **原著（VI）** There were few birds in this part of the forest… but Toto knew, and he walked close to Dorothy's side, and did not even bark in return.

### 4-1 枯枝路上（Musing）

- `ch4_dor_001` ｜ 多萝西 ｜ **原著（VI）** How long will it be before we are out of the forest?
- `ch4_tin_001`、`ch4_tin_002` ｜ 铁皮人 ｜ **原著（VI，拆成两句）** I cannot tell, for I have never been to the Emerald City… while you bear upon your forehead the mark of the Good Witch's kiss, and that will protect you from harm.
- `ch4_sc_001` ｜ 稻草人 ｜ 枯枝越来越多了。小心脚下。（我们加的）

### 4-2 狮子

- `ch4_roar_line` ｜ 吼声 ｜ 吼——！
- `ch4_narr_lion` ｜ 旁白 ｜ **原著（VI）** Just as he spoke there came from the forest a terrible roar, and the next moment a great Lion bounded into the road… ｜ **2026-11-03 删（用户 N-15、N-18：字和画面重复）**
- `ch4_narr_toto`、`ch4_narr_slap` ｜ 旁白 ｜ **原著（VI，拆开）** Little Toto, now that he had an enemy to face… / Dorothy, fearing Toto would be killed, and heedless of danger, rushed forward and slapped the Lion upon his nose as hard as she could, while she cried out: ｜ **2026-11-03 删（用户 N-15、N-18：字和画面重复）**
- 按 F → `ch4_dor_002` ｜ 多萝西 ｜ **原著（VI）** Don't you dare to bite Toto! You ought to be ashamed of yourself, a big beast like you, to bite a poor little dog!
- `ch4_lion_001` … `ch4_lion_016`、`ch4_dor_003` … `ch4_dor_012`、`ch4_sc_002` … `ch4_sc_005`、`ch4_tin_003` … `ch4_tin_006` ｜ **原著（VI）**，顺序照原文：我没咬他 / 可你想咬，大胆小鬼 / 我知道，可我有什么办法 / 稻草人是塞的、铁皮人是锡皮的、托托是"肉做的狗" / 为什么会是胆小鬼：这是个谜，只要吼就都让路 / 百兽之王不该是胆小鬼 / **一遇到危险，我的心就跳得厉害** / 也许你有心脏病 / **要是有，你该高兴才对，因为那证明你有一颗心。我没有心，所以也不会有心脏病** / 要是我没有心，就不会是胆小鬼了 / 你有脑子吗 / 大概有吧，我从没看过 / 我要去求脑子、我要去求心、我要回堪萨斯 / 你们觉得奥兹能给我勇气吗 / 就像给我脑子一样容易 / 那我跟你们一起去 / 非常欢迎你，你能帮我们赶走别的野兽 / 可这也没让我勇敢一点。 ｜ **2026-11-03 改为「呜...」，提示改为「F 停下！」，`ch4_dor_003` 改为「你想咬他！你就是个大胆小鬼。」（用户 N-15）**
- `ch4_narr_pickup` ｜ 旁白 ｜ **原著（VI，改为旁白）** she picked up the Scarecrow and set him upon his feet, while she patted him into shape again. ｜ **2026-11-03 删（用户 N-15、N-18：字和画面重复）**

### 4-3 加入

- `ch4_narr_join`、`ch4_narr_friends` ｜ 旁白 ｜ **原著（VI）** So once more the little company set off… Toto did not approve of this new comrade at first… / But after a time he became more at ease, and presently Toto and the Cowardly Lion had grown to be good friends.
- `ch4_dor_013`、`ch4_lion_017` ｜ 托托，没事的 / 我保证（我们加的）

### 4-4 第一道沟（三次 F）

- `ch4_narr_ditch1`、`ch4_narr_ditch1b` ｜ 旁白 ｜ **原著（VII）** …a great ditch that crossed the road and divided the forest as far as they could see on either side… ｜ **2026-11-03 删（用户 N-15、N-18：字和画面重复）**
- `ch4_dor_014` ｜ **原著（VII）** What shall we do? ｜ `ch4_tin_007` ｜ **原著（VII）** I haven't the faintest idea. ｜ `ch4_sc_006` ｜ **原著（VII）** We cannot fly, that is certain…
- `ch4_lion_018` ｜ 狮子 ｜ **原著（VII）** I think I could jump over it.
- `ch4_sc_007`、`ch4_lion_019`、`ch4_sc_008`、`ch4_lion_020` ｜ **原著（VII）** …you can carry us all over on your back, one at a time / Who will go first? / I will… the fall would not hurt me at all / I am terribly afraid of falling, myself…
- F（驮稻草人）→ `ch4_sc_009`、`ch4_lion_021` ｜ **原著（VII）** Why don't you run and jump? / Because that isn't the way we Lions do these things. → `ch4_narr_jump1` ｜ **原著（VII）** ｜ **2026-11-03 删（用户 N-15、N-18：字和画面重复）**
- `ch4_lion_022` ｜ 轮到你了，小姑娘（我们加的）→ F（坐上去）→ `ch4_narr_jump2` ｜ **原著（VII）** …it seemed as if she were flying through the air… ｜ **2026-11-03 删（用户 N-15、N-18：字和画面重复）**
- `ch4_dor_015` ｜ 铁皮人还在那边！（我们加的）→ F（请他回去驮）→ `ch4_narr_jump3` ｜ **原著（VII）** The Lion went back a third time and got the Tin Woodman… he panted like a big dog that has been running too long. ｜ **2026-11-03 删（用户 N-15、N-18：字和画面重复）**
- `ch4_lion_023`、`ch4_dor_016` ｜ 我跳的时候怕得要命，可我还是跳了 / 你跳了三次呢（我们加的，主题）

### 4-5 卡利达与第二道沟

- `ch4_narr_gloom` ｜ **原著（VII）** They found the forest very thick on this side, and it looked dark and gloomy…
- `ch4_growl_line` ｜ 低吼 ｜ 呜——噜…… ｜ `ch4_lion_024`（小声）… ｜ **原著（VII）** it was in this part of the country that the Kalidahs lived.
- `ch4_dor_017`、`ch4_lion_025`、`ch4_dor_018` ｜ **原著（VII）** What are the Kalidahs? / They are monstrous beasts with bodies like bears and heads like tigers… / I'm not surprised that you are. They must be dreadful beasts.
- `ch4_narr_ditch2` ｜ **原著（VII）** …another gulf across the road. But this one was so broad and deep that the Lion knew at once he could not leap across it. ｜ `ch4_lion_026`（我们加的） ｜ **2026-11-03 删（用户 N-15、N-18：字和画面重复）**
- `ch4_sc_010`、`ch4_lion_027` ｜ **原著（VII）** Here is a great tree, standing close to the ditch… / That is a first-rate idea. One would almost suspect you had brains in your head, instead of straw. ｜ `ch4_tin_008` 让我来
- F（砍树）→ `ch4_narr_fell` ｜ **原著（VII）** The Woodman set to work at once… the big tree tipped and fell with a crash across the ditch, with its top branches on the other side. ｜ `ch4_sc_011` 桥搭好了 ｜ **2026-11-03 删（用户 N-15、N-18：字和画面重复）**
- 走上桥 → `ch4_narr_kalidahs` ｜ **原著（VII）** …two great beasts with bodies like bears and heads like tigers. ｜ `ch4_lion_028` **原著** They are the Kalidahs! ｜ `ch4_sc_012` **原著** Quick! Let us cross over. ｜ **2026-11-03 删（用户 N-15、N-18：字和画面重复）**
- 到对岸 → `ch4_narr_roar` ｜ **原著（VII）** The Lion, although he was certainly afraid, turned to face the Kalidahs, and then he gave so loud and terrible a roar… ｜ `ch4_narr_chase` ｜ **原著（VII）** ｜ `ch4_lion_029` ｜ **原著（VII，删节）** We are lost… But stand close behind me… ｜ `ch4_sc_013` ｜ **原著（VII，改为直接引语）** Wait a minute!… chop away the end of the tree that rested on their side of the ditch. ｜ **2026-11-03 删（用户 N-15、N-18：字和画面重复）**
- F（砍树根）→ `ch4_narr_fall` ｜ **原著（VII，删节）** …the tree fell with a crash into the gulf, carrying the snarling brutes with it. ｜ **2026-11-03 删（用户 N-15、N-18：字和画面重复）**
- `ch4_lion_030` ｜ **原著（VII）** Well, I see we are going to live a little while longer… my heart is beating yet. ｜ `ch4_tin_009` ｜ **原著（VII）** Ah, I wish I had a heart to beat.
- `ch4_dor_019`、`ch4_lion_031`、`ch4_sc_014` ｜ 你刚才可一点也不像胆小鬼 / 可我怕得腿都软了 / 怕着怕着还是做了，这大概就叫勇气吧（我们加的，主题）

### 4-6 河边与结尾

望见翡翠城（我们加的，用户 2026-10-29 从第三章末尾挪来）：
- `ch4_dor_021` ｜ 多萝西 ｜ 你们看！地平线上……有什么东西在发绿光。
- `ch4_narr_glint` ｜ 旁白 ｜ 那点绿光一闪一闪，一次比一次亮，像是在远远地向他们招手。 ｜ **2026-11-03 删（用户 N-15、N-18：字和画面重复）**
- `ch4_sc_016` ｜ 稻草人 ｜ 乌鸦说过的那座绿色的城！
- `ch4_tin_011` ｜ 铁皮人 ｜ 翡翠城。奥兹就在那里。
- `ch4_lion_033` ｜ 狮子 ｜ 那么远……可是看着它，我的心跳得好快。这回，不是因为害怕。
- `ch4_dor_022` ｜ 多萝西 ｜ 那我们就去那儿。托托，走吧。

- `ch4_narr_thin`、`ch4_narr_river` ｜ **原著（VII，删节；"地平线上的绿光"是我们加的）** …the trees became thinner the farther they advanced… a broad river, flowing swiftly just before them…
- `ch4_dor_020`、`ch4_sc_015` ｜ **原著（VII）** How shall we cross the river? / That is easily done. The Tin Woodman must build us a raft… ｜ `ch4_tin_010`、`ch4_lion_032`（我们加的：明天吧；我可以守夜）
- `ch4_end_1`、`ch4_end_2` ｜ 旁白 ｜ 河边过夜，狮子守夜；"她数了数……"（我们加的）
- `ch4_end_card` ｜ — ｜ 第四章 · 完 ｜ End of Chapter Four

### 目标、提示、按键

见 `Ch4.tsv` 的 `ch4_obj_*`、`ch4_hint_*`、`ch4_prompt_*`。互动键永远是 **F**，本章全是按一下：拍鼻子、三次上狮背、砍树、砍树根。

## 场景布局（灰盒，Ch4Builder）

地形复用 `OzLand`（只调用不改），但第四章的地面网格是自己生成的（`OzProps4.Ch4Ground`）：在 `OzLand.GroundHeight` 上挖出两道**真缺口**（沟是地面网格里真正的凹陷，7 m 深、底部一层尖石，两岸各一道隐形空气墙挡住玩家）。整片地是森林：Quaternius 大树密植，比第三章更密更大；z>32 渐稀，z>40 没有树。

- 黄砖路分三段，始终在 x∈[-2, 2]：南段 (1,-56)→(0,-13.5)，中段 (0,-6.5)→(1,13)，北段 (0,23)→(0,44)。南段砖上撒满枯枝（不实心）。
- 狮子起初藏在路西的树后 (-7, -29)，吼声触发点 z≈-36；他跳到 (1, -31)。
- 第一道沟中心 z=-10，宽 7 m（沟底 4 m 宽）；狮子起跳点 (1, -14.6)，落点 (1, -5.4)。
- 卡利达低吼触发点 z≈4；第二道沟中心 z=18，宽 10 m（沟底 7 m 宽）；搭桥的大树在南岸 (2.5, 12.3)，倒向北，树干 15 m；两只卡利达起初藏在路边树后 (-6, 4) 和 (6, 6)，关闭。
- 森林出口 (0, 36)；宽河 z 46–60，横贯整个地面；翡翠城的绿光远在 z=230。
- 起点 (1, -50)：多萝西、托托、稻草人（提着篮子）、铁皮人。

碰撞体：狮子（胶囊 r0.55 h1.9，运动学刚体）、铁皮人（胶囊 r0.32 h1.8，运动学刚体）、稻草人（胶囊 r0.3 h1.7，运动学刚体）、两只卡利达（胶囊 r0.5，运动学刚体）、搭桥的大树（站着时树干胶囊；倒下后桥面一块盒子加两端斜坡、两侧空气墙）、两道沟两岸的空气墙（第二道沟在桥的位置留口，口上一块"门"在树倒下后关掉）、树干（胶囊）、灌木、石头**实心**；枯枝、沟底尖石、草、蕨、花、河水、翡翠城远景**不实心**。动态物体（四个伙伴、卡利达、大树）在 Ignore Raycast 层，NavMesh（狗的代理类型，运行时烘焙）不绕它们烘；狮子的 NavMeshAgent 和 CompanionFollower 开始时关闭，加入后打开并跟随；跳沟时伙伴的代理关掉、落地后 Warp 到对岸。

## 之后要换的东西

- 狮子换 Tripo 模型（ART-140）：大狮子、鬃毛、会说话；动作：吼、扑、哭（尾巴尖擦眼泪）、蹲、跳、喘气、守夜。
- 卡利达换 Tripo 模型（ART-141）：熊身虎头。
- 铁皮人换 ART-134 的模型（第三章同一个）。
- 总览图 ART-142 到了以后按 `docs/REFERENCE_SAC.md` C 节出三机位对照。
- 插画页：N4_Intro、N4_End1-2；章名字图 `ch_title_4`。
- 声音：狮吼、卡利达低吼、落地、树倒、树落沟（PRD 第 9 节）。

## 画面第一轮（2026-10-28，"沿着黄砖路"会话）

对照 ART-142 和 `docs/reviews/ch4-graybox-20261027/reference_vs_graybox.jpg`，按 REFERENCE_SAC B16："黑森林可以暗，但要暗得清楚"。

- **灯光**（`DeepForestLight`）：太阳 1.9、阴影强度 0.85（硬边、不死黑）；三色环境光抬高（比第三章低一档）；去掉灰绿雾，只留第一章那层很薄的淡蓝远雾 0.004；后期曝光 -0.05 → 0。
- **树冠缝里的光**：路上的光斑从 6 个加到 10 个，路走起来明暗相间。
- **地面对比**：林地底色调亮一点，枯枝 (0.52, 0.42, 0.3)、枯叶 (0.72, 0.52, 0.26) 调浅调干，压在暗的地面和砖上看得出来。

三机位 before/after：`docs/reviews/ch4-look-20261028/before_after.jpg`（同机位，`D:/GameDev/_eval/ch4_look.cs`）。

Tripo 原位替换用的占位（`OzProps4.cs`，放在角色根物体下，原点在脚下，正面朝 +z；碰撞体、导航和跟随都在根上，替换时不动）：

| 名字 | 尺寸（宽 × 高 × 长） | 碰撞体（根上） |
|---|---|---|
| `SM_CowardlyLion` | 约 1.1 × 1.8 × 2.65 m（身体 0.9 × 0.9 × 1.9，鬃毛 1.1 × 1.0 × 0.5，头 0.62 见方，头顶约 1.76 m），"和小马一样大" | 沿身长的胶囊：半径 0.55、长 2.6、中心高 0.95，运动学刚体 |
| `SM_Kalidah` | 约 1.0 × 1.58 × 2.3 m（熊身 1.0 × 1.0 × 1.8，虎头 0.6 × 0.55 × 0.6） | 沿身长的胶囊：半径 0.5、长 2.4、中心高 0.8，运动学刚体 |
