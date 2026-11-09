# 网页包体与按章加载方案（2026-11-09 重写）

> **用户决定（2026-11-09）：** 网页版是完整版，走按章加载，不用等全部章节下完才能进；不做试玩版。大地图要后台提前下好下一章；没下完就关着接缝并显示等待，不能走进空地（`WorldStreamer.k_ReadyTimeout` 的“20 秒后照开”要改）。Windows 和 Steam 版继续全本地，不走这条路，也不能为网页版降画质。

> **状态：** 总指挥 2026-11-09 批准第一步，等基线数字后开工。第一步的代码暂存在 `D:\GameDev\_wip\web-split\`（`STEP1.md` 写了放法和验收），**没放进 Assets，没编译过，网页版没有在新结构下构建过**。网页基线构建（Sonnet，`D:\GameDev\YBR_Release`）的数字还没到。分析脚本在 `tools/web_split/`。文中标“实测”的来自 Windows 最终构建或 10-27 的旧网页构建；标“估算”的是按引用关系推算的；标“未验证”的只读过代码或文档。

## 结论

1. **按章加载可行，但第一包的主因不是音频。** 第一包减不下来，主要是 88 张没压缩的图（实测 451 MB，原因见第 1.1 节）和 `WorldWarmup` 把第一章整块拉进 `Resources`（约 207 MB）。音频实测只有 31.2 MB。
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
| 音频解码占内存 | 328 个音频都被场景引用，288 个是 Decompress On Load（实测）。手册说这种用浏览器的 AudioBufferSourceNode，会解码成未压缩数据，所以 31 MB 的实际占用会大很多 | 未测解码后多大。基线在浏览器里看，第六步处理 |
| 总下载量变大 | 压缩率有两个校准点且差很多：旧网页包 Brotli 0.77（145.6 / 189.2 MB），Windows zip 0.44（877.8 MiB / 1992.57 MB）。包用 LZ4，只会更低效 | 全本下载量目前只能说 **0.6~1.4 GB**（估算）。服务器能否再加压未验证 |
| 代码假定内容已在本地 | 第 3 节列全 | 三处会坏，八处同步取字有条件地坏 |
| 不走大地图的入口 | 第 4 节逐个列 | 全部经过统一入口 `ContentGate` |
| 下载失败 | Addressables 现在 `m_RetryCount: 0`、`m_Timeout: 0`；`WorldStreamer.Start` 第一块加载失败时玩家会站在虚空里 | 第 4 节统一处理，第四步断网逐一测 |
| 更新时新旧不匹配 | 用户说以后还可能改游戏 | 每版一个不可变的目录，旧版保留一段时间。第七步实测 |
| 浏览器缓存不可靠 | 旧网页包的 loader：`.bundle` 走 `must-revalidate`，要求服务器给 `ETag` 或 `Last-Modified`（实测读 loader）。无痕或被清后要重下 | 重下不能报错，第四步测 |
| 服务器设置 | 托管地点用户还没定。Brotli 只在 HTTPS 下被浏览器原生支持（手册） | 第七步在真实服务器测 |
| 着色器丢失 | 按包构建可能丢变体，出现紫色物体 | 第一步就验证 |
| 激活场景卡顿 | Windows 序章 1.59 s；网页单线程（`webGLThreadsSupport: 0`），导航烘焙的“异步”很可能也卡主线程（未验证） | `LoadingScreen` 和 `ChunkRoot` 已有日志，浏览器控制台读 |
| 内容还在改 | 手工分组会马上过时 | 分组由构建时按引用**自动生成**，见第 2 节 |
| 编辑器测不出 | 平时 Play 不走下载路径 | 编辑器加“假慢速、假失败”开关测流程，真实下载每步进浏览器 |
| **主菜单叠加层吃内存（新）** | 按 M 把整个主菜单叠加载入（`ChapterFlow.cs:190`），关闭时只卸场景（`:200`），不回收资产。未压缩时它引用 499 MB | 压缩后约 158~250 MB。第二步关闭时回收，第三步量峰值 |
| **同步取字（新）** | Localization 包自己写明 `WaitForCompletion` 不支持 WebGL；表没有预载标记（`m_PreloadBehavior: 1`，表的标签只有 `Locale-*`） | 基线就可能暴露，见第 3 节 |

---

## 1. 第一包：引用了什么

**方法：** 用 UnityPy 只读解析 Windows 最终构建的 `YellowBrickRoad_Data`，得到每个对象的真实大小和格式；再从 11 个场景和 `Resources` 顺着 guid 走引用，把两边对上。对账：按引用算出的不重复总量 1890 MB，Windows 实际 1992.57 MB（含引擎 DLL），对得上。

**实测：`sharedassets0`（主菜单）491 MB，其中贴图 457 MB、字体 33 MB；`resources.assets` 325 MB，其中贴图 301 MB、网格 20 MB。**

| 排名 | 来源 | Windows 实测 | 网页未压缩（估算） | 为什么 |
|---|---|---|---|---|
| 1 | **第一包 88 张图是未压缩的 RGBA32** | 451 MB | 451 MB | 绝大多数的导入设置是压缩（`textureCompression: 2`，High Quality），产物却没压缩：全项目这种设置的 96 张全部如此。旧网页构建同样如此（实测），**所以网页版也中**。原因未查明 |
| 其中 | 章节字图 `LT_ch_title/number/name`（54 张，中英各一份） | 305 MB | 305 MB | `LT_ch_title`、`LT_ch_number` 每张 8 MB |
| 其中 | `UI_MapStop` 8 张、`UI_MapBackdrop` | 96 MB | 96 MB | 地图用 |
| 2 | **`Resources/WorldWarmup.asset`** | `resources.assets` 的大部分 | 约 207 MB | 列表把 `World` 和第一章地块的网格、贴图、材质都引用进 `Resources`（`WorldBuilder.cs:45-72`）。整个 `Ch1_Tile` 都在里面：`sharedassets3` 实测只有 0.1 MB |
| 3 | 字体（文楷 ttf 24.6、Noto 7.9） | 33 MB | 33 MB | 动态字体要带完整 ttf（`07_release_preflight.md`） |
| 4 | **`World` 引用全部音频**（已知的那条） | 31.2 MB | 31.2 MB | `AudioArt.Clips()`（`WorldBuilder.cs:338`、`Ch0GrayboxBuilder.cs:218`）。**比原来以为的 58 MB 小**，主要问题是解码后的内存 |
| 5 | `UI_Card_Ch1..8`、多萝西、托托、篮子 | | 约 43 MB（公共层） | `World` 自身需要 |
| 6 | 设置引用的 URP 贴图等 | 7 MB | 约 7 MB | 减不了 |
| 7 | `CreditsAssets`（`N8_Shoes_Tall`、结束字图） | 约 3.5 MB | 约 3.5 MB | 可移出 |
| 8 | `UiMotion`、版式 JSON、TMP 默认资源 | | 约 3.4 MB | 常驻，不大 |
| 9 | **Localization 全部** | 0.13 MB | 0.13 MB | 实测四个包合计不到 0.14 MB，**不用动，留本地** |

引擎：旧网页包 wasm 11.4 MB、framework 0.08 MB（已压缩，10-27 实测）。

**怎么断开，第一包能减到多少（网页未压缩，估算）：**

| 操作 | 影响 Windows 吗 | 减后大小 |
|---|---|---|
| 现状：主菜单 + World + Resources + 音频 + 设置 | | 约 **750 MB** |
| 去掉 `WorldWarmup`：网页构建时清空列表，`Begin` 读到空表自然什么都不做（`WorldWarmup.cs:11` 注释写明了；未实跑） | 否 | 约 544 MB |
| 音频移出第一包（随 `World` 进公共层） | 否 | 约 513 MB |
| **只在网页平台把压缩设置从 High Quality 改成普通 Compressed**（54 张边长是 4 的倍数的能压，332 MB 降到约 83 MB） | 否，只写 WebGL 平台设置 | 约 **264 MB** |
| 边长不是 4 的倍数的 39 张（123 MB：`UI_MapStop` 64、Logo 18、`LT_menu` 16、`LT_ch_name` 11 等）压不了。构建时补到 4 的倍数再压（拉伸不到 3 像素，第二步再定） | 否 | 约 172 MB |
| 章节字图 `LT_ch_*` 移出标题页需要的部分，按语言加载（要改 `MainMenu` 用法） | 否 | 约 96 MB |
| 地图图片也单独成组，打开地图时才下 | 否 | 约 72 MB |
| 字体改静态图集（可能再省约 30 MB） | 否 | 第六步再定 |

**PRD 的“主包 ≤ 30 MB”按现在的字体达不到**：只算字体和公共 UI 就约 72 MB 未压缩，下载大约 32~55 MB（比值用上面两个校准点），再加 wasm 约 12 MB。要不要动字体等基线数字。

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

**怎么处理：** `WebGroups.Probe` 不用完整构建，几分钟就能报告每张图实际变成什么格式。第一步先跑它。如果 Compressed 也不行，再试关 mip 或显式指定 DXT5。**基线 data 出来后用 `web_old.py` 再比一次。**

---

## 2. 分组

**所有数字是网页未压缩估算：** 贴图、音频、字体用 Windows 实测按名字对上，再按网页导入上限缩小（树贴图 Windows 4096，网页 2048）；网格用实测总量按源文件比例分摊。有 13 张贴图没对上名字。场景本身和动画是粗估。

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

全部不重复合计：约 1770 MB 原样，压缩 RGBA32 且全部补到 4 的倍数后约 1400 MB（含 `ui`、音频）。边长不是 4 的倍数的图不处理时约 1490 MB。真实下载量按 0.44~0.77 算，**约 0.65~1.15 GB**，只是估算。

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

**有条件地坏（表还没加载时同步取字）：** `Ch5Director.cs:1399`、`Ch6Director.cs:537,989`、`Ch8Director.cs:549`、`Ch8DirectorHome.cs:622,805`、`UI/CreditsViewer.cs:40`。`GetLocalizedString()` 内部用 `WaitForCompletion`。多数在对话进行时调用，表可能已被别处加载。**这条和拆包无关，基线就可能暴露。** 修法：每章导演开头 `yield return GetTableAsync` 预载本章的表。`KeyBindings.cs:199` 已经提前读表，没问题。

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

**堆峰值估算（第八章）：** 剧情包 518 + `core` 37 + 音频 31 + `ui` 158~250（如果没卸载）+ 运行时，约 **750~1000 MB**，加上网格的 CPU 副本。现在的 `webGLMaximumMemorySize` 是 2048。贴图解压和包文件的重复没实测，**这个数字可能差很多**。旧的单 data 文件方案要约 1770 MB 全进堆，所以拆包是必须的。`N-100` 的 558 MB 是编辑器量的物体内存，算法不同，不能直接比。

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

**可重复：** 分组、贴图设置、清空 Warmup 全由提交的 `WebGroups.cs` 生成，同一提交结果相同，不许手改克隆。它只在 `YBR_Release` 里运行，开始前要求这些路径干净，结束后从 git 还原，并写 `Builds/web_split_manifest.txt` 记下提交号和分组。

**好处：** 团队每天改资产，分组不会过时，也不用手工维护；Windows 构建完全看不到网页的组（如果组是提交的，`BuildAddressablesWithPlayerBuild` 会把它们也打进 Windows 包）。代价是第一次网页构建时贴图要在克隆里重新导入。

**平时编辑器 Play：** `ContentGate` 在编辑器走现有路径（包括 `WorldStreamer.cs:301` 的 `LoadSceneAsyncInPlayMode`），不下载，不用构建包。Addressables 现有的 Play Mode 设置不动。

**防止走偏：**

1. `YBR/Check/Web Split`（新）：搜运行时代码里 `LoadSceneAsync`、`UnloadSceneAsync`、`SceneManager.LoadScene`，除 `ContentGate` 外出现就报错。`WebBuild` 和 `WindowsBuild` 开头都跑。
2. 网页构建后跑重复依赖检查，多于阈值报错；再用 UnityPy 列格式，RGBA32 超过预期就报错。（`invoke_menu` 不反映构建异常，要读报告。见 TEAM §6 第 11 条。）
3. 编辑器开关 `YBR/Dev/Fake Download`：假慢速、假失败，不构建也能走完等待和重试的流程。真实下载仍要在浏览器验证。
4. 每步验收都**对比 Windows 构建**：大小应接近 1992.57 MB，只差新增的代码。

---

## 7. 实施顺序

每步在 `D:\GameDev\YBR_Release` 构建（TEAM §6 第 11 条：Sonnet，batchmode），用户在浏览器验证。写进 `Assets` 前跑 `guard.ps1`（第 12 条）。

**未实测单次网页构建要多久，等基线。** 如果很慢，可以合并第四、五步。

**已知缺陷归哪一步（总指挥 2026-11-09 问）：**

| 缺陷 | 归哪步 | 为什么 |
|---|---|---|
| 第七章下载失败 | **第一步必修** | 第一步新引入的路径。回地图，`MainMenu` 重新加载，不会卡在 `m_Leaving` 的黑幕后 |
| 第八章回农场白屏（`Ch8Director.cs:233-234`） | 第二步 | 序章第一步还在 data 里，不会发生 |
| `Boot` 让新玩家进不了序章（`ChapterFlow.cs:50-55`） | 第二步 | 第二步才加 `Boot` |
| 第一块下载失败站在虚空（`WorldStreamer.cs:76-81`） | 第三步 | `World` 和地块第三步才进包 |
| 7 处同步取字 | **不算拆包，基线问题** | 见下 |

**基线上就可能坏的（和拆包无关，单独列）：**

| 问题 | 风险 | 位置 |
|---|---|---|
| 同步取字，高风险 | 回家开场第一句就可能取第八章的表，那时只有序章场景刚加载 | `Ch8DirectorHome.cs:622,805` |
| 同步取字，中风险 | `UI` 表一般已由 `KeyBindings` 提前读，但没有保证 | `CreditsViewer.cs:40` |
| 同步取字，低风险 | 对话中间调用，同一张表通常已被 `Hud` 异步加载过 | `Ch5Director.cs:1399`、`Ch6Director.cs:537,989`、`Ch8Director.cs:549` |
| 整包进堆撑爆 2 GB | 未测 | 全局 |
| 地块切片或烘焙超过 20 s 时门照开 | 网页单线程更慢，未测 | `WorldStreamer.cs:212` |
| 低通滤波静默失效、默认画质是流畅档 | 不报错，听感和画面不同（`07_release_preflight.md`） | `AudioDirector.cs:68,74`、`GameSettings.cs:89` |

**第七章没有同步取字，第一步不受这条影响。** 基线走到第五、六、八章时要留意控制台；要修的话是每章导演开头预载本章的表，属于共享脚本，由总指挥另派。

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

1. data、wasm、framework 大小，Brotli 后的下载量。（第三个压缩率校准点，也决定 0.44~0.77 用哪头。）
2. **页面在 2 GB 上限下能不能跑起来。** 按第 5 节的算法整包约 1.7 GB 全进堆，**跑不起来也是一条数据**，说明第一步更紧迫。
3. 用 UnityPy 解析网页 data，确认 RGBA32 那批和 Windows 一样，以及树贴图是否 2048。（`dump_build.py`、`web_old.py`。）
4. 浏览器任务管理器：标题页、序章、第一章的内存；音频解码的实际占用。
5. 单次网页构建时长（决定第 7 节能否合并步骤）。
6. 字图、着色器、同步取字有无报错。

**脚本：** 都在 `tools/web_split/`，README 写了怎么跑。

---

## 来源

- [Unity 手册：Memory in Unity Web（6000.3）](https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/webgl/develop/memory)：包直接下载到堆，堆最大 4 GB，自动扩容在浏览器分配不到连续内存时可能崩溃
- [Unity 手册：Web 上的 AssetBundle（6000.2）](https://docs.unity3d.com/6000.2/Documentation/Manual/webgl-assetbundles.html)：包整个留在内存直到卸载；Web 不支持文件系统缓存，由浏览器缓存响应；用 LZ4，可在服务器上再加 gzip 或 Brotli；LZMA 不可用
- [Unity 手册：Audio in Web（6000.0）](https://docs.unity.com/en-us/engine/6000.0/manual/platform-specific/webgl/develop/audio)：Streaming 不支持；Decompress On Load 用 AudioBufferSourceNode
- [Unity 手册：Web 移动端优化（6000.3）](https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/webgl/building-distribution/web-optimization-mobile)：Brotli 只在 HTTPS 下原生支持
- 本地包源码：`com.unity.addressables` 的 `AssetBundleProvider.cs`；`com.unity.localization` 的 `LocalizedString.cs`
- 旧网页构建 `Builds/Web`（10-27）、Windows 最终构建（`d40edce3`），都只读解析
