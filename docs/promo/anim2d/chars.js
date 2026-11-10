// Rigs. All face +x, origin at the feet, y up is negative. Outlined flat shapes, big heads, simple eyes.
'use strict';
function limb(x1, y1, x2, y2, w, col, ol = 1.2) { ctx.lineCap = 'round'; if (ol) { ctx.strokeStyle = dim(OL, 0.3); ctx.lineWidth = w + ol * 2; ctx.beginPath(); ctx.moveTo(x1, y1); ctx.lineTo(x2, y2); ctx.stroke(); } ctx.strokeStyle = col; ctx.lineWidth = w; ctx.beginPath(); ctx.moveTo(x1, y1); ctx.lineTo(x2, y2); ctx.stroke(); }
function inked(fill, lw = 1.3) { ctx.fillStyle = fill; ctx.fill(); if (lw) { ctx.strokeStyle = dim(OL, 0.3); ctx.lineWidth = lw; ctx.lineJoin = 'round'; ctx.stroke(); } }
const blinkAt = (t, off = 0) => { const u = (t + off) % 2.7; return u < 0.12 ? Math.sin(u / 0.12 * Math.PI) : 0; };

// ---------- Dorothy ----------
// outfit 'kansas': rose calico, cream apron, brown boots, hair tied at the nape. 'oz': blue-and-white gingham, pink sunbonnet, silver shoes.
function drawDorothy(o) {
  const { phase = 0, run = 0, move = 0, wind = 0, look = 1, t = 0, alarm = 0, joy = 0, outfit = 'kansas', basket = false, sleep = 0, reach = 0, hold = null, noShoes = false } = o, K = 0.8, oz = outfit === 'oz';
  const skin = dim('#F6CDAA', K), skinSh = dim('#E0A688', K), hair = dim('#7E472F', K), hairDk = dim('#5A3122', K), hairLt = dim('#A96B47', K);
  const dress = dim(oz ? '#6F9EDD' : '#CC848C', K), dressSh = dim(oz ? '#4E7BC0' : '#A1606D', K), dressLt = dim(oz ? '#FFFFFF' : '#E8AFAE', K);
  const apron = dim(oz ? '#FFFFFF' : '#F4E8D2', K), apronSh = dim(oz ? '#D7E2F2' : '#D2C0A4', K), sock = dim(oz ? '#FAFAFA' : '#EFDCC2', K), shoe = dim(oz ? '#C9D3DE' : '#5B3A28', K);
  const sw = Math.sin(phase), amp = lerp(0.46, 0.9, run) * move, bob = -Math.abs(Math.cos(phase)) * lerp(2.5, 6.5, run) * move, lean = lerp(0.03, 0.2, run) * move + wind * 0.05 * (1 - run);
  ctx.save(); ctx.translate(0, bob); ctx.rotate(lean); ctx.lineJoin = 'round';
  const leg = s => {
    const a = s * sw * amp, lift = Math.max(0, -s * Math.cos(phase)) * lerp(0.55, 1.3, run) * move, kx = Math.sin(a) * 27, ky = -58 + Math.cos(a) * 27, fa = a - lift, fx = kx + Math.sin(fa) * 29, fy = ky + Math.cos(fa) * 29;
    limb(kx, ky, fx, fy - 5, 7.5, s < 0 ? dim('#D9C6AC', K) : sock);
    if (oz && noShoes) { ctx.beginPath(); ctx.ellipse(fx + 3, fy - 3, 7, 3.6, 0, 0, TAU); inked(sock, 1.1); }
    else if (oz) { ctx.save(); ctx.translate(fx, fy - 3); ctx.rotate(-fa * 0.6); ctx.beginPath(); ctx.moveTo(-6, -4); ctx.quadraticCurveTo(4, -6, 12, -1); ctx.quadraticCurveTo(13, 3, 8, 3.4); ctx.lineTo(-6, 3.4); ctx.closePath(); inked(shoe, 1.6); ctx.fillStyle = rgba('#FFFFFF', 0.9); ctx.beginPath(); ctx.ellipse(5, -2, 3.4, 1.1, 0.2, 0, TAU); ctx.fill(); ctx.fillStyle = dim('#6B7684', K); ctx.fillRect(-6, 2.6, 5, 2.6); ctx.restore(); }
    else { limb(fx, fy - 12, fx, fy - 4, 8.5, shoe, 1.6); ctx.save(); ctx.translate(fx, fy - 3); ctx.rotate(-fa * 0.6); ctx.beginPath(); ctx.ellipse(4, 0, 8.5, 4.6, 0, 0, TAU); inked(shoe, 1.6); ctx.restore(); }
  };
  const arm = s => {
    let a = -s * sw * amp * lerp(0.75, 1.2, run), bend = lerp(0.3, 1.35, run); if (basket && s > 0) { a = 0.25; bend = 1.2; } if (s > 0 && reach > 0) { a = lerp(a, 1.3, reach); bend = lerp(bend, 0.2, reach); }
    const ex = 1 + Math.sin(a) * 17, ey = -100 + Math.cos(a) * 17, hx = ex + Math.sin(a + bend) * 17, hy = ey + Math.cos(a + bend) * 17;
    limb(ex, ey, hx, hy, 6, s < 0 ? skinSh : skin); ctx.beginPath(); ctx.arc(hx, hy, 4.2, 0, TAU); inked(s < 0 ? skinSh : skin, 1.2); if (s > 0 && hold) hold(hx, hy);
    limb(1, -100, lerp(1, ex, 0.75), lerp(-100, ey, 0.75), 10.5, s < 0 ? dressSh : (oz ? apron : dress));
    if (basket && s > 0 && !reach) { ctx.strokeStyle = dim('#8A5A2E', K); ctx.lineWidth = 2.2; ctx.beginPath(); ctx.arc(hx + 1, hy + 9, 9, Math.PI, 0); ctx.stroke(); ctx.beginPath(); ctx.moveTo(hx - 10, hy + 9); ctx.lineTo(hx + 12, hy + 9); ctx.lineTo(hx + 9, hy + 22); ctx.lineTo(hx - 7, hy + 22); ctx.closePath(); inked(dim('#C08A4A', K), 1.6); ctx.strokeStyle = dim('#8A5A2E', K); ctx.lineWidth = 1; ctx.beginPath(); for (let i = 1; i < 4; i++) { ctx.moveTo(hx - 9, hy + 9 + i * 3.4); ctx.lineTo(hx + 11, hy + 9 + i * 3.4); } ctx.stroke(); ctx.fillStyle = dim('#F6F1E4', K); ctx.beginPath(); ctx.ellipse(hx + 1, hy + 9, 10, 3, 0, Math.PI, 0); ctx.fill(); }
  };
  leg(-1); leg(1); arm(-1);
  // skirt: a bell that swings with the stride and streams with the wind (wind blows toward +x)
  const flut = Math.sin(t * 9 + 1) * 3 * wind, back = -27 - sw * 6 * move + wind * 5, front = 25 - sw * 6 * move + wind * 19 + flut, hemY = -33;
  const skirt = () => { ctx.beginPath(); ctx.moveTo(-11, -80); ctx.quadraticCurveTo(-21, -58, back, hemY); ctx.quadraticCurveTo((back + front) / 2, hemY + 8 + wind * 3, front, hemY - 2 - wind * 5); ctx.quadraticCurveTo(21 + wind * 8, -60, 12, -80); ctx.closePath(); };
  skirt(); inked(dress);
  ctx.save(); skirt(); ctx.clip();
  ctx.fillStyle = dressSh; ctx.beginPath(); ctx.moveTo(-13, -82); ctx.quadraticCurveTo(-11, -56, back + 14, -22); ctx.lineTo(back - 12, -22); ctx.lineTo(-30, -82); ctx.fill(); ctx.fillRect(-60, hemY - 2, 160, 14);
  if (oz) { ctx.strokeStyle = rgba('#FFFFFF', 0.62); ctx.lineWidth = 2.2; ctx.beginPath(); for (let i = -6; i < 14; i++) { ctx.moveTo(-40 + i * 7 + wind * 3, -84); ctx.lineTo(-48 + i * 9.5 + wind * 9, -20); } for (let j = 0; j < 8; j++) { ctx.moveTo(-50, -76 + j * 7); ctx.quadraticCurveTo(0, -72 + j * 7, 60, -77 + j * 7); } ctx.stroke(); }
  else { ctx.fillStyle = dressLt; for (let i = 0; i < 46; i++) { ctx.beginPath(); ctx.arc(-40 + 100 * h2(61, i) + wind * 8 * h2(63, i), -80 + 56 * h2(62, i), 1.3, 0, TAU); ctx.fill(); } }
  ctx.restore();
  if (!oz) { ctx.beginPath(); ctx.moveTo(1, -80); ctx.quadraticCurveTo(3, -58, front - 20, hemY - 5); ctx.quadraticCurveTo(front - 8, hemY - 1, front - 2, hemY - 8 - wind * 5); ctx.quadraticCurveTo(21 + wind * 8, -60, 12, -80); ctx.closePath(); inked(apron, 1.4); }
  // bodice
  ctx.beginPath(); ctx.moveTo(-11, -80); ctx.quadraticCurveTo(-14, -94, -9, -105); ctx.lineTo(9, -106); ctx.quadraticCurveTo(14, -92, 12, -80); ctx.closePath(); inked(dress);
  if (oz) { ctx.fillStyle = rgba('#FFFFFF', 0.6); for (let i = 0; i < 4; i++) ctx.fillRect(-10 + i * 6, -104, 2, 24); for (let j = 0; j < 4; j++) ctx.fillRect(-12, -101 + j * 6, 24, 2); }
  else { ctx.beginPath(); ctx.moveTo(3, -80); ctx.lineTo(4, -99); ctx.lineTo(11, -98); ctx.quadraticCurveTo(13, -90, 12, -80); ctx.closePath(); inked(apron, 1.2); }
  limb(-11, -80, 12, -80, 3.2, oz ? dim('#3F68B0', K) : apron, 0);
  if (!oz) { ctx.strokeStyle = apron; ctx.lineWidth = 3; ctx.beginPath(); ctx.moveTo(-11, -80); ctx.quadraticCurveTo(-21 + wind * 6, -78, -19 + wind * 10, -67 + flut); ctx.moveTo(-11, -80); ctx.quadraticCurveTo(-19, -86, -21 + wind * 8, -76 - flut); ctx.stroke(); }
  ctx.beginPath(); ctx.ellipse(0, -105, 9.5, 3.6, 0, 0, TAU); inked(dim('#FBF4E6', K), 1.2);
  limb(0, -105, 2, -110, 7, skinSh, 0);
  // head
  ctx.save(); ctx.translate(2.5, -124); ctx.rotate(-lean * 0.7 + (look < 0 ? -0.08 : 0) - 0.05 * alarm); ctx.scale(look * 0.84, 0.84); const wl = wind * look, R = 22;
  for (let i = 0; i < 6; i++) { const w = wl * (13 + 4 * i) + Math.sin(t * 7 + i * 1.3) * 3 * wl; limb(-14, 12, -17 + w * 0.6, 22 + i * 2, 0.1, hair, 0); ctx.strokeStyle = i % 2 ? hair : hairDk; ctx.lineWidth = 7.5 - i * 0.6; ctx.beginPath(); ctx.moveTo(-14, 11); ctx.bezierCurveTo(-21 + w * 0.3, 18 + i, -13 + w * 0.8, 26 + i * 2, -16 + w * 1.25, 32 + i * 3 - wind * 8); ctx.stroke(); }
  ctx.beginPath(); ctx.arc(0, 0, R, 0, TAU); inked(skin);
  ctx.beginPath(); ctx.arc(-13, 4, 4.5, 0, TAU); inked(skinSh, 1.4);
  ctx.fillStyle = rgba('#EE8F86', 0.5); ctx.beginPath(); ctx.ellipse(3.5, 8.5, 5.2, 3.6, 0, 0, TAU); ctx.fill();
  // eyes: large, matte, one soft highlight
  const bl = Math.max(blinkAt(t), sleep), ey = (x, rx, ry) => { ctx.save(); ctx.translate(x, -0.5); ctx.scale(1, Math.max(0.12, (1 - bl) * (1 + 0.14 * alarm))); ctx.fillStyle = dim('#3C2318', 0.5); ctx.beginPath(); ctx.ellipse(0, 0, rx, ry, 0, 0, TAU); ctx.fill(); ctx.fillStyle = dim('#7A4A30', 0.5); ctx.beginPath(); ctx.ellipse(0, ry * 0.35, rx * 0.7, ry * 0.5, 0, 0, Math.PI); ctx.fill(); ctx.fillStyle = '#FFFFFF'; ctx.beginPath(); ctx.arc(-rx * 0.28, -ry * 0.38, rx * 0.34, 0, TAU); ctx.fill(); ctx.restore(); };
  ey(7.6, 2.5, 3.7); ey(16, 1.9, 3.3);
  ctx.strokeStyle = hairDk; ctx.lineWidth = 1.7; ctx.lineCap = 'round'; ctx.beginPath(); ctx.moveTo(2.5, -9.5 - 2.4 * alarm); ctx.quadraticCurveTo(7, -11.5 - 3 * alarm, 11, -9.6 - 1.6 * alarm); ctx.moveTo(14.5, -9.6 - 2 * alarm); ctx.quadraticCurveTo(17, -10.8 - 2.6 * alarm, 19.4, -8.8 - alarm); ctx.stroke();
  ctx.strokeStyle = skinSh; ctx.lineWidth = 1.5; ctx.beginPath(); ctx.moveTo(13, 4.5); ctx.quadraticCurveTo(15.2, 6.4, 13.4, 7.2); ctx.stroke();
  if (alarm > 0.5) { ctx.beginPath(); ctx.ellipse(11.6, 13.2, 2.2, 2.9, 0, 0, TAU); inked(dim('#8E3B3F', 0.5), 1.2); }
  else if (joy > 0.5) { ctx.beginPath(); ctx.moveTo(6.8, 11.4); ctx.quadraticCurveTo(11.5, 12.6, 16, 10.8); ctx.quadraticCurveTo(12, 18.5, 6.8, 11.4); ctx.closePath(); inked(dim('#8E3B3F', 0.5), 1.2); }
  else { ctx.strokeStyle = dim('#8E3B3F', 0.5); ctx.lineWidth = 1.5; ctx.beginPath(); ctx.moveTo(7.6, 11.8); ctx.quadraticCurveTo(11.6, 14.6, 15.4, 11.2); ctx.stroke(); }
  // hair: side-swept fringe, covers the crown and the back
  ctx.beginPath(); ctx.arc(0, 0, R + 1.6, -0.62, -Math.PI - 0.72, true); ctx.quadraticCurveTo(-13, 6, -8, -4); ctx.quadraticCurveTo(-3, -12, 8, -14.5); ctx.quadraticCurveTo(15, -15, 19.5, -12.8); ctx.closePath(); inked(hair);
  ctx.strokeStyle = hairLt; ctx.lineWidth = 1.7; ctx.beginPath(); for (let i = 0; i < 5; i++) { ctx.moveTo(8 - i * 5, -20 + i * 0.7); ctx.quadraticCurveTo(-8 - i * 2.5, -14 + i * 2, -15 - i * 0.8, 0 + i * 2.4); } ctx.stroke();
  if (oz) {
    // pink sunbonnet: crown over the back of the head, a brim that frames the face, ribbon under the chin
    const pk = dim('#F2A3B7', K), pkD = dim('#D97C97', K), pkL = dim('#FBC7D3', K);
    ctx.beginPath(); ctx.arc(-3, -1, R + 5, -0.9, -Math.PI - 0.55, true); ctx.quadraticCurveTo(-12, 8, -6, -4); ctx.quadraticCurveTo(0, -14, 9, -18); ctx.closePath(); inked(pk);
    ctx.strokeStyle = pkD; ctx.lineWidth = 1.4; ctx.beginPath(); for (let i = 0; i < 4; i++) { ctx.moveTo(-6 - i * 5, -22 + i * 3); ctx.quadraticCurveTo(-14 - i * 3, -8 + i * 2, -12 - i * 2, 8 + i); } ctx.stroke();
    ctx.beginPath(); ctx.moveTo(-9, 10); ctx.quadraticCurveTo(-12, -14, 6, -24); ctx.quadraticCurveTo(20, -29, 28, -17); ctx.quadraticCurveTo(15, -19, 5, -12); ctx.quadraticCurveTo(-4, -4, -3, 12); ctx.closePath(); inked(pkL);
    ctx.strokeStyle = pkD; ctx.lineWidth = 2.4; ctx.beginPath(); ctx.moveTo(-6, 11); ctx.quadraticCurveTo(0, 21, 9, 21); ctx.stroke(); ctx.beginPath(); ctx.ellipse(8, 23, 4.5, 2.4, 0.5, 0, TAU); ctx.ellipse(12, 20, 4.5, 2.4, -0.7, 0, TAU); inked(pk, 1.2);
  } else {
    ctx.strokeStyle = hair; ctx.lineWidth = 3; ctx.beginPath(); ctx.moveTo(13, -15); ctx.quadraticCurveTo(19 + wl * 3, -9, 18 + wl * 7, -3); ctx.stroke();
    ctx.beginPath(); ctx.arc(-15, 12, 3.6, 0, TAU); inked(dim('#EDE0C4', K), 1.2); ctx.strokeStyle = dim('#EDE0C4', K); ctx.lineWidth = 2.2; ctx.beginPath(); ctx.moveTo(-15, 12); ctx.lineTo(-19 + wl * 4, 20); ctx.moveTo(-15, 12); ctx.lineTo(-13 + wl * 4, 21); ctx.stroke();
  }
  ctx.restore();
  arm(1);
  ctx.restore();
}

// ---------- Toto: small black dog, long silky hair ----------
function drawToto(o) {
  const { phase = 0, wind = 0, t = 0, bark = 0, move = 0, happy = 0 } = o, fur = dim('#201E27', 0.5), furLt = dim('#4A4558', 0.5), rim = rgba('#D9B48A', 0.55 * (1 - S));
  ctx.save(); ctx.lineCap = 'round'; const hop = -Math.abs(Math.sin(phase)) * 4 * move - bark * 7; ctx.translate(0, hop);
  for (let i = 0; i < 4; i++) { const bx = i < 2 ? -15 + i * 5 : 13 + (i - 2) * 5, a = Math.sin(phase + (i % 2 ? Math.PI : 0) + (i < 2 ? 0.6 : 0)) * 0.8 * move; limb(bx, -16, bx + Math.sin(a) * 15, -16 + Math.cos(a) * 15 - hop * 0.6, 7, i % 2 ? fur : dim('#16141C', 0.5), 0); }
  ctx.strokeStyle = fur; ctx.lineWidth = 5; for (let i = 0; i < 7; i++) { const a = -2.3 + i * 0.2 + Math.sin(t * 11 + i) * (0.14 + 0.2 * happy) + wind * 0.5; ctx.beginPath(); ctx.moveTo(-24, -27); ctx.quadraticCurveTo(-30 + Math.cos(a) * 10, -40, -24 + Math.cos(a) * 27, -27 + Math.sin(a) * 27); ctx.stroke(); }
  ctx.fillStyle = fur; ctx.beginPath(); ctx.ellipse(0, -25, 27, 15, 0, 0, TAU); ctx.fill();
  ctx.lineWidth = 3.2; ctx.beginPath(); for (let i = 0; i < 26; i++) { const x = -25 + i * 2, L = 9 + 7 * h2(31, i), w = wind * (4 + 6 * h2(32, i)) + Math.sin(t * 9 + i) * 1.5 * wind; ctx.moveTo(x, -20 - 4 * h2(33, i)); ctx.lineTo(x + 2 + w, -20 + L - wind * 3); } ctx.stroke();
  ctx.strokeStyle = rim; ctx.lineWidth = 1.6; ctx.beginPath(); ctx.ellipse(0, -25, 26, 14.4, 0, -2.6, -0.7); ctx.stroke();
  ctx.save(); ctx.translate(25, -40); ctx.rotate(-bark * 0.5 - 0.12 * happy);
  ctx.fillStyle = fur; ctx.beginPath(); ctx.arc(0, 0, 15.5, 0, TAU); ctx.fill(); ctx.beginPath(); ctx.ellipse(14, 5, 10, 7, 0.15, 0, TAU); ctx.fill();
  ctx.strokeStyle = rim; ctx.lineWidth = 1.6; ctx.beginPath(); ctx.arc(0, 0, 15, -2.4, -0.5); ctx.stroke();
  if (bark > 0.3 || happy > 0.5) { ctx.fillStyle = dim('#D8666A', 0.5); ctx.beginPath(); ctx.ellipse(16, 11, 4.6, 3.6 * Math.max(bark, happy * 0.9), 0.2, 0, TAU); ctx.fill(); }
  ctx.strokeStyle = fur; ctx.lineWidth = 9; ctx.beginPath(); ctx.moveTo(-6, -7); ctx.quadraticCurveTo(-15 - wind * 4, 4, -10 - wind * 6 + Math.sin(phase) * 2 * move, 16); ctx.stroke();
  ctx.lineWidth = 2.8; ctx.beginPath(); for (let i = 0; i < 6; i++) { ctx.moveTo(4 + i * 3, 9); ctx.lineTo(5 + i * 3 + wind * 3, 16 + 3 * h2(34, i)); } ctx.stroke();
  ctx.fillStyle = '#0A0A0E'; ctx.beginPath(); ctx.ellipse(23, 3, 3.2, 2.6, 0, 0, TAU); ctx.fill();
  ctx.fillStyle = dim('#F3EEE6', 0.4); ctx.beginPath(); ctx.arc(7.6, -3, 3.3, 0, TAU); ctx.fill(); ctx.fillStyle = '#0A0A0E'; ctx.beginPath(); ctx.arc(8.4, -2.8, 2.2, 0, TAU); ctx.fill(); ctx.fillStyle = '#FFFFFF'; ctx.beginPath(); ctx.arc(7.6, -3.8, 0.8, 0, TAU); ctx.fill();
  ctx.restore(); ctx.restore();
}

// ---------- Scarecrow: sack head, painted face, blue hat and clothes, straw everywhere ----------
function straw(x, y, ang, n, len, seed, t = 0) { ctx.lineCap = 'round'; for (let i = 0; i < n; i++) { const a = ang + (i / (n - 1) - 0.5) * 1.5 + Math.sin(t * 5 + i + seed) * 0.06, L = len * (0.6 + 0.6 * h2(seed, i)); ctx.strokeStyle = ramp(['#B5762A', '#E0A44A', '#F4CE7A'], h2(seed + 1, i)); ctx.lineWidth = 2; ctx.beginPath(); ctx.moveTo(x, y); ctx.lineTo(x + Math.cos(a) * L, y + Math.sin(a) * L); ctx.stroke(); } }
function drawScarecrow(o) {
  const { phase = 0, move = 0, t = 0, wink = 0, pole = 0, smile = 1 } = o;
  const blue = '#4F78B8', blueD = '#375A94', blueL = '#7FA2D8', sack = '#E6CB9C', sackD = '#C9A873', boot = '#6B4A30';
  const sw = Math.sin(phase), wob = Math.sin(phase * 0.5 + 1) * 0.07 * move, amp = 0.55 * move, bob = -Math.abs(Math.cos(phase)) * 5 * move;
  ctx.save(); ctx.translate(0, bob); ctx.rotate(wob + pole * 0.03 * Math.sin(t * 1.4)); ctx.lineJoin = 'round';
  const leg = s => { const a = s * sw * amp + pole * s * 0.06 + pole * 0.05 * Math.sin(t * 1.4 + s), lift = Math.max(0, -s * Math.cos(phase)) * 1.0 * move, kx = Math.sin(a) * 36, ky = -74 + Math.cos(a) * 36, fa = a - lift + pole * 0.1, fx = kx + Math.sin(fa) * 34, fy = ky + Math.cos(fa) * 34; limb(0, -74, kx, ky, 14, s < 0 ? blueD : blue); limb(kx, ky, fx, fy - 8, 12.5, s < 0 ? blueD : blue); straw(fx, fy - 12, 1.57, 6, 9, 300 + s, t); limb(fx, fy - 9, fx, fy - 4, 10, boot, 1.6); ctx.save(); ctx.translate(fx, fy - 3); ctx.rotate(-fa * 0.5 + pole * 0.5); ctx.beginPath(); ctx.ellipse(5, 0, 11, 5.4, 0, 0, TAU); inked(boot, 1.6); ctx.restore(); };
  const arm = s => { const a = pole ? (1.42 + 0.05 * Math.sin(t * 1.3)) * (s > 0 ? 1 : -1) : -s * sw * amp * 1.2 + 0.1, bend = pole ? 0.05 : 0.5 + 0.3 * Math.sin(phase + s), ex = Math.sin(a) * 30, ey = -128 + Math.cos(a) * 30, hx = ex + Math.sin(a + bend * (pole ? s : 1)) * 28, hy = ey + Math.cos(a + bend * (pole ? s : 1)) * 28 + pole * 5; limb(0, -128, ex, ey, 13, s < 0 ? blueD : blue); limb(ex, ey, hx, hy, 12, s < 0 ? blueD : blue); straw(hx, hy, Math.atan2(hy - ey, hx - ex), 8, 15, 310 + s, t); ctx.beginPath(); ctx.arc(hx, hy, 5.6, 0, TAU); inked(sack, 1.6); };
  if (pole) { limb(0, 96, 0, -200, 9, '#6A4C36', 1.4); limb(-64, -126, 64, -126, 6, '#6A4C36', 1.6); }
  leg(-1); leg(1); arm(-1);
  // jacket
  ctx.beginPath(); ctx.moveTo(-17, -70); ctx.quadraticCurveTo(-21, -104, -15, -134); ctx.lineTo(15, -135); ctx.quadraticCurveTo(22, -104, 19, -70); ctx.quadraticCurveTo(0, -64, -17, -70); ctx.closePath(); inked(blue);
  ctx.fillStyle = blueD; ctx.beginPath(); ctx.moveTo(-17, -70); ctx.quadraticCurveTo(-21, -104, -15, -134); ctx.lineTo(-8, -134); ctx.quadraticCurveTo(-13, -104, -9, -68); ctx.fill();
  ctx.strokeStyle = blueL; ctx.lineWidth = 1.4; ctx.beginPath(); ctx.moveTo(4, -132); ctx.lineTo(5, -70); ctx.stroke(); for (let i = 0; i < 3; i++) { ctx.fillStyle = '#E9D9A8'; ctx.beginPath(); ctx.arc(5, -120 + i * 17, 2, 0, TAU); ctx.fill(); }
  ctx.beginPath(); ctx.rect(-12, -98, 12, 13); inked('#C99A5A', 1.2); ctx.strokeStyle = '#7A5A30'; ctx.lineWidth = 1; ctx.setLineDash([2, 2]); ctx.strokeRect(-10.5, -96.5, 9, 10); ctx.setLineDash([]);
  limb(-18, -86, 20, -86, 3, '#B98A4A', 0); straw(-17, -70, 1.9, 7, 11, 320, t); straw(17, -70, 1.2, 7, 11, 321, t);
  straw(0, -134, -1.57, 13, 17, 322, t); straw(0, -132, 1.57, 9, 11, 323, t);
  // head: a stuffed sack with a painted face
  ctx.save(); ctx.translate(2, -158); ctx.rotate(-wob * 1.6 + 0.06 * Math.sin(t * 1.1) + pole * 0.12);
  straw(-15, -6, 2.6, 9, 17, 330, t); straw(16, -8, 0.3, 7, 14, 331, t); straw(-4, -14, -1.9, 6, 12, 332, t);
  ctx.beginPath(); ctx.moveTo(-21, -4); ctx.quadraticCurveTo(-23, -24, 0, -25); ctx.quadraticCurveTo(24, -24, 22, -3); ctx.quadraticCurveTo(21, 19, 3, 23); ctx.quadraticCurveTo(-18, 22, -21, -4); ctx.closePath(); inked(sack);
  ctx.fillStyle = rgba(sackD, 0.55); ctx.beginPath(); ctx.moveTo(-21, -4); ctx.quadraticCurveTo(-23, -24, -4, -25); ctx.quadraticCurveTo(-14, -6, -8, 21); ctx.quadraticCurveTo(-19, 14, -21, -4); ctx.fill();
  ctx.strokeStyle = rgba('#8A6A3C', 0.6); ctx.lineWidth = 1; ctx.beginPath(); for (let i = 0; i < 16; i++) { const hx = -18 + 38 * h2(340, i), hy = -20 + 38 * h2(341, i); ctx.moveTo(hx, hy); ctx.lineTo(hx + 4, hy); ctx.moveTo(hx + 2, hy - 2); ctx.lineTo(hx + 2, hy + 2); } ctx.stroke();
  ctx.strokeStyle = '#8A6A3C'; ctx.lineWidth = 1.3; ctx.setLineDash([3, 2.4]); ctx.beginPath(); ctx.moveTo(1, -24); ctx.quadraticCurveTo(4, 0, 2, 22); ctx.stroke(); ctx.setLineDash([]);
  ctx.fillStyle = rgba('#E58A76', 0.55); ctx.beginPath(); ctx.ellipse(-3, 8, 4.4, 3, 0, 0, TAU); ctx.ellipse(18, 7, 3, 2.8, 0, 0, TAU); ctx.fill();
  ctx.fillStyle = '#2A1D18'; ctx.beginPath(); ctx.ellipse(4, -2, 3.4, 4.2, 0, 0, TAU); ctx.fill(); ctx.fillStyle = '#FFFFFF'; ctx.beginPath(); ctx.arc(3, -3.4, 1.1, 0, TAU); ctx.fill();
  if (wink > 0.5) { ctx.strokeStyle = '#2A1D18'; ctx.lineWidth = 2; ctx.beginPath(); ctx.moveTo(12.4, -1); ctx.quadraticCurveTo(15.4, 1.6, 18.4, -1.4); ctx.stroke(); } else { ctx.fillStyle = '#2A1D18'; ctx.beginPath(); ctx.ellipse(15.6, -2, 2.5, 3.5, 0, 0, TAU); ctx.fill(); ctx.fillStyle = '#FFFFFF'; ctx.beginPath(); ctx.arc(14.9, -3.2, 0.9, 0, TAU); ctx.fill(); }
  ctx.beginPath(); ctx.moveTo(10, -1); ctx.lineTo(14.6, 9); ctx.lineTo(6.6, 8.4); ctx.closePath(); inked('#D9622B', 1.3);
  ctx.strokeStyle = '#2A1D18'; ctx.lineWidth = 1.8; ctx.beginPath(); ctx.moveTo(0, 12); ctx.quadraticCurveTo(9, 17 + 4 * smile, 18.6, 11); ctx.stroke(); ctx.lineWidth = 1.2; ctx.beginPath(); ctx.moveTo(0, 10.4); ctx.lineTo(-0.6, 13.6); ctx.moveTo(18.8, 9.4); ctx.lineTo(19, 12.6); ctx.stroke();
  // hat: wide brim, bent point
  ctx.beginPath(); ctx.ellipse(1, -19, 39, 8.5, -0.06, 0, TAU); inked('#3F5FA8');
  ctx.beginPath(); ctx.moveTo(-19, -21); ctx.quadraticCurveTo(-12, -48, 2, -62); ctx.quadraticCurveTo(10, -68, 21, -58 + 2 * Math.sin(t * 2)); ctx.quadraticCurveTo(12, -58, 12, -50); ctx.quadraticCurveTo(18, -36, 21, -21); ctx.quadraticCurveTo(1, -16, -19, -21); ctx.closePath(); inked('#4B6DB8');
  ctx.fillStyle = '#35508F'; ctx.beginPath(); ctx.moveTo(-19, -21); ctx.quadraticCurveTo(-12, -48, 2, -62); ctx.quadraticCurveTo(-7, -44, -9, -20); ctx.fill();
  ctx.strokeStyle = '#2E4580'; ctx.lineWidth = 4; ctx.beginPath(); ctx.moveTo(-18, -24); ctx.quadraticCurveTo(1, -19, 20, -24); ctx.stroke();
  ctx.beginPath(); ctx.rect(6, -42, 8, 8); inked('#C99A5A', 1);
  ctx.restore();
  arm(1); ctx.restore();
}

// ---------- the Kansas house (origin: ground, centre of the front wall) ----------
function drawHouse(t, lamp, doorOpen) {
  const woodDk = dim('#4A372C'), roofDk = dim('#55402F');
  ctx.fillStyle = dim('#6A5040'); ctx.beginPath(); ctx.moveTo(-170, -6); ctx.lineTo(-76, 0); ctx.lineTo(-76, -126); ctx.lineTo(-122, -190); ctx.lineTo(-170, -120); ctx.closePath(); ctx.fill();
  for (let i = 0; i < 9; i++) {
    const y0 = -i * 14, y1 = -(i + 1) * 14, tn = h2(15, i);
    ctx.fillStyle = dim(mix3('#8A6A4E', '#A58260', '#B7997A', tn)); ctx.beginPath(); ctx.moveTo(-76, y0); ctx.lineTo(172, y0 - 4); ctx.lineTo(172, y1 - 4); ctx.lineTo(-76, y1); ctx.fill();
    ctx.fillStyle = dim(mix3('#5E4638', '#6E5442', '#7A604C', tn)); ctx.beginPath(); ctx.moveTo(-170, y0 - 6 + i * 0.4); ctx.lineTo(-76, y0); ctx.lineTo(-76, y1); ctx.lineTo(-170, y1 - 6 + (i + 1) * 0.4); ctx.fill();
    for (let j = 0; j < 3; j++) { const bx = -70 + 235 * h2(16 + j, i); ctx.fillStyle = rgba('#F1DDBB', 0.2 * (1 - S)); ctx.fillRect(bx, y1 + 3, 16 + 40 * h2(17 + j, i), 3.5); ctx.fillStyle = rgba('#3B2A20', 0.22); ctx.fillRect(-70 + 235 * h2(19 + j, i), y1 + 8, 10 + 26 * h2(20 + j, i), 2); }
  }
  ctx.fillStyle = dim('#6A5040'); ctx.beginPath(); ctx.moveTo(-170, -118); ctx.lineTo(-76, -124); ctx.lineTo(-122, -190); ctx.fill();
  ctx.strokeStyle = woodDk; ctx.lineWidth = 1.3; ctx.globalAlpha *= 0.6; ctx.beginPath(); for (let i = 1; i < 9; i++) { const y = -i * 14; ctx.moveTo(-76, y); ctx.lineTo(172, y - 4); ctx.moveTo(-170, y - 6 + i * 0.4); ctx.lineTo(-76, y); } ctx.stroke(); ctx.globalAlpha /= 0.6;
  ctx.fillStyle = rgba('#2B1D18', 0.3); ctx.beginPath(); ctx.moveTo(-76, -126); ctx.lineTo(172, -122); ctx.lineTo(172, -108); ctx.lineTo(-76, -110); ctx.fill();
  ctx.fillStyle = woodDk; ctx.fillRect(-79, -127, 6, 127); ctx.fillRect(168, -122, 5, 118);
  ctx.fillStyle = woodDk; ctx.fillRect(-141, -99, 36, 46); ctx.fillStyle = mix('#6F86A8', '#FFC86E', lamp); ctx.fillRect(-136, -94, 26, 36);
  ctx.strokeStyle = woodDk; ctx.lineWidth = 2.5; ctx.beginPath(); ctx.moveTo(-123, -94); ctx.lineTo(-123, -58); ctx.moveTo(-136, -76); ctx.lineTo(-110, -76); ctx.stroke();
  ctx.fillStyle = woodDk; ctx.fillRect(16, -96, 52, 95); ctx.fillStyle = mix('#231917', '#F2B25C', lamp * 0.8 * doorOpen); ctx.fillRect(20, -92, 44, 90);
  const lw = lerp(44, 9, doorOpen); ctx.fillStyle = dim('#B8905F'); ctx.beginPath(); ctx.moveTo(20, -92); ctx.lineTo(20 + lw, -92 - 5 * doorOpen); ctx.lineTo(20 + lw, -2 + 4 * doorOpen); ctx.lineTo(20, -2); ctx.fill();
  ctx.strokeStyle = woodDk; ctx.lineWidth = 1.2; ctx.beginPath(); ctx.moveTo(20 + lw * 0.5, -92); ctx.lineTo(20 + lw * 0.5, -2); ctx.stroke();
  ctx.fillStyle = dim('#8E6E50'); ctx.fillRect(8, -5, 68, 8);
  const rp = (k, u) => [lerp(lerp(-122, -84, k), lerp(140, 186, k), u), lerp(lerp(-194, -121, k), lerp(-186, -116, k), u)];
  ctx.fillStyle = dim('#74583F'); ctx.beginPath(); ctx.moveTo(-122, -194); ctx.lineTo(140, -186); ctx.lineTo(186, -116); ctx.lineTo(-84, -121); ctx.closePath(); ctx.fill();
  for (let r = 0; r < 6; r++) for (let j = 0; j < 22; j++) { const u0 = (j + (r % 2) * 0.5) / 22, u1 = Math.min(1, u0 + 1 / 22); if (u0 >= 1) continue; const a = rp(r / 6, u0), b = rp(r / 6, u1), c = rp((r + 1) / 6, u1), d = rp((r + 1) / 6, u0); ctx.fillStyle = dim(mix3('#5E4634', '#7A5C44', '#93735A', h2(21 + r, j))); ctx.beginPath(); ctx.moveTo(a[0], a[1]); ctx.lineTo(b[0], b[1]); ctx.lineTo(c[0] - 1, c[1] - 1.5); ctx.lineTo(d[0] + 1, d[1] - 1.5); ctx.fill(); }
  ctx.strokeStyle = roofDk; ctx.lineWidth = 6; ctx.lineCap = 'round'; ctx.beginPath(); ctx.moveTo(-178, -112); ctx.lineTo(-122, -194); ctx.lineTo(-84, -121); ctx.stroke(); ctx.lineWidth = 4; ctx.beginPath(); ctx.moveTo(-84, -121); ctx.lineTo(186, -116); ctx.stroke();
  ctx.strokeStyle = rgba('#FFE2A6', 0.5 * (1 - S)); ctx.lineWidth = 2; ctx.beginPath(); ctx.moveTo(-120, -196); ctx.lineTo(140, -188); ctx.stroke();
  ctx.fillStyle = dim('#A5553F'); ctx.fillRect(-92, -226, 30, 44); for (let i = 0; i < 10; i++) { ctx.fillStyle = dim(i % 2 ? '#B9684C' : '#8E4735'); ctx.fillRect(-92 + (i % 3) * 10 + (Math.floor(i / 3) % 2) * 4, -224 + Math.floor(i / 3) * 10, 8, 4); }
  ctx.fillStyle = dim('#C06A4E'); ctx.fillRect(-96, -232, 38, 9);
}
