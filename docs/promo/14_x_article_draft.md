# 14 · X 长文（第一篇）：中文版 + 英文版

> 宣发会话（长文打磨），2026-11-10，**v3**。只是草稿，发布由用户自己做。
> v3 改了什么：每个故事都对照 devlog 核过；换上更具体的素材（头发补了 23 版、"玉米都是玉米"、95 分到 99 分）；10 个小标题都改成能单独看懂的句子；英文版照中文重写，同样 10 条。
> 依据：`13_x_article_teardown.md`（拆解 Sac 的长文）、`02_playbook.md`、TEAM.md 第 3 节和第 6 节、`docs/devlog/`。
>
> **用户的决定（都在 2026-11-10）：**
> - 主线讲"一个人怎么组织一队 AI 会话"，不写成"怎么用 AI 做 3D 游戏"的教程。用户：「可以这么写。」
> - **不强调 1900 年原著和电影的区别。** 用户：「我们不要太强调什么90年原著和影协，没人想知道这些。」（"90年原著和影协"是语音转写，原意是"1900 年原著和电影"。）
> - **不 @ Sac，但要致谢，把他的链接放在最底下。** 用户：「我们可以不 at 他，但是我们可以给他一个 credit，把他的链接挂在最底下。」
> - **长文的目标是收藏和关注，不是让人点开去玩。** 用户：「文章我觉得应该是书签和关注，毕竟点开去玩应该是推文干的事。」所以游戏链接只在结尾出现一次。
> - **"一行代码没写"属实。** 用户：「我没有任何编程基础，我也没有改任何一行代码，写都没有写。」「切记不要把我的个人隐私泄露出去，该给的信息都可以给。」
> - **两种语言写同一篇**：内容、结构、条数、配图都一样，各用母语的写法。中文先定稿。
> - **结尾预告第二篇。** 用户：「要预告。」发了预告就必须写出第二篇（`15_second_article_quickstart.md`）。
>
> 写法和 Sac 的区别：他是一步一步的教程，开头先讲成绩。我们**开头讲一次翻车**，正文是 10 个"故事 → 规矩"。规矩单独放在引用块里，写成离开这个项目也能用的话，方便收藏（拆解第一条：长文的指标是书签数）。
>
> 数字来源，发布当天要重新数：提交 1483（`git rev-list --count HEAD`，11-10）；C# 约 7.47 万行（`Assets/_Project` 下所有 .cs）；试玩反馈编号到 N-286；试玩到第 17 轮（devlog 11-09）。天数对外一律说 15 天。

---

## 中文版

**标题**
> 一个人带二十多个 AI 做 3D 游戏：15 天里我定下的 10 条规矩

**封面**：`docs/promo/article/cover_zh.png`（ART-359 的无字底图，加上用字体排的中文字，不生成字图）
- 主标题：AI 游戏工作室导演手册
- 副标题：二十多个 Claude 会话，怎么分工、排队、不互相踩脚
- 署名：雷霆俊叶 @leitingjunye

---

有天晚上我在试玩第八章。多萝西碰了三下鞋跟，剧情就停在那里，再也不往下走。

查下来，第八章没有错。是另一个 AI 会话在我玩的时候，往项目里放了一个文件。Unity 当场重新编译，所有正在跑的剧情一起断掉了。

那段时间，同时在干活的 Claude 会话有二十多个。

【图 1：实机画面。从 72 秒展示片里截一张最好看的，或者放一段 10 秒左右的片段。】

这个游戏叫《绿野仙踪：黄砖路》，一个在浏览器里玩的 3D 绘本游戏，序章加八章，从堪萨斯的龙卷风一直走到翡翠城，再走回家。

15 天，1400 多次提交，7 万多行代码。我没有任何编程基础，这些代码我一行都没写。我做的是另一件事：17 轮试玩，留下 286 条编号反馈。

下面这 10 条规矩，每一条都是翻车之后才写下来的。它们现在都在项目的规则文件里，每个新会话开工前先读一遍。

### 一、人只做三件事：试玩、拍板、花钱

我在这个项目里是制作人。Claude 负责全部开发：代码、场景、动画、版本管理。GPT 只画图，Tripo 把图变成角色模型。需要登录账号、需要付钱的事，只有我来做。

这个分工改过好几次。有一天，动效先交给了 GPT，可它碰不到 Unity，文件传来传去，比 Claude 直接做还慢。当晚我就改了：开发全归 Claude，GPT 只画图。

人拍板，拍的不只是选哪个方案，还有标准。我说过一句话，后来成了所有会话的标准：「我们要把东西从 95 分做到 99 分，而不是满足于 90 分即可。」

> **规矩 1：** 人只做 AI 做不了、也不该做的事：试玩、定标准、做决定、登录和付钱。其余全部交出去。

### 二、每个文件只能有一个主人

一个总指挥会话，只审核、派活、做决定，自己不动手。序章到第八章，每章一个会话，管这一章的场景、剧情和台词。共用的脚本只归一个会话，别的会话要改，得先问总指挥。美术、建模、音效、发布、宣发，也各有各的会话。

为什么要定得这么死：两个会话改同一个文件，后放进来的那份会把先放的盖掉，而且谁都不会报错。我们真的丢过一次别的会话刚修好的东西。

> **规矩 2：** 每个文件只有一个主人。要改别人的文件，先问派活的人。

【图 2：分工图 `docs/promo/article/team_zh.png`。】

### 三、决定写进仓库，聊天记录不算数

会话之间没有共同的记忆。所有约定都写进一个规则文件：目标、分工、谁拥有哪些文件、留言板、决定记录。我说过的每个决定都照原话抄进去，写上日期。新会话开工，先读它。

还有一个原因：聊天记录会丢，账号也可能丢。仓库是唯一的备份，每次提交都推到 GitHub。每天还要写一篇开发日志，失败和返工也照写。

> **规矩 3：** 任何决定、任何学到的做法，都写进仓库。只存在聊天里的东西，等于没发生过。

### 四、共用的东西要排队，排队要有期限

Unity 编辑器只能开一个。二十多个会话都要用它重建场景、截图，只能排队。我们用一个锁文件：要用就写上自己的名字和时间，用完删掉，别人看到锁就等。

有一晚，一个排队脚本拿着锁去等另一件事，没有设超时。所有会话白白等了一个小时。

> **规矩 4：** 拿着锁的任务必须有总期限。时间一到就交还、删锁，永远不许无限等下去。

### 五、能拦住命令的才叫检查

就是开头那件事。规矩其实早就有：重新编译之前，先查一下我是不是在玩。可它只管"编译"这个动作。放一张贴图、一段音频也会触发导入，谁都没想到这也算。

而且那时的检查只会打印一行"正在试玩"，然后照做不误。现在它会直接让命令失败：编辑器在运行游戏，就什么都不许放进项目。

> **规矩 5：** 保护人的检查必须能拦住命令。只提醒，等于没检查。

### 六、要一起改的文件，在外面写齐再放进去

Unity 一看到新脚本就开始编译。有一晚，两个子代理各留下半个没写完的脚本，互相引用对不上，整个项目编不过，所有会话跟着卡住。

> **规矩 6：** 互相依赖的一批文件，先在项目外面写完，再一次放进去。

### 七、机器人测不出好不好玩，也测不全坏没坏

AI 会自己跑机器人测试，也会截图检查。但第七章扫地时，扫帚从手里飞走的 bug，是我玩出来的。机器人每一帧都是固定的 1/60 秒；我的电脑偶尔卡一下，那一帧特别长，一个弹簧就算爆了。

现在机器人测试的帧时间从 8 毫秒到 250 毫秒，忽长忽短。可"好不好玩"这件事，还是只能人来玩。

> **规矩 7：** 机器人测试要模拟真实的卡顿。好不好玩，只有人玩过才知道。

### 八、"看着不对"要先变成数字

有一阵，所有角色走路都腿歪，站着的时候脚还悬在半空。跟 AI 说"走得自然一点"，改不出来。

后来让它量：膝盖角度、左右步幅、脚掌在地上滑了几厘米。数字一出来，原因就找到了：每个动作文件都各自生成了一套骨骼对应关系。统一成一套之后，所有角色一起好了。

> **规矩 8：** "看着不对"先翻译成能量的数字，再让 AI 去改。

【图 3：步态采样图，改前和改后。】

### 九、AI 画的图，必须从游戏截图出发

GPT 画的第二章开场插图很漂亮，可它画的是它想象中的世界。我当时的原话是：「玉米都是玉米，要素都对得上，但是样子完全不一样。」

从那以后，每张图都从一张游戏截图开始画，审图时拿截图对照颜色、比例和人脸。场景搭完，再从三个机位拍下来，和参考图并排比。

> **规矩 9：** 参考图和成品必须能并排放。对不上的图，再好看也不用。

【图 4：参考图和实机并排。】

### 十、三次没变好，就停下来换办法

AI 很能干，也很愿意"再试一次"。有个会话给多萝西补帽子下面的头发，补了 23 版，远看 85 分，近看太阳穴还是锯齿。最后我决定把多萝西整个重做，这 23 版全成了临时版。

反过来的例子：GPT 写章节标题的中文字，三次都写错字。我们没让它试第四次，而是换了办法：先给它一张字形正确的参考图，再让它画。

> **规矩 10：** 同一个问题三次没进步，就停下来，报数字，换思路。

### 代价

这套做法不便宜，也不完美。额度上限撞过好几次，每次一停就是一个小时左右。翡翠城的建筑九成推倒重做，多萝西也要整个重做。这些在每天的开发日志里都照实写着。

如果你只想要工具链：GPT 画概念图 → Tripo 生成角色 → Blender 整理和绑骨 → Mixamo 动作 → Unity 6.3 URP → 网页版跑在 WebGPU 上。开发全部由 Claude Code 完成。

### 下一篇

不会写代码，不等于什么都不用懂。要指挥得动 AI，有一些基本的知识和名词必须懂。

下一篇我会写：一个外行怎么快速入门一个领域，以及我在这 15 天里最先学会的那些东西。想看，就关注我。

游戏免费，打开浏览器就能玩：wizofoz.cc

雷霆俊叶 @leitingjunye

---

这个项目的起点，是 Sac 的《小王子：星辰之旅》和他写的制作长文。我们的角色从 Tripo 到 Mixamo 的那条流程，就是照着他的文章学的。谢谢。

- 游戏：littleprince.dev
- 长文：https://x.com/Saccc_c/status/2110694725640474759

---

## English version

**Title**
> Directing an AI Game Studio: 10 rules from 15 days of building a 3D game with twenty Claude sessions

**Cover**: ART-359 A v2 or B v2 (`SourceArt/concept/promo/ART-359_cover_A_v2_2400.png` / `_B_v2_2400.png`). It already reads "THE ULTIMATE GUIDE TO / Directing an AI Game Studio / How a team of Claude sessions built a 3D Wizard of Oz / @ycdjry".

---

One evening I was playtesting chapter eight. Dorothy clicked her heels three times, and the story froze.

Nothing was wrong with chapter eight. Another AI session had dropped a file into the project while I was playing. Unity recompiled on the spot and killed every running cutscene.

At the time, more than twenty Claude sessions were working on the game at once.

[Image 1: a frame or a 10-second clip from the 72-second showreel.]

The game is *The Yellow Brick Road*, a 3D storybook adaptation of *The Wonderful Wizard of Oz* that runs in the browser: a prologue and eight chapters, from the Kansas cyclone to the Emerald City and home again.

15 days. 1,400+ commits. 70,000+ lines of code. I have no programming background, and I didn't write a single line of it. My job was different: 17 rounds of playtesting and 286 numbered notes.

Each of the ten rules below was written after something broke. They all live in the project's rules file, and every new session reads it before starting work.

### 1. The human does three things: play, decide, pay

I'm the producer. Claude does all the development: code, scenes, animation, version control. GPT only draws. Tripo turns drawings into character models. Anything that needs a login or a payment is mine.

That split changed several times. For one day, motion design went to GPT, but GPT can't touch Unity, and passing files back and forth was slower than letting Claude do it. That evening I changed it: all development to Claude, GPT only draws.

Deciding isn't just picking options. It's setting the bar. One thing I said became the standard for every session: we take things from 95 to 99, not stop at 90.

> **Rule 1:** The human does only what AI can't or shouldn't: playtest, set the bar, decide, log in and pay. Hand off everything else.

### 2. Every file has exactly one owner

One commander session reviews, dispatches and decides. It doesn't build. Each chapter, prologue through eight, has its own session that owns that chapter's scenes, story and lines. Shared scripts belong to a single session; anyone else asks the commander first. Art, modelling, audio, release and promo each have their own sessions too.

Why so strict? When two sessions edit the same file, the later write silently overwrites the earlier one. No error, no conflict. We lost a fix that way once.

> **Rule 2:** Every file has one owner. To change someone else's file, ask whoever assigns the work.

[Image 2: the team chart, `docs/promo/article/team_en.png`.]

### 3. If it isn't in the repo, it didn't happen

Sessions share no memory. Every agreement lives in one rules file: goals, roles, who owns which files, a message board, and a decision log where I'm quoted word for word, with dates. A new session reads it first.

There's another reason. Chats get lost; so can accounts. The repo is the only backup, and every commit is pushed to GitHub. There's also a devlog entry every day, failures included.

> **Rule 3:** Every decision and every lesson goes into the repo. If it only exists in a chat, it never happened.

### 4. Shared things need a queue, and every place in the queue has a deadline

There's one Unity editor and twenty-odd sessions that need it to rebuild scenes and take screenshots. So they queue. Whoever uses it writes their name and the time into a lock file, and deletes it when done. Everyone else waits.

One night a queued script held the lock while it waited on something else, with no timeout. Every session sat idle for an hour.

> **Rule 4:** Any job that holds a lock has a hard deadline. When time's up, it releases the lock. Nothing waits forever.

### 5. A check that can't stop the command isn't a check

That's the chapter-eight freeze. The rule already existed: before recompiling, check whether I'm playing. But it only covered compiling. Dropping in a texture or an audio file triggers an import too, and nobody had counted that.

And the check only printed a warning, then carried on. Now it fails the command: while the game is running, nothing goes into the project.

> **Rule 5:** A guard that protects a person must be able to block the command. A warning is not a guard.

### 6. Write related files outside the project, then move them in together

Unity compiles the moment a script appears. One night two sub-agents each left a half-written script behind. Their references didn't match, the whole project stopped compiling, and every session stalled.

> **Rule 6:** Files that depend on each other are finished outside the project, then moved in at once.

### 7. Robots can't tell you if it's fun, and they don't catch every crash

The sessions run robot playthroughs and screenshot checks. But the broom that flew out of Dorothy's hands in chapter seven was something I found by playing. The robot stepped at a fixed 1/60 of a second. My machine hitched once, that one frame ran long, and a spring blew up.

Robot runs now use frame times anywhere from 8 to 250 milliseconds. Whether it's fun is still a human's job.

> **Rule 7:** Robot tests should stutter like a real machine. Only a person who plays it knows if it's fun.

### 8. Turn "it looks wrong" into a number

For a while every character walked with crooked legs and floated above the ground. Telling the AI to "make it look natural" got nowhere.

Then we had it measure: knee angles, stride length, how many centimetres a foot slid. The numbers found the cause. Every animation file had generated its own bone mapping. One shared mapping fixed every character at once.

> **Rule 8:** Translate "it looks wrong" into something you can measure, then let the AI fix it.

[Image 3: gait sample sheet, before and after.]

### 9. AI concept art starts from a game screenshot

GPT's opening illustration for chapter two was beautiful, but it was a world GPT had imagined. What I said at the time: the corn is all corn, every element is there, but it looks nothing like the game.

Since then every image starts from an in-game screenshot, and every review compares colour, scale and faces against it. When a scene is built, it's shot from three cameras and placed next to its reference.

> **Rule 9:** Reference and result must sit side by side. If they don't match, it doesn't ship, however pretty.

[Image 4: reference and in-game, side by side.]

### 10. Three tries without progress: stop and change approach

AI is capable, and always happy to try once more. One session patched the hair under Dorothy's hat 23 times. From afar it looked 85% right; up close, her temples were still jagged. In the end I decided to remodel Dorothy entirely, and all 23 versions became placeholders.

The other way round: GPT got the Chinese chapter titles wrong three times. We didn't ask for a fourth. We changed the method: give it a correctly drawn reference first, then let it paint.

> **Rule 10:** Three attempts with no progress means stop, report the numbers, change approach.

### What it cost

Not cheap, not perfect. We hit usage limits several times, each a pause of about an hour. Nine in ten Emerald City buildings were torn down and rebuilt, and Dorothy is getting a full remodel. The daily devlog records it all.

The toolchain, if that's all you want: GPT concept art → Tripo characters → Blender cleanup and rigging → Mixamo animation → Unity 6.3 URP → WebGPU in the browser. All development by Claude Code.

### Next

Not writing code doesn't mean you can skip understanding it. To direct AI, there are some basics and some vocabulary you have to know.

Next I'll write about how an outsider gets into a new field fast, and the first things I learned in these 15 days. Follow along if you want to read it.

The game is free, in your browser: wizofoz.cc

Jerry @ycdjry

---

This project started with Sac's *The Little Prince: Across the Stars* and his write-up on how he made it. Our character pipeline, from Tripo to Mixamo, follows his. Thank you.

- Game: littleprince.dev
- Write-up: https://x.com/Saccc_c/status/2110694725640474759

---

## 配图清单

| # | 位置 | 文件 | 状态 |
|---|---|---|---|
| 封面 | 中文 | `docs/promo/article/cover_zh.png`（2400×1351）：ART-359 无字底图 + 霞鹜文楷 / 思源黑体排字，配色照 A 版（墨蓝 + 罂粟红），字在 5:2 裁切内 | **v1 已排**，`make_figs.py` 重出 |
| 封面 | 英文 | `SourceArt/concept/promo/ART-359_cover_A_v2_2400.png` 或 B，用户在晨报里选 | 已有 |
| 1 | 开头 | 72 秒展示片的一帧或 10 秒片段 | 等展示片定稿 |
| 2 | 第二节 | `docs/promo/article/team_zh.png` / `team_en.png`（1200×1560）：分工图，按 375 pt 手机宽度检查过字号 | **v1 已排** |
| 3 | 第八节 | 步态采样图（`docs/reviews/gait-20261028/after/samples_sheet.png`）配改前的试玩截图 | 要重排成一张干净的前后对比 |
| 4 | 第九节 | 参考图和实机并排（`docs/reviews/audit-ch1-20261103/compare_*.jpg` 里挑） | 要挑图 |

配图上的字全部用游戏里的字体排（霞鹜文楷、思源黑体、Libre Baskerville，都是 OFL 授权）。X 长文正文的图会按宽度缩放，不裁切；封面按 5:2 裁切，字放在中间安全区。

## 发布前核对

| # | 事 | 为什么 |
|---|---|---|
| 1 | ~~"代码我一行没写"是否属实~~ **已确认** | 用户原话见文件开头 |
| 2 | wizofoz.cc 发布当天能打开、能玩 | 结尾的链接指向它 |
| 3 | 提交数、代码行数、试玩轮数、反馈条数当天重新数 | 数字只能比实际少，不能多 |
| 4 | 所有配图发前查私人信息：私人 GitHub 名、Gmail、本机用户名 | 截图里最容易带出本机路径 |
| 5 | "碰鞋跟"会不会剧透 | 用户：其他问题都不大 |
| 6 | 结尾预告了第二篇 | 发了就必须写（`15_second_article_quickstart.md`） |
| 7 | 发布时间 | 按 `02_playbook.md`：首发帖两天后；中文北京时间晚 7 到 8 点，英文美东上午 |
