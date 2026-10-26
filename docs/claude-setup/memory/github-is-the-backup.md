---
name: github-is-the-backup
description: "Keep everything needed to resume YellowBrickRoad in the GitHub repo, pushed after every commit"
metadata:
  node_type: memory
  type: feedback
  originSessionId: 29260c9c-1771-4d95-abf3-c20fe333cad7
  modified: 2026-10-26T15:40:10.257Z
---

The user may lose this Anthropic account at any time (ban or accident) and wants to resume the project from a new account using only GitHub. Put every piece of working knowledge into tracked repo files (CLAUDE.md, SourceArt/TEAM.md, docs/), not only in local memory or chat, and push after every commit.

**Why:** local memory, chat history and ~/.claude live only on this machine/account; GitHub (YCD-Jerry/YellowBrickRoad) is the only copy that survives.
**How to apply:** after a decision or a learned workflow (e.g. Tripo web steps, export settings, Blender pipelines), write it into the repo docs in the same commit; always `git push` (proxy http://127.0.0.1:10090). Don't put secrets or personal emails into a repo that might be public; check visibility first.
