# Directing: story, studio workflow, briefs

Synthesised from the user's X bookmarks (sources in `sources.md`). Use this before any code: most visual failures start before rendering.

## 1. Story first (when the piece tells something)

- Pick a topic with a strong contrast or a little-known fact; open on the surprising fact, not on "who is X".
- Script along an emotion curve: hook -> difficulty -> warmth -> fall -> question/turn -> low point -> big reversal -> closing line.
- Write the script in 3 rounds: draft -> self-critique as a picky viewer **and** an animation director (where is it flat, illogical, not worth sharing) -> revise -> storyboard sheet (one panel per shot: framing, content, line).
- Short explainers: Hook -> Why -> Process -> Essence -> Tips -> End card, 4-8 s per beat, under 1 min.
- Save the script and lines to markdown files at once; long sessions compact context and forget lines.
- Get the storyboard approved before writing animation code; add voice and sound last.

## 2. One-agent studio (five departments, separate stages)

| Department | Produces | Acceptance |
|---|---|---|
| Director | BRIEF.md: what the viewer must understand at each stage | story readable without text overload; real product material present (if missing, ask, never fake a screen) |
| Art Director | STYLE.md from 2-3 references, each given one job (type / a transition / pacing); extract principles not subjects; measure ref timing with ffmpeg frames; includes an avoid list | no adjective left undefined |
| Animator | STORYBOARD.md with frame numbers; scene end state = next scene start (continuity) | events land on planned frames |
| Render Engineer | stills at representative frames first, then the key interval, final render last | renders exist and match spec |
| Critic | review in a **fresh context** with only the brief + rendered frames; never trusts the animator's description | defect list with frames + RECHECK frames |

Rules: repairs stay local (a frame-210 defect never rewrites the storyboard); set a retry budget and a stop rule (after N failed attempts explain the blocker and ask); never delete a verification check to pass. Keep CLAUDE.md as permanent studio rules; every recurring critic finding becomes a rule, a component, or a check. After the first project passes, save the *method* (not the content) as a skill.

For long autonomous runs, ask for `ANIMATION_GUIDE.md` (brief for parallel subagents) and `STORYBOARD.md`, chapters in `src/ch/`.

## 3. Director's brief skeleton (for big pieces / overnight runs)

1. Film in one line (logline + the feeling).
2. References: source video/song/images/prior work; what to keep, what to push.
3. Tools, keys (by env var name, never pasted), budget, where docs live.
4. Character bible: proportions, palette, expressions, an identity lock that survives every style change.
5. Beat sheet: hook in the first 2 s, a visual payoff every 3-5 s, acts with timestamps.
6. On-screen text: when big and present, when subtitle-like; compose shots leaving room for it (subject right, words left).
7. Workflow gates: plan -> rig -> stills -> animatic -> full pass -> polish -> audio -> render. Don't skip gates.
8. Critique loop: render stills, score them, list the 3 worst problems, fix, repeat until every score ≥ 8.
9. Deliverables: final MP4, loop check, poster frame, contact sheet, clean source + README.

Reference-video brief pattern: attach a short (~5 s) reference; research the brand's earlier designs; state direction (e.g. bold, light mode, clean; ban named clichés like beige "artsy" looks and eyebrow labels); rules (study the reference's smoothness, timing, shot lengths, fonts; borrow techniques but redesign to your own taste; every morph perfect); an idea menu; how it should end.

## 4. Using references

- Naming a style beats describing it. Hand over real material: the brand's actual site code (have Claude read it and write one style file), a frame (say what to take: palette/type/grain, and what not: subject), a video (extract frames, describe pacing shot by shot before coding), or your own image library (write `style_guide.md` from it first).
- Given look + constraints, let the model pick the technique unless a framework is needed for reuse.
- One-liner prompts (e.g. "showreel for a résumé") only test the engine; they produce look-alike results.

## 5. Spec pattern: state list, not vibe

For UI/product motion: ask for 8-12 states, one shape that is never cut and morphs size/radius/color between states, a cursor that drives each change with real clicks, last frame equals first. A fake UI is a film set where every element has a known state.

## 6. Camera and editing language (name it, then give seconds and speed)

- Shot size by what must be seen: extreme wide (scale) · wide (whole-body action) · medium (face + gesture) · close (reaction) · close-up (face/hand/object) · extreme close-up (eye, fingertip). Write the real framing ("full body, feet in frame").
- Angle: eye level · high · low · top-down (layouts, steps) · over-the-shoulder (relationship) · POV (look -> what is seen -> reaction).
- Moves: fixed (state relative to what) · pan/tilt (rotate) vs truck (slide sideways): write where the camera moves and where it looks separately · push-in (camera moves) vs zoom (focal length) · follow (from which side) · dolly zoom · rack focus · FPV fly-through · whip pan · crane.
- Cuts: hard cut on the beat · match cut (shared shape/motion) · J-cut (next sound first) · L-cut · mask wipe. Changing subject is usually a cut, not a move. One main camera move per first version.
- Continuity: keep screen direction and the 180° axis; track what each hand holds; keep a continuity card (positions, costume, props). Each cut should let the viewer learn one more thing.
- Composition: keep the acting parts in frame, leave lead room for the coming action and captions; focus (what is sharp) ≠ depth of field ≠ focal length; soft vs hard light is judged by shadow edges; keep light direction and color temperature consistent between adjacent shots.

## 7. Making it look expensive (explainer rules)

- One sentence, one picture; static text never longer than ~2 s.
- Concrete over abstract: props instead of people (two chairs shaking = an argument), numbers instead of adjectives.
- Background color carries emotion: darker for lows and climaxes, lighter for facts.
- Visual language grows out of the subject (Van Gogh -> swirling brushstrokes, gilt frames, serif type).
- One hero per frame, at most 1-2 supporting stickers.
- Hold the climax ~2 s longer; it doubles as the cover frame (put the richest text-free frame in the first 0.5 s for X previews).
- Mix 2-4 styles so it does not read as a template.
- Music need not fill everything; quiet stretches with only ambience feel better.
- Never publish because the agent says "done": watch it all yourself.

## 8. Effort and cost

Medium for fixes and re-renders; xhigh for new films; max only when the opening seconds must carry a launch. Keep one session per brand so the renderer, synth and export pipeline get reused. Iteration is the method: honest makers report 3 prompts, or 163 calls over ~7 hours.
