# 多萝西的家 v2（Tripo 输入）

输入：`input/front、back、left、right.png`（ART-231，定稿 2026-11-04）。材质定调：`concept/ART-219_house_concept_v1.png`。

**视图方向（按站位说，上传时对应到 Tripo 的槽位，不要只看文件名）：**
- `front`：站在门外看，门在画面正中。
- `back`：站在后墙外看，烟囱在画面左边。
- `left`：站在门外时左手边的山墙，后墙在画面左，台阶在画面右。
- `right`：另一面山墙，后墙在画面右，台阶在画面左。

**步骤（用户登录 Tripo Studio 后）：** HD Model H3.1 多视图 → 上传四张（Claude 用 file_upload，不点上传按钮）→ 先看白模，六个方向检查门洞和窗洞是不是打通 → 再贴图，Remove Lighting 开，PBR 开，4K → 下载 FBX/GLB 放 `SourceArt/tripo/dorothy_house_v2/`。

**白模验收：** 门洞净宽 1.2 m、顶离地 2.40 m；窗 1.0 × 0.8 m、窗台 1.10 m、窗心往后墙偏 0.3 m；外墙面 7.2 × 6.2 m。只凹不通就先报数字，由总指挥决定。

门板不走 Tripo：方盒子（1.23 × 2.17 × 0.06 m）贴 `concept/ART-232_door_leaf_v1_outside.png` 和 `ART-232_door_leaf_v2_inside.png`，裁到门板矩形。接入清单在 `ART_QUEUE.md` 的 ART-232 之后。
