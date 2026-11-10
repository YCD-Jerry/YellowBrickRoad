// The land of Oz as one long painted scroll, read left to right. Three layers (far, mid, near) move at different speeds; no cuts, no blur.
// World x: 0 Munchkin country, 560 cornfield, 1000 forest, 1500 dark forest, 1950 poppies, 2650 green fields, 3050 Emerald City gate,
// 3110 throne hall, 3760 the West, 4150 the Witch's castle, 4400 palace terrace, 4900 Glinda's country.
'use strict';
const GREEN = ['#2F6B3A', '#4C9A45', '#7DC257', '#B7E070', '#E6F59A'], FOREST = ['#1E4A32', '#2F6B3A', '#4C9A45', '#86C45A'], DARKF = ['#12303A', '#1C4648', '#2B6258', '#3F8468'], MINT = ['#8FC4A8', '#A9D8B8', '#C8EACB', '#E4F6DA'];
const NX0 = 700, NW = 6900, NH = 900, RY = 640, MX0 = 1050, MW = 5400, MH = 760, MG = 520, FX0 = 1100, FW = 3600, FH = 420, FG = 300;
const WX = { corn: 560, forest: 1000, dark: 1500, poppy: 1950, fields: 2650, gate: 3050, hall: 3110, west: 3760, castle: 4150, terrace: 4400, south: 4900 };
const LAYER = {}; const SKYC = []; let RAINBOWA = 0;
const lawnTop = x => -170 + 10 * Math.sin(x * 0.008) + 5 * Math.sin(x * 0.031);

function munchkinHouse(x, y, s, seed, roof = ['#254FA8', '#3A6FD8', '#6A9BF0'], trim = '#2F63C8') {
  ctx.save(); ctx.translate(x, y); ctx.scale(s, s);
  for (let i = 0; i < 9; i++) { ctx.fillStyle = i % 2 ? '#B9B3A6' : '#A7A195'; ctx.fillRect(-62 + i * 14, -8, 12, 9); }
  const g = ctx.createLinearGradient(-58, 0, 58, 0); g.addColorStop(0, '#CFC4AE'); g.addColorStop(0.55, '#FBF4E2'); g.addColorStop(1, '#E9DEC6'); ctx.fillStyle = g; ctx.beginPath(); ctx.moveTo(-56, -6); ctx.quadraticCurveTo(-60, -40, -54, -74); ctx.lineTo(54, -74); ctx.quadraticCurveTo(60, -40, 56, -6); ctx.closePath(); ctx.fill();
  ctx.fillStyle = roof[0]; ctx.beginPath(); ctx.moveTo(-66, -72); ctx.quadraticCurveTo(-60, -150, 0, -156); ctx.quadraticCurveTo(60, -150, 66, -72); ctx.closePath(); ctx.fill();
  for (let r = 0; r < 6; r++) for (let j = 0; j < 9 - r; j++) { const yy = -78 - r * 13, half = 62 * Math.sqrt(1 - Math.pow((r * 13) / 84, 2)), xx = -half + (j + 0.5 + (r % 2) * 0.3) * (2 * half / (9 - r)); ctx.fillStyle = ramp(roof, h2(seed + r, j) * 0.7 + (xx + 60) / 400); ctx.beginPath(); ctx.ellipse(xx, yy, half / (9 - r) + 1, 8, 0, 0, Math.PI); ctx.fill(); }
  ctx.fillStyle = '#5B3A2A'; ctx.fillRect(-66, -76, 132, 6); ctx.fillStyle = '#F2C94C'; ctx.beginPath(); ctx.arc(0, -160, 5, 0, TAU); ctx.fill();
  ctx.fillStyle = trim; ctx.beginPath(); ctx.moveTo(-12, -6); ctx.lineTo(-12, -38); ctx.quadraticCurveTo(0, -53, 12, -38); ctx.lineTo(12, -6); ctx.fill();
  for (const wx of [-36, 36]) { ctx.fillStyle = trim; ctx.beginPath(); ctx.arc(wx, -42, 12, 0, TAU); ctx.fill(); ctx.fillStyle = '#F6D768'; ctx.beginPath(); ctx.arc(wx, -42, 8, 0, TAU); ctx.fill(); }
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
function bigTrunk(x, w, seed, cols) { // a forest trunk that runs off the top of the frame
  ctx.fillStyle = cols[0]; ctx.beginPath(); ctx.moveTo(x - w * 0.9, -50); ctx.quadraticCurveTo(x - w * 0.5, -160, x - w * 0.45, -660); ctx.lineTo(x + w * 0.45, -660); ctx.quadraticCurveTo(x + w * 0.5, -160, x + w, -50); ctx.quadraticCurveTo(x, -40, x - w * 0.9, -50); ctx.fill();
  ctx.fillStyle = cols[1]; ctx.beginPath(); ctx.moveTo(x + w * 0.12, -46); ctx.quadraticCurveTo(x + w * 0.16, -200, x + w * 0.1, -660); ctx.lineTo(x + w * 0.45, -660); ctx.quadraticCurveTo(x + w * 0.5, -160, x + w, -50); ctx.fill();
  ctx.strokeStyle = rgba('#000000', 0.18); ctx.lineWidth = 2; ctx.beginPath(); for (let i = 0; i < 7; i++) { const bx = x - w * 0.35 + w * 0.8 * h2(seed, i), by = -80 - 520 * h2(seed + 1, i); ctx.moveTo(bx, by); ctx.quadraticCurveTo(bx + 3, by - 26, bx - 2, by - 54); } ctx.stroke();
}
function poppy(x, y, r, seed) { ctx.strokeStyle = '#3F7F3A'; ctx.lineWidth = Math.max(1, r * 0.2); ctx.beginPath(); ctx.moveTo(x, y + r * 2.4); ctx.quadraticCurveTo(x + r * 0.5, y + r, x, y); ctx.stroke(); for (let i = 0; i < 4; i++) { const a = i * 1.57 + h2(seed, i); ctx.fillStyle = ramp(['#B81F1F', '#E0332B', '#F2603E'], h2(seed + 1, i)); ctx.beginPath(); ctx.ellipse(x + Math.cos(a) * r * 0.45, y + Math.sin(a) * r * 0.4, r * 0.7, r * 0.55, a, 0, TAU); ctx.fill(); } ctx.fillStyle = '#2A1A1A'; ctx.beginPath(); ctx.arc(x, y, r * 0.24, 0, TAU); ctx.fill(); }
function emeraldWindow(x, y, w, h) { ctx.fillStyle = '#1F6A48'; ctx.beginPath(); ctx.moveTo(x - w / 2 - 6, y); ctx.lineTo(x - w / 2 - 6, y - h); ctx.quadraticCurveTo(x, y - h - w * 1.1, x + w / 2 + 6, y - h); ctx.lineTo(x + w / 2 + 6, y); ctx.fill(); const g = ctx.createLinearGradient(x, y - h - w, x, y); g.addColorStop(0, '#D8FFE0'); g.addColorStop(1, '#5FE0A0'); ctx.fillStyle = g; ctx.beginPath(); ctx.moveTo(x - w / 2, y - 6); ctx.lineTo(x - w / 2, y - h); ctx.quadraticCurveTo(x, y - h - w * 0.9, x + w / 2, y - h); ctx.lineTo(x + w / 2, y - 6); ctx.fill(); ctx.strokeStyle = '#1F6A48'; ctx.lineWidth = 3; ctx.beginPath(); ctx.moveTo(x, y - 6); ctx.lineTo(x, y - h - w * 0.4); ctx.moveTo(x - w / 2, y - h * 0.5); ctx.lineTo(x + w / 2, y - h * 0.5); ctx.stroke(); }
function tower(x, y, w, h, cols, cap) { const g = ctx.createLinearGradient(x - w / 2, 0, x + w / 2, 0); g.addColorStop(0, cols[0]); g.addColorStop(0.6, cols[1]); g.addColorStop(1, cols[0]); ctx.fillStyle = g; ctx.fillRect(x - w / 2, y - h, w, h); ctx.fillStyle = cap; ctx.beginPath(); ctx.moveTo(x - w * 0.62, y - h); ctx.lineTo(x, y - h - w * 1.5); ctx.lineTo(x + w * 0.62, y - h); ctx.fill(); ctx.fillStyle = cols[2]; for (let i = 0; i < Math.floor(h / 70); i++) ctx.fillRect(x - w * 0.12, y - h + 24 + i * 70, w * 0.24, 30); }

function paintNear() {
  ctx.translate(NX0, RY);
  const X0 = -NX0, X1 = NW - NX0;
  // 1. lawn behind the road, region by region
  const lawn = (a, b, pal, seed, n) => { ctx.fillStyle = pal[1]; ctx.beginPath(); ctx.moveTo(a, 0); for (let x = a; x <= b; x += 14) ctx.lineTo(x, lawnTop(x)); ctx.lineTo(b, 0); ctx.fill(); hatch(a, -170, b - a, 130, seed, n, (k, v, x, y) => y < lawnTop(x) + 4 ? 'rgba(0,0,0,0)' : ramp(pal, 0.25 + 0.6 * k), { len: 16, wid: 0.2, ang: -0.3 }); };
  lawn(X0, WX.forest + 40, GREEN, 900, 2600); lawn(WX.forest - 40, WX.dark + 40, FOREST, 901, 900); lawn(WX.dark - 40, WX.poppy + 40, DARKF, 902, 800); lawn(WX.poppy - 40, WX.gate + 10, GREEN, 903, 1800);
  lawn(WX.west, WX.terrace, ['#8A6A2E', '#B9923E', '#D9B45A', '#EBCF82'], 904, 900); lawn(WX.south - 20, X1, ['#4C9A55', '#7DC27A', '#B7E0A0', '#F2D6D0'], 905, 1500);
  for (let i = 0; i < 520; i++) { const x = X0 + h2(906, i) * (WX.forest - X0), y = -150 + 90 * h2(907, i); if (y < lawnTop(x) + 12) continue; if (i % 3 === 0) star(x, y, 3 + 2.4 * h2(908, i), ['#FFFFFF', '#F6A6C0', '#FFE27A', '#C9B4F2'][i % 4]); else tuft(x, y + 6, 12 + 14 * h2(909, i), 910 + i, GREEN.slice(1), 5); }
  // 2. things that stand behind the road
  munchkinHouse(-330, -70, 1.35, 920); munchkinHouse(470, -74, 1.2, 921); tree(-560, -60, 330, 922, GREEN, { fruit: '#E0403A', n: 220 }); tree(20, -66, 300, 923, ['#2F6B3A', '#5AA648', '#9BD45C', '#DDF08A'], { n: 220 });
  for (let i = 0; i < 20; i++) cornStalk(585 + i * 21 + (h2(930, i) - 0.5) * 10, -112, 250 * (0.85 + 0.3 * h2(931, i)), 932 + i * 13, true);
  for (let i = 0; i < 20; i++) cornStalk(575 + i * 21 + (h2(940, i) - 0.5) * 10, -62, 205 * (0.85 + 0.3 * h2(941, i)), 942 + i * 13, false);
  // forest: a wall of deep green shuts out the sky, then trunks and a roof of leaves
  ctx.fillStyle = '#28583A'; ctx.fillRect(1010, -660, 500, 560); ctx.fillStyle = '#10262E'; ctx.fillRect(1500, -660, 440, 560);
  hatch(1010, -660, 500, 540, 944, 900, k => ramp(['#1E4A32', '#2F6B3A', '#3F8448'], k), { len: 30, wid: 0.3, ang: -0.6, jit: 1.4 }); hatch(1500, -660, 440, 540, 945, 800, k => ramp(['#0C1E26', '#16343A', '#1F4A48'], k), { len: 30, wid: 0.3, ang: -0.6, jit: 1.4 });
  for (let i = 0; i < 26; i++) { const x = 1020 + i * 36 + 14 * h2(946, i), dk = x > WX.dark; ctx.fillStyle = dk ? '#0A1820' : '#1B3F2C'; ctx.fillRect(x, -660, 7 + 9 * h2(947, i), 560); }
  for (let i = 0; i < 16; i++) { foliage(1004, -640 + i * 36, 44, 36, 948 + i, FOREST, 70, { len: 12 }); foliage(1944, -640 + i * 36, 44, 36, 949 + i * 3, DARKF, 70, { len: 12 }); }
  for (let i = 0; i < 9; i++) { const x = 1030 + i * 54 + 30 * h2(950, i); if (Math.abs(x - 1300) < 60) continue; bigTrunk(x, 22 + 14 * h2(951, i), 952 + i, i % 2 ? ['#4A3528', '#6E5038'] : ['#5A4032', '#86664A']); }
  for (let i = 0; i < 9; i++) bigTrunk(1520 + i * 50 + 26 * h2(960, i), 26 + 16 * h2(961, i), 962 + i, ['#1F2A34', '#33444E']);
  for (let i = 0; i < 46; i++) { const x = 960 + i * 22, dk = x > WX.dark; foliage(x, -600 + 60 * h2(970, i), 90, 70 + 50 * h2(971, i), 972 + i * 7, dk ? DARKF : FOREST, 150, { len: 17 }); }
  for (let i = 0; i < 24; i++) { const x = 1010 + i * 40 + 20 * h2(980, i), dk = x > WX.dark; if (Math.abs(x - 1300) < 50) continue; foliage(x, -74, 34 + 20 * h2(981, i), 22 + 12 * h2(982, i), 983 + i * 5, dk ? DARKF : FOREST, 70, { len: 9 }); if (!dk && i % 3 === 0) { ctx.fillStyle = '#E86A4A'; ctx.beginPath(); ctx.ellipse(x + 20, -58, 9, 6, 0, Math.PI, 0); ctx.fill(); ctx.fillStyle = '#F4EBD8'; ctx.fillRect(x + 18, -58, 4, 8); } }
  // poppies behind the road
  for (let i = 0; i < 520; i++) { const x = WX.poppy + 10 + h2(990, i) * (WX.fields - WX.poppy - 20), v = h2(991, i), y = lawnTop(x) + 14 + 108 * v; poppy(x, y - 8, 4 + 5 * v, 992 + i); }
  for (let i = 0; i < 9; i++) foliage(2700 + i * 40, -64, 34, 22, 1000 + i, GREEN, 70, { len: 9 });
  // Emerald City: outer wall and gate, then the throne hall seen from inside
  const EW = ['#2F8A5E', '#57C08A', '#A8F0C4'];
  tower(WX.gate + 30, -40, 86, 470, EW, '#1F6A48'); ctx.fillStyle = '#123F2C'; ctx.beginPath(); ctx.moveTo(WX.gate - 6, -44); ctx.lineTo(WX.gate - 6, -170); ctx.quadraticCurveTo(WX.gate + 30, -230, WX.gate + 66, -170); ctx.lineTo(WX.gate + 66, -44); ctx.fill(); for (let i = 0; i < 12; i++) { ctx.fillStyle = '#F2C94C'; ctx.beginPath(); ctx.arc(WX.gate + 4 + (i % 4) * 17, -70 - Math.floor(i / 4) * 36, 2.6, 0, TAU); ctx.fill(); }
  const hg = ctx.createLinearGradient(0, -660, 0, -40); hg.addColorStop(0, '#1F6A48'); hg.addColorStop(1, '#3FA06E'); ctx.fillStyle = hg; ctx.fillRect(WX.hall, -660, WX.west - WX.hall - 60, 700);
  for (let x = WX.hall + 60; x < WX.west - 80; x += 118) { if (Math.abs(x - 3560) < 80) continue; emeraldWindow(x, -110, 52, 210); }
  for (let x = WX.hall; x < WX.west - 60; x += 118) { const g = ctx.createLinearGradient(x - 14, 0, x + 14, 0); g.addColorStop(0, '#256F4C'); g.addColorStop(0.5, '#6FD49C'); g.addColorStop(1, '#256F4C'); ctx.fillStyle = g; ctx.fillRect(x - 14, -660, 28, 620); ctx.fillStyle = '#F2C94C'; ctx.fillRect(x - 18, -60, 36, 8); ctx.fillRect(x - 18, -470, 36, 6); }
  ctx.fillStyle = '#1B5A3E'; ctx.beginPath(); ctx.moveTo(3470, -44); ctx.lineTo(3490, -74); ctx.lineTo(3630, -74); ctx.lineTo(3650, -44); ctx.fill(); ctx.fillStyle = '#17503A'; ctx.beginPath(); ctx.moveTo(3486, -74); ctx.lineTo(3486, -330); ctx.quadraticCurveTo(3560, -420, 3634, -330); ctx.lineTo(3634, -74); ctx.fill(); ctx.strokeStyle = '#F2C94C'; ctx.lineWidth = 5; ctx.beginPath(); ctx.moveTo(3486, -74); ctx.lineTo(3486, -330); ctx.quadraticCurveTo(3560, -420, 3634, -330); ctx.lineTo(3634, -74); ctx.stroke(); ctx.fillStyle = '#5FE0A0'; ctx.beginPath(); ctx.moveTo(3560, -404); ctx.lineTo(3574, -384); ctx.lineTo(3560, -364); ctx.lineTo(3546, -384); ctx.fill();
  tower(WX.west - 30, -40, 86, 470, EW, '#1F6A48'); ctx.fillStyle = '#123F2C'; ctx.beginPath(); ctx.moveTo(WX.west - 66, -44); ctx.lineTo(WX.west - 66, -170); ctx.quadraticCurveTo(WX.west - 30, -230, WX.west + 6, -170); ctx.lineTo(WX.west + 6, -44); ctx.fill();
  // the West: rocks, thorn bushes, the yellow castle
  for (let i = 0; i < 16; i++) { const x = 3800 + i * 24 + 30 * h2(1010, i); if (x > 4130) break; if (i % 2) { ctx.fillStyle = ramp(['#7A5A3A', '#A9844E', '#CFA868'], h2(1011, i)); ctx.beginPath(); ctx.moveTo(x - 26, -50); ctx.lineTo(x - 12, -84 - 30 * h2(1012, i)); ctx.lineTo(x + 14, -70); ctx.lineTo(x + 28, -50); ctx.fill(); } else { ctx.strokeStyle = '#5A4028'; ctx.lineWidth = 2.4; ctx.beginPath(); for (let j = 0; j < 7; j++) { const a = -2.6 + j * 0.34; ctx.moveTo(x, -52); ctx.quadraticCurveTo(x + Math.cos(a) * 14, -74, x + Math.cos(a) * 34, -52 + Math.sin(a) * 44); } ctx.stroke(); } }
  const CW = ['#B98A2E', '#E0B84A', '#F4DC8A'];
  const cg = ctx.createLinearGradient(0, -470, 0, -40); cg.addColorStop(0, '#E6C25A'); cg.addColorStop(1, '#B98A2E'); ctx.fillStyle = cg; ctx.fillRect(4150, -400, 270, 360); for (let x = 4150; x < 4420; x += 34) { ctx.fillStyle = '#C99A36'; ctx.fillRect(x, -428, 20, 30); }
  for (let i = 0; i < 60; i++) { ctx.fillStyle = rgba(i % 2 ? '#8A6418' : '#FFF0B0', 0.25); ctx.fillRect(4154 + h2(1020, i) * 250, -390 + h2(1021, i) * 330, 30, 12); }
  ctx.fillStyle = '#2A1A14'; ctx.beginPath(); ctx.moveTo(4168, -44); ctx.lineTo(4168, -190); ctx.quadraticCurveTo(4212, -250, 4256, -190); ctx.lineTo(4256, -44); ctx.fill(); ctx.strokeStyle = '#7A5418'; ctx.lineWidth = 7; ctx.beginPath(); ctx.moveTo(4168, -44); ctx.lineTo(4168, -190); ctx.quadraticCurveTo(4212, -250, 4256, -190); ctx.lineTo(4256, -44); ctx.stroke();
  tower(4372, -40, 96, 560, CW, '#7A2E2A'); for (const wy of [-300, -200]) { ctx.fillStyle = '#2A1A14'; ctx.fillRect(4296, wy, 18, 40); }
  // the palace terrace: balustrade, spires
  tower(4470, -40, 70, 520, EW, '#1F6A48'); tower(4880, -40, 60, 440, EW, '#1F6A48');
  ctx.fillStyle = '#2F8A5E'; ctx.fillRect(4400, -112, 500, 14); for (let x = 4410; x < 4900; x += 26) { ctx.fillStyle = h2(1030, x) > 0.5 ? '#57C08A' : '#46A876'; ctx.beginPath(); ctx.ellipse(x, -72, 7, 26, 0, 0, TAU); ctx.fill(); } ctx.fillStyle = '#2F8A5E'; ctx.fillRect(4400, -52, 500, 10);
  // Glinda's palace: rose walls, arches, a dais
  const gg = ctx.createLinearGradient(0, -470, 0, -40); gg.addColorStop(0, '#F2B8B8'); gg.addColorStop(1, '#D97F86'); ctx.fillStyle = gg; ctx.fillRect(5230, -380, 300, 340); ctx.fillStyle = '#B8434E'; ctx.beginPath(); ctx.moveTo(5210, -380); ctx.lineTo(5380, -470); ctx.lineTo(5550, -380); ctx.fill();
  for (let i = 0; i < 3; i++) { const x = 5290 + i * 90; ctx.fillStyle = '#FBE9E0'; ctx.beginPath(); ctx.moveTo(x - 30, -44); ctx.lineTo(x - 30, -230); ctx.quadraticCurveTo(x, -290, x + 30, -230); ctx.lineTo(x + 30, -44); ctx.fill(); ctx.fillStyle = '#C9606C'; ctx.beginPath(); ctx.moveTo(x - 22, -44); ctx.lineTo(x - 22, -226); ctx.quadraticCurveTo(x, -270, x + 22, -226); ctx.lineTo(x + 22, -44); ctx.fill(); }
  tower(5200, -40, 60, 470, ['#D97F86', '#F7CFCB', '#FBE9E0'], '#B8434E'); tower(5560, -40, 60, 470, ['#D97F86', '#F7CFCB', '#FBE9E0'], '#B8434E');
  ctx.fillStyle = '#F7E3DC'; ctx.fillRect(5270, -62, 180, 20); ctx.fillStyle = '#E9CFC6'; ctx.fillRect(5254, -50, 212, 10);
  for (let i = 0; i < 5; i++) { const x = [4960, 5080, 5150, 5640, 5760][i]; tree(x, -60, 260 + 60 * h2(1041, i), 1042 + i * 9, ['#3F7F4A', '#6DB86A', '#B7E0A0', '#F7CFE0'], { fruit: '#F26A8A', n: 200 }); }
  // 3. fence, road, floors
  for (let x = X0; x < WX.forest; x += 22) { ctx.fillStyle = h2(1050, x) > 0.5 ? '#3F6FD0' : '#4E80E0'; ctx.beginPath(); ctx.moveTo(x, -48); ctx.lineTo(x, -78); ctx.lineTo(x + 4.5, -85); ctx.lineTo(x + 9, -78); ctx.lineTo(x + 9, -48); ctx.fill(); } ctx.fillStyle = '#2E57B0'; ctx.fillRect(X0, -72, WX.forest - X0, 5); ctx.fillRect(X0, -58, WX.forest - X0, 5);
  bricks(X0, WX.gate + 20, -46, 46, 500, 44);
  const tiles = (a, b, c1, c2, line) => { ctx.fillStyle = c1; ctx.fillRect(a, -46, b - a, 320); for (let r = 0; r < 7; r++) { const y0 = -46 + r * r * 4.2 + r * 14, hh = 14 + (2 * r + 1) * 4.2, w = 60 + r * 12; for (let x = a - (r % 2) * w / 2; x < b; x += w) { if ((Math.round(x / w) + r) % 2) { ctx.fillStyle = c2; ctx.fillRect(Math.max(a, x), y0, Math.min(w, b - x), hh); } } } ctx.fillStyle = line; ctx.fillRect(a, -48, b - a, 5); };
  tiles(WX.gate + 20, WX.west, '#2F8A5E', '#3FA874', '#F2C94C'); tiles(WX.terrace, WX.south, '#3F9A6A', '#57B886', '#F2C94C');
  // the West: road gives out into dry ground
  ctx.fillStyle = '#C9A050'; ctx.fillRect(WX.west, -46, WX.terrace - WX.west, 320); hatch(WX.west, -46, WX.terrace - WX.west, 300, 1060, 2600, (k, v) => ramp(['#8A6A2E', '#B9923E', '#D9B45A', '#EBCF82'], 0.2 + 0.7 * k - 0.1 * v), { len: 26, wid: 0.16, ang: 0, jit: 0.3 });
  for (let i = 0; i < 26; i++) { const k = i / 26; ctx.fillStyle = ramp(BRICK, h2(1061, i)); ctx.save(); ctx.translate(WX.west + 10 + k * 170 + 20 * h2(1062, i), -30 + 70 * h2(1063, i)); ctx.rotate((h2(1064, i) - 0.5) * 1.2 * k); ctx.fillRect(-16, -5, 32 * (1 - 0.5 * k), 10); ctx.restore(); }
  // South: a pale path
  ctx.fillStyle = '#F4E2D2'; ctx.fillRect(WX.south, -46, X1 - WX.south, 92); hatch(WX.south, -46, X1 - WX.south, 92, 1070, 900, k => ramp(['#E6C9B8', '#F4E2D2', '#FFF6EC'], k), { len: 30, wid: 0.14, ang: 0, jit: 0.2 }); ctx.fillStyle = '#D9B8A8'; ctx.fillRect(WX.south, -48, X1 - WX.south, 4); ctx.fillRect(WX.south, 44, X1 - WX.south, 5);
  // 4. lawn in front of the road
  const front = (a, b, pal, seed, n) => { ctx.fillStyle = pal[1]; ctx.fillRect(a, 46, b - a, 230); hatch(a, 44, b - a, 220, seed, n, (k, v) => ramp(pal, 0.15 + 0.6 * k - 0.1 * v), { len: 22, wid: 0.2, ang: -0.4 }); };
  front(X0, WX.forest + 30, GREEN, 1080, 3400); front(WX.forest - 30, WX.dark + 30, FOREST, 1081, 1100); front(WX.dark - 30, WX.poppy + 30, DARKF, 1082, 1000); front(WX.poppy - 30, WX.gate + 20, GREEN, 1083, 2200); front(WX.south, X1, ['#4C9A55', '#7DC27A', '#B7E0A0', '#F2D6D0'], 1084, 2600);
  const deco = (a, b, seed, n, cols, pal) => { for (let i = 0; i < n; i++) { const x = a + h2(seed, i) * (b - a), v = h2(seed + 1, i), y = 58 + 190 * v; if (cols && i % 3 === 0) star(x, y, 4 + 5 * v, cols[i % cols.length]); else tuft(x, y + 8, 16 + 30 * v, seed + 5 + i, pal, 6, (h2(seed + 2, i) - 0.5) * 0.4); } };
  deco(X0, WX.forest, 1090, 520, ['#FFFFFF', '#F6A6C0', '#FFE27A', '#F2705A', '#C9B4F2'], GREEN.slice(1)); deco(WX.forest, WX.dark, 1091, 160, ['#FFFFFF', '#FFE27A'], FOREST.slice(1)); deco(WX.dark, WX.poppy, 1092, 140, null, DARKF.slice(1)); deco(WX.fields, WX.gate, 1093, 130, ['#FFFFFF', '#B7F0C8'], GREEN.slice(1)); deco(WX.south, X1, 1094, 420, ['#FFFFFF', '#F6A6C0', '#F26A8A'], ['#4C9A55', '#7DC27A', '#B7E0A0']);
  for (let i = 0; i < 620; i++) { const x = WX.poppy + 6 + h2(1100, i) * (WX.fields - WX.poppy - 12), v = h2(1101, i); poppy(x, 54 + 190 * v, 5 + 9 * v, 1102 + i); }
}
function paintMid() {
  const mx = x => MX0 + x / 2, hill = (m, a = 60, b = 30) => MG - 130 + a * Math.sin(m * 0.0042 + 1) + b * Math.sin(m * 0.0104 + 2);
  const hills = (x0, x1, pal, seed, n) => { const a = mx(x0), b = mx(x1); ctx.fillStyle = pal[1]; ctx.beginPath(); ctx.moveTo(a, MH); for (let m = a; m <= b; m += 12) ctx.lineTo(m, hill(m)); ctx.lineTo(b, MH); ctx.fill(); hatch(a, MG - 220, b - a, MH - MG + 220, seed, n, (k, v, x, y) => y < hill(x) + 5 ? 'rgba(0,0,0,0)' : ramp(pal, 0.25 + 0.6 * k - 0.15 * v), { len: 20, wid: 0.2, ang: -0.2 }); };
  hills(-2400, 2000, GREEN, 1200, 3600); hills(1900, 2700, ['#5F8F5A', '#8FBF6A', '#C9E08A', '#F7D8B0'], 1201, 900); hills(2600, 3900, ['#2F7A4E', '#57B078', '#9BE0A8', '#DFF8D0'], 1202, 1300); hills(3700, 4500, ['#8A6A2E', '#B9923E', '#D9B45A', '#EBCF82'], 1203, 900); hills(4400, 4950, ['#2F7A4E', '#57B078', '#9BE0A8', '#DFF8D0'], 1204, 600); hills(4850, 8000, ['#4C9A55', '#7DC27A', '#B7E0A0', '#F2D6D0'], 1205, 1500);
  // Munchkin country: trees and blue-roofed houses
  for (let i = 0; i < 12; i++) { const x = -900 + i * 170 + 80 * h2(1210, i), m = mx(x); if (i % 4 === 2) munchkinHouse(m, hill(m) + 44, 1.1, 1211 + i); else tree(m, hill(m) + 50, 210 + 130 * h2(1212, i), 1213 + i * 31, i % 3 ? GREEN : ['#2F6B3A', '#5AA648', '#9BD45C', '#DDF08A'], { fruit: i % 2 ? '#E0403A' : null, n: 190 }); }
  // forest wall
  for (let i = 0; i < 40; i++) { const x = 940 + i * 27, m = mx(x), dk = x > WX.dark - 40; tree(m, MG + 30 + 40 * h2(1220, i), 420 + 200 * h2(1221, i), 1222 + i * 17, dk ? DARKF : FOREST, { bark: dk ? ['#182430', '#28384A'] : ['#3E2C22', '#5E4634'], n: 150, blobs: 7 }); }
  // poppy hills: a few red drifts
  for (let i = 0; i < 260; i++) { const m = mx(1960 + h2(1230, i) * 700), y = hill(m) + 14 + 160 * h2(1231, i); ctx.fillStyle = ramp(['#B81F1F', '#E0332B', '#F2603E'], h2(1232, i)); ctx.beginPath(); ctx.ellipse(m, y, 5 + 4 * h2(1233, i), 3, 0, 0, TAU); ctx.fill(); }
  // Emerald City skyline, seen as the fields open
  const EW = ['#2F8A5E', '#6FD49C', '#C8FFE0']; const gl = ctx.createRadialGradient(mx(3300), MG - 260, 0, mx(3300), MG - 260, 520); gl.addColorStop(0, 'rgba(200,255,220,0.75)'); gl.addColorStop(1, 'rgba(200,255,220,0)'); ctx.fillStyle = gl; ctx.fillRect(mx(2400), 0, 1000, MH);
  for (let i = 0; i < 15; i++) { const m = mx(3020) + i * 30 + 12 * h2(1240, i), hh = 190 + 260 * Math.sin((i + 0.5) / 15 * Math.PI) * (0.6 + 0.4 * h2(1241, i)); tower(m, MG - 20, 22 + 16 * h2(1242, i), hh, EW, '#1F6A48'); }
  ctx.fillStyle = '#2F8A5E'; ctx.fillRect(mx(3000), MG - 110, 480, 110); for (let m = mx(3000); m < mx(3000) + 480; m += 24) { ctx.fillStyle = '#46A876'; ctx.fillRect(m, MG - 124, 14, 16); }
  // the West: crags
  for (let i = 0; i < 12; i++) { const m = mx(3780) + i * 28 + 16 * h2(1250, i), hh = 120 + 240 * h2(1251, i); ctx.fillStyle = ramp(['#6A4A2A', '#8A6A3A', '#B08A4A'], h2(1252, i)); ctx.beginPath(); ctx.moveTo(m - 50, MG + 10); ctx.lineTo(m - 16, MG - hh); ctx.lineTo(m + 8, MG - hh * 0.8); ctx.lineTo(m + 46, MG + 10); ctx.fill(); ctx.fillStyle = rgba('#F4DC8A', 0.3); ctx.beginPath(); ctx.moveTo(m - 16, MG - hh); ctx.lineTo(m + 8, MG - hh * 0.8); ctx.lineTo(m + 20, MG + 10); ctx.lineTo(m, MG + 10); ctx.fill(); }
  // South: rosy trees and red-roofed houses
  for (let i = 0; i < 12; i++) { const x = 4980 + i * 150 + 70 * h2(1260, i), m = mx(x); if (i % 4 === 1) munchkinHouse(m, hill(m) + 44, 1.1, 1261 + i, ['#A8343E', '#D8525E', '#F08A90'], '#B8434E'); else tree(m, hill(m) + 50, 210 + 120 * h2(1262, i), 1263 + i * 31, ['#3F7F4A', '#6DB86A', '#B7E0A0', '#F7CFE0'], { fruit: '#F26A8A', n: 180 }); }
}
function paintFar() {
  const tintAt = f => { const x = (f - FX0) / 0.2; return x < 1700 ? 0 : x < 2600 ? 1 : x < 3700 ? 2 : x < 4450 ? 3 : x < 4900 ? 2 : 4; }, pals = [MINT, ['#D9B8B0', '#EBCFC0', '#F7E3D0', '#FFF2E0'], ['#8FD0B0', '#A9E0C0', '#C8F2D6', '#E4FBE6'], ['#C9A070', '#DDB888', '#EBD0A0', '#F7E6C0'], ['#D8B8D0', '#E6CCDC', '#F2DEE8', '#FBEFF2']];
  for (let r = 0; r < 2; r++) { const base = FG - 90 + r * 80, ridge = x => base + 46 * Math.sin(x * 0.0031 + r * 2) + 24 * Math.sin(x * 0.0083 + r);
    for (let x = 0; x < FW; x += 8) { ctx.fillStyle = pals[tintAt(x)][2 - r]; ctx.fillRect(x, ridge(x), 9, FH); }
    for (let i = 0; i < 150; i++) { const x = h2(1300 + r, i) * FW, y = ridge(x) + 10 + 100 * h2(1301 + r, i), p = pals[tintAt(x)]; if (i % 3 === 0) foliage(x, y - 14, 16 + 14 * h2(1302, i), 12 + 9 * h2(1303, i), 1304 + i + r * 200, [p[0], p[1], p[2]], 22, { len: 6 }); else { ctx.fillStyle = rgba(p[3], 0.5); ctx.beginPath(); ctx.ellipse(x, y, 30 + 50 * h2(1305, i), 3, 0, 0, TAU); ctx.fill(); } } }
}
function initWorld() {
  LAYER.near = painted(NW, NH, paintNear); LAYER.mid = painted(MW, MH, paintMid); LAYER.far = painted(FW, FH, paintFar);
  for (let i = 0; i < 4; i++) SKYC.push(painted(900, 380, () => cloud(450, 300, 900, 380, 1400 + i * 17, ['#B9A9CE', '#F3C7BE', '#FFFFFF'], 380)));
}
const SKYKEYS = [[900, '#3F7FD0', '#8FC6EE', '#FFEFC0'], [1250, '#3E7FB8', '#9AD0C8', '#E6F2B8'], [1750, '#1E3F5E', '#3E6E78', '#7FA89A'], [2300, '#5F8FD8', '#F2B9A8', '#FFE2A8'], [3000, '#3F9FA8', '#9FE0B8', '#E8F8C0'], [4000, '#8A5A3A', '#D99A4A', '#F6D27A'], [4650, '#4F9FD8', '#A8E0D0', '#F0F8C8'], [5250, '#7F8FE0', '#F2B8C8', '#FFE6C8']];
const TINTKEYS = [[950, '#FFFFFF'], [1250, '#D4EACB'], [1750, '#8FA2C4'], [2050, '#FFFFFF'], [2350, '#FFE9DC'], [2700, '#FFFFFF'], [3400, '#D6F4E0'], [3760, '#FFFFFF'], [4100, '#F4CC98'], [4450, '#FFFFFF'], [5250, '#FFE8EA']];
function keyed(keys, x, n) { let i = 0; while (i < keys.length - 2 && x > keys[i + 1][0]) i++; const a = keys[i], b = keys[i + 1], k = clamp((x - a[0]) / (b[0] - a[0])); const out = []; for (let j = 1; j <= n; j++) out.push(mix(a[j], b[j], k)); return out; }
// world -> screen for the near plane: X = W/2 + (wx - cam.x) * z, Y = cam.gy + wy * z   (wy = 0 is the middle of the road)
function ozBackdrop(cam, t) {
  const z = cam.z, zm = lerp(1, z, 0.5), zf = lerp(1, z, 0.2), yh = cam.gy - 170 * z, sk = keyed(SKYKEYS, cam.x, 3);
  ctx.setTransform(1, 0, 0, 1, 0, 0); const g = ctx.createLinearGradient(0, 0, 0, Math.max(300, yh)); g.addColorStop(0, sk[0]); g.addColorStop(0.6, sk[1]); g.addColorStop(1, sk[2]); ctx.fillStyle = g; ctx.fillRect(0, 0, W, H);
  if (RAINBOWA > 0) ['#E86A6A', '#F2A65A', '#F6DD72', '#7FC98A', '#6CA8E0', '#9A86D8'].forEach((c, i) => { ctx.strokeStyle = rgba(c, 0.55 * RAINBOWA); ctx.lineWidth = 15; ctx.beginPath(); ctx.arc(W * 0.42, yh + 380, 900 - i * 15, Math.PI, TAU); ctx.stroke(); });
  for (let i = 0; i < 7; i++) { const sc = 0.5 + 0.7 * h2(1500, i), c = SKYC[i % 4], x = ((h2(1501, i) * 3400 + i * 480 + t * (5 + 6 * sc) - cam.x * 0.08) % 3400 + 3400) % 3400 - 700; ctx.drawImage(c, x, yh - 260 - 380 * h2(1502, i) - c.height * sc * 0.6, c.width * sc, c.height * sc); }
  ctx.drawImage(LAYER.far, W / 2 - (FX0 + cam.x * 0.2) * zf, yh - 40 * zm - FG * zf, FW * zf, FH * zf);
  ctx.drawImage(LAYER.mid, W / 2 - (MX0 + cam.x * 0.5) * zm, yh + 30 * zm - MG * zm, MW * zm, MH * zm);
  ctx.drawImage(LAYER.near, W / 2 - (NX0 + cam.x) * z, cam.gy - RY * z, NW * z, NH * z);
  ctx.setTransform(z, 0, 0, z, W / 2 - cam.x * z, cam.gy);
}
function ozTint(cam) { const c = keyed(TINTKEYS, cam.x, 1)[0]; if (c === '#ffffff') return; ctx.setTransform(1, 0, 0, 1, 0, 0); ctx.globalCompositeOperation = 'multiply'; ctx.fillStyle = c; ctx.fillRect(0, 0, W, H); ctx.globalCompositeOperation = 'source-over'; }
