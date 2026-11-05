# 翡翠城重建（N-66，建模会话，2026-11-04 夜起）

用户：「翡翠城里头 90% 的建筑物全部都不及格，必须全部回炉重做。」「先从奥兹所居住的那个大宫殿」「穹顶有点小了，你可以弄一些高塔」。目标是主菜单图 ART-090 上那座城：占屏幕不大，但一眼看出有极高的高楼和高塔。可以学《魔法坏女巫》为什么华丽，不抄它的任何设计。

## 这次怎么建：不是 Tripo，是一套代码建筑库

`SourceArt/blender/build/ec_city/`，无头 Blender 跑（`blender -b --factory-startup --python ec_city.py -- ...`）：

| 文件 | 内容 |
|---|---|
| `ec_kit.py` | 网格构造器。墙面坐标系（u 沿墙、v 向上、w 出墙），同一套装饰既能用在平墙也能用在 24 边塔的每一面。真实开洞（有窗洞深度和退后的玻璃）、线脚沿轮廓扫掠、拱（尖拱 / 龙骨拱 / 圆拱）、Y 形窗花、宝石镶嵌、金色卷草、装饰带 |
| `ec_towers.py` | 塔：基座、一段段收分的长窗、圆窗短段、腰带、外挑回廊、带鳞瓦和金肋的尖顶；主塔 `grand_spire` |
| `ec_palace.py` | 宫殿 v3：象牙色石材；门廊（5 圈退进的抛物线拱，顶高 20 m，没有方框，背后是扇形铅条彩玻璃）；两翼；低矮柱廊把底座拉宽到 x ±46；圆厅上 50 m 大穹顶，绿玻璃加金肋，全城唯一的真穹顶；三档八角小塔戴水晶冠；门板；另有低矮楼群、低矮的玻璃圆顶亭、阶梯式高楼 |
| `ec_crystal.py` | 高塔：不规则的水晶簇，面不等宽、顶部斜切、略向外倾，金线走边。一共三档，主塔 1 座，中簇 3 座，小单晶 11 座 |
| `ec_street.py` | 沿街房子（A/B/C 三种尺寸各 3 种样子）和两家店（橱窗里有真的货） |
| `ec_props.py` | 街口拱门、街灯、长椅、树盆、喷泉（广场和街上两座，模型里不含水，水归第五章） |
| `ec_city.py` | 零件表 `PARTS`、全城布局 `LAYOUT`（量自 ART-090）、预览渲染、导出 |
| `ec_blend.py` | 转 Blender 对象、预览材质、相机、渲染 |
| `ec_textures.py` | 自己生成 5 张贴图：鱼鳞瓦、菱格彩玻璃、带接缝的砌石（一块 2.4 × 1.2 m）、只有纹理没有接缝的抛光石、金铅条马赛克玻璃 |
| `ec_qa.py` | 查会闪烁的同平面重叠面，按材质对列出（`-- <零件或 all> [q]`）。通用检查用 `.claude/skills/blender-asset-qa` |

常用命令：

```bash
# 预览（--view art090 / gate / street / square / portal / top）
blender -b --factory-startup --python ec_city.py -- --render out.png --view street --sky 0.55
# 宫殿自审图、喷泉自审图
blender -b --factory-startup --python ec_city.py -- --palace docs/reviews/ec2-palace-20261105
blender -b --factory-startup --python ec_city.py -- --fountain docs/reviews/ec2-fountain-20261105
# 导出全部零件到一个文件夹（FBX 带 LOD、顶点里烘了 AO、EC2_Layout.json）；只导几个加 --only A,B
blender -b --factory-startup --python ec_city.py -- --export D:/GameDev/_wip/ec2/City
```

**LOD 不是减面出来的**：同一段代码用不同细节档 `q` 再画一遍（2 近景、1 隔街、0 天际线），所以轮廓不会变形。`LEVELS` 表决定每个零件导出哪几档。

**只改代码，不手改网格**：想改一座塔就改 `LAYOUT` 或 `PARTS` 的参数，重新导出，再跑 `D:\GameDev\_eval\ec2_round.ps1`（副本 `docs/claude-setup/eval/`）。

## 从主菜单图量出来的城

ART-090 里主塔顶到地面 790 px，当时定为约 165 m；横向同比例，城面约 270 m 宽。v3 把主塔压到 119 m，把穹顶尖定在 89 m，好让穹顶在走近时当主角（数字见 `docs/reviews/ec2-city-20261105/`）。所以：

- 城墙从 x ±44 扩到 **x ±136**，北墙从 z 120 退到 **z 154**。她能走的地方一点没变（`KeepToStreet`），实心的地面、城墙也还是原来那一段，运行时 NavMesh 不会变慢。
- 主塔在 (62, 124)，偏离中轴，和图里一样不完全对称。中轴后面 x ±34 不放高塔，把天空留给穹顶。
- 宫殿的房间（大厅、客房、走廊、觐见室）位置不变，新外壳包在外面。

## 从《魔法坏女巫》学到的（只学原理）

查到的资料（Hollywood Reporter、FilmAndFurniture、WNYC 对美术指导 Nathan Crowley 的采访）说：他的城取法 1893 年芝加哥世博会“白城”的大拱和立面，以及路易斯·沙利文、赖特的陶土装饰和面砖，风格上是 nouveau 和 deco；拱门分布全城，用来框出宏大画面；绿色里配蓝和青铜，免得整片绿让眼睛疲劳。我们用的是这些原理：

1. **装饰成带，衬在素面上**：一条密的装饰带（`frieze`）旁边留大片素石，这样才显得贵。满墙都花反而廉价。
2. **象牙色线脚 + 深绿墙 + 金**，不是一片绿。
3. **层层退进的大拱**框出门（`portal`），远看是一个拱，近看每圈都有东西。
4. 尺度分层：远看轮廓，隔街看窗列，走近看窗花、宝石和卷草。

没有抄它的任何建筑、机械或细节造型。

## 查反面（2026-11-05 夜，踩过的坑）

Blender 渲染两面，Unity 只画正面。面的绕向反了，所有 Blender 预览里都看不出来，进游戏就是一个洞：街口拱门的拱腹就这样透了一天的天。所以：

- 每次改完零件，跑 `blender -b --factory-startup --python ec_winding.py -- <零件|all>`。它从每个面沿法线看，碰到的第一个东西如果是别的面的背面，并且从外面真能看到这个面的背面，就列出来。
- 宫殿外壳、城墙、塔这些是空心的，从里面看到的算误报；看列出的位置判断。
- **第一次看的一定要看 Unity 截图，不只看 Blender。** 另外转身回头也要看（`x_street_back`、`y_arch_under`）。

另一个坑：`RoadClearance` 会把压到路上的东西挪开。城门就是横在路尽头的，新门框被挪了 0.38 m，和门板错位；已用 `RoadClearance.Allow` 豁免。重建日志里的 `road clear: moved` 要看一眼。

## 室内的光（2026-11-05 夜）

旧盒子留作碰撞时，渲染器不能直接关：关了就不投影，太阳光穿透屋顶照进屋里。要设 `ShadowCastingMode.ShadowsOnly`。大厅的穹顶比旧天花板高，外面另加了一圈只投影的 `HallShade`。

## 碰撞

| 东西 | 碰撞 |
|---|---|
| 门廊退进的拱墙、门廊两座塔、两翼正面 | 实心（盒子、胶囊，`BuildCity2Palace`） |
| 门板 | 实心，切 NavMesh（`City2PalaceLeaves`，和城门一样） |
| 喷泉的石座和石柱 | 实心，胶囊，和石座一样粗；水不实心 |
| 沿街房子、店 | 实心，一个盒子 |
| 远处全部塔楼、高楼 | 不实心：她到不了 |
| 宫殿房间 | 不变 |

## 接线

- `Assets/_Project/Scripts/Editor/OzProps6City.cs`：摆放、材质、LOD 切换点、门板、远处地面。`OzProps6.cs` 只加了几处钩子，旧的 Tripo 路径都留着（`City2Ready` 为假时照旧）。
- `Assets/_Project/Art/Shaders/OzCityStone.shader`：全城一个着色器，读顶点里的 AO。太阳阴影只到 50 m（`PC_RPAsset`），远处的塔只能靠它有深度。
- 宫殿外壳的名字故意还叫 `SM_EC_PalaceFacade_Frame`：`Ch6Director.PalaceShellFromInside` 在镜头进屋时按这个名字隐藏它。门廊单独一个物体，不隐藏，因为开门时从屋里看得到。

## 还没做（按顺序）

城门暂不动（用户说城门改得不错）。喷泉的水（第五章）、广场铺地、大厅内景、客房家具、货摊和手推车、第四章远景换成新城。

## 全城清单：按玩家看到的先后（建模会话，一次做一件）

状态：✅ 已做，只过了 Blender 自审（游戏内待看）；🔲 没做；⏸ 暂不动。人物一律归 Tripo，不在这张表里。

| # | 玩家在哪看到 | 东西 | 路径 / 名字 | 参照 | 状态 |
|---|---|---|---|---|---|
| 1 | 第四章尽头、路上远望 | 全城天际线、主塔、大穹顶 | `EC2_*` 水晶和楼 | ART-090 | ✅ 第六章已进游戏；第四章远景模型 `SM_EC2_FarCity` ✅ 等第四章接入 水晶切面、楼层、窗、塔顶的星（`EC2_Stars.json`、`YBR/OzStar`）✅ |
| 2 | 走近城墙 | 城墙段、墙头、四角塔、沿墙的塔 | `EC_WallSegment`、`EC_WallTower` | ART-152、ART-150 | ✅ `EC2_WallPiece`、`EC2_WallTower`（`ec_wall.py`） |
| 3 | 城门 | 门框、门板、门铃、门后屏墙、两座塔 | `EC2_GateFrame`、`EC2_GateLeafW/E`、`EC2_GateBell`（`ec_gate.py`） | ART-151 | ✅ 代码建模，造型照 ART-151；门洞、门轴、门板厚度都没变。旧 Tripo 门和它的临时补丁留作回退（`City2GateIn` 为假时照旧） |
| 4 | 城门外 | 守门人小屋 | `EC2_Lodge` | ART-153 | ✅ 一个盒子，紧贴城墙；挪到 x -14.6 给塔让位 |
| 5 | 门房内 | 门房内外、桌子、通街的门 | `EC2_GateRoom`、`EC2_RoomLeafW/E` | ART-153 | ✅ 尖拱交叉穹顶、三扇彩玻璃长窗、满墙祖母绿（原著第十章）、吊灯、桌子。旧盒子留作碰撞，新增 8 根壁柱碰撞。眼镜箱和眼镜还是 Tripo |
| 6 | 街口 | 拱门 | `EC_Archway` → `EC2_Arch` | ART-150 | ✅ |
| 7 | 街上 | 房子 A/B/C、糖果店、服装店 | `EC2_House*`、`EC2_Shop*` | ART-156、157、158 | ✅ |
| 8 | 街上 | 街灯、长椅、树盆 | `EC2_Lamp` 等 | ART-150 | ✅ |
| 9 | 街上 | 街上喷泉 | `EC2_FountainStreet` | ART-150 | ✅ 模型；水归第五章 |
| 10 | 街上 | 柠檬水车、爆米花车、帽子车、手推车 | `EC2_LemonadeCart` 等（`ec_carts.py`） | ART-159 | ✅ 同样的实心盒子 |
| 11 | 街面和广场 | 地面铺砌 | 广场 x ±22，z 52…72 | ART-150 | ✅ 大块铺石，接缝里嵌成排的祖母绿（原著第十一章）；广场中心图案还没做 地面图案 `EC2_Pave`（`ec_pave.py`）：绿底金边长条、路缘、喷泉光芒轮、广场边框 ✅ |
| 12 | 广场 | 广场喷泉 | `EC2_FountainCourt` | ART-150 | ✅ 模型；水归第五章 |
| 13 | 广场尽头 | 宫殿外壳、门廊、门板 | `EC2_PalaceBody`、`EC2_PalacePortal` | ART-160、161 | ✅ |
| 14 | 进门 | 大厅内景、柱子、地毯、长凳、吊灯 | `EC2_Hall`（`ec_hall.py`） | 原著第十一章 | ✅ 门垫 `EC2_Doormat` 也换了 |
| 15 | 大厅西侧 | 客房、绿床、窗台的花、一排绿书、衣柜和绿裙子 | `EC2_GuestRoom` | 原著第十一章 | ✅ 喷泉用原来的 |
| 16 | 大厅北面 | 走廊、觐见室的门、门板 | `EC2_Corridor`、`EC2_ThroneDoor`、`EC2_ThroneLeafW/E`（`ec_door.py`） | ART-161、162 | ✅ 走廊宽 4 m，和两头的门一样 |
| 17 | 觐见室 | 墙、穹顶、地面、宝座、屏风 | `EC2_ThroneRoom`、`EC2_Throne`（`ec_throne.py`）、`EC2_Screen`（`ec_door.py`） | 原著第十一章、ART-162、163、164 | ✅ |
| 18 | 门房内 | 眼镜箱和一堆眼镜、发给每个人的眼镜 | `EC2_SpectacleChest`、`EC2_Spectacles`（`ec_door.py`） | ART-154、155 | ✅ |

之后：多萝西的房子和门（ART-231、232）、木筏（ART-233）、枯树和树桩（ART-234）。

## 为什么不再用圆塔和蛋形顶（总指挥审 v2，2026-11-05）

v2 的蛋形顶、一圈同样的细高塔，加上方框里的尖拱门廊，合起来读作清真寺，这不是奥兹，也有文化误读的风险。v3 的规矩，以后加建筑也照这个来：全城只有一个真穹顶；高塔是水晶，不是圆柱加帽子；不用方框里的尖拱，也不用带尖的龙骨拱（代码里的 `"keel"` 现在画抛物线拱）；大中小要拉开，重复要少。

## 在 Unity 里做材质要记住的

- `OzProps6City.Stone()` 的色值是线性值，用 `tint.gamma` 转成 sRGB，否则深色全黑。
- 纯金属在这个天空下发黑，金色金属度用 0.55，加一点自发光。
- 玻璃和宝石用 `_FogAmount` 少受雾，第六章的雾在 190 m 外就洗掉一半。
- 截图看到整片青色，是着色器还在异步编译，不是坏了。`ec2_shots.cs` 已关掉异步。
- 跑一轮：`D:\GameDev\_eval\ec2_round.ps1`（`-NoBuild` 只拍照，`-Shots <cs>` 换脚本）。它会把 `D:\GameDev\_wip\ec2\City` 同步进 `Assets`，kit 不再生成的零件会被删掉。

## 自审记录

宫殿 v1、v2：`docs/reviews/ec2-palace-20261105/`（v2 已被否决）。宫殿 v3 的走近图：`docs/reviews/ec2-palace3-20261105/`。喷泉：`docs/reviews/ec2-fountain-20261105/`。城墙：`docs/reviews/ec2-wall-20261105/`。**游戏内对照：`docs/reviews/ec2-city-20261105/`。**
