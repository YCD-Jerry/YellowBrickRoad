# 网页版发布指南

把 Unity 网页构建（`Builds/Web`）发到 **GitHub Pages** 或 **itch.io**。云端没有 Unity，构建和上传都在你的电脑上做；本指南里每一步都标了谁来做。

- 🧑 = 需要你本人操作（登录、建仓库、点网页上的设置）
- 💻 = 在你电脑上跑一条命令（Claude 也可以通过 `unity command` 代跑 Unity 部分）

涉及的文件：

| 文件 | 作用 |
|---|---|
| `Assets/WebGLTemplates/Storybook/` | 自定义加载页（夜蓝底、金色细进度线、「正在打开故事书…」、全屏按钮、浏览器提示），替换 Unity 默认页面和 Logo |
| `tools/publish/publish-web.ps1` | 发布脚本：推到 `gh-pages` 分支，或打包 / 上传 itch.io |
| `Assets/_Project/Scripts/Editor/WebBuild.cs` | 菜单 `YBR/Build/Web Player`；**需要加一行**，见第 1 步 |

---

## 第 0 步：先做决定（🧑）

1. **GitHub Pages 发到哪个仓库？** 现在的 `YCD-Jerry/YellowBrickRoad` 是**私有仓库**。GitHub 免费账号的私有仓库**开不了 Pages**（要 GitHub Pro，每月 4 美元）。而且就算开了，Pages 网站本身也是公开的。三个选择：
   - **A（推荐）**：新建一个**公开**仓库只放构建，比如 `YCD-Jerry/YellowBrickRoad-web`。源码、美术源文件、授权音乐的原文件都留在私有仓库里，公开的只有玩家本来就能下载到的构建。网址是 `https://ycd-jerry.github.io/YellowBrickRoad-web/`。
   - B：买 GitHub Pro，直接用当前仓库的 `gh-pages` 分支。
   - C：把当前仓库改成公开。**不建议**：里面有授权音乐和未发布的美术源文件。
2. **itch.io 的项目网址**，例如 `ycd-jerry.itch.io/yellow-brick-road`。名字定了以后改起来麻烦，和域名一样，最好等游戏名定下来。

---

## 第 1 步：一次性改 `WebBuild.cs`（Claude 在本地会话里做，或你照抄）

云端编译不了 Unity 编辑器脚本，所以这次没有直接改，只把改法写在这里。

压缩设置**不用改**：`ApplySettings()` 里已经是 Brotli + 解压缩回退（`decompressionFallback = true`），`ProjectSettings.asset` 里也是 `webGLDecompressionFallback: 1`，这正是推荐的做法（原因见第 6 节）。

只需要让构建使用新模板。在 `ApplySettings()` 里，`PlayerSettings.WebGL.nameFilesAsHashes = true;` 下面加一行：

```csharp
            PlayerSettings.WebGL.template = "PROJECT:Storybook";
```

`PROJECT:` 表示 `Assets/WebGLTemplates/` 下的自定义模板，`Storybook` 是文件夹名。改完后类注释可以补半句「uses the Storybook WebGL template」。

不想改代码也可以手动设一次：**Project Settings → Player → Web 标签 → Resolution and Presentation → WebGL Template** 选 *Storybook*（没有缩略图，显示为空白方块；云端推不了 LFS 图片，以后需要的话放一张 128×128 的 `thumbnail.png` 进模板文件夹即可）。但写进 `WebBuild.cs` 更保险：别人或别的 AI 改了设置，菜单构建也会改回来。

第一次打开 Unity 时，它会给 `Assets/WebGLTemplates/` 生成 `.meta` 文件，这些要提交进 git（Claude 来提交）。

---

## 第 2 步：构建并在本机测试（💻）

1. Unity 菜单 **YBR/Build/Web Player**。完成后看 `Builds/web_build_report.txt`：`result: Succeeded`，以及总大小。
2. 本机打开测试。不能直接双击 `index.html`（浏览器不允许从 `file://` 加载），要起一个本地服务器：

   ```powershell
   cd D:\GameDev\YellowBrickRoad\Builds\Web
   python -m http.server 8000
   ```

   然后在 Chrome 打开 `http://localhost:8000`。因为开了解压缩回退，这个简单服务器不用配置任何响应头也能跑；`localhost` 也算安全环境，WebGPU 可用。
3. 检查清单：
   - [ ] 加载页是夜蓝底、金色细线在走、文字是「正在打开故事书…」（英文系统显示 *Opening the storybook…*）
   - [ ] 没有 Unity Logo，没有红色报错条
   - [ ] 右下角有全屏按钮，点了能全屏，Esc 退出
   - [ ] 进游戏后按 **F** 能互动（点一下画面后键盘仍然有效）
   - [ ] 用 Firefox 或 Safari 打开：如果它们不支持 WebGPU，底部会出现一条「你的浏览器还不支持 WebGPU…推荐 Chrome 或 Edge」的提示，游戏应该照样用 WebGL 2 打开。**这一条顺便验证 PRD 10.7 第 1 个问题**（WebGPU 不可用时能否自动回退）。如果这时出现「故事书没能打开」，说明 Unity 没有自动回退，告诉 Claude。

---

## 第 3 步：发布到 GitHub Pages

### 一次性准备

1. 🧑 （选方案 A 时）在 GitHub 网页上新建**公开**仓库 `YellowBrickRoad-web`，**不要**勾选 README（空仓库）。
2. 🧑 确认电脑上 git 能推送到 GitHub（平时用的 Git Credential Manager 登录即可，第一次推送可能会弹浏览器让你登录）。
3. 💻 PowerShell 默认可能不让运行脚本。用下面的写法临时放行，不用改系统设置：

   ```powershell
   powershell -ExecutionPolicy Bypass -File tools\publish\publish-web.ps1 ...参数...
   ```

### 每次发布

在项目根目录 `D:\GameDev\YellowBrickRoad` 运行：

```powershell
# 方案 A：推到单独的公开仓库
powershell -ExecutionPolicy Bypass -File tools\publish\publish-web.ps1 -Target GhPages -Remote https://github.com/YCD-Jerry/YellowBrickRoad-web.git

# 方案 B：推到当前仓库的 gh-pages 分支（需要 GitHub Pro）
powershell -ExecutionPolicy Bypass -File tools\publish\publish-web.ps1 -Target GhPages
```

先想看看会发生什么，加 `-DryRun`：只做检查和打包，不推送。

脚本做的事：

1. 检查 `Builds/Web`：有没有 `index.html` 和 `*.loader.js`；是不是用了 Storybook 模板（不是会警告）；有没有 `.br` / `.gz` 文件（有就说明回退没开，Pages 上必定打不开，脚本会停下）；有没有超过 GitHub 100 MB 单文件上限的文件。
2. 把构建复制到临时文件夹，加一个 `.nojekyll`（告诉 GitHub 不要用 Jekyll 处理），做**一个**提交。
3. **强制推送**到 `gh-pages` 分支。这个分支每次只有一个提交，不保留历史，所以每发一次不会让仓库多出 50 MB。旧版本不保留，想回滚就用旧的 `Builds/Web` 再发一次。

注意：项目约定「只有 Claude 运行 git」。这个脚本会在你电脑上执行 `git push`，属于你自己的发布操作，不会动项目仓库的工作区和 `main` 分支。

### 第一次推送后（🧑）

仓库 **Settings → Pages → Build and deployment**：Source 选 **Deploy from a branch**，Branch 选 **gh-pages**、文件夹 **/ (root)**，保存。一两分钟后，页面顶部会显示网址。以后每次推送会自动更新，通常 1–2 分钟生效（浏览器有缓存的话按 Ctrl+F5）。

---

## 第 4 步：发布到 itch.io

### 一次性准备（🧑）

1. 注册 / 登录 itch.io。
2. 右上角 **Upload new project**：
   - Kind of project 选 **HTML**
   - Classification 选 Games；Pricing 按你的决定
3. 先存成 **Draft**（草稿），测完再改公开。

### 方法一：手动上传 zip（最简单）

💻 运行：

```powershell
powershell -ExecutionPolicy Bypass -File tools\publish\publish-web.ps1 -Target Itch
```

zip 会生成在 `Builds\itch\YellowBrickRoad-web-<版本>-<时间>.zip`（版本号取自 Player Settings 的 Version，目前是 0.1.0）。`index.html` 在 zip 根目录，路径分隔符是 `/`，这两点 itch.io 都要求。

🧑 在项目编辑页 **Uploads** 上传这个 zip，勾选 **This file will be played in the browser**。

### 方法二：用 butler 自动上传（以后常发版时更快）

1. 🧑 从 <https://itch.io/docs/butler/> 下载 butler，解压后把文件夹加进 PATH。
2. 🧑 运行一次 `butler login`，它会打开浏览器让你授权。
3. 💻 每次发布：

   ```powershell
   powershell -ExecutionPolicy Bypass -File tools\publish\publish-web.ps1 -Target Itch -Push -ItchTarget ycd-jerry/yellow-brick-road:html5
   ```

   `ycd-jerry/yellow-brick-road` 换成你的 itch 用户名和项目网址，`:html5` 是频道名，随便起，固定用一个就行。butler 上传的是文件夹，只传有变化的部分，第二次起会快很多。第一次用 butler 推送后，同样要在 Uploads 里给这个文件勾选 **played in the browser**。

### 页面设置（🧑，第一次）

在项目编辑页 **Embed options**：

| 设置 | 建议 |
|---|---|
| Viewport dimensions | 1280 × 720 |
| Fullscreen button | 勾选（我们页面自己也有全屏按钮，两个都在也没关系） |
| Mobile friendly | 不勾（PRD：电脑浏览器游戏） |
| SharedArrayBuffer support | 不勾（构建没开多线程） |
| Automatically start on page load | 可以不勾，让玩家先看到封面再点开始 |

存草稿后用 **View page** 按第 2 步的清单再测一遍。

---

## 第 5 步：哪些步骤需要你本人登录

| 步骤 | 原因 |
|---|---|
| 第 0 步做决定 | 只有你能定 |
| 新建公开仓库 `YellowBrickRoad-web` | 需要 GitHub 登录 |
| 第一次 `git push` 时的登录弹窗 | GitHub 凭据在你电脑上 |
| 打开 GitHub Pages 设置 | 需要仓库管理员 |
| 注册 itch.io、新建项目、上传 / 勾选、Embed 设置、公开 | 需要 itch.io 登录 |
| `butler login` | 授权 butler 用你的 itch 账号 |
| （以后）购买 GitHub Pro 或域名 | 付费 |

其余的（改 `WebBuild.cs`、构建、跑脚本、检查构建报告）Claude 都可以在本地会话里替你做。

---

## 第 6 节：Brotli 压缩和 GitHub Pages 的问题

**问题**：Unity 的 Brotli 构建把文件预先压好。浏览器要能直接用，服务器必须在响应里带上 `Content-Encoding: br`，告诉浏览器「这是压缩过的，先解压」。GitHub Pages **不允许设置响应头**，它把这些文件当成普通二进制（`application/octet-stream`）原样发出去。浏览器收到的就是一堆压缩数据，Unity 加载器解析失败，报类似 *Unable to parse Build/…framework.js.br … the server is not configured to serve Brotli compressed files* 的错误。itch.io 同样不能自己配响应头。

**三种解决办法**：

| 办法 | 下载大小 | 启动速度 | 能用的地方 |
|---|---|---|---|
| **Brotli + 解压缩回退**（Player Settings 里的 *Decompression Fallback*） | 最小（现在约 47 MB） | 浏览器没解压时，Unity 加载器用 JavaScript 自己解压，多花几秒，也用不上 WebAssembly 边下边编译 | 所有地方：GitHub Pages、itch.io、本地测试服务器；将来自己的域名配好响应头后，浏览器原生解压，就不再有额外开销 |
| 不压缩（Compression Format = Disabled） | 大很多，GitHub Pages 只会对部分文件类型临时做 gzip，最大的 `.data` 基本不会被压 | 无解压开销 | 所有地方，但国内下载会明显变慢 |
| Gzip + 回退 | 比 Brotli 大约 15–20% | 和第一种差不多 | 所有地方，但没有理由选它 |

**推荐：保持现在的 Brotli + 解压缩回退。** `WebBuild.cs` 已经这样设好了，不用改。理由：

1. PRD 10.5 / 10.6 把包体当硬上限，国内网速是最大的瓶颈，下载量最小的方案最重要；JS 解压多出的几秒远小于多下几十 MB 的时间。
2. 同一个构建能同时发 GitHub Pages、itch.io 和以后的自己域名，不用为每个平台单独构建。
3. 开了回退后，文件名后缀是 `.unityweb` 而不是 `.br`。以后上自己的域名时，只需在服务器上给 `*.unityweb` 加 `Content-Encoding: br`（Unity 手册 *Server configuration code samples* 有 Nginx / Apache / IIS 的写法），浏览器就会原生解压，速度达到最好。

另外两点：

- 现在约 47 MB 已经超过 PRD 10.5 主包 30 MB 的目标，发布前要再压（贴图、着色器变体、字体子集、音频）。这和发布流程无关，但别忘了。
- GitHub Pages 和 itch.io 在国内都慢（PRD 10.6），它们只是演示和海外渠道；国内玩家的主站方案（香港 CDN 或备案）还没定。

---

## 加载页的细节（给以后改的人）

- `index.html` 里的 `{{{ LOADER_FILENAME }}}`、`{{{ DATA_FILENAME }}}`、`#if USE_WASM` 等是 Unity 6 的模板变量，构建时由 Unity 替换。这些只能写在 `index.html` 里；`TemplateData/` 里的文件会原样复制，不经过替换。
- 页面在 Unity 启动前显示，那时游戏的字符串表还没加载，所以加载页的几句中英文写在 `TemplateData/storybook.js` 顶部，按浏览器首选语言选（`zh` 开头用中文，其余用英文）。游戏里的文字仍然只放在字符串表。
- WebGPU 检测：没有 `navigator.gpu` 或拿不到显卡适配器时，底部显示可关闭的提示，游戏照常启动（Unity 会用 WebGL 2）；连 WebGL 2 都没有时，显示「故事书没能打开」整页提示。加载出错也显示同一页，下面附一行英文错误原文，方便你截图给 Claude。
- Unity 的警告不再显示成红条，只写进浏览器控制台（F12）。
- 这个页面已在云端用无头 Chromium 测过（模拟加载器）：中文 / 英文切换、进度线、无 WebGPU 提示、加载失败页、全屏按钮。**真实 Unity 构建还没测过**，第 2 步的清单要在你电脑上走一遍。`publish-web.ps1` 云端没有 PowerShell，没跑过，第一次用请先加 `-DryRun`。
