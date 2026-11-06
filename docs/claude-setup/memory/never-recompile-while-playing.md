---
name: never-recompile-while-playing
description: Gate every Unity recompile/rebuild on a hard play-mode check; the user plays while Claude works
metadata:
  node_type: memory
  type: feedback
  originSessionId: 29260c9c-1771-4d95-abf3-c20fe333cad7
  modified: 2026-10-27T07:24:51.517Z
---

Before any `script recompile`, `invoke_menu` rebuild or asset reimport, run `D:\GameDev\_eval\guard.ps1` and stop if it exits non-zero. Printing the play state is not enough: twice on 2026-10-27 a recompile went ahead while the user was playing and broke their session with NullReferenceExceptions.

**Why:** the user tests in the editor while Claude and other sessions work; a domain reload mid-play throws errors in every Update.
**How to apply:** `& D:\GameDev\_eval\guard.ps1; if ($LASTEXITCODE -ne 0) { return }` at the top of every Unity-mutating command; from the Bash tool (Git Bash), `powershell -File guard.ps1` is refused by the execution policy and `-ExecutionPolicy Bypass` is blocked, so gate inline instead: `unity command script eval_file --file 'D:\GameDev\_eval\playing.cs' 2>&1 | grep -q 'playing=False' || exit 3`, and put `if (UnityEditor.EditorApplication.isPlaying) return "skipped";` at the top of eval files that change assets. If the user is playing, do non-Unity work and come back later. CLAUDE.md allows stopping play mode yourself, but only when a rebuild is needed now; prefer waiting. Related: [[github-is-the-backup]].

**2026-11-06 (N-188):** writing ANY file into Assets/ (.cs, ogg, png, fbx) while the user plays counts too: Unity imports or recompiles mid-Play, the reload kills every coroutine and the story freezes (the Ch8 heel-knock). Stage in _wip and move in only when guard returns 0. TEAM section 6 rule 12.
