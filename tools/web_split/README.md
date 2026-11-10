# 网页拆包的分析脚本

只读，不开 Unity，不改工程。结论写在 `docs/WEB_PACKAGING.md`。

先建一个输出文件夹，下面叫 `OUT`。需要 UnityPy 和 brotli 的用 `uv` 跑，代理连不上就去掉代理再试。

```bash
uv run --no-project --with UnityPy python -I tools/web_split/dump_build.py OUT/build_objects.json D:/GameDev/YBR_Release/Builds/Windows/YellowBrickRoad_Data
python -I tools/web_split/webgroups.py OUT/sigs.json
```

| 脚本 | 做什么 | 读什么 |
|---|---|---|
| `dump_build.py` | 列出播放器数据文件里每个对象的真实大小和格式，写成 `build_objects.json` | Windows 构建的 `*_Data` |
| `real_top.py OUT/build_objects.json` | 按文件和格式汇总，列最大的贴图、网格 | 上一步的输出 |
| `check_formats.py <Data 文件夹> OUT/build_objects.json` | 核实格式没判错：存储大小对得上格式，再看原始字节 | 同上 |
| `webgroups.py OUT/sigs.json` | 从 11 个场景和 `Resources` 顺着 guid 走引用，算“被哪些场景引用”。大工程要跑好几分钟 | 工程文本资产 |
| `groups_real.py OUT`、`final_nums.py OUT`、`groups_final.py OUT`、`peaks.py OUT` | 把实测大小对到引用集合，算分组、入口、接缝峰值。`OUT` 里要有上面两个文件 | 同上 |
| `web_old.py OUT <*.data.br 或 *.data.unityweb>` | 解压网页 data，看贴图格式和 Brotli 压缩率 | 网页构建 |
| `dump_web.py OUT/web_objects.json <webgl.data>` | 和 `dump_build.py` 一样，读网页构建。用克隆的 `Library/Bee/artifacts/WebGL/webgl.data` 不用解压 | 网页构建 |
| `compare_builds.py OUT/build_objects.json OUT/web_objects.json` | 比两边的类型、格式、贴图尺寸，列树贴图 | 上两步的输出 |
| `web_ratio.py <webgl.data> [每类 MB] [Brotli 质量]` | 每类内容抽样测 LZ4 和 Brotli 压缩率，并列大网格的顶点格式和大着色器的名字。要 `--with lz4 --with brotli` | 网页构建 |
| `download_chain.py OUT/web_objects.json` | 第一包每一步的原样大小和下载量。压缩率写在脚本开头，来自 `web_ratio.py` | 上面的输出 |
| `bundle_dupes.py OUT/data.json OUT/pack.json [OUT/baseline.json]` | 包里哪些东西 data 里也有（存了两份），按类型和最大的 30 项列出。两边都先用 `dump_web.py` 解析 | 拆包构建 |
| `pack_overlap.py BUILD MANIFEST [场景,场景 …]` | 所有包之间的同名资源（存了几份）；每组场景要下载哪些包，LZ4 和解开后各多大。`MANIFEST` 是 `WebStep1Notes/web_split_manifest.txt` | 拆包构建 |
| `picture_fix.py OUT/objects.json` | 没压缩的图拉伸到 2 的幂或关 mip 后各多大 | 任一解析结果 |
| `format_law.py OUT/build_objects.json` | 按导入设置交叉统计真实格式：什么设置才真的压缩 | 上一步的输出和 `.meta` |
| `artifact_scan.py <Library> <开始时间> <结束时间> [贴图名...]` | 看某段时间内导入产物的贴图格式，时间用 ISO 格式 | 克隆的 `Library/Artifacts` |

**读结果要注意：**

- 贴图、音频、字体是实测按名字对上的；网格按实测总量和源文件大小分摊，只是估算。
- `groups_*.py`、`peaks.py` 的网页列是“Windows 实测 + 网页导入上限”的推算，写于基线之前：网格要加约 24%，音频是 84 MB。
- 网页 data 里已经是 LZ4，“data 的 Brotli 压缩率”不等于“原样到下载”，后者看 `web_ratio.py`。
- 工程路径写死为 `D:\GameDev\YellowBrickRoad`（在 `webgroups.py`、`groups_real.py` 开头）。
