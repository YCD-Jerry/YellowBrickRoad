# 第二章 · 稻草人 / Chapter Two · The Scarecrow

> 原著：L. Frank Baum, *The Wonderful Wizard of Oz* (1900)，第三章 "How Dorothy Saved the Scarecrow"，结尾借第四章 "The Road Through the Forest" 的开头。公有领域（Project Gutenberg #55）。英文标 **原著** 的句子直接引用原文（个别处删节）；中文全部是我们自己的翻译，不用任何已出版译本。1939 年电影的任何东西都不用。
>
> 字符串表：`Assets/_Project/Localization/Source/Ch2.tsv`（键名前缀 `ch2_`）。流程：`Scripts/Narrative/Ch2Director.cs`。场景：`Scripts/Editor/Ch2Builder.cs` → `YBR/Build/Chapter 2 (The Scarecrow)`。

## 一句话

多萝西和托托沿黄砖路穿过芒奇金人的田野，救下挂在玉米地杆子上的稻草人；岔路口的路标倒了，"没有脑子"的稻草人随口说的每一句都是线索。选对路以后，他说："真走运，我要是有脑子就好了。"——主题第一次出现：**他想要的东西，他早就有了。**

## 结构（和第一章一样）

标题卡 → 开场旁白两页 → 可玩 → 结尾旁白三页 → "第二章 · 完" → 回地图（解锁第三章的入口）。

| 步 | 玩家做什么 | 镜头与规则 |
|---|---|---|
| 2-0 | 标题卡、开场旁白 | 黑场；旁白页按空格翻 |
| 2-1 | 沿黄砖路往北走，路边有井、干草堆、鞠躬的芒奇金人三处细节 | 自由走，台词用 `Musing` 自动推进；镜头永远是玩家的 |
| 2-2 | 走近玉米地：乌鸦飞走，稻草人眨眼、点头，按 F 和他说话 | 对话时多萝西站住（`SetPlayerControl(false)`），镜头仍可转 |
| 2-3 | **按住 F** 助力稻草人重回地面 | **本章记一辈子的镜头（2026-11-03）**：他滑下杆子，瘫成一堆，抬头两边看，抖着站起来，张着手臂学走路，绊一下，走稳；音乐停到他走稳才回来，玉米地跟着起一阵风。没有旁白，不抢镜头。之后托托低吼，篮子交给他拿 |
| 2-4 | 和稻草人一起走到岔路口 | 稻草人用 NavMesh 跟随（和托托一样的 `CompanionFollower`） |
| 2-5 | 路标倒了；稻草人"帮不上忙"，但给出两条线索；选一条路 | 选错：托托叫、稻草人温柔提示，绕回来再选；**没有失败** |
| 2-6 | 选对后主题句；走到森林边缘 | 结尾旁白、章末卡、回地图 |

线索设计：对的那条路砖更黄（另一条是褪色、缺砖的旧路）；乌鸦刚才朝错的那条路的方向飞走了（"乌鸦从来不往那边飞"）。

## 剧本

格式：`键 ｜ 说话人 ｜ 中文 ｜ English`。标 **原著** 的英文引自原文。

### 2-0 标题与开场

- `ch2_title` ｜ — ｜ 第二章 · 稻草人 ｜ Chapter Two · The Scarecrow
- `ch2_intro_1` ｜ 旁白 ｜ 太阳明亮，鸟儿唱得很甜。一个小女孩被突然卷出自己的国家，放到一片陌生的土地上，照理说该很难过，可多萝西心里并没有你想的那么难过。 ｜ **原著** The sun shone bright and the birds sang sweetly, and Dorothy did not feel nearly so bad as you might think a little girl would who had been suddenly whisked away from her own country and set down in the midst of a strange land.
- `ch2_intro_2` ｜ 旁白 ｜ 路两边是整整齐齐的篱笆，涂着淡淡的蓝色；篱笆那边，是一片片长得满满的庄稼和菜地。看得出来，芒奇金人是很好的农夫。 ｜ **原著** There were neat fences at the sides of the road, painted a dainty blue color, and beyond them were fields of grain and vegetables in abundance. Evidently the Munchkins were good farmers and able to raise large crops.

### 2-1 田野（自由走，自动推进）

- `ch2_dor_001` ｜ 多萝西 ｜ 托托，这儿的篱笆全是蓝色的！ ｜ Toto, every fence here is blue!
- `ch2_narr_blue` ｜ 旁白 ｜ 芒奇金人的房子都是圆的，顶上是个大圆顶，全涂成了蓝色。在这个东方的国度里，蓝色是大家最喜欢的颜色。 ｜ **原著** The houses of the Munchkins were odd-looking dwellings, for each was round, with a big dome for a roof. All were painted blue, for in this country of the East blue was the favorite color.
- 走近井 `ch2_dor_002` ｜ 多萝西 ｜ 这口井也是蓝的。真想知道，打上来的水是不是也是蓝的。 ｜ Even the well is blue. I wonder if the water comes up blue too.
- 走近干草堆 `ch2_dor_003` ｜ 多萝西 ｜ 干草堆得像小山一样。他们一定收了好多好多庄稼。 ｜ The hay is piled up like little hills. They must have grown an awful lot.
- 走近小屋 `ch2_dor_004` ｜ 多萝西 ｜ 有人从屋里出来，朝我们鞠躬呢。托托，我们也点点头吧。 ｜ Someone's come out of the house to bow to us. Let's nod back, Toto.（原著：people came out to look at her and bow low as she went by）

### 2-2 玉米地

- 走到玉米地旁 `ch2_narr_corn` ｜ 旁白 ｜ 篱笆那边是一大片玉米地。不远处，一个稻草人高高地挂在杆子上，守着熟了的玉米，不让鸟儿来吃。 ｜ **原著** There was a great cornfield beyond the fence, and not far away she saw a Scarecrow, placed high on a pole to keep the birds from the ripe corn.
- 乌鸦被托托吓飞（朝错路的方向飞） `ch2_dor_005` ｜ 多萝西 ｜ 嘘，托托，别叫。你把乌鸦全吓跑啦。 ｜ Hush, Toto, don't bark. You've frightened all the crows away.
- 按 F 看稻草人 → `ch2_narr_face` ｜ 旁白 ｜ 他的头是一只塞满稻草的小布袋，上面画着眼睛、鼻子和嘴巴。一顶芒奇金人的旧尖帽子戴在头上，身上是一套褪了色的蓝衣服，里面也塞满了稻草。 ｜ **原著** Its head was a small sack stuffed with straw, with eyes, nose, and mouth painted on it to represent a face. An old, pointed blue hat, that had belonged to some Munchkin, was perched on his head, and the rest of the figure was a blue suit of clothes, worn and faded, which had also been stuffed with straw.
- 他眨眼、点头 → `ch2_dor_006` ｜ 多萝西 ｜ 托托，你看见了吗？他……朝我眨眼了！堪萨斯的稻草人可从来不眨眼。 ｜ Toto, did you see that? He... he winked at me! None of the scarecrows in Kansas ever wink.（原著：none of the scarecrows in Kansas ever wink）
- `ch2_sc_001` ｜ 稻草人 ｜ 你好呀。 ｜ **原著** Good day.
- `ch2_dor_007` ｜ 多萝西 ｜ 是你在说话吗？ ｜ **原著** Did you speak?
- `ch2_sc_002` ｜ 稻草人 ｜ 当然啦。你好吗？ ｜ **原著** Certainly. How do you do?
- `ch2_dor_008` ｜ 多萝西 ｜ 我很好，谢谢你。你好吗？ ｜ **原著** I'm pretty well, thank you. How do you do?
- `ch2_sc_003` ｜ 稻草人 ｜ 我不太好。白天黑夜都挂在这上面吓乌鸦，实在太无聊了。 ｜ **原著** I'm not feeling well, for it is very tedious being perched up here night and day to scare away crows.
- `ch2_dor_009` ｜ 多萝西 ｜ 你不能下来吗？ ｜ **原著** Can't you get down?
- `ch2_sc_004` ｜ 稻草人 ｜ 不能，这根杆子从我背后插进去了。要是你肯帮我一把，让我重回地面，我会非常感激你。 ｜ No, for this pole is stuck up my back. If you will please help me back to the ground, I shall be greatly obliged to you.（改自原著 "If you will please take away the pole"：不写多萝西的具体动作，见下注）

### 2-3 放他下来（按住 F）

- （落地旁白 `ch2_narr_lift` 2026-11-03 删除：他自己走给玩家看，`ScarecrowFirstSteps`）
- `ch2_sc_005` ｜ 稻草人 ｜ 太感谢你了。我觉得自己像个新人了。 ｜ **原著** Thank you very much. I feel like a new man.
- `ch2_sc_006` ｜ 稻草人 ｜ 你是谁呀？你要去哪儿？ ｜ **原著** Who are you? And where are you going?
- `ch2_dor_010` ｜ 多萝西 ｜ 我叫多萝西。我要去翡翠城，请伟大的奥兹送我回堪萨斯。 ｜ **原著** My name is Dorothy, and I am going to the Emerald City, to ask the Great Oz to send me back to Kansas.
- `ch2_sc_007` ｜ 稻草人 ｜ 翡翠城在哪儿？奥兹又是谁？ ｜ **原著** Where is the Emerald City? And who is Oz?
- `ch2_dor_011` ｜ 多萝西 ｜ 怎么，你不知道吗？ ｜ **原著** Why, don't you know?
- `ch2_sc_008` ｜ 稻草人 ｜ 不知道。我什么都不知道。你看，我是稻草塞的，一点脑子也没有。 ｜ **原著** No, indeed. I don't know anything. You see, I am stuffed, so I have no brains at all.
- `ch2_dor_012` ｜ 多萝西 ｜ 哦……真为你难过。 ｜ **原著** Oh, I'm awfully sorry for you.
- `ch2_sc_009` ｜ 稻草人 ｜ 你觉得，要是我跟你一起去翡翠城，奥兹会给我一个脑子吗？ ｜ **原著** Do you think, if I go to the Emerald City with you, that Oz would give me some brains?
- `ch2_dor_013` ｜ 多萝西 ｜ 我说不准。不过你愿意的话，就跟我一起走吧。就算奥兹不给你脑子，你也不会比现在更糟呀。 ｜ **原著** I cannot tell, but you may come with me, if you like. If Oz will not give you any brains you will be no worse off than you are now.
- `ch2_sc_010` ｜ 稻草人 ｜ 说得对。 ｜ **原著** That is true.
- 托托对他低吼 → `ch2_dor_014` ｜ 多萝西 ｜ 别在意托托，他从来不咬人。 ｜ **原著** Don't mind Toto. He never bites.
- `ch2_sc_011` ｜ 稻草人 ｜ 哦，我不怕。他咬不坏稻草。让我来提篮子吧，我不会累的。 ｜ **原著** Oh, I'm not afraid. He can't hurt the straw. Do let me carry that basket for you. I shall not mind it, for I can't get tired.

### 2-4 / 2-5 岔路口

- `ch2_dor_015` ｜ 多萝西 ｜ 路标被风吹倒了……哪一条才是去翡翠城的路呢？ ｜ The signpost has blown down... Which road goes to the Emerald City?
- `ch2_sc_012` ｜ 稻草人 ｜ 我没有脑子，帮不上忙。 ｜ I have no brains, so I can't help.
- 线索一 `ch2_sc_013` ｜ 稻草人（看着对的那条） ｜ 不过……你看那边的砖，是不是比这边的更黄一点？ ｜ Though... look, aren't the bricks over that way a little yellower than these?
- 线索二 `ch2_sc_014` ｜ 稻草人 ｜ 乌鸦从来不往那边飞。它们说那边有一座亮得晃眼的绿色城，一粒玉米都没有。 ｜ The crows never fly that way. They say there's a green city over there so bright it hurts their eyes, and not one kernel of corn.
- `ch2_dor_016` ｜ 多萝西 ｜ 那我们去看看。 ｜ Then let's go and see.
- 选错（走出 28 米，2026-11-02 用户要旧路更能误导） `ch2_hint_wrong` ｜ 稻草人 ｜ 咦，这边的砖越走越少……倒像是回农场的路。我们回去看看另一条？ ｜ Hm, the bricks are thinning out this way... it looks more like the road back to a farm. Shall we go back and try the other one?
- 选对（走出 8 米） **主题句** `ch2_sc_015` ｜ 稻草人 ｜ 真走运！我要是有脑子就好了。 ｜ What luck! If only I had brains.
- `ch2_dor_017` ｜ 多萝西 ｜ 走吧，稻草人。托托，快来！ ｜ Come on, Scarecrow. Toto, come along!

### 2-6 森林边缘与结尾

- `ch2_sc_016` ｜ 稻草人 ｜ 路要是进了森林，就一定会从森林里出来。翡翠城在这条路的另一头，所以路通到哪儿，我们就走到哪儿。 ｜ **原著** If this road goes in, it must come out, and as the Emerald City is at the other end of the road, we must go wherever it leads us.
- `ch2_dor_018` ｜ 多萝西 ｜ 这谁都知道呀。 ｜ **原著** Anyone would know that.
- `ch2_sc_017` ｜ 稻草人 ｜ 当然。所以我才知道。要是得有脑子才想得出来，我就不会说了。 ｜ **原著** Certainly; that is why I know it. If it required brains to figure it out, I never should have said it.
- `ch2_end_1` ｜ 旁白 ｜ 走了几个钟头，路变得坑坑洼洼，稻草人常常被凸起的黄砖绊倒。他从来不会受伤，多萝西把他扶起来，他就和她一起笑自己的笨样子。 ｜ **原著**（删节）After a few hours the road began to be rough, and the Scarecrow often stumbled over the yellow bricks. It never hurt him, however, and Dorothy would pick him up and set him upon his feet again, while he joined her in laughing merrily at his own mishap.
- `ch2_end_2` ｜ 旁白 ｜ 这里的农庄不像后面那些照料得那么好。房子越来越少，果树也越来越少，越往前走，这片土地就越荒凉、越冷清。 ｜ **原著** The farms were not nearly so well cared for here as they were farther back. There were fewer houses and fewer fruit trees, and the farther they went the more dismal and lonesome the country became.
- `ch2_end_3` ｜ 旁白 ｜ 傍晚，他们来到一座大森林前。树长得又高又密，枝叶在黄砖路的上空交织在一起。 ｜ **原著** Toward evening they came to a great forest, where the trees grew so big and close together that their branches met over the road of yellow brick.
- `ch2_end_card` ｜ — ｜ 第二章 · 完 ｜ End of Chapter Two

### 目标、提示、按键

见 `Ch2.tsv` 的 `ch2_obj_*`、`ch2_hint_*`、`ch2_prompt_*`。互动键永远是 **F**；按住 F 的只有"助力稻草人重回地面"一处（1.8 秒）。

> **用词规定（用户 2026-10-28）**：本章所有文字（目标、提示、旁白、台词）都不写多萝西把稻草人"抱下来""拿掉杆子"这类具体动作，因为游戏里还做不出她真的把他弄下来的动作；只用"助力""帮一把""重回地面"这类说法。

## 场景布局（灰盒，Ch2Builder）

地形复用 `OzLand`（只调用不改）：原点附近平坦，东边 x≈10–15 有第一章那条小溪的河道，所以小溪照样有水，黄砖路在它西边与它平行北上。

- 黄砖路从南（z=-46）往北到岔路口（0, 14）；对的那条继续向北偏东到森林边（3, 47），砖是鲜黄的 Blender 模块；错的那条先向西北，再沿场地内圈绕到西边（-42, -2），约 75 米（2026-11-02 加长），是越走越稀的旧砖，直接铺在草地上，两旁 5 米没有树、石头和杂物，看着就像正路；尽头是西边那户农家的篱笆和关着的门（实心），稻草人说一句 `ch2_sc_dead_end`，走到头的成就不变。路标倒在两条路中间（-1.2, 20.5），不再横在旧路上。
- 玉米地在路西侧 x∈[-16.5,-3.3]，z∈[-14,11]（2026-11-03 扩大），蓝篱笆围着，朝路的一边开口；稻草人在（-8, 1）的杆子上，面朝路，四周半径 4 米的空地；三只乌鸦停在他旁边的玉米上。
- 路边细节：井（z≈-36）、干草堆（路东篱笆缺口，z≈-30…-25）、圆顶小屋（-24, 22 的平地，用第一章的 Blender 模型）和另一座在（16, -32）；蓝篱笆一段段沿路。
- 森林边缘：z 44–48 一排密树（Quaternius 树包）。

碰撞体：稻草人（胶囊，运动学刚体）、杆子、篱笆、路标、井、干草堆、树干、小屋**实心**；玉米、草、花、散砖、乌鸦**不实心**。动态物体（稻草人、乌鸦）在 Ignore Raycast 层，NavMesh 不绕它们烘。

## 之后要换的东西

- 稻草人、乌鸦换 Tripo 模型（ART-132、ART-133），走路要比多萝西"软"（PRD 角色表）。
- 路标、井、篱笆、玉米换成现成 CC0 或 Tripo 道具。
- 插画页：N2_Intro、N2_End1-3（ART 队列待下单）。
- 章节标题字 `ch_title_2`（GPT 字图）。

## 画面三机位对照，第一轮（2026-10-27 夜，"沿着黄砖路"会话）

按 `docs/REFERENCE_SAC.md` C 节，用灰盒现状对照总览参考图 ART-137（`SourceArt/concept/ART-137_ch2_cornfield_overview_v1.png`）。三机位：远景（路南斜俯视玉米地和岔路口）、剧情（路上看杆上的稻草人）、近景（路边石井和篱笆）。脚本 `D:/GameDev/_eval/ch2_look_shots.cs`，图在 `docs/reviews/ch2-look-20261027/`（并排图 `ch2_look_compare.jpg`）。

差距，按影响大小排：

1. **玉米地太稀、太假**：现在是一根根方块秆子加黄色小方块，稀疏成排，能一眼看穿；参考图是密不透风、比人高的玉米，宽叶下垂、穗子金黄。要换成现成的玉米模型（按新规，道具走 Tripo 或 CC0 包），排得密到看不见地面。
2. **田野空**：参考图里路两边是一块块庄稼地、篱笆下成排向日葵、花坛、圆石；我们除了玉米地全是同一种草地。可以直接复用第一章的做法（麦田 `OzWheat`、向日葵、篱笆沿路），等 Tripo 版向日葵和篱笆到了自动换上。
3. **天和远景**：远景镜头的地平线有一条灰绿色的雾带，天也偏灰；参考图是透亮的蓝天、大朵白云、远处起伏的山丘、柏树和几座蓝顶小屋。第二章还没做第一、三章那轮 B16 画面调整（硬阳光、几乎无雾、环境光抬高），下一轮先做这个，成本最低、收效最大。
4. **石井和干草堆是方块**：参考是石砌井身、木架、瓦顶、吊桶；干草堆现在是一个橙色方块。都进 Tripo 道具清单（不自己建模）。
5. **稻草人和乌鸦**是方块占位，等 ART-132/133 的 Tripo 模型，不在这一轮改。
6. **整体色调**：我们偏冷偏绿，参考是暖金色（色板：金黄、米白、橄榄绿、蓝、棕）。B16 调光之后再看要不要加一点暖色滤镜。

能保持的：蓝篱笆颜色对、黄砖路的颜色和弯度对、圆顶蓝屋的位置和比例对、草地的密度和野花够。

下一轮顺序：① B16 画面调整（灯光和后期，照第三章 `ForestLight` 那套参数）→ ② 路边加麦田和向日葵 → ③ 玉米、石井、干草堆进 Tripo 清单（告诉总指挥）→ ④ 换完再出三机位第二轮。

## 画面第二轮（2026-10-27 夜，"沿着黄砖路"会话）

改了什么（`Ch2Builder`；第一章的向日葵、篱笆一节、麦田材质提成了共用函数 `PlaceSunflower`、`FenceBay`、`OzWheatMaterial`，第一章画面不变）：

- **调光**：沿用第一章 `OzLight`/`OzPost`（B16：近白硬阳光、雾 0.004 淡蓝、对比 18、无暖滤镜），再加 `Ch2Afternoon`：太阳压低到 38°、偏暖 (1, 0.92, 0.78)，环境光地平色略暖。黄昏前的下午。
- **田野**（`BuildCh2Fields`）：四块麦田（`k_Ch2Wheat`，GrassField + OzWheat，不实心）、靠路一边各一排蓝篱笆（第一章的篱笆节，实心）；路边篱笆背后和两座小屋周围成排向日葵（不实心）；小屋门口、石井旁、路边几处花坛（不实心）；路边圆石（实心，按包围盒加胶囊）；地界内一圈远林（半径 52–64 m，树干实心），地平线不再是空地边缘。
- **玉米更密**：0.6 × 0.7 m 一株，看不太到地面。

Tripo 原位替换用的占位物（都放在根物体下，原点在底面中心，正面朝 +z；Tripo 版放到 `Assets/_Project/Art/Environment/Ch2/<名字>.fbx`，贴图 `T_<去掉 SM_ 的名字>_BaseColor.png`，生成器会自动用它）：

| 名字 | 尺寸（宽 × 高 × 深） | 碰撞体 | 用在 |
|---|---|---|---|
| `SM_CornStalk` | 约 0.9 × 1.9 × 0.9 m（一株：秆、两片叶、一个穗），场景里再乘 0.85–1.05 | 无（走得进去） | 玉米地，约 380 株 |
| `SM_StoneWell` | 约 1.7 × 2.2 × 1.4 m（井圈直径 1.4、高 0.8；顶棚宽 1.7）；Tripo 版 2.06 × 2.2 × 1.75 m | 模型根上按包围盒算的胶囊（`AddBoundsCapsule`，宽度 0.95；Tripo 版半径约 0.83、高 2.2） | 路边 (3.2, -36) |
| `SM_Haystack` | 1 × 0.8 × 1 m 的圆顶（Tripo 版 1.1 × 0.8 × 1.1 m 的尖顶草垛），场景里按 1.8–2.7 倍放大（最高约 2.2 m） | 根上的球（中心高 0.2、半径 0.55，随缩放） | 路东篱笆缺口 (7–9, -30…-25) 三座 + 农家门口一座 |
| `SM_FarmhouseBlue` | 约 5 × 4.4 × 5 m（墙 4.4 见方、高 2.6；蓝顶 5 见方、高 1.8），门朝 +z | 根上的盒子 5 × 4.4 × 5 m | 远处四座（半径约 48 m，门朝场地中央），各配六株向日葵 |

三机位同机位 before/after：`docs/reviews/ch2-look-20261027/round2_before_after.jpg`。

结论：

- 远景：地平线从灰绿空地变成一圈树林，左边有了金色麦田，路边有圆石；色调更暖、更通透，接近 ART-137 的"晴朗下午"。还差：参考图远处有起伏山丘和更多蓝顶小屋，天上有大朵白云（天空盒没有云）。
- 剧情：玉米更密、背景是远林；但玉米和稻草人仍是方块，这一张离参考最远，等 Tripo。
- 近景：井后有了向日葵、花坛和麦田、蓝篱笆，层次够了；井本身仍是灰圆柱，等 Tripo。
- 下一轮：天空加云（所有章节通用，需要和总指挥商量共用的天空材质）；远处加两三座蓝顶小屋和缓坡；Tripo 的玉米、石井、干草堆、稻草人到了之后再出第三轮。

## 画面第三轮（2026-10-28，"沿着黄砖路"会话）

- **天空加云**：新共用文件 `Scripts/Editor/OzClouds.cs`（`OzClouds.Build(parent, seed, radius, height, count)`），扁球拼成的积云，离地 60–80 m、半径约 200 m 一圈，不实心、不投不接阴影、在 Ignore Raycast 层。程序天空 `OzSky.mat` 没动。第一、二、三章各调用一次（第四章等它的会话交付后再加）。抬头看的效果：`docs/reviews/sky-clouds-20261028/ch1_sky_up.jpg`。
- **远处四座蓝顶农舍**：`SM_FarmhouseBlue` 方块占位（尺寸见上表），半径约 48 m，门朝场地中央，各配六株向日葵；实心。
- 同机位对照：`docs/reviews/ch2-look-20261027/round3_before_after.jpg`。剧情机位终于有了参考图那样的白云；远景的天被树林挡住，云在抬头时才看得到。剩下的差距都在等 Tripo：玉米、稻草人、乌鸦、石井、干草堆、远处农舍。

## Tripo 石井和干草堆接线（2026-10-28，"第二章"会话）

- `SM_StoneWell`（ART-147，2.06 × 2.2 × 1.75 m）和 `SM_Haystack`（ART-148，1.1 × 0.8 × 1.1 m）由 `Ch2Prop` 按路径自动替换，尺寸、朝向正确，材质 `Ch2_StoneWell` / `Ch2_Haystack` 在磁盘上带 `_BaseMap`。
- 碰撞体：井改成按包围盒算的胶囊（半径约 0.83、高 2.2，实心）；干草堆的球贴合尖顶草垛（中心 0.2、半径 0.55，随缩放，实心）。
- 干草堆 0.8 m 是模型本身的高度（和占位圆顶一样），场景里本来就按倍数放大；这次放大到 2.7 / 2.0 / 1.8 倍（最高约 2.2 m，比多萝西高，像"小山"）。
- 原来的位置 (-5.5, -24) 被路西的篱笆穿过、又被篱笆后的向日葵挡住，搬到路东篱笆的缺口 (7–9, -30…-25)，从路上一眼看得到；导演的 `Hay` 点留在 (5.5, -27)，离路约 6 m，触发距离 7 m 不变。
- 第一章改了 `FenceBay`（顺坡倾斜）后，四块麦田的篱笆都贴地；东北那块麦田的篱笆原来横穿小溪，现在离小溪 2.8 m 以内的那几节不放。
- 截图 `docs/reviews/ch2-tripo-props-20261028/`（`sheet.jpg`：井两张、干草堆两张）。没有试玩。

## P-1 审计（2026-11-03，"第二章"会话）

光和天换成第一章的（`Ch1Horizon`、曝光 0.16、饱和 14、花粉），`Ch2Afternoon` 删除。魔法回应是 `CornField`：玉米向两边让开她和玩家的视线，稻草人走稳时起一阵风。问题表和占位清单见 `docs/reviews/audit-ch2-20261103/README.md`。
