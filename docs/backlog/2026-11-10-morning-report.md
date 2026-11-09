# 2026-11-10 晨报（总指挥）

## 夜里做完的

| 项目 | 提交 | 说明 |
|---|---|---|
| N-285 暂停菜单标题偶尔压到按钮 | b5db62fd | 原因是两处代码抢着摆位置，谁后运行谁赢；现在位置只由 MenuLayout.json 决定 |
| N-280 序章飞屋里躺床 | 63f50678 | 两次没改好，按你说的取消躺下：她走到床边、转身，画面渐暗 |
| N-278 / N-283 署名与公司名 | 14290d40 | 片尾 @雷霆俊叶 @ycdjry、微信 ycdjry、X @ycdjry；companyName = ycdjry |
| N-279 / N-284 路上引导点、M 键提示 | 68eaf867、bc79d36b | 引导点用原有的白色追踪点 |
| 网页拆包第一步代码 | d290a8e1 | ContentGate、WebGroups；编译通过，**还没构建** |
| ART-359 头图 v2 | 9580e6e6 | 三种裁切和 400 px 缩略图都查过，字在安全区内 |
| 展示片 | cdc44f57、79d3df9f | 56.7 秒，1080p60，成片在仓库外 |
| 公开身份清理 | bb3b147e、0e8e6ca1 | 70 个文件；两个测试包检索私人账户都是 0 |

## 测试包

- 网页（快速测试版，未压缩，1126 MB）：在仓库根目录运行 `python tools/web_split/serve_web.py`，再打开 http://localhost:8080 ，按 F12 后 Ctrl+Shift+R。
- Windows：`D:\GameDev\YBR_Release\Builds\Windows\YellowBrickRoad.exe`，压缩包 `D:\GameDev\YBR_Windows.zip`（878 MB）。
- 展示片：`D:\GameDev\_trailer\out\YellowBrickRoad_showreel_1080p60.mp4`。
- 头图：`SourceArt/concept/promo/ART-359_cover_A_v2_2400.png` 和 `..._B_v2_2400.png`。

## 请你看

- 网页：全屏启动、Esc 打开设置而不退出全屏、路上的白色引导点、第一章后的 M 键提示、锁定文字是白色、片尾署名、暂停菜单标题不再压按钮。
- 网页内存：标题、序章、第一章各按一次 Shift+Esc，把内存数告诉我。
- Windows：解锁流程、托托跟随、画质默认值、按键提示。
- 展示片的动效（我只看了 6 张静帧）。

## 没验证的

- 网页全屏和 Esc 的键盘锁定还没在真浏览器里试过。
- 拆包第一步还没构建（Probe 和 Builds/WebStep1），要等你说话后我才能派 Sonnet；Windows 包大小不能变。
- 展示片只看了静帧，没看动态。

## 要你决定

1. 是否卸载 AI 包（com.unity.ai.assistant / inference）。
2. 主界面的字样。
3. O 键的范围。
4. 多萝西是否重做。
5. 域名（wizofoz.cc 还是 .dev）和 R2 托管（账号由你开）。
6. 头图选 A 还是 B（我倾向 B）。
7. N-286：全速跑时鞋子从裙摆戳出来，修不修。
