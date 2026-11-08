# 06 · 发布前检查：还差什么才能开始宣发

> 宣发会话，2026-11-08 傍晚。只读检查：看了代码、表格、构建报告和审查截图，没有改 Unity，也没有运行游戏。"已查"是我看过文件；"未验证"就是没验证。
> 结论：**内容已经够发了，缺的是"别人能玩到"。** 现在没有能发出去的版本。
> **同日晚补充：** 构建前的预检在 `07_release_preflight.md`。它更新了本文第一节：全章节网页包估计 0.6~1 GB，大概率放不下；`Toto.controller` 确认只是 ID 和顺序变了，没有丢东西；仓库缺文件，干净克隆是坏的。

## 一、必须先做（不做就不能发首帖）

### 1. 重新做一次网页构建，并在真实浏览器里玩一遍

| 项 | 现状（已查） |
|---|---|
| 唯一的网页包 | `Builds/Web`，**10-27 18:35** 做的，156.67 MB，报告里有 1 个错误。那时游戏还很小 |
| 现在的内容 | `Assets/_Project/Art` 2.2 GB，场景 220 MB，音频 60 MB；进构建的 11 个场景 |
| 构建设置 | WebGPU + WebGL2 兜底，Brotli，内存上限 2048 MB，单个 data 文件，没有按章拆包（`docs/WEB_PACKAGING.md` 的方案没做，当时明确说"现在不做"） |
| 试过的环境 | 全部试玩都在编辑器里 |

**因此以下几件事都没人知道：** 能不能构建成功、包多大、加载要多久、会不会爆内存、帧率多少。三角面预算在 11-02 取消时说的是「以后再减」，现在就是"以后"了。

**第一次构建最可能卡在这里：**

- Unity 的 data 文件解压后常驻浏览器内存；内存上限 2 GB，全部章节塞进一个 data 文件，风险很高。
- Unity 的问题跟踪里有一个单文件超过 2 GB 时构建失败的问题（"The file is too long"），修复状态是二手信息，以实际构建为准。

**发布版和编辑器走的是不同的路（已查代码），这次试玩覆盖不到：**

- 全章节开放只在编辑器和开发版生效（`GameSettings.cs:63`、`ChapterFlow.cs:70`）。你试玩时章节一直是开的，**普通玩家从头解锁的那条路没被验证过**。
- L 键换语言和 F5 重开在发布版是关的，这是对的。
- 浏览器特有的问题：Esc 退出鼠标锁定和暂停菜单是否打架、声音要点一下才能响、存档（IndexedDB）刷新后还在不在。

**编辑器专用的文件读取，我查过都包了 `#if UNITY_EDITOR`**（`Ch8DirectorHome`、`MapLayoutApplier`、`MenuLayoutData`），不会在网页上报错。

### 2. 选好放在哪：取决于包有多大

| 平台 | 限制 | 对我们意味着 |
|---|---|---|
| itch.io | 解压后约 500 MB，单文件约 200 MB，约 1000 个文件（**来自论坛和报错信息，官方页今天打不开，上传前再确认**）；据说可以申请放宽 | 单个 data 超过 200 MB 就传不上去 |
| GitHub Pages | 站点最大 1 GB，每月软上限 100 GB 流量（官方） | 按 150 MB 算，**约 700 次完整加载就到上限**。爆款帖不够用，只能当备份 |
| 自己的域名 + 对象存储（如 Cloudflare R2） | 没有这些单文件限制 | 要 Jerry 开账号、可能花钱；价格和国内速度**还没核实** |

国内玩家打开 itch 的速度也没实测过，中文帖的转化可能受影响。

**建议按实测大小决定：**

| 第一次构建的结果 | 怎么发 |
|---|---|
| 单文件 ≤ 200 MB，总量 ≤ 500 MB，真机能跑 | 直接上 itch，一条链接玩到底 |
| 更大，但能跑 | 按章拆包，或者放对象存储 |
| 太大、崩溃、帧率不够 | **网页试玩版（序章 + 第一章）+ itch 上的 Windows 完整版下载**。帖子里"点开就玩"仍然成立，完整版的画质一点不用减，符合「质量优先，不为网页砍质量」。这也是我认为最稳的兜底 |

### 3. 工作区要收干净（总指挥）

- 现在有 **157 个已跟踪文件被改动、45 个未跟踪**，包括角色的 Animator Controller、材质、Volume。我只看了 `Toto.controller` 的开头，diff 里删掉了一段混合树，**不确定是重新生成的噪音还是真的丢了东西**。发布版应当从确认过的提交构建，否则 GitHub 上的版本和玩家玩到的不一致。
- `Packages/manifest.json` 多了 `com.unity.ai.assistant` 和 `com.unity.ai.inference`，没人提交过，也没人说要用。**要么讲清楚，要么在构建前去掉。**
- `OzEmeraldGlass.shader` 也有未提交的改动。
- 仓库根目录下有 `My project/`（2.3 GB，11-02）、`New Unity Project/`（18 MB）、`.agents/`，都没被 ignore，`git add .` 一次就会出事。它们是你的文件，我没动；要不要删由你说。

## 二、要 Jerry 决定（有建议，但归你定）

### A. 主界面的英文字："Follow the Yellow Brick Road"

**我建议改掉。** 这是 1939 电影那首歌的歌名和歌词，而项目规矩写的是不用电影的台词。现在的情况是：`UI.tsv:25` 的副标题和 N-257 刚做好的字图都用它，你的首发帖却在说"这是原著，不是电影"，**玩家打开第一屏就会被评论区抓住**。这里不是法律意见，主要是说法前后不一致；传播越广越容易被提。

- 副标题可以换成 **The Yellow Brick Road**（我们自己的游戏名）。
- 主标题 "The Wizard of Oz"：这本书后来的版本也用过这个名字，不算电影专有，问题小一些。但既然要强调原著，**The Wonderful Wizard of Oz** 更干净，表格里的 `menu_title` 本来就是这个。
- 换字图算"确实需要字图"的情况（游戏标题），向 GPT 下单一张就够。任务目标里普通的 "Follow the yellow brick road" 问题小，可以不动。

### B. O 键跳过

N-208 你说过第七章过不去可以按 O。但现在 `DebugSkip.cs` 没有任何限制：**发布版里任何章节按 O 都能跳过当前等待**，源码注释还写着它是抓 bug 用的。我建议发布版只在第七章（N-208 说的范围）生效，其余章节只在编辑器和开发版有效。不想改也可以，只是有人会误触。

### C. 多萝西还重做吗

11-06 的开发日志写着「多萝西整个重做」，你要亲手让 ChatGPT 保留原脸只换衣服，再走 Tripo。之后的提交里我没找到新模型进游戏的记录，不戴帽子那一版（N-175）的提交还标着 TEMPORARY。她是预告片的主角，**你还没做的话，预告片先多用背影和中远景**，不拍脸部特写；要重做就得排在录制之前。

### D. 你自己要确认的两件事

- **Tripo 的商用条款**：两个账号是什么套餐，生成的模型能否商用和公开发布。登录才能看，归你。
- **发哪个 X 账号，新 GitHub 账号叫什么**：X、GitHub、itch 的名字最好一致。

## 三、小修（不挡发布，顺手做）

- **鸣谢缺字体**：LXGW 文楷、IM Fell English、Libre Baskerville、Noto Sans SC 都是 OFL，鸣谢里没有提（已查 `Ch8.tsv`、`EndingCredits.json`）。加一行，用界面字体打字。
- 第 13~16 轮（N-251~277）全部标着"已做，待试玩"。你现在的 final check 就是在验证它们，有问题继续记 backlog。
- 中英文表格我查过：10 张表没有空行，也没有 `TODO`、`占位` 或 "press E"。

## 四、已经确认没问题的

- 《Over the Rainbow》：游戏音频和文本里都没有找到。
- 鸣谢页：音乐和声音署名齐全，从设置里能进（N-270）。
- 交互键：表格里全是 F。"跳过剧情"的默认键是 E，那是另一个动作，不违反规矩；如果你也想避开 E，可以说。
- 画面：`world-final`、`c5`、`ec2-look`、`ec2-city`、`ch8-polish` 这几组截图放进预告片都站得住。

## 五、现在就能并行做的宣发准备

| 事 | 状态 | 谁 |
|---|---|---|
| 预告片分镜（新开场） | ✅ `03_trailer_script.md` | 宣发 |
| 首发帖草稿 | ✅ `02_jerry_playbook.md`，数字已刷新；发之前再刷一次 | 宣发 |
| itch 页面文案和截图清单 | 待写，等定了放哪 | 宣发 |
| 拍摄工具 | 待派（只进编辑器） | 总指挥派 |
| 开场静帧（定构图） | 等编辑器空出来 | 拿到锁的会话 |
| 第 2、3 段实机录屏 | 等上面的工具和构建都好 | Jerry |
| 粗剪、配乐、字幕 | 素材到了就做 | 宣发 |
| X 主页、发第一条预热帖 | 随时可以，不需要等游戏 | Jerry |
| skill 推到新账号 | 等账号名，推之前要改作者信息和链接（见下） | 宣发（Jerry 登录） |

**skill 换账号要做的：** 三个本地提交带着 YCD-Jerry 的 noreply 邮箱，第一次推之前重写；`plugin.json`、`marketplace.json`、两份 README 和 `shipping.md` 里的 `YCD-Jerry` 要换；README 里的统计数字刷新；再补上"普通字用打字"和"拷入前查别人未提交的改动"这两条新规矩。

## 六、发布的顺序

1. Jerry 做完 final check。
2. 总指挥收干净工作区，做一次网页构建，记下大小、时间、错误。
3. Jerry 在 Chrome 或 Edge 里从头玩一遍发布版，再用一台普通笔记本和 Firefox 或 Safari 各开一次。
4. 按大小定平台（第一节第 2 条）。这一步之后才定发布日。
5. 拍预告片、推 skill、写 itch 页面。
6. 发布日按 `02_jerry_playbook.md` 第三节走。

## 七、给总指挥的命令草稿（Jerry 同意后发）

> 宣发查完了，详见 `docs/promo/06_launch_readiness.md`。等用户 final check 结束后请安排：
> ① 收干净工作区（157 个改动，确认 controller 没丢东西；AI 两个包是否留下；`OzEmeraldGlass.shader`）；
> ② 用 `YBR/Build/Web Player` 从确认过的提交做一次完整构建，把 data 大小、总大小、耗时、错误写进 TEAM.md；构建过程按 editor.lock 排队，带总期限；
> ③ 派会话做拍摄工具，要求见 `03_trailer_script.md` 第四节，只进编辑器，并先出开场静帧给用户看；
> ④ 用户决定第二节 A、B 之后，分别改主界面字图和 O 键；
> ⑤ 鸣谢加字体一行。

## 来源

- [itch.io HTML5 文档](https://itch.io/docs/creators/html5)（今天返回 429，没读到正文）；数字来自论坛：[Godot 论坛的 200 MB 讨论](https://forum.godotengine.org/t/posting-a-biggish-game-on-itch-io-200mb-pck-file-size-limit/141054)、[文件数报错](https://itch.io/t/1908546/too-many-files-in-zip-when-uploading-game)
- [GitHub Pages limits](https://docs.github.com/en/pages/getting-started-with-github-pages/github-pages-limits)
- [Unity 手册：Web 内存](https://docs.unity.cn/cn/2022.1/Manual/webgl-memory.html)（2022.1 版，Unity 6 的细节未核对）
- [Unity Issue Tracker：单文件超过 2 GB 构建失败](https://issuetracker.unity3d.com/issues/webgl-build-fails-with-system-dot-io-dot-ioexception-the-file-is-too-long-dot-when-building-with-an-asset-that-is-over-2gb)
