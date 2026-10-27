# 第一章现成音频 · 交接 v1（AUD-002）

2026-10-27，Claude 工作会话（AUD-002）。全部来自 OpenGameArt 的 CC0 条目，不登录即可下载；没有合成音，没有付费。Pixabay 的搜索页能看但下载链接被站点的机器人检查挡住（不绕），Freesound 要登录，所以只有"缺"的那一项列了候选链接请用户下载。

- 原始文件：`source/<来源>/…`（大 WAV 无损转成 FLAC 存档；公园溪流 99 MB 只存用到的 30–90 s 切片）。每个下载的 URL、字节数、SHA256 在 [manifest_v1.json](manifest_v1.json)。
- 来源与许可：[SOURCE_LICENSES_v1.md](SOURCE_LICENSES_v1.md)。
- 生成脚本：[build_ch1_audio.py](build_ch1_audio.py)（只要 ffmpeg），重跑即可重建 `Assets/_Project/Audio/Ch1/` 里全部 19 个文件；每个输出的时长、响度、峰值在 [output_inventory_v1.json](output_inventory_v1.json)。
- 进游戏的文件：`Assets/_Project/Audio/Ch1/*.ogg`，44.1 kHz，Vorbis q6（环境 q5）；3D 音效单声道，环境立体声；编号从 `SFX-30`、`AMB-10` 起，和 AUD-001 的规则一样（`AudioDirector.Find("SFX-30")` 会在 `SFX-30_bell_a/b/c` 里随机取一个，不连续重复）。
- 响度对齐序章：短音效峰值 −6 到 −9 dBFS（序章开门 −3、呜咽 −5.8、草地脚步 −9.4）；环境底噪 −36 LUFS（序章 AMB-01 是 −38）；溪流 −30 LUFS、晨鸟 −28 LUFS，因为它们是场景里的定点源，由 AudioDirector 再乘音量。

## 键名 → 剧情时刻

| 键 | 文件 | 来源（作者） | 改动 | 用在哪 |
|---|---|---|---|---|
| `SFX-30` 帽檐小铃铛 | `SFX-30_bell_a/b/c` | a：laleksic「Various Sound Effects」bell.wav；b：rubberduck「100 CC0 SFX」bell_02；c：Spring Spring「Pleasing Bell」 | 去头尾静音、截到 0.4–0.8 s、尾部淡出、峰值 −6/−7 dBFS、转单声道 | 女巫和芒奇金出现在多萝西身后、她回头时（现在用 UI-02 顶着）；女巫鞠躬、每次点头也可以轻放一下 |
| `SFX-31` 银鞋踩砖路 | `SFX-31_brick_step_a/b/c/d` | OwlishMedia「Sound Effects Pack」Footsteps/step1–4 | 截到 0.2–0.3 s 去掉房间尾巴、峰值 −9 dBFS、单声道 | 穿上银鞋之后，走在黄砖路（和红砖路）上的脚步；草地仍用 SFX-01 |
| `AMB-11` 小溪 | `AMB-11_brook_loop`（40 s 无缝循环，单声道） | Thimras「Park ambiences」park_ambience_river.wav 的 32–75 s | 3 s 等功率交叉淡化接缝、−30 LUFS | 放在小溪上的 3D 循环源（AudioSource loop，minDistance 2–3 m，maxDistance 20 m） |
| `SFX-32` 鸟叫短句 | `SFX-32_bird_a/b/c/d` | a/b/c：isaiah658「Ambient Bird Sounds」切句；d：syncopika「Bird chirping sounds」 | 按静音切 1.3–3.2 s 的单句、50 ms 淡入淡出、−22 LUFS、单声道 | 多萝西看鸟（`Birds` 看点）时从树上放一句；平时每 8–20 s 随机从树的位置放一句 |
| `AMB-12` 晨鸟环境 | `AMB-12_morning_birds_loop`（29.9 s 无缝循环，立体声） | isaiah658「Ambient Bird Sounds」整段 | 接缝放在文件本来安静的头尾、0.6 s 交叉淡化、−28 LUFS | 开场"黑白变彩色"之后叠在 AMB-10 上；或者 Boq 家门口的清晨 |
| `SFX-33` 吸鼻子 | `SFX-33_sniff` | OwlishMedia「Sound Effects Pack」Human/sniff.wav | 去头尾、0.5 s、−26 LUFS、单声道 | 多萝西说起回不了家、女巫说"我帮不了你"之后（接线时给 0.6–0.8 的音量） |
| `SFX-34` 女巫消失 | `SFX-34_vanish_a`（1.55 s 气流上扬）、`SFX-34_vanish_b`（0.8 s 温暖和弦余音） | a：Ogrebane「Teleport Spell」；b：ViRiX「Atmospheric Interaction Sound Pack」summer/link.wav | a 截 1.55 s、尾部 0.4 s 淡出；b 截 1.25 s；都 −22 LUFS、单声道 | `Vanish()` 的 1.4 s 缩小过程：a 跟着转圈开始放，b 在她消失的那一帧放（两个都放也行，b 晚 1.0 s） |
| `SFX-35` 锁门咔哒 | `SFX-35_lock_click_a/b` | rubberduck「80 CC0 RPG SFX」lock_01/02（AUD-001 已下载的包） | 截 0.2–0.35 s、峰值 −6 dBFS、单声道 | 多萝西出门前锁门（`ch1` 锁门那一步）；开门、关门直接复用序章的 `SFX-11_door_open` / `SFX-11_door_close`，不另做 |
| `AMB-10` 奥兹草地底噪 | `AMB-10_oz_meadow_loop`（60 s 无缝循环，立体声） | 风底：Bashar3A「Mild Wind Background Noise」；远处鸟：isaiah658（高通 700 Hz、低通 4.5 kHz、−15 dB）；虫：Wolfgang_「Crickets Ambient Noise」（低通 6 kHz、−23 dB） | 三层各自先做无缝循环再混合，再做 4 s 交叉淡化接缝；−36 LUFS | 落地后替换堪萨斯的 `AMB-01`（`AudioDirector` 里 m_Breeze 那个源换 clip，或在第一章构建时直接给 AMB-10） |

## 缺

- **多萝西的轻声抽泣**（女孩、短、不是大哭）：OpenGameArt 的 CC0 人声包里没有（只有笑、尖叫、喘气、咳嗽）。先用 `SFX-33_sniff` 顶着。请用户用自己的账号下载下面任一条，放到 `source/user_download/` 后告诉 Claude，脚本会裁成 1–2 s：
  - Pixabay「real soft crying」（freesound_community 转载 Reitanna，2:30，内含多处轻抽泣和吸鼻子，Pixabay 内容许可，免署名可商用）：https://pixabay.com/sound-effects/people-real-soft-crying-48637/
  - Pixabay「woman crying softly」：https://pixabay.com/sound-effects/people-woman-crying-softly-268484/
  - Freesound 上搜 `girl sobbing` / `child sniffle sob`，筛 CC0（Creative Commons 0）许可；Reitanna 的人声系列在 Freesound 上就是 CC0。

## 备选（已下载到本机、未入库）

- 铃铛：PWL「Bell dings/chimes」bell_ding1–4（更大的铃，像门铃）；Kenney impactBell_heavy（序章包里，太重）。
- 砖路脚步：Kenney「Impact Sounds」footstep_concrete_000–004（序章包里，更干更短）；qubodup「Different steps on wood, stone…」stone01（只有一个石头变体）；OwlishMedia hard-footstep1–4（带房间混响）。
- 魔法消失：Arcanorum「Magic Spell SFX」magical_1–7（闪烁噪声质感）；Someoneman「Cure Magic」Cure1–8（纯音琶音，偏电子）。
- 环境：Kresiek The Furry「AMB Morning Sounds (Perfect Loop)」63 s 晨间环境（低频偏重，像有车流）；Thimras park_ambience_birds / wind（公园鸟声里有城市低频；风那条阵风偏大）；Some Weirdo「windy ambient noise」（风太大）。

## 我没做的

- 没有试听。挑选靠来源描述、时长、响度、频谱和波形（频谱图在工作记录里），**用户试玩时请重点听**：铃铛三个变体像不像帽檐小铃；`SFX-34_vanish_a` 是气流感还是电子感；`AMB-10` 里虫鸣会不会太像夜里。
- 没改 `Ch1Director.cs`、`Ch1Builder.cs`、`AudioDirector.cs`（总指挥分配）。`AudioArt.cs` 改成同时处理 Ch0 和 Ch1 两个文件夹，所以 `YBR/Setup/6. Import Audio` 和各章构建器拿到的 clip 列表都自动含第一章的文件。
