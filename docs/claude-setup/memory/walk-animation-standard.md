---
name: walk-animation-standard
description: "User feedback 2026-10-27: character walks look wrong (timid or swaggering); Dorothy must walk like a normal 12-year-old, NPCs normally too"
metadata:
  node_type: memory
  type: feedback
  originSessionId: f85a599d-ec83-4819-b783-f167a2d9a28b
  modified: 2026-10-27T14:41:26.850Z
---

The user rejected the current locomotion: "有时候唯唯诺诺，有时候又过于大摇大摆", Dorothy "就是个12岁的小女孩，能不能正常点走路", other characters too. Earlier choices (Tripo preset walk, Mixamo "Happy Walk", always-run blends) all failed this.

**Why:** gait is the first thing the user sees; exaggerated Mixamo clips and speed-mismatched blends read as wrong even when the model is good.
**How to apply:** pick neutral Mixamo clips (plain "Walking"/"Female Walk", light jog), match clip stride to travel speed (no foot sliding), keep arm swing modest (Mixamo Arm-Space ~50, trim to a clean loop), verify with fixed-time samples per the motion-lab loop before showing the user. See [[no-handmade-characters-or-buildings]].
