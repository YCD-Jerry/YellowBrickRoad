---
name: test-with-variable-frame-time
description: "Robot runs of interactive mechanics must use variable dt (0.008–0.25 s, jitter); fixed 1/60 steps hid a spring that blew up to NaN"
metadata:
  node_type: memory
  type: feedback
  originSessionId: f85a599d-ec83-4819-b783-f167a2d9a28b
  modified: 2026-11-07T17:21:23.954Z
---

Any robot or eval run of something driven by Time.deltaTime (follow-the-hand springs, drag, physics-like motion) must also run with variable frame times: 0.008, 0.033, 0.1, 0.25 s and random jitter, checking for NaN and things leaving the screen. Use exact (closed-form) springs, cap dt, and guard against non-finite values.

**Why:** 2026-11-08 the user found Chapter 7's stoke and sweep chores broken. An explicit-Euler critically damped spring (tau 0.05) diverged to NaN whenever a frame was longer than tau. Chapter 7's robot used fixed 1/60 steps and the commander only reviewed screenshots, so both passed it. The user had to find it in play.

**How to apply:** when reviewing any interactive mechanic, ask for the variable-dt stress numbers before passing it, and read the console for runtime errors after the user plays. See [[job-checks-can-fail-silently]].
