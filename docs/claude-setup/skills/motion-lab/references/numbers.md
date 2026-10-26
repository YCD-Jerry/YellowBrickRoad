# Motion numbers

## Easing (cubic-bezier, values from easings.net by Andrey Sitnik)

| Name | cubic-bezier | Use |
|---|---|---|
| ease-out-expo | 0.16, 1, 0.3, 1 | text & logo reveals |
| ease-out-quint | 0.22, 1, 0.36, 1 | premium entrances |
| ease-in-out-quart | 0.76, 0, 0.24, 1 | moves, camera pushes |
| ease-in-expo | 0.7, 0, 0.84, 0 | fast exits |
| ease-out-back | 0.34, 1.56, 0.64, 1 | playful pop with overshoot |

Rules: enter = ease-out; exit = ease-in and 40-50% shorter (Material 3: 400 ms in / 200 ms out); across-screen = ease-in-out.
Linear only for rotation, progress bars, loop phase.

## Springs: speak in damping ratio

zeta = damping / (2 * sqrt(stiffness * mass)).
1.0 no bounce · 0.7-0.85 premium · 0.4-0.6 playful · <0.3 cartoon.
Remotion default (m1, d10, k100) = 0.5; react-spring default (170/26) = 1.0.
Position and size may bounce; opacity and color never do. Use the closed-form spring in `scripts/motion.js` so any frame renders alone.

## Durations & stagger

- UI feedback 100-200 ms (100 ms feels instant); UI moves 200-500 ms; hero reveals 600-900 ms.
- Stagger: letters 1 frame (~30 ms), words 60-120 ms, list items 40-80 ms.
- In video, say frames: at 24 fps 1 frame ≈ 42 ms (400 ms = 10 f, 750 ms = 18 f); at 60 fps 1 frame ≈ 16.7 ms.

## Beat grid

frames per beat = fps * 60 / BPM (120 BPM @ 24 fps = 12; @ 60 fps = 30).
Compute each beat as round(n * 60 / BPM * fps); never keep adding a rounded number (drifts ~2 f after 32 beats at 128 BPM/30 fps).

## Holds, camera, safety

- Text hold >= 0.3 s per word + 0.5 s (two words = 1.1 s). Keep a ~2% slow push during holds.
- Camera gets the softest curves (ease-in-out-quart); objects get snappier ones. Parallax speeds 1.0 / 0.5 / 0.2.
- 3D: fov 30-50° (product shots ~30), camera never parked: tiny orbit/dolly creep.
- Text contrast >= 4.5:1 on every frame; never flash > 3 times per second (WCAG).

## Canvas & X limits

Canvas: 1920x1080 (16:9), 1080x1080 (1:1), 1080x1350 (4:5), 1080x1920 (9:16). X accepts 1:3 to 3:1.
GIF: ≤15 MB, ≤1280x1080, ≤350 frames (≈14.5 s at 24 fps); lab default 1200 px wide, 24 fps.
Video: H.264 High, yuv420p, AAC, ≤60 fps, 1920x1080 for 16:9, 140 s without Premium; CRF 18 + faststart.
GIF delays are in 1/100 s: for 24 fps use five frames at 40 ms then one at 50 ms to keep exact time.
