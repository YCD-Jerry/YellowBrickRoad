# 手机浏览器横屏版：可行性探讨（2026-11-10）

> **2026-11-10 第二版：** 按用户反馈去掉备案，加国产安卓自带浏览器（1.3 节）和按机型自动调画质（3.4 节）。
>
> **范围：** 只做探讨，没改 `Assets/`，没启动 Unity，没有构建，没有在真机上测。文中标“查到”的有来源链接；标“读代码”的给了文件和行号；标“估算”的是推算，要真机数字校正。来源一律放在句末括号里，汇总见第 9 节。

## 结论（先看这里）

**能不能做：能做，但有条件。** 图形接口已经不是障碍：iOS 26 的 Safari 和安卓 Chrome 都已默认开 WebGPU，WebGL2 兜底覆盖更广。**真正卡住的是内存。** 现在的整包（data 文件未压缩 1060 MB，Unity 运行时把它整个留在浏览器内存里）在 iPhone 上几乎肯定会被系统杀掉页面。手机版必须等按章加载的拆包做完（`docs/WEB_PACKAGING.md` 第 2~6 步），并且要有一个只给手机的轻量档（贴图上限、植被密度、后处理）。

**哪些手机能玩（估算，要真机确认）：**

| 档位 | 机型 | 图形接口 | 预期 |
|---|---|---|---|
| 目标档 | iPhone 15 Pro 及以后（8 GB 内存），iOS 26+ | WebGPU，失败退 WebGL2 | 拆包后有希望，30 帧 |
| 目标档 | 安卓旗舰和中高端：骁龙 8 系、7 Gen 3，天玑 8000/9000 系，8 GB 内存以上，Android 12+，Chrome 121+ | WebGPU | 拆包后有希望，30 帧 |
| 也许能进 | 6 GB 内存的 iPhone（iPhone 13~15 标准版），iOS 26 | 同上 | 内存最紧，大概率要更低的贴图上限 |
| 不支持 | iOS 25 及以下的 iPhone（无 WebGPU，只有 WebGL2）；4 GB 内存的手机；安卓无 Vulkan 1.1 的机器（约 15%，只剩 WebGL2） | | 进主菜单都可能被杀 |
| 未知 | 国产安卓手机自带浏览器（小米、华为、荣耀、OPPO、vivo）、夸克、UC、微信 | 内核多在 Chromium 115~146 之间，WebGPU 有没有开要实测 | 见 1.3 节；自带浏览器要当成主要对象来测，不是边角 |

**用户决定（2026-11-10）：** 「备案啥的先不用管，就正常连接就行」；国产安卓手机自带的浏览器要考虑；手机画面要按机型、显卡、内存预算智能调控。按这三条，本文去掉了备案内容，加了 1.3 节的自带浏览器表和 3.4 节的自动画质方案。

**最大风险（按严重程度）：**

1. **iOS 内存上限没有官方数字。** Unity 工程师在官方 WebGPU 帖子里说 iOS 给的内存“相当小”，内存一高就杀 WASM 页面（[Unity 论坛 2026-01~02](https://discussions.unity.com/t/early-access-to-the-new-webgpu-backend/933493?page=26)）。按 `WEB_PACKAGING.md` 的估算，拆包后第八章的堆峰值仍有 900~1100 MB，对 iPhone 来说太高。**手机版的成败取决于能不能把单次峰值压到约 600~700 MB（估算的安全线，真机定）。**
2. **Unity 6.3 的 WebGPU 还标着“实验”**（[Unity 6.3 手册](https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/webgl/develop/graphics/web-gpu)），iOS 26 上有 WebGPU 游戏画布闪烁的未解决 bug（[WebKit bug 301627](https://bugs.webkit.org/show_bug.cgi?id=301627)）。我们的自定义着色器（风草、水）在手机 WebGPU 上没人验证过。
3. **iPhone 不能真全屏，也不能锁横屏**（[caniuse fullscreen](https://caniuse.com/fullscreen)、[caniuse orientation.lock](https://caniuse.com/mdn-api_screenorientation_lock)）。只能靠“添加到主屏幕”和“请横过来”的提示。
4. **现有的镜头代码在手机上转不动。** 自由镜头只在鼠标被锁定时才读输入（`CameraLookDriver.cs:91`、`CursorController.IsLocked`），手机没有指针锁定。这是硬性要改的共享脚本，因为“玩家必须随时能自由看”。
5. **国产手机自带浏览器是一片空白。** 只查到一份社区统计的内核版本（小米 M135、OPPO M115、vivo M146、夸克 M144、华为 M144），没有一家有 WebGPU 和内存的实测。OPPO 的 M115 低于 Chrome 在安卓上开 WebGPU 的 121，大概率只有 WebGL2。所以**画质必须自动适应**：同一部手机换个浏览器，可能从 WebGPU 掉到 WebGL2（3.4 节）。

**建议的第一步（半天，不写游戏代码）：** ① 做一个几十 KB 的**探测页**（纯 HTML，不是 Unity），在每台手机的每个浏览器里打开一次，自动记下：UA 和 `userAgentData`、有没有 `navigator.gpu` 和 `adapter.info`、WebGL2 能否创建和 GPU 型号、`deviceMemory`、全屏后能否锁横屏、WASM 内存最多能涨到多大。这比查资料快，第 1.3 节的空白靠它补，第 3.4 节的分档表也从它的数据里来。② 再用现有的快速测试包在真机上探底。把 `Builds/Web` 放到一个 **HTTPS** 地址（WebGPU 只在安全上下文里可用，手机用局域网 IP 打开 `http://` 会只剩 WebGL2，见 [MDN WebGPU API](https://developer.mozilla.org/en-US/docs/Web/API/WebGPU_API)），用户拿一台 iPhone 和一台安卓，在加载页点“仍然加载”，记三件事：走到哪一步被杀或报错、走的是 WebGPU 还是 WebGL2、到得了主菜单的话帧率多少。**被杀本身就是有用的数字。** 然后再做第 7 节的最小原型（只含序章和第一章，加触屏操作）。

---

## 1. 运行可行性

### 1.1 图形接口

- **iOS：** Safari 26.0 起在 iOS、iPadOS 上默认开 WebGPU，WebKit 点名 Unity 是能良好运行的引擎之一（[WebKit：Safari 26.0](https://webkit.org/blog/17333/webkit-features-in-safari-26-0/)）。17.4~18.x 里是默认关闭（[caniuse webgpu](https://caniuse.com/webgpu)）。WebGL2 从 iOS 15 起支持（[caniuse webgl2](https://caniuse.com/webgl2)）。
- **iOS 上所有浏览器都是 WebKit**，Chrome、夸克、微信在 iPhone 上的能力和同版本 Safari 一样（苹果的规定；论坛佐证见 [Unity 论坛](https://discussions.unity.com/t/early-access-to-the-new-webgpu-backend/933493?page=22)）。所以 iPhone 上真正的门槛是 **iOS 版本**，不是浏览器。
- **安卓 Chrome：** Chrome 121 起默认开 WebGPU，要求 Android 12+ 且 GPU 是高通或 ARM（[Chrome 121](https://developer.chrome.com/blog/new-in-webgpu-121)、[WebGPU 概览](https://developer.chrome.com/docs/web-platform/webgpu/overview)）。约 15% 的安卓用户没有 Vulkan 1.1（[Chrome 139](https://developer.chrome.com/blog/new-in-webgpu-139)），这些机器只有 WebGL2。基于 OpenGL ES 的兼容模式还是实验性的（[Chrome 135](https://developer.chrome.com/blog/new-in-webgpu-135)、[Chrome 146](https://developer.chrome.com/blog/new-in-webgpu-146)）。
- **三星浏览器：** 24 或 25 版起支持 WebGPU（[caniuse](https://caniuse.com/webgpu)）。
- **我们的构建：** `WebBuild.cs:98` 已经是 WebGPU 优先、`OpenGLES3`（WebGL2）兜底，这一条手机上不用改。加载页 `index.html:313` 的软件渲染检测在手机上会被跳过（`:344` 手机先走单独分支），不冲突（读代码）。

### 1.2 Unity 的官方立场

- Unity 6 支持的手机浏览器：iOS Safari 15+、安卓 Chrome 58+（[浏览器兼容性](https://docs.unity.com/en-us/engine/current/manual/platform-specific/webgl/intro/browsercompatibility)）。这只是“能跑起来”的门槛，不保证大游戏。
- 6.3 的 WebGPU 是实验状态，没有点名手机（见上）。6.6 的限制页已不写“实验”，并列出 Safari 缺部分贴图格式，**不支持动态分辨率**，不支持同步回读 GPU（[6.6 WebGPU 限制](https://docs.unity.com/en-us/engine/6000.6/manual/platform-specific/webgl/develop/graphics/web-gpu/limitations)）。**手机版如果卡在 WebGPU 的 bug 上，升级到 6.6 是一个选项，但那是全工程的大事，要总指挥和用户定。**
- `Application.isMobilePlatform` 在网页上不可靠，iPad 上会返回 false（[脚本手册](https://docs.unity3d.com/cn/2023.2/ScriptReference/Application-isMobilePlatform.html)、[论坛](https://discussions.unity.com/t/detect-mobile-client-in-webgl/231253)）。要用一个小 `.jslib` 问浏览器（触摸点数、`pointer: coarse`）。

### 1.3 中国的浏览器

| 浏览器 | 内核 | WebGPU | WebGL2 | 来源 |
|---|---|---|---|---|
| 微信（安卓） | XWeb，基于 Chromium；开发版已预告 111~142 各版，旧的正式版基于 78/86/107/111/116。UA 里有 `XWEB/…` | **查不到**，要真机测 | 应该有（Chromium 内核） | [微信社区 1](https://developers.weixin.qq.com/community/develop/doc/000c6044988bf05d07b1917206b401)、[微信社区 2](https://developers.weixin.qq.com/community/develop/doc/0002cc182483c0ac49b09eef666800) |
| 微信（iPhone） | WKWebView（iOS 规定） | 跟 iOS 版本走，WKWebView 里是否开着未查实 | 有 | 同 1.1 |
| 华为（鸿蒙 ArkWeb） | HarmonyOS 4.1~5.1 是 Chromium 114，6.0 是 132 | **查不到** | 应该有 | [华为开发者文档](https://developer.huawei.com/consumer/en/doc/harmonyos-guides/web-component-overview) |
| UC 15.5、QQ 14.9、百度 13.52（caniuse 口径） | UC 自称“U4 + Chromium 双核”，社区统计 M123 | 不支持（caniuse） | 支持 | [caniuse webgpu](https://caniuse.com/webgpu)、[caniuse webgl2](https://caniuse.com/webgl2)、[UC 官网](https://m-uc.com.cn/)、[掘金 2026-11](https://juejin.cn/post/7702863198185390131) |

**国产安卓手机自带浏览器（用户 2026-11-10 要求考虑）：**

内核版本都来自同一份掘金社区统计（2026-07 和 2026-11 两版，[11 月](https://juejin.cn/post/7702863198185390131)、[7 月](https://juejin.cn/post/7697525851626356745)），不是厂商公告，原文没能打开核对，只看到搜索摘要。“可能有 WebGPU”是按内核推的：Chrome 在安卓上 121 起默认开 WebGPU，要 Android 12+ 和高通或 ARM 的 GPU（[Chrome 121](https://developer.chrome.com/blog/new-in-webgpu-121)），厂商可以自己关掉。

| 浏览器 | 内核（社区统计） | UA 里怎么认 | WebGPU（推断） | WebGL2（推断） | 其他 |
|---|---|---|---|---|---|
| 小米 / 澎湃 OS | M135 | `XiaoMi/MiuiBrowser/`（[DeviceAtlas](https://deviceatlas.com/blog/2025-list-mobile-browser-user-agent-strings)） | 可能有 | 有 | 一篇旧博客说进全屏会自动转横屏（[CSDN，日期不明](https://blog.csdn.net/seek_yang/article/details/129710351)） |
| 华为浏览器（鸿蒙 ArkWeb） | 官方表：4.1~5.1 是 M114，6.0 默认 M132，7.0 默认 M144（[OpenHarmony 文档](https://gitcode.com/openharmony/docs/blob/master/en/application-dev/web/web-component-overview.md)）；统计 M144 | `OpenHarmony`、`ArkWeb`、`HuaweiBrowser`，**没有 “Android”**（[默认 UA](https://gitcode.com/openharmony/docs/blob/master/en/application-dev/web/web-default-userAgent.md)） | 6.0 以上可能有；4.x~5.x（M114）大概率没有 | 有 | **现有加载页按 `Android` 判断手机（`index.html:344`），鸿蒙 NEXT 会被当成电脑**，要补 `OpenHarmony` |
| 荣耀（MagicOS） | **查不到** | 查不到 | 未知 | 未知 | |
| OPPO / 一加 / realme（HeyTap） | M115（两次统计没变） | `HeyTapBrowser/`（[DeviceAtlas](https://deviceatlas.com/blog/mobile-browser-user-agent-strings)） | **大概率没有**（低于 121） | 有 | 内核旧，内存风险更大 |
| vivo / iQOO | M131 → M146 | `VivoBrowser`（同上） | 可能有 | 有 | |
| 夸克 | M144 | 未核实，通常带 `Quark/` | 可能有 | 有 | 自称定制 Chromium（[CSDN 旧文](https://blog.csdn.net/wuliyouMaozhi/article/details/126573570)） |

- **份额：** StatCounter 中国手机端 2026 年 6~7 月：Chrome 约 53~55%、Safari 约 24~25%、UC 约 9%；另有一项 “Android” 约 10.7%（5 月），很可能就是各家自带浏览器（[StatCounter 手机](https://gs.statcounter.com/browser-market-share/mobile/china)、[手机+平板](https://gs.statcounter.com/browser-market-share/mobile-tablet/china)，只看到摘要）。国产浏览器的 UA 大多带 “Chrome”，很可能被算进了 Chrome，所以自带浏览器的真实份额应比 10% 高。StatCounter 在中国的样本代表性有限。
- **横屏锁定：** 标准做法是先由点击进全屏再锁（[MDN](https://developer.mozilla.org/zh-CN/docs/Web/API/Screen/lockOrientation)）。旧博客说微信和 QQ 浏览器锁不住、华为浏览器可以（[博客园，约 2020](https://www.cnblogs.com/dlm17/p/12345407.html)）。阅读模式、广告浮层、强改全屏这些查不到可靠资料。
- **内存：** 2020~21 年安卓 Chromium 系浏览器 WASM 堆过 256 MB 就分配失败，原因是当时 32 位（[Unity 问题单](https://issuetracker.unity3d.com/issues/webgl-android-memory-growth-above-256mb-causes-could-not-allocate-errors-in-chromium-based-browsers)）。内核旧的自带浏览器要在探测页里实测能涨到多大。
- **怎么对待：** 自带浏览器不能只靠“请用 Chrome 打开”打发，因为很多国产手机没有装 Chrome。做法是**不按浏览器分对错，按探测到的能力选档**（3.4 节）：有 WebGPU 走 WebGPU，没有就走 WebGL2 和更低一档；内存测出来不够的，在加载前就明说“这个浏览器内存不够，换一个试试”，并列出本机上测过能玩的浏览器。
- **微信：** 安卓 XWeb 和 iPhone 的 WKWebView 都要测。第一版在微信里提示“点右上角，在浏览器中打开”，但不禁止继续。微信可能拦截它不认识的域名，只查到第三方整理（[腾讯云社区](https://cloud.tencent.com/developer/information/%E5%BE%AE%E4%BF%A1%E5%9F%9F%E5%90%8D%E6%8B%A6%E6%88%AA%E8%B7%B3%E8%BD%AC-video)），先测再说。微信小游戏（`wx.getGPU()` 只在安卓上有，[微信文档](https://developers.weixin.qq.com/minigame/dev/api/render/gpu/wx.getGPU.html)）是另一条路，不在这次范围里。
- **备案：** 用户定先不管，正常连接即可。

## 2. 内存：包能不能装进去

### 2.1 查到的事实

- **data 文件整个留在内存里：** Unity 把 `.data` 解到 Emscripten 的内存文件系统，游戏运行期间浏览器一直留着未压缩的数据。手册建议用 AssetBundle：包直接下进 Unity 堆，不用的可以卸载（[Memory in Unity Web 6.3](https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/webgl/develop/memory)）。
- **堆上限：** 最大 4 GB；扩容时浏览器分配不到连续内存就可能崩溃；手机上建议把初始大小设成游戏常用的堆大小（同上）。我们现在 `webGLInitialMemorySize: 32`、`webGLMaximumMemorySize: 2048`、`webGLMemoryGrowthMode: 2`（`ProjectSettings.asset:828-830`，读代码），手机上从 32 MB 一路扩容正是手册警告的情况。
- **iOS 没有公开的每页上限。** Unity 工程师说 iOS 给得“相当小”，上限调到 4 GB 也没用，“越大 iOS 越不喜欢你”；同帖有开发者用 6.3.4f1 说约 2 GB 是实际天花板（[Unity 论坛 2026](https://discussions.unity.com/t/early-access-to-the-new-webgpu-backend/933493?page=26)）。更早的报告是 4 GB 内存的 iPhone 上约 500 MB 就被杀，Safari 直接重载页面不报错（[Unity 论坛，较旧](https://discussions.unity.com/t/webgl-deliver-for-all-platforms-including-iphones-930374/930374)）。
- **安卓：** 桌面 Chrome 支持 4 GB 的 WASM 内存（[V8 博客](https://v8.dev/blog/4gb-wasm-memory)）；安卓当前的每页上限查不到。约 2020 年的报告是 32 位 Chrome 卡在 256 MB（[Unity 论坛，旧](https://discussions.unity.com/t/android-chromium-unable-to-grow-allocated-memory-above-256mb-confirmed/818820)），现在的 64 位 Chrome 应已不受此限，未核实。
- **缓存：** Safari 每个站点最多可用磁盘的 60%（在 Safari 里）或 15%（在别的 App 里，例如微信），空间紧或长期不用会被清（[WebKit 存储策略](https://webkit.org/blog/14403/updates-to-storage-policy/)）。Safari 在 iframe 里不支持 IndexedDB（[Unity 兼容性页](https://docs.unity.com/en-us/engine/current/manual/platform-specific/webgl/intro/browsercompatibility)），所以**不能嵌在别人的页面（如 itch.io 的 iframe）里给 iPhone 玩**，要独立页面。

### 2.2 我们的数字（来自 `WEB_PACKAGING.md`，估算）

| 情况 | 内存占用 | 手机上 |
|---|---|---|
| 现在的整包 | data 1060.5 MB 常驻 + 场景对象 + GPU | iPhone 不可能；安卓旗舰也很悬 |
| 拆包后第一包（主菜单） | 原样约 72~244 MB（看第一包做到第几项） | 可以 |
| 拆包后大地图三块常驻 | 约 296~307 MB | 安卓可以；iPhone 要实测 |
| 拆包后第七章 | 410 MB 起 | iPhone 紧 |
| 拆包后第八章 | 堆峰值约 900~1100 MB | **iPhone 不行**；安卓旗舰要实测 |

**另外要加：** GPU 显存（贴图、阴影图、渲染目标）在手机上和内存是同一块；音频解码后会变大（未测）；WebGPU 本身的开销。

### 2.3 要压到多少才安全

**估算的安全线：iPhone 单次峰值（整个页面）约 600~700 MB，安卓 8 GB 机约 1 GB。** 这个数没有官方依据，是按上面的论坛报告往保守里取的，第一步真机探底后改。要做到这个数，除了拆包（`WEB_PACKAGING.md` 第 2~6 步），手机版还要：

1. **手机专用贴图上限**（例如 1024，大图 2048），只在手机档生效。这降低画质，但用户说过“网页版可用轻量档”（TEAM §9，2026-11-02），Windows 和 Steam 不受影响。**由总指挥和用户定。**
2. **第八章拆细：** 回城（`city` 253 MB）和第八章独占部分不要同时在内存；主菜单叠加层关掉时回收（`WEB_PACKAGING.md` 已列为第二步）。
3. **音频：** 手机上改成流式或低码率，避免整段解码。
4. **初始堆设成实测的常用大小**，少扩容（手册建议）。
5. 网格的 CPU 副本：网页上网格没有压缩顶点（比 Windows 大 24%，`WEB_PACKAGING.md` 第 1 节），手机上更要查明。

## 3. 画质和性能

### 3.1 现状（读代码）

网页构建已经用的是 `Mobile` 画质档（`QualitySettings.asset:131` 网页默认第 0 档），对应 `Assets/Settings/Mobile_RPAsset.asset`：

| 设置 | 现值 | 手机上的问题 |
|---|---|---|
| 渲染缩放 | 0.8 | 手机 devicePixelRatio 是 3，0.8 仍是约 2000×940 的内部分辨率，太高 |
| 主光阴影 | 1024，距离 50 m，1 级，硬阴影 | 距离偏远 |
| HDR | 开 | 手机带宽吃紧 |
| MSAA | 关 | 好 |
| 深度图、不透明图 | 都开 | 手机分块 GPU 上要多一次拷贝；只有 `OzWater`、`OzRiver`、`OzLightShaft` 三个着色器用它们（读代码） |
| 后处理（各章 Volume） | Bloom、景深、色调映射、暗角、颜色调整、分离色调 | 景深最贵 |
| LOD 偏移 | 1（PC 是 3） | 可以再低 |
| 草 | `GrassField` 密 9 / 疏 3 每平方米（`GrassField.cs:40-41`） | 风草顶点动画，密度要打折 |

### 3.2 帧率估计

**没有查到 Unity URP 网页游戏在手机上的可靠测速。** 原生安卓 URP 在红米 Note 10 上约 20 帧（[Unity 论坛，原生，非网页](https://discussions.unity.com/t/unity-6-android-urp-baseline-frametime-50ms-20-fps/1566399)）。骁龙 7 Gen 3（Adreno 720，约 1 TFLOPS）和天玑 8300（Mali-G615，约 2.1 TFLOPS）都满足 Chrome 的 WebGPU 要求（[91mobiles，第三方](https://www.91mobiles.com/processor/qualcomm-snapdragon-7-gen-3-vs-mediatek-dimensity-8300-ultra)）。

**我的估算（没有数据支撑，只作计划用）：** 现在的 Mobile 档原样在中高端手机上大概 15~25 帧，第四章森林和第六章翡翠城最差。按 3.3 节降档后，目标是旗舰 30 帧稳定、中高端 30 帧左右。手机持续发热降频，实测要跑 10 分钟以上再读数。

### 3.3 建议的手机画质档（新加，不动现有 Mobile 和 PC 档）

| 项 | 手机档 | 理由 |
|---|---|---|
| 帧率 | 锁 30（`Application.targetFrameRate`） | 省电、降温，帧时间稳定 |
| 画布像素比 | 限到 1.5~2（加载器配置的 devicePixelRatio，未核实 6.3 的写法） | 避免 3 倍屏全分辨率 |
| 渲染缩放 | 0.7~0.75 | 目标内部约 1280×590 |
| 阴影 | 512~1024，距离 20~25 m，1 级，硬阴影 | 第三人称镜头看不到 25 m 外的细阴影 |
| HDR | 关，或 RGB111110 | 带宽 |
| 后处理 | 关景深；保留色调映射、颜色调整、暗角（合在一次 uber pass 里，便宜）；Bloom 降为低质量或关 | 景深最贵 |
| 不透明图 | 关；水改不读场景颜色的简化版 | 只有水和光柱用 |
| 草和花 | 密度乘 0.4~0.5，可见距离缩短 | 风草顶点开销 |
| 树 LOD 偏移 | 0.6~0.7 | |
| 贴图 | 上限 1024（见 2.3） | 内存 |

这些都放进单独的“手机”画质档和 Volume 覆盖，Windows 版不受影响。**要不要降、降多少，按真机数字由总指挥定。** 上表只是一个中间档；按用户要求，实际按机型自动选档，见 3.4 节。

### 3.4 按机型、显卡、内存自动调画质（用户 2026-11-10 要求）

**思路：** 分三层。启动时**先猜**一个档；进游戏后**看帧时间**上下调；内存单独算一条线，不和帧率混在一起。猜错了也没关系，第二层会纠正，下次打开从上次调好的档开始。

#### 第一层：启动时能拿到什么

Unity 自己的 `SystemInfo` 在网页上帮不上忙：`systemMemorySize` 返回的是 WASM 堆当前大小，不是手机内存（[脚本手册](https://docs.unity3d.com/ScriptReference/SystemInfo-systemMemorySize.html)）；`graphicsMemorySize` 固定返回 512 MB（[脚本手册](https://docs.unity3d.com/ScriptReference/SystemInfo-graphicsMemorySize.html)）；`graphicsDeviceName` 返回什么文档没写。所以由网页模板在加载 Unity **之前**用 JavaScript 查，结果通过 `config.arguments` 或一个 `.jslib` 交给游戏。这样还能在下载 0.7 GB 之前就告诉玩家“这台手机大概能玩到什么程度”。

| 信号 | 安卓 Chrome 和国产 Chromium 系 | iPhone（所有浏览器） | 来源 |
|---|---|---|---|
| 有没有 WebGPU | `navigator.gpu` + `requestAdapter()` | iOS 26+ 有 | 1.1 节 |
| GPU 家族 | WebGPU `adapter.info.architecture`，例如 `adreno-7xx`、`valhall`；拿不到具体型号 | iOS 上大概只有 vendor `apple`（未核实） | [MDN GPUAdapter.info](https://developer.mozilla.org/docs/Web/API/GPUAdapter/info)、[Chrome 127](https://developer.chrome.com/blog/new-in-webgpu-127)、[web3dsurvey 高通](https://web3dsurvey.com/webgpu/vendors/qualcomm) |
| GPU 型号 | WebGL 的 `UNMASKED_RENDERER_WEBGL`，应能拿到 “Adreno (TM) 740” 这类（Chrome 安卓上的确切格式未核实） | 只有 “Apple GPU”，WebKit 2018 年起故意遮掉 | [MDN](https://developer.mozilla.org/en-US/docs/Web/API/WEBGL_debug_renderer_info)、[web3dsurvey Apple](https://web3dsurvey.com/webgl/vendors/Apple%20Inc.)、[WebKit bug 191393](https://bugs.webkit.org/show_bug.cgi?id=191393) |
| 内存 | `navigator.deviceMemory`，2 的幂，最高只报 8 | 没有 | [MDN deviceMemory](https://developer.mozilla.org/docs/Web/API/Navigator/deviceMemory)、[caniuse](https://caniuse.com/mdn-api_navigator_devicememory) |
| CPU 核数 | `hardwareConcurrency`，可用 | iOS 最多报 2，没用 | [WebKit 源码](https://webkit.googlesource.com/WebKit/+/29ef06f334e256ed039dc12538ecd60836065d16/Source/WebCore/page/NavigatorBase.cpp) |
| 机型 | Chrome 110 起 UA 里机型变成 “K”，要用 `userAgentData.getHighEntropyValues(['model'])`；国产浏览器是否支持未查到，它们的 UA 可能还带真实机型 | 拿不到 | [Chrome UA 精简](https://developer.chrome.com/blog/user-agent-reduction-android-model-and-version) |
| 屏幕 | `screen` 尺寸和 `devicePixelRatio` | 同左，能分出 Pro Max 和普通尺寸，分不出芯片 | |

**现成的库：** pmndrs 的 `detect-gpu`（MIT）拿 GPU 型号去查 gfxbench 跑分表，分成 15、30、60 帧三档。但 gfxbench 2025 年 12 月起不再更新，iPhone 在 iOS 14 以后基本只能落到保守的默认档（[detect-gpu](https://github.com/pmndrs/detect-gpu)、[识别苹果 GPU 的源码](https://raw.githubusercontent.com/pmndrs/detect-gpu/master/src/internal/deobfuscateAppleGPU.ts)）。**建议不用它，自己维护一张小表**：GPU 家族或型号 → 起始档。表里的数据来自探测页和真机试玩，先只放我们测过的机器，没测过的按下面的规则猜。

**起始档的规则（第一版，等真机数据改）：**

1. 只有 WebGL2、没有 WebGPU：最多到 1 档。
2. 安卓：Adreno 8xx 或 7xx 高端、Mali-G7xx/Immortalis，且 `deviceMemory` = 8 → 3 档；Adreno 7xx、Mali-G6xx，`deviceMemory` ≥ 6 → 2 档；其余 → 1 档；`deviceMemory` ≤ 4 → 0 档并在加载前提示可能玩不了。
3. iPhone：拿不到芯片，**一律从 2 档开始**，交给第二层；屏幕是 Pro Max 尺寸的也不加档（Pro Max 和普通版芯片可能相同）。
4. 表里有这台机器（按 GPU 字符串 + 浏览器）上次调好的档，直接用上次的。

#### 各档的内容

| 档 | 画布像素比上限 | 渲染缩放 | 阴影 | 后处理 | 草和花密度 | 树 LOD 偏移 | 帧率目标 |
|---|---|---|---|---|---|---|---|
| 3 旗舰 | 2 | 0.8 | 1024，30 m | 只关景深 | 0.6 | 0.8 | 30（以后可试 60） |
| 2 中高 | 1.75 | 0.75 | 1024，25 m | 关景深，Bloom 低 | 0.45 | 0.7 | 30 |
| 1 中 | 1.5 | 0.65 | 512，20 m | 关景深和 Bloom | 0.3 | 0.6 | 30 |
| 0 低 | 1.25 | 0.55 | 关 | 只留色调映射和颜色调整 | 0.2 | 0.5 | 30 |

所有档都关不透明图（水用简化版），都关 HDR 或用 RGB111110。**内存档单独选，不在这张表里**，见下面第三层。

#### 第二层：边玩边调

- **量什么：** 每 5 秒取一次帧时间的中位数，加载、黑屏和过场切换时不算。
- **往下调：** 连续两次中位数超过 36 ms（不到 28 帧）就降一级。先降渲染缩放（一级 0.05，玩家几乎看不出），到底了再降草密度，再降阴影，最后降后处理。
- **往上调：** 连续 30 秒低于 25 ms 才升一级，每个场景最多升一次，防止来回跳。
- **什么时候换：** 渲染缩放随时可以换；草密度、阴影和后处理等到黑屏、加载或章节过场时才换，不在玩家眼前跳。
- **发热：** 手机玩十几分钟会降频，帧时间变长，第二层会自然往下调，不用单独判断。
- **记下来：** 调好的档按“GPU 字符串 + 浏览器”存进 `PlayerPrefs`，下次直接从这里开始。
- **玩家可以改：** 设置里加“画质：自动 / 高 / 中 / 低”，默认自动。

**Unity 这边的做法和限制：**

- Unity 的 Adaptive Performance 不支持网页（[Basic provider 平台表](https://docs.unity.cn/Manual/adaptive-performance/basic-provider.html)），要自己写一个小的控制脚本。
- 运行时改 URP 资产的 `renderScale` 是官方文档给的用法（[URP：运行时改设置](https://docs.unity3d.com/Manual/urp/quality/change-urp-asset-settings.html)）。WebGPU 下的动态分辨率支持不支持，资料前后矛盾（2023 年列为不支持，6.3、6.4 的限制页不再列出：[6.4 WebGPU 限制](https://docs.unity.cn/6000.4/Documentation/Manual/WebGPU-limitations.html)），所以**不用动态分辨率，直接改 `renderScale`**。
- **只用一个手机 URP 资产，运行时改它的字段**，不要用 `QualitySettings.SetQualityLevel` 在多个 URP 资产间切换，那会引起着色器变体加载和卡顿（推断，原型里要量）。
- 草的密度现在是 `GrassField` 序列化字段（`GrassField.cs:40-41`），要加一个全局乘数，并且能在不重铺整片的情况下变稀，例如按每簇的随机值隐藏一部分。归共享脚本。

#### 第三层：内存预算

帧率不够可以降画质，**内存不够就直接被系统杀掉页面**，没有机会补救，所以内存要在下载前就定好，不能边玩边试。

- **定法：** 安卓按 `deviceMemory`（8 → 宽松，6 → 普通，≤ 4 → 紧张）；iPhone 一律按紧张（拿不到内存数）。
- **能调的东西：**
  - **贴图：** 堆里的包大小只能在构建时定，所以服务器上要放**两套包**：桌面一套，手机一套（贴图上限 1024，大图 2048）。启动时按内存档选下载哪一套。这让服务器空间和构建时间翻倍，**要总指挥定**。运行时还可以用 `QualitySettings.globalTextureMipmapLimit` 少传最高一级，只省显存，不省堆。
  - **大地图同时在内存的地块数：** 宽松时保持前后各一块；紧张时只留当前块，下一块等走近再下（`WorldStreamer` 的 `Wanted`，见 `WEB_PACKAGING.md` 第 5 节）。
  - **音频：** 紧张时用流式播放，不整段解码。
  - **初始堆：** 按内存档设不同的初始大小，少扩容。
- **兜底：** 页面在被系统杀掉后重开时，用 `sessionStorage` 发现“上次没正常退出”，自动降一个内存档，并告诉玩家（未验证 iOS 杀页后 `sessionStorage` 是否保留）。

**这一层的数字（每档的内存线）要从探测页的“WASM 最多能涨到多大”和真机试玩里来，现在不填。**

## 4. 操作：横屏触屏

### 4.1 现有输入（读代码）

游戏实际用的是代码里建的 `GameInput`（`Core/GameInput.cs:66-125`），不是 `Assets/InputSystem_Actions.inputactions`（模板自带，有 Touch 方案但没被用）。

| 动作 | 现在的键 | 已有手柄绑定 | 手机上怎么做 | 复用程度 |
|---|---|---|---|---|
| 移动 Move | WASD、方向键 | `<Gamepad>/leftStick` | 左下浮动摇杆：On-Screen Stick 的 controlPath 设 `<Gamepad>/leftStick` | **直接复用** |
| 自由镜头 Look | `<Mouse>/delta` | **没有** | 屏幕右半边拖动（自写，不用 On-Screen Stick） | **要改**，见 4.2 |
| 交互 Interact | **F** | `<Gamepad>/buttonWest` | 右下大圆按钮，上面写 **F**（交互键永远是 F，触屏上照样标 F） | 直接复用；长按 F（`HoldRing`）按住按钮即可 |
| 跑 Sprint | Shift、鼠标右键 | `<Gamepad>/leftStickPress` | 摇杆推到边缘自动跑（推满 85% 以上），或摇杆旁一个切换按钮 | 复用绑定，加阈值逻辑 |
| 跳跃 | | | **游戏没有跳跃**（`PlayerController.cs:6` “No jumping by design”），不用做 | — |
| 推进对白 Advance | 空格、回车、点击 | `<Gamepad>/buttonSouth`；点击动作已有 `<Touchscreen>/primaryTouch/press`（`GameInput.cs:100`） | 点屏幕 | **有坑**：第一根手指按摇杆也会推进对白，要排除摇杆和镜头区 |
| 跳过整场 Skip | E | `buttonNorth` | 对白时右上角一个“跳过”按钮 | 复用 |
| 大地图 Map | M | `<Gamepad>/select` | 左上角地图图标 | 复用 |
| 暂停 Pause | Esc | `<Gamepad>/start` | 右上角暂停图标 | 复用 |
| 背包 Bag | B | `dpad/up` | 左上角背包图标 | 复用 |
| 设置 U、成就 N、提示 H、跳过模式 I、自动播放 R | 只有键盘 | 无 | 放进暂停菜单里的按钮 | 要加 UI |
| 滚轮缩放 | 鼠标滚轮（`CameraLookDriver.cs:65-77`） | | 双指捏合 | 要加 |
| Alt 放出鼠标 | Alt | | 手机不需要 | — |

On-Screen Stick 和 Button 的做法：它们伪装成一个虚拟手柄，按下时给对应的控件写值；外观要自己画；配合 PlayerInput 自动切设备时摇杆会在手指还按着时弹回中心，用 `useIsolatedInputActions` 解决（[Input System On-Screen 手册](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.5/manual/OnScreen.html)、[OnScreenStick API](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.12/api/UnityEngine.InputSystem.OnScreen.OnScreenStick.html)）。我们没用 PlayerInput，这个坑大概率碰不到，原型里确认。Unity 网页版支持触摸（[Unity Web 输入](https://docs.unity.com/en-us/engine/current/manual/platform-specific/webgl/develop/input)）。

**结论：** 移动、交互、跑、暂停、地图、背包、跳过这七个动作的绑定已经在手柄路径上，加 On-Screen 控件就能用，**不用改动作本身**。要改的是镜头、对白点击和直接读键盘鼠标的地方。

### 4.2 必须改的地方（读代码）

1. **自由镜头被指针锁定卡住：** `CameraLookDriver.cs:91` 只在 `CursorController.IsLocked` 时读 Look；`Look` 只绑了鼠标（`GameInput.cs:80`）。手机上没有锁定，镜头永远不转。改法：加一个“触屏看”的来源（右半屏拖动，按手指 id 排除摇杆那根手指），在触屏模式下绕过锁定检查。顺手给 Look 加 `<Gamepad>/rightStick`，手柄玩家也受益。这是共享脚本，**要总指挥分派。**
2. **指针锁定丢失就开暂停菜单：** `PauseMenu.cs:137-141` 在网页上锁定丢失时开菜单。手机上要确认不会误触发。
3. **直接读 `Keyboard.current`、`Mouse.current` 的 13 个文件**（`CursorController`、`Hud`、`HudHint`、`HudStatus`、`DeathScreen`、`CreditsViewer`、`EmeraldCursor`、`Ch7Choice`、`Ch7ChorePanel`、`Ch8DirectorHome` 等，共 19 处，读代码）：每处要补触屏路径。第七章的选择和家务面板、第八章回家最要紧，它们归各章会话。
4. **屏幕上的按键提示：** 手机上显示触屏图标而不是键帽，F 仍然标 F。
5. **手机判断：** 用 `.jslib` 查 `matchMedia('(pointer: coarse)')` 和触点数，不用 `isMobilePlatform`（见 1.2）。

### 4.3 横屏、全屏、安全区

| 平台 | 全屏 API | 锁横屏 | 做法 |
|---|---|---|---|
| 安卓 Chrome | 支持 | 全屏后 `screen.orientation.lock('landscape')` 可用 | 点“开始”时进全屏并锁横屏（[MDN lock](https://developer.mozilla.org/en-US/docs/Web/API/ScreenOrientation/lock)） |
| iPhone | **不支持**（只有 iPad 部分支持）（[caniuse](https://caniuse.com/mdn-api_element_requestfullscreen)、[Apple 论坛 2025](https://developer.apple.com/forums/thread/770080)） | **不支持**（[caniuse](https://caniuse.com/mdn-api_screenorientation_lock)） | ① 竖屏时盖一层“请把手机横过来”；② 提示“添加到主屏幕”：iOS 26 起加到主屏幕的网站默认以网页 App 打开，没有地址栏（[WebKit Safari 26](https://webkit.org/blog/17333/webkit-features-in-safari-26-0/)）；iOS 只认 `display: standalone`，`fullscreen` 无效（[web.dev](https://web.dev/learn/pwa/enhancements)、[WebKit bug 236445](https://bugs.webkit.org/show_bug.cgi?id=236445)），manifest 里的 `orientation` 大概也被忽略（[旧资料](https://meta.discourse.org/t/any-way-to-set-orientation-in-manifest-webmanifest-to-portrait/181948)） |

- **安全区：** 页面 `viewport` 加 `viewport-fit=cover`，用 `env(safe-area-inset-*)` 取刘海和圆角的距离（[MDN env()](https://developer.mozilla.org/en-US/docs/Web/CSS/env)），再通过 `.jslib` 传给 Unity，让 HUD 和触屏按钮避开。现在模板是 `width=device-width, initial-scale=1`（`index.html:5`），没有 `viewport-fit`。
- **旋转检测：** Unity 的 `Screen.orientation` 在安卓网页上不更新（[Unity 问题追踪](https://issuetracker.unity3d.com/issues/webgl-android-screen-dot-orientation-doesnt-update-on-android-webgl)），竖屏提示层在 HTML 里做，用 `matchMedia('(orientation: portrait)')`，不靠 Unity。
- **现有加载页：** 手机先停住，显示“这个游戏要用键盘和鼠标，请在电脑上打开”，可以点“仍然加载”（`index.html:90`、`:112`、`:344-350`）。手机版要换掉这句话，改成流量提示和“添加到主屏幕”说明。没有全屏 API 时直接揭开盖板（`:256`），这对 iPhone 是对的。
- **软键盘：** 游戏里没有输入框，若以后有，网页上软键盘不能隐藏，用 `WebGLInput.mobileKeyboardSupport` 关掉（[脚本手册](https://docs.unity3d.com/ScriptReference/WebGLInput-mobileKeyboardSupport.html)）。

## 5. UI

### 5.1 字太小（计算，读代码）

UI 画布按 1920×1080 参考、宽高各占一半缩放（`MenuUi.cs:350-352`、`Ch0GrayboxBuilder.cs:2506-2508`）。iPhone 15 横屏是 852×393 pt，缩放系数 = √(852/1920 × 393/1080) ≈ **0.40**，即参考尺寸的 1 单位 ≈ 0.40 pt：

| 元素 | 参考字号 | 手机上 | Apple 建议 |
|---|---|---|---|
| 提示 `HudHint` | 26 | **约 10.5 pt** | 正文 17 pt，最小 11 pt |
| 说话人 `Hud` | 30 | 约 12 pt | |
| 对白 `Hud` | 32 | 约 13 pt | |
| 44 pt 的按钮 | | 要 **约 110 参考单位** | 44×44 pt |

所以手机档要在画布上乘一个系数（约 1.3~1.5），或对白、提示单独放大。iPhone 横屏是 19.5:9，比 16:9 宽，左右会多出空，按 x 比例摆的菜单（`MenuLayout.json` 的 `title` 项用 0~1 的比例）基本能适应，暂停菜单用像素坐标（`pause` 项），要在真机上看。

### 5.2 触控尺寸

- Apple：控件至少 44×44 pt（[Apple 设计提示](https://developer.apple.com/design/tips/)）；WWDC24 游戏触控讲座说 44 pt 是默认，次要的游戏控件可小到 28 pt（[WWDC24 10085](https://developer.apple.com/videos/play/wwdc2024/10085/)）。
- Material：至少 48×48 dp，间距至少 8 dp（[Material 3](https://m3.material.io/foundations/designing/structure)、[Material 2 无障碍](https://m2.material.io/design/usability/accessibility.html)）。
- **建议：** F 交互按钮 64~72 pt（最常按），摇杆底座直径 120~140 pt，地图、背包、暂停图标 44 pt，跳过按钮 44 pt 高。按钮只有字或图标，没有底板，和菜单一致（CLAUDE.md），按下时轻微放大。按 Apple HIG 对齐（memory：所有按钮按 Apple HIG 对齐）。

### 5.3 竖屏提示

HTML 层的全屏盖板，一张旋转手机的图标加一行字（中英，用游戏 UI 字体的网页版，不出字图），横过来自动消失；游戏在竖屏时暂停（`Time.timeScale` 由现有暂停逻辑处理）。文字放进网页模板的 `text` 表（`index.html:103`、`:125`），和现有加载页的中英文一起维护。

## 6. 其他要注意的

- **流量：** 全本下载 0.70~0.88 GB（`WEB_PACKAGING.md` 估算），移动网络上要先提示大小。加载页现在对手机只说“请在电脑上打开”（`index.html:90`），要改。
- **iframe：** iPhone 上不能嵌在 iframe 里玩（IndexedDB），要独立页面（见 2.1）。
- **发热和电量：** 锁 30 帧，菜单和旁白页时降到更低。
- **后台切换：** iOS 切到别的 App 时可能回收页面，进度要及时存（现在 `PlayerPrefs`，章节内存档点要确认）。

## 7. 工作量和风险（按阶段）

工作量按“一个会话的工作日”估，没含等待用户试玩的时间。

| 阶段 | 内容 | 估计 | 依赖 | 主要风险 |
|---|---|---|---|---|
| **0 探测页 + 真机探底** | ① 探测页（纯 HTML）在每台手机的每个浏览器里各开一次，含小米、华为、荣耀、OPPO、vivo 自带浏览器、夸克、UC、微信，结果自动汇总成表；② 现有快速测试包放 HTTPS，记被杀点、接口、帧率 | 1 天 | 一个 HTTPS 地址（可先用临时的）；用户手头和借得到的手机 | 打不开也是结果 |
| **1 最小原型** | 只含序章和第一章（用拆包的独立构建）；手机画质档；左摇杆、右半屏看、F 按钮、跑、暂停；镜头锁定检查的触屏分支；对白点击排除摇杆；竖屏提示；`viewport-fit` 和安全区 | 2~3 天 | 总指挥分派 `CameraLookDriver`、`GameInput`、`CursorController`、`Hud`、模板 | WebGPU 在 iOS 上的闪烁；风草在手机 WebGPU 上的表现 |
| 2 内存达标 | 拆包第 2~6 步（已有计划）+ 手机一套包（贴图上限）+ 音频 + 按内存档的初始堆和地块数 | 跟拆包走，额外 3~4 天 | 拆包进度；总指挥定要不要两套包 | iPhone 上限可能比估的还低 |
| 2.5 自动画质 | 3.4 节三层：加载前探测和起始档、帧时间调档控制器、内存档；设置里“画质：自动/高/中/低”；草密度全局乘数 | 3~4 天 | 阶段 0 的数据填起始表 | 调档来回跳；改草密度时卡顿 |
| 3 全部输入点 | 13 个直接读键鼠的文件、暂停菜单里的 U/N/H/I/R、捏合缩放、按键提示换图标 | 2~3 天，分到各章会话 | 阶段 1 的触屏层 | 第七、八章的特殊面板 |
| 4 UI 放大 | 手机档字号系数、暂停菜单和地图版式、HUD 避开安全区 | 1~2 天 | | 版式在 19.5:9 上挤 |
| 5 性能逐章调 | 每章在两台真机上跑，第四章森林、第六章城、第八章重点 | 3~5 天 | 用户试玩 | 降档后画面和 Windows 差距大，要用户接受 |
| 6 分发 | 微信“在浏览器打开”提示、添加到主屏幕说明、鸿蒙 UA 识别、“这个浏览器内存不够”的提示 | 1 天 | 用户定托管 | 微信拦截不在我们手里 |

**合计约 16~25 个会话工作日**（不含拆包本身）。

### 最小原型：怎么最快在真机上验证

**目标：** 一台 iPhone（iOS 26）和一台安卓旗舰，能在第一章里横屏走动、转镜头、按 F，看到帧率和内存。

1. **先做阶段 0**（不写代码），拿到“现在的整包在手机上死在哪”。
2. 原型构建只放主菜单（或直接进序章）、序章、第一章地块，用拆包的独立构建，不碰发布包。
3. 触屏层做成一个独立的 prefab 和一个 `TouchControls` 脚本，在手机判断为真时才生成，Windows 上完全不出现。
4. 页面左上角叠一个调试数字：帧率、接口（WebGPU/WebGL2）、当前画质档、`performance.memory`（只有 Chrome 有）。原型先带第 3.4 节第二层里最简单的一条（只调渲染缩放），看自动调档在真机上稳不稳。
5. 验收：横屏走 5 分钟不被杀；随时能转镜头；F 能交互、长按 F 的圈正常；竖屏出提示；刘海不挡按钮。

**用户要做的：** 准备真机（至少一台 iOS 26 的 iPhone、一台安卓旗舰、一台中端国产机，自带浏览器都要开），以及一个 HTTPS 地址（托管地点还没定，原型阶段用临时的即可，不用备案）。

## 8. 需要谁来定

- **总指挥：** 分派共享脚本（`GameInput`、`CameraLookDriver`、`CursorController`、`PauseMenu`、`Hud`、`GrassField`、网页模板）；决定手机档的贴图上限和画质降幅；决定服务器上要不要放手机专用的一套包。
- **用户：** 手机版最低档的画面能降到什么程度（3.4 节的 0 档）；托管地点；是否考虑升级 Unity 6.6（只在 WebGPU 的问题挡路时才需要）。已定（2026-11-10）：备案先不管；自带浏览器要考虑；画质按机型自动调。

## 9. 来源汇总和未确定项

**来源（访问日期 2026-11-10）：**

- WebKit：[Safari 26.0](https://webkit.org/blog/17333/webkit-features-in-safari-26-0/)、[存储策略](https://webkit.org/blog/14403/updates-to-storage-policy/)、[bug 301627](https://bugs.webkit.org/show_bug.cgi?id=301627)、[bug 236445](https://bugs.webkit.org/show_bug.cgi?id=236445)
- caniuse：[webgpu](https://caniuse.com/webgpu)、[webgl2](https://caniuse.com/webgl2)、[fullscreen](https://caniuse.com/fullscreen)、[requestFullscreen](https://caniuse.com/mdn-api_element_requestfullscreen)、[orientation.lock](https://caniuse.com/mdn-api_screenorientation_lock)
- Chrome：[WebGPU 121](https://developer.chrome.com/blog/new-in-webgpu-121)、[概览](https://developer.chrome.com/docs/web-platform/webgpu/overview)、[135](https://developer.chrome.com/blog/new-in-webgpu-135)、[139](https://developer.chrome.com/blog/new-in-webgpu-139)、[146](https://developer.chrome.com/blog/new-in-webgpu-146)；[V8 4 GB](https://v8.dev/blog/4gb-wasm-memory)
- Unity：[浏览器兼容性](https://docs.unity.com/en-us/engine/current/manual/platform-specific/webgl/intro/browsercompatibility)、[6.3 WebGPU](https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/webgl/develop/graphics/web-gpu)、[6.6 WebGPU 限制](https://docs.unity.com/en-us/engine/6000.6/manual/platform-specific/webgl/develop/graphics/web-gpu/limitations)、[6.3 内存](https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/webgl/develop/memory)、[Web 输入](https://docs.unity.com/en-us/engine/current/manual/platform-specific/webgl/develop/input)、[On-Screen 控件](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.5/manual/OnScreen.html)、[OnScreenStick](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.12/api/UnityEngine.InputSystem.OnScreen.OnScreenStick.html)、[mobileKeyboardSupport](https://docs.unity3d.com/ScriptReference/WebGLInput-mobileKeyboardSupport.html)、[isMobilePlatform](https://docs.unity3d.com/cn/2023.2/ScriptReference/Application-isMobilePlatform.html)、[Screen.orientation 问题](https://issuetracker.unity3d.com/issues/webgl-android-screen-dot-orientation-doesnt-update-on-android-webgl)
- Unity 论坛：[WebGPU 帖 p26](https://discussions.unity.com/t/early-access-to-the-new-webgpu-backend/933493?page=26)、[p22](https://discussions.unity.com/t/early-access-to-the-new-webgpu-backend/933493?page=22)、[iPhone 内存（旧）](https://discussions.unity.com/t/webgl-deliver-for-all-platforms-including-iphones-930374/930374)、[安卓 256 MB（旧）](https://discussions.unity.com/t/android-chromium-unable-to-grow-allocated-memory-above-256mb-confirmed/818820)、[原生 URP 红米](https://discussions.unity.com/t/unity-6-android-urp-baseline-frametime-50ms-20-fps/1566399)、[手机判断](https://discussions.unity.com/t/detect-mobile-client-in-webgl/231253)
- MDN：[WebGPU API](https://developer.mozilla.org/en-US/docs/Web/API/WebGPU_API)、[orientation.lock](https://developer.mozilla.org/en-US/docs/Web/API/ScreenOrientation/lock)、[env()](https://developer.mozilla.org/en-US/docs/Web/CSS/env)；[web.dev PWA](https://web.dev/learn/pwa/enhancements)；[Apple 论坛](https://developer.apple.com/forums/thread/770080)
- 设计规范：[Apple 设计提示](https://developer.apple.com/design/tips/)、[WWDC24 10085](https://developer.apple.com/videos/play/wwdc2024/10085/)、[Material 3](https://m3.material.io/foundations/designing/structure)、[Material 2](https://m2.material.io/design/usability/accessibility.html)
- 中国：[微信社区 XWeb 1](https://developers.weixin.qq.com/community/develop/doc/000c6044988bf05d07b1917206b401)、[XWeb 2](https://developers.weixin.qq.com/community/develop/doc/0002cc182483c0ac49b09eef666800)、[wx.getGPU](https://developers.weixin.qq.com/minigame/dev/api/render/gpu/wx.getGPU.html)、[华为 ArkWeb](https://developer.huawei.com/consumer/en/doc/harmonyos-guides/web-component-overview)、[掘金：手机浏览器内核统计 2026-11](https://juejin.cn/post/7702863198185390131)、[2026-07](https://juejin.cn/post/7697525851626356745)、[OpenHarmony Web 组件](https://gitcode.com/openharmony/docs/blob/master/en/application-dev/web/web-component-overview.md)、[OpenHarmony 默认 UA](https://gitcode.com/openharmony/docs/blob/master/en/application-dev/web/web-default-userAgent.md)、[DeviceAtlas UA 表](https://deviceatlas.com/blog/2025-list-mobile-browser-user-agent-strings)、[StatCounter 中国手机](https://gs.statcounter.com/browser-market-share/mobile/china)、[UC](https://m-uc.com.cn/)、[微信拦截（第三方）](https://cloud.tencent.com/developer/information/%E5%BE%AE%E4%BF%A1%E5%9F%9F%E5%90%8D%E6%8B%A6%E6%88%AA%E8%B7%B3%E8%BD%AC-video)；[芯片参数（第三方）](https://www.91mobiles.com/processor/qualcomm-snapdragon-7-gen-3-vs-mediatek-dimensity-8300-ultra)

**未确定，要真机或再查：**

1. iOS 和安卓每页内存的真实上限（没有官方数字）。
2. Unity 6.3 的 WebGPU 在 iOS 26 上是否稳定；我们的风草、水、光柱着色器在手机 WebGPU 上是否正确。
3. 微信（安卓 XWeb、iOS WKWebView）、华为、夸克、小米里 WebGPU 是否可用。
4. 手机帧率：本文的帧率全是估算。
5. 加载器配置里限制 devicePixelRatio 的写法在 6.3 上是否可用（未核实）。
6. iOS 26 是否已开始支持主屏幕 App 的 `orientation`，或 iPhone 上的元素全屏（现有资料都说不支持，部分较旧）。
7. 荣耀浏览器的内核和 UA；夸克的 UA；各家自带浏览器是否支持 `userAgentData`、是否保留真实机型。
8. Chrome 安卓上 `UNMASKED_RENDERER_WEBGL` 的确切格式；Safari 26 在 iOS 上 `adapter.info` 给什么。
9. Unity 6.3 WebGPU 下运行时改 `renderScale` 是否稳定、有无卡顿；`SystemInfo.graphicsDeviceName` 在网页上返回什么。
10. 页面被 iOS 杀掉后重开，`sessionStorage` 是否还在（3.4 节兜底用，未验证）。
11. StatCounter 和掘金的数字只看到搜索摘要，原页面没能打开核对。
