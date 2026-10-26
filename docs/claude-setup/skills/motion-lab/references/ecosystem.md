# Ecosystem: skills, repos, MCPs (from the user's bookmarks, Oct 2026)

None of these is installed yet. Install per project unless noted. Prefer official sources.

## Video engines and their agent skills

| Name | What | Install |
|---|---|---|
| Remotion + remotion-dev/skills | React -> video; skills /remotion-best-practices, -create, -markup, -render, -captions... | `npx create-video@latest`, `npx skills add remotion-dev/skills` |
| HyperFrames (heygen-com/hyperframes) | HTML + GSAP -> MP4; skills /hyperframes, -cli, -registry (~450 blocks), /media-use, /figma, /remotion-to-hyperframes; motion-graphics skill for ~10 s kinetic type, counters, logo outros | `claude plugin marketplace add heygen-com/hyperframes` then `claude plugin install hyperframes@hyperframes` |
| Manim + adithya-s-k/manim_skill | 3Blue1Brown-style math | pip install manim |
| Motion Canvas | TS explainer/diagram animation | npm |
| greensock/gsap-skills | GSAP timelines + React cleanup for agents | see repo |
| motiondivision/ai-kit | Motion docs/guidance for Claude Code | see repo |
| diffusionstudio/lottie (text-to-lottie) | Claude writes Lottie JSON | `npx skills add diffusionstudio/lottie` |
| anthropics/skills | algorithmic-art (p5 seeded), canvas-design, slack-gif-creator, frontend-design | `claude plugin marketplace add anthropics/claude-code`, then `claude plugin install frontend-design@claude-code-plugins` |

## Ready-made animation skills from creators

- xianxie6/landscape-explainer-video: Van Gogh painterly explainer (Remotion; script craft, 30+ shot moves, stroke painting engine, frame QA, cover frame).
- lhlGitHub/hand-drawn-storybook-animation-skill: watercolor picture-book animation.
- imraywang/rayskills `ray-explainer`: 科普 explainer videos.
- buildwithhanif/claude-animation-skill: Node canvas pipeline.
- JohnHeibel/ClaudeAnimationBase (starter); JohnHeibel/PDoomVideo (music video source).
- WinterArc21/Battle-of-Austerlitz-Film: long-form example.
- Claude Motion Studio: a Remotion project with design and build skills (MIT).

## Design taste skills

frontend-design (Anthropic) · google-labs-code/stitch-skills (DESIGN.md system) · nextlevelbuilder/ui-ux-pro-max-skill (192 palettes, 74 font pairings) · pbakaus/impeccable (polish/critique/bolder, 59 anti-AI-look rules) · vercel-labs/agent-skills (100+ UI rules) · superdesigndev/superdesign-skill · marvkr/better-design · madebymustafa/design-taste · emilkowalski/skills (animation-vocabulary).

## Component and effect libraries

ibelick/motion-primitives · paper-design/shaders · DavidHDev/canvas-ui · ui-layouts/uilayouts · ui-layouts/cursify · Hyperiux components · akaieuan/trickle-UI-kit · shadcn/ui MCP · 21st-dev/magic-mcp.

## Layer tools

anime.js · Rive (rive-wasm) · dotLottie web · React Three Fiber + drei + rapier + postprocessing · SVGO (clean SVG before animating) · Satori (JSX -> SVG title cards) · Howler.js · Mediabunny (in-browser encoding) · FFmpeg.

## Operating real tools (MCP)

- 3D and animation apps: Blender MCP (ahujasid/blender-mcp; it operates the app but lacks taste), After Effects MCP, Lottie Creator MCP.
- Design canvases: Figma MCP, Figma-Context-MCP, Excalidraw MCP, tldraw, Penpot.
- Video connectors: HyperFrames connector on claude.com/connectors, Higgsfield.

## Reverse-engineering a feel

- REA: point Claude Code at a site or app to extract its design system into a style file (charliehills.substack.com/p/rea).
- Caho1/open-claude-ui: Claude Desktop's interaction physics and 30 React components.

## Prompt libraries and datasets

guanmo-ai/awesome-ai-motion · athemeroy/awesome-opus-5-5-videos · charliehills.substack.com/p/16-stripe-style-animations.
