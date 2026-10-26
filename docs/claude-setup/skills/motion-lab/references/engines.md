# Engines

Rule of thumb: one idea under 10 s -> plain HTML/CSS/SVG/Canvas. Series, templates, data-driven or long films -> Remotion. Web-page thinking with GSAP timelines -> HyperFrames. Anything 3D -> Three.js. Motion inside a live product -> Motion or GSAP.
Put the engine and its numbers in the OUTPUT line ("A Remotion composition, 1920x1080, 30 fps, 450 frames").

| Engine | Notes |
|---|---|
| Plain HTML/CSS/SVG/Canvas | zero install; render with `scripts/render.mjs` |
| GSAP | now 100% free incl. SplitText, MorphSVG, DrawSVG, ScrollTrigger; drive timelines by seeking (`tl.seek(t)`), never by playing |
| Three.js | pin version (e.g. 0.160.0 via jsDelivr importmap); time from frame number; r160 TextGeometry uses `height` |
| Remotion | React video, frame-exact; free for individuals and companies ≤3 people, otherwise company license |
| HyperFrames (HeyGen) | Apache 2.0, HTML + CSS + GSAP -> MP4; needs Node 22+ and FFmpeg |
| Motion (ex Framer Motion) | MIT, live React UI only, no video renderer |

## Installs (run inside a project folder)

```
# Lab basics (Windows: this machine already has Node 24 and ffmpeg 9)
npm init -y
npm i -D playwright
npx playwright install chromium

# Remotion + its agent skills
npx create-video@latest
npx skills add remotion-dev/skills        # official docs; the article used: npx remotion skills add
# skills: /remotion-best-practices, -create, -markup, -studio, -render, -captions, -maps, ...

# HyperFrames as a Claude Code plugin
claude plugin marketplace add heygen-com/hyperframes
claude plugin install hyperframes@hyperframes
# skills: /hyperframes, /hyperframes-cli, /hyperframes-registry (~450 blocks), /media-use, /figma, /slideshow, /remotion-to-hyperframes
npx hyperframes init my-video ; npx hyperframes preview ; npx hyperframes render

# Anthropic frontend-design skill (anti-generic design guidance)
claude plugin marketplace add anthropics/claude-code
claude plugin install frontend-design@claude-code-plugins
```

Windows PowerShell 5.1: use `;` not `&&`; if `npx` is blocked use `npx.cmd`.
Effort: start at medium; raise only when a from-scratch piece misses twice. /fast for iteration sprints.
