# 序章免费现成音频 · 交接 v1

2026-10-25。按用户要求从素材网站下载现有免费版本，不自行创作或运行音乐/音效生成脚本。

已下载14个原始文件（含5个素材压缩包），合计36,933,538字节（约35.2 MiB）。解包后共有471个音频文件（包含包内整包试听Preview，不是471种序章专用音效），全部通过FFmpeg完整解码检查；逐文件散列、时长、采样率和声道见[inventory_v1.csv](inventory_v1.csv)。这只是技术完整性检查，**未通过听觉验收，未导入Unity**。

## 先听三首音乐

| 曲目 | 时长 | 初筛用途 | 说明 |
|---|---|---|---|
| [Mystical Piano](music/mystical_piano/Mystical%20Piano.Wav) · Indieteur | 98.19秒 | 开场/空中/入睡候选 | 作者标注平静、冥想，并建议截至95秒回到开头循环；尚未裁切或验证接缝 |
| [A Simple Trifle](music/simple_trifle/ASimpleTrifle_0.ogg) · jestar | 24.12秒 | 玩耍候选 | 作者定位儿童钢琴主题；比原60–90秒需求短，循环是否可用待听审 |
| [Dark Forest Theme](music/dark_forest/GameMusic_ForestTheme_24_0.mp3) · cynicmusic | 93.06秒 | 起风时备用候选 | 作者描述为阴郁、吉他和弦乐；可能太暗，未定为最终配乐 |

## 素材包

- `unpacked/kenney_impact/`：130条，草地/木地板脚步、木头/软物/金属碰撞。
- `unpacked/kenney_interface/`：100条，界面点击等。
- `unpacked/kenney_rpg/`：52个音频文件（含整包预览），门、布料、翻书、木响、金属扣等。
- `unpacked/rpg80/`：80条，翻页、物品/木头/金属等；怪物与武器类不列入序章候选。
- `unpacked/wood_metal/`：100条，木门、吱声、金属结构等。
- `sfx/`：2条一分钟现成风声、4条零散拟音（含1条狗叫）。风声作者明确为PureData合成素材，并非野外录音。

## Claude接入入口

[场景对应表](scene_selection_v1.md)覆盖AUD-001全部6个音乐编号与31个环境/音效/UI编号，列出66个不同的现成文件候选。JSON版见[scene_selection_v1.json](scene_selection_v1.json)，其中空files或“缺专用素材”表示仍缺，不代表成品已经交付。

先听少量候选并确定材质，再做Unity导入、随机变体、事件触发与音量调整。原音频保持原采样率/声道，不为凑48kHz而重采样；最终Web压缩和3D单声道设置由Claude统一决定。互动仍用F。不要导入整包预览、武器/怪物素材或整个源库。

目前关键缺口：专用升空音乐、小狗爪步/打滑/担心叫声、柔和颜色风铃；木门、布料和碰撞虽有近似候选，也需听审后取舍。3首音乐不等于6段统一动机的最终配乐。用户明确选择现成资源，此次未运行`audio/gen_ch0_audio.py`。

[来源与许可](SOURCE_LICENSES_v1.md)记录10个原始来源页，所选来源均列CC0；压缩包内许可原样保留。两个manifest记录14次下载的URL、作者、许可与SHA256。[技术检查](verification_v1.json)无解码错误。

[Over the Rainbow候选](OVER_THE_RAINBOW_candidates_v1.md)单独列出保留主旋律的器乐演奏方向与授权入口；尚未取得明确免费游戏许可，未下载歌曲或导入工程。
