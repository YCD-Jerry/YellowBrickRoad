# YellowBrickRoad — notes for Claude

A Unity 6.3 URP web game (WebGPU) adapting the 1900 *Wonderful Wizard of Oz*, never the 1939 film (silver shoes, not ruby slippers; no film visuals or lines). Reply to the user in English, with a Chinese gloss after the few words a C1/C2 learner may not know (user decision 2026-10-27; team files stay in Chinese). One Claude session ("黄砖路游戏多智能体协调") is the commander: it gives other Claude sessions orders directly (SendMessage), posts Codex/GPT orders in CHANNEL.md, assigns shared-file ranges, and decides when GPT needs new orders. The user holds a licence for "Over the Rainbow" (the composition); a recording needs its own master licence.

## 动画与动效分工（2026-10-27 用户最新决定）

所有动画和动效统一由 Codex 负责，Claude 不再制作、修改或接管：包括角色待机/走跑/剧情动作、道具接触与 IK、过场、镜头动效、UI 转场与交互反馈、环境动态和特效。Codex 可为此修改 Unity/Blender 代码、动画资源与生成器，并负责编辑模式逐帧检查及 git 备份；Claude 继续负责非动画工作。动效统一遵循 motion-lab 的 brief、固定时间采样和 render-look-fix 流程；项目的玩家自由镜头和“用户负责试玩”规则优先。本文中较早的动画分工记录仅作历史，以本条为准。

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

- **User decision, 2026-10-27: all motion belongs to Codex.** Claude must not implement or modify character animations, animation-related rigging/skinning, locomotion controllers, cutscene movement, camera animation, UI transitions or animated effects. Hand motion requests to Codex through `SourceArt/CHANNEL.md`; coordinate shared scene-builder files before editing them.

- **The user does all the testing.** Don't playtest or drive play mode. Compile checks and data checks (`unity command script eval_file` reading the scene) are fine. When tuning how things look (lighting, materials, layout), edit-mode screenshots from editor cameras, compared against references, are fine too ("调画面效果时你自己在编辑器里截图对照，不算试玩"); never use them to test gameplay. Write, check, commit, push, then tell the user what to look at.
- **Play mode:** if Unity is playing when you need to rebuild, you may stop it yourself (`EditorApplication.isPlaying = false`) without asking, and say so. Rebuilding or recompiling while playing fails or throws errors. **Gate every recompile, rebuild or reimport on a hard check** that stops the command when `EditorApplication.isPlaying` is true (e.g. `D:\GameDev\_eval\guard.ps1`, exit code 3); printing the state is not enough: on 2026-10-27 that broke the user's play session twice. If the user is playing, do other work and come back.
- **Work continuously**: chain review → integrate → check → commit → next task; stop only for purchases, logins or creative decisions with no sensible default. Web size is not a worry for now.
- **Never take the camera away.** Story scenes may hold Dorothy still (`SetPlayerControl(false)`), but the player can always look round. Lines spoken while she can walk move on by themselves (`Musing`), since nothing tells the player to press Space.
- **Colliders:** decide one for every object placed, and say so in the commit. Solid: rocks, bushes, tree trunks, fences, furniture, buildings, door leaves in every state (open too), characters and Toto (kinematic). Not solid: grass, flowers, pebbles, water, effects. NavMesh is baked from physics colliders, so moving things go on the ignored layer.
- **Check imported models' real size** in the scene (a placement once overwrote the tree pack's x100 root and every tree was 5 cm tall).
- **Prefer ready-made assets**: free CC0 packs (Quaternius, Poly Haven, Kenney…) before modelling or generating art yourself; record licences. Characters come from Tripo (the user logs in and spends credits).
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

The model for this project is Sac's (@Saccc_c) *The Little Prince: Among the Stars* (littleprince.dev): Opus + Tripo + Blender + Unity, WebGPU. Its look comes from lighting and post-processing, custom shaders (wind grass, cloud sea, water), detail textures and Tripo characters; that is the direction for our art passes. Sac's how-to (follow it for characters): https://x.com/Saccc_c/status/2110694725640474759: T-pose turnaround → Tripo Studio web "multiview to 3D", Smart Mesh P2.0, quad, max precision → check the white model (fix with Edit Mesh) before Texture → Auto-Rig Pro in Blender → Mixamo clips → IK touch-ups for prop contact. Props use Tripo H3.1.
