# 代码审查报告 · 2026-10

范围：`Assets/_Project/Scripts/` 下全部 C# 脚本（Core、Gameplay、Narrative、UI、Audio、Editor），基于 `main` 2026-10-25 的版本。
方式：只读审查，云端没有 Unity 编辑器，**以下问题都没有在编辑器或浏览器里复现过**，是读代码推出来的。每条都写了触发步骤，请本地 Claude 修之前先按步骤复现一次。
只保留有把握的真问题，按严重程度排序；风格类意见一律不写。

| # | 严重 | 问题 | 位置 |
|---|---|---|---|
| 1 | 高 | 淡入期间打开暂停菜单，恢复后整段关卡鼠标无法再锁定（不能转视角），暂停中点按钮还会把鼠标锁住 | `Ch0Director.cs:116-117`、`PauseMenu.cs:89-90 / 103` |
| 2 | 中 | 暂停菜单打开时按 F 会把木棍扔出去 | `Ch0Director.cs:281` |
| 3 | 中 | 冷启动进主菜单时，设置页显示的是默认值而不是存档值；标题页切换语言后设置页也不刷新；地图节点的解锁状态也在存档加载前计算 | `GameSettings.cs:46`、`SettingsPanel.cs:57`、`MainMenu.cs:87-88` |
| 4 | 低 | 语言在 `GameSettings.Apply` 之外被改时（发布版里也有的 L 调试键），语言按钮、Logo、设置页不刷新，下一次改任何设置又会把语言切回去 | `DebugHotkeys.cs:17-18`、`Ch0GrayboxBuilder.cs:204` |
| 5 | 低 | 拖动设置滑条时每帧都 `PlayerPrefs.Save()`，网页版每次都触发一次 IndexedDB 同步 | `SettingsPanel.cs:61-66 / 70-75` |

---

## 1. 【高】淡入期间打开暂停菜单 → 恢复后鼠标锁不上，整段 Kansas / 飞屋都不能转视角

**位置**
- `Narrative/Ch0Director.cs:116-117`（开场旁白后）、`:212-213`（飞屋旁白后）：`yield return m_Hud.FadeTo(0f, 1.5f); SetPlayerControl(true);`
- `UI/PauseMenu.cs:89-90`（打开时记下 `m_AllowLockBefore` 并 `SetAllowLock(false)`）、`:103`（关闭时 `SetAllowLock(m_AllowLockBefore)` 原样恢复）
- `Core/CursorController.cs:53`（只要 `m_AllowLock` 为真，点一下左键就锁鼠标）
- `Gameplay/CameraLookDriver.cs:42`（只有鼠标被锁住时才读视角输入）

**出了什么问题**
`Hud.FadeTo` / `FadeGroup` 用的是 `Time.unscaledDeltaTime`，所以 `Time.timeScale = 0` 时淡入照样跑完，跑完之后导演马上调 `SetPlayerControl(true)` → `m_Cursor.SetAllowLock(true)`。这时暂停菜单还开着，它在打开那一刻记下的 `m_AllowLockBefore` 还是 `false`。于是：

1. 菜单开着时 `AllowLock` 已经变成 `true`。玩家在菜单上按下左键（点"继续""设置"都一样），`CursorController.Update` 会在按下那一帧把鼠标锁住、隐藏光标。网页版里光标消失，菜单基本没法再用鼠标点。
2. 点"继续"后 `Close()` 把 `AllowLock` 恢复成打开时记下的 `false`，并且解锁鼠标。之后整段 Kansas 再点鼠标也锁不上，`CameraLookDriver` 不读视角输入，**玩家只能 WASD 走，不能转镜头**；视角教程要等 20 秒超时才消失。直到 0-6 / 0-7 的下一次 `SetPlayerControl(true)`（也就是飞屋那段）才恢复，而飞屋那段又有同样的窗口。

**触发场景（很容易碰到）**
开场最后一页旁白按 Esc 跳过 → 旁白 0.35 秒淡出，`NarrationShowing` 变回 `false` → 玩家顺手再按一次 Esc（或者在网页版里此时并没有锁鼠标，直接按 Esc）→ 暂停菜单在 1.5 秒的画面淡入期间打开 → 等一两秒淡入跑完 → 点"继续"。结果：之后 Kansas 整段都转不了视角。龙卷风过场后的飞屋旁白结束时也一样。

**建议修法**
不要让暂停菜单"记下并恢复"导演的状态，改成两个互不覆盖的开关：
- `CursorController` 加一个暂停时的阻断：`Update` 里 `if (GamePause.IsPaused) return;`（放在 LockLost 检测之后、点击上锁之前），或者加一个独立的 `Blocked` 属性给 `PauseMenu` 用；真正能否上锁 = `m_AllowLock && !Blocked`。
- `PauseMenu.Open` 只设阻断并 `Unlock()`，`Close` 只清掉阻断；删掉 `m_AllowLockBefore` 的保存和恢复。这样暂停期间导演怎么改 `AllowLock` 都会在恢复时生效。

---

## 2. 【中】暂停菜单打开时按 F，木棍会被扔出去

**位置**：`Narrative/Ch0Director.cs:281`
```csharp
yield return new WaitUntil(() => GameInput.Interact.WasPressedThisFrame() && m_Player.InputEnabled);
```

**出了什么问题**
`WaitUntil` 每帧都会检查，和 `Time.timeScale` 无关。暂停时 `m_Player.InputEnabled` 不会变（暂停菜单只改 `GamePause.IsPaused`），所以这个条件在暂停中照样成立。`PlayerInteractor` 已经判断了 `GamePause.IsPaused`（`PlayerInteractor.cs:38`），这里漏了。

**触发场景**
捡起木棍（屏幕显示"扔"的提示）→ 按 Esc 打开暂停菜单 → 按 F。导演会执行 `ThrowStick()`：木棍脱手、设好速度、托托叫一声、提示消失；因为物理暂停，木棍悬在空中，点"继续"后才飞出去。玩家没想扔却扔了，而且是在菜单里。

**建议修法**
条件里加 `&& !GamePause.IsPaused`。顺手检查以后新增的"等按键"协程，统一用一个 `PlayerCanAct()` 之类的判断（`InputEnabled && !GamePause.IsPaused`）。

---

## 3. 【中】冷启动时 GameSettings 在 Awake 之后才加载：主菜单设置页显示默认值、语言切换后不刷新、地图节点解锁状态算错

**位置**
- `Core/GameSettings.cs:46`：`[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] Boot()` 才 `Load()`。`AfterSceneLoad` 在第一个场景所有物体的 `Awake` / `OnEnable` **之后**、`Start` 之前执行。
- `UI/SettingsPanel.cs:57`：`OnEnable() => Sync();`
- `Editor/MenuUi.cs:325` 起 / `MenuBuilder.cs:57-59`：主菜单的设置页物体在场景里一直是激活的（只用 CanvasGroup 的 alpha 隐藏），所以它的 `OnEnable` 只在场景加载时跑一次。
- `UI/MainMenu.cs:132-136`：`OpenSettings()` 只切画面，不刷新设置页。
- `UI/MainMenu.cs:87-88`：`Awake` 里 `m_Nodes[i].Setup(i, IsOpen(i), Select)`，`IsOpen` 读 `GameSettings.UnlockedChapter`。
- 网页版第一个场景就是 `MainMenu`（`MenuBuilder.ApplySceneList`），所以每次打开网页都是冷启动。

**出了什么问题和触发场景**
1. **设置页显示默认值**：玩家上次把主音量调到 0.3、打开了"反转 Y 轴"、选了"流畅"画质。下次打开网页 → 主菜单 → 设置：滑条显示 1 / 0.8 / 1 / 1，反转显示"关"，画质显示"精细"，语言按 `CurrentLanguage()` 在本地化还没初始化时的结果显示。实际生效的值是对的（`Boot` 之后已经按存档应用），只是显示错。玩家点一下"反转"，实际值从"开"变"关"，显示还是"关"，看起来像没反应。拖任何一个滑条后 `Commit → Sync` 才全部纠正。
2. **语言切换后设置页不刷新**：标题页点"English" → `CycleLanguage → Apply`，界面变英文 → 进设置：语言那一行仍显示"中文"（设置页没订阅 `GameSettings.Changed`，也没重新 `Sync`）。
3. **地图节点**（潜在，第 1 章场景做出来后就会出现）：存档里已解锁第 1 章，冷启动时 `Awake` 用的是默认的 `UnlockedChapter = 0`，第 1 章节点被画成灰色雾状；而 `Start` 里的 `Select` 和"出发"按钮用的是已加载的值，所以会出现"节点是灰的，但能出发"的矛盾。目前 `k_ChapterScenes` 只有 Ch0，所以还没表现出来。

**建议修法**
- 把 `GameSettings.Boot` 改成 `RuntimeInitializeLoadType.BeforeSceneLoad`（`PlayerPrefs`、`QualitySettings`、`AudioListener` 在这时都能用；网页版的 PlayerPrefs 在运行时启动前已经从 IndexedDB 读入）。这一处能同时修好 1 和 3。
- `SettingsPanel` 在 `OnEnable` 订阅 `GameSettings.Changed += Sync`、`OnDisable` 退订（或者 `MainMenu.OpenSettings` 里主动调一次公开的 `Sync()`），修好 2。
- `MainMenu` 的节点 `Setup` 挪到 `Start` 里也可以，作为双保险。

---

## 4. 【低】语言在 `GameSettings.Apply` 以外被改时，界面不同步，而且会被"弹回去"

**位置**
- `Core/DebugHotkeys.cs:17-18, 24-35`：L 键直接改 `LocalizationSettings.SelectedLocale`，不改 `GameSettings.Language`、不保存、不触发 `GameSettings.Changed`。
- `Editor/Ch0GrayboxBuilder.cs:204`：`DebugHotkeys` 无条件加进序章场景，**网页发布版里也有**（F5 重开场景同理）。
- `UI/MainMenu.cs:243-253`、`UI/SettingsPanel.cs:85-86`：语言按钮、Logo、设置页语言行都只在 `GameSettings.Changed` 或 `Sync` 时刷新，没人监听 `LocalizationSettings.SelectedLocaleChanged`。

**触发场景**
已存档语言为中文 → 进序章 → 不小心按到 L，界面变英文 → Esc → 设置：语言行仍显示"中文"（`CurrentLanguage()` 返回的是存档里的 `Language`）→ 拖一下音量滑条：`Apply → SelectLocale()` 把语言切回中文。玩家会觉得语言"自己乱跳"。

同样的问题也可能出现在第一次打开游戏时（存档语言为空、由包的 `SystemLocaleSelector` 按浏览器语言选）：`MainMenu.Start` 调 `RefreshLanguageLabel` 时如果本地化还没初始化完，按钮和 Logo 按 `CurrentLanguage()` 当时的结果显示，初始化完成后不会再刷新。这一条取决于初始化快慢，请在英文浏览器里第一次打开时留意一下中文 Logo + 英文界面同时出现的情况。

**建议修法**
- `DebugHotkeys` 只在 `Debug.isDebugBuild` 或 `UNITY_EDITOR` 时生效（或者 builder 里只在开发构建添加）；L 键改为走 `GameSettings.Language = ...; Apply(); Save();`。
- `MainMenu` 和 `SettingsPanel` 额外订阅 `LocalizationSettings.SelectedLocaleChanged`（在 `OnDestroy` / `OnDisable` 退订），本地化初始化完成或语言被任何途径改动后都刷新一次。

---

## 5. 【低】拖滑条时每帧保存，网页版每次都同步一次 IndexedDB

**位置**：`UI/SettingsPanel.cs:61-66`（`onValueChanged` 每次都 `Commit`）、`:70-75`（`Commit` = `Apply` + `Save` + `Sync`）、`Core/GameSettings.cs:77`（`PlayerPrefs.Save()`）。

**出了什么问题**
拖动滑条时 `onValueChanged` 每帧触发，于是每帧都 `PlayerPrefs.Save()`。网页版的 PlayerPrefs 存在 IndexedDB，每次 `Save` 都会触发一次文件系统同步；一秒拖动就是几十次同步，低端机上可能卡顿，控制台也可能出现 Emscripten 的 "FS.syncfs operations in flight at once" 警告。同时每帧都重新 `Set` 两个 LocalizedTMP（`Sync` 里的反转和画质），也是白做的工作。

**触发场景**：网页版设置页里来回拖主音量滑条。

**建议修法**
滑条变化时只改值并 `Apply()`（音量需要实时听到），保存放到松手时（给滑条加 `EventTrigger` 的 `PointerUp`，或在 `SettingsPanel.OnDisable` / 点"返回"时统一 `Save()`）；按钮类选项（语言、反转、画质）照旧立即保存。

---

## 检查过、没有发现问题的部分

以下是任务里点名要查的项目，读过后认为目前没有问题，记下来免得重复检查：

- **静态状态 / 关闭域重载**（项目开启了 Enter Play Mode Options，域和场景都不重载）：`GameInput`（`SubsystemRegistration` 时释放旧 map，所有使用者 `Awake` 里 `EnsureEnabled`）、`GamePause`、`Interactable.s_Active`、`WindController.GlobalIntensity` 都会在进入播放时重置；`GameSettings` 每次进入播放都会重新 `Load`；`AudioDirector.Instance` 在 `OnDestroy` 清空，所以 `Instance?.` 不会碰到 Unity 假 null；`MainMenu` 对 `GameSettings.Changed` 的订阅在 `OnDestroy` 退订。
- **暂停与换场景**：`PauseMenu.OnDestroy` 在菜单开着时会恢复 `timeScale` 和 `AudioListener.pause`；"回到地图"和 F5 重开都安全；`MainMenu.Awake` 也会把 `timeScale`、`AudioListener.pause`、`GamePause`、光标全部复位。
- **旁白跳过**：Esc 在旁白期间只跳页、不开菜单（`PauseMenu.CanOpen` 看 `NarrationShowing`，而 `NarrationShowing` 只在协程里改，所以和两个 `Update` 的执行顺序无关）；标题卡和第一页旁白之间没有 `NarrationShowing = false` 的空档。
- **网页版 Esc**：`CursorController` 用 `m_Held` 区分"浏览器还没批准锁定"和"锁定被浏览器解除"，导演自己解锁时先清 `m_Locked`，不会误报 `LockLost`。
- **NavMesh**：场景里只有 Dog 类型一张 NavMesh（飞屋在加载时是激活的，会一起烘焙），所以 `NavMesh.SamplePosition(..., NavMesh.AllAreas)` 不带 agent 类型也不会采到别的网格；`WalkTo` 用了带 `agentTypeID` 的过滤器；`CompanionFollower` 在 agent 关闭时直接返回，托托掉进活板门期间不会报错。
- **主菜单画面切换**：`SwitchTo` 被打断时，半透明的画面会在下一次切换里被隐藏或作为 `from` 淡出，不会留下可点的隐藏画面。
- **假 null**：`AudioDirector.Awake` 里取 `AudioLowPassFilter` 已经用 `TryGetComponent`，没有 `??` 误用；`ProjectSetup` 里的 `??` 作用于查询返回的真 null，没问题。
