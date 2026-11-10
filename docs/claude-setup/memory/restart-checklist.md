---
name: restart-checklist
description: "User often quits/restarts Claude (power, network); running jobs don't resume — follow docs/RECOVERY.md §6 after \"继续\""
metadata:
  node_type: memory
  type: project
  originSessionId: f85a599d-ec83-4819-b783-f167a2d9a28b
  modified: 2026-11-10T04:56:16.627Z
---

User, 2026-11-10: they will often quit and restart Claude (laptop battery, switching networks), then say "continue what was unfinished".

**Why:** background commands, Monitors and session crons die with Claude; batch builds and video renders cannot resume mid-way, only rerun.

**How to apply:** on restart, run the checklist in `docs/RECOVERY.md` §6: push unpushed commits, clear a stale editor.lock only when its owner is gone, check the editor for unsaved scenes, check the release clone for leftovers of a split build (Boot.unity), then re-dispatch interrupted builds/renders from the start. Never test from a half-written Builds folder. Related: [[editor-lock-one-editor]], [[github-is-the-backup]].
