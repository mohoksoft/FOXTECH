# FOX Lojalnost – web aplikacija (PWA)

Ista aplikacija kao `FOX_Loyalty_Android`, ali kao web strana koja se dodaje na početni ekran telefona.
Radi na iPhone-u i na Android-u. Ne traži App Store, Apple nalog ni Mac.

Ekrani i tok su isti kao u Android aplikaciji:
- **Registracija:** dobrodošlica → QR prodavnice → podaci i saglasnost → kod iz mejla.
- **Glavni ekrani:** Moj kod, Kupovine, Novosti, Uputstva.

Isti su i API, demo režim (kod 123456) i čuvanje podataka za rad bez interneta.

## Fajlovi

| Fajl | Šta je |
|---|---|
| `index.html` | početna strana |
| `app.js` | cela aplikacija. **Podešavanja su na vrhu** (blok `Konfiguracija`). |
| `app.css` | izgled (boje iz Android aplikacije) |
| `sw.js` | „service worker“: aplikacija se otvara i bez interneta |
| `manifest.webmanifest`, `ikone/` | ime i ikonica na početnom ekranu |
| `lib/qrcode.min.js` | crtanje QR koda kupca |
| `lib/jsQR.js` | čitanje QR koda prodavnice kamerom |
| `web.config` / `.htaccess` | za IIS / Apache server |

## Podešavanja (`app.js`, blok `Konfiguracija`)

- `adresaServera`
  - `""` znači DEMO režim, sa izmišljenim podacima.
  - `"/"` znači da se server poziva preko istog sajta (preporuka, vidi ispod).
  - `"https://api.vas-sajt.rs"` znači poseban server.
- `adresaSajta` – isto kao `AdresaSajta` u `Konfiguracija.cs`.
- `verzija` – prikazuje se u Uputstva → Moj nalog.

**Posle svake izmene bilo kog fajla** povećajte `VERZIJA_KESA` u `sw.js` (npr. `v1` → `v2`).
Tako telefoni sigurno preuzmu novu verziju.

## Postavljanje na sajt

1. Ceo folder kopirati na sajt, npr. u `https://vas-sajt.rs/app/`.
2. **Sajt mora imati HTTPS.** Bez njega na telefonu ne rade kamera, rad bez interneta ni ugradnja na početni ekran.
3. Na download strani (`FOX_Loyalty_Download_strana\index.html`) upisati `pwa: "/app/"`. iPhone tada dobija dugme
   „Otvori FOX Lojalnost“ dok aplikacija ne bude na App Store-u.

### Veza sa serverom u Čačku (VAŽNO)

Aplikacija na HTTPS sajtu **ne sme** da zove server na `http://185.190.153.249:7270`, jer pregledač blokira HTTP
iz HTTPS strane. Postoje dva rešenja:

**A) Preporuka: server se poziva preko istog sajta.**
Web server sajta prosleđuje `https://vas-sajt.rs/api/lojalnost/...` na `http://185.190.153.249:7270/api/lojalnost/...`.
Kod IIS-a to radi „Application Request Routing“ + „URL Rewrite“, a kod Apache-a `ProxyPass`.
U `app.js` se tada upisuje `adresaServera: "/"`. Prednosti: server u Čačku ne mora da ima sertifikat, a CORS
nije potreban.

Primer za IIS, `web.config` u korenu sajta:
```xml
<rule name="API lojalnost" stopProcessing="true">
  <match url="^api/lojalnost/(.*)" />
  <action type="Rewrite" url="http://185.190.153.249:7270/api/lojalnost/{R:1}" />
</rule>
```

**B) Server dobije svoj HTTPS** (npr. `https://api.vas-sajt.rs`) i dozvoli CORS za adresu sajta:
`Access-Control-Allow-Origin: https://vas-sajt.rs` i `Access-Control-Allow-Headers: Authorization, Content-Type`.

## Kako kupac instalira

- **iPhone:** otvori link u Safariju, pa dodirne Podeli → „Dodaj na početni ekran“. Aplikacija sama prikazuje ovo
  uputstvo dok nije dodata. Registracija se radi tek u aplikaciji sa početnog ekrana, jer iPhone ne prenosi
  prijavu iz Safarija.
- **Android (Chrome):** aplikacija ponudi dugme „Instaliraj aplikaciju na telefon“.

## Razlike u odnosu na Android aplikaciju

- **Osvetljenje:** web strana ne može da pojača osvetljenje dok je QR na ekranu. Umesto toga ekran ostaje upaljen
  (iPhone od iOS 16.4).
- **Token prijave:** čuva se u memoriji pregledača (localStorage), a ne u sistemskom sefu telefona.
- **Uređaj:** na serveru se upisuje opis tipa „iPhone (iOS 17.5) · web“.
- **Osvežavanje:** dugme ↻ gore desno, umesto povlačenja ekrana nadole. Podaci se osvežavaju i pri svakom
  povratku u aplikaciju.

## Proba na računaru

Iz ovog foldera pokrenuti bilo koji lokalni web server i otvoriti `http://localhost:...`.
Bez upisane `adresaServera` radi demo režim, a kod za potvrdu je `123456`.
Kamera radi na `localhost` adresi i preko HTTPS-a, ali ne radi kad se `index.html` otvori duplim klikom.
