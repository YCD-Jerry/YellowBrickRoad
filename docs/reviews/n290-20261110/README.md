# N-290 和 N-287：网页上树和深沟画不出来（第四章会话，2026-11-10 夜）

全部是编辑模式的数据检查和截图，没有试玩，也没有网页包验证。

## 结论

- **lodBias 不是树消失的原因。** 树最后一级 LOD 在 bias 1 下也要 1550 到 3390 米才剔除（`trees.txt`）；bias 只影响小东西（蘑菇 7 米、落叶 25 米、蕨 57 米）。按总指挥的决定，Mobile 档 lodBias 仍从 1 改为 3，让这些小东西在网页上也能放远。
- **编辑器里 Mobile 档"树全没了"是第一帧的假象，和档位无关。** 打开 World 和第四章地块后，先拍哪一档，哪一档的对岸树就缺（`bias_and_world.txt` 先拍 Mobile，Mobile 缺；`which.txt` 先拍 PC，PC 缺，之后 Mobile 正常）。关阴影、关雾、关交叉淡入、阴影距离 200、四级级联、强制 LOD0，都没有区别（`which.txt`）。单独一棵树在两档、10 到 120 米、每一级 LOD 下都画得出来（`lod_test.txt`）。
- **网页上"退后十米树就没了"在编辑器里复现不出来**，原因还没找到。要在网页包里查，比如开发版网页包里打印 LODGroup 的 size 和渲染器可见性。
- **N-287：两个着色器在网页的两个平台都能编过。** `YBR/Ch4Rock` 和 `YBR/Abyss`，WebGL2（GLES3x）和 WebGPU，网页第 0 档和 PC 档实际用到的关键字组合，加上项目里所有 YBR 着色器的基础变体：252 次编译，0 失败，0 错误（`compile_slim.txt`）。只有一条警告：Ch4Rock 声明了已弃用的 `_FORWARD_PLUS`。Ch4Rock 有 ShadowCaster、DepthOnly、DepthNormals（UsePass 自 Lit）；Abyss 只有 UniversalForward 一个 pass。网页第 0 档用前向渲染、不开深度预填充，所以缺 DepthOnly 不会让 Abyss 被剔掉。编译不是原因，网页上没画出来的原因同样要在网页包里查。

## 文件

- `n287_compile_slim.cs`、`compile_slim.txt`：精简版编译检查，自带 150 秒截止。
- `lod_test.txt` 和 `n290_lod_test.cs`：单棵树分档、分距离、分 LOD 的像素数。
- `bias_and_world.txt`、`n290_bias_and_world.cs`、`world_*_at_gulf.jpg`：改 bias，再在 World 场景里分档拍。
- `which.txt`、`n290_which.cs`：逐项关设置。
