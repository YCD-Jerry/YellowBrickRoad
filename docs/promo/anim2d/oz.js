// Oz: the landing, the door, the silver shoes, the yellow brick road, the Scarecrow.
// Backgrounds are painted once with the kit into layers, then moved with parallax; only the living things are drawn per frame.
'use strict';
const OZ0 = 15, OZ = { A: 15, B: 18.6, C: 22, D: 24.6, E: 29.6, F: 32.8, G: 36, END: 41 };
const GREEN = ['#2F6B3A', '#4C9A45', '#7DC257', '#B7E070', '#E6F59A'], GREENDK = ['#173A2B', '#24553A', '#35754A', '#4C9A55'], MINT = ['#8FC4A8', '#A9D8B8', '#C8EACB', '#E4F6DA'];
const NX0 = 1400, NW = 3800, NH = 520, RY = 260, MX0 = 1100, MW = 3400, MH = 620, FX0 = 1300, FW = 3400, FH = 420;
const HOUSE_OZ = -250, SCX = 820, CORN0 = 540, CORNW = 1100;
const L = {};

function munchkinHouse(x, y, s, seed) {
  ctx.save(); ctx.translate(x, y); ctx.scale(s, s);
  ctx.fillStyle = '#9A9488'; ctx.beginPath(); ctx.ellipse(0, 0, 66, 10, 0, 0, TAU); ctx.fill(); for (let i = 0; i < 9; i++) { ctx.fillStyle = i % 2 ? '#B9B3A6' : '#A7A195'; ctx.fillRect(-62 + i * 14, -8, 12, 9); }
  const g = ctx.createLinearGradient(-58, 0, 58, 0); g.addColorStop(0, '#CFC4AE'); g.addColorStop(0.55, '#FBF4E2'); g.addColorStop(1, '#E9DEC6'); ctx.fillStyle = g; ctx.beginPath(); ctx.moveTo(-56, -6); ctx.quadraticCurveTo(-60, -40, -54, -74); ctx.lineTo(54, -74); ctx.quadraticCurveTo(60, -40, 56, -6); ctx.closePath(); ctx.fill();
  // blue shingled dome
  ctx.fillStyle = '#2F5FC4'; ctx.beginPath(); ctx.moveTo(-66, -72); ctx.quadraticCurveTo(-60, -150, 0, -156); ctx.quadraticCurveTo(60, -150, 66, -72); ctx.closePath(); ctx.fill();
  for (let r = 0; r < 6; r++) for (let j = 0; j < 9 - r; j++) { const yy = -78 - r * 13, half = 62 * Math.sqrt(1 - Math.pow((r * 13) / 84, 2)), xx = -half + (j + 0.5 + (r % 2) * 0.3) * (2 * half / (9 - r)); ctx.fillStyle = ramp(['#254FA8', '#3A6FD8', '#6A9BF0'], h2(seed + r, j) * 0.7 + (xx + 60) / 400); ctx.beginPath(); ctx.ellipse(xx, yy, half / (9 - r) + 1, 8, 0, 0, Math.PI); ctx.fill(); }
  ctx.fillStyle = '#5B3A2A'; ctx.fillRect(-66, -76, 132, 6); ctx.fillStyle = '#F2C94C'; ctx.beginPath(); ctx.arc(0, -160, 5, 0, TAU); ctx.fill();
  ctx.fillStyle = '#C9C2B4'; ctx.beginPath(); ctx.moveTo(-17, -6); ctx.lineTo(-17, -40); ctx.quadraticCurveTo(0, -60, 17, -40); ctx.lineTo(17, -6); ctx.fill();
  ctx.fillStyle = '#2F63C8'; ctx.beginPath(); ctx.moveTo(-12, -6); ctx.lineTo(-12, -38); ctx.quadraticCurveTo(0, -53, 12, -38); ctx.lineTo(12, -6); ctx.fill(); ctx.strokeStyle = '#1F479A'; ctx.lineWidth = 1.2; ctx.beginPath(); ctx.moveTo(0, -48); ctx.lineTo(0, -6); ctx.moveTo(-6, -44); ctx.lineTo(-6, -6); ctx.moveTo(6, -44); ctx.lineTo(6, -6); ctx.stroke(); ctx.fillStyle = '#F2C94C'; ctx.beginPath(); ctx.arc(7, -24, 2, 0, TAU); ctx.fill();
  for (const wx of [-36, 36]) { ctx.fillStyle = '#2F63C8'; ctx.beginPath(); ctx.arc(wx, -42, 12, 0, TAU); ctx.fill(); ctx.fillStyle = '#F6D768'; ctx.beginPath(); ctx.arc(wx, -42, 8, 0, TAU); ctx.fill(); ctx.strokeStyle = '#8A5A2E'; ctx.lineWidth = 1.6; ctx.beginPath(); ctx.moveTo(wx - 8, -42); ctx.lineTo(wx + 8, -42); ctx.moveTo(wx, -50); ctx.lineTo(wx, -34); ctx.stroke(); }
  foliage(-30, -14, 14, 10, seed + 20, GREEN, 40, { len: 5 }); foliage(30, -14, 14, 10, seed + 21, GREEN, 40, { len: 5 }); for (let i = 0; i < 14; i++) { ctx.fillStyle = i % 3 ? '#E0403A' : '#F26A5A'; ctx.beginPath(); ctx.arc((i % 2 ? -30 : 30) + (h2(seed + 22, i) - 0.5) * 24, -16 + (h2(seed + 23, i) - 0.5) * 16, 2.6, 0, TAU); ctx.fill(); }
  ctx.restore();
}
function cornStalk(x, y, h, seed, dark) {
  const pal = dark ? ['#1F5A2E', '#2F7A3A', '#4C9A45'] : ['#2F7A3A', '#4FA646', '#8FD060'];
  ctx.strokeStyle = pal[1]; ctx.lineWidth = h * 0.024; ctx.lineCap = 'round'; ctx.beginPath(); ctx.moveTo(x, y); ctx.quadraticCurveTo(x + 4, y - h * 0.5, x + (h2(seed, 0) - 0.5) * 12, y - h); ctx.stroke();
  for (let i = 0; i < 7; i++) { const s = i % 2 ? 1 : -1, yy = y - h * (0.16 + i * 0.115), len = h * (0.34 - i * 0.02) * (0.8 + 0.4 * h2(seed, i + 1)), drop = h * 0.1 * (0.5 + h2(seed + 1, i)); ctx.fillStyle = ramp(pal, h2(seed + 2, i)); ctx.beginPath(); ctx.moveTo(x, yy); ctx.quadraticCurveTo(x + s * len * 0.5, yy - h * 0.1, x + s * len, yy + drop); ctx.quadraticCurveTo(x + s * len * 0.45, yy - h * 0.035, x, yy + h * 0.03); ctx.fill(); }
  for (let i = 0; i < 7; i++) { ctx.strokeStyle = ramp(['#C9941A', '#E9B824', '#F7DC78'], h2(seed + 3, i)); ctx.lineWidth = 2; const a = -1.57 + (i - 3) * 0.26; ctx.beginPath(); ctx.moveTo(x, y - h); ctx.lineTo(x + Math.cos(a) * h * 0.12, y - h + Math.sin(a) * h * 0.12); ctx.stroke(); }
  if (h2(seed + 4, 0) > 0.3) { const s = h2(seed + 5, 0) > 0.5 ? 1 : -1, ey = y - h * 0.5; ctx.fillStyle = '#F2C94C'; ctx.beginPath(); ctx.ellipse(x + s * 7, ey, 5.5, 15, s * 0.3, 0, TAU); ctx.fill(); ctx.fillStyle = pal[2]; ctx.beginPath(); ctx.ellipse(x + s * 5, ey + 5, 5, 12, s * 0.3, 0, TAU); ctx.fill(); }
}
function initOz() {
  L.sky = painted(2600, H, g => {
    const gr = g.createLinearGradient(0, 0, 0, 760); gr.addColorStop(0, '#3F7FD0'); gr.addColorStop(0.45, '#8FC6EE'); gr.addColorStop(0.8, '#D8EDD8'); gr.addColorStop(1, '#FFEFC0'); g.fillStyle = gr; g.fillRect(0, 0, 2600, H);
    const sg = g.createRadialGradient(1900, 620, 0, 1900, 620, 800); sg.addColorStop(0, 'rgba(255,246,208,0.9)'); sg.addColorStop(1, 'rgba(255,246,208,0)'); g.fillStyle = sg; g.fillRect(0, 0, 2600, H);
    ['#E86A6A', '#F2A65A', '#F6DD72', '#7FC98A', '#6CA8E0', '#9A86D8'].forEach((c, i) => { g.strokeStyle = rgba(c, 0.3); g.lineWidth = 15; g.beginPath(); g.arc(1050, 1100, 900 - i * 15, Math.PI, TAU); g.stroke(); });
    for (let i = 0; i < 9; i++) cloud(150 + i * 300 + 120 * h2(401, i), 150 + 330 * h2(402, i), 420 + 520 * h2(403, i), 180 + 180 * h2(404, i), 410 + i * 9, ['#B9A9CE', '#F3C7BE', '#FFFFFF'], 300);
    for (let i = 0; i < 14; i++) { g.fillStyle = rgba(i % 2 ? '#F6B9B0' : '#FFFFFF', 0.45); g.beginPath(); g.ellipse(h2(405, i) * 2600, 430 + 230 * h2(406, i), 160 + 300 * h2(407, i), 4 + 7 * h2(408, i), 0, 0, TAU); g.fill(); }
  });
  L.far = painted(FW, FH, g => {
    for (let r = 0; r < 2; r++) { const base = 210 + r * 90; g.fillStyle = MINT[2 - r]; g.beginPath(); g.moveTo(0, FH); for (let x = 0; x <= FW; x += 20) g.lineTo(x, base + 50 * Math.sin(x * 0.0026 + r * 2) + 26 * Math.sin(x * 0.007 + r)); g.lineTo(FW, FH); g.fill();
      for (let i = 0; i < 130; i++) { const x = h2(420 + r, i) * FW, y = base + 50 * Math.sin(x * 0.0026 + r * 2) + 26 * Math.sin(x * 0.007 + r) + 10 + 110 * h2(421 + r, i); if (i % 3 === 0) foliage(x, y - 16, 18 + 16 * h2(422, i), 14 + 10 * h2(423, i), 430 + i + r * 200, r ? ['#6FAE8A', '#8FC8A0', '#B5E0B4'] : MINT, 26, { len: 6 }); else { g.fillStyle = rgba(r ? '#DDF2C4' : '#F0FAE4', 0.5); g.beginPath(); g.ellipse(x, y, 30 + 50 * h2(424, i), 3, 0, 0, TAU); g.fill(); } }
      for (let i = 0; i < 7; i++) { const x = 200 + i * 380 + 150 * h2(425 + r, i), y = base + 50 * Math.sin(x * 0.0026 + r * 2) + 26 * Math.sin(x * 0.007 + r) + 26; g.fillStyle = '#F4EFE0'; g.fillRect(x - 9, y - 12, 18, 12); g.fillStyle = r ? '#4E7ED0' : '#86A8DC'; g.beginPath(); g.arc(x, y - 12, 11, Math.PI, TAU); g.fill(); } }
    const hz = g.createLinearGradient(0, 150, 0, FH); hz.addColorStop(0, 'rgba(255,244,214,0.55)'); hz.addColorStop(1, 'rgba(255,244,214,0.1)'); g.globalCompositeOperation = 'source-atop'; g.fillStyle = hz; g.fillRect(0, 0, FW, FH);
  });
  const hillY = x => 300 + 70 * Math.sin(x * 0.0021 + 1) + 34 * Math.sin(x * 0.0052 + 2);
  L.mid = painted(MW, MH, g => {
    g.fillStyle = '#6DB85A'; g.beginPath(); g.moveTo(0, MH); for (let x = 0; x <= MW; x += 16) g.lineTo(x, hillY(x)); g.lineTo(MW, MH); g.fill();
    hatch(0, 250, MW, MH - 250, 440, 5200, (k, v, x, y) => y < hillY(x) + 6 ? 'rgba(0,0,0,0)' : ramp(GREEN, 0.25 + 0.6 * k - 0.15 * v), { len: 22, wid: 0.2, ang: -0.2 });
    for (let i = 0; i < 520; i++) { const x = h2(441, i) * MW, y = hillY(x) + 16 + 280 * h2(442, i); if (i % 4 === 0) star(x, y, 3 + 2 * h2(443, i), i % 8 ? '#FFFFFF' : '#F6A6C0'); else tuft(x, y, 10 + 12 * h2(444, i), 450 + i, GREEN.slice(1), 5); }
    const things = []; for (let i = 0; i < 15; i++) things.push({ x: 120 + i * 225 + 110 * h2(445, i), k: i % 5 === 2 ? 'h' : 't', i });
    things.sort((a, b) => hillY(a.x) - hillY(b.x));
    for (const o of things) { const y = hillY(o.x) + 30 + 60 * h2(446, o.i); if (o.k === 'h') { munchkinHouse(o.x, y + 30, 1.25, 460 + o.i); for (let j = 0; j < 9; j++) { g.fillStyle = '#3F6FD0'; g.fillRect(o.x + 110 + j * 17, y, 5, 30); } g.fillStyle = '#3F6FD0'; g.fillRect(o.x + 106, y + 6, 150, 4); g.fillRect(o.x + 106, y + 18, 150, 4); } else tree(o.x, y + 40, 230 + 150 * h2(447, o.i), 470 + o.i * 31, o.i % 3 ? GREEN : ['#2F6B3A', '#5AA648', '#9BD45C', '#DDF08A'], { fruit: o.i % 2 ? '#E0403A' : null, n: 200 }); }
  });
  const fence = (g, x0, x1, y) => { g.fillStyle = '#2E57B0'; g.fillRect(x0, y - 24, x1 - x0, 5); g.fillRect(x0, y - 10, x1 - x0, 5); for (let x = x0; x < x1; x += 22) { g.fillStyle = h2(480, x) > 0.5 ? '#3F6FD0' : '#4E80E0'; g.beginPath(); g.moveTo(x, y); g.lineTo(x, y - 30); g.lineTo(x + 4.5, y - 37); g.lineTo(x + 9, y - 30); g.lineTo(x + 9, y); g.fill(); g.fillStyle = 'rgba(255,255,255,0.25)'; g.fillRect(x, y - 30, 2.5, 30); } };
  L.near = painted(NW, NH, g => {
    g.fillStyle = '#62B052'; g.beginPath(); g.moveTo(0, NH); for (let x = 0; x <= NW; x += 14) g.lineTo(x, 120 + 12 * Math.sin(x * 0.008) + 6 * Math.sin(x * 0.031)); g.lineTo(NW, NH); g.fill();
    hatch(0, 120, NW, 100, 481, 4200, (k, v, x, y) => y < 122 + 12 * Math.sin(x * 0.008) + 6 * Math.sin(x * 0.031) ? 'rgba(0,0,0,0)' : ramp(GREEN, 0.3 + 0.6 * k), { len: 16, wid: 0.2, ang: -0.3 });
    for (let i = 0; i < 380; i++) { const x = h2(482, i) * NW, y = 150 + 50 * h2(483, i); if (i % 3 === 0) star(x, y, 3 + 2.4 * h2(484, i), ['#FFFFFF', '#F6A6C0', '#FFE27A', '#C9B4F2'][i % 4]); else tuft(x, y + 6, 12 + 14 * h2(485, i), 490 + i, GREEN.slice(1), 5); }
    fence(g, 0, NW, RY - 48);
    bricks(0, NW, RY - 46, RY + 46, 500, 44);
    g.fillStyle = '#4FA046'; g.fillRect(0, RY + 46, NW, NH); hatch(0, RY + 44, NW, NH - RY - 44, 501, 7000, (k, v) => ramp(GREEN, 0.15 + 0.6 * k - 0.1 * v), { len: 22, wid: 0.2, ang: -0.4 });
    for (let i = 0; i < 700; i++) { const x = h2(502, i) * NW, v = h2(503, i), y = RY + 56 + 200 * v; if (i % 3 === 0) star(x, y, 4 + 5 * v, ['#FFFFFF', '#F6A6C0', '#FFE27A', '#F2705A', '#C9B4F2'][i % 5]); else tuft(x, y + 8, 16 + 30 * v, 510 + i, GREEN.slice(1), 6, (h2(504, i) - 0.5) * 0.4); }
  });
  L.fg = painted(NW, 360, g => { for (let i = 0; i < 260; i++) { const x = h2(520, i) * NW, s = 0.6 + 0.9 * h2(521, i); if (i % 4 === 0) { foliage(x, 300, 110 * s, 80 * s, 530 + i, GREENDK, 150, { len: 20 * s }); for (let j = 0; j < 5; j++) star(x + (h2(522, i * 5 + j) - 0.5) * 180 * s, 250 + (h2(523, i * 5 + j) - 0.5) * 100 * s, 9 * s, ['#FFFFFF', '#FFD0DC', '#FFE89A'][j % 3]); } else tuft(x, 362, 120 + 160 * h2(524, i), 540 + i, GREENDK, 7, (h2(525, i) - 0.5) * 0.5); } });
  const cornRow = (dark, seed, h0) => painted(CORNW, 360, g => { for (let i = 0; i < CORNW / 21; i++) cornStalk(12 + i * 21 + (h2(seed, i) - 0.5) * 12, 360, h0 * (0.82 + 0.3 * h2(seed + 1, i)), seed + 5 + i * 13, dark); });
  L.cornB = cornRow(true, 560, 250); L.cornF = cornRow(false, 600, 215);
  for (const k of ['far', 'mid', 'cornB', 'cornF']) L[k + 'X'] = blurred(L[k], k === 'far' ? 9 : 6);
  L.fgX = blurred(L.fg, 7);
}

// world -> screen for the near plane: X = W/2 + (wx - cam.x) * z, Y = cam.gy + wy * z   (wy = 0 is the middle of the road)
function ozBackdrop(cam, t, o = {}) {
  const z = cam.z, soft = z > 2.7, topNear = cam.gy - RY * z, zm = lerp(1, z, 0.5), zf = lerp(1, z, 0.2);
  ctx.setTransform(1, 0, 0, 1, 0, 0); ctx.drawImage(L.sky, -340 - cam.x * 0.05, Math.min(0, (topNear - 620) * 0.25));
  const fy = topNear - 250 * zm - (FH - 150) * zf + 40; ctx.drawImage(soft ? L.farX : L.far, W / 2 - (FX0 + cam.x * 0.18) * zf, fy, FW * zf, FH * zf);
  const my = topNear - (MH - 250) * zm + 70 * zm; ctx.drawImage(soft ? L.midX : L.mid, W / 2 - (MX0 + cam.x * 0.5) * zm, my, MW * zm, MH * zm);
  const zc = lerp(1, z, 0.92), cx = W / 2 + (CORN0 - cam.x * 0.96) * zc, cy = topNear + 205 * z - 360 * zc;
  if (o.corn) { ctx.drawImage(soft ? L.cornBX : L.cornB, cx - 30 * zc, cy - 26 * zc, CORNW * zc, 360 * zc); if (o.between) { ctx.setTransform(zc, 0, 0, zc, W / 2 + (-cam.x * 0.96) * zc, topNear + 205 * z); o.between(); ctx.setTransform(1, 0, 0, 1, 0, 0); } ctx.drawImage(soft ? L.cornFX : L.cornF, cx, cy + 8 * zc, CORNW * zc, 360 * zc); }
  ctx.drawImage(L.near, W / 2 - (NX0 + cam.x) * z, topNear, NW * z, NH * z);
  ctx.setTransform(z, 0, 0, z, W / 2 - cam.x * z, cam.gy);
}
function ozFront(cam, t) { const z = cam.z * 1.25; ctx.setTransform(1, 0, 0, 1, 0, 0); ctx.drawImage(L.fgX, W / 2 - (NX0 + cam.x * 1.3) * z, H - 250 * z + (cam.gy - 800) * 0.6, NW * z, 360 * z); }
function shadow(x, y, rx) { ctx.fillStyle = 'rgba(60,40,10,0.28)'; ctx.beginPath(); ctx.ellipse(x, y, rx, rx * 0.2, 0, 0, TAU); ctx.fill(); }
function glint(x, y, r, a) { ctx.fillStyle = rgba('#FFFFFF', a); ctx.beginPath(); ctx.moveTo(x, y - r); ctx.quadraticCurveTo(x, y, x + r, y); ctx.quadraticCurveTo(x, y, x, y + r); ctx.quadraticCurveTo(x, y, x - r, y); ctx.quadraticCurveTo(x, y, x, y - r); ctx.fill(); }
function birdsOz(t, n, x0, y0, seed) { ctx.setTransform(1, 0, 0, 1, 0, 0); ctx.strokeStyle = 'rgba(70,60,90,0.75)'; ctx.lineWidth = 2.4; ctx.lineCap = 'round'; ctx.beginPath(); for (let i = 0; i < n; i++) { const x = x0 + t * (70 + 30 * h2(seed, i)) + 220 * h2(seed + 1, i), y = y0 - t * 26 - 130 * h2(seed + 2, i) + 10 * Math.sin(t * 2 + i), f = Math.sin(t * 10 + i * 1.7) * 6, s = 6 + 4 * h2(seed + 3, i); ctx.moveTo(x - s, y - f); ctx.quadraticCurveTo(x - s * 0.4, y - 2, x, y); ctx.quadraticCurveTo(x + s * 0.4, y - 2, x + s, y - f); } ctx.stroke(); }

function drawOz(t) {
  S = 0;
  if (t < OZ.B) {                                   // A: the house comes down in a green country
    const u = t - OZ.A, k = u / (OZ.B - OZ.A), cam = { x: -200 + 50 * k, z: 0.86 + 0.07 * k, gy: 840 };
    ozBackdrop(cam, t);
    const fall = clamp(u / 1.0), y = -1150 * (1 - fall * fall), hit = u - 1.0, sq = hit > 0 ? Math.exp(-hit * 5) * Math.sin(hit * 16) * 0.07 : 0;
    shadow(HOUSE_OZ + 10, -52, 190 * (0.4 + 0.6 * fall));
    ctx.save(); ctx.translate(HOUSE_OZ, -50 + y); ctx.rotate(lerp(0.2, -0.035, fall)); ctx.scale(1 + sq, 1 - sq); drawHouse(t, 0, 0); ctx.restore();
    if (hit > 0) { for (let i = 0; i < 16; i++) { const a = Math.PI + (i / 15) * Math.PI, r = 150 + 230 * easeOut(hit / 1.3); ctx.fillStyle = rgba(i % 2 ? '#F4EBCB' : '#CFE8B0', 0.6 * (1 - clamp(hit / 1.4))); ctx.beginPath(); ctx.arc(HOUSE_OZ + Math.cos(a) * r, -50 + Math.sin(a) * r * 0.22 - 20 * easeOut(hit), 26 + 18 * h2(700, i), 0, TAU); ctx.fill(); }
      for (let i = 0; i < 26; i++) { const px = HOUSE_OZ + (h2(701, i) - 0.5) * 520, py = -60 - 320 * easeOut(hit / 2.2) * h2(702, i) + 60 * hit * hit * 0.3, a = hit * 5 + i; ctx.save(); ctx.translate(px + 40 * Math.sin(a * 0.6), py); ctx.rotate(a); ctx.fillStyle = ['#FFFFFF', '#F6A6C0', '#FFE27A', '#7DC257'][i % 4]; ctx.beginPath(); ctx.ellipse(0, 0, 7, 3, 0, 0, TAU); ctx.fill(); ctx.restore(); } }
    if (hit > 0.1) birdsOz(hit, 12, 900, 520, 705);
    ozFront(cam, t);
    const wv = 1 - sst(0, 0.7, u); if (wv > 0) { ctx.setTransform(1, 0, 0, 1, 0, 0); ctx.fillStyle = rgba('#FFF6DC', wv); ctx.fillRect(0, 0, W, H); }
  } else if (t < OZ.C) {                            // B: the door opens
    const u = t - OZ.B, k = u / (OZ.C - OZ.B), cam = { x: HOUSE_OZ + 70 + 16 * k, z: 2.5 + 0.2 * k, gy: 930 };
    ozBackdrop(cam, t);
    const open = sst(0.25, 0.9, u), out = sst(1.25, 1.9, u), tx = HOUSE_OZ + 41 + 380 * Math.max(0, u - 0.95), joy = sst(1.9, 2.3, u);
    ctx.save(); ctx.translate(HOUSE_OZ, -50); ctx.rotate(-0.035); drawHouse(t, 0.55, open);
    if (out > 0) { ctx.save(); ctx.beginPath(); ctx.rect(14, -200, 300, 240); ctx.clip(); ctx.translate(41 + 22 * out, 4 + 5 * out); ctx.globalAlpha = sst(0, 0.5, out); drawDorothy({ t, phase: out * 3.4, move: 1 - out, joy, alarm: sst(1.5, 1.8, u) * (1 - joy) }); ctx.restore(); }
    ctx.restore();
    if (u > 0.95) { shadow(tx, 2, 30); ctx.save(); ctx.translate(tx, 0); ctx.scale(1.15, 1.15); drawToto({ t, phase: tx / 13, move: 1, happy: 1 }); ctx.restore(); }
    ozFront(cam, t);
  } else if (t < OZ.D) {                            // C: silver shoes on yellow bricks
    const u = t - OZ.C, k = u / (OZ.D - OZ.C);
    ctx.setTransform(1, 0, 0, 1, 0, 0); ctx.drawImage(L.midX, -900 - 40 * k, -330, MW * 1.5, MH * 1.5);
    const z = 8 + 0.8 * k; ctx.setTransform(z, 0, 0, z, W / 2 - (302 + 6 * k) * z, 470);
    bricks(100, 520, 0, 92, 500, 44); ctx.fillStyle = '#4FA046'; ctx.fillRect(100, 92, 420, 60); for (let i = 0; i < 60; i++) tuft(110 + i * 7, 104 + 8 * h2(710, i), 14 + 10 * h2(711, i), 712 + i, GREEN.slice(1), 5);
    const foot = (x0, land, s) => { const d = clamp((u - land) / 0.32), y = 52 - 40 * (1 - d * d) - (d >= 1 ? 0 : 0), x = x0 - 26 * (1 - d), rot = -0.5 * (1 - d); ctx.fillStyle = 'rgba(60,40,10,0.3)'; ctx.beginPath(); ctx.ellipse(x0 + 6, 55, 15 * (0.5 + 0.5 * d), 3, 0, 0, TAU); ctx.fill();
      ctx.save(); ctx.translate(x, y); ctx.rotate(rot); limb(-3, -70, -3, -6, 10.5, s ? '#FAFAFA' : '#E4E6EA', 1);
      ctx.beginPath(); ctx.moveTo(-10, -7); ctx.quadraticCurveTo(-11, 0, -9, 3); ctx.lineTo(17, 3); ctx.quadraticCurveTo(21, 1, 19, -3); ctx.quadraticCurveTo(12, -8, 3, -7); ctx.quadraticCurveTo(0, -3, -4, -9); ctx.closePath(); const g = ctx.createLinearGradient(0, -9, 0, 3); g.addColorStop(0, '#F6F9FC'); g.addColorStop(0.55, '#BCC8D6'); g.addColorStop(1, '#8794A6'); inked(g, 0.9);
      ctx.fillStyle = '#4B5564'; ctx.fillRect(-10, 2.4, 29, 1.8); ctx.fillRect(-10, 2.4, 6, 4); ctx.strokeStyle = '#8794A6'; ctx.lineWidth = 0.6; ctx.beginPath(); ctx.moveTo(6, -7); ctx.quadraticCurveTo(9, -3, 8, 2); ctx.stroke(); ctx.fillStyle = 'rgba(255,255,255,0.95)'; ctx.beginPath(); ctx.ellipse(13, -3.4, 4, 1.1, 0.25, 0, TAU); ctx.fill();
      const tw = d >= 1 ? 0.5 + 0.5 * Math.sin(u * 9 + x0) : 0; glint(15, -5, 3.4 * tw, tw); glint(-4, -2, 2.2 * (1 - tw) * (d >= 1 ? 1 : 0), 1 - tw); ctx.restore(); };
    foot(318, 1.25, 0); foot(286, 0.45, 1);
    // gingham hem at the top of frame
    ctx.fillStyle = '#6F9EDD'; ctx.beginPath(); ctx.moveTo(236, -110); ctx.lineTo(372, -110); ctx.lineTo(368 + 3 * Math.sin(u * 4), -25); ctx.quadraticCurveTo(302, -16 + 2 * Math.sin(u * 5), 238 + 3 * Math.sin(u * 4 + 1), -25); ctx.closePath(); ctx.save(); ctx.clip(); ctx.fill(); ctx.strokeStyle = 'rgba(255,255,255,0.62)'; ctx.lineWidth = 2.6; ctx.beginPath(); for (let i = 0; i < 16; i++) { ctx.moveTo(232 + i * 10, -110); ctx.lineTo(228 + i * 10.6, -10); } for (let j = 0; j < 9; j++) { ctx.moveTo(220, -100 + j * 10); ctx.lineTo(390, -100 + j * 10); } ctx.stroke(); ctx.restore();
    ozFront({ x: 300, z: 1.6, gy: 860 }, t);
  } else if (t < OZ.F) {                            // D + E: down the road, and something in the corn
    const u = t - OZ.D, e = t - OZ.E, walkT = Math.min(u, 6.3), dX = 200 + 62 * walkT - (u > 5.9 ? 0 : 0), stop = sst(5.9, 6.4, u), dx = 200 + 62 * (u < 5.9 ? u : 5.9 + (Math.min(u, 6.4) - 5.9) * 0.5);
    const cam = t < OZ.E ? { x: dx + 110, z: 2.15 + 0.04 * u, gy: 800 } : { x: lerp(dx + 110, 720, sst(0.2, 3.2, e)), z: lerp(2.35, 1.7, sst(0.2, 2.6, e)), gy: lerp(800, 870, sst(0.2, 3.2, e)) };
    const sc = () => { ctx.save(); ctx.translate(SCX, -150); drawScarecrow({ t, pole: 1 }); ctx.restore(); };
    ozBackdrop(cam, t, { corn: true, between: sc });
    const look = stop;
    shadow(dx - 4, 14, 30); ctx.save(); ctx.translate(dx, 12); ctx.rotate(-0.06 * look); drawDorothy({ t, outfit: 'oz', basket: true, phase: (dx - 200) / 20, move: 1 - stop, joy: 1 - look, alarm: sst(6.4, 6.7, u) * 0.6 }); ctx.restore();
    const tx = dx + 92 + 30 * sst(5.4, 5.9, u), bt = (u - 6.6) / 0.42, bark = bt > 0 && bt < 2 ? Math.max(0, Math.sin(bt * TAU)) : 0;
    shadow(tx - 4, 22, 32); ctx.save(); ctx.translate(tx, 20); ctx.scale(1.15, 1.15); drawToto({ t, phase: stop > 0.99 ? 0 : tx / 9, move: 1 - stop, happy: 1 - stop, bark }); ctx.restore();
    ozFront(cam, t);
  } else if (t < OZ.G) {                            // F: the Scarecrow winks
    const u = t - OZ.F, k = u / (OZ.G - OZ.F), zF = 4.2 + 0.5 * k, cam = { x: SCX / 0.96 + 4 + 4 * k, z: zF, gy: 520 + 60 * zF + 300 * lerp(1, zF, 0.92) };
    const wk = u > 1.35 && u < 1.95 ? 1 : 0, sc = () => { ctx.save(); ctx.translate(SCX, -150); drawScarecrow({ t, pole: 1, wink: wk, smile: sst(1.2, 2.2, u) * 1.4 }); ctx.restore(); };
    ozBackdrop(cam, t, { corn: true, between: sc });
  } else {                                          // G: three on the road
    const u = t - OZ.G, k = u / (OZ.END - OZ.G), dx = 900 + 62 * u, cam = { x: dx + 40 - 40 * k, z: 2.0 - 0.45 * easeOut(k), gy: 800 + 30 * k };
    ozBackdrop(cam, t, { corn: true });
    shadow(dx - 76, 6, 34); ctx.save(); ctx.translate(dx - 72, 4); drawScarecrow({ t, phase: (dx - 900) / 26 + 1, move: 1 }); ctx.restore();
    shadow(dx - 4, 16, 30); ctx.save(); ctx.translate(dx, 14); drawDorothy({ t, outfit: 'oz', basket: true, phase: (dx - 900) / 20, move: 1, joy: 1 }); ctx.restore();
    shadow(dx + 88, 24, 32); ctx.save(); ctx.translate(dx + 92, 22); ctx.scale(1.15, 1.15); drawToto({ t, phase: dx / 9, move: 1, happy: 1 }); ctx.restore();
    ozFront(cam, t);
    ctx.setTransform(1, 0, 0, 1, 0, 0); ctx.globalCompositeOperation = 'soft-light'; const g = ctx.createLinearGradient(0, 0, W, H); g.addColorStop(0, 'rgba(255,190,110,0)'); g.addColorStop(1, `rgba(255,170,90,${0.5 * k})`); ctx.fillStyle = g; ctx.fillRect(0, 0, W, H); ctx.globalCompositeOperation = 'source-over';
    const fo = sst(OZ.END - 0.9, OZ.END - 0.05, t); if (fo > 0) { ctx.fillStyle = `rgba(0,0,0,${fo})`; ctx.fillRect(0, 0, W, H); }
  }
  ctx.setTransform(1, 0, 0, 1, 0, 0);
}
