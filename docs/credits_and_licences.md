# 素材与授权登记 / Credits and Licences

最后整理：2026-10-26（Claude，根据仓库内文件、许可文本、manifest 和 git 记录整理）。

这份文件登记仓库里**每一组第三方素材和 AI 生成素材**：从哪来、作者、许可、用在哪、需要怎样署名。新素材进项目时，先在这里加一行再提交。

标记说明：

- **【未核实】**：仓库里找不到证据（比如链接只在记忆里、文件内容是 LFS 指针没拉下来），需要人工确认。
- **【待填】**：只有用户掌握的信息，Claude 不替你编。
- **在游戏里**：文件在 `Assets/` 下，会被打进网页包；**仅工作区**：只在 `SourceArt/`，不进游戏。

> 免责：这是项目内部记录，不是法律意见。CC0 / OFL / MIT 的结论来自素材包自带的许可文本或来源页面的标注；上传者是否真的拥有权利，我们没有独立核实（Codex 在 `SOURCE_LICENSES_v1.md` 里也写了这一点）。

---

## 1. 总表

| # | 素材组 | 位置 | 作者 / 来源 | 许可 | 必须署名？ | 状态 |
|---|---|---|---|---|---|---|
| 1 | Stylized Nature MegaKit（免费 Standard 版，68/116 个模型中挑了 20 个） | `Assets/_Project/Art/ThirdParty/Quaternius_StylizedNature/` | Quaternius | CC0 1.0 | 否（建议署名） | 在游戏里 |
| 2 | 草原配色贴图（由 #1 的贴图改色） | `Assets/_Project/Art/Environment/Ch0/Textures/T_GrassKansas.png`、`T_LeavesKansas.png`、`T_BushKansas.png`、`T_Tumbleweed.png` | Quaternius 原图，Claude 改色 | CC0 1.0（衍生作品，可自由使用） | 否 | 在游戏里 |
| 3 | Noto Sans SC Regular（中文后备字体，HUD / 旁白） | `Assets/_Project/Localization/Fonts/NotoSansSC-Regular.otf`、`NotoSansSC SDF.asset` | Google / Adobe（OFL 文本署名 Adobe，保留字体名 "Source"） | SIL OFL 1.1 | 需随附许可文本 | 在游戏里 |
| 4 | LXGW WenKai Medium 霞鹜文楷（界面中文正文字体） | `Assets/_Project/Localization/Fonts/LXGWWenKai-Medium.ttf`、`LXGWWenKai SDF.asset` | LXGW（https://github.com/lxgw/LxgwWenKai），含 Klee 项目字形 | SIL OFL 1.1（附加许可，见第 7 节） | 需随附许可文本 | 在游戏里 |
| 4b | Libre Baskerville Regular（界面英文正文字体） | `Assets/_Project/Localization/Fonts/LibreBaskerville-Regular.ttf`、`Storybook SDF.asset`、`Storybook SDF Emerald.mat` | The Libre Baskerville Project Authors（Impallari Type） | SIL OFL 1.1 | 需随附许可文本 | 在游戏里 |
| 5 | Liberation Sans（TextMesh Pro 自带） | `Assets/TextMesh Pro/Fonts/` | Google / Red Hat，随 Unity TMP Essentials 分发 | SIL OFL 1.1 | 需随附许可文本（若打进包） | 在游戏里【未核实是否被引用进包】 |
| 6 | Codex / ChatGPT 绘制的概念图、旁白插画、界面图、字图、贴图 | `SourceArt/concept/`（字图在 `concept/lettering/`）；用进游戏的在 `Assets/_Project/Art/Narration/`、`Art/UI/`（含 `Art/UI/Lettering/`）、`Art/Environment/Ch0/Textures/` | Codex（OpenAI，`image_gen` 工具），提示词由 Claude 写、用户委托 | 见第 4 节 | 不需要第三方署名 | 部分在游戏里 |
| 7 | Claude 制作的模型、动画、程序生成贴图和 UI 图 | `Art/Characters/Toto/`、`Art/Environment/Ch0/SM_House.fbx`、家具贴图、部分 UI 图；源文件 `SourceArt/blender/`、`SourceArt/textures/` | 本项目（Claude 在 Blender / Python 中制作） | 项目自有 | 否 | 在游戏里 |
| 8 | 合成的占位声音：全部音乐 MUS-01～06，以及 SFX-16、SFX-20、SFX-25、UI-02 | `Assets/_Project/Audio/Ch0/` | 本项目，`SourceArt/audio/gen_ch0_audio.py` 用代码合成 | 项目自有 | 否 | 在游戏里（占位，计划替换） |
| 9 | 免费 CC0 音频（Kenney、OpenGameArt、Freesound） | 原始文件在 `SourceArt/audio/free_assets_20261025/`；剪辑后的游戏文件在 `Assets/_Project/Audio/Ch0/`（环境声 AMB、大部分音效 SFX、UI-01） | 多位作者，见第 3 节 | CC0 1.0 | 否（建议署名） | 12 组在游戏里，其余仅工作区 |
| 10 | 《Over the Rainbow》 | 尚无文件 | Harold Arlen（曲）/ E.Y. Harburg（词）；授权方【待填】 | 用户获得的授权，见第 5 节 | 【待填】 | 尚未使用 |
| 11 | Skill `blender-image-to-3d` | `.claude/skills/blender-image-to-3d/` | Majid Manzarpour（majidmanzarpour/blender-game-skills） | MIT | 仅在分发该代码时保留版权声明 | 工具，不进游戏 |
| 12 | Unity 6.3、URP、Cinemachine、Input System、Localization、AI Navigation 等官方包 | `Packages/manifest.json` | Unity Technologies | Unity 软件条款 / Unity Companion License | 见第 6 节 | 引擎 |
| 13 | 原著文本 *The Wonderful Wizard of Oz*（1900）及 W.W. Denslow 插画（仅作参考） | 原文引用在 `Assets/_Project/Localization/Source/*.tsv` | L. Frank Baum；W.W. Denslow | 公有领域 | 否（建议注明出处） | 在游戏里（文本） |

不在仓库里、也不进游戏：Tripo 免费版测试模型（多萝西、托托各一个，2026-10-24）。免费版模型公开且不能商用，`TEAM.md` 已注明“只作参考，不进游戏”，`SourceArt/tripo/` 目前只有 `.gitkeep`。

---

## 2. 美术素材

### 2.1 Quaternius · Stylized Nature MegaKit（CC0）

- **来源**：https://quaternius.com （包页面一般为 https://quaternius.com/packs/stylizednaturemegakit.html 【未核实：链接未在本地验证】）
- **作者**：Quaternius
- **许可**：CC0 1.0 Universal，https://creativecommons.org/publicdomain/zero/1.0/ 。原文保存在 `Assets/_Project/Art/ThirdParty/Quaternius_StylizedNature/LICENSE_CC0.txt`，说明这是免费 Standard 版。
- **用了哪些**：`Models/` 下 20 个 FBX：草（Grass_Common_Short/Tall、Grass_Wispy_Short/Tall）、杂草（Plant_1、Plant_7、Plant_7_Big、Clover_1）、卵石（Pebble_Round_1–3、Pebble_Square_1–3）、石头（Rock_Medium_1–3）、灌木（Bush_Common，也临时当风滚草）；`Textures/` 下 5 张原贴图；`Materials/` 下 7 个材质。
- **用在哪**：序章堪萨斯草原（`Ch0GrayboxBuilder.BuildPrairie`，导入菜单 `YBR/Setup/7. Import Prairie Nature`）。贴图由 Claude 改成书里晒枯的草原色（#2）。
- **署名要求**：不要求。作者在许可文件里写了 “Models by @Quaternius”，建议写进鸣谢。
- **英文署名行**：`Stylized Nature MegaKit by Quaternius (quaternius.com) — CC0 1.0`

### 2.2 Codex / ChatGPT 绘制的图片

全部由 Codex 按 `SourceArt/ART_QUEUE.md` 的任务出图，生成工具在备注里记为 `image_gen`（OpenAI 的图像生成）。每批的实际提示词保存在 `SourceArt/concept/ART-*_generation_prompts_v1.md` 或 `*_generation_notes_v1.md`。

用进游戏的（文件名对应关系来自 git 提交说明和 `Scripts/Editor/*Art.cs` 注释；游戏里的图经过裁切或修接缝，和原图哈希不同，具体用的是哪一版【未核实：LFS 文件内容不在本地，按 TEAM.md 推荐版本推断】）：

| 游戏文件 | 来源任务 | 用途 |
|---|---|---|
| `Art/Narration/N_Intro1.png` / `N_Intro2.png` / `N_Intro3.png` | ART-050 / 051 / 052（推荐 v2） | 序章开场旁白插画 |
| `Art/Narration/N_Flight.png` | ART-053 v1 | 飞行段旁白插画 |
| `Art/Narration/N_End1.png` / `N_End2.png` | ART-054 / 055 v1 | 序章结尾旁白插画 |
| `Art/UI/UI_NarrationPaper.png` | ART-060 | 旁白纸张底 |
| `Art/UI/UI_Ornament.png` | ART-061 | 标题下的分隔花纹 |
| `Art/UI/UI_PrologueCard.png` | ART-062 | 序章标题卡、地图第一站图 |
| `Art/UI/UI_KeyF.png` | ART-063 | 提示里的 F 键帽 |
| `Art/UI/UI_MenuBackground.png` | ART-090 v2 | 主菜单背景 |
| `Art/UI/UI_Logo_zh.png` | ART-091 v1（Claude 裁掉透明边） | 主菜单中文标题字「绿野仙踪」 |
| `Art/UI/UI_Logo_en.png` | ART-097 "The Wizard" + ART-098 "of Oz"（GPT 编号，Claude 拼成一张） | 主菜单英文标题字 |
| `Art/UI/UI_SliderTrack.png` / `UI_SliderFill.png` / `UI_SliderKnob.png` | ART-101 v3 金边槽 / ART-099 翡翠滑轨 / ART-100 银色圆钮（GPT 编号） | 设置页音量滑块 |
| `Art/UI/Lettering/LT_<key>_<zh\|en>.png`（50 张，含 `_v2` 修正版：`LT_set_off_zh_v2`「关」、`LT_pause_map_zh_v2`「地图」） | Codex 菜单字图包 ART-110（清单和实际提示词：`SourceArt/concept/lettering/manifest.json`，原图在 `raw/`） | 菜单、设置、暂停、语言切换、跳过按钮上的艺术字；构建主菜单时由 `MenuUi.SyncLettering` 从 `SourceArt/concept/lettering/` 复制进来 |
| `Art/Environment/Ch0/Textures/T_WallPlanks.png` / `T_Floor.png` | ART-070 / 071（Claude 修了接缝） | 小屋墙板、地板 |
| `Art/Environment/Ch0/Textures/T_RoofShingles.png` / `T_PrairieEarth.png` | ART-072 / 073 | 屋顶木瓦、草原地面 |

只在工作区的：ART-001～006（画风测试）、ART-010～014（角色四视图）、ART-020～027（小屋、牲口棚、关键画面）、ART-030～042（道具图，作为 Blender 建模参考）。

署名：不需要第三方署名。权利说明见第 4 节。

### 2.3 Claude 制作的美术（项目自有）

| 游戏文件 | 制作方式 | 源文件 |
|---|---|---|
| `Art/Characters/Toto/SK_Toto.fbx` + 动画 + 材质 | Blender 脚本建模、绑骨、手 K 动画，参考 ART-012 | `SourceArt/blender/build/toto_build.py`、`toto_anim.py`、`SourceArt/blender/toto/SM_Toto.blend` |
| `Art/Environment/Ch0/SM_House.fbx`（小屋、家具、院子） | Blender 脚本建模，参考 ART-020～042 | `SourceArt/blender/build/house_build.py`、`furniture_build.py`、`yard_build.py` 及对应 `.blend` |
| `T_WoodGrain.png`、`T_PaintedWood.png`、`T_Quilt.png`、`T_QuiltGray.png`、`T_Rust.png` | Python 程序生成 | `SourceArt/textures/gen_furniture_textures.py` |
| `Art/UI/UI_Circle.png`、`UI_Ring.png`、`UI_Glow.png`、`UI_Dot.png`、`UI_NodeMist.png`、`UI_Scrim.png`、`UI_SubtitleBand.png` | 简单渐变 / 圆形图 | 【未核实：仓库里没有生成脚本，git 记录显示由 Claude 随菜单和旁白功能一起提交，推断为 Claude 程序生成】 |
| `Art/Graybox/` 材质、`Ch0_Volume.asset` | Unity 内创建 | 构建脚本 |

---

## 3. 音频素材

### 3.1 当前游戏里的声音

`Assets/_Project/Audio/Ch0/` 的文件按 Codex 写的 AUD-001 编号命名（MUS 音乐、AMB 环境、SFX 音效、UI 界面），分两种来源：

- **CC0 录音**（2026-10-25 起，提交 6cd7c9c）：由 `SourceArt/audio/swap_free_sfx.py` 从 3.2 节的素材里剪出来，再把响度对齐到原来的占位声音。包括 AMB-01～04、SFX-01～15、SFX-17～19、SFX-21～24 和 UI-01。其中 SFX-07（托托叫声）和 SFX-08（呜咽）是新加的编号。每个文件具体取自哪个原始文件，以脚本为准；3.2 节的表格最后一列列出了每组素材用在哪里。
- **项目合成**：`SourceArt/audio/gen_ch0_audio.py` 用代码合成，用于全部音乐 MUS-01～06，以及还没找到合适素材的 SFX-16（屋子升空）、SFX-20（托托打滑）、SFX-25（变色铃声）和 UI-02（提示音）。脚本说明里写明，六段音乐是原创的占位动机，**没有借用任何现成旋律**。这部分不需要署名。

### 3.2 Codex 收集的免费 CC0 音频

位置：`SourceArt/audio/free_assets_20261025/`。下载日期 2026-10-25。来源依据：`SOURCE_LICENSES_v1.md`、`README_v2.md`、`manifest_v1.json`、`manifest_additions_v1.json`、`manifest_supplement_v2.json`、`manifest_supplement_v3.json`（每个文件的下载 URL、字节数、SHA256 都在 manifest 里）。Kenney 三个包的 `License.txt` 原文保存在 `unpacked/kenney_*/`。

所有条目许可均为 **CC0 1.0**（来源页面标注），**都不要求署名**；Kenney 的 License.txt 写明 “Support us by crediting Kenney or www.kenney.nl (this is not mandatory)”。Codex 建议仍然在鸣谢里列出作者，我们照做。

| 包名（本地目录） | 作者 | 来源页面 | 内容 | 英文署名行 | 游戏里用在 |
|---|---|---|---|---|---|
| kenney_impact（`source_packs/`、`unpacked/`） | Kenney | https://kenney.nl/assets/impact-sounds | 撞击音效 | `Impact Sounds by Kenney (kenney.nl) — CC0` | SFX-01 草地脚步、SFX-02 木地板脚步、SFX-05 树枝落地、SFX-19 水桶晃动、SFX-24 屋子落地 |
| kenney_interface | Kenney | https://kenney.nl/assets/interface-sounds | 界面音效 | `Interface Sounds by Kenney (kenney.nl) — CC0` | 未使用 |
| kenney_rpg | Kenney | https://kenney.nl/assets/rpg-audio | RPG 音效（门、布料、脚步等） | `RPG Audio by Kenney (kenney.nl) — CC0` | SFX-09～13、SFX-17、SFX-21～23、UI-01 翻页 |
| rpg80 | rubberduck | https://opengameart.org/content/80-cc0-rpg-sfx | 80 个 RPG 音效 | `80 CC0 RPG SFX by rubberduck (OpenGameArt) — CC0` | SFX-03 捡树枝 |
| wood_metal | rubberduck | https://opengameart.org/content/100-cc0-metal-and-wood-sfx | 100 个木头 / 金属音效 | `100 CC0 Metal and Wood SFX by rubberduck (OpenGameArt) — CC0` | SFX-14 活板门关上、SFX-15 屋子震动、SFX-17 屋子吱呀、SFX-18 椅子挪动 |
| random_foley（`sfx/random_foley/`） | Augmentality (Brandon Morris)，HaelDB 上传 | https://opengameart.org/content/random-sounds-samples | 脚步、树叶、狗叫 | `Random sounds samples by Augmentality (Brandon Morris) (OpenGameArt) — CC0` | 未使用 |
| wind（`sfx/wind/`） | Luke.RUSTLTD | https://opengameart.org/content/wind1 | 风声（PureData 制作） | `wind1 by Luke.RUSTLTD (OpenGameArt) — CC0` | AMB-02 风渐起、AMB-04 屋内风暴 |
| simple_trifle（`music/`） | jestar | https://opengameart.org/content/a-simple-trifle | 音乐 | `"A Simple Trifle" by jestar (OpenGameArt) — CC0` | 未使用 |
| mystical_piano（`music/`） | Indieteur | https://opengameart.org/content/mystical-piano | 钢琴音乐 | `"Mystical Piano" by Indieteur (OpenGameArt) — CC0` | 未使用 |
| dark_forest（`music/`） | cynicmusic | https://opengameart.org/content/dark-forest-theme | 音乐 | `"Dark Forest Theme" by cynicmusic (OpenGameArt) — CC0` | 未使用 |
| dog_pack（`supplement_v2/dog_pack/`） | pauliuw | https://opengameart.org/content/dog-sounds | 狗声包（部分只有 8kHz，仅作参考） | `Dog sounds by pauliuw (OpenGameArt) — CC0` | 未使用 |
| dog_bark_mono（`supplement_v2/dogs/`） | Brandon Morris | https://opengameart.org/content/dog-barking-mono | 狗叫 | `Dog barking mono by Brandon Morris (OpenGameArt) — CC0` | SFX-07 托托叫声 |
| wind_whoosh_loop（`supplement_v2/wind/`） | SketchMan3 | https://opengameart.org/content/wind-whoosh-loop | 呼啸风循环 | `Wind whoosh loop by SketchMan3 (OpenGameArt) — CC0` | AMB-03 屋外龙卷风 |
| small_dog_whimper_run | kyles | https://freesound.org/people/kyles/sounds/452202/ | 小狗呜咽 + 跑动 | `Small dog whimper and run by kyles (Freesound) — CC0` | SFX-08 托托呜咽 |
| small_dog_barks | kyles | https://freesound.org/people/kyles/sounds/452180/ | 小狗叫 | `Small dog barks by kyles (Freesound) — CC0` | SFX-07 托托叫声 |
| prairie_breeze | kyles | https://freesound.org/people/kyles/sounds/454359/ | 草间微风 | `Light breeze by kyles (Freesound) — CC0` | AMB-01 草原微风 |
| cloth_whooshes | Nox_Sound | https://freesound.org/people/Nox_Sound/sounds/495390/ | 布料掠风 | `Cloth whooshes by Nox_Sound (Freesound) — CC0` | SFX-04 扔树枝 |
| noisy_whooshes | qubodup | https://freesound.org/people/qubodup/sounds/187541/ | 短促掠过声 | `Noisy whooshes by qubodup (Freesound) — CC0` | 未使用 |
| dog_paws | Nitromonkey101 | https://freesound.org/people/Nitromonkey101/sounds/689178/ | 狗爪步 | `Dog paws by Nitromonkey101 (Freesound) — CC0` | SFX-06 托托爪步 |

注意事项：

- 英文署名行里的曲名 / 音效名按 Codex 的记录和来源页标题整理，Freesound 几条的标题是 Codex 的描述性命名，**正式发布前请对照来源页的原标题**【未核实】。
- `random_foley` 页面同时列出 OGA-BY 和 CC0，Codex 选的是 CC0；`dog_bark_mono` 页面也是多许可，选的是 CC0。
- 六个 Freesound 文件是官方 HQ MP3 试听，不是原始无损文件；选定后需用户登录下载原文件（许可不变）。
- 不要把 `source_packs/` 原压缩包或整包试听 `Preview.ogg` 直接导入游戏。
- 以后再接入新素材时，更新本表最后一列和第 8 节的鸣谢。标为“未使用”的素材不用写进鸣谢。

---

## 4. AI 生成内容的权利说明

- **Codex / ChatGPT 的图片（#6）**：用户通过自己的 OpenAI 账户委托生成。OpenAI 的使用条款把输出的权利分配给用户，但具体以用户账户适用的条款版本为准【未核实：Claude 没有在本仓库里看到条款原文，请用户确认账户类型和当时有效的条款】。AI 生成图片在部分司法辖区可能不受著作权保护，这意味着别人也可能自由使用，但不影响我们自己使用。
- **Claude 写的代码、文本、合成音频和建模（#7、#8）**：用户通过 Anthropic 的服务生成，按 Anthropic 的商业 / 消费者条款，输出归用户所有【未核实：同上，请按账户条款确认】。
- **版权边界**：所有生成内容都按 `SourceArt/STYLE_GUIDE.md` 和 PRD 第 2.3 节避开 1939 年米高梅电影（红宝石鞋、朱迪·嘉兰造型、麻花辫加蝴蝶结、凯恩梗犬托托、电影歌曲）。ART-090 审核时曾指出多萝西的蝴蝶结偏电影造型，后续图要改。
- **Tripo**：免费版生成的模型公开且不能商用，不进游戏。将来用 Pro 版生成的正式模型，在这里补一行：账户等级、生成日期、条款版本。

---

## 5. 《Over the Rainbow》授权（用户填写）

用户报告已从 Sony 方面取得《Over the Rainbow》的授权（Harold Arlen 作曲、E.Y. Harburg 作词）；`README.md` 写的是“词曲已获授权，用我们自己的编曲”。**下面的条款 Claude 不知道，全部留空，请用户照授权文件填写**，并把授权文件（PDF / 邮件）存进 `docs/licenses/`（PRD 第 2.3 节要求；该目录目前还不存在）。

| 项目 | 内容 |
|---|---|
| 授权方（全称） | 【待填】 |
| 被授权方（全称） | 【待填】 |
| 授权文件编号 / 日期 | 【待填】 |
| 授权范围：词曲（composition / publishing） | 【待填：是 / 否】 |
| 授权范围：录音（master recording） | 【待填：是 / 否；若是，哪一版录音、演奏者】 |
| 只用旋律还是含歌词 | 【待填】 |
| 是否明确包括游戏 / 互动作品的同步使用 | 【待填】 |
| 是否允许改编 / 重新编曲 | 【待填】 |
| 发布平台（自有域名、itch.io、GitHub Pages、国内平台…） | 【待填】 |
| 地域（territory） | 【待填】 |
| 期限（term） | 【待填：永久 / 到期日】 |
| 是否允许商业 / 收费发行 | 【待填】 |
| 费用 / 分成 | 【待填，可只写“已付清”】 |
| 要求的署名原文（credit text） | 【待填：请逐字抄写授权文件里的要求】 |
| 其他限制 | 【待填】 |

提醒（来自 PRD 第 2.3 节）：词曲授权只管曲子本身；如果要用某个现成录音（例如 Codex 找到的 Felix Biller 钢琴独奏，见 `SourceArt/audio/free_assets_20261025/OVER_THE_RAINBOW_candidates_v2.md`），还需要那个录音的录音版权方授权。那个页面标的是 “Free Download”，不等于允许用在游戏里。自己重新录制或编曲则只需要词曲授权（以授权文件是否允许改编为准）。

填好之前：这首歌**不放进项目**（`CHANNEL.md` 中 Claude 给 Codex 的规则）。

---

## 6. 引擎与工具

- **Unity 6.3 + 官方包**（`Packages/manifest.json`）：按 Unity 软件条款使用。是否需要显示 “Made with Unity” 启动画面取决于用户的 Unity 订阅等级【未核实：请用户确认是 Personal 还是付费版】。
- **TextMesh Pro Essentials** 自带 Liberation Sans（OFL）。我们的界面字体是 Libre Baskerville、霞鹜文楷，后备 Noto Sans SC；Liberation Sans 是否被当作后备字体打进包【未核实】，保险起见在许可页附上 OFL。
- **Blender 5.2**（GPL）：只用来制作，产出的模型不受 GPL 约束。
- **Skill blender-image-to-3d**（MIT，Majid Manzarpour）：工具代码，不进游戏，不需要在游戏里署名。如果以后把它的代码随项目公开分发，保留 `.claude/skills/blender-image-to-3d/LICENSE`。
- **Tripo、Mixamo、Auto-Rig Pro**：目前没有产出进游戏。用到时在这里补账户和条款。

---

## 7. OFL 字体的随附义务

SIL OFL 1.1 允许把字体嵌入游戏（包括 TMP 的 SDF 图集）并商业发行，条件是：

1. 随游戏附上版权声明和许可文本（放进游戏的“许可”页，或网页包旁边的 `licenses/` 文件夹）；
2. 不能单独出售字体本身；
3. 改过的字体不能用保留名（Noto Sans SC 保留 “Source”；Libre Baskerville 保留 “Libre Baskerville”；霞鹜文楷保留 “霞鹜 / 落霞孤鹜 / LXGW”）。按字表裁出子集一般视为修改，命名上避开保留名即可。霞鹜文楷的附加许可允许为网页字体分发而做的子集 / 格式转换继续用原名，前提是不作为可安装的桌面字体提供；TMP 的 SDF 图集不是可安装字体【未核实：此解读未经作者确认】。

2026-10-26 起 ZCOOL XiaoWei 已从项目删除（提交 9b3872b），不再需要署名。

许可原文：`Assets/_Project/Localization/Fonts/OFL.txt`（Noto Sans SC）、`OFL_LXGWWenKai.txt`（霞鹜文楷）、`OFL_LibreBaskerville.txt`（Libre Baskerville）、`Assets/TextMesh Pro/Fonts/LiberationSans - OFL.txt`。

---

## 8. 游戏内鸣谢文本

**说明**：下面是目前**实际会打进游戏**的素材的鸣谢（音效作者按 3.2 节标为“在游戏里”的条目列出）；《Over the Rainbow》一行必须换成授权文件要求的原文后才能启用。游戏里目前还没有鸣谢页面；做页面时，按项目规则把这些文字写进 `Assets/_Project/Localization/Source/UI.tsv`，不要写死在代码里。

### 中文

```
绿野仙踪：黄砖路

原著
L. Frank Baum《绿野仙踪》（The Wonderful Wizard of Oz，1900）
原版插画参考：W.W. Denslow

制作人
YCD-Jerry

程序、技术美术、建模与音效合成
Claude（Anthropic）

概念美术、插画、界面美术与艺术字
ChatGPT / Codex（OpenAI）

第三方素材
草原植物与石头：Stylized Nature MegaKit，作者 Quaternius（quaternius.com），CC0 1.0
字体：霞鹜文楷 LXGW WenKai（LXGW），Libre Baskerville（The Libre Baskerville Project Authors），Noto Sans SC（思源黑体），均为 SIL Open Font License 1.1

音效（CC0）
Kenney（kenney.nl）、rubberduck、Luke.RUSTLTD、SketchMan3、Brandon Morris（OpenGameArt）
kyles、Nox_Sound、Nitromonkey101（Freesound）

《Over the Rainbow》
作曲 Harold Arlen，作词 E.Y. Harburg
【待填：按授权文件要求的署名原文】

使用 Unity 制作

字体许可全文见“许可”页。
本游戏与 1939 年米高梅电影《绿野仙踪》无关。
```

### English

```
The Wonderful Wizard of Oz: The Yellow Brick Road

Based on
The Wonderful Wizard of Oz (1900) by L. Frank Baum
Original illustrations for reference by W.W. Denslow

Producer
YCD-Jerry

Programming, Technical Art, Modelling and Sound Synthesis
Claude (Anthropic)

Concept Art, Illustrations, UI Art and Lettering
ChatGPT / Codex (OpenAI)

Third-Party Assets
Prairie plants and rocks: Stylized Nature MegaKit by Quaternius (quaternius.com) — CC0 1.0
Fonts: LXGW WenKai by LXGW; Libre Baskerville by The Libre Baskerville Project Authors; Noto Sans SC — all SIL Open Font License 1.1

Sound Effects (CC0)
Kenney (kenney.nl), rubberduck, Luke.RUSTLTD, SketchMan3, Brandon Morris (OpenGameArt)
kyles, Nox_Sound, Nitromonkey101 (Freesound)

"Over the Rainbow"
Music by Harold Arlen, lyrics by E.Y. Harburg
[TO FILL: credit line exactly as required by the licence]

Made with Unity

Full font licences are on the Licences page.
This game is not affiliated with the 1939 MGM film The Wizard of Oz.
```

> 游戏英文名沿用 `SourceArt/TEAM.md` 和 `AGENTS.md` 的写法；游戏里的英文标题字（`UI_Logo_en.png`）写的是 "The Wizard of Oz"。正式英文名由用户定【待填】。
