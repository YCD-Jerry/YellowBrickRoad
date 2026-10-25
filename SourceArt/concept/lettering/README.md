# 翡翠绿菜单字图交付

用户2026-10-25最新范围：先做全部菜单、设置、暂停、语言、跳过字图；章节名称、序号与剧情插画暂缓。英文开始按钮为 **Start**，优先于旧清单的Begin the Journey。

本目录LT_*.png为统一256像素高的接入文件；raw/保留生成原图。翡翠绿切面、细金边、真实透明背景。生成使用内置image_gen；等比尺寸整理只用于达到接入规格，不重新设计字形。完成状态与原始提示见manifest.json。不得把未生成的英文标题当已交付。

主菜单艺术字是图片，不包含点击绑定。Unity接入由Claude负责。

## 2026-10-26 交付

本轮46个菜单标签及中英文版本已完成，另有pause_settings中英2个复用别名；没有章节字图或锁定提示。所有接入PNG高256且有真实alpha。

必须使用修正版：`LT_set_off_zh_v2.png`（补齐关的两横）、`LT_pause_map_zh_v2.png`（标准简体地图）。相应无版本后缀的旧图仅保留追溯，不推荐使用。

`manifest.json`含所有文字、文件名、推荐版本和实际生成提示；`qa_dimensions.json`含50个PNG的尺寸/透明角检查。`jobs.json`已同步用户最终文案：Start、Follow the Yellow Brick Road、SFX、暂停/Pause、地图/Map。
