# 森林统筹（第一到四章），2026-10-28 起，第三章会话

总指挥派的活（用户原话）：「从第一章到后面几章，所有的里头有很多树其实长得一模一样，而且被重复用了很多次了。我们不要这些树，这太多了……把整片森林里的所有树都进行一定程度的统筹，并不需要全部都换掉，但要让这个大森林变得郁郁葱葱一些。我甚至觉得你可以再多设计一两款树，专门用在这片繁茂的森林里头。」

## 1. 盘点（改之前，按各章场景文件里的预制体实例数，`D:/GameDev/_eval/forest_inventory.py`）

| 模型 | Ch1 | Ch2 | Ch3 | Ch4 | 合计 |
|---|---|---|---|---|---|
| `Tripo/SM_Tree_Birch.fbx` | 86 | 0 | 0 | 0 | 86 |
| `Tripo/SM_Tree_Fruit.fbx` | 38 | 0 | 0 | 0 | 38 |
| `Tripo/SM_Tree_Pine.fbx` | 83 | 0 | 0 | 0 | 83 |
| `Tripo/SM_Tree_Round.fbx` | 193 | 0 | 0 | 0 | 193 |
| `Quaternius_StylizedNature/CommonTree_1.fbx` | 0 | 2 | 20 | 0 | 22 |
| `Quaternius_StylizedNature/CommonTree_2.fbx` | 0 | 2 | 21 | 0 | 23 |
| `Quaternius_StylizedNature/CommonTree_3.fbx` | 0 | 4 | 21 | 0 | 25 |
| `Quaternius_StylizedNature/CommonTree_4.fbx` | 0 | 5 | 20 | 0 | 25 |
| `Quaternius_StylizedNature/CommonTree_5.fbx` | 0 | 9 | 14 | 0 | 23 |
| `Quaternius_TexturedTrees/Birch_1.fbx` | 0 | 5 | 10 | 5 | 20 |
| `Quaternius_TexturedTrees/Birch_10.fbx` | 0 | 9 | 8 | 7 | 24 |
| `Quaternius_TexturedTrees/Birch_2.fbx` | 0 | 2 | 11 | 10 | 23 |
| `Quaternius_TexturedTrees/Birch_3.fbx` | 0 | 2 | 7 | 4 | 13 |
| `Quaternius_TexturedTrees/Birch_4.fbx` | 0 | 5 | 6 | 7 | 18 |
| `Quaternius_TexturedTrees/Birch_5.fbx` | 0 | 3 | 13 | 8 | 24 |
| `Quaternius_TexturedTrees/Birch_6.fbx` | 0 | 3 | 10 | 5 | 18 |
| `Quaternius_TexturedTrees/Birch_7.fbx` | 0 | 4 | 6 | 6 | 16 |
| `Quaternius_TexturedTrees/Birch_8.fbx` | 0 | 8 | 5 | 4 | 17 |
| `Quaternius_TexturedTrees/Birch_9.fbx` | 0 | 2 | 6 | 7 | 15 |
| `Quaternius_TexturedTrees/Pine_1.fbx` | 0 | 23 | 24 | 34 | 81 |
| `Quaternius_TexturedTrees/Pine_2.fbx` | 0 | 12 | 24 | 23 | 59 |
| `Quaternius_TexturedTrees/Pine_3.fbx` | 0 | 24 | 19 | 26 | 69 |
| `Quaternius_TexturedTrees/Pine_4.fbx` | 0 | 21 | 27 | 40 | 88 |
| `Quaternius_TexturedTrees/Pine_5.fbx` | 0 | 16 | 15 | 39 | 70 |
| `Quaternius_TexturedTrees/Tree_1.fbx` | 0 | 24 | 20 | 31 | 75 |
| `Quaternius_TexturedTrees/Tree_10.fbx` | 0 | 20 | 19 | 25 | 64 |
| `Quaternius_TexturedTrees/Tree_2.fbx` | 0 | 20 | 13 | 31 | 64 |
| `Quaternius_TexturedTrees/Tree_3.fbx` | 0 | 29 | 18 | 33 | 80 |
| `Quaternius_TexturedTrees/Tree_4.fbx` | 0 | 23 | 27 | 26 | 76 |
| `Quaternius_TexturedTrees/Tree_5.fbx` | 0 | 22 | 28 | 27 | 77 |
| `Quaternius_TexturedTrees/Tree_6.fbx` | 0 | 26 | 20 | 23 | 69 |
| `Quaternius_TexturedTrees/Tree_7.fbx` | 0 | 23 | 20 | 37 | 80 |
| `Quaternius_TexturedTrees/Tree_8.fbx` | 0 | 29 | 16 | 27 | 72 |
| `Quaternius_TexturedTrees/Tree_9.fbx` | 0 | 29 | 21 | 22 | 72 |
| **合计** | 400 | 406 | 489 | 507 | 1802 |

- 第一章 400 棵全是 Tripo 的四种树（ART-188：圆冠、白桦、果树、松树），已经有 LOD（模型 → 交叉面片 → 剔除）。
- 第二、三、四章 1402 棵全是 Quaternius 的低模树（CC0）：25 个模型，同一个模型最多重复 88 次（Pine_4），十种 Tree_* 每种 64–80 次，没有 LOD，也没有色调变化（第三章只有约 20% 的树冠换了一种浅色）。
- 第三、四章的森林最密（489、507 棵），重复感最重的就是这两章。

## 2. 共享的"森林种植"规则（`Scripts/Editor/ForestPlanting.cs`，`Ch0GrayboxBuilder.Forest`）

- **混种**：按离路远近分区。林缘（路边）：圆冠 34%、白桦 32%、果树 20%、松树 14%；林内：圆冠 30%、松树 24%、林中高树（ART-196）18%、白桦 14%、古树（ART-195）8%、果树 6%。古树和高树的模型到了自动加入（路径 `Art/Environment/Forest/SM_Tree_Ancient.fbx`、`SM_Tree_Tall.fbx`），没到就按其余几种的比例分。离路 34 m 以外有 30% 是旧的 Quaternius 低模树当填充（远处看不出重复）。
- **每棵树**：高度是该种树标准高度的 0.8–1.3 倍，林缘再乘 0.85、林内乘 1.12（林缘矮、林内高）；随机朝向；树冠三种色调之一（原色、偏暖的金绿、偏冷的深绿），每种色调是一份材质，开 GPU instancing，不用 MaterialPropertyBlock（那样会打断 SRP Batcher）。
- **疏密**：一张慢变化的噪声图决定成丛和林间空地；各章自己的网格间距不变。
- **林下**：蕨类和阔叶植物（成小片，不实心）、灌木（实心）、小树苗（同几种 Tripo 树缩到 1.2–2.1 m，不实心）、石头（实心），树密的地方多。倒木：项目里还没有 CC0 倒木模型，先空着（见第 5 节）。
- **路**：黄砖路路面（半宽 1.4 m）外再留 0.5 m，任何树干、灌木、蕨类、石头都不进这一条；树冠可以在头顶上方伸过路。各章原来的"树干离路中线至少多少米"规则照旧保留。
- **通行**：各章自己的 bare 判断（空地、门口、互动点、伙伴路线）照旧生效；林下只有灌木和石头是实心的，它们也离路至少 0.5 m。
- **LOD**：Tripo 树照第一章（模型 → 交叉面片 → 剔除），小树苗和林下植物只有模型并在屏幕上很小时剔除，远处填充树在 2% 屏幕高度时剔除。

## 3. 每章的结果

### 第三章（2026-10-29，第三章会话，1781fae + 本提交）

前后对比 `Ch3_compare.png`（上排改前，下排改后；路上 1.3 m 眼高，三个机位：(1,-30) 朝北、(0,8) 朝北、(1,-10) 朝西看铁皮人的空地）。

- 改前 489 棵 Quaternius 低模树，林下只有少量灌木和花。
- 改后：Tripo 树 328 棵（圆冠 109、松树 106、白桦 76、果树 37），远处填充 60 棵旧树；林下蕨类 774、灌木和石头 239、小树苗 144。
- 清路检查（RoadClearance）：只挪了一丛灌木 0.59 m，没有删东西（改规则前挪了 3 件、删了 2 件，原因是路面半宽按 1.4 m 算窄了，现在按 1.6 m）。
- 剧情例外：两棵挡路的歪树、挡路盒子、甲虫（RoadClearance.Allow）。

## 4. 性能

`D:/GameDev/_eval/forest_cost.cs`：在上面三个机位，按每个 LODGroup 在 60° 视角、1080p 下的屏幕占比算出当前显示哪一级，累加三角面和渲染器（视野外的不算）。

| 第三章 | 三角面 | 渲染器 |
|---|---|---|
| 第一次（Tripo 树沿用第一章的 LOD：0.12 屏高才换面片，9 m 高的树 65 m 内都是整模） | 50–132 万 | 243–489 |
| 现在（0.3 屏高，约 25 m 外换交叉面片；小树苗几米外就换面片） | 30–40 万 | 236–484 |

- 每棵 Tripo 树整模 7,600 三角面，面片 12。场景里全部按整模算是 390 万（这个数没有意义，只说明 LOD 必须开）。
- 材质一共 18 份，全部开 GPU Instancing，同一网格、同一材质的树会合批，所以实际 draw call 比渲染器数少得多。确切的 draw call 要在 WebGPU 构建里用浏览器的 GPU 统计看，这一步留给大地图整体构建时一起测。

### 预算：任何视点视野内的森林不超过 100 万三角面（总指挥 2026-10-29）

扫描脚本 `forest_scan.cs`（本目录，在编辑器里用 `unity command script eval_file` 跑，只读）：对打开的章节场景，取共享森林（ForestPlanting）的每个 LODGroup，在森林范围内每 8 m 一个眼位（离地 1.3 m，树干里的点跳过），每个眼位 8 个朝向；按 60° 垂直视角、16:9 画幅算每组当前显示哪一级 LOD，累加视野内的三角面和渲染器，报最密的 3 个视点和中位数。

| 章 | 最密 1 | 最密 2 | 最密 3 | 中位数 | 场景 |
|---|---|---|---|---|---|
| 第一章 | 39.4 万（8,-162）朝南 | 39.2 万（0,-162）朝南 | 38.1 万（8,-186）朝北 | 11.1 万 | e56746c（带古树和高树，LOD0 仍是 0.3，是上限） |
| 第二章 | 49.4 万（48,48）朝西南 | 47.5 万（48,56）朝西南 | 47.2 万（8,40）朝东 | 16.0 万 | 31f65a2（带林下植物、古树和高树，LOD0 仍是 0.3，是上限） |
| 第三章 | 55.7 万（-23,-57）朝北 | 55.4 万（-7,-49）朝西北 | 55.3 万（-39,-49）朝东北 | 31.4 万 | 带林下植物、古树和高树，古树和高树的 LOD0 收到 0.4 |
| 第四章 | 84.6 万（-18,-61）朝北 | 83.6 万（-10,-61）朝北 | 82.9 万（-34,-45）朝东北 | 37.0 万 | d8a6a5b（带林下植物、古树和高树，LOD0 0.4；收之前 97.0 万） |

- 四章最密的视点都在 100 万以内（最高第四章 84.6 万）。第一章的林子没有林下植物覆盖到的密林，数字和以前几乎一样，全部是林子边上往林子深处看的角度，路上的视点低得多。
- 改前（第一版：Tripo 树沿用第一章的 LOD，屏占 0.12 才换面片）：第三章路上三个机位就有 50–132 万，超预算。改成屏占 0.3（约 25 m 外换交叉面片）、小树苗几米外就换面片之后降到上表。
- 各章报告里"满精度 300 多万三角面"是把所有树都按整模加起来，玩家任何时候都不会同时看到，不作为预算依据。
- 古树（ART-195）和高树（ART-196）2026-10-30 到了（bf06cfd），第三章重建后种了古树 29 棵、高树 54 棵，最密视点从 50.3 万升到 64.4 万。第四章重建后（462d876）最密视点 97.0 万，离上限只差 3%，扫描网格 8 m 之间还可能更高，所以把古树和高树的 LOD0 从 0.3 收到 0.4（约 30 m 外换面片），第三章随即降到 55.7 万。其他章重建后补扫。


### 闪烁和小树（2026-10-30，用户试玩反馈）

用户原话：「远方有那么几棵树，它们叶子是一直在闪烁的……宁可这些树逐渐淡入淡出」「为什么地图上有这么多小树？还闪烁着。」

改动（ForestPlanting）：
- 撤掉旧的 Quaternius 低模填充树（`Filler`），远处全部是 Tripo 树，靠它们自己的远景面片 LOD 填满。
- 撤掉林下的树苗：几米外就换成平的亮色交叉面片，正是截图里那些"亮黄绿色小树"。
- 撤掉林下植物包的苔藓石头 SM_UG_Rock_Moss（平涂灰色、一面绿）。Tripo 苔藓石头做好后放到 `Art/Environment/Forest/SM_Rock_Mossy.fbx`，各章重建时会自动种上（ART-208）。
- 所有树和林下植物的 LODGroup：`fadeMode = CrossFade`、`animateCrossFading = true`。两个 URP 资产本来就开着 LOD Cross Fade（抖动），我们用的是 URP Lit，自带 LOD_FADE_CROSSFADE。
- 远景面片贴图（6 种树的 `_Billboard`）开启 mip 保留覆盖率（`mipMapsPreserveCoverage`，阈值 0.5），缩小后叶子不再碎成闪点。MSAA 是关的，所以 alpha-to-coverage 起不了作用，没有改它。

自查（`flicker/flicker.cs` + `flicker.py`）：第三章路上 (1,-40) 朝北，站着拍 30 帧，再以每帧 0.12 m 往前走 30 帧。统计画面中央远处树的窗口里"亮度跳过 40 又跳回来"的像素（单纯移动是单向变化，闪烁会来回跳）：

| | 站立：每帧平均 | 行走：每帧平均 | 行走：单帧最多 |
|---|---|---|---|
| 改前 | 12 | 623 | 1,484 |
| 改后 | 13 | 378 | 545 |

剩下的点主要是中景果树走近时叶子在变化，见 `flicker/Ch3_after_walk_flicker.png`。注意：编辑器里连续渲染时，LOD 渐变的动画不一定会推进，所以这个测法验证的是"不再硬跳和碎点"，实际渐变的观感要靠试玩看。第三章最密视点 58.8 万（预算 100 万）。

第二轮（总指挥要求行走时再降一半）：在同一段行走上逐项排除（`flicker.cs` 第 6 个参数是模式）。叶片贴图都保留覆盖率以后：

| 模式 | 行走：每帧平均 | 说明 |
|---|---|---|
| 现状 | 377 | |
| 关阴影 | 697 | 不是阴影的问题 |
| 关后期 | 401 | 不是后期的问题 |
| 全部近景模型（不切 LOD） | 233 | LOD 切换约占 40%（编辑器里渐变不推进，按硬切算；运行时会更少） |
| MSAA 4× | 261 | |
| SMAA | 277 | |
| FXAA | 208 | −45%，画面几乎和不开一样清楚 |
| TAA | 90 | −76%，但明显发糊，走动会拖影 |

剩下约 60% 是叶片几何边缘的锯齿：工程里所有相机都没开抗锯齿。建议在共享相机（`Ch0GrayboxBuilder.BuildCameraRig`）开 FXAA，已请总指挥批准。
同时：14 张 alpha 裁剪的叶片贴图（Quaternius 两个包、林下植物）都开了 mip 保留覆盖率；`NatureArt.KeepCoverage` 让以后新建的叶片材质也自动带上。第一、五、六章的 NatureArt 树没有 LODGroup，不存在切换跳变，会闪只是因为叶片贴图，这次一并修了。

## 5. 还没做的

- ~~古树（ART-195）、林中高树（ART-196）~~：2026-10-30 已到（bf06cfd），各章重建即可种上。
- ~~倒木、真正的蕨类~~：2026-10-29 美术流水线找到 Quaternius CC0 的林下植物十件（`Art/Environment/Forest/Undergrowth/`，来源和许可见 `SourceArt/free_assets_forest_undergrowth/README.md`），已接进 `Forest.Understorey`：蕨类成丛、灌木、倒木（带苔藓的旁边有蘑菇）、带苔藓的树桩、蘑菇、带苔藓的石头。第三章重建：蕨 620、蘑菇 461、灌木 106、倒木 73、石头 53、树桩 48，清路 0 件，最密视点 50.3 万（原来 56.3 万，新林下植物比旧的轻）。
