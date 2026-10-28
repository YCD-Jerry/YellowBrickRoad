# 序章多萝西走路复核（2026-10-28 傍晚，"序章"会话）

美术流水线 92aa00a 把所有 Mixamo 片段改成从同一个 X Bot T-pose 重定向、heightOffset 清零之后，重建序章（17:27）并复核。编辑模式，没有试玩。

## 接线（`ch0_dorothy_check.cs`）
- 多萝西用 `Dorothy.controller`（序章场景里有引用），avatar `SK_DorothyAvatar` 有效、人形；片段 Idle/Walk/Run/Throw 四个文件都是 CopyFromOther = `XBot_TPoseAvatar`，heightOffset 0。身上有 FootGrounder、HumanoidAnimator、Footsteps。
- 托托用 `Toto.controller`（Tripo 自带的 Idle/Walk/Run/Sit/Wag，不是 Mixamo，不受这次修复影响）。
- 注意：这个检查跑的时候编辑器当前场景已被第二章会话切到 Ch2，读到的是 Ch2 里的多萝西；controller 和片段是同一份共享资产，序章场景文件里对 Dorothy.controller、SK_Dorothy、Toto.controller 的引用另外用 GUID 核过。

## 固定时间采样（`ch0_gait_samples.cs` → `samples.txt`、`samples_sheet.png`）
序章用的堪萨斯版 `SK_Dorothy`（身高 1.52 m）对照 X Bot 原生，Idle/Walk/Jog/Run 各 0、¼、½、¾ 周期：

| | 膝盖与 X Bot 的差 | 左右对称 | 最低点 | 臀高 |
|---|---|---|---|---|
| Idle | ≤ 2° | 差 6°（与 X Bot 相同，片段本身） | −0.006～−0.002 m | 0.70 m 稳定 |
| Walk | ≤ 2° | 9°（同 X Bot） | −0.013～−0.001 m | 0.66–0.70 |
| Jog / Run | ≤ 2° | 6° / 15°（同 X Bot） | −0.011～+0.013 m | 0.65–0.70 |

结论：没有悬空、没有陷地、没有扭脚；重定向和 X Bot 一致。游戏里 FootGrounder 再按地面贴一次。

## 顺带发现
`SK_Dorothy`（堪萨斯版）现在穿蓝白格子裙、戴遮阳帽，和奥兹版一样（369f0f5 两个都从 dorothy14 v2 重建）。原著里她到芒奇金国才换上蓝白格子裙；序章原来的设定是褪色的灰玫瑰碎花裙。序章开头饱和度 −50，看不太出，但要不要给堪萨斯版换回旧裙子，请总指挥定。
