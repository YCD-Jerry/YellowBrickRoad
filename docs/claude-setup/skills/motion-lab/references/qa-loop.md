# The render-look-fix loop

Freeze any frame: open `anim.html?t=2.5` (snippet in `scripts/freeze.html`).
Whole clip: render PNGs (`node scripts/render.mjs anim.html 6 24`), then a contact sheet:

```
ffmpeg -framerate 24 -i out/frames/%04d.png -vf "select='not(mod(n\,12))',scale=400:-1,tile=4x3" -frames:v 1 out/contact.png
```

Extra lenses: onion skin (stack frames at ~25% opacity: spacing should tighten near keys) and a speed graph (position per frame: straight lines = linear, corners = dead starts/stops).
Prefer measuring over eyeballing: pixel counts with an element on/off, positions at a frame, label-vs-event frame audits.

## Follow-ups that work (pick 1-2 per round)

- Render stills at frames 0, 24, 48, 72, 96; describe each as a viewer would; compare to the shot list; fix mismatches.
- Contact sheet every 12th frame; mark frames where two things move at once; fix the hierarchy.
- Onion-skin frames A..B; adjust easing until spacing tightens near keys.
- Plot hero x/scale per frame as a PNG; fix linear stretches and dead stops with the tokens.
- Review as a senior motion designer: 10 notes by impact, each with frame number + exact code change; apply top 5.
- Too busy: remove ~30% of the motion, keep only moves that guide the eye.
- Abrupt ending: add a 36-frame hold with a 2% push, settle on a spring at damping 0.8.
- A fix didn't hold: render frames F-1 and F+1 side by side, list every difference, fix only the causing line, re-render both.

## Translate feelings into numbers

- "Make it pop": scale 1.0 -> 1.08 -> 1.0 over 6 frames, peak on the beat.
- "Premium": ease-out-quint entrances, springs at 0.8, no overshoot on text.
- "It drags": shorten each hold by one beat so cuts stay on the grid.
- "Busy": one hero at a time; others 150 ms later at 60% travel.
- "Looks like AI": name the defaults it used, ban each by name, re-render.

## Fixes table

| Symptom | Fix |
|---|---|
| Flicker / jitter | every value a pure function of t; seeded PRNG; no timers or CSS transitions |
| Wrong / fallback font | font display=block; wait for document.fonts.ready |
| Hiccup at loop seam | render 0..N-1; phase = frame/N with whole cycles |
| Audio drifts off beat | beat n = n*60/BPM, rounded per beat |
| Jank / dropped frames | animate only transform and opacity |
| GIF banding | flat colors or dithered single palette |
| Blurry / shimmering text | snap resting text to whole pixels; render 2x and downscale |
| Text moves before readable | hold 0.3 s/word + 0.5 s |
| Everything moves at once | one hero; others +150 ms at 60% travel |
| three.js r160 TextGeometry 50 units deep | r160 reads `height`, not `depth`; pin version and use `height` |
