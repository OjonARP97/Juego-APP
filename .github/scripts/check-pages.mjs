// Revisa que GitHub Pages entregue completos los archivos del juego publicado.
// A veces algunos servidores de GitHub quedan con copias vacías (0 bytes) y el juego no abre.
// Baja cada archivo varias veces (con y sin compresión) y falla si alguna vez llega vacío o incompleto.
const base = (process.argv[2] || '').replace(/\/?$/, '/');
const files = ['', 'Build/WebGL.loader.js', 'Build/WebGL.framework.js.unityweb', 'Build/WebGL.wasm.unityweb', 'Build/WebGL.data.unityweb'];
let bad = 0;
for (let round = 0; round < 6; round++) {
  for (const f of files) {
    const u = base + f + `?revision=${Date.now()}-${round}`;
    try {
      const r = await fetch(u, { headers: { 'accept-encoding': round % 2 ? 'identity' : 'gzip' } });
      const size = (await r.arrayBuffer()).byteLength;
      const expected = Number(r.headers.get('content-encoding') ? 0 : r.headers.get('content-length') || 0);
      const ok = r.status === 200 && size > 0 && (!expected || size === expected);
      if (!ok) bad++;
      console.log(`${ok ? 'bien ' : 'MAL  '} ${r.status} ${size} bytes ${base + f} (${r.headers.get('x-served-by') || ''})`);
    } catch (e) {
      bad++;
      console.log(`MAL   ${base + f}: ${e.message}`);
    }
  }
  await new Promise((res) => setTimeout(res, 3000));
}
if (bad) {
  console.log(`::error::GitHub Pages entregó ${bad} archivos vacíos o incompletos`);
  process.exit(1);
}
console.log('GitHub Pages entrega todos los archivos completos.');
