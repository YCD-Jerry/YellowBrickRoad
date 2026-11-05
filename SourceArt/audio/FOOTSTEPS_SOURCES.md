# 脚步声：来源与许可（2026-11-05，音效会话，N-153）

用户说旧的脚步（多萝西走和跑、托托走）不好，要换成公认好的、下载量高的现成素材。构建脚本：`SourceArt/audio/gen_footsteps.py`（首次运行自动下载来源到 `SourceArt/audio/free_assets_footsteps/`，不入库）。我听不了，只用数字查过（长度、峰值），要用户在游戏里听。

| 地面 | 走（编号） | 跑（编号） | 原料 |
|---|---|---|---|
| 草 | SFX-01 grass_step ×6 | SFX-81 grass_run ×6 | Yo Frankie! 的两段草地脚步（Raagan，CC BY 3.0）；avas_ter 包里的草（派生自 swuing 的 Freesound 录音，CC BY 3.0） |
| 木板 | SFX-02 wood_step ×6 | SFX-82 wood_run ×6 | kdd/qubodup 的 Different steps 木板三段（CC0）；avas_ter 的木板（派生自 swuing，CC BY 3.0） |
| 砖路、石街 | SFX-31 brick_step ×6（Ch1 目录） | SFX-83 brick_run ×6 | Fantozzi's Footsteps 的石头左右各三段（Raassh，CC0）；kdd 的 stone01（CC0） |
| 泥土 | SFX-84 dirt_walk ×6 | SFX-85 dirt_run ×6 | Fantozzi's Footsteps 的沙地左右各三段（CC0）；kdd 的 mud02（CC0） |
| 托托（小狗） | SFX-06 toto_paws ×8 | SFX-87 toto_run ×6 | avas_ter 的狗跑（派生自 sabotovat 的 Wolf run，CC BY 3.0），升高约三分之一变轻；Nitromonkey101 的狗爪踩地板（CC0） |

来源页：Fantozzi's Footsteps https://opengameart.org/content/fantozzis-footsteps-grasssand-stone ；Different steps https://opengameart.org/content/different-steps-on-wood-stone-leaves-gravel-and-mud ；Footsteps (avas_ter) https://opengameart.org/content/footsteps-on-different-surfaces ；Yo Frankie 草地 https://opengameart.org/content/grass-foot-step-sounds-yo-frankie ；狗爪见 `free_assets_20261025/README_v2.md`。

CC BY 3.0 的要署名：swuing（Freesound 38874、38876、38873）、sabotovat（Freesound 414350）、avas_ter（整理者）、Raagan（Yo Frankie!），记在 `docs/licenses/music.md` 的音效段里。

走和跑的区别：不只是更响。跑的采样裁得更短、音调升高几个百分点、削掉低频让它更脆；代码里（Footsteps.cs）步幅随速度变长（人走 0.72 m，跑 1.45 m；小狗走 0.6 m，跑 1.15 m），所以跑不再每秒近七步。
