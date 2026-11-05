# 奥兹的头 N-114（2026-11-05，建模）

**结果：用户决定转 Tripo（原话「转 Tripo」）。** 建模这版不进游戏，游戏里放回旧头，等 Tripo 的新头。这里留方案、脚本和同机位对比，给下 GPT 和 Tripo 的单当参考。

对比总图：[compare.png](compare.png)。左边是现在游戏里的头，右边是建模试做的头，同一机位、同一房间的光和后期，编辑模式拍的，没进 Play。

## 书里写了什么

- 第十一章：巨大的头，没有身体、手脚，也没有头发，比最大的巨人的头还大，就在椅子正中。眼睛慢慢转过来，锐利而稳定地看着人，然后嘴才动。
- 第十五章：头是很多层纸做的，脸是仔细画上去的，用线吊着，屏风后面拉线动眼睛和嘴。

## 《魔法坏女巫》那个机械头为什么威严（只借原因，不借形象）

公开资料说它很大，吊在空中，面板真的会动，设计者想要的是吓人而又超然、像一件艺术品。能借的只有四条：大；不动声色；一看就是造出来的东西；光从里面来。

## 试做里管用的做法（Tripo 那版可以照着要）

1. **放在椅子上。** 书里就是这样。旧头 3 m，飘在靠背上面，从站位只看得到下巴底。试做版 4 m，下巴刚过座面，位置 (0, 1.5, 113)，前倾 6°，看向来人，从站位仰角约 28°，整张脸都看得到。
2. **脸是长平面和硬边，不是圆润的肉。** 希腊式直鼻，眉骨压住眼窝，下颌方，嘴不笑，嘴角略向下。旧头咧嘴、皱纹多、鼻头圆，所以滑稽。
3. **眼皮要重。** 从下往上看，眼睛显得比实际睁得大，开口要比平视时觉得合适的再窄一些。
4. **颜色：深色的脸压得住这间亮绿的屋子。** 试过象牙（像石膏）、青铜（好看，但接近电影的金属感）、深翡翠配旧金（选这个，和翡翠城最合）。图 `after_paint_ivory_behind`、`after_paint_bronze_behind`、`after_behind`。
5. **造出来的痕迹：** 金线走在面板接缝上，额头是城里的尖拱，头骨上的线像穹顶的肋，下颌两侧有铰链。张嘴时缝里透出暗金光，图 `after_open_stand`。

**Tripo 的头是一整块网格，眼睛和嘴都是画上去的。** 要做到书里的眼睛转、嘴动，出模后需要把眼球和下颌切开：切模建模可以做，眼睛和下颌的代码在 `unity_head.diff` 里已经写过（每只眼绕自身中心转，限 15°；下颌绕铰链转），没运行过。另外 `OzLight` 原来的位置 (0, 1.6, -1.5) 会落在 4 m 头的里面，头变大要一起挪。

## 文件

- `SourceArt/blender/build/ec_city/ozhead_sdf.py`：雕头（距离场，大形 + 浮雕 + 削面 + 分块 + 接缝线）。
- `SourceArt/blender/build/ec_city/ec_ozhead.py`：做成零件（Shell、Cheeks、Wing、Nose、Jaw、Eye），减面，烘遮蔽，导出 FBX。合计约 20.7 万面。
- `unity_head.diff`：接进第六章的代码（OzProps6、OzProps6City、Ch6Director）。

想放回来：跑上面两个脚本（命令在 `ec_ozhead.py` 开头），FBX 放进 `D:/GameDev/_wip/ec2/City`，`git apply` 这个 diff，重建第六章。

## 踩的坑

Cycles 两面都画，所以 Blender 里看着对；一进 Unity，面全朝里，看到的是头的内壁。原因是从雕刻坐标转到模型包坐标时做了一次镜像。现在 `ec_ozhead.py` 按有符号体积定朝向，每个零件都打印体积，全部为正。

## 没验证的

- 没试玩。眼睛转动和下颌开合都没运行过；图里的眼睛和张嘴是拍照时手动摆的。
- 图是倒数第二版。最后一版只调暗了金色虹膜、截短了翅膀上的两条金线，模型导出并导入过，但拍照时用户进了 Play，这轮拍摄被跳过。
- 数值检查（`blender-asset-qa`）：朝向、流形全过；UV 重叠是有意的（只用于平面投影的石纹，不烘贴图）；头顶肋线汇合处和翅膀尖还有金线和金线共面，同材质，看不出。眼球 56 个退化面已修，修后没有再跑一遍这项检查。

# Tripo 的头切开（2026-11-06，建模，N-157 之后）

Tripo 的头到了（`SourceArt/tripo/oz_head/oz_head_tripo_p2_v1.fbx`，一整块网格，眼睛和嘴都是画的）。`SourceArt/blender/build/ec_city/ec_ozhead_tripo.py` 把它切成四件，4 m 高，导出 `Art/Environment/Ch6/SM_OZ_GreatHead2.fbx`。材质和导入由 `Scripts/Editor/OzHeadArt.cs`（菜单 `YBR/Setup/Great Head`）做：`M_OzHead`（Tripo 的贴图，带一点自发光，和旧头一样）、`M_OzInside`（张嘴时看到的暗色）、`M_OzEye`。

图（编辑模式，王座厅自己的光，没进 Play）：`tripo/shut_stand.png` 从门口站位看、`tripo/shut_near.png`、`tripo/open_near.png` 张嘴 6.5°、眼睛转向站位左边、`tripo/open_face.png`。

## 四件

| 件 | 原点（模型本地，Unity） | 怎么动 |
|---|---|---|
| `Shell` | 脖子底面中心 (0, 0, 0)，脸朝本地 +z | 不动。里面有一个封闭的暗色内芯，张嘴、转眼时看进去不会透 |
| `Jaw` | 铰链，就是耳边金圆片 (0, 1.792, -0.368) | 绕本地 x 转，**正角度张嘴**，6.5° 已经很大。沿脸上的金线切开：嘴缝、嘴角往上到耳边的线、下巴底。上沿背后挂了一道暗色挡片，张嘴时嘴角不透光 |
| `EyeL`、`EyeR` | 各自球心，(0.54, 2.25, 0.724) 和 (-0.52, 2.25, 0.724)。L、R 按面对他时的左右 | 本地 +z 是视线。是真球，转多少都不会穿出眼皮，限 15° 是看着合适，不是模型的限制 |

面数：Shell 54936，Jaw 9258，眼睛各 2592。

## 第五章接进去（OzProps6、Ch6Director 归第五章，我没有改）

我在编辑模式试摆的位置：`head` 放 `OnStreet6(0f, throneZ, 1.36f)`（下巴刚过椅子座面，和 N-114 的方案一样），模型作为它的子物体，`localRotation = Quaternion.Euler(6f, 180f, 0f)`：脸朝门（南），低头 6° 看站位。

OzProps6 里 `var headModel = Ch6Model(head.transform, "OZ_GreatHead", 180f);` 那一段换成：

```csharp
var greatHead = AssetDatabase.LoadAssetAtPath<GameObject>(OzHeadArt.Model);
if (greatHead != null)
{
    head.transform.position = OnStreet6(0f, throneZ, 1.36f);
    var model = (GameObject)PrefabUtility.InstantiatePrefab(greatHead, head.transform);
    PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
    model.name = "SM_OZ_GreatHead2";
    model.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(6f, 180f, 0f));
    // The director turns each child of Eyes about its own middle, and opens the jaw about its hinge.
    eyes.SetParent(model.transform, false);
    eyes.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
    model.transform.Find("EyeL").SetParent(eyes, true);
    model.transform.Find("EyeR").SetParent(eyes, true);
    jaw = model.transform.Find("Jaw");
    foreach (var t in model.GetComponentsInChildren<Transform>())
        t.gameObject.layer = k_IgnoreRaycastLayer;
    halo.transform.localPosition = new Vector3(0f, 2f, 2.1f);
    // 方块的 Head、Nose、Eyes 里的 Ball、Jaw 里的 Mouth 都关掉，和现在 Tripo 旧头那段一样
}
```

`OzLight` 原来在 `head.position + (0, 1.6, -1.5)`，会落进 4 m 的头里面，改成 `head.position + (0, 4.6, -4.2)`（脸前上方）。不加碰撞体：他是幻象，和以前一样。

Ch6Director 的 `Update`：

```csharp
var towards = Player.position + Vector3.up * 1.4f;
foreach (Transform eye in m_OzEyes)
{
    var to = Vector3.RotateTowards(m_OzEyes.forward, towards - eye.position, 15f * Mathf.Deg2Rad, 0f);
    eye.rotation = Quaternion.Slerp(eye.rotation, Quaternion.LookRotation(to, m_OzEyes.up), 2f * Time.deltaTime);
}
if (m_OzJaw != null)
{
    float open = m_OzSpeaking ? 6.5f * (0.5f - 0.5f * Mathf.Cos(Time.time * 6.2f)) * (0.55f + 0.45f * Mathf.Sin(Time.time * 1.7f)) : 0f;
    m_OzJawOpen = Mathf.MoveTowards(m_OzJawOpen, open, 30f * Time.deltaTime);
    m_OzJaw.localRotation = Quaternion.Euler(m_OzJawOpen, 0f, 0f);
}
m_HeadModel ??= m_GreatHead.Find("SM_OZ_GreatHead2") ?? m_GreatHead.Find("SM_OZ_GreatHead");
```

`m_OzJaw.localScale` 那行要去掉（它是给方块嘴的），`OzTalk` 结尾把嘴合上的那行也一样。`m_OzJawOpen` 是新加的 float 字段。

## 切的时候遇到的

- Tripo 把一小片面绕反了，还留了 93 个小洞（上唇一个、眉心几个点）。两面都画的 Cycles 看不出来，引擎里背面剔除，能直接看穿。现在先统一朝外，60 条边以内的洞补上，颜色取周围的。
- 内衬第一版是减面后往里缩的反面壳。减面在凹处会翻折三角形，翻过来的面朝外，在嘴唇和鼻侧成了黑块。改成从头的中轴往外量到皮和眼球、再退回 3 cm 的封闭体，不会从任何地方穿出来。
- 眼球从画的眼睛表面往后放，半径 5 cm（模型 1 m 时）。眼皮内侧和 Tripo 在眼睛后面留的几片面都包在球里，看不到。

## 自评

90。脸和金线是 Tripo 的，贴图在 4 m 上近看有点软。眼睛是真的了，转起来和书里写的一样。张嘴时嘴里是一道暗色，读得出是一张面具在动。没在 Play 里看过，导演的眼睛和下颌代码也没运行过。
