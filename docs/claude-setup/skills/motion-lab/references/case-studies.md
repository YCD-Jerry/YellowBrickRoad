# Case studies (summarised; full prompts and follow-ups at https://x.com/flxrnc/status/2105311836190978392)

| Piece | Prompt words | Creative follow-ups | Frames | Time |
|---|---|---|---|---|
| Liquid chrome title | 416 | 10 (+5 sound) | 360 (6 s @60) | ~2 h + 45 min sound |
| A/B earbuds, vague side | 27 | 0 | 360 | ~30 min |
| A/B earbuds, directed side | 448 | 15 in 4 rounds (+12 sound) | 360 | ~90 min + 90 min sound |
| Voxel mascot, 5 principles | 399 | 4 (+71-check numeric audit) | 480 (8 s @60) | ~2 h + 70 min sound |

## 1. Liquid chrome title (three.js, raymarched SDF)

A chrome blob breathes, squashes, stretches and pinches into one droplet per glyph; each droplet pours into its letter; a thin glint sweeps the word; letters melt back into a wobbling blob whose wobble runs through frame 0, so the seam is invisible.
What the prompt specified: exact pinned stack and renderAt contract; smooth-min blending values; glyph geometry (size, bevel, tracking); chrome material (F0, roughness, bounces); a studio built as an environment of named panels, softboxes, flags, an accent rim strip and a glint strip with angles and intensities; a second-by-second timeline; camera fov/dolly/orbit; post (bloom threshold, tone shoulder, vignette, frame-seeded grain); 4-sample sub-pixel jitter and subframe motion blur.
What follow-ups fixed: chrome read as white plastic (needed a dark studio with one white cyc so reflections have contrast), glint too wide (erased a letter), bevels fused letters (space by measured outlines), droplets leaving frame (start closer, ease u^2.4), a bump popping at frame 85 (grow SDFs from negative radius), sphere-to-letter morph passing through "flat coins" (reveal each glyph inside a growing sphere instead), glint timing calibrated to letters, a horizon strip so faces read as chrome.
Lesson: chrome is defined by what it reflects; design the environment, not the material.

## 2. A/B test: vague vs directed (earbuds product film)

Vague (3 adjectives) produced: dark navy space, halo ring, bloom, particles, spinning product, invented tagline: every default.
Directed: GOAL, OUTPUT, TIME (120 BPM, hits on beats), MODEL in cm with bevels, LOOK (hex materials with roughness/clearcoat, key/fill/rim colors and strengths, PMREM studio built in code, contact shadows, neutral tone mapping, vignette, grain), SHOTS second by second (glint, 3-frame anticipation, lid spring damping 0.6, staggered rise with looser follow-through spring 0.5, push-in, float hold, seat, lid shut with bounce), CAMERA (fov 30, never parked), BANNED list, QA.
Follow-up rounds: stills -> pixel measurements -> isolating each glint -> frame-perfect pass (anticipation held 4 frames not 3).
Mapping: "premium" -> materials; "cool" -> a lighting studio; "modern" -> a camera; "animation" -> beats and springs; defaults -> banned by name.

## 3. Five principles on a voxel mascot

Pixel mascot rebuilt as voxels (proportions locked by a KEEP line), on a slab whose top is a timeline with keyframe diamonds; a playhead crosses each diamond on the landing frame; principle labels light on their exact frames, which doubles as a timing test.

| Principle | Written as |
|---|---|
| Anticipation | 11-frame crouch, scale 1.2 x 0.75 |
| Squash & stretch | 0.85 x 1.28 at takeoff; 1.25 x 0.7 on landing |
| Overlapping action | arms lag 4 frames, legs 6 |
| Follow-through | arms settle at 2.2 Hz, damping 0.22 |
| Arcs | flip along a dotted arc 3.5 high |
| Slow in/out | spring back at damping 0.55 |
| Timing | 25 frames of air per hop; 18-frame crouch before the flip |

Follow-ups were about grade, framing, and making each light's click readable. A numeric audit read the live scene on all 480 frames (71 checks), catching 6 failures.

## Community data points

- Most-copied 26-word "showreel" prompt works because the subject is the model itself: no brief to miss.
- "One prompt" viral pieces were usually long spoken briefs + many hours of autonomous work, or 3 prompts, or overnight polish loops (~5.5 h, ~$90 API).
- A 3-minute Remotion film: ~7,400 lines of React/TS, all frames from code.
Takeaway: post prompts and every follow-up; direction and polish rounds are the product.
