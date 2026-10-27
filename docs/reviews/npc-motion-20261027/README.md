# NPC 动画接手与画面检查（2026-10-27）

用户最新决定：所有动画和动效由 Codex 负责，Claude 不再处理。现有 e5c7364 接线保留，角色碰撞仍为原胶囊、运动学刚体和导航障碍；石板及木框为附属道具，无碰撞。

## Motion-lab brief

- GOAL：女巫和芒奇金人沿根物体前方向行走，停止后安静待机；石板在手边保持可读。
- OUTPUT：Unity 6.3 Humanoid；960×960 编辑模式预览 PNG、拼图和生成脚本，不进入播放模式。
- TIME：以 60 fps 为检查基准；Walk 2.333 s / 140 帧，Idle 15.333 s / 920 帧，循环；采样源片段时间 0、0.25、0.85、length−1/60 秒（0、15、51、N−1 帧）。运行时 Walk 是 0.75 倍速，不能把源片段时间当成真实移动时长。
- LOOK：既有绘本角色、奶白袍 #F7F1E6、金铃铛和蓝色服装；中性灰背景只为检查，不代表奥兹最终灯光。
- MOTION：保持实际平面位移驱动 Speed、0.1 s 阻尼；不叠加 root motion。手持石板在 LateUpdate 中按当前手掌位置计算，不把 bind pose 偏移当成最终握持姿态。
- SHOTS：固定三分之四视角；逐帧检查待机、走路和道具接触，无额外转场。
- CAMERA：FOV 35°，位置 (1.6,1.05,2.8)，看向 (0,0.68,0)；检查相机固定，游戏中仍由玩家自由观察。
- KEEP：既有模型、动作片段、碰撞和玩家镜头。
- BANNED：背向行走、石板斜切衣服、重复根运动、修改主场景来拍检查图。
- QA：临时 preview scene 克隆，AnimationMode 固定时间采样，烘焙姿态只用于截图，finally 关闭预览；0/N−1 同时保留，实际脚底滑动及走停过渡由用户试玩验收。

## 两轮画面修正

1. 初稿 `.00` 两位小数样张：女巫在相同共享片段下背向根物体前方，芒奇金人正常；骨骼数据也确认女巫髋部取样转向约 180°。`StoryFigureAnimation.cs` 对女巫 Visual 加 180° 朝向补偿，保留根物体给剧情代码转身。
2. 转向修正后，石板原来按 bind pose 挂接的偏移会被手腕带斜进衣服。`HandHeldSlate` 在骨骼更新后重新计算世界朝向和握持角位置；板仍挂在右手骨上，尺寸仍为 1:1。

最终样张使用三位小数，如 `WitchOfTheNorth_Idle_0.850.png`。`contact-sheet.png` 汇总最终样张；两位小数文件为首轮检查留档。粉笔字 ART-128 尚待交付，游戏文字继续走既有双语旁白。

## 可复现方法

在第一章已打开、编辑模式下运行 `RenderReview.cs`：

```powershell
$env:UNITY_PROJECT_PATH='D:\GameDev\YellowBrickRoad'
unity command script eval_file --file D:/GameDev/YellowBrickRoad/docs/reviews/npc-motion-20261027/RenderReview.cs --caller plugin --skill unity-cli
```

渲染契约在 Unity 中对应固定源片段时间与临时场景，无计时器、无随机；不是在游戏运行中抓帧。BakeMesh 已包含导入缩放，检查网格使用单位缩放，避免 Mixamo 的 0.01 再缩一次。RenderReview.cs 必须放在 Assets 外。

最终数据检查：四个 NPC 均有有效 Humanoid avatar、StoryFigure 控制器，root motion 关闭，Rigidbody 仍为 kinematic；Ch1 缺失脚本 0、饱和度 −50。重建和截图完成后未出现新增控制台错误/警告。编辑器启动时曾有道路导入缓存时间戳警告，未把历史日志当成本次动画错误。
