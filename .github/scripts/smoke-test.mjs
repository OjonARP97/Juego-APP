// Prueba rápida de la versión web: abre el juego en un Chrome sin pantalla,
// espera a que arranque y muestra todo lo que el juego escribió en la consola.
// Falla si el juego no llega a decir "[Juego] Juego iniciado".
import { chromium } from 'playwright';

const url = process.argv[2] || 'http://localhost:8000/';
const timeoutMs = 180000;

const browser = await chromium.launch({
  args: ['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'],
});
const page = await browser.newPage({ viewport: { width: 1280, height: 720 } });

let started = false;
let failed = null;
page.on('console', (msg) => {
  const text = msg.text();
  console.log(`[consola ${msg.type()}] ${text}`);
  if (text.includes('[Juego] Juego iniciado')) started = true;
});
page.on('pageerror', (err) => console.log(`[error de página] ${err.message}`));
page.on('dialog', async (dialog) => {
  console.log(`[alerta] ${dialog.message()}`);
  failed = dialog.message();
  await dialog.dismiss();
});

await page.goto(url);
const t0 = Date.now();
while (!started && !failed && Date.now() - t0 < timeoutMs) {
  await page.waitForTimeout(1000);
}
await page.waitForTimeout(3000);
await page.screenshot({ path: 'smoke-test.png' });
await browser.close();

if (!started) {
  console.log(`::error::El juego no arrancó en el navegador de prueba${failed ? ': ' + failed : ''}`);
  process.exit(1);
}
console.log('El juego arrancó bien en el navegador de prueba.');
