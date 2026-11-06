---
name: no-3d-hugs-align-like-apple
description: "Hugs and similar hard actions become narration images, not 3D animation; every button aligned, Apple HIG as the reference (user 2026-11-06)"
metadata:
  node_type: memory
  type: feedback
  originSessionId: f85a599d-ec83-4819-b783-f167a2d9a28b
  modified: 2026-11-06T13:38:01.995Z
---

Two standing rules from the user's playtest on 2026-11-06 evening (N-187, N-189):

1. Hugs and other actions that are hard to do well in 3D (embraces, kisses, picking someone up) are not animated. They are drawn as GPT narration pages instead.
2. Every button must be aligned: same hit size, same centre line, even spacing. When unsure, follow Apple's Human Interface Guidelines. The user said: 「苹果的设计一直都很好，我很喜欢苹果的设计。」

**Why:** a 3D hug between Tripo models looks wrong, and a still picture reads better. The lock and pause buttons in the top right were out of line.

**How to apply:** when a chapter outline calls for an embrace or similar contact, plan a narration image (`narration-page-layout` rules). Check alignment in every UI change before reporting it. See [[narration-page-layout]].
