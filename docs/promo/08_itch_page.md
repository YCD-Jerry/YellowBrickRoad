# 08 · itch 页面：文案、截图清单、后台设置

> 宣发会话，2026-11-08。**这是草稿，由用户自己建页面、上传、发布。** 没有写游戏时长和配置要求，要等实际构建后再填。
> 用户定了四个渠道都要、全部免费、网页版也是完整版（`09_channels.md`）。网页版放自己的固定网址，itch 页面放下载和链接；方括号是要等网址定了再换的地方。

## 一、页面文案

**标题：** The Yellow Brick Road（绿野仙踪：黄砖路）

**一句话（页面简介，也是分享时显示的那行）：**

> A 3D storybook game of the original 1900 *Wonderful Wizard of Oz*. Silver shoes, not ruby.

### 英文正文

> Walk the road from the Kansas prairie to the Emerald City and home again, in a 3D storybook made from L. Frank Baum's 1900 book. Not the film: the shoes are silver, the Witch melts the way the book says, and the Wizard is as much of a humbug as he should be.
>
> **In the game**
> - A prologue and eight chapters, from the cyclone to Aunt Em's door
> - Meet the Scarecrow, the Tin Woodman and the Cowardly Lion, and help each of them on the way
> - Nine hidden emeralds, for anyone who wanders off the road
> - English and Chinese
>
> **Play**
> [Play the whole game in your browser: link. Or download it for Windows below.]
>
> **Controls**
> WASD or arrow keys to walk, Shift to run, mouse to look. **F** to interact, Space to read on. M for the map, B for the bag, Esc to pause. Keys can be changed in the settings.
>
> **How it was made**
> Made by ycdjry (@雷霆俊叶), one person directing a team of AI sessions: Claude wrote the code, GPT painted the concepts, Tripo made the characters. The devlog is here, mistakes included: [link]
>
> **Music and sound**
> [The credits line from the game, see section 三]

### 中文正文（放在英文后面，或者单独发帖时用）

> 从堪萨斯的草原走到翡翠城，再走回家。这是一本能走进去的 3D 绘本，改编自 L. 弗兰克·鲍姆 1900 年的原著。不是电影：鞋是银的，故事也按书里的走。
>
> **游戏里有什么**
> - 序章和八个章节，从龙卷风一路走到艾姆婶婶的门口
> - 遇见稻草人、铁皮人和胆小的狮子，路上帮他们一把
> - 九颗藏起来的翡翠，留给爱走岔路的人
> - 中文和英文
>
> **怎么玩**
> [整个游戏都可以在浏览器里玩：链接。也可以在下面下载 Windows 版。]
> WASD 或方向键走路，Shift 跑，鼠标看。**F 互动**，空格读下一句。M 地图，B 背包，Esc 暂停。按键可以在设置里改。
>
> **怎么做出来的**
> 由 @雷霆俊叶（ycdjry）一个人指挥一队 AI 会话：Claude 写代码，GPT 画概念图，Tripo 做角色。开发日志都在这里，失败也写了：[链接]

**发之前核对：** "女巫怎么融化""奥兹是骗子"这两句是原著情节，会不会剧透你定，不想要就删掉那半句。

## 二、截图清单

**现有候选都是编辑模式的审查图（1280×720），不是实机，分辨率也偏低。最好在 Windows 版里按同样的机位重拍 1920×1080；赶时间可以先用。**

| 顺序 | 内容 | 现有候选 | 状态 |
|---|---|---|---|
| 封面 | 标题 + 插画 | `docs/press/title_key_art_zh.png`（1672×941，有中文字） | 裁成封面前要决定主标题写法，英文版要另做（决定 A） |
| 1 | 黄砖路第一眼 | `docs/reviews/world-final-20261103/road1_ch1_meadow.png` | 看得到旧版多萝西就要重拍 |
| 2 | 罂粟花田 | `docs/reviews/c5-20261103/field_1_bank_eye.png` | 好 |
| 3 | 翡翠城远景 | `docs/reviews/ec2-look-20261105/a_road_far.png` | 好 |
| 4 | 翡翠城街道 | `docs/reviews/ec2-city-20261105/c_street.png` | 好 |
| 5 | 喷泉广场 | `docs/reviews/ec2-city-20261105/i_fountain_court.png` | 好 |
| 6 | 回到堪萨斯 | `docs/reviews/ch8-polish-20261107/50_go_in_after.png` | 好 |
| 7 | **玩法截图**：三个伙伴之一 + F 提示 | 没有 | **必须实机拍**。只有风景图的页面看不出是游戏 |
| 8 | **玩法截图**：第七章迷宫或小游戏 | 没有 | 必须实机拍 |

**拍摄前：** 关掉开发菜单；别露出 Unity 窗口、邮箱和文件路径。预告片做好后放在截图上面。

## 三、后台设置（用户操作）

| 项 | 建议 | 备注 |
|---|---|---|
| 账号 | `ycdjry` | 页面地址里会带账号名，不要用旧账户 |
| Kind of project | Downloadable | 网页版放链接，不用 itch 的网页位：大小放不下，而且每次更新都会丢存档（`09` 第六节） |
| Release status | Released | 不写 Early Access，除非你还想继续大改 |
| Pricing | 免费（"$0 or donate" 可选） | 已定全部免费 |
| Classification | Games | |
| Platforms | Windows | Mac 和 Linux 没构建过，别勾。Windows zip 877.8 MiB（11-09 实测），在默认 1 GB 单文件限制内，但接近，内容再增加要注意 |
| Genre / Tags | Adventure；3D、Story Rich、Fairy Tale、Singleplayer、Walking Simulator 之类，选 itch 列表里有的 | |
| Languages | English、Chinese (Simplified) | |
| **AI 披露** | **如实选"用了"**，子项按实际勾：图像、代码；文本和声音你来判断 | 见下 |
| 常见问题 | 写上：网页版很卡时，先确认浏览器开了硬件加速；双显卡笔记本到 Windows 设置 → 图形，给浏览器选"高性能" | 页面没法替玩家做这件事（`09` 第七节） |
| Community | Comments 开 | 帖子里说的"玩到 bug 留言"要有地方留 |
| Visibility | 先 Draft，试过再 Public | 首发帖之前先用小号或无痕窗口打开一遍 |

**AI 披露要认真对待。** itch 从 2024 年开始要求披露生成式 AI，范围后来又扩大，选"是"会打上 AI Generated 标签，不答就两边的标签都没有（来源都是媒体报道，itch 的最新说法要在后台看）。我们的定位本来就是"一个人指挥 AI 团队"，如实选和宣传是一致的，别因为标签犹豫。有些玩家会用过滤器排除 AI 作品，这是要接受的代价。

**署名要放到页面上：** 音乐 CC BY 要求署名，比如 `Music: "Teddy Bear Waltz" by Kevin MacLeod (incompetech.com), CC BY 4.0`。页面直接列出鸣谢页的音乐和声音署名，从 `Assets/_Project/Localization/Source/` 和游戏里的鸣谢页抄，别凭记忆写。**字体的鸣谢还缺，先补（`06` 第三节）。**

## 四、上传前最后看一眼

1. 用没有登录过的浏览器打开页面。
2. 网页版：能加载；中文和英文系统各看一次；Esc 退出鼠标后能回来；刷新后存档还在。
3. Windows 版：下载解压能直接运行，别依赖项目目录。
4. 页面上找不到 "Over the Rainbow"、红宝石鞋的图，或者 1939 电影的任何东西；也找不到旧账户名和私人邮箱。
5. 链接都点一次：开发日志、skill。**这两个链接要等精选版和 skill 放到新地址**（`05_public_repo_plan.md`），没放出来之前，删掉页面上写开发日志的那半句。

## 来源

- [Engadget：itch 要求素材创作者披露生成式 AI](https://www.engadget.com/ai/itchio-marketplace-now-requires-asset-creators-to-disclose-their-use-of-generative-ai-130031999.html)
- [PC Gamer：同一政策](https://pcgamer.com/software/platforms/indie-distribution-platform-itch-io-now-requires-asset-creators-to-disclose-the-use-of-generative-ai-in-their-work)
- [gaming.net：itch 把披露筛选扩展到搜索](https://www.gaming.net/itch-io-expands-ai-disclosure-filters-to-search-results/)（单一来源）
