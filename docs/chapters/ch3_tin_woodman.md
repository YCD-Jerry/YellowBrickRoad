# 第三章 · 铁皮人 / Chapter Three · The Tin Woodman

> 原著：L. Frank Baum, *The Wonderful Wizard of Oz* (1900)。主体是第五章 "The Rescue of the Tin Woodman"；开场借第四章 "The Road Through the Forest" 的结尾（进森林）；"踩到甲虫哭到生锈"在第六章 "The Cowardly Lion" 的开头。公有领域（Project Gutenberg #55）。英文标 **原著** 的句子直接引用原文（个别处删节、合并）；中文全部是我们自己的翻译，不用任何已出版译本。1939 年电影的任何东西都不用（铁皮人是原著的锡皮樵夫：全身锡皮、关节铆接、漏斗帽、斧头；没有电影的油壶帽和鼓肚子造型）。
>
> 字符串表：`Assets/_Project/Localization/Source/Ch3.tsv`（键名前缀 `ch3_`）。流程：`Scripts/Narrative/Ch3Director.cs`。场景：`Scripts/Editor/Ch3Builder.cs` → `YBR/Build/Chapter 3 (The Tin Woodman)`。

## 一句话

多萝西、托托和稻草人走进幽暗的森林，循着呻吟声找到举着斧头、锈住一年多的铁皮人；从小木屋门口的长椅上拿到油壶，依次给他的脖子、手臂、腿上油，听他讲自己怎样一块块变成锡皮、"失去了心"。他加入队伍，砍开挡路的树枝；却因为踩死一只甲虫哭到下巴生锈，玩家再给他上一次油——**一个说自己没有心的人，为一只甲虫哭了。** 走出森林，回头望一眼。"路还很长，但她已经不是一个人了。"未完待续。

## 改编说明

- 原著里他们先在小木屋过夜，第二天早上才听见呻吟；游戏里把"住过小木屋"省去，呻吟声直接把玩家引到铁皮人，铁皮人用眼神指向小木屋。
- 原著里他能说话，只是动不了；按 PRD 3-1，游戏里他在脖子上油之前只能"嗯嗯"哼，脖子一上油就说出原著的台词。
- 取油壶：PRD 给了两个选项（稻草人托多萝西，或托托闻出来）。这里选"多萝西把稻草人举起来够架子"——他轻（第二章："being stuffed with straw, it was quite light"），按住 F 一个互动点就够。
- 上油顺序按原著：脖子 → 手臂 → 腿（PRD 写的"下巴"是第六章眼泪锈住的地方，放在 3-6）。
- 第六章里是稻草人从篮子里抓油壶给他下巴上油，狮子在场；v1 没有狮子，游戏里由玩家上油，稻草人喊"快拿油壶"。
- 远眺翡翠城、绿光一闪的过场 2026-10-28 用户决定挪到第四章结尾；地图上第四章入口仍是"敬请期待"。

## 结构（和第二章一样）

标题卡 → 开场旁白两页 → 可玩 → 走出森林直接接第四章（2026-11-03 用户删了抒情结尾）→ 回地图（`GameSettings.CompleteChapter(3)`，第四章入口仍锁定）。

| 步 | 玩家做什么 | 镜头与规则 |
|---|---|---|
| 3-0 | 标题卡、开场旁白 | 黑场；旁白页按空格翻 |
| 3-1 | 沿黄砖路往北走，听见呻吟；在路西边有阳光的空地找到铁皮人，按 F 看一看 | 自由走，路上的台词用 `Musing` 自动推进；对话时多萝西站住（`SetPlayerControl(false)`），镜头永远是玩家的 |
| 3-2 | 他的眼睛瞟向小木屋；门关着，油壶在门口长椅上；**按 F** 拿起 | 多萝西拿起油壶 |
| 3-3 | 依次给**脖子、手臂、腿**上油（三个互动点，各按住 F） | 每上一处他多说一点、多动一点：转头 → 放下斧头 → 原地踏步；腿上好后他加入（NavMesh 跟随） |
| 3-4 | 听他的故事 | 六页旁白，每页一格 GPT 漫画；脑子还是心的小争论 |
| 3-5 | 一起往北；两棵树横在路上，玩家操控铁皮人走过去，按 F 各砍一下（先近后远；按 F 后他先走到树干旁，N-56） | 只有看得见的树干是实心的，砍一棵少一个（N-8） |
| 3-6 | 走出森林 | 雾随她北行渐散；到出口直接进下一章，不停、不回望、没有结尾页 |

## 剧本

格式：`键 ｜ 说话人 ｜ 中文 ｜ English`。标 **原著** 的英文引自原文，括号里是章号。

### 3-0 标题与开场

- `ch3_title` ｜ — ｜ 第三章 · 铁皮人 ｜ Chapter Three · The Tin Woodman
- `ch3_intro_1` ｜ 旁白 ｜ 树长得又高又密，枝叶在黄砖路的上空交织在一起。树下几乎是黑的，树枝把白天的光都挡住了。可旅人们没有停下，一直往森林里走。 ｜ **原著（IV）** The trees grew so big and close together that their branches met over the road of yellow brick. It was almost dark under the trees, for the branches shut out the daylight; but the travelers did not stop, and went on into the forest.
- `ch3_intro_2` ｜ 旁白 ｜ 夜里，他们在路边一间空木屋里歇了脚。第二天早上，阳光从树叶的缝隙里漏下来。托托早就跑出去追小鸟和松鼠了。 ｜ They spent the night in an empty cottage by the road. In the morning the sun came shining down through the trees, and Toto had long been out chasing birds and squirrels.（改自原著 V："When Dorothy awoke the sun was shining through the trees and Toto had long been out chasing birds around him and squirrels."）

### 3-1 森林与呻吟声

- `ch3_dor_002` ｜ 多萝西 ｜ 那是什么？ ｜ **原著（V）** What was that?
- `ch3_sc_002` ｜ 稻草人 ｜ 我想不出来。不过我们可以过去看看。 ｜ **原著（V）** I cannot imagine, but we can go and see.
- 找的时候每隔几秒 `ch3_groan_line` ｜ 呻吟声 ｜ 嗯……嗯嗯…… ｜ Mmm... mmmh...
- `ch3_dor_003` ｜ 多萝西 ｜ 是你在呻吟吗？ ｜ **原著（V）** Did you groan?
- `ch3_tin_hum_1` ｜ 铁皮人 ｜ 嗯嗯。 ｜ Mm-hm.
- `ch3_dor_004` ｜ 多萝西 ｜ 他想说话，可是嘴张不开。你看，他的关节全锈住了。 ｜ He's trying to speak, but his mouth won't open. Look, his joints are all rusted.
- `ch3_sc_003` ｜ 稻草人 ｜ 他在看什么？他的眼睛一直往那边瞟。 ｜ What is he looking at? His eyes keep going that way.
- `ch3_dor_005` ｜ 多萝西 ｜ 那是我们昨晚住的小木屋。他是想让我们去那儿吗？ ｜ That's the cottage where we slept. Does he want us to go there?
- `ch3_tin_hum_2` ｜ 铁皮人 ｜ 嗯！嗯嗯！ ｜ Mm! Mm-hm!

### 3-2 小木屋和油壶（按 F，2026-10-28 用户改：门封死、不进屋，油壶在门口长椅上）

- `ch3_dor_006` ｜ 多萝西 ｜ 油壶！一定是他的。 ｜ An oil-can! It must be his.

### 3-3 上油：脖子、手臂、腿

- `ch3_dor_008` ｜ 多萝西 ｜ 你的关节在哪儿？ ｜ **原著（V）** Where are your joints?
- `ch3_tin_hum_3` ｜ 铁皮人 ｜ 嗯……嗯…… ｜ Mmm... mm...
- `ch3_tin_001` ｜ 铁皮人 ｜ 是的，是我在呻吟。我已经呻吟了一年多，从来没有人听见，也没有人来帮我。 ｜ **原著（V）** Yes, I did. I've been groaning for more than a year, and no one has ever heard me before or come to help me.
- `ch3_tin_002` ｜ 铁皮人 ｜ 现在，请给我手臂的关节上油。 ｜ **原著（V）** Now oil the joints in my arms.
- `ch3_tin_003` ｜ 铁皮人 ｜ 真舒服啊。从我锈住那天起，我就一直把这把斧头举在半空，总算能把它放下来了。 ｜ **原著（V）** This is a great comfort. I have been holding that axe in the air ever since I rusted, and I'm glad to be able to put it down at last.
- `ch3_tin_004` ｜ 铁皮人 ｜ 现在，要是你再给我腿上的关节上油，我就完全好了。 ｜ **原著（V）** Now, if you will oil the joints of my legs, I shall be all right once more.
- `ch3_tin_005` ｜ 铁皮人 ｜ 要不是你们来了，我可能会永远站在这里。你们救了我的命。你们怎么会到这儿来？ ｜ **原著（V）** I might have stood there always if you had not come along; so you have certainly saved my life. How did you happen to be here?
- `ch3_dor_009` ｜ 多萝西 ｜ 我们要去翡翠城见伟大的奥兹。 ｜ **原著（V，删节）** We are on our way to the Emerald City to see the Great Oz.
- `ch3_tin_006` ｜ 铁皮人 ｜ 你们为什么想见奥兹？ ｜ **原著（V）** Why do you wish to see Oz?
- `ch3_dor_010` ｜ 多萝西 ｜ 我想让他送我回堪萨斯，稻草人想让他往自己脑袋里放一点脑子。 ｜ **原著（V）** I want him to send me back to Kansas, and the Scarecrow wants him to put a few brains into his head.
- `ch3_tin_007` ｜ 铁皮人 ｜ 你觉得……奥兹能给我一颗心吗？ ｜ **原著（V）** Do you suppose Oz could give me a heart?
- `ch3_dor_011` ｜ 多萝西 ｜ 嗯，我想可以吧。这跟给稻草人脑子一样容易。 ｜ **原著（V）** Why, I guess so. It would be as easy as to give the Scarecrow brains.
- `ch3_tin_008` ｜ 铁皮人 ｜ 说得对。那么，如果你们允许我加入，我也去翡翠城，请奥兹帮帮我。 ｜ **原著（V）** True. So, if you will allow me to join your party, I will also go to the Emerald City and ask Oz to help me.
- `ch3_sc_006` ｜ 稻草人 ｜ 一起来吧！ ｜ **原著（V）** Come along!
- `ch3_dor_012` ｜ 多萝西 ｜ 有你在，我们都很高兴。 ｜ We'd be glad of your company.（原著：Dorothy added that she would be pleased to have his company）
- `ch3_tin_009` ｜ 铁皮人 ｜ 请把油壶放进你的篮子里。万一我淋了雨，又锈住了，我会非常需要它。 ｜ **原著（V）** Please put the oil-can in your basket. For if I should get caught in the rain, and rust again, I would need the oil-can badly.

### 3-4 他的故事（六格漫画，2026-10-28 用户改：不要皮影戏，让 GPT 画漫画；`docs/chapters/ch3_comic_brief.md`）

上完腿的油，他就在原地讲。先一句 `ch3_tin_story`（我给你们讲讲我的故事吧），再六页旁白，每页一格漫画（`Art/Narration/N3_Story_1..6.png`，图没到时只显示字幕）+ 一行字幕 `ch3_story_1..6`，全部 **原著（V）**（删节）：樵夫的儿子 → 爱上芒奇金姑娘 → 老妇人求东方恶女巫给斧头下咒 → 斧头一次次滑脱、锡匠一块块换成锡 → 全身是锡、没有了心、不再爱姑娘 → 忘带油壶、大雨里锈住一年。

- `ch3_sc_007` ｜ 稻草人 ｜ 不管怎么说，我还是要脑子，不要心。一个傻瓜就算有了心，也不知道拿它怎么办。 ｜ **原著（V）** All the same, I shall ask for brains instead of a heart; for a fool would not know what to do with a heart if he had one.
- `ch3_tin_010` ｜ 铁皮人 ｜ 我要心。脑子不会让人快乐，而快乐是世界上最好的东西。 ｜ **原著（V）** I shall take the heart; for brains do not make one happy, and happiness is the best thing in the world.
- `ch3_dor_013` ｜ 多萝西 ｜ 我……我说不好谁对。走吧，我们一起去问问奥兹。 ｜ I... I can't tell which of you is right. Come on, let's go and ask Oz together.

### 3-5 挡路的树枝

- `ch3_tin_011` ｜ 铁皮人 ｜ 让我来。这是我的老本行。 ｜ Let me. This is my old trade.
- `ch3_sc_008` ｜ 稻草人 ｜ 真走运，有你跟我们一起走！ ｜ What luck to have you along!（原著：It was a bit of good luck to have their new comrade join the party）



### 3-6 走出森林（2026-11-03 用户：甲虫、下巴再锈和结尾的抒情段全部删除，走到出口直接进下一章）

- `ch3_end_card` ｜ — ｜ 未完待续 ｜ To be continued

### 目标、提示、按键

见 `Ch3.tsv` 的 `ch3_obj_*`、`ch3_hint_*`、`ch3_prompt_*`。互动键永远是 **F**；按住 F 的有：四次上油（各 1.2 秒）。

## 场景布局（灰盒，Ch3Builder）

地形复用 `OzLand`（只调用不改）：原点附近平坦，东边 x≈10–15 有小溪河道，所以小溪照样有水。整片地是森林：Quaternius 大树（Textured Trees 的 Tree/Birch/Pine，1.3–1.7 倍）密密地长在路两边，只在空地、小木屋和小溪边留空；z>38 树渐稀，z>46 没有树。

- 黄砖路从南（1, -46）往北到（1, 56），始终在 x∈[-2, 2]。
- 呻吟触发点（1, -14）；铁皮人在路西的空地（-7, -6），面朝路（东），身边一棵砍了一半的大树；空地上有两道"漏下来的阳光"（向下的聚光灯）。
- 小木屋（-10, 5），门朝东南对着铁皮人；门封死不能进（2026-10-28 用户），油壶放在门口长椅上（座面 0.70 m）。
- 挡路的树横在路上 z≈22；森林出口标记（0, 42）。挡路的歪树两棵（2026-10-28 用户：三棵多了一棵）。铁皮人的斧头走路时悬在背后、轻轻上下浮动（`Ch3AxeOnBack`，用户参照原神大剑）。
- 起点（1, -43），多萝西、托托、稻草人（提着篮子）。

碰撞体：铁皮人（胶囊 r0.32 h1.8，运动学刚体）、稻草人（胶囊 r0.3 h1.7，运动学刚体）、砍了一半的树、小木屋的墙、床、架子、挡路两棵树的树干（各一个按树皮实测粗细的胶囊，另加同样窄的 NavMesh 雕刻障碍，砍哪棵关哪棵；没有隐形墙，2026-11-03 N-8）、树干（胶囊）、灌木、石头**实心**；甲虫、眼泪、油壶、斧头、篮子、草、花、水**不实心**。动态物体（铁皮人、稻草人、甲虫、挡路树枝）在 Ignore Raycast 层，NavMesh（狗的代理类型，运行时烘焙）不绕它们烘；铁皮人的 NavMeshAgent 和 CompanionFollower 开始时关闭，腿上油后打开并跟随多萝西。

## 之后要换的东西

- 铁皮人换 Tripo 模型（ART-134），需要硬朗的机械感动作：锈住、逐段解锁、僵硬地走、砍、哭、检查关节。
- 小木屋和油壶换 Tripo 道具（ART-135）。
- 插画页：N3_Intro、N3_Story1-5、N3_End1-2；章节标题字 `ch_title_3`。
- 声音：呻吟声、关节的嘎吱声、油壶、斧头砍木头（PRD 第 9 节）。

## 画面第二轮（2026-10-28，"沿着黄砖路"会话）

第一轮结论是树荫里的草偏暗、树种少、小木屋是方块。这一轮：

- **树荫提亮，不加雾**：`ForestLight` 的三色环境光整体抬高（天 0.5/0.62/0.7、地平 0.47/0.58/0.38、地面 0.24/0.29/0.16），太阳阴影强度 1 → 0.8（边缘仍然硬，只是不再死黑），林地材质底色调亮到 (0.62, 0.68, 0.52)。
- **树种更多**：在 Quaternius 带贴图的橡树、白桦、松树之外，加进风格化包的 CommonTree_1–5（约两成），浅色叶子的橡树两成、黄叶白桦三成；路边 9 m 内仍不种低枝松树。
- **小木屋外壳改成占位**：墙、原木条、屋顶、屋脊、窗放在固定名字 `SM_WoodcutterCottage` 下（地板、床、架子、油壶、皮影幕、灯在外面，不受替换影响）。Tripo 版（ART-135）放到 `Assets/_Project/Art/Environment/Ch3/SM_WoodcutterCottage.fbx`，贴图 `T_WoodcutterCottage_BaseColor.png`，下次重建自动用上；方块的渲染关掉、碰撞体留着当墙。

`SM_WoodcutterCottage` 的尺寸（原点在地面中心，门朝 +z）：

| 部分 | 尺寸 |
|---|---|
| 墙体外框 | 5.2 × 2.9 × 5.2 m（墙厚 0.24） |
| 门洞 | 宽 1.5 m、高 2.3 m，在 +z 墙正中 |
| 屋顶板 | 6.1 × 0.2 × 6.1 m，顶面约 3.1 m |
| 屋脊 | 5.5 × 0.7 × 1.6 m，最高约 3.8 m |
| 窗 | 0.8 × 0.7 m，在 +x 墙、离地 1.7 m |
| 室内要留空的地方 | 后墙（-z）内侧左半边要平，挂皮影幕（2.2 × 1.3 m，中心离地 1.68 m）；后墙右边离地 2.08 m 有架子 |

碰撞体：墙、屋顶、地板实心（盒子）；Tripo 模型本身不加碰撞体。

三机位 before/after：`docs/reviews/ch3-look-20261028/before_after.jpg`。剧情机位（铁皮人和小木屋）树荫下的草从近黑变成能看清的深绿；远景树干颜色和树冠形状更杂了。还差：铁皮人和小木屋都是方块，等 Tripo（ART-134、ART-135）。

## 砍树之后（N-95，用户 2026-11-05）

砍完树往前先不要剧情，稻草人不用再带油罐。

- 不再说：`ch3_sc_008`（稻草人“真走运”）、`ch3_tin_009`（“请把油壶放进你的篮子里”）。两行都还在 `Ch3.tsv`。
- 恢复台词：`Ch3Director` 的 `m_WordsAfterTheChop` 打开就有 `ch3_sc_008`；`ch3_tin_009` 加回 `OilTheLegs` 的 `Talking`。
- 油壶：腿上完油后她把壶还给铁皮人，他收起来。隐藏成就时他再拿出来递给她。
- 还留着的不是剧情：目标“走出森林”、出口标记、雾渐散。

## 隐藏翡翠（N-90、N-152，用户定的位置）

小屋东墙外那个模型自带、插着斧头的木桩上，桩面上离斧头远的一侧。没有目标、标记和地图点，1.3 m 内才出 F。木桩实心（`ChoppingStump` 胶囊），翡翠不实心。N-90 时小屋后面多加的木墩已拆掉。图：`docs/reviews/ch3-review-20261105/n152_stump.png`。
