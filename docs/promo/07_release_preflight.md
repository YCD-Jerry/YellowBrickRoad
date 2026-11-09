# 07 · 发布版预检：构建之前就能查出来的问题

> 宣发会话，2026-11-08 晚。全程只读：看代码、看表格、算引用关系，**没有开 Unity，没有构建，没有运行游戏**。
> 目的：一次构建要占编辑器很久，先把能静态查出的问题找出来，别让失败的构建去发现。
> 脚本在 `docs/promo/tools/`，可以重跑。

## 结论

> **11-09 更新：** 第 1 条的数字已被网页基线实测取代（见第一节第三个校准点）。Jerry 已定网页版按章加载，方案在 `docs/WEB_PACKAGING.md`；第五节第 4 步和第六节 E 只留作记录。

1. **全部章节打成一个网页包，大概率不可行。** 下载量实测 842.38 MiB，基线构建成功，但还没人在浏览器打开过，能不能跑、内存多少都没测。
2. **Windows 完整版是最快能发出去的版本**，而且现在还没有构建它的工具（只有 `YBR/Build/Web Player`）。
3. **从 GitHub 拉下来的仓库现在是坏的**：序章多萝西的动画控制器和 13 个市民材质缺失。GitHub 是项目唯一的备份，这条不管发不发布都要修。
4. 代码本身比预想的干净，第四节列的几类网页问题大多已经处理过。

## 一、包有多大（估算）

**方法：** 从 11 个构建场景和 `Resources` 出发，顺着 guid 引用走，统计真正会进包的文件。贴图按实际像素、导入上限和约 0.8 字节/像素算，其余按经验系数。结果是粗估。

**校准：** 用同样的方法算 10-27 那次构建对应的提交（`92f55125`）：估算 165 MB，当时真实的 data 文件是 **145.6 MB（已经过 Brotli）**，比值 0.88。**只有这一个校准点**；固定部分（着色器、引擎资源）不会按比例长，所以下面给区间。

**第二个校准点（Windows 最终构建，11-09，d40edce3，总指挥核过报告）：** 总大小 1992.57 MB，默认压缩的 zip 877.8 MiB（比值 0.46）。同一批场景我估的未压缩是 1179 MB，**实际高出约 70%**。Windows 不能直接换算成网页（平台贴图覆盖、压缩格式、运行时文件都不同，PC 档的树贴图还是 4096），但这说明我的估算偏低。当时我据此推测网页版未压缩 1.3~1.9 GB，**这个推测错了，见下一条**。

**第三个校准点（网页基线，11-09，12dcf761，不拆包，不压贴图）：** 我读了 `D:\GameDev\YBR_Release\Builds\` 的构建报告和文件，再流式解压 data 量了一次。

| 项 | 实测 |
|---|---|
| data（Brotli） | 830.80 MiB（871,153,641 字节） |
| data（解压后） | **1060.51 MiB**（1,112,024,454 字节） |
| wasm（Brotli） | 11.23 MiB |
| 全部文件合计 | 842.38 MiB（0.88 GB） |
| Brotli 比值 | **0.78**（10-27 旧网页包 0.77，两次很接近） |
| 构建时间 | 6398 秒（约 1 小时 47 分） |
| 报告 | `result: Succeeded`，但 `errors: 1, warnings: 2`。那条错误是 `ArgumentException: Subtarget property is not available for the platform (WebGL)`，来源未查 |

**怎么读这些数字：**
- 同一方法的估算 1179 MB 比实测 1060.51 MiB 只高约 11%；下载量落在 0.6~1 GB 区间的高端。Windows 那次偏低约 70%，是因为 Windows 和网页差别大，**不能用 Windows 的比值推网页**，我上一条就错在这里。
- 网页包的压缩比值用 0.78。Windows zip 的 0.44 不适用。
- 下表是校准前的估算，留作记录。

| 范围 | 估算（校准前） | 下载量（Brotli，推算） | 判断 |
|---|---|---|---|
| 全部 11 个场景 | 1179 MB（贴图 717、模型 189、其他资产 103、音频 58、场景 44） | **约 0.6~1.0 GB** | itch 单文件约 200 MB 放不下；首次加载对普通玩家太久 |
| 序章 + 第一章试玩 | 507 MB | **约 300~450 MB** | 同样超单文件上限，要先减肥 |
| 只有主菜单 + World | 432 MB | | **占了试玩版的八成多，这是减肥的突破口** |

**内存：** Unity 把 data 解压后放进 WASM 堆。实测解压后 1060.51 MiB（之前估的 1.3~1.6 GB 偏高），再加运行时和解码后的音频，离现在 2048 MB 上限还有多远**要在浏览器里量**。官方手册写堆可以到 4 GB（`Maximum Memory Size`），但有论坛报告超过上限时页面直接卡死，不能指望。

**为什么地基这么大（已查）：** 所有章节的音频（58 MB）都被 World 引用；UI 字图约 68 MB；字体的 ttf 和 SDF 合计约 60 MB；还有几张没压缩的大图。

| 能省的地方 | 证据 | 影响画质吗 |
|---|---|---|
| `UI/Chores`、`UI_SettingsBook` 里的大图压缩是 None | 这两处估算共约 24 + 6 MB | 几乎不影响 |
| `UI/Lettering` 字图 | 约 68 MB | 可压缩或进图集 |
| 只在**网页平台**给贴图加覆盖：上限 1024，Crunch | 贴图 717 MB 是最大头，1024 上限约省到四分之一，Crunch 还能再减 | **只影响网页版**，Windows 版的设置不动，符合「不为网页砍质量」 |
| LXGW 文楷 ttf 25 MB + Noto ttf 8 MB | 字体是 Dynamic，构建时清空图集，所以要带完整 ttf | 把用到的字烘成静态图集可省 30 MB 左右，还能避免网页上首次出字的卡顿 |
| 音频 World 全引用 | 58 MB | 试玩版可去掉后面章节的 |

## 二、仓库缺东西（已验证，最优先）

**按 `git show HEAD` 查的，从 GitHub 拉下来就是这样：**

| 问题 | 证据 | 后果 |
|---|---|---|
| `Ch0_Dorothy.controller.meta` 的 guid 改了没提交 | HEAD 的序章场景引用 `30a6617e…`，HEAD 里**没有任何 .meta 拥有这个 guid**；旧 guid `b2b6f58d…` 已没人引用 | 干净克隆里序章多萝西没有动画控制器 |
| 13 个市民材质没提交（`Art/Graybox/Materials/M_Boy.mat` 等） | HEAD 的翡翠城和第八章场景引用它们 | 干净克隆里这些市民丢材质 |

**工作区 157 个改动的分类（按内容比较，忽略 fileID 和行序）：**

| 类别 | 数量 | 处理建议 |
|---|---|---|
| **只是 ID 和顺序变了**：角色控制器（包括 `Toto.controller`，**我之前担心的混合树没有丢**）、Volume、一批材质 | 49 | 可以直接提交，或还原（另有 3 个 `SourceArt` 参考图改动，没细看） |
| **审查截图** `docs/reviews/*` | 50 | 重拍产生，确认后提交 |
| **真实改动，要提交**：`.mat` 共 29 个（`_Color` 和 `M_Silk_*` 的贴图等）、13 个音频 `.meta`（音质和单声道，会影响包）、`OzEmeraldGlass.shader`（翡翠玻璃灯光公式，一行）、`WorldWarmup.asset`、`LocalizationSettings.asset`、`T_Tumbleweed.png.meta`、上面的 `.meta` | 47 | 总指挥确认来源后提交 |
| **不要提交**：`Fonts/*SDF.asset` 三个（Dynamic 图集在 Play 中写入，LXGW 已 42.6 MB，接近 50 MB 红线） | 3 | 还原，或者改静态图集后再提交 |
| **要去掉**：`manifest.json` 的 `com.unity.ai.assistant`、`com.unity.ai.inference`，以及它们带来的 `packages-lock.json` 和 `ProjectSettings.asset` 里 WebGL 的 `SENTIS_ANALYTICS_ENABLED;APP_UI_EDITOR_ONLY` | 3 | 没人提交过也没人说要用，**不该带进发布版**。但这可能是你自己装的，先问一句 |
| `EditorSettings.asset`：`m_AsyncShaderCompilation` 从 1 变 0 | 1 | 有人为拍照关掉后没还原，只影响编辑器，发版前改回 |
| `TimeManager.asset` | 1 | 新版 Unity 的格式，数值仍是 0.02 秒，可提交 |

**未跟踪里还有：** `ch3old.tmp`（根目录）、`My project/`、`New Unity Project/`、`.agents/`、`LT_menu_subtitle_en_*`、`ProjectSettings/Packages/com.unity.ai.assistant/`。

**建议：** 修完后从**干净克隆**做发布构建。这样既验证了备份完整，又不占用你正在用的编辑器（见第五节）。

## 三、网页版第一次打开时和你试的不一样

**默认画质是"流畅"（Mobile），你一直看的是 PC 档（已查）：** `QualitySettings` 里 `WebGL: 0`，`GameSettings.cs:89` 第一次启动时跟随它。后果：

- 渲染分辨率 0.8，阴影 1024（PC 是 2048），**没有 SSAO**（`Mobile_Renderer` 没有任何 Renderer Feature）
- 罂粟花只有 25%（`PoppyField.cs:225`）
- 这一档没人仔细看过。预告片是 PC 档拍的，玩家打开看到的是另一档

**建议：** 不改代码，先在真实浏览器里两档都看，实测帧率后再定默认值。Windows 默认已经是 PC 档。

**音频低通滤波器网页上不生效：** `AudioDirector.cs:68,74` 给微风和室外风加了 `AudioLowPassFilter`。手册说 Web 只有基础音频，混音器只能调音量；论坛报告低通静默失效。不会报错，只是听感少一层（Unity 6 单个滤波器的官方说法没读到）。要听一下。

**加载页：** 用的是 Unity 默认模板（`webGLTemplate: APPLICATION:Default`），上面有 Unity 标志、960×600 的小窗口，玩家在这里要等几分钟。对外发布应该换成自己的页面：游戏标题、进度条、"这是大文件"的提示，还有 WebGPU 不可用时的说明。

**开场：** `m_ShowUnitySplashScreen: 1`，Unity 启动画面还开着。要不要关由你定。

## 四、查过，没问题（静态检查，未实跑）

| 项 | 结果 |
|---|---|
| 运行时代码里的 `UnityEditor`、`AssetDatabase` | 176 个非 Editor 文件里没有未保护的引用；文件读取都在 `#if UNITY_EDITOR` 里 |
| 运行时 `Shader.Find` | 没有。材质都由场景引用，不会被构建剔除 |
| 线程、`Task.Run`、`VideoPlayer`、麦克风、Compute Shader、`AsyncGPUReadback` | 运行时代码都没用 |
| 着色器 | 没有 geometry、tessellation、StructuredBuffer；草和花用 `DrawMeshInstanced`，WebGL 2 兜底也支持 |
| 存档 | `PlayerPrefs` 且每次都显式 `Save()`，内容很短，不怕关标签页丢进度 |
| Esc 和鼠标锁定 | `CursorController.LockLost` → `PauseMenu.OnLockLost` 专门处理了网页上的情况 |
| 普通玩家的解锁路径 | 序章和第 1~8 章都走 `CompleteChapter`；地图和地块缝隙按顺序开，20 秒超时不会把人关死。**只是读了代码，发布版实际要走一遍** |
| 场景名 | `ChapterFlow.Scenes` 里第 1~5 章的旧名不在构建列表，但 `UseWorld = true` 时走 `World#N`，不会加载到 |
| 模块 | 编辑器 6000.3.27f1 已装 WebGL 和 Windows 构建支持 |

## 五、建议的发布路线

**我的推荐：Windows 完整版 + 网页版分两步走。**

1. **修仓库**（第二节），提交推送。这一步不用构建。
2. **从干净克隆用 batchmode 做 Windows 构建**，放在独立文件夹，比如 `D:\GameDev\YBR_Release`。不占用你的编辑器，第一次要完整导入，可能几十分钟到几小时（**未实测**）。
3. 你在 Windows 版上走一遍**普通玩家的解锁路径**。这同时验证了发布版逻辑，这是到现在都没人验证过的路。
4. **网页版**：加上"只在网页平台"的贴图覆盖，换加载页，再构建，**用真实数字定**：
   - 全章节不超过约 400 MB、真机能跑 → 放对象存储，一条链接玩到底；
   - 否则 → 序章 + 第一章试玩（itch 上要压到单文件 200 MB 内，或者申请放宽），加 Windows 完整版下载。
5. 这之后才定发布日。

**需要总指挥定的一点：** 规矩写的是编辑器只开一个，由指定会话启动。干净克隆是另一个项目文件夹，不会碰你现在开着的工程，当时定这条规矩是为了避免同一工程重复导入和黑屏，但这算不算例外要总指挥说了算。

## 六、Jerry 要定的，比之前多一条

之前的 A~D（`06_launch_readiness.md` 第二节）还在，新增：

**E. 首发给玩家什么？** （**已定**：Steam、itch、下载、网页端都要，全部免费，网页也是完整版，见 `09_channels.md`。下面是当时的建议，留作记录。）我建议"Windows 完整版 + 网页试玩"，帖子里的"点开就玩"仍然成立。如果你坚持全部章节都在网页上玩，就要接受网页版贴图降到 1024（Windows 版不受影响），还要多花时间减肥和测内存。

## 来源

- [Unity 手册：Memory in Unity Web（6000.3）](https://docs.unity3d.com/6000.3/Documentation/Manual/webgl-memory.html)：堆最大可到 4 GB，由 `Maximum Memory Size` 决定
- [Unity 论坛：超过 4 GB 上限时卡死](https://discussions.unity.com/t/unity-4gb-webgl-memory-limit-freezes-game-after-hitting-limit/1572344)（2024 年底，较旧）
- [Unity 手册：Audio in Web（6000.3）](https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/webgl/develop/audio)、[2022.3 版](https://docs.unity3d.com/2022.3/Documentation/Manual/webgl-audio.html)
- [Unity 论坛：WebGL 里的音频效果](https://discussions.unity.com/t/audio-effects-in-webgl/710859)、[混音器特性](https://discussions.unity.com/t/unity-audio-mixer-features-and-webgl/618946)
- itch 和 GitHub Pages 的限制见 `06_launch_readiness.md` 的来源
