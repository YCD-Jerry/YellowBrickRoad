# 大地图 C 步：各章会话的改动清单

> 大地图会话发，总指挥 2026-10-28 晚批准。设计见 `docs/BIGMAP_DESIGN.md`（先读第 3.2 节和第 8 节）。画面以 `docs/REFERENCE_SAC.md` 为准。
> A、B 步已推送（f9864fe）：`TileExport`、`WorldLayout`、`ChunkRoot`、`WorldCast`、`WorldStory`，以及 `StoryDirector`/`RoadPath`/`GrassField`/`OzLand`/`Hud` 的世界模式接口。`MenuBuilder.k_UseWorld` 现在是 false，D 步之前大地图不会被打开。

## 硬规矩

1. **单章场景必须和现在完全一样。** 菜单项 `YBR/Build/Chapter N` 照旧建单章场景，所有世界相关的东西只在 `asTile == true` 或 `InWorld` 为真时生效。改完重建单章场景，拿编辑模式截图和改前对比。
2. 只改自己的 builder、`OzPropsN`（第四章）和导演；共享脚本缺什么，找大地图会话，不要自己改。
3. 编译、重建前跑 `D:\GameDev\_eval\guard.ps1`，先 `SaveOpenScenes()`；导演和 builder 一次改完再编译。
4. 只 `git add` 自己的文件（提交前用 `git diff --cached --name-only` 看一眼，别带上别人已经暂存的文件）；以 YCD-Jerry heliex626@gmail.com 提交，带 Co-Authored-By 行，推送后 `git status -sb` 确认没有 ahead。
5. 用户负责试玩；你不进播放模式。

## A. builder（每章都做）

```csharp
[MenuItem("YBR/Build/Chapter N (...)")]
public static void BuildChapterN() => BuildChapterN(false);
public static void BuildChapterNTile() => BuildChapterN(true);     // 大地图会话的 YBR/Build/World 用反射调它，名字照这个写

static void BuildChapterN(bool asTile)
{
    using var tile = TileExport.Begin(N, asTile);      // 地块：OzLand 起伏在接缝 20 m 内降到 0；单章：什么都不做
    ...（原来的构建代码）...
    // 穿过接缝的那条黄砖路（只有这一条）：
    s_Road = Curve(TileExport.SeamRoad(k_RoadBends));
    ...
    if (asTile) { TileExport.SaveTile(scene, N); return; }     // 放在原来 SaveScene 之前
    EditorSceneManager.SaveScene(scene, k_ChNScenePath);       // 单章：照旧
    ...
}
```

- `TileExport.SeamRoad` 在单章构建时原样返回，地块构建时在接缝处加直段（会去掉离锚点 13 m 以内的弯点）。锚点在 `Scripts/World/WorldLayout.cs`，要改先找大地图会话。
- `TileExport.Cast(伙伴根物体, CastRole.X)`：给本章建出来的每个伙伴（稻草人、铁皮人、狮子）加标记。**两次构建都加**（单章里只是一个空组件）。托托不用标。
- `TileExport.Drop(go)`：地块里不要、但 `SaveTile` 认不出来的东西（远处的地标、横在接缝上的东西）。单章构建时什么都不做。
- `SaveTile` 自动去掉多萝西、托托、玩家镜头、HUD、暂停菜单、EventSystem、太阳、全局 Volume、云、导演物体上的 Cursor/DebugHotkeys/AudioDirector；切地面；去掉接缝外的东西和挡路的隐形墙；摆到地图位置；存 `Assets/_Project/Scenes/World/ChN_Tile.unity`。**看控制台里它打印的 `REBIND` 清单**：每一条都要在导演的 `BindCast` 里补上（或者告诉大地图会话，由 `WorldRig` 提供）。
- **两侧的隐形墙**要一直延伸到接缝（地块里接缝两头是开的，下一章接着）。接缝 25 m 内横在路上的墙会被自动去掉；如果本章的边界是一圈（例如半径 48 m 的圆），地块构建时要改成沿路两侧一直到接缝的走廊。
- 每个放进场景的东西照旧定碰撞体；伙伴等待点照旧让开门口和互动点 1.5 m。

## B. 导演（每章都做）

```csharp
IEnumerator Start()
{
    // 1. 只动本章物体的准备工作（关互动点、藏 NPC……）放最前面：地块会提前很远加载，这时还轮不到本章。
    ...
    // 2. 等轮到本章（单章场景里这一行不执行）。
    if (InWorld) yield return WaitForTurn();
    // 3. 碰多萝西、HUD、镜头、灯光、音乐的，全部放在这之后。
    OpeningBlack();                                   // 原来的 m_Hud.SetFadeInstant(1f)
    SetPlayerControl(false);
    ...
    yield return OpeningTitle(L("chN_title"), N);     // 原来的 m_Hud.ShowTitleCard(...)：走过接缝时是不黑屏的顶部横幅
    yield return m_Hud.ShowNarration(...);            // 开场旁白页照用
    yield return OpeningFadeIn(1.5f);                 // 原来的 m_Hud.FadeTo(0f, 1.5f)
    ...
    // 结尾：原来的 CompleteChapter + SetContinueText + ShowNarration(end_card) + LoadScene 四行换成：
    yield return EndChapter(N, L("chN_end_card"));
    // 在大地图上它会淡回画面、把控制交还给她；之后让伙伴跟上（如果本章结尾让他们站住了）。
}

protected override void BindCast() { ... }          // 把伙伴字段指向 WorldCast 里正在跟着的那个
protected override void ApplyDoneState() { ... }    // 本章已完成时地块被重新加载：摆成演完的样子，关掉互动点，不重放
```

- **单章场景完全不变的检查**：`OpeningBlack`/`OpeningTitle`/`OpeningFadeIn`/`EndChapter` 在单章里和原来那几行逐字等价；`WaitForTurn` 不执行。
- **世界坐标和本章坐标**：本章的折线、`OzLand` 都是本章坐标。导演里直接拿世界位置去查 `OzLand` 的地方改用 `GroundAt(worldPos)`；拿世界位置和本章折线比的地方先 `ChunkRoot.Of(this)?.ToLand(p)`（为 null 时就是单章，原样用）。`RoadPath.Locate/PointAt` 已经自己换算了。
- **雾**：`RenderSettings.fogDensity = x` 改成 `SetFog(x)`；开头记"本章原来的雾"的 `RenderSettings.fogDensity` 改成 `ChapterFog`，并且放到 `WaitForTurn` 之后。
- **伙伴入队**：他正式开始跟随的那一刻调 `WorldCast.Adopt(CastRole.X, 他的根物体)`（单章里什么都不做）。之后其他地块里他的副本会被删掉，`BindCast` 会被再次调用。
- **伙伴暂时挂到别的物体下**（骑狮子、上桥）：结束后要放回原来的父物体，不要留在本章的物体下面，否则地块卸载时会把他一起带走。
- 回头规则：玩家最多回到上一块；`ApplyDoneState` 只需要让上一章看起来"演完了"。

## C. 做完以后

1. 重建单章场景，编辑模式截图和改前对比（应该一模一样）。
2. 用 `Ch0GrayboxBuilder.BuildChapterNTile()` 建地块（`unity command editor invoke_menu` 调不到没有菜单的方法，用 `script eval_file` 调；或者临时加菜单 `YBR/Build/Tiles/Chapter N`，可以留着）。看控制台的 `[YBR] Tile ChN` 报告，把所有 `REBIND` 处理掉。
3. 提交推送，用 SendMessage 告诉大地图会话（抄送总指挥）：提交号、`REBIND` 怎么处理的、本章还有什么问题。
