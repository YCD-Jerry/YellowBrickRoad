# 美术任务队列 / Art Request Queue

Claude 和 ChatGPT（Codex）共用的任务板。Claude 写需求和提示词，ChatGPT 出图，Claude 审核。
**ChatGPT 请先读 `TEAM.md`、`AGENTS.md` 和 `STYLE_GUIDE.md`。**

## 状态

| 状态 | 意思 | 谁来改 |
|---|---|---|
| `待做` | 可以开始做 | Claude |
| `等待` | 在等前面的任务或某个决定，先跳过 | Claude |
| `进行中` | 正在出图 | ChatGPT |
| `已完成` | 图已存好，等审核 | ChatGPT |
| `需人工` | ChatGPT 不能直接出图，请用户复制提示词到 ChatGPT 生成 | ChatGPT |
| `通过` | 审核通过，进入下一步（Tripo 等） | Claude |
| `需返工` | 按“Claude 审核”里的意见重做，输出新版本 `_v2`… | Claude |

## 规则

- 文件命名：`任务号_英文短名_v版本.png`，例如 `ART-010_dorothy_turnaround_v1.png`。四视图拆分后加 `_front` / `_left` / `_back` / `_right`。
- 永远不覆盖旧文件。
- 只参考原著和 Denslow 插画，不参考 1939 年电影。
- 图里不要有文字、标签、水印。

## 目录

| 文件夹 | 放什么 |
|---|---|
| `concept/` | 概念图、风格图、四视图、道具图 |
| `reference/` | 参考资料（Denslow 原版插画等） |
| `tripo/` | Tripo 导出的 3D 模型 |
| `blender/` | 整理好的 .blend 源文件 |

## 进度总览（序章）

| 阶段 | 任务 | 状态 |
|---|---|---|
| 0 · 画风对比 | ART-001 ~ ART-006 | 通过（选定 STYLE B） |
| 1 · 角色 | ART-010 ~ ART-014 | 待做 |
| 2 · 场景 | ART-020 ~ ART-027 | 待做 |
| 3 · 道具 | ART-030 ~ ART-042 | 待做 |

---

# 阶段 0 · 画风对比

> 同样三个画面，A、B 两种画风各画一次，用来决定整个游戏的画风。

## [ART-001] 堪萨斯农舍外景 · A
- 状态：通过
- 画风：STYLE A
- 用途：画风对比；序章开场镜头的气氛参考
- 输出文件：concept/ART-001_kansas_exterior_A_v1.png
- 尺寸：1536x1024
- 提示词：

```text
Key art for a story-driven 3D game. A tiny one-room wooden farmhouse stands alone in the middle of a vast, perfectly flat Kansas prairie that stretches to the horizon on every side; there is not a single tree anywhere. The house's paint is blistered and washed away, faded to a dusty gray-brown. The plowed earth is baked into a gray crust with fine cracks; sparse sun-scorched grass with gray tips. A small low wooden shed stands nearby. Uncle Henry sits on the doorstep, seen from behind, watching a pale sky that is slowly turning gray. In the yard, small in the frame, Dorothy (a 9-year-old girl in a faded dusty-rose calico dress and cream apron, wavy chestnut hair tied back) plays with Toto, a small black dog with long silky fur. Late afternoon, low sun, an enormous sky, a quiet and lonely mood. Muted, sun-bleached, almost colorless palette with real hues still visible underneath. Wide composition at a third-person game camera height. {STYLE}
```

- ChatGPT 备注：内置 image_gen（工具未返回具体模型版本）；原提示词仅替换 STYLE A，并补充尺寸和无文字约束。已检查：农舍未完整入画，托托耳形偏尖、毛发偏短，多萝西发带略像蝴蝶结，供 Claude 审核。
- Claude 审核：通过（作画风参考，不返工）。线条和天空很美，地面干裂、一棵树都没有，完全符合原著。记下的问题（后续任务要改）：原著里没有门廊；托托太像梗犬；发带被画成了蝴蝶结。这张是 2D 插画质感，转成 3D 难度较高。

## [ART-002] 小屋内景 · A
- 状态：通过
- 画风：STYLE A
- 用途：画风对比；室内布置和光线参考
- 输出文件：concept/ART-002_house_interior_A_v1.png
- 尺寸：1536x1024
- 提示词：

```text
Interior of a tiny one-room Kansas farmhouse, three-quarter view from a slightly high angle like a third-person game camera. A rusty old cast-iron cookstove, a cupboard for dishes, a plain wooden table with three or four chairs, a larger bed in one corner and a small child's bed in the opposite corner, and a square wooden trap door with an iron ring handle in the middle of the floorboards. Aunt Em, thin with her hair in a tight bun, stands at a washbasin with her back to us, washing the dishes. Soft dusty daylight falls through two small windows onto worn floorboards. Everything is faded and gray-brown with real hues underneath. Austere but tender mood. {STYLE}
```

- ChatGPT 备注：内置 image_gen（工具未返回具体模型版本）；原提示词仅替换 STYLE A，并补充尺寸和无文字约束。已检查：两床、两窗、炉灶和中央铁环活板门可辨；画面右下多出部分桌椅，装饰较多，室内贫瘠感不足。
- Claude 审核：通过（作画风参考）。布局最对：炉子、碗柜、桌椅、两张床分在两个角、活板门在正中。问题：被子、地毯、挂画、娃娃太丰富，原著的家很清贫，正式的室内图要去掉装饰。

## [ART-003] 多萝西和托托 · A
- 状态：通过
- 画风：STYLE A
- 用途：画风对比；角色气质参考；“颜色透出来”效果参考
- 输出文件：concept/ART-003_dorothy_toto_A_v1.png
- 尺寸：1536x1024
- 提示词：

```text
Dorothy, a 9-year-old girl in a faded dusty-rose calico dress and a worn cream apron, with shoulder-length wavy chestnut hair loosely tied back with a cloth strip, laughs as she throws a stick across a gray, cracked Kansas prairie. Toto, a small black dog with long silky fur, floppy ears and a fluffy tail, leaps after it with pure joy. A faint warm glow of color seems to bloom around the two of them, while the rest of the world stays faded and gray. Medium shot from a low angle, big pale sky behind them. Joyful and tender. No resemblance to the 1939 film: no braided pigtails, no bows, no blue gingham. {STYLE}
```

- ChatGPT 备注：内置 image_gen（工具未返回具体模型版本）；原提示词仅替换 STYLE A，并补充尺寸和无文字约束。已检查：动作和暖色气氛清楚；发带生成成蝴蝶结，托托脸部偏梗犬，背景多出风车、围栏且地势起伏，均偏离要求，需 Claude 审核。
- Claude 审核：通过（作画风参考）。动作和“颜色透出来”的感觉都很好，人物有表情。问题：背景多了风车、篱笆和起伏的地形（原著是一马平川）；发带是蝴蝶结；托托是粗硬的乱毛，原著是“像丝一样的长毛”。

## [ART-004] 堪萨斯农舍外景 · B
- 状态：通过
- 画风：STYLE B
- 用途：同 ART-001，换画风 B
- 输出文件：concept/ART-004_kansas_exterior_B_v1.png
- 尺寸：1536x1024
- 提示词：与 ART-001 完全相同，只把 `{STYLE}` 换成 STYLE B。
- ChatGPT 备注：内置 image_gen（工具未返回具体模型版本）；使用 ART-001 原提示词替换 STYLE B，并补充尺寸和无文字约束。已检查：草原平坦无树、体积光明显；材质偏写实，农舍被裁切，托托耳形仍偏尖，需审核。
- Claude 审核：通过（作画风参考）。最像 3D 游戏的画面，光线和氛围很好，最接近小王子游戏的质感，也最适合 Tripo 和 Unity 的制作流程。问题：门廊；人物比例偏写实。

## [ART-005] 小屋内景 · B
- 状态：通过
- 画风：STYLE B
- 用途：同 ART-002，换画风 B
- 输出文件：concept/ART-005_house_interior_B_v1.png
- 尺寸：1536x1024
- 提示词：与 ART-002 完全相同，只把 `{STYLE}` 换成 STYLE B。
- ChatGPT 备注：内置 image_gen（工具未返回具体模型版本）；使用 ART-002 原提示词替换 STYLE B，并补充尺寸和无文字约束。已检查：主要家具、两窗和铁环活板门可辨；床不在相对角落，室内装饰偏多，材质仍偏写实。
- Claude 审核：通过（作画风参考）。光线最好。问题：两张床没有分在相对的两个角落；装饰太多；材质偏写实。

## [ART-006] 多萝西和托托 · B
- 状态：通过
- 画风：STYLE B
- 用途：同 ART-003，换画风 B
- 输出文件：concept/ART-006_dorothy_toto_B_v1.png
- 尺寸：1536x1024
- 提示词：与 ART-003 完全相同，只把 `{STYLE}` 换成 STYLE B。
- ChatGPT 备注：内置 image_gen（工具未返回具体模型版本）；使用 ART-003 原提示词替换 STYLE B，并补充尺寸和无文字约束。已检查：立体绘本感、角色动作清楚；发带仍像蝴蝶结，托托口鼻偏梗犬，背景增加风车、围栏、树和起伏地形，需 Claude 审核。
- Claude 审核：通过（作画风参考）。完成度最高，角色可爱，最适合直接拿来做 3D。问题：背景有树、远山、篱笆，要去掉；发带仍像蝴蝶结；托托口鼻偏梗犬。

---

# 阶段 1 · 角色

> 四视图会送进 Tripo 的“多视图生成 3D”（Smart Mesh P2.0），所以四个视角必须严格一致。

## [ART-010] 多萝西四视图
- 状态：通过
- 画风：选定画风
- 用途：多萝西 3D 模型（Tripo Smart Mesh P2.0 多视图）
- 输出文件：concept/ART-010_dorothy_turnaround_v1.png
- 尺寸：1536x1024
- 拆分四视图：是
- 下一步：Tripo Smart Mesh P2.0，多视图，四边形拓扑，精度最高
- 提示词：

```text
Character turnaround sheet for a 3D game model. {DOROTHY}. Four full-body views side by side, evenly spaced, in this exact order from left to right: front, left side, back, right side. Neutral T-pose: arms held straight out to the sides at shoulder height, palms facing down, legs slightly apart, feet flat. Identical height, scale, proportions, outfit, colors and details in every view. Orthographic views, even soft studio lighting, no cast shadows, plain light gray background, no text, no labels. {STYLE}
```

- ChatGPT 备注：内置 image_gen（未提供具体模型版本）；按新版角色描述与 STYLE B 替换，增加尺寸、无文字和四等分留白约束。v1 手部裁切，v2 编辑缩小仍越界，v3 重生成角色完整但正面手指仍越过四等分线；未拆分，避免裁掉手指，请 Claude 处理。建议审核 v3，发带无环但背面围裙口袋一致性需核对，脚下仍有轻微阴影。
- Claude 审核：通过，用 v3。四个视角一致，发带是打结的布条、没有蝴蝶结，靴子和围裙都对，完全是我们要的多萝西。Claude 已按人物实际边界拆分成 v3_front / _left / _back / _right，手指完整。下一步：Tripo Smart Mesh P2.0 多视图。

## [ART-011] 多萝西设定图（正面 3/4 和脸部）
- 状态：通过
- 画风：选定画风
- 用途：贴图和表情参考，帮助 Tripo 之后修脸
- 输出文件：concept/ART-011_dorothy_sheet_v1.png
- 尺寸：1536x1024
- 提示词：

```text
Character design sheet for {DOROTHY}. On the left, a large full-body three-quarter front view in a relaxed natural standing pose. On the right, two head close-ups (front view and side profile) showing her face, freckles and hair clearly, plus small detail views of her boots and the apron pocket. Plain light gray background, even soft lighting, no text, no labels. {STYLE}
```

- ChatGPT 备注：内置 image_gen（未提供具体模型版本）；替换新版 DOROTHY、STYLE B，增加尺寸和无文字约束，并以 ART-010 v3 为角色参考以保持一致。全身、正面脸、侧面脸、靴子、围裙口袋齐全；脚下仍有柔和阴影，材质细节略多，供审核。
- Claude 审核：通过。脸、雀斑、发结、靴子、围裙口袋都清楚，和 ART-010 v3 一致，作为贴图和修脸的参考。

## [ART-012] 托托四视图
- 状态：通过
- 画风：选定画风
- 用途：托托 3D 模型（Tripo 多视图；之后用 Auto-Rig Pro 四足模板绑骨）
- 输出文件：concept/ART-012_toto_turnaround_v1.png
- 尺寸：1536x1024
- 拆分四视图：是
- 下一步：Tripo Smart Mesh P2.0，多视图
- 提示词：

```text
Animal turnaround sheet for a 3D game model. {TOTO}. Four full-body views side by side, evenly spaced, in this exact order from left to right: front, left side, back, right side. Standing naturally on all four legs, head facing forward, tail relaxed, all four legs clearly visible and separated. Identical size, proportions, fur and details in every view. Orthographic views, even soft studio lighting, no cast shadows, plain light gray background, no text, no labels. {STYLE}
```

- ChatGPT 备注：内置 image_gen（未提供具体模型版本）；替换新版 TOTO、STYLE B，补充尺寸、无文字、四等分留白和四足可见约束。丝滑长毛和垂耳改善，仍有口鼻毛束、侧面腿部遮挡，尾巴偏上卷而非放松；两侧视图略跨等分线，未拆分，供 Claude 处理。
- Claude 审核：通过。丝滑长毛和垂耳都对，不再像梗犬，很可爱。两点记下来留到 3D 阶段处理：毛色偏深棕，原著是黑色，在材质里调；长毛到了 3D 要简化成大块的毛发造型。Claude 已拆分成四张。

## [ART-013] 亨利叔叔四视图
- 状态：需返工
- 画风：选定画风
- 用途：亨利叔叔 3D 模型（游戏里只拍背影，正面可以简单）
- 输出文件：concept/ART-013_henry_turnaround_v2.png
- 尺寸：1536x1024
- 拆分四视图：是
- 下一步：Tripo Smart Mesh P2.0，多视图
- 提示词：

```text
Character turnaround sheet for a 3D game model. {HENRY}. Four full-body views side by side, evenly spaced, in this exact order from left to right: front, left side, back, right side. Neutral A-pose: arms angled down about 45 degrees away from the body, palms facing the thighs, legs slightly apart, feet flat. The figure fills at least 80 percent of the image height in every view. Identical height, scale, outfit, colors and details in every view. Orthographic views, even soft studio lighting, no cast shadows, plain light gray background, no text, no labels. {STYLE}
```

- ChatGPT 备注：内置 image_gen（未提供具体模型版本）；替换 HENRY、STYLE B，增加尺寸、无文字、四等分和小人物大留白约束。四视角和 T-pose 齐全，正面最右手指仍越过等分线约 20 像素；未拆分，请 Claude 处理。人物在大画布中较小，面部精度有限。
- Claude 审核：需返工（不是画得不好，是尺寸问题）。人物只占画面高度约 30%，拆出来每张只有 300 多像素高，Tripo 生成不出细节。原因是 T-pose 的臂展约等于身高，四个人一排时每个视角只有 384 像素宽，人物没法画大。改法：提示词已改成 A-pose（手臂向下约 45 度），人物要占画面高度 80% 以上，其余照旧。输出 v2。

## [ART-014] 艾姆婶婶四视图
- 状态：需返工
- 画风：选定画风
- 用途：艾姆婶婶 3D 模型（游戏里只拍背影）
- 输出文件：concept/ART-014_em_turnaround_v2.png
- 尺寸：1536x1024
- 拆分四视图：是
- 下一步：Tripo Smart Mesh P2.0，多视图
- 提示词：

```text
Character turnaround sheet for a 3D game model. {EM}. Four full-body views side by side, evenly spaced, in this exact order from left to right: front, left side, back, right side. Neutral A-pose: arms angled down about 45 degrees away from the body, palms facing the thighs, legs slightly apart, feet flat. The figure fills at least 80 percent of the image height in every view. Identical height, scale, outfit, colors and details in every view. Orthographic views, even soft studio lighting, no cast shadows, plain light gray background, no text, no labels. {STYLE}
```

- ChatGPT 备注：内置 image_gen（未提供具体模型版本）；替换 EM、STYLE B，补充尺寸、无文字及小人物、大留白、严格四等分约束。已均分为 front/left/back/right 四张 384x1024；人物完整，发髻和服装一致，面部较小且神态偏温和，脚底轻微灰影，供审核。
- Claude 审核：需返工，原因同 ART-013：人物太小。提示词已改成 A-pose，人物占画面高度 80% 以上。服装和发髻都很好，保持不变。背后围裙的系带打成蝴蝶结没问题（那是围裙，不是多萝西的发带）。输出 v2。

---

# 阶段 2 · 场景

## [ART-020] 小屋外观四视图
- 状态：需返工
- 画风：选定画风
- 用途：小屋 3D 模型（Tripo 多视图，或在 Blender 里照图搭建）
- 输出文件：concept/ART-020_house_turnaround_v2.png
- 尺寸：1536x1024
- 拆分四视图：是
- 提示词：

```text
Orthographic turnaround of a small one-room wooden Kansas farmhouse for 3D modeling: four views side by side, evenly spaced, from left to right: front (the long wall with the door), left side (gable), back (long wall, no openings), right side (gable). The single front door is centered on one long wall and the roof ridge runs parallel to that wall; the two short gable walls each have one small window; the back long wall has no openings. Footprint almost square, about 7 m wide and 6 m deep. A simple gabled roof, blistered and peeling paint faded to gray-brown, weathered boards, a low wooden doorstep. Plain light gray background, even soft lighting, no cast shadows, no ground, no text, no labels. {STYLE}
```

- ChatGPT 备注：内置 image_gen（未提供具体模型版本）；替换 STYLE B，追加全局规则 6、尺寸、无文字及小建筑四等分约束，明确正面一门、左右各一窗、背面无开口。已拆分四张 384x1024；无门廊，门窗数量正确，屋顶檐口和木板细节偏写实，左右图对称性较高，供审核。
- Claude 审核：需返工：门的位置和 ART-022 室内图不一致。这张把门放在山墙（三角形那一面），室内图和游戏里的灰盒都把门放在长墙上。已定稿为室内图的布局（见 STYLE_GUIDE「小屋结构（定稿）」）：门开在长墙正中，屋脊和这面墙平行；两扇窗分别在两面山墙上；占地接近正方形，约 7 米宽、6 米深。木板和油漆的质感很好，保持。输出 v2。

## [ART-021] 小屋 3/4 鸟瞰和俯视
- 状态：需返工
- 画风：选定画风
- 用途：屋顶、比例、门窗位置参考
- 输出文件：concept/ART-021_house_aerial_v2.png
- 尺寸：1536x1024
- 提示词：

```text
Design sheet of the same small one-room wooden Kansas farmhouse: on the left, a three-quarter aerial view showing the roof and two walls; on the right, a straight top-down view of the roof. Gabled roof, blistered faded paint, weathered boards, a low doorstep. The single front door is centered on one long wall and the roof ridge runs parallel to that wall; the two short gable walls each have one small window; the back long wall has no openings. Footprint almost square, about 7 m wide and 6 m deep. Plain light gray background, even soft lighting, no text, no labels. {STYLE}
```

- ChatGPT 备注：内置 image_gen（未提供具体模型版本）；替换 STYLE B，追加全局规则 6、尺寸和无文字约束，以 ART-020 为建筑参考并明确门窗位置。鸟瞰和屋顶俯视齐全，无门廊；材质偏精细、柔和阴影仍在，屋顶瓦片排布非逐片一致，供审核。
- Claude 审核：需返工，原因同 ART-020：按「小屋结构（定稿）」把门移到长墙正中、两扇窗放到两面山墙。输出 v2。

## [ART-022] 室内平面布局
- 状态：通过
- 画风：选定画风
- 用途：室内摆放参考（Claude 照这个在 Unity 里摆家具）
- 输出文件：concept/ART-022_interior_plan_v1.png
- 尺寸：1024x1024
- 提示词：

```text
Top-down cutaway view of a one-room Kansas farmhouse interior with the roof removed, for game level layout. Show clearly: the front door, two small windows, a rusty cookstove with a stovepipe, a cupboard for dishes, a plain table with four chairs, a washbasin on a stand, a larger bed in one corner, a small child's bed in the opposite corner, and a square wooden trap door with an iron ring handle in the middle of the floor. Worn floorboards, readable spacing between furniture. No text, no labels. {STYLE}
```

- ChatGPT 备注：内置 image_gen（未提供具体模型版本）；替换 STYLE B，追加全局规则 6、无文字、严格俯视、对角床位、门窗和家具位置说明。v1 材质偏写实，v2 编辑简化成哑光手绘材质。床位、四椅、两窗和中央铁环活板门清楚，无地毯挂画玩具。工具两次实际均返回 1254x1254，而非所请求的 1024x1024，需 Claude 缩放；房间长宽比接近方形，与外观图的长方形需统一。建议审核 v2。
- Claude 审核：通过，用 v2。布局就是原著写的：两张床在对角、碗柜、炉子、桌子和四把椅子、洗脸架、地板中央带铁环的活板门，没有多余装饰。定为小屋结构的标准，外观图要照它改。尺寸 1254x1254 不用缩放，作参考图用。

## [ART-023] 草原地面和枯草
- 状态：待做
- 画风：选定画风
- 用途：地面材质和草丛模型参考
- 输出文件：concept/ART-023_prairie_materials_v1.png
- 尺寸：1536x1024
- 提示词：

```text
Material and asset reference sheet for a Kansas prairie in a 3D game, three separate panels side by side on a plain light gray background: (1) a square top-down patch of sun-baked plowed prairie earth, gray with fine cracks; (2) a single clump of sparse sun-scorched prairie grass with gray tips, isolated as one object; (3) a square top-down patch of a dry, trodden dirt path. Even lighting, no text, no labels. {STYLE}
```

- ChatGPT 备注：
- Claude 审核：

## [ART-024] 牲口棚
- 状态：待做
- 画风：选定画风
- 用途：牲口棚 3D 模型（Tripo H3.1）
- 输出文件：concept/ART-024_shed_v1.png
- 尺寸：1024x1024
- 下一步：Tripo H3.1
- 提示词：

```text
A single small weathered wooden livestock shed from a poor Kansas farm, with a low sloped roof, a wide plank door slightly open, faded peeling red-brown paint turned dusty gray, centered with generous margin, the whole building visible, three-quarter front view from slightly above, plain light gray background, even soft lighting, no cast shadow, no other objects, no text. Clean readable shapes suitable for 3D modeling. {STYLE}
```

- ChatGPT 备注：
- Claude 审核：

## [ART-025] 龙卷风来了（关键画面）
- 状态：待做
- 画风：选定画风
- 用途：起风段落的气氛参考
- 输出文件：concept/ART-025_cyclone_coming_v1.png
- 尺寸：1536x1024
- 提示词：

```text
The Kansas prairie as a cyclone approaches. Two winds, from the north and from the south, meet at the small farmhouse: the grass ripples in waves running in opposite directions, dust lifts in long streaks, and a dark funnel is forming low on the horizon under a heavy gray sky. Uncle Henry, seen from behind, runs toward the small wooden shed; the house door stands open. Dramatic and ominous, but still a storybook. {STYLE}
```

- ChatGPT 备注：
- Claude 审核：

## [ART-026] 屋子被卷上天（过场关键画面）
- 状态：待做
- 画风：选定画风
- 用途：龙卷风过场的镜头参考
- 输出文件：concept/ART-026_house_rising_v1.png
- 尺寸：1536x1024
- 提示词：

```text
The small one-room farmhouse lifted into the air at the calm center of a gigantic cyclone, rising slowly as it turns, enormous walls of swirling dust and debris all around it, a tiny lit window in the house. The feeling of being carried up in a balloon: awe and wonder more than terror. Seen from below and to the side, cinematic wide shot. {STYLE}
```

- ChatGPT 备注：
- Claude 审核：

## [ART-027] 飞在空中的屋子 · 室内
- 状态：待做
- 画风：选定画风
- 用途：序章后半段的气氛参考
- 输出文件：concept/ART-027_flying_interior_v1.png
- 尺寸：1536x1024
- 提示词：

```text
Inside the one-room farmhouse while it floats inside the cyclone: dim gray storm light at the two small windows, the whole room gently tilted, a chair and a bucket drifting slightly above the floorboards, the square trap door standing open in the middle of the floor. Toto, a small black long-haired dog, barks beside the hole while Dorothy reaches toward him. Dreamy, rocking-cradle mood with a hint of danger. {STYLE}
```

- ChatGPT 备注：
- Claude 审核：

---

# 阶段 3 · 道具

> 每张图只放一个物体，直接送 Tripo H3.1。以下任务都用同一个提示词模板，只换 `[物体]` 部分：

```text
A single [OBJECT], centered with generous margin, the whole object visible, three-quarter front view from slightly above, plain light gray background, even soft lighting, no cast shadow, no other objects, no text. Clean readable shapes suitable for 3D modeling. Faded, sun-bleached colors with real hues underneath. {STYLE}
```

所有道具：画风 = 选定画风，尺寸 = 1024x1024，下一步 = Tripo H3.1。

| 任务 | 状态 | 输出文件 | [OBJECT] |
|---|---|---|---|
| ART-030 | 待做 | concept/ART-030_cookstove_v1.png | rusty old cast-iron cookstove with a stovepipe and a small oven door |
| ART-031 | 待做 | concept/ART-031_dish_cupboard_v1.png | simple wooden cupboard for dishes, open shelves with a few tin plates and cups |
| ART-032 | 待做 | concept/ART-032_table_v1.png | plain wooden farmhouse table with four straight legs |
| ART-033 | 待做 | concept/ART-033_chair_v1.png | simple wooden kitchen chair with a slatted back |
| ART-034 | 待做 | concept/ART-034_child_bed_v1.png | small child's bed with a plain wooden frame raised on legs, a thin mattress, a patchwork quilt and one pillow, dark open space underneath |
| ART-035 | 待做 | concept/ART-035_double_bed_v1.png | larger plain double bed with an iron headboard and a worn gray quilt |
| ART-036 | 待做 | concept/ART-036_trapdoor_v1.png | square wooden trap door panel made of planks with two crossbars and an iron ring handle |
| ART-037 | 待做 | concept/ART-037_washbasin_v1.png | wooden washstand with an enamel dish tub and a tin pitcher |
| ART-038 | 待做 | concept/ART-038_bucket_v1.png | old wooden water bucket with iron bands and a rope handle |
| ART-039 | 待做 | concept/ART-039_oil_lamp_v1.png | tin kerosene oil lamp with a glass chimney |
| ART-040 | 待做 | concept/ART-040_stick_v1.png | short weathered wooden stick, slightly crooked, the kind a dog loves to fetch |
| ART-041 | 待做 | concept/ART-041_fence_v1.png | segment of weathered split-rail wooden fence with two posts |
| ART-042 | 待做 | concept/ART-042_water_pump_v1.png | old cast-iron hand water pump on a small wooden platform |

道具的 ChatGPT 备注和 Claude 审核写在下面，格式：`ART-0xx：备注内容`。

- ChatGPT 备注：
- Claude 审核：
