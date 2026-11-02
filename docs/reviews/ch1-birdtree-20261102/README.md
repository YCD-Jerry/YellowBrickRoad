# 第一章鸟树候选（2026-11-02）

用户试玩反馈（转自总指挥）：鸟看不见，树不好看，要比较高、形状好看、有一根明显横枝的树，三只鸟站在枝上。用户选了 B（Tree_6），已换进游戏，见文末「选定以后」。

- `survey_all.png`：现成 CC0 阔叶树总览，全部缩放到 8.5 m、同一角度。第 1–10 棵是 Quaternius Stylized Nature MegaKit（Common 1–5、Twisted 1–5），第 11–20 棵是 Quaternius Textured LowPoly Trees（Tree_1–10）。
- `candidates.png`：4 棵候选种在第一章场景的同一位置（11, -3.5）。每行左边是全景（小屋、多萝西、女巫和芒奇金人的固定站位），右边是多萝西身后的视角。从上到下：A Tree_9、B Tree_6、C Tree_5、D MegaKit CommonTree_2。

| 候选 | 来源 | 许可 | 面数 | 高 | 横枝高度 / 长度 | 说明 |
|---|---|---|---|---|---|---|
| A Tree_9 | Textured LowPoly Trees（工程里已有） | CC0 | 1,276 | 8 m | 约 5 m / 4.4 m | 横枝长，但偏高，要抬头更多 |
| B Tree_6 | 同上 | CC0 | 1,496 | 8 m | 3.9 m / 3.4 m | 一根低而平的长枝，背后是天空，最清楚（推荐） |
| C Tree_5 | 同上 | CC0 | 1,856 | 8 m | 约 5.5 m / 3.9 m | 左右对称，横枝细而高 |
| D CommonTree_2 | Stylized Nature MegaKit（`D:\GameDev\_dl\megakit`，免费 Standard 版） | CC0 | 5,648 | 8.6 m | 3.9 m / 1.8 m | 树形最好，但侧枝短且上弯，站不下三只鸟 |

图里的鸟脚已经按树枝顶面放好（脚距 0.000 m），但鸟还要放大，这版视角也还要调。

Textured Trees 的叶子是透明裁剪面片，远处可能闪，选定后要给它做不透明远景或控制距离。

没有试玩。

## 选定以后

- `final_view.png`：多萝西抬头看鸟时的视角，三只鸟都在天空里。按游戏里的相机算法在编辑模式下模拟，不是试玩录屏。
- `final_wide.png`：和用户截图差不多的角度，看站位。
- `final_turned.png`：她转身以后。
- `final_birds.png`：鸟脚和树枝的特写。
- `final_shoes.png`：银鞋离墙的位置。
- `final_lod_0_model.png`、`final_lod_1_shell.png`：同一机位的近景模型和远景外壳。

固定位置：树 (11, -3.5)，多萝西 (8, -9)，女巫 (5.4, -8.4)，三个芒奇金人 (5.9, -9.6)、(4.6, -6.9)、(5.7, -5.9)，托托 (9.1, -9.6)。只有在多萝西的固定点 1 m 内才能触发，触发后画面淡出一下，把她放到固定点。

远景：约 48 m 以外换成不透明外壳（`SourceArt/blender/build/bird_tree_far.py`），这段距离由 LOD 设置和 lodBias 2 算出，没有在游戏里测过闪烁。48 m 以内仍是透明裁剪的叶片。

核对脚本在 `D:\GameDev\_eval\ch1_meeting_check.cs`。没有试玩。
