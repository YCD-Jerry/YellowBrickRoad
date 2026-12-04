# 音乐方案 v1 · 以《Over the Rainbow》为主导动机

日期：2026-10-25 · 作者：Claude · 状态：**方案，待用户确认**（确认后写进 `SourceArt/TEAM.md` 决定记录，并同步更新 PRD 第 9 节和第 14 节第 4 条）

依据：`docs/PRD.md`（第 2.3、5、9、10.5 节）、`SourceArt/audio/AUD-001_ch0_audio_brief_v1.md`、`SourceArt/audio/free_assets_20261025/README_v2.md`、`OVER_THE_RAINBOW_candidates_v2.md`。

范围：只是文字方案。不改 Unity，也不生成音频。章节编号按现在的 0–8 章（PRD 第 9 节写的“第二章变彩色”是旧编号，指的就是现在第 1 章推门那一刻）。

---

## 0. 一页结论

- **两个主题，各管一件事。**《Over the Rainbow》（下称 **Rainbow**）只代表“家、想家、颜色”。另外写一首原创的**黄砖路主题**（下称 **Road**），代表“旅途和伙伴”，平时走路、地图、伙伴加入都用它。Rainbow 越少出现，每次出现越值钱。
- **完整旋律只出现 3 次**：主菜单（远方版）、第 1 章推门变彩色、第 8 章回家。片尾字幕可以加一个演唱版，是全游戏唯一有人声的曲子，要不要做由你定。
- **短动机最多每章一次**，全游戏 7 处，而且只用开头的一个乐句。
- **全游戏只在回家那一刻落到主音，完整终止一次。**之前每次出现都停在半终止或阻碍终止上：这首歌一直在问“在哪里”，回到家才有答案。正好对上主题“你想要的东西，其实你早就有了”。
- **堪萨斯的毡音钢琴在第 0 章从不弹这段旋律，第一次弹就是第 8 章回家。**旋律其实一直都在，只是要绕一大圈才听见。
- 现有的序章音乐：**MUS-06 改编成动机版**，**SFX-25（颜色透出来）改成动机开头的两个音**，MUS-01～05 保持原创，不带 Rainbow。主菜单不再借用 MUS-01，改用新的 MUS-00。
- Rainbow 相关的曲目建议**请真人编曲**（或者由我们自己写 MIDI 再由真人制作）。AI 音乐工具只用于其余原创曲目；Rainbow 曲目能不能用 AI 辅助，要先看授权合同和工具条款（见第 5 节）。

---

## 1. 概念

### 1.1 动机切片

下面用乐句位置称呼，不抄谱、不引歌词。

| 代号 | 是什么 | 可以出现在哪里 |
|---|---|---|
| **R1** | 副歌开头的**八度上跳**两音 | A、B 级都可以用；这是全游戏辨识度最高的“签名” |
| **R2** | 副歌第一整句（A 段首句） | A、B 级都可以用；B 级里要在句尾悬住，不解决 |
| **R3** | 桥段（B 段） | 只用于 A 级 |
| **R4** | 最后一句和终止式 | 只有 MUS-85 回家能**落到主音**；其他 A 级曲目在这里转成半终止或阻碍终止 |
| 主歌（verse） | 副歌前的引子 | 默认不用。如果授权包含主歌，可以只在 MUS-90 片尾用 |

### 1.2 三个使用级别

| 级别 | 含义 | 曲目 |
|---|---|---|
| **A · 完整旋律** | R1→R4 完整 AABA 一遍 | MUS-00 主菜单（远方版）、MUS-10 推门变彩色、MUS-85 回家；可选 MUS-90 片尾演唱版 |
| **B · 短动机** | 只用 R1 或 R2，单次播放，从不进循环 | SFX-25（第 0 章两次笑声）、MUS-06（第 0 章入睡）、MUS-12（第 1 章北方好女巫）、MUS-24（第 2 章“没有比家更好的地方”）、MUS-35（第 3 章 v1 结尾“未完待续”）、MUS-53（第 5 章醒来）、MUS-83（第 8 章格琳达揭晓银鞋） |
| **C · 静默** | 一个音都不出现 | 其余所有曲目。**第 4、6、7 章整章不出现。** |

### 1.3 为什么放在这几个地方

- **第 0 章（灰色的家）：只有影子。**多萝西两次笑的时候颜色透出一点，同时响起 R1 的两个音，用风铃一样的音色（SFX-25），马上又褪回灰色。睡着时的 MUS-06 把 R2 放得很慢，最后一个音不落下来。玩家这时还不知道这是什么旋律。
- **第 1 章推门：旋律第一次完整出现。**还是 SFX-25 那两个音，但这次不褪色：高音一到，弦乐进来，饱和度恢复。玩家会意识到“颜色就是这段旋律”。
- **第 2～7 章：主要靠 Road 和伙伴各自的动机。**Rainbow 只在原著里提到“家”的几个地方出现一下。第 2 章稻草人问多萝西为什么还想回灰扑扑的堪萨斯，她回答，没有比家更好的地方，这句话出自原著第 4 章，在这里放 R2，这是全书最需要这段旋律的地方。翡翠城（假的魔法）、西方女巫（离家最远）整章不出现，用沉默把回家那一刻衬出来。
- **第 8 章回家：唯一一次完整终止。**由堪萨斯的毡音钢琴独自弹出 R1，是它全游戏第一次弹这段旋律。弦乐和中提琴跟进，艾姆婶婶抱住她的时候落到主音。之后是草原微风，然后片尾。
- **主菜单：远方版。**你建议主菜单放完整旋律。我同意放，但要换一种配器：像隔着一道墙从八音盒里传出来，声音小、高频也收着。否则玩家在主菜单就听到完整的管弦乐版，第 1 章推门的冲击力会减半。主菜单播完一遍后，转成没有旋律的 MUS-00_idle 循环，不让玩家停在菜单时反复听它（防止听腻）。

### 1.4 防止听腻的硬性规则

1. A 级旋律全游戏 3 次（加上可选的片尾）。v1 只做到第 3 章，所以 v1 里只会听到 2 次（主菜单、推门）。
2. B 级每章最多 1 次，只能是单次播放，**任何循环文件里都不能有 Rainbow**。唯一的例外是 MUS-00 本身播一遍，播完换 idle。
3. 危险、追逐、搞笑、谜题段落永远不用 Rainbow。
4. 回家之前，任何版本都不落到主音完整终止。
5. 调性：堪萨斯曲目（MUS-01、02、06）和 MUS-85 用**同一个调**（建议 D 大调），SFX-25 的两个音就用这个调的 D4→D5。MUS-10 推门高一个全音（E 大调），听起来更亮。MUS-00 远方版用 D 大调，但配器很薄。
6. **不碰电影的其他东西。**我们只拿到这一首歌的词曲授权。下面这些都不能用，原创曲目送审时要专门对照，避免听起来相像：电影里的其他歌曲（《We're Off to See the Wizard》《Ding-Dong! The Witch Is Dead》《If I Only Had a Brain / a Heart / the Nerve》《If I Were King of the Forest》《The Merry Old Land of Oz》、芒奇金人的各段歌、温基卫兵的进行曲合唱）、Herbert Stothart 的电影配乐（尤其是女巫和古尔奇小姐的主题、龙卷风段落）、电影里 Rainbow 的编曲和前奏。我们自己的 Rainbow 编曲要从谱子出发，**不要扒电影的编曲**。

### 1.5 其他主题（全部原创）

| 主题 | 代表 | 主奏乐器 | 写法要点 |
|---|---|---|---|
| **Road** 黄砖路 | 旅途、陪伴 | 尼龙弦吉他、竖琴、轻弦乐；伙伴加入后叠层 | 4/4 行走感，大调五声音阶，旋律简单到可以哼。和 Rainbow 用同一套和声语言，但**不用八度上跳开头** |
| 稻草人 | 软软的、乐观 | 大管、单簧管 | 切分、东倒西歪，乐句结尾常常“绊一下” |
| 铁皮人 | 温柔、多愁善感 | 钢片琴（发条感伴奏）＋独奏大提琴（心） | 开始像机械，上油以后越来越抒情 |
| 狮子 | 胆小又勇敢 | 圆号 | 开始声音小、往后缩，跳深谷时一次比一次高 |
| 翡翠城 / 奥兹 | 华丽但空心 | 羽管键琴、玻璃琴、铜管 | 宏大里藏着一支玩具小哨，揭穿时只剩小哨 |
| 西方女巫 | 威胁，但不吓人 | 低音单簧管、低音大管、弦乐拍击弓杆 | 全音阶、半音下行；**避开电影女巫主题的节奏型** |
| 格琳达 / 南方 | 安心 | 竖琴、弦乐、钟琴 | 和 MUS-12 北方好女巫同一配器家族 |

---

## 2. 曲目表（cue sheet）

### 2.1 编号和读表方法

- 编号按章：主菜单 MUS-00；第 0 章 MUS-01～06（沿用 AUD-001）；第 N 章 MUS-N0～N9；全局 MUS-90～93。
- “Rainbow”一栏：**A** = 完整旋律，**B** = 短动机（写明 R1/R2），**—** = 静默。
- 速度用 BPM（四分音符）。循环曲目同时写小节数，方便按采样精确导出（见第 4.3 节）。
- “过渡”是播放规则，由 Claude 在 `AudioDirector` 里实现。默认交叉淡化 2–3 秒；有对白时音乐压低 3–6 dB（AUD-001 已有规则）。
- v1 = 第一版（主菜单＋第 0～3 章）需要的曲目，标 ★。

### 2.2 主菜单与全局

| 编号 | 用途 / 触发 | 情绪 | 配器 | 速度 | 时长 | 循环 | Rainbow | 过渡 |
|---|---|---|---|---|---|---|---|---|
| ★MUS-00 | 主菜单，玩家第一次点击后开始（浏览器要求用户先操作才能出声） | 遥远、温暖、像回忆 | 八音盒或钢片琴主奏旋律，竖琴，很轻的弦乐长音 | 66，可以自由速度 | 2:00–2:15 | 否，播一遍 | **A**（远方版，R4 不解决） | 结尾的半终止和弦延长 4 秒后，交叉淡化 4 秒进 MUS-00_idle |
| ★MUS-00_idle | 主菜单停留超过一遍 | 安静等待 | 竖琴分解和弦、柔和长音 | 66 | 16 小节 ≈ 58 秒 | 是 | —（只有和声，没有旋律） | 一直循环；点“开始旅程”后 2 秒淡出 |
| MUS-00_home | （v2 可选）通关后主菜单换成这个 | 回家后的平静 | 毡音钢琴独奏 | 60 | 1:45–2:00 | 否 | **A**（家的版本，可以完整终止） | 同 MUS-00 |
| ★MUS-91 | 黄砖路章节地图 | 轻快、期待 | Road 主题的八音盒或钢片琴版，竖琴 | 88 | 16 小节 ≈ 44 秒 | 是 | — | 进入章节时 1.5 秒淡出，接 MUS-93 |
| ★MUS-93 | 章节标题卡 | 翻开新的一页 | 竖琴上行，加 Road 主题前 4 个音 | 88 | 4–6 秒 | 否 | — | 一次；接该章第一首曲子，或直接接开场旁白的曲子 |
| MUS-90 | 片尾字幕（第 8 章后，v1 第 3 章后不用） | 回家后的感谢 | 见第 3 节，有演唱版和纯音乐版两个版本 | 72 | 3:00–3:30 | 否 | **A**（可选**演唱**） | MUS-85 结束、旁白结束后 2 秒静默再进 |
| 暂停菜单 | 不做新曲子。当前音乐加低通到 1 kHz，并压低 6 dB | — | — | — | — | — | — | 继续游戏后 0.5 秒恢复 |

### 2.3 第 0 章 · 灰色的家（沿用 AUD-001，改两处）

| 编号 | 用途 / 触发 | 情绪 | 配器 | 速度 | 时长 | 循环 | Rainbow | 过渡 |
|---|---|---|---|---|---|---|---|---|
| ★MUS-01 | 开场三页旁白 | 安静、辽阔，灰色里有一点暖 | 毡音钢琴、中提琴长音 | 60 | 12 小节 ≈ 48 秒 | 是 | —，**保持原创** | 沿用 AUD-001。**不再用于主菜单** |
| ★MUS-02 | 扔树枝两次 | 轻快、亲近 | 毡音钢琴、拨弦、木质轻敲 | 76 | 24 小节 ≈ 76 秒 | 是 | —，保持原创。SFX-25 响时，乐句里要留出空拍 | 沿用 AUD-001 |
| ★MUS-03 | 起风、找托托（底层＋脉冲两层） | 不安靠近，不恐怖 | 低音弦乐、疏落钢琴、轻脉冲 | 66 | 14 小节 ≈ 51 秒 | 是 | —，保持原创 | 沿用 AUD-001 |
| ★MUS-04 | 屋子旋转升空 | 不安转为惊奇 | 弦乐缓升、钢琴上行、泛音 | 自由 | 12–18 秒 | 否 | —，保持原创。**不要在这里预告 R1**，留给第 1 章 | 沿用 AUD-001 |
| ★MUS-05 | 空中屋内、救托托 | 梦境般悬浮 | 弦乐长音、钢琴、钢片琴 | 58 | 14 小节 ≈ 58 秒 | 是 | —，保持原创 | 沿用 AUD-001 |
| ★MUS-06 | 躺床、结尾旁白、睡着 | 摇篮般安全，像在做梦 | 毡音**风琴**（簧风琴）或柔弦主奏 R2，竖琴，极轻钢片琴 | 54 | 循环段 12 小节 ≈ 53 秒，加一段 12–16 秒的尾声 | 循环段是；尾声否 | **B：R2**，**改编成动机版** | 循环段按 AUD-001 由游戏控制淡出。落地黑屏前，切到 `MUS-06_lullaby_tail`，最后一个音不落主音，然后静默，接 SFX-24 闷响 |
| ★SFX-25 | 两次笑声，颜色透出（不是音乐编号，但属于动机） | 一闪即逝 | 玻璃风铃或钢片琴，**R1 两个音 D5→D6**，有温暖的余响 | — | 1.5–2 秒 | 否 | **B：R1** | 两个变体音色略有不同，音高相同。**改掉 AUD-001 里“无可辨认旋律”那一条** |

> 说明：MUS-06 把 R2 交给簧风琴（或者柔弦），而不是毡音钢琴，是为了守住第 1.3 节的规则：毡音钢琴整个第 0 章都不碰这段旋律。

### 2.4 第 1 章 · 奥兹国的第一天

| 编号 | 用途 / 触发 | 情绪 | 配器 | 速度 | 时长 | 循环 | Rainbow | 过渡 |
|---|---|---|---|---|---|---|---|---|
| ★MUS-10 | 推开屋门，灰色变彩色（全游戏最重要的镜头） | 惊奇、豁然开朗、眼泪要掉下来 | 先是 SFX-25 同款风铃奏 R1，高音一到全体弦乐、木管、竖琴、钟琴进入；单簧管或长笛接 R2；桥段由大提琴和圆号接 | 70，有呼吸感 | 1:50–2:10 | 否 | **A**（E 大调，R4 转阻碍终止） | 开门前 1 拍完全安静（只有门响）。R1 的高音对准饱和度恢复那一帧。过场结束、玩家能自由走动后音乐继续，不重新开始。芒奇金人出现时，在下一个**乐句边界**淡出 3 秒进 MUS-11（乐句边界时间表随文件交付，见 4.3） |
| ★MUS-10_tail | 玩家跳过过场时用的收尾 | 同上 | 同上 | 70 | 6–8 秒 | 否 | 只有和声余响 | 跳过时，MUS-10 用 1 秒淡出，叠进这段收尾。之后直接进 MUS-11 |
| ★MUS-11 | 芒奇金村（蓝色） | 好奇、胆小又热情 | 木笛、钟琴、拨弦、手风琴般的簧乐器 | 96 | 32 小节 ≈ 80 秒 | 是 | — | 对白时压低；进 MUS-12 用 3 秒交叉淡化 |
| ★MUS-12 | 北方好女巫出现，额头一吻，穿上银鞋，告诉她去翡翠城找奥兹才能回家 | 温柔、神秘、被保护 | 竖琴、钢片琴、弦乐泛音 | 60 | 45–60 秒 | 否 | **B：R2**，钢片琴，句尾悬住 | R2 对准女巫说“回家”的那一句（由 Claude 把触发点设在那条对白上）。结束后回到 MUS-11 或进 MUS-13 |
| ★MUS-13 | 踏上黄砖路（Road 主题第一次出现）。分层：`base`（多萝西＋托托）、`scarecrow`、`tin`、`lion` | 轻松、阳光、出发 | base：尼龙弦吉他、竖琴、轻弦乐、木块；各层见第 3 节 | 88 | 32 小节 ≈ 87 秒 | 是，**各层长度完全一样** | — | 第 1 章只开 base。之后每加入一个伙伴，在下一小节开头用 2 秒淡入他那一层 |

### 2.5 第 2 章 · 稻草人

| 编号 | 用途 / 触发 | 情绪 | 配器 | 速度 | 时长 | 循环 | Rainbow | 过渡 |
|---|---|---|---|---|---|---|---|---|
| ★MUS-20 | 玉米地，乌鸦在啄玉米 | 有点调皮，阳光下的田野 | 拨弦、短笛点缀、木管跳音、轻打击 | 100 | 32 小节 ≈ 77 秒 | 是 | — | 从 MUS-13 交叉淡化 3 秒进入 |
| ★MUS-21 | 按住 F 把稻草人放下来，他自我介绍 | 松了一口气，好笑 | 大管、单簧管，稻草人动机第一次出现 | 92 | 放下 4–6 秒短句；之后 16 小节 ≈ 42 秒循环 | 短句否，循环段是 | — | 放下成功时奏短句，然后接循环 |
| ★MUS-22 | 岔路口找对的路，三句“胡思乱想”的线索 | 轻巧的谜题，不着急 | 拨弦底子，加三层（单簧管、大管、钟琴），每找到一条线索开一层 | 84 | 24 小节 ≈ 69 秒，4 层同长 | 是 | — | 线索层在下一小节开头淡入。选对路后切 MUS-23 |
| ★MUS-23 | 选对路，“真走运，我要是有脑子就好了” | 得意又好笑 | 稻草人动机完整奏一遍，结尾绊一下 | 92 | 6–10 秒 | 否 | — | 接 MUS-13 base＋scarecrow 两层 |
| ★MUS-24 | 稻草人问她为什么还想回灰扑扑的堪萨斯，多萝西：没有比家更好的地方（原著第 4 章） | 安静、真诚 | 单簧管独奏 R2，竖琴和弦乐托底，Road 的和声 | 66 | 30–40 秒 | 否 | **B：R2** | 进入时 MUS-13 降到 30%，对白结束后 R2 句尾悬住，再把 MUS-13 抬回来 |

### 2.6 第 3 章 · 铁皮人

| 编号 | 用途 / 触发 | 情绪 | 配器 | 速度 | 时长 | 循环 | Rainbow | 过渡 |
|---|---|---|---|---|---|---|---|---|
| ★MUS-30 | 进入森林，循着呻吟声找人 | 幽暗但美丽，光从树叶缝里漏下来 | 中音长笛、竖琴、弦乐分部长音、低音单簧管 | 64 | 16 小节 ≈ 60 秒 | 是 | — | 呻吟声是声音引导，音乐在中频要让出空间 |
| ★MUS-31 | 给铁皮人上油：下巴、手臂、腿三处。分层：`rust`（底子）＋`jaw`＋`arm`＋`leg` | 机械慢慢松开 | 底子：钢片琴发条声和木块；每上一处油加一层，最后一层是大提琴 | 72 | 16 小节 ≈ 53 秒，4 层同长 | 是 | — | 每上一处油，在下一拍淡入一层，并加一个短的“松开”音效 |
| ★MUS-32 | 铁皮人讲自己的故事（插画风旁白） | 伤感、温柔 | 独奏大提琴、钢片琴、弦乐 | 56 | 1:30–2:00 | 否 | — | 跟旁白页同步；玩家翻页快于音乐时，音乐不跟着重启 |
| ★MUS-33 | 踩到甲虫，哭到下巴生锈 | 心疼、有一点好笑 | 大提琴独奏铁皮人动机，钢片琴卡住 | 52 | 20–30 秒 | 否 | — | 再上一次油后接 MUS-13 base＋scarecrow＋tin |
| ★MUS-34 | 走出森林，远望翡翠城（结尾过场） | 充满希望 | Road 主题全体层，结尾加玻璃琴闪一下（翡翠城预告） | 88 | 40–60 秒 | 否 | —（PRD 原来考虑放 Rainbow，本方案改放 Road） | 过场结束后接旁白和 MUS-35 |
| ★MUS-35 | v1 结尾“未完待续”卡 | 一个问句 | 八音盒 R1＋R2，最后一个音停在不稳定的音上 | 60 | 15–20 秒 | 否 | **B：R2** | 结束后回到地图 MUS-91 |

### 2.7 第 4 章 · 胆小的狮子（后续版本）

| 编号 | 用途 / 触发 | 情绪 | 配器 | 速度 | 时长 | 循环 | Rainbow | 过渡 |
|---|---|---|---|---|---|---|---|---|
| MUS-40 | 狮子吼着冲出来，多萝西打他的鼻子，他哭了 | 先吓一跳，随后泄气 | 低音铜管一声（不刺耳），然后圆号小声奏狮子动机 | 自由→80 | 15–25 秒 | 否 | — | 接 MUS-13 并加 `lion` 层 |
| MUS-41 | 深谷：狮子背着大家一个个跳过去（三次） | 鼓起勇气 | 底子循环：低弦拨奏；每跳一次一个短句，圆号一次比一次高 | 84 | 底子 16 小节 ≈ 46 秒；3 个短句各 4–6 秒 | 底子是；短句否 | — | 短句按跳跃动作触发，对准落地 |
| MUS-42 | 卡利达怪兽追来 | 紧张但安全 | 低弦固定音型、定音鼓滚奏、木管快速音型，不用恐怖音色 | 112 | 32 小节 ≈ 69 秒 | 是 | — | 铁皮人砍断树桥时切 MUS-43 |
| MUS-43 | 树桥断，怪兽掉进深谷 | 脱险、松一口气 | 全体一个和弦，然后长笛下行 | — | 5–8 秒 | 否 | — | 然后静默 3 秒，只留环境声 |
| MUS-44 | 乘木筏渡河；稻草人被困在河里的杆子上；鹳把他救回来 | 流水、担心、获救 | 6/8 船歌，竖琴、弦乐；鹳出现时长笛和竖琴上行 | 72（附点四分） | 36 小节 ≈ 60 秒；救援短句 8–10 秒 | 循环是；短句否 | — | 救援短句后回到 MUS-13 全部层 |

### 2.8 第 5 章 · 罂粟花田（后续版本）

| 编号 | 用途 / 触发 | 情绪 | 配器 | 速度 | 时长 | 循环 | Rainbow | 过渡 |
|---|---|---|---|---|---|---|---|---|
| MUS-50 | 走进罂粟花田，一个个睡着 | 美得让人犯困，有一点危险 | 竖琴、颤音琴、弦乐指板上拉奏、低音长笛 | 52 | 16 小节 ≈ 74 秒 | 是 | — | 游戏按“困意”调低通和音量；不要人声合唱 |
| MUS-51 | 铁皮人救下被野猫追的田鼠女王 | 小小的、热闹 | 拨弦、短笛、木琴 | 120 | 32 小节 ≈ 64 秒 | 是 | — | 野猫追逐段落可以只是一个短句，不做单独的紧张循环 |
| MUS-52 | 成千上万只田鼠把狮子拉出花田 | 齐心协力，越来越多 | 拨弦底子，加三层（木管、弦乐、圆号） | 104 | 24 小节 ≈ 55 秒，4 层同长 | 是 | — | 拉动进度到 1/3、2/3、完成时各开一层 |
| MUS-53 | 狮子在干净的空气里醒来，远处翡翠城的绿光 | 清醒、新鲜、感激 | 双簧管 R2，弦乐长音 | 63 | 25–35 秒 | 否 | **B：R2**，句尾悬住 | 接 MUS-13 全部层 |

### 2.9 第 6 章 · 翡翠城（后续版本，Rainbow 整章静默）

| 编号 | 用途 / 触发 | 情绪 | 配器 | 速度 | 时长 | 循环 | Rainbow | 过渡 |
|---|---|---|---|---|---|---|---|---|
| MUS-60 | 城门，守门人给大家戴上锁住的绿色眼镜 | 晶莹、有点假 | 羽管键琴、玻璃琴、钟琴、弦乐泛音 | 100 | 16 小节 ≈ 38 秒 | 是 | — | 戴上眼镜那一刻，音乐一下子“变绿”：加上玻璃琴层 |
| MUS-61 | 翡翠城街道 | 热闹、华丽 | 羽管键琴、短号、木管、轻打击；翡翠城主题 | 108 | 32 小节 ≈ 71 秒 | 是 | — | 对白压低 |
| MUS-62 | 觐见奥兹，每人看到不同的样子：大脑袋（多萝西）、美丽女士（稻草人）、可怕的野兽（铁皮人）、火球（狮子） | 宏大、压迫，但空心 | 同一个奥兹主题，四种配器：`head` 管风琴＋铜管；`lady` 竖琴＋弦乐；`beast` 低铜管＋鼓；`fireball` 弦乐颤音＋钹 | 72 | 每种 30–45 秒 | 否 | — | 文件分开命名，用全名调用（见 4.4） |
| MUS-63 | 奥兹交代任务：去消灭西方女巫 | 沉重、为难 | 低弦和弦，女巫动机第一次远远出现 | 60 | 12–18 秒 | 否 | — | 接 MUS-61 或章节结尾 |

### 2.10 第 7 章 · 西方女巫（后续版本，Rainbow 整章静默）

| 编号 | 用途 / 触发 | 情绪 | 配器 | 速度 | 时长 | 循环 | Rainbow | 过渡 |
|---|---|---|---|---|---|---|---|---|
| MUS-70 | 向西走进温基人的黄色国度 | 不安，越走越远 | 低音单簧管、中提琴、轻军鼓（刷子） | 76 | 24 小节 ≈ 76 秒 | 是 | — | — |
| MUS-71 | 女巫派来狼、乌鸦、黑蜂 | 紧张但安全 | 弦乐固定音型，三层（狼：低弦；乌鸦：木管跳音；黑蜂：弦乐颤音） | 108 | 32 小节 ≈ 71 秒 | 是 | — | 每一波开对应的一层；打退后切静默 2 秒 |
| MUS-72 | 金帽子召来飞猴，把大家抓走 | 天旋地转，不残忍 | 长笛花舌、弦乐快速上下行、钹 | 120 | 30–45 秒 | 否 | — | 落到城堡后接 MUS-73 |
| MUS-73 | 在城堡里做苦工，女巫用看不见的铁棍绊倒她，偷走一只银鞋 | 孤单、委屈，托托陪着 | 极简：中提琴独奏、竖琴；女巫动机在低音里 | 56 | 16 小节 ≈ 69 秒 | 是 | —（**最想放、最该忍住的地方**） | 偷鞋时叠女巫动机短句 |
| MUS-74 | 一桶水泼过去，女巫融化 | 吃惊，而不是胜利欢呼 | 弦乐滑音下行、竖琴刮奏，最后剩一个长音 | 自由 | 15–25 秒 | 否 | — | 静默 3 秒后接 MUS-75 |
| MUS-75 | 解放温基人，修好铁皮人和稻草人 | 小小的庆祝、温暖 | Road 主题，全部伙伴层，加木琴 | 92 | 32 小节 ≈ 83 秒 | 是 | — | 回翡翠城时淡出 |

### 2.11 第 8 章 · 回家（后续版本）

| 编号 | 用途 / 触发 | 情绪 | 配器 | 速度 | 时长 | 循环 | Rainbow | 过渡 |
|---|---|---|---|---|---|---|---|---|
| MUS-80 | 托托撞倒屏风，奥兹原来是个普通老人 | 泄气、好笑、原谅 | 奥兹主题只剩玩具小哨和一把小提琴 | 72 | 短句 5 秒＋16 小节 ≈ 53 秒循环 | 循环段是 | — | — |
| MUS-81 | 奥兹给脑子、心、勇气（三个短段：`brain`、`heart`、`courage`） | 好笑又感动：其实他们早就有了 | 每段是对应伙伴动机的“完整版”：稻草人不再绊脚、铁皮人的大提琴、狮子的圆号站稳 | 各自原速 | 每段 20–30 秒 | 否 | — | 依次触发，中间回到 MUS-80 |
| MUS-82 | 热气球升空，托托去追小猫，气球没带上多萝西就飞走了 | 先是期待，然后落空 | Road 主题上行，最后断掉，剩一个长音 | 80 | 60–90 秒 | 否 | —（这不是她回家的路） | 气球飞走后静默 4 秒 |
| MUS-83 | 去南方见格琳达；格琳达说银鞋一直都能带她回家 | 安心，然后恍然大悟 | 竖琴、弦乐、钟琴。揭晓那一句时，**SFX-25 同款风铃奏 R1** | 66 | 底子 16 小节 ≈ 58 秒；揭晓短句 8–12 秒 | 底子是；短句否 | **B：R1**（和第 0 章笑声是同一个音色、同样的音高） | 揭晓短句对准格琳达那句话，然后接 MUS-84 |
| MUS-84 | 和稻草人、铁皮人、狮子告别 | 不舍 | Road 主题最后一次完整出现，三个伙伴动机依次交出旋律 | 76 | 1:20–1:40 | 否 | — | 最后伙伴层一层层退出，只剩 base |
| MUS-85 | 三次按 F 敲鞋跟，转眼回到堪萨斯，艾姆婶婶跑过来抱住她 | 回家，完整、平静、满足 | **毡音钢琴独奏 R1、R2**（全游戏第一次），中提琴、弦乐跟进，桥段全体，最后落主音 | 60→66 | 2:20–2:40 | 否 | **A**（D 大调，**唯一一次完整终止**） | 第三下敲鞋后，风声 3 秒，然后完全安静 1 拍，钢琴进。拥抱对准最后的主和弦。之后只剩 AMB-01 草原微风，接结尾旁白，再接 MUS-90 |

---

## 3. 每首曲子的英文提示词和编曲说明

### 3.0 共同说明

- **英文提示词**给 AI 音乐工具用；**编曲说明**给真人编曲用。两者说的是同一件事。
- 除了 MUS-90 演唱版，全部是纯音乐，不要人声（包括哼唱和无词合唱）。
- **A、B 级 Rainbow 曲目**的提示词写的是“在我们提供的旋律引导上编曲”。旋律引导是我们按授权自己制作的 MIDI 或钢琴小样，工具只负责配器和氛围，**不许改旋律**。只有在授权合同允许 AI 辅助制作、而且工具条款允许上传这段旋律时，才用这个方式；否则这些曲目交给真人编曲（见第 5 节）。
- **原创曲目**的提示词都带 “original melody”。生成后必须人工对照第 1.4 节第 6 条的黑名单听一遍。
- 循环曲目：生成工具往往做不出采样级别的无缝循环。按第 4.3 节的方法后期处理，不要指望工具直接交付。
- 第 0 章 MUS-01～05 的提示词沿用 AUD-001 原文，这里只写需要补充的地方。

### 3.1 主菜单与全局

**MUS-00 · 主菜单（远方版）**

编曲说明：D 大调，自由速度，约 66。像一本合着的旧书里传出来的八音盒声音：前 4 小节竖琴空五度引入，八音盒（或钢片琴）独奏完整的 AABA 副歌，第二个 A 段加竖琴分解和弦，桥段加极轻的弦乐长音，最后一个 A 段又减回八音盒。R4 不落主音，停在属和弦上延长。整体音量小、高频收着（像隔着一道墙），不要管弦乐全奏，这一份留给第 1 章推门。

```text
Gentle instrumental arrangement of the supplied licensed melody guide, for the title screen of a hand-painted storybook game. Solo music box or celesta carries the melody exactly as written in the guide, with soft harp and very faint sustained strings, D major, free tempo around 66 BPM. Distant and nostalgic, as if heard from another room. Thin, intimate texture, no full orchestra, no drums, no vocals. End on an unresolved dominant chord held for four seconds, no final tonic cadence.
```

**MUS-00_idle · 主菜单等待循环**

编曲说明：D 大调，66 BPM，16 小节。竖琴慢速分解和弦，加一层柔和弦乐长音，和声取自副歌的 A 段，但**没有任何旋律线**。每 4 小节有一个呼吸点，16 小节首尾能接上。

```text
Original ambient instrumental loop for a storybook game's title screen. Slow harp arpeggios and soft sustained strings in D major, 66 BPM, 16 bars. Calm, warm, waiting. No melody line, no percussion, no vocals. Seamless loop with no intro or ending.
```

**MUS-00_home · 通关后主菜单（v2 可选）**

编曲说明：和 MUS-85 前半段一样，毡音钢琴独奏 D 大调，可以完整终止。只有通关存档存在时才播放。

```text
Solo felt piano arrangement of the supplied licensed melody guide, D major, around 60 BPM, intimate and peaceful, like playing at home in the evening. Melody exactly as in the guide, simple warm chords, ends with a complete soft cadence on the tonic. No other instruments, no vocals.
```

**MUS-91 · 黄砖路章节地图**

编曲说明：Road 主题的八音盒版，88 BPM，D 大调，16 小节。八音盒奏 Road 旋律，竖琴拨弦伴奏。轻快、期待，和 MUS-13 同一首旋律，只是更小、更像玩具。

```text
Original cheerful instrumental loop for a storybook journey map. Music box carries a simple singable walking melody in D major pentatonic, with light plucked harp accompaniment, 88 BPM, 16 bars. Bright, small and hopeful, like a toy on a map table. Original melody that does not resemble any existing song. Seamless loop, no vocals, no drums.
```

**MUS-93 · 章节标题卡**

编曲说明：4–6 秒，竖琴从低到高刮奏，然后钟琴奏 Road 主题的前 4 个音，留一点余响。

```text
Original very short instrumental sting for turning to a new chapter in a storybook game. Rising harp glissando, then a four-note glockenspiel phrase, soft natural decay, about 5 seconds. Warm and inviting, no drums, no vocals.
```

**MUS-90 · 片尾字幕（演唱版 / 纯音乐版）**

**这是全游戏唯一可能有人声的曲子。**

编曲说明：演唱版由**一位真人歌手**演唱，不是多萝西的角色，不模仿朱迪·嘉兰或任何已有的版本，嗓音自然、朴素。原歌词，英文，可以包含主歌（如果授权允许）。伴奏用全游戏出现过的乐器：毡音钢琴、Road 吉他、单簧管、大提琴、圆号、钢片琴，每个伙伴的乐器各奏一小段。纯音乐版（`MUS-90_credits_inst`）结构一样，把人声换成单簧管和大提琴。中文版**不唱中文歌词**，除非授权明确允许翻译歌词；屏幕上显示歌词也需要单独确认（见第 5 节）。不建议用 AI 合成人声。

```text
(Instrumental version only; the vocal version is recorded with a human singer.)
Warm instrumental arrangement of the supplied licensed melody guide for the end credits of a storybook game. Felt piano opens, then clarinet and cello share the melody exactly as written in the guide, with nylon-string guitar, harp, French horn and celesta joining in turn. D major, around 72 BPM, grateful and peaceful. Complete soft ending on the tonic. No vocals.
```

### 3.2 第 0 章

**MUS-01 · 开场旁白** —— 提示词沿用 AUD-001。补充说明：调定在 D 大调（和 MUS-85 同调），**不使用八度上跳的旋律**。主菜单以后改用 MUS-00。

**MUS-02 · 扔树枝** —— 提示词沿用 AUD-001。补充说明：D 大调。每 4 小节留一个空拍，让 SFX-25 有地方出现；SFX-25 由游戏触发，音乐里不写它。

**MUS-03、MUS-04、MUS-05** —— 提示词沿用 AUD-001。MUS-04 的结尾不要出现八度上跳。

**MUS-06 · 入睡（改编成动机版）**

编曲说明：D 大调，54 BPM。循环段 12 小节（4/4）：竖琴和柔弦像摇篮一样轻轻摇摆的伴奏，簧风琴（没有就用中提琴或柔弦）非常慢地奏 R2，每次都在句尾最后一个音之前停住，回到循环开头，像一首哼了一半的歌。不要用毡音钢琴奏旋律。另外交付 `MUS-06_lullaby_tail`（12–16 秒）：R2 再出现一次，最后一个音拉长后消失，不落主音，留给黑屏和落地闷响。

```text
Quiet lullaby-like instrumental arrangement of the opening phrase of the supplied licensed melody guide, for a girl and her small dog falling asleep in a gently rocking house. Reed organ (or soft viola) plays the phrase very slowly over rocking harp and soft strings, D major, 54 BPM, 12 bars. The phrase stops just before its last note each time, like a half-remembered song. Intimate and reassuring, no felt piano melody, no vocals. Seamless loop with no final cadence.
```

尾声：

```text
Short ending for the lullaby above: the same opening phrase once more on reed organ with soft strings, the final note stretched out and fading into silence without resolving to the tonic, about 14 seconds, no vocals.
```

**SFX-25 · 颜色透出来（改为动机）**

编曲说明：两个音，D5→D6 八度上跳，玻璃风铃或钢片琴音色，第二个音带温暖的长余响。两个变体（`_a`、`_b`）音高相同，音色略有不同。第 1 章 MUS-10 和第 8 章 MUS-83 开头要用**同一个音色**，所以录这个音色时要把采样或音色设置记下来。

```text
A delicate glass wind-chime or celesta tone playing exactly two notes, D5 then D6 an octave up, the second note blooming warmly with a long soft decay, about 2 seconds. Gentle and magical, no other notes, no music bed, no vocals.
```

### 3.3 第 1 章

**MUS-10 · 推门变彩色**

编曲说明：E 大调，约 70 BPM，有呼吸感。结构：门打开前 1 拍完全安静 → SFX-25 同款风铃奏 R1，高音那一刻（对准饱和度恢复）弦乐全体以 E 大调和弦进入，竖琴刮奏，钟琴闪一下 → 第一个 A 段由长笛或单簧管主奏，木管和弦乐和声 → 第二个 A 段加圆号对位，更宽 → 桥段由大提琴和圆号交接，弦乐渐强到全曲最高点 → 最后一个 A 段回到木管，R4 在最后一个和弦**转成阻碍终止（VI 级）**，延长后淡下去，像推开门看到的世界还没看完。不要打击乐，不要电影式铜管齐奏，要“明亮的绘本”，不是“好莱坞史诗”。交付时附乐句边界时间表（每个 A、B 段开始的秒数）。

```text
Orchestral arrangement of the supplied licensed melody guide, for the moment a door opens and a gray world bursts into full color in a hand-painted storybook game. Begins with one beat of silence, then a glass wind-chime plays the first two notes; on the high note full warm strings, harp glissando and glockenspiel bloom in. Flute and clarinet carry the melody exactly as written in the guide, French horn and cello take the bridge, strings swell to the climax, then winds return. E major, about 70 BPM with gentle rubato, 2 minutes. Luminous, wondrous, tender, not epic. No drums, no brass fanfare, no vocals. End on a deceptive cadence that fades out, not on the tonic.
```

**MUS-10_tail · 跳过过场时的收尾**

编曲说明：6–8 秒，E 大调，弦乐和竖琴的一个和弦，钟琴轻点一下，自然衰减。没有旋律。

```text
Very short orchestral tail in E major: one sustained warm string and harp chord with a single soft glockenspiel touch, natural decay, about 7 seconds. No melody, no drums, no vocals.
```

**MUS-11 · 芒奇金村**

编曲说明：G 大调，96 BPM，32 小节。芒奇金人胆小又热情：木笛（或竖笛）主奏一段简单的原创曲调，钟琴和拨弦弦乐伴奏，手风琴或簧风琴偶尔垫和弦，轻铃鼓。每 8 小节有一处“探头探脑”的停顿（两拍休止）。蓝色村庄，圆顶小屋、溪流、花田。必须对照黑名单，不能像电影里芒奇金人的任何一首歌。

```text
Original playful instrumental loop for a village of small shy friendly people in a blue flower-filled countryside, storybook game. Wooden recorder melody, glockenspiel, pizzicato strings, soft accordion chords and a light tambourine, G major, 96 BPM, 32 bars. Curious and gentle with little hesitant pauses. Original melody that does not resemble any existing song. Seamless loop, no vocals.
```

**MUS-12 · 北方好女巫**

编曲说明：D 大调，60 BPM，45–60 秒，不循环。竖琴分解和弦、弦乐泛音，像一团温柔的光。女巫说到“回家”时，钢片琴奏 R2，句尾最后一个音不出现，竖琴接一个悬着的和弦。前后都是原创的光效氛围。

```text
Gentle magical instrumental cue for a kind good witch who appears as a soft glow and kisses a child on the forehead, storybook game. Harp arpeggios, string harmonics and shimmering celesta, D major, 60 BPM, about 50 seconds. In the middle, celesta plays the opening phrase of the supplied licensed melody guide once, stopping before its last note over a suspended harp chord. Protective, mysterious, tender. No vocals, no drums.
```

**MUS-13 · 黄砖路（Road 主题，分层）**

编曲说明：D 大调，88 BPM，32 小节，四层长度完全一样，必须同时开始导出。`base`：尼龙弦吉他分解和弦、竖琴、轻弦乐、木块打出脚步感，Road 旋律由吉他和竖琴共奏，简单到可以哼，大调五声音阶，不用八度上跳开头。`scarecrow`：大管和单簧管的对位，切分、松垮。`tin`：钢片琴的发条伴奏加大提琴的抒情长线。`lion`：圆号的长音和对位。每一层单独听也成立，四层一起听不浑浊（中低频留给大提琴和圆号，高频留给钢片琴）。不能像电影里出发去见巫师的那首歌。

```text
Original sunny walking-song instrumental loop for friends traveling a yellow brick road, storybook game. Nylon-string guitar and harp share a simple, singable D major pentatonic melody over light strings and soft woodblock footsteps, 88 BPM, 32 bars. Carefree, warm, companionable. Original melody that does not resemble any existing song. Seamless loop, no vocals.
```

叠层（同一速度、同一调、同样 32 小节）：

```text
Scarecrow layer: bassoon and clarinet countermelody, loose syncopated and a little clumsy, D major, 88 BPM, 32 bars, designed to layer over the walking-song loop above. No other instruments.
Tin layer: ticking celesta clockwork figure plus a lyrical solo cello line, D major, 88 BPM, 32 bars, designed to layer over the walking-song loop above. No other instruments.
Lion layer: warm French horn sustained notes and gentle countermelody, D major, 88 BPM, 32 bars, designed to layer over the walking-song loop above. No other instruments.
```

### 3.4 第 2 章

**MUS-20 · 玉米地**

编曲说明：G 大调，100 BPM，32 小节。阳光下的玉米地，乌鸦在偷吃：拨弦弦乐、木管跳音（单簧管、双簧管），短笛偶尔模仿乌鸦“啄一下”，轻小军鼓刷子。调皮，不吵。

```text
Original mischievous instrumental loop for a sunny cornfield with crows pecking at the corn, storybook game. Pizzicato strings, staccato clarinet and oboe, little piccolo pecks and soft brushed snare, G major, 100 BPM, 32 bars. Playful and bright, never loud. Original melody that does not resemble any existing song. Seamless loop, no vocals.
```

**MUS-21 · 放下稻草人**

编曲说明：先是 4–6 秒的短句：大管从高往下“软软地落地”，单簧管笑一声。然后 16 小节循环：稻草人动机第一次完整出现，C 大调，92 BPM，大管主奏，单簧管和拨弦伴奏，乐句结尾故意“绊一下”（多一拍或少一拍的感觉，但循环本身拍子要整齐）。不能像电影里稻草人的歌。

```text
Original comic-tender instrumental loop for a friendly floppy scarecrow who was just taken down from his pole, storybook game. Bassoon carries a loose, wobbly, good-natured melody with clarinet and pizzicato strings, C major, 92 BPM, 16 bars, phrases that seem to trip at the end. Optimistic and humble. Original melody that does not resemble any existing song. Seamless loop, no vocals.
```

短句：

```text
Original 5-second comic sting: bassoon slides softly downward like a straw figure landing on the ground, then a short clarinet chuckle, C major. No vocals.
```

**MUS-22 · 岔路口**

编曲说明：F 大调，84 BPM，24 小节，四层同长。底子：拨弦弦乐和竖琴，轻巧、不着急。三层线索：单簧管、大管、钟琴，每层是稻草人动机的一个碎片。全开时像稻草人终于把一句完整的话说出来。

```text
Original light puzzle instrumental loop for choosing the right path at a crossroads, storybook game. Pizzicato strings and harp, F major, 84 BPM, 24 bars, curious and unhurried, leaving room for added layers. Original melody, seamless loop, no vocals.
```

叠层：

```text
Three separate 24-bar layers for the loop above, each F major 84 BPM: (1) solo clarinet fragment of a wobbly scarecrow motif; (2) solo bassoon answer; (3) glockenspiel sparkle completing the phrase. Each layer alone, no other instruments.
```

**MUS-23 · 选对路**

编曲说明：6–10 秒，C 大调，稻草人动机完整奏一遍，最后一个音故意多绊一下，然后一个小小的弦乐和弦。

```text
Original 8-second comic triumphant sting: bassoon plays a wobbly scarecrow motif once through and stumbles on the last note, then a small bright string chord, C major. No vocals.
```

**MUS-24 · 没有比家更好的地方**

编曲说明：D 大调，66 BPM，30–40 秒。MUS-13 退到 30% 音量当背景。单簧管独奏 R2，竖琴和轻弦乐托底，和声用 Road 主题的和弦，让两个主题第一次挨在一起。R2 句尾悬住，不落下来。

```text
Quiet instrumental cue for a girl explaining to her friend that no place is better than home, however gray it is, storybook game. Solo clarinet plays the opening phrase of the supplied licensed melody guide once, gently, over soft harp and light strings, D major, 66 BPM, about 35 seconds, ending suspended without resolving. Sincere and tender. No vocals, no drums.
```

### 3.5 第 3 章

**MUS-30 · 森林**

编曲说明：A 小调转 C 大调色彩，64 BPM，16 小节。幽暗但美丽：中音长笛主奏，竖琴点缀，弦乐分部长音，低音单簧管在底下。中频（约 300 Hz–2 kHz）要空出来，让铁皮人的呻吟声当声音引导。

```text
Original mysterious but beautiful instrumental loop for a dim forest with sunbeams through the leaves, storybook game. Alto flute melody, harp touches, divided sustained strings and low bass clarinet, A minor with gentle major colors, 64 BPM, 16 bars. Calm, curious, a little lonely, never scary. Leave space in the midrange. Original melody, seamless loop, no vocals.
```

**MUS-31 · 上油（分层）**

编曲说明：F 大调，72 BPM，16 小节，四层同长。`rust`：钢片琴卡住的发条音型、木块，好像机器坏了。`jaw`：单簧管，开始能“说话”。`arm`：拨弦弦乐，动起来。`leg`：独奏大提琴，铁皮人动机的抒情旋律，最后的样子。

```text
Original instrumental loop for a rusted tin man slowly being oiled back to life, storybook game. A stiff ticking celesta clockwork figure and woodblock, F major, 72 BPM, 16 bars, mechanical and stuck but gentle. Original melody, seamless loop, no vocals.
```

叠层：

```text
Three separate 16-bar layers for the loop above, each F major 72 BPM: (1) clarinet line that begins to move freely; (2) pizzicato strings that start walking; (3) lyrical solo cello melody full of feeling. Each layer alone, no other instruments.
```

**MUS-32 · 铁皮人的故事**

编曲说明：D 小调，56 BPM，1:30–2:00。他原来是芒奇金樵夫，爱上一个姑娘，被女巫施法，一点点换成铁皮，失去了心。独奏大提琴奏铁皮人动机的完整版本，钢片琴的发条声随着故事越来越多、越来越冷，最后只剩钢片琴和一个大提琴长音。悲伤但温柔，不哭天抢地。

```text
Original sad, tender instrumental piece for a woodsman telling how he was slowly turned to tin and lost his heart, storybook game. Solo cello melody with soft strings; a ticking celesta figure gradually takes over as the story turns colder, ending with only celesta and one long cello note. D minor, 56 BPM, about 1 minute 45 seconds. Melancholy, gentle, not melodramatic. Original melody, no vocals.
```

**MUS-33 · 为甲虫哭到生锈**

编曲说明：D 小调，52 BPM，20–30 秒。大提琴独奏铁皮人动机的一句，钢片琴在最后两拍“卡住”（重复同一个音，渐慢）。心疼，带一点好笑。

```text
Original short instrumental cue for a tin man crying over a beetle until his jaw rusts again, storybook game. Solo cello sings one tender phrase, then a celesta figure gets stuck repeating one note and slows to a stop. D minor, 52 BPM, about 25 seconds. Sad and slightly funny. No vocals.
```

**MUS-34 · 远望翡翠城**

编曲说明：D 大调，88 BPM，40–60 秒。Road 主题的全体版（base＋scarecrow＋tin），渐强到一个宽的和弦，最后玻璃琴闪一个明亮的高音，像远处地平线上的绿光。不用 Rainbow。

```text
Original hopeful orchestral cue for three friends and a little dog stepping out of a forest and seeing a glowing green city far away, storybook game. Guitar, harp, strings, bassoon, cello and celesta play a warm walking melody that broadens into a wide chord, then a single glass harmonica shimmer. D major, 88 BPM, about 50 seconds. Original melody that does not resemble any existing song. No vocals, no drums.
```

**MUS-35 · 未完待续**

编曲说明：D 大调，60 BPM，15–20 秒。八音盒奏 R1、R2，最后一个音停在不稳定的音上，余响慢慢消失，像一个问题。

```text
Short music-box arrangement of the opening phrase of the supplied licensed melody guide, for a "to be continued" card at the end of a storybook game chapter. D major, 60 BPM, about 18 seconds. The phrase stops on an unresolved note and slowly fades, like an open question. No other instruments, no vocals.
```

### 3.6 第 4 章

**MUS-40 · 狮子登场**

编曲说明：低音长号或大号吼一声（不刺耳、不吓人），定音鼓一下，然后一个休止（多萝西打他鼻子），圆号小声地、往后缩地奏出狮子动机，降 B 大调，转 80 BPM。

```text
Original instrumental cue: one big but not frightening low brass roar with a timpani hit, a sudden pause, then a timid French horn plays a shy, wobbly motif, B-flat major, settling to 80 BPM, about 20 seconds. Comic and endearing for a cowardly lion in a storybook game. Original melody that does not resemble any existing song. No vocals.
```

**MUS-41 · 跳过深谷**

编曲说明：降 B 大调，84 BPM。底子 16 小节：低弦拨奏、竖琴，紧张地等着。三个短句（`jump_1`、`jump_2`、`jump_3`）：圆号的狮子动机，一次比一次高、一次比一次站得稳，第三次加弦乐全体。

```text
Original suspenseful but gentle instrumental loop for standing at the edge of a deep gorge, storybook game. Low pizzicato strings and harp, B-flat major, 84 BPM, 16 bars, holding breath. Original melody, seamless loop, no vocals.
```

短句：

```text
Three original 5-second French horn stings for a lion leaping across a gorge, B-flat major: the same brave motif each time, first modest, second higher, third highest with full strings. No vocals.
```

**MUS-42 · 卡利达怪兽**

编曲说明：D 小调，112 BPM，32 小节。低弦固定音型，定音鼓滚奏，木管快速音型，弦乐跳弓。紧张、在跑，但玩家永远不会输：不要恐怖音色、不要尖锐的高音。

```text
Original chase instrumental loop for a storybook game where friends run from tiger-headed beasts, but no one can be hurt. Driving low string ostinato, timpani rolls, fast woodwind runs and spiccato strings, D minor, 112 BPM, 32 bars. Exciting and urgent, not scary, no horror sounds, no harsh brass. Original melody, seamless loop, no vocals.
```

**MUS-43 · 树桥断**

```text
Original 6-second orchestral sting: one full sustained chord as a log bridge falls into a gorge, then a relieved descending flute line, D major. No vocals.
```

编曲说明：全体一个 D 大调和弦，接长笛下行，然后安静。

**MUS-44 · 渡河**

编曲说明：F 大调，6/8，附点四分 = 72，36 小节（约 60 秒）。竖琴和弦乐的船歌，水流感。稻草人被困在杆子上时加中提琴的担心；鹳出现时另外一个 8–10 秒短句：长笛和竖琴上行，轻盈地飞起。

```text
Original gentle barcarolle instrumental loop for friends drifting across a river on a raft, storybook game. Harp and flowing strings in 6/8, F major, about 72 dotted-quarter beats per minute, 36 bars. Calm water with a hint of worry. Original melody, seamless loop, no vocals.
```

短句：

```text
Original 9-second sting: flute and harp rise lightly as a stork flies in and lifts a scarecrow from the river, F major, joyful and graceful. No vocals.
```

### 3.7 第 5 章

**MUS-50 · 罂粟花田**

编曲说明：降 D 大调，52 BPM，16 小节。美得让人犯困：竖琴、颤音琴（慢颤音）、弦乐在指板上拉、低音长笛。和声长、没有方向感。不要人声合唱。

```text
Original dreamy instrumental loop for a vast field of scarlet poppies whose scent makes everyone fall asleep, storybook game. Harp, slow-vibrato vibraphone, sul tasto strings and alto flute, D-flat major, 52 BPM, 16 bars. Beautiful, drowsy, faintly dangerous. No vocals or choir. Original melody, seamless loop.
```

**MUS-51 · 田鼠女王**

编曲说明：C 大调，120 BPM，32 小节。小小的、热闹：拨弦、短笛、木琴。追她的野猫用一个 3–4 秒的低音单簧管短句表示就够了。

```text
Original tiny, bustling instrumental loop for a queen of the field mice and her many subjects, storybook game. Pizzicato strings, piccolo and xylophone, C major, 120 BPM, 32 bars. Small, quick and cheerful. Original melody, seamless loop, no vocals.
```

**MUS-52 · 把狮子拉出花田**

编曲说明：C 大调，104 BPM，24 小节，四层同长。底子：拨弦、轻鼓。三层：木管、弦乐、圆号，越拉越齐心。

```text
Original teamwork instrumental loop for thousands of mice pulling a sleeping lion on a cart, storybook game. Pizzicato strings and light drum, C major, 104 BPM, 24 bars, steady and determined. Original melody, seamless loop, no vocals.
```

叠层：

```text
Three separate 24-bar layers for the loop above, each C major 104 BPM: (1) woodwinds; (2) full strings; (3) French horns, each adding more effort and joy. Each layer alone.
```

**MUS-53 · 醒来**

编曲说明：D 大调，63 BPM，25–35 秒。弦乐长音像新鲜空气，双簧管奏 R2，句尾悬住。

```text
Instrumental cue for friends waking in clean fresh air after a poppy field, a distant green glow on the horizon, storybook game. Sustained strings like a deep breath, then oboe plays the opening phrase of the supplied licensed melody guide once, ending suspended. D major, 63 BPM, about 30 seconds. Clear, grateful, fresh. No vocals.
```

### 3.8 第 6 章

**MUS-60 · 城门与绿色眼镜**

编曲说明：A 大调，100 BPM，16 小节。羽管键琴、钟琴、弦乐泛音，晶莹，有一点假。另外交付 `MUS-60_gate_glass` 一层：玻璃琴，戴上眼镜时淡入。

```text
Original glittering instrumental loop for the gates of a city where everyone must wear green spectacles, storybook game. Harpsichord, glockenspiel and string harmonics, A major, 100 BPM, 16 bars. Dazzling and a little artificial. Original melody that does not resemble any existing song. Seamless loop, no vocals.
```

叠层：

```text
Separate 16-bar glass harmonica layer for the loop above, A major, 100 BPM, shimmering and cool. No other instruments.
```

**MUS-61 · 翡翠城街道**

编曲说明：A 大调，108 BPM，32 小节。翡翠城主题：羽管键琴、短号、木管、轻打击。华丽、热闹，带一点“排场”。必须对照黑名单，不能像电影里翡翠城那首歌。

```text
Original bustling, grand instrumental loop for the streets of a dazzling green city, storybook game. Harpsichord, cornet, woodwinds and light percussion, A major, 108 BPM, 32 bars. Festive and showy, slightly too perfect. Original melody that does not resemble any existing song. Seamless loop, no vocals.
```

**MUS-62 · 觐见奥兹（四种样子）**

编曲说明：同一个奥兹主题（原创，降 E 大调，72 BPM），每种 30–45 秒，四种配器，每种里面都藏一支几乎听不见的玩具小哨（MUS-80 揭穿时用）。`head`：管风琴、铜管，庄严压迫。`lady`：竖琴、弦乐，美丽但冷。`beast`：低铜管、大鼓，吓人但不恐怖。`fireball`：弦乐颤音、钹，炽热。

```text
Original imposing instrumental cue for meeting a great and terrible wizard, storybook game, E-flat major, 72 BPM, about 40 seconds. Version A: pipe organ and brass, solemn giant head. Version B: harp and strings, beautiful and cold lady. Version C: low brass and bass drum, fearsome beast but not horror. Version D: string tremolo and cymbals, blazing ball of fire. All versions share one original theme and include a barely audible toy whistle. Original melody that does not resemble any existing song. No vocals.
```

**MUS-63 · 去消灭西方女巫**

```text
Original 15-second somber instrumental sting: low string chords and a distant, creeping bass clarinet motif, D minor, for being given an impossible task in a storybook game. No vocals.
```

编曲说明：低弦和弦，远处低音单簧管第一次出现女巫动机（全音阶下行），D 小调。

### 3.9 第 7 章

**MUS-70 · 温基国度**

编曲说明：E 小调，76 BPM，24 小节。黄色的田野，越走越远：低音单簧管、中提琴、刷子军鼓。

```text
Original uneasy instrumental loop for walking west into a yellow land far from friends, storybook game. Bass clarinet, viola and brushed snare, E minor, 76 BPM, 24 bars. Lonely and watchful, not scary. Original melody, seamless loop, no vocals.
```

**MUS-71 · 女巫的爪牙（分层）**

编曲说明：E 小调，108 BPM，32 小节，四层同长。底子：弦乐固定音型。`wolves` 低弦，`crows` 木管跳音，`bees` 弦乐颤音。每波来袭开对应的一层。

```text
Original tense instrumental loop for a wicked witch sending wolves, crows and bees against friends who stay safe, storybook game. String ostinato, E minor, 108 BPM, 32 bars, urgent but not frightening. Original melody that does not resemble any existing film score. Seamless loop, no vocals.
```

叠层：

```text
Three separate 32-bar layers for the loop above, each E minor 108 BPM: (1) growling low strings for wolves; (2) staccato woodwinds for crows; (3) buzzing string tremolo for bees. Each layer alone.
```

**MUS-72 · 飞猴**

```text
Original whirling instrumental cue for winged monkeys sweeping friends into the sky, storybook game. Flutter-tongue flutes, fast rising and falling strings and cymbal swells, E minor, 120 BPM, about 40 seconds. Dizzying and dramatic but not cruel. Original melody that does not resemble any existing film score. No vocals.
```

编曲说明：长笛花舌、弦乐快速上下行、钹的渐强。天旋地转，不残忍。

**MUS-73 · 城堡苦工**

编曲说明：B 小调，56 BPM，16 小节。极简：中提琴独奏，竖琴偶尔一个音，女巫动机在低音里若隐若现。孤单，托托陪着她。**这里不能放 Rainbow**。偷鞋时另有一个 4–6 秒短句：低音大管的女巫动机加看不见的铁棍“绊一下”的弦乐拍击弓杆。

```text
Original sparse, lonely instrumental loop for a girl forced to work in a witch's castle with only her small dog for comfort, storybook game. Solo viola, occasional harp notes and a faint low bass clarinet motif, B minor, 56 BPM, 16 bars. Sad but gentle. Original melody, seamless loop, no vocals.
```

**MUS-74 · 女巫融化**

```text
Original 20-second instrumental cue for a witch suddenly melting after a bucket of water is thrown, storybook game. String glissandi sliding downward, a harp sweep, then one long fading note. Surprised and strange, not triumphant, not horror. No vocals.
```

编曲说明：弦乐滑音下行、竖琴刮奏，最后剩一个长音。吃惊，不是欢呼。

**MUS-75 · 解放温基人**

编曲说明：D 大调，92 BPM，32 小节。Road 主题的庆祝版，所有伙伴层，加木琴。小小的庆祝，不铺张。

```text
Original warm celebratory instrumental loop for freed villagers and reunited friends, storybook game. Guitar, harp, strings, bassoon, cello, French horn and xylophone share a simple walking melody, D major, 92 BPM, 32 bars. Joyful and modest. Original melody that does not resemble any existing song. Seamless loop, no vocals.
```

### 3.10 第 8 章

**MUS-80 · 揭穿奥兹**

编曲说明：降 E 大调，72 BPM。先是 5 秒短句：MUS-62 的宏大和弦突然断掉，只剩玩具小哨吹奥兹主题。然后 16 小节循环：玩具小哨和一把小提琴，像一个普通的老人。

```text
Original gentle comic instrumental loop for a great wizard revealed as an ordinary old man, storybook game. Toy tin whistle and a single violin play a small, humble version of a grand theme, E-flat major, 72 BPM, 16 bars. Deflated, funny, forgiving. Original melody, seamless loop, no vocals.
```

**MUS-81 · 脑子、心、勇气**

编曲说明：三段各 20–30 秒，用伙伴动机的“完整版”：`brain`——稻草人动机不再绊脚，大管和单簧管二重奏；`heart`——铁皮人动机，大提琴和弦乐，钢片琴不再卡；`courage`——狮子动机，圆号站稳，弦乐全体。好笑又感动：礼物是假的，但他们早就有了。

```text
Three original 25-second instrumental cues for a storybook game where three friends receive gifts they already had: (1) a wobbly bassoon motif finally walks straight, bassoon and clarinet duet, C major; (2) a tender cello motif with strings, the ticking celesta now flowing freely, F major; (3) a brave French horn motif standing tall with full strings, B-flat major. Warm, funny, moving. Original melodies, no vocals.
```

**MUS-82 · 热气球**

编曲说明：D 大调，80 BPM，60–90 秒。Road 主题上行，越来越期待；托托去追小猫，多萝西去追托托，气球飞走——旋律在最高点断掉，只剩一个弦乐长音。不用 Rainbow。

```text
Original instrumental cue for a hot-air balloon rising and floating away without the girl, storybook game. A hopeful walking melody climbs higher with harp and strings, then breaks off at its peak, leaving one long string note. D major, 80 BPM, about 75 seconds. Hope, then sudden loss. Original melody, no vocals.
```

**MUS-83 · 格琳达**

编曲说明：D 大调，66 BPM。底子 16 小节：竖琴、弦乐、钟琴，和北方好女巫同一配器家族，安心。揭晓短句（8–12 秒）：格琳达说出银鞋一直都能带她回家，**SFX-25 同款风铃奏 R1（D5→D6）**，玩家会想起第 0 章的笑声，弦乐接一个悬着的和弦。

```text
Original serene instrumental loop for a kind good witch of the south in her castle, storybook game. Harp, warm strings and glockenspiel, D major, 66 BPM, 16 bars. Safe, wise and gentle. Original melody, seamless loop, no vocals.
```

揭晓短句：

```text
10-second instrumental sting: the same glass wind-chime tone plays two notes, D5 then D6, followed by a soft suspended string chord that does not resolve. Realization and wonder. No vocals.
```

**MUS-84 · 告别**

编曲说明：D 大调，76 BPM，1:20–1:40。Road 主题最后一次完整出现，三个伙伴的乐器（大管、大提琴、圆号）依次接过旋律，再一层层退出，最后只剩吉他。不舍，但不催泪。

```text
Original bittersweet instrumental farewell for a girl saying goodbye to her three friends, storybook game. A gentle walking melody passes from bassoon to cello to French horn over guitar and strings, then each instrument drops out until only guitar remains. D major, 76 BPM, about 90 seconds. Grateful, tender, restrained. Original melody, no vocals.
```

**MUS-85 · 回家**

编曲说明：D 大调，60 渐快到 66。结构：第三下敲鞋后的风声由音效负责 → 完全安静 1 拍 → **毡音钢琴独奏 R1、R2**（就是 MUS-01 开场那台钢琴，全游戏第一次弹这段旋律），没有伴奏，很慢 → 第二个 A 段中提琴进来，奏低声部长线 → 桥段弦乐、单簧管、圆号进入，最宽 → 最后一个 A 段回到钢琴，弦乐托着，R4 **完整终止落到 D 大调主和弦**（全游戏唯一一次），对准艾姆婶婶拥抱。主和弦延长后自然衰减，接草原微风。朴素、完整、满足，不要大管弦乐高潮，要像回到自己的厨房。

```text
Arrangement of the supplied licensed melody guide for a girl finally coming home to her aunt on a plain gray prairie farm, storybook game. Solo felt piano alone plays the melody exactly as written in the guide, slow and simple; viola joins on the second phrase; strings, clarinet and French horn bloom in for the bridge; the piano returns for the last phrase with strings beneath. D major, 60 rising to 66 BPM, about 2 minutes 30 seconds. Quiet, whole, deeply content, like arriving in your own kitchen. Ends with a full, soft final cadence on the tonic chord that rings out naturally. No drums, no vocals.
```

---

## 4. Unity WebGL 交付规格

### 4.1 格式

| 项 | 要求 |
|---|---|
| 母带（存档） | WAV，48 kHz，24-bit，立体声。存 `SourceArt/audio/music/`，文件名带版本：`MUS-10_door_v1.wav`。永远不覆盖。 |
| 进 Unity 的文件 | **Ogg Vorbis**，44.1 kHz，立体声，**质量 q8（约 256 kbps）**。放进 Unity 的文件码率要高，因为 Unity 导入时还会按下面的设置重新压一次，源文件压得太狠就是两次损失。 |
| Unity 导入设置 | Compression Format = Vorbis；Sample Rate = Override 44100；Load Type = Compressed In Memory；Load In Background = 开；Force To Mono = 关。质量：循环和底子 0.55（和现在 `AudioArt.Import` 一致），A 级曲目（MUS-00、10、85、90）0.7。 |
| 声道 | 全部立体声；音乐 AudioSource 的 spatialBlend = 0（`AudioDirector` 已经这样设）。 |

需要在 WebGL 构建里验证的两件事（Claude 接入时做）：
1. **WebGL 平台实际用什么编码**。Unity 在 WebGL 上可能按平台设置重新编码，要在 WebGL 的 platform override 里确认，并在构建报告里看实际大小。
2. **内存**。浏览器用 Web Audio 播放时，通常把整段音频解码成未压缩的数据放在内存里。按 44.1 kHz 立体声估算，**每分钟大约 21 MB**。所以**同一时刻留在内存里的音乐控制在约 4 分钟以内**（约 85 MB，分层曲目按各层总长计算）：单次曲目播完就卸载，下一首在需要前再加载；每章的音乐跟着该章的 Addressables 包走，离开时全部卸载。实际数字以构建里的内存分析为准。

### 4.2 响度

用 EBU R128 测量（`ffmpeg -i file -af ebur128 -f null -`）。

| 类别 | 整体响度目标 | 真峰值 |
|---|---|---|
| 循环底子、叠层（全部层一起测） | −20 LUFS ±1 | ≤ −1.5 dBTP |
| A 级曲目（MUS-00、10、85、90） | −16 LUFS ±1 | ≤ −1.5 dBTP |
| B 级曲目、短句（stinger） | 短时响度最大值不超过 −14 LUFS | ≤ −1.5 dBTP |
| MUS-00_idle、MUS-91 | −22 LUFS ±1 | ≤ −1.5 dBTP |

- 真峰值留 −1.5 而不是 −1，是因为 Vorbis 重新编码会让峰值变高一点。
- **叠层曲目**：每一层单独导出时不要各自标准化，要保持在“全部层一起播放”时的相对音量，再整体测量。
- 动态：底子曲目的响度范围（LRA）控制在 6 LU 以内，A 级曲目可以到 10 LU。
- 最终游戏里的平衡由 `AudioDirector` 的音乐音量和玩家设置决定，文件只要满足上表就行。

### 4.3 循环点

**Unity 不读 Ogg 文件里的 LOOPSTART/LOOPLENGTH 标签**，`AudioSource.loop` 会从文件第一个采样循环到最后一个采样。所以：

1. **循环文件只包含循环体**，长度是整数小节，并且精确到采样：采样数 = 小节数 × 每小节拍数 × 60 ÷ BPM × 44100，四舍五入到整数。例如 88 BPM、4/4、32 小节 = 87.2727 秒 = 3,848,727 个采样。
2. **尾音回绕**：导出时多渲染 1–2 小节，把超出循环终点的混响尾巴叠加到循环开头，再切掉。这样循环接缝处不会突然没有混响。
3. 循环文件不加淡入淡出，不带结束和弦，首尾不能有静音。
4. 需要前奏的曲目，前奏单独一个文件（`_intro`），由 Claude 用 `AudioSource.PlayScheduled` 无缝接进循环。如果 WebGL 上的精度不够，就把前奏去掉，直接从循环开始。
5. **分层曲目**：所有层的采样数完全一样，从同一个起点导出（和现在的 `MUS-03_wind_bed` / `MUS-03_wind_pulse` 一样）。
6. **非循环曲目**：开头最多留 20 毫秒，结尾保留完整的自然衰减，到 −60 dB 以下再截。
7. **乐句边界时间表**：MUS-00、MUS-10、MUS-85 和所有分层曲目，交付一个同名的 `.json` 文件（例如 `MUS-10_door_markers.json`），列出每个乐段或小节的起始秒数，比如 `{"A1": 1.2, "A2": 28.6, "B": 56.0, "A3": 83.4}`。游戏用它把淡出或切换对准乐句。
8. 验收：在 Unity 里连续循环至少 3 遍，听接缝；然后在 **WebGL 构建的浏览器里**再听一遍（编码器的填充有时只在网页上造成小空隙）。

### 4.4 命名和目录

沿用 `Assets/_Project/Audio/Ch0/` 的规矩：`编号_英文小写短名.ogg`，Assets 里的文件**不带版本号**（版本留在 `SourceArt` 的母带上）。

| 内容 | 目录 | 例子 |
|---|---|---|
| 主菜单、地图、标题卡、片尾 | `Assets/_Project/Audio/Menu/` | `MUS-00_title.ogg`、`MUS-00_title_idle.ogg`、`MUS-91_map.ogg`、`MUS-93_chapter_card.ogg`、`MUS-90_credits_vocal.ogg`、`MUS-90_credits_inst.ogg` |
| 第 0 章 | `Assets/_Project/Audio/Ch0/`（已有） | `MUS-06_lullaby.ogg`（改编版替换占位）、`MUS-06_lullaby_tail.ogg`、`SFX-25_color_bloom_a.ogg` |
| 第 N 章 | `Assets/_Project/Audio/ChN/` | `MUS-10_door.ogg`、`MUS-10_door_tail.ogg`、`MUS-13_road_base.ogg`、`MUS-13_road_scarecrow.ogg`、`MUS-13_road_tin.ogg`、`MUS-13_road_lion.ogg`、`MUS-62_oz_head.ogg`、`MUS-81_gift_heart.ogg` |
| 乐句边界 | 和音频同目录 | `MUS-10_door_markers.json` |

规则：
- 短名只用小写英文和下划线。
- **`_a`、`_b`、`_c` 只用于“随机挑一个”的变体**（SFX-25 的两个音色就是这种）。`AudioDirector.Find` 会在名字前缀相同的文件里随机挑一个，所以**不同用途的文件一律用不同的英文短名**，并且代码里用全名调用（`MUS-62_oz_head`，而不是 `MUS-62`）。
- Road 主题在多章复用：文件只放一份在 `Ch1/`（或者以后移到共享目录 `Shared/`），其他章引用它，不复制。

接入时需要改的代码（以后单独做，不在本方案范围）：`AudioArt.Folder` 现在只扫 `Ch0/`，要扩展到 `Menu/`、`ChN/`；`MenuBuilder` 的主菜单音乐从 `MUS-01` 换成 `MUS-00_title`，播完一遍转 `MUS-00_title_idle`；`AudioDirector` 加分层淡入和按乐句边界切换。

### 4.5 每首曲子的验收清单

- [ ] 母带 WAV 和 Ogg 都在，文件名对。
- [ ] 响度和真峰值达标（4.2）。
- [ ] 循环曲目在 Unity 和 WebGL 构建里各连续听 3 遍，无接缝（4.3）。
- [ ] 原创曲目：两个人对照第 1.4 节第 6 条黑名单听过，不像电影的任何歌曲或配乐。
- [ ] Rainbow 曲目：旋律和授权的谱子一致（没有被工具“改写”）；终止式符合第 1.2 节（回家之前不落主音）。
- [ ] 没有意外的人声、口播、水印音。
- [ ] 在 `docs/licenses/music.md` 登记：曲名、来源（编曲人、工具、提示词、日期）、授权类型、用在哪里。

### 4.6 制作优先级

1. **P0（序章做完需要）**：MUS-06 改编版＋尾声、SFX-25 改编版、MUS-00、MUS-00_idle。
2. **P1（第 1 章）**：MUS-10、MUS-10_tail、MUS-11、MUS-12、MUS-13（四层）、MUS-91、MUS-93。
3. **P2（第 2、3 章，v1 收尾）**：MUS-20～24、MUS-30～35。
4. **P3（后续版本）**：第 4～8 章、MUS-90、MUS-00_home。

---

## 5. 授权清单（给 Jerry）

> 我不是律师，下面是要拿着合同逐条核对的问题，最终以合同原文为准。合同和往来邮件存进 `docs/licenses/`。

### 5.1 词曲授权（你已经拿到的，来自 Sony）

词曲授权（同步授权）管的是**这首歌本身**：旋律和歌词。请对照合同确认下面每一条，有不清楚的就问授权方：

- [ ] **用途**：明确包括**电子游戏或互动作品**，不只是影视。
- [ ] **改编权**：允许我们重新编曲、改变配器、改调、改速度、**只用片段**（R1、R2 这种短动机）、**拆成分层和循环**、**把同一段改编放在多个场景**。很多同步授权有“不得改变作品基本特征”的条款，要确认我们的用法不违反它。
- [ ] **使用次数和时长**：有的合同按“使用次数”或“总时长”计费。本方案 A 级 3 次加片尾，B 级 7 次，要确认是否在范围内。
- [ ] **歌词**：MUS-90 演唱版要唱歌词；**屏幕上显示歌词**通常要单独的歌词使用许可；**翻译成中文**（唱或显示）通常要授权方另外批准。
- [ ] **AI 辅助制作**：能不能把旋律输入 AI 音乐工具。合同没写就问；没得到书面许可，Rainbow 曲目一律真人编曲。
- [ ] **发行**：网页发行，三个渠道（自己的域名、itch.io、GitHub Pages），**全球，明确包括中国大陆**；免费还是收费；以后出 Steam 或手机版是否需要重新谈。
- [ ] **期限**：永久，还是到期以后游戏要下架或替换音乐。
- [ ] **宣传**：预告片、宣传视频、商店页面能不能用。这通常是单独的授权。
- [ ] **原声带**：如果以后要单独发行游戏原声（流媒体、下载），需要另外的机械复制许可，不在同步授权里。
- [ ] **公开表演**：网站播放是否需要音著协（国内是中国音乐著作权协会 MCSC，美国是 ASCAP 等）另外的许可，还是授权方已经包括。
- [ ] **玩家直播和视频**：玩家录游戏视频上传 YouTube、B 站时，是否可能被版权识别系统认领，授权方能不能提供白名单。
- [ ] **开源仓库**：GitHub 上的仓库如果是公开的，里面的 Rainbow 音频文件也会被别人下载。确认合同是否允许；不允许的话，Rainbow 音频不进公开仓库，只在构建时放进去。
- [ ] **署名**：合同里规定的署名原文（照抄进游戏）。

**词曲授权不包括**：
- 任何**现成的录音**：1939 年电影原声、朱迪·嘉兰的录音、任何歌手的翻唱、Felix Biller 等人的钢琴版（见 5.2）。
- 电影的**编曲和配乐**：Herbert Stothart 的配乐、电影版 Rainbow 的编曲。我们的编曲要从谱子出发。
- 电影里的**其他歌曲**，哪怕也是同两位作者写的。
- 电影的画面元素（红宝石鞋等），这一点 PRD 第 2.3 节已经写了。

### 5.2 录音授权（master use）会多给什么

只有当我们**直接使用别人已经录好的录音**时才需要，例如 `OVER_THE_RAINBOW_candidates_v2.md` 里的 Felix Biller 钢琴独奏。

- 录音授权给的是**那一份录音**的使用权，要向录音版权方（艺术家本人或唱片公司）单独申请，而且词曲授权仍然要有。
- Bandcamp 上的“Free Download”只是个人免费下载，**不等于可以用在游戏里**。要用的话需要 Felix Biller 的书面授权，写明游戏、网页、全球、期限。
- 好处：不用自己编曲录音，马上有一个真人演奏的版本。坏处：现成录音不能按我们的需要剪成动机、循环和分层，也不能对准推门那一帧，而且通常每次使用都要收费。
- **建议**：全部用我们自己的编曲和录音，这样不需要任何录音授权。现成的录音最多只当编曲参考，不进游戏。

### 5.3 其余原创曲目

- AI 音乐服务必须是允许商用的套餐，保存每首曲子的生成记录、提示词、日期和当时的服务条款截图（PRD 第 9 节）。
- 真人编曲或演奏的，签一份简单的委托协议：版权归我们（或者授予我们永久、全球、可用于游戏和宣传的许可），以及他们的署名方式。

### 5.4 游戏内署名（草稿，以合同原文为准）

片尾“音乐”一栏和设置里的“致谢”页都放。英文版：

```text
"Over the Rainbow"
Music by Harold Arlen · Lyrics by E.Y. Harburg
[合同规定的版权行，例如 © 年份 (Renewed) 版权方. All rights administered by 管理方.]
Used by permission. All rights reserved.
Arranged by [编曲人]
Performed by [演奏者 / 歌手]
```

中文版：

```text
《Over the Rainbow》
作曲：Harold Arlen · 作词：E.Y. Harburg
[合同规定的版权行，保留英文原文]
经授权使用，版权所有。
编曲：[编曲人]
演奏 / 演唱：[演奏者 / 歌手]
```

再加一行声明（中英都放），避免玩家以为这是电影的官方改编：

```text
本游戏改编自 L. Frank Baum 1900 年小说《The Wonderful Wizard of Oz》，与 1939 年电影及其版权方无关。
Based on L. Frank Baum's 1900 novel The Wonderful Wizard of Oz. Not affiliated with or endorsed by the makers of the 1939 film.
```

这些文字要写进本地化字符串表，不能写死在代码里。原创曲目的作者和 AI 工具也一起列在“音乐”一栏。

---

## 6. 需要你决定的事

1. 主菜单用“远方版”（八音盒、声音小），把完整的管弦乐留给第 1 章推门。同意，还是主菜单直接放完整版？
2. 要不要做 MUS-90 片尾演唱版？要的话需要找一位真人歌手，并确认歌词授权。
3. 第 0 章 MUS-06 和 SFX-25 改成 Rainbow 动机（会改变 AUD-001 里“序章不用 Rainbow”的规定）。同意吗？
4. Rainbow 曲目请真人编曲，还是先确认授权允许以后用 AI 工具在我们的旋律小样上编曲？
