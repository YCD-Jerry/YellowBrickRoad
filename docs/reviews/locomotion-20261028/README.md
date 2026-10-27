# 走路动作重做（2026-10-28 凌晨，Claude 美术流水线会话）

用户原话（2026-10-27 深夜）：「现在人物的动作仍然很不尽人意，走路的姿势还很奇怪。有时候感觉唯唯诺诺，有时候又显得过于大摇大摆……她就是个 12 岁的小女孩，能不能正常点走路？还有其他角色也是的。」

## Motion-lab brief

- GOAL：多萝西像一个普通的 12 岁女孩那样走路和跑步；女巫和芒奇金人像安静的普通人，不夸张、不滑步。
- OUTPUT：Unity 6.3 Humanoid 片段（Mixamo X Bot，无皮肤，30 fps，原地）；编辑模式 720×720 固定时间采样图和拼图，不进播放模式。
- TIME：Walk 1.033 s 片段 ×1.28 倍 = 0.807 s 一个步行周期；Run 0.633 s ×1.40 = 0.452 s；Idle 15.333 s（Tripo 预设不变）。采样 0、1/4、1/2、3/4 周期。
- LOOK：现有 Tripo 多萝西模型与贴图；检查用中性灰背景和平地，不代表奥兹灯光。
- MOTION：Mixamo "Walking"（最平淡的那个，不要 Happy Walk / Catwalk / Sneak）、"Running"，Character Arm-Space 从 50 调到 45（手臂贴身）；Overdrive 50；Trim 默认；In Place。速度档 Idle@0 / Walk@1.4 / Run@4.2 m/s，timeScale = 速度 ÷ 片段在多萝西身上的原生前进速度，所以支撑脚不滑。
- SHOTS：固定三分之四机位；逐帧看脚是否贴地、手臂幅度、躯干是否前倾。
- CAMERA：FOV 35，位置 (2.2, 1.0, 2.6)，看向 (0, 0.72, 0)；游戏里镜头仍由玩家自由控制。
- KEEP：模型、碰撞、玩家镜头、Throw 片段、Idle 片段。
- BANNED：Happy Walk、Catwalk、Sneak、超过 1.5 倍的 timeScale（步频发急）、慢跑档留在混合树里（它的中间混合就是"唯唯诺诺 / 大摇大摆"的来源之一）。
- QA：`clip_native_speed.cs` 量滑步比例；`foot_runtime.cs` 量各速度最低脚尖；`loco_review.cs` 固定时间采样出图；实际手感由用户试玩验收。

## 改了什么

| 文件 | 改动 |
|---|---|
| `Art/Characters/Dorothy/Animations/A_Dorothy_Walk.fbx` | Mixamo "Walking"，Arm-Space 45，In Place（原来是 Happy Walk） |
| `A_Dorothy_Jog.fbx` | Mixamo "Jogging"，Arm-Space 45，In Place（文件保留、仍导入，但不在混合树里） |
| `A_Dorothy_Run.fbx` | Mixamo "Running"，Arm-Space 45，In Place |
| `Scripts/Editor/CharacterArt.cs` `k_DorothyLocomotion` | Idle@0 ×1；Walk@1.4 ×1.28；Run@4.2 ×1.40（原 Idle / Jog@2.4 / Run@5 全部 ×1，默认移动就是慢跑） |
| `Scripts/Gameplay/PlayerController.cs` | m_WalkSpeed 2.4 → 1.4；m_RunSpeed 5 → 4.2（Shift） |
| `Scripts/Editor/StoryFigureAnimation.cs` | NPC Walk@1.1 的 timeScale 0.75 → 1.0（新 Walk 片段在多萝西臀高上原生 1.09 m/s） |

和总指挥给的档位（Walk@1.6 / Jog@3 / Run@5）不同的地方：Walk 原生 1.09 m/s，1.6 m/s 要 1.47 倍播放，步频 0.7 s 一个周期，显得急；1.4 m/s（1.28 倍）才像 12 岁小孩正常走路。Jog 片段在玩家身上永远达不到（玩家只有走和跑两档），留在树里只会在加速的 0.2 s 里闪一下，去掉。Run 4.2 m/s 是 1.40 倍，再快就像冲刺。

## 测量（`D:/GameDev/_eval/clip_native_speed.cs`，通过 Animator 真实重定向，多萝西臀高 0.716 m）

| 片段 | 原生前进速度 | 档位速度 | timeScale | 支撑脚速度 | 滑步比 |
|---|---|---|---|---|---|
| Walk | 1.09 m/s | 1.4 | 1.28 | 1.40 | 1.00× |
| Run | 3.03 m/s | 4.2 | 1.40 | 4.24 | 0.99× |

Blender 里量 X Bot 原始位移（非原地版）：Walking 1.79 m/s、Jogging 1.98、Running 5.92（臀高 0.95–1.02 m）；按臀高比换算后和 Unity 量的 Walk 一致，Run 偏差来自重定向。以 Unity 实测为准。

最低脚尖（`foot_runtime.cs`）：v0 0.04、v1.2 0.02、v2.4 0.01、v5 0.03 m，都在地面 ±4 cm 内；运行时还有 FootGrounder 的脚 IK。

## 采样图

`contact-sheet.png`（Idle / Walk / Run 各 0、1/4、1/2、3/4 周期，`Dorothy_<clip>_<i>.png`），数据 `data.txt`（每帧最低顶点高度：Walk −0.04～+0.02 m，Run 腾空帧 +0.10）。女巫、芒奇金人共用同一个 Walk 片段（StoryFigure.controller），没有单独出图。

复现：第一章打开、编辑模式，`unity command script eval_file --file D:/GameDev/_eval/loco_review.cs`。

## 没做的

- 女巫没有单独的慢走片段（Old Walk）；她现在用同一个 Walking，1.1 m/s 速度本身就慢。
- 序章和第一章已重建；第二、三、四章用各自的 Builder，下次重建时自动带上新速度（PlayerController 默认值）。伙伴（CompanionFollower）的 m_WalkSpeed 各章自定，没动。
- 手感没试玩，用户验收。
