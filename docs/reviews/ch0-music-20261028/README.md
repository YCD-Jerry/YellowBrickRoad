# 序章音乐方案 · 2026-10-28

总指挥要的方案：MUS-01 到 MUS-06 每段给 1–2 个候选，同一套乐器、同一个动机，写明来源、许可和时长。需求见 `docs/chapters/ch0_asset_needs.md`。**游戏里的文件一个没动**，等总指挥和用户挑。所有试听片段都调到 −24 LUFS（MUS-03 的脉冲轨 −30），比较时音量一样，挑的只是音乐本身。

两个方案，各有取舍：

| | 方案 A：Kevin MacLeod 现成曲 | 方案 B：代码作曲 + 音色库渲染 |
|---|---|---|
| 同一个动机 | **做不到**，每段是不同的曲子 | **做到了**，六段都是同一个 8 小节动机的变奏 |
| 同一套乐器 | 基本做到：10 首是同一作曲者的独奏钢琴，Immersed 加弦乐，Greta Sting 只有弦乐 | 做到了：钢琴、柔弦、大提琴、竖琴、钢片琴，六段完全一样 |
| 演奏质感 | 真人录的钢琴，有呼吸和触键，明显更好 | 音色库合成，钢琴和弦乐都听得出是采样，偏"MIDI 味" |
| 长度和循环 | 从长曲里截，接缝用 3 s 交叉淡化，乐句不一定刚好收在接缝 | 按游戏需要写的长度，循环是严丝合缝的 |
| 许可 | CC BY 4.0，可商用，**必须在游戏里署名** | 原创作品，音色库许可允许任意商用，无署名要求 |
| MUS-03 两轨 | 没有分轨，只能整首当底轨，脉冲轨保持现在的或者不用 | 有 bed 和 pulse 两轨，长度对齐，游戏照旧按风力推 pulse |

我的建议：**先用 B 定下动机和情绪走向，作为过渡；如果用户觉得 B 的音色太"电子琴"，再整套换成 A 的钢琴曲**。B 的 MIDI 文件也留着，以后如果找真人演奏或更好的钢琴音源（比如 Salamander Grand Piano），可以直接用同一份谱子重渲染，动机不丢。

两个方案都和《Over the Rainbow》无关：A 是 Kevin MacLeod 的原创曲；B 的动机开头是级进下行，没有那首歌标志性的八度大跳。也没有用任何电影录音。

## 方案 A：Kevin MacLeod（incompetech.com）

许可：**Creative Commons Attribution 4.0**（https://creativecommons.org/licenses/by/4.0/）。可以商用，要在游戏鸣谢里写：`"曲名" Kevin MacLeod (incompetech.com) Licensed under Creative Commons: By Attribution 4.0`。原曲下载地址都是 `https://incompetech.com/music/royalty-free/mp3-royaltyfree/<曲名>.mp3`，2026-10-28 下载，原 MP3 不进仓库，SHA256 见下表。试听片段在 `A_kevin_macleod/`，由 `make_excerpts.py` 从原曲截出：起止点按音量曲线挑在乐句之间较安静的地方，循环段把终点后 3 s 交叉淡化叠回开头。

| 段 | 候选 | 曲名（原曲长度） | 原曲标注 | 截取 | 为什么选它 |
|---|---|---|---|---|---|
| MUS-01 开场旁白 | A1 | Touching Moments One - Pulse（1:42） | Piano；Relaxed, Somber | 1.0 s 起 62.4 s，循环 | "开阔、透气"的独奏钢琴，灰里带一点暖 |
| | A2 | Midsummer Sky（1:54） | Piano；Relaxed, Calming, Uplifting | 11.9 s 起 56.2 s，循环 | 更明亮一些，适合旁白最后一页 |
| MUS-02 捡树枝 | A1 | Two Together（1:57） | Piano；Calming, Bright，78 bpm | 11.9 s 起 81.5 s，循环 | 名字和画面都是"两个在一起"，亮而不吵 |
| | A2 | Water Droplets on the River（1:45） | Piano；Bright, Calming，6/8 | 3.2 s 起 78.8 s，循环 | 6/8 拍更活泼，像小狗来回跑 |
| MUS-03 起风 | A1 | March of the Mind（2:48） | Piano；Somber, Unnerving | 7.6 s 起 49.1 s，循环 | 作者原话"有点不安，但还留着轻盈"，正好"不吓人" |
| | A2 | Immersed（4:09） | Piano, Strings；Calming, Mystical | 4.2 s 起 56.7 s，循环 | 有弦乐长音，适合当底轨，但不安感较弱 |
| MUS-04 升空 | A1 | Lift Motif（0:44） | Piano；Mystical, Uplifting，3/4 | 0.8 s 起 16 s，尾部 2.5 s 淡出 | 作者写的"空气感的小圆舞曲"，像坐气球 |
| | A2 | Greta Sting（0:18） | Strings；Calming, Eerie | 整首 18 s | 弦乐慢慢往上抬，先不安后安定；**只有弦乐，和其他段的钢琴不统一** |
| MUS-05 空中的屋子 | A1 | Atlantean Twilight（2:51） | Piano；Mystical, Somber，44 bpm | 7.7 s 起 79.5 s，循环 | 慢、悬浮、带点神秘 |
| | A2 | Moonstone（4:15） | Piano；Relaxed, Calming（只弹黑键） | 10.7 s 起 81.3 s，循环 | 五声音阶飘在空中，悬念比 A1 少 |
| MUS-06 睡着 | A1 | Feather Waltz（1:30） | Piano；Calming, Relaxed，3/4，75 bpm | 10.7 s 起 73.4 s，循环 | 三拍子，最像摇篮曲 |
| | A2 | Reminiscing（2:32） | Piano；Calming，大部分是五声音阶 | 3.5 s 起 63.6 s，循环 | 更简单、更安静 |

原曲 SHA256：

```
8ec8d857699353c7deeaaf48aaf68c84c85de1a6c79741eb889f26f1348c21fc  Touching Moments One - Pulse.mp3
eae0a17f266f109ad051b4ab783ab94961beb4f679e462722f02bba6cc519879  Midsummer Sky.mp3
5feefca5d73b35201ce3e29971bbb26e175fb6d89f881b60d2f01a70174d54c5  Two Together.mp3
ffc7c76be8bc153823bee3627d3393dbfb1a1f599b280433dd79e09cbf111a3f  Water Droplets on the River.mp3
833ff9401f49185f42f3c2db89adc8d3cc1cffb9e3f4767bea85d47a15fee3fa  March of the Mind.mp3
870fa4f642816b2207cf74e48c36cbbbd147df99be24f08f29aa26ac0597a44b  Immersed.mp3
77cd0f519d535f5a0b0678d1437b0385c4ac398d875d6f923aca4be18b8088d0  Lift Motif.mp3
52347073f2b6173594ee14a4e65a79fa2618b20ed76dd7ab3bd26d0661ea0e64  Greta Sting.mp3
a3ad327aa9661d95ab701860e5583dac2a59b710af6d204316ff6043ee7205d3  Atlantean Twilight.mp3
8252be99a8e57b8ccf3187f77dada5143735378cc3f1ac84555457a5a0a585bd  Moonstone.mp3
ba1b9e25664f87a7bddb6036bc4046cf5364a65239ebb70b8eb96f17949ee216  Feather Waltz.mp3
1fc9291cc604c3d3faef4cd830ca3cb802640c8f7b51d92b760d7a89b93f464a  Reminiscing.mp3
```

## 方案 B：同一动机，代码作曲

文件在 `B_synth/`：每段一个 `.ogg`（试听）和一个 `.mid`（谱子），`compose_ch0_music.py` 可以重新生成全部。

- **动机**（D 大调，8 小节，原创）：`F#5. E5 D5 A4 | B4 D5 E5– | F#5 A5 G5. F#5 | E5––– | F#5. E5 D5 A4 | B4 G5 F#5 E5 | D5 E5 F#5 B4 C#5 | D5–––`，和声 D–G–Bm–A–D–Em–A–D。
- **乐器**（六段一样）：钢琴、柔弦、大提琴、竖琴、钢片琴。
- **音色库**：GeneralUser GS v2.0.3（S. Christian Collins，https://github.com/mrbumpy409/GeneralUser-GS ），许可原文："You may use GeneralUser GS without restriction for your own music creation, private or commercial."；渲染出的音乐可任意商用、不需要署名。音色库 32 MB，不进仓库，SHA256 `9575028c7a1f589f5770fccc8cff2734566af40cd26ed836944e9a5152688cfe`。渲染器是 Python 包 tinysoundfont（MIT），混响是脚本里自己写的卷积。

| 段 | 文件 | 长度 | 循环 | 怎么写的 |
|---|---|---|---|---|
| MUS-01 开场旁白 | `MUS-01_intro` | 64.0 s（60 bpm，16 小节） | 是 | 钢琴低八度轻声说出动机；前 4 小节弦乐只拉空五度（灰色的草原），第 5 小节起大提琴和完整和声进来给一点暖；后半钢琴只弹分解和弦，钢片琴在远处重复动机开头 |
| MUS-02 捡树枝 | `MUS-02_fetch` | 65.5 s（88 bpm，24 小节） | 是 | 竖琴拨八分音符，大提琴轻点低音，钢琴原样唱动机，中段钢片琴接过来，弦乐只在中段垫一点 |
| MUS-03 起风 | `MUS-03_wind_bed` + `MUS-03_wind_pulse` | 两轨都是 60.0 s（64 bpm，16 小节） | 是 | 同一动机转 D 小调、放慢一倍：底轨由大提琴、再由弦乐唱；脉冲轨是钢琴低音 D 的八分音符加竖琴闷音，游戏照旧按风力推上来。`MUS-03_wind_preview_both` 是两轨全开的样子，只供试听 |
| MUS-04 升空 | `MUS-04_lift` | 17.0 s，不循环 | 否 | 小调弦乐往上推两小节，第 3 小节竖琴上滑进 D 大调，钢片琴和钢琴把动机开头抛上去，最后的 D 大调（加九音）在 13.3 s 落下，尾音 2.5 s 淡出 |
| MUS-05 空中的屋子 | `MUS-05_floating` | 68.6 s（56 bpm，16 小节） | 是 | D 利底亚调式（升 G，有"飘起来"的感觉），钢片琴在高处慢一倍唱动机，竖琴慢琶音；结尾停在 A 上不解决，留一点悬念 |
| MUS-06 睡着 | `MUS-06_lullaby` | 65.5 s（3/4 拍 66 bpm，24 小节） | 是 | 动机改成三拍子；左手 D–A–F# 像摇篮一样晃；第 9 小节起柔弦进来，最后一遍由钢片琴轻声重复 |

## 我没做的

- **两个方案我都没有试听**（我听不了声音）。我检查了时长、响度、频谱（各声部都在发声，没有静音段）和循环接缝的构造。请总指挥和用户直接听 `A_kevin_macleod/` 和 `B_synth/` 里的 ogg 来挑，重点听 B 的钢琴音色能不能接受、A 的接缝处乐句是否自然。
- 没有替换 `Assets/_Project/Audio/Ch0/` 里的任何文件，没有改代码。挑定之后：B 直接把对应 ogg 复制成游戏里的文件名（MUS-03 是 `MUS-03_wind_bed` 和 `MUS-03_wind_pulse`）；A 要先用原曲重截一遍（可以挑新的起止点），再按 Ch0 的响度规则调，并在鸣谢里加署名。
- 也可以混用：比如 MUS-04 用 B（它是专门按 15 秒过场写的），其余用 A。但那样就不是"同一个动机"了。
