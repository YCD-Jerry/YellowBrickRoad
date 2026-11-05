# 全量重建和苔石检查（2026-11-05 早）

第一到五章场景、地块 1 到 4、World、Main Menu，08:53 到 09:20。没进 Play。

| 场景 | 苔石（全部实心） | 离路边最近 | 离引导点最近 | 离互动点最近 |
|---|---|---|---|---|
| 地块 1 | 35 | 2.20 m | 26.77 m | 2.89 m |
| 地块 2 | 52 | 1.21 m | 3.97 m | 3.97 m |
| 地块 3 | 95 | 1.97 m | 4.80 m | 4.80 m |
| 地块 4 | 68 | 1.41 m | 0.86 m | 2.59 m |
| 第五章 | 99 | 0.47 m | 2.82 m | 3.13 m |

距离是石头包围盒的边到路边或点的水平距离。

- 地块路面上没有实心物体。第五章南路上只有原有的南墙，那块 0.47 m 的石头在墙后。
- `m_WaitScarecrow1` 离石头 0.86 m，是第四章稻草人等候的位置，第四章自己查过。
- 连通（每条路从头到尾）：地块 1 到 4 和第五章的走路 agent，地块 1、3 和第五章的托托，全部 PathComplete。地块 2、4 的托托由各章自查，这里没验（`rocks_and_roads.txt` 里的 “toto: an end is not on the mesh” 是我写错 agent 编号造成的，以 `toto_paths.txt` 为准）。第四章的路被峡谷分成三段，只验了每段内部。
- 第三章单独场景的路上有 `Boundary/Wall7`（z 48），走路 agent 走 168 m，路长 107 m。这堵墙上一版就有，地块 3 里没有这个问题（116 m）。不是苔石造成的，没有深查。

只查了路面、引导点、互动点和路的两端连通，没查路外的空地，也没有看石头的样子。

## 第四章开场图之后，World 再建一次（10:03）

World Scene Only，38 秒，预热列表 423 项，地块 md5 不变，这次运行 console 没有新错误，World.unity 是新写的。

- 地块 4（bdb62a58）：没有缺脚本和材质，导演引用 68 个没有断的，`N4_Intro`、`N4_End1`、`N4_End2` 都在。
- 第四章单独场景：**99 个物体丢了网格**，其中 96 个是峡谷崖壁、远地、远树（`SM_Ch4_Landscape.asset` 的子资源），另外 3 个是路（运行时生成，正常）。
- 原因：地块后建，把这个 `.asset` 删了重建，子资源 ID 全换，先建的场景引用就断了。第二章的 plaza 和 old road 用 `_Tile` 路径分开，第四章没有。

上文的连通结果在这次重建后依然有效：World Scene Only 不改地块。

## 其余空网格逐个核实（11:16）

上一节列的空网格，读代码加读场景文件的结论如下。没进 Play，没有看运行画面。

| 对象 | 场景 | 结论 | 依据 |
|---|---|---|---|
| `HouseScar` | 序章 | 运行时生成，正常 | `TornadoCutscene.Play` → `Prepare()` → `m_Scar.sharedMesh = ScarMesh()`（`TornadoCutscene.cs:74,126`） |
| `WingLeft/Right` ×6 | 第二章场景和地块 | 运行时生成，正常 | `CrowFlight.MakeWings`（Awake 和起飞时都调用）→ `Grid` 赋 `sharedMesh`（`CrowFlight.cs:68,83,115,220`） |
| `WingLeft/Right` ×2 | 第五章 | 运行时生成，正常 | `StorkFlight.MakeWings`，同上（`StorkFlight.cs:47,62,94,188`） |
| `Streams`、`Pool0`、`Pool1` | 第六章 | **真丢** | 见下 |

**第六章街心喷泉 `EC_Fountain_Street` 的水真丢了（6 处）。** 上一节说它“大概是运行时生成”，是错的。

- 丢了什么：`Furniture/EC_Fountain_Street/Water` 下的 `Streams`、`Pool0`、`Pool1` 三个网格，以及 `Crown`、`Mist`、`Splashes` 三个粒子的发射网格。
- 原因：`OzProps6.cs:1201,1208` 把名字不是 `EC_CourtyardFountain` 的喷泉都当 `EC2_FountainStreet`，客房的 `EC_PerfumeFountain`（`OzProps6.cs:1434`）也走这条路。它后建，`OzProps6Water.cs:88-90` 把街心喷泉刚写好的 `EC2_FountainStreet_Water.asset` 删了重建，街心喷泉的引用全断。现在这份资源只有香水喷泉在用。
- 影响：第六章不在 World 里（`WorldLayout` 只有 1 到 4 章），玩家走的就是这个单独场景。网格为空的部分画不出来；粒子发射网格为空时实际什么样没看过。
- 已告诉建模会话（N-81 喷泉是它做的）。没有改代码。

## 丢网格扫描进了重建脚本

`scan/no_mesh_scan.cs` 扫 13 个场景（主菜单、序章到第六章的单独场景、四个地块、World），查 MeshFilter、SkinnedMeshRenderer、MeshCollider、粒子发射网格、粒子网格。代码运行时才生成的单列（`RoadPath` 的路、乌鸦和鹳的翅膀、龙卷风的 `m_Scar`），其余都算丢失。这次加上粒子才查出喷泉的 3 处发射网格，原来的扫描只看 MeshFilter。

`scan/scan_step.sh` 退出码：0 没丢，2 有丢失，3 扫描本身没跑完（不会被当成干净）。`final_total.sh` 和 `world_once.sh` 都已调用；`scan/scan_lost.sh` 可单独跑，自己拿锁。这两个重建脚本只是加了这一步并过了语法检查，还没整个跑过。

这次结果（`scan/result-20261105-1116.txt`）：共丢 102 处，第四章单独场景 96、第六章 6，其余 11 个场景没有。96 和 6 正好对得上已知的两处，说明扫描确实查得出来。第四章的 `_Tile` 修复和第六章喷泉修完后都要再扫一次。

## 第四章修好后，World 再建一次（11:22）

第四章 27a91ac7：地块用自己的 `SM_Ch4_Landscape_Tile.asset`，场景仍用 `SM_Ch4_Landscape.asset`。这次 World Scene Only 39 秒，预热列表 423 项，地块 md5 不变，console 没有新错误。没进 Play。

- 引用：`Ch4_Tile` 有 81 处引用 `_Tile` 资源，引用场景那份 0 处；单独场景正好相反（97 和 0）。两边都没有缺脚本和材质，导演引用 68 个没有断的，`N4_Intro`、`N4_End1`、`N4_End2` 都在。
- 预热列表里两份第四章地形都是 0 处：列表只收第一个地块（第一章）的东西，修复前也是 0，属于设计如此。
- 扫描（`world_once.sh` 第一次实跑，`scan_step` 正常执行）：13 个场景丢失 0，结果在 `scan/result-20261105-1122.txt`。第四章菜单 `YBR/Check/Mesh References`：0 处断裂。
- 第六章也是 0，但这是建模会话还没提交的工作区状态：它在修喷泉（有了 `EC2_FountainPerfume_Water.asset`），喷泉的结论以它的提交为准。
- 两个检查互补：`Mesh References` 查指向已删除资源的引用，`fileID` 为 0 的空引用（上次第六章喷泉就是这种）它不算断；`no_mesh_scan` 两种都查，但要逐个打开场景。
- 连通：地块 4 被第四章重建过，上文地块 4 的连通结果是重建前的，这次没有重测。这次修复只换了地形网格的资源路径。其余地块 md5 没变，结果依然有效。

## 第六章喷泉已修（建模 e31ea235）

街心喷泉和香水喷泉各用各的水资源，建模重建第六章后用 `scan_lost.sh` 扫过，13 个场景丢失 0（它的报告）。我另外读了提交后的场景文件核对引用。没进 Play，水的画面没看过。
