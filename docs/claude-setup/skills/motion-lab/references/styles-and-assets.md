# Styles and assets

## Eleven code-drawn styles (pick or mix 2-4)

| Style | Look | Good for | Tools |
|---|---|---|---|
| Product launch / UI | interface cards tilt in, light sweeps, fast cuts | launches, SaaS features | Remotion, HyperFrames, plain HTML |
| Kinetic typography | huge type, split letters, outlines, mask transitions on the beat | quotes, ads, lyric videos | GSAP (SplitText), HyperFrames |
| Data infographic | rolling numbers, growing bars, rings | reports, rankings | Remotion + D3 |
| 3Blue1Brown math | dark grid, unit circle, formula morphs | math, algorithms, AI concepts | Manim (+ manim_skill) |
| Explainer cards | grid paper, thick-outline cards, tilted stickers, hand-drawn red circles, chapter progress bar | knowledge shorts (抖音/视频号/小红书) | Remotion |
| Painterly / masterpiece | a painting built from thousands of short strokes (region -> color + stroke direction) inside a gilt frame, slow swirls, serif type | art history, culture | Remotion + procedural strokes (xianxie6/landscape-explainer-video) |
| Generative art | noise flow fields, particles, fractals, seeded | openers, ambient, music visuals | p5.js, Three.js (anthropics algorithmic-art skill) |
| 3D scene | isometric worlds, orbiting camera, real light | product, spatial stories | Three.js, Blender MCP |
| Character / mascot | vector character blinks, waves, bounces | IP, stickers, loaders | SVG split into parts + GSAP, Lottie |
| Paper collage / vintage | paper texture, letters, stamps, old photos, price tags | history, biography, mystery | Remotion + CSS textures |
| Whiteboard / hand-drawn | marker strokes drawing on, handwriting, highlighter | teaching, processes | SVG stroke animation, Canvas |
| Watercolor storybook | pencil line draws in, watercolor bleeds, page-turn / wet-brush transitions | picture books, bedtime stories | hand-drawn-storybook-animation-skill |
| Ink scroll / 宋韵 | long horizontal scroll, ink wash, vertical type | Chinese culture (清明上河图) | Remotion/Canvas |

Strong art directions seen in the bookmarks: time-reversal restorations (ruins reassembling), city or history films built on real data, a painting being painted.

## Asset sources

- **Code-drawn** (zero copyright risk): SVG, procedural strokes, particles, geometry. Stylised, not photoreal.
- **Public domain art and photos**: Wikimedia Commons, Met Open Access, Art Institute of Chicago (Public Domain filter), Rijksmuseum. Confirm public domain or CC0.
- **AI images**: GPT-image, Nano Banana, Seedream, Midjourney (most beautiful, least editable); LottieFiles Prompt-to-Vector (editable layered vectors).
- **Character sheet**: white-background 4-view (front, back, side, face close-up) at 16:9, plus an expression sheet. Scenes: the full panorama, or a symmetric front and back, so reverse shots don't break.
- **Fonts**: Source Han Serif / Sans (思源宋体 / 黑体) for CJK; check licenses before using system fonts commercially.

## Voice

- edge-tts (free, e.g. zh-CN-XiaoxiaoNeural), then Whisper transcribes it back so every word can be checked against the script. Write numbers as spoken words (一八八九年).
- 火山引擎 豆包 TTS 2.0: per-character voices (gentle narrator, lively child, creature sounds only).
- ElevenLabs: cloning. Generate all of a character's lines in one pass for consistency, and keep one clone per vocal register.
- Keys go in `.env` under a known variable name; never paste or show them.
- Retime picture and subtitles to the real voice durations.

## Music and SFX

Synthesize in code (Web Audio / Node / Python) on the picture's timeline, or use Suno for songs; Pixabay and Freesound for effects (check each license). If you supply a track, measure its beats before animating.

## Hybrid route (generative video + code)

- **Generate-then-trace**: a video model (Seedance) renders base shots for character motion and physics; Claude redraws the whole thing in JS on top, and only the drawn layer is shown.
- Blender greybox video steers blocking and camera. Keep figures vague (blocks); detailed poses get copied literally.
- A black-and-white line-art storyboard image strongly steers video models.
- Strip the audio from reference videos and turn off auto-BGM in generators.
- Unify color across shots in DaVinci; upscale with Topaz.
