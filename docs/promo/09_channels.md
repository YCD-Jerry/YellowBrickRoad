# 09 · 四个渠道：Steam、itch.io、直接下载、网页端

> 宣发会话，2026-11-08。用户回答首发形式时说：「steam/itch.io/下载/网页端」。**这里按"四个渠道都要"理解。**
> 账号、付款、税务、发布按钮都由用户操作。发布日期还没定，也先不对外说。

## 用户已定（2026-11-08）

原话：「全部免费，另外肯定是要完整版上网页端的，另外要开显卡加速。」

- **全部免费。** 第三节的定价问题结束。Steam 的 100 美元收不回来，这是接受的代价。
- **网页端是完整版，不做试玩版。** 落地见第六节。
- **显卡加速。** 现状见第七节：项目设置已经是开的，但有页面管不到的情况。

## 结论

- **四个渠道用的是两个构建：** Windows 版同时给 Steam、itch 和直接下载；网页版单独做。Windows 版已经在构建（Sonnet，干净克隆）。
- **Steam 决定最早日期：** 付费后要等 **21 天**才能发行。所以如果确定要上，**越早注册付费越好**，这个时钟不等任何东西。
- **建议分两波：** 第一波网页、itch、下载（构建验证通过就能发）；第二波 Steam（第一波的热度和愿望单带过去，等于多一次发布新闻）。
- **定价已定：全部免费。**

## 一、每个渠道的现状

| 渠道 | 用哪个构建 | 卡在哪 | 硬性限制 |
|---|---|---|---|
| **Steam** | Windows | 还没注册；要做商店图、至少 5 张 1080p 实机截图 | 100 美元；21 天；"即将推出"页至少公开 2 周；页面和构建各审 3~5 个工作日，要预留 7 个 |
| **itch.io** | Windows（网页版放链接，见第六节） | 页面草稿已有（`08_itch_page.md`） | 下载文件默认每个 1 GB，可申请到 2 GB（论坛上 itch 管理员的说法）；网页版约单文件 200 MB、合计 500 MB |
| **直接下载** | Windows | 要 ycdjry 名下的新地址 | GitHub Releases 不限总量和流量，单文件不能超过 Git LFS 上限（官方，具体数字看账号套餐） |
| **网页端** | 网页 | 不拆包的基线已构建：全部文件 842.38 MiB（`07_release_preflight.md` 第一节），还没在浏览器打开过。走按章加载（`docs/WEB_PACKAGING.md`） | 内存上限；放自己的固定网址（第六节） |

**Windows 包实测（11-09，d40edce3）：** 构建成功，0 错误，2 警告；总大小 1992.57 MB，默认压缩的 zip 877.8 MiB，在 itch 默认 1 GB 单文件限制内。**构建通过不等于可玩：普通玩家的解锁路径还没人走过。**

**直接下载的国内问题：** GitHub 和 itch 在国内速度都没实测。如果想照顾国内玩家，可能还要一个国内网盘，这个你来选。Steam 在国内的可用性同样没实测。

## 二、发布路线

| 时间 | 事 | 谁 |
|---|---|---|
| **现在** | 注册 Steamworks（银行、税务、身份），付 100 美元，**21 天时钟开始** | 用户 |
| 现在 | 决定主界面字样（A）、开发者名字 | 用户 |
| Windows 构建出来 | 走一遍普通玩家解锁路径，修问题 | 用户试玩，总指挥派修 |
| 之后 | 在 Windows 版里拍 1080p 实机截图；出商店图（字图和插画，下 GPT 单） | 用户拍；总指挥下单 |
| 商店页齐了 | 提交"即将推出"页审核，**至少提前 7 个工作日** | 用户提交 |
| 网页版实测后 | 第一波：网页 + itch + 下载，X 首发帖，带愿望单链接（如果 Steam 页已公开） | 用户发 |
| 上线前至少 7 个工作日 | 上传 Windows 构建到 Steam，提交审核 | 用户 |
| **最早：付费 + 21 天，且页面已公开满 2 周** | 第二波：Steam 发行。审核通过也不会自动发，要自己按 | 用户 |

**税务验证注意：** Steamworks 文档说第三方验证税务信息"可能需要多达 30 天"。它会不会卡住发行文档没明说，**所以 21 天是最好情况**，别按它对外承诺日期。

**第一波要不要等 Steam 页公开？** 我的建议是：等的时间不超过约 10 天就等，这样首发帖能带愿望单链接。超过就别等，游戏能玩才是首帖的核心。

## 三、定价（已定：全部免费）

| 方案 | 好处 | 代价 |
|---|---|---|
| **全部免费**（itch 可开打赏）——**已选** | 传播最快，符合"最大化个人影响力"这个目标；网页、下载、Steam 口径一致 | 100 美元收不回来（要收入满 1000 美元才返还） |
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

**防裁切（用户，2026-11-09）：** 「这种生成要放在网站上的图片，要注意不同设备可能会对图片本身造成的裁切。」适用于 Steam 商店图、itch 封面、链接预览图和 X 配图。

- **下单时：** 每张图都写明最终尺寸和安全区：标题和主体放在哪块区域内，边缘哪些部分被切掉也不要紧。不要拿一张图缩放裁成所有尺寸，比例差得多的（横长的小图和竖图）分开构图。
- **验收时：** 做一张实际裁切对照图，至少看 5:2、16:9、1.91:1 和手机宽度（约 400 px）。文字要完整、看得清，人物和主体不能被切掉，缺一项就不通过。
- **有官方模板的：** Steam 图以后台当前模板标的安全区和文字要求为准。其他平台的裁切比例会变，上传后在手机和电脑上各看一次真实页面。

**截图：** 至少 5 张、不小于 1920×1080。Steam 要求**只能是游戏画面**，不能用概念图、预渲染场景或带营销文字的图。所以：

- `docs/reviews/` 的 1280×720 审查图**不能用**，要在 Windows 版里重拍。
- 预告片同样不能展示还没有的内容；飞行拍开场是引擎里拍的真实场景，但不是游戏里能走到的机位，**审核会不会介意要看实际反馈**；片子的主体保持实机。

**AI 披露：** Valve 在 2026 年 1 月改过表单：只披露玩家会接触到的 AI 内容，效率工具（比如写代码的助手）不用报（媒体报道，官方表单以后台为准）。我们的模型、贴图、插画这些都属于要报的预生成内容；游戏运行时不生成任何内容。**要如实填**，这和"一个人指挥 AI 团队"的定位是一致的。

**Windows 版本身：**

- Steamworks SDK 不是必须的，第一版可以不接；成就（游戏里已有 `Achievements.cs`）想同步到 Steam 再说。
- **Steam 云存档第一版别开：** 存档都在 `PlayerPrefs` 里，Windows 上写在注册表，Steam 云同步不到。
- **开发者名字要在首发前定死：** `companyName` 定为 `ycdjry`，`productName` 是 `The Yellow Brick Road`。Windows 的存档位置由这两个决定，**发布后改名，玩家的存档就找不到了**。这条已按用户的铁律定了（公开账户只有 ycdjry）。

## 五、要确认的素材和名字

| 项 | 查到什么 | 还差什么 |
|---|---|---|
| Tripo | 两个账号都有订阅（Pro 和第二个账号），正式模型都是这之后做的；10-24 免费版的测试模型（"公开且不能商用"）我查到托托已在 10-26 换成正式版 | **商用条款要你登录确认**；"测试模型没留在游戏里"是按记录查的，没逐个比对文件 |
| 音乐和音效 | 来源记录主要是 CC0、CC BY（Kevin MacLeod 等）、Kenney、Quaternius、Poly Haven；搜遍 `SourceArt` 的来源文档，**没有** NC 或仅限个人使用的条目 | 这是文档搜索，不是逐文件核对。收费的话要再核一遍；署名要进商店页 |
| 字体 | 都是 OFL | 鸣谢缺字体一行（`06` 第三节） |
| 游戏名 | **1995 年有一款 "Yellow Brick Road"**（Synergy，也改编自原著）；itch 上也有 Grey Alien 的 "The Wonderful Wizard of Oz" | 不一定冲突，但你要在 Steam 和 itch 上搜一下现在的情况再定最终名字。这不是法律意见；如果收费，建议问问真正的律师 |
| 《Over the Rainbow》 | 游戏里没有 | 不变 |

## 六、网页完整版放在哪

**不放 itch 的网页位，放自己的固定网址，itch 页面放 Windows 下载和"在浏览器里玩"的链接。** 两个原因，第二个比大小更要紧：

1. **大小：** itch 网页版约单文件 200 MB、合计 500 MB（论坛），基线 842.38 MiB 超出。
2. **更新就丢存档：** itch 每次上传都换一个新路径，而 Unity 网页版的存档位置跟路径绑定。itch 管理员在论坛确认这是已知问题，目前没有解决办法；社区有个硬编码存档目录的做法，是单个开发者的说法，而且是写文件的存档；我们的存档全在 `PlayerPrefs` 里，要用就得改存档方式。你说以后还会改游戏，这条就绕不开。

**建议的托管：** Cloudflare R2。官方价格：10 GB 存储和每月 1000 万次读取免费，超出后存储每 GB 每月 0.015 美元、读取每百万次 0.36 美元，**流量不收费**。你要开账号，并且**要买域名**：R2 文档说 r2.dev 只用于开发，有限速，不适合正式使用。国内速度**没有实测**。

**域名（2026-11-09，用户定 `wizofoz.cc`，还没买）：** 后缀「怎么便宜怎么来」。根域名列表（IANA，1436 个后缀）里**没有 `.oz`**，买不到。

价格按 Porkbun 自家比价页（第一年 / 续费 / 五年合计，美元），下单时以结账页为准；查询结果只代表当时未注册：

| 域名 | 注册商 | 第一年 | 续费 | 五年 | 备注 |
|---|---|---|---|---|---|
| **`wizofoz.cc`（建议）** | Cloudflare | 8 | 8 | 40 | 未注册。便宜，看着也正常，可以直接在 Cloudflare 买 |
| `wizofoz.org` | Cloudflare | 8.50 | 11.20 | 53.30 | 未注册。看起来最正规 |
| `wizofoz.dev` | Cloudflare | 8.20 | 12.20 | 57 | 未注册。开发者感最强，和 `littleprince.dev` 同路 |
| `wizofoz.link` | Cloudflare | 7.20 | 7.20 | 36 | 未注册。比 `.cc` 每年便宜 0.8 美元，但看着像短链接，放在首发帖里不如 `.cc` |
| `wizofoz.top` | Porkbun | 1.63 | 4.63 | 20.15 | 未注册。最便宜，但我不建议：这类低价后缀垃圾站多，首发链接看着不可信（这是判断，没查到浏览器屏蔽的证据） |
| `.com`、`.xyz` | | | | | `wizofoz.com`、`wizofoz.xyz` 已被注册 |

**网页版怎么装下完整版（11-09 已定）：** 按章加载，先下主包，走到哪章下载哪章，不做试玩版，方案和实施顺序在 `docs/WEB_PACKAGING.md`。它替代了我之前"先把贴图上限压到 1024"的建议：那会降低网页画质，现在只有基线内存数字出来后，由总指挥决定要不要给个别大贴图加上限。内存上限从 2 GB 提到 4 GB 仍然只作为最后手段（手册说可以到 4 GB，论坛报告过超限卡死）。

## 七、显卡加速：能做到和做不到的

**已经开了（查过设置）：** 网页图形接口是 WebGPU 优先、WebGL 2 兜底（`m_APIs: 1c000000 0b000000`，`WebBuild.cs` 也会设），`webGLPowerPreference: 2` 是高性能。这些都是用显卡渲染。

**页面管不到的：**

| 情况 | 能做什么 |
|---|---|
| 玩家在浏览器里关了硬件加速，变成软件渲染 | **加载页已加检测**：下载前提示怎么打开，可以选"仍然加载"。用模拟的软件渲染测过，真实关闭硬件加速的情况没测 |
| 双显卡笔记本用了核显 | Chrome 官方文档说，它在 Windows 上不理会页面的高性能偏好（WebGPU）。页面没法强制，只能在说明里写：Windows 设置 → 图形，给浏览器选"高性能"。itch 页面的常见问题要放这条 |
| WebGPU 本身 | Unity 6.3 手册仍标为**实验性**，并非所有浏览器都支持，不支持时自动退到 WebGL 2。论坛说 6.6 才转正。**不建议现在为此升级引擎** |

**参考：** 你这台电脑上，应用内浏览器现在用的是 AMD Radeon 880M。如果你还有独立显卡，先按上面的办法设好再测，否则测出来的帧率偏低。

## 八、以后还能改吗

**能。发布不是终点，大部分改动就是改完、重新构建、重新上传。**

| 渠道 | 怎么更新 | 玩家那边 |
|---|---|---|
| Steam | 上传新构建，在后台手动设为上线（官方文档） | 自动更新。更新是否要再审没查到官方说法，发布前在后台确认 |
| itch 下载 | 重新上传（butler 工具可以只传差异，按印象，**没读到官方页**） | 重新下载，或者 itch 客户端更新 |
| 直接下载 | 发一个新 Release | 重新下载 |
| 网页 | 替换固定网址里的文件 | 下次打开自动拿到新版。文件名带哈希（`webGLNameFilesAsHashes: 1`），不会读到旧缓存 |
| Skill | 独立仓库，随时改随时推 | 重新安装 |

**网页版要知道的代价：** 现在全部内容在一个 data 文件里，**改一个字，老玩家也要重新下载全部**。这也是拆包值得做的原因。

**上传之前都可以随便改：** 没发布的东西没有任何代价，网页版第一次上传前改多少都行。

**发布之后改起来麻烦的只有这几件，所以要在首发前定：**

| 项 | 为什么 | 怎么办 |
|---|---|---|
| **网页的网址和路径** | 换了玩家的网页存档就没了 | 选一个长期不变的地址，比如 `域名/play/`，以后只替换里面的文件，不要带版本号。要实测：传两次构建，确认存档还在 |
| **`companyName`、`productName`** | 决定 Windows 存档的位置 | 首发前定死（第四节） |
| **存档键和章节检查点** | 第七、八章把检查点存成枚举的序号（`Ch7Director.Stage`、`(int)stage`），**中间插一个新阶段，老存档就会错位** | 以后只往枚举末尾加，或者加存档版本号再迁移。翡翠按 id 存，没有这个问题 |
| **Skill 第一次推送** | 公开后再改历史很难看 | 作者信息和链接在第一次推送前换好（`06` 第五节）；之后打版本号，只往前加 |
| **免费改收费** | 没查到 Steam 的官方说法 | 现在定了免费。以后想改，先查规则 |

**建议补一个发布脚本**（总指挥派）：从干净克隆一条命令出 Windows 和网页两个构建，并记录版本号和大小。这样每次更新都是同一个流程，不靠记忆。上传那一步要登录，归你。

## 九、国内外都能打开：托管方案

**真实数字（11-09）：** Windows 总大小 1992.57 MB，zip 877.8 MiB；网页基线（不拆包）842.38 MiB，约 0.82 GiB。下面按一个玩家下完全部内容 0.82 GiB 算。按章加载后，中途离开的玩家下得更少，但全部下完的总量可能变大（包用 LZ4，服务器能否再压还没验证），拆包后要用真实数字重算。

**建议：先只用 R2，实测国内速度，不够再加香港镜像。** 存档只跟页面网址走，不跟数据文件的地址走，所以以后加镜像不会丢存档，这件事不用现在一次定死。

| 层 | 用什么 | 费用 | 说明 |
|---|---|---|---|
| 全球 | Cloudflare R2 + 自己的域名 | 约 0：10 GB 存储免费，流量不收费 | 网页版和 Windows 压缩包都放得下。Cloudflare 免费版**没有国内节点**，国内能不能用、多快要实测 |
| 国内（需要时） | 阿里云 OSS 香港 | 每月前 100 GB 免费（约 120 次完整下载），之后 0.118 美元/GB | 加载页给中文玩家测速，选快的那个。需要 CORS。走香港不需要 ICP 备案 |

**国内超出免费额度后的费用估算（0.82 GiB 一次，按 0.118 美元/GB）：** 1000 次约 85 美元，1 万次约 960 美元。浏览器有缓存，老玩家再开不重复算。**爆款帖的风险在这里**：要在阿里云设费用提醒；超预算时把加载页改回只用 R2，玩家照样能玩，只是慢。

**看过、不建议的：**

| 方案 | 为什么不用 |
|---|---|
| 腾讯 EdgeOne 免费版 | 流量不限，但官方写明**不支持大文件分发**（含游戏安装包），违反可停服；还在内测 |
| 中国大陆服务器 + 国内 CDN | 必须 ICP 备案；部分后缀没有工信部批复（阿里云文档以 `.org` 为例，`.dev` 没查到结论）；网页游戏可能还涉及文网文和版号，这次**没有查证**，个人很难走通。不是法律意见 |
| Cloudflare 中国网络 | 官方面向企业客户 |

**第一步（花钱之前就能验证）：** 买域名，开 R2，传一个约 100 MB 的测试文件。用户 **关掉 VPN** 下载一次，再用 17CE 或 itdog 这类测速站看不同运营商。这一步决定要不要香港镜像。

**Windows 版在国内：** Steam 是主渠道（国内可用性没实测）；要不要加国内网盘，等测完再说。

## 十、用户在国内要注意的

**不需要租服务器。** 网页版是静态文件，放对象存储就能跑，没有后端。存档在玩家浏览器里。

| 事 | 要什么 | 状态 |
|---|---|---|
| 买 `wizofoz.cc` | Cloudflare 官方接受 Visa、Mastercard、PayPal、银联等；账单信息如实填 | **国内发的卡能否成功没查到实例**，试一下就知道 |
| 开 R2 | 同一个账号。官方说购买产品要有付款方式；免费额度内是否也要绑卡，开通时看 | 没查到 R2 专门的说法 |
| 卡付不了时 | 换 Porkbun，或者阿里云买 `.cc`，再把域名的 NS 指到 Cloudflare | 阿里云必须先做**域名实名**，否则会被锁成 serverHold；阿里云 `.cc` 价格没查到 |
| 香港镜像（需要时） | 阿里云账号 | 前面的价格来自国际站，中国站账号的香港单价以控制台为准 |
| Steamworks | 可以个人身份注册：税务问卷（类似 W-8BEN）、身份验证、**与注册姓名一致的银行账户**。文档写完成注册必须提供这些；100 美元用 Steam 在你地区支持的方式付 | 支付宝能否付没查到。免费游戏也按同一流程走 |

**测速一定要关 VPN：** 你平时一直开着 VPN，看到的速度不是国内玩家的速度。

**合规是唯一没解决的风险，不是技术问题：**

- 放在境外不需要 ICP 备案。阿里云的文档同时写到，境外托管的网站仍要做**公安联网备案**，这对我们是否适用要确认。
- 网络游戏上网出版要审批（《网络出版服务管理规定》第二十七条，法院案例有援引），无版号面向国内玩家运营有明确的行政和民事风险。"个人、免费、不充值、境外托管"是否算在内，我**没查到权威说法**；有网站评论认为境外平台发行不受行政处罚，但那只是评论，而且运营者本人在境内、面向国内玩家都可能改变判断。
- 建议：**做国内宣传（B 站、小红书、抖音、即刻）和国内加速镜像之前，先花一次咨询费问懂游戏合规的律师**。专门给国内玩家提速、在国内平台推广，都可能被看作面向国内运营，所以这两件事排在咨询之后。这条不影响 Steam、itch 和海外宣传的准备，但你本人在国内，这些渠道要不要也一起问，咨询时一并问清。这不是法律意见。

## 十一、智能应用控制（Smart App Control）和代码签名

（总指挥要求查，2026-11-09。只读：查文档、读这台机器的签名状态和系统日志，没有运行游戏，没有改设置。）

**结论：** 开着它的玩家，没有签名的 Windows 版**可能被拦，也可能部分被拦**，官方没有给出按渠道豁免的说法。个人在国内做签名，能走的只有买 OV 证书，每年约 150~300 美元。**建议首发先不买，先在开着它的机器上实测最终构建，网页版作为这部分玩家的退路。** 买不买由用户定。

### 官方说法

| 问题 | 微软怎么说 |
|---|---|
| 判断顺序 | 先看云端能不能有把握地预测安全，安全就放行；预测不了时看签名，有效就放行，**未签名或签名无效就拦** |
| 启用模式 | 开启（强制）状态下，只有被云端认可或有受信任 CA 证书的程序能运行；评估模式下不拦，系统可能自动把它关掉 |
| 单个程序放行 | **没有**。玩家只能整体关闭它，或者请开发者签名 |
| 拦一部分 | 程序运行时加载的文件如果没有正确签名，**只有这个文件被拦**，依赖它的功能失效，其余可能照常运行 |
| 能否再开 | 新版 Windows 可以在设置里开关，不用重装系统；企业管理设备、开发者模式等情况下是关的 |
| 给开发者的建议 | 用有效证书签名 |
| SmartScreen（另一个机制） | 只针对下载的文件。OV 和 EV 证书**都不再能立刻消除警告**，要靠下载量积累信誉；未签名程序每个新版本都从零开始；自签名等于没签 |

### 没查到的

- **Mono 托管程序集：** 官方页面只说"executable files and drivers"和"binary files"，没有提 Mono 或 .NET 程序集，也没有提 Unity。
- **Steam 和 itch 的区别：** 官方页面完全没有提分发渠道，判断依据只有云端预测和签名。所以**没有依据说 Steam 能豁免**。Steam 分发的未签名程序是否更容易被云端认可，没有查到。
- **开启它的玩家占多少：** 没查到数字。
- **云端要多少用户才认可一个程序：** 没有公开标准。论坛还有开发者说全部签名后仍被拦，这是个人报告。

### 这台机器上的实际情况（只能算一个样本）

修复树叶着色器之前的那次构建里，152 个 exe 和 dll 里 88 个有效签名（Unity 和微软的），64 个未签名：`YellowBrickRoad.exe`、`lib_burst_generated.dll`，以及托管目录里的 62 个（`Assembly-CSharp.dll`、`mscorlib.dll` 等）。

系统代码完整性日志（查 3077 事件，最近 3000 条）：

- `YellowBrickRoad.exe` 两次（11-09 12:16、12:23）被拦下加载 **`lib_burst_generated.dll`**。
- `YellowBrickRoad.exe` 本身没有被拦的记录；游戏的 62 个未签名托管程序集**也没有记录**。
- Unity 编辑器的 Burst JIT 产物被拦了 45 次，这是总指挥说的 dll 拦截的主要来源。

**这说明不了别的电脑会怎样：** 没有记录不等于没问题，这几次是否进到了游戏里我也不知道；云端判断可能因文件和时间而变。注册表 `VerifiedAndReputablePolicyState` 当时读到 0，和 12:25 还有拦截事件对不上，原因没查。

**一个可以试的方向（推断，未验证）：** 被拦的原生文件只有 Burst 这一个。如果关掉 Windows 版的 Burst 就没有这个文件，要看是否影响性能，并在开着它的机器上实测。现在用 Mono 也比 IL2CPP 少一个未签名的原生 `GameAssembly.dll`。

### 代码签名：钱和资格

| 方案 | 费用 | 用户能办吗 |
|---|---|---|
| Azure Artifact Signing | 官方 9.99 美元/月（5000 次签名） | **不能**。官方：个人只限美国、加拿大；组织的国家列表也没有中国 |
| OV 证书（Sectigo 等） | 经销商价约每年 150~300 美元，DigiCert 约 439 美元（都是经销商和第三方页面） | OV 面向个人开发者是第三方说法；**中国身份能否办、要什么材料，没查到**，下单前问 CA。私钥必须放硬件令牌或云端 HSM；证书最长 460 天 |
| EV 证书 | 更贵 | 官方说已不再有 SmartScreen 优势，没必要 |
| 自签名 | 0 | 没用，官方说等于没签 |
| Microsoft Store + MSIX | 个人注册免费，商店重新签名（官方） | 又多一个渠道；中国个人能否注册、Unity 打成 MSIX 的工作量没查。不建议首发做 |

签名要覆盖 `YellowBrickRoad.exe`、`lib_burst_generated.dll`；托管程序集是否也要签，取决于上面没查到的那条。**每次更新都要重新签。**

### 建议

1. 最终构建出来后，在开着智能应用控制的机器上从头跑一遍，记录哪些文件被拦、游戏是否正常。这是唯一能回答问题的办法。**这一步要用户自己跑**，开关是否再打开也由他定。
2. 如果只拦 Burst 且影响小：首发不买证书。
3. 如果游戏打不开：Steam 和下载页写清楚"关闭智能应用控制或玩网页版"，再决定是否买 OV。
4. 网页版不受这个机制影响（它运行在浏览器里，这是推断），是这部分玩家的退路。

## 来源

- [Steamworks：登记筹备](https://partner.steamgames.com/doc/gettingstarted/onboarding)（21 天、审核、税务）
- [Steamworks：Steam Direct 费](https://partner.steamgames.com/doc/gettingstarted/appfee)（100 美元、1000 美元返还）
- [Steamworks：即将推出](https://partner.steamgames.com/doc/store/coming_soon)（两周、7 个工作日）
- [Steamworks：审核流程](https://partner.steamgames.com/doc/store/review_process)（3~5 个工作日、截图规定）
- [Steamworks：商店图](https://partner.steamgames.com/doc/store/assets/standard)、[库图](https://partner.steamgames.com/doc/store/assets/libraryassets)
- [PC Gamer：Steam AI 披露表单更新](https://www.pcgamer.com/software/ai/steam-updates-ai-disclosure-form-to-specify-that-its-focused-on-ai-generated-content-that-is-consumed-by-players-not-efficiency-tools-used-behind-the-scenes/)、[GamingOnLinux](https://gamingonlinux.com/2026/01/valve-tweak-steam-ai-disclosure-form-for-developers-to-clarify-its-for-content-consumed-by-players)
- [itch 帖子：下载文件上限](https://itch.io/t/1925786/what-is-the-maximum-file-size-you-can-put-in-itchio)（论坛）
- [GitHub Docs：大文件和 Releases](https://docs.github.com/en/repositories/working-with-files/managing-large-files/about-large-files-on-github)
- [itch 论坛：更新后丢失 PlayerPrefs（管理员确认）](https://itch.io/t/1287728/updating-game-deletes-unitys-playerprefs-data-in-webgl)、[另一帖](https://itch.io/t/1981802/losing-playerprefs-between-uploads)
- [Cloudflare R2 价格](https://developers.cloudflare.com/r2/pricing/)
- [law.asia：网络游戏版号相关案例](https://law.asia/zh-hans/is-it-illegal-to-use-anothers-game-licence/)
- [微软：Smart App Control FAQ](https://support.microsoft.com/en-us/windows/security/threat-malware-protection/smart-app-control-frequently-asked-questions)、[阻止应用的一部分](https://support.microsoft.com/en-au/windows/security/threat-malware-protection/smart-app-control-has-blocked-part-of-this-app)、[开发者概述](https://learn.microsoft.com/en-us/windows/apps/develop/smart-app-control/overview)、[SmartScreen 信誉](https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/smartscreen-reputation)
- [Artifact Signing 资格](https://learn.microsoft.com/en-us/azure/artifact-signing/quickstart)、[价格](https://azure.microsoft.com/en-us/pricing/details/artifact-signing/)、[Microsoft Store 个人免费注册](https://blogs.windows.com/windowsdeveloper/2025/09/10/free-developer-registration-for-individual-developers-on-microsoft-store/)、[微软：代码签名选项](https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/code-signing-options)
- [SSL Insights：Sectigo 代码签名](https://sslinsights.com/sectigo-code-signing-certificate-guide/)（第三方）、[Microsoft Q&A：签名后仍被拦](https://learn.microsoft.com/en-us/answers/a/12641816)（个人报告）
- [Cloudflare：付款方式](https://developers.cloudflare.com/billing/payment-methods/)、[阿里云：域名实名认证](https://help.aliyun.com/en/dws/user-guide/how-to-complete-domain-name-authentication)
- [IANA 顶级域名列表](https://data.iana.org/TLD/tlds-alpha-by-domain.txt)、[Porkbun 比价：.cc](https://porkbun.com/about/domain-cost-calculator/cc.txt)（厂商自家页面）
- [阿里云 OSS 定价（国际站，选香港）](https://www.alibabacloud.com/zh/product/oss/pricing)、[EdgeOne 免费版指南](https://edgeone.ai/document/70405?product=pricing)、[Cloudflare 中国网络](https://www.cloudflare.com/china-network)、[阿里云：ICP 备案](https://help.aliyun.com/document_detail/36890.html)
- [Cloudflare R2：公共存储桶和 r2.dev](https://developers.cloudflare.com/r2/buckets/public-buckets/index.md)、[社区：自定义域名和 TLD](https://community.cloudflare.com/t/r2-custom-domain-unsupported-tld-solution/915104)
- [Chrome：WebGPU 问题排查（Windows 不理会 powerPreference）](https://developer.chrome.com/docs/web-platform/webgpu/troubleshooting-tips?hl=en)
- [Unity 6.3 手册：WebGPU（实验性）](https://docs.unity3d.com/6000.3/Documentation/Manual/WebGPU.html)、[论坛：6.6 转正](https://discussions.unity.com/t/webgpu-out-of-experimental-in-unity-6-6/1734694)
- [Steamworks：分支和上线](https://partner.steamgames.com/doc/store/application/branches)
- [Giant Bomb：Yellow Brick Road（1995）](https://giantbomb.com/wiki/Games/Yellow_Brick_Road)、[Grey Alien Games：The Wonderful Wizard of Oz](https://greyaliengames.itch.io/the-wonderful-wizard-of-oz)
