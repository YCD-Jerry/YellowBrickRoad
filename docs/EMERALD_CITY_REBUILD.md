# 翡翠城重建（N-66，建模会话，2026-11-04 夜起）

用户：「翡翠城里头 90% 的建筑物全部都不及格，必须全部回炉重做。」「先从奥兹所居住的那个大宫殿」「穹顶有点小了，你可以弄一些高塔」。目标是主菜单图 ART-090 上那座城：占屏幕不大，但一眼看出有极高的高楼和高塔。可以学《魔法坏女巫》为什么华丽，不抄它的任何设计。

## 这次怎么建：不是 Tripo，是一套代码建筑库

`SourceArt/blender/build/ec_city/`，无头 Blender 跑（`blender -b --factory-startup --python ec_city.py -- ...`）：

| 文件 | 内容 |
|---|---|
| `ec_kit.py` | 网格构造器。墙面坐标系（u 沿墙、v 向上、w 出墙），同一套装饰既能用在平墙也能用在 24 边塔的每一面。真实开洞（有窗洞深度和退后的玻璃）、线脚沿轮廓扫掠、拱（尖拱 / 龙骨拱 / 圆拱）、Y 形窗花、宝石镶嵌、金色卷草、装饰带 |
| `ec_towers.py` | 塔：基座、一段段收分的长窗、圆窗短段、腰带、外挑回廊、带鳞瓦和金肋的尖顶；主塔 `grand_spire` |
| `ec_palace.py` | 宫殿 v2：象牙色石材；门廊（5 圈退进的大拱，门在最里面）；两翼；低矮柱廊把底座拉宽到 x ±46；圆厅上 40 m 大穹顶；八角小塔；门板；另有低矮楼群、圆顶亭、阶梯式高楼 |
| `ec_street.py` | 沿街房子（A/B/C 三种尺寸各 3 种样子）和两家店（橱窗里有真的货） |
| `ec_props.py` | 街口拱门、街灯、长椅、树盆、喷泉（广场和街上两座，模型里不含水，水归第五章） |
| `ec_city.py` | 零件表 `PARTS`、全城布局 `LAYOUT`（量自 ART-090）、预览渲染、导出 |
| `ec_blend.py` | 转 Blender 对象、预览材质、相机、渲染 |
| `ec_textures.py` | 自己生成 4 张贴图：鱼鳞瓦、菱格彩玻璃、带接缝的砌石（一块 2.4 × 1.2 m）、只有纹理没有接缝的抛光石 |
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

ART-090 里主塔顶到地面 790 px，定为约 165 m；横向同比例，城面约 270 m 宽。所以：

- 城墙从 x ±44 扩到 **x ±136**，北墙从 z 120 退到 **z 154**。她能走的地方一点没变（`KeepToStreet`），实心的地面、城墙也还是原来那一段，运行时 NavMesh 不会变慢。
- 主塔在 (18, 136)，偏离中轴一点，和图里一样不完全对称。
- 宫殿的房间（大厅、客房、走廊、觐见室）位置不变，新外壳包在外面。

## 从《魔法坏女巫》学到的（只学原理）

查到的资料（Hollywood Reporter、FilmAndFurniture、WNYC 对美术指导 Nathan Crowley 的采访）说：他的城取法 1893 年芝加哥世博会“白城”的大拱和立面，以及路易斯·沙利文、赖特的陶土装饰和面砖，风格上是 nouveau 和 deco；拱门分布全城，用来框出宏大画面；绿色里配蓝和青铜，免得整片绿让眼睛疲劳。我们用的是这些原理：

1. **装饰成带，衬在素面上**：一条密的装饰带（`frieze`）旁边留大片素石，这样才显得贵。满墙都花反而廉价。
2. **象牙色线脚 + 深绿墙 + 金**，不是一片绿。
3. **层层退进的大拱**框出门（`portal`），远看是一个拱，近看每圈都有东西。
4. 尺度分层：远看轮廓，隔街看窗列，走近看窗花、宝石和卷草。

没有抄它的任何建筑、机械或细节造型。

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
| 1 | 第四章尽头、路上远望 | 全城天际线、主塔、大穹顶 | `EC2_*` 塔和楼 | ART-090 | ✅ 第六章；第四章远景 🔲 |
| 2 | 走近城墙 | 城墙段、墙头、四角塔、沿墙的塔 | `EC_WallSegment`、`EC_WallTower` | ART-152、ART-150 | ✅ `EC2_WallPiece`、`EC2_WallTower`（`ec_wall.py`） |
| 3 | 城门 | 门框和门板 | `EC_CityGate_*` | ART-151、ART-235 | ⏸ 用户说改得不错；临时补丁等 ART-235 重做时去掉 |
| 4 | 城门外 | 门铃、守门人小屋 | `EC_GateBell`、`EC_GateRoom_Lodge` | ART-153 | 🔲 |
| 5 | 门房内 | 门房内景、桌子、眼镜箱、眼镜 | `EC_GateRoom`、`EC_SpectacleChest`、`EC_Spectacles` | ART-153、154、155 | 🔲 |
| 6 | 街口 | 拱门 | `EC_Archway` → `EC2_Arch` | ART-150 | ✅ |
| 7 | 街上 | 房子 A/B/C、糖果店、服装店 | `EC2_House*`、`EC2_Shop*` | ART-156、157、158 | ✅ |
| 8 | 街上 | 街灯、长椅、树盆 | `EC2_Lamp` 等 | ART-150 | ✅ |
| 9 | 街上 | 街上喷泉 | `EC2_FountainStreet` | ART-150 | ✅ 模型；水归第五章 |
| 10 | 街上 | 柠檬水车、爆米花车、帽子车、手推车 | `EC_LemonadeCart` 等 | ART-159 | 🔲 |
| 11 | 街面和广场 | 地面铺砌 | 广场 x ±22，z 52…72 | ART-150 | 🔲 |
| 12 | 广场 | 广场喷泉 | `EC2_FountainCourt` | ART-150 | ✅ 模型；水归第五章 |
| 13 | 广场尽头 | 宫殿外壳、门廊、门板 | `EC2_PalaceBody`、`EC2_PalacePortal` | ART-160、161 | ✅ |
| 14 | 进门 | 大厅内景、柱子、门垫、长凳 | `EC_PalaceHall`、`EC_Doormat` | ART-160 | 🔲 |
| 15 | 大厅西侧 | 客房、绿床、香水喷泉、衣柜 | `EC_GuestRoom` 等 | 第六章剧本 | 🔲 |
| 16 | 大厅北面 | 走廊、觐见室门 | `EC_PalaceGate`、`EC_ThroneWallBay` | ART-161、162 | 🔲 |
| 17 | 觐见室 | 墙板、穹顶内面、宝座、屏风 | `EC_ThroneRoom`、`EC_ThroneDome`、`EC_Throne`、`EC_Screen` | ART-162、163、164 | 🔲 |

之后：多萝西的房子和门（ART-231、232）、木筏（ART-233）、枯树和树桩（ART-234）。

## 自审记录

宫殿和喷泉的版本、问题和与参照图的对比，见 `docs/reviews/ec2-palace-20261105/`、`docs/reviews/ec2-fountain-20261105/`。
