// Prueba rápida de la versión web: abre el juego en un Chrome sin pantalla,
// espera a que arranque y muestra todo lo que el juego escribió en la consola.
// 1) Falla si el juego no llega a decir "[Juego] Juego iniciado".
// 2) Después abre el juego con "?prueba=carrera": el juego arma un garage y corre solo una carrera,
//    y después arma banco y armería, entrena tropas y mira una batalla (Etapa 4),
//    cumple misiones, abre cofres y pone skins (Etapa 5),
//    y construye micro y avión y viaja a otra provincia, a otro país y de vuelta a casa (Etapa 6).
//    Falla si no llega a decir "[Juego] Prueba de carrera OK" o si hubo errores.
// 3) Por último abre el juego con "?prueba=ciudad": arma una ciudad de muestra con todos los edificios
//    y saca fotos de lejos y de cerca (smoke-test-ciudad*.png) para ver cómo se ve.
import { chromium } from 'playwright';

const url = process.argv[2] || 'http://localhost:8000/';

const browser = await chromium.launch({
  args: ['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'],
});

async function run(pageUrl, { doneText, timeoutMs, shotFile, shotWhen, shots = [] }) {
  const page = await browser.newPage({ viewport: { width: 1280, height: 720 } });
  let done = false;
  let failed = null;
  let shotPending = false;
  const errors = [];
  const pendingShots = []; // capturas extra: { when, file }
  page.on('console', (msg) => {
    const text = msg.text();
    console.log(`[consola ${msg.type()}] ${text}`);
    if (text.includes(doneText)) done = true;
    if (shotWhen && text.includes(shotWhen)) shotPending = true;
    for (const s of shots) if (text.includes(s.when)) pendingShots.push(s.file);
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
    while (pendingShots.length > 0) {
      const file = pendingShots.shift();
      await page.screenshot({ path: file });
      console.log(`Captura guardada: ${file}`);
      await annotateSmall(page, file);
    }
    if (shotPending && !shotTaken) {
      shotTaken = true;
      await page.screenshot({ path: shotFile });
      printJpeg(await page.screenshot({ type: 'jpeg', quality: 40 }));
      if (shotFile.includes('ciudad')) await annotateSmall(page, shotFile);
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

// Deja una versión chica de la foto como aviso ("notice") del paso,
// para poder verla con la API de GitHub sin descargar el archivo de la prueba.
async function annotateSmall(page, name) {
  try {
    const full = (await page.screenshot({ type: 'png' })).toString('base64');
    const small = await page.evaluate(async (b64) => {
      const img = new Image();
      img.src = 'data:image/png;base64,' + b64;
      await img.decode();
      const c = document.createElement('canvas');
      c.width = 800; c.height = 450;
      c.getContext('2d').drawImage(img, 0, 0, 800, 450);
      return c.toDataURL('image/jpeg', 0.55).split(',')[1];
    }, full);
    console.log(`::notice title=foto ${name}::${small}`);
  } catch (e) {
    console.log(`No se pudo achicar la foto ${name}: ${e.message}`);
  }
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

if (ok) {
  // 3) Ciudad de muestra con todos los edificios, para ver cómo se ve (fotos de lejos y de cerca)
  const sep = url.includes('?') ? '&' : '?';
  const city = await run(url + sep + 'prueba=ciudad', {
    doneText: '[Juego] Prueba de ciudad OK',
    timeoutMs: 180000,
    shotFile: 'smoke-test-ciudad.png',
    shotWhen: '[Juego] Ciudad de muestra lista',
    shots: [
      { when: '[Juego] Ciudad de muestra de cerca', file: 'smoke-test-ciudad-cerca.png' },
      { when: '[Juego] Ciudad de muestra de lejos', file: 'smoke-test-ciudad-lejos.png' },
    ],
  });
  ok = check(city, 'Ciudad de muestra');
}

await browser.close();
process.exit(ok ? 0 : 1);
