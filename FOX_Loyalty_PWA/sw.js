// Service worker: aplikacija se otvara i bez interneta (QR kod kupca mora da radi i na kasi bez signala).
// Podaci kupca se cuvaju u aplikaciji (localStorage); ovde se cuvaju samo fajlovi aplikacije.
// Pri svakoj izmeni fajlova povecati VERZIJA_KESA - telefoni tada preuzimaju novu verziju.
const VERZIJA_KESA = 'fox-lojalnost-v1';

const FAJLOVI = [
	'./',
	'index.html',
	'app.css',
	'app.js',
	'manifest.webmanifest',
	'lib/qrcode.min.js',
	'lib/jsQR.js',
	'ikone/ikona-192.png',
	'ikone/ikona-512.png',
	'ikone/ikona-maskable-512.png',
	'ikone/apple-touch-icon.png'
];

self.addEventListener('install', e => {
	e.waitUntil(caches.open(VERZIJA_KESA).then(k => k.addAll(FAJLOVI)).then(() => self.skipWaiting()));
});

self.addEventListener('activate', e => {
	e.waitUntil(
		caches.keys()
			.then(kljucevi => Promise.all(kljucevi.filter(k => k !== VERZIJA_KESA).map(k => caches.delete(k))))
			.then(() => self.clients.claim()));
});

// Fajlovi aplikacije: prvo mreza (uvek najnovija verzija), a bez interneta iz kesa.
// Pozivi servera (/api/) se ne diraju.
self.addEventListener('fetch', e => {
	const z = e.request;
	if (z.method !== 'GET') return;
	const url = new URL(z.url);
	if (url.origin !== self.location.origin || url.pathname.includes('/api/')) return;

	e.respondWith((async () => {
		const kes = await caches.open(VERZIJA_KESA);
		const mreza = fetch(z).then(odgovor => {
			if (odgovor.ok && odgovor.type === 'basic') kes.put(z, odgovor.clone());
			return odgovor;
		});
		mreza.catch(() => { });
		try {
			return await sa_rokom(mreza, 4000);   // spora mreza: posle 4 s iz kesa
		} catch (err) {
			const sacuvano = await kes.match(z, { ignoreSearch: true });
			if (sacuvano) return sacuvano;
			try { return await mreza; } catch (e) { }   // nema u kesu - ipak sacekaj mrezu
			// otvaranje aplikacije (npr. /l/101 ili ?p=101) bez interneta - pocetna strana iz kesa
			if (z.mode === 'navigate') {
				const pocetna = await kes.match('index.html') || await kes.match('./');
				if (pocetna) return pocetna;
			}
			throw err;
		}
	})());
});

function sa_rokom(obecanje, ms) {
	return new Promise((resolve, reject) => {
		const t = setTimeout(() => reject(new Error('rok')), ms);
		obecanje.then(v => { clearTimeout(t); resolve(v); }, g => { clearTimeout(t); reject(g); });
	});
}
