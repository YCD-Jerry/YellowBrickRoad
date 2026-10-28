# 序章换上堪萨斯版多萝西（2026-10-28 晚，"序章"会话）

美术流水线 8f101b9 交付 `SK_DorothyKansas`（ART-189）。序章 `BuildDorothy(..., CharacterArt.DorothyKansasModelPath)`，其他章不变（参数默认仍是 SK_Dorothy）。先跑 `YBR/Setup/5. Import Characters`，再重建序章。编辑模式检查，没有试玩。

## 数据（`ch0_anim_check.cs`、`ch0_kansas_gait.cs` → `samples.txt`、`samples_sheet.png`）
- 场景里的模型：SK_DorothyKansas，连头发顶高 1.51 m，avatar `SK_DorothyKansasAvatar` 有效，材质 M_DorothyKansasPrint。控制器仍是 `Ch0_Dorothy.controller`（Idle / Walk @1.4 / Run3 @4.2，Throw，PickUp = PickUpGround）。
- 手上挂点 StickGrip lossy 1.000，拿着的树枝 0.06×0.06×0.70 m，抓树枝 2.2 s。
- 走路：Idle、Walk、Run3 的膝盖和 X Bot 差 ≤ 2°，对称性和 X Bot 相同；最低点站立和走路 −0.012～−0.004 m。
- 两个小问题：①脚尖比 X Bot 多朝外约 12°（Idle 28/35 对 16/23），是模型自己的静止姿势带来的，看着像"外八"可以再查；②蹲下捡（PickUpGround）时最低点 −0.09～−0.10 m（X Bot −0.04），应是跪地的膝盖和裙摆没进地里，美术流水线正在处理这个动作的穿模。

## 和设定不符（`front.jpg`、`back.jpg`）
STYLE_GUIDE 的 {DOROTHY}：头发"gathered at the nape with a plain knotted strip of cloth … **absolutely no bow, no ribbon loops, no braided pigtails**"，衣服要"a worn cream **apron**, sleeves rolled to the elbows"。这版模型：
- **两条麻花辫**：设定明确不要，而且"麻花辫"是 1939 年电影的标志造型（TEAM 第 2 节第 3 条）。
- **没有围裙**，袖子是短泡泡袖，不是卷到手肘。
- 对的地方：褪色玫瑰碎花裙、白色小圆领、没有遮阳帽、棕色系带短靴、身高和 SK_Dorothy 一样。

已报总指挥决定要不要返工（GPT 图 → Tripo）。序章先用这一版。

## v2（2026-10-29，美术流水线按 STYLE_GUIDE 重做，路径不变）
序章重建后核对（`ch0_anim_check.cs`、`ch0_kansas_gait.cs`、`ch0_stick_check.cs`，截图 `v2_front.jpg`、`v2_back.jpg`）：
- 连头发顶高 1.48 m，avatar 有效；Idle、Walk、Run 和 X Bot 相差 ≤2°，最低点 −1.2～0 cm（站、走）；手上挂点 lossy 1、树枝 0.06×0.06×0.70 m；跪下捡（PickUpGround2）在 1.55 s 抓到树枝。
- 对照 {DOROTHY}：**没有辫子了**，头发在后颈低扎；**有围裙**（奶油色，两个口袋）；褪色玫瑰碎花裙、小圆领、不戴帽子、棕色系带短靴都对。
- 还剩一处小出入：袖子仍是短泡泡袖，不是"卷到手肘"。只是细节，已报总指挥定要不要再改。
- 脚尖外八约 12°，和 v1 一样，是模型的站姿带来的。
