# 第七章声音：编号、来源、许可（2026-11-05，音效会话）

第一轮，全部来自现成录音（CC0 为主，少数 CC BY 3.0 已标出）。构建脚本：`SourceArt/audio/gen_ch7_audio.py`（原料用 `dl_ch7.py` 下载到 `free_assets_ch7/`，不入库）。文件在 `Assets/_Project/Audio/Ch7/`，`AudioArt.Clips()` 读该目录，章节重建后进 `AudioDirector.m_Clips`。**没有人听过**，我只用数字查过（长度、峰值、响度）；做法是裁切、变调、叠层、加回声，不是原样用。

用法：`AudioDirector.PlayAt("SFX-90", 位置, 音量)` 或 `PlayFlat`，按编号前缀随机选一个变体、不连放同一个；循环和音乐用 `AudioDirector` 现有的环境音和 `PlayMusic("MUS-70_wasteland", 淡入秒)`。

| 编号 | 内容 | 变体 | 原料（许可） |
|---|---|---|---|
| SFX-90 wolf_howl | 狼嚎，远处带回声 | 3 | 80 CC0 creature SFX（Chasersgaming）的 howl、Wolf Monster Sound（CC0），降调加回声 |
| SFX-91 wolf_snarl | 狼的低吼和扑咬 | 4 | 80 CC0 creature SFX 的 grunt、barking，降调，低通 |
| SFX-92 crow_caw | 乌鸦叫 | 5 | Crow caw（Snabisch，CC0）、Crow（CC0），变调 |
| SFX-93 bee_swarm | 蜂群嗡嗡，约 3 秒可循环 | 2 | Single Bee sound（CC BY 3.0，要署名）叠七层 |
| SFX-94 spear_drop | 长矛掉地 | 3 | Kenney Impact Sounds（CC0）的金属和木头撞击 |
| SFX-95 monkey_wings | 飞猴翅膀扇动 | 3 | Large Wings Flap（michaelvanham，CC0）、Dragon Flap（CC0） |
| SFX-96 monkey_screech | 飞猴尖叫 | 4 | Bat screeches（CC0）降调、Evil Screech 1（2DPIXX，CC0） |
| SFX-97 silver_whistle | 银哨 | 2 | Whistle（mold / Kim Lightyear，CC BY 3.0，要署名） |
| SFX-98 gold_cap_spell | 金帽咒语 | 3 | Cure Magic（CC0）、Sand spell（CC0），降调 |
| SFX-99 bar_trip | 被看不见的铁棒绊倒、摔倒 | 3 | Kenney 的金属、木头和布 |
| SFX-100 umbrella_swing | 伞挥 | 3 | Nox_Sound 的布料挥动（CC0） |
| SFX-101 splash | 泼水 | 4 | 40 CC0 water / splash / slime SFX（rockseller，CC0） |
| SFX-102 melt | 融化（蒸汽嘶嘶） | 3 | Steam release sounds（XilliX，CC0），降调低通 |
| SFX-103 well_pump | 打井 | 3 | 30 CC0 SFX loops 的 pump（CC0） |
| SFX-104 heart_lost | 心被扣掉 | 2 | Heartbeat（supergamez2014，CC0）加一声低频 |
| SFX-105 heart_mended | 心回血 | 2 | Cure Magic（CC0） |
| AMB-70 castle | 城堡里：冷风、滴水，约 42 秒循环 | 1 | wind1（qubodup，CC0）、Dripping water loop（supergamez2014，CC0）、30 CC0 SFX loops |
| AMB-71 night_yard | 夜院：虫鸣加很薄的风，约 42 秒循环 | 1 | Crickets ambient noise（Wolfgang_，CC0）、wind1 |
| MUS-70 wasteland | 荒原 | — | Caught in the Desert Plains（Snabisch，CC0） |
| MUS-71 raid | 来袭 | — | Bleeding Out（Brandon Morris，CC0） |
| MUS-72 castle_quiet | 城堡安静 | — | Creepy Forest（F）（Brandon Morris，CC0；用户在试听室里把它移到第七章） |
| MUS-73 battle | 决战 | — | Majestic Hills（Kevin MacLeod，CC BY 4.0，要署名） |
| MUS-74 victory | 胜利 | — | Eternal Hope（Kevin MacLeod，CC BY 4.0，要署名） |

已有、第七章可直接用：狮吼 SFX-40/41（第四章）、乌鸦以外的狼、风 AMB-03、托托叫 SFX-07、托托呜咽 SFX-08、脚步（草、泥土、木板、石头，走和跑）。
没做：女巫声音、飞猴群的声音混合（用 SFX-95/96 叠）。署名清单加进 `docs/licenses/music.md` 的音效段（蜂、银哨是 CC BY 3.0；MacLeod 两首是 CC BY 4.0）。

## 2026-11-07 追加：擦锅小游戏（第七章会话要的）

| 编号 | 内容 | 变体 | 原料（许可） |
|---|---|---|---|
| SFX-136 cloth_wipe | 湿布擦铜锅的短擦拭声，0.3 秒，按住鼠标约每 0.34 秒放一条 | 3 | 滤波噪声、Kenney RPG Audio 的 cloth（CC0）、一点点擦金属的吱声 |
| SFX-137 clean_ding | 锅擦干净的一声清亮的叮，0.85 秒，自然衰减 | 1 | Kenney Impact Sounds 的 impactBell_heavy（升调）和 impactGlass_light（CC0） |

脚本：`SourceArt/audio/gen_ch7_chores.py`。没人听过。

## 2026-11-07 追加：女巫家务三件事重做（N-228，第七章会话要的）

全部平放（给 `PlayFlat`），各 3 个变体。脚本：`SourceArt/audio/gen_ch7_chores2.py`。没人听过，只查了峰值（-3 到 -6 dBFS）。原料都是 CC0：Kenney Impact Sounds 和 RPG Audio、Kenney Interface Sounds、我们自己的火声循环（StarNinjas，Fireplace Sound loop，CC0），加滤波噪声。

| 编号 | 内容 | 长度 |
|---|---|---|
| SFX-171 log_on_grate | 柴落在铁架上，木碰铁的闷响 | 0.6 秒 |
| SFX-172 ignite | 点燃的“呼” | 0.45 秒 |
| SFX-173 fire_flare | 火旺起来，呼啦加噼啪 | 1.1 秒 |
| SFX-174 stain_gleam | 污渍擦净的一点亮音，像铜器上的闪光 | 0.45 秒 |
| SFX-175 broom_sweep | 扫帚刷地一下，可连放 | 0.32 秒 |
| SFX-176 ash_into_pan | 灰进簸箕的“噗” | 0.4 秒 |
| SFX-177 sack_rim_rub | 粗麻布蹭铁皮桶沿 | 0.5 秒 |
| SFX-178 sack_out_bucket | 袋子出桶落地，软的“噗通”加桶沿的“当” | 0.8 秒 |

