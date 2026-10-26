// Motion tokens: import everywhere, no inline numbers.
export const EASE = {
  enter: 'cubic-bezier(0.16, 1, 0.3, 1)',   // ease-out-expo
  premium: 'cubic-bezier(0.22, 1, 0.36, 1)', // ease-out-quint
  move: 'cubic-bezier(0.76, 0, 0.24, 1)',   // ease-in-out-quart
  exit: 'cubic-bezier(0.7, 0, 0.84, 0)',    // ease-in-expo
  pop: 'cubic-bezier(0.34, 1.56, 0.64, 1)', // ease-out-back
};
export const MS = { feedback: 150, move: 400, hero: 750, exit: 240 };
export const STAGGER = { letter: 30, word: 90, item: 60 };

// Damping ratio from stiffness/damping/mass (1 = no bounce).
export const dampingRatio = (k, c, m = 1) => c / (2 * Math.sqrt(k * m));

// Closed-form spring progress 0 -> 1 at time t (s). zeta: damping ratio, f: natural frequency in Hz.
export function spring(t, zeta = 0.75, f = 2) {
  if (t <= 0) return 0;
  const w = 2 * Math.PI * f;
  if (zeta >= 1) return 1 - Math.exp(-w * t) * (1 + w * t);
  const wd = w * Math.sqrt(1 - zeta * zeta);
  return 1 - Math.exp(-zeta * w * t) * (Math.cos(wd * t) + (zeta * w / wd) * Math.sin(wd * t));
}

// Cubic-bezier easing as a function (x1, y1, x2, y2) -> (p in 0..1) -> eased value.
export function bezier(x1, y1, x2, y2) {
  const cx = 3 * x1, bx = 3 * (x2 - x1) - cx, ax = 1 - cx - bx;
  const cy = 3 * y1, by = 3 * (y2 - y1) - cy, ay = 1 - cy - by;
  const sx = (u) => ((ax * u + bx) * u + cx) * u;
  const sy = (u) => ((ay * u + by) * u + cy) * u;
  const dx = (u) => (3 * ax * u + 2 * bx) * u + cx;
  return (p) => {
    if (p <= 0) return 0;
    if (p >= 1) return 1;
    let u = p;
    for (let i = 0; i < 8; i++) {
      const e = sx(u) - p, d = dx(u);
      if (Math.abs(e) < 1e-6 || Math.abs(d) < 1e-6) break;
      u -= e / d;
    }
    return sy(Math.min(1, Math.max(0, u)));
  };
}

// Progress of a segment [start, start + dur] at time t, clamped, with an easing fn.
export const seg = (t, start, dur, ease = (x) => x) => ease(Math.min(1, Math.max(0, (t - start) / dur)));

// Seeded PRNG (mulberry32). Seed per frame for grain: rng(frameIndex).
export function rng(seed) {
  let a = seed >>> 0;
  return () => {
    a = (a + 0x6d2b79f5) >>> 0;
    let x = Math.imul(a ^ (a >>> 15), 1 | a);
    x = (x + Math.imul(x ^ (x >>> 7), 61 | x)) ^ x;
    return ((x ^ (x >>> 14)) >>> 0) / 4294967296;
  };
}

// Beat frame without drift: round per beat, never accumulate.
export const beatFrame = (n, bpm, fps) => Math.round((n * 60 / bpm) * fps);
