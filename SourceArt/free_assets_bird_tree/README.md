# 第一章鸟树的来源（2026-11-02）

用户在候选里选了 Tree_6（对比图见 `docs/reviews/ch1-birdtree-20261102/`）。

| 用在哪 | 文件 | 来源 | 许可 |
|---|---|---|---|
| 第一章鸟树，近景 | `Assets/_Project/Art/ThirdParty/Quaternius_TexturedTrees/Models/Tree_6.fbx` 及其树皮、树叶贴图 | Quaternius，Textured LowPoly Trees，quaternius.itch.io/textured-lowpoly-trees | CC0 1.0，不用署名（包内 `LICENSE_CC0.txt`） |
| 第一章鸟树，远景外壳 | `Assets/_Project/Art/Environment/Ch1/SM_BirdTreeFar.fbx`、`T_BirdTreeFar_Far1/2.png` | 我们用 `SourceArt/blender/build/bird_tree_far.py` 从 Tree_6 生成 | 同上，CC0 衍生 |

外壳的生成方式：用体素重建整棵树的封闭外壳，约 600 和 110 个三角面。树皮贴图从 Tree_6 烘焙；树叶用叶片不透明像素的平均绿色，因为叶片贴图的透明部分没有可烘焙的颜色。

重新生成：

    blender -b --factory-startup --python SourceArt/blender/build/bird_tree_far.py -- D:/GameDev/YellowBrickRoad
