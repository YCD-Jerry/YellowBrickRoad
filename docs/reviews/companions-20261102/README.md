# 同伴跟随的数据检查（G-8，2026-11-02 到 03）

菜单 `YBR/Check/Companions (open scene)`，代码 `Scripts/Editor/CompanionChecks.cs`。编辑模式，不进 Play。

- `report_all_chapters.txt`：七章最终结果。第三章的树干在内存里加宽，模拟重建后的样子；其余章的场景已经带着新树干。
- `report_ch2.txt`、`report_ch2_before_trunks.txt`：第二章早先的两次结果，新指标加入之前。

模拟只沿路径拐点走，没有 NavMeshAgent 的避让和动画；"她"随机走到 12–37 m 外的地方，60% 时间在跑，所以"在后"偏高，也比真实玩家更爱钻树林。

报告里列出的"没有碰撞体"（石头、灌木、椅子、柱子等）归各章自己处理。

错误记录：第一轮把已经重建过的第四、五章又加宽了一次，报告显示人几乎走不通，是误报。先读场景里树干的真实半径，才查出来。
