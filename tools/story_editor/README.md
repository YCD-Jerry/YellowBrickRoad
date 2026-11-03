# 剧情编辑器

把游戏里所有的字（台词、旁白、提示、成就、菜单）列在一个本地网页上，点进去就能改。

**打开：** 双击 `打开剧情编辑器.bat`，浏览器会自己开。黑窗口别关，关了就停了。只听本机 `127.0.0.1`，不联网。要 Python 3，没有别的依赖。

## 怎么用

- 左边选章和类别，对白还能按说话人分。中间按剧情顺序一条一张卡。
- 点中文或英文直接改，点别处或按 Ctrl+S 就存，卡片上显示“已保存”。Esc 放弃这次改动。一格不能换行，回车等于改完。
- 来源标记：**Claude 写的** = 原创 + 未标注，也就是没有人声称它来自原著的字。鼠标停在标记上能看依据和文档行号。
- 全文搜索总是搜全部章节，也搜 key 和备注。
- **备注给 Claude** 和 **想删掉** 存在 `docs/story_notes.tsv`（key、delete、note、time；备注里的换行写成 `\n`），下次打开还在。这个工具不真删，真删要改代码：把这个文件交给 Claude 就行。
- **本次改动** 列出这次启动以来改过的每一格，能撤销。关掉黑窗口后这份列表就没了（字已经写进 tsv，`git diff` 还看得到）。
- 占位符 `{0}` 或 F 键提示被改掉时，卡片上会提醒，但不拦。英文太长放不放得下不检查。
- 点台词上的说话人，跳到那个名字那一条。换人说这句话要改代码，写备注告诉 Claude。

**改完要在 Unity 里跑 `YBR/Setup/3. Import Localization Tables`，或者告诉 Claude。** 工具自己不碰 Unity。

## 给 Claude 看的

| 文件 | 做什么 |
|---|---|
| `rules.py` | 所有推断规则都在这：类别、说话人、来源、剧情顺序、提醒 |
| `server.py` | 本地服务和读写 |
| `index.html` | 界面，无外部依赖 |
| `test_story_editor.py` | 在临时副本上测往返字节不变、只改一行、冲突、备注和本机校验 |

**写文件的约定：** 其他会话也在改这些 tsv，所以每次保存都重新读磁盘，只换那一格，别的字节（注释、行尾、结尾换行）原样写回。如果磁盘上这一格和页面看到的不一样，就提示冲突让人选，不覆盖。Ch3.tsv 是 CRLF，其余是 LF，都保持原样。

**推断依据：**

- 类别先看 key（`_obj_`、`_prompt_`、`_hint_`、`_spk_`、`ach_`、`intro_N`、`end_N`……），再看 Director 代码：`ShowNarration` 里的是旁白页，`(null, L("key"))` 是旁白字幕，`(TinMan, L("key"))` 是对白。推不出的进“其他”。
- 剧情顺序从 Director 的 `Start` 按 `yield return` / `StartCoroutine` 展开。事件触发的可选内容排在章末，分支按写的先后算，是近似。
- 来源读 `docs/chapters/` 的审阅表和列表，只读 key 后面的标注。文档没提到的是“未标注”。**这些标记只说明文档怎么写，没有和原著逐字核对过。**

**测试：** `python test_story_editor.py`。看界面时用副本：`python server.py --root <副本目录> --port 8799 --no-browser`，副本里要有 `Assets/_Project/Localization/Source`、`Assets/_Project/Scripts/Narrative` 和 `docs/chapters`。
