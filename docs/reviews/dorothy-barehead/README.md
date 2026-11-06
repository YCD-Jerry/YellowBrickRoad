# 多萝西去掉遮阳帽（总指挥令 N-175，2026-11-06）

用户问「它1次只能戴一个帽子，对吧？」。遮阳帽是 Tripo 烤在 `SK_Dorothy` 和 `SK_DorothyStockings` 身体主块上的，帽子底下没有头发，所以要两版"去帽、补头发"的网格，再给金帽量一个贴头的挂点。

**状态：没交付。** 头发补到第 23 版，特写还不自然，按"三次不自然就停"的规矩停手，已报总指挥，等他定走哪条路。Assets 没动。

## 做了什么

| 版本 | 做法 | 结果 |
|---|---|---|
| g1 | 堪萨斯版多萝西的脸用相似变换 ICP 对到奥兹版的脸上（`kansas_to_oz.npy`），把头顶发壳搬过去 | 发壳贴合得好 |
| g2–g10 | 堪萨斯版发壳，加上奥兹版自己的卷发 | 卷发原来挂在帽檐上，去了帽子就悬空；太阳穴全是黑缝 |
| g11–g23 | 整套堪萨斯版发型（中分、侧辫、两侧卷发），奥兹版只留脸、眼、眉、耳和脑后的白布结马尾；太阳穴用堪萨斯版的皮肤补，补丁沉到她的脸下面 1 mm；头发和补丁按 Lab 均值和方差调成奥兹版的颜色；系带去掉 | 六个角度在游戏距离下约 85 分；特写不合格 |

`01_g23_vs_original.jpg`：上排是原版，中排是 g23，下排是特写。`00_g22_before_recolour.jpg` 是调色前。

特写的问题：

- **太阳穴和额头的接缝**是锯齿状的皮肤块。奥兹版遮阳帽下面根本没有太阳穴的皮肤，那里是帽子内衬画成的头发；补上的堪萨斯版皮肤和她的脸不在一个面上，接缝只能按整个三角面取舍。
- **领口正中有洞**：系带下面 Tripo 没做衣领。
- 辫子在布结处的断口看得出来。
- 原版她的右眉被刘海盖着，贴图里也没画；现在用的是堪萨斯版的眉毛，形状和左眉不完全一样。

## 已经做好的部分（不管头发从哪来都要用）

- `SourceArt/blender/build/figure_build.py` 新增 `DorothyBareHead`、`DorothyStockingsBareHead` 两个条目。它们和 `Dorothy`、`DorothyStockings` 走同一套流程（袜子版照样做 `slim_feet`），最后调 `figure_barehead.bare_head()`：按记下的面中心删掉帽子、系带和被遮住的头发，把头发作为第二个材质槽 `M_DorothyHairCap` 加进来，权重取自她头部离得最近的面（每个顶点最多四根骨头）。数据放在 `SourceArt/tripo/dorothy_barehead/`（`graft.npz`、`drop_centres.npy`）；数据没定下来之前不放，构建会跳过这两个条目。
- 用 g23 试跑过，`barehead_verify.py` 检查的结果：129 根骨头名字相同，静止矩阵最大差 0.0，她自己的 9970 个顶点权重最大差 0.0，头发 3386 个顶点最多 4 根骨头、主骨 3238 个是 Head、143 个是 Neck；3101 个要删的面按中心全部对上（误差 0.000 mm）。转头时头发跟着头走（`02_pipeline_rest_and_turned.jpg`）。
- Unity 里换上它：`skin.sharedMesh` 换成新网格，`skin.sharedMaterials = { 她身体原来的材质, M_DorothyHairCap }`。头发贴图是堪萨斯版图集调色后的副本，图集里没用到的地方填成灰色。

## 金帽挂点（按 g23 的头发量的，头发换了要重量）

`barehead_fit_cap.py`：在缩放、后仰角度和前后位置三个量上搜索，每一组都把帽子往下放到再低就有头发戳出帽壳为止，然后挑帽檐离头发最近的一组。结果（`03_golden_cap_fit.jpg`）：

- 缩放 0.64（原来的 1.0 是给遮阳帽帽檐后面用的，戴在光头上太大），后仰 6°。帽檐到头发的距离中位数 3.8 mm，90% 在 10.7 mm 以内，没有头发戳出来。帽檐前沿在眉毛上方约 6 cm，帽子坐在头发上。
- **角色模型空间**（她的根节点，+z 朝前）：localPosition (-0.0028, 1.3489, 0.0185)，localEulerAngles (-6, 0, 0)，localScale 0.64。
- **`mixamorig:Head` 骨骼局部**（由上一次量的那对数换算出来，误差约 2 mm，导入后在编辑器里核一下）：localPosition (1.3547, 9.651, 0.2902)，localEulerAngles (341.91, 257.91, 0)，localScale 42.669。

## 碰撞体

角色网格，不带碰撞体，和原来的多萝西一样。金帽不实心。

## 工具（`SourceArt/blender/build/dorothy_barehead/`）

`barehead_icp.py`（脸对脸 ICP）、`barehead_graft.py`（选面、补丁、导出数据和 UV 集）、`barehead_recolor.py`（调色）、`barehead_verify.py`（骨骼、权重检查和转头渲染）、`barehead_fit_cap.py`（金帽挂点）。用法写在各自的 docstring 里，g23 的参数：`tol 0.015 bun_z 0.03 nape_z 0.022`，环境变量 `BUN_X=0.05 BUN_Y=0.07 TIES_DROP=1`。
