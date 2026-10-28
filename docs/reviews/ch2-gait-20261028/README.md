# 第二章：走路姿势修复后的重建复核（2026-10-28，"第二章"会话）

按 92aa00a（所有 Mixamo 片段从 X Bot T-pose 重定向、heightOffset 清零）重建第二章后，在编辑模式按 `docs/reviews/gait-20261028/README.md` 的办法复核场景里的多萝西和稻草人（不进播放模式）。

- `samples.txt`（脚本 `ch2_gait.cs`）：两人的 controller 分别是 `Dorothy.controller`、`Scarecrow.controller`；Idle/Walk/Run 全部来自 `XBot_TPoseAvatar`，heightOffset 0。固定时间 0、¼、½、¾ 周期的最低蒙皮点相对脚底 −0.044～+0.013 m：不悬空、不陷地。走路左右对称（多萝西 70/28 ↔ 28/60，稻草人 67/25 ↔ 25/57）。`sheet.jpg`：上排多萝西、下排稻草人，各 Idle/Walk/Run 四个相位。
- 顺手修的两件（复核时看出来的）：
  1. **篮子**：第二章的篮子原来是个方块，挂在多萝西面前一个固定点上，不跟手。现在用第一章的 Tripo 篮子，开场由导演挂到右手掌心的 `BasketGrip` 上（和第一章同一个做法；她的骨架有 0.01 缩放，所以篮子建在根下、运行时保持世界尺寸挂过去），交给稻草人时同样挂到他左手。不实心。`ch2_basket.cs` 核对层级和尺寸。
  2. **稻草人被玉米挡住**：Tripo 玉米约 1.9 m，比多萝西高，从路上完全看不见杆上的稻草人。玉米地从篱笆缺口到杆子留一条 2 m 宽的踩出来的小道；稻草人和杆子抬高 0.35 m（脚离地 1.25 m，原著"placed high on a pole"）。`scarecrow_over_corn.jpg`：篱笆缺口处、路上、剧情机位。
- `look_after_rebuild.jpg`：三机位（远景、剧情、近景）重建后。

没有试玩，手感由用户验收。
