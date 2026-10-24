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
| 4 · 序章收尾 | ART-050 ~ 073、TXT-001、AUD-001（插画、界面、贴图、文字校对、音频清单） | 待做 |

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
- 状态：通过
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

- ChatGPT 备注：v2：内置 image_gen（未提供具体模型版本）；按 Claude 新提示词改为 A-pose，以 v1 保持服装和脸型，明确人物占高超过 80%，取消小人物留白。实际人物约 860 像素高，帽子和靴子完整；手臂更接近下垂约 65 度，正背面手部跨等分线，未拆分，请按人物实际边界处理。旧 v1 保留。
- Claude 审核：通过，用 v2。人物占画面 85% 左右，细节足够 Tripo 用；花白胡子、旧帽子、打补丁的背带裤都很对，严肃但不凶。Claude 已按人物边界拆分成 v2_front / _left / _back / _right。

## [ART-014] 艾姆婶婶四视图
- 状态：通过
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

- ChatGPT 备注：v2：内置 image_gen（未提供具体模型版本）；按 Claude 新提示词改为大尺寸 A-pose，以 v1 保持服装、发髻和脸型，明确 80% 以上画面高度。实际人物约 890 像素高，完整入画，衣服细节清楚；手臂下垂角度约 60 度，正背面手部跨等分线，未拆分，请按实际边界处理。背后围裙蝴蝶结保留，旧 v1 保留。
- Claude 审核：通过，用 v2。人物大而完整，发髻、旧裙子、围裙都一致，神态疲惫又温柔，正是原著里的艾姆婶婶。Claude 已拆分成四张。

---

# 阶段 2 · 场景

## [ART-020] 小屋外观四视图
- 状态：通过
- 画风：选定画风
- 用途：小屋 3D 模型（Tripo 多视图，或在 Blender 里照图搭建）
- 输出文件：concept/ART-020_house_turnaround_v2.png
- 尺寸：1536x1024
- 拆分四视图：是
- 提示词：

```text
Orthographic turnaround of a small one-room wooden Kansas farmhouse for 3D modeling: four views side by side, evenly spaced, from left to right: front (the long wall with the door), left side (gable), back (long wall, no openings), right side (gable). The single front door is centered on one long wall and the roof ridge runs parallel to that wall; the two short gable walls each have one small window; the back long wall has no openings. Footprint almost square, about 7 m wide and 6 m deep. A simple gabled roof, blistered and peeling paint faded to gray-brown, weathered boards, a low wooden doorstep. Plain light gray background, even soft lighting, no cast shadows, no ground, no text, no labels. {STYLE}
```

- ChatGPT 备注：v2/v3：内置 image_gen（未提供具体模型版本）；按 Claude 新提示词移门到长墙正中、窗到两山墙，追加规则6。v2 参考旧版材质；v3 重新生成并强调 7:6 墙宽及四等分坐标。两版门窗位置已改对，但模型仍将侧墙画窄，四视图不是严格同尺度，且长墙越过等分线；未拆分，请 Claude 审核几何比例后处理。旧版均保留。
- Claude 审核：通过，用 v3（作参考，不拿去 Tripo）。门在长墙正中、两面山墙各一扇窗，结构对了。山墙画得比 7×6 窄，四个视角也不是严格同一比例，所以小屋由 Claude 在 Blender 里按 STYLE_GUIDE 的尺寸直接建模，这张只作外观、木板和油漆质感的参考。

## [ART-021] 小屋 3/4 鸟瞰和俯视
- 状态：通过
- 画风：选定画风
- 用途：屋顶、比例、门窗位置参考
- 输出文件：concept/ART-021_house_aerial_v2.png
- 尺寸：1536x1024
- 提示词：

```text
Design sheet of the same small one-room wooden Kansas farmhouse: on the left, a three-quarter aerial view showing the roof and two walls; on the right, a straight top-down view of the roof. Gabled roof, blistered faded paint, weathered boards, a low doorstep. The single front door is centered on one long wall and the roof ridge runs parallel to that wall; the two short gable walls each have one small window; the back long wall has no openings. Footprint almost square, about 7 m wide and 6 m deep. Plain light gray background, even soft lighting, no text, no labels. {STYLE}
```

- ChatGPT 备注：v2：内置 image_gen（未提供具体模型版本）；按 Claude 新提示词重新生成，追加规则6并明确门在长檐墙、窗在山墙、屋脊与门墙平行及近方形 7:6 占地。门窗和屋脊方向已修正；俯视轮廓接近方形，未精确反映 7:6，模型额外画了少量地面草土与柔影，供审核。
- Claude 审核：通过，用 v2。门、门口台阶、山墙窗、屋脊方向都和定稿一致，屋顶瓦片的质感很好，作建模参考。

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
- 状态：通过
- 画风：选定画风
- 用途：地面材质和草丛模型参考
- 输出文件：concept/ART-023_prairie_materials_v1.png
- 尺寸：1536x1024
- 提示词：

```text
Material and asset reference sheet for a Kansas prairie in a 3D game, three separate panels side by side on a plain light gray background: (1) a square top-down patch of sun-baked plowed prairie earth, gray with fine cracks; (2) a single clump of sparse sun-scorched prairie grass with gray tips, isolated as one object; (3) a square top-down patch of a dry, trodden dirt path. Even lighting, no text, no labels. {STYLE}
```

- ChatGPT 备注：内置 image_gen（未提供具体模型版本）；原提示替换 STYLE B，追加规则6、尺寸和无文字约束。v1 土面过于碎石化；v2 编辑将两块材质改成平坦正方形俯视，去掉大石块和深沟，保留草丛。建议审核 v2；灰色土壤仍偏暖黄，草穗较像谷物，土路边草偏多。均为 1536x1024，旧版保留。
- Claude 审核：通过，用 v2（作材质参考）。干裂的土地和土路可以直接参考来画地面贴图。草丛的穗子有点像麦子，到 3D 时用更短、更枯的草来做，这张主要参考颜色和形状。

## [ART-024] 牲口棚
- 状态：通过
- 画风：选定画风
- 用途：牲口棚 3D 模型（Tripo H3.1）
- 输出文件：concept/ART-024_shed_v1.png
- 尺寸：1024x1024
- 下一步：Tripo H3.1
- 提示词：

```text
A single small weathered wooden livestock shed from a poor Kansas farm, with a low sloped roof, a wide plank door slightly open, faded peeling red-brown paint turned dusty gray, centered with generous margin, the whole building visible, three-quarter front view from slightly above, plain light gray background, even soft lighting, no cast shadow, no other objects, no text. Clean readable shapes suitable for 3D modeling. {STYLE}
```

- ChatGPT 备注：内置 image_gen（未提供具体模型版本）；替换 STYLE B，追加全局规则6、尺寸和无文字约束。v1 材质太写实；v2 编辑简化木纹为哑光手绘大色块，保留完整建筑、单坡屋顶和半开木门。建议审核 v2；门开幅较大，脚下仍有柔影，实际两版均返回 1254x1254（请求 1024x1024），已保留原图供审核。
- Claude 审核：通过，用 v2。单坡屋顶、半开的木门、褪色的红漆都很好，造型简单清楚，适合送 Tripo H3.1。游戏里堪萨斯会去饱和，红色不会太抢。

## [ART-025] 龙卷风来了（关键画面）
- 状态：通过
- 画风：选定画风
- 用途：起风段落的气氛参考
- 输出文件：concept/ART-025_cyclone_coming_v1.png
- 尺寸：1536x1024
- 提示词：

```text
The Kansas prairie as a cyclone approaches. Two winds, from the north and from the south, meet at the small farmhouse: the grass ripples in waves running in opposite directions, dust lifts in long streaks, and a dark funnel is forming low on the horizon under a heavy gray sky. Uncle Henry, seen from behind, runs toward the small wooden shed; the house door stands open. Dramatic and ominous, but still a storybook. {STYLE}
```

- ChatGPT 备注：内置 image_gen（未提供具体模型版本）；替换 STYLE B、追加规则6及尺寸无文字约束；用 ART-021 v2、ART-013 v2、ART-024 v2 作为小屋/亨利/牲口棚设计参考。小屋门在长墙且打开，亨利背面跑向棚，远处漏斗云，平直地平线无树山风车。不足：前景草太密偏金黄，两个相反方向气流不够清楚，牲口棚右缘出画。
- Claude 审核：通过（气氛参考）。漏斗云、风吹起的草和尘土、亨利跑向牲口棚，紧张感很到位；小屋和牲口棚都和定稿一致。两股相反方向的风不够明显，做特效时再体现。

## [ART-026] 屋子被卷上天（过场关键画面）
- 状态：通过
- 画风：选定画风
- 用途：龙卷风过场的镜头参考
- 输出文件：concept/ART-026_house_rising_v1.png
- 尺寸：1536x1024
- 提示词：

```text
The small one-room farmhouse lifted into the air at the calm center of a gigantic cyclone, rising slowly as it turns, enormous walls of swirling dust and debris all around it, a tiny lit window in the house. The feeling of being carried up in a balloon: awe and wonder more than terror. Seen from below and to the side, cinematic wide shot. {STYLE}
```

- ChatGPT 备注：内置 image_gen（未提供具体模型版本）；替换 STYLE B、追加规则6及尺寸无文字约束，以 ART-021 v2 为小屋设计参考，补充完整悬空小屋、暖窗、平原无树和敬畏而非恐怖的气氛。小屋完整离地，门在长墙，山墙窗发光。画面偏金色且碎屑较多，窗光不算微弱，底部地平线略有曲度，供审核。
- Claude 审核：通过（过场参考）。屋子悬在龙卷风的“风眼”里，四周是旋转的云和碎木，敬畏多过恐惧，正是原著“像坐在气球里”的感觉。游戏里这段仍是灰色世界，做的时候会去饱和，金色调只作为光的方向参考。

## [ART-027] 飞在空中的屋子 · 室内
- 状态：通过
- 画风：选定画风
- 用途：序章后半段的气氛参考
- 输出文件：concept/ART-027_flying_interior_v1.png
- 尺寸：1536x1024
- 提示词：

```text
Inside the one-room farmhouse while it floats inside the cyclone: dim gray storm light at the two small windows, the whole room gently tilted, a chair and a bucket drifting slightly above the floorboards, the square trap door standing open in the middle of the floor. Toto, a small black long-haired dog, barks beside the hole while Dorothy reaches toward him. Dreamy, rocking-cradle mood with a hint of danger. {STYLE}
```

- ChatGPT 备注：内置 image_gen（未提供具体模型版本）；替换 STYLE B 并追加规则6，补充人物、室内布局参考说明。参考 ART-011、ART-012、ART-022 v2 保持一致。两床对角、炉子碗柜、两窗、中央打开活板门、飘浮椅桶齐全，角色动作清楚。实际1536x1024；托托近似跃起，洞口直接见云层、金色轮廓光偏暖，供气氛审核。
- Claude 审核：通过。多萝西扑向托托、托托在活板门边叫、椅子和水壶飘起来、窗外是灰色风暴，完全是序章后半段要的气氛，作过场和旁白参考。活板门的位置和定稿（地板正中）不完全一样，这张是气氛图，不影响。

---

# 阶段 3 · 道具

> 每张图只放一个物体，直接送 Tripo H3.1。以下任务都用同一个提示词模板，只换 `[物体]` 部分：

```text
A single [OBJECT], centered with generous margin, the whole object visible, three-quarter front view from slightly above, plain light gray background, even soft lighting, no cast shadow, no other objects, no text. Clean readable shapes suitable for 3D modeling. Faded, sun-bleached colors with real hues underneath. {STYLE}
```

所有道具：画风 = 选定画风，尺寸 = 1024x1024，下一步 = Tripo H3.1。

| 任务 | 状态 | 输出文件 | [OBJECT] |
|---|---|---|---|
| ART-030 | 通过 | concept/ART-030_cookstove_v1.png | rusty old cast-iron cookstove with a stovepipe and a small oven door |
| ART-031 | 通过 | concept/ART-031_dish_cupboard_v1.png | simple wooden cupboard for dishes, open shelves with a few tin plates and cups |
| ART-032 | 通过 | concept/ART-032_table_v1.png | plain wooden farmhouse table with four straight legs |
| ART-033 | 通过 | concept/ART-033_chair_v1.png | simple wooden kitchen chair with a slatted back |
| ART-034 | 通过 | concept/ART-034_child_bed_v1.png | small child's bed with a plain wooden frame raised on legs, a thin mattress, a patchwork quilt and one pillow, dark open space underneath |
| ART-035 | 通过 | concept/ART-035_double_bed_v1.png | larger plain double bed with an iron headboard and a worn gray quilt |
| ART-036 | 通过 | concept/ART-036_trapdoor_v1.png | square wooden trap door panel made of planks with two crossbars and an iron ring handle |
| ART-037 | 待做 | concept/ART-037_washbasin_v1.png | wooden washstand with an enamel dish tub and a tin pitcher |
| ART-038 | 待做 | concept/ART-038_bucket_v1.png | old wooden water bucket with iron bands and a rope handle |
| ART-039 | 待做 | concept/ART-039_oil_lamp_v1.png | tin kerosene oil lamp with a glass chimney |
| ART-040 | 待做 | concept/ART-040_stick_v1.png | short weathered wooden stick, slightly crooked, the kind a dog loves to fetch |
| ART-041 | 待做 | concept/ART-041_fence_v1.png | segment of weathered split-rail wooden fence with two posts |
| ART-042 | 待做 | concept/ART-042_water_pump_v1.png | old cast-iron hand water pump on a small wooden platform |

道具的 ChatGPT 备注和 Claude 审核写在下面，格式：`ART-0xx：备注内容`。

- ChatGPT 备注：
  - ART-036：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B 并追加尺寸、留白及简化材质约束。单块方形木板活板门、两横撑和铁环完整可辨，无场景和其他物体；未画铰链，横撑在铁环同侧且突出表面，游戏安装需 Claude 确认，略有柔影；实际1254x1254。
  - ART-035：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B，追加尺寸、留白、哑光简化约束。单件双人床完整，铁制床头、旧灰被和双枕可辨，无其他物体；被子破洞和铁架球形装饰较多，纺织细节偏写实，实际1254x1254。
  - ART-034：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B 并追加尺寸、留白和哑光约束。v1 床下空间不清；v2 定向编辑抬高床架并缩短被角，床底开放区域清晰，建议用v2。单枕、薄床垫、拼布被和整床完整；床柱略装饰化，底部暗影较淡，不能从图准确判断40cm净高。两版均1254x1254。
  - ART-033：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B 并追加尺寸、留白、哑光约束。v1 靠背误成车木圆杆；v2 参考 v1 定向编辑为三根平直板条，去掉腿和横撑装饰环，建议用 v2。整椅完整、四脚可辨，无其他物体，木纹略密；两版均1254x1254。
  - ART-032：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B，追加尺寸、无文字、留白和哑光简化约束。单桌、四根直腿均可见，无其他物体，无明显投影；桌面和圆润边角清楚，左右留白仅约5%而非所请求10%，木色偏暖，实际1254x1254。
  - ART-031：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B，追加尺寸、无文字、至少10%留白和哑光简化材质约束。整件碗柜和少量锡盘锡杯完整可见，褪色灰蓝漆；顶部曲线和侧边造型略装饰化，底部有轻微柔影，实际1254x1254（请求1024x1024）。
  - ART-030：内置 image_gen（未提供模型版本）；按道具模板替换 OBJECT、STYLE B，仅补尺寸和无文字/完整入画约束。单件铸铁炉、烟管、烤箱门和四脚完整，造型清楚；烟管顶部留白偏少、锈色较重，实际1254x1254（请求1024x1024）。
- Claude 审核：
  - ART-030：通过。生锈的铸铁炉子很有味道，烟囱、炉门、弯腿都清楚，造型简洁，适合建模。
  - ART-031：通过。褪色的蓝灰旧漆、锡盘锡杯，正是清贫农家的碗柜。
  - ART-032：通过。木板桌面和质感很好。只有一点：桌腿偏短，像矮茶几。建模时 Claude 会把高度拉到约 75 厘米，不用返工。
  - ART-033：通过，用 v2。简单的木椅，比例对，和桌子是一套。
  - ART-034：通过，用 v2。多萝西的小床：拼布被子、补丁枕头，床下留空，托托可以躲进去，正合剧情。
  - ART-035：通过。铁床架加打补丁的灰被子，和多萝西的木床区分得很好，也更显旧。
  - ART-036：通过。木板加两根横档、铁环拉手，就是原著写的活板门。建模时 Claude 会把它做得和地板一样平。


---

# 阶段 4 · 序章收尾（插画、界面、贴图、文字、音频）

> 2026-10-24 新增。Tripo 暂缓，先把序章除人物模型以外的部分做到发布质量。道具做完后按顺序接着做这些。
> 非图片任务（TXT、AUD）照任务说明写文件即可，规则和图片任务一样：只改 `SourceArt/` 里的文件，不覆盖旧版本。

## A. 贴图（Claude 在 Blender 里搭小屋和家具时直接用）

所有贴图：画风 = 选定画风，尺寸 1024x1024，**必须是无缝可平铺**（四边能无缝接上），正对着拍的平面图，没有透视，光照均匀，没有投影，没有文字。

| 任务 | 状态 | 输出文件 | 内容 |
|---|---|---|---|
| ART-070 | 待做 | concept/ART-070_tex_wall_planks_v1.png | horizontal weathered wooden wall planks with blistered, peeling paint faded to dusty gray-brown, a few nail heads |
| ART-071 | 待做 | concept/ART-071_tex_floorboards_v1.png | worn wooden floorboards seen straight from above, long planks, scuffs and dust, warm gray-brown |
| ART-072 | 待做 | concept/ART-072_tex_roof_shingles_v1.png | old wooden roof shingles in overlapping rows, sun-bleached and gray, a few cracked or missing pieces |
| ART-073 | 待做 | concept/ART-073_tex_prairie_earth_v1.png | sun-baked plowed Kansas prairie earth seen straight from above, gray with fine cracks and sparse dry grass stubble |

贴图提示词模板：

```text
Seamless tileable texture, [CONTENT], viewed straight on with no perspective, flat even lighting, no shadows, no text, edges wrap perfectly on all four sides. Hand-painted matte look matching: {STYLE}
```

## B. 旁白插画（序章 6 页旁白，每页一张）

> 游戏里的旁白页是全屏的绘本页：上面一张插画，下面一段文字（文字由游戏显示，图里不要有字）。参考小王子游戏的章节页。
> 统一要求：画风 = 选定画风；尺寸 1536x1024；画面四周自然地淡出到深色（便于和黑色旁白页融合）；**堪萨斯的几页颜色要非常淡，接近褪色的灰褐色，只在多萝西和托托身上留一点点暖色**。角色设定用 `{DOROTHY}`、`{TOTO}`，叔叔婶婶只露背影。

### [ART-050] 旁白插画 · 开场 1
- 状态：待做
- 画风：选定画风
- 对应旁白：“多萝西住在堪萨斯大草原的正中央，和务农的亨利叔叔、农妇艾姆婶婶一起生活。”
- 输出文件：concept/ART-050_narr_intro1_v1.png
- 尺寸：1536x1024
- 提示词：

```text
A storybook page illustration: a tiny one-room farmhouse alone in the middle of the vast, perfectly flat gray Kansas prairie under an enormous pale sky, seen from far away. Small figures: Uncle Henry walking toward a little shed, Aunt Em at the door, both from behind; {DOROTHY} and {TOTO} tiny in the yard. Faded, almost colorless sepia-gray palette with only a faint warmth on the girl and her dog. Quiet, lonely, gentle. The edges of the picture fade softly into dark. No text. {STYLE}
```

- ChatGPT 备注：
  - ART-036：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B 并追加尺寸、留白及简化材质约束。单块方形木板活板门、两横撑和铁环完整可辨，无场景和其他物体；未画铰链，横撑在铁环同侧且突出表面，游戏安装需 Claude 确认，略有柔影；实际1254x1254。
  - ART-035：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B，追加尺寸、留白、哑光简化约束。单件双人床完整，铁制床头、旧灰被和双枕可辨，无其他物体；被子破洞和铁架球形装饰较多，纺织细节偏写实，实际1254x1254。
  - ART-034：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B 并追加尺寸、留白和哑光约束。v1 床下空间不清；v2 定向编辑抬高床架并缩短被角，床底开放区域清晰，建议用v2。单枕、薄床垫、拼布被和整床完整；床柱略装饰化，底部暗影较淡，不能从图准确判断40cm净高。两版均1254x1254。
- Claude 审核：

### [ART-051] 旁白插画 · 开场 2
- 状态：待做
- 画风：选定画风
- 对应旁白：“站在门口往外望，她看到的只有一望无际的灰色草原，四面八方都是。”
- 输出文件：concept/ART-051_narr_intro2_v1.png
- 尺寸：1536x1024
- 提示词：

```text
A storybook page illustration seen from inside the farmhouse: {DOROTHY} stands in the open doorway with her back to us, looking out at the endless flat gray prairie that reaches the horizon on every side; no trees, nothing at all out there. Soft daylight frames her silhouette. Faded, almost colorless sepia-gray palette with only a faint warmth on the girl. The edges of the picture fade softly into dark. No text. {STYLE}
```

- ChatGPT 备注：
  - ART-036：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B 并追加尺寸、留白及简化材质约束。单块方形木板活板门、两横撑和铁环完整可辨，无场景和其他物体；未画铰链，横撑在铁环同侧且突出表面，游戏安装需 Claude 确认，略有柔影；实际1254x1254。
  - ART-035：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B，追加尺寸、留白、哑光简化约束。单件双人床完整，铁制床头、旧灰被和双枕可辨，无其他物体；被子破洞和铁架球形装饰较多，纺织细节偏写实，实际1254x1254。
  - ART-034：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B 并追加尺寸、留白和哑光约束。v1 床下空间不清；v2 定向编辑抬高床架并缩短被角，床底开放区域清晰，建议用v2。单枕、薄床垫、拼布被和整床完整；床柱略装饰化，底部暗影较淡，不能从图准确判断40cm净高。两版均1254x1254。
- Claude 审核：

### [ART-052] 旁白插画 · 开场 3
- 状态：待做
- 画风：选定画风
- 对应旁白：“让多萝西笑起来、没有像周围一切那样变灰的，是托托。”
- 输出文件：concept/ART-052_narr_intro3_v1.png
- 尺寸：1536x1024
- 提示词：

```text
A storybook page illustration, close and tender: {DOROTHY} kneels on the gray prairie laughing as {TOTO} jumps up to lick her face. The whole world around them is faded gray, but a soft warm glow of real color surrounds just the two of them, as if their joy is the only color in Kansas. The edges of the picture fade softly into dark. No text. {STYLE}
```

- ChatGPT 备注：
  - ART-036：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B 并追加尺寸、留白及简化材质约束。单块方形木板活板门、两横撑和铁环完整可辨，无场景和其他物体；未画铰链，横撑在铁环同侧且突出表面，游戏安装需 Claude 确认，略有柔影；实际1254x1254。
  - ART-035：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B，追加尺寸、留白、哑光简化约束。单件双人床完整，铁制床头、旧灰被和双枕可辨，无其他物体；被子破洞和铁架球形装饰较多，纺织细节偏写实，实际1254x1254。
  - ART-034：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B 并追加尺寸、留白和哑光约束。v1 床下空间不清；v2 定向编辑抬高床架并缩短被角，床底开放区域清晰，建议用v2。单枕、薄床垫、拼布被和整床完整；床柱略装饰化，底部暗影较淡，不能从图准确判断40cm净高。两版均1254x1254。
- Claude 审核：

### [ART-053] 旁白插画 · 屋子升空
- 状态：待做
- 画风：选定画风
- 对应旁白：“屋子转了两三圈，慢慢地升上了天空。多萝西觉得自己好像坐在一只气球里。”
- 输出文件：concept/ART-053_narr_flight_v1.png
- 尺寸：1536x1024
- 提示词：

```text
A storybook page illustration: the small one-room farmhouse whirling slowly upward at the calm center of a gigantic gray cyclone, like a balloon rising, walls of swirling dust all around, one small lit window. Wonder more than terror. Gray storm palette with a single warm glow in the window. The edges of the picture fade softly into dark. No text. {STYLE}
```

- ChatGPT 备注：
  - ART-036：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B 并追加尺寸、留白及简化材质约束。单块方形木板活板门、两横撑和铁环完整可辨，无场景和其他物体；未画铰链，横撑在铁环同侧且突出表面，游戏安装需 Claude 确认，略有柔影；实际1254x1254。
  - ART-035：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B，追加尺寸、留白、哑光简化约束。单件双人床完整，铁制床头、旧灰被和双枕可辨，无其他物体；被子破洞和铁架球形装饰较多，纺织细节偏写实，实际1254x1254。
  - ART-034：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B 并追加尺寸、留白和哑光约束。v1 床下空间不清；v2 定向编辑抬高床架并缩短被角，床底开放区域清晰，建议用v2。单枕、薄床垫、拼布被和整床完整；床柱略装饰化，底部暗影较淡，不能从图准确判断40cm净高。两版均1254x1254。
- Claude 审核：

### [ART-054] 旁白插画 · 结尾 1
- 状态：待做
- 画风：选定画风
- 对应旁白：“风还在呼啸，可屋子只是轻轻地摇晃，就像摇篮里的婴儿被轻轻摇着。”
- 输出文件：concept/ART-054_narr_end1_v1.png
- 尺寸：1536x1024
- 提示词：

```text
A storybook page illustration inside the floating farmhouse: dim gray storm light at the small window, the room gently tilted as if rocking like a cradle, a chair floating slightly above the floor, {DOROTHY} lying down on her small bed hugging {TOTO}. Calm, safe, dreamy. Muted gray palette with soft warmth on the girl and the dog. The edges of the picture fade softly into dark. No text. {STYLE}
```

- ChatGPT 备注：
  - ART-036：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B 并追加尺寸、留白及简化材质约束。单块方形木板活板门、两横撑和铁环完整可辨，无场景和其他物体；未画铰链，横撑在铁环同侧且突出表面，游戏安装需 Claude 确认，略有柔影；实际1254x1254。
  - ART-035：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B，追加尺寸、留白、哑光简化约束。单件双人床完整，铁制床头、旧灰被和双枕可辨，无其他物体；被子破洞和铁架球形装饰较多，纺织细节偏写实，实际1254x1254。
  - ART-034：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B 并追加尺寸、留白和哑光约束。v1 床下空间不清；v2 定向编辑抬高床架并缩短被角，床底开放区域清晰，建议用v2。单枕、薄床垫、拼布被和整床完整；床柱略装饰化，底部暗影较淡，不能从图准确判断40cm净高。两版均1254x1254。
- Claude 审核：

### [ART-055] 旁白插画 · 结尾 2
- 状态：待做
- 画风：选定画风
- 对应旁白：“托托趴在她身边。不一会儿，多萝西就闭上眼睛，沉沉地睡着了。”
- 输出文件：concept/ART-055_narr_end2_v1.png
- 尺寸：1536x1024
- 提示词：

```text
A storybook page illustration, close-up: {DOROTHY} fast asleep on her small bed with a patchwork quilt, {TOTO} curled up beside her with his eyes closed, the storm only a soft gray blur through the window. Peaceful and tender. Muted palette with soft warmth on the girl and the dog. The edges of the picture fade softly into dark. No text. {STYLE}
```

- ChatGPT 备注：
  - ART-036：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B 并追加尺寸、留白及简化材质约束。单块方形木板活板门、两横撑和铁环完整可辨，无场景和其他物体；未画铰链，横撑在铁环同侧且突出表面，游戏安装需 Claude 确认，略有柔影；实际1254x1254。
  - ART-035：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B，追加尺寸、留白、哑光简化约束。单件双人床完整，铁制床头、旧灰被和双枕可辨，无其他物体；被子破洞和铁架球形装饰较多，纺织细节偏写实，实际1254x1254。
  - ART-034：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B 并追加尺寸、留白和哑光约束。v1 床下空间不清；v2 定向编辑抬高床架并缩短被角，床底开放区域清晰，建议用v2。单枕、薄床垫、拼布被和整床完整；床柱略装饰化，底部暗影较淡，不能从图准确判断40cm净高。两版均1254x1254。
- Claude 审核：

## C. 界面美术

### [ART-060] 旁白页纸张底图
- 状态：待做
- 画风：选定画风
- 用途：全屏旁白页的背景
- 输出文件：concept/ART-060_ui_narration_paper_v1.png
- 尺寸：1536x1024
- 提示词：

```text
A full-frame background for a storybook narration page in a video game: very dark warm charcoal paper with subtle fibers and a faint hand-made texture, a soft vignette toward the edges, slightly lighter in the center where text will sit. Completely empty: no text, no objects, no frame. {STYLE}
```

- ChatGPT 备注：
  - ART-036：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B 并追加尺寸、留白及简化材质约束。单块方形木板活板门、两横撑和铁环完整可辨，无场景和其他物体；未画铰链，横撑在铁环同侧且突出表面，游戏安装需 Claude 确认，略有柔影；实际1254x1254。
  - ART-035：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B，追加尺寸、留白、哑光简化约束。单件双人床完整，铁制床头、旧灰被和双枕可辨，无其他物体；被子破洞和铁架球形装饰较多，纺织细节偏写实，实际1254x1254。
  - ART-034：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B 并追加尺寸、留白和哑光约束。v1 床下空间不清；v2 定向编辑抬高床架并缩短被角，床底开放区域清晰，建议用v2。单枕、薄床垫、拼布被和整床完整；床柱略装饰化，底部暗影较淡，不能从图准确判断40cm净高。两版均1254x1254。
- Claude 审核：

### [ART-061] 标题装饰线
- 状态：待做
- 画风：选定画风
- 用途：章节标题上下的装饰线（游戏里用白色或金色显示）
- 输出文件：concept/ART-061_ui_ornament_v1.png
- 尺寸：1536x1024
- 提示词：

```text
A single elegant horizontal ornamental divider for a storybook title, thin hand-drawn line with a small central flourish inspired by 1900 book decorations, drawn in warm off-white on a pure black background, centered, generous empty space around it. No text. Simple and delicate.
```

- ChatGPT 备注：
  - ART-036：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B 并追加尺寸、留白及简化材质约束。单块方形木板活板门、两横撑和铁环完整可辨，无场景和其他物体；未画铰链，横撑在铁环同侧且突出表面，游戏安装需 Claude 确认，略有柔影；实际1254x1254。
  - ART-035：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B，追加尺寸、留白、哑光简化约束。单件双人床完整，铁制床头、旧灰被和双枕可辨，无其他物体；被子破洞和铁架球形装饰较多，纺织细节偏写实，实际1254x1254。
  - ART-034：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B 并追加尺寸、留白和哑光约束。v1 床下空间不清；v2 定向编辑抬高床架并缩短被角，床底开放区域清晰，建议用v2。单枕、薄床垫、拼布被和整床完整；床柱略装饰化，底部暗影较淡，不能从图准确判断40cm净高。两版均1254x1254。
- Claude 审核：

### [ART-062] 序章标题卡背景
- 状态：待做
- 画风：选定画风
- 用途：“序章 · 灰色的家”标题卡和章节地图上第 0 站的插图（标题文字由游戏显示）
- 输出文件：concept/ART-062_ui_prologue_card_v1.png
- 尺寸：1536x1024
- 提示词：

```text
A calm wide panorama of the flat gray Kansas prairie at dusk with the tiny one-room farmhouse small on the horizon and an enormous empty sky taking up the upper two thirds of the picture, leaving clear space for a title. Faded sepia-gray palette with one tiny warm light in the farmhouse window. No text. {STYLE}
```

- ChatGPT 备注：
  - ART-036：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B 并追加尺寸、留白及简化材质约束。单块方形木板活板门、两横撑和铁环完整可辨，无场景和其他物体；未画铰链，横撑在铁环同侧且突出表面，游戏安装需 Claude 确认，略有柔影；实际1254x1254。
  - ART-035：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B，追加尺寸、留白、哑光简化约束。单件双人床完整，铁制床头、旧灰被和双枕可辨，无其他物体；被子破洞和铁架球形装饰较多，纺织细节偏写实，实际1254x1254。
  - ART-034：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B 并追加尺寸、留白和哑光约束。v1 床下空间不清；v2 定向编辑抬高床架并缩短被角，床底开放区域清晰，建议用v2。单枕、薄床垫、拼布被和整床完整；床柱略装饰化，底部暗影较淡，不能从图准确判断40cm净高。两版均1254x1254。
- Claude 审核：

### [ART-063] F 键提示图标
- 状态：待做
- 画风：选定画风
- 用途：屏幕上的互动提示（“F 捡起树枝”前面的按键图）
- 输出文件：concept/ART-063_ui_key_f_v1.png
- 尺寸：1024x1024
- 提示词：

```text
A single keyboard key cap icon showing the letter F, soft rounded square, warm off-white with a gentle hand-painted storybook feel, subtle shadow inside the key only, centered on a plain flat background, large and clean, readable at small sizes.
```

- 备注：这是唯一允许图里出现字母的任务（只有一个字母 F）。
- ChatGPT 备注：
  - ART-036：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B 并追加尺寸、留白及简化材质约束。单块方形木板活板门、两横撑和铁环完整可辨，无场景和其他物体；未画铰链，横撑在铁环同侧且突出表面，游戏安装需 Claude 确认，略有柔影；实际1254x1254。
  - ART-035：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B，追加尺寸、留白、哑光简化约束。单件双人床完整，铁制床头、旧灰被和双枕可辨，无其他物体；被子破洞和铁架球形装饰较多，纺织细节偏写实，实际1254x1254。
  - ART-034：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B 并追加尺寸、留白和哑光约束。v1 床下空间不清；v2 定向编辑抬高床架并缩短被角，床底开放区域清晰，建议用v2。单枕、薄床垫、拼布被和整床完整；床柱略装饰化，底部暗影较淡，不能从图准确判断40cm净高。两版均1254x1254。
- Claude 审核：

## D. 文字校对

### [TXT-001] 序章中英文本校对
- 状态：待做
- 输入：`text/ch0_strings.md`（Claude 从游戏里导出的序章全部文字）
- 输出文件：text/TXT-001_ch0_review_v1.md
- 要做的事：逐条检查，写成一张表：`键 | 现在的中文 | 建议的中文 | 现在的英文 | 建议的英文 | 理由`。没有问题的条目写“保持”。
- 标准：
  - 标着“原著”的英文是 Baum 原文，**除非有错不要改**。
  - 中文要温柔、简洁、像绘本，适合 9 岁的孩子读，不要书面腔。
  - 中英意思要一致；`{0}` 这种占位符必须保留。
  - 提示词（UI）要短，按键永远是 F。
- ChatGPT 备注：
  - ART-036：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B 并追加尺寸、留白及简化材质约束。单块方形木板活板门、两横撑和铁环完整可辨，无场景和其他物体；未画铰链，横撑在铁环同侧且突出表面，游戏安装需 Claude 确认，略有柔影；实际1254x1254。
  - ART-035：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B，追加尺寸、留白、哑光简化约束。单件双人床完整，铁制床头、旧灰被和双枕可辨，无其他物体；被子破洞和铁架球形装饰较多，纺织细节偏写实，实际1254x1254。
  - ART-034：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B 并追加尺寸、留白和哑光约束。v1 床下空间不清；v2 定向编辑抬高床架并缩短被角，床底开放区域清晰，建议用v2。单枕、薄床垫、拼布被和整床完整；床柱略装饰化，底部暗影较淡，不能从图准确判断40cm净高。两版均1254x1254。
- Claude 审核：

## E. 音频清单

### [AUD-001] 序章音乐和音效清单
- 状态：待做
- 输出文件：audio/AUD-001_ch0_audio_brief_v1.md
- 要做的事：对照 `docs` 里的序章流程（见 `text/ch0_strings.md` 开头的流程摘要），列出序章需要的全部声音：
  - **音乐**：每段的用途、时长、能不能循环、情绪、乐器，以及一段可以直接给 AI 音乐工具用的英文提示词。
  - **音效**：名称、什么时候触发、时长、是否循环、英文提示词（给 AI 音效工具用）。至少包括：分层的风声（微风 / 起风 / 龙卷风）、草地和木地板的脚步声、托托的叫声（开心 / 害怕）、树枝落地、活板门开关、屋子嘎吱响、屋子落地的闷响、风铃般的“颜色透出来”提示音。
  - 不要用《Over the Rainbow》和任何 1939 年电影的音乐，它们不在序章里。
- ChatGPT 备注：
  - ART-036：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B 并追加尺寸、留白及简化材质约束。单块方形木板活板门、两横撑和铁环完整可辨，无场景和其他物体；未画铰链，横撑在铁环同侧且突出表面，游戏安装需 Claude 确认，略有柔影；实际1254x1254。
  - ART-035：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B，追加尺寸、留白、哑光简化约束。单件双人床完整，铁制床头、旧灰被和双枕可辨，无其他物体；被子破洞和铁架球形装饰较多，纺织细节偏写实，实际1254x1254。
  - ART-034：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B 并追加尺寸、留白和哑光约束。v1 床下空间不清；v2 定向编辑抬高床架并缩短被角，床底开放区域清晰，建议用v2。单枕、薄床垫、拼布被和整床完整；床柱略装饰化，底部暗影较淡，不能从图准确判断40cm净高。两版均1254x1254。
- Claude 审核：
