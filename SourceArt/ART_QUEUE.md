# 美术任务队列 / Art Request Queue

Claude 和 ChatGPT（Codex）共用的任务板。Claude 写需求和提示词，ChatGPT 出图，Claude 审核。
**ChatGPT 请先读 `TEAM.md`、`AGENTS.md` 和 `STYLE_GUIDE.md`。**

> **长期规矩（2026-11-08，用户 N-251 后）：「除非必要，不要再对普通的文字生成图像。」** 致谢、卡片、说明、界面文字都用 UI 字体打字；只有游戏标题这类真正需要的才下字图单，单子里写明为什么必要。已有的字图照用。

> **长期规矩（2026-11-04，用户）：每张画面图都要先拿一张游戏内截图，照它做艺术处理。** 没有截图的单不开工。

> ⚡ **当前优先（2026-10-24，用户决定）**：下一个任务先做 **ART-070 ~ ART-073 四张无缝贴图**（在阶段 4 · A），做完再回来继续剩下的道具（ART-037 起），然后是阶段 4 的其余任务。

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
| 1 · 角色 | ART-010 ~ ART-014 | 已出图，审核见各任务 |
| 2 · 场景 | ART-020 ~ ART-027 | 已出图，审核见各任务 |
| 3 · 道具 | ART-030 ~ ART-042 | 已出图，审核见各任务 |
| 4 · 序章收尾 | ART-050 ~ 073、TXT-001、AUD-001（插画、界面、贴图、文字校对、音频清单） | 全部已有产出，待最终审核 |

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
| ART-037 | 通过 | concept/ART-037_washbasin_v1.png | wooden washstand with an enamel dish tub and a tin pitcher |
| ART-038 | 通过 | concept/ART-038_bucket_v1.png | old wooden water bucket with iron bands and a rope handle |
| ART-039 | 通过 | concept/ART-039_oil_lamp_v1.png | tin kerosene oil lamp with a glass chimney |
| ART-040 | 通过 | concept/ART-040_stick_v1.png | short weathered wooden stick, slightly crooked, the kind a dog loves to fetch |
| ART-041 | 通过 | concept/ART-041_fence_v1.png | segment of weathered split-rail wooden fence with two posts |
| ART-042 | 通过 | concept/ART-042_water_pump_v1.png | old cast-iron hand water pump on a small wooden platform |

道具的 ChatGPT 备注和 Claude 审核写在下面，格式：`ART-0xx：备注内容`。

- ChatGPT 备注：
  - ART-042：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B，补充尺寸、完整入画、留白、无文字和哑光约束。单件铸铁手泵含把手、出水口和小木平台，完整可辨；平台被画成带短脚底座，绿色旧漆较显眼，游戏里可去饱和。实际1254x1254。
  - ART-041：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B，补充尺寸、完整入画、留白和哑光约束。单段两立柱、两横杆劈木栅栏完整，无地景或其他物体；木纹较密且有浅绿色旧斑，面数和纹理可在建模时简化。实际1254x1254。
  - ART-040：内置 image_gen（未提供模型版本）；按模板替换 OBJECT、STYLE B，追加尺寸、无文字、完整入画和哑光约束。单根微弯旧木棍完整，无额外物体；断口碎木和树皮略复杂，可在建模时简化圆润，右侧留白偏少。实际1254x1254。
  - ART-039：内置 image_gen（未提供模型版本）；按模板替换 OBJECT、STYLE B 并追加完整入画、尺寸、留白、简化材质。单件金属煤油灯完整，玻璃罩、灯芯和油箱可辨。生成成带提手和护架的提灯式，玻璃较浑浊，供审核；实际1254x1254。
  - ART-038：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B，补充尺寸、完整入画、留白和哑光约束。单木桶、双铁箍、绳提手和桶口清楚，无额外物体；绳子落在桶前，较细绳纹需建模简化。实际1254x1254。
  - ART-037：内置 image_gen（未提供模型版本）；按道具模板替换 OBJECT、STYLE B，追加尺寸、无文字、完整入画和简化材质约束。洗脸架、搪瓷盆和水壶完整，和碗柜灰蓝旧漆一致；车木腿偏装饰化，水壶表面更像搪瓷而非裸锡，实际1254x1254（请求1024x1024）。
  - ART-036：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B 并追加尺寸、留白及简化材质约束。单块方形木板活板门、两横撑和铁环完整可辨，无场景和其他物体；未画铰链，横撑在铁环同侧且突出表面，游戏安装需 Claude 确认，略有柔影；实际1254x1254。
  - ART-035：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B，追加尺寸、留白、哑光简化约束。单件双人床完整，铁制床头、旧灰被和双枕可辨，无其他物体；被子破洞和铁架球形装饰较多，纺织细节偏写实，实际1254x1254。
  - ART-034：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B 并追加尺寸、留白和哑光约束。v1 床下空间不清；v2 定向编辑抬高床架并缩短被角，床底开放区域清晰，建议用v2。单枕、薄床垫、拼布被和整床完整；床柱略装饰化，底部暗影较淡，不能从图准确判断40cm净高。两版均1254x1254。
  - ART-033：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B 并追加尺寸、留白、哑光约束。v1 靠背误成车木圆杆；v2 参考 v1 定向编辑为三根平直板条，去掉腿和横撑装饰环，建议用 v2。整椅完整、四脚可辨，无其他物体，木纹略密；两版均1254x1254。
  - ART-032：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B，追加尺寸、无文字、留白和哑光简化约束。单桌、四根直腿均可见，无其他物体，无明显投影；桌面和圆润边角清楚，左右留白仅约5%而非所请求10%，木色偏暖，实际1254x1254。
  - ART-031：内置 image_gen（未提供模型版本）；模板替换 OBJECT、STYLE B，追加尺寸、无文字、至少10%留白和哑光简化材质约束。整件碗柜和少量锡盘锡杯完整可见，褪色灰蓝漆；顶部曲线和侧边造型略装饰化，底部有轻微柔影，实际1254x1254（请求1024x1024）。
  - ART-030：内置 image_gen（未提供模型版本）；按道具模板替换 OBJECT、STYLE B，仅补尺寸和无文字/完整入画约束。单件铸铁炉、烟管、烤箱门和四脚完整，造型清楚；烟管顶部留白偏少、锈色较重，实际1254x1254（请求1024x1024）。
- Claude 审核：
  - ART-037：通过。灰蓝旧漆和碗柜是一套，搪瓷盆加水壶很有生活感。车木腿建模时做成直腿，更朴素。
  - ART-038：通过。木桶、两道铁箍、绳提手都清楚，比例对。
  - ART-039：通过（作材质参考）。画成了带提手的马灯，不是桌上的油灯。不用返工：桌上的油灯按任务描述在 Blender 里建，这张参考锡和玻璃的质感；马灯以后可以当亨利叔叔提的灯。
  - ART-040：通过。微弯的旧木棍正好，建模时把断口和树皮简化圆润。
  - ART-041：通过。两根立柱、两根劈开的横木，就是原著平原上的篱笆。绿斑在游戏里会去饱和。
  - ART-042：通过。铸铁手泵、出水口、木平台都清楚，造型可爱，适合建模。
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
| ART-070 | 通过 | concept/ART-070_tex_wall_planks_v1.png | horizontal weathered wooden wall planks with blistered, peeling paint faded to dusty gray-brown, a few nail heads |
| ART-071 | 通过 | concept/ART-071_tex_floorboards_v1.png | worn wooden floorboards seen straight from above, long planks, scuffs and dust, warm gray-brown |
| ART-072 | 通过 | concept/ART-072_tex_roof_shingles_v1.png | old wooden roof shingles in overlapping rows, sun-bleached and gray, a few cracked or missing pieces |
| ART-073 | 通过 | concept/ART-073_tex_prairie_earth_v1.png | sun-baked plowed Kansas prairie earth seen straight from above, gray with fine cracks and sparse dry grass stubble |

贴图提示词模板：

```text
Seamless tileable texture, [CONTENT], viewed straight on with no perspective, flat even lighting, no shadows, no text, edges wrap perfectly on all four sides. Hand-painted matte look matching: {STYLE}
```

- ChatGPT 贴图备注（2026-10-24）：
  - ART-070：内置 image_gen（未提供模型版本），按无缝模板替换 CONTENT 和 STYLE B，追加正视、无透视、无暗角、四边铺满、均匀光照约束。横向旧木板、剥落漆和钉头完整；实际1254x1254。尚未达到可确认的无缝标准：RGB边缘平均差（0～255）左右11.75、上下16.63，内部相邻像素基线X4.00/Y11.76；边缘明显较不连续，需Claude做拼接修复/平铺预览，勿直接当作无缝成品。状态已完成仅表示原图已生成待审核。
  - ART-071：同上工具与模板，磨旧长地板、灰褐色手绘质感，实际1254x1254；RGB边缘平均差左右5.44、上下16.91，内部基线X2.20/Y5.67，上下缝不连续，需Claude处理边缘后才能用于无缝平铺。状态已完成仅表示原图已生成待审核。
- Claude 贴图审核（2026-10-24）：
  - ART-070：通过。剥落的旧漆、钉头、木纹都很好，2×2 平铺看不出重复。接缝由 Claude 修好（缝两侧各 20 像素做了跨缝柔化，修后边缘差：左右 0.9、上下 1.9，低于图内相邻像素的差），缩到 1024，作为游戏贴图 `T_WallPlanks.png` 放进 Unity。原图保留不动。
  - ART-071：通过。错缝的长地板，颜色和磨损都对。接缝同样由 Claude 修好（修后左右 0.5、上下 1.1），作为 `T_Floor.png` 放进 Unity。
  - 以后的贴图（ART-072、073）照常画，接缝不用自己修，Claude 会统一处理；只要四边大致能接上就行。

- ChatGPT 贴图补充（2026-10-25）ART-072：内置 image_gen（未提供模型版本）；替换 CONTENT、STYLE B，增加铺满四边、无透视、均匀光照和尺寸约束。旧木瓦交叠、磨损及裂片清楚。实际1254x1254；LR/TB边缘差8.49/6.65，内部相邻基线X5.80/Y2.92。瓦下局部明暗略重，按Claude说明，接缝和尺寸由Claude统一处理。

- ChatGPT 贴图补充（2026-10-25）ART-073：内置 image_gen（未提供模型版本）；无缝模板替换 CONTENT、STYLE B，追加铺满、正俯视、均匀光照和尺寸约束。灰褐干裂土、短草茬清楚，局部土块略显碎石状、草茬略多。实际1254x1254；LR/TB边缘差15.20/18.93，内部相邻基线X9.85/Y9.82。接缝和尺寸按Claude说明统一处理，尚未声称无缝成品。

## B. 旁白插画（序章 6 页旁白，每页一张）

> 游戏里的旁白页是全屏的绘本页：上面一张插画，下面一段文字（文字由游戏显示，图里不要有字）。参考小王子游戏的章节页。
> 统一要求：画风 = 选定画风；尺寸 1536x1024；画面四周自然地淡出到深色（便于和黑色旁白页融合）；**堪萨斯的几页颜色要非常淡，接近褪色的灰褐色，只在多萝西和托托身上留一点点暖色**。角色设定用 `{DOROTHY}`、`{TOTO}`，叔叔婶婶只露背影。

### [ART-050] 旁白插画 · 开场 1
- 状态：已完成
- 画风：选定画风
- 对应旁白：“多萝西住在堪萨斯大草原的正中央，和务农的亨利叔叔、农妇艾姆婶婶一起生活。”
- 输出文件：concept/ART-050_narr_intro1_v1.png
- 尺寸：1536x1024
- 提示词：

```text
A storybook page illustration: a tiny one-room farmhouse alone in the middle of the vast, perfectly flat gray Kansas prairie under an enormous pale sky, seen from far away. Small figures: Uncle Henry walking toward a little shed, Aunt Em at the door, both from behind; {DOROTHY} and {TOTO} tiny in the yard. Faded, almost colorless sepia-gray palette with only a faint warmth on the girl and her dog. Quiet, lonely, gentle. The edges of the picture fade softly into dark. No text. {STYLE}
```

- ChatGPT 备注：内置 image_gen（未提供模型版本）；替换STYLE B、DOROTHY、TOTO，追加规则6、小屋定稿结构、暗色渐隐和尺寸约束，参考已通过角色与小屋。v1偏金黄；v2只修色彩为近灰褐环境，保留女孩少量暖色，建议v2。画面无树山、成人背影、长墙门正确；人物和小屋比原提示的远景更大，棚顶误为双坡，草较密，供审核。两版1536x1024。
- Claude 审核：

### [ART-051] 旁白插画 · 开场 2
- 状态：已完成
- 画风：选定画风
- 对应旁白：“站在门口往外望，她看到的只有一望无际的灰色草原，四面八方都是。”
- 输出文件：concept/ART-051_narr_intro2_v1.png
- 尺寸：1536x1024
- 提示词：

```text
A storybook page illustration seen from inside the farmhouse: {DOROTHY} stands in the open doorway with her back to us, looking out at the endless flat gray prairie that reaches the horizon on every side; no trees, nothing at all out there. Soft daylight frames her silhouette. Faded, almost colorless sepia-gray palette with only a faint warmth on the girl. The edges of the picture fade softly into dark. No text. {STYLE}
```

- ChatGPT 备注：内置 image_gen（未提供模型版本）；替换STYLE B、DOROTHY，追加规则6、小屋结构、灰褐色和暗边约束，参考角色与小屋。v1多出托托、箱子和挂衣，围裙背面错误；v2定向修正背面交叉细带，去狗、箱子、挂衣及门旁错误窗，建议v2。平原无树山、女孩背影和发结清楚；背部带子交叉不明显但无大围裙面，左右家具仅局部入画。两版1536x1024。
- Claude 审核：

### [ART-052] 旁白插画 · 开场 3
- 状态：已完成
- 画风：选定画风
- 对应旁白：“让多萝西笑起来、没有像周围一切那样变灰的，是托托。”
- 输出文件：concept/ART-052_narr_intro3_v1.png
- 尺寸：1536x1024
- 提示词：

```text
A storybook page illustration, close and tender: {DOROTHY} kneels on the gray prairie laughing as {TOTO} jumps up to lick her face. The whole world around them is faded gray, but a soft warm glow of real color surrounds just the two of them, as if their joy is the only color in Kansas. The edges of the picture fade softly into dark. No text. {STYLE}
```

- ChatGPT 备注：内置 image_gen（未提供模型版本）；替换STYLE B、DOROTHY、TOTO，追加规则6、暗边、灰褐环境和角色参考。v1多出错误带烟囱房屋，v2只移除背景建筑，保留人物动作和表情，建议v2。女孩跪姿、托托舔脸、灰色环境中暖色角色清楚；托托为直立倚靠而非完全跃起，暖色范围稍大，供审核。两版1536x1024。
- Claude 审核：

### [ART-053] 旁白插画 · 屋子升空
- 状态：已完成
- 画风：选定画风
- 对应旁白：“屋子转了两三圈，慢慢地升上了天空。多萝西觉得自己好像坐在一只气球里。”
- 输出文件：concept/ART-053_narr_flight_v1.png
- 尺寸：1536x1024
- 提示词：

```text
A storybook page illustration: the small one-room farmhouse whirling slowly upward at the calm center of a gigantic gray cyclone, like a balloon rising, walls of swirling dust all around, one small lit window. Wonder more than terror. Gray storm palette with a single warm glow in the window. The edges of the picture fade softly into dark. No text. {STYLE}
```

- ChatGPT 备注：内置 image_gen（未提供模型版本）；替换STYLE B，追加规则6、定稿小屋结构、低饱和灰褐色和暗边，参考ART-021 v2。完整小屋悬浮、长墙门与山墙暖窗正确，旋涡有环抱感，灰色世界内一点窗光；底部带少量土块和草根，碎屑稍多，供审核。1536x1024。
- Claude 审核：

### [ART-054] 旁白插画 · 结尾 1
- 状态：已完成
- 画风：选定画风
- 对应旁白：“风还在呼啸，可屋子只是轻轻地摇晃，就像摇篮里的婴儿被轻轻摇着。”
- 输出文件：concept/ART-054_narr_end1_v1.png
- 尺寸：1536x1024
- 提示词：

```text
A storybook page illustration inside the floating farmhouse: dim gray storm light at the small window, the room gently tilted as if rocking like a cradle, a chair floating slightly above the floor, {DOROTHY} lying down on her small bed hugging {TOTO}. Calm, safe, dreamy. Muted gray palette with soft warmth on the girl and the dog. The edges of the picture fade softly into dark. No text. {STYLE}
```

- ChatGPT 备注：内置 image_gen（未提供模型版本）；替换STYLE B、DOROTHY、TOTO，追加规则6、定稿结构、灰褐与暗边，参考角色、小床及室内布局。女孩躺床抱狗、椅子浮起、房间轻斜，风雨在窗外，气氛安静；只见部分室内，无法核对完整两床与活板门位置，角色暖色稍明显，供审核。1536x1024。
- Claude 审核：

### [ART-055] 旁白插画 · 结尾 2
- 状态：已完成
- 画风：选定画风
- 对应旁白：“托托趴在她身边。不一会儿，多萝西就闭上眼睛，沉沉地睡着了。”
- 输出文件：concept/ART-055_narr_end2_v1.png
- 尺寸：1536x1024
- 提示词：

```text
A storybook page illustration, close-up: {DOROTHY} fast asleep on her small bed with a patchwork quilt, {TOTO} curled up beside her with his eyes closed, the storm only a soft gray blur through the window. Peaceful and tender. Muted palette with soft warmth on the girl and the dog. The edges of the picture fade softly into dark. No text. {STYLE}
```

- ChatGPT 备注：内置 image_gen（未提供模型版本）；替换STYLE B、DOROTHY、TOTO，追加规则6、定稿结构、灰褐暗边及双眼闭合约束；参考已通过角色、小床和本批ART-054保持连续。女孩和狗均闭眼熟睡，拼布被与枕头一致，窗外风雨淡化。暖色仍略明显、背景家具虚化，贴近角色的近景会裁切床边，符合本任务用途。1536x1024。
- Claude 审核：

## C. 界面美术

### [ART-060] 旁白页纸张底图
- 状态：通过
- 画风：选定画风
- 用途：全屏旁白页的背景
- 输出文件：concept/ART-060_ui_narration_paper_v1.png
- 尺寸：1536x1024
- 提示词：

```text
A full-frame background for a storybook narration page in a video game: very dark warm charcoal paper with subtle fibers and a faint hand-made texture, a soft vignette toward the edges, slightly lighter in the center where text will sit. Completely empty: no text, no objects, no frame. {STYLE}
```

- ChatGPT 备注：内置image_gen（未提供具体模型版本）；替换STYLE B并补充尺寸、无文字水印约束。1536x1024，全幅空白纸纹、中心略亮、边缘渐暗，无物体边框。中心偏棕而非纯炭灰，纸纹局部稍重，需在实际旁白排版中核对阅读对比度。
- Claude 审核：

### [ART-061] 标题装饰线
- 状态：通过
- 画风：选定画风
- 用途：章节标题上下的装饰线（游戏里用白色或金色显示）
- 输出文件：concept/ART-061_ui_ornament_v1.png
- 尺寸：1536x1024
- 提示词：

```text
A single elegant horizontal ornamental divider for a storybook title, thin hand-drawn line with a small central flourish inspired by 1900 book decorations, drawn in warm off-white on a pure black background, centered, generous empty space around it. No text. Simple and delicate.
```

- ChatGPT 备注：内置image_gen（未提供模型版本）；原英文提示词仅补尺寸、无水印文字约束，未额外叠加3D画风以保持细线装饰。1536x1024，黑底米白单条水平装饰线、中央花饰、完整留白；花饰略繁复且线条偏细，游戏缩小时需核对清晰度。
- Claude 审核：

### [ART-062] 序章标题卡背景
- 状态：通过
- 画风：选定画风
- 用途：“序章 · 灰色的家”标题卡和章节地图上第 0 站的插图（标题文字由游戏显示）
- 输出文件：concept/ART-062_ui_prologue_card_v1.png
- 尺寸：1536x1024
- 提示词：

```text
A calm wide panorama of the flat gray Kansas prairie at dusk with the tiny one-room farmhouse small on the horizon and an enormous empty sky taking up the upper two thirds of the picture, leaving clear space for a title. Faded sepia-gray palette with one tiny warm light in the farmhouse window. No text. {STYLE}
```

- ChatGPT 备注：内置image_gen（未提供模型版本）；替换STYLE B，追加规则6、小屋定稿结构、低饱和及上方2/3留白约束，参考ART-021 v2只保持建筑。1536x1024，平原无树山，小屋与暖窗在下方，大片天空可放标题。地平线仍有淡金日落，窗外暖色不完全局限单窗，草偏多，供审核。
- Claude 审核：

### [ART-063] F 键提示图标
- 状态：通过
- 画风：选定画风
- 用途：屏幕上的互动提示（“F 捡起树枝”前面的按键图）
- 输出文件：concept/ART-063_ui_key_f_v1.png
- 尺寸：1024x1024
- 提示词：

```text
A single keyboard key cap icon showing the letter F, soft rounded square, warm off-white with a gentle hand-painted storybook feel, subtle shadow inside the key only, centered on a plain flat background, large and clean, readable at small sizes.
```

- 备注：这是唯一允许图里出现字母的任务（只有一个字母 F）。
- ChatGPT 备注：内置image_gen（未提供模型版本）；原提示仅补尺寸、单个大写F及无其他字符约束。仅含F，圆角米白键帽、字母对比清楚，符合本任务唯一文字例外。实际1254x1254（请求1024x1024），背景为不透明纯绿色，键帽外仍有轻微柔影，后续如需透明UI可由Claude处理；未冒称透明。
- Claude 审核：


## F. 主菜单 · 旅程地图（2026-10-25 新增）

主菜单仿照 littleprince.dev：一张旅程地图上，每一章是一个圆形小站，用金色点线（黄砖路）串起来。去过的站是彩色的，没去过的在游戏里自动变成淡淡的雾色剪影，所以每站只要一张彩色图。第 0 站用已经通过的 ART-062。

**圆形小站图的共同要求**：1024x1024；主体居中，四周留出约 15% 的边，游戏会把图裁成圆形；画面要简单、一眼能认出是哪一章；不要文字。

### [ART-080] 旅程地图底纸
- 状态：已完成
- 画风：选定画风
- 用途：主菜单“旅程”页的全屏底图，小站、点线和文字都由游戏叠上去
- 输出文件：concept/ART-080_ui_journey_paper_v1.png
- 尺寸：1536x1024
- 提示词：

```text
A full-frame background for a storybook journey map page in a video game: warm aged parchment paper, soft cream and pale honey tones, gentle watercolor stains and a very faint hand-drawn texture of a few soft decorative swirls (no roads, no places, no compass), torn soft edges fading into a deep night-blue border with a few tiny stars, like a page from an old picture book laid on a night sky. Completely empty in the middle: no text, no objects, no icons. {STYLE}
```

- 备注：中间要留白给 9 个小站和右侧的章节名。纸是浅色的（现在的旁白纸太深，深色墨水字看不清）。

### [ART-081] 小站 · 第一章 奥兹国的第一天
- 状态：v2 通过并已接入（2026-10-27 晚：朴素银色平底鞋，无蝴蝶结无高跟；地图第一站换上 v2）
- ChatGPT 备注（2026-10-27）：推荐 `concept/ART-081_node_first_day_v2.png`，1254×1254，内置 image_gen 参考v1局部编辑。已去掉鞋面蝴蝶结、亮片和高跟，改朴素柔银平底鞋；构图和场景保持，花草细节有少量生成变化。原v1保留。
- 画风：选定画风
- 输出文件：concept/ART-081_node_first_day_v1.png
- 尺寸：1024x1024
- 提示词：

```text
A small round vignette illustration: the gray one-room Kansas farmhouse sitting on soft green grass in a sunny, colorful country of flowers and fruit trees, a pair of shining silver shoes on the grass in front of it, a little blue Munchkin house with a domed roof in the distance. Subject centered, simple and readable at small size, soft empty edges. No people. No text. {STYLE}
```

### [ART-082] 小站 · 第二章 稻草人
- 状态：已完成
- 画风：选定画风
- 输出文件：concept/ART-082_node_scarecrow_v1.png
- 尺寸：1024x1024
- 提示词：

```text
A small round vignette illustration: a friendly Scarecrow stuffed with straw, wearing an old pointed blue Munchkin hat, propped on a pole above a field of tall corn, a painted face with a gentle smile, a crow perched nearby. Subject centered, simple and readable at small size, soft empty edges. No text. {STYLE}
```

### [ART-083] 小站 · 第三章 铁皮人
- 状态：已完成
- 画风：选定画风
- 输出文件：concept/ART-083_node_tin_woodman_v1.png
- 尺寸：1024x1024
- 提示词：

```text
A small round vignette illustration: a man made entirely of tin standing rusted still in a quiet green forest, holding an axe raised in both hands, an oil can on the ground beside a tree stump. Subject centered, simple and readable at small size, soft empty edges. No text. {STYLE}
```

### [ART-084] 小站 · 第四章 胆小的狮子
- 状态：已完成
- 画风：选定画风
- 输出文件：concept/ART-084_node_cowardly_lion_v1.png
- 尺寸：1024x1024
- 提示词：

```text
A small round vignette illustration: a big shaggy Lion with a great mane sitting on a forest path, rubbing his nose with his paw and looking shy and sad, a yellow brick road under him. Subject centered, simple and readable at small size, soft empty edges. No text. {STYLE}
```

### [ART-085] 小站 · 第五章 罂粟花田
- 状态：已完成
- 画风：选定画风
- 输出文件：concept/ART-085_node_poppies_v1.png
- 尺寸：1024x1024
- 提示词：

```text
A small round vignette illustration: a great meadow of bright scarlet poppies under a soft dreamy sky, a few field mice running through the flowers, a gentle river at the edge. Subject centered, simple and readable at small size, soft empty edges. No people. No text. {STYLE}
```

### [ART-086] 小站 · 第六章 翡翠城
- 状态：已完成
- 画风：选定画风
- 输出文件：concept/ART-086_node_emerald_city_v1.png
- 尺寸：1024x1024
- 提示词：

```text
A small round vignette illustration: the glowing green Emerald City seen from the end of a yellow brick road, tall green towers and a great green wall studded with emeralds, a pair of green spectacles lying on the road in front. Subject centered, simple and readable at small size, soft empty edges. No people. No text. {STYLE}
```

### [ART-087] 小站 · 第七章 西方的坏女巫
- 状态：已完成
- 画风：选定画风
- 输出文件：concept/ART-087_node_west_witch_v1.png
- 尺寸：1024x1024
- 提示词：

```text
A small round vignette illustration: a gloomy yellow castle in the Winkie country of the West under a stormy sky, a few Winged Monkeys flying around its towers, an old wooden bucket of water in the foreground. Not frightening for children. No people. No text. {STYLE}
```

- 备注：原著里女巫的城堡在西方的温基国，主色是黄色；不要电影里的绿皮肤女巫形象。

### [ART-088] 小站 · 第八章 回家
- 状态：通过（2026-10-27 夜）
- Claude 审核（2026-10-27 夜，美术流水线会话）：v2 通过：平底、无蝴蝶结、无高跟，日出反光可接受。已接进地图（MenuUi k_MapArt 改用 v2）。
- ChatGPT 备注（2026-10-27）：推荐 `concept/ART-088_node_home_v2.png`，1254×1254，内置 image_gen 参考v1局部编辑。鞋面蝴蝶结与高跟已去掉，改平底便鞋，保留日出和农舍构图；金色日出反光较强、鞋面仍有细小皮革/银色纹理，不是亮片装饰，待Claude审核。原v1保留。
- 画风：选定画风
- 输出文件：concept/ART-088_node_home_v1.png
- 尺寸：1024x1024
- 提示词：

```text
A small round vignette illustration: a pair of shining silver shoes, heels together, resting on the flat Kansas prairie at sunrise, a small new farmhouse on the horizon with a warm light in its window. Hopeful and warm. No people. No text. {STYLE}
```

- 备注：原著结尾亨利叔叔盖了一间新农舍，鞋子在飞回来的路上掉了，所以这张只是“回家”的象征图。

## D. 文字校对

### [TXT-001] 序章中英文本校对
- 状态：通过
- 输入：`text/ch0_strings.md`（Claude 从游戏里导出的序章全部文字）
- 输出文件：text/TXT-001_ch0_review_v1.md
- 要做的事：逐条检查，写成一张表：`键 | 现在的中文 | 建议的中文 | 现在的英文 | 建议的英文 | 理由`。没有问题的条目写“保持”。
- 标准：
  - 标着“原著”的英文是 Baum 原文，**除非有错不要改**。
  - 中文要温柔、简洁、像绘本，适合 9 岁的孩子读，不要书面腔。
  - 中英意思要一致；`{0}` 这种占位符必须保留。
  - 提示词（UI）要短，按键永远是 F。
- ChatGPT 备注：已逐条校对全部37键，9条修改建议、其余保持；6条标记原著的英文全部保留，F/Space/Shift/WASD和{0}保留。输出text/TXT-001_ch0_review_v1.md，未修改输入或Unity字符串。建议ch0_end_1中英成对替换，UI提示需实际排版核对。
- Claude 审核：

## E. 音频清单

### [AUD-001] 序章音乐和音效清单
- 状态：通过
- 输出文件：audio/AUD-001_ch0_audio_brief_v1.md
- 要做的事：对照 `docs` 里的序章流程（见 `text/ch0_strings.md` 开头的流程摘要），列出序章需要的全部声音：
  - **音乐**：每段的用途、时长、能不能循环、情绪、乐器，以及一段可以直接给 AI 音乐工具用的英文提示词。
  - **音效**：名称、什么时候触发、时长、是否循环、英文提示词（给 AI 音效工具用）。至少包括：分层的风声（微风 / 起风 / 龙卷风）、草地和木地板的脚步声、托托的叫声（开心 / 害怕）、树枝落地、活板门开关、屋子嘎吱响、屋子落地的闷响、风铃般的“颜色透出来”提示音。
  - 不要用《Over the Rainbow》和任何 1939 年电影的音乐，它们不在序章里。
- ChatGPT 备注：已按七步序章流程完成6段音乐和31类环境/音效/UI提示清单，含触发时机、时长、循环、英文生成提示词及交付验收。覆盖分层风声、两种地面脚步、托托开心/害怕叫声、树枝落地、活板门、木屋、落地闷响、色彩风铃提示。明确不使用电影歌曲；输出audio/AUD-001_ch0_audio_brief_v1.md，仅需求文档，未声称生成音频。
- Claude 审核：

- Claude 贴图审核（2026-10-25）：
  - ART-072：通过。重叠的旧木瓦、晒白的灰色、几块翘起和缺口都很好，2×2 平铺看不出重复。Claude 修接缝后作为 `T_RoofShingles.png` 用在小屋屋顶。
  - ART-073：通过。干裂的土地和稀疏的枯草茬，正是原著里“被太阳烤成灰色的平原”。接缝差比较大（15/18），Claude 修好后作为 `T_PrairieEarth.png` 铺在地面。

## G. 用户直接委托 · 主菜单背景（2026-10-25）

### [ART-090] 四位伙伴走向翡翠城 · 16:9 主菜单背景
- 状态：通过
- 画风：选定画风 STYLE B
- 输出文件：concept/ART-090_ui_title_yellow_brick_road_v1.png
- 用户要求：四位核心主角走在黄砖路上，右侧为奥兹城；按16:9横屏及用户截图的右侧标题、按钮位置设计，保留可读区域；只生成背景，不烧录文字或按钮。
- ChatGPT 备注：用户本轮指定先制作这一张，其他地图待做项暂不扩展。内置image_gen生成v1，并定向简化右侧按钮区域得到v2，建议v2。四位主角左侧背影、翡翠城右侧远景、无文字按钮。实际像素见concept/ART-090_generation_notes_v1.md；生成器未提供具体模型版本。多萝西发结仍略有蝴蝶结形状；画面细节偏丰富，需实际UI叠加验证。未修改Unity。
- Claude 审核：通过 v2（2026-10-25），作为 `UI_MenuBackground.png` 用在主菜单标题页，Cover 裁切。标题和按钮的留白位置很好。下次画多萝西：头发用普通布条扎，不要蝴蝶结（太像 1939 年电影）。

### [ART-091] 绿野仙踪 · 翡翠绿透明标题字
- 状态：通过
- 来源：2026-10-25用户直接委托，优先制作此张。
- 输出文件：concept/ART-091_title_emerald_chinese_v1.png
- 要求：仅“绿野仙踪”四个简体中文字；翡翠绿色；参考复古美国魔法题材装饰字体气质并转化为中文；两行两列，上排绿野、下排仙踪；真实透明背景；用于首页标题/点击入口，不画按钮。
- ChatGPT 备注：内置image_gen；实际1254×1254、32位ARGB。已遍历全部像素验证透明通道，756076个像素alpha=0，非黑底。四字可辨，翡翠切面和金色细边；字形装饰较强，少量边缘辉光，小尺寸清晰度需UI核对。提示词与检查见concept/ART-091_generation_notes_v1.md。未修改Unity。
- Claude 审核：通过（2026-10-25）。透明通道干净，四字清楚。Claude 裁掉多余透明边后作为 `UI_Logo_zh.png` 放在标题天空里，并设为可点击开始。

### [ART-092–096] 中英文透明菜单字图
- 状态：部分完成（ART-092/093/095/096已完成；ART-094生成被系统拦截，未产出）
- 用户直接委托：沿用ART-091翡翠绿金边透明字风格，分别生成开始旅程、设置、THE WIZARD OF OZ、Start、Settings五张独立PNG。
- 输出：concept/ART-092_button_start_zh_v1.png；concept/ART-093_button_settings_zh_v1.png；concept/ART-094_title_emerald_en_v1.png；concept/ART-095_button_start_en_v1.png；concept/ART-096_button_settings_en_v1.png。
- 要求：按钮文字单行，英文标题两行；只有文字、真实透明背景，无面板；用户本次明确授权文字与英文版。
- ChatGPT 备注：英文开始文字已按用户修正为Start。四张完成图均保存，32位ARGB且四角alpha=0；实际尺寸、提示词和局限见concept/ART-092-096_generation_notes_v1.md。英文标题两次被生成系统拦截，第二次已使用原创简洁描述，仍未产出；不能按已完成交接。未改Unity。
- Claude 审核：

### [ART-092 ~ 098（GPT 编号）] 用户直接委托 · 按钮字和英文标题
- 状态：通过
- 文件：`ART-092_button_start_zh_v1.png`、`ART-093_button_settings_zh_v1.png`、`ART-095_button_start_en_v1.png`、`ART-096_button_settings_en_v1.png`、`ART-097_title_the_wizard_en_v1.png`、`ART-098_title_of_oz_en_v1.png`；接入用的统一 256 高版本在 `concept/lettering/`。ART-094（整张英文标题）被生成工具拦截，改由 097 + 098 两张完成。
- Claude 审核：通过（2026-10-25）。097 + 098 拼成 `UI_Logo_en.png`；按钮字按 `LT_*` 文件名接入。注意：这几个编号和 H、I 节原来的任务撞了，H、I 节已改号为 ART-100 ~ 105 和 ART-110。

## H. 主菜单美化 · 第二批（2026-10-25，Claude；原编号 092~097，因与 G 节冲突改为 100~105）

**这一节是带文字的例外**：标题字、章节名只能出现任务里写的字，别的字一个都不要。所有图都要**真实透明背景**（RGBA，不是黑底或棋盘格），像 ART-091 一样。风格统一参考 ART-091：翡翠绿切面宝石感、金色细边、复古美式魔法戏剧装饰字的气质，但是原创，不仿任何电影或音乐剧的标志。

### [ART-100] 英文标题字 The Wonderful Wizard of Oz（已取消）
- 状态：取消（GPT 的 ART-097 + ART-098 已完成英文标题，Claude 拼成 UI_Logo_en.png）
- 用途：英文界面的主菜单标题（中文界面用 ART-091）
- 输出文件：concept/ART-092_title_emerald_english_v1.png
- 尺寸：2048x1024 左右（横向），透明背景
- 提示词：

```text
Isolated English title lettering for a storybook video game main menu, genuine transparent RGBA background. EXACT text in three lines, centered: "The Wonderful" (smaller, top) / "Wizard" (largest, middle) / "of Oz" (medium, bottom). Original custom display lettering inspired by early twentieth-century American theatrical fantasy title design and vintage Art Deco storybook lettering: elegant flared serifs, sweeping curved terminals, slightly pointed magical tips. Lettering is luminous emerald green with jade highlights and deep forest-green shading, shallow jewel-like bevel facets inside the strokes and a fine gold rim, matching a companion Chinese title made of faceted emerald letters with gold edges. Readable over a warm golden landscape. ONLY these words, correct spelling, no other text, no castle, stars, border, badge, plaque or background shape. Clean alpha edges, no watermark. Not copying any existing film or musical logo.
```

### [ART-101] 序章标题字「灰色的家」
- 状态：已完成
- 用途：序章标题卡上的章节名（现在是普通字体）
- 输出文件：concept/ART-101_title_gray_house_zh_v1.png
- 尺寸：2048x768 左右（横向），透明背景
- 提示词：

```text
Isolated Simplified Chinese title lettering, genuine transparent RGBA background. EXACT text on one line: 灰色的家 (four characters, read left to right). Custom storybook display lettering in the same family as an ornate emerald-green Chinese game title, but this chapter is gray Kansas: the letters are weathered silver-gray painted wood with faint dusty grain, a fine pale gold rim, soft shallow bevel, quiet and a little melancholy, gentle and warm rather than scary. Correct Simplified Chinese strokes, no substitutions or missing radicals. ONLY these four characters, no other text, no border, plaque or background. Clean alpha edges, no watermark.
```

### [ART-102] 序章标题字 The Gray House
- 状态：已完成
- 用途：英文界面的序章标题卡
- 输出文件：concept/ART-102_title_gray_house_en_v1.png
- 尺寸：2048x768 左右（横向），透明背景
- 提示词：

```text
Isolated English title lettering, genuine transparent RGBA background. EXACT text on one line: "The Gray House". Same lettering family as an ornate emerald storybook game title, but in weathered silver-gray painted wood with faint dusty grain, a fine pale gold rim and a soft shallow bevel; quiet, gentle, a little melancholy. ONLY these words, correct spelling, no border, plaque or background. Clean alpha edges, no watermark.
```

### [ART-103] 菜单按钮底板
- 状态：已完成
- ChatGPT 备注：内置image_gen，模型版本未提供。真实RGBA透明外部、无文字；翡翠玻璃长底板、金边及左右宝石。请求4:1但原生画布不是4:1，接入请裁透明边并按可见主体等比摆放；深绿艺术字叠在深绿底板上需实际对比验收。提示词及局限见concept/ART-103-104_generation_notes_v1.md。
- 用途：「开始旅程」「设置」「继续」等按钮的底板，文字由游戏叠上去
- 输出文件：concept/ART-103_ui_button_plate_v1.png
- 尺寸：2048x512（4:1 横向），透明背景
- 提示词：

```text
A single horizontal ornamental button plate for a storybook video game menu, genuine transparent RGBA background, 4:1 shape. A soft translucent deep emerald-green glass panel with gently rounded ends, framed by a thin hand-drawn gold filigree line with tiny curled flourishes at the left and right ends and a small diamond-shaped emerald accent at each end. The middle is calm and slightly darker so light text can sit on it. Elegant, delicate, not heavy or bulky. No text, no letters, no icons. Clean alpha edges, no watermark.
```

### [ART-104] 设置面板底板
- 状态：已完成
- ChatGPT 备注：内置image_gen，模型版本未提供。蓝绿纸纹柔边、细金花饰、大面积空白、真实透明外部，无文字或控件。纸纹比提示预期略重，需UI叠加检查。提示词及局限见concept/ART-103-104_generation_notes_v1.md。未改Unity。
- 用途：设置页、暂停菜单的面板背景，文字和滑块由游戏叠上去
- 输出文件：concept/ART-104_ui_settings_panel_v1.png
- 尺寸：1536x1152（4:3），透明背景
- 提示词：

```text
A storybook menu panel background for a video game settings page, genuine transparent RGBA background. A softly glowing panel of dark warm night-blue and deep emerald watercolor paper with gently feathered edges that fade into transparency (no hard rectangle, no sharp corners), a delicate thin gold filigree border inset from the edge with small flourishes at the four corners and at the top center. The large inner area is calm, even and empty for rows of text and sliders. No text, no icons, no buttons. Clean alpha, no watermark.
```

### [ART-105] 滑块圆钮
- 状态：已完成（复用 ART-100_slider_silver_handle_v1.png；未另生成）
- 用途：设置页音量、灵敏度滑块上可以拖动的圆钮
- 输出文件：concept/ART-105_ui_slider_knob_v1.png
- 尺寸：512x512，透明背景
- 提示词：

```text
A single small round faceted emerald gemstone set in a thin gold bezel, seen from straight ahead, centered, for use as a slider knob in a storybook game menu. Bright jade highlights, soft inner glow, clean silhouette readable at 32 pixels. Genuine transparent RGBA background, nothing else in the image, no text, no watermark.
```

## I. 菜单字图包（2026-10-25，Claude；原编号 098，改为 ART-110）

### [ART-110] 菜单、设置、暂停菜单、地图章节名 · 艺术字图包
- 状态：已完成（2026-10-26本轮补齐36张章节序号/章名；menu_locked仍取消；待审核）
- ChatGPT 备注：按用户确认范围完成46个中英菜单/设置/暂停/语言/跳过字图，另复用设置字图交付pause_settings中英2个别名。全部高256、RGBA透明。关旧版缺一横，推荐LT_set_off_zh_v2.png；地图旧版误繁体，推荐LT_pause_map_zh_v2.png。原版保留不可用，两处v2须Claude显式替换。50张PNG含48张推荐/别名与2张被替代旧图。完整提示词、源图、推荐映射见concept/lettering/manifest.json；尺寸检查见qa_dimensions.json。用户文案Start、Follow the Yellow Brick Road、SFX、暂停/Pause、地图/Map已采用。menu_locked不生成；章节相关表行仅留记录，不是本轮待办。章节原著核对见text/chapter_english_review_20261025_v1.md。未改Unity。
- 用途：游戏会用这些图**替换**按钮、设置项、地图章节名的普通文字。中文界面用 `_zh`，英文界面用 `_en`。
- 输出文件夹：`concept/lettering/`（新建）。文件名**必须**照下表，Claude 会按文件名自动接入，不用再告诉 Claude 哪张是哪张。
- 规格（每一张都一样）：
  - 真实透明背景 RGBA PNG，像 ART-091 一样（不是黑底、白底或棋盘格）。
  - **只有一行字**，字的上下左右各留约 6% 透明边；高度统一 **256 像素**，宽度随字数（例如「设置」约 520×256，“Mouse Sensitivity”约 1900×256）。
  - 风格统一照 ART-091：翡翠绿切面宝石字、金色细边、复古美式魔法戏剧装饰字的气质（原创，不仿任何电影或音乐剧标志）。字形可以比 ART-091 朴素一点，小尺寸（游戏里约 40～70 像素高）也要清楚。
  - 在字的 alpha 里自带一圈很淡的深色柔和外影，这样放在浅色的主菜单背景和深色的设置面板上都看得清。
  - 只画表里那几个字，标点、空格照抄；不要别的字、不要底板、不要图标。
- 同一批里风格、粗细、颜色、金边宽度要一致，看起来是同一套字。
- 做完一部分就可以先交，交的时候在 CHANNEL.md 写清已经做完哪些 key。

| key | 中文 | English | 中文文件 | 英文文件 |
|---|---|---|---|---|
| `menu_start` | 开始旅程 | Start | `LT_menu_start_zh.png` | `LT_menu_start_en.png` |
| `menu_settings` | 设置 | Settings | `LT_menu_settings_zh.png` | `LT_menu_settings_en.png` |
| `menu_back` | 返回 | Back | `LT_menu_back_zh.png` | `LT_menu_back_en.png` |
| `menu_map` | 旅程 | The Journey | `LT_menu_map_zh.png` | `LT_menu_map_en.png` |
| `menu_go` | 出发 | Set Out | `LT_menu_go_zh.png` | `LT_menu_go_en.png` |
| `menu_coming` | 敬请期待 | Coming Soon | `LT_menu_coming_zh.png` | `LT_menu_coming_en.png` |
| `menu_locked` | 先走完上一段路 | Finish the road before this one | `LT_menu_locked_zh.png` | `LT_menu_locked_en.png` |
| `menu_subtitle` | 黄砖路之旅 | Follow the Yellow Brick Road | `LT_menu_subtitle_zh.png` | `LT_menu_subtitle_en.png` |
| `set_language` | 语言 | Language | `LT_set_language_zh.png` | `LT_set_language_en.png` |
| `set_master` | 总音量 | Volume | `LT_set_master_zh.png` | `LT_set_master_en.png` |
| `set_music` | 音乐 | Music | `LT_set_music_zh.png` | `LT_set_music_en.png` |
| `set_sfx` | 音效 | SFX | `LT_set_sfx_zh.png` | `LT_set_sfx_en.png` |
| `set_look` | 鼠标灵敏度 | Mouse Sensitivity | `LT_set_look_zh.png` | `LT_set_look_en.png` |
| `set_invert` | 上下视角反转 | Invert Up / Down | `LT_set_invert_zh.png` | `LT_set_invert_en.png` |
| `set_quality` | 画质 | Graphics | `LT_set_quality_zh.png` | `LT_set_quality_en.png` |
| `set_quality_smooth` | 流畅 | Smooth | `LT_set_quality_smooth_zh.png` | `LT_set_quality_smooth_en.png` |
| `set_quality_fine` | 精致 | Detailed | `LT_set_quality_fine_zh.png` | `LT_set_quality_fine_en.png` |
| `set_on` | 开 | On | `LT_set_on_zh.png` | `LT_set_on_en.png` |
| `set_off` | 关 | Off | `LT_set_off_zh.png` | `LT_set_off_en.png` |
| `pause_title` | 暂停 | Pause | `LT_pause_title_zh.png` | `LT_pause_title_en.png` |
| `pause_resume` | 继续 | Resume | `LT_pause_resume_zh.png` | `LT_pause_resume_en.png` |
| `pause_map` | 地图 | Map | `LT_pause_map_zh.png` | `LT_pause_map_en.png` |
| `ui_skip` | 跳过 | Skip | `LT_ui_skip_zh.png` | `LT_ui_skip_en.png` |
| `ch_number_0` | 序章 | Prologue | `LT_ch_number_0_zh.png` | `LT_ch_number_0_en.png` |
| `ch_number_1` | 第一章 | Chapter One | `LT_ch_number_1_zh.png` | `LT_ch_number_1_en.png` |
| `ch_number_2` | 第二章 | Chapter Two | `LT_ch_number_2_zh.png` | `LT_ch_number_2_en.png` |
| `ch_number_3` | 第三章 | Chapter Three | `LT_ch_number_3_zh.png` | `LT_ch_number_3_en.png` |
| `ch_number_4` | 第四章 | Chapter Four | `LT_ch_number_4_zh.png` | `LT_ch_number_4_en.png` |
| `ch_number_5` | 第五章 | Chapter Five | `LT_ch_number_5_zh.png` | `LT_ch_number_5_en.png` |
| `ch_number_6` | 第六章 | Chapter Six | `LT_ch_number_6_zh.png` | `LT_ch_number_6_en.png` |
| `ch_number_7` | 第七章 | Chapter Seven | `LT_ch_number_7_zh.png` | `LT_ch_number_7_en.png` |
| `ch_number_8` | 第八章 | Chapter Eight | `LT_ch_number_8_zh.png` | `LT_ch_number_8_en.png` |
| `ch_name_0` | 灰色的家 | The Gray House | `LT_ch_name_0_zh.png` | `LT_ch_name_0_en.png` |
| `ch_name_1` | 奥兹国的第一天 | The First Day in Oz | `LT_ch_name_1_zh.png` | `LT_ch_name_1_en.png` |
| `ch_name_2` | 稻草人 | The Scarecrow | `LT_ch_name_2_zh.png` | `LT_ch_name_2_en.png` |
| `ch_name_3` | 铁皮人 | The Tin Woodman | `LT_ch_name_3_zh.png` | `LT_ch_name_3_en.png` |
| `ch_name_4` | 胆小的狮子 | The Cowardly Lion | `LT_ch_name_4_zh.png` | `LT_ch_name_4_en.png` |
| `ch_name_5` | 罂粟花田 | The Field of Poppies | `LT_ch_name_5_zh.png` | `LT_ch_name_5_en.png` |
| `ch_name_6` | 翡翠城 | The Emerald City | `LT_ch_name_6_zh.png` | `LT_ch_name_6_en.png` |
| `ch_name_7` | 西方的坏女巫 | The Wicked Witch of the West | `LT_ch_name_7_zh.png` | `LT_ch_name_7_en.png` |
| `ch_name_8` | 回家 | Home Again | `LT_ch_name_8_zh.png` | `LT_ch_name_8_en.png` |
| `lang_zh` | 中文 | （同左，只做中文版） | `LT_lang_zh.png` | — |
| `lang_en` | （同右，只做英文版） | English | — | `LT_lang_en.png` |

### [ART-097/098] 英文标题拆分字图
- 状态：已完成
- 用户直接委托：将英文标题拆成独立的The Wizard与of Oz，两张透明图；更艺术化、自由排版，不要求规整矩形。
- 输出文件：concept/ART-097_title_the_wizard_en_v1.png；concept/ART-098_title_of_oz_en_v1.png。
- 风格：翡翠绿切面、细金边，保持与已有标题按钮协调；两部分可由Claude自由组合。
- ChatGPT 备注：两张均成功生成并保存；仅指定文字，拼写正确、完整入画。内置image_gen，具体模型版本未提供。透明通道及实际尺寸已检查，提示词与交接见concept/ART-097-098_generation_notes_v1.md。未修改Unity。
- Claude 审核：


### [ART-099/100] 翡翠音量滑轨与银色圆形拖动钮
- 状态：已完成
- 用户直接委托：按翡翠字风格生成两个可组合音量滑条素材，滑轨与圆形拖动钮分别输出，真实透明背景。
- 输出文件：concept/ART-099_slider_emerald_track_v1.png；concept/ART-100_slider_silver_handle_v1.png。
- 设计：细长圆端翡翠轨道配细金边；银色浅绿折光的圆形宝石拖动钮，呼应银鞋并区别绿色轨道。无文字和刻度，功能由Claude接入。
- ChatGPT 备注：内置image_gen；轨道2172×724，圆钮1254×1254，ARGB透明背景。已保存原图；需按可见轨道校准UI尺寸与端点。提示词及接入说明见concept/ART-099-101_generation_notes_v1.md。
- Claude 审核：

### [ART-101] 音量滑轨 · 空心金边
- 状态：已完成
- 最新用户修正（2026-10-26）：内部不是透明孔，应有不含翡翠的槽道底材。最新推荐输出为concept/ART-101_slider_recessed_gold_track_v3.png，金边深灰凹槽、外部透明，取代下方旧v1/v2建议；旧版本保留。接入层级和提示词见concept/ART-101_v3_recessed_notes.md。
- 用户追加要求：与ART-099同形同位置的空心轨道，只有金色外框，内部透明。接入时左侧翡翠填充、右侧空心，滑钮随数值移动。
- 输出文件：concept/ART-101_slider_hollow_gold_track_v1.png。
- ChatGPT 备注：参考099编辑生成v1/v2，实际2172×724，中心和角alpha=0。建议v1；预览红边检查最大alpha仅4/255，仍需游戏背景验证。需将翡翠填充限制于外框内侧并由滑钮遮住填充截断处，50%左实右空。未修改Unity，详细说明见concept/ART-099-101_generation_notes_v1.md。
- Claude 审核：

## J. 第一章 · 奥兹国的第一天（2026-10-26，Claude）

剧本已定稿：`docs/chapters/ch1_first_day_in_oz.md`（PR #1）。第一章场景已经搭好，现在用的是占位：黄色带子当黄砖路、胶囊当女巫和芒奇金人。下面这些图到了就能直接换上。**画面颜色正常、明亮**，和序章的灰色形成对比。只依据 1900 年原著和 Denslow，不画任何 1939 年电影元素（没有红宝石鞋、没有格琳达的粉裙和皇冠、没有螺旋形的黄砖路起点）。

### [ART-120] 第一章旁白插画（5 张）
- 状态：已完成
- 画风：选定画风
- 用途：第一章的旁白页，全屏显示（同序章 ART-050 ~ 055 的做法），四周淡出到深色，图里没有文字
- 尺寸：1536x1024
- 输出文件（文件名照写，Claude 按名字接入）：
  - concept/ART-120a_ch1_intro_v1.png
  - concept/ART-120b_ch1_kiss_mark_v1.png
  - concept/ART-120c_ch1_end1_v1.png
  - concept/ART-120d_ch1_end2_v1.png
  - concept/ART-120e_ch1_end3_v1.png
- ChatGPT 备注：5张均出v1/v2，推荐a～e全部v2，实际均1536×1024，内置image_gen。a修托托门边回望；b修门外奥兹草地；c去掉误加的翡翠城；d修为五位提琴手、平底银鞋；e去掉帽后错误粉色发带。提示词见concept/ART-120-126_generation_prompts_v1.md，逐图自查与路径见delivery_manifest。局部室内门窗位置并非完整建筑定位图；叙事图边缘暗淡较柔、环境偏暖，供Claude审核。未改Unity。
- 提示词（每张一段，`{DOROTHY}` 用 STYLE_GUIDE 里的多萝西设定；`{DOROTHY_OZ}` = 同一个多萝西，换上洗得有点褪色的蓝白小格子布裙、粉色遮阳帽、银色便鞋，头发用普通布条扎起来，**不要蝴蝶结、不要辫子**）：

```text
a) The same faded gray one-room cabin after the cyclone, a single bright golden shaft of sunshine pouring through the small gable window and flooding the room, the only warm color in the gray; {DOROTHY} just sitting up in her small bed, {TOTO} at the closed door looking back at her. {STYLE}

b) Close view: {DOROTHY} bending over the enamel washbasin on the old wooden washstand, her face reflected in the water with a small round softly glowing mark in the middle of her forehead, one hand touching her forehead in wonder, {TOTO} with his paws up on the washstand looking up at her. Warm morning light, the cabin now in its real faded colours. {STYLE}

c) A sunny yellow brick road winding between neat pale-blue fences and rich fields of grain and vegetables, a round blue house with a big dome roof beside it, a few small Munchkins in blue pointed hats with tiny bells round the brim bowing low at their door; {DOROTHY_OZ} with a small covered basket and {TOTO} walking along the road. {STYLE}

d) Golden evening on the green lawn before a larger round blue domed house: Munchkin men and women dancing, five little fiddlers playing, a long table loaded with fruits, nuts, pies and cakes; {DOROTHY_OZ} watching from a settee with {TOTO} at her feet. {STYLE}

e) From behind, in fresh morning light: {DOROTHY_OZ} with her basket and {TOTO} trotting beside her, walking away along the yellow brick road between blue fences, small Munchkins waving from a gate behind them. {STYLE}
```

### [ART-121] 黄砖路无缝贴图
- 状态：已完成（原图已交付，接缝尚未通过）
- ChatGPT 备注：内置image_gen；实际1254×1254。哑光金黄跑砖图案正确，未达到像素级无缝：左右/上下RGB边缘差15.22/23.10，相邻内部基线9.23/6.83。请Claude沿用已有贴图修缝流程后平铺验收，不能当作已验证无缝成品。
- 画风：选定画风
- 用途：黄砖路路面（游戏里平铺，约 2.4 米宽的路）
- 输出文件：concept/ART-121_tex_yellow_brick_v1.png
- 尺寸：1024x1024，**必须能无缝平铺**
- 提示词：

```text
A seamless tileable texture seen straight from above: a road paved with warm golden-yellow bricks laid in a simple running-bond pattern, slightly rounded worn edges, thin soft mortar lines, a little moss and dust in a few joints, gentle hand-painted storybook texture, even flat lighting with no shadows or perspective. Not glossy, not a spiral. Tileable on all four sides. No text. {STYLE}
```

### [ART-122] 奥兹草地地面无缝贴图
- 状态：已完成（原图已交付，接缝尚未通过）
- ChatGPT 备注：内置image_gen；实际1254×1254。绿草和少量微小白黄花，平光无透视。左右/上下RGB边缘差8.33/10.12，相邻内部基线3.71/3.50；仍需Claude修缝并平铺验收，未冒称无缝通过。
- 画风：选定画风
- 用途：奥兹国草地的地面（120 米见方，平铺）
- 输出文件：concept/ART-122_tex_oz_meadow_v1.png
- 尺寸：1024x1024，**必须能无缝平铺**
- 提示词：

```text
A seamless tileable texture seen straight from above: soft lush green meadow ground, short fresh grass with gentle variation of greens and a few tiny white and yellow wildflowers, painterly hand-made storybook texture, even flat lighting, no shadows, no large features, no paths. Tileable on all four sides. No text. {STYLE}
```

### [ART-123] 北方女巫四视图（给 Tripo）
- 状态：已完成
- ChatGPT 备注：内置image_gen；实际1774×887。推荐v2（收窄手臂以避免跨栏，修侧视方向），已等分拆为v2_front/left/back/right，宽443/444、高887。全身含帽高约93%，白发老妇、褶裙星饰和帽铃清楚，无粉裙皇冠魔杖。实际A-pose角度约20°小于规则45°，便于完整拆分；帽尖弯曲与星饰位置存在轻微跨视角变化，Tripo前需审核。
- 画风：选定画风
- 输出文件：concept/ART-123_witch_north_turnaround_v1.png（拆分 `_front` `_left` `_back` `_right`）
- 尺寸：2048x1024，A-pose，按全局规则 2 和 7
- 提示词：

```text
Character turnaround sheet, four views in a row (front, left side, back, right side), A-pose, same scale and details in every view, plain light gray background, even soft light, no shadows, no text. The Good Witch of the North from the 1900 book: a little old woman about as tall as a nine-year-old girl, a kind wrinkled face, hair nearly white, she walks a little stiffly; a white gown that hangs in pleats from her shoulders, sprinkled with little stars that glisten like diamonds; a round white hat that rises to a small point a foot above her head, with little bells around the brim. Gentle and a little playful. NOT the film's Glinda: no pink gown, no crown, no wand, no bubble. {STYLE}
```

### [ART-124] 芒奇金人四视图（给 Tripo）
- 状态：已完成
- ChatGPT 备注：内置image_gen；实际1774×887，已按四等分拆front/left/back/right（各边再去2像素以避开模型误加的白色分栏线，宽439/440、高887）。成年农夫面容、蓝装、帽铃和靴口蓝卷边清楚，高度约92%。A-pose收窄到约20°以保证各栏完整，帽尖偏高、胡须略浓；四视细节略有生成差异，Tripo前请审核。
- 画风：选定画风
- 输出文件：concept/ART-124_munchkin_turnaround_v1.png（拆分四张）
- 尺寸：2048x1024，A-pose
- 提示词：

```text
Character turnaround sheet, four views in a row (front, left side, back, right side), A-pose, same scale and details in every view, plain light gray background, even soft light, no shadows, no text. A Munchkin man from the 1900 book: about as tall as a nine-year-old girl but looking as old as a grown farmer, with a neat short beard; a round blue hat rising to a small point a foot above his head, little bells around the brim that tinkle; blue clothes all of one shade; well-polished boots with a deep roll of blue at the tops. Friendly and shy. Not from the 1939 film: no lollipops, no costumes from it. {STYLE}
```

### [ART-125] 芒奇金圆顶小屋（给 Tripo）
- 状态：已完成
- ChatGPT 备注：内置image_gen；实际1536×1024。圆形蓝墙、光滑蓝穹顶、一门两圆窗与短石板路，单件无场景完整入画。实际视角偏正面略俯视而非明显3/4，屋顶生成小球饰；作Tripo参考请审核。
- 画风：选定画风
- 输出文件：concept/ART-125_munchkin_house_v1.png
- 尺寸：1536x1024，道具图规则（3/4 俯视、单个物体、浅灰底）
- 提示词：

```text
A single small round Munchkin house from the 1900 book: a round cottage with a big smooth dome for a roof, all painted blue, a small rounded wooden door and two little round windows, a short path of flat stones to the door. Simple readable storybook shapes. One object only, centered, three-quarter view from slightly above, plain light gray background, no shadows, no other objects, no text. {STYLE}
```

### [ART-126] 银鞋和小篮子（道具，给 Tripo）
- 状态：已完成
- 画风：选定画风
- 输出文件：concept/ART-126a_silver_shoes_v1.png、concept/ART-126b_bread_basket_v1.png
- 尺寸：1024x1024，道具图规则
- 提示词：

```text
a) A pair of soft silver slippers from the 1900 book: low-heeled, gently pointed toes, a soft metallic silver sheen that is not mirror-bright, simple and elegant. Absolutely not red, no sequins, no high heels. One pair only, centered, three-quarter view from slightly above, plain light gray background, no shadows, no text. {STYLE}

b) A small round wicker basket with one handle, a loaf of bread inside and a white cloth laid over the top. One object only, centered, three-quarter view from slightly above, plain light gray background, no shadows, no text. {STYLE}
```

### [ART-127] 另外两个芒奇金人四视图（给 Tripo，2026-10-27 用户要求）
- 状态：已进游戏（2026-10-27 晚 Claude 审核通过：`ART-127a_munchkin_elder_turnaround_altB_v1.png` 白胡子老爷爷、`ART-127b_munchkin_moustache_turnaround_altB_v1.png` 八字胡，和 ART-124 的衣帽靴一致；连同 `ART-124_munchkin_turnaround_altB_v2` 一起由 Tripo 建模，第一章三个芒奇金人各自一张脸，提交 4df1544）
- 为什么：现在三个芒奇金人都用 ART-124 同一个模型，脸一模一样。用户要每人一张脸，照 ART-120c（`concept/ART-120c_ch1_end1_v2.png`）门口三个人的样子来：左边白胡子的老爷爷，中间圆脸、八字胡的那位（ART-124 是第三位：短络腮胡）。
- 输出文件：`concept/ART-127a_munchkin_elder_turnaround_v1.png`、`concept/ART-127b_munchkin_moustache_turnaround_v1.png`，各自拆成 `_front` `_left` `_back` `_right`
- 尺寸：2048x1024，A-pose，和 ART-124 一样的规则（全身占画面 90% 以上、四栏完整、灰底）
- 衣服、帽子、靴子和 ART-124 **完全一样**（同一种蓝、帽檐一圈小铃铛、靴口蓝色翻边），只换脸、发型和身形，身高也一样。
- 提示词：

```text
Character turnaround sheet, four views in a row (front, left side, back, right side), A-pose, same scale and details in every view, plain light gray background, even soft light, no shadows, no text. A Munchkin man from the 1900 book, dressed exactly like the reference Munchkin: a round blue hat rising to a small point a foot above his head with little bells around the brim, blue clothes all of one shade, well-polished brown boots with a deep roll of blue at the tops. About as tall as a twelve-year-old girl.
a) He is the eldest: a kind old grandfather with a full soft white beard, rosy cheeks and nose, white bushy eyebrows, a little stooped and round.
b) A plump, round-faced man in his forties with a big curled brown moustache and no beard, rosy cheeks, cheerful.
Friendly and shy. Not from the 1939 film. {STYLE}
```

- ChatGPT 备选补充（2026-10-27，用户另行要求）：已出 ART-127a_munchkin_elder_turnaround_altB_v1.png、ART-127b_munchkin_moustache_turnaround_altB_v1.png，各拆四视图；第三栏纯背面无五官。另重出原短胡子 ART-124_munchkin_turnaround_altB_v2.png。仅备选出图，不覆盖主聊天状态及审核。提示词与建模输入提醒见 concept/ART-124-127_altB_generation_notes_v1.md。

### [ART-129] 新多萝西四视图：12 岁、堪萨斯装（给 Tripo，2026-10-27 用户要求）
- 状态：已进游戏（v3 通过，Tripo 建模 24002 三角面，1.45 m，提交 4df1544）
- Claude 审核（2026-10-27 晚）：正面头像 `concept/ART-129_dorothy12_face_study_v1.png` **通过**，用户已确认。四视图 `ART-129_dorothy12_kansas_turnaround_v3.png`（及 _front/_left/_back/_right）**通过**：四视角一致，布条扎发无蝴蝶结，碎花裙、围裙、卷袖、系带靴齐全。送 Tripo（总指挥已安排）。
- 为什么：用户试玩后觉得 ART-010 的多萝西太小（像 9 岁），做成 3D 后眼睛有恐怖谷感、不够可爱。改成 12 岁左右，脸更动画电影化。`STYLE_GUIDE.md` 的 `{DOROTHY}` 已更新，按新描述画。
- 输出文件：`concept/ART-129_dorothy12_kansas_turnaround_v1.png`，拆成 `_front` `_left` `_back` `_right`
- 尺寸：2048x1024，**A-pose**（手臂向下约 45 度，手指张开、完整），全身占画面高度 90% 以上，四栏完整不跨线，浅灰纯色底，没有投影，没有文字
- 衣服和 ART-010 v3 一样（褪色灰玫瑰碎花裙、旧奶油色围裙、袖子卷到手肘、棕色系带短靴、布条在后颈低扎、垂两小段，不要蝴蝶结、不要双辫）。脸照新描述：大而简单的眼睛、哑光虹膜、一个柔和高光、浅浅的笑。
- 自查：先单独画一张正面大头像确认可爱、不吓人，再出四视图；四个视角的发型、布条、围裙系带要完全一致（背面最重要，Tripo 会照背面做）。
- ChatGPT 备注（2026-10-27）：内置 image_gen；头像1254×1254，推荐整图 `concept/ART-129_dorothy12_kansas_turnaround_v3.png`（2172×724），已等分 `_front` / `_left` / `_back` / `_right`（各543×724）。为避免手指跨栏改3:1宽画布，未拉伸人物；原请求2048×1024未达。v1/v2保留、不推荐拆分。实际提示词见 `concept/ART-127-131_generation_prompts_20261027_v1.json`。
- 提示词：

```text
Character turnaround sheet for a 3D game model, four full-body views in a row: front, left side, back, right side. A-pose (arms down at about 45 degrees, fingers open and complete), feet slightly apart. Identical height, proportions, outfit, colours and details in every view. Orthographic, even soft studio light, no cast shadows, plain light gray background, no text, no labels. {DOROTHY} {STYLE}
```

### [ART-130] 新多萝西四视图：12 岁、奥兹装（给 Tripo）
- 状态：通过（2026-10-27 夜，送 Tripo）
- Claude 审核（2026-10-27 夜，美术流水线会话）：v3 通过：脸、发色、雀斑与 ART-129 v3 是同一个人；后颈是奶油色布条结，不是蝴蝶结；帽子下巴的细绳是遮阳帽系带，保留。白短袜和鞋面接缝接受。用 v3 四张分图送 Tripo P2.0。
- ChatGPT 备注（2026-10-27）：内置 image_gen，参考已通过129 v3整图及头像出图。推荐 `concept/ART-130_dorothy12_oz_turnaround_v3.png`（2172×724，3:1宽画布），已等分 `_front` / `_left` / `_back` / `_right`（各543×724）；人物等比、无裁手。v1/v2下巴误有宽帽带蝴蝶结，不推荐；v3改细粉色绳结与短直尾，背面无五官、后颈为奶油色布条结和直尾。蓝白格子裙、白领、粉帽、低跟银鞋齐全；生成附加了白短袜，鞋面有细窄带/接缝，裙扣与帽褶的细节有跨视角差异，送Tripo前请审核。未达到原请求2048×1024，未拉伸图片。具体模型版本工具未提供；完整实际提示词见 `concept/ART-127-131_generation_prompts_20261027_v1.json`。
- 为什么：第一章原著里她换上蓝白格子裙，现在游戏只能一直穿堪萨斯的裙子。
- 输出文件：`concept/ART-130_dorothy12_oz_turnaround_v1.png`，拆四张
- 尺寸和规则同 ART-129
- 衣服（原著）：干净的蓝白小方格棉布裙（短泡泡袖、白色小翻领），粉色遮阳帽（帽带系在下巴下），柔和的银色平底鞋（不是红鞋、没有亮片、不要高跟），没有围裙。还是不要蝴蝶结。
- 提示词：同 ART-129，把衣服那段换成上面这段英文：`a clean blue-and-white gingham cotton dress with short puffed sleeves and a small white collar, a pink sunbonnet tied under her chin, soft silver low-heeled slippers (not red, no sequins)`。

### [ART-131] 奥兹国的小鸟设定图（给 Claude 建模，2026-10-27 用户要求）
- 状态：已进游戏（三张通过；蓝白那只由 Tripo 建模 `SourceArt/tripo/songbird/`，Claude 减面到 4799 三角面、0.22 m，另外两色由贴图换色，第一章鸟树上三只）
- 为什么：第一章的树上要有小鸟（原著："birds with rare and brilliant plumage sang and fluttered in the trees"）。现在只是三个彩色方块。用户要求小鸟照 GPT 的图来做，但之前的插画里没有画过小鸟。
- 输出文件：`concept/ART-131_oz_songbirds_v1.png`
- 尺寸：1536x1024
- 内容：同一种圆润可爱的小鸣禽，**三种羽色**（红配橙、金黄配绿、宝蓝配白），每种画一只侧面全身（站在一根小树枝上），右边再画一只张开翅膀的正面或俯视，看清翅膀形状。画风和 ART-120 系列插画一致（柔和 3D 绘本风），造型简单、块面清楚，适合做成低多边形 3D 模型；不要写实羽毛细节，不要文字。
- 提示词：

```text
Character design sheet of a small round songbird from the land of Oz, in three colourways side by side: scarlet with orange breast, golden yellow with leaf-green wings, sapphire blue with white breast. Each perched in side view on a short twig, plus one bird shown from above with wings spread to show the wing shape. Plump round body, small round head, short pointed beak, short fanned tail, bright friendly eyes. Simple clean shapes and colour blocks suitable for a low-poly 3D game model, no realistic feather detail. Plain light gray background, even soft light, no shadows, no text. {STYLE}
```

- ChatGPT 备注（2026-10-27）：用户改为三种羽色各自四视图，无树枝。输出 concept/ART-131_songbird_red_orange_turnaround_v1.png、ART-131_songbird_yellow_green_turnaround_v1.png、ART-131_songbird_blue_white_turnaround_v1.png，均附 _front/_left/_back/_right。内置 image_gen，实际1774×887，详情与局限见 concept/ART-131_turnaround_generation_notes_v1.md。

### [ART-128] 石板上的粉笔字（字图，中英各一张）
- 状态：已完成（源图）；alpha 提取和接入由 Claude 做（2026-10-27 晚）
- 为什么：女巫的帽子变成一块石板，原著说上面是"大大的白色粉笔字"。现在石板只是一块空的深灰板。字是玩家能看到的，照规则由 GPT 出字图，不用字体仿。
- 文字：中文「让多萝西去翡翠城」；英文「LET DOROTHY GO TO THE CITY OF EMERALDS」（与 `ch1_slate` 一致）
- 输出文件：`concept/lettering/LT_ch1_slate_zh.png`、`LT_ch1_slate_en.png`
- 尺寸：1024x720（和石板 0.4×0.28 米同比例），**透明底**，只有字
- 要求：手写白色粉笔字，笔画有粉笔的颗粒和断续，像老师在小学石板上写的；居中，四周留约 8% 空白；英文分 2~3 行。

- ChatGPT 备注（2026-10-27）：内置 image_gen；推荐 lettering/LT_ch1_slate_zh_black_source_v1.png 和 LT_ch1_slate_en_black_source_v1.png。透明稿不推荐接入，未满足最终透明底/1024x720规格。提示词、自查见 lettering/ART-128_generation_notes_v1.md。

### [AUD-002] 第一章声音（找现成的 CC0 素材）
- 状态：已完成（2026-10-27 晚，Claude 工作会话；抽泣一项缺，见下）
- 输出：`audio/free_assets_ch1/`（README_v1.md、SOURCE_LICENSES_v1.md、manifest_v1.json、build_ch1_audio.py、source/），进游戏文件 `Assets/_Project/Audio/Ch1/` 19 个 ogg
- Claude 备注（2026-10-27）：全部来自 OpenGameArt 的 CC0 条目。`SFX-30_bell_a/b/c` 小铃铛三变体；`SFX-31_brick_step_a–d` 砖路脚步四变体（OwlishMedia）；`AMB-11_brook_loop` 溪流 40 s 无缝循环（Thimras 公园溪流）；`SFX-32_bird_a–d` 四句鸟叫 + `AMB-12_morning_birds_loop` 晨鸟 30 s 循环（isaiah658、syncopika）；`SFX-33_sniff` 吸鼻子（OwlishMedia）；`SFX-34_vanish_a/b` 女巫消失（Ogrebane 气流、ViRiX 和弦）；`SFX-35_lock_click_a/b` 锁门（rubberduck，AUD-001 包）；`AMB-10_oz_meadow_loop` 奥兹草地 60 s 立体声循环（Bashar3A 微风 + isaiah658 远鸟 + Wolfgang_ 虫鸣三层混合）。开门/关门复用序章 SFX-11。**缺**：女孩轻声抽泣——OGA 的 CC0 人声包里没有，先用 SFX-33 顶着，README 列了 Pixabay/Freesound 候选请用户下载。"开门那一刻的温暖和弦"没找：用户说那一刻用《Over the Rainbow》。没有试听，挑选靠来源说明、频谱和波形，请用户试玩时重点听铃铛和消失声。接线对照表在 README_v1.md，已发给总指挥；`Ch1Director.cs` 由总指挥接线。
- 需要：芒奇金帽檐的小铃铛（轻、清脆、一串）；银鞋踩在硬砖路上的轻轻叮叮声（可以是小金属脚步）；小溪流水（可循环）；树上的鸟叫（明亮、不吵，可循环）；多萝西的抽泣（轻，不要大哭）；女巫原地转三圈消失的轻柔魔法声（不要电子音）；开门那一刻的温暖和弦（短，2–4 秒）。音乐不用找：开门那一刻会用《Over the Rainbow》的编曲（用户负责）。


- ChatGPT 本轮补充（2026-10-26）：用户要求剩余图片全部补齐，已生成ART-080～088、序章银灰标题ART-101/102、ART-126b及ART-110章节字36张，共48张。内置image_gen；均已保存，推荐本轮v1。完整路径、提示词、尺寸、自查及局限见review/ART_INVENTORY_20261026_v1.md及remaining_delivery_20261026_v1.json。状态已完成仅表示出图落盘，仍待审核和游戏接入。此前暂缓章节字的历史备注由本轮用户要求更新。


### [ART-132] 稻草人四视图（给 Tripo，第二章主角）
- 状态：通过（v4 送 Tripo）
- Claude 审核（2026-10-28 凌晨，美术流水线会话）：v4 通过：空白脸只有缝线和立体橙鼻，靴筒口已改蓝，其余同 v3。用 v4 四张分图建模。
- Claude 审核（2026-10-27 夜，美术流水线会话）：v3 造型通过：布袋头、缝线嘴、立体橙鼻、芒奇金尖帽、褪色蓝衣、露稻草、腰绳都对。两点备注：原著是"蓝口旧靴"，v3 靴子全棕，v4 请把靴筒口改成蓝色；脸按换脸方案（FaceExpression）不进 Tripo 贴图，所以建模用 v4 空白脸版，v4 一到即送 Tripo。
- 为什么：第二章「稻草人」灰盒已能从头玩到尾（2026-10-27，Claude 工作会话），稻草人现在是方块拼的替身。要照原著做成 Tripo 模型，之后绑骨、走路要比多萝西"软"（PRD 角色表）。
- 输出文件：`concept/ART-132_scarecrow_turnaround_v1.png`，拆成 `_front` `_left` `_back` `_right`
- 尺寸：2048x1024，**A-pose**（手臂向下约 45 度，手指张开、完整），全身占画面高度 90% 以上，四栏完整不跨线，浅灰纯色底，没有投影，没有文字
- 原著依据（第三章）：头是一只塞满稻草的小布袋，眼睛、鼻子、嘴巴是画上去的；一顶芒奇金人的旧尖帽子（蓝色）；一套褪了色的蓝衣服，里面也塞满稻草；旧靴子，靴口是蓝的。含帽总高约 1.65 m（和芒奇金人一样）。
- 自查：画上去的脸要友善、有点憨，不要吓人；四个视角的帽子歪度、稻草露出的位置要一致（背面最重要，Tripo 会照背面做）；**不要**电影里的棕色麻布脸和黑帽子，不要绳子腰带。
- 画风：选定画风
- 提示词：

```text
Character turnaround sheet for a 3D game model, four full-body views in a row: front, left side, back, right side. A-pose (arms down at about 45 degrees, fingers open and complete), feet slightly apart. Identical height, proportions, outfit, colours and details in every view. Orthographic, even soft studio light, no cast shadows, plain light gray background, no text, no labels. The Scarecrow from the 1900 book: a man-shaped figure stuffed with straw; his head is a small cloth sack stuffed with straw, with simple eyes, a nose and a smiling mouth painted on it in dark paint; an old, pointed blue hat that once belonged to a Munchkin, a little crumpled and askew; a blue suit of clothes, worn and faded, buttoned coat and loose trousers, also stuffed with straw; old boots with a deep roll of blue at the tops; wisps of straw poking out at the collar, the cuffs and the boot tops. Soft, floppy, light, cheerful and a little clumsy. NOT the 1939 film's scarecrow: no brown burlap face, no black hat, no rope belt. {STYLE}
```


- ChatGPT 备注（2026-10-27）：内置 image_gen（模型版本未提供）。推荐 v2 整图 2172×724，已等分四张 543×724；四视图方向正确、背面无五官。v1 两个侧面朝同方向且有跨栏，仅保留作记录。v2 未达原定 2048×1024，侧视服饰细节有差异，鼻子仍略立体、嘴像缝线而非纯绘制，人物比例偏幼态，需 Claude 审核后再送建模。完整提示词与交付细节见 concept/ART-132-133_generation_notes_v1.md。

- 用户追加（2026-10-27）：以主菜单 ART-090 v2 的稻草人背影为参考，已另出 `concept/ART-132_scarecrow_turnaround_v3.png` 与四张拆分；推荐 v3 供用户及 Claude 审核，鼻子立体、补丁有差异、腰绳来自参考，详见 `concept/ART-132_corn_user_reference_notes_v1.md`。


- ChatGPT 追加（2026-10-27）：按 Claude 请求以 v3 定向编辑空白脸，保留立体橙鼻和缝线、移除眼眉嘴腮红，靴口改蓝。`concept/ART-132_scarecrow_turnaround_v4.png` 实际2172×724，已均分四张（各543×724），待审核与 Tripo。

### [ART-133] 玉米地的乌鸦设定图（给 Tripo）
- 状态：通过（2026-10-27 夜，送 Tripo）
- Claude 审核（2026-10-27 夜，美术流水线会话）：通过：圆胖友善、蓝黑大块面、短喙亮眼都对，羽片偏多由 Tripo 简化。建模用左边侧面站姿一张（单图 H3.1，去掉玉米秆），飞行姿态只作扇翅动画参考。
- 为什么：第二章玉米地里有三只乌鸦在啄玉米，多萝西和托托走近时飞走，还是稻草人指路的线索之一（"乌鸦从来不往那边飞"）。现在是黑方块。
- 输出文件：`concept/ART-133_cornfield_crow_v1.png`
- 尺寸：1536x1024
- 内容：同一只乌鸦画三个姿态并排：左边侧面站立（站在一根玉米秆或篱笆上），中间正面低头啄食，右边展翅飞行（俯视或四分之三视角，看清翅膀形状）。圆润、略胖、友善的卡通乌鸦，羽毛是蓝黑色大块面（不要写实羽毛），短而结实的喙，亮亮的小圆眼。造型简单、块面清楚，适合做低多边形 3D 模型和简单的扇翅动画。浅灰纯色底，均匀柔光，没有投影，没有文字。画风和 ART-131 的小鸟一致。
- 画风：选定画风
- 提示词：

```text
Character design sheet of a crow from a Munchkin cornfield, the same bird in three poses side by side: perched in side view on a corn stalk, standing in front view with its head down pecking, and flying with wings spread seen from a high three-quarter angle to show the wing shape. A plump, round, friendly cartoon crow: glossy blue-black feathers in simple clean colour blocks, a short strong dark beak, bright round bead eyes, a short fanned tail. Simple readable shapes suitable for a low-poly 3D game model and a simple wing-flap animation, no realistic feather detail. Plain light gray background, even soft light, no shadows, no text. {STYLE}
```

- ChatGPT 备注（2026-10-27）：内置 image_gen，1536×1024。三姿态齐全；羽片比低多边形目标多、偏写实，建模需简化，待审核。提示词和细节见 concept/ART-132-133_generation_notes_v1.md。

## K. 场景总览参考图（2026-10-27 晚，Claude 总指挥；照 Sac 小王子的版式，见 `SourceArt/reference/sac_little_prince/img_02_*.jpg` 和 `docs/REFERENCE_SAC.md` A2）

> 每章开工和做画面前都要有一张"总览图"：上半是一张全景效果图，下半是 6 个局部细节小图，右侧一两句文字，底部一条 5 色色板。图里**可以有**中英文说明小字（这是版式的一部分），但不要水印签名。尺寸 2048x1536，横版。全景要用斜俯视三分之一角度，能看出布局；局部用贴近地面的视角，能看出高度和造型。画风照 `{STYLE}`，晴朗、通透、饱和，硬阴影，不要雾蒙蒙。

### [ART-136] 第一章总览：落地的草地与黄砖路起点
- 状态：通过作参考（2026-10-27 夜）
- Claude 审核（2026-10-27 夜，美术流水线会话）：v2 通过作第一章总览参考：版式对（全景 + 六局部 + 色板），内容和场景一致（三色螺旋广场、小溪、鸟树、蓝顶小屋、入林）。备注：文字是繁体且文案有出入，不作定稿文案；堪萨斯小屋应是灰色风化木，图里偏棕。
- 输出文件：`concept/ART-136_ch1_meadow_overview_v1.png`
- 全景内容：灰色堪萨斯小屋落在一片起伏的绿草地上（屋角压着一双银鞋），屋前一个三色砖铺成的圆形小广场，黄、红、绿三条砖路从广场螺旋散开，黄砖路朝南延伸；东边一条下凹的小溪，溪边卵石；一棵果树上有三只小鸟（蓝白、红橙、黄绿）；远处一座蓝色圆顶的芒奇金小屋，树林围在草地边上。
- 六个局部：小屋门口和银鞋；三色螺旋广场；小溪涉水处；鸟树；芒奇金小屋和蓝篱笆、向日葵；黄砖路走进树林边。
- 提示词：
```
Scene overview sheet in the layout of a game art bible: one large panoramic three-quarter aerial view on top, six close-up detail panels below, short bilingual captions (Chinese and English) and a five-swatch colour palette at the bottom. A rolling green meadow in the land of Oz under a clear blue sky, hard sunlight, saturated greens, no haze: a small weathered grey Kansas farmhouse that has just landed, a pair of plain silver shoes under one corner; in front of it a round plaza paved in yellow, red and green bricks in a spiral, three brick roads curling out of it, the yellow brick road leading away south; a sunken brook with pebbles on the east; a fruit tree with three small round songbirds (blue-white, red-orange, yellow-green); a blue-domed Munchkin house with a blue fence and sunflowers in the distance; woods around the edge. Detail panels: the house door and the silver shoes; the spiral plaza; the brook crossing; the bird tree; the Munchkin house with fence and sunflowers; the yellow brick road entering the woods. No watermark, no signature. {STYLE}
```


- ChatGPT 备注：内置 image_gen；推荐 concept/ART-136_ch1_meadow_overview_v2.png。v1 有门廊、风车和远方翡翠城；v2 已移除，六局部与色板齐。屋门方向、路和小溪等仅为示意，银鞋主全景不明显，中英文字为模型生成需校对，繁体字需改简体。

### [ART-137] 第二章总览：芒奇金田野、玉米地与岔路口
- 状态：通过作参考（2026-10-27 夜）
- Claude 审核（2026-10-27 夜，美术流水线会话）：通过作第二章总览参考：六局部齐全，稻草人、乌鸦、石井、蓝篱笆、岔路口都在。备注：路标应完全倒地；森林入口应是黄砖路而非土路；文字繁体需校对。
- 输出文件：`concept/ART-137_ch2_cornfield_overview_v1.png`
- 全景内容：黄砖路穿过芒奇金人的田野，蓝色篱笆、圆顶小屋、一口石井；路边一大片玉米地，地中央一根木杆上挂着稻草人（蓝色旧衣、尖帽、画上去的脸），几只乌鸦；前方一个岔路口，路标被风吹倒在地；远处森林的边缘。
- 六个局部：稻草人和杆子（乌鸦在玉米上）；玉米地的篱笆口；石井；岔路口和倒下的路标；黄砖路进森林的入口；一座圆顶小屋门口。
- 提示词：
```
Scene overview sheet in the layout of a game art bible: one large panoramic three-quarter aerial view on top, six close-up detail panels below, short bilingual captions (Chinese and English) and a five-swatch colour palette at the bottom. The yellow brick road running through Munchkin farmland under a clear blue sky, hard sunlight, saturated colours, no haze: blue fences, blue-domed round houses, a stone well; a big cornfield beside the road with a scarecrow on a wooden pole in the middle (old blue Munchkin clothes, pointed blue hat, a painted face) and a few crows on the corn; ahead a fork in the road with its signpost blown down; the edge of a dark forest in the distance. Detail panels: the scarecrow on his pole with crows; the gap in the cornfield fence; the stone well; the fork and the fallen signpost; the road entering the forest; a round house doorway. No watermark, no signature. {STYLE}
```


- ChatGPT 备注：内置 image_gen。六局部和配色齐；路标是斜靠而非完全倒地，森林入口像土路，五官、比例与定稿角色有差异。中文生成繁体，中英文文字需校对。

### [ART-138] 第三章总览：森林、小木屋与铁皮人
- 状态：通过作参考（2026-10-27 夜）
- Claude 审核（2026-10-27 夜，美术流水线会话）：通过作第三章总览参考：光柱、小木屋、架上油壶、横倒树枝、甲虫都好。备注：远处不该出现清晰的翡翠城堡，只要一点绿光；铁皮人锈迹按 ART-134（只在关节）为准；文字需校对。
- 输出文件：`concept/ART-138_ch3_forest_overview_v1.png`
- 全景内容：幽暗但美丽的森林，阳光从树叶缝里漏成一道道光柱，黄砖路穿过；路边一个林间空地上站着举斧头锈住的铁皮人（全身锡皮、关节铆接、漏斗帽，不要电影造型）；一间废弃的小木屋，屋里高架子上一只油壶；一根横倒挡路的树枝；森林出口处远远一点翡翠绿光。
- 六个局部：铁皮人举斧的样子；小木屋外观；屋里架子上的油壶；挡路的树枝；一只甲虫在路面上；森林出口和远处绿光。
- 提示词：
```
Scene overview sheet in the layout of a game art bible: one large panoramic three-quarter aerial view on top, six close-up detail panels below, short bilingual captions (Chinese and English) and a five-swatch colour palette at the bottom. A dim but beautiful forest with shafts of sunlight through the leaves, the yellow brick road passing through; in a clearing beside the road stands the Tin Woodman rusted stiff with his axe raised (a man made entirely of tin, riveted joints, a funnel for a hat, from the 1900 book, not the film); an abandoned little log cabin with an oil can on a high shelf inside; a fallen branch across the road; at the far end the forest opens and a faint emerald glow shows on the horizon. Detail panels: the Tin Woodman with the raised axe; the cabin outside; the oil can on the shelf; the fallen branch across the road; a beetle on the bricks; the forest exit with the green glow. No watermark, no signature. {STYLE}
```

## L. 第三章 · 铁皮人（2026-10-27 晚，Claude 第三章工作会话）


- ChatGPT 备注：内置 image_gen；六局部和配色齐，远处生成明显城堡而非微弱绿光，铁皮人全身锈迹偏多；文字须校对，场景仅作气氛参考。

### [ART-134] 铁皮人四视图（给 Tripo，第三章主角）
- 状态：通过（2026-10-27 夜，送 Tripo）
- 建模（斧头）：2026-10-28 06:35 Tripo H3.1 完成，2747 三角面，0.9 m，柄底在原点，`Assets/_Project/Art/Props/SM_TinAxe.fbx` + `T_TinAxe_BaseColor.png`；源文件 `SourceArt/tripo/tin_axe/`。
- Claude 审核（2026-10-27 夜，美术流水线会话）：通过：全身锡皮、圆筒身、铆接球关节、罐子头、倒扣漏斗帽、斧头单独，没有电影元素。鼻子略长、帽侧小环、轻锈都接受。四张分图送 Tripo P2.0，斧头单图 H3.1。
- 为什么：第三章「铁皮人」灰盒已能从头玩到尾（`Ch3Builder.cs`），铁皮人现在是圆筒、球和方块拼的替身，要照原著做成 Tripo 模型，之后绑骨，动作要有硬朗的机械感（PRD 角色表）。
- 输出文件：`concept/ART-134_tin_woodman_turnaround_v1.png`，拆成 `_front` `_left` `_back` `_right`
- 尺寸：2048x1024，**A-pose**（手臂向下约 45 度、手指张开、完整；斧头**不要**拿在手里，另画在画面角落一把单独的斧头给道具用），全身占画面高度 90% 以上，四栏完整不跨线，浅灰纯色底，没有投影，没有文字
- 原著依据（第五章）："a man made entirely of tin. His head and arms and legs were jointed upon his body"：全身锡皮，头、手臂、腿用铆接的关节接在圆筒形的身体上；头是一只锡皮罐子，脸是简单友善的五官；帽子是一只倒扣的漏斗（细管朝上）；全身干净发亮（原著："My body shone so brightly in the sun that I felt very proud of it"），只在关节处有一点锈迹。身高约 1.75 m（比 1.45 m 的多萝西高一头）。
- 自查：四个视角关节位置一致（脖子、肩、肘、髋、膝都是看得见的铰链或铆钉球）；背面最重要，Tripo 照背面做；**不要** 1939 年电影的造型：没有油壶盖帽子、没有鼓起的大肚子、没有电影演员的脸、不要银色妆容的人脸。
- 画风：选定画风
- 提示词：

```text
Character turnaround sheet for a 3D game model, four full-body views in a row: front, left side, back, right side. A-pose (arms down at about 45 degrees, fingers open and complete), feet slightly apart, nothing held in the hands. Identical height, proportions, details and colours in every view. Orthographic, even soft studio light, no cast shadows, plain light gray background, no text, no labels. The Tin Woodman from the 1900 book: a man made entirely of tin, polished and shining, his head, arms and legs jointed onto a cylindrical tin body with visible hinges and rows of rivets; a tin-can head with a simple kind face (round eyes, a small nose, a hinged jaw); an upside-down funnel for a hat, its narrow spout pointing up; flat tin feet; a few small rust marks only at the joints. Gentle, polite, a little stiff and sad. In one corner of the sheet, separately, his woodman's axe: a plain wooden haft with a bright steel head. NOT the 1939 film: no oil-can hat, no barrel belly, no human face with silver makeup. {STYLE}
```


- ChatGPT 备注：内置 image_gen；四视图及斧头按空隙非等宽裁切，右侧单图排除斧头。四方向正确，背面无五官、关节可见；参考偏机械，鼻子突出、帽侧有环，身体表面轻锈超出关节，手指略并拢；非严格正交工程投影，建模前审核。

### [ART-135] 森林小木屋和油壶设定图（给 Tripo，第三章道具）
- 状态：通过（送 Tripo）
- Claude 审核（2026-10-28 凌晨，美术流水线会话）：通过：原木小木屋带石烟囱、门口斧头树桩；屋内高架子上油壶；油壶三视图黄铜长嘴提环都对。小木屋用外观单张（已裁 _cottage），油壶用正面 + 四分之三（已裁 _oilcan_front/_oilcan_3q）。
- 为什么：第三章里铁皮人的小木屋（油壶在高架子上，多萝西够不着，把稻草人举起来拿）和油壶现在是方块替身；油壶是贯穿全章的关键道具（脖子、手臂、腿、下巴各上一次油，之后放在篮子里）。
- 输出文件：`concept/ART-135_tin_cottage_and_oilcan_v1.png`
- 尺寸：2048x1024；左半是小木屋（外观四分之三视角一张、屋内一张：角落一张床、背墙高处一块架子，架子上放着油壶），右半是油壶的三视图（正、侧、四分之三），各占画面清楚、可直接送 Tripo
- 原著依据（第五章）："You will find an oil-can on a shelf in my cottage"；小木屋是樵夫在森林里的小屋：原木墙、茅草或木板屋顶、一扇门、一扇小窗，简朴、空荡、有点荒废（他锈住一年多没回来）。油壶是老式的黄铜/锡皮加油壶：矮矮的圆身子、长长的细嘴、一个提手。
- 自查：屋子大小约 5 m × 5 m，门高 2.2 m；架子高约 2.1 m（多萝西 1.45 m 够不着）；油壶约 15 cm 高，嘴要长、看得清。不要电影元素。
- 画风：选定画风
- 提示词：

```text
Prop design sheet for a 3D game, plain light gray background, even soft light, no shadows, no text. Left half: a woodman's little cottage deep in a forest from the 1900 book, two panels: the outside at a three-quarter angle (log walls, a thatched roof, one door, one small window, simple and a little neglected), and the inside (bare room, a wooden bed in one corner, a high wooden shelf on the back wall with a brass oil-can standing on it). Right half: the oil-can alone in three views (front, side, three-quarter): an old-fashioned squat brass oil can with a long thin spout and a loop handle, about the size of a child's hand, a little worn and dented. Clean readable shapes suitable for low-poly 3D modelling. {STYLE}
```

## M. 第一章道具单体图（2026-10-27 夜，Claude 美术流水线会话；给 Tripo H3.1，替换第一章手建的篱笆和向日葵；小屋直接用 ART-125）

- ChatGPT 备注：内置 image_gen；实际 2129×739。外屋、室内高架油壶及油壶三视齐，外观含地面、树桩、斧头；室内多出家具地毯和额外小壶，油壶三视不完全统一。仅供 Claude 审核，建模前可能需要单独清理/分图。


### [ART-144] 芒奇金蓝篱笆一节（给 Tripo）
- 状态：通过（送 Tripo）
- Claude 审核（2026-10-28 凌晨，美术流水线会话）：通过：两柱三杆、蓝漆露木纹、柱顶削尖，一节完整可拼接。
- 为什么：第一章农田沿路的篱笆现在是 Blender 手建的方木（`SM_FenceSection.fbx`），用户要求改用 Tripo。
- 输出文件：`concept/ART-144_munchkin_fence_section_v1.png`
- 尺寸：1536×1024，浅灰纯色底，均匀柔光，无投影，无文字
- 内容：**一节**芒奇金人的木篱笆，正面偏三分之一视角，整节完整占画面 80% 以上：两根方木柱（顶端削成小尖或圆头）、两到三根横杆，木头刷成芒奇金蓝（偏亮的钴蓝，参考 ART-136 v2 右下局部），漆面有点旧、露一点木纹。长约 2 m，高约 1.1 m。没有植物、没有地面、没有别的东西。
- 自查：只有一节，两端是柱子（这样能首尾相接）；造型块面清楚，适合低多边形。
- 画风：选定画风


- ChatGPT 备注：内置 image_gen，1536×1024。单节三横杆、两端尖头木柱完整；涂漆磨损与木纹偏明显，正面近3/4，无地面，供低多边形建模前审核。

### [ART-145] 向日葵一株（给 Tripo）
- 状态：通过（送 Tripo）
- Claude 审核（2026-10-28 凌晨，美术流水线会话）：通过：一株、大花盘低头、五叶、块面清楚。
- 为什么：第一章农舍边的向日葵现在是 Blender 手建的（`SM_Sunflower.fbx`），用户要求改用 Tripo。
- 输出文件：`concept/ART-145_sunflower_v1.png`
- 尺寸：1024×1536（竖），浅灰纯色底，均匀柔光，无投影，无文字
- 内容：**一株**向日葵全身，正面偏三分之一视角，花盘正对镜头略向下低头，约 2 m 高占满画面：一根粗壮的绿茎、四到六片大心形叶、一个大花盘（深棕色籽盘、一圈饱满的金黄花瓣）。画风和 ART-136 v2 右下局部的向日葵一致：圆润、块面清楚、适合低多边形。没有花盆、没有地面、没有第二株。
- 自查：茎从画面底边起；花瓣整齐一圈不要太碎。
- 画风：选定画风


## M. 第四章 · 胆小的狮子（2026-10-27 夜，Claude 第四章工作会话）

> 第四章「胆小的狮子」的灰盒已能从地图进入、从头玩到尾（`docs/chapters/ch4_cowardly_lion.md`，`Ch4Builder.cs`）。狮子、卡利达现在是方块替身，等下面三张图。画面以 `docs/REFERENCE_SAC.md` 为准，先读第 B 节。

- ChatGPT 备注：内置 image_gen，1024×1536。一株、四叶、单朵完整；花盘籽粒突起较多，需低模简化；茎底距画面下边有留白。待审核。


### [ART-140] 胆小的狮子四视图（给 Tripo，第四章主角）
- 状态：已建模（Tripo）
- 建模：2026-10-28 06:50 Tripo P2.0 多视图完成（四边面 10000 → 12852，导出 21796 三角面，不绑骨），1.8 m 高、2.36 m 长，头朝 +z，`Assets/_Project/Art/Characters/CowardlyLion/SM_CowardlyLion.fbx` + `T_CowardlyLion_BaseColor.png`；源文件和截图 `SourceArt/tripo/lion/`。
- Claude 审核（2026-10-28 凌晨，美术流水线会话）：通过：四视图齐、愁眉苦脸的胆小狮子、鬃毛块面清楚。四足不用 Tripo 绑骨。
- 为什么：狮子从第四章起一直跟到结尾，是第四个伙伴；现在是三个方块。要照原著做成 Tripo 模型，之后绑骨（四足），动作：吼、扑、蹲、跳、喘气、哭（用尾巴尖擦眼泪）、守夜。
- 输出文件：`concept/ART-140_cowardly_lion_turnaround_v1.png`，拆成 `_front` `_left` `_back` `_right`
- 尺寸：2048x1024，四足站立的自然站姿（不是 T-pose），四栏完整不跨线，浅灰纯色底，没有投影，没有文字；侧视图里尾巴完整、鬃毛轮廓清楚
- 原著依据（第六章）："a great Lion"，"as big as a small horse"（像一匹小马那么大，肩高约 1.3 m，比 1.45 m 的多萝西矮一点点），有浓密的鬃毛（"shook his shaggy mane"），会说话，所以脸要能做表情：大而圆的眼睛，眉毛可以皱起来，嘴能张开。性格：外表威严、内心胆小，站着的时候有点缩着脖子、尾巴垂着。毛色金黄偏暖，鬃毛深棕红。
- 自查：四个视角的鬃毛范围、尾巴长度、四条腿的粗细一致；背面最重要，Tripo 照背面做。**不要** 1939 年电影的造型：没有烫过的卷发、没有蝴蝶结、没有人形的站姿或人脸。
- 画风：选定画风
- 提示词：

```text
Character turnaround sheet for a 3D game model, four full-body views in a row: front, left side, back, right side. A natural four-legged standing pose, tail hanging, identical size, proportions, mane and colours in every view. Orthographic, even soft studio light, no cast shadows, plain light gray background, no text, no labels. The Cowardly Lion from the 1900 book: a great lion as big as a small horse, a thick shaggy dark red-brown mane, warm golden fur, big round expressive eyes with worried brows, a soft mouth that can open to speak; he looks grand but a little hunched and timid. Clean readable shapes suitable for low-poly 3D modelling and rigging. NOT the 1939 film: no curled hair, no bow, no human face or posture. {STYLE}
```


- ChatGPT 备注：内置 image_gen，参考主菜单狮子，实际2172×724；四方向齐、背面无脸，侧视尾巴完整，按空隙非等宽拆四视（非等分）。鬃毛和毛发细节偏多，侧面略三分之一，表情与体形跨视角略有差异，需审核。

### [ART-141] 卡利达怪兽设定图（给 Tripo，第四章配角）
- 状态：已建模（Tripo）
- 建模：2026-10-28 06:50 Tripo P2.0 多视图完成（四边面 10000 → 12117，导出 21457 三角面，不绑骨），1.6 m 高、2.38 m 长，头朝 +z，`Assets/_Project/Art/Characters/Kalidah/SM_Kalidah.fbx` + `T_Kalidah_BaseColor.png`；源文件和截图 `SourceArt/tripo/kalidah/`。
- Claude 审核（2026-10-28 凌晨，美术流水线会话）：通过：虎头熊身、尖爪，照原著。四视图齐。
- 为什么：第四章第二道深沟边追上树桥的两只怪兽，现在是深棕方块身加橙色方块头。只在桥上出现十几秒，但要一眼看出"熊的身子、老虎的头"。
- 输出文件：`concept/ART-141_kalidah_turnaround_v1.png`，拆成 `_front` `_left` `_back` `_right`
- 尺寸：2048x1024，四足站姿四视图，浅灰纯色底，没有投影，没有文字
- 原著依据（第七章）："monstrous beasts with bodies like bears and heads like tigers, and with claws so long and sharp"：熊的厚实身体和短尾、深棕色粗毛；老虎的头和条纹脸、黄眼睛、尖牙；爪子长而尖。比狮子大一圈（肩高约 1.5 m）。凶，但是绘本里的凶：眼睛圆、不要血和伤口。
- 自查：头和身体的毛色交界清楚（橙条纹只在头和脖子）；四视图一致；背面最重要。
- 画风：选定画风
- 提示词：

```text
Creature turnaround sheet for a 3D game model, four full-body views in a row: front, left side, back, right side. A natural four-legged standing pose, identical size, proportions and colours in every view. Orthographic, even soft studio light, no cast shadows, plain light gray background, no text, no labels. A Kalidah from the 1900 Wizard of Oz book: the heavy body of a bear with thick dark brown fur and a short tail, the head of a tiger with orange fur and black stripes, round yellow eyes, bared fangs, and long sharp claws; bigger than a lion. Fierce in a storybook way, no blood or wounds. Clean readable shapes suitable for low-poly 3D modelling. {STYLE}
```


- ChatGPT 备注：内置 image_gen，2079×756；四视向正确、熊身虎头和短尾、尖爪可见，无血，按空隙非等宽拆四图。虎纹蔓延到脖肩，部分视角略三分之二而非严格正侧，毛发细节偏多，建议建模前审核。

### [ART-142] 第四章总览：深林、两道深沟、树桥与河边
- 状态：通过作参考
- Claude 审核（2026-10-28 凌晨，美术流水线会话）：通过作第四章总览参考：两道峡谷、倒树桥、卡利达、河与花海、夜营都在。远景翡翠城偏清晰；文字需校对。
- 为什么：第 K 节的规矩，每章要有一张总览参考图再调画面；第四章灰盒已搭好，靠它定调色和布局细节。版式照 ART-136（`SourceArt/reference/sac_little_prince/img_02_*.jpg`）。
- 输出文件：`concept/ART-142_ch4_deep_forest_overview_v1.png`
- 尺寸：2048x1536，横版；上半一张斜俯视三分之一角度的全景，下半 6 个贴近地面视角的局部小图，右侧一两句中英说明，底部 5 色色板。晴朗、通透、饱和，硬阴影，不要雾蒙蒙（森林可以暗，但暗是树冠遮出来的，漏下来的光要亮）。
- 全景内容：一条黄砖路从南到北穿过比第三章更深更密的森林，砖上落满枯枝枯叶；路被两道横断整片森林的深沟切断，第一道窄一点，第二道很宽，第二道沟的南岸有一棵特别高大的树（之后要砍倒搭桥），沟底是尖石；森林往北渐渐稀疏，尽头一条宽阔湍急的大河，河对岸是开满花、挂满果子的美丽田野，黄砖路继续向远处，地平线上一点翡翠绿光。路上是多萝西、托托、稻草人、铁皮人和一头大狮子。
- 六个局部：落满枯枝的黄砖路；狮子从树后跳到路中间；第一道深沟的沟边（看得见对岸和沟底尖石）；大树横在第二道沟上当桥，两只熊身虎头的卡利达追到桥头；河边和对岸的田野；狮子守夜、多萝西靠着鬃毛睡着的河边营地。
- 画风：选定画风
- 提示词：

```text
Scene overview sheet in the layout of a game art bible: one large panoramic three-quarter aerial view on top, six close-up detail panels below, short bilingual captions (Chinese and English) and a five-swatch colour palette at the bottom. A deep, dense forest in the land of Oz under a clear sky, hard sunlight breaking through the canopy in bright pools, saturated greens, dark only in the shade, no haze: a yellow brick road runs through it, its bricks covered with dead branches and leaves; two great gulfs cut straight across the road and the whole forest, the first narrower, the second very wide, jagged rocks at the bottom; a huge tree stands on the near bank of the second gulf; to the north the trees thin out to a broad swift river, and beyond it a beautiful country with flowering meadows and fruit trees, the yellow brick road going on toward a tiny green glint on the horizon. On the road: a small girl with a little black dog, a scarecrow, a man of tin, and a great lion with a shaggy mane. Detail panels: the branch-strewn road; the lion bounding out of the trees onto the road; the edge of the first gulf with the far bank and the rocks below; the fallen tree lying across the second gulf as a bridge, two beasts with bear bodies and tiger heads at its foot; the river bank and the country beyond; a night camp by the river, the lion keeping watch while the girl sleeps against his mane. No watermark, no signature. {STYLE}
```

- ChatGPT 备注：内置 image_gen，实际 1448×1086；一全景六局部和色板齐。图中两道深沟的布局不够明确，远方城堡比要求的微光清晰，第一沟出现石桥，旁白是模型生成需校对，仅作气氛参考。

## N. 第二章道具单体图（2026-10-28 凌晨，Claude 美术流水线会话；总指挥交办，给 Tripo H3.1；尺寸见 `docs/chapters/ch2_scarecrow.md`）

### [ART-146] 玉米秆一株（给 Tripo）
- 状态：通过（送 Tripo）
- Claude 审核（2026-10-28 凌晨，美术流水线会话）：通过：三穗带须、雄穗、宽叶；叶子多，Tripo 会简化。
- 输出文件：`concept/ART-146_corn_stalk_v1.png`
- 参考图：一张竖图（1024×1536）；浅灰纯色底，均匀柔光，无投影，无文字，无人物，无地面环境；块面清楚适合低多边形建模；画风：选定画风
- 尺寸依据：约 0.9 × 1.9 m 一株，秆、几片长叶、两三个玉米穗（带须）
- 内容：一株完整的玉米，正面偏三分之一视角，从底部的秆到顶上的雄穗占满竖画面（1024×1536）；两三个带黄绿苞叶和褐色须的玉米穗挂在秆上；叶子宽大、块面清楚；没有第二株、没有土地
- 提示词：

```text
One single corn (maize) stalk, full plant from the stem base to the tassel at the top, three-quarter front view, filling a tall frame: a sturdy green stalk, five or six long broad leaves, two or three ears of corn with yellow-green husks and brown silk hanging from the stalk. For a Munchkin cornfield in the land of Oz, storybook style, slightly plump and simple shapes. Plain light gray background, even soft studio light, no cast shadows, no text, no people, nothing else in frame; clean readable shapes suitable for low-poly 3D modelling. {STYLE}
```


- ChatGPT 备注：内置 image_gen，1024×1536，单株三穗、无地面，根部生成少许根须、籽粒与须较细，建模时可简化。

### [ART-147] 石井（带木架辘轳和瓦顶）（给 Tripo）
- 状态：已建模（Tripo）
- 建模：2026-10-28 06:30 Tripo H3.1 完成，5535 三角面，2.2 m 高，`Assets/_Project/Art/Environment/Ch2/SM_StoneWell.fbx` + `T_StoneWell_BaseColor.png`，源文件 `SourceArt/tripo/stone_well/`。
- Claude 审核（2026-10-28 凌晨，美术流水线会话）：通过：圆石井圈、双柱瓦顶、辘轳摇柄、木桶都有。
- 输出文件：`concept/ART-147_stone_well_v1.png`
- 参考图：一张，正面偏三分之一斜俯视；浅灰纯色底，均匀柔光，无投影，无文字，无人物，无地面环境；块面清楚适合低多边形建模；画风：选定画风
- 尺寸依据：井圈直径约 1.4 m 高 0.8 m，顶棚宽 1.7 m，整体高 2.2 m
- 内容：路边的圆形石砌水井，正面偏三分之一斜俯视：圆石井圈、两根木柱撑一个小瓦顶（蓝灰瓦）、横木辘轳带摇柄和绳子、绳上挂一只木桶；参考 ART-137 第二章总览图右上局部的井，但不要花坛篱笆和背景
- 提示词：

```text
A small round stone water well by a country road: a low circular wall of grey fieldstones, two wooden posts holding a little pitched roof of blue-grey tiles, a wooden windlass with a crank handle and a rope, a wooden bucket hanging from the rope. Three-quarter view from slightly above. Storybook Oz style, simple chunky shapes. Plain light gray background, even soft studio light, no cast shadows, no text, no people, nothing else in frame; clean readable shapes suitable for low-poly 3D modelling. {STYLE}
```


- ChatGPT 备注：内置 image_gen，1312×1199。井圈、木架、蓝灰瓦、辘轳、摇柄和木桶完整；顶部留白较窄，石材细节偏丰富，建模可简化。

### [ART-148] 干草堆（给 Tripo）
- 状态：已建模（Tripo）
- 建模：2026-10-28 06:30 Tripo H3.1 完成，2875 三角面，0.8 m 高，`Assets/_Project/Art/Environment/Ch2/SM_Haystack.fbx` + `T_Haystack_BaseColor.png`，源文件 `SourceArt/tripo/haystack/`。
- Claude 审核（2026-10-28 凌晨，美术流水线会话）：通过：圆顶大块面干草、顶上木桩、散草适量。
- 输出文件：`concept/ART-148_haystack_v1.png`
- 参考图：一张，正面偏三分之一斜俯视；浅灰纯色底，均匀柔光，无投影，无文字，无人物，无地面环境；块面清楚适合低多边形建模；画风：选定画风
- 尺寸依据：圆顶形，底径约 1 m 高 0.8 m（场景里再放大 1.5–2.2 倍）
- 内容：一座圆顶形的干草堆，中间一根木桩从顶上露出一截，正面偏三分之一斜俯视；金黄的干草成大块面、带一点散落的草茎，不要写实到每根草
- 提示词：

```text
A single round haystack: a dome of golden-yellow dry hay with a wooden pole poking out of the top, a few loose straws at the edges, hay in big simple masses (not every straw). Three-quarter view from slightly above. Storybook Oz farm style. Plain light gray background, even soft studio light, no cast shadows, no text, no people, nothing else in frame; clean readable shapes suitable for low-poly 3D modelling. {STYLE}
```

- ChatGPT 备注：内置 image_gen，1312×1199；单堆和木桩齐全，无地面。草丝偏密，建模需简化。

## O. 翡翠城（第六章）参考图（2026-10-28 凌晨，Claude 美术流水线会话；总指挥交办，清单和原著描述见 `docs/EMERALD_CITY_ASSETS.md`，画风统一按该文件第一节 + STYLE B；排在 ART-146~148 之后）




### [ART-150] 第六章总览：翡翠城
- 状态：通过作参考
- Claude 审核（2026-10-28 早，美术流水线会话）：通过作第六章总览参考：全景（城墙、大门、翡翠圆顶宫殿）+ 六局部 + 色板齐全，绿大理石 + 翡翠镶嵌 + 金边的调子定了。备注：文字是繁体且有出入，不作定稿文案；街上人物只作气氛，角色以 ART-166~168 为准。
- Claude 审核（2026-10-28 凌晨，美术流水线会话）：通过作第六章总览参考：版式对，一切泛绿、翡翠镶墙、穹顶宫殿、城门铃铛、糖果街、柠檬水车、绿胡子士兵、觐见室宝座、客房都在。文字是繁体需校对。
- 输出文件：`concept/ART-150_ch6_emerald_city_overview_v1.png`
- 版式：同 K 节（上半全景、下半六个局部、中英小字、五色色板）；参考版式 `SourceArt/reference/sac_little_prince/img_02_*.jpg`
- 六个局部：城门外看城（黄砖路尽头、绿城墙、绿光）；大门（翡翠镶框、铃铛和拉绳）；一条街（绿大理石房子、绿玻璃窗、小店、推车卖绿柠檬水）；宫殿正面（大门、台阶、柱廊、翡翠穹顶、绿胡子士兵）；觐见室（大圆厅高拱顶、翡翠、绿大理石宝座）；客房（绿床、小喷泉、衣柜、窗外花园）
- 画风：选定画风；一切都是绿的（透过绿眼镜看）：绿大理石、翡翠、绿玻璃，天空和阳光也泛绿
- 提示词：

```text
Scene overview sheet in the layout of a game art bible: one large panoramic three-quarter aerial view on top, six close-up detail panels below, short bilingual captions (Chinese and English) and a five-swatch colour palette at the bottom. The Emerald City from the 1900 book, seen through green spectacles so everything is green: a high thick wall of green marble studded with emeralds around a city of green marble houses with round-arched doors and green glass windows, streets paved with green marble blocks with emeralds in the joints, a great palace with an emerald dome in the centre; a faint green glow over everything, even the sky and the sun tinted green; happy citizens in green clothes, no horses or animals, little handcarts. Detail panels: the city seen from outside at the end of the yellow brick road; the great gate framed in emeralds with a bell and a bell-rope; a street with shops (green sweets and popcorn in a window) and a cart selling green lemonade; the palace front with steps, a colonnade and a soldier with a long green beard; the throne room, a great round hall with a high arched roof and a green marble throne glittering with gems; a guest room with a green bed, a little fountain spraying green perfume into a green marble basin, a wardrobe and a window onto a garden. No watermark, no signature. {STYLE}
```


- ChatGPT 备注：内置 image_gen，1448×1086。全景六局部和色板齐，绿调明显；青金色点缀较多，文字为繁体及模型生成需校对，城门拉绳不明显，仅作参考。

### [ART-151] EC_CityGate 翡翠城大门（给 Tripo）
- 状态：已建模（Tripo）
- 建模：2026-10-28 13:25 Tripo H3.1 完成，`Assets/_Project/Art/Environment/Ch6/SM_EC_CityGate.fbx，25551 面，9 m 高 × 10.85 宽，门扇合着（第六章用方块门叶），4K，底面中心原点、正面朝 +z，带 `T_<Name>_BaseColor.png`；源文件和截图 `SourceArt/tripo/<name>/`。
- Claude 审核（2026-10-28 早，美术流水线会话）：通过：翡翠镶边的双扇拱门、两侧门柱、右柱挂铃和拉绳，正面 + 四分之三两视角一致。
- Claude 审核（2026-10-28 凌晨，美术流水线会话）：通过：双扇门、翡翠门框门楣、铃铛拉绳、两侧墙墩，正立面 + 斜视两张清楚。
- 输出文件：`concept/ART-151_ec_citygate_v1.png`
- 参考图：斜视 + 正立面各一张（两张）；浅灰纯色底，均匀柔光，无投影，无文字，无人物，无地面环境；块面清楚适合低多边形建模；画风：选定画风
- 尺寸依据：门洞 4 宽 × 6 高，整体 8 × 9 m
- 内容：两扇厚门，门框门楣镶满翡翠，门边一只铃铛和拉绳；门关着
- 提示词：

```text
The great gate of the Emerald City: two thick closed doors in a tall arched gateway, the frame and lintel studded with large glittering emeralds set in green marble, a bell with a bell-rope beside the gate. Green marble wall stubs on either side. Everything green marble and emerald as seen through green spectacles. Plain light gray background, even soft studio light, no cast shadows, no text, no people, nothing else in frame; clean readable shapes suitable for low-poly 3D modelling. {STYLE}
```


- ChatGPT 备注：内置 image_gen，1774×887，拆 front 与 threequarter；两面闭门、钟和拉绳齐。建筑风格与宝石细节较华丽，角视略偏正，需审核。

### [ART-152] EC_WallSegment 城墙一段（给 Tripo）
- 状态：已建模（Tripo）
- 建模：2026-10-28 13:25 Tripo H3.1 完成，`Assets/_Project/Art/Environment/Ch6/SM_EC_WallSegment.fbx，6929 面，8 m 高、18.6 m 长四开间，2K，底面中心原点、正面朝 +z，带 `T_<Name>_BaseColor.png`；源文件和截图 `SourceArt/tripo/<name>/`。
- Claude 审核（2026-10-28 早，美术流水线会话）：通过：四开间一段，可平铺拼接，顶上翡翠尖饰、檐下一排翡翠。
- Claude 审核（2026-10-28 凌晨，美术流水线会话）：通过：一段四跨、上沿翡翠、顶部走道护墙，两端平切可拼接。
- 输出文件：`concept/ART-152_ec_wallsegment_v1.png`
- 参考图：一段正面一张；浅灰纯色底，均匀柔光，无投影，无文字，无人物，无地面环境；块面清楚适合低多边形建模；画风：选定画风
- 尺寸依据：10 长 × 8 高 × 2 厚 m，可重复拼接
- 内容：绿大理石砌块城墙一段，上沿一排翡翠，顶部走道和矮护墙；两端平切便于拼接
- 提示词：

```text
One straight segment of the Emerald City wall: green marble blocks, a row of emeralds along the top edge, a walkway with a low parapet on top; both ends cut flat so copies can be joined end to end. Everything green marble and emerald as seen through green spectacles. Plain light gray background, even soft studio light, no cast shadows, no text, no people, nothing else in frame; clean readable shapes suitable for low-poly 3D modelling. {STYLE}
```


- ChatGPT 备注：内置 image_gen，1536×1024。宝石、顶部走道护墙完整；两端形成突出的装饰柱而非平切，直接重复拼接需建模时修正。

### [ART-153] EC_GateRoom 门房（给 Tripo）
- 状态：已建模（Tripo）
- 建模：2026-10-28 13:25 Tripo H3.1 完成，`Assets/_Project/Art/Environment/Ch6/SM_EC_GateRoom.fbx，21214 面，7 m 宽外壳、5.1 m 高，只有外观，4K，底面中心原点、正面朝 +z，带 `T_<Name>_BaseColor.png`；源文件和截图 `SourceArt/tripo/<name>/`。
- Claude 审核（2026-10-28 早，美术流水线会话）：通过：外观（尖顶门房、绿门、铜环）+ 剖面内景（桌凳、灯）两张。备注：内景的眼镜箱以 ART-154 为准。
- Claude 审核（2026-10-28 凌晨，美术流水线会话）：通过：外观小石屋 + 内景剖面（高拱顶、翡翠、桌凳、灯）都对。
- 输出文件：`concept/ART-153_ec_gateroom_v1.png`
- 参考图：内景斜视 + 外观（两张）；浅灰纯色底，均匀柔光，无投影，无文字，无人物，无地面环境；块面清楚适合低多边形建模；画风：选定画风
- 尺寸依据：6 × 6 × 7 高（内空）
- 内容：门内高拱顶小房间：翡翠嵌墙、一张桌、大箱子的位置；外观是贴在城墙内侧的小石屋
- 提示词：

```text
The gatekeeper's room just inside the Emerald City gate: a small room with a high arched ceiling, walls set with emeralds, a plain table, space for a large chest; and its outside, a small green marble house against the inner wall. Everything green marble and emerald as seen through green spectacles. Plain light gray background, even soft studio light, no cast shadows, no text, no people, nothing else in frame; clean readable shapes suitable for low-poly 3D modelling. {STYLE}
```


- ChatGPT 备注：内置 image_gen，1774×887，拆 exterior / interior；室内高拱和桌子齐，外观较教堂化，室内外门窗/屋顶可能不完全一致，需审核。

### [ART-154] EC_SpectacleChest 眼镜箱（给 Tripo）
- 状态：通过（送 Tripo）
- Claude 审核（2026-10-28 早，美术流水线会话）：通过：铜包角木箱，箱里堆满带小锁的绿眼镜，和原著「箱子里全是眼镜」一致。
- Claude 审核（2026-10-28 凌晨，美术流水线会话）：通过：开盖木箱堆满各尺寸绿眼镜，金带小锁可见。
- 输出文件：`concept/ART-154_ec_spectaclechest_v1.png`
- 参考图：一张（开盖）；浅灰纯色底，均匀柔光，无投影，无文字，无人物，无地面环境；块面清楚适合低多边形建模；画风：选定画风
- 尺寸依据：1.2 × 0.7 × 0.8 m
- 内容：大木箱开着盖，里面各种尺寸的绿色眼镜堆满
- 提示词：

```text
A big wooden chest with its lid open, filled to the brim with green spectacles of every size, each with two gold bands and a tiny lock. Everything green marble and emerald as seen through green spectacles. Plain light gray background, even soft studio light, no cast shadows, no text, no people, nothing else in frame; clean readable shapes suitable for low-poly 3D modelling. {STYLE}
```


- ChatGPT 备注：内置 image_gen，1312×1199。箱盖开、绿镜与锁齐；镜片大多像单镜片，眼镜配对和两条带不清，木箱偏棕，需审核。

### [ART-155] EC_Spectacles 绿眼镜一副（给 Tripo）
- 状态：通过（送 Tripo）
- Claude 审核（2026-10-28 早，美术流水线会话）：通过：两片圆绿镜片、金框、后面两条金带和小锁，就是原著里锁在头上的那副。
- Claude 审核（2026-10-28 凌晨，美术流水线会话）：通过：圆绿镜片、双金带、脑后小锁，特写清楚。
- 输出文件：`concept/ART-155_ec_spectacles_v1.png`
- 参考图：特写一张；浅灰纯色底，均匀柔光，无投影，无文字，无人物，无地面环境；块面清楚适合低多边形建模；画风：选定画风
- 尺寸依据：0.15 m 宽
- 内容：绿色镜片的眼镜，两条金带在脑后扣住，一把小锁
- 提示词：

```text
A single pair of green spectacles: round green lenses, two gold bands that pass around the back of the head and fasten with a tiny gold lock. Close-up, three-quarter view. Everything green marble and emerald as seen through green spectacles. Plain light gray background, even soft studio light, no cast shadows, no text, no people, nothing else in frame; clean readable shapes suitable for low-poly 3D modelling. {STYLE}
```


- ChatGPT 备注：内置 image_gen，1536×1024；一副双绿镜片、两金带与后锁齐，镜片切面偏宝石感，细带建模需审核。

### [ART-156] EC_House_A 民居 A（给 Tripo）
- 状态：通过（送 Tripo）
- Claude 审核（2026-10-28 早，美术流水线会话）：通过：两层绿大理石民居，圆拱绿玻璃窗、顶上小圆顶，正面 + 四分之三一致。
- Claude 审核（2026-10-28 凌晨，美术流水线会话）：通过：两层绿大理石、圆拱门窗、绿玻璃、翡翠点缀、小穹顶；正立面 + 斜视。
- 输出文件：`concept/ART-156_ec_house_a_v1.png`
- 参考图：斜视 + 正立面（两张）；浅灰纯色底，均匀柔光，无投影，无文字，无人物，无地面环境；块面清楚适合低多边形建模；画风：选定画风
- 尺寸依据：8 × 8 × 9 m，两层
- 内容：绿大理石两层民居，圆拱门窗，绿玻璃窗，墙上翡翠点缀，平顶或小穹顶
- 提示词：

```text
A two-storey town house of green marble in the Emerald City: round-arched door and windows with green glass, emeralds set into the walls, a small green dome or flat roof with a parapet. Everything green marble and emerald as seen through green spectacles. Plain light gray background, even soft studio light, no cast shadows, no text, no people, nothing else in frame; clean readable shapes suitable for low-poly 3D modelling. {STYLE}
```


- ChatGPT 备注：内置 image_gen，1536×1024，拆 front / threequarter；两层、穹顶、拱窗齐，细节跨视角需审核。

### [ART-157] EC_House_B 民居 B（给 Tripo）
- 状态：通过（送 Tripo）
- Claude 审核（2026-10-28 早，美术流水线会话）：通过：三层带阳台的民居 B，和 A 能区分开，窗形和翡翠饰统一。
- Claude 审核（2026-10-28 凌晨，美术流水线会话）：通过：三层带阳台栏杆，正立面 + 斜视。
- 输出文件：`concept/ART-157_ec_house_b_v1.png`
- 参考图：斜视 + 正立面（两张）；浅灰纯色底，均匀柔光，无投影，无文字，无人物，无地面环境；块面清楚适合低多边形建模；画风：选定画风
- 尺寸依据：8 × 8 × 12 m，三层带阳台
- 内容：绿大理石三层民居，带阳台和栏杆，圆拱窗，翡翠点缀
- 提示词：

```text
A three-storey green marble town house with a balcony and railing on the upper floor, round-arched windows with green glass, emeralds set into the walls. Everything green marble and emerald as seen through green spectacles. Plain light gray background, even soft studio light, no cast shadows, no text, no people, nothing else in frame; clean readable shapes suitable for low-poly 3D modelling. {STYLE}
```


- ChatGPT 备注：内置 image_gen，1536×1024；拆 front / threequarter，三层与阳台齐。宝石、栏杆细节较多，建模时可简化。

### [ART-158] EC_Shop_Sweets 糖果店门面（给 Tripo）
- 状态：通过（送 Tripo）
- Claude 审核（2026-10-28 早，美术流水线会话）：通过：圆弧橱窗、绿条纹雨篷、挂牌、玻璃罐里的绿糖果，门面可贴在民居墙上。
- 输出文件：`concept/ART-158_ec_shop_sweets_v1.png`
- 参考图：正立面 + 斜视（两张）；浅灰纯色底，均匀柔光，无投影，无文字，无人物，无地面环境；块面清楚适合低多边形建模；画风：选定画风
- 尺寸依据：6 × 5 × 6 m
- 内容：小店门面：橱窗里陈列绿糖果、绿爆米花，门上绿遮阳篷
- 提示词：

```text
A small shop front of green marble: a bay window displaying green sweets and green popcorn in jars and trays, a green awning over the door, a little sign without text. Everything green marble and emerald as seen through green spectacles. Plain light gray background, even soft studio light, no cast shadows, no text, no people, nothing else in frame; clean readable shapes suitable for low-poly 3D modelling. {STYLE}
```


- ChatGPT 备注：内置 image_gen，1774×887；拆 front / threequarter，绿糖果、遮阳篷齐；爆米花不明显，糖罐细节建模需简化。

### [ART-159] EC_LemonadeCart 柠檬水车（给 Tripo）
- 状态：通过（送 Tripo）
- Claude 审核（2026-10-28 早，美术流水线会话）：通过：带绿条纹篷的双轮推车、玻璃饮水罐、杯子、柠檬筐，块面清楚。
- 输出文件：`concept/ART-159_ec_lemonadecart_v1.png`
- 参考图：一张；浅灰纯色底，均匀柔光，无投影，无文字，无人物，无地面环境；块面清楚适合低多边形建模；画风：选定画风
- 尺寸依据：1.6 × 0.9 × 1.4 m
- 内容：卖绿柠檬水的小推车：两轮木车、壶、几只玻璃杯、一块小遮阳布
- 提示词：

```text
A small two-wheeled wooden handcart for selling green lemonade: a big glass jug of green lemonade, a few glasses, a little canopy; painted green with brass fittings. Everything green marble and emerald as seen through green spectacles. Plain light gray background, even soft studio light, no cast shadows, no text, no people, nothing else in frame; clean readable shapes suitable for low-poly 3D modelling. {STYLE}
```


- ChatGPT 备注：内置 image_gen，1312×1199；两轮车、饮料壶、杯与篷齐，额外有柠檬装饰，构造偏精细。

### [ART-160] EC_PalaceFacade 宫殿正面（给 Tripo）
- 状态：已建模（Tripo）
- 建模：2026-10-28 13:25 Tripo H3.1 完成，`Assets/_Project/Art/Environment/Ch6/SM_EC_PalaceFacade.fbx，38011 面，35 宽 × 40 深 × 33 高（整座宫殿含穹顶和前台阶，台阶端朝 +z），4K，底面中心原点、正面朝 +z，带 `T_<Name>_BaseColor.png`；源文件和截图 `SourceArt/tripo/<name>/`。
- Claude 审核（2026-10-28 早，美术流水线会话）：通过：正面 / 四分之三 / 顶视三张一致，大翡翠圆顶 + 四角小塔 + 大台阶 + 柱廊；体量大，Tripo 分块生成（主体一块、台阶一块）。
- 输出文件：`concept/ART-160_ec_palacefacade_v1.png`
- 参考图：正立面 + 斜视 + 俯视（三张）；浅灰纯色底，均匀柔光，无投影，无文字，无人物，无地面环境；块面清楚适合低多边形建模；画风：选定画风
- 尺寸依据：40 × 20 × 25 m 高
- 内容：宫殿正面：大门、宽台阶、两侧柱廊、上方大翡翠穹顶；绿大理石镶翡翠
- 提示词：

```text
The front of the Palace of Oz: a wide flight of steps, a great central door, colonnades on both sides, a huge emerald dome above, all green marble studded with emeralds. Everything green marble and emerald as seen through green spectacles. Plain light gray background, even soft studio light, no cast shadows, no text, no people, nothing else in frame; clean readable shapes suitable for low-poly 3D modelling. {STYLE}
```


- ChatGPT 备注：内置 image_gen，1942×809，拆 front / threequarter / top；俯视视角有透视、三视建筑细节略变，白金色较显眼，低模细节偏多。

### [ART-161] EC_PalaceGate 宫殿大门（给 Tripo）
- 状态：已建模（Tripo）
- 建模：2026-10-28 13:25 Tripo H3.1 完成，`Assets/_Project/Art/Environment/Ch6/SM_EC_PalaceGate.fbx，4894 面，7 m 高 × 5.4 宽，门扇合着（分部件模式不出贴图，没用），2K，底面中心原点、正面朝 +z，带 `T_<Name>_BaseColor.png`；源文件和截图 `SourceArt/tripo/<name>/`。
- Claude 审核（2026-10-28 早，美术流水线会话）：通过：圆拱双扇绿门，门把和拱顶翡翠，跟 ART-151 城门能区分（无铃）。
- 输出文件：`concept/ART-161_ec_palacegate_v1.png`
- 参考图：一张；浅灰纯色底，均匀柔光，无投影，无文字，无人物，无地面环境；块面清楚适合低多边形建模；画风：选定画风
- 尺寸依据：5 × 7 m
- 内容：宫殿正门两扇，绿大理石框镶翡翠，门扇浮雕
- 提示词：

```text
The palace's great double door: green marble frame set with emeralds, two tall door leaves with simple raised panels, closed. Everything green marble and emerald as seen through green spectacles. Plain light gray background, even soft studio light, no cast shadows, no text, no people, nothing else in frame; clean readable shapes suitable for low-poly 3D modelling. {STYLE}
```


- ChatGPT 备注：内置 image_gen，1199×1312，绿色双门与宝石框齐；角度略正、金边明显，供审核。

### [ART-162] EC_ThroneRoom 觐见室内景（给 Tripo）
- 状态：通过作参考
- Claude 审核（2026-10-28 早，美术流水线会话）：通过作觐见室参考（剖面 + 穹顶仰视）：圆厅、尖拱窗、地面翡翠镶嵌、穹顶天窗。宝座以 ART-163 为准。
- 输出文件：`concept/ART-162_ec_throneroom_v1.png`
- 参考图：内景斜视 + 仰视穹顶（两张）；浅灰纯色底，均匀柔光，无投影，无文字，无人物，无地面环境；块面清楚适合低多边形建模；画风：选定画风
- 尺寸依据：24 径 × 18 高 内空
- 内容：大圆厅、高拱顶，墙顶地都镶大翡翠，正中绿大理石宝座（宝座另有单图）；光从顶上来
- 提示词：

```text
The throne room of Oz: a great round hall with a high arched ceiling, walls, ceiling and floor set with large emeralds, a green marble throne in the centre, light from above; empty of people. Everything green marble and emerald as seen through green spectacles. Plain light gray background, even soft studio light, no cast shadows, no text, no people, nothing else in frame; clean readable shapes suitable for low-poly 3D modelling. {STYLE}
```


- ChatGPT 备注：内置 image_gen，1774×887；拆 interior / ceiling，两视在穹顶宝石布局不完全一致，供概念建模审核。

### [ART-163] EC_Throne 宝座（给 Tripo）
- 状态：已建模（Tripo）
- 建模：2026-10-28 13:25 Tripo H3.1 完成，`Assets/_Project/Art/Environment/Ch6/SM_EC_Throne.fbx，7001 面，3.5 m 高、3 m 宽（含圆台座），2K，底面中心原点、正面朝 +z，带 `T_<Name>_BaseColor.png`；源文件和截图 `SourceArt/tripo/<name>/`。
- Claude 审核（2026-10-28 早，美术流水线会话）：通过：带圆形台座的翡翠宝座，正面 + 四分之三一致，扶手和靠背翡翠清楚。
- 输出文件：`concept/ART-163_ec_throne_v1.png`
- 参考图：正面 + 斜视（两张）；浅灰纯色底，均匀柔光，无投影，无文字，无人物，无地面环境；块面清楚适合低多边形建模；画风：选定画风
- 尺寸依据：2 × 2 × 3.5 m
- 内容：绿大理石宝座，椅子的形状，嵌满宝石
- 提示词：

```text
A throne of green marble shaped like a big chair, set with glittering gems, on a low round dais. Everything green marble and emerald as seen through green spectacles. Plain light gray background, even soft studio light, no cast shadows, no text, no people, nothing else in frame; clean readable shapes suitable for low-poly 3D modelling. {STYLE}
```


- ChatGPT 备注：内置 image_gen，1536×1024；拆 front / threequarter；绿色宝座与圆台齐，细节偏多，供审核。

### [ART-164] EC_Screen 屏风（给 Tripo）
- 状态：通过（送 Tripo）
- Claude 审核（2026-10-28 早，美术流水线会话）：通过：三折金框绿面屏风，合页清楚，可单独建。
- 输出文件：`concept/ART-164_ec_screen_v1.png`
- 参考图：一张；浅灰纯色底，均匀柔光，无投影，无文字，无人物，无地面环境；块面清楚适合低多边形建模；画风：选定画风
- 尺寸依据：3 × 0.1 × 2.5 m
- 内容：宝座旁的折叠屏风，绿底金边，后面能藏一个人
- 提示词：

```text
A folding screen of three panels, green with gold edges, tall enough to hide a man, standing beside a throne (screen only). Everything green marble and emerald as seen through green spectacles. Plain light gray background, even soft studio light, no cast shadows, no text, no people, nothing else in frame; clean readable shapes suitable for low-poly 3D modelling. {STYLE}
```


- ChatGPT 备注：内置 image_gen，1214×1295，三片绿底金边齐；高宽比例可能比原标 3×2.5 m 窄，供审核。

### [ART-165] OZ_GreatHead 巨大的头（给 Tripo）
- 状态：已建模（Tripo）
- 建模：2026-10-28 13:25 Tripo H3.1 完成，`Assets/_Project/Art/Environment/Ch6/SM_OZ_GreatHead.fbx，19198 面，3 m 高，单件（眼口未分件），4K，底面中心原点、正面朝 +z，带 `T_<Name>_BaseColor.png`；源文件和截图 `SourceArt/tripo/<name>/`。
- Claude 审核（2026-10-28 早，美术流水线会话）：通过：光头绿巨头，正面 + 侧面；Tripo 多视图两张够用。备注：只要头，没有身体，符合原著。
- 输出文件：`concept/ART-165_oz_greathead_v1.png`
- 参考图：正面 + 侧面（两张）；浅灰纯色底，均匀柔光，无投影，无文字，无人物，无地面环境；块面清楚适合低多边形建模；画风：选定画风
- 尺寸依据：头高 3 m
- 内容：奥兹的化身：一个光头的巨大头颅，没有身体，眼睛大而能转、嘴会动；表情庄严
- 提示词：

```text
The Great Head of Oz: an enormous bald head with no body, large eyes and a mouth, a solemn expression, hovering just above a green marble throne (head only, front and side views). Everything green marble and emerald as seen through green spectacles. Plain light gray background, even soft studio light, no cast shadows, no text, no people, nothing else in frame; clean readable shapes suitable for low-poly 3D modelling. {STYLE}
```


- ChatGPT 备注：内置 image_gen，1536×1024；拆 front / side，光头无身体。皮肤皱纹和眼睛较写实，神情可能偏严肃，需审核与低模简化。

### [ART-166] OZ_LittleOldMan 小老头奥兹（四视图）（给 Tripo）
- 状态：通过（送 Tripo）
- Claude 审核（2026-10-28 早，美术流水线会话）：通过：四视图一致，秃顶白发小老头、马甲、卷袖，A-pose；Tripo P2.0 + 绑骨可用。
- 输出文件：`concept/ART-166_oz_littleoldman_v1.png`
- 参考图：A-pose 四视图（整图 + 拆四张）；浅灰纯色底，均匀柔光，无投影，无文字，无人物，无地面环境；块面清楚适合低多边形建模；画风：选定画风
- 尺寸依据：1.6 m
- 内容：秃顶、满脸皱纹的小老头，普通旧衣，神情尴尬温和；人形绑骨
- 提示词：

```text
Character turnaround sheet for a 3D game model, four full-body views in a row: front, left side, back, right side, A-pose, identical in every view, orthographic. A little old bald man with a wrinkled, kindly, embarrassed face, in plain worn old clothes (waistcoat, trousers, shoes), the Wizard of Oz revealed as an ordinary man. Everything green marble and emerald as seen through green spectacles. Plain light gray background, even soft studio light, no cast shadows, no text, no people, nothing else in frame; clean readable shapes suitable for low-poly 3D modelling. {STYLE}
```


- ChatGPT 备注：内置 image_gen，1774×887；按间隙非等分拆四视，背面无脸。秃顶但两侧白发，姿势较窄，肤色未明显变绿、服饰较整齐，需审核。

### [ART-167] EC_GateGuardian 门卫（四视图）（给 Tripo）
- 状态：通过（送 Tripo）
- Claude 审核（2026-10-28 早，美术流水线会话）：通过：四视图一致，绿高帽、绿长外套、腰间金钥匙，A-pose。
- 输出文件：`concept/ART-167_ec_gateguardian_v1.png`
- 参考图：A-pose 四视图（整图 + 拆四张）；浅灰纯色底，均匀柔光，无投影，无文字，无人物，无地面环境；块面清楚适合低多边形建模；画风：选定画风
- 尺寸依据：1.75 m
- 内容：翡翠城门卫：绿衣绿皮肤，腰上挂钥匙，友善
- 提示词：

```text
Character turnaround sheet for a 3D game model, four full-body views in a row: front, left side, back, right side, A-pose, identical in every view, orthographic. The Guardian of the Gates of the Emerald City: a friendly man dressed all in green, with a greenish skin tint, a small key on his belt. Everything green marble and emerald as seen through green spectacles. Plain light gray background, even soft studio light, no cast shadows, no text, no people, nothing else in frame; clean readable shapes suitable for low-poly 3D modelling. {STYLE}
```


- ChatGPT 备注：内置 image_gen，1774×887；按四等分拆视图。绿肤绿衣和腰钥匙齐，背面无脸；加了高帽和胡子、金边与褐靴，需审核。

### [ART-168] EC_Soldier 绿胡子士兵（四视图）（给 Tripo）
- 状态：通过（送 Tripo）
- Claude 审核（2026-10-28 早，美术流水线会话）：通过：四视图一致，绿长胡到腰带、绿军装铜扣、肩上背长枪，A-pose。备注：侧视里枪略偏，建模后对一下。
- 输出文件：`concept/ART-168_ec_soldier_v1.png`
- 参考图：A-pose 四视图（整图 + 拆四张）；浅灰纯色底，均匀柔光，无投影，无文字，无人物，无地面环境；块面清楚适合低多边形建模；画风：选定画风
- 尺寸依据：1.8 m
- 内容：长绿胡子、绿军装、肩上一支老式长枪
- 提示词：

```text
Character turnaround sheet for a 3D game model, four full-body views in a row: front, left side, back, right side, A-pose, identical in every view, orthographic. The soldier with the green whiskers: a long green beard down to his belt, a green military uniform with brass buttons, an old-fashioned long musket on his shoulder. Everything green marble and emerald as seen through green spectacles. Plain light gray background, even soft studio light, no cast shadows, no text, no people, nothing else in frame; clean readable shapes suitable for low-poly 3D modelling. {STYLE}
```

## P. 章节标题卡插画（2026-10-28，"沿着黄砖路"会话；总指挥交办，由总指挥在 CHANNEL 发单）

> 每章开头的标题卡现在整章共用序章那张灰色堪萨斯原野（`UI_PrologueCard`）。改成一章一张：横幅 16:9（2048x1152），全幅插画，**画面下方三分之一留得安静**（章名字图、装饰线和一行简介叠在那里），顶部中间也别放重要东西（"第 N 章 · 共 8 章"）。图里**不要任何文字**、水印、签名。画风 `{STYLE}`，和序章卡同一种绘本质感、晴朗通透；人物小、远、背影或侧影，避免脸部特写。照原著，不是 1939 年电影（银鞋不是红宝石鞋）。交付文件名 `concept/ART-1xx_card_chN_v1.png`；Claude 审核通过后放进 `Assets/_Project/Art/UI/UI_Card_ChN.png`，生成器下次重建自动用上（`Hud.m_CardPaintings`，没有就退回序章图）。

- ChatGPT 备注：内置 image_gen，2172×724；四等分拆图，背面无脸，绿长胡子、军装、背枪齐。枪的位置与侧视略变、人物手指较少，建模前审核。


### [ART-175] 第一章卡：奥兹国的第一天
- 状态：通过（入库）
- Claude 审核（2026-10-28 早，美术流水线会话）：通过（v3）：小屋、三位芒奇金人和北方女巫、门口的多萝西和托托、三色螺旋广场（第一章既定设计，ART-136 同款）、小溪、鸟树。入库 `Assets/_Project/Art/UI/UI_Card_Ch1.png`。
- 参考：`concept/ART-136_ch1_meadow_overview_v2.png`
- 内容：灰色小木屋落在一片明亮的草地上，小溪、彩色的花和鸟树，远处三色螺旋砖广场和一条向南的黄砖路；三个芒奇金人和北方的好女巫小小地站在屋前，多萝西和托托站在门口。晨光，饱和、清透。


- ChatGPT 备注：内置 image_gen，v1 女巫与芒奇金服色错误，v2 更正但误去多萝西，推荐 v3 补回角色：`concept/ART-175_card_ch1_v3.png`，1672×941，下方暗草留白，人物仍偏大，狗细节小，需审核。

### [ART-176] 第二章卡：稻草人
- 状态：通过（入库）
- Claude 审核（2026-10-28 早，美术流水线会话）：通过：杆上的稻草人、乌鸦、玉米地、石井、蓝篱笆，多萝西背影小而远。入库 `UI_Card_Ch2.png`。
- 参考：`concept/ART-137_ch2_cornfield_overview_v1.png`
- 内容：午后偏暖的阳光，黄砖路穿过芒奇金人的田野、蓝篱笆和圆顶小屋；路边一大片比人高的玉米，玉米地中央木杆上挂着稻草人（蓝色旧衣、尖帽、画的脸），两三只乌鸦；多萝西和托托在路上，小，背影。


- ChatGPT 备注：内置 image_gen，1672×941，人物偏小、前景留暗；稻草人靠前较大，蓝篱与玉米、乌鸦齐，待审核。

### [ART-177] 第三章卡：铁皮人
- 状态：通过（入库）
- Claude 审核（2026-10-28 早，美术流水线会话）：通过：举斧的铁皮人、半砍的树、林中木屋、光柱。入库 `UI_Card_Ch3.png`。
- 参考：`concept/ART-138_ch3_forest_overview_v1.png`
- 内容：高大密林里的黄砖路，几道阳光从树冠缝里落下；路旁一小片林间空地上，铁皮人举着斧头锈在原地（锈只在关节，按 ART-134），一棵砍了一半的树；远处一间小木屋。安静、略带忧伤，但不阴暗。


- ChatGPT 备注：内置 image_gen，1672×941，前景暗、森林小屋与举斧铁皮人可见；锈有少量落在躯干，暖光较强，供审核。

### [ART-178] 第四章卡：胆小的狮子
- 状态：通过（入库）
- Claude 审核（2026-10-28 早，美术流水线会话）：通过：四人过倒木桥、狮子、峡谷。备注：远处翡翠城清楚了一点，可接受。入库 `UI_Card_Ch4.png`。
- 参考：`concept/ART-142_ch4_deep_forest_overview_v1.png`
- 内容：更深更暗的林子，黄砖路上落满枯枝；一道深沟上横着一棵倒树当桥，远处能看到河；狮子在路边，尾巴卷着、低着头，有点难为情；多萝西、稻草人、铁皮人和托托小小地在桥这一头。


- ChatGPT 备注：内置 image_gen，1672×941，树桥、河与伙伴齐；远处翡翠城过清楚，下方砖路细节较多、文字区需验证。

### [ART-179] 第五章卡：罂粟花田
- 状态：通过（入库）
- Claude 审核（2026-10-28 早，美术流水线会话）：通过（v2）：银鞋、铁皮人和稻草人抬着睡着的多萝西、睡狮、田鼠。入库 `UI_Card_Ch5.png`。
- 参考：PRD 第 5 节第 5 章；原著第八、九章
- 内容：一望无际的鲜红罂粟花田，远处地平线上隐约一点绿光（翡翠城，只要一点光，不要清晰城堡）；花田里多萝西和狮子睡倒的小身影，稻草人和铁皮人抬着多萝西往外走；一群田鼠从花间探头。梦一样的午后。


- ChatGPT 备注：内置 image_gen，1672×941；v1 错出红鞋，推荐 v2 定向改银鞋 `concept/ART-179_card_ch5_v2.png`；人物偏大、未见托托、前景暗，需审核。

### [ART-180] 第六章卡：翡翠城
- 状态：通过（入库）
- Claude 审核（2026-10-28 早，美术流水线会话）：通过（v2）：翡翠城门、门铃、戴绿眼镜的门卫、四人背影。发带像蝴蝶结无妨。入库 `UI_Card_Ch6.png`。
- 参考：`docs/EMERALD_CITY_ASSETS.md` 第一节
- 内容：翡翠城的城墙和绿色的门在晴朗的天空下闪着绿光，城门前站着戴绿色眼镜的守门人；一行四人加托托站在门前，小，背影。整体绿色，但天和地仍有别的颜色，不要满屏同一种绿。


- ChatGPT 备注：内置 image_gen，1672×941；v2 稍压暗底部，发带仍近似蝴蝶结需审核，人物偏大、顶部建筑占画面，待定稿。

### [ART-181] 第七章卡：西方女巫
- 状态：通过（入库）
- Claude 审核（2026-10-28 早，美术流水线会话）：通过：黄色温基原野、飞猴、远处城堡、女巫剪影带伞。入库 `UI_Card_Ch7.png`。
- 参考：原著第十二章
- 内容：西方的黄色荒原和远处女巫的城堡，天上一群飞猴的剪影；风大、云快，有点紧张但仍是绘本的温度，不恐怖。女巫只有一只眼、戴着帽子、拿着伞，远远一个小剪影即可。


- ChatGPT 备注：内置 image_gen，1672×941；远景女巫眼睛不可辨，手持物形似伞，飞猴轮廓偏凶，需审核。

### [ART-182] 第八章卡：回家
- 状态：通过（入库）
- Claude 审核（2026-10-28 早，美术流水线会话）：通过：红色奎德林宫殿、抱托托的多萝西望着夕阳和黄砖路、银鞋；不需要碰鞋跟动作。入库 `UI_Card_Ch8.png`。
- 参考：原著第二十三、二十四章
- 内容：南方的好女巫格琳达的红色宫殿和花园，傍晚的金光；多萝西穿着银鞋，抱着托托，鞋跟要碰三下的那一刻（只画姿态，不画特效光束）；远处一条通向地平线的路，暗示回到堪萨斯。温暖、圆满。

## Q. 第五章 · 罂粟花田（2026-10-28 凌晨，Claude 第五章工作会话）

> 第五章「罂粟花田」的灰盒已能从地图进入、从头玩到尾（`docs/chapters/ch5_poppy_field.md`，`Ch5Builder.cs`）。鹳、野猫、田鼠女王和田鼠、木筏、小推车现在都是方块替身，等下面四张图。画面以 `docs/REFERENCE_SAC.md` 为准，先读第 B 节。排在 ART-151~168 之后。

- ChatGPT 备注：内置 image_gen，1672×941；银鞋、抱托托和红宫殿可见，但脚跟轻碰动作不清，头发疑似双束，待审核。


### [ART-170] 第五章总览：大河、木筏与罂粟花田
- 状态：通过作参考
- Claude 审核（2026-10-28 早，美术流水线会话）：通过作第五章总览参考：河、筏、罂粟海、果园和六局部齐全。备注（Codex 自查属实）：局部 3 稻草人该抱着插在河里的直杆、筏子漂走；局部 4 铁皮人该抓狮尾；多萝西的鞋要银色；文字不作定稿文案。
- 为什么：第 K 节的规矩，每章要有一张总览参考图再调画面；第五章灰盒已搭好，靠它定调色、河岸细节和花的造型。版式照 ART-136 / ART-142（`SourceArt/reference/sac_little_prince/img_02_*.jpg`）。
- 输出文件：`concept/ART-170_ch5_poppy_field_overview_v1.png`
- 尺寸：2048x1536，横版；上半一张斜俯视三分之一角度的全景，下半 6 个贴近地面视角的局部小图，右侧一两句中英说明，底部 5 色色板。晴朗、通透、饱和，硬阴影，不要雾蒙蒙。
- 全景内容：一条宽阔湍急的大河自西向东横贯画面；南岸是黑森林的边缘，黄砖路从森林里出来到岸边就断了；岸边一只用圆木和木钉拼成的木筏；北岸下游很远处是木筏靠岸的草地；从那里沿岸往西，草地渐渐被大片大片鲜红的罂粟盖满，越靠近黄砖路越密；黄砖路从北岸的一小块绿草地继续向北；远处一排果树。河中央一根撑杆上挂着稻草人；一只白鹳在上空。
- 六个局部：铁皮人在岸边砍小树、旁边是拼了一半的木筏；五人在木筏上（多萝西抱着托托坐中间，稻草人和铁皮人撑杆，狮子趴在尾部）；稻草人抱着插在河里的杆子，筏子漂远；狮子在水里游、铁皮人抓着他的尾巴拖着筏；多萝西和托托倒在鲜红的罂粟花丛里，稻草人和铁皮人抬起她；几千只田鼠拉着小木车把狮子拖出花田，田鼠女王戴着小王冠站在前面。
- 画风：选定画风
- 提示词：

```text
Scene overview sheet in the layout of a game art bible: one large panoramic three-quarter aerial view on top, six close-up detail panels below, short bilingual captions (Chinese and English) and a five-swatch colour palette at the bottom. The land of Oz under a clear blue sky, hard bright sunlight, saturated greens, no haze. A broad, swift river runs from west to east across the picture; on the south bank the edge of a dark forest, where a yellow brick road comes out of the trees and stops at the water; a raft of logs pinned together lies at the water's edge. On the north bank, far downstream, a green landing; from there westward along the bank the grass gives way to vast beds of scarlet poppies, thicker and thicker toward the road; the yellow brick road goes on north from a small green meadow by the river; fruit trees in the distance. In the middle of the river a scarecrow clings to a pole; a white stork flies overhead. Detail panels: a man of tin chopping a small tree beside the half-built raft; the whole party on the raft (a small girl holding a little black dog in the middle, the scarecrow and the tin man with long poles, a great lion lying at the stern); the scarecrow hanging on his pole as the raft drifts away; the lion swimming with the tin man holding his tail, towing the raft; the girl and the dog asleep among dazzling red poppies while the scarecrow and the tin man lift her; thousands of grey field mice harnessed to a little wooden truck hauling the sleeping lion out of the flowers, their crowned queen in front. No watermark, no signature. {STYLE}
```


- ChatGPT 备注：内置 image_gen，1448×1086；一全景六局部齐。稻草人抱横杆漂浮而非抱直立杆，铁皮人抓杆而非狮尾，旁白文字需校对，仅作气氛参考。

### [ART-171] 田鼠女王和田鼠（给 Tripo，第五章配角）
- 状态：已建模（Tripo）
- 建模：2026-10-28 13:40 Tripo P2.0 多视图完成（不绑骨），`Assets/_Project/Art/Environment/Ch5/``SM_MouseQueen.fbx`（8602 面，0.30 m 长含尾，戴金冠）+ `SM_FieldMouse.fbx`（8277 面，0.22 m 长），底面中心原点、头朝 +z，带 `T_<Name>_BaseColor.png`（4K）；源文件和截图 `SourceArt/tripo/<name>/`。
- Claude 审核（2026-10-28 早，美术流水线会话）：通过（用 v2 女王 + v1 普通鼠）：四足站姿清楚（正面是四足站、不是坐），小金冠在女王头上；毛发细节 Tripo 会简化。
- 为什么：第五章第九章的主角们：一只戴小王冠的灰田鼠女王和几千只田鼠（游戏里四十只，同一个模型实例化），现在是 12 cm 的灰方块。
- 输出文件：`concept/ART-171_field_mouse_queen_turnaround_v1.png`，拆成 `_front` `_left` `_back` `_right`；另一张 `concept/ART-171b_field_mouse_turnaround_v1.png`（普通田鼠，不戴王冠，同样拆四张）
- 尺寸：2048x1024，四足站姿四视图，浅灰纯色底，没有投影，没有文字
- 原著依据（第九章）："a little gray field mouse"、"I am a Queen—the Queen of all the Field Mice"。女王：灰毛、圆耳、长尾、黑亮的小眼睛，头上一顶很小的金色王冠（比普通田鼠稍大一点、毛色稍浅）；普通田鼠：同样的造型，没有王冠。绘本里的可爱，不是写实老鼠。游戏里身长约 12 cm（女王 16 cm）。
- 自查：四视图尾巴长度、耳朵、王冠位置一致；背面最重要。
- 画风：选定画风
- 提示词：

```text
Character turnaround sheet for a 3D game model, four full-body views in a row: front, left side, back, right side. A natural four-legged standing pose, identical size, proportions and colours in every view. Orthographic, even soft studio light, no cast shadows, plain light gray background, no text, no labels. The Queen of the Field Mice from the 1900 Wizard of Oz book: a small soft grey field mouse with round ears, bright black eyes, a long thin tail, and a tiny golden crown on her head; gentle and dignified, storybook-cute, not a realistic rodent. Clean readable shapes suitable for low-poly 3D modelling. {STYLE}
```


- ChatGPT 备注：内置 image_gen，女王推荐 `concept/ART-171_field_mouse_queen_turnaround_v2.png`，普通 `concept/ART-171b_field_mouse_turnaround_v1.png`，均2172×724，按间隙非等宽拆四视；v1 女王尾巴互相重叠未拆。两版正面仍呈坐姿而非四足站，毛发偏细，需建模前审核。

### [ART-172] 野猫（给 Tripo，第五章配角）
- 状态：已完成（返工 v2 待 Claude 审核）
- Claude 审核（2026-10-28 早，美术流水线会话）：返工 v2：像母狮而不是野猫（和我们的狮子撞型）。要点：耳朵短而贴着头、脸更圆更短的猫脸、身上淡淡的虎斑或斑点、尾巴长而细、身材精瘦，仍是黄褐色；张嘴露齿保留。
- 为什么：第九章追田鼠女王的野猫，只出现十几秒，被铁皮人举斧吓跑；现在是黄灰方块身加方块头。
- 输出文件：`concept/ART-172_wildcat_turnaround_v1.png`，拆成 `_front` `_left` `_back` `_right`
- 尺寸：2048x1024，四足站姿四视图，浅灰纯色底，没有投影，没有文字
- 原著依据（第九章）："a great yellow Wildcat… its ears lying close to its head and its mouth wide open, showing two rows of ugly teeth"。黄褐色的大野猫，短耳贴头、尖牙、长尾；比家猫大一圈（身长约 1.2 m）。凶，但是绘本里的凶：没有血。
- 自查：四视图一致；背面最重要；耳朵贴着头的样子四个角度都要看得出。
- 画风：选定画风
- 提示词：

```text
Creature turnaround sheet for a 3D game model, four full-body views in a row: front, left side, back, right side. A natural four-legged standing pose, identical size, proportions and colours in every view. Orthographic, even soft studio light, no cast shadows, plain light gray background, no text, no labels. The great yellow Wildcat from the 1900 Wizard of Oz book: a big tawny yellow wild cat with ears laid flat against its head, mouth open showing two rows of teeth, a long tail, lean and quick; fierce in a storybook way, no blood. Clean readable shapes suitable for low-poly 3D modelling. {STYLE}
```


- ChatGPT 备注：内置 image_gen，2172×724，非等宽拆四视。耳朵贴头、露牙齐，背面无脸，但体型和尾尖鬃毛像母狮，面容偏凶，待审核。


- ChatGPT 返工（2026-10-28）：内置 image_gen，v2 2172×724，猫脸更短、淡斑纹、细尾无鬃；前后耳朵贴头，侧视耳朵仍略隆，侧面较像大猫、花纹跨视稍差。按空隙非等宽拆四视，背面无脸。

### [ART-173] 鹳（给 Tripo，第五章配角）
- 状态：已建模（Tripo）
- 建模：2026-10-28 13:40 Tripo P2.0 多视图完成（不绑骨），`Assets/_Project/Art/Environment/Ch5/``SM_Stork.fbx`（站姿，1.3 m 高），底面中心原点、头朝 +z，带 `T_<Name>_BaseColor.png`（4K）；源文件和截图 `SourceArt/tripo/<name>/`。
- Claude 审核（2026-10-28 早，美术流水线会话）：通过：站姿四视图一致，白身黑翼尖、橙喙橙腿；飞行图可作参考。
- 为什么：第八章把稻草人从河中央的杆子上提回岸上的鹳；要飞、要落地、要用爪子抓稻草人的胳膊；现在是白方块身加橙色喙和腿。
- 输出文件：`concept/ART-173_stork_turnaround_v1.png`，拆成 `_front` `_left` `_back` `_right`；再加一张 `concept/ART-173b_stork_flying_v1.png`（展翅飞行的侧视和俯视）
- 尺寸：2048x1024，站姿四视图（翅膀收拢），浅灰纯色底，没有投影，没有文字
- 原著依据（第八章）："a Stork… with her great claws grabbed the Scarecrow by the arm"。白羽、黑翼尖、长橙喙、长橙腿，站着约 1.2 m 高，翼展约 2 m。友善，会说话（她有"孩子们在窝里等"），眼睛要能做表情。
- 自查：站姿四视图翅膀、喙、腿一致；飞行图翼展和站姿比例一致。
- 画风：选定画风
- 提示词：

```text
Character turnaround sheet for a 3D game model, four full-body views in a row: front, left side, back, right side. A standing pose with wings folded, identical size, proportions and colours in every view. Orthographic, even soft studio light, no cast shadows, plain light gray background, no text, no labels. The kind Stork from the 1900 Wizard of Oz book: a tall white stork with black wing tips, a long orange beak and long orange legs, large claws, friendly expressive eyes; she can talk. Clean readable shapes suitable for low-poly 3D modelling and rigging. {STYLE}
```

- ChatGPT 备注：内置 image_gen；站姿 `concept/ART-173_stork_turnaround_v1.png` 与飞行 `concept/ART-173b_stork_flying_v1.png`，均 1774×887。站姿四视按间隙非等宽拆分，背面无脸；飞行两姿态全但横向有局部交叠，保留整张，羽片较细，建模需审核。


### [ART-184] 罂粟一株（第五章，给 Tripo；2026-10-28 凌晨，总指挥交办）
- 状态：已建模（Tripo）
- 建模：2026-10-28 06:50 Tripo H3.1 完成，662 三角面，0.6 m 高，`Assets/_Project/Art/Environment/Ch5/SM_Poppy.fbx` + `T_Poppy_BaseColor.png`（OzProps5 按路径自动取用）；源文件和截图 `SourceArt/tripo/poppy/`。
- Claude 审核（2026-10-28 早，美术流水线会话）：通过：一朵开花 + 一个花苞 + 两片裂叶，块面干净；送 Tripo H3.1，≤800 面。
- 为什么：第五章罂粟花田要实例化上千株，现在是方块；Tripo H3.1 做一株低面数（≤ 800 三角面）模型。
- 输出文件：`concept/ART-184_poppy_v1.png`
- 参考图：一张竖图（1024×1536），正面偏三分之一视角，浅灰纯色底，均匀柔光，无投影，无文字，无地面
- 尺寸依据：约 0.6 m 高一株
- 内容：一株红罂粟：一根细长微弯的绿茎、两三片羽状裂叶、顶上一朵盛开的大红花（四片大花瓣、黑色花心）、旁边可带一个未开的垂头花苞。块面清楚、花瓣整片不碎，适合极低面数建模。
- 画风：选定画风
- 提示词：

```text
One single red poppy plant, full plant from the stem base to the flower, three-quarter front view, filling a tall frame: a thin slightly curved green stem, two or three feathery lobed leaves, one big open scarlet flower with four broad petals and a dark centre, and one drooping unopened bud beside it. Simple chunky shapes with whole petals, suitable for a very low-poly 3D model that will be instanced by the thousand in a field. Plain light gray background, even soft studio light, no cast shadows, no text, no ground. {STYLE}
```


- ChatGPT 备注：内置 image_gen，1024×1536；一花四大瓣、黑花心与垂花苞齐，花蕊/叶裂细节偏多，极低模需简化。

### [ART-185] 第五章旁白插画（3 张）
- 状态：已完成（待 Claude 审核）
- 画风：选定画风
- 用途：第五章的旁白页，全屏显示（同 ART-120 的做法），四周淡出到深色，图里没有文字。原著第八、九章，**不是 1939 电影**：银鞋，没有雪、没有好女巫、没有水晶球。
- 尺寸：1536x1024
- 输出文件（文件名照写，Claude 按名字接入 `Assets/_Project/Art/Narration/N5_Intro.png`、`N5_End1.png`、`N5_End2.png`）：
  - concept/ART-185a_ch5_intro_v1.png（开场第二页：河挡住了路，铁皮人做木筏）
  - concept/ART-185b_ch5_end1_v1.png（结尾第一页：口袋里的小哨子）
  - concept/ART-185c_ch5_end2_v1.png（结尾第二页：救了他们的东西都很小）
- 参考：总览 `concept/ART-170_ch5_poppy_field_overview_v1.png`（大河、南岸树林、北岸罂粟），章节卡 `concept/ART-179_card_ch5_v2.png`。人物照 STYLE_GUIDE；稻草人、铁皮人、狮子照 ART-132 / ART-134 / ART-140 的设定。
- 提示词（`{DOROTHY_OZ}` 同 ART-120；`{TOTO}`、`{STYLE}` 照 STYLE_GUIDE）：

```text
a) A bright clear morning at the edge of a forest beside a broad, swift blue river; on the far bank a sunny meadow scattered with scarlet poppies. The Tin Woodman, a man made all of tin with a funnel cap, is chopping down a slender young tree with his axe; several trimmed logs lie at the water's edge being lashed together into a small raft. The Scarecrow in his blue Munchkin clothes and the big tawny Cowardly Lion watch; {DOROTHY_OZ} holding {TOTO} in her arms looks across the water. {STYLE}

b) Close, warm and quiet: a tiny silver whistle on a thin cord lying in {DOROTHY_OZ}'s open palm, a little gray field mouse wearing a small gold crown sitting upright on the grass beside her hand looking up; soft green grass and a few red poppies out of focus behind. {STYLE}

c) Late afternoon, seen from a little behind and above: {DOROTHY_OZ} with {TOTO}, the Scarecrow, the Tin Woodman and the Cowardly Lion walking north along a yellow brick road through green fields, the poppy field and the river behind them; in the grass beside the road, very small, a long wooden pole, a white stork flying away high in the sky, and a few field mice running home through the grass. Gentle, hopeful, a faint green glow on the far horizon. {STYLE}
```


- ChatGPT 备注：内置 image_gen，三张均 1536×1024。推荐 `concept/ART-185a_ch5_intro_v2.png`（v1 狗像梗犬、v2 改柔毛；鞋低跟、远处多小城）、`concept/ART-185b_ch5_end1_v1.png`（田鼠偏写实、哨子偏现代）、`concept/ART-185c_ch5_end2_v3.png`（v1/v2 发带像蝴蝶结，v3 移除；狗耳形需审核）。角色近景与设定细节可能有差异。

### [AUD-003] 第五章声音（找现成的 CC0 素材）
- 状态：待开始（2026-10-28 上午，Claude 第五章会话）
- 做法照 AUD-002：只找 **CC0** 现成素材（OpenGameArt、Freesound CC0、Kenney 等），记录来源和许可；不合成、不用需要登录才能下的文件（找到了就把链接写进 README 请用户下）。Codex 只放进 `SourceArt/audio/free_assets_ch5/`（README_v1.md、SOURCE_LICENSES_v1.md、source/），**不改 Unity**，Claude 接线。
- 要的声音（键名第五章用 50 段，括号里是剧情时刻，`docs/chapters/ch5_poppy_field.md`）：
  1. AMB-50 大河流水循环 30–60 s，宽而平稳，不要瀑布（南岸、渡河、北岸）
  2. SFX-50 木筏落水 / 重物入水溅水 2–3 个变体（狮子跳水、木筏下水）
  3. SFX-51 游水划水声循环 5–10 s（狮子拖筏）
  4. SFX-52 撑杆入水、木头吱嘎 2–3 个变体（撑杆过河）
  5. SFX-53 大鸟扇翅膀（起飞、降落各一）（鹳）
  6. SFX-54 老鼠吱吱 4–6 个短句 + 一段几十只小脚跑过草地的沙沙声（田鼠）
  7. SFX-55 小银哨子一声，清亮、短、不刺耳（女王的哨子）
  8. SFX-56 砍树：斧子砍木头 3 个变体 + 小树倒地（铁皮人砍树，现在用 SFX-23 顶着）
  9. SFX-57 猫的嘶叫 / 低吼 1–2 个（野猫，不要太凶）
- 验收：每条写出处页面、作者、许可、时长；能解码；循环的标明是否无缝。

## S. 两座房子重做（2026-10-28 中午，Claude 美术流水线会话；用户决定，见 TEAM.md §9；排在翡翠城之前）

### [ART-186] 芒奇金小屋带花四视图（给 Tripo，替换第一章现版）
- 状态：通过（送 Tripo）
- Claude 审核（2026-10-28 傍晚，美术流水线会话）：通过：分片蓝瓦穹顶和顶珠、石砌墙基、石烟囱、拱形石门框、蓝木门带铁铰链和门环、踏步石、红橙攀援花簇都有，五个视角一致，直接作 Tripo HD 多视图输入（正/左/背/右）。用户要求（第一章会话转达）：一定照这张图做，瓦、石、门、花要立体，不能是粘土那种光滑感。
- 为什么：用户试玩说现在的 Tripo 小屋「过于卡通化、细节不多」，要照 ART-136 v2 总览图里那座：墙上缠满红橙色的花、细节更多。审过后 Tripo HD H3.1 高面数档（≤ 40000 三角面，Remove Lighting + PBR）重做，尺寸、原点、门向与现版 `Art/Environment/Ch1/SM_MunchkinHouse.fbx` 完全一致，覆盖同路径。
- 输出文件：`concept/ART-186_munchkin_house_flowers_v1.png`（整图）+ 拆成 `_front` `_left` `_back` `_right` + `_threequarter`
- 参考：体量和门窗照 ART-125（`concept/ART-125_munchkin_house_v1.png`），花和气氛照 ART-136 v2 全景右上和局部五「芒奇金小屋」
- 尺寸：五张图同一座房子：正、左、背、右四视图（正交、同一比例，整图 2048x1024 或各单张 1024x1024）+ 一张四分之三斜俯视；浅灰纯色底，均匀柔光，无投影，无文字，无人物，无篱笆、无向日葵、无地面
- 内容：圆形白墙的小屋，光滑的蓝色圆穹顶（蓝色瓦片有可见的拼接纹）、顶上一小截石砌烟囱；一扇蓝色木门（板缝、铁铰链、门环）在正面，门两侧各一扇圆窗（蓝框、十字窗棂），背面和侧面再各一扇圆窗；门前两级石踏脚和一小块石板；屋檐下一圈木檐板；**红橙色的攀援花（像蔷薇/凌霄）从门边沿墙攀到穹顶边缘，叶子深绿，花成簇**；墙面有抹灰的手感。块面清楚、细节都是贴在体块上的，适合 Tripo 建模。
- 画风：选定画风
- 提示词：

```text
Turnaround sheet of one small round Munchkin cottage from the 1900 Wizard of Oz, five views of the same building: front, left, back, right (orthographic, same scale, same size) and one three-quarter view from slightly above. A round white plastered wall, a smooth blue domed roof made of blue tiles with visible seams, a small stone chimney on top; a blue wooden plank door with iron hinges and a ring knocker in the front, one round window with a blue cross frame on each side of the door and one on each other side; two stone steps and a small flagstone in front of the door; a wooden eave board under the roof edge. Climbing flowers in red and orange (like climbing roses) grow from beside the door up the wall to the edge of the dome, in clusters, with dark green leaves. Storybook style, plump simple shapes, rich but readable detail suitable for a 3D model. Plain light gray background, even soft studio light, no cast shadows, no text, no people, no fence, no sunflowers, no ground. {STYLE}
```

- ChatGPT 备注（2026-10-28）：内置 image_gen；整图和 front/left/back/right/threequarter 已按实际空隙拆分（非等分），整图 2172×724。参考 ART-125 和 ART-136 v2；蓝瓦、白墙、红橙攀花、圆窗、烟囱俱全。正面略带侧面透视；各视角花枝及窗/烟囱位置不完全一致，属于概念参考，待 Claude 审核。实际提示词见 concept/ART-186-187_generation_prompts_v1.md。


### [ART-187] 多萝西的房子外观高细节四视图（给 Tripo，序章 + 第一章）
- 状态：通过（v2，送 Tripo）
- Claude 审核（2026-10-28 晚，美术流水线会话）：v2 通过：一间屋、无阁楼、风化横板墙、木瓦屋顶、砖烟囱、单扇门带铁铰链、两面山墙各一扇四格窗、门前木台阶，符合序章设定（旋风洞活板门在室内地板，外观不需要）。选 v2：侧墙宽度比例（约 0.72）比 v1（约 0.65）更接近 6.2/7.2。Tripo 用正/左/背三视图（ART-186 时四视图曾长出两根烟囱）。外壳单独交付为 SM_HouseExterior（现 SM_House 是一组 HS_ 零件，剖面视角、门、活板门都靠它们，不能被单个网格覆盖）。
- 为什么：现在 `house_build.py` 搭的 `Art/Environment/Ch0/SM_House.fbx` 外观太粗糙（用户，2026-10-28）。审过后 Tripo HD H3.1（≤ 40000 面）只做**外壳**，室内家具和内墙保留现有；门洞、窗洞必须和现有室内对上（门能进出、窗能看出去）。
- 输出文件：`concept/ART-187_dorothy_house_exterior_v1.png`（整图）+ 拆成 `_front` `_left` `_back` `_right` + `_threequarter`
- 参考：已通过的 ART-020 v2（`concept/ART-020_house_turnaround_v2.png`）和 ART-001 / ART-004 的外景；灰色调但有质感
- 尺寸（**必须照这个，Tripo 出来后按它对齐**）：外形 7.2 m 宽（门所在的长边）× 6.2 m 深，墙高 2.6 m，屋脊与门墙平行、坡度 28°，屋脊高约 4.2 m；一扇单扇门 1.2 × 2.2 m 在正面长墙正中（离地 0.25 m 的地板高度起）；两扇窗各在左右两面山墙上，1.0 宽 × 0.8 高，窗台离地 1.1 m，窗中心偏向门这一侧 0.3 m；一个砖砌烟囱在屋顶一端；门前一小段木门廊台阶（可以有两根细柱撑一小片檐）
- 内容：堪萨斯的小农舍：风化发灰的横向木板墙、板缝清楚、钉痕；屋顶木瓦（灰褐）；单扇木板门带铁铰链；两扇四格木框窗；砖烟囱；门前木台阶和小门廊。灰、旧，但有手工质感，不脏不破。正、左、背、右四张正交视图 + 一张四分之三斜俯视，浅灰纯色底，均匀柔光，无投影，无文字，无人物，无地面、无草
- 画风：选定画风
- 提示词：

```text
Turnaround sheet of one small Kansas farmhouse from the 1900 Wizard of Oz, five views of the same building: front, left, back, right (orthographic, same scale, same size) and one three-quarter view from slightly above. Proportions: 7.2 m wide on the door side, 6.2 m deep, walls 2.6 m high, a gable roof with the ridge parallel to the door wall at a 28 degree pitch, ridge about 4.2 m high. One single plank door 1.2 by 2.2 m centred on the front long wall, with a small wooden porch step and two thin posts holding a little roof over it; one four-pane window 1.0 by 0.8 m on each gable end wall, sill 1.1 m up, set slightly towards the door side; a brick chimney at one end of the roof. Weathered gray horizontal clapboard walls with clear board seams and nail marks, gray-brown wooden shingle roof, iron hinges on the door. Gray and old but with hand-made texture, not dirty, not broken. Storybook style, simple readable shapes suitable for a 3D model. Plain light gray background, even soft studio light, no cast shadows, no text, no people, no ground, no grass. {STYLE}
```

- ChatGPT 备注（2026-10-28）：内置 image_gen；v1、v2 整图均 2172×724，各已按实际空隙拆为 front/left/back/right/threequarter。v2 尝试强调侧墙应为正面 86% 宽，但图中侧墙仍明显偏窄，窗位与精确尺寸无法验证；两版仅作外观材质参考，不可当严格同尺度建模依据。建模必须依单子数字逐项校准 7.2×6.2 m、墙高、门窗尺寸位置及屋顶坡度，并与室内对齐。门口采用低台阶，兼容旧风格指南“无门廊”和新单允许小门廊的要求。实际提示词见 concept/ART-186-187_generation_prompts_v1.md。


## R. 第六章 · 翡翠城（2026-10-28 早，Claude 第六章工作会话）

> 第六章「翡翠城」的灰盒已能从地图进入、从头玩到尾（`docs/chapters/ch6_emerald_city.md`，`Ch6Builder.cs`）。翡翠城总览 ART-150 和一级资产 ART-151~168 已在 O 节下单，这里**不重复**；只补四幅觐见布景的参考。画面以 `docs/REFERENCE_SAC.md` 为准，先读第 B 节。排在 ART-170~173 之后。

### [ART-183] 第六章觐见布景四幅：大头、美丽的夫人、可怕的野兽、火球
- 状态：已完成（四图待 Claude 审核）
- 为什么：原著第十一章奥兹四天四副样子。游戏里多萝西亲眼见大头（玩家镜头），其他三次是"绘本页"：觐见室里的布景由相机画成插图。现在四个化身都是方块（`OZ_GreatHead` 方块头 + 发光球、`OZ_LovelyLady` 方块人 + 翅膀、`OZ_TerribleBeast` 五眼五臂方块、`OZ_BallOfFire` 发光球）。这四小图给 Tripo（夫人、野兽、ART-165 的大头已有）和给 Unity 特效（火球）定画面，也给绘本页的构图定稿。ART-165 大头、ART-162 觐见室、ART-163 宝座已下单，本单只要四幅**布景**（化身在宝座上 / 旁 / 上方的样子）。
- 输出文件：`concept/ART-183_ch6_audiences_v1.png`，再拆 `_head` `_lady` `_beast` `_fire` 四张
- 尺寸：整图 2048x1152，四格横排（每格 16:9 可单独截）；每格是同一个机位：从觐见室门口看向宝座，绿大理石圆厅、高拱顶、墙上大翡翠，正中绿大理石宝座
- 内容：① 宝座中央悬着一个没有身体的巨大光头，眼睛转向观者，嘴微张，身后一团柔光；② 宝座上坐着美丽的夫人，绿薄纱裙，肩上薄翅，头戴绿宝石冠；③ 宝座前一头犀牛头的毛茸茸野兽，脸上五只眼、五条胳膊、五条细腿，大得像象；④ 宝座上方悬一团猛烈的火球，热得发白，宝座空着。全按 1900 原著，不要电影的幕布和操纵台。
- 自查：四格机位、宝座、厅完全一致，只换化身；火球那格要能看出热（空气扭曲、地上的橙光）。
- 画风：选定画风
- 提示词：

```text
Four panels in a row, the same camera in each: looking from the doorway of a great round throne room toward its throne. Green marble walls and a high arched roof set with large emeralds, a throne of green marble in the centre, sparkling with gems, everything lit soft green. Panel one: an enormous bald head without any body hovers over the seat of the throne, its eyes turned toward the viewer, its mouth slightly open, a soft ball of light behind it. Panel two: a most lovely lady sits on the throne, in a gown of green silk gauze, gauzy wings on her shoulders, a crown of green jewels on her flowing hair. Panel three: a terrible beast stands before the throne, as big as an elephant, with a head like a rhinoceros but five eyes, five long arms, five slim legs, and thick woolly hair. Panel four: the throne is empty and above it hangs a fierce ball of fire, so bright it is nearly white, orange light on the marble floor and the air shimmering with heat. From the 1900 Wizard of Oz book, not the film: no curtains, no machinery. No text, no watermark. {STYLE}
```

- ChatGPT 备注：内置 image_gen，先生成空厅并各自编辑以保持同机位，四张单图 1672×940/941，拼图 6688×941（两图底部补1像素黑边）；四张独立16:9横排与2048×1152总图比例不相容，未压扁。已提供 plate / head / lady / beast / fire；野兽肢体数未能核实、遮住宝座，毛发偏写实，火球光强，供审核。


### [ART-189] 堪萨斯版多萝西四视图：旧碎花裙、不戴帽（给 Tripo，序章用）
- 状态：v2 已通过，Tripo 排在艾姆之后
- 来由（总指挥 2026-10-28 傍晚）：原著里多萝西到芒奇金国才换上蓝白格子裙、戴遮阳帽；序章在堪萨斯要穿旧裙子。现在的 SK_Dorothy 帽子和头、裙子是同一块网格，删不掉，所以重新出图、重新走 Tripo。
- 要求：**同一个人**——脸、发型、身材比例、年龄（12 岁）完全照 `ART-130` v2（dorothy14），只换衣服：褪色的灰玫瑰色碎花布裙（洗旧、膝下长度、短袖或半袖），旧围裙可选，棕色旧短靴（**不是银鞋**），**不戴帽子**。~~头发两条辫子露出~~（总指挥写错，见下方 v2 返工）。T-pose，正面/左/背/右四视图 + 四分之三，灰底，无文字，照 1900 原著不照电影。
- 输出：`concept/ART-189_dorothy_kansas_v1.png`（整图）+ 拆成 `_front` `_left` `_back` `_right` `_threequarter`。
- 之后：美术流水线 Tripo P2.0 → Mixamo 骨架 → `Art/Characters/Dorothy/SK_DorothyKansas.fbx`，身高和 SK_Dorothy 一致，裙子权重照 a26cb08 的做法；序章会话接线。

- ChatGPT 备注（2026-10-28）：内置 image_gen，整图 2172×724；按人物间空隙非等宽拆为 front/left/back/right/threequarter。参考 ART-130 dorothy14 v2 的角色及后来的 storybook v1 绘本脸方向；无帽、双辫、旧灰玫瑰碎花裙、旧棕靴、T-pose；正面最左手和三分之四最右手距画边仅数像素，侧面手臂有透视缩短；与参考图脸部一致性和新发型需审核。提示词见 `concept/ART-189_generation_prompt_v1.md`。

- **返工 v2（2026-10-28 晚，总指挥）**：v1 单子是总指挥写错了——"两条辫子"违反 STYLE_GUIDE `{DOROTHY}`（absolutely no braided pigtails）和 TEAM 第 2 节第 3 条（双麻花辫是 1939 电影的标志造型），v1 和据此做的 SK_DorothyKansas（8f101b9）都不合格，只作过渡。v2 照 STYLE_GUIDE 第 86 行 `{DOROTHY}` 的堪萨斯装：齐肩栗色波浪发**在后颈用一条打结的布条低扎、两小段布头垂下**（不要辫子、不要蝴蝶结、不要缎带圈），褪色灰玫瑰小白花碎花裙，**旧奶油色围裙**，**袖子卷到手肘**，棕色系带短靴，不戴帽；脸、身材、12 岁照 ART-130 v2；T-pose 四视图 + 四分之三，灰底无文字。输出 `concept/ART-189_dorothy_kansas_v2.png` + 拆分视图。之后美术流水线重做 Tripo，覆盖 `SK_DorothyKansas`。

- ChatGPT 返工备注（2026-10-28）：v2 内置 image_gen；整图 2172×724，拆 5 视；已去双辫，波浪栗发后颈低扎及布条、旧奶油围裙、碎花裙、旧棕靴均有；背面头发仍有交叠发束，侧面头发偏盘髻，衣袖更接近短袖而非卷到手肘，供审核。


## T. 第一章树种（2026-10-28 傍晚，总指挥；用户反馈"树都比较粗糙"，免费 CC0 包都是同档低模，改走 GPT 设定图 → Tripo）
- **Claude 审核（2026-10-28 晚，美术流水线）：通过 v1。** T-pose 标准，四视齐，`_left` 朝画面左、`_right` 朝右，可直接进 Tripo 多视图的 左侧/右侧 格；旧灰玫瑰碎花裙、白领、旧棕系带靴、不戴帽，和原著第一章的灰色堪萨斯相符，脸和 ART-130 是同一个女孩。两条辫子照单里的要求。下一步 Tripo P2.0 → `Art/Characters/Dorothy/SK_DorothyKansas.fbx`。
- **Claude 审核 v2（2026-10-29，美术流水线，已对照 STYLE_GUIDE {DOROTHY}）：通过。** 后颈用一条布条低扎，打的是结、两头垂下来，没有蝴蝶结，也没有辫子；有旧奶油色围裙，灰玫瑰碎花裙，旧棕色系带短靴，栗色波浪发，T-pose，左右朝向都对。只有一处小偏差：袖子是短泡泡袖加一道卷边，在肘上方，不是卷到手肘，不影响建模。下一步 Tripo P2.0，覆盖 `SK_DorothyKansas`。

### [ART-188] 第一章四种树的设定图（给 Tripo）
- 状态：已通过（v1），Tripo 进行中
- 画风：照 `concept/ART-136` v2 第一章总览和 STYLE B，晴朗通透、手绘感、写实比例，不要卡通粘土感；照 1900 原著不照电影。
- 四种树，每种一张图：**正面 + 四分之三** 两个视图并排，灰底（#808080），无地面阴影、无文字，整棵树完整入画（含树根和树冠顶）：
  1. `fruit`：挂红果的大果树（ART-136 左上那棵"鸟树"），粗干、宽冠、果子清楚；
  2. `round`：圆冠阔叶树，奥兹的普通林木，冠体分团；
  3. `birch`：白桦，白干黑斑、细枝、浅绿冠；
  4. `pine`：松/杉，深绿、塔形。
- 输出：`concept/ART-188_tree_<fruit|round|birch|pine>_v1.png`（整图）+ 拆成 `_front` `_threequarter`。
- 用途：美术流水线照图做 Tripo H3.1（去光照、PBR），原点树干底部中心；Blender 里出三档 LOD（近 ≤8k 三角、中 ≤1.5k、远 ≤300 或面片），交付 `Assets/_Project/Art/Environment/Ch1/SM_Tree_<Fruit|Round|Birch|Pine>.fbx` + `T_Tree_<名>_BaseColor.png`；第一章会话接线（近处和剧情区用 Tripo 树，远圈先留 Quaternius；树干胶囊碰撞照旧）。其他章以后按需复用。

- ChatGPT 备注（2026-10-28）：内置 image_gen，四种整图与 front、threequarter 各一张均已交付；fruit 1774×887、round 和 birch 1536×1024、pine 1448×1086，按两树间空隙拆分。果树枝叶果子细、普通阔叶树叶团繁密、白桦叶略黄绿、松树针叶偏宽片；两视枝叶并非精确旋转对应，不能保证严格建模一致性；树根完整且灰底无地面。模型与 LOD 尚未生成。实际提示词 `concept/ART-188_generation_prompts_v1.md`。
- **Claude 审核（2026-10-28 晚，美术流水线）：四种都通过 v1。** 每张整树入画、树根完整、灰底无地面，两视剪影各不相同：果树粗干宽冠、红果清楚；圆冠树分团；白桦白干黑斑；松树塔形。两视枝叶对不上不要紧，H3.1 用正面单图生成，四分之三只作对照。下一步 Tripo H3.1 → 三档 LOD → `Art/Environment/Ch1/SM_Tree_*`。

## U. 第三章 · 铁皮人往事六格连环画（2026-10-28 傍晚，总指挥；第三章会话转用户决定：去掉皮影戏，小屋门封死，往事改用 GPT 漫画）

### [ART-190] 铁皮人往事六格（第三章旁白页）
- 状态：已出图待 Claude 审核
- 用户原话（第三章会话）：「皮影戏我也不要了，把那个小屋的门封死吧……描绘铁皮人之前的故事，直接让 GPT 生成那种4格或6格漫画。」
- **全部要求、人物设定、六格内容和提示词见 `docs/chapters/ch3_comic_brief.md`**（以该文件为准）。要点：六张独立插画，每张 1536×1024，STYLE B，同 ART-120/185 旁白插画；**图里不要任何文字和对话框**；同一组人物前后认得出；照 1900 原著第五章，不照电影（东方女巫不是绿皮肤、不戴尖帽骑扫帚）；不出血、不画断肢。
- 输出：`concept/ART-190_ch3_story_1_v1.png` … `_6_v1.png`。
- 之后：第三章会话接入 `Assets/_Project/Art/Narration/N3_Story_1..6.png`。

- ChatGPT 备注：内置 image_gen；6 张 v1 均 1536×1024，3 和 6 推荐 v2（同尺寸），分别纠正第三张老妇人向女巫递篮子以及第六张移除多余樵夫。第 1、2、4 张樵夫偏少年；第 5 张近似人脸加锡身、姑娘从门外离开而非窗外，第 6 张锈痕偏少且表情较开心；人物连续性及风格请审核。


## V. 序章 · 亨利叔叔和艾姆婶婶 T-pose 重出（2026-10-28 傍晚，总指挥；序章会话转用户要求）

用户原话（序章会话）：「序章里应该要生成叔叔，这个可以让 ChatGPT 来做，然后送到 Tripo 去生成」。ART-013 v2 / ART-014 是 A-pose（手臂下垂约 65°），不合 Sac 流程（T-pose 四视图 → Tripo Smart Mesh P2.0 → Mixamo），所以照 ART-130 多萝西的做法重出 v3。

### [ART-191] 亨利叔叔 T-pose 四视图 v3（给 Tripo）
- 状态：已出图待 Claude 审核
- 人物照 ART-013 v2 不变（原著第一章：堪萨斯老农，灰胡子，严肃寡言，干活人的手，旧工作服、靴子；灰扑扑的色调，不照电影）。**只改姿势**：标准 T-pose，手臂水平伸直，掌心朝下，双脚与肩同宽；正面/左/背/右四视图 + 四分之三，灰底，无文字，比例和多萝西 ART-130 v2 同一画风同一尺度（成年男子约 1.78 m）。
- 输出：`concept/ART-191_henry_tpose_v3.png` + 拆成 `_front` `_left` `_back` `_right` `_threequarter`。
- 之后：美术流水线 Tripo P2.0 → Mixamo 骨架 → `Art/Characters/Henry/SK_Henry.fbx`；序章会话接线。

- ChatGPT 备注（2026-10-28）：内置 image_gen；整图 2172×724，按空隙拆五视；T-pose、服装及灰底保留，侧面手臂透视缩短，正面与斜视指尖靠近画边；身高尺度不能由图片验证，三分之四角度偏正，需审核。使用原 v2 四视图为人物与服装参考，仅要求改姿势并增加三分之四视角。


### [ART-192] 艾姆婶婶 T-pose 四视图 v3（给 Tripo）
- 状态：v4 已通过，Tripo 进行中
- 人物照 ART-014 不变（原著第一章：瘦削、被草原的日晒磨去了颜色、不笑的农妇，旧布裙、围裙、发髻；灰扑扑的色调，不照电影）。只改姿势，要求同 ART-191（成年女子约 1.65 m）。
- 输出：`concept/ART-192_em_tpose_v3.png` + 拆成 `_front` `_left` `_back` `_right` `_threequarter`。
- 之后：Tripo P2.0 → Mixamo → `Art/Characters/Em/SK_Em.fbx`；序章会话接线。

- ChatGPT 备注（2026-10-28）：内置 image_gen；整图 2172×724，按空隙拆五视；T-pose、服装及灰底保留，侧面手臂透视缩短，正面与斜视指尖靠近画边；身高尺度不能由图片验证，三分之四角度偏正，需审核。使用原 v2 四视图为人物与服装参考，仅要求改姿势并增加三分之四视角。

- ChatGPT 返工备注（2026-10-28）：v4 内置 image_gen；整图 2172×724，拆 5 视；背后无脸、盘髻纹理、两侧髻更凸且有发簪、颈部可见，背面髻放大不明显、发簪偏长；是否消除 Tripo 后脑二次生脸只能由模型生成检验。
- **Claude 审核 v4（2026-10-29，美术流水线）：通过。** 背视图里发髻大而清楚，有盘发纹理和发簪；左右视图后脑弧度和发髻都能看出来，不再是一片平的棕色。T-pose 和左右朝向都对。v3 两次在 Tripo 里后脑长出第二张脸，原因就是背视图读不出后脑。


## W. 第一章 · 东方坏女巫压在屋角下的脚和银鞋（2026-10-28 晚，第一章会话；用户试玩反馈）

用户原话（第一章会话）：「是时候把东方坏女巫的身子给建出来了，毕竟她被房子压着，还有她脚上的鞋，这个是时候有一个合适的建模了。把提示词发送给 ChatGPT 吧。」现在屋角是方块：一根木梁、两根黑色长条当腿、两个银色方块当鞋。原著第二章：屋角的大木梁下伸出两只脚，穿着尖头银鞋（"two feet were sticking out, shod in silver shoes with pointed toes"）；女巫本人被屋子压着看不见，不久就化了，只剩鞋。所以**只做露在外面的部分**，不画身体、不画伤，适合孩子看。**不照 1939 电影**：没有红宝石鞋，也没有红白条纹袜。之后照图做 Tripo（用户定的规矩：Tripo 以 GPT 的图为准）。

- **返工 v4（2026-10-28 深夜，总指挥）**：v3 两次进 Tripo 都在后脑长出第二张脸（白模就有，截图 `SourceArt/tripo/em/review/v3b_white_side_two_faces.png`）。原因是背视图的发髻太小、后脑是一片平的棕色，Tripo 读不出是后脑。**只改背视图和左右视图的后脑**，人物其余不动：发髻画大、盘在后脑中间偏上，看得出盘法和一两根发夹；后颈露出发际线和一截脖子、衣领后片；左右视图里后脑的圆弧和发髻的侧影要清楚凸出。输出 `concept/ART-192_em_tpose_v4.png` + 拆分视图（`_front` 可沿用 v3）。

### [ART-193] 屋角木梁下伸出的两条腿（道具设定图，给 Tripo）
- 状态：已出图待 Claude 审核
- 内容：一根风化的松木大梁（约 1.3 m 长、40 × 36 cm 截面，就是灰色堪萨斯木屋的墙角地梁），平放在地上；梁下伸出两条小腿和脚，从膝盖下方开始露出，并排、脚尖朝上微微外撇，像有人仰面躺在梁下。袜子是素色深灰黑的旧羊毛长袜（**无条纹**），脚上是一双**银鞋**：尖头、平跟、鞋面有细细的花纹和一颗小扣子，金属银色但不刺眼。整体平静、不吓人、绘本感，STYLE B，照 ART-136 v2 的画风和光感。
- 视图：正面（从脚的方向看）、侧面、俯视、四分之三，四张并排一张整图，灰底 #808080，无文字、无阴影、无地面。
- 英文提示词（可直接用）：*Prop concept sheet, four views side by side (front from the feet, side, top, three-quarter) on a flat #808080 grey background, no text, no ground, no cast shadows. A heavy weathered grey pine sill beam from the corner of an old Kansas farmhouse (about 1.3 m long, 40 x 36 cm section) lying on the ground; from under it stick out two lower legs from just below the knee, side by side, toes pointing up and slightly apart, as if someone lies on her back under the beam. Plain dark charcoal wool stockings with NO stripes. On the feet a pair of silver shoes with pointed toes, flat heels, a fine engraved pattern and one small button; soft silver, not chrome-bright. Calm, not scary, no injury, storybook illustration style, painterly, matching a sunny children's picture book (1900 Wonderful Wizard of Oz, W. W. Denslow era), not the 1939 film.*
- 输出：`concept/ART-193_witch_feet_beam_v1.png`（整图）+ 拆成 `_front` `_side` `_top` `_threequarter`。
- 之后：Tripo H3.1（去光照、PBR）→ 原点在梁底面中心 → `Assets/_Project/Art/Environment/Ch1/SM_WitchFeetBeam.fbx`；腿和鞋要能分开（剧情里腿消失、鞋留下），所以 Blender 里把"梁"、"腿"、"鞋"拆成三个子物体。第一章会话接线（梁实体碰撞，腿和鞋无碰撞）。

- ChatGPT 备注：内置 image_gen，整图 1448×1086，2×2 排列并拆 front/side/top/threequarter；素色袜和银鞋具备，木梁像多块板且腿部穿出梁上开孔，鞋略有小跟及跨角度差异，待审核。


### [ART-194] 一双银鞋（道具设定图，给 Tripo）
- 状态：通过，已建模（2026-10-31，美术流水线）：Tripo H3.1（四分之三单图）3724 三角面 → `Assets/_Project/Art/Environment/Ch1/SM_SilverShoes.fbx` + `T_SilverShoes_BaseColor.png`，鞋长 0.22 m、宽 0.16 m、高 0.08 m，原点在两只鞋底中间；源文件 `SourceArt/tripo/silver_shoes/`。去光照后鞋面成了象牙色，`tripo_new_prop.py` 的 SILVER 把浅色部分调回冷银灰，鞋底、鞋跟、内衬不动。对照图 `docs/reviews/shoes-dome-20261031/shoes.png`。
- Claude 审核（2026-10-31，美术流水线）：通过：尖头、平跟、一颗扣子的横带、细花纹，五个视图一致，不是红宝石鞋；颜色偏暖的银，建模时校正。
- 内容：和 ART-193 里一模一样的银鞋，一双并排放着，空鞋。尖头、平跟、细花纹、一颗小扣子，柔和的银色。原著说多萝西穿上正合脚：12 岁女孩的尺码（鞋长约 22 cm）。
- 视图：正面、侧面、俯视、背面（鞋跟）、四分之三，灰底 #808080，无文字、无阴影。
- 英文提示词：*Prop concept sheet, five views (front, side, top, back of the heels, three-quarter) on a flat #808080 grey background, no text, no shadows. A pair of empty silver shoes for a twelve-year-old girl (about 22 cm long): pointed toes, flat heels, a fine engraved floral pattern and one small round button on each; soft brushed silver, not chrome. Storybook illustration style matching the 1900 Wonderful Wizard of Oz (Denslow era); NOT ruby slippers, NOT the 1939 film.*
- 输出：`concept/ART-194_silver_shoes_v1.png` + 拆成单视图。
- 之后：Tripo H3.1 → `Assets/_Project/Art/Environment/Ch1/SM_SilverShoes.fbx`（原点在两只鞋底中间）；用在屋角拿鞋、桌上的鞋、试穿那段。

- ChatGPT 备注：内置 image_gen，整图 1448×1086，按五组各自边界拆 front/side/top/back/threequarter；参考 ART-193 银鞋，图案和钮扣相似但细节不保证完全一致；鞋底偏棕、小跟可见，侧视略透视，请审核。

## X. 大森林专用树（2026-10-28 深夜，总指挥；用户试玩反馈）

用户原话：「从第一章到后面几章……有很多树其实长得一模一样，而且被重复用了很多次了……把整片森林里的所有树都进行一定程度的统筹……让这个大森林变得郁郁葱葱一些。我甚至觉得你可以再多设计一两款树，专门用在这片繁茂的森林里头。」画风同 ART-188（照 ART-136 v2 总览、STYLE B，写实比例、手绘感，不要卡通粘土感），每种正面 + 四分之三两视图并排，灰底 #808080，无文字无地面阴影，整棵树完整入画。之后美术流水线 Tripo H3.1 → 三档 LOD（≤8k / ≤1.5k / 面片），交付 `Art/Environment/Shared/SM_Tree_<名>.fbx`，各章共用。

### [ART-195] 森林古树（oldoak）
- 状态：通过（送 Tripo）
- Claude 审核（2026-10-30，美术流水线）：通过：树冠宽、低、扭成几大团，树瘤和苔藓清楚，地上树根盘结，主角树的分量够。两个视角对不太上没关系，H3.1 只用正面图。Unity 里叫 SM_Tree_Ancient（ForestPlanting 用这个名字）。
- 一棵很老的阔叶大树：粗壮扭曲的树干，表面有苔藓和树瘤，地面露出盘结的大树根，树冠宽大浓密、分几大团，深浅不一的绿；第三章东方森林和第四章林子的"主角树"，比圆冠树大一倍。
- 输出：`concept/ART-195_tree_oldoak_v1.png` + `_front` `_threequarter`。

- ChatGPT 备注（2026-10-29）：内置 image_gen，1536×1024，等分拆两个视角；古树改为更宽、低、扭曲的树冠及厚根，树瘤、苔藓明显；两视枝叶与树瘤非严格旋转对应，细枝与树根较复杂，模型生成及 LOD 待审核。 实际提示词见 `concept/ART-195-196_generation_prompts_v1.md`。


### [ART-196] 林中高树（tallforest）
- 状态：通过（送 Tripo）
- Claude 审核（2026-10-30，美术流水线）：通过：灰白直干，下半截没有枝，树冠挤在顶上往上收窄，和圆冠树、古树分得开。Unity 里叫 SM_Tree_Tall。
- 细高直挺的林中乔木（像山毛榉/枫一类）：灰白光滑的树干笔直往上，下半截几乎无枝，树冠高高地挤在顶上、向上收窄；用来把森林撑得又密又高，适合成片种在古树和圆冠树之间。
- 输出：`concept/ART-196_tree_tallforest_v1.png` + `_front` `_threequarter`。

- ChatGPT 备注（2026-10-29）：内置 image_gen，1536×1024，等分拆两个视角；灰白直干、下部少枝、高树冠齐；树皮有裂纹偏粗而非完全光滑，冠叶偏黄绿，两视枝叶近似但未严格一致，待审核。 实际提示词见 `concept/ART-195-196_generation_prompts_v1.md`。


## Y. 第六章 · 翡翠城剩下的方块（2026-10-30 总指挥已下单：用户决定“全做，我充值”；美术流水线起草）

> **已下单**（2026-10-30，用户：「全做，我充值」）。ART-197 不做：士兵直接用已通过的 ART-168。依据 `docs/EMERALD_CITY_ASSETS.md`（尺寸、面数、碰撞）、`SourceArt/STYLE_GUIDE.md` STYLE B 和 `docs/REFERENCE_SAC.md` B16；只照 1900 原著，不照电影。
> 人物一律 **T-pose 四视图**：正面、左、背、右，再加一张四分之三；手臂水平伸直，掌心朝下，双脚与肩同宽；背视图要把后脑（头发、帽子）画清楚，背后不能有脸（ART-192 的教训：后脑读不出，Tripo 就长第二张脸）；拆成 `_front` `_left` `_back` `_right` `_threequarter`，`_left` 是脸朝画面左边的那张。
> 人物比例和多萝西 ART-130 v2 同一画风同一尺度。翡翠城的人：绿衣、皮肤微微泛绿（原著里是戴着绿眼镜看出去的样子），快乐、富足、和气。
> 已经有图、只差 Tripo 的：士兵 ART-168（A-pose 四视图，已通过；守门人用 A-pose 做出来没问题，所以可以不重画）、糖果店 ART-158、屏风 ART-164、小老头 ART-166。

### [ART-197] EC_Soldier 绿胡子士兵 T-pose 重画（仅当总指挥要 T-pose 时才下）
- 状态：不做（用 ART-168）
- 人物照 ART-168 不变（原著第十一章：宫殿门口的士兵，长长的绿胡子垂到腰带，绿军装、铜扣，一支老式长枪）。**只改姿势**为 T-pose；枪不拿在手里，背在背上用带子固定，免得 Tripo 把枪和手臂粘在一起。约 1.8 m。
- 输出：`concept/ART-197_ec_soldier_tpose_v1.png` + 五个拆分。
- 之后：Tripo P2.0 → Mixamo → `Art/Characters/Soldier/SK_Soldier.fbx`。

```text
Character turnaround sheet for a 3D game model: front, left side, back and right side views plus a three-quarter view, standard T-pose (arms straight out horizontally, palms down, feet shoulder-width apart), identical in every view, orthographic. The soldier with the green whiskers from the Emerald City of Oz: a long green beard reaching down to his belt, a green military coat with brass buttons, green trousers, boots; his old-fashioned long musket slung across his back on a strap, not in his hands. The back view shows the back of his head and hat clearly, no face at the back. Everything green marble and emerald as seen through green spectacles; his skin faintly green. Same proportions and painting style as the twelve-year-old Dorothy sheet; he is an adult man about 1.8 m. Plain light gray background, even soft studio light, no cast shadows, no text, no other people, nothing else in frame; clean readable shapes suitable for 3D modelling. {STYLE}
```

### [ART-198] EC_Maid 绿衣女仆 T-pose 四视图（给 Tripo）
- 状态：通过（送 Tripo）
- Claude 审核（2026-10-30，美术流水线）：通过：T-pose 五张，后脑盘发和围裙蝴蝶结清楚，背后没有脸。裙子还是偏蓬（单子里说了不要太蓬），NPC 先这样用，进 Unity 后再看手会不会穿进裙子。
- 原著第十一章：宫殿里一位穿漂亮绿丝绸长裙的年轻女仆，带多萝西去她的房间。约 1.65 m，长裙及踝，小围裙，头发盘起，和气。裙子不要太蓬（多萝西的钟形裙在 Unity 里手会穿进去）。
- 输出：`concept/ART-198_ec_maid_tpose_v1.png` + 五个拆分。
- 之后：Tripo P2.0 → Mixamo → `Art/Characters/Maid/SK_Maid.fbx`（第六章占位 EC_Maid）。

```text
Character turnaround sheet for a 3D game model: front, left side, back and right side views plus a three-quarter view, standard T-pose (arms straight out horizontally, palms down, feet shoulder-width apart), identical in every view, orthographic. A young maid of the palace of the Emerald City of Oz, kind and smiling: a pretty green silk dress reaching the ankles, falling fairly straight rather than wide, a small apron, hair pinned up in a neat bun clearly visible from behind; no face at the back of the head. Everything green as seen through green spectacles; her skin faintly green. Same proportions and painting style as the twelve-year-old Dorothy sheet; she is an adult woman about 1.65 m. Plain light gray background, even soft studio light, no cast shadows, no text, no other people, nothing else in frame; clean readable shapes suitable for 3D modelling. {STYLE}
```

- ChatGPT 备注：内置 image_gen；1774×887；发髻清楚、背后无脸；裙摆偏宽，视图手臂相互靠近，拆图边缘可能带入邻图，需审核。

### [ART-199] EC_Citizen_M 翡翠城男居民 T-pose 四视图（给 Tripo）
- 状态：通过（送 Tripo）
- Claude 审核（2026-10-30，美术流水线）：通过：五张一致，软帽，后脑是帽子和头发，衣服朴素，好换色。
- 原著第十一章：街上的人都穿绿衣、皮肤泛绿，看起来快乐、满足、富足。约 1.7 m，绿外套、绿裤、软帽，衣服样式朴素好换色（Unity 里会给几个色调）。卖柠檬水的人用他换一条围裙（EC_LemonadeSeller）。
- 输出：`concept/ART-199_ec_citizen_m_tpose_v1.png` + 五个拆分。
- 之后：`Art/Characters/Citizen/SK_Citizen_M.fbx`。

```text
Character turnaround sheet for a 3D game model: front, left side, back and right side views plus a three-quarter view, standard T-pose (arms straight out horizontally, palms down, feet shoulder-width apart), identical in every view, orthographic. A cheerful ordinary townsman of the Emerald City of Oz: a simple green coat, green waistcoat and trousers, plain shoes, a small soft green cap; content and well-fed. The back view shows the back of his head and cap clearly, no face at the back. Everything green as seen through green spectacles; his skin faintly green. Same proportions and painting style as the twelve-year-old Dorothy sheet; he is an adult man about 1.7 m. Plain light gray background, even soft studio light, no cast shadows, no text, no other people, nothing else in frame; clean readable shapes suitable for 3D modelling. {STYLE}
```

- ChatGPT 备注：内置 image_gen；2172×724；侧视手臂透视缩短；发帽后脑清楚，待审核。

### [ART-200] EC_Citizen_F 翡翠城女居民 T-pose 四视图（给 Tripo）
- 状态：通过（送 Tripo）
- Claude 审核（2026-10-30，美术流水线）：通过：裙子直身不蓬，小帽，后脑看得到发髻，五张一致。
- 同 ART-199，女，约 1.6 m，绿色长裙（不要太蓬）、短外套或披肩、小帽。
- 输出：`concept/ART-200_ec_citizen_f_tpose_v1.png` + 五个拆分。
- 之后：`Art/Characters/Citizen/SK_Citizen_F.fbx`。

```text
Character turnaround sheet for a 3D game model: front, left side, back and right side views plus a three-quarter view, standard T-pose (arms straight out horizontally, palms down, feet shoulder-width apart), identical in every view, orthographic. A cheerful ordinary townswoman of the Emerald City of Oz: a green dress to the shins, falling fairly straight rather than wide, a short green jacket or shawl, a small green bonnet over hair tied at the nape, clearly visible from behind; no face at the back of the head. Everything green as seen through green spectacles; her skin faintly green. Same proportions and painting style as the twelve-year-old Dorothy sheet; she is an adult woman about 1.6 m. Plain light gray background, even soft studio light, no cast shadows, no text, no other people, nothing else in frame; clean readable shapes suitable for 3D modelling. {STYLE}
```

- ChatGPT 备注：内置 image_gen；2172×724；帽子及后脑清楚，侧视手臂透视缩短，待审核。

### [ART-201] EC_Child 翡翠城孩子 T-pose 四视图（给 Tripo）
- 状态：通过（送 Tripo）
- Claude 审核（2026-10-30，美术流水线）：通过：卷发从后面看得清楚，罩衫加短裤，五张一致。
- 原著第十一章：孩子们用绿便士买绿柠檬水。约 1.1 m，绿罩衫、短裤，一个就够。
- 输出：`concept/ART-201_ec_child_tpose_v1.png` + 五个拆分。
- 之后：`Art/Characters/Citizen/SK_Child.fbx`。

```text
Character turnaround sheet for a 3D game model: front, left side, back and right side views plus a three-quarter view, standard T-pose (arms straight out horizontally, palms down, feet shoulder-width apart), identical in every view, orthographic. A happy small child of the Emerald City of Oz, about seven years old: a green smock over green short trousers, green stockings and little shoes, short tidy hair clearly visible from behind; no face at the back of the head. Everything green as seen through green spectacles; the skin faintly green. Same proportions and painting style as the twelve-year-old Dorothy sheet; the child is about 1.1 m tall. Plain light gray background, even soft studio light, no cast shadows, no text, no other people, nothing else in frame; clean readable shapes suitable for 3D modelling. {STYLE}
```

- ChatGPT 备注：内置 image_gen；2172×724；短发后脑清楚，侧视手臂透视缩短，待审核。

### [ART-202] EC_WallTower 城墙角塔（给 Tripo）
- 状态：通过（送 Tripo）
- Claude 审核（2026-10-30，美术流水线）：通过：和城墙段同样的绿大理石，一圈翡翠，带垛口的尖顶。
- 原著第十章：高而厚的绿色城墙，墙上镶满翡翠。角塔接 ART-152 城墙段，风格要一样。5 径 × 12 高，圆形，顶上一圈垛口和翡翠尖顶。H3.1 2K，≤ 10k 面，实心。
- 参考图：斜视 + 正立面。输出：`concept/ART-202_ec_walltower_v1.png` + `_front` `_threequarter`。

```text
A round corner tower of the Emerald City wall: green marble blocks matching a thick green marble city wall, a row of emeralds set along the top, a ring of battlements and a pointed roof crowned with a large emerald, a few narrow green-glass windows; about 5 m across and 12 m tall. Three-quarter view from slightly above and a straight front elevation. Everything green marble and emerald as seen through green spectacles. Plain light gray background, even soft studio light, no cast shadows, no text, no people, nothing else in frame; clean readable shapes suitable for 3D modelling. {STYLE}
```

- ChatGPT 备注：内置 image_gen。两视图细节不完全一致，角塔与城墙接缝需建模校准。

### [ART-203] EC_Fountain_Street 街心小喷泉（给 Tripo）
- 状态：通过（送 Tripo）
- Claude 审核（2026-10-30，美术流水线）：通过：街心小喷泉，单盆加中柱托小盆，素一些，和庭院大喷泉分得开。
- 绿大理石圆盆，中间短柱托小盆，翡翠点缀；水在 Unity 里做，模型只要石头。3 径 × 2 高，H3.1 2K，≤ 6k 面，实心。
- 参考图：斜视一张。输出：`concept/ART-203_ec_fountain_street_v1.png`。

```text
A small street fountain in the Emerald City: a round green marble basin about 3 m across, a short carved pillar in the middle holding a smaller bowl, little emeralds set around the rims, about 2 m tall. Three-quarter view from slightly above; the water only lightly suggested. Everything green marble and emerald as seen through green spectacles. Plain light gray background, even soft studio light, no cast shadows, no text, no people, nothing else in frame; clean readable shapes suitable for 3D modelling. {STYLE}
```

- ChatGPT 备注：内置 image_gen。盆沿及装饰较厚重，尺寸需建模校准。

### [ART-204] EC_CourtyardFountain 宫殿庭院大喷泉（给 Tripo）
- 状态：通过（送 Tripo）
- Claude 审核（2026-10-30，美术流水线）：通过：两层盆，翡翠尖柱，底座两级台阶，比街心的华丽。
- 宫殿前广场的大喷泉，比街心的大一倍、更华丽：两层盆、翡翠镶边、底座台阶。6 径 × 4 高，H3.1 2K，≤ 8k 面，实心。风格接 ART-160 宫殿正面。
- 参考图：斜视一张。输出：`concept/ART-204_ec_courtyard_fountain_v1.png`。

```text
A grand fountain for the palace courtyard of the Emerald City: a wide round green marble basin about 6 m across on two low steps, a tall central column carrying two tiers of bowls, the rims set with rows of emeralds, about 4 m tall; grander than a street fountain, matching a green marble palace. Three-quarter view from slightly above; the water only lightly suggested. Everything green marble and emerald as seen through green spectacles. Plain light gray background, even soft studio light, no cast shadows, no text, no people, nothing else in frame; clean readable shapes suitable for 3D modelling. {STYLE}
```

- ChatGPT 备注：内置 image_gen。带较多浅色石材和金色边饰，符合宫殿参考但与全绿描述有差异。

### [ART-205] EC_Shop_Clothes 衣帽店门面（给 Tripo）
- 状态：通过（送 Tripo）
- Claude 审核（2026-10-30，美术流水线）：通过：橱窗里是帽子、鞋，门口挂着衣服，遮阳篷的条纹和糖果店不一样，正面和斜视都有。
- 原著第十一章：小店卖绿鞋、绿帽、绿衣。和 ART-158 糖果店（已通过）配成一对，同样 6 × 5 × 6：橱窗里绿鞋、绿帽，门口挂着绿衣，遮阳篷换一种花色。H3.1 4K，≤ 18k 面，实心。
- 参考图：正立面 + 斜视。输出：`concept/ART-205_ec_shop_clothes_v1.png` + `_front` `_threequarter`。

```text
A small shop front of green marble, a companion to a sweet shop on the same street: a bay window displaying green shoes and green hats on stands, green coats and dresses hanging by the open door, a scalloped green awning in a different pattern, a little sign without text; about 6 m wide, 5 m deep and 6 m tall. Straight front elevation and a three-quarter view. Everything green marble and emerald as seen through green spectacles. Plain light gray background, even soft studio light, no cast shadows, no text, no people, nothing else in frame; clean readable shapes suitable for 3D modelling. {STYLE}
```

- ChatGPT 备注：内置 image_gen。衣物位于门内，非门口外；门及橱窗细节需建模审核。

### [ART-206] EC_ThroneWallBay 觐见室墙的一格（给 Tripo）
- 状态：通过（送 Tripo）
- Claude 审核（2026-10-30，美术流水线）：通过：微弧的一格墙，尖拱窗是发光的翡翠，两侧壁柱。
- 觐见室（ART-162 参考图，24 径 × 18 高内空）整间交给 Tripo 会糊成一团，改成可重复的**一格墙**：一扇高尖拱窗（绿玻璃）、两侧壁柱、墙面镶大翡翠，上沿接穹顶；第六章沿圆周摆 16 格围成圆厅。约 4.7 宽 × 12 高 × 1 厚，微弧。H3.1 4K，≤ 8k 面，实心。地面的翡翠镶嵌用贴图，不用 Tripo。
- 参考图：正立面（从室内看）+ 斜视。输出：`concept/ART-206_ec_throne_wallbay_v1.png` + `_front` `_threequarter`。

```text
One repeatable bay of the inside wall of the round throne room of Oz, seen from inside the hall: a tall pointed-arch window of green glass, a carved green marble pilaster on each side, the wall between set with large emeralds, the top edge ready to meet a dome springing above; about 4.7 m wide, 12 m tall and 1 m thick, very slightly curved. Straight front elevation and a three-quarter view. Everything green marble and emerald as seen through green spectacles. Plain light gray background, even soft studio light, no cast shadows, no text, no people, nothing else in frame; clean readable shapes suitable for 3D modelling. {STYLE}
```

- ChatGPT 备注：内置 image_gen。墙底翡翠突饰可能影响重复拼接，弧度和尺寸需建模校准。

### [ART-207] EC_ThroneDome 觐见室穹顶（给 Tripo）
- 状态：v2 已建模（2026-10-31，美术流水线）：Tripo H3.1 11k 面，完整闭合；删掉 Tripo 封在底边的平板（865 面）再做双面，从下往上看是肋拱、翡翠和天窗。`SM_EC_ThroneDome.fbx` 同路径替换：24 × 23.8 m，高 8.5 m（比规格 6 m 高，第五章可压 y 轴），20,304 三角面。对照图 `docs/reviews/shoes-dome-20261031/dome.png`。
- Claude 审核 v2（2026-10-31，美术流水线）：通过。三张都是完整闭合的穹顶：底边一整圈圆环，没有墙、没有剖面、没有开口；侧视宽高比约 3.5:1，和 24 × 6 的规格接近；16 根金肋、肋间菱形翡翠，和 v1 是一套。顶上天窗画成实心宝石，这没关系：在游戏里从下面往上看时它就是一块透光的绿宝石盖，构建时照样做成双面。用四分之三斜视图（`_threequarter`）单图送 H3.1。
- Claude 审核（2026-10-30，美术流水线）：通过：仰视看是肋拱加中央天窗，侧视画成了外观。模型里穹顶要从里面看，构建时做成双面或者把法线翻过来。
- 接在 16 格墙上的穹顶，从下往上看：肋拱、镶大翡翠、正中圆形天窗（光从顶上来）。24 径 × 6 高。H3.1 4K，≤ 12k 面，不碰撞。
- 参考图：仰视 + 侧面剖视。输出：`concept/ART-207_ec_throne_dome_v1.png` + `_below` `_side`。

```text
The dome of the round throne room of Oz, 24 m across and 6 m high: green marble ribs rising from a ring to a round skylight at the top letting light in, the panels between the ribs set with large emeralds. A view looking straight up from below and a side cutaway view. Everything green marble and emerald as seen through green spectacles. Plain light gray background, even soft studio light, no cast shadows, no text, no people, nothing else in frame; clean readable shapes suitable for 3D modelling. {STYLE}
```

- ChatGPT 备注：内置 image_gen。侧剖视包含下方墙体，不能直接作为独立穹顶；穹顶与墙体需分离，天窗中心呈实心宝石。
- **返工 v2（2026-10-30，总指挥）**：v1 在 Tripo 里做成了半个圆厅（下面一圈墙、一侧开口），镜像两次都对不上。墙已经由 ART-206 的 16 格墙组成，这里**只要穹顶本身**。请补一张**完整穹顶的外观四分之三斜视图**：从外面、略高处看，整个圆顶一圈都画到，不要剖面，不要下方墙体，不要开口；底边是一个完整的圆环。再加一张正侧面（同样完整、不剖）。输出：`concept/ART-207_ec_throne_dome_v2.png` + `_threequarter` `_side`。

```text
The complete dome roof of the round throne room of Oz, seen from outside on its own: a full, closed hemispherical dome 24 m across and 6 m high, green marble ribs running from a complete circular base ring up to a round skylight lantern at the top, panels between the ribs set with large emeralds. One three-quarter view from slightly above and one straight side elevation; the whole dome all the way round, no cutaway, no openings, no walls or building below it, nothing cut off. Everything green marble and emerald as seen through green spectacles. Plain light gray background, even soft studio light, no cast shadows, no text, no people, nothing else in frame; clean readable shapes suitable for 3D modelling. {STYLE}
```


- ChatGPT 备注 ART-207 v2：内置 image_gen；完整圆顶外观无墙体，侧视略带透视，顶部像实心宝石，天窗透光及建模效果需审核。

## Z. 森林里的苔藓石头（草稿，待总指挥下单；2026-10-30，美术流水线起草，第三章要）

### [ART-208] Rock_Mossy 林中苔藓石头（给 Tripo）
- 状态：**不再走 Tripo，已完成**（2026-11-05，建模）：用 Poly Haven 的 CC0 石头，见 `free_assets_rock_moss/README.md`。原记录：**暂停**（2026-10-31，总指挥）：用户觉得 Tripo 树 AI 感很重，古树最明显；第三章正在网上找公开的树和石头素材，等用户选完再定。图已收到（`ART-208_rock_mossy_v1.png`），未审核、未送 Tripo。
- 第三章（森林统筹）要：用户在地图上看到林下植物包里的 SM_UG_Rock_Moss（Quaternius 低模，平涂灰色、只有一面绿），嫌它和 Tripo 大树不是一套，已经从共享森林里撤掉了。换成一块带贴图的苔藓石头，风格接 ART-195 古树、ART-196 高树（手绘、厚重、暖光下的绿和褐）。
- 尺寸：约 1 m 宽、0.6–0.7 m 高；原点在底部中心；三角面 2,000 以内；单个 LOD。
- 参考图：四分之三斜视一张，浅灰纯色底，无投影，无文字；石头本身要有明显的块面和裂纹，苔藓长在顶面和背阴的一侧，往下自然变薄，边上有几小撮蕨叶或草也可以（不要太多，Tripo 会把它们并成一块）。
- 输出：`concept/ART-208_rock_mossy_v1.png`。
- 之后：美术流水线 Tripo H3.1（去光照、PBR、三角面 2,000）→ `Assets/_Project/Art/Environment/Forest/SM_Rock_Mossy.fbx`（ForestPlanting 已预留这个名字，实心盒碰撞体）→ 通知第三章重建。

```text
A single mossy forest boulder for a 3D game, about 1 m wide and 0.6 m tall, three-quarter view from slightly above: weathered grey-brown stone with clear chunky facets and a few cracks, thick soft green moss growing over the top and down the shaded side, thinning out naturally towards the ground, two or three tiny fern sprigs at its foot. Same hand-painted storybook style as an ancient oak with burls and moss: warm light, rich greens and browns. Plain light gray background, even soft studio light, no cast shadows, no text, nothing else in frame; clean readable shapes suitable for 3D modelling. {STYLE}
```

- ChatGPT 备注 ART-208：内置 image_gen；苔藓偏叶状、蕨类较多，颜色偏黄绿，供建模审核。

## AA. 第一章改名（2026-10-31，总指挥；用户决定）

### [ART-209] 章名字图：第一章改名「芒奇金人 / The Munchkins」
- 状态：**关单**（2026-11-08，美术流水线清查）：CHANNEL 里写明已并入别的单、不再单独做；游戏里第一章字图仍是 `LT_ch_name_1`「奥兹国的第一天 / The First Day in Oz」。按 11-08 的新规矩不再补出。
- 状态：待做（已下单 2026-10-31）
- 为什么：用户 2026-10-31：「把第一章的名字《奥兹国的第一天》改成芒奇金人」。和其他章名一致（稻草人、铁皮人、胆小的狮子）。
- 文字：中文「芒奇金人」；英文「The Munchkins」（键 `ch_name_1`）
- 输出：`concept/lettering/LT_ch_name_1_zh_v2.png`、`LT_ch_name_1_en_v2.png`（不覆盖 v1）
- 要求：**和现有 `LT_ch_name_2/3/4` 完全同一套字体风格、颜色、描边和尺寸**，并排放在一起要像一套；透明底，只有字。先打开 `LT_ch_name_2_zh.png`、`LT_ch_name_2_en.png` 对照。

### [ART-210] 章节标题卡：每章一种字体风格（第一到第八章，`LT_ch_title_N`）
- 状态：部分通过（2026-10-31，美术流水线）：英文 1–8、中文 3/4/6/7/8 通过，裁切成 `_v3` 进游戏；中文 2、5 待做。中文 1「芒奇金人」用用户认可的 `raw/ART-210_1_zh_guide_attempt.png`（2026-11-01）：它本身已有干净的透明通道，透明处藏着的黑底和蓝光换成邻近字色、alpha < 8 清零后排成 `LT_ch_title_1_zh_v3.png`。
- Claude 审核（2026-10-31，美术流水线）：13 张透明 v2 通过，逐字放大核过字形（家、翡、翠、坏、狮），暗底上透明边缘干净。第八章按用户要求改成亮粉色。用 `SourceArt/tools/title_lettering_fit.py` 按序章版式统一成 2048×768、字最大 2008×576 居中，存 `LT_ch_title_N_<lang>_v3.png`。不透明的无后缀版和 v2 原件挪到 `lettering/raw/`，重建只会带进 v3。
- 为什么：用户 2026-10-31：「现在所有的章节标题都是翡翠字体，以后都会变成其他字体的，比如灰色的家现在就很不错，第一章可以参照蓝色的屋顶和小部分红色的花。每个章节字体都可以不一样！」进章时屏幕上方淡入的标题，现在除了序章都用地图上的翡翠字。
- 范本：`Assets/_Project/Art/UI/Lettering/LT_ch_title_0_zh.png`（灰色的家：风化的灰色木/金属质感字，细金边，暗底上一圈柔光）。**版式、尺寸（2048×768）、字的大小和留白照它**，只换材质和颜色，字形要和本章的世界一致。中英各一张，英文同风格。
- 输出：`concept/lettering/LT_ch_title_N_zh.png`、`LT_ch_title_N_en.png`（N = 1…8）
- 各章风格（只照 1900 原著，不照电影）：
  1. **芒奇金人 / The Munchkins**：芒奇金小屋的**蓝色圆屋顶**的蓝（瓦片、釉面），点缀**少量红色小花**（像缠在墙上的红花），明亮、清透的早晨。
  2. **稻草人 / The Scarecrow**：麦秆扎成的字，粗麻布、蓝色旧补丁、几根稻草支出来，玉米地的金黄。
  3. **铁皮人 / The Tin Woodman**：打亮的铁皮，铆钉，接缝，一点油光；可以有一小把斧头的意象，别画锈得太重。
  4. **胆小的狮子 / The Cowardly Lion**：黄褐色、毛茸茸的鬃毛质感，暗森林的深绿背光。
  5. **罂粟花田 / The Field of Poppies**：鲜红罂粟花瓣，有点困倦、柔软、朦胧。
  6. **翡翠城 / The Emerald City**：保留现在的翡翠字，唯一用翡翠的一章，可以更华丽。
  7. **西方的坏女巫 / The Wicked Witch of the West**：温基人国度的黄色配上黑铁、阴沉的天，带一点乌鸦羽毛的黑；不要绿皮女巫（那是电影）。
  8. **回家 / Home Again**：堪萨斯的灰色木头被温暖的晨光照亮，一点银色（银鞋）。
- 顺序：先做 1（第一章急用），再做 2–5，6–8 最后。每张交付后在 CHANNEL 回复路径。

## AB. 铁皮人的脸改严肃（2026-10-31，美术流水线；总指挥派活，用户看模型后提的）

### [ART-213] 铁皮人四视图 v2：脸改得庄重（给 Tripo，P2.0 重走）
- 状态：**v3 四张通过**（2026-11-04，美术流水线，鼻子约 2.5 cm）。Tripo 输入 `tripo/tin_woodman_v3/input/`（`tools/tripo_inputs_tin.py` 对齐）。v2 的脸退回过：眼仍圆、鼻仍长锥、仍是笑脸。v3 每视图一张竖版 3:4，目标脸 `concept/ref/ART-213/card_face_target.png`。总指挥定和房子同一次进 Tripo。
- 为什么：用户看了游戏里的铁皮人：现在是卡通笑脸（`docs/reviews/scarecrow-face-20261031/tin_now.png`：大圆眼、长三角鼻、咧到耳边的铰链笑嘴），和第五章标题卡插画（`concept/ART-179_card_ch5_v2.png`）里那个沉静、庄重的铁皮人对不上。眼睛、鼻子和嘴都是网格做出来的，改贴图改不了，只能出新四视图重走 Tripo。
- **只改脸，其余照 v1 不动**：身体、关节、铆钉、漏斗帽（帽侧小环可以去掉）、比例、颜色和 `ART-134_tin_woodman_turnaround_v1` 一模一样，A-pose，四栏（正、左、背、右），2048x1024，浅灰纯色底，无投影，无文字。不要画斧头。
- 脸：照第五章标题卡里的铁皮人：锡罐头上一张**沉静、温和、有点忧郁的脸**；眉毛平、略压低；眼睛小一点、杏仁形，不要大圆眼；鼻子短而直，贴着脸，不要长三角锥；嘴是一条**闭着的**、几乎平的线，嘴角最多微微上扬，**不要露齿、不要咧嘴、不要大铰链笑**；下巴的铰链可以留一道细缝。仍然是锡皮做的脸（铆钉、焊缝），**不要真人脸，不要银色化妆的人脸**，不要 1939 电影造型。
- 输出：`concept/ART-213_tin_woodman_turnaround_v2.png`，并拆成 `_front` `_left` `_back` `_right`；另加一张正面头部特写 `_face.png`（方便审核）。
- 之后：美术流水线审核 → Tripo P2.0 多视图 → 六面看白模 → 贴图 → 自动绑骨 → 替换 `SK_TinWoodman.fbx`（同路径）→ gait_diag 检查步态 → 通知第三、四章重建。

```text
Character turnaround sheet for a 3D game model, four full-body views in a row: front, left side, back, right side. A-pose (arms down at about 45 degrees, fingers open and complete), feet slightly apart, nothing held in the hands. Identical height, proportions, details and colours in every view. Orthographic, even soft studio light, no cast shadows, plain light gray background, no text, no labels. The Tin Woodman from the 1900 book, exactly the same body as before: a man made entirely of polished tin, head, arms and legs jointed onto a cylindrical tin body with visible hinges and rows of rivets, an upside-down funnel for a hat with its narrow spout up, flat tin feet, a little rust only at the joints. His tin-can face is calm, gentle, dignified and a little melancholy: level, slightly lowered brows; small almond-shaped eyes; a short straight nose close to the face; a closed mouth that is a nearly straight line, at most the faintest smile, no teeth, no grin, a thin hinge line at the jaw. Still a face made of tin with rivets and seams, not a human face. NOT the 1939 film: no oil-can hat, no barrel belly, no human face with silver makeup. {STYLE}
```


- ChatGPT 备注：内置 image_gen；闭口且身体相近，但眼仍偏圆、鼻仍三角锥，眉略上扬，脸仍偏卡通，需审核；视图与头部为裁切图。

### [ART-215] 序章章号字「序章 / Prologue」（灰色的家风格）
- 状态：**通过**（2026-11-02，总指挥审）；v3 已排版进 Assets（美术流水线），序章重建后生效。下单原因：用户试玩，选章页序章的章号还是旧翡翠字。
- 风格：照 ART-101/102 序章标题（灰色风化木），比标题小一号、更素。
- 中文照底图 `concept/lettering/guides/GUIDE_ch_number_0_zh.png`，字形不改；英文「Prologue」。
- 输出：`concept/lettering/LT_ch_number_0_zh_v2.png`、`LT_ch_number_0_en_v2.png`，透明底。

### [ART-216] 加载动画四个剪影图标
- 状态：**已取消**（2026-11-01，用户：已经有加载图标，先查黑屏是不是加载卡住）。原单：稻草人尖帽、铁皮人斧头、狮子头。多萝西的蝴蝶结（用户 2026-11-01 定：「还是蝴蝶结」；只用于加载图标，角色仍不戴）。
- 要求：纯剪影，单色 #F3E3B5，四张视觉重量一致，透明 512×512，留 10% 边。
- 输出：`concept/loading/ICON_scarecrow_hat.png`、`ICON_tin_axe.png`、`ICON_lion_head.png`、`ICON_dorothy_bow.png`。
- 用途：替换 LoadingScreen 右下角的翡翠，由 Claude 按 motion-lab 做循环动画。

### [ART-217] 暂停菜单「成就 / Achievements」字图
- 状态：**已完成**（2026-11-08 补记）：`LT_pause_achievements_zh/en.png` 11-06 起已在 `Assets/_Project/Art/UI/Lettering/`。
- 状态：已下单（2026-11-01，总指挥）。暂停菜单新加了成就按钮（序章 406d58a），现在显示的是文字。
- 风格：和 LT_pause_settings / LT_pause_map_zh_v2 一套，翡翠字，透明底。
- 输出：`concept/lettering/LT_pause_achievements_zh.png`、`LT_pause_achievements_en.png`。

### [ART-218] 第一章标题卡重画（照实际 3D 模型）
- 状态：**v4 通过并换入**（2026-11-03，总指挥审，`concept/ART-218_card_ch1_v4.png`，标题回到底部，见 `docs/reviews/card-ch1-v4-20261103/`）。更早：**通过**（2026-11-02，总指挥审，推荐版 `concept/ART-218_card_ch1_v2.png`）；已缩放到 2048×1152 同路径替换 UI_Card_Ch1，第一章重建后生效；原 ART-175 留在 SourceArt。右下角四角星水印待总指挥定夺。下单原因：用户说女巫和多萝西不该在小屋门口；广场没有绿色；三个芒奇金人要和模型一样。
- 参考：`concept/ref/ART-218/`（第一章会话的编辑器截图，74ba931）。要求详见 CHANNEL.md。
- 输出：`concept/ART-218_card_ch1_v1.png`，16:9，不小于 1672×941，无文字。通过后替换 UI_Card_Ch1。

### [ART-219] 多萝西的家重新设计（给 Tripo）
- 状态：已下单（2026-11-02，总指挥）。用户决定重做，现状太简陋；不要灰调。先交概念图，用户认可后再做四视图、门板、室内。
- 要求详见 CHANNEL.md。门窗必须是真开口；外墙面 7.2×6.2 m，门在长墙正中，门洞 1.2 m 宽（尺寸已由美术流水线按现有碰撞核对）。
- 输出：`concept/ART-219_house_concept_v1.png`，然后 `ART-219_house_turnaround_v1`（四视图）、`ART-219_door_leaf_v1`、`ART-219_interior_v1`。

### [ART-221] 第二章旁白插画 4 张（N2_Intro、N2_End1~3）
- 状态：完成（2026-11-03，第二章）。a、b、c 用 v2，d 用 v1，都已接入 `N2_Intro`、`N2_End1`、`N2_End2`、`N2_End3`。

### [ART-222] 路边苔石（Tripo，第二章和森林共用）
- 状态：**不再走 Tripo，已完成**（2026-11-05，建模）：CC0 石头，见 `free_assets_rock_moss/README.md`。原记录：待下单（2026-11-03，第二章审计；总指挥点名橙石头假）。现在是森林包的低面数 `SM_UG_Rock_Moss`。
- 要求：一块圆润的大石头，约 1.6 m 宽、1.1 m 高，底部平，上半部长青苔，绘本感，几何有起伏，不要低面数切面。Tripo H3.1。
- 输出：`Assets/_Project/Art/Environment/Forest/SM_Rock_Mossy.fbx`。放到这个路径，第二章（`MossyRock`）和森林自动替换，碰撞体按包围盒算。

### [ART-223] 稻草人的杆子和横梁（Tripo，第二章）
- 状态：**不再走 Tripo，已完成**（2026-11-05，建模，`SourceArt/blender/build/props/ch2_props.py`）：`Environment/Ch2/SM_ScarecrowPole.fbx`，第二章接入。原记录：待下单（2026-11-03，第二章审计）。现在是圆柱加方块，又是本章记一辈子的镜头的背景。
- 要求：一根风化木杆，约 2.9 m 高，粗 12 cm，高约 2.4 m 处绑一根 1.7 m 的横梁，绳结捆扎，木头开裂，顶端略歪。原点在底面中心。尺寸到货前对照场景再核一次。
- 输出：`Assets/_Project/Art/Environment/Ch2/SM_ScarecrowPole.fbx`，贴图 `T_ScarecrowPole_BaseColor.png`。到货后第二章会话接线（现在代码还没有读这个路径）。

### [ART-224] 倒下的路标（Tripo，第二章）
- 状态：待下单（2026-11-03，第二章审计）。现在是方块。岔路谜题的道具。
- 要求：一根倒在草里的木路标，约 2.4 m 长，两块空白的指路木牌（**牌上没有字**），旁边一截折断的矮桩，约 40 cm 高，风吹折的断口。
- 输出：`Assets/_Project/Art/Environment/Ch2/SM_FallenSign.fbx`，贴图 `T_FallenSign_BaseColor.png`。到货后第二章会话接线。

### [ART-225] 鸟树（GPT 三视图 → Tripo，第一章）
- 状态：待下单（2026-11-03，第一章审计，总指挥排）。现在的树细干加一团冠，像棒棒糖。
- 要求：照 ART-136 v2 全景左边和局部四：粗壮的果树，树冠大而饱满，挂红果，有一根水平的长枝，离地约 4 m，长约 2 m，枝上要站三只鸟。多萝西站在树下约 5.5 m 处抬头看，鸟要以天空为背景，所以枝不能被树冠挡住。
- 输出：`concept/ART-225_bird_tree_v1.png`，给 Tripo H3.1。

### [ART-226] 花的品种（GPT 单体图 → Tripo，第一章）
- 状态：待下单（2026-11-03，第一章审计）。现在全章只有黄穗和粉花两种，近看面数低，花坡发花。
- 要求：照 ART-218 v3 前景和 ART-136 v2：蓝紫色、白色、红色各一丛，膝盖高，花瓣形状清楚，从玩家镜头约 3 m 处看要好看。
- 输出：`concept/ART-226_flowers_v1.png`，给 Tripo H3.1。

### [ART-227] 女巫的石板（GPT 单体图 → Tripo，第一章）
- 状态：待下单（2026-11-03，第一章审计）。现在是方块拼的框和面。
- 要求：一块旧木框石板，正面留空，粉笔字另贴。比例和现有的一致（看 `Slate`）。
- 输出：`concept/ART-227_slate_v1.png`，给 Tripo H3.1。

### [ART-228] 序章升空旁白页 v2：游戏里的房子，在漩涡云的眼下面（GPT，序章）
- 状态：**暂停**（2026-11-04，总指挥）。用户 N-25 不要旋涡，新天空已改成乌云；等用户看完再决定撤单还是改图，先不换图。v2 候选 `concept/ART-228_narr_flight_v2.png` 已到，未采用。原状态：待出图（2026-11-03，序章审计）。现在的 ART-053 v1 云很好，但房子是白墙，游戏里是棕色原木；翻页时对不上。
- 参考：云和构图照 `SourceArt/concept/ART-053_narr_flight_v1.png`（团状云卷成漩涡，亮的眼在上方，四周暗角，木板和土块绕着飞）。房子照游戏截图 `docs/reviews/audit-ch0-20261103/lift_after.jpg` 最后一行和 `compare_yard.jpg`：深棕色横原木墙，木瓦屋顶，红砖烟囱，单扇木门，山墙一扇四格窗亮着暖黄的灯，房子下面带一块浅浅的泥土。
- 要求：STYLE B，1536x1024，房子不大，放在画面中下部、眼在它上方。没有门廊，没有人，图里没有文字、水印和签名。1900 年原著，不用 1939 电影的任何东西。
- 输出：`SourceArt/concept/ART-228_narr_flight_v2.png`。到货后序章会话替换 `Assets/_Project/Art/Narration/N_Flight.png`。

### [ART-229] 第一章结尾第一页重画（N1_End1，GPT，第一章）
- 状态：暂停（2026-11-04，第一章）：用户 N-76 删掉了第一章结尾的过场图，这一页不再出现，v2 不用画。此前 v1 退回（2026-11-04，第一章）。退回理由和 11 条修改见 CHANNEL.md；帽子应为粉色，是下单时写错。用户试玩 N-1：现在的图和实际不符。要求详见 CHANNEL.md。ART-212 同时撤单。
- 参考：`concept/ref/ART-229/`（真实场景截图，先看 `ref_contact_sheet.jpg`）。
- 输出：`concept/ART-229_ch1_end1_v2.png`，3:2、1536×1024，和现有结尾页一样；不用放大，出不了就交 4:3 原尺寸。无文字。通过后第一章替换 `Assets/_Project/Art/Narration/N1_End1.png`。

**2026-11-04 晚：** Tripo 这批取消，ART-231 至 235 的图改作“建模”会话的参考，尺寸和路径见 `tripo/HANDOFF_TO_MODELING_2026-11-04.md`；下面各条的“给 Tripo”只是旧记录。ART-213 v3 也不进 Tripo（用户 D-2）。

### [ART-231] 多萝西的家正交四视图（给 Tripo）
- 状态：**不走 Tripo，模型做到第三版（最后一版），等总指挥或用户判断，**先不要接入**，旧外壳继续用。**（建模，2026-11-05）：`Environment/Ch0/SM_HouseV2.fbx`，脚本 `blender/build/props/house_v2.py`，新旧对照和选择题 `docs/reviews/house-v3-20261105/`，还没接进场景。四视图原记录：**通过**（2026-11-04，美术流水线，四张叠底图，外墙误差不超过 3 cm）。定稿：`_v1_front`、`_v2_back/left/right`，Tripo 输入在 `tripo/dorothy_house_v2/input/`，步骤见同目录 README。
- 输出：`concept/ART-231_house_turnaround_v1_front/back/left/right.png`，先交 front。
- 和 ART-219 单的差别：墙高 2.8 m、坡度约 25°（原 2.6 m、28°），台阶宽 1.6 m（原不小于 1.4 m）。原因：门洞顶 2.40 m、门楣顶 2.55 m，原坡度的屋檐下沿只到 2.41 m，会挡住门楣。

### [ART-232] 多萝西的家门板
- 状态：**模型做到第三版，跟房子一起等**（2026-11-05，建模）：`Environment/Ch0/SM_HouseDoorV2.fbx`，真横带、铁铰链和门环，不是方盒子贴图，原点在铰链边门底。**尺寸改成游戏现状的 1.198 × 1.878 m，不是这张图的 1.23 × 2.17 m。** 原记录：**通过**（2026-11-04，美术流水线）。定稿：`ART-232_door_leaf_v1_outside.png`、`ART-232_door_leaf_v2_inside.png`，比例都是 0.57；不走 Tripo，方盒子贴图。
- 输出：`concept/ART-232_door_leaf_v1_outside.png`、`_inside.png`。

### 新房子到货后要跟着调的地方（2026-11-03 记，模型到了再改；旧 SM_House、SM_HouseExterior、tripo_house_shell.py 都保留）
- 新路径：`Assets/_Project/Art/Environment/Ch0/SM_HouseV2.fbx`，新脚本 `SourceArt/blender/build/tripo_house_v2.py`：只对齐尺寸和原点，不切洞、不烘门（尺寸和开口来自模型）。 **2026-11-05，建模：** 第三版门洞改成游戏现状（净高到 2.128 m，门板 1.198 × 1.878 m），所以下面凡是把门洞改到 2.15 m、门板改到 2.165 m 的条目都**不用做**，`DoorHeader` 和开门光大概都能留着，接入时对一遍；窗玻璃和灯的范围还是要改。第三版**先不要接入**，等判断，旧外壳继续用。过审后再按这里接。`tripo_house_v2.py` 不再需要。门用 `SM_HouseDoorV2.fbx`（不再走 `AddDoorFaces` 的贴图）；材质直接用 `M_HouseV2`，它自带朝里的内墙板，不用开双面；踏步和门槛已在模型里，灰盒的 `Doorstep` 只留碰撞。
- `Ch0GrayboxBuilder`：`k_HouseExteriorPath` 指向新模型；`k_OpenLeafHeight` 回到 1（门板不再截短，`DoorLeafCollider` 的反向缩放一起去掉）；`AddDoorFaces` 改用 ART-232 两张图；`AddWindowGlass` 和 `Ch0_WindowLamp` 两处写死的范围（z -0.2..1.65、高 0.95..2.35，x ±3.3、±3.27）改为窗洞 z -0.2..0.8、高 1.1..1.9，贴新墙面；`Doorstep`、`DoorstepTop` 改成 1.6 × 0.55 m、顶面 0.25 m；`Wall_*` 碰撞体 2.6 → 2.8 m、`Roof_*` 碰撞体 28° → 25°；类注释里的实测墙面（±2.99、±3.47）改为新值。
- `Ch1Builder`：门板比例 1.215 / 1.92 → 宽照旧、高 2.165（门洞 2.15 m + 压进门楣 1.5 cm）；`DoorHeader` 改成只补 HS_ 门洞 2.40–2.45 m 这 5 cm；开门光 `EdgeLatch`、`EdgeHinge` 高 1.88 → 2.15 m、中心 1.2 → 1.325 m；`Flood` 位置要看新门洞重新对一次。
- `HS_` 室内墙的门窗开口本来就是这些尺寸，不用改，新开口正好对齐；但新外壳比它高 0.2 m，又是外壳两面都显示，要在室内看一眼墙顶。
- 重建序章、第一章、地块 1，再通知大地图重建 World。

### [ART-234] 第四章树桥：枯树和配套树桩（给 Tripo）
- 状态：**v3 全部通过**（2026-11-04，美术流水线），Tripo 输入和批次表见 `tripo/BATCH_2026-11-04.md`；断面用 `_cut_v3` 的圆内部分。树干根部 1.36 m、15.5 m 处约 1.1 m；树桩顶 1.33 m，根占地约 2.8 m（第四章同意；白模验收：伸出去的粗根贴地，高度不超过 0.3 m，否则碰到躺下的树干）。等其余七张，都用 `_v3_` 命名。用户 N-39：现在的树是一层膜、空心，树冠处理不好，改成枯树。要求详见 CHANNEL.md。底图 `concept/ref/ART-234/GUIDE_*.png`（`tools/deadtree_guides.py`，尺寸第四章确认）。 **2026-11-05，建模改：** 第四章反馈后，断口改成斧头砍的（凹面、撕裂的铰口），树桩和树干同一种木头，站立时两边的口沿完全对上（`wood_props.py`）。 同日再改：第四章说树桩的碎木尖像皇冠，铰口的高低和疏密打乱、压低，木刺成簇并顺着倒下的方向。路径和原点没变。
- 输出：`concept/ART-234_deadtree_v1_side_a/side_b/butt/tip.png`、`ART-234_stump_v1_front/right/back/left.png`、`ART-234_cut_v1.png`；先交 side_a 和 stump_front。
- 模型：`Assets/_Project/Art/Environment/Ch4/SM_DeadTree.fbx`（原点在断口中心，+y 沿树干，长 19.2 m；躺下时模型 -z 朝上，所以 side_a 的上方对应 -z）、`SM_DeadTreeStump.fbx`（原点在地面中心，断口朝上，高 0.8 m）。两个断面都投影同一张 `_cut`，保证对得上。到货告诉第四章路径，由它替换。碰撞：树干实心（第四章的走道碰撞体照旧），树桩实心。网格封闭、无破洞，单张贴图。

### [ART-233] 第五章的木筏（给 Tripo）
- 状态：**通过**（2026-11-04，美术流水线：6.42 × 4.52 m，高 0.41 m，12 根，三排木钉）。Tripo 主要输入：俯视和四分之三视图。用户 N-42：现在的太基础、太小，放不下所有人，要 Tripo 做；不分段，三棵树砍完一次出现。要求详见 CHANNEL.md。底图 `concept/ref/ART-233/GUIDE_*.png`（`tools/raft_guides.py`，尺寸第五章确认）。
- 输出：`concept/ART-233_raft_v1_top/side/bow/threequarter.png`；先交 top 和 threequarter。
- 模型：6.4 × 4.5 m，甲板面 0.40 m，12 根直径约 0.38 m 的圆木顺长边，原点在底面中心，船头 +z，一个整体，放 `SM_Raft` 同路径。用木钉不用绳子：原著和旁白 `ch5_narr_raft` 都是 wooden pins，也不会有绳结硌脚。碰撞：第五章用一个 BoxCollider，实心。

### [ART-235] 翡翠城城门重画（给 Tripo）
- 状态：框、门板和城门铃**全部通过**（2026-11-04，美术流水线，`_v2_`，拱线误差不超过 3 cm）。铃的输入 `tripo/gatebell_v1/input/`，两张都接近侧面，主要用 side。Tripo 输入 `tripo/citygate_v2/input/`，left 是侧面图、right 是它的镜像。门柱南面到 z -2.72（底图 -2.38，接受）。用户 N-49：门和墙穿模、硬分。第五章量过：旧门板是从框上按面切的，边缘是锯齿；矮翼墙 3–4 m 接不上城墙，所以要重建。要求详见 CHANNEL.md。底图 `concept/ref/ART-235/GUIDE_*.png`（`tools/citygate_guides.py`）。
- 输出：`concept/ART-235_citygate_v1_front/back/side.png`、`ART-235_leaves_v1_outside/inside.png`；先交 front 和 leaves_outside。
- 模型：框走 Tripo，放第五章指定路径，原点在地面中心，总宽 10.84 m、总高 9 m，翼厚 4.25 m（z ±2.13）。门板不走 Tripo：按同一条拱线挤出 0.5 m 厚的板子贴这两张图（和房子门板同样做法），两扇分开，原点在转轴底部（x ±2.15，z 0.45），这样尺寸才严格一致。两翼按 `SM_EC_WallSegment` 实测：实心墙顶 6.6 m，只有墙的翡翠尖到 8 m。碰撞：框和门板实心。
- 第五章确认（2026-11-04）：门板拱线比门洞外扩 5 cm，从背后压住门套，转轴 x ±2.20、z 0.45，两扇在中缝互相压约 1 cm；门房内侧保持 ±3。
- 另加 `SM_EC_GateBell`（Tripo）：铃身直径约 0.3 m，拉绳垂到手边，总高约 1.2 m，原点在贴墙的挂点；第五章挂在东门柱南面（z -2.72，第五章确认门柱不收回，x 2.6~3.4、y 2.5），第六章按 F 拉铃。不实心。图：`concept/ART-235_gatebell_v1_front/side.png`。

### [ART-236] 第五章结尾第一页（代替 ART-185b）
- 状态：**v5 通过**（2026-11-05，美术流水线）：`concept/ART-236_ch5_end1_v5.png`，是 GPT 的 v4 在本地整张上移 110 像素、水面向下延伸，人脚约 y 670。v4 亮度/饱和度 58/69，截图 55/78。已告诉第五章，接入 `Art/Narration/N5_End1`（`ch5_end_1`）。
- 状态：v4 改用上移版面 `concept/ref/ART-236/ART-236_v4_layout.png`（2026-11-05，美术流水线）：文字和压暗在下部，脚要在约 y 670 以上。
- 状态：v3 河、路、走姿通过，局部改 v4 `concept/ART-236_ch5_end1_v4.png`（2026-11-05，美术流水线）：托托、多萝西（银鞋、短发、短帽带）、铁皮人的斧头。亮度/饱和度 v3 57/67，截图 55/78。
- 状态：已重新下单（2026-11-05，美术流水线），截图 `concept/ref/ART-236/`，输出 `concept/ART-236_ch5_end1_v3.png`，要求详见 CHANNEL.md。（铁皮人不再照 ART-213 v3，照游戏内现有模型）。以下是旧记录：
- 状态：v2 其他都通过，只退回铁皮人的头改 v3（2026-11-04，美术流水线）：去掉帽后细环，短鼻，小杏仁眼，平眉，闭嘴不笑，照 ART-213 v3；输出 `concept/ART-236_ch5_end1_v3.png`。 STYLE_GUIDE 更正：托托直顺丝毛；多萝西栗棕波浪发、帽带无蝴蝶结、深棕眼（ART-238 v2 同样要求）。配 `ch5_end_1`，要求详见 CHANNEL.md。五人沿河边草地走回黄砖路，一侧大河，身后罂粟花田。不出现田鼠、女王、哨子、小推车、野猫，狮子不昏迷（N-48）。
- 输出：`concept/ART-236_ch5_end1_v1.png`，1536×1024。到货告诉第五章，接入 `Art/Narration/N5_End1`。

### [ART-237] 第五章结尾第二页（代替 ART-185c）
- 状态：**v6 通过**（2026-11-05，美术流水线）：`concept/ART-237_ch5_end2_v6.png`，是 v5 在本地去掉花田里的狮子：第五章的剧情里狮子已自己跑出花田。已告诉第五章替换 `N5_End2`。
- 状态：**v5 通过**（2026-11-05，美术流水线）：`concept/ART-237_ch5_end2_v5.png`，亮度/饱和度 70/77，截图 65/83。狮子醒着。已告诉第五章，接入 `Art/Narration/N5_End2`（`ch5_end_2`）。
- 状态：v4 银鞋、托托位置和姿势通过，局部改 v5 `concept/ART-237_ch5_end2_v5.png`（2026-11-05，美术流水线）：托托要接近纯黑；狮子保持睁眼（第五章确认：剧情里它醒着，不照原著睡倒）。亮度/饱和度 v4 69/77，截图 65/83。
- 状态：v3 画风和抬人的姿势通过，局部改 v4 `concept/ART-237_ch5_end2_v4.png`（2026-11-05，美术流水线）：银鞋、托托在腿上、头发。截图 `concept/ref/ART-237/`。v2 未对照截图，且铁皮人照的是 ART-213 v3；新图到之前游戏里可先用它。以下是旧记录：
- 状态：**v2 通过**（2026-11-04，美术流水线）：`concept/ART-237_ch5_end2_v2.png`，已告诉第五章。配 `ch5_end_2`，要求详见 CHANNEL.md。稻草人和铁皮人用手臂搭椅子，抬着睡着的多萝西穿过花田，托托在她腿上（原著第八章）。
- 输出：`concept/ART-237_ch5_end2_v1.png`，1536×1024。到货告诉第五章，接入 `Art/Narration/N5_End2`。

### [ART-239] 卡利达袭击多萝西，多萝西昏迷（第四章）
- 状态：**v3 通过**（2026-11-05，美术流水线）：`concept/ART-239_ch4_caught_v3.png`，亮度/饱和度 48/50，截图 37/44（砖路按要求调黄调亮）。已告诉第四章，接入 `Art/Narration/N4_KalidahCaught.png`。
- 状态：v2 画风和卡利达通过，局部改 v3 `concept/ART-239_ch4_caught_v3.png`（2026-11-05，美术流水线）：砖路黄色和阳光、托托的嘴。要求详见 CHANNEL.md。截图 `concept/ref/ART-239/`，构图以 `ART-239_ref_composition.png` 为准。地点改为黄砖路上，北岸桥头以北约 7 m（第四章）。下面“地点”一行作废。验收归美术流水线。
- 用途：死亡页的图，不用 key；`Assets/_Project/Art/Narration/N4_KalidahCaught.png`（`m_CaughtArt`，Ch4Builder 读）。3:2，1536×1024，无文字（页面文字排在图下方）。到货告诉第四章，它重建 Ch4 和 Tile。
- 地点：第二条深沟北岸，树桥（砍倒的枯树）桥头旁，黄砖路边，昏暗的森林。
- 要：一只卡利达占画面主体，站在多萝西上方，前爪刚挥过（原著：熊身虎头，身体巨大，爪长）。多萝西倒地昏迷，侧身闭眼，穿 Oz 格子裙、粉色遮阳帽、银鞋。可选：托托在她身旁朝卡利达叫；另外三人在远处奔来，小而模糊。
- 不要：见血、伤口、撕裂、恐怖特写；1939 电影的任何视觉元素。
- 截图摆不出、按描述画的：卡利达抬爪、多萝西的昏迷姿势。

### [ART-240] 序章第一页重画（序章，N-68）
- 状态：**用户否决，不再下单、不再改**（2026-11-05 试玩 N-83）：「这张图片不行，我们不是来弄人物大合照的」。序章第一页换回 ART-050 灰色那张（`N_Intro1` 在 ecb10064 的版本），序章来接。用户认可那种灰色旧画风用在序章，这是“截图风格”规则的例外，只限这一页的决定。
- 状态：**通过 v6**（2026-11-05，美术流水线，v5 本地压黑托托）：烟囱顶 y 122，脚 y 665 以内。`concept/ART-240_ch0_intro1_v6.png`，已通知序章。
- 状态：v5 已下单（2026-11-05，美术流水线，序章要求）：v4 进游戏后分隔线和文字压在人物身上，房子和全家整体上移缩小，输入 `concept/ref/ART-240/ART-240_v5_layout.png`，输出 `concept/ART-240_ch0_intro1_v5.png`。硬指标：脸在 y 550 以上，脚在 y 670 以上，y 690 以下只有地面矮草，烟囱顶在 y 100 以下。v4 暂用。
- 状态：**v4 通过**（2026-11-05，美术流水线）：`concept/ART-240_ch0_intro1_v4.png`，亮度/饱和度 59/41，截图 50/42。已告诉序章，接入 `Art/Narration/N_Intro1.png`（`ch0_intro_1`）。
- 状态：v3 画风通过，局部改 v4 `concept/ART-240_ch0_intro1_v4.png`（2026-11-05，美术流水线）：托托垂耳、草原金黄、木屋风化木纹。亮度和饱和度 v3 56/40，截图 50/42。要求详见 CHANNEL.md。用户：要符合实际 3D 模型，不要这么灰。截图 `concept/ref/ART-240/`。对应 `ch0_intro_1`。输出 `concept/ART-240_ch0_intro1_v1.png`，3:2，1536×1024；通过后告诉序章，放 `Assets/_Project/Art/Narration/N_Intro1.png`。房子照现有 `SM_HouseExterior`，SM_HouseV2 到货后外观可能不一致。

### [ART-221a v3] 第二章首图（第二章）
- 状态：**v8 通过**（2026-11-05，美术流水线）：`concept/ART-221a_ch2_intro_v8.png`，是 v7 在本地把托托调深。亮度/饱和度 v7 70/64，截图 66/57。已告诉第二章，接入 `Art/Narration/N2_Intro.png`（`ch2_intro_1`）。
- 状态：v6 帽子通过，出 v7 `concept/ART-221a_ch2_intro_v7.png`（2026-11-05，美术流水线）：人和托托沿路前移（脚约 y 660），天回到截图的灰蓝。v6 亮度/饱和度 71/64，截图 66/57。
- 状态：v6 加一条（2026-11-05，美术流水线）：多萝西和托托沿路再往前走，脚在约 y 660，y 690 以下只有路和草。
- 状态：v5 帽子被去掉、天偏灰，局部改 v6 `concept/ART-221a_ch2_intro_v6.png`（2026-11-05，美术流水线）。亮度/饱和度 v5 65/53，截图 66/57。
- 状态：v4 风景通过，只改多萝西出 v5 `concept/ART-221a_ch2_intro_v5.png`（2026-11-05，美术流水线）：去蝴蝶结、头发、格子袖。要求详见 CHANNEL.md。截图 `concept/ref/ART-221a/`，构图以 `ch2_road_corn_wide.png` 为准。用户：要素都对得上但样子完全不一样，不可接受。
- 用途：`ch2_intro_1`（第二章开场旁白）；`Assets/_Project/Art/Narration/N2_Intro.png`。
- 内容同 v2：多萝西和托托背对镜头走在黄砖路上，路边是玉米和蓝篱笆；还没有稻草人和乌鸦。
- 游戏里没有的不要画：v2 里的柏树林、满山蓝顶房子、花海和向日葵，截图里没有就去掉。人物造型照 STYLE_GUIDE。

### [ART-238] 第五章开场旁白页（代替 ART-185a）
- 状态：**v2 通过**（2026-11-05，美术流水线）：`concept/ART-238_ch5_intro_v2.png`，亮度/饱和度 53/73，截图 44/71。河的位置是美术流水线定的，已请第五章确认，接入 `Art/Narration/N5_Intro.png`（`ch5_intro_2`）。
- 状态：已重新下单（2026-11-05，美术流水线），截图 `concept/ref/ART-238/`，输出 `concept/ART-238_ch5_intro_v2.png`，要求详见 CHANNEL.md。“不要花海”作废，新版花田留在远处。（铁皮人不再照 ART-213 v3）。以下是旧记录：
- 状态：v1 退回局部 v2（2026-11-04，美术流水线）：铁皮人的脸和帽环、稻草人的眼睛、多萝西的发色；输出 `concept/ART-238_ch5_intro_v2.png`。配 `ch5_intro_2`（第五章确认），要求详见 CHANNEL.md。傍晚，大河挡路，铁皮人砍第一棵小树，其他人在旁边等。不要木筏、圆木、绳子、教堂小镇、花海。
- 输出：`concept/ART-238_ch5_intro_v1.png`，1536×1024。到货告诉第五章，放 `Art/Narration/N5_Intro.png`。

### [ART-241] 第四章开场旁白页（N4_Intro，配 ch4_intro_2）
- 状态：**通过 v4**（2026-11-05，美术流水线，v3 本地修）：上移 26 像素，脚 y 662；饱和度 68→59（截图 54）。`concept/ART-241_ch4_intro_v4.png`，已通知第四章。
- 状态：v2 退回 v3（2026-11-05，美术流水线）：稻草人多了篮子，多萝西帽子和发髻不对，右边缘紫色物。脚 y 687 和饱和度 65/54 出图后本地调。
- 状态：v1 退回 v2（2026-11-05，美术流水线）：裙子开缝、黑鞋、托托的脸、多萝西的表情。亮度/饱和度 34/61，截图 33/54。
- 状态：已下单（2026-11-05，美术流水线），截图 e841fe3f，输出 `concept/ART-241_ch4_intro_v1.png`，要求详见 CHANNEL.md。
- 状态：等第四章的截图（2026-11-05，美术流水线，总指挥要求），截图放 `concept/ref/ART-241/`。没有旧单和旧图。
- 内容：密林深处，黄砖路上落满枯枝枯叶，光线暗。多萝西、稻草人、铁皮人走着，托托紧贴多萝西。树丛深处看不见的野兽在低吼，画面里不出现野兽，也没有狮子。接入 `Art/Narration/N4_Intro.png`，第四章重建。

### [ART-242] 第四章结尾第一页（N4_End1，配 ch4_end_1）
- 状态：**通过 v2**（2026-11-05，美术流水线），`concept/ART-242_ch4_end1_v2.png`，已通知第四章。
- 状态：v1 姿势和月夜通过，退回 v2（2026-11-05，美术流水线）：去砖路、银鞋、头发、斧头、稻草人手里的东西。亮度 26，截图临时打光 14，按单子要亮些。
- 状态：已下单（2026-11-05，美术流水线），截图 e841fe3f，输出 `concept/ART-242_ch4_end1_v1.png`，要求详见 CHANNEL.md。
- 状态：等第四章的截图，放 `concept/ref/ART-242/`。没有旧单和旧图。
- 内容：夜里，河边大树下。狮子醒着守夜，多萝西靠着他的鬃毛睡着，托托蜷在她怀里。接入 `Art/Narration/N4_End1.png`。

### [ART-243] 第四章结尾第二页（N4_End2，配 ch4_end_2）
- 状态：**通过 v2**（2026-11-05，美术流水线），`concept/ART-243_ch4_end2_v2.png`，已通知第四章。
- 状态：v1 只改一处出 v2（2026-11-05，美术流水线）：稻草人膝边的东西。亮度 31，截图 13，按单子要亮些。
- 状态：已下单（2026-11-05，美术流水线），截图 e841fe3f，输出 `concept/ART-243_ch4_end2_v1.png`，要求详见 CHANNEL.md。
- 状态：等第四章的截图，放 `concept/ref/ART-243/`。没有旧单和旧图。
- 内容：同一夜，从多萝西快睡着的视角看三个伙伴：稻草人、铁皮人、狮子，安静地守在大树下。接入 `Art/Narration/N4_End2.png`。

### [ART-244] 第六章开场旁白页（N6_Intro，配 ch6_intro_2）
- 状态：**通过 v2**（2026-11-05，美术流水线），`concept/ART-244_ch6_intro_v2.png`，脚 y 650，门铃和截图一致，已通知第五章。
- 状态：v1 构图通过，退回 v2（2026-11-05，美术流水线）：多萝西双辫和背带裙、托托尖耳、颜色太艳（饱和度 64，截图 44）。
- 状态：已下单（2026-11-05，美术流水线），截图 e7127d0d，输出 `concept/ART-244_ch6_intro_v1.png`，要求详见 CHANNEL.md。
- 状态：等第五章（第六章归它）的截图，放 `concept/ref/ART-244/`。没有旧单和旧图。
- 内容：下午，黄砖路到了尽头，高大厚实的绿色城墙镶满翡翠，闪闪发亮，只有一道大门，门边挂着铃铛。四人和托托在路尽头望着。接入 `Art/Narration/N6_Intro.png`。

### [ART-245] 第六章结尾第一页（N6_End1，配 ch6_end_1）
- 状态：**通过 v3**（2026-11-05，美术流水线，v2 本地修）：饱和度 65→50（截图 48），托托压黑，头发赤褐，去掉多余斧柄。`concept/ART-245_ch6_end1_v3.png`，已通知第五章。
- 状态：v1 构图和落日通过，退回 v2（2026-11-05，美术流水线）：托托、多萝西的鞋和头发、天收一点（饱和度 63，截图 48）。
- 状态：已下单（2026-11-05，美术流水线），截图 e7127d0d，输出 `concept/ART-245_ch6_end1_v1.png`，要求详见 CHANNEL.md。
- 状态：等第五章的截图，放 `concept/ref/ART-245/`。没有旧单和旧图。
- 内容：走出翡翠城，没有路，只有田野和西沉的太阳，翡翠城在身后。接入 `Art/Narration/N6_End1.png`。

### [ART-246] 第六章结尾第二页（N6_End2，配 ch6_end_2）
- 状态：**通过 v3**（2026-11-05，美术流水线，v2 本地修）：托托压黑，头发赤褐；饱和度 52 与截图相同。`concept/ART-246_ch6_end2_v3.png`，已通知第五章。
- 状态：v1 构图和落日通过，退回 v2（2026-11-05，美术流水线）：多萝西双辫和红鞋、托托、饱和度收一点（72，截图 52）。
- 状态：已下单（2026-11-05，美术流水线），截图 e7127d0d，输出 `concept/ART-246_ch6_end2_v1.png`，要求详见 CHANNEL.md。
- 状态：等第五章的截图，放 `concept/ref/ART-246/`。没有旧单和旧图。
- 内容：傍晚的田野，四人和托托靠在一起，多萝西望着西边：“可是我们四个一起走。”不画奥兹。接入 `Art/Narration/N6_End2.png`。

### N-110 翡翠城的人（2026-11-05，用户：每种人城里最多一个；先出图审核，**用户登录之前不上 Tripo**）
- 清单：下面 12 种新人，加现有 SK_CitizenM、SK_CitizenF、SK_Child 各一个，街上 15 人（现在 34 人：行人 22、站着的 10、小贩 1、孩子 1）。士兵、守门人、女仆另算。人数和位置归第五章。
- 都不戴眼镜：N-109 已取消眼镜，改成绿幕。
- 审核记下的风险（2026-11-05）：手指都并在一起，Tripo 可能做成连指；长裙的人（老婆婆、老板娘、富太太、年轻母亲、姑娘）走路时裙子可能撕开（女巫的袍子出过这事），要么只站着，要么进 `figure_build` 加裙骨。不拿东西，免得 Tripo 把东西和手粘在一起。

### [ART-247] EC_lemonade_seller 卖柠檬水的男人 T-pose 四视图（给 Tripo）
- 状态：**完成，已进 Unity**（2026-11-06/07，美术流水线）：Tripo 第二个账号（智能网格 100、贴图 20、人形 Mixamo 绑定 20），`Characters/Citizen/SK_LemonadeSeller`，Humanoid，avatar 有效。
- 状态：已下单（2026-11-05，美术流水线，N-110）。
- 原著：a man was selling green lemonade。替代现在换围裙的 SK_CitizenM。约 1.65 m，矮胖。
- 参考：`concept/ART-199_ec_citizen_m_tpose_v1.png`、`concept/ART-200_ec_citizen_f_tpose_v1.png`（画风）；`concept/ref/ART-247/game_maid_skin_green.png`（游戏里的肤色）。
- 输出：`concept/ART-247_ec_lemonade_seller_tpose_v1.png` + 五个拆分（front、left、back、right、threequarter）。
- 之后：审核通过后等用户登录 Tripo；`Art/Characters/Citizen/SK_LemonadeSeller.fbx`。

```text
Character turnaround sheet for a 3D game model: front, left side, back and right side views plus a three-quarter view, standard T-pose (arms straight out horizontally, palms down, fingers open and separate, feet shoulder-width apart, hands empty), identical in every view, orthographic. A stout, jolly middle-aged man who sells lemonade from a cart, about 1.65 m and round in the belly: rolled shirt sleeves, a striped apron to the knees, a flat straw hat with a green band, clean-shaven with round cheeks. The back view shows the back of the head clearly, no face at the back. Skin faintly but clearly green, the green of the reference screenshot; clothes in several different greens with small cream, brass or dark accents; no spectacles. Same painting style and level of detail as the ART-199 and ART-200 sheets; a real person of this age and build, not the same body resized. Plain light gray background, even soft studio light, no cast shadows, no text, no other people, nothing held, nothing else in frame; clean readable shapes suitable for 3D modelling. {STYLE}
```

### [ART-248] EC_popcorn_granny 卖爆米花的老婆婆 T-pose 四视图（给 Tripo）
- 状态：**完成，已进 Unity**（2026-11-06/07，美术流水线）：Tripo 第二个账号（智能网格 100、贴图 20、人形 Mixamo 绑定 20），`Characters/Citizen/SK_PopcornGranny`，Humanoid，avatar 有效。
- 状态：已下单（2026-11-05，美术流水线，N-110）。
- 原著：green pop-corn。约 1.45 m，驼背。
- 参考：`concept/ART-199_ec_citizen_m_tpose_v1.png`、`concept/ART-200_ec_citizen_f_tpose_v1.png`（画风）；`concept/ref/ART-247/game_maid_skin_green.png`（游戏里的肤色）。
- 输出：`concept/ART-248_ec_popcorn_granny_tpose_v1.png` + 五个拆分（front、left、back、right、threequarter）。
- 之后：审核通过后等用户登录 Tripo；`Art/Characters/Citizen/SK_PopcornGranny.fbx`。

```text
Character turnaround sheet for a 3D game model: front, left side, back and right side views plus a three-quarter view, standard T-pose (arms straight out horizontally, palms down, fingers open and separate, feet shoulder-width apart, hands empty), identical in every view, orthographic. A tiny, slightly stooped old woman who sells pop-corn, about 1.45 m: thin wrists, a crossed woollen shawl, a long plain skirt falling straight, a frilled mob cap over thin grey-white hair, deep smile lines. The back view shows the back of the head clearly, no face at the back. Skin faintly but clearly green, the green of the reference screenshot; clothes in several different greens with small cream, brass or dark accents; no spectacles. Same painting style and level of detail as the ART-199 and ART-200 sheets; a real person of this age and build, not the same body resized. Plain light gray background, even soft studio light, no cast shadows, no text, no other people, nothing held, nothing else in frame; clean readable shapes suitable for 3D modelling. {STYLE}
```

### [ART-249] EC_hat_seller 卖帽子的瘦高男人 T-pose 四视图（给 Tripo）
- 状态：**完成**（2026-11-05 审核通过 v1；Tripo 已生成，`Characters/Citizen/SK_HatSeller.fbx` 在游戏里。2026-11-06 美术流水线补记状态）。
- 状态：已下单（2026-11-05，美术流水线，N-110）。
- 原著：green hats。约 1.85 m，瘦高。
- 参考：`concept/ART-199_ec_citizen_m_tpose_v1.png`、`concept/ART-200_ec_citizen_f_tpose_v1.png`（画风）；`concept/ref/ART-247/game_maid_skin_green.png`（游戏里的肤色）。
- 输出：`concept/ART-249_ec_hat_seller_tpose_v1.png` + 五个拆分（front、left、back、right、threequarter）。
- 之后：审核通过后等用户登录 Tripo；`Art/Characters/Citizen/SK_HatSeller.fbx`。

```text
Character turnaround sheet for a 3D game model: front, left side, back and right side views plus a three-quarter view, standard T-pose (arms straight out horizontally, palms down, fingers open and separate, feet shoulder-width apart, hands empty), identical in every view, orthographic. A very tall, thin man who sells hats, about 1.85 m with long legs and narrow shoulders: a long narrow tailcoat, a striped waistcoat, one tall fancy hat with a ribbon, a neat small moustache, a long face. The back view shows the back of the head clearly, no face at the back. Skin faintly but clearly green, the green of the reference screenshot; clothes in several different greens with small cream, brass or dark accents; no spectacles. Same painting style and level of detail as the ART-199 and ART-200 sheets; a real person of this age and build, not the same body resized. Plain light gray background, even soft studio light, no cast shadows, no text, no other people, nothing held, nothing else in frame; clean readable shapes suitable for 3D modelling. {STYLE}
```

### [ART-250] EC_sweet_shop_woman 糖果店老板娘 T-pose 四视图（给 Tripo）
- 状态：**完成，已进 Unity**（2026-11-06/07，美术流水线）：Tripo 第二个账号（智能网格 100、贴图 20、人形 Mixamo 绑定 20），`Characters/Citizen/SK_SweetShopWoman`，Humanoid，avatar 有效。
- 状态：已下单（2026-11-05，美术流水线，N-110）。
- 原著：green candy。约 1.55 m，丰满。
- 参考：`concept/ART-199_ec_citizen_m_tpose_v1.png`、`concept/ART-200_ec_citizen_f_tpose_v1.png`（画风）；`concept/ref/ART-247/game_maid_skin_green.png`（游戏里的肤色）。
- 输出：`concept/ART-250_ec_sweet_shop_woman_tpose_v1.png` + 五个拆分（front、left、back、right、threequarter）。
- 之后：审核通过后等用户登录 Tripo；`Art/Characters/Citizen/SK_SweetShopWoman.fbx`。

```text
Character turnaround sheet for a 3D game model: front, left side, back and right side views plus a three-quarter view, standard T-pose (arms straight out horizontally, palms down, fingers open and separate, feet shoulder-width apart, hands empty), identical in every view, orthographic. A plump, rosy, cheerful shopkeeper woman of about fifty who keeps a sweet shop, about 1.55 m: a broad bib apron with two big pockets over a short-sleeved dress to the ankle, falling fairly straight, hair in a high round bun with no hat. The back view shows the back of the head clearly, no face at the back. Skin faintly but clearly green, the green of the reference screenshot; clothes in several different greens with small cream, brass or dark accents; no spectacles. Same painting style and level of detail as the ART-199 and ART-200 sheets; a real person of this age and build, not the same body resized. Plain light gray background, even soft studio light, no cast shadows, no text, no other people, nothing held, nothing else in frame; clean readable shapes suitable for 3D modelling. {STYLE}
```

### [ART-251] EC_carter 推小车的小伙子 T-pose 四视图（给 Tripo）
- 状态：**完成**（2026-11-05 审核通过 v1；Tripo 已生成，`Characters/Citizen/SK_Carter.fbx` 在游戏里。2026-11-06 美术流水线补记状态）。
- 状态：已下单（2026-11-05，美术流水线，N-110）。
- 原著：men push things about in little green carts。约 1.78 m，宽肩。
- 参考：`concept/ART-199_ec_citizen_m_tpose_v1.png`、`concept/ART-200_ec_citizen_f_tpose_v1.png`（画风）；`concept/ref/ART-247/game_maid_skin_green.png`（游戏里的肤色）。
- 输出：`concept/ART-251_ec_carter_tpose_v1.png` + 五个拆分（front、left、back、right、threequarter）。
- 之后：审核通过后等用户登录 Tripo；`Art/Characters/Citizen/SK_Carter.fbx`。

```text
Character turnaround sheet for a 3D game model: front, left side, back and right side views plus a three-quarter view, standard T-pose (arms straight out horizontally, palms down, fingers open and separate, feet shoulder-width apart, hands empty), identical in every view, orthographic. A broad-shouldered young working man who pushes a handcart, about 1.78 m: rolled sleeves, braces over a collarless shirt, sturdy trousers tucked into heavy boots, a knotted neckerchief, short tousled hair and no hat, a strong jaw. The back view shows the back of the head clearly, no face at the back. Skin faintly but clearly green, the green of the reference screenshot; clothes in several different greens with small cream, brass or dark accents; no spectacles. Same painting style and level of detail as the ART-199 and ART-200 sheets; a real person of this age and build, not the same body resized. Plain light gray background, even soft studio light, no cast shadows, no text, no other people, nothing held, nothing else in frame; clean readable shapes suitable for 3D modelling. {STYLE}
```

### [ART-252] EC_old_gentleman 老绅士 T-pose 四视图（给 Tripo）
- 状态：**完成，已进 Unity**（2026-11-06/07，美术流水线）：Tripo 第二个账号（智能网格 100、贴图 20、人形 Mixamo 绑定 20），`Characters/Citizen/SK_OldGentleman`，Humanoid，avatar 有效。
- 状态：已下单（2026-11-05，美术流水线，N-110）。
- 城里富足。约 1.68 m，略胖，白鬓角（不要长绿胡子，那是士兵的）。
- 参考：`concept/ART-199_ec_citizen_m_tpose_v1.png`、`concept/ART-200_ec_citizen_f_tpose_v1.png`（画风）；`concept/ref/ART-247/game_maid_skin_green.png`（游戏里的肤色）。
- 输出：`concept/ART-252_ec_old_gentleman_tpose_v1.png` + 五个拆分（front、left、back、right、threequarter）。
- 之后：审核通过后等用户登录 Tripo；`Art/Characters/Citizen/SK_OldGentleman.fbx`。

```text
Character turnaround sheet for a 3D game model: front, left side, back and right side views plus a three-quarter view, standard T-pose (arms straight out horizontally, palms down, fingers open and separate, feet shoulder-width apart, hands empty), identical in every view, orthographic. A dignified, slightly portly old gentleman, about 1.68 m: a knee-length frock coat, a watch chain across the waistcoat, a low top hat, white side-whiskers and no long beard, bushy eyebrows. The back view shows the back of the head clearly, no face at the back. Skin faintly but clearly green, the green of the reference screenshot; clothes in several different greens with small cream, brass or dark accents; no spectacles. Same painting style and level of detail as the ART-199 and ART-200 sheets; a real person of this age and build, not the same body resized. Plain light gray background, even soft studio light, no cast shadows, no text, no other people, nothing held, nothing else in frame; clean readable shapes suitable for 3D modelling. {STYLE}
```

### [ART-253] EC_fine_lady 富太太 T-pose 四视图（给 Tripo）
- 状态：**完成，已进 Unity**（2026-11-06/07，美术流水线）：Tripo 第二个账号（智能网格 100、贴图 20、人形 Mixamo 绑定 20），`Characters/Citizen/SK_FineLady`，Humanoid，avatar 有效。
- 状态：已下单（2026-11-05，美术流水线，N-110）。
- 城里富足。约 1.66 m，挺拔。
- 参考：`concept/ART-199_ec_citizen_m_tpose_v1.png`、`concept/ART-200_ec_citizen_f_tpose_v1.png`（画风）；`concept/ref/ART-247/game_maid_skin_green.png`（游戏里的肤色）。
- 输出：`concept/ART-253_ec_fine_lady_tpose_v1.png` + 五个拆分（front、left、back、right、threequarter）。
- 之后：审核通过后等用户登录 Tripo；`Art/Characters/Citizen/SK_FineLady.fbx`。

```text
Character turnaround sheet for a 3D game model: front, left side, back and right side views plus a three-quarter view, standard T-pose (arms straight out horizontally, palms down, fingers open and separate, feet shoulder-width apart, hands empty), identical in every view, orthographic. A tall, upright, well-to-do lady in her forties, about 1.66 m: a fitted long gown with a small bustle at the back and a narrow skirt, not a hoop, a high lace collar, a wide-brimmed hat with a ribbon and one feather, hair up beneath it. The back view shows the back of the head clearly, no face at the back. Skin faintly but clearly green, the green of the reference screenshot; clothes in several different greens with small cream, brass or dark accents; no spectacles. Same painting style and level of detail as the ART-199 and ART-200 sheets; a real person of this age and build, not the same body resized. Plain light gray background, even soft studio light, no cast shadows, no text, no other people, nothing held, nothing else in frame; clean readable shapes suitable for 3D modelling. {STYLE}
```

### [ART-254] EC_young_mother 年轻母亲 T-pose 四视图（给 Tripo）
- 状态：**完成，已进 Unity**（2026-11-06/07，美术流水线）：Tripo 第二个账号（智能网格 100、贴图 20、人形 Mixamo 绑定 20），`Characters/Citizen/SK_YoungMother`，Humanoid，avatar 有效。
- 状态：已下单（2026-11-05，美术流水线，N-110）。
- 原著：孩子们见到狮子躲到妈妈身后。约 1.62 m，朴素。
- 参考：`concept/ART-199_ec_citizen_m_tpose_v1.png`、`concept/ART-200_ec_citizen_f_tpose_v1.png`（画风）；`concept/ref/ART-247/game_maid_skin_green.png`（游戏里的肤色）。
- 输出：`concept/ART-254_ec_young_mother_tpose_v1.png` + 五个拆分（front、left、back、right、threequarter）。
- 之后：审核通过后等用户登录 Tripo；`Art/Characters/Citizen/SK_YoungMother.fbx`。

```text
Character turnaround sheet for a 3D game model: front, left side, back and right side views plus a three-quarter view, standard T-pose (arms straight out horizontally, palms down, fingers open and separate, feet shoulder-width apart, hands empty), identical in every view, orthographic. A young mother in her twenties, slight and kind-faced, about 1.62 m: a plain long-sleeved work dress to the ankle falling straight, a headscarf tied under the chin at the nape, a short shawl over the shoulders, a loose plait down her back. The back view shows the back of the head clearly, no face at the back. Skin faintly but clearly green, the green of the reference screenshot; clothes in several different greens with small cream, brass or dark accents; no spectacles. Same painting style and level of detail as the ART-199 and ART-200 sheets; a real person of this age and build, not the same body resized. Plain light gray background, even soft studio light, no cast shadows, no text, no other people, nothing held, nothing else in frame; clean readable shapes suitable for 3D modelling. {STYLE}
```

### [ART-255] EC_girl 小女孩 T-pose 四视图（给 Tripo）
- 状态：**完成，已进 Unity**（2026-11-06/07，美术流水线）：Tripo 第二个账号（智能网格 100、贴图 20、人形 Mixamo 绑定 20），`Characters/Citizen/SK_Girl`，Humanoid，avatar 有效。
- 状态：已下单（2026-11-05，美术流水线，N-110）。
- 原著 children。约 1.25 m，九岁。
- 参考：`concept/ART-199_ec_citizen_m_tpose_v1.png`、`concept/ART-200_ec_citizen_f_tpose_v1.png`（画风）；`concept/ref/ART-247/game_maid_skin_green.png`（游戏里的肤色）。
- 输出：`concept/ART-255_ec_girl_tpose_v1.png` + 五个拆分（front、left、back、right、threequarter）。
- 之后：审核通过后等用户登录 Tripo；`Art/Characters/Citizen/SK_Girl.fbx`。

```text
Character turnaround sheet for a 3D game model: front, left side, back and right side views plus a three-quarter view, standard T-pose (arms straight out horizontally, palms down, fingers open and separate, feet shoulder-width apart, hands empty), identical in every view, orthographic. A lively girl of about nine, about 1.25 m with a child's proportions: a knee-length dress with a wide sash, striped stockings, ankle boots, short bobbed hair with one large ribbon on top, missing a front tooth when she smiles. The back view shows the back of the head clearly, no face at the back. Skin faintly but clearly green, the green of the reference screenshot; clothes in several different greens with small cream, brass or dark accents; no spectacles. Same painting style and level of detail as the ART-199 and ART-200 sheets; a real person of this age and build, not the same body resized. Plain light gray background, even soft studio light, no cast shadows, no text, no other people, nothing held, nothing else in frame; clean readable shapes suitable for 3D modelling. {STYLE}
```

### [ART-256] EC_boy 男孩 T-pose 四视图（给 Tripo）
- 状态：**完成，已进 Unity**（2026-11-06/07，美术流水线）：Tripo 第二个账号（智能网格 100、贴图 20、人形 Mixamo 绑定 20），`Characters/Citizen/SK_Boy`，Humanoid，avatar 有效。
- 状态：已下单（2026-11-05，美术流水线，N-110）。
- 原著 children，用绿便士买柠檬水。约 1.38 m，十一岁，瘦。
- 参考：`concept/ART-199_ec_citizen_m_tpose_v1.png`、`concept/ART-200_ec_citizen_f_tpose_v1.png`（画风）；`concept/ref/ART-247/game_maid_skin_green.png`（游戏里的肤色）。
- 输出：`concept/ART-256_ec_boy_tpose_v1.png` + 五个拆分（front、left、back、right、threequarter）。
- 之后：审核通过后等用户登录 Tripo；`Art/Characters/Citizen/SK_Boy.fbx`。

```text
Character turnaround sheet for a 3D game model: front, left side, back and right side views plus a three-quarter view, standard T-pose (arms straight out horizontally, palms down, fingers open and separate, feet shoulder-width apart, hands empty), identical in every view, orthographic. A skinny boy of about eleven, about 1.38 m with a child's proportions: knee breeches, braces over a loose shirt with one sleeve rolled, long socks, scuffed boots, a soft flat cap pushed back, freckles and sticking-out ears. The back view shows the back of the head clearly, no face at the back. Skin faintly but clearly green, the green of the reference screenshot; clothes in several different greens with small cream, brass or dark accents; no spectacles. Same painting style and level of detail as the ART-199 and ART-200 sheets; a real person of this age and build, not the same body resized. Plain light gray background, even soft studio light, no cast shadows, no text, no other people, nothing held, nothing else in frame; clean readable shapes suitable for 3D modelling. {STYLE}
```

### [ART-257] EC_tailor 裁缝 T-pose 四视图（给 Tripo）
- 状态：**完成，已进 Unity**（2026-11-06/07，美术流水线）：Tripo 第二个账号（智能网格 100、贴图 20、人形 Mixamo 绑定 20），`Characters/Citizen/SK_Tailor`，Humanoid，avatar 有效。
- 状态：已下单（2026-11-05，美术流水线，N-110）。
- 原著：green clothes of all sorts。约 1.7 m，瘦，微驼。
- 参考：`concept/ART-199_ec_citizen_m_tpose_v1.png`、`concept/ART-200_ec_citizen_f_tpose_v1.png`（画风）；`concept/ref/ART-247/game_maid_skin_green.png`（游戏里的肤色）。
- 输出：`concept/ART-257_ec_tailor_tpose_v1.png` + 五个拆分（front、left、back、right、threequarter）。
- 之后：审核通过后等用户登录 Tripo；`Art/Characters/Citizen/SK_Tailor.fbx`。

```text
Character turnaround sheet for a 3D game model: front, left side, back and right side views plus a three-quarter view, standard T-pose (arms straight out horizontally, palms down, fingers open and separate, feet shoulder-width apart, hands empty), identical in every view, orthographic. A thin, slightly hunched middle-aged tailor, about 1.7 m: shirt sleeves with sleeve garters, a neat buttoned waistcoat, a measuring tape around his neck hanging down both sides, a bald crown with a ring of short hair, a pointed little beard. The back view shows the back of the head clearly, no face at the back. Skin faintly but clearly green, the green of the reference screenshot; clothes in several different greens with small cream, brass or dark accents; no spectacles. Same painting style and level of detail as the ART-199 and ART-200 sheets; a real person of this age and build, not the same body resized. Plain light gray background, even soft studio light, no cast shadows, no text, no other people, nothing held, nothing else in frame; clean readable shapes suitable for 3D modelling. {STYLE}
```

### [ART-258] EC_shop_girl 店里的姑娘 T-pose 四视图（给 Tripo）
- 状态：**完成，已进 Unity**（2026-11-06/07，美术流水线）：Tripo 第二个账号（智能网格 100、贴图 20、人形 Mixamo 绑定 20），`Characters/Citizen/SK_ShopGirl`，Humanoid，avatar 有效。
- 状态：已下单（2026-11-05，美术流水线，N-110）。
- 约 1.58 m，十七八岁。
- 参考：`concept/ART-199_ec_citizen_m_tpose_v1.png`、`concept/ART-200_ec_citizen_f_tpose_v1.png`（画风）；`concept/ref/ART-247/game_maid_skin_green.png`（游戏里的肤色）。
- 输出：`concept/ART-258_ec_shop_girl_tpose_v1.png` + 五个拆分（front、left、back、right、threequarter）。
- 之后：审核通过后等用户登录 Tripo；`Art/Characters/Citizen/SK_ShopGirl.fbx`。

```text
Character turnaround sheet for a 3D game model: front, left side, back and right side views plus a three-quarter view, standard T-pose (arms straight out horizontally, palms down, fingers open and separate, feet shoulder-width apart, hands empty), identical in every view, orthographic. A cheerful girl of about seventeen who works in the clothes shop, about 1.58 m: a high-necked blouse with puffed sleeves, a long narrow skirt with a belt, a small bow at the collar, thick wavy hair tied back with a wide ribbon and falling to the shoulder blades, no hat. The back view shows the back of the head clearly, no face at the back. Skin faintly but clearly green, the green of the reference screenshot; clothes in several different greens with small cream, brass or dark accents; no spectacles. Same painting style and level of detail as the ART-199 and ART-200 sheets; a real person of this age and build, not the same body resized. Plain light gray background, even soft studio light, no cast shadows, no text, no other people, nothing held, nothing else in frame; clean readable shapes suitable for 3D modelling. {STYLE}
```

### N-94 铁皮人故事图 2–6 重画（2026-11-05，用户：其余按第一张的画风和人物形象重画，人物严格照第一张）
- **这批不走游戏截图风格，以 `concept/ART-230_ch3_story_1_v1.png` 为准**，用户明确说的；只限这一批。第 1 张不动。清单来自第三章，用户说“四张”，游戏里其实是六张，所以重画 5 张。

### [ART-259] 铁皮人故事第 2 张（N3_Story_2）
- 状态：**最终 v2**（2026-11-05，美术流水线，上一版本地缩放下移）：16:9 下头顶和帽尖不被裁，脚在分隔线以上。第三章接入。
- 状态：**通过 v1**：`concept/ART-259_ch3_story_2_v1.png`（2026-11-05，美术流水线）。
- 状态：已下单（2026-11-05，美术流水线，N-94）。
- 字幕 ch3_story_2：我爱上了一位美丽的芒奇金姑娘，打算一挣够钱，就盖一座好房子娶她。
- 输入：`concept/ART-230_ch3_story_1_v1.png`。
- 输出：`concept/ART-259_ch3_story_2_v1.png`，1536×1024。通过后告诉第三章，接入 `Art/Narration/N3_Story_2.png`。

```text
Redraw in exactly the style of the reference image concept/ART-230_ch3_story_1_v1.png: the same rich painterly storybook rendering, warm golden light and detail, the same dark vignette fading into the corners. One of a six-page storybook from L. Frank Baum's 1900 book, not the 1939 film. 1536x1024, no text, no speech bubbles, no borders, no blood, no severed limbs. Layout: faces above y 550, feet above y 670, only ground or floor below y 690, because the caption covers the lower part of the picture. At the edge of the forest in front of the same log cottage, the same young woodman as in the reference image, exactly: a tall, slim grown man with long limbs and a long thin face, tousled brown hair, a gentle closed smile; a crooked pointed wide-brimmed slate-blue hat with a brown leather band, a patched slate-blue buttoned jacket with the cuffs rolled, a brown belt, patched slate-blue trousers, scuffed brown boots, holds a small bunch of wildflowers and meets a beautiful grown Munchkin young woman; they smile shyly at each other. She is a grown woman of his age with the same slim adult proportions, not a child: a soft blue dress with a white apron and a small blue pointed hat with tiny bells on its brim, the Munchkin colour and the bells from the book.
```

### [ART-260] 铁皮人故事第 3 张（N3_Story_3）
- 状态：**最终 v3**（2026-11-05，美术流水线，上一版本地缩放下移）：16:9 下头顶和帽尖不被裁，脚在分隔线以上。第三章接入。
- 状态：**通过 v2**（v1 本地上移 45 像素，脚约 y 665）：`concept/ART-260_ch3_story_3_v2.png`（2026-11-05，美术流水线）。
- 状态：已下单（2026-11-05，美术流水线，N-94）。
- 字幕 ch3_story_3：和她同住的老妇人不愿意她出嫁，就去求东方的恶女巫，给我的斧头下了咒。
- 输入：`concept/ART-230_ch3_story_1_v1.png`。
- 输出：`concept/ART-260_ch3_story_3_v1.png`，1536×1024。通过后告诉第三章，接入 `Art/Narration/N3_Story_3.png`。

```text
Redraw in exactly the style of the reference image concept/ART-230_ch3_story_1_v1.png: the same rich painterly storybook rendering, warm golden light and detail, the same dark vignette fading into the corners. One of a six-page storybook from L. Frank Baum's 1900 book, not the 1939 film. 1536x1024, no text, no speech bubbles, no borders, no blood, no severed limbs. Layout: faces above y 550, feet above y 670, only ground or floor below y 690, because the caption covers the lower part of the picture. Inside a dim cottage lit by one small window, a lazy old woman in blue Munchkin clothes hands a basket to the Wicked Witch of the East, a thin, bent old woman with grey hair and a dark cloak: no green skin, no pointed hat, no broom. The witch points a bony finger at the woodman's axe from the reference image, leaning against the wall and glowing faintly and darkly. The woodman is not in this picture.
```

### [ART-261] 铁皮人故事第 4 张（N3_Story_4）
- 状态：**最终 v3**（2026-11-05，美术流水线，上一版本地缩放下移）：16:9 下头顶和帽尖不被裁，脚在分隔线以上。第三章接入。
- 状态：**通过 v2**：`concept/ART-261_ch3_story_4_v2.png`（2026-11-05，美术流水线）。
- 状态：已下单（2026-11-05，美术流水线，N-94）。
- 字幕 ch3_story_4：斧头一次又一次从我手里滑脱。每一次，锡匠都用锡给我做一块新的身子。
- 输入：`concept/ART-230_ch3_story_1_v1.png`。
- 输出：`concept/ART-261_ch3_story_4_v1.png`，1536×1024。通过后告诉第三章，接入 `Art/Narration/N3_Story_4.png`。

```text
Redraw in exactly the style of the reference image concept/ART-230_ch3_story_1_v1.png: the same rich painterly storybook rendering, warm golden light and detail, the same dark vignette fading into the corners. One of a six-page storybook from L. Frank Baum's 1900 book, not the 1939 film. 1536x1024, no text, no speech bubbles, no borders, no blood, no severed limbs. Layout: faces above y 550, feet above y 670, only ground or floor below y 690, because the caption covers the lower part of the picture. In the same sunny forest, the axe slips from the hands of the same young woodman as in the reference image, exactly: a tall, slim grown man with long limbs and a long thin face, tousled brown hair, a gentle closed smile; a crooked pointed wide-brimmed slate-blue hat with a brown leather band, a patched slate-blue buttoned jacket with the cuffs rolled, a brown belt, patched slate-blue trousers, scuffed brown boots, and spins away through the air; he leans back, startled, whole and unhurt. In one corner, a tinsmith's shelf holds a shining tin arm and a tin leg.
```

### [ART-262] 铁皮人故事第 5 张（N3_Story_5）
- 状态：**最终 v3**（2026-11-05，美术流水线，上一版本地缩放下移）：16:9 下头顶和帽尖不被裁，脚在分隔线以上。第三章接入。
- 状态：**通过 v2**：`concept/ART-262_ch3_story_5_v2.png`（2026-11-05，美术流水线）。
- 状态：已下单（2026-11-05，美术流水线，N-94）。
- 字幕 ch3_story_5：最后我全身都成了锡，可是没有了心，我也就不再爱那位姑娘了。
- 输入：`concept/ART-230_ch3_story_1_v1.png`。
- 输出：`concept/ART-262_ch3_story_5_v1.png`，1536×1024。通过后告诉第三章，接入 `Art/Narration/N3_Story_5.png`。

```text
Redraw in exactly the style of the reference image concept/ART-230_ch3_story_1_v1.png: the same rich painterly storybook rendering, warm golden light and detail, the same dark vignette fading into the corners. One of a six-page storybook from L. Frank Baum's 1900 book, not the 1939 film. 1536x1024, no text, no speech bubbles, no borders, no blood, no severed limbs. Layout: faces above y 550, feet above y 670, only ground or floor below y 690, because the caption covers the lower part of the picture. A tinsmith's workshop: a Munchkin tinsmith in a leather apron and spectacles fits a tin chest onto the same man as in the reference image. He is now almost all of shining tin but keeps that man's tall, slim grown proportions and his long thin face and crooked pointed hat, now in tin; not a child, no round head. His open chest is empty. Through the window, the Munchkin young woman from ART-259 walks away into the distance.
```

### [ART-263] 铁皮人故事第 6 张（N3_Story_6）
- 状态：**最终 v4**（2026-11-05，美术流水线，上一版本地缩放下移）：16:9 下头顶和帽尖不被裁，脚在分隔线以上。第三章接入。
- 状态：**通过 v3**（2026-11-05，美术流水线）：`concept/ART-263_ch3_story_6_v3.png`，脚约 y 670，站进积水里，脸照游戏。已通知第三章。
- 状态：v2 退回 v3：脚没落地，脸要照游戏（2026-11-05，美术流水线）。
- 状态：已下单（2026-11-05，美术流水线，N-94）。
- 字幕 ch3_story_6：有一天我忘了带油壶，一场大雨把我锈在了这里。我在林子里一站就是一年，直到你们来了。
- 输入：`concept/ART-230_ch3_story_1_v1.png`，`concept/ref/ART-241/close_TinWoodman.png`。
- 输出：`concept/ART-263_ch3_story_6_v1.png`，1536×1024。通过后告诉第三章，接入 `Art/Narration/N3_Story_6.png`。

```text
Redraw in exactly the style of the reference image concept/ART-230_ch3_story_1_v1.png: the same rich painterly storybook rendering, warm golden light and detail, the same dark vignette fading into the corners. One of a six-page storybook from L. Frank Baum's 1900 book, not the 1939 film. 1536x1024, no text, no speech bubbles, no borders, no blood, no severed limbs. Layout: faces above y 550, feet above y 670, only ground or floor below y 690, because the caption covers the lower part of the picture. Heavy rain in the same forest, cooler and greyer but in the same painting style: the Tin Woodman, all of tin, stands rusted stiff with his axe raised, rain running down him, fallen leaves at his feet, the same log cottage behind him. His body follows the second reference, concept/ref/ART-241/close_TinWoodman.png, exactly. Quiet and lonely, not frightening.
```

### N-119 觐见室三张重出（2026-11-05，用户：极其糊）
- 原因：旧图来自 ART-183 的 1672×940 单格，夫人离镜头很远；`N6_Lady2`、`N6_Beast2`、`N6_Fire2` 是放大后的裁切，已不再使用（第五章）。这次按进门的人视角拍，不靠放大。
- 截图由第五章拍。截图里的化身是方块占位，图里按原著画，房间照截图。没有眼镜（N-109 已取消）。

### [ART-264] 觐见室：lady（N6_Lady1）
- 状态：**通过 v3**（v2 本地降饱和 67→54，截图 42）：`concept/ART-264_ch6_lady_v3.png`（2026-11-05，美术流水线），已通知第五章。
- 状态：v1 清晰，加翅膀出 v2（2026-11-05，美术流水线），要求详见 CHANNEL.md。
- 状态：已下单（2026-11-05，美术流水线，N-119）。
- 输入：`concept/ref/ART-264/ART-264_ref_game.png`。
- 输出：`concept/ART-264_ch6_lady_v1.png`，1536×1024。通过后告诉第五章，接入 `Art/Narration/N6_Lady1.png`。

```text
Paint over the reference screenshot of the game's throne room: keep this room exactly, the same camera, throne, emerald windows, walls and floor, the same colours and light, finished as a clean, sharp high-resolution illustration in the same rendering as the game. We stand just inside, about 3 m from the throne, at eye height, as the visitor sees it. L. Frank Baum's 1900 book, not the 1939 film: no curtain, no control booth, no spectacles on anyone. 1536x1024, no text. Layout: anything with a face above y 550, feet above y 670, only floor below y 690, because the caption covers the lower part. A most lovely lady sits on the throne and fills it, seen close, her face sharp and clear: a gown of green silk gauze, delicate gauzy wings on her shoulders, a crown of green jewels on her flowing hair. Calm and a little cold, smiling kindly. A grown woman in a modest gown, not a fantasy pin-up. The block figure in the screenshot is only a placeholder for where she sits.
```

### [ART-265] 觐见室：beast（N6_Beast1）
- 状态：**通过 v4**（v2 本地上移 150 像素，脚约 y 690；饱和 63→52，截图 43）：`concept/ART-265_ch6_beast_v4.png`（2026-11-05，美术流水线），已通知第五章。
- 状态：v1 清晰，野兽缩小出 v2（2026-11-05，美术流水线），要求详见 CHANNEL.md。
- 状态：已下单（2026-11-05，美术流水线，N-119）。
- 输入：`concept/ref/ART-265/ART-265_ref_game.png`。
- 输出：`concept/ART-265_ch6_beast_v1.png`，1536×1024。通过后告诉第五章，接入 `Art/Narration/N6_Beast1.png`。

```text
Paint over the reference screenshot of the game's throne room: keep this room exactly, the same camera, throne, emerald windows, walls and floor, the same colours and light, finished as a clean, sharp high-resolution illustration in the same rendering as the game. We stand just inside, about 3 m from the throne, at eye height, as the visitor sees it. L. Frank Baum's 1900 book, not the 1939 film: no curtain, no control booth, no spectacles on anyone. 1536x1024, no text. Layout: anything with a face above y 550, feet above y 670, only floor below y 690, because the caption covers the lower part. A terrible beast stands before the throne, as big as an elephant, its head nearly reaching the roof: a head like a rhinoceros with five eyes in its face, five long arms growing out of its body, five long slim legs, thick woolly hair all over. Frightening but no blood or gore. Keep the throne visible behind it. All five arms and five legs must be countable.
```

### [ART-266] 觐见室：fire（N6_Fire1）
- 状态：**通过 v3**（v2 本地降饱和 86→67，截图 53，火要留色）：`concept/ART-266_ch6_fire_v3.png`（2026-11-05，美术流水线），已通知第五章。
- 状态：v1 房间跑了，照 ART-264 的房间重画 v2（2026-11-05，美术流水线），要求详见 CHANNEL.md。
- 状态：已下单（2026-11-05，美术流水线，N-119）。
- 输入：`concept/ref/ART-266/ART-266_ref_game.png`。
- 输出：`concept/ART-266_ch6_fire_v1.png`，1536×1024。通过后告诉第五章，接入 `Art/Narration/N6_Fire1.png`。

```text
Paint over the reference screenshot of the game's throne room: keep this room exactly, the same camera, throne, emerald windows, walls and floor, the same colours and light, finished as a clean, sharp high-resolution illustration in the same rendering as the game. We stand just inside, about 3 m from the throne, at eye height, as the visitor sees it. L. Frank Baum's 1900 book, not the 1939 film: no curtain, no control booth, no spectacles on anyone. 1536x1024, no text. Layout: anything with a face above y 550, feet above y 670, only floor below y 690, because the caption covers the lower part. The throne is empty. Above it hangs a great ball of fire, so fierce and bright it is nearly white at the heart, with orange light thrown over the emerald walls and the floor, and the air shimmering in its heat.
```

### 第七章五种角色（2026-11-05，总指挥下单；先出 GPT 图，审过再上 Tripo，额度要分着用）
- 依据 `docs/chapters/ch7_outline.md`，1900 原著。女巫矮小、独眼、拿伞，不是绿皮肤，没有尖帽和扫帚。

### [ART-267] wicked_witch 西方的坏女巫（给 Tripo）
- 状态：**Tripo 完成**（2026-11-06，美术流水线）：智能网格 → 贴图 → Mixamo 绑骨，`SourceArt/tripo/ch7_wicked_witch/`；figure_build `WickedWitch` 1.3 m 带裙链，一只眼本地涂成失明。进 `Characters/WickedWitch/SK_WickedWitch`。
- 状态：**通过 v3**（2026-11-06，美术流水线）：`concept/ART-267_ch7_wicked_witch_tpose_v3.png`，和 v2 一样，只去掉了腰上的伞；五个视图本地拆好（`_v3_front/left/back/right/threequarter`）。上 Tripo 用 v3。
- 状态：要 v3，只去掉腰上的伞（2026-11-05，总指挥定）：Tripo 会把伞烘进身体，而她手里还要拿建模做的 `SM_WitchUmbrella`，就成两把。本地抠不干净（黑伞压在深棕裙子上，补出来的纹理会进贴图），交 GPT。输出 `concept/ART-267_ch7_wicked_witch_tpose_v3.png`。v3 通过前女巫不上 Tripo。
- 状态：**审核通过 v2**（2026-11-05，美术流水线）：`concept/ART-267_ch7_wicked_witch_tpose_v2.png`，五个视图由我本地拆好。用户更正（总指挥转达）：两只眼在正常位置，一只失明，额头独眼作废，v1 不用。还没上 Tripo。
- 状态：**审核通过 v1**（2026-11-05，美术流水线）：五个视图由我本地拆好。还没上 Tripo，未花额度。女巫额头正中一只眼，普通肤色，没有尖帽和扫帚，伞挂腰上。长裙：要走路就得进 `figure_build` 加裙链，不能只靠 Tripo 的整块裙子。
- 约 1.3 m，比多萝西矮。矮小的老太太，只有一只眼，拿伞。不是绿皮肤，没有尖帽，没有扫帚。
- 参考：`concept/ART-247_ec_lemonade_seller_tpose_v1.png`、`concept/ART-251_ec_carter_tpose_v1.png` 看画风和做法。
- 输出：`concept/ART-267_ch7_wicked_witch_tpose_v1.png` + 五个拆分（front、left、back、right、threequarter）。

```text
Character turnaround sheet for a 3D game model: front, left side, back and right side views plus a three-quarter view, standard T-pose (arms straight out horizontally, palms down, fingers open and separate, feet shoulder-width apart), identical in every view, orthographic. The Wicked Witch of the West: a very short, thin, cross old woman about 1.3 m tall, shorter than a twelve-year-old girl. Pale, wrinkled ordinary human skin, absolutely not green. She has only one eye, set in the middle of her forehead, large and sharp as a telescope. Thin grey hair in a tight knot, no hat of any kind, no pointed hat, no broom, no cape. A plain dark brown and black dress with a yellow shawl, the colour of the Winkie country. A closed black umbrella hangs from her belt on a strap at her left hip, close to the body, because her hands must stay empty for the model. The back view shows the back of the head clearly, no face at the back. Same painting style and level of detail as the ART-247 and ART-251 sheets. L. Frank Baum's 1900 book, not the 1939 film. Plain light gray background, even soft studio light, no cast shadows, no text, nothing else in frame; clean readable shapes suitable for 3D modelling. {STYLE}
```

### [ART-268] winged_monkey 飞猴（给 Tripo）
- 状态：**审核通过 v1**（2026-11-05，美术流水线）：五个视图由我本地拆好。还没上 Tripo，未花额度。翅膀和手臂分得开。手指并得较紧，看白模时要查。
- 约 1.2 m，背上一对大翅膀。不要电影里的青蓝色猴兵和小制服。
- 参考：`concept/ART-247_ec_lemonade_seller_tpose_v1.png`、`concept/ART-251_ec_carter_tpose_v1.png` 看画风和做法。
- 输出：`concept/ART-268_ch7_winged_monkey_tpose_v1.png` + 五个拆分（front、left、back、right、threequarter）。

```text
Character turnaround sheet for a 3D game model: front, left side, back and right side views plus a three-quarter view, standard T-pose (arms straight out horizontally, palms down, fingers open and separate, feet shoulder-width apart), identical in every view, orthographic. A Winged Monkey: a wiry, wild monkey about 1.2 m tall standing upright, long arms, short legs, a long tail curling down behind one leg, brown fur with a paler face, two large feathered wings folded half open on its back, clearly separate from the arms. No clothes, no uniform, no hat, no blue skin. Mischievous, not monstrous. The back view shows the back of the head clearly, no face at the back. Same painting style and level of detail as the ART-247 and ART-251 sheets. L. Frank Baum's 1900 book, not the 1939 film. Plain light gray background, even soft studio light, no cast shadows, no text, nothing else in frame; clean readable shapes suitable for 3D modelling. {STYLE}
```

### [ART-269] monkey_king 猴王（给 Tripo）
- 状态：**不上 Tripo**（2026-11-05，总指挥）：猴王和飞猴共用 ART-268 的模型，放大，加身份的小件由建模做；这张图留作建模的参考。
- 状态：**审核通过 v1**（2026-11-05，美术流水线）：五个视图由我本地拆好。还没上 Tripo，未花额度。比飞猴大，白颈毛，金链一个坠子。手指同上。
- 约 1.5 m，比飞猴大，年老，有威严。
- 参考：`concept/ART-247_ec_lemonade_seller_tpose_v1.png`、`concept/ART-251_ec_carter_tpose_v1.png` 看画风和做法。
- 输出：`concept/ART-269_ch7_monkey_king_tpose_v1.png` + 五个拆分（front、left、back、right、threequarter）。

```text
Character turnaround sheet for a 3D game model: front, left side, back and right side views plus a three-quarter view, standard T-pose (arms straight out horizontally, palms down, fingers open and separate, feet shoulder-width apart), identical in every view, orthographic. The King of the Winged Monkeys: larger and older than the others, about 1.5 m tall standing upright, broad shoulders, long arms, a long tail, greying brown fur with a white ruff round his wise, tired face, two large feathered wings half open on his back, clearly separate from the arms. A simple gold chain with one pendant is all he wears. Dignified, not monstrous. The back view shows the back of the head clearly, no face at the back. Same painting style and level of detail as the ART-247 and ART-251 sheets. L. Frank Baum's 1900 book, not the 1939 film. Plain light gray background, even soft studio light, no cast shadows, no text, nothing else in frame; clean readable shapes suitable for 3D modelling. {STYLE}
```

### [ART-270] winkie 温基人（给 Tripo）
- 状态：**审核通过 v1**（2026-11-05，美术流水线）：五个视图由我本地拆好。还没上 Tripo，未花额度。黄衣打补丁，手空，不像士兵。
- 约 1.65 m，黄衣服。原著里是被女巫奴役的老百姓，和善胆小。
- 参考：`concept/ART-247_ec_lemonade_seller_tpose_v1.png`、`concept/ART-251_ec_carter_tpose_v1.png` 看画风和做法。
- 输出：`concept/ART-270_ch7_winkie_tpose_v1.png` + 五个拆分（front、left、back、right、threequarter）。

```text
Character turnaround sheet for a 3D game model: front, left side, back and right side views plus a three-quarter view, standard T-pose (arms straight out horizontally, palms down, fingers open and separate, feet shoulder-width apart), identical in every view, orthographic. A Winkie, one of the gentle, frightened people of the yellow Country of the West, about 1.65 m tall, thin from hard work: a plain yellow tunic and yellow trousers, worn and patched, a soft yellow cap, simple brown shoes, ordinary human skin with a warm sunlit tone, a kind worried face. Nothing in his hands. Not a soldier, no armour, no fur hat. The back view shows the back of the head clearly, no face at the back. Same painting style and level of detail as the ART-247 and ART-251 sheets. L. Frank Baum's 1900 book, not the 1939 film. Plain light gray background, even soft studio light, no cast shadows, no text, nothing else in frame; clean readable shapes suitable for 3D modelling. {STYLE}
```

### [ART-271] wolf 狼（给 Tripo）
- 状态：**审核通过 v1**（2026-11-05，美术流水线）：五个视图由我本地拆好。还没上 Tripo，未花额度。四腿分开，闭嘴。四足，不走 Mixamo，绑骨另议（参照托托和野兽的做法）。
- 女巫派来的大狼，四脚站立。不见血。
- 参考：`concept/ART-247_ec_lemonade_seller_tpose_v1.png`、`concept/ART-251_ec_carter_tpose_v1.png` 看画风和做法。
- 输出：`concept/ART-271_ch7_wolf_tpose_v1.png` + 五个拆分（front、left、back、right、threequarter）。

```text
Creature turnaround sheet for a 3D game model: front, left side, back and right side views plus a three-quarter view, standing square on all four legs in a neutral pose, legs apart and clearly separate, head level, mouth closed, tail hanging straight down and away from the hind legs, identical in every view, orthographic. A great lean wolf of the West, fierce and long-legged, about 0.9 m at the shoulder, thick grey-brown fur darker on the back, yellow eyes. No blood, no saddle. The back view shows the back of the head clearly, no face at the back. Same painting style and level of detail as the ART-247 and ART-251 sheets. L. Frank Baum's 1900 book, not the 1939 film. Plain light gray background, even soft studio light, no cast shadows, no text, nothing else in frame; clean readable shapes suitable for 3D modelling. {STYLE}
```

### 其余三人见奥兹：三张全景（2026-11-05，N-146，总指挥下单）
- 用户：每位一张全景，伙伴站正中，宝座上是奥兹的不同形态，一次一格，像铁皮人身世那样。输入是第五章拍的新觐见室截图。文字压在下部的版式照旧。

### [ART-272] 觐见室全景：稻草人 + 美丽的夫人（N6_Lady1）
- 状态：**通过 v2**（v1 本地上移 150 像素，脚约 y 680；饱和 54→37，照截图）：`concept/ART-272_ch6_lady_pano_v2.png`（2026-11-05，美术流水线），已通知第五章。
- 状态：已下单（2026-11-05，美术流水线，N-146）。
- 输入：`concept/ref/ART-272/ART-272_ref_game.png`（新觐见室，伙伴站在宝座前）。奥兹这个形态参考 `concept/ART-264_ch6_lady_v3.png`，房间以截图为准。
- 输出：`concept/ART-272_ch6_lady_pano_v1.png`，1536×1024。通过后告诉第五章，接入 `Art/Narration/N6_Lady1.png`。

```text
Paint over the reference screenshot of the game's throne room: keep this room exactly, the same camera, the whole room from the far side as a wide panorama, the same throne, emerald windows, patterned dome, folding screen on the right, star on the floor, the same colours and light, finished as a clean, sharp high-resolution illustration in the same rendering as the game, no more saturated than the screenshot. L. Frank Baum's 1900 book, not the 1939 film: no curtain, no control booth, no spectacles on anyone. 1536x1024, no text. Layout: anything with a face above y 550, feet above y 670, only floor below y 690, because the caption covers the lower part; nothing important above y 90. One figure and one form of Oz only, nobody else in the room. In the exact centre of the picture, right in front of the throne steps and seen from behind and a little to the side, stands the Scarecrow, as in the screenshot, drawn larger than in it so he reads clearly at a glance, about a quarter of the picture's height: a stuffed figure in old blue Munchkin clothes and a pointed blue hat, straw at his cuffs, standing a little stiffly, looking up. On the throne above him sits Oz in the form of a most lovely lady: a gown of green silk gauze, delicate gauzy wings on her shoulders, a crown of green jewels on her flowing hair, as in concept/ART-264_ch6_lady_v3.png, her face clear even at this size.
```

### [ART-273] 觐见室全景：铁皮人 + 五眼五臂的野兽（N6_Beast1）
- 状态：**通过 v2**（v1 本地上移 105 像素，脚约 y 700，头顶刚好在 16:9 的 y 80 内；饱和 46→37）：`concept/ART-273_ch6_beast_pano_v2.png`（2026-11-05，美术流水线），已通知第五章。
- 状态：已下单（2026-11-05，美术流水线，N-146）。
- 输入：`concept/ref/ART-273/ART-273_ref_game.png`（新觐见室，伙伴站在宝座前）。奥兹这个形态参考 `concept/ART-265_ch6_beast_v4.png`，房间以截图为准。
- 输出：`concept/ART-273_ch6_beast_pano_v1.png`，1536×1024。通过后告诉第五章，接入 `Art/Narration/N6_Beast1.png`。

```text
Paint over the reference screenshot of the game's throne room: keep this room exactly, the same camera, the whole room from the far side as a wide panorama, the same throne, emerald windows, patterned dome, folding screen on the right, star on the floor, the same colours and light, finished as a clean, sharp high-resolution illustration in the same rendering as the game, no more saturated than the screenshot. L. Frank Baum's 1900 book, not the 1939 film: no curtain, no control booth, no spectacles on anyone. 1536x1024, no text. Layout: anything with a face above y 550, feet above y 670, only floor below y 690, because the caption covers the lower part; nothing important above y 90. One figure and one form of Oz only, nobody else in the room. In the exact centre of the picture, right in front of the throne steps and seen from behind and a little to the side, stands the Tin Woodman, as in the screenshot, drawn larger than in it so he reads clearly at a glance, about a quarter of the picture's height: a man of bright tin, a funnel on his head, his axe at his side, standing straight, looking up. On and over the throne sits Oz in the form of a terrible beast, as in concept/ART-265_ch6_beast_v4.png: as big as an elephant, a head like a rhinoceros with five eyes in its face, five long arms growing out of its body, five long slim legs, thick woolly hair all over, filling the throne and rising far above the Woodman. Frightening but no blood or gore.
```

### [ART-274] 觐见室全景：狮子 + 火球（N6_Fire1）
- 状态：**通过 v2**（v1 本地上移 120 像素，爪约 y 676，火尾的细丝在 16:9 下会被裁掉一点；饱和 74→63，火要留色）：`concept/ART-274_ch6_fire_pano_v2.png`（2026-11-05，美术流水线），已通知第五章。
- 状态：已下单（2026-11-05，美术流水线，N-146）。
- 输入：`concept/ref/ART-274/ART-274_ref_game.png`（新觐见室，伙伴站在宝座前）。奥兹这个形态参考 `concept/ART-266_ch6_fire_v3.png`，房间以截图为准。
- 输出：`concept/ART-274_ch6_fire_pano_v1.png`，1536×1024。通过后告诉第五章，接入 `Art/Narration/N6_Fire1.png`。

```text
Paint over the reference screenshot of the game's throne room: keep this room exactly, the same camera, the whole room from the far side as a wide panorama, the same throne, emerald windows, patterned dome, folding screen on the right, star on the floor, the same colours and light, finished as a clean, sharp high-resolution illustration in the same rendering as the game, no more saturated than the screenshot. L. Frank Baum's 1900 book, not the 1939 film: no curtain, no control booth, no spectacles on anyone. 1536x1024, no text. Layout: anything with a face above y 550, feet above y 670, only floor below y 690, because the caption covers the lower part; nothing important above y 90. One figure and one form of Oz only, nobody else in the room. In the exact centre of the picture, right in front of the throne steps and seen from behind and a little to the side, stands the Cowardly Lion, as in the screenshot, drawn larger than in it so he reads clearly at a glance, about a quarter of the picture's height, shrinking back a little with his tail low, seen from behind and a little to the side. In front of the empty throne, above the steps, hangs Oz in the form of a great ball of fire, as in concept/ART-266_ch6_fire_v3.png: so fierce and bright it is nearly white at the heart, orange light thrown over the Lion's back, the emerald walls and the floor, the air shimmering in its heat.
```

### [ART-275] 奥兹的头四视图（N-114，给 Tripo）
- 状态：**完成**（2026-11-05 审核通过 v2；Tripo 已生成 `tripo/oz_head/oz_head_tripo_p2_v1.fbx`，建模切了眼球和下颌，已在游戏里。2026-11-06 美术流水线补记状态）。
- 状态：v1 形对，但太像塑料模型，出 v2（2026-11-05，美术流水线），要求详见 CHANNEL.md。
- 状态：已下单（2026-11-05，美术流水线，总指挥转用户「转 Tripo」）。
- 用途：Tripo 生成并贴图，不绑骨；出模后建模切开眼球和下颌。放在宝座上，4 m，前倾 6°。依据 `docs/reviews/ozhead-n114/README.md`。
- 输入：`concept/ref/ART-275/`：建模试做的 `after_close_face`、`after_stand`、`after_side`，和现在游戏里的 `before_stand`（反面例子：圆、咧嘴、滑稽）。
- 输出：`concept/ART-275_ch6_oz_head_v1.png` + 五个拆分（front、left、back、right、threequarter）。

```text
Head turnaround sheet for a 3D game model, starting from the reference screenshots of a test sculpt in our game: keep its idea, redraw it finer. Front, left side, back and right side views plus a three-quarter view, identical in every view, orthographic, the head level and looking straight ahead, mouth closed. The great Head of Oz from L. Frank Baum's 1900 book, not the 1939 film and not any other film: an enormous bald head with no body, no neck beyond a short stump cut off flat underneath so it can sit on a throne seat, no arms, no hair, no beard, no flames, no smoke. It is a made thing, a mask of many layers of stiff paper with a carefully painted face, solemn and detached, awe-inspiring and never comic. The face is built from long flat planes and hard edges, not round flesh: a straight Greek nose, a heavy brow pressing over deep eye sockets, a square jaw, a closed unsmiling mouth with the corners slightly down. Heavy eyelids: the eye openings are narrower than feels natural when seen level, because it will be seen from far below. No wrinkles, no grin, no round nose, not a person's portrait, no resemblance to any actor. Colour: deep dark emerald green over the whole face, with thin lines of old, dull gold following the seams between the panels; the forehead carries the Emerald City's pointed arch in old gold; the lines over the skull run like the ribs of a dome; a seam and a small hinge on each side of the jaw, so it is plain the jaw can move; the eyes are clearly separate rounded eyeballs set in their sockets with dull gold irises. Even soft studio light, no cast shadows, plain light gray background, no text, nothing else in frame; clean readable shapes suitable for 3D modelling. The back view shows the smooth back of the skull with its rib lines and no second face. {STYLE}
```

### 翡翠城地图图（2026-11-05，N-155，总指挥下单）

### [ART-276] 地图第 6 站：新版翡翠城（替换 ART-086）
- 状态：**通过 v1**（2026-11-06，美术流水线）：新城，没有眼镜，构图和其他站一致。接进 `Art/UI/UI_MapStop_6.png`。
- 状态：已下单（2026-11-05，美术流水线，N-155）。
- 输入：`concept/ref/ART-276/ART-276_ref_city_a.png`、`concept/ref/ART-276/ART-276_ref_city_d.png`、`concept/ref/ART-276/ART-276_ref_ART-086_node_emerald_city_v1.png`。前两张是新城的游戏截图，城的样子以它为准；ART-086 只看构图和画风。
- 输出：`concept/ART-276_node_emerald_city_v1.png`，1254×1254。通过后我接进 `Art/UI/UI_MapStop_6.png`（`MenuUi.cs` 第 206 行的来源），字仍用现有字图，不在图里画字。

```text
Map stop illustration, 1254x1254, exactly the composition and painted storybook style of the reference concept/ART-086_node_emerald_city_v1.png, which stands beside seven other round pictures on the journey map: a soft round vignette fading to pale cream at the edges, warm sunlit sky with soft clouds, a yellow brick road running up the middle of the foreground to the city gate, a few dark green trees either side. Replace the old city with the new Emerald City exactly as in the game screenshots: the green marble wall with cream and gold towers with emerald spires, the arched green gate with its round window in the middle, behind it the great ribbed emerald dome and the tall thin emerald spire. Do not draw spectacles or glasses anywhere, they have been removed from the game. No text, no letters. L. Frank Baum's 1900 book, not the 1939 film. {STYLE}
```

### 第七章的图（2026-11-05，总指挥下单，`docs/chapters/ch7_assets.md`）
- 这批不含城堡：城堡外观、厨房、场景总览、`ch7_page_eye`（好眼远望）要等第七章灰盒能拍到城堡再下。女巫是两只眼，一只失明。

### [ART-277] 第七章旁白：绿胡子士兵指路（N7_Soldier）
- 状态：**通过 v3**（托托圆耳、银鞋都对；v2 本地上移 25 像素，2026-11-06，美术流水线）：`concept/ART-277_ch7_soldier_v3.png`。告诉第七章接入。
- 状态：v1 版式和托托要改，出 v2（2026-11-06，美术流水线），要求详见 CHANNEL.md。
- 状态：已下单（2026-11-05，美术流水线）。
- 字幕：`ch7_page_soldier`。
- 输入：`concept/ref/ART-277/ART-277_ref_soldier_street.png`、`concept/ref/ART-277/ART-277_ref_ch7_start.png`。
- 输出：`concept/ART-277_ch7_soldier_v1.png`，1536×1024。通过后告诉第七章，接入 `Art/Narration/N7_Soldier.png`。

```text
Start from the reference screenshot of the game: keep its characters' look and its colours and light, finished as a clean, sharp high-resolution illustration in the same rendering as the game, no more saturated than the screenshot. L. Frank Baum's 1900 book, not the 1939 film: Dorothy has short curly hair, a blue and white gingham dress, silver shoes and a pink sunbonnet; no ruby slippers, no spectacles on anyone. 1536x1024, no text, no borders. Layout: faces above y 550, feet above y 670, only ground below y 690, because the caption covers the lower part; head tops and hats below y 90. The soldier with the green whiskers, exactly as in the first screenshot, stands at the left before the palace door, his arm pointing out towards the West. Dorothy and Toto stand before him seen from behind and a little to the side, looking where he points; the Scarecrow, the Tin Woodman and the Lion a step behind her, as in the second screenshot. Keep this place exactly: the green marble and gold palace front and its floor.
```

### [ART-278] 第七章旁白：走了很久（N7_Walked）
- 状态：**通过 v2**（v1 本地上移 130 像素，2026-11-06，美术流水线）：`concept/ART-278_ch7_walked_v2.png`。
- 状态：已下单（2026-11-05，美术流水线）。
- 字幕：`ch7_page_walked`。
- 输入：`concept/ref/ART-278/ART-278_ref_ch7_start.png`。
- 输出：`concept/ART-278_ch7_walked_v1.png`，1536×1024。通过后告诉第七章，接入 `Art/Narration/N7_Walked.png`。

```text
Start from the reference screenshot of the game: keep its characters' look and its colours and light, finished as a clean, sharp high-resolution illustration in the same rendering as the game, no more saturated than the screenshot. L. Frank Baum's 1900 book, not the 1939 film: Dorothy has short curly hair, a blue and white gingham dress, silver shoes and a pink sunbonnet; no ruby slippers, no spectacles on anyone. 1536x1024, no text, no borders. Layout: faces above y 550, feet above y 670, only ground below y 690, because the caption covers the lower part; head tops and hats below y 90. The Winkie country: rough, empty, sandy ground under a low western sun, no farms, no houses, not one tree, as in the screenshot, with stones and thin dry grass added so it reads as land and not a flat colour. Dorothy, Toto, the Scarecrow, the Tin Woodman and the Lion walk away from us, small and tired, towards the setting sun, with long shadows. No road of any kind.
```

### [ART-279] 第七章旁白：温基铁匠修铁皮人（N7_Smith）
- 状态：**通过 v3**（托托对，门外只有黄墙；v2 本地上移 15 像素，2026-11-06，美术流水线）：`concept/ART-279_ch7_smith_v3.png`。告诉第七章接入。
- 状态：v1 托托、门外和版式要改，出 v2（2026-11-06，美术流水线），要求详见 CHANNEL.md。
- 状态：已下单（2026-11-05，美术流水线）。
- 字幕：`ch7_page_smith（文字待第七章定）`。
- 输入：`concept/ref/ART-279/ART-279_ref_ch7_start.png`、`concept/ref/ART-279/ART-279_ref_ART-270_ch7_winkie_tpose_v1.png`。
- 输出：`concept/ART-279_ch7_smith_v1.png`，1536×1024。通过后告诉第七章，接入 `Art/Narration/N7_Smith.png`。

```text
Start from the reference screenshot of the game: keep its characters' look and its colours and light, finished as a clean, sharp high-resolution illustration in the same rendering as the game, no more saturated than the screenshot. L. Frank Baum's 1900 book, not the 1939 film: Dorothy has short curly hair, a blue and white gingham dress, silver shoes and a pink sunbonnet; no ruby slippers, no spectacles on anyone. 1536x1024, no text, no borders. Layout: faces above y 550, feet above y 670, only ground below y 690, because the caption covers the lower part; head tops and hats below y 90. Inside a simple workshop in the yellow Winkie country, warm afternoon light through an open door: three Winkie tinsmiths as in the reference sheet, in yellow clothes and yellow caps, kindly and careful, with small hammers and tongs, hammering the dents out of the Tin Woodman, who sits on a low bench, bent and dented but whole, seen from the side with his funnel hat on. Dorothy stands near with Toto, watching. His axe leans on the wall. No fire or sparks that hide his face.
```

### [ART-280] 第七章旁白：迷路（N7_Lost）
- 状态：**通过 v3**（毛茛和雏菊的田野，没有灰盒方块；v2 本地上移 90 像素，2026-11-06，美术流水线）：`concept/ART-280_ch7_lost_v3.png`。告诉第七章接入。
- 状态：v1 地平线有灰盒方块，出 v2（2026-11-06，美术流水线），要求详见 CHANNEL.md。
- 状态：已下单（2026-11-05，美术流水线）。
- 字幕：`ch7_page_lost（文字待第七章定）`。
- 输入：`concept/ref/ART-280/ART-280_ref_ch7_start.png`。
- 输出：`concept/ART-280_ch7_lost_v1.png`，1536×1024。通过后告诉第七章，接入 `Art/Narration/N7_Lost.png`。

```text
Start from the reference screenshot of the game: keep its characters' look and its colours and light, finished as a clean, sharp high-resolution illustration in the same rendering as the game, no more saturated than the screenshot. L. Frank Baum's 1900 book, not the 1939 film: Dorothy has short curly hair, a blue and white gingham dress, silver shoes and a pink sunbonnet; no ruby slippers, no spectacles on anyone. 1536x1024, no text, no borders. Layout: faces above y 550, feet above y 670, only ground below y 690, because the caption covers the lower part; head tops and hats below y 90. The great empty fields of the Winkie country under a pale sky, the same land in every direction, no road and no landmark. Dorothy, wearing a golden cap, sits on a stone with Toto at her feet, tired and at a loss; the Scarecrow, the Tin Woodman and the Lion stand round her looking different ways. Not frightened, only lost.
```

### [ART-281] 猴王讲来历 1：森林里自由的飞猴（N7_Monkey_1）
- 状态：**通过 v1**（2026-11-06，美术流水线）。
- 状态：已下单（2026-11-05，美术流水线）。
- 字幕：`ch7_page_monkey_1（文字待第七章定）`。
- 输入：`concept/ref/ART-281/ART-281_ref_ART-230_ch3_story_1_v1.png`。
- 输出：`concept/ART-281_ch7_monkey_1_v1.png`，1536×1024。通过后告诉第七章，接入 `Art/Narration/N7_Monkey_1.png`。

```text
Redraw in exactly the style of the reference image concept/ART-230_ch3_story_1_v1.png: the same rich painterly storybook rendering, warm golden light and detail, the same dark vignette fading into the corners. One of a four-page storybook, the Monkey King telling how the Winged Monkeys came to obey the Golden Cap, long before Dorothy, from L. Frank Baum's 1900 book, not the 1939 film; the monkeys as in the reference sheets concept/ART-268_ch7_winged_monkey_tpose_v1.png and concept/ART-269_ch7_monkey_king_tpose_v1.png, with no clothes or uniforms. 1536x1024, no text, no speech bubbles, no borders, no blood. Layout: faces above y 550, feet above y 670, only ground, water or floor below y 690, because the caption covers the lower part; head tops below y 90. Long ago, in a great sunlit forest: a band of Winged Monkeys, free and merry, flying from tree to tree, eating nuts and fruit, one pulling another's tail. No humans.
```

### [ART-282] 猴王讲来历 2：盖耶蕾特公主和奎拉拉（N7_Monkey_2）
- 状态：**通过 v2**（v1 本地缩到 80%，脚约 y 670，2026-11-06，美术流水线）：`concept/ART-282_ch7_monkey_2_v2.png`。奎拉拉和盖耶蕾特的长相以这张为准。
- 状态：已下单（2026-11-05，美术流水线）。
- 字幕：`ch7_page_monkey_2（文字待第七章定）`。
- 输入：`concept/ref/ART-282/ART-282_ref_ART-230_ch3_story_1_v1.png`。
- 输出：`concept/ART-282_ch7_monkey_2_v1.png`，1536×1024。通过后告诉第七章，接入 `Art/Narration/N7_Monkey_2.png`。

```text
Redraw in exactly the style of the reference image concept/ART-230_ch3_story_1_v1.png: the same rich painterly storybook rendering, warm golden light and detail, the same dark vignette fading into the corners. One of a four-page storybook, the Monkey King telling how the Winged Monkeys came to obey the Golden Cap, long before Dorothy, from L. Frank Baum's 1900 book, not the 1939 film; the monkeys as in the reference sheets concept/ART-268_ch7_winged_monkey_tpose_v1.png and concept/ART-269_ch7_monkey_king_tpose_v1.png, with no clothes or uniforms. 1536x1024, no text, no speech bubbles, no borders, no blood. Layout: faces above y 550, feet above y 670, only ground, water or floor below y 690, because the caption covers the lower part; head tops below y 90. North of the forest, a splendid palace of great rubies at sunset. Before it stand the beautiful princess Gayelette, in a rich rose gown, and the handsome young man she loves, Quelala, in a suit of rose and purple silk embroidered with gold. A grown, gentle, modest pair, smiling. Far off, small in the sky, a few Winged Monkeys watch them.
```

### [ART-283] 猴王讲来历 3：丢进河里（N7_Monkey_3）
- 状态：**通过 v3**（奎拉拉和 ART-282 v2 是同一个人，惊讶不害怕；v2 本地缩到 85%，脚约 y 660，2026-11-06，美术流水线）：`concept/ART-283_ch7_monkey_3_v3.png`。告诉第七章接入。
- 状态：v1 奎拉拉和 ART-282 不是一个人，出 v2（2026-11-06，美术流水线），要求详见 CHANNEL.md。
- 状态：已下单（2026-11-05，美术流水线）。
- 字幕：`ch7_page_monkey_3（文字待第七章定）`。
- 输入：`concept/ref/ART-283/ART-283_ref_ART-230_ch3_story_1_v1.png`。
- 输出：`concept/ART-283_ch7_monkey_3_v1.png`，1536×1024。通过后告诉第七章，接入 `Art/Narration/N7_Monkey_3.png`。

```text
Redraw in exactly the style of the reference image concept/ART-230_ch3_story_1_v1.png: the same rich painterly storybook rendering, warm golden light and detail, the same dark vignette fading into the corners. One of a four-page storybook, the Monkey King telling how the Winged Monkeys came to obey the Golden Cap, long before Dorothy, from L. Frank Baum's 1900 book, not the 1939 film; the monkeys as in the reference sheets concept/ART-268_ch7_winged_monkey_tpose_v1.png and concept/ART-269_ch7_monkey_king_tpose_v1.png, with no clothes or uniforms. 1536x1024, no text, no speech bubbles, no borders, no blood. Layout: faces above y 550, feet above y 670, only ground, water or floor below y 690, because the caption covers the lower part; head tops below y 90. A prank: an old Winged Monkey, the king's grandfather, and his band hold the richly dressed Quelala by the arms, flying over a broad river, and laugh as they let him drop towards the water. He is not hurt, more surprised than afraid; the silk and gold show clearly. It is mischief, not cruelty.
```

### [ART-284] 猴王讲来历 4：金帽（N7_Monkey_4）
- 状态：**通过 v3**（奎拉拉和公主都照 ART-282 v2；v2 本地上移 60 像素，2026-11-06，美术流水线）：`concept/ART-284_ch7_monkey_4_v3.png`。告诉第七章接入。
- 状态：v1 奎拉拉画错了，出 v2（2026-11-06，美术流水线），要求详见 CHANNEL.md。
- 状态：已下单（2026-11-05，美术流水线）。
- 字幕：`ch7_page_monkey_4（文字待第七章定）`。
- 输入：`concept/ref/ART-284/ART-284_ref_ART-230_ch3_story_1_v1.png`。
- 输出：`concept/ART-284_ch7_monkey_4_v1.png`，1536×1024。通过后告诉第七章，接入 `Art/Narration/N7_Monkey_4.png`。

```text
Redraw in exactly the style of the reference image concept/ART-230_ch3_story_1_v1.png: the same rich painterly storybook rendering, warm golden light and detail, the same dark vignette fading into the corners. One of a four-page storybook, the Monkey King telling how the Winged Monkeys came to obey the Golden Cap, long before Dorothy, from L. Frank Baum's 1900 book, not the 1939 film; the monkeys as in the reference sheets concept/ART-268_ch7_winged_monkey_tpose_v1.png and concept/ART-269_ch7_monkey_king_tpose_v1.png, with no clothes or uniforms. 1536x1024, no text, no speech bubbles, no borders, no blood. Layout: faces above y 550, feet above y 670, only ground, water or floor below y 690, because the caption covers the lower part; head tops below y 90. The ruby palace hall. Gayelette, stern and sad, stands above the Winged Monkeys, who kneel with their wings folded and their heads bowed, the old king at the front with his hands bound. Quelala, dried and kind, holds out a golden cap set with diamonds and rubies, the promise that the Monkeys must obey three times whoever owns it.
```

### [ART-285] 决战的心形图标（满、空）
- 状态：**通过 v2**（v1 本地缩到 512，透明，2026-11-06，美术流水线）：`concept/ART-285_ui_heart_full_v2.png`、`concept/ART-285_ui_heart_empty_v2.png`。
- 状态：已下单（2026-11-05，美术流水线）。
- 用途：第七章决战的五颗心（`BattleHearts`），要在 1080p 画面上约 64 像素高还看得清。
- 输出：`concept/ART-285_ui_heart_full_v1.png`、`concept/ART-285_ui_heart_empty_v1.png`，512×512，透明背景。

```text
Two matching game UI icons on a transparent background, 512x512 each, the same outline and size, readable at 64 pixels: a full heart and an empty heart for a storybook game set in Oz, from L. Frank Baum's 1900 book. Full: a plump soft heart of warm ruby red, painted like an old storybook illustration, with a thin gold rim and a small soft highlight. Empty: exactly the same shape and gold rim, the inside a dark, translucent, dull grey-brown. Simple clear silhouette, no text, no face, no background, no glow beyond the outline.
```

### 第七章城堡的图（2026-11-06，总指挥下单，灰盒截图 `docs/reviews/ch7-whole-20261105/`）
- 建模等这几张开工。

### [ART-286] 第七章概念：城堡外观
- 状态：**通过 v1**（2026-11-06，美术流水线）：布局照灰盒 02，黄石黄顶，荒原只有短草和石头，没有树。1672×941，给建模用不改。
- 补充（2026-11-06，总指挥，优先于下面的提示词）：原著是 Yellow Castle（黄色城堡）：一座漂亮的、属于坏人的黄色宫殿，有“许多漂亮的房间”、“大大的黄色房间”，有院子和能上锁的门，不是黑塔，也不是又旧又破的堡垒。荒原崎岖多丘，只有短草和石头，没有树，也没有农田和房子，正午很晒。整章只有一棵高树，这几张都不画树。
- 状态：已下单（2026-11-06，美术流水线）。
- 给建模开工。布局照灰盒 02：四角方塔、长墙、正中一座门。
- 输入：`concept/ref/ART-286/ART-286_ref_02_castle_from_the_east.png`、`concept/ref/ART-286/ART-286_ref_08_rock_and_tree.png`、`concept/ref/ART-286/ART-286_ref_ART-087_node_west_witch_v1.png`。
- 输出：`concept/ART-286_ch7_castle_v1.png`，1536×1024。

```text
The grey boxes in the screenshot are a graybox of our game: keep its layout, proportions, camera and the positions of everything exactly, and turn the boxes into the real place. The look: the warm, detailed painted-3D rendering of our game, not photographic and not dark fantasy; colours close to the game, not over-saturated. From L. Frank Baum's 1900 book, not the 1939 film and not any other film: no green skin, no pointed hats, no brooms flying, no uniformed monkey guards, no skulls, no gore, no giant spikes. The Winkie country is yellow: the castle is old pale yellow-grey stone, worn and plain, with yellow in its roofs and banners, the same colour family as the map picture concept/ART-087_node_west_witch_v1.png. Built by frightened working people for a mean little old woman: heavy, patched and joyless rather than grand. 1536x1024, no text. The Wicked Witch's castle seen from the east across the bare Winkie wasteland, in low western light: exactly the graybox's two great square corner towers at the front, the long curtain wall between them, the single arched gate in the middle of the wall, the back towers just showing above it. Show clearly how the walls are built: courses of worn stone, buttresses, narrow windows, wooden gate with iron bands, simple battlements, small patched roofs on the towers. Sand, stones and dry grass round its foot, no road, no trees. No figures.
```

### [ART-287] 第七章概念：城堡厨房
- 状态：**通过 v1**（2026-11-06，美术流水线）：左门、橱柜、正对面的灶、右边大桌，扫帚、水桶、锅都有，和灰盒 05 一一对上。
- 补充（2026-11-06，总指挥，优先于下面的提示词）：原著是 Yellow Castle（黄色城堡）：一座漂亮的、属于坏人的黄色宫殿，有“许多漂亮的房间”、“大大的黄色房间”，有院子和能上锁的门，不是黑塔，也不是又旧又破的堡垒。荒原崎岖多丘，只有短草和石头，没有树，也没有农田和房子，正午很晒。整章只有一棵高树，这几张都不画树。
- 状态：已下单（2026-11-06，美术流水线）。
- 给建模开工。布局照灰盒 05：灶在正对面靠墙，大木桌在右，门在左。要有灶、锅、橱柜、扫帚、水桶。
- 输入：`concept/ref/ART-287/ART-287_ref_05_kitchen_inside.png`。
- 输出：`concept/ART-287_ch7_kitchen_v1.png`，1536×1024。

```text
The grey boxes in the screenshot are a graybox of our game: keep its layout, proportions, camera and the positions of everything exactly, and turn the boxes into the real place. The look: the warm, detailed painted-3D rendering of our game, not photographic and not dark fantasy; colours close to the game, not over-saturated. From L. Frank Baum's 1900 book, not the 1939 film and not any other film: no green skin, no pointed hats, no brooms flying, no uniformed monkey guards, no skulls, no gore, no giant spikes. The Winkie country is yellow: the castle is old pale yellow-grey stone, worn and plain, with yellow in its roofs and banners, the same colour family as the map picture concept/ART-087_node_west_witch_v1.png. Built by frightened working people for a mean little old woman: heavy, patched and joyless rather than grand. 1536x1024, no text. The castle kitchen where Dorothy is made to work, inside, the same camera and room as the screenshot: a big blackened stone hearth and stove against the far wall with a low fire and a heavy iron pot, its warm glow on the floor exactly where the graybox has it; the big rough wooden table at the right with a loaf of bread and pots on it; the heavy door at the left; a tall plain cupboard against a wall, a broom leaning in the corner, a wooden water bucket on the stone floor, low beamed ceiling, small high window. Quiet, dim, shabby and clean, the loneliest room in the game. No figures.
```

### [ART-288] 第七章场景总览（Sac 法）
- 状态：**通过 v1**（2026-11-06，美术流水线）：俯视布局照灰盒 03：四角塔、前后两座房子、门、笼子、井、柱子都在原位；院子、笼子、井三格局部也对。
- 补充（2026-11-06，总指挥，优先于下面的提示词）：原著是 Yellow Castle（黄色城堡）：一座漂亮的、属于坏人的黄色宫殿，有“许多漂亮的房间”、“大大的黄色房间”，有院子和能上锁的门，不是黑塔，也不是又旧又破的堡垒。荒原崎岖多丘，只有短草和石头，没有树，也没有农田和房子，正午很晒。整章只有一棵高树，这几张都不画树。
- 状态：已下单（2026-11-06，美术流水线）。
- 开建前的总览图：俯视布局 + 院子、笼子、井的局部。照 `docs/REFERENCE_SAC.md` 第 2 条。
- 输入：`concept/ref/ART-288/ART-288_ref_03_castle_from_above.png`、`concept/ref/ART-288/ART-288_ref_04_yard_from_the_gate.png`、`concept/ref/ART-288/ART-288_ref_06_cage.png`、`concept/ref/ART-288/ART-288_ref_07_well.png`、`concept/ref/ART-288/ART-288_ref_02_castle_from_the_east.png`。
- 输出：`concept/ART-288_ch7_overview_v1.png`，1536×1024。

```text
The grey boxes in the screenshot are a graybox of our game: keep its layout, proportions, camera and the positions of everything exactly, and turn the boxes into the real place. The look: the warm, detailed painted-3D rendering of our game, not photographic and not dark fantasy; colours close to the game, not over-saturated. From L. Frank Baum's 1900 book, not the 1939 film and not any other film: no green skin, no pointed hats, no brooms flying, no uniformed monkey guards, no skulls, no gore, no giant spikes. The Winkie country is yellow: the castle is old pale yellow-grey stone, worn and plain, with yellow in its roofs and banners, the same colour family as the map picture concept/ART-087_node_west_witch_v1.png. Built by frightened working people for a mean little old woman: heavy, patched and joyless rather than grand. 1536x1024, no text. A scene reference sheet for building the castle in 3D, on one 1536x1024 page with no labels: a large three-quarter view from high above, exactly the layout of the first screenshot: the square of walls with four corner towers, the gate at the bottom, the kitchen building at the top, the open yard between with its stone pillars, the lion's iron-barred cage against the right wall as in the third screenshot, the stone well with its wooden frame and bucket as in the fourth, the low buildings. Beside it, three small close-up panels of the same place with thin plain borders: the yard seen from the gate, the iron cage, the well. The same stone, wood and iron in every panel. No figures except no one at all.
```

### [ART-289] 第七章旁白：好眼远望（N7_Eye）
- 状态：**总指挥定 v4，结案**（2026-11-06）：`concept/ART-289_ch7_eye_v4.png`。这页讲好眼看远，侧脸、手搭凉棚、远处五个剪影都对；失明的眼在别的页和模型上体现。不再重出。第七章接 `Art/Narration/N7_Eye.png`。
- 状态：三次到了，停（2026-11-06，美术流水线）：v3 女巫脚悬空、失明的眼仍看不到。本地拼成 `concept/ART-289_ch7_eye_v4.png`：v2 作底，换上 v3 地平线的五个伙伴剪影，整体上移 130 像素，y 700 以下的草地拉伸补底；脚约 y 660。版式可用。**失明的那只眼仍看不见（纯侧脸，靠里那只），报总指挥定：就这样用，还是换办法。**
- 状态：v2 好了很多（女巫够大，城堡和 286 一致），出 v3（2026-11-06，美术流水线，第三次）：纯侧脸看不到失明的那只眼；远处是四个一样的人，不是五个伙伴的剪影；脚在 y 800。要求详见 CHANNEL.md。
- 状态：v1 要改，出 v2（2026-11-06，美术流水线）：尺寸 1672×941 不对；女巫在正中且太小，看不出一只眼失明；城堡和 ART-286 不是同一座。要求详见 CHANNEL.md。
- 补充（2026-11-06，总指挥，优先于下面的提示词）：原著是 Yellow Castle（黄色城堡）：一座漂亮的、属于坏人的黄色宫殿，有“许多漂亮的房间”、“大大的黄色房间”，有院子和能上锁的门，不是黑塔，也不是又旧又破的堡垒。荒原崎岖多丘，只有短草和石头，没有树，也没有农田和房子，正午很晒。整章只有一棵高树，这几张都不画树。
- 状态：已下单（2026-11-06，美术流水线）。
- 字幕 `ch7_page_eye`。女巫照 ART-267 v2 的脸和衣服：两只眼，一只灰白失明；伞拿在手里。通过后告诉第七章，接入 `Art/Narration/N7_Eye.png`。
- 输入：`concept/ref/ART-289/ART-289_ref_02_castle_from_the_east.png`、`concept/ref/ART-289/ART-289_ref_08_rock_and_tree.png`、`concept/ref/ART-289/ART-289_ref_ART-267_ch7_wicked_witch_tpose_v2.png`。
- 输出：`concept/ART-289_ch7_eye_v1.png`，1536×1024。

```text
The grey boxes in the screenshot are a graybox of our game: keep its layout, proportions, camera and the positions of everything exactly, and turn the boxes into the real place. The look: the warm, detailed painted-3D rendering of our game, not photographic and not dark fantasy; colours close to the game, not over-saturated. From L. Frank Baum's 1900 book, not the 1939 film and not any other film: no green skin, no pointed hats, no brooms flying, no uniformed monkey guards, no skulls, no gore, no giant spikes. The Winkie country is yellow: the castle is old pale yellow-grey stone, worn and plain, with yellow in its roofs and banners, the same colour family as the map picture concept/ART-087_node_west_witch_v1.png. Built by frightened working people for a mean little old woman: heavy, patched and joyless rather than grand. 1536x1024, no text. Layout: faces above y 550, feet above y 670, only ground below y 690, because the caption covers the lower part; head tops below y 90. The Wicked Witch of the West, exactly as in the reference sheet: a very short, thin, cross old woman with pale wrinkled ordinary skin, grey hair in a knot, no hat, a dark brown dress and yellow shawl, a closed black umbrella held in one hand. She has two eyes in the normal place: one is blind, clouded grey-white; the other is sharp and clear, and with it she looks far out, shading it with her free hand. She stands small in the open door of the castle gate, on the left of the picture, seen from the side and a little in front. To the right the bare wasteland runs away to the far horizon, where five tiny figures are just visible in the distance, too small to make out.
```

### [ART-290] 暂停页字图统一风格（N-159）
- 状态：已进 `Assets/_Project/Art/UI/Lettering/`（2026-11-06，美术流水线）。
- 状态：**通过 v1**（2026-11-06，美术流水线）：三张和 Resume、Map、继续、设置是同一套，无尖刺。我本地去掉了 alpha<40 的淡雾，裁到高 256、四边 16 像素，覆盖了 `concept/lettering/` 的同名文件；`Assets/_Project/Art/UI/Lettering/` 等编辑器空出来再覆盖（guard 读不到播放状态），之后各章场景要重建才生效。
- 状态：已下单（2026-11-06，美术流水线，大地图转总指挥批的单）。
- 用户：「这个排版完全没法看」。Pause、Resume、Map 是一款，Settings、Achievements 是带尖刺的另一款，中文「成就」偏细偏飘。
- 输出：`concept/lettering/ART-290/LT_pause_settings_en.png`、`LT_pause_achievements_en.png`、`LT_pause_achievements_zh.png`，透明底 PNG，高 256。先放这个子目录待审。审过我覆盖 `concept/lettering/` 和 `Assets/_Project/Art/UI/Lettering/` 的同名文件（不出 _v2，暂停菜单烘在各章场景里）。

```text
Decorative game lettering on a transparent background, height 256 px, 16 px clear on every side, width follows the word. Exactly the same lettering as the reference images concept/lettering/LT_pause_resume_en.png and LT_pause_map_en.png (English) and LT_pause_resume_zh.png and LT_pause_settings_zh.png (Chinese): the same rounded serif letter shapes, faceted emerald faces, gold edge and stroke weight, so they sit on one page as a single set. No spikes, no gothic or blackletter shapes, no thin or floating strokes. One image each: "Settings" for LT_pause_settings_en.png; "Achievements" for LT_pause_achievements_en.png; "成就" for LT_pause_achievements_zh.png, as heavy and solid as 暂停, 继续, 设置 and 地图. Nothing else in the image.
```

### 第八章的图（2026-11-06，第八章会话列，`docs/chapters/ch8_assets.md`）
- 要游戏截图的（场景总览、`N8_*` 约 14 张）等第八章建好灰盒把截图路径发来再下（TEAM §9）。

### [ART-291] glinda 格琳达（给 Tripo）
- 状态：**完成，已进 Unity**（2026-11-06）：Tripo 第二个账号生成（智能网格、贴图、绑骨，共 40 积分），`Characters/Glinda/SK_Glinda`，1.72 m，长裙用裙摆骨链。
- 状态：**通过 v1**（2026-11-06，美术流水线）：红色卷发、白裙、蓝眼，没有皇冠、魔杖和翅膀，T-pose 正确。五个视图本地拆好（`_front/left/back/right/threequarter`），Tripo 输入 JPG 在 `SourceArt/tripo/ch8_glinda/input/`。排在女巫之后。
- 状态：已下单（2026-11-06，美术流水线）。上 Tripo 排在最后：额度 313，女巫后剩 173，再做格琳达就没有重试了，用户已授权用现有积分（总指挥、第八章 11-06 转达）：女巫先做，女巫通过且余额 ≥140 才生成，ART-291 过审后由美术流水线做，不留重试，绝不充值；不够就保持灰盒。到货告诉第八章，重建即换上。
- 约 1.72 m。红发卷、白裙、蓝眼，不是电影里的粉色泡泡裙。长裙：要走路就得进 `figure_build` 加裙链。
- 输出：`concept/ART-291_ch8_glinda_tpose_v1.png`，拆图我来。路径 `Characters/Glinda/SK_Glinda`。

```text
Character turnaround sheet for a 3D game model: front, left side, back and right side views plus a three-quarter view, standard T-pose (arms straight out horizontally, palms down, fingers open and separate, feet shoulder-width apart), identical in every view, orthographic. Glinda the Good Witch of the South, about 1.72 m tall: young and beautiful, though she has lived many years, with a kind, calm face and clear blue eyes. Rich red hair falling in flowing ringlets over her shoulders, no crown, no tiara, no wand, no wings. A plain, graceful pure white gown to the ankles, slim and soft, fine white cloth with a little embroidery at the neck and hem, simple white slippers just showing. Not a pink dress, no puffed sleeves, no bubble skirt, no sparkles: nothing of the film. Her hands are empty. The back view shows the back of the head clearly, no face at the back. Same painting style and level of detail as the ART-247 and ART-251 sheets. L. Frank Baum's 1900 book, not the 1939 film. Plain light gray background, even soft studio light, no cast shadows, no text, nothing else in frame; clean readable shapes suitable for 3D modelling. {STYLE}
```

### [ART-292] 片尾“完”字图
- 状态：已进 `Assets/_Project/Art/UI/Lettering/`（2026-11-06，美术流水线）。
- 状态：**通过 v1**（2026-11-06，美术流水线）：“完”和“The End”褪金、温和，无尖刺。我本地去掉了半透明雾（英文那张有一整块灰底），裁到高 256、四边 16 像素，覆盖了 `concept/lettering/` 的原文件；同步到 `Assets/_Project/Art/UI/Lettering/` 等编辑器空出来再做。
- 状态：已下单（2026-11-06，美术流水线）。
- 输出：`concept/lettering/LT_the_end_zh.png`、`LT_the_end_en.png`，透明底 PNG，高 256。通过后同步到 `Art/UI/Lettering/`。

```text
Decorative game lettering on a transparent background, height 256 px, 16 px clear on every side, width follows the word, in the family of the journey's chapter titles: warm, gentle and final, in faded gold on soft storybook letter shapes, no spikes, no emerald, no glow. Two images: "完" for LT_the_end_zh.png, and "The End" for LT_the_end_en.png. Nothing else in the image.
```

### 第八章的图，第二批（2026-11-06，美术流水线；灰盒截图在 `docs/reviews/ch8-whole-20261106/`）
- 先出 ART-293–296（建模等着），再出 ART-297–309 十三张旁白页。往南四页和结局 2–5 原游戏里没有这些地方，用 ART-230 的绘本画法；其余照游戏截图。

### [ART-293] 第八章概念：奎德林国和葛琳达的城堡（场景总览）
- 状态：**通过 v1**（2026-11-06，美术流水线）：红色的国家、红砖路、圆顶小房、城堡在沙漠边，大厅和露台照灰盒。宝座画成了红丝绒椅：建模按原著做成红宝石宝座。
- 状态：已下单（2026-11-06，美术流水线；第八章 11-06 发来灰盒截图）。
- 给建模开工（`SM_GlindaCastle`、`SM_GlindaThrone`、露台）。布局照灰盒 06–08。
- 输入：`concept/ref/ART-293/ART-293_ref_01_gate.png`、`concept/ref/ART-293/ART-293_ref_06_quadling_road.png`、`concept/ref/ART-293/ART-293_ref_07_ruby_hall.png`、`concept/ref/ART-293/ART-293_ref_08_terrace.png`。截图看画面，人物照 `_ref_cast`。
- 输出：`concept/ART-293_ch8_quadling_overview_v1.png`，1536×1024。通过后给建模。

```text
The plain boxes in the screenshots are a graybox of our game: keep its layout, proportions and the positions of everything exactly, and turn the boxes into the real place. The look: the warm, detailed painted-3D rendering of our game (the first reference, our finished Emerald City), not photographic, colours close to the game, not over-saturated. From L. Frank Baum's 1900 book, not the 1939 film and not any other film: Dorothy has short curly hair, a blue and white gingham dress, silver shoes and a pink sunbonnet; no ruby slippers, no spectacles on anyone, no green skin, no pink bubble gown. 1536x1024, no text. A scene overview sheet in three panels: a large panel across the top two thirds, and two smaller panels side by side below it. Top: the Quadling Country and Glinda's castle seen from high up, three-quarter view, in warm late-afternoon light: a straight road of red brick through rich, happy farmland where everything is red, little round red houses with domed roofs, red fences, ripening grain; the road runs to Glinda's castle, very handsome, of warm rose-red stone with white trim, its gate and wall exactly where the graybox 06 has them; behind the castle, the edge of the great sandy desert that surrounds Oz. Bottom left: the great hall inside, from the camera of graybox 07: Glinda's throne of rubies against the far wall in the middle, a tall red doorway behind it as in the graybox, a polished floor, high windows, rich but calm. Bottom right: the terrace of graybox 08: a low balustrade and paved floor, and beyond it the wide pale desert under an open sky, with the edge of the green country just visible. No figures.
```

### [ART-294] 第八章概念：堪萨斯的新农舍和牲口棚（场景总览）
- 状态：**通过 v1**（2026-11-06，美术流水线）：傍晚的灰金草原、新农舍、牲口棚、卷心菜、奶牛、挤奶凳和桶，照灰盒 09、10。
- 状态：已下单（2026-11-06，美术流水线；第八章 11-06 发来灰盒截图）。
- 给建模开工（`SM_NewFarmhouse`、`SM_Barn`、菜地）。布局照灰盒 09、10。
- 输入：`concept/ref/ART-294/ART-294_ref_09_kansas_start.png`、`concept/ref/ART-294/ART-294_ref_10_kansas_near.png`。截图看画面，人物照 `_ref_cast`。
- 输出：`concept/ART-294_ch8_kansas_overview_v1.png`，1536×1024。通过后给建模。

```text
The plain boxes in the screenshots are a graybox of our game: keep its layout, proportions and the positions of everything exactly, and turn the boxes into the real place. The look: the warm, detailed painted-3D rendering of our game, not photographic, colours close to the game, not over-saturated. From L. Frank Baum's 1900 book, not the 1939 film and not any other film: Dorothy has short curly hair, a blue and white gingham dress, silver shoes and a pink sunbonnet; no ruby slippers, no spectacles on anyone, no green skin, no pink bubble gown. 1536x1024, no text. A scene overview sheet: a large panel across the top two thirds and two smaller panels below. The great flat Kansas prairie at the end of the day, grey-gold grass to the horizon in every direction, but soft and warm, inviting, the low sun golden, a gentle sky. Top: from the camera of graybox 09, far off on the prairie, the new farmhouse Uncle Henry built after the cyclone took the old one, and the barn beside it, exactly where the graybox puts them, small in the wide land. Bottom left: from graybox 10, the farmhouse close: a plain, sturdy one-storey timber house, newer and a little better than the old one-room house, painted boards, a shingled roof, a door with a step, windows that will glow at dusk, a rain barrel; rows of cabbages in front where the graybox has its green blocks. Bottom right: the barn and barnyard: a plain red-brown timber barn, a rail fence, two milk cows, a milking stool and pail. No people.
```

### [ART-295] 第八章概念：广场上的绿绸气球
- 状态：**通过 v1**（2026-11-06，美术流水线）：三种绿的绸条、绳网、大柳条篮，篮子和绳结有局部。火画在气球口的炉子里，建模可照此做。
- 状态：已下单（2026-11-06，美术流水线；第八章 11-06 发来灰盒截图）。
- 给建模开工（`SM_Balloon`，球径 6.5 m，篮 1.4×1.1×0.9）。
- 输入：`concept/ref/ART-295/ART-295_ref_04_balloon_square.png`、`concept/ref/ART-295/ART-295_ref_01_gate.png`。截图看画面，人物照 `_ref_cast`。
- 输出：`concept/ART-295_ch8_balloon_v1.png`，1536×1024。通过后给建模。

```text
The plain boxes in the screenshots are a graybox of our game: keep its layout, proportions and the positions of everything exactly, and turn the boxes into the real place. The look: the warm, detailed painted-3D rendering of our game (the first reference, our finished Emerald City), not photographic, colours close to the game, not over-saturated. From L. Frank Baum's 1900 book, not the 1939 film and not any other film: Dorothy has short curly hair, a blue and white gingham dress, silver shoes and a pink sunbonnet; no ruby slippers, no spectacles on anyone, no green skin, no pink bubble gown. 1536x1024, no text. From the camera of graybox 04, in the square before the palace, the balloon Oz made, full and rising against its ropes: a great bag of silk sewn from long strips in three shades, light green, dark green and emerald green, more than twenty feet tall, shiny with a thin coat of glue inside; a net of ropes over it, holding a big wicker clothes-basket under it; a small fire of chopped wood beneath. Keep the square, fountain and buildings of the screenshot. Below it, a small detail panel in the lower right: the empty basket and the ropes close, showing how they are tied. No people.
```

### [ART-296] 第八章概念：屏风后面的戏法
- 状态：**通过 v2**（2026-11-06，美术流水线）：怪兽换成犀牛头、五只眼、多臂多腿、羊毛和木条撑的道具，看得出是假的；大头、假面美人、火球同 v1。
- 状态：大头、假面美人、火球通过；怪兽画成了卡通狮子，出 v2 只换怪兽（2026-11-06，美术流水线），要求详见 CHANNEL.md。
- 状态：已下单（2026-11-06，美术流水线；第八章 11-06 发来灰盒截图）。
- 给建模开工（戏法四件 `SM_TrickHead`、`SM_TrickLady`、`SM_TrickBeast`、`SM_TrickFire`）。大头参考第六章的头。
- 输入：`concept/ref/ART-296/ART-296_ref_03_behind_screen.png`、`concept/ref/ART-296/ART-296_ref_02_throne_room.png`。截图看画面，人物照 `_ref_cast`。
- 输出：`concept/ART-296_ch8_humbug_props_v1.png`，1536×1024。通过后给建模。

```text
The plain boxes in the screenshots are a graybox of our game: keep its layout, proportions and the positions of everything exactly, and turn the boxes into the real place. The look: the warm, detailed painted-3D rendering of our game (the first reference, our finished Emerald City), not photographic, colours close to the game, not over-saturated. From L. Frank Baum's 1900 book, not the 1939 film and not any other film: Dorothy has short curly hair, a blue and white gingham dress, silver shoes and a pink sunbonnet; no ruby slippers, no spectacles on anyone, no green skin, no pink bubble gown. 1536x1024, no text. A props sheet for the small room behind Oz's screen (graybox 03), four objects on a neutral warm background, each in a three-quarter view with its size clear: the Great Head, made of many layers of paper, its face carefully painted in deep emerald and old gold like the Head in our game, a wire through the eyes and the mouth to work them from behind; the dress and the mask of the Lovely Lady, hanging on a plain wooden stand; the Terrible Beast, nothing but many skins sewn together on wooden slats to hold them out; the Ball of Fire, a ball of cotton on a fine string, which burns with oil poured on it. Old, clever, homemade, slightly shabby, a little funny, not scary.
```

### [ART-297] 第八章旁白：等待和那个梦（N8_Waiting）
- 状态：**通过 v2**（v1 本地上移 30 像素，2026-11-06，美术流水线）：`concept/ART-297_ch8_waiting_v2.png`。绿房间、月光、灰色的梦里艾姆婶婶张开手臂。告诉第八章接入。
- 状态：已下单（2026-11-06，美术流水线；第八章 11-06 发来灰盒截图）。
- 字幕：`ch8_page_dream`。
- 输入：`concept/ref/ART-297/ART-297_ref_05_sew_table.png`、`concept/ref/ART-297/ART-297_ref_02_throne_room.png`、`concept/ref/ART-297/ART-297_ref_cast.png`、`concept/ref/ART-297/ART-297_ref_ART-014_em_turnaround_v2.png`。截图看画面，人物照 `_ref_cast`。
- 输出：`concept/ART-297_ch8_waiting_v1.png`，1536×1024。通过后告诉第八章，接入 `Art/Narration/N8_Waiting.png`。

```text
Start from the reference screenshots of the game: keep its characters' look and its colours and light, finished as a clean, sharp high-resolution illustration in the same rendering as the game, no more saturated than the screenshot. The grey or plain boxes in a screenshot are our graybox: keep the place's layout and camera, and turn the boxes into the real thing. Dorothy, Toto, the Scarecrow, the Tin Woodman and the Lion look exactly as in the screenshot of the five of them. From L. Frank Baum's 1900 book, not the 1939 film and not any other film: Dorothy has short curly hair, a blue and white gingham dress, silver shoes and a pink sunbonnet; no ruby slippers, no spectacles on anyone, no green skin, no pink bubble gown. 1536x1024, no text, no borders. Layout: faces above y 550, feet above y 670, only ground or floor below y 690, because the caption covers the lower part; head tops and hats below y 90. Night in Dorothy's green room in the palace, green and gold like the screenshots, soft moonlight: Dorothy asleep in a pretty green bed, Toto curled at her feet. Above her, in a soft round dream like a cloud of mist, a small grey vision of Kansas: Aunt Em (as in the reference sheet concept/ART-014_em_turnaround_v2.png) standing at a farmhouse door, glad, her arms open. Quiet and tender.
```

### [ART-298] 第八章旁白：稻草人的脑子（N8_Brains）
- 状态：**通过 v3**（2026-11-06，美术流水线）：v2 内容对（稻草人身子没头、头在桌上），但人缩得太小；本地裁切放大约 1.4–1.7 倍，脚约 y 650–670。`concept/ART-298_ch8_brains_v3.png`。告诉第八章接入。
- 状态：v1 稻草人身上还有头，桌上又一个头；人的脚在 y 900。出 v2（2026-11-06，美术流水线），要求详见 CHANNEL.md。
- 状态：已下单（2026-11-06，美术流水线；第八章 11-06 发来灰盒截图）。
- 字幕：`ch8_page_brains`。
- 输入：`concept/ref/ART-298/ART-298_ref_03_behind_screen.png`、`concept/ref/ART-298/ART-298_ref_cast.png`、`concept/ref/ART-298/ART-298_ref_ART-166_oz_littleoldman_v1.png`。截图看画面，人物照 `_ref_cast`。
- 输出：`concept/ART-298_ch8_brains_v1.png`，1536×1024。通过后告诉第八章，接入 `Art/Narration/N8_Brains.png`。

```text
Start from the reference screenshots of the game: keep its characters' look and its colours and light, finished as a clean, sharp high-resolution illustration in the same rendering as the game, no more saturated than the screenshot. The grey or plain boxes in a screenshot are our graybox: keep the place's layout and camera, and turn the boxes into the real thing. Dorothy, Toto, the Scarecrow, the Tin Woodman and the Lion look exactly as in the screenshot of the five of them. From L. Frank Baum's 1900 book, not the 1939 film and not any other film: Dorothy has short curly hair, a blue and white gingham dress, silver shoes and a pink sunbonnet; no ruby slippers, no spectacles on anyone, no green skin, no pink bubble gown. 1536x1024, no text, no borders. Layout: faces above y 550, feet above y 670, only ground or floor below y 690, because the caption covers the lower part; head tops and hats below y 90. Behind the screen in Oz's throne room, the small cosy room: Oz, the little old man exactly as in concept/ART-166_oz_littleoldman_v1.png, bald, wrinkled, kind, at a wooden table, mixing a big measure of bran with many pins and needles in a bowl. The Scarecrow sits on a stool with his head off: his painted sack head rests on the table, the straw taken out of it in a little heap, his body sitting patiently. Funny and gentle, nothing gruesome: he is only straw.
```

### [ART-299] 第八章旁白：铁皮人的心（N8_Heart）
- 状态：**通过 v3**（2026-11-06，美术流水线）：v2 内容对（方洞、绸子心、铁皮剪），但人缩得太小；本地裁切放大约 1.4–1.7 倍，脚约 y 650–670。`concept/ART-299_ch8_heart_v3.png`。告诉第八章接入。
- 状态：v1 构图对，脚在 y 870，太低。出 v2（2026-11-06，美术流水线），要求详见 CHANNEL.md。
- 状态：已下单（2026-11-06，美术流水线；第八章 11-06 发来灰盒截图）。
- 字幕：`ch8_page_heart`。
- 输入：`concept/ref/ART-299/ART-299_ref_03_behind_screen.png`、`concept/ref/ART-299/ART-299_ref_cast.png`、`concept/ref/ART-299/ART-299_ref_ART-166_oz_littleoldman_v1.png`。截图看画面，人物照 `_ref_cast`。
- 输出：`concept/ART-299_ch8_heart_v1.png`，1536×1024。通过后告诉第八章，接入 `Art/Narration/N8_Heart.png`。

```text
Start from the reference screenshots of the game: keep its characters' look and its colours and light, finished as a clean, sharp high-resolution illustration in the same rendering as the game, no more saturated than the screenshot. The grey or plain boxes in a screenshot are our graybox: keep the place's layout and camera, and turn the boxes into the real thing. Dorothy, Toto, the Scarecrow, the Tin Woodman and the Lion look exactly as in the screenshot of the five of them. From L. Frank Baum's 1900 book, not the 1939 film and not any other film: Dorothy has short curly hair, a blue and white gingham dress, silver shoes and a pink sunbonnet; no ruby slippers, no spectacles on anyone, no green skin, no pink bubble gown. 1536x1024, no text, no borders. Layout: faces above y 550, feet above y 670, only ground or floor below y 690, because the caption covers the lower part; head tops and hats below y 90. The same small room behind the screen: Oz, the little old man as in concept/ART-166_oz_littleoldman_v1.png, has cut a small square hole in the left side of the Tin Woodman's breast with a tinsmith's shears, and holds up a pretty heart made entirely of red silk, stuffed with sawdust. The Tin Woodman looks at it with deep, quiet joy. No blood, no inside of a body: he is tin, the hole is clean and empty.
```

### [ART-300] 第八章旁白：狮子的勇气（N8_Courage）
- 状态：**通过 v3**（2026-11-06，美术流水线）：v2 内容对（方绿瓶、绿金碟、狮子嗅碟子），但人缩得太小；本地裁切放大约 1.4–1.7 倍，脚约 y 650–670。`concept/ART-300_ch8_courage_v3.png`。告诉第八章接入。
- 状态：v1 构图对，脚在 y 950，太低。出 v2（2026-11-06，美术流水线），要求详见 CHANNEL.md。
- 状态：已下单（2026-11-06，美术流水线；第八章 11-06 发来灰盒截图）。
- 字幕：`ch8_page_courage`。
- 输入：`concept/ref/ART-300/ART-300_ref_03_behind_screen.png`、`concept/ref/ART-300/ART-300_ref_cast.png`、`concept/ref/ART-300/ART-300_ref_ART-166_oz_littleoldman_v1.png`。截图看画面，人物照 `_ref_cast`。
- 输出：`concept/ART-300_ch8_courage_v1.png`，1536×1024。通过后告诉第八章，接入 `Art/Narration/N8_Courage.png`。

```text
Start from the reference screenshots of the game: keep its characters' look and its colours and light, finished as a clean, sharp high-resolution illustration in the same rendering as the game, no more saturated than the screenshot. The grey or plain boxes in a screenshot are our graybox: keep the place's layout and camera, and turn the boxes into the real thing. Dorothy, Toto, the Scarecrow, the Tin Woodman and the Lion look exactly as in the screenshot of the five of them. From L. Frank Baum's 1900 book, not the 1939 film and not any other film: Dorothy has short curly hair, a blue and white gingham dress, silver shoes and a pink sunbonnet; no ruby slippers, no spectacles on anyone, no green skin, no pink bubble gown. 1536x1024, no text, no borders. Layout: faces above y 550, feet above y 670, only ground or floor below y 690, because the caption covers the lower part; head tops and hats below y 90. The same small room behind the screen: Oz, the little old man as in concept/ART-166_oz_littleoldman_v1.png, has taken a square green bottle down from a high shelf and poured a liquid into a beautifully carved green and gold dish. The Lion sniffs at the dish, doubtful. A gentle joke: there is no magic light, no glow, only the dish.
```

### [ART-301] 第八章旁白：往南 1，打人的树（N8_Trees）
- 状态：**通过 v2**（2026-11-06，美术流水线）：脚都在 y 600 左右，暗角照旧。`concept/ART-301_ch8_trees_v2.png`。告诉第八章接入。
- 状态：v1 内容对，脚在 y 820，出 v2（2026-11-06，美术流水线）：本地缩小会在暗角里出软框，要原图就画对。
- 状态：已下单（2026-11-06，美术流水线；第八章 11-06 发来灰盒截图）。
- 字幕：`ch8_page_trees`。
- 输入：`concept/ref/ART-301/ART-301_ref_cast.png`、`concept/ref/ART-301/ART-301_ref_ART-230_ch3_story_1_v1.png`。截图看画面，人物照 `_ref_cast`。
- 输出：`concept/ART-301_ch8_trees_v1.png`，1536×1024。通过后告诉第八章，接入 `Art/Narration/N8_Trees.png`。

```text
Redraw in exactly the style of the reference image concept/ART-230_ch3_story_1_v1.png: the same rich painterly storybook rendering, warm golden light and detail, the same dark vignette fading into the corners. Dorothy, Toto, the Scarecrow, the Tin Woodman and the Lion look as in the screenshot of the five of them from our game. From L. Frank Baum's 1900 book, not the 1939 film and not any other film: Dorothy has short curly hair, a blue and white gingham dress, silver shoes and a pink sunbonnet; no ruby slippers, no spectacles on anyone, no green skin, no pink bubble gown. 1536x1024, no text, no borders. Layout: faces above y 550, feet above y 670, only ground or floor below y 690, because the caption covers the lower part; head tops and hats below y 90. One of four storybook pages of the long road south. The edge of a forest whose trees fight: a big tree has bent its branches down and flung the Scarecrow head over heels through the air; the Tin Woodman has just struck the tree with his axe, so that it shakes as if in pain; Dorothy, holding Toto, and the Lion watch. Funny and lively, no harm.
```

### [ART-302] 第八章旁白：往南 2，瓷器的国家（N8_China）
- 状态：**通过 v2**（2026-11-06，美术流水线）：脚都在 y 600 左右，暗角照旧。`concept/ART-302_ch8_china_v2.png`。告诉第八章接入。
- 状态：v1 内容对，脚在 y 720，出 v2（2026-11-06，美术流水线）。
- 状态：已下单（2026-11-06，美术流水线；第八章 11-06 发来灰盒截图）。
- 字幕：`ch8_page_china`。
- 输入：`concept/ref/ART-302/ART-302_ref_cast.png`、`concept/ref/ART-302/ART-302_ref_ART-230_ch3_story_1_v1.png`。截图看画面，人物照 `_ref_cast`。
- 输出：`concept/ART-302_ch8_china_v1.png`，1536×1024。通过后告诉第八章，接入 `Art/Narration/N8_China.png`。

```text
Redraw in exactly the style of the reference image concept/ART-230_ch3_story_1_v1.png: the same rich painterly storybook rendering, warm golden light and detail, the same dark vignette fading into the corners. Dorothy, Toto, the Scarecrow, the Tin Woodman and the Lion look as in the screenshot of the five of them from our game. From L. Frank Baum's 1900 book, not the 1939 film and not any other film: Dorothy has short curly hair, a blue and white gingham dress, silver shoes and a pink sunbonnet; no ruby slippers, no spectacles on anyone, no green skin, no pink bubble gown. 1536x1024, no text, no borders. Layout: faces above y 550, feet above y 670, only ground or floor below y 690, because the caption covers the lower part; head tops and hats below y 90. One of four storybook pages of the road south. A country as smooth and white as the bottom of a big platter, with houses, cows, a milkmaid and a dainty princess all made of china, all brightly painted and no taller than Dorothy's knee. Dorothy and her friends, huge beside them, step slowly and carefully through it; a tiny china princess looks up at Dorothy. Delicate, quiet, the light clear.
```

### [ART-303] 第八章旁白：往南 3，森林之王（N8_LionKing）
- 状态：**通过 v2**（2026-11-06，美术流水线）：脚都在 y 600 左右，暗角照旧。`concept/ART-303_ch8_lion_king_v2.png`。告诉第八章接入。
- 状态：v1 内容对，脚在 y 720，出 v2（2026-11-06，美术流水线）。
- 状态：已下单（2026-11-06，美术流水线；第八章 11-06 发来灰盒截图）。
- 字幕：`ch8_page_lion_king`。
- 输入：`concept/ref/ART-303/ART-303_ref_cast.png`、`concept/ref/ART-303/ART-303_ref_ART-230_ch3_story_1_v1.png`。截图看画面，人物照 `_ref_cast`。
- 输出：`concept/ART-303_ch8_lion_king_v1.png`，1536×1024。通过后告诉第八章，接入 `Art/Narration/N8_LionKing.png`。

```text
Redraw in exactly the style of the reference image concept/ART-230_ch3_story_1_v1.png: the same rich painterly storybook rendering, warm golden light and detail, the same dark vignette fading into the corners. Dorothy, Toto, the Scarecrow, the Tin Woodman and the Lion look as in the screenshot of the five of them from our game. From L. Frank Baum's 1900 book, not the 1939 film and not any other film: Dorothy has short curly hair, a blue and white gingham dress, silver shoes and a pink sunbonnet; no ruby slippers, no spectacles on anyone, no green skin, no pink bubble gown. 1536x1024, no text, no borders. Layout: faces above y 550, feet above y 670, only ground or floor below y 690, because the caption covers the lower part; head tops and hats below y 90. One of four storybook pages of the road south. A great old forest in morning light, many kinds of beasts gathered in a clearing (tigers, elephants, bears, wolves, foxes), bowing to the Lion, who stands proud and a little shy on a rock; a huge dead spider lies far behind among the trees, small in the picture, nothing gory. Dorothy, Toto and the others watch, glad for him.
```

### [ART-304] 第八章旁白：往南 4，锤头人的山（N8_HammerHeads）
- 状态：**通过 v1**（2026-11-06，美术流水线）：飞猴抱着五个伙伴飞过山，锤头人在下面山坡上伸着脖子；人物都在 y 550 以上。告诉第八章接入。
- 状态：已下单（2026-11-06，美术流水线；第八章 11-06 发来灰盒截图）。
- 字幕：`ch8_page_hammer`。
- 输入：`concept/ref/ART-304/ART-304_ref_cast.png`、`concept/ref/ART-304/ART-304_ref_ART-230_ch3_story_1_v1.png`、`concept/ref/ART-304/ART-304_ref_ART-268_ch7_winged_monkey_tpose_v1.png`。截图看画面，人物照 `_ref_cast`。
- 输出：`concept/ART-304_ch8_hammer_heads_v1.png`，1536×1024。通过后告诉第八章，接入 `Art/Narration/N8_HammerHeads.png`。

```text
Redraw in exactly the style of the reference image concept/ART-230_ch3_story_1_v1.png: the same rich painterly storybook rendering, warm golden light and detail, the same dark vignette fading into the corners. Dorothy, Toto, the Scarecrow, the Tin Woodman and the Lion look as in the screenshot of the five of them from our game. From L. Frank Baum's 1900 book, not the 1939 film and not any other film: Dorothy has short curly hair, a blue and white gingham dress, silver shoes and a pink sunbonnet; no ruby slippers, no spectacles on anyone, no green skin, no pink bubble gown. 1536x1024, no text, no borders. Layout: faces above y 550, feet above y 670, only ground or floor below y 690, because the caption covers the lower part; head tops and hats below y 90. One of four storybook pages of the road south. A steep rocky hill; on its slopes the Hammer-Heads, short stout men with no arms and big flat-topped heads on wrinkled necks that shoot out to butt anyone who climbs, looking up cross. Over them, high in the sky, the Winged Monkeys (as in concept/ART-268_ch7_winged_monkey_tpose_v1.png, no clothes) carry Dorothy with Toto, the Scarecrow, the Tin Woodman and the Lion safely over the hill. Bright, triumphant, a little funny.
```

### [ART-305] 第八章旁白：结局 1，稻草人治理翡翠城（N8_Scarecrow）
- 状态：**通过 v1**（2026-11-06，美术流水线）：稻草人坐在绿宝座上，士兵和市民围着欢呼；他的脚约 y 650。告诉第八章接入。
- 状态：已下单（2026-11-06，美术流水线；第八章 11-06 发来灰盒截图）。
- 字幕：`ch8_page_epi_sc`。
- 输入：`concept/ref/ART-305/ART-305_ref_02_throne_room.png`、`concept/ref/ART-305/ART-305_ref_cast.png`。截图看画面，人物照 `_ref_cast`。
- 输出：`concept/ART-305_ch8_epi_scarecrow_v1.png`，1536×1024。通过后告诉第八章，接入 `Art/Narration/N8_Scarecrow.png`。

```text
Start from the reference screenshots of the game: keep its characters' look and its colours and light, finished as a clean, sharp high-resolution illustration in the same rendering as the game, no more saturated than the screenshot. The grey or plain boxes in a screenshot are our graybox: keep the place's layout and camera, and turn the boxes into the real thing. Dorothy, Toto, the Scarecrow, the Tin Woodman and the Lion look exactly as in the screenshot of the five of them. From L. Frank Baum's 1900 book, not the 1939 film and not any other film: Dorothy has short curly hair, a blue and white gingham dress, silver shoes and a pink sunbonnet; no ruby slippers, no spectacles on anyone, no green skin, no pink bubble gown. 1536x1024, no text, no borders. Layout: faces above y 550, feet above y 670, only ground or floor below y 690, because the caption covers the lower part; head tops and hats below y 90. The throne room of the Emerald City, exactly as in the screenshot: the Scarecrow sits on the great green marble throne, proud and kind, his head stuffed with brains; green-whiskered soldiers and the green-clad people of the city gather round, smiling and proud of him. No Dorothy. Warm, festive.
```

### [ART-306] 第八章旁白：结局 2，铁皮人和温基人（N8_Tin）
- 状态：**通过 v2**（2026-11-06，美术流水线）：脚约 y 570。`concept/ART-306_ch8_epi_tin_v2.png`。告诉第八章接入。
- 状态：v1 内容对，脚在 y 860，出 v2（2026-11-06，美术流水线）。
- 状态：已下单（2026-11-06，美术流水线；第八章 11-06 发来灰盒截图）。
- 字幕：`ch8_page_epi_tin`。
- 输入：`concept/ref/ART-306/ART-306_ref_cast.png`、`concept/ref/ART-306/ART-306_ref_ART-230_ch3_story_1_v1.png`、`concept/ref/ART-306/ART-306_ref_ART-270_ch7_winkie_tpose_v1.png`。截图看画面，人物照 `_ref_cast`。
- 输出：`concept/ART-306_ch8_epi_tin_v1.png`，1536×1024。通过后告诉第八章，接入 `Art/Narration/N8_Tin.png`。

```text
Redraw in exactly the style of the reference image concept/ART-230_ch3_story_1_v1.png: the same rich painterly storybook rendering, warm golden light and detail, the same dark vignette fading into the corners. Dorothy, Toto, the Scarecrow, the Tin Woodman and the Lion look as in the screenshot of the five of them from our game. From L. Frank Baum's 1900 book, not the 1939 film and not any other film: Dorothy has short curly hair, a blue and white gingham dress, silver shoes and a pink sunbonnet; no ruby slippers, no spectacles on anyone, no green skin, no pink bubble gown. 1536x1024, no text, no borders. Layout: faces above y 550, feet above y 670, only ground or floor below y 690, because the caption covers the lower part; head tops and hats below y 90. The yellow country of the West in sunshine: the Tin Woodman, polished and shining, walks among the Winkies (as in concept/ART-270_ch7_winkie_tpose_v1.png, cheerful people in yellow), who gather round him gladly; behind them a handsome yellow palace. He has one hand on his breast where his heart is. No Dorothy.
```

### [ART-307] 第八章旁白：结局 3，狮子回到森林（N8_Lion）
- 状态：**通过 v2**（2026-11-06，美术流水线）：脚约 y 600。`concept/ART-307_ch8_epi_lion_v2.png`。告诉第八章接入。
- 状态：v1 内容对，脚在 y 710，出 v2（2026-11-06，美术流水线）：带暗角，本地挪会出暗带。
- 状态：已下单（2026-11-06，美术流水线；第八章 11-06 发来灰盒截图）。
- 字幕：`ch8_page_epi_lion`。
- 输入：`concept/ref/ART-307/ART-307_ref_cast.png`、`concept/ref/ART-307/ART-307_ref_ART-230_ch3_story_1_v1.png`。截图看画面，人物照 `_ref_cast`。
- 输出：`concept/ART-307_ch8_epi_lion_v1.png`，1536×1024。通过后告诉第八章，接入 `Art/Narration/N8_Lion.png`。

```text
Redraw in exactly the style of the reference image concept/ART-230_ch3_story_1_v1.png: the same rich painterly storybook rendering, warm golden light and detail, the same dark vignette fading into the corners. Dorothy, Toto, the Scarecrow, the Tin Woodman and the Lion look as in the screenshot of the five of them from our game. From L. Frank Baum's 1900 book, not the 1939 film and not any other film: Dorothy has short curly hair, a blue and white gingham dress, silver shoes and a pink sunbonnet; no ruby slippers, no spectacles on anyone, no green skin, no pink bubble gown. 1536x1024, no text, no borders. Layout: faces above y 550, feet above y 670, only ground or floor below y 690, because the caption covers the lower part; head tops and hats below y 90. The grand old forest of the Lion King page, at golden evening: the Lion, alone, walks home among the great trees, the beasts of the forest gathering quietly at the edges to welcome their King. Calm, a little proud, a little brave. No Dorothy.
```

### [ART-308] 第八章旁白：结局 4，飞猴自由了（N8_Free）
- 状态：**通过 v3**（2026-11-07，美术流水线按 N-200 审）：金帽和模型一致：金色圆顶、顶上小钮、帽檐一圈红宝石和白钻石、两侧小金翅。画面其余和 v2 一样，脚约 y 685。`concept/ART-308_ch8_epi_free_v3.png`，告诉第八章接入。
- 状态：**出 v3**（2026-11-07，第八章按 N-200 对模型）：葛琳达和猴王都对，但金帽画成了一块金色的面包或馅饼，跟游戏里的模型对不上。模型是金色的圆顶软帽，帽檐一圈红宝石和白钻石，两侧各有一只金色小翅膀，见 `concept/ref/ART-308/ART-308_ref_golden_cap_model.png`。只改金帽，其余照 v2。输出 `concept/ART-308_ch8_epi_free_v3.png`，美术流水线审。
- 状态：**通过 v2**（2026-11-06，美术流水线）：脚约 y 680，金帽改成镶钻石和红宝石的软帽。`concept/ART-308_ch8_epi_free_v2.png`。告诉第八章接入。
- 状态：v1 葛琳达对，脚在 y 890，金帽画成了皇冠，出 v2（2026-11-06，美术流水线）。
- 状态：已下单（2026-11-06，美术流水线；第八章 11-06 发来灰盒截图）。
- 字幕：`ch8_page_epi_free`。
- 输入：`concept/ref/ART-308/ART-308_ref_cast.png`、`concept/ref/ART-308/ART-308_ref_ART-230_ch3_story_1_v1.png`、`concept/ref/ART-308/ART-308_ref_ART-269_ch7_monkey_king_tpose_v1.png`、`concept/ref/ART-308/ART-308_ref_ART-268_ch7_winged_monkey_tpose_v1.png`。截图看画面，人物照 `_ref_cast`。
- 输出：`concept/ART-308_ch8_epi_free_v1.png`，1536×1024。通过后告诉第八章，接入 `Art/Narration/N8_Free.png`。

```text
Redraw in exactly the style of the reference image concept/ART-230_ch3_story_1_v1.png: the same rich painterly storybook rendering, warm golden light and detail, the same dark vignette fading into the corners. Dorothy, Toto, the Scarecrow, the Tin Woodman and the Lion look as in the screenshot of the five of them from our game. From L. Frank Baum's 1900 book, not the 1939 film and not any other film: Dorothy has short curly hair, a blue and white gingham dress, silver shoes and a pink sunbonnet; no ruby slippers, no spectacles on anyone, no green skin, no pink bubble gown. 1536x1024, no text, no borders. Layout: faces above y 550, feet above y 670, only ground or floor below y 690, because the caption covers the lower part; head tops and hats below y 90. On a terrace at the edge of a red country, Glinda, the Good Witch of the South (young and beautiful, rich red ringlets, clear blue eyes, a plain pure white gown, no crown, no wand, no wings; as in concept/ART-291_ch8_glinda_tpose_v1.png if it is there) gives the Golden Cap to the Monkey King (as in concept/ART-269_ch7_monkey_king_tpose_v1.png). Behind them, the Winged Monkeys (concept/ART-268_ch7_winged_monkey_tpose_v1.png, no clothes) fly off into a wide open sky, free for ever. The Golden Cap is a cap, set with diamonds and rubies, not a crown. Joyful, airy.
```

### [ART-309] 第八章旁白：结局 5，沙漠里的银鞋（N8_Shoes）
- 状态：**通过 v1**（2026-11-06，美术流水线）：黄昏的沙漠，一只银鞋半埋在沙里，在 y 560 左右。告诉第八章接入。
- 状态：已下单（2026-11-06，美术流水线；第八章 11-06 发来灰盒截图）。
- 字幕：`ch8_page_epi_shoes`。
- 输入：`concept/ref/ART-309/ART-309_ref_08_terrace.png`、`concept/ref/ART-309/ART-309_ref_cast.png`、`concept/ref/ART-309/ART-309_ref_ART-230_ch3_story_1_v1.png`。截图看画面，人物照 `_ref_cast`。
- 输出：`concept/ART-309_ch8_epi_shoes_v1.png`，1536×1024。通过后告诉第八章，接入 `Art/Narration/N8_Shoes.png`。

```text
Redraw in exactly the style of the reference image concept/ART-230_ch3_story_1_v1.png: the same rich painterly storybook rendering, warm golden light and detail, the same dark vignette fading into the corners. Dorothy, Toto, the Scarecrow, the Tin Woodman and the Lion look as in the screenshot of the five of them from our game. From L. Frank Baum's 1900 book, not the 1939 film and not any other film: Dorothy has short curly hair, a blue and white gingham dress, silver shoes and a pink sunbonnet; no ruby slippers, no spectacles on anyone, no green skin, no pink bubble gown. 1536x1024, no text, no borders. Layout: the shoe and the dune crests above y 670, only plain sand below y 690, because the caption covers the lower part; head tops and hats below y 90. The last page: the great empty desert at dusk, soft ripples of sand to the horizon, the first stars. In the middle distance, small and alone, one silver shoe lies half buried in the sand, catching the last light. No people, no footprints. Quiet, a little sad, a little magic.
```

### 第八章的两只动物（2026-11-06，美术流水线；建模找过 CC0，只有 Quaternius 的低多边形农场包，画风对不上）
- 上 Tripo 要额度：现有 313，女巫和葛琳达各约 140，做完只剩约 33，不够再做动物。图先出好，额度和顺序由总指挥和用户定。
- **总指挥定（2026-11-06）：** 女巫→葛琳达不变，葛琳达是结局主角；奶牛和小猫先用灰盒（第八章把奶牛放远景、小猫藏在门边）。ART-310、311 照审，存好等额度；加不加额度由用户定，Claude 不碰购买。

### [ART-310] cow 奶牛（给 Tripo，第八章亨利挤奶）
- 状态：**完成，已进 Unity**（2026-11-06）：Tripo 第二个账号（智能网格、贴图、四足绑定，共 40 积分），`Characters/Cow/SK_Cow`（Generic，76 根骨），长 2.3 m，角尖高 1.75 m。
- 状态：已下单（2026-11-06，美术流水线）。
- 灰盒 2.2×1.3×0.8 m（`Ch8Builder`）。路径 `Characters/Cow/SK_Cow`。
- 输入：`concept/ref/ART-310/`（狼的四视图看画法，堪萨斯总览看那两头奶牛）。
- 输出：`concept/ART-310_ch8_cow_tpose_v1.png`，拆图我来。

```text
Animal turnaround sheet for a 3D game model: left side, front, back and right side views plus a three-quarter view, standing square on all four legs, legs straight and apart, head level, tail hanging free, identical in every view, orthographic, plain light grey background, no shadow, no text. The same warm, finely detailed painted-3D rendering as our animal sheet concept/ART-271_ch7_wolf_tpose_v1.png, natural proportions, not a cartoon and not low-poly. A gentle Kansas milk cow of about 1900, about 2.2 m long and 1.3 m tall at the shoulder: brown and white patches as in concept/ART-294_ch8_kansas_overview_v1.png, short curved horns, soft brown eyes, a full udder, a tufted tail, clean hooves. No bell, no halter, no rope, nothing on her back.
```

### [ART-311] kitten 小猫（给 Tripo，第八章气球那段托托追的小猫）
- 状态：**完成，已进 Unity**（2026-11-06）：Tripo 第二个账号（智能网格 100、贴图 20、四足绑定 20，共 140 积分），`Characters/Kitten/SK_Kitten`（Generic，46 根骨），长 0.32 m，翘起的尾巴尖高 0.29 m。
- 状态：已下单（2026-11-06，美术流水线）。
- 灰盒 0.14×0.2×0.32 m。路径 `Characters/Kitten/SK_Kitten`。
- 输入：`concept/ref/ART-311/`（狼的四视图看画法，托托看大小比例）。
- 输出：`concept/ART-311_ch8_kitten_tpose_v1.png`，拆图我来。

```text
Animal turnaround sheet for a 3D game model: left side, front, back and right side views plus a three-quarter view, standing square on all four legs, legs straight and apart, head level, tail hanging free, identical in every view, orthographic, plain light grey background, no shadow, no text. The same warm, finely detailed painted-3D rendering as our animal sheet concept/ART-271_ch7_wolf_tpose_v1.png, natural proportions, not a cartoon and not low-poly. A small, fluffy kitten about 0.32 m long and 0.2 m tall, soft grey tabby with white paws and chest, big green eyes, ears up, tail up and curling at the tip, playful and sweet, clearly smaller than the little black dog Toto in concept/ART-012_toto_turnaround_v1.png. No collar, no bell.
```

### [ART-312] 第八章旁白：失眠的一夜，在她自己的客房（N8_Waiting 重画，N-178）
- 状态：**通过 v2**（2026-11-06，美术流水线）：客房对了，蝴蝶结改成白布条，脸在 y 550 以上，托托在 670 以上，艾姆的头顶在 90 以下；床尾伸进字幕区，那里只是床和地毯，可以。接入 `Art/Narration/N8_Waiting.png` 由第八章做。
- 为什么重画：ART-297 的背景画成了奥兹的觐见室（宝座、U 形屏风、高窗），因为当时给的底图是觐见室和缝纫桌。用户试玩时指出来了（N-178）。这一页是她自己的客房。
- 字幕：`ch8_page_dream`（"They passed a sleepless night…"）。
- 输入（都在 `concept/ref/ART-312/`）：**底图** `ART-312_ref_guestroom_c.png`（游戏里客房的截图：带帐子的绿床、床头小圆桌和绿灯、墙上的翡翠框、书架）；同一间房另两个角度 `_a`（有窗、衣柜）、`_b`；`ART-312_ref_ART-297_dream_v2.png`（只取梦的那团云和云里的艾姆婶婶，房间不要照它）；`_ref_cast.png`、`_ref_ART-014_em_turnaround_v2.png`。
- 输出：`concept/ART-312_ch8_waiting_v1.png`，1536×1024。通过后告诉第八章，接入 `Art/Narration/N8_Waiting.png`（替换 ART-297）。

```text
Start from the reference screenshot of the game, concept/ref/ART-312/ART-312_ref_guestroom_c.png: this is Dorothy's own guest room in the Emerald City palace, and the picture must be this room, not a throne room: keep its layout and camera, the green four-poster bed with its curtains and gold fringe, the little round bedside table with its green lamp, the framed emerald on the wall and the book shelves (the other two screenshots _a and _b show the same room: the arched stained-glass window, the wardrobe). No throne, no folding screen, no tall pillars, no great hall. Finished as a clean, sharp high-resolution illustration in the same rendering as the game, no more saturated than the screenshot. From L. Frank Baum's 1900 book, not the 1939 film and not any other film: Dorothy has short curly hair, a blue and white gingham dress, silver shoes and a pink sunbonnet; no ruby slippers, no spectacles on anyone, no green skin. 1536x1024, no text, no borders. Layout: faces above y 550, feet above y 670, only floor below y 690, because the caption covers the lower part; head tops below y 90. Night in this room, soft moonlight through the green window, the lamp low: Dorothy asleep in the green bed, Toto curled at her feet. Above her, the dream exactly as in concept/ref/ART-312/ART-312_ref_ART-297_dream_v2.png: a soft round cloud of mist with a small grey vision of Kansas, Aunt Em (as in the reference sheet) standing at a farmhouse door, glad, her arms open. Quiet and tender.
```

### 多萝西去帽：发片和领口补片（2026-11-06，建模；总指挥令 N-175，方案 A）
- 遮阳帽是 Tripo 烤在多萝西头上的，帽子下面没有头发，也没有太阳穴。金帽（第七、八章）要戴在光头上，所以给她做一片头发：GPT 画图，美术流水线审，然后在第二个账号上用 Tripo H3.1 做成道具（生成那一下要用户放行，积分在本轮 2000 的上限里），建模贴到她头上、刷权重、导出。现在游戏里是临时版（堪萨斯版发型移植过来的，`docs/reviews/dorothy-barehead/`），特写不合格。
- 系带：去掉帽子后，下巴下的系带就没有着落了；系带底下 Tripo 没做衣领，去掉会露洞，所以领口也要一小块补片。

### [ART-313] 多萝西的发片（给 Tripo H3.1，道具）
- 状态：**暂停**（2026-11-06，总指挥令）：用户要整个重做多萝西（保留原来的脸，只换衣服，重出四视图，整人重新建模，素材在 `handoff/dorothy_redo_20261106/`），发片和领口不再上 Tripo、不花积分。此前：**返工 v2**（2026-11-06，美术流水线）：v1 颜色、白布结、马尾都对；耳朵露在外面，后脑的发束绞着像辫子。v2 盖住耳朵，后面改成顺梳的松波浪。（建模下单 2026-11-06。）
- 输入（`concept/ref/ART-313/`）：**底图** `ART-313_ref_game_front.png`、`_side.png`、`_back.png`（游戏里的临时版，看她的脸、头的大小和脑后的白布结）；`ART-313_ref_bonnet_front.png`、`_bonnet_side.png`（原版戴遮阳帽，看她自己的卷发颜色）；`ART-313_ref_ART-129_front.png`（风格指南里的多萝西，看卷发的样子）。
- 画在一个没有五官的浅灰光滑模特头上，模特头和头发颜色要分得开，这样贴图上能按颜色把头发切出来。
- 输出：`concept/ART-313_dorothy_hairpiece_v1.png`，一张四视图（正、左、右、背）加一个四分之三视角，各视图一致。

```text
Start from the reference screenshots of the game, concept/ref/ART-313/ART-313_ref_game_front.png, _side.png and _back.png: this is our Dorothy, a girl of 12, as she is in the game; keep the size and shape of her head, her hairline round her face and the plain white knotted strip of cloth at her nape exactly. Draw only her hair, as one hair piece for a 3D model, on a smooth plain light-grey mannequin head with no face features (no eyes, nose or mouth), cut off below the jaw. Turnaround sheet: front, left side, right side and back views plus a three-quarter view, identical in every view, orthographic, plain light grey background, no shadow, no text. The same warm, finely detailed painted-3D rendering as concept/ART-130_dorothy12_oz_turnaround_v3.png. The hair, as in STYLE_GUIDE and concept/ref/ART-313/ART-313_ref_ART-129_front.png: wavy, softly curly chestnut-brown with warm auburn lights, the same colour as her hair in the screenshots; it covers the whole crown and the back of the head, comes down over her temples to the cheekbones and over her ears, with a few loose curls framing the face, and is gathered at the nape into the plain white knotted strip of cloth whose short ends hang straight down, a shoulder-length tail below it. Nothing on top of the head: a cap will sit there. From L. Frank Baum's 1900 book, not the 1939 film: absolutely no braids, no twin plaits, no pigtails, no bow, no ribbon loops, no hat, no bonnet, no headband.
```

### [ART-314] 多萝西的领口补片（给 Tripo H3.1，道具）
- 状态：**暂停**（2026-11-06，总指挥令）：用户要整个重做多萝西（保留原来的脸，只换衣服，重出四视图，整人重新建模，素材在 `handoff/dorothy_redo_20261106/`），发片和领口不再上 Tripo、不花积分。此前：**通过 v1**（2026-11-06，美术流水线）：白色圆领、格子门襟、一颗扣子，没有系带。等上 Tripo H3.1（排在小猫后面，生成要用户放行）。（建模下单 2026-11-06。）
- 输入（`concept/ref/ART-314/`）：**底图** `ART-314_ref_collar_game.png`（游戏里她领口的特写，下巴下面挂着遮阳帽的系带）；`ART-314_ref_ART-130_front.png`（奥兹装的多萝西，看领子和格子布）。
- 要的是两片圆领在下巴下面合拢的那一块，加上下面门襟的第一颗扣子，**没有系带**。
- 输出：`concept/ART-314_dorothy_collar_v1.png`，正面和四分之三两个视角。

```text
Start from the reference screenshot of the game, concept/ref/ART-314/ART-314_ref_collar_game.png: Dorothy's collar as it is in the game. Draw only the front of her dress at the neck as one small separate piece for a 3D model: the round white Peter Pan collar where its two rounded ends meet under the chin, and just below it the top of the blue and white gingham placket with its first small white button, as in concept/ref/ART-314/ART-314_ref_ART-130_front.png. Nothing hangs from the collar: no strings, no ties, no cords, no rings, no ribbon, no bow. Shown on its own, as if on an invisible neck, front view and three-quarter view side by side, identical, plain light grey background, no shadow, no text, the same painted-3D rendering as concept/ART-130_dorothy12_oz_turnaround_v3.png.
```

### 第八章的拥抱旁白页（N-187；2026-11-06 晚，第八章下单，美术流水线审）
- 用户定（N-187）：拥抱、亲吻这类 3D 做不好的动作，一律画成旁白图。N-200：图里的人必须和 3D 模型一模一样，不像就重画。
- 底图是游戏编辑模式截图（告别都在翡翠城觐见室，N-201；艾姆在序章农场的新房子前，N-184）。多萝西的模型正在重做：先照现在的截图画，新模型到了如果对不上再改。

### [ART-315] 第八章旁白：N8_ByeLion
- 状态：**通过 v2**（2026-11-07，美术流水线审）：脚约 y 520，狮子、项圈、多萝西和远处的稻草人都对；所有脸在 y 550 以上，下面空出来的地板在字幕底下。告诉第八章接入。
- 状态：**退回 v2**（2026-11-07，美术流水线审）。v1 回来改：人物整体往上挪、略缩小，让每只脚和裙摆都在 y 670 以上、脸在 y 550 以上，下面空出来的是地板。其余都对，狮子、项圈、多萝西和远处的稻草人照 v1 不动。输出文件名同 v1，版本号改成 v2。此前：已下单（2026-11-06，第八章）。
- 字幕：`ch8_narr_bye_lion`（原著 XXIII）。
- 输入：`concept/ref/ART-315/`（底图 `_ref_base.png`，人物 `_ref_cast.png`）。
- 输出：`concept/ART-315_ch8_byelion_v1.png`，1536×1024。通过后告诉第八章，接入 `Art/Narration/N8_ByeLion.png`。

```text
Start from the reference screenshot of the game (concept/ref/ART-315/ART-315_ref_base.png): keep its place, its light and colours and its camera, finished as a clean, sharp high-resolution illustration in the same rendering as the game, no more saturated than the screenshot. Every character must look exactly like their 3D model in the screenshots and in concept/ref/ART-315/ART-315_ref_cast.png (N-200): same faces, same clothes, same proportions; do not invent a new look for anyone. From L. Frank Baum's 1900 book, not the 1939 film and not any other film: Dorothy has short curly brown hair gathered at the nape, a blue and white gingham dress and a pink sunbonnet; no bows, no ribbons in her hair, no braids or plaits, no ruby slippers, no spectacles on anyone, no green skin. 1536x1024, no text, no borders. Layout: faces above y 550, feet above y 670, only floor or ground below y 690, because the caption covers the lower part; head tops below y 90. The Emerald City's throne room, green and gold, as in the screenshot. Dorothy throws her arms around the Cowardly Lion's neck and kisses him, and pats his big head tenderly; the Lion bows his great maned head to her, eyes half shut, moved. Tender, quiet.
```

### [ART-316] 第八章旁白：N8_ByeTin
- 状态：**通过 v2**（2026-11-07，美术流水线审）：脚约 y 575，台阶上那个女人已去掉；所有脸在 y 550 以上，下面空出来的地板在字幕底下。告诉第八章接入。
- 状态：**退回 v2**（2026-11-07，美术流水线审）。v1 回来改：人物整体往上挪、略缩小，让每只脚和裙摆都在 y 670 以上、脸在 y 550 以上，下面空出来的是地板。另外去掉背景台阶上光脚坐着的那个女人（这一页只有多萝西和铁皮人），台阶空着。输出文件名同 v1，版本号改成 v2。此前：已下单（2026-11-06，第八章）。
- 字幕：`ch8_narr_bye_tin`（原著 XXIII）。
- 输入：`concept/ref/ART-316/`（底图 `_ref_base.png`，人物 `_ref_cast.png`）。
- 输出：`concept/ART-316_ch8_byetin_v1.png`，1536×1024。通过后告诉第八章，接入 `Art/Narration/N8_ByeTin.png`。

```text
Start from the reference screenshot of the game (concept/ref/ART-316/ART-316_ref_base.png): keep its place, its light and colours and its camera, finished as a clean, sharp high-resolution illustration in the same rendering as the game, no more saturated than the screenshot. Every character must look exactly like their 3D model in the screenshots and in concept/ref/ART-316/ART-316_ref_cast.png (N-200): same faces, same clothes, same proportions; do not invent a new look for anyone. From L. Frank Baum's 1900 book, not the 1939 film and not any other film: Dorothy has short curly brown hair gathered at the nape, a blue and white gingham dress and a pink sunbonnet; no bows, no ribbons in her hair, no braids or plaits, no ruby slippers, no spectacles on anyone, no green skin. 1536x1024, no text, no borders. Layout: faces above y 550, feet above y 670, only floor or ground below y 690, because the caption covers the lower part; head tops below y 90. The Emerald City's throne room, as in the screenshot. Dorothy kisses the Tin Woodman, who weeps; tears run down his tin cheeks, and she is wiping them away with her handkerchief so that he will not rust. Tender, a little funny.
```

### [ART-317] 第八章旁白：N8_ByeScarecrow
- 状态：**通过 v2**（2026-11-07，美术流水线审）：脚约 y 580，手杖已去掉；所有脸在 y 550 以上，下面空出来的地板在字幕底下。告诉第八章接入。
- 状态：**退回 v2**（2026-11-07，美术流水线审）。v1 回来改：人物整体往上挪、略缩小，让每只脚和裙摆都在 y 670 以上、脸在 y 550 以上，下面空出来的是地板。另外去掉地上那根自己立着的金头黑手杖。稻草人头上的针可以留（原著里他的脑子是麸皮掺针）。输出文件名同 v1，版本号改成 v2。此前：已下单（2026-11-06，第八章）。
- 字幕：`ch8_narr_bye_sc`（原著 XXIII）。
- 输入：`concept/ref/ART-317/`（底图 `_ref_base.png`，人物 `_ref_cast.png`）。
- 输出：`concept/ART-317_ch8_byescarecrow_v1.png`，1536×1024。通过后告诉第八章，接入 `Art/Narration/N8_ByeScarecrow.png`。

```text
Start from the reference screenshot of the game (concept/ref/ART-317/ART-317_ref_base.png): keep its place, its light and colours and its camera, finished as a clean, sharp high-resolution illustration in the same rendering as the game, no more saturated than the screenshot. Every character must look exactly like their 3D model in the screenshots and in concept/ref/ART-317/ART-317_ref_cast.png (N-200): same faces, same clothes, same proportions; do not invent a new look for anyone. From L. Frank Baum's 1900 book, not the 1939 film and not any other film: Dorothy has short curly brown hair gathered at the nape, a blue and white gingham dress and a pink sunbonnet; no bows, no ribbons in her hair, no braids or plaits, no ruby slippers, no spectacles on anyone, no green skin. 1536x1024, no text, no borders. Layout: faces above y 550, feet above y 670, only floor or ground below y 690, because the caption covers the lower part; head tops below y 90. The Emerald City's throne room, as in the screenshot. Dorothy hugs the soft, stuffed body of the Scarecrow in her arms instead of kissing his painted face; she finds she is crying herself. The Scarecrow holds her gently with his straw-stuffed arms. Tender.
```

### [ART-318] 第八章旁白：N8_ByeGlinda
- 状态：**通过 v2**（2026-11-07，美术流水线审）：脚约 y 630，葛琳达仍对模型；所有脸在 y 550 以上，下面空出来的地板在字幕底下。告诉第八章接入。
- 状态：**退回 v2**（2026-11-07，美术流水线审）。v1 回来改：人物整体往上挪、略缩小，让每只脚和裙摆都在 y 670 以上、脸在 y 550 以上，下面空出来的是地板。葛琳达对了：红卷发、白长裙，没有王冠、魔杖。输出文件名同 v1，版本号改成 v2。此前：已下单（2026-11-06，第八章）。
- 字幕：`ch8_narr_bye_glinda_city`（原著 XXIII）。
- 输入：`concept/ref/ART-318/`（底图 `_ref_base.png`，人物 `_ref_cast.png`）。
- 输出：`concept/ART-318_ch8_byeglinda_v1.png`，1536×1024。通过后告诉第八章，接入 `Art/Narration/N8_ByeGlinda.png`。

```text
Start from the reference screenshot of the game (concept/ref/ART-318/ART-318_ref_base.png): keep its place, its light and colours and its camera, finished as a clean, sharp high-resolution illustration in the same rendering as the game, no more saturated than the screenshot. Every character must look exactly like their 3D model in the screenshots and in concept/ref/ART-318/ART-318_ref_cast.png (N-200): same faces, same clothes, same proportions; do not invent a new look for anyone. From L. Frank Baum's 1900 book, not the 1939 film and not any other film: Dorothy has short curly brown hair gathered at the nape, a blue and white gingham dress and a pink sunbonnet; no bows, no ribbons in her hair, no braids or plaits, no ruby slippers, no spectacles on anyone, no green skin. 1536x1024, no text, no borders. Layout: faces above y 550, feet above y 670, only floor or ground below y 690, because the caption covers the lower part; head tops below y 90. The Emerald City's throne room, as in the screenshots (_ref_base and _ref_room). Glinda the Good Witch of the South (exactly her model: young, long rich red curls, a plain pure white long-sleeved gown, see _ref_glinda_front) bends down and kisses Dorothy on the forehead to say good-bye; Dorothy looks up at her, thankful. Warm, gentle.
```

### [ART-319] 第八章旁白：N8_TotoUp
- 状态：**通过 v2**（2026-11-07，美术流水线审）：葛琳达已改成模型的样子：红长卷发、素白长裙、裙摆白花纹，没有王冠、魔杖。脚约 y 590。用 `concept/ART-319_ch8_totoup_v2.png`。告诉第八章接入。
- 状态：**退回 v2**（2026-11-07，美术流水线审）。v1 回来改：人物整体往上挪、略缩小，让每只脚和裙摆都在 y 670 以上、脸在 y 550 以上，下面空出来的是地板。另外葛琳达画错了，是电影式的金发、粉裙、王冠、魔杖。要照游戏模型 `concept/ref/ART-319/ART-319_ref_glinda_model.jpg` 和 ART-318 v1：红色长卷发、素白长裙、裙摆有白色花纹，不戴王冠，不拿魔杖，不要粉色和闪光。输出文件名同 v1，版本号改成 v2。此前：已下单（2026-11-06，第八章）。
- 字幕：`ch8_page_toto_up`（原著 XXIII）。
- 输入：`concept/ref/ART-319/`（底图 `_ref_base.png`，人物 `_ref_cast.png`）。
- 输出：`concept/ART-319_ch8_totoup_v1.png`，1536×1024。通过后告诉第八章，接入 `Art/Narration/N8_TotoUp.png`。

```text
Start from the reference screenshot of the game (concept/ref/ART-319/ART-319_ref_base.png): keep its place, its light and colours and its camera, finished as a clean, sharp high-resolution illustration in the same rendering as the game, no more saturated than the screenshot. Every character must look exactly like their 3D model in the screenshots and in concept/ref/ART-319/ART-319_ref_cast.png (N-200): same faces, same clothes, same proportions; do not invent a new look for anyone. From L. Frank Baum's 1900 book, not the 1939 film and not any other film: Dorothy has short curly brown hair gathered at the nape, a blue and white gingham dress and a pink sunbonnet; no bows, no ribbons in her hair, no braids or plaits, no ruby slippers, no spectacles on anyone, no green skin. 1536x1024, no text, no borders. Layout: faces above y 550, feet above y 670, only floor or ground below y 690, because the caption covers the lower part; head tops below y 90. The Emerald City's throne room, as in the screenshot. Dorothy takes Toto up solemnly in her arms, holding the little black dog close against her; behind her, a little way off, the Scarecrow, the Tin Woodman, the Lion and Glinda watch her. A solemn, hopeful moment before she goes home.
```

### [ART-320] 第八章旁白：N8_HugEm
- 状态：**通过 v2**（2026-11-07，美术流水线审，当天更正）：游戏里多萝西模型的头发本来就是赤褐色（见 `concept/ref/ART-325/ART-325_ref_cap_quarter.png`），v2 的发色是对的，之前压成深棕是我审错了，已撤回。`concept/ART-320_ch8_hugem_v2n.png` 现在只做了一件事：整张上移 24 px（最下面的地面轻微拉伸补齐），脚约 y 656。告诉第八章接入。
- 状态：**退回 v2**（2026-11-07，美术流水线审）。v1 回来改：人物整体往上挪、略缩小，让每只脚和裙摆都在 y 670 以上、脸在 y 550 以上，下面空出来的是地板。另外多萝西的头发要和别的页一样是深棕色，现在偏红。艾姆婶婶、托托、房子照 v1 不动。输出文件名同 v1，版本号改成 v2。此前：已下单（2026-11-06，第八章）。
- 字幕：`ch8_page_em_hug`（原著 XXIV）。
- 输入：`concept/ref/ART-320/`（底图 `_ref_base_house.png`，人物 `_ref_cast.png`）。
- 输出：`concept/ART-320_ch8_hugem_v1.png`，1536×1024。通过后告诉第八章，接入 `Art/Narration/N8_HugEm.png`。

```text
Start from the reference screenshot of the game (concept/ref/ART-320/ART-320_ref_base_house.png): keep its place, its light and colours and its camera, finished as a clean, sharp high-resolution illustration in the same rendering as the game, no more saturated than the screenshot. Every character must look exactly like their 3D model in the screenshots and in concept/ref/ART-320/ART-320_ref_cast.png (N-200): same faces, same clothes, same proportions; do not invent a new look for anyone. From L. Frank Baum's 1900 book, not the 1939 film and not any other film: Dorothy has short curly brown hair gathered at the nape, a blue and white gingham dress and a pink sunbonnet; no bows, no ribbons in her hair, no braids or plaits, no ruby slippers, no spectacles on anyone, no green skin. 1536x1024, no text, no borders. Layout: faces above y 550, feet above y 670, only floor or ground below y 690, because the caption covers the lower part; head tops below y 90. Evening on the Kansas prairie before the new farmhouse, exactly as in the screenshots (_ref_base_house, _ref_base_cabbages): the cabbage patch, the rain barrel, warm low sun. Aunt Em (exactly her model, see concept/ref/ART-320/ART-312_ref_ART-014_em_turnaround_v2.png) has just come out to water the cabbages; she folds the little girl in her arms and covers her face with kisses. Dorothy hugs her back; Toto jumps about at their feet. Joyful, tearful, home at last. Dorothy has lost her silver shoes: she is in her stockings.
```

### [ART-321] 第七章做工：擦锅用的干净锅（透明底）
- 状态：**通过**（2026-11-07，第七章审）。交来的是 1568×1003，第七章在本地归一成 `concept/ART-321_ch7_pot_clean_v1n.png`（1600×1000，锅高 800 居中，alpha<8 清零），已接进 `Art/UI/Chores/T_Chore_PotClean.png`。
- 用途：擦锅小游戏的底层。玩家拖抹布，擦过的地方露出这张干净的锅。
- 输入：`concept/ref/ART-321/ART-321_ref_game_pot_clean.png`（游戏里这口锅擦干净的样子，形状、提手、铜色以它为准）。
- 输出：`concept/ART-321_ch7_pot_clean_v1.png`，1600×1000，**透明底 PNG**（锅以外全透明，没有桌子、墙和影子）。通过后第七章接入 `Assets/_Project/Art/UI/Chores/T_Chore_PotClean.png`。

```text
Start from the reference screenshot of the game (concept/ref/ART-321/ART-321_ref_game_pot_clean.png): the same copper cooking pot with its arched iron-and-copper handle, same shape, same proportions, same three-quarter front view from slightly above, same warm copper colour. Paint it as a clean, sharp, high-resolution game illustration in the game's soft storybook rendering: polished copper, a soft highlight along the rim and one down the belly, the inside showing a little. Only the pot: transparent background (alpha), no table, no wall, no shadow, no text. 1600x1000, the pot centred, about 80% of the height, nothing cut off.
```

### [ART-322] 第七章做工：同一口锅的脏样子（透明底，必须和 ART-321 完全重合）
- 状态：**通过 v1**（2026-11-07，美术流水线审）：同一口锅，烟灰、油垢从口沿往下流，底部结垢，几处露铜。交来 1586×992；直接缩放到 1600×1000 后，和 321 v1n 的轮廓边框差 1 px，重合度 IoU 0.98。由第七章按约定把 321 的 alpha 套上去对齐后接入。
- 状态：**通过**（2026-11-07，第七章和美术流水线都审过）。交来的是 1586×992；第七章把它裁到锅、缩放到 321 v1n 的锅框里，两张锅轮廓的重合度 0.98，再把边缘补满脏色、套上 321 的 alpha，存成 `concept/ART-322_ch7_pot_dirty_v1n.png`。左右各半的对照图：`docs/reviews/ch7-round8/chores_pot_halves.png`。三张已接进 `Art/UI/Chores/`。
- 用途：擦锅小游戏的上层，被抹布擦掉。**轮廓、位置、大小必须和 ART-321 一像素不差**，只是表面脏，否则擦开时会对不上。
- 输入：通过的 `concept/ART-321_ch7_pot_clean_v1.png`（直接在它上面改）；脏的程度参考游戏截图 `concept/ref/ART-322/ART-322_ref_game_pot_dirty.png`。
- 输出：`concept/ART-322_ch7_pot_dirty_v1.png`，1600×1000，透明底 PNG，alpha 和 ART-321 相同。通过后接入 `Assets/_Project/Art/UI/Chores/T_Chore_PotDirty.png`。

```text
Edit the approved clean pot image (concept/ART-321_ch7_pot_clean_v1.png) without moving, resizing or reshaping anything: keep every edge of the pot and handle exactly where it is and keep the same transparent background. Only change the surface: cover the copper with old soot and grease, dull brown-black grime, streaks running down from the rim, crusted spots near the bottom, the shine almost gone, a little copper glinting through in a few worn places, like the game screenshot concept/ref/ART-322/ART-322_ref_game_pot_dirty.png. Same lighting and rendering. 1600x1000, transparent background, no text.
```

### [ART-323] 第七章做工：抹布（透明底）
- 状态：**通过**（2026-11-07，第七章审）。交来的是 1448×1086，第七章在本地归一成 `concept/ART-323_ch7_rag_v1n.png`（600×450），已接进 `Art/UI/Chores/T_Chore_Rag.png`。
- 用途：擦锅时跟着鼠标走的抹布。
- 输入：风格参考 ART-321 的锅。
- 输出：`concept/ART-323_ch7_rag_v1.png`，600×450，透明底 PNG。通过后接入 `Assets/_Project/Art/UI/Chores/T_Chore_Rag.png`。

```text
A small folded kitchen rag of coarse off-white linen, a little worn and damp at one corner, a faint grey stain, slightly crumpled as if held in a hand, seen from slightly above. Same soft storybook game rendering and warm light as the copper pot (concept/ART-321). Only the rag: transparent background (alpha), no shadow, no text. 600x450, centred, about 80% of the width.
```

### [ART-324] 第七章旁白 v2：温基铁匠修铁皮人（N7_Smith，N-198 / N-200 重画）
- 状态：**通过 v2**（2026-11-07，美术流水线审，N-200）：三个温基人高矮、衣服颜色各不相同（橄榄绿、浅黄、赭黄），和模型一致；脚都踩在地上，头上有空；铁皮人躺在桌上被敲直。只有脚和托托在 y 670 以下，我在本地把画面上移 90 px（最下面 300 px 的地面轻微拉伸补齐，在字幕底下），出 `concept/ART-324_ch7_smith_v2n.png`，现在脚最低约 y 650。接入用 v2n。
- 状态：已下单（2026-11-07，第七章）。旧图（ART-279）用户退回：人像飘在空中、三个温基人一模一样、头被上沿切掉。
- 字幕：`ch7_page_smith`（原著 XII–XIII：温基人里最好的铁匠修了三天四夜，把他敲直、焊好、擦亮）。
- 输入：底图 `concept/ref/ART-324/ART-324_ref_base.png`（游戏截图：城堡院子，桌上是摔坏的铁皮人，三个温基人，多萝西和托托在左边看）；人物 `concept/ref/ART-324/ART-324_ref_cast.png`（3D 模型原样：三个温基人高矮和衣服颜色各不相同，橄榄绿、浅黄、赭黄）；铁皮人、多萝西、托托另见 `concept/ref/ART-325/ART-325_ref_cast.png`。
- 输出：`concept/ART-324_ch7_smith_v2.png`，1536×1024。通过后告诉第七章，接入 `Art/Narration/N7_Smith.png`。审图：美术流水线。

```text
Start from the reference screenshot of the game (concept/ref/ART-324/ART-324_ref_base.png): keep its place (the Witch's yellow stone castle yard), its warm daylight and colours and its camera, finished as a clean, sharp high-resolution illustration in the same rendering as the game, no more saturated than the screenshot. Every character must look exactly like their 3D model in the screenshots and in concept/ref/ART-324/ART-324_ref_cast.png and concept/ref/ART-325/ART-325_ref_cast.png: the three Winkies are three different men, one tall in ochre, one short in olive green, one in pale yellow, each with the same patched clothes and soft cap as the model, not three copies. The Tin Woodman lies dented and bent on the wooden table; the three Winkie tinsmiths work on him with small hammers and tongs, one straightening his arm, one tapping a dent, one holding a solder iron. Dorothy (blue gingham dress, pink sunbonnet, as the model) and Toto (small black shaggy dog, as the model) watch from the left. Everyone stands with both feet on the stone floor; nobody floats or crouches in the air. Leave clear sky or wall above every head: no head, hat or raised hammer may touch the top edge. Layout for the caption: faces above y 550, feet above y 670, only floor below y 690. 1536x1024, no text.
```

### [ART-325] 第七章旁白 v2：迷路（N7_Lost，N-200 重画）
- 状态：**v2n 改鞋**（2026-11-07，总指挥审）：多萝西这时已拿回银鞋，原图是白鞋。我在本地只把两只鞋改成银色（冷灰金属色，加强明暗和高光；袜子仍是白的），覆盖 `concept/ART-325_ch7_lost_v2n.png` 和 `Art/Narration/N7_Lost.png`，路径不变，不用重建。
- 状态：**通过 v2**（2026-11-07，美术流水线审，N-200）：金帽和模型一致：金色圆顶、顶上金珠、侧面一片金翅、一圈红宝石和白钻，不是鸭舌帽；多萝西的赤褐色卷发和模型一致。只有脚在 y 670 以下，我在本地上移 50 px，出 `concept/ART-325_ch7_lost_v2n.png`。接入用 v2n。
- 状态：已下单（2026-11-07，第七章）。旧图（ART-280）的金帽画成了鸭舌帽，多萝西的头发和 3D 模型不符。
- 字幕：`ch7_page_lost`（原著 XIV：朝太阳升起的方向走了好几天，翡翠城一直没出现，草越来越高，大家又累又迷了路）。
- 输入：底图 `concept/ref/ART-325/ART-325_ref_base.png`（游戏截图：五人在城堡东边的旷野）；人物 `concept/ref/ART-325/ART-325_ref_cast.png`（3D 模型原样，右起：戴遮阳帽的多萝西、戴金帽的多萝西、托托、稻草人、铁皮人、狮子）；**金帽** `concept/ref/ART-325/ART-325_ref_cap_front.png`、`_cap_quarter.png`、`_dorothy_cap_full.png`（金色圆顶帽，一圈红宝石和白钻，侧面一片金色羽翼，顶上一颗金珠；截图上脸上的白斑是渲染瑕疵，别画）。
- 输出：`concept/ART-325_ch7_lost_v2.png`，1536×1024。通过后接入 `Art/Narration/N7_Lost.png`。审图：美术流水线。

```text
Start from the reference screenshot of the game (concept/ref/ART-325/ART-325_ref_base.png): keep its camera and the five of them where they stand, but turn the bare ground into a wide prairie of tall green-gold grass reaching the Lion's chest, under a hazy afternoon sky, with no road and no city anywhere: they are lost. Finished as a clean, sharp high-resolution illustration in the same rendering as the game, no more saturated than the screenshot. Every character must look exactly like their 3D model in concept/ref/ART-325/ART-325_ref_cast.png. Dorothy wears the Golden Cap exactly as in concept/ref/ART-325/ART-325_ref_cap_front.png and _cap_quarter.png: a domed cap of polished gold with a band of red rubies and white diamonds, a golden wing on its side and a small gold knob on top, faintly glowing, clearly a magic thing; NOT a baseball cap, NOT a newsboy cap, NOT a crown of points. Her auburn hair is loose curls tied at the nape with a white ribbon, as the model (ignore the white specks on her face in the screenshots: render errors). She looks tired and unsure; the Scarecrow scratches his head, the Tin Woodman looks around, the Lion lies down in the grass, Toto looks up at Dorothy. Leave sky above every head. Layout for the caption: faces above y 550, feet above y 670, only grass below y 690. 1536x1024, no text.
```

### 旅程地图三站头像重画（2026-11-07，美术流水线；总指挥令 N-199）
- 地图页上第 2、3、4 站的圆图要照现在游戏里的 3D 形象重画。构图、背景、画风都照原图不动，只换人物。
- 底图是游戏模型的渲染：用的就是游戏里的 FBX 和贴图，从正面、四分之三、侧面三个角度各渲一张，另有一张脸部特写。
- 审图按 N-200：人物必须是 3D 模型的实际样子，脸、衣服、颜色、比例都要对上，不像就退回。
- 通过后我把图复制到 `Art/UI/UI_MapStop_N.png`，同时覆盖 `MenuUi.cs` 读取的那张原图，所以不用改代码，也不用重建。

### [ART-326] 地图站头像：稻草人（重画 ART-082）
- 状态：**通过 v1，已接入**（2026-11-07，美术流水线审）：稻草人和模型一致：蓝色尖帽带橙色帽箍、蓝色补丁衣裤、绳子腰带、领口袖口露稻草，脸是画在麻布上的圆黑眼、粉腮、小弯嘴、橙色三角鼻，构图和画风照原圆图。已覆盖原图和 `Art/UI/UI_MapStop_N.png`，不用改代码，也不用重建。
- 状态：已下单（2026-11-07，美术流水线，N-199）。
- 输入：`concept/ref/ART-326/`。原图看构图，`_model` 和 `_face` 是游戏模型的样子。
- 输出：`concept/ART-326_node_scarecrow_v1.png`，1254×1254。通过后接进 `Art/UI/UI_MapStop_2.png`。

```text
Map stop illustration, 1254x1254, exactly the composition, framing and painted storybook style of the reference concept/ref/ART-326/ART-326_ref_ART-082_node_scarecrow_v1.png, which stands beside seven other round pictures on the journey map: a soft round vignette fading to pale cream at the edges, warm sunlit sky, the same setting and the same pose as there. Only the character changes: draw him exactly as our 3D game model in concept/ref/ART-326/ART-326_ref_*_model.png and concept/ref/ART-326/ART-326_ref_*_face.png, his real face, clothes, colours and proportions, not a different design. No text, no letters. L. Frank Baum's 1900 book, not the 1939 film. {STYLE} The Scarecrow as in the model: a faded blue patched shirt with straw at the collar and cuffs, a rope belt, blue patched trousers with straw at the ankles, brown boots, a tall floppy pointed blue hat with an orange band, wisps of orange straw hair, a round pale sack-cloth head with a small orange triangle nose. His face is painted on the sack: simple round dark eyes with one white highlight, thin arched brows, soft pink cheeks and a small curved smile, exactly like the first face in concept/ref/ART-326/ART-326_ref_scarecrow_painted_faces.png. No stitched mouth, no button eyes, no realistic face.
```

### [ART-327] 地图站头像：铁皮人（重画 ART-083）
- 状态：**通过 v1，已接入**（2026-11-07，美术流水线审）：铁皮人和模型一致：浅银灰旧铁皮、带小把手的漏斗帽、圆筒胸、圆关节、圆眼笑嘴，斧头和油壶照原图，构图和画风照原圆图。已覆盖原图和 `Art/UI/UI_MapStop_N.png`，不用改代码，也不用重建。
- 状态：已下单（2026-11-07，美术流水线，N-199）。
- 输入：`concept/ref/ART-327/`。原图看构图，`_model` 和 `_face` 是游戏模型的样子。
- 输出：`concept/ART-327_node_tin_woodman_v1.png`，1254×1254。通过后接进 `Art/UI/UI_MapStop_3.png`。

```text
Map stop illustration, 1254x1254, exactly the composition, framing and painted storybook style of the reference concept/ref/ART-327/ART-327_ref_ART-083_node_tin_woodman_v1.png, which stands beside seven other round pictures on the journey map: a soft round vignette fading to pale cream at the edges, warm sunlit sky, the same setting and the same pose as there. Only the character changes: draw him exactly as our 3D game model in concept/ref/ART-327/ART-327_ref_*_model.png and concept/ref/ART-327/ART-327_ref_*_face.png, his real face, clothes, colours and proportions, not a different design. No text, no letters. L. Frank Baum's 1900 book, not the 1939 film. {STYLE} The Tin Woodman as in the model: a pale, slightly worn silver-grey tin body, a plain cylinder chest with a row of rivets, round shoulder, elbow and knee joints, thin jointed limbs, a squarish tin head with a funnel hat and a small handle at its side, two round eyes, a small triangular nose and a simple wide smile. Light, friendly proportions, not a heavy robot and not the film costume. Keep his axe and the oil can from the reference composition.
```

### [ART-328] 地图站头像：胆小的狮子（重画 ART-084）
- 状态：**通过 v1，已接入**（2026-11-07，美术流水线审）：狮子和模型一致：四脚着地坐着，深红棕的大鬃毛，金棕色毛，眼神怯，尾巴有簇毛，不穿衣服，构图和画风照原圆图。已覆盖原图和 `Art/UI/UI_MapStop_N.png`，不用改代码，也不用重建。
- 状态：已下单（2026-11-07，美术流水线，N-199）。
- 输入：`concept/ref/ART-328/`。原图看构图，`_model` 和 `_face` 是游戏模型的样子。
- 输出：`concept/ART-328_node_cowardly_lion_v1.png`，1254×1254。通过后接进 `Art/UI/UI_MapStop_4.png`。

```text
Map stop illustration, 1254x1254, exactly the composition, framing and painted storybook style of the reference concept/ref/ART-328/ART-328_ref_ART-084_node_cowardly_lion_v1.png, which stands beside seven other round pictures on the journey map: a soft round vignette fading to pale cream at the edges, warm sunlit sky, the same setting and the same pose as there. Only the character changes: draw him exactly as our 3D game model in concept/ref/ART-328/ART-328_ref_*_model.png and concept/ref/ART-328/ART-328_ref_*_face.png, his real face, clothes, colours and proportions, not a different design. No text, no letters. L. Frank Baum's 1900 book, not the 1939 film. {STYLE} The Cowardly Lion as in the model: a real four-legged lion standing or sitting on all fours, golden-tan coat, a big full mane of deep red-brown and russet tufts, large gentle amber-brown eyes with worried raised brows, a soft cream muzzle with a dark nose, a tufted tail. Kind, a little timid. No clothes, no medal, no standing on two legs.
```

### [ART-329] 旅程地图背景超宽版（夜空往左右扩，纸不动；总指挥令 N-205）
- 状态：**撤单**（2026-11-07，总指挥令 N-210，改下 ART-330）。此前：已下单（2026-11-07，美术流水线）。
- 用户原话：「生成图片可以不按这个屏幕来，可以按那种最大的屏幕来，这样子两旁的一些东西可以有一个扩建，但只是把背景扩大了，纸是不扩大的。」
- 输入：`concept/ref/ART-329/ART-329_ref_map_paper_now.png` 是现在的地图背景，即游戏里的 `UI_MapPaper.png`，1536×1024。`ART-329_ref_in_game_now_blurred_sides.jpg` 是现在游戏里宽屏的样子：两边的夜空是程序糊出来的，这张图就是要换掉这两条糊带。
- 输出：`concept/ART-329_ui_journey_paper_wide_v1.png`，3648×1024（约 32:9）。原图原尺寸放在正中 x 1056–2592，只往左右扩画夜空、云和星星。
- 审图：中间 1536×1024 要和原图逐像素一致；扩出来的部分不能有接缝、重复或镜像的块、糊带，不能出现第二张纸，图里不能有字。

```text
Outpaint only, 3648x1024 PNG (about 32:9). Start from concept/ref/ART-329/ART-329_ref_map_paper_now.png (1536x1024): put it in the exact middle, x 1056 to 2592, at its original size, and extend only the night sky to the left and right: the same deep indigo-violet night, the same soft clouds lit warm at their edges, the same small gold and white stars, the same painted storybook style, colours and light, continuing naturally from the original's edges with no seam, no visible join, no repeated or mirrored patches, no blur bands. Nothing else in the extension: no second parchment, no frame, no moon, no buildings, no characters, no text, no letters. The parchment itself is not touched at all: same shape, size, position, curled corners and faint swirl patterns, nothing added on it. When done, paste the original 1536x1024 image back over x 1056 to 2592 unchanged, so those pixels are identical to the original. L. Frank Baum's 1900 book, not the 1939 film. {STYLE}
```

### [ART-330] 旅程地图背景，全新 3:2，纸占正中 16:9（总指挥令 N-210，替代 ART-329）
- 高分辨率（2026-11-07，总指挥令：用户的窗口是 4K，1536 宽要放大近 3 倍）：
  - **本地放大版先接**：`concept/ART-330_ui_journey_paper_32_v1_3072.png`，3072×2048，用 Lanczos 放大加轻微锐化（UnsharpMask 半径 2、强度 60%）。构图和原图完全一样，纸的位置把上面的像素数乘 2 即可（撕边 x 336–2740、y 270–1724），0–1 坐标不变。4K 下和直接拉伸比：边缘和旋涡纹略清楚，但加不出新细节，纸面纹理仍偏软。这是画出来的软质感图，看起来不算糊。
  - **定稿：用本地放大版**（2026-11-07）：Codex 回复原生 3072×2048 出不了，所以不再对比，就用 `_v1_3072.png`。
  - **同时请 Codex 出原生高分辨率版**（至少 3072×2048，构图、纸的位置和比例不变）。交来后和本地放大版在 4K 下对比，选一张，写在这里。Codex 的画图工具之前每张都只出 1536×1024，如果出不了，就定用本地版。
- 状态：**通过 v1**（2026-11-07，美术流水线审）：一张空白羊皮纸，四周是夜空。卷边、旋涡纹和夜空颜色都和原来的 UI_MapPaper 一致，纸上没有字。交来的是 1536×1024（不是 2400×1600），比例仍是 3:2，分辨率和原来的地图背景一样。
  - **纸的位置**（在 1536×1024 里量，按像素颜色测）：撕边的一般位置是左 x 168、右 x 1370、上 y 135、下 y 862，纸宽 1202、高 727，约 1.65:1，比 16:9 略高。四个卷角伸得更远，大约到 x 155–1388、y 120–880。纸的中心在 (769, 498)，比整图中心高 14 px。
  - **纸里的 16:9 区域**：x 168–1370、y 151–827（1202×676），按钮和章节圆图放在这块里不会出纸。
  - 换成 0–1 坐标：纸 x 0.109–0.892、y 0.132–0.842；16:9 区域 y 0.147–0.808。
  - 交给 Sonnet 接入。
- 状态：已下单（2026-11-07，美术流水线）。
- 用户原话：「大地图背后的那张背景图片，你让 ChatGPT 生成一版全新的吧，要按照3:2来，但是那个纸只占中间16:9的那一小块。」
- 输入（`concept/ref/ART-330/`）：`_ref_map_page_in_game.jpg` 是现在游戏里的地图页，纸上要放的东西都在这张图里；`_ref_map_paper_style.png` 是现在的地图背景，照它的画风画。
- 输出：`concept/ART-330_ui_journey_paper_32_v1.png`，2400×1600。纸的外框占正中约 1920×1080（x 240–2160，y 260–1340），四周全是夜空。
- 审图：量出纸四条边在图里的像素位置，写进审图结论，交给 Sonnet 接入。

```text
A brand-new journey-map backdrop, 2400x1600 PNG (3:2), no text. In the exact centre lies one old parchment sheet whose outer edge, curled corners included, fills a 16:9 area of about 1920x1080 centred in the picture (about x 240 to 2160, y 260 to 1340). All round it, above, below, left and right, is a deep indigo-violet night sky with soft clouds lit warm at their edges and small gold and white stars. Style, colours and light exactly like concept/ref/ART-330/ART-330_ref_map_paper_style.png: the same warm golden parchment with torn, slightly curled edges and corners, faint pale swirl patterns near the corners, soft cloud stains, the same painted storybook rendering. The paper's surface stays clean and calm: it will carry eight round chapter pictures and the buttons, as in the game screenshot concept/ref/ART-330/ART-330_ref_map_page_in_game.jpg, so nothing drawn on it: no road, no map lines, no pictures, no words, no letters. Only one sheet of paper, nothing cut off at the edges of the picture. L. Frank Baum's 1900 book, not the 1939 film. {STYLE}
```

### [ART-331..334] 第七章做工：倒垃圾和扫地的四件东西（透明底，总指挥审 N-194 后）
- 状态：**331 通过 v1**（2026-11-07，美术流水线审）：旧铁皮桶，两道箍、卷边桶口，画风和铜锅一致。交来 1100×1430 的前后两层加一张完整图。两层叠起来时，后层桶口下沿和前层桶沿之间漏了一条细缝（约 1900 像素，会透出背景）。我在本地修了：用完整图把缝补进后层，再把后层往下延到前层桶沿底下（被前层盖住，看不见），去掉 alpha 低于 30 的雾边，两层用同一比例缩到 1000×1300，所以仍然一像素不差地重合。接入用 `ART-331_ch7_bin_back_v1n.png` 和 `ART-331_ch7_bin_front_v1n.png`，袋子放在两层中间。
- 状态：**332、333、334 通过 v1**（2026-11-07，美术流水线审）：麻袋（土绿褐，绳子扎口，有补丁）、扫帚（木柄、草扎头）、簸箕（旧铁皮、开口朝左、短把手）画风都和铜锅一致。我已在本地归一成 `_v1n.png`：去掉 alpha 低于 30 的雾边（扫帚周围那圈棕色光晕就是它，约 2 万像素），物体 alpha 拉满，按单子的尺寸居中、四边留 3%：麻袋 800×1100、扫帚 600×1600、簸箕 900×1000。第七章接入用 v1n。**331 垃圾桶前后两层还没交。**
- 状态：已下单（2026-11-07，第七章）。审图：美术流水线。
- 用途：总指挥要做工界面不再有纯色方块。背景已换成游戏截图虚化（院子里厨房门口、厨房石板地），桶、袋子、扫帚、簸箕现在是代码画的渐变形状，太简陋，用这四张替换。
- 输入：`concept/ref/ART-331/`：`ART-331_ref_layout_trash.png`、`_layout_sweep.png`（现在的界面，看大小和位置）；`_yard_door.png`、`_kitchen_floor.png`（它们放在什么背景前）；`_style_pot.png`（ART-321 的铜锅，画风、光线、精细度以它为准）。
- 输出（都是透明底 PNG，物体以外全透明，不带影子、不带地面、无文字）：
  - `concept/ART-331_ch7_bin_back_v1.png` 和 `concept/ART-331_ch7_bin_front_v1.png`，各 1000×1300：同一只旧铁皮垃圾桶（两道箍、卷边桶口），**两张同一画布、一像素不差地重合**。back 只画桶口以下的桶内壁和后半圈（暗），front 画桶身正面和桶口前半圈。叠起来就是一只完整的桶，中间能塞进一个袋子。正面平视、稍微俯视，看得到椭圆形桶口。
  - `concept/ART-332_ch7_sack_v1.png`，800×1100：装满灰和碎屑的粗麻布垃圾袋，袋口扎紧打结朝上，鼓鼓的、有褶，颜色暗橄榄绿或土褐色。
  - `concept/ART-333_ch7_broom_v1.png`，600×1600：一把旧扫帚，长木柄，草扎的扫帚头，竖直，扫帚头朝下，从正上方略斜看（它是在地上扫的）。
  - `concept/ART-334_ch7_dustpan_v1.png`，900×1000：一只旧铁皮簸箕，从正上方往下看，开口朝左，后面有短把手。
- 交付后第七章接入 `Art/UI/Chores/`。

```text
Four separate transparent PNGs (alpha), each a single object, no background, no shadow, no ground, no text, in the soft storybook rendering and warm light of the copper pot in concept/ref/ART-331/ART-331_ref_style_pot.png, the same finish and detail, slightly worn, believable, not cartoonish. 1) An old galvanised tin rubbish bin with two raised bands and a rolled rim, seen from the front and a little above so the oval mouth shows; delivered as two pixel-aligned layers on the same 1000x1300 canvas: BACK = only the inside wall and back half of the rim (darker), FRONT = the outside of the bin and the front half of the rim; together they make one bin with room for a sack between them. 2) A full coarse hessian rubbish sack, dull olive or earth brown, tied at the top in a knot pointing up, lumpy with folds, 800x1100. 3) An old broom, long plain wooden handle, bound straw head at the bottom, seen from above at a slight angle as if lying on the floor, upright in the frame, 600x1600. 4) An old tin dustpan seen from straight above, its open edge to the left and a short handle at the back, 900x1000.
```

### [ART-335] 第八章旁白 v3：N8_ByeTin（N-222，去掉屏风）
- 状态：**更正**（2026-11-07，总指挥审）：多萝西穿的是灰褐色平底鞋，不是银鞋。本地只改鞋的颜色（同 N7_Lost 的办法），存为 `concept/ART-335_ch8_byetin_v1n.png`，已同路径覆盖 `N8_ByeTin.png`。
- 状态：**通过 v1**（2026-11-07，美术流水线）：屏风去掉了，换成彩窗和水晶柱的墙；多萝西和铁皮人一点没动，脚约 y 570。已同路径覆盖 `Art/Narration/N8_ByeTin.png`（拿锁、guard 0）。
- 状态：已下单（2026-11-07，美术流水线，总指挥令第十一轮）。
- 输入：`concept/ref/ART-335/`。
- 输出：`concept/ART-335_ch8_byetin_v1.png`，1536×1024。通过后同路径覆盖 `Art/Narration/N8_ByeTin.png`。

```text
Edit concept/ref/ART-335/ART-335_ref_start_ART-316_v2.png and keep everything about Dorothy and the Tin Woodman exactly as they are (pose, faces, clothes, size, position, light). Change only the background: remove the tall gold-framed green folding screen behind them completely. The screen was knocked over long ago, so it must not stand anywhere in the picture, and no panel of it may show. In its place paint the throne room wall exactly as in concept/ref/ART-335/ART-335_ref_room_without_screen.png: green wall with tall stained-glass windows, glowing emerald crystals on pale pedestals, the row of small emerald diamonds, the green and gold floor continuing behind them. 1536x1024, no text, no borders. Layout: faces above y 550, feet above y 670, only floor or ground below y 690, because the caption covers the lower part; head tops below y 90. From L. Frank Baum's 1900 book, not the 1939 film and not any other film: Dorothy has short curly auburn hair gathered at the nape, a blue and white gingham dress and a pink sunbonnet; no bows or ribbons in her hair, no braids, no ruby slippers, no spectacles on anyone. 
```

### [ART-336] 第八章旁白 v3：N8_ByeGlinda（N-222，去掉屏风）
- 状态：**通过 v2**（2026-11-07，美术流水线，放大逐项核）：多萝西赤褐发、粉色遮阳帽、格子裙、白袜加银鞋；葛琳达红长卷发散开、素白长裙；没有屏风；脚约 y 630。已同路径覆盖 `N8_ByeGlinda.png`。
- 状态：**退回 v2**（2026-11-07，总指挥审，撤回之前的“通过”）：多萝西和葛琳达都不像模型。多萝西：头发画成深棕（模型是赤褐色），戴米色贝雷帽（应是粉色遮阳帽），鞋是灰的（应是银鞋）。葛琳达：头发编成了辫子（模型是散开的红长卷发）。v2 以 v1 的房间和构图为底（屏风继续不要），人物照模型重画。输出 `concept/ART-336_ch8_byeglinda_v2.png`。
- 状态：**通过 v1**（2026-11-07，美术流水线）：屏风去掉了；葛琳达仍照模型（红长卷发、素白长裙），脚约 y 625。已同路径覆盖 `Art/Narration/N8_ByeGlinda.png`。
- 状态：已下单（2026-11-07，美术流水线，总指挥令第十一轮）。
- 输入：`concept/ref/ART-336/`。
- 输出：`concept/ART-336_ch8_byeglinda_v1.png`，1536×1024。通过后同路径覆盖 `Art/Narration/N8_ByeGlinda.png`。

```text
Edit concept/ref/ART-336/ART-336_ref_start_ART-318_v2.png and keep Dorothy and Glinda exactly as they are (pose, faces, clothes, size, position, light; Glinda exactly her model, see _ref_glinda_model.jpg: long red curls, a plain pure white long-sleeved gown, no crown, no wand, no pink). Change only the background: remove the tall gold-framed green panels with pointed arches behind them; that is the folding screen, which was knocked over long ago, so no panel of it may stand anywhere in the picture. In its place paint the throne room wall exactly as in concept/ref/ART-336/ART-336_ref_room_without_screen.png: green wall, tall stained-glass windows, glowing emerald crystals on pale pedestals, the row of small emerald diamonds, the green and gold floor continuing behind them. 1536x1024, no text, no borders. Layout: faces above y 550, feet above y 670, only floor or ground below y 690, because the caption covers the lower part; head tops below y 90. From L. Frank Baum's 1900 book, not the 1939 film and not any other film: Dorothy has short curly auburn hair gathered at the nape, a blue and white gingham dress and a pink sunbonnet; no bows or ribbons in her hair, no braids, no ruby slippers, no spectacles on anyone. 
```

### [ART-337] 第八章旁白 v3：N8_TotoUp（N-223，多萝西的脚陷进地里）
- 状态：**通过 v1**（2026-11-07，美术流水线）：多萝西露出白袜和银鞋，鞋底平踩在地板上，有影子；其他人不动，没有屏风；脚约 y 610。已同路径覆盖 `Art/Narration/N8_TotoUp.png`。
- 状态：已下单（2026-11-07，美术流水线，总指挥令第十一轮）。
- 输入：`concept/ref/ART-337/`。
- 输出：`concept/ART-337_ch8_totoup_v1.png`，1536×1024。通过后同路径覆盖 `Art/Narration/N8_TotoUp.png`。

```text
Edit concept/ref/ART-337/ART-337_ref_start_ART-319_v2.png. Keep the room, the light, the Scarecrow, the Tin Woodman, the Lion and Glinda exactly as they are. Fix Dorothy: in the old picture her dress ends at the floor and her feet are not there, so she looks sunk into the floor (see _ref_user_screenshot_feet_sunk.jpg). Redraw her lower half so she stands ON the floor: the hem of her gingham dress ends at mid-calf, below it white stockings and her two silver shoes (bright cool silver metal, clearly not white, not red), both soles flat on the floor, with a soft contact shadow under each shoe. Her size stays about the same; all feet, hers and everyone's, above y 670. No folding screen anywhere in the background. 1536x1024, no text, no borders. Layout: faces above y 550, feet above y 670, only floor or ground below y 690, because the caption covers the lower part; head tops below y 90. From L. Frank Baum's 1900 book, not the 1939 film and not any other film: Dorothy has short curly auburn hair gathered at the nape, a blue and white gingham dress and a pink sunbonnet; no bows or ribbons in her hair, no braids, no ruby slippers, no spectacles on anyone. 
```

### [ART-338] 第八章旁白 v3：N8_HugEm（N-224，两人飘在空中）
- 状态：**通过 v2**（2026-11-07，美术流水线）：三人站在房前的土地上，脚下有影子，脚约 y 565，脸约 y 250；多萝西粉帽、赤褐发、穿袜子（银鞋丢了）。比要求的缩得多一点，但看得清。已同路径覆盖 `N8_HugEm.png`。
- 状态：**退回 v2**（2026-11-07，美术流水线）：v1 站在地上了，影子也对，但人画得太大太低：艾姆的鞋到 y 840、托托到 y 820，都在字幕底下。v2 以 v1 为输入，房子、艾姆、多萝西、托托一起缩小约 25%、往上挪：脚（包括托托和多萝西翘起的脚）全部在 y 640 以上，头顶在 y 110 以下，下面空出来的是院子的土地。其余照 v1 不动。输出 `concept/ART-338_ch8_hugem_v2.png`。
- 状态：已下单（2026-11-07，美术流水线，总指挥令第十一轮）。
- 输入：`concept/ref/ART-338/`。
- 输出：`concept/ART-338_ch8_hugem_v1.png`，1536×1024。通过后同路径覆盖 `Art/Narration/N8_HugEm.png`。

```text
Start from concept/ref/ART-338/ART-338_ref_start_ART-320_v2n.png: keep Aunt Em, Dorothy and Toto exactly as they look (faces, clothes, hair, the hug and the kiss), the evening light and the farmhouse (as in _ref_game_house.png). Fix what is wrong: they hang in the air in front of the house's brick footing instead of standing on the ground (see _ref_user_screenshot_floating.jpg). Set the house further back so that a strip of the dry farmyard shows between the house and them, and stand Aunt Em and Dorothy on that ground, in front of the house: Aunt Em's two shoes flat on the earth, Dorothy on tiptoe in her stockings (she lost her silver shoes) with at least one foot on the earth, a soft shadow on the ground under both of them and under Toto, who jumps about at their feet. The ground they stand on is at y 600 to 670; below it only more farmyard. 1536x1024, no text, no borders. Layout: faces above y 550, feet above y 670, only floor or ground below y 690, because the caption covers the lower part; head tops below y 90. From L. Frank Baum's 1900 book, not the 1939 film and not any other film: Dorothy has short curly auburn hair gathered at the nape, a blue and white gingham dress and a pink sunbonnet; no bows or ribbons in her hair, no braids, no ruby slippers, no spectacles on anyone. 
```

### [ART-339] 第八章旁白 v2：结局 1，稻草人治理翡翠城（N-226，人物照模型）
- 状态：**通过 v1n**（2026-11-07，美术流水线）：人物照模型画对了：稻草人是布袋脸、橙色三角鼻、蓝尖帽；市民绿皮肤、穿朴素的深绿衣服；士兵长绿胡子、高筒帽、背枪；没有屏风。v1 的脚在 y 730，本地整张上移 110 px（下面的地板拉伸补齐），稻草人的靴子约 y 625。`concept/ART-339_ch8_epi_scarecrow_v1n.png` 已同路径覆盖 `N8_Scarecrow.png`。
- 状态：已下单（2026-11-07，美术流水线，总指挥令第十一轮）。
- 输入：`concept/ref/ART-339/`。
- 输出：`concept/ART-339_ch8_epi_scarecrow_v1.png`，1536×1024。通过后同路径覆盖 `Art/Narration/N8_Scarecrow.png`。

```text
The throne room of the Emerald City exactly as in the game screenshot concept/ref/ART-339/ART-339_ref_game_throne_room.png, in the same rendering as the game, a clean sharp high-resolution version of it, no more saturated than the screenshot. No folding screen anywhere (it was knocked over long ago). The Scarecrow sits on the great green throne, proud and kind. He is exactly his model (_ref_Scarecrow_model.png, face _ref_Scarecrow_face.png): a pale cloth sack face with simple painted eyes and mouth and an orange triangle nose, a tall blue pointed hat with a floppy tip tied with rope, straw hair, a blue patched shirt and trousers with straw at the cuffs, rope belt, brown boots; not a human face, no red clown nose. Round him the people of the city cheer, exactly like the models _ref_CitizenM_model.png and _ref_CitizenF_model.png (green-tinged skin, plain dark green Victorian coats, waistcoats, long skirts and bonnets; no big feathered hats, no top hats, no Irish look) and two or three soldiers exactly like _ref_Soldier_model.png (long green beard, green tunic with gold buttons, tall green shako with a gold badge, a rifle on the back; no plumes, no spears). Vary their faces and ages. No Dorothy. Warm, festive. _ref_old_page_wrong.jpg is the old page that got the people wrong. 1536x1024, no text, no borders. Layout: faces above y 550, feet above y 670, only floor or ground below y 690, because the caption covers the lower part; head tops below y 90. Every character must look exactly like their 3D game model in the _model reference renders (N-200): same face, same clothes, same colours, same proportions; do not invent a new look for anyone. 
```

### [ART-340] 第八章旁白 v3：结局 2，铁皮人和温基人（N-227，人物照模型、温基人各不相同、不要城堡）
- 状态：**通过 v2**（2026-11-07，美术流水线）：铁皮人照模型、六个温基人各不相同、没有城堡；缩小往后放了，脚约 y 585，帽顶约 y 175。已同路径覆盖 `N8_Tin.png`。
- 状态：**退回 v2**（2026-11-07，美术流水线）：人物都对了：铁皮人照模型（圆筒身体、漏斗帽、三角鼻），六个温基人各不相同，没有城堡。但人太大：脚到 y 800，漏斗帽顶到 y 90，本地挪不了。v2 以 v1 为输入，所有人不改样子，一起缩到约 75%、整体往后放，脚在 y 640 以上，帽顶在 y 120 以下，前面多出来的是土路和花草。输出 `concept/ART-340_ch8_epi_tin_v2.png`。
- 状态：**重写提示词**（2026-11-07，美术流水线）：上一次生成被 Codex 的安全系统拒绝了，换一版更朴素的说法（去掉小孩，只写成年温基人各不相同），见下面的“ART-340 v1 重写提示词”。
- 状态：已下单（2026-11-07，美术流水线，总指挥令第十一轮）。
- 输入：`concept/ref/ART-340/`。
- 输出：`concept/ART-340_ch8_epi_tin_v1.png`，1536×1024。通过后同路径覆盖 `Art/Narration/N8_Tin.png`。

```text
Sunny yellow country of the West: a dirt road through yellow meadows with flowers and a few trees, warm light, in the same rendering and colours as the old page _ref_old_page_wrong.jpg but without any castle, palace, towers or big buildings anywhere; only open country, trees and sky behind them. The Tin Woodman walks among the Winkies with one hand on his breast where his heart is. He is exactly his model (_ref_TinWoodman_model.png, face _ref_TinWoodman_face.png): a simple cylinder tin body with rivets, a funnel hat with a little ring handle, round bolt ears, a triangular nose, a simple painted smile, plain tube arms and legs with round joints; freshly polished so he shines silver, but the same shape; no armour plates, no human face. The Winkies wear the clothes of their model _ref_Winkie_model.png (yellow patched tunic and trousers, a yellow soft cap, brown shoes), but every Winkie is a different person: different faces, builds and ages: a stout old man, a thin young lad, a woman with grey hair, a small girl, a bald man with a beard, a tall man, a plump woman. No two alike, no crowd of copies. Six to eight of them, glad, gathering round him. No Dorothy. 1536x1024, no text, no borders. Layout: faces above y 550, feet above y 670, only floor or ground below y 690, because the caption covers the lower part; head tops below y 90. Every character must look exactly like their 3D game model in the _model reference renders (N-200): same face, same clothes, same colours, same proportions; do not invent a new look for anyone. 
```

### [ART-341..344] 第七章做工 N-228：四张整屏效果图（先出这四张，审过再出 345–348）
- 状态：346、348 已下单（2026-11-07，第七章说可以下）。
- 状态：345 **并入 350**（2026-11-07）。346（锅污渍贴花、高光）、348（圆点、完成标记）照旧，等第七章说下单再下。342 不出 v2：效果图只定版式，游戏里用的锅是 ART-321/322。
- 状态：343 **通过 v2**（2026-11-07，美术流水线）：灰堆换成枯叶、纸团、碎布、木屑，簸箕开口朝左。四张效果图都定了，345–348 的素材表照它们做（灰堆改由 349，炉膛和火改由 350）。
- 状态：**美术流水线审**（2026-11-07）：341 添柴、342 擦锅、344 倒垃圾通过，交第七章和总指挥定稿。342 的锅和 ART-321 同形：提梁、口沿都一样。**343 退回 v2**：v1 是在 N-230 改单之前画的，地上还是灰堆；按改过的提示词，灰堆换成真垃圾（枯叶、纸团、碎布、木屑），扫帚、簸箕、构图照 v1。输出 `concept/ART-343_ch7_task_sweep_v2.png`。
- 状态：343 改了一处（2026-11-07，美术流水线，N-230）：地上的灰堆换成真的垃圾（枯叶、纸团、碎布、木屑），不要灰色的灰。
- 状态：提示词美术流水线看过（2026-11-07）：可以下；342 加了一句“锅的形状照原图不变”（N-200 两口锅同形）。
- 状态：已写单（2026-11-07，第七章），美术流水线看过提示词后交 Codex。排在 ART-335–340 后面。审图：美术流水线 + 总指挥。
- 用户原话：「那三个女巫做家务的小任务，现在干的完全不行，你要按照 Among Us 里头的质量和水准重新做一遍那三个任务。」「尤其是美术层面，我甚至认为你有必要让 ChatGPT 给你生成一些 assets 图片」
- 设计：`docs/briefs/ch7-chores-n228.md`（总指挥已批）。每张是一件事做到一半时的**整屏目标效果**，之后的素材表（345–348）和界面都照它搭。
- 输入（`concept/ref/ART-341/`）：
  - `_ref_bg_<事>.png`：现在的虚化背景（游戏实景虚化压暗，背景就照它）。
  - `_ref_now_<事>.png`：现在的界面，要替换的就是它。
  - `_ref_style_pot_clean.png`：画风基准（ART-321 铜锅）。
  - 已有物件：`_ref_pot_dirty`、`_ref_rag`、`_ref_broom`、`_ref_dustpan`、`_ref_sack`、`_ref_bin`。
  - `_ref_hearth_sharp.png`：游戏里炉膛的原样。
- 输出：`concept/ART-341_ch7_task_stoke_v1.png`、`ART-342_ch7_task_scrub_v1.png`、`ART-343_ch7_task_sweep_v1.png`、`ART-344_ch7_task_trash_v1.png`，各 1536×1024。
- **共同要求**：
  - 画风同 `concept/ART-321_ch7_pot_clean_v1.png` 和游戏截图：像游戏截图的高清版，没有水彩纸纹、没有描边、没有卡通平涂，饱和度不高过截图。
  - 背景是对应的 `_ref_bg_` 那张，保持虚化、压暗，四角更暗。手上的东西和目标清楚锐利。
  - 图里不写字。顶部 y 0–200 留给标题，只有背景。
  - 底部正中 y 930–990 画一排 3–6 个小圆点（亮的已完成、暗的没完成），表示步数，样式简单温暖（像小铜钉或小琥珀珠），不要科幻 UI。
  - 照 1900 年原著，不照 1939 年电影。

```text
ART-341 (stoke). A full-screen game task screen, 1536x1024, no text. Background: concept/ref/ART-341/ART-341_ref_bg_stoke.png exactly (the Witch's kitchen hearth, blurred and darkened, darker corners). In the middle, sharp and large (about 760 px wide, centred, its base near y 820): the open mouth of the stone hearth seen straight on, as in ART-341_ref_hearth_sharp.png but closer: an iron grate inside, two split logs already lying on it burning with a medium, lively orange flame and a few rising sparks, a soft warm glow spilling out over the hearth stones. Bottom left, sharp: a small pile of split firewood with bark, and one log lifted out of the pile and tilted, floating a little above the pile as if held by an unseen hand, casting a soft shadow below, on its way to the fire. Bottom centre (y 930 to 990): three small round markers in a row, two lit warm amber, one dark. Rendering exactly like concept/ART-321_ch7_pot_clean_v1.png and the game screenshot: a crisp high-resolution version of the game render, soft warm light, no watercolour paper, no outlines, no cartoon flat colour, no more saturated than the screenshot. Leave the top 200 px only background. L. Frank Baum's 1900 book, not the 1939 film.
```

```text
ART-342 (scrub). A full-screen game task screen, 1536x1024, no text. Background: concept/ref/ART-341/ART-341_ref_bg_scrub.png exactly (the kitchen table, blurred and darkened, darker corners). In the middle, large and sharp (about 820 px wide, centred, base near y 860): the copper pot of concept/ref/ART-341/ART-341_ref_pot_dirty.png, its shape, handles, lid rim and proportions exactly as in that image and in ART-341_ref_style_pot_clean.png (the same pot, nothing redesigned), now with six separate, clearly bounded black-brown burnt patches of different sizes on its belly instead of an even grime: two of them already wiped clean, the copper shining there with a small bright star-shaped glint, one half wiped with soft streaky edges, three still dark. The rag of ART-341_ref_rag.png, crumpled, is on the pot over the half-wiped patch, slightly squashed as if pushed, sharp. Bottom centre (y 930 to 990): six small round markers in a row, two lit warm amber, four dark. Rendering exactly like concept/ART-321_ch7_pot_clean_v1.png and the game screenshot: a crisp high-resolution version of the game render, no watercolour paper, no outlines, no cartoon flat colour, no more saturated than the screenshot. Leave the top 200 px only background. L. Frank Baum's 1900 book, not the 1939 film.
```

```text
ART-343 (sweep). A full-screen game task screen, 1536x1024, no text. Background: concept/ref/ART-341/ART-341_ref_bg_sweep.png exactly (the kitchen's stone floor seen from above, blurred and darkened, darker corners). Sharp, on the floor: on the right, the old tin dustpan of ART-341_ref_dustpan.png, its open edge to the left, a little grey ash already inside it; across the left and middle, three small scattered piles of real rubbish (dry fallen leaves, crumpled balls of old paper, a scrap of cloth, wood shavings; no grey ash), each about 120 px across, and a fourth pile being pushed by the broom of ART-341_ref_broom.png (seen from above, bristles on the floor, the handle going up and to the right), a small puff of dust rising where the bristles push. Bottom centre (y 930 to 990): four small round markers, one lit warm amber, three dark. Rendering exactly like concept/ART-321_ch7_pot_clean_v1.png and the game screenshot: crisp, warm, no watercolour paper, no outlines, no cartoon flat colour, no more saturated than the screenshot. Leave the top 200 px only background. L. Frank Baum's 1900 book, not the 1939 film.
```

```text
ART-344 (take out the rubbish). A full-screen game task screen, 1536x1024, no text. Background: concept/ref/ART-341/ART-341_ref_bg_trash.png exactly (the yard outside the kitchen door, blurred and darkened, darker corners). In the middle, sharp: the old galvanised tin bin of ART-341_ref_bin.png standing on the flagstones (base near y 880, about 420 px wide), and the coarse hessian sack of ART-341_ref_sack.png being pulled straight up out of it, half out, its tied neck at the top as if held by an unseen hand, the sack's belly rubbing the rolled rim, a faint scuff of dust at the rim. The sack must be a little narrower than the bin's mouth, clearly inside it. Bottom centre (y 930 to 990): two small round markers, one lit warm amber, one dark. Rendering exactly like concept/ART-321_ch7_pot_clean_v1.png and the game screenshot: crisp, warm, no watercolour paper, no outlines, no cartoon flat colour, no more saturated than the screenshot. Leave the top 200 px only background. L. Frank Baum's 1900 book, not the 1939 film.
```

#### ART-336 v2 提示词

```text
Start from concept/ART-336_ch8_byeglinda_v1.png: keep its room (no folding screen anywhere), camera, light, the pose and the sizes and places of the two figures (Glinda bending to kiss Dorothy on the forehead, Dorothy looking up). Redraw both figures exactly as their 3D game models (N-200). Dorothy, exactly as concept/ref/ART-336/ART-336_ref_dorothy_model.png and as she is drawn in concept/ref/ART-336/ART-336_ref_dorothy_right_in_ART-337.png: auburn (red-brown) curly hair gathered at the nape, not dark brown; a PINK cotton sunbonnet with a brim round her face, not a beige beret; the blue and white gingham dress; white stockings and bright cool SILVER shoes (clearly metal silver, not grey, not white, not red). Glinda, exactly as concept/ref/ART-336/ART-336_ref_glinda_model.jpg: long, loose, rich red curls falling freely over her shoulders and back, NOT braided, no plait; a plain pure white long-sleeved gown with white embroidery at the hem; no crown, no wand, no pink. 1536x1024, no text, no borders. Faces above y 550, feet above y 670, head tops below y 90. From L. Frank Baum's 1900 book, not the 1939 film.
```

#### ART-340 v1 重写提示词

```text
A sunny storybook illustration, 1536x1024, no text, no borders. A dirt road through yellow meadows with wild flowers and a few leafy trees, blue sky with soft clouds; open countryside only, no castle, no palace, no towers, no large buildings. In the middle of the road walks the Tin Woodman, a friendly man made of tin, exactly like the 3D model in concept/ref/ART-340/ART-340_ref_TinWoodman_model.png and _ref_TinWoodman_face.png: a plain cylinder body with rivets, a funnel-shaped hat with a small ring on top, round bolt ears, a small triangular nose, a simple painted smile, plain tube arms and legs with round joints, polished bright silver. He holds one hand over his chest and smiles. Around him six cheerful Winkie villagers walk with him and wave, all dressed like the model in _ref_Winkie_model.png (yellow patched tunic and trousers, a soft yellow cap, brown shoes), but each one clearly a different adult: an old man with a white beard, a tall thin young man, a grey-haired woman, a stout middle-aged man, a young woman with curly dark hair, a bald man with spectacles-free round face. Different faces, heights and builds; no two alike. Warm golden light, the same rendering and colours as _ref_old_page_wrong.jpg (only the people and the background change). Layout: faces above y 550, all feet above y 670, only road and grass below y 690, head tops below y 90. From L. Frank Baum's 1900 book, not the 1939 film.
```

### [ART-349] 第七章做工：扫地的垃圾素材表（N-230，取代灰堆）
- 状态：**通过 v1**（2026-11-07，美术流水线）：枯叶 4 种、纸团 3 个、碎布 2 块、苹果核、橙皮、木屑 2 堆、断枝，都是真东西。两根现代弯头吸管（1900 年没有）不用，切的时候去掉了。本地去掉了 alpha 30 以下的雾（`ART-349_ch7_sweep_rubbish_v1n.png`），切成 14 块：`concept/ART-349_pieces/rubbish_01..14.png`。交第七章。
- 状态：已下单（2026-11-07，美术流水线，总指挥令第十二轮）。排在 ART-340、341–344 后面。
- 原话：用户：「那个扫垃圾可以把那些垃圾，像是实际的枯叶子啊、纸团啊或者其他垃圾，不要再现在这样灰色的了。」
- 输入（`concept/ref/ART-349/`）：`_ref_floor_bg.png` 是扫地界面的地面（俯视的石板），`_ref_screen_now.png` 是现在的界面（灰点要换掉），`_ref_broom.png` 是扫帚。
- 输出：`concept/ART-349_ch7_sweep_rubbish_v1.png`，1536×1024，透明底。通过后本地切开，交第七章。

```text
A transparent PNG asset sheet (real alpha, nothing but the items on it, no floor, no shadow plate, no frame, no text, no labels), 1536x1024. Every item is separate, with at least 64 px of empty transparent space round each so they can be cut apart locally; edges clean, no faint haze of half-transparent pixels round them (a soft contact shadow under an item is not wanted either; the game adds its own). Rubbish swept up from the floor of an old castle kitchen in the Winkie country, all seen from straight above as it lies on stone flags (top-down, like the floor in concept/ref/ART-349/ART-349_ref_floor_bg.png), each about 90 to 160 px across: four different dry fallen leaves (a brown oak leaf, a curled yellow leaf, a small reddish leaf, a crumpled dark leaf); three crumpled balls of old paper (off-white, one with faded ink lines, no readable letters); two small torn scraps of cloth (faded yellow and grey); one apple core and one curl of orange peel; two small heaps of wood shavings and splinters; one broken twig; a few loose straws. Nothing grey and shapeless; every piece reads at a glance at its size. Rendering exactly like concept/ART-321_ch7_pot_clean_v1.png and the game: a crisp high-resolution version of the game's soft 3D render, warm light from the upper left, no watercolour paper, no outlines, no cartoon flat colour, no more saturated than the game. L. Frank Baum's 1900 book, not the 1939 film.
```

### [ART-350] 第七章做工：添柴用的火炉正面 2D 图，火分四档（N-231）
- 状态：**通过 v1**（2026-11-07，美术流水线）：没生火的炉膛正面（铜锅照 ART-321），四档火（余烬、小、中、旺），三根各不相同的带皮劈柴。去雾门槛用 12（保住火焰的软边），`ART-350_ch7_stove_v1n.png`，切成 8 块：`concept/ART-350_pieces/stove_01..08.png`（01 炉膛，02 小火，03 余烬，04 中火，05 旺火，06–08 柴）。交第七章。
- 状态：加了三根柴（2026-11-07，第七章要的）：ART-345 并入这张，左下三根各不相同的带皮劈柴，各自分开 64 px。
- 状态：已下单（2026-11-07，美术流水线，总指挥令第十二轮）。排在 ART-340、341–344 后面。
- 原话：用户：「那个天（添）火的话，中间可以有一个，就把火炉的那个 2D 形象放在中间。」
- 输入（`concept/ref/ART-350/`）：`_ref_hearth_in_game.png` 是游戏里的炉膛（石头炉口、吊锅、柴），`_ref_screen_now.png` 是现在的添柴界面。
- 输出：`concept/ART-350_ch7_stove_v1.png`，1536×1024，透明底。通过后本地切开，交第七章。

```text
Two things in one 1536x1024 transparent PNG (real alpha, no background, no text), with at least 64 px of empty space between them. LEFT, about 760 px wide: the Witch's kitchen hearth seen straight on from the front, as in concept/ref/ART-350/ART-350_ref_hearth_in_game.png: an open stone fireplace with a sandstone surround, an iron grate inside with two split logs lying on it, the copper pot of concept/ART-321_ch7_pot_clean_v1.png hanging above on its iron hook; the fire is OUT (cold logs, a little grey ash), and the inside of the fireplace is dark. RIGHT, stacked one above the other, four separate flames on their own (no logs, no grate), each to sit on those logs, the same width as the logs (about 300 px): 1 embers only, a low red glow with a few sparks; 2 a small fire; 3 a medium lively fire; 4 a big roaring fire with many rising sparks. BOTTOM LEFT, below the hearth, three separate split logs of firewood with bark, each different (one thick, one thin, one knotty), each about 260 px long, lying flat, at least 64 px apart from each other and from everything else. Flames warm orange and yellow, soft at the edges but with no wide haze of half-transparent pixels round them. Rendering exactly like concept/ART-321_ch7_pot_clean_v1.png and the game: a crisp high-resolution version of the game's soft 3D render, warm light from the upper left, no watercolour paper, no outlines, no cartoon flat colour, no more saturated than the game. L. Frank Baum's 1900 book, not the 1939 film.
```

### [ART-351] 字图：第二天 / The Next Day（N-241）
- 状态：**通过 v1**（2026-11-07，美术流水线）：字写对了，翡翠加金边，和“回家 / Home Again”一套。去掉 alpha 8 以下的雾（保住外发光）、裁到字，缩到中文 1300×428、英文 1500×381：`concept/lettering/LT_next_day_zh.png`、`_en.png`。已拿锁放进 `Assets/_Project/Art/UI/Lettering/`。
- 状态：第八章（2026-11-07）：通过后放 `Assets/_Project/Art/UI/Lettering/LT_next_day_zh.png`、`LT_next_day_en.png`；黑底居中、按原图 0.6 倍显示。
- 状态：已下单（2026-11-07，美术流水线，总指挥令第十二轮）。排在 ART-340、341–344 后面。
- 原话：总指挥：照那种旁白卡（时间跳转卡）的味道，画我们自己的字图，不照搬任何现成的卡；和章节字图同一套。
- 输入（`concept/ref/ART-351/`）：`_ref_style_ch_name_8_zh.png`、`_ref_style_ch_name_8_en.png` 是章节字图“回家 / Home Again”，照它的字形做法和质感。
- 输出：`concept/lettering/LT_next_day_zh_v1.png`、`LT_next_day_en_v1.png`（透明底）。通过后改名去掉 `_v1`，交第八章接入。

```text
Two lettering images, each a transparent PNG (real alpha, no background), the words alone, in exactly the style of our chapter-title lettering concept/ref/ART-351/ART-351_ref_style_ch_name_8_zh.png and _en.png: faceted emerald-green letters with a thin gold edge and a soft gold rim light, the same weight and finish. 1) Chinese 「第二天」, three characters, about 1300x420 px. 2) English "The Next Day", one line, about 1500x360 px. A storybook time-jump title card feeling: a little playful and bouncy (letters set slightly up and down, a gentle tilt, a few tiny sparkles at the ends), but our own lettering, not copied from any cartoon. Spelling exactly as given, nothing else written. Save as concept/lettering/LT_next_day_zh_v1.png and concept/lettering/LT_next_day_en_v1.png.
```

### [ART-352] 第七章旁白：飞猴来了（N7_MonkeysCome，N-238）
- 状态：**通过 v1**（2026-11-07，美术流水线）：N7_Lost 那片草原；多萝西戴金帽（金圆顶、红宝石），银鞋，赤褐发；飞猴照模型，猴王跪着；四个伙伴和托托都在。脚约 y 550。已拿锁放进 `Assets/_Project/Art/Narration/N7_MonkeysCome.png`。
- 状态：已下单（2026-11-07，美术流水线，第七章要的）。排在 340、341–344 后面，和 349–351 同一批。
- 输入（`concept/ref/ART-352/`）：地方照 `_ref_place_N7_Lost.png`，画风照 `_ref_style_N7_Smith.png`；人物照 `_ref_cast.png`；金帽照 `_ref_dorothy_golden_cap.png`；飞猴照 `_ref_WingedMonkey_model.png`（Tripo 模型渲染）。
- 输出：`concept/ART-352_ch7_monkeys_come_v1.png`，1536×1024。通过后放 `Art/Narration/N7_MonkeysCome.png`，告诉第七章重建。

```text
Same place, light, colours and rendering as concept/ref/ART-352/ART-352_ref_place_N7_Lost.png and _ref_style_N7_Smith.png (a crisp high-resolution version of the game render, no more saturated than them). Every character exactly like their 3D game model (N-200): Dorothy, Toto, the Scarecrow, the Tin Woodman and the Cowardly Lion as in _ref_cast.png; Dorothy has auburn curly hair gathered at the nape, the blue and white gingham dress, white stockings and bright silver shoes, and on her head the Golden Cap exactly as in _ref_dorothy_golden_cap.png (a gold dome set with red jewels and a band of red and white stones, a gold feather ornament; magical, never a baseball cap or peaked cap); no pink bonnet in this picture. The Winged Monkeys exactly like _ref_WingedMonkey_model.png: slim brown monkeys with pale bellies, spiky brown hair, cheeky faces, big cream feathered wings, long tails, no clothes. 1536x1024, no text, no borders. Layout: faces above y 550, feet above y 670, only grass or sky below y 690, head tops and wing tips below y 90. From L. Frank Baum's 1900 book, not the 1939 film. The yellow prairie of N7_Lost. Dorothy has put on the Golden Cap and spoken the charm; with a great chattering and flapping of wings a band of Winged Monkeys lands round the little party. The King of the Winged Monkeys, the same monkey but bigger and a little older, bows low before Dorothy. Toto at her feet, the Scarecrow, the Tin Woodman and the Lion close by, astonished. Six to eight monkeys in all, some still landing with wings spread. 
```

### [ART-353] 第七章旁白：飞往翡翠城（N7_Fly，N-238）
- 状态：**通过 v2**（2026-11-08，美术流水线）：每人只出现一次（稻草人一只猴抬，多萝西抱托托两只，铁皮人两只，狮子两只），远处翡翠城；脚约 y 410。已拿锁放进 `Narration/N7_Fly.png`。
- 状态：**退回 v2**（2026-11-07，美术流水线）：画面好，但狮子和铁皮人各画了两个（左右各一）。v2 以 v1 为输入，每个人只出现一次：中间两只猴抬多萝西（抱托托）照 v1 不动；左边一只猴抬稻草人；左下两只猴一起抬铁皮人；右边两只猴一起抬狮子；删掉多出来的那只狮子和那个铁皮人。输出 `concept/ART-353_ch7_fly_v2.png`。
- 状态：已下单（2026-11-07，美术流水线，第七章要的）。排在 340、341–344 后面，和 349–351 同一批。
- 输入（`concept/ref/ART-353/`）：地方照 `_ref_place_N7_Lost.png`，画风照 `_ref_style_N7_Smith.png`；人物照 `_ref_cast.png`；金帽照 `_ref_dorothy_golden_cap.png`；飞猴照 `_ref_WingedMonkey_model.png`（Tripo 模型渲染）。
- 输出：`concept/ART-353_ch7_fly_v1.png`，1536×1024。通过后放 `Art/Narration/N7_Fly.png`，告诉第七章重建。

```text
Same place, light, colours and rendering as concept/ref/ART-353/ART-353_ref_place_N7_Lost.png and _ref_style_N7_Smith.png (a crisp high-resolution version of the game render, no more saturated than them). Every character exactly like their 3D game model (N-200): Dorothy, Toto, the Scarecrow, the Tin Woodman and the Cowardly Lion as in _ref_cast.png; Dorothy has auburn curly hair gathered at the nape, the blue and white gingham dress, white stockings and bright silver shoes, and on her head the Golden Cap exactly as in _ref_dorothy_golden_cap.png (a gold dome set with red jewels and a band of red and white stones, a gold feather ornament; magical, never a baseball cap or peaked cap); no pink bonnet in this picture. The Winged Monkeys exactly like _ref_WingedMonkey_model.png: slim brown monkeys with pale bellies, spiky brown hair, cheeky faces, big cream feathered wings, long tails, no clothes. 1536x1024, no text, no borders. Layout: faces above y 550, feet above y 670, only grass or sky below y 690, head tops and wing tips below y 90. From L. Frank Baum's 1900 book, not the 1939 film. High in the sky over the yellow prairie, afternoon light: the Winged Monkeys carry the travellers to the Emerald City. Two monkeys hold Dorothy between them by her arms, and she holds Toto tight; one monkey carries the Scarecrow, two the Tin Woodman, and two more together carry the Cowardly Lion, who looks anxious. Far ahead on the horizon, the green glow of the Emerald City. The group fills the upper and middle picture; below y 690 only the prairie far beneath. 
```

### [ART-354] 第八章旁白：敲三下鞋跟（N8_Heels，N-246）
- 状态：**通过 v4**（2026-11-08，美术流水线）：电影式粉裙葛琳达去掉了，白裙葛琳达在；多萝西赤褐发、粉遮阳帽、格子裙、银鞋，闭眼抱托托，鞋上有银光；脚约 y 485；没有屏风。（v3 把白裙葛琳达也弄丢了，不用。）已拿锁放进 `Narration/N8_Heels.png`，第八章重建。
- 状态：**退回 v2**（2026-11-07，美术流水线）：多萝西、托托、银光、王座厅都对，但葛琳达旁边多画了一个电影式的粉裙、金发、王冠、魔杖的人，必须去掉（原著不照 1939 电影）。另外多萝西的鞋到 y 680，要整体略缩小上移，脚在 y 650 以上。v2 以 v1 为输入，其余不动。输出 `concept/ART-354_ch8_heels_v2.png`。
- 状态：第八章（2026-11-07）：字幕键 `ch8_page_heels`，原著 XXIII（She clapped the heels of her shoes together three times…）。放 `Assets/_Project/Art/Narration/N8_Heels.png`，第八章重建。
- 状态：已下单（2026-11-07，美术流水线，总指挥令，用户确认缺这张）。
- 输入（`concept/ref/ART-354/`）：`_ref_dorothy_toto_room.png`（ART-337，多萝西抱托托、房间、光线都对）、`_ref_dorothy_close.png`（ART-336 v2，多萝西近一点的样子）、`_ref_room_no_screen.png`（没有屏风的王座厅）。
- 输出：`concept/ART-354_ch8_heels_v1.png`，1536×1024。通过后放 `Art/Narration/N8_Heels.png`，交第八章接入。

```text
The Emerald City's throne room exactly as in concept/ref/ART-354/ART-354_ref_room_no_screen.png and _ref_dorothy_toto_room.png: same green and gold room, same light and colours, the same crisp rendering as those pages (a high-resolution version of the game render). No folding screen anywhere (it was knocked over long ago). Dorothy, exactly as in those pages and her 3D model: auburn curly hair gathered at the nape, a PINK cotton sunbonnet, the blue and white gingham dress, white stockings and bright cool SILVER shoes. She holds Toto, the little black dog, tight in her arms, shuts her eyes, and clicks the heels of her silver shoes together; this is the moment of the third click: her heels touch, and a soft silver shimmer of light rises from the shoes, a few small silver sparkles in the air round her feet. Seen from the side and a little in front, so both shoes and the click are clearly visible. A little way behind her, small and softly lit, the Scarecrow, the Tin Woodman, the Lion and Glinda watch (as in _ref_dorothy_toto_room.png). 1536x1024, no text, no borders. Layout: faces above y 550, feet above y 670, only floor below y 690, head tops below y 90. From L. Frank Baum's 1900 book, not the 1939 film: silver shoes, never red.
```

### [ART-355] 第八章：N8_Shoes 往上连续扩图，接满天星空（N-250，共 5 张：355a–355e）
- 状态：**355f v2 通过并拼好**（2026-11-08，美术流水线）：越往上星越密，有柔光亮星，银河往上延续，仍是安静的深蓝，顶上中间只有细星。长图 1536×4280，最下面 1024 px 仍和 N8_Shoes 一模一样。已拿锁同路径覆盖 `N8_Shoes_Tall.png`（导入 1536×4280，NPOT None，Max 8192）。缩略图 `docs/reviews/round12/N8_Shoes_Tall_preview.jpg`。
- 状态：总指挥审长图（2026-11-08）：接缝、渐暗、N8_Shoes 对齐都好；但用户要镜头“移到星星里头”，顶上几乎全黑、星太稀，没有进入星空的感觉。**355f 出 v2**：只加星，见“ART-355f v2 提示词”。
- 状态：355e、355f **拼进去了**（2026-11-08，美术流水线）。长图 1536×4140，6 张，五处接缝放大看不出来，越往上越暗，最上面一屏是暗夜细星，能放字。为了让最下面 1024 px 和 N8_Shoes 一模一样，`N8_Shoes.png` 换成了长图最下面那一屏（只有最上面 300 行天空换成了拼接过渡后的同一片天，平均差 5.7，下面逐像素不变），存为 `concept/ART-355_ch8_N8_Shoes_matched.png`。放进 Assets 等用户退出 Play。
- 状态：355b v2、355c、355d **拼进去了**（2026-11-08，美术流水线）：355c/d 是在旧 355b v1 上画的，但对齐后在天空里 300 px 软过渡，三处接缝放大看都看不出来；一张比一张暗（晚霞 → 紫 → 深蓝 → 近黑的深蓝）。长图现在 1536×2952。星星还稀，355e 下单：满天星，最上面一屏留给致谢。
- 状态：355a **通过**（2026-11-07，美术流水线）：Codex 没有逐像素复制下沿，是重画的，所以本地对齐后在天空里 300 px 软过渡拼接（`_wip/n85/stitch_up.py`），接缝看不出来。目前长图 1536×1608：`concept/ART-355_ch8_shoes_to_stars_long.png`。355b 已下单，底图是长图最上面一屏 `ref/ART-355/ART-355_ref_top_so_far_b.png`。
- 状态：第八章（2026-11-07）：拼好的长图放 `Assets/_Project/Art/Narration/N8_Shoes_Tall.png`，最下面 1024 px 和 N8_Shoes 一模一样；最上面一屏留空（只有星空，不放亮星团、银河中心），给致谢的字。5 张拼完约 1536×4440。
- 状态：已下单 355a（2026-11-07，美术流水线，总指挥令）。一张一张来：每张交了我先审、在本地拼好，再下下一张，下一张拿上一张作参考。
- 用户原话：「让 ChatGPT 向上扩图，并且要告诉他要连扩很多张。」用途：最后一张旁白图（N8_Shoes，沙漠里只剩银鞋）消失时镜头一路往上移到星空，接致谢。
- 做法：每张都是 1536×1024。**下面 1/3（y 683–1024）要和上一张的上面 1/3（y 0–341）一模一样**，用来拼接；上面 2/3 是往上续画的新天空。天空从 N8_Shoes 的晚霞，一张比一张更晚、更暗：355a 晚霞上空变成淡紫，355b 暮色深蓝、头几颗星，355c 夜空渐深、星星多起来，355d 深夜、银河淡淡出现，355e 满天星，最上面是深蓝近黑的夜空和最亮的星。不画地面、不画人、不画月亮、不写字。颜色和画法跟 N8_Shoes 的天空一样，不要突然变风格。
- 输入：355a 用 `concept/ref/ART-355/ART-355_ref_N8_Shoes_start.png`；之后每张用前一张的输出。
- 输出：`concept/ART-355a_ch8_sky_up_v1.png`，以后依次 355b … 355e。拼好的长图：`concept/ART-355_ch8_shoes_to_stars_long.png`（1536 宽），交总指挥和第八章。

```text
This is image 1 of 5 in a series that extends one picture straight upwards, image by image, so a camera can rise from the desert into a starry night. 1536x1024, no text, no borders. The BOTTOM third of this image (y 683 to 1024) must be an exact copy of the TOP third (y 0 to 341) of concept/ref/ART-355/ART-355_ref_N8_Shoes_start.png, pixel for pixel, so the two join with no seam. Above it, paint the sky that continues upwards from there: the same evening sky, the same soft clouds and colours and the same rendering, growing a little higher and darker towards the top, from the warm sunset glow into a soft violet; the first one or two faint stars near the very top. No ground, no people, no moon, no birds, no text. From L. Frank Baum's 1900 book, not the 1939 film.
```

### [ART-346] 第七章做工：擦锅的焦斑贴花和擦净闪光（N-228）
- 状态：**通过 v1**（2026-11-08，美术流水线）：六块各不相同的焦黑油污贴花和一个四角星闪光。去掉 alpha 20 以下的雾，切开：`concept/ART-346_pieces/stain_01..06.png`、`glint.png`。glint 已拿锁换掉 `UI/Chores/Task/T_Task_Glint.png`（原来是从效果图裁的占位）；六块贴花交第七章接入（还没有槽位）。
- 状态：已下单（2026-11-07，美术流水线，第七章要的）。
- 输入（`concept/ref/ART-346/`）：`_ref_pot_clean.png`（ART-321，贴花要叠在这口锅上）、`_ref_pot_dirty.png`（ART-322，焦黑和油渍的颜色照它）、`_ref_mockup_scrub.png`（ART-342 效果图）。
- 输出：`concept/ART-346_ch7_pot_stains_v1.png`，1536×1024，透明底。通过后本地切开交第七章。

```text
A transparent PNG (real alpha, nothing but the items, no background, no frame, no text, no labels), 1536x1024. Every item separate, with at least 64 px of empty transparent space round each; clean edges, no faint haze of half-transparent pixels. Six separate burnt stain decals, each to be laid over the belly of the copper pot in concept/ref/ART-346/ART-346_ref_pot_clean.png (so they must look painted on curved copper seen from the front, flat to the viewer, no perspective of their own): black-brown burnt grime and greasy brown soot in exactly the colours of _ref_pot_dirty.png, each a different blotchy shape and size (from about 120 to 260 px across), with soft, irregular, slightly speckled edges that fade into transparency over a few pixels only, and a little copper showing through near their edges. No pot, only the stains. Plus, separately, one bright four-pointed star glint with a soft warm white glow (about 140 px), like the glints on the clean copper in _ref_mockup_scrub.png. Rendering exactly like concept/ART-321_ch7_pot_clean_v1.png: a crisp high-resolution version of the game's soft 3D render, warm light from the upper left, no watercolour paper, no outlines, no cartoon flat colour. 
```

### [ART-348] 第七章做工：铜进度珠（亮、暗）和“完成”标记（N-228）
- 状态：**通过 v1**（2026-11-08，美术流水线）：亮铜珠、暗铜珠、“完成”铜章（勾，金边，无字）。切开：`concept/ART-348_pieces/bead_lit.png`、`bead_dark.png`、`task_done.png`。亮、暗两颗已拿锁换掉 `T_Task_BeadLit/BeadDark.png`；完成铜章交第七章接入。
- 状态：已下单（2026-11-07，美术流水线，第七章要的）。
- 输入（`concept/ref/ART-348/`）：四张效果图 `_ref_mockup_*.png`，底部那排铜珠的样子照它们。
- 输出：`concept/ART-348_ch7_task_beads_v1.png`，1536×1024，透明底。通过后本地切开交第七章。

```text
A transparent PNG (real alpha, nothing but the items, no background, no frame, no text, no labels), 1536x1024. Every item separate, with at least 64 px of empty transparent space round each; clean edges, no faint haze of half-transparent pixels. Small UI pieces for a storybook game's chore screens, in the style of the row of copper beads at the bottom of the mock-ups in concept/ref/ART-348/: 1) one round copper bead LIT: polished warm copper glowing amber from within, a soft warm halo, about 96 px; 2) the same bead DARK: unlit dull dark copper, no glow, same size and shape; 3) a 'done' mark, about 360 px wide, no letters or words: a round polished copper medallion with a raised check mark in its middle, a thin gold rim and a few small warm sparkles round it. Rendering exactly like concept/ART-321_ch7_pot_clean_v1.png: a crisp high-resolution version of the game's soft 3D render, warm light from the upper left, no watercolour paper, no outlines, no cartoon flat colour. 
```

#### ART-355b 提示词（连续扩图第 2 张）

```text
This is image 2 of 5 in a series that extends one picture straight upwards, so a camera can rise from a desert sunset into a starry night. 1536x1024, no text, no borders. Start from concept/ref/ART-355/ART-355_ref_top_so_far_b.png: the BOTTOM third of the new image (y 683 to 1024) continues exactly from the TOP third (y 0 to 341) of that image, the same sky, clouds and colours, so they can be joined. Above it, keep painting the sky upwards and make it clearly DARKER going up: from that violet into deep twilight blue, the wispy clouds thinning out and fading away, more small stars appearing, a few brighter ones. The top of the image is a deep evening blue, darker than anything below it. No ground, no moon, no people, no text. Same rendering as the reference.
```

#### ART-355e 提示词（连续扩图第 5 张）

```text
This is image 5 in a series that extends one picture straight upwards, so a camera can rise from a desert sunset into a starry night and end on the closing credits. 1536x1024, no text, no borders. Start from concept/ref/ART-355/ART-355_ref_top_so_far_e.png: the BOTTOM third of the new image (y 683 to 1024) continues exactly from the TOP third (y 0 to 341) of that image, the same deep blue night sky, so they can be joined. Above it the sky becomes the full starry night: deep navy turning almost black at the top, MANY stars, small and large, some softly twinkling, the faint band of the Milky Way crossing diagonally through the middle of the image, a few very bright stars. The top third (y 0 to 340) stays calm and even (dark sky and fine small stars only, no bright clusters, no Milky Way core) because the credits will be written over it. No ground, no moon, no clouds, no people, no text. Same rendering as the reference.
```

### [ART-356] 字图：感谢游玩 / Thank You for Playing（结尾星空顶上，总指挥令）
- 状态：**撤单**（2026-11-08，用户决定 N-251：「取消这个感谢游玩的下单，我这些字直接用打字打出来就 OK 了。」）。不画，已经画了的也不用。
- 状态：已下单（2026-11-08，美术流水线）。致谢名单用 UI 字体，不出字图。
- 输入（`concept/ref/ART-356/`）：`_ref_style_home_again_en.png`、`_ref_style_next_day_zh/en.png`（同一套翡翠金边），`_ref_starry_top.png`（字要放在这片星空上）。
- 输出：`concept/lettering/LT_thanks_zh_v1.png`、`LT_thanks_en_v1.png`，透明底。通过后裁好、缩到中文约 1300 宽、英文约 1500 宽，放 `Assets/_Project/Art/UI/Lettering/LT_thanks_zh.png`、`_en.png`，交第八章。

```text
Two lettering images, each a transparent PNG (real alpha, no background), the words alone, in exactly the style of our title lettering concept/ref/ART-356/ART-356_ref_style_home_again_en.png and _ref_style_next_day_zh.png / _en.png: faceted emerald-green letters with a thin gold edge and a soft gold rim light, the same weight and finish. 1) Chinese 「感谢游玩」, four characters in one line, about 1700x440 px. 2) English "Thank You for Playing", one line, about 2000x380 px. Calm and warm rather than bouncy: the words sit level, a few tiny gold sparkles at the ends. They will be shown over a dark starry night sky (_ref_starry_top.png), so keep a soft gold glow round the letters that reads on dark blue, but no wide haze. Spelling exactly as given, nothing else written. Save as concept/lettering/LT_thanks_zh_v1.png and concept/lettering/LT_thanks_en_v1.png.
```

#### ART-355f v2 提示词（最上面一张，只加星）

```text
Edit concept/ref/ART-355/ART-355_ref_355f_v1.png and keep its size (1536x1024), its deep calm navy-to-near-black sky and the faint Milky Way exactly where they are; the BOTTOM third (y 683 to 1024) stays as it is, so it still joins the image below. Add stars so that the camera, rising into this picture, feels it is entering the starry night: going UP the image the stars get denser and denser; many sizes and brightnesses, from fine dust-like points to clear stars; a few (six to ten) bright stars with a soft round glow and small gentle rays, spread out; continue the faint Milky Way band upwards from the middle as a soft pale veil of tiny stars. In the top third keep a calm area in the middle (about x 350 to 1190, y 120 to 420) with only fine small stars, no bright ones, because the words of the credits go there. The whole sky stays a quiet deep blue: no purple or pink nebula clouds, no poster-like colour, no moon, no shooting stars, no text. Output concept/ART-355f_ch8_sky_up_v2.png.
```

### [ART-357] 字图：主界面英文副标题 Follow the Yellow Brick Road（N-257，用户点名重做）
- 状态：**通过**（2026-11-08）：两行版去雾后进 Assets（0bdc145b），Sonnet 接入（f04c2508）。
- 状态：已下单（2026-11-08，美术流水线）。**为什么要字图**（按 2026-11-08“普通字用打字”规则说明）：这是游戏主标题下的副标题，是标题的一部分，用户原话「现在这个字和上面的 The Wizard of Oz 那种比较花体的……艺术字风格太不一样了，有必要重新写一个」。
- 输入（`concept/ref/ART-357/`）：`_ref_title_style.png`（主标题 The Wizard of Oz，照它的字形和质感）、`_ref_old_subtitle_do_not_copy.png`（现在的副标题，字形太方太粗，不要照它）、`_ref_menu_layout.jpg`（主界面，副标题在主标题正下方）。
- 输出：`concept/lettering/LT_menu_subtitle_en_2line_v1.png`（两行，主推）和 `LT_menu_subtitle_en_1line_v1.png`（一行），透明底。通过后裁边放 `Assets/_Project/Art/UI/Lettering/LT_menu_subtitle_en.png`，交 Sonnet 接入（两行要改副标题框的高度）。

```text
Lettering for the subtitle under our game title, two transparent PNGs (real alpha, no background), the words alone. Style: EXACTLY the same hand as the title concept/ref/ART-357/ART-357_ref_title_style.png ("The Wizard of Oz"): the same decorative calligraphic letterforms with sharp wedge serifs, curled swash terminals and little spiral flourishes, the same faceted emerald-green fill with light and dark facets, the same thin gold outline. It must look like it was written by the same letterer on the same day. Do NOT copy the old subtitle concept/ref/ART-357/ART-357_ref_old_subtitle_do_not_copy.png (its blocky, heavy slab letters are what we are replacing). The subtitle is quieter than the title: lighter strokes, fewer and smaller swashes than "Wizard", capitals with a modest flourish, lower-case letters clean and readable; keep good letter spacing and even word spacing. Words exactly: Follow the Yellow Brick Road (capital F, Y, B, R; "the" lower case). 1) Two lines, centred on one axis: line 1 "Follow the", line 2 "Yellow Brick Road", both lines the same letter height (cap height about 150 px), line spacing so swashes nearly but never touch, about 1900x520 px canvas. Save concept/lettering/LT_menu_subtitle_en_2line_v1.png. 2) The same words in one line, cap height about 150 px, about 2600x300 px. Save concept/lettering/LT_menu_subtitle_en_1line_v1.png. Nothing else written, no sparkles, no shadow box, no background. It sits over a bright golden sky and green meadow (concept/ref/ART-357/ART-357_ref_menu_layout.jpg), so the gold outline must stay clear and continuous. If the full phrase is refused by the image tool, make "Follow the" and "Yellow Brick Road" as two separate images in the same style and size and I will set them together.
```

### [ART-358] 第八章旁白：敲三下鞋跟 重画（N8_Heels，N-259）
- 状态：**v3 通过**（2026-11-08，美术流水线），已放 `Assets/_Project/Art/Narration/N8_Heels.png`。
- 状态：**v2 改一处出 v3**（2026-11-08，美术流水线）：地面、同一地面线、身高、无屏风、葛琳达拿金帽、银鞋碰跟都对。只有多萝西粉帽顶上多了一个金色小王冠装饰（金帽的影子），要去掉。v3 以 v2 为底只改这一处，输出 `concept/ART-358_ch8_heels_v3.png`。v1 脚太低，不用。
- 状态：已下单（2026-11-08，美术流水线）。用户：「完全不合格，地板都是错的，多罗西一杆站在稍微靠前点的地方，而且他怎么比其他人长得都要大」。v4 的地板是反光的深绿色大理石，游戏里不是；多萝西站到前面，看着比铁皮人和葛琳达都高。
- 输入（`concept/ref/ART-358/`）：`_ref_lineup_true_sizes.png`（编辑器里拍的王座厅，五个角色按模型真实大小站在同一条地面线上，2026-11-08）、`_ref_floor_and_room.png`（同一个厅、同样的地面，旁白页的画法）、`_ref_dorothy_toto.png`、`_ref_dorothy_close.png`（多萝西和托托的样子）、`_ref_WRONG_do_not_copy.webp`（被否的 v4，别照它）。
- **补充（2026-11-08，总指挥）**：对照图 `_ref_lineup_true_sizes.png` 只用来看地面和身高。图里有两处不要照抄：① 多萝西头上那个金色的帽子不要画，她只戴粉色遮阳帽，金帽拿在葛琳达手里；② 右边立着的屏风不要画，屏风早就倒了。
- 输出：`concept/ART-358_ch8_heels_v1.png`，1536×1024。通过后放 `Art/Narration/N8_Heels.png`（替换）。

```text
Redraw the page of Dorothy clicking her heels, 1536x1024, no text, no borders. The room and the floor must be EXACTLY the Emerald City throne room of our game as in concept/ref/ART-358/ART-358_ref_lineup_true_sizes.png and _ref_floor_and_room.png: a matte deep-green floor of large square tiles divided by thin gold lines, a small glowing pale-green square gem set in the middle of each tile, the gold compass-star and gold arcs inlaid in the floor, the green walls with tall pointed stained-glass windows, the glowing crystal lamps on cream pedestals, the throne on its round dais. NOT the floor of concept/ref/ART-358/ART-358_ref_WRONG_do_not_copy.webp (that glossy mirror-like dark floor with reflections is wrong). No folding screen anywhere. Same crisp rendering and colours as _ref_floor_and_room.png. SIZES AND PLACES, the main point: all five stand on ONE floor line, at the same distance from us, side by side in a row, exactly like _ref_lineup_true_sizes.png, with their feet at the same height in the picture. Dorothy is a twelve-year-old child: true sizes as in that lineup: she is clearly SHORTER than the Tin Woodman and than Glinda (her head reaches about Glinda's shoulder and the Tin Woodman's chest), about as tall as the Scarecrow's shoulders, and the Lion's head is about level with hers. She does NOT step forward and is NOT bigger than the others. Order from left: the Scarecrow, the Tin Woodman, the Lion, Dorothy (a little right of centre), Glinda; Dorothy has a little space round her. Dorothy, as in _ref_dorothy_toto.png and _ref_dorothy_close.png and her 3D model: auburn curly hair, a PINK cotton sunbonnet, the blue and white gingham dress, white stockings, bright cool SILVER shoes. She holds Toto, the little black dog, tight in her arms, eyes shut, and clicks the heels of her silver shoes together: the third click, heels touching, a soft silver shimmer and a few small silver sparkles round her feet; seen from the front and a little to the side so the click shows. The others watch her, kind and a little sad: the Scarecrow and Tin Woodman as in the lineup, the Lion (sitting or standing) as in the lineup, Glinda in her pure white gown with long red curly hair, holding the Golden Cap, as in the lineup. No other people. Camera at about a grown-up's chest height, level, as in the lineup, all five full length. Layout: faces above y 550, feet above y 670, only floor below y 690, head tops below y 90. From L. Frank Baum's 1900 book, not the 1939 film: silver shoes, never red; no pink film witch. Output concept/ART-358_ch8_heels_v1.png.
```

#### ART-358 v3 提示词（只去掉帽上的金饰）

```text
Edit concept/ref/ART-358/ART-358_ref_v2_base.png and keep everything exactly as it is (size 1536x1024, the room, the floor, all five figures, their places, sizes, poses, light and colours), with ONE change: on top of Dorothy's pink sunbonnet there is a small gold crown-like ornament with jewels; remove it completely, so her bonnet is plain soft pink cotton all over, no gold, no jewels, no badge, no brooch, no ribbon on top. The Golden Cap belongs only in Glinda's hands. Output concept/ART-358_ch8_heels_v3.png.
```

### [ART-359] X 长文头图（主界面的画加标题，对外宣传用）
- 状态：**A v2、B v2 通过**（2026-11-10，美术流水线），等用户在晨报里选。量过：A 字在 x 423–1264、y 170–364，B 在 x 547–1319、y 173–579，都在中间 60%×80% 之内，5:2 裁切上边留 34 px 以上；拼写逐字对，只有 @ycdjry；400 px 缩图大标题读得清。2400 宽版本由 Claude 用 Lanczos 加轻度锐化放大，字不虚，不用重排：`concept/promo/ART-359_cover_A_v2_2400.png`、`_B_v2_2400.png`。对照图 `docs/reviews/art-359/sheet_*_v2*.jpg`。
- 总指挥补充（2026-11-10）：A 的配色和层次很好，v2 保持，只把字块整体缩小约 12%、下移到 5:2 裁切内，@ycdjry 再小一点。放大不用 AI 重绘字：定稿放大后字发虚，就放大无字底图，由 Claude 用相近的可商用衬线字排版，配色照 A。A、B 都合格后放晨报让用户选。
- 状态：**A、B 退回出 v2；无字底图通过**（2026-11-10，美术流水线，第 1 次退回）。拼写、@ycdjry、人物、银鞋都对。问题在裁切：画面是 1672×941，安全区为 x 334–1337、y 94–846，5:2 裁切只留 y 136–805。A 的大标题到 x 1412、副标题到 x 1379，超出中间 60%；第一行顶到 5:2 的裁切边。B 的第一行在 y 78–110，5:2 裁切后整行没了，也超出中间 80%；另外多加了金线和星形装饰（工单没有，不要）。对照图：`docs/reviews/art-359/sheet_A_v1.jpg`、`sheet_B_v1.jpg`。尺寸 1672 宽低于 2400，Codex 说工具出不了，定稿时由 Claude 放大。
- 状态：已下单（2026-11-09，总指挥）。**为什么要字图**（按“普通字用打字”规则说明）：这是对外封面，标题的字形、位置和撞色就是设计本身，用户点名要 GPT 出。同时要一张不带字的底图，万一拼写有错，由 Claude 用真字体排版。
- 用户原话：「我的 X 文章还需要一张头图……就是我绿野仙踪主界面那个画，然后背景上还要写一些字，比方说 The Ultimate Guide of 什么什么什么之类的。注意这些字的字体位置以及撞色设计，设计审美要高。」
- 比例：X 没有查到官方规格，来源互相矛盾，所以**按 5:2 出，所有文字和三位主角都放在中间 16:9 的安全区内**，被裁成 16:9 也不坏。最终要不小于 2400×960。工具出不了 5:2 就出 16:9，上下 15% 不放重要内容，裁切归 Claude。
- 输入：`concept/ref/ART-359/ART-359_ref_menu_painting.png`（主界面的画，唯一的画面依据）。
- 输出（透明度不需要，PNG）：`concept/promo/ART-359_cover_A_v1.png`（亮天空）、`ART-359_cover_B_v1.png`（暮色）、`ART-359_cover_plate_v1.png`（A 的画面，完全不带字）。
- 文字逐字照抄，拼写是硬性验收：主标题 **THE ULTIMATE GUIDE TO** 和 **Directing an AI Game Studio**；副标题 **How a team of Claude sessions built a 3D Wizard of Oz**；署名 **@ycdjry**。不要别的字。不许出现其他账户名、邮箱或水印。

- **2026-11-09 追加（用户：不同设备会裁切）：** 所有文字必须在画面水平中间 60%、垂直中间 80% 之内；四位主角在中间 16:9 之内，翡翠城尽量也在。验收时做一张裁切对照图：5:2、16:9、1.91:1 居中裁，和手机宽度约 400 像素的缩图，文字不能被切，缩图上大标题要读得清。

#### ART-359 提示词：共同部分

```text
Extend and recompose the attached painting concept/ref/ART-359/ART-359_ref_menu_painting.png into a wide 5:2 panoramic banner (at least 2400x960; if 5:2 is impossible, 16:9 with nothing important in the top and bottom 15%). This is the cover of a long-form article, so it must read at thumbnail size.

Keep the painting itself, do not redraw it in another style: same soft storybook 3D look, same colours, same light. Keep the four travellers exactly as they are, seen from behind, walking hand in hand on the yellow brick road: the Cowardly Lion, the Scarecrow in his blue hat, Dorothy with auburn hair, blue gingham dress and silver shoes, the Tin Woodman with his axe. Keep the Emerald City glowing on the far right horizon. Never add red shoes or anything from the 1939 film. Do not add new characters.

Composition: extend the sky and the rolling hills sideways. The travellers stand in the lower left, their whole figures visible and inside the central 16:9 area. The Emerald City stays right of centre, also inside that area. The open sky above and between them is the quiet space for the words. Keep the area behind the words simple, soft and free of detail.

Words, spelled exactly, nothing else anywhere in the image:
Line 1, small and widely letterspaced capitals: THE ULTIMATE GUIDE TO
Line 2, the large headline: Directing an AI Game Studio
Line 3, small: How a team of Claude sessions built a 3D Wizard of Oz
Small signature at the bottom right of the text block: @ycdjry

Typography: an elegant high-contrast old-style serif headline with the feel of a beautifully set classic book cover, refined and modern, generous spacing, perfect kerning, optical alignment. Line 1 and line 3 in a quiet matching serif or humanist sans. Left-aligned text block, set in the sky above the road, with clear hierarchy and plenty of air, never touching the characters or the city. This image will be cropped differently on phones, desktops and feeds: keep every word inside the central 60% of the width and the central 80% of the height, and keep the headline large enough to read on a phone at about 400 pixels wide. Flat crisp type, printed on the image: no 3D lettering, no glow, no outline, no drop shadow, no ribbon, no plate behind the words, no fantasy or storybook novelty font. Quality of a top design studio poster.
```

#### 版本 A：亮天空，墨蓝字配罂粟红

```text
Colour for the words, version A: keep the bright peach and gold evening sky. The headline in deep ink indigo (about #14213D, picked up from the shadows of the Scarecrow's hat). "AI Game Studio" in poppy red (about #C8322B) as the one striking accent against the warm sky and the emerald city. Line 1 and line 3 in the same ink indigo. Output concept/promo/ART-359_cover_A_v1.png.
```

#### 版本 B：暮色，奶白字配金色

```text
Colour for the words, version B: the same scene a little later, the top of the sky deepened to a rich twilight indigo that falls gently into the gold horizon, the Emerald City glowing stronger. The travellers and the road stay warmly lit and clearly readable. The headline in warm cream (about #FFF4DC). "AI Game Studio" in the yellow-brick gold of the road (about #F5C542). Line 1 and line 3 in soft cream. Output concept/promo/ART-359_cover_B_v1.png.
```

#### 版本 C：不带字的底图

```text
Exactly the picture of version A with no words, letters, signature or marks of any kind. Output concept/promo/ART-359_cover_plate_v1.png.
```

#### ART-359 v2 提示词（只挪字，画面不动）

```text
A) Edit concept/ref/ART-359/ART-359_ref_plate_v1.png and keep the picture exactly as it is, same size 1672x941. Set these words on it, spelled exactly, nothing else: THE ULTIMATE GUIDE TO / Directing an AI Game Studio / How a team of Claude sessions built a 3D Wizard of Oz / @ycdjry. HARD LIMITS in pixels: every letter of every line inside x 370 to 1300 and y 165 to 440; the block centred on x 835; the headline about 915 px wide (about 12% smaller than in cover_A_v1, same type, same colours, same hierarchy as v1); the third line about 860 px wide and still clearly readable when the image is 400 px wide; @ycdjry clearly smaller than the third line so it does not compete with it. Stay clear of the Emerald City's spire and of the Scarecrow's hat. Same type as before: elegant high-contrast old-style serif, flat, no glow, outline, shadow or plate. Colours: ink indigo about #14213D, with "AI Game Studio" in poppy red about #C8322B. Output concept/promo/ART-359_cover_A_v2.png.

B) Edit concept/ref/ART-359/ART-359_ref_B_v1.png and keep the picture exactly as it is, same size 1672x941, the travellers, road, city and twilight sky unchanged. Remove all the words, the gold lines and the small star ornaments, and remove the dark glow behind the words so the sky is natural. Set the same four lines again, spelled exactly, with no ornaments of any kind. HARD LIMITS in pixels: every letter inside x 540 to 1270 and y 165 to 620; the block centred on x 905 so it clears the tree and the city. Headline on two lines ("Directing an" / "AI Game Studio"), the third line may also take two lines. Flat type: no glow, outline or shadow. Colours: headline warm cream about #FFF4DC, "AI Game Studio" yellow-brick gold about #F5C542, the other lines soft cream. Output concept/promo/ART-359_cover_B_v2.png.
```

### [ART-360] 宣传片片尾字图：网址、署名、账号（2026-11-10，宣传片会话；用户直接要求）
- 状态（2026-11-10，宣传片）：1–3 通过，本地清底雾、裁边成 `_v2`（`D:\GameDev\_wip\showreel\clean_lettering.py`，仓库副本在 `docs/promo/showreel/`），已用进中文版片尾；4、5（英文版）待出。
- 为什么要字图（按 11-08「普通文字不出图」的规矩说明）：用户看过片尾后的原话：「你不需要修改，直接把这个任务拿去给 ChatGPT 生成图片就好。」片尾就是游戏的标题页，这三行要和旁边的「绿野仙踪」「开始旅程」「黄砖路之旅」字图站在一起，用 UI 字体打出来的版本在亮天空上发灰，像贴上去的。
- 用途：只用于宣传片片尾（中文版）。标题页上「开始旅程」的位置先显示网址；第三小节后网址和「黄砖路之旅」淡出，换成署名和账号两行。英文版以后另下单（用户会给英文账号）。
- 参考：`concept/ref/ART-360/`
  - `ART-360_ref_style_start_en.png`：英文「Start」，**网址和账号照它的字形和质感**（翡翠刻面、细金边、楔形衬线和小卷尾）。
  - `ART-360_ref_style_subtitle_zh.png`、`ART-360_ref_style_start_zh.png`：中文「黄砖路之旅」「开始旅程」，**署名照它**。
  - `ART-360_ref_style_title_en.png`：标题字，只看风格，不要照搬花饰的量。
  - `ART-360_ref_endcard_now.png`：片尾现在的样子（右侧一列：绿野仙踪 / 黄砖路之旅 / 开始旅程），背景是亮金色天空和草地。
- 文字（逐字照抄，拼写错就退回）：
  1. `wizofoz.cc`（全小写，中间一个点）
  2. 「雷霆俊叶」（四个字）
  3. `@leitingjunye`（全小写）（用户 2026-11-10 确认是公开的中文账号，TEAM §9）
- 英文版片尾（用户 2026-11-10 追加：「告诉Gpt要做 Jerry @ycdjry」）：
  4. `Jerry`（首字母大写，其余小写）
  5. `@ycdjry`（全小写）
- 输出（透明底 PNG，真 alpha，只有字）：`concept/lettering/LT_promo_link_v1.png`、`LT_promo_name_zh_v1.png`、`LT_promo_handle_v1.png`、`LT_promo_name_en_v1.png`、`LT_promo_handle_en_v1.png`，高 256 px，四边各留 16 px 空，宽度随字。
- 版式由我来排：署名和账号两行会挨得近一些，署名放在比「黄砖路之旅」稍低的位置。所以这里只要单行的字，不要排版。
- 提示词：

```
Five lettering images for the end card of our game's trailer, each a transparent PNG (real alpha, no background), the words alone, height 256 px with 16 px clear on every side, width following the words. Style: EXACTLY the same lettering as our menu buttons concept/ref/ART-360/ART-360_ref_style_start_en.png ("Start") for the Latin text, and concept/ref/ART-360/ART-360_ref_style_subtitle_zh.png / ART-360_ref_style_start_zh.png for the Chinese: faceted emerald-green letters with light and dark facets, a thin continuous gold outline, the same weight, wedge serifs and small curled terminals as "Start". It must look like the same letterer made all of them. Restrained: no extra swashes, no sparkles, no shadow box. They sit over a bright golden sky and green meadow (concept/ref/ART-360/ART-360_ref_endcard_now.png), so the gold outline must stay clear and continuous. Words exactly, nothing else written:
1) wizofoz.cc  (all lower case, one dot between "wizofoz" and "cc"; the dot is a clear round emerald dot with the same gold edge). Save concept/lettering/LT_promo_link_v1.png
2) 雷霆俊叶  (four Chinese characters, one line, the same hand as 黄砖路之旅). Save concept/lettering/LT_promo_name_zh_v1.png
3) @leitingjunye  (all lower case, the @ in the same emerald and gold). Save concept/lettering/LT_promo_handle_v1.png
4) Jerry  (capital J, the rest lower case, the same hand as "Start"). Save concept/lettering/LT_promo_name_en_v1.png
5) @ycdjry  (all lower case, the @ in the same emerald and gold). Save concept/lettering/LT_promo_handle_en_v1.png
```
