# 奥兹草地的草叶图集（CC0，2026-10-30）

第二章要的草叶图集，接在共享的 GrassField / OzGrass 后面用（用户原话：「现在这个草地还是不是很好看，就是单纯的把一些草给它放上去了。你看看有没有建模质量更高的草地。」）。

**成品：** `T_OzGrassAtlas_CC0.png`，2048×2048，带透明通道，2×2 四格，每格 1024，底边是地面，草从底边长出来，和现在的 T_OzGrassAtlas 版式一样：

| 左上：密草 | 右上：带穗的高野草 |
|---|---|
| **左下：草里夹雏菊** | **右下：草里夹毛茛和紫色穗状花** |

叶片只有固有色，没有烘进光影：所有绿色往同一种叶绿靠，根部略深，梢部偏黄（源图根部本来就有一点枯黄）。透明处的颜色往外扩成叶绿（87, 124, 29），不是黑色。Unity 里也拷了一份：`Assets/_Project/Art/Environment/Ch1/T_OzGrassAtlas_CC0.png`，导入设置由第二章定。

**生成脚本：** `SourceArt/tools/grass_atlas_cc0.py`（`uv run --no-project --with pillow --with numpy python SourceArt/tools/grass_atlas_cc0.py`）

**接进游戏（第二章，e2b0052）：** 改完上面的脚本后再跑一次 `SourceArt/tools/grass_atlas_pack.py`。它把上下两排对调（Unity 的 v 朝上，GrassField 的排列和这里相反），把每格的草往上拉满（原来只占格子 60% 高，最多拉到 1.5 倍），写回游戏用的 `Assets/_Project/Art/Environment/Ch1/T_OzGrassAtlas.png`。雏菊格和野草穗格太白、满地白点，第二章把这两格出现的比例调低了。效果截图在 `docs/reviews/grass-20261029/after_cc0_*`。

## 来源和许可（全部 CC0 1.0，公有领域）

| 文件 | 用在 | 出处 | 作者 |
|---|---|---|---|
| source/grassbrushcc001.png | 密草、各格的草底 | OpenGameArt "Stylized Grass and Bush Textures"，https://opengameart.org/node/115167 | FabinhoSC |
| source/grassbrushcc002.png | 带穗的高野草（提亮了） | 同上 | FabinhoSC |
| source/grassbushcc005.png | 紫色穗状花（原本是红色，改成紫色） | OpenGameArt "Stylized Grass and Bush Textures"（第二组），https://opengameart.org/node/125486 | FabinhoSC |
| source/grassbushcc008.png | 密草 | 同上 | FabinhoSC |
| source/MegaKit_Flowers.png | 雏菊（桃色五瓣花改成白瓣黄心）、毛茛（黄色五瓣花） | Quaternius Stylized Nature MegaKit（免费 Standard 版），quaternius.com | Quaternius |

花茎是脚本画的细绿线。没有用到的备选：para 的 "grass blades alpha card texture (side view)"（CC0，1024×256，写实一些），https://opengameart.org/content/grass-blades-alpha-card-texture-side-view；rubberduck 的 "handpainted grass texture pack"（CC0，是地面平铺贴图，不是插片），https://opengameart.org/node/95875。
