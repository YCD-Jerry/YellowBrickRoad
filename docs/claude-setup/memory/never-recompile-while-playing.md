---
name: never-recompile-while-playing
description: Gate every Unity recompile/rebuild on a hard play-mode check; the user plays while Claude works
metadata:
  node_type: memory
  type: feedback
  originSessionId: 29260c9c-1771-4d95-abf3-c20fe333cad7
  modified: 2026-10-27T06:45:47.594Z
---

Before any `script recompile`, `invoke_menu` rebuild or asset reimport, run `D:\GameDev\_eval\guard.ps1` and stop if it exits non-zero. Printing the play state is not enough: twice on 2026-10-27 a recompile went ahead while the user was playing and broke their session with NullReferenceExceptions.

**Why:** the user tests in the editor while Claude and other sessions work; a domain reload mid-play throws errors in every Update.
**How to apply:** `& D:\GameDev\_eval\guard.ps1; if ($LASTEXITCODE -ne 0) { return }` at the top of every Unity-mutating command; if the user is playing, do non-Unity work and come back later. CLAUDE.md allows stopping play mode yourself, but only when a rebuild is needed now; prefer waiting. Related: [[github-is-the-backup]].
