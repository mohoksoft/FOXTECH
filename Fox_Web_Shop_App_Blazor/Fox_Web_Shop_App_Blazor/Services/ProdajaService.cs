using Fox_Web_Shop_App_Blazor.Data;
using Fox_Web_Shop_App_Blazor.Models;
using Microsoft.EntityFrameworkCore;

namespace Fox_Web_Shop_App_Blazor.Services
{
	/// <summary>
	/// Pregled prodavnica i izveštaji o prodaji. Svaka metoda proverava da prodavnica pripada
	/// prijavljenom vlasniku, pa nijedan vlasnik ne može da vidi tuđe podatke.
	/// U sve izveštaje ulaze samo računi VrstaRacuna = 1 (promet), i prodaja i refundacija (Transakcija 1 i 2). Refundacije su
	/// upisane sa negativnim iznosom i količinom, pa ih zbir oduzima. Predračuni, avansi, kopije i obuka ne ulaze.
	/// Ista pravila važe za AI pitanja (Prompts/FoxSql-sistem.txt); menjati ih zajedno.
	/// </summary>
	public class ProdajaService
	{
		private readonly IDbContextFactory<ChainShopDbContext> _chainShop;
		private readonly ProdavnicaDbFactory _prodavnicaDb;

		public ProdajaService(IDbContextFactory<ChainShopDbContext> chainShop, ProdavnicaDbFactory prodavnicaDb)
		{
			_chainShop = chainShop;
			_prodavnicaDb = prodavnicaDb;
		}

		/// <summary>Prodavnice vlasnika; administrator dobija sve prodavnice.</summary>
		public async Task<List<Prodavnica>> ProdavniceVlasnikaAsync(int korisnikId)
		{
			await using var db = await _chainShop.CreateDbContextAsync();
			return await db.Prodavnice.AsNoTracking()
				.Where(p => korisnikId == KorisnikClaims.AdministratorId || p.SifraVlasnika == korisnikId)
				.OrderBy(p => p.Naziv)
				.ToListAsync();
		}

		/// <summary>Vraća prodavnicu samo ako pripada datom vlasniku (administratoru svaku).</summary>
		public async Task<Prodavnica?> ProdavnicaVlasnikaAsync(int korisnikId, int sifraProdavnice)
		{
			await using var db = await _chainShop.CreateDbContextAsync();
			return await db.Prodavnice.AsNoTracking()
				.FirstOrDefaultAsync(p => p.Sifra == sifraProdavnice
					&& (korisnikId == KorisnikClaims.AdministratorId || p.SifraVlasnika == korisnikId));
		}

		public async Task<List<RacunPregled>> RacuniAsync(int korisnikId, int sifraProdavnice, DateTime datumOd, DateTime datumDo, bool samoFiskalizovani)
		{
			var (od, doIskljucivo) = Period(datumOd, datumDo);
			await using var db = await OtvoriBazuProdavniceAsync(korisnikId, sifraProdavnice);

			// Jedan red po računu. Vrste plaćanja računa se spajaju zarezom (račun može biti plaćen na više načina).
			// FOR XML PATH umesto STRING_AGG radi kompatibilnosti sa SQL Serverom starijim od 2017.
			var shema = await ShemaAsync(db);
			var (kasirKolona, kasirSpoj) = KasirSql(shema);
			var (transakcijaKolona, transakcijaGrupa) = TransakcijaSql(shema);
			var sql = $@"
				SELECT ISNULL(r.Kasa, 0) AS Kasa, MAX({kasirKolona}) AS Kasir, ISNULL(r.Broj, 0) AS Broj, r.Datum, r.VremeFiskalizacije,
				       ISNULL(STUFF((
				           SELECT DISTINCT ', ' + ISNULL(v.Naziv, CAST(p.VrstaPlacanja AS nvarchar(20)))
				           FROM dbo.FiskalniRacunVrstePlacanja p
				           LEFT JOIN dbo.SifarnikVrstaPlacanja v ON v.Sifra = p.VrstaPlacanja
				           WHERE p.Prodavnica = r.Prodavnica AND p.Kasa = r.Kasa AND p.Broj = r.Broj
				           FOR XML PATH(''), TYPE).value('.', 'nvarchar(max)'), 1, 2, ''), '') AS VrstaPlacanja,
				       {transakcijaKolona} AS Transakcija,
				       ISNULL(SUM(s.Iznos), 0) AS Iznos
				FROM dbo.FiskalniRacun r
				INNER JOIN dbo.FiskalniRacunStavke s
					ON r.Prodavnica = s.Prodavnica AND r.Kasa = s.Kasa AND r.Broj = s.Broj
				{kasirSpoj}
				WHERE r.Datum >= {{0}} AND r.Datum < {{1}}
				  AND ({{2}} = 0 OR r.Fiskalizovano = 1)
				  AND r.VrstaRacuna = 1
				  AND ISNULL(s.Brisanje, 0) = 0  -- stornirane stavke se ne računaju
				GROUP BY r.Prodavnica, r.Kasa, r.Broj, r.Datum, r.VremeFiskalizacije{transakcijaGrupa}
				ORDER BY r.VremeFiskalizacije DESC";
			return await db.Database.SqlQueryRaw<RacunPregled>(sql, od, doIskljucivo, samoFiskalizovani).ToListAsync();
		}

		/// <summary>Ukupna prodaja za period: isti uslovi kao Računi, pa je jednaka zbiru tog izveštaja.</summary>
		public async Task<decimal> UkupnaProdajaAsync(int korisnikId, int sifraProdavnice, DateTime datumOd, DateTime datumDo, bool samoFiskalizovani)
		{
			var (od, doIskljucivo) = Period(datumOd, datumDo);
			await using var db = await OtvoriBazuProdavniceAsync(korisnikId, sifraProdavnice);

			return await db.Database.SqlQuery<decimal>($@"
				SELECT ISNULL(SUM(s.Iznos), 0) AS Value
				FROM dbo.FiskalniRacun r
				INNER JOIN dbo.FiskalniRacunStavke s
					ON r.Prodavnica = s.Prodavnica AND r.Kasa = s.Kasa AND r.Broj = s.Broj
				WHERE r.Datum >= {od} AND r.Datum < {doIskljucivo}
				  AND ({samoFiskalizovani} = 0 OR r.Fiskalizovano = 1)
				  AND r.VrstaRacuna = 1
				  AND ISNULL(s.Brisanje, 0) = 0").SingleAsync();
		}

		public async Task<List<PrometStavka>> TrenutniPrometAsync(int korisnikId, int sifraProdavnice, DateTime datumOd, DateTime datumDo, bool samoFiskalizovani)
		{
			var (od, doIskljucivo) = Period(datumOd, datumDo);
			await using var db = await OtvoriBazuProdavniceAsync(korisnikId, sifraProdavnice);

			// Pojedinačne stavke, uključujući i stornirane (Brisanje = 1, F2-F3), koje se prikazuju ali ne ulaze u ukupan iznos.
			var (kasirKolona, kasirSpoj) = KasirSql(await ShemaAsync(db));
			var sql = $@"
				SELECT ISNULL(r.Kasa, 0) AS Kasa,
				       {kasirKolona} AS Kasir,
				       s.VremeUnosa,
				       ISNULL(s.SifraArtikla, 0) AS SifraArtikla,
				       ISNULL(s.NazivArtikla, '') AS NazivArtikla,
				       ISNULL(s.Kolicina, 0) AS Kolicina,
				       ISNULL(s.ProdajnaCena, 0) AS ProdajnaCena,
				       ISNULL(s.Iznos, 0) AS Iznos,
				       ISNULL(s.Brisanje, 0) AS Brisanje,
				       ISNULL(r.Fiskalizovano, 0) AS Fiskalizovano
				FROM dbo.FiskalniRacun r
				INNER JOIN dbo.FiskalniRacunStavke s
					ON r.Prodavnica = s.Prodavnica AND r.Kasa = s.Kasa AND r.Broj = s.Broj
				{kasirSpoj}
				WHERE r.Datum >= {{0}} AND r.Datum < {{1}}
				  AND ({{2}} = 0 OR r.Fiskalizovano = 1)
				  AND r.VrstaRacuna = 1
				ORDER BY s.VremeUnosa DESC";
			return await db.Database.SqlQueryRaw<PrometStavka>(sql, od, doIskljucivo, samoFiskalizovani).ToListAsync();
		}

		/// <summary>
		/// Početna, kao u staroj aplikaciji (pogledi SumaPoVrstamaPlacanja i SumaNefiskalizovanih, ovde direktno nad tabelama
		/// jer starije baze prodavnica nemaju te poglede): po kasi zbir plaćanja po vrstama (1 gotovina, 2 kartica, 3 ček,
		/// ostale vrste = ostalo) i iznos nefiskalizovanih računa (NF) bez storniranih stavki.
		/// </summary>
		public async Task<List<PlacanjePregled>> PlacanjaAsync(int korisnikId, int sifraProdavnice, DateTime datumOd, DateTime datumDo)
		{
			var od = datumOd.Date;
			var dO = datumDo.Date;
			await using var db = await OtvoriBazuProdavniceAsync(korisnikId, sifraProdavnice);

			return await db.Database.SqlQuery<PlacanjePregled>($@"
				SELECT x.Kasa,
				       SUM(x.NF) AS NF, SUM(x.Gotovina) AS Gotovina, SUM(x.Kartica) AS Kartica,
				       SUM(x.Cekovi) AS Cekovi, SUM(x.Ostalo) AS Ostalo,
				       SUM(x.NF + x.Gotovina + x.Kartica + x.Cekovi + x.Ostalo) AS UkupnoZaKasu
				FROM (
					SELECT ISNULL(p.Kasa, 0) AS Kasa,
					       CAST(0 AS decimal(18, 2)) AS NF,
					       CASE WHEN p.VrstaPlacanja = 1 THEN ISNULL(p.Iznos, 0) ELSE 0 END AS Gotovina,
					       CASE WHEN p.VrstaPlacanja = 2 THEN ISNULL(p.Iznos, 0) ELSE 0 END AS Kartica,
					       CASE WHEN p.VrstaPlacanja = 3 THEN ISNULL(p.Iznos, 0) ELSE 0 END AS Cekovi,
					       CASE WHEN p.VrstaPlacanja NOT IN (1, 2, 3) THEN ISNULL(p.Iznos, 0) ELSE 0 END AS Ostalo
					FROM dbo.FiskalniRacunVrstePlacanja p
					WHERE p.Datum BETWEEN {od} AND {dO}
					  -- plaćanja drugih vrsta računa (avans, predračun...) ne ulaze; plaćanja bez računa ostaju
					  AND NOT EXISTS (SELECT 1 FROM dbo.FiskalniRacun v
					                  WHERE v.Prodavnica = p.Prodavnica AND v.Kasa = p.Kasa AND v.Broj = p.Broj AND v.VrstaRacuna <> 1)
					UNION ALL
					SELECT ISNULL(r.Kasa, 0), ISNULL(s.Iznos, 0), 0, 0, 0, 0
					FROM dbo.FiskalniRacun r
					INNER JOIN dbo.FiskalniRacunStavke s
						ON r.Prodavnica = s.Prodavnica AND r.Kasa = s.Kasa AND r.Broj = s.Broj
					WHERE r.Datum BETWEEN {od} AND {dO}
					  AND r.VrstaRacuna = 1
					  AND r.Fiskalizovano = 0 AND s.Brisanje = 0
				) x
				GROUP BY x.Kasa
				ORDER BY x.Kasa").ToListAsync();
		}

		/// <summary>
		/// Lokacije: ulaz artikala po lokaciji (Nalepnica) za period nabavke, uz prodatu količinu
		/// za period prodaje (kao funkcija dbo.ProdajaZaPeriod u bazi prodavnice, ali samo VrstaRacuna = 1) i cenom iz Lager. Prazna lokacija = sve lokacije.
		/// Prikazuju se i artikli prodati u periodu prodaje kojih nema u Nalepnici (ulaz 0, bez lokacije).
		/// Artikal može imati više redova u Lager (više prodavnica u bazi), pa se uzima jedna cena (MAX) da se količine ne dupliraju.
		/// </summary>
		public async Task<List<LokacijaPregled>> LokacijeAsync(int korisnikId, int sifraProdavnice,
			DateTime nabavkaOd, DateTime nabavkaDo, DateTime prodajaOd, DateTime prodajaDo, string? lokacija,
			int? sifraArtikla, string? nazivArtikla)
		{
			await using var db = await OtvoriBazuProdavniceAsync(korisnikId, sifraProdavnice);

			var nOd = nabavkaOd.Date;
			var nDo = nabavkaDo.Date;
			var pOd = prodajaOd.Date;
			var pDo = prodajaDo.Date;
			var lok = lokacija?.Trim() ?? "";
			// 0 = bez filtera po šifri; naziv se traži kao deo naziva (LIKE '%...%').
			var sif = sifraArtikla ?? 0;
			var naz = nazivArtikla?.Trim() ?? "";

			// Artikli iz Nalepnice (sa prodajom ako je ima) + artikli prodati u periodu kojih nema u Nalepnici za period nabavke.
			// Prodaja (p) se sabira samo po šifri, bez naziva, pa se za takve artikle naziv uzima iz FiskalniRacunStavke; lokacija im je prazna.
			return await db.Database.SqlQuery<LokacijaPregled>($@"
				WITH n AS (
					SELECT SifraArtikla, NazivArtikla, Lokacija, SUM(KolicinaUlaz) AS KolicinaUlaz
					FROM dbo.Nalepnica
					WHERE Datum BETWEEN {nOd} AND {nDo}
					GROUP BY SifraArtikla, NazivArtikla, Lokacija
				),
				p AS (
					SELECT s.SifraArtikla, SUM(s.Kolicina) AS KolicinaProdaja
					FROM dbo.FiskalniRacun r
					INNER JOIN dbo.FiskalniRacunStavke s
						ON r.Prodavnica = s.Prodavnica AND r.Kasa = s.Kasa AND r.Broj = s.Broj
					WHERE r.Datum BETWEEN {pOd} AND {pDo} AND r.VrstaRacuna = 1
					GROUP BY s.SifraArtikla
				),
				spoj AS (
					SELECT n.SifraArtikla, n.NazivArtikla, n.Lokacija, n.KolicinaUlaz, p.KolicinaProdaja
					FROM n
					LEFT OUTER JOIN p ON n.SifraArtikla = p.SifraArtikla
					UNION ALL
					SELECT p.SifraArtikla,
					       (SELECT MAX(s.NazivArtikla) FROM dbo.FiskalniRacunStavke s WHERE s.SifraArtikla = p.SifraArtikla),
					       '', 0, p.KolicinaProdaja
					FROM p
					WHERE NOT EXISTS (SELECT 1 FROM n WHERE n.SifraArtikla = p.SifraArtikla)
				)
				SELECT ISNULL(x.SifraArtikla, 0) AS SifraArtikla,
				       ISNULL(x.NazivArtikla, '') AS NazivArtikla,
				       ISNULL(x.Lokacija, '') AS Lokacija,
				       ISNULL(x.KolicinaUlaz, 0) AS KolicinaUlaz,
				       ISNULL(x.KolicinaProdaja, 0) AS KolicinaProdaja,
				       (SELECT MAX(l.Cena) FROM dbo.Lager l WHERE l.SifraArtikla = x.SifraArtikla) AS Cena
				FROM spoj x
				WHERE ({lok} = '' OR x.Lokacija = {lok})
				  AND ({sif} = 0 OR x.SifraArtikla = {sif})
				  AND ({naz} = '' OR x.NazivArtikla LIKE '%' + {naz} + '%')
				ORDER BY KolicinaUlaz DESC, KolicinaProdaja DESC
				OPTION (RECOMPILE)  -- plan napravljen za jedan dan je prespor za ceo mesec (isteklo vreme)").ToListAsync();
		}

		/// <summary>Šta baza prodavnice ima od kolona/tabela koje starije baze nemaju.</summary>
		private sealed class ShemaProdavnice
		{
			public bool ImaKasira { get; set; }
			public bool ImaTransakciju { get; set; }
			public bool ImaSifarnikTransakcija { get; set; }
		}

		/// <summary>Jedna provera šeme po upitu (jedan odlazak do baze umesto posebne provere za svaku kolonu).</summary>
		private static async Task<ShemaProdavnice> ShemaAsync(ProdavnicaDbContext db)
		{
			return await db.Database.SqlQuery<ShemaProdavnice>($@"
				SELECT CAST(CASE WHEN COL_LENGTH('dbo.FiskalniRacun', 'Kasir') IS NOT NULL
				                   AND OBJECT_ID('dbo.SifarnikKasira') IS NOT NULL THEN 1 ELSE 0 END AS bit) AS ImaKasira,
				       CAST(CASE WHEN COL_LENGTH('dbo.FiskalniRacun', 'Transakcija') IS NOT NULL THEN 1 ELSE 0 END AS bit) AS ImaTransakciju,
				       CAST(CASE WHEN OBJECT_ID('dbo.SifarnikTransakcija') IS NOT NULL THEN 1 ELSE 0 END AS bit) AS ImaSifarnikTransakcija")
				.SingleAsync();
		}

		/// <summary>
		/// Ime kasira iz SifarnikKasira (FiskalniRacun.Kasir). Kasir 0 ili NULL nema ime, pa ostaje prazno.
		/// Starije baze prodavnica nemaju kolonu FiskalniRacun.Kasir ili tabelu SifarnikKasira; tada je kolona prazna.
		/// Vraćeni delovi su fiksan SQL tekst (bez korisničkog unosa); parametri upita idu kao {0}, {1}...
		/// </summary>
		private static (string kolona, string spoj) KasirSql(ShemaProdavnice shema)
			=> shema.ImaKasira
				? ("ISNULL(k.Ime, '')", "LEFT JOIN dbo.SifarnikKasira k ON k.Prodavnica = r.Prodavnica AND k.Sifra = r.Kasir AND r.Kasir <> 0")
				: ("CAST('' AS nvarchar(50))", "");

		/// <summary>
		/// Naziv transakcije iz SifarnikTransakcija (FiskalniRacun.Transakcija); ako šifra nema naziv, prikazuje se sama šifra.
		/// Naziv se traži podupitom jednom po računu (posle grupisanja), a ne spajanjem sa svakom stavkom računa.
		/// Starije baze bez kolone FiskalniRacun.Transakcija dobijaju praznu kolonu, a bez šifarnika samo šifru.
		/// Vraća izraz kolone i dodatak za GROUP BY (fiksan SQL tekst, bez korisničkog unosa).
		/// </summary>
		private static (string kolona, string grupa) TransakcijaSql(ShemaProdavnice shema)
		{
			if (!shema.ImaTransakciju)
				return ("CAST('' AS nvarchar(50))", "");

			var sifra = "ISNULL(CAST(r.Transakcija AS nvarchar(20)), '')";
			return shema.ImaSifarnikTransakcija
				? ($"ISNULL((SELECT TOP 1 t.Naziv FROM dbo.SifarnikTransakcija t WHERE t.Sifra = r.Transakcija), {sifra})", ", r.Transakcija")
				: (sifra, ", r.Transakcija");
		}

		private async Task<ProdavnicaDbContext> OtvoriBazuProdavniceAsync(int korisnikId, int sifraProdavnice)
		{
			var prodavnica = await ProdavnicaVlasnikaAsync(korisnikId, sifraProdavnice)
				?? throw new UnauthorizedAccessException("Prodavnica ne postoji ili ne pripada prijavljenom korisniku.");

			return _prodavnicaDb.Kreiraj(prodavnica.NazivBaze ?? "");
		}

		/// <summary>"Datum do" je uključiv: obuhvata ceo taj dan (do ponoći sledećeg dana).</summary>
		private static (DateTime od, DateTime doIskljucivo) Period(DateTime datumOd, DateTime datumDo)
			=> (datumOd.Date, datumDo.Date.AddDays(1));
	}
}
