# 手机浏览器横屏版：可行性探讨（2026-11-10）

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
| 未知 | 微信内置浏览器、夸克、华为、小米、UC | | 见 1.3 节，必须真机测 |

**最大风险（按严重程度）：**

1. **iOS 内存上限没有官方数字。** Unity 工程师在官方 WebGPU 帖子里说 iOS 给的内存“相当小”，内存一高就杀 WASM 页面（[Unity 论坛 2026-01~02](https://discussions.unity.com/t/early-access-to-the-new-webgpu-backend/933493?page=26)）。按 `WEB_PACKAGING.md` 的估算，拆包后第八章的堆峰值仍有 900~1100 MB，对 iPhone 来说太高。**手机版的成败取决于能不能把单次峰值压到约 600~700 MB（估算的安全线，真机定）。**
2. **Unity 6.3 的 WebGPU 还标着“实验”**（[Unity 6.3 手册](https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/webgl/develop/graphics/web-gpu)），iOS 26 上有 WebGPU 游戏画布闪烁的未解决 bug（[WebKit bug 301627](https://bugs.webkit.org/show_bug.cgi?id=301627)）。我们的自定义着色器（风草、水）在手机 WebGPU 上没人验证过。
3. **iPhone 不能真全屏，也不能锁横屏**（[caniuse fullscreen](https://caniuse.com/fullscreen)、[caniuse orientation.lock](https://caniuse.com/mdn-api_screenorientation_lock)）。只能靠“添加到主屏幕”和“请横过来”的提示。
4. **现有的镜头代码在手机上转不动。** 自由镜头只在鼠标被锁定时才读输入（`CameraLookDriver.cs:91`、`CursorController.IsLocked`），手机没有指针锁定。这是硬性要改的共享脚本，因为“玩家必须随时能自由看”。
5. 中国的分发渠道：微信内置浏览器能不能跑 WebGPU 查不到；服务器放国内要 ICP 备案。

**建议的第一步（半天，不写游戏代码）：** 先用现有的快速测试包在真机上探底。把 `Builds/Web` 放到一个 **HTTPS** 地址（WebGPU 只在安全上下文里可用，手机用局域网 IP 打开 `http://` 会只剩 WebGL2，见 [MDN WebGPU API](https://developer.mozilla.org/en-US/docs/Web/API/WebGPU_API)），用户拿一台 iPhone 和一台安卓，在加载页点“仍然加载”，记三件事：走到哪一步被杀或报错、走的是 WebGPU 还是 WebGL2、到得了主菜单的话帧率多少。**被杀本身就是有用的数字。** 然后再做第 7 节的最小原型（只含序章和第一章，加触屏操作）。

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
| UC 15.5、QQ 14.9、百度 13.52 | | 不支持 | 支持 | [caniuse webgpu](https://caniuse.com/webgpu)、[caniuse webgl2](https://caniuse.com/webgl2) |
| 夸克、小米浏览器 | | 查不到资料 | | |

- **服务器在国内要 ICP 备案**，否则访问不了（[腾讯云](https://cloud.tencent.com/document/faq/243/20220)）。
- **微信会拦未知或违规的域名**，弹警告页。只查到第三方整理，没有微信的官方条文（[腾讯云社区](https://cloud.tencent.com/developer/information/%E5%BE%AE%E4%BF%A1%E5%9F%9F%E5%90%8D%E6%8B%A6%E6%88%AA%E8%B7%B3%E8%BD%AC-video)）。
- **建议：** 第一版在微信里打开时显示“请点右上角，在浏览器中打开”，只保证 Safari 和 Chrome；微信小游戏是另一条路（`wx.getGPU()` 只在安卓上有，[微信文档](https://developers.weixin.qq.com/minigame/dev/api/render/gpu/wx.getGPU.html)），不在这次范围里。托管地点用户还没定（`WEB_PACKAGING.md`），手机版要一起考虑。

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

这些都放进单独的“手机”画质档和 Volume 覆盖，Windows 版不受影响。**要不要降、降多少，按真机数字由总指挥定。**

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
| **0 真机探底** | 现有快速测试包放 HTTPS，用户用 iPhone 和安卓各开一次，记被杀点、接口、帧率 | 0.5 天 | 一个 HTTPS 托管地址（可先用临时的） | 打不开也是结果 |
| **1 最小原型** | 只含序章和第一章（用拆包的独立构建）；手机画质档；左摇杆、右半屏看、F 按钮、跑、暂停；镜头锁定检查的触屏分支；对白点击排除摇杆；竖屏提示；`viewport-fit` 和安全区 | 2~3 天 | 总指挥分派 `CameraLookDriver`、`GameInput`、`CursorController`、`Hud`、模板 | WebGPU 在 iOS 上的闪烁；风草在手机 WebGPU 上的表现 |
| 2 内存达标 | 拆包第 2~6 步（已有计划）+ 手机贴图上限 + 音频 + 初始堆 | 跟拆包走，额外 2~3 天 | 拆包进度 | iPhone 上限可能比估的还低 |
| 3 全部输入点 | 13 个直接读键鼠的文件、暂停菜单里的 U/N/H/I/R、捏合缩放、按键提示换图标 | 2~3 天，分到各章会话 | 阶段 1 的触屏层 | 第七、八章的特殊面板 |
| 4 UI 放大 | 手机档字号系数、暂停菜单和地图版式、HUD 避开安全区 | 1~2 天 | | 版式在 19.5:9 上挤 |
| 5 性能逐章调 | 每章在两台真机上跑，第四章森林、第六章城、第八章重点 | 3~5 天 | 用户试玩 | 降档后画面和 Windows 差距大，要用户接受 |
| 6 分发 | 微信“在浏览器打开”提示、添加到主屏幕说明、国内托管和备案 | 1 天 + 备案周期 | 用户定托管 | 备案和微信拦截不在我们手里 |

**合计约 12~20 个会话工作日**（不含拆包本身和备案）。

### 最小原型：怎么最快在真机上验证

**目标：** 一台 iPhone（iOS 26）和一台安卓旗舰，能在第一章里横屏走动、转镜头、按 F，看到帧率和内存。

1. **先做阶段 0**（不写代码），拿到“现在的整包在手机上死在哪”。
2. 原型构建只放主菜单（或直接进序章）、序章、第一章地块，用拆包的独立构建，不碰发布包。
3. 触屏层做成一个独立的 prefab 和一个 `TouchControls` 脚本，在手机判断为真时才生成，Windows 上完全不出现。
4. 页面左上角叠一个调试数字：帧率、接口（WebGPU/WebGL2）、`performance.memory`（只有 Chrome 有）。
5. 验收：横屏走 5 分钟不被杀；随时能转镜头；F 能交互、长按 F 的圈正常；竖屏出提示；刘海不挡按钮。

**用户要做的：** 准备真机（至少一台 iOS 26 的 iPhone 和一台安卓），以及一个 HTTPS 地址（托管地点还没定，原型阶段用临时的即可）。

## 8. 需要谁来定

- **总指挥：** 分派共享脚本（`GameInput`、`CameraLookDriver`、`CursorController`、`PauseMenu`、`Hud`、网页模板）；决定手机档的贴图上限和画质降幅。
- **用户：** 手机版画面能比网页桌面版降多少；是否只支持 Safari 和 Chrome（微信里引导去浏览器）；托管地点和是否备案；是否考虑升级 Unity 6.6（只在 WebGPU 的问题挡路时才需要）。

## 9. 来源汇总和未确定项

**来源（访问日期 2026-11-10）：**

- WebKit：[Safari 26.0](https://webkit.org/blog/17333/webkit-features-in-safari-26-0/)、[存储策略](https://webkit.org/blog/14403/updates-to-storage-policy/)、[bug 301627](https://bugs.webkit.org/show_bug.cgi?id=301627)、[bug 236445](https://bugs.webkit.org/show_bug.cgi?id=236445)
- caniuse：[webgpu](https://caniuse.com/webgpu)、[webgl2](https://caniuse.com/webgl2)、[fullscreen](https://caniuse.com/fullscreen)、[requestFullscreen](https://caniuse.com/mdn-api_element_requestfullscreen)、[orientation.lock](https://caniuse.com/mdn-api_screenorientation_lock)
- Chrome：[WebGPU 121](https://developer.chrome.com/blog/new-in-webgpu-121)、[概览](https://developer.chrome.com/docs/web-platform/webgpu/overview)、[135](https://developer.chrome.com/blog/new-in-webgpu-135)、[139](https://developer.chrome.com/blog/new-in-webgpu-139)、[146](https://developer.chrome.com/blog/new-in-webgpu-146)；[V8 4 GB](https://v8.dev/blog/4gb-wasm-memory)
- Unity：[浏览器兼容性](https://docs.unity.com/en-us/engine/current/manual/platform-specific/webgl/intro/browsercompatibility)、[6.3 WebGPU](https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/webgl/develop/graphics/web-gpu)、[6.6 WebGPU 限制](https://docs.unity.com/en-us/engine/6000.6/manual/platform-specific/webgl/develop/graphics/web-gpu/limitations)、[6.3 内存](https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/webgl/develop/memory)、[Web 输入](https://docs.unity.com/en-us/engine/current/manual/platform-specific/webgl/develop/input)、[On-Screen 控件](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.5/manual/OnScreen.html)、[OnScreenStick](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.12/api/UnityEngine.InputSystem.OnScreen.OnScreenStick.html)、[mobileKeyboardSupport](https://docs.unity3d.com/ScriptReference/WebGLInput-mobileKeyboardSupport.html)、[isMobilePlatform](https://docs.unity3d.com/cn/2023.2/ScriptReference/Application-isMobilePlatform.html)、[Screen.orientation 问题](https://issuetracker.unity3d.com/issues/webgl-android-screen-dot-orientation-doesnt-update-on-android-webgl)
- Unity 论坛：[WebGPU 帖 p26](https://discussions.unity.com/t/early-access-to-the-new-webgpu-backend/933493?page=26)、[p22](https://discussions.unity.com/t/early-access-to-the-new-webgpu-backend/933493?page=22)、[iPhone 内存（旧）](https://discussions.unity.com/t/webgl-deliver-for-all-platforms-including-iphones-930374/930374)、[安卓 256 MB（旧）](https://discussions.unity.com/t/android-chromium-unable-to-grow-allocated-memory-above-256mb-confirmed/818820)、[原生 URP 红米](https://discussions.unity.com/t/unity-6-android-urp-baseline-frametime-50ms-20-fps/1566399)、[手机判断](https://discussions.unity.com/t/detect-mobile-client-in-webgl/231253)
- MDN：[WebGPU API](https://developer.mozilla.org/en-US/docs/Web/API/WebGPU_API)、[orientation.lock](https://developer.mozilla.org/en-US/docs/Web/API/ScreenOrientation/lock)、[env()](https://developer.mozilla.org/en-US/docs/Web/CSS/env)；[web.dev PWA](https://web.dev/learn/pwa/enhancements)；[Apple 论坛](https://developer.apple.com/forums/thread/770080)
- 设计规范：[Apple 设计提示](https://developer.apple.com/design/tips/)、[WWDC24 10085](https://developer.apple.com/videos/play/wwdc2024/10085/)、[Material 3](https://m3.material.io/foundations/designing/structure)、[Material 2](https://m2.material.io/design/usability/accessibility.html)
- 中国：[微信社区 XWeb 1](https://developers.weixin.qq.com/community/develop/doc/000c6044988bf05d07b1917206b401)、[XWeb 2](https://developers.weixin.qq.com/community/develop/doc/0002cc182483c0ac49b09eef666800)、[wx.getGPU](https://developers.weixin.qq.com/minigame/dev/api/render/gpu/wx.getGPU.html)、[华为 ArkWeb](https://developer.huawei.com/consumer/en/doc/harmonyos-guides/web-component-overview)、[ICP 备案](https://cloud.tencent.com/document/faq/243/20220)、[微信拦截（第三方）](https://cloud.tencent.com/developer/information/%E5%BE%AE%E4%BF%A1%E5%9F%9F%E5%90%8D%E6%8B%A6%E6%88%AA%E8%B7%B3%E8%BD%AC-video)；[芯片参数（第三方）](https://www.91mobiles.com/processor/qualcomm-snapdragon-7-gen-3-vs-mediatek-dimensity-8300-ultra)

**未确定，要真机或再查：**

1. iOS 和安卓每页内存的真实上限（没有官方数字）。
2. Unity 6.3 的 WebGPU 在 iOS 26 上是否稳定；我们的风草、水、光柱着色器在手机 WebGPU 上是否正确。
3. 微信（安卓 XWeb、iOS WKWebView）、华为、夸克、小米里 WebGPU 是否可用。
4. 手机帧率：本文的帧率全是估算。
5. 加载器配置里限制 devicePixelRatio 的写法在 6.3 上是否可用（未核实）。
6. iOS 26 是否已开始支持主屏幕 App 的 `orientation`，或 iPhone 上的元素全屏（现有资料都说不支持，部分较旧）。
