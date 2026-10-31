# 候选树和石头（2026-10-31）

用户原话（转自总指挥）：「Triple AI 生成一些 3D 树，所有的质感都有一种非常奇怪的 AI 感。那个古树……你以后可以先不放了……你要不再上网看一下有没有公开的 3D assets，你可以尝试替换一些，我看看哪个效果好，最后决定再用哪个。」

**还没换进游戏**，等用户选。古树已经撤掉（f969106），它的位置换成了高树和圆冠树。

## 怎么拍的

都在第三章同一片林间空地（-30, 8）拍：周围原来的树在内存里藏起来，场景不存盘，拍完重新打开。

- 每套 4 棵树，高度统一成 7.5 m、12 m、9.5 m、8 m，站位和朝向都一样；前面放 2 块石头，0.9 m 和 0.6 m。
- 同样两个机位：`*_wide` 是离树 11–17 m 的全景；`*_close` 走近到 5–6 m，但机位离树冠太近，参考价值不大，主要看全景。
- 光照、后期（含 FXAA）都和游戏里一样。

总图是 `comparison_sheet.jpg`，单张在本目录。

## 候选

| 套 | 来源 | 许可 | 单棵面数 | 石头 | LOD | 说明 |
|---|---|---|---|---|---|---|
| 现在：Tripo 树 | 我们自己做的（ART-188/196） | 自有 | 7,600 | 林下植物包的苔藓石头 68 面，平涂 | 有，交叉面片 | 用户嫌有 AI 感 |
| ① Quaternius Stylized Nature MegaKit（免费 Standard 版） | quaternius.itch.io/stylized-nature-megakit；已经下载在 `D:\GameDev\_dl\megakit` | CC0 1.0，不用署名 | 3,500–9,600 | Rock_Medium 240–340 面 | 没有，要自己做远景面片（我们已有工具） | 偏吉卜力的手绘叶片。叶子贴图是白色遮罩，要染色：包里自带的着色器在付费 Source 版里，免费版要自己染（图里是我们染的绿）。免费版有 68/116 个模型：普通树、松树、扭曲树、枯树各 5 种 |
| ② KayKit Forest Nature Pack（免费版） | kaylousberg.itch.io/kaykit-forest，6.1 MB，用户同意后下载到 `D:\GameDev\_dl\kaykit_forest` | CC0 1.0，署名可选 | 300–1,000 | 48–84 面，很多种 | 没有，面数低，可以不做 | 圆滚滚的低多边形，用一张渐变色贴图上色，很统一。和我们的手绘草、云对比显得"玩具感"强 |
| ③ Quaternius Textured LowPoly Trees | quaternius.itch.io/textured-lowpoly-trees（工程里已有，第一章牧场在用） | CC0 1.0 | 600–2,100 | （图里是 MegaKit 的沙漠色石头） | 没有 | 叶片是贴图面片，平、亮。远处叶片会闪（已开 mip 保留覆盖率） |
| ④ Poly Haven island_tree_02 / rock_moss_set_01 | polyhaven.com，用户同意后下载到 `D:\GameDev\_dl\polyhaven` | CC0 1.0 | 1,072,212 | 6.3 万面 | — | 写实对照，面数太高，不能进游戏。叶子材质导入后偏灰，跟原图不一样 |

## 石头（苔藓石头 ART-208 暂不送 Tripo）

现成的选择：MegaKit Rock_Medium（灰色，手绘感，240–340 面）、KayKit 的 Rock_1/2/3 系列（40 多种，48–84 面，平涂），Poly Haven rock_moss_set_01（写实）。

## 我的看法（给用户参考）

- 和我们的手绘草、云最搭的是 ① MegaKit：叶片是一簇簇的手绘形状，颜色可以调成和现在的森林一致，树种也多。要做的事：叶子染色（每种树 2–3 个绿）、做远景面片 LOD、根部按我们的规则贴地。
- ② KayKit 最省性能、最统一，但造型太卡通，和现在的画面差别最大。
- ③ 就是用户以前看到的那种"小树"风格，不推荐再加量。

拍图脚本：`D:\GameDev\_eval\ch3\tree_candidates.cs`、`candidates_job.ps1`（按 TEAM §6 第 11 条占锁；候选文件临时放在 `Assets/_Scratch/TreeCandidates`，拍完就删，不进仓库）。没有试玩。
