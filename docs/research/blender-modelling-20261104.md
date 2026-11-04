# 用 Claude 驱动 Blender 做建筑：调研和结论（N-82，2026-11-04 夜，建模会话）

**查证程度：** GitHub 用公开接口搜索，克隆了 3 个仓库，读了相关 SKILL.md 和部分脚本。**X 没有查**：不登录看不到搜索结果（`docs/research/2026-11-04.md` 也记过这个情况），这里没有任何来自 X 的内容。《魔法坏女巫》的资料只读了采访文字，没有看电影或剧照，第三节里“资料说的”和“我推断的”分开写了。

## 结论

| 东西 | 决定 | 原因 |
|---|---|---|
| 自写建筑库 `SourceArt/blender/build/ec_city/` | **主力** | 见第一节。试过了，单塔 5 万面就有真实窗洞和线脚，全城一分钟内重新生成 |
| `EL4CTEO/blender-skills` 的 `blender-asset-qa`（MIT，703 星，2026-10-30 更新，针对 Blender 5.2） | **采用**，装进 `.claude/skills/`，每个部件过一遍 | 用数字查穿面、法线反转、悬空部件、退化面，这是我缺的。审过三个脚本：没有联网、没有子进程，只读写 Blender 数据和 PNG |
| 同库的 `blender-texturing`、`blender-hardsurface-modeling` | **只学做法**，不装 | 见第二节，三条做法写进了建筑库和着色器 |
| `ranjian0/building_tools`（MIT，1515 星） | 不用 | 交互式插件，做方盒子楼快，但它的门窗和拱是通用样式，出不了我们要的装饰。读了结构，没有可直接借的 |
| `arjun988/blender-skills`（MIT，1785 星） | 不用 | 94 篇通用清单，读了 hard-surface、procedural、LOD 三篇，都是常识，没有脚本 |
| `viettranx/3dviz-pro-max`（MIT） | 不用 | 主要面向 Three.js 网页场景 |
| `majidmanzarpour/blender-game-skills` | 已在用（`blender-image-to-3d`） | 上游还在更新，有空比较一下新版的 `validate.py` |
| Blender MCP（`ahujasid/mcp-for-blender`） | 不用作主流程 | 总指挥规定走无头命令行；一份实践记录也说大场景下 MCP 会卡住 Blender 主线程。用户开着的 Blender 不碰 |
| Geometry Nodes 建筑生成器（Durman/BuildingNodes 等） | 不用 | 星少、多年没更新；节点树难由代码维护，也难导出 LOD |

## 一、为什么自己写建筑库

搜到的 bpy 建筑脚本（`lsimic/ProceduralBuildingGenerator`、`bpy-city`、各种教程）大多是“方块 + 贴窗”，窗子贴在墙面上，近看就露馅。我们的要求是她走到墙根也好看，所以要：

- **真实开洞**：墙上真有洞，有窗洞深度，玻璃退后。阴影和 AO 由几何决定，不靠贴图骗。
- **墙面坐标系**：装饰写一次，平墙、24 边塔的每一面都能用。这就是总指挥要的“部件能复用到别的建筑”。
- **同一比例和材质**：8 种材质槽全城通用，换颜色只改一处。
- **LOD 重画而不是减面**：同一段代码按细节档重新生成，轮廓不变形，也不用修减面的破损。

## 二、从别人那里学到、已经采用的做法

来自 `EL4CTEO/blender-skills`（hardsurface、texturing、asset-qa）：

1. **先定工作流：mid-poly（真实倒角、平铺材质，不烘高模）**。适合近看的现代游戏资产。我们就是这条路，不走高低模烘焙。
2. **圆柱段数按屏幕大小定**：小件 6–8，中件 12–16，大件 24–32，主角 48 以上。建筑库的 `q` 档已按这个范围。
3. **永远不要整片一样的粗糙度**：“最便宜的真实感”。`OzCityStone` 用大理石纹理的明暗扰动光滑度。
4. **平铺纹理 + 顶点色混合**：大面积用平铺，顶点色压暗缝隙，分辨率不受限。我们把 AO 烘进顶点色；太阳阴影只到 50 m，这是远处的塔唯一的深度来源。
5. **每次建模后过数字检查，再看图**。不假设生成的网格是对的。
6. **面片不贴零距离**：装饰至少离墙 2–5 mm，否则会闪烁。

实践记录（lushbinary、Medium 上的 Blender MCP 指南）里只有两条有用：渲染给模型看才能闭环；告诉模型准确的 Blender 版本和 API，第一次成功率高很多。

## 三、《魔法坏女巫》的翡翠城为什么华丽

**采访里说的：**

- 美术指导 Nathan Crowley 说翡翠城是最难的一景，因为观众太熟悉，很难拿出新样子；工期 15 周，为全片最长（Hollywood Reporter、WNYC）。
- 取法 1893 年芝加哥世博会的“白城”，以及路易斯·沙利文、赖特的立面装饰和面砖，新古典和现代主义混合（FilmAndFurniture）。他自己提到 nouveau、deco。
- 大拱分布全城，用来框出宏大的画面（Hollywood Reporter）。
- 绿色占主导，但混入蓝和青铜，免得压垮眼睛（FilmAndFurniture）。
- 用尺度制造情绪：大厅要让人觉得被威压，王座厅要压倒人（FilmAndFurniture）。

**我的推断（没看片，不是采访原话）：** 垂直感、尖拱重复、绿金对比这几点采访没有明说。总指挥列的这几点在建筑上是成立的，我把它们当原理用：

| 原理 | 为什么有效 | 我们怎么用 |
|---|---|---|
| 垂直感 | 长竖线带着眼睛往上走，建筑显得比实际还高 | 塔身长窗、角柱连贯到顶，每段略收分 |
| 层次（退进） | 一层层退进，暗部有深浅，近看远看都有东西 | 宫殿门廊 5 圈退进的大拱 |
| 重复再打破 | 同一母题重复才成秩序，偶尔变化才不呆板 | 同一龙骨拱和尖拱贯穿全城；每座楼的屋顶和窗型有变化；主塔偏离中轴 |
| 装饰成带，衬在素面上 | 这是沙利文的办法：大片素面衬一条极密的装饰，才显得贵 | `frieze` 装饰带；窗间墙留素 |
| 颜色对比 | 全绿会“压垮眼睛”，珍贵感来自对比 | **宫殿改象牙色石材 + 翡翠玻璃 + 金**（也符合 ART-160）；全城翡翠和金之外，线脚是浅色 |
| 尺度差 | 人站在门前才知道门有多大 | 4 m 的门放在 26 m 的拱里；多萝西 1.45 m |
| 拱门框景 | 引导视线，每条路都有一张“画” | 街口大拱门框住尽头的宫殿 |

**不照抄**：不用它的三塔、任何具体立面、机械大头、列车和地面图案。仍是 1900 原著（绿色大理石、翡翠嵌缝），不用 1939 电影。

## 来源

- https://github.com/EL4CTEO/blender-skills （MIT）
- https://github.com/arjun988/blender-skills （MIT）
- https://github.com/ranjian0/building_tools （MIT）
- https://github.com/viettranx/3dviz-pro-max （MIT）
- https://github.com/ahujasid/mcp-for-blender （MIT）
- https://github.com/majidmanzarpour/blender-game-skills （MIT）
- https://github.com/lsimic/ProceduralBuildingGenerator （GPL-3.0，只看了简介）
- https://www.hollywoodreporter.com/movies/movie-features/inside-wicked-set-design-1236129258/ （只读到搜索摘要，正文被跳转挡住）
- https://filmandfurniture.com/?p=26190
- https://www.wnycstudios.org/podcasts/all-of-it/articles/wicked-production-designer-nathan-crowley
- https://www.motionpictures.org/2024/11/wicked-production-designer-nathan-crowley-on-how-he-built-munchkinland/
- https://80.lv/articles/the-workflow-behind-an-abandoned-bar-modular-environment/
- https://lushbinary.com/blog/claude-blender-mcp-connector-3d-modeling-guide/
