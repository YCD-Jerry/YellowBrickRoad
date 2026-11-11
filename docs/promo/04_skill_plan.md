# 04 · 开源 skill 方案：把《黄砖路》的做法蒸馏出来

> 宣发会话，2026-11-08。**先交黑客松（11-09）能用的最小版计划**，完整版放在后面。
> 这个 skill 有两个用途：明天黑客松当工具用；之后作为用户的开源招牌（Sac 承诺开源三周半还没兑现，这是空位，见 01 号文件）。

> **用户 2026-11-09 定：** 等游戏打磨得差不多，再重新蒸馏 skill。现在不用动，下面的完整版也等到那时再做。

## 一、它是什么

一个 Claude Code skill：让一个人用**多个 Claude 会话 + 图像 AI + Tripo + Blender + Unity**，把一个故事做成能在浏览器里玩的 3D 游戏。
它卖的不是代码，是**组织方式和踩过的坑**：谁派活、谁拥有哪些文件、画面怎么对照参考图迭代、角色怎么从一张图变成会走路的模型、哪些操作会把编辑器搞死。

- 名字建议：仓库 `ycdjry/ai-game-studio`，skill 名 `game-studio`。一句话介绍：*"Run a studio of Claude sessions that builds a 3D web game. Distilled from The Yellow Brick Road."*
- 许可证：MIT（和我们参考过的 blender-image-to-3d 一样，最容易被人用和转）。
- 语言：SKILL.md 和 references 用英文（skill 是给 Claude 读的，英文触发更稳、受众更大）；另附 `README.zh.md` 中文导读，像 motion-lab 的 `中文导读.md` 那样。

## 二、黑客松最小版（今晚能做完，约 2~3 小时）

### 目录

```
game-studio/
├── SKILL.md                     # 核心，300 行以内
├── references/
│   ├── team-protocol.md         # 多会话分工：总指挥、工人会话、文件归属、交接、锁
│   ├── art-pipeline.md          # 参考图 → 资产拆解 → Tripo / CC0 / Blender → 三机位对照
│   ├── characters.md            # 四视图 → Tripo 多视图 → 六角度白模检查 → Mixamo → 单一 avatar
│   ├── unity-web.md             # 场景由代码生成、本地化表、WebGPU 构建、部署 itch / Pages
│   └── pitfalls.md              # 25 条踩坑（从 TEAM.md 第 6 节和记忆笔记里提炼）
├── templates/
│   ├── CLAUDE.md                # 项目说明模板（交互键、试玩归人类、碰撞体规则……）
│   ├── TEAM.md                  # 团队协作模板（分工表、文件地图、留言板、决定记录）
│   ├── PRD-lite.md              # 一页 PRD：故事、三个场景、一个核心互动、画风
│   ├── worker-brief.md          # 总指挥给工人会话的任务书模板
│   └── devlog.md                # 每日开发日志模板
└── scripts/
    ├── guard.ps1 / guard.sh     # 编辑器在 Play 中就拒绝重编译和重建（退出码 3），有锁就等（6）
    ├── playing.cs               # 给 guard 读 Play 状态
    ├── SceneBuilderTemplate.cs  # "场景由代码生成"的骨架：菜单项 → 清场 → 摆物体 → 定碰撞体 → 保存
    └── review_shots.cs          # 编辑模式三机位截图（远景、剧情机位、近景），用来和参考图并排比
```

### SKILL.md 的骨架

1. **什么时候用**：做 3D 网页游戏 / 把故事做成可探索场景 / 多个 Claude 会话协作做游戏。
2. **角色**：人类 = 导演（定方向、试玩、拍板、登录和付费）；总指挥会话 = 派活和审核，不亲自实操；工人会话 = 一个场景或一个系统一个，只改自己的文件；图像 AI = 只出图；Tripo = 只出模型。
3. **每个场景的流水线**：一页 PRD → 让图像 AI 出**场景总览图**（全景 + 局部 + 色板）→ 资产拆解（Tripo / CC0 包 / Blender / 代码搭）→ 代码生成灰盒 → 换正式资产 → **三机位对照参考图，至少两轮** → 人类试玩。
4. **硬规则**（每条一句 + 为什么）：
   - 场景只由代码生成，不手改 `.unity`。
   - 人类负责试玩，Claude 不驱动 Play 模式测玩法。
   - 重编译、重建、导入前跑 guard，Play 中就停。
   - 一次只有一个会话占用编辑器（editor.lock）。
   - 互相引用的新脚本先写在 `Assets/` 外面，写齐再一起放进去。
   - 共享 git index：按路径提交。
   - 每个放进场景的物体都要决定碰撞体并写进提交信息。
   - Mixamo 动作统一 Copy From Other Avatar 指向一个 T-pose 参考。
   - 随时间变化的机制，机器人测试用随机帧时间（0.008~0.25 s）。
   - 三次没改好就停，换方法。
   - 交互键做成可配置（我们的项目是 F）。
5. **黑客松模式**（见下一节）。
6. 指向 references 的索引。

### 黑客松模式：一天的时间表（写进 SKILL.md）

假设 8~12 小时、1 个人、3 个 Claude 会话并行：

| 时段 | 总指挥会话 | 会话 A：场景 | 会话 B：角色和互动 |
|---|---|---|---|
| 0:00–0:45 | 一页 PRD、画风一句话、给图像 AI 下总览图单 | 建工程（URP、WebGPU）、场景生成器骨架 | 玩家控制器 + 跟随镜头（玩家永远能转镜头） |
| 0:45–3:00 | 审总览图、做资产拆解表 | 灰盒场景 + CC0 环境包 | Tripo 角色（人类在网页上点）→ Mixamo → 进游戏 |
| 3:00–5:00 | 审三机位对照图 | 灯光、后期、草和天空 | 一个核心互动（按 F）+ 一段剧情 / 对话 |
| 5:00–6:30 | 定剪辑脚本 | 第二轮画面对照 | 标题页、结尾 |
| 6:30–8:00 | README、提交 | 网页构建、上传 itch / Pages | 人类录 1 分钟视频 |

关键取舍：**只做一个场景，做到能截图**。宁可小，不可粗（我们 TEAM.md 第 2 节的第一条）。

### 今晚做最小版要取的材料（都在本仓库，需要改写成通用的）

| 来源 | 提炼成 |
|---|---|
| `CLAUDE.md`、`SourceArt/TEAM.md` 第 3~6 节 | `templates/CLAUDE.md`、`templates/TEAM.md`、`team-protocol.md` |
| `docs/REFERENCE_SAC.md`（我们对 Sac 方法的对照） | `art-pipeline.md`、`characters.md`（用我们自己的话写，引 Sac 长文的链接，不抄原文） |
| TEAM.md 第 6 节规则 9~12、`docs/claude-setup/memory/` 里的教训 | `pitfalls.md` |
| `D:\GameDev\_eval\guard.ps1`、`playing.cs`、`hand_back.cs` | `scripts/`（去掉写死的路径，改成参数） |
| 任意一个 `ChNBuilder.cs` 的结构 | `SceneBuilderTemplate.cs`（只留骨架，不含我们的场景内容） |
| `docs/devlog/` 的格式 | `templates/devlog.md` |

### 黑客松前要确认的一件事

很多黑客松要求"作品在比赛期间做"。skill 和 Unity 包一样属于**事先存在的工具**，一般允许，但**最好在提交说明里写明"使用了我开源的 game-studio skill"**；如果规则禁止事先准备的代码，就只用 SKILL.md 和模板，不用 scripts。用户看一下比赛规则。

另外，如果比赛要求的技术栈不是 Unity（比如只许网页原生），这个 skill 的分工、流水线和画面对照部分照样能用，Unity 那部分换成 Three.js。

## 三、完整版（黑客松之后，配合游戏首发一起发）

在最小版上加：

- `references/story-to-game.md`：怎么把一本书拆成章节、每章一个"想截图的瞬间"、旁白插画页、原著边界（公版和改编版的区分，例：银鞋 vs 红宝石鞋）。
- `references/look-dev.md`：灯光、后期、草和云的着色器思路，"绘本感"的数字（从各章 look 审查里提炼）。
- `references/devlog-and-backup.md`：GitHub 是唯一备份、每天提交和写日志、换账号怎么恢复（`docs/RECOVERY.md` 的通用版）。
- `references/sound.md`：免费配乐和音效的找法、登记、署名放鸣谢页。
- `scripts/` 加：本地化表导入、Blender 无头运行的模块生成脚本骨架、资产体积检查（单文件 50 MB 上限）。
- **防裁切（用户 2026-11-09 要放进 skill，本机已写入，没推送）：** 放到网站和帖子的图，下单写明安全区，验收看实际裁切对照图。规矩在 `references/art-pipeline.md` 第 4、6 节和 `references/shipping.md` 第 2 节，工具是 `scripts/crop_sheet.py`（来自 `SourceArt/tools/crop_sheet.py`）。重新蒸馏时保留。
- **展示片分支（用户 2026-11-10 要加，本机已写入，没推送）：** `references/showreel.md` 加 `scripts/showreel/`，内容来自展示片会话的做法（`10_showreel_plan.md`、`docs/promo/showreel/`）：Play 里逐帧存游戏画面、拍摄路径和穿越机一镜到底、真实按键录玩法、先出样张再整段录、按音乐小节剪辑、导出后用解码的成片核验对位和私人信息。项目专用的镜头脚本没有拷，只放通用的库、一个示例镜头和工具。重新蒸馏时按展示片的最终版本再刷新一次。
- **生成器的资产和场景一起提交、出包前查断引用（用户 2026-11-11 点名要放进 skill：「这个经验特别重要」）：** N-287 的经验。场景生成器每次重建都会重写网格、材质等 `.asset`，子对象的 fileID 全部换新；只提交场景、不提交 `.asset`，从 git 出的包里网格就是空的（第四章的沟变成一块平的绿色、脚下的砖消失），编辑器读的是本机文件，看不出来。两个场景共用一个生成的资产，重建一个就会断另一个（第六、八章的远林和喷泉）。做法写进 `pitfalls.md`（放在最前面几条），`scripts/` 加 `refcheck.py`（来自 `tools/refcheck/refcheck.py`：查所有已提交场景的引用在资产里是否存在，`--work` 查磁盘），`SceneBuilderTemplate.cs` 里的网格保存改用「同名网格原地覆写、编号不变」（来自 `Scripts/Editor/GeneratedMeshAsset.cs`），出包清单第一步就是跑 refcheck。规矩原文见 TEAM.md 第 6 节第 16 条。重新蒸馏时保留。
- `examples/`：一个十分钟能跑起来的最小示例工程（一块草地、一个角色、一个按 F 的互动），全部用 CC0 资产。
- 一段 1 分钟的演示视频和一张"AI 制片厂组织图"放进 README。

## 四、哪些东西不能放进 skill

| 不能放 | 原因 |
|---|---|
| 邮箱、真名、年龄、城市、账号名、代理端口、`D:\GameDev` 这类本机路径 | 隐私；通用 skill 不该带个人环境 |
| `docs/claude-setup/memory/`、`USER-SUMMARY.md` 原文 | 里面有大量个人信息，只能**提炼规则**，不能复制 |
| 我们游戏的模型、贴图、插画、字图、音乐、场景代码 | 是游戏本身的资产；Tripo 生成物的商用和再分发权限按用户的 Tripo 套餐条款走，没核实前不公开 |
| Sac 长文的原文和截图 | 别人的版权；只放链接，用自己的话总结 |
| 第三方 skill 的复制品（blender-image-to-3d、blender-asset-qa） | 写"推荐配合使用"并给链接；确实要附带就连同 LICENSE 一起，标明出处 |
| Tripo 邀请链接、任何推广码 | 影响开源的信任；以后真有合作再在 README 外的地方单独说明 |
| 项目内部编号（ART-136、N-228）和会话名 | 对别人没意义，改成通用说法 |

## 五、发布 skill 的方式

- 仓库：`ycdjry/ai-game-studio`（公开），README 首屏放组织图 + 一句话 + 一行安装命令 + 游戏试玩链接。README 只讲用法，不写授权和版权段落（项目规矩），许可证只放 `LICENSE` 文件。
- 安装说明：复制到 `~/.claude/skills/game-studio/` 或项目的 `.claude/skills/`。
- 发布后给 awesome-claude-skills 一类的列表提 PR；在 X 首发帖、长文、HN 帖里都链接它。
