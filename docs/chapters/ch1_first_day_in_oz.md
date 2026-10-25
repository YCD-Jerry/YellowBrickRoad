# 第一章 · 奥兹国的第一天 / Chapter One · The First Day in Oz

> 剧本和流程稿 v1 · 2026-10-25 · Claude
> 状态：**等用户审阅**。只是文字设计，还没有动 Unity。
> 原著依据：L. Frank Baum《The Wonderful Wizard of Oz》（1900，公有领域，Project Gutenberg #55）第二章“The Council with the Munchkins”全章，第三章“How Dorothy Saved the Scarecrow”前半（到在博克家过夜、第二天重新踏上黄砖路为止；路边玉米地和稻草人归第二章）。
> 英文台词尽量直接用原文；中文是我们自己的翻译，写给 9 岁左右的孩子：句子短、口气温柔、像绘本。

---

## 0. 概要

> “这场龙卷风把屋子放下得很轻——就龙卷风来说——放在了一片美丽得出奇的土地中央。”
> *The cyclone had set the house down very gently—for a cyclone—in the midst of a country of marvelous beauty.*

- **时长**：约 12–14 分钟（每步估时见第 1 节）。
- **一句话**：多萝西在灰色的屋子里醒来，推开门，世界一下子有了颜色。她遇见芒奇金人和北方女巫，得到银鞋和额头上的吻，收拾好行李，沿着黄砖路穿过蓝色的芒奇金国，在博克家的宴会上过了一夜，第二天勇敢地继续上路。
- **本章最重要的镜头**：1-2 推开门，灰变彩色（全游戏最重要的镜头，打磨优先级最高）。
- **第二个截图瞬间**：1-15 傍晚博克家草坪上的宴会，五个小提琴手、跳舞的芒奇金人、摆满点心的长桌。
- **情感线**：害怕、迷路、想家（哭）→ 被善意接住（吻、礼物、宴会）→ 自己决定不回头。序章里只有托托能让她笑；本章结尾，奥兹国的宝宝和托托一起逗得她哈哈大笑。
- **新教学**：托托跟随（伙伴系统第一次正式出现，1-13 起）；分步检查清单（1-11 准备出发）。

### 场景

| 编号 | 地点 | 说明 |
|---|---|---|
| A | **落地的林间草地** | 序章的小屋落在草地上，一角压着坏女巫。周围：绿草地、挂满果子的大树、成片的花坡、羽毛鲜艳的鸟、不远处一条亮晶晶的小溪。几条小路从这里出发，其中一条是黄砖路 |
| A' | **小屋室内**（复用序章） | 和序章同一个房间，但阳光从窗户照进来。门打开前仍是灰的，门开后恢复真实颜色（旧旧的、褪色的堪萨斯木屋） |
| B | **芒奇金国的黄砖路** | 一段压缩过的路：两边是漆成淡蓝色的整齐篱笆，篱笆外是庄稼和菜地，路边有几座圆形、大圆顶、全涂成蓝色的芒奇金小屋。光线从中午慢慢走到傍晚 |
| C | **博克家的草坪**（傍晚） | 比别家大一点的蓝色圆顶房子，门前草坪上人们在跳舞，五个小提琴手，一张摆满水果、坚果、馅饼和蛋糕的大长桌，一张长椅 |
| C' | **博克家的客房**（夜、早晨） | 一张漂亮的床，蓝布床单，床边一块蓝色小地毯 |

建议拆成两个 Unity 场景：`Ch1_Landing`（A、A'、B 的前半）和 `Ch1_BoqHouse`（B 的后半、C、C'），中间用 1-14 的傍晚旁白页遮住加载。具体等搭建时再定。

### 色彩

- 开场在屋里：画面沿用序章的“饱和度 0”，只有从窗户照进来的那道阳光带一点点暖金色，暗示外面有东西不一样了。
- 1-2 推开门：饱和度从门口向外一下子涨到正常（约 2 秒），镜头慢慢推出门外。之后整章都是彩色。
- 小屋本来就按真实颜色做（褪色的旧木头），所以彩色之后屋子依然旧旧的，正好和奥兹国的鲜艳形成对比，不用额外做资产。
- 芒奇金国的主色是**蓝色**（原著：东方的人最喜欢蓝色），女巫的颜色是**白色**。多萝西的蓝白格子裙正好是这两种颜色，博克的台词会说到这一点（1-15）。

### 操作回顾（全章只用这些）

WASD 移动、鼠标看、Shift 快跑、F 互动（**永远是 F**）、空格推进对白和旁白。没有跳跃、没有失败、没有计时。

---

## 1. 步骤表

“说明”栏里的引号是原著情节的出处，台词全文见第 3 节。约 60 秒没有进展时显示对应的 `ch1_hint_*`（见 PRD 4.4）。

| 步骤 | 目标文字 | 发生什么 | 玩家做什么 | 估时 |
|---|---|---|---|---|
| 1-0 | — | 章节标题卡 `ch1_title`。旁白页 2 页（`ch1_intro_1`、`ch1_intro_2`）：一下猛烈的震动把多萝西震醒；屋子不动了，阳光从窗户照进来 | 空格翻页 | 0:30 |
| 1-1 | 打开门看看 | 多萝西躺在自己的小床上。托托用凉凉的小鼻子拱她的脸，可怜地呜呜叫。屋里还是灰的，只有窗口那道阳光是暖的。她坐起来：`ch1_dor_001` | 按 F 起床；走到门口 | 0:40 |
| 1-2 | — | **变彩色。** 按 F 开门，门向外打开，颜色从门口涌进来，镜头慢慢推出门外：草地、果树、花、鸟、小溪。多萝西惊叫 `ch1_dor_002`。屏幕下方出现旁白字幕 `ch1_narr_reveal_1`、`ch1_narr_reveal_2`（不切黑屏，不挡画面） | F 开门，然后看 | 0:40 |
| 1-3 | 看看四周（{0}/3） | 自由走动。三处会发亮的风景：花坡、果树上的鸟、小溪。走近按 F，多萝西各说一句（`ch1_dor_003`～`005`），托托跟着跑来跑去 | 走过去，按 F 看一看，共 3 处 | 1:00 |
| 1-4 | — | 远处传来叮叮当当的铃声。三个穿蓝衣服、戴尖顶铃铛帽的芒奇金男人和一位穿白衣的小老太太从树林里走出来，走到离屋子几步远停下，凑在一起说悄悄话，好像不敢再往前。小老太太一个人走上前，深深鞠了一躬（`ch1_witch_001`）。对白：多萝西说一定是弄错了；女巫指着屋角 | 空格推进对白 | 0:40 |
| 1-5 | 去屋角看看 | 屋角那根大木梁下面伸出两只脚，穿着尖头的**银鞋**。镜头只从几步外看，不给特写。多萝西吓得捂住嘴（`ch1_dor_007`）。对白：坏女巫是谁、芒奇金人是谁、北方女巫自我介绍、四个女巫、艾姆婶婶说女巫早死光了、奥兹是伟大的魔法师（女巫压低声音说） | 走到屋角，按 F 看一看；之后空格推进 | 2:00 |
| 1-6 | — | 芒奇金人大叫一声指着屋角：脚不见了，只剩下一双银鞋。女巫笑着解释，捡起银鞋，抖掉里面的灰，递给多萝西。一个芒奇金人说鞋子有某种魔力，但没人知道是什么 | 按 F 接过银鞋 | 0:40 |
| 1-7 | 把银鞋放到屋里的桌子上 | 多萝西捧着银鞋（原著：她把鞋拿进屋放在桌上）。芒奇金人和女巫在外面等 | 走进屋，按 F 放到桌上；再走出门 | 0:30 |
| 1-8 | — | 多萝西请他们帮她回家。三个芒奇金人依次说东、南、西都是大沙漠，女巫说北方也一样，“恐怕你只能和我们住在一起了”。多萝西哭了；芒奇金人心肠软，掏出手帕陪她一起哭。女巫摘下帽子，把帽尖顶在鼻尖上，郑重地数“一、二、三”，帽子变成一块石板，上面用白粉笔写着大字。屏幕上用粉笔字显示 `ch1_slate`（文字由游戏显示，图里不画字）。之后：翡翠城、奥兹、要走着去、额头上的吻（额头一闪，多萝西没发觉）、黄砖路、告别。芒奇金人鞠躬离开，女巫用左脚跟转三圈，消失了。托托冲着她消失的地方汪汪大叫 | 空格推进对白（这一段最长，中间穿插 4 个小动作镜头保持节奏） | 2:30 |
| 1-9 | 找点东西吃 | 旁白字幕 `ch1_narr_alone`。屋里碗柜发亮 | 进屋按 F 切面包抹黄油；再按 F 分一半给托托 | 0:30 |
| 1-10 | 去小溪打一桶水 | 架子上的水桶发亮 | F 拿水桶，走到小溪边，按住 F 打水。水面上照出多萝西的脸，她这才发现额头上有一个圆圆的、发亮的印子（`ch1_dor_025`，见第 5 节问题 3） | 0:50 |
| 1-11 | 去看看托托在叫什么 → 摘果子（{0}/3） | 托托跑到果树下，冲着树上的鸟汪汪叫。多萝西过去找它，看到树上挂着好吃的果子 | 走到树下；按 F 摘 3 个果子（低处的树枝，伸手就够得着） | 0:50 |
| 1-12 | 回屋里去 → 准备出发（{0}/3） | 回屋按 F 喝口凉水（托托也喝）。旁白字幕 `ch1_narr_ready`。屋里三个东西发亮，**顺序随意**：①床边钉子上挂着的蓝白格子裙（换衣服：画面淡出，她在洗脸架洗干净、换上裙子、戴好粉色遮阳帽，淡入，`ch1_narr_dress`）；②碗柜（往小篮子里装面包，盖一块白布）；③桌上的银鞋（她先低头看看自己的旧鞋，然后试穿银鞋，正合脚，`ch1_narr_shoes`） | 依次走过去按 F，共 3 处 | 1:30 |
| 1-13 | 锁好门 | 三样都做完后，按 F 提起篮子，多萝西说 `ch1_dor_029`。出门后转身 | 按 F 关门并锁好（一个动作），旁白字幕 `ch1_narr_lock` | 0:20 |
| 1-14 | 找到黄砖铺的路 → 沿着黄砖路走 | 草地边有三条小路：一条草径、一条土路、一条黄砖路。踩上黄砖时银鞋发出清脆的叮叮声，旁白字幕 `ch1_narr_road`、`ch1_narr_fields`、`ch1_narr_houses`（走到对应位置时出现）。教学 `ui_tut_follow`（托托会跟着你），再提示一次 `ui_tut_sprint`。路上：淡蓝色篱笆、庄稼地、圆顶蓝房子；有两户芒奇金人走出来朝她深深鞠躬，可以按 F 挥手回礼（可选）。光线从中午走到傍晚。走到尽头，旁白页 `ch1_narr_evening`（遮住加载，切到场景 C） | 走；可选：F 挥手、F 看一看篱笆外的庄稼和蓝房子 | 1:30 |
| 1-15 | 坐到桌边吃晚饭 → 坐到长椅上看大家跳舞 | 博克家门前草坪上人们在跳舞，五个小提琴手使劲地拉（`ch1_narr_feast`）。一位芒奇金太太热情地招呼她（`ch1_mkw_001`）。博克亲自为她端菜（画面淡出，表示吃了一顿饱饱的晚饭）。她坐到长椅上看跳舞，博克看见她的银鞋，说她一定是位了不起的女魔法师；关于白色和蓝色的对话 | F 坐到桌边；F 坐到长椅上；可选：F 跟着音乐拍手 | 1:30 |
| 1-16 | 去蓝色的小卧室睡觉 | 博克领她进屋。蓝布床单的漂亮小床，托托蜷在床边的蓝地毯上。旁白页 `ch1_narr_night` | F 躺下 | 0:20 |
| 1-17 | 和宝宝、托托一起玩 | 早晨。旁白字幕 `ch1_narr_morning`。一个小小的芒奇金宝宝在地毯上和托托玩，揪它的尾巴，咯咯地笑。芒奇金人从没见过狗，都围过来看（`ch1_narr_curious`） | 按 F 摸摸托托：托托打个滚，宝宝咯咯笑，多萝西也哈哈大笑（呼应序章的“笑”，这里用一圈暖光和小光点表现，不再是颜色） | 0:40 |
| 1-18 | 和博克说再见 → 踏上黄砖路 | 多萝西问翡翠城有多远，博克说不知道、很远、路上有难走又危险的地方。多萝西道别。走出院门，踏上黄砖路。结尾旁白页 2 页（`ch1_end_1`、`ch1_end_2`），显示“第一章 · 完” | F 说话；走到黄砖路上 | 1:00 |

合计约 **17:40 的上限估计**，实际按对白阅读速度和玩家走路快慢，预计 12–15 分钟。如果超时，优先砍：1-11 摘果子 → 1-12 的喝水 → 1-14 的可选互动（见第 5 节问题 9）。

### 跟原著的出入（都是为了好玩或好懂，请审阅）

| 改动 | 原著 | 原因 |
|---|---|---|
| 1-3 加了“看看四周（3 处）” | 她“站在门口，热切地看着这些奇怪又美丽的景象” | 让玩家亲手看一遍刚变彩色的世界，三句台词是我们写的 |
| 1-10 在溪水倒影里发现额头的印子 | 只说“这是多萝西过了一会儿才发现的” | 原著没写怎么发现的，小溪正好就在剧情里 |
| 1-13 关门和锁门合成一个动作 | 关上门、锁好、钥匙放进口袋 | 少按一次键，旁白把三件事都说了 |
| 1-14 加了三条小路的选择 | “附近有好几条路，她没多久就找到了黄砖铺的那一条” | 原著就有，只是做成一个很简单的选择（选错路也没关系，走几步托托就会叫你回来） |
| 1-15 芒奇金太太的邀请、博克的自我介绍 | 原著用叙述：“人们热情地招呼她，请她吃晚饭、住一晚” | 叙述改成台词，标“改写” |
| 1-17 摸托托、多萝西大笑 | 宝宝和托托玩，“逗得多萝西很开心” | 加一个玩家动作，呼应序章 |
| 删掉的原文 | 女巫说自己“没有坏女巫那么厉害”；“文明国家”那段问答 | 太长，对 9 岁孩子意义不大；“奥兹国和外面的世界隔开了”这层意思保留 |

**PRD 的小更正**：PRD 第 5 节说“芒奇金村里换上蓝白格子裙”，原著其实是她在**自己的小屋里**换的（裙子挂在床边的钉子上），本稿按原著改了。PRD 里“北方好女巫只做光效”的写法也和原著不符，见第 5 节问题 1。

---

## 2. 旁白页和插画需求

两种旁白：

- **旁白页**（和序章一样的全屏绘本页，上图下文）：共 6 页，每页一张插画。
- **旁白字幕**（新）：彩色世界里不切黑屏，用对白框显示、不带说话人名字，盖在游戏画面上。共 13 条。需要对白系统支持“无说话人”的一行，搭建时确认（大概率现有对白框把名字留空就行）。

插画统一要求沿用序章（ART-050 起）：选定画风 STYLE B，1536x1024，四周自然淡出到深色，图里没有文字。第一章的几页**颜色正常、明亮**（和序章的灰褐色形成对比），只有 intro_1 是暗的。多萝西开头两页穿堪萨斯装，从 evening 起穿奥兹装。

| 页 | 键 | 原著段落（节选） | 插画（给 ChatGPT 的一句话） |
|---|---|---|---|
| 1 | `ch1_intro_1` | 第二章第 1 段第 1 句 | 昏暗的灰色小屋里，多萝西从自己的小床上猛地惊醒坐起，托托扑在她身边，椅子歪倒，一切还是褪色的灰。 *A dim, colorless one-room cabin just after a jolt: {DOROTHY} jolted awake and sitting up in her small bed, {TOTO} pressing his nose to her face, a chair knocked over, everything faded gray.* |
| 2 | `ch1_intro_2` | 第二章第 1 段末句 | 同一个房间，一道明亮的金色阳光从山墙的小窗斜照进来，铺满小屋；灰色的屋里只有这道光是暖的，托托站在门前回头看她。 *The same gray cabin, a single bright golden shaft of sunshine pouring through the small gable window and flooding the room, the only warm color in the gray; {TOTO} at the closed door looking back at {DOROTHY}.* |
| 3 | `ch1_narr_evening` | 第三章“傍晚……来到一座比别家都大一些的房子” | 傍晚的黄砖路弯向一座比别家大的蓝色圆顶房子，门前草坪上灯火和人影，穿奥兹装的多萝西和托托从远处走来，有点累。 *Golden evening light on a yellow brick road curving between pale-blue fences toward a larger round blue domed house with a lawn full of tiny dancing figures; {DOROTHY_OZ} and {TOTO} small in the foreground, tired but curious.* |
| 4 | `ch1_narr_night` | 第三章“床单是蓝布做的……托托蜷在床边的蓝地毯上” | 博克家的小客房，圆墙，蓝布床单，多萝西睡得很香，托托蜷在床边的蓝色小地毯上，窗外是星星。 *A cozy round-walled Munchkin guest room at night, a pretty bed with blue cloth sheets, {DOROTHY_OZ} fast asleep, {TOTO} curled up on a small blue rug beside the bed, stars in the window.* |
| 5 | `ch1_end_1` | 第三章“这让多萝西有点担心……勇敢地决定不回头” | 早晨的院门口，多萝西提着篮子，回头看向远方的黄砖路，脸上有一点担心，更多的是勇敢。 *Morning at a blue garden gate: {DOROTHY_OZ} holding her basket, looking down the long yellow brick road into the distance, a little worried but brave; {TOTO} at her feet.* |
| 6 | `ch1_end_2` | 第三章“她向朋友们道别，再一次沿着黄砖路出发了” | 从背后看：多萝西和托托沿着黄砖路走向远方，两边是蓝篱笆和田野，芒奇金人在院门口挥手。 *From behind: {DOROTHY_OZ} and {TOTO} walking away along the yellow brick road between blue fences and fields under a bright morning sky, small Munchkins waving from a gate behind them.* |

`{DOROTHY_OZ}` 是新的奥兹装角色设定，要先在 `STYLE_GUIDE.md` 里写好（见第 4 节）。

---

## 3. 全部文字

### 3.1 审阅表

标注：**原著** = 英文一字不改照抄原文（只去掉夹在台词中间的“said Dorothy”这类说话人标注，标注前的逗号随之改成句号；`--` 换成 `—`）；**原著节选** = 原文里的词句，删掉了中间的叙述或部分句子；**改写** = 原著有这件事，台词是我们按原著写的；空白 = 原创。

#### 标题和旁白

| 键 | 说话人 | zh-Hans | en | 标注 |
|---|---|---|---|---|
| ch1_title | — | 第一章 · 奥兹国的第一天 | Chapter One · The First Day in Oz | 标题 |
| ch1_intro_1 | 旁白页 | 突然，一下又急又猛的震动把多萝西震醒了。要不是她正躺在软软的床上，说不定会受伤呢。 | She was awakened by a shock, so sudden and severe that if Dorothy had not been lying on the soft bed she might have been hurt. | 原著 |
| ch1_intro_2 | 旁白页 | 多萝西坐起来，发现屋子不动了。屋里也不黑，明亮的阳光从窗户照进来，洒满了整个小屋。 | Dorothy sat up and noticed that the house was not moving; nor was it dark, for the bright sunshine came in at the window, flooding the little room. | 原著 |
| ch1_narr_reveal_1 | 旁白字幕 | 龙卷风把屋子放下得很轻——就龙卷风来说——放在了一片美丽得出奇的土地中央。 | The cyclone had set the house down very gently—for a cyclone—in the midst of a country of marvelous beauty. | 原著 |
| ch1_narr_reveal_2 | 旁白字幕 | 这里到处是绿油油的草地和挂满果子的大树，花开得一坡一坡的，羽毛鲜艳的鸟儿在树丛里唱歌、飞来飞去。 | There were lovely patches of greensward all about, with stately trees bearing rich and luscious fruits. Banks of gorgeous flowers were on every hand, and birds with rare and brilliant plumage sang and fluttered in the trees and bushes. | 原著 |
| ch1_narr_alone | 旁白字幕 | 只剩下多萝西一个人了，她觉得肚子饿了。 | When Dorothy was left alone she began to feel hungry. | 原著 |
| ch1_narr_ready | 旁白字幕 | 她开始为去翡翠城的旅程做准备。 | She set about making ready for the journey to the City of Emeralds. | 原著节选 |
| ch1_narr_dress | 旁白字幕 | 那是一条蓝白格子的布裙。蓝色洗了很多次，有点褪色了，可还是很好看。 | It was gingham, with checks of white and blue; and although the blue was somewhat faded with many washings, it was still a pretty frock. | 原著 |
| ch1_narr_shoes | 旁白字幕 | 她脱下旧皮鞋，试了试银鞋。银鞋正合脚，就像是专门为她做的一样。 | She took off her old leather shoes and tried on the silver ones, which fitted her as well as if they had been made for her. | 原著 |
| ch1_narr_lock | 旁白字幕 | 她关上门，锁好，把钥匙小心地放进了裙子口袋里。 | She closed the door, locked it, and put the key carefully in the pocket of her dress. | 原著 |
| ch1_narr_road | 旁白字幕 | 很快，她就轻快地朝翡翠城走去，银鞋踩在硬硬的黄砖路上，发出快活的叮叮声。 | Within a short time she was walking briskly toward the Emerald City, her silver shoes tinkling merrily on the hard, yellow road-bed. | 原著 |
| ch1_narr_fields | 旁白字幕 | 路两边是整整齐齐的篱笆，漆成了淡淡的蓝色，篱笆外面是一大片一大片的庄稼和菜地。 | There were neat fences at the sides of the road, painted a dainty blue color, and beyond them were fields of grain and vegetables in abundance. | 原著 |
| ch1_narr_houses | 旁白字幕 | 芒奇金人的房子样子很特别：每一座都是圆的，顶上是个大圆顶，全都涂成了蓝色。 | The houses of the Munchkins were odd-looking dwellings, for each was round, with a big dome for a roof. All were painted blue, for in this country of the East blue was the favorite color. | 原著 |
| ch1_narr_evening | 旁白页 | 傍晚，多萝西走累了，正想着今晚该在哪儿过夜，就来到了一座比别家都大一些的房子前。 | Toward evening, when Dorothy was tired with her long walk and began to wonder where she should pass the night, she came to a house rather larger than the rest. | 原著 |
| ch1_narr_feast | 旁白字幕 | 房子前的绿草坪上，许多人在跳舞。五个小提琴手使劲地拉着琴，大长桌上摆满了水果、坚果、馅饼、蛋糕和好多好吃的。 | On the green lawn before it many men and women were dancing. Five little fiddlers played as loudly as possible, and a big table near by was loaded with delicious fruits and nuts, pies and cakes, and many other good things to eat. | 原著节选 |
| ch1_narr_night | 旁白页 | 床单是用蓝布做的。多萝西在里面一觉睡到天亮，托托就蜷在床边的蓝色小地毯上。 | The sheets were made of blue cloth, and Dorothy slept soundly in them till morning, with Toto curled up on the blue rug beside her. | 原著 |
| ch1_narr_morning | 旁白字幕 | 她吃了一顿饱饱的早饭，看着一个小小的芒奇金宝宝和托托玩。宝宝揪托托的尾巴，咯咯地笑个不停。 | She ate a hearty breakfast, and watched a wee Munchkin baby, who played with Toto and pulled his tail and crowed and laughed in a way that greatly amused Dorothy. | 原著 |
| ch1_narr_curious | 旁白字幕 | 大家都觉得托托稀奇极了，因为他们从来没见过狗。 | Toto was a fine curiosity to all the people, for they had never seen a dog before. | 原著 |
| ch1_end_1 | 旁白页 | 这让多萝西有一点担心。可她知道，只有伟大的奥兹能帮她回到堪萨斯，所以她勇敢地决定，不往回走。 | This worried Dorothy a little, but she knew that only the Great Oz could help her get to Kansas again, so she bravely resolved not to turn back. | 原著 |
| ch1_end_2 | 旁白页 | 她向朋友们道了别，又一次沿着黄砖路出发了。 | She bade her friends good-bye, and again started along the road of yellow brick. | 原著 |
| ch1_end_card | — | 第一章 · 完 | End of Chapter One | |

#### 目标提示

| 键 | 说话人 | zh-Hans | en | 标注 |
|---|---|---|---|---|
| ch1_obj_door | — | 打开门看看 | Open the door and look outside | 1-1 |
| ch1_obj_look | — | 看看四周（{0}/3） | Look around ({0}/3) | 1-3 |
| ch1_obj_corner | — | 去屋角看看 | Look at the corner of the house | 1-5 |
| ch1_obj_shoes | — | 把银鞋放到屋里的桌子上 | Put the silver shoes on the table inside | 1-7 |
| ch1_obj_back | — | 回到芒奇金人那里 | Go back to the Munchkins | 1-7 |
| ch1_obj_eat | — | 找点东西吃 | Find something to eat | 1-9 |
| ch1_obj_water | — | 去小溪打一桶水 | Fetch a pail of water from the brook | 1-10 |
| ch1_obj_toto | — | 去看看托托在叫什么 | See what Toto is barking at | 1-11 |
| ch1_obj_fruit | — | 摘果子（{0}/3） | Pick some fruit ({0}/3) | 1-11 |
| ch1_obj_home | — | 回屋里去 | Go back into the house | 1-12 |
| ch1_obj_ready | — | 准备出发（{0}/3） | Get ready for the journey ({0}/3) | 1-12 |
| ch1_obj_lock | — | 锁好门 | Lock the door | 1-13 |
| ch1_obj_road | — | 找到黄砖铺的路 | Find the road paved with yellow brick | 1-14 |
| ch1_obj_walk | — | 沿着黄砖路走 | Follow the yellow brick road | 1-14 |
| ch1_obj_supper | — | 坐到桌边吃晚饭 | Sit down to supper | 1-15 |
| ch1_obj_dance | — | 坐到长椅上看大家跳舞 | Sit on the settee and watch the dancing | 1-15 |
| ch1_obj_sleep | — | 去蓝色的小卧室睡觉 | Go to bed in the blue room | 1-16 |
| ch1_obj_play | — | 和宝宝、托托一起玩 | Play with the baby and Toto | 1-17 |
| ch1_obj_boq | — | 和博克说再见 | Say good-bye to Boq | 1-18 |
| ch1_obj_go | — | 踏上黄砖路 | Set out on the yellow brick road | 1-18 |

#### 1-1 ～ 1-3 醒来、开门、看四周

| 键 | 说话人 | zh-Hans | en | 标注 |
|---|---|---|---|---|
| ch1_dor_001 | 多萝西 | 屋子……不晃了？托托，我们这是在哪儿呀？ | The house... it's stopped moving? Toto, where are we? | |
| ch1_dor_002 | 多萝西 | 啊……！ | Oh...! | 原著：她惊叫了一声 |
| ch1_dor_003 | 多萝西 | 这么多花！堪萨斯连一朵都没有。 | So many flowers! There isn't a single one in all of Kansas. | 花坡 |
| ch1_dor_004 | 多萝西 | 托托，你看那些鸟，羽毛的颜色多漂亮啊！ | Look at those birds, Toto. What bright feathers! | 果树 |
| ch1_dor_005 | 多萝西 | 小溪哗啦哗啦的，好像在跟我说话。 | The brook is babbling away, as if it's talking to me. | 小溪 |

#### 1-4 ～ 1-6 芒奇金人和北方女巫

| 键 | 说话人 | zh-Hans | en | 标注 |
|---|---|---|---|---|
| ch1_witch_001 | 北方女巫 | 欢迎你，最尊贵的女魔法师，欢迎来到芒奇金人的国度。我们真感谢你除掉了东方的坏女巫，让我们的人民重获自由。 | You are welcome, most noble Sorceress, to the land of the Munchkins. We are so grateful to you for having killed the Wicked Witch of the East, and for setting our people free from bondage. | 原著。先深深鞠一躬 |
| ch1_dor_006 | 多萝西 | 您真好。可是一定是弄错了，我从来没有伤害过谁呀。 | You are very kind, but there must be some mistake. I have not killed anything. | 原著 |
| ch1_witch_002 | 北方女巫 | 是你的房子干的嘛，那也一样。瞧！她的两只脚还从木头底下伸出来呢。 | Your house did, anyway, and that is the same thing. See! There are her two feet, still sticking out from under a block of wood. | 原著节选。笑着说，指向屋角 |
| ch1_dor_007 | 多萝西 | 哎呀！哎呀！一定是屋子掉下来压住她了。这可怎么办呀？ | Oh, dear! Oh, dear! The house must have fallen on her. Whatever shall we do? | 原著。1-5 看过屋角后 |
| ch1_witch_003 | 北方女巫 | 已经没有什么办法啦。 | There is nothing to be done. | 原著。平静地 |
| ch1_dor_008 | 多萝西 | 可她是谁呀？ | But who was she? | 原著 |
| ch1_witch_004 | 北方女巫 | 就是我说的东方的坏女巫呀。很多年来，她让芒奇金人没日没夜地给她干活。现在大家都自由了，所以才这么感谢你。 | She was the Wicked Witch of the East, as I said. She has held all the Munchkins in bondage for many years, making them slave for her night and day. Now they are all set free, and are grateful to you for the favor. | 原著 |
| ch1_dor_009 | 多萝西 | 芒奇金人是谁呀？ | Who are the Munchkins? | 原著 |
| ch1_witch_005 | 北方女巫 | 就是住在东方这片土地上的人。以前，这里归坏女巫管。 | They are the people who live in this land of the East where the Wicked Witch ruled. | 原著 |
| ch1_dor_010 | 多萝西 | 那你也是芒奇金人吗？ | Are you a Munchkin? | 原著 |
| ch1_witch_006 | 北方女巫 | 不是，不过我是他们的朋友，虽然我住在北方。 | No, but I am their friend, although I live in the land of the North. | 原著 |
| ch1_witch_007 | 北方女巫 | 芒奇金人一看到东方女巫不在了，就派了一个跑得飞快的信使来找我，我马上就赶来了。我是北方女巫。 | When they saw the Witch of the East was dead the Munchkins sent a swift messenger to me, and I came at once. I am the Witch of the North. | 原著 |
| ch1_dor_011 | 多萝西 | 天哪！你是真的女巫吗？ | Oh, gracious! Are you a real witch? | 原著 |
| ch1_witch_008 | 北方女巫 | 是呀。不过我是个好女巫，大家都喜欢我。 | Yes, indeed. But I am a good witch, and the people love me. | 原著节选 |
| ch1_dor_012 | 多萝西 | 可我以为女巫都是坏的。 | But I thought all witches were wicked. | 原著。有点害怕 |
| ch1_witch_009 | 北方女巫 | 噢，不，那可大错特错了。整个奥兹国只有四个女巫，住在北方和南方的两个是好女巫。 | Oh, no, that is a great mistake. There were only four witches in all the Land of Oz, and two of them, those who live in the North and the South, are good witches. | 原著 |
| ch1_witch_010 | 北方女巫 | 住在东方和西方的两个，倒真是坏女巫。现在你除掉了一个，整个奥兹国就只剩下一个坏女巫了——住在西方的那个。 | Those who dwelt in the East and the West were, indeed, wicked witches; but now that you have killed one of them, there is but one Wicked Witch in all the Land of Oz—the one who lives in the West. | 原著 |
| ch1_dor_013 | 多萝西 | 可是艾姆婶婶说过，女巫早就死光了——好多好多年以前。 | But Aunt Em has told me that the witches were all dead—years and years ago. | 原著节选 |
| ch1_witch_011 | 北方女巫 | 艾姆婶婶是谁？ | Who is Aunt Em? | 原著 |
| ch1_dor_014 | 多萝西 | 她是我婶婶，住在堪萨斯，我就是从那儿来的。 | She is my aunt who lives in Kansas, where I came from. | 原著 |
| ch1_witch_012 | 北方女巫 | 我不知道堪萨斯在哪儿，从来没听人说起过那个地方。 | I do not know where Kansas is, for I have never heard that country mentioned before. | 原著。低头想了一会儿 |
| ch1_witch_013 | 北方女巫 | 可你瞧，奥兹国和外面的世界是隔开的，所以我们这儿还有女巫和魔法师。 | But, you see, the Land of Oz has never been civilized, for we are cut off from all the rest of the world. Therefore we still have witches and wizards amongst us. | 原著。中文略去“开化”一词 |
| ch1_dor_015 | 多萝西 | 魔法师是谁呀？ | Who are the wizards? | 原著 |
| ch1_witch_014 | 北方女巫 | 奥兹本人就是伟大的魔法师。他比我们所有人加起来还要厉害。他住在翡翠城。 | Oz himself is the Great Wizard. He is more powerful than all the rest of us together. He lives in the City of Emeralds. | 原著。压低声音，像说悄悄话 |
| ch1_mk1_001 | 芒奇金人 | 看哪！ | Look! | 原著：芒奇金人大叫一声，指着屋角 |
| ch1_witch_015 | 北方女巫 | 她太老了，太阳一晒，一下子就干掉了，再也不会回来啦。不过这双银鞋归你了，你可以穿上它。 | She was so old that she dried up quickly in the sun. That is the end of her. But the silver shoes are yours, and you shall have them to wear. | 原著。笑着说；抖掉鞋里的灰，递给她 |
| ch1_mk1_002 | 芒奇金人 | 东方女巫可宝贝这双银鞋了。它们好像有某种魔力，可到底是什么，我们一直都不知道。 | The Witch of the East was proud of those silver shoes, and there is some charm connected with them; but what it is we never knew. | 原著 |

#### 1-8 回家的路、石板、吻

| 键 | 说话人 | zh-Hans | en | 标注 |
|---|---|---|---|---|
| ch1_dor_016 | 多萝西 | 我好想回到婶婶和叔叔身边，他们一定很担心我。你们能帮我找到回家的路吗？ | I am anxious to get back to my aunt and uncle, for I am sure they will worry about me. Can you help me find my way? | 原著 |
| ch1_mk1_003 | 芒奇金人 | 东边离这儿不远，有一片大沙漠，谁也没法活着走过去。 | At the East, not far from here, there is a great desert, and none could live to cross it. | 原著。大家先互相看看，再摇摇头 |
| ch1_mk2_001 | 芒奇金人 | 南边也一样，我去过，亲眼见过。南边是奎德林人的国家。 | It is the same at the South, for I have been there and seen it. The South is the country of the Quadlings. | 原著 |
| ch1_mk3_001 | 芒奇金人 | 听说西边也一样。那里住着温基人，归西方的坏女巫管。你要是从她那儿过，她会抓你去给她干活的。 | I am told that it is the same at the West. And that country, where the Winkies live, is ruled by the Wicked Witch of the West, who would make you her slave if you passed her way. | 原著 |
| ch1_witch_016 | 北方女巫 | 北方是我的家，它的边上也是那片围着奥兹国的大沙漠。孩子，恐怕你只能和我们住在一起了。 | The North is my home, and at its edge is the same great desert that surrounds this Land of Oz. I'm afraid, my dear, you will have to live with us. | 原著 |
| ch1_dor_017 | 多萝西 | 可是……可是我想回家…… | But... but I want to go home... | 原著：多萝西哭了起来。芒奇金人掏出手帕陪她一起哭 |
| ch1_witch_017 | 北方女巫 | 一、二、三！ | One, two, three! | 原著。帽尖顶在鼻尖上，郑重地数 |
| ch1_slate | 石板（粉笔字） | 让多萝西去翡翠城 | LET DOROTHY GO TO THE CITY OF EMERALDS | 原著。全屏粉笔字，图里不画字 |
| ch1_witch_018 | 北方女巫 | 孩子，你的名字叫多萝西吗？ | Is your name Dorothy, my dear? | 原著 |
| ch1_dor_018 | 多萝西 | 是的。 | Yes. | 原著。擦擦眼泪，抬起头 |
| ch1_witch_019 | 北方女巫 | 那你一定要去翡翠城。也许奥兹会帮你。 | Then you must go to the City of Emeralds. Perhaps Oz will help you. | 原著 |
| ch1_dor_019 | 多萝西 | 翡翠城在哪儿呀？ | Where is this city? | 原著 |
| ch1_witch_020 | 北方女巫 | 就在这个国家的正中央，归我刚才说的那位伟大的魔法师奥兹管。 | It is exactly in the center of the country, and is ruled by Oz, the Great Wizard I told you of. | 原著 |
| ch1_dor_020 | 多萝西 | 他是个好人吗？ | Is he a good man? | 原著。有点担心 |
| ch1_witch_021 | 北方女巫 | 他是个好魔法师。至于他是不是人，我可说不上来，因为我从来没见过他。 | He is a good Wizard. Whether he is a man or not I cannot tell, for I have never seen him. | 原著 |
| ch1_dor_021 | 多萝西 | 我怎么去那儿呢？ | How can I get there? | 原著 |
| ch1_witch_022 | 北方女巫 | 你得走着去。路很远，有时候风景很美，有时候又黑又可怕。不过，我会用我会的所有魔法保护你。 | You must walk. It is a long journey, through a country that is sometimes pleasant and sometimes dark and terrible. However, I will use all the magic arts I know of to keep you from harm. | 原著 |
| ch1_dor_022 | 多萝西 | 你不能陪我一起去吗？ | Won't you go with me? | 原著。恳求 |
| ch1_witch_023 | 北方女巫 | 不，我不能去。不过我会给你一个吻。被北方女巫吻过的人，谁也不敢伤害她。 | No, I cannot do that, but I will give you my kiss, and no one will dare injure a person who has been kissed by the Witch of the North. | 原著。之后轻轻吻她的额头 |
| ch1_witch_024 | 北方女巫 | 去翡翠城的路是用黄砖铺的，你不会走错的。 | The road to the City of Emeralds is paved with yellow brick, so you cannot miss it. | 原著 |
| ch1_witch_025 | 北方女巫 | 见到奥兹的时候别害怕，把你的故事讲给他听，请他帮帮你。再见了，孩子。 | When you get to Oz do not be afraid of him, but tell your story and ask him to help you. Good-bye, my dear. | 原著 |
| ch1_mk2_002 | 芒奇金人 | 祝你一路顺风！ | A pleasant journey to you! | 改写：三个芒奇金人鞠躬祝她一路顺风，然后穿过树林走了 |
| ch1_dor_023 | 多萝西 | 她是女巫嘛，当然会这样消失啦。 | She's a witch, Toto. Of course she'd vanish like that. | 改写：多萝西知道她是女巫，一点也不吃惊。托托冲着空地汪汪叫之后 |

#### 1-9 ～ 1-13 早饭、小溪、准备出发

| 键 | 说话人 | zh-Hans | en | 标注 |
|---|---|---|---|---|
| ch1_dor_024 | 多萝西 | 一半给你，托托。 | Half for you, Toto. | 1-9 分面包 |
| ch1_dor_025 | 多萝西 | 咦？我额头上怎么亮晶晶的？……是北方女巫亲过的地方！ | Oh? What's that shining on my forehead? ...It's where the Witch of the North kissed me! | 1-10 溪水倒影。原著：吻留下一个圆圆的、发亮的印子 |
| ch1_dor_026 | 多萝西 | 托托，别叫啦！……哇，这些果子看起来真好吃。 | Toto, hush! ...Oh, this fruit looks delicious. | 1-11 |
| ch1_dor_027 | 多萝西 | 托托，这双旧鞋可走不了远路呀。 | They surely will never do for a long journey, Toto. | 原著。看着脚上的旧鞋；托托摇摇尾巴 |
| ch1_dor_028 | 多萝西 | 不知道它们合不合我的脚。穿它走远路正好，因为它永远也磨不坏。 | I wonder if they will fit me. They would be just the thing to take a long walk in, for they could not wear out. | 原著。看着桌上的银鞋 |
| ch1_dor_029 | 多萝西 | 走吧，托托。我们去翡翠城，问问伟大的奥兹怎么回堪萨斯。 | Come along, Toto. We will go to the Emerald City and ask the Great Oz how to get back to Kansas again. | 原著。提起篮子 |

#### 1-14 黄砖路上

| 键 | 说话人 | zh-Hans | en | 标注 |
|---|---|---|---|---|
| ch1_dor_030 | 多萝西 | 就是这条！黄砖铺的路。 | This is it! The road of yellow brick. | 踩上黄砖时 |
| ch1_dor_031 | 多萝西 | 芒奇金人一定是很会种地的农夫。 | The Munchkins must be very good farmers. | 改写。可选：看庄稼地 |
| ch1_dor_032 | 多萝西 | 这里的房子都是圆的，还都是蓝色的！ | All the houses here are round, and every one is blue! | 可选：看圆顶房 |
| ch1_mkv_001 | 芒奇金人 | 谢谢你，好心的女魔法师！ | Thank you, kind Sorceress! | 改写：路边的人出来朝她深深鞠躬 |
| ch1_mkv_002 | 芒奇金人 | 是她！就是她让我们自由了！ | It's her! She's the one who set us free! | 改写 |
| ch1_dor_033 | 多萝西 | 托托，天快黑了。我们今晚睡在哪儿呢？ | It's getting late, Toto. Where shall we sleep tonight? | 改写。走到路段尽头 |

#### 1-15 ～ 1-18 博克家

| 键 | 说话人 | zh-Hans | en | 标注 |
|---|---|---|---|---|
| ch1_mkw_001 | 芒奇金太太 | 快来，孩子！留下来吃晚饭吧，今晚就住在这儿！ | Come in, child! Stay to supper, and pass the night with us! | 改写 |
| ch1_boq_001 | 博克 | 我叫博克，这是我家。今天，我们在庆祝自由！ | My name is Boq, and this is my house. Tonight we are celebrating our freedom! | 改写：这是全国最富有的芒奇金人之一的家，朋友们聚在这里庆祝摆脱坏女巫 |
| ch1_boq_002 | 博克 | 你一定是位了不起的女魔法师。 | You must be a great sorceress. | 原著。看见她的银鞋 |
| ch1_dor_034 | 多萝西 | 为什么？ | Why? | 原著 |
| ch1_boq_003 | 博克 | 因为你穿着银鞋，还除掉了坏女巫。而且你的裙子上有白色，只有女巫和女魔法师才穿白色。 | Because you wear silver shoes and have killed the Wicked Witch. Besides, you have white in your frock, and only witches and sorceresses wear white. | 原著 |
| ch1_dor_035 | 多萝西 | 我的裙子是蓝白格子的呀。 | My dress is blue and white checked. | 原著。抚平裙子上的褶皱 |
| ch1_boq_004 | 博克 | 你穿这个，真是太好了。蓝色是芒奇金人的颜色，白色是女巫的颜色。所以我们知道，你是一位友好的女巫。 | It is kind of you to wear that. Blue is the color of the Munchkins, and white is the witch color. So we know you are a friendly witch. | 原著 |
| ch1_dor_036 | 多萝西 | （小声）可我只是个普通的小女孩呀…… | (quietly) But I'm only an ordinary little girl... | 改写：原著里是她心里想的，没说出口 |
| ch1_dor_037 | 多萝西 | 哈哈哈！托托，你在这儿可成了大明星啦！ | Ha ha! Toto, you're quite the star here! | 1-17 |
| ch1_dor_038 | 多萝西 | 去翡翠城有多远呀？ | How far is it to the Emerald City? | 原著 |
| ch1_boq_005 | 博克 | 我不知道，我从来没去过。人们最好离奥兹远一点，除非有事要找他。 | I do not know, for I have never been there. It is better for people to keep away from Oz, unless they have business with him. | 原著。认真地 |
| ch1_boq_006 | 博克 | 不过去翡翠城的路很远，要走好多天。这里的土地又富饶又美好，可在走到终点之前，你还得经过一些难走又危险的地方。 | But it is a long way to the Emerald City, and it will take you many days. The country here is rich and pleasant, but you must pass through rough and dangerous places before you reach the end of your journey. | 原著 |
| ch1_dor_039 | 多萝西 | 再见，博克！谢谢你们！ | Good-bye, Boq! Thank you all! | 改写 |
| ch1_boq_007 | 博克 | 再见，多萝西！一路平安！ | Good-bye, Dorothy! Safe travels! | |

#### 卡住时的提示（约 60 秒没有进展）

| 键 | 说话人 | zh-Hans | en | 标注 |
|---|---|---|---|---|
| ch1_hint_door | 提示 | 托托一直在门口嗅来嗅去…… | Toto keeps sniffing at the door... | 1-1 |
| ch1_hint_look | 提示 | 花、鸟、小溪……走近一点看看吧。 | Flowers, birds, a brook... go and take a closer look. | 1-3 |
| ch1_hint_corner | 提示 | 芒奇金人都盯着屋子的一角。 | The Munchkins keep staring at one corner of the house. | 1-5 |
| ch1_hint_table | 提示 | 银鞋可以先放在屋里的桌子上。 | The silver shoes can go on the table inside. | 1-7 |
| ch1_hint_bread | 提示 | 碗柜里好像有面包。 | There might be some bread in the cupboard. | 1-9 |
| ch1_hint_brook | 提示 | 听，溪水就在不远处哗哗地流。 | Listen — the brook is close by. | 1-10 |
| ch1_hint_toto | 提示 | 托托还在果树下汪汪叫呢。 | Toto is still barking under the fruit trees. | 1-11 |
| ch1_hint_ready | 提示 | 还差什么呢？看看床边的钉子、碗柜和桌子。 | What's still missing? Look at the peg by the bed, the cupboard and the table. | 1-12 |
| ch1_hint_road | 提示 | 托托跑到了黄色的那条路上，正回头看着你。 | Toto has run onto the yellow road and is looking back at you. | 1-14 |
| ch1_hint_wrongway | 提示 | 托托汪汪叫着，想让你回到黄砖路上。 | Toto barks — he wants you back on the yellow brick road. | 1-14 走错路 |
| ch1_hint_supper | 提示 | 长桌边给你留了一个位子。 | There is a seat waiting for you at the long table. | 1-15 |
| ch1_hint_sleep | 提示 | 博克为你准备了一间蓝色的小卧室。 | Boq has made up a little blue room for you. | 1-16 |

#### 界面文字（写进 `UI.tsv`，沿用 `spk_`、`ui_` 前缀）

说话人名字和按键提示是各章共用的，按序章的做法放进 `UI.tsv`，不进 `Ch1.tsv`。

| 键 | 说话人 | zh-Hans | en | 标注 |
|---|---|---|---|---|
| spk_witch_north | — | 北方女巫 | The Witch of the North | 说话人 |
| spk_munchkin | — | 芒奇金人 | Munchkin | 说话人（三个男人、路边的人共用） |
| spk_munchkin_woman | — | 芒奇金太太 | Munchkin Woman | 说话人 |
| spk_boq | — | 博克 | Boq | 说话人 |
| spk_hint | — | 提示 | Hint | 说话人（如果提示走对白框） |
| ui_tut_follow | — | 托托会一直跟在你身后 | Toto will follow you | 教学 |
| ui_prompt_getup | — | F  起床 | F  Get up | |
| ui_prompt_open | — | F  开门 | F  Open the door | |
| ui_prompt_look | — | F  看一看 | F  Take a look | |
| ui_prompt_take | — | F  接过银鞋 | F  Take the silver shoes | |
| ui_prompt_place | — | F  放到桌上 | F  Put on the table | |
| ui_prompt_bread | — | F  切面包，抹黄油 | F  Cut bread and butter | |
| ui_prompt_share | — | F  分给托托 | F  Share with Toto | |
| ui_prompt_pail | — | F  拿起水桶 | F  Take the pail | |
| ui_prompt_fill | — | 按住 F  打水 | Hold F  Fill the pail | |
| ui_prompt_pick | — | F  摘果子 | F  Pick the fruit | |
| ui_prompt_drink | — | F  喝口水 | F  Have a drink | |
| ui_prompt_dress | — | F  换上格子裙 | F  Put on the gingham dress | |
| ui_prompt_basket | — | F  往篮子里装面包 | F  Fill the basket with bread | |
| ui_prompt_shoes | — | F  试穿银鞋 | F  Try on the silver shoes | |
| ui_prompt_lift | — | F  提起篮子 | F  Pick up the basket | |
| ui_prompt_lock | — | F  关门，锁好 | F  Close and lock the door | |
| ui_prompt_wave | — | F  挥手 | F  Wave | |
| ui_prompt_sit | — | F  坐下 | F  Sit down | |
| ui_prompt_clap | — | F  跟着拍手 | F  Clap along | |
| ui_prompt_pet | — | F  摸摸托托 | F  Pet Toto | |
| ui_prompt_talk | — | F  说话 | F  Talk | |

`ui_prompt_lie`（F 躺下）、`ui_tut_sprint`、`ui_continue`、`ui_skip` 序章已有，直接复用。

### 3.2 可以直接导入的 TSV

下面两块由 3.1 的表格生成（脚本逐行转换，内容完全一致）。第一块存成 `Assets/_Project/Localization/Source/Ch1.tsv`，第二块追加到 `UI.tsv` 末尾，然后跑菜单 `YBR/Setup/3. Import Localization Tables`。**等用户审阅通过后再导入。**

```tsv
key	zh-Hans	en
# Keys marked 原著 in docs/chapters/ch1_first_day_in_oz.md quote L. Frank Baum (1900, public domain). Chinese is our own translation.
ch1_title	第一章 · 奥兹国的第一天	Chapter One · The First Day in Oz
ch1_intro_1	突然，一下又急又猛的震动把多萝西震醒了。要不是她正躺在软软的床上，说不定会受伤呢。	She was awakened by a shock, so sudden and severe that if Dorothy had not been lying on the soft bed she might have been hurt.
ch1_intro_2	多萝西坐起来，发现屋子不动了。屋里也不黑，明亮的阳光从窗户照进来，洒满了整个小屋。	Dorothy sat up and noticed that the house was not moving; nor was it dark, for the bright sunshine came in at the window, flooding the little room.
ch1_narr_reveal_1	龙卷风把屋子放下得很轻——就龙卷风来说——放在了一片美丽得出奇的土地中央。	The cyclone had set the house down very gently—for a cyclone—in the midst of a country of marvelous beauty.
ch1_narr_reveal_2	这里到处是绿油油的草地和挂满果子的大树，花开得一坡一坡的，羽毛鲜艳的鸟儿在树丛里唱歌、飞来飞去。	There were lovely patches of greensward all about, with stately trees bearing rich and luscious fruits. Banks of gorgeous flowers were on every hand, and birds with rare and brilliant plumage sang and fluttered in the trees and bushes.
ch1_narr_alone	只剩下多萝西一个人了，她觉得肚子饿了。	When Dorothy was left alone she began to feel hungry.
ch1_narr_ready	她开始为去翡翠城的旅程做准备。	She set about making ready for the journey to the City of Emeralds.
ch1_narr_dress	那是一条蓝白格子的布裙。蓝色洗了很多次，有点褪色了，可还是很好看。	It was gingham, with checks of white and blue; and although the blue was somewhat faded with many washings, it was still a pretty frock.
ch1_narr_shoes	她脱下旧皮鞋，试了试银鞋。银鞋正合脚，就像是专门为她做的一样。	She took off her old leather shoes and tried on the silver ones, which fitted her as well as if they had been made for her.
ch1_narr_lock	她关上门，锁好，把钥匙小心地放进了裙子口袋里。	She closed the door, locked it, and put the key carefully in the pocket of her dress.
ch1_narr_road	很快，她就轻快地朝翡翠城走去，银鞋踩在硬硬的黄砖路上，发出快活的叮叮声。	Within a short time she was walking briskly toward the Emerald City, her silver shoes tinkling merrily on the hard, yellow road-bed.
ch1_narr_fields	路两边是整整齐齐的篱笆，漆成了淡淡的蓝色，篱笆外面是一大片一大片的庄稼和菜地。	There were neat fences at the sides of the road, painted a dainty blue color, and beyond them were fields of grain and vegetables in abundance.
ch1_narr_houses	芒奇金人的房子样子很特别：每一座都是圆的，顶上是个大圆顶，全都涂成了蓝色。	The houses of the Munchkins were odd-looking dwellings, for each was round, with a big dome for a roof. All were painted blue, for in this country of the East blue was the favorite color.
ch1_narr_evening	傍晚，多萝西走累了，正想着今晚该在哪儿过夜，就来到了一座比别家都大一些的房子前。	Toward evening, when Dorothy was tired with her long walk and began to wonder where she should pass the night, she came to a house rather larger than the rest.
ch1_narr_feast	房子前的绿草坪上，许多人在跳舞。五个小提琴手使劲地拉着琴，大长桌上摆满了水果、坚果、馅饼、蛋糕和好多好吃的。	On the green lawn before it many men and women were dancing. Five little fiddlers played as loudly as possible, and a big table near by was loaded with delicious fruits and nuts, pies and cakes, and many other good things to eat.
ch1_narr_night	床单是用蓝布做的。多萝西在里面一觉睡到天亮，托托就蜷在床边的蓝色小地毯上。	The sheets were made of blue cloth, and Dorothy slept soundly in them till morning, with Toto curled up on the blue rug beside her.
ch1_narr_morning	她吃了一顿饱饱的早饭，看着一个小小的芒奇金宝宝和托托玩。宝宝揪托托的尾巴，咯咯地笑个不停。	She ate a hearty breakfast, and watched a wee Munchkin baby, who played with Toto and pulled his tail and crowed and laughed in a way that greatly amused Dorothy.
ch1_narr_curious	大家都觉得托托稀奇极了，因为他们从来没见过狗。	Toto was a fine curiosity to all the people, for they had never seen a dog before.
ch1_end_1	这让多萝西有一点担心。可她知道，只有伟大的奥兹能帮她回到堪萨斯，所以她勇敢地决定，不往回走。	This worried Dorothy a little, but she knew that only the Great Oz could help her get to Kansas again, so she bravely resolved not to turn back.
ch1_end_2	她向朋友们道了别，又一次沿着黄砖路出发了。	She bade her friends good-bye, and again started along the road of yellow brick.
ch1_end_card	第一章 · 完	End of Chapter One
ch1_obj_door	打开门看看	Open the door and look outside
ch1_obj_look	看看四周（{0}/3）	Look around ({0}/3)
ch1_obj_corner	去屋角看看	Look at the corner of the house
ch1_obj_shoes	把银鞋放到屋里的桌子上	Put the silver shoes on the table inside
ch1_obj_back	回到芒奇金人那里	Go back to the Munchkins
ch1_obj_eat	找点东西吃	Find something to eat
ch1_obj_water	去小溪打一桶水	Fetch a pail of water from the brook
ch1_obj_toto	去看看托托在叫什么	See what Toto is barking at
ch1_obj_fruit	摘果子（{0}/3）	Pick some fruit ({0}/3)
ch1_obj_home	回屋里去	Go back into the house
ch1_obj_ready	准备出发（{0}/3）	Get ready for the journey ({0}/3)
ch1_obj_lock	锁好门	Lock the door
ch1_obj_road	找到黄砖铺的路	Find the road paved with yellow brick
ch1_obj_walk	沿着黄砖路走	Follow the yellow brick road
ch1_obj_supper	坐到桌边吃晚饭	Sit down to supper
ch1_obj_dance	坐到长椅上看大家跳舞	Sit on the settee and watch the dancing
ch1_obj_sleep	去蓝色的小卧室睡觉	Go to bed in the blue room
ch1_obj_play	和宝宝、托托一起玩	Play with the baby and Toto
ch1_obj_boq	和博克说再见	Say good-bye to Boq
ch1_obj_go	踏上黄砖路	Set out on the yellow brick road
ch1_dor_001	屋子……不晃了？托托，我们这是在哪儿呀？	The house... it's stopped moving? Toto, where are we?
ch1_dor_002	啊……！	Oh...!
ch1_dor_003	这么多花！堪萨斯连一朵都没有。	So many flowers! There isn't a single one in all of Kansas.
ch1_dor_004	托托，你看那些鸟，羽毛的颜色多漂亮啊！	Look at those birds, Toto. What bright feathers!
ch1_dor_005	小溪哗啦哗啦的，好像在跟我说话。	The brook is babbling away, as if it's talking to me.
ch1_witch_001	欢迎你，最尊贵的女魔法师，欢迎来到芒奇金人的国度。我们真感谢你除掉了东方的坏女巫，让我们的人民重获自由。	You are welcome, most noble Sorceress, to the land of the Munchkins. We are so grateful to you for having killed the Wicked Witch of the East, and for setting our people free from bondage.
ch1_dor_006	您真好。可是一定是弄错了，我从来没有伤害过谁呀。	You are very kind, but there must be some mistake. I have not killed anything.
ch1_witch_002	是你的房子干的嘛，那也一样。瞧！她的两只脚还从木头底下伸出来呢。	Your house did, anyway, and that is the same thing. See! There are her two feet, still sticking out from under a block of wood.
ch1_dor_007	哎呀！哎呀！一定是屋子掉下来压住她了。这可怎么办呀？	Oh, dear! Oh, dear! The house must have fallen on her. Whatever shall we do?
ch1_witch_003	已经没有什么办法啦。	There is nothing to be done.
ch1_dor_008	可她是谁呀？	But who was she?
ch1_witch_004	就是我说的东方的坏女巫呀。很多年来，她让芒奇金人没日没夜地给她干活。现在大家都自由了，所以才这么感谢你。	She was the Wicked Witch of the East, as I said. She has held all the Munchkins in bondage for many years, making them slave for her night and day. Now they are all set free, and are grateful to you for the favor.
ch1_dor_009	芒奇金人是谁呀？	Who are the Munchkins?
ch1_witch_005	就是住在东方这片土地上的人。以前，这里归坏女巫管。	They are the people who live in this land of the East where the Wicked Witch ruled.
ch1_dor_010	那你也是芒奇金人吗？	Are you a Munchkin?
ch1_witch_006	不是，不过我是他们的朋友，虽然我住在北方。	No, but I am their friend, although I live in the land of the North.
ch1_witch_007	芒奇金人一看到东方女巫不在了，就派了一个跑得飞快的信使来找我，我马上就赶来了。我是北方女巫。	When they saw the Witch of the East was dead the Munchkins sent a swift messenger to me, and I came at once. I am the Witch of the North.
ch1_dor_011	天哪！你是真的女巫吗？	Oh, gracious! Are you a real witch?
ch1_witch_008	是呀。不过我是个好女巫，大家都喜欢我。	Yes, indeed. But I am a good witch, and the people love me.
ch1_dor_012	可我以为女巫都是坏的。	But I thought all witches were wicked.
ch1_witch_009	噢，不，那可大错特错了。整个奥兹国只有四个女巫，住在北方和南方的两个是好女巫。	Oh, no, that is a great mistake. There were only four witches in all the Land of Oz, and two of them, those who live in the North and the South, are good witches.
ch1_witch_010	住在东方和西方的两个，倒真是坏女巫。现在你除掉了一个，整个奥兹国就只剩下一个坏女巫了——住在西方的那个。	Those who dwelt in the East and the West were, indeed, wicked witches; but now that you have killed one of them, there is but one Wicked Witch in all the Land of Oz—the one who lives in the West.
ch1_dor_013	可是艾姆婶婶说过，女巫早就死光了——好多好多年以前。	But Aunt Em has told me that the witches were all dead—years and years ago.
ch1_witch_011	艾姆婶婶是谁？	Who is Aunt Em?
ch1_dor_014	她是我婶婶，住在堪萨斯，我就是从那儿来的。	She is my aunt who lives in Kansas, where I came from.
ch1_witch_012	我不知道堪萨斯在哪儿，从来没听人说起过那个地方。	I do not know where Kansas is, for I have never heard that country mentioned before.
ch1_witch_013	可你瞧，奥兹国和外面的世界是隔开的，所以我们这儿还有女巫和魔法师。	But, you see, the Land of Oz has never been civilized, for we are cut off from all the rest of the world. Therefore we still have witches and wizards amongst us.
ch1_dor_015	魔法师是谁呀？	Who are the wizards?
ch1_witch_014	奥兹本人就是伟大的魔法师。他比我们所有人加起来还要厉害。他住在翡翠城。	Oz himself is the Great Wizard. He is more powerful than all the rest of us together. He lives in the City of Emeralds.
ch1_mk1_001	看哪！	Look!
ch1_witch_015	她太老了，太阳一晒，一下子就干掉了，再也不会回来啦。不过这双银鞋归你了，你可以穿上它。	She was so old that she dried up quickly in the sun. That is the end of her. But the silver shoes are yours, and you shall have them to wear.
ch1_mk1_002	东方女巫可宝贝这双银鞋了。它们好像有某种魔力，可到底是什么，我们一直都不知道。	The Witch of the East was proud of those silver shoes, and there is some charm connected with them; but what it is we never knew.
ch1_dor_016	我好想回到婶婶和叔叔身边，他们一定很担心我。你们能帮我找到回家的路吗？	I am anxious to get back to my aunt and uncle, for I am sure they will worry about me. Can you help me find my way?
ch1_mk1_003	东边离这儿不远，有一片大沙漠，谁也没法活着走过去。	At the East, not far from here, there is a great desert, and none could live to cross it.
ch1_mk2_001	南边也一样，我去过，亲眼见过。南边是奎德林人的国家。	It is the same at the South, for I have been there and seen it. The South is the country of the Quadlings.
ch1_mk3_001	听说西边也一样。那里住着温基人，归西方的坏女巫管。你要是从她那儿过，她会抓你去给她干活的。	I am told that it is the same at the West. And that country, where the Winkies live, is ruled by the Wicked Witch of the West, who would make you her slave if you passed her way.
ch1_witch_016	北方是我的家，它的边上也是那片围着奥兹国的大沙漠。孩子，恐怕你只能和我们住在一起了。	The North is my home, and at its edge is the same great desert that surrounds this Land of Oz. I'm afraid, my dear, you will have to live with us.
ch1_dor_017	可是……可是我想回家……	But... but I want to go home...
ch1_witch_017	一、二、三！	One, two, three!
ch1_slate	让多萝西去翡翠城	LET DOROTHY GO TO THE CITY OF EMERALDS
ch1_witch_018	孩子，你的名字叫多萝西吗？	Is your name Dorothy, my dear?
ch1_dor_018	是的。	Yes.
ch1_witch_019	那你一定要去翡翠城。也许奥兹会帮你。	Then you must go to the City of Emeralds. Perhaps Oz will help you.
ch1_dor_019	翡翠城在哪儿呀？	Where is this city?
ch1_witch_020	就在这个国家的正中央，归我刚才说的那位伟大的魔法师奥兹管。	It is exactly in the center of the country, and is ruled by Oz, the Great Wizard I told you of.
ch1_dor_020	他是个好人吗？	Is he a good man?
ch1_witch_021	他是个好魔法师。至于他是不是人，我可说不上来，因为我从来没见过他。	He is a good Wizard. Whether he is a man or not I cannot tell, for I have never seen him.
ch1_dor_021	我怎么去那儿呢？	How can I get there?
ch1_witch_022	你得走着去。路很远，有时候风景很美，有时候又黑又可怕。不过，我会用我会的所有魔法保护你。	You must walk. It is a long journey, through a country that is sometimes pleasant and sometimes dark and terrible. However, I will use all the magic arts I know of to keep you from harm.
ch1_dor_022	你不能陪我一起去吗？	Won't you go with me?
ch1_witch_023	不，我不能去。不过我会给你一个吻。被北方女巫吻过的人，谁也不敢伤害她。	No, I cannot do that, but I will give you my kiss, and no one will dare injure a person who has been kissed by the Witch of the North.
ch1_witch_024	去翡翠城的路是用黄砖铺的，你不会走错的。	The road to the City of Emeralds is paved with yellow brick, so you cannot miss it.
ch1_witch_025	见到奥兹的时候别害怕，把你的故事讲给他听，请他帮帮你。再见了，孩子。	When you get to Oz do not be afraid of him, but tell your story and ask him to help you. Good-bye, my dear.
ch1_mk2_002	祝你一路顺风！	A pleasant journey to you!
ch1_dor_023	她是女巫嘛，当然会这样消失啦。	She's a witch, Toto. Of course she'd vanish like that.
ch1_dor_024	一半给你，托托。	Half for you, Toto.
ch1_dor_025	咦？我额头上怎么亮晶晶的？……是北方女巫亲过的地方！	Oh? What's that shining on my forehead? ...It's where the Witch of the North kissed me!
ch1_dor_026	托托，别叫啦！……哇，这些果子看起来真好吃。	Toto, hush! ...Oh, this fruit looks delicious.
ch1_dor_027	托托，这双旧鞋可走不了远路呀。	They surely will never do for a long journey, Toto.
ch1_dor_028	不知道它们合不合我的脚。穿它走远路正好，因为它永远也磨不坏。	I wonder if they will fit me. They would be just the thing to take a long walk in, for they could not wear out.
ch1_dor_029	走吧，托托。我们去翡翠城，问问伟大的奥兹怎么回堪萨斯。	Come along, Toto. We will go to the Emerald City and ask the Great Oz how to get back to Kansas again.
ch1_dor_030	就是这条！黄砖铺的路。	This is it! The road of yellow brick.
ch1_dor_031	芒奇金人一定是很会种地的农夫。	The Munchkins must be very good farmers.
ch1_dor_032	这里的房子都是圆的，还都是蓝色的！	All the houses here are round, and every one is blue!
ch1_mkv_001	谢谢你，好心的女魔法师！	Thank you, kind Sorceress!
ch1_mkv_002	是她！就是她让我们自由了！	It's her! She's the one who set us free!
ch1_dor_033	托托，天快黑了。我们今晚睡在哪儿呢？	It's getting late, Toto. Where shall we sleep tonight?
ch1_mkw_001	快来，孩子！留下来吃晚饭吧，今晚就住在这儿！	Come in, child! Stay to supper, and pass the night with us!
ch1_boq_001	我叫博克，这是我家。今天，我们在庆祝自由！	My name is Boq, and this is my house. Tonight we are celebrating our freedom!
ch1_boq_002	你一定是位了不起的女魔法师。	You must be a great sorceress.
ch1_dor_034	为什么？	Why?
ch1_boq_003	因为你穿着银鞋，还除掉了坏女巫。而且你的裙子上有白色，只有女巫和女魔法师才穿白色。	Because you wear silver shoes and have killed the Wicked Witch. Besides, you have white in your frock, and only witches and sorceresses wear white.
ch1_dor_035	我的裙子是蓝白格子的呀。	My dress is blue and white checked.
ch1_boq_004	你穿这个，真是太好了。蓝色是芒奇金人的颜色，白色是女巫的颜色。所以我们知道，你是一位友好的女巫。	It is kind of you to wear that. Blue is the color of the Munchkins, and white is the witch color. So we know you are a friendly witch.
ch1_dor_036	（小声）可我只是个普通的小女孩呀……	(quietly) But I'm only an ordinary little girl...
ch1_dor_037	哈哈哈！托托，你在这儿可成了大明星啦！	Ha ha! Toto, you're quite the star here!
ch1_dor_038	去翡翠城有多远呀？	How far is it to the Emerald City?
ch1_boq_005	我不知道，我从来没去过。人们最好离奥兹远一点，除非有事要找他。	I do not know, for I have never been there. It is better for people to keep away from Oz, unless they have business with him.
ch1_boq_006	不过去翡翠城的路很远，要走好多天。这里的土地又富饶又美好，可在走到终点之前，你还得经过一些难走又危险的地方。	But it is a long way to the Emerald City, and it will take you many days. The country here is rich and pleasant, but you must pass through rough and dangerous places before you reach the end of your journey.
ch1_dor_039	再见，博克！谢谢你们！	Good-bye, Boq! Thank you all!
ch1_boq_007	再见，多萝西！一路平安！	Good-bye, Dorothy! Safe travels!
ch1_hint_door	托托一直在门口嗅来嗅去……	Toto keeps sniffing at the door...
ch1_hint_look	花、鸟、小溪……走近一点看看吧。	Flowers, birds, a brook... go and take a closer look.
ch1_hint_corner	芒奇金人都盯着屋子的一角。	The Munchkins keep staring at one corner of the house.
ch1_hint_table	银鞋可以先放在屋里的桌子上。	The silver shoes can go on the table inside.
ch1_hint_bread	碗柜里好像有面包。	There might be some bread in the cupboard.
ch1_hint_brook	听，溪水就在不远处哗哗地流。	Listen — the brook is close by.
ch1_hint_toto	托托还在果树下汪汪叫呢。	Toto is still barking under the fruit trees.
ch1_hint_ready	还差什么呢？看看床边的钉子、碗柜和桌子。	What's still missing? Look at the peg by the bed, the cupboard and the table.
ch1_hint_road	托托跑到了黄色的那条路上，正回头看着你。	Toto has run onto the yellow road and is looking back at you.
ch1_hint_wrongway	托托汪汪叫着，想让你回到黄砖路上。	Toto barks — he wants you back on the yellow brick road.
ch1_hint_supper	长桌边给你留了一个位子。	There is a seat waiting for you at the long table.
ch1_hint_sleep	博克为你准备了一间蓝色的小卧室。	Boq has made up a little blue room for you.
```

```tsv
# Chapter 1 additions
spk_witch_north	北方女巫	The Witch of the North
spk_munchkin	芒奇金人	Munchkin
spk_munchkin_woman	芒奇金太太	Munchkin Woman
spk_boq	博克	Boq
spk_hint	提示	Hint
ui_tut_follow	托托会一直跟在你身后	Toto will follow you
ui_prompt_getup	F  起床	F  Get up
ui_prompt_open	F  开门	F  Open the door
ui_prompt_look	F  看一看	F  Take a look
ui_prompt_take	F  接过银鞋	F  Take the silver shoes
ui_prompt_place	F  放到桌上	F  Put on the table
ui_prompt_bread	F  切面包，抹黄油	F  Cut bread and butter
ui_prompt_share	F  分给托托	F  Share with Toto
ui_prompt_pail	F  拿起水桶	F  Take the pail
ui_prompt_fill	按住 F  打水	Hold F  Fill the pail
ui_prompt_pick	F  摘果子	F  Pick the fruit
ui_prompt_drink	F  喝口水	F  Have a drink
ui_prompt_dress	F  换上格子裙	F  Put on the gingham dress
ui_prompt_basket	F  往篮子里装面包	F  Fill the basket with bread
ui_prompt_shoes	F  试穿银鞋	F  Try on the silver shoes
ui_prompt_lift	F  提起篮子	F  Pick up the basket
ui_prompt_lock	F  关门，锁好	F  Close and lock the door
ui_prompt_wave	F  挥手	F  Wave
ui_prompt_sit	F  坐下	F  Sit down
ui_prompt_clap	F  跟着拍手	F  Clap along
ui_prompt_pet	F  摸摸托托	F  Pet Toto
ui_prompt_talk	F  说话	F  Talk
```

---

## 4. 美术需求（给 ART_QUEUE 用）

按序章的做法：角色出四视图，道具一张图一个物体，场景先出主视图。下面只是清单，任务和提示词等用户审阅剧本后再写进 `ART_QUEUE.md`。原著外形描述都列出来了，避免画成电影造型。

### 角色

| 角色 | 原著依据 | 设计要点 | 制作 |
|---|---|---|---|
| **多萝西 · 奥兹装** `{DOROTHY_OZ}` | 只有一条换洗的裙子，蓝白格子布，蓝色洗得有点褪色，还是很好看；粉色遮阳帽；银鞋 | 同一个多萝西（脸、头发、布条扎发都不变）。朴素的蓝白小格子布连衣裙，蓝色偏淡；粉色布遮阳帽（帽檐挡住额头，额头印子要在摘帽或侧光时能看到）；尖头银鞋。**不要**电影的泡泡袖白衬衫加背带裙、不要辫子和蝴蝶结 | 新四视图（T-pose，和 ART-010 一致），新模型或在原模型上换装 |
| **北方女巫** | 和多萝西差不多高的小老太太；满脸皱纹，头发几乎全白，走路有点僵；白色袍子从肩膀垂下来打着褶，上面撒着在阳光下像钻石一样闪的小星星；白色圆帽子，帽尖比头顶高出一尺，帽檐一圈小铃铛 | 慈祥、有点俏皮（她会笑）。**不是**电影里的格琳达（不要粉色大裙、皇冠、魔杖、肥皂泡） | 新四视图（A-pose）。动作：鞠躬、指、笑、帽子顶鼻尖、吻、左脚跟转三圈 |
| **芒奇金男人** ×3 | 和多萝西差不多高，但看上去老得多，和亨利叔叔年纪差不多，其中两个有胡子；蓝色尖顶圆帽，帽檐挂小铃铛；一身和帽子一样的蓝衣服；擦得锃亮的靴子，靴口翻着一圈深蓝 | 一个模型，换胡子和蓝色深浅做 3 个变体。胆小又热情 | 新四视图（A-pose）。动作：说悄悄话、鞠躬、指、用手帕擦眼泪、挥手、跳舞 |
| **芒奇金女人** | 宴会上“许多男男女女在跳舞” | 和男人同一套设计语言：蓝衣、蓝帽、铃铛。一个模型几个配色 | 新四视图 |
| **博克** | 全国最富有的芒奇金人之一 | 芒奇金男人的变体：衣服更讲究一点（比如马甲、更亮的扣子），亲切、认真 | 在芒奇金男人上改 |
| **芒奇金宝宝** | “一个小小的芒奇金宝宝” | 小小的、圆滚滚，也戴一顶小蓝尖帽 | 简单模型，只需坐、爬、笑 |
| **小提琴手** ×5 | “五个小提琴手使劲地拉着琴” | 复用芒奇金男人 | 只需拉琴循环动作 |
| 托托 | — | 复用序章。新动作：嗅、对着鸟叫、对着女巫消失处叫、吃面包、喝水、被揪尾巴后打滚 | — |

### 道具

| 道具 | 说明 |
|---|---|
| 银鞋（单件） | 原著：银鞋，尖头。做成软软的、低跟、尖头的银色便鞋，金属光泽但不刺眼，**绝对不要红色、不要亮片、不要高跟** |
| 屋角下的两只脚 | 屋角大木梁下伸出两只穿银鞋的脚，远看即可。**不要**电影里的红白条纹袜，用素色深色长袜 |
| 北方女巫的帽子 / 石板 | 两件：白色尖顶帽（帽檐一圈小铃铛）；一块普通黑石板（木框），**图上不写字**，字由游戏显示 |
| 芒奇金人的手帕 | 小蓝手帕，3 条 |
| 面包和黄油、黄油刀 | 碗柜里的一条面包，一小碟黄油（序章碗柜复用） |
| 水桶 | 序章屋里没有，要新增：旧木桶或铁皮桶，放在架子上 |
| 奥兹的果子 | 原著只说“丰美多汁的果子”。建议我们自己设计一种圆圆的、颜色鲜亮的果子，挂在低枝上（见第 5 节问题 6） |
| 小篮子和白布 | 带提手的小篮子，装面包，上面盖一块白布 |
| 床边的钉子和挂着的格子裙 | 序章多萝西小床边加一个木钉 |
| 钥匙 | 一把旧铁钥匙（只在过场里看到） |
| 淡蓝色篱笆 | 可拼接的一段 |
| 宴会长桌和食物 | 水果、坚果、馅饼、蛋糕，铺桌布 |
| 长椅（settee） | 一张带靠背的木长椅，涂蓝色 |
| 小提琴 | 芒奇金小提琴 |
| 蓝床单的床、蓝色小地毯 | 博克家客房 |

### 场景和贴图

| 项 | 说明 |
|---|---|
| 场景 A 主视图 | 落地的林间草地：序章小屋（真实颜色，旧旧的）落在明亮的绿草地上，四周果树、花坡、彩色的鸟、小溪，一条黄砖路从草地边出发。这张图同时是 1-2 变彩色的构图参考 |
| 场景 B 主视图 | 芒奇金国的黄砖路：淡蓝篱笆、庄稼地、远处几座圆顶蓝房子，中午到傍晚的光 |
| 场景 C 主视图 | 傍晚的博克家：比别家大的圆顶蓝房子，草坪、跳舞的人、小提琴手、长桌 |
| 场景 C' 室内 | 博克家客房（圆墙、蓝床、蓝地毯、小窗） |
| 芒奇金圆顶房子（单件） | 圆形、大圆顶、全蓝，可复用做路边的几户人家 |
| 贴图 | 黄砖路（无缝，砖要有手绘感，不要太新）、绿草地、蓝漆木头 |
| 旁白插画 | 第 2 节的 6 张 |
| 界面 | 第一章标题卡背景；石板粉笔字的字体或样式 |

### 声音（给以后的 AUD 任务）

开门那一刻音乐展开；芒奇金帽子上的铃铛叮叮声；银鞋踩在黄砖上的叮叮声（原著：tinkling merrily）；溪水；鸟叫；芒奇金人哭的抽泣声；女巫转圈消失的声音；五把小提琴的欢快舞曲（我们自己作曲，不用电影音乐，不配歌词）；宝宝的咯咯笑。

---

## 5. 待用户决定的问题

1. **北方女巫做成角色还是光效？** PRD 第 6 节写的是“粒子特效加声音”，但原著里她是一个具体的小老太太：会鞠躬、会笑、帽子顶在鼻尖上变成石板、亲多萝西的额头、用脚跟转圈消失。只做光效的话这些全都演不出来。**建议做成完整角色**，多一个四视图和一套简单动作。
2. **坏女巫的脚要不要露出来？** 原著里她被压在屋角，露出两只穿银鞋的脚，过一会儿在太阳下干掉，只剩鞋子。**建议照原著露脚，但只远远地看，不给特写**，女巫和芒奇金人的口气都很轻松（她还笑了），9 岁孩子不会害怕。另一个办法是一开始就只剩银鞋，但会丢掉“脚不见了”这个好玩的转折。
3. **额头的吻印在小溪倒影里发现（1-10）可以吗？** 原著只说她“过了一会儿”才发现，没写怎么发现。
4. **中文用词**：Sorceress 译“女魔法师”，Wizard 译“魔法师”，Boq 译“博克”，Quadlings 译“奎德林人”，Winkies 译“温基人”，City of Emeralds 和 Emerald City 都译“翡翠城”。另外原著的 killed 在中文里一律软化成“除掉”（英文照原文），可以吗？
5. **变彩色那一刻的音乐**：PRD 第 9 节把《Over the Rainbow》列为这一刻的候选（要先拿到授权）。是等授权，还是先用 AI 生成的原创曲？
6. **奥兹的果子**：原著没说是什么果子。用一种我们自己设计的果子（更像奥兹），还是用苹果、桃子这种孩子一看就认识的？**建议**自己设计，但形状要像孩子认识的水果，一看就知道能吃。
7. **博克家的宴会要不要多一点玩法？** 现在只有坐下吃饭、坐长椅、可选拍手。可以加一个“和芒奇金人一起跳舞”（按 F 转圈），但会多做一套舞蹈动作。
8. **场景拆分**：建议拆成落地和博克家两个场景（见第 0 节），中间用傍晚旁白页遮住加载。需要用户确认的只有一件事：黄砖路那段要不要做长一点、让玩家多散一会儿步？现在约 1 分半。
9. **如果超时砍什么**：建议顺序是摘果子 → 喝水 → 路上的可选互动。哪个是你一定想保留的？

---

## 附：原文出处

全部英文引文出自 Project Gutenberg 电子书 #55（*The Wonderful Wizard of Oz*，L. Frank Baum，1900），公有领域。只用原著和 W.W. Denslow 插画作参考，不用 1939 年米高梅电影的任何元素：没有红宝石鞋（是银鞋）、没有歌、没有电影台词、没有格琳达的造型、没有黄砖路起点的螺旋图案、没有芒奇金人合唱。艾姆婶婶和亨利叔叔本章不出现，只在多萝西的话里提到。
