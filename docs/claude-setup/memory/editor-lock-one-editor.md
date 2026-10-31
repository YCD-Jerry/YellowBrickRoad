---
name: editor-lock-one-editor
description: "Never start Unity yourself; take D:\\GameDev\\_eval\\editor.lock, guard.ps1 <session name> (exit 6 = wait), hand back by saving all and running hand_back.cs (opens World + tiles 1–4) (TEAM §6 rule 11, 2026-10-31)"
metadata:
  node_type: memory
  type: feedback
  originSessionId: 7a652c3d-44cc-4b5f-9e53-1348020b35df
  modified: 2026-10-31T04:05:55.970Z
---

Only the session the commander names (default the Sonnet helper) starts the Unity editor. Before a rebuild or screenshot run: write `<session name> <time>` into `D:\GameDev\_eval\editor.lock`, run `guard.ps1 <session name>` (exit 6 = another session holds the lock, wait). Afterwards save all open scenes, run `unity command script eval_file --file D:\GameDev\_eval\hand_back.cs` (opens World and tiles 1–4, which the user wants open; 04f0402 replaced the earlier "leave only MainMenu"), then delete the lock. Never hand back with unsaved changes. If the editor isn't running, tell the commander instead of opening it. Choose "don't restore" on the scene-backup prompt.

**Why:** 2026-10-31 the user saw Unity reload many times and long black screens: queued rebuilds firing together, unsaved big scenes leaving recovery backups.
**How to apply:** every eval/rebuild sequence: lock → guard → work → save → hand_back.cs → unlock. Extends [[never-recompile-while-playing]] and [[import-characters-lock]].

The art pipeline's `import_characters.ps1` does the lock and hand-back around Import Characters itself. (Merged 2026-10-31 from three sessions' copies of this rule; the earlier "end on MainMenu only" / `editor_release.cs` step is replaced by `hand_back.cs`.)
