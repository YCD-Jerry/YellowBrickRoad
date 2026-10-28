---
name: shared-index-commit-by-path
description: Sessions share one git index in D:\GameDev\YellowBrickRoad; commit with explicit paths or check git diff --cached first
metadata:
  node_type: memory
  type: feedback
  originSessionId: 63e1cc21-073b-4db1-a8d1-7243f83ad6c9
  modified: 2026-10-28T17:36:58.402Z
---

All Claude sessions on YellowBrickRoad work in the same checkout, so they share one git index. Files another session has `git add`ed sit staged there, and a plain `git commit` sweeps them into your commit. On 2026-10-29 the Chapter 5/6 session's commit 3a0f80d carried the art pipeline's whole forest-undergrowth batch (ForestUndergrowthArt.cs, models, licences) under a Chapter 6 message, already pushed.

**Why:** shared history can't be rewritten (others pull and push constantly); the only fix is telling the owner.

**How to apply:** commit with explicit pathspecs (`git commit -m ... -- <your paths>`), or run `git diff --cached --stat` right before committing and unstage anything not yours (`git restore --staged <path>` only for paths you staged yourself — never unstage another session's files, just leave them out with a pathspec commit). See [[github-is-the-backup]].
