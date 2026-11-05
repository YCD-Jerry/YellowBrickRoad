# 第七章荒原、高树和城堡用的免费素材

全部来自 Poly Haven（https://polyhaven.com ），许可 CC0，2026-11-06 下载。只下了模型和图片，没有运行任何下载来的东西。原始文件没有进仓库（共 108.4 MB，放在本机 `D:\GameDev\_wip\ch7props\dl\`），需要时按下表重新下载；`SourceArt/blender/build/ch7/ch7_waste.py` 和 `ch7_tree.py` 从它们生成进游戏的文件。

| Poly Haven 素材 | 用了什么 | 变成了什么 |
|---|---|---|
| namaqualand_boulder_03 | 2k FBX、diff jpg、nor_gl exr | `Art/Environment/Ch7/Waste/SM_WasteBoulder_A`、`T_Waste_A_*` |
| namaqualand_boulder_04 | 同上 | `SM_WasteBoulder_B`、`T_Waste_B_*` |
| namaqualand_boulder_05 | 同上 | `SM_WasteBoulder_C`、`T_Waste_C_*` |
| namaqualand_boulder_06 | 同上 | `SM_WasteBoulder_D`、`T_Waste_D_*` |
| namaqualand_boulder_02 | 同上 | `SM_WasteBoulder_E`、`T_Waste_E_*` |
| namaqualand_stones_01 | 同上（五块石头 a–e 的 LOD0） | `SM_WasteStone_A`…`E`、`T_Waste_Stones_*` |
| cliff_side | 2k diff、nor_gl jpg | 尖石（自己建的形状）的贴图 `T_Waste_Sharp_*` |
| bark_willow_02 | 2k diff、nor_gl jpg | 高树的树皮 `Art/Environment/Ch7/Tree/T_TallTree_Bark_*` |
| sandstone_cracks | 2k diff、nor_gl jpg（放在 `D:\GameDev\_wip\dl_sandstone\`） | 城堡的石头：`Art/Environment/Ch7/Castle/T_C7_Sandstone.png`（转灰度、缩到 1024、线性均值约 0.75，颜色由材质槽给）和 `T_C7_Sandstone_Normal.png`（缩到 1024） |

每块扫描石头都减了面（1.5–3.1 m 的大石头 8000–15000 面，小石头 900 面），EXR 法线转成 8 位 PNG，数值不变（各张均值都在 0.5、0.5、0.96–0.99 附近）。

尖石 `SM_SharpRock_*`、`SM_SharpField` 和高树 `SM_TallTree` 的形状都是脚本自己建的，只用了上面的贴图；高树的叶子图集 `T_TallTree_Leaf.png` 也是脚本画的。

城堡、院子和厨房的形状全是 `ch7_castle.py`、`ch7_kitchen.py` 自己建的；木头和布用的是项目里已有的 `T_WoodGrain`、`T_EC_Cloth_BaseColor`。
