# 网页包体与按章加载方案（2026-11-09 重写）

> **用户决定（2026-11-09）：** 网页版是完整版，走按章加载，不用等全部章节下完才能进；不做试玩版。大地图要后台提前下好下一章；没下完就关着接缝并显示等待，不能走进空地（`WorldStreamer.k_ReadyTimeout` 的“20 秒后照开”要改）。Windows 和 Steam 版继续全本地，不走这条路，也不能为网页版降画质。

> **状态：** 第一步已在克隆里构建（2026-11-10），实测和修法见“第一步实测”一节，浏览器里还没验证。第一步的代码暂存在 `D:\GameDev\_wip\web-split\`（`STEP1.md` 写了放法和验收），**没放进 Assets，没编译过，网页版没有在新结构下构建过**。网页基线构建（Sonnet，`D:\GameDev\YBR_Release`，`12dcf761`）已到，解析结果见第 1 节开头，**浏览器里的内存和帧率还没到**。分析脚本在 `tools/web_split/`。文中标“实测”的来自 Windows 最终构建或网页基线；标“估算”的是按引用关系和压缩率推算的；标“未验证”的只读过代码或文档。第 2、5 节的各组大小仍是 Windows 口径，网格要加约 24%，见第 1 节。

## 结论

1. **按章加载可行，但第一包的主因不是音频。** 第一包减不下来，主要是主菜单 93 张没压缩的图（网页实测 430 MB，下载约 160 MB，原因见第 1.1 节）和 `WorldWarmup` 把第一章整块拉进 `Resources`（网页实测 243 MB，下载约 106 MB）。音频在网页上是 84.3 MB（Windows 31.2 MB），下载约 79 MB，几乎压不动，所以按下载量算它也不轻。
2. **不能只把章节场景拆出去。** 主菜单留在内置场景时，它和 `World` 共用的字图、字体会在 data 文件和包里各存一份。要加一个几乎是空的 `Boot` 场景，其余全部进包。
3. **最后三章最难。** 按引用算，第七章要 410 MB、第八章要 518 MB（未压缩，不含 UI、公共层和音频）。它们决定内存峰值，比接缝更吃紧。
4. **接缝的流程改动不大，但现在有一个四块地块同时在内存的窗口**（见第 5 节），要先修。

---

## 隐性风险（已按本次查到的更新）

| 风险 | 查到什么 | 状态和处理 |
|---|---|---|
| 第一包减不下来 | 实测主因见第 1 节 | 按第 1 节断开，每步查构建报告 |
| **同一资产存两份** | 内置场景和包都引用的资产，会各打一份。主菜单和 `World` 共用约 500 MB（未压缩原样） | 只留 `Boot` 内置；**第一步会故意带这份重复，第二步消掉** |
| 内存只涨不退 | 手册：包文件**整个留在堆里**直到卸载；旧网页包的 data 文件也进堆。第 5 节有四块地块的窗口 | 未实测。真实浏览器走每个接缝，记任务管理器峰值 |
| 音频解码占内存 | 328 个音频都被场景引用，288 个是 Decompress On Load（实测）。手册说这种用浏览器的 AudioBufferSourceNode，会解码成未压缩数据，所以 84 MB 的实际占用会大很多 | 未测解码后多大。基线在浏览器里看，第六步处理 |
| 总下载量变化 | 基线实测：原样 1945.5 MB，data 文件里已是 LZ4 共 1060.5 MB，Brotli 后 830.8 MB。拆包并压缩图片后，包只有 LZ4 时全本约 **0.88 GB**，服务器再加 Brotli 时约 **0.70 GB**（不含重复，估算） | 服务器能否再加压未验证（第七步）。旧的 0.44~0.77 区间作废，见第 1 节 |
| 代码假定内容已在本地 | 第 3 节列全 | 拆包后四处会坏；同步取字是基线问题，第 3 节逐处列了 |
| 不走大地图的入口 | 第 4 节逐个列 | 全部经过统一入口 `ContentGate` |
| 下载失败 | Addressables 现在 `m_RetryCount: 0`、`m_Timeout: 0`；`WorldStreamer.Start` 第一块加载失败时玩家会站在虚空里 | 第 4 节统一处理，第四步断网逐一测 |
| 更新时新旧不匹配 | 用户说以后还可能改游戏 | 每版一个不可变的目录，旧版保留一段时间。第七步实测 |
| 浏览器缓存不可靠 | 旧网页包的 loader：`.bundle` 走 `must-revalidate`，要求服务器给 `ETag` 或 `Last-Modified`（实测读 loader）。无痕或被清后要重下 | 重下不能报错，第四步测 |
| 服务器设置 | 托管地点用户还没定。Brotli 只在 HTTPS 下被浏览器原生支持（手册） | 第七步在真实服务器测 |
| 着色器丢失 | 按包构建可能丢变体，出现紫色物体 | 第一步就验证 |
| **着色器大且可能重复（新）** | 基线 `YBR/OzFoliage` 22.67 MB、URP `Lit` 14.08 MB。第一步里用到它们的包和 data 文件可能各存一份 | 第一步看构建结果。第二步由自动分组归到公共层。要不要减变体看内存数字 |
| 激活场景卡顿 | Windows 序章 1.59 s；网页单线程（`webGLThreadsSupport: 0`），导航烘焙的“异步”很可能也卡主线程（未验证） | `LoadingScreen` 和 `ChunkRoot` 已有日志，浏览器控制台读 |
| 内容还在改 | 手工分组会马上过时 | 分组由构建时按引用**自动生成**，见第 2 节 |
| 编辑器测不出 | 平时 Play 不走下载路径 | 编辑器加“假慢速、假失败”开关测流程，真实下载每步进浏览器 |
| **主菜单叠加层吃内存（新）** | 按 M 把整个主菜单叠加载入（`ChapterFlow.cs:190`），关闭时只卸场景（`:200`），不回收资产。未压缩时它引用 499 MB | 压缩后约 158~250 MB。第二步关闭时回收，第三步量峰值 |
| **同步加载（已经发生过）** | 基线在浏览器全黑：控制台 19 条 `WebGLPlayer does not support synchronous Addressable loading`。根因是 `SelectedLocale` 的同步读，在 `ChoiceLettering`、`LetteringLabel`、`WorldLettering`、`MapLayoutApplier`、`Ch8DirectorHome`，**不在我原来列的 7 处里，我只搜了 `GetLocalizedString`**。总指挥已修（`48173bb7`，统一走 `GameSettings.IsEnglish`）。余下的 `GetLocalizedString` 里，**新开页面点制作人员必坏** | 修法见第 3 节，暂存在 `_wip/web-split/sync-strings/`。第 6 节加检查，防止再写回来 |

---

## 1. 第一包：引用了什么

### 基线实测（`12dcf761`，`dump_web.py`、`compare_builds.py`、`web_ratio.py`）

**构建：** data 830.80 MB，wasm 11.23 MB，合计 842.38 MB，6398 秒。

**data 文件里已经是 LZ4，这一点之前没想到。** `webgl.data` 1060.5 MB 里，`data.unity3d`（UnityFS，LZ4）961.76 MB，音频原样 84.3 MB，IL2CPP 元数据 11.6 MB。所以这条路是：原样 1945.5 MB → LZ4 1060.5 MB → Brotli 830.8 MB。**原来用的“Brotli 0.77”量的是后一段，不是原样到下载，把它乘到原样大小上大约高估七成。** 第一包的下载量因此比之前算的小很多，下表已改。

| 类型 | Windows MB | 网页 MB | 只有 LZ4 | LZ4 + Brotli |
|---|---:|---:|---:|---:|
| 网格 | 427.8 | 531.9 | 0.53 | 0.36 |
| DXT5 | 459.9 | 379.9 | 0.36 | 0.34 |
| DXT1 | 399.1 | 359.1 | 0.70 | 0.63 |
| 没压缩的字图 `LT_` | | 343.4 | 0.35 | 0.31 |
| 没压缩的 `UI_` | | 102.8 | 0.72 | 0.68 |
| 音频 | 31.2 | 84.3 | 1.0 | 约 0.98（AAC，这项没测，按已压缩估） |
| 着色器 | 4.0 | 40.7 | 0.63 | 0.42 |
| 字体 | 33.3 | 33.4 | 0.69 | 0.55 |

压缩率是每类抽样 30~60 MB、Brotli 质量 9 测的。按它算整个 data 是 868 MB，比真实的 830.8 高 4.5%，下面的估算都乘了 0.957 校正。

**和 Windows 不同的地方：**

- **树贴图：网页 2048，Windows 4096。** 5 种树各 BaseColor 和 Normal，共 10 张，每种从 32 MB 降到 8 MB。来自 `.meta`：默认和 WebGL 上限 2048，只有 Standalone 覆盖成 4096。这正是想要的结果，Windows 画质没降。其余 479 张尺寸相同。
- **没压缩的图网页同样中招：** 162 张 476.8 MB。边长是 4 的倍数的 87 张 352.6 MB，其余 75 张 124.2 MB。差别只有 10 张没有 alpha 的图网页用 RGB24（如 `UI_MapBackdrop` 24 MB），Windows 用 RGBA32。
- **网格比 Windows 大 24%（新发现）：** 顶点数相同（`SM_EC2_PalaceBody_LOD0` 都是 568556），Windows 的法线、切线、UV 被压缩，网页全是 32 位浮点，每个顶点 52 字节。工程的 `VertexChannelCompressionMask` 是 4054，网页没有照做，原因未查。这 104 MB 约合 36 MB 下载，也压在内存上，第六步再查。
- **音频比 Windows 大 2.7 倍（新发现）：** 同样 328 个，网页 84.3 MB，最大的 `MUS-74_victory` 5.47 MB（Windows 2.06 MB）。它们不进 LZ4，单独放在 `sharedassets1.resource`。第六步可以只给网页设较低的音质，不影响 Windows，要用户听过才能定。
- **着色器大 10 倍：** 最大两个 Windows 只有 1.99、0.85 MB，网页 22.67、14.08 MB，都在 `resources.assets`。清空 `WorldWarmup` 后会跟着用到它们的场景走。原因未查。

**构建里那个错误（总指挥要求查）：** `ArgumentException: Subtarget property is not available for the platform (WebGL)` 来自包 `com.unity.pipeline` 0.9.0-exp.1（实验包）。`PipelineRuntimeBuildProcessor.cs:66` 不分平台地调用 `GetSubtarget<StandaloneBuildSubtarget>()`，按代码看每次网页构建都会报，Windows 不会。后果：

- 被跳过的只有它自己的 `Preprocess`：清理残留的生成资产，校验包里 Roslyn DLL 的哈希。
- 正常情况下这段也只是打一行日志就返回，因为 `scriptingDefineSymbols` 是空的，没有 `ENABLE_RUNTIME_PIPELINE`。网页构建的 `ManagedStripped` 里也确实没有 `Unity.Pipeline` 的 DLL，所以**播放器里没有这个包，没有后果**。
- 排在它后面的处理器还在跑：Addressables 的处理器顺序是 1，`StreamingAssets/aa` 正常生成。
- 不用修，也不要改包。读网页构建报告时，这一条当已知噪音，错误数 1 算正常。

**方法：** 用 UnityPy 只读解析 Windows 最终构建的 `YellowBrickRoad_Data`，得到每个对象的真实大小和格式；再从 11 个场景和 `Resources` 顺着 guid 走引用，把两边对上。对账：按引用算出的不重复总量 1890 MB，Windows 实际 1992.57 MB（含引擎 DLL），对得上。

### 引用了什么

**Windows 实测：`sharedassets0`（主菜单）491 MB，其中贴图 457 MB、字体 33 MB；`resources.assets` 325 MB，其中贴图 301 MB、网格 20 MB。网页基线：`sharedassets0` 466.6 MB（贴图 431.5、字体 32.9），`resources.assets` 243.2 MB（贴图 181.1、着色器 37.0、网格 24.1）。**

| 排名 | 来源 | Windows 实测 | 网页未压缩（估算） | 为什么 |
|---|---|---|---|---|
| 1 | **第一包 88 张图是未压缩的 RGBA32** | 451 MB | 451 MB | 绝大多数的导入设置是压缩（`textureCompression: 2`，High Quality），产物却没压缩：全项目这种设置的 96 张全部如此。旧网页构建同样如此（实测），**所以网页版也中**。原因未查明 |
| 其中 | 章节字图 `LT_ch_title/number/name`（54 张，中英各一份） | 305 MB | 305 MB | `LT_ch_title`、`LT_ch_number` 每张 8 MB |
| 其中 | `UI_MapStop` 8 张、`UI_MapBackdrop` | 96 MB | 96 MB | 地图用 |
| 2 | **`Resources/WorldWarmup.asset`** | `resources.assets` 的大部分 | 约 207 MB | 列表把 `World` 和第一章地块的网格、贴图、材质都引用进 `Resources`（`WorldBuilder.cs:45-72`）。整个 `Ch1_Tile` 都在里面：`sharedassets3` 实测只有 0.1 MB |
| 3 | 字体（文楷 ttf 24.6、Noto 7.9） | 33 MB | 33 MB | 动态字体要带完整 ttf（`07_release_preflight.md`） |
| 4 | **`World` 引用全部音频**（已知的那条） | 31.2 MB | **84.3 MB（实测）** | `AudioArt.Clips()`（`WorldBuilder.cs:338`、`Ch0GrayboxBuilder.cs:218`）。还有解码后的内存 |
| 5 | `UI_Card_Ch1..8`、多萝西、托托、篮子 | | 约 43 MB（公共层） | `World` 自身需要 |
| 6 | 设置引用的 URP 贴图等 | 7 MB | 约 7 MB | 减不了 |
| 7 | `CreditsAssets`（`N8_Shoes_Tall`、结束字图） | 约 3.5 MB | 约 3.5 MB | 可移出 |
| 8 | `UiMotion`、版式 JSON、TMP 默认资源 | | 约 3.4 MB | 常驻，不大 |
| 9 | **Localization 全部** | 0.13 MB | 0.13 MB | 实测四个包合计不到 0.14 MB，**不用动，留本地** |

引擎：基线 wasm 11.23 MB、framework 0.08 MB（已压缩，实测）。下表每行都要再加这 11.3 MB。

**怎么断开，第一包能减到多少（网页基线大小 + 实测压缩率，`download_chain.py`，都是估算，而且假定图片真能压，这要 `Probe` 确认）：**

| 操作 | 影响 Windows 吗 | 原样（内存相关） | 下载 |
|---|---|---:|---:|
| 现状：主菜单 + `Resources` + 音频 + 设置 | | 约 **817 MB** | 约 **374 MB** |
| 去掉 `WorldWarmup`：网页构建时清空列表，`Begin` 读到空表自然什么都不做（`WorldWarmup.cs:11` 注释写明了；未实跑）。这里把 `resources.assets` 全算作移走，留下的那几个 `Resources.Load` 还要加回来，约几 MB | 否 | 约 573 MB | 约 269 MB |
| 音频移出第一包（随 `World` 进公共层） | 否 | 约 489 MB | 约 190 MB |
| **只在网页平台把压缩设置从 High Quality 改成普通 Compressed**（54 张边长是 4 的倍数的能压，324 MB 降到约 79 MB） | 否，只写 WebGL 平台设置 | 约 **244 MB** | 约 **111 MB** |
| 边长不是 4 的倍数的 39 张（106 MB）压不了。构建时补到 4 的倍数再压（拉伸不到 3 像素，第二步带图问用户） | 否 | 约 160 MB | 约 64 MB |
| 章节字图 `LT_ch_*` 移出标题页需要的部分，按语言加载（要改 `MainMenu` 用法） | 否 | 约 84 MB | 约 39 MB |
| 地图图片也单独成组，打开地图时才下 | 否 | 约 72 MB | 约 32 MB |
| 字体改静态图集（可能再省约 30 MB 原样、约 17 MB 下载） | 否 | | 第六步再定 |

**压缩图片主要省内存，不是省下载。** 章节字图原样 305 MB，下载只要约 90 MB，因为大片透明本来就好压；压缩后原样 76 MB，下载约 24 MB。也就是下载省 65 MB，内存和显存省 229 MB。这两张账要分开看。

**PRD 的“主包 ≤ 30 MB”：** 走到最后一行约 32 + 11 = 43 MB。再动字体约 26 MB，够得着，但要用静态图集换掉动态字体，等内存数字再定。这比之前写的乐观，因为之前的压缩率用错了。

**压缩有画质风险：** 字图是大字，边缘要细看。第一步让用户在浏览器里对比，发糊的单独排除。

### 1.1 为什么没压缩（总指挥要求查明）

**解析没判错。** 472 张贴图的存储大小都和解析出的格式对得上，0 张不符（`check_formats.py`）。原始字节也对得上：`LT_ch_title_2_zh_v3` 每 4 个字节的 alpha 位有 71.7% 是 0，这是 RGBA32 的样子，BC7 不会这样。

**实测规律（`format_law.py`，Windows 构建）：**

| 压缩设置 | 不缩放，非 2 的幂 | 边长 | Mip | 张数 | 实际格式 |
|---|---|---|---|---|---|
| High Quality | 是 | 4 的倍数 | 有 | 49 | **全部 RGBA32** |
| High Quality | 是 | 不是 4 的倍数 | 有 | 46 | RGBA32 |
| Compressed | 是 | 4 的倍数 | 无 | 64 | **全部 DXT1** |
| Compressed | 是 | 不是 4 的倍数 | 有 | 22 | RGBA32 |
| Compressed | 缩放到 2 的幂 | | 有 | 200+ | DXT1 或 DXT5 |

- **High Quality 不是总失败：** `UI_SliderKnob` 同样是这个设置，导入产物是 BC7。缺的是边长是 2 的幂这个条件（未单独核对它的尺寸）。
- **不是智能应用控制：** 我曾怀疑它拦了没签名的 `compress_bc7e.dll`。但 11-09 关掉之后，克隆里为网页重新导入的产物仍是 RGBA32 和 RGB24（`artifact_scan.py`）；同样没签名的 `s3tcompress.dll` 一直在产出 DXT。
- **这批的来源：** `MenuUi.cs:162,176,189,260` 把字图和菜单图统一设成 `npotScale: None` + `CompressedHQ`。
- **还没定论：** 边长是 4 的倍数、带 mip 的非 2 的幂图，在 Compressed 下有没有例子？**没有**，上表把“有无 mip”和“压缩设置”混在了一起。所以不能断言换成 Compressed 就一定能压。Unity 内部怎么选格式也没查到文档依据。

**怎么处理：** `WebGroups.Probe` 不用完整构建，几分钟就能报告每张图实际变成什么格式。第一步先跑它。如果 Compressed 也不行，再试关 mip 或显式指定 DXT5。

**基线核对过了：** 网页和 Windows 规律相同，字图全是 RGBA32，尺寸也相同，只差 10 张无 alpha 的是 RGB24。`Probe` 仍要跑，上面那个“没定论”只有它能回答。

---

## 2. 分组

**所有数字是网页未压缩估算，写于基线之前，没有重算：** 网格部分要加约 24%，音频是 84 而不是 31。下载量要乘第 1 节的压缩率。贴图、音频、字体用 Windows 实测按名字对上，再按网页导入上限缩小（树贴图 Windows 4096，网页 2048）；网格用实测总量按源文件比例分摊。有 13 张贴图没对上名字。场景本身和动画是粗估。

**规则：按“被哪些场景引用”自动分组。** 引用集合完全相同的资产进同一个包；小于 2 MB 的集合并进公共层。一共 41 种集合，其中 23 种 ≥ 2 MB，其余 18 种合计 7.2 MB。这样下载量几乎等于真实需要。手工按“章节”和“共用”两大类分的试算里，一个很小的共用文件就会把整个共用包拖进来，序章因此要多下约 200 MB。

| 组 | 引用它的场景 | 大小 | 内容 |
|---|---|---|---|
| `ui` | 主菜单 | 499 → **250**（压缩后；补到 4 的倍数后 158） | 字图、地图、字体 |
| `core` | `World` | 43 → 36.5 | 多萝西、托托、章节卡 |
| `audio` | 全部（第六步拆） | 31 | |
| `ch7` | 第七章 | 287 → 265 | 融化的女巫、树坑、银鞋（多张 4096）、飞猴、狼 |
| `city` | **第六、八章** | 253 | 城 135、远景森林 28、**市民 51 个文件约 80** |
| `t4` | 第四章地块 | 132 | `T_DeadTree` 系列约 80（主树 8192×4096，两张实测 64 MB） |
| `waste` | 第七、八章 | 85 | 荒原、树 |
| `t5` | 第五章地块 | 68 | 远景森林、花田数据 |
| `ch8` | 第八章 | 59 | 气球等 |
| `forest` | 第 1~5 块、第六、八章 | 57 | 树、石头 |
| `t1` | 第一章地块 | 46 | |
| `shared_cast` | 跨章的几种集合合计 | 约 48 | 稻草人、铁皮人、狮子、斧子等，实际是 8 个包 |
| `ch0` | 序章 | 35 | 埃姆、亨利、奶牛 |
| `meadow` | 第 1、2 块 | 31 | |
| `t2` | 第二章地块 | 29 | |
| `farmhome` | **序章、第八章** | 24 | 见下 |
| `t3` | 第三章地块 | 15.5 | |
| `kansas_t1` | 序章、第一章 | 13 | |
| `ch6` | 第六章 | 7.7 | 独占很少，几乎全和第八章共用 |

**两个特别查的：**

- **第八章和序章共用的农场（24 MB）：** 回家的戏在序章场景里（`Ch8HomeAgain.cs`），所以序章场景引用了第八章的结局旁白图和穿袜子的多萝西。**第一次玩序章的玩家也要下这 24 MB，里面有结局的图。** 代价不大，第一轮不拆。以后把回家做成序章上的叠加场景就能断开，这要动第八章会话的文件，第六步再定。
- **第六、八章共用的市民（约 80 MB，在 `city` 里）：** 第八章的回城用的是第六章整座城，共用 253 MB。这两章要进同一个 `city` 包，不用另外拆市民。两章不会同时运行，走到第八章时缓存里已有。

**每个入口要多少（除 `ui`、`core`、`audio` 外）：**

| 入口 | 引用需要 | 按顺序玩时新增下载（未压缩） |
|---|---|---|
| 序章 | 82 | 82 |
| 第一块 | 164 | 144 |
| 第二块 | 142 | 40 |
| 第三块 | 107 | 26 |
| 第四块 | 228 | 138 |
| 第五块 | 159 | 68 |
| 第六章 | 356 | 268 |
| **第七章** | **410** | 372 |
| **第八章** | **518** | 59 |

**全本下载量（基线后重算，估算）：** 基线整包 830.8 MB（实测）。拆包并压缩图片后不含重复，包只有 LZ4 约 **0.88 GB**，服务器再加 Brotli 约 **0.70 GB**。所以拆包的总下载量大致持平，好处在第一包和内存，不在总量。原来写的 0.65~1.15 GB 作废。

**可选，只影响网页：** 给 `T_DeadTree`（64 MB）和第七章的多张 4096 贴图加网页上限。这会降网页画质，用户定的是“完整版”，不在本方案默认范围里，**等基线内存数字后由总指挥定**。

---

## 3. 假定内容已在本地的代码

搜索范围：`Scripts` 下非 Editor 文件。`WaitForCompletion` 项目代码里 0 处。`Shader.Find` 运行时 0 处。

**Web 上会坏（场景不在内置列表后）：**

| 位置 | 做什么 | 后果 |
|---|---|---|
| `UI/LoadingScreen.cs:89` | 按名字加载场景 | 返回 null，`op != null` 判断后什么都不加载，淡出后留在原地 |
| `World/WorldStreamer.cs:303`（`:305-310`） | 按名字加载地块 | 打警告后放弃，接缝永远关着；**第一块失败时 `Start`（`:80`）走空判断，玩家站在虚空** |
| `Narrative/Ch8Director.cs:233` | 白屏时直接加载农场 | 卡在无限循环（`:234`）里，永远白屏 |
| `Core/ChapterFlow.cs:50-55` | 第一个场景不是主菜单就算“玩过” | 加了 `Boot` 后，**新玩家第一次点开始不进序章**。要把 `Boot` 算作主菜单 |

**同步取字（和拆包无关，基线就坏）：** `GetLocalizedString()` 是 `op.IsDone ? op.Result : op.WaitForCompletion()`（`AsyncOperationUtility.cs:9`），`WaitForCompletion` 在网页上只要没完成就抛（`AsyncOperationBase.cs:178`）。依赖已完成时操作当场完成（`AsyncOperationBase.cs:509-512`），工程又关了语言回退（`m_UseFallback: 0`），所以规则很简单：**这张表没加载完就抛，加载完就不抛。** 表跨场景一直在，**只有换语言才全部丢掉**（`LocalizationSettings.cs:435`）。

| 位置 | 什么时候抛 | 风险 |
|---|---|---|
| `Ch8DirectorHome.cs:805`（`:875`、`:901`），经 `CreditsViewer.cs:38` | **新开页面，在设置里点制作人员**，没人读过 `Ch8` 表。全屏画布已建好，`Update` 每帧报错 | **必坏**（读代码得出，未实跑） |
| `Ch8Director.cs:549`（`Told`） | 回到 `Glinda`、`Farewell` 阶段续玩：不放标题（`:201`），`Ch8DirectorHome.cs:165` 很可能是第一次读这张表。主协程停 | 高 |
| `CreditsViewer.cs:40` | `UI` 表没到 | 中 |
| `Ch8DirectorHome.cs:622`、`Ch6Director.cs:989` | 刚换过语言。主协程停 | 低 |
| `Ch5Director.cs:1399`、`Ch6Director.cs:537` | 刚换过语言。只丢闲话 | 低 |

**修法（`_wip/web-split/sync-strings/`，未放进 Assets，未编译）：** 一处集中。新增 `Loc.TextNow`，只查不等，网页上不可能抛；网页启动时和换语言后 `GetAllTables`（约 0.14 MB）；制作人员用 `Loc.WhenLoaded` 等表到；`Card` 是协程，直接异步等。不逐章预载，那要改九个导演，也挡不住换语言。Windows 和编辑器行为不变。`KeyBindings.cs:199` 是表项上的另一个方法，不等加载，没问题。

**包的释放（读源码后更正，原来写的“要手动释放”不对）：** Addressables 默认 `SceneReleaseMode.ReleaseSceneWhenSceneUnloaded`，场景被卸载时自动放掉句柄和包（`AddressablesImpl.cs:131-150`）。所以 `WorldStreamer.cs:336` 的卸载和单场景切换都不用改。**要在浏览器里看内存确认。**

**不会坏，但要在网页上改行为：**

| 位置 | 说明 |
|---|---|
| `World/WorldWarmup.cs:44` + `Ch0Director.cs:175` | 网页上列表为空，换成提前下载 |
| `Core/ChapterFlow.cs:190,198-200` | 主菜单叠加层。只要主菜单还能加载就不坏，改成走 `ContentGate`，关闭时回收 |
| `UI/PauseMenu.cs:336` | `m_MapScene` 始终是主菜单，走 `:334` 分支，这行实际不走 |
| `Core/DebugHotkeys.cs:27` | 按 `buildIndex` 重载，开发热键。网页版禁用 |

**`Resources.Load`（全部留在第一包，都不会坏）：** `CreditsViewer.cs:31`（可移出）、`ChoiceLettering.cs:78`、`EmeraldCursor.cs:103`、`Ch8DirectorHome.cs:529`、`MenuLayoutData.cs:61,63`、`MapLayoutApplier.cs:34,36`、`UiMotion.cs:40`。

**跨场景查对象：** `Ch4Director.cs:2475` 找 `EC2_FarCity`，它在第五章地块里，**下载慢时第五块可能还没到**。代码已判空，只是城不闪，不会报错。`Ch6Director.cs:306`、`Ch8Director.cs:294` 找本场景的物体。`AutoDoor.cs:36` 找玩家。运行时 `FindObjectsByType` 等 24 处、20 个文件，都查已加载的东西，不依赖下载。

**按场景名判断（Addressables 加载后名字不变，未验证）：** `AudioDirector.cs:165`、`ChapterFlow.cs:186`、`MainMenu.cs:98`、`WorldStreamer.cs:290,314-316`。

---

## 4. 所有入口

**统一入口 `ContentGate`（新文件）**：`Prepare(目标)` 确认所需的包在缓存里，`Open(目标)` 才切场景。**原则：下载完才离开当前场景。** 这样失败时当前场景还在，还能退回。

| 入口 | 代码 | 现在 | 要改 | 等待 | 失败 |
|---|---|---|---|---|---|
| 打开网页 | `Boot`（新） | 无 | 下 `ui`，再开主菜单 | 网页模板自己的进度条，换成自己的页面（`07_release_preflight.md`） | 页面显示说明和重试 |
| 首次开始 | `MainMenu.cs:177` → `:613` | 直接加载序章 | 走 `ContentGate` | 黑底滚动翡翠 + 进度 | 回标题，提示后可重试 |
| 地图选章、读档（点最新的站） | `MainMenu.cs:604,613` | 同上 | 同上。读档没有单独入口，就是选站；第七、八章的进度由 `Stage` 恢复，不受影响 | 同上。可显示大小（“约 N MB”） | 回地图，可重试 |
| 大地图打开 | `WorldStreamer.Start:76` | 加载地块 | 第一块要先下好，**在离开地图前等** | 同上 | 回地图，**不能进空世界** |
| 接缝 | `WorldStreamer.cs:109-110` | 走到附近就加载 | 见第 5 节 | 接缝关着，HUD 角落显示进度 | 接缝继续关着，显示重试；可以回头走 |
| 跨章节场景（序章→1、5→6、6→7、7→8） | `StoryDirector.cs:147`、`Ch0Director.cs:343` → `AfterChapter` | 直接加载 | 本章一开始就后台下下一章。章末没下完就停在黑屏等 | 黑底翡翠 + 进度 | 进度已存（`CompleteChapter` 在前），显示重试或回地图 |
| 第八章回农场 | `Ch8Director.cs:233,242` | 白屏时直接加载，`:234` 死循环 | 第八章开始就后台下序章的包。`:233` 改成先确认再加载；没下完白屏上显示进度 | 白屏 + 进度（保留 N-247 的白） | 白屏不能卡死：提示重试。`Stage` 已存，回地图能续上 |
| 结尾回主菜单 | `Ch8DirectorHome.cs:452` | 回主菜单 | `ui` 可能已卸载，走 `ContentGate` | 黑底翡翠 | 重试 |
| 暂停菜单回地图 | `PauseMenu.cs:334` → `ChapterFlow.OpenMap` | 同上 | 同上 | 同上 | 留在暂停菜单，提示重试 |
| M 键地图、成就 | `ChapterFlow.cs:190` | 叠加主菜单 | 同上。**`ui` 要是没卸载就不用下** | 等的时候游戏已冻结 | 关闭叠加层回游戏，提示 |
| 清档 | `ChapterFlow.cs:127-138` | 回主菜单标题 | 取消后台下载；缓存不清，清档只清进度 | 同上 | 重试 |

**重试和超时：** 打包时给所有组 `m_RetryCount` 3、`m_Timeout` 60。文字进 `UI.tsv`（改之前重新读磁盘，用户可能在 story editor 里改过）。提示用普通 UI 字体，不下字图单。

---

## 5. 大地图接缝

**一个接缝（第 N 章走向第 N+1 章）的时序：**

```
走进第 N 章      → ① 后台下载第 N+1 块的包（不进 WASM 堆，见下）
                    下载完成：接缝这一项算就绪，等后面的条件
满足 Wanted(N+1) → ② 从缓存读包进堆（包整个进堆）
且第 N-2 块已放完    ③ 激活场景：Awake（卡主线程）
                    ④ 分帧铺路和草，每帧 4 ms（ChunkRoot.cs:31）
                    ⑤ 烘导航（单线程上可能卡，未验证）
                    ⑥ Ready，重连 NavMeshLink（WorldStreamer.cs:226）
走到接缝         → 开门条件：本章剧情完成（Hold）且两边都 Ready
走过 40 m        → ⑦ 卸载第 N-1 块之前的块，回收资产（:336-337）
```

**后台下载放在哪：** 推荐**用 JavaScript 的 `fetch` 预取包文件**（一个 `.jslib`，只在网页版），不走 Addressables：

- 只进浏览器缓存，不碰 WASM 堆，不抬高不会回落的堆高水位；进度回传给 C#。
- `Addressables.DownloadDependenciesAsync` 走 UnityWebRequest，源码里缓存逻辑都在 `ENABLE_CACHING` 下（`AssetBundleProvider.cs:425,440`），不缓存时可能是下一遍再丢一遍（未验证）。
- **未验证：** Unity 的 `cachedFetch`（loader 里）能否用上 `fetch` 留下的 HTTP 缓存。第四步先测这条；不行就退回 `DownloadDependenciesAsync`，并量它的堆峰值。

**内存峰值在哪：**

| 时刻 | 地块（去掉 ui、core、音频，估算） | 说明 |
|---|---|---|
| **现状：跨进第三章的前 40 m** | **第 1+2+3+4 块 = 368 MB** | 见下 |
| 修好后：第 2+3+4 块 | 307 MB | |
| 第 4+5 块（N-100 决定常驻） | 296 MB | |
| 第七章 | 410 MB | 单场景，但更大 |
| **第八章** | **518 MB** | **全游戏最高** |

现在有四块同时在内存的窗口：`Update`（`WorldStreamer.cs:108-113`）里，一跨进第三章就要第四块（`Wanted` 是相邻 ±1），而第一块要走进 40 m 且同伴都过去才卸载。第二组已有 `TileStillGoing`（`:174`），第一组没有。**网页上第 N+1 块要等第 N-2 块放完再开始加载**（Windows 不变）。

**堆峰值估算（第八章）：** 剧情包 518（网格加 24% 后大约 600）+ `core` 37 + 音频 84 + `ui` 158~250（如果没卸载）+ 运行时，约 **900~1100 MB**，加上网格的 CPU 副本。现在的 `webGLMaximumMemorySize` 是 2048。**还要加包文件本身：** 手册说包整个留在堆里，而包是 LZ4 的，这部分大约再加剧情包的一半。贴图解压没实测，**这个数字可能差很多，等浏览器数字校正。** 基线的情况是 1060.5 MB 的 data 文件先进内存（不是之前写的 1770 MB），再加载场景对象。`N-100` 的 558 MB 是编辑器量的物体内存，算法不同，不能直接比。

**`k_ReadyTimeout` 怎么改：** 读代码发现它比描述的窄。没加载到的地块 `chunk == null`，`Ready` 返回 false（`:207-208`），**本来就不开门**。超时只在“地块已加载，但切片或烘焙还没完”时生效（`:212`）。所以：

| 情况 | 改成 |
|---|---|
| 没下完或下载失败 | 永远关着，显示进度或重试。**没有超时** |
| 已加载，地面已在，切片或烘焙没完 | 保留兜底（`Chunk` 里有 `Bake` 的 30 s 上限），网页上放宽到 60 s，并打日志。这时地面和路是真的，不会走进空地。**未验证：** 烘焙没完时同伴能否跟上，靠 `KeepCastClose` 兜底 |
| `Load` 返回失败 | 记录失败状态，不再静默 |

`Ready()` 拆成 `Downloaded`、`Loaded`、`Ready` 三态。`NudgeAtSeam`（`:181`）目前只在剧情未完时说话；新增：下载中显示 HUD 进度，不用多萝西的台词（下载是技术问题，不是剧情）。

**还要注意：** 第四章走进第五章时 `k_LoadAhead`（`:51`）只提前 50 m，而第五块要 68 MB；提前下载从第四章开头就开始，够用。第四章走一段路，慢网可能还是不够，所以等待界面必须真的能显示。

---

## 6. Windows 版如何不受影响

**同一工程，两条打包路径，差别只在两处：**

| 层 | Windows（`WindowsBuild.cs`） | 网页（`WebBuild.cs`） |
|---|---|---|
| 场景列表 | `EditorBuildSettings` 全部，不变 | 构建时只传 `Boot` |
| 分组 | 只有本地化的几个组，不变 | **构建时由 `WebGroups.Apply()` 从引用关系生成**，`YBR_Release` 克隆里用，**不提交** |
| 贴图 | 不变 | 构建时写 WebGL 平台设置（RGBA32 改压缩），**不提交**，metas 和主工程都不动 |
| `WorldWarmup` | 照常 | 构建时清空 |
| 运行时 | `ContentGate` 直接转调现在的 `SceneManager` 调用 | `#if UNITY_WEBGL && !UNITY_EDITOR` 走 Addressables |

**可重复：** 分组、贴图设置、清空 Warmup 全由提交的 `WebGroups.cs` 生成，同一提交结果相同，不许手改克隆。它只在 `YBR_Release` 里运行。基线后发现构建会在克隆里留下改动（字体图集被清空、设置哈希、两个材质的旧 `_Color`，还有未跟踪的文件夹 meta），所以开始时先把已跟踪的改动还原到提交，未跟踪的不算，只有 `.cs`、`.asmdef` 被改过才拒绝。结束后从 git 还原，并写 `Builds/web_split_manifest.txt` 记下提交号和分组。

**好处：** 团队每天改资产，分组不会过时，也不用手工维护；Windows 构建完全看不到网页的组（如果组是提交的，`BuildAddressablesWithPlayerBuild` 会把它们也打进 Windows 包）。代价是第一次网页构建时贴图要在克隆里重新导入。

**平时编辑器 Play：** `ContentGate` 在编辑器走现有路径（包括 `WorldStreamer.cs:301` 的 `LoadSceneAsyncInPlayMode`），不下载，不用构建包。Addressables 现有的 Play Mode 设置不动。

**防止走偏：**

1. `YBR/Check/Web Split`（新）：搜运行时代码里 `LoadSceneAsync`、`UnloadSceneAsync`、`SceneManager.LoadScene`，除 `ContentGate` 外出现就报错。同样搜 `.GetLocalizedString()`（`StringTableEntry` 的除外）、`LocalizationSettings.SelectedLocale`、`WaitForCompletion`，除 `Loc`、`GameSettings` 外出现就报错。`WebBuild` 和 `WindowsBuild` 开头都跑。
2. 网页构建后跑重复依赖检查，多于阈值报错；再用 UnityPy 列格式，RGBA32 超过预期就报错。（`invoke_menu` 不反映构建异常，要读报告。见 TEAM §6 第 11 条。）
3. 编辑器开关 `YBR/Dev/Fake Download`：假慢速、假失败，不构建也能走完等待和重试的流程。真实下载仍要在浏览器验证。
4. 每步验收都**对比 Windows 构建**：大小应接近 1992.57 MB，只差新增的代码。

---

## 网页页面和全屏（N-281、N-282）

**模板：** `Assets/WebGLTemplates/YellowBrick/index.html`，由 `WebBuild.ApplySettings` 设 `PlayerSettings.WebGL.template`，`ProjectSettings` 不提交。页面上的游戏名只在脚本开头 `TITLE_ZH`、`TITLE_EN` 两行。Windows 不读这个文件夹。

**流程：** 页面一直铺满窗口。加载中任何时候点一下就进全屏；加载完还没点，封面停在“点一下开始”，写明这是浏览器的规定。这一下点在封面上，不会按到游戏里的东西。代价是游戏在封面后面已经开始运行，主菜单开头的动效可能被错过。退出全屏后，右上角出现一个小的“全屏”按钮。不自动重进，因为长按 Esc 是玩家自己要退出。

**查证结果：**

| 问题 | 结论 | 依据 |
|---|---|---|
| 指针锁定时键盘锁定是否生效 | **生效。** Esc 不会释放指针，事件传给页面，所以和 Windows 一样由 `CursorController` 自己放开、`PauseMenu` 打开 | Chromium `exclusive_access_manager.cc`：键盘锁定要求长按时直接返回 false，不交给全屏和指针锁定控制器。规范也写明 Esc 可以锁定。**未在浏览器实测** |
| 长按多久 | 规范和文档写 2 秒，当前 Chromium 源码是 1.5 秒。页面不写秒数，提示由浏览器自己显示 | `keyboard_lock_controller.cc` |
| 长按时游戏看到什么 | 按下时事件已经传给页面，菜单先打开，到时间才退出全屏 | 同上 |
| 权限弹窗 | **不会有。** Chrome 131 曾计划要求权限，后来决定不上线 | Chrome 官方博客的更新说明 |
| 什么时候上锁 | 只在 JavaScript 进入的全屏里有效。按 Chrome 的示例，在 `fullscreenchange` 里上锁、退出时解锁。F11 全屏没有键盘锁定 | Chrome 文档、规范 |
| 火狐、Safari | 没有这个 API。Esc 退出全屏并放开指针，`CursorController.LockLost` 再由 `PauseMenu.OnLockLost` 打开菜单。之后点右上角回全屏。指针没锁时按 Esc 只退全屏，游戏收不到 | MDN，Chrome 文档，读 `CursorController.cs`、`PauseMenu.cs:141` |
| 安全上下文 | `navigator.keyboard` 只在安全上下文存在。localhost 和 https 可以；线上 http 没有，退化成上一行 | 规范 `[SecureContext]` |
| Safari 前缀 | 全屏同时处理 `webkit` 前缀。iPhone 上没有全屏，就不等点击 | |

**要留意：** 画布从 960×600 变成铺满屏幕，分辨率上去了，帧率可能明显下降。如果高分屏吃不消，再考虑 `config.devicePixelRatio`，这会降低清晰度，要用户定。

---

## 第一步实测（2026-11-10，克隆 `d3079f03`，只拆第七章，快速构建不压缩）

**数字（Sonnet 的报告）：** data 1060.52 → 867.13 MB，第七章包 471.11 MB，合计 1126.53 → 1405.51 MB，构建 1356 秒。这些都是 LZ4 后的大小。解析用的是 `dump_web.py` 和新的 `bundle_dupes.py`、`picture_fix.py`，下面的 MB 是原样大小。

### 多出来的是什么：存了两份

第七章包原样 924.2 MB，其中 **533.5 MB 在 data 里也有一份**，只在包里的是 390.7 MB。另有两个大着色器（10.77、8.22 MB，就是 `OzFoliage` 和 `Lit`）也是两份，它们没有名字，没算进 533.5 里。

| 存了两份的 | 原样 MB | 为什么第七章会引用它 |
|---|---:|---|
| 贴图 | 379.2 | 主要是全部章节的字图 `LT_ch_title/number/name`（每张 8 MB，没压缩），还有地图图、菜单图。第七章场景里有暂停菜单和标题卡 |
| 音频 | 84.3 | 全部 328 个。场景里的 `AudioDirector` 引用全部音频（`AudioArt.Clips()`） |
| 网格 | 35.4 | 多萝西、托托、同伴、荒原共用的东西 |
| 字体 | 32.9 | 文楷 24.6 MB、Noto 等，UI 用 |
| 着色器 | 约 19 | 见上 |

最大的 30 项：文楷字体 24.6 MB，其后 29 张都是 2048×768 的 RGBA32 章节字图，每张 8 MB（`bundle_dupes.py` 的输出）。只在包里的大项是第七章自己的东西：融化的女巫、银鞋、树坑各三张 4096 贴图（每张 10.7~21.3 MB）、`Walls` 网格 13.9 MB。

**原因：内置场景和包都引用的资产，Unity 一定各打一份。** 包不能引用 data 文件里的资产，只能自己带一份。方案第 1 节和第 7 节第一步写了“这步故意带重复”，当时估算第七章包原样约 665 MB，实测 924 MB，估少了。原因是没想到暂停菜单、标题卡和音频会把全部字图和音频带进每个章节场景。

**修法：** “共享资源留在主包”做不到。只要引用它的场景还在内置列表里，包就会再带一份。共享组也一样：内置场景引用共享组里的资产，data 里还是会再带一份。只有第二步的结构能消掉重复：只留一个几乎为空的 `Boot` 场景，其余场景全部进包，共享的东西（字图、字体、音频、着色器、角色）按引用关系自动分到公共组。所以**建议直接做第二步**，第一步的包只用来验证下载、失败回地图和紫色物体这几条路。

### 162 张图为什么没压缩：边长不是 2 的幂，而且开了 mip

**不是“边长不是 4 的倍数”。** 探针里没压缩的有 768×256、2048×768、1024×720，都是 4 的倍数。规律是：

- 163 张在网页设成 Compressed 后，**唯一压缩成功的 `UI_SliderKnob` 是 2 的幂**（DXT5）。
- 没压缩的 162 张**全部**是非 2 的幂、`npotScale: None`、开了 mip（`.meta` 实查，`MenuUi.cs:158-189,255-260` 统一这样设）。
- Windows 构建同样如此。那 64 张能压成 DXT1 的非 2 的幂图，都没开 mip（第 1.1 节）。

结论：**非 2 的幂且带 mip 的图，Unity 不做块压缩。** 这条是从两次构建的实测规律得出的，没找到 Unity 文档依据。

**修法（只在克隆里、只在拆包构建时，`WebGroups.CompressPictures` 多做一步，构建后从 git 还原，Windows 不受影响）。用户 2026-11-10 说“审视后没问题就直接开干”；审视时推翻了我原先推荐的拉伸：**

| 做法 | 全游戏原样 | 结论 |
|---|---|---|
| 现状 | 476.8 MB | |
| 拉伸到下一个 2 的幂（`npotScale = ToLarger`） | 166.2 MB | **不能用（审视时推翻）。** `LetteringLabel.cs:94`、`ChoiceLettering.cs:60`、`MainMenu.cs:692`、`Ch8DirectorHome.cs:871` 都按 `picture.width/height` 定尺寸，裁剪框（`MenuUi.InkRect`）是建场景时按原图烘好的，拉伸会让字图变形 |
| 补到 4 的倍数 | | 同样改了尺寸，裁剪框会错开。不做 |
| **采用：边长是 4 的倍数的关掉 mip**，尺寸不变 | **约 190 MB**，93 张从 352.6 降到 65.9 | 其余 75 张边长不是 4 的倍数（约 124 MB），仍不压缩。代价是缩小显示时字边可能有锯齿 |

开关是 `WebGroups.k_MipsOffToCompress`，暂存在 `_wip`，等编辑器空出来再放进 Assets（2026-11-10 编辑器被录制占着）。放进去后**要重跑 Probe 确认，再让用户拿 `Builds/Web` 和 `Builds/WebStep1` 对比字图边缘**。没在浏览器里看过。

### 那个错误

和基线一样，来自 `com.unity.pipeline` 的 `PipelineRuntimeBuildProcessor.cs:66`，播放器里没有这个包，没有后果（第 1 节）。不用管。

### 构建后克隆里的改动

都是噪音，日志能对上：

- 三个 SDF 字体：构建开始和结束时都被重新导入（`split1.log:304-306,1662-1666`）。
- `ProjectSettings.asset`：`ApplySettings` 每次都写。
- `Ch3_ForestFloor.mat`、`Ch4_ForestFloor.mat`、`OzGround.mat`：打开时被补上旧的 `_Color`。

**加进 `Restore` 没用。** 它们大多是 Unity 退出时才写回磁盘的，在 `Restore` 之后。现在的 `Apply`/`Probe` 开始时已经会把已跟踪的改动还原到提交，所以不用 Sonnet 手工还原。所以只补一处：把 `ProjectSettings/ProjectSettings.asset` 也加进开始时的还原范围（原来只管 `Assets/AddressableAssetsData`、`Assets/_Project` 和 `EditorBuildSettings.asset`）。已写进 `_wip` 里的 `WebGroups.cs`，和关 mip 一起放入。

### 修好后多大（估算，未构建）

| 结构 | 第七章包 | data（第一包） |
|---|---|---|
| 实测：第一步 | 471 MB | 867 MB |
| 第一步结构，只修图片（关 mip） | 约 330 MB（原样约 670） | 约 750 MB（原样约 1290） |
| **第二步结构 + 修图片** | **约 200 MB**（原样约 390，只剩自己的） | 第一包约 70 MB 原样，下载约 32 MB（第 1 节表格最后一行），再加 wasm |

LZ4 压缩率用这次实测：包 471/924 约 0.51，data 867/1566 约 0.55。第二步各公共组的大小要等第二步实际分组后才知道。

## 第二步实测（2026-11-10，克隆 `a9f114fd`，`BuildSplitFast`，只留 Boot）

工具：`pack_overlap.py`（同名资源出现在几个包里、一组场景要哪些包、每个包解开后多大），Windows 用 `dump_build.py` 前后对比。

**总量：** 1053.31 MB（第一步 1126.53）。data 21.21 MB，wasm 66.49 MB，其余是 44 个包。

**包之间的重复：** 24 个同名资源在两个以上的包里，多出的副本合计最多 22.2 MB（解开后），约占全部的 2%。按名字比，同名不一定是同一个资源（三块地块的 `Ch1_Ground_Tile`、几个场景的 `Cumulus` 多半是各场景自己生成的网格），所以这是上限。最大的一个是 `tripo_node_ab0491ca`（2.4 MB，在 5 个包里）。不用为此改分组。

**一组场景要下载多少（LZ4，就是网络上传的字节，服务器再压一层的话更少；“解开”是包解压后的大小）：**

| 场景 | 包数 | LZ4 MB | 解开 MB |
|---|---:|---:|---:|
| 主菜单 | 8 | 113.1 | 217.2 |
| 主菜单 + 序章 | 15 | 297.6 | 465.3 |
| 大地图：World + 第 1~5 块 | 25 | **406.1** | **686.0** |
| 大地图：World + 第 1 块 | 18 | 272.6 | 463.0 |

大地图那 406.1 MB 里，已经在主菜单和序章下载过的有 197.4 MB（`shared_04` 97.8、`shared_03` 50.5、`small` 34.4、`09`/`15`/`11` 14.4、引擎和文字表 0.3）。只经过主菜单的（读档直接上地图）已有 50.8 MB。**前提（未验证）：** 浏览器把下载过的包缓存下来了，不然要重下。

### 首次打开到标题页

| 文件 | MB |
|---|---:|
| wasm | 66.49 |
| data（Boot + 引擎） | 21.21 |
| framework.js + loader.js | 0.51 |
| 主菜单 8 个包（`mainmenu` 62.28 + `shared_03` 50.51 + 引擎/文字表 0.31） | 113.1 |
| **合计** | **201.3** |

10 MB/s 约 20 秒，2 MB/s 约 101 秒。这是快速构建（不压缩）的数；正式构建 wasm/data 再加 Brotli 会更小（未测）。主菜单自己的包 62 MB 偏大，是标题页那几张大图和场景，第三步可以再看。

包和 data 之间不再存两份：data 只剩 21 MB（Boot 和引擎），`bundle_dupes.py`（比 data 和包）已没有意义，改用 `pack_overlap.py` 比包和包，结果见上。

### 进大地图的两种做法（只算数，未写代码）

- **甲（现在的代码）：** 整组 25 个包先下完再进。
- **乙：** 先下 World + 她所在那块（下表按第 1 块算），进去后按距离在后台下第 2~5 块，没下完的接缝先关着。

| | 要等的下载 | 10 MB/s | 2 MB/s |
|---|---:|---:|---:|
| 甲，从序章过来 | 208.7 MB | 21 秒 | 104 秒 |
| 甲，读档直接上地图 | 355.3 MB | 36 秒 | 178 秒 |
| 乙，从序章过来 | 75.2 MB | 8 秒 | 38 秒 |
| 乙，读档直接上地图 | 221.8 MB | 22 秒 | 111 秒 |

乙进去后还要在后台下 133.5 MB；第 4 块最大（自己 64.8 MB）。如果她不在第 1 块（比如从第六章回来在第 5 块），乙的第一段等待要按那一块重算。

**内存（未验证，Shift+Esc 实测为准）：** 甲进去时就持有全部 406 MB 的包；乙进去时 273 MB，后台下完也是 406 MB，**上限一样**，乙只是先少等。包按 LZ4 原样留在内存里（未在网页上验证），载入场景后的资源另算，最多是解开的 686 MB，实际只载入用到的部分。

### 浏览器试玩清单（用户，第二步包）

打开：`python tools/web_split/serve_web.py D:\GameDev\YBR_Release\Builds\WebStep1`，浏览器开 `http://localhost:8080`（要 localhost，不要 IP）。开 DevTools 的网络面板；Shift+Esc 是 Chrome 任务管理器，看内存。

1. **首次打开：** 先清这个网址的浏览器数据。到标题页要多久，标题页的图和字正常。
2. **新玩家：** 点开始，应该进序章（不是地图）。序章走完到地图。
3. **大地图：** 从地图进大地图，先看到底部绿线走完再进。记下等了多久、进去后 Shift+Esc 里这个标签页的内存。
4. **走遍接缝：** 第 1~5 块之间每条接缝都走过去，不应有空洞、卡顿；走路时网络面板里不应再出现 `.bundle` 请求。
5. **M 键地图：** 大地图上按 M，打开、关闭，回到原处。
6. **第六、七、八章：** 从大地图进去，再回大地图，位置对、接缝正常。第八章走到回家，白屏后到农场。
7. **刷新后再进：** 刷新页面，读档进大地图，看等待是否变短（看包有没有被浏览器缓存）。
8. **断网：** DevTools 网络面板选“离线”，从地图进一个还没去过的章节或大地图：应回到地图，不卡在黑屏或站在虚空里。恢复网络后能正常进。
9. **字：** 中英文切换后，标题、暂停菜单、对白都有字，不出现空白或键名。

### Windows

新旧 Windows 构建（`Windows` 对 `Windows_b5db62fd`）用 `dump_build.py` 逐个对象比：180920 → 180922 个对象，总量 1894.41 MB 不变（相差 0.0002 MB），图片格式统计完全相同。只多了两个 `MonoScript`（新脚本的登记，84 和 68 字节），`MonoManager` 多 88 字节，`level1` 里一个脚本组件少 8 字节。资源一个没变。

---

## 第三步：大地图先下所在块（用户选乙，2026-11-10，`3b77be77`，已构建，浏览器未验证）

- 进大地图前只下 World 和她所在那块（地图选的章，否则存档章），绿线显示；失败重试 3 次（间隔 2、4 秒），都失败回地图（`LoadingScreen`）。
- 进场后 `WorldPrefetch` 按远近在后台下其余地块，一次一个，前方优先；加载界面在或有地块正在打开时不开始新的下载。每块下完在控制台记一条 `[YBR] World: ChN_Tile fetched in the background ...`，含超过 0.1 秒的帧数。
- 没下完的地块不打开，接缝照原逻辑关着。她离接缝 9 米内、对面没下完、剧情本会放行时，右下角用 HUD 字体显示 `seam_downloading`（「前面的路还在下载…… N%」），下完淡出、接缝打开。
- 后台失败 3 次先放下；她走到那条接缝时再试 3 次，仍失败回地图。
- `ContentGate.Fetch` 按场景记账，失败只忘掉那一次下载，再调就是重试。语言判断用 `GameSettings.CurrentLanguage()`，不碰 `SelectedLocale`（48173bb7）；文字表还没载入时每秒最多再问一次。
- Windows：场景不在包里时 `Fetched` 恒为真，`WorldPrefetch` 不启动、不建 UI。
- **构建实测（克隆 `3b77be77`，Sonnet）：** 快速网页包 `Builds\WebStep1` 1053.36 MB（第二步 1053.31），data 21.21 MB，wasm 66.54 MB，唯一的错误还是 Subtarget 那条（第 1 节，无后果）；data 里能找到 `WorldPrefetch` 和 `seam_downloading`。第二步的快速包被这次覆盖，没保留。
- **Windows（`dump_build.py`，新 `Windows` 对 `Windows_a9f114fd`）：** 对象 180922 → 180923，总量 1894.41 MB 不变，图片格式统计完全相同；只多一个 `MonoScript`（`WorldPrefetch` 的登记，96 字节），`MonoManager` 多 44 字节。资源一个没变。
- **浏览器试玩（用户，快速包，`serve_web.py`）：** ① 从地图进大地图，绿线只走一段，比第二步短；② 进去后网络面板里其余地块的包一个接一个下，控制台有 `fetched in the background` 日志，记下超过 0.1 秒的帧数；③ 网速调慢 3G 快速走到下一条接缝：右下角出现「前面的路还在下载…… N%」，接缝关着，下完提示消失、能走过去；④ 读档在第 3 块，先下的是第 3 块；⑤ 离线走到没下完的接缝：重试后回地图；⑥ Shift+Esc 记刚进去和全部下完后的内存；⑦ 六七八章进出、M 键地图照常。
- 上线：用户试过第三步快速包后，在克隆里用 `BuildSplit` 出 Brotli 正式包，到标题页估约 145 MB（wasm 约 11.2 + data 约 20 + 主菜单包 113.1，未测）；上传 R2 前先过 `r2_check.py`。

---

## 气球彩蛋：按需下载的场景（2026-11-11，只改了 WebGroups，未构建）

`BalloonRide`（约 5 MB，`WorldStreamer.OpenRide` 经 `ContentGate` 打开）和其他场景一样有自己的包，乘坐时才下载。它在 `WebGroups.k_OnDemandScenes` 里，**不参与共享资源的分组**：

- 只有它用的资源留在它自己的包里。
- 它和两个以上场景共用的资源，留在那些场景原来的共享组里（乘坐时 World 和地块已经在内存，不用重下）。
- 它只和另一个场景共用的资源，放进那个场景自己的组，只存一份，那个场景下载的东西不变。

所以它不会拆开别的组，也不会把东西挤进 `Web_Shared_Small`（主菜单和大地图都要下这个组）。构建后清单里有一行 `on demand: BalloonRide: …` 记三类各多少。它直接引用的 23 个资源里，17~19 个和第 1~8 章及地块共用，2 个和主菜单、World 共用。refcheck（HEAD）：17 个场景，0 个断引用。

---

## 气球的翡翠城：参与分组（2026-11-11，只改了 WebGroups，未构建）

`BalloonCity`（乘气球会话生成：1066 个渲染器，155 个网格、97 个材质，全是第六章的资产文件，没有只存在场景里的网格；不含王座厅和门房；保留 LODGroup）坐气球前单独预取，开场后卸载并 `ContentGate.Release`。它**参与**共享分组，所以第六、八章的共用组（现在的 `Web_Shared_01`，LZ4 194.4 MB）会拆成「第六、八章和城都用」（城的外观）和「只有第六、八章用」（人物、室内）两组，第六、八章要下的总量不变。含它的组在 `WebGroups.k_NeverSmallScenes` 里，**再小也不并进 `Web_Shared_Small`**。估算（未构建）：气球多下城的外观约 125 MB LZ4、约 250 MB 解开；王座厅、门房没复制，比这个估算还少约 28 MB（解开后）。

---

## 7. 实施顺序

每步在 `D:\GameDev\YBR_Release` 构建（TEAM §6 第 11 条：Sonnet，batchmode），用户在浏览器验证。写进 `Assets` 前跑 `guard.ps1`（第 12 条）。

**构建时长（基线实测）：** 整次 6398 秒。总指挥核的 Brotli 约 90 分钟。文件时间能确认的是 `webgl.data` 13:48 写完、Brotli 后的 data 14:31 写完，这一段 43 分钟；13:01 已有过一版 `webgl.data`，前面有没有另一轮 Brotli 要看 Sonnet 的日志。

**测试构建不做 Brotli：** 整包用总指挥加的 `WebBuild.BuildFast`，拆包用 `BuildSplitFast`（第一步的补丁，已按新版 `WebBuild.cs` 重做）。内存、帧率、画面、紫色物体和下载失败的路径都和压缩无关，只有量下载大小和发布才要 Brotli。第二步之后 data 文件变小，Brotli 也会变短，包不走 Brotli。

**已知缺陷归哪一步（总指挥 2026-11-09 问）：**

| 缺陷 | 归哪步 | 为什么 |
|---|---|---|
| 第七章下载失败 | **第一步必修** | 第一步新引入的路径。回地图，`MainMenu` 重新加载，不会卡在 `m_Leaving` 的黑幕后 |
| 第八章回农场白屏（`Ch8Director.cs:233-234`） | 第二步 | 序章第一步还在 data 里，不会发生 |
| `Boot` 让新玩家进不了序章（`ChapterFlow.cs:50-55`） | 第二步 | 第二步才加 `Boot` |
| 第一块下载失败站在虚空（`WorldStreamer.cs:76-81`） | 第三步 | `World` 和地块第三步才进包 |
| 同步取字 | **不算拆包，基线问题，先于第一步修** | 见第 3 节和下表 |

**基线上就可能坏的（和拆包无关，单独列）：**

| 问题 | 风险 | 位置 |
|---|---|---|
| `SelectedLocale` 同步读，全黑 | **已发生，已修**（`48173bb7`） | 五个文件 |
| 同步取字 | 制作人员必坏，第八章续玩高风险；逐处见第 3 节。修法已备好。更正：我原来把回家开场标为高风险，读完流程发现之前已有异步读取；把 `Told` 标为低风险也不对 | `Ch8DirectorHome.cs:805`、`Ch8Director.cs:549` 等 |
| 整包进堆撑爆 2 GB | 未测 | 全局 |
| 地块切片或烘焙超过 20 s 时门照开 | 网页单线程更慢，未测 | `WorldStreamer.cs:212` |
| 低通滤波静默失效、默认画质是流畅档 | 不报错，听感和画面不同（`07_release_preflight.md`） | `AudioDirector.cs:68,74`、`GameSettings.cs:89` |

**第七章的导演没有同步取字。** 修法的文件归各章会话和共享脚本，由总指挥派。

| 步 | 做什么 | 改哪些文件 | 用户看什么 | 怎样算失败，怎么回退 |
|---|---|---|---|---|
| **1 证明路可行** | 只拆第七章（`Ch7_WickedWitch` 进一个包，含依赖）；网页压缩 RGBA32；清空 `WorldWarmup`。**第七章包会带重复（约 665 MB 未压缩），这步故意不解决。** 第七章下载失败时回地图 | 新：`Core/ContentGate.cs`、`Editor/WebGroups.cs`。改：`Editor/WebBuild.cs`、`UI/LoadingScreen.cs:89`（暂存在 `_wip/web-split`，见 `STEP1.md`） | ①标题和字图**和基线比是否变糊**；②从地图进第七章，有无紫色物体、进度线；③第六到七到八章接得上；④内存；⑤断网进第七章回到地图 | 改跑 `WebBuild.Build` 就回到整包，不用改代码。要彻底退掉就 revert。**验收：Windows 包 1992.57 MB，只多 `ContentGate` 的代码量。三次走不通就停下报告** |
| **2 独立场景全拆、消重复** | 加 `Boot`，`ui`、`core`、序章和第六、七、八章全进包；自动分组；回农场和叠加层走 gate | 改：`ChapterFlow.cs:50-55,190-200`、`MainMenu.cs`、`Ch8Director.cs:233-244`、`Ch8DirectorHome.cs:452`、`WebGroups.cs`；新：`Boot.unity`（`MenuBuilder` 生成） | 首次打开到标题多久；新玩家点开始是否进序章（清浏览器数据测）；序章→地图→第六、七、八章；第八章回家；M 键地图 | 新玩家没进序章：查 `FirstScene`。大地图这步还是整包，可以照常走 |
| **3 大地图拆包（没有预取）** | `World` 和地块进包；`WorldStreamer` 三态；网页上第 N-2 块放完才加载第 N+1 块；接缝等待显示 | 改：`WorldStreamer.cs`（`Load`、`Ready`、`Release`、`Wanted`）、`Hud.cs`（进度）、`UI.tsv` | 从第一章走到第五章，**每个接缝**。DevTools 限速 Slow 4G：走到接缝是否关门、有等待、下完才开；回头走；记任务管理器峰值 | 走进空地：立刻回退。卡顿明显：记 `LoadingScreen` 和 `ChunkRoot` 日志 |
| **4 后台预取和断网** | `.jslib` 预取；`Ch0Director.cs:175` 换成预取；每章开始预取下一章；重试界面 | 新：`Plugins/WebGL/*.jslib`；改：`ContentGate.cs`、`WorldStreamer.cs`、`Ch0Director.cs`、`StoryDirector.cs`、`Ch8Director.cs` | 正常网速走接缝，**基本不应看到等待**；下载中断网再恢复；关标签页再开（只重下没下完的）；无痕模式 | 预取用不上缓存（第 5 节未验证项）：退回 `DownloadDependenciesAsync` 并量堆峰值 |
| **5 入口逐个过** | 第 4 节表格每一行的失败路径 | 按需 | 每行测一遍：选章、读档、清档后重开、结尾回主菜单 | 按行修 |
| **6 按数字决定** | 音频按章拆（解码内存）、字图按语言加载、字体静态图集、回家叠加场景、网页贴图上限 | 看基线和第三步的内存 | 听和看，内存对比 | 每项单独回退。贴图上限会降网页画质，**总指挥定** |
| **7 上线前** | 真实服务器：跨域、压缩头、`ETag`、版本目录；发新版时老页面还能跑；换加载页 | 托管地点要用户定 | 国内网络关 VPN 测首屏（用户在中国）；发两个版本切换 | 服务器设置问题，不影响游戏 |

**每一步都不应改变 Windows 包的内容**（第 6 节第 4 条每步核对）。共享脚本的改动在 Windows 上只是转调现有调用，但改的是共享文件，要总指挥派，也要按 TEAM §6 的规矩跑编译检查。

---

## 8. 要等的基线数字

已到：data、wasm、framework 大小；RGBA32 和树贴图；单次构建时长（第 1、7 节）。

还在等：

1. **页面在 2 GB 上限下能不能跑起来。** data 文件 1060.5 MB 先进内存，再加载场景。**跑不起来也是一条数据**，说明第一步更紧迫。用户在测。
2. 浏览器任务管理器：标题页、序章、第一章的内存；音频解码的实际占用。用户在测。
3. 字图、着色器、同步取字有无报错。用户在测。
4. `Probe` 的结果：每张图在网页 Compressed 下实际变成什么格式。跑法已发给 Sonnet，**要先把 `WebGroups.cs` 提交进 Assets 才能跑**，等总指挥确认。

**脚本：** 都在 `tools/web_split/`，README 写了怎么跑。

---

## 来源

- [Unity 手册：Memory in Unity Web（6000.3）](https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/webgl/develop/memory)：包直接下载到堆，堆最大 4 GB，自动扩容在浏览器分配不到连续内存时可能崩溃
- [Unity 手册：Web 上的 AssetBundle（6000.2）](https://docs.unity3d.com/6000.2/Documentation/Manual/webgl-assetbundles.html)：包整个留在内存直到卸载；Web 不支持文件系统缓存，由浏览器缓存响应；用 LZ4，可在服务器上再加 gzip 或 Brotli；LZMA 不可用
- [Unity 手册：Audio in Web（6000.0）](https://docs.unity.com/en-us/engine/6000.0/manual/platform-specific/webgl/develop/audio)：Streaming 不支持；Decompress On Load 用 AudioBufferSourceNode
- [Unity 手册：Web 移动端优化（6000.3）](https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/webgl/building-distribution/web-optimization-mobile)：Brotli 只在 HTTPS 下原生支持
- 本地包源码：`com.unity.addressables` 的 `AssetBundleProvider.cs`；`com.unity.localization` 的 `LocalizedString.cs`
- 网页基线（`12dcf761`）、旧网页构建 `Builds/Web`（10-27）、Windows 最终构建（`d40edce3`），都只读解析
