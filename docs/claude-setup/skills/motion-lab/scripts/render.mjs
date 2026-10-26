// Frame-exact renderer.
// usage: node render.mjs anim.html [seconds=6] [fps=24] [width=1080] [height=1080]
// Needs: npm i -D playwright && npx playwright install chromium
// Seeks the page to t = i / fps for i in 0..N-1 and writes out/frames/0000.png ...
import { chromium } from 'playwright';
import { pathToFileURL } from 'node:url';
import { mkdirSync } from 'node:fs';
import { resolve } from 'node:path';

const [file = 'anim.html', secs = '6', fps = '24', w = '1080', h = '1080'] = process.argv.slice(2);
const FPS = Number(fps);
const N = Math.round(Number(secs) * FPS); // loop: frames 0..N-1, never N
mkdirSync('out/frames', { recursive: true });

const browser = await chromium.launch();
const page = await browser.newPage({ viewport: { width: Number(w), height: Number(h) } });
const url = pathToFileURL(resolve(file)).href + '?t=0';
await page.goto(url, { waitUntil: 'networkidle' });
await page.evaluate(async () => { await document.fonts.ready; });
await page.waitForFunction(() => window.__ready !== false, null, { timeout: 30000 }).catch(() => {});

for (let i = 0; i < N; i++) {
  await page.evaluate((t) => {
    if (typeof window.renderAt === 'function') window.renderAt(t);
    document.getAnimations().forEach((a) => { a.pause(); a.currentTime = t * 1000; });
  }, i / FPS);
  await page.screenshot({ path: `out/frames/${String(i).padStart(4, '0')}.png` });
}
await browser.close();
console.log(`${N} frames -> out/frames`);
// ffmpeg -framerate 24 -i out/frames/%04d.png -c:v libx264 -profile:v high -pix_fmt yuv420p -crf 18 -movflags +faststart out/anim.mp4
