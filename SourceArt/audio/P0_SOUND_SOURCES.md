# P0 声音：编号、来源、许可（2026-11-06，音效会话；用户说“先做P0”，清单见 `docs/audio/sfx_gaps_20261106.md`）

构建脚本：`SourceArt/audio/gen_p0_audio.py`。全部由仓库里已有的 CC0 录音裁切、变调、叠层、加回声做成，加少量滤波噪声；没有新下载，也没有 CC BY 素材，所以不用加署名。**没有人听过**，只查了数字（长度、峰值、响度；脚步峰值与现有 SFX-01 一致，约 -3 dBFS；环境循环约 -25 到 -27 LUFS）。

| 编号 | 内容 | 变体 | 在哪个文件夹 | 原料（许可） |
|---|---|---|---|---|
| SFX-120 scarecrow_step | 稻草人走：软垫的一步加布料和稻草沙沙 | 5 | Ch2 | Kenney Impact Sounds 的 footstep_carpet、Kenney RPG Audio 的 cloth（CC0），加噪声 |
| SFX-121 tin_step | 铁皮人走：闷的金属一步，晚一拍的小关节“嗒” | 5 | Ch3 | Kenney 的 impactTin_medium、footstep_concrete、RPG Audio 的 metalClick（CC0） |
| SFX-122 lion_step | 狮子走：大猫软垫，低而闷 | 5 | Ch4 | Kenney 的 impactSoft_heavy、footstep_grass（CC0），降调低通 |
| SFX-165 / 166 / 167 | 上面三位的跑（更短更紧、略高） | 各 5 | Ch2 / Ch3 / Ch4 | 同上 |
| AMB-30 forest | 第三章暗林：低风、叶沙沙、很远很闷的鸟、偶尔树吱嘎，约 40 秒循环 | 1 | Ch3 | 滤波噪声，我们自己的 SFX-32 鸟声（低通到很远）、Kenney RPG 的 creak（CC0） |
| AMB-31 deep_forest | 第四章深林：更低更闷的风、极轻的低频底、偶尔远处树枝响 | 1 | Ch4 | 滤波噪声，Kenney 的 creak、impactWood_heavy（CC0） |
| AMB-20 cornfield | 第二章玉米地：风过玉米叶，约 38 秒循环 | 1 | Ch2 | 滤波噪声，我们自己的 SFX-62 玉米沙沙 |
| SFX-130 palace_door_open | 宫殿大门缓缓推开：重门、长合页吱嘎、门闩抬起，带回声 | 2 | Ch0 | Kenney RPG 的 doorOpen、creak、metalClick（CC0），降调 |
| SFX-131 palace_door_close | 大门关上：沉的一声，带回声 | 2 | Ch0 | Kenney 的 doorClose、impactWood_heavy、metalLatch（CC0），降调 |
| SFX-132 pickup_small | F 捡小物：皮和布的轻响 | 3 | Ch0 | Kenney RPG 的 handleSmallLeather、beltHandle（CC0） |
| SFX-133 pickup_heavy | F 捡重物：皮革落手加一声金属 | 3 | Ch0 | Kenney 的 dropLeather、impactMetal_light（CC0） |
| UI-03 bag_add | 背包里多一样东西：很轻的玻璃“叮” | 2 | Ch0 | Kenney Interface Sounds 的 glass_003（CC0） |

## 接线（这些声音要这样接才响）

- `Footsteps.cs` 的 `k_Run` 已加三位同伴的走→跑对应（SFX-120→165、121→166、122→167）。给同伴装脚步：`companion.AddComponent<Footsteps>().Configure("SFX-120", "SFX-120", 0.62f, 0.35f)`（地面和木板都用同一套，同伴不分地面），铁皮人、狮子换编号。**还没装**，要在各章 Builder 或 `CompanionFollower` 里加，等总指挥批。
- `AudioDirector.Ambience` 已加 `Forest`、`DeepForest`、`Corn`（对应 AMB-30、31、20）；场景里没有对应 clip 时自动退回 `Oz`（森林）或 `Kansas`（玉米地），所以旧场景不会静。**还没改调用**：第二章 `SetAmbience(Kansas)` 改成 `Corn`，第三章 `Oz` 改成 `Forest`，第四章 `Oz` 改成 `DeepForest`，等总指挥批。
- 宫殿大门：把 `Ch6Director`（1027、1033）、`Ch8DirectorCity`（407、413）、`AutoDoor`（52）里的 `SFX-24` 换成 `SFX-130`（开）和 `SFX-131`（关）。**还没改。**
- F 拾取：`Interactable` 加可选声音字段，没写的播 `SFX-132`。背包多一样东西时播 `UI-03`。**还没改。**
- 第七章脚步：`Ch7Builder` 里照 `Ch6Builder` 给玩家和托托装 `Footsteps`。**还没改。**
- 所有新 clip 要场景重建后才进 `AudioDirector.m_Clips`。
