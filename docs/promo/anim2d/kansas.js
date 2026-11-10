// Kansas: the prairie, the storm, the cyclone. One world, six camera set-ups.
'use strict';
const FGC = mk(W, H), FGX = FGC.getContext('2d');
// ---------- story timeline (seconds) ----------
const HOUSE_X = -60, DOOR_X = HOUSE_X + 41, X0 = -900;
const KDUR = 15, DUR = KDUR, T_SLOW = 6.0, T_RUN = 8.2, T_IN = 10.4, T_SHUT = 10.6, T_HIT = 11.3, T_LIFT = 11.7, T_EYE = 13.4;
const CUTS = [0, 3.4, 6.6, 8.4, 11.2, T_EYE, DUR];
const stormAt = t => 0.45 * sst(4.8, 6.6, t) + 0.35 * sst(6.6, 8.4, t) + 0.2 * sst(8.4, 9.6, t);
function dorothyX(t) {
  if (t < T_SLOW) return X0 + 62 * t;
  const x1 = X0 + 62 * T_SLOW;
  if (t < T_SLOW + 0.3) { const a = t - T_SLOW; return x1 + 62 * (a - a * a / 0.6); }
  const x2 = x1 + 62 * 0.15;
  if (t < T_RUN) return x2;
  const a = t - T_RUN;
  return Math.min(DOOR_X, a < 0.4 ? x2 + 250 * a * a / 0.8 : x2 + 50 + 250 * (a - 0.4));
}
const totoX = t => t < 8.0 ? dorothyX(t) + 82 : Math.min(DOOR_X, dorothyX(Math.max(T_RUN, t + 0.3)) + 82 + 50 * sst(8.0, 8.3, t));
function camAt(t) {
  const sh = CUTS.findIndex((c, i) => t >= c && t < CUTS[i + 1]), k = (t - CUTS[sh]) / (CUTS[sh + 1] - CUTS[sh]), dX = dorothyX(t);
  if (sh === 0) return { sh, x: lerp(-540, -480, k), y: lerp(-215, -200, k), z: lerp(0.62, 0.69, k) };
  if (sh === 1) return { sh, x: dX + lerp(150, 110, k), y: -66, z: lerp(2.15, 2.4, k) };
  if (sh === 2) return { sh, x: dX + lerp(26, 12, k), y: -74, z: lerp(4.2, 4.7, k) };
  if (sh === 3) return { sh, x: lerp(-380, -250, k), y: -175, z: lerp(0.8, 0.9, k) };
  return { sh: 4, x: lerp(-120, -70, k), y: lerp(-170, -620, k * k), z: lerp(1.0, 0.86, k) };
}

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
  const a = 1 - sst(4.5, 5.5, t); if (a <= 0) return; ctx.strokeStyle = rgba('#4B3A4A', 0.8 * a); ctx.lineWidth = 2.2; ctx.lineCap = 'round'; ctx.beginPath();
  for (let i = 0; i < 16; i++) { const x = 760 + t * 46 + 260 * h2(55, i) + 30 * Math.sin(t + i) - cam.x * 0.06, y = yh - 330 - 150 * h2(56, i) + 12 * Math.sin(t * 1.3 + i * 2), f = Math.sin(t * 9 + i * 1.7) * 5, s = 5 + 4 * h2(57, i); ctx.moveTo(x - s, y - f); ctx.quadraticCurveTo(x - s * 0.4, y - 2, x, y); ctx.quadraticCurveTo(x + s * 0.4, y - 2, x + s, y - f); }
  ctx.stroke();
}
function drawStormBank(t, cam, yh) {
  const k = sst(4.4, 9.4, t); if (k <= 0) return; const lead = lerp(-500, W + 1500, k);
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
function funnelState(t) { const k = clamp((t - 7.4) / (T_HIT - 7.4)), e = k * k * (3 - 2 * k); return { k, x: lerp(-1650, HOUSE_X - 20, e), base: lerp(HORIZON + 4, -4, Math.pow(e, 1.6)), sc: lerp(0.12, 1, Math.pow(e, 1.7)) }; }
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

// ---------- shot 6: inside the cyclone, looking up ----------
function drawEye(t) {
  const k = (t - T_EYE) / (DUR - T_EYE), cx = W * 0.5 + 40 * Math.sin(t * 0.8), cy = H * 0.46 + 24 * Math.cos(t * 0.7);
  ctx.fillStyle = '#0F1124'; ctx.fillRect(0, 0, W, H); ctx.lineCap = 'round';
  for (let r = 0; r < 26; r++) {
    const u = r / 25, R = lerp(1500, 150, Math.pow(u, 0.75)) * (1 + 0.06 * k), col = mix3('#101226', '#3C3A5E', '#C9C2D6', Math.pow(u, 1.5));
    ctx.fillStyle = col; ctx.beginPath(); ctx.arc(cx + 30 * Math.sin(r * 0.7 + t), cy + 20 * Math.cos(r * 0.9 + t * 1.2), R, 0, 6.2832); ctx.fill();
    for (let j = 0; j < 12; j++) { const th = t * (0.5 + 2.6 * u) + j * 0.52 + h2(71, r * 20 + j) * 2, len = 0.16 + 0.3 * h2(72, r * 20 + j); ctx.strokeStyle = rgba(j % 2 ? mix(col, '#FFFFFF', 0.3) : mix(col, '#05060F', 0.4), 0.55); ctx.lineWidth = lerp(34, 5, u) * (0.5 + h2(73, r * 20 + j)); ctx.beginPath(); ctx.arc(cx, cy, R * (0.94 + 0.05 * h2(74, r * 20 + j)), th, th + len); ctx.stroke(); }
  }
  // the open sky at the top, with a thin ring of colour round it
  const bands = ['#E86A6A', '#F2A65A', '#F6DD72', '#7FC98A', '#6CA8E0', '#9A86D8'];
  bands.forEach((c, i) => { ctx.strokeStyle = rgba(c, 0.5 * sst(0.1, 0.7, k)); ctx.lineWidth = 6; ctx.beginPath(); ctx.arc(cx, cy, 178 - i * 6, 0, 6.2832); ctx.stroke(); });
  const g = ctx.createRadialGradient(cx, cy, 0, cx, cy, 150); g.addColorStop(0, '#FFFDF0'); g.addColorStop(0.7, '#FFF1C2'); g.addColorStop(1, '#F7DFA8'); ctx.fillStyle = g; ctx.beginPath(); ctx.arc(cx, cy, 146, 0, 6.2832); ctx.fill();
  // the house, small, turning slowly as it rises toward the light
  const hr = lerp(430, 150, sst(0, 1, k)), th = 0.6 + t * 0.9, sc = lerp(0.62, 0.26, sst(0, 1, k));
  ctx.save(); ctx.translate(cx + Math.cos(th) * hr, cy + Math.sin(th) * hr * 0.8 + 60 * sc); ctx.rotate(0.25 * Math.sin(t * 1.1) + 0.2); ctx.scale(sc, sc); const s0 = S; S = 0.75; drawHouse(t, 1, 0); S = s0; ctx.restore();
  for (let i = 0; i < 40; i++) { const u = h2(75, i), R = lerp(1100, 220, u), a = t * (0.8 + 2.4 * u) + i * 1.3, sz = lerp(16, 4, u); ctx.save(); ctx.translate(cx + Math.cos(a) * R, cy + Math.sin(a) * R); ctx.rotate(a * 3); ctx.fillStyle = rgba(i % 3 ? '#0E0E1C' : '#5C4634', 0.9); ctx.fillRect(-sz, -sz * 0.3, sz * 2, sz * 0.6); ctx.restore(); }
  const wv = sst(0.72, 1, k); if (wv > 0) { ctx.fillStyle = rgba('#FFF6DC', wv); ctx.fillRect(0, 0, W, H); }
}

// ---------- frame ----------
function drawWorld(t) {
  const cam = camAt(t), z = cam.z, GY = H * 0.66, sh = cam.sh;
  const rattle = sst(T_HIT - 0.6, T_LIFT, t) * (1 - sst(T_LIFT + 0.4, T_LIFT + 1.4, t));
  cam.x += Math.sin(t * 0.9) * 3 / z + Math.sin(t * 31) * 3 * rattle; cam.y += Math.sin(t * 0.7 + 1) * 2 / z + Math.sin(t * 37 + 2) * 2.4 * rattle;
  const yh = GY + (HORIZON - cam.y) * z;
  ctx.setTransform(1, 0, 0, 1, 0, 0); ctx.globalAlpha = 1;
  drawSky(t, cam, yh); drawClouds(t, cam, yh); drawBirds(t, cam, yh); drawStormBank(t, cam, yh);
  ctx.setTransform(z, 0, 0, z, W / 2 - cam.x * z, GY - cam.y * z);
  const lk = clamp((t - T_LIFT) / 1.9), lift = easeIn(lk) * 900, f = funnelState(t);
  const hx = lerp(HOUSE_X, f.x + Math.sin(t * 2.1) * 60 * sst(0, 0.5, lk), sst(0, 0.35, lk)) + Math.sin(t * 41) * 2.4 * rattle;
  const hy = -6 - lift + Math.sin(t * 37) * 1.6 * rattle, hrot = Math.sin(t * 1.6) * 0.18 * sst(0, 0.4, lk) + 0.12 * lk, hsc = 1 - 0.25 * easeIn(lk);
  const lamp = sst(5.6, 8.6, t), doorOpen = 1 - sst(T_SHUT - 0.25, T_SHUT, t);
  const dX = dorothyX(t), tX = totoX(t), wind = windAmp(), dY = 14, tY = 24;
  let fDone = false, hDone = false, dDone = false, tDone = false, fgOn = false, back = null;
  for (let ri = 0; ri < ROWS.length; ri++) {
    const ry = ROWS[ri].y;
    if (!fDone && ry > f.base) { drawFunnel(t, false); if (lk <= 0) drawFunnel(t, true); fDone = true; }
    if (!hDone && ry > -4) {
      drawYard(t);
      ctx.save(); ctx.translate(hx, hy); ctx.rotate(hrot); ctx.scale(hsc, hsc); if (lk <= 0) drawSmoke(t); drawHouse(t, lamp, doorOpen);
      if (lamp > 0) { ctx.globalCompositeOperation = 'lighter'; const g = ctx.createRadialGradient(-123, -76, 0, -123, -76, 90); g.addColorStop(0, rgba('#FFB648', 0.5 * lamp)); g.addColorStop(1, 'rgba(255,182,72,0)'); ctx.fillStyle = g; ctx.fillRect(-220, -170, 200, 190); ctx.globalCompositeOperation = 'source-over'; }
      ctx.restore(); if (lk > 0) drawFunnel(t, true); hDone = true;
    }
    if (!dDone && ry > dY) {
      const inK = sst(T_IN - 0.12, T_IN + 0.14, t);
      if (inK < 1) {
        const run = sst(T_RUN, T_RUN + 0.5, t), dist = t < T_RUN ? dX - X0 : dX - dorothyX(T_RUN), look = (t > 6.45 && t < T_RUN - 0.12) ? -1 : 1;
        ctx.save(); ctx.translate(dX, dY - 16 * inK); ctx.scale(1 - 0.12 * inK, 1 - 0.12 * inK); ctx.globalAlpha = 1 - inK;
        ctx.fillStyle = rgba('#3A2A1E', 0.22 * (1 - 0.6 * S)); ctx.beginPath(); ctx.ellipse(-8, 2, 34, 6, 0, 0, 6.2832); ctx.fill();
        drawDorothy({ phase: t < T_RUN ? dist / 21 : dist / 30 + 1, run, wind, t, alarm: sst(6.3, 6.8, t), move: t < T_RUN ? 1 - sst(T_SLOW + 0.05, T_SLOW + 0.35, t) : sst(T_RUN, T_RUN + 0.25, t), look });
        ctx.restore();
      }
      dDone = true;
    }
    if (!tDone && ry > tY) {
      if (tX < DOOR_X - 1) {
        const stand = t > T_SLOW + 0.3 && t < 8.0, face = (t > 6.4 && t < 7.95) ? -1 : 1, bt = (t - 6.7) / 0.42, bark = stand && bt > 0 && bt < 3 ? Math.max(0, Math.sin(bt * Math.PI * 2)) : 0;
        ctx.save(); ctx.translate(tX, tY); ctx.scale(face * 1.2, 1.2);
        ctx.fillStyle = rgba('#3A2A1E', 0.22 * (1 - 0.6 * S)); ctx.beginPath(); ctx.ellipse(-6, 1, 32, 5, 0, 0, 6.2832); ctx.fill();
        drawToto({ phase: stand ? 0 : tX / (t > 8.0 ? 17 : 9), wind: wind * face, t, bark, move: stand ? 0 : 1 }); ctx.restore();
      }
      tDone = true;
    }
    if (ROWS[ri].d > 1.04 && cam.z > 1.5 && !fgOn) { fgOn = true; back = ctx; ctx = FGX; ctx.setTransform(1, 0, 0, 1, 0, 0); ctx.clearRect(0, 0, W, H); ctx.setTransform(z, 0, 0, z, W / 2 - cam.x * z, GY - cam.y * z); }
    drawRow(ri, t, cam);
  }
  if (fgOn) { ctx = back; ctx.setTransform(1, 0, 0, 1, 0, 0); ctx.filter = 'blur(5px)'; ctx.drawImage(FGC, 0, 0); ctx.filter = 'none'; }
  ctx.setTransform(1, 0, 0, 1, 0, 0);
  // low sun rakes across the grass; the storm puts it out
  if (S < 1) { ctx.globalCompositeOperation = 'soft-light'; const g = ctx.createRadialGradient(W * 0.74, yh, 0, W * 0.74, yh, 1300); g.addColorStop(0, rgba('#FFE7A8', 0.8 * (1 - S))); g.addColorStop(1, 'rgba(255,231,168,0)'); ctx.fillStyle = g; ctx.fillRect(0, 0, W, H); ctx.globalCompositeOperation = 'source-over'; }
  ctx.fillStyle = rgba('#141632', 0.2 * S); ctx.fillRect(0, 0, W, H);
}

function drawKansas(t) { S = stormAt(t); ctx.setTransform(1, 0, 0, 1, 0, 0); ctx.globalAlpha = 1; if (t >= T_EYE) drawEye(t); else drawWorld(t); ctx.setTransform(1, 0, 0, 1, 0, 0); S = 0; }
function initKansas() {
  for (let i = 0; i < 4; i++) CLOUDS.push(painted(900, 380, () => cloud(450, 300, 900, 380, 200 + i * 17, ['#A98AAE', '#F2B4A2', '#FFF3D6'], 420)));
  for (let L = 0; L < 3; L++) { const c = paintBank(L), keep = ctx; ctx = c.getContext('2d'); ctx.globalCompositeOperation = 'source-atop';
    hatch(0, 0, 4400, 820, 85 + L, 5200, (k, v) => rgba(mix3('#151528', ['#34315A', '#2B294C', '#22213E'][L], ['#5E5684', '#4E4874', '#403B62'][L], k), 0.42), { len: 46, wid: 0.3, ang: -0.3, jit: 1.2 });
    hatch(0, 640, 4400, 180, 88 + L, 260, k => rgba('#C8744A', 0.05 + 0.08 * k), { len: 50, wid: 0.22, ang: 0, jit: 0.5 }); ctx = keep; BANK.push(c); }
}
