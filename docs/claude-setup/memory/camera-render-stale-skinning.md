---
name: camera-render-stale-skinning
description: Edit-mode cam.Render inside one eval keeps skinned meshes in their old pose; set forceMatrixRecalculationPerRender before sampling motion
metadata:
  node_type: memory
  type: feedback
  originSessionId: 4c73ea7c-2df5-4ef7-8e1f-08e27a2fe253
  modified: 2026-11-02T19:46:12.766Z
---

When sampling a character's motion in edit mode with `Camera.Render` inside one `eval_file`, set `SkinnedMeshRenderer.forceMatrixRecalculationPerRender = true` on every skinned mesh first. Without it the mesh stays in its old pose although bones and logged angles are right.

**Why:** on 2026-11-03 Chapter 2's first-steps sheets showed the Scarecrow's arms straight out in every frame while the logged arm angle said 30 degrees; eight versions of sheet could not judge the pose at all.
**How to apply:** check any motion sheet against a logged bone number. If they disagree, suspect the render, not the animation. `docs/reviews/audit-ch2-20261103/p1_steps.cs` is a working example. Related: [[no-async-readback-in-eval]].

**White patches on faces (2026-11-06, N-175):** with that flag on, Dorothy's face in edit-mode shots has pure white patches (nose, under the eyes, mouth): specular at 135x, because her Mixamo bones are scaled 0.0145 and the edit-mode skinning path breaks the highlight. A still copy of the same pose (`BakeMesh(mesh, true)` on a MeshRenderer, same material) shows none, and the user's in-game screenshots show none. For face close-ups, shoot a baked still copy, not the skinned renderer; don't "fix" the material for it. Evidence: docs/reviews/ch7-whole-20261105/cap/whites_*.

