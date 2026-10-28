# 序章音效第二批：来源和许可（2026-10-29，美术流水线）

按 `docs/chapters/ch0_asset_needs.md` 第二节，把还停在合成占位或代用素材上的编号换成 CC0 录音。构建脚本：`SourceArt/audio/swap_free_sfx_v2.py`。它沿用第一批 `swap_free_sfx.py` 的做法：文件名保持原编号，响度对齐被替换的占位，环境声首尾等功率交叉淡化成循环。

| 编号 | 用了什么 | 来源 | 作者 | 许可 |
|---|---|---|---|---|
| SFX-09 床底下 a/b | 狗爪在木地板上的两段 0.8 s，低通 2.8 kHz，听起来像在床板下面 | [Skittering Dog](https://freesound.org/people/sittingmonkeyanim/sounds/199919/)（Freesound 官方高品质试听 MP3，没登录拿不到原始 WAV） | sittingmonkeyanim | CC0 1.0 |
| SFX-20 托托打滑 | 同一段录音里最密的 0.6 s 滑步 | 同上 | sittingmonkeyanim | CC0 1.0 |
| SFX-16 房子离地 | 树干吱嘎声放慢 1.33 倍（低约 5 个半音），叠一声地板吱嘎，共 3.6 s | [Tree Creaking](https://opengameart.org/node/132362)、[Various Sound Effects](https://opengameart.org/node/143670) 里的 floor_creak2 | AntumDeluge（原始素材 Department64）、laleksic | CC0 1.0 |
| SFX-25 颜色透出 a/b | 风铃里两段 1.6 s 的乐句，整体升高八度让它更像玻璃，只滤掉最高频 | [Wind Chimes](https://opengameart.org/node/97378) loop 1 | pmiller | CC0 1.0 |
| UI-02 提示出现 | Kenney Interface 的 glass_002，截成 0.1 s | 第一批已下载的 Kenney Interface 包（`free_assets_20261025`） | Kenney | CC0 1.0 |
| AMB-03 室外龙卷风 | 第一批的风声 wind1，下面垫同一段风降低八度、低通 180 Hz 的低频旋涡层，每 7 s 起伏一次，共 40 s 循环 | `free_assets_20261025/sfx/wind`（来源见那里的 SOURCE_LICENSES） | — | CC0 1.0 |

**没换的：**SFX-06 爪步、SFX-07 叫声、SFX-08 呜咽，第一批已经是 CC0 的小狗录音（见 `free_assets_20261025/README_v2.md`），这次不动。

**还要听审：**我只能用数字检查（时长、响度、峰值、频谱重心），听不了。几个要注意的地方：
- 风铃原素材是调低的金属管风铃，升高八度后仍然偏金属，不是真玻璃；
- 房子吱嘎声里有不少空白；
- 龙卷风低频层是用同一段风声做的，不是真的旋涡录音。
这几处如果不合适，需要 Freesound 账号下载原始无损文件，或者另找素材。
