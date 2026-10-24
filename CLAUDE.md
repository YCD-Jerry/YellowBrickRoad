# YellowBrickRoad — notes for Claude

A Unity 6.3 URP web game adapting the 1900 *Wonderful Wizard of Oz* (never the 1939 film). Reply to the user in Chinese.

- **Read `SourceArt/TEAM.md` first.** It is the shared brief for every AI on the project: goal, roles, file ownership, collaboration rules, message board and decision log. Update its progress section and message board when you finish a step, and record user decisions there.
- Design doc: `docs/PRD.md`. Art: `SourceArt/STYLE_GUIDE.md` (style B chosen) and the Codex task board `SourceArt/ART_QUEUE.md`.
- Scenes are generated from code: edit `Assets/_Project/Scripts/Editor/Ch0GrayboxBuilder.cs` and run menu `YBR/Build/Prologue (Ch0) Graybox`; do not hand-edit `Ch0_Prologue.unity`.
- Text lives in `Assets/_Project/Localization/Source/*.tsv` (key, zh-Hans, en); import with menu `YBR/Setup/3. Import Localization Tables`. Never hard-code player-facing text.
- Interact key is always F.
- Drive the editor with `unity command <group> <cmd> --param value` and `UNITY_PROJECT_PATH=D:\GameDev\YellowBrickRoad`; add `--proxy http://127.0.0.1:10090` for network calls (the user is always on a VPN). Don't start or stop play mode while the user is playing.
- Only Claude runs git. Commit messages end with the Co-Authored-By line.
- Project skill `.claude/skills/blender-image-to-3d` (MIT, from majidmanzarpour/blender-game-skills, reviewed 2026-10-24: no network, no subprocess). Our meshes come from Tripo, so use it mainly for its gates on Tripo output: `review_render.py` + `compose_review.py` against the Codex turnaround, `validate.py` (tri budget, UVs, weights), `export_delivery.py` (FBX for Unity) and `roundtrip.py`. Blender binary: `C:\Program Files\Blender Foundation\Blender 5.2\blender.exe` (set `BLENDER_BIN` to it). Run `compose_review.py` with `uv run --no-project --with pillow python ...`. Budgets come from PRD section 10.4, not the skill's tier table.
