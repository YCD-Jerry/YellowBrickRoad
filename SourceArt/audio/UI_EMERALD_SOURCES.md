# UI-EMERALD：得到翡翠的奖励声（2026-11-06，音效会话，N-182）

清亮、温和的玻璃叮一声，带一点闪光，1.4 秒，三个变体（`UI-EMERALD_a/b/c`，音高差一点，连得几颗不重复）。不是游戏机“升级”音。文件在 `Assets/_Project/Audio/Ch0/`（全局 UI 声都放这里，所有场景都读）。构建脚本：`SourceArt/audio/gen_ui_emerald.py`。**没人听过**，只查过数字：长度 1.4 秒，响度约 -22 LUFS，峰值 -6 dBFS，尾巴平滑衰减。

做法：Kenney Interface Sounds（CC0）的 glass_001、glass_002 做两下叮（后一下高五度、晚 0.13 秒），glass_004 高通后做闪光，下面垫两根很轻的正弦泛音让叮声多响一会儿。

| 原料 | 作者 | 许可 |
|---|---|---|
| glass_001、glass_002、glass_004（Interface Sounds） | Kenney | CC0（https://kenney.nl/assets/interface-sounds） |

用法：`AudioDirector.PlayFlat("UI-EMERALD", 0.6f)`，按前缀随机选变体。新 clip 要场景重建后才进 `AudioDirector.m_Clips`。
