---
name: import-characters-lock
description: "Only the art-pipeline session runs YBR/Setup/5. Import Characters, always behind D:\\GameDev\\_eval\\import.lock"
metadata:
  node_type: memory
  type: project
  originSessionId: b86682da-915f-4a01-8a0e-03df3954a883
  modified: 2026-10-28T16:09:43.604Z
---

Only the art-pipeline session (美术流水线) runs `YBR/Setup/5. Import Characters`. Before running it, write `D:\GameDev\_eval\import.lock` with one line (who, why); delete it as soon as the import ends. `guard.ps1` returns 5 while a lock younger than 30 minutes exists, so other sessions' rebuilds wait. Chapters that need a reimport ask this session. Use `D:\GameDev\_eval\import_characters.ps1`, which does the lock, the guard check and the cleanup.

**Why:** 2026-10-28 Chapter 4 rebuilt while another session was importing; Toto's controller came out empty in the scene and he slid without animating (commander, TEAM §9).

**How to apply:** never call the Import Characters menu directly from a script; go through the helper. Related: [[never-recompile-while-playing]].
