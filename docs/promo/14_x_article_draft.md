# 14 · X 长文初稿（中文版 + 英文版）

> 宣发会话（长文打磨），2026-11-10，**中文初稿 v2**（v2：游戏链接移到结尾只放一次；结尾预告第二篇；英文版等中文定稿后重写）。只是草稿，发布由用户自己做。
> 依据：`13_x_article_teardown.md`（拆解 Sac 的长文）、`02_playbook.md`、TEAM.md 第 3 节和第 6 节、`docs/devlog/`。
>
> **用户这一轮的决定（2026-11-10）：**
> - 主线讲"一个人怎么组织一队 AI 会话"，不写成"怎么用 AI 做 3D 游戏"的教程。用户：「可以这么写。」
> - **不强调 1900 年原著和电影的区别。** 用户：「我们不要太强调什么90年原著和影协，没人想知道这些。」（"90年原著和影协"是语音转写，原意是"1900 年原著和电影"。）
> - **不 @ Sac，但要致谢，把他的链接放在最底下。** 用户：「我们可以不 at 他，但是我们可以给他一个 credit，把他的链接挂在最底下。」
>
> - **长文的目标是收藏和关注，不是让人点开去玩。** 用户：「文章我觉得应该是书签和关注，毕竟点开去玩应该是推文干的事。它同样可以作为引流，但绝大多数人进我的游戏链接肯定是通过那篇短推文进来的。」所以游戏链接保留，但不当主角。
> - 用户还有一篇**第二篇长文**的想法（快速入门一个领域），记在 `15_second_article_quickstart.md`。
>
> 写法和 Sac 的区别：他是一步一步的教程，开头先讲成绩。我们**开头先讲一次翻车**，正文由 10 个"故事 → 规矩"组成。每条规矩单独放在引用块里，方便收藏（拆解第一条：长文的指标是书签数）。
>
> 数字来源，发布当天要重新数一遍：提交 1483（`git rev-list --count HEAD`，11-10）；C# 约 7.47 万行（`Assets/_Project` 下所有 .cs）；试玩反馈编号到 N-286；试玩轮数到第 17 轮（devlog 11-09）。天数对外一律说 15 天。

---

## 中文版

**标题（X 长文标题栏）**
> 一个人带二十多个 AI 做 3D 游戏：15 天里我定下的 10 条规矩

**封面**：用 ART-359 的无字底图（`SourceArt/concept/promo/ART-359_cover_plate_v1.png`），中文字由 Claude 用字体排版，不生成字图。字和人物都放在中间 16:9 的安全区里。
- 主标题：**AI 游戏工作室导演手册**
- 副标题：二十多个 Claude 会话怎么分工、排队、不互相踩脚
- 署名：雷霆俊叶 @leitingjunye

（按拆解第三节的分工：画面负责情绪，封面字讲读者能拿走什么，标题讲我们独特的地方。）

---

有天晚上我在试玩第八章。多萝西碰了三下鞋跟，剧情停在那里，再也不往下走。

查下来，问题不在第八章。是另一个 AI 会话在我玩的时候往项目里放了一个文件，Unity 当场重新编译，所有正在跑的剧情一起断掉了。

那段时间，同时在干活的 Claude 会话有二十多个。这篇文章讲的就是：怎么让它们不互相踩脚。

【图 1：实机画面。从 72 秒展示片里截一张最好看的，或者放一段 10 秒左右的片段。】

这是《绿野仙踪：黄砖路》，一个打开浏览器就能玩的 3D 绘本游戏，序章加八章，从堪萨斯的龙卷风一直走到翡翠城，再走回家。

15 天，1400 多次提交，7 万多行 C#。代码我一行没写，试玩我一轮没落：17 轮，286 条编号反馈。

下面这 10 条规矩，每一条都是翻车以后才写下来的。它们现在都写在项目的 TEAM.md 里，每个新会话开工前都要先读一遍。

### 一、人只留三件事：试玩、拍板、花钱

我在这个项目里的角色是制作人。Claude 负责全部开发：代码、场景、动画、git。GPT 只出图，Tripo 生成角色模型。需要登录账号和付钱的事，只有我来做。

这个分工改过好几次。一开始动效交给 GPT，可它碰不到 Unity，文件传来传去，比让 Claude 直接做还慢。后来有一天晚上我定了下来：开发全归 Claude，GPT 只出图。

> **规矩 1：** 人只做 AI 做不了、也不该做的事：试玩、做决定、登录和付钱。其余的全部交出去。

### 二、一个会话管一章，每个文件只有一个主人

总指挥会话只审核、派活、做决定，自己不动手。序章到第八章，每章一个会话，管这一章的场景、剧情和台词。共用的脚本只归一个会话，章节会话要改，得先问总指挥。美术流水线、建模、音效、宣发，各有一个会话。

为什么要定得这么死：两个会话改同一个文件，后放进来的会把先放的冲掉，而且谁都不会报错。我们真的丢过一次别的会话刚修好的东西。

> **规矩 2：** 每个文件只有一个主人。要改别人的文件，先问派活的人。

【图 2：分工图（待做，Claude 用字体排版）。总指挥在上；下面是九个章节会话、共用脚本、美术流水线、建模、音效、宣发；每个会话旁边写它拥有哪些文件；最外层是我，只连着"试玩、拍板、花钱"三条线。这张要做成全文最值得收藏的图。】

### 三、决定写进仓库，不留在聊天里

会话之间不靠记忆传话。所有约定都写进一个文件：目标、分工、谁拥有哪些文件、留言板、决定记录。我说过的每个决定都照原话抄进去，写上日期。

还有一个原因：聊天记录会丢，账号也可能丢。仓库是唯一的备份，每次提交都推到 GitHub。

> **规矩 3：** 任何决定、任何学到的做法，都写进仓库。只存在聊天里的东西，等于没发生过。

【图 3：TEAM.md 规矩那一节的截图。发前裁掉所有本机路径和用户名。】

### 四、编辑器只有一台，用之前先拿锁

Unity 编辑器只能开一个，二十多个会话都要用它重建场景、截图，只能排队。我们用一个锁文件：谁要用就写上名字和时间，用完删掉，别人看到锁就等。

翻车：有个排队脚本拿着锁去等另一件事，没设超时。所有会话白白等了一个小时。

> **规矩 4：** 拿着锁的任务必须有总期限。时间一到就交还、删锁，永远不许无限等下去。

### 五、我在玩的时候，谁也不许往项目里放东西

就是开头那件事。其实规矩早就有：重新编译之前先查一下我是不是在玩。可是放一张贴图、一段音频也会触发导入，谁都没想到这也算。

现在的检查是硬的：脚本先查编辑器在不在运行游戏，在就直接退出，而不是打印一行提醒，然后照做不误。

> **规矩 5：** 保护试玩的检查必须能拦住命令。只提醒，没有用。

### 六、几个文件要一起改，就在外面写好，再一起放进去

Unity 一看到新脚本就开始编译。有一晚，两个子代理各留下半个没写完的脚本，互相引用对不上，整个项目编不过，所有会话都跟着卡住。

> **规矩 6：** 互相依赖的一批文件，先在项目外面写完，再一次放进去。

### 七、好不好玩只有人知道，机器人测试也会漏

AI 会自己跑机器人测试，也会截图检查。但第七章扫地时扫帚飞走的 bug 是我玩出来的：机器人每一帧都固定 1/60 秒，我的电脑偶尔会卡一帧，长的那一帧让一个弹簧算爆了。

> **规矩 7：** 机器人测试要用忽长忽短的帧时间。好不好玩，只有人玩过才知道。

### 八、"看着不对"要翻译成数字

有一阵，所有角色走路都腿歪，站着时脚还悬在半空。"走得自然一点"这种话，AI 改不出来。

后来我们让它量：膝盖角度、左右步幅、脚掌在地上滑了几厘米。数字一出来，原因也就找到了：每个动作文件都各自生成了一套骨骼映射。统一成一套之后，所有角色一起好了。

> **规矩 8：** "看着不对"先翻译成能量的数字，再让 AI 去改。

【图 4：步态采样图，改前和改后（`docs/reviews/gait-20261028/after/samples_sheet.png`，再配一张改前的试玩截图）。】

### 九、AI 画的图必须从游戏截图出发

GPT 的概念图很漂亮，可它画的是它想象中的世界，和游戏里的模型对不上。现在每张图都从一张游戏截图开始画，审图时拿截图对照：颜色、比例、人脸都要对得上。场景搭完以后，再从三个机位拍下来，和参考图并排比。

> **规矩 9：** 参考图和成品必须能并排放。对不上的图，再好看也不用。

【图 5：参考图和实机并排（从 `docs/reviews/audit-ch1-20261103/compare_before.jpg` 和 `compare_after.jpg` 里挑）。】

### 十、三次没变好，就停下来换办法

AI 很能干，也很愿意"再试一次"。同一个问题改了三版还没进步，就停下来：把数字报给总指挥，换一个思路。不然它能一整晚在原地打转。

> **规矩 10：** 三次不进步就停。报数字，换思路。

### 代价

这套做法不便宜，也不完美。额度上限撞过好几次，每次一停就是一个小时左右。翡翠城的建筑九成推倒重做。多萝西的模型也决定整个重做。每天的开发日志里，翻车和返工都照实写了。

如果你只想知道工具链：GPT 画概念图 → Tripo 生成角色 → Blender 整理和绑骨 → Mixamo 动作 → Unity 6.3 URP → 网页版跑在 WebGPU 上。全部开发都由 Claude Code 完成。

### 下一篇

不会写代码，不等于什么都不用懂。要指挥得动 AI，有一些基本的知识和名词必须懂。

下一篇我会写：一个外行怎么快速入门一个领域，以及我在这 15 天里最先学会的那些东西。想看，就关注我。

游戏免费，打开浏览器就能玩：wizofoz.cc

雷霆俊叶 @leitingjunye

---

这个项目的起点，是 Sac 的《小王子：星辰之旅》和他写的制作长文。角色从 Tripo 到 Mixamo 的那条流程，就是照着他的文章学的。谢谢。

- 游戏：littleprince.dev
- 长文：https://x.com/Saccc_c/status/2110694725640474759

---

## English version（v1，已作废，等中文定稿后重写）

> **2026-11-10 改了方向：** 两种语言写**同一篇文章**，内容、结构、规矩条数、配图都一样，只是各用母语的写法，标题对上各自的封面，署名和发布时间不同。中文版先定稿，再照它重写英文版。下面这版 v1 只留作参考。
>
> 原说明：这一版是**单独写的**，不是中文版的翻译。英文读者更在意方法和数字，所以开头更短，规矩合并成 8 条，标题和 ART-359 封面上已有的字保持一致。署名 Jerry @ycdjry。

**Title**
> Directing an AI Game Studio: 8 rules from building a 3D Wizard of Oz with a team of Claude sessions

**Cover**: ART-359 A v2 or B v2 (`SourceArt/concept/promo/ART-359_cover_*_v2_2400.png`), already reads "THE ULTIMATE GUIDE TO / Directing an AI Game Studio / How a team of Claude sessions built a 3D Wizard of Oz / @ycdjry".

---

One evening I was playtesting chapter eight. Dorothy clicked her heels three times, and the story froze.

Nothing was wrong with chapter eight. Another AI session had dropped a file into the project while I was playing. Unity recompiled on the spot and killed every running cutscene.

At the time, more than twenty Claude sessions were working on the game at once. This article is about keeping them out of each other's way.

[Image 1: a frame or a 10-second clip from the 72-second showreel.]

The game is *The Yellow Brick Road*, a 3D storybook adaptation of *The Wonderful Wizard of Oz* that runs in the browser: a prologue and eight chapters, from the Kansas cyclone to the Emerald City and home again.

15 days. 1,400+ commits. 70,000+ lines of C#. I didn't write a line of code. I played every build: 17 playtest rounds, 286 numbered notes.

Play it in your browser: wizofoz.cc

### The setup

I'm the producer. I playtest, make the calls, and do anything that needs a login or a payment. Claude Code does all the development: code, scenes, animation, git. GPT only draws concept art. Tripo turns the art into character models.

One commander session reviews and dispatches; it doesn't build. Each chapter has its own session. Shared scripts have a single owner. Art pipeline, modelling, audio and promo each get a session too.

[Image 2: the org chart, typeset, with the files each session owns.]

### Rule 1: Every file has exactly one owner

Two sessions editing the same file don't produce a merge conflict. The later write silently wins. We lost a fix that way once. Now if a session needs a file it doesn't own, it asks the commander.

### Rule 2: If it isn't in the repo, it didn't happen

Sessions don't share memory. Every agreement lives in one file: goals, roles, file ownership, a message board, and a decision log where I'm quoted verbatim with dates. Chats get lost; so can accounts. The repo is the only backup, and every commit is pushed.

### Rule 3: One editor, one lock, and every lock has a deadline

There is one Unity editor and twenty-odd sessions that need it. Whoever uses it writes their name into a lock file and deletes it when done. One queued script once held the lock while waiting on something else, with no timeout. Everyone sat idle for an hour. Now every job that holds the lock has a hard deadline.

### Rule 4: A guard that only warns is not a guard

The rule "check whether I'm playing before you recompile" existed before chapter eight froze. But nobody counted a texture or an audio file as a recompile, and the check only printed a warning. Now the guard exits with an error, and nothing goes into the project while the game is running.

### Rule 5: Stage related files outside the project

Unity compiles the moment a script appears. One night two sub-agents each left a half-written script behind, the project stopped compiling, and every session stalled. Files that depend on each other are now written elsewhere and moved in together.

### Rule 6: Robots miss things; test with uneven frames

The sessions run robot playthroughs and screenshot checks. They still missed a broom in chapter seven that flew off into NaN. The robot stepped at a fixed 1/60 s; my machine hitched for one long frame and a spring blew up. Robot runs now use frame times from 8 ms to 250 ms, with jitter. And whether it's fun is still my job.

### Rule 7: Turn "it looks wrong" into a number

For a while every character walked with crooked legs and floated above the ground. "Make it look natural" got nowhere. Measuring knee angles, stride length and foot slide in centimetres found the cause in one pass: every animation file had generated its own bone mapping. One shared mapping fixed every character at once.

[Image 3: gait sample sheet, before and after.]

### Rule 8: Art starts from a game screenshot, and three tries is the limit

Concept art that doesn't match the models in the game is useless, however pretty. Every image order now starts from a screenshot, and every finished scene is shot from three cameras next to its reference. And if three attempts at anything bring no improvement, the session stops, reports the numbers, and changes approach.

[Image 4: reference vs in-game, side by side.]

### What it cost

Not cheap, not perfect. We hit usage limits several times, each a pause of about an hour. Nine in ten Emerald City buildings were torn down and rebuilt. Dorothy is getting a full remodel. The daily devlog records the failures as plainly as the wins.

The toolchain, for those who only want that: GPT concept art → Tripo characters → Blender cleanup and rigging → Mixamo animation → Unity 6.3 URP → WebGPU in the browser. All development by Claude Code.

### Play it

Free, in your browser: **wizofoz.cc**

I'll keep posting stories from the devlog. Follow along if you want to see how twenty AI sessions finish a game.

Jerry @ycdjry

---

This project started with Sac's *The Little Prince: Across the Stars* and his write-up on how he made it. Our character pipeline, from Tripo to Mixamo, follows his. Thank you.

- Game: littleprince.dev
- Write-up: https://x.com/Saccc_c/status/2110694725640474759

---

## 发布前要核对的事（给用户和总指挥）

| # | 事 | 为什么 |
|---|---|---|
| 1 | ~~"代码我一行没写"是否属实~~ **已确认属实** | 用户（2026-11-10）：「我没有任何代码基础，我也没有改任何一行代码，写都没有写。」又说：「切记不要把我的个人隐私泄露出去，该给的信息都可以给。」 |
| 2 | wizofoz.cc 发布当天能打开、能玩 | 全文的引导都指向它 |
| 3 | 提交数、代码行数、试玩轮数、反馈条数当天重新数 | 数字只能比实际少，不能多 |
| 4 | 图 2 分工图、中文封面字 | 都要用字体排版。用户认可文字后由 Claude 做，放在 16:9 安全区，按 5:2 和 16:9 两种裁切检查 |
| 5 | 图 3 TEAM.md 截图 | 本机路径里有私人用户名，截图前必须裁掉。所有配图发前都要查一遍私人名字 |
| 6 | 图 4 改前那张 | `playtest_floating.webp` 是试玩截图，确认里面没有私人信息 |
| 7 | 第八章"碰鞋跟"会不会剧透 | 结局的一个动作。我觉得问题不大，你来定 |
| 8 | ~~中文版 10 条、英文版 8 条~~ | 已改：两种语言写同一篇，中文定稿后重写英文版 |
| 10 | 结尾预告第二篇 | 用户定「要预告」（2026-11-10）。**发了预告就必须写出第二篇**（`15_second_article_quickstart.md`） |
| 9 | 发布时间 | 按 `02_playbook.md`：首发帖之后两天，北京时间晚上 7 点到 8 点发中文版；英文版放在美东上午 |
