# 第八章声音：编号、来源、许可（2026-11-06，音效会话）

第一轮，全部来自现成录音（CC0 为主，一处 CC BY 3.0 已标出）。构建脚本：`SourceArt/audio/gen_ch8_audio.py`（原料用 `dl_ch8.py` 下载到 `free_assets_ch8/`，不入库；还借用第七章、脚步、序章已有的原料目录）。文件在 `Assets/_Project/Audio/Ch8/`，`AudioArt.Clips()` 读该目录，章节重建后进 `AudioDirector.m_Clips`。**没有人听过**，我只用数字查过（长度、峰值、响度）；做法是裁切、变调、叠层、加回声、合成，不是原样用。

用法：`AudioDirector.PlayAt("SFX-112", 位置, 音量)` 或 `PlayFlat`，按编号前缀随机选一个变体、不连放同一个；环境音用 `AudioDirector` 现有的环境音循环接口。**SFX-115 例外**：三个变体一个比一个高（`_a` 最低，`_c` 最高），要按顺序放，用全名 `SFX-115_heel_click_a`、`_b`、`_c`。

| 编号 | 内容 | 变体 | 长度 | 原料（许可） |
|---|---|---|---|---|
| AMB-80 plaza_crowd | 广场人群的欢呼和低语，循环 | 1 | 39 秒 | Crowd Shouting/Speaking Ambience（CC0）、Applause in a large hall or church（CC0），低通后叠 |
| SFX-110 crowd_goodbye | 人群喊“再见”的一阵声音 | 3 | 2.6 秒 | 同上，取人声最密的三段，淡入成一阵 |
| SFX-111 screen_falls | 屏风倒地（木头加布） | 3 | 1.6 秒 | Kenney Impact Sounds 的 impactWood_heavy（CC0）、Kenney RPG Audio 的 cloth（CC0），先重落再余震 |
| SFX-112 rope_snap | 绳子崩断（关键音） | 3 | 1.0 秒 | 合成：一声带噪的脆响加纤维撕开的沙沙声，下面垫一声降调的木头闷响 |
| SFX-113 balloon_fill | 气球充气，绸子鼓动 | 2 | 3.0 秒 | cloth_whooshes（CC0）九下渐强、渐高 |
| AMB-81 balloon_fire | 气球的火，循环 | 1 | 27.5 秒 | Fireplace Sound loop（StarNinjas，CC0） |
| SFX-114 cat_mew | 小猫叫：_a 到 _c 偏成猫，_d 是小猫，奥兹学猫叫可用 _a，真猫用 _d | 4 | 0.4–1.1 秒 | Meow（dino1489，CC0）、Cat Purr and Meow（CC0）、Kitten Mew（CC0） |
| SFX-115 heel_click | 碰鞋跟，一声清亮的轻响，三下递进 | 3 | 约 0.07 秒 | Kenney 的 impactGlass_light（CC0），变调 1.0、1.19、1.41（约大三度、纯五度） |
| SFX-116 wind_three_steps | 风呼啸，三下重落的步子 | 3 | 3.4 秒 | wind1（qubodup，CC0）渐强，叠三下低频闷响和木头撞击；步子落在 0.9、1.55、2.2 秒 |
| SFX-117 tumble_grass | 落在草地上打滚 | 3 | 1.8 秒 | Yo Frankie! 草地脚步（Raagan，**CC BY 3.0，要署名**）、Kenney 的布料和木头 |
| SFX-118 milking | 挤奶，奶射进桶里 | 3 | 2.4 秒 | 合成：一串短促的高频噪声加桶里渐满、渐高的鸣响 |
| SFX-119 watering_can | 水壶浇水 | 2 | 2.8 秒 | 40 CC0 water / splash / slime SFX（rockseller，CC0）的 loop_water |
| AMB-82 kansas_evening | 堪萨斯傍晚：风吹草、虫、远处牛铃，循环 | 1 | 42 秒 | 序章的 AMB-01、Crickets ambient noise（Wolfgang_，CC0）、第一章铃（SFX-30）低通后很轻地远放 |

音乐 MUS-80 到 83 不在这里。MUS-80（Over the Rainbow 编曲）见 `docs/chapters/ch8_assets.md` 和音效会话给第八章的报告：不能下载录音，我也不凭记忆写旋律。

署名清单（给游戏里的致谢页，不进 README）：Raagan（Yo Frankie!，CC BY 3.0）已在 `docs/licenses/music.md` 的脚步一行里，不用再加。

没做：门关上、灯亮（用现有 doorClose）；MUS-81、82、83。
