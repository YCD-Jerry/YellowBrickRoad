---
name: editor-lock-and-release
description: "Unity editor rules (TEAM §6 rule 11, 2026-10-31): never open it myself; take editor.lock; guard.ps1 \"美术流水线\"; save all, run hand_back.cs, release"
metadata:
  node_type: memory
  type: project
  originSessionId: b86682da-915f-4a01-8a0e-03df3954a883
  modified: 2026-10-31T04:06:35.247Z
---

Since 2026-10-31 (user: Unity kept reloading and went black for a long time) only the Sonnet helper session starts the Unity editor; I never run `unity open`. Before using the editor I take `D:\GameDev\_eval\editor.lock` (session name and time), run `guard.ps1 "美术流水线"` (exit 6 = another session holds the editor, wait). When done: save every scene (`D:\GameDev\_eval\save_all.cs`), then run `D:\GameDev\_eval\hand_back.cs`, which opens the World and tiles 1–4 clean (the user wants the big map already loaded; changed from "only MainMenu" in 04f0402), then delete the lock. Never hand back with unsaved changes. If the editor offers to restore scene backups, choose not to. `import_characters.ps1` does all of this around Import Characters, together with import.lock.

**Why:** big scenes left dirty plus queued rebuilds firing together froze the editor and filled `Assets/_Recovery`.

**How to apply:** wrap every eval or rebuild run in the lock; related: [[import-characters-lock]], [[never-recompile-while-playing]].
