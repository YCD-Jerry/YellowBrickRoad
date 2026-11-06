# 多萝西去掉遮阳帽（总指挥令 N-175，2026-11-06）

用户问「它1次只能戴一个帽子，对吧？」。遮阳帽是 Tripo 烤在 `SK_Dorothy` 和 `SK_DorothyStockings` 身体主块上的，帽子下面没有头发，所以要两版"去帽、补头发"的网格，再给金帽量一个贴头的挂点。

**状态（2026-11-06 晚）：方案 A 取消。** 用户要整个重做多萝西：让 ChatGPT 保留原来的脸、换上奥兹装，出新四视图，再上 Tripo。总指挥建议新版头上什么都不戴，遮阳帽和金帽都做成单独的道具挂在头上。临时去帽网格留在游戏里，新模型到了一起换掉。ART-313、314 已撤单。

**新多萝西进 Blender 时要守住的（这样第七、八章的换帽代码和挂点只需重量一次）：**

- 骨骼：Tripo 的 Mixamo 人形绑定，骨名 `mixamorig:*` 和现在一样；裙子链由 `figure_build` 照旧加（`skirt_weights(..., chains=True)`）。
- 比例：`figure_build` 的高度是**连帽子在内的总高**。现在的 1.45 m 量到遮阳帽顶，她的头骨在 1.203 m，发顶约 1.415 m。新版不戴帽子，如果还填 1.45，人会放大约 2.5%。应该按头骨落在 1.203 m（或发顶约 1.415 m）来定高度，再用 `barehead_verify.py` 那种比对确认骨骼位置。
- 挂点：遮阳帽和金帽都按道具重量，用 `barehead_fit_cap.py`（搜缩放、后仰和高度，帽檐落在头发上、不让头发戳出来），再在 Unity 里用 `barehead_check.cs` 的算法换算到 `mixamorig:Head`（`BoneMount` 之后设局部位置和旋转，再乘缩放）。
- 遮阳帽道具可以直接从现在的模型上切下来：`bonnet_cut.py` 已经按颜色找到 974 个帽面，补上厚度和内衬就是一顶单独的帽子，样子和现在一样，不用花 Tripo 积分。

以下是临时版的记录。总指挥原定"先 C 后 A"：

- **C（现在）：** g28（同 g23 的做法，保留系带，去掉悬空的卷发尾巴）作为临时版，放在正式路径上，让第七、八章先接上换网格的代码。
- **A（之后）：** GPT 画发片和领口补片（ART-313、314），美术流水线审，然后在第二个账号上用 Tripo H3.1 生成；建模贴到她头上、刷权重、导出，在**同一路径**替换临时版。目标 99 分。

## 交付的文件（`Assets/_Project/Art/Characters/Dorothy/`）

| 文件 | 说明 |
|---|---|
| `SK_DorothyBareHead.fbx` | `SK_Dorothy` 去帽。导入设置照 `SK_DorothyStockings`（Humanoid，globalScale 1） |
| `SK_DorothyStockingsBareHead.fbx` | `SK_DorothyStockings` 去帽 |
| `Materials/M_DorothyHairCap.mat` | 头发材质：`M_DorothyKansas` 的副本（URP Lit，双面），贴图换成下面这张 |
| `Textures/T_DorothyHairCap_BaseColor.jpg` | 堪萨斯版图集调色后的副本：皮肤调到奥兹版，头发调了 0.6（偏 GPT 的栗色，比全调更深）；图集里没用到的地方填灰 |

Unity 里核对过（`docs/claude-setup/eval/barehead_check.cs`）：两个网格各 129 根骨头，名字和顺序与原版完全相同，绑定姿势最大差 0；29671 个顶点，24521 个三角面，2 个子网格。

**怎么换：** `skin.sharedMesh = 去帽网格`，`skin.sharedMaterials = { 她身体原来那个材质, M_DorothyHairCap }`。子网格 0 是身体，子网格 1 是头发。

## 金帽挂点

在 Blender 里搜了缩放、后仰角度和前后位置三个量（`barehead_fit_cap.py`）：每一组都把帽子往下放，直到再低就有头发戳出帽壳；然后挑帽檐离头发最近的一组。结果：缩放 0.64，后仰 6°。帽檐到头发的距离中位数 3.8 mm，90% 在 10.7 mm 以内，没有头发戳出来；帽檐前沿在眉毛上方约 6 cm，帽子坐在头发上（`03_golden_cap_fit.jpg`）。原来的缩放 1.0 是为了戴在遮阳帽帽檐后面，戴在光头上太大。

数值在 Unity 里由模型空间换算到骨骼，是准确值：用同样的算法验算上一次的挂点，得到 (4.4053, 8.3434, 0.9320)，和当时量的一致。照 `Ch7Model` 的做法，帽子 prefab 在挂点下保持单位变换。

| | localPosition | localEulerAngles | localScale |
|---|---|---|---|
| **挂在 `mixamorig:Head` 下** | (1.4008, 9.9816, 0.3023) | (341.91, 257.91, 0) | 44.138 |
| 角色模型空间（不挂骨骼时） | (-0.0028, 1.3489, 0.0185) | (-6, 0, 0) | 0.64 |

头骨缩放 0.0145（不是 0.015），所以 44.138 = 0.64 / 0.0145。之前报总指挥的骨骼局部数 (1.3547, 9.651, 0.2902) / 42.669 是按 0.015 算的，作废，以这张表为准。**A 到了以后头发形状会变，挂点要重量。**

## 临时版做了什么、差在哪

| 版本 | 做法 | 结果 |
|---|---|---|
| g1 | 堪萨斯版多萝西的脸用相似变换 ICP 对到奥兹版的脸上（`kansas_to_oz.npy`），把头顶发壳搬过去 | 发壳贴合得好 |
| g2–g10 | 堪萨斯版发壳，加上奥兹版自己的卷发 | 卷发原来挂在帽檐上，去了帽子就悬空；太阳穴全是黑缝 |
| g11–g23 | 整套堪萨斯版发型（中分、侧辫、两侧卷发），奥兹版只留脸、眼、眉、耳和脑后的白布结马尾；太阳穴用堪萨斯版的皮肤补，补丁沉到她的脸下面 1 mm；头发和补丁调成奥兹版的颜色 | 六个角度在游戏距离下约 85 分；特写不合格 |
| g28（交付） | 同 g23，保留系带（挡住领口的洞），去掉悬空的奥兹卷发尾巴和漂浮的堪萨斯发丝，头发调色 0.6 | 同上 |

`01_g23_vs_original.jpg`：上排是原版，中排是 g23，下排是特写。`00_g22_before_recolour.jpg` 是调色前。

特写的问题（A 要解决的）：

- **太阳穴和额头的接缝**是锯齿状的皮肤块。奥兹版遮阳帽下面根本没有太阳穴的皮肤，那里是帽子内衬画成的头发；补上的堪萨斯版皮肤和她的脸不在一个面上，接缝只能按整个三角面取舍。
- **系带**：帽子去掉了，下巴下的系带还在（临时版留着它，挡住领口的洞，因为 Tripo 在系带下面没做衣领）。
- 辫子在布结处的断口看得出来。
- 第八章接好后的截图（`docs/reviews/ch8-whole-20261106/15b_cap_side.png`）：耳朵前面到领口那根细绳是剩下的系带，A 时连同领口补片一起去掉。脖子后面的白布结是她扎头发的布条（STYLE_GUIDE 要的），保留；但 Tripo 做的两条布端偏长，像蝴蝶结，A 时改短、改成直直垂下。
- 原版她的右眉被刘海盖着，贴图里也没画；现在用的是堪萨斯版的眉毛，形状和左眉不完全一样。

## QA（blender-asset-qa，`qa_check.py --profile game`，和原版对比）

| 项 | 原版 `SK_Dorothy` | 去帽版 |
|---|---|---|
| 三角面 | 24215 | 24521 |
| 零面积 UV | 2 | 1 |
| 绕向不一致的边 | 12 | 17 |
| 非流形边 | 6 | 15 |
| z-fighting | 0 | 9 对：太阳穴补丁在她的脸下面 1 mm，同色皮肤，接受 |
| 漂浮 | 0 | 1 个三角面（3 个顶点，下巴左边），接受，A 时一起清掉 |
| 每顶点骨头数 | ≤ 4 | ≤ 4，没有未绑定的顶点 |
| UV 重叠 | 0% | 4.9%：头发和身体用两张贴图，不算重叠 |

多出来的绕向、非流形问题来自堪萨斯版头发本身（Tripo 的发片）。

## 导出管线（A 也用它）

- `SourceArt/blender/build/figure_build.py` 有 `DorothyBareHead`、`DorothyStockingsBareHead` 两个条目。它们和 `Dorothy`、`DorothyStockings` 走同一套流程（袜子版照样做 `slim_feet`），最后调 `figure_barehead.bare_head()`：按 `drop_centres.npy` 记下的面中心删掉帽子和被遮住的头发，把 `graft.npz` 里的头发作为第二个材质槽 `M_DorothyHairCap` 加进来，权重取自她头部离得最近的面（每个顶点最多四根骨头）。数据在 `SourceArt/tripo/dorothy_barehead/`。
- 重建：`blender -b --factory-startup --python SourceArt/blender/build/figure_build.py -- --root D:/GameDev/YellowBrickRoad --only DorothyBareHead,DorothyStockingsBareHead`
- 检查：`barehead_verify.py`，结果是 129 根骨头名字相同，静止矩阵最大差 0.0，她自己的顶点权重最大差 0.0；转头时头发跟着头走（`02_pipeline_rest_and_turned.jpg`）。

## 碰撞体

角色网格，不带碰撞体，和原来的多萝西一样。金帽不实心。

## 工具（`SourceArt/blender/build/dorothy_barehead/`）

`barehead_icp.py`（脸对脸 ICP）、`barehead_graft.py`（选面、补丁，输出 `graft.npz`、`drop_centres.npy` 和 UV 集）、`barehead_recolor.py`（调色，第五个参数是头发调色强度）、`barehead_verify.py`（骨骼和权重检查、转头渲染）、`barehead_fit_cap.py`（金帽挂点）、`barehead_gpt_orders.py`（ART-313、314 下单）。g28 的参数：`tol 0.015 bun_z 0.03 nape_z 0.022`，环境变量 `BUN_X=0.05 BUN_Y=0.07`，调色强度 0.6。Unity 侧：`docs/claude-setup/eval/barehead_round.ps1`、`barehead_check.cs`、`barehead_shots.cs`。
