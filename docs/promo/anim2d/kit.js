// Shared maths and the paint kit. Everything is seeded; nothing reads the clock.
'use strict';
const W = 1920, H = 1080, FPS = 30;
const clamp = (x, a = 0, b = 1) => Math.min(b, Math.max(a, x));
const lerp = (a, b, k) => a + (b - a) * k;
const sst = (a, b, x) => { const k = clamp((x - a) / (b - a)); return k * k * (3 - 2 * k); };
const easeIn = k => Math.pow(clamp(k), 2.4);
const easeOut = k => 1 - Math.pow(1 - clamp(k), 3);
const TAU = 6.2832;
function hsh(n) { n = Math.imul(n ^ 0x9E3779B9, 0x85EBCA6B); n ^= n >>> 13; n = Math.imul(n, 0xC2B2AE35); n ^= n >>> 16; return (n >>> 0) / 4294967296; }
const h2 = (a, b) => hsh(a * 7919 + b * 104729 + 13);
function hex(c) { return [parseInt(c.slice(1, 3), 16), parseInt(c.slice(3, 5), 16), parseInt(c.slice(5, 7), 16)]; }
function mix(a, b, k) { const A = hex(a), B = hex(b); k = clamp(k); return '#' + [0, 1, 2].map(i => Math.round(lerp(A[i], B[i], k)).toString(16).padStart(2, '0')).join(''); }
function rgba(c, a) { const A = hex(c); return `rgba(${A[0]},${A[1]},${A[2]},${clamp(a)})`; }
const mix3 = (a, b, c, k) => k < 0.5 ? mix(a, b, k * 2) : mix(b, c, k * 2 - 1);
const ramp = (pal, k) => { k = clamp(k) * (pal.length - 1); const i = Math.min(pal.length - 2, Math.floor(k)); return mix(pal[i], pal[i + 1], k - i); };
function mk(w, h) { const c = document.createElement('canvas'); c.width = w; c.height = h; return c; }
function blurred(src, px) { const c = mk(src.width, src.height), x = c.getContext('2d'); x.filter = `blur(${px}px)`; x.drawImage(src, 0, 0); return c; }

let ctx = null;                 // the canvas being drawn on; painters and rigs all use it
let S = 0;                      // storm amount 0..1 (Kansas only)
const dim = (c, k = 1) => S > 0 ? mix(c, '#191B36', S * 0.6 * k) : c;
const OL = '#3A2530';           // warm dark outline for characters

// ---- brushwork ----
// a mass of short strokes inside an ellipse, lit from (lx, ly); pal runs dark -> light
function foliage(cx, cy, rx, ry, seed, pal, n, o = {}) {
  const lx = o.lx ?? 0.5, ly = o.ly ?? -0.8, L = o.len ?? Math.max(7, rx * 0.16), ds = [];
  for (let i = 0; i < n; i++) {
    const a = h2(seed, i) * TAU, r = Math.sqrt(h2(seed + 1, i)) * (0.82 + 0.3 * Math.sin(a * 3 + seed) * h2(seed + 2, i % 7));
    const dx = Math.cos(a) * r, dy = Math.sin(a) * r, k = clamp(0.5 + 0.42 * (dx * lx + dy * ly) + (h2(seed + 3, i) - 0.5) * 0.55);
    ds.push([cx + dx * rx, cy + dy * ry, k, i]);
  }
  ds.sort((p, q) => p[2] - q[2]);
  for (const [x, y, k, i] of ds) { ctx.fillStyle = ramp(pal, k); ctx.save(); ctx.translate(x, y); ctx.rotate((o.ang ?? -0.7) + (h2(seed + 4, i) - 0.5) * 1.6); ctx.beginPath(); ctx.ellipse(0, 0, L * (0.5 + 0.8 * h2(seed + 5, i)), L * 0.24 * (0.7 + 0.6 * h2(seed + 6, i)), 0, 0, TAU); ctx.fill(); ctx.restore(); }
}
// strokes scattered over a rectangle; col(k) gets a 0..1 noise
function hatch(x0, y0, w, h, seed, n, colFn, o = {}) {
  const L = o.len ?? 16, ang = o.ang ?? 0, wd = o.wid ?? 0.25;
  for (let i = 0; i < n; i++) { const x = x0 + h2(seed, i) * w, y = y0 + h2(seed + 1, i) * h; ctx.fillStyle = colFn(h2(seed + 2, i), (y - y0) / h, x, y); ctx.save(); ctx.translate(x, y); ctx.rotate(ang + (h2(seed + 3, i) - 0.5) * (o.jit ?? 0.6)); ctx.beginPath(); ctx.ellipse(0, 0, L * (0.5 + h2(seed + 4, i)), L * wd, 0, 0, TAU); ctx.fill(); ctx.restore(); }
}
function tuft(x, y, h, seed, pal, n = 7, lean = 0) {
  for (let i = 0; i < n; i++) { const a = (i / (n - 1) - 0.5) * 1.1 + lean + (h2(seed, i) - 0.5) * 0.3, hh = h * (0.6 + 0.5 * h2(seed + 1, i)), w = Math.max(1.2, h * 0.055); ctx.fillStyle = ramp(pal, h2(seed + 2, i)); ctx.beginPath(); ctx.moveTo(x - w, y); ctx.quadraticCurveTo(x + Math.sin(a) * hh * 0.4, y - hh * 0.6, x + Math.sin(a) * hh, y - Math.cos(a) * hh); ctx.quadraticCurveTo(x + Math.sin(a) * hh * 0.5 + w, y - hh * 0.5, x + w, y); ctx.fill(); }
}
function star(x, y, r, col, core = '#F6D768') { ctx.fillStyle = col; ctx.beginPath(); for (let i = 0; i < 10; i++) { const a = i * TAU / 10 - 1.57, rr = i % 2 ? r * 0.42 : r; ctx.lineTo(x + Math.cos(a) * rr, y + Math.sin(a) * rr); } ctx.fill(); ctx.fillStyle = core; ctx.beginPath(); ctx.arc(x, y, r * 0.24, 0, TAU); ctx.fill(); }
function tree(x, y, h, seed, pal, o = {}) {
  const tw = h * 0.07, bark = o.bark ?? ['#5A4032', '#8A6A4E'];
  ctx.fillStyle = bark[0]; ctx.beginPath(); ctx.moveTo(x - tw * 1.5, y); ctx.quadraticCurveTo(x - tw * 0.6, y - h * 0.3, x - tw * 0.5, y - h * 0.62); ctx.lineTo(x + tw * 0.5, y - h * 0.62); ctx.quadraticCurveTo(x + tw * 0.7, y - h * 0.3, x + tw * 1.6, y); ctx.fill();
  ctx.fillStyle = bark[1]; ctx.beginPath(); ctx.moveTo(x + tw * 0.1, y); ctx.quadraticCurveTo(x + tw * 0.2, y - h * 0.3, x + tw * 0.1, y - h * 0.62); ctx.lineTo(x + tw * 0.5, y - h * 0.62); ctx.quadraticCurveTo(x + tw * 0.7, y - h * 0.3, x + tw * 1.6, y); ctx.fill();
  ctx.strokeStyle = bark[0]; ctx.lineCap = 'round'; ctx.lineWidth = tw * 0.6; for (let i = 0; i < 3; i++) { const a = -1.57 + (i - 1) * 0.75; ctx.beginPath(); ctx.moveTo(x, y - h * 0.55); ctx.quadraticCurveTo(x + Math.cos(a) * h * 0.12, y - h * 0.62, x + Math.cos(a) * h * 0.26, y - h * 0.6 + Math.sin(a) * h * 0.2); ctx.stroke(); }
  const nb = o.blobs ?? 6; for (let i = 0; i < nb; i++) { const a = h2(seed, i) * TAU, r = h * 0.2 * Math.sqrt(h2(seed + 1, i)); const bx = x + Math.cos(a) * r * 1.5, by = y - h * 0.74 + Math.sin(a) * r * 0.9, br = h * (0.15 + 0.1 * h2(seed + 2, i)); foliage(bx, by, br * 1.25, br, seed + 10 * i, pal, o.n ?? 170, { len: br * 0.2 }); if (o.fruit) for (let j = 0; j < 3; j++) { ctx.fillStyle = o.fruit; ctx.beginPath(); ctx.arc(bx + (h2(seed + 7, i * 3 + j) - 0.5) * br * 1.6, by + (h2(seed + 8, i * 3 + j) - 0.2) * br, h * 0.016, 0, TAU); ctx.fill(); } }
}
// a soft painted cloud: many flat dabs, lit from above
function cloud(cx, cy, w, h, seed, pal, n = 360) {
  const ds = []; for (let i = 0; i < n; i++) { const u = h2(seed, i), e = Math.pow(1 - Math.pow(2 * u - 1, 2), 0.55) * (0.55 + 0.45 * Math.sin(u * 9 + seed) ** 2), v = Math.pow(h2(seed + 1, i), 1.4); ds.push([cx + (u - 0.5) * w * 0.9, cy - v * e * h * 0.8, (12 + 40 * h2(seed + 2, i)) * (0.5 + 0.7 * e) * w / 900, clamp(v * e * 1.5 + (h2(seed + 3, i) - 0.5) * 0.3)]); }
  ds.sort((a, b) => a[3] - b[3]);
  for (const [x, y, r, k] of ds) { ctx.fillStyle = rgba(ramp(pal, k), 0.9); ctx.beginPath(); ctx.ellipse(x - k * 5, y - k * 7, r * 1.5, r * 0.82, 0, 0, TAU); ctx.fill(); }
  for (let i = 0; i < 20; i++) { ctx.fillStyle = rgba(ramp(pal, 0.2 + 0.4 * h2(seed + 9, i)), 0.5); ctx.beginPath(); ctx.ellipse(cx + (h2(seed + 5, i) - 0.5) * w * 0.8, cy + 4 + 22 * h2(seed + 6, i) * h / 380, (50 + 110 * h2(seed + 7, i)) * w / 900, 3 + 6 * h2(seed + 8, i), 0, 0, TAU); ctx.fill(); }
}
// yellow bricks in a band seen from the side: rows get taller toward the viewer
const BRICK = ['#C9941A', '#DDA922', '#E9B824', '#F2C94C', '#F7DC78'];
function bricks(x0, x1, yTop, yBot, seed, bw = 46) {
  ctx.fillStyle = '#8E6512'; ctx.fillRect(x0, yTop, x1 - x0, yBot - yTop);
  const rows = 6; let y = yTop;
  for (let r = 0; r < rows; r++) {
    const rh = (yBot - yTop) * (1 + 0.27 * r) / (rows + 0.27 * rows * (rows - 1) / 2), w = bw * (0.62 + 0.14 * r);
    for (let x = x0 - (r % 2) * w / 2 - h2(seed, r) * w; x < x1; x += w) { const k = h2(seed + r + 1, Math.round(x)); ctx.fillStyle = ramp(BRICK, 0.15 + 0.7 * k); ctx.fillRect(x + 1.5, y + 1.5, w - 3, rh - 3); ctx.fillStyle = rgba('#FFF3B8', 0.45); ctx.fillRect(x + 1.5, y + 1.5, w - 3, Math.max(1.5, rh * 0.14)); if (k > 0.86) { ctx.fillStyle = rgba('#7A560F', 0.35); ctx.fillRect(x + w * 0.2, y + rh * 0.4, w * 0.3, rh * 0.2); } }
    y += rh;
  }
  ctx.fillStyle = '#A87B14'; ctx.fillRect(x0, yTop - 3, x1 - x0, 5); ctx.fillStyle = '#7C5810'; ctx.fillRect(x0, yBot - 3, x1 - x0, 7);
}
let PAPER = null, GRAIN = null;
function paintPaper() {
  const c = mk(W, H), x = c.getContext('2d'); x.fillStyle = '#808080'; x.fillRect(0, 0, W, H);
  for (let i = 0; i < 2600; i++) { const v = h2(90, i) > 0.5 ? 255 : 0; x.strokeStyle = `rgba(${v},${v},${v},0.05)`; x.lineWidth = 2 + 10 * h2(91, i); x.lineCap = 'round'; const px = h2(92, i) * W, py = h2(93, i) * H, L = 30 + 150 * h2(94, i), a = (h2(95, i) - 0.5) * 0.5; x.beginPath(); x.moveTo(px, py); x.lineTo(px + Math.cos(a) * L, py + Math.sin(a) * L); x.stroke(); }
  return c;
}
function paintGrain() { const g = mk(256, 256), x = g.getContext('2d'), d = x.createImageData(256, 256); for (let i = 0; i < 65536; i++) { const v = 128 + (hsh(i * 3 + 1) - 0.5) * 255; d.data[i * 4] = d.data[i * 4 + 1] = d.data[i * 4 + 2] = v; d.data[i * 4 + 3] = 255; } x.putImageData(d, 0, 0); return g; }
// paint into a new canvas with the kit
function painted(w, h, fn) { const c = mk(w, h), keep = ctx; ctx = c.getContext('2d'); fn(ctx); ctx = keep; return c; }
