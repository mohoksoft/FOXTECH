using ClosedXML.Excel;
using Fox_API_MP_Local.Models;
using Microsoft.Data.SqlClient;
using System.Data;

namespace Fox_API_MP_Local.Utils
{
	// Statisticki izvestaji za Prodavnicu (Promet). Svaki izvestaj je jedan SQL upit; nazivi kolona (aliasi)
	// su na srpskom i Prodavnica ih prevodi. Parametri svih upita: @P prodavnica, @Od i @Do (datumi, ukljucivo),
	// @Fisk (1 = samo fiskalizovani racuni).
	// Pravila: racuni samo VrstaRacuna = 1 (Promet prodaja), stavke Brisanje = 0;
	// refundacija (Transakcija = 2) se ODUZIMA (kasa upisuje pozitivne iznose); broj racuna = samo prodaje.
	public class IzvestajiServis
	{
		private readonly string konekcija;

		public IzvestajiServis(string konekcija)
		{
			this.konekcija = konekcija;
		}

		// R = racuni perioda, S = stavke (Kol/Izn sa znakom, Pop = popust u dinarima), RN = racuni sa iznosom i vremenom
		private const string Baza = @"
WITH R AS (
	SELECT fr.Kasa, fr.Broj, fr.Datum, fr.Kasir, fr.Transakcija, ISNULL(fr.Fiskalizovano, 0) AS Fiskalizovano
	FROM FiskalniRacun fr
	WHERE fr.Prodavnica = @P AND fr.Datum BETWEEN @Od AND @Do
		AND ISNULL(fr.VrstaRacuna, 1) = 1 AND (@Fisk = 0 OR fr.Fiskalizovano = 1)
), S AS (
	SELECT r.Kasa, r.Broj, r.Datum, r.Kasir, r.Transakcija, r.Fiskalizovano,
		s.SifraArtikla, s.NazivArtikla, s.VremeUnosa, ISNULL(s.IzvorRabata, N'Bez popusta') AS IzvorRabata,
		CASE WHEN r.Transakcija = 2 THEN -ABS(s.Kolicina) ELSE s.Kolicina END AS Kol,
		CASE WHEN r.Transakcija = 2 THEN -ABS(s.Iznos) ELSE s.Iznos END AS Izn,
		CASE WHEN r.Transakcija = 2 THEN -(ABS(s.Cena * s.Kolicina) - ABS(s.Iznos)) ELSE s.Cena * s.Kolicina - s.Iznos END AS Pop
	FROM R r
	JOIN FiskalniRacunStavke s ON s.Prodavnica = @P AND s.Kasa = r.Kasa AND s.Broj = r.Broj
	WHERE s.Brisanje = 0
), RN AS (
	SELECT Kasa, Broj, Datum, Kasir, Transakcija, Fiskalizovano, SUM(Izn) AS Iznos, MIN(VremeUnosa) AS Vreme
	FROM S
	GROUP BY Kasa, Broj, Datum, Kasir, Transakcija, Fiskalizovano
)";

		// STA = stanje artikla na dan @Do (ulaz iz Nalepnica - prodaja), kao u postojecem pregledu za period
		private const string Stanje = @"
, UL AS (
	SELECT SifraArtikla, SUM(KolicinaZaStampu) AS Ulaz FROM Nalepnica WHERE Datum <= @Do GROUP BY SifraArtikla
), PR AS (
	SELECT s.SifraArtikla, SUM(CASE WHEN fr.Transakcija = 2 THEN -ABS(s.Kolicina) ELSE s.Kolicina END) AS Prodato, MAX(fr.Datum) AS Poslednja
	FROM FiskalniRacunStavke s
	JOIN FiskalniRacun fr ON fr.Prodavnica = s.Prodavnica AND fr.Kasa = s.Kasa AND fr.Broj = s.Broj
	WHERE s.Prodavnica = @P AND s.Brisanje = 0 AND fr.Datum <= @Do AND ISNULL(fr.VrstaRacuna, 1) = 1
	GROUP BY s.SifraArtikla
), STA AS (
	SELECT a.Sifra, a.NazivSrpski, a.NazivKineski, CAST(ISNULL(u.Ulaz, 0) - ISNULL(p.Prodato, 0) AS decimal(18,2)) AS Stanje, p.Poslednja
	FROM SifarnikArtikli a
	LEFT JOIN UL u ON u.SifraArtikla = a.Sifra
	LEFT JOIN PR p ON p.SifraArtikla = a.Sifra
	WHERE ISNULL(a.Pasivan, 0) = 0
)";

		private const string NazivDana = @"CASE DATEDIFF(day, '19000101', {0}) % 7 WHEN 0 THEN N'Ponedeljak' WHEN 1 THEN N'Utorak' WHEN 2 THEN N'Sreda'
	WHEN 3 THEN N'Četvrtak' WHEN 4 THEN N'Petak' WHEN 5 THEN N'Subota' ELSE N'Nedelja' END";

		private const string ImeKupca = @"CASE WHEN k.Anonimizovan = 1 THEN N'(anonimizovan)'
	ELSE LTRIM(RTRIM(ISNULL(k.Ime, N'') + N' ' + ISNULL(k.Prezime, N''))) END";

		// Trenutno stanje kolone Brisanje (i vreme unosa) iz stavki racuna, jedan red po stavci - za izvestaje iz loga bekapa
		private const string BrisanjeStavki = @"LEFT JOIN (
		SELECT Kasa, Broj, Rbr, SifraArtikla, MAX(CAST(Brisanje AS int)) AS Brisanje, MIN(VremeUnosa) AS VremeUnosa
		FROM FiskalniRacunStavke WHERE Prodavnica = @P GROUP BY Kasa, Broj, Rbr, SifraArtikla
	)";

		private static readonly Dictionary<string, string> Upiti = new()
		{
			// ---------------- Prodaja i promet ----------------
			["po_danima"] = Baza + @"
SELECT Datum AS [Datum], " + string.Format(NazivDana, "Datum") + @" AS [Dan],
	SUM(CASE WHEN Transakcija = 1 THEN 1 ELSE 0 END) AS [Broj računa],
	SUM(Iznos) AS [Promet],
	CAST(SUM(CASE WHEN Transakcija = 1 THEN Iznos ELSE 0 END) / NULLIF(SUM(CASE WHEN Transakcija = 1 THEN 1 ELSE 0 END), 0) AS decimal(18,2)) AS [Prosečan račun],
	SUM(CASE WHEN Transakcija = 2 THEN -Iznos ELSE 0 END) AS [Refundacije]
FROM RN GROUP BY Datum ORDER BY Datum",

			["po_satima"] = Baza + @"
, H AS (SELECT DATEPART(hour, Vreme) AS Sat, Transakcija, Iznos FROM RN)
SELECT RIGHT('0' + CAST(Sat AS varchar(2)), 2) + ':00 - ' + RIGHT('0' + CAST(Sat + 1 AS varchar(2)), 2) + ':00' AS [Sat],
	SUM(CASE WHEN Transakcija = 1 THEN 1 ELSE 0 END) AS [Broj računa],
	SUM(Iznos) AS [Promet],
	CAST(SUM(Iznos) * 100.0 / NULLIF((SELECT SUM(Iznos) FROM H), 0) AS decimal(9,2)) AS [Udeo %]
FROM H GROUP BY Sat ORDER BY H.Sat",

			["dani_nedelje"] = Baza + @"
, D AS (
	SELECT Datum, DATEDIFF(day, '19000101', Datum) % 7 AS DanBr, SUM(Iznos) AS Iznos, SUM(CASE WHEN Transakcija = 1 THEN 1 ELSE 0 END) AS BR
	FROM RN GROUP BY Datum
)
SELECT " + string.Format(NazivDana, "MIN(Datum)") + @" AS [Dan],
	COUNT(*) AS [Broj dana], SUM(BR) AS [Broj računa], SUM(Iznos) AS [Promet],
	CAST(SUM(Iznos) / COUNT(*) AS decimal(18,2)) AS [Prosek po danu],
	CAST(SUM(Iznos) * 100.0 / NULLIF((SELECT SUM(Iznos) FROM D), 0) AS decimal(9,2)) AS [Udeo %]
FROM D GROUP BY DanBr ORDER BY DanBr",

			["poredjenje"] = @"
DECLARE @Dana int = DATEDIFF(day, @Od, @Do) + 1;
WITH PER AS (
	SELECT * FROM (VALUES
		(1, N'Izabrani period', @Od, @Do),
		(2, N'Prethodni period', DATEADD(day, -@Dana, @Od), DATEADD(day, -1, @Od)),
		(3, N'Isti period prošle godine', DATEADD(year, -1, @Od), DATEADD(year, -1, @Do))) v(Rb, Period, Od, Do)
), X AS (
	SELECT p.Rb, fr.Kasa, fr.Broj, fr.Transakcija,
		SUM(CASE WHEN fr.Transakcija = 2 THEN -ABS(s.Iznos) ELSE s.Iznos END) AS Iznos
	FROM PER p
	JOIN FiskalniRacun fr ON fr.Prodavnica = @P AND fr.Datum BETWEEN p.Od AND p.Do
		AND ISNULL(fr.VrstaRacuna, 1) = 1 AND (@Fisk = 0 OR fr.Fiskalizovano = 1)
	JOIN FiskalniRacunStavke s ON s.Prodavnica = fr.Prodavnica AND s.Kasa = fr.Kasa AND s.Broj = fr.Broj AND s.Brisanje = 0
	GROUP BY p.Rb, fr.Kasa, fr.Broj, fr.Transakcija
), Y AS (
	SELECT p.Rb, p.Period, p.Od, p.Do,
		ISNULL(SUM(CASE WHEN x.Transakcija = 1 THEN 1 ELSE 0 END), 0) AS BR,
		ISNULL(SUM(x.Iznos), 0) AS Promet
	FROM PER p LEFT JOIN X x ON x.Rb = p.Rb
	GROUP BY p.Rb, p.Period, p.Od, p.Do
)
SELECT y.Period AS [Period], y.Od AS [Od], y.Do AS [Do], y.BR AS [Broj računa], y.Promet AS [Promet],
	CAST(y.Promet / NULLIF(y.BR, 0) AS decimal(18,2)) AS [Prosečan račun],
	CASE WHEN y.Rb = 1 THEN NULL ELSE CAST((i.Promet - y.Promet) * 100.0 / NULLIF(y.Promet, 0) AS decimal(9,2)) END AS [Izabrani period u odnosu na ovaj %]
FROM Y y CROSS JOIN (SELECT Promet FROM Y WHERE Rb = 1) i
ORDER BY y.Rb",

			["kase_kasiri"] = Baza + @"
, ST AS (
	SELECT r.Kasa, r.Kasir, COUNT(*) AS N
	FROM R r JOIN FiskalniRacunStavke s ON s.Prodavnica = @P AND s.Kasa = r.Kasa AND s.Broj = r.Broj
	WHERE s.Brisanje = 1
	GROUP BY r.Kasa, r.Kasir
), K AS (
	SELECT Kasa, Kasir, SUM(CASE WHEN Transakcija = 1 THEN 1 ELSE 0 END) AS BR, SUM(Iznos) AS Promet,
		SUM(CASE WHEN Fiskalizovano = 1 THEN Iznos ELSE 0 END) AS Fisk,
		SUM(CASE WHEN Fiskalizovano = 1 THEN 0 ELSE Iznos END) AS NeFisk,
		SUM(CASE WHEN Transakcija = 2 THEN 1 ELSE 0 END) AS Ref
	FROM RN GROUP BY Kasa, Kasir
)
SELECT k.Kasa AS [Kasa], ISNULL(sk.Ime, CAST(k.Kasir AS nvarchar(20))) AS [Kasir], k.BR AS [Broj računa], k.Promet AS [Promet],
	CAST(k.Promet / NULLIF(k.BR, 0) AS decimal(18,2)) AS [Prosečan račun],
	k.Fisk AS [Fiskalizovano], k.NeFisk AS [*], k.Ref AS [Refundacije], ISNULL(st.N, 0) AS [Stornirane stavke]
FROM K k
LEFT JOIN ST st ON st.Kasa = k.Kasa AND ISNULL(st.Kasir, -1) = ISNULL(k.Kasir, -1)
LEFT JOIN SifarnikKasira sk ON sk.Prodavnica = @P AND sk.Sifra = k.Kasir
ORDER BY k.Kasa, sk.Ime",

			["placanje"] = Baza + @"
, PL AS (
	SELECT vp.VrstaPlacanja, r.Kasa, r.Broj, CASE WHEN r.Transakcija = 2 THEN -ABS(vp.Iznos) ELSE vp.Iznos END AS Iznos
	FROM R r JOIN FiskalniRacunVrstePlacanja vp ON vp.Prodavnica = @P AND vp.Kasa = r.Kasa AND vp.Broj = r.Broj
)
SELECT ISNULL(sv.Naziv, CAST(pl.VrstaPlacanja AS nvarchar(20))) AS [Način plaćanja],
	COUNT(DISTINCT CAST(pl.Kasa AS bigint) * 1000000000 + pl.Broj) AS [Broj računa],
	SUM(pl.Iznos) AS [Iznos],
	CAST(SUM(pl.Iznos) * 100.0 / NULLIF((SELECT SUM(Iznos) FROM PL), 0) AS decimal(9,2)) AS [Udeo %]
FROM PL pl LEFT JOIN SifarnikVrstaPlacanja sv ON sv.Sifra = pl.VrstaPlacanja
GROUP BY pl.VrstaPlacanja, sv.Naziv
ORDER BY SUM(pl.Iznos) DESC",

			// ---------------- Artikli ----------------
			["top_artikli"] = Baza + @"
, A AS (
	SELECT SifraArtikla, MAX(NazivArtikla) AS Naziv, SUM(Kol) AS Kol, SUM(Izn) AS Izn,
		COUNT(DISTINCT CAST(Kasa AS bigint) * 1000000000 + Broj) AS BR
	FROM S GROUP BY SifraArtikla
)
SELECT ROW_NUMBER() OVER (ORDER BY a.Izn DESC, a.SifraArtikla) AS [Rb], a.SifraArtikla AS [Šifra],
	ISNULL(sa.NazivSrpski, a.Naziv) AS [Naziv srpski], sa.NazivKineski AS [Naziv kineski],
	a.Kol AS [Količina], a.Izn AS [Iznos],
	CAST(a.Izn * 100.0 / NULLIF((SELECT SUM(Izn) FROM A), 0) AS decimal(9,2)) AS [Udeo %],
	a.BR AS [Broj računa]
FROM A a LEFT JOIN SifarnikArtikli sa ON sa.Sifra = a.SifraArtikla
ORDER BY a.Izn DESC, a.SifraArtikla",

			["bez_prodaje"] = Baza + Stanje + @"
SELECT t.Sifra AS [Šifra], t.NazivSrpski AS [Naziv srpski], t.NazivKineski AS [Naziv kineski], t.Stanje AS [Stanje],
	t.Poslednja AS [Poslednja prodaja], DATEDIFF(day, t.Poslednja, @Do) AS [Dana bez prodaje]
FROM STA t
WHERE t.Stanje > 0 AND NOT EXISTS (SELECT 1 FROM S WHERE S.SifraArtikla = t.Sifra)
ORDER BY CASE WHEN t.Poslednja IS NULL THEN 0 ELSE 1 END, t.Poslednja, t.Sifra",

			["grupe"] = Baza + @"
, G AS (
	SELECT ISNULL(sa.Grupa, 0) AS Grupa, COUNT(DISTINCT s.SifraArtikla) AS BrArt, SUM(s.Kol) AS Kol, SUM(s.Izn) AS Izn
	FROM S s LEFT JOIN SifarnikArtikli sa ON sa.Sifra = s.SifraArtikla
	GROUP BY ISNULL(sa.Grupa, 0)
)
SELECT ISNULL(rg.NazivSrpski, N'Bez grupe') AS [Robna grupa], rg.NazivKineski AS [Naziv kineski],
	g.BrArt AS [Broj artikala], g.Kol AS [Količina], g.Izn AS [Iznos],
	CAST(g.Izn * 100.0 / NULLIF((SELECT SUM(Izn) FROM G), 0) AS decimal(9,2)) AS [Udeo %]
FROM G g LEFT JOIN SifarnikArtikliRobneGrupe rg ON rg.Sifra = g.Grupa
ORDER BY g.Izn DESC",

			["abc"] = Baza + @"
, A AS (
	SELECT SifraArtikla, MAX(NazivArtikla) AS Naziv, SUM(Kol) AS Kol, SUM(Izn) AS Izn
	FROM S GROUP BY SifraArtikla HAVING SUM(Izn) > 0
), B AS (
	SELECT a.*,
		SUM(a.Izn) OVER (ORDER BY a.Izn DESC, a.SifraArtikla ROWS UNBOUNDED PRECEDING) AS Kum,
		SUM(a.Izn) OVER () AS Uk,
		ROW_NUMBER() OVER (ORDER BY a.Izn DESC, a.SifraArtikla) AS Rb
	FROM A a
)
SELECT b.Rb AS [Rb], b.SifraArtikla AS [Šifra], ISNULL(sa.NazivSrpski, b.Naziv) AS [Naziv srpski], sa.NazivKineski AS [Naziv kineski],
	b.Kol AS [Količina], b.Izn AS [Iznos],
	CAST(b.Izn * 100.0 / b.Uk AS decimal(9,2)) AS [Udeo %],
	CAST(b.Kum * 100.0 / b.Uk AS decimal(9,2)) AS [Kumulativno %],
	CASE WHEN (b.Kum - b.Izn) * 100.0 / b.Uk < 80 THEN 'A' WHEN (b.Kum - b.Izn) * 100.0 / b.Uk < 95 THEN 'B' ELSE 'C' END AS [Klasa]
FROM B b LEFT JOIN SifarnikArtikli sa ON sa.Sifra = b.SifraArtikla
ORDER BY b.Rb",

			["obrt"] = Baza + Stanje + @"
, PP AS (SELECT SifraArtikla, SUM(Kol) AS Kol FROM S GROUP BY SifraArtikla)
, O AS (
	SELECT t.Sifra, t.NazivSrpski, t.NazivKineski, t.Stanje, ISNULL(pp.Kol, 0) AS Kol,
		CAST(ISNULL(pp.Kol, 0) / (DATEDIFF(day, @Od, @Do) + 1.0) AS decimal(18,2)) AS Dnevno
	FROM STA t LEFT JOIN PP pp ON pp.SifraArtikla = t.Sifra
	WHERE t.Stanje > 0 OR ISNULL(pp.Kol, 0) > 0
)
SELECT Sifra AS [Šifra], NazivSrpski AS [Naziv srpski], NazivKineski AS [Naziv kineski], Stanje AS [Stanje],
	Kol AS [Prodato u periodu], Dnevno AS [Prosečno dnevno],
	CASE WHEN Kol > 0 AND Stanje > 0 THEN CAST(ROUND(Stanje / (Kol / (DATEDIFF(day, @Od, @Do) + 1.0)), 0) AS int) END AS [Dana zalihe]
FROM O
ORDER BY CASE WHEN Kol > 0 AND Stanje > 0 THEN 0 ELSE 1 END, CASE WHEN Kol > 0 AND Stanje > 0 THEN Stanje / Kol END, Kol DESC, Sifra",

			// ---------------- Popusti ----------------
			["popusti_vrsta"] = Baza + @"
SELECT CASE WHEN IzvorRabata = N'Rabat' THEN N'Rabat (ručni)' ELSE IzvorRabata END AS [Vrsta popusta],
	COUNT(*) AS [Broj stavki], SUM(Kol) AS [Količina], SUM(Izn) AS [Iznos prodaje],
	CAST(SUM(Pop) AS decimal(18,2)) AS [Iznos popusta],
	CAST(SUM(Pop) * 100.0 / NULLIF((SELECT SUM(Pop) FROM S), 0) AS decimal(9,2)) AS [Udeo u popustima %]
FROM S GROUP BY IzvorRabata
ORDER BY SUM(Pop) DESC",

			["akcije_efekat"] = @"
DECLARE @Dana int = DATEDIFF(day, @Od, @Do) + 1;
DECLARE @Od2 date = DATEADD(day, -@Dana, @Od);
WITH X AS (
	SELECT s.SifraArtikla, CASE WHEN fr.Datum >= @Od THEN 1 ELSE 0 END AS U,
		CASE WHEN fr.Transakcija = 2 THEN -ABS(s.Kolicina) ELSE s.Kolicina END AS Kol,
		CASE WHEN fr.Transakcija = 2 THEN -ABS(s.Iznos) ELSE s.Iznos END AS Izn,
		ISNULL(s.IzvorRabata, N'') AS Izvor
	FROM FiskalniRacun fr
	JOIN FiskalniRacunStavke s ON s.Prodavnica = fr.Prodavnica AND s.Kasa = fr.Kasa AND s.Broj = fr.Broj AND s.Brisanje = 0
	WHERE fr.Prodavnica = @P AND fr.Datum BETWEEN @Od2 AND @Do
		AND ISNULL(fr.VrstaRacuna, 1) = 1 AND (@Fisk = 0 OR fr.Fiskalizovano = 1)
), A AS (
	SELECT SifraArtikla FROM ArtikliPopust WHERE Prodavnica = @P AND Aktivan = 1
	UNION
	SELECT SifraArtikla FROM X WHERE U = 1 AND Izvor = N'Akcija'
), AG AS (
	SELECT a.SifraArtikla,
		ISNULL(SUM(CASE WHEN x.U = 0 THEN x.Kol END), 0) AS KolPre,
		ISNULL(SUM(CASE WHEN x.U = 1 THEN x.Kol END), 0) AS KolU,
		ISNULL(SUM(CASE WHEN x.U = 1 AND x.Izvor = N'Akcija' THEN x.Kol END), 0) AS KolAk,
		ISNULL(SUM(CASE WHEN x.U = 0 THEN x.Izn END), 0) AS IznPre,
		ISNULL(SUM(CASE WHEN x.U = 1 THEN x.Izn END), 0) AS IznU
	FROM A a LEFT JOIN X x ON x.SifraArtikla = a.SifraArtikla
	GROUP BY a.SifraArtikla
)
SELECT g.SifraArtikla AS [Šifra], sa.NazivSrpski AS [Naziv srpski], sa.NazivKineski AS [Naziv kineski],
	ap.Rabat AS [Rabat akcije %],
	CASE WHEN ap.Aktivan = 1 THEN N'Da' ELSE N'Ne' END AS [Akcija aktivna],
	CAST(ap.Aktivacija AS date) AS [Aktivirana],
	g.KolPre AS [Količina prethodni period], g.KolU AS [Količina u periodu], g.KolAk AS [Od toga po akciji],
	CASE WHEN g.KolPre <> 0 THEN CAST((g.KolU - g.KolPre) * 100.0 / ABS(g.KolPre) AS decimal(9,2)) END AS [Promena količine %],
	g.IznPre AS [Iznos prethodni period], g.IznU AS [Iznos u periodu]
FROM AG g
LEFT JOIN SifarnikArtikli sa ON sa.Sifra = g.SifraArtikla
LEFT JOIN ArtikliPopust ap ON ap.Prodavnica = @P AND ap.SifraArtikla = g.SifraArtikla
ORDER BY g.KolU DESC, g.SifraArtikla",

			["rucni_rabati"] = Baza + @"
SELECT ISNULL(sk.Ime, CAST(s.Kasir AS nvarchar(20))) AS [Kasir],
	CASE WHEN s.IzvorRabata = N'Rabat' THEN N'Rabat (ručni)' ELSE s.IzvorRabata END AS [Vrsta popusta],
	COUNT(*) AS [Broj stavki], COUNT(DISTINCT CAST(s.Kasa AS bigint) * 1000000000 + s.Broj) AS [Broj računa],
	SUM(s.Izn) AS [Iznos prodaje], CAST(SUM(s.Pop) AS decimal(18,2)) AS [Iznos popusta],
	CAST(SUM(s.Pop) * 100.0 / NULLIF(SUM(s.Izn) + SUM(s.Pop), 0) AS decimal(9,2)) AS [Prosečan popust %]
FROM S s LEFT JOIN SifarnikKasira sk ON sk.Prodavnica = @P AND sk.Sifra = s.Kasir
WHERE s.IzvorRabata IN (N'Rabat', N'Rabat na sve')
GROUP BY s.Kasir, sk.Ime, s.IzvorRabata
ORDER BY SUM(s.Pop) DESC",

			// ---------------- Lojalnost ----------------
			["loj_udeo"] = Baza + @"
, L AS (
	SELECT rn.Datum, rn.Transakcija, rn.Iznos, CASE WHEN lr.Broj IS NULL THEN 0 ELSE 1 END AS SaK
	FROM RN rn LEFT JOIN LoyaltyRacuni lr ON lr.Prodavnica = @P AND lr.Kasa = rn.Kasa AND lr.Broj = rn.Broj
)
SELECT Datum AS [Datum],
	SUM(CASE WHEN Transakcija = 1 THEN 1 ELSE 0 END) AS [Broj računa],
	SUM(CASE WHEN Transakcija = 1 AND SaK = 1 THEN 1 ELSE 0 END) AS [Računi sa karticom],
	CAST(SUM(CASE WHEN Transakcija = 1 AND SaK = 1 THEN 1 ELSE 0 END) * 100.0 / NULLIF(SUM(CASE WHEN Transakcija = 1 THEN 1 ELSE 0 END), 0) AS decimal(9,2)) AS [Udeo računa %],
	SUM(Iznos) AS [Promet],
	SUM(CASE WHEN SaK = 1 THEN Iznos ELSE 0 END) AS [Promet sa karticom],
	CAST(SUM(CASE WHEN SaK = 1 THEN Iznos ELSE 0 END) * 100.0 / NULLIF(SUM(Iznos), 0) AS decimal(9,2)) AS [Udeo prometa %]
FROM L GROUP BY Datum ORDER BY Datum",

			["loj_top"] = Baza + @"
, LK AS (
	SELECT lr.LoyaltyKod,
		SUM(CASE WHEN lr.Transakcija = 1 THEN 1 ELSE 0 END) AS BR,
		SUM(CASE WHEN lr.Transakcija = 2 THEN -ABS(lr.Iznos) ELSE lr.Iznos END) AS Iznos,
		SUM(lr.Tokeni) AS Tokeni, MAX(lr.Datum) AS Poslednja
	FROM LoyaltyRacuni lr JOIN R r ON r.Kasa = lr.Kasa AND r.Broj = lr.Broj
	WHERE lr.Prodavnica = @P
	GROUP BY lr.LoyaltyKod
)
SELECT ROW_NUMBER() OVER (ORDER BY lk.Iznos DESC, lk.LoyaltyKod) AS [Rb], lk.LoyaltyKod AS [Kod],
	" + ImeKupca + @" AS [Kupac],
	lk.BR AS [Broj kupovina], lk.Iznos AS [Iznos], lk.Tokeni AS [Tokeni], lk.Poslednja AS [Poslednja kupovina]
FROM LK lk LEFT JOIN LoyaltyKupci k ON k.Prodavnica = @P AND k.LoyaltyKod = lk.LoyaltyKod
ORDER BY lk.Iznos DESC, lk.LoyaltyKod",

			["loj_neaktivni"] = @"
WITH PK AS (
	SELECT lr.LoyaltyKod, MAX(lr.Datum) AS Poslednja,
		SUM(CASE WHEN lr.Datum BETWEEN @Od AND @Do THEN 1 ELSE 0 END) AS UPeriodu
	FROM LoyaltyRacuni lr
	WHERE lr.Prodavnica = @P AND lr.Transakcija = 1 AND lr.Datum <= @Do
	GROUP BY lr.LoyaltyKod
)
SELECT k.LoyaltyKod AS [Kod], " + ImeKupca + @" AS [Kupac], k.Telefon AS [Telefon], k.Email AS [E-mail],
	CAST(k.DatumRegistracije AS date) AS [Registrovan], pk.Poslednja AS [Poslednja kupovina],
	DATEDIFF(day, ISNULL(pk.Poslednja, CAST(k.DatumRegistracije AS date)), @Do) AS [Dana bez kupovine]
FROM LoyaltyKupci k LEFT JOIN PK pk ON pk.LoyaltyKod = k.LoyaltyKod
WHERE k.Prodavnica = @P AND k.Aktivan = 1 AND ISNULL(k.Anonimizovan, 0) = 0
	AND ISNULL(pk.UPeriodu, 0) = 0 AND CAST(k.DatumRegistracije AS date) <= @Do
ORDER BY DATEDIFF(day, ISNULL(pk.Poslednja, CAST(k.DatumRegistracije AS date)), @Do) DESC, k.LoyaltyKod",

			// loj_nivoi se racuna u kodu (nivo kupca zavisi od pravila perioda) - ovde samo promet po kupcu
			["loj_nivoi"] = Baza + @"
SELECT lr.LoyaltyKod AS Kod,
	SUM(CASE WHEN lr.Transakcija = 1 THEN 1 ELSE 0 END) AS BR,
	SUM(CASE WHEN lr.Transakcija = 2 THEN -ABS(lr.Iznos) ELSE lr.Iznos END) AS Iznos
FROM LoyaltyRacuni lr JOIN R r ON r.Kasa = lr.Kasa AND r.Broj = lr.Broj
WHERE lr.Prodavnica = @P
GROUP BY lr.LoyaltyKod",

			["loj_novi"] = @"
SELECT CAST(k.DatumRegistracije AS date) AS [Datum], COUNT(*) AS [Novi kupci],
	SUM(CASE WHEN kup.LoyaltyKod IS NULL THEN 0 ELSE 1 END) AS [Od toga kupovali]
FROM LoyaltyKupci k
LEFT JOIN (SELECT DISTINCT LoyaltyKod FROM LoyaltyRacuni WHERE Prodavnica = @P AND Transakcija = 1) kup ON kup.LoyaltyKod = k.LoyaltyKod
WHERE k.Prodavnica = @P AND CAST(k.DatumRegistracije AS date) BETWEEN @Od AND @Do
GROUP BY CAST(k.DatumRegistracije AS date)
ORDER BY [Datum]",

			// ---------------- Kontrolni ----------------
			["nefiskalizovani"] = @"
SELECT fr.Kasa AS [Kasa], fr.Broj AS [Broj], fr.Datum AS [Datum], CONVERT(varchar(5), MIN(s.VremeUnosa), 108) AS [Vreme],
	ISNULL(sk.Ime, CAST(fr.Kasir AS nvarchar(20))) AS [Kasir], ISNULL(vr.Naziv, N'') AS [Vrsta računa], ISNULL(t.Naziv, N'') AS [Transakcija],
	COUNT(s.Rbr) AS [Broj stavki], ISNULL(SUM(s.Iznos), 0) AS [Iznos]
FROM FiskalniRacun fr
LEFT JOIN FiskalniRacunStavke s ON s.Prodavnica = fr.Prodavnica AND s.Kasa = fr.Kasa AND s.Broj = fr.Broj AND s.Brisanje = 0
LEFT JOIN SifarnikKasira sk ON sk.Prodavnica = @P AND sk.Sifra = fr.Kasir
LEFT JOIN SifarnikVrstaRacuna vr ON vr.Sifra = fr.VrstaRacuna
LEFT JOIN SifarnikTransakcija t ON t.Sifra = fr.Transakcija
WHERE fr.Prodavnica = @P AND fr.Datum BETWEEN @Od AND @Do AND ISNULL(fr.Fiskalizovano, 0) = 0
GROUP BY fr.Kasa, fr.Broj, fr.Datum, fr.Kasir, sk.Ime, vr.Naziv, t.Naziv
ORDER BY fr.Datum, fr.Kasa, fr.Broj",

			["storna"] = @"
SELECT N'Stornirana stavka' AS [Vrsta], fr.Kasa AS [Kasa], fr.Broj AS [Broj], fr.Datum AS [Datum],
	CONVERT(varchar(5), s.VremeUnosa, 108) AS [Vreme], ISNULL(sk.Ime, CAST(fr.Kasir AS nvarchar(20))) AS [Kasir],
	s.SifraArtikla AS [Šifra], s.NazivArtikla AS [Artikal], s.Kolicina AS [Količina], s.Iznos AS [Iznos]
FROM FiskalniRacun fr
JOIN FiskalniRacunStavke s ON s.Prodavnica = fr.Prodavnica AND s.Kasa = fr.Kasa AND s.Broj = fr.Broj AND s.Brisanje = 1
LEFT JOIN SifarnikKasira sk ON sk.Prodavnica = @P AND sk.Sifra = fr.Kasir
WHERE fr.Prodavnica = @P AND fr.Datum BETWEEN @Od AND @Do AND (@Fisk = 0 OR fr.Fiskalizovano = 1)
UNION ALL
SELECT N'Refundacija', fr.Kasa, fr.Broj, fr.Datum,
	CONVERT(varchar(5), s.VremeUnosa, 108), ISNULL(sk.Ime, CAST(fr.Kasir AS nvarchar(20))),
	s.SifraArtikla, s.NazivArtikla, -ABS(s.Kolicina), -ABS(s.Iznos)
FROM FiskalniRacun fr
JOIN FiskalniRacunStavke s ON s.Prodavnica = fr.Prodavnica AND s.Kasa = fr.Kasa AND s.Broj = fr.Broj AND s.Brisanje = 0
LEFT JOIN SifarnikKasira sk ON sk.Prodavnica = @P AND sk.Sifra = fr.Kasir
WHERE fr.Prodavnica = @P AND fr.Datum BETWEEN @Od AND @Do AND fr.Transakcija = 2 AND (@Fisk = 0 OR fr.Fiskalizovano = 1)
ORDER BY [Datum], [Kasa], [Broj]",

			// PopisStavke: jedan red po skeniranju (zbir KolicinaPopis), KolicinaUSistemu je ista u svim redovima artikla
			["popis"] = @"
IF OBJECT_ID(N'dbo.PopisStavke') IS NOT NULL
	SELECT ps.Broj AS [Popis], CAST(MIN(ps.Datum) AS date) AS [Datum], ps.SifraArtikla AS [Šifra],
		MAX(ps.Naziv) AS [Naziv srpski], MAX(ps.NazivKineski) AS [Naziv kineski],
		CAST(MAX(ps.KolicinaUSistemu) AS decimal(18,2)) AS [U sistemu],
		CAST(SUM(ps.KolicinaPopis) AS decimal(18,2)) AS [Popisano],
		CAST(SUM(ps.KolicinaPopis) - MAX(ps.KolicinaUSistemu) AS decimal(18,2)) AS [Razlika],
		CAST(MAX(ISNULL(ps.Cena, 0)) AS decimal(18,2)) AS [Cena],
		CAST((SUM(ps.KolicinaPopis) - MAX(ps.KolicinaUSistemu)) * MAX(ISNULL(ps.Cena, 0)) AS decimal(18,2)) AS [Vrednost razlike],
		CASE WHEN MIN(CASE WHEN ps.Knjizeno = 1 THEN 1 ELSE 0 END) = 1 THEN N'Da' ELSE N'Ne' END AS [Proknjiženo]
	FROM PopisStavke ps
	WHERE CAST(ps.Datum AS date) BETWEEN @Od AND @Do
	GROUP BY ps.Broj, ps.SifraArtikla
	HAVING SUM(ps.KolicinaPopis) <> MAX(ps.KolicinaUSistemu)
	ORDER BY ps.Broj, ps.SifraArtikla
ELSE
	SELECT CAST(NULL AS int) AS [Popis], CAST(NULL AS date) AS [Datum], CAST(NULL AS int) AS [Šifra],
		CAST(NULL AS nvarchar(100)) AS [Naziv srpski], CAST(NULL AS nvarchar(100)) AS [Naziv kineski],
		CAST(NULL AS decimal(18,2)) AS [U sistemu], CAST(NULL AS decimal(18,2)) AS [Popisano], CAST(NULL AS decimal(18,2)) AS [Razlika],
		CAST(NULL AS decimal(18,2)) AS [Cena], CAST(NULL AS decimal(18,2)) AS [Vrednost razlike], CAST(NULL AS nvarchar(2)) AS [Proknjiženo]
	WHERE 1 = 0",

			// Pracenje ispravki: stavke iz FRStavkeBekapLog koje su u periodu (po vremenu upisa) USPESNO bekapovane
			// vise puta - ista sifra, kasa, rbr i broj (isto pravilo kao endpoint bekapduplikati)
			["pracenje_ispravki"] = @"
WITH L AS (
	SELECT *, COUNT(*) OVER (PARTITION BY SifraArtikla, Kasa, Rbr, Broj) AS BrojPonavljanja
	FROM FRStavkeBekapLog
	WHERE Prodavnica = @P AND Status = 'OK' AND Vreme >= @Od AND Vreme < DATEADD(DAY, 1, @Do)
)
SELECT CAST(L.Vreme AS date) AS [Datum], CONVERT(varchar(8), L.Vreme, 108) AS [Vreme],
	L.Kasa AS [Kasa], L.Broj AS [Broj], L.Rbr AS [Rb], L.SifraArtikla AS [Šifra], L.NazivArtikla AS [Artikal],
	CAST(L.Cena AS decimal(18,2)) AS [Cena], CAST(L.ProdajnaCena AS decimal(18,2)) AS [Prodajna cena],
	CAST(L.Kolicina AS decimal(18,2)) AS [Količina], CAST(L.Rabat AS decimal(18,2)) AS [Rabat],
	CAST(L.Iznos AS decimal(18,2)) AS [Iznos], L.BrojPonavljanja AS [Broj ponavljanja],
	CAST(st.Brisanje AS bit) AS [Brisanje]
FROM L
" + BrisanjeStavki + @" st ON st.Kasa = L.Kasa AND st.Broj = L.Broj AND st.Rbr = L.Rbr AND st.SifraArtikla = L.SifraArtikla
WHERE L.BrojPonavljanja > 1
ORDER BY L.Kasa, L.Broj, L.Rbr, L.SifraArtikla, L.Vreme, L.Id",

			// Pracenje ispravki 2: samo naknadne izmene - kasir se vratio na raniji racun i promenio ga.
			// Naknadno = na istoj kasi je pre te promene vec stigla stavka racuna sa vecim brojem (NajveciBroj > Broj).
			// Svaki red se poredi sa prethodnim stanjem iste stavke, pa ponovno slanje bez promene ne ulazi.
			// Url prazan = stavka nije snimljena ni u prodavnici, takvi redovi se preskacu; status slanja nije bitan.
			// Brisanje u logu je NULL za redove upisane pre uvodjenja kolone - tada poslednji red uzima stanje iz stavki.
			// Dodata: racun je vec bio zapocet, a stavka je stigla odmah po unosu (ne zakasneli bekap).
			["pracenje_ispravki2"] = @"
WITH L AS (
	SELECT Id, Vreme, Kasa, Broj, Rbr, SifraArtikla, NazivArtikla, Kolicina, Rabat, ProdajnaCena, Iznos, Brisanje,
		MAX(Broj) OVER (PARTITION BY Kasa ORDER BY Id ROWS UNBOUNDED PRECEDING) AS NajveciBroj,
		ROW_NUMBER() OVER (PARTITION BY Kasa, Broj, Rbr, SifraArtikla ORDER BY Id DESC) AS OdKraja
	FROM FRStavkeBekapLog
	WHERE Prodavnica = @P AND ISNULL(Url, N'') <> N''
), B AS (
	SELECT L.*, st.VremeUnosa, COALESCE(CAST(L.Brisanje AS int), CASE WHEN L.OdKraja = 1 THEN st.Brisanje END, 0) AS Obrisana,
		FIRST_VALUE(L.NajveciBroj) OVER (PARTITION BY L.Kasa, L.Broj ORDER BY L.Id ROWS UNBOUNDED PRECEDING) AS NajveciNaPocetku
	FROM L
	" + BrisanjeStavki + @" st ON st.Kasa = L.Kasa AND st.Broj = L.Broj AND st.Rbr = L.Rbr AND st.SifraArtikla = L.SifraArtikla
), X AS (
	SELECT B.*,
		LAG(Id) OVER (PARTITION BY Kasa, Broj, Rbr, SifraArtikla ORDER BY Id) AS PreId,
		LAG(Kolicina) OVER (PARTITION BY Kasa, Broj, Rbr, SifraArtikla ORDER BY Id) AS PreKolicina,
		LAG(Rabat) OVER (PARTITION BY Kasa, Broj, Rbr, SifraArtikla ORDER BY Id) AS PreRabat,
		LAG(ProdajnaCena) OVER (PARTITION BY Kasa, Broj, Rbr, SifraArtikla ORDER BY Id) AS PreCena,
		LAG(Iznos) OVER (PARTITION BY Kasa, Broj, Rbr, SifraArtikla ORDER BY Id) AS PreIznos,
		LAG(Obrisana) OVER (PARTITION BY Kasa, Broj, Rbr, SifraArtikla ORDER BY Id) AS PreObrisana
	FROM B
), I AS (
	SELECT X.*, CASE
		WHEN PreId IS NULL AND Obrisana = 0 AND NajveciNaPocetku = Broj
			AND ABS(DATEDIFF(MINUTE, CAST(VremeUnosa AS time), CAST(Vreme AS time))) <= 2 THEN N'Dodata'
		WHEN PreObrisana = 0 AND Obrisana = 1 THEN N'Obrisana'
		WHEN PreObrisana = 0 AND (ABS(Kolicina - PreKolicina) > 0.006 OR ABS(Rabat - PreRabat) > 0.006
			OR ABS(ProdajnaCena - PreCena) > 0.006 OR ABS(Iznos - PreIznos) > 0.006) THEN N'Izmenjena' END AS Izmena
	FROM X
	WHERE NajveciBroj > Broj AND Vreme >= @Od AND Vreme < DATEADD(DAY, 1, @Do)
)
SELECT CAST(I.Vreme AS date) AS [Datum], CONVERT(varchar(8), I.Vreme, 108) AS [Vreme],
	I.Kasa AS [Kasa], I.Broj AS [Broj], fr.Datum AS [Datum računa], ISNULL(sk.Ime, CAST(fr.Kasir AS nvarchar(20))) AS [Kasir na računu],
	I.Rbr AS [Rb], I.SifraArtikla AS [Šifra], I.NazivArtikla AS [Artikal], I.Izmena AS [Izmena],
	CAST(I.PreKolicina AS decimal(18,2)) AS [Količina pre], CAST(CASE WHEN I.Obrisana = 1 THEN 0 ELSE I.Kolicina END AS decimal(18,2)) AS [Količina],
	CAST(I.PreRabat AS decimal(18,2)) AS [Rabat pre], CAST(I.Rabat AS decimal(18,2)) AS [Rabat],
	CAST(I.PreCena AS decimal(18,2)) AS [Prodajna cena pre], CAST(I.ProdajnaCena AS decimal(18,2)) AS [Prodajna cena],
	CAST(I.PreIznos AS decimal(18,2)) AS [Iznos pre], CAST(CASE WHEN I.Obrisana = 1 THEN 0 ELSE I.Iznos END AS decimal(18,2)) AS [Iznos],
	CAST(CASE WHEN I.Obrisana = 1 THEN 0 ELSE I.Iznos END - ISNULL(I.PreIznos, 0) AS decimal(18,2)) AS [Razlika]
FROM I
LEFT JOIN FiskalniRacun fr ON fr.Prodavnica = @P AND fr.Kasa = I.Kasa AND fr.Broj = I.Broj
LEFT JOIN SifarnikKasira sk ON sk.Prodavnica = @P AND sk.Sifra = fr.Kasir
WHERE I.Izmena IS NOT NULL
ORDER BY I.Kasa, I.Broj, I.Id"
		};

		public static bool Postoji(string vrsta) => Upiti.ContainsKey(vrsta);

		public Izvestaj Daj(string vrsta, int prodavnica, DateTime od, DateTime @do, bool samoFiskalizovani)
		{
			Izvestaj rez = new Izvestaj { Vrsta = vrsta };
			if (!Upiti.TryGetValue(vrsta, out string? sql))
			{
				rez.Poruka = "Nepoznat izveštaj.";
				return rez;
			}
			if (@do < od) (od, @do) = (@do, od);

			try
			{
				DataTable t = Izvrsi(sql, prodavnica, od, @do, samoFiskalizovani);
				if (vrsta == "loj_nivoi") t = KupciPoNivoima(t, prodavnica);
				Popuni(rez, t);
			}
			catch (Exception ex)
			{
				rez.Poruka = ex.Message;
				LoggerFile.Log($"Error izvestaj {vrsta}: {ex.Message}");
			}
			return rez;
		}

		// Stavke iz FRStavkeBekapLog koje su u periodu (po Vreme upisa, od-do ukljucivo) upisane vise puta:
		// ista SifraArtikla, Kasa, Rbr i Broj. Broje se samo uspesni bekapi (Status = 'OK'). Vraca sve redove svake takve grupe.
		public FRStavkeBekapDuplikatiIzvestaj DajDuplikateBekapaStavki(int prodavnica, DateTime od, DateTime @do)
		{
			if (@do < od) (od, @do) = (@do, od);
			FRStavkeBekapDuplikatiIzvestaj rez = new FRStavkeBekapDuplikatiIzvestaj
			{
				Od = od.ToString("yyyy-MM-dd"),
				Do = @do.ToString("yyyy-MM-dd")
			};

			const string sql = @"
WITH L AS (
	SELECT *, COUNT(*) OVER (PARTITION BY SifraArtikla, Kasa, Rbr, Broj) AS BrojPonavljanja
	FROM FRStavkeBekapLog
	WHERE Prodavnica = @P AND Status = 'OK' AND Vreme >= @Od AND Vreme < DATEADD(DAY, 1, @Do)
)
SELECT Id, Vreme, Status, Poruka, Url, Prodavnica, Kasa, Broj, Rbr, SifraArtikla, NazivArtikla,
	Cena, ProdajnaCena, Kolicina, Rabat, Iznos, BrojPonavljanja
FROM L
WHERE BrojPonavljanja > 1
ORDER BY Kasa, Broj, Rbr, SifraArtikla, Vreme, Id";

			try
			{
				using SqlConnection con = new SqlConnection(konekcija);
				using SqlCommand cmd = new SqlCommand(sql, con) { CommandTimeout = 120 };
				cmd.Parameters.Add("@P", SqlDbType.Int).Value = prodavnica;
				cmd.Parameters.Add("@Od", SqlDbType.Date).Value = od.Date;
				cmd.Parameters.Add("@Do", SqlDbType.Date).Value = @do.Date;
				con.Open();
				using SqlDataReader r = cmd.ExecuteReader();
				while (r.Read())
				{
					rez.Stavke.Add(new FRStavkaBekapLog
					{
						Id = Convert.ToInt64(r["Id"]),
						Vreme = Convert.ToDateTime(r["Vreme"]),
						Status = r["Status"] as string,
						Poruka = r["Poruka"] as string,
						Url = r["Url"] as string,
						Prodavnica = r["Prodavnica"] == DBNull.Value ? 0 : Convert.ToInt32(r["Prodavnica"]),
						Kasa = r["Kasa"] == DBNull.Value ? 0 : Convert.ToInt32(r["Kasa"]),
						Broj = r["Broj"] == DBNull.Value ? 0 : Convert.ToInt32(r["Broj"]),
						Rbr = r["Rbr"] == DBNull.Value ? 0 : Convert.ToInt32(r["Rbr"]),
						SifraArtikla = r["SifraArtikla"] == DBNull.Value ? 0 : Convert.ToInt32(r["SifraArtikla"]),
						NazivArtikla = r["NazivArtikla"] as string,
						Cena = r["Cena"] == DBNull.Value ? 0m : Convert.ToDecimal(r["Cena"]),
						ProdajnaCena = r["ProdajnaCena"] == DBNull.Value ? 0m : Convert.ToDecimal(r["ProdajnaCena"]),
						Kolicina = r["Kolicina"] == DBNull.Value ? 0m : Convert.ToDecimal(r["Kolicina"]),
						Rabat = r["Rabat"] == DBNull.Value ? 0m : Convert.ToDecimal(r["Rabat"]),
						Iznos = r["Iznos"] == DBNull.Value ? 0m : Convert.ToDecimal(r["Iznos"]),
						BrojPonavljanja = Convert.ToInt32(r["BrojPonavljanja"])
					});
				}
			}
			catch (Exception ex)
			{
				rez.Poruka = ex.Message;
				LoggerFile.Log($"Error izvestaj duplikati bekapa stavki: {ex.Message}");
			}
			return rez;
		}

		private DataTable Izvrsi(string sql, int prodavnica, DateTime od, DateTime @do, bool samoFiskalizovani)
		{
			DataTable t = new DataTable();
			using SqlConnection con = new SqlConnection(konekcija);
			using SqlCommand cmd = new SqlCommand(sql, con) { CommandTimeout = 120 };
			cmd.Parameters.Add("@P", SqlDbType.Int).Value = prodavnica;
			cmd.Parameters.Add("@Od", SqlDbType.Date).Value = od.Date;
			cmd.Parameters.Add("@Do", SqlDbType.Date).Value = @do.Date;
			cmd.Parameters.Add("@Fisk", SqlDbType.Bit).Value = samoFiskalizovani;
			con.Open();
			using SqlDataReader r = cmd.ExecuteReader();
			t.Load(r);
			return t;
		}

		// Kupci po vazecem nivou (isto pravilo kao ekran Lojalnost -> Kupci) + promet kupaca u izabranom periodu
		private DataTable KupciPoNivoima(DataTable prometKupaca, int prodavnica)
		{
			Dictionary<string, (int br, decimal iznos)> promet = new(StringComparer.OrdinalIgnoreCase);
			foreach (DataRow r in prometKupaca.Rows)
			{
				string kod = Convert.ToString(r["Kod"]) ?? "";
				promet[kod] = (Convert.ToInt32(r["BR"]), Convert.ToDecimal(r["Iznos"]));
			}

			List<LoyaltyKupac> kupci = new DBTool(konekcija).DajLoyaltyKupceSaStanjem(prodavnica)
				.Where(k => k.Aktivan && !k.Anonimizovan).ToList();

			DataTable t = new DataTable();
			t.Columns.Add("Nivo", typeof(string));
			t.Columns.Add("Popust %", typeof(decimal));
			t.Columns.Add("Broj kupaca", typeof(int));
			t.Columns.Add("Tokeni u tekućem periodu", typeof(int));
			t.Columns.Add("Kupci koji su kupovali u periodu", typeof(int));
			t.Columns.Add("Broj kupovina", typeof(int));
			t.Columns.Add("Promet", typeof(decimal));

			var grupe = kupci
				.GroupBy(k => string.IsNullOrWhiteSpace(k.Nivo) ? "Bez nivoa" : k.Nivo!)
				.Select(g => new
				{
					Nivo = g.Key,
					Popust = g.Max(k => k.Popust),
					Broj = g.Count(),
					Tokeni = g.Sum(k => k.TokeniTekuci),
					Kupovali = g.Count(k => promet.ContainsKey(k.LoyaltyKod ?? "")),
					Kupovine = g.Sum(k => promet.TryGetValue(k.LoyaltyKod ?? "", out var p) ? p.br : 0),
					Iznos = g.Sum(k => promet.TryGetValue(k.LoyaltyKod ?? "", out var p) ? p.iznos : 0m)
				})
				.OrderBy(g => g.Popust).ThenBy(g => g.Nivo);

			foreach (var g in grupe)
				t.Rows.Add(g.Nivo, g.Popust, g.Broj, g.Tokeni, g.Kupovali, g.Kupovine, g.Iznos);
			return t;
		}

		private static void Popuni(Izvestaj rez, DataTable t)
		{
			foreach (DataColumn c in t.Columns)
			{
				rez.Kolone.Add(c.ColumnName);
				rez.Tipovi.Add(TipKolone(c));
			}
			foreach (DataRow r in t.Rows)
			{
				object?[] red = new object?[t.Columns.Count];
				for (int i = 0; i < t.Columns.Count; i++)
					red[i] = r[i] == DBNull.Value ? null : r[i];
				rez.Redovi.Add(red);
			}
		}

		private static string TipKolone(DataColumn c)
		{
			Type tip = c.DataType;
			if (tip == typeof(DateTime)) return "datum";
			if (tip == typeof(bool)) return "logicki"; // Prodavnica prikazuje kao checkbox
			if (tip == typeof(int) || tip == typeof(long) || tip == typeof(short) || tip == typeof(byte)) return "broj";
			if (tip == typeof(decimal) || tip == typeof(double) || tip == typeof(float))
				return c.ColumnName.TrimEnd().EndsWith("%") ? "procenat" : "iznos";
			return "tekst";
		}

		// ---------------- Excel ----------------
		public static byte[] NapraviExcel(IzvestajExcelZahtev z)
		{
			using XLWorkbook wb = new XLWorkbook();
			IXLWorksheet ws = wb.Worksheets.Add("Izvestaj");
			int red = 1;
			if (!string.IsNullOrWhiteSpace(z.Naslov))
			{
				ws.Cell(red, 1).Value = z.Naslov;
				ws.Cell(red, 1).Style.Font.Bold = true;
				ws.Cell(red, 1).Style.Font.FontSize = 14;
				red++;
			}
			if (!string.IsNullOrWhiteSpace(z.Podnaslov))
			{
				ws.Cell(red, 1).Value = z.Podnaslov;
				red++;
			}
			if (red > 1) red++;

			int zaglavlje = red;
			for (int i = 0; i < z.Kolone.Count; i++)
			{
				IXLCell c = ws.Cell(red, i + 1);
				c.Value = z.Kolone[i];
				c.Style.Font.Bold = true;
				c.Style.Fill.BackgroundColor = XLColor.FromHtml("#D6E5EA");
			}

			foreach (object?[] r in z.Redovi)
			{
				red++;
				for (int i = 0; i < z.Kolone.Count && i < r.Length; i++)
				{
					string tip = i < z.Tipovi.Count ? z.Tipovi[i] : "tekst";
					UpisiCeliju(ws.Cell(red, i + 1), r[i], tip);
				}
			}

			if (z.Kolone.Count > 0)
			{
				ws.Range(zaglavlje, 1, Math.Max(red, zaglavlje), z.Kolone.Count).SetAutoFilter();
				ws.SheetView.FreezeRows(zaglavlje);
				ws.Columns(1, z.Kolone.Count).AdjustToContents(zaglavlje, red, 10.0, 60.0);
			}

			using MemoryStream ms = new MemoryStream();
			wb.SaveAs(ms);
			return ms.ToArray();
		}

		private static void UpisiCeliju(IXLCell c, object? v, string tip)
		{
			if (v == null) return;
			string s = Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture) ?? "";
			switch (tip)
			{
				case "datum":
					if (v is DateTime d || DateTime.TryParse(s, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out d))
					{
						c.Value = d;
						c.Style.DateFormat.Format = "dd.mm.yyyy";
						return;
					}
					break;
				case "broj":
				case "iznos":
				case "procenat":
					if (decimal.TryParse(s, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out decimal n))
					{
						c.Value = n;
						c.Style.NumberFormat.Format = tip == "broj" ? "0" : "#,##0.00";
						return;
					}
					break;
			}
			c.Value = s;
		}
	}
}
