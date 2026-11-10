# 14 · X 长文（第一篇）：中文版 + 英文版

> 宣发会话（长文打磨），2026-11-10，**中文 v5**。只是草稿，发布由用户自己做。
> **v5 改了什么：**
> - **开门见山。** 用户：「一上来抛出一个故事会不会影响留存率……在中文区我个人可能是会划走的，毕竟我希望开门见山看到一些东西。」第一屏改成：做了什么、我是谁（不会写代码、刚成年）、数字、这篇讲什么、最后能带走什么。稻草人的故事挪到第四节。
> - **去掉 AI 味。** 用户：「中文版明显是机翻，我觉得写的很不好，有一股 AI 味儿……中文版你再看看 SAC 它是怎么写的。」对照 Sac 的写法改（见下面"中文写法"）。
> - **加上翡翠和隐藏成就。** 用户：「我在游戏里头藏了很多颗翡翠，还有很多隐藏成就……甚至还有很多是我发现几个 bug，但我觉得它很有可玩性，就把它加到了成就里。每收集到一个隐藏成就，也同样可以得到一颗翡翠，集齐所有的还可以有一个终极彩蛋。」游戏里现有 13 个成就、9 颗藏在世界里的翡翠（`Achievements.cs`、`Emeralds.cs`）。终极彩蛋还没做，文中只预告不剧透。
> - **英文版还是 v4**，等中文定稿后照中文重写，也要去 AI 味。
>
> **中文写法（对照 Sac 的原文）：**
> - 第一句就交代成果：Sac 是「本周，我用……把……做成了……发布后，全网累计收获近 300w 浏览」。
> - 长句为主，用逗号串起来；少用一句一行的短句和戏剧停顿。
> - 口语连接词：「于是」「简单来说」「接下来」「这里以……为例」。
> - 直接跟读者说话：「大家」「你」。
> - 不抒情、不用文学修辞，情绪靠事实本身。
> - v4 的 AI 味主要在这些地方：「我愣住了」这类文学开头；「音乐屏住呼吸」这类修辞；「AI 听得懂的时候，和听不懂的时候」这类对仗标题；「最难的不是……是……」句式；「AI 不记得昨天，文件记得」这类金句收尾；「玩游戏很快乐。但有一种快乐……」这种翻译腔。
>
> **之前的用户决定（2026-11-10）：** 长文的目标是收藏和关注；不强调 1900 年原著和电影的区别；不写致谢 Sac（用户会在评论区 @ 他）；"一行代码没写"属实；年龄隐含地提；结尾挂微信 ycdjry；结尾预告第二篇（发了就必须写）；两种语言写同一篇，中文先定稿。full reset 的经过，用户原话：「full reset 就是 code x 操纵屏幕，我让它修理一下 cloud 额度不够用的问题，看看有没有节约 token 的方法。它就直接把重置给用了。」
>
> 数字来源，发布当天要重新数：提交 1483（11-10）；C# 约 7.47 万行；反馈编号到 N-286；试玩到第 17 轮；成就 13 个；藏起来的翡翠 9 颗。天数对外一律说 15 天。

---

## 中文版

**标题**
> 我不会写代码，用 15 天带着 20 多个 AI 做了一款 3D 游戏

**封面**：`docs/promo/article/cover_zh.png`（ART-359 无字底图 + 字体排字）
- 小字：十五天 · 二十多个 AI · 一个 3D 绘本游戏
- 主标题：不会写代码的游戏制作人
- 副标题：代码交给 AI，我只负责试玩、拍板和付钱
- 署名：雷霆俊叶 @leitingjunye

---

这半个月，我带着 20 多个 Claude，把《绿野仙踪》做成了一款打开浏览器就能玩的 3D 游戏，叫《绿野仙踪：黄砖路》，一共序章加八章。

先说清楚：我不会写代码。我今年刚成年，没学过编程，游戏里 7 万多行代码、所有的场景和动画，都是 AI 做的，我自己一行都没写过。我做的是试玩、拍板和付钱，15 天里试玩了 17 轮，提了 286 条修改意见。

这篇文章想和大家聊聊，一个不会写代码的人是怎么当这个游戏的制作人的：每天在干什么，怎么和 AI 打交道，踩过哪些坑。最后有 4 条我觉得最有用的经验，大家可以直接拿走。

【图 1：实机画面，从展示片里截一张最好看的。】

### 1、我是怎么分工的

简单来说，我是制作人，Claude 是整个开发团队。

团队一共 20 多个 Claude 会话：一个总指挥，负责派活和审核，自己不动手；序章到第八章，每章一个会话，管这一章的场景、剧情和台词；另外美术、建模、音效、宣发也各有一个会话。GPT 负责画概念图，Tripo 负责把图变成三维模型。

我只做三件事：

- 试玩：每做完一轮，我自己从头玩一遍，把问题一条条写下来；
- 拍板：方案选哪个、哪里要推倒重来，我来定；
- 付钱：要登录的账号、要花钱的地方，都是我来。

【图 2：分工图 `docs/promo/article/team_zh.png`】

### 2、做游戏最快乐的部分：往里面藏东西

做游戏有一种快乐，是只玩游戏的人体会不到的，就是往游戏里藏东西。

我在游戏里藏了不少翡翠，还做了一堆隐藏成就。很多成就是做着做着自然冒出来的，比如第二章有一条越走越窄的旧路，你要是不信邪一直走到头，就会弹出一个成就，叫「前面的世界，以后再来探索吧？」（玩过原神的应该懂）。还有几个其实是从 bug 来的。有一次测试，我锁门的时候不小心把托托关在了屋里，剧情就走不下去了，我被卡在那儿没法接着测。后来一想，这个触发条件还挺苛刻的，干脆把它做成了一个隐藏成就，名字就叫「关门打狗」。

每拿到一个隐藏成就，也会送一颗翡翠。有几颗翡翠确实藏得有点阴间，但如果你没看攻略，把成就和翡翠全都找齐了，最后还有一个终极彩蛋在等你。

除了成就，还有一些小心思。比如第一章出门以后，路边芒奇金人的家门口会站着人，走过去按 F 可以和他们聊两句；第五章要砍树扎木筏，原著里是铁皮人砍的，我当时说「我们自己就是铁皮人」，所以到了那一段，玩家会直接变成铁皮人，自己抡斧头。

这些东西不在任何任务清单上，也没人会检查，但每次在游戏里撞见，我都会忍不住笑。

### 3、标准是我定的

我不会写代码，但哪里不对，我是看得出来的。举几个例子：

- GPT 给第二章画过一张开场插图，单看很漂亮，但和游戏里的样子完全对不上。我当时的原话是：「玉米都是玉米，要素都对得上，但是样子完全不一样。」后来就定了规矩：GPT 的每一张图，都必须照着游戏截图来画。
- 有一段时间，所有角色走路都很怪，腿是歪的，站着的时候脚还离地。我每轮试玩都提，一直提到大家走路像正常人为止。
- 多萝西帽子底下的头发，AI 前前后后补了 23 版，远看还行，凑近一看太阳穴全是锯齿。最后我直接拍板：整个人重做。

有一次我跟所有会话说：「我们要把东西从 95 分做到 99 分，而不是满足于 90 分即可。」这句话现在写在每个会话开工前必读的规则里。说远一点，我心里真正的目标是原神，现在当然还差得很远，但标准得先立起来。

【图 3：参考图和实机并排，最好是第二章玉米地。待选。】

### 4、AI 真的听得懂吗？

说实话，有好几次我是真的被 AI 惊到了。

印象最深的是第二章的稻草人。按原著，多萝西要帮他从杆子上下来。这一段我没提任何具体要求，结果 Claude 做出来是这样的：稻草人从杆子上滑下来，先瘫在地上，抬头左右看看，然后哆哆嗦嗦地站起来，张着两只手，像刚学走路的人一样迈了几步，还绊了一下，才慢慢走稳；那段音乐也一直停着，等他站稳了才重新响起来。我当时反反复复看了好几遍。这是它自己想到的：一个在杆子上挂了那么久的稻草人，刚下来肯定不会走路。

【图 4：稻草人学走路的几帧。待拍。】

还有做网页版的时候，我只说了一句"不想让玩家等所有章节都下载完才能玩"，它就拿回来一个方案：先让玩家进第一章，后面的章节在后台慢慢下。我回它：「没错，就应该这样。」

当然也有把我气到的时候。有一次 Claude 的额度不够用了，我让另一个 AI 去操作电脑，帮我研究研究怎么省额度，结果它二话不说，直接把我一次完整的额度重置给用掉了……

还有一次我正在试玩第八章，多萝西碰了三下鞋跟，剧情直接卡死。一查，是另一个会话趁我在玩的时候往项目里放了个文件，Unity 当场重新编译，剧情全断了。20 多个 AI 一起干活，最容易出事的就是互相踩脚，所以后来定了不少规矩，比如每个文件只能有一个会话负责、编辑器大家排队用、我在试玩的时候谁都不许动项目。

### 5、我总结的 4 条经验

**1、不会写代码，也能当制作人。** 你要做的是试玩、定标准、拍板，代码交给 AI。

**2、说"不对"的时候，一定要说具体。** 跟 AI 说"不好看"，它是改不出来的；你说"玉米的样子和游戏里不一样""太阳穴有锯齿"，它才知道往哪儿改。

**3、同一个问题试了三次还不行，就换个办法。** 别让 AI 在原地一直打转。

**4、所有决定都写进文件里。** AI 不记事，换个会话就全忘了，写下来的东西不会丢。

### 最后

不会写代码，不代表什么都不用懂。想指挥得动 AI，有一些基础知识和名词还是要知道的。下一篇我就来聊这个：一个外行怎么快速入门一个新领域，以及我这 15 天里最先学会的那些东西。感兴趣的话可以关注我，第一时间看到。

游戏是免费的，打开浏览器就能玩：wizofoz.cc

也欢迎加我微信聊聊：ycdjry

雷霆俊叶 @leitingjunye

---

## English version（还是 v4，等中文定稿后照中文重写，也要去 AI 味）

**Title**
> I can't code. I directed twenty AI sessions to build a 3D game anyway.

**Cover**: ART-359 A v2 or B v2 (`SourceArt/concept/promo/ART-359_cover_*_v2_2400.png`), already reads "THE ULTIMATE GUIDE TO / Directing an AI Game Studio / How a team of Claude sessions built a 3D Wizard of Oz / @ycdjry". It still fits; a new typeset English cover in the same style as the Chinese one is an option.

---

When the Scarecrow slid off his pole, I just stared.

It's chapter two. In the book, Dorothy helps the Scarecrow down, and he joins her on the road to the Emerald City to ask for a brain.

Here is what Claude made of it. The Scarecrow slides down and collapses in a heap. He lifts his head and looks left, then right. He gets up, shaking, arms held out like someone learning to walk, takes a few steps, stumbles once, and only then finds his feet. The music holds its breath until he's steady, and a gust runs through the corn.

I never asked for any of that. It worked it out on its own: a scarecrow who has hung on a pole for so long wouldn't know how to walk.

[Image 1: the Scarecrow's first steps, a strip of frames. To be shot.]

### Who I am, and what I did

The game is *The Yellow Brick Road*, a 3D storybook adaptation of *The Wonderful Wizard of Oz* that runs in the browser: a prologue and eight chapters, from the Kansas cyclone to the Emerald City and home again. It took 15 days.

I can't code. I'm barely out of high school, I never studied programming, and I didn't write a single one of the game's 70,000+ lines.

The code, the scenes and the animation came from twenty-odd Claude sessions: one commander that assigns and reviews work, one session per chapter, and one each for art, modelling, audio and promo. GPT draws the concept art. Tripo turns the drawings into 3D models.

I do three things: playtest, decide, and pay. In 15 days I played 17 rounds and wrote 286 numbered notes.

[Image 2: team chart, `docs/promo/article/team_en.png`]

### A joy players never get

Playing games is fun. But there's one kind of fun players never get: hiding your own little ideas inside one.

In chapter one, after Dorothy locks her door and sets off, a few Munchkins step out in front of their houses. Walk up, press F, and they chat: Munchkins love blue, and they've decided you must be a good witch, because you're wearing blue and white.

In chapter five someone has to chop trees for a raft. In the book it's the Tin Woodman. I said: we are the Tin Woodman. So for that scene the player takes over the Tin Woodman's body and swings the axe.

None of this was on a task list, and nobody checks it. But every time I run into one of them in the game, I smile.

### I set the bar

I can't code, but I can tell when something's wrong.

GPT drew a lovely opening illustration for chapter two. I looked at it and said: the corn is all corn, every element is there, and it looks nothing like our game. Since then, every image GPT draws starts from an in-game screenshot.

For a while every character walked with crooked legs and floated above the ground. I raised it round after round until they walked like ordinary people.

The AI patched the hair under Dorothy's hat 23 times. From afar it was fine; up close, her temples were jagged. I decided to rebuild her from scratch.

One day I told every session: we take things from 95 to 99, we don't settle for 90. That line is now in the rules every session reads before it starts work.

My long-term benchmark is Genshin Impact. We're a long way off, but the bar has to be set first.

[Image 3: reference and in-game, side by side. To be picked.]

### When the AI gets it, and when it doesn't

Sometimes I can tell it really understands what I want. For the web version I said one thing: players shouldn't have to wait for every chapter to download before they can start. It came back with a plan: open chapter one right away and fetch the rest quietly in the background. I said: yes, exactly that.

Sometimes it makes me furious. Once, when I was running out of Claude usage, I had another AI drive my computer and look for ways to save some. Without a word it spent one of my full usage resets.

And once, while I was playtesting chapter eight, Dorothy clicked her heels three times and the story froze. Another AI session had dropped a file into the project while I was playing; Unity recompiled on the spot and every running cutscene died.

With twenty AIs working at once, the hard part isn't making them smart. It's stopping them from tripping over each other. So we made rules: every file has one owner; there's one editor and everyone queues for it; while I'm playing, nobody puts anything into the project.

### Four things I'm taking with me

> **1.** You can be the producer without writing code. Your job is to playtest, set the bar and decide.

> **2.** Make "wrong" specific. The AI can't fix "it doesn't look good". It can fix "the corn looks different" and "her temples are jagged".

> **3.** If the same problem survives three tries, change the approach. Don't let the AI circle in place.

> **4.** Write every decision down. The AI doesn't remember yesterday. The files do.

### Next

Not writing code doesn't mean you can skip understanding it. To direct AI, there are basics and vocabulary you have to know.

Next I'll write about how an outsider gets into a new field fast, and the first things I learned in these 15 days. Follow along if you want to read it.

The game is free, in your browser: wizofoz.cc

Say hi on WeChat: ycdjry

Jerry @ycdjry

---

## 配图清单

| # | 位置 | 文件 | 状态 |
|---|---|---|---|
| 封面 | 中文 | `docs/promo/article/cover_zh.png`：ART-359 无字底图 + 霞鹜文楷 / 思源黑体排字，配色照 A 版 | v2 已排（跟 v4 标题） |
| 封面 | 英文 | `SourceArt/concept/promo/ART-359_cover_A_v2_2400.png` 或 B | 已有 |
| 1 | 开头 | 稻草人学走路的几帧连成一条（滑下、瘫倒、张手、绊一下、站稳） | **待拍**：编辑器里固定时间采样，由第二章或展示片会话拍 |
| 2 | 我是谁 | `docs/promo/article/team_zh.png` / `team_en.png` | 已排 |
| 3 | 标准 | 参考图和实机并排，最好就是第二章玉米地（GPT 插画 vs 游戏截图） | 待选 |

## 发布前核对

| # | 事 | 为什么 |
|---|---|---|
| 1 | wizofoz.cc 发布当天能打开、能玩 | 结尾的链接指向它 |
| 2 | 数字当天重新数 | 只能比实际少，不能多 |
| 3 | 所有配图发前查私人信息：私人 GitHub 名、Gmail、本机用户名 | 截图里最容易带出本机路径 |
| 4 | 年龄的说法："今年刚成年"（英文 "barely out of high school"） | 用户要隐含地提；也可以换成"同龄人还在准备考试的时候"，用户挑 |
| 5 | 英文版也挂微信 | 用户（2026-11-10）：「英文版也可以把我的 WeChat ID 给写上去。」 |
| 6 | 评论区 @Saccc_c 致谢 | 用户自己发 |
| 7 | 结尾预告了第二篇 | 发了就必须写 |
