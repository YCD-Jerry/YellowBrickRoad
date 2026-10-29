# 门扇 × NavMesh 审计（2026-10-30，Sonnet 助手，只读）

起因：第五章发现门扇放在 Ignore Raycast 层时不进 NavMesh（各章 NavMeshSurface 都是 `layerMask = ~(1 << IgnoreRaycast)`，PhysicsColliders），伙伴和 NPC 会直接从门扇里穿过去。第六章在 bfa5b03 里给所有门扇加了 carve 的 NavMeshObstacle。本文把序章、第一到第五章、大地图的 builder 代码过了一遍。

范围：`Ch0GrayboxBuilder.cs`、`Ch1Builder.cs`…`Ch5Builder.cs`、`OzProps*.cs`、`SwingDoor.cs`、`WorldBuilder.cs`、对应 Director。第六章（`Ch6Builder`/`OzProps6`）已由 bfa5b03 处理，这次不再逐行核对。

## 结论先说

- **真正会开关的门只有三扇**：序章/第一章的房门（`HS_Door`）、序章的棚门（`PR_ShedDoor`）、序章的活板门。其余的“门”都是装饰（关着、不能开）或不是门（桥口挡板、接缝挡板）。
- `SwingDoor`（F 键开关的通用门）目前**只在第六章用**，序章到第五章没有任何 builder 引用它。第三章的小屋门是装饰板，关着，不能开（用户 2026-10-28 的“门不能开”，见 SwingDoor 注释，现在仍是这样，见下表 #6）。
- 已经出问题或有隐患的只有 #1（房门开着时的叶片）；#2 在现有剧情下没问题但留了坑；其余不需要改。

## 表

层：`Default` = 0（会被烘进 NavMesh）；`Ignore` = Ignore Raycast（2，不烘进 NavMesh）。行号为 2026-10-30 工作区的行。

| # | 门 | 生成位置 | 层 | 碰撞体 | 切 NavMesh 的 NavMeshObstacle | 谁会经过 | 状态 |
|---|---|---|---|---|---|---|---|
| 1 | 房门 `HS_Door`（Kansas 房子，序章开着，第一章先关后开，再关） | `Ch0GrayboxBuilder.cs:868-880`（`BuildHouse`，叶片碰撞体在子物体 `DoorLeafCollider`，876 行）；第一章再放一块 `DoorShut`：`Ch1Builder.cs:120-124` | 叶片碰撞体 `DoorLeafCollider`：**Ignore**；`DoorShut`：**Ignore** | 叶片：BoxCollider（随叶片转）；`DoorShut`：BoxCollider（1.2×2.2×0.12，关门时挡人） | `DoorShut` **有**（`carving = true`，`Ch1Builder.cs:122-124`），关门时挡 Toto；开门后整块 `SetActive(false)`（`Ch1Director.cs:134, 525`），关门再开（676）。**叶片本身没有**。 | 序章：Toto（Dog 代理，`Ch0GrayboxBuilder.cs:80`）；第一章：Toto。多萝西不是代理。大地图里第一章的房子：开着的叶片同样存在，没有伙伴会走到那里 | **需修（低）**：门开着时叶片（100° 贴墙外）在 Ignore 层、无 Obstacle，Toto 的 NavMesh 路径可以穿过叶片。叶片贴着外墙，门洞本身是开的，所以只有当 Toto 贴着叶片那一侧走才会穿。建议给 `DoorLeafCollider` 也加 carving 的 NavMeshObstacle，或者把叶片碰撞体放到 Default 层（那样会随烘焙一起进 NavMesh，但门转动后烘焙的洞留在旧位置，所以还是推荐前者，和 #6 的做法一致）。 |
| 2 | 棚门 `PR_ShedDoor`（序章 Henry 开门进牲口棚） | `Ch0GrayboxBuilder.cs:1264-1265`（`ApplyYardModels`，`Piece` 生成，只加 BoxCollider） | **Default**（没有设层） | BoxCollider（关着的位置，随门转） | **无** | 只有 Henry：`Ch0Director.cs:522-537` 里 `RotateLocal` 转门，`WalkTo(..., followNavMesh: false)`，不走 NavMesh | **不用修**：门关着时碰撞体在 Default 层，被烘进了 NavMesh（那一块是洞）；门开后洞还在，但没有代理要进棚里。留个提醒：以后如果有 NavMesh 代理要进棚，要给它加 carve 的 Obstacle 而不是靠烘焙。 |
| 3 | 活板门 `TrapdoorHole`/`TrapdoorLid`（Kansas 房子地窖） | `Ch0GrayboxBuilder.cs:724-738`（洞口 plug 在 727-731；盖子铰链 733-738）；飞行中的一个：`:141-144` | Plug：**Default**；盖子：无碰撞体 | Plug：BoxCollider（1×k_FloorTop×1，堵洞）；盖子：**无** | **无** | Dorothy、Toto：剧情脚本移动（不走 NavMesh） | **不用修**：用脚本搬人，不依赖 NavMesh。 |
| 4 | 飞行房子的“关着的门”`DoorShut`（序章飞行段） | `Ch0GrayboxBuilder.cs:148-150` | **Default**（`Box` 默认层） | BoxCollider | **无** | 无（飞行段在空中，不会开） | **不用修**：不会开，没有代理。 |
| 5 | 慕肯金房子的门 `Door`（第一章各家房子） | `Ch1Builder.cs:2043-2044` | Default | **无碰撞体**（`collider: false`），墙是 Cylinder 带碰撞体 | 无 | 无，不能开 | **不用修**：装饰。 |
| 6 | 伍德卡特小屋的门 `Door`（第三章） | `Ch3Builder.cs:877`（`BuildCottage`；Tripo 模型在时是模型自带的门） | 默认（`Slab` 没设层；墙在 `k_HouseLayer`） | 门板：有（`Slab` 默认带碰撞体）；整座小屋是墙体 | 无 | 无：关着，不能开，F 只拿油壶（`Ch3Director.cs:180-183`） | **不用修**：不会开。如果以后要让这扇门能开，必须同时加 `SwingDoor` 和 carving 的 NavMeshObstacle（照第六章的做法），第三章的伙伴（稻草人、Toto）会经过。 |
| 7 | 第二章农场门 `Gate`（路尽头关着的栅栏门） | `Ch2Builder.cs:793-794`（`BuildFarmGate`） | Default | BoxCollider（`Box` 默认） | 无 | 无：关着，不能开 | **不用修**：关着，进 NavMesh（是洞）。 |
| 8 | 第二章农舍的门 `Door`（4 座农舍） | `Ch2Builder.cs:1005` | Default | **无**（`collider: false`），整座农舍是 5×4.4×5 的 BoxCollider | 无 | 无，不能开 | **不用修**：装饰。 |
| 9 | 第四章桥口挡板 `Gate`（不是门，是过了树桥才打开的隐形墙） | `OzProps4.cs:180-182`（`BuildGulf`） | Default（`Slab` 默认） | BoxCollider（3.4 高），渲染器关闭 | 无 | 伙伴过桥时（`Ch4Director.cs:887-889` 关掉，`1033-1035` 再打开） | **请第四章核对**：它在 Default 层，会被烘进 NavMesh（那一块是洞），`SetActive(false)` 之后 NavMesh 里的洞还在。需要确认第四章过桥用的是不是 NavMeshLink/脚本移动，而不是靠烘焙出来的路。这次没有跑游戏，不下结论。 |
| 10 | 大地图接缝挡板 `Seam NN/Gate`（不是门） | `WorldBuilder.cs:337-342` | **Ignore**（`k_IgnoreRaycastLayer`） | BoxCollider（160×30×0.6） | 无，但接缝处有 `NavMeshLink`（Dog，宽 14，345-352 附近） | Toto 和伙伴过接缝 | **不用修**：用 NavMeshLink 过，挡板只拦玩家和视线外的章节。 |
| 11 | 大地图加载时的 `DoorShut`/`m_Door` 处理 | `WorldBuilder.cs:179-188` | — | — | — | — | **不用修**：把第一章房门转到开、`DoorShut` 关掉，只是为了在大地图里不挡路。 |
| 12 | 第五章 | `Ch5Builder.cs`、`OzProps5.cs` 里没有任何门/栅栏门；`OzProps5.cs` 无命中。 | — | — | — | — | **没有门**。 |

## 需要修的清单

1. **（低）#1 房门叶片**：`Ch0GrayboxBuilder.cs:876-880`，给 `DoorLeafCollider` 加一个 `NavMeshObstacle`（`Box`，`carving = true`，`carveOnlyStationary = true`，尺寸/中心对齐 `leafBox`）。这样叶片开着（100°）或关着都会被绕开。注意：第一章 `DoorShut` 已经管着“关门”那个状态，所以只有“开着的叶片”是缺口。**改之前要重建序章和第一章（`YBR/Build/Prologue (Ch0) Graybox`、`Chapter 1`）和大地图，需要 guard.ps1，用户不在播放时再做。**
2. **（请第四章核对，不确定）#9 桥口挡板**：确认过桥路径不依赖烘焙进 NavMesh 的洞。
3. **没有需要修的**：#2、#3、#4、#5、#6、#7、#8、#10、#11、#12。

## 未验证的东西

- 这是静态读代码，没有打开 Unity、没有读场景里实际的层和组件（`unity command script eval_file` 读场景可以复核，但我没跑）。
- `HS_Door` 模型本身有没有自带碰撞体，没有确认；表里写的是 builder 加的 `DoorLeafCollider`。
- 第六章没有逐行重审，只看了 bfa5b03 的提交说明和 diff 里的 `NavMeshObstacle`。
