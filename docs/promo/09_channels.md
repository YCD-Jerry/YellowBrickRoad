# 09 · 四个渠道：Steam、itch.io、直接下载、网页端

> 宣发会话，2026-11-08。Jerry 回答首发形式时说：「steam/itch.io/下载/网页端」。**这里按"四个渠道都要"理解。**
> 账号、付款、税务、发布按钮都由 Jerry 操作。发布日期还没定，也先不对外说。

## 结论

- **四个渠道用的是两个构建：** Windows 版同时给 Steam、itch 和直接下载；网页版单独做。Windows 版已经在构建（Sonnet，干净克隆）。
- **Steam 决定最早日期：** 付费后要等 **21 天**才能发行。所以如果确定要上，**越早注册付费越好**，这个时钟不等任何东西。
- **建议分两波：** 第一波网页、itch、下载（构建验证通过就能发）；第二波 Steam（第一波的热度和愿望单带过去，等于多一次发布新闻）。
- **定价要先定，它决定很多事**，见第三节。

## 一、每个渠道的现状

| 渠道 | 用哪个构建 | 卡在哪 | 硬性限制 |
|---|---|---|---|
| **Steam** | Windows | 还没注册；要做商店图、至少 5 张 1080p 实机截图 | 100 美元；21 天；"即将推出"页至少公开 2 周；页面和构建各审 3~5 个工作日，要预留 7 个 |
| **itch.io** | Windows + 网页 | 页面草稿已有（`08_itch_page.md`） | 下载文件默认每个 1 GB，可申请到 2 GB（论坛上 itch 管理员的说法）；网页版约单文件 200 MB、合计 500 MB |
| **直接下载** | Windows | 要新 GitHub 账号，现仓库是私有的 | GitHub Releases 不限总量和流量，单文件不能超过 Git LFS 上限（官方，具体数字看账号套餐） |
| **网页端** | 网页 | 等 Windows 的真实数字。全章节估计 0.6~1 GB（`07_release_preflight.md`） | 内存上限；全量还是试玩由实测定 |

**Windows 包可能比预想大：** PC 档的树贴图已经设到 4096（TEAM 决定记录，11-02，依据「上 Steam 肯定要用最好质量」），网页估算里的数字不能直接套到 Windows。超过 1 GB 时，itch 就要用 butler 上传或者找客服放宽。

**直接下载的国内问题：** GitHub 和 itch 在国内速度都没实测。如果想照顾国内玩家，可能还要一个国内网盘，这个你来选。Steam 在国内的可用性同样没实测。

## 二、发布路线

| 时间 | 事 | 谁 |
|---|---|---|
| **现在** | 注册 Steamworks（银行、税务、身份），付 100 美元，**21 天时钟开始** | Jerry |
| 现在 | 决定主界面字样（A）、定价、开发者名字 | Jerry |
| Windows 构建出来 | 走一遍普通玩家解锁路径，修问题 | Jerry 试玩，总指挥派修 |
| 之后 | 在 Windows 版里拍 1080p 实机截图；出商店图（字图和插画，下 GPT 单） | Jerry 拍；总指挥下单 |
| 商店页齐了 | 提交"即将推出"页审核，**至少提前 7 个工作日** | Jerry 提交 |
| 网页版实测后 | 第一波：网页 + itch + 下载，X 首发帖，带愿望单链接（如果 Steam 页已公开） | Jerry 发 |
| 上线前至少 7 个工作日 | 上传 Windows 构建到 Steam，提交审核 | Jerry |
| **最早：付费 + 21 天，且页面已公开满 2 周** | 第二波：Steam 发行。审核通过也不会自动发，要自己按 | Jerry |

**税务验证注意：** Steamworks 文档说第三方验证税务信息"可能需要多达 30 天"。它会不会卡住发行文档没明说，**所以 21 天是最好情况**，别按它对外承诺日期。

**第一波要不要等 Steam 页公开？** 我的建议是：等的时间不超过约 10 天就等，这样首发帖能带愿望单链接。超过就别等，游戏能玩才是首帖的核心。

## 三、要 Jerry 决定：定价

| 方案 | 好处 | 代价 |
|---|---|---|
| **全部免费**（itch 可开打赏）——**我的建议** | 传播最快，符合"最大化个人影响力"这个目标；网页、下载、Steam 口径一致 | 100 美元收不回来（要收入满 1000 美元才返还） |
| Steam 和 itch 完整版收费，网页只放试玩 | 可能有收入，能收回 100 美元；试玩自然引流 | 帖子传播力下降；收费后玩家要求更高（退款、差评）；还要把所有素材的商用条款和名字风险查得更严 |
| Steam 收费，其他地方免费 | | **不建议**：一样的东西两个价，评论区一定会说 |

## 四、上 Steam 要多做的事

**商店图（官方尺寸，模板以后台当前版本为准）：**

| 图 | 尺寸 |
|---|---|
| 页眉 | 920×430 |
| 小图 | 462×174 |
| 主图 | 1232×706 |
| 竖图 | 748×896 |
| 库：封面 / 主视觉 / Logo | 600×900 / 3840×1240 / 宽 1280 |

这些算"确实需要字图"（游戏标题），但要等决定 A 定了再下单。文字只放游戏名，别加宣传语。

**截图：** 至少 5 张、不小于 1920×1080。Steam 要求**只能是游戏画面**，不能用概念图、预渲染场景或带营销文字的图。所以：

- `docs/reviews/` 的 1280×720 审查图**不能用**，要在 Windows 版里重拍。
- 预告片同样不能展示还没有的内容；飞行拍开场是引擎里拍的真实场景，但不是游戏里能走到的机位，**审核会不会介意要看实际反馈**；片子的主体保持实机。

**AI 披露：** Valve 在 2026 年 1 月改过表单：只披露玩家会接触到的 AI 内容，效率工具（比如写代码的助手）不用报（媒体报道，官方表单以后台为准）。我们的模型、贴图、插画这些都属于要报的预生成内容；游戏运行时不生成任何内容。**要如实填**，这和"一个人指挥 AI 团队"的定位是一致的。

**Windows 版本身：**

- Steamworks SDK 不是必须的，第一版可以不接；成就（游戏里已有 `Achievements.cs`）想同步到 Steam 再说。
- **Steam 云存档第一版别开：** 存档都在 `PlayerPrefs` 里，Windows 上写在注册表，Steam 云同步不到。
- **开发者名字要在首发前定死：** `companyName` 现在是 `YCD-Jerry`，`productName` 是 `The Yellow Brick Road`。Windows 的存档位置由这两个决定，**发布后改名，玩家的存档就找不到了**。你要换新 GitHub 账号名，这条要一起考虑。

## 五、要确认的素材和名字

| 项 | 查到什么 | 还差什么 |
|---|---|---|
| Tripo | 两个账号都有订阅（Pro 和第二个账号），正式模型都是这之后做的；10-24 免费版的测试模型（"公开且不能商用"）我查到托托已在 10-26 换成正式版 | **商用条款要你登录确认**；"测试模型没留在游戏里"是按记录查的，没逐个比对文件 |
| 音乐和音效 | 来源记录主要是 CC0、CC BY（Kevin MacLeod 等）、Kenney、Quaternius、Poly Haven；搜遍 `SourceArt` 的来源文档，**没有** NC 或仅限个人使用的条目 | 这是文档搜索，不是逐文件核对。收费的话要再核一遍；署名要进商店页 |
| 字体 | 都是 OFL | 鸣谢缺字体一行（`06` 第三节） |
| 游戏名 | **1995 年有一款 "Yellow Brick Road"**（Synergy，也改编自原著）；itch 上也有 Grey Alien 的 "The Wonderful Wizard of Oz" | 不一定冲突，但你要在 Steam 和 itch 上搜一下现在的情况再定最终名字。这不是法律意见；如果收费，建议问问真正的律师 |
| 《Over the Rainbow》 | 游戏里没有 | 不变 |

## 来源

- [Steamworks：登记筹备](https://partner.steamgames.com/doc/gettingstarted/onboarding)（21 天、审核、税务）
- [Steamworks：Steam Direct 费](https://partner.steamgames.com/doc/gettingstarted/appfee)（100 美元、1000 美元返还）
- [Steamworks：即将推出](https://partner.steamgames.com/doc/store/coming_soon)（两周、7 个工作日）
- [Steamworks：审核流程](https://partner.steamgames.com/doc/store/review_process)（3~5 个工作日、截图规定）
- [Steamworks：商店图](https://partner.steamgames.com/doc/store/assets/standard)、[库图](https://partner.steamgames.com/doc/store/assets/libraryassets)
- [PC Gamer：Steam AI 披露表单更新](https://www.pcgamer.com/software/ai/steam-updates-ai-disclosure-form-to-specify-that-its-focused-on-ai-generated-content-that-is-consumed-by-players-not-efficiency-tools-used-behind-the-scenes/)、[GamingOnLinux](https://gamingonlinux.com/2026/01/valve-tweak-steam-ai-disclosure-form-for-developers-to-clarify-its-for-content-consumed-by-players)
- [itch 帖子：下载文件上限](https://itch.io/t/1925786/what-is-the-maximum-file-size-you-can-put-in-itchio)（论坛）
- [GitHub Docs：大文件和 Releases](https://docs.github.com/en/repositories/working-with-files/managing-large-files/about-large-files-on-github)
- [Giant Bomb：Yellow Brick Road（1995）](https://giantbomb.com/wiki/Games/Yellow_Brick_Road)、[Grey Alien Games：The Wonderful Wizard of Oz](https://greyaliengames.itch.io/the-wonderful-wizard-of-oz)
