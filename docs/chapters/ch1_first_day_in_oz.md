# 第一章 · 芒奇金人 / Chapter One · The Munchkins

> 2026-10-31 改名（用户：「把第一章的名字《奥兹国的第一天》改成芒奇金人」）。文件名、场景名 `Ch1_FirstDay.unity` 和构建菜单 `YBR/Build/Chapter 1 (The First Day in Oz)` 保持不变，免得各会话的脚本失效。

> 剧本和流程稿 **v2（精简版）** · 2026-10-25 · Claude
> 状态：**用户已审阅（2026-10-26）**，四个问题都已决定，可以开始做。只是文字设计，还没有动 Unity。
> v1 → v2：用户要求控制工作量。博克家的宴会和过夜、小溪打水、摘果子、芒奇金国的散步都删掉了，改成结尾旁白页；只剩一个场景（落地草地加序章小屋），新角色从 7 种减到 3 种（北方女巫、芒奇金人、多萝西奥兹装），时长从 12–15 分钟减到约 6–8 分钟。v1 留在 git 历史里。
> 原著依据：L. Frank Baum《The Wonderful Wizard of Oz》（1900，公有领域，Project Gutenberg #55）第二章“The Council with the Munchkins”，第三章“How Dorothy Saved the Scarecrow”前半（到在博克家过夜、第二天重新上路为止；路边玉米地和稻草人归第二章）。
> 英文台词尽量直接用原文；中文是我们自己的翻译，写给 9 岁左右的孩子：句子短、口气温柔、像绘本。

---

## 0. 概要

> “这场龙卷风把屋子放下得很轻——就龙卷风来说——放在了一片美丽得出奇的土地中央。”
> *The cyclone had set the house down very gently—for a cyclone—in the midst of a country of marvelous beauty.*

- **时长**：约 6–8 分钟。
- **一句话**：多萝西在昏暗的屋子里醒来，推开门，光把她整个人吞掉，再把彩色的奥兹还给她。她遇见芒奇金人和北方女巫，得到银鞋和额头上的吻，收拾好行李，锁上门，踏上黄砖路。之后芒奇金国和博克家的一夜用旁白页讲完。
- **本章最重要的镜头**：1-2 推开门，光线涌入（全游戏最重要的镜头，打磨优先级最高）。
- **情感线**：害怕、想家（哭）→ 被善意接住（礼物、吻）→ 自己收拾好行李出发。

### 场景（只有一个）

| 地点 | 说明 |
|---|---|
| **落地的草地** | 序章的小屋落在草地上，一角压着坏女巫。周围：绿草地、几棵挂着果子的大树、花坡、几只彩色的鸟、不远处一条小溪（只是风景）。草地边有三条小路，其中一条是黄砖路。远处能看到一座蓝色圆顶的芒奇金小屋（背景） |
| **小屋室内**（复用序章） | 门打开前是灰的，门开后恢复真实颜色（旧旧的、褪色的堪萨斯木屋）。阳光从窗户照进来 |

### 色彩

- 开场在屋里：屋内偏暗，只有窗外的日光和门缝的细光，光里飘着尘埃。紧张感还在。
- 1-2 推开门（用户决定，2026-11-02，不靠灰度）：门外强光涌进，门开得越大光越多，约 0.8 s 过曝到门洞全白，屋内和多萝西仍看得清；再用约 2.8 s 平滑落回，露出饱和鲜艳的奥兹。门声、音效和音乐都从门开始转的那一帧起，音乐在回落时展开，第一句台词约 2.6 s。约 3.6 s 后屋内灯光恢复正常，之后进屋不会暗。玩家全程能转视角、能走。I 模式和 E 跳过不做过曝，直接到结束状态。调灰开关（`ColorGrade.k_GrayKansas`）打开时走旧的灰变彩。详见 `docs/reviews/ch1-door-light-20261102/`。
- 小屋本来就按真实颜色做，所以彩色之后屋子依然旧旧的，正好衬出奥兹国的鲜艳，不用额外做资产。
- 芒奇金国的主色是**蓝色**（原著：东方的人最喜欢蓝色），女巫的颜色是**白色**。

### 操作

WASD 移动、鼠标看、Shift 快跑、F 互动（**永远是 F**）、空格推进对白和旁白。没有跳跃、没有失败、没有计时。新教学只有一个：托托跟随（1-9）。

---

## 1. 步骤表

台词全文见第 3 节。约 60 秒没有进展时显示对应的 `ch1_hint_*`（见 PRD 4.4）。

| 步骤 | 目标文字 | 发生什么 | 玩家做什么 | 估时 |
|---|---|---|---|---|
| 1-0 | — | 章节标题卡 `ch1_title`。旁白页 2 页：`ch1_intro_1`（黑底纯文字，接着序章结尾的黑屏）、`ch1_intro_2`（有插画） | 空格翻页 | 0:30 |
| 1-1 | 打开门看看 | 多萝西在自己的小床上。托托用凉凉的小鼻子拱她的脸，呜呜叫。屋里还是灰的，只有窗口那道阳光是暖的。`ch1_dor_001` | F 起床；走到门口 | 0:30 |
| 1-2 | — | **变彩色。** 按 F 开门，颜色从门口涌进来，镜头慢慢推出门外。多萝西惊叫 `ch1_dor_002`。旁白字幕 `ch1_narr_reveal_1`、`ch1_narr_reveal_2`（盖在画面上，不切黑屏） | F 开门，然后看 | 0:40 |
| 1-3 | 看看四周（{0}/3） | 自由走动。三处会发亮的风景：花坡、树上的鸟、小溪。走近按 F，多萝西各说一句（`ch1_dor_003`～`005`） | 走过去按 F，共 3 处 | 0:50 |
| 1-4 | 去屋角看看 | 铃铛声。三个芒奇金人和北方女巫从树林里走出来，停在几步外说悄悄话。女巫走上前鞠躬说话。女巫指向屋角 | 空格推进；走到屋角按 F 看一看：大木梁下伸出两只穿尖头**银鞋**的脚（远景，不给特写） | 1:00 |
| 1-5 | — | 对白：坏女巫是谁、北方女巫自我介绍。芒奇金人大叫一声：脚不见了，只剩银鞋。女巫抖掉鞋里的灰递给她；芒奇金人说鞋子有魔力但不知道是什么。多萝西把鞋拿进屋放在桌上（淡出淡入，不用玩家操作） | 空格推进；F 接过银鞋 | 1:00 |
| 1-6 | — | 多萝西问回家的路：三个芒奇金人说东、南、西都是大沙漠，女巫说北方也一样。多萝西哭了，芒奇金人掏出手帕陪她哭。女巫把帽尖顶在鼻尖上数“一、二、三”，帽子变成石板，屏幕上显示粉笔字 `ch1_slate`。翡翠城、奥兹、要走着去、额头上的吻（2026-10-31 起不再用模型表演，改为一张全屏插画页 `ch1_kiss_cut`，插画是 ART-211，空格翻页）、黄砖路、告别。芒奇金人鞠躬离开，女巫用左脚跟转三圈消失，托托冲着空地汪汪叫 | 空格推进 | 2:00 |
| 1-7 | 准备出发（{0}/3） | 旁白字幕 `ch1_narr_ready`。屋里三处发亮，**顺序随意**：①床边钉子上的蓝白格子裙：她在洗脸架前洗脸，画面上弹出一张绘本插画页 `ch1_kiss_page`（水盆里映出她额头上一个圆圆的、发亮的印子，2D 插画，不靠 3D 模型表现），配 `ch1_dor_018`；翻过这一页后画面淡出，换好裙子、戴上粉色遮阳帽，淡入（`ch1_narr_dress`）；②碗柜：往小篮子里装面包，盖一块白布；③桌上的银鞋：先看看旧鞋（`ch1_dor_019`），再试穿（`ch1_dor_020`、`ch1_narr_shoes`） | 依次走过去按 F，共 3 处 | 1:20 |
| 1-8 | 锁好门 | 提起篮子：`ch1_dor_021`。出门转身 | F 关门锁好（旁白字幕 `ch1_narr_lock`） | 0:20 |
| 1-9 | 找到黄砖铺的路 | 草地边三条小路：草径、土路、黄砖路（走错几步托托会叫你回来）。教学 `ui_tut_follow`。踩上黄砖：`ch1_dor_022`，银鞋发出清脆的叮叮声，旁白字幕 `ch1_narr_road`。走一小段后进入结尾 | 走到黄砖路上，走一小段 | 0:40 |
| 1-10 | — | 结尾旁白页 3 页：`ch1_end_1`（芒奇金国一路的风景和鞠躬的人）、`ch1_end_2`（傍晚到了博克家，草坪上的宴会，住了一夜）、`ch1_end_3`（第二天告别朋友，再次沿着黄砖路出发）。显示“第一章 · 完”。在大地图上，玩家随后可以自己继续走，并自动播放两句引子：`ch1_dor_onward`、`ch1_narr_onward`，引导玩家沿黄砖路走向第二章 | 空格翻页 | 0:40 |

**见面的站位（2026-11-02）**：看鸟只能在屋子右前方一个固定点 1 m 内触发（多萝西的固定点 (8, -9)），触发后画面淡出一下，把她放到固定点，视角落在三只鸟身上，玩家仍可随时转视角。女巫、三个芒奇金人和托托都站固定点，不再跟着多萝西的位置变化，所以不会嵌进小屋。鸟树换成 Tree_6（CC0，见 `SourceArt/free_assets_bird_tree/README.md`），三只鸟站在一根横枝上。银鞋离墙 0.28 m。

合计上限约 9:30，实际预计 6–8 分钟。

### 跟原著的出入

| 改动 | 原著 | 原因 |
|---|---|---|
| 1-3 加了“看看四周（3 处）” | 她“站在门口，热切地看着这些奇怪又美丽的景象” | 让玩家亲手看一遍刚变彩色的世界；三句台词是我们写的。不需要新资产 |
| 1-5 放银鞋自动完成 | 她把鞋拿进屋放在桌上，再出来 | 省一个来回 |
| 1-7 洗脸时用一张插画页发现额头的印子 | 只说“这是多萝西过了一会儿才发现的”；她出发前“仔细地洗了脸” | 原著没写怎么发现，洗脸正好在原著里。用户担心 3D 模型表现不出水面倒影和额头的光，所以改成 2D 插画页（2026-10-26 用户决定） |
| 1-7 删掉吃早饭、打水、摘果子 | 她切面包抹黄油、去小溪打水、摘果子 | 精简 |
| 1-10 芒奇金国、博克家改成旁白页 | 一路上的风景，博克家的宴会、过夜、早饭、宝宝 | 精简：这一段要一个新房子、一个室内、四种新角色，玩法却只有“坐下来看” |
| 删掉的对白 | 四个女巫、艾姆婶婶说女巫早死光了、“文明国家”、奥兹是谁、“他是好人吗” | 太长；西方女巫和奥兹的真面目第一版用不到 |

**PRD 的小更正**：PRD 原来写“芒奇金村里换上蓝白格子裙”，原著是她在**自己的小屋里**换的；“北方好女巫只做光效”也和原著不符，演不出帽子变石板和吻。这两处已在 PRD 里改了。

---

## 2. 旁白页和插画需求

- **旁白页**（全屏绘本页，上图下文）：6 页，其中 `ch1_intro_1` 是黑底纯文字页，不要插画，所以插画有 **5 张**（含 1-7 的吻印插画页）。
- **旁白字幕**：彩色世界里不切黑屏，用对白框显示、不带说话人名字。共 7 条。

插画统一要求沿用序章（ART-050 起）：STYLE B，1536x1024，四周淡出到深色，图里没有文字。第一章的插画**颜色正常、明亮**，和序章的灰褐色形成对比。结尾三页的芒奇金人、博克家只出现在 2D 插画里，**不建模**。

| 页 | 键 | 原著段落 | 插画（给 ChatGPT 的一句话） |
|---|---|---|---|
| 1 | `ch1_intro_1` | 第二章第 1 段第 1 句 | 无插画（黑底纯文字） |
| 2 | `ch1_intro_2` | 第二章第 1 段末句 | 灰色的小屋里，一道明亮的金色阳光从山墙的小窗斜照进来铺满房间，是灰色里唯一的暖色；多萝西刚坐起来，托托站在关着的门前回头看她。 *The same faded gray one-room cabin, a single bright golden shaft of sunshine pouring through the small gable window and flooding the room, the only warm color in the gray; {DOROTHY} just sitting up in her small bed, {TOTO} at the closed door looking back at her.* |
| 3 | `ch1_end_1` | 第三章“她一边走一边惊讶……芒奇金人的房子都是圆的” | 阳光下的黄砖路穿过淡蓝色篱笆和庄稼地，路边一座圆形、大圆顶、全蓝的小屋，几个戴尖顶铃铛帽的芒奇金人走出门朝她深深鞠躬，多萝西和托托走在路上。 *A sunny yellow brick road winding between neat pale-blue fences and rich fields of grain and vegetables, a round blue house with a big dome roof beside it, a few small Munchkins in blue pointed hats with tiny bells bowing low at their door; {DOROTHY_OZ} and {TOTO} walking along the road.* |
| 4 | `ch1_end_2` | 第三章“傍晚……五个小提琴手……大长桌” | 傍晚，一座比别家大的蓝色圆顶房子前，绿草坪上芒奇金男男女女在跳舞，五个小小的小提琴手在拉琴，长桌上摆满水果、坚果、馅饼和蛋糕；多萝西坐在长椅上看，托托在她脚边。 *Golden evening on the green lawn before a larger round blue domed house: Munchkin men and women dancing, five little fiddlers playing, a long table loaded with fruits, nuts, pies and cakes; {DOROTHY_OZ} watching from a settee with {TOTO} at her feet.* |
| 4b | `ch1_kiss_page` | 第二章“北方女巫的吻……留下一个圆圆的、发亮的印子，这是多萝西过了一会儿才发现的” | 近景：多萝西在洗脸架前低头看着搪瓷盆，水面倒映出她的脸，额头正中有一个圆圆的、柔和发光的印子，她惊讶地摸着额头，托托扒着洗脸架往上看。 *Close view: {DOROTHY} bending over the enamel washbasin on the old washstand, her face reflected in the water with a small round softly glowing mark in the middle of her forehead, one hand touching her forehead in wonder, {TOTO} with his paws up on the washstand looking up at her. Warm morning light, the gray cabin now in its real faded colours.* |
| 5 | `ch1_end_3` | 第三章“她向朋友们道别，再一次沿着黄砖路出发了” | 从背后看：早晨，多萝西提着篮子、托托跟在旁边，沿着黄砖路走向远方，芒奇金人在院门口挥手。 *From behind, in fresh morning light: {DOROTHY_OZ} with her basket and {TOTO} trotting beside her, walking away along the yellow brick road between blue fences, small Munchkins waving from a gate behind them.* |

`{DOROTHY_OZ}` 是新的奥兹装角色设定，要先在 `STYLE_GUIDE.md` 里写好（见第 4 节）。

---

## 3. 全部文字

### 3.1 审阅表

标注：**原著** = 英文一字不改照抄原文（只去掉夹在台词中间的“said Dorothy”这类说话人标注，标注前的逗号随之改成句号；`--` 换成 `—`）；**原著节选** = 原文里的词句，删掉了中间的叙述或部分句子；**改写** = 原著有这件事，台词是我们按原著写的；空白 = 原创。

#### 标题和旁白

| 键 | 说话人 | zh-Hans | en | 标注 |
|---|---|---|---|---|
| ch1_title | — | 第一章 · 芒奇金人 | Chapter One · The Munchkins | 标题 |
| ch1_intro_1 | 旁白页 | 突然，一下又急又猛的震动把多萝西震醒了。要不是她正躺在软软的床上，说不定会受伤呢。 | She was awakened by a shock, so sudden and severe that if Dorothy had not been lying on the soft bed she might have been hurt. | 原著 |
| ch1_intro_2 | 旁白页 | 多萝西坐起来，发现屋子不动了。屋里也不黑，明亮的阳光从窗户照进来，洒满了整个小屋。 | Dorothy sat up and noticed that the house was not moving; nor was it dark, for the bright sunshine came in at the window, flooding the little room. | 原著 |
| ch1_narr_reveal_1 | 旁白字幕 | 龙卷风把屋子放下得很轻——就龙卷风来说——放在了一片美丽得出奇的土地中央。 | The cyclone had set the house down very gently—for a cyclone—in the midst of a country of marvelous beauty. | 原著 |
| ch1_narr_reveal_2 | 旁白字幕 | 这里到处是绿油油的草地和挂满果子的大树，花开得一坡一坡的，羽毛鲜艳的鸟儿在树丛里唱歌、飞来飞去。 | There were lovely patches of greensward all about, with stately trees bearing rich and luscious fruits. Banks of gorgeous flowers were on every hand, and birds with rare and brilliant plumage sang and fluttered in the trees and bushes. | 原著 |
| ch1_narr_ready | 旁白字幕 | 只剩下多萝西一个人了。她开始为去翡翠城的旅程做准备。 | When Dorothy was left alone she set about making ready for the journey to the City of Emeralds. | 原著节选 |
| ch1_narr_dress | 旁白字幕 | 那是一条蓝白格子的布裙。蓝色洗了很多次，有点褪色了，可还是很好看。 | It was gingham, with checks of white and blue; and although the blue was somewhat faded with many washings, it was still a pretty frock. | 原著 |
| ch1_narr_shoes | 旁白字幕 | 她脱下旧皮鞋，试了试银鞋。银鞋正合脚，就像是专门为她做的一样。 | She took off her old leather shoes and tried on the silver ones, which fitted her as well as if they had been made for her. | 原著 |
| ch1_narr_lock | 旁白字幕 | 她关上门，锁好，把钥匙小心地放进了裙子口袋里。 | She closed the door, locked it, and put the key carefully in the pocket of her dress. | 原著 |
| ch1_narr_road | 旁白字幕 | 很快，她就轻快地朝翡翠城走去，银鞋踩在硬硬的黄砖路上，发出快活的叮叮声。 | Within a short time she was walking briskly toward the Emerald City, her silver shoes tinkling merrily on the hard, yellow road-bed. | 原著 |
| ch1_end_1 | 旁白页 | 一路上，多萝西惊讶地发现这里的风景真美。路边时不时有一座房子，人们走出来看她，向她深深鞠躬。芒奇金人的房子都是圆的，顶上是个大圆顶，全都涂成了蓝色。 | She was surprised, as she walked along, to see how pretty the country was about her. Once in a while she would pass a house, and the people came out to look at her and bow low as she went by. The houses of the Munchkins were odd-looking dwellings, for each was round, with a big dome for a roof. | 原著节选 |
| ch1_end_2 | 旁白页 | 傍晚，她来到一座比别家都大一些的房子前。草坪上，许多人正在跳舞。主人博克请她吃了一顿丰盛的晚饭，多萝西就在那里住了一夜。 | Toward evening she came to a house rather larger than the rest. On the green lawn before it many men and women were dancing. Dorothy ate a hearty supper and was waited upon by the rich Munchkin himself, whose name was Boq. | 原著节选 |
| ch1_end_3 | 旁白页 | 第二天早上，她向朋友们道了别，又一次沿着黄砖路出发了。 | She bade her friends good-bye, and again started along the road of yellow brick. | 原著 |
| ch1_end_card | — | 第一章 · 完 | End of Chapter One | |

#### 目标提示

| 键 | 说话人 | zh-Hans | en | 标注 |
|---|---|---|---|---|
| ch1_obj_door | — | 打开门看看 | Open the door and look outside | 1-1 |
| ch1_obj_look | — | 看看四周（{0}/3） | Look around ({0}/3) | 1-3 |
| ch1_obj_corner | — | 去屋角看看 | Look at the corner of the house | 1-4 |
| ch1_obj_ready | — | 准备出发（{0}/3） | Get ready for the journey ({0}/3) | 1-7 |
| ch1_obj_lock | — | 锁好门 | Lock the door | 1-8 |
| ch1_obj_road | — | 找到黄砖铺的路 | Find the road paved with yellow brick | 1-9 |

#### 1-1 ～ 1-3 醒来、开门、看四周

| 键 | 说话人 | zh-Hans | en | 标注 |
|---|---|---|---|---|
| ch1_dor_001 | 多萝西 | 屋子……不晃了？托托，我们这是在哪儿呀？ | The house... it's stopped moving? Toto, where are we? | |
| ch1_dor_002 | 多萝西 | 啊……！ | Oh...! | 原著：她惊叫了一声 |
| ch1_dor_003 | 多萝西 | 这么多花！堪萨斯连一朵都没有。 | So many flowers! There isn't a single one in all of Kansas. | 花坡 |
| ch1_dor_004 | 多萝西 | 托托，你看那些鸟，羽毛的颜色多漂亮啊！ | Look at those birds, Toto. What bright feathers! | 树上的鸟 |
| ch1_dor_005 | 多萝西 | 小溪哗啦哗啦的，好像在跟我说话。 | The brook is babbling away, as if it's talking to me. | 小溪 |

#### 1-4 ～ 1-5 芒奇金人、北方女巫、银鞋

| 键 | 说话人 | zh-Hans | en | 标注 |
|---|---|---|---|---|
| ch1_witch_001 | 北方女巫 | 欢迎你，最尊贵的女魔法师，欢迎来到芒奇金人的国度。我们真感谢你除掉了东方的坏女巫，让我们的人民重获自由。 | You are welcome, most noble Sorceress, to the land of the Munchkins. We are so grateful to you for having killed the Wicked Witch of the East, and for setting our people free from bondage. | 原著。先深深鞠一躬 |
| ch1_dor_006 | 多萝西 | 您真好。可是一定是弄错了，我从来没有伤害过谁呀。 | You are very kind, but there must be some mistake. I have not killed anything. | 原著 |
| ch1_witch_002 | 北方女巫 | 是你的房子干的嘛，那也一样。瞧！她的两只脚还从木头底下伸出来呢。 | Your house did, anyway, and that is the same thing. See! There are her two feet, still sticking out from under a block of wood. | 原著节选。笑着说，指向屋角 |
| ch1_dor_007 | 多萝西 | 哎呀！哎呀！一定是屋子掉下来压住她了。这可怎么办呀？ | Oh, dear! Oh, dear! The house must have fallen on her. Whatever shall we do? | 原著。看过屋角后 |
| ch1_witch_003 | 北方女巫 | 已经没有什么办法啦。 | There is nothing to be done. | 原著。平静地 |
| ch1_dor_008 | 多萝西 | 可她是谁呀？ | But who was she? | 原著 |
| ch1_witch_004 | 北方女巫 | 她是东方的坏女巫。很多年来，她让芒奇金人没日没夜地给她干活。现在大家都自由了，所以才这么感谢你。 | She was the Wicked Witch of the East, as I said. She has held all the Munchkins in bondage for many years, making them slave for her night and day. Now they are all set free, and are grateful to you for the favor. | 原著 |
| ch1_dor_009 | 多萝西 | 那你也是芒奇金人吗？ | Are you a Munchkin? | 原著 |
| ch1_witch_005 | 北方女巫 | 不是，不过我是他们的朋友。他们派了一个跑得飞快的信使来找我，我马上就赶来了。我是北方女巫。 | No, but I am their friend, although I live in the land of the North. When they saw the Witch of the East was dead the Munchkins sent a swift messenger to me, and I came at once. I am the Witch of the North. | 原著 |
| ch1_dor_010 | 多萝西 | 天哪！你是真的女巫吗？ | Oh, gracious! Are you a real witch? | 原著 |
| ch1_witch_006 | 北方女巫 | 是呀。不过我是个好女巫，大家都喜欢我。 | Yes, indeed. But I am a good witch, and the people love me. | 原著节选 |
| ch1_mk1_001 | 芒奇金人 | 看哪！ | Look! | 原著：芒奇金人大叫一声，指着屋角 |
| ch1_witch_007 | 北方女巫 | 她太老了，太阳一晒，一下子就干掉了，再也不会回来啦。不过这双银鞋归你了，你可以穿上它。 | She was so old that she dried up quickly in the sun. That is the end of her. But the silver shoes are yours, and you shall have them to wear. | 原著。笑着说；抖掉鞋里的灰，递给她 |
| ch1_mk1_002 | 芒奇金人 | 东方女巫可宝贝这双银鞋了。它们好像有某种魔力，可到底是什么，我们一直都不知道。 | The Witch of the East was proud of those silver shoes, and there is some charm connected with them; but what it is we never knew. | 原著 |

#### 1-6 回家的路、石板、吻

| 键 | 说话人 | zh-Hans | en | 标注 |
|---|---|---|---|---|
| ch1_dor_011 | 多萝西 | 我好想回到婶婶和叔叔身边，他们一定很担心我。你们能帮我找到回家的路吗？ | I am anxious to get back to my aunt and uncle, for I am sure they will worry about me. Can you help me find my way? | 原著 |
| ch1_mk1_003 | 芒奇金人 | 东边离这儿不远，有一片大沙漠，谁也没法活着走过去。 | At the East, not far from here, there is a great desert, and none could live to cross it. | 原著。大家先互相看看，再摇摇头 |
| ch1_mk2_001 | 芒奇金人 | 南边也一样，我去过，亲眼见过。 | It is the same at the South, for I have been there and seen it. | 原著节选 |
| ch1_mk3_001 | 芒奇金人 | 听说西边也一样。那里归西方的坏女巫管，你要是从她那儿过，她会抓你去给她干活的。 | I am told that it is the same at the West. And that country, where the Winkies live, is ruled by the Wicked Witch of the West, who would make you her slave if you passed her way. | 原著。中文略去“温基人” |
| ch1_witch_008 | 北方女巫 | 北方是我的家，它的边上也是那片围着奥兹国的大沙漠。孩子，恐怕你只能和我们住在一起了。 | The North is my home, and at its edge is the same great desert that surrounds this Land of Oz. I'm afraid, my dear, you will have to live with us. | 原著 |
| ch1_dor_012 | 多萝西 | 可是……可是我想回家…… | But... but I want to go home... | 原著：多萝西哭了起来。芒奇金人掏出手帕陪她一起哭 |
| ch1_witch_009 | 北方女巫 | 一、二、三！ | One, two, three! | 原著。帽尖顶在鼻尖上，郑重地数 |
| ch1_slate | 石板（粉笔字） | 让多萝西去翡翠城 | LET DOROTHY GO TO THE CITY OF EMERALDS | 原著。全屏粉笔字，图里不画字 |
| ch1_witch_010 | 北方女巫 | 孩子，你的名字叫多萝西吗？ | Is your name Dorothy, my dear? | 原著 |
| ch1_dor_013 | 多萝西 | 是的。 | Yes. | 原著。擦擦眼泪，抬起头 |
| ch1_witch_011 | 北方女巫 | 那你一定要去翡翠城。也许奥兹会帮你。 | Then you must go to the City of Emeralds. Perhaps Oz will help you. | 原著 |
| ch1_dor_014 | 多萝西 | 翡翠城在哪儿呀？ | Where is this city? | 原著 |
| ch1_witch_012 | 北方女巫 | 就在这个国家的正中央，归伟大的魔法师奥兹管。 | It is exactly in the center of the country, and is ruled by Oz, the Great Wizard. | 原著节选 |
| ch1_dor_015 | 多萝西 | 我怎么去那儿呢？ | How can I get there? | 原著 |
| ch1_witch_013 | 北方女巫 | 你得走着去。路很远，有时候风景很美，有时候又黑又可怕。不过，我会用我会的所有魔法保护你。 | You must walk. It is a long journey, through a country that is sometimes pleasant and sometimes dark and terrible. However, I will use all the magic arts I know of to keep you from harm. | 原著 |
| ch1_dor_016 | 多萝西 | 你不能陪我一起去吗？ | Won't you go with me? | 原著。恳求 |
| ch1_witch_014 | 北方女巫 | 不，我不能去。不过我会给你一个吻。被北方女巫吻过的人，谁也不敢伤害她。 | No, I cannot do that, but I will give you my kiss, and no one will dare injure a person who has been kissed by the Witch of the North. | 原著。之后轻轻吻她的额头 |
| ch1_witch_015 | 北方女巫 | 去翡翠城的路是用黄砖铺的，你不会走错的。 | The road to the City of Emeralds is paved with yellow brick, so you cannot miss it. | 原著 |
| ch1_witch_016 | 北方女巫 | 见到奥兹的时候别害怕，把你的故事讲给他听，请他帮帮你。再见了，孩子。 | When you get to Oz do not be afraid of him, but tell your story and ask him to help you. Good-bye, my dear. | 原著 |
| ch1_mk2_002 | 芒奇金人 | 祝你一路顺风！ | A pleasant journey to you! | 改写：三个芒奇金人鞠躬祝她一路顺风，然后穿过树林走了 |
| ch1_dor_017 | 多萝西 | 她是女巫嘛，当然会这样消失啦。 | She's a witch, Toto. Of course she'd vanish like that. | 改写：多萝西知道她是女巫，一点也不吃惊。托托冲着空地汪汪叫之后 |

#### 1-7 ～ 1-9 准备出发、锁门、黄砖路

| 键 | 说话人 | zh-Hans | en | 标注 |
|---|---|---|---|---|
| ch1_kiss_cut | 旁白页（插画 ART-211） | 北方女巫走到多萝西跟前，在她的额头上轻轻吻了一下。 | Then she came close to Dorothy and kissed her gently on the forehead. | 原著。2026-10-31 用户：吻改成插画页 |
| ch1_kiss_page | 旁白页（插画） | 北方女巫亲过的地方，留下了一个圆圆的、亮亮的印子。多萝西过了一会儿才发现它。 | The kiss of the Witch of the North left a round, shining mark, as Dorothy found out soon after. | 改写。配插画，见第 2 节 4b |
| ch1_dor_018 | 多萝西 | 咦？我额头上怎么亮晶晶的？……是北方女巫亲过的地方！ | Oh? What's that shining on my forehead? ...It's where the Witch of the North kissed me! | 插画页上显示。原著：吻留下一个圆圆的、发亮的印子 |
| ch1_dor_019 | 多萝西 | 托托，这双旧鞋可走不了远路呀。 | They surely will never do for a long journey, Toto. | 原著。看着脚上的旧鞋；托托摇摇尾巴 |
| ch1_dor_020 | 多萝西 | 不知道它们合不合我的脚。穿它走远路正好，因为它永远也磨不坏。 | I wonder if they will fit me. They would be just the thing to take a long walk in, for they could not wear out. | 原著。看着桌上的银鞋 |
| ch1_dor_021 | 多萝西 | 走吧，托托。我们去翡翠城，问问伟大的奥兹怎么回堪萨斯。 | Come along, Toto. We will go to the Emerald City and ask the Great Oz how to get back to Kansas again. | 原著。提起篮子 |
| ch1_dor_022 | 多萝西 | 就是这条！黄砖铺的路。 | This is it! The road of yellow brick. | 踩上黄砖时 |

#### 卡住时的提示（约 60 秒没有进展）

| 键 | 说话人 | zh-Hans | en | 标注 |
|---|---|---|---|---|
| ch1_hint_door | 提示 | 托托一直在门口嗅来嗅去…… | Toto keeps sniffing at the door... | 1-1 |
| ch1_hint_look | 提示 | 花、鸟、小溪……走近一点看看吧。 | Flowers, birds, a brook... go and take a closer look. | 1-3 |
| ch1_hint_corner | 提示 | 芒奇金人都盯着屋子的一角。 | The Munchkins keep staring at one corner of the house. | 1-4 |
| ch1_hint_ready | 提示 | 还差什么呢？看看床边的钉子、碗柜和桌子。 | What's still missing? Look at the peg by the bed, the cupboard and the table. | 1-7 |
| ch1_hint_road | 提示 | 托托跑到了黄色的那条路上，正回头看着你。 | Toto has run onto the yellow road and is looking back at you. | 1-9 |
| ch1_hint_wrongway | 提示 | 托托汪汪叫着，想让你回到黄砖路上。 | Toto barks — he wants you back on the yellow brick road. | 1-9 走错路 |

#### 界面文字（写进 `UI.tsv`，沿用 `spk_`、`ui_` 前缀）

| 键 | 说话人 | zh-Hans | en | 标注 |
|---|---|---|---|---|
| spk_witch_north | — | 北方女巫 | The Witch of the North | 说话人 |
| spk_munchkin | — | 芒奇金人 | Munchkin | 说话人（三个人共用） |
| spk_hint | — | 提示 | Hint | 说话人（如果提示走对白框） |
| ui_tut_follow | — | 托托会一直跟在你身后 | Toto will follow you | 教学 |
| ui_prompt_getup | — | F  起床 | F  Get up | |
| ui_prompt_open | — | F  开门 | F  Open the door | |
| ui_prompt_look | — | F  看一看 | F  Take a look | |
| ui_prompt_take | — | F  接过银鞋 | F  Take the silver shoes | |
| ui_prompt_dress | — | F  洗脸，换上格子裙 | F  Wash and put on the gingham dress | |
| ui_prompt_basket | — | F  往篮子里装面包 | F  Fill the basket with bread | |
| ui_prompt_shoes | — | F  试穿银鞋 | F  Try on the silver shoes | |
| ui_prompt_lift | — | F  提起篮子 | F  Pick up the basket | |
| ui_prompt_lock | — | F  关门，锁好 | F  Close and lock the door | |

`ui_continue`、`ui_skip`、`ui_tut_sprint` 序章已有，直接复用。

### 3.2 可以直接导入的 TSV

下面两块由 3.1 的表格用脚本生成，内容完全一致。第一块存成 `Assets/_Project/Localization/Source/Ch1.tsv`，第二块追加到 `UI.tsv` 末尾，然后跑菜单 `YBR/Setup/3. Import Localization Tables`。**等用户审阅通过后再导入。**

```tsv
key	zh-Hans	en
# Keys marked 原著 in docs/chapters/ch1_first_day_in_oz.md quote L. Frank Baum (1900, public domain). Chinese is our own translation.
ch1_title	第一章 · 芒奇金人	Chapter One · The Munchkins
ch1_intro_1	突然，一下又急又猛的震动把多萝西震醒了。要不是她正躺在软软的床上，说不定会受伤呢。	She was awakened by a shock, so sudden and severe that if Dorothy had not been lying on the soft bed she might have been hurt.
ch1_intro_2	多萝西坐起来，发现屋子不动了。屋里也不黑，明亮的阳光从窗户照进来，洒满了整个小屋。	Dorothy sat up and noticed that the house was not moving; nor was it dark, for the bright sunshine came in at the window, flooding the little room.
ch1_narr_reveal_1	龙卷风把屋子放下得很轻——就龙卷风来说——放在了一片美丽得出奇的土地中央。	The cyclone had set the house down very gently—for a cyclone—in the midst of a country of marvelous beauty.
ch1_narr_reveal_2	这里到处是绿油油的草地和挂满果子的大树，花开得一坡一坡的，羽毛鲜艳的鸟儿在树丛里唱歌、飞来飞去。	There were lovely patches of greensward all about, with stately trees bearing rich and luscious fruits. Banks of gorgeous flowers were on every hand, and birds with rare and brilliant plumage sang and fluttered in the trees and bushes.
ch1_narr_ready	只剩下多萝西一个人了。她开始为去翡翠城的旅程做准备。	When Dorothy was left alone she set about making ready for the journey to the City of Emeralds.
ch1_narr_dress	那是一条蓝白格子的布裙。蓝色洗了很多次，有点褪色了，可还是很好看。	It was gingham, with checks of white and blue; and although the blue was somewhat faded with many washings, it was still a pretty frock.
ch1_narr_shoes	她脱下旧皮鞋，试了试银鞋。银鞋正合脚，就像是专门为她做的一样。	She took off her old leather shoes and tried on the silver ones, which fitted her as well as if they had been made for her.
ch1_narr_lock	她关上门，锁好，把钥匙小心地放进了裙子口袋里。	She closed the door, locked it, and put the key carefully in the pocket of her dress.
ch1_narr_road	很快，她就轻快地朝翡翠城走去，银鞋踩在硬硬的黄砖路上，发出快活的叮叮声。	Within a short time she was walking briskly toward the Emerald City, her silver shoes tinkling merrily on the hard, yellow road-bed.
ch1_end_1	一路上，多萝西惊讶地发现这里的风景真美。路边时不时有一座房子，人们走出来看她，向她深深鞠躬。芒奇金人的房子都是圆的，顶上是个大圆顶，全都涂成了蓝色。	She was surprised, as she walked along, to see how pretty the country was about her. Once in a while she would pass a house, and the people came out to look at her and bow low as she went by. The houses of the Munchkins were odd-looking dwellings, for each was round, with a big dome for a roof.
ch1_end_2	傍晚，她来到一座比别家都大一些的房子前。草坪上，许多人正在跳舞。主人博克请她吃了一顿丰盛的晚饭，多萝西就在那里住了一夜。	Toward evening she came to a house rather larger than the rest. On the green lawn before it many men and women were dancing. Dorothy ate a hearty supper and was waited upon by the rich Munchkin himself, whose name was Boq.
ch1_end_3	第二天早上，她向朋友们道了别，又一次沿着黄砖路出发了。	She bade her friends good-bye, and again started along the road of yellow brick.
ch1_end_card	第一章 · 完	End of Chapter One
ch1_obj_door	打开门看看	Open the door and look outside
ch1_obj_look	看看四周（{0}/3）	Look around ({0}/3)
ch1_obj_corner	去屋角看看	Look at the corner of the house
ch1_obj_ready	准备出发（{0}/3）	Get ready for the journey ({0}/3)
ch1_obj_lock	锁好门	Lock the door
ch1_obj_road	找到黄砖铺的路	Find the road paved with yellow brick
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
ch1_witch_004	她是东方的坏女巫。很多年来，她让芒奇金人没日没夜地给她干活。现在大家都自由了，所以才这么感谢你。	She was the Wicked Witch of the East, as I said. She has held all the Munchkins in bondage for many years, making them slave for her night and day. Now they are all set free, and are grateful to you for the favor.
ch1_dor_009	那你也是芒奇金人吗？	Are you a Munchkin?
ch1_witch_005	不是，不过我是他们的朋友。他们派了一个跑得飞快的信使来找我，我马上就赶来了。我是北方女巫。	No, but I am their friend, although I live in the land of the North. When they saw the Witch of the East was dead the Munchkins sent a swift messenger to me, and I came at once. I am the Witch of the North.
ch1_dor_010	天哪！你是真的女巫吗？	Oh, gracious! Are you a real witch?
ch1_witch_006	是呀。不过我是个好女巫，大家都喜欢我。	Yes, indeed. But I am a good witch, and the people love me.
ch1_mk1_001	看哪！	Look!
ch1_witch_007	她太老了，太阳一晒，一下子就干掉了，再也不会回来啦。不过这双银鞋归你了，你可以穿上它。	She was so old that she dried up quickly in the sun. That is the end of her. But the silver shoes are yours, and you shall have them to wear.
ch1_mk1_002	东方女巫可宝贝这双银鞋了。它们好像有某种魔力，可到底是什么，我们一直都不知道。	The Witch of the East was proud of those silver shoes, and there is some charm connected with them; but what it is we never knew.
ch1_dor_011	我好想回到婶婶和叔叔身边，他们一定很担心我。你们能帮我找到回家的路吗？	I am anxious to get back to my aunt and uncle, for I am sure they will worry about me. Can you help me find my way?
ch1_mk1_003	东边离这儿不远，有一片大沙漠，谁也没法活着走过去。	At the East, not far from here, there is a great desert, and none could live to cross it.
ch1_mk2_001	南边也一样，我去过，亲眼见过。	It is the same at the South, for I have been there and seen it.
ch1_mk3_001	听说西边也一样。那里归西方的坏女巫管，你要是从她那儿过，她会抓你去给她干活的。	I am told that it is the same at the West. And that country, where the Winkies live, is ruled by the Wicked Witch of the West, who would make you her slave if you passed her way.
ch1_witch_008	北方是我的家，它的边上也是那片围着奥兹国的大沙漠。孩子，恐怕你只能和我们住在一起了。	The North is my home, and at its edge is the same great desert that surrounds this Land of Oz. I'm afraid, my dear, you will have to live with us.
ch1_dor_012	可是……可是我想回家……	But... but I want to go home...
ch1_witch_009	一、二、三！	One, two, three!
ch1_slate	让多萝西去翡翠城	LET DOROTHY GO TO THE CITY OF EMERALDS
ch1_witch_010	孩子，你的名字叫多萝西吗？	Is your name Dorothy, my dear?
ch1_dor_013	是的。	Yes.
ch1_witch_011	那你一定要去翡翠城。也许奥兹会帮你。	Then you must go to the City of Emeralds. Perhaps Oz will help you.
ch1_dor_014	翡翠城在哪儿呀？	Where is this city?
ch1_witch_012	就在这个国家的正中央，归伟大的魔法师奥兹管。	It is exactly in the center of the country, and is ruled by Oz, the Great Wizard.
ch1_dor_015	我怎么去那儿呢？	How can I get there?
ch1_witch_013	你得走着去。路很远，有时候风景很美，有时候又黑又可怕。不过，我会用我会的所有魔法保护你。	You must walk. It is a long journey, through a country that is sometimes pleasant and sometimes dark and terrible. However, I will use all the magic arts I know of to keep you from harm.
ch1_dor_016	你不能陪我一起去吗？	Won't you go with me?
ch1_witch_014	不，我不能去。不过我会给你一个吻。被北方女巫吻过的人，谁也不敢伤害她。	No, I cannot do that, but I will give you my kiss, and no one will dare injure a person who has been kissed by the Witch of the North.
ch1_witch_015	去翡翠城的路是用黄砖铺的，你不会走错的。	The road to the City of Emeralds is paved with yellow brick, so you cannot miss it.
ch1_witch_016	见到奥兹的时候别害怕，把你的故事讲给他听，请他帮帮你。再见了，孩子。	When you get to Oz do not be afraid of him, but tell your story and ask him to help you. Good-bye, my dear.
ch1_mk2_002	祝你一路顺风！	A pleasant journey to you!
ch1_dor_017	她是女巫嘛，当然会这样消失啦。	She's a witch, Toto. Of course she'd vanish like that.
ch1_kiss_page	北方女巫亲过的地方，留下了一个圆圆的、亮亮的印子。多萝西过了一会儿才发现它。	The kiss of the Witch of the North left a round, shining mark, as Dorothy found out soon after.
ch1_dor_018	咦？我额头上怎么亮晶晶的？……是北方女巫亲过的地方！	Oh? What's that shining on my forehead? ...It's where the Witch of the North kissed me!
ch1_dor_019	托托，这双旧鞋可走不了远路呀。	They surely will never do for a long journey, Toto.
ch1_dor_020	不知道它们合不合我的脚。穿它走远路正好，因为它永远也磨不坏。	I wonder if they will fit me. They would be just the thing to take a long walk in, for they could not wear out.
ch1_dor_021	走吧，托托。我们去翡翠城，问问伟大的奥兹怎么回堪萨斯。	Come along, Toto. We will go to the Emerald City and ask the Great Oz how to get back to Kansas again.
ch1_dor_022	就是这条！黄砖铺的路。	This is it! The road of yellow brick.
ch1_hint_door	托托一直在门口嗅来嗅去……	Toto keeps sniffing at the door...
ch1_hint_look	花、鸟、小溪……走近一点看看吧。	Flowers, birds, a brook... go and take a closer look.
ch1_hint_corner	芒奇金人都盯着屋子的一角。	The Munchkins keep staring at one corner of the house.
ch1_hint_ready	还差什么呢？看看床边的钉子、碗柜和桌子。	What's still missing? Look at the peg by the bed, the cupboard and the table.
ch1_hint_road	托托跑到了黄色的那条路上，正回头看着你。	Toto has run onto the yellow road and is looking back at you.
ch1_hint_wrongway	托托汪汪叫着，想让你回到黄砖路上。	Toto barks — he wants you back on the yellow brick road.
```

```tsv
# Chapter 1 additions
spk_witch_north	北方女巫	The Witch of the North
spk_munchkin	芒奇金人	Munchkin
spk_hint	提示	Hint
ui_tut_follow	托托会一直跟在你身后	Toto will follow you
ui_prompt_getup	F  起床	F  Get up
ui_prompt_open	F  开门	F  Open the door
ui_prompt_look	F  看一看	F  Take a look
ui_prompt_take	F  接过银鞋	F  Take the silver shoes
ui_prompt_dress	F  洗脸，换上格子裙	F  Wash and put on the gingham dress
ui_prompt_basket	F  往篮子里装面包	F  Fill the basket with bread
ui_prompt_shoes	F  试穿银鞋	F  Try on the silver shoes
ui_prompt_lift	F  提起篮子	F  Pick up the basket
ui_prompt_lock	F  关门，锁好	F  Close and lock the door
```

---

## 4. 美术需求

全游戏的资产总表见 PRD 第 6.1 节。第一章新增的只有下面这些，任务和提示词等用户审阅剧本后再写进 `ART_QUEUE.md`。

### 角色（3 个）

| 角色 | 原著依据 | 设计要点 | 动作 |
|---|---|---|---|
| **多萝西 · 奥兹装** `{DOROTHY_OZ}` | 只有一条换洗的裙子，蓝白格子布，蓝色洗得有点褪色；粉色遮阳帽；银鞋 | **不另做模型**：同一个网格，换裙子贴图，加遮阳帽配件，靴子换成银鞋。蓝白小格子，蓝色偏淡。**不要**电影的泡泡袖白衬衫加背带裙、辫子、蝴蝶结 | 复用 |
| **北方女巫** | 和多萝西差不多高的小老太太；满脸皱纹，头发几乎全白，走路有点僵；白袍子从肩膀垂下来打着褶，撒满像钻石一样闪的小星星；白色尖顶圆帽，帽尖高出头顶一尺，帽檐一圈小铃铛 | 慈祥、有点俏皮。**不是**电影里的格琳达：不要粉色大裙、皇冠、魔杖、肥皂泡 | 待机、鞠躬、指、笑、帽子顶鼻尖、吻、转圈消失 |
| **芒奇金人** ×3 | 和多萝西差不多高，但看上去和亨利叔叔差不多老，其中两个有胡子；蓝色尖顶圆帽，帽檐挂小铃铛；一身同样的蓝衣服；锃亮的靴子，靴口翻着一圈深蓝 | 1 个模型，靠蓝色深浅和开关胡子做出 3 个人 | 待机、说悄悄话、鞠躬、指、擦眼泪、走 |

### 道具（6 件）

| 道具 | 说明 |
|---|---|
| 银鞋 | 尖头、低跟的软银便鞋，金属光泽但不刺眼。**绝对不要红色、亮片、高跟** |
| 屋角下的两只脚 | 大木梁下伸出两只穿银鞋的脚，远看即可。**不要**电影里的红白条纹袜，用素色深色长袜 |
| 女巫的帽子 / 石板 | 白色尖顶帽（帽檐一圈小铃铛）；木框黑石板，**图上不写字** |
| 小篮子和白布 | 带提手的小篮子，装面包，盖一块白布 |
| 面包 | 一条面包（放进序章的碗柜） |
| 床边的木钉和挂着的格子裙 | 挂在多萝西小床边 |

芒奇金人的手帕、钥匙只在动作里出现，不单独出图。

### 场景、贴图、插画、界面

| 项 | 说明 |
|---|---|
| 场景主视图 | 落地草地：序章小屋（真实颜色）落在明亮的绿草地上，几棵果树、花坡、彩色小鸟、小溪，草地边三条小路（一条黄砖路），远处一座蓝色圆顶芒奇金房子。同时作为 1-2 变彩色的构图参考 |
| 环境件 | 果树 1 种、花丛 1–2 种、芒奇金圆顶房子 1 座（只当背景，不进去）、彩色小鸟 1 种（简单动画） |
| 贴图 | 奥兹草地、黄砖路、土路 |
| 旁白插画 | 第 2 节的 4 张 |
| 界面 | 第一章标题卡背景；石板粉笔字的字体 |

### 声音（给以后的 AUD 任务）

开门那一刻《Over the Rainbow》主旋律第一次完整响起（我们自己的编曲）；芒奇金帽子的铃铛；银鞋踩黄砖的叮叮声；溪水和鸟叫；抽泣声；女巫转圈消失的声音。除《Over the Rainbow》（已获授权，自己编曲）外都是原创，不用电影原声录音。

---

## 5. 待用户决定的问题

1. ✅ **已决定（2026-10-26，按建议）**：照原著露，只远远地看，不给特写。~~**坏女巫的脚要不要露出来？**~~ **建议照原著露，但只远远地看，不给特写**；女巫和芒奇金人的口气都很轻松（她还笑了）。另一个办法是一开始就只剩银鞋，但会丢掉“脚不见了”这个转折。
2. ✅ **已决定（2026-10-26，按建议）**：用词照剧本。~~**中文用词**~~：Sorceress 译“女魔法师”，Wizard 译“魔法师”，City of Emeralds 和 Emerald City 都译“翡翠城”，Boq 译“博克”。原著的 killed 在中文里一律软化成“除掉”（英文照原文），可以吗？
3. ~~**变彩色那一刻的音乐**~~ **已决定（2026-10-26）**：用户已拿到索尼对《Over the Rainbow》词曲的授权。1-2 推开门变彩色时，完整的主旋律第一次响起，用我们自己的编曲（具体见 `docs/audio/music_plan_v1.md`，PR “音乐方案”）。只用旋律和编曲，不用电影的画面和台词。
4. ✅ **已决定（2026-10-26）**：用户担心 3D 表现不出水面倒影，改成洗脸时弹出一张 2D 插画页 `ch1_kiss_page`（第 2 节 4b）。~~额头的吻印在洗脸盆里发现（1-7）可以吗？~~

---

## 附：原文出处

全部英文引文出自 Project Gutenberg 电子书 #55（*The Wonderful Wizard of Oz*，L. Frank Baum，1900），公有领域。只用原著和 W.W. Denslow 插画作参考，不用 1939 年米高梅电影的任何元素：没有红宝石鞋（是银鞋）、没有歌、没有电影台词、没有格琳达的造型、没有黄砖路起点的螺旋图案、没有芒奇金人合唱。艾姆婶婶和亨利叔叔本章不出现，只在多萝西的话里提到。

## 彩蛋：在家门口的芒奇金人（2026-10-31，用户经总指挥）

- 一共三个：草地上那座芒奇金房子门口一个，黄砖路边头两座农舍门口各一个。站在门口往外 3.2 m、小路旁边 1.15 m 的位置，不挡门，也不挡路。Dorothy 锁上门出发后他们才出来；在大地图上，第一章做完以后会一直站在那里。
- 按 F（提示「聊几句」）：他转向 Dorothy，点一下头，说自己的 2–3 句话（`ch1_vil_N_M`）。这些话会自己往下翻，Dorothy 可以边听边走。说完他转回原来的朝向，可以反复聊。如果剧情台词正在显示，按 F 不会有反应。
- 小动作：第二个人时不时左右张望，第三个人偶尔自己点点头，第一个人只是站着。
- 台词内容贴着 1900 年原著，不用 1939 年电影的任何台词：
  - 芒奇金人最喜欢蓝色；
  - 蓝白格子裙配银鞋，所以把 Dorothy 当成好心的女巫；
  - 感谢她压死了东方坏女巫；
  - 今晚家家户户都要摆宴席跳舞；
  - 黄砖路通往翡翠城；
  - 奥兹是伟大的魔法师；
  - 北方女巫吻过她，谁也不敢伤害她。
- 碰撞体：人物是 kinematic 胶囊，和其他剧情人物一样。他们站的位置上原有的向日葵会被移走。
