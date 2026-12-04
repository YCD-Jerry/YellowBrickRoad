# 工作规则 / Working Rules

最后整理：2026-10-26（Claude）。内容来自 `CLAUDE.md`、`SourceArt/TEAM.md`、`SourceArt/AGENTS.md`、`SourceArt/CHANNEL.md`、`docs/PRD.md`、编辑器脚本（`Assets/_Project/Scripts/Editor/`）和 git 记录。标【未核实】的是在仓库里找不到直接证据的部分。

更细的分工、文件权限和决定记录以 `SourceArt/TEAM.md` 为准；这份文件是速查版。

---

## 1. 和用户定下的规则

1. **原著，不是电影。** 只改编 1900 年 Baum 原著，参考 W.W. Denslow 插画。1939 年电影独有的东西一律不用：红宝石鞋（原著是银鞋）、朱迪·嘉兰造型、麻花辫加蝴蝶结、凯恩梗犬托托、电影里加的情节。电影歌曲只有拿到授权才可以用（见 `docs/credits_and_licences.md` 第 5 节）。
2. **每个放进场景的物体都要做碰撞决定**：要不要碰撞体、用什么形状。例：石头用凸包网格碰撞体，鼠尾草灌木用直立胶囊（占地 80%），栅栏整条一个碰撞体；卵石、草、杂草、风滚草不碰撞（提交 d8eb617、4cdc299）。在构建脚本里写清楚，不要靠默认。
3. **优先用现成的 CC0 素材，不要自己做。** 美术和音频都是先找现成免费素材（Quaternius、Kenney、OpenGameArt、Freesound 等），找不到再生成或自制。进项目前在 `docs/credits_and_licences.md` 登记来源、作者和许可。
4. **装饰性文字（标题字、按钮字、章节名）向 Codex 订图片**，不用普通字体去模仿。Codex 把字图存成 `SourceArt/concept/lettering/LT_<key>_<zh|en>.png`（key 就是字符串表的 key，返工版加 `_v2`、`_v3`）；构建主菜单时 `MenuUi.SyncLettering` 把它们复制进 `Assets/_Project/Art/UI/Lettering/`，`LetteringLabel` 按文件名自动显示，版本号最高的优先。还没有字图的 key 用普通字体顶着（Libre Baskerville + 霞鹜文楷，翡翠绿描金材质）。
5. **场景由构建脚本生成**，不手改 `.unity` 文件（见第 2 节）。
6. **Codex 只改 `SourceArt/`**，通过 `SourceArt/CHANNEL.md` 沟通（见第 4 节）。
7. **只有 Claude 运行 git。** 提交信息结尾加 Co-Authored-By 行。其他 AI 不 commit、不 push、不改 git 设置。
8. **互动键永远是 F。**
9. **游戏里的文字不写死在代码里。** 全部写进 `Assets/_Project/Localization/Source/*.tsv`（列：key、zh-Hans、en），中英双语。
10. **永远不覆盖已有文件**，新版本用 `_v2`、`_v3`。
11. **需要账号、付款、同意条款的操作交给用户**（Tripo、Mixamo、ChatGPT、Freesound 无损下载、购买插件等）。
12. **用户正在玩的时候，不启动或停止 Play 模式。**
13. 对用户用中文回复。

---

## 2. 怎么重建场景

场景全部由编辑器脚本从零生成。改场景 = 改脚本，再跑菜单。

| 菜单 | 脚本 | 产出 |
|---|---|---|
| `YBR/Build/Prologue (Ch0) Graybox` | `Scripts/Editor/Ch0GrayboxBuilder.cs` | `Assets/_Project/Scenes/Ch0_Prologue.unity` |
| `YBR/Build/Main Menu` | `Scripts/Editor/MenuBuilder.cs`（界面零件在 `MenuUi.cs`） | `Assets/_Project/Scenes/MainMenu.unity` |
| `YBR/Build/Web Player` | `Scripts/Editor/WebBuild.cs` | 网页包（WebGPU，WebGL 2 后备，Brotli），旁边写一份包体报告 |

要点：

- 构建会新建一个空场景再保存覆盖，**不弹保存提示**，所以场景里手动做的改动会丢。
- 构建脚本直接读取已导入的资源（模型、贴图、音频、字体），所以**素材有变化时先跑对应的 Setup 菜单，再跑 Build**。
- Build Settings 里的场景顺序：`MainMenu` 在前，`Ch0_Prologue` 在后。网页包从主菜单启动。
- 可以用命令行驱动编辑器：`unity command <group> <cmd> --param value`，并设置 `UNITY_PROJECT_PATH=D:\GameDev\YellowBrickRoad`；需要联网的命令加 `--proxy http://127.0.0.1:10090`（用户一直开着 VPN）。具体的 group / cmd 名称【未核实：仓库里没有示例】。

---

## 3. Setup 导入菜单（按顺序）

新拉的工程，或者对应素材更新后，按编号跑。每一步都可以重复运行。

| 顺序 | 菜单 | 做什么 | 什么时候要重跑 |
|---|---|---|---|
| 1 | `YBR/Setup/1. Import TMP Essentials` | 导入 TextMesh Pro 基础资源（已导入就跳过） | 只在新工程跑一次 |
| 2 | `YBR/Setup/2. Create Font Asset` | 用 `NotoSansSC-Regular.otf` 生成动态 SDF 字体 `NotoSansSC SDF.asset`（已存在就跳过） | 换字体时（先删旧资源） |
| 3 | `YBR/Setup/3. Import Localization Tables` | 从 `Localization/Source/*.tsv` 生成 zh-Hans / en 的 Localization 表 | 每次改了 `.tsv` |
| 4 | `YBR/Setup/4. Import Environment Models` | 小屋、家具、院子模型的导入设置、材质和贴图平铺 | 重新导出 `SM_House.fbx` 或改了贴图 |
| 5 | `YBR/Setup/5. Import Characters` | 托托的导入设置、材质、Animator Controller | 重新导出 `SK_Toto.fbx` |
| 6 | `YBR/Setup/6. Import Audio` | 音频导入设置（MUS / AMB 压缩在内存，短音效加载时解压，Vorbis） | 替换或新增 `Audio/Ch0/*.ogg` |
| 7 | `YBR/Setup/7. Import Prairie Nature` | Quaternius 草原素材的导入设置，换成改色后的材质 | 更新 `ThirdParty/` 或改色贴图 |

之后跑 `YBR/Build/Prologue (Ch0) Graybox` 和 `YBR/Build/Main Menu`。

补充：Libre Baskerville（`Storybook SDF`）和霞鹜文楷（`LXGWWenKai SDF`）的动态 SDF 字体资源、翡翠绿材质不在 Setup 菜单里，由 `MenuUi.cs` 在构建时按需生成（后备链：Libre Baskerville → 霞鹜文楷 → Noto Sans SC）。

---

## 4. Claude ↔ Codex 协作流程

### 谁做什么

| 成员 | 负责 | 不做 |
|---|---|---|
| 用户（YCD-Jerry） | 定方向、验收、测试；需要账号或付款的操作 | — |
| Claude（Claude Code） | Unity 代码和场景、Blender 整理、写美术需求和提示词、审核、git、维护 PRD 和这些文档 | 不能登录账号、不能付费 |
| Codex / ChatGPT | 概念美术、插画、界面图、字图；文本校对（TXT）、音频清单和素材收集（AUD） | 不改 `SourceArt/` 以外的文件，不碰 git |

### 两个文件

- **`SourceArt/ART_QUEUE.md`：任务板。** 每个任务有编号（ART-xxx 出图、TXT-xxx 文本、AUD-xxx 音频）、提示词、输出路径、状态、ChatGPT 备注、Claude 审核。
- **`SourceArt/CHANNEL.md`：对话。** 2026-10-25 起代替 `TEAM.md` 第 7 节的留言板。新消息写在“消息”最上面，格式：

  ```
  ### [日期] 发信人 → 收件人 · 主题
  状态：待回复 / 处理中 / 已完成
  正文（短句；长需求写进 ART_QUEUE，这里只写任务号和要点）
  ```

  回复写在原消息下面，以 `> [日期] 回复人：` 开头。处理完改状态为“已完成”。不删别人的消息，不改别人的原文。

### 一个任务的流程

```
Claude 在 ART_QUEUE 写任务（状态：待做），在 CHANNEL 留一条说明优先级
  ↓
Codex 读 CHANNEL → TEAM → STYLE_GUIDE，把任务改成「进行中」
  ↓
Codex 出图，存到 SourceArt/concept/（不覆盖，按任务号 + 用途 + 版本命名），
写实际提示词和自查备注，状态改「已完成」，在 CHANNEL 回复：完整路径 + 推荐版本
  ↓
Claude 审核：「通过」或「需返工」（写清楚改哪里，并改好提示词）
  ↓
通过的图由 Claude 接进 Unity（复制 / 裁切到 Assets/、改构建脚本、重建场景），git 提交
```

- 状态：`待做 → 进行中 → 已完成 → 通过 / 需返工`；`等待` = 等前置任务或决定；`需人工` = 要用户手动出图。
- Codex 先做所有 `需返工`，再从上往下做 `待做`，**一直做到没有待做为止**，不用每批停下等审核（2026-10-25 用户取消了“每批 8 个”的限制）。
- **任务编号**：Claude 和 Codex 都开过 ART-092～105 的号，撞了两次。已交的文件名不改；**以后新任务一律从 ART-120 起编**，开号前先在 ART_QUEUE 里搜一下（2026-10-26 CHANNEL 约定）。
- 交付文件写完整路径：`D:\GameDev\YellowBrickRoad\SourceArt\…`，多版时指出推荐版本。
- 图里不要文字、水印、签名；例外是 H、I 节这类字图任务，只能出现任务里写的字。
- 意见不一致：在 CHANNEL 写理由，由用户决定；用户的决定记进 `TEAM.md` 第 9 节。
- Claude 每完成一步，更新 `TEAM.md` 第 8 节进度，并在 CHANNEL 留言。

### 3D 模型（计划中的流程）

通过的四视图 → 用户在 Tripo 生成（需 Pro 多视图）→ 存进 `SourceArt/tripo/` → Claude 在 Blender 里用 `blender-image-to-3d` skill 做检查（`review_render.py` + `compose_review.py` 对照四视图、`validate.py` 查面数 / UV / 权重、`export_delivery.py` 导出 FBX）→ 绑骨、接 Mixamo 动作 → Setup 菜单导入 → 重建场景。面数预算按 PRD 第 10.4 节。Tripo 目前暂缓（2026-10-24 用户决定），现有托托和小屋是 Claude 在 Blender 里用脚本做的。

---

## 5. 新素材进项目的检查清单

1. 先找现成 CC0 素材；用 AI 生成或自制前想一想有没有现成的。
2. 在 `docs/credits_and_licences.md` 登记：来源 URL、作者、许可、放在哪、署名要求。
3. 许可文本随素材一起放进去（例：`ThirdParty/<包名>/LICENSE_*.txt`、字体旁的 `OFL*.txt`）。
4. 放进场景的每个物体做碰撞决定，写进构建脚本。
5. 跑对应的 Setup 菜单，再跑 Build 菜单重建场景。
6. 大文件（PNG、FBX、OGG、ZIP、TTF 等）走 Git LFS。
7. Claude 提交并推送。

---

## 6. 未核实 / 待确认

- `unity command` 的具体 group 和 cmd 名称：仓库里没有示例。
- `TEAM.md` 第 7 节旧留言板和 `CHANNEL.md` 并存：新消息只写 CHANNEL，旧留言只留作记录。
- PRD 第 2.3 节和第 9 节提到的 `docs/licenses/`、`docs/licenses/music.md` 目前还不存在；音乐登记暂时并入 `docs/credits_and_licences.md`。
