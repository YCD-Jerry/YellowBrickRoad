# 换账号、换电脑后怎么恢复工作

先读仓库根目录的 `LEGACY.md`。这个仓库（GitHub 私有仓库，2026-11-09 用 gh 查过；地址问用户，本文件不写；不要写入凭据和隐私）是项目**唯一的备份**。Claude 的聊天记录、本机记忆、`~/.claude` 里的配置都可能随账号一起丢失，所以项目需要的一切都要写进这个仓库并推送。最后更新：2026-10-26。

## 当前动效负责人（已过时，留作历史）

**2026-10-27 晚起所有开发和动效、git 都归 Claude，见 CLAUDE.md；下面这段和第 5 节里“归 Codex”的话都已作废。** 当时写的是：用户决定所有动画与动效归 Codex，Claude 不再处理。接手时先读根目录 AGENTS.md、TEAM.md 第 3 节和 `docs/reviews/npc-motion-20261027/README.md`；现有 NPC 接线保留在 StoryFigureAnimation.cs（女巫 Visual 有 180° 重定向朝向补偿）；石板的骨骼后更新在 HandHeldSlate.cs，不能退回只用 bind-pose 偏移。Codex 使用 motion-lab 技能，预览固定时间采样并保留画面检查证据。玩家自由镜头、F 互动及用户负责试玩的规则不变。只有 Codex 运行 git，提交后立即推送（覆盖本文旧的 Claude git 分工）。

## 1. 先读什么

新的 Claude 开工前，按顺序读：

1. `CLAUDE.md`：给 Claude 的工作规则（每次会自动加载）。
2. `SourceArt/TEAM.md`：目标、分工、进度、留言板、决定记录。
3. `docs/PRD.md`：设计文档。`SourceArt/STYLE_GUIDE.md`：画风。`SourceArt/ART_QUEUE.md`、`SourceArt/CHANNEL.md`：和 GPT（Codex）的美术任务板和交接。
4. 本文件。
5. `docs/claude-setup/USER-SUMMARY.md`：用户 是谁、怎么跟他沟通、所有项目（不止黄砖路）的现状。`docs/claude-setup/memory/account-memory-export-2026-10-27.md` 是旧账号记忆的逐字导出（2026-10-27）。

可以直接对新 Claude 说："读 CLAUDE.md、SourceArt/TEAM.md、docs/RECOVERY.md 和 docs/claude-setup/USER-SUMMARY.md，然后接着做。"

## 2. 恢复本机环境

| 东西 | 怎么恢复 |
|---|---|
| 代码和素材 | `git clone <本项目的私有仓库地址>`，再 `git lfs pull`（模型、贴图、字体、场景都在 LFS 里）。克隆到 `D:\GameDev\YellowBrickRoad`，脚本里写的是这个路径 |
| 全局 Claude 规则 | 把 `docs/claude-setup/global-CLAUDE.md` 复制成 `C:\Users\<你>\.claude\CLAUDE.md` |
| Claude 设置 | `docs/claude-setup/settings.json` → `~/.claude/settings.json`（打开 Unity 官方插件市场和 unity 插件） |
| 动画技能 motion-lab | `docs/claude-setup/skills/motion-lab/` → `~/.claude/skills/motion-lab/` |
| 蒸馏出的 game-studio skill（`D:\GameDev\ai-game-studio`，本地仓库，没有远端，作者只用 ycdjry） | `docs/claude-setup/skills/ai-game-studio.bundle`，含完整历史：`git clone ai-game-studio.bundle ai-game-studio`。每次更新 skill 后重新打包：在该仓库里 `git bundle create <本仓库>/docs/claude-setup/skills/ai-game-studio.bundle --all` |
| 项目技能 blender-image-to-3d | 已在仓库 `.claude/skills/` 里，不用动 |
| Claude 的记忆 | `docs/claude-setup/memory/*.md`：放进新账号的项目记忆目录，或者直接让 Claude 读一遍 |
| Unity | Unity 6.3，用 Unity Hub 打开项目。Claude 通过 `unity` 命令行和项目里的 `com.unity.pipeline` 包控制编辑器（见 CLAUDE.md 的 Tools 一节） |
| Blender | 5.2，路径 `C:\Program Files\Blender Foundation\Blender 5.2\blender.exe`。Blender MCP 插件：`uvx mcp-for-blender install-addon`，然后在 Blender 里启用 "Blender MCP" 并 Start MCP Server |
| 浏览器 | 装 Claude in Chrome 扩展，**用和 Claude 桌面版同一个 Claude 账号登录**，否则连不上（2026-10-26 踩过） |
| 网络 | 一直开 VPN；**git 先直连**（2026-11-03 查出 .git/config 写死的代理端口不通时，所有推送都失败，已去掉），直连不通再临时加 `-c http.proxy=...`；其他命令行工具走 `http://127.0.0.1:10090`（`git -c http.proxy=...`、`HTTPS_PROXY`）。**git push 失败时**（2026-10-28 序章会话踩过：`fatal: the remote end hung up unexpectedly`、`schannel: failed to receive handshake, SSL/TLS connection failed`）：git 不走 Windows 系统代理，直接重试没用，改成 `git -c http.proxy=http://127.0.0.1:10090 -c https.proxy=http://127.0.0.1:10090 push`，LFS 文件也会跟着走代理。推完用 `git status -sb` 确认没有 `ahead` |

## 3. 账号（只记哪个账号做什么，不记密码）

- GitHub：`ycdjry`，邮箱 （私人邮箱）。
- Tripo（3D 生成）：（私人邮箱） 登录，Pro 会员，用网页版 studio.tripo3d.ai。2026-10-26 晚剩约 3100 额度。
- Claude：（私人邮箱）（会换的话，新账号照第 2 节恢复）。
- ChatGPT / Codex：出概念图和艺术字，工作目录 `SourceArt/`。
- Mixamo：用户的 Adobe 账号（2026-10-27 登录）。Auto-Rig Pro 没买（2026-10-26 决定先不买）。

## 4. 角色流程（Tripo 网页版，照 Sac 的小王子做法）

Sac 的原文：https://x.com/Saccc_c/status/2110694725640474759 。

1. GPT 出 T-pose（成人用 A-pose）四视图，Claude 审核通过后拆成 front / left / back / right 四张，放在 `SourceArt/concept/`。
2. Tripo 网页：3D 工作台 → **智能网格**（不是"高精度模型"）→ 输入方式选**第二个图标（多视图）**，第三个图标是"批量图片转 3D"，会把每张图各做一个模型，别选错。四张图分别传进 前 / 左侧 / 右侧 / 后 四个格子；"左侧"指人物朝画面左边的那张。
3. 拓扑选四边面；"自定义面数"按 PRD 10.4 的预算填：主角约 12000 四边面（约 2.4 万三角面），伙伴约 8000；生成数量 2（一次 100 额度，出 2 个候选）。AI 模型 P2.0。
4. 先看白模（重点看背面），选好候选再点"纹理生成"（20 额度）。
5. 导出：FBX，"Blender"预设给 Blender 用，"Mixamo"预设给 Unity Humanoid 用。导出不扣额度。
6. 人形角色直接用 Tripo 的"绑定 → 人形，骨骼预设 Mixamo"（20 额度），效果很好。四足（托托）不能用 Tripo 绑定，没有头、脖子、尾巴的骨头；托托用 `SourceArt/blender/build/toto_tripo.py` 在 Blender 里绑。
7. 动作：Tripo"动画 → 预设"里搜"待机 / 行走 / 跑步"，套用和导出都不扣额度。导出时打开"原地播放动画"，**每个动作单独导出一次**，导完检查文件里是不是那段动作（勾选框容易点错）。
7b. 更自然的动作用 **Mixamo**（mixamo.com，用户用 Adobe 账号登录；2026-10-27 起）：不必上传角色（上传 Tripo 绑好的 FBX 会卡在 Processing），直接在默认 X Bot 上搜动作，勾 "In Place"，Download 时 Format 选 FBX Binary、Skin 选 Without Skin、30 fps。**无皮肤文件里没有 T-pose，绝不能"各自生成 avatar"**（2026-10-28 查出：所有角色走路腿歪、站着飘在空中，都是因为每个动作文件拿第一帧或残留的旧骨架当参考姿势，见 `docs/reviews/gait-20261028/README.md`）。正确做法：整个项目只有一个参考 avatar，就是在 Mixamo 选 X Bot、不加动作、With Skin、T-pose 下载的那个文件；所有 Mixamo 动作文件都按 Humanoid + **Copy From Other Avatar** 指向它。不复制动作文件的 `.meta`，不往已有路径换 FBX，不用 heightOffset 补身高；每次导入都跑 `docs/reviews/gait-20261028/gait_diag.cs`（参考姿势膝盖 < 5° 且左右相同，humanScale 和臀高同量级，站立 RootT.y 0.9–1.1）。现用片段："Walking"、"Running"、"Breathing Idle"、"Throw"。
8. Unity 导入、材质、动画机都由 `Assets/_Project/Scripts/Editor/CharacterArt.cs` 生成，菜单 `YBR/Setup/5. Import Characters`；然后重建场景（`YBR/Build/...`）。

## 5. 规矩

- 2026-10-27 用户新分工：所有动效由 Codex 负责，Claude 不做动效。角色动画、动画绑骨蒙皮、移动动画机、过场、镜头、UI 和特效运动需求均交给 Codex，具体边界见 TEAM.md 第 3 节及根目录 AGENTS.md / CLAUDE.md。

2026-10-27 更新：NPC 动画、三色螺旋广场和 50% 灰度的生成入口及检查记录见 `docs/reviews/20261027-movement-plaza.md`。多萝西默认跑步，NPC 使用独立 StoryFigure.controller；重建第一章会自动接好。堪萨斯不要重新打开 ColorGrade.k_ShowTrueColors，否则会绕过 -50 的灰度。

2026-10-27 更新（第二章）：第二章「稻草人」由 `YBR/Build/Chapter 2 (The Scarecrow)` 生成（`Scripts/Editor/Ch2Builder.cs`，是 Ch0GrayboxBuilder 的 partial，复用第一章的地面、砖路、小溪、小屋和角色），文字在 `Localization/Source/Ch2.tsv`（先跑 `YBR/Setup/3. Import Localization Tables`），地图接入在 `MenuBuilder.k_ChapterScenes`（改后重建 `YBR/Build/Main Menu`）。检查方法和截图脚本见 `docs/reviews/ch2-graybox-20261027/README.md`。

- 只有 Codex 用 git；提交说明以 Co-Authored-By 行结尾；**每次提交后都推送**。
- 场景由代码生成，不手改 `.unity` 文件。
- 玩家看到的文字只放在 `Assets/_Project/Localization/Source/*.tsv`。
- 互动键永远是 F。
- 改编的是 1900 年原著，不用 1939 年电影的任何东西（银鞋，不是红鞋）。
- 学到的新做法、做出的新决定，当场写进 TEAM.md 或本文件，再推送。

## 6. 用户退出或重启 Claude 后怎么接着干（2026-11-10 用户说会经常断电、切网络）

会话的对话记录会保留，重开后可以接着聊。但退出那一刻正在跑的东西，不会从断点续上：
- **Claude 在后台开的命令和定时巡查**（run_in_background、Monitor、会话里的 Cron）随 Claude 退出而停，要重新开。
- **克隆里的批处理构建**（YBR_Release 的 Unity -batchmode）：Claude 退出时可能还在跑；电脑断电、关机就一定断了。构建不能续跑，只能重跑。克隆的 Library 缓存还在，第二次会快一些。
- **展示片的录制和编码**：从断掉的那一镜或那一段重来，已经录好的帧和文件还在 `D:\GameDev\_trailer`。
- **_wip 里写了一半的文件、已提交的代码**都在硬盘上，不会丢；没推送的提交，重启后再推。

重启后由总指挥按顺序检查：
1. `git status -sb`：有没有没推送的提交，有就推。共享索引里有没有别人暂存了一半的文件，有就问那个会话，不要替它提交。
2. `D:\GameDev\_eval\editor.lock`：持锁的会话已经不在跑，就是残留锁。先确认编辑器没在编译、没在 Play，再删掉。
3. 编辑器：没开就由总指挥打开；开着的话，看有没有没保存的场景，有就问是谁的，不要直接关掉。
4. 克隆：`git -C D:\GameDev\YBR_Release status`。拆包构建中途断了，克隆会留下分组、贴图设置和 Boot.unity 的改动。下次构建开始时 WebGroups 会自己还原已跟踪的文件；未跟踪的 Boot.unity 要手动删。`Builds/` 里断掉的那一包是半成品，不能拿来测。
5. 用 list_sessions 看各会话状态，把断掉的活重新派一遍。构建和录制都从头跑，不靠记忆接着跑。
