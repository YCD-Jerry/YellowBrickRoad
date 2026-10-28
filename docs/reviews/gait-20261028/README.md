# 所有角色走路姿势不对：根因调查（2026-10-28 下午）

用户试玩反馈：所有人物走路姿势完全不对。截图里铁皮人走路时膝盖弯着、身体后仰（`playtest_tin_knees.webp`），稻草人和多萝西站着说话时悬在半空（`playtest_floating.webp`）。上午已经有过一次"脚往里扭、脚尖朝下、小腿弯折"的反馈，当时只改了 FootGrounder 的 IK 旋转（d2ac0df），没有找到根因。

## 结论（一句话）

**每个 Mixamo 动作文件都按"无皮肤 + Humanoid + 用自己生成 avatar"导入，而无皮肤的 Mixamo 文件里没有 T-pose。Unity 只能拿动作第一帧（或换文件前残留的旧骨架）当参考姿势，所以每段动作在重定向时都带着一个歪的参考姿势，套到谁身上都歪。**

Humanoid 重定向先把动作换算成"相对参考姿势（应当是 T-pose）的肌肉值"，再套到目标角色上。参考姿势本身膝盖就弯着，换算出来的腿就一直错一个固定角度，而且左右不一样。

## 证据（`gait_diag.cs`，编辑模式只读，不进播放模式）

`avatar_reference_pose.txt`：每个文件的 avatar **实际存的参考姿势**（HumanDescription.skeleton）：

| 文件（谁在用） | 参考姿势膝盖弯曲 左/右 | humanScale | 文件里真实臀高 | 结果 |
|---|---|---|---|---|
| SK_Dorothy / SK_TinWoodman / SK_Scarecrow 等 Tripo 模型 | 3–20°，左右相同 | 0.7–0.87 | 一致 | **正常** |
| A_*_Walk（多萝西、稻草人、铁皮人、所有 NPC 共用） | **40° / 24°** | **151.7** | 1.47 | 走路腿歪、左右不对称 |
| A_*_Run | **36° / 21°** | **153.8** | 1.38 | 跑步同样 |
| A_Dorothy_Jog | 39° / 30° | 155.2 | 1.40 | |
| A_Dorothy_Throw / Sleep、A_TinWoodman_Chop | 18° / 24°，**三个文件一模一样** | 149.268，**三个一模一样** | 1.28–1.64 | `.meta` 是互相复制的，骨架是别的文件的 |
| A_*_Idle（Mixamo Breathing Idle） | 6° / 6° | **0.716 = 多萝西模型的值** | 1.48 | 参考骨架是多萝西的，不是 X Bot 的 |

- 胳膊在参考姿势里是平的（−2°），因为 Unity 自动"强制 T-pose"只管胳膊，**不管腿**。
- humanScale ≈ 150 说明参考骨架是以厘米存的（这些 `.meta` 最早是给 Tripo 的旧动作文件建的，后来把 Mixamo 文件换进同一个路径，`.meta` 里的旧骨架跟着留了下来）。所以 RootT.y（身体高度）只有 0.005，角色陷进地里。
- Idle 的参考骨架借的是多萝西（臀高 0.70），文件实际臀高 1.48，于是 RootT.y = 2.06，**身体被抬到两倍臀高，人就飘在空中**。多萝西的 Idle 被 `heightOffset 1.084` 硬压下去了，稻草人和铁皮人的 Idle 是 0，所以飘得最明显。

## 为什么之前没查出来

1. **一直在补症状，没查参考姿势**：陷地就加 `LiftSunkenBody` 的 heightOffset，飘起来就改成双向修正，扭脚就关 FootGrounder 的旋转。三次都是同一个根因的不同表现。
2. **验收只看"最低点贴不贴地"**（`locomotion-20261028/data.txt`），没量膝盖角度和左右对称；也只采了多萝西一个人。
3. **流程文档本身就是错的**：`docs/RECOVERY.md` 7b 写着"Skin 选 Without Skin……各自生成 avatar，就能套到任何 Mixamo 骨骼的角色上"。
4. **复制 `.meta` 和替换同名 FBX** 会把旧骨架带进来，Unity 不会报错。

## 以后的规矩（已写进 RECOVERY.md 7b 和 TEAM.md 第 6 节）

1. Mixamo 动作文件**不许各自生成 avatar**。整个项目只用一个 X Bot **T-pose** 参考：在 Mixamo 选 X Bot、不加动作，Download 选 FBX、**With Skin**、**T-pose**，导入成 Humanoid、Create From This Model；所有 Mixamo 动作文件都用 **Copy From Other Avatar** 指向它。
2. **不复制动作文件的 `.meta`，也不往已有路径换 FBX**。换动作就删掉旧 `.meta` 重新导入，或者用新文件名。
3. **不用 heightOffset 补身高**。站立片段的 RootT.y 均值应在 0.9–1.1 之间，不在就说明 avatar 错了，去修 avatar。
4. **每次导入或换动作都跑 `gait_diag.cs`**：每个动作 avatar 的参考姿势膝盖 < 5° 且左右相同，humanScale 和真实臀高同一量级（不能差 100 倍），RootT.y 0.9–1.1。任何一项不过都不许提交。
5. 走路验收的固定时间采样**每个用这套动作的角色都要采**（不只多萝西），除了最低点，还要量**膝盖角度、左右对称、脚尖朝向**。

## 修复（待做）

1. 用户在 Mixamo 下载 X Bot T-pose（With Skin），放到 `SourceArt/mixamo/X Bot TPose.fbx`。
2. Claude 改 `CharacterArt.HumanoidImport`：Mixamo 动作文件一律用 Copy From Other Avatar 指向它，删掉 `LiftSunkenBody` 的 heightOffset 补丁；重新导入所有 A_*.fbx。
3. 每个角色用 `gait_diag.cs` 和固定时间采样验收，再重建各章。`CharacterArt.cs` 和 `StoryFigureAnimation.cs` 是共享脚本，要总指挥点头。

## 修复结果（2026-10-28 傍晚，美术流水线会话；总指挥批准改 CharacterArt.cs）

**做了什么**

1. X Bot T-pose（Mixamo，With Skin，T-pose，FBX Binary）放在 `Assets/_Project/Art/Characters/Mixamo/XBot_TPose.fbx`（原件备份 `SourceArt/mixamo/X Bot TPose.fbx`），Humanoid、Create From This Model，不导入动画和材质。
2. `CharacterArt.ImportMixamoClips()`（`YBR/Setup/5. Import Characters` 里在多萝西之前跑）：扫描 `Characters/*/Animations/A_*.fbx`，凡骨骼是 `mixamorig` 的一律 Humanoid + **Copy From Other Avatar = XBot_TPoseAvatar**，片段名取文件名最后一段（A_Dorothy_Walk → Walk），Idle/Walk/Jog/Run 循环、其余只播一次，原地，heightOffset 0。狮子和卡利达的 Tripo 动物片段不碰。多萝西的片段不再走 `HumanoidImport`。
3. `LiftSunkenBody` 改成只把旧的 heightOffset 清零（名字保留，因为 StoryFigureAnimation 还在调用它；StoryFigureAnimation.cs 没改）。
4. 17 个 Mixamo 片段的 `.meta` 全部重置成只剩 GUID（旧骨架、复制来的设置全清掉，GUID 不变，引用不断），再重新导入：多萝西 Idle/Walk/Jog/Run/Throw/Sleep/PickUp/Wave，稻草人 Idle/Walk/Run/Fall，铁皮人 Idle/Walk/Run/Chop/Cry。
5. 躺着的片段（Sleep）文件里根节点记在站立高度，身体悬在 0.76 m：它的 Root Transform Position (Y) 改为 Based Upon **Feet**（Unity 自带选项，不是 heightOffset），现在臀 0.075 m、头 0.05 m 贴地（`after/lying_clips.txt`）。

**gait_diag 四条（`after/avatar_reference_pose.txt`）：全部通过**

| 项 | 修复前 | 修复后 |
|---|---|---|
| 参考姿势膝盖 左/右 | Walk 40/24，Run 36/21，Throw/Sleep/Chop 18/24 | 全部 **4/4**（X Bot T-pose） |
| humanScale / 臀高 | 151.7 / 1.47（差 100 倍）；Idle 0.716（借了多萝西） | **1.050 / 1.043** |
| 站立片段 RootT.y | Walk 0.005，Idle 2.06 | **0.938–0.981**（Idle/Walk/Jog/Run/Throw/PickUp/Wave/Cry） |
| heightOffset | -0.97～+1.08 | **全部 0** |

例外都是动作本身：Chop 0.876（劈下去整个人蹲低）、Fall 0.389（倒地）、Sleep 原始曲线 1.045 但按脚着地后贴地。

**固定时间采样（`after/samples.txt`、`after/samples_sheet.png`；行：多萝西、稻草人、铁皮人、芒奇金人、X Bot 对照；列：Idle/Walk/Run 各 0、¼、½、¾ 周期）**

X Bot 对照是同一批片段放在它们自己的骨架上，用来区分"片段本来就这样"和"重定向出错"：

| | 待机膝盖 L/R | 走路左右差 | 跑步左右差 | 支撑脚脚尖（+朝外） |
|---|---|---|---|---|
| X Bot（原生） | 27/23 | 9° | 15° | 约 0° |
| 多萝西 | 31/27 | 9° | 15° | 10–15° |
| 稻草人 | 20/14 | 9° | 14° | 7–11° |
| 铁皮人 | 28/24 | 9° | 13° | 10–14° |
| 芒奇金人（NPC） | 42/38 | 9° | 15° | 15–18° |

- 多萝西、稻草人、铁皮人和 X Bot 相差 ≤ 4°：重定向忠实，待机微屈膝和那点左右差是 Mixamo 片段本身。没有脚往里扭（支撑脚脚尖都朝外 7–18°，没有负值）。跑步摆动脚的"脚尖朝向"出现 100–170° 是脚后踢、脚尖朝后朝上时水平投影翻过来，不是扭脚。
- 最低点 −0.01～−0.04 m（游戏里 FootGrounder 按地面再贴），没有悬空也没有陷地。
- **芒奇金人比 X Bot 多弯 12–15°**：不是片段的问题，是 `SK_Munchkin` 自己的静止姿势膝盖就弯 20°（gait_diag 里 SK_Munchkin kneeL/R=20/20，其他 Tripo 模型 3–10°），目标 avatar 以弯膝为"直"。要修得改芒奇金模型的 avatar（静止姿势把腿拉直），归第一章/figure_build，不在这次范围。

**没做的 / 要别人做的**

- 场景没重建：StoryFigure、稻草人、铁皮人的 controller 和第三、四章导演里的 Chop 片段引用要等各章重建场景时重新连上（片段 GUID 没变，片段名没变）。
- 没有试玩；手感由用户验收。

## 芒奇金人直腿（2026-10-28 傍晚，第一章会话；总指挥授权改这四个 .meta）

`SK_Munchkin`、`SK_MunchkinElder`、`SK_MunchkinMoustache`、`SK_MunchkinThird` 的 avatar 参考姿势（`.meta` 里的 HumanDescription.skeleton）膝盖原来弯 20 / 11 / 13 / 13°。`munchkin_legs/munchkin_straight_legs.cs` 把小腿绕膝盖转直到 4°（和 X Bot 一样），髋到脚的方向和脚的世界旋转保持不变；网格和绑定姿势没动。重新导入后 gait_diag 四个都是 kneeL/R = 4/4。

固定时间采样（`munchkin_legs/samples.txt`、`samples_sheet.png`，四个芒奇金人 + 女巫 + 多萝西 + X Bot 对照）：芒奇金人待机膝盖 27/23°，和 X Bot 原生一样（修前 42/38°）；走路左右差 9°、跑步 15°，也和 X Bot 一样；脚底最低点 −0.01～−0.07 m（游戏里 FootGrounder 会再把脚贴到地面）。还剩一点：芒奇金人待机时脚尖朝外 35–43°（X Bot 16–23°，多萝西 25–35°），这是模型自身脚骨的朝向，不是膝盖的问题；用户觉得八字脚明显再修。
