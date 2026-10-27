# 2026-10-27：移动动画、三色广场和堪萨斯灰度

用户要求：多萝西默认跑步，女巫和芒奇金人移动时走路，圆形广场内三条路螺旋交汇再向外延伸，堪萨斯保留约一半颜色。

## 动作约定

- GOAL：移动的角色有连续步态，停下后自然回到待机。
- OUTPUT：Unity Humanoid 动画机；复用现有 Tripo 预设，不生成新动作、不消耗 Tripo 额度。
- TIME：Walk 2.33 s、Idle 15.33 s，循环；验证采样时刻 0.25 s、0.85 s。
- LOOK：保留角色模型、衣服及原始贴图。
- MOTION：NPC 的 Speed 从实际平面位移得到，阻尼 0.1 s；Walk 在 1.1 m/s 档以 0.75 倍速播放。
- SHOTS / CAMERA：只进行编辑模式姿态取样与视觉检查，不接管玩家镜头、不进入播放模式。
- KEEP：多萝西原先已经改好的 Idle@0 / Run@2.4（0.8x）/ Run@5（1.15x）。
- BANNED：根运动再叠加脚本位移、A-pose 滑行、碰撞体丢失。
- QA：四个 NPC 的 avatar 和动画机有效，关闭 root motion；临时副本在编辑模式采样，小腿旋转差为 4.59° / 6.61°，确认骨骼确实受 Walk 驱动。实际跟脚及步速仍由用户在游戏中验收。

`StoryFigureAnimation.cs` 是 Ch0GrayboxBuilder 的 partial 扩展，由 Ch1Builder 的 StoryFigure 调用。控制器原地重建，保留 GUID；重建入口仍是 `YBR/Build/Chapter 1 (The First Day in Oz)`。

## 广场

半径 2.6 m。黄、绿、红各占一个连续扇区，边界随半径弯转 155°，外缘转角导数归零，与出口衔接。砖块从共同极坐标分区切出，分区间留灰缝，共用一张底床；没有三层路面叠在广场内部。黄色朝南，红色朝西北，绿色朝东北；离开广场后红绿道路仍分别向西、东延伸。保留原 `SM_PlazaYellow.fbx` 路径与 GUID，场景对象名为 `SpiralBrickPlaza`。

`RoadMaterials` 根据 FBX 每个材质槽的 M_RoadYellow/Green/Red 前缀选择调色板。直接使用 FBX 原始 mesh 时需绕 Y 转 180°，否则颜色会接错路口。`OzLand.Hills` 在广场 3 m 半径内压平，3–6 m 平滑衔接山丘。

预览：`SourceArt/blender/roads/review/spiral_top.png`（Blender），`spiral_unity_top.png` 和 `spiral_unity_oblique.png`（Unity 编辑模式）。最终预览三种颜色均接到对应出口。生成命令：

```powershell
& 'C:/Program Files/Blender Foundation/Blender 5.2/blender.exe' -b --factory-startup --python SourceArt/blender/build/road_build.py -- --root D:/GameDev/YellowBrickRoad
```

广场和道路使用地面的 MeshCollider 承载行走，本身不新增碰撞体；NPC 保留胶囊碰撞体、运动学 Rigidbody 和 NavMeshObstacle。地形函数改变后通过场景生成器重新生成并烘焙 NavMesh。

## 灰度

`ColorGrade.k_KansasSaturation = -50`；`k_ShowTrueColors = false`，关闭旧的序章全彩审核开关。必须同时核对 Volume、运行时 BaseSaturation 和 m_TrueColors，否则数值虽然是 -50，实际仍可能显示全彩。奥兹开门后仍渐变到饱和度 0。

最终数据检查：Ch0 与 Ch1 初始 saturation=-50、override=True、base=-50、bypass=False；相机后处理开启、Volume 在相机 mask 内。Ch1 缺失脚本 0；编译错误 0，控制台错误/警告 0。没有进入游戏试玩。
