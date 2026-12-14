// Diagnóstico: abre el juego publicado (GitHub Pages) como lo abriría un jugador y cuenta qué pasa.
import { chromium, devices } from 'playwright';
const url = process.argv[2] || 'https://ojonarp97.github.io/Juego-APP/';
const browser = await chromium.launch({ args: ['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });

async function visit(ctx, label, waitMs) {
  const page = await ctx.newPage();
  let started = false;
  page.on('console', (m) => { const t = m.text(); if (t.includes('[Juego] Juego iniciado')) started = true; console.log(`[${label} ${m.type()}] ${t.slice(0, 400)}`); });
  page.on('pageerror', (e) => console.log(`[${label} pageerror] ${e.message}`));
  page.on('dialog', async (d) => { console.log(`[${label} alerta] ${d.message()}`); await d.dismiss(); });
  page.on('requestfailed', (r) => console.log(`[${label} reqfail] ${r.url()} ${r.failure()?.errorText}`));
  page.on('response', (r) => { if (r.url().includes('/Build/') || r.url().endsWith('/')) console.log(`[${label} resp] ${r.status()} ${r.url()} ${r.headers()['content-type']} ${r.headers()['content-encoding'] || ''} ${r.headers()['content-length'] || ''}`); });
  await page.goto(url);
  const t0 = Date.now();
  while (!started && Date.now() - t0 < waitMs) await page.waitForTimeout(500);
  await page.waitForTimeout(8000);
  console.log(`[${label}] iniciado=${started} en ${(Date.now() - t0) / 1000}s`);
  const html = await page.evaluate(() => document.documentElement.outerHTML.slice(0, 3000)).catch((e) => 'eval falló ' + e.message);
  console.log(`[${label} html] ${html}`);
  const jpg = await page.screenshot({ type: 'jpeg', quality: 40 }).catch(() => null);
  if (jpg) { console.log('CAPTURA_JPEG_BASE64_INICIO'); console.log(jpg.toString('base64')); console.log('CAPTURA_JPEG_BASE64_FIN'); }
  await page.close();
}

const desk = await browser.newContext({ viewport: { width: 1280, height: 720 } });
await visit(desk, 'pc-1', 150000);
await visit(desk, 'pc-2', 150000);
const phone = await browser.newContext({ ...devices['Pixel 7'] });
await visit(phone, 'cel-1', 150000);
await browser.close();
