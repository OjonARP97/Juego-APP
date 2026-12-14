// Diagnóstico: baja los archivos del juego publicado y cuenta cuántos bytes llegan.
const base = 'https://ojonarp97.github.io/Juego-APP/';
const files = ['', 'Build/WebGL.loader.js', 'Build/WebGL.framework.js.unityweb', 'Build/WebGL.wasm.unityweb', 'Build/WebGL.data.unityweb', 'TemplateData/style.css'];
for (let round = 0; round < 3; round++) {
  for (const f of files) {
    for (const bust of ['', `?v=${Date.now()}`]) {
      const u = base + f + bust;
      try {
        const r = await fetch(u, { headers: { 'accept-encoding': round === 1 ? 'identity' : 'gzip' } });
        const buf = Buffer.from(await r.arrayBuffer());
        const h = (k) => r.headers.get(k) || '-';
        console.log(`r${round} ${r.status} ${buf.length}B ${u} ce=${h('content-encoding')} cl=${h('content-length')} age=${h('age')} xcache=${h('x-cache')} etag=${h('etag')} lm=${h('last-modified')} served=${h('x-served-by')}`);
      } catch (e) { console.log(`r${round} ERR ${u} ${e.message}`); }
    }
  }
  await new Promise((res) => setTimeout(res, 10000));
}
