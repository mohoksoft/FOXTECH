'use strict';
// FOX Lojalnost - web aplikacija (PWA). Isti ekrani, tok i API kao FOX_Loyalty_Android (.NET MAUI).
// Spisak endpointa: FOX_Loyalty_Android\API_ENDPOINTI.md

// ============================================================================
//  PODESAVANJA (isto znacenje kao Konfiguracija.cs u Android aplikaciji)
//  Posle izmene povecati VERZIJA_KESA u sw.js, da telefoni sigurno preuzmu novu verziju.
// ============================================================================
const Konfiguracija = {
	// Adresa centralnog servera (bez /api/lojalnost na kraju - aplikacija ga dodaje sama).
	//   ""                         = DEMO rezim (izmisljeni podaci, bez servera)
	//   "/"                        = isti sajt na kome je aplikacija (server prosledjuje /api/lojalnost/ - preporuka, vidi UPUTSTVO.md)
	//   "https://api.vas-sajt.rs"  = poseban server (mora HTTPS i CORS)
	adresaServera: "",

	// Sajt sa download stranom, npr. "https://vas-sajt.rs". QR na nalepnici prodavnice je {adresaSajta}/l/{sifra}.
	// Kad je upisan, prihvataju se samo QR linkovi sa ovog sajta. Prazno = svaki link koji se zavrsava sa /l/{sifra}.
	adresaSajta: "",

	verzija: "1.0"
};

// ============================================================================
//  Formati i boje (Modeli.cs -> Format, Boje)
// ============================================================================
const Format = (function () {
	let broj, iznos;
	try {
		broj = new Intl.NumberFormat('sr-Latn-RS', { maximumFractionDigits: 0 });
		iznos = new Intl.NumberFormat('sr-Latn-RS', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
	} catch (e) {
		broj = new Intl.NumberFormat('de-DE', { maximumFractionDigits: 0 });
		iznos = new Intl.NumberFormat('de-DE', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
	}
	const dv = n => String(n).padStart(2, '0');
	return {
		broj: v => broj.format(Number(v) || 0),
		iznos: v => iznos.format(Number(v) || 0),
		// "2026-11-17T00:00:00" -> Date (lokalno vreme, kao na serveru)
		uDatum(s) {
			if (!s) return null;
			if (s instanceof Date) return s;
			const m = /^(\d{4})-(\d{2})-(\d{2})(?:[T ](\d{2}):(\d{2})(?::(\d{2}))?)?/.exec(s);
			return m ? new Date(+m[1], +m[2] - 1, +m[3], +(m[4] || 0), +(m[5] || 0), +(m[6] || 0)) : null;
		},
		datum(s) { const d = Format.uDatum(s); return d ? `${dv(d.getDate())}.${dv(d.getMonth() + 1)}.${d.getFullYear()}.` : ''; },
		datumKratko(s) { const d = Format.uDatum(s); return d ? `${dv(d.getDate())}.${dv(d.getMonth() + 1)}.` : ''; },
		vreme(d) { return `${dv(d.getHours())}:${dv(d.getMinutes())}`; },
		danIVreme(d) { return `${dv(d.getDate())}.${dv(d.getMonth() + 1)}. ${dv(d.getHours())}:${dv(d.getMinutes())}`; },
		iso(d) { return `${d.getFullYear()}-${dv(d.getMonth() + 1)}-${dv(d.getDate())}T00:00:00`; },
		samoDan(s) { const d = Format.uDatum(s); return d ? new Date(d.getFullYear(), d.getMonth(), d.getDate()).getTime() : 0; }
	};
})();

const Boje = {
	zaNivo(nivo) {
		switch ((nivo || '').toUpperCase()) {
			case 'SILVER': return '#7D8E96';
			case 'GOLD': return '#A97B1E';
			case 'PLATINUM': return '#55588F';
			default: return '#C5D0D5';
		}
	}
};

// Izracunate vrednosti naloga (MojNalog u Modeli.cs)
const Nalog = {
	trebaNovaSaglasnost: n => !!n.vazecaSaglasnostVerzija && n.vazecaSaglasnostVerzija !== n.saglasnostVerzija,
	periodPrikaz: n => n.tekuciPeriodOd ? `${Format.datumKratko(n.tekuciPeriodOd)}–${Format.datum(n.tekuciPeriodDo)}` : ''
};

// ============================================================================
//  Greska servera (ApiGreska)
// ============================================================================
class ApiGreska extends Error {
	constructor(poruka, opcije) {
		super(poruka);
		this.neovlascen = !!(opcije && opcije.neovlascen);
		this.bezVeze = !!(opcije && opcije.bezVeze);
	}
}

// Server moze da vrati "LoyaltyKod" ili "loyaltyKod" - u aplikaciji su uvek mala pocetna slova (kao PropertyNameCaseInsensitive)
function malaSlova(o) {
	if (Array.isArray(o)) return o.map(malaSlova);
	if (o && typeof o === 'object') {
		const r = {};
		for (const k of Object.keys(o)) r[k.charAt(0).toLowerCase() + k.slice(1)] = malaSlova(o[k]);
		return r;
	}
	return o;
}

// ============================================================================
//  Pozivi centralnog servera (LojalnostApi.cs)
// ============================================================================
class LojalnostApi {
	constructor(adresa) {
		this.osnova = adresa.trim().replace(/\/+$/, '') + '/api/lojalnost/';
	}

	dajProdavnicu(sifra) { return this.posalji('GET', `prodavnica/${sifra}`, null, false); }
	dajSaglasnost(prodavnica) { return this.posalji('GET', `saglasnost/${prodavnica}`, null, false); }
	registracija(z) { return this.posalji('POST', 'registracija', z, false); }
	prijava(z) { return this.posalji('POST', 'prijava', z, false); }
	ponoviKod(zahtevId) { return this.posalji('POST', 'ponovi-kod', { zahtevId }, false); }
	potvrda(zahtevId, kod) { return this.posalji('POST', 'verifikacija', { zahtevId, kod }, false); }

	dajNalog() { return this.posalji('GET', 'moj-nalog', null, true); }
	dajKupovine() { return this.posalji('GET', 'kupovine', null, true); }
	dajNovosti() { return this.posalji('GET', 'novosti', null, true); }
	dajUputstva() { return this.posalji('GET', 'uputstva', null, true); }
	dajMojuSaglasnost() { return this.posalji('GET', 'moja-saglasnost', null, true); }
	prihvatiSaglasnost(verzija) { return this.posalji('POST', 'saglasnost/prihvati', { verzija }, true); }
	odjava() { return this.posalji('POST', 'odjava', null, true, true); }

	async posalji(metod, putanja, telo, saTokenom, bezOdgovora) {
		const zaglavlja = { 'Accept': 'application/json' };
		if (telo != null) zaglavlja['Content-Type'] = 'application/json';
		if (saTokenom) {
			const token = Sesija.dajToken();
			if (!token) throw new ApiGreska('Niste prijavljeni.', { neovlascen: true });
			zaglavlja['Authorization'] = 'Bearer ' + token;
		}

		const prekid = new AbortController();
		const tajmer = setTimeout(() => prekid.abort(), 15000);
		let odgovor;
		try {
			odgovor = await fetch(this.osnova + putanja, {
				method: metod,
				headers: zaglavlja,
				body: telo != null ? JSON.stringify(telo) : undefined,
				signal: prekid.signal,
				cache: 'no-store'
			});
		} catch (e) {
			throw new ApiGreska('Nema veze sa serverom. Proverite internet i pokušajte ponovo.', { bezVeze: true });
		} finally {
			clearTimeout(tajmer);
		}

		if (odgovor.status === 401)
			throw new ApiGreska('Prijava više ne važi. Prijavite se ponovo.', { neovlascen: true });
		if (!odgovor.ok)
			throw new ApiGreska(await LojalnostApi.procitajPoruku(odgovor));
		if (bezOdgovora || odgovor.status === 204) return null;

		try {
			const podaci = malaSlova(await odgovor.json());
			if (podaci == null) throw new ApiGreska('Server je vratio prazan odgovor.');
			return podaci;
		} catch (e) {
			if (e instanceof ApiGreska) throw e;
			throw new ApiGreska('Server je vratio neočekivan odgovor.');
		}
	}

	// Server greske vraca kao { "poruka": "..." }; ako je nema, poruka po HTTP statusu
	static async procitajPoruku(odgovor) {
		try {
			const g = malaSlova(await odgovor.json());
			const p = g && (g.poruka || g.message);
			if (p && String(p).trim()) return String(p);
		} catch (e) { }
		if (odgovor.status === 404) return 'Traženi podatak ne postoji na serveru.';
		if (odgovor.status === 429) return 'Previše pokušaja. Sačekajte malo pa pokušajte ponovo.';
		return `Greška na serveru (${odgovor.status}).`;
	}
}

// ============================================================================
//  Demo rezim (DemoServis.cs) - kod za potvrdu je uvek 123456
// ============================================================================
class DemoServis {
	constructor() {
		this.prodavnica = 101;
		this.ime = 'Jelena'; this.prezime = 'Petrović'; this.email = 'jelena@primer.rs';
		this.saglasnostVerzija = '1.0';
	}
	static get kod() { return '123456'; }

	static periodOd() { const d = new Date(); return new Date(d.getFullYear(), d.getMonth() <= 5 ? 0 : 6, 1); }
	static periodDo() { const d = new Date(); return d.getMonth() <= 5 ? new Date(d.getFullYear(), 5, 30) : new Date(d.getFullYear(), 11, 31); }
	static odmah(v) { return new Promise(r => setTimeout(() => r(v), 300)); }
	static maskiraj(email) {
		const at = email.indexOf('@');
		return at <= 1 ? email : email[0] + '*'.repeat(Math.min(at - 1, 5)) + email.slice(at);
	}

	dajProdavnicu(sifra) { return DemoServis.odmah({ sifra, naziv: `FOX prodavnica ${sifra} (demo)`, mesto: 'Čačak' }); }
	dajSaglasnost() { return DemoServis.odmah(this.saglasnost()); }
	dajMojuSaglasnost() { return DemoServis.odmah(this.saglasnost()); }
	saglasnost() {
		return {
			verzija: '1.0',
			naslov: 'Saglasnost za obradu podataka o ličnosti',
			vaziOd: `${new Date().getFullYear()}-01-01T00:00:00`,
			tekst: 'Pristajem da prodavnica čuva moje ime, prezime, broj telefona, e-mail adresu i istoriju kupovina, ' +
				'radi vođenja programa lojalnosti i obračuna popusta.\n\nSaglasnost mogu da povučem u svakom trenutku u prodavnici, ' +
				'kada se moji lični podaci brišu, a računi ostaju zbog poreskih obaveza.\n\n(Demo tekst — pravi tekst se unosi u Prodavnici, Lojalnost → Promo → Saglasnost.)'
		};
	}

	registracija(z) {
		this.prodavnica = z.prodavnica; this.ime = z.ime; this.prezime = z.prezime; this.email = z.email;
		this.saglasnostVerzija = z.saglasnostVerzija;
		return DemoServis.odmah({ zahtevId: 'demo', email: DemoServis.maskiraj(z.email), vaziMinuta: 10 });
	}
	prijava(z) {
		this.prodavnica = z.prodavnica; this.email = z.email;
		return DemoServis.odmah({ zahtevId: 'demo', email: DemoServis.maskiraj(z.email), vaziMinuta: 10 });
	}
	ponoviKod(zahtevId) { return DemoServis.odmah({ zahtevId, email: DemoServis.maskiraj(this.email), vaziMinuta: 10 }); }
	async potvrda(zahtevId, kod) {
		await DemoServis.odmah();
		if (kod.trim() !== DemoServis.kod) throw new ApiGreska(`Pogrešan kod. U demo režimu kod je ${DemoServis.kod}.`);
		return { token: 'demo-token', nalog: this.nalog() };
	}

	dajNalog() { return DemoServis.odmah(this.nalog()); }
	nalog() {
		const tokeni = 18450, od = DemoServis.periodOd(), doo = DemoServis.periodDo();
		const p = this.prodavnica;
		return {
			kupacId: 1,
			loyaltyKod: `FXK${String(p % 1000).padStart(3, '0')}0000001`,
			ime: this.ime, prezime: this.prezime, email: this.email,
			prodavnica: p, prodavnicaNaziv: `FOX prodavnica ${p} (demo)`,
			aktivan: true,
			tokeniTekuci: tokeni, nivo: 'GOLD', popust: 10, nivoVaziDo: Format.iso(doo),
			sledeciNivo: 'PLATINUM', sledeciNivoPrag: 30000, doSledecegNivoa: 30000 - tokeni,
			tekuciPeriodOd: Format.iso(od), tekuciPeriodDo: Format.iso(doo),
			saglasnostVerzija: this.saglasnostVerzija, vazecaSaglasnostVerzija: '1.0'
		};
	}
	dajKupovine() {
		const pre = n => { const d = new Date(); d.setDate(d.getDate() - n); return Format.iso(d); };
		return DemoServis.odmah([
			{ datum: pre(2), iznos: 4990, tokeni: 4990, refundacija: false },
			{ datum: pre(9), iznos: 1250.50, tokeni: 1250, refundacija: true },
			{ datum: pre(15), iznos: 7800, tokeni: 7800, refundacija: false },
			{ datum: pre(30), iznos: 6910, tokeni: 6910, refundacija: false }
		]);
	}
	dajNovosti() {
		return DemoServis.odmah([
			{ id: 1, naslov: 'Nova kolekcija patika', opis: 'Stigli su novi modeli za jesen. Članovima GOLD i PLATINUM nivoa važi i popust.' },
			{ id: 2, naslov: 'Vikend akcija', opis: 'Od petka do nedelje izabrane igračke po 50% nižoj ceni.' }
		]);
	}
	dajUputstva() {
		return DemoServis.odmah({
			odeljci: [
				{ naslov: 'Kako funkcioniše', tekst: 'Svaki dinar potrošen u prodavnici donosi jedan token. Tokeni se skupljaju u dva perioda godišnje: 01.01–30.06. i 01.07–31.12. Na početku novog perioda tokeni kreću od nule.' },
				{ naslov: 'Popust', tekst: 'Popust važi za ceo račun, osim za artikle koji su već na akciji. Povraćaj robe umanjuje tokene.' },
				{ naslov: 'Privatnost', tekst: 'Čuvamo ime, prezime, telefon/e-mail i istoriju kupovina u ovoj prodavnici. Saglasnost možete povući i tražiti brisanje podataka u radnji.' }
			],
			nivoi: [
				{ naziv: 'SILVER', pragTokena: 10000, popust: 5 },
				{ naziv: 'GOLD', pragTokena: 15000, popust: 10 },
				{ naziv: 'PLATINUM', pragTokena: 30000, popust: 15 }
			],
			periodOd: Format.iso(DemoServis.periodOd()),
			periodDo: Format.iso(DemoServis.periodDo())
		});
	}
	prihvatiSaglasnost(verzija) { this.saglasnostVerzija = verzija; return DemoServis.odmah(this.nalog()); }
	odjava() { return DemoServis.odmah(null); }
}

// ============================================================================
//  Sesija (Sesija.cs): token prijave i kes poslednjih podataka (QR mora da radi i bez interneta)
// ============================================================================
const Sesija = (function () {
	const P = 'fox_';   // prefiks kljuceva u localStorage
	const kesevi = ['nalog', 'kupovine', 'novosti', 'uputstva'];
	let servis = null;

	function citaj(k) { try { return localStorage.getItem(P + k); } catch (e) { return null; } }
	function pisi(k, v) { try { localStorage.setItem(P + k, v); return true; } catch (e) { return false; } }
	function brisi(k) { try { localStorage.removeItem(P + k); } catch (e) { } }

	const S = {
		get adresaServera() { return Konfiguracija.adresaServera.trim(); },
		get demoRezim() { return S.adresaServera === ''; },

		get servis() {
			if (!servis) {
				// prijava i kes sa drugog servera (ili iz DEMO rezima) ne vaze - drugi su nalozi i podaci
				if (citaj('adresa_prijave') !== S.adresaServera) {
					S.odjavi();
					pisi('adresa_prijave', S.adresaServera);
				}
				servis = S.demoRezim ? new DemoServis() : new LojalnostApi(S.adresaServera);
			}
			return servis;
		},

		novaPrijava(token, nalog) {
			S.obrisiKes();
			pisi('token', token);
			S.sacuvaj('nalog', nalog);
			pisi('adresa_prijave', S.adresaServera);
		},
		dajToken() { return citaj('token'); },
		prijavljen() { S.servis; return !!S.dajToken(); },
		odjavi() { brisi('token'); S.obrisiKes(); },
		obrisiKes() { kesevi.forEach(k => brisi('kes_' + k)); },

		sacuvaj(ime, vrednost) { pisi('kes_' + ime, JSON.stringify({ vreme: Date.now(), podaci: vrednost })); },
		ucitaj(ime) { try { const v = JSON.parse(citaj('kes_' + ime)); return v ? v.podaci : null; } catch (e) { return null; } },
		vremeKesa(ime) { try { const v = JSON.parse(citaj('kes_' + ime)); return v ? new Date(v.vreme) : null; } catch (e) { return null; } },

		opisUredjaja() {
			const ua = navigator.userAgent || '';
			let m;
			if ((m = /iPhone OS (\d+)_(\d+)/.exec(ua))) return `iPhone (iOS ${m[1]}.${m[2]}) · web`;
			if (/iPad/.test(ua) || (/Macintosh/.test(ua) && navigator.maxTouchPoints > 1)) return 'iPad · web';
			if ((m = /Android ([\d.]+);\s*([^;)]+)/.exec(ua))) return `${m[2].trim()} (Android ${m[1]}) · web`;
			if (/Windows/.test(ua)) return 'Windows · web';
			if (/Macintosh/.test(ua)) return 'Mac · web';
			return 'Web pregledač';
		}
	};
	return S;
})();

// ============================================================================
//  QR sa nalepnice prodavnice (KodProdavnice u Pomocno.cs)
//  Link ka download strani sajta sa sifrom na kraju (npr. https://sajt.rs/l/101), "FOXSTORE|101" (stari oblik) ili sama sifra.
// ============================================================================
const KodProdavnice = {
	procitaj(tekst) {
		const t = (tekst || '').trim();
		if (!t) return null;
		let m = /^FOXSTORE\|(\d{1,5})$/i.exec(t);
		if (!m && KodProdavnice.linkSaNasegSajta(t)) m = /\/l\/(\d{1,5})\/?(\?.*)?$/i.exec(t);
		if (!m) m = /^(\d{1,5})$/.exec(t);
		const sifra = m ? parseInt(m[1], 10) : 0;
		return sifra > 0 ? sifra : null;
	},
	linkSaNasegSajta(t) {
		const sajt = Konfiguracija.adresaSajta.trim();
		if (!sajt) return true;   // sajt jos nije upisan - prihvata se svaki link /l/sifra
		try {
			const link = new URL(t);
			const nas = new URL(sajt.includes('://') ? sajt : 'https://' + sajt);
			const domen = h => h.toLowerCase().replace(/^www\./, '');
			return domen(link.hostname) === domen(nas.hostname);
		} catch (e) { return false; }
	}
};

// ============================================================================
//  QR kod kupca (QrSlika u Pomocno.cs) - kasa ga cita skenerom kao tekst
// ============================================================================
function qrSlika(tekst) {
	const qr = qrcode(0, 'M');
	qr.addData(tekst);
	qr.make();
	const n = qr.getModuleCount(), celija = 8, margina = 4 * celija;
	const c = document.createElement('canvas');
	c.width = c.height = n * celija + 2 * margina;
	const g = c.getContext('2d');
	g.fillStyle = '#fff';
	g.fillRect(0, 0, c.width, c.height);
	g.fillStyle = '#000';
	for (let r = 0; r < n; r++)
		for (let k = 0; k < n; k++)
			if (qr.isDark(r, k)) g.fillRect(margina + k * celija, margina + r * celija, celija, celija);
	c.className = 'qr';
	c.setAttribute('role', 'img');
	c.setAttribute('aria-label', 'QR kod ' + tekst);
	return c;
}

// Ekran ostaje upaljen dok je QR prikazan (web strana ne moze da pojaca osvetljenje kao Android aplikacija)
const Budan = (function () {
	let brava = null, zeli = false;
	async function uzmi() {
		if (!zeli || brava || !('wakeLock' in navigator) || document.visibilityState !== 'visible') return;
		try {
			brava = await navigator.wakeLock.request('screen');
			brava.addEventListener('release', () => { brava = null; });
		} catch (e) { brava = null; }
	}
	document.addEventListener('visibilitychange', uzmi);
	return {
		ukljuci() { zeli = true; uzmi(); },
		iskljuci() { zeli = false; if (brava) { brava.release().catch(() => { }); brava = null; } }
	};
})();

// ============================================================================
//  Delovi ekrana (Ui.cs)
// ============================================================================
function el(tag, svojstva, ...deca) {
	const e = document.createElement(tag);
	if (svojstva) {
		for (const k of Object.keys(svojstva)) {
			const v = svojstva[k];
			if (v == null || v === false) continue;
			if (k === 'klasa') e.className = v;
			else if (k === 'tekst') e.textContent = v;
			else if (k === 'html') e.innerHTML = v;   // samo za staticne SVG ikone iz ovog fajla
			else if (k === 'naclick') e.addEventListener('click', v);
			else e.setAttribute(k, v === true ? '' : v);
		}
	}
	for (const d of deca.flat()) {
		if (d == null || d === false) continue;
		e.append(d instanceof Node ? d : document.createTextNode(String(d)));
	}
	return e;
}

const Ikone = {
	nazad: '<svg viewBox="0 0 24 24" width="24" height="24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><path d="M15 5l-7 7 7 7"/></svg>',
	osvezi: '<svg viewBox="0 0 24 24" width="22" height="22" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><path d="M20 11a8 8 0 1 0-2.3 5.7"/><path d="M20 4v7h-7"/></svg>',
	kod: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><rect x="3" y="3" width="7" height="7" rx="1"/><rect x="14" y="3" width="7" height="7" rx="1"/><rect x="3" y="14" width="7" height="7" rx="1"/><path d="M14 14h3v3h-3zM18 18h3v3h-3zM14 20h2M20 14v2"/></svg>',
	kupovine: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round"><path d="M6 3h12v18l-3-2-3 2-3-2-3 2z"/><path d="M9 8h6M9 12h6M9 16h4"/></svg>',
	novosti: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linejoin="round"><path d="M3 10v4h4l6 4V6L7 10z"/><path d="M16 9a4 4 0 0 1 0 6M19 6a8 8 0 0 1 0 12" stroke-linecap="round"/></svg>',
	uputstva: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round"><circle cx="12" cy="12" r="9"/><path d="M12 11v6M12 7.5v.5"/></svg>',
	podeli: '<svg class="ikona-podeli" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M12 3v12M8 7l4-4 4 4"/><path d="M5 11v9h14v-9"/></svg>'
};

const Ui = {
	naslov: t => el('h1', { klasa: 'naslov', tekst: t }),
	podnaslov: t => el('h2', { klasa: 'podnaslov', tekst: t }),
	sitno: (t = '') => el('p', { klasa: 'sitno', tekst: t }),
	greska: () => el('p', { klasa: 'greska', role: 'alert' }),
	prikaziGresku(l, poruka) { l.textContent = poruka || ''; },
	kartica: (...deca) => el('div', { klasa: 'kartica' }, ...deca),
	dugme(tekst, klik, klasa) {
		const b = el('button', { type: 'button', klasa: 'dugme' + (klasa ? ' ' + klasa : ''), tekst });
		b.addEventListener('click', async () => {
			if (b.disabled) return;
			b.disabled = true;
			try { await klik(); } finally { b.disabled = false; }
		});
		return b;
	},
	link(tekst, klik) {
		const b = el('button', { type: 'button', klasa: 'link', tekst });
		b.addEventListener('click', () => klik());
		return b;
	},
	polje(o = {}) {
		return el('input', {
			klasa: 'polje' + (o.klasa ? ' ' + o.klasa : ''),
			type: o.tip || 'text',
			inputmode: o.inputmode, placeholder: o.placeholder, autocomplete: o.autocomplete || 'off',
			autocapitalize: o.autocapitalize || 'off', maxlength: o.maxlength, spellcheck: 'false', enterkeyhint: o.enter
		});
	},
	poljeSaNazivom: (naziv, polje) => el('label', { klasa: 'polje-naziv' }, el('span', { tekst: naziv }), polje),
	ucitavanje: () => el('div', { klasa: 'ucitavanje sakriveno' }),
	radi(u, radi) { u.classList.toggle('sakriveno', !radi); },
	napomena: (tekst, crvena) => el('div', { klasa: 'napomena' + (crvena ? ' crvena' : ''), tekst }),
	redLevoDesno: (levo, desno) => el('div', { klasa: 'red-levo-desno' }, levo, desno),
	oznakaNivoa(nivo, popust) {
		const ima = !!nivo;
		return el('div', null, el('span', {
			klasa: 'nivo' + (ima ? '' : ' bez'),
			style: 'background:' + Boje.zaNivo(nivo),
			tekst: ima ? `${nivo} · ${Format.broj(popust)}% popusta` : 'Još bez nivoa'
		}));
	},
	// Enter u polju = klik na dugme
	naEnter(polje, akcija) {
		polje.addEventListener('keydown', e => { if (e.key === 'Enter') { e.preventDefault(); polje.blur(); akcija(); } });
	}
};

// Poruka i pitanje (DisplayAlert)
const Dijalog = {
	prikazi(naslov, tekst, dugmad) {
		return new Promise(resolve => {
			const d = document.getElementById('dijalog');
			const zatvori = v => { d.classList.add('sakriveno'); d.replaceChildren(); resolve(v); };
			d.replaceChildren(el('div', { klasa: 'prozor', role: 'dialog', 'aria-modal': 'true' },
				Ui.podnaslov(naslov),
				el('p', { klasa: 'sitno', style: 'font-size:15px;color:var(--tekst)', tekst }),
				el('div', { klasa: 'dugmad' }, dugmad.map(b =>
					el('button', { type: 'button', klasa: 'dugme' + (b.sporedno ? ' okvir' : ''), tekst: b.tekst, naclick: () => zatvori(b.vrednost) })))));
			d.classList.remove('sakriveno');
		});
	},
	obavesti: (naslov, tekst) => Dijalog.prikazi(naslov, tekst, [{ tekst: 'U redu', vrednost: true }]),
	pitaj: (naslov, tekst, da, ne) => Dijalog.prikazi(naslov, tekst, [{ tekst: ne, vrednost: false, sporedno: true }, { tekst: da, vrednost: true }])
};

// ============================================================================
//  Navigacija: stek ekrana + dugme "nazad" telefona (history)
//  Ekran = { naslov, podnaslov?, koren (DOM), tabovi?, osvezi?, pokazi?(), sakrij?() }
// ============================================================================
const Nav = {
	stek: [],
	posleNazad: null,
	cekaPostavi: false,
	get trenutni() { return this.stek[this.stek.length - 1]; },

	// novi pocetak (prijava ili glavni ekran) - brise prethodne ekrane
	postavi(ekran) {
		const visak = this.stek.length - 1;
		this.sakrijTrenutni();
		this.stek = [ekran];
		this.prikazi();
		if (visak > 0) { this.cekaPostavi = true; history.go(-visak); }
		else history.replaceState({ n: 1 }, '');
	},
	idi(ekran) {
		this.sakrijTrenutni();
		this.stek.push(ekran);
		history.pushState({ n: this.stek.length }, '');
		this.prikazi();
	},
	nazad(posle) {
		if (this.stek.length <= 1) { if (posle) posle(); return; }
		this.posleNazad = posle || null;
		history.back();
	},
	naPopState(ev) {
		if (this.cekaPostavi) { this.cekaPostavi = false; history.replaceState({ n: 1 }, ''); return; }
		const n = Math.max(1, (ev.state && ev.state.n) || 1);
		if (n < this.stek.length) {
			this.sakrijTrenutni();
			while (this.stek.length > n) this.stek.pop();
			this.prikazi();
		}
		const p = this.posleNazad;
		this.posleNazad = null;
		if (p) p();
	},
	sakrijTrenutni() {
		const t = this.trenutni;
		if (!t) return;
		t.skrol = document.getElementById('sadrzaj').scrollTop;
		if (t.sakrij) t.sakrij();
	},
	prikazi() {
		const t = this.trenutni;
		this.zaglavlje();
		document.getElementById('tabovi').classList.toggle('sakriveno', !t.tabovi);
		const s = document.getElementById('sadrzaj');
		s.replaceChildren(t.koren);
		s.scrollTop = t.skrol || 0;
		if (t.pokazi) t.pokazi();
	},
	zaglavlje() {
		const t = this.trenutni, z = document.getElementById('zaglavlje');
		z.replaceChildren();
		if (this.stek.length > 1)
			z.append(el('button', { type: 'button', klasa: 'ikona-dugme', 'aria-label': 'Nazad', html: Ikone.nazad, naclick: () => this.nazad() }));
		const podnaslov = typeof t.podnaslov === 'function' ? t.podnaslov() : t.podnaslov;
		z.append(el('div', { klasa: 'tekst' },
			el('div', { klasa: 'naslov', tekst: t.naslov }),
			podnaslov ? el('div', { klasa: 'podnaslov', tekst: podnaslov }) : null,
			Sesija.demoRezim ? el('div', { klasa: 'demo', tekst: 'DEMO režim — podaci su izmišljeni' }) : null));
		if (t.osvezi) {
			this.dugmeOsvezi = el('button', { type: 'button', klasa: 'ikona-dugme' + (this.vrtiSe ? ' vrti' : ''), 'aria-label': 'Osveži', html: Ikone.osvezi, naclick: () => t.osvezi() });
			z.append(this.dugmeOsvezi);
		} else this.dugmeOsvezi = null;
	},
	vrtiSe: false,
	vrti(da) { this.vrtiSe = da; if (this.dugmeOsvezi) this.dugmeOsvezi.classList.toggle('vrti', da); }
};
window.addEventListener('popstate', e => Nav.naPopState(e));

// ============================================================================
//  App (App.xaml.cs)
// ============================================================================
const App = {
	idiNaGlavnu() { Nav.postavi(glavniEkran()); },
	idiNaPrijavu(poruka) { Nav.postavi(dobrodosliEkran(poruka)); },
	// token vise ne vazi (odjava na drugom mestu, kupac obrisan...) - nazad na prijavu
	obradiOdjavu(e) {
		if (e instanceof ApiGreska && e.neovlascen) {
			Sesija.odjavi();
			App.idiNaPrijavu(e.message);
			return true;
		}
		return false;
	},
	poruka(e) { return e instanceof ApiGreska ? e.message : 'Došlo je do greške. Pokušajte ponovo.'; }
};

// Ugradnja na pocetni ekran
const Ugradnja = {
	ponuda: null,   // Android/Chrome: dogadjaj "beforeinstallprompt"
	get ios() { return /iPhone|iPad|iPod/.test(navigator.userAgent) || (/Macintosh/.test(navigator.userAgent) && navigator.maxTouchPoints > 1); },
	get ugradjena() { return window.matchMedia('(display-mode: standalone)').matches || navigator.standalone === true; }
};
window.addEventListener('beforeinstallprompt', e => {
	e.preventDefault();
	Ugradnja.ponuda = e;
	document.querySelectorAll('.dugme-ugradi').forEach(b => b.classList.remove('sakriveno'));
});

// ============================================================================
//  Registracija (Registracija.cs): 1 dobrodoslica -> 2 QR prodavnice -> 3 podaci i saglasnost -> 4 kod iz mejla
// ============================================================================
const kameraPodrzana = () => !!(window.isSecureContext && navigator.mediaDevices && navigator.mediaDevices.getUserMedia);

function dobrodosliEkran(poruka) {
	const txtSifra = Ui.polje({ placeholder: 'npr. 101', inputmode: 'numeric', maxlength: 5, enter: 'go' });
	const lblGreska = Ui.greska(), ucitavanje = Ui.ucitavanje();
	const kamera = kameraPodrzana();

	// sifra iz linka (/l/101 ili ?p=101) - kad je strana otvorena sa QR nalepnice
	const izLinka = KodProdavnice.procitaj(location.href) || parseInt(new URLSearchParams(location.search).get('p'), 10);
	if (izLinka > 0) txtSifra.value = String(izLinka);

	async function nastavi(tekst) {
		Ui.prikaziGresku(lblGreska, null);
		const sifra = KodProdavnice.procitaj(tekst);
		if (sifra == null) {
			Ui.prikaziGresku(lblGreska, 'Ovo nije QR kod FOX prodavnice. Skenirajte nalepnicu prodavnice ili upišite njenu šifru.');
			return;
		}
		Ui.radi(ucitavanje, true);
		try {
			const p = await Sesija.servis.dajProdavnicu(sifra);
			Nav.idi(prodavnicaEkran(p));
		} catch (e) { Ui.prikaziGresku(lblGreska, App.poruka(e)); }
		finally { Ui.radi(ucitavanje, false); }
	}

	function skeniraj() {
		Ui.prikaziGresku(lblGreska, null);
		Nav.idi(skenerEkran(
			tekst => Nav.nazad(() => nastavi(tekst)),
			greska => Nav.nazad(() => Ui.prikaziGresku(lblGreska, greska))));
	}

	Ui.naEnter(txtSifra, () => nastavi(txtSifra.value));

	// iPhone u Safariju: prvo dodati na pocetni ekran (prijava iz Safarija se ne prenosi u aplikaciju na pocetnom ekranu)
	let ugradnja = null;
	if (!Ugradnja.ugradjena && Ugradnja.ios) {
		ugradnja = el('div', { klasa: 'ugradnja' },
			Ui.podnaslov('Dodajte aplikaciju na početni ekran'),
			el('ol', null,
				el('li', null, 'Dodirnite ', el('span', { html: Ikone.podeli }), ' ', el('b', { tekst: 'Podeli' }), ' (dole ili gore u Safariju).'),
				el('li', null, 'Izaberite ', el('b', { tekst: '„Dodaj na početni ekran“' }), '.'),
				el('li', null, 'Otvorite ', el('b', { tekst: 'FOX Lojalnost' }), ' sa početnog ekrana i tamo se registrujte.')),
			Ui.sitno('Ako se registrujete ovde u pregledaču, prijava se neće preneti u aplikaciju na početnom ekranu.'));
	} else if (!Ugradnja.ugradjena) {
		ugradnja = Ui.dugme('Instaliraj aplikaciju na telefon', async () => {
			const p = Ugradnja.ponuda;
			if (!p) return;
			p.prompt();
			try { await p.userChoice; } catch (e) { }
			Ugradnja.ponuda = null;
			document.querySelectorAll('.dugme-ugradi').forEach(b => b.classList.add('sakriveno'));
		}, 'okvir dugme-ugradi' + (Ugradnja.ponuda ? '' : ' sakriveno'));
	}

	const koren = el('div', { klasa: 'telo' },
		poruka ? el('p', { klasa: 'greska', tekst: poruka }) : null,
		ugradnja,
		Ui.naslov('Dobrodošli'),
		Ui.sitno('Skenirajte QR kod sa nalepnice prodavnice (isti kod sa kog ste otvorili aplikaciju). Tako se nalog vezuje za tu prodavnicu.'),
		kamera ? Ui.dugme('Skeniraj QR kod prodavnice', skeniraj) : null,
		Ui.kartica(
			Ui.sitno(kamera ? 'Ili upišite šifru prodavnice sa nalepnice:' : 'Upišite šifru prodavnice sa nalepnice:'),
			txtSifra,
			Ui.dugme('Nastavi', () => nastavi(txtSifra.value))),
		lblGreska,
		ucitavanje);

	return { naslov: 'Registracija · korak 1 od 4', koren };
}

// Kamera za QR kod prodavnice (SkenerPage)
function skenerEkran(procitan, greska) {
	const video = el('video', { playsinline: true, muted: true, autoplay: true });
	video.muted = true;
	const platno = document.createElement('canvas');
	const g = platno.getContext('2d', { willReadFrequently: true });
	let tok = null, tajmer = null, gotovo = false, detektor = null;

	if ('BarcodeDetector' in window) {
		try { detektor = new BarcodeDetector({ formats: ['qr_code'] }); } catch (e) { detektor = null; }
	}

	function stani() {
		gotovo = true;
		clearTimeout(tajmer);
		if (tok) tok.getTracks().forEach(t => t.stop());
		tok = null;
		video.srcObject = null;
	}

	async function citaj() {
		if (gotovo) return;
		let tekst = null;
		try {
			if (video.readyState >= 2 && video.videoWidth > 0) {
				if (detektor) {
					const r = await detektor.detect(video);
					if (r.length) tekst = r[0].rawValue;
				} else {
					const s = Math.min(1, 640 / Math.max(video.videoWidth, video.videoHeight));
					platno.width = Math.round(video.videoWidth * s);
					platno.height = Math.round(video.videoHeight * s);
					g.drawImage(video, 0, 0, platno.width, platno.height);
					const slika = g.getImageData(0, 0, platno.width, platno.height);
					const r = jsQR(slika.data, slika.width, slika.height, { inversionAttempts: 'dontInvert' });
					if (r && r.data) tekst = r.data;
				}
			}
		} catch (e) { detektor = null; }   // BarcodeDetector ne radi - nastavlja se sa jsQR
		if (gotovo) return;
		if (tekst) { stani(); procitan(tekst); return; }
		tajmer = setTimeout(citaj, 150);
	}

	return {
		naslov: 'Skeniranje',
		koren: el('div', { klasa: 'telo' },
			el('div', { klasa: 'skener' }, video, el('div', { klasa: 'okvir-qr' })),
			el('p', { klasa: 'sitno', style: 'text-align:center', tekst: 'Usmerite kameru na QR kod sa nalepnice prodavnice.' })),
		async pokazi() {
			gotovo = false;
			try {
				tok = await navigator.mediaDevices.getUserMedia({ video: { facingMode: { ideal: 'environment' } }, audio: false });
				if (gotovo) { tok.getTracks().forEach(t => t.stop()); return; }
				video.srcObject = tok;
				await video.play().catch(() => { });
				citaj();
			} catch (e) {
				stani();
				greska('Aplikacija nema dozvolu za kameru. Upišite šifru prodavnice ručno' +
					(Ugradnja.ios ? ' ili dozvolite kameru u Podešavanjima telefona.' : ' ili dozvolite kameru u podešavanjima pregledača.'));
			}
		},
		sakrij: stani
	};
}

function prodavnicaEkran(p) {
	return {
		naslov: 'Registracija · korak 2 od 4',
		koren: el('div', { klasa: 'telo' },
			el('div', { klasa: 'kartica', style: 'text-align:center;padding:24px 16px' },
				el('div', { style: 'font-family:"Courier New",monospace;font-size:15px;color:var(--slate)', tekst: `Šifra prodavnice: ${p.sifra}` }),
				el('div', { klasa: 'sitno', tekst: 'QR prodavnice je očitan' })),
			el('p', { style: 'margin:0;font-size:15px' }, 'Nalog se vezuje za ', el('b', { tekst: p.naziv }), p.mesto ? `, ${p.mesto}.` : '.'),
			Ui.dugme('Nova registracija', () => Nav.idi(registracijaEkran(p))),
			Ui.sitno('Već ste upisani u programu lojalnosti (u prodavnici ili na drugom telefonu)?'),
			Ui.link('Prijava postojećeg kupca', () => Nav.idi(prijavaEkran(p))))
	};
}

function registracijaEkran(p) {
	const txtIme = Ui.polje({ autocomplete: 'given-name', autocapitalize: 'words' });
	const txtPrezime = Ui.polje({ autocomplete: 'family-name', autocapitalize: 'words' });
	const txtEmail = Ui.polje({ tip: 'email', inputmode: 'email', autocomplete: 'email' });
	const txtTelefon = Ui.polje({ tip: 'tel', inputmode: 'tel', autocomplete: 'tel' });
	const chkSaglasnost = el('input', { type: 'checkbox' });
	const lblSaglasnost = el('span', { tekst: 'Saglasan sam sa obradom podataka radi programa lojalnosti.' });
	const lblGreska = Ui.greska(), ucitavanje = Ui.ucitavanje();
	let saglasnost = null;

	async function ucitajSaglasnost() {
		try {
			saglasnost = await Sesija.servis.dajSaglasnost(p.sifra);
			lblSaglasnost.textContent = `Saglasan sam sa obradom podataka radi programa lojalnosti (uslovi, verzija ${saglasnost.verzija}).`;
			return true;
		} catch (e) {
			Ui.prikaziGresku(lblGreska, App.poruka(e));
			return false;
		}
	}

	async function prikaziSaglasnost() {
		if (!saglasnost && !await ucitajSaglasnost()) return;
		Nav.idi(saglasnostEkran(saglasnost, null));
	}

	async function registruj() {
		const ime = txtIme.value.trim(), prezime = txtPrezime.value.trim();
		const email = txtEmail.value.trim(), telefon = txtTelefon.value.trim();
		const greska =
			!ime || !prezime ? 'Unesite ime i prezime.' :
			!email.includes('@') || !email.includes('.') ? 'Unesite ispravnu e-mail adresu — na nju stiže kod za potvrdu.' :
			!chkSaglasnost.checked ? 'Potrebna je saglasnost za obradu podataka.' : null;
		Ui.prikaziGresku(lblGreska, greska);
		if (greska) return;
		if (!saglasnost && !await ucitajSaglasnost()) return;

		Ui.radi(ucitavanje, true);
		try {
			const k = await Sesija.servis.registracija({
				prodavnica: p.sifra, ime, prezime, email,
				telefon: telefon || undefined,
				saglasnostVerzija: saglasnost.verzija,
				uredjaj: Sesija.opisUredjaja()
			});
			Nav.idi(potvrdaEkran(k));
		} catch (e) { Ui.prikaziGresku(lblGreska, App.poruka(e)); }
		finally { Ui.radi(ucitavanje, false); }
	}

	let ucitano = false;
	return {
		naslov: 'Registracija · korak 3 od 4',
		koren: el('div', { klasa: 'telo' },
			Ui.naslov('Vaši podaci'),
			Ui.poljeSaNazivom('Ime', txtIme),
			Ui.poljeSaNazivom('Prezime', txtPrezime),
			Ui.poljeSaNazivom('E-mail (na njega stiže kod za potvrdu)', txtEmail),
			Ui.poljeSaNazivom('Broj telefona (nije obavezan)', txtTelefon),
			el('label', { klasa: 'saglasnost-red' }, chkSaglasnost, lblSaglasnost),
			Ui.link('Pročitaj uslove saglasnosti', prikaziSaglasnost),
			lblGreska,
			ucitavanje,
			Ui.dugme('Registruj se', registruj)),
		pokazi() { if (!ucitano) { ucitano = true; ucitajSaglasnost(); } }
	};
}

function prijavaEkran(p) {
	const txtEmail = Ui.polje({ tip: 'email', inputmode: 'email', autocomplete: 'email', enter: 'send' });
	const lblGreska = Ui.greska(), ucitavanje = Ui.ucitavanje();

	async function posalji() {
		const email = txtEmail.value.trim();
		if (!email.includes('@')) { Ui.prikaziGresku(lblGreska, 'Unesite ispravnu e-mail adresu.'); return; }
		Ui.prikaziGresku(lblGreska, null);
		Ui.radi(ucitavanje, true);
		try {
			const k = await Sesija.servis.prijava({ prodavnica: p.sifra, email, uredjaj: Sesija.opisUredjaja() });
			Nav.idi(potvrdaEkran(k));
		} catch (e) { Ui.prikaziGresku(lblGreska, App.poruka(e)); }
		finally { Ui.radi(ucitavanje, false); }
	}
	Ui.naEnter(txtEmail, posalji);

	return {
		naslov: 'Prijava · korak 3 od 4',
		koren: el('div', { klasa: 'telo' },
			Ui.naslov('Prijava postojećeg kupca'),
			Ui.sitno(`Upišite e-mail adresu koju ste dali u prodavnici ${p.naziv}. Na nju šaljemo kod za potvrdu.`),
			Ui.poljeSaNazivom('E-mail', txtEmail),
			Ui.sitno('Ako u prodavnici niste dali e-mail, zamolite prodavca da ga doda u vaše podatke.'),
			lblGreska,
			ucitavanje,
			Ui.dugme('Pošalji kod', posalji))
	};
}

function potvrdaEkran(k) {
	let zahtev = k;
	const txtKod = Ui.polje({ klasa: 'kod', placeholder: '6 cifara', inputmode: 'numeric', autocomplete: 'one-time-code', maxlength: 6, enter: 'done' });
	const lblOpis = Ui.sitno(), lblGreska = Ui.greska(), ucitavanje = Ui.ucitavanje();

	function prikaziOpis() {
		lblOpis.textContent = `Poslali smo kod na ${zahtev.email}.` +
			(zahtev.vaziMinuta > 0 ? ` Kod važi ${zahtev.vaziMinuta} minuta.` : '') +
			(Sesija.demoRezim ? ` Demo kod je ${DemoServis.kod}.` : '');
	}
	prikaziOpis();

	async function potvrdi() {
		const kod = txtKod.value.trim();
		if (!kod) { Ui.prikaziGresku(lblGreska, 'Upišite kod iz poruke.'); return; }
		Ui.prikaziGresku(lblGreska, null);
		Ui.radi(ucitavanje, true);
		try {
			const o = await Sesija.servis.potvrda(zahtev.zahtevId, kod);
			Sesija.novaPrijava(o.token, o.nalog);
			App.idiNaGlavnu();
		} catch (e) { Ui.prikaziGresku(lblGreska, App.poruka(e)); }
		finally { Ui.radi(ucitavanje, false); }
	}

	async function ponoviKod() {
		Ui.prikaziGresku(lblGreska, null);
		Ui.radi(ucitavanje, true);
		try {
			zahtev = await Sesija.servis.ponoviKod(zahtev.zahtevId);
			prikaziOpis();
			await Dijalog.obavesti('Kod je poslat', `Novi kod je poslat na ${zahtev.email}.`);
		} catch (e) { Ui.prikaziGresku(lblGreska, App.poruka(e)); }
		finally { Ui.radi(ucitavanje, false); }
	}
	Ui.naEnter(txtKod, potvrdi);

	return {
		naslov: 'Potvrda · korak 4 od 4',
		koren: el('div', { klasa: 'telo' },
			Ui.naslov('Potvrda e-mail adrese'),
			lblOpis,
			Ui.poljeSaNazivom('Kod iz poruke', txtKod),
			lblGreska,
			ucitavanje,
			Ui.dugme('Potvrdi', potvrdi),
			Ui.sitno('Poruka nije stigla? Proverite i folder za neželjenu poštu (Spam).'),
			Ui.link('Pošalji kod ponovo', ponoviKod))
	};
}

// Tekst saglasnosti. prihvati != null: kupac mora da prihvati novu verziju (posle izmene u Prodavnici)
function saglasnostEkran(s, prihvati) {
	const lblGreska = Ui.greska();
	return {
		naslov: 'Uslovi korišćenja',
		koren: el('div', { klasa: 'telo' },
			Ui.naslov(s.naslov || 'Saglasnost'),
			Ui.sitno(`Verzija ${s.verzija}` + (s.vaziOd ? `, važi od ${Format.datum(s.vaziOd)}` : '')),
			el('p', { klasa: 'tekst-uslova', tekst: s.tekst }),
			prihvati ? lblGreska : null,
			prihvati ? Ui.dugme('Prihvatam', async () => {
				try {
					await prihvati();
					Nav.nazad();
				} catch (e) { if (!App.obradiOdjavu(e)) Ui.prikaziGresku(lblGreska, App.poruka(e)); }
			}) : null,
			prihvati ? Ui.sitno('Ako ne prihvatate nove uslove, možete povući saglasnost u prodavnici.') : null,
			Ui.link('Zatvori', () => Nav.nazad()))
	};
}

// ============================================================================
//  Glavni ekrani prijavljenog kupca (Glavne.cs) - donja navigacija: Moj kod / Kupovine / Novosti / Uputstva
//  Svaki prvo prikaze poslednje sacuvane podatke, pa ih osvezi sa servera. Bez interneta ostaju sacuvani podaci.
// ============================================================================
function glavnaStranica(kes, poziv, prikazi) {
	const s = { koren: el('div', { klasa: 'telo' }), ucitava: false, prikazano: false };

	s.prikazi = (podaci, napomena) => {
		s.prikazano = true;
		const deca = prikazi(podaci, napomena, s);
		s.koren.replaceChildren(...[napomena ? Ui.napomena(napomena) : null, ...deca].filter(Boolean));
	};

	s.ucitaj = async () => {
		if (s.ucitava) return;
		s.ucitava = true;
		Nav.vrti(true);
		try {
			if (!s.prikazano) {
				const sacuvano = Sesija.ucitaj(kes);
				if (sacuvano) s.prikazi(sacuvano, null);
				else s.koren.replaceChildren(el('div', { klasa: 'ucitavanje veliko' }));
			}
			const podaci = await poziv();
			Sesija.sacuvaj(kes, podaci);
			s.prikazi(podaci, null);
		} catch (e) {
			if (App.obradiOdjavu(e)) return;
			const sacuvano = Sesija.ucitaj(kes), vreme = Sesija.vremeKesa(kes);
			if (sacuvano)
				s.prikazi(sacuvano, `${App.poruka(e)} Prikazani su podaci od ${vreme ? Format.danIVreme(vreme) : ''}.`);
			else {
				s.prikazano = false;
				s.koren.replaceChildren(Ui.napomena(App.poruka(e)), Ui.sitno('Dodirnite ↻ gore desno da pokušate ponovo.'));
			}
		} finally {
			s.ucitava = false;
			Nav.vrti(false);
		}
	};
	return s;
}

function mojKodStranica() {
	const s = glavnaStranica('nalog', () => Sesija.servis.dajNalog(), prikazi);

	function prikazi(n) {
		if (Nav.trenutni && Nav.trenutni.tabovi) Nav.zaglavlje();   // naziv prodavnice u zaglavlju
		const napredak = n.sledeciNivo == null ? 1 : n.sledeciNivoPrag > 0 ? Math.min(1, n.tokeniTekuci / n.sledeciNivoPrag) : 0;
		const deca = [
			Ui.naslov(`Zdravo, ${n.ime || ''}`),
			Ui.oznakaNivoa(n.nivo, n.popust),

			// QR kod - kasa ga skenira u polje "Artikal"
			Ui.kartica(el('div', { klasa: 'qr-blok' },
				qrSlika(n.loyaltyKod),
				el('div', { klasa: 'kod', tekst: n.loyaltyKod }),
				Ui.sitno('Pokažite kod na kasi pre plaćanja'))),

			// tokeni i napredak do sledeceg nivoa
			Ui.kartica(
				Ui.redLevoDesno(Ui.sitno('Tokeni ' + Nalog.periodPrikaz(n)), Ui.sitno('1 token = 1 dinar')),
				el('p', { klasa: 'tokeni', tekst: Format.broj(n.tokeniTekuci) }),
				el('div', { klasa: 'traka' }, el('div', { style: `width:${Math.round(napredak * 100)}%` })),
				n.sledeciNivo != null
					? Ui.redLevoDesno(Ui.sitno(`Još ${Format.broj(n.doSledecegNivoa)} do ${n.sledeciNivo}`), Ui.sitno(Format.broj(n.sledeciNivoPrag)))
					: Ui.sitno('Najviši nivo')),

			n.nivo
				? Ui.sitno(`Popust važi do ${Format.datum(n.nivoVaziDo)} Na početku novog perioda tokeni kreću od nule.`)
				: n.sledeciNivo
					? Ui.sitno(`Prvi nivo (${n.sledeciNivo}) dobijate kada u jednom periodu skupite ${Format.broj(n.sledeciNivoPrag)} tokena.`)
					: null
		];

		if (!n.aktivan)
			deca.push(Ui.napomena('Nalog je deaktiviran u prodavnici. Kod se i dalje skenira, ali bez popusta.', true));

		if (Nalog.trebaNovaSaglasnost(n))
			deca.push(el('div', { klasa: 'napomena' },
				el('b', { tekst: 'Uslovi korišćenja su izmenjeni.' }),
				`Pročitajte i prihvatite novu verziju (${n.vazecaSaglasnostVerzija}).`,
				Ui.dugme('Pročitaj uslove', () => novaSaglasnost(n))));
		return deca;
	}

	async function novaSaglasnost(n) {
		try {
			const sg = await Sesija.servis.dajSaglasnost(n.prodavnica);
			Nav.idi(saglasnostEkran(sg, async () => {
				const novi = await Sesija.servis.prihvatiSaglasnost(sg.verzija);
				Sesija.sacuvaj('nalog', novi);
				s.prikazi(novi, null);
			}));
		} catch (e) {
			if (!App.obradiOdjavu(e)) await Dijalog.obavesti('Uslovi korišćenja', App.poruka(e));
		}
	}

	s.pokazi = () => Budan.ukljuci();
	s.sakrij = () => Budan.iskljuci();
	return s;
}

function kupovineStranica() {
	return glavnaStranica('kupovine', () => Sesija.servis.dajKupovine(), (kupovine, napomena) => {
		const vreme = Sesija.vremeKesa('kupovine');
		const deca = [
			Ui.naslov('Prethodne kupovine'),
			Ui.sitno('Prikazuju se samo datum i iznos. Povraćaj robe umanjuje tokene.' +
				(vreme && !napomena ? ` Osveženo u ${Format.vreme(vreme)}.` : ''))
		];
		if (!kupovine.length) {
			deca.push(Ui.kartica(Ui.sitno('Još nema kupovina.')));
			return deca;
		}

		// tekuci period odvojeno (samo njegovi tokeni se racunaju za nivo)
		const n = Sesija.ucitaj('nalog');
		const od = n && n.tekuciPeriodOd ? Format.samoDan(n.tekuciPeriodOd) : null;
		const tekuce = od != null ? kupovine.filter(k => Format.samoDan(k.datum) >= od) : kupovine;
		const ranije = od != null ? kupovine.filter(k => Format.samoDan(k.datum) < od) : [];

		if (od != null) {
			const tokeni = tekuce.reduce((z, k) => z + (k.refundacija ? -Math.abs(k.tokeni) : k.tokeni), 0);
			deca.push(Ui.redLevoDesno(Ui.podnaslov('Tekući period ' + Nalog.periodPrikaz(n)), Ui.sitno(Format.broj(tokeni) + ' tokena')));
		}
		deca.push(lista(tekuce, 'U tekućem periodu još nema kupovina.'));
		if (ranije.length) {
			deca.push(Ui.podnaslov('Ranije'));
			deca.push(lista(ranije, ''));
		}
		return deca;
	});

	function lista(stavke, prazno) {
		if (!stavke.length) return Ui.sitno(prazno);
		return el('div', { klasa: 'kartica lista' }, stavke.map(k => el('div', { klasa: 'lista-red' },
			el('span', { tekst: Format.datum(k.datum) + (k.refundacija ? ' · povraćaj' : '') }),
			el('span', { klasa: 'iznos' + (k.refundacija ? ' minus' : ''), tekst: (k.refundacija ? '−' : '') + Format.iznos(Math.abs(k.iznos)) }))));
	}
}

function novostiStranica() {
	return glavnaStranica('novosti', () => Sesija.servis.dajNovosti(), novosti => {
		const deca = [Ui.naslov('Novosti')];
		if (!novosti.length) {
			deca.push(Ui.sitno('Prodavnica trenutno nema objavljenih novosti.'));
			return deca;
		}
		for (const x of novosti) {
			// slika u odnosu 2:1 (isti pregled kao u Prodavnici, Lojalnost -> Promo -> Reklame)
			const slika = x.slika
				? el('img', { klasa: 'novost-slika', alt: '', loading: 'lazy', src: 'data:image/jpeg;base64,' + x.slika })
				: el('div', { klasa: 'novost-slika' });
			deca.push(el('div', { klasa: 'kartica bez-razmaka' },
				slika,
				el('div', { klasa: 'novost-tekst' },
					el('h3', { tekst: x.naslov }),
					x.opis ? Ui.sitno(x.opis) : null)));
		}
		return deca;
	});
}

function uputstvaStranica() {
	return glavnaStranica('uputstva', () => Sesija.servis.dajUputstva(), u => {
		const deca = [Ui.naslov('Uputstva')];

		// odeljci iz Prodavnice; odeljak Nivoi pravi aplikacija iz pravila tekuceg perioda, posle prvog odeljka
		const odeljci = (u.odeljci || []).slice();
		if (u.nivoi && u.nivoi.length) {
			let nivoi = u.nivoi.slice().sort((a, b) => a.pragTokena - b.pragTokena)
				.map(x => `${x.naziv} od ${Format.broj(x.pragTokena)} tokena: ${Format.broj(x.popust)}%`).join('\n');
			if (u.periodOd) nivoi += `\n\nTekući period: ${Format.datumKratko(u.periodOd)}–${Format.datum(u.periodDo)}`;
			odeljci.splice(Math.min(1, odeljci.length), 0, { naslov: 'Nivoi', tekst: nivoi });
		}
		for (const o of odeljci)
			deca.push(el('div', { klasa: 'odeljak' }, Ui.podnaslov(o.naslov), el('p', { tekst: o.tekst })));

		// moj nalog, uslovi, odjava
		const n = Sesija.ucitaj('nalog');
		deca.push(Ui.kartica(
			Ui.podnaslov('Moj nalog'),
			n ? Ui.sitno(`${n.ime || ''} ${n.prezime || ''}`) : null,
			n && n.email ? Ui.sitno(n.email) : null,
			n && n.telefon ? Ui.sitno(n.telefon) : null,
			n ? Ui.sitno(`Kod: ${n.loyaltyKod}`) : null,
			Ui.link('Uslovi korišćenja' + (n && n.saglasnostVerzija ? ` (verzija ${n.saglasnostVerzija})` : ''), prikaziUslove),
			Ui.link('Odjava sa ovog telefona', odjava),
			Ui.sitno(`Verzija aplikacije ${Konfiguracija.verzija} (web)`)));
		return deca;
	});

	async function prikaziUslove() {
		try {
			const s = await Sesija.servis.dajMojuSaglasnost();
			Nav.idi(saglasnostEkran(s, null));
		} catch (e) {
			if (!App.obradiOdjavu(e)) await Dijalog.obavesti('Uslovi korišćenja', App.poruka(e));
		}
	}

	async function odjava() {
		if (!await Dijalog.pitaj('Odjava', 'Odjaviti se sa ovog telefona? Nalog i tokeni ostaju; ponovo se prijavljujete kodom sa e-maila.', 'Odjavi se', 'Odustani'))
			return;
		try { await Sesija.servis.odjava(); } catch (e) { }   // i bez veze sa serverom brisemo prijavu na telefonu
		Sesija.odjavi();
		App.idiNaPrijavu();
	}
}

function glavniEkran() {
	const tabovi = [
		{ id: 'kod', naziv: 'Moj kod', ikona: Ikone.kod, napravi: mojKodStranica },
		{ id: 'kupovine', naziv: 'Kupovine', ikona: Ikone.kupovine, napravi: kupovineStranica },
		{ id: 'novosti', naziv: 'Novosti', ikona: Ikone.novosti, napravi: novostiStranica },
		{ id: 'uputstva', naziv: 'Uputstva', ikona: Ikone.uputstva, napravi: uputstvaStranica }
	];
	const stranice = {};
	const koren = el('div');
	let aktivan = null;

	const ekran = {
		naslov: 'FOX Lojalnost',
		podnaslov: () => { const n = Sesija.ucitaj('nalog'); return n && n.prodavnicaNaziv; },
		tabovi: true,
		koren,
		osvezi: () => aktivan && aktivan.ucitaj(),
		pokazi() {
			nacrtajTabove();
			if (!aktivan) izaberi('kod');
			else { if (aktivan.pokazi) aktivan.pokazi(); aktivan.ucitaj(); }
		},
		sakrij() { if (aktivan && aktivan.sakrij) aktivan.sakrij(); }
	};

	function izaberi(id) {
		if (aktivan && aktivan.sakrij) aktivan.sakrij();
		const t = tabovi.find(x => x.id === id);
		aktivan = stranice[id] || (stranice[id] = t.napravi());
		aktivan.id = id;
		koren.replaceChildren(aktivan.koren);
		document.getElementById('sadrzaj').scrollTop = 0;
		nacrtajTabove();
		if (aktivan.pokazi) aktivan.pokazi();
		aktivan.ucitaj();
	}

	function nacrtajTabove() {
		document.getElementById('tabovi').replaceChildren(...tabovi.map(t => el('button', {
			type: 'button',
			klasa: aktivan && aktivan.id === t.id ? 'aktivan' : null,
			'aria-current': aktivan && aktivan.id === t.id ? 'page' : null,
			naclick: () => { if (!aktivan || aktivan.id !== t.id) izaberi(t.id); }
		}, el('span', { html: t.ikona, style: 'display:contents' }), el('span', { tekst: t.naziv }))));
	}

	// povratak u aplikaciju (iz pozadine) - osvezi podatke
	document.addEventListener('visibilitychange', () => {
		if (document.visibilityState === 'visible' && Nav.trenutni === ekran && aktivan) aktivan.ucitaj();
	});

	return ekran;
}

// ============================================================================
//  Pokretanje
// ============================================================================
(function pokreni() {
	history.replaceState({ n: 1 }, '');
	if (Sesija.prijavljen()) App.idiNaGlavnu();
	else App.idiNaPrijavu();

	// rad bez interneta i ugradnja na pocetni ekran (samo preko HTTPS-a ili na localhost-u)
	if ('serviceWorker' in navigator && window.isSecureContext)
		navigator.serviceWorker.register('sw.js').catch(() => { });
})();
