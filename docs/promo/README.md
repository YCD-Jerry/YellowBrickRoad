# 宣发 · Promo

怎么把《黄砖路》发出去，以及怎么借它打造 Jerry 的个人影响力。宣发会话负责这个文件夹（2026-11-08 起）。这里的帖子、私信全是草稿，由 Jerry 自己发。

| 文件 | 内容 | 状态 |
|---|---|---|
| [01_sac_why_it_worked.md](01_sac_why_it_worked.md) | Sac《小王子》在 X 上为什么火：数据、钩子、节奏、哪些靠积累、哪些能复制 | 2026-11-08 |
| [02_jerry_playbook.md](02_jerry_playbook.md) | 零粉丝起步的打法：定位、发布前清单、节奏、中英首发帖草稿、各平台、借力 | 2026-11-08 |
| [03_trailer_script.md](03_trailer_script.md) | 一分钟试玩视频：Jerry 定的飞行拍开场（堪萨斯一闪到奥兹）、分镜、拍摄工具要求、录制清单 | 2026-11-08 重写 |
| [04_skill_plan.md](04_skill_plan.md) | 开源 skill 方案，先交黑客松最小版 | 2026-11-08 |
| [05_public_repo_plan.md](05_public_repo_plan.md) | 公开版 GitHub 方案：能公开什么、必须剔除什么、核心源码收费是否可行 | 2026-11-08 |
| [06_launch_readiness.md](06_launch_readiness.md) | **发布前检查**：还差什么、要 Jerry 决定什么、发布顺序、给总指挥的命令草稿 | 2026-11-08 |
| [07_release_preflight.md](07_release_preflight.md) | **发布版预检**（没开 Unity）：包体估算、仓库缺文件、网页版和编辑器的差别、建议路线 | 2026-11-08 |
| [08_itch_page.md](08_itch_page.md) | itch 页面文案（中英）、截图清单、后台设置，含 AI 披露 | 2026-11-08 |
| [09_channels.md](09_channels.md) | **四个渠道**：Steam、itch、下载、网页端的限制和路线，定价选项，上 Steam 要多做的事 | 2026-11-08 |
| [tools/](tools/) | 预检脚本：改动分类、包体估算 | 2026-11-08 |

## 开源 skill 的进度

- 2026-11-08：`game-studio` skill 完整版做好，在本机 `D:\GameDev\ai-game-studio`（独立的 git 仓库，**还没推送**：Jerry 决定新建一个 GitHub 账号再推，推之前要换作者信息和链接）。内容：SKILL.md、13 份参考、13 份模板、Unity C# 起点（对照 Unity 6000.3 编译通过）、编辑器安全脚本和 Claude Code 拦截钩子、3 个测试用例。
- 对比测试（每组各跑一次，有 skill vs 没 skill）：通过率 95% vs 58%。黑客松计划 6/7 vs 4/7，共享编辑器安全 6/6 vs 4/6，故事改编成章节 6/6 vs 3/6。有 skill 的运行耗时和 token 约为 1.5 到 2.3 倍。
- 用户 2026-11-08 调的大地图排版（共用列、上下镜像、信息栏一条中轴、按大小分主次）已提炼进 `references/layout-and-ui.md`。
