# 美术风格指南 / Style Guide

> 状态：**已选定 STYLE B**（2026-10-24，用户决定）。参考图：ART-004、ART-005、ART-006。

## 当前选定画风

**STYLE B · 柔和 3D 绘本风**。所有写着“画风：选定画风”的任务，`{STYLE}` 都替换成下面 STYLE B 的英文段落。

第 0 阶段的 B 图有一点偏写实，所以 STYLE B 段落里加了一句“造型更概括、材质是哑光手绘而不是照片细节”来往回拉。

---

## 候选画风

### STYLE A · 丹斯洛绘本风（Denslow Storybook）

参考 1900 年原版插画：粗黑轮廓线、平涂色块、复古印刷感。做成 3D 时用卡通渲染加描边。

```text
Stylized 3D game art inspired by W.W. Denslow's original 1900 illustrations for The Wonderful Wizard of Oz: clean bold dark ink outlines, flat cel-shaded color areas with soft two-tone shading, a limited warm vintage palette (mustard, rust red, dusty teal, cream), subtle printed-paper grain, simple chunky readable shapes, charming hand-drawn quality. Not photorealistic. No resemblance to the 1939 MGM film.
```

### STYLE B · 柔和 3D 绘本风（Soft Storybook Diorama）

类似小王子游戏：圆润造型、体积光、手绘质感贴图、微缩模型感。

```text
Stylized 3D game art like a cozy hand-crafted animated storybook: soft rounded shapes, gentle volumetric light, painterly hand-textured surfaces, warm atmospheric haze, a miniature diorama feel, subtle watercolor softness in the sky, slightly exaggerated proportions. Simplified, readable forms and matte hand-painted textures rather than photographic detail; characters slightly stylized with a little larger heads and hands. Not photorealistic. No resemblance to the 1939 MGM film.
```

---

## 全局规则（所有图都适用）

1. **按真实颜色画**。2026-11-02 起游戏默认不再调灰（用户：「让画面怎么诱人怎么来」），堪萨斯是金色草原和暖色旧木；旧的后期压饱和度留成开关 `ColorGrade.k_GrayKansas`。资产本身要有真实颜色：褪色、被太阳晒白，但底下看得出原本的颜色。**文字保留原著**：旁白和标题仍写「灰色」（用户决定保留原文）。
2. **人物图**：T-pose 四视图，从左到右依次是正面、左侧、背面、右侧；四个视角比例一致、细节一致；浅灰纯色背景；均匀柔光；没有投影；没有文字。
3. **道具图**：一张图只放一个物体，居中，完整入画，四周留白，3/4 俯视角度，浅灰纯色背景，没有投影，没有其他物体。这些图会直接送进 Tripo 生成 3D。
4. **场景图**：先出一张主视图定气氛，之后再补俯视布局图。
5. **版权**：只参考原著和 Denslow 插画，不参考 1939 年电影。
6. **堪萨斯场景的硬性要求**（第 0 阶段的图都犯过，以后的提示词末尾都要加上这句）：

```text
The prairie is perfectly flat to the horizon: no trees, no hills, no windmill, no fences in the distance. The house has no porch, only a low wooden doorstep. The interior is poor and bare: no rugs, no pictures on the walls, no toys, only the furniture listed.
```

7. **四视图里的人物要够大**：人物要占画面高度的 80% 以上，否则拆开后每张图只有几百像素，Tripo 生成不出细节。四个视角排一排时，T-pose 的臂展会限制人物大小，所以**成年人物一律用 A-pose**（手臂向下约 45 度）。多萝西的 T-pose 版已经通过，不用改。

---

## 小屋结构（定稿，2026-10-24）

以 ART-022 v2 室内平面图为准，所有小屋相关的图和模型都照这个来：

- 占地接近正方形，约 **7 米宽、6 米深**，一个房间，没有门廊，门口只有一级低矮的木台阶。
- **门开在一面长墙的正中**，屋脊和这面墙平行；对面的长墙没有门窗。
- **两扇小窗**，两面山墙（三角形那两面）各一扇。
- 室内（从门口往里看）：左后角是叔婶的大床，右前角是多萝西的小床，后墙中间是碗柜，右后角是炉子，左墙边是桌子和四把椅子，右墙边是洗脸架，**地板正中是带铁环的活板门**。

```text
The single front door is centered on one long wall and the roof ridge runs parallel to that wall; the two short gable walls each have one small window; the back long wall has no openings. Footprint almost square, about 7 m wide and 6 m deep.
```

---

## 原著依据（第一章原文要点）

| 对象 | 原著描述 | 我们的设计 |
|---|---|---|
| **草原** | 四面八方一望无际的灰色草原，一棵树、一栋房子都没有；犁过的地被太阳烤成一整块灰色，布满细小裂缝；草的叶尖也被晒成了灰色 | 平坦、干裂、褪色的土地，稀疏枯草。**没有树** |
| **房子** | 很小，四面墙、一层地板、一个屋顶，只有一个房间。油漆被太阳晒起泡、被雨冲掉，现在和周围一样灰扑扑的 | 小木屋，起泡脱落的旧油漆，一扇门、两扇窗 |
| **屋里** | 一个生了锈的炉子、一个放碗碟的橱柜、一张桌子、三四把椅子、两张床（叔婶的大床在一个角落，多萝西的小床在另一个角落）。没有阁楼，没有地下室，只在地上挖了个小坑当“龙卷风地窖”，**通过地板中间的一扇活板门**下去 | 照原著布置 |
| **艾姆婶婶** | 年轻时漂亮，现在被太阳和风磨得眼里没了光彩，脸颊和嘴唇也灰了；又瘦又憔悴，从不笑 | 瘦，头发紧紧挽成髻，长袖旧裙子加围裙 |
| **亨利叔叔** | 从不笑，从早到晚辛苦干活，不知道什么是快乐；从长胡子到粗糙的靴子都是灰的；严肃，很少说话 | 高瘦，花白长胡子，旧工装背带裤，旧帽子，粗皮靴 |
| **托托** | 一只小黑狗，长长的毛像丝一样，一双小小的黑眼睛在滑稽的小鼻子两边快活地闪着光 | 长毛小黑狗，垂耳，蓬松的尾巴。**不要做成电影里的凯恩梗** |
| **多萝西** | 原著没有详细描写长相。到奥兹国后才换上蓝白格子裙 | 见下方 |

---

## 角色设定

### 多萝西 Dorothy（堪萨斯装）

> 2026-10-27 用户改定：**12 岁左右**（原来写 9 岁太小），要可爱、不能有恐怖谷感。上一版（ART-010 v3）做成 3D 后，眼睛写实发亮、瞪着人，屋里看着发怵。所以脸要更"动画电影化"：眼睛大但简单（哑光的深棕虹膜、一个柔和的高光，不要玻璃珠一样的写实反光，不要露出一圈眼白），眉眼放松带一点笑意，皮肤干净柔和，雀斑淡。身高约 1.45 米，在同龄人里算个子高的（原著："a well-grown child for her age"）。

```text
Dorothy, a girl about 12 years old, a well-grown child for her age, slender and lively, sweet round friendly face with a few faint freckles, large but simple stylised eyes (soft matte dark-brown irises with one gentle highlight, relaxed lids, no glossy realistic eyeballs, no visible white ring around the iris), a small warm smile, smooth soft skin, shoulder-length wavy chestnut-brown hair gathered at the nape with a plain knotted strip of cloth whose short ends hang straight down (absolutely no bow, no ribbon loops, no braided pigtails), wearing a faded, sun-bleached calico dress in dusty rose with tiny white flowers, a worn cream apron, sleeves rolled to the elbows, brown leather lace-up ankle boots, simple and practical farm clothes; kind, curious and brave expression
```

- **刻意避开电影造型**：不梳双麻花辫，不戴蝴蝶结，堪萨斯时期不穿蓝白格子裙（原著里她到了奥兹国才换上），鞋子是普通皮靴。
- 第一章会再做一套“奥兹装”：蓝白格子裙、粉色遮阳帽（原著）、银鞋。

### 托托 Toto

```text
Toto, a small black dog with long, straight, silky black fur that falls smoothly like a lapdog's coat (not wiry, not shaggy, no terrier beard), a short rounded muzzle, small twinkling black eyes on either side of a funny wee nose, soft floppy ears covered in long silky hair, a fluffy plumed tail, a playful loyal look; cute and expressive but not chibi; not a Cairn terrier
```

### 亨利叔叔 Uncle Henry

```text
Uncle Henry, a tall lean Kansas farmer in his fifties, long gray-streaked beard, stern and solemn weathered face, faded denim overalls over a gray work shirt, a battered brimmed hat, rough leather boots, everything dusty and gray from hard work
```

### 艾姆婶婶 Aunt Em

```text
Aunt Em, a thin, careworn Kansas farmer's wife in her forties, hair pulled back into a tight bun, gaunt tired face, a long-sleeved faded gray-blue dress with a worn apron, sturdy shoes, gentle but weary posture
```

> 游戏里叔叔和婶婶只拍背影，但 3D 模型还是要有完整的正面，所以四视图照常做。
