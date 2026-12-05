// Service worker: permite instalar a app e ver o último horário visto mesmo sem internet.
const VERSAO = 'epalc-v1';
const ESTATICOS = ['/', '/Horarios', '/icons/icon-192.png', '/icons/icon-512.png', '/manifest.webmanifest'];

self.addEventListener('install', e => {
  e.waitUntil(caches.open(VERSAO).then(c => c.addAll(ESTATICOS)).then(() => self.skipWaiting()));
});

self.addEventListener('activate', e => {
  e.waitUntil(
    caches.keys().then(ks => Promise.all(ks.filter(k => k !== VERSAO).map(k => caches.delete(k)))).then(() => self.clients.claim())
  );
});

// Só páginas públicas de horários ficam em cache; contas, formulário e administração nunca.
const PRIVADO = /^\/(Conta|Formulario|Gerador|Contas|Admin|Disciplinas|Professores|GestaoHorarios)(\/|$)/i;

self.addEventListener('fetch', e => {
  const req = e.request;
  if (req.method !== 'GET') return;
  const url = new URL(req.url);
  if (url.origin !== location.origin || PRIVADO.test(url.pathname)) return;

  const estatico = /\.(css|js|png|ico|webmanifest|woff2?)$/i.test(url.pathname);
  if (estatico) {
    e.respondWith(caches.match(req).then(r => r || fetch(req).then(res => {
      const copia = res.clone(); caches.open(VERSAO).then(c => c.put(req, copia)); return res;
    })));
    return;
  }
  // páginas: rede primeiro, cache se estiver sem internet
  e.respondWith(fetch(req).then(res => {
    if (res.ok) { const copia = res.clone(); caches.open(VERSAO).then(c => c.put(req, copia)); }
    return res;
  }).catch(() => caches.match(req).then(r => r || caches.match('/'))));
});
