# YellowBrickRoad — notes for Claude

A Unity 6.3 URP web game (WebGPU) adapting the 1900 *Wonderful Wizard of Oz*, never the 1939 film (silver shoes, not ruby slippers; no film visuals or lines). Reply to the user in Chinese (user decision 2026-10-27 evening, "以后给我说中文"; it replaces the same-day English-only rule; team files stay in Chinese). One Claude session ("黄砖路总指挥", Fable 5.1, since the evening of 2026-10-27) is the commander: it gives other Claude sessions orders directly (SendMessage), posts Codex/GPT orders in CHANNEL.md, assigns shared-file ranges, and decides when GPT needs new orders. Since the morning of 2026-10-28 (user decision: Fable burns too much quota) the hands-on work is done by Opus 5.5 High sessions named 第一章…第五章, one per chapter, each owning its chapter's files (`ChNBuilder`, `OzPropsN`, `ChNDirector`, `ChN.tsv`, `docs/chapters/chN_*`); the user playtests and gives feedback in those sessions directly; the commander (Fable) only reviews, dispatches and decides; shared scripts stay with the "沿着黄砖路" session and are changed only on the commander's say-so. See TEAM.md §3. The user holds a licence for "Over the Rainbow" (the composition); a recording needs its own master licence.

## 分工（2026-10-27 晚，用户最终决定）

所有开发都由 Claude 完成：Unity、C#、场景生成器、Blender 脚本、角色进游戏、**动画与动效**、git。GPT/Codex 只出图（概念图、插画、字图）和做简单的活（找现成素材、校对文字），只改 `SourceArt/`，不改 Unity、代码、Blender 脚本和场景，不运行 git。用户原话（总指挥会话）：「确认：所有开发（包括动画）都归 Claude，GPT/Codex 只出图和做简单的活。」这条取代同日早些时候"动效归 Codex"的安排。动效仍按 motion-lab 的 brief、固定时间采样和 render-look-fix 流程做；玩家自由镜头和"用户负责试玩"规则优先。

## Where things are

- **Read `SourceArt/TEAM.md` first.** It is the shared brief for every AI on the project: goal, roles, file ownership, collaboration rules, message board and decision log. Update its progress section and message board when you finish a step, and record user decisions there.
- Design doc: `docs/PRD.md`. Chapter scripts: `docs/chapters/`. Art: `SourceArt/STYLE_GUIDE.md` (style B chosen) and the task board `SourceArt/ART_QUEUE.md`.
- Scenes are generated from code; never hand-edit the `.unity` files:
  - Main menu: `Scripts/Editor/MenuBuilder.cs` + `MenuUi.cs` → menu `YBR/Build/Main Menu`.
  - Prologue: `Scripts/Editor/Ch0GrayboxBuilder.cs` → `YBR/Build/Prologue (Ch0) Graybox`.
  - Chapter 1: `Scripts/Editor/Ch1Builder.cs` → `YBR/Build/Chapter 1 (The First Day in Oz)`. Its terrain is `Scripts/Gameplay/OzLand.cs`; the brick roads are bent at load by `RoadPath.cs` from modules made by `SourceArt/blender/build/road_build.py` (run Blender headless with `-b --factory-startup --python ... -- --root D:/GameDev/YellowBrickRoad`).
  - The pause menu is built into each chapter scene, so a menu change means rebuilding all three.
- Text lives in `Assets/_Project/Localization/Source/*.tsv` (key, zh-Hans, en); import with `YBR/Setup/3. Import Localization Tables`. Never hard-code player-facing text.

## Working with the user

- **User decision, evening of 2026-10-27: Claude does all development, motion included.** Animation, cutscene movement, camera moves, UI transitions and effects are Claude's, done with the motion-lab skill. GPT/Codex only deliver images and small jobs, ordered through `SourceArt/CHANNEL.md` and `ART_QUEUE.md`. The commander session assigns shared files (`Ch1Builder.cs` etc.) before anyone edits them.

- **The user does all the testing.** Don't playtest or drive play mode. Compile checks and data checks (`unity command script eval_file` reading the scene) are fine. When tuning how things look (lighting, materials, layout), edit-mode screenshots from editor cameras, compared against references, are fine too ("调画面效果时你自己在编辑器里截图对照，不算试玩"); never use them to test gameplay. Write, check, commit, push, then tell the user what to look at.
- **Play mode:** if Unity is playing when you need to rebuild, you may stop it yourself (`EditorApplication.isPlaying = false`) without asking, and say so. Rebuilding or recompiling while playing fails or throws errors. **Gate every recompile, rebuild or reimport on a hard check** that stops the command when `EditorApplication.isPlaying` is true (e.g. `D:\GameDev\_eval\guard.ps1`, exit code 3); printing the state is not enough: on 2026-10-27 that broke the user's play session twice. If the user is playing, do other work and come back.
- **Work continuously**: chain review → integrate → check → commit → next task; stop only for purchases, logins or creative decisions with no sensible default. Web size is not a worry for now.
- **Never take the camera away.** Story scenes may hold Dorothy still (`SetPlayerControl(false)`), but the player can always look round. Lines spoken while she can walk move on by themselves (`Musing`), since nothing tells the player to press Space.
- **Colliders:** decide one for every object placed, and say so in the commit. Solid: rocks, bushes, tree trunks, fences, furniture, buildings, door leaves in every state (open too), characters and Toto (kinematic). Not solid: grass, flowers, pebbles, water, effects. NavMesh is baked from physics colliders, so moving things go on the ignored layer.
- **Check imported models' real size** in the scene (a placement once overwrote the tree pack's x100 root and every tree was 5 cm tall).
- **Prefer ready-made assets**: free CC0 packs (Quaternius, Poly Haven, Kenney…) before modelling or generating art yourself; record licences. Characters come from Tripo (the user logs in and spends credits).
- **Never model characters or complex buildings yourself** (user decision 2026-10-27): graybox them as plain boxes and get the real model from Tripo (GPT turnaround → Tripo). Most of the Emerald City will be Tripo too. The same goes for props like the sunflowers, Munchkin houses and fences (user, later that evening, to the commander): hand-built ones are placeholders that Tripo versions replace at the same path. **Gaits must look normal** (user, same evening): Dorothy walks like an ordinary twelve-year-old, NPCs like ordinary people; neutral Mixamo clips, stride matched to speed, modest arm swing, checked with fixed-time samples; this replaces the earlier "Dorothy always runs" choice.
- **Lettering is GPT's job.** Every decorative word (titles, menu words, chapter names) is ordered from GPT as an image (`LT_<key>_zh/en.png` in `SourceArt/concept/lettering/`); don't imitate it with fonts. Talk to GPT through `SourceArt/CHANNEL.md` (newest message first) and `ART_QUEUE.md`.
- Menu buttons are words only (no plate behind them); they swell slightly on hover.
- Interact key is always **F**, in code, prompts and docs.
- The user handles logins and purchases; never type passwords.

## Tools

- Drive the editor with `unity command <group> <cmd> --param value` and `UNITY_PROJECT_PATH=D:\GameDev\YellowBrickRoad` (e.g. `script recompile`, `script recompile_status`, `editor invoke_menu --path "..." --timeout 900`, `script eval_file --file D:\GameDev\_eval\x.cs`, `console get`). Eval files must live outside the sandboxed temp folder, e.g. `D:\GameDev\_eval\`. Open the project with `unity open D:/GameDev/YellowBrickRoad` (Unity Hub is installed too).
- The user is always on a VPN: when a download, login or API call can't connect, pass the local proxy `http://127.0.0.1:10090` (`--proxy`, `HTTPS_PROXY`) first.
- Only Claude runs git. Commit as `YCD-Jerry` with the main email; messages end with the Co-Authored-By line. The user merges PRs.
- **GitHub is the project's only backup** (the Claude account could be lost at any time): push after every commit, and write every decision or learned workflow into the repo (TEAM.md, `docs/RECOVERY.md`), never only into chat or local memory. `docs/RECOVERY.md` explains how to resume on a new account or machine; `docs/claude-setup/` holds copies of the global CLAUDE.md, settings, the motion-lab skill and Claude's memory notes, so refresh them when those change.
- Project skill `.claude/skills/blender-image-to-3d` (MIT, from majidmanzarpour/blender-game-skills, reviewed 2026-10-24: no network, no subprocess). Our meshes come from Tripo, so use it mainly for its gates on Tripo output: `review_render.py` + `compose_review.py` against the Codex turnaround, `validate.py` (tri budget, UVs, weights), `export_delivery.py` (FBX for Unity) and `roundtrip.py`. Blender binary: `C:\Program Files\Blender Foundation\Blender 5.2\blender.exe` (set `BLENDER_BIN` to it). Run `compose_review.py` with `uv run --no-project --with pillow python ...`. Budgets come from PRD section 10.4, not the skill's tier table.

## Reference

**High-weight reference (user, 2026-10-27): read `docs/REFERENCE_SAC.md` before any scene, look or character work, and cite it in every worker brief.** It is the checklist of Sac's method against ours; the first-hand material (his full article, its 9 images, 7 screenshots of the game) is backed up in `SourceArt/reference/sac_little_prince/`, since X may vanish. Every chapter needs a scene overview sheet from GPT before building, and a three-camera comparison against it after each pass.

The model for this project is Sac's (@Saccc_c) *The Little Prince: Among the Stars* (littleprince.dev): Opus + Tripo + Blender + Unity, WebGPU. Its look comes from lighting and post-processing, custom shaders (wind grass, cloud sea, water), detail textures and Tripo characters; that is the direction for our art passes. Sac's how-to (follow it for characters): https://x.com/Saccc_c/status/2110694725640474759: T-pose turnaround → Tripo Studio web "multiview to 3D", Smart Mesh P2.0, quad, max precision → check the white model (fix with Edit Mesh) before Texture → Auto-Rig Pro in Blender → Mixamo clips → IK touch-ups for prop contact. Props use Tripo H3.1.
