# 第四章 · 狮子的吼声 v1

2026-10-30，Claude（音频工作会话），总指挥派单。原著里狮子第一次出场是"一声可怕的吼"从林子里传来，然后跳上路；后来在卡利达面前回身一吼把它们吓退。OpenGameArt 的 CC0 库里只有怪兽吼声，没有真狮子，所以用 Wikimedia Commons 上两条真狮录音。

## 文件

进游戏：`Assets/_Project/Audio/Ch4/`，44.1 kHz 单声道 Vorbis，由 [build_ch4_audio.py](build_ch4_audio.py) 从 `source/commons/` 重建（`uv run --no-project --with numpy python build_ch4_audio.py`）。

| 键 | 文件 | 长度 | 来源片段 | 做了什么 | 用在哪 |
|---|---|---|---|---|---|
| `SFX-40` 远处的吼 | `SFX-40_lion_roar_far_a` | 3.65 s（吼 2.05 s + 回响） | 动物园录音第一声 0.40–2.45 s | 低通 2.2 kHz、高通 90 Hz 拉远；林间回响 = 树干之间 43–290 ms 的几次弹回 + 1.6 s 暗色尾音；直达声只留 25%；−20 LUFS | 狮子第一次出场：她走过吼声点、"一声吼"那一刻（`Ch4Director` 里 `ch4_roar_line` 第一处），放在狮子藏身的树林位置 |
| | `SFX-40_lion_roar_far_b` | 3.0 s（吸气 + 低吼 1.4 s + 回响） | 野外录音 14.15–15.55 s | 同上 | `AudioDirector.Find("SFX-40")` 会在 a、b 里随机取；只想要一种就用全名 |
| `SFX-41` 近处的吼 | `SFX-41_lion_roar_near_a` | 2.75 s | 动物园录音第一声 0.40–2.45 s | 保留全频（高通 45 Hz、低通 9 kHz），0.7 s 室外空间感；−16 LUFS | 卡利达那段：狮子回身面对它们吼（`ch4_roar_line` 第二处），放在狮子身上 |
| | `SFX-41_lion_roar_near_b` | 2.1 s | 动物园录音第二声 5.15–6.55 s | 同上 | 短一点的备选 |

响度：远处 −20 LUFS，近处 −16 LUFS，峰值都在 −2.5 dBFS 以下。按 Ch0/Ch1 的规则，3D 音效单声道；`AudioArt` 导入时会强制单声道、解压加载。

## 来源与许可

- **Lion raring-sound1TamilNadu178.ogg** — 作者 த*உழவன்（Wikimedia Commons 用户），2010-09-04 自录，印度泰米尔纳德邦动物园里的雄狮。**公有领域**（作者声明放弃版权，不要求署名）。页面：https://commons.wikimedia.org/wiki/File:Lion_raring-sound1TamilNadu178.ogg 。44.1 kHz 立体声，9.0 s，77 611 字节，SHA1 `c55bb80d33f85619731893a16c9dfea51a6a54d9`。
- **Lionroar.wav** — Jonathan Growcott, Alex Lobora, Andrew Markham, Charlotte E. Searle, Johan Wahlström, Matthew Wijers, Benno I. Simmons，论文配套录音（https://onlinelibrary.wiley.com/doi/10.1002/ece3.72474 ），野外狮子的一串吼。**CC BY 4.0**（https://creativecommons.org/licenses/by/4.0/ ），可商用，**必须署名**。页面：https://commons.wikimedia.org/wiki/File:Lionroar.wav 。16 kHz 单声道，42.6 s，1 363 758 字节，SHA1 `1483ac1077343f67a3192da0fe97985737d88fb6`。

**游戏鸣谢要加一行**（只要用了 `SFX-40_lion_roar_far_b`）：

> Lion roar recording: "Lionroar.wav" by J. Growcott, A. Lobora, A. Markham, C. E. Searle, J. Wahlström, M. Wijers, B. I. Simmons, CC BY 4.0, via Wikimedia Commons (modified: trimmed, filtered, reverb added).

如果不想加署名，就只用 `SFX-40_lion_roar_far_a`（公有领域），把 b 删掉。

## 没做的

- **没有试听**（我听不了声音），挑选靠频谱、音量曲线和来源说明。请用户试玩时听：远处那声是不是像隔着树林传过来，近处那声够不够吓退卡利达，又不至于太凶（这是本书里的胆小狮子）。
- 没改 `Ch4Director.cs`，接线交给第四章会话。
