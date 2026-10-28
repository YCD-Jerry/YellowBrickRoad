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
