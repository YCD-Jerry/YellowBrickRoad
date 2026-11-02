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

标题卡 → 开场旁白两页 → 可玩 → 结尾旁白两页 → "未完待续" → 回地图（`GameSettings.CompleteChapter(3)`，第四章入口仍锁定）。

| 步 | 玩家做什么 | 镜头与规则 |
|---|---|---|
| 3-0 | 标题卡、开场旁白 | 黑场；旁白页按空格翻 |
| 3-1 | 沿黄砖路往北走，听见呻吟；在路西边有阳光的空地找到铁皮人，按 F 看一看 | 自由走，路上的台词用 `Musing` 自动推进；对话时多萝西站住（`SetPlayerControl(false)`），镜头永远是玩家的 |
| 3-2 | 他的眼睛瞟向小木屋；门关着，油壶在门口长椅上；**按 F** 拿起 | 多萝西拿起油壶 |
| 3-3 | 依次给**脖子、手臂、腿**上油（三个互动点，各按住 F） | 每上一处他多说一点、多动一点：转头 → 放下斧头 → 原地踏步；腿上好后他加入（NavMesh 跟随） |
| 3-4 | 听他的故事 | 六页旁白，每页一格 GPT 漫画；脑子还是心的小争论 |
| 3-5 | 一起往北；树枝挡路，按 F 请他砍开 | 他走到树枝前抡斧三下，树枝散开，路通了（碰撞体和 NavMesh 障碍一起关掉） |
| 3-6 | 他踩到甲虫，哭了，眼泪让下巴锈住；再上一次油 | 主题第二次出现："一个没有心的人，会为一只甲虫哭吗？" |
| 3-7 | 走出森林，回望一眼 | 雾随她北行渐散；大家回头看一眼森林，说两句；结尾旁白、"未完待续"、回地图（远眺翡翠城挪到第四章结尾，2026-10-28 用户） |

## 剧本

格式：`键 ｜ 说话人 ｜ 中文 ｜ English`。标 **原著** 的英文引自原文，括号里是章号。

### 3-0 标题与开场

- `ch3_title` ｜ — ｜ 第三章 · 铁皮人 ｜ Chapter Three · The Tin Woodman
- `ch3_intro_1` ｜ 旁白 ｜ 树长得又高又密，枝叶在黄砖路的上空交织在一起。树下几乎是黑的，树枝把白天的光都挡住了。可旅人们没有停下，一直往森林里走。 ｜ **原著（IV）** The trees grew so big and close together that their branches met over the road of yellow brick. It was almost dark under the trees, for the branches shut out the daylight; but the travelers did not stop, and went on into the forest.
- `ch3_intro_2` ｜ 旁白 ｜ 夜里，他们在路边一间空木屋里歇了脚。第二天早上，阳光从树叶的缝隙里漏下来。托托早就跑出去追小鸟和松鼠了。 ｜ They spent the night in an empty cottage by the road. In the morning the sun came shining down through the trees, and Toto had long been out chasing birds and squirrels.（改自原著 V："When Dorothy awoke the sun was shining through the trees and Toto had long been out chasing birds around him and squirrels."）

### 3-1 森林与呻吟声

- 自动推进 `ch3_dor_001` ｜ 多萝西 ｜ 托托，别跑远。这里的树又高又密，天好像都暗了一点。 ｜ Don't run off, Toto. The trees are so tall and thick here, it's as if the day had gone dim.
- `ch3_sc_001` ｜ 稻草人 ｜ 这些树长得真密。不过没关系，路还在我们脚下呢。 ｜ These trees do grow thick. But never mind, the road is still under our feet.
- 走到 z≈-14 `ch3_narr_groan` ｜ 旁白 ｜ 这时，附近传来一声低低的呻吟。 ｜ **原著（V）** Just then she heard a deep groan nearby.
- `ch3_dor_002` ｜ 多萝西 ｜ 那是什么？ ｜ **原著（V）** What was that?
- `ch3_sc_002` ｜ 稻草人 ｜ 我想不出来。不过我们可以过去看看。 ｜ **原著（V）** I cannot imagine, but we can go and see.
- 找的时候每隔几秒 `ch3_groan_line` ｜ 呻吟声 ｜ 嗯……嗯嗯…… ｜ Mmm... mmmh...
- 按 F 看他 → `ch3_narr_find` ｜ 旁白 ｜ 多萝西发现，有什么东西在一道从树缝间漏下来的阳光里闪闪发亮。她跑过去，又猛地停住，轻轻叫了一声。 ｜ **原著（V）** Dorothy discovered something shining in a ray of sunshine that fell between the trees. She ran to the place and then stopped short, with a little cry of surprise.
- `ch3_narr_tinman` ｜ 旁白 ｜ 一棵大树被砍了一半，树边站着一个人，双手高举着一把斧头，他全身都是锡皮做的。他的头、手臂和腿都用关节接在身体上，可他一动不动地站在那里，好像根本动不了。 ｜ **原著（V）** One of the big trees had been partly chopped through, and standing beside it, with an uplifted axe in his hands, was a man made entirely of tin. His head and arms and legs were jointed upon his body, but he stood perfectly motionless, as if he could not stir at all.
- `ch3_narr_toto` ｜ 旁白 ｜ 多萝西惊讶地看着他，稻草人也是。托托尖声叫着，朝那两条锡皮腿咬了一口，把牙都硌疼了。 ｜ **原著（V）** Dorothy looked at him in amazement, and so did the Scarecrow, while Toto barked sharply and made a snap at the tin legs, which hurt his teeth.
- `ch3_dor_003` ｜ 多萝西 ｜ 是你在呻吟吗？ ｜ **原著（V）** Did you groan?
- `ch3_tin_hum_1` ｜ 铁皮人 ｜ 嗯嗯。 ｜ Mm-hm.
- `ch3_dor_004` ｜ 多萝西 ｜ 他想说话，可是嘴张不开。你看，他的关节全锈住了。 ｜ He's trying to speak, but his mouth won't open. Look, his joints are all rusted.
- `ch3_sc_003` ｜ 稻草人 ｜ 他在看什么？他的眼睛一直往那边瞟。 ｜ What is he looking at? His eyes keep going that way.
- `ch3_dor_005` ｜ 多萝西 ｜ 那是我们昨晚住的小木屋。他是想让我们去那儿吗？ ｜ That's the cottage where we slept. Does he want us to go there?
- `ch3_tin_hum_2` ｜ 铁皮人 ｜ 嗯！嗯嗯！ ｜ Mm! Mm-hm!

### 3-2 小木屋和油壶（按 F，2026-10-28 用户改：门封死、不进屋，油壶在门口长椅上）

- 走近 `ch3_narr_cottage` ｜ 旁白 ｜ 小木屋的门关着。门口的长椅上，放着一只油壶。 ｜ The cottage door was shut. On the bench by the door stood an oil-can.
- `ch3_dor_006` ｜ 多萝西 ｜ 油壶！一定是他的。 ｜ An oil-can! It must be his.
- 按 F 拿起 → `ch3_sc_004` ｜ 稻草人 ｜ 快拿去给他上油吧。 ｜ Quick, take it to him.
- `ch3_dor_007` ｜ 多萝西 ｜ 拿到了。我们快回去给他上油。 ｜ Got it. Quick, let's go back and oil him.

### 3-3 上油：脖子、手臂、腿

- `ch3_dor_008` ｜ 多萝西 ｜ 你的关节在哪儿？ ｜ **原著（V）** Where are your joints?
- `ch3_tin_hum_3` ｜ 铁皮人 ｜ 嗯……嗯…… ｜ Mmm... mm...
- 脖子上油 → `ch3_narr_neck` ｜ 旁白 ｜ 她给脖子上了油。锈得实在太厉害，稻草人托住那颗锡皮脑袋，轻轻地左右转动，直到它灵活起来，他自己就能转头了。 ｜ **原著（V）** So she oiled it, and as it was quite badly rusted the Scarecrow took hold of the tin head and moved it gently from side to side until it worked freely, and then the man could turn it himself.（原著他说的是 "Oil my neck, first"）
- `ch3_tin_001` ｜ 铁皮人 ｜ 是的，是我在呻吟。我已经呻吟了一年多，从来没有人听见，也没有人来帮我。 ｜ **原著（V）** Yes, I did. I've been groaning for more than a year, and no one has ever heard me before or come to help me.
- `ch3_tin_002` ｜ 铁皮人 ｜ 现在，请给我手臂的关节上油。 ｜ **原著（V）** Now oil the joints in my arms.
- 手臂上油 → `ch3_narr_arms` ｜ 旁白 ｜ 多萝西给它们上了油，稻草人小心地把它们弯了又弯，直到锈全掉了，像新的一样。 ｜ **原著（V）** And Dorothy oiled them and the Scarecrow bent them carefully until they were quite free from rust and as good as new.
- `ch3_tin_003` ｜ 铁皮人 ｜ 真舒服啊。从我锈住那天起，我就一直把这把斧头举在半空，总算能把它放下来了。 ｜ **原著（V）** This is a great comfort. I have been holding that axe in the air ever since I rusted, and I'm glad to be able to put it down at last.
- `ch3_tin_004` ｜ 铁皮人 ｜ 现在，要是你再给我腿上的关节上油，我就完全好了。 ｜ **原著（V）** Now, if you will oil the joints of my legs, I shall be all right once more.
- 腿上油 → `ch3_narr_legs` ｜ 旁白 ｜ 他们给他的腿上了油，直到他能自如地活动。他一遍又一遍地道谢，看来是一个非常有礼貌、非常懂得感激的人。 ｜ **原著（V）** So they oiled his legs until he could move them freely; and he thanked them again and again for his release, for he seemed a very polite creature, and very grateful.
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

- 走近 `ch3_narr_branch` ｜ 旁白 ｜ 他们刚重新上路不久，就走到一个地方，树和树枝长得又密又乱，把路全盖住了，谁也过不去。 ｜ **原著（V）** Soon after they had begun their journey again they came to a place where the trees and branches grew so thick over the road that the travelers could not pass.
- `ch3_dor_014` ｜ 多萝西 ｜ 树枝把路全挡住了。 ｜ The branches have blocked the whole road.
- `ch3_tin_011` ｜ 铁皮人 ｜ 让我来。这是我的老本行。 ｜ Let me. This is my old trade.
- 按 F → 砍 → `ch3_narr_chop` ｜ 旁白 ｜ 铁皮人抡起斧头干了起来。他砍得又快又好，很快就给大家开出了一条路。 ｜ **原著（V）** But the Tin Woodman set to work with his axe and chopped so well that soon he cleared a passage for the entire party.
- `ch3_sc_008` ｜ 稻草人 ｜ 真走运，有你跟我们一起走！ ｜ What luck to have you along!（原著：It was a bit of good luck to have their new comrade join the party）

### 3-6 甲虫（原著第六章）

- `ch3_narr_beetle` ｜ 旁白 ｜ 铁皮人一脚踩到了一只正从路上爬过的甲虫，把这可怜的小东西踩死了。他难过极了，因为他一向小心，从不伤害任何活物。 ｜ **原著（VI）** The Tin Woodman stepped upon a beetle that was crawling along the road, and killed the poor little thing. This made the Tin Woodman very unhappy, for he was always careful not to hurt any living creature.
- `ch3_narr_tears` ｜ 旁白 ｜ 他流下了几滴伤心和懊悔的眼泪。眼泪慢慢地淌过他的脸，流到下巴的铰链上，就在那儿锈住了。 ｜ **原著（VI，删节）** He wept several tears of sorrow and regret. These tears ran slowly down his face and over the hinges of his jaw, and there they rusted.
- `ch3_dor_015` ｜ 多萝西 ｜ 铁皮人？你怎么了？ ｜ Tin Woodman? What's the matter?
- `ch3_tin_hum_4` ｜ 铁皮人 ｜ 嗯——嗯嗯—— ｜ Mmm... mmmh...
- `ch3_sc_009` ｜ 稻草人 ｜ 他的下巴又锈住了！多萝西，快拿油壶！ ｜ His jaw has rusted again! Dorothy, quick, the oil-can!（原著里是稻草人自己抓起油壶）
- 下巴上油 → `ch3_tin_012` ｜ 铁皮人 ｜ 这给我上了一课：走路要看脚下。要是再踩死一只虫子，我肯定又会哭，一哭下巴就锈住，就说不了话了。 ｜ **原著（VI）** This will serve me a lesson to look where I step. For if I should kill another bug or beetle I should surely cry again, and crying rusts my jaws so that I cannot speak.
- `ch3_tin_013` ｜ 铁皮人 ｜ 你们这些有心的人，有东西指引你们，永远不会做错事。可我没有心，所以我得格外小心。 ｜ **原著（VI）** You people with hearts have something to guide you, and need never do wrong; but I have no heart, and so I must be very careful.
- **主题句** `ch3_dor_016` ｜ 多萝西 ｜ 可是……一个没有心的人，会为一只甲虫哭吗？ ｜ But... would someone with no heart cry for a beetle?
- `ch3_tin_014` ｜ 铁皮人 ｜ ……我不知道。走吧，我会看着脚下的。 ｜ ...I don't know. Come, I shall watch where I step.
- `ch3_narr_careful` ｜ 旁白 ｜ 从那以后，他走得非常小心，眼睛盯着路面。看见一只小蚂蚁在路上忙，他就从它上面跨过去，免得伤了它。 ｜ **原著（VI）** Thereafter he walked very carefully, with his eyes on the road, and when he saw a tiny ant toiling by he would step over it, so as not to harm it.

### 3-7 走出森林与结尾（2026-10-28 用户改：远眺翡翠城、绿光挪到第四章结尾）

- `ch3_narr_exit` ｜ 旁白 ｜ 树渐渐稀疏，光亮起来。森林到头了。 ｜ The trees thinned, and the light grew. The forest was coming to an end.
- 回头望一眼森林：`ch3_dor_017` ｜ 多萝西 ｜ 我们走出来了！你们看，天又这么亮了。 ｜ We're out! Look, the sky is bright again.
- `ch3_tin_015` ｜ 铁皮人 ｜ 我在那片林子里站了一年多。能再看见天空，真好。 ｜ I stood in that wood for more than a year. It is good to see the sky again.
- `ch3_sc_010` ｜ 稻草人 ｜ 前面的路还长着呢。不过我一点也不累。 ｜ The road ahead is still long. But I'm not a bit tired.
- `ch3_dor_018` ｜ 多萝西 ｜ 那我们接着走吧。托托，走吧。 ｜ Then let's keep going. Come, Toto.
- `ch3_end_1` ｜ 旁白 ｜ 他们走出森林，身后的树影慢慢合拢。黄砖路在他们前面一直伸向远方。 ｜ They walked out of the forest, and the shadows of the trees closed slowly behind them. The yellow brick road ran on ahead of them, far away.
- `ch3_end_2` ｜ 旁白 ｜ 路还很长。但她已经不是一个人了。 ｜ The road was still long. But she was no longer alone.
- `ch3_end_card` ｜ — ｜ 未完待续 ｜ To be continued

### 目标、提示、按键

见 `Ch3.tsv` 的 `ch3_obj_*`、`ch3_hint_*`、`ch3_prompt_*`。互动键永远是 **F**；按住 F 的有：四次上油（各 1.2 秒）。

## 场景布局（灰盒，Ch3Builder）

地形复用 `OzLand`（只调用不改）：原点附近平坦，东边 x≈10–15 有小溪河道，所以小溪照样有水。整片地是森林：Quaternius 大树（Textured Trees 的 Tree/Birch/Pine，1.3–1.7 倍）密密地长在路两边，只在空地、小木屋和小溪边留空；z>38 树渐稀，z>46 没有树。

- 黄砖路从南（1, -46）往北到（1, 56），始终在 x∈[-2, 2]。
- 呻吟触发点（1, -14）；铁皮人在路西的空地（-7, -6），面朝路（东），身边一棵砍了一半的大树；空地上有两道"漏下来的阳光"（向下的聚光灯）。
- 小木屋（-10, 5），门朝东南对着铁皮人；门封死不能进（2026-10-28 用户），油壶放在门口长椅上（座面 0.70 m）。
- 挡路树枝横在路上 z≈22；甲虫在路上 z≈31；森林出口标记（0, 42）。挡路的歪树两棵（2026-10-28 用户：三棵多了一棵）。铁皮人的斧头走路时悬在背后、轻轻上下浮动（`Ch3AxeOnBack`，用户参照原神大剑）。
- 起点（1, -43），多萝西、托托、稻草人（提着篮子）。

碰撞体：铁皮人（胶囊 r0.32 h1.8，运动学刚体）、稻草人（胶囊 r0.3 h1.7，运动学刚体）、砍了一半的树、小木屋的墙、床、架子、挡路树枝（整体一个盒子，另加 NavMesh 雕刻障碍，砍开后一起关掉）、路两侧的隐形挡墙、树干（胶囊）、灌木、石头**实心**；甲虫、眼泪、油壶、斧头、篮子、草、花、水**不实心**。动态物体（铁皮人、稻草人、甲虫、挡路树枝）在 Ignore Raycast 层，NavMesh（狗的代理类型，运行时烘焙）不绕它们烘；铁皮人的 NavMeshAgent 和 CompanionFollower 开始时关闭，腿上油后打开并跟随多萝西。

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
