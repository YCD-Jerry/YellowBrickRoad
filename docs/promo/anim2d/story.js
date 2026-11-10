// The whole story in one take: timings, who stands where, what happens. Times are seconds from the start of the film.
'use strict';
const TOTAL = 80, T_OZ = 9.5, T_HOME = 71.6, T_CARD = 76.6;
// where Dorothy is along the road (time, x); between keys she walks at a steady pace with a short ease at each end
const GKEYS = [[11.7, 190], [13.1, 300], [14.2, 300], [16.5, 640], [19.6, 640], [23.4, 1235], [26.6, 1235], [30.0, 1640], [33.0, 1640], [44.5, 3400], [47.5, 3400], [51.5, 3960], [56.0, 3960], [59.5, 4600], [63.4, 4600], [66.8, 5200], [80, 5200]];
function trap(u, a = 0.12) { return u < a ? u * u / (2 * a * (1 - a)) : u > 1 - a ? 1 - (1 - u) * (1 - u) / (2 * a * (1 - a)) : (u - a / 2) / (1 - a); }
function gxAt(t) { if (t <= GKEYS[0][0]) return GKEYS[0][1]; let i = 0; while (i < GKEYS.length - 2 && t > GKEYS[i + 1][0]) i++; const a = GKEYS[i], b = GKEYS[i + 1]; return lerp(a[1], b[1], trap(clamp((t - a[0]) / (b[0] - a[0])))); }
const walking = t => Math.abs(gxAt(t + 0.02) - gxAt(t - 0.02)) > 0.6 ? 1 : 0;
function lin(keys, t) { if (t <= keys[0][0]) return keys[0][1]; let i = 0; while (i < keys.length - 2 && t > keys[i + 1][0]) i++; const a = keys[i], b = keys[i + 1]; return lerp(a[1], b[1], sst(a[0], b[0], t)); }
const LOOKK = [[9.5, 40], [14.2, 60], [19.6, 40], [26.6, 60], [30, 70], [33, 60], [41, 150], [44.5, 110], [47.5, 80], [51.5, 90], [56, 60], [59.5, 130], [63.4, 120], [66.8, 80], [72, 60]];
const ZOOMK = [[9.5, 1.05], [11.2, 1.25], [13, 2.185], [14.2, 2.07], [16.5, 1.955], [19.6, 2.07], [26.6, 2.012], [30, 1.84], [33, 1.955], [38, 1.955], [41, 1.25], [43, 1.35], [44.5, 1.667], [47.5, 1.84], [49.5, 1.35], [51.5, 1.61], [56, 1.84], [59.5, 1.61], [62.6, 1.12], [64.6, 1.667], [66.8, 1.84], [70, 1.955], [72, 1.725]];
function ozCam(t) { const z = lin(ZOOMK, t); return { x: gxAt(t) + lin(LOOKK, t), z, gy: 900 - 55 * z }; }
const at = (x, y, fn, sx = 1, sy = 1) => { ctx.save(); ctx.translate(x, y); ctx.scale(sx, sy); fn(); ctx.restore(); };
const shade = (x, y, rx) => { ctx.fillStyle = 'rgba(40,30,10,0.26)'; ctx.beginPath(); ctx.ellipse(x, y, rx, rx * 0.2, 0, 0, TAU); ctx.fill(); };
const pulse = (t, t0, d) => { const u = (t - t0) / d; return u > 0 && u < 1 ? Math.sin(u * Math.PI) : 0; };

// a turning sky: the cyclone from inside, and the silver shoes' three steps. k 0 = storm dark, 1 = bright
function drawWhirl(alpha, t, k, gold) {
  if (alpha <= 0) return; ctx.setTransform(1, 0, 0, 1, 0, 0); ctx.globalAlpha = alpha;
  const base = gold ? mix('#F6D98A', '#FFF8E4', k) : mix('#1A1D38', '#DCEBFA', k); ctx.fillStyle = base; ctx.fillRect(0, 0, W, H); ctx.lineCap = 'round';
  const cx = W / 2, cy = H * 0.5;
  for (let r = 0; r < 20; r++) { const u = r / 19, R = lerp(1250, 110, Math.pow(u, 0.8));
    for (let j = 0; j < 10; j++) { const th = t * (0.9 + 3.2 * u) + j * 0.63 + h2(71, r * 20 + j) * 2, len = 0.2 + 0.34 * h2(72, r * 20 + j), lite = j % 2; ctx.strokeStyle = rgba(gold ? (lite ? '#FFFFFF' : '#EDB84A') : mix(lite ? '#8E88B4' : '#0F1124', lite ? '#FFFFFF' : '#9CC0E8', k), 0.6); ctx.lineWidth = lerp(40, 7, u) * (0.5 + h2(73, r * 20 + j)); ctx.beginPath(); ctx.arc(cx, cy, R * (0.94 + 0.08 * h2(74, r * 20 + j)), th, th + len); ctx.stroke(); } }
  ctx.globalAlpha = 1;
}
function rainbowArc(a) { if (a <= 0) return; ctx.setTransform(1, 0, 0, 1, 0, 0); ['#E86A6A', '#F2A65A', '#F6DD72', '#7FC98A', '#6CA8E0', '#9A86D8'].forEach((c, i) => { ctx.strokeStyle = rgba(c, 0.5 * a); ctx.lineWidth = 16; ctx.beginPath(); ctx.arc(W * 0.5, 1250, 1000 - i * 16, Math.PI, TAU); ctx.stroke(); }); }

function drawOz(t) {
  S = 0; const cam = ozCam(t), gx = gxAt(t), mv = walking(t), dist = gx - 190;
  RAINBOWA = sst(10.0, 10.8, t) * (1 - sst(13.5, 15.5, t)) * 0.7;
  ozBackdrop(cam, t);
  // ---------- the house comes down; the Witch of the East's silver shoes ----------
  if (cam.x < 1200) {
    const fall = clamp((t - 9.6) / 1.2), hy = -52 - 1500 * (1 - fall * fall), hit = t - 10.8, sq = hit > 0 ? Math.exp(-hit * 5) * Math.sin(hit * 16) * 0.07 : 0;
    shade(160, -54, 190 * (0.4 + 0.6 * fall));
    if (hit > 0) { const sh = 1 - sst(12.4, 13.0, t); // two feet under the corner of the house
      for (const fy of [-58, -50]) { if (sh > 0.02) { ctx.save(); ctx.translate(318, fy); ctx.scale(sh, 1); for (let i = 0; i < 4; i++) { ctx.fillStyle = i % 2 ? '#F4F0E6' : '#C0392B'; ctx.fillRect(i * 7, -4, 7, 8); } ctx.restore(); } if (t < 13.0) silverShoe(318 + 28 * sh + 6, fy + 1, 0.95); } }
    at(150, hy, () => { ctx.rotate(lerp(0.2, -0.03, fall)); ctx.scale(1 + sq, 1 - sq); drawHouse(t, 0.5, sst(11.1, 11.5, t)); });
    if (hit > 0 && hit < 1.6) { for (let i = 0; i < 16; i++) { const a = Math.PI + (i / 15) * Math.PI, r = 150 + 230 * easeOut(hit / 1.3); ctx.fillStyle = rgba(i % 2 ? '#F4EBCB' : '#CFE8B0', 0.6 * (1 - clamp(hit / 1.4))); ctx.beginPath(); ctx.arc(150 + Math.cos(a) * r, -50 + Math.sin(a) * r * 0.22 - 20 * easeOut(hit), 24 + 16 * h2(700, i), 0, TAU); ctx.fill(); }
      for (let i = 0; i < 24; i++) { const a = hit * 5 + i; at(150 + (h2(701, i) - 0.5) * 520 + 40 * Math.sin(a * 0.6), -60 - 300 * easeOut(hit / 2.2) * h2(702, i) + 70 * hit * hit * 0.3, () => { ctx.rotate(a); ctx.fillStyle = ['#FFFFFF', '#F6A6C0', '#FFE27A', '#7DC257'][i % 4]; ctx.beginPath(); ctx.ellipse(0, 0, 7, 3, 0, 0, TAU); ctx.fill(); }); } }
    if (t > 13.0 && t < 13.45) { const u = (t - 13.0) / 0.45; for (const d of [0, 10]) silverShoe(lerp(346, gx + d - 4, u), lerp(-52, 10, u) - 90 * Math.sin(u * Math.PI), 0.95); }
  }
  // ---------- things that wait along the road ----------
  const scOn = t < 17.8, scJump = clamp((t - 17.8) / 0.8);
  if (cam.x < 1500) { limb(740, -55, 740, -352, 9, '#6A4C36', 1.4); limb(676, -276, 804, -276, 6, '#6A4C36', 1.4); if (scOn) at(740, -150, () => drawScarecrow({ t, pole: 1, wink: t > 16.9 && t < 17.45 ? 1 : 0, smile: 1 + sst(16.9, 17.6, t) })); }
  const tinX = Math.max(1300, gx - 140), tinFree = t > 25.2, rust = 1 - sst(24.4, 25.4, t), lionX = Math.max(1800, gx - 235 - 60 * sst(2150, 2230, gx) * (1 - sst(2570, 2640, gx)));
  const sleepK = sst(2150, 2230, gx) * (1 - sst(2570, 2640, gx));
  // Emerald City throne
  if (cam.x > 2700 && cam.x < 4200) { const talk = t > 45.0 && t < 47.2 ? 0.5 + 0.5 * Math.sin(t * 10) : 0; at(3560, -84, () => drawOzHead(t, talk), 1.12, 1.12);
    const b = sst(45.3, 45.7, t) * (1 - sst(47.1, 47.4, t)); if (b > 0) at(3410, -372, () => { ctx.scale(b, b); ctx.fillStyle = '#F4FFF4'; ctx.strokeStyle = '#1F6A48'; ctx.lineWidth = 3; ctx.beginPath(); ctx.ellipse(0, 0, 92, 66, 0, 0, TAU); ctx.fill(); ctx.stroke(); for (const [bx, by, br] of [[70, 62, 14], [96, 86, 8]]) { ctx.beginPath(); ctx.arc(bx, by, br, 0, TAU); ctx.fill(); ctx.stroke(); }
      ctx.fillStyle = '#2A2028'; ctx.beginPath(); ctx.moveTo(-36, 40); ctx.lineTo(-10, -8); ctx.lineTo(16, 40); ctx.fill(); ctx.beginPath(); ctx.arc(-10, -12, 13, 0, TAU); ctx.fill(); ctx.beginPath(); ctx.ellipse(-10, -22, 26, 5, 0, 0, TAU); ctx.fill(); ctx.beginPath(); ctx.moveTo(-22, -24); ctx.lineTo(-10, -56); ctx.lineTo(2, -24); ctx.fill(); limb(22, 36, 44, -30, 3, '#2A2028', 0); ctx.beginPath(); ctx.moveTo(34, -2); ctx.lineTo(44, -34); ctx.lineTo(54, -2); ctx.fill(); }); }
  // the West: monkeys overhead, the Witch, a bucket of water
  if (cam.x > 3500 && cam.x < 4700) {
    for (let i = 0; i < 6; i++) { const u = (t - 48.6 - i * 0.22) / 3.2; if (u > 0 && u < 1) at(cam.x + 760 - 1600 * u, -470 + 90 * h2(1600, i) + 30 * Math.sin(t * 2 + i), () => drawMonkey(t, i), -1.5, 1.5); }
    const melt = sst(53.45, 55.1, t), rage = sst(51.2, 51.8, t) * (1 - sst(53.2, 53.5, t));
    shade(4125, -42, 34 * (1 - melt)); at(4125, -44, () => drawWitch({ t, rage, melt }), -1, 1);
    if (melt > 0 && melt < 1) for (let i = 0; i < 9; i++) { const u = (t * 0.9 + i / 9) % 1; ctx.fillStyle = rgba('#F4F4F8', 0.5 * (1 - u) * (1 - melt * 0.5)); ctx.beginPath(); ctx.arc(4125 + (h2(1610, i) - 0.5) * 70 + 10 * Math.sin(t * 3 + i), -60 - u * 190, 9 + 14 * u, 0, TAU); ctx.fill(); }
    if (t < 52.5) bucket(3998, -6, 0);
    if (t > 53.0 && t < 53.6) for (let i = 0; i < 14; i++) { const u = clamp((t - 53.0 - i * 0.012) / 0.38); if (u <= 0 || u >= 1) continue; ctx.fillStyle = rgba(i % 2 ? '#7CC4F2' : '#C8ECFF', 0.9); ctx.beginPath(); ctx.arc(lerp(gx + 40, 4122, u) + 6 * h2(1611, i), lerp(-96, -112, u) - 46 * Math.sin(u * Math.PI) + 8 * h2(1612, i), 5 + 4 * h2(1613, i), 0, TAU); ctx.fill(); }
    if (t > 53.35 && t < 53.9) for (let i = 0; i < 12; i++) { const u = (t - 53.35) / 0.55, a = -Math.PI * (i / 11); ctx.fillStyle = rgba('#C8ECFF', 1 - u); ctx.beginPath(); ctx.arc(4122 + Math.cos(a) * 60 * u, -110 + Math.sin(a) * 60 * u + 60 * u * u, 4, 0, TAU); ctx.fill(); }
  }
  // the terrace: a screen, a little old man, a balloon
  if (cam.x > 4000 && cam.x < 5500) {
    const wzX = lerp(4764, 4860, sst(62.2, 62.8, t)), aboard = t > 62.8, up = easeIn((t - 63.0) / 3.4), bx = 4860 + 90 * up, by = -34 - 760 * up;
    if (up < 0.05) limb(4830, -40, bx - 14, by - 40, 1.6, '#6A5A3A', 0); at(bx, by, () => drawBalloon(t, aboard ? 1 : -1), 1.35, 1.35);
    if (!aboard) { shade(wzX, -4, 24); at(wzX, -6, () => drawWizard({ t, phase: (wzX - 4764) / 14, move: t > 62.2 ? 1 : 0, startled: pulse(t, 60.2, 0.9), wave: sst(60.7, 61.0, t) * (1 - sst(62.0, 62.3, t)) * 0.45 })); }
    const fallK = easeIn((t - 59.8) / 0.5); at(4706, -6, () => { ctx.rotate(fallK * 1.5); for (let i = 0; i < 3; i++) { ctx.beginPath(); ctx.rect(-6 + i * 34, -170, 34, 170); inked(i % 2 ? '#3F9A6A' : '#57B886', 1.4); ctx.strokeStyle = '#F2C94C'; ctx.lineWidth = 2; ctx.strokeRect(i * 34, -160, 22, 150); } });
  }
  // Glinda
  if (cam.x > 4700) { at(5362, -62, () => drawGlinda({ t, wave: sst(67.0, 67.5, t) * (1 - sst(68.6, 69.2, t)) }), -1, 1); }

  // ---------- the travellers, back to front ----------
  const cheer = pulse(t, 55.2, 0.4) + pulse(t, 55.65, 0.4), hop = x => -14 * cheer;
  // Lion
  if (t > 29.5 && cam.x < 6000) {
    const leap = clamp((t - 29.5) / 0.5), lx = t < 30 ? lerp(1975, 1800, leap) : lionX, ly = -6 - (t < 30 ? 110 * Math.sin(leap * Math.PI) + 60 * (1 - leap) : 0);
    const follow = lionX > 1800.5, face = follow || t > 33.2 ? 1 : -1, roar = t < 33 ? sst(29.7, 30.0, t) * (1 - sst(30.9, 31.1, t)) : Math.max(pulse(t, 62.4, 0.9), sleepK * (0.5 + 0.5 * Math.sin(t * 2.2)) * 0.9);
    const sad = t < 34 ? sst(31.15, 31.4, t) * (1 - sst(32.4, 32.9, t)) : Math.max(sst(44.6, 45.2, t) * (1 - sst(47.2, 47.6, t)) * 0.7, sst(68.0, 68.6, t) * 0.8);
    shade(lx, ly < -8 ? 0 : 2, 70); at(lx + (roar > 0.5 && t < 33 ? Math.sin(t * 40) * 2 : 0), ly + hop(), () => drawLion({ t, phase: (lionX - 1800) / 30, move: follow ? mv : 0, roar, sad }), face, 1);
    if (t > 61.8 && t < 62.4) { const u = (t - 61.8) / 0.6; bottleIcon(lerp(4790, lx + 70, u), lerp(-110, -120, u) - 50 * Math.sin(u * Math.PI), 1.2); }
  }
  // Tin Woodman
  if (cam.x > 500) {
    const follow = tinX > 1300.5, axeUp = 1 - sst(25.2, 26.0, t), carry = sleepK, tx2 = lerp(tinX, gx + 62, carry), wave = sst(68.2, 68.6, t);
    shade(tx2, 4, 30); at(tx2, 2 + hop(), () => drawTin({ t, rust, happy: tinFree ? 1 : 0, phase: (tinX - 1300) / 24, move: follow ? mv : 0, arms: axeUp > 0.01 ? [{ a: 0.15, b: 0.2 }, { a: 2.5 * axeUp + 0.2, b: 0.3 }] : wave > 0 ? [{ a: 2.6 * wave + Math.sin(t * 8) * 0.25, b: 0.3 }, { a: 0.2, b: 0.3 }] : carry > 0.5 ? [{ a: 1.2, b: 0.2 }, { a: 1.3, b: 0.2 }] : null, axe: carry < 0.5 }));
    if (t > 24.4 && t < 25.6) for (let i = 0; i < 5; i++) sparkle(1300 + (h2(1620, i) - 0.5) * 50, -40 - 150 * h2(1621, i), 9 * pulse(t, 24.4 + i * 0.16, 0.5), 1);
    if (t > 61.3 && t < 61.9) { const u = (t - 61.3) / 0.6; heartIcon(lerp(4790, tx2 + 4, u), lerp(-110, -112, u) - 50 * Math.sin(u * Math.PI), 1.1); } else if (t >= 61.9) heartIcon(tx2 + 5, -110 + hop(), 0.55);
  }
  // Scarecrow, once he is down from the pole
  if (!scOn) {
    const land = [gx - 72, 6], sx = t < 18.6 ? lerp(740, land[0], scJump) : lerp(gx - 72, gx - 52, sleepK), sy = t < 18.6 ? lerp(-150, land[1], scJump) - 70 * Math.sin(scJump * Math.PI) : 6;
    shade(sx, 8, 30); at(sx, sy + hop(), () => drawScarecrow({ t, phase: t < 19.6 ? Math.sin(t * 9) * 0.5 : (gx - 640) / 26 + 1, move: t < 18.6 ? 0 : t < 19.6 ? 0.25 : mv, smile: 1.3 }));
    if (t > 60.8 && t < 61.7) for (let i = 0; i < 7; i++) { const a = i * 0.9 + t * 3; sparkle(sx + 2 + Math.cos(a) * 34, sy - 160 + Math.sin(a) * 26, 10 * pulse(t, 60.8 + i * 0.05, 0.7), 1, '#FFF2A8'); }
  }
  // Dorothy
  if (t > 11.7) {
    const oz = t > 13.55, appear = sst(11.7, 11.9, t), stepDown = sst(11.75, 12.4, t), rise = easeIn((t - 70.0) / 1.5), click = pulse(t, 68.6, 0.25) + pulse(t, 69.1, 0.25) + pulse(t, 69.6, 0.25);
    const alarm = Math.max(pulse(t, 16.6, 0.8), pulse(t, 29.7, 1.3), pulse(t, 44.8, 1.6) * 0.8, pulse(t, 51.4, 1.4), pulse(t, 63.0, 1.2));
    const reach = Math.max(sst(17.6, 17.8, t) * (1 - sst(18.3, 18.6, t)), sst(23.6, 23.9, t) * (1 - sst(25.2, 25.5, t)), pulse(t, 30.9, 0.45), sst(52.4, 52.7, t) * (1 - sst(53.4, 53.7, t)), pulse(t, 63.0, 1.4));
    const hold = t > 23.6 && t < 25.5 ? (x, y) => { oilCan(x + 5, y - 5); if (t > 24.0 && t < 25.1) for (let i = 0; i < 3; i++) { const u = (t * 2.2 + i / 3) % 1; ctx.fillStyle = '#E9C96A'; ctx.beginPath(); ctx.arc(x + 22 + 30 * u, y - 15 + 46 * u * u, 2.2, 0, TAU); ctx.fill(); } } : t > 52.4 && t < 53.7 ? (x, y) => bucket(x + 2, y - 4, t > 53.0 ? 1.3 : 0) : null;
    const dy = lerp(-48, 14, stepDown) - 8 * click - 300 * rise + hop();
    if (sleepK > 0.5) { ctx.save(); ctx.translate(gx - 62, -84 + Math.sin(dist / 22) * 3); ctx.rotate(Math.PI / 2 - 0.08); ctx.scale(-1, 1); drawDorothy({ t, outfit: 'oz', sleep: 1 }); ctx.restore(); at(gx + 6, -112 + Math.sin(dist / 22) * 3, () => { ctx.rotate(0.1); drawToto({ t: 0, phase: 0 }); }, 0.9, 0.9); }
    else { if (rise < 0.05) shade(gx - 4, 16, 30); ctx.save(); ctx.globalAlpha = appear * (1 - sst(71.2, 71.5, t)); ctx.translate(gx, dy); ctx.scale(rise > 0 ? Math.cos((t - 70) * 7) : 1, 1);
      drawDorothy({ t, outfit: oz ? 'oz' : 'kansas', basket: oz, phase: dist / 22, move: mv * (1 - sleepK), joy: alarm > 0.3 ? 0 : (t > 11.9 && t < 14.2) || (t > 17.4 && t < 19.6) || (t > 25.4 && t < 26.6) || (t > 55 && t < 56) || t > 67.5 ? 1 : 0, alarm, reach, hold, sleep: sleepK }); ctx.restore(); }
    // the shoes arrive in a ring of light; later, three clicks of the heels
    for (let i = 0; i < 10; i++) { const a = i * 0.63 + t * 5; sparkle(gx + Math.cos(a) * 42, dy - 70 + Math.sin(a) * 80, 12 * pulse(t, 13.3 + i * 0.02, 0.6), 1, '#FFFFFF'); }
    if (t > 67.3 && t < 71.4) for (let i = 0; i < 12; i++) { const a = i * 0.52 + t * 6, rr = 20 + 26 * rise; sparkle(gx + 4 + Math.cos(a) * rr * (1.2 + i * 0.12), dy - 4 - i * 13 * (0.3 + rise) + Math.sin(a) * 6, 5 + 6 * (click + rise), 0.95, i % 2 ? '#FFFFFF' : '#FFF2A8'); }
    if (pulse(t, 31.05, 0.3) > 0) for (let i = 0; i < 6; i++) sparkle(1722 + Math.cos(i) * 22 * pulse(t, 31.05, 0.3), -92 + Math.sin(i) * 22 * pulse(t, 31.05, 0.3), 8, 1, '#FFE27A');
  }
  // Toto
  if (t > 11.5 && sleepK <= 0.5) {
    const out = clamp((t - 11.5) / 0.7); let tx = t < 12.2 ? lerp(191, 392, out) : Math.max(392, gx + 78), ty = t < 12.2 ? lerp(-48, 22, sst(0, 0.5, out)) : 22, moving = t < 12.2 ? 1 : (gx + 78 > 392.5 ? mv : 0);
    const dash = pulse(t, 59.55, 0.7); tx += 100 * dash; tx -= 46 * sst(29.4, 29.8, t) * (1 - sst(32.8, 33.2, t));
    const bark = Math.max(pulse(t, 16.65, 0.3), pulse(t, 30.2, 0.3), pulse(t, 30.6, 0.3), pulse(t, 51.6, 0.3), pulse(t, 52.0, 0.3)), held = sst(68.2, 68.5, t), rise = easeIn((t - 70.0) / 1.5);
    const hx = lerp(tx, gx + 20, held), hy = lerp(ty, -62, held) - 8 * (pulse(t, 68.6, 0.25) + pulse(t, 69.1, 0.25) + pulse(t, 69.6, 0.25)) - 300 * rise + hop();
    if (held < 0.5) shade(tx - 4, 24, 30); ctx.save(); ctx.globalAlpha = 1 - sst(71.2, 71.5, t); ctx.translate(hx, hy); ctx.scale(lerp(1.15, 0.85, held), lerp(1.15, 0.85, held)); drawToto({ t, phase: tx / 9, move: moving || dash > 0.1 ? 1 : 0, happy: bark > 0.2 ? 0 : 1, bark }); ctx.restore();
  }
  ozTint(cam);
}

// ---------- end card: the only words in the film ----------
function drawCard(a) {
  if (a <= 0) return; ctx.setTransform(1, 0, 0, 1, 0, 0); ctx.fillStyle = rgba('#FFF6E0', 0.9 * a); ctx.fillRect(0, 0, W, H); ctx.globalAlpha = a; ctx.textAlign = 'center'; ctx.textBaseline = 'alphabetic';
  bricks(W / 2 - 330, W / 2 + 330, 572, 590, 77, 30);
  ctx.fillStyle = '#2B2620'; ctx.font = '128px "YBR Kai"'; ctx.fillText('绿野仙踪', W / 2, 440);
  ctx.font = 'italic 46px "YBR Fell"'; ctx.fillText('The Wonderful Wizard of Oz', W / 2, 530);
  ctx.font = '50px "YBR Bask"'; ctx.fillStyle = '#B07A12'; ctx.fillText('wizofoz.cc', W / 2, 700);
  ctx.fillStyle = '#4A4238'; ctx.font = '44px "YBR Kai"'; ctx.fillText('雷霆俊叶  @leitingjunye      Jerry  @ycdjry', W / 2, 790);
  ctx.globalAlpha = 1;
}
