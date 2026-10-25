# 序章现成音频 · 当前交接 v2

2026-10-25。用户确认《Over the Rainbow》已拿到授权，并要求优先质量；用户提到的合作方与额外工具额度尚未具体列明，本次继续从公开素材网站选现成音频，没有消费额度或付费。授权陈述按用户提供的信息记录，不再以“尚未找到免费游戏许可”阻断歌曲筛选。旧v1文件留作历史，以本文件为当前入口。

## 本次实际新增

9个原始下载文件，含1个狗声压缩包；解包后新增18个音频，18/18完整解码通过。与首批合计489个音频文件（含整包试听和原始/短片变体，并非489种专用声音）。全量技术库存见[inventory_v2.csv](inventory_v2.csv)，新增来源、字节数及散列见两个manifest_supplement文件。

| 场景需求 | 优先候选 | 说明 |
|---|---|---|
| 托托爪步 | [Dog Paws](supplement_v2/dogs/dog_paws_hq_preview.mp3) | 16.75秒，48kHz；作者明确为狗爪步点用途 |
| 托托担心、随后跑动 | [Small dog whimper + run](supplement_v2/dogs/small_dog_whimper_run_hq_preview.mp3) | 7.83秒，48kHz；适合床下/躲避场景初筛 |
| 托托室内叫声 | [Small dog bark](supplement_v2/dogs/small_dog_barks_hq_preview.mp3) | 3.09秒，48kHz；标题含yelp，必须排除痛叫片段 |
| 托托普通叫声 | [Dog barking mono](supplement_v2/dogs/dog_barking_mono.wav) | 2.04秒，44.1kHz单声道原WAV；来源说明曾做去底噪，仍待听审 |
| 布料/衣服被风带动、扔树枝袖子掠风 | [Cloth whooshes](supplement_v2/wind/cloth_whooshes_hq_preview.mp3) | 6.93秒，48kHz；原作者录了6次夹克轻掠风 |
| 小物件快速掠过 | [Noisy whooshes](supplement_v2/wind/noisy_whooshes_hq_preview.mp3) | 2秒，48kHz；需听审是否太冲、太像武器 |
| 持续呼啸层 | [Wind whoosh loop](supplement_v2/wind/wind_woosh_loop.ogg) | 5.96秒，48kHz原OGG；作者从已有环境风提取/EQ，非完整真实龙卷风 |
| 草与植物间的风 | [Light breeze](supplement_v2/wind/prairie_breeze_hq_preview.mp3) | 75.86秒，48kHz；植物标签含aspen/corn，需排除不符草原质感 |

六个Freesound文件是作者页面公开的HQ MP3试听，实际约144–193kbps，**不是原始无损WAV/FLAC**。原无损下载需要登录；已保留原作者页面，供最终选定后获取更好的源文件。不会把HQ标签当作母带质量，也没有把MP3转WAV冒充无损。OGA原WAV/OGG与包内文件保持原样。

狗声包有9个效果及1个Raw录音，其中5个文件仅8kHz，降为参考，不推荐为托托主声音；其余44.1kHz也未做情绪听审。新增文件完整信息见[supplement_verification_v2.json](supplement_verification_v2.json)。技术解码不等于艺术验收。

## 按事件交接

[scene_selection_v2.md](scene_selection_v2.md)及JSON覆盖原37个编号，另建议`SFX-26_PROPOSED`表示物体被风卷走/掠过，由Claude确认最终编号。重点把长风声、近身掠风、物体材质响动和落地声分开触发。慢速摇摆不反复播急促whoosh；救托托不用疼痛尖叫。互动仍是F。

木屋摇晃、门/铁环、椅子/桶、床垫/被子候选继续使用首批Kenney与rubberduck包；不是只准备BGM。专门的木地板打滑、颜色绽放风铃与升空音乐仍未完全补齐。未修改Unity、未生成或合成新音频。

## 新来源与许可

新增9个下载均对应作者页CC0选项；狗叫mono页多许可中选择CC0。许可来源如下，原作者保留署名供鸣谢：

- dog_pack — pauliuw：[原作者页面](https://opengameart.org/content/dog-sounds)；原始7z。
- dog_bark_mono — Brandon Morris：[原作者页面](https://opengameart.org/content/dog-barking-mono)；原始WAV。
- wind_whoosh_loop — SketchMan3：[原作者页面](https://opengameart.org/content/wind-whoosh-loop)；原始OGG。
- small_dog_whimper_run — kyles：[原作者页面](https://freesound.org/people/kyles/sounds/452202/)；官方HQ MP3试听，非原始WAV/FLAC。
- cloth_whooshes — Nox_Sound：[原作者页面](https://freesound.org/people/Nox_Sound/sounds/495390/)；官方HQ MP3试听，非原始WAV/FLAC。
- noisy_whooshes — qubodup：[原作者页面](https://freesound.org/people/qubodup/sounds/187541/)；官方HQ MP3试听，非原始WAV/FLAC。
- small_dog_barks — kyles：[原作者页面](https://freesound.org/people/kyles/sounds/452180/)；官方HQ MP3试听，非原始WAV/FLAC。
- dog_paws — Nitromonkey101：[原作者页面](https://freesound.org/people/Nitromonkey101/sounds/689178/)；Official HQ MP3 preview, not original lossless。
- prairie_breeze — kyles：[原作者页面](https://freesound.org/people/kyles/sounds/454359/)；Official HQ MP3 preview, not original lossless。

[Over the Rainbow最新筛选](OVER_THE_RAINBOW_candidates_v2.md)：找到Felix Biller官方免费钢琴独奏，3:48。已保留官方页面供试听；无损下载要求邮箱并加入邮件列表，本次未代填邮箱或订阅，未下载歌曲文件。
