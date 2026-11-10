# 14 · X 长文（第一篇）：中文版 + 英文版

> 宣发会话（长文打磨），2026-11-10，**v4**。只是草稿，发布由用户自己做。
> **v4 换了主线：** v3 是"二十多个 AI 怎么协作的 10 条规矩"，用户读了觉得「怪怪的」：那些规矩大多是 AI 会话之间的教训，不是用户的经验。v4 改成**"一个不会写代码的人，怎么当一个游戏的制作人"**，用用户自己的声音，素材全部来自 `16_article_material.md`（用户的瞬间、原话和标准）。技术规矩压成第五节的一段。
>
> **用户的决定（都在 2026-11-10）：**
> - 长文的目标是收藏和关注，不是让人点开去玩（「点开去玩应该是推文干的事」）。游戏链接只在结尾出现一次。
> - 不强调 1900 年原著和电影的区别。
> - **不写致谢 Sac。** 用户：「致谢 Sac 不需要写，到时候我会在评论区@一下他。」（取代之前"不 @、链接挂在最底下"的做法。）
> - "一行代码没写"属实（「我没有任何编程基础，我也没有改任何一行代码，写都没有写。」）。
> - 年龄隐含地提（「你可以隐含的提一下，比方说我年龄很小，只有18岁」）。
> - 结尾挂微信 ycdjry。
> - 结尾预告第二篇（`15_second_article_quickstart.md`）；发了就必须写。
> - 两种语言写同一篇。中文先定稿。
> - full reset 的经过，用户原话：「full reset 就是 code x 操纵屏幕，我让它修理一下 cloud 额度不够用的问题，看看有没有节约 token 的方法。它就直接把重置给用了。」（"code x" = Codex，"cloud" = Claude，语音转写。）
>
> 数字来源，发布当天要重新数：提交 1483（11-10）；C# 约 7.47 万行；反馈编号到 N-286；试玩到第 17 轮。天数对外一律说 15 天。

---

## 中文版

**标题**
> 不会写代码的我，带着二十多个 AI 做完了一个 3D 游戏

**封面**：`docs/promo/article/cover_zh.png`（ART-359 无字底图 + 字体排字）
- 小字：十五天 · 二十多个 AI · 一个 3D 绘本游戏
- 主标题：不会写代码的游戏制作人
- 署名：雷霆俊叶 @leitingjunye

---

稻草人从杆子上滑下来的时候，我愣住了。

那是第二章。按原著，多萝西帮稻草人从杆子上下来，他跟着她去翡翠城要一副脑子。

Claude 做出来的是这样：稻草人滑下杆子，瘫成一堆；抬起头，左右看看；抖着站起来，张着两只手，像刚学走路的人那样迈了几步，绊了一下，才走稳。音乐一直停着，等他站稳了才回来，玉米地跟着起了一阵风。

这些细节，我一个都没提过。它自己想到了：一个在杆子上挂了很久的稻草人，第一次落地，应该是不会走路的。

【图 1：稻草人学走路的几帧，连成一条。待拍。】

### 我是谁，做了什么

这个游戏叫《绿野仙踪：黄砖路》，一个在浏览器里就能玩的 3D 绘本游戏，序章加八章，从堪萨斯的龙卷风走到翡翠城，再走回家。做它用了 15 天。

我不会写代码。我今年刚成年，没学过编程，游戏里 7 万多行代码，我一行也没写过。

写代码、搭场景、做动画的，是二十多个 Claude 会话：一个总指挥负责派活和审核，每一章一个会话，美术、建模、音效、宣发也各有各的。GPT 画概念图，Tripo 把图变成三维模型。

我只做三件事：试玩、拍板、付钱。15 天里我试玩了 17 轮，留下了 286 条编号反馈。

【图 2：分工图 `docs/promo/article/team_zh.png`】

### 只有做游戏的人才懂的快乐

玩游戏很快乐。但有一种快乐，玩家永远体会不到：把自己的小心思藏进游戏里。

第一章，多萝西锁上家门出发以后，路边几户芒奇金人家门口会站出人来。走过去按 F，他们会跟你聊几句：芒奇金人最喜欢蓝色；他们把你当成了好心的女巫，因为你穿着蓝白格子裙。

第五章要砍树扎木筏，原著里是铁皮人砍的。我说：我们自己就是铁皮人。于是到了这一段，玩家会换上铁皮人的身体，自己挥斧头。

这些都不在任务清单上，也没有人会检查。可每次在游戏里撞见它们，我都会笑。

### 标准是我定的

我不会写代码，但我看得出什么不对。

GPT 给第二章画了一张开场插图，很漂亮。我看了说：「玉米都是玉米，要素都对得上，但是样子完全不一样。」从那以后，GPT 的每一张图都要从一张游戏截图开始画。

有一阵，所有角色走路都腿歪，站着脚还悬在半空。我一轮一轮地提，直到他们走得像普通人。

多萝西帽子下面的头发，AI 补了 23 版。远看还行，近看太阳穴是锯齿。我决定把她整个人重做。

有一天我跟所有会话说：「我们要把东西从 95 分做到 99 分，而不是满足于 90 分即可。」这句话后来写进了每个会话开工前都要读的规则里。

我心里的长期目标是原神。差得很远，但标准得先摆在那里。

【图 3：参考图和实机并排。待选。】

### AI 听得懂的时候，和听不懂的时候

有时候我能感觉到，它真的懂我要什么。网页版怎么加载，我只说了一句：不想让玩家等所有章节都下载完才能进去。它拿回来一个方案：先进第一章，后面的章节在后台悄悄下载。我说：「没错，就应该这样。」

也有让我很生气的时候。有一次 Claude 的额度不够用，我让另一个 AI 操作电脑，帮我看看有没有省额度的办法。它二话不说，把我一次完整的额度重置直接用掉了。

还有一次，我在试玩第八章，多萝西碰了三下鞋跟，剧情卡住不动。查下来，是另一个 AI 会话在我玩的时候往项目里放了一个文件，Unity 当场重新编译，正在跑的剧情全断了。

二十多个 AI 一起干活，最难的不是让它们聪明，是让它们别互相踩脚。所以后来定了很多规矩：每个文件只有一个主人；编辑器只有一台，大家排队用；我在玩的时候，谁都不许往项目里放东西。

### 我带走的四件事

> **1.** 不会写代码，也可以当制作人。你要做的是试玩、定标准、拍板。

> **2.** 把"不对"说具体。"不好看"AI 改不出来；"玉米的样子不一样""太阳穴是锯齿"，它才改得出来。

> **3.** 同一个问题试了三次还不行，就换办法，别让 AI 在原地打转。

> **4.** 所有决定都写下来。AI 不记得昨天，文件记得。

### 下一篇

不会写代码，不等于什么都不用懂。要指挥得动 AI，有一些基本的知识和名词必须懂。

下一篇我会写：一个外行怎么快速入门一个领域，以及我这 15 天里最先学会的那些东西。想看，就关注我。

游戏免费，打开浏览器就能玩：wizofoz.cc

想聊聊的话，加我微信：ycdjry

雷霆俊叶 @leitingjunye

---

## English version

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
| 5 | 英文版不挂微信 | 微信主要是中文读者用；用户要英文也挂就加上 |
| 6 | 评论区 @Saccc_c 致谢 | 用户自己发 |
| 7 | 结尾预告了第二篇 | 发了就必须写 |
