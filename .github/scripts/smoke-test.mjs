// Prueba rápida de la versión web: abre el juego en un Chrome sin pantalla,
// espera a que arranque y muestra todo lo que el juego escribió en la consola.
// 1) Falla si el juego no llega a decir "[Juego] Juego iniciado".
// 2) Después abre el juego con "?prueba=carrera": el juego arma un garage y corre solo una carrera,
//    y después arma banco y armería, entrena tropas y mira una batalla (Etapa 4),
//    cumple misiones, abre cofres y pone skins (Etapa 5),
//    y construye micro y avión y viaja a otra provincia, a otro país y de vuelta a casa (Etapa 6).
//    Antes revisa Valdoria: que estén todos los dibujos, las zonas del mapa, las calles y la felicidad.
// 3) Abre la ciudad de muestra con "?demo=valdoria" y saca una captura.
// 4) Abre el barrio con los dibujos nuevos de Gemini con "?demo=gemini" y saca una captura.
//    Falla si no llega a decir "[Juego] Prueba de carrera OK" o si hubo errores.
import { chromium } from 'playwright';

const url = process.argv[2] || 'http://localhost:8000/';

const browser = await chromium.launch({
  args: ['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'],
});

async function run(pageUrl, { doneText, timeoutMs, shotFile, shotWhen, viewport, phone }) {
  // phone = true: se hace pasar por un iPhone (la página de Unity usa toda la pantalla en celulares)
  const page = await browser.newPage(phone
    ? { viewport: viewport, isMobile: true, hasTouch: true, deviceScaleFactor: 2,
        userAgent: 'Mozilla/5.0 (iPhone; CPU iPhone OS 17_0 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/17.0 Mobile/15E148 Safari/604.1' }
    : { viewport: viewport || { width: 1280, height: 720 } });
  let done = false;
  let failed = null;
  let shotPending = false;
  const errors = [];
  page.on('console', (msg) => {
    const text = msg.text();
    console.log(`[consola ${msg.type()}] ${text}`);
    if (text.includes(doneText)) done = true;
    if (shotWhen && text.includes(shotWhen)) shotPending = true;
    if (msg.type() === 'error') errors.push(text);
  });
  page.on('pageerror', (err) => console.log(`[error de página] ${err.message}`));
  page.on('dialog', async (dialog) => {
    console.log(`[alerta] ${dialog.message()}`);
    failed = dialog.message();
    await dialog.dismiss();
  });

  await page.goto(pageUrl);
  const t0 = Date.now();
  let shotTaken = false;
  while (!done && !failed && Date.now() - t0 < timeoutMs) {
    await page.waitForTimeout(500);
    if (shotPending && !shotTaken) {
      shotTaken = true;
      await page.screenshot({ path: shotFile });
      printJpeg(await page.screenshot({ type: 'jpeg', quality: 40 }));
    }
  }
  if (!shotWhen) {
    await page.waitForTimeout(5000);
    await page.screenshot({ path: shotFile });
    printJpeg(await page.screenshot({ type: 'jpeg', quality: 40 }));
  } else {
    await page.waitForTimeout(1000);
  }
  await page.close();
  return { done, failed, errors };
}

function printJpeg(jpg) {
  console.log('CAPTURA_JPEG_BASE64_INICIO');
  console.log(jpg.toString('base64'));
  console.log('CAPTURA_JPEG_BASE64_FIN');
}

function check(result, what) {
  if (!result.done) {
    console.log(`::error::${what}: no terminó${result.failed ? ': ' + result.failed : ''}`);
    return false;
  }
  if (result.errors.length > 0) {
    console.log(`::error::${what}: hubo ${result.errors.length} errores. El primero: ${result.errors[0]}`);
    return false;
  }
  console.log(`${what}: bien.`);
  return true;
}

const start = await run(url, { doneText: '[Juego] Juego iniciado', timeoutMs: 180000, shotFile: 'smoke-test.png' });
let ok = check(start, 'Arranque del juego');

if (ok) {
  const sep = url.includes('?') ? '&' : '?';
  const race = await run(url + sep + 'prueba=carrera', {
    doneText: '[Juego] Prueba de carrera OK',
    timeoutMs: 420000,
    shotFile: 'smoke-test-carrera.png',
    shotWhen: '[Juego] Prueba: corriendo',
  });
  ok = check(race, 'Prueba del garage y la carrera');
}

// 3) Ciudad de muestra de Valdoria ("?demo=valdoria"): todos los dibujos juntos, para ver cómo queda.
if (ok) {
  const sep = url.includes('?') ? '&' : '?';
  const demo = await run(url + sep + 'demo=valdoria', {
    doneText: '[Juego] Demo Valdoria lista',
    timeoutMs: 240000,
    shotFile: 'smoke-test-valdoria.png',
    shotWhen: '[Juego] Demo Valdoria: foto',
  });
  ok = check(demo, 'Ciudad de muestra de Valdoria');
}

// 4) Barrio de muestra con los dibujos nuevos de Gemini ("?demo=gemini").
if (ok) {
  const sep = url.includes('?') ? '&' : '?';
  const demo = await run(url + sep + 'demo=gemini', {
    doneText: '[Juego] Demo Gemini lista',
    timeoutMs: 240000,
    shotFile: 'smoke-test-gemini.png',
    shotWhen: '[Juego] Demo Gemini: foto',
  });
  ok = check(demo, 'Barrio de muestra con los dibujos de Gemini');
}

// 5) Partida nueva vista de lejos ("?zoom=60"): para ver el pueblo sobre toda la pintura del paisaje.
if (ok) {
  const sep = url.includes('?') ? '&' : '?';
  const far = await run(url + sep + 'zoom=60', { doneText: '[Juego] Juego iniciado', timeoutMs: 180000, shotFile: 'smoke-test-lejos.png' });
  ok = check(far, 'Partida nueva vista de lejos');
}

// 5b) Partida nueva en Nova Verde ("?lugar=bosque"), de lejos: para ver los dibujos de ese país.
if (ok) {
  const sep = url.includes('?') ? '&' : '?';
  const nv = await run(url + sep + 'lugar=bosque&zoom=60', { doneText: '[Juego] Juego iniciado', timeoutMs: 180000, shotFile: 'smoke-test-nova-verde.png' });
  ok = check(nv, 'Partida nueva en Nova Verde');
}

// 6) Celular parado con el panel de un edificio abierto: que entren todos los botones.
if (ok) {
  const sep = url.includes('?') ? '&' : '?';
  const phone = await run(url + sep + 'seleccionar=1', { doneText: '[Juego] Juego iniciado', timeoutMs: 180000, shotFile: 'smoke-test-celular.png', viewport: { width: 390, height: 844 }, phone: true });
  ok = check(phone, 'Celular con el panel del edificio');
}

// 7) Garage y carrera en el celular parado: capturas para ver que todo entre y se pueda tocar.
//    El taller por dentro en 3D se saca en celular y en compu: vista general, el auto y la mesa de trabajo.
for (const [mode, what, phone, file] of [
  ['garage-celular', 'Garage celular', true, 'garage-celular'],
  ['garage-celular', 'Garage celular', false, 'garage-compu'],
  ['garage-celular&estacion=auto', 'Garage celular', true, 'garage-auto-celular'],
  ['garage-celular&estacion=auto', 'Garage celular', false, 'garage-auto-compu'],
  ['garage-celular&estacion=mesa', 'Garage celular', true, 'garage-mesa-celular'],
  ['carrera-celular', 'Carrera celular', true, 'carrera-celular'],
]) {
  if (!ok) break;
  const sep = url.includes('?') ? '&' : '?';
  const res = await run(url + sep + 'prueba=' + mode, {
    doneText: `[Juego] ${what} list`,
    timeoutMs: 240000,
    shotFile: `smoke-test-${file}.png`,
    shotWhen: `[Juego] ${what}: foto`,
    viewport: phone ? { width: 390, height: 844 } : undefined,
    phone,
  });
  ok = check(res, `${what} ${phone ? '' : 'en compu '}(captura)`);
}

await browser.close();
process.exit(ok ? 0 : 1);
