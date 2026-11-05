# 第七章：黄色城堡、院子和厨房（建模，2026-11-06）

对应 `docs/chapters/ch7_assets.md` 建模清单第 1–4 项。依据：美术流水线通过的三张概念图（c98c9f58）——ART-286 外观（从东面看，布局照灰盒 02）、ART-287 厨房（照灰盒 05）、ART-288 俯视总览和院子、笼子、井三格局部（照灰盒 03）；尺寸照第七章灰盒（`docs/reviews/ch7-whole-20261105`，`Ch7Builder3.BuildCh7Castle`）。原著第十二章：Yellow Castle，明亮的黄石、黄色瓦顶，不是黑塔。第 5 项（漂亮的黄色房间）还没有概念图，没做。

源文件：`SourceArt/blender/build/ch7/ch7_castle.py`（城墙、塔、门、旗、院子）、`ch7_kitchen.py`（厨房和里面的东西），无头 Blender 跑，参数见文件头。导入：`Scripts/Editor/Ch7PropArt.cs`（菜单 `YBR/Setup/Chapter 7 Props`，和第七章其他道具同一个），文件放 `Assets/_Project/Art/Environment/Ch7/Castle/`。

## 每件是什么

| 件 | 物体 | 面数 | 说明 |
|---|---|---|---|
| `SM_CastleWalls` | `Walls`、`Towers`、`TowerRoofs`、`GateLeafN`、`GateLeafS`、`Banners` | 7.9 万、3.5 万、2.8 万、各 1362、1016 | 30×28 的院子四面城墙，墙高 7、厚 1，外面有斜勒脚、扶壁、托石、挑出的女儿墙和垛口；四角四座 4×4 的塔，塔身到 9 m，挑出的塔顶到 10.1，黄色釉瓦的四坡尖顶，金球金尖；东墙正中拱门 4 m 宽、拱脚 3 m，两扇橡木门（竖板、三道铁带和钉、门环，院子一面是横档和斜撑）；四面长黄旗，两面挂在门两边塔的东面 |
| `SM_CastleYard` | `Paving`、`Pillars`、`WoodPile` | 1.2 万、3200、992 | 石板铺地（厨房下面不铺），五根石柱（灰盒的位置，女巫看不见的掩护），厨房东边的柴堆带两柱一坡的小棚 |
| `SM_CastleKitchen` | `Shell`、`KitchenDoor`、`Embers` | 1.7 万、740、720 | 靠北墙的厨房：14.4×9.2，石墙，金黄色金属立缝屋顶，南墙一门两小窗（铁栅加小窗扇），屋檐下一道腰线，山墙顶斜压顶石；里面是石墙、地上大石板、木梁天花，西头大壁炉（石脸、过梁、熏黑的炉罩、吊锅的铁臂和挂钩），东头砌的灶（铁面、两个炉圈、烤箱门、灰坑、烟管），两根烟囱；炉膛里的炭火是 `Embers` |
| `SM_KitchenCupboard` | `Body`、`DoorL`、`DoorR` | 942、各 296 | 2 m 高的木橱柜，两扇门（铁合页、把手），里面上下四块隔板（金帽藏在里面），顶上两个陶罐一个铜罐；门朝东 |
| `SM_KitchenTable` | `Table`、`Things` | 572、546 | 2.2×0.95 厚木桌，桌上切面包板、陶罐、陶碗、一头搭着的布 |
| `SM_KitchenPot`、`SM_KitchenKettle` | `Pot` + `PotGrime`、`Kettle` + `KettleGrime` | 各 376 / 340 | 铜锅、铜壶；`…Grime` 是同形状大一点点的脏层，盖在干净的外面 |
| `SM_Broom` | `Broom` | 528 | 斜靠的扫帚，70 根草绑两道 |
| `SM_AshPiles` | `AshA`、`AshB`、`AshC` | 各 202 | 三堆地上的灰（大中小），每堆在自己的原点 |
| `SM_HearthLogs` | `HearthLogs` | 72 | 壁炉里交叉的三根烧黑的柴 |
| `SM_FirewoodBasket` | `FirewoodBasket` | 396 | 壁炉边一筐劈柴（添柴的活） |
| `SM_Pail` | `Pail` | 538 | 门口那只装水的木桶，铁箍、绳把（原著：总在厨房门口） |
| `SM_WaterButt` | `WaterButt` | 2194 | 水缸：比她腰高的木桶、三道铁箍、半盖的木板、舀子 |
| `SM_StrawPallet` | `StrawPallet` | 430 | 她睡的草垫：布袋装草，脚头叠一条灰毯，两头露草（原著第十二章） |
| `SM_Loaf` | `Loaf` | 300 | 一个面包（给狮子的和她留的，放两个） |

## 怎么放（给第七章）

城堡的东北上坐标 (e, n, u) 在 Unity 里是 **(e − 205, u, n)**，也就是三件大的都放在 **Unity (−205, 0, 0)，旋转 0**，和灰盒对齐，不用转。

| 件 | Unity 位置 | 换掉的灰盒 |
|---|---|---|
| `SM_CastleWalls`、`SM_CastleYard`、`SM_CastleKitchen` | (−205, 0, 0) | `YardFloor`、`WallNorth/South/West/EastN/EastS`、`Gate`、`GateTop`、四个 `Tower`、`Kitchen*` 五块墙和 `KitchenRoof`、`Hearth`、`Stove`、五个 `Pillar` |
| `SM_KitchenCupboard` | (−211.5, 0, 7) | `Cupboard` |
| `SM_KitchenTable` | (−205, 0, 10.6) | `Table` |
| `SM_KitchenPot` | (−200.3, **0.91**, 12.6) | `Pot`，`Grime/OnPot` 换成它的 `PotGrime` |
| `SM_KitchenKettle` | (−199.6, **0.91**, 12.6) | `Kettle`，`Grime/OnKettle` 换成 `KettleGrime` |
| `SM_Broom` | (−199, 0, 5.6) | `Broom`（灰盒在 6.2，模型斜靠南墙里面，往南挪了 0.6） |
| `SM_AshPiles` 的三堆 | 各自放到 `FloorAsh` 的点上，例如 A (−205.2, 0, 7)、B (−203.6, 0, 8.8)、C (−208.6, 0, 6.4)；要七堆就复制 | `FloorAsh/Ash` |
| `SM_HearthLogs` | (−210.6, 0, 12.45) | — |
| `SM_FirewoodBasket` | (−208.9, 0, 12.6) | — |
| `SM_Pail` | (−203.2, 0, 4.3) | `PailAtDoor`、`PailWater` |
| `SM_WaterButt` | (−209.6, 0, 5.9) | — |
| `SM_StrawPallet` | (−200.4, 0, 8.8) | `Bedroll` |
| `SM_Loaf` ×2 | (−205.5, 0.8, 10.6)、(−204.4, 0.8, 10.9) | `BreadForLion`、`LoafToKeep` |

- **火**：模型里的炉膛口在 n 12.0，炉膛后壁 12.9，柴和炭火在 (−210.6, ·, 12.45)。灰盒的 `Fire`（发光方块，在 11.9）现在会露在炉膛外面，请挪到 (−210.6, 0.05, 12.45) 或换成火焰效果；`HearthLight` 可以不动。`Embers` 自己发光（`C7_Ember`），火灭的时候可以关掉它。
- **三个活**：擦锅和壶 = 关掉 `PotGrime`、`KettleGrime`；扫地 = 关掉灰堆；添柴 = `SM_FirewoodBasket` 里拿、`SM_HearthLogs` 和火。
- **门**（原点都在合页上，模型是关着的，转本地 y 轴开）：
  - 厨房门 `KitchenDoor`：合页在 Unity (−205.87, 0.02, 5.16)，**负角**往屋里开，−85° 就是靠墙敞着。
  - 大门 `GateLeafN`：合页 (−189.58, 0.06, 1.96)，**正角**往院子里开；`GateLeafS`：合页 (−189.58, 0.06, −1.96)，**负角**。灰盒说大门一直关着，所以默认 0。门扇顶沿着拱、在拱下 3 cm；合页离墙内侧还有 0.4 m 在门洞里，所以门往里开大了，靠合页那段的顶会碰到拱顶。要开大门的话告诉我，把合页挪到墙内侧。
  - 橱柜 `DoorR`（北边那扇）负角开、`DoorL`（南边）正角开，90° 是全开。
- **井和笼子**：还是之前的 `SM_CastleWell`、`SM_LionCage`，位置不变（`k_Well`、`k_Cage`），院子的铺地在它们下面照铺。

## 碰撞（按 CLAUDE.md）

- 实心：城墙、塔、门扇（开关都实心，开着跟着转）、厨房的墙、壁炉和灶（属于 `Shell`）、厨房门（开关都实心）、石柱、柴堆和柴棚的柱子、橱柜（门开着也实心）、桌子、水缸、水桶、柴筐。
- 不实心：铺地（地面碰撞用灰盒的 `YardFloor`）、屋顶、旗子、炭火和炉膛里的柴、锅、壶、扫帚、灰堆、草垫（贴地的软东西，走上去不挡）、面包、桌上的东西。
- 模型本身不带碰撞体：灰盒的方块碰撞体可以留着、只关渲染；厨房墙的灰盒和模型墙一样位置，门洞也一样。NavMesh 照旧从物理碰撞体烘。

## 材质

所有槽都在 `YBR/OzCityStone` 上，读顶点里烘的 AO，`_Lift` 0.05，不带翡翠城的绿光。

- **石头**（`C7_Stone_A/B/C`、`C7_Mortar`、院子的 `C7_Flag_A/B/C` 和 `C7_Dust`、厨房地面 `C7_Floor_A/B`）：Poly Haven 的 Sandstone Cracks（CC0，记在 `SourceArt/free_assets_ch7_waste/README.md`），转成灰度 `T_C7_Sandstone.png`（线性均值约 0.75），**按世界米数平铺**（`_TileSize` 1.6），带法线图 `T_C7_Sandstone_Normal.png`（强度 0.6）。这些都不会动，所以可以按世界贴；每块石头本身的起伏、倒角和三种石色是模型里做的。
- 木头（门、梁、板、桶）用序章的 `T_WoodGrain`，布（旗、桌布、草垫、灰毯）用翡翠城的 `T_EC_Cloth_BaseColor`，都按模型的 UV（米）贴；颜色是 Blender 观感色除以贴图均值，平均起来一致。
- 塔顶 `C7_Tile` 黄釉（光滑 0.62），尖上的金 `C7_TileGold`（金属）；厨房屋顶 `C7_Roof` 金黄漆面金属。
- 和第七章已有道具重名的槽避开了：厨房的灰叫 `C7_Ashes`（道具里的 `C7_Ash` 是白蜡木），布叫 `C7_Linen`，草叫 `C7_OldStraw`，毯子 `C7_Blanket`。

## QA（blender-asset-qa，`qa_props` 的第七章版，导出后的 FBX）

31 个物体，27 个全过；剩下 4 个的警告逐一看过，接受：

- `Embers` 14 块、`Things`（桌上的东西）、`Towers` 4 片“悬空”：炭火是一块块躺在炉膛地上的（炉膛在 `Shell` 里）；桌上的罐子站在 `Table` 上；塔顶里面那块暗色的顶板在瓦顶下面，看不见。
- `Broom` 3 对共面：扫帚草在绑绳处挤在一起，每根 4 mm 粗，看不见。
- 这一轮修掉的：厨房山墙的石块沿坡截的时候，底在坡上面的那块会翻成蝴蝶结、从屋面顶出来（改成截到还有几厘米高的地方，加一道斜压顶石盖住截口）；院子的灰土平面整片铺到了厨房下面，穿过厨房地砖；屋面的封檐板转错了方向；南墙顶和屋面下沿之间一道缝，腰线又顶出屋面；塔顶四角两边的垛口和压顶各放了一次、两种石色叠在一起会闪；小石块退化成的薄片悬在墙前 1.75 cm（改成有厚度的薄石）；城墙勒脚上的斜坡收分悬着、两端敞口，又和石块的倒角几乎同角度（改成从倒角边起、贴墙的实心楔形）；灶的烤箱门和灰坑跟灶面石块同一平面（开了洞）；炉膛顶和过梁底、梁头和墙板、桌面横档和桌腿顶、橱柜背板和隔板、柴的端面和管子封口同面；斜撑和横档贴门板的一面重合；厨房门环、柜门把手、舀子、草垫两头的草离开了它们该贴着的东西；厨房门改成关着建模、合页为原点（原来做成开着，门板和墙面石块交叉）。
- 其他警告：UV 重叠（按米展，本来就是重叠平铺）；重复顶点（每块石头、每块板是独立的硬边件）；少量 n 边形在平面上；藏在背后的背靠背面。接受。

## 还没做的

- Unity 里导入和拍图：编辑器从 03:51 起卡住没响应，恢复后跑 `D:\GameDev\_eval\ch7castle_round.ps1`（拷文件、编译、导入、`ch7castle_shots.cs` 拍 12 张到 `unity/`）。
- 第 5 项漂亮的黄色房间：等概念图。
- 概念图 ART-289 v2 到了再对一遍。

## 图

Blender 渲染（`blender/`）：城堡东面正视（对照 ART-286）、东面、大门、塔、塔顶瓦、院子里看、院子俯看、从门口看院子、柴堆；厨房外面、屋顶、屋檐、西山墙、门口往里、里面、壁炉、灶、从里往门口看。
