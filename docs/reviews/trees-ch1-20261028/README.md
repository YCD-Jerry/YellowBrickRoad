# 第一章四种树（ART-188，2026-10-28 晚）

**流程：**Tripo 高精度模型 H3.1，用 GPT 正面图单图生成（4K、去光照、PBR、三角面 40k），每棵 55 积分，共 220。然后用 `SourceArt/blender/build/tripo_tree_lod.py` 出三档 LOD。原件和 Tripo 截图在 `SourceArt/tripo/tree_*/`。

| 树 | 高 | 宽 × 深 | LOD0 / LOD1 / LOD2 三角面（LOD1、LOD2 为面片） |
|---|---|---|---|
| SM_Tree_Fruit（红果大树，ART-136 里鸟落的那棵） | 5.5 m | 6.3 × 5.2 m | 7600 / 12 / 8 |
| SM_Tree_Round（圆冠阔叶树） | 8.0 m | 6.9 × 6.2 m | 7600 / 12 / 8 |
| SM_Tree_Birch（白桦） | 8.9 m | 5.9 × 5.4 m | 7600 / 12 / 8 |
| SM_Tree_Pine（松） | 10.0 m | 6.8 × 5.6 m | 7600 / 12 / 8 |

- **原点：**树干底部中心，取最低 5% 高度内的点算中心，所以树冠歪也不会把原点带偏。脚踩在 y = 0。
- **LOD（2026-10-28 晚改）：**LOD0 是在 Tripo 原网格上减面到 7600 三角。LOD1 和 LOD2 起初也是减面，第一章反馈"叶子碎成一片片、树冠化成一团"，已改成面片（billboard）：在 Blender 里用平光、透明背景，从正面和侧面各渲一张树，拼成 `T_Tree_<名>_Billboard.png`（左半是正面、右半是侧面，2048 × 1024），贴在交叉面片上。LOD1 是三片（60° 间隔），LOD2 是两片（90°），双面。
- **面片材质（第一章接线时请照设）：**URP Lit，贴 `T_Tree_<名>_Billboard.png`，开 Alpha Clipping，阈值 0.5，Render Face 选 Both，Smoothness 约 0.05。贴图的 Alpha Is Transparency 请勾上。面片已经带了贴图本身的颜色，远处看会比近处有光照的 LOD0 稍亮一点，属于正常。
- **贴图：**`T_Tree_<名>_BaseColor.png` 和 `_Normal.png`（法线贴图已设好）。
- **碰撞：**模型不带碰撞体，按项目规矩树干要实心：接线时请第一章在树干位置放胶囊碰撞体，树冠不放。
- **高度：**ART-188 单子没写高度，以上是按 ART-136 总览图估的，场景里可以整体缩放。

截图 `SM_Tree_<名>_lods.png`：从左到右依次是同一机位的 LOD0、LOD1、LOD2，最后一张是 LOD1 转 45°（三片交叉，从斜角看也成形）。
