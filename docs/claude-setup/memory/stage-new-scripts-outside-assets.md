---
name: stage-new-scripts-outside-assets
description: "Write a batch of inter-dependent new C# files outside Assets (e.g. D:\\GameDev\\_wip) and move them in together; Unity auto-compiles mid-write"
metadata:
  node_type: memory
  type: feedback
  originSessionId: 4950bab6-4615-44c9-8d2b-ec93fc93f4fc
  modified: 2026-10-28T12:06:53.657Z
---

When adding several C# files that reference each other, write them outside `Assets/` first and move them in together. The Unity editor is shared by all sessions and auto-refreshes, so it compiles between single file writes.

**Why:** On 2026-10-28 the big-map session wrote ChunkRoot.cs before WorldCast.cs and the OzLand overload. Unity compiled in between, the whole project failed for a few minutes, and Chapter 1's rebuild was blocked. The commander flagged it as urgent.

**How to apply:** Stage the batch in `D:\GameDev\_wip\<task>\`, then copy it into Assets in one command. Edits to existing shared scripts that the new files depend on go in the same move. Related: [[never-recompile-while-playing]]
