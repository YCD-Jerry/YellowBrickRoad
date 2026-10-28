# 走路动作第二轮（2026-10-28 中午，美术流水线会话）

用户试玩反馈（2026-10-28 早）：所有角色走/跑时脚扭曲（双脚向内扭、脚尖朝下、小腿弯折）；待机时腿左右摇摆。

## 改了什么

| 文件 | 改动 |
|---|---|
| `Scripts/Gameplay/FootGrounder.cs` | 只驱动脚的 IK **位置**，旋转权重归 0（原来 0.7，脚跟着坡面法线转，就是扭脚的来源）；臀部下沉和贴地逻辑不变 |
| `Scripts/Gameplay/HumanoidAnimator.cs` | Speed 死区：实际速度 < 0.1 m/s 按 0 写入，站着时不再混入一点 Walk（这就是待机腿摇摆） |
| `Art/Characters/Dorothy/Animations/A_Dorothy_Idle.fbx` | Tripo 预设待机 → Mixamo "Breathing Idle"（无皮肤、30 fps、Arm-Space 50、循环）；StoryFigure（女巫、芒奇金人等）共用这个文件，所以 NPC 一并换了 |
| `Scripts/Editor/CharacterArt.cs` `LiftSunkenBody` | 身体高度偏移改成双向归一：Breathing Idle 的 RootT.y 均值是 2.06（Mixamo 这段带了两倍根高），原规则只抬"陷下去"的片段，导入后她悬在 0.78 m；现在 |均值 − 0.975| > 0.1 都修正 |

## 采样（contact-sheet.png）

固定三分之四机位，编辑模式，不进播放模式。Idle 四帧最低点 −0.007～−0.016 m（贴地、两脚不动）；Walk/Run 与第一轮一致（支撑脚贴地、摆动脚抬起）。脚扭曲发生在播放模式的 IK 阶段，编辑模式采样不出；这里只能证明片段本身和贴地没问题，位置 IK 的手感由用户试玩验收。**如果位置 IK 仍扭脚**：把 FootGrounder.Place 里的位置权重也归 0（或在 HumanoidAnimator.Ground() 里不再 AddComponent），只靠 Height Offset。

序章和第一章已重建（guard 通过，playing=False）。
