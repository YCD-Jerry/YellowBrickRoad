# Motion vocabulary: say exactly how it moves

When the user can see an effect but can't name it, find its name here (or in the Motion Prompt library) and write: trigger + type + duration/easing + end state.

## Four layers of any web/UI motion

1. **Tool**: CSS, Web Animations, Motion, GSAP, Three.js, Lottie, Rive. Check the project stack first and reuse it; simple effects stay in CSS.
2. **Trigger**: when it starts.
3. **Type**: how it moves.
4. **UX rule**: feedback, affordance, focus, reduced motion.

## Triggers

- Hover: enter / leave / held state / intent (short dwell before menus open) / group (whole card responds) / proximity. Common pairings: reveal, lift + shadow, swap, underline grow, tilt, magnetic.
- Focus: focus, focus-visible (keyboard only), focus-within.
- Click/tap/press: active (shrink while held), toggle, long press.
- Pointer: move, position mapped to tilt/light/gradient center, proximity, entry direction, velocity (trails, stretch).
- Scroll-triggered (in view: once/replay, direction, trigger point) vs scroll-linked (scrub, pin, progress). The first is like pressing play; the second is like dragging a video scrubber.
- Gesture: drag start/move/end (snap or spring back), swipe, pinch, rotate.
- Load/route: page load, mount, route enter/exit, after transition complete, data ready (skeleton -> content).
- State change: expand/collapse, select, loading/success/error, value change.
- Timer/idle: delay, autoplay, interval, idle, loop. Pause on interaction, hidden tab, or reduced motion.

## Feel words

easing (linear only for rotation/progress) · duration tiers (short: buttons and icons; medium: cards, menus, modals; slow: hero, page transitions) · delay (builds reading order; never delay feedback) · stagger (should read as one continuous move, not a queue) · spring (slight overshoot / stiff / soft / "no jelly").

## Enter, exit, reveal

fade · crossfade (add a layout animation if the sizes differ) · slide (direction = where the thing lives) · scale (from its trigger point) · blur reveal (heroes only) · clip-path reveal (geometric window) · mask reveal (gradient, texture, ink, light sweep) · wipe transition.

## Text

text reveal by line / word / character / masked / blur. A line reveal keeps sentences readable. For Chinese word reveals, group by semantic phrase. Body text never animates per character. Example brief: "Headline by line reveal, subtitle fades in after, three cards stagger in; soft and restrained; body text not typed out."

## Later dictionary entries (part 2 of the source)

parallax, horizontal scroll, scroll storytelling, magnetic button, cursor follower, card tilt, cursor spotlight, layout transitions, page transitions.

## Video camera names

dolly in/out, dolly zoom (vertigo), rack focus, FPV drone, whip pan, crash zoom, crane/jib, orbit, truck, pedestal, tilt, match cut, J-cut, L-cut, smash cut. Always add seconds and speed: "dolly in, 3 s, slowly toward the face".

## "Claude feel" micro-interaction numbers (reverse-engineered from Claude Desktop, Caho1/open-claude-ui)

- Scroll edges fade through a 7-step nonlinear opacity ladder that zeroes when you reach the top or bottom (mist, not a cut).
- Springs are tuned per component: button tap settles in 0.22 s, card expand stops at 0.35 s, a success checkmark bounces twice, a dragged sidebar has zero bounce and snaps like a magnet.
- Autoscroll follows streaming text, but scrolling up releases it within 150 ms.
- Zoom centers on the cursor; movement under 4 px is not a drag; double-clicking a splitter gives 50/50.
- Hierarchy comes from 4 nearly identical background layers, not borders; dark mode drops white outlines.
- The voice waveform gates noise below 8% and compresses with a power of 0.7.

## Libraries of named effects

- Motion Prompt (showheyohtaki.github.io; Chinese fork motion-prompt.2077tech.com, github liunnn1994/motion-prompt): about 120 named effects across camera language, UI components and motion graphics, each with a live demo. Give it to Claude, pick an effect by name, and say where to use it.
- emilkowalski/skills `animation-vocabulary`: turns a vague description into the standard term.
- designspells.com: delightful micro-interactions.
