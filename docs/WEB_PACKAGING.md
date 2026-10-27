# 网页包体与按章加载方案（稿，2026-10-27 晚）

> 现状：2026-10-27 全量 `YBR/Build/Web Player` 共 156.7 MB，其中一个 data 文件 145.6 MB 装着全部章节；PRD 10.5 的目标是主包 ≤ 30 MB、每章 ≤ 40 MB、10 秒内看到标题。Sac 的小王子是主包 + 第一章约 191 MB，按章加载并用章节卡遮加载。本稿只定方案，不动构建；执行放在章节内容稳定之后（CLAUDE.md：现在不用管包体）。

## 1. 目标结构

```
主包（引擎 + Boot + 主菜单 + 地图 + 共享 UI 字图 + 字体 + 多萝西托托）      ≤ 30 MB
Ch0 组（序章场景 + 小屋家具 + 堪萨斯贴图 + 序章音频）                          ≤ 25 MB
Ch1 组（第一章场景 + 草地/树/农田模型 + 女巫芒奇金人 + 小鸟 + 音频 + 旁白插画）  ≤ 40 MB
Ch2 / Ch3 / Ch4 / Ch5 / Ch6 组                                                 各 ≤ 40 MB
```

## 2. 做法（Unity 6 Addressables）

1. 每章一个 Addressables Group，Pack Together，压缩 LZ4；场景本身设为 Addressable，Build Settings 里只留 Boot 和 MainMenu。
2. 共享资产（多萝西、托托、Quaternius 包、字体、UI）放 Shared 组，避免被每章重复打进去（Addressables 分析器 "Check Duplicate Bundle Dependencies"）。
3. 地图点"出发"时：`Addressables.LoadSceneAsync(章场景)`，章节卡（`Hud.ShowTitleCard`）加进度条，显示 `PercentComplete`，同时显示一句原著引文（REFERENCE_SAC B13/B15）。
4. 回地图时 `UnloadSceneAsync` 并 `Resources.UnloadUnusedAssets()`。
5. 远程目录：先放 GitHub Pages / itch 同源，国内走香港 CDN 时只需改 `RemoteLoadPath`。

## 3. 先减肥再拆包（最大头）

| 项 | 现状 | 做法 | 预计 |
|---|---|---|---|
| 角色贴图 | Tripo 2K，每人一张 BaseColor 约 7 MB PNG | 导入设为 1K（NPC）/ 2K（多萝西），ASTC/ETC2 压缩，Crunch | −20 MB |
| Quaternius 树石 | 整包导入，用到的树种约一半 | 只保留用到的模型和贴图；贴图 1K | −10 MB |
| 第一章草地 GrassField | 运行时生成，无包体问题 | — | 0 |
| 旁白插画 ART-120 | 1536×1024 ×5，未压缩 | 1024 宽，ASTC | −8 MB |
| 字图 LT_* | 48 张 256 高 | 打进一张 Sprite Atlas | −3 MB |
| 音频 | ogg q6 | 环境循环 q4，单声道 | −2 MB |
| 字体 SDF 图集 | 4 个 SDF 资产约 9 MB 各 | 中文字集子集化（只含用到的字） | −15 MB |

## 4. 验收

- 每个里程碑跑一次 `YBR/Build/Web Player`，`Builds/web_build_report.txt` 里按组记大小；超标立刻处理。
- 国内网络首次加载计时，目标 10 秒看到标题。

## 5. 现在不做的原因

章节还在加内容、模型要换 Tripo 版，拆包后每次换资产都要重新分组和测包体；等前六章资产定下来再执行，一次拆到位。
