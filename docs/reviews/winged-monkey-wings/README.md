# 飞猴的翅膀骨（2026-11-06，建模）

总指挥的单：Tripo 只绑了人形，`Characters/WingedMonkey/SK_WingedMonkey` 的翅膀跟着手臂动。给翅膀加骨和权重，做扇动、滑翔循环，导出不破坏 Humanoid；猴王共用，顺便重量金链和毛领。

## 做了什么

- **骨头**：`SourceArt/blender/build/figure_wings.py`。每边三根，挂在 `mixamorig:Spine2` 下：`WingL1` 从肩胛骨上沿的翅根到翅膀弧顶，`WingL2` 到腕（初级飞羽开始的地方），`WingL3` 沿初级飞羽到翅尖；右边 `WingR1..3` 镜像。L、R 是猴子自己的左右。翅根放在上沿（前缘），像鸟的肩：放低了，翅膀放平时内侧那圈羽毛会往前翻，穿过肩膀。
- **权重**：原来挂在两臂骨上的翅膀顶点（每边约 3430 个）全部改挂三根翅膀骨，按沿翼展的位置在关节处平滑过渡；翅根贴背的一小圈和 Spine2 混合。身体、手臂的权重没动。
- **构建**：`figure_build.py` 在 WingedMonkey 定好身高后调 `figure_wings.add_wings()`，所以以后重建这个角色都会带上翅膀骨。新加 `--out <folder>` 参数，可以先导出到别处看再放进来。网格和比例和原来一样（27975 个顶点、1.2 m、骨架缩放 1.2），只多了 6 根骨头、6 个顶点组。
- **动画**：`Scripts/Gameplay/WingBeat.cs`。不是 Humanoid 骨，Avatar 和动画片段都不受影响；每帧在 Animator 之后从静止姿势转翅膀骨。角度只由时间和模式决定，固定时间采样就能看到游戏里的样子。和 `SkirtSpring` 一样，场景加载时自己装到所有带 `WingL1` 骨的 Animator 上，构建器不用加。
  - `Flap` 扇动：节拍 8.5 弧度/秒，和 `Ch7Flyer` 的身体起伏同频，下扑时身体上升；上挥时手腕收拢。
  - `Glide` 滑翔：展平，翅尖有很慢的小幅颤动。
  - `Fold` 收翅：贴背，轻微呼吸。
  - `Auto`（默认）：脚下 0.55 m 内有地就收翅；在空中，慢或者在爬升时扇，快（7 m/s 以上）或下降时滑翔，模式之间 0.35 秒缓入缓出。`Hold` 可以固定一种，`TimeOffset` 错开同一群里的节拍。
- **猴王的金链和毛领**：`ch7_treasure.py` 现在在猴子模型放大到 1.5 m 的真实身体上生成：从脖子轴线往外打射线量到皮肤（不量翅膀；最远到肩宽 0.125 m，因为模型是 T 字手臂，游戏里手臂是垂着的），毛领贴着皮肤往外长，链子压在毛领上，宝石落在胸口的毛领上。毛领的上沿降到下巴下面，原来那么高像一把白胡子。

## 给第七章（`Ch7Builder3` 是你的，我没改）

- **翅膀会自己动**，不用加组件。`Ch7Flyer` 还管身体的起伏和前倾，留着。要让翅膀和身体同拍：在 `Ch7Flyer.OnEnable` 里加 `var wings = GetComponentInChildren<YBR.Gameplay.WingBeat>(true); if (wings) wings.TimeOffset = m_Seed;`。剧情里要固定姿势时设 `wings.Hold`。
- 构建器里那句注释"its wing bones are the 建模 session's, so for now the body does the flying"可以改了。
- **猴王的金链和毛领**：现在是 `Ch7Model(thing, king.Find("Visual")).transform.localPosition = (0, 1.3, 0)`，挂在 Visual 上，高度也不对（1.3 已经到下巴）。应该挂在 Spine2 骨上，跟着身体动。数字在下面"Unity 里量到的"一节，由 `wing_shots.cs` 量出。

## 给美术流水线

`SK_WingedMonkey.fbx` 已经放进去了（Unity 刷新时按原来的 .meta 导入）。请跑一次 Import Characters，确认 Avatar 还是 Humanoid、材质对。

## 自评

翅膀 88：三种姿势在 Blender 和 Unity 里都对，翼展平时羽毛不穿身体；翅根内侧放平时有一小片羽毛叠在一起，近看能看出。没进 Play，没人看过它在天上飞。金链和毛领 90。

## Unity 里量到的（编辑模式，`docs/claude-setup/eval/wing_shots.cs`，没进 Play）

- 导入后 Avatar `SK_WingedMonkeyAvatar`：Humanoid、有效。蒙皮 71 根骨（原来 65）。
- 一拍里 12 个固定时刻，左翅尖（`WingL3` 的根）离脚的高度：1.09 0.99 0.92 0.89 0.90 0.96 1.05 1.13 1.20 1.23 1.22 1.17 m，一上一下，平滑。
- 图：`unity/glide_back.png` 滑翔、`unity/flap0_front.png` 下扑到一半、`unity/flap50_back.png` 上挥到一半（翅尖最低在四分之一拍，最高在四分之三拍）、`unity/fold_back.png` 收翅、`unity/king_front.png`、`unity/king_side.png` 猴王。
- **猴王的金链和毛领**（两件原点相同）：挂在 `mixamorig:Spine2` 上，`localPosition (-0.0041, 0.0994, 0.0015)`、`localEulerAngles (11.82, 281.74, 359.61)`、`localScale` 为 1 除以 Spine2 的 lossyScale（猴王 1.5 m 时是 1.5，即 0.6667；`BoneMount` 就是这么算的）。也可以用 `BoneMount(name, spine2, world, figure.rotation)`，`world` = 猴王脚下 + 朝向 × (-0.003, 1.14, 0.09)，即静止姿势下脖子根的中心，模型面朝 +z。链和毛领已经是 1.5 m 猴王的尺寸，世界缩放保持 1。
