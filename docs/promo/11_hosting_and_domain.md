# 11 · 网页版上线：域名和托管

> 托管和域名顾问会话，2026-11-10。只查资料和写建议：**没有买东西、没有注册、没有登录**，没改 `Assets/`，没开 Unity。价格是 2026-11-10 查到的，下单时以结账页为准。
> 这份文件接着 `09_channels.md` 第六、九、十节往下写，那里已有的结论这里不重复。
> **一句话结论：** 域名建议 `wonderfuloz.com`（想最省钱就用原定的 `wizofoz.cc`），在 Cloudflare Registrar 买；托管用 **Cloudflare R2 + Pages**。玩家从 1000 涨到 10 万，月费大约都在 0 到 10 美元，因为 R2 的出站流量不收费。国内玩家能打开但会慢，**先不备案**，关掉 VPN 实测以后再决定要不要加香港镜像。

## 进度

**2026-11-10，用户已在 Cloudflare Registrar 买下 `wizofoz.cc`。** 到期日 2027-11-10，已开自动续费，续费价 8 美元/年；DNS 用 Cloudflare（`anna`、`owen.ns.cloudflare.com`）。
顾问会话当天通过 RDAP（`rdap.cloudflare.com`）查了公开的注册信息：注册人的姓名、街道、城市、邮编都显示 `DATA REDACTED`，邮箱换成了 Cloudflare 的联系表单，只公开省份和国家，没有组织字段。**隐私保护生效，私人信息没有公开。**
所以下文第二节的"候选名字"只作记录，后面的步骤按 `wizofoz.cc` 走（`wonderfuloz.com` 换成 `wizofoz.cc` 即可）。

**同日，用户开通了 R2**（账单 0 美元，还没建存储桶）。总指挥分工：上传脚本和响应头实测归顾问会话；**整个游戏上传、绑定正式首页要等用户亲口说「传」，传哪个包先问总指挥**（`Builds/Web` 是未压缩的测试包，不能上线）。

### 上传和检查脚本（`tools/web_split/`）

| 脚本 | 做什么 |
|---|---|
| `r2_upload.py 文件夹 前缀` | 默认只打印计划，加 `--go` 才上传。`.br`、`.unityweb` 文件加 `Content-Encoding: br` 和 `no-transform`，`Content-Type` 按里面的真实类型给；`index.html`、Addressables 的 `catalog.*`、`settings.json` 设 `no-cache`；名字里有 32 位哈希的文件缓存一年（`immutable`）；其余文件 5 分钟。前缀不在 `test/` 下要加 `--release`；未压缩构建直接拒绝（只有 `test/` 加 `--allow-uncompressed` 才放行）。密钥只从环境变量读：`R2_ACCOUNT_ID`、`R2_ACCESS_KEY_ID`、`R2_SECRET_ACCESS_KEY`、`R2_BUCKET` |
| `r2_check.py make 目录` | 生成测试集：`site/` 里有 `index.html`、两个小 Brotli 文件（`.wasm.unityweb`、`.data.br`）和一个约 100 MB 的测速文件；原文件的哈希写在 `site/` 外面，不会被上传 |
| `r2_check.py check 网址 目录` | 像浏览器一样带 `Accept-Encoding: br` 和 `Origin` 去取，打印响应头，并确认收到的正是上传的 Brotli 原文件（没有被解压或重压），解压后和原文件一致 |

运行方式：`uv run --no-project --with boto3 python tools/web_split/r2_upload.py ...`，检查脚本用 `--with brotli`。
本地自测（11-10）：对测试集和 `Builds/Web` 干跑，计划正确，`v1` 前缀和未压缩包都被拦下。用 `serve_web.py` 跑检查，Brotli 文件原样收回、解压一致；检查也如实报出了 `serve_web.py` 本来就没做的三件事：没有 `no-transform`、没有跨域头、`.br` 后缀不加压缩头。这只说明检查脚本能发现问题，`serve_web.py` 只在本机用，不用改。

### R2 设置（用户在后台做，建议值）

1. **存储桶：** 名字 `wizofoz-web`；位置选 **Provide a location hint → Asia-Pacific (APAC)**，离国内玩家近一些，缓存没命中时快一点（判断，没有实测数字）；存储类型 Standard。
2. **自定义域名：** 存储桶 → Settings → Custom Domains → Connect Domain → `cdn.wizofoz.cc`。**不要开** `r2.dev` 公共地址。
3. **CORS：** 存储桶 → Settings → CORS Policy，填：
   ```json
   [{"AllowedOrigins":["https://wizofoz.cc","https://www.wizofoz.cc"],"AllowedMethods":["GET","HEAD"],"AllowedHeaders":["*"],"ExposeHeaders":["Content-Length","Content-Encoding","ETag"],"MaxAgeSeconds":86400}]
   ```
4. **API 令牌：** R2 概览页 → Manage API Tokens → Create API token，权限选 **Object Read & Write**，只授权给 `wizofoz-web`。令牌页只显示一次 Access Key ID 和 Secret Access Key，由用户自己保存（密码管理器），不发在聊天里，不写进仓库。
5. **域名速度设置：** `wizofoz.cc` → Speed → Settings，确认 Rocket Loader 关着。

## 一、我们要托管的东西

| 项 | 数字 | 出处 |
|---|---|---|
| 网页基线（不拆包） | 842.38 MiB 压缩后，约 1.1 GB 未压缩 | `09_channels.md` 第九节、晨报 |
| 拆包后全本下载量 | 约 0.70~0.88 GB（估算，服务器能否再压没验证） | `WEB_PACKAGING.md` 风险表 |
| 文件形式 | `.br` 压缩的 loader、framework、wasm、data，加上很多 Addressables 包（LZ4，不再套 Brotli） | `tools/web_split/serve_web.py` |
| 更新方式 | 每版一个不可变目录；页面网址固定，否则玩家的网页存档会丢 | `09` 第八节、`WEB_PACKAGING.md` 第七步 |

下面的费用都按**一名玩家下完全部内容约 0.85 GB** 来算：1000 名约 850 GB，10 万名约 85 TB。浏览器缓存会让老玩家重开时少下一些；中途离开的玩家也下得少，所以这是偏高的估计。

**`.br` 文件服务器必须做对的三件事**（`serve_web.py` 就是照这个写的）：

1. `*.br` 文件的响应头带 `Content-Encoding: br`。
2. `Content-Type` 按真实类型给：`.wasm.br` 给 `application/wasm`，`.js.br` 给 `application/javascript`，`.data.br` 给 `application/octet-stream`。wasm 类型不对，浏览器就不能边下边编译。
3. 必须是 HTTPS。浏览器只在安全来源上接受 Brotli（Unity 手册，`WEB_PACKAGING.md` 已记）。

做不到这三件事的托管只能打开 Unity 的"解压回退"，用 JavaScript 解压，又慢又多占内存，正好是我们最怕的内存问题。

## 二、域名

### 1. 后缀怎么选

| 后缀 | 首年 / 续费（美元，Porkbun） | 优点 | 问题 |
|---|---|---|---|
| `.com` | 11.81 / 11.81 | 最可信，人人记得住；首年和续费同价；能在国内备案（以后需要时） | 好名字大多被占了 |
| `.cc` | 3.40 / 8.55 | 便宜；Cloudflare 能买（`09` 记的是首年和续费都 8 美元） | 钓鱼网站用得多，个别公司网络和过滤软件会多拦一下（判断，没查到具体名单）；能不能备案没查到 |
| `.dev` | 8.75 / 12.87 | 开发者感，和 `littleprince.dev` 同路 | **整个后缀在浏览器里强制 HTTPS**（HSTS 预载），这对我们没坏处，反正 Brotli 也要 HTTPS；能不能备案没查到 |
| `.org` | 7.98 / 11.84 | 看着正规 | 阿里云文档明说 `.org` 没有工信部批复，**不能备案** |
| `.games` | 8.24 / **30.38** | 名字贴切 | 首年便宜、续费贵三倍多，是陷阱 |
| `.game` | **309.47 / 340.37** | 名字最贴切 | 太贵，不建议 |
| `.fun`、`.xyz`、`.top` | 首年 1.6~2.6，续费 4.6~31 | 首年很便宜 | 续费跳涨或名声差，放在首发帖里显得不可信 |

价格来自 Porkbun 公开价格接口（2026-11-10 查询）。Cloudflare 按成本价卖，通常和这些数字差不多或更低，以结账页为准。

**会不会被墙：** 我没查到任何"按后缀整体封锁"的说法。国内的封锁是针对具体域名、IP 或 SNI 的。真正要避开的是**共用的平台子域名**：社区多次报告 `workers.dev` 在国内被 SNI 阻断，`pages.dev` 也有解析不到的报告（论坛帖，非官方）；`r2.dev` 官方本来就说只能开发用、有限速。所以**对外一律用自己的域名**，这三个子域名只留给自己测试。

### 2. 候选名字（RDAP 查询，2026-11-10 显示未注册）

"未注册"只代表查询那一刻，有的后缀可能是溢价域名，以注册商页面为准。

| 推荐顺序 | 域名 | 首年 / 续费 | 理由 |
|---|---|---|---|
| **1** | **`wonderfuloz.com`** | 11.81 / 11.81 | `.com` 最可信；名字来自 1900 年原著书名 *The Wonderful Wizard of Oz*，**和 1939 年电影片名拉开距离**，符合项目"只改编原著"的定位；国内输入法打英文也好拼。比 `.cc` 每年只贵约 3 美元 |
| 2 | `wizofoz.cc` | 3.40 / 8.55 | 用户 11-09 定过的名字，最便宜，短。缺点是 `.cc` 的名声，以及 `wizofoz` 读起来更像电影片名 *The Wizard of Oz* |
| 3 | `wonderfuloz.dev` | 8.75 / 12.87 | 想要开发者感就选它，强制 HTTPS 对我们没影响 |
| 4 | `wizofoz.dev` | 8.75 / 12.87 | `09` 里的备选 |
| 5 | `yellowbrickroadgame.com` | 11.81 / 11.81 | 和游戏名一致，但长，容易拼错 |

已被占：`wizofoz.com`、`wonderfulwizardofoz.com`、`yellowbrickroad.dev`、`yellowbrickroad.cc`、`ozroad.com`。

关于名字：*The Wizard of Oz* 的电影相关商标在华纳手里，原著本身是公有领域。用 `wonderfuloz` 更贴近原著书名，风险更低。这是我的判断，不是法律意见；`09` 第五节已经建议，如果收费就去问律师。

### 3. 去哪个注册商买

| 注册商 | 实名 | WHOIS 隐私 | 付款 | 适合 |
|---|---|---|---|---|
| **Cloudflare Registrar（推荐）** | 不需要身份证实名；联系信息必须真实（ICANN 规则） | 免费隐藏姓名、邮箱、地址；**省份和国家照样公开** | Visa、Mastercard、PayPal、银联等（`09` 已记）。国内发的卡能否成功没查到实例 | 和 R2、Pages 在一个账号里，DNS 也在这里，最省事；按成本价、不加价 |
| **Porkbun（备选）** | 不需要 | 免费 | 信用卡、PayPal、**支付宝**、Apple Pay 等 | Cloudflare 付不了款时用；买完把 NS 改到 Cloudflare 就行 |
| Namecheap | 不需要 | 免费 | 信用卡、PayPal（支付宝没查） | 和 Porkbun 差不多，没有理由优先 |
| 阿里云（万网） | **必须身份证实名**，否则域名会被锁 | 可开隐私保护，但真实身份登记在注册商和监管那边 | 支付宝 | 只有决定要在国内备案时才需要 |

**建议：** 先试 Cloudflare；付不了款就去 Porkbun 用支付宝买，再把 NS 指向 Cloudflare。除非将来决定备案，不用阿里云买。

## 三、托管方案比较

### 1. 总表

| 方案 | 1000 名玩家/月（约 850 GB） | 10 万名/月（约 85 TB） | `.br` 头能做对吗 | 单文件上限 | 国内速度 | 要备案 |
|---|---|---|---|---|---|---|
| **Cloudflare R2 + Pages** | **约 0 美元** | **约 0~10 美元**（只有请求费） | 能：上传时给对象设 `Content-Encoding`、`Content-Type`；加 `Cache-Control: no-transform` 防止 Cloudflare 改压缩 | R2 单对象到 5 TB 级别；**Cloudflare 免费版缓存上限 512 MB**，更大的文件不进缓存、直接从 R2 取；Pages 单文件 25 MiB、2 万个文件 | 免费版没有国内节点，走海外，**晚高峰会慢**，需实测 | 不需要 |
| GitHub Pages | 不行 | 不行 | **不能**设响应头，只能开解压回退 | 站点 1 GB，git 单文件 100 MB | 国内时好时坏 | 不需要 |
| itch.io 网页版 | 0 | 0 | 能：`.br` 结尾自动加 `Content-Encoding: br` | 单文件 200 MB、合计 500 MB、1000 个文件 | 没实测 | 不需要 |
| Netlify | 约 110 美元 | 约 1.1 万美元 | 能（`_headers` 文件） | 静态文件超过 10 MB 支持不好（论坛说法） | 海外节点 | 不需要 |
| Vercel | Hobby 超额（100 GB 封顶）；Pro 约 20 美元 | 约 1.27 万美元 | 能（`vercel.json`） | 没查到 | 海外节点 | 不需要 |
| 阿里云/腾讯云 内地 OSS + CDN | 约 200 元（约 28 美元） | 约 1.9 万元（约 2600 美元） | 能（对象元数据） | 不是问题 | **最快** | **必须**，见第四节 |
| 阿里云 OSS 香港（直出） | 约 90 美元 | 约 1 万美元 | 能 | 不是问题 | 较快，比海外稳定 | 不需要 |
| VPS（如 Hetzner） | 几欧元，流量在套餐内 | 带宽成瓶颈，一台撑不住 | 能（nginx 配置） | 无 | 欧洲机房到国内慢；CN2 线路快但流量少、贵（经验判断，未查价） | 境外不需要 |

### 2. 每行的算法和依据

- **R2：** 出站流量免费；每月 10 GB 存储、100 万次写、1000 万次读免费，超出后存储 0.015 美元/GB·月，读 0.36 美元/百万次。拆包后假设每名玩家约 300 次请求（估算），10 万名约 3000 万次，就算全部没命中缓存，超出的 2000 万次也只要约 7.2 美元。保留三个版本约 3 GB，加上 Windows 压缩包 0.88 GB，都在免费存储里。
- **Netlify：** 新的积分制，带宽 20 积分/GB；Pro 每月 20 美元含 3000 积分，加购 1500 积分 10 美元。850 GB 需要 1.7 万积分，约 20 + 93 = 113 美元。
- **Vercel：** Hobby 每月 100 GB，不能加购，而且只限个人非商业；Pro 20 美元含 1 TB，超出 0.15 美元/GB 起。
- **GitHub Pages：** 每月软上限 100 GB，约 120 名玩家就超了；站点 1 GB 也装不下"每版一个目录"。`06` 已经把它降为备份，这里结论不变。
- **itch：** 限额是官方文档原文（`06` 当时打不开，这次读到了）。基线 842 MB 超出 500 MB 合计上限；更要紧的是 `09` 第六节说的**每次更新换路径、网页存档丢失**。itch 页面适合放 Windows 下载和"在浏览器里玩"的链接。
- **阿里云内地 CDN：** 内地流量阶梯价 0~10 TB 0.24 元/GB、10~50 TB 0.23 元、50~100 TB 0.21 元（第三方整理的 2026 价格表，官方页没直接读到单价，做预算前去控制台核对）。
- **阿里云 OSS 香港：** 每月前 100 GB 免费，之后 0.118 美元/GB（`09` 已记）。

### 3. R2 上 Content-Encoding 的要点（上线前要实测）

- Cloudflare 官方说：源站带了 `content-encoding`、访客浏览器支持这种算法、没开会改内容的功能时，**原样转发压缩**。会改内容的功能（Rocket Loader、Polish、Automatic HTTPS Rewrites）要**关掉**，否则 Cloudflare 会先解压再重压。
- 源站回 `Cache-Control: no-transform` 时，Cloudflare 不改压缩，`Content-Length` 也原样传。所以 `.br` 对象建议的元数据是：
  - `Content-Encoding: br`
  - `Content-Type: application/wasm`（或 `application/javascript`、`application/octet-stream`）
  - `Cache-Control: public, max-age=31536000, immutable, no-transform`（版本目录不可变，所以可以缓存一年）
- R2 的 S3 接口会把上传时给的 `Content-Encoding`、`Content-Type`、`Cache-Control` 存成对象元数据。官方只写明 gzip 的行为，**`br` 经过自定义域名的效果没查到明确说法**，必须在上线前用 `curl -H "Accept-Encoding: br" -I` 看响应头，再用浏览器真玩一次。
- 页面 `index.html` 放在 Pages（单文件 25 MiB 以内），大文件放 R2，两边不同子域名时，R2 存储桶要配 CORS。这正好对应 `WEB_PACKAGING.md` 第七步要测的"跨域、压缩头、ETag、版本目录"。
- **页面网址定下来就不要再改**（比如 `https://wonderfuloz.com/play/`），以后只换 R2 里的版本目录，玩家的存档就不会丢。

### 4. Cloudflare 能不能这样免费用

Cloudflare 的服务条款以前限制"用 CDN 分发大量视频或大文件"，后来改成这类内容要放在 R2、Stream 等专门产品上，R2 本身就是为这种用法设计的，所以我们把大文件放 R2 是对的。**这条是我的记忆，这次条款页直连和代理都打不开，没复核**；开账号时在条款页找"R2"那段确认一下。

## 四、国内玩家

**不备案的情况（推荐的现状）：**

- Cloudflare 免费版**没有中国大陆节点**，国内玩家会连到海外节点（通常是美国西部或亚洲其他地方），延迟高，晚 8 点到 11 点最差。中国网络只给企业版，还要求有 ICP 备案（Cloudflare 官方）。
- 网上能找到的测速大多是个人博客或竞争对手的营销页，没有可信的数字。**我们自己没测过，你平时开着 VPN，看到的也不是国内玩家的速度。** 拆包后首次进入只下主包，等待会比整包短很多，这一点对国内玩家最有帮助。
- 被墙风险：用自己的域名 + Cloudflare 一般能打开；不要对外用 `workers.dev`、`pages.dev`、`r2.dev`。Cloudflare 的个别 IP 段偶尔会被干扰，这种情况我们管不了，只能靠香港镜像兜底。

**要备案的话需要什么：**

| 条件 | 说明 |
|---|---|
| 国内服务器 | 阿里云的说法是要有阿里云**中国内地**节点的服务器；海外和香港服务器不需要也不能备案 |
| 域名 | 后缀要有工信部批复（`.com` 可以，`.org` 不行，`.cc`、`.dev` 没查到结论），域名要在国内注册商做实名 |
| 个人身份 | 身份证、手机号短信核验，期间注册商或管局可能打电话核实 |
| 时间 | 阿里云初审 1~2 个工作日，管局审核 1~20 个工作日，不能加急；华为云写整体约 1~22 个工作日 |
| 备案后 | 开通 30 日内还要做**公安联网备案** |
| 内容 | 网页游戏可能还涉及文网文和版号这类前置审批，个人主体很难走通（`09` 第十节已写，**没查到权威结论，不是法律意见**） |

**我的建议：现在不备案。** 备案要换到国内服务器，要实名，还会把"面向国内运营"的合规问题摆到台面上；而我们的玩家主要先从海外渠道来。`09` 第十节说的先问律师，这一条仍然有效。国内速度真的不够时，加**阿里云 OSS 香港**镜像（不用备案），加载页按测速自动选，存档跟着页面网址走，不受影响。

## 五、隐私和公开身份

公开身份只有 `ycdjry` 和 `@雷霆俊叶`。私人姓名、私人 GitHub 名和 Gmail 地址不能出现在任何公开记录里。

| 地方 | 会公开什么 | 怎么做 |
|---|---|---|
| WHOIS（域名注册信息） | Cloudflare 和 Porkbun 免费隐藏姓名、邮箱、地址；**省份和国家会公开** | 买完马上用 `whois 域名` 或 lookup.icann.org 查一次，确认姓名和邮箱显示为 `Data Redacted` 或代理信息。"组织"字段**留空**或填 `ycdjry`，不要填真名 |
| 注册信息本身 | ICANN 规定联系信息要真实，不能编造 | 如实填写，靠隐私保护隐藏；不要为了隐私填假名，那样会有域名被收回的风险 |
| Pages 项目名、R2 存储桶名 | `xxx.pages.dev` 的子域名是公开的，存储桶名可能出现在网址里 | 用 `wonderfuloz`、`ybr-web` 这类名字，不要带任何私人账户名 |
| HTTPS 证书 | 证书透明日志公开**域名和子域名** | 子域名只用 `www`、`play`、`cdn` 这类，不放个人信息 |
| 账号邮箱 | Cloudflare、Porkbun 的登录邮箱不公开 | 用哪个邮箱开账号你来定；它不会出现在 WHOIS 里，但要确认隐私保护开着 |
| 网页包 | 文件和元数据 | 上线前照 CLAUDE.md 的规定，检索整个构建里有没有私人账户名和 Gmail 地址（晨报说两个测试包都是 0），**每次上传前都查一次** |
| GitHub | 如果以后用 GitHub 放任何东西 | 只用 `ycdjry` 账号，不用私人账户 |

## 六、最终推荐

**组合：**

1. **域名：** `wonderfuloz.com`（第二选择 `wizofoz.cc`），在 **Cloudflare Registrar** 买，开 WHOIS 隐私；付不了款就去 Porkbun 用支付宝买，再把 NS 改到 Cloudflare。
2. **网页：** `https://wonderfuloz.com/play/` 放在 **Cloudflare Pages**（只放 `index.html` 和小文件），游戏数据放在 **R2**，用 `cdn.wonderfuloz.com` 这个自定义域名，每版一个目录，比如 `/v1/`、`/v2/`。
3. **Windows 下载：** 压缩包放 R2 也免费；itch 页面放下载和"在浏览器里玩"的链接，Steam 照 `09` 的计划第二波上。
4. **国内：** 先不备案，关 VPN 实测；不够快再加阿里云 OSS 香港镜像，加之前先问律师（`09` 第十节）。
5. **预算：** 域名每年约 12 美元（`.cc` 约 9 美元）；托管 1000 名玩家约 0 美元、10 万名约 0~10 美元/月。

**你要自己动手的步骤**（账号、付款、登录都只能你来做）：

1. 定域名：`wonderfuloz.com` 还是 `wizofoz.cc`，或者告诉我别的想法，我再查。
2. 注册 Cloudflare 账号，开**两步验证**。
3. 在 Cloudflare Registrar 买域名，联系信息如实填，"组织"留空或填 `ycdjry`。付不了款就换 Porkbun（支付宝）。
4. 买完查一次 WHOIS，确认姓名、邮箱都被隐藏，把截图或结果发给我。
5. 在 Cloudflare 开通 R2（可能要绑付款方式），建一个存储桶，名字不带私人信息。
6. 建一个 **R2 API 令牌**，权限只给这个存储桶的读写。令牌**由你自己保存**，配置到上传脚本的环境变量里，不要发在聊天里。
7. 给存储桶绑定自定义域名 `cdn.你的域名`；在域名设置里**关掉** Rocket Loader、Polish、Automatic HTTPS Rewrites。
8. 建 Pages 项目，绑定 `你的域名`（或 `play.你的域名`）。
9. 告诉我做完了。之后由 Claude 写上传脚本（按文件后缀设好 `Content-Encoding`、`Content-Type`、`Cache-Control`、CORS），先传一个约 100 MB 的测试文件，用 `curl` 查响应头。
10. **关掉 VPN** 下载那个测试文件一次，再用 itdog 或 17CE 看三大运营商的速度，晚 9 点左右再测一次。把结果告诉总指挥，决定要不要香港镜像。
11. 真包上传后在真浏览器里走一遍 `WEB_PACKAGING.md` 第七步：压缩头、跨域、发两个版本确认存档还在。

**要注意的风险：**

- R2 经过自定义域名时 `br` 的头是否原样传，**没有官方明确说法**，第 9 步必须实测。不行的话退路是打开 Unity 的解压回退（慢、多占内存），或改用 Workers 自己发响应头。
- 国内速度完全没测，第 10 步之前别在国内平台宣传"秒开"。
- Cloudflare 条款那条没能复核（第三节第 4 点）。

## 来源（查询日期 2026-11-10）

- [Cloudflare R2 价格](https://developers.cloudflare.com/r2/pricing/)
- [Cloudflare Pages 限制](https://developers.cloudflare.com/pages/platform/limits/)（25 MiB/文件，免费版 2 万个文件）
- [Cloudflare 默认缓存行为](https://developers.cloudflare.com/cache/concepts/default-cache-behavior/)（免费版可缓存文件上限 512 MB）
- [Cloudflare 内容压缩](https://developers.cloudflare.com/speed/optimization/content/compression/)（源站压缩的转发规则、`no-transform`）
- [R2 S3 扩展：对象元数据](https://developers.cloudflare.com/r2/api/s3/extensions/)、[R2 更新日志（gzip 的 Content-Encoding）](https://developers.cloudflare.com/r2/platform/release-notes/)
- [Cloudflare 中国网络](https://developers.cloudflare.com/china-network/index.md)（企业版专用，需 ICP 备案）
- [Cloudflare Registrar：WHOIS 隐藏](https://developers.cloudflare.com/registrar/account-options/whois-redaction/)
- [Cloudflare 应用服务条款](https://www.cloudflare.com/service-specific-terms-application-services/)（本次没打开）
- [itch.io HTML5 文档](https://itch.io/docs/creators/html5)（500 MB、200 MB、1000 个文件；`.br` 自动加头）
- [GitHub Pages 限制](https://docs.github.com/en/pages/getting-started-with-github-pages/github-pages-limits)
- [Vercel 价格](https://vercel.com/pricing)、[Netlify 价格](https://www.netlify.com/pricing/)、[Netlify 论坛：大文件](https://answers.netlify.com/t/what-is-the-maximum-allowed-object-size/145182/2)
- [Hetzner Cloud](https://www.hetzner.com/cloud/)
- Porkbun 公开价格接口 `https://api.porkbun.com/api/json/v3/pricing/get`（2026-11-10 调用）、[Porkbun 付款方式](https://porkbun.com/support/payment_options)
- 域名是否注册：[rdap.org](https://rdap.org/) 逐个查询（404 = 未注册）
- [Chromium HSTS 预载表](https://github.com/chromium/chromium/blob/main/net/http/transport_security_state_static.json)（`dev`、`app`、`page` 整个后缀强制 HTTPS）
- [阿里云 CDN 计费规则](https://help.aliyun.com/zh/cdn/product-overview/billing-rules-of-basic-services)、[第三方整理的阿里云 CDN 价格表](https://developer.aliyun.com/article/1715952)
- [阿里云 ICP 备案流程](https://help.aliyun.com/zh/icp-filing/access-to-the-registration-process)、[管局审核](https://help.aliyun.com/zh/icp-filing/basic-icp-service/user-guide/administration-review)、[域名准备与核验（`.org` 不能备案）](https://help.aliyun.com/zh/icp-filing/basic-icp-service/user-guide/prepare-and-check-the-domain-name)、[华为云备案时长](https://support.huaweicloud.com/usermanual-icp/zh-cn_topic_0000002127712329.html)
- 国内访问：[workers.dev 被 SNI 阻断（GitHub issue）](https://www.github.com/Crossbell-Box/xLog/issues/1795)、[pages.dev 解析不到（社区）](https://www.answeroverflow.com/m/1400658858334093344)、[免费版晚间加载慢（个人博客）](https://qiulaidongfeng.github.io/en/my-experience-with-cloudflare-argo-smart-routing---greatly-improving-access-speed-in-chinese-mainland)、[Cloudflare 与中国（说明页）](https://chinaready.pages.dev/insights/cloudflare-and-china-what-works)
- 其余（Cloudflare 付款方式、阿里云域名实名、OSS 香港价格、r2.dev 限速）见 `09_channels.md` 来源列表
