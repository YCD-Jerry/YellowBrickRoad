# 第八章结尾（N-261 重做，2026-11-08）

编辑器里按固定时间采样，1920×1080，用的是长图 N8_Shoes_Tall（1536×4280）。采样脚本是 `_wip/ch8/evals/ch8_ending_shots.cs`。

- **不再黑屏**：最后一页旁白图就是长图的最下面一屏。结尾画面一开始就垫在这一页下面，取景和这一页一样（铺满、居中，连旁白页那点慢推的放大也接上）。点完这一页，旁白一淡出，镜头直接从鞋往上移。
- **往上移**：时长按距离算，现在是 36.9 秒，要移 4170 px。起步和收尾各用全程五分之一慢慢加速、减速，中间匀速。
- **文字在长图上**：随图一起移动。每段升到离屏幕底部约 22% 时开始淡入并上浮 18 px，到约 36% 时显示完整。不用等到顶。
- **只留这几条**：“完”字图、原著、制作、感谢游玩、“谢谢你走完这条路”、翡翠数。音乐和音效的来源放到菜单里专门的 credits。
- **到顶以后**：停住，2.5 秒后底部出现“按任意键回到开始”。按任意键、点鼠标或按手柄 A，画面淡黑，回主菜单。
- **文字位置**：存在 `Assets/_Project/Resources/EndingCredits.json`，用 Sonnet 的编辑器调（`tools/credits_layout_editor`）。在编辑器里改完，下次播结尾就生效。用户保存过以后，这个文件归用户，我只改 `EndingCreditsDefault.json`。
- 格式见 `Ch8DirectorHome.cs` 里的 `EndingItem` / `EndingCreditsData`：
  - x、y：文字中心在长图上的像素位置，原点在左上角。
  - size：字号，单位是长图像素。
  - width：换行宽度。
  - style：title / heading / body。
  - lettering：可填 "the_end"。
  - format：可填 "emeralds"。
  - appear：rise / fade / none。

| 图 | 时间 |
|---|---|
| 1_start_0s | 0 秒，和最后一页旁白图同一取景 |
| 2_climb_20pct…85pct | 往上移的 20%、40%、55%、70%、85% |
| 3_top_held | 到顶后 0.5 秒 |
| 4_press | 按键提示出现后 2 秒 |
