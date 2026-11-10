// Frame-exact renderer for film.html (motion-lab render contract), using the system Edge through playwright-core.
// Run from a folder outside the repo that has playwright-core installed (D:\GameDev\_anim2d):
//   node <repo>/docs/promo/anim2d/render.mjs stills 0,2,4.4        -> out/stills/t_*.png
//   node <repo>/docs/promo/anim2d/render.mjs frames 0 15 30        -> out/frames/%05d.jpg  (from, to, fps)
import { createRequire } from 'node:module';
import { pathToFileURL, fileURLToPath } from 'node:url';
import { mkdirSync, writeFileSync } from 'node:fs';
import { resolve, dirname } from 'node:path';
const require = createRequire(resolve(process.cwd(), 'x.js'));
const { chromium } = require('playwright-core');
const here = dirname(fileURLToPath(import.meta.url));
const [mode = 'stills', a = '0', b = '15', c = '30'] = process.argv.slice(2);
const PAGE = process.env.PAGE || 'film.html';
const browser = await chromium.launch({ channel: 'msedge', args: ['--disable-gpu'] })   // software canvas: a GPU run once returned a frame with a stray shape;
const page = await browser.newPage({ viewport: { width: 1920, height: 1080 } });
page.on('pageerror', e => { console.error('PAGE ERROR', e.message, e.stack); });
page.on('console', m => { if (m.type() === 'error') console.error('CONSOLE', m.text()); });
await page.goto(pathToFileURL(resolve(here, PAGE)).href + '?t=0');
await page.waitForFunction(() => window.__ready === true, null, { timeout: 30000 });
const grab = async (t, type) => {
  const url = await page.evaluate(([t, type]) => { window.renderAt(t); return document.getElementById('c').toDataURL(type, 0.95); }, [t, type]);
  return Buffer.from(url.split(',')[1], 'base64');
};
if (mode === 'stills') {
  mkdirSync('out/stills', { recursive: true });
  for (const s of a.split(',')) { const t = Number(s); writeFileSync(`out/stills/t_${t.toFixed(2).padStart(5, '0')}.png`, await grab(t, 'image/png')); }
} else {
  const from = Number(a), to = Number(b), fps = Number(c), n = Math.round((to - from) * fps);
  mkdirSync('out/frames', { recursive: true });
  for (let i = 0; i < n; i++) writeFileSync(`out/frames/${String(i).padStart(5, '0')}.png`, await grab(from + i / fps, 'image/png'));
  console.log(n, 'frames');
}
await browser.close();
