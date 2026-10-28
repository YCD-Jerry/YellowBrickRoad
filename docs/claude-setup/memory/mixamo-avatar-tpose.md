---
name: mixamo-avatar-tpose
description: Mixamo no-skin clips must Copy From Other Avatar (one X Bot T-pose); per-file avatars broke every gait
metadata:
  node_type: memory
  type: feedback
  originSessionId: e141b277-db83-4a32-9ede-c92baf296371
  modified: 2026-10-28T08:35:56.687Z
---

Never let a Mixamo "Without Skin" clip FBX build its own Humanoid avatar. Such files have no T-pose, so Unity uses frame 0 or a stale skeleton left in a reused/copied .meta as the reference pose. On 2026-10-28 this was the root cause of every figure's bent knees, twisted feet, sinking and floating (Walk avatar knees 40°/24°, humanScale 151 in cm; Idle avatar borrowed Dorothy's skeleton so RootT.y = 2.06).

**Why:** Three earlier "fixes" (heightOffset in LiftSunkenBody, FootGrounder rotation off) only patched symptoms; the user had to report it twice.

**How to apply:** All Mixamo clips use Copy From Other Avatar → one X Bot T-pose (With Skin) file. No copied clip .metas, no swapping FBX under an old path, no heightOffset patches. After any import run docs/reviews/gait-20261028/gait_diag.cs (reference knees < 5° and symmetric, humanScale same order as hip height, standing RootT.y 0.9–1.1), and sample the gait on every figure, measuring knee angles, not just the lowest vertex. See [[walk-animation-standard]].

**Done 2026-10-28 evening:** reference is `Assets/_Project/Art/Characters/Mixamo/XBot_TPose.fbx`; `CharacterArt.ImportMixamoClips` (menu YBR/Setup/5) sets every mixamorig A_*.fbx to Copy From Other, names the clip after the file, loops Idle/Walk/Jog/Run. To add a clip: drop the no-skin FBX under a new A_Name_Motion.fbx, no .meta, run the menu, then gait_diag. Clips that lie down (Sleep) use Root Y "Based Upon Feet" (keepOriginalPositionY off), listed in k_LyingClips. Munchkin still bends 12-15° more: its own model avatar (rest knees 20°), not the clips.
