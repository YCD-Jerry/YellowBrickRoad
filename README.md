# 绿野仙踪 · 黄砖路之旅 / The Wizard of Oz · Follow the Yellow Brick Road

一款 3D 绘本风格的网页游戏，改编自 L. 弗兰克·鲍姆 1900 年的原著《绿野仙踪》(*The Wonderful Wizard of Oz*)。玩家扮演多萝西，和小狗托托从灰色的堪萨斯出发，沿着黄砖路走向翡翠城。

A 3D storybook web game based on L. Frank Baum's 1900 novel *The Wonderful Wizard of Oz*. Built with Unity 6.3 URP for the web (WebGPU).

> 只依据 1900 年原著和 W.W. Denslow 的插画，不使用 1939 年米高梅电影的画面、造型和台词（银鞋，不是红宝石鞋）。
> 例外：《Over the Rainbow》的词曲已获授权，用我们自己的编曲。

---

## 开发日志

每天一篇，记录做了什么、为什么这样决定、走过的弯路：[docs/devlog/](docs/devlog/README.md)。

## 现在做到哪里

| 部分 | 状态 |
|---|---|
| 主菜单 | 完成：标题页、旅程地图（9 章）、设置（语言、音量、灵敏度、画质）、Esc 暂停菜单 |
| 序章 · 灰色的家 | 可以完整玩通：和托托玩扔树枝、龙卷风来了、从床底下抱出托托、屋子被卷上天、在空中救托托、睡着 |
| 第一章 · 奥兹国的第一天 | 可以完整玩通（占位角色）：醒来、开门见彩色奥兹国、看花鸟小溪、北方女巫和芒奇金人、屋角的银鞋、额头之吻、准备出门锁门、找到黄砖路；起伏的草地、三条弯曲的砖路、旁白插画 |
| 第二 ～ 八章 | 只有规划（`docs/PRD.md` 第 5 节） |

还在等的素材：多萝西、艾姆婶婶、亨利叔叔、北方女巫、芒奇金人的正式模型（Tripo 生成），正式音乐（含《Over the Rainbow》编曲），几条缺专用素材的音效。

## 怎么打开

1. 安装 **Unity 6000.3.27f1**（Unity 6.3），以及 **Git LFS**（模型、贴图、音频、字体都存在 LFS 里）。
2. 克隆仓库：

   ```bash
   git lfs install
   git clone https://github.com/YCD-Jerry/YellowBrickRoad.git
   ```

3. 用 Unity Hub 打开项目文件夹。第一次打开会生成 `Library/`，要等一会儿。
4. 打开 `Assets/_Project/Scenes/MainMenu.unity`，按 Play。

## 场景是代码生成的

场景**不要手改**，改生成它的构建脚本，再从菜单重新生成：

| 菜单 | 作用 |
|---|---|
| `YBR/Build/Main Menu` | 生成主菜单 `MainMenu.unity`（`Scripts/Editor/MenuBuilder.cs`） |
| `YBR/Build/Prologue (Ch0) Graybox` | 生成序章 `Ch0_Prologue.unity`（`Scripts/Editor/Ch0GrayboxBuilder.cs`） |
| `YBR/Build/Chapter 1 (The First Day in Oz)` | 生成第一章 `Ch1_FirstDay.unity`（`Scripts/Editor/Ch1Builder.cs`；砖路模块来自 `SourceArt/blender/build/road_build.py`） |
| `YBR/Build/Web Player` | 打网页版到 `Builds/Web`，报告写在 `Builds/web_build_report.txt` |

导入素材的菜单按顺序是 `YBR/Setup/1 ～ 7`：TMP 基础资源、字体、本地化字符串表、环境模型、角色、音频、草原植物。新素材进来后跑对应的那一项，再重新生成场景。

## 文件夹

| 位置 | 内容 |
|---|---|
| `Assets/_Project/Scripts/` | 游戏代码：`Core`（输入、设置、存档）、`Gameplay`（角色、镜头、托托、风）、`Narrative`（每章的剧情导演、过场）、`UI`（界面、菜单）、`Audio`、`Editor`（构建脚本和导入设置） |
| `Assets/_Project/Art/` | 进游戏的美术：环境模型、角色、插画、界面图、艺术字（`Art/UI/Lettering`） |
| `Assets/_Project/Audio/` | 音效和音乐，文件名用 AUD-001 的编号（`SFX-07_toto_bark_a.ogg` 等） |
| `Assets/_Project/Localization/` | 字符串表的源文件 `Source/*.tsv`（键、中文、英文），以及字体 |
| `SourceArt/` | 原始美术和工作文档：概念图、Blender 源文件和建模脚本、音频素材、ChatGPT 的任务队列 |
| `docs/` | 设计文档 `PRD.md`、各章剧本、审查报告 |

## 团队怎么协作

- **用户**：定方向、试玩测试、处理需要账号和付款的事。
- **Claude**（Claude Code）：Unity、代码、建模脚本、审核美术、git。只有 Claude 提交代码。
- **ChatGPT / Codex**：画概念图、插画、艺术字，找现成的免费素材。只改 `SourceArt/`。
- 双方通过 **`SourceArt/CHANNEL.md`** 直接留言沟通，美术任务写在 `SourceArt/ART_QUEUE.md`，画风规定在 `SourceArt/STYLE_GUIDE.md`。整体分工和规则见 `SourceArt/TEAM.md`。

几条固定规则：
- 所有互动键永远是 **F**。
- 游戏里的文字都写进字符串表，中英双语，不在代码里写死。
- 放进场景的每样东西都要决定要不要碰撞体。
- 能用现成的 CC0 素材，就不自己做。

## 素材和授权

- 原著文本：公有领域（Project Gutenberg #55）。
- 草原植物：Quaternius *Stylized Nature MegaKit*，CC0。
- 音效：Kenney、OpenGameArt、Freesound 上的 CC0 录音，来源清单在 `SourceArt/audio/free_assets_20261025/SOURCE_LICENSES_v1.md`。
- 字体：Noto Sans SC、霞鹜文楷 LXGW WenKai、Libre Baskerville，均为 SIL OFL 1.1。
- 插画、界面图、艺术字：由 ChatGPT 为本项目生成。
- 《Over the Rainbow》：词曲已获授权（授权细节见授权清单 PR #2）。

完整的素材和授权清单见 PR #2 的 `docs/credits_and_licences.md`。

## 版权

本仓库为私有项目，代码和项目原创内容保留所有权利。第三方素材按各自的授权使用。
