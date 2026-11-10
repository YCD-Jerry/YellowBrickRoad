// Kansas: the prairie, the storm, the cyclone. One world, six camera set-ups.
'use strict';
const FGC = mk(W, H), FGX = FGC.getContext('2d');
// ---------- palette (calm -> storm) ----------
const P = {
  skyTop: ['#4E78B8', '#12162B'], skyMid: ['#F0C9A2', '#3A3350'], skyLow: ['#FFDDA0', '#9A5732'],
  grassFar: ['#E6C873', '#5F5942'], grassNear: ['#C08E2E', '#403B2F'], grassLit: ['#FFE596', '#948A60'], grassFg: ['#5E4320', '#14142A'],
  dirt: ['#B27A44', '#3B2F33'],
};
const pc = k => mix(P[k][0], P[k][1], S);
function gust(x, t) { const a = Math.sin(x * 0.0042 - t * 1.7) + 0.5 * Math.sin(x * 0.0113 - t * 2.9 + 1.3) + 0.25 * Math.sin(x * 0.027 - t * 4.1); return clamp(0.5 + a / 2.6); }
const windAmp = () => 0.14 + 0.86 * S;

// ---------- painted, cached pieces ----------
const CLOUDS = [], BANK = [];
function paintBank(L) {
  const w = 4400, h = 820, c = mk(w, h), x = c.getContext('2d'), base = ['#302D4D', '#272642', '#1C1C34'][L], lit = ['#56507A', '#454066', '#353253'][L];
  x.fillStyle = base; x.fillRect(0, 0, w - 400, h - 330);
  for (let i = 0; i < 170; i++) {
    const edge = i >= 150, r = edge ? 170 + 80 * h2(80 + L, i) : 90 + 210 * h2(80 + L, i), cx = edge ? w - 430 + 90 * h2(81 + L, i) : h2(81 + L, i) * (w - 340), cy = edge ? (i - 150) / 20 * (h - 300) : h - 330 + 250 * Math.pow(h2(82 + L, i), 1.6) - r * 0.5;
    const g = x.createRadialGradient(cx - r * 0.35, cy - r * 0.4, r * 0.05, cx, cy, r);
    g.addColorStop(0, mix(base, lit, 0.7)); g.addColorStop(0.45, base); g.addColorStop(1, base);
    x.fillStyle = g; x.beginPath(); x.arc(cx, cy, r, 0, 6.2832); x.fill();
  }
  // burnt light from the horizon catches the undersides
  x.globalCompositeOperation = 'source-atop'; const g = x.createLinearGradient(0, h - 260, 0, h); g.addColorStop(0, 'rgba(190,96,58,0)'); g.addColorStop(1, 'rgba(190,96,58,0.26)'); x.fillStyle = g; x.fillRect(0, 0, w, h);
  return c;
}

// ---------- sky ----------
function drawSky(t, cam, yh) {
  const g = ctx.createLinearGradient(0, 0, 0, Math.max(yh, 300));
  g.addColorStop(0, pc('skyTop')); g.addColorStop(0.42, mix(pc('skyTop'), pc('skyMid'), 0.55)); g.addColorStop(0.78, pc('skyMid')); g.addColorStop(1, pc('skyLow'));
  ctx.fillStyle = g; ctx.fillRect(0, 0, W, H);
  const sx = W * 0.74 - cam.x * 0.04, sy = yh - 40, a = 1 - S;
  const sg = ctx.createRadialGradient(sx, sy, 0, sx, sy, 900); sg.addColorStop(0, rgba('#FFF6D6', 0.9 * a)); sg.addColorStop(0.16, rgba('#FFE9B0', 0.5 * a)); sg.addColorStop(0.5, rgba('#FFE0A6', 0.18 * a)); sg.addColorStop(1, 'rgba(255,224,166,0)'); ctx.fillStyle = sg; ctx.fillRect(0, 0, W, H);
  ctx.fillStyle = rgba('#FFFCEE', 0.95 * a); ctx.beginPath(); ctx.arc(sx, sy, 62, 0, 6.2832); ctx.fill();
  // long rose streaks low in the sky
  for (let i = 0; i < 12; i++) { const y = yh - 60 - 300 * h2(50, i), x = ((h2(51, i) * 2600 + t * 6 - cam.x * 0.05) % 2600) - 340; ctx.fillStyle = rgba(i % 3 ? '#F2A79E' : '#FFF0CF', (0.34 + 0.3 * h2(52, i)) * a); ctx.beginPath(); ctx.ellipse(x, y, 190 + 380 * h2(53, i), 5 + 9 * h2(54, i), 0, 0, 6.2832); ctx.fill(); }
}
function drawClouds(t, cam, yh) {
  ctx.globalAlpha = 1 - 0.92 * S;
  for (let i = 0; i < 6; i++) { const sc = 0.55 + 0.75 * h2(3, i), c = CLOUDS[i % CLOUDS.length]; const x = ((h2(4, i) * 3000 + i * 500 + t * (9 + 10 * sc) * (1 + 4 * S) - cam.x * 0.1 * sc) % 3000) - 600, y = yh - 190 - 470 * h2(5, i) - c.height * sc * 0.8; ctx.drawImage(c, x, y, c.width * sc, c.height * sc); }
  ctx.globalAlpha = 1;
}
function drawBirds(t, cam, yh) {
  const a = 1 - sst(0.1, 0.4, S); if (a <= 0) return; ctx.strokeStyle = rgba('#4B3A4A', 0.8 * a); ctx.lineWidth = 2.2; ctx.lineCap = 'round'; ctx.beginPath();
  for (let i = 0; i < 16; i++) { const x = 760 + t * 46 + 260 * h2(55, i) + 30 * Math.sin(t + i) - cam.x * 0.06, y = yh - 330 - 150 * h2(56, i) + 12 * Math.sin(t * 1.3 + i * 2), f = Math.sin(t * 9 + i * 1.7) * 5, s = 5 + 4 * h2(57, i); ctx.moveTo(x - s, y - f); ctx.quadraticCurveTo(x - s * 0.4, y - 2, x, y); ctx.quadraticCurveTo(x + s * 0.4, y - 2, x + s, y - f); }
  ctx.stroke();
}
function drawStormBank(t, cam, yh) {
  const k = BANKK; if (k <= 0) return; const lead = lerp(-500, W + 1500, k);
  for (let L = 0; L < 3; L++) { const sc = 1 + 0.12 * L, x = lead - 4400 * sc - 230 * L - cam.x * (0.06 + 0.03 * L) + 30 * Math.sin(t * 0.4 + L), y = yh - 820 * sc - 40 - 70 * L - (cam.y + 170) * 0.45 + 10 * Math.sin(t * 0.6 + L * 2); ctx.drawImage(BANK[L], x, y, 4400 * sc, 820 * sc); ctx.fillStyle = ['#302D4D', '#272642', '#1C1C34'][L]; if (y > 0) ctx.fillRect(x, -2, 4000 * sc, y + 4); }
}

// ---------- prairie ----------
const HORIZON = -90, rowY = d => HORIZON + 250 * Math.pow(d, 1.55);
const ROWS = []; for (let i = 0; i < 36; i++) { const d = Math.pow(i / 35, 1.25) * 1.32, y = rowY(d); ROWS.push({ d, y, h: 5 + 80 * Math.pow(d, 1.3), sp: 4 + 15 * d, pf: lerp(0.5, 1, clamp(d / 0.58)) + Math.max(0, d - 0.58) * 0.75, path: 1 - 0.72 * Math.exp(-Math.pow((y - 30) / 20, 2)) }); }
function rowColor(r) { return r.d > 1.04 ? mix(pc('grassNear'), pc('grassFg'), (r.d - 1.04) / 0.2) : mix(pc('grassFar'), pc('grassNear'), Math.pow(r.d, 0.8)); }
function drawRow(ri, t, cam) {
  const r = ROWS[ri], col = rowColor(r), off = cam.x * (1 - r.pf), fg = r.d > 1.04;
  const half = W / 2 / cam.z + 90, x0 = cam.x - half - off, x1 = cam.x + half - off;
  ctx.fillStyle = col; ctx.fillRect(cam.x - half - 100, r.y - 1 + (fg && cam.z > 1.5 ? r.h * 0.25 : 0), 2 * half + 200, 900);
  const amp = windAmp(), i0 = Math.floor(x0 / r.sp), i1 = Math.ceil(x1 / r.sp);
  const tones = [mix(col, '#2A1A08', 0.16), col, mix(col, pc('grassLit'), fg ? 0.12 : 0.4), mix(col, pc('grassLit'), fg ? 0.3 : 0.92)];
  for (let pass = 0; pass < 4; pass++) {
    ctx.fillStyle = tones[pass]; ctx.beginPath();
    for (let i = i0; i <= i1; i++) {
      const a = h2(ri, i), b = h2(ri + 99, i), g = gust(i * r.sp + r.d * 300, t);
      const tone = g > 0.6 && a > 0.3 ? 3 : (b > 0.72 ? 2 : (a < 0.28 ? 0 : 1)); if (tone !== pass) continue;
      const x = i * r.sp + (a - 0.5) * r.sp * 1.6 + off, hh = r.h * (0.5 + 1.0 * b) * r.path, w = 1.3 + r.h * 0.065;
      const bend = hh * (0.1 + (a - 0.5) * 0.3 + amp * (0.25 + 0.95 * g)), ty = r.y - hh * (1 - 0.35 * amp * g);
      ctx.moveTo(x - w, r.y + 2); ctx.quadraticCurveTo(x - w * 0.4 + bend * 0.25, r.y - hh * 0.6, x + bend, ty); ctx.quadraticCurveTo(x + w * 0.6 + bend * 0.3, r.y - hh * 0.5, x + w, r.y + 2);
      if (r.d > 0.3 && b > 0.86) { ctx.moveTo(x + bend * 0.96 + w * 0.85, ty + hh * 0.05); ctx.ellipse(x + bend * 0.96, ty + hh * 0.05, w * 0.85, hh * 0.085, bend / hh, 0, 6.2832); }   // seed head
    }
    ctx.fill();
  }
  if (r.d < 0.34 && cam.z < 3) { ctx.fillStyle = rgba(pc('skyLow'), 0.5 * (1 - r.d / 0.34)); ctx.fillRect(cam.x - half - 100, r.y - r.h * 1.6, 2 * half + 200, (ROWS[ri + 1].y - r.y) + r.h * 1.6 + 1); }   // haze
}

// ---------- house (origin: ground, centre of the front wall) ----------
function drawYard(t) {
  ctx.fillStyle = rgba(pc('dirt'), 0.9); ctx.beginPath(); ctx.ellipse(HOUSE_X + 20, 6, 330, 28, 0, 0, 6.2832); ctx.fill();
  ctx.fillStyle = rgba('#2A1C18', 0.25); ctx.beginPath(); ctx.ellipse(HOUSE_X - 70, 2, 200, 14, 0, 0, 6.2832); ctx.fill();   // cast shadow, sun is on the right
  ctx.save(); ctx.translate(HOUSE_X, -6);
  ctx.fillStyle = dim('#A8483A'); ctx.fillRect(168, -92, 92, 90); for (let i = 0; i < 6; i++) { ctx.fillStyle = dim(i % 2 ? '#B85646' : '#933C31'); ctx.fillRect(170 + i * 15, -90, 13, 88); }
  ctx.fillStyle = dim('#7E352C'); ctx.beginPath(); ctx.moveTo(162, -92); ctx.lineTo(266, -100); ctx.lineTo(266, -88); ctx.lineTo(162, -80); ctx.fill(); ctx.restore();
  ctx.strokeStyle = dim('#6E533F'); ctx.lineWidth = 4; ctx.lineCap = 'round'; ctx.beginPath();
  for (let i = 0; i < 9; i++) { const x = HOUSE_X + 290 + i * 52; ctx.moveTo(x, -8); ctx.lineTo(x + 2, -46); } ctx.moveTo(HOUSE_X + 286, -36); ctx.lineTo(HOUSE_X + 720, -34); ctx.moveTo(HOUSE_X + 286, -22); ctx.lineTo(HOUSE_X + 720, -20); ctx.stroke();
  const px = HOUSE_X - 250; ctx.strokeStyle = dim('#3F7462'); ctx.lineWidth = 7; ctx.beginPath(); ctx.moveTo(px, 0); ctx.lineTo(px, -44); ctx.stroke(); ctx.lineWidth = 4; ctx.beginPath(); ctx.moveTo(px, -44); ctx.quadraticCurveTo(px - 18, -52, px - 22, -30); ctx.moveTo(px, -36); ctx.lineTo(px + 14, -32); ctx.stroke();
}
function drawSmoke(t) {
  for (let i = 0; i < 12; i++) { const u = ((t * 0.22 + i / 12) % 1), wd = 30 + 260 * S; ctx.fillStyle = rgba(mix('#F5E6D2', '#3A3850', S), 0.5 * (1 - u)); ctx.beginPath(); ctx.arc(-77 + u * wd + 8 * Math.sin(i * 3 + t), -236 - u * 90 * (1 - 0.7 * S), 6 + 16 * u, 0, 6.2832); ctx.fill(); }
}

// ---------- cyclone ----------
const F_TOP = -1500;
function funnelState(t) { const k = clamp((t - F0) / (T_HIT - F0)), e = k * k * (3 - 2 * k); return { k, x: lerp(-1650, HOUSE_X - 20, e), base: lerp(HORIZON + 4, -4, Math.pow(e, 1.6)), sc: lerp(0.12, 1, Math.pow(e, 1.7)) }; }
function funnelAt(f, u, t) { const y = lerp(f.base, F_TOP, u), w = (26 + 300 * Math.pow(u, 2.1) + 26 * u) * f.sc; return { x: f.x + (Math.sin(u * 4.2 - t * 1.5) * 42 * (1 - u) + Math.sin(u * 9 + t * 2.3) * 12) * f.sc * (0.4 + 0.6 * (1 - u)) - 120 * u * (1 - f.k), y, w }; }
function drawFunnel(t, front) {
  const f = funnelState(t); if (f.k <= 0) return; const a = sst(0, 0.1, f.k); ctx.lineCap = 'round';
  if (!front) {
    const N = 150; for (let i = N; i >= 0; i--) { const u = i / N, p = funnelAt(f, u, t), n = 0.5 + 0.5 * Math.sin(i * 0.9 - t * 7 + 3 * Math.sin(i * 0.13)); ctx.fillStyle = rgba(mix3('#15162B', '#2A2946', '#4B4666', n * (0.4 + 0.6 * u)), a); ctx.beginPath(); ctx.ellipse(p.x, p.y, p.w, p.w * 0.15 + 5, 0, 0, 6.2832); ctx.fill(); }
    for (let i = 0; i < 16; i++) { const th = t * 3 + i * 1.9, r = (50 + 80 * h2(44, i)) * f.sc; ctx.fillStyle = rgba(i % 2 ? '#6E6258' : '#33304A', a * 0.4); ctx.beginPath(); ctx.arc(f.x + Math.cos(th) * 130 * f.sc, f.base - 8 * f.sc - Math.abs(Math.sin(th * 0.7)) * 34 * f.sc, r * 0.6, 0, 6.2832); ctx.fill(); }
  }
  for (let i = 0; i < 80; i++) {
    const u = (h2(41, i) + t * (0.05 + 0.05 * h2(42, i))) % 1, p = funnelAt(f, u, t), th = t * (5.5 - 3 * u) + i * 2.4, c = Math.cos(th); if (front && c <= 0) continue;
    ctx.strokeStyle = rgba(i % 3 ? '#8780A2' : '#D1B594', a * (front ? 0.55 * c : 0.25 + 0.2 * clamp(c))); ctx.lineWidth = (2 + 7 * u) * f.sc + 0.6; const len = 0.5 + 0.4 * h2(43, i), a0 = Math.PI * 0.5 - th % 6.2832;
    ctx.beginPath(); ctx.ellipse(p.x, p.y, p.w * 0.97, p.w * 0.15 + 3, 0, a0 - len, a0 + len); ctx.stroke();
  }
  for (let i = 0; i < 50; i++) {
    const u = (h2(45, i) * 0.8 + t * (0.08 + 0.1 * h2(46, i))) % 0.85, p = funnelAt(f, u, t), th = t * (6 - 3 * u) + i * 1.7; if ((Math.cos(th) > 0) !== front) continue;
    const sz = (3 + 7 * h2(47, i)) * f.sc + 1; ctx.save(); ctx.translate(p.x + Math.sin(th) * p.w * 1.08, p.y + Math.cos(th) * p.w * 0.14); ctx.rotate(th * 2 + i); ctx.fillStyle = rgba(i % 4 ? '#231D2C' : '#8A6A4C', a * (front ? 0.95 : 0.5)); ctx.fillRect(-sz, -sz * 0.3, sz * 2, sz * 0.6); ctx.restore();
  }
}

// ---------- story: the opening on the prairie (0..KDUR, one take) and the homecoming ----------
const KDUR = 8.6, HOUSE_X = -86, DOOR_X = HOUSE_X + 41, KX0 = -560;
const T_SLOW = 2.0, T_RUN = 3.6, T_IN = 5.33, T_SHUT = 5.55, T_HIT = 6.2, T_LIFT = 6.5, F0 = 3.0;
let BANKK = 0;
function catmull(keys, t, f) {
  let i = 0; while (i < keys.length - 2 && t > keys[i + 1].t) i++;
  const p1 = keys[i], p2 = keys[i + 1], p0 = keys[Math.max(0, i - 1)], p3 = keys[Math.min(keys.length - 1, i + 2)], u = clamp((t - p1.t) / (p2.t - p1.t));
  const m1 = (p2[f] - p0[f]) / (p2.t - p0.t || 1) * (p2.t - p1.t), m2 = (p3[f] - p1[f]) / (p3.t - p1.t || 1) * (p2.t - p1.t), u2 = u * u, u3 = u2 * u;
  return (2 * u3 - 3 * u2 + 1) * p1[f] + (u3 - 2 * u2 + u) * m1 + (-2 * u3 + 3 * u2) * p2[f] + (u3 - u2) * m2;
}
function kDorothyX(t) {
  if (t < T_SLOW) return KX0 + 62 * t;
  const x1 = KX0 + 62 * T_SLOW; if (t < T_SLOW + 0.3) { const a = t - T_SLOW; return x1 + 62 * (a - a * a / 0.6); }
  const x2 = x1 + 62 * 0.15; if (t < T_RUN) return x2;
  const a = t - T_RUN; return Math.min(DOOR_X, a < 0.4 ? x2 + 250 * a * a / 0.8 : x2 + 50 + 250 * (a - 0.4));
}
const kTotoX = t => t < 3.4 ? kDorothyX(t) + 82 : Math.min(DOOR_X, kDorothyX(Math.max(T_RUN, t + 0.3)) + 82 + 50 * sst(3.4, 3.7, t));
const KCAM = [{ t: 0, x: -470, y: -80, z: 1.3 }, { t: 2.8, x: -400, y: -88, z: 1.85 }, { t: 5.4, x: -150, y: -105, z: 1.3 }, { t: 6.6, x: -100, y: -170, z: 1.0 }, { t: 8.6, x: -90, y: -780, z: 0.95 }];

// sky, then the rows of grass back to front, with each thing drawn when the rows reach its depth
function drawPrairie(t, cam, items) {
  const z = cam.z, GY = H * 0.66, yh = GY + (HORIZON - cam.y) * z;
  ctx.setTransform(1, 0, 0, 1, 0, 0); ctx.globalAlpha = 1;
  drawSky(t, cam, yh); drawClouds(t, cam, yh); drawBirds(t, cam, yh); drawStormBank(t, cam, yh);
  ctx.setTransform(z, 0, 0, z, W / 2 - cam.x * z, GY - cam.y * z);
  items.sort((a, b) => a.y - b.y); let i = 0;
  for (let ri = 0; ri < ROWS.length; ri++) { while (i < items.length && ROWS[ri].y > items[i].y) { items[i].fn(); i++; } drawRow(ri, t, cam); }
  ctx.setTransform(1, 0, 0, 1, 0, 0);
  if (S < 1) { ctx.globalCompositeOperation = 'soft-light'; const g = ctx.createRadialGradient(W * 0.74, yh, 0, W * 0.74, yh, 1300); g.addColorStop(0, rgba('#FFE7A8', 0.8 * (1 - S))); g.addColorStop(1, 'rgba(255,231,168,0)'); ctx.fillStyle = g; ctx.fillRect(0, 0, W, H); ctx.globalCompositeOperation = 'source-over'; }
  if (S > 0) { ctx.fillStyle = rgba('#141632', 0.2 * S); ctx.fillRect(0, 0, W, H); }
}
function houseItem(t, hx, hy, rot, sc, lamp, door, smoke) {
  ctx.save(); ctx.translate(hx, hy); ctx.rotate(rot); ctx.scale(sc, sc); if (smoke) drawSmoke(t); drawHouse(t, lamp, door);
  if (lamp > 0 && S > 0.2) { ctx.globalCompositeOperation = 'lighter'; const g = ctx.createRadialGradient(-123, -76, 0, -123, -76, 90); g.addColorStop(0, rgba('#FFB648', 0.5 * lamp * S)); g.addColorStop(1, 'rgba(255,182,72,0)'); ctx.fillStyle = g; ctx.fillRect(-220, -170, 200, 190); ctx.globalCompositeOperation = 'source-over'; }
  ctx.restore();
}
function drawKansas(t) {
  S = sst(1.6, 5.2, t); BANKK = sst(1.4, 5.8, t);
  const cam = { x: catmull(KCAM, t, 'x'), y: catmull(KCAM, t, 'y'), z: catmull(KCAM, t, 'z') }, z = cam.z;
  const rattle = sst(T_HIT - 0.6, T_LIFT, t) * (1 - sst(T_LIFT + 0.4, T_LIFT + 1.4, t));
  cam.x += Math.sin(t * 0.9) * 3 / z + Math.sin(t * 31) * 3 * rattle; cam.y += Math.sin(t * 0.7 + 1) * 2 / z + Math.sin(t * 37 + 2) * 2.4 * rattle;
  const lk = clamp((t - T_LIFT) / 2.1), lift = easeIn(lk) * 950, f = funnelState(t);
  const hx = lerp(HOUSE_X, f.x + Math.sin(t * 2.1) * 60 * sst(0, 0.5, lk), sst(0, 0.35, lk)) + Math.sin(t * 41) * 2.4 * rattle, hy = -6 - lift + Math.sin(t * 37) * 1.6 * rattle;
  const hrot = Math.sin(t * 1.6) * 0.18 * sst(0, 0.4, lk) + 0.12 * lk, hsc = 1 - 0.25 * easeIn(lk), lamp = sst(2.6, 5, t), door = 1 - sst(T_SHUT - 0.25, T_SHUT, t);
  const dX = kDorothyX(t), tX = kTotoX(t), wind = windAmp();
  drawPrairie(t, cam, [
    { y: f.base, fn: () => { drawFunnel(t, false); if (lk <= 0) drawFunnel(t, true); } },
    { y: -4, fn: () => { drawYard(t); houseItem(t, hx, hy, hrot, hsc, lamp, door, lk <= 0); if (lk > 0) drawFunnel(t, true); } },
    { y: 14, fn: () => { const inK = sst(T_IN - 0.12, T_IN + 0.14, t); if (inK >= 1) return;
        const run = sst(T_RUN, T_RUN + 0.5, t), dist = t < T_RUN ? dX - KX0 : dX - kDorothyX(T_RUN), look = (t > 2.45 && t < T_RUN - 0.12) ? -1 : 1;
        ctx.save(); ctx.translate(dX, 14 - 16 * inK); ctx.scale(1 - 0.12 * inK, 1 - 0.12 * inK); ctx.globalAlpha = 1 - inK;
        ctx.fillStyle = rgba('#3A2A1E', 0.22 * (1 - 0.6 * S)); ctx.beginPath(); ctx.ellipse(-8, 2, 34, 6, 0, 0, TAU); ctx.fill();
        drawDorothy({ phase: t < T_RUN ? dist / 21 : dist / 30 + 1, run, wind, t, alarm: sst(2.3, 2.8, t), move: t < T_RUN ? 1 - sst(T_SLOW + 0.05, T_SLOW + 0.35, t) : sst(T_RUN, T_RUN + 0.25, t), look }); ctx.restore(); } },
    { y: 24, fn: () => { if (tX >= DOOR_X - 1) return; const stand = t > T_SLOW + 0.3 && t < 3.4, face = (t > 2.4 && t < 3.35) ? -1 : 1, bt = (t - 2.55) / 0.4, bark = stand && bt > 0 && bt < 2 ? Math.max(0, Math.sin(bt * TAU)) : 0;
        ctx.save(); ctx.translate(tX, 24); ctx.scale(face * 1.15, 1.15); ctx.fillStyle = rgba('#3A2A1E', 0.22 * (1 - 0.6 * S)); ctx.beginPath(); ctx.ellipse(-6, 1, 32, 5, 0, 0, TAU); ctx.fill();
        drawToto({ phase: stand ? 0 : tX / (t > 3.4 ? 17 : 9), wind: wind * face, t, bark, move: stand ? 0 : 1 }); ctx.restore(); } },
  ]);
  S = 0;
}
// home again: the same prairie in quiet evening light, Aunt Em by the house
function drawHome(u, t) {
  S = 0; BANKK = 0; const k = sst(0, 5, u), cam = { x: lerp(-380, -250, k) + Math.sin(t * 0.9) * 2, y: -90, z: lerp(1.4, 1.72, k) };
  const ex = HOUSE_X - 62, stopX = ex - 44, dx = Math.min(stopX, -900 + 250 * Math.max(0, u - 0.3)), hug = sst(2.55, 2.95, u), open = sst(1.3, 2.3, u) * (1 - 0.3 * hug), runK = dx < stopX - 1 ? 1 : 0;
  drawPrairie(t, cam, [
    { y: -4, fn: () => { drawYard(t); houseItem(t, HOUSE_X, -6, 0, 1, 0.4, 1, true); } },
    { y: 6, fn: () => { ctx.fillStyle = 'rgba(58,42,30,0.22)'; ctx.beginPath(); ctx.ellipse(ex, 8, 34, 6, 0, 0, TAU); ctx.fill(); ctx.save(); ctx.translate(ex, 6); ctx.scale(-1, 1); drawEm({ t, open }); ctx.restore(); } },
    { y: 14, fn: () => { if (u < 0.3) return; ctx.fillStyle = 'rgba(58,42,30,0.22)'; ctx.beginPath(); ctx.ellipse(dx - 6, 12, 32, 6, 0, 0, TAU); ctx.fill(); ctx.save(); ctx.translate(dx, 10);
        drawDorothy({ t, outfit: 'oz', noShoes: true, phase: (dx + 900) / 30, run: runK, move: runK, joy: 1, reach: hug, wind: 0.15 }); ctx.restore(); } },
    { y: 24, fn: () => { if (u < 0.5) return; const tx = hug < 1 ? dx - 86 : stopX - 86 + 40 * Math.sin((u - 2.95) * 2.4); ctx.save(); ctx.translate(tx, 24); ctx.scale((hug < 1 || Math.cos((u - 2.95) * 2.4) > 0 ? 1 : -1) * 1.15, 1.15); drawToto({ t, phase: u * 14, move: 1, happy: 1 }); ctx.restore(); } },
  ]);
}
function initKansas() {
  for (let i = 0; i < 4; i++) CLOUDS.push(painted(900, 380, () => cloud(450, 300, 900, 380, 200 + i * 17, ['#A98AAE', '#F2B4A2', '#FFF3D6'], 420)));
  for (let L = 0; L < 3; L++) { const c = paintBank(L), keep = ctx; ctx = c.getContext('2d'); ctx.globalCompositeOperation = 'source-atop';
    hatch(0, 0, 4400, 820, 85 + L, 5200, (k, v) => rgba(mix3('#151528', ['#34315A', '#2B294C', '#22213E'][L], ['#5E5684', '#4E4874', '#403B62'][L], k), 0.42), { len: 46, wid: 0.3, ang: -0.3, jit: 1.2 });
    hatch(0, 640, 4400, 180, 88 + L, 260, k => rgba('#C8744A', 0.05 + 0.08 * k), { len: 50, wid: 0.22, ang: 0, jit: 0.5 }); ctx = keep; BANK.push(c); }
}
