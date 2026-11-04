# 第五章 · 罂粟花田 / Chapter Five · The Poppy Field

> 原著：L. Frank Baum, *The Wonderful Wizard of Oz* (1900)。渡河、稻草人挂在杆上、鹳、罂粟花田是第八章 "The Deadly Poppy Field"；野猫、田鼠女王、小推车拉狮子、哨子是第九章 "The Queen of the Field Mice"。公有领域（Project Gutenberg #55）。英文标 **原著** 的句子直接引用原文（个别处删节、合并）；中文全部是我们自己的翻译，不用任何已出版译本。1939 年电影的任何东西都不用（没有女巫在水晶球里下咒、没有雪、没有格林达的魔法；是原著的鹳、田鼠和小推车）。
>
> 字符串表：`Assets/_Project/Localization/Source/Ch5.tsv`（键名前缀 `ch5_`）。流程：`Scripts/Narrative/Ch5Director.cs`。场景：`Scripts/Editor/Ch5Builder.cs`（道具和地面 `OzProps5.cs`）→ `YBR/Build/Chapter 5 (The Poppy Field)`。PRD 第 5 节有步骤表。

## 一句话

河边的早晨。铁皮人砍倒三棵小树，木筏拼好了；五人上筏，稻草人和铁皮人撑杆。河中央水流变急，稻草人的杆子插进河泥，他抱着杆子留在河中央，木筏漂向下游。狮子跳下水，多萝西抓住他的尾巴，他把木筏拖到对岸。岸上沿河往回走，一只鹳把稻草人从杆上提回来。鲜红的罂粟越来越密：托托先睡，多萝西困得倒下。醒来时她躺在河边草地上——稻草人和铁皮人把她抬出来了；狮子太重，还留在花田里。一只野猫追着一只小灰鼠扑过来，铁皮人举斧赶走了它：那是田鼠女王。几千只田鼠拖着铁皮人做的小推车，把狮子拉出了花田。女王留下一个小哨子。黄砖路就在前面。**救了他们的东西都很小：一根杆子，一只鹳，几千只田鼠。**第五章 · 完。

## 改编说明

- **顺序按原著，不按任务书**：任务书把"鹳救稻草人"排在多萝西醒来之后，但原著里鹳是在走回黄砖路的路上、罂粟还没把人放倒之前来的，而且醒来那段"稻草人和铁皮人把她抬出来"需要稻草人已经在岸上。所以游戏里顺序是：登岸 → 沿河往回走 → 鹳救稻草人 → 花越来越密 → 托托睡 → 多萝西睡 → 醒来 → 野猫与女王 → 田鼠拉狮子 → 哨子 → 上路。
- 抓狮子尾巴的在原著里是铁皮人；游戏里玩家按 F，旁白仍说"铁皮人紧紧抓住他的尾巴尖"。狮子跳水前多说了一句"我会怕的，可是……我游"（我们加的，主题）。
- 野猫：原著里铁皮人一斧砍掉了它的头。我们的版本是他举斧一吓，野猫逃进花田（PRD：没有战斗，不要残忍）。女王的"你救了我的命"等对话按原著。
- 罂粟：原著里花田没有人能"顶住"；游戏里玩家一直有控制权直到倒下（画面变暗变慢、边缘泛红），这是任务书的要求。狮子在原著里是自己跑着跑着倒下的，游戏里他在多萝西倒下时走进花田躺下。
- 稻草人在原著里被鹳放下后说"要是我能得到脑子，一定再来找你"，照用；"回去的路上我再也不碰撑杆了"是我们加的。
- 结尾旁白"救了他们的东西都很小"是我们的主题句，不是原著。
- 哨子：原著第九章末，女王说"你们要是再需要我们，就到田里来叫一声"，哨子是第十三章翡翠城后才给的（"a little whistle"）。任务书要求本章送哨子，照做，台词里把"叫一声"和哨子合在一起。

## 结构

标题卡（`ch5_card_blurb` 一句简介）→ 开场旁白两页 → 可玩 → 结尾旁白两页 → "第五章 · 完" → 回地图（`GameSettings.CompleteChapter(5)`，第六章入口解锁，仍"敬请期待"）。

| 步 | 玩家做什么 | 镜头与规则 |
|---|---|---|
| 5-0 | 标题卡、开场旁白 | 黑场；旁白页按空格翻 |
| 5-1 | 河南岸：**玩家变成铁皮人**（短暂黑场，多萝西的身体留在原地看，托托守着她），走到三棵小树前各**按 F** 自己砍（铁皮人的下劈动作三下，任意顺序），每棵倒下木筏上多两根木头；砍完黑场换回多萝西，木筏拼好 | 自由走，台词 `Musing` 自动推进；镜头始终是玩家的，变成铁皮人时升到他的眼睛高度。用户 2026-10-28：「我们自己就是铁皮人」 |
| 5-2 | **按 F** 上筏；五人上筏，稻草人和铁皮人撑杆；河中央稻草人挂在杆上，筏子向东漂；狮子跳水；**按 F** 抓他的尾巴；拖到北岸下游登岸 | 筏子是运动学刚体，多萝西挂在筏上随筏走（`PlayerController` 和 `CharacterController` 暂关），鼠标随时能转镜头；两岸空气墙在渡河期间关掉 |
| 5-3 | 沿北岸往西走回去找稻草人（目标标记在稻草人要被放下的地方）；走过 x=28 鹳飞来，对话，把稻草人提回岸上 | 鹳来时多萝西站住；镜头是玩家的 |
| 5-4 | 继续往西，罂粟越来越密：x 从 23 到 12 画面逐渐变暗、边缘泛红、脚步变慢（`SpeedMultiplier`，`timeScale` 到 0.82）；托托先倒；到 x≤12（或在深处超过 28 秒）多萝西倒下，黑屏一句旁白；醒来在河边草地 (2.2, 18)，伙伴围着，狮子躺在 (13, 22.5) 的花里 | 倒下前控制权一直在玩家手里 |
| 5-5 | 野猫追女王跑过来，铁皮人挡在中间；**按 F** 请铁皮人赶走野猫；女王对话；托托想追，被叫住 | 多萝西站住看 |
| 5-6 | 四十只田鼠跑来围住女王；铁皮人砍几下做出小推车；田鼠排成 8×5 拉着车去花田，狮子被抬上车，拉回草地；田鼠散去；女王送哨子；狮子醒来 | 做车和拉车期间玩家可以走动、看；镜头不抢 |
| 5-7 | 沿黄砖路往北走到 (0.4, 42) | 结尾旁白、"第五章 · 完"、回地图 |

## 剧本

格式：`键 ｜ 说话人 ｜ 中文 ｜ English`。标 **原著** 的英文引自原文，括号里是章号。完整文本以 `Ch5.tsv` 为准，这里列顺序和出处。

### 5-0 标题与开场

- `ch5_title` ｜ 第五章 · 罂粟花田 ｜ Chapter Five · The Poppy Field
- `ch5_card_blurb` ｜ 标题卡一句简介（我们写的）
- `ch5_intro_1` ｜ 旁白 ｜ **原著（VIII）** Our little party of travelers awakened the next morning refreshed and full of hope… a lovely, sunny country that seemed to beckon them on to the Emerald City.
- `ch5_intro_2` ｜ 旁白 ｜ **原著（VIII，删节）** To be sure, the broad river now cut them off… fastened them together with wooden pins…

### 5-1 河南岸：木筏（Musing）

- `ch5_dor_001`、`ch5_sc_001`、`ch5_tin_001`、`ch5_narr_be_tin`、`ch5_tin_002`、`ch5_sc_002` ｜ 河那么宽 / 铁皮人会做木筏 / 交给我，你们站远一点 / 现在你是铁皮人 / 站远一点 / 再来一棵（我们加的）
- `ch5_narr_raft` ｜ 旁白 ｜ **原著（VIII，改写）** fastened them together with wooden pins
- `ch5_tin_003`、`ch5_dor_002` ｜ 好了，上来吧 / 托托别怕（我们加的）

### 5-2 上筏、过河、漂向下游

- `ch5_sc_003`、`ch5_lion_001` ｜ 我和铁皮人撑杆 / 我趴在后面，我有点怕水（我们加的）
- `ch5_narr_aboard` ｜ 旁白 ｜ **原著（VIII）** Dorothy, holding Toto in her arms, sat down in the middle of the raft. When the Cowardly Lion stepped upon the raft it tipped badly…
- `ch5_narr_current`、`ch5_narr_pole` ｜ 旁白 ｜ **原著（VIII）** …the swift current swept the raft downstream… / The Scarecrow pushed so hard on his pole that it stuck fast in the mud… left clinging to the pole in the middle of the river.
- `ch5_sc_004` ｜ 稻草人 ｜ **原著（VIII）** Good-bye! ｜ `ch5_dor_003` 稻草人！
- `ch5_narr_drift` ｜ 旁白 ｜ **原著（VIII，稻草人的心声改为旁白）** I am now worse off than when I first met Dorothy…
- `ch5_tin_004`、`ch5_dor_004`、`ch5_lion_002` ｜ **原著（VIII）** Something must be done to save us… / And then I should get no back to Kansas. / I think I can swim to the shore and pull the raft after me, if you will only hold fast to the tip of my tail.
- `ch5_lion_003` ｜ 我会怕的。可是……我游（我们加的，主题）
- `ch5_narr_tow` ｜ 旁白 ｜ **原著（VIII）** So the Lion sprang into the water, and the Tin Woodman caught fast hold of his tail…
- F（抓尾巴）→ `ch5_lion_004` 抓住我的尾巴！
- `ch5_narr_ashore` ｜ 旁白 ｜ **原著（VIII，删节）** By and by they were drawn out of the current… the stream had carried them a long way past the road of yellow brick.
- `ch5_dor_005`、`ch5_tin_005` ｜ 你游过来了 / 路在上游（我们加的）

### 5-3 沿岸往回走：鹳

- `ch5_dor_006`、`ch5_lion_005` ｜ 可怜的稻草人 / 我去游（我们加的）
- `ch5_narr_poppies_1` ｜ 旁白 ｜ **原著（VIII）** great clusters of scarlet poppies, which were so bright in colour they almost dazzled Dorothy's eyes.
- `ch5_stork_001` … `ch5_stork_005`、`ch5_dor_007`、`ch5_dor_008`、`ch5_dor_008b`、`ch5_sc_005` ｜ **原著（VIII）** Who are you and where are you going? / I am Dorothy… / This isn't the road. / I know it, but we have lost the Scarecrow… / Where is he? / Over there in the river. / If he wasn't so big and heavy… I will try. / I was afraid I should have to stay in the river forever… / That's all right. I always like to help anyone in trouble…
- `ch5_narr_stork` ｜ 旁白 ｜ **原著（VIII）** So the Stork flew into the air and over the water… back to the bank…
- `ch5_sc_005b` ｜ 再也不碰撑杆了（我们加的）

### 5-4 罂粟花田

- `ch5_narr_poppies_2` ｜ 旁白 ｜ **原著（VIII）** Now it is well known that when there are many of these flowers together their odor is so powerful that anyone who breathes it falls asleep…
- `ch5_dor_009`、`ch5_sc_006` ｜ 我的眼睛好沉 / 我们得快点走出去（我们加的，原著里是稻草人和铁皮人这么说的）
- `ch5_narr_toto_sleeps` ｜ 托托睡了（我们加的；原著：Toto had fallen down beside his little mistress）
- `ch5_dor_010` ｜ 我站不住了 ｜ `ch5_narr_sleep` ｜ **原著（VIII）** her eyes closed in spite of herself and she forgot where she was and fell among the poppies, fast asleep.
- `ch5_narr_carry` ｜ 旁白 ｜ **原著（VIII，合并删节）** The Scarecrow and the Tin Woodman, not being made of flesh, were not troubled by the scent… carried the sleeping girl to a pretty spot beside the river… the Lion had fallen among the poppies only a little way from the end of the field.
- `ch5_dor_011`、`ch5_sc_007`、`ch5_tin_006`、`ch5_dor_012` ｜ 我睡着了？ / 我们把你抬出来的 / 这儿的风是新鲜的 / 狮子呢（我们加的）
- `ch5_narr_lion_asleep` ｜ 旁白 ｜ **原著（VIII，删节）** …much too heavy to lift… We must leave him here… dreaming his dreams.

### 5-5 田鼠女王

- `ch5_narr_wildcat` ｜ 旁白 ｜ **原著（IX）** …a great yellow Wildcat come bounding through the grass… It was chasing a little gray field mouse.
- `ch5_tin_007` ｜ 铁皮人 ｜ **原著（IX，心里话改为直接引语）** You have no right to chase such a poor little harmless creature.
- F（赶野猫）→ `ch5_narr_fled` ｜ **原著（IX，改写：不砍头，野猫逃走）**
- `ch5_queen_001` … `ch5_queen_004`、`ch5_tin_008` … `ch5_tin_010`、`ch5_dor_013` ｜ **原著（IX）** Oh, thank you! Thank you ever so much for saving my life. / Don't speak of it, I beg of you. I have no heart, you know… / Only a mouse! Why, I am a Queen—the Queen of all the Field Mice! / Oh, indeed / So you have done a great deed, as well as a brave one… / Will you promise that the dog shall not bite us?

### 5-6 田鼠拉狮子

- `ch5_queen_005`、`ch5_narr_mice_come` ｜ **原著（IX，删节）** …the field mice came running from all directions, thousands of them…
- `ch5_queen_006`、`ch5_sc_008`、`ch5_queen_007`、`ch5_sc_009`、`ch5_tin_011` ｜ **原著（IX）** Is there anything we can do to repay you… / Oh, yes! You can save our friend, the Cowardly Lion, who is asleep in the poppy bed. / A Lion! Why, he would eat us all up. / Not at all. This Lion is a coward… let the Tin Woodman make a truck… / 我这就做（我们加的）
- `ch5_narr_truck`、`ch5_narr_haul`、`ch5_narr_mice_go` ｜ 旁白 ｜ **原著（IX，删节合并）** …a little truck with four wooden wheels… every mouse brought a string… a thousand times bigger than any of the mice… drawn out of the poppy bed to the green spaces… the mice were unharnessed and scampered away through the grass to their homes.
- `ch5_queen_008` ｜ 女王 ｜ **原著（IX）** If ever you need us again, come out into the field and call, and we shall hear you and come to your assistance. Good-bye!
- `ch5_dor_014`、`ch5_queen_009`、`ch5_dor_015` ｜ 谢谢 / 哨子（原著第十三章的 "a little whistle" 提前到这里）/ 我会收着
- `ch5_narr_lion_wakes` ｜ **原著（IX，删节）** …he yawned and awoke, and was very glad to find himself still alive.
- `ch5_lion_006` … `ch5_lion_009`、`ch5_dor_016`、`ch5_sc_009b`、`ch5_tin_012`、`ch5_dor_017` ｜ **原著（IX）** I ran as fast as I could, but the flowers were too strong for me. How did you ever get me out? / …thought myself the King of Beasts… / What a strange world it is. / 活着，我真高兴（我们加的）

### 5-7 上路与结尾

- `ch5_lion_010`、`ch5_dor_018`、`ch5_sc_010` ｜ 下次绕着走 / 黄砖路！ / 翡翠城不远了（我们加的）
- `ch5_end_1`、`ch5_end_2` ｜ 旁白 ｜ 口袋里的哨子；"救了他们的东西都很小"（我们加的，主题）
- `ch5_end_card` ｜ — ｜ 第五章 · 完 ｜ End of Chapter Five

### 目标、提示、按键

见 `Ch5.tsv` 的 `ch5_obj_*`、`ch5_hint_*`、`ch5_prompt_*`。互动键永远是 **F**，本章全是按一下：三棵树、上筏、抓尾巴、赶野猫。`ch5_hint_road` 暂未用到（备用）。

## 场景布局（灰盒，Ch5Builder）

地形复用 `OzLand`（只调用不改），但第五章的地面网格是自己生成的（`OzProps5.Ch5Ground`，z 从 -60 到 60）：离河心 16 m 内是平地，30 m 外接 OzLand 的小丘；河横贯整块地（东西向），河心 z=5，岸到岸 18 m，河床 -2.6 m（平底 12 m 宽，两侧 3 m 斜坡），水面 -1.7 m，水流向东。

- 黄砖路两段，始终在 x∈[-0.5, 1]：南段 (0.5,-58)→(0.2,-7.2) 在南岸前停住；北段 (0.2,17.2)→(0.5,58)。
- 起点 (1, -16)：多萝西、托托、稻草人（提着篮子）、铁皮人、狮子（本章狮子从一开始就是跟随者）。
- 三棵做筏的小树（5.5–6.3 m）在南岸 (-6.5,-9)、(7,-10)、(-4,-13.5)；木筏拼在水边 (3.5, -1.55, -2)。
- 渡河路线：撑杆 (4.5,1.5)→(7,4.2)→(10,5.5)；稻草人的杆子插在 (10,-2.4,6.3)；漂流 (16,6.2)→(26,6.8)→(36,6.5)；狮子拖 (40,9.5)→(42,11.9)；登岸点 (42,15.6)。
- 鹳触发点 x=28；稻草人被放下在 (13,16.2)。困倦从 x=23 到 x=12；托托睡在 (17.5,18)，狮子睡在 (13,22.5)。
- 醒来的草地 (2.2,18.2)，托托 (1.2,17.2)、稻草人 (3.8,19.8)、铁皮人 (0.6,20.4)；女王从 (9,23) 跑到 (1.8,21.4)，野猫从 (13,25) 来、逃向 (24,40)；小推车做在 (4.5,22.5)；狮子放下在 (5.5,19.5)；章末 (0.4,42)。
- 罂粟：x 5–62、z 15–52，密度 0.25–1.5 株/m²，向北、向西递增（北岸边和东边稀，走回黄砖路的路上越来越密），路两侧 2.9 m、醒来草地 4.5 m 内没有；1798 株合成 12 块网格（`Assets/_Project/Art/Graybox/Ch5_Poppies/`），不实心。
- 南岸森林边：Quaternius 树从 z=-7 往南渐密（281 棵含北边 z≈55 的远景一排），灌木 22、蕨 60、石 10。
- 光照照第一章 `OzLight/OzPost`（REFERENCE_SAC B16）：太阳 2.0、44°、近白、硬阴影；雾 0.004 淡蓝；对比 18，曝光 0.1；天空清朗。花田里由 Director 临时压暗曝光（-1.6）、晕影变红（0.62）。

### 占位（都是最简方块，名字固定，原点在底面中心，之后 Tripo 原位替换）

| 名字 | 尺寸（长×高×宽，m） | 说明 |
|---|---|---|
| `SM_Raft` | 3 × 0.35 × 2 | 六根 3 m 圆木并排，两道横绑；盒碰撞 3×0.3×2，运动学刚体 |
| `SM_Pole`（×2：`SM_Pole_Scarecrow`、`SM_Pole_Tin`） | 4 m 长，直径 0.08 | 撑杆，不实心 |
| `SM_Stork` | 身 0.8 长、翼展 2.1、高 1.3 | 白身、橙喙和腿；不实心；`Grip` 点在身下，提稻草人 |
| `SM_Wildcat` | 1.4（含尾）× 0.6 × 0.36 | 黄灰身、深耳尾；胶囊沿身长 r0.22，运动学刚体 |
| `SM_FieldMouse` | 0.22（含尾）× 0.07 × 0.05（身 10 cm） | 灰；不实心；场景里一只关闭的模板，运行时实例化 40 只 |
| `SM_MouseQueen` | 0.30 × 0.15 × 0.07 | 比田鼠大 1.35 倍，戴金色小王冠 |
| `SM_MouseTruck` | 3.2（含辕）× 0.41 × 1.34 | 木板车身 1.2×2.2、四个木轮、一根辕；不实心；`Bed` 点在板上 |
| `SM_Whistle` | 0.06 × 0.03 × 0.02 | 银色小哨子，挂在多萝西的手点上，送出后一句话再收起 |

狮子、铁皮人、稻草人复用第四章和 OzProps 的方块人（`LionFigure`、`TinBoxFigure`、`ScarecrowFigure`）。

### 碰撞体

- 实心：地面（网格碰撞体，镜头碰撞层）、四边空气墙、两岸空气墙（`RiverWallSouth/North`，水深过膝处，默认层，烘进 NavMesh；渡河期间关掉）、木筏（盒，运动学）、三棵做筏的小树（胶囊，砍倒后关掉）、树干（胶囊）、灌木、狮子 / 铁皮人 / 稻草人 / 野猫（胶囊，运动学）、托托（胶囊，运动学）。
- 不实心：河水、深水触发器（`DeepWater`，掉进去回到最近的岸上起点）、罂粟、草、蕨、石、撑杆、鹳、田鼠、女王、小推车、哨子、篮子。
- 动态物体都在 Ignore Raycast 层或开始时关闭，NavMesh（狗的代理类型，运行时烘焙）不绕它们烘。上筏时所有伙伴的代理关掉、挂到筏上的座位点；登岸后 Warp 到北岸。多萝西在筏上：`PlayerController` 和 `CharacterController` 关掉，挂到座位点，`CameraLookDriver` 一直开着。

## 之后要换的东西

- 田鼠女王和田鼠换 Tripo（ART-171），野猫换 ART-172，鹳换 ART-173；狮子 ART-140、铁皮人 ART-134、稻草人 ART-132 到了以后本章自动跟着换（同一个方块函数）。
- 木筏、撑杆、小推车、哨子：Tripo H3.1 道具，原位替换。
- 总览图 ART-170 到了以后按 `docs/REFERENCE_SAC.md` C 节再出一轮三机位对照。
- 插画页：N5_Intro、N5_End1-2；章名字图 `ch_title_5`。
- 声音：水声、木筏落水、狮子游水、鹳的翅膀、田鼠吱吱、哨子（PRD 第 9 节）；现在砍树、落水用 SFX-23、SFX-25。
- 动作：多萝西倒下、抱托托；现在倒下只用黑屏。

## 画面第一轮（2026-10-28，"沿着黄砖路"会话）

对照 `docs/reviews/ch5-graybox-20261028/reference_vs_graybox.jpg`（REFERENCE_SAC B16）：

- **云**：`OzClouds.Build`（共用），不实心、无阴影。
- **河岸不再是直线**：`RiverCentre5(x)` 让河的中线随 x 轻轻弯（最多 ±1.8 m）；木筏停靠和造筏的一段（x -1..14）、拖上岸的一段（x 34..48）保持笔直，剧情位置不动。地面、水面（加宽）、草的避让、不长东西的范围都跟着中线走。
- **岸边**：`BuildCh5Banks` 两岸水线放石头（实心，按包围盒加胶囊），岸顶放蕨（不实心），避开路口、木筏和登岸处。
- **远树**：北边原来一排树，改成三排错开、随机间隔、成团。
- **地面颜色**：草地底色从 (0.9, 0.97, 0.86) 调到 (0.82, 0.88, 0.76)，不再荧光绿。灯光本来就是第一章的 B16 设置，没改。
- **罂粟**：单株占位 `SM_Poppy`（原点底面中心，0.6 m，红方块头 + 绿茎，两个子网格），每 16 m 一块把同一个网格复制合并成一个渲染器。Tripo 版放到 `Assets/_Project/Art/Environment/Ch5/SM_Poppy.fbx`（贴图 `T_Poppy_BaseColor.png`），下次重建自动换上。不实心。

三机位 before/after：`docs/reviews/ch5-look-20261028/before_after.jpg`（`D:/GameDev/_eval/ch5_look.cs`）。近景机位贴着一株罂粟，是机位问题。

## Tripo 罂粟和铁皮人鞠躬（2026-10-28 上午，"第五章"会话）

- Tripo 罂粟（ART-184，`Art/Environment/Ch5/SM_Poppy.fbx`，662 三角面、0.6 m、原点底面中心）已自动换上：重建后 `Ch5_Poppies/SM_Poppy.asset` 是 Tripo 网格，材质 `Ch5_PoppyTripo`（贴图 T_Poppy_BaseColor），1797 株合 12 块，142 万顶点，不实心、不投影。截图 `docs/reviews/ch5-poppy-20261028/`。
- 铁皮人砍树、做车时的 `Bow(m_TinMan, 34, 0.5)` 现在走共用的 `BodyLean`（0946e9d）：只弯脊椎、胸、颈，脚和胯不动。编辑模式核对（骨骼按 34° 峰值转好后烘焙网格拍侧面）：脚位移 0.000 m、胯 0.000 m、头 0.18 m，`docs/reviews/ch5-bow-20261028/tin_bow_rest_vs_34.png`（左站立、右峰值）。

## 罂粟三档、Tripo 鹳和田鼠、狮子尺寸（2026-10-28 下午）

- 罂粟（2026-11-03，用户 C5-1，总指挥第二版）：只用 Tripo 全模 SM_Poppy（662 面），LOD1/LOD2 已删。PoppyField 用 GPU 实例化，种在 PoppyBed.asset，共 53,205 株，其中约六分之一是摘掉开放花头的花苞株（SM_PoppyBud），铺满北岸道路两侧，边缘用噪声过渡。每株的色调（橙红到猩红，田里成片漂移）、亮度、大小、朝向、茎高都不同；花瓣近花心深、近边缘浅，背光透光（OzPoppy.shader）。花下是矮草，另撒少量白雏菊（DaisiesInThePoppies）。多萝西醒来的草地和睡倒、老鼠跑的地方留稀。流畅档只画四分之一。
- 第五章的光和天（总指挥，2026-11-03）：全章改成傍晚，向 ART-085 靠。西边低太阳（高度 15°）、YBR/OzEveningSky、桃色雾、低而远的玫瑰紫色云、暗部偏紫亮部偏金。旧天空盒的绿带没有了。开关是 Ch5Builder 的 k_Ch5Evening，改成 false 再重建就回到其他章的白天光照。云用柔和参数；远处一圈剪影（Ch5FarCountry：远山、近山、树冠线和垫底的平地，YBR/OzFarSilhouette），不实心，走不到。树换成共享森林（ForestPlanting）；之前发白是因为第五章还在用旧树包的浅色叶贴图，和第三章的植被改动无关。
- 鹳、田鼠、田鼠女王换 Tripo（ART-173/171b/171，`OzProps5.Ch5Model`：有 fbx 用模型和 T_<名>_BaseColor，没有退回方块）。40 只田鼠同一网格。都不实心。鹳飞行是根节点移动，`Ch5Director.StorkBob` 在空中让身体随扇翅轻轻上下，离地越近越小。
- 狮子比人还小（用户试玩）：Tripo 四足走路动作每根骨头的缩放都写成 1，而我们的模型骨架带 2.36 倍尺寸，一播放就缩到 0.83 m。`OzProps4.BeastController` 现在用去掉缩放曲线的副本 `Art/Graybox/Ch4_<名>_Walk.anim`，走路时狮子高约 1.9 m、长约 2.4 m；`StandOnWalk` 按走路采样把脚抬回地面（原来陷 0.08–0.13 m，卡利达 0.23 m）。截图 `docs/reviews/ch5-poppy-20261028/`。

## 文字只写画面里看得到的（2026-10-29，按第二章定下的规矩，TEAM §9、19d32f9）

画面里做不出来的具体动作，旁白和台词就不写。改了 18 条（`Ch5.tsv`，中英两栏）：
- 没有的动作去掉：抱着托托、坐着、木筏一沉又被压平、木钉、狮子趴着、铁皮人抓尾巴（玩家按 F 抓的）、多萝西拿长杆撑岸、鹳抓胳膊、托托和狮子打哈欠、抱起多萝西跑出花田（改成「带出了花田」）、野猫贴耳露牙（还是方块）、田鼠拴绳和解绳、稻草人和铁皮人把狮子抱上车（改成「狮子上了车」）。
- 开场第二页不再说「木筏快做好了」，因为现在是玩家自己砍树；`ch5_narr_raft` 说三棵小树都变成了木头。
- 反过来让画面对上文字：铁皮人举斧赶野猫、砍树枝做小推车，现在都播他的下劈动作（`Chops` 用 A_TinWoodman_Chop；方块版仍是弯腰）。
- 数量「几千只田鼠」照原著保留（画面里是 40 只，是规模不是动作）。

## 搁置：狮子昏迷、野猫、田鼠女王和小推车（2026-11-04，用户决定，N-48）

用户原话：「我觉得为了方便制作，狮子昏迷那段我们就先删了吧。狮子没有昏迷，也不需要那个野猫还有那些田鼠女王了，这段我们暂且先删了，等以后整个游戏都做完了有精力我再来顾及这一块。多罗西被拯救回来的时候差不多就可以到奥兹城了。」

**新流程：** 多萝西在花田里倒下时，狮子听话地自己跑出花田（原著第八章：叫他能跑多快就跑多快）。稻草人和铁皮人不怕花香，把多萝西和托托抬到河边草地。她醒来，问狮子在哪，狮子就在旁边（新词 `ch5_lion_011`）。大家一起走上黄砖路往北，第五章结束，下一步就是翡翠城。本文件上面 5-5、5-6 和相关表格写的是搁置前的版本，留作恢复时的参考。

**怎么恢复（全部在 git 历史里）：**

- 最后一版完整流程的提交是 `8023bfee`（代码和字符串），`git show 8023bfee:Assets/_Project/Scripts/Narrative/Ch5Director.cs` 里的 `TheWildcat`、`TheMice`、`MiceHaul`、`MouseLeaves`、`ThePoppies` 里狮子躺下的部分；Ch5Builder 里相应的 `Spot`、`Set` 和常量（`k_LionSleeps`、`k_QueenFrom/To`、`k_WildcatFrom/Flee`、`k_TruckAt`、`k_LionSetDown`）。
- 字符串从 `git show 8023bfee:Assets/_Project/Localization/Source/Ch5.tsv` 拿：`ch5_spk_queen`、`ch5_queen_001..009`、`ch5_tin_007..012`、`ch5_sc_008`、`ch5_sc_009`、`ch5_sc_009b`、`ch5_dor_013..016`、`ch5_lion_006..009`、`ch5_narr_fled`、`ch5_narr_lion_asleep`、`ch5_obj_wildcat`、`ch5_obj_watch`、`ch5_prompt_wildcat`、`ch5_hint_wildcat`。只拿这些 key，不要整张表还原：用户在 story_editor 里改过的字不能丢。`ch5_end_1`、`ch5_end_2`、`ch5_narr_carry` 改写过，要配回去。
- 美术没删：`OzProps5.BuildWildcat`、`BuildMouse`、`BuildMouseTruck`、`BuildWhistle` 和模型（ART-171、171b、172）都在，只是场景不再调用；`Scurry.cs` 也留着。
- 抓尾巴（`ch5_obj_tail`、`ch5_prompt_tail`、`ch5_hint_tail`、`ch5_lion_004`）是另一件事，用户明确否定（N-46），不恢复：狮子在水里用头和身体推木筏。

**影响：** 第六章和成就的文字里没有田鼠（`Ch6.tsv`、`UI.tsv` 已查）。原著第十四章他们在温基国迷路时，靠哨子叫来田鼠，女王告诉多萝西金帽能召飞猴。做到那段时要另想办法（原著里帽子衬里写着咒语，多萝西可以自己读到），`docs/chapters/ch7_plan.md` 已加注。第七章狼和乌鸦的“温和处理”原本以野猫为先例，现在没有这个先例了，仍要用户点头。

## 木筏站位（N-42，2026-11-04）

木筏 4.5 x 6.4 x 0.4 m（宽、长、高），原点在底面中心，船头 +z。已换成建模会话的 `SM_Raft`（ART-233，2026-11-05），碰撞自建，核对见 `docs/reviews/ch5-raft-20261105/README.md`，尺寸不变。

| 谁 | 本地 x, z | 占地 |
|---|---|---|
| 多萝西 | -0.2, 0.9 | 约 0.5 x 0.5 |
| 托托 | 0.75, 0.5 | 约 0.3 x 0.6 |
| 稻草人 | -1.72, 2.3 | 约 0.6 x 0.5，撑杆在筏外 0.12 m |
| 铁皮人 | 1.72, 2.3 | 约 0.6 x 0.5，撑杆在筏外 0.12 m |
| 狮子 | 0, -1.75 | 约 0.8 x 2.6 |

## 第四轮改动（2026-11-05）

上岸点 (62, 14.8)，鹳出现 x 50，稻草人放下 (42, 16.2)，困意 x 37 到 x 26，托托 (31, 18)。花田路已删。花田 |x|<91、z 到 87，88/m²，分层见 `docs/reviews/ch5-round4-20261104/README.md`。上下筏都跑着走，不瞬移。
