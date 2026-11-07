---
name: review-against-3d-model
description: "Narration pages and portraits must show the characters exactly as their 3D game models; the Golden Cap must look magical, never a baseball cap (N-200, 2026-11-07)"
metadata:
  node_type: memory
  type: feedback
  originSessionId: b86682da-915f-4a01-8a0e-03df3954a883
  modified: 2026-11-07T05:57:17.623Z
---

When reviewing GPT narration pages and portraits, every character must look like its actual 3D model in the game: face, clothes, colours, proportions. If not, send it back. The Golden Cap must look magical (a golden domed cap set with jewels), never like a baseball or peaked cap.

**Why:** the user found pages where the characters no longer matched the game (N-199/N-200, via the commander 2026-11-07).
**How to apply:** for references, render the model's FBX with its texture in Blender (D:\GameDev\_wip\n85\witch_look.py) — the SK FBX files import without materials, so an editor shot of the raw FBX would be pink. The Scarecrow's face lives in T_ScarecrowFaces.png, not the base colour. Check colours against the model, not the style guide's words: Dorothy's game model has auburn (red-brown) hair, see concept/ref/ART-325/ART-325_ref_cap_quarter.png; on 2026-11-07 I wrongly darkened it to dark brown on ART-320 and had to undo it. On every page, check Dorothy's three tells at full size (crop the figure): auburn hair, PINK sunbonnet (not a beige beret), silver shoes (from Chapter 7 on). On 2026-11-07 I passed ART-335/336 for "screen removed, figures unchanged" without re-checking the figures; the commander found grey shoes, a beige beret and Glinda braided. "Unchanged from the old page" is not a pass if the old page was already off-model. Also from N-200: the pot-scrubbing images (dirty pot, clean pot, cloth; transparent) must have the two pots identical in shape. Related: [[review-art-style-against-screenshot]], [[narration-page-layout]].
