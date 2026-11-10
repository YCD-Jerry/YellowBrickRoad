// More rigs: a generic walking figure, then the Tin Woodman, the Lion, the Witch of the West, the Wizard, Glinda, Aunt Em,
// the great Head, a Winged Monkey, the balloon and small props. All face +x, origin at the feet.
'use strict';
// arms: angle 0 hangs down, positive swings forward (+x), PI/2 points forward, PI points up; b bends the forearm further.
function figure(o, sp) {
  const { phase = 0, move = 0, arms = null, lean = 0 } = o, sw = Math.sin(phase), amp = (sp.amp ?? 0.5) * move, bob = -Math.abs(Math.cos(phase)) * (sp.bob ?? 3) * move, Lg = sp.leg, A = sp.arm;
  ctx.save(); ctx.translate(0, bob); ctx.rotate(lean); ctx.lineJoin = 'round';
  const leg = s => { const a = s * sw * amp, lift = Math.max(0, -s * Math.cos(phase)) * (sp.lift ?? 0.9) * move, kx = Math.sin(a) * Lg.th, ky = -Lg.hip + Math.cos(a) * Lg.th, fa = a - lift, fx = kx + Math.sin(fa) * Lg.sh, fy = ky + Math.cos(fa) * Lg.sh;
    limb(0, -Lg.hip, kx, ky, Lg.w, s < 0 ? Lg.far : Lg.col); limb(kx, ky, fx, fy - 4, Lg.w * 0.9, s < 0 ? Lg.far : Lg.col); ctx.save(); ctx.translate(fx, fy - 3); ctx.rotate(-fa * 0.5); ctx.beginPath(); ctx.ellipse(4, 0, Lg.w * 0.9, Lg.w * 0.42, 0, 0, TAU); inked(Lg.shoe, 1.2); ctx.restore(); };
  const arm = (s, i) => { const ov = arms && arms[i], a = ov ? ov.a : -s * sw * amp * 1.1 + 0.08, b = ov ? ov.b : 0.35, ex = Math.sin(a) * A.u, ey = -A.sh + Math.cos(a) * A.u, hx = ex + Math.sin(a + b) * A.f, hy = ey + Math.cos(a + b) * A.f;
    limb(0, -A.sh, ex, ey, A.w, s < 0 ? A.far : A.col); limb(ex, ey, hx, hy, A.w * 0.9, s < 0 ? A.far : A.col); ctx.beginPath(); ctx.arc(hx, hy, A.w * 0.52, 0, TAU); inked(A.hand, 1.2); if (o.held && i === 1) o.held(hx, hy, a + b); };
  if (!sp.hideLegs) { leg(-1); leg(1); } arm(-1, 0); sp.body(o); arm(1, 1); ctx.restore();
}
function simpleFace(o) { // eyes, brows, mouth on a head centred at 0,0 of radius about 15; o.mood: 'smile' | 'o' | 'grin' | 'flat'
  const bl = o.blink ?? 0, e = (x, r) => { ctx.fillStyle = '#2E1F1A'; ctx.beginPath(); ctx.ellipse(x, -1, r, Math.max(0.5, r * 1.35 * (1 - bl)), 0, 0, TAU); ctx.fill(); ctx.fillStyle = '#FFFFFF'; ctx.beginPath(); ctx.arc(x - r * 0.3, -1 - r * 0.5, r * 0.3, 0, TAU); ctx.fill(); };
  e(5, 2.1); e(12, 1.6); ctx.strokeStyle = '#2E1F1A'; ctx.lineWidth = 1.3; ctx.lineCap = 'round'; ctx.beginPath();
  if (o.mood === 'o') { ctx.ellipse(9, 8.5, 1.8, 2.4, 0, 0, TAU); } else if (o.mood === 'grin') { ctx.moveTo(4, 6.5); ctx.quadraticCurveTo(9, 13, 14, 6.5); ctx.closePath(); } else if (o.mood === 'flat') { ctx.moveTo(5, 8.5); ctx.lineTo(13, 8.2); } else { ctx.moveTo(5, 7.5); ctx.quadraticCurveTo(9, 10.6, 13, 7.2); }
  if (o.mood === 'grin') { ctx.fillStyle = '#7A2E30'; ctx.fill(); } ctx.stroke();
}

// ---------- Tin Woodman: rust 1 = frozen and rusty, 0 = oiled and bright ----------
function drawTin(o) {
  const { rust = 0, t = 0, happy = 0 } = o, m = c => mix(c, '#9A5A34', rust * 0.75), tin = m('#B7C1CC'), tinD = m('#7F8B99'), tinL = m('#E6ECF2');
  figure({ ...o, held: o.axe === false ? null : (hx, hy, ang) => { ctx.save(); ctx.translate(hx, hy); ctx.rotate(-ang + Math.PI); limb(0, 26, 0, -44, 4.5, '#8A5A34', 1.2); ctx.beginPath(); ctx.moveTo(-2, -44); ctx.lineTo(20, -52); ctx.quadraticCurveTo(26, -38, 20, -24); ctx.lineTo(-2, -32); ctx.closePath(); inked(mix('#C9D3DE', '#9A5A34', rust * 0.6), 1.2); ctx.restore(); } },
    { amp: 0.36, bob: 1.6, lift: 0.6, leg: { hip: 78, th: 38, sh: 38, w: 12, col: tin, far: tinD, shoe: tinD }, arm: { sh: 130, u: 30, f: 28, w: 11, col: tin, far: tinD, hand: tinD },
      body: () => {
        ctx.beginPath(); ctx.moveTo(-20, -78); ctx.lineTo(-21, -134); ctx.quadraticCurveTo(0, -142, 21, -134); ctx.lineTo(20, -78); ctx.quadraticCurveTo(0, -72, -20, -78); ctx.closePath(); inked(tin);
        ctx.fillStyle = tinD; ctx.beginPath(); ctx.moveTo(-20, -78); ctx.lineTo(-21, -134); ctx.lineTo(-11, -137); ctx.lineTo(-10, -75); ctx.fill(); ctx.fillStyle = tinL; ctx.fillRect(9, -132, 4, 54);
        ctx.strokeStyle = tinD; ctx.lineWidth = 1.6; ctx.beginPath(); ctx.moveTo(-20, -96); ctx.quadraticCurveTo(0, -91, 20, -96); ctx.moveTo(-21, -118); ctx.quadraticCurveTo(0, -113, 21, -118); ctx.stroke();
        for (let i = 0; i < 4; i++) { ctx.fillStyle = tinD; ctx.beginPath(); ctx.arc(2, -128 + i * 13, 1.6, 0, TAU); ctx.fill(); }
        limb(0, -138, 0, -144, 9, tinD, 1);
        ctx.beginPath(); ctx.moveTo(-15, -144); ctx.lineTo(-15, -170); ctx.quadraticCurveTo(0, -175, 16, -170); ctx.lineTo(16, -144); ctx.quadraticCurveTo(0, -139, -15, -144); ctx.closePath(); inked(tin);
        ctx.fillStyle = tinD; ctx.fillRect(-15, -170, 7, 27); ctx.strokeStyle = tinD; ctx.lineWidth = 1.3; ctx.beginPath(); ctx.moveTo(-2, -150); ctx.quadraticCurveTo(8, -146 + 3 * happy, 16, -151); ctx.stroke();
        ctx.fillStyle = '#2A2A30'; ctx.beginPath(); ctx.ellipse(4, -160, 2, 2.8, 0, 0, TAU); ctx.ellipse(11.5, -160, 1.6, 2.6, 0, 0, TAU); ctx.fill();
        ctx.beginPath(); ctx.moveTo(8, -157); ctx.lineTo(19, -154); ctx.lineTo(8, -152); ctx.closePath(); inked(tinL, 1);
        ctx.beginPath(); ctx.moveTo(-19, -170); ctx.lineTo(20, -170); ctx.lineTo(6, -190); ctx.lineTo(4, -203); ctx.lineTo(-3, -203); ctx.lineTo(-5, -190); ctx.closePath(); inked(tin); ctx.fillStyle = tinD; ctx.beginPath(); ctx.moveTo(-19, -170); ctx.lineTo(-5, -190); ctx.lineTo(-3, -203); ctx.lineTo(0, -203); ctx.lineTo(-2, -170); ctx.fill();
        if (rust > 0.3) { ctx.fillStyle = rgba('#7A3E1E', 0.5 * rust); for (let i = 0; i < 9; i++) { ctx.beginPath(); ctx.ellipse(-16 + 32 * h2(800, i), -84 - 84 * h2(801, i), 4 + 4 * h2(802, i), 2.5, h2(803, i) * 3, 0, TAU); ctx.fill(); } }
      } });
}

// ---------- Cowardly Lion ----------
function drawLion(o) {
  const { phase = 0, move = 0, t = 0, roar = 0, sad = 0 } = o, fur = '#DDA54E', furD = '#B97F2E', furL = '#F0CD86', mane = ['#7A4316', '#A9641E', '#CF8A30'];
  const bob = -Math.abs(Math.sin(phase)) * 3 * move + sad * 8; ctx.save(); ctx.translate(0, bob); ctx.lineJoin = 'round';
  ctx.strokeStyle = dim(OL, 0.3); ctx.lineWidth = 9.5; ctx.lineCap = 'round'; const tw = Math.sin(t * 3) * 10 * (1 - sad); ctx.beginPath(); ctx.moveTo(-64, -70); ctx.bezierCurveTo(-104, -84, -112 + tw, -38, -92 + tw, -22 + sad * 14); ctx.stroke(); ctx.strokeStyle = furD; ctx.lineWidth = 7; ctx.stroke(); ctx.beginPath(); ctx.ellipse(-92 + tw, -18 + sad * 14, 9, 7, 0.4, 0, TAU); inked(mane[1], 1.2);
  const leg = (bx, ph, far) => { const a = Math.sin(phase + ph) * 0.5 * move, kx = bx + Math.sin(a) * 26, ky = -46 + Math.cos(a) * 26, fx = kx + Math.sin(a * 0.4) * 22, fy = ky + Math.cos(a * 0.4) * 22 - bob; limb(bx, -50, kx, ky, 17, far ? furD : fur); limb(kx, ky, fx, fy - 4, 14, far ? furD : fur); ctx.beginPath(); ctx.ellipse(fx + 4, fy - 3, 11, 6, 0, 0, TAU); inked(far ? furD : furL, 1.2); };
  leg(-44, 0.4, true); leg(40, Math.PI + 0.4, true);
  ctx.beginPath(); ctx.ellipse(-4, -64, 66, 31, -0.04, 0, TAU); inked(fur); ctx.fillStyle = furL; ctx.beginPath(); ctx.ellipse(0, -46, 46, 12, 0, 0, TAU); ctx.fill();
  leg(-52, Math.PI, false); leg(32, 0, false);
  // head, low when he is ashamed
  ctx.save(); ctx.translate(62, -100 + sad * 22); ctx.rotate(sad * 0.25 - roar * 0.18);
  foliage(-4, 2, 46, 46, 820, mane, 170, { len: 15, ang: 1.2, lx: 0.4, ly: -0.7 });
  ctx.beginPath(); ctx.arc(-12, -27, 8, 0, TAU); ctx.arc(18, -29, 8, 0, TAU); inked(furD, 1.2);
  ctx.beginPath(); ctx.arc(6, 0, 29, 0, TAU); inked(fur);
  ctx.beginPath(); ctx.ellipse(18, 11, 17, 13, 0, 0, TAU); inked(furL, 1.2);
  ctx.beginPath(); ctx.moveTo(20, 2); ctx.lineTo(34, 3); ctx.lineTo(27, 11); ctx.closePath(); inked('#5A3320', 1.2);
  const bl = blinkAt(t, 1.1); ctx.fillStyle = '#2E1F1A'; ctx.beginPath(); ctx.ellipse(3, -8, 3, Math.max(0.6, 4 * (1 - bl) * (1 - 0.5 * sad)), 0, 0, TAU); ctx.ellipse(18, -9, 2.6, Math.max(0.6, 3.6 * (1 - bl) * (1 - 0.5 * sad)), 0, 0, TAU); ctx.fill();
  ctx.strokeStyle = '#5A3320'; ctx.lineWidth = 2; ctx.beginPath(); ctx.moveTo(-3, -15 - 3 * sad + 4 * roar); ctx.lineTo(8, -15 + 3 * sad - 3 * roar); ctx.moveTo(13, -16 + 3 * sad - 3 * roar); ctx.lineTo(23, -16 - 2 * sad + 3 * roar); ctx.stroke();
  if (roar > 0.3) { ctx.beginPath(); ctx.ellipse(21, 19, 11, 10 * roar, 0, 0, TAU); inked('#7A2E30', 1.3); ctx.fillStyle = '#FFFFFF'; ctx.beginPath(); ctx.moveTo(13, 12); ctx.lineTo(16, 18); ctx.lineTo(19, 12); ctx.moveTo(24, 12); ctx.lineTo(27, 18); ctx.lineTo(30, 12); ctx.fill(); }
  else { ctx.strokeStyle = '#5A3320'; ctx.lineWidth = 1.6; ctx.beginPath(); ctx.moveTo(27, 11); ctx.lineTo(27, 16); ctx.moveTo(18, 18 + 2 * sad); ctx.quadraticCurveTo(27, 21 - 6 * sad, 34, 17 + 2 * sad); ctx.stroke(); }
  if (sad > 0.4) for (let i = 0; i < 2; i++) { const u = (t * 1.6 + i * 0.5) % 1; ctx.fillStyle = rgba('#7CC4F2', 0.9 * (1 - u)); ctx.beginPath(); ctx.ellipse(1 + i * 16, -2 + u * 30, 2.6, 4, 0, 0, TAU); ctx.fill(); }
  ctx.restore(); ctx.restore();
}

// ---------- gowned figures ----------
function gown(col, colD, hemW, o, top = -112) { const sway = Math.sin((o.phase || 0)) * 4 * (o.move || 0) + Math.sin((o.t || 0) * 2) * 1.5; ctx.beginPath(); ctx.moveTo(-10, top); ctx.quadraticCurveTo(-16, -60, -hemW + sway, 0); ctx.quadraticCurveTo(0, 6, hemW + sway, 0); ctx.quadraticCurveTo(15, -60, 11, top); ctx.closePath(); inked(col); ctx.fillStyle = colD; ctx.beginPath(); ctx.moveTo(-10, top); ctx.quadraticCurveTo(-16, -60, -hemW + sway, 0); ctx.quadraticCurveTo(-hemW * 0.5, 4, -hemW * 0.3 + sway, 3); ctx.quadraticCurveTo(-8, -60, -3, top); ctx.fill(); }
// Wicked Witch of the West: one eye, three pigtails, an umbrella. melt 0..1.
function drawWitch(o) {
  const { t = 0, melt = 0, rage = 0 } = o, robe = '#3B2E4E', robeD = '#261D36';
  if (melt > 0) { ctx.fillStyle = rgba('#4A3A2A', 0.75); ctx.beginPath(); ctx.ellipse(0, 2, 20 + 50 * melt, 4 + 7 * melt, 0, 0, TAU); ctx.fill(); }
  ctx.save(); ctx.scale(1 + 0.35 * melt, 1 - 0.93 * melt); ctx.rotate(Math.sin(t * 22) * 0.03 * melt * (1 - melt) * 4);
  figure({ ...o, arms: [{ a: 0.5 + 0.5 * rage + Math.sin(t * 9) * 0.2 * rage, b: 0.9 }, { a: 2.3 + Math.sin(t * 11) * 0.25 * rage - melt, b: 0.3 }], held: (hx, hy, ang) => { ctx.save(); ctx.translate(hx, hy); ctx.rotate(-ang + Math.PI - 0.3); limb(0, 14, 0, -52, 3, '#2A2028', 1); ctx.beginPath(); ctx.moveTo(-9, -14); ctx.lineTo(0, -56); ctx.lineTo(9, -14); ctx.quadraticCurveTo(0, -8, -9, -14); ctx.closePath(); inked('#7A2E3A', 1.2); ctx.restore(); } },
    { hideLegs: true, arm: { sh: 108, u: 24, f: 22, w: 8, col: robe, far: robeD, hand: '#D9C9A0' },
      body: () => { gown(robe, robeD, 34, o); limb(-11, -84, 12, -84, 4, '#C9A227', 0);
        ctx.strokeStyle = '#8A8A96'; ctx.lineWidth = 4; ctx.lineCap = 'round'; for (let i = 0; i < 3; i++) { ctx.beginPath(); ctx.moveTo(-9, -124); ctx.quadraticCurveTo(-22 - i * 5, -118 + i * 6, -20 - i * 6 + Math.sin(t * 6 + i) * 3, -100 + i * 8); ctx.stroke(); }
        ctx.beginPath(); ctx.arc(1, -127, 15, 0, TAU); inked('#D9C9A0');
        ctx.beginPath(); ctx.moveTo(13, -128); ctx.quadraticCurveTo(25, -124, 17, -118); ctx.closePath(); inked('#C9B68A', 1.1);
        ctx.fillStyle = '#FFFFFF'; ctx.beginPath(); ctx.arc(7, -131, 4.6, 0, TAU); ctx.fill(); ctx.fillStyle = '#2A2028'; ctx.beginPath(); ctx.arc(8.2, -131, 2.2, 0, TAU); ctx.fill(); ctx.strokeStyle = '#2A2028'; ctx.lineWidth = 2; ctx.beginPath(); ctx.moveTo(1, -138 + 2 * rage); ctx.lineTo(13, -135 - 2 * rage); ctx.stroke();
        ctx.lineWidth = 1.4; ctx.beginPath(); ctx.moveTo(3, -118); ctx.quadraticCurveTo(9, -114 - 5 * rage, 14, -119); ctx.stroke();
        ctx.beginPath(); ctx.ellipse(0, -139, 23, 5, -0.05, 0, TAU); inked('#2A2028'); ctx.beginPath(); ctx.moveTo(-13, -140); ctx.lineTo(-3, -178); ctx.lineTo(13, -141); ctx.closePath(); inked('#2A2028'); limb(-11, -144, 12, -145, 3, '#C9A227', 0); } });
  ctx.restore();
}
// Glinda: red hair, white gown.
function drawGlinda(o) {
  const { t = 0, wave = 0 } = o;
  figure({ ...o, arms: [{ a: 0.3, b: 0.4 }, { a: 0.5 + 1.1 * wave + Math.sin(t * 3) * 0.1, b: 0.4 }] }, { hideLegs: true, arm: { sh: 116, u: 26, f: 24, w: 7.5, col: '#F7F3EA', far: '#DDD6C8', hand: '#F4CBAA' },
    body: () => { foliage(-6, -112, 20, 34, 840, ['#8E3A1E', '#C2562A', '#E8824A'], 120, { len: 9, ang: 1.3 }); gown('#FBF8F0', '#DDD6C8', 40, o, -120); limb(-11, -92, 12, -92, 3, '#E6D9B8', 0);
      limb(0, -120, 1, -126, 7, '#E0A888', 0); ctx.beginPath(); ctx.arc(2, -140, 15.5, 0, TAU); inked('#F6CDAA'); ctx.save(); ctx.translate(2, -140); simpleFace({ blink: blinkAt(t, 0.7) }); ctx.fillStyle = rgba('#EE8F86', 0.45); ctx.beginPath(); ctx.ellipse(3, 5, 4, 2.8, 0, 0, TAU); ctx.fill(); ctx.restore();
      foliage(-5, -153, 15, 7, 841, ['#8E3A1E', '#C2562A', '#E8824A'], 60, { len: 8, ang: 0.4 });
      ctx.beginPath(); ctx.moveTo(-8, -158); ctx.lineTo(-6, -168); ctx.lineTo(-1, -161); ctx.lineTo(3, -170); ctx.lineTo(7, -161); ctx.lineTo(12, -168); ctx.lineTo(13, -157); ctx.closePath(); inked('#F2C94C', 1.1); } });
}
function drawEm(o) {
  const { t = 0, open = 0 } = o;
  figure({ ...o, arms: [{ a: 0.2 + 1.0 * open, b: 0.3 }, { a: 0.25 + 1.15 * open, b: 0.3 }] }, { hideLegs: true, arm: { sh: 112, u: 25, f: 23, w: 8, col: '#8494AC', far: '#66758E', hand: '#EBC3A2' },
    body: () => { gown('#8494AC', '#66758E', 33, o, -116); ctx.beginPath(); ctx.moveTo(-2, -88); ctx.quadraticCurveTo(0, -40, -8, -8); ctx.quadraticCurveTo(10, -4, 24, -8); ctx.quadraticCurveTo(16, -50, 12, -88); ctx.closePath(); inked('#F1E7D4', 1.2); limb(-11, -88, 12, -88, 3, '#F1E7D4', 0);
      limb(0, -116, 1, -122, 7, '#D9A688', 0); ctx.beginPath(); ctx.arc(-11, -142, 7, 0, TAU); inked('#A9A4A0', 1.2); ctx.beginPath(); ctx.arc(2, -136, 15, 0, TAU); inked('#EFC8A8'); ctx.save(); ctx.translate(2, -136); simpleFace({ blink: blinkAt(t, 0.3), mood: open > 0.5 ? 'grin' : 'smile' }); ctx.restore();
      ctx.beginPath(); ctx.arc(2, -136, 16, -0.75, -Math.PI - 0.5, true); ctx.quadraticCurveTo(-6, -138, 6, -148); ctx.closePath(); inked('#B9B4AE', 1.2); } });
}
// the Wizard: a little old man in a green coat
function drawWizard(o) {
  const { t = 0, startled = 0, wave = 0 } = o;
  ctx.save(); ctx.scale(0.84, 0.84);
  figure({ ...o, arms: [{ a: 0.2 + 2.2 * startled, b: 0.4 }, { a: 0.3 + 2.3 * Math.max(startled, wave) + Math.sin(t * 9) * 0.25 * wave, b: 0.4 }] }, { amp: 0.5, leg: { hip: 62, th: 30, sh: 30, w: 11, col: '#3E6B4A', far: '#2F5238', shoe: '#5B3A28' }, arm: { sh: 108, u: 24, f: 22, w: 9.5, col: '#3F8A58', far: '#2F6A44', hand: '#F0C8A6' },
    body: () => { ctx.beginPath(); ctx.moveTo(-16, -52); ctx.quadraticCurveTo(-20, -90, -13, -114); ctx.lineTo(13, -115); ctx.quadraticCurveTo(21, -88, 18, -52); ctx.quadraticCurveTo(0, -46, -16, -52); ctx.closePath(); inked('#3F8A58'); ctx.fillStyle = '#2F6A44'; ctx.fillRect(-15, -112, 8, 58); for (let i = 0; i < 3; i++) { ctx.fillStyle = '#F2C94C'; ctx.beginPath(); ctx.arc(6, -100 + i * 15, 2, 0, TAU); ctx.fill(); }
      ctx.beginPath(); ctx.moveTo(-1, -113); ctx.lineTo(8, -109); ctx.lineTo(8, -117); ctx.closePath(); inked('#C0392B', 1);
      limb(0, -115, 1, -120, 7, '#DDB090', 0); ctx.beginPath(); ctx.arc(2, -134, 16, 0, TAU); inked('#F3CDAC'); foliage(-12, -132, 7, 9, 850, ['#C9C9CE', '#F2F2F4'], 26, { len: 5 });
      ctx.save(); ctx.translate(2, -134); simpleFace({ blink: blinkAt(t, 0.5), mood: startled > 0.5 ? 'o' : 'smile' }); ctx.strokeStyle = '#6A5A3A'; ctx.lineWidth = 1.2; ctx.beginPath(); ctx.arc(5, -1, 4.2, 0, TAU); ctx.moveTo(15.8, -1); ctx.arc(12, -1, 3.8, 0, TAU); ctx.stroke(); ctx.fillStyle = '#F2F2F4'; ctx.beginPath(); ctx.ellipse(9, 5.2, 6, 2, 0, 0, Math.PI); ctx.fill(); ctx.restore(); } });
  ctx.restore();
}
// the great Head on the throne: talk 0..1 opens the mouth
function drawOzHead(t, talk) {
  ctx.beginPath(); ctx.moveTo(-62, 0); ctx.quadraticCurveTo(-86, -70, -58, -140); ctx.quadraticCurveTo(0, -196, 58, -140); ctx.quadraticCurveTo(86, -70, 62, 0); ctx.quadraticCurveTo(0, 16, -62, 0); ctx.closePath(); inked('#57B27A', 2);
  ctx.fillStyle = '#3F9462'; ctx.beginPath(); ctx.moveTo(-62, 0); ctx.quadraticCurveTo(-86, -70, -58, -140); ctx.quadraticCurveTo(-30, -170, -22, -172); ctx.quadraticCurveTo(-52, -90, -34, 6); ctx.fill();
  ctx.fillStyle = rgba('#C9F5D2', 0.5); ctx.beginPath(); ctx.ellipse(28, -130, 20, 30, 0.5, 0, TAU); ctx.fill();
  const px = Math.sin(t * 0.9) * 4; for (const ex of [-26, 26]) { ctx.beginPath(); ctx.ellipse(ex, -92, 16, 12, 0, 0, TAU); inked('#F4F9C8', 1.6); ctx.fillStyle = '#1F5A38'; ctx.beginPath(); ctx.arc(ex + px, -91, 6.5, 0, TAU); ctx.fill(); }
  ctx.strokeStyle = '#1F5A38'; ctx.lineWidth = 6; ctx.lineCap = 'round'; ctx.beginPath(); ctx.moveTo(-44, -116); ctx.lineTo(-12, -108); ctx.moveTo(44, -116); ctx.lineTo(12, -108); ctx.stroke();
  ctx.beginPath(); ctx.moveTo(-6, -84); ctx.quadraticCurveTo(-14, -52, 0, -48); ctx.quadraticCurveTo(14, -52, 6, -84); inked('#4AA46E', 1.6);
  ctx.beginPath(); ctx.ellipse(0, -24, 26, 3 + 11 * talk, 0, 0, TAU); inked('#1F4A32', 1.6);
}
function drawMonkey(t, seed) {
  const f = Math.sin(t * 9 + seed) * 0.7; ctx.lineJoin = 'round';
  for (const s of [-1, 1]) { ctx.save(); ctx.translate(-2, -10); ctx.rotate(s * (0.5 + f) - 0.2); ctx.beginPath(); ctx.moveTo(0, 0); ctx.quadraticCurveTo(-10, -30, -46, -34); ctx.lineTo(-36, -24); ctx.lineTo(-42, -16); ctx.lineTo(-28, -12); ctx.lineTo(-30, -2); ctx.closePath(); inked(s < 0 ? '#6E6258' : '#8E8274', 1.2); ctx.restore(); }
  ctx.strokeStyle = '#6A4A32'; ctx.lineWidth = 3; ctx.lineCap = 'round'; ctx.beginPath(); ctx.moveTo(-12, 0); ctx.quadraticCurveTo(-30, 4, -28, -8); ctx.stroke();
  limb(-6, 4, -14, 14, 5, '#7A5638', 1); limb(6, 4, 2, 15, 5, '#7A5638', 1); ctx.beginPath(); ctx.ellipse(0, -2, 13, 10, 0.2, 0, TAU); inked('#8A6240', 1.2); ctx.beginPath(); ctx.rect(-8, -8, 14, 9); inked('#B8433A', 1);
  ctx.beginPath(); ctx.arc(13, -11, 8, 0, TAU); inked('#8A6240', 1.2); ctx.beginPath(); ctx.ellipse(16, -8, 5, 4, 0, 0, TAU); inked('#E0BE96', 1); ctx.fillStyle = '#1F1410'; ctx.beginPath(); ctx.arc(15, -12, 1.2, 0, TAU); ctx.fill(); ctx.beginPath(); ctx.moveTo(7, -17); ctx.lineTo(13, -24); ctx.lineTo(19, -16); ctx.closePath(); inked('#B8433A', 1);
}
function drawBalloon(t, wizardWave) {
  ctx.strokeStyle = '#6A5A3A'; ctx.lineWidth = 1.5; ctx.beginPath(); for (const x of [-34, -12, 12, 34]) { ctx.moveTo(x * 0.55, -62); ctx.lineTo(x, -150); } ctx.stroke();
  ctx.beginPath(); ctx.moveTo(-40, -150); ctx.bezierCurveTo(-110, -230, -70, -350, 0, -352); ctx.bezierCurveTo(70, -350, 110, -230, 40, -150); ctx.closePath(); inked('#4FAE6A', 1.8);
  ctx.save(); ctx.clip(); const cols = ['#3F9458', '#7FD08E', '#2F7A46', '#A6E3A8']; for (let i = 0; i < 6; i++) { ctx.fillStyle = cols[i % 4]; ctx.beginPath(); ctx.ellipse(-75 + i * 30, -250, 13, 110, 0, 0, TAU); ctx.fill(); } ctx.restore();
  if (wizardWave >= 0) { ctx.save(); ctx.translate(0, -18); drawWizard({ t, wave: wizardWave }); ctx.restore(); }
  ctx.beginPath(); ctx.moveTo(-22, -62); ctx.lineTo(22, -62); ctx.lineTo(18, -22); ctx.lineTo(-18, -22); ctx.closePath(); inked('#C08A4A', 1.5); ctx.strokeStyle = '#8A5A2E'; ctx.lineWidth = 1; ctx.beginPath(); for (let i = 1; i < 5; i++) { ctx.moveTo(-21, -62 + i * 8); ctx.lineTo(21, -62 + i * 8); } ctx.stroke();
}
// props
function oilCan(x, y) { ctx.beginPath(); ctx.moveTo(x - 6, y + 9); ctx.lineTo(x - 5, y - 2); ctx.lineTo(x + 5, y - 2); ctx.lineTo(x + 6, y + 9); ctx.closePath(); inked('#C9D3DE', 1.1); limb(x + 3, y - 2, x + 16, y - 10, 2.2, '#9AA6B4', 0.8); }
function bucket(x, y, tilt) { ctx.save(); ctx.translate(x, y); ctx.rotate(tilt); ctx.strokeStyle = '#6A5A4A'; ctx.lineWidth = 1.6; ctx.beginPath(); ctx.arc(0, 2, 10, Math.PI, 0); ctx.stroke(); ctx.beginPath(); ctx.moveTo(-10, 2); ctx.lineTo(10, 2); ctx.lineTo(7, 20); ctx.lineTo(-7, 20); ctx.closePath(); inked('#9A7A56', 1.2); ctx.fillStyle = '#7CC4F2'; ctx.beginPath(); ctx.ellipse(0, 2, 10, 2.6, 0, 0, TAU); ctx.fill(); ctx.restore(); }
function heartIcon(x, y, s) { ctx.beginPath(); ctx.moveTo(x, y + 8 * s); ctx.bezierCurveTo(x - 16 * s, y - 4 * s, x - 7 * s, y - 14 * s, x, y - 5 * s); ctx.bezierCurveTo(x + 7 * s, y - 14 * s, x + 16 * s, y - 4 * s, x, y + 8 * s); ctx.closePath(); inked('#E0403A', 1.3); }
function bottleIcon(x, y, s) { ctx.beginPath(); ctx.moveTo(x - 6 * s, y + 10 * s); ctx.lineTo(x - 6 * s, y - 2 * s); ctx.lineTo(x - 2.5 * s, y - 7 * s); ctx.lineTo(x - 2.5 * s, y - 13 * s); ctx.lineTo(x + 2.5 * s, y - 13 * s); ctx.lineTo(x + 2.5 * s, y - 7 * s); ctx.lineTo(x + 6 * s, y - 2 * s); ctx.lineTo(x + 6 * s, y + 10 * s); ctx.closePath(); inked('#4FBF7A', 1.3); ctx.fillStyle = '#F2C94C'; ctx.fillRect(x - 3 * s, y - 15 * s, 6 * s, 3 * s); }
function sparkle(x, y, r, a = 1, col = '#FFFFFF') { ctx.fillStyle = rgba(col, a); ctx.beginPath(); ctx.moveTo(x, y - r); ctx.quadraticCurveTo(x, y, x + r, y); ctx.quadraticCurveTo(x, y, x, y + r); ctx.quadraticCurveTo(x, y, x - r, y); ctx.quadraticCurveTo(x, y, x, y - r); ctx.fill(); }
function silverShoe(x, y, s = 1) { ctx.save(); ctx.translate(x, y); ctx.scale(s, s); ctx.beginPath(); ctx.moveTo(-6, -4); ctx.quadraticCurveTo(4, -6, 12, -1); ctx.quadraticCurveTo(13, 3, 8, 3.4); ctx.lineTo(-6, 3.4); ctx.closePath(); inked('#C9D3DE', 1.2); ctx.fillStyle = '#FFFFFF'; ctx.beginPath(); ctx.ellipse(5, -2, 3.4, 1.1, 0.2, 0, TAU); ctx.fill(); ctx.restore(); }
