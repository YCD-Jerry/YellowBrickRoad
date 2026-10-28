# 第四章：Tripo 狮子和卡利达接线（2026-10-28，"第四章"会话）

`OzProps4.Ch4Model`：先找 `SK_<名>.fbx`（带骨骼版，到了自动优先；Animator 保留，等动作到了再接控制器），没有就用静态 `SM_<名>.fbx`，再没有就退回方块。贴图 `T_<名>_BaseColor.png` 放在第四章自己的材质 `Ch4_CowardlyLion` / `Ch4_Kalidah`。模型自带的碰撞体删掉，**实心的仍是原来的胶囊**（狮子 r0.55 h2.6、卡利达 r0.5 h2.4，运动学）。跳沟、驮人、吼、卡利达追都还是根节点运动；狮子的挤压拉伸照旧作用在 `SM_CowardlyLion` 节点上。

狮子的标记按量到的尺寸（2.36 × 1.80 × 1.00 m）放：骑乘点 (0, 1.08, -0.28)、头 (0, 1.33, 0.80)、鼻子 (0, 1.19, 1.16)。静态网格没有头骨，Director 转 `Head` 只带着鼻子标记动，看不出转头；SK_ 版到了以后把 `Head` 挂到头骨上。第五、六章也调用 `LionFigure`，签名没变，重建后也会换成 Tripo 狮子。

截图（编辑模式临时相机，`D:\GameDev\_eval\ch4_tripo.cs`；为了看清楚，截图时临时把狮子和一只卡利达挪到起点的路上，截完放回，没有保存）：`03_lion_and_kalidah_on_road.png` 最清楚；01/02/04 是近看。没有试玩。

## 骨骼版和铁皮人砍树（2026-10-28 下午，9f54f6f）

`SK_CowardlyLion` / `SK_Kalidah` 接 Generic Animator，控制器 `Art/Graybox/Ch4_<名>.controller` 只有一个 Walk 状态；`Gameplay/BeastGait.cs` 按实际速度调播放速度（站着定帧、2 m/s 时 1 倍、跑最多 1.6 倍），剧情转头落到狮子头骨 `tripo::Head_0` 上。卡利达没有头骨转头（剧情不转它的头）。

砍树和砍树根时，铁皮人用 Playables 单次播放 `A_TinWoodman_Chop`（2.2 s，1.25 倍速），前后各淡入淡出 0.15 s，回到他自己的控制器。手的高度每 0.1 s 采样一次：0.7 s 最高（举斧），0.9 s 最低（劈下），所以音效放在 40%。

截图：固定时间采样，编辑模式下用 AnimationMode 摆姿势，`D:\GameDev\_eval\ch4_pose.cs`，采样、拍、停分三次调用，因为同一帧里蒙皮不刷新。
- `05_lion_walk_mid_stride.png`、`06_kalidah_walk_mid_stride.png`：Walk 第 0.6 s。用的是**原始片段**（带 Tripo 的缩放曲线）。另一个会话正在把缩放曲线去掉（狮子走路时会缩小），那边推送后重拍。
- `07`/`08`/`09`：铁皮人砍树的 0.0 s、0.7 s（举斧）、0.9 s（劈下）。**看姿势，别看高度**：编辑模式采样 Humanoid 片段时根高度不对（同样的方法会让 Idle 浮起 1 m，Chop 沉到地下 0.7 m），游戏里 Animator 会处理好。美术流水线还会统一重导 Mixamo 动作（6f8e897 的根因），重导后再采样一次音效时间点。

没有试玩。
